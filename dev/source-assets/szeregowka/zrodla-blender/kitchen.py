from furn import *
import house
import rooms
def strumien(rm,top,bot,r,grupa,name='Strumień wody'):
    """ukryty strumień wody, włączany kranem"""
    p=rm.part(name,top,'woda',grupa=grupa); w=plain('Woda strumień','#dff1f5',.03,trans=1,ior=1.33); a,b=np.array(top,float),np.array(bot,float); n=10; p.tube([a+(b-a)*t for t in np.linspace(0,1,n)],[r*(1-.25*t+.06*math.sin(t*20)) for t in np.linspace(0,1,n)],w,12); o=rm.done(p); o.hide_render=True; o.hide_viewport=True; return o
def dzwignia(rm,pv,a,b,r,mat,grupa,naz='wodę',os=(0.,1.,0.),kat=30.):
    p=rm.part('Dźwignia kranu',pv,'kran',grupa=grupa,nazwa=naz,os=os,kat=kat); p.rod(a,b,r,mat,12); p.rbox(*b[:2],b[2]-r*1.2,r*2.6,r*2.6,r*2.4,r*.9,mat,seg=3); return rm.done(p)
def polka_talerze(mb,x0,x1,y,z):
    g=house.G; x=x0+.13; k=0
    while x<x1-.10:
        if k%2==0:
            for i in range(6): mb.lathe([(0,0),(.075,0),(.115,.014),(.113,.016),(.073,.004),(0,.004)],g['cer'] if k%4==0 else g['cerm'],32,(x,y,z+i*.008))
            x+=.24
        else:
            for a in(-.045,.045):
                for b in(-.05,.05): mb.lathe([(0,0),(.030,0),(.036,.10),(.034,.10),(.028,.005),(0,.005)],g['szk'],20,(x+a-.02,y+b,z))
            x+=.20
        k+=1
def sloiki(mb,x0,x1,y,z):
    g=house.G; x=x0+.07
    while x<x1-.05: r=R.uniform(.035,.045); h=R.uniform(.10,.19); c=R.choice(['#d9c9a8','#8a5a38','#e8e2d4','#a8342a','#6b7d3a','#d08a2a']); mb.cyl(x,y,z+.003,z+h*.8,r-.003,plain('Sypkie '+c,c,.9,bump=.6,bscale=300),20); mb.lathe([(r,0),(r,h),(r-.003,h)],g['szk'],20,(x,y,z)); mb.cyl(x,y,z+h,z+h+.016,r+.001,g['dab'],20); x+=2*r+.015
def kitchen(rm,S):
    g=house.G; kf=front(S['kf']); kw=g[S['kw']]; tp=rooms.topmat(S); d=.58; dk=front('#1b1b1c'); wh=g['bialy']; gap=.003; X0=2.96; c1=6.38; c0=X0+1.254; n=4; w=(c1-c0)/n; yw=5.8; lokal=rm.C.name
    # układ lokalny: x_lok=-x_świat, front y=0 zwrócony do salonu
    K=rm.grp('Kuchnia – zabudowa',(0,yw+.60,0),pi); mb=MB(); L=lambda a,b:(-b,-a)
    mb.box(-X0-.018,-.02,0,-X0,d+.02,2.40,kw,grain=2); mb.box(-c0,-.02,0,-c0+.018,d+.02,2.40,kw,grain=2); mb.box(-6.38,.03,2.40,-X0,d+.02,2.68,g['farba'],c=0)
    a=X0+.018; b=a+.609; e=b+.609
    # LODÓWKA + ZAMRAŻARKA
    x0,x1=L(a,b); ice=plain('Wnętrze lodówki','#f6f8f9',.25); sg=plain('Szkło półki','#dfeaec',.05,trans=.8)
    carcass(mb,x0,x1,0,2.40,d,dk); mb.box(x0+.018,.02,.08,x1-.018,d-.01,.10,dk); t=.03
    for z0,z1 in((.10,.78),(.81,2.37)):
        mb.box(x0+.02,.0,z0,x0+.02+t,d-.01,z1,ice); mb.box(x1-.02-t,.0,z0,x1-.02,d-.01,z1,ice); mb.box(x0+.02+t,d-.04,z0,x1-.02-t,d-.01,z1,ice); mb.box(x0+.02+t,0,z0,x1-.02-t,d-.04,z0+t,ice); mb.box(x0+.02+t,0,z1-t,x1-.02-t,d-.04,z1,ice)
    for z in(1.10,1.40,1.68,1.96): mb.box(x0+.052,.05,z,x1-.052,d-.05,z+.006,sg); mb.box(x0+.052,.045,z-.004,x1-.052,.052,z+.010,g['chrom'])
    for z in(.845,.14,.36,.57):
        mb.box(x0+.06,.05,z,x1-.06,.058,z+(.20 if z<.8 else .19),sg); mb.box(x0+.06,.058,z,x1-.06,d-.06,z+.006,ice)
    mb.box(x0+.10,d-.046,1.2,x0+.13,d-.0395,2.25,emission('LED lodówki',(.93,.97,1),6),c=.001)
    K.add(mb,'Lodówka – korpus'); mb=MB(); xm=(x0+x1)/2
    # jedzenie
    mb.rbox(xm-.13,.25,1.406,.09,.09,.20,.012,plain('Karton mleka','#e9eef2',.4)); mb.box(xm-.175,.204,1.46,xm-.085,.2055,1.55,plain('Nadruk niebieski','#3b6ea5',.5)); mb.rbox(xm-.02,.27,1.406,.09,.09,.20,.012,plain('Karton soku','#e08a2c',.4)); mb.cyl(xm+.14,.28,1.406,1.50,.055,plain('Jogurt','#f4f1ea',.4)); mb.cyl(xm+.14,.28,1.50,1.505,.057,g['inox']); mb.rbox(xm+.08,.28,1.106,.22,.14,.075,.02,plain('Ser żółty','#e6b84a',.5,sss=.1)); mb.rbox(xm-.14,.28,1.106,.20,.24,.06,.012,plain('Pudełko jaj','#b9ad98',.9,bump=.5,bscale=90))
    for i in range(3):
        for j in range(4): mb.lathe([(.022*math.sin(q),.028-.028*math.cos(q)) for q in np.linspace(0,pi,10)],plain('Jajko','#d9a982',.5),14,(xm-.20+i*.055,.19+j*.055,1.145))
    sloiki(mb,xm-.22,xm+.10,.30,1.686); mb.lathe([(0,0),(.09,0),(.13,.05),(.127,.052),(.086,.006),(0,.006)],g['szk'],32,(xm+.10,.28,1.966)); K.add(mb,'Zawartość lodówki'); K.put('carrot_cake',(xm-.10,.28,1.966),.3,.9); K.put('food_apple_01',(xm-.14,.25,.875),0,.9); K.put('food_apple_01',(xm-.05,.27,.875),2,.85); K.put('food_lime_01',(xm+.05,.24,.875),1,1); K.put('lemon',(xm+.14,.26,.905),1,1); K.put('wine_bottles_01',(xm+.02,.42,1.106+.0),0,.84,'wine_bottles_01_champagne',True)
    for z in(.15,.37): mb=MB(); [mb.rbox(xm-.14+k*.14,.25,z,.11,.22,.10,.015,plain('Mrożonka '+c,c,.45)) for k,c in enumerate(('#3f7fb0','#6fa65a','#c9503f'))]; K.add(mb,'Mrożonki')
    lg=f'lodowka{R.randint(0,10**8)}'
    def balkon(p):
        for z in(1.02,1.34,1.72,2.05): p.box(x0+.07,.0,z,x1-.07,.085,z+.008,ice); p.box(x0+.07,.078,z,x1-.07,.086,z+.07,sg); p.box(x0+.07,.0,z,x0+.076,.085,z+.07,sg); p.box(x1-.076,.0,z,x1-.07,.085,z+.07,sg)
        for k,(x,c,h) in enumerate(((x0+.13,'#7d1f1a',.19),(x0+.21,'#d9a72e',.17),(x0+.30,'#e8e4da',.2),(x1-.14,'#4b7a3a',.18))): p.cyl(x,.045,1.03,1.03+h,.028,plain('Butelka '+c,c,.25),16); p.cyl(x,.045,1.03+h,1.06+h,.012,g['bialy'],12)
    cdoor(K,S,x0,x1,.795,2.40,kw,'R','Drzwi lodówki','lodówkę',kat=112,extra=balkon,light=lg); cdoor(K,S,x0,x1,.10,.795,kw,'R','Drzwi zamrażarki','zamrażarkę',kat=112)
    l=K.light('POINT','Światło lodówki',(xm,.12,2.25),3,color=(.93,.97,1),size=.05); l['grupa']=lg; l['start']=0
    # SŁUPEK: szuflada, piekarnik, mikrofala, 2 uchylne
    x0,x1=L(b,e); xm=(x0+x1)/2; mb=MB(); carcass(mb,x0,x1,0,2.40,d,wh,shelves=(.602,1.212,1.602,1.982)); cav=plain('Wnętrze piekarnika','#15161a',.35,coat=.4)
    for z0,z1,dd in((.66,1.10,.46),(1.25,1.57,.40)):
        q0,q1=x0+.06,x1-.06; mb.box(x0+.02,0,z0-.035,x1-.02,.012,z0,g['inox']); mb.box(x0+.02,0,z1,x1-.02,.012,z1+.035,g['inox']); mb.box(x0+.02,0,z0,q0,.012,z1,g['inox']); mb.box(q1,0,z0,x1-.02,.012,z1,g['inox'])
        mb.box(q0-.012,.0,z0,q0,dd,z1,cav); mb.box(q1,.0,z0,q1+.012,dd,z1,cav); mb.box(q0,dd-.012,z0,q1,dd,z1,cav); mb.box(q0-.012,0,z0-.012,q1+.012,dd,z0,cav); mb.box(q0-.012,0,z1,q1+.012,dd,z1+.012,cav)
    for z in(.78,.92):
        for k in range(13): mb.rod((x0+.08+k*(x1-x0-.16)/12,.03,z),(x0+.08+k*(x1-x0-.16)/12,.42,z),.0022,g['inox'],6)
        mb.rod((x0+.06,.03,z),(x1-.06,.03,z),.003,g['inox']); mb.rod((x0+.06,.42,z),(x1-.06,.42,z),.003,g['inox'])
    mb.lathe([(0,0),(.13,0),(.135,.006),(0,.008)],g['szk'],40,(xm,.20,1.258)); K.add(mb,'Słupek – korpus'); K.put('carrot_cake',(xm,.22,.783),0,1.1); mb=MB(); polka_talerze(mb,x0+.02,x1-.02,.28,1.622); sloiki(mb,x0+.03,x1-.03,.30,2.002); K.add(mb,'Zastawa')
    pk=f'piekarnik{R.randint(0,10**8)}'
    def szklane(z0,z1,bot,naz,nm,gr):
        h=('B' if bot else 'L'); pv=((x0+x1)/2,-.004,z0) if bot else (x0,-.004,z0); p=K.part(nm,pv,'zawias',os=(1.,0.,0.) if bot else (0.,0.,1.),kat=88. if bot else -105.,nazwa=naz,czas=.7,**({'swiatlo':gr} if gr else {}))
        f=.055; gm=glass('Szkło piekarnika',(.16,.17,.18),1.8,0); p.box(x0+.003,-.02,z0,x1-.003,-.001,z0+f,g['czszk']); p.box(x0+.003,-.02,z1-.10,x1-.003,-.001,z1,g['czszk']); p.box(x0+.003,-.02,z0+f,x0+f,-.001,z1-.10,g['czszk']); p.box(x1-f,-.02,z0+f,x1-.003,-.001,z1-.10,g['czszk']); p.raw([(x0+f,-.018,z0+f),(x1-f,-.018,z0+f),(x1-f,-.018,z1-.10),(x0+f,-.018,z1-.10)],range(4),[4],[(0,0)]*4,gm)
        p.rod((x0+.06,-.06,z1-.115),(x1-.06,-.06,z1-.115),.008,g['inox'],12)
        for x in(x0+.08,x1-.08): p.rod((x,-.02,z1-.115),(x,-.06,z1-.115),.006,g['inox'],8)
        p.box(xm-.05,-.0215,z1-.058,xm+.05,-.0195,z1-.03,emission('Zegar piekarnika',(.75,.9,1),1.2),c=.0002); return K.done(p)
    szklane(.624,1.208,True,'piekarnik','Drzwi piekarnika',pk); szklane(1.222,1.598,False,'mikrofalówkę','Drzwi mikrofalówki',pk)
    l=K.light('POINT','Światło piekarnika',(xm,.10,1.06),2.5,size=.03); l['grupa']=pk; l['start']=0
    drawer(K,S,x0,x1,.10,.62,d-.04,kw,'Szuflada na garnki',fill=garnki); cdoor(K,S,x0,x1,1.60,2.00,kw,'T','Klapa górna',kat=92); cdoor(K,S,x0,x1,2.00,2.40,kw,'T','Klapa górna 2',kat=92)
    # DOLNA ZABUDOWA
    mb=MB(); met=g[S['met']] if S['met']=='mosiadz' else dk; X0l,X1l=-c1,-c0; mb.box(X0l,.04,0,-X0-.018,.05,.10,dk)
    for i in range(n): a_,b_=L(c0+i*w,c0+(i+1)*w); carcass(mb,a_,b_,.10,.86,d,wh,shelves=(.48,) if i in(0,3) else ())
    mb.box(X0l,.005,.847,X1l,.018,.875,met); mb.box(X0l,-.02,.875,X1l,d+.02,.90,tp,c=.002); mb.box(X0l,d+.006,.90,X1l,d+.02,1.47,tp,c=.001)
    for i,z in((0,.118),(0,.50),(3,.118),(3,.50)): a_,b_=L(c0+i*w,c0+(i+1)*w); (garnki if z<.3 else (lambda p,q0,q1,zz,dd:polka_talerze(p,q0,q1,.28,zz)))(mb,a_+.02,b_-.02,z,d)
    K.add(mb,'Szafki dolne – korpus i blat')
    for i in range(n):
        a_,b_=L(c0+i*w,c0+(i+1)*w)
        if i in(0,3): cdoor(K,S,a_,b_,.10,.845,kf,'L' if i==3 else 'R','Szafka dolna')
        else: drawer(K,S,a_,b_,.62,.845,d-.03,kf,'Szuflada na sztućce',fill=sztucce); drawer(K,S,a_,b_,.36,.62,d-.03,kf,'Szuflada środkowa',fill=garnki); drawer(K,S,a_,b_,.10,.36,d-.03,kf,'Szuflada dolna',fill=garnki)
    # PŁYTA: pola grzejne jako osobne, świecące elementy
    hx=-(c0+w*2); mb=MB(); mb.box(hx-.30,.02,.8995,hx+.30,.53,.905,g['czszk'],c=.002); K.add(mb,'Płyta indukcyjna'); gl=plain('Pole grzejne','#2a0a06',.25,emit=0.0,ecol=(1,.12,.03))
    for k,(px,py,r) in enumerate(((hx+.15,.40,.085),(hx-.15,.40,.10),(hx+.15,.17,.10),(hx-.15,.17,.075))): p=K.part(f'Pole grzejne {k+1}',(px,py,.9052),'pole',nazwa='palnik'); p.lathe([(r+.0025,0),(r,0)],plain('Nadruk płyty','#4a4b4d',.3),48,(px,py,.90535)); p.lathe([(r-.004,0),(0,0)],gl,48,(px,py,.90530)); K.done(p)
    # GÓRNA ZABUDOWA
    mb=MB()
    for i in range(n): a_,b_=L(c0+i*w,c0+(i+1)*w); carcass(mb,a_,b_,1.47,2.40,.34,wh,shelves=(1.78,2.09),y0=.26); [(polka_talerze if (i+k)%2 else sloiki)(mb,a_+.02,b_-.02,.45,z) for k,z in enumerate((1.488,1.798,2.108))]
    mb.box(hx-.27,.27,1.452,hx+.27,.55,1.47,g['inox']); mb.box(X0l+.02,.285,1.462,hx-.3,.30,1.469,g['led'],c=.0005); mb.box(hx+.3,.285,1.462,X1l-.02,.30,1.469,g['led'],c=.0005); K.add(mb,'Szafki górne – korpus'); U=K.grp('Szafki górne',(0,.26,0))
    for i in range(n): a_,b_=L(c0+i*w,c0+(i+1)*w); cdoor(U,S,a_,b_,1.455,2.397,kf if i else kw,'L' if i%2 else 'R','Szafka górna',hnd=False)
    K.light('AREA','Podświetlenie blatu',((X0l+X1l)/2,.32,1.445),7,size=w*3.6,sizey=.03)
    # WYSPA
    I=rm.grp('Wyspa',(0,7.42,0)); mb=MB(); ix0,ix1=4.02,6.38; iy1=.78; w3=(ix1-ix0-.03)/3
    for i in range(3): carcass(mb,ix0+.03+i*w3,ix0+.03+(i+1)*w3,.10,.86,.56,wh,shelves=(.46,) if i==2 else (),y0=.02)
    mb.box(ix0+.06,.06,0,ix1,.07,.10,dk); mb.box(ix0+.04,.575,0,ix1,.585,.872,dk); mb.box(ix0,-.01,0,ix0+.03,iy1,.875,tp,c=.002,grain=2); mb.box(ix0,-.01,.872,ix1,iy1,.902,tp,c=.002); nl=int((ix1-ix0-.03)/.042)
    for i in range(nl): x=ix0+.03+(i+.5)*(ix1-ix0-.03)/nl; mb.box(x-.013,.585,.0,x+.013,.605,.872,kw,c=.002,grain=2)
    sx=5.05; sy=.30; sk=plain('Granit czarny','#1d1e1f',.6,bump=.2,bscale=500); mb.box(sx-.29,sy-.20,.9015,sx+.29,sy-.18,.908,sk); mb.box(sx-.29,sy+.18,.9015,sx+.29,sy+.20,.908,sk); mb.box(sx-.29,sy-.18,.9015,sx-.27,sy+.18,.908,sk); mb.box(sx+.27,sy-.18,.9015,sx+.29,sy+.18,.908,sk); mb.box(sx-.27,sy-.18,.902,sx+.27,sy+.18,.9035,plain('Wnętrze zlewu','#0b0b0c',.5)); mb.cyl(sx,sy,.903,.907,.045,g['inox'])
    m=g[S['met']]; kr=f'kran{R.randint(0,10**8)}'; fx,fy=sx,sy+.235; mb.cyl(fx,fy,.902,.914,.026,m,20); mb.tube([(fx,fy,.902),(fx,fy,1.157)]+[(fx,fy-.10+math.cos(t)*.10,1.157+math.sin(t)*.10) for t in np.linspace(0,pi*.93,12)],.011,m,14); dzwignia(I,(fx,fy,.99),(fx+.012,fy,.99),(fx+.075,fy,1.0),.006,m,kr); strumien(I,(fx,fy-.198,1.17),(fx,fy-.198,.906),.006,kr)
    mb.cyl(sx+.16,sy+.24,.902,1.03,.022,m); mb.rod((sx+.16,sy+.24,1.03),(sx+.16,sy+.24,1.07),.005,m); mb.rod((sx+.16,sy+.24,1.07),(sx+.16,sy+.17,1.07),.005,m)
    # zmywarka: kosze
    dx0,dx1=ix0+.03+w3*2,ix0+.03+w3*3
    I.add(mb,'Wyspa – korpus i blat'); mb=MB(); polka_talerze(mb,ix0+.03+.02,ix0+.03+w3-.02,.28,.118); K2=I
    for k,c in enumerate(('#d8b32a','#2f6fb0','#3f8a4a')): mb.rbox(ix0+.03+w3+.13+k*.24,.28,.118,.20,.36,.38,.02,plain('Kosz '+c,c,.45))
    sloiki(mb,dx0+.03,dx1-.03,.30,.478); I.add(mb,'Wyspa – zawartość'); IF=I
    cdoor(IF,S,ix0+.03,ix0+.03+w3,.10,.845,kf,'L','Szafka w wyspie'); drawer(IF,S,ix0+.03+w3,ix0+.03+2*w3,.10,.845,.50,kf,'Segregacja śmieci',naz='kosz na śmieci',fill=lambda p,a,b,z,dd:[p.rbox(a+(b-a)*(k+.5)/3,.24,z,(b-a)/3.3,.40,.40,.02,plain('Kosz '+c,c,.45)) for k,c in enumerate(('#d8b32a','#2f6fb0','#3f8a4a'))]); cdoor(IF,S,dx0,dx1,.10,.845,kf,'R','Szafka w wyspie 2')
    for i,x in enumerate((4.50,5.15,5.80)): chair(rm,'Hoker',(x,8.40,0),pi+R.uniform(-.12,.12) if i!=1 else pi-.35,S,h=.66,bar=True)
    for x in(4.62,5.30,5.98): pendant(rm,(x,7.85,2.68),1.02 if S['n']!='loft' else 1.05,S,'dome' if S['n'] in('loft','skandynawski') else 'globe',7,'Lampa nad wyspą')
    # drobiazgi na blacie (do podnoszenia)
    zt=.902; y0=5.8; iy0=7.42; hxw=-hx; RZ=lambda m_:dict(typ='rekwizyt',masa=m_)
    rm.put('wooden_cutting_board',(c0+.28,y0+.045,zt+.13),0,1,rx=math.radians(80),pr=RZ(.8)); rm.put('pot_enamel_01',(hxw-.15,y0+.43,.906),.4,pr=RZ(1.2)); rm.put('tea_set_01',(ix0+.45,iy0+.50,zt),.3,1,part=['tea_set_01_teapot_01'],center=True,pr=RZ(.6)); rm.put('tea_set_01',(ix0+.66,iy0+.60,zt),.3,1,part=['tea_set_01_cup_small_01'],center=True,pr=RZ(.2))
    for p_,x in(('wine_bottles_01_bordeaux',.16),('wine_bottles_01_alsace',.27)): rm.put('wine_bottles_01',(c1-x,y0+.12,zt),0,1,p_,True,pr=RZ(1.1))
    rm.put('potted_plant_04',(c1-.14,y0+.38,zt),.5,1.0,pr=RZ(1)); bx,by=5.95,iy0+.36; rm.put('wooden_bowl_02',(bx,by,zt),0,2.3)
    for (dx,dy,dz,a_) in((-.05,.02,.06,'food_apple_01'),(.045,.045,.06,'food_apple_01'),(.02,-.05,.065,'food_lime_01'),(-.04,-.05,.10,'lemon'),(.05,-.01,.115,'lemon')): rm.put(a_,(bx+dx,by+dy,zt+dz),R.uniform(0,6),.9,ry=.5,pr=RZ(.15))
    rm.put('bananas',(bx-.01,by,zt+.13),1,1,'bananas_bunch',True,pr=RZ(.5)); ex=c0+.77; mb=MB(); mb.rbox(ex,y0+.20,zt,.22,.32,.05,.01,g['czarny']); mb.rbox(ex,y0+.12,zt+.05,.22,.16,.24,.012,g['inox']); mb.rbox(ex,y0+.20,zt+.25,.22,.32,.09,.012,g['czarny']); mb.cyl(ex,y0+.27,zt+.20,zt+.255,.028,g['inox']); mb.cyl(ex,y0+.28,zt+.05,zt+.058,.06,g['inox'])
    for i,(h,c) in enumerate(((.19,'#d9c9a8'),(.15,'#8a5a38'),(.12,'#e8e2d4'))): x=c1-.45-i*.11; mb.lathe([(.043,0),(.045,.006),(.045,h),(.040,h+.004)],g['szk'],28,(x,y0+.12,zt)); mb.cyl(x,y0+.12,zt+.004,zt+h*.75,.041,plain('Sypkie '+c,c,.9,bump=.6,bscale=300),24); mb.cyl(x,y0+.12,zt+h,zt+h+.02,.044,kw,28)
    vase(mb,ix0+.20,iy0+.52,zt,.26,.085,g['cerm'],1); branches(mb,ix0+.20,iy0+.52,zt+.2,7,.50,plain('Gałązki','#6b5a45',.8),leafmat('Eukaliptus',color='#7f9484',transl=.25)); mb.lathe([(0,0),(.11,.0),(.135,.012),(.133,.015),(.105,.006),(0,.005)],g['cer'],40,(ix0+.83,iy0+.53,zt)); rm.add(mb,'Drobiazgi kuchenne')
    rm.put('croissant',(ix0+.78,iy0+.55,zt+.012),.6,1.0,pr=RZ(.1)); rm.put('croissant',(ix0+.88,iy0+.50,zt+.012),2.2,.95,pr=RZ(.1))
    wlacznik(rm,(1.43,5.8,1.16),'+y',lokal,'światło w kuchni')
