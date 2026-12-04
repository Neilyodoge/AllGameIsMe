"""Extract only selected map/character dependencies and convert source DDS pixels."""
import sys,json,re,posixpath,hashlib,struct,io,xml.etree.ElementTree as ET
from pathlib import Path
from PIL import Image
import numpy as np
from zfs_source import *
from vision_model import convert
C=catalog();lookup={n.lower():n for n in C};original=ROOT/'RecoveredArt/Gujian3/Original';converted=WORK/'Converted';out=ROOT/'Assets/_Gujian3Study/Art/Textures';out.mkdir(parents=True,exist_ok=True)
manifest=[];errors=[];textures={}
def get(name):
 name=lookup.get(name.lower(),name)
 if name not in C:return None
 p=original/name
 if not p.exists():extract(name,original,C)
 manifest.append(dict(source=name,**C[name],size=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
 return p

def texture(name):
 name=lookup.get(name.lower(),name)
 if name in textures:return textures[name]
 p=get(name)
 if p is None:errors.append(dict(source=name,error='Missing source texture'));return ''
 dst=out/(p.stem+'_'+hashlib.sha1(name.encode()).hexdigest()[:8]+'.png')
 try:
  if not dst.exists():
   raw=bytearray(p.read_bytes())
   if raw[84:88]==b'DX10':
    fmt=struct.unpack_from('<I',raw,128)[0]
    if fmt in (72,75,78,91,99):struct.pack_into('<I',raw,128,{72:71,75:74,78:77,91:87,99:98}[fmt])
   im=Image.open(io.BytesIO(raw)).convert('RGBA')
   if (p.stem.lower().endswith('n') or p.stem=='T_Eye_Wet_Normal'):
    a=np.array(im);xy=a[:,:,:2].astype(np.float32)/127.5-1
    a[:,:,2]=np.clip((np.sqrt(np.maximum(0,1-np.sum(xy*xy,axis=2)))*.5+.5)*255,0,255).astype(np.uint8)
    im=Image.fromarray(a)
   im.save(dst)
  target=dst.relative_to(ROOT).as_posix();textures[name]=target;return target
 except Exception as e:errors.append(dict(source=name,error=str(e)));return ''
models=[]
for p in sorted(original.rglob('*.model')):
 m=convert(p,converted/p.stem);m['source']=p.relative_to(original).as_posix()
 for mat in m['materials']:
  mat['maps']=[];mat['roles']=[]
  for ref in mat['textures']:
   name=posixpath.normpath(posixpath.join(posixpath.dirname(m['source']),ref));name=posixpath.splitext(name)[0]+'.dds'
   key=lookup.get(name.lower())
   if key is None:
    matches=[n for n in C if n.lower().endswith('/'+posixpath.basename(name).lower())]
    if len(matches)==1:key=matches[0]
   role=posixpath.splitext(ref)[0][-1].lower();mat['roles'].append(role);mat['maps'].append(texture(key or name))
 models.append(m)
converted.joinpath('models.json').write_text(json.dumps(dict(models=models),ensure_ascii=False),encoding='utf8')
r=ET.parse(WORK/'m02_elems.xml').getroot();files={x.get('index'):x.text.replace('\\','/') for x in r.find('files')}
scene=dict(instances=[],lights=[],decals=[],ibls=[],sources=[],origin=[9000,-2000,43000])
def floats(v):return [float(x) for x in v.split(',')]
for x in r.find('instances'):
 scene['instances'].append(dict(index=int(x.get('index')),source='asset/'+files[x.get('file')],model=Path(files[x.get('file')]).stem,type=x.get('type'),position=floats(x.get('pos')),rotation=floats(x.get('quat')),scale=floats(x.get('scale')),boundsMin=floats(x.get('boxmin')),boundsMax=floats(x.get('boxmax')),shadow=x.get('shadow')=='1'))
for x in r.find('lights'):
 scene['lights'].append(dict(position=floats(x.get('pos')),rotation=floats(x.get('ori')),color=floats(x.get('color')),intensity=float(x.get('mul')),range=float(x.get('radius'))*.01,angle=float(x.get('angle')),type=int(x.get('type')),shadow=x.get('light_shadow')=='1'))
for x in r.find('decals'):
 scene['decals'].append(dict(position=floats(x.get('pos')),rotation=floats(x.get('ori')),scale=floats(x.get('scale')),color=floats(x.get('color')),opacity=float(x.get('opacity')),texture=texture('asset/'+x.get('basemap').replace('\\','/'))))
for name in C:
 if name.startswith('asset/maps/m02/probers/') and name.endswith('.dds'):
  p=get(name);b=p.read_bytes();size=struct.unpack_from('<I',b,12)[0];print('CUBE',p.name,size,b[84:88].hex(),len(b))
# Preserve original action/skeleton/face data, without pretending HKA is a Unity AnimationClip.
for name in ['asset/characters/actor1/models/actor1_morphface.morph','asset/characters/actor1/anims/combat_idle.hka','asset/characters/actor1/actions/combat_idle.xml','asset/characters/actor1/anims/stand.hka']:
 get(name)
for name in ['asset/materials/textures/eye/eye_iris_001.dds','asset/materials/textures/eye/eye_sclera_001.dds','asset/materials/textures/eye/T_FemaleEyeAOMask.dds','asset/materials/textures/eye/T_Eye_Wet_Normal.dds','asset/materials/textures/hair/T_HairStrandNoise.dds']:
 texture(name)
converted.joinpath('scene.json').write_text(json.dumps(scene,ensure_ascii=False),encoding='utf8')
(WORK/'texture_mapping.json').write_text(json.dumps(textures,ensure_ascii=False),encoding='utf8')
(WORK/'dependency_report.json').write_text(json.dumps(dict(files=manifest,issues=errors),ensure_ascii=False,indent=2),encoding='utf8')
print('COMPLETE',len(models),'models',len(textures),'textures',len(scene['instances']),'instances',len(errors),'texture issues');print(list({x['source']+x['error']:x for x in errors}.values()))
