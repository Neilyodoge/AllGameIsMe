"""Stage source-derived assets for Unity; no generated replacement artwork."""
from pathlib import Path
import json, shutil, struct, io, sys
from PIL import Image
root=Path(__file__).resolve().parents[2]; sys.path.insert(0,str(root/'Tools/Granblue'))
from granblue_formats import walk
src=root/'RecoveredArt/GranblueFantasyRelink'; dst=root/'Assets/_GranblueFantasyRelinkStudy'; doc=dst/'Documentation/Source'
for folder in ['Art/Models','Art/Textures','Art/Sky','Art/Motions','Editor','Scripts','Shaders','Scenes','Prefabs','Rendering']:(dst/folder).mkdir(parents=True,exist_ok=True)
for f in (src/'Converted/Models').glob('*.fbx'):
 target=dst/'Art/Models'/f.name
 if not target.exists() or target.stat().st_mtime<f.stat().st_mtime:shutil.copy2(f,target)
textures={}; failures=[]
for f in (src/'Converted/Granite').rglob('*.tga'):
 target=dst/'Art/Textures'/(f.stem+'.png')
 if not target.exists():Image.open(f).save(target)
 textures[f.stem.lower()]=str(target.relative_to(root)).replace('\\','/')
for f in (src/'Raw/texture').rglob('*.texture'):
 try:
  target=dst/'Art/Textures'/(f.stem+'.png')
  if not target.exists():
   data=f.read_bytes();offset=data.find(b'DDS ');im=Image.open(io.BytesIO(data[offset:]));im.save(target)
  textures[f.stem.lower()]=str(target.relative_to(root)).replace('\\','/')
 except Exception as e:failures.append(dict(file=str(f),error=str(e)))
for f in (src/'Raw/skycube').rglob('*.wtb'):
 data=f.read_bytes();offset=data.find(b'DDS ');(dst/'Art/Sky'/(f.stem+'.dds.bytes')).write_bytes(data[offset:])
manifest=json.loads((doc/'extraction_manifest.json').read_text(encoding='utf-8'));mats=json.loads((doc/'materials.json').read_text(encoding='utf-8'))
matrows=[]
for source,table in mats.items():
 model=source.split('/')[2];report=json.loads((src/'Converted/Models'/(model+'.json')).read_text());
 for name,index in report['material_indices'].items():
  m=table['materials'][index];maps={t['hash']:t['name'] for t in m['textures']}
  def tex(hash):return textures.get(maps.get(hash,'').lower(),'')
  albedo=tex('3f2b4d59')
  if not albedo:
   albedo=next((textures.get(t['name'].lower(),'') for t in m['textures'] if t['name'].lower().endswith(('_alb','_albd','_albedo','_col'))),'')
  matrows.append(dict(model=model,name=name,index=index,shader=m['shader_type'],subtype=m['shader_sub_type'],shadow=m['shadow_type'],albedo=albedo,normal=tex('adba7c37'),mask1=tex('847a6cbd'),mask2=tex('6137ba13'),source=source,source_hash=m['material_hash']))
placement=json.loads((doc/'Decoded/layout/p800/placement_main.scene.json').read_text(encoding='utf-8')); actorids={a['uuid']:a for a in manifest['placements']};placed=[]
def traverse(node,chain=[]):
 for typ,v in node.items():
  if not isinstance(v,dict):continue
  uid=v.get('mUuid',[0,0])[1]
  if uid in actorids:
   a=dict(actorids[uid]);a.update(uuid=str(uid),group_chain=[str(x) for x in chain],behavior=v.get('text_',''));placed.append(a)
  for c in v.get('mpChild',[]):traverse(c,chain+[uid])
traverse(placement['SceneHierarchy']['mRootSceneObject'])
filters={}
for p in (doc/'Decoded/filter/p800').glob('*.json'):
 data=json.loads(p.read_text(encoding='utf-8'));rows=[]
 for n in walk(data):
  if n.get('NodeType')!='Attribute':continue
  arr=n.get('Keys',{}).get('Array',[]);vec=[c['Node'].get('Keys',{}).get('Array',[]) for c in n.get('Children',[])];vec=[x[0][2] for x in vec if x]
  rows.append(dict(type=n.get('ObjectType'),property=n.get('Attribute'),value=arr[0][2] if arr else vec,source=n.get('IncompatibleValue')))
 filters[p.name]=rows
out=dict(models=manifest['models'],static_objects=manifest['static_objects'],placements=placed,materials=matrows,textures=textures,texture_failures=failures,filters=filters)
(doc/'unity_import.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(dict(models=len(manifest['models']),textures=len(textures),materials=len(matrows),no_albedo=[(m['model'],m['name']) for m in matrows if not m['albedo']],failures=failures),ensure_ascii=False))
