import json,struct,io
from pathlib import Path
from PIL import Image,ImageFilter
from concurrent.futures import ThreadPoolExecutor
root=Path('Design/ArtSource/RockwellCast')
def bake(name):
 b=(root/(name+'.glb')).read_bytes()
 end=20+struct.unpack_from('<I',b,12)[0]
 g=json.loads(b[20:end])
 v=g['bufferViews'][g['images'][0]['bufferView']]
 start=end+8+v.get('byteOffset',0)
 im=Image.open(io.BytesIO(b[start:start+v['byteLength']])).convert('RGB')
 im.thumbnail((1024,1024))
 dest=Path('Assets/Art/RockwellCast')/name
 im.save(dest/'Original.png',compress_level=2)
 for tag,target in [('Harbor',(.32,.68,.85)),('Autumn',(.92,.40,.25))]:
  if name=='Jeep':target=(.5,.65,.76) if tag=='Harbor' else (.84,.68,.4)
  def dye(r,g,b):
   level=max(r,g,b)
   warm=r>g*1.08 and r>b*1.12
   if name in ['Burgundy','Lumberjack']:match=warm and r<.57
   elif name in ['Teacher','Waitress','Officer','Clerk','Mechanic']:match=b>r*.98 and level>.1 and level<.65
   elif name in ['Detective','Raincoat']:match=g>r*.8 and level<.59 and r>b*.96
   elif name=='Jeep': match=r>b*1.09 and g>b*1.06
   elif name in ['Suspenders','Schoolboy']:match=b>r*1.08 and b>g*1.02
   elif name in ['Veteran','Teen']:match=warm and r<.60 and r-g<.25
   else:match=g>b*1.06 and g>r*(.83 if name=='Soldier' else .94)
   weight=min(1,max(0,(level-.10)*8))*.91 if match else 0
   return tuple(x*(1-weight)+min(1,y*level*1.23)*weight for x,y in zip((r,g,b),target))
  variant=im.filter(ImageFilter.Color3DLUT.generate(33,dye))
  assert variant.tobytes()!=im.tobytes()
  variant.save(dest/(tag+'.png'),compress_level=2)
 print(name,flush=True)
with ThreadPoolExecutor(4) as threads:list(threads.map(bake,json.loads((root/'Tasks2.json').read_text())))
