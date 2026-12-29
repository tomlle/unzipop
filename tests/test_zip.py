import os, pathlib, zipfile, subprocess, stat, hashlib, tempfile, json, shutil
exe=pathlib.Path(__file__).resolve().parents[1]/'release'/'UnziPop.exe'
testroot=pathlib.Path(tempfile.mkdtemp(prefix='ZipQuickExtract-qa-',dir=exe.parent))
assert testroot.parent.resolve()==exe.parent.resolve()
results={}
def make(name,entries):
    p=testroot/name
    with zipfile.ZipFile(p,'w',zipfile.ZIP_DEFLATED) as z:
        for n,b in entries: z.writestr(n,b)
    return p
def call(p): 
    before=hashlib.sha256(p.read_bytes()).hexdigest()
    ret=subprocess.run([str(exe),'--test',str(p)],timeout=60).returncode
    assert hashlib.sha256(p.read_bytes()).hexdigest()==before
    assert not list(testroot.glob('.ZipQuickExtract-*'))
    return ret
z=make('日本語 test.zip',[('ねこ/背景.png',b'pngcontent'),('empty/',b''),('readme.txt',b'data')])
assert call(z)==0
d=testroot/'日本語 test'; assert (d/'ねこ'/'背景.png').read_bytes()==b'pngcontent' and (d/'empty').is_dir()
assert call(z)==0 and (testroot/'日本語 test (2)'/'readme.txt').read_bytes()==b'data'
assert (d/'readme.txt').read_bytes()==b'data'
results['UTF-8 Japanese + spaces, empty directory, repeat extraction/no overwrite']='PASS'
z=make('collision.zip',[('file.txt',b'good')]); (testroot/'collision').write_bytes(b'original')
assert call(z)==0 and (testroot/'collision').read_bytes()==b'original' and (testroot/'collision (2)'/'file.txt').read_bytes()==b'good'
results['Existing same-name file preserved']='PASS'
z=make('legacy.zip',[('AA.txt',b'cp932')]);z.write_bytes(z.read_bytes().replace(b'AA.txt','猫.txt'.encode('cp932')))
assert call(z)==0 and (testroot/'legacy'/'猫.txt').read_bytes()==b'cp932'
results['Legacy CP932 Japanese names']='PASS'
for i,bad in enumerate(['../escaped.txt','a/../../outside.txt','/absolute.txt','C:/bad.txt','stream.txt:evil','CON.txt','trailing.','a//b']):
 z=make('bad%d.zip'%i,[(bad,b'x')]); assert call(z)==1; assert not (testroot/('bad%d'%i)).exists()
assert not (testroot/'escaped.txt').exists(); results['Unsafe path, rooted, ADS, DOS device, trailing dots rejected']='PASS'
z=make('symlink.zip',[]);info=zipfile.ZipInfo('link');info.create_system=3;info.external_attr=(stat.S_IFLNK|0o777)<<16
with zipfile.ZipFile(z,'a') as f:f.writestr(info,'../victim')
assert call(z)==1 and not (testroot/'symlink').exists();results['UNIX symbolic link rejection']='PASS'
z=make('file-tree.zip',[('folder',b'a'),('folder/file',b'b')])
assert call(z)==1 and not (testroot/'file-tree').exists();results['Conflicting directory/file rejected and partial output removed']='PASS'
z=testroot/'corrupt.zip'; z.write_bytes(b'badzip'); assert call(z)==1 and not (testroot/'corrupt').exists();results['Corrupt ZIP fails cleanly']='PASS'
z=make('internet.zip',[('untrusted.txt',b'untrusted')]); marker=b'[ZoneTransfer]\r\nZoneId=3\r\n'
with open(str(z)+':Zone.Identifier','wb') as f:f.write(marker)
assert call(z)==0
with open(str(testroot/'internet'/'untrusted.txt')+':Zone.Identifier','rb') as f:assert f.read()==marker
results['Mark of the Web retained on extracted file']='PASS'
# corrupt payload in STORED entry, CRC must fail independently of decompression.
z=testroot/'crc.zip'
with zipfile.ZipFile(z,'w',zipfile.ZIP_STORED) as f:f.writestr('x.txt',b'UNIQUE-PAYLOAD')
z.write_bytes(z.read_bytes().replace(b'UNIQUE-PAYLOAD',b'XNIQUE-PAYLOAD'))
assert call(z)==1 and not (testroot/'crc').exists();results['CRC32 mismatch rejected']='PASS'
z=testroot/'encrypted-flag.zip'
with zipfile.ZipFile(z,'w') as f:f.writestr('x','x')
data=bytearray(z.read_bytes());i=data.index(b'PK\x01\x02');data[i+8]|=1;z.write_bytes(data)
assert call(z)==1 and not (testroot/'encrypted-flag').exists();results['Encrypted flag clean rejection']='PASS'
z=testroot/'zip64.zip'
with zipfile.ZipFile(z,'w',allowZip64=True) as f:
    with f.open('forced.txt','w',force_zip64=True) as out:out.write(b'zip64 content')
assert call(z)==0 and (testroot/'zip64'/'forced.txt').read_bytes()==b'zip64 content';results['ZIP64 local header']='PASS'
previous=zipfile.ZIP64_LIMIT;zipfile.ZIP64_LIMIT=64
try:
    z=testroot/'zip64central.zip'
    with zipfile.ZipFile(z,'w',allowZip64=True) as f:f.writestr('z.txt',b'z'*256)
finally:zipfile.ZIP64_LIMIT=previous
assert call(z)==0 and (testroot/'zip64central'/'z.txt').read_bytes()==b'z'*256;results['ZIP64 central end records']='PASS'
a=make('multi-a.zip',[('file.txt',b'a')]);b=make('multi-b.zip',[('file.txt',b'b')])
assert subprocess.run([str(exe),'--test',str(a),str(b)],timeout=60).returncode==0
assert (testroot/'multi-a'/'file.txt').read_bytes()==b'a' and (testroot/'multi-b'/'file.txt').read_bytes()==b'b'
results['Multiple ZIP input paths']='PASS'
z=testroot/'many.zip'
with zipfile.ZipFile(z,'w',compression=zipfile.ZIP_STORED) as f:
    for i in range(2048):f.writestr('files/%04d.txt'%i,b'data')
assert call(z)==0 and len(list((testroot/'many'/'files').iterdir()))==2048;results['2,048 entries']='PASS'
# Large streamed file (128 MiB; generated incrementally, not loaded in memory).
z=testroot/'streaming.zip'
chunk=b'UnziPop large file\n'*65536
target=128*1024*1024
h=hashlib.sha256()
with zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED,allowZip64=True) as f:
    with f.open('large.bin','w',force_zip64=True) as out:
        remaining=target
        while remaining:
            data=chunk[:min(remaining,len(chunk))];out.write(data);h.update(data);remaining-=len(data)
assert call(z)==0 and (testroot/'streaming'/'large.bin').stat().st_size==target
with open(testroot/'streaming'/'large.bin','rb') as f:
    actual=hashlib.sha256()
    while True:
        data=f.read(1024*1024)
        if not data:break
        actual.update(data)
assert actual.hexdigest()==h.hexdigest()
results['128 MiB streamed ZIP64 local file digest']='PASS'
# Forged ZIP64 size greatly exceeds disk space; do not fill actual disk.
import struct
z=testroot/'claimed-huge.zip'
old=zipfile.ZIP64_LIMIT;zipfile.ZIP64_LIMIT=8
try:
    with zipfile.ZipFile(z,'w',allowZip64=True) as f:f.writestr('f.txt',b'0123456789abcdef')
finally:zipfile.ZIP64_LIMIT=old
raw=bytearray(z.read_bytes());i=raw.index(b'PK\x01\x02');n=struct.unpack_from('<H',raw,i+28)[0];ext=i+46+n
assert raw[ext:ext+2]==b'\x01\x00'
struct.pack_into('<Q',raw,ext+4,1<<52);z.write_bytes(raw)
assert call(z)==1 and not (testroot/'claimed-huge').exists()
results['Declared 4 PiB uncompressed size refused without filling disk']='PASS'
# Case collision should fail rather than overwrite even when names differ in capitalization.
z=make('case.zip',[('A.txt',b'a'),('a.txt',b'b')]);assert call(z)==1 and not (testroot/'case').exists()
results['Case-insensitive path collision rejected']='PASS'
# An empty archive still creates the promised sibling folder.
z=make('empty.zip',[]);assert call(z)==0 and (testroot/'empty').is_dir() and not list((testroot/'empty').iterdir())
results['Empty archive creates sibling folder']='PASS'
print(json.dumps(results,ensure_ascii=False,indent=2))
(testroot.parent/'QA-results.json').write_text(json.dumps(results,ensure_ascii=False,indent=2),encoding='utf-8')
assert testroot.parent.resolve()==exe.parent.resolve() and testroot.name.startswith('ZipQuickExtract-qa-')
shutil.rmtree(testroot)

