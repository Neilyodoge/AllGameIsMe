"""Selective Vision VBin model decoder, verified against Gujian3 source bounds.
Output retains every LOD/submesh, original skeleton hierarchy and UNORM16 weights.
No dependency on engine SDK code. Coordinate conversion is done by the Unity importer.
"""
from pathlib import Path
import struct,re,json,math

def chunks(b):
 assert b[:4]==b'VBIN'
 out={};p=12
 while p<len(b):
  tag,size=struct.unpack_from('<4sI',b,p);assert b[p+size+12:p+size+16]==tag,(p,tag,size)
  out[tag]=b[p+8:p+size+12];p+=size+20
 assert p==len(b)
 return out

def parse(path):
 b=Path(path).read_bytes();c=chunks(b)
 stride=struct.unpack_from('<H',b,44)[0];nv=struct.unpack_from('<I',b,96)[0];ni,bits=struct.unpack_from('<II',b,109)
 assert bits in (16,32)
 normal,uv=struct.unpack_from('<HH',b,50);normal&=0xfff;uv&=0xfff
 color=struct.unpack_from('<H',b,48)[0]
 vertices=[]
 for i in range(nv):
  p=134+i*stride;v=struct.unpack_from('<3f',b,p);n=tuple(x/127.5-1 for x in b[p+normal:p+normal+3][::-1]);t=struct.unpack_from('<2f',b,p+uv)
  rgba=b[p+color:p+color+4] if color!=65535 else bytes([255]*4)
  assert all(math.isfinite(x) for x in (*v,*n,*t))
  vertices.append((*v,*n,*t,*rgba))
 indices=struct.unpack_from('<%d%s'%(ni,'H' if bits==16 else 'I'),b,134+nv*stride)
 assert min(indices)>=0 and max(indices)<nv
 sb=struct.unpack_from('<6f',c[b'SDNB']);bounds=[min(v[j] for v in vertices) for j in range(3)]+[max(v[j] for v in vertices) for j in range(3)]
 assert max(abs(x-y) for x,y in zip(bounds,sb))<.02,(path,bounds,sb)
 d=c[b'MBUS'];nc=struct.unpack_from('<I',d,8)[0];p=12;nodes=[]
 for i in range(nc):
  n=struct.unpack_from('<I',d,p+36)[0];assert n<1000
  name=d[p+40:p+40+n].decode('utf8',errors='replace');nodes.append(name);p+=42+n
 count=struct.unpack_from('<I',d,p)[0];p+=4
 assert p+count*64+4==len(d),(path,p,count,len(d))
 subs=[]
 for j in range(count):
  v=struct.unpack_from('<8I6f2i',d,p+j*64);node=v[-1];lod=0
  if node>=0:
   m=re.search(r'_lod(\d+)',nodes[node],re.I)
   if m:lod=int(m[1])
  subs.append(dict(start=v[0],count=v[1],material=v[-2],node=node,lod=lod))
 assert sum(s['count'] for s in subs)==ni
 mats=[];d=c[b'SRTM'];count=struct.unpack_from('<I',d)[0];p=8
 for i in range(count):
  tag,size=struct.unpack_from('<4sI',d,p);assert tag==b'LRTM'
  m=d[p+8:p+size+12];length=struct.unpack_from('<I',m,2)[0];name=m[6:6+length].decode('utf8',errors='replace')
  refs=[x.decode('ascii').replace('\\','/') for x in re.findall(rb'[\x20-\x7e]+\.(?:tga|dds|bmp)',m,re.I)]
  mats.append(dict(name=name,textures=refs,flags=list(m[6+length:6+length+36])))
  p+=size+20
 assert max(s['material'] for s in subs)<len(mats)
 bones=[];weights=[]
 if b'LEKS' in c:
  d=c[b'LEKS'];version,n=struct.unpack_from('<HH',d);p=4
  for i in range(n):
   length=struct.unpack_from('<I',d,p)[0];p+=4;name=d[p:p+length].decode('utf8',errors='replace');p+=length
   parent,*v=struct.unpack_from('<h14f',d,p);p+=58;assert -1<=parent<i
   bones.append(dict(name=name,parent=parent,inversePosition=v[:3],inverseRotation=v[3:7],position=v[7:10],rotation=v[10:14]))
  assert p+6==len(d)
 if b'THGW' in c:
  d=c[b'THGW'];p=4
  for i in range(nv):
   count=struct.unpack_from('<H',d,p)[0];p+=2;row=[struct.unpack_from('<HH',d,p+j*4) for j in range(count)];p+=count*4
   assert 1<=count<=4 and all(bone<len(bones) for bone,w in row)
   assert abs(sum(w for bone,w in row)-65535)<=2
   weights.append(row)
  assert p+4==len(d)
 return dict(name=Path(path).stem,vertexCount=nv,indexCount=ni,stride=stride,bounds=bounds,materials=mats,submeshes=subs,nodes=nodes,bones=bones),vertices,indices,weights

def convert(source,dest):
 meta,vs,ids,ws=parse(source);dest=Path(dest);dest.parent.mkdir(parents=True,exist_ok=True)
 with dest.with_suffix('.bin').open('wb') as f:
  f.write(struct.pack('<4sIII',b'GJM1',len(vs),len(ids),len(ws)))
  for v in vs:f.write(struct.pack('<8f4B',*v))
  f.write(struct.pack('<%dI'%len(ids),*ids))
  for row in ws:
   f.write(struct.pack('<B',len(row)))
   for bone,w in row:f.write(struct.pack('<Hf',bone,w/65535))
 dest.with_suffix('.json').write_text(json.dumps(meta,ensure_ascii=False),encoding='utf8')
 return meta

if __name__=='__main__':
 from zfs_source import ROOT,WORK
 results=[]
 for p in (ROOT/'RecoveredArt/Gujian3/Original').rglob('*.model'):
  m=convert(p,WORK/'Converted'/p.stem);results.append(m)
 print('Converted',len(results),'models;',sum(m['vertexCount'] for m in results),'vertices;',sum(sum(s['count'] for s in m['submeshes'] if s['lod']==0)//3 for m in results),'LOD0 triangles')

