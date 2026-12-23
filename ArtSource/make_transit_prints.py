"""Original transit posters. Optional only; the bundled atlas has no runtime dependencies.
python make_transit_prints.py [font folder with DejaVuSans.ttf and DejaVuSans-Bold.ttf]
"""
from pathlib import Path
import math,sys,random
from PIL import Image,ImageDraw,ImageFont
R=Path(__file__).resolve().parents[1]
F=Path(sys.argv[1]) if len(sys.argv)>1 else Path('/usr/share/fonts/truetype/dejavu')
S=1
def font(h,b=False):return ImageFont.truetype(str(F/('DejaVuSans-Bold.ttf' if b else 'DejaVuSans.ttf')),h)
def dots(d,c,n=55):
 r=random.Random(44)
 for i in range(n):
  x,y=r.randrange(300),r.randrange(170,465);rad=r.choice([1,1,1,2]);d.ellipse((x-rad,y-rad,x+rad,y+rad),fill=c)
def wave(d,y,col,step=12,amp=28,phase=0,width=3):
 d.line([(x,y+int(amp*math.sin(phase+x/115))) for x in range(-5,311,step)],fill=col,width=width)
def rail(d,pts,thick,c,thin):d.line(pts,fill=c,width=thick,joint='curve');d.line(pts,fill=thin,width=2,joint='curve')
def print_(i):
 palettes=[('#153c50','#eedcae','#ed8e66'),('#262946','#f1ddba','#b097e9'),('#583a37','#f5e1b5','#e9927c'),('#254744','#f7e1b5','#ec9f70')]
 bg,ink,lead=palettes[i];im=Image.new('RGB',(300,600),bg);d=ImageDraw.Draw(im)
 d.text((19,15),'СЕРЕБРЯНАЯ ЛИНИЯ',font=font(14,True),fill=ink);d.line((19,40,278,40),fill=ink,width=1)
 d.text((18,56),['БЕРЕГ','ОРБИТА','КВАРТАЛ','ТИХИЙ'][i],font=font(48,True),fill=ink)
 d.text((21,115),['МАРШРУТ  /  04','НОЧНОЕ  /  ДЕПО','ВЕЧЕРНИЙ РЫНОК','МОРСКОЙ ПОРТ'][i],font=font(14,True),fill=lead)
 if i==0:
  d.ellipse((85,190,255,360),fill='#e8a56e')
  for j in range(8):d.polygon([(-5,330+j*12),(75,282+j*13),(147,306+j*11),(221,256+j*12),(320,287+j*8),(320,455),(-5,455)],fill=['#d9b786','#bf9b78','#94ab9e','#719e99','#5d9290','#417e85','#276b77','#245b69'][j])
  for x in range(-35,300,67):
   d.rectangle((x+3,308,x+10,408),fill='#163f50')
   d.arc((x+4,321,x+71,387),180,360,fill=ink,width=6)
  d.polygon([(-10,300),(305,291),(305,302),(-10,312)],fill=ink)
  d.polygon([(34,294),(41,281),(145,279),(160,289),(157,293)],fill='#efcc9a')
  d.line((43,286,145,282),fill='#354e53',width=3)
  for j in range(4):wave(d,418+j*13,'#67a7a5',amp=6,phase=j*.8)
 elif i==1:
  dots(d,ink);d.ellipse((81,210,226,355),fill='#deb98b');d.ellipse((103,228,203,329),fill='#eecaa2')
  for j,col in enumerate(['#a1c9be','#71abac','#a59bc8','#d2a37d']):
   cy=264+j*16;pts=[]
   for t in range(260):
    a=t/259*2*math.pi;x=137*math.cos(a);y=36*math.sin(a);g=math.radians(-22+j*14)
    pts.append((151+x*math.cos(g)-y*math.sin(g),cy+x*math.sin(g)+y*math.cos(g)))
   d.line(pts,fill=col,width=3)
  for x in range(-12,302,43):
   top=431-abs(142-x)*.30;d.rectangle((x,top,x+31,465),fill='#151b34')
   for k in range(3):d.rectangle((x+4,top+9+7*k,x+19,top+11+7*k),fill='#747b99')
 elif i==2:
  for j in range(8):
   xx=j*39-9;d.polygon([(xx-6,181),(xx+31,181),(xx+54,241),(xx+9,241)],fill=lead if j%2==0 else ink)
   d.pieslice((xx+7,229,xx+53,256),0,180,fill=lead if j%2==0 else ink)
  d.ellipse((40,403,268,431),fill='#ba825e');d.ellipse((72,398,235,419),fill=ink)
  d.ellipse((183,309,246,377),outline=ink,width=11)
  d.pieslice((66,252,205,408),0,180,fill=ink);d.ellipse((66,322,205,343),fill=ink);d.ellipse((73,325,199,338),fill='#634139')
  for j in range(3):d.line([(93+j*22+13*math.sin(t/11+j),311-t) for t in range(48)],fill=lead,width=3)
  for x in range(0,304,16):d.line((x,444,x+6,454),fill=lead,width=1)
 else:
  d.ellipse((52,216,220,384),fill='#da9a71')
  d.polygon([(-2,386),(51,352),(130,364),(198,333),(303,356),(303,457),(-2,457)],fill='#527c76')
  d.polygon([(163,222),(173,222),(183,392),(151,392)],fill=ink);d.rectangle((155,213,181,228),fill='#3a5550')
  d.polygon([(150,214),(169,200),(186,214)],fill=lead);d.rectangle((160,214,177,223),fill=ink)
  d.polygon([(115,387),(211,383),(209,389),(119,392)],fill=ink)
  for j in range(6):wave(d,399+j*13,['#284e51','#83a799','#507d76'][j%3],amp=7,phase=j*.6)
 d.rectangle((17,475,282,477),fill=ink);d.text((20,489),['ПУТЬ К ВОДЕ','ДВИЖЕНИЕ ГОРОДА','КАФЕ И МАСТЕРСКИЕ','ПРИБОЙ И МАЯКИ'][i],font=font(18,True),fill=ink)
 d.text((20,527),'NEON EXPRESS   /   '+('0'+str(i+1)),font=font(13),fill=lead)
 for j in range(20):d.rectangle((20+j*4,565,20+j*4+(2 if (j*7)%4 else 3),579-(j%3)*2),fill=ink)
 d.text((218,560),'0'+str(i+1),font=font(18,True),fill=ink)
 return im
atlas=Image.new('RGB',(1024,512))
for i in range(4):atlas.paste(print_(i).resize((256,512),Image.Resampling.LANCZOS),(i*256,0))
atlas.save(R/'Assets/Art/TransitPosters.png',optimize=True)
