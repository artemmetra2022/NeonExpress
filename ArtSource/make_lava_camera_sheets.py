"""Compose matched actual 60Hz traced-camera GLES comparisons only."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,sys
p=Path(sys.argv[1]);stats=json.loads((p/'lava-metrics-360-smoothed.json').read_text())['comparisons']
def m(d,v,s):return next(x for x in stats if x['distance']==d and x['version']==v and x['speed']==s)
F=lambda s,b=False:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if b else '')+'.ttf',s)
BG='#0b1621';PAPER='#e9f4f4';MUTED='#a4b8c5'
W,H=1480,1420;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
d.text((16,12),'30 м до лавы • сглаженная камера с реальной балкой',font=F(27,True),fill=PAPER)
for j,version in enumerate(('042','043')):
 x=16+732*j;a=m(30,version,13)
 im=Image.open(p/f'{version}-lava-30m-720-smooth13.png')
 d.text((x,49),f'0.4.{version[-1]} • {a["moltenPixels"]} ярких пикс. @ 360×640',font=F(18,True),fill=PAPER)
 can.paste(im,(x,77))
d.text((16,1368),'OpenGL ES, не Unity. RunnerKinematics и SmoothDamp 60 Гц; скорость 13 м/с; отставание 1,98 м.',font=F(15),fill=MUTED)
d.text((16,1392),'Правая полоса штатного обхода; неизменная камера, поза и сцена. Без HUD, без обозначений лавы.',font=F(15),fill=MUTED)
can.save(p/'Lava-Smoothed-Beam-Comparison.jpg',quality=95,optimize=True)
W,H=1512,1510;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
d.text((16,12),'Реальная трасса камеры • 13 / 30 м/с, 30 / 24 м до лавы',font=F(27,True),fill=PAPER)
for i,(speed,dist) in enumerate(((13,30),(13,24),(30,30),(30,24))):
 row=i//2;pair=i%2;start=16+pair*748;y=64+row*704
 for j,version in enumerate(('042','043')):
  a=m(dist,version,speed);x=start+372*j
  d.text((x,y),f'{speed} м/с • {dist} м • 0.4.{version[-1]}',font=F(16,True),fill=PAPER)
  im=Image.open(p/f'{version}-lava-{dist}m-360-smooth{speed}.png');assert im.size==(360,640)
  can.paste(im,(x,y+24))
  txt=f'{a["moltenPixels"]} ярких пикс. расплава' if a['moltenPixels'] else '0 • закрыто реальной балкой'
  d.text((x,y+667),txt,font=F(15),fill='#f9b37c' if not a['moltenPixels'] else MUTED)
d.text((16,1467),'Сравнение пикселей с отдельным чистым контрольным кадром. Камера сглажена, а не телепортирована.',font=F(14),fill=MUTED)
d.text((16,1490),'OpenGL ES; расчёт обычных жестов и камеры с nominal floor contact, не Unity CharacterController/FPS.',font=F(14),fill=MUTED)
can.save(p/'Lava-Smoothed-Mobile-Matrix.jpg',quality=95,optimize=True)
