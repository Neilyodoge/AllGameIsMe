from pathlib import Path
import sys,struct,json,re,collections
R=Path(__file__).resolve().parent;W=R/'Work';sys.path.insert(0,str(W/'PythonDeps'))
import UnityPy
D=Path('D:/game/steam/steamapps/common/Disco Elysium/disco_Data')
ROOT=R.parents[1]; A=ROOT/'Assets/_DiscoElysiumStudy'; T=A/'Art/Textures'
from PIL import Image,ImageDraw
import texture2ddecoder as td
import ctypes as ct
import numpy as np
def recover():
 # PackedHeightRG is a separate codec from the BC1 color pages. The original
 # plugin accepts (decoder, source, byteCount, RG8-output). No game process.
 lib=ct.CDLL(str(D/'Plugins/x86_64/AmplifyTextureNative.dll'))
 lib.CreatePageDecoder.argtypes=[ct.c_uint,ct.c_void_p,ct.c_ubyte];lib.CreatePageDecoder.restype=ct.c_void_p
 lib.DecodePackedHeightRG.argtypes=[ct.c_void_p,ct.c_void_p,ct.c_uint,ct.c_void_p];lib.DecodePackedHeightRG.restype=ct.c_int
 lib.DestroyPageDecoder.argtypes=[ct.c_void_p];lib.DestroyPageDecoder.restype=None
 decoder=lib.CreatePageDecoder(136,bytes([1,0,85]),1);assert decoder
 output=ct.create_string_buffer(136*136*2)
 f=UnityPy.load(str(D/'sharedassets2.assets')).file
 vt=f.objects[2769];assert vt.peek_name()=='whirling-vt-01'
 guid=re.search(rb'[a-f0-9]{32}',vt.get_raw_data())[0].decode()
 sf=UnityPy.load(str(D/'sharedassets6.assets')).file
 T.mkdir(parents=True,exist_ok=True)
 with (D/'AmplifyTexture'/(guid+'.vtc2')).open('rb') as fp:
  n,m=struct.unpack('<II',fp.read(8))
  blocks={k:(a,s) for k,a,s in struct.iter_unpack('<IQI',fp.read(n*16))}
  pages={r[0]:r[1:] for r in struct.iter_unpack('<III5H',fp.read(m*22))};base=fp.tell()
  def page(pid,layer):
   bi,off,*sizes=pages[pid];assert off+sum(sizes)<=blocks[bi][1]
   fp.seek(base+blocks[bi][0]+off+sum(sizes[:layer]));raw=fp.read(sizes[layer])
   if layer==1:
    assert lib.DecodePackedHeightRG(decoder,raw,len(raw),output)==0
    rg=np.frombuffer(output.raw,dtype=np.uint8).reshape(136,136,2)
    rgb=np.zeros((136,136,3),dtype=np.uint8);rgb[:,:,:2]=rg
    return Image.fromarray(rgb).crop((4,4,132,132))
   assert raw[:2]==b'Hx' 
   width,height=struct.unpack_from('>HH',raw,12);assert width==height==136
   bc=td.unpack_unity_crunch(raw);decode={0:td.decode_bc1,7:td.decode_bc5}[raw[18]];rgba=decode(bc,136,136)
   return Image.frombytes('RGBA',(136,136),rgba,'raw','BGRA').crop((4,4,132,132))
  contact=Image.new('RGB',(4*288,5*288))
  for mi,i in enumerate([40,41,42,43]):
   mat=sf.objects[i].read();v=dict(mat.m_SavedProperties.m_Colors)['_VTInfoBlock']
   x=round((v.b%1)*512);span=round(v.r*512);y=round(-v.a*512)-span
   for layer in range(5):
    if '--height-only' in sys.argv and layer!=1:continue
    if '--packed-only' in sys.argv and layer<2:continue
    tile=Image.new('RGBA',(span*128,span*128))
    for row in range(span):
     for col in range(span):
      tile.paste(page(x+col+(y+row)*512,layer),(128*col,128*row))
    if layer not in (0,1):tile=tile.resize((2048,2048),Image.Resampling.LANCZOS)
    tile=tile.convert('RGB') if tile.getextrema()[-1]==(255,255) else tile
    tile.save(T/(mat.m_Name+'_'+'CNOHS'[layer]+'.png'),compress_level=2)
    contact.paste(tile.resize((288,288)).convert('RGB'),(mi*288,layer*288))
   print(mat.m_Name,x,y,span,flush=True)
  if len(sys.argv)==1:contact.save(W/'paint-contact.jpg')
 lib.DestroyPageDecoder(decoder)
if __name__=='__main__':recover()
