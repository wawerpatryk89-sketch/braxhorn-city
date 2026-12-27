# telebim: pełny plakat z ujęcia w Unity (zawodnik z lewej), nazwa i bilans z prawej
import sys
from PIL import Image,ImageDraw,ImageFilter,ImageEnhance,ImageChops
from tablica import pisz,F
def plakat(wyj,foto,imie,tyt,st,kol,skala=1.0,ox=0,oy=0,jasno=1.12,gr=.36):
    W,H=1920,1080; p=Image.open(foto).convert('RGB'); s=max(W/p.width,H/p.height)*skala; p=p.resize((int(p.width*s),int(p.height*s)),Image.LANCZOS); o=Image.new('RGB',(W,H)); o.paste(p,(ox,oy)); o=ImageEnhance.Brightness(o).enhance(jasno); o=ImageEnhance.Contrast(o).enhance(1.12)
    g=Image.linear_gradient('L').rotate(90).resize((W,H)); m=g.point(lambda v:int(255*min(1,max(0,(v/255-gr)/.17))*.94)); o=Image.composite(Image.new('RGB',(W,H),(5,7,8)),o,m)
    n=Image.new('RGB',(W,H)); d=ImageDraw.Draw(n)
    for i in range(3): x=930+i*34; d.polygon([(x+150,0),(x+162,0),(x-138,H),(x-150,H)],fill=tuple(int(c*(.9-.28*i)) for c in kol))
    gl=n.filter(ImageFilter.GaussianBlur(26)); o=ImageChops.screen(ImageChops.screen(o,gl),n); d=ImageDraw.Draw(o); X=1090
    # nazwa z poświatą
    t=Image.new('RGB',(W,H)); pisz(ImageDraw.Draw(t),X,430,imie,400,kol); o=ImageChops.screen(o,ImageEnhance.Brightness(t.filter(ImageFilter.GaussianBlur(30))).enhance(.55)); d=ImageDraw.Draw(o); pisz(d,X,430,imie,400,(255,255,255)); pisz(d,X+6,535,tyt,92,kol); d.rectangle([X+6,585,W-90,593],fill=kol)
    for i,(a,b) in enumerate(st): cx=X+120+i*260; pisz(d,cx,880,a,290,(255,255,255),'m'); pisz(d,cx,962,b,66,(205,211,215),'m')
    d.rectangle([0,0,W,12],fill=kol); d.rectangle([0,H-12,W,H],fill=kol); o.save(wyj)
if __name__=='__main__':
    u='/mnt/user-data/outputs/u/'
    plakat(u+'tablica_brax.png','/tmp/pb4.png','BRAX','MISTRZ MIASTA',[('8','WYGRANYCH'),('1','PRZEGRANA'),('8','NOKAUTÓW')],(140,255,70),1.36,-215,-40,1.15)
    plakat(u+'tablica_krov.png','/tmp/pk4.png','KROV','LEW Z BRAXHORN',[('5','WYGRANYCH'),('4','PRZEGRANE'),('3','NOKAUTY')],(255,92,40),1.36,-190,0,1.12)
