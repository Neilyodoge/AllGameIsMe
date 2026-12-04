from pathlib import Path
import sys,struct,json,re,collections
R=Path(__file__).resolve().parent;W=R/'Work';sys.path.insert(0,str(W/'PythonDeps'))
import UnityPy
D=Path('D:/game/steam/steamapps/common/Disco Elysium/disco_Data')
ROOT=R.parents[1]; A=ROOT/'Assets/_DiscoElysiumStudy'; T=A/'Art/Textures'
import numpy as np,bisect,math
from UnityPy.helpers.MeshHelper import MeshHandler
W.mkdir(parents=True,exist_ok=True);T.mkdir(parents=True,exist_ok=True)
e=UnityPy.load(str(D/'level6'),str(D/'level2')); find=lambda fn:next(x for x in e.files.values() if x.name==fn)
f=find('level6');party=find('level2');g=UnityPy.load(str(D/'sharedassets2.assets')).file
def vec(x):return [x.x,x.y,x.z]+([x.w] if hasattr(x,'w') else [])
def color(x):return [x.r,x.g,x.b,x.a]
def key(ptr):return Path(ptr.deref().assets_file.name).stem+'_'+str(ptr.path_id)
meshes={};mats={};textures={};nodes=[];draws=[];lights=[];colliders=[]
def mesh(ref):
 k=key(ref)
 if k in meshes:return k
 m=ref.read();h=MeshHandler(m);h.process();tris=list(h.get_triangles());bind=m.m_BindPose or []
 with (W/(k+'.mesh')).open('wb') as out:
  def floats(a):out.write(np.array(a,dtype='<f4').tobytes())
  def ints(a):out.write(np.array(a,dtype='<i4').tobytes())
  ints([len(h.m_Vertices),len(tris),len(bind)])
  floats(h.m_Vertices);floats([x[:3] for x in h.m_Normals] if h.m_Normals else np.zeros((len(h.m_Vertices),3)));floats(h.m_UV0 if h.m_UV0 else np.zeros((len(h.m_Vertices),2)))
  for tri in tris:ints([np.size(tri)]);ints(tri)
  if bind:
   floats([[getattr(b,'e%d%d'%(r,c)) for r in range(4) for c in range(4)] for b in bind])
   ints([(list(b)+[0]*4)[:4] for b in h.m_BoneIndices]);floats([(list(b)+[0]*4)[:4] for b in h.m_BoneWeights])
 meshes[k]=dict(key=k,name=m.m_Name);return k
def tex(ref):
 if not ref.path_id:return ''
 k=key(ref)
 if k not in textures:
  t=ref.read();name=re.sub(r'[^\w.-]+','_',t.m_Name);dst=T/(k+'_'+name+'.png')
  if not dst.exists():t.image.save(dst)
  textures[k]=dst.relative_to(ROOT).as_posix()
 return textures[k]
def normalmap(ref):
 k=key(ref);dst=T/(k+'_normal.png')
 if not dst.exists():
  from PIL import Image
  t=np.asarray(ref.read().image.convert('RGBA'),dtype=np.float32)/255
  x=2*t[:,:,0]*t[:,:,3]-1;y=2*t[:,:,1]-1;z=np.sqrt(np.maximum(0,1-x*x-y*y))
  Image.fromarray(np.uint8(np.clip(np.stack((x,y,z),axis=-1)*.5+.5,0,1)*255+.5)).save(dst)
 return dst.relative_to(ROOT).as_posix()
def material(ref):
 k=key(ref)
 if k in mats:return k
 m=ref.read();stuff=m.m_SavedProperties;maps=dict(stuff.m_TexEnvs);cols=dict(stuff.m_Colors);clr=color(cols['_Color']) if '_Color' in cols else [1]*4
 paint=m.m_Name.startswith('whirling-2nd-');main=maps.get('_MainTex');src=(T/(m.m_Name+'_C.png')).relative_to(ROOT).as_posix() if paint else tex(main.m_Texture) if main else ''
 light=tex(maps['_LightfieldTex'].m_Texture) if paint else ''
 emit=maps.get('_EmissionMap')
 norm=maps.get('_NormTex')
 mats[k]=dict(normal=normalmap(norm.m_Texture) if norm and norm.m_Texture.path_id and '_NORMALTYPE_REGULAR' in m.m_ShaderKeywords else '',mode=dict(stuff.m_Floats).get('_Mode',0),double='_CULL_OFF' in m.m_ShaderKeywords,emission=tex(emit.m_Texture) if emit and '_EMISSION' in m.m_ShaderKeywords.split() else '',key=k,name=m.m_Name,paint=paint,color=clr,texture=src,light=light,scale=[main.m_Scale.x,main.m_Scale.y] if main else [1,1],offset=[main.m_Offset.x,main.m_Offset.y] if main else [0,0]);return k
def node(tr,idx,category):
 obj=tr.m_GameObject.read()
 nodes.append(dict(id=idx,parent=tr.m_Father.path_id if category==0 else -1,name=obj.m_Name,active=obj.m_IsActive,p=vec(tr.m_LocalPosition),q=vec(tr.m_LocalRotation),s=vec(tr.m_LocalScale),category=category))
def skin(s,nodeid):
 return dict(node=nodeid,mesh=mesh(s.m_Mesh),materials=[material(r) for r in s.m_Materials],bones=[b.path_id for b in s.m_Bones],root=s.m_RootBone.path_id,enabled=s.m_Enabled)
for o in f.objects.values():
 if o.type.name!='Transform':continue
 t=o.read();go=t.m_GameObject.read();node(t,o.path_id,0);cs={c.component.type.name:c.component for c in go.m_Component}
 if 'Camera' in cs:cam=cs['Camera'].read();camera=dict(node=o.path_id,size=cam.orthographic_size if hasattr(cam,'orthographic_size') else 5,rotation=vec(t.m_LocalRotation))
 if 'Light' in cs:
  l=cs['Light'].read();lights.append(dict(node=o.path_id,type=l.m_Type,intensity=l.m_Intensity,range=l.m_Range,angle=l.m_SpotAngle,color=color(l.m_Color),enabled=bool(l.m_Enabled)))
 if 'MeshCollider' in cs:
  c=cs['MeshCollider'].read()
  if c.m_Mesh.path_id:colliders.append(dict(node=o.path_id,mesh=mesh(c.m_Mesh),enabled=bool(c.m_Enabled)))
 if 'SkinnedMeshRenderer' in cs:draws.append(skin(cs['SkinnedMeshRenderer'].read(),o.path_id))
 if 'MeshRenderer' not in cs:continue
 r=cs['MeshRenderer'].read();mm=cs['MeshFilter'].read().m_Mesh
 if not mm.path_id or not all(v.path_id for v in r.m_Materials):continue
 names=[v.read().m_Name.lower() for v in r.m_Materials]
 if any(re.search(r'clickable|fow|unseen|revealer|shadowcaster|invisible|outlines|sunshafts|haze|no name|temp_uks',n) for n in names):continue
 draws.append(dict(node=o.path_id,mesh=mesh(mm),materials=[material(v) for v in r.m_Materials],bones=[],root=0,enabled=r.m_Enabled))
# Apply the room's opening state to the same state-switch nodes as the shipped scene.
by_id={n['id']:n for n in nodes}
fan=None
for o in f.objects.values():
 if o.type.name!='MonoBehaviour':continue
 mb=o.parse_as_object(check_read=False);script=mb.m_Script.read().m_ClassName
 if script not in ('StateSwitcher','FanRotatorTemp'):continue
 go=mb.m_GameObject.read();tr=go.m_Component[0].component.path_id;raw=o.get_raw_data()[32:]
 if script=='StateSwitcher' and b'WHIRLING_TEQUILA_BEDROOM' in raw:
  tokens=re.findall(rb'[A-Za-z_0-9]{3,}',raw);assert tokens[1] in (b'messy',b'clean')
  by_id[tr]['bedroomState']=tokens[1].decode()
 if script=='FanRotatorTemp':
  speed=struct.unpack_from('<f',raw)[0];assert go.m_Name=='Ceiling Fan' and 0<speed<720
  fan=dict(node=tr,speed=speed)
assert fan
char=skin(party.objects[9045].read(),party.objects[659].read().m_Component[0].component.path_id)
hd=g.objects[1327].read_typetree()['m_HumanDescription'];rig=hd['m_Skeleton'];root=party.objects[2775].read().m_Component[0].component
keep={v['m_Name'] for v in rig};keep.add('Tequila Sunset')
def skeleton(tref,parent):
 t=tref.read();n=t.m_GameObject.read().m_Name
 if n not in keep:return
 node(t,tref.path_id,1);nodes[-1]['parent']=parent
 for c in t.m_Children:skeleton(c,tref.path_id)
skeleton(root,0);assert set(char['bones'])<=set(n['id'] for n in nodes if n['category']==1)
def packedpose(cid):
 tree=g.objects[cid].read_typetree();mc=tree['m_MuscleClip'];pak=mc['m_Clip']['data'];st=pak['m_StreamedClip'];raw=np.array(st['data'],dtype='<u4').tobytes()
 ch=[[] for i in range(st['curveCount'])];p=0
 while p<len(raw):
  time,num=struct.unpack_from('<fi',raw,p);p+=8
  for j in range(num):
   idx,*coeff=struct.unpack_from('<i4f',raw,p);p+=20;ch[idx].append((time,coeff))
 dense=pak['m_DenseClip'];nc=dense['m_CurveCount'];const=pak['m_ConstantClip']['data'];end=mc['m_StopTime'];frames=[]
 binds=tree['m_ClipBindingConstant']['genericBindings']
 for fi in range(round(end*30)+1):
  tick=fi/30;values=[]
  for chan in ch:
   n=max(0,bisect.bisect_right([kk[0] for kk in chan],tick)-1);when,(a,b,c,d)=chan[n];dt=tick-when if when>-1e15 else 0;values.append(((a*dt+b)*dt+c)*dt+d)
  if nc:
   ix=min(dense['m_FrameCount']-1,max(0,round((tick-dense['m_BeginTime'])*dense['m_SampleRate'])));values+=dense['m_SampleArray'][ix*nc:(ix+1)*nc]
  values+=const;idx=0;mus=[0.]*95;pos=[0,1,0];quat=[0,0,0,1]
  for bd in binds:
   a=bd['attribute'];wid=4 if bd['typeID']==4 and a==2 else 3 if bd['typeID']==4 else 1
   if bd['typeID']==95:
    if 42<=a<137:mus[a-42]=values[idx]
    elif 7<=a<=9:pos[a-7]=values[idx]
    elif 10<=a<=13:quat[a-10]=values[idx]
   idx+=wid
  assert idx==len(values)
  frames.append(dict(t=tick,m=mus,p=pos,q=quat))
 return dict(name=tree['m_Name'],frames=frames)
av=dict(human=[dict(name=b['m_HumanName'],bone=b['m_BoneName']) for b in hd['m_Human']],skeleton=[dict(name=b['m_Name'],p=list(b['m_Position'].values()),q=list(b['m_Rotation'].values()),s=list(b['m_Scale'].values())) for b in rig])
morning=UnityPy.load(str(D/'resources.assets')).file.objects[422].read()
assert morning.m_Name=='ShadowGradient2Morning';morning.image.save(T/'ShadowGradient2Morning.png')
data=dict(fan=fan,nodes=nodes,draws=draws,lights=lights,colliders=colliders,meshes=list(meshes.values()),mats=list(mats.values()),actor=char,avatar=av,clip=packedpose(843),camera=camera,source='level6:Whirling-int-f2')
(W/'scene.json').write_text(json.dumps(data,ensure_ascii=False,separators=(',',':')),encoding='utf8')
print('source hierarchy, draws, meshes, materials, lights, actor bones:',len(nodes),len(draws),len(meshes),len(mats),len(lights),len(char['bones']))
