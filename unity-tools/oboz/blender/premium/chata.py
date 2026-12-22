"""Wspólna chata z bali: podłoga, cokół, ściany z otworami, okna, drzwi, ganek, dach."""
from bibl import *
import bibl, stanowiska as S
ANT=S.ANT; ROT=(math.pi/2,0,0); PS=(math.pi/2,0,math.pi); ZF=.12
def obram(p,kat,w,za,zb,ma,prog=True):
    """Deskowanie otworu w ścianie z bali (p — środek na osi ściany)."""
    O=Matrix.Translation((p[0],p[1],0))@Matrix.Rotation(kat,4,'Z'); bm=bmesh.new(); [deska(bm,(x,0,(za+zb)/2),(.06,.40,zb-za+.06),None,.008) for x in (-w/2,w/2)]; deska(bm,(0,0,zb),(w+.12,.40,.06),None,.008); prog and deska(bm,(0,0,za),(w+.12,.44,.07),None,.010)
    for sy in (-1,1): [deska(bm,(k*(w/2+.07),sy*.20,(za+zb)/2+.03),(.16,.04,zb-za+.24),None,.010) for k in (-1,1)]; deska(bm,(0,sy*.205,zb+.09),(w+.44,.045,.17),None,.012)
    o=kon(bm,'Obramowanie',ma); o.matrix_world=O
def dzien(x,y,z,v,w=1.4,h=1.0,moc=60):
    l=bpy.data.lights.new('dzień z okna','AREA'); l.shape='RECTANGLE'; l.size=w; l.size_y=h; l.energy=moc; l.color=(1,.90,.76); lo=bpy.data.objects.new('dzień z okna',l); lo.location=(x,y,z); lo.rotation_euler=Vector((*v,-.35)).to_track_quat('-Z','Y').to_euler(); bibl.kol.objects.link(lo)
def podloga(xa,xb,ya,yb):
    pod=[drewno(f'podłoga hali {i}',q) for i,q in enumerate(((.60,.44,.31),(.52,.38,.27),(.67,.49,.34)))]; x=xa
    while x<xb-.02:
        w=min(random.uniform(.2,.28),xb-x); y=ya-random.uniform(0,2); bm=bmesh.new()
        while y<yb: l=random.uniform(2.4,4.2); a,b=max(y,ya),min(y+l,yb); b-a>.1 and deska(bm,(x+w/2,(a+b)/2,ZF-.03),(w-.006,b-a-.006,.06),None,.005,seg=1,mi=random.randrange(3)); y+=l
        kon(bm,'Podłoga',pod); x+=w
def chata(X0,X1,Y0,Y1,EA,RI,dx,dw,okna_pd,okna_boki,okna_pn,noc_=False,ganek=1.45,szyld=None,kolor=(.36,.22,.13),byk=False,drugie=None,szyld2=None):
    """Drzwi i ganek od południa (y=Y0). Okna: listy (od,do,z0,z1) mierzone od lewego narożnika / od Y0."""
    DD=[dx]+([drugie] if drugie is not None else []); m=S.m_; hal=[drewno('bal hali',(.66,.46,.31)),przekroj()]; bal=m['bal']; podloga(X0,X1,Y0,Y1); cegly_kamienne(((X0+X1)/2,(Y0+Y1)/2,-.05),(X1-X0)/2+.2,(Y1-Y0)/2+.2,.62,m['kam'],.2,.42,bez=[(q-dw/2-.12,q+dw/2+.12,Y0-.7,Y0+.7) for q in DD]); cx=(X0+X1)/2
    sciana_bali((X0,Y0),(X1,Y0),.5,EA,.13,[(q-X0-dw/2-.03,q-X0+dw/2+.03,0,2.28) for q in DD]+okna_pd,ma=hal); sciana_bali((X0,Y1),(X1,Y1),.5,EA,.13,okna_pn,ma=hal); [sciana_bali((x,Y0),(x,Y1),.5,EA,.13,okna_boki,faza=1,ma=hal) for x in (X0,X1)]; [szczyt_bali((X0-.3,y),(X1+.3,y),EA,RI-.12,.13,ma=hal[0]) for y in (Y0,Y1)]
    sw=.5 if not noc_ else 1.6
    for a,b,za,zb in okna_pd: okno((X0+(a+b)/2,Y0,(za+zb)/2),0,b-a-.1,zb-za,sw,.32,(2,2)); noc_ or dzien(X0+(a+b)/2,Y0+.3,(za+zb)/2,(0,1),b-a,zb-za)
    for a,b,za,zb in okna_pn: okno((X0+(a+b)/2,Y1,(za+zb)/2),0,b-a-.1,zb-za,sw,.32,(2,2)); noc_ or dzien(X0+(a+b)/2,Y1-.3,(za+zb)/2,(0,-1),b-a,zb-za)
    for x,k,v in ((X0,-math.pi/2,1),(X1,math.pi/2,-1)):
        for a,b,za,zb in okna_boki: okno((x,Y0+(a+b)/2,(za+zb)/2),k,b-a-.1,zb-za,sw,.32,(2,2)); noc_ or dzien(x+v*.3,Y0+(a+b)/2,(za+zb)/2,(v,0),b-a,zb-za)
    [drzwi((q,Y0-.06,ZF-.02),0,dw,2.16,kolor,True,0) for q in DD]; dach(X0-.45,X1+.45,Y0-ganek-.25,Y1+.35,EA+.02,RI,'gont',.3,os='y')
    n=max(2,round((Y1-Y0)/2.4))
    for i in range(1,n): y=Y0+(Y1-Y0)*i/n; bele((X0+.05,y,EA-.02),(X1-.05,y,EA-.02),.115); bele((cx,y,EA),(cx,y,RI-.35),.085); [bele((cx+s*1.7,y,EA),(cx+s*.1,y,RI-.75),.06) for s in (-1,1)]
    for x in ((X0+.1,dx-1.35,dx+1.35,X1-.1) if drugie is None else (X0+.1,(dx+drugie)/2,X1-.1)): bele((x,Y0-ganek,0),(x,Y0-ganek,EA+.08),.12); cegly_kamienne((x,Y0-ganek,-.02),.24,.24,.40,m['kam'],.18,.26); wiazanie((x,Y0-ganek,EA-.22),(0,0,1),.12,5)
    bele((X0-.2,Y0-ganek,EA+.10),(X1+.2,Y0-ganek,EA+.10),.12); bm=bmesh.new(); k=int((X1-X0+.2)/.25); [deska(bm,(X0-.1+(i+.5)*(X1-X0+.2)/k,Y0-ganek/2-.12,.045),((X1-X0+.2)/k-.007,ganek+.05,.07),None,.007) for i in range(k)]; kon(bm,'Deski ganku',m['des'])
    for szyld_,dx_ in ((szyld,dx),(szyld2,drugie)):
        if not szyld_: continue
        w=max(2.2,.235*len(szyld_)+.6); y=Y0-ganek-.15; bm=bmesh.new(); deska(bm,(dx_,y,EA-.24),(w,.08,.52),None,.03); kon(bm,'Szyld',m['des']); napis(szyld_,(dx_,y-.045,EA-.25),ROT,.44,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.010,ANT); [klosz((dx_+s*w*.3,y-.55,EA+.18),(dx_+s*w*.24,y,EA-.24),22,110,.42) for s in (-1,1)]; bm=bmesh.new(); [rura(bm,[(dx_+s*w*.3,y+.1,EA+.15),(dx_+s*w*.3,y-.3,EA+.38),(dx_+s*w*.3,y-.55,EA+.29)],.012,7) for s in (-1,1)]; kon(bm,'Wysięgnik lampy',m['zel'])
    if byk: glowa_byka((cx,Y0-.70,(EA+RI)/2+.35),(0,-1,-.05),.85)
    [lampa_naft((x,Y0-ganek+.14,2.2),10,.45) for x in ((dx-1.35,dx+1.35) if drugie is None else (X0+.1,X1-.1))]
def trawa_wokol(P,ile,pole_,ziarno,maks=9):
    """P: prostokąty bez trawy; gęściej przy ścianach, dalej kępami."""
    def sz(x,y):
        kr=min(max(a-x,x-b,c-y,y-d) for a,b,c,d in P)
        if kr<.12: return 0
        g=noise.noise(Vector((x*.25,y*.25,ziarno)))*.5+.5; return min(1,.85*math.exp(-kr/.5)+max(0,(g-.36)*1.9)*max(0,1-kr/maks))
    print('trawa',trawnik(ile,pole_,sz,(.13,.30)),flush=True)
def piecyk(x,y,z=ZF,zr=5.2,noc_=False):
    """Żeliwna koza z rurą przez dach i żarem za kratką."""
    m=S.m_; ze=mat('żeliwo','#1B1A1A',.42,.8,szum=.4,skala=80); bm=bmesh.new(); ciosana(bm,(x,y,z+.03),(.95,.95,.09),None,.03,.01); kon(bm,'Płyta pod piecyk',m['kam'][1]); S.tocz((x,y,z+.24),[(.16,0),(.235,.03),(.25,.10),(.235,.36),(.25,.60),(.235,.66),(.10,.70),(.07,.72)],ze,30); bm=bmesh.new(); [walec(bm,(x+.17*math.cos(a),y+.17*math.sin(a),z+.26),(x+.23*math.cos(a),y+.23*math.sin(a),z+.07),.022,8) for a in np.linspace(.4,6.7,5)[:-1]]; walec(bm,(x,y,z+.92),(x,y,zr),.065,20); [walec(bm,(x,y,q),(x,y,q+.035),.075,20) for q in (z+.98,z+1.6,z+2.2)]; kon(bm,'Rura piecyka',ze); bm=bmesh.new(); deska(bm,(x,y-.245,z+.52),(.22,.03,.24),None,.012); kon(bm,'Drzwiczki piecyka',ze); bm=bmesh.new(); [deska(bm,(x+.042*(i-1.5),y-.264,z+.53),(.016,.008,.13),None,.002) for i in range(4)]; kon(bm,'Żar za kratką',mat('żar kratki','#000000',1,0,'#FF7A18',3.2)); swiatlo((x,y-.55,z+.5),16,(1,.5,.2),.08)
def lozko(x,y,kat,koc_=None,z=0,wys=1.0):
    import budynki as B_; k=bibl.kol; st=set(k.objects); B_.posciel(0,0,0); n=[o for o in k.objects if o not in st]; bpy.context.view_layer.update(); W_=Matrix.Translation((x,y,z))@Matrix.Rotation(kat,4,'Z')
    for o in n:
        if o.name.startswith('Krzyż'): bpy.data.objects.remove(o); continue
        if koc_ and o.name.startswith('Koc'): o.data.materials[0]=koc_
        o.matrix_world=W_@o.matrix_world
