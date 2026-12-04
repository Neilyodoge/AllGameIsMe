"""Print the gallery's own labels only. All displayed swatches are separate 3D meshes."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
from reader import root
import json
base=Path(__file__).resolve().parents[2]/'Assets/_SinkingStarStudy/LookDev'
stats=json.loads((Path(__file__).parent/'lookdev_counts.json').read_text(encoding='utf8'))
fontdir=root/'data/fonts'
paper='#19232b'; border='#476168';accent='#8ed1bb';ink='#f2f1e9';sub='#afc1c5'
def font(sz,style='sans'):
    return ImageFont.truetype(str(fontdir/{'sans':'NotoSansCJKsc-Regular.otf','serif':'SourceHanSerifCN-SemiBold.otf','number':'Inconsolata.otf'}[style]),sz)
def drawtext(pos,txt,size,fill=ink,style='sans',anchor='lt'):
    d.text(pos,txt,font=font(size,style),fill=fill,anchor=anchor)
im=Image.new('RGB',(2048,1280),paper);d=ImageDraw.Draw(im)
d.rectangle((40,44,50,191),fill=accent)
drawtext((78,50),'沉星之序  /  美术资源研究',25,accent)
drawtext((72,89),'材质与纹理展厅',92,ink,'serif')
drawtext((1970,64),'索引   00   /   总览',28,accent,anchor='rt')
drawtext((1970,135),f"{stats['uniqueTexturePlanes']:,} 张原始贴图    /    {stats['materialPlanes']:,} 组材质样片",29,sub,anchor='rt')
d.line((70,219,1978,219),fill=border,width=2)
captions=['沙地 · 基础色','岩面 · 基础色','木地板 · 基础色','放射地砖 · 基础色','布料 · 基础色','沙地 · 法线','屋瓦 · 遮罩','玫瑰 · 植被图集','跳石岛 · 区域染色','跳石岛 · 双层材质']
for idx,label in enumerate(captions):
    x=(idx%5-2)*3.;z=1.65-(idx//5)*3.14;cx=1024+x*128;cy=640-z*128
    d.rectangle((cx-130,cy-130,cx+130,cy+130),fill=border)
    d.rectangle((cx-128,cy-128,cx+128,cy+128),fill='#243039')
    drawtext((cx-128,cy+147),f'{idx+1:02}',25,accent,'number');drawtext((cx-79,cy+144),label,26)
d.line((70,1104,1978,1104),fill=border,width=2)
drawtext((72,1146),'浏览方式',27,accent)
drawtext((230,1145),'工具 → 沉星之序 → 材质展厅导航',34)
drawtext((1970,1150),'选择展区，或按原文件名搜索',27,sub,anchor='rt')
im.save(base/'导览铭牌.png',optimize=True)
titles=['基础色','法线','遮罩与通道','区域染色','水面与特效','其他纹理','地形与岩石','建筑与铺装','植被','道具与其他','水面与特效']
im=Image.new('RGB',(1024,128*16),paper);d=ImageDraw.Draw(im)
for i,title in enumerate(titles):
    y=i*128;d.rectangle((12,y+17,18,y+107),fill=accent)
    drawtext((41,y+24),'原始贴图区' if i<6 else '材质样片区',24,accent)
    drawtext((39,y+59),title,42,ink,'serif')
    drawtext((990,y+48),f'{(i if i<6 else i-6)+1:02}',46,sub,'number','rt')
im.save(base/'展区铭牌.png',optimize=True)
