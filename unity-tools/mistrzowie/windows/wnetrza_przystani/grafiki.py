from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageEnhance,ImageOps
import numpy as np,os
P='/mnt/user-data/uploads/BRAXHORN/pilot/duze_'; O='/home/claude/ph/gr/'; os.makedirs(O,exist_ok=True); FF='/home/claude/ph/f/'
def F(n,s): return ImageFont.truetype(FF+n+'.ttf',s)
OS,OL,BC,BM='oswald_600','oswald_400','barlow-condensed_600','barlow-condensed_500'; Z=(132,255,60)
def foto(n,box): a=Image.open(P+n+'.jpg').convert('RGB'); w,h=a.size; return a.crop((int(box[0]*w),int(box[1]*h),int(box[2]*w),int(box[3]*h)))
def wsr(d,x,y,t,f,c,odst=0):
    if odst: 
        L=sum(d.textlength(q,font=f)+odst for q in t)-odst; X=x-L/2
        for q in t: d.text((X,y),q,font=f,fill=c); X+=d.textlength(q,font=f)+odst
    else: d.text((x-d.textlength(t,font=f)/2,y),t,font=f,fill=c)
logo=Image.open('/home/claude/ph/ob_szyld_safari.png').convert('RGB').crop((40,20,1496,520))
def na_ciemnym(im,x,y,w):
    l=logo.resize((w,int(logo.height*w/logo.width)),Image.LANCZOS); a=np.asarray(l).astype(np.float32); m=np.clip((a.max(2)-14)/40,0,1); im.paste(l,(x,y),Image.fromarray((m*255).astype(np.uint8)))
def plakat(nr,f,pl,en,dop):
    W,H=640,900; im=Image.new('RGB',(W,H),(238,230,212)); a=ImageOps.fit(f,(W-56,H-220),Image.LANCZOS,centering=(.5,.45)); a=ImageEnhance.Color(ImageEnhance.Contrast(a).enhance(1.08)).enhance(1.12); im.paste(a,(28,28)); d=ImageDraw.Draw(im); y=H-180
    wsr(d,W/2,y,pl,F(OS,62 if len(pl)<17 else 48),(34,40,34),2); wsr(d,W/2,y+82,en,F(BM,30),(96,92,78),4); d.line((W/2-150,y+130,W/2+150,y+130),fill=(120,150,60),width=3); wsr(d,W/2,y+138,'BRAXHORN SAFARI  ·  '+dop,F(BC,22),(96,92,78),2)
    n=np.asarray(im).astype(np.float32); rng=np.random.default_rng(nr); n+=rng.normal(0,3.2,n.shape[:2])[...,None]; im=Image.fromarray(n.clip(0,255).astype(np.uint8)); im.save(O+'plakat_%d.jpg'%nr,quality=90); return a
pl=[('wodospad_z_daleka_2',(.36,.0,.80,.98),'WIELKI WODOSPAD','THE GREAT FALLS','GÓRY'),('wodopoj',(.0,.02,.34,.70),'WODOPÓJ','THE WATERHOLE','SAWANNA'),('sawanna_i_baobab',(.05,.10,.44,.98),'SAWANNA','THE SAVANNA','ZACHÓD WYSPY'),('plac_Koro_i_jaskinia',(.22,.0,.74,.98),'KORO','KING OF THE JUNGLE','DŻUNGLA'),('sciezka_2',(.585,.06,.97,.96),'DZIKI BRZEG','THE WILD COAST','POŁUDNIE'),('jeziorko_na_gorze',(.0,.02,.375,.92),'JEZIORO W GÓRACH','MOUNTAIN LAKE','GÓRY')]
for i,(n,b,p,e,g) in enumerate(pl): plakat(i+1,foto(n,b),p,e,g)
# cennik nad kasą
W,H=1024,768; im=Image.new('RGB',(W,H),(17,22,19)); d=ImageDraw.Draw(im); d.rectangle((14,14,W-14,H-14),outline=Z,width=4); na_ciemnym(im,262,30,500); y=230
for a,b,c in (('SAFARI JEEPEM','JEEP SAFARI','120 zł'),('REJS PO LAGUNIE','LAGOON CRUISE','90 zł'),('NURKOWANIE NA RAFIE','REEF DIVING','60 zł'),('WIEŻA WIDOKOWA','LOOKOUT TOWER','20 zł'),('PRZEWODNIK DO DŻUNGLI','JUNGLE GUIDE','80 zł')):
    d.text((70,y),a,font=F(OS,44),fill=(240,240,232)); d.text((72,y+54),b,font=F(BM,25),fill=(150,160,146)); t=d.textlength(c,font=F(OS,46)); d.text((W-70-t,y+4),c,font=F(OS,46),fill=Z); x0=80+d.textlength(a,font=F(OS,44)); 
    for x in range(int(x0),int(W-86-t),16): d.ellipse((x,y+42,x+4,y+46),fill=(90,100,88))
    y+=98
im.save(O+'cennik.jpg',quality=92)
# tablica kredowa
def kreda(nz,naglowek,ang,poz):
    W,H=640,1000; rng=np.random.default_rng(len(nz)); b=np.full((H,W,3),(38,42,40),np.float32); s=cv(rng,W,H); b+=s[...,None]*9; im=Image.fromarray(b.clip(0,255).astype(np.uint8)); m=Image.new('L',(W,H),0); d=ImageDraw.Draw(m); wsr(d,W/2,50,naglowek,F('fredericka-the-great_400',76),255); wsr(d,W/2,140,ang,F('fredericka-the-great_400',38),200); d.line((70,205,W-70,212),fill=220,width=5); y=250
    for g,a,e in poz: d.text((50,y),g,font=F('fredericka-the-great_400',44),fill=255); d.text((200,y-4),a,font=F(OL,42),fill=245); d.text((202,y+54),e,font=F(OL,26),fill=170); y+=118
    r=np.asarray(m).astype(np.float32)/255; z=.62+.38*np.clip(rng.normal(.6,.5,(H,W)),0,1); r=(r*z)[...,None]; n=np.asarray(im).astype(np.float32)*(1-r)+np.array([236,232,220])*r; Image.fromarray(n.clip(0,255).astype(np.uint8)).save(O+nz+'.jpg',quality=90)
def cv(rng,W,H):
    import cv2; a=cv2.resize(rng.normal(0,1,(H//40,W//40)).astype(np.float32),(W,H),interpolation=cv2.INTER_CUBIC); b=cv2.GaussianBlur(rng.normal(0,1,(H,W)).astype(np.float32),(0,0),sigmaX=9,sigmaY=1.2)*4; return a+b
kreda('kreda_program','Plan dnia','today on the island',[('8:00','Śniadanie z żyrafami','breakfast with giraffes'),('10:00','Safari jeepem','jeep safari'),('13:00','Rejs po lagunie','lagoon cruise'),('15:30','Nurkowanie na rafie','reef diving'),('17:00','Spacer z przewodnikiem','guided jungle walk'),('19:00','Zachód słońca na klifie','sunset on the cliff')])
kreda('kreda_jeepy','Jeepy','jeeps for rent',[('1','Pełny bak przed drogą','fill up before you go'),('2','Kask i pasy zawsze','helmet and seat belts on'),('3','Nie wysiadaj przy lwach','stay in the car near lions'),('4','Przepuść słonie','elephants go first'),('5','Wróć przed zmrokiem','be back before dark')])
# ulotki: 6 okładek w jednym obrazie
W,H=1024,1024; im=Image.new('RGB',(W,H),(230,226,214))
for i,(n,b,p,e,g) in enumerate(pl):
    q=Image.new('RGB',(320,500),((24,60,48),(150,76,30),(176,132,44),(30,34,30),(20,86,110),(52,84,40))[i]); a=ImageOps.fit(foto(n,b),(320,330),Image.LANCZOS); q.paste(a,(0,85)); d=ImageDraw.Draw(q); wsr(d,160,14,p,F(OS,40 if len(p)<10 else 30),(250,248,238),1); wsr(d,160,425,e,F(BC,24),(250,248,238),2); wsr(d,160,460,'BRAXHORN SAFARI',F(BM,20),(220,220,205),2); im.paste(q,(10+(i%3)*338,8+(i//3)*510))
im.save(O+'ulotki.jpg',quality=90)
# kubek (owijka 2:1), etykieta wody, nadruk na koszulkę
im=Image.new('RGB',(1024,512),(20,22,21)); na_ciemnym(im,60,190,400); na_ciemnym(im,572,190,400); im.save(O+'kubek.jpg',quality=92)
im=Image.new('RGB',(1024,512),(16,70,96)); d=ImageDraw.Draw(im); a=ImageOps.fit(foto('wodospad_z_daleka_2',(.3,.0,.9,.7)),(1024,512),Image.LANCZOS); im=Image.blend(im,a,.45); d=ImageDraw.Draw(im)
for x in (256,768): wsr(d,x,120,'WODA Z WYSPY',F(OS,64),(255,255,255),2); wsr(d,x,215,'island spring water',F(BM,34),(210,240,250),2); wsr(d,x,300,'BRAXHORN',F(OS,58),Z,3); wsr(d,x,390,'500 ml',F(BM,30),(230,240,245))
im.save(O+'woda.jpg',quality=90)
for nz,k in (('czarna',(26,27,28)),('biala',(226,224,216)),('oliwka',(86,92,58)),('piasek',(196,176,138))):
    im=Image.new('RGB',(512,512),k); 
    if nz=='czarna': na_ciemnym(im,76,190,360)
    else:
        l=logo.resize((360,124),Image.LANCZOS); g=np.asarray(l.convert('L')).astype(np.float32)/255; m=np.clip((g-.08)*2.2,0,1); d=np.asarray(im).astype(np.float32).copy(); c=np.array((28,34,28) if sum(k)>400 else (236,232,214),np.float32); d[190:314,76:436]=d[190:314,76:436]*(1-m[...,None])+c*m[...,None]; im=Image.fromarray(d.clip(0,255).astype(np.uint8))
    im.save(O+'koszulka_%s.jpg'%nz,quality=92)
mp=Image.open('/home/claude/ph/ob_mapa.png').convert('RGB'); m2=mp.copy(); d=ImageDraw.Draw(m2); s=.9
def pkt(x,z): return ((x+620)/s,(470-z)/s)
for x,z,t in ((-20,-285,'PRZYSTAŃ'),(-300,10,'WODOPÓJ'),(-420,-90,'SAWANNA'),(230,-60,'DŻUNGLA'),(250,60,'LEGOWISKO PANTERY'),(-400,300,'LAGUNA'),(330,300,'GÓRY')):
    X,Y=pkt(x,z); f=F(OS,26); w=d.textlength(t,font=f); d.rounded_rectangle((X-w/2-10,Y-46,X+w/2+10,Y-10),8,fill=(18,24,20)); d.text((X-w/2,Y-47),t,font=f,fill=(245,245,235)); d.polygon([(X-7,Y-11),(X+7,Y-11),(X,Y+3)],fill=(18,24,20))
d.rounded_rectangle((20,1050,470,1160),10,fill=(18,24,20)); d.text((40,1052),'WYSPA BRAXHORN',font=F(OS,50),fill=(245,245,235)); d.text((42,1118),'mapa wyspy  ·  island map',font=F(BM,26),fill=Z); m2.save(O+'mapa_scienna.jpg',quality=92); mp.save(O+'makieta.jpg',quality=93)
W=Image.new('RGB',(2000,1000),(90,90,90)); x=0
for i in range(6): W.paste(Image.open(O+'plakat_%d.jpg'%(i+1)).resize((320,450)),(i*330,0))
for i,n in enumerate(('cennik','kreda_program','kreda_jeepy','ulotki','koszulka_czarna','koszulka_oliwka','woda','mapa_scienna')): a=Image.open(O+n+'.jpg'); a.thumbnail((240,500)); W.paste(a,(i*248,470))
W.save('/tmp/gr.jpg',quality=88)
