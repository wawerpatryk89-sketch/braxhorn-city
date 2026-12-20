# Nadruk BRAXHORN na koszuli kierowcy (Rocketbox Male_Adult_14, m012_body_color 2048).
# Mapowanie z dopasowania w Blenderze: przód u=0.852x+0.504, v=0.579z-0.440; tył u=0.754x+0.490, v=-0.882z+1.756.
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageOps
N=2048
FONT='/usr/share/fonts/truetype/google-fonts/Poppins-BoldItalic.ttf'
def tekst(s, h, zielony=(124,252,0), obrys=6):
    f=ImageFont.truetype(FONT, h)
    l,t,r,b=f.getbbox(s)
    w,hh=r-l+obrys*4, b-t+obrys*4
    im=Image.new('RGBA',(w,hh),(0,0,0,0)); d=ImageDraw.Draw(im)
    d.text((obrys*2-l,obrys*2-t),s,font=f,fill=(236,238,240,255),stroke_width=obrys,stroke_fill=zielony+(255,))
    # jasniejszy srodek liter (metaliczny pas) — subtelnie
    return im
def byk(rozmiar):
    src=Image.open(sys.argv[1]).convert('RGB')   # byk_braxhorn.png (szary byk na czarnym)
    g=ImageOps.grayscale(src)
    a=g.point(lambda v: 0 if v<38 else min(255,int((v-38)*3.2)))
    im=src.convert('RGBA'); im.putalpha(a)
    bb=a.getbbox(); im=im.crop(bb); im.thumbnail((rozmiar,rozmiar),Image.LANCZOS)
    return im
def px(u,v): return (u*N,(1-v)*N)
ov=Image.new('RGBA',(N,N),(0,0,0,0))
# --- przód: lewa pierś noszącego (x=+0.095 m), byk 7 cm + napis 9 cm szerokości
fu=lambda x:.852*x+.504; fv=lambda z:.579*z-.440
cx,cy=px(fu(.095),fv(1.395))
b=byk(int(.070*.852*N)); b=b.resize((b.width,int(b.height*.579/.852)),Image.LANCZOS)
ov.alpha_composite(b,(int(cx-b.width/2),int(cy-b.height/2)))
t=tekst('BRAXHORN',90,obrys=5); sz=int(.095*.852*N); t=t.resize((sz,int(t.height*sz/t.width*.579/.852)),Image.LANCZOS)
cx2,cy2=px(fu(.095),fv(1.345)); ov.alpha_composite(t,(int(cx2-t.width/2),int(cy2-t.height/2)))
# --- tył: duży napis na łopatkach, obrócony o 180° (tył w atlasie jest do góry nogami)
bu=lambda x:.754*x+.490; bv=lambda z:-.882*z+1.756
t=tekst('BRAXHORN',200,obrys=10); sz=int(.30*.754*N); t=t.resize((sz,int(t.height*sz/t.width*.882/.754)),Image.LANCZOS)
t=t.rotate(180)
cx3,cy3=px(bu(0),bv(1.355)); ov.alpha_composite(t,(int(cx3-t.width/2),int(cy3-t.height/2)))
bb=byk(int(.13*.754*N)); bb=bb.resize((bb.width,int(bb.height*.882/.754)),Image.LANCZOS).rotate(180)
cx4,cy4=px(bu(0),bv(1.235)); ov.alpha_composite(bb,(int(cx4-bb.width/2),int(cy4-bb.height/2)))
ov.save(sys.argv[2])
base=Image.open(sys.argv[3]).convert('RGBA'); base.alpha_composite(ov); base.convert('RGB').save(sys.argv[4])
print('NADRUK ok', ov.getbbox())
