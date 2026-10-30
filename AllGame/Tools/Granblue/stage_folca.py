"""Stage complete selected source geometry/textures atomically, keeping exact source mappings."""
import json,shutil,io,sys
from pathlib import Path
from PIL import Image,ImageChops
r=Path(__file__).resolve().parents[2];sys.path.insert(0,str(r/'Tools/Granblue'));from granblue_formats import walk
src=r/'RecoveredArt/GranblueFantasyRelink';doc=src/'Folca';dst=r/'Assets/_GranblueFantasyRelinkStudy';targetdoc=dst/'Documentation/Folca'
for folder in ['Art/Models','Art/Textures','Art/Sky','Documentation/Folca']:(dst/folder).mkdir(parents=True,exist_ok=True)
manifest=json.loads((doc/'extraction_manifest.json').read_text(encoding='utf8'));mats=json.loads((doc/'materials.json').read_text(encoding='utf8'));textures={}
def copy(f,target):
 if not target.exists() or target.stat().st_mtime<f.stat().st_mtime:
  tmp=target.with_suffix(target.suffix+'.tmp');shutil.copy2(f,tmp);tmp.replace(target)
def savepng(im,target):
 if not target.exists():
  tmp=target.with_suffix('.png.tmp');im.save(tmp,format='PNG');tmp.replace(target)
for mid in manifest['models']:copy(src/'Converted/Models'/(mid+'.fbx'),dst/'Art/Models'/(mid+'.fbx'))
for f in (src/'Converted/Granite').rglob('*.tga'):
 target=dst/'Art/Textures'/(f.stem+'.png')
 if not target.exists():savepng(Image.open(f),target)
 textures[f.stem.lower()]=str(target.relative_to(r)).replace('\\','/')
fail=[]
for f in (src/'Raw/texture').rglob('*.texture'):
 target=dst/'Art/Textures'/(f.stem+'.png')
 try:
  if not target.exists():
   b=f.read_bytes();savepng(Image.open(io.BytesIO(b[b.index(b'DDS '):])),target)
  textures[f.stem.lower()]=str(target.relative_to(r)).replace('\\','/')
 except Exception as e:fail.append(dict(file=str(f),error=str(e)))
for f in (src/'Raw/skycube/pc00').glob('*.wtb'):
 target=dst/'Art/Sky'/(f.stem+'.dds.bytes');b=f.read_bytes();target.write_bytes(b[b.index(b'DDS '):])
rows=[];unmapped=[]
for path,table in mats.items():
 mid=path.split('/')[2];report=json.loads((src/'Converted/Models'/(mid+'.json')).read_text())
 for name,index in report['material_indices'].items():
  m=table['materials'][index];maps={x['hash']:x['name'].lower() for x in m['textures']};params={x['hash']:x['value'] for x in m['params']}
  def tex(*hashes):return next((textures[maps[h]] for h in hashes if h in maps and maps[h] in textures),'')
  alb=tex('3f2b4d59','e9aea597','7d82ddea','7847f758','56c35c30')
  if not alb:alb=next((textures.get(v,'') for v in maps.values() if v.endswith(('_alb','_albd','_albedo','_col'))),'')
  if m['shader_type']==2:
   iris=tex('637a19f3');white=tex('aedb57ae')
   if iris and white:
    im=Image.open(r/iris).convert('RGBA');base=Image.open(r/white).convert('RGBA').resize(im.size);combined=Image.alpha_composite(base,im);combined.putalpha(255);out=dst/'Art/Textures'/(mid+'_'+str(index)+'_eye_albd.png');savepng(combined,out);alb=str(out.relative_to(r)).replace('\\','/')
  row=dict(model=mid,name=name,index=index,shader=m['shader_type'],subtype=m['shader_sub_type'],shadow=m['shadow_type'],albedo=alb,normal=tex('adba7c37','e752ff91','b55d7961'),mask1=tex('847a6cbd'),mask2=tex('6137ba13'),source=path,source_hash=m['material_hash'],alphaClip=bool(params.get('60f31a22',0)),twoSided=bool(params.get('d94f2821',0)),params=params)
  if row['normal'] and Path(row['normal']).stem in ('pre_flatnorm','pre_normalmap'):
   original=r/row['normal'];alias=original.with_name(original.stem+'_nrm.png');copy(original,alias);row['normal']=str(alias.relative_to(r)).replace('\\','/')
  mro=tex('7852d3fe','4905e4e4','63c1ed71','ae860ab0')
  if mro and ('_mro' in mro or '7852d3fe' in maps or '4905e4e4' in maps):
   im=Image.open(r/mro).convert('RGBA');metal,rough,occ,_=im.split();out=r/mro.replace('.png','_unitymask.png');savepng(Image.merge('RGBA',(metal,occ,Image.new('L',im.size,0),ImageChops.invert(rough))),out);row['metallicGloss']=str(out.relative_to(r)).replace('\\','/')
  if not alb and m['shader_type']!=27:unmapped.append(dict(model=mid,name=name,shader=m['shader_type'],textures=maps))
  rows.append(row)
filters={}
for p in (doc/'Decoded/filter/pc00').glob('*.json'):
 data=json.loads(p.read_text(encoding='utf8'));f=[]
 for n in walk(data):
  if n.get('NodeType')!='Attribute':continue
  arr=n.get('Keys',{}).get('Array',[]);vec=[c['Node'].get('Keys',{}).get('Array',[]) for c in n.get('Children',[])];vec=[x[0][2] for x in vec if x];f.append(dict(type=n.get('ObjectType'),property=n.get('Attribute'),value=arr[0][2] if arr else vec,source=n.get('IncompatibleValue')))
 filters[p.name]=f
active=[]
for fn in ['placement.scene','placement_main.scene']:
 data=json.loads((doc/'Decoded/layout/pc00'/(fn+'.json')).read_text(encoding='utf8'));groups={};worlds={}
 for n in walk(data):
  if 'PlacementController' in n:
   c=n['PlacementController']
   for v in c.get('startGroups_',[]):groups[str(v['Element'])]=c['startOn_']
 def visit(node,parent=[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1]):
  for typ,v in node.items():
   if not isinstance(v,dict):continue
   local=v.get('mLocalMatrix',parent);world=[sum(parent[k*4+row]*local[col*4+k] for k in range(4)) for col in range(4) for row in range(4)] if v.get('mInheritanceTransform')!='InheritNone' else local
   worlds[str(v.get('mUuid',[0,0])[1])]=world
   for c in v.get('mpChild',[]):visit(c,world)
 visit(data['SceneHierarchy']['mRootSceneObject'])
 for actor in manifest['placements']:
  if not actor['source'].endswith('/'+fn+'.msg'):continue
  if any(groups.get(i,False) for i in actor['group_chain']) and not any(groups.get(i)==False for i in actor['group_chain']):
   actor=dict(actor);actor['world_matrix']=worlds[actor['uuid']];actor['motion']=f"{actor['values'][16]:04x}" if len(actor['values'])>16 else '0000';actor['motion']='e000' if actor['model']=='np1600' and actor['motion']=='0000' else actor['motion'];active.append(actor)
for f in (src/'Converted/Motions').rglob('*.fbx'):
 target=dst/'Art/Motions'/f.parent.name/f.name;target.parent.mkdir(parents=True,exist_ok=True);copy(f,target)
out=dict(active_placements=active,models=manifest['models'],static_objects=manifest['static_objects'],placements=manifest['placements'],materials=rows,textures=textures,texture_failures=fail,filters=filters,settings=manifest['settings'],camera=json.loads((doc/'Decoded/system/camera/data/pl0000_town.json').read_text())['CameraData'])
(targetdoc/'unity_import.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding='utf8')
(targetdoc/'unmapped_materials.json').write_text(json.dumps(unmapped,indent=2),encoding='utf8')
for name in ['extraction_manifest.json','materials.json']:copy(doc/name,targetdoc/name)
print('STAGED_FOLCA',len(manifest['models']),len(textures),'textures',len(rows),'materials','unmapped',len(unmapped),'failures',len(fail),flush=True)
