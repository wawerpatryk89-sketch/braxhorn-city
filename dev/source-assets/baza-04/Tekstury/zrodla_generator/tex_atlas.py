import sys,json; from texlib import *
from PIL import ImageDraw,ImageFont
N=4096
FB='/usr/share/fonts/truetype/liberation/LiberationSansNarrow-Bold.ttf'; FR='/usr/share/fonts/truetype/liberation/LiberationSansNarrow-Regular.ttf'; FS='/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'
REG={}
class Sheet:
    def __init__(s,seed,base=(.4,.4,.4)):
        s.c=solid(N,base); s.h=np.zeros((N,N),F); s.r=np.full((N,N),.7,F); s.m=np.zeros((N,N),F); s.a=np.ones((N,N),F)
        s.fine=noise(N,seed,2.5,12,.4); s.med=noise(N,seed+1,14,180,1.3); s.big=noise(N,seed+2,200,1600,1.6); s.rn=noise(N,seed+3,6,360,1.5); s.ver=noise(N,seed+4,16,1200,1.35,.09,1); s.hor=noise(N,seed+5,16,1200,1.35,1,.05)
    def sl(s,R): x,y,w,h=R; return (slice(y,y+h),slice(x,x+w))
    def fill(s,R,c,r=.6,m=0.,fn=.02,md=.04,bg=.05,h=0):
        k=s.sl(R); v=1+fn*s.fine[k]+md*s.med[k]+bg*s.big[k]
        s.c[k]=C(*c)*v[...,None]; s.r[k]=r+.03*s.med[k]; s.m[k]=m; s.h[k]=h+s.fine[k]*.03+s.med[k]*.05
    def mask(s,R,fn,blurpx=0):
        im=Image.new('L',(R[2],R[3]),0); fn(ImageDraw.Draw(im)); a=np.asarray(im,F)/255
        if blurpx: a=cv2.GaussianBlur(a,(0,0),blurpx)
        return a
    def put(s,R,a,c=None,dh=0,r=None,m=None,op=1.):
        k=s.sl(R); t=(a*op)
        if c is not None: s.c[k]=lerp(s.c[k],C(*c)*(1+.02*s.fine[k][...,None]+.03*s.med[k][...,None]),t)
        s.h[k]+=a*dh
        if r is not None: s.r[k]=s.r[k]*(1-t)+r*t
        if m is not None: s.m[k]=s.m[k]*(1-t)+m*t
    def rect(s,R,x0,y0,x1,y1,c=None,dh=0,bl=2.5,**k): s.put(R,s.mask(R,lambda d:d.rectangle([x0,y0,x1,y1],fill=255),bl),c,dh,**k)
    def text(s,R,t,x,y,size,c,font=FB,anchor='mm',wear=0.,dh=0,sp=0,op=1.,r=None):
        f=ImageFont.truetype(font,size)
        def fn(d):
            if not sp: d.text((x,y),t,font=f,fill=255,anchor=anchor)
            else:
                w=sum(d.textlength(ch,font=f) for ch in t)+sp*(len(t)-1); cx=x-w/2
                for ch in t: d.text((cx,y),ch,font=f,fill=255,anchor='lm'); cx+=d.textlength(ch,font=f)+sp
        a=s.mask(R,fn); 
        if wear: k=s.sl(R); a=a*(1-ss(1.1-wear,1.5-wear,s.rn[k]*.8+.5*s.fine[k]))
        s.put(R,a,c,dh,r=r,op=op)
    def rust(s,R,th=1.6,edge=0,drip=.35,sc=1.):
        k=s.sl(R); x,y,w,h=R; Y,X=np.mgrid[0:h,0:w].astype(F); e=np.minimum(np.minimum(X,w-X),np.minimum(Y,h-Y))
        n=s.rn[k]+(np.exp(-e/edge)*1.5 if edge else 0); a=ss(th,th+.12,n+.08*s.fine[k])*sc; hal=ss(th-.6,th,n)*(1-a)
        rc=lerp(C(.225,.12,.075)*np.ones((h,w,1),F),C(.37,.215,.12),ss(-1.2,1.4,s.med[k]))*(1+.12*s.fine[k][...,None])
        s.c[k]=lerp(lerp(s.c[k],C(.36,.25,.16),hal*.28*sc),rc,a); s.r[k]=s.r[k]*(1-a)+.92*a; s.m[k]*=(1-a); s.h[k]+=a*(.3+.15*s.fine[k])
        if drip: d=ss(.8,2.4,s.ver[k])*ss(-.4,1.2,s.rn[k])*sc; s.c[k]=lerp(s.c[k],C(.31,.215,.145),d*drip)
    def grime(s,R,am=.3,bottom=0,c=(.27,.25,.215)):
        k=s.sl(R); h=R[3]; g=ss(-.2,2.2,s.big[k]+.5*s.ver[k])*am
        if bottom: g=np.maximum(g,ss(h*(1-bottom),h,np.arange(h,dtype=F))[:,None]*(.55+.15*s.med[k]))
        s.c[k]=lerp(s.c[k],C(*c),np.clip(g,0,.9)); s.r[k]=np.clip(s.r[k]+.2*g,0,1)
    def screws(s,R,pts,r=9,c=(.42,.42,.41),rusty=True):
        k=s.sl(R)
        for (x,y) in pts:
            if rusty: s.put(R,s.mask(R,lambda d:(d.ellipse([x-r*2,y-r*2,x+r*2,y+r*2],fill=170),d.polygon([(x-r,y),(x+r,y),(x+r*.4,y+r*9),(x-r*.4,y+r*9)],fill=110)),r*.8),(.33,.20,.12),0,r=.9)
            s.put(R,s.mask(R,lambda d:d.ellipse([x-r,y-r,x+r,y+r],fill=255),1.2),c,1.6,r=.5,m=.7)
            s.put(R,s.mask(R,lambda d:d.line([(x-r*.7,y-r*.3),(x+r*.7,y+r*.3)],fill=255,width=3),.8),(.12,.11,.10),-.8)
def reg(sh,name,*R): REG[sh][name]=list(R); return R
def drzwi():
    REG['T_DrzwiTablice']={}; S=Sheet(201); q=lambda n,*R:reg('T_DrzwiTablice',n,*R); W,H=1024,2300
    # --- drzwi hali: blacha zielona z tloczeniem
    R=q('D_HALA',0,0,W,H); S.fill(R,(.315,.365,.315),.55,0,.015,.04,.06)
    for y0,y1 in((150,900),(1010,1860)): S.rect(R,110,y0,W-110,y1,None,-4,5); S.rect(R,150,y0+40,W-150,y1-40,None,3,5)
    S.rect(R,40,1960,W-40,2250,(.36,.36,.35),1.2,2,r=.5,m=.6); S.screws(R,[(80,1995),(944,1995),(80,2215),(944,2215),(512,1995),(512,2215)])
    S.rect(R,800,1080,985,1420,(.34,.35,.345),1.5,2,r=.5,m=.5); S.put(R,S.mask(R,lambda d:(d.ellipse([874,1300,910,1336],fill=255),d.rectangle([884,1325,900,1375],fill=255)),1),(.04,.04,.04),-3)
    S.rust(R,1.9,60,.45); S.grime(R,.22,.10)
    # --- drzwi warsztatu: drewno malowane, trzy plyciny
    R=q('D_WARSZTAT',1024,0,W,H); S.fill(R,(.40,.385,.335),.6,0,.02,.04,.05); k=S.sl(R); S.h[k]+=S.ver[k]*.22; S.c[k]*=(1+.045*S.ver[k][...,None])
    for y0,y1 in((140,760),(880,1420),(1540,2080)): S.rect(R,150,y0,W-150,y1,None,-9,6); S.rect(R,215,y0+65,W-215,y1-65,None,7,12)
    ch=ss(1.35,1.45,S.rn[k]+.35*S.ver[k]); S.c[k]=lerp(S.c[k],C(.43,.335,.235)*(1+.10*S.ver[k][...,None]),ch); S.h[k]-=ch*.6; S.r[k]+=.2*ch
    S.rect(R,30,2130,W-30,2275,(.33,.33,.325),1.2,2,r=.5,m=.6); S.screws(R,[(70,2160),(954,2160),(70,2245),(954,2245)])
    S.rect(R,840,1090,960,1400,(.38,.375,.36),1.5,2,r=.45,m=.7); S.put(R,S.mask(R,lambda d:(d.ellipse([884,1290,914,1320],fill=255),d.rectangle([893,1310,905,1355],fill=255)),1),(.04,.04,.04),-3); S.grime(R,.25,.12)
    # --- drzwi rozdzielni: szara stal, zaluzje, ostrzezenie
    R=q('D_ROZDZ',2048,0,W,H); S.fill(R,(.42,.435,.43),.52,0,.015,.035,.05)
    S.rect(R,26,26,W-26,H-26,None,2,4)
    for b in(230,1700):
        for i in range(9): y=b+i*38; S.rect(R,200,y,W-200,y+22,(.20,.205,.20),-6,3)
    tri=[(512,760),(330,1070),(694,1070)]; S.put(R,S.mask(R,lambda d:d.rounded_rectangle([300,730,724,1290],14,fill=255),1),(.60,.52,.20),.8,r=.45)
    S.put(R,S.mask(R,lambda d:d.polygon(tri,fill=255),1),(.08,.08,.08)); S.put(R,S.mask(R,lambda d:d.polygon([(512,806),(370,1048),(654,1048)],fill=255),1),(.62,.53,.19))
    S.put(R,S.mask(R,lambda d:d.polygon([(530,850),(462,962),(508,958),(488,1034),(566,930),(518,936)],fill=255),1),(.08,.08,.08))
    S.text(R,'NIE DOTYKAĆ!',512,1130,62,(.07,.07,.07),wear=.1); S.text(R,'URZĄDZENIE',512,1190,50,(.07,.07,.07),wear=.1); S.text(R,'ELEKTRYCZNE',512,1244,50,(.07,.07,.07),wear=.1)
    S.rect(R,830,1130,960,1400,(.30,.31,.31),1.5,2,r=.5,m=.5); S.screws(R,[(330,752),(694,752),(330,1268),(694,1268)],7); S.rust(R,1.95,45,.4); S.grime(R,.2,.12)
    # --- drzwi portierni / kantorka (gorna czesc szklona geometrycznie)
    R=q('D_PORT',3072,0,W,H); S.fill(R,(.53,.525,.475),.55,0,.015,.03,.05); k=S.sl(R); S.h[k]+=S.ver[k]*.12
    S.rect(R,130,1330,W-130,2060,None,-7,6); S.rect(R,190,1390,W-190,2000,None,5,10); ch=ss(1.6,1.7,S.rn[k]+.3*S.ver[k]); S.c[k]=lerp(S.c[k],C(.42,.34,.25)*(1+.1*S.ver[k][...,None]),ch); S.h[k]-=ch*.5
    S.rect(R,850,1080,960,1360,(.38,.375,.36),1.5,2,r=.45,m=.7); S.rect(R,30,2130,W-30,2275,(.33,.33,.325),1.2,2,r=.5,m=.6); S.grime(R,.2,.12)
    # --- tablica przy bramie 2.6 x 1.1 m
    R=q('TABLICA',0,2330,2808,1188); w,h=R[2:]; S.fill(R,(.285,.335,.29),.5,0,.012,.03,.06)
    S.put(R,S.mask(R,lambda d:d.rounded_rectangle([34,34,w-34,h-34],40,outline=255,width=16),1),(.60,.60,.53),.15)
    S.text(R,'BAZA NR 4',w/2,430,520,(.68,.68,.61),FB,wear=.12,dh=.15,sp=18); S.rect(R,300,765,w-300,777,(.60,.60,.53),.1,1.5,op=.6)
    k=S.sl(R); S.text(R,'UTRZYMANIE DRÓG',w/2,935,250,(.52,.545,.485),FB,wear=.55,dh=.1,sp=16,op=.62)
    S.screws(R,[(80,80),(w-80,80),(80,h-80),(w-80,h-80),(w/2,80),(w/2,h-80)],13); S.rust(R,2.05,34,.5); S.grime(R,.20,.05)
    # --- plyta wewnetrzna szafy: 0.78 x 1.10 m
    R=q('SZAFA_PANEL',2840,2330,1240,1750); w,h=R[2:]; S.fill(R,(.50,.505,.48),.5,0,.012,.025,.04); S.rect(R,20,20,w-20,h-20,None,1.5,3)
    for i in range(3):
        cx=250+i*370; S.rect(R,cx-140,80,cx+140,360,(.09,.09,.09),3,3,r=.4); S.rect(R,cx-120,100,cx+120,340,(.66,.65,.58),-1,2,r=.35)
        S.put(R,S.mask(R,lambda d:([d.line([(cx+np.cos(a)*100,325+np.sin(a)*170),(cx+np.cos(a)*88,325+np.sin(a)*152)],fill=255,width=4) for a in np.linspace(-2.55,-.6,11)],d.line([(cx,325),(cx-78,190)],fill=255,width=5)),.6),(.07,.07,.07)); S.text(R,('V','A','kW')[i],cx,285,46,(.08,.08,.08),FS)
    S.text(R,'WYŁĄCZNIK GŁÓWNY',w/2,440,74,(.10,.10,.10),wear=.08); S.rect(R,430,500,810,930,(.17,.175,.17),-3,4); S.text(R,'ZAŁ.',340,560,54,(.45,.10,.08)); S.text(R,'WYŁ.',340,870,54,(.10,.10,.10))
    for i,t in enumerate(('PORTIERNIA','PLAC','HALA','WARSZTAT','ZAPLECZE','KANAŁY')):
        cx=112+i*203; S.rect(R,cx-74,1060,cx+74,1440,(.17,.175,.17),-3,4); S.rect(R,cx-96,1480,cx+96,1560,(.68,.665,.585),.4,2); S.text(R,f'{i+1}',cx,1505,40,(.09,.09,.09)); S.text(R,t,cx,1540,32,(.09,.09,.09))
        S.put(R,S.mask(R,lambda d:d.ellipse([cx-46,1610,cx+46,1702],fill=255),1.5),(.13,.13,.13),1.2)
    S.screws(R,[(50,50),(w-50,50),(50,h-50),(w-50,h-50)],11,rusty=False); S.rust(R,4.2,14,.10,.7); S.grime(R,.13)
    # --- male tabliczki
    def tab(n,x,y,w,h,t,bg,fg,sz,lines=None):
        R=q(n,x,y,w,h); S.fill(R,bg,.4,0,.01,.02,.04); S.put(R,S.mask(R,lambda d:d.rectangle([9,9,w-10,h-10],outline=255,width=6),.7),fg)
        L=lines or [t]; 
        for i,l in enumerate(L): S.text(R,l,w/2,h*(i+.5+.10)/(len(L)+.2),sz,fg,wear=.12,dh=.1)
        S.screws(R,[(28,28),(w-28,28),(28,h-28),(w-28,h-28)],7); S.rust(R,3.2,12,.25); S.grime(R,.16)
    cr=(.63,.62,.55); dk=(.13,.14,.14)
    tab('ZN_PORTIERNIA',0,3550,690,250,'PORTIERNIA',cr,dk,112); tab('ZN_WARSZTAT',702,3550,690,250,'',cr,dk,96,['WARSZTAT','ELEKTRYCZNY'])
    tab('ZN_ROZDZ',1404,3550,690,250,'ROZDZIELNIA',cr,dk,104); tab('ZN_SZATNIA',2106,3550,690,250,'SZATNIA',cr,dk,130)
    tab('ZN_KANTOR',0,3830,520,240,'KANTOR',cr,dk,120); tab('ZN_WSTEP',540,3830,690,240,'',(.60,.52,.21),dk,92,['OBCYM WSTĘP','WZBRONIONY'])
    tab('ZN_HALA',1250,3830,690,240,'',cr,dk,92,['HALA NAPRAW','BRAMA 1']); tab('ZN_WZROST',1960,3830,520,240,'',(.60,.52,.21),dk,90,['WYSOKOŚĆ','4,2 m'])
    S.fill(q('LAKIER_ZIEL',2500,3830,320,240),(.315,.365,.315),.55)
    save('T_DrzwiTablice',S.c,S.h,S.r,S.m,.93,ao=np.clip(ao_from(S.h,1,(4,14),.05),.35,1),wrap=False,q=92)
def rekw():
    REG['T_Rekwizyty']={}; S=Sheet(301); q=lambda n,*R:reg('T_Rekwizyty',n,*R)
    def wood(n,R,c,planks,dark):
        R=q(n,*R); S.fill(R,c,.8,0,.02,.02,.05); k=S.sl(R); g=S.hor[k]; S.c[k]*=(1+dark*g[...,None]); S.h[k]+=g*.25; ph=R[3]/planks; r=np.random.default_rng(len(n))
        for i in range(planks):
            y=int(i*ph); s2=(slice(R[1]+y,R[1]+int(y+ph)),slice(R[0],R[0]+R[2])); S.c[s2]*=r.uniform(.82,1.1); 
            if i: S.rect(R,0,y-3,R[2],y+3,(.07,.055,.04),-3,1.5)
            for _ in range(2):
                x=r.integers(60,R[2]-60); yy=y+r.uniform(.25,.75)*ph; S.put(R,S.mask(R,lambda d:d.ellipse([x-22,yy-11,x+22,yy+11],fill=255),4),(.20,.13,.08),-.2,op=.75)
        S.grime(R,.25)
    wood('DREWNO_PALETA',(0,0,1024,1024),(.42,.365,.29),8,.10); wood('DREWNO_BLAT',(1024,0,1024,1024),(.36,.265,.17),5,.12)
    R=q('OPONA_BIEZNIK',2048,0,1024,512); S.fill(R,(.085,.085,.083),.88); k=S.sl(R)
    for i in range(16):
        x=i*64; S.put(R,S.mask(R,lambda d:([d.line([(x+dx,40),(x+44+dx,150)],fill=255,width=12) for dx in(0,)],d.line([(x+44,360),(x,472)],fill=255,width=12),d.line([(x+10,200),(x+40,312)],fill=255,width=9)),1.5),(.045,.045,.045),-7)
    for y in(170,340): S.rect(R,0,y-9,1024,y+9,(.045,.045,.045),-7,1.5)
    S.grime(R,.35,0,(.24,.225,.20))
    R=q('OPONA_BOK',2048,512,1024,512); S.fill(R,(.095,.095,.092),.85)
    for y in(60,90,400,440): S.rect(R,0,y,1024,y+6,None,1.6,1.5)
    S.text(R,'195/75 R16C',300,245,70,(.125,.125,.12),FS,dh=1.2); S.text(R,'ZIMOWA',790,245,70,(.125,.125,.12),FS,dh=1.2); S.grime(R,.35,0,(.24,.225,.20))
    for n,x,c in(('SZAFKA_BHP',3072,(.40,.425,.425)),('SZAFA_WARSZTAT',3584,(.35,.39,.355))):
        R=q(n,x,0,512,2048); S.fill(R,c,.5,0,.012,.03,.05); S.rect(R,12,12,500,2036,None,1.5,2.5)
        for b in(150,1700):
            for i in range(6): S.rect(R,130,b+i*30,382,b+i*30+13,(.09,.095,.095),-4,1.5)
        S.rect(R,390,960,470,1120,(.30,.30,.295),1.5,2,r=.45,m=.6); S.put(R,S.mask(R,lambda d:d.ellipse([418,1060,442,1084],fill=255),1),(.04,.04,.04),-2)
        if n=='SZAFKA_BHP': S.rect(R,170,420,342,500,(.62,.61,.54),.3,1)
        S.rust(R,2.0,26,.35); S.grime(R,.2,.06)
    for n,x,y,c,r,m,ru in(('L_SZARY',0,1024,(.37,.385,.385),.5,0,2.0),('L_NIEB',512,1024,(.265,.325,.375),.5,0,1.9),('L_ZIEL',1024,1024,(.26,.33,.275),.45,0,2.0),('L_CZER',1536,1024,(.385,.145,.12),.5,0,2.1),('L_ZOLTY',0,1536,(.54,.44,.17),.5,0,1.9),('EMALIA',512,1536,(.61,.60,.54),.32,0,2.2),('PLASTIK',1024,1536,(.075,.075,.075),.42,0,9),('STAL',1536,1536,(.44,.44,.43),.40,.9,1.9),('MOSIADZ',2048,1536,(.55,.45,.25),.35,1.,9),('RDZA',3584,3072,(.30,.19,.12),.9,0,.6),('PORCELANA',3072,3072,(.65,.65,.62),.18,0,9)):
        R=q(n,x,y,512,512); S.fill(R,c,r,m); 
        if ru<9: S.rust(R,ru,0,.3)
        S.grime(R,.2 if ru<9 else .10)
    R=q('KARTON',2048,1024,512,512); S.fill(R,(.43,.345,.235),.9); k=S.sl(R); S.c[k]*=1+.03*S.ver[k][...,None]; S.rect(R,236,0,276,512,(.50,.43,.30),.1,1,op=.7); S.grime(R,.25)
    R=q('PAPIER',2560,1024,512,512); S.fill(R,(.66,.64,.565),.92); [S.rect(R,40,60+i*34,[470,400,440,300][i%4],66+i*34,(.28,.28,.29),0,1,op=.5) for i in range(12)]; S.grime(R,.12)
    R=q('PRZEWODY',2560,1536,512,512)
    for i,c in enumerate(((.10,.10,.10),(.33,.12,.10),(.14,.20,.33),(.40,.40,.37))): S.fill((R[0]+i*128,R[1],128,512),c,.5)
    # tablica narzedziowa 2.2 x 1.1 m: obrysy brakujacych narzedzi
    R=q('TABLICA_NARZ',0,2048,2048,1024); S.fill(R,(.455,.44,.375),.7,0,.015,.03,.05); S.rect(R,10,10,2038,1014,None,1,2)
    dots=S.mask(R,lambda d:[d.ellipse([x-4,y-4,x+4,y+4],fill=255) for x in range(48,2048,64) for y in range(48,1024,64)],.7); S.put(R,dots,(.10,.095,.085),-2)
    def sil(fn): a=S.mask(R,fn,1); S.put(R,a,(.255,.265,.25),0,op=.8)
    def key(x,y,L,w):
        def f(d): d.rectangle([x-w/2,y,x+w/2,y+L],fill=255); d.ellipse([x-w*1.4,y-w*1.4,x+w*1.4,y+w*1.4],fill=255); d.ellipse([x-w*1.3,y+L-w*1.3,x+w*1.3,y+L+w*1.3],fill=255); d.rectangle([x-w*.6,y-w*1.8,x+w*.6,y+w*.1],fill=0)
        return f
    for i in range(7): sil(key(150+i*92,180,430-i*40,34-i*3))
    sil(lambda d:(d.rectangle([905,250,945,760],fill=255),d.rounded_rectangle([830,170,1035,262],16,fill=255)))
    sil(lambda d:(d.rectangle([1160,210,1186,560],fill=255),d.rounded_rectangle([1146,560,1200,760],14,fill=255)))
    sil(lambda d:(d.rectangle([1280,210,1302,500],fill=255),d.rounded_rectangle([1268,500,1314,680],14,fill=255)))
    sil(lambda d:(d.polygon([(1450,180),(1500,180),(1560,470),(1600,790),(1560,790),(1505,500),(1450,790),(1410,790),(1450,470)],fill=255)))
    sil(lambda d:(d.arc([1690,190,1980,520],150,390,fill=255,width=30),d.rectangle([1700,440,1975,456],fill=255),d.rounded_rectangle([1800,560,1870,800],16,fill=255)))
    sil(lambda d:(d.rectangle([230,800,860,840],fill=255),d.polygon([(860,770),(960,820),(860,870)],fill=255)))
    S.grime(R,.25)
    # telefon tarczowy (widok z gory 0.2 x 0.2)
    R=q('TELEFON',2048,2048,512,512); S.fill(R,(.10,.10,.098),.35); S.put(R,S.mask(R,lambda d:d.ellipse([96,130,416,450],fill=255),1),(.63,.62,.55),.6)
    S.put(R,S.mask(R,lambda d:[d.ellipse([256+np.cos(a)*115-30,290+np.sin(a)*115-30,256+np.cos(a)*115+30,290+np.sin(a)*115+30],fill=255) for a in np.linspace(-1.2,3.7,10)],1),(.12,.12,.12),-2); S.put(R,S.mask(R,lambda d:d.ellipse([200,234,312,346],fill=255),1),(.58,.56,.48),.6)
    for i,a in enumerate(np.linspace(-1.2,3.7,10)): S.text(R,str((i+1)%10),256+np.cos(a)*115,290+np.sin(a)*115,34,(.60,.59,.52),FS)
    S.text(R,'WEWN. 14',256,70,44,(.55,.54,.47)); S.grime(R,.12)
    # karta pracy
    R=q('KARTA_P',2560,2048,512,768); S.fill(R,(.62,.57,.43),.88); S.text(R,'KARTA PRACY',256,60,72,(.20,.16,.15)); S.text(R,'BAZA NR 4',256,122,46,(.20,.16,.15))
    S.text(R,'Nr 27   Zmiana III',256,176,36,(.15,.17,.30),FR); S.put(R,S.mask(R,lambda d:([d.line([(28,210+i*44),(484,210+i*44)],fill=255,width=3) for i in range(12)],[d.line([(x,210),(x,694)],fill=255,width=3) for x in(28,118,300,484)])),(.30,.24,.20),op=.8)
    for i,t in enumerate(('Dn','1','2','3','4','5','6','7','8')): S.text(R,t,73,233+i*44,30,(.25,.19,.17),FR)
    for i,(a,b) in enumerate((('WEJŚCIE','WYJŚCIE'),('21:58','06:03'),('22:01','06:00'),('21:55','06:07'),('22:04',''))): S.text(R,a,209,233+i*44,32,(.17,.17,.32),FR); S.text(R,b,392,233+i*44,32,(.17,.17,.32),FR)
    S.put(R,S.mask(R,lambda d:d.arc([330,560,470,700],20,330,fill=255,width=5),1),(.38,.27,.17),op=.5); S.grime(R,.12)
    R=q('KARTA_T',3072,2048,512,768); S.fill(R,(.62,.57,.43),.88); S.text(R,'UWAGI',256,60,56,(.20,.16,.15)); [S.rect(R,40,130+i*52,470,132+i*52,(.35,.28,.22),0,1) for i in range(11)]; S.grime(R,.15)
    R=q('SEGREGATORY',3584,2048,512,768)
    for i,(c,t) in enumerate((((.17,.20,.19),'DZIENNIK ROBÓT'),((.30,.14,.12),'PRZEGLĄDY'),((.17,.21,.28),'KARTY DROGOWE'),((.22,.22,.21),'MAGAZYN'))):
        r=(R[0]+i*128,R[1],128,768); S.fill(r,c,.6); S.rect(r,18,120,110,470,(.63,.61,.53),.3,1); im=Image.new('L',(350,92),0); ImageDraw.Draw(im).text((175,46),t,font=ImageFont.truetype(FB,40),fill=255,anchor='mm'); a=np.zeros((768,128),F); a[120:470,18:110]=np.asarray(im.rotate(90,expand=True),F)/255; S.put(r,a,(.12,.12,.13)); S.put(r,S.mask(r,lambda d:d.ellipse([38,600,90,652],fill=255),1),(.04,.04,.04),-2)
    R=q('ZAWIESZKI',2560,2816,1024,256); S.fill(R,(.60,.57,.46),.8)
    for i,t in enumerate(('BRAMA','HALA','ROZDZ.','WARSZT.')): S.text(R,t,128+i*256,128,54,(.15,.14,.14)); S.rect(R,i*256-3,0,i*256+3,256,(.2,.2,.2),-1,1)
    R=q('KALENDARZ',2048,2560,512,768-256); S.fill(R,(.64,.63,.57),.9); S.rect(R,20,20,492,150,(.30,.35,.31),0,1); S.text(R,'LISTOPAD',256,85,90,(.62,.61,.54)); [S.text(R,str(i+1),50+(i%7)*68,200+(i//7)*62,40,(.20,.20,.21) if i%7<5 else (.45,.16,.13),FR) for i in range(30)]; S.put(R,S.mask(R,lambda d:d.ellipse([440,235,508,290],outline=255,width=5),1),(.45,.13,.11)); S.grime(R,.18)
    R=q('INSTRUKCJA',0,3072,1024,1024); S.fill(R,(.63,.62,.55),.85); S.rect(R,0,0,1024,150,(.55,.47,.18),0,1); S.text(R,'INSTRUKCJA BHP',512,78,110,(.10,.10,.10)); r=np.random.default_rng(9)
    for i in range(17): S.text(R,f'{i//2+1}.' if i%2==0 else '',62,215+i*46,38,(.18,.18,.19),FB); S.rect(R,96,207+i*46,int(r.uniform(620,970)),221+i*46,(.30,.30,.31),0,2,op=.75)
    S.grime(R,.2)
    R=q('LICZNIK',1024,3072,512,512); S.fill(R,(.13,.135,.135),.4); S.rect(R,60,60,452,330,(.62,.61,.55),-1,2,r=.3); S.text(R,'04 718,3',256,190,86,(.10,.10,.10),FS); S.text(R,'kWh',256,285,56,(.10,.10,.10)); S.text(R,'LICZNIK ENERGII',256,410,50,(.55,.54,.48)); S.grime(R,.12)
    R=q('KOLORY',1536,3072,512,512); sw=[(.30,.07,.06),(.95,.18,.10),(.07,.20,.09),(.25,.95,.35),(.34,.22,.05),(1.,.66,.18),(.70,.66,.56),(1.,.86,.62),(.55,.58,.60),(.90,.96,1.),(.50,.40,.24),(1.,.70,.32),(.2,.2,.2),(.3,.3,.3),(.4,.4,.4),(.6,.6,.6)]
    for i,c in enumerate(sw): r=(R[0]+(i%4)*128,R[1]+(i//4)*128,128,128); S.fill(r,c,.3,0,.004,.01,.0); REG['T_Rekwizyty']['K%d'%i]=list(r)
    R=q('BECZKA',2048,3072,1024,1024); S.fill(R,(.235,.29,.34),.5,0,.012,.03,.05); S.rust(R,1.55,40,.5); S.rect(R,330,380,700,640,(.58,.57,.50),.2,1); S.text(R,'OLEJ',515,460,110,(.14,.14,.15),wear=.3); S.text(R,'PRZEPRACOWANY',515,570,46,(.14,.14,.15),wear=.3); S.grime(R,.3,.15)
    R=q('KARTA_KRATA',1024,3584,1024,512); S.fill(R,(.33,.335,.33),.6)
    R=q('SZMATA',3072,3584,512,512); S.fill(R,(.32,.33,.36),.95,0,.06,.1,.08); S.grime(R,.4)
    R=q('GUMA',3584,3584,512,512); S.fill(R,(.10,.10,.10),.9); S.grime(R,.3)
    save('T_Rekwizyty',S.c,S.h,S.r,S.m,.9,ao=np.clip(ao_from(S.h,1,(4,14),.05),.35,1),wrap=False,q=92)
def dekale():
    REG['T_Dekale']={}; S=Sheet(401,(.10,.095,.085)); q=lambda n,*R:reg('T_Dekale',n,*R); S.a[:]=0; S.r[:]=.9
    def ed(R): x,y,w,h=R; Y,X=np.mgrid[0:h,0:w].astype(F); return X,Y
    R=q('SLAD_OPONY',0,0,512,4096); X,Y=ed(R); k=S.sl(R); P=128
    u=(X-256)/256; bl=np.zeros((4096,512),F)
    for side in(-1,1): bl=np.maximum(bl,((((Y+side*u*side*70+(X*.55))%P)<74)&(np.abs(u-side*.55)<.27)).astype(F))
    bl=np.maximum(bl,((((Y-X*.8)%P)<80)&(np.abs(u)<.17)).astype(F)); bl=cv2.GaussianBlur(np.vstack([bl[-32:],bl,bl[:32]]),(0,0),2.2)[32:-32]
    wr=ss(-1.6,1.2,S.med[k]+.35*S.fine[k]+.5*S.big[k]); S.c[k]=C(.115,.105,.092)*(1+.1*S.med[k][...,None]); S.a[k]=np.clip((bl*.72+.10*(np.abs(u)<.82))*wr,0,.86); S.r[k]=.72
    R=q('BRUD_KRAWEDZ',512,0,512,4096); X,Y=ed(R); k=S.sl(R); g=1-ss(40,470,X+70*S.med[k]+45*S.big[k]); S.c[k]=C(.285,.245,.19)*(1+.14*S.fine[k][...,None]+.12*S.med[k][...,None]); S.a[k]=np.clip(g*(.72+.2*S.fine[k]*g),0,.93)
    for j,(n,x,c,am) in enumerate((('ZACIEK_CIEMNY',1024,(.20,.198,.178),.50),('ZACIEK_RDZA',2048,(.29,.165,.095),.72),('ZACIEK_WAPNO',3072,(.55,.54,.50),.45))):
        R=q(n,x,0,1024,1024); X,Y=ed(R); k=S.sl(R); v=S.ver[k]+.35*S.med[k]; top=np.exp(-Y/420); side=ss(0,170,np.minimum(X,1024-X)); a=ss(.15,1.7,v+1.5*top-.5)*side*ss(1024,560,Y)*ss(0,14,Y+6); S.c[k]=C(*c)*(1+.08*S.med[k][...,None]); S.a[k]=np.clip(a*am,0,.9)
    for i in range(2):
        R=q(f'MECH_{i}',1024,1024+i*256,3072,256); X,Y=ed(R); k=S.sl(R); g=ss(256,30,256-Y+70*S.med[k]+55*S.big[k])*ss(-.9,.7,S.big[k]*1.2+S.med[k]*.6)*ss(0,90,np.minimum(X,3072-X)); S.c[k]=C(.185,.225,.105)*(1+.22*S.fine[k][...,None]+.15*S.med[k][...,None]); S.a[k]=np.clip(g*(1.05+.25*S.fine[k]),0,.96); S.h[k]=g*3+S.fine[k]*.7*g
    for i in range(3):
        R=q(f'PLAMA_{i}',1024+i*1024,1536,1024,1024); X,Y=ed(R); k=S.sl(R); d=np.hypot(X-512,Y-512)/470; S.c[k]=C(.10,.092,.08)*(1+.05*S.med[k][...,None]); S.a[k]=np.clip(ss(1.,.35,d+.22*S.big[k]*(.6+.3*i)+.10*S.med[k])*(.62-.10*i),0,.8); S.r[k]=.34
    # litery zdjete z fasady: jasniejszy slad, ciemna obwodka, dziury po kolkach
    for n,t,y in(('LITERY_1','ZAKŁAD UTRZY',2560),('LITERY_2','MANIA DRÓG',2944)):
        R=q(n,1024,y,3072,384); k=S.sl(R); f=ImageFont.truetype(FB,350); 
        def fn(d,t=t): 
            w=sum(d.textlength(c,font=f) for c in t); sp=(3072-w)/(len(t)); x=sp/2
            for c in t: d.text((x,198),c,font=f,fill=255,anchor='lm'); x+=d.textlength(c,font=f)+sp
        m=S.mask(R,fn,2.0); hal=np.clip(cv2.GaussianBlur(m,(0,0),9)*1.5,0,1)*(1-m); drip=np.zeros_like(m); acc=np.zeros(3072,F)
        for yy in range(384): acc=np.maximum(acc*.985,m[yy]); drip[yy]=acc
        drip=drip*(1-m)*ss(-.2,1.4,S.ver[k]); S.c[k]=lerp(lerp(C(.12,.12,.11)*np.ones((384,3072,1),F),C(.24,.17,.12),drip),C(.70,.695,.65),m); S.a[k]=np.clip(np.maximum(m*(.80+.10*S.med[k]),np.maximum(hal*.62,drip*.5)),0,.92)
        e=cv2.erode(m,np.ones((3,3)),iterations=16); 
        r=np.random.default_rng(5); ys,xs=np.where(e>.9)
        for j in r.choice(len(xs),46): cv2.circle(e,(int(xs[j]),int(ys[j])),0,0,-1); X,Y=int(xs[j]),int(ys[j]); yy,xx=np.ogrid[-9:10,-9:10]; mm=(xx*xx+yy*yy)<56; s2=(slice(max(R[1]+Y-9,0),R[1]+Y+10),slice(R[0]+X-9,R[0]+X+10)); 
        for j in r.choice(len(xs),40):
            X,Y=int(xs[j]),int(ys[j])
            if 12<Y<370 and 12<X<3060:
                yy,xx=np.mgrid[-9:10,-9:10]; mm=np.clip(8.5-np.hypot(xx,yy),0,1).astype(F); s2=(slice(R[1]+Y-9,R[1]+Y+10),slice(R[0]+X-9,R[0]+X+10)); S.c[s2]=lerp(S.c[s2],C(.05,.05,.05),mm); S.a[s2]=np.maximum(S.a[s2],mm*.95)
    R=q('LINIA_ZOLTA',1024,3328,3072,192); X,Y=ed(R); k=S.sl(R); S.c[k]=C(.52,.43,.17)*(1+.06*S.med[k][...,None]); S.a[k]=np.clip(ss(4,10,np.minimum(Y,192-Y))*ss(-.2,.5,S.med[k]*.7+S.big[k]*.6+.35*S.fine[k]+.45)*.8,0,.85); S.r[k]=.7
    R=q('PEKNIECIE',1024,3520,3072,320); k=S.sl(R); im=np.zeros((320,3072),np.float32); r=np.random.default_rng(6); x,y=0.,160.
    while x<3072: nx,ny=x+r.uniform(18,50),np.clip(y+r.normal(0,22),30,290); cv2.line(im,(int(x),int(y)),(int(nx),int(ny)),1.,int(r.integers(3,8)),cv2.LINE_AA); x,y=nx,ny; 
    S.c[k]=C(.09,.085,.08); S.a[k]=np.clip(cv2.GaussianBlur(im,(0,0),1.)*.9+cv2.GaussianBlur(im,(0,0),9)*.35,0,.92)
    R=q('RDZA_SRUBA',1024,3840,256,256); X,Y=ed(R); k=S.sl(R); d=np.hypot(X-128,Y-90)/64; a=np.maximum(ss(1.3,.3,d+.2*S.med[k]),ss(36,8,np.abs(X-128)+9*S.med[k])*(Y>90)*ss(256,110,Y)*.75); S.c[k]=C(.29,.165,.095)*(1+.1*S.med[k][...,None]); S.a[k]=np.clip(a*.85,0,.9)
    R=q('PLESN',1280,3840,1024,256); X,Y=ed(R); k=S.sl(R); S.c[k]=C(.15,.155,.14); S.a[k]=np.clip(ss(.2,1.6,S.med[k]*.7+S.big[k]+1.1*(1-Y/256))*.5*ss(0,90,np.minimum(X,1024-X))*ss(256,120,Y),0,.7)
    save('T_Dekale',np.round(S.c*200)/200,S.h,S.r,S.m,1.2,alpha=np.round(S.a*128)/128,ao=np.ones((N,N),F),wrap=False)
if __name__=='__main__':
    T=dict(drzwi=drzwi,rekw=rekw,dekale=dekale)
    p='regions.json'; REG.update(json.load(open(p)) if os.path.exists(p) else {})
    for k in (sys.argv[1:] or T): T[k]()
    json.dump(REG,open(p,'w'),indent=0,ensure_ascii=False)
