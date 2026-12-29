from pathlib import Path
import hashlib,json,shutil,struct
from PIL import Image,ImageChops
root=Path(__file__).resolve().parent
original=root/'user-provided-icon'
png=original/'unzip-pop.png';ico=original/'unzip-pop.ico'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
with Image.open(png) as src0:
 src0.load()
 assert src0.format=='PNG' and src0.size==(1600,1600)
 src=src0.convert('RGBA')
alpha=src.getchannel('A').getextrema()
assert alpha==(255,255),alpha
with Image.open(ico) as ic:
 assert ic.format=='ICO'
 sizes=sorted(ic.ico.sizes())
 assert sizes==[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)]
 matches={}
 for size in sizes:
  frame=ic.ico.getimage(size).convert('RGBA')
  ref=src.resize(size,Image.Resampling.LANCZOS)
  matches[str(size[0])]=frame.tobytes()==ref.tobytes()
  assert matches[str(size[0])],size
assets=root/'package'/'Assets';assets.mkdir(parents=True,exist_ok=True)
store=root/'store';store.mkdir(exist_ok=True)
entries=[(44,assets/'Square44x44Logo.png'),(150,assets/'Square150x150Logo.png'),(50,assets/'StoreLogo.png'),(300,store/'Store-icon-300.png'),(512,store/'Brand-icon-512.png')]
entries += [(s,store/f'Icon-{s}.png') for s in (16,24,32,48,64,128,256)]
for size,dest in entries:
 src.resize((size,size),Image.Resampling.LANCZOS).save(dest,format='PNG',optimize=True)
shutil.copyfile(ico,root/'src'/'UnziPop.ico')
assert sha(ico)==sha(root/'src'/'UnziPop.ico')
result={'source':'User supplied PNG and ICO; no third-party artwork added; no new license inferred','PNG_dimensions':[1600,1600],'PNG_RGBA_alpha_range':list(alpha),'opaque_background_preserved':True,'PNG_SHA256':sha(png),'ICO_SHA256':sha(ico),'ICO_embedded_sizes':[s[0] for s in sizes],'ICO_frames_exact_pixel_match_to_PNG_LANCZOS':matches,'ICO_byte_identical_in_src':True,'resized_assets':{str(d.relative_to(root)):s for s,d in entries},'artwork_changes':'none; Lanczos resampling only'}
(root/'release'/'UnziPop-User-Icon-QA.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps(result,indent=2))
