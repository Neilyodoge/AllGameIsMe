from pathlib import Path
import io, sys, json, struct, collections, re, hashlib, math
import numpy as np
from PIL import Image
import cv2
from reader import entry, meshslots, pc, root, lz4
project=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(project/'Logs/SinkingStarTools'))
try:
 from lz4.block import decompress
except ImportError:
 def decompress(data,uncompressed_size): return lz4(data)
out=project/'Assets/_SinkingStarStudy'
for sub in ['Meshes','Textures','Data','Materials','Scenes','Shaders','Editor','Scripts']:(out/sub).mkdir(parents=True,exist_ok=True)
def decode(f,header):
 b=f.read_bytes();n=struct.unpack_from('<I',b,8)[0]-header
 d=decompress(b[header:],uncompressed_size=n);assert len(d)==n;return d,b
def packtable(archive):
 f=(root/'data'/(archive+'.package')).open('rb');f.seek(struct.unpack_from('<Q',f.read(64),16)[0]);n=struct.unpack_from('<Q',f.read(64),8)[0];d={}
 for _ in range(n):
  l=struct.unpack('<I',f.read(4))[0];s=f.read(l+1)[:-1].decode();sz,off=struct.unpack('<QQ',f.read(16));d[Path(s).stem.lower()]=(off,sz)
 return f,d
mf,mt=packtable('materials')
mats={};texs={};issues=[];cache={};meshpaths={f.stem.lower():f for f in pc.glob('*.compressed_mesh')};texpaths={f.stem.lower():f for f in pc.glob('*.texture')}
def material(n):
 if n in mats:return
 tex='';cut=False;shader='';source=''
 if n.lower() in mt:
  o,sz=mt[n.lower()];mf.seek(o);source=mf.read(sz).decode('utf8','replace')
  for k in ['DIFFR_tex','DIFFR_A','diffuse_tex','base_color_tex','DIFFR','albedo_tex','DIFFR_B']:
   m=re.search('(?im)^'+k+r'\s+"([^"]+)"',source)
   if m and m[1].lower() not in ['white','black'] and m[1].lower() in texpaths:tex=m[1];break
  m=re.search(r'(?im)^shader\s+"([^"]+)"',source);shader=m[1] if m else ''
  cut=bool(re.search(r'(?im)^flag\s+(?:alpha_test|alpha_cutout|cutout)\b|^use_alpha_test\s+true',source))
 if tex and tex.lower() not in texs:
  f=texpaths[tex.lower()]
  try:
   d,b=decode(f,40);w,h=struct.unpack_from('<HH',b,12);fmt=b[20];assert fmt in (0,1),(fmt,w,h)
   row=((w+3)//4)*(16 if fmt else 8);stride=(row+255)//256*256
   raw=b''.join(d[i*stride:i*stride+row] for i in range((h+3)//4))
   img=Image.frombytes('RGBA',(w,h),raw,'bcn',(3,'DXT5') if fmt else (1,'DXT1'));img.thumbnail((512,512),Image.Resampling.LANCZOS)
   # Original diffuse alpha is often roughness. Keep alpha in the PNG for cutout materials.
   base=f.stem;img.save(out/'Textures'/(base+'.png'),compress_level=2);texs[tex.lower()]=base
  except Exception as e:issues.append('texture '+f.stem+' '+str(e));texs[tex.lower()]=''
 mats[n]={'name':n,'tex':texs.get(tex.lower(),''),'sourceShader':shader,'cutout':cut}
def exportmesh(n):
 if n in cache:return cache[n]
 d,h=decode(meshpaths[n.lower()],12);nv=struct.unpack_from('<I',d,4)[0];sm=struct.unpack_from('<I',d,52)[0];skin=bool(d[14]);stride=20 if skin else 12
 pos=np.ndarray((nv,3),'<f4',buffer=d,offset=56,strides=(stride,4)).copy()
 uv=np.ndarray((nv,2),'<f4',buffer=d,offset=56+stride*nv,strides=(20,4)).copy()
 off=56+nv*(stride+24);groups=np.frombuffer(d,'<u4',sm*3,off).reshape(-1,3);off+=sm*12;length,_=struct.unpack_from('<II',d,off);off+=8
 ni=sum(int(a[1]) for a in groups);width=length//ni;assert width in (2,4) and length==ni*width and ni%3==0
 assert d[off:off+2]==b'\x00\x00'; idx=np.frombuffer(d,'<u'+str(width),ni,off+2).astype('<u4');assert idx.max()<nv
 # Material names follow both index streams; the second stream (wire/alternate indices) varies by model.
 total2=struct.unpack_from('<I',d,off-4)[0];secondCount=total2//4
 candidates=[off+length+secondCount,off+length+total2//2,off+length+total2,off+length]
 def sl(i):
  names=[]
  for _ in range(sm):
   if i+2>len(d):return
   l=struct.unpack_from('<H',d,i)[0];i+=2
   if l>220 or l<1 or not re.fullmatch(rb'[ -~]+',d[i:i+l]):return
   names.append(d[i:i+l].decode());i+=l
  return names
 names=next((v for i in candidates if (v:=sl(i))), None)
 if not names:
  # Locate a length-delimited run of the declared number of material names, at or after the first index buffer.
  for m in re.finditer(rb'(?=[\x01-\xc8]\x00[A-Za-z0-9_][ -~]{2})',d[off+length:]):
   v=sl(off+length+m.start())
   if v and all(x.lower() in mt or x.lower()=='default' for x in v):names=v;break
 if not names:names=['Default']*sm;issues.append('unresolved materials '+n)
 for nm in names:material(nm)
 pos=pos[:,[0,2,1]].copy();uv[:,1]=1-uv[:,1]
 assert np.isfinite(pos).all() and np.isfinite(uv).all()
 with (out/'Meshes'/(n+'.ssmesh')).open('wb') as f:
  f.write(struct.pack('<4sIII',b'SSM1',nv,ni,sm));f.write(pos.astype('<f4').tobytes());f.write(uv.astype('<f4').tobytes());f.write(idx.astype('<u4').tobytes());f.write(groups[:,1].astype('<u4').tobytes())
 cache[n]=names;return names
def overrides(b,st):
 j=st; arr=[]
 if b[j:j+3]!=b'\xfd\x20\x00':return arr
 j+=3
 for _ in range(2):
  cnt=struct.unpack_from('<Q',b,j)[0];j+=8;arr=[]
  for i in range(cnt):l=struct.unpack_from('<Q',b,j)[0];j+=8;arr.append(b[j:j+l].decode('utf8','replace'));j+=l
 return arr
def xf(b,st,p):
 # Locate this record by its first changed field: x, previous x (=0) and current x.
 pre=b[max(0,st-2600):st];needle=struct.pack('<Hff',0,0,p[0]);start=pre.rfind(needle)
 if start<0:raise ValueError('entity transform origin missing')
 fields={};seg=pre[start+10:]
 for fld in range(1,10):
  df=1. if fld in [3,4,5,9] else 0.
  x=seg.find(b'\xfd'+struct.pack('<Hf',fld,df))
  if x>=0:fields[fld]=struct.unpack_from('<f',seg,x+7)[0]
 q=[fields.get(i,1. if i==9 else 0.) for i in range(6,10)];scale=[fields.get(i,1.) for i in [3,5,4]]
 assert abs(sum(i*i for i in q)-1)<0.025 and all(math.isfinite(v) for v in scale)
 tint=[]
 for k in (22,23,24):
  loc=seg.find(b'\xfd'+struct.pack('<Hf',k,1.));tint.append(struct.unpack_from('<f',seg,loc+7)[0] if loc>=0 else 1.)
 return [-q[0],-q[2],-q[1],q[3]],scale,tint
def main():
 b=entry('levels','data-common/overworld.entities');items=[]
 for n,p,st,end in meshslots(b):
  if abs(p[0]-80)>14 or abs(p[1]-69.7)>10 or not -4<=p[2]<=6:continue
  if not n.lower() in meshpaths or n.lower().startswith(('editorui','game_ex_cam','gameplay_objects_sphere')):continue
  try:
   q,s,tint=xf(b,st,p);names=exportmesh(n);ov=overrides(b,st+19+len(n));materialnames=[ov[i] if i<len(ov) and ov[i] else nm for i,nm in enumerate(names)]
   for nm in materialnames:material(nm)
   actor=n.lower()=='queen'
   # Move only the live player: the map contains her spawn position, the screenshot is one tile left and one south.
   pos=[(79 if actor else p[0])-80,p[2],(70 if actor else p[1])-69]
   items.append(dict(mesh=n,p=pos,q=q,s=s,tint=tint,mat=materialnames,entityOffset=st,actor=actor))
  except Exception as e:issues.append('entity '+n+': '+repr(e))
 payload={'items':items,'materials':list(mats.values())}
 (out/'Data'/'Overworld.json').write_text(json.dumps(payload,separators=(',',':')),encoding='utf8')
 (Path(__file__).parent/'extraction.json').write_text(json.dumps(dict(region='overworld',source='data/levels.package:data-common/overworld.entities',entities=len(items),meshes=len(cache),textures=len([v for v in texs.values() if v]),materials=len(mats),issues=collections.Counter(issues)),indent=2),encoding='utf8')
 print('instances',len(items),'meshes',len(cache),'materials',len(mats),'textures',len(texs),'issues',len(issues),flush=True)
if __name__=='__main__':main()

