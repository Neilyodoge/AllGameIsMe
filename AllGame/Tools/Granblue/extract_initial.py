"""Select the source p800 prologue dependencies. Never substitutes another game."""
import json,re,sys
from pathlib import Path
from granblue_archive import Archive,ROOT
from granblue_formats import decode_msg,walk,layout,material,FB
SOURCE='D:/game/steam/steamapps/common/Granblue Fantasy Relink'
OUT=ROOT/'RecoveredArt/GranblueFantasyRelink/Raw'
DOC=ROOT/'Assets/_GranblueFantasyRelinkStudy/Documentation/Source'

def main():
 arc=Archive(SOURCE);selected=set();missing=set();models=set();actors=[]
 def add(p):
  p=p.replace('\\','/').lower().replace('.yml','.msg')
  if p in arc.paths:selected.add(p);return True
  missing.add(p);return False
 for p in arc.paths:
  if (p.startswith(('layout/p800/','filter/p800/','ph8/p800/','quest/100000/','st8/r801/','system/fsm/quest/quest_100000_')) and not any(x in p for x in ['multi','endlessmode','fate'])) or p in ['layout/room/r801.scene.msg','system/objread/info.objread','system/objread/append.objread','system/fsm/badeck/badeck_prologue_fsm_ingame.msg']:add(p)
 static=layout(arc.read('st8/r801/r801.layout2'))
 for obj in static:
  match=re.match(r'([a-z]{2}[0-9a-f]{4})',obj['name'])
  if match:obj['model']=match[1];models.add(match[1])
 aliases={t.value(0):t.value(2) for t in FB(arc.read('system/objread/info.objread')).vector(0)}
 lists={t.value(0):t.value(1) for t in FB(arc.read('system/objread/info.objread')).vector(0)}
 # Source quest activates several placement groups over time; keep all of them.
 for node in walk(decode_msg(arc.read('layout/p800/placement_main.scene.msg'))):
  if 'PlacementInfo' not in node:continue
  obj=node['PlacementInfo'];values=[v['Element'] for v in obj.get('values_',[])];kind=obj['memberType_']
  if not values:continue
  if kind==14:
   prefix={0:'pl',6:'bg',7:'bh',8:'ba'}.get(values[16] if len(values)>16 else -1)
   if prefix is None:raise ValueError(('Unresolved source model category',values))
   model=f'{prefix}{values[0]:04x}'
  elif kind==1:model=f'em{values[0]:04x}'
  elif kind==7:
   ident=0x010a0000|values[0];resolved=aliases.get(ident,ident);prefix='pl' if resolved>>16==1 else 'np';model=f'{prefix}{resolved&65535:04x}'
   listid=lists.get(ident,ident)&65535;add(f'np/np{listid:04x}/np{listid:04x}.lst')
  else:continue
  models.add(model);actors.append(dict(model=model,member_type=kind,values=values,matrix=obj['mLocalMatrix'],uuid=obj['mUuid'][1],active=obj['mActive']))
 # Two selectable captains, source NPC Lyria and Vyrn; the crew models come from objread redirects.
 models.update(['pl0000','pl0100','np0000','np0100'])
 # Follow explicit scene-prefab references and dependency lists, retaining source case as normalized archive paths.
 examined=set()
 while True:
  pending=[p for p in selected if p not in examined and p.endswith(('.msg','.lst'))]
  if not pending:break
  for p in pending:
   examined.add(p)
   if p.endswith('.lst'):
    for line in arc.read(p).decode('utf-8',errors='replace').splitlines():
     if '/' in line:add(line)
   else:
    try:d=decode_msg(arc.read(p))
    except Exception:continue
    for row in walk(d):
     if isinstance(row.get('mFilePath'),str):add(row['mFilePath'])
 for model in sorted(models):
  base=f'model/{model[:2]}/{model}/{model}'
  if not add(base+'.minfo'):continue
  for ext in ['.skeleton','.sop']:
   if base+ext in arc.paths:add(base+ext)
  add(f'model/{model[:2]}/{model}/vars/0.mmat');add(f'model_streaming/lod0/{model}.mmesh')
  for p in arc.paths:
   if p.startswith(f'{model[:2]}/{model}/') and p.endswith(('.col','.mot','.lst','.bxm')):add(p)
 mats={};texture_names=set();tiles=set();page_ids=set()
 for p in sorted(selected):
  if not p.endswith('.mmat'):continue
  mats[p]=material(arc.read(p))
  for m in mats[p]['materials']:
   texture_names.update(t['name'].lower() for t in m['textures'])
   if m['granite']:
    tiles.add(m['granite']['tile_set']);page_ids.update((m['granite']['tile_set'],x) for x in m['granite']['page_file'])
 for tile in tiles:add(f'granite/4k/gts/{tile}/{tile}.gts')
 for tile,page in page_ids:add(f'granite/4k/gts/{tile}/{tile}_{page}.gtp')
 for p in arc.paths:
  if p.startswith(('texture/4k/','texture/')) and Path(p).stem.lower() in texture_names and '/2k/' not in p:add(p)
  if p.startswith(('skycube/p800/','skycube/irradiance/p800/','localibl/p800/')):add(p)
 print(json.dumps(dict(models=len(models),files=len(selected),bytes=sum(arc.entry(p)[1][1] for p in selected),missing=len(missing))),flush=True)
 OUT.mkdir(parents=True,exist_ok=True);DOC.mkdir(parents=True,exist_ok=True)
 rows=arc.export(selected,OUT)
 report=dict(source=SOURCE,index_sha256=arc.sha256,quest='100000',phase='p800',rooms=['r800','r801'],initial_player_position=[-2.91,0.37,28.10],initial_player_yaw=-128.69,models=sorted(models),static_objects=static,placements=actors,missing_dependencies=sorted(missing),files=rows)
 (DOC/'extraction_manifest.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
 (DOC/'materials.json').write_text(json.dumps(mats,ensure_ascii=False,indent=2),encoding='utf-8')
 for p in sorted(selected):
  if p.endswith('.msg'):
   try:d=decode_msg(arc.read(p))
   except Exception:continue
   dest=DOC/'Decoded'/Path(p).with_suffix('.json');dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf-8')
 print('EXTRACTION_COMPLETE',len(rows),'missing',sorted(missing),flush=True)
if __name__=='__main__':main()
