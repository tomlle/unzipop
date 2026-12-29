import io,json,zipfile,hashlib
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[1]
release=root/'release'
src=Image.open(root/'user-provided-icon'/'unzip-pop.png').convert('RGBA')
result=json.loads((release/'UnziPop-User-Icon-QA.json').read_text(encoding='utf8'))
msix=release/'UnziPop_1.0.0.0_x64_Store.msix'
assets={'Assets/Square44x44Logo.png':44,'Assets/Square150x150Logo.png':150,'Assets/StoreLogo.png':50}
with zipfile.ZipFile(msix) as z:
 result['MSIX_assets_original_exact_resize']={}
 for f,n in assets.items():
  actual=Image.open(io.BytesIO(z.read(f))).convert('RGBA')
  expected=src.resize((n,n),Image.Resampling.LANCZOS)
  match=actual.tobytes()==expected.tobytes()
  result['MSIX_assets_original_exact_resize'][f]=match
  assert match
 # Source bytes for each packaged asset are identical to the package staging assets.
 for f in assets:assert z.read(f)==(root/'package'/f).read_bytes()
result['MSIX_SHA256']=hashlib.sha256(msix.read_bytes()).hexdigest()
(release/'UnziPop-User-Icon-QA.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps(result,indent=2))
