"""Selectively recover Commando's default rig, animation and pistol FX from local bundles."""
from ror_source import *
import zlib, hashlib
from UnityPy.helpers.MeshHelper import MeshHandler
from UnityPy.helpers.Tpk import get_typetree_node
from animation_curves import unpack_curves

OUT=ROOT/'Assets/_RiskOfRain2Study/Source/Commando'
OUT.mkdir(parents=True,exist_ok=True)
env,used,gen=load(['ror2-base-commando_*.bundle','static_monolith_skindefparams*.bundle'])
sf=env.find_file('CAB-4bf837b39cce7b6c703d33f1f8bfb904')
meshes={};materials={};textures={};rigs=[];evidence=[]
def write(p,d):p.write_text(json.dumps(d,ensure_ascii=False,separators=(',',':')),encoding='utf8')
def rel(p):return p.relative_to(ROOT).as_posix()
def flat(rows):return [v for row in rows for v in row]
def vec(v):return [float(v.x),float(v.y),float(v.z)]
def ref(reader):return reader.assets_file.name+'_'+str(reader.path_id)
def resolve(file,p):
 return file.objects[p['m_PathID']] if not p['m_FileID'] else env.find_file(file.externals[p['m_FileID']-1].path).objects[p['m_PathID']]
def mb(reader):
 cls,t=read_behaviour(reader,gen);evidence.append({'source':ref(reader),'type':cls,'data':t});return t
def native(reader):
 def decorate(value,node):
  if isinstance(value,dict):
   result=dict(value)
   if node.m_Version>1:result['serializedVersion']=str(node.m_Version)
   for child in node.m_Children:
    if child.m_Name in result:result[child.m_Name]=decorate(result[child.m_Name],child)
   return result
  if isinstance(value,list) and node.m_Children:
   data=next((c for c in node.m_Children[0].m_Children if c.m_Name=='data'),None)
   if data:return [decorate(v,data) for v in value]
  return value
 return decorate(reader.read_typetree(),get_typetree_node(reader.type,reader.version))
def mesh(reader):
 key=ref(reader)
 if key in meshes:return key
 m=reader.read();h=MeshHandler(m);h.process()
 d={'name':m.m_Name,'vertices':flat(h.m_Vertices),'normals':flat([n[:3] for n in h.m_Normals or []]),'uv':flat([v[:2] for v in h.m_UV0 or []]),'tangents':flat(h.m_Tangents or []),'colors':flat(h.m_Colors or []),'submeshes':[{'triangles':flat(v)} for v in h.get_triangles()]}
 if m.m_BindPose:
  d.update(bindposes=[float(getattr(v,f'e{r}{c}')) for v in m.m_BindPose for r in range(4) for c in range(4)],boneIndices=flat([list(v)+[0]*(4-len(v)) for v in h.m_BoneIndices]),boneWeights=flat([list(v)+[0]*(4-len(v)) for v in h.m_BoneWeights]))
 p=OUT/(key+'.mesh.json');write(p,d);meshes[key]=rel(p);return key
def tex(ptr):
 key=ref(ptr.deref())
 if key not in textures:
  p=OUT/(key+'.png');ptr.read().image.save(p);textures[key]=rel(p)
 return textures[key]
def mat(reader):
 key=ref(reader)
 if key in materials:return key
 m=reader.read();t=reader.read_typetree();props=t['m_SavedProperties']
 d={'name':m.m_Name,'shader':m.m_Shader.read().m_ParsedForm.m_Name,'floats':dict(props['m_Floats']),'colors':dict(props['m_Colors']),'textures':[]}
 for k,v in m.m_SavedProperties.m_TexEnvs:
  if v.m_Texture.path_id:d['textures'].append({'key':k,'path':tex(v.m_Texture),'scale':[v.m_Scale.x,v.m_Scale.y],'offset':[v.m_Offset.x,v.m_Offset.y]})
 materials[key]=d;return key
defaultMat=mat(sf.objects[-2838993158712954782])
defaultMeshes={o.read().m_Name:o for o in list(sf.objects.values()) if o.type.name=='Mesh' and o.read().m_Name in ['CommandoMesh','GunMesh','GunMesh.001']}
def rig(root,kind):
 nodes=[];rs=[]
 def walk(t,parent=-1):
  g=t.m_GameObject.read();i=len(nodes)
  nodes.append({'id':str(t.object_reader.path_id),'name':g.m_Name,'parent':parent,'position':vec(t.m_LocalPosition),'rotation':vec(t.m_LocalRotation)+[t.m_LocalRotation.w],'scale':vec(t.m_LocalScale),'active':bool(g.m_IsActive)})
  cs={c.component.deref().type.name:c.component for c in g.m_Component}
  for typ in ['SkinnedMeshRenderer','MeshRenderer','ParticleSystemRenderer','LineRenderer','TrailRenderer']:
   if typ not in cs:continue
   r=cs[typ].read();d={'node':i,'type':typ,'enabled':r.m_Enabled,'materials':[mat(p.deref()) for p in r.m_Materials if p.path_id]}
   if typ=='SkinnedMeshRenderer':
    d.update(bones=[str(b.path_id) for b in r.m_Bones],rootBone=str(r.m_RootBone.path_id))
    if r.m_Mesh.path_id:d['mesh']=mesh(r.m_Mesh.deref())
   if typ=='MeshRenderer' and 'MeshFilter' in cs and cs['MeshFilter'].read().m_Mesh.path_id:d['mesh']=mesh(cs['MeshFilter'].read().m_Mesh.deref())
   if kind=='Commando' and typ in ['MeshRenderer','SkinnedMeshRenderer']:
    d['materials']=[defaultMat]
    d['mesh']=mesh(defaultMeshes[{'6445588838037482421':'CommandoMesh','177570740276587445':'GunMesh.001','8151164597757504437':'GunMesh'}[str(r.object_reader.path_id)]])
   if typ in ['ParticleSystemRenderer','LineRenderer','TrailRenderer']:
    d['source']=native(r.object_reader)
    if typ=='ParticleSystemRenderer' and r.m_Mesh.path_id:d['particleMesh']=mesh(r.m_Mesh.deref())
   if 'ParticleSystem' in cs:d['particle']=native(cs['ParticleSystem'].deref())
   rs.append(d)
  for child in t.m_Children:walk(child.read(),i)
 if root.type.name=='GameObject':root=next(c.component.deref() for c in root.read().m_Component if c.component.deref().type.name=='Transform')
 walk(root.read());out={'kind':kind,'nodes':nodes,'renderers':rs};rigs.append(out);return out
r=rig(sf.objects[-7062781647602160715],'Commando')
paths={0:''}
for i,n in enumerate(r['nodes']):
 chain=[];j=i
 while j>0:chain.append(r['nodes'][j]['name']);j=r['nodes'][j]['parent']
 p='/'.join(reversed(chain));paths[zlib.crc32(p.encode())]=p
runtimePaths=set(paths.values());paths.update(dict(sf.objects[2785529809713344687].read_typetree()['m_TOS']))
clips=[]
ids=[5475668878081671013,5994724383704235877,-494389316137435291,254123688191737701,-7467938445729054875,2855030471192428389,-4448151737735299227,8163864565533982565,5064200091937685349,-2330310345946087579,-3667028920728862875,-9053590453204009115,3600187596921388901,3415641586668552037,1774967547813707621,7277650682463338341,-7253835747873243291,176722706296618853]
for id in ids:
 t=sf.objects[id].read_typetree();curves,err=unpack_curves(t,paths)
 missing=sorted(set(c['path'] for c in curves if c['path'] not in runtimePaths))
 if missing:raise ValueError(f'Animation paths absent: {missing}')
 p=OUT/f'clip_{id}.json';write(p,{'name':t['m_Name'],'length':t['m_MuscleClip']['m_StopTime'],'frameRate':t['m_SampleRate'],'loop':t['m_MuscleClip']['m_LoopTime'],'curves':curves})
 clips.append({'id':str(id),'name':t['m_Name'],'path':rel(p),'curveCount':len(curves),'decodeError':err})
 print('clip',t['m_Name'],len(curves),flush=True)
fire=mb(sf.objects[3318163739751701932]);body=mb(sf.objects[6483269202242923445]);dodge=mb(sf.objects[-9196967608124708567]);cam=mb(sf.objects[8357158297302821813]);skin=mb(env.find_file('CAB-4bf837b39cce7b6c703d33f1f8bfb904').objects[6846240346284232299])
mb(resolve(sf,cam['cameraParams']))
modelBase=sf.objects[-7062781647602160715].read().m_Father.deref()
evidence.append({'source':ref(modelBase),'type':'UnityEngine.Transform (ModelBase)','data':{'localPosition':vec(modelBase.read().m_LocalPosition),'note':'Camera pivot is relative to Body; the reconstruction root is at model feet'}})
for field in fire['serializedFieldsCollection']['serializedFields']:
 if field['fieldName'] in ['muzzleEffectPrefab','hitEffectPrefab','tracerEffectPrefab']:
  rig(resolve(sf,field['fieldValue']['objectValue']),field['fieldName'])
write(OUT/'manifest.json',{'rigs':rigs,'meshes':meshes,'materials':materials,'clips':clips})
DOC=ROOT/'Assets/_RiskOfRain2Study/Documentation';DOC.mkdir(exist_ok=True)
write(DOC/'commando_source.json',{'source':str(DATA),'method':'UnityPy selective original default meshes, skin, transform curves and native particles; runtime control rewritten for shooting training','unity':'2021.3.45f2','bundles':[{'name':n,'sha256':hashlib.sha256((BUNDLES/n).read_bytes()).hexdigest()} for n in sorted(used)],'evidence':evidence,'clips':clips})
print('DONE',len(rigs),'rigs',len(meshes),'meshes',len(materials),'materials',len(textures),'textures',len(used),'bundles',flush=True)
