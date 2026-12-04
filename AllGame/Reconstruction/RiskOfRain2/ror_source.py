"""Small UnityFS CAB index and lazy dependency loading for local RoR2 bundles."""
import sys,json,struct
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
sys.path[:0]=[str(ROOT/'Temp/DuckovWork/PythonDeps'),str(ROOT/'Reconstruction/Duckov')]
import UnityPy
from UnityPy.helpers import CompressionHelper
from original_typetree import create_generator,read_behaviour
DATA=Path('D:/game/steam/steamapps/common/Risk of Rain 2/Risk of Rain 2_Data')
BUNDLES=DATA/'StreamingAssets/aa/StandaloneWindows64'

def cstr(f):
 b=bytearray()
 while True:
  c=f.read(1)
  if not c:raise EOFError('Unterminated bundle header')
  if c==b'\0':return b.decode('utf8')
  b.extend(c)

def index_bundles():
 import io
 cache=ROOT/'Temp/Ror3C/cab_index.json'
 if cache.exists():return json.loads(cache.read_text())
 result={}
 for p in BUNDLES.glob('*.bundle'):
  with p.open('rb') as f:
   if cstr(f)!='UnityFS':raise ValueError(p)
   version=struct.unpack('>I',f.read(4))[0];cstr(f);cstr(f)
   size,compressed,uncompressed,flags=struct.unpack('>QIII',f.read(20))
   if version>=7:f.seek((f.tell()+15)&~15)
   if flags&128:f.seek(size-compressed)
   b=f.read(compressed);mode=flags&63
   if mode in (2,3):b=CompressionHelper.decompress_lz4(b,uncompressed)
   elif mode==1:b=CompressionHelper.decompress_lzma(b)
   elif mode!=0:raise ValueError(mode)
   stream=io.BytesIO(b);stream.seek(16);blocks=struct.unpack('>I',stream.read(4))[0];stream.seek(blocks*10,1)
   files=struct.unpack('>I',stream.read(4))[0]
   for _ in range(files):
    stream.read(20);name=cstr(stream)
    result[name.lower()]=p.name
 cache.parent.mkdir(parents=True,exist_ok=True);cache.write_text(json.dumps(result),encoding='utf8');return result

def load(patterns):
 index=index_bundles();env=UnityPy.Environment();used=set();original=env.find_file
 def add(path):
  if path.name not in used:used.add(path.name);env.load_file(str(path))
 def find(name):
  try:return original(name)
  except FileNotFoundError:
   key=name.rsplit('/',1)[-1].lower()
   if key not in index:raise
   add(BUNDLES/index[key]);return original(name)
 env.find_file=find
 for pat in patterns:
  for path in BUNDLES.glob(pat):add(path)
 return env,used,create_generator(DATA,'2021.3.45f2')
