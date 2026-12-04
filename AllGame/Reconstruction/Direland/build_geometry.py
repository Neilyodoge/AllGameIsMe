"""Author original modular cabin meshes for the Steam frame study. Run from the Unity project root."""
from pathlib import Path
import numpy as np, math, struct, json, random
from PIL import Image
rng=random.Random(19); rand=np.random.default_rng(19)
R=Path('Reconstruction/Direland');W=R/'Work';T=Path('Assets/_DirelandStudy/Art')
W.mkdir(parents=True,exist_ok=True);T.mkdir(parents=True,exist_ok=True)
# Colors in sRGB. Tile types control grain direction and scale on each face.
tiles={}
def tile(name,color,kind='flat'):
 tiles[name]=(len(tiles),color,kind)
for k,c in {'floor':(116,102,105),'floor2':(112,98,101),'floor3':(120,106,108),'wall':(121,90,94),'wall2':(125,95,97),'trim':(99,72,72),'end':(31,25,31),'seat':(122,87,93),'seat2':(117,74,74),'grain':(182,150,133),'stair':(157,133,126),'table':(121,93,100),'chestwood':(142,103,71),'handle':(102,74,56)}.items():tile(k,c,'wood')
for k,c in {'stone':(129,105,101),'hearth':(104,77,75),'pinkstone':(142,107,104),'slate':(101,101,109),'slate2':(109,111,113),'moss':(117,126,90),'metal':(92,99,105),'charcoal':(40,36,40),'grate':(66,66,73),'iron':(115,125,126),'brass':(202,162,96),'brick':(109,74,70),'brick2':(102,68,66),'mortar':(75,56,57),'tan':(175,151,125),'tanedge':(155,133,107),'pillow':(187,183,159),'sheet':(161,186,156),'quilt':(65,136,125),'hem':(48,124,110),'linen':(192,169,143),'rose':(170,99,105),'red':(133,69,75),'blue':(82,125,126),'teal':(125,181,174),'jade':(145,196,188),'jadehi':(140,191,171),'deep':(52,101,99),'beard':(193,178,158),'beard2':(219,198,169),'skin':(193,154,130),'horn':(209,185,153),'leather':(107,76,62),'boot':(83,62,64),'black':(33,31,34),'steel':(154,155,146),'shine':(207,196,162),'ember':(180,91,51),'gold':(248,187,90),'flame':(255,226,139),'cut':(20,16,23)}.items():tile(k,c,'stone' if k in ['stone','hearth','pinkstone','slate','slate2','brick','brick2','mortar'] else 'flat')
N=64;atlas=Image.new('RGB',(N*8,N*8));yy,xx=np.mgrid[:N,:N]
for k,(idx,c,kind) in tiles.items():
 noise=rand.normal(0,1,(N,N))
 if kind=='wood':
  phase=yy*.66+np.sin(xx*.09+idx)*.95+np.sin(xx*.023+yy*.073)*3
  v=noise*1.65+np.cos(phase)*2.0+np.sin(phase*.36)*3.1-(np.cos(phase)>0.98)*3
  for j in range(12):
   ix,iy=rand.integers(1,58,2);v[iy,ix:min(64,ix+int(rand.integers(3,18)))]+=rand.choice([-10,8])
 elif kind=='stone':v=noise*3.5+np.repeat(np.repeat(rand.normal(0,4,(8,8)),8,0),8,1)
 else:v=noise*1.5+np.repeat(np.repeat(rand.normal(0,2.2,(16,16)),4,0),4,1)
 a=np.uint8(np.clip(np.array(c)[None,None,:]+v[:,:,None],0,255));atlas.paste(Image.fromarray(a),((idx%8)*N,(idx//8)*N))
atlas.save(T/'木屋手工色板.png')
class Mesh:
 def __init__(self):self.data=[];self.ix=[]
 def face(self,points,mat,uv=None):
  p=np.asarray(points);n=np.cross(p[1]-p[0],p[2]-p[0]);n=n/max(1e-9,np.linalg.norm(n));i=len(self.data);idx=tiles[mat][0]
  if uv is None:uv=[(0,0),(1,0),(1,1),(0,1)] if len(p)==4 else [(0,0),(1,0),(.5,1)]
  for pt,(u,v) in zip(p,uv):self.data.append([*pt,*n,((idx%8)+.03+u*.94)/8,1-((idx//8)+.03+v*.94)/8])
  for j in range(1,len(p)-1):self.ix.extend((i,i+j,i+j+1))
 def box(self,x,y,z,w,h,d,mat,ang=0):
  pts=np.array([[-1,-1,-1],[1,-1,-1],[1,1,-1],[-1,1,-1],[-1,-1,1],[1,-1,1],[1,1,1],[-1,1,1]])*[w/2,h/2,d/2];th=math.radians(ang);co,si=math.cos(th),math.sin(th);pts=pts@np.array([[co,0,-si],[0,1,0],[si,0,co]])+[x,y,z]
  for s in [(0,3,2,1),(4,5,6,7),(0,4,7,3),(1,2,6,5),(3,7,6,2),(0,1,5,4)]:
   p=pts[list(s)];uv=[(0,0),(1,0),(1,1),(0,1)] if np.linalg.norm(p[1]-p[0])>=np.linalg.norm(p[2]-p[1]) else [(0,0),(0,1),(1,1),(1,0)]
   self.face(p,mat,uv)
 def rings(self,rings,mat,sides=10,shade=None):
  # ring = x,y,z,rx,rz; flat facets and planar caps
  pts=[np.array([[x+rx*math.cos(i*math.tau/sides),y,z+rz*math.sin(i*math.tau/sides)] for i in range(sides)]) for x,y,z,rx,rz in rings]
  for j in range(len(pts)-1):
   for i in range(sides):
    k=(i+1)%sides;self.face([pts[j][i],pts[j+1][i],pts[j+1][k],pts[j][k]],shade[i%len(shade)] if shade else mat)
  for pi,sgn in [(0,1),(-1,-1)]:
   for i in range(sides):self.face([np.mean(pts[pi],axis=0),pts[pi][i],pts[pi][(i+sgn)%sides]],mat)
 def ell(self,x,y,z,rx,ry,rz,mat,sides=10):
  self.rings([(x,y+ry*s,z,rx*t,rz*t) for s,t in [(-1,.34),(-.7,.76),(0,1),(.67,.78),(1,.33)]],mat,sides)
 def rod(self,a,b,r,mat,r2=None,sides=7):
  a,b=map(np.array,(a,b));v=b-a;v=v/np.linalg.norm(v);n=np.cross(v,[0,1,0] if abs(v[1])<.92 else [1,0,0]);n/=np.linalg.norm(n);u=np.cross(v,n);d=[n*math.cos(i*math.tau/sides)+u*math.sin(i*math.tau/sides) for i in range(sides)]
  for i in range(sides):
   j=(i+1)%sides;rr=r if r2 is None else r2;self.face([a+d[i]*r,a+d[j]*r,b+d[j]*rr,b+d[i]*rr],mat)
 def write(self,n):
  with (W/(n+'.bin')).open('wb') as f:f.write(struct.pack('<II',len(self.data),len(self.ix)));f.write(np.array(self.data,dtype='<f4').tobytes());f.write(np.array(self.ix,dtype='<i4').tobytes())
objects=[];meshes={};blocks=[]
def new(n):m=Mesh();meshes[n]=m;return m
def obj(n,mesh,x=0,y=0,z=0,ang=0,group='木屋',coll=None):
 objects.append(dict(n=n,m=mesh,p=[x,y,z],a=ang,g=group))
def block(n,x,y,z,w,h,d,ang=0):blocks.append(dict(n=n,p=[x,y,z],s=[w,h,d],a=ang))
D=7.48
# Structural shells and front cutaway. The underside is visible against the void.
m=new('地基');m.box(0,-2.27,D/2,9.99,4.49,D,'mortar');m.box(0,-.055,D/2,10.02,.12,D+.01,'slate')
for row in range(0):
 y=-.26-.28*row; x=-5
 while x<4.99:
  wid=min(rng.uniform(.82,1.48) if x>-4.99 or row%2==0 else .55,5-x);m.box(x+wid/2,y,.006,wid-.012,.267,.034,rng.choice(['brick','brick2']));x+=wid
obj('砌体与剖面','地基');block('地板',0,-.12,D/2,10,.24,D)
m=new('橡木地板');z=.02
while z<D:
 d=min(.21,D-z);x=-5
 while x<4.999:
  w=min(rng.uniform(1.4,2.7),5-x);m.box(x+w*.5,-.009,z+d*.5,max(.001,w-.008),.036,d-.006,rng.choice(['floor','floor2','floor3']))
  if w>.8 and rng.random()<.23:
   for xx1 in (x+.07,x+w-.07):m.box(xx1,.011,z+d*.33,.016,.004,.013,'trim')
  x+=w
 z+=d
obj('错缝木板地面','橡木地板')
def wall(name,p1,p2,height,width=.27,cap=True):
 m=new(name);a=np.array(p1);b=np.array(p2);v=b-a;l=np.linalg.norm(v);u=v/l;rot=-math.degrees(math.atan2(v[1],v[0]));mid=(a+b)/2
 def bar(t,y,w,h,d,ma):
  x,z=a+t*u;m.box(x,y,z,w,h,d,('cut' if name.startswith('前墙') else ma),rot)
 bar(l/2,height/2,l,height,width-.023,'trim')
 count=int(math.ceil(l/.32));step=l/count
 for j in range(count):
  bar((j+.5)*step,height/2,step-.014,height-.045,width,rng.choice(['wall','wall2','wall']))
 for y in [.11,height-.12]:bar(l/2,y,l,.075,width+.035,'trim')
 if cap:bar(l/2,height+.018,l+.04,.095,width+.21,'end')
 obj(name,name);block(name,*[mid[0],height/2,mid[1]],l,height,width,rot)
wall('北墙',(-4.86,D-.14),(4.86,D-.14),2.05)
wall('西墙',(-4.86,.78),(-4.86,D-.14),2.05)
wall('东墙',(4.86,.78),(4.86,D-.14),2.05)
wall('前墙左',(-4.98,.13),(-2.46,.13),.65,.39)
wall('前墙低段',(-2.46,.13),(-1.43,.13),.28,.39)
wall('前墙中',(-1.43,.13),(.56,.13),.64,.39)
block('低墙行走边界',-1.96,.67,.13,1.03,1.34,.35)
wall('前墙右',(1.88,.13),(4.98,.13),.64,.39)
wall('前墙左转角',(-4.86,.17),(-4.86,.82),.62)
wall('前墙右转角',(4.86,.17),(4.86,.82),.62)
# Bed alcove and staircase enclosure. Interior wall has a usable door.
wall('卧室短墙西',(-4.74,3.77),(-3.75,3.77),1.88,.2)
wall('卧室短墙东',(-2.87,3.77),(-1.70,3.77),1.88,.2)
wall('卧室侧墙',(-1.72,3.78),(-1.72,7.24),1.88,.21)
wall('楼梯侧墙',(-.33,3.72),(-.33,7.25),1.84,.19)
m=new('寝室门');m.box(.38,.86,0,.77,1.72,.085,'wall2')
for i in range(6):m.box(.076+i*.125,.87,-.045,.116,1.64,.025,'wall')
m.box(.62,.91,-.076,.104,.09,.065,'brass');obj('卧室门','寝室门',-3.73,0,3.77,0,'活动门')
m=new('木楼梯');ns=8;start=3.39;dep=.375
for i in range(ns):
 h=(i+1)*.205;z=start+dep*(i+.5);m.box(-1.02,h*.5,z,1.13,h,dep,'trim');m.box(-1.02,h,z,1.19,.045,dep+.032,'stair')
 for j in [0,1]:m.box(-1.02,h+.024,z+(j-.5)*.15,1.13,.008,.014,'floor2')
 block('踏步'+str(i),-1.02,h/2,z,1.17,h,dep)
m.box(-1.02,1.60,6.82,1.18,.14,.92,'stair');block('楼梯平台',-1.02,1.58,6.81,1.18,.21,.94);obj('八级楼梯和平台','木楼梯')
# Doorway slab, fitted slate tiles with moss between irregular joints.
m=new('青石地');m.box(0,-.015,0,1.34,.12,1.0,'moss')
for iz in range(4):
 x=-.65
 while x<.646:
  w=min(rng.uniform(.26,.41),.65-x);m.box(x+w/2,.057,-.36+iz*.24,max(.012,w-.022),.036,.22,rng.choice(['slate','slate2','grate']));x+=w
obj('入口石槛','青石地',1.22,.02,.22);block('门外石槛',1.22,-.07,.12,1.35,.17,1.18);block('石槛外沿',1.22,.75,-.47,1.42,1.6,.08);block('石槛侧左',.53,.6,-.23,.08,1.25,.50);block('石槛侧右',1.92,.6,-.23,.08,1.25,.50)
m=new('床铺')
for xx1 in [-.77,.77]:
 for zz in [-.43,.43]:m.box(xx1,.27,zz,.105,.54,.105,'trim')
m.box(0,.28,0,1.69,.19,1.02,'trim');m.box(0,.45,0,1.60,.19,.94,'sheet');m.box(-.57,.58,0,.32,.13,.78,'pillow');m.box(.19,.58,0,1.09,.115,.99,'quilt');m.box(-.31,.64,0,.09,.035,1.0,'hem');m.box(.16,.51,-.48,1.06,.23,.05,'hem');obj('绿被单人床','床铺',-3.10,0,6.26);block('床架',-3.1,.31,6.26,1.67,.62,1.04)
m=new('铜箍行李箱');m.box(0,.17,0,.46,.34,.9,'chestwood');m.rings([(0,.32,0,.26,.46),(0,.44,0,.22,.43),(0,.52,0,.13,.41)],'chestwood',8)
for z in [-.31,.0,.30]:m.box(0,.33,z,.48,.32,.055,'iron');m.box(0,.495,z,.32,.036,.055,'brass')
obj('床边行李箱','铜箍行李箱',-4.34,0,6.20);block('行李箱',-4.34,.25,6.2,.48,.5,.9)
m=new('砖壁炉');m.box(0,.08,0,1.62,.15,.70,'slate');m.box(0,.58,.17,1.43,1.04,.25,'charcoal')
for j in range(5):
 for sign in [-1,1]:m.box(sign*.57,.22+j*.162,-.005,.26,.153,.39,rng.choice(['hearth','pinkstone','stone']))
for i in range(7):
 x=(i-3)*.19;y=.92+.12*math.sin((i+1)*math.pi/8);m.box(x,y,-.012,.181,.20,.4,rng.choice(['hearth','pinkstone']))
m.box(0,1.18,0,1.64,.15,.64,'stone');m.box(0,1.10,0,1.49,.07,.52,'trim')
for i in range(8):m.box(-.37+i*.105,.235,-.24,.029,.25,.035,'grate')
m.box(0,.29,-.24,.87,.035,.04,'grate');obj('后墙砖壁炉','砖壁炉',1.18,0,6.91);block('壁炉',1.18,.6,6.91,1.62,1.2,.7)
m=new('木餐桌')
for x in [-.73,.73]:
 for z in [-.37,.37]:m.box(x,.36,z,.085,.72,.09,'seat2')
m.box(0,.65,0,1.52,.16,.73,'seat2')
for j in range(4):m.box(0,.774,(j-1.5)*.249,1.77,.11,.24,'table')
obj('餐桌','木餐桌',3.47,0,4.92);block('桌面',3.47,.4,4.92,1.74,.82,1.01)
m=new('高背椅')
for x in [-.204,.204]:
 for z in [-.19,.19]:m.box(x,.24,z,.07,.48,.08,'seat2')
 m.box(x,.64,.205,.076,.82,.072,'seat2')
m.box(0,.44,0,.5,.085,.48,'table');m.box(0,.82,.21,.46,.43,.066,'seat');m.box(0,1.04,.20,.50,.074,.095,'table')
for j,(x,z,ang) in enumerate([(2.93,5.62,0),(4.02,5.73,0),(3.22,4.15,180),(4.36,4.48,90),(2.4,4.9,-90)]):
 obj('餐椅'+str(j+1),'高背椅',x,0,z,ang);block('餐椅',x,.37,z,.5,.75,.5,ang)
m=new('石炉');m.box(0,.26,0,.63,.52,.63,'hearth')
for i in range(3):
 for j in range(2):m.box((i-1)*.19,.17+j*.26,-.318,.175,.22,.03,rng.choice(['stone','slate','pinkstone']))
for x,z,w,d in [(-.23,0,.18,.64),(.23,0,.18,.64),(0,.23,.30,.18),(0,-.23,.30,.18)]:m.box(x,.59,z,w,.15,d,'slate')
m.box(0,.535,0,.26,.019,.26,'charcoal')
for j in range(2):obj('石炉'+str(j+1),'石炉',4.20,0,1.06+j*.72);block('石炉',4.2,.32,1.06+j*.72,.64,.64,.64)
for j in range(2):obj('炉边石板'+str(j+1),'青石地',3.97,.012,1.00+j*.92)
m=new('矮柜');m.box(0,.26,0,2.39,.52,.46,'tanedge');m.box(0,.545,0,2.45,.09,.51,'tan');m.box(0,.596,0,2.26,.012,.34,'floor');m.box(1.04,.27,-.64,.44,.54,1.29,'tanedge');m.box(1.04,.55,-.64,.49,.092,1.34,'tan')
obj('前厅折角矮柜','矮柜',-1.73,0,2.17);block('柜台横部',-1.73,.29,2.17,2.44,.59,.49);block('柜台端部',-.69,.29,1.52,.47,.58,1.36)
m=new('火把');m.rod([0,.01,0],[0,.47,0],.046,'handle',.057,5);m.rings([(0,.43,0,.07,.07),(0,.51,0,.07,.07)],'brass',6);m.rings([(0,.47,0,.049,.047),(0,.55,0,.068,.056),(.013,.66,0,.036,.035),(.028,.719,0,.006,.006)],'gold',6);m.ell(0,.56,-.035,.033,.069,.028,'flame',6)
for j,(x,y,z) in enumerate([(-4.32,0,2.81),(-.70,.59,2.18),(3.89,0,.77),(3.55,.82,5.1)]):obj('火把'+str(j+1),'火把',x,y,z)

m=new('门边木凳');m.box(0,.36,0,.47,.085,1.04,'seat')
for x in [-.17,.17]:
 for z in [-.40,.40]:m.box(x,.17,z,.07,.34,.08,'seat2')
obj('靠墙窄木凳','门边木凳',-4.15,0,1.19);block('木凳',-4.15,.2,1.19,.47,.4,1.04)
from figures import figures
figures(new,obj,block)
for n,m in meshes.items():m.write(n)
(W/'scene.json').write_text(json.dumps(dict(objects=objects,colliders=blocks,meshes=list(meshes)),ensure_ascii=False),encoding='utf8')
print(len(meshes),'meshes;',len(objects),'placements;',len(blocks),'colliders;',sum(len(m.ix)//3 for m in meshes.values()),'triangles')