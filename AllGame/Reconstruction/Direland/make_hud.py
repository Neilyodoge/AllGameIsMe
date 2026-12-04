from PIL import Image,ImageDraw
from pathlib import Path
import random,math
r=random.Random(121);out=Path('Assets/_DirelandStudy/Art')
W,H=396,60;a=Image.new('RGBA',(W,H));d=ImageDraw.Draw(a)
def box(p,c):d.rectangle(p,fill=c)
dark='#202027';metal='#636567';rim='#89928a'
def frame(x,y,w,h):
 box((x,y,x+w-1,y+h-1),dark);d.rectangle((x+1,y+1,x+w-2,y+h-2),outline=metal);d.line((x+3,y+2,x+w-4,y+2),fill=rim);d.line((x+1,y+1,x+1,y+h-3),fill='#777a78')
 for px in [x+3,x+w-4]:box((px,y+3,px,y+3),'#bdad91')
frame(41,19,311,40)
for j in range(8):
 x=50+j*37;frame(x,23,35,34);d.rectangle((x+4,27,x+30,52),fill='#2a2b2d')
 def line(pts,col,w=2):d.line([(x+i,24+k) for i,k in pts],fill=col,width=w)
 if j==0:
  line([(10,25),(21,8)],'#886345',4);line([(13,13),(20,4),(27,5),(26,10),(20,16),(15,16)],'#c5cccf',4);line([(15,13),(23,6)],'#eef0dc',2)
 elif j in [1,2]:
  line([(8,25),(24,7)],'#997054',4);line([(15,6),(24,6),(29,13)],'#858c93',4);line([(16,4),(24,5)],'#c3c6bd',2)
 elif j==3:line([(9,24),(21,12)],'#9f7556',4);line([(18,15),(27,4),(23,15)],'#bebeb8',4)
 elif j==4:line([(10,25),(22,10)],'#906c51',3);line([(17,8),(22,5),(26,9),(22,14),(17,13)],'#798388',4)
 elif j==5:
  line([(12,8),(22,23)],'#56bda1',6);line([(12,7),(17,13)],'#d8e1b9',3)
 elif j==7:
  line([(8,24),(24,7)],'#796146',3);line([(14,19),(24,12)],'#d77837',8);line([(16,15),(24,10)],'#f4bd61',3)
for x,color in [(31,(61,149,108)),(362,(203,130,54))]:
 d.ellipse((x-29,1,x+29,59),fill='#22232a',outline='#49434d',width=3)
 d.ellipse((x-25,5,x+25,55),fill='#393947',outline='#807780',width=2)
 for yy in range(-22,23):
  for xx in range(-22,23):
   if xx*xx+yy*yy<23*23:
    k=.82+.36*math.cos((yy+4)/19)+.22*math.exp(-((xx+8)**2+(yy+9)**2)/48)+r.random()*.05
    a.putpixel((x+xx,30+yy),(*[min(255,int(c*k)) for c in color],255))
 for j in range(10):
  t=j*math.tau/10;u=x+int(26*math.cos(t));v=30+int(26*math.sin(t));box((u-1,v-1,u+1,v+1),'#777678')
for j in range(10):
 x=61+12*j;d.polygon([(x,7),(x+2,5),(x+4,6),(x+6,4),(x+9,5),(x+9,8),(x+4,13)],fill='#a84946');d.point((x+2,6),fill='#e7ada1')
box((60,15,172,17),'#3b6b58');box((60,15,153,16),'#8fbc8b')
a.save(out/'冒险者工具栏.png')
