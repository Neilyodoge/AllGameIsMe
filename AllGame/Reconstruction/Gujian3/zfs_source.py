"""Read-only selective Gujian 3 ZFS reader.
Format reference: Kaplas80/GuJian3Manager (MIT; adjacent license).
Uses the installed game's Oodle library. Never modifies the source installation.
"""
from pathlib import Path
import ctypes,struct,json,hashlib,collections
ROOT=Path(__file__).resolve().parents[2]
GAME=Path('D:/game/steam/steamapps/common/Gujian3')
WORK=ROOT/'Reconstruction/Gujian3/Work'
WORK.mkdir(parents=True,exist_ok=True)
lib=ctypes.CDLL(str(GAME/'bin64/oo2core_6_win64.dll'))
fn=lib.OodleLZ_Decompress
fn.argtypes=[ctypes.c_void_p,ctypes.c_longlong,ctypes.c_void_p,ctypes.c_longlong,ctypes.c_int,ctypes.c_int,ctypes.c_int,ctypes.c_void_p,ctypes.c_longlong,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_longlong,ctypes.c_int]
fn.restype=ctypes.c_longlong

def unpack(data):
 size,date,packed,chunk,mode,crc=struct.unpack_from('<qqqIHH',data)
 if not 0<=size<1024**3:raise ValueError(('invalid output size',size))
 if mode==0:
  out=data[32:32+size]
 else:
  count=(size+chunk-1)//chunk
  lens=struct.unpack_from('<%dI'%count,data,32);pos=32+count*4;output=[]
  for n in lens:
   want=struct.unpack_from('<I',data,pos)[0];src=data[pos+4:pos+n];pos+=n
   dst=ctypes.create_string_buffer(want);buf=ctypes.create_string_buffer(src)
   got=fn(buf,len(src),dst,want,1,0,0,None,0,None,None,None,0,3)
   if got!=want:raise ValueError(('Oodle decode failed',got,want))
   output.append(dst.raw)
  out=b''.join(output)
 if len(out)!=size:raise ValueError(('incorrect decoded length',len(out),size))
 return out

def catalog():
 cache=WORK/'catalog.json'
 if cache.exists():return json.loads(cache.read_text(encoding='utf8'))
 index=unpack((GAME/'data/_index/303.idx').read_bytes())
 (WORK/'303.idx.txt').write_bytes(index)
 names={}
 for line in index.decode('utf-8-sig').splitlines():
  key,name=line.split('\t',1);names.setdefault(key,[]).append(name.replace('\\','/'))
 locations={}
 for p in sorted((GAME/'data').glob('data???')):
  with p.open('rb') as f:
   assert f.read(4)==b'ZFS\0';pos=4;seen=set()
   while pos:
    if pos in seen:raise ValueError('loop in ZFS index')
    seen.add(pos);f.seek(pos);magic,pos=struct.unpack('<4sI',f.read(8));assert magic==b'[IX]'
    for row in struct.iter_unpack('<20sIIHH',f.read(4096*32)):
     key,offset,length,crc,flags=row
     if offset:locations[key.hex()]={'archive':p.name,'offset':offset,'length':length}
 result={}
 for key,paths in names.items():
  if key in locations:
   for path in paths:result[path]={'hash':key,**locations[key]}
 cache.write_text(json.dumps(result,ensure_ascii=False),encoding='utf8');return result

def read(name,entries=None):
 entries=entries or catalog();e=entries[name]
 with (GAME/'data'/e['archive']).open('rb') as f:f.seek(e['offset']);raw=f.read(e['length'])
 return unpack(raw)

def extract(name,destination,entries=None):
 # Never allow an archive path to escape the chosen output directory.
 dest=Path(destination).resolve();out=(dest/name).resolve()
 if not out.is_relative_to(dest):raise ValueError('invalid archive path')
 out.parent.mkdir(parents=True,exist_ok=True);data=read(name,entries);out.write_bytes(data);return out

if __name__=='__main__':
 c=catalog();print('FILES',len(c));print('EXTENSIONS',collections.Counter(Path(n).suffix for n in c).most_common(24))
 for category in ['asset/maps/','asset/characters/','asset/models/character','asset/actor']:
  matches=[n for n in c if n.lower().startswith(category)];print(category,len(matches),matches[:20])
 print('MODEL EXAMPLES',[n for n in c if n.endswith('.model')][:25])


