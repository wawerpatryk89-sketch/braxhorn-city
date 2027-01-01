import numpy as np,random
from PIL import Image,ImageDraw,ImageFilter
import os
os.makedirs('/home/claude/dom/art',exist_ok=True)
def grain(im,a=7,s=0):
    r=np.random.default_rng(s); x=np.asarray(im).astype(float); n=r.normal(0,a,x.shape[:2]); n2=np.asarray(Image.fromarray((r.random((96,96))*255).astype('uint8')).resize((x.shape[1],x.shape[0]),Image.BICUBIC)).astype(float)/255-.5
    x+=n[...,None]+n2[...,None]*16; return Image.fromarray(x.clip(0,255).astype('uint8'))
W,H=2048,2732
def A1():
    im=Image.new('RGB',(W,H),(236,229,216)); d=ImageDraw.Draw(im); d.pieslice((250,900,1500,2150),180,360,fill=(190,104,70)); d.rectangle((250,1524,1500,2300),fill=(190,104,70)); d.pieslice((560,1210,1190,1840),180,360,fill=(236,229,216)); d.rectangle((560,1524,1190,2300),fill=(236,229,216)); d.ellipse((1180,420,1740,980),fill=(44,52,58)); d.rectangle((0,2300,W,2316),fill=(44,52,58)); return grain(im,7,1)
def A2():
    im=Image.new('RGB',(W,H),(226,218,203)); d=ImageDraw.Draw(im)
    for i,c in enumerate([(196,186,166),(158,160,138),(112,121,104),(70,82,76),(40,48,50)]):
        y=1100+i*300; pts=[(x,y+170*np.sin(x/430+i*1.3)+60*np.sin(x/170+i)) for x in range(0,W+20,20)]+[(W,H),(0,H)]; d.polygon(pts,fill=c)
    d.ellipse((1180,380,1620,820),fill=(214,160,96)); return grain(im,7,2)
def A3():
    im=Image.new('RGB',(W,H),(240,236,228)); d=ImageDraw.Draw(im); r=random.Random(5)
    for k in range(34):
        pts=[(300+k*44+120*np.sin(y/500+k*.13)*np.sin(k*.2),y) for y in range(300,2440,16)]; d.line(pts,fill=(38,40,42),width=9)
    return grain(im,6,3)
def A4():
    im=Image.new('RGB',(W,H),(226,236,240)); d=ImageDraw.Draw(im)
    for (x,y,s,c) in ((520,700,300,(250,250,250)),(820,640,360,(250,250,250)),(1150,720,290,(250,250,250))): d.ellipse((x-s,y-s*.7,x+s,y+s*.7),fill=c)
    d.polygon([(1024,1150),(1330,1900),(718,1900)],fill=(226,120,84)); d.rectangle((800,1900,1250,2450),fill=(246,214,140)); d.rectangle((960,2140,1090,2450),fill=(90,120,140)); d.rectangle((0,2450,W,H),fill=(140,172,130)); d.ellipse((1500,300,1850,650),fill=(248,200,90)); return grain(im,5,4)
for i,f in enumerate((A1,A2,A3,A4)): f().save(f'/home/claude/dom/art/obraz_{i+1}.jpg',quality=90)
