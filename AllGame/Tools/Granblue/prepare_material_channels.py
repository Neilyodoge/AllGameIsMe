from pathlib import Path
import json
from PIL import Image,ImageChops
r=Path.cwd();doc=r/'Assets/_GranblueFantasyRelinkStudy/Documentation/Source';data=json.loads((doc/'unity_import.json').read_text(encoding='utf-8'));source=json.loads((doc/'materials.json').read_text(encoding='utf-8'));textures=data['textures']
for mat in data['materials']:
 original=source[mat['source']]['materials'][mat['index']];maps={t['hash']:t['name'].lower() for t in original['textures']}
 if mat['shader']==2:
  mat['albedo']=textures.get(maps.get('637a19f3',''),'');mat['conjunctiva']=textures.get(maps.get('aedb57ae',''),'');mat['eyemask']=textures.get(maps.get('1ee34406',''),'')
 mro=textures.get(maps.get('63c1ed71',''),'')
 if mro:
  im=Image.open(r/mro).convert('RGBA');mr,rough,occ,_=im.split();output=r/mro.replace('.png','_unitymask.png')
  if not output.exists():Image.merge('RGBA',(mr,occ,Image.new('L',im.size,0),ImageChops.invert(rough))).save(output)
  mat['metallicGloss']=str(output.relative_to(r)).replace('\\','/')
(doc/'unity_import.json').write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
