from pathlib import Path
import sys,struct,json,re,collections
R=Path(__file__).resolve().parent;W=R/'Work';sys.path.insert(0,str(W/'PythonDeps'))
import UnityPy
D=Path('D:/game/steam/steamapps/common/Disco Elysium/disco_Data')
ROOT=R.parents[1]; A=ROOT/'Assets/_DiscoElysiumStudy'; T=A/'Art/Textures'
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from UnityPy.helpers.MeshHelper import MeshHandler
def world(t):
 p=t.m_LocalPosition;q=t.m_LocalRotation;s=t.m_LocalScale;x,y,z,w=q.x,q.y,q.z,q.w
 r=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
 a=np.eye(4);a[:3,:3]=r@np.diag([s.x,s.y,s.z]);a[:3,3]=[p.x,p.y,p.z]
 return world(t.m_Father.read())@a if t.m_Father.path_id else a
def recover():
 f=UnityPy.load(str(D/'level6')).file;im=Image.new('L',(1024,1024));draw=ImageDraw.Draw(im)
 def pixel(x,z):return ((x+24)/64*1024,(1-(z+24)/64)*1024)
 for i in (759,764,768,812):
  g=f.objects[i].read().m_GameObject.read();cs={c.component.type.name:c.component for c in g.m_Component}
  mesh=MeshHandler(cs['MeshFilter'].read().m_Mesh.read());mesh.process();v=np.array(mesh.m_Vertices);v=(np.column_stack([v,np.ones(len(v))])@world(cs['Transform'].read()).T);xy=[pixel(a[0],a[2]) for a in v]
  for sub in mesh.get_triangles():
   for abc in sub:draw.polygon([xy[i] for i in abc],fill=255)
 assert im.getpixel(tuple(map(round,pixel(7.203,.644))))==0,'Player spawn inside concealed zone'
 im=im.filter(ImageFilter.GaussianBlur(.9));im.save(T/'二楼·原版未探索区域.png')
if __name__=='__main__':recover()
