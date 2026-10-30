"""Export/disassemble the source shaders used to decode Folca material buffers."""
from pathlib import Path
import ctypes,sys
r=Path(__file__).resolve().parents[2];sys.path.insert(0,str(r/'Tools/Granblue'))
from granblue_archive import Archive
arc=Archive('D:/game/steam/steamapps/common/Granblue Fantasy Relink')
out=r/'RecoveredArt/GranblueFantasyRelink/Folca/Shaders';out.mkdir(parents=True,exist_ok=True)
lib=ctypes.WinDLL('d3dcompiler_47.dll');fn=lib.D3DDisassemble
fn.argtypes=[ctypes.c_void_p,ctypes.c_size_t,ctypes.c_uint,ctypes.c_char_p,ctypes.POINTER(ctypes.c_void_p)];fn.restype=ctypes.c_long
paths=[f'shader/{stage}/model/{stage}_{name}.{extension}'
 for stage,extension in [('ps','pso'),('vs','vso')]
 for name in ['uberenv','uberenv_layer2','plantshake','uberenv_plantpivotpainter']+(['plantshake_alphaclip'] if stage=='ps' else [])]
paths += ['shader/ps/lighting/deferreddirlight.pso','shader/ps/filter/ps_filter_fog_overlay.pso']
paths += [f'shader/render/filter/{name}.pso' for name in
          ['filtershaderfog','filterheightfog','iblfog','tonemap_hdrtoldr','tonemap_hdrtoldr_notonemap']]
paths += [f'shader/ps/model/foward/lookdev/ps_character{name}lookdev.pso' for name in ['skin','metal']]
paths += ['shader/lighting/ibllighting.pso','shader/cs/lighting/localiblcs.cso']
paths += ['shader/cs/lighting/ambientarealightcs_sh.cso']
paths += ['shader/ps/model/ps_uberenv_layer2_plantpivotpainter.pso']
paths += ['shader/cs/filter/cs_generate_color_correction_lut.cso','shader/ps/filter/color_correction_hdr.pso','shader/render/filter/filterbloom.pso']
paths += ['shader/ps/model/ps_foliage_grass.pso','shader/ps/model/ps_foliage_grass_dither.pso','shader/vs/model/vs_foliage.vso']
for path in paths:
  b=arc.read(path)
  raw=r/'RecoveredArt/GranblueFantasyRelink/Raw'/path;raw.parent.mkdir(parents=True,exist_ok=True);raw.write_bytes(b)
  start=b.find(b'DXBC')
  if start<0:raise ValueError(f'No DXBC in {path}')
  data=b[start:];blob=ctypes.c_void_p();buf=ctypes.create_string_buffer(data);hr=fn(buf,len(data),0,None,ctypes.byref(blob))
  if hr:raise RuntimeError((path,hr))
  vt=ctypes.cast(blob,ctypes.POINTER(ctypes.POINTER(ctypes.c_void_p))).contents
  try:
   ptr=ctypes.WINFUNCTYPE(ctypes.c_void_p,ctypes.c_void_p)(vt[3])(blob)
   size=ctypes.WINFUNCTYPE(ctypes.c_size_t,ctypes.c_void_p)(vt[4])(blob)
   (out/(Path(path).name+'.asm')).write_bytes(ctypes.string_at(ptr,size))
  finally:ctypes.WINFUNCTYPE(ctypes.c_uint,ctypes.c_void_p)(vt[2])(blob)
  print(path)

