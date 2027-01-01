from furn import *
from shell import Z1,C1,Z2,C2
L1=Z1;L2=Z2
def rooms(c):
    w=MB('Sciany_dzialowe_parter',c); fw='farba_biala'
    F=lambda y: W('front',y); Lx=lambda x: W('left',x)
    # parter: hol/garaż (x=-4.0..-3.72)
    wall(w,Lx(-4.0),.48,6.72,L1-.02,C1,0,.28,[openings(4.6,5.45,L1)],fw)
    wall(w,F(6.60),-3.72,-.12,L1-.02,C1,0,.12,[],fw)
    wall(w,Lx(-5.57),1.40,3.20,L1-.02,C1,0,.12,[openings(2.2,3.0,L1)],'farba_granat','farba_biala','farba_biala')
    wall(w,F(3.20),-7.0,-5.45,L1-.02,C1,0,.12,[],'farba_granat','farba_biala','farba_biala'); w.done()
    u=MB('Sciany_dzialowe_pietro',c)
    wall(u,F(3.20),-7.0,-3.88,L2-.02,C2,0,.12,[openings(-4.85,-4.0,L2)],'farba_glina','farba_biala','farba_biala')
    wall(u,Lx(-3.88),.40,6.42,L2-.02,C2,0,.12,[openings(3.45,4.3,L2)],fw)
    wall(u,F(4.40),-3.76,-.12,L2-.02,C2,0,.12,[],'farba_granat','farba_biala','farba_biala')
    wall(u,F(6.30),-3.76,-.12,L2-.02,C2,0,.12,[openings(-2.6,-1.75,L2)],fw)
    wall(u,F(7.50),-7.0,-.12,L2-.02,C2,0,.12,[openings(-4.6,-3.75,L2),openings(-2.6,-1.75,L2)],fw)
    wall(u,Lx(-3.02),7.62,12.0,L2-.02,C2,0,.12,[],'farba_szalwia','farba_biala','farba_biala'); u.done()
    # drzwi
    idoor(c,Lx(-4.0),4.6,5.45,L1,0,.28,'garaz'); idoor(c,Lx(-5.57),2.2,3.0,L1,0,.12,'wc',ang=1.1,hinge='s0')
    idoor(c,F(3.20),-4.85,-4.0,L2,0,.12,'pokoj_dziecka',ang=-1.35); idoor(c,Lx(-3.88),3.45,4.3,L2,0,.12,'gabinet',ang=1.45,hinge='s1')
    idoor(c,F(6.30),-2.6,-1.75,L2,0,.12,'garderoba',ang=-1.4); idoor(c,F(7.50),-4.6,-3.75,L2,0,.12,'sypialnia',ang=-1.5,hinge='s1' ) if False else idoor(c,F(7.50),-4.6,-3.75,L2,0,.12,'sypialnia',ang=1.5); idoor(c,F(7.50),-2.6,-1.75,L2,0,.12,'lazienka',ang=1.45)
    # sufity parteru (podwieszony cienki) i podłogi
    fl=MB('Podlogi',c); t=.015
    fl.box(-7.0,-.12,6.60,12.0,L1-t,L1,'podloga_jodelka'); fl.box(-5.45,-4.0,3.20,6.60,L1-t,L1,'podloga_jodelka'); fl.box(-7.0,-5.45,4.2,6.60,L1-t,L1,'podloga_jodelka')
    fl.box(-5.57,-4.0,1.40,3.20,L1-t,L1,'gres'); fl.box(-7.0,-5.57,1.40,3.20,L1-t,L1,'gres_ciemny'); fl.box(-3.72,-.12,.48,6.60,L1-t,L1-.005,'posadzka_garaz')
    fl.box(-7.0,-3.88,.40,3.32,L2-t,L2,'podloga_dab'); fl.box(-3.88,-.12,.40,6.38,L2-t,L2,'podloga_dab'); fl.box(-5.05,-3.88,3.32,6.38,L2-t,L2,'podloga_dab'); fl.box(-7.0,-.12,6.38,7.56,L2-t,L2,'podloga_dab'); fl.box(-7.0,-2.96,7.56,12.0,L2-t,L2,'podloga_dab'); fl.box(-2.96,-.12,7.56,12.0,L2-t,L2,'gres'); fl.done()
    sk=MB('Listwy',c)
    skirt(sk,-7.0,-.12,6.72,12.0,L1,[('y1',-6.4,-3.4),('y0',-7.1,-4.0),('x0',7.6,11.45),('x1',6.7,12),('y1',-2.9,0),('y0',-2.6,0)]); skirt(sk,-5.45,-4.0,1.40,3.2,L1,[('y0',-5.2,-4.0),('x0',2.15,3.05),('y1',-5.6,-3.9)]); skirt(sk,-5.45,-4.0,3.2,6.6,L1,[('x0',3.3,6.7),('x1',4.55,5.5),('y0',-5.5,-3.9),('y1',-5.5,-3.9)])
    skirt(sk,-7.0,-3.88,.4,3.2,L2,[('y1',-4.9,-3.95)]); skirt(sk,-3.76,-.12,.4,4.4,L2,[('x0',3.4,4.35)]); skirt(sk,-3.76,-.12,4.52,6.3,L2,[('y1',-2.65,-1.7)]); skirt(sk,-7.0,-.12,6.42,7.5,L2,[('y1',-4.65,-3.7),('y1',-2.65,-1.7),('y0',-7.1,-3.88),('y0',-2.65,-1.7)]); skirt(sk,-7.0,-3.02,7.62,12.0,L2,[('y0',-4.65,-3.7),('y1',-6.2,-4.0)]); sk.done()
def stairs(c):
    mb=MB('Schody',c); r=3.0/17; g=.27; th=.045
    for i in range(7):  # bieg 1: od y=6.11 do 4.22
        y=6.11-i*g; z=L1+(i+1)*r; mb.box(-6.0,-5.1,y-g-.03,y+.0,z-th,z,'dab',.005); mb.box(-5.99,-5.11,y-.03,y-.012,z-r,z-th,'lakier_bialy')
    mb.box(-5.99,-5.11,4.19,4.208,L1+7*r,L1+8*r-th,'lakier_bialy')
    zl=L1+8*r; mb.box(-7.0,-5.1,3.32,4.25,zl-th,zl,'dab',.005); mb.box(-6.98,-5.11,3.33,4.2,zl-.20,zl-th,'farba_biala')
    for i in range(8):
        y=4.22+i*g; z=zl+(i+1)*r; mb.box(-7.0,-6.1,y-.03,y+g+.0,z-th,z,'dab',.005); mb.box(-6.99,-6.11,y+.0,y+.018,z-r,z-th,'lakier_bialy')
    mb.box(-6.99,-6.11,6.36,6.38,L2-r,L2-.02,'lakier_bialy')
    # płyty biegów
    a=math.atan2(r,g); ln=7*g/math.cos(a)+.2
    mb.box(-5.99,-5.11,-ln/2,ln/2,-.16,-.04,'farba_biala',xf=T(0,6.11-3.5*g,L1+4*r-.05,rx=-a)); mb.box(-6.99,-6.11,-ln/2-.1,ln/2+.1,-.16,-.04,'farba_biala',xf=T(0,4.22+4*g,zl+4.5*r-.05,rx=a))
    mb.box(-6.1,-6.0,4.22,6.11,L1,L1+.0+.9,'farba_biala'); mb.done()
    # lamele pełnej wysokości między korytarzem a schodami
    mb=MB('Lamele_schody',c)
    for i in range(27): y=3.40+i*.103; mb.box(-5.075,-5.03,y,y+.035,L1,C1,'dab_ciemny',.003)
    mb.box(-5.09,-5.015,3.33,6.12,L1,L1+.03,'dab_ciemny',.003); mb.done()
    mb=MB('Balustrada_pietro',c); gl=MB('Balustrada_szklo',c)
    gl.box(-5.055,-5.043,3.36,6.36,L2-.10,L2+1.02,'szklo'); gl.box(-6.02,-5.07,6.385,6.397,L2-.10,L2+1.02,'szklo')
    mb.box(-5.07,-5.03,3.33,6.41,L2+1.02,L2+1.05,'dab_ciemny',.004); mb.box(-6.04,-5.0705,6.37,6.41,L2+1.02,L2+1.05,'dab_ciemny',.004)
    for y in (3.7,4.6,5.5,6.1): mb.cyl((-5.03,y,L2-.05),(-5.07,y,L2-.05),.018,mat='stal',seg=14)
    mb.tube([(-6.05,6.15,L1+1.05),(-6.05,4.30,L1+1.05+7*r),(-6.05,4.22,L1+1.05+7.4*r)],.018,'dab_ciemny',12)
    mb.tube([(-6.93,4.30,zl+1.05),(-6.93,6.36,L2+1.0)],.018,'dab_ciemny',12); 
    for y,z in ((4.5,zl+1.12),(6.1,L2+.9)): mb.cyl((-7.0,y,z-.02),(-6.93,y,z-.02),.007,mat='czarny_metal',seg=8)
    mb.done(); gl.done()
def panel(w,mb,s0,s1,z0,z1,d,mat,gap=.002,t=.019,bev=.0018): w.box(mb,s0+gap,s1-gap,d,d+t,z0+gap,z1-gap,mat,bev)
def kitchen(c):
    R=W('right',-.12);B=W('back',12.0);G=W('front',6.72); fb,fz,cz='front_kuchnia','front_zielony','czarny_dab'; D=.58; pl=L1+.10; ct=L1+.86; top=ct+.04
    mb=MB('Kuchnia_zabudowa',c)
    # wysoka zabudowa (ściana garażu): spiżarnia | piekarnik | lodówka
    G.box(mb,-2.60,-.12,0,D,pl,C1-.02,'czarny'); G.box(mb,-2.58,-.14,0,D-.05,L1,pl,'czarny')
    for a,b in ((-2.60,-1.98),(-1.36,-.74)):
        panel(G,mb,a,b,pl,L1+1.35,D,cz); panel(G,mb,a,b,L1+1.35,L1+2.25,D,cz); panel(G,mb,a,b,L1+2.25,C1-.02,D,cz); s=b-.05
        for z0,z1 in ((L1+.75,L1+1.30),(L1+1.40,L1+1.95)): mb.cyl(G.pt(s,D+.05,z0),G.pt(s,D+.05,z1),.006,mat='mosiadz',seg=12); [mb.cyl(G.pt(s,D+.015,z),G.pt(s,D+.05,z),.005,mat='mosiadz',seg=8) for z in (z0+.04,z1-.04)]
    a,b=-1.98,-1.36; panel(G,mb,a,b,pl,L1+.42,D,cz); panel(G,mb,a,b,L1+.42,L1+.72,D,cz); panel(G,mb,a,b,L1+1.78,L1+2.25,D,cz); panel(G,mb,a,b,L1+2.25,C1-.02,D,cz)
    for z0,z1,nm in ((L1+.72,L1+1.32,'o'),(L1+1.32,L1+1.78,'m')):
        G.box(mb,a+.004,b-.004,D,D+.022,z0+.003,z1-.003,'plastik_czarny',.003); G.box(mb,a+.05,b-.05,D+.022,D+.024,z0+.07,z1-.13,'ekran'); mb.cyl(G.pt(a+.06,D+.055,z1-.10),G.pt(b-.06,D+.055,z1-.10),.008,mat='stal',seg=12); [mb.cyl(G.pt(s,D+.02,z1-.10),G.pt(s,D+.055,z1-.10),.006,mat='stal',seg=8) for s in (a+.09,b-.09)]
        G.box(mb,(a+b)/2-.05,(a+b)/2+.05,D+.0222,D+.0235,z1-.055,z1-.025,'ekran'); [mb.cyl(G.pt((a+b)/2+q,D+.02,z1-.04),G.pt((a+b)/2+q,D+.036,z1-.04),.014,mat='stal',seg=16) for q in (-.17,.17)]
    panel(G,mb,-.74,-.12,pl,C1-.02,D,cz)
    # ciąg przy ścianie wspólnej
    y0=7.33; R.box(mb,y0,12.0,0,D-.02,pl,ct,'czarny'); R.box(mb,y0,12.0,0,D-.06,L1,pl,'czarny')
    segs=[(7.36,7.96,'s'),(7.96,8.56,'d'),(8.56,9.46,'s'),(9.46,10.06,'d'),(10.06,10.66,'d'),(10.66,11.38,'d')]
    for a,b,k in segs:
        if k=='d': panel(R,mb,a,b,pl,ct-.03,D-.02,fb)
        else: [panel(R,mb,a,b,z0,z1,D-.02,fb) for z0,z1 in ((pl,pl+.29),(pl+.31,pl+.52),(pl+.54,ct-.03))]
    # ciąg pod oknem
    B.box(mb,-2.679,-.12,0,D-.02,pl,ct,'czarny'); B.box(mb,-2.68,-.12,0,D-.06,L1,pl,'czarny')
    for a,b in ((-2.68,-2.08),(-2.08,-1.34),(-1.34,-.74)): panel(B,mb,a,b,pl,ct-.03,D-.02,fb)
    B.box(mb,-2.70,-2.68,0,D,L1,ct,fb,.002)
    # blaty z otworem na zlew
    sx0,sx1=-2.0,-1.45; R.box(mb,7.33,12.0,0,D+.02,ct,top,'marmur',.003)
    B.box(mb,-2.72,sx0,0,D+.02,ct,top,'marmur',.003); B.box(mb,sx1,-.72,0,D+.02,ct,top,'marmur',.003); B.box(mb,sx0,sx1,0,.10,ct,top,'marmur',.003); B.box(mb,sx0,sx1,.49,D+.02,ct,top,'marmur',.003)
    for q in ((sx0,sx0+.004,.10,.49,ct-.19,ct+.002),(sx1-.004,sx1,.10,.49,ct-.19,ct+.002),(sx0,sx1,.10,.104,ct-.19,ct+.002),(sx0,sx1,.486,.49,ct-.19,ct+.002),(sx0,sx1,.10,.49,ct-.194,ct-.19)): B.box(mb,*q,'stal')
    mb.cyl(B.pt(-1.72,.29,ct-.19),B.pt(-1.72,.29,ct-.186),.045,mat='chrom',seg=24); p=B.pt(-1.72,.055,top); faucet(mb,*p,-h2,mat='mosiadz',h=.30,r=.19)
    # wiszące + półka dębowa + okap
    zu,zt=L1+1.45,L1+2.25
    for a,b in ((7.36,7.96),(7.96,8.60),(9.42,10.06),(10.06,10.70)): R.box(mb,a,b,0,.33,zu,zt,fb); panel(R,mb,a,b,zu,zt,.33,fb)
    R.box(mb,8.60,9.42,0,.33,zu+.10,zt,fb); panel(R,mb,8.60,9.42,zu+.10,zt,.33,fb); R.box(mb,8.66,9.36,.04,.31,zu+.085,zu+.10,'stal',.003)
    R.box(mb,7.36,10.70,0,.35,zt,C1,'front_kuchnia'); R.box(mb,10.78,11.9,0,.22,L1+1.42,L1+1.455,'dab',.004); R.box(mb,10.78,11.9,0,.22,L1+1.82,L1+1.855,'dab',.004)
    R.box(mb,7.38,8.58,.05,.065,zu-.008,zu,'swiatlo_led'); R.box(mb,9.44,10.68,.05,.065,zu-.008,zu,'swiatlo_led')
    # kafle nad blatem
    R.box(mb,7.33,12.0,0,.009,top,zu+.13,'kafle_biale'); B.box(mb,-.70,-.12,0,.009,top,L1+2.3,'kafle_biale')
    # płyta indukcyjna
    R.box(mb,8.72,9.30,.05,.55,top,top+.006,'ekran',.002)
    for a,d,r in ((8.87,.17,.085),(9.15,.17,.07),(8.87,.42,.07),(9.15,.42,.10)):
        q=R.pt(a,d,top+.0064); mb.lathe([(r,0),(r+.0015,0.0002),(r+.003,0)],'papier',40,xf=T(*q))
    mb.done()
    # wyspa
    mb=MB('Wyspa',c); x0,x1,y0,y1=-2.42,-1.72,8.75,10.65
    mb.box(x0+.28,x1-.02,y0+.05,y1-.05,pl,ct,'czarny'); mb.box(x0+.30,x1-.07,y0+.05,y1-.05,L1,pl,'czarny')
    for i in range(3): a=y0+.045+i*.603; I=W('right',x1); panel(W('left',0),mb,a,a+.60,pl,pl+.36,x1-.021,fz); panel(W('left',0),mb,a,a+.60,pl+.38,ct-.03,x1-.021,fz)
    for i in range(int(1.8/.05)): a=y0+.05+i*.05; mb.box(x0+.262,x0+.281,a+.004,a+.046,L1+.02,ct,fz,.006)
    mb.box(x0,x1+.02,y0,y1,ct,top,'marmur',.003); mb.box(x0,x1+.02,y0,y0+.04,L1,ct,'marmur',.003); mb.box(x0,x1+.02,y1-.04,y1,L1,ct,'marmur',.003); mb.done()
    for i,y in enumerate((9.10,9.70,10.30)):
        mb=MB(f'Hoker_{i+1}',c); X=T(-2.66,y,L1,rz=RNG.uniform(-.12,.12)); mb.cushion(0,0,.66,.38,.38,.065,'len_szary',r=.032,puff=.012,xf=X); mb.cushion(-.185,0,.80,.035,.36,.16,'len_szary',r=.017,puff=.01,xf=X)
        for sx in (-1,1):
            for sy in (-1,1): mb.tube([(sx*.13,sy*.13,.63),(sx*.185,sy*.185,0)],.011,'czarny_metal',10,xf=X)
        q=.167; mb.tube([(-q,-q,.2),(q,-q,.2),(q,q,.2),(-q,q,.2),(-q,-q,.2)],.007,'czarny_metal',8,xf=X); mb.done()
    # drobiazgi
    mb=MB('AGD_blat',c); k=R.pt(8.2,.28,top)
    mb.lathe([(.085,0),(.088,.01),(.08,.10),(.062,.17),(.055,.185),(.05,.19),(.012,.197),(.014,.215),(.0,.22)],'czarny_metal',36,xf=T(*k)); mb.tube([(k[0]-.05,k[1]+.07,k[2]+.06),(k[0]-.06,k[1]+.13,k[2]+.11),(k[0]-.06,k[1]+.16,k[2]+.19)],[.016,.011,.008],'czarny_metal',12); mb.tube([(k[0],k[1]-.055,k[2]+.17),(k[0],k[1]-.12,k[2]+.17),(k[0],k[1]-.13,k[2]+.08),(k[0],k[1]-.085,k[2]+.03)],.009,'dab',10)
    e=R.pt(7.68,.27,top); mb.box(e[0]-.15,e[0]+.15,e[1]-.12,e[1]+.12,e[2],e[2]+.05,'stal',.01); mb.box(e[0]-.02,e[0]+.15,e[1]-.12,e[1]+.12,e[2]+.05,e[2]+.36,'stal',.012); mb.box(e[0]-.14,e[0]+.15,e[1]-.12,e[1]+.12,e[2]+.27,e[2]+.38,'stal',.012); mb.cyl((e[0]-.08,e[1],e[2]+.27),(e[0]-.08,e[1],e[2]+.21),.03,mat='chrom',seg=24); mb.cyl((e[0]-.08,e[1],e[2]+.23),(e[0]-.22,e[1],e[2]+.225),.011,mat='czarny_dab',seg=12); mb.lathe([(.026,0),(.036,.05),(.034,.05),(.024,.004)],'ceramika',24,xf=T(e[0]-.08,e[1],e[2]+.05)); mb.cyl((e[0]-.142,e[1]+.06,e[2]+.32),(e[0]-.15,e[1]+.06,e[2]+.32),.018,mat='chrom',seg=20)
    u=R.pt(9.58,.16,top); mb.lathe([(.055,0),(.058,.004),(.055,.15),(.050,.15),(.052,.01)],'ceramika',32,xf=T(*u))
    for i in range(6): a=i*1.05; mb.tube([(u[0]+.02*math.cos(a),u[1]+.02*math.sin(a),u[2]+.02),(u[0]+.05*math.cos(a),u[1]+.05*math.sin(a),u[2]+.27+.02*(i%3))],.005,'dab' if i%2 else 'dab_ciemny',8); mb.cushion(u[0]+.054*math.cos(a),u[1]+.054*math.sin(a),u[2]+.30+.02*(i%3),.045,.012,.065,'dab' if i%2 else 'dab_ciemny',r=.006,puff=.002,n=6,noise=0)
    kk=R.pt(9.85,.15,top); mb.box(kk[0]-.06,kk[0]+.06,kk[1]-.05,kk[1]+.05,kk[2],kk[2]+.2,'dab_ciemny',.008); [mb.box(kk[0]-.045+i*.022,kk[0]-.030+i*.022,kk[1]-.012,kk[1]+.012,kk[2]+.2,kk[2]+.30,'plastik_czarny',.003) for i in range(5)]
    for i in range(6): q=R.pt(10.9+i*.10,.11,L1+1.455); mb.lathe([(.026,0),(.035,.04),(.040,.10),(.0385,.10),(.033,.04),(.022,.004)],'szklo',24,xf=T(*q))
    for i in range(5): q=R.pt(11.05,.11,L1+1.855+i*.014); mb.lathe([(.05,0),(.11,.012),(.11,.014),(.05,.004)],'ceramika',36,xf=T(*q))
    for i in range(4): q=R.pt(11.35,.11,L1+1.855+i*.035); mb.lathe([(.03,0),(.07,.045),(.068,.045),(.028,.004)],'ceramika',32,xf=T(*q))
    mb.cushion(*B.pt(-2.36,.595,L1+.60),.34,.02,.42,'recznik',r=.009,puff=.004,n=12); mb.cyl(B.pt(-2.58,.61,L1+.80),B.pt(-2.14,.61,L1+.80),.006,mat='mosiadz',seg=10)
    mb.lathe([(.035,0),(.036,.005),(.036,.13),(.02,.15),(.012,.17),(.012,.19)],'szklo_mleczne',24,xf=T(*B.pt(-1.38,.07,top))); mb.done()
    put('wooden_cutting_board',c,*R.pt(10.35,.06,top+.013),rz=-h2,rx=-1.40+h2*0,s=1) if False else put('wooden_cutting_board',c,*R.pt(10.30,.27,top),rz=h2+.1)
    put('croissant',c,0,0,0) if False else None
    put('lemon',c,*R.pt(10.34,.27,top+.05),sub=0,rx=1.4); put('pot_enamel_01',c,*R.pt(9.15,.42,top+.007),rz=.6)
    put('tea_set_01',c,*B.pt(-.95,.34,top),s=.62) if False else None
    for i in range(3): put('wine_bottles_01',c,*R.pt(11.62+i*.1,.13,L1+1.855),sub=i)
    put('ceramic_vase_02',c,*R.pt(11.72,.12,L1+1.455),s=.9)
    put('wooden_bowl_01',c,-2.05,9.25,top,rz=.5); 
    for dx,dy,dz,r in ((-.05,.02,.025,0),(.05,.03,.025,1),(.0,-.055,.025,2.2),(.0,.015,.085,.9)): put('food_apple_01',c,-2.05+dx,9.25+dy,top+dz,rz=r,rx=.2*r,s=.88)
    put('bananas',c,-2.08,10.28,top,rz=.7,sub=2,rx=0); put('ceramic_vase_04',c,-2.16,9.95,top,rz=.4)
    put('potted_plant_04',c,*B.pt(-.45,.28,top)); put('fern_02',c,-2.16,9.95,top+.30,s=.55,sub=0)
    for y in (9.2,10.2): put('modern_ceiling_lamp_01',c,-2.07,y,C1-.95); light(c,'Lampa_wyspa',-2.07,y,C1-.90,10,.16,'POINT')
    light(c,'LED_blat',-.19,7.98,zu-.02,5,.3); light(c,'LED_blat2',-.19,10.06,zu-.02,5,.3)
def living(c):
    Lw=W('left',-7.0);B=W('back',12.0);G=W('front',6.72)
    # ściana TV z lameli
    mb=MB('Lamele_TV',c); Lw.box(mb,9.02,11.46,0,.012,L1,C1,'czarny'); n=54
    for i in range(n): y=9.03+i*.045; Lw.box(mb,y,y+.027,.012,.034,L1,C1,'dab',.002)
    mb.done()
    mb=MB('Telewizor',c); yc=10.24; Lw.box(mb,yc-.725,yc+.725,.075,.105,L1+.92,L1+1.75,'plastik_czarny',.004); Lw.box(mb,yc-.718,yc+.718,.105,.1065,L1+.930,L1+1.743,'ekran'); Lw.box(mb,yc-.2,yc+.2,.03,.08,L1+1.2,L1+1.5,'czarny_metal'); mb.done()
    put('modern_wooden_cabinet',c,-6.70,10.24,L1,rz=h2)
    mb=MB('Soundbar_dekoracje',c); mb.cushion(-6.68,10.24,L1+.715,.09,.95,.06,'plastik_czarny',r=.02,puff=0,n=8,noise=0)
    books(mb,.22,.03,.2,xf=T(-6.72,9.35,L1+.685,rz=h2)); mb.box(-6.82,-6.62,9.28,9.55,L1+.685,L1+.71,'ksiazka4',.002); mb.box(-6.80,-6.63,9.30,9.53,L1+.71,L1+.732,'ksiazka1',.002); mb.done()
    put('ceramic_vase_01',c,-6.72,11.18,L1+.683,s=.95); put('ceramic_vase_03',c,-6.68,11.0,L1+.683,s=.7); put('standing_picture_frame_01',c,-6.72,9.42,L1+.733,rz=.25)
    # dywan
    mb=MB('Dywan_salon',c); P=np.array([[(x,y,L1+.016+.0015*math.sin(x*9)*math.cos(y*7)) for x in np.linspace(-6.35,-3.95,40)] for y in np.linspace(8.95,11.55,40)]); mb.grid(P,'dywan'); mb.box(-6.35,-3.95,8.95,11.55,L1+.001,L1+.014,'dywan',.004); mb.done()
    sofa(c,'Sofa',2.45,.98,'len_szary',T(-4.02,10.20,L1,rz=-h2),n=3)
    put('coffee_table_round_01',c,-5.35,10.2,L1+.016,rz=.3,s=.80)
    mb=MB('Stolik_dekoracje',c); z=L1+.016+.49*.8; mb.box(-5.50,-5.25,10.28,10.48,z,z+.022,'ksiazka3',.002,xf=None); mb.box(-5.48,-5.27,10.29,10.46,z+.022,z+.04,'ksiazka2',.002); mb.lathe([(.032,0),(.04,.05),(.041,.08),(.039,.08),(.037,.05),(.028,.004)],'ceramika',28,xf=T(-5.22,10.02,z)); mb.box(-5.42,-5.37,9.88,10.04,z,z+.016,'plastik_czarny',.004); mb.done()
    put('potted_plant_04',c,-5.50,10.08,z,s=.85)
    plant(c,'pachira_aquatica_01',-6.55,11.72,L1,7,s=1.0,pr=.2,ph=.36,pm='ceramika')
    # kącik czytelniczy
    put('steel_frame_shelves_01',c,-3.33,6.99,L1,rz=pi,s=.1)
    mb=MB('Ksiazki_salon',c)
    for i,(z,a,f) in enumerate(((.10,0,1),(.60,1,.7),(1.10,2,1),(1.60,3,.62))): books(mb,.94,.30,.22,xf=T(-3.80,7.0,L1+z+.015),fill=f,seed=11+i)
    mb.done(); put('ceramic_vase_02',c,-3.0,7.0,L1+.615,s=.8); put('ceramic_vase_01',c,-3.02,7.0,L1+1.615,s=.7)
    put('mid_century_lounge_chair',c,-3.62,8.05,L1,rz=-h2-.55)
    mb=MB('Lampa_podlogowa',c); X=T(-3.72,11.66,L1); mb.cyl((0,0,0),(0,0,.025),.15,mat='czarny_metal',seg=36,xf=X); mb.cyl((0,0,.02),(0,0,1.45),.011,mat='czarny_metal',seg=12,xf=X); mb.lathe([(.20,1.36),(.15,1.66),(.148,1.66),(.198,1.36)],'klosz',40,xf=X); mb.done(); light(c,'Lampa_podlogowa_swiatlo',-3.72,11.66,L1+1.5,18,.08,'POINT')
    # jadalnia
    mb=MB('Stol_jadalnia',c); x0,x1,y0,y1=-6.56,-5.70,6.98,8.56; z=L1+.75; n=5
    for i in range(n): a=x0+(x1-x0)/n*i; mb.box(a+.0008,a+(x1-x0)/n-.0008,y0,y1,z-.035,z,'dab',.0025)
    for y in (y0+.18,y1-.18):
        mb.box(x0+.10,x1-.10,y-.03,y+.03,z-.06,z-.035,'czarny_metal',.003)
        for x in (x0+.13,x1-.13): mb.box(x-.03,x+.03,y-.012,y+.012,L1,z-.06,'czarny_metal',.003)
        mb.box(x0+.10,x1-.10,y-.03,y+.03,L1,L1+.02,'czarny_metal',.003)
    mb.done()
    mb=MB('Lawa_jadalnia',c); mb.cushion(-6.80,7.77,L1+.44,.36,1.5,.09,'len_zielony',r=.04,puff=.012); mb.box(-6.96,-6.64,7.06,8.48,L1+.36,L1+.395,'dab',.004)
    for y in (7.2,8.34): mb.box(-6.94,-6.66,y-.02,y+.02,L1,L1+.36,'czarny_metal',.003)
    mb.done()
    for i,y in enumerate((7.30,7.78,8.26)): put('dining_chair_02',c,-5.42+.03*(i%2),y,L1,rz=-h2+RNG.uniform(-.1,.1))
    mb=MB('Nakrycia',c)
    for x,y in ((-6.40,7.35),(-6.40,8.15),(-5.87,7.35),(-5.87,7.78),(-5.87,8.20)):
        mb.lathe([(.06,0),(.13,.012),(.132,.015),(.062,.005),(0,.004)],'ceramika',40,xf=T(x,y,z)); mb.lathe([(.04,.0),(.09,.01),(.092,.013),(.04,.004),(0,.0035)],'ceramika',36,xf=T(x,y,z+.014))
        s=1 if x<-6.1 else -1; mb.lathe([(.033,0),(.034,.002),(.004,.008),(.0038,.09),(.03,.12),(.042,.16),(.034,.21),(.033,.21),(.040,.16),(.028,.122),(0,.1)],'szklo',28,xf=T(x+s*.15,y+.13,z))
        for q in (-.16,.16): mb.box(x-.09,x+.09,y+q-.006,y+q+.006,z,z+.003,'chrom',.001)
    mb.done(); put('ceramic_vase_04',c,-6.13,7.77,z,s=.95); put('periwinkle_plant',c,-6.13,7.77,z+.18,sub=0,s=.9); put('periwinkle_plant',c,-6.11,7.75,z+.16,sub=1,s=.9,rz=2)
    mb=MB('Lampa_jadalnia',c); 
    for y in (7.30,7.78,8.26): mb.lathe([(.014,.24),(.02,.235),(.05,.20),(.125,.05),(.135,.0),(.131,.0),(.12,.05),(.046,.19),(.0,.2)],'czarny_metal',40,xf=T(-6.13,y,L1+1.52)); mb.cyl((-6.13,y,L1+1.74),(-6.13,y,C1),.003,mat='czarny',seg=8); mb.lathe([(0,.0),(.03,.012),(.038,.035),(.03,.06),(.0,.08)],'swiatlo_cieple',20,xf=T(-6.13,y,L1+1.56)); light(c,'Lampa_stol',-6.13,y,L1+1.55,5,.04,'POINT')
    mb.box(-6.16,-6.10,7.15,8.41,C1-.03,C1,'czarny_metal',.004); mb.done()
    # zasłony
    rod(c,B,-6.75,-3.15,L1+2.52,.13); curtain(c,B,-6.74,-6.18,L1+.02,L1+2.50,.13,'len_jasny','Zaslona_salon_1'); curtain(c,B,-3.72,-3.18,L1+.02,L1+2.50,.13,'len_jasny','Zaslona_salon_2')
    frame(c,W('right',-4.0),5.95,L1+1.55,.0+.5,.7,'obraz2','Obraz_korytarz'); frame(c,W('left',-7.0),7.5-.15,L1+1.62,.42,.42,'obraz3','Obraz_jadalnia')
    mb=MB('Oczka_parter',c); P=[(-6.2,9.3),(-6.2,11.2),(-4.5,9.3),(-4.5,11.2),(-4.5,7.5),(-1.2,8.0),(-1.2,9.6),(-1.2,11.2),(-4.55,3.9),(-4.55,5.2),(-4.75,2.2),(-6.3,2.3)]
    for x,y in P: lamp_ring(mb,x,y,C1,.042)
    mb.done(); light(c,'Sufit_salon',-5.3,10.2,C1-.03,30,1.2); light(c,'Sufit_kuchnia',-1.2,9.6,C1-.03,22,.8); light(c,'Sufit_korytarz',-4.5,4.6,C1-.03,14,.6); light(c,'Sufit_schody',-5.9,5.2,C2-.05,22,.6)
def hall(c):
    G=W('right',-4.0); mb=MB('Zabudowa_hol',c); G.box(mb,1.85,3.05,0,.34,L1+.06,L1+.46,'front_zielony',.003); G.box(mb,1.85,3.05,0,.34,L1+.46,L1+.49,'dab',.003); G.box(mb,1.87,3.03,0,.30,L1,L1+.06,'czarny')
    for a in (1.855,2.455): G.box(mb,a,a+.59,.34,.358,L1+.065,L1+.455,'front_zielony',.002)
    mb.cushion(-4.17,2.45,L1+.515,.32,1.14,.05,'len_rudy',r=.022,puff=.008)
    for i in range(20): a=1.85+i*.06; G.box(mb,a,a+.04,0,.022,L1+.53,L1+1.95,'dab',.002)
    for a in (2.0,2.3,2.6,2.9): mb.cyl(G.pt(a,.02,L1+1.70),G.pt(a,.075,L1+1.72),.010,mat='czarny_metal',seg=12); mb.cyl(G.pt(a,.07,L1+1.72),G.pt(a,.082,L1+1.72),.018,mat='czarny_metal',seg=16)
    G.box(mb,1.85,3.05,0,.28,L1+1.95,L1+1.98,'dab',.003); mb.done()
    mb=MB('Plaszcze',c)
    for a,m,hh in ((2.02,'ubr_bez',1.02),(2.31,'ubr_granat',.86),(2.88,'ubr_oliw',.80)): garment(mb,*G.pt(a,.13,L1+1.70)[:2],L1+1.70,.15,.36,hh,m,seed=int(a*100))
    mb.done(); put('wicker_basket_01',c,-4.14,2.3,L1+1.98,rz=h2,s=.85)
    Ws=W('left',-5.45); mb=MB('Lustro_hol',c); Ws.box(mb,1.52,2.06,.002,.02,L1+.35,L1+2.0,'czarny_metal',.003); Ws.box(mb,1.53,2.05,.02,.0215,L1+.36,L1+1.99,'lustro'); mb.box(-5.35,-4.2,1.55,2.1,L1+.001,L1+.012,'dywan_ciemny',.003); mb.done()
    for i,x in enumerate((-4.25,-4.14)): put('rubber_boots',c,x,1.62,L1,rz=.1*i+pi,sub=i,s=.95)
    frame(c,Ws,4.0,L1+1.6,.01,.01,'obraz1','x') if False else None
    light(c,'Sufit_hol',-4.75,2.1,C1-.03,12,.4)
def wc(c):
    mb=MB('WC_zabudowa',c); mb.box(-7.0,-6.86,1.40,3.20,L1,L1+1.15,'gres_ciemny',.002); mb.box(-7.0,-6.855,1.40,3.20,L1+1.15,L1+1.175,'dab',.002)
    B=W('back',3.20); B.box(mb,-6.45,-5.75,0,.30,L1+.62,L1+.82,'dab',.003); B.box(mb,-6.46,-5.74,0,.31,L1+.82,L1+.84,'marmur',.002); basin(mb,-6.10,3.04,L1+.84,.17,.125,.11); faucet(mb,-6.10,3.172,L1+.84,-h2,mat='mosiadz',h=.20,r=.11,s=.8)
    mb.cyl(B.pt(-6.1,.002,L1+1.55),B.pt(-6.1,.02,L1+1.55),.31,mat='czarny_metal',seg=56); mb.cyl(B.pt(-6.1,.02,L1+1.55),B.pt(-6.1,.0215,L1+1.55),.30,mat='lustro',seg=56); mb.cushion(*B.pt(-5.68,.03,L1+.95),.02,.02,.3,'recznik',n=8) ; mb.done()
    toilet(c,'Miska_WC',T(-6.86,2.15,L1,rz=h2)); light(c,'Sufit_wc',-6.2,2.3,C1-.03,10,.3)
    put('potted_plant_04',c,-6.93,2.85,L1+1.175,s=.85)
def bathroom(c):
    R=W('right',-.12);B=W('back',12.0);Lw=W('left',-2.90);F=W('front',7.62); z=L2
    mb=MB('Lazienka_okladziny',c); R.box(mb,7.62,8.86,0,.01,z,C2,'kafle_biale'); F.box(mb,-1.45,-.12,0,.01,z,C2,'kafle_biale'); wall(mb,B,-2.90,-.12,z,C2,-.001,.01,[(-2.1,-.9,4.15,5.6)],'gres'); R.box(mb,8.86,12.0,0,.01,z,z+1.15,'gres'); Lw.box(mb,7.62,12.0,0,.01,z,z+1.15,'gres'); mb.done()
    # wanna
    mb=MB('Wanna',c); X=T(-1.50,11.38,z); S=[(0,0,.0,.62,.26,2.5),(0,0,.02,.64,.28,2.5),(0,0,.30,.74,.345,2.5),(0,0,.56,.82,.385,2.6),(0,0,.575,.825,.39,2.6),(0,0,.58,.815,.38,2.6),(0,0,.575,.80,.365,2.6),(0,0,.35,.72,.315,2.5),(0,0,.16,.60,.24,2.4),(0,0,.13,.45,.15,2.2)]; loft(mb,S,'akryl',72,xf=X); mb.cyl((0,0,.13),(0,0,.134),.03,mat='chrom',seg=24,xf=X)
    p=(-.42,11.40); mb.cyl((p[0],p[1],z),(p[0],p[1],z+.012),.06,mat='czarny_metal',seg=28); mb.tube([(p[0],p[1],z),(p[0],p[1],z+.95),(p[0]-.03,p[1],z+1.0),(p[0]-.26,p[1],z+1.0),(p[0]-.28,p[1],z+.97)],.015,'czarny_metal',14); mb.cyl((p[0],p[1],z+.8),(p[0],p[1]-.07,z+.8),.012,mat='czarny_metal',seg=12)
    mb.box(-1.62,-1.42,10.96,11.80,z+.582,z+.60,'dab',.004); mb.lathe([(.035,0),(.036,.07),(.033,.07),(.032,.01)],'klosz',24,xf=T(-1.52,11.2,z+.60)); mb.cushion(-1.52,11.52,z+.63,.16,.24,.06,'recznik',r=.025,puff=.008,n=10); mb.done()
    # umywalki
    mb=MB('Szafka_umywalki',c); R.box(mb,9.10,10.60,0,.47,z+.42,z+.80,'dab',.002)
    for a in (9.10,9.85): R.box(mb,a+.002,a+.748,.47,.488,z+.423,z+.60,'dab',.002); R.box(mb,a+.002,a+.748,.47,.488,z+.604,z+.785,'dab',.002)
    R.box(mb,9.09,10.61,0,.50,z+.80,z+.825,'marmur',.002)
    for a in (9.47,10.23): q=R.pt(a,.26,z+.825); basin(mb,*q,.19,.235,.12,e=2.6); p=R.pt(a,0,z+1.08); mb.cyl(R.pt(a,.01,z+1.08),R.pt(a,.02,z+1.08),.03,mat='czarny_metal',seg=20); mb.tube([R.pt(a,.01,z+1.08),R.pt(a,.17,z+1.08),R.pt(a,.185,z+1.06)],.0105,'czarny_metal',12); mb.cyl(R.pt(a+.1,.01,z+1.08),R.pt(a+.1,.05,z+1.08),.018,mat='czarny_metal',seg=16)
    R.box(mb,9.14,10.56,.012,.04,z+1.22,z+2.05,'swiatlo_led'); R.box(mb,9.12,10.58,.04,.055,z+1.20,z+2.07,'czarny_metal',.003); R.box(mb,9.13,10.57,.055,.0565,z+1.21,z+2.06,'lustro'); mb.done(); light(c,'LED_lustro',-.45,9.85,z+2.1,12,.5)
    # prysznic
    mb=MB('Prysznic',c); g=MB('Prysznic_szyba',c); g.box(-1.42,-.14,8.84,8.85,z+.02,z+2.05,'szklo'); mb.box(-1.43,-1.40,8.83,8.86,z,z+2.06,'czarny_metal',.003); mb.box(-1.42,-.13,8.83,8.86,z+2.045,z+2.065,'czarny_metal',.002); mb.box(-1.42,-.13,8.83,8.86,z,z+.02,'czarny_metal',.002)
    mb.box(-1.42,-.13,7.63,8.83,z+.001,z+.006,'gres_ciemny'); mb.box(-.9,-.3,7.68,7.74,z+.006,z+.009,'stal',.001); q=R.pt(8.25,.05,z); mb.tube([(q[0],q[1],z+1.05),(q[0],q[1],z+2.14),(q[0]-.02,q[1],z+2.17),(q[0]-.36,q[1],z+2.17),(q[0]-.38,q[1],z+2.14)],.011,'czarny_metal',12); mb.cyl((q[0]-.38,q[1],z+2.12),(q[0]-.38,q[1],z+2.135),.13,mat='czarny_metal',seg=40); mb.box(q[0]-.03,q[0]+.03,q[1]-.15,q[1]+.15,z+1.03,z+1.07,'czarny_metal',.008)
    hp=[(q[0]-.03,q[1]+.10,z+1.03)]+[(q[0]-.05-.02*math.sin(t*3.14),q[1]+.10-.0*t,z+1.03-.35*math.sin(t*3.14)+t*.55) for t in np.linspace(.05,1,18)]; mb.tube(hp,.007,'chrom',8); mb.cyl((q[0]-.05,q[1]+.10,z+1.58),(q[0]-.09,q[1]+.10,z+1.66),.022,.045,mat='czarny_metal',seg=24)
    R.box(mb,7.70,8.0,.01,.12,z+1.25,z+1.27,'czarny_metal',.003); mb.done(); g.done()
    for i,y in enumerate((7.77,7.90)): put('multi_cleaner_bottle',c,*R.pt(y,.065,z+1.27),sub=0,s=.72,rz=i) if i==9 else None
    mb=MB('Kosmetyki',c)
    for y,m,h in ((7.76,'ksiazka3',.17),(7.84,'ceramika',.15),(7.93,'mosiadz',.12)): mb.lathe([(.026,0),(.027,.004),(.027,h*.8),(.01,h*.88),(.01,h)],m,20,xf=T(*R.pt(y,.065,z+1.27)))
    for y,m,h in ((9.83,'mosiadz',.14),(9.88,'ceramika',.09),(10.48,'szklo_mleczne',.13)): mb.lathe([(.028,0),(.029,.004),(.029,h*.78),(.01,h*.86),(.01,h)],m,20,xf=T(*R.pt(y,.12,z+.825)))
    mb.done()
    toilet(c,'Miska_lazienka',T(-2.89,10.35,z,rz=-h2+pi))
    # grzejnik drabinkowy
    mb=MB('Grzejnik',c)
    for y in (8.95,9.45): mb.cyl(Lw.pt(y,.07,z+.5),Lw.pt(y,.07,z+1.75),.013,mat='czarny_metal',seg=12); [mb.cyl(Lw.pt(y,.0,zz),Lw.pt(y,.07,zz),.008,mat='czarny_metal',seg=8) for zz in (z+.6,z+1.65)]
    for i in range(17): mb.cyl(Lw.pt(8.95,.07,z+.54+i*.072),Lw.pt(9.45,.07,z+.54+i*.072),.009,mat='czarny_metal',seg=10)
    for z0,z1,m,a,b in ((.80,1.42,'recznik',8.99,9.41),(.52,.78,'recznik_zielony',9.02,9.38)):
        for d in (.046,.094): mb.cushion(*Lw.pt((a+b)/2,d,z+(z0+z1)/2),.014,b-a,z1-z0,m,r=.006,puff=.003,n=12,noise=.004)
        mb.cushion(*Lw.pt((a+b)/2,.07,z+z1),.062,b-a,.018,m,r=.008,puff=.002,n=8,noise=.001)
    mb.done()
    mb=MB('Dywanik_lazienka',c); mb.cushion(-1.25,9.85,z+.014,.62,1.1,.02,'recznik',r=.009,puff=.002,n=16,noise=.002); mb.done()
    put('wicker_basket_02',c,-2.60,11.55,z,s=1.9); put('potted_plant_02',c,-.55,7.9,z) if False else None
    plant(c,'calathea_orbifolia_01',-2.55,11.0,z,0,s=1.1,pr=.15,ph=.28)
    mb=MB('Oczka_lazienka',c); [lamp_ring(mb,x,y,C2,.042) for x in (-2.1,-.9) for y in (8.3,9.9,11.3)]; mb.done(); light(c,'Sufit_lazienka',-1.5,10.0,C2-.03,26,.7)
def master(c):
    Lw=W('left',-7.0);B=W('back',12.0); z=L2
    mb=MB('Zaglowek',c); Lw.box(mb,7.72,10.78,0,.035,z,z+.57,'dab_ciemny',.003)
    n=6
    for i in range(n): a=7.74+i*.5067; mb.cushion(*Lw.pt(a+.25,.065,z+.36),.07,.498,.40,'len_zielony',r=.03,puff=.016,n=14)
    for i in range(31): a=8.485+i*.050; Lw.box(mb,a,a+.030,0,.024,z+.57,C2,'dab_ciemny',.002)
    mb.done(); bed(c,'Lozko_sypialnia',1.8,2.05,T(-5.86,9.25,z,rz=h2))
    for y in (7.98,10.52): put('side_table_01',c,-6.66,y,z,rz=h2,s=.9)
    mb=MB('Lampki_nocne',c)
    for y in (7.98,10.52): X=T(-6.72,y,z+.495); mb.lathe([(.055,0),(.06,.01),(.075,.07),(.05,.15),(.012,.18),(.012,.24)],'ceramika',32,xf=X); mb.lathe([(.14,.22),(.10,.40),(.098,.40),(.138,.22)],'klosz',36,xf=X); light(c,'Lampka_nocna',-6.72,y,z+.495+.30,5,.05,'POINT')
    books(mb,.01,.01) if False else None; mb.box(-6.60,-6.45,10.40,10.60,z+.495,z+.52,'ksiazka8',.002); mb.box(-6.59,-6.46,10.42,10.58,z+.52,z+.538,'ksiazka2',.002); mb.done(); put('alarm_clock_01',c,-6.55,8.05,z+.495,rz=h2-.3,s=.75)
    mb=MB('Dywan_sypialnia',c); mb.box(-5.9,-3.9,7.85,10.65,z+.001,z+.016,'dywan',.005); mb.done()
    put('drawer_cabinet',c,-3.28,8.85,z,rz=-h2); mb=MB('Ksiazki_sypialnia',c); books(mb,.45,.24,.2,xf=T(-3.28,8.38,z+1.50,rz=h2),seed=5); mb.done(); put('ceramic_vase_03',c,-3.28,9.25,z+1.50,s=.8); put('standing_picture_frame_01',c,-3.28,8.95,z+1.14,rz=pi)
    put('modern_arm_chair_01',c,-3.62,11.15,z,rz=-h2-.55); 
    mb=MB('Stolik_pomocniczy',c); X=T(-3.38,10.35,z); mb.cyl((0,0,0),(0,0,.012),.13,mat='czarny_metal',seg=32,xf=X); mb.cyl((0,0,0),(0,0,.5),.012,mat='czarny_metal',seg=12,xf=X); mb.cyl((0,0,.5),(0,0,.515),.20,mat='marmur',seg=48,xf=X); mb.lathe([(.032,0),(.04,.05),(.041,.08),(.039,.08),(.037,.05),(.028,.004)],'ceramika',28,xf=T(-3.42,10.33,z+.515)); mb.done()
    plant(c,'pachira_aquatica_01#2',-6.62,11.62,z,5,s=1.25,pr=.17,ph=.34)
    rod(c,B,-6.55,-3.65,z+2.50,.12); curtain(c,B,-6.5,-5.98,z+.02,z+2.48,.12,'len_jasny','Zaslona_syp1'); curtain(c,B,-4.22,-3.70,z+.02,z+2.48,.12,'len_jasny','Zaslona_syp2'); curtain(c,B,-5.98,-5.2,z+.02,z+2.48,.075,'firana','Firana_syp',amp=.018)
    frame(c,W('right',-3.02),10.15,z+1.62,.6,.8,'obraz1','Obraz_sypialnia')
    mb=MB('Lampa_sypialnia',c); [mb.lathe([(r,0),(r+.004,.0),(r+.004,.045),(r,.045),(r,0)],'swiatlo_led',64,xf=T(-5.0,9.4,C2-.30-.10*i,rx=.10*i)) or [mb.cyl((-5.0+r*math.cos(a),9.4+r*math.sin(a),C2-.28-.1*i),(-5.0,9.4,C2),.0015,mat='czarny_metal',seg=6) for a in (0,2.1,4.2)] for i,r in enumerate((.38,.25))]; mb.cyl((-5.0,9.4,C2-.03),(-5.0,9.4,C2),.07,mat='czarny_metal',seg=28); mb.done(); light(c,'Sufit_sypialnia',-5.0,9.4,C2-.42,22,.7)
def kid(c):
    z=L2;F=W('front',.40); bed(c,'Lozko_dziecko',.9,1.9,T(-6.50,1.42,z),mat='dab',pil=1,pled='len_rudy',accent='len_rudy') if False else bed(c,'Lozko_dziecko',.9,1.9,T(-6.50,2.20,z),mat='len_jasny',pil=1,pled='pled',accent='len_rudy')
    mb=MB('Biurko_dziecko',c); F.box(mb,-5.85,-4.35,.05,.63,z+.71,z+.74,'dab',.004); F.box(mb,-4.75,-4.37,.07,.61,z+.15,z+.71,'lakier_bialy',.003)
    for i in range(3): F.box(mb,-4.748,-4.372,.61,.628,z+.16+i*.18,z+.335+i*.18,'lakier_bialy',.002); mb.cyl(F.pt(-4.56,.628,z+.25+i*.18),F.pt(-4.56,.645,z+.25+i*.18),.012,mat='dab',seg=16)
    for x in (-5.80,): 
        for d in (.10,.58): mb.cyl(F.pt(x,d,z),F.pt(x,d,z+.71),.018,mat='dab',seg=14)
    books(mb,.34,.25,.18,xf=T(-4.72,.62,z+.74),seed=31); mb.box(-5.45,-5.15,.62,.84,z+.74,z+.746,'papier'); mb.cyl((-5.05,.6,z+.74),(-5.05,.6,z+.84),.035,mat='ksiazka6',seg=24); [mb.cyl((-5.05,.6,z+.76),(-5.05+.03*math.cos(a),.6+.03*math.sin(a),z+.92),.004,mat=f'ksiazka{i}',seg=6) for i,a in enumerate((0,1.2,2.5,3.7,5))]; mb.done()
    put('desk_lamp_arm_01',c,-5.62,.72,z+.74,rz=-2.4,s=.62); put('dining_chair_02',c,0,0,0) if False else None
    mb=MB('Krzeslo_dziecko',c); X=T(-5.15,1.28,z,rz=.35); mb.cushion(0,0,.45,.40,.39,.05,'len_zielony',r=.022,puff=.01,xf=X); mb.cushion(0,.19,.72,.38,.035,.26,'dab',r=.016,puff=.0,noise=0,n=10,xf=X@T(0,0,0,rx=-.05)); [mb.tube([(sx*.15,sy*.15,.44),(sx*.20,sy*.20,0)],.014,'dab',10,xf=X) for sx in (-1,1) for sy in (-1,1)]; [mb.tube([(sx*.14,.17,.43),(sx*.15,.20,.80)],.011,'dab',10,xf=X) for sx in (-1,1)]; mb.done()
    put('wooden_display_shelves_01',c,-5.50,2.98,z,rz=-h2); mb=MB('Regal_dziecko_rzeczy',c); [books(mb,.28,.24,.2,xf=T(-5.98+.35*q,2.98,z+zz),fill=f,seed=40+q+int(zz*10)) for q,zz,f in ((0,.79,1),(2,.79,.8),(1,1.17,1),(0,1.17,.6))]; 
    for i,(x,zz) in enumerate(((-5.52,.79),(-5.16,1.17))): mb.cushion(x,2.95,z+zz+.06,.12,.12,.12,f'ksiazka{i*3}',r=.01,puff=0,n=6,noise=0)
    mb.done(); put('rubber_duck_toy',c,-5.5,2.97,z+1.565,rz=.3,s=.7); put('football',c,-4.9,2.75,z,sub=1); put('Ukulele_01',c,-5.0,2.98,z+.40*0+1.565,rz=0,rx=-.1) 
    mb=MB('Dywan_dziecko',c); mb.cyl((-5.1,1.95,z+.001),(-5.1,1.95,z+.014),.72,mat='dywan',seg=72); mb.done()
    frame(c,W('left',-7.0),1.75,z+1.5,.4,.4,'obraz3','Obraz_dziecko1'); frame(c,W('left',-7.0),2.25,z+1.5,.4,.4,'obraz2','Obraz_dziecko2')
    rod(c,F,-6.9,-4.3,z+2.50,.12); curtain(c,F,-6.88,-6.45,z+.10,z+2.48,.12,'len_jasny','Zaslona_dz1'); curtain(c,F,-4.85,-4.35,z+.95,z+2.48,.12,'len_jasny','Zaslona_dz2')
    put('modern_ceiling_lamp_01',c,-5.3,1.8,C2-.62,s=.65); light(c,'Lampa_dziecko',-5.3,1.8,C2-.60,16,.12,'POINT')
def office(c):
    z=L2;F=W('front',.40); mb=MB('Biurko_gabinet',c); F.box(mb,-2.75,-1.05,.06,.78,z+.72,z+.75,'dab_ciemny',.004)
    for x in (-2.68,-1.12): [mb.box(x-.02,x+.02,.52+.0,.56,z,z+.72,'czarny_metal',.003),mb.box(x-.02,x+.02,1.06,1.10,z,z+.72,'czarny_metal',.003),mb.box(x-.02,x+.02,.52,1.10,z+.68,z+.72,'czarny_metal',.003)]
    mb.box(-2.68,-1.12,.55,.575,z+.45,z+.70,'czarny_metal',.002)
    X=T(-1.95,.66,z+.75); mb.box(-.12,.12,-.09,.09,0,.008,'stal',.003,xf=X); mb.box(-.02,.02,-.05,-.03,0,.30,'stal',.004,xf=X); mb.box(-.34,.34,-.03,.0,.12,.52,'plastik_czarny',.004,xf=X); mb.box(-.332,.332,.0,.0012,.135,.512,'ekran',xf=X)
    mb.box(-2.16,-1.74,.86,.99,z+.75,z+.765,'plastik_bialy',.003); [mb.box(-2.152+i*.0295,-2.152+i*.0295+.025,.868+j*.0285,.868+j*.0285+.024,z+.765,z+.769,'plastik_bialy',.0015) for i in range(14) for j in range(4)]; mb.cushion(-1.62,.93,z+.765,.06,.105,.03,'plastik_bialy',r=.013,puff=.004,n=8,noise=0)
    mb.box(-2.66,-2.34,.74,.95,z+.75,z+.768,'stal',.003); mb.box(-2.66,-2.34,.655,.67,z+.765,z+.975,'stal',.003); mb.box(-2.65,-2.35,.67,.6712,z+.775,z+.965,'ekran'); mb.box(-2.64,-2.36,.76,.86,z+.768,z+.7695,'plastik_czarny')
    mb.lathe([(.032,0),(.04,.05),(.041,.08),(.039,.08),(.037,.05),(.028,.004)],'ceramika',28,xf=T(-1.38,.85,z+.75)); mb.done(); put('desk_lamp_arm_01',c,-1.22,.70,z+.75,rz=2.2,s=.66)
    mb=MB('Fotel_biurowy',c); X=T(-2.0,1.55,z,rz=.35)
    for i in range(5): a=i*2*pi/5; e=(.29*math.cos(a),.29*math.sin(a)); mb.tube([(0,0,.10),(e[0]*.5,e[1]*.5,.095),(*e,.07)],[.022,.018,.013],'czarny_metal',10,xf=X); mb.cyl((e[0]-.012,e[1],.03),(e[0]+.012,e[1],.03),.03,mat='plastik_czarny',seg=18,xf=X)
    mb.cyl((0,0,.08),(0,0,.42),.022,mat='chrom',seg=16,xf=X); mb.cushion(0,0,.47,.50,.48,.09,'len_szary',r=.04,puff=.018,n=18,xf=X); mb.cushion(0,0,0,.46,.08,.60,'len_szary',r=.038,puff=.02,n=18,xf=X@T(0,.245,.86,rx=-.14)); mb.box(-.03,.03,.25,.28,.42,.75,'czarny_metal',.006,xf=X)
    for s in (-1,1): mb.cushion(s*.28,.02,.68,.055,.26,.03,'plastik_czarny',r=.014,puff=0,n=8,xf=X,noise=0); mb.tube([(s*.22,.02,.44),(s*.29,.02,.47),(s*.28,.02,.67)],.011,'czarny_metal',10,xf=X)
    mb.done(); sofa(c,'Sofa_gabinet',1.85,.86,'len_granat',T(-.58,2.95,z,rz=-h2),n=2,pil=('len_jasny','len_rudy'))
    for i,x in enumerate((-3.43,-2.81)): put('steel_frame_shelves_02',c,x,4.13,z)
    mb=MB('Ksiazki_gabinet',c)
    for j,x in enumerate((-3.69,-3.07)):
        for i,zz in enumerate((.10,.60,1.10,1.60)): books(mb,.52,.30,.22,xf=T(x,4.13,z+zz+.02),fill=(1,.55,.9,.75)[(i+j)%4],seed=60+i*5+j)
    mb.done(); put('ceramic_vase_04',c,-3.22,4.13,z+.62,s=.8); put('ceramic_vase_01',c,-2.62,4.13,z+1.12,s=.7)
    mb=MB('Dywan_gabinet',c); mb.box(-2.9,-.9,1.95,3.95,z+.001,z+.015,'dywan_ciemny',.005); mb.done(); frame(c,W('right',-.12),2.5,z+1.6,.55,.75,'obraz2','Obraz_gab1'); frame(c,W('right',-.12),3.3,z+1.6,.55,.75,'obraz1','Obraz_gab2')
    put('potted_plant_02',c,-.55,.85,z,s=.95); put('small_wooden_table_01',c,-1.55,2.95,z+.015,rz=h2,s=.85)
    rod(c,F,-3.15,-.45,z+2.50,.12); curtain(c,F,-3.10,-2.68,z+.02,z+2.48,.12,'len_jasny','Zaslona_gab1'); curtain(c,F,-.92,-.50,z+.02,z+2.48,.12,'len_jasny','Zaslona_gab2')
    mb=MB('Lampa_gabinet',c); mb.lathe([(.22,0),(.22,.10),(.218,.10),(.218,0)],'klosz',48,xf=T(-1.95,2.4,C2-.35)); mb.cyl((-1.95,2.4,C2-.25),(-1.95,2.4,C2),.004,mat='czarny',seg=8); mb.done(); light(c,'Sufit_gabinet',-1.95,2.4,C2-.36,20,.4)
def wardrobe(c):
    z=L2; mb=MB('Garderoba_regaly',c); cl=MB('Garderoba_ubrania',c); r=random.Random(9); K=['ubr_bialy','ubr_granat','ubr_bez','ubr_czarny','ubr_bord','ubr_oliw','ubr_blekit']
    F=W('front',4.52); xs=[-3.74,-2.84,-1.94,-1.04,-.14]
    for x in xs: F.box(mb,x-.009,x+.009,0,.55,z,z+2.3,'dab',.001)
    F.box(mb,xs[0],xs[-1],0,.55,z+2.3,z+2.318,'dab',.001); F.box(mb,xs[0],xs[-1],0,.012,z,z+2.3,'dab'); F.box(mb,xs[0],xs[-1],0,.55,z+.06,z+.078,'dab')
    for i in range(4):
        a,b=xs[i]+.01,xs[i+1]-.01
        if i in(0,2):
            zs=(1.95,); rodz=(1.88,)
        else: zs=(1.15,2.1-.15); rodz=(1.08,1.88)
        for q in zs: F.box(mb,a,b,.012,.55,z+q,z+q+.018,'dab')
        for q in rodz:
            mb.cyl(F.pt(a,.29,z+q),F.pt(b,.29,z+q),.012,mat='czarny_metal',seg=12); ln=.72 if len(rodz)>1 else 1.05; x=a+.05
            while x<b-.05:
                l=ln*r.uniform(.8,1); garment(cl,x,4.81,z+q-.045,r.uniform(.030,.048),.44,l,r.choice(K),seed=r.randrange(9999)); cl.tube([(x,4.81,z+q-.06),(x,4.81,z+q-.01),(x,4.80,z+q+.012),(x,4.815,z+q+.02)],.002,'chrom',5); x+=r.uniform(.045,.075)
        for k in range(3):
            x=a+.16+k*.27
            for h in range(r.randint(2,4)): cl.cushion(x,4.80,z+1.97+.03+h*.045,.24,.32,.042,r.choice(K),r=.018,puff=.006,n=8,noise=.003)
        if i in (0,2):
            for zz in (.08,.30): mb.box(a,b,5.05,5.068,z+zz,z+zz+.215,'dab',.002) if i==0 else None
    mb.done(); cl.done()
    mb=MB('Pufa',c); mb.cushion(-2.9,5.72,z+.22,.75,.45,.40,'len_rudy',r=.05,puff=.015,n=18); mb.done(); mb=MB('Lustro_garderoba',c); R=W('right',-.12); R.box(mb,5.25,6.1,.002,.02,z+.2,z+2.05,'czarny_metal',.003); R.box(mb,5.265,6.085,.02,.0215,z+.215,z+2.035,'lustro'); mb.done()
    mb=MB('Oczka_pietro',c); [lamp_ring(mb,x,y,C2,.042) for x,y in ((-3.0,5.6),(-1.0,5.6),(-4.4,4.4),(-4.4,5.8),(-5.8,6.95),(-3.2,6.95),(-1.0,6.95))]; mb.done(); light(c,'Sufit_garderoba',-1.95,5.6,C2-.03,16,.5); light(c,'Sufit_korytarz_gora',-3.6,6.95,C2-.03,18,.5)
    put('small_wooden_table_01',c,-.62,6.72,z,rz=0,s=1.0) if False else None
    mb=MB('Konsola_korytarz',c); mb.box(-.42,-.13,6.55,7.38,z+.78,z+.81,'dab',.004); [mb.box(-.40,-.37,y,y+.03,z,z+.78,'czarny_metal',.002) for y in (6.58,7.32)]; [mb.box(-.17,-.14,y,y+.03,z,z+.78,'czarny_metal',.002) for y in (6.58,7.32)]; mb.done(); put('potted_plant_01',c,-.27,7.2,z+.81,s=.0+.55); frame(c,W('right',-.12),6.95,z+1.6,.6,.6,'obraz3','Obraz_korytarz_gora'); put('ceramic_vase_02',c,-.27,6.72,z+.81,s=.9)
def garage(c):
    z=L1-.005; put('covered_car',c,-1.95,3.15,z,rz=0); G=W('back',6.60); mb=MB('Kotlownia',c)
    G.box(mb,-1.10,-.65,.01,.36,z+1.15,z+1.90,'plastik_bialy',.012); G.box(mb,-1.0,-.75,.36,.365,z+1.28,z+1.34,'ekran',.002)
    for i in range(5): x=-1.03+i*.078; mb.cyl(G.pt(x,.12,z+1.15),G.pt(x,.12,z+.6),.011,mat='mosiadz' if i%2 else 'stal',seg=12)
    mb.cyl(G.pt(-.875,.18,z+1.9),G.pt(-.875,.18,C1),.055,mat='plastik_bialy',seg=24); mb.lathe([(.26,0),(.28,.02),(.28,1.25),(.24,1.33),(.0,1.35)],'plastik_bialy',48,xf=T(-.45,6.05,z+.05)); G.box(mb,-1.55,-1.2,.0,.10,z+1.2,z+1.7,'plastik_bialy',.01); mb.done()
    put('worn_metal_rack',c,-3.05,6.25,z); put('metal_tool_chest',c,-3.05,6.2,z+.98) if False else None
    for dx,zz,r in ((-.2,.17,.1),(.22,.17,-.15)): put('cardboard_box_01',c,-3.05+dx,6.25,z+zz,rz=r,s=.72)
    put('tool_cart',c,-3.28,4.95-.9,z,rz=h2,s=.78); 
    for i in range(4): put('old_tyre',c,-.46,5.28-.0*i,z+.08+i*.165 if False else z+.0+i*.165,rx=h2,s=1.0) if False else None
    mb=MB('Opony_stojak',c); mb.done(); 
    for i in range(3): put('old_tyre',c,-.50+.0*i,5.35-i*.0,z+.17*i+.16,rx=-h2)
    R=W('right',-.12); put('ladder_sectioned_01',c,-.22,1.5,z,rz=-h2); put('rubber_boots',c,-3.5,3.0,z,rz=h2,sub=2); put('rubber_boots',c,-3.5,2.88,z,rz=h2,sub=3); put('watering_can_metal_01',c,-3.5,2.45,z,rz=.5)
    mb=MB('Swietlowki',c)
    for y in (1.45,4.8): mb.box(-2.1,-1.8,y-.6,y+.6,C1-.05,C1,'plastik_bialy',.005); mb.box(-2.07,-1.83,y-.58,y+.58,C1-.054,C1-.05,'swiatlo_led')
    mb.done(); light(c,'Garaz_swiatlo',-1.95,4.8,C1-.08,35,1.0,color=(1,.95,.88)); light(c,'Garaz_swiatlo2',-1.95,1.45,C1-.08,30,1.0,color=(1,.95,.88))
def build(c):
    for n,f in (('01_Sciany_podlogi',rooms),('02_Schody',stairs),('03_Kuchnia',kitchen),('04_Salon_jadalnia',living),('05_Hol',hall),('06_WC',wc),('07_Lazienka',bathroom),('08_Sypialnia',master),('09_Pokoj_dziecka',kid),('10_Gabinet',office),('11_Garderoba_korytarz',wardrobe),('12_Garaz',garage)):
        f(col('L_'+n,c)); print('  ',n,flush=True)
