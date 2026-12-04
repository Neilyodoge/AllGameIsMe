"""Convert source R11G11B10_FLOAT environment cubemaps, preserving HDR values."""
import sys,struct,json,math
from pathlib import Path
import numpy as np
from zfs_source import ROOT,WORK

def decode(v,bits):
 mant=v&((1<<bits)-1);exp=(v>>bits)&31
 return np.where(exp==0,mant/(2**bits)*2**-14,(1+mant/(2**bits))*2.0**(exp.astype(np.int32)-15)).astype(np.float32)

items=[]
for p in (ROOT/'RecoveredArt/Gujian3/Original/asset/maps/m02/probers').glob('*.dds'):
 raw=p.read_bytes();size=struct.unpack_from('<I',raw,12)[0];mips=max(1,struct.unpack_from('<I',raw,28)[0]);fmt=struct.unpack_from('<I',raw,128)[0];assert fmt==26
 stride=sum(max(1,size>>m)**2*4 for m in range(mips));faces=[]
 for f in range(6):
  v=np.frombuffer(raw,dtype='<u4',count=size*size,offset=148+f*stride).reshape(size,size)
  faces.append(np.stack([decode(v,6),decode(v>>11,6),decode(v>>22,5)],axis=-1))
 # Unity face pixel order is bottom-up; DDS is top-down. Swap source Y/Z basis.
 converted=[]
 for f in range(6):
  colors=[]
  for y in range(size):
   vv=1-2*(y+.5)/size
   for x in range(size):
    u=2*(x+.5)/size-1
    d=[(1,-vv,-u),(-1,-vv,u),(u,1,vv),(u,-1,-vv),(u,-vv,1),(-u,-vv,-1)][f];sx,sy,sz=d[0],d[2],d[1]
    ax,ay,az=abs(sx),abs(sy),abs(sz)
    if ax>=ay and ax>=az:
     sf=0 if sx>0 else 1;su=(-sz if sx>0 else sz)/ax;sv=-sy/ax
    elif ay>=az:
     sf=2 if sy>0 else 3;su=sx/ay;sv=(sz if sy>0 else -sz)/ay
    else:
     sf=4 if sz>0 else 5;su=(sx if sz>0 else -sx)/az;sv=-sy/az
    ix=min(size-1,max(0,int((su+1)*.5*size)));iy=min(size-1,max(0,int((sv+1)*.5*size)));colors.append([*faces[sf][iy,ix],1])
  converted.append(colors)
 name=p.stem.rsplit('_',1)[0];dest=WORK/'Converted'/('cube_'+name+'.bin')
 with dest.open('wb') as f:f.write(struct.pack('<4sI',b'GJC1',size));f.write(np.array(converted,dtype='<f4').tobytes())
 values=np.concatenate([f.reshape(-1,3) for f in faces]);items.append(dict(name=name,file=dest.name,size=size,mean=values.mean(axis=0).tolist(),maximum=values.max(axis=0).tolist()))
(WORK/'Converted/cubes.json').write_text(json.dumps(dict(cubes=items)),encoding='utf8');print(items)
