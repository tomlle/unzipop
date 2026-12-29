import pathlib,zipfile,hashlib,struct,json,base64,xml.etree.ElementTree as ET
root=pathlib.Path(__file__).resolve().parents[1]
release=root/'release'; msix=release/'UnziPop_1.0.0.0_x64_Store.msix'; upload=release/'UnziPop_1.0.0.0_x64_Store.msixupload'
def sha(x):return hashlib.sha256(x).hexdigest()
with zipfile.ZipFile(upload) as u:
 assert u.namelist()==[msix.name] and u.testzip() is None and u.read(msix.name)==msix.read_bytes()
with zipfile.ZipFile(msix) as z:
 assert z.testzip() is None
 n={'f':'http://schemas.microsoft.com/appx/manifest/foundation/windows10','uap':'http://schemas.microsoft.com/appx/manifest/uap/windows10','uap3':'http://schemas.microsoft.com/appx/manifest/uap/windows10/3','rc':'http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities'}
 m=ET.fromstring(z.read('AppxManifest.xml'))
 id=m.find('f:Identity',n)
 assert id.attrib==dict(Name='tomlle.UnziPop',Publisher='CN=1D289087-5C3B-4EFA-9410-93EF40941529',Version='1.0.0.0',ProcessorArchitecture='x64')
 assert m.find('f:Properties/f:PublisherDisplayName',n).text=='tomlle'
 assert m.find('f:Properties/f:DisplayName',n).text=='UnziPop'
 assert m.find('f:Applications/f:Application',n).attrib['Executable']=='UnziPop.exe'
 assert [x.attrib['Name'] for x in m.findall('f:Capabilities/rc:Capability',n)]==['runFullTrust']
 assert m.find('.//uap:FileType',n).text=='.zip'
 assert z.read('UnziPop.exe')==(release/'UnziPop.exe').read_bytes()
 b=ET.fromstring(z.read('AppxBlockMap.xml'))
 count=0
 for f in b:
  p=f.attrib['Name'].replace('\\','/'); data=z.read(p); assert len(data)==int(f.attrib['Size'])
  for i,block in enumerate(f.findall("{http://schemas.microsoft.com/appx/2010/blockmap}Block")):
   chunk=data[i*65536:(i+1)*65536]
   assert base64.b64encode(hashlib.sha256(chunk).digest()).decode()==block.attrib['Hash']
   count+=1
  for filehash in f.findall("{http://schemas.microsoft.com/appx/2021/blockmap}FileHash"):
   assert base64.b64encode(hashlib.sha256(data).digest()).decode()==filehash.attrib["Hash"]
 def png_size(x):
  assert x[:8]==b'\x89PNG\r\n\x1a\n';return struct.unpack('>II',x[16:24])
 for name,expected in [('StoreLogo.png',(50,50)),('Square44x44Logo.png',(44,44)),('Square150x150Logo.png',(150,150))]:
  assert png_size(z.read('Assets/'+name))==expected
 for name,expected in [('Store-icon-300.png',(300,300)),('Brand-icon-512.png',(512,512)),('Setup-ja-JP.png',(1600,900)),('Setup-en-US.png',(1600,900))]:
  assert png_size((root/'store'/name).read_bytes())==expected
 result={'Product':'UnziPop','MSIX_SHA256':sha(msix.read_bytes()),'MSIXUPLOAD_SHA256':sha(upload.read_bytes()),'msixupload_exact_payload':True,'identity_match':True,'display_name_match':True,'only_runFullTrust_capability':True,'zip_association':True,'payload_exe_match':True,'block_hashes_verified':count,'asset_dimensions_match':True,'store_screenshot_dimensions':[1600,900]}
 (release/'UnziPop-Static-QA.json').write_text(json.dumps(result,indent=2),encoding='utf8'); print(json.dumps(result,indent=2))

