"""Lossless GBFR metadata helpers. MessagePack repeated keys remain explicit."""
import json,struct,sys,re
from pathlib import Path
sys.path.insert(0,str(Path(__file__).parent/'PythonDeps'))
import msgpack

def pairs(items):
    d={}; duplicate_keys=set()
    for k,v in items:
        if k not in d:d[k]=v
        else:
            if k not in duplicate_keys:d[k]={'__pairs__':[d[k]]};duplicate_keys.add(k)
            d[k]['__pairs__'].append(v)
    return d

def decode_msg(data):return msgpack.unpackb(data,raw=False,strict_map_key=False,object_pairs_hook=pairs)

def walk(value):
    if isinstance(value,dict):
        yield value
        for v in value.values():yield from walk(v)
    elif isinstance(value,list):
        for v in value:yield from walk(v)

class FB:
    def __init__(self,b,p=None):self.b=b;self.p=struct.unpack_from('<I',b,0)[0] if p is None else p;self.v=self.p-struct.unpack_from('<i',b,self.p)[0]
    def field(self,n):
        size=struct.unpack_from('<H',self.b,self.v)[0]
        if 4+n*2>=size:return 0
        off=struct.unpack_from('<H',self.b,self.v+4+n*2)[0]
        return self.p+off if off else 0
    def value(self,n,fmt='<I',default=0):
        p=self.field(n);return struct.unpack_from(fmt,self.b,p)[0] if p else default
    def string(self,n):
        p=self.field(n)
        if not p:return ''
        p+=struct.unpack_from('<I',self.b,p)[0];size=struct.unpack_from('<I',self.b,p)[0];return self.b[p+4:p+4+size].decode('utf-8')
    def table(self,n):
        p=self.field(n);return FB(self.b,p+struct.unpack_from('<I',self.b,p)[0]) if p else None
    def vector(self,n,fmt=None,stride=None):
        p=self.field(n)
        if not p:return []
        p+=struct.unpack_from('<I',self.b,p)[0];size=struct.unpack_from('<I',self.b,p)[0];p+=4
        if fmt:return [struct.unpack_from(fmt,self.b,p+i*(stride or struct.calcsize(fmt))) for i in range(size)]
        return [FB(self.b,p+4*i+struct.unpack_from('<I',self.b,p+4*i)[0]) for i in range(size)]
    def strings(self,n):
        p=self.field(n)
        if not p:return []
        p+=struct.unpack_from('<I',self.b,p)[0];size=struct.unpack_from('<I',self.b,p)[0];p+=4;out=[]
        for i in range(size):
            q=p+4*i;q+=struct.unpack_from('<I',self.b,q)[0];ln=struct.unpack_from('<I',self.b,q)[0];out.append(self.b[q+4:q+4+ln].decode('utf-8'))
        return out
    def vec3(self,n):
        p=self.field(n);return list(struct.unpack_from('<3f',self.b,p)) if p else [0,0,0]

def layout(data):
    root=FB(data)
    return [dict(name=x.string(0),object_id=x.value(1),position=x.vec3(2),rotation=x.vec3(3),scale=x.vec3(4),entity_id=x.value(5),source_fields={str(i):data[x.field(i):x.field(i)+4].hex() for i in range(6,25) if x.field(i)}) for x in root.vector(1)]

def material(data):
    root=FB(data);pool=[v[0] for v in root.vector(3,'<f')]; mats=[]
    for m in root.vector(1):
        granite=m.table(3);params=[]
        for h,v,t in m.vector(0,'<IHB',8):
            count={2:1,3:2,4:3,5:4}.get(t)
            params.append(dict(hash=f'{h:08x}',value_type=t,raw_value=v,value=pool[v:v+count] if count else v))
        mats.append(dict(shader_type=m.value(5,'<B'),shader_sub_type=m.value(6,'<B'),shadow_type=m.value(7,'<B'),material_hash=f'{m.value(4):08x}',params=params,textures=[dict(hash=f'{x.value(0):08x}',name=x.string(1)) for x in m.vector(1)],constant_buffer_indices=[v[0] for v in m.vector(2,'<H')],granite=None if not granite else dict(page_file=granite.strings(0),layer_hashes=[f'{x[0]:08x}' for x in granite.vector(1,'<I')],tile_set=granite.value(4,'<B'),unk4=granite.value(2,'<B'),unk5=granite.value(3,'<B')),flags={str(i):m.value(i,'<B') for i in range(8,12)}))
    buffers=[dict(hash=f'{v.value(1):08x}',uints=[x[0] for x in v.vector(0,'<I')],floats=[x[0] for x in v.vector(0,'<f')]) for v in root.vector(2)]
    return dict(materials=mats,buffers=buffers,float_pool=pool)
