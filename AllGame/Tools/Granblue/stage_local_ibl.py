"""Export Folca's baked local IBL by the exact source scene-object UUIDs."""
from pathlib import Path
import json,sys,hashlib,struct
import numpy as np
r=Path(__file__).resolve().parents[2];sys.path.insert(0,str(r/'Tools/Granblue'))
from granblue_archive import Archive
arc=Archive('D:/game/steam/steamapps/common/Granblue Fantasy Relink')
base=r/'RecoveredArt/GranblueFantasyRelink';dst=r/'Assets/_GranblueFantasyRelinkStudy/Art/LocalIBL';dst.mkdir(parents=True,exist_ok=True)
rows=[];skipped=[]
def walk(wrapper,parent,active,path):
 kind,o=next(iter(wrapper.items()))
 if not isinstance(o,dict):return
 matrix=np.array(o.get('mLocalMatrix',np.eye(4).flatten(order='F'))).reshape(4,4,order='F')
 world=parent@matrix
 enabled=active and o.get('mActive',True) and o.get('forPC_',True)
 if kind=='LocalIBLSceneObject':
  key=''.join(f'{u:x}' for u in o['mUuid'])
  row=dict(name=o['mName'][0],uuid=key,scene=path,worldMatrix=world.flatten(order='F').tolist(),active=enabled,
   blend=o['_blendRate'],intensity=o['intensity_'],diffuse=o['_diffuseRate'][:4],specular=o['_specularRate'][:4],
   specularIntensity=o['specularIntensity_'],roughnessOffset=o['specularRoughnessOffset_'],useGlobal=o['useTexGlobalIBL_'])
  if enabled:
   for role,p in [('diffuse',f'localibl/irradiance/{key}_irradiance.wtb'),('specular',f'localibl/{key}.wtb')]:
    b=arc.read(p);raw=base/'Raw'/p;raw.parent.mkdir(parents=True,exist_ok=True);raw.write_bytes(b)
    dds=b[b.index(b'DDS '):];target=dst/f'{key}_{role}.dds.bytes';target.write_bytes(dds)
    row[role+'File']=str(target.relative_to(r)).replace('\\','/')
    row[role+'SourceSha256']=hashlib.sha256(b).hexdigest()
    row[role+'Sha256']=hashlib.sha256(dds).hexdigest()
    row[role+'Size']=struct.unpack_from('<I',dds,16)[0];row[role+'Format']=struct.unpack_from('<I',dds,128)[0]
   rows.append(row)
  else:skipped.append(row)
 for child in o.get('mpChild',[]):walk(child,world,enabled,path)
for filename in ['redtown_localibl_00.scene.json','church_localibl_00.scene.json']:
 path='layout/pc00/'+filename;d=json.loads((base/'Folca/Decoded'/path).read_text(encoding='utf8'))
 walk(d['SceneHierarchy']['mRootSceneObject'],np.eye(4),True,path)
# Smallest influence volumes take priority; retain source order as a stable tie-break.
rows.sort(key=lambda o:abs(np.linalg.det(np.array(o['worldMatrix']).reshape(4,4,order='F')[:3,:3])))
b=arc.read('system/ibl/brdf.wtb');dds=b[b.index(b'DDS '):]
(base/'Raw/system/ibl').mkdir(parents=True,exist_ok=True)
(base/'Raw/system/ibl/brdf.wtb').write_bytes(b);(dst/'brdf.dds.bytes').write_bytes(dds)
out=dict(indexSha256=arc.sha256,probes=rows,skippedInactive=skipped,
 brdf=dict(source='system/ibl/brdf.wtb',sourceSha256=hashlib.sha256(b).hexdigest(),ddsSha256=hashlib.sha256(dds).hexdigest()),
 note='Cube projection and fade derived from localiblcs.cso; overlapping-volume ordering awaits source runtime verification.')
(r/'Assets/_GranblueFantasyRelinkStudy/Documentation/Folca/local_ibl.json').write_text(json.dumps(out,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(dict(active=len(rows),inactive=len(skipped),formats=sorted(set((o['diffuseSize'],o['diffuseFormat'],o['specularSize'],o['specularFormat']) for o in rows)))))
