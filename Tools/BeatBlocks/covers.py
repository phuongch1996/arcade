"""Generate original miniature landscape covers for Beat Blocks from geometric shapes."""
from pathlib import Path
import random, math
from PIL import Image, ImageDraw
from itertools import product
themes=[
("apricot_arcade","15377a","ff8474","ffe193","pines"),
("velvet_circuit","2d0d4c","e73368","ffbc79","city"),
("lagoon_letters","023977","37d7c7","ffe5a2","sea"),
("ember_relay","5c1937","fd5d34","ffe780","peaks"),
("paper_comets","27367e","b581ec","fff1dc","stars"),
("night_orchard","0a1c40","1a868d","e2ffba","pines"),
("lemon_lanterns","ca4e56","ffbb45","fff4b3","city")]
out=Path("Assets/Resources/ArcadeArt/Beat")
out.mkdir(exist_ok=True)
for i,(name,a,b,c,scene) in enumerate(themes):
 r=random.Random(i+14)
 rgb=lambda s:tuple(bytes.fromhex(s))
 blend=lambda s,t,k:tuple(round(x*(1-k)+y*k) for x,y in zip(s,t))
 im=Image.new("RGB",(480,480))
 d=ImageDraw.Draw(im)
 for y in range(480):
  d.line((0,y,480,y),blend(rgb(a),rgb(b),min(1,y/255)))
 for j in range(110):
  x,y=r.randrange(480),r.randrange(175)
  d.ellipse((x,y,x+2,y+2),fill=rgb(c))
 x=170 if i%2 else 298
 for rad in range(120,46,-1):
  k=(120-rad)/74
  ImageDraw.Draw(im,"RGBA").ellipse((x-rad,139-rad,x+rad,139+rad),fill=(*rgb(c),int(k*6)))
 d.ellipse((x-46,93,x+46,185),rgb(c))
 if scene=="stars":
  for sx,sy in [(164,80),(285,140),(52,115)]:
   d.polygon([(sx,sy),(sx+139,sy-70),(sx+4,sy+4)],rgb(c))
 for n in range(4):
  color=blend(rgb(b),(8,10,32),.38+n*.17)
  if scene=="city":
   for x in range(0,480,32):
    y=r.randint(88,224)+n*49
    d.rectangle((x,y,x+32,480),color)
    if r.random()<.4:d.line((x+20,y,x+20,y-29),color,3)
    for h in range(7):
     if r.random()<.5:d.rectangle((x+6,y+9+h*10,x+11,y+12+h*10),rgb(c))
  else:
   points=[(x,168+39*n+r.randint(-45,45)+35*math.sin(x/63+n)) for x in range(0,505,24)]
   d.polygon(points+[(480,480),(0,480)],color)
   if scene=="pines":
    for x,y in points:
     h=r.randrange(30,135)
     for j in range(3):
      top=y-h+j*h*.24
      d.polygon([(x,top),(x-15,top+h*.66),(x+15,top+h*.66)],color)
 if scene=="sea":
  for y in range(205,480):
   d.line((0,y,480,y),blend(rgb(b),(4,28,71),(y-205)/252))
   if r.random()<.5:
    u=x+r.randrange(-23,23)
    d.line((u,y,u+r.randrange(7,60),y),rgb(c),2)
 for y in range(200,480):
  ImageDraw.Draw(im,'RGBA').line((0,y,480,y),(6,9,22,int(235*((y-200)/280)**.65)))
 im.save(out/(name+'.png'))
