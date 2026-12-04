"""Inspect selected, locally extracted G3 templates using an isolated Lua 5.3 table."""
import sys,json
from pathlib import Path
root=Path(__file__).resolve().parent/'Work'
sys.path.insert(0,str(root/'PythonDeps'))
from lupa.lua53 import LuaRuntime
lua=LuaRuntime(encoding=None,unpack_returned_tuples=True)
load=lua.eval(b'function(bytes, env) assert(load(bytes,"material","b",env))() end')
stub=lua.eval(b'function(...) end')
def conv(x):
 if hasattr(x,'items'):return {str(conv(k)):conv(v) for k,v in x.items()}
 return x.decode('utf8',errors='replace') if isinstance(x,bytes) else x
params={};defaults={}
for p in sorted((root/'Shaders').glob('Mesh_G3_Ch_*.luac')):
 name=p.stem.removeprefix('Mesh_G3_Ch_')
 env=lua.table()
 for k in ('InstanceData','Constants','ShadingModels','CullMode','ApplyMask','RenderState','BlendMode','TransparencyType'):env[k.encode()]=lua.table()
 for k in ('AddShader','AddMeshGeometryStageShader','AddMeshTranslucencyStageShader','AddMeshShadowStageDefaultShader','AddMeshShadowStageShader','AddMeshVelocityStageShader','AddMeshMaskStageShader','SetTexture'):env[k.encode()]=stub
 b=p.read_bytes();load(b[:13]+bytes([8])+b[13:],env)
 if name in ('Skin','Cloth','Cloth2','Eye','Hair','HairA','EyeBlend'):
  env[b'OnInitialize'](env)
  defaults[name]={'defaults':conv(env[b'InstanceData']),'constants':conv(env[b'Constants'])}
 try:params[p.stem]=conv(env[b'OnGetParams']() or env[b'InstanceData'])
 except Exception as e:print(p.stem,'parameter description unavailable:',str(e).splitlines()[0])
for f,rows in [('template-params',params),('source-defaults',defaults)]:
 (root/'Shaders'/(f+'.json')).write_text(json.dumps(rows,ensure_ascii=False,indent=2,sort_keys=True),encoding='utf8')
