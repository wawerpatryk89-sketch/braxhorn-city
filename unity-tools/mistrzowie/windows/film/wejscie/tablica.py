# telebim nad bramą: portret z gry i bilans z ligi (napis dwoma plikami kroju: łaciński i polskie znaki)
import sys
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageEnhance,ImageChops
D='/home/claude/urp/napisy/kroje/BebasNeue-latin'
def F(s): return ImageFont.truetype(D+'.ttf',s),ImageFont.truetype(D+'-ext.ttf',s)
def pisz(d,x,y,t,s,kol,kot='l'):
    a,b=F(s); w=sum((b if ord(c)>255 else a).getlength(c) for c in t); x=x-w if kot=='r' else x-w/2 if kot=='m' else x
    for c in t: f=b if ord(c)>255 else a; d.text((x,y),c,font=f,fill=kol,anchor='ls'); x+=f.getlength(c)
    return w
def tablica(wyj,portret,kadr,imie,tyt,st,kol):
    W,H=1600,900; o=Image.new('RGB',(W,H),(7,9,10)); d=ImageDraw.Draw(o)
    for x in range(W): 
        k=max(0,1-abs(x-430)/620)**1.6; d.line([(x,0),(x,H)],fill=tuple(int(7+c*.30*k) for c in kol))
    p=Image.open(portret).convert('RGB').crop(kadr); h=H; p=p.resize((int(p.width*h/p.height),h),Image.LANCZOS); p=ImageEnhance.Brightness(p).enhance(1.25); p=ImageEnhance.Contrast(p).enhance(1.08)
    m=Image.new('L',p.size,0); md=ImageDraw.Draw(m); md.ellipse([p.width*.05,-h*.10,p.width*.95,h*1.35],fill=255); m=m.filter(ImageFilter.GaussianBlur(60)); o.paste(p,(400-p.width//2,0),m); d=ImageDraw.Draw(o)
    d.rectangle([0,0,W,14],fill=kol); d.rectangle([0,H-14,W,H],fill=kol); X=800
    pisz(d,X,300,imie,300,(255,255,255)); pisz(d,X+6,382,tyt,74,kol); d.rectangle([X+6,420,W-70,427],fill=(90,96,100))
    for i,(n,t) in enumerate(st):
        cx=X+118+i*248; pisz(d,cx,690,n,250,(255,255,255),'m'); pisz(d,cx,770,t,62,(190,196,200),'m')
    o.save(wyj)
if __name__=='__main__':
    u='/mnt/user-data/outputs/u/'; tablica(u+'tablica_brax.png','/tmp/pb.png',(230,800,850,1500),'BRAX','MISTRZ MIASTA',[('8','WYGRANYCH'),('1','PRZEGRANA'),('8','NOKAUTÓW')],(140,255,70))
