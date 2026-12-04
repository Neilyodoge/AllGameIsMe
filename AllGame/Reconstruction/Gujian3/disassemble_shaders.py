"""Use Windows D3DDisassemble for read-only source shader analysis."""
import ctypes,struct,re,zlib
from pathlib import Path
from zfs_source import WORK
lib=ctypes.WinDLL('d3dcompiler_47.dll');fn=lib.D3DDisassemble;fn.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_uint,ctypes.c_char_p,ctypes.POINTER(ctypes.c_void_p)];fn.restype=ctypes.c_long

def disassemble(data):
 ptr=ctypes.c_void_p();buf=ctypes.create_string_buffer(data);hr=fn(buf,len(data),0,None,ctypes.byref(ptr))
 if hr<0:raise ValueError(hr)
 vt=ctypes.cast(ptr,ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
 get=ctypes.WINFUNCTYPE(ctypes.c_void_p,ctypes.c_void_p)(vt[3]);size=ctypes.WINFUNCTYPE(ctypes.c_size_t,ctypes.c_void_p)(vt[4]);release=ctypes.WINFUNCTYPE(ctypes.c_ulong,ctypes.c_void_p)(vt[2])
 try:return ctypes.string_at(get(ptr),size(ptr)).rstrip(bytes([0])).decode('utf8',errors='replace')
 finally:release(ptr)

if __name__=='__main__':
 root=WORK/'Shaders';total=0
 for p in root.glob('*.sc'):
  b=p.read_bytes();i=0;n=0
  while True:
   i=b.find(b'DXBC',i)
   if i<0:break
   if i+32>len(b):break
   size=struct.unpack_from('<I',b,i+24)[0]
   if not 32<=size<=len(b)-i:i+=4;continue
   data=b[i:i+size];i+=size
   text=disassemble(data)
   if '\nps_5_' in text or '\nps_4_' in text:(root/(p.stem+'_ps'+str(n)+'.asm')).write_text(text,encoding='utf8');total+=1
   n+=1
 print('Disassembled',total,'pixel shaders')

 # Vision bundles store each DXBC inside a zlib record. The preceding two
 # uint32 values are uncompressed/compressed lengths; use both to bound reads.
 for p in sorted(root.glob('*.vShaderBin')):
  b=p.read_bytes();blocks=0
  for match in re.finditer(b'\x78[\x01\x5e\x9c\xda]',b):
   i=match.start()
   if i<8:continue
   plain,packed=struct.unpack_from('<II',b,i-8)
   if not 32<=plain<=32*1024*1024 or not 2<=packed<=len(b)-i:continue
   try:data=zlib.decompress(b[i:i+packed])
   except zlib.error:continue
   if len(data)!=plain or not data.startswith(b'DXBC'):continue
   asm=disassemble(data)
   if re.search(r'^ps_[45]_',asm,re.M):
    (root/(p.stem+'_'+str(i)+'.asm')).write_text(asm,encoding='utf8');blocks+=1
  print(p.stem,blocks,'pixel shaders')
