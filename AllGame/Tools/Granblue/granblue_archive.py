"""Read-only GBFR archive reader; selected exports never modify the installation.
Format reference: Nenkai/GBFRDataTools, IndexFile.fbs and Archive.cs.
"""
from __future__ import annotations
import argparse, bisect, hashlib, json, struct, sys
from functools import lru_cache
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(Path(__file__).parent / 'PythonDeps'))
sys.path.insert(0, str(ROOT / 'Temp/PythonDeps'))
import xxhash
import lz4.block

class Archive:
    def __init__(self, source):
        self.source = Path(source).resolve()
        self.index = (self.source / 'data.i').read_bytes()
        self.sha256 = hashlib.sha256(self.index).hexdigest()
        self.table = self.u32(0)
        self.vtable = self.table - struct.unpack_from('<i', self.index, self.table)[0]
        self.hashes = self.vector(3, '<Q', 8)
        self.indexers = self.vector(4, '<iII', 12)
        self.chunks = self.vector(5, '<QIIIBBBB', 24)
        assert len(self.hashes) == len(self.indexers)
        assert all(self.hashes[i] < self.hashes[i+1] for i in range(len(self.hashes)-1))
        self.paths = {}
        for path in (Path(__file__).parent / 'filelist.txt').read_text(encoding='utf-8-sig').splitlines():
            key = self.hash_path(path)
            i = bisect.bisect_left(self.hashes, key)
            if i < len(self.hashes) and self.hashes[i] == key:
                self.paths[path.lower()] = i
    def u32(self, offset): return struct.unpack_from('<I', self.index, offset)[0]
    def vector(self, field, fmt, stride):
        f = struct.unpack_from('<H', self.index, self.vtable + 4 + field*2)[0]
        if not f: return []
        p = self.table+f; p += self.u32(p); count = self.u32(p)
        rows = [struct.unpack_from(fmt, self.index, p+4+i*stride) for i in range(count)]
        return [r[0] for r in rows] if fmt == '<Q' else rows
    @staticmethod
    def hash_path(path): return xxhash.xxh64_intdigest(path.replace('\\','/').lower().encode('utf-8'))
    def entry(self, path):
        i = self.paths.get(path.lower())
        if i is None:
            key = self.hash_path(path); i = bisect.bisect_left(self.hashes, key)
            if i == len(self.hashes) or self.hashes[i] != key: raise FileNotFoundError(path)
        return i, self.indexers[i]
    @lru_cache(maxsize=6)
    def chunk(self, chunk_id):
        offset, size, unpacked, alignment, flag, pad, archive, pad2 = self.chunks[chunk_id]
        with (self.source / f'data.{archive}').open('rb') as stream:
            stream.seek(offset); raw = stream.read(size)
        if len(raw) != size: raise IOError(f'Truncated data.{archive}: {chunk_id}')
        decoded = lz4.block.decompress(raw, uncompressed_size=unpacked) if size != unpacked else raw
        if len(decoded) != unpacked: raise IOError(f'Invalid decoded size: {chunk_id}')
        return decoded
    def read(self, path):
        i,(chunk_id,size,offset) = self.entry(path)
        if chunk_id < 0: return b''
        decoded = self.chunk(chunk_id)
        if offset+size > len(decoded): raise IOError(f'Invalid file bounds: {path}')
        return decoded[offset:offset+size]
    def export(self, paths, target):
        target=Path(target).resolve()
        if target == self.source or self.source in target.parents: raise ValueError('Output cannot be inside game installation')
        manifest=[]
        for path in sorted(set(paths),key=lambda s:self.entry(s)[1][0]):
            relative=Path(path)
            if relative.is_absolute() or '..' in relative.parts:raise ValueError(path)
            output=(target/relative).resolve()
            if target not in output.parents:raise ValueError(path)
            data=self.read(path); sha=hashlib.sha256(data).hexdigest()
            output.parent.mkdir(parents=True,exist_ok=True)
            if not output.exists() or hashlib.sha256(output.read_bytes()).hexdigest()!=sha:output.write_bytes(data)
            i,(chunk_id,size,offset)=self.entry(path)
            manifest.append(dict(path=path,hash=f'{self.hashes[i]:016x}',size=size,sha256=sha,chunk=chunk_id,offset_in_chunk=offset,archive=(self.chunks[chunk_id][6] if chunk_id>=0 else None)))
        return manifest

def main():
    ap=argparse.ArgumentParser(); ap.add_argument('--source',default='D:/game/steam/steamapps/common/Granblue Fantasy Relink'); ap.add_argument('--prefix',action='append',default=[]); ap.add_argument('--path',action='append',default=[]); ap.add_argument('--output',type=Path); args=ap.parse_args()
    arc=Archive(args.source); paths=[p for p in arc.paths if any(p.startswith(x.lower()) for x in args.prefix)] + args.path
    print(json.dumps(dict(index_sha256=arc.sha256,entries=len(arc.hashes),mapped=len(arc.paths),selected=len(paths),bytes=sum(arc.entry(p)[1][1] for p in paths))))
    if args.output:
        rows=arc.export(paths,args.output); (args.output/'extraction_manifest.json').write_text(json.dumps(dict(index_sha256=arc.sha256,files=rows),ensure_ascii=False,indent=2),encoding='utf-8')
    else:
        for p in paths:print(p,arc.entry(p)[1][1])
if __name__=='__main__':main()
