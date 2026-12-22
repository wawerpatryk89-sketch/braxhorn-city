"""Stołówka z kuchnią jak karczma: bale, kominek z kociołkiem, długie stoły, lada z jedzeniem, kuchnia z kamiennym piecem."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
import bibl, stanowiska as S
ANT=S.ANT; ROT=(math.pi/2,0,0); PS=(math.pi/2,0,math.pi)
X0,X1,Y0,Y1=-46.5,-33.5,-74.6,-65.45; AX1,AY1=-41.0,-62.15; ZF=.12; EA,RI=3.1,5.75; ST=.875   # ST: blat stołu
JEDZ=('Tomato','Saffron','Roast','Muffin','salad','Meatballs','Doughnuts','Croissants','drumsticks','Food pans','Bakery trays')
def sznur(p,q,ma): bm=bmesh.new(); rura(bm,[p,q],.007,6); kon(bm,'Zawieszenie',ma)
def buduj(noc_=False):
    S.materialy(); m=S.m_; kam=m['kam']; zel=m['zel']; bal=m['bal']; hal=[drewno('bal hali',(.66,.46,.31)),przekroj()]; stol=drewno('blat karczmy',(.58,.41,.28)); mied=mat('miedź','#A8562C',.26,1,szum=.12,skala=40); emal=mat('emalia kubek','#D8D2C2',.3,szum=.1,skala=40); glin=mat('glina','#7A4326',.62,plamy=.3,plskala=8,szum=.4,skala=70); chl=mat('skórka chleba','#8A4F1E',.8,plamy=.55,plskala=9,szum=.8,skala=60); len_=mat('len','#B7A888',.97,szum=.9,skala=260)
    def zostaje(p): return 'Kucharka' in p or 'Talerz właściciela' in p or 'Sztućce właściciela' in p or 'Kolekcja BRAXHORN' in p or ('glass-food-display' in p and any(k in p.split('/')[-1] for k in JEDZ))
    print('stare',usun(lambda p:p[16:].startswith('Stołówka') and not zostaje(p)))
    for o in [o for o in bpy.data.objects if o.type=='LIGHT' and o.data.type!='SUN' and -47<o.matrix_world.translation.x<-33 and -75<o.matrix_world.translation.y<-61]: bpy.data.objects.remove(o)
    for o in bpy.data.objects:
        p=o.get('unity_sciezka','')
        if 'Talerz właściciela' in p or 'Sztućce właściciela' in p: o.matrix_world=Matrix.Translation((0,0,-.004))@o.matrix_world
        if 'Kolekcja BRAXHORN • 1' in p or 'Kolekcja BRAXHORN • 2' in p: o.matrix_world=Matrix.Translation((0,.07,.12))@o.matrix_world
        if 'Kolekcja BRAXHORN • 3' in p: o.matrix_world=Matrix.Translation((.02,-.16,.42))@o.matrix_world
        if 'Kolekcja BRAXHORN • 4' in p: o.matrix_world=Matrix.Translation((.28,-.55,.15))@o.matrix_world
    # 1. podłoga, cokół, ściany z oknami, dach
    BEZ=[(-40.66,-39.34,Y0-.7,Y0+.7),(X0+1.32,X0+2.98,Y1-.7,Y1+.7)]
    pod=[drewno(f'podłoga hali {i}',q) for i,q in enumerate(((.60,.44,.31),(.52,.38,.27),(.67,.49,.34)))]
    for xa,xb,ya,yb in ((X0,X1,Y0,Y1),(X0+.1,AX1,Y1,AY1)):
        x=xa
        while x<xb-.02:
            w=min(random.uniform(.2,.28),xb-x); y=ya-random.uniform(0,2); bm=bmesh.new()
            while y<yb: l=random.uniform(2.4,4.2); a,b=max(y,ya),min(y+l,yb); b-a>.1 and deska(bm,(x+w/2,(a+b)/2,ZF-.03),(w-.006,b-a-.006,.06),None,.005,seg=1,mi=random.randrange(3)); y+=l
            kon(bm,'Podłoga',pod); x+=w
    cegly_kamienne(((X0+X1)/2,(Y0+Y1)/2,-.05),(X1-X0)/2+.2,(Y1-Y0)/2+.2,.62,kam,.2,.42,bez=BEZ); cegly_kamienne(((X0+AX1)/2+.05,(Y1+AY1)/2+.1,-.05),(AX1-X0)/2+.12,(AY1-Y1)/2+.1,.55,kam,.2,.42,bez=BEZ)
    ow=[(1.0,2.6,1.35,2.45),(6.5,8.1,1.35,2.45)]; sciana_bali((X0,Y0),(X0,Y1),.5,EA,.13,ow,faza=1,ma=hal); sciana_bali((X1,Y0),(X1,Y1),.5,EA,.13,ow,faza=1,ma=hal); sciana_bali((X0,Y0),(X1,Y0),.5,EA,.13,[(5.95,7.05,0,2.28),(1.3,2.9,1.35,2.35),(10.1,11.7,1.35,2.35)],ma=hal)
    sciana_bali((X0,Y1),(X1,Y1),.5,EA,.13,[(1.35,2.95,0,2.25),(3.35,5.45,1.05,2.15)],ma=hal)
    for y in (Y0,Y1): szczyt_bali((X0-.3,y),(X1+.3,y),EA,RI-.12,.13,ma=hal[0])
    sciana_bali((X0,Y1),(X0,AY1),.5,2.75,.12,[(1.1,2.4,1.35,2.25)],faza=1,ma=hal); sciana_bali((AX1,Y1),(AX1,AY1),.5,2.75,.12,faza=1,ma=hal); sciana_bali((X0,AY1),(AX1,AY1),.5,2.75,.12,[(3.55,4.75,1.35,2.25)],ma=hal)
    sw=.5 if not noc_ else 1.6
    def obram(xa,xb,za,zb,y,prog=True):   # deskowanie otworu: zakrywa czoła bali
        bm=bmesh.new(); [deska(bm,(x,y,(za+zb)/2),(.06,.40,zb-za+.06),None,.008) for x in (xa,xb)]; deska(bm,((xa+xb)/2,y,zb),(xb-xa+.12,.40,.06),None,.008); prog and deska(bm,((xa+xb)/2,y,za),(xb-xa+.12,.44,.07),None,.010)
        for sy in (-1,1): [deska(bm,(x+k*.07,y+sy*.20,(za+zb)/2+.03),(.16,.04,zb-za+.24),None,.010) for x,k in ((xa,-1),(xb,1))]; deska(bm,((xa+xb)/2,y+sy*.205,zb+.09),(xb-xa+.44,.045,.17),None,.012)
        kon(bm,'Obramowanie',m['des'])
    obram(X0+1.40,X0+2.90,ZF,2.22,Y1,False); obram(X0+3.40,X0+5.40,1.08,2.12,Y1)
    for x in (X0,AX1): bm=bmesh.new(); deska(bm,(x,(Y1+AY1)/2+.1,2.72),(.10,AY1-Y1+.2,.42),Matrix.Rotation(-.09,4,'X'),.008); kon(bm,'Podbitka kuchni',bal[0])
    bm=bmesh.new(); deska(bm,((X0+AX1)/2,AY1,2.66),(AX1-X0+.3,.10,.20),None,.008); kon(bm,'Podbitka kuchni',bal[0])
    for x,k in ((X0,-math.pi/2),(X1,math.pi/2)):
        for a,b,za,zb in ow: okno((x,Y0+(a+b)/2,(za+zb)/2),k,b-a-.1,zb-za,sw,.32,(3,2))
    for a in (2.1,10.9): okno((X0+a,Y0,1.85),0,1.5,1.0,sw,.32,(3,2))
    okno((X0,Y1+1.75,1.8),-math.pi/2,1.2,.9,sw,.32,(2,2)); okno((X0+4.15,AY1,1.8),0,1.1,.9,sw,.32,(2,2)); drzwi((-40,Y0-.06,ZF-.02),0,1.05,2.18,(.36,.22,.13),True,0)
    if not noc_:
        for x,y,vx,vy in [(x+(.3 if x<-40 else -.3),Y0+a,1 if x<-40 else -1,0) for x in (X0,X1) for a in (1.8,7.3)]+[(X0+a,Y0+.3,0,1) for a in (2.1,10.9)]+[(X0+.3,Y1+1.75,1,0)]: l=bpy.data.lights.new('dzień z okna','AREA'); l.shape='RECTANGLE'; l.size=1.5; l.size_y=1.0; l.energy=70; l.color=(1,.90,.76); lo=bpy.data.objects.new('dzień z okna',l); lo.location=(x,y,1.95); lo.rotation_euler=Vector((vx,vy,-.35)).to_track_quat('-Z','Y').to_euler(); bibl.kol.objects.link(lo)
    dach(X0-.45,X1+.45,Y0-1.7,Y1+.35,EA+.02,RI,'gont',.3,os='y'); bm=bmesh.new(); sp=lambda y:2.95-.0*(y)
    for i in range(24): deska(bm,(X0+(AX1-X0+.5)*(i+.5)/24-.2,(Y1+AY1)/2+.2,2.86),(.235,AY1-Y1+.8,.05),Matrix.Rotation(-.09,4,'X'),.006)
    kon(bm,'Dach kuchni',bal[0]); bm=bmesh.new(); [deska(bm,(X0+(AX1-X0+.6)*(i+.5)/26-.25,(Y1+AY1)/2+.25+.95*(j-1),2.94-.085*(j-1)+random.uniform(0,.01)),(.215,1.05,.03),Matrix.Rotation(-.11,4,'X'),.006) for i in range(26) for j in range(3)]; kon(bm,'Gont kuchni',mat('gont',**GONT))
    for y in (-72.9,-70.0,-67.1):
        bele((X0+.05,y,EA-.02),(X1-.05,y,EA-.02),.135); bele((-40,y,EA),(-40,y,RI-.35),.10); [bele((-40+s*2.6,y,EA),(-40+s*.1,y,RI-1.0),.075) for s in (-1,1)]; [bele((-40+s*.0,y,RI-.28),(-40+s*6.4,y,EA+.22),.10) for s in (-1,1)]
    [bele((-40+s*3.4,Y0,4.18),(-40+s*3.4,Y1,4.18),.09) for s in (-1,1)]
    # 2. kominek z kociołkiem na wschodniej ścianie
    fx,fy=X1-.42,-70.05; [cegly_kamienne((fx,fy+s*.88,ZF),.36,.24,1.15,kam,.19,.3) for s in (-1,1)]; bm=bmesh.new(); ciosana(bm,(fx-.25,fy,ZF+.06),(1.25,2.5,.16),None,.04,.012); kon(bm,'Palenisko',kam[1]); bm=bmesh.new()
    for i in range(6): ciosana(bm,(X1-.20,fy-.55+.22*i,ZF+.62),(.10,.21,1.0),None,.02,.02)
    kon(bm,'Ściana paleniska',mat('kamień osmolony','#1E1A17',.95,plamy=.4,plskala=5,szum=.8,skala=24)); bm=bmesh.new(); ciosana(bm,(fx-.10,fy,1.45),(.74,2.5,.24),None,.035,.012); kon(bm,'Belka kominka',m['des'])
    z=1.58; w=1.12
    while z<4.3: h=.36; cegly_kamienne((fx+.10,fy,z),.30,w,h+.02,kam,.18,.32); z+=h; w=max(.52,w-.075)
    cegly_kamienne((fx+.10,fy,z),.32,.5,RI-z+.7-1.0,kam,.2,.3); bm=bmesh.new(); [walec(bm,(fx-.05+.12*math.sin(i*2.1),fy-.42,ZF+.20+.08*(i%2)),(fx+.10*math.cos(i*1.7),fy+.42,ZF+.22+.07*((i+1)%2)),.055,10,.05) for i in range(5)]; kon(bm,'Polana',mat('polano w ogniu','#1E120B',.95,0,'#FF7000',.07)); plomien((fx-.02,fy,ZF+.24),.66,230 if noc_ else 170)
    S.tocz((fx-.02,fy,1.02),[(.03,0),(.13,.012),(.205,.08),(.225,.17),(.195,.26),(.20,.29),(.215,.30)],zel,30); bm=bmesh.new(); rura(bm,[(fx-.02,fy+.21*math.cos(t),1.30+.24*math.sin(t)) for t in np.linspace(0,math.pi,15)],.009,6); kon(bm,'Pałąk kotła',zel); bm=bmesh.new(); walec(bm,(fx-.02,fy,1.265),(fx-.02,fy,1.27),.195,26); kon(bm,'Gulasz',mat('gulasz','#5A2410',.35,plamy=.6,plskala=30,szum=.6,skala=60)); para((fx-.05,fy,1.30),.45,.6,(-41,-73,1.8),.22,2)
    glowa_byka((X1-1.02,fy,2.62),(-1,0,-.04),1.12); [S.tocz((fx-.18,fy+s*.95,1.57),[(.05,0),(.065,.02),(.07,.12),(.045,.2),(.04,.26)],glin,22) for s in (-1,1)]; sag(X1-1.15,-72.35,ZF,0,1.1,4)
    # 3. stoły i ławy
    for tx in (-42.7,-37.3):
        for ty in (-71.8,-68.6):
            bm=bmesh.new(); [ciosana(bm,(tx,ty+(j-1)*.335,ST-.04),(3.7,.325,.08),None,.02,.006) for j in range(3)]; kon(bm,'Blat stołu',stol); bm=bmesh.new(); [deska(bm,(tx+s*1.35,ty,ST-.115),(.11,.92,.08),None,.012) for s in (-1,1)]; deska(bm,(tx,ty,ZF+.30),(2.6,.09,.13),None,.012); kon(bm,'Oskrzynia',m['des']); [bele((tx+s*1.35,ty-t*.36,ZF),(tx+s*1.35,ty+t*.20,ST-.10),.062) for s in (-1,1) for t in (-1,1)]
            for s in (-1,1): bm=bmesh.new(); ciosana(bm,(tx,ty+s*.90,.53),(3.6,.36,.09),None,.022,.006); kon(bm,'Ława',m['sied']); [bele((tx+t*1.3,ty+s*.90-.15,ZF+.17),(tx+t*1.3,ty+s*.90+.15,ZF+.17),.165) for t in (-1,1)]
            bm=bmesh.new(); deska(bm,(tx,ty,ST+.012),(.62,.26,.024),None,.01); kon(bm,'Deska do chleba',m['jas']); 
            for q in range(2): b=bmesh.new(); bmesh.ops.create_uvsphere(b,u_segments=24,v_segments=14,radius=1,matrix=Matrix.Translation((tx-.14+.28*q,ty+.01,ST+.075))@Matrix.Rotation(.3*q,4,'Z')@Matrix.Diagonal((.125,.085,.062,1))); kon(b,'Bochenek',chl,True); b=bmesh.new(); [deska(b,(tx-.14+.28*q+.045*(c-1),ty+.01,ST+.134-.006*abs(c-1)),(.010,.10,.006),Matrix.Rotation(.35,4,'Z'),.002,seg=1) for c in range(3)]; kon(b,'Nacięcie',mat('mąka','#D9C6A0',.95))
            S.tocz((tx+.52,ty+.05,ST),[(.05,0),(.075,.03),(.088,.11),(.06,.20),(.052,.25),(.062,.27)],glin,26); bm=bmesh.new(); rura(bm,[(tx+.52+.055+.06*math.sin(t),ty+.05,ST+.15+.085*math.cos(t)) for t in np.linspace(0,math.pi,11)],.010,7); kon(bm,'Ucho dzbana',glin,True); lampa_naft((tx-.72,ty,ST),14 if noc_ else 7)
            S.tocz((tx+1.05,ty,ST),[(.06,0),(.115,.02),(.15,.07),(.155,.085),(.14,.08)],stol,28); [kulka((tx+1.05+.065*math.cos(a),ty+.065*math.sin(a),ST+.09),.043,mat('jabłko','#8E1B14',.35,plamy=.5,plskala=14),seg=16) for a in np.linspace(0,6.28,6)[:-1]]; kulka((tx+1.05,ty,ST+.13),.043,mat('jabłko'),seg=16)
            for i in range(6): x=tx-1.35+.54*i; sd=-1 if i%2 else 1; S.tocz((x,ty+sd*.17,ST),[(.032,0),(.038,.006),(.038,.082),(.034,.086)],emal,20); bm=bmesh.new(); rura(bm,[(x+.037+.026*math.sin(t),ty+sd*.17,ST+.043+.027*math.cos(t)) for t in np.linspace(0,math.pi,9)],.0045,6); kon(bm,'Uszko kubka',emal,True)
            for xx in (tx-1.0,tx+1.0): bm=bmesh.new(); rura(bm,[(xx,ty,EA-.1),(xx,ty,2.42)],.007,6); kon(bm,'Zawieszenie',zel); klosz((xx,ty,2.30),(xx,ty,.8),55 if noc_ else 34,112,.52)
    # 4. lada: deski, gruby blat, jedzenie właściciela na drewnianych tacach
    for xa,xb in ((-43.15,-41.05),(-39.1,-34.6)):
        bm=bmesh.new(); n=round((xb-xa)/.19); [deska(bm,(xa+(xb-xa)*(i+.5)/n,-66.42,.56),((xb-xa)/n-.007,.05,.86),None,.008) for i in range(n)]; [deska(bm,(x,-66.12,.56),(.05,.62,.86),None,.008) for x in (xa+.03,xb-.03)]; kon(bm,'Front lady',m['des']); bm=bmesh.new(); ciosana(bm,((xa+xb)/2,-66.14,1.03),(xb-xa+.16,.80,.085),None,.022,.006); kon(bm,'Blat lady',stol); bm=bmesh.new(); [deska(bm,((xa+xb)/2,-66.452,z),(xb-xa,.014,.055),None,.004) for z in (.24,.88)]; kon(bm,'Okucie lady',zel); bm=bmesh.new(); rura(bm,[(xa+.1,-66.60,.30),(xb-.1,-66.60,.30)],.022,10); kon(bm,'Reling',mat('mosiądz','#B08A3C',.32,1,szum=.2,skala=60))
    J=[o for o in bpy.data.objects if 'glass-food-display' in o.get('unity_sciezka','')]; bpy.context.view_layer.update()
    for o in J:   # dwa rzędy z witryny stawiamy na blacie: przód niżej, wypieki na podeście
        zz=min((o.matrix_world@Vector(c)).z for c in o.bound_box); gorny=zz>1.2; o.matrix_world=Matrix.Translation((0,(-.02 if not gorny else .10),(1.10-1.02 if not gorny else -.02)*0+(0.0 if not gorny else 0)))@o.matrix_world
    zmin=min((o.matrix_world@Vector(c)).z for o in J for c in o.bound_box); [setattr(o,'matrix_world',Matrix.Translation((0,0,1.078-zmin))@o.matrix_world) for o in J]; print('jedzenie od',round(zmin,3),[(o['unity_sciezka'].split('/')[-1],round(min((o.matrix_world@Vector(c)).z for c in o.bound_box),2)) for o in J])
    bm=bmesh.new(); jx=[(o.matrix_world@Vector(c)) for o in J if 'Bakery' in o['unity_sciezka'] for c in o.bound_box]; xa,xb,ya,yb,zd=min(v.x for v in jx),max(v.x for v in jx),min(v.y for v in jx),max(v.y for v in jx),min(v.z for v in jx); deska(bm,((xa+xb)/2,(ya+yb)/2,zd-.015),(xb-xa+.06,yb-ya+.04,.03),None,.006); [deska(bm,(x,(ya+yb)/2,(zd+1.05)/2),(.035,yb-ya,zd-1.07),None,.005) for x in (xa+.03,(xa+xb)/2,xb-.03)]; kon(bm,'Podest na wypieki',m['jas'])
    S.tocz((-42.55,-66.12,1.075),[(.10,0),(.155,.02),(.17,.10),(.165,.24),(.175,.255),(.16,.25)],mied,32); bm=bmesh.new(); walec(bm,(-42.55,-66.12,1.29),(-42.55,-66.12,1.295),.155,28); kon(bm,'Zupa',mat('zupa','#8A5A1E',.3,plamy=.5,plskala=26,szum=.4,skala=50)); para((-42.55,-66.12,1.33),.4,.6,(-40.4,-74,1.8),.3,3); bm=bmesh.new(); rura(bm,[(-42.47,-66.16,1.22),(-42.36,-66.22,1.46),(-42.33,-66.25,1.54),(-42.36,-66.27,1.55)],.008,7); kon(bm,'Chochla',zel)
    for i in range(9): b=bmesh.new(); bmesh.ops.create_uvsphere(b,u_segments=20,v_segments=12,radius=1,matrix=Matrix.Translation((-41.85+.19*(i%4)+.09*(i//4%2),-66.10+.10*(i%2),1.13+.085*(i//4)))@Matrix.Rotation(i*.8,4,'Z')@Matrix.Diagonal((.11,.075,.055,1))); kon(b,'Bułka',chl,True)
    for i in range(3): S.tocz((-38.75+.34*i,-66.05,1.075),[(.055,0),(.082,.03),(.09,.14),(.06,.22),(.052,.25),(.06,.265)],(glin,emal,glin)[i],24)
    for i in range(10): S.tocz((-35.35+.10*(i%5),-66.28+.11*(i//5),1.075),[(.032,0),(.038,.006),(.038,.082),(.034,.086)],emal,18)
    b=Vector((-37.30,Y1-.17,2.05)); bm=bmesh.new(); [deska(bm,b+Vector((0,0,.24*(i-2))),(2.30,.05,.235),None,.01) for i in range(5)]; kon(bm,'Tablica menu',m['des']); bm=bmesh.new(); [deska(bm,b+Vector((s*1.12,-.03,0)),(.08,.05,1.28),None,.01) for s in (-1,1)]; kon(bm,'Listwy menu',bal[0]); [napis(t,b+Vector((0,-.031,z)),ROT,r,ma,.003,ANT) for t,z,r,ma in (('DZIŚ W KOTLE',.43,.24,m['krem']),('RANO · JAJECZNICA, CHLEB, MIÓD',.17,.165,m['krem']),('OBIAD · GULASZ, KASZA, SURÓWKA',-.10,.165,m['krem']),('WIECZÓR · PIECZEŃ Z OGNISKA',-.37,.165,m['krem']))]
    [klosz((x,-66.75,2.62),(x,-66.1,1.0),46 if noc_ else 34,100,.5) for x in (-42.1,-38.9,-35.7)]; bm=bmesh.new(); [rura(bm,[(x,-65.62,2.8),(x,-66.4,2.95),(x,-66.75,2.75)],.013,7) for x in (-42.1,-38.9,-35.7)]; kon(bm,'Wysięgnik lampy',zel)
    # 5. kuchnia: kamienny piec z płytą, okap, miedź, półki, zlew, worki
    px,py=-44.55,AY1-.62; cegly_kamienne((px,py,ZF),.86,.42,.78,kam,.19,.3); bm=bmesh.new(); deska(bm,(px,py,ZF+.40),(1.5,.70,.76),None,.02); kon(bm,'Wnętrze pieca',mat('kamień osmolony')); bm=bmesh.new(); deska(bm,(px,py,ZF+.83),(1.98,1.06,.07),None,.012); [rura(bm,okrag((px+a,py-.05,ZF+.868),.15,30),.008,6,True) for a in (-.55,0,.55)]; kon(bm,'Płyta żeliwna',mat('żeliwo','#1B1A1A',.42,.8,szum=.4,skala=80)); bm=bmesh.new(); deska(bm,(px-.35,py-.535,ZF+.42),(.42,.04,.34),None,.01); kon(bm,'Drzwiczki pieca',zel); bm=bmesh.new(); [deska(bm,(px-.35+.075*(i-2),py-.562,ZF+.42),(.022,.012,.20),None,.003) for i in range(5)]; kon(bm,'Żar za kratką',mat('żar kratki','#000000',1,0,'#FF7A18',3.2)); swiatlo((px-.35,py-.75,ZF+.45),14,(1,.5,.2),.08)
    bm=bmesh.new(); V=[bm.verts.new(v) for v in ((px-1.0,AY1-1.2,1.95),(px+1.0,AY1-1.2,1.95),(px+1.0,AY1-.14,1.95),(px-1.0,AY1-.14,1.95),(px-.3,AY1-.62,2.72),(px+.3,AY1-.62,2.72),(px+.3,AY1-.14,2.72),(px-.3,AY1-.14,2.72))]; [bm.faces.new([V[i] for i in q]) for q in ((0,1,5,4),(1,2,6,5),(3,0,4,7),(2,3,7,6))]; kon(bm,'Okap',mied); bm=bmesh.new(); deska(bm,(px,AY1-1.2,1.93),(2.08,.06,.12),None,.012); [deska(bm,(px+s*1.0,AY1-.68,1.93),(.06,1.08,.12),None,.012) for s in (-1,1)]; kon(bm,'Rama okapu',m['des']); cegly_kamienne((px,AY1-.36,2.7),.36,.26,2.3,kam,.2,.3)
    def garnek(x,y,z,r,h,ma,ucho=True): S.tocz((x,y,z),[(r*.88,0),(r,.02),(r,h),(r*1.05,h+.008),(r*.96,h),(r*.95,h*.75)],ma,30); bm=bmesh.new(); ucho and [rura(bm,[(x+s*r,y-.05,z+h*.72),(x+s*(r+.05),y-.045,z+h*.78),(x+s*(r+.05),y+.045,z+h*.78),(x+s*r,y+.05,z+h*.72)],.008,6) for s in (-1,1)]; kon(bm,'Ucha garnka',zel)
    garnek(px-.55,py-.05,ZF+.87,.17,.24,mied); garnek(px,py-.02,ZF+.87,.13,.16,mied); S.tocz((px+.55,py-.05,ZF+.87),[(.12,0),(.15,.03),(.155,.045),(.145,.04)],zel,28); bm=bmesh.new(); rura(bm,[(px+.67,py-.10,ZF+.91),(px+.95,py-.28,ZF+.96)],.011,7); kon(bm,'Rączka patelni',zel); para((px-.55,py-.05,ZF+1.14),.4,.55,(-42,-65.2,1.8),.35,3); bm=bmesh.new(); rura(bm,[(px-.95,AY1-1.25,1.84),(px+.95,AY1-1.25,1.84)],.011,8); kon(bm,'Reling na naczynia',zel)
    for i in range(6): x=px-.8+.32*i; r=(.10,.085,.12,.075,.10,.09)[i]; kulka((x,AY1-1.26,1.55-r*.4),r,mied if i%2==0 else zel,(1,.28,1),22); bm=bmesh.new(); rura(bm,[(x,AY1-1.26,1.55+r*.5),(x,AY1-1.26,1.80),(x,AY1-1.235,1.845)],.007,6); kon(bm,'Hak naczynia',zel)
    sx,sy=X0+.55,Y1+.62; cegly_kamienne((sx,sy,ZF),.34,.44,.62,kam,.2,.28); bm=bmesh.new(); ciosana(bm,(sx,sy,ZF+.70),(.84,1.10,.20),None,.03,.01); kon(bm,'Zlew kamienny',kam[1]); bm=bmesh.new(); deska(bm,(sx,sy,ZF+.798),(.60,.84,.012),None,.004); kon(bm,'Woda w zlewie',mat('woda beczki','#0E1A1C',.04)); bm=bmesh.new(); walec(bm,(X0+.30,sy,ZF+.80),(X0+.30,sy,ZF+1.42),.045,16); rura(bm,[(X0+.30,sy,ZF+1.28),(X0+.46,sy,ZF+1.30),(X0+.52,sy,ZF+1.20)],.022,9); rura(bm,[(X0+.30,sy,ZF+1.42),(X0+.30,sy+.1,ZF+1.56),(X0+.30,sy+.42,ZF+1.44)],.014,7); kon(bm,'Pompa ręczna',zel)
    wx,wy=AX1-.52,-64.05; bm=bmesh.new(); ciosana(bm,(wx,wy,ST+.03),(.78,1.9,.09),None,.02,.006); kon(bm,'Stół roboczy',stol); [bele((wx+a*.28,wy+b*.78,ZF),(wx+a*.28,wy+b*.78,ST),.06) for a in (-1,1) for b in (-1,1)]; bm=bmesh.new(); deska(bm,(wx,wy,.42),(.66,1.7,.05),None,.008); kon(bm,'Półka stołu',m['des']); [garnek(wx,wy-.5+.5*i,.45,.15,.20,(mied,zel,mied)[i]) for i in range(3)]; bm=bmesh.new(); deska(bm,(wx-.05,wy+.35,ST+.09),(.42,.55,.035),None,.01); kon(bm,'Deska do krojenia',m['jas']); bm=bmesh.new(); deska(bm,(wx-.05,wy+.30,ST+.112),(.045,.30,.004),Matrix.Rotation(.4,4,'Z'),.001); kon(bm,'Nóż',mat('stal drążka','#8E8C88',.34,1,szum=.25,skala=120)); [kulka((wx-.12+.07*(i%3),wy+.52+.07*(i//3),ST+.135),.035,mat('cebula','#A8662E',.4,plamy=.3,plskala=12),(1,1,.9),16) for i in range(5)]
    for z in (1.62,2.05):
        bm=bmesh.new(); deska(bm,(AX1-.30,wy,z),(.32,2.2,.045),None,.008); [deska(bm,(AX1-.24,wy+s*.9,z-.10),(.20,.05,.16),None,.008) for s in (-1,1)]; kon(bm,'Półka kuchenna',m['des'])
        for i in range(8): y=wy-.95+.27*i; ma=random.choice((glin,emal,mied,glin)); r=random.uniform(.055,.08); h=random.uniform(.12,.22); S.tocz((AX1-.31,y,z+.023),[(r*.8,0),(r,.02),(r*1.02,h*.6),(r*.8,h*.85),(r*.82,h),(r*.5,h+.015),(.012,h+.03)],ma,20)
    [S.worek((X0+.75+.55*(i%2),AY1-.5-.1*(i%2) if False else Y1+2.35+.05*i,ZF+.15+.30*(i//2)),1.2+i*.4,.8) for i in range(3)]; S.beczka(AX1-.45,AY1-.45,.25,.72)
    for i in range(5): # warkocze cebuli i czosnku, szynki na belce
        x=-43.9+.62*i; bm=bmesh.new(); rura(bm,[(x,Y1+.45,2.72),(x,Y1+.45,2.2)],.009,6); kon(bm,'Sznur',m['lina'])
        if i%2: S.tocz((x,Y1+.45,2.0),[(.025,0),(.06,.04),(.075,.11),(.052,.19),(.025,.26),(.016,.30)],mat('szynka','#6A2A1A',.55,plamy=.5,plskala=9,szum=.5,skala=50),22)
        else: [kulka((x+.045*math.cos(k*2.4),Y1+.45+.045*math.sin(k*2.4),2.62-.065*k),.040,mat('cebula'),(1,1,.9),12) for k in range(9)]
    bele((-46.2,Y1+.45,2.72),(-41.2,Y1+.45,2.72),.06)
    for q in ((-43.8,-63.9,2.5),(-42.2,-63.2,2.5)): (klosz((q[0],q[1],2.42),(q[0],q[1],.8),40,115,.45),sznur((q[0],q[1],2.50),(q[0],q[1],3.4),zel))
    lampa_naft((AX1-.35,wy+.2,ST+.075),8)
    # 6. ganek, szyld, gong, drewno
    for x in (X0+.2,-41.9,-38.1,X1-.2): bele((x,Y0-1.45,0),(x,Y0-1.45,EA+.1),.13); cegly_kamienne((x,Y0-1.45,-.02),.26,.26,.42,kam,.18,.26); wiazanie((x,Y0-1.45,EA-.25),(0,0,1),.13,5)
    bele((X0-.2,Y0-1.45,EA+.12),(X1+.2,Y0-1.45,EA+.12),.13); bm=bmesh.new(); [deska(bm,(-40+(i-26)*.25,Y0-.82,.045),(.243,1.55,.07),None,.007) for i in range(53)]; kon(bm,'Deski ganku',m['des']); bm=bmesh.new(); deska(bm,(-40,Y0-1.60,2.86),(3.0,.08,.60),None,.03); kon(bm,'Szyld stołówki',m['des']); napis('STOŁÓWKA',(-40,Y0-1.645,2.85),ROT,.52,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.010,ANT); [klosz((-40+s*.9,Y0-2.15,3.28),(-40+s*.7,Y0-1.6,2.85),26,110,.45) for s in (-1,1)]; bm=bmesh.new(); [rura(bm,[(-40+s*.9,Y0-1.5,3.25),(-40+s*.9,Y0-1.9,3.5),(-40+s*.9,Y0-2.15,3.4)],.012,7) for s in (-1,1)]; kon(bm,'Wysięgnik lampy',zel)
    glowa_byka((-40,Y0-.72,4.55),(0,-1,-.05),1.05); bm=bmesh.new(); P=[(-37.4,Y0-1.45,2.35),(-37.62,Y0-1.45,1.95),(-37.18,Y0-1.45,1.95)]; rura(bm,[Vector(P[1])+Vector((.10,0,0)),P[1],P[0],P[2],Vector(P[2])-Vector((.02,0,0))],.014,9); kon(bm,'Trójkąt na posiłek',mat('stal drążka','#8E8C88',.34,1,szum=.25,skala=120)); bm=bmesh.new(); rura(bm,[(-37.4,Y0-1.45,2.36),(-37.4,Y0-1.45,3.1)],.008,6); kon(bm,'Sznur',m['lina'])
    for x in (-44.3,-35.7): bm=bmesh.new(); ciosana(bm,(x,Y0-.55,.50),(2.0,.38,.09),None,.022,.006); kon(bm,'Ławka na ganku',m['sied']); [bele((x+s*.7,Y0-.72,.26),(x+s*.7,Y0-.38,.26),.17) for s in (-1,1)]
    S.beczka(-41.0,Y0-.5); sag(X1+.55,-72.2,0,math.pi/2,2.2,6); [lampa_naft((x,Y0-1.32,2.3),12,.5) for x in (-41.7,-38.3)]
    bm=bmesh.new(); [ciosana(bm,(-40+random.uniform(-.08,.08)+(i%3-1)*.62,Y0-1.95-.52*(i//3),.0),(.56,.46,.09),Matrix.Rotation(random.uniform(-.06,.06),4,'Z'),.05,.02) for i in range(9)]; kon(bm,'Dojście',kam[1])
    def sz(x,y):
        if X0-.35<x<X1+.35 and Y0-1.75<y<Y1+.3 or X0-.3<x<AX1+.4 and Y1<y<AY1+.4 or abs(x+40)<1.1 and y<Y0: return 0
        g=noise.noise(Vector((x*.26,y*.26,91)))*.5+.5; kr=max(X0-.35-x,x-X1-.35,Y0-1.75-y,y-(AY1+.4 if x<AX1+.4 else Y1+.3)); return min(1,.85*math.exp(-max(0,kr)/.5)+max(0,(g-.36)*1.9)*max(0,1-kr/9))
    print('trawa',trawnik(16000,(-55,-26,-84,-54),sz,(.13,.30)))
if __name__=='__main__':
    szer,spp,widoki=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3].split(','); pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; t0=time.time(); sc=otworz(BAZA+'oboz.blend','PREMIUM · stołówka'); buduj(pora=='noc'); print('budowa',round(time.time()-t0),'s',flush=True); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_stolowka.blend',compress=True)
    KAM={'zewn':((-34.6,-83.2,1.95),(-40.3,-73.5,2.2),56),'srodek':((-41.6,-74.1,1.85),(-38.6,-67.4,1.35),78),'lada':((-39.9,-69.9,1.75),(-39.2,-65.8,1.35),72),'kuchnia':((-42.35,-64.75,1.8),(-44.9,-62.5,1.2),84)}
    if pora=='noc': noc(1.0); e=.9
    else: slonce(-60,32,3.6,(1,.86,.68)); e=.95
    for w in widoki:
        if w!='zewn' and not any(o.name.startswith('dopełnienie') for o in bibl.kol.objects): pole((-40,-70,4.6),60,5.0,(1,.82,.60)); pole((-43.7,-63.8,2.7),18,2.0,(1,.82,.60))
        render(BAZA+f"v/so_po_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e if w!='zewn' else (-.15 if pora!='noc' else 1.0))
