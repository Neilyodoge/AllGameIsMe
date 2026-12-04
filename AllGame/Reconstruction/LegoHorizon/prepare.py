"""Convert only the cooked meshes referenced by prologue room 003. Run from AllGame."""
import json, struct, math, collections, shutil, re, sys
from pathlib import Path
from functools import lru_cache
from brick_colors import read_colors,atlas
import numpy as np
from scipy.spatial.transform import Rotation
from PIL import Image
R=Path('Reconstruction/LegoHorizon'); W=R/'Work'
A=Path('Assets/_LegoHorizonStudy'); M=A/'Art/Meshes'; T=A/'Art/Textures'
root=Path('RecoveredArt/LEGO地平线大冒险'); base=root/'通用格式/Glow/Content'
for folder in [M,T,A/'Scenes',A/'Prefabs',A/'Rendering',A/'Editor',A/'Scripts',R/'Preview']: folder.mkdir(parents=True,exist_ok=True)
def doc(s):return json.loads((W/(s+'.json')).read_text('utf-8-sig'))
def save(f,x):f.write_text(json.dumps(x,ensure_ascii=False,separators=(',',':')),encoding='utf8')
def xyz(d,default=0):return np.array([d.get(k,default) for k in 'XYZ'])
def trs(t,q,s):
 m=np.eye(4);m[:3,3]=t;m[:3,:3]=q.as_matrix()*s;return m
def ue(r):return Rotation.from_euler('ZYX',[r.get('Yaw',0),-r.get('Pitch',0),-r.get('Roll',0)],degrees=True)
B=np.eye(4)[[1,2,0,3]]; G=np.eye(4)[[2,1,0,3]]
def export_tr(m):
 m=B@m@B.T; s=np.linalg.norm(m[:3,:3],axis=0);s[0]*=np.sign(np.linalg.det(m[:3,:3]));q=Rotation.from_matrix(m[:3,:3]/np.where(s==0,1,s)).as_quat()
 return dict(p=(m[:3,3]/100).round(6).tolist(),q=q.round(7).tolist(),s=s.round(7).tolist())
def idx(d):return int(d['ObjectPath'].rsplit('.',1)[1])
def getpath(d):return (d or {}).get('ObjectPath','').split('.')[0]
def quat(d):return Rotation.from_quat([d.get(k,1 if k=='W' else 0) for k in 'XYZW'])
def vals(v):return np.array(v).tolist()
pal={}
for f in W.glob('LC_*.json'):
 p=doc(f.stem)[0]['Properties'];c=p.get('OverrideColor',p.get('Color',{})) if p.get('bOverrideColor') else p.get('Color',{}); l=np.array([c.get(k,0) for k in 'RGB']);pal[p['Id']]=np.rint(255*np.clip(np.where(l<=.0031308,12.92*l,1.055*np.maximum(l,0)**(1/2.4)-.055),0,1)).astype(int).tolist()
overRows, swatches, extraPal, overrideStats=read_colors(W)
for k,v in extraPal.items():pal.setdefault(k,v)
atlas(T/"原版砖块实例改色.png",swatches,pal)
lookup=np.tile(np.array([164,161,155],np.uint8),(4096,1))
for k,v in pal.items():
 if 0<=k<len(lookup):lookup[k]=v
missing_colors=collections.Counter()
class Glb:
 def __init__(self,f):
  raw=f.read_bytes();l=struct.unpack_from('<I',raw,12)[0];self.g=json.loads(raw[20:20+l]);self.b=raw[28+l:]
 def arr(self,i):
  a=self.g['accessors'][i];v=self.g['bufferViews'][a['bufferView']];t=np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]); n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
  return np.ndarray((a['count'],n),t,self.b,v.get('byteOffset',0)+a.get('byteOffset',0),(v.get('byteStride',n*t.itemsize),t.itemsize))
def convert(f,name):
 o=Glb(f);g=o.g;parts=g['meshes'][0]['primitives'];slots=[];out=M/(name+'.lhmesh'); skin=bool(g.get('skins')); nv=0
 with out.open('wb') as wr:
  wr.write(struct.pack('<iii',2,len(parts),int(skin)))
  for p in parts:
   a=p['attributes'];pos=o.arr(a['POSITION'])[:,[2,1,0]];normal=o.arr(a['NORMAL'])[:,[2,1,0]];n=len(pos);nv+=n;uv=o.arr(a['TEXCOORD_0']).copy() if 'TEXCOORD_0' in a else np.zeros((n,2)); uv[:,1]=1-uv[:,1]
   mid=g.get('materials',[{}])[p.get('material',0)].get('name','Brick');slots.append(mid)
   color=np.full((n,4),255,np.uint8)
   if 'TEXCOORD_1' in a:
    ids=np.rint(o.arr(a['TEXCOORD_1'])[:,1]*1000).astype(int)
    for k,z in zip(*np.unique(ids,return_counts=True)):
     if k not in pal:missing_colors[int(k)]+=int(z)
    color[:,:3]=lookup[np.clip(ids,0,4095)]
   if ('VertexCol' in mid or 'VertexCol' in name) and 'COLOR_0' in a:color[:,:3]=o.arr(a['COLOR_0'])[:,:3]
   if 'WaterTile' in name or 'Waterfall' in name:color[:,:3]=[127,207,225]
   if 'Eye' in mid:color[:,:3]=[109,219,255]
   ind=o.arr(p['indices']).reshape(-1,3).astype('<i4')
   # Unity front face must agree with the exported normal after the GLB axis reflection.
   dots=(np.cross(pos[ind[:,1]]-pos[ind[:,0]],pos[ind[:,2]]-pos[ind[:,0]])*normal[ind[:,0]]).sum(1)
   if np.sum(dots<0)>np.sum(dots>0):ind=ind[:,[0,2,1]]
   wr.write(struct.pack('<ii',n,ind.size))
   for v,t in [(pos,'<f4'),(normal,'<f4'),(uv,'<f4'),(color,'u1'),(ind,'<i4')]:wr.write(np.ascontiguousarray(v,dtype=t).tobytes())
   brick=np.rint(o.arr(a['TEXCOORD_2'])[:,0]*16384) if 'TEXCOORD_2' in a else np.zeros(n);wr.write(brick.astype('<f4').tobytes())
   if skin:
    j=o.arr(a['JOINTS_0']); wt=o.arr(a['WEIGHTS_0']).astype(float);wt/=np.maximum(1e-12,wt.sum(1,keepdims=True))
    wr.write(j.astype('<u2').tobytes());wr.write(wt.astype('<f4').tobytes())
  if skin:
   sk=g['skins'][0];bind=o.arr(sk['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1);wr.write(struct.pack('<i',len(bind)));wr.write((G@bind@G).astype('<f4').tobytes())
 if skin:
  nodes=[dict(name=x.get('name','网格'),p=vals(np.array(x.get('translation',[0]*3))[[2,1,0]]),q=vals(np.array(x.get('rotation',[0,0,0,1]))[[2,1,0,3]]*[-1,-1,-1,1]),s=vals(np.array(x.get('scale',[1]*3))[[2,1,0]]),children=x.get('children',[])) for x in g['nodes']]
  clips=[]
  for an in g['animations']:
   tracks=[]
   for c in an['channels']:
    s=an['samplers'][c['sampler']];assert s['interpolation']=='LINEAR';k=c['target']['path']; t=o.arr(s['input'])[:,0];v=o.arr(s['output'])
    v=v[:,[2,1,0,3]]*[-1,-1,-1,1] if k=='rotation' else v[:,[2,1,0]]
    if k=='rotation':
     for i in range(1,len(v)):
      if np.dot(v[i-1],v[i])<0:v[i]*=-1
    tracks.append(dict(node=c['target']['node'],kind=k,t=t.tolist(),v=v.round(7).ravel().tolist()))
   clips.append(dict(name=an['name'],tracks=tracks))
  save(W/'rig.json',dict(nodes=nodes,joints=sk['joints'],clips=clips))
 return dict(name=name,slots=slots,vertices=nv)
def tm(p):return trs(xyz(p.get('RelativeLocation',{})),ue(p.get('RelativeRotation',{})),xyz(p.get('RelativeScale3D',{}),1))
templates={s:doc(s) for s in ['BP_Water','BP_Waterfall']}
objects=[];files={};missing=collections.Counter();skipped=collections.Counter()
for layer in ['Terrain','Render','Foliage','Gameplay','Vista']:
 a=doc('B0_Room_003_'+layer)
 @lru_cache(None)
 def world(i):
  p=a[i].get('Properties',{});par=p.get('AttachParent');return (world(idx(par)) if par else np.eye(4))@tm(p)
 def hidden(i):
  p=a[i].get('Properties',{});return p.get('bVisible')==False or p.get('bHiddenInGame',False) or bool(p.get('AttachParent') and hidden(idx(p['AttachParent'])))
 for i,x in enumerate(a):
  if x['Type'] not in ['StaticMeshComponent','HierarchicalInstancedStaticMeshComponent','InstancedStaticMeshComponent']:continue
  p=x.get('Properties',{});tem=x.get('Template') or {};m=p.get('StaticMesh')
  if not m and getpath(tem).split('/')[-1] in templates:m=templates[getpath(tem).split('/')[-1]][idx(tem)].get('Properties',{}).get('StaticMesh')
  path=getpath(m);f=base/(path[6:]+'.glb'); name=f.stem
  if not path:continue
  isproxy=layer=='Terrain' and 'TerrainProxy' in name
  if not isproxy and ('Collision' in name or hidden(i) or (x.get('Outer') and a[idx(x['Outer'])].get('Properties',{}).get('bHidden'))):skipped['hidden']+=1;continue
  if not path.startswith('/Game/') or not f.is_file():missing[path]+=1;continue
  if 'Proxy' in name and not isproxy:skipped['proxy']+=1;continue
  mat=world(i); per=x.get('PerInstanceSMData'); tr=[mat] if per is None and x['Type']=='StaticMeshComponent' else []
  for item in per or []:
   d=item['TransformData'];tr.append(mat@trs(xyz(d['Translation']),quat(d['Rotation']),xyz(d['Scale3D'],1)))
  for j,mat in enumerate(tr):
   if abs(np.linalg.det(mat[:3,:3]))<1e-7:continue
   objects.append(dict(group='Collision' if isproxy else layer,mesh=name,row=overRows.get((layer,idx(p['AttachParent'])),0) if p.get('AttachParent') else 0,label=x['Name']+(':'+str(j) if per else ''),**export_tr(mat)));files[name]=f
leaves=[]
for x in doc('B0_Room_003_VFX'):
 if x['Type']!='NiagaraComponent' or 'NS_Falling_Leaf' not in getpath(x['Properties'].get('Asset')):continue
 p=x['Properties'];cfg=p['OverrideParameters'];v={o['Name'].split('.')[-1]:struct.unpack_from('<f',bytes(cfg['ParameterData']),o['Offset'])[0] for o in cfg['SortedParameterOffsets']};leaves.append(dict(**export_tr(tm(p)),radius=v['Radius']/100,height=v['Height']/100,depth=abs(v['GroundDistance'])/100,rate=v['SpawnRate']))
for ren in doc('NS_Falling_Leaf'):
 if ren['Type']=='NiagaraMeshRendererProperties':
  for entry in ren['Properties']['Meshes']:
   f=base/(getpath(entry['Mesh'])[6:]+'.glb');files[f.stem]=f
assets=[convert(f,n) for n,f in files.items()];assets.append(convert(next((root/'速览').glob('*glb')),'SK_Broadhead'))
def shot(track,frame):
 a=next(x['Properties'] for x in doc(track) if x['Type']=='MovieScene3DTransformSection')
 def channel(k):
  v=a[k];t=v['Times'];z=v['Values'];return np.interp(frame*800,[x['Value'] for x in t],[x['Value'] for x in z]) if t else v.get('DefaultValue',0)
 loc=np.array([channel('Translation'+s) for s in ['','[1]','[2]']]);rot=dict(zip(['Roll','Pitch','Yaw'],[channel('Rotation'+s) for s in ['','[1]','[2]']]))
 cin=doc('B0_Room_003_Cinematics'); anchor=next(x for x in cin if 'BroadheadIntro' in str(x.get('Properties',{}).get('CinematicSetup','')));origin=tm(cin[idx(anchor['Properties']['RootComponent'])]['Properties'])
 return export_tr(origin@trs(loc,ue(rot),np.ones(3)))
fr=40
save(W/'room.json',dict(objects=objects,assets=assets,leaves=leaves,actor=shot('LS_BroadheadIntro_Actors',fr),shot=shot('LS_BroadheadIntro_Shot010',fr)))
for n in ['LegoSurface_R','T_D_Machine_Decoration_01A']:
 f=next((root/'通用格式').rglob(n+'.png'));shutil.copyfile(f,T/f.name)
save(R/'source-report.json',dict(room='B0_Room_003',layers=dict(collections.Counter(x['group'] for x in objects)),meshes=len(assets),cinematicFrame=fr,brickOverrides=overrideStats,overrideRows=len(swatches)-1,missing=dict(missing),excluded=dict(skipped),unknownPaletteVertices=dict(missing_colors),palette=pal))
print(len(assets),len(objects),sum(x['vertices'] for x in assets),missing,missing_colors.most_common(15),flush=True)
