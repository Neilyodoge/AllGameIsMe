"""Selective original Duckov character/weapon/animation recovery; no game code execution."""
from pathlib import Path
import sys,json,zlib,hashlib
B=Path(__file__).resolve().parent;P=B.parents[1]
sys.path.insert(0,str(P/'Temp/DuckovWork/PythonDeps'))
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from original_typetree import create_generator,read_behaviour
from animation_curves import unpack_curves
D=Path('D:/game/steam/steamapps/common/Escape from Duckov/Duckov_Data')
O=P/'Assets/_DuckovStudy/Art/CombatSource';O.mkdir(parents=True,exist_ok=True)
env=UnityPy.load(str(D/'resources.assets'));objs=env.file.objects
gen=create_generator(D,env.file.unity_version)
meshes={};mats={};textures={};rigs=[];evidence=[]
def write(path,data):path.write_text(json.dumps(data,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
def vec(v):return [float(v.x),float(v.y),float(v.z)]
def flat(v):return [x for a in v for x in a]
def mb(id):
 cls,t=read_behaviour(objs[id],gen);evidence.append({'id':id,'type':cls,'data':t});return t
def mesh(ptr):
 if not ptr.path_id:return ''
 key=str(ptr.path_id)
 if key in meshes:return key
 m=ptr.read();h=MeshHandler(m);h.process()
 data={'id':ptr.path_id,'name':m.m_Name,'vertices':flat(h.m_Vertices),'normals':flat([n[:3] for n in h.m_Normals or []]),'uv':flat(h.m_UV0 or []),'tangents':flat(h.m_Tangents or []),'colors':flat(h.m_Colors or []),'submeshes':[{'triangles':flat(t)} for t in h.get_triangles()]}
 if m.m_BindPose:
  data.update(bindposes=[float(getattr(v,f'e{r}{c}')) for v in m.m_BindPose for r in range(4) for c in range(4)],boneIndices=flat([list(v)+[0]*(4-len(v)) for v in h.m_BoneIndices]),boneWeights=flat([list(v)+[0]*(4-len(v)) for v in h.m_BoneWeights]))
 write(O/f'mesh_{key}.json',data);meshes[key]=str((O/f'mesh_{key}.json').relative_to(P)).replace('\\','/');return key
def tex(ptr):
 key=f'{ptr.assets_file.name}_{ptr.path_id}' if False else f'{ptr.deref().assets_file.name}_{ptr.path_id}'
 if key in textures:return textures[key]
 t=ptr.read();path=O/f'{key}.png';t.image.save(path)
 textures[key]=str(path.relative_to(P)).replace('\\','/');return textures[key]
def mat(ptr):
 key=str(ptr.path_id)
 if key in mats:return key
 m=ptr.read();t=m.object_reader.read_typetree();s=m.m_Shader.read()
 props=t['m_SavedProperties'];d={'id':ptr.path_id,'name':m.m_Name,'shader':s.m_ParsedForm.m_Name,'floats':dict(props['m_Floats']),'colors':dict(props['m_Colors']),'textures':[]}
 for k,v in m.m_SavedProperties.m_TexEnvs:
  if v.m_Texture.path_id:d['textures'].append({'key':k,'path':tex(v.m_Texture),'scale':[v.m_Scale.x,v.m_Scale.y],'offset':[v.m_Offset.x,v.m_Offset.y]})
 mats[key]=d;return key
def native(reader):
 from UnityPy.helpers.Tpk import get_typetree_node
 def decorate(value,node):
  if isinstance(value,dict):
   result=dict(value)
   if node.m_Version>1:result['serializedVersion']=str(node.m_Version)
   for child in node.m_Children:
    if child.m_Name in result:result[child.m_Name]=decorate(result[child.m_Name],child)
   return result
  if isinstance(value,list) and node.m_Children:
   array=node.m_Children[0]
   data=next((c for c in array.m_Children if c.m_Name=='data'),None)
   if data:return [decorate(v,data) for v in value]
  return value
 return decorate(reader.read_typetree(),get_typetree_node(reader.type,reader.version))

def rig(gid,kind):
 records=[];renderers=[];ai=-1
 def walk(t,parent=-1):
  nonlocal ai
  g=t.m_GameObject.read();i=len(records)
  records.append({'id':t.object_reader.path_id,'go':g.object_reader.path_id,'name':g.m_Name,'parent':parent,'position':vec(t.m_LocalPosition),'rotation':vec(t.m_LocalRotation)+[t.m_LocalRotation.w],'scale':vec(t.m_LocalScale),'active':bool(g.m_IsActive)})
  cs={c.component.deref().type.name:c.component for c in g.m_Component}
  if 'Animator' in cs and ai<0:ai=i
  for typ in ['MeshRenderer','SkinnedMeshRenderer','ParticleSystemRenderer','TrailRenderer','LineRenderer','SpriteRenderer']:
   if typ not in cs:continue
   r=cs[typ].read();v={'id':r.object_reader.path_id,'node':i,'type':typ,'materials':[mat(m) for m in r.m_Materials if m.path_id],'enabled':r.m_Enabled}
   if typ=='MeshRenderer' and 'MeshFilter' in cs:v['mesh']=mesh(cs['MeshFilter'].read().m_Mesh)
   if typ=='SkinnedMeshRenderer':v.update(mesh=mesh(r.m_Mesh),bones=[x.path_id for x in r.m_Bones],rootBone=r.m_RootBone.path_id)
   if typ=='SpriteRenderer' and r.m_Sprite.path_id:
    s=r.m_Sprite.read();path=O/f'sprite_{r.m_Sprite.path_id}.png';s.image.save(path);v.update(sprite=str(path.relative_to(P)).replace('\\','/'),ppu=s.m_PixelsToUnits,pivot=[s.m_Pivot.x,s.m_Pivot.y],color=[r.m_Color.r,r.m_Color.g,r.m_Color.b,r.m_Color.a])
   if typ in ['ParticleSystemRenderer','TrailRenderer','LineRenderer']:v['source']=native(r.object_reader)
   if typ=='ParticleSystemRenderer' and r.m_Mesh.path_id:v['particleMesh']=mesh(r.m_Mesh)
   if 'ParticleSystem' in cs:v['particle']=native(cs['ParticleSystem'].deref())
   renderers.append(v)
  for c in t.m_Children:walk(c.read(),i)
 g=objs[gid].read();t=next(c.component.read() for c in g.m_Component if c.component.deref().type.name=='Transform');walk(t)
 d={'id':gid,'kind':kind,'nodes':records,'renderers':renderers,'animatorNode':ai};rigs.append(d);return d

custom={i:mb(i) for i in [76353,76366,76377,76376,76380,76348,76349]}
faceData=custom[76353];part_cache={}
for gid,kind,faceid,modelid in [(9168,'Player',76366,113014),(8048,'Scav',76377,110701),(8048,'Prison',76376,110701),(8048,'PrisonBoss',76380,110701)]:
 r=rig(gid,kind);model=mb(modelid);face=mb(model['customFace']['m_PathID']);r['model']=model;r['face']=face;r['faceSettings']=json.loads(json.dumps(custom[faceid]['settings']));r['faceSourceId']=faceid;r['parts']=[]
 if kind=='Player':
  # This build's default eye 0 is an empty template and mouth 0 has a null mesh.
  # Use a populated eye variant and the original Duck_Beak for the empty mouth mesh.
  r['faceSettings']['eyeID']=1
  r['faceSettings']['mouthID']=2
  r['facePartOverrides']={'eyeID':1,'mouthID':2,'reason':'default eye and mouth 0 are empty; use original populated eye 1 and duck mouth 2 with its authored transform'}
 for name,plural,util,mirror in [('hair','hairs','hairPart',False),('eye','eyes','eyePart',False),('eyebrow','eyebrows','eyebrowPart',False),('mouth','mouths','mouthPart',False),('tail','tails','tailPart',False),('foot','foots','footLPart',False),('foot','foots','footRPart',True),('wing','wings','wingLPart',False),('wing','wings','wingRPart',True)]:
  id=r['faceSettings'][name+'ID'];ref=next(v['part']['m_PathID'] for v in faceData[plural]['parts'] if v['id']==id)
  if ref not in part_cache:
   pd=mb(ref);pr=rig(pd['m_GameObject']['m_PathID'],f'Part_{ref}');pr['part']=pd;part_cache[ref]=pr['kind']
  r['parts'].append({'kind':part_cache[ref],'socket':face[util]['socket']['m_PathID'],'info':r['faceSettings'][name+'Info'],'mirror':mirror})
 if kind=='Player':
  paths={0:''}
  for i,n in enumerate(r['nodes']):
   chain=[];j=i
   while j>=0 and j!=r['animatorNode']:chain.append(r['nodes'][j]['name']);j=r['nodes'][j]['parent']
   if j==r['animatorNode']:paths[zlib.crc32('/'.join(reversed(chain)).encode())]='/'.join(reversed(chain))
  runtimePaths=set(paths.values());paths.update(dict(objs[5123].read_typetree()['m_TOS']));clips=[]
  for cid in [4925,4934,4931,4937,4920,4930,4926,4959,4960,4961]:
   tree=objs[cid].read_typetree();curves,err=unpack_curves(tree,paths)
   missing=sorted(set(c['path'] for c in curves if c['path'] not in runtimePaths));curves=[c for c in curves if c['path'] in runtimePaths]
   path=O/f'clip_{cid}.json';write(path,{'name':tree['m_Name'],'sourceId':cid,'length':tree['m_MuscleClip']['m_StopTime'],'frameRate':tree['m_SampleRate'],'loop':tree['m_MuscleClip']['m_LoopTime'],'curves':curves})
   clips.append({'id':cid,'path':str(path.relative_to(P)).replace('\\','/'),'name':tree['m_Name'],'curves':len(curves),'error':err,'authoringOnlyAbsentPaths':missing})
  print('clips',clips,flush=True)
for gid,kind in [(18433,'AK47'),(18458,'Pistol'),(25791,'Bullet'),(9646,'Hit'),(9649,'Death')]:rig(gid,kind)
presets=[{'id':i,'data':mb(i)} for i in [76520,76521,76522,76526]]
for gid in [21822,21879]:
 components=[]
 for c in objs[gid].read().m_Component:
  ob=c.component.deref()
  if ob.type.name=='MonoBehaviour':
   cls,t=read_behaviour(ob,gen);components.append({'id':ob.path_id,'type':cls,'data':t})
 presets.append({'id':gid,'components':components})
weapons=[]
for gid,kind in [(21822,'AK47'),(21879,'Pistol')]:
 item=next(x for x in presets if x['id']==gid);evidence.append(item)
 st=next(c['data']['list'] for c in item['components'] if c['type']=='ItemStatsSystem.StatCollection')
 settings=next(c['data'] for c in item['components'] if c['type']=='ItemSetting_Gun')
 muzzle=settings['muzzleFxPfb']['m_PathID'];rig(muzzle,'Muzzle_'+kind)
 weapons.append({'kind':kind,'id':gid,'stats':st,'settings':settings})
scav=next(x for x in presets if x['id']==76526);evidence.append(scav)
equipment=[]
for o in objs.values():
 if o.type.name!='MonoBehaviour' or o.parse_monobehaviour_head().m_Script.read().m_ClassName!='Item':continue
 _,it=read_behaviour(o,gen)
 if it['typeID'] not in [740,741,742,772,252,254]:continue
 item=mb(o.path_id);ig=item['itemGraphic']['m_PathID']
 if ig:
  graphic=mb(ig);r=rig(graphic['m_GameObject']['m_PathID'],'Item_'+str(it['typeID']));r['graphic']=graphic
 g=o.parse_monobehaviour_head().m_GameObject.read();components=[]
 for c in g.m_Component:
  if c.component.deref().type.name=='MonoBehaviour':components.append({'id':c.component.path_id,'type':c.component.deref().parse_monobehaviour_head().m_Script.read().m_ClassName,'data':mb(c.component.path_id)})
 if it['typeID']==772:
  for agent in item['agentUtilities']['agents']:
   av=mb(agent['agentPrefab']['m_PathID']);rig(av['m_GameObject']['m_PathID'],'Item_772')
 equipment.append({'typeId':it['typeID'],'sourceId':o.path_id,'name':g.m_Name,'components':components})
scene=UnityPy.load(str(D/'level23'));sceneData=[];sceneRefs={}
for o in scene.file.objects.values():
 if o.type.name in ['Transform','MeshRenderer','BoxCollider','MeshCollider']:
  d=o.read();sceneRefs[str(o.path_id)]=d.m_GameObject.path_id
write(O/'scene_refs.json',sceneRefs)
for o in scene.file.objects.values():
 if o.type.name!='MonoBehaviour':continue
 cls=o.parse_monobehaviour_head().m_Script.read().m_ClassName
 if cls not in ['RandomCharacterSpawner','Points','SodaPointLight','Door','CutScene','OnTriggerEnterEvent','SetAsTriggerOnAwake']:continue
 _,t=read_behaviour(o,gen);head=o.parse_monobehaviour_head();g=head.m_GameObject.read();sceneData.append({'id':o.path_id,'type':cls,'name':g.m_Name,'data':t})
 if cls=='RandomCharacterSpawner':
  _,pt=read_behaviour(scene.file.objects[t['spawnPoints']['m_PathID']],gen);sceneData.append({'id':t['spawnPoints']['m_PathID'],'type':'SpawnPoints','name':g.m_Name,'data':pt})
write(O/'manifest.json',{'rigs':rigs,'meshes':meshes,'materials':mats,'textures':textures,'clips':clips,'weapons':weapons,'equipment':equipment,'sceneData':sceneData,'scav':scav['data'],'tutorialPresets':[next(x for x in presets if x['id']==pid) for pid in [76520,76521,76522]],'characterStats':mb(114350)['list'],'dash':mb(97794),'magicGun':custom[76349],'magicRun':custom[76348],'layers':mb(76721)['layers'],'movement':mb(95257),'sodaEnvironmentTint':mb(76298)['SodaLightTint']['m_Value']})
shared=UnityPy.load(str(D/'sharedassets0.assets'));font=shared.file.objects[95].read()
assert font.m_Name=='ResourceHanRoundedCN-Medium'
(O/'ResourceHanRoundedCN-Medium.ttf').write_bytes(bytes(font.m_FontData))

doc=P/'Assets/_DuckovStudy/Documentation/combat_source.json'
write(doc,{'source':str(D/'resources.assets'),'sha256':hashlib.sha256((D/'resources.assets').read_bytes()).hexdigest(),'version':env.file.unity_version,'method':'UnityPy native mesh/bindposes/curves; MonoBehaviour typetree and ILSpy read-only','evidence':evidence,'clips':clips})
print('EXPORTED',len(rigs),'rigs',len(meshes),'meshes',len(mats),'materials',len(textures),'textures',flush=True)
for k,v in mats.items():print(k,v['name'],v['shader'],v['floats'],v['colors'],v['textures'],flush=True)
