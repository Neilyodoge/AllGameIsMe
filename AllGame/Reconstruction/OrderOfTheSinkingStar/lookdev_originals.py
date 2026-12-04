"""Pack the exact original top mip, preserving BC blocks / RGBA bytes for the Editor."""
from lookdev_catalogue import gallery,here,texpaths,decode
from pathlib import Path
import struct,zlib,json
def main():
    rows=json.loads((gallery/'Catalogue.json').read_text(encoding='utf8'))['raw'];folder=here/'原尺寸纹理库';folder.mkdir(exist_ok=True)
    index=[];pack=-1;stream=None
    try:
        for i,row in enumerate(rows):
            f=texpaths[row['name'].lower()];b=f.read_bytes();w,h=row['width'],row['height'];fmt=row['fmt']
            d=b[40:] if len(b)==struct.unpack_from('<I',b,8)[0] else decode(f,40)[0]
            stride=w*4 if fmt==5 else (w+3)//4*{0:8,1:16,2:8,3:16}[fmt];ny=h if fmt==5 else (h+3)//4;pitch=(stride+255)//256*256
            top=b''.join(d[y*pitch:y*pitch+stride] for y in range(ny));assert len(top)==stride*ny
            enc=zlib.compressobj(1,zlib.DEFLATED,-15);buf=enc.compress(top)+enc.flush()
            if stream is None or stream.tell()+len(buf)>48*1024*1024:
                if stream:stream.close()
                pack+=1;stream=(folder/('maps-%03d.bin'%pack)).open('wb')
            off=stream.tell();stream.write(buf);index.append(dict(name=row['name'],pack=pack,offset=off,length=len(buf),size=len(top)))
    finally:
        if stream:stream.close()
    (folder/'index.json').write_text(json.dumps({'entries':index},ensure_ascii=False,separators=(',',':')),encoding='utf8')
    print(len(index),'original level-zero textures;',pack+1,'packs;',sum(r['length'] for r in index),'bytes')
if __name__=='__main__':main()
