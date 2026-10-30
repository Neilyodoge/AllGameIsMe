from pathlib import Path
import json,sys
r=Path.cwd();sys.path.insert(0,str(r/'Tools/Granblue'));from granblue_archive import Archive;from granblue_formats import material
arc=Archive('D:/game/steam/steamapps/common/Granblue Fantasy Relink');doc=r/'Assets/_GranblueFantasyRelinkStudy/Documentation/Source';raw=r/'RecoveredArt/GranblueFantasyRelink/Raw';m=json.loads((doc/'extraction_manifest.json').read_text());mats=json.loads((doc/'materials.json').read_text());extra=[];selected=set();tiles={}
for model in ['fp0000','fp0100','fp0200','fp0300','fp0400','fp0500','fp0600','fn0000']:
 base=f'model/{model[:2]}/{model}/{model}';paths=[base+'.minfo',base+'.skeleton',f'model/{model[:2]}/{model}/vars/0.mmat',f'model_streaming/lod0/{model}.mmesh']
 for p in paths:arc.entry(p);selected.add(p)
 matpath=paths[2];table=material(arc.read(matpath));mats[matpath]=table
 names={t['name'].lower() for mat in table['materials'] for t in mat['textures']}
 for p in arc.paths:
  if p.startswith('texture/') and Path(p).stem in names and '/2k/' not in p:selected.add(p)
 for mat in table['materials']:
  if mat['granite']:
   g=mat['granite'];tiles.setdefault(g['tile_set'],set()).update(g['page_file'])
 extra.append(model)
rows=arc.export(selected,raw);m['models']=sorted(set(m['models']+extra));m['files']+=rows;(doc/'extraction_manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2),encoding='utf-8');(doc/'materials.json').write_text(json.dumps(mats,ensure_ascii=False,indent=2),encoding='utf-8')
for tile,hashes in tiles.items():
 req=r/f'Tools/Granblue/TexturePlans/{tile}_faces.json';req.write_text(json.dumps(sorted(hashes)))
print('FACE_MODELS',extra,'texture tiles',tiles)
