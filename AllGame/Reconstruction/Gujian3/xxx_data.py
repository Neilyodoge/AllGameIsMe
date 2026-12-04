"""Read Gujian3 encrypted XML assets; format reference GuJian3Manager (MIT)."""
import re,struct,json
from zfs_source import ROOT,WORK,read,extract,catalog

def keys():
 text=(WORK/'Reference/src_GuJian3Tool_Program.cs').read_text(encoding='utf8-sig'.replace('utf8','utf-8'))
 return {json.loads('"'+p+'"').replace('\\','/'):json.loads('"'+v+'"') for p,v in re.findall(r'\{ "((?:[^"\\]|\\.)*)", "((?:[^"\\]|\\.)*)" \}',text)}

def decrypt(data,key):
 k=struct.unpack('<4I',key.encode('ascii'));out=bytearray(data);delta=0x9E3779B9
 for offset in range(0,len(out),256):
  size=min(256,len(out)-offset);n=size//4
  if n>1:
   v=list(struct.unpack_from('<%dI'%n,out,offset));rounds=6+52//n;total=(rounds*delta)&0xffffffff;y=v[0]
   for _ in range(rounds):
    e=(total>>2)&3
    for p in range(n-1,-1,-1):
     z=v[p-1] if p else v[-1]
     mx=(((z>>5)^(y<<2))+((y>>3)^(z<<4)))^((total^y)+(k[(p&3)^e]^z))
     v[p]=(v[p]-mx)&0xffffffff;y=v[p]
    total=(total-delta)&0xffffffff
   struct.pack_into('<%dI'%n,out,offset,*v)
  for j in range(n*4,size):out[offset+j]^=(size-j)^0xb7
 return bytes(out)

def xml(name):
 raw=read(name)
 if name.endswith('.xxx'):raw=decrypt(raw,keys()[name])
 try:return raw.decode('utf-8-sig')
 except UnicodeDecodeError:return raw.decode('gb18030')

if __name__=='__main__':
 import xml.etree.ElementTree as ET,collections
 for name in ['asset/avatar/actor1_default.avatar','asset/avatar/actor1.avatar','asset/maps/m02/elems.xxx','asset/maps/m03/elems.xxx','asset/maps/q13/elems.xxx']:
  s=xml(name);p=WORK/'Probe'/name;p.parent.mkdir(parents=True,exist_ok=True);p.with_suffix('.xml').write_text(s,encoding='utf8');r=ET.fromstring(s)
  print('FILE',name,'chars',len(s),'root',r.tag,'tags',collections.Counter(x.tag for x in r.iter()).most_common(12));print(s[:3000])
