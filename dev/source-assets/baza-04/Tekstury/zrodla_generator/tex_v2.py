import sys,json; from texlib import *; from tex_atlas import Sheet,REG,reg,FB,FR,FS
from PIL import ImageDraw,ImageFont
import tex_tile
N=4096
def blacha_jasna(): tex_tile.metal('T_BlachaJasna',211,(.63,.615,.57),.05,2.0,(.55,.55,.53),2000/N,.52)
def sypkie():
    mm=2000/N; g=noise(N,221,2.4,7,.05); g2=noise(N,222,6,18,.1); med=noise(N,223,30,300,1.4); big=noise(N,224,300,2000,1.7); d,i=worley(N,260,225,1,1); q=np.random.default_rng(226).random((260*260,2)).astype(F)[i]; st=np.clip(1-(d[...,0]/(N/260*(.18+.22*q[...,0])))**2,0,1)*(q[...,1]<.22)
    c=solid(N,(.62,.61,.58))*(1+.07*g[...,None]+.05*g2[...,None]+.06*med[...,None]+.07*big[...,None]); c=lerp(c,c*(.72+.5*q[...,:1]),ss(0,.2,st)); h=g*.5+g2*.8+med*3+st*2.4
    save('T_Sypkie',c,h,.95+.02*g,np.zeros_like(h),mm)
def zielen():
    n=N; W=1024; col=np.zeros((n,n,3),np.float32); al=np.zeros((n,n),np.float32); hh=np.zeros((n,n),np.float32); r=np.random.default_rng(231); REG['T_Zielen']={}
    def blade(cell,x0,L,lean,w,c,base=1016,curl=0.):
        cx,cy=cell; t=np.linspace(0,1,14); x=x0+lean*L*t**1.7+curl*np.sin(t*3)*20; y=base-L*t*np.sqrt(np.clip(1-(lean*t*.75)**2,.05,1)); ww=w*(1-t**1.6)+.8
        dx,dy=np.gradient(x),np.gradient(y); l=np.hypot(dx,dy)+1e-6; nx,ny=-dy/l,dx/l; x=np.clip(x,10,W-10); y=np.clip(y,8,W-2)
        for k in range(13):
            p=np.array([[x[k]-nx[k]*ww[k],y[k]-ny[k]*ww[k]],[x[k+1]-nx[k+1]*ww[k+1],y[k+1]-ny[k+1]*ww[k+1]],[x[k+1]+nx[k+1]*ww[k+1],y[k+1]+ny[k+1]*ww[k+1]],[x[k]+nx[k]*ww[k],y[k]+ny[k]*ww[k]]]); p=((p+[cx,cy])*16).astype(np.int32); s=.55+.5*t[k]
            cv2.fillPoly(col,[p],tuple(float(v*s) for v in c),cv2.LINE_AA,4); cv2.fillPoly(al,[p],1.,cv2.LINE_AA,4); cv2.fillPoly(hh,[p],float(r.random()),cv2.LINE_AA,4)
    dry=[(.46,.40,.255),(.42,.35,.21),(.50,.45,.31),(.36,.31,.20)]; grn=[(.215,.26,.115),(.25,.285,.13),(.185,.225,.105),(.33,.32,.17)]
    for i in range(16):
        cell=((i%4)*W,(i//4)*W); reg('T_Zielen',f'Z{i}',*cell,W,W)
        if i<8:
            pal=dry if i<4 else grn
            for _ in range(95 if i<4 else 120): blade(cell,r.normal(512,150),r.uniform(260,960)*(1-.25*(i%2)),r.normal(0,.55),r.uniform(2.6,6.2),(pal+[dry[r.integers(4)]])[r.integers(5)])
        elif i<10:      # suche badyle
            for _ in range(11):
                x=r.normal(512,150); L=r.uniform(650,980); ln=r.normal(0,.22); blade(cell,x,L,ln,4.5,(.30,.215,.13))
                for k in range(26): t=r.uniform(.45,1); xx=x+ln*L*t**1.7; yy=1016-L*t; blade(cell,np.clip(xx,60,960),r.uniform(30,110),r.choice([-1,1])*r.uniform(.5,1.1),2.6,(.44,.36,.22),base=yy)
            for _ in range(50): blade(cell,r.normal(512,170),r.uniform(150,420),r.normal(0,.6),4,dry[r.integers(4)])
        elif i<14:     # krzaki / pokrzywy: liscie
            for _ in range(16): blade(cell,r.normal(512,90),r.uniform(520,960),r.normal(0,.5),5,(.24,.18,.11))
            for _ in range(560 if i>=12 else 320):
                a=r.uniform(0,2*np.pi); R=abs(r.normal(0,.42)); x=512+np.cos(a)*R*560; y=600+np.sin(a)*R*470
                if not(40<x<984 and 30<y<1000): continue
                s=r.uniform(14,30); b=r.uniform(0,np.pi); q=[(np.cos(t)*s*(1 if abs(np.cos(t))<.98 else 1.35),np.sin(t)*s*.45) for t in np.linspace(0,2*np.pi,12)]; p=np.array([(x+u*np.cos(b)-v*np.sin(b)+cell[0],y+u*np.sin(b)+v*np.cos(b)+cell[1]) for u,v in q]); c=(grn+[(.36,.27,.12)])[r.integers(5)]; k=r.uniform(.6,1.25); cv2.fillPoly(col,[(p*16).astype(np.int32)],tuple(float(v*k) for v in c),cv2.LINE_AA,4); cv2.fillPoly(al,[(p*16).astype(np.int32)],1.,cv2.LINE_AA,4); cv2.fillPoly(hh,[(p*16).astype(np.int32)],float(r.random()),cv2.LINE_AA,4)
        else:          # lisc na ziemi
            for _ in range(260):
                x,y=r.normal(512,190,2); 
                if not(40<x<984 and 40<y<984): continue
                s=r.uniform(12,26); b=r.uniform(0,2*np.pi); p=np.array([(x+s*np.cos(t)*np.cos(b)-s*.55*np.sin(t)*np.sin(b)+cell[0],y+s*np.cos(t)*np.sin(b)+s*.55*np.sin(t)*np.cos(b)+cell[1]) for t in np.linspace(0,2*np.pi,10)]); c=[(.37,.23,.10),(.29,.18,.09),(.42,.31,.14),(.24,.17,.10)][r.integers(4)]; cv2.fillPoly(col,[(p*16).astype(np.int32)],c,cv2.LINE_AA,4); cv2.fillPoly(al,[(p*16).astype(np.int32)],1.,cv2.LINE_AA,4)
    # tlo pod krawedziami: kolor rozlany, zeby mipmapy nie robily obwodek
    m=al[...,None]; bl=cv2.GaussianBlur(col,(0,0),14)/np.maximum(cv2.GaussianBlur(al,(0,0),14),1e-3)[...,None]; bl=np.where(cv2.GaussianBlur(al,(0,0),14)[...,None]>.002,bl,C(.33,.29,.17)); c=col*1.0; c=np.where(m>.02,c/np.maximum(m,.02),bl); c=lerp(bl,c,np.clip(al*1.5,0,1)); c*=(1+.10*noise(n,232,3,20,.4)[...,None])
    save('T_Zielen',np.round(np.clip(c,0,1)*96)/96,cv2.GaussianBlur(hh,(0,0),1.5)*2,np.full((n,n),.86,F),np.zeros((n,n),F),1.,alpha=np.round(ss(.25,.75,al)*16)/16,ao=np.ones((n,n),F),wrap=False)
def slady2():
    REG['T_Dekale2']={}; S=Sheet(501,(.10,.095,.085)); q=lambda n,*R:reg('T_Dekale2',n,*R); S.a[:]=0; S.r[:]=.9
    def ed(R): x,y,w,h=R; Y,X=np.mgrid[0:h,0:w].astype(F); return X,Y
    for i in range(3):
        R=q(f'KALUZA_{i}',i*1024,0,1024,1024); X,Y=ed(R); k=S.sl(R); d=np.hypot((X-512)*(1+.25*(i-1)),Y-512)/455; f=d+.20*S.big[k]+.055*S.med[k]; a=ss(.80,.70,f); rim=ss(1.02,.78,f); S.c[k]=lerp(C(.115,.108,.092)*np.ones((1024,1024,1),F),C(.088,.088,.080),a); S.a[k]=np.clip(np.maximum(a*(.60+.10*S.big[k]),rim*.42),0,.80)*ss(0,30,np.minimum(np.minimum(X,1024-X),np.minimum(Y,1024-Y))); S.r[k]=.62*(1-a)+.035*a; S.h[k]=0
    R=q('PIACH',3072,0,1024,1024); X,Y=ed(R); k=S.sl(R); d=np.hypot(X-512,Y-512)/470; S.c[k]=C(.40,.34,.25)*(1+.12*S.fine[k][...,None]+.10*S.med[k][...,None]); S.a[k]=np.clip(ss(1.,.25,d+.26*S.big[k]+.10*S.med[k])*(.85+.25*S.fine[k]),0,.92)
    R=q('WLECZENIE',0,1024,3072,512); X,Y=ed(R); k=S.sl(R); v=S.hor[k]; band=np.exp(-((Y-256+30*np.sin(X/420))/105)**2); S.c[k]=C(.13,.115,.095)*(1+.1*S.med[k][...,None]); S.a[k]=np.clip(band*ss(-.3,1.2,v+.4*S.med[k])*.75,0,.85)*ss(0,200,np.minimum(X,3072-X))
    R=q('BUTY',3072,1024,512,2048); k=S.sl(R); im=np.zeros((2048,512),np.float32)
    for j in range(4):
        for s,xx,y0 in((0,150,90),(1,362,346)):
            y=y0+j*512; 
            for (cx,cy,a,b) in((xx,y+60,46,78),(xx+(4 if s else -4),y+185,37,46)): cv2.ellipse(im,(cx,cy),(a,b),0,0,360,1.,-1,cv2.LINE_AA)
            for t in range(14): cv2.line(im,(xx-60,y-20+t*20),(xx+60,y-28+t*20+(8 if s else 0)),0.,6,cv2.LINE_AA)
    S.c[k]=C(.16,.135,.105); S.a[k]=np.clip(cv2.GaussianBlur(im,(0,0),2)*ss(-1.4,1.,S.med[k]+.3*S.fine[k])*.72,0,.8)
    R=q('SADZA',3584,1024,512,1024); X,Y=ed(R); k=S.sl(R); S.c[k]=C(.05,.048,.045); S.a[k]=np.clip(np.exp(-((X-256)/(70+Y*.0+110*(1-Y/1024)))**2)*ss(0,240,Y)*(.8+.2*S.med[k]),0,.85)
    for i in range(2):
        R=q(f'RDZAWY_NALOT_{i}',i*1024,1536,1024,1024); X,Y=ed(R); k=S.sl(R); d=np.hypot(X-512,Y-512)/480; S.c[k]=C(.30,.175,.10)*(1+.12*S.med[k][...,None]); S.a[k]=np.clip(ss(1.,.3,d+.3*S.big[k]+.14*S.med[k])*.62,0,.75)
    R=q('OKRUCHY',2048,1536,1024,1024); X,Y=ed(R); k=S.sl(R); d=np.hypot(X-512,Y-512)/480; w,_=worley(1024,46,503,1); rr=np.random.default_rng(504).random(46*46).astype(F)[_]; chip=np.clip(1-(w[...,0]/(4+10*rr))**2,0,1)*(rr>.45+.5*ss(.3,1.,d)); S.c[k]=C(.36,.355,.34)*(.75+.5*rr)[...,None]; S.a[k]=np.where(chip>.05,.96,0)*(d<1); S.h[k]=np.sqrt(chip)*5
    def st(n,x,y,w,h,t,sz,c=(.60,.59,.54)):
        R=q(n,x,y,w,h); k=S.sl(R); f=ImageFont.truetype(FB,sz); a=S.mask(R,lambda d:d.text((w/2,h/2),t,font=f,fill=255,anchor='mm'),1.2); S.c[k]=C(*c)*(1+.05*S.med[k][...,None]); S.a[k]=np.clip(a*ss(-1.1,.3,S.med[k]*.6+S.rn[k]*.5+.25*S.fine[k]+.35)*.85,0,.9)
    for i,t in enumerate(('1','2','3','G1','G2','P','STOP','ZAPLECZE')): st('SZABLON_'+t,(i%4)*768,2560+(i//4)*512,768,512,t,420 if len(t)<3 else (300 if len(t)==4 else 170))
    R=q('PASY_ZOLTE',0,3584,3072,512); X,Y=ed(R); k=S.sl(R); b=(((X+Y)%512)<256).astype(F); b=cv2.GaussianBlur(b,(0,0),2); S.c[k]=lerp(C(.07,.07,.07)*np.ones((512,3072,1),F),C(.55,.44,.14),b); S.a[k]=np.clip(ss(-1.7,-.3,S.rn[k]+.4*S.fine[k])*.92,0,.92); S.r[k]=.6
    R=q('KREDA',3072,3072,1024,1024); k=S.sl(R); r=np.random.default_rng(8); a=S.mask(R,lambda d:([d.line([(120+j*46+int(r.normal(0,4)),140),(126+j*46+int(r.normal(0,5)),300)],fill=230,width=11) for j in range(4)],d.line([(100,265),(290,165)],fill=230,width=11),[d.line([(400+j*46,150),(405+j*46,300)],fill=230,width=11) for j in range(3)],d.text((150,420),'27 / 11',font=ImageFont.truetype(FR,190),fill=230),d.text((150,660),'22:15',font=ImageFont.truetype(FR,190),fill=230)),2); S.c[k]=C(.70,.70,.68); S.a[k]=np.clip(a*(.75+.35*S.fine[k]),0,.85)
    save('T_Dekale2',np.round(S.c*200)/200,S.h,S.r,S.m,1.4,alpha=np.round(S.a*128)/128,ao=np.ones((N,N),F),wrap=False)
def znaki():
    REG['T_Znaki']={}; S=Sheet(601,(.35,.35,.34)); q=lambda n,*R:reg('T_Znaki',n,*R); red=(.42,.085,.07); yel=(.62,.50,.12); wh=(.66,.655,.62); bk=(.075,.075,.075); bl=(.07,.15,.32)
    # znaki drogowe 512 px = 0.9 m -> 1024 px
    R=q('A14',0,0,1024,1024); S.fill(R,(.45,.45,.44),.45,.3); T=lambda m:[(512,60+m*1.15),(1000-m,940-m*.6),(24+m,940-m*.6)]; S.put(R,S.mask(R,lambda d:d.polygon(T(0),fill=255),2),red,.3,r=.4,m=0); S.put(R,S.mask(R,lambda d:d.polygon(T(100),fill=255),2),yel,r=.4)
    S.put(R,S.mask(R,lambda d:(d.ellipse([505,350,590,435],fill=255),d.polygon([(520,440),(590,455),(560,620),(610,780),(560,785),(515,650),(450,790),(400,780),(475,620),(490,520),(420,590),(385,560),(480,450)],fill=255),d.polygon([(560,470),(720,640),(700,660),(545,510)],fill=255),d.polygon([(640,790),(840,790),(740,660)],fill=255)),1.5),bk)
    R=q('B20',1024,0,1024,1024); S.fill(R,(.45,.45,.44),.45,.3); o=lambda m:[(512+np.cos(a)*(500-m),512+np.sin(a)*(500-m)) for a in np.linspace(np.pi/8,2*np.pi+np.pi/8,9)]; S.put(R,S.mask(R,lambda d:d.polygon(o(0),fill=255),2),wh,.3,r=.4,m=0); S.put(R,S.mask(R,lambda d:d.polygon(o(34),fill=255),2),red,r=.4); S.text(R,'STOP',512,520,380,wh)
    R=q('B33',2048,0,1024,1024); S.fill(R,(.45,.45,.44),.45,.3); S.put(R,S.mask(R,lambda d:d.ellipse([14,14,1010,1010],fill=255),2),red,.3,r=.4,m=0); S.put(R,S.mask(R,lambda d:d.ellipse([130,130,894,894],fill=255),2),wh,r=.4); S.text(R,'30',512,525,560,bk)
    R=q('A7',3072,0,1024,1024); S.fill(R,(.45,.45,.44),.45,.3); T=lambda m:[(512,970-m*1.15),(1000-m,90+m*.6),(24+m,90+m*.6)]; S.put(R,S.mask(R,lambda d:d.polygon(T(0),fill=255),2),red,.3,r=.4,m=0); S.put(R,S.mask(R,lambda d:d.polygon(T(120),fill=255),2),yel,r=.4)
    for R in((0,0,1024,1024),(1024,0,1024,1024),(2048,0,1024,1024),(3072,0,1024,1024)): S.rust(R,2.0,0,.4); S.grime(R,.35)
    R=q('OBJAZD',0,1024,1536,512); S.fill(R,yel,.4); S.rect(R,20,20,1516,492,None,.3,2); S.put(R,S.mask(R,lambda d:d.rectangle([24,24,1512,488],outline=255,width=16),1),bk); S.text(R,'OBJAZD',610,262,330,bk); S.put(R,S.mask(R,lambda d:d.polygon([(1120,225),(1300,225),(1300,140),(1450,256),(1300,372),(1300,290),(1120,290)],fill=255),1),bk); S.rust(R,2.1,20,.4); S.grime(R,.3)
    R=q('U20',0,1536,2048,256); S.fill(R,wh,.4); S.put(R,S.mask(R,lambda d:[d.polygon([(x,256),(x+128,256),(x+256,0),(x+128,0)],fill=255) for x in range(-256,2048,256)],1.5),red); S.grime(R,.35); S.rust(R,2.4,0,.3)
    R=q('PALIWO',1536,1024,1024,512); S.fill(R,bl,.42); S.put(R,S.mask(R,lambda d:d.rectangle([20,20,1004,492],outline=255,width=10),1),wh); S.text(R,'OLEJ',512,160,200,wh,wear=.25); S.text(R,'NAPĘDOWY',512,350,200,wh,wear=.25); S.rust(R,1.9,30,.5); S.grime(R,.3)
    R=q('DYSTRYBUTOR',2560,1024,512,1024); S.fill(R,(.47,.13,.105),.45); S.rect(R,50,60,462,330,(.10,.105,.10),-3,2); S.rect(R,74,90,438,180,(.56,.55,.47),-1,1.5); S.rect(R,74,205,438,295,(.56,.55,.47),-1,1.5); S.text(R,'0042,7',256,136,82,bk,FS); S.text(R,'LITRY',256,250,56,bk); S.rect(R,50,380,462,480,wh,.5,2); S.text(R,'ON',256,430,92,bk); S.rect(R,90,560,422,930,None,-2,4); S.rust(R,1.75,26,.5); S.grime(R,.35,.12)
    R=q('CENNIK',3072,1024,512,1024); S.fill(R,wh,.5); S.rect(R,0,0,512,200,bl); S.text(R,'STACJA',256,70,96,wh); S.text(R,'ZAKŁADOWA',256,150,70,wh); 
    for i,(a,b) in enumerate((('ON','4,28'),('Pb95','4,51'),('OLEJ','—'))): S.text(R,a,130,330+i*220,86,bk); S.rect(R,250,270+i*220,470,390+i*220,(.11,.11,.11),-1,1.5); S.text(R,b,360,330+i*220,88,(.62,.60,.50),FS)
    S.rust(R,1.95,26,.5); S.grime(R,.4)
    # mapa rejonu
    R=q('MAPA',0,1792,1536,1024+256); w,h=R[2:]; S.fill(R,(.60,.595,.50),.9); k=S.sl(R); f=ss(-.1,.4,S.big[k]); S.c[k]=lerp(S.c[k],C(.42,.49,.35),f*.75); r=np.random.default_rng(12)
    def road(p,wd,c): S.put(R,S.mask(R,lambda d:d.line(p,fill=255,width=wd,joint='curve'),1),c,op=.95)
    wd=lambda a,b,n=9,j=70:[(int(a[0]+(b[0]-a[0])*t+r.normal(0,j)*(0<t<1)),int(a[1]+(b[1]-a[1])*t+r.normal(0,j)*(0<t<1))) for t in np.linspace(0,1,n)]
    road(wd((0,980),(w,700),10,30),34,(.27,.40,.50)); 
    for a,b in(((0,300),(w,520)),((500,0),(760,h)),((1100,0),(1240,h)),((0,760),(w,1180))): p=wd(a,b,8,34); road(p,20,(.28,.20,.14)); road(p,12,(.68,.50,.20))
    for _ in range(9): road(wd((r.integers(0,w),r.integers(0,h)),(r.integers(0,w),r.integers(0,h)),7,40),5,(.35,.33,.30))
    for g in range(1,6): S.rect(R,g*w//6,0,g*w//6+2,h,(.40,.45,.50),0,0,op=.5); S.rect(R,0,g*h//6,w,g*h//6+2,(.40,.45,.50),0,0,op=.5)
    for t,x,y,s in(('BRAXHORN CITY',980,330,74),('BAZA NR 4',560,560,54),('BAZA NR 2',250,1080,46),('MAGAZYN',1230,860,46),('LAS',330,180,60),('BYDGOSZCZ 14 km',1180,1190,46)): S.text(R,t,x,y,s,bk)
    S.put(R,S.mask(R,lambda d:(d.ellipse([610,600,700,690],outline=255,width=12),d.ellipse([1130,900,1250,1010],outline=255,width=12),d.line([(700,650),(880,700),(1010,820),(1135,930)],fill=255,width=9),d.line([(1290,1010),(1350,1090)],fill=255,width=10),d.line([(1350,1010),(1290,1090)],fill=255,width=10)),1),red); [S.rect(R,x,0,x+4,h,(.45,.44,.38),-.8,2) for x in(w//4,w//2,3*w//4)]; S.grime(R,.2)
    # tablica sledcza
    R=q('SLEDZTWO',1536,2048,2048,1024); w,h=R[2:]; S.fill(R,(.43,.32,.20),.95,0,.10,.08,.05); S.rect(R,0,0,w,24,(.25,.18,.11),2,2); S.rect(R,0,h-24,w,h,(.25,.18,.11),2,2); S.rect(R,0,0,24,h,(.25,.18,.11),2,2); S.rect(R,w-24,0,w,h,(.25,.18,.11),2,2)
    pins=[]
    def photo(x,y,pw,ph,kind,t):
        S.rect(R,x,y,x+pw,y+ph,(.66,.655,.62),.6,1.2); X0,Y0,X1,Y1=x+16,y+16,x+pw-16,y+ph-52; S.rect(R,X0,Y0,X1,Y1,(.25,.26,.255),0,1); mx=(X0+X1)//2; g=(.12,.125,.125); lt=(.46,.46,.44)
        if kind=='auto': S.rect(R,X0,int(Y0+(Y1-Y0)*.7),X1,Y1,(.34,.34,.33),0,2); S.put(R,S.mask(R,lambda d:(d.rounded_rectangle([X0+22,Y0+50,X1-24,Y1-34],12,fill=255),d.ellipse([X0+48,Y1-56,X0+92,Y1-12],fill=255),d.ellipse([X1-96,Y1-56,X1-52,Y1-12],fill=255)),2.5),lt); S.rect(R,X0+44,Y0+64,X0+110,Y0+104,g,0,2)
        elif kind=='brama': S.rect(R,X0,int(Y0+(Y1-Y0)*.6),X1,Y1,(.36,.36,.35),0,3); [S.rect(R,xx,Y0+50,xx+5,Y1-30,lt,0,1.5) for xx in range(X0+20,X1-20,22)]
        elif kind=='osoba': S.put(R,S.mask(R,lambda d:(d.ellipse([mx-26,Y0+26,mx+26,Y0+84],fill=255),d.rounded_rectangle([mx-52,Y0+88,mx+52,Y1+4],22,fill=255)),3),g)
        elif kind=='hala': S.put(R,S.mask(R,lambda d:d.polygon([(X0+14,Y1-20),(X0+14,Y0+80),(mx,Y0+40),(X1-14,Y0+80),(X1-14,Y1-20)],fill=255),2.5),lt); S.rect(R,mx-34,Y0+110,mx+34,Y1-20,g,0,2)
        S.text(R,t,x+pw/2,y+ph-28,30,(.12,.13,.24),FR); pins.append((x+pw/2,y+16))
    photo(90,80,300,330,'auto','wtorek 22:15'); photo(470,70,260,320,'osoba','kierowca?'); photo(130,560,310,340,'brama','baza 4'); photo(1330,90,300,330,'hala','magazyn'); photo(1690,120,280,320,'osoba','kto to?'); photo(1420,600,310,330,'auto','bez tablic')
    for x,y,c,t in((820,110,(.62,.54,.20),('TRZECIA','ZMIANA')),(560,640,(.62,.54,.20),('KLUCZ','WARSZTAT')),(1790,640,(.62,.54,.20),('ZAPYTAĆ','PORTIERA')),(1080,760,(.64,.63,.56),('27 / 11','kurs nr 9'))): S.rect(R,x,y,x+200,y+190,c,.6,1.2); [S.text(R,l,x+100,y+70+i*62,46,bk,FR) for i,l in enumerate(t)]; pins.append((x+100,y+14))
    S.rect(R,800,340,1260,700,(.62,.61,.53),.6,1.2); S.put(R,S.mask(R,lambda d:(d.line([(820,600),(930,520),(1050,560),(1240,420)],fill=255,width=8),d.line([(900,350),(960,690)],fill=255,width=6),d.line([(1130,350),(1100,690)],fill=255,width=6),d.ellipse([1020,530,1080,590],outline=255,width=8)),1),(.35,.24,.17)); pins+=[(830,356),(1050,560)]
    for a,b in((0,10),(1,11),(2,11),(3,11),(4,3),(5,11),(6,1),(7,2),(8,5),(9,11)): S.put(R,S.mask(R,lambda d:d.line([pins[a],pins[b]],fill=255,width=5),.8),(.45,.09,.07),.8)
    for x,y in pins: S.put(R,S.mask(R,lambda d:d.ellipse([x-13,y-13,x+13,y+13],fill=255),1),(.50,.10,.08),2)
    # worki, skrzynie, kontener, radio, materac, plandeka
    for n,x,t1,t2,c in(('WOREK_SOL',0,'SÓL','DROGOWA',(.56,.57,.56)),('WOREK_CEMENT',512,'CEMENT','PORTLANDZKI',(.50,.45,.36))): R=q(n,x,3072,512,512); S.fill(R,c,.75,0,.03,.10,.06); S.rect(R,60,130,452,380,bl if x==0 else (.34,.12,.09),0,2,op=.85); S.text(R,t1,256,215,120,wh); S.text(R,t2,256,315,64,wh); S.text(R,'25 kg',256,440,56,bk); S.grime(R,.35)
    R=q('SKRZYNIA',1024,3072,512,512); S.fill(R,(.40,.31,.195),.85); k=S.sl(R); S.c[k]*=1+.12*S.hor[k][...,None]; [S.rect(R,0,i*128-3,512,i*128+3,(.07,.05,.035),-3,1.5) for i in range(1,4)]; S.rect(R,0,0,56,512,(.35,.265,.165),2.5,2); S.rect(R,456,0,512,512,(.35,.265,.165),2.5,2); S.text(R,'NR 27',256,200,96,bk,wear=.3); S.text(R,'OSTROŻNIE',256,320,62,bk,wear=.3); S.screws(R,[(28,40),(28,472),(484,40),(484,472)],7); S.grime(R,.25)
    R=q('SKRZYNIA_WOJ',1536,3072,512,512); S.fill(R,(.23,.265,.19),.7); S.rect(R,20,20,492,492,None,2,3); [S.rect(R,x,0,x+36,512,(.19,.22,.16),2.5,2) for x in(90,386)]; S.text(R,'0447',256,230,110,(.55,.53,.40),wear=.4); S.rust(R,2.1,10,.2); S.grime(R,.3)
    R=q('RADIO',2048,3072,1024,512); S.fill(R,(.21,.225,.20),.5); S.rect(R,20,20,1004,492,None,1.5,3); S.rect(R,70,60,560,220,(.55,.46,.22),-2,2); [S.rect(R,90+i*30,150,93+i*30,200 if i%5==0 else 180,bk,0,.6) for i in range(16)]; S.rect(R,300,70,305,210,red,0,.8); [S.put(R,S.mask(R,lambda d:d.ellipse([x-58,y-58,x+58,y+58],fill=255),2),(.10,.10,.10),4,r=.4) for x,y in((150,360),(320,360),(490,360),(690,140))]; [S.put(R,S.mask(R,lambda d:d.line([(x,y),(x+34,y-38)],fill=255,width=7),1),wh) for x,y in((150,360),(320,360),(490,360),(690,140))]; [S.rect(R,640,270+i*30,960,284+i*30,(.06,.06,.06),-2,1.5) for i in range(7)]; S.text(R,'KANAŁ',850,90,48,wh); S.text(R,'9',850,170,90,(.72,.42,.12),FS); S.grime(R,.25)
    R=q('MATERAC',3072,3072,512,512); S.fill(R,(.52,.50,.44),.95,0,.05,.05,.07); [S.rect(R,i*64+18,0,i*64+34,512,(.25,.30,.38),0,2,op=.8) for i in range(8)]; S.grime(R,.6,0,(.30,.24,.15))
    R=q('PLANDEKA',3584,3072,512,512); S.fill(R,(.20,.265,.215),.6,0,.03,.05,.08); k=S.sl(R); S.h[k]+=S.med[k]*1.2+S.big[k]*2; S.grime(R,.4)
    R=q('KOC',3584,2048,512,512); S.fill(R,(.30,.20,.17),.98,0,.12,.06,.05); [S.rect(R,0,y,512,y+26,(.42,.38,.30),0,2) for y in(60,110,400,450)]; S.grime(R,.35)
    R=q('GAZETA',3584,2560,512,512); S.fill(R,(.60,.585,.51),.95); S.text(R,'KURIER LEŚNY',256,56,70,bk); S.rect(R,20,92,492,96,bk); S.rect(R,30,120,260,280,(.35,.35,.34),0,2); r=np.random.default_rng(3); [S.rect(R,(280 if j<9 else 30) if i==0 else 280,120+j*19,int((490 if j<9 or i else 255)-r.uniform(0,40)),127+j*19,(.30,.30,.30),0,1,op=.7) for i in range(1) for j in range(19)]; [S.rect(R,280,300+j*19,int(490-r.uniform(0,40)),307+j*19,(.30,.30,.30),0,1,op=.7) for j in range(10)]; S.grime(R,.35)
    R=q('KONTENER',0,3584,1024,512); S.fill(R,(.60,.59,.55),.5,0,.01,.02,.02); S.text(R,'BXHU 447 104 2',512,150,130,(.12,.12,.12),wear=.2); S.text(R,'MAX 24 000 KG',512,290,70,(.12,.12,.12),wear=.3); S.text(R,'TARA 2 230 KG',512,370,70,(.12,.12,.12),wear=.3)
    R=q('POMARANCZ',1024,3584,512,512); S.fill(R,(.60,.235,.075),.5); S.rect(R,0,170,512,330,wh); S.grime(R,.35)
    R=q('MASZYNA',1536,3584,512,512); S.fill(R,(.56,.385,.09),.5); S.rust(R,1.35,0,.5); S.grime(R,.4)
    R=q('SPRZET_AWARYJNY',2048,3584,512,512); S.fill(R,(.44,.095,.075),.45); S.text(R,'GAŚNICA',256,200,120,wh); S.text(R,'6 kg',256,320,90,wh); S.rust(R,2.2,0,.3); S.grime(R,.25)
    R=q('GRZYBEK',2560,3584,512,512); S.fill(R,(.50,.49,.44),.6); S.rust(R,1.2,0,.6); S.grime(R,.4)
    R=q('DYKTA',3072,3584,1024,512); S.fill(R,(.45,.36,.23),.85); k=S.sl(R); S.c[k]*=1+.10*S.hor[k][...,None]; S.grime(R,.45)
    save('T_Znaki',S.c,S.h,S.r,S.m,.9,ao=np.clip(ao_from(S.h,1,(4,14),.05),.35,1),wrap=False,q=92)
if __name__=='__main__':
    p='regions.json'; REG.update(json.load(open(p))); T=dict(blacha_jasna=blacha_jasna,sypkie=sypkie,zielen=zielen,slady2=slady2,znaki=znaki)
    for k in (sys.argv[1:] or T): T[k]()
    json.dump(REG,open(p,'w'),indent=0,ensure_ascii=False)
