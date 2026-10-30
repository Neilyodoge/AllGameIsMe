"""Decode material constant buffers using reflection preserved in original DXBC shaders."""
from pathlib import Path
import json,re
r=Path(__file__).resolve().parents[2]
doc=r/'Assets/_GranblueFantasyRelinkStudy/Documentation/Folca'
raw=json.loads((r/'RecoveredArt/GranblueFantasyRelink/Folca/materials.json').read_text())
staged=json.loads((doc/'unity_import.json').read_text(encoding='utf8'))
schemas={}
for kind,name in {21:'ps_uberenv',22:'ps_uberenv_layer2',23:'ps_uberenv_layer2_plantpivotpainter',19:'ps_plantshake',26:'ps_uberenv_plantpivotpainter',5:'ps_charactermetallookdev'}.items():
 text=(r/f'RecoveredArt/GranblueFantasyRelink/Folca/Shaders/{name}.pso.asm').read_text()
 block=text.split('// cbuffer ParamBuffer')[1].split('// }')[0]
 schemas[kind]=re.findall(r'//\s+(float[234]?|bool|int) (\w+);\s*// Offset:\s*(\d+) Size:\s*(\d+)',block)
rows=[]
for row in staged['materials']:
 kind=row['shader']
 if kind not in schemas:continue
 table=raw[row['source']];mat=table['materials'][row['index']]
 buf=table['buffers'][mat['constant_buffer_indices'][0]]
 params={}
 for typ,name,offset,size in schemas[kind]:
  i,n=int(offset)//4,int(size)//4
  values=buf['floats'][i:i+n] if typ.startswith('float') else buf['uints'][i:i+n]
  if len(values)!=n:raise ValueError((row['name'],name,len(buf['floats'])))
  params[name]=values if n>1 else values[0]
 textures={}
 for t in mat['textures']:
  p=staged['textures'].get(t['name'].lower(),'')
  if t['hash'] in ['adba7c37','b55d7961','fb542b74'] and Path(p).stem in ['pre_flatnorm','pre_normalmap']:p=p.replace('.png','_nrm.png')
  textures[t['hash']]=p
 rows.append(dict(name=row['name'],kind=kind,parameters=params,textures=textures,alphaClip=row['alphaClip'],twoSided=row['twoSided'],source=row['source'],shadow=row['shadow']))
(doc/'render_materials.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf8')
print('Decoded original shader parameters:',len(rows))

