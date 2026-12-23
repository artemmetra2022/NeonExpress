"""Compose actual native-resolution GLES frames; no artistic modification."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,sys
p=Path(sys.argv[1]);stats=json.loads((p/'lava-metrics-360.json').read_text())['comparisons']
def m(d,v,beam=False):
 return next(x for x in stats if x['distance']==d and x['version']==v and x['time']==1.7 and x['beam']==beam)
F=lambda s,b=False:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if b else '')+'.ttf',s)
BG='#0b1621';PAPER='#e9f4f4';MUTED='#a4b8c5'
# 360-native panels at pixel-exact size. No scaling, far contrast visible to reader.
W,H=1512,1480;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
d.text((16,12),'Расплав • видимость на мобильном 360×640',font=F(29,True),fill=PAPER)
d.text((W-16,22),'NX   /   0.4.3',anchor='ra',font=F(15,True),fill=MUTED)
for idx,distance in enumerate((30,24,12,6)):
 row=idx//2;pair=idx%2;start=16+pair*748;y=52+row*704
 for j,version in enumerate(('042','043')):
  x=start+372*j;a=m(distance,version)
  im=Image.open(p/f'{version}-lava-{distance}m-360.png');assert im.size==(360,640)
  d.text((x,y),f'{distance} м  •  0.4.{version[-1]}',font=F(18,True),fill=PAPER)
  can.paste(im,(x,y+26));d.text((x,y+671),f'{a["moltenPixels"]} ярких пикс. расплава',font=F(15),fill=MUTED)
d.text((16,1453),'Одинаковые фон, поза, время и камера. Реальные материалы и меши; OpenGL ES, не кадр Unity. Без HUD и знаков.',font=F(14),fill=MUTED)
can.save(p/'Lava-Mobile-Comparison.jpg',quality=95,optimize=True)
# Actual scene beam on centre lane. Right-lane bypass, same pose and camera both versions.
W,H=1480,1408;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
d.text((16,12),'30 м до лавы • реальный обход балки справа',font=F(29,True),fill=PAPER)
for j,version in enumerate(('042','043')):
 x=16+732*j;a=m(30,version,True)
 im=Image.open(p/f'{version}-lava-30m-720-beam.png');assert im.size==(720,1280)
 d.text((x,52),f'0.4.{version[-1]} • {a["moltenPixels"]} ярких пикс. при 360×640',font=F(19,True),fill=PAPER)
 can.paste(im,(x,81))
d.text((16,1373),'OpenGL ES, не Unity. Балка с собственной штатной индикацией. Лава — без знаков / HUD.',font=F(15),fill=MUTED)
d.text((16,1396),'Видимость зависит от полосы; левый ракурс может быть полностью закрыт балкой.',font=F(13),fill=MUTED)
can.save(p/'Lava-Real-Beam-Comparison.jpg',quality=95,optimize=True)
# Same camera close-detail comparison at original crop scale; show texture and silhouette.
W,H=1480,1408;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
d.text((16,12),'Расплав • реальная волновая поверхность, 6 м',font=F(29,True),fill=PAPER)
for j,version in enumerate(('042','043')):
 x=16+732*j;im=Image.open(p/f'{version}-lava-6m-720.png')
 can.paste(im,(x,80));d.text((x,49),f'0.4.{version[-1]}',font=F(19,True),fill=PAPER)
d.text((16,1375),'Одна камера и поза; изменена только лава. Геометрия игровой модели / OpenGL ES, не Unity.',font=F(15),fill=MUTED)
d.text((16,1397),'Волны и слегка движущиеся гребни ниже высоты безопасного прыжка; физика не менялась.',font=F(13),fill=MUTED)
can.save(p/'Lava-Detail-BeforeAfter.jpg',quality=95,optimize=True)
