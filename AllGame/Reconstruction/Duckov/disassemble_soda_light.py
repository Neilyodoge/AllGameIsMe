"""Read the shipped SodaPointLight D3D11 programs; no process injection or game execution."""
import ctypes,json,hashlib,sys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'Temp/DuckovWork/PythonDeps'))
import UnityPy
from UnityPy.helpers import CompressionHelper
source=Path('D:/game/steam/steamapps/common/Escape from Duckov/Duckov_Data/globalgamemanagers.assets')
output=ROOT/'Assets/_DuckovStudy/Art/CombatSource/ShaderEvidence';output.mkdir(parents=True,exist_ok=True)
env=UnityPy.load(str(source));reader=env.file.objects[89];shader=reader.read()
assert shader.m_ParsedForm.m_Name=='SodaPointLight'
(output/'parsed.json').write_text(json.dumps(reader.read_typetree()['m_ParsedForm'],indent=2),encoding='utf-8')
api=ctypes.WinDLL('d3dcompiler_47.dll');fn=api.D3DDisassemble
fn.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_uint,ctypes.c_char_p,ctypes.POINTER(ctypes.c_void_p)];fn.restype=ctypes.c_long
blob=bytes(shader.compressedBlob);index=0
for offsets,lengths,sizes in zip(shader.offsets,shader.compressedLengths,shader.decompressedLengths):
 for off,ln,sz in zip(offsets,lengths,sizes):
  data=CompressionHelper.decompress_lz4(blob[off:off+ln],sz);pos=0
  while True:
   pos=data.find(b'DXBC',pos)
   if pos<0:break
   length=int.from_bytes(data[pos+24:pos+28],'little')
   if length<32 or pos+length>len(data):raise ValueError('Invalid DXBC bounds')
   dxbc=data[pos:pos+length];pos+=length
   buf=ctypes.create_string_buffer(dxbc);out=ctypes.c_void_p()
   result=fn(buf,len(dxbc),0,None,ctypes.byref(out))
   if result:raise RuntimeError(result)
   table=ctypes.cast(out,ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
   try:
    ptr=ctypes.WINFUNCTYPE(ctypes.c_void_p,ctypes.c_void_p)(table[3])(out)
    size=ctypes.WINFUNCTYPE(ctypes.c_size_t,ctypes.c_void_p)(table[4])(out)
    (output/f'program_{index}.asm').write_bytes(ctypes.string_at(ptr,size).rstrip(b'\0'))
   finally:ctypes.WINFUNCTYPE(ctypes.c_ulong,ctypes.c_void_p)(table[2])(out)
   index+=1
(output/'source.json').write_text(json.dumps({'source':str(source),'path_id':89,'sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'programs':index,'method':'LZ4 decompression and D3DDisassemble'},indent=2),encoding='utf-8')
print(f'Disassembled {index} original SodaPointLight shader programs')
