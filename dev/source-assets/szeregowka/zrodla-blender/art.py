import numpy as np
from PIL import Image, ImageDraw, ImageFilter
import math, random
O='/home/claude/work/art/'; W,H=1000,1400
def grain(im,a=7):
    n=np.random.default_rng(1).normal(0,a,(im.size[1],im.size[0],1)); return Image.fromarray((np.asarray(im).astype(float)+n).clip(0,255).astype('uint8'))
def sv(im,n): grain(im.filter(ImageFilter.GaussianBlur(.8))).save(O+n+'.jpg',quality=92)
def new(c,s=(W,H)): im=Image.new('RGB',s,c); return im,ImageDraw.Draw(im)
im,d=new('#efe8dc'); 
for r,c in((420,'#c98f6b'),(310,'#e2c3a4'),(200,'#8c9a86')): d.pieslice((500-r,820-r,500+r,820+r),180,360,fill=c); d.rectangle((500-r,820,500+r,1160),fill=c)
d.ellipse((640,180,860,400),fill='#d9a441'); sv(im,'luki')
im,d=new('#e9e4da'); random.seed(3)
for k,c in enumerate(('#c9cfc9','#a9b6ad','#82958b','#5d7469','#3c5249')):
    y=520+k*150; pts=[(0,H)]; p=random.random()*6
    for x in range(0,W+20,10): pts.append((x,y+90*math.sin(x/190+p)+40*math.sin(x/71+p*2)+12*math.sin(x/23)))
    pts.append((W,H)); d.polygon(pts,fill=c)
d.ellipse((560,200,760,400),fill='#e7cfa6'); sv(im,'gory')
im,d=new('#f3efe7'); random.seed(8)
def leafbranch(x0,y0,ang,L,c):
    x,y=x0,y0
    for i in range(22):
        nx,ny=x+math.cos(ang)*L/22,y+math.sin(ang)*L/22; d.line((x,y,nx,ny),fill=c,width=7); x,y=nx,ny; ang+=.018
        if i>3:
            for s in(-1,1):
                a=ang+s*.85; l=150*(1-i/26); p=[]
                for t in np.linspace(0,1,14): w=.19*l*math.sin(math.pi*t**.8); p.append((x+math.cos(a)*l*t-math.sin(a)*w,y+math.sin(a)*l*t+math.cos(a)*w))
                for t in np.linspace(1,0,14): w=-.19*l*math.sin(math.pi*t**.8); p.append((x+math.cos(a)*l*t-math.sin(a)*w,y+math.sin(a)*l*t+math.cos(a)*w))
                d.polygon(p,fill=c)
leafbranch(420,1300,-1.72,1050,'#5f7361'); leafbranch(560,1310,-1.25,820,'#9aa88f'); sv(im,'liscie')
im,d=new('#e6ded2'); random.seed(5)
for c,b in(('#2f3a40',(120,160,640,760)),('#b5623f',(430,560,900,1060)),('#d8b98a',(180,860,560,1260))): d.ellipse(b,fill=c)
for k in range(9): d.line((140,300+k*26,820,210+k*26),fill='#efe8dc',width=4)
sv(im,'kola')
a=np.zeros((1000,1600,3)); y,x=np.mgrid[0:1000,0:1600]/1000.; r=np.random.default_rng(2); f=np.zeros_like(x)
for k in range(26): f+=np.sin(x*r.uniform(-9,9)+y*r.uniform(-9,9)+1.6*np.sin(x*r.uniform(-4,4)+y*r.uniform(-5,5)+r.uniform(0,6))+r.uniform(0,6))/(1+k*.25)
f=(f-f.min())/(f.max()-f.min()); pal=np.array([[38,52,62],[92,112,118],[196,190,178],[236,228,214],[201,140,92]],float); t=f*4; i=np.clip(t.astype(int),0,3); w=(t-i)[...,None]; a=pal[i]*(1-w)+pal[i+1]*w
sv(Image.fromarray(a.astype('uint8')),'abstrakcja')
im,d=new('#f4f0e8'); random.seed(11)
for k in range(5):
    pts=[]; 
    for t in np.linspace(0,1,60): pts.append((120+760*t,300+k*190+110*math.sin(t*6.3+k*.9)*math.cos(t*2+k)))
    d.line(pts,fill=['#2c2c2c','#b77b57','#7d8d80','#2c2c2c','#c9a66b'][k],width=14,joint='curve')
sv(im,'linie')
im,d=new('#dfe6e6'); # dziecięcy balon
for k,(x,y,s,c) in enumerate(((500,520,300,'#e39a7b'),(790,300,110,'#8fb0a9'),(210,300,90,'#e8c77d'))):
    d.ellipse((x-s*.85,y-s,x+s*.85,y+s*.8),fill=c)
    for j in(-.45,0,.45): d.arc((x+j*s-s*.4*abs(j)-8,y-s,x+j*s+s*.4*abs(j)+8,y+s*.8),90 if j<0 else 270,270 if j<0 else 90,fill='#f5efe4',width=6)
    d.line((x-s*.5,y+s*.6,x-s*.16,y+s*1.25),fill='#6b5a4c',width=5); d.line((x+s*.5,y+s*.6,x+s*.16,y+s*1.25),fill='#6b5a4c',width=5); d.rounded_rectangle((x-s*.18,y+s*1.25,x+s*.18,y+s*1.5),12,fill='#a77a55')
for x,y in((180,1150),(560,1230),(860,1080)):
    for o in(-70,0,70): d.ellipse((x+o-70,y-55-(30 if o==0 else 0),x+o+70,y+55),fill='#f6f6f2')
sv(im,'balony')
print('ok')
