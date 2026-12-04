"""Selectively inspect source material templates and compiled Direct3D shaders."""
import sys,re,json,struct,ctypes,hashlib
from pathlib import Path
from zfs_source import *
TARGET=WORK/'Shaders';TARGET.mkdir(parents=True,exist_ok=True)
C=catalog();index=[]
for name in C:
 if not (name.startswith('asset/materials/shader_cache/') and name.endswith('.sc')):continue
 b=read(name,C);strings=sorted(set(s.decode('ascii') for s in re.findall(rb'[\x20-\x7e]{5,}',b) if s.startswith((b'ps',b'vs',b'Tex',b'Spec',b'cb'))))
 index.append(dict(source=name,size=len(b),strings=strings))
 if any(any(k in s for k in ['RootColor','IrisArgs','psCb2','FuzzColor','psCbArgs4']) for s in strings):(TARGET/Path(name).name).write_bytes(b)
(TARGET/'cache-index.json').write_text(json.dumps(index),encoding='utf8')
for name in C:
 if name.startswith('asset/materials/template/Gujian3/Character/') and name.endswith('.luac'):
  (TARGET/Path(name).name).write_bytes(read(name,C))
for label in ['GeometryShading','LightingShading','DeferredShading','ForwardShading']:
 name='data/Vision/Base/Shaders/Aurogon/'+label+'.Shaderbin/DX11.vShaderBin';b=read(name,C);(TARGET/(label+'.vShaderBin')).write_bytes(b);print(label,len(b),'DXBC',b.count(b'DXBC'))
print('Indexed',len(index),'cache shaders; selected',len(list(TARGET.glob('*.sc'))))
