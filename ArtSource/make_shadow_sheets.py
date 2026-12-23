"""Compose genuine GLES outputs only, no fake HUD or effects."""
from PIL import Image,ImageDraw,ImageFont
import json,sys,numpy as np
from pathlib import Path
p=Path(sys.argv[1]);stats=json.loads((p/'shadow-stats.json').read_text())['comparison']
F=lambda s,b=False:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans'+('-Bold' if b else '')+'.ttf',s)
BG='#0b1621';PAPER='#e9f4f4';MUTED='#a4b8c5'
def cmp(indices,name):
 W=1154;can=Image.new('RGB',(W,80+len(indices)*994+60),BG);d=ImageDraw.Draw(can)
 d.text((16,12),'Мягкие тени • Ultra',font=F(29,True),fill=PAPER)
 d.text((W-16,26),'НЕОНОВЫЙ ЭКСПРЕСС   /   0.4.2',anchor='ra',font=F(15,True),fill=MUTED)
 for n,i in enumerate(indices):
  y=64+n*994
  title=['Полярная линия • 72 м','Красный каньон • 330 м','Красный каньон • состав, 12 м'][i]
  d.text((16,y),title,font=F(19,True),fill=PAPER)
  for j,mode in enumerate(['off','on']):
   im=Image.open(p/f'shadow-{i}-{mode}.png').resize((553,963),Image.Resampling.LANCZOS)
   x=16+j*569;can.paste(im,(x,y+25));d.rectangle((x+12,y+36,x+174,y+67),fill='#192935');d.text((x+20,y+38),['Без теней','PCF 3×3'][j],font=F(17,True),fill=PAPER)
 y=80+len(indices)*994
 d.text((16,y+3),'Геометрия игры / OpenGL ES, не Unity. Одна камера и поза; изменена только теневая карта.',font=F(14),fill=MUTED)
 d.text((16,y+25),'1024², один направленный источник, 48 м, общий игровой микшер света. Не тест FPS.',font=F(14),fill=MUTED)
 can.save(p/name,quality=94,optimize=True)
cmp([0,1],'Ultra-Shadow-Comparison.jpg');cmp([2],'Train-Shadow-Comparison.jpg')
W=1260;H=775;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
d.text((16,12),'Тень Вектора меняется при смене полосы',font=F(26,True),fill=PAPER)
def fmt(x):return f'{x:,}'.replace(',',' ')
for j,(name,subtitle) in enumerate([('mask','Средняя полоса'),('moved-mask','Левая полоса'),('relight-mask','Свет повёрнут на 20°')]):
 im=Image.open(p/f'shadow-1-{name}.png').crop((80,600,640,1130)).resize((402,381),Image.Resampling.LANCZOS)
 x=16+j*413;can.paste(im,(x,62));d.text((x,451),subtitle,font=F(16,True),fill=PAPER)
 d.text((x,483),[f'{fmt(stats[1]["shadowCoverage"])} затенённых пикс.',f'Изменено {fmt(stats[1]["laneMoveMaskDelta>=12"])} пикс.',f'Изменено {fmt(stats[1]["lightAzimuthMaskDelta>=12"])} пикс.'][j],font=F(14),fill=MUTED)
a=np.asarray(Image.open(p/'shadow-1-mask.png'))[:,:,0].astype(int);b=np.asarray(Image.open(p/'shadow-1-moved-mask.png'))[:,:,0].astype(int)
delta=np.abs(a-b).astype('uint8');im=Image.fromarray(delta).crop((80,600,640,1130)).resize((240,227),Image.Resampling.LANCZOS)
can.paste(im,(16,524));d.text((274,537),'Разница масок (яркий = изменившийся пиксель)',font=F(18,True),fill=PAPER)
d.text((274,578),'В режиме маски курьер не рисуется в кадр: меняется',font=F(16),fill=MUTED)
d.text((274,602),'только его тень на окружении. Чёрный = закрытый свет.',font=F(16),fill=MUTED)
d.text((274,647),'Внешняя проверка GPU-теней OpenGL ES, не Unity.',font=F(16),fill=MUTED)
d.text((274,671),'Поворот света — контрольный эксперимент, не обещание',font=F(16),fill=MUTED)
d.text((274,695),'реализованного игрового цикла дня и ночи.',font=F(16),fill=MUTED)
can.save(p/'Shadow-Mask-Validation.jpg',quality=93,optimize=True)
if (p/'lava-130.png').exists() and (p/'lava-136.png').exists():
 W,H=1154,1128;can=Image.new('RGB',(W,H),BG);d=ImageDraw.Draw(can)
 d.text((16,12),'Красный каньон • расплав',font=F(29,True),fill=PAPER)
 d.text((W-16,26),'НЕОНОВЫЙ ЭКСПРЕСС   /   0.4.2',anchor='ra',font=F(15,True),fill=MUTED)
 for i,z in enumerate([130,136]):
  x=16+569*i;im=Image.open(p/f'lava-{z}.png').resize((553,983),Image.Resampling.LANCZOS)
  d.text((x,48),f'{142-z} м до опасной зоны',font=F(17,True),fill=PAPER);can.paste(im,(x,74))
 d.text((16,1067),'Геометрия игры / OpenGL ES, не Unity. Настоящий шейдер лавы; реальная ширина 4,30 м.',font=F(14),fill=MUTED)
 d.text((16,1093),'Без HUD, знаков и других препятствий. Левая полоса остаётся свободной.',font=F(14),fill=MUTED)
 can.save(p/'Canyon-Lava-Preview.jpg',quality=94,optimize=True)
