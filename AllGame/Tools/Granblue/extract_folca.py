"""Extract Folca's source subphase and all referenced static room layouts."""
import json,re,sys,struct,collections,subprocess
from pathlib import Path
from granblue_archive import Archive,ROOT
from granblue_formats import decode_msg,walk,layout,material,FB
SOURCE='D:/game/steam/steamapps/common/Granblue Fantasy Relink'
RAW=ROOT/'RecoveredArt/GranblueFantasyRelink/Raw'
DOC=ROOT/'RecoveredArt/GranblueFantasyRelink/Folca'
arc=Archive(SOURCE);object_aliases={x.value(0):x.value(2) for x in FB(arc.read('system/objread/info.objread')).vector(0)};selected=set();missing=set();models=set();static=[]
def add(p):
 p=p.replace('.yml','.msg').lower()
 if p in arc.paths:selected.add(p);return True
 missing.add(p);return False
def bxm(b):
 nc,dc=struct.unpack_from('>HH',b,8);off=16+nc*8;start=off+dc*4
 def s(i):return '' if i==65535 else b[start+i:b.index(b'\0',start+i)].decode('cp932')
 def node(i):
  count,first,attrs,di=struct.unpack_from('>HHHH',b,16+i*8);pairs=[tuple(s(x) for x in struct.unpack_from('>HH',b,off+4*j)) for j in range(di,di+attrs+1)]
  return dict(tag=pairs[0][0],text=pairs[0][1],attributes=dict(pairs[1:]),children=[node(j) for j in range(first,first+count)])
 return node(0)
sub=bxm(arc.read('phc/pc00/pc00_sub.bxm'));settings={x['tag']:x['text'] for x in sub['children'][0]['children']};rooms=settings['RoomNo'].split()
for room in rooms:
 p=f'stc/{room}/{room}.layout2'
 if p not in arc.paths:continue
 add(p)
 for row in layout(arc.read(p)):
  row.update(room=room,source_layout=p,model=row['name'][:6]);resolved=object_aliases.get(row['object_id'],row['object_id']);prefix={1:'pl',10:'np',12:'bg',13:'bh',15:'ba'}.get(resolved>>16,row['model'][:2]);row['source_model_alias']=row['model'];row['model']=f'{prefix}{resolved&65535:04x}';models.add(row['model']);static.append(row)
for p in arc.paths:
 if p.startswith(('layout/pc00/','filter/pc00/','phc/pc00/','skycube/pc00/','skycube/irradiance/pc00/','quest/101000/')) and not any(x in p for x in ['placement_ex','placement_fate','placement_main_10b000','debug_']):add(p)
 if p.startswith('stc/') and p.split('/')[1] in rooms and p.endswith(('.col','.list','.lst','.bxm')):add(p)
for room in rooms:add(f'layout/room/{room}.scene.msg')
for p in ['system/camera/data/default.msg','system/camera/data/pl0000_town.msg','system/objread/info.objread']:add(p)
# Preserve all source actors and stage groups; activation is evaluated separately from extraction.
actors=[];aliases={x.value(0):x.value(2) for x in FB(arc.read('system/objread/info.objread')).vector(0)}
for path in sorted(selected):
 if not ('placement' in path and path.endswith('.msg')):continue
 def visit(node,chain=[]):
  for typ,v in node.items():
   if not isinstance(v,dict):continue
   uid=v.get('mUuid',[0,0])[1]
   if typ=='PlacementInfo':
    values=[x['Element'] for x in v.get('values_',[])];kind=v['memberType_'];model=None
    if kind==7 and values:
     alias=0x010a0000|values[0];ident=aliases.get(alias,alias);model=('pl' if ident>>16==1 else 'np')+f'{ident&65535:04x}'
    elif kind==14 and len(values)>16:
     prefix={0:'pl',6:'bg',7:'bh',8:'ba',2:'wp'}.get(values[16]);model=f'{prefix}{values[0]:04x}' if prefix else None
    if model:
     models.add(model);actors.append(dict(model=model,uuid=str(uid),matrix=v['mLocalMatrix'],source=path,behavior=v.get('text_',''),name=v['mName'][0],values=values,group_chain=[str(x) for x in chain],active=v['mActive']))
   for c in v.get('mpChild',[]):visit(c,chain+[uid])
 visit(decode_msg(arc.read(path))['SceneHierarchy']['mRootSceneObject'])
models.update(['pl0000','fp0000','np0000','fn0000','np0100','fn0100'])
for m in list(models):
 face=('fp'+m[2:]) if m.startswith('pl') else ('fn'+m[2:]) if m.startswith('np') else None
 if face and f'model/{face[:2]}/{face}/{face}.minfo' in arc.paths:models.add(face)
valid=[]
for model in sorted(models):
 base=f'model/{model[:2]}/{model}/{model}'
 if not add(base+'.minfo'):continue
 valid.append(model)
 for ext in ['.skeleton','.sop']:
  if base+ext in arc.paths:add(base+ext)
 add(f'model/{model[:2]}/{model}/vars/0.mmat');add(f'model_streaming/lod0/{model}.mmesh')
 if model.startswith(('np','pl')):
  for ident in ['0000','0001','0010','0011','0020','0021','6000','6001','6010','6020','e000','e010']:
   p=f'{model[:2]}/{model}/{model}_{ident}.mot'
   if p in arc.paths:add(p)
# Follow explicit prefab links without importing unrelated quest phases.
seen=set()
while True:
 pending=[p for p in selected-seen if p.endswith('.msg')]
 if not pending:break
 for p in pending:
  seen.add(p)
  try:d=decode_msg(arc.read(p))
  except Exception:continue
  for n in walk(d):
   if isinstance(n.get('mFilePath'),str) and n['mFilePath']:add(n['mFilePath'])
mats={};textures=set();tiles=collections.defaultdict(set)
for p in sorted(selected):
 if not p.endswith('.mmat'):continue
 mats[p]=material(arc.read(p))
 for m in mats[p]['materials']:
  textures.update(t['name'].lower() for t in m['textures'])
  if m['granite']:tiles[m['granite']['tile_set']].update(m['granite']['page_file'])
for p in arc.paths:
 if p.startswith(('texture/4k/','texture/')) and Path(p).stem.lower() in textures and '/2k/' not in p:add(p)
DOC.mkdir(parents=True,exist_ok=True)
print('FOLCA_SELECTED',len(static),'instances',len(valid),'models',len(selected),'files',sum(arc.entry(p)[1][1] for p in selected),'bytes',flush=True)
rows=arc.export(selected,RAW)
report=dict(source=SOURCE,index_sha256=arc.sha256,phase='pc00',quest='101000',subphase=sub,settings=settings,rooms=rooms,models=valid,static_objects=static,placements=actors,files=rows,missing_dependencies=sorted(missing))
(DOC/'extraction_manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
(DOC/'materials.json').write_text(json.dumps(mats,indent=2),encoding='utf8')
for p in selected:
 if p.endswith('.msg'):
  try:d=decode_msg(arc.read(p))
  except Exception:continue
  dst=DOC/'Decoded'/Path(p).with_suffix('.json');dst.parent.mkdir(parents=True,exist_ok=True);dst.write_text(json.dumps(d,ensure_ascii=False,indent=2,default=lambda v:{'binary_hex':v.hex()}),encoding='utf8')
plans=DOC/'TexturePlans';plans.mkdir(exist_ok=True)
exe=ROOT/'Tools/Granblue/Runtime/dotnet10/dotnet.exe';dll=ROOT/'Tools/Granblue/GraniteBridge/bin/Release/net10.0/GraniteBridge.dll'
for tile,hashes in sorted(tiles.items()):
 gts=f'granite/4k/gts/{tile}/{tile}.gts';arc.export([gts],RAW);req=plans/f'{tile}_wanted.json';req.write_text(json.dumps(sorted(hashes)));plan=plans/f'{tile}_plan.json'
 subprocess.run([str(exe),str(dll),'plan',str(RAW/gts),str(req),str(plan)],check=True,creationflags=subprocess.CREATE_NO_WINDOW)
 data=json.loads(plan.read_text());arc.export([f'granite/4k/gts/{tile}/{page}' for page in data['pages']],RAW);print('FOLCA_TILE_READY',tile,len(data['jobs']),len(data['pages']),flush=True)
print('FOLCA_EXTRACTION_COMPLETE',flush=True)
