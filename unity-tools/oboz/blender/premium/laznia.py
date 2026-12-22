import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
tryb=sys.argv[1]; szer,spp=int(sys.argv[2]),int(sys.argv[3]); widoki=sys.argv[4].split(',')
sc=otworz(BAZA+'oboz.blend','PREMIUM · łaźnia'); X0,X1,Y0,Y1=-71.9,-60.1,-56.9,-47.1; ZF=.21; EA,RI=2.95,5.0; DX=-66.0
KAM={'zewn':((-56.2,-40.6,2.0),(-66.6,-50.6,1.75),50),'prysznice':((-66.9,-47.7,1.8),(-62.6,-54.6,1.0),66),'umywalnia':((-61.0,-53.0,1.85),(-69.6,-47.9,.95),66)}
if tryb=='przed':
    for x in (-69,-63): pole((x,-50.5,3.0),60)
    sc.view_settings.exposure=.3
else:
    print('stare',usun(lambda p:'WC' in p.split('/')[1] and not any(k in p for k in ('close-coupled-toilet','wall-urinal'))),flush=True)
    kamM=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz brąz','#66594B',.9,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012)]; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); jasne=drewno('świerk saunowy',(1.12,.86,.60)); ciemne=drewno('belka ciemna',(.40,.28,.20)); sred=drewno('deska średnia',(.74,.52,.35)); miedz=mat('miedź','#A85A32',.3,1,plamy=.35,plskala=9)
    lupki=[mat(f'łupek {i}',h,.5,plamy=.5,plskala=3,szum=.45,skala=14,glebia=.012) for i,h in enumerate(('#4A4E50','#565A5B','#414546','#5F605C'))]; HM=1.15; W=X1-X0; H=Y1-Y0
    # mur z kamieni polnych do 1,15 m, wyżej bale; przejście wejściowe 1,9 m
    def mur(p,q,h0,h1,gr=.42,otw=None):
        p,q=Vector((*p,0)),Vector((*q,0)); L=(q-p).length; e=(q-p)/L; k=math.atan2(e.y,e.x); bm=bmesh.new(); z=h0
        while z<h1-.03:
            hh=min(random.uniform(.17,.25),h1-z); s=-gr/2+random.uniform(0,.15)
            while s<L+gr/2-.05:
                d=min(random.uniform(.28,.52),L+gr/2-s)
                if not(otw and s+d>otw[0] and s<otw[1]): ciosana(bm,p+e*(s+d/2)+Vector((0,0,z+hh/2)),(d-.016,gr+random.uniform(-.03,.03),hh-.016),Matrix.Rotation(k,4,'Z'),.045,.022)
                elif s<otw[0]-.08 and s+d>otw[0]: dd=otw[0]-s; ciosana(bm,p+e*(s+dd/2)+Vector((0,0,z+hh/2)),(dd-.016,gr,hh-.016),Matrix.Rotation(k,4,'Z'),.04,.012)
                elif s+d>otw[1]+.08 and s<otw[1]: dd=s+d-otw[1]; ciosana(bm,p+e*(otw[1]+dd/2)+Vector((0,0,z+hh/2)),(dd-.016,gr,hh-.016),Matrix.Rotation(k,4,'Z'),.04,.012)
                s+=d
            z+=hh
        for f in bm.faces: c=f.calc_center_median(); f.material_index=int(abs(math.floor(c.x*2.3)+math.floor(c.y*2.9)+math.floor(c.z*4.5)*2))%3
        kon(bm,'Mur kamienny',kamM); bm=bmesh.new(); 
        if otw:
            for a,b in ((0,otw[0]),(otw[1],L)): deska(bm,p+e*(a+b)/2+Vector((0,0,(h0+h1)/2)),(b-a,gr*.72,h1-h0-.04),Matrix.Rotation(k,4,'Z'),.01)
        else: deska(bm,p+e*L/2+Vector((0,0,(h0+h1)/2)),(L,gr*.72,h1-h0-.04),Matrix.Rotation(k,4,'Z'),.01)
        kon(bm,'Zaprawa',mat('zaprawa','#5E594F',.95,szum=.6,skala=30))
    wej=(W/2-.95,W/2+.95); mur((X0,Y1),(X1,Y1),-.05,HM,otw=wej); mur((X0,Y0),(X1,Y0),-.05,HM); mur((X0,Y0),(X0,Y1),-.05,HM); mur((X1,Y0),(X1,Y1),-.05,HM)
    okb=lambda n,L:[(L*(i+1)/(n+1)-.5,L*(i+1)/(n+1)+.5,1.62,2.3) for i in range(n)]; of=[(W/2-4.3,W/2-3.2,1.62,2.3),(W/2+3.2,W/2+4.3,1.62,2.3)]
    sciana_bali((X0,Y1),(X1,Y1),HM,EA,otwory=[(wej[0],wej[1],0,2.42)]+of); sciana_bali((X0,Y0),(X1,Y0),HM,EA); sciana_bali((X0,Y0),(X0,Y1),HM,EA+.1,otwory=okb(2,H),faza=1); sciana_bali((X1,Y0),(X1,Y1),HM,EA+.1,otwory=okb(2,H),faza=1)
    for x in (X0,X1): szczyt_bali((x,Y0),(x,Y1),EA+.02,RI)
    for a,b,za,zb in of: okno((X0+(a+b)/2,Y1,(za+zb)/2),math.pi,b-a-.1,zb-za,1.4 if 'zewn' in widoki else .8,.3,(3,2))
    for x,k in ((X0,-math.pi/2),(X1,math.pi/2)):
        for a,b,za,zb in okb(2,H): okno((x,Y0+(a+b)/2,(za+zb)/2),k,b-a-.1,zb-za,1.4 if 'zewn' in widoki else .8,.3,(3,2))
    bm=bmesh.new()
    for s in (-1,1): deska(bm,Vector((DX+s*1.0,Y1,1.3)),(.2,.44,2.4),None,.02)
    deska(bm,Vector((DX,Y1,2.5)),(2.5,.46,.24),None,.02); kon(bm,'Portal',ciemne)
    for s in (-1,1): drzwi_k=None
    drzwi((DX-1.42,Y1+.32,ZF),math.pi,.90,2.15,(.42,.20,.12),True,0); drzwi((DX+1.42,Y1+.32,ZF),math.pi,.90,2.15,(.42,.20,.12),True,0)
    dach(X0-.25,X1+.25,Y0-.25,Y1+1.75,EA+.15,RI+.55,'gont',.35,os='x')
    # podcień: słupy z bali, bruk łupkowy, szyld, lampy
    bm=bmesh.new()
    for x in (X0+.3,DX-2.2,DX+2.2,X1-.3): walec(bm,(x,Y1+1.62,0),(x,Y1+1.62,EA+.12),.12,18)
    for x,ss in ((X0+.3,(1,)),(DX-2.2,(-1,1)),(DX+2.2,(-1,1)),(X1-.3,(-1,))): [walec(bm,(x,Y1+1.62,EA-.55),(x+s*.55,Y1+1.62,EA+.04),.06,10) for s in ss]
    walec(bm,(X0-.35,Y1+1.62,EA+.12),(X1+.35,Y1+1.62,EA+.12),.12,18); kon(bm,'Słupy podcienia',drewno('bal miodowy',(.86,.58,.37)))
    def plyty(x0,x1,y0,y1,z,r=.62,los=.008):
        bm=bmesh.new(); y=y0
        while y<y1-.05:
            h=min(random.uniform(.42,.6),y1-y); x=x0-random.random()*.5
            while x<x1-.02:
                w=random.uniform(.5,.95); a,b=max(x,x0),min(x+w,x1); (b-a>.08) and deska(bm,Vector(((a+b)/2,y+h/2,z+random.uniform(-los,los)*.4)),(b-a-.012,h-.012,.06),None,.012,mi=random.randrange(4)); x+=w
            y+=h
        kon(bm,'Płyty łupkowe',lupki)
    plyty(X0-.2,X1+.2,Y1+.2,Y1+1.95,.10); bm=bmesh.new(); deska(bm,Vector((DX,Y1+1.80,EA-.12)),(2.3,.055,.42),None,.02); kon(bm,'Szyld',drewno('szyld jasny',(1.0,.74,.5))); napis('ŁAŹNIA',(DX,Y1+1.832,EA-.125),(math.pi/2,0,math.pi),.32,mat('wypalone','#1C100A',.95))
    for x in (DX-1.55,DX+1.55,X0+1.4,X1-1.4): lampa_naft((x,Y1+1.62,EA-.56),16,.3)
    # zbiornik na wodę na palach + komin kotła
    cx,cy=X0-1.75,Y0+2.4; zb=ziemia(cx,cy); bm=bmesh.new()
    for a in range(4): t=a*math.pi/2+math.pi/4; d=Vector((math.cos(t),math.sin(t),0)); walec(bm,Vector((cx,cy,zb))+d*1.15,Vector((cx,cy,3.5))+d*.85,.09,12); d2=Vector((math.cos(t+math.pi/2),math.sin(t+math.pi/2),0)); walec(bm,Vector((cx,cy,1.0))+d*1.06,Vector((cx,cy,2.7))+d2*.93,.045,8); walec(bm,Vector((cx,cy,2.7))+d*.93,Vector((cx,cy,1.0))+d2*1.06,.045,8)
    for i in range(9): deska(bm,Vector((cx-.96+i*.24,cy,3.54)),(.23,2.0,.07),None,.01)
    kon(bm,'Pale zbiornika',ciemne); bm=bmesh.new()
    for i in range(30): a=i*2*math.pi/30; deska(bm,Vector((cx+.9*math.cos(a),cy+.9*math.sin(a),4.38)),(.05,2*math.pi*.9/30-.005,1.6),Matrix.Rotation(a,4,'Z'),.01)
    bmesh.ops.create_cone(bm,cap_ends=True,segments=30,radius1=1.08,radius2=.05,depth=.62,matrix=Matrix.Translation((cx,cy,5.5))); kon(bm,'Zbiornik',drewno('klepka',(.78,.50,.32))); bm=bmesh.new(); [rura(bm,okrag((cx,cy,z),.94,40),.016,6,True) for z in (3.75,4.2,4.65,5.05)]; kon(bm,'Obręcze',zel); bm=bmesh.new(); rura(bm,[Vector((cx,cy,3.5)),Vector((cx,cy,2.75)),Vector((cx+.1,cy,2.68)),Vector((X0+.1,cy,2.68))],.045,10); kon(bm,'Rura',miedz)
    cegly_kamienne((DX,-51.0,4.6),.36,.36,1.9,kamM); para((DX,-51.0,6.4),1.3,2.4,KAM['zewn'][0],.45,3)
    # ---- ŚRODEK ----
    plyty(X0+.05,X1-.05,Y0+.05,Y1+.2,ZF-.03); bm=bmesh.new(); deska(bm,Vector(((X0+X1)/2,(Y0+Y1)/2,.05)),(W,H,.2),None,.01); kon(bm,'Fuga',mat('zaprawa'))
    bm=bmesh.new()
    for y in np.linspace(Y0+.3,Y1-.3,6): deska(bm,Vector(((X0+X1)/2,y,EA+.02)),(W,.18,.22),None,.02); [deska(bm,Vector((x,y,(EA+RI)/2+.1)),(.14,.14,RI-EA-.1),None,.015) for x in ()]
    kon(bm,'Belki stropowe',ciemne); bm=bmesh.new(); n=int(H/.16)
    for i in range(n): deska(bm,Vector(((X0+X1)/2,Y0+(i+.5)*H/n,EA+.15)),(W,H/n-.005,.025),None,.005)
    kon(bm,'Sufit',jasne)
    bm=bmesh.new()   # listwa na styku muru i bali: zakrywa szczelinę
    for a in (Y0+.19,Y1-.19): deska(bm,Vector(((X0+X1)/2 if a<-50 else X0+(wej[0])/2,a,HM+.02)),(W-.1 if a<-50 else wej[0],.17,.09),None,.012)
    deska(bm,Vector((X1-(W-wej[1])/2,Y1-.19,HM+.02)),(W-wej[1],.17,.09),None,.012)
    for a in (X0+.19,X1-.19): deska(bm,Vector((a,(Y0+Y1)/2,HM+.02)),(.17,H-.1,.09),None,.012)
    kon(bm,'Listwa nad murem',ciemne)
    # przegroda i ściana kabin z grubych desek
    def scianka(p,q,z0,z1,ma=sred,sz=.17):
        p,q=Vector((*p,0)),Vector((*q,0)); L=(q-p).length; e=(q-p)/L; k=Matrix.Rotation(math.atan2(e.y,e.x),4,'Z'); bm=bmesh.new(); n=max(1,round(L/sz))
        for i in range(n): deska(bm,p+e*(i+.5)*L/n+Vector((0,0,(z0+z1)/2)),(L/n-.005,.055,z1-z0),k,.008)
        for z in (z0+.12,z1-.06): deska(bm,p+e*L/2+Vector((0,0,z)),(L,.085,.12),k,.012)
        kon(bm,'Ścianka z desek',ma)
    scianka((DX,Y0+.2),(DX,-51.6),ZF,EA)
    # kabiny WC po lewej: ścianki, drzwi z księżycem (muszle właściciela zostają)
    scianka((-69.05,Y0+.2),(-69.05,-53.5),ZF+.12,2.45)
    for x in (-70.5,-67.55):
        for a,b in (((-71.85 if x<-69 else -69.0),x-.45),(x+.45,(-69.1 if x<-69 else -66.05))): scianka((a,-53.5),(b,-53.5),ZF+.12,2.45)
        bm=bmesh.new(); [deska(bm,Vector((x-.45+(i+.5)*.15,-53.46,1.28)),(.144,.045,1.9),None,.006) for i in range(6)]; kon(bm,'Drzwi kabiny',drewno('drzwi zielone',(.17,.30,.19))); bm=bmesh.new(); [deska(bm,Vector((x-.06,-53.43,z)),(.72,.012,.055),None,.004) for z in (.62,1.95)]; rura(bm,[Vector((x+.36,-53.43,1.2)),Vector((x+.36,-53.37,1.22)),Vector((x+.36,-53.37,1.34)),Vector((x+.36,-53.43,1.36))],.01,8); kon(bm,'Okucia',zel)
        bm=bmesh.new(); P=[Vector((x-.05+.11*math.cos(a),-53.432,1.72+.11*math.sin(a))) for a in np.linspace(.9,5.38,18)]; Q=[Vector((x+.005+.085*math.cos(a),-53.432,1.72+.085*math.sin(a))) for a in np.linspace(5.2,1.08,16)]; bm.faces.new([bm.verts.new(v) for v in P+Q]); kon(bm,'Księżyc',mat('szyba ciepła 2','#3A2A18',.2,0,'#FFB45C',2))
    # prysznice po prawej: kamienna ściana, przegroda, miedziane deszczownice na łańcuszku, kratki z drewna
    mur((DX+.25,Y0+.22),(X1-.2,Y0+.22),ZF,2.5,.16); scianka((-63.0,Y0+.3),(-63.0,-53.5),ZF+.1,2.35)
    for x in (-64.5,-61.55):
        bm=bmesh.new(); y=Y0+.36; rura(bm,[Vector((x,y,ZF+.8)),Vector((x,y,2.42)),Vector((x,y+.06,2.5)),Vector((x,y+.62,2.5))],.02,10); walec(bm,(x,y+.62,2.5),(x,y+.62,2.40),.022,12); walec(bm,(x,y+.62,2.40),(x,y+.62,2.36),.05,28,.17); walec(bm,(x,y+.62,2.36),(x,y+.62,2.335),.17,28)
        for s in (-1,1): walec(bm,(x+s*.12,y,ZF+1.0),(x+s*.12,y+.05,ZF+1.0),.03,12); rura(bm,okrag((x+s*.12,y+.07,ZF+1.0),.05,16,(Vector((1,0,0)),Vector((0,0,1)))),.011,6,True)
        walec(bm,(x-.14,y,ZF+1.0),(x+.14,y,ZF+1.0),.022,10); rura(bm,[Vector((x,y,2.42)),Vector((x,y,EA-.05))],.02,10); kon(bm,'Deszczownica miedziana',miedz)
        bm=bmesh.new(); rura(bm,[Vector((x+.22,y+.55,2.44)),Vector((x+.22,y+.55,1.55))],.004,5); kon(bm,'Łańcuszek',zel); kulka(Vector((x+.22,y+.55,1.52)),.032,jasne,(1,1,1.3))
        bm=bmesh.new(); [deska(bm,Vector((x-.62+i*.113,-55.15,ZF+.05)),(.085,1.5,.03),None,.008) for i in range(12)]; [deska(bm,Vector((x,-55.15+s*.5,ZF+.02)),(1.3,.06,.04),None,.006) for s in (-1,0,1)]; kon(bm,'Kratka prysznica',jasne)
        bm=bmesh.new(); deska(bm,Vector((x+(.95 if x<-63 else 1.0),-54.6,ZF+.42)),(.42,.9,.05),None,.015); [deska(bm,Vector((x+(.95 if x<-63 else 1.0),-54.6+s*.35,ZF+.2)),(.36,.05,.4),None,.01) for s in (-1,1)]; deska(bm,Vector((x+.62,Y0+.42,1.42)),(.42,.17,.04),None,.01); kon(bm,'Ławka i półka',sred); bm=bmesh.new(); deska(bm,Vector((x+.52,Y0+.44,1.465)),(.09,.06,.035),None,.012); deska(bm,Vector((x+(.95 if x<-63 else 1.0),-54.75,ZF+.485)),(.34,.4,.07),None,.028); kon(bm,'Mydło i ręcznik',mat('frotte#D8CDB8','#D8CDB8',.97,szum=1,skala=260,sheen=.4),True)
        # zasłona z płótna żaglowego na drążku
        bm=bmesh.new(); walec(bm,(x-1.35,-53.5,2.28),(x+1.35,-53.5,2.28),.017,10); kon(bm,'Drążek',miedz); bm=bmesh.new(); nx=48; x0=x-1.38; w_=.62; G=[[bm.verts.new((x0+w_*i/nx,-53.5+.045*math.sin(i/nx*2*math.pi*6)*(1-.2*j/4),2.26-j*.46)) for j in range(5)] for i in range(nx+1)]
        for i in range(nx):
            for j in range(4): f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])); f.smooth=True
        kon(bm,'Zasłona z płótna',mat('płótno żaglowe','#CDBF9F',.9,szum=.6,skala=220,sheen=.2),True)
    # kocioł: kamienna podstawa z ogniem, miedziany zbiornik, rury pod stropem
    by=-50.55; cegly_kamienne((DX,by,ZF),.52,.52,.78,kamM); bm=bmesh.new(); deska(bm,Vector((DX,by,ZF+.81)),(1.14,1.14,.07),None,.02); kon(bm,'Płyta kotła',lupki[0]); bm=bmesh.new(); walec(bm,(DX,by,ZF+.85),(DX,by,ZF+1.95),.40,36); walec(bm,(DX,by,ZF+1.95),(DX,by,ZF+2.12),.40,36,.13); walec(bm,(DX,by,ZF+2.12),(DX,by,EA+.1),.09,18); [rura(bm,okrag((DX,by,ZF+z),.405,40),.016,8,True) for z in (.95,1.4,1.88)]
    for s in (-1,1): rura(bm,[Vector((DX+s*.38,by,ZF+1.7)),Vector((DX+s*.7,by,ZF+1.72)),Vector((DX+s*.75,by,ZF+1.8)),Vector((DX+s*.75,by,EA-.2)),Vector((DX+s*.8,by,EA-.14)),Vector((DX+s*4.1,by,EA-.14))],.022,10); rura(bm,[Vector((DX+s*4.1,by,EA-.14)),Vector((DX+s*4.1,Y1-.35,EA-.14)),Vector((DX+s*4.1,Y1-.3,EA-.2)),Vector((DX+s*4.1,Y1-.3,1.35))],.022,10)
    rura(bm,[Vector((DX+1.5,by,EA-.14)),Vector((DX+1.5,Y0+.36,EA-.14))],.022,10); rura(bm,[Vector((DX+1.5,Y0+.36,EA-.14)),Vector((X1-.4,Y0+.36,EA-.14))],.022,10); walec(bm,(DX,by+.40,ZF+1.5),(DX,by+.47,ZF+1.5),.085,24); kon(bm,'Kocioł i rury',miedz); bm=bmesh.new(); walec(bm,(DX,by+.471,ZF+1.5),(DX,by+.474,ZF+1.5),.07,24); kon(bm,'Tarcza ciśnienia',mat('emalia','#EDE7DA',.28))
    bm=bmesh.new(); deska(bm,Vector((DX,by+.52,ZF+.42)),(.5,.06,.46),None,.015); kon(bm,'Drzwiczki',zel); bm=bmesh.new(); deska(bm,Vector((DX,by+.555,ZF+.42)),(.32,.012,.26),None,.004); kon(bm,'Szyba paleniska',mat('żar pieca','#000000',.4,0,'#FF9A10',.9)); swiatlo((DX,by+.85,ZF+.45),26,(1,.62,.32),.12); sag(DX+.95,by-.3,ZF,math.pi/2,.8,4,.38)
    # umywalki: kamienne koryta, miedziane krany, okrągłe lustra w linie, półka z kubkami
    lustro=mat('lustro','#D8DDE0',.03,1); lina=mat('lina','#A98A5A',.9,szum=.8,skala=120)
    for cx_ in (-69.9,-62.1):
        y=Y1-.48; z=.98; bm=bmesh.new(); deska(bm,Vector((cx_,y+.2,z)),(2.1,.09,.24),None,.03); deska(bm,Vector((cx_,y-.2,z)),(2.1,.09,.24),None,.03); [deska(bm,Vector((cx_+s*1.0,y,z)),(.10,.48,.24),None,.03) for s in (-1,1)]; deska(bm,Vector((cx_,y,z-.09)),(2.0,.42,.07),None,.01); kon(bm,'Koryto kamienne',mat('koryto','#716D64',.6,plamy=.5,plskala=5,szum=.5,skala=22,glebia=.01)); bm=bmesh.new(); deska(bm,Vector((cx_,y,z+.04)),(1.92,.34,.01),None,.002); kon(bm,'Woda w korycie',mat('woda','#0F2A2C',.04,szum=.35,skala=7,glebia=.02)); [cegly_kamienne((cx_+s*.72,y,ZF),.17,.21,z-.12-ZF,kamM,.18,.3) for s in (-1,1)]
        bm=bmesh.new(); rura(bm,[Vector((cx_-.95,Y1-.27,1.36)),Vector((cx_+.95,Y1-.27,1.36))],.02,10); 
        for dx in (-.55,.55): rura(bm,[Vector((cx_+dx,Y1-.27,1.36)),Vector((cx_+dx,Y1-.40,1.38)),Vector((cx_+dx,Y1-.47,1.34)),Vector((cx_+dx,Y1-.47,1.26))],.018,10); walec(bm,(cx_+dx,Y1-.30,1.37),(cx_+dx,Y1-.30,1.44),.012,8); walec(bm,(cx_+dx-.04,Y1-.30,1.45),(cx_+dx+.04,Y1-.30,1.45),.010,8)
        kon(bm,'Krany miedziane',miedz)
        for dx in (-.55,.55):
            bm=bmesh.new(); bmesh.ops.create_circle(bm,cap_ends=True,segments=40,radius=.27,matrix=Matrix.Translation((cx_+dx,Y1-.185,1.93))@Matrix.Rotation(math.pi/2,4,'X')); kon(bm,'Lustro',lustro); bm=bmesh.new(); rura(bm,okrag((cx_+dx,Y1-.185,1.93),.285,44,(Vector((1,0,0)),Vector((0,0,1)))),.024,8,True); rura(bm,[Vector((cx_+dx-.12,Y1-.17,2.18)),Vector((cx_+dx,Y1-.17,2.34)),Vector((cx_+dx+.12,Y1-.17,2.18))],.012,6); kon(bm,'Lina lustra',lina)
        bm=bmesh.new(); deska(bm,Vector((cx_,Y1-.26,1.52)),(2.0,.16,.035),None,.01); kon(bm,'Półka',sred)
        for i,(dx,ma) in enumerate(((-.1,mat('emalia','#EDE7DA',.28)),(.06,mat('emalia zielona','#24462F',.28)),(.9,mat('emalia','#EDE7DA',.28)))): bm=bmesh.new(); walec(bm,(cx_+dx,Y1-.27,1.538),(cx_+dx,Y1-.27,1.62),.038,20); kon(bm,'Kubek',ma)
        lampa_naft((cx_,Y1-.32,2.12),20,.0)
    # balia do moczenia i ławki, wieszak z ręcznikami
    bx,byy=-61.75,-50.9; bm=bmesh.new(); n=28
    for i in range(n): a=i*2*math.pi/n; deska(bm,Vector((bx+.82*math.cos(a),byy+.82*math.sin(a),ZF+.42)),(.05,2*math.pi*.82/n-.005,.86),Matrix.Rotation(a,4,'Z'),.01)
    kon(bm,'Balia',drewno('klepka',(.78,.50,.32))); bm=bmesh.new(); [rura(bm,okrag((bx,byy,ZF+z),.855,44),.013,6,True) for z in (.15,.72)]; kon(bm,'Obręcze',zel); bm=bmesh.new(); bmesh.ops.create_circle(bm,cap_ends=True,segments=40,radius=.8,matrix=Matrix.Translation((bx,byy,ZF+.72))); kon(bm,'Woda',mat('woda')); 
    if 'zewn' not in widoki: para((bx,byy,ZF+.72),1.5,1.2,KAM[widoki[0]][0],.4,3); para((-64.4,-55.6,ZF+.2),1.8,2.0,KAM[widoki[0]][0],.3,3)
    bm=bmesh.new(); deska(bm,Vector((X0+.55,-48.9,ZF+.45)),(.45,2.0,.06),None,.015); [deska(bm,Vector((X0+.55,-48.9+s*.8,ZF+.21)),(.38,.06,.42),None,.01) for s in (-1,1)]; deska(bm,Vector((X0+.17,-48.9,1.42)),(.04,2.0,.12),None,.01); kon(bm,'Ławka i wieszak',sred)
    for i,h in enumerate(('#D8CDB8','#2E5134','#8E1F1B','#D8CDB8')): 
        y=-49.7+i*.52; bm=bmesh.new(); walec(bm,(X0+.18,y,1.42),(X0+.30,y,1.45),.012,10); kon(bm,'Kołek',jasne); bm=bmesh.new(); nx=16; G=[[bm.verts.new((X0+.27+.03*math.sin(a/nx*9+i),y-.16*(.35+.65*min(1,b/3))+.32*(.35+.65*min(1,b/3))*a/nx,1.42-b*.085)) for b in range(9)] for a in range(nx+1)]
        for a in range(nx):
            for b in range(8): f=bm.faces.new((G[a][b],G[a+1][b],G[a+1][b+1],G[a][b+1])); f.smooth=True
        kon(bm,'Ręcznik',mat('frotte'+h,h,.97,szum=1,skala=260,sheen=.4),True)
    for x,y in ((-69,-50.6),(-63.4,-52.2),(-64.5,-55),(-61.5,-55),(-69,-55)): lampa_naft((x,y,2.36),13,.22)
    for x,y,m in ((-69,-50.4,75),(-63,-50.4,75),(-63,-54.9,45)): pole((x,y,EA-.1),m)
    # otoczenie
    def sz(x,y):
        if X0-.4<x<X1+.4 and Y0-.4<y<Y1+2.1: return 0
        if math.hypot(x-cx,y-cy)<.0 or -67.2<x<-64.8 and y>Y1: return 0
        if Y1+2.0<y<Y1+3.4 or -59.6<x<-57.4: return .04
        d=max(0,X0-x,x-X1,Y0-y,y-Y1-2); g=noise.noise(Vector((x*.3,y*.3,14)))*.5+.5; return min(1,.75*math.exp(-abs(d-.5)/.5)+max(0,(g-.28)*2.1)*max(0,1-d/9))
    print('trawa',trawnik(30000,(-80,-50,-62,-34),sz,(.15,.32)),flush=True); maska(lambda x,y,k:(k[0],max(k[1],min(.85,1.6*max(0,noise.noise(Vector((x*.3,y*.3,14)))*.5+.22))),k[2]) if -80<x<-50 and -62<y<-34 else None)
    bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_laznia.blend',compress=True)
for w in widoki:
    if tryb=='przed': render(BAZA+f'v/la_przed_{w}.jpg',*KAM[w],szer,spp,.56)
    elif w=='zewn': slonce(48,17,3.6,(1,.76,.50)); render(BAZA+'v/la_po_zewn.jpg',*KAM[w],szer,spp,.56,.55)
    else: render(BAZA+f'v/la_po_{w}.jpg',*KAM[w],szer,spp,.56,1.35)
