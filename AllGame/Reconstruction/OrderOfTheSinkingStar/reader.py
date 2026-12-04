from pathlib import Path
import re,struct,sys,math,collections
from functools import lru_cache
from os import environ
root=Path(environ.get('SINKING_STAR_ROOT', 'D:/BaiduNetdiskDownload/Order.of.the.Sinking.Star.Build.26825502/Order.of.the.Sinking.Star.Build.26825502')); pc=root/'data-pc'
def entry(archive,name):
 with (root/'data'/(archive+'.package')).open('rb') as f:
  f.seek(struct.unpack_from('<Q',f.read(64),16)[0]); n=struct.unpack_from('<Q',f.read(64),8)[0]
  for _ in range(n):
   l=struct.unpack('<I',f.read(4))[0]; key=f.read(l+1)[:-1].decode(); size,off=struct.unpack('<QQ',f.read(16))
   if key==name:f.seek(off);return f.read(size)
 raise KeyError(name)
def lz4(src):
 out=bytearray();i=0
 def length(t):
  nonlocal i
  if t==15:
   while 1:
    v=src[i];i+=1;t+=v
    if v!=255:break
  return t
 while i<len(src):
  token=src[i];i+=1;n=length(token>>4);out.extend(src[i:i+n]);i+=n
  if i==len(src):break
  off=int.from_bytes(src[i:i+2],'little');i+=2;n=length(token&15)+4
  if not 0<off<=len(out):raise ValueError('bad lz4')
  if off>=n: out+=out[len(out)-off:len(out)-off+n]
  else:out+=(out[-off:]*((n+off-1)//off))[:n]
 return out
def meshraw(n):
 b=(pc/(n+'.compressed_mesh')).read_bytes();sz=struct.unpack_from('<I',b,8)[0];d=lz4(b[12:]);assert len(d)+12==sz;return d
def meshslots(b):
 # Explicit: fd <u16> <u64 default string length=0> <u64 new length> <name>
 rx=b'\xfd\x1f\x00'+b'\x00'*8+rb'(.{8})([A-Za-z0-9_ .~-]{1,180})(?=\xfd)'
 for m in re.finditer(rx,b,re.S):
  l=struct.unpack('<Q',m[1])[0]
  if l!=len(m[2]):continue
  j=m.end();n=m[2].decode()
  if b[j:j+3]==b'\xfd\x20\x00':
   j+=3; a=struct.unpack_from('<Q',b,j)[0];j+=8
   if a>64:continue
   for k in range(a):ll=struct.unpack_from('<Q',b,j)[0];j+=8+ll
   a=struct.unpack_from('<Q',b,j)[0];j+=8
   if a>64:continue
   for k in range(a):ll=struct.unpack_from('<Q',b,j)[0];j+=8+ll
  pos=[0.,0.,0.]
  for k in range(3):
   if b[j:j+3]==bytes([253,33+k,0]):
    pos[k]=struct.unpack_from('<f',b,j+7)[0];j+=11
  yield n,pos,m.start(),j

