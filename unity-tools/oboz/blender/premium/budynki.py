"""Punkt medyczny i magazyn: te same chaty z bali co reszta obozu, z porządnym środkiem."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from chata import *
import chata as CH_
def czysc(nazwy,x0,x1,y0,y1):
    print('stare',usun(lambda p:any(p[16:].startswith(n) for n in nazwy)))
    for o in [o for o in bpy.data.objects if o.type=='LIGHT' and o.data.type!='SUN' and x0<o.matrix_world.translation.x<x1 and y0<o.matrix_world.translation.y<y1]: bpy.data.objects.remove(o)
def polka(x,y,z,w,g,kat=0,ma=None): O=Matrix.Translation((x,y,z))@Matrix.Rotation(kat,4,'Z'); bm=bmesh.new(); deska(bm,O@Vector((0,0,0)),(w,g,.04),O.to_3x3().to_4x4(),.008); [deska(bm,O@Vector((s*(w/2-.15),.03,-.09)),(.05,g*.7,.14),O.to_3x3().to_4x4(),.008) for s in (-1,1)]; kon(bm,'Półka',ma or S.m_['des'])
def posciel(x,y,kat):
    m=S.m_; O=Matrix.Translation((x,y,0))@Matrix.Rotation(kat,4,'Z'); R3=O.to_3x3().to_4x4(); [bele(O@Vector((a*.46,b*.98,ZF)),O@Vector((a*.46,b*.98,ZF+(1.0 if b>0 else .72))),.055) for a in (-1,1) for b in (-1,1)]; bm=bmesh.new(); [deska(bm,O@Vector((a*.46,0,ZF+.38)),(.06,1.95,.17),R3,.012) for a in (-1,1)]; [deska(bm,O@Vector((0,b*.98,ZF+z)),(.90,.05,.20),R3,.012) for b,z in ((1,.62),(1,.86),(-1,.42),(-1,.62))]; kon(bm,'Rama łóżka',m['des']); bm=bmesh.new(); deska(bm,O@Vector((0,0,ZF+.53)),(.88,1.90,.17),R3,.05,seg=5); kon(bm,'Materac',mat('len jasny','#C9C0AB',.95,szum=.8,skala=260),True); bm=bmesh.new(); deska(bm,O@Vector((0,.70,ZF+.665)),(.62,.38,.13),R3,.055,seg=6); kon(bm,'Poduszka',mat('płótno białe','#DAD5C8',.95,szum=.5,skala=240),True)
    G=[]; bm=bmesh.new()
    for j in range(19):
        yy=-.93+1.30*j/18; G.append([bm.verts.new(O@Vector((xx,yy,zz+.006*noise.noise(Vector((xx*5+x,yy*5,2)))))) for xx,zz in ((-.475,ZF+.36),(-.47,ZF+.56),(-.44,ZF+.625),(-.22,ZF+.635),(0,ZF+.64),(.22,ZF+.635),(.44,ZF+.625),(.47,ZF+.56),(.475,ZF+.36))])
    for a,b in zip(G,G[1:]):
        for c in range(8): bm.faces.new((a[c],a[c+1],b[c+1],b[c])).smooth=True
    kon(bm,'Koc',mat('koc zielony','#26382A',.96,szum=.9,skala=200,sheen=.3),True); bm=bmesh.new(); [deska(bm,O@Vector((0,-.25,ZF+.648)),q,R3,.002) for q in ((.09,.30,.006),(.30,.09,.0075))]; kon(bm,'Krzyż',mat('płótno białe'))
def sloje(x,y,z,n,krok,kat=0):
    e=Vector((math.cos(kat),math.sin(kat),0)); sz_=mat('szkło bursztynowe','#4A2208',.08); zi=mat('szkło zielone','#1B3322',.08)
    for i in range(n): p=Vector((x,y,z))+e*krok*i; r=random.uniform(.035,.055); h=random.uniform(.10,.19); S.tocz(p,[(r*.9,0),(r,.012),(r,h*.70),(r*.55,h*.86),(r*.5,h),(r*.62,h+.004),(r*.62,h+.03),(.006,h+.034)],random.choice((sz_,zi,mat('emalia kubek','#D8D2C2',.3,szum=.1,skala=40))),18); 
        
def medyczny(noc_=False):
    m=S.m_; czysc(('Punkt medyczny',),-30,-20,-89.5,-81); X0,X1,Y0,Y1=-29.2,-20.8,-88.0,-81.9; ok=[(1.0,2.5,1.3,2.35)]
    chata(X0,X1,Y0,Y1,2.95,5.0,-25,1.05,[(1.0,2.5,1.3,2.35),(5.95,7.45,1.3,2.35)],[(2.3,3.9,1.3,2.35)],[(1.2,2.6,1.4,2.35),(5.8,7.2,1.4,2.35)],noc_,szyld='PUNKT MEDYCZNY',kolor=(.13,.24,.15))
    s=(-23.0,Y0-1.62,2.70); bm=bmesh.new(); deska(bm,(-22.55,Y0-1.60,2.70),(.62,.06,.62),None,.02); kon(bm,'Tabliczka krzyża',mat('emalia zielona','#1C5A36',.35,szum=.1,skala=40)); bm=bmesh.new(); [deska(bm,(-22.55,Y0-1.637,2.70),q,None,.006) for q in ((.13,.012,.42),(.42,.0135,.13))]; kon(bm,'Biały krzyż',mat('emalia biała','#E4E0D4',.35,szum=.1,skala=40))
    [posciel(x,Y1-1.25,0) for x in (-27.9,-25.0,-22.1)]
    for x in (-26.45,-23.55):   # parawany z płótna
        bm=bmesh.new(); G=[[bm.verts.new((x+.05*math.sin(j*1.35),Y1-.35-2.0*j/26,z)) for z in np.linspace(.30,2.05,8)] for j in range(27)]
        for a,b in zip(G,G[1:]):
            for c in range(7): bm.faces.new((a[c],a[c+1],b[c+1],b[c])).smooth=True
        o=kon(bm,'Parawan',mat('płótno białe'),True); md=o.modifiers.new('g','SOLIDIFY'); md.thickness=.006; bele((x,Y1-.2,2.10),(x,Y1-2.45,2.10),.022,ma=m['jasny']); [bele((x,yy,ZF),(x,yy,2.14),.03) for yy in (Y1-.25,Y1-2.42)]
    # apteczna szafa, biurko, umywalka, nosze
    bm=bmesh.new(); deska(bm,(X0+.38,-86.35,ZF+.95),(.46,1.7,1.9),None,.012); kon(bm,'Szafa apteczna',m['des']); bm=bmesh.new(); [deska(bm,(X0+.62,-87.0+.27*c,ZF+.18+.17*r),(.03,.25,.15),None,.006) for c in range(6) for r in range(4)]; [deska(bm,(X0+.62,-86.78+.86*c,ZF+1.42),(.03,.80,.82),None,.008) for c in range(2)]; kon(bm,'Szuflady',m['jas2']); [kulka((X0+.645,-87.0+.27*c,ZF+.18+.17*r),.014,m['mosi'],seg=10) for c in range(6) for r in range(4)]; [kulka((X0+.65,-86.35+s*.06,ZF+1.40),.018,m['mosi'],seg=12) for s in (-1,1)]; sloje(X0+.38,-87.0,ZF+1.90,7,.21,math.pi/2)
    bm=bmesh.new(); ciosana(bm,(-27.2,-87.25,.86),(1.6,.72,.07),None,.02,.005); kon(bm,'Biurko',drewno('blat karczmy',(.58,.41,.28))); [bele((-27.2+a*.68,-87.25+b*.26,ZF),(-27.2+a*.68,-87.25+b*.26,.84),.05) for a in (-1,1) for b in (-1,1)]; lampa_naft((-26.6,-87.4,.895),12); bm=bmesh.new(); [deska(bm,(-27.35,-87.2,.90+.006*i),(.24,.32,.005),Matrix.Rotation(.1*i-.2,4,'Z'),.001,seg=1) for i in range(5)]; kon(bm,'Karty zdrowia',mat('papier','#D6CBAE',.9)); sloje(-27.85,-87.42,.895,4,.13); bele((-27.2,-86.45,ZF),(-27.2,-86.45,.55),.19,seg=22,ma=m['jasny'])
    bm=bmesh.new(); ciosana(bm,(X1-.42,-86.7,.80),(.56,1.2,.07),None,.02,.005); kon(bm,'Umywalka',m['sied']); [bele((X1-.42+a*.2,-86.7+b*.48,ZF),(X1-.42+a*.2,-86.7+b*.48,.78),.045) for a in (-1,1) for b in (-1,1)]; S.tocz((X1-.42,-86.85,.835),[(.12,0),(.20,.03),(.235,.10),(.245,.105),(.225,.095),(.19,.03),(.02,.02)],mat('emalia biała'),34); S.tocz((X1-.42,-86.38,.835),[(.06,0),(.085,.03),(.095,.13),(.06,.24),(.055,.30),(.068,.33)],mat('emalia biała'),26); polka(X1-.255,-86.7,1.75,1.3,.26,math.pi/2); sloje(X1-.32,-87.2,1.775,6,.2,math.pi/2)
    for i in range(6): bm=bmesh.new(); walec(bm,(X1-.36,-85.2+.14*i if i<4 else -85.1+.14*(i-4),.98+(.10 if i>3 else 0)),(X1-.26,-85.2+.14*i if i<4 else -85.1+.14*(i-4),.98+(.10 if i>3 else 0)),.055,18); kon(bm,'Bandaż',mat('płótno białe'))
    polka(X1-.275,-84.95,.90,.9,.30,math.pi/2); [bele((X1-.22,-84.1+.55*i,ZF),(X1-.15,-84.1+.55*i,2.45),.028,ma=m['jasny']) for i in range(2)]; bm=bmesh.new(); deska(bm,(X1-.20,-83.82,1.30),(.012,.52,1.75),Matrix.Rotation(.028,4,'Y'),.003); kon(bm,'Nosze',m['plo'])
    for x,y in ((-27.2,-86.4),(-23.0,-86.2),(-25,-84.0)): bm=bmesh.new(); rura(bm,[(x,y,2.9),(x,y,2.42)],.007,6); kon(bm,'Zawieszenie',m['zel']); klosz((x,y,2.32),(x,y,.8),58 if noc_ else 44,115,.5)
    bm=bmesh.new(); ciosana(bm,(-23.3,-86.6,.62),(.72,1.95,.10),None,.03,.006); kon(bm,'Kozetka',m['sied']); bm=bmesh.new(); deska(bm,(-23.3,-86.6,.70),(.68,1.88,.09),None,.035,seg=4); kon(bm,'Obicie kozetki',m['sk'],True); [bele((-23.3+a*.26,-86.6+b*.78,ZF),(-23.3+a*.26,-86.6+b*.78,.58),.05) for a in (-1,1) for b in (-1,1)]
def zwoj(p,r=.18,n=5,os_='z',ma=None):
    bm=bmesh.new(); p=Vector(p); ax=(Vector((1,0,0)),Vector((0,1,0))) if os_=='z' else (Vector((1,0,0)),Vector((0,0,1))) if os_=='y' else (Vector((0,1,0)),Vector((0,0,1))); w=ax[0].cross(ax[1]); [rura(bm,okrag(p+w*.028*(i%n)+Vector((random.uniform(-.006,.006),random.uniform(-.006,.006),0)),r-.03*(i//n),28,ax),.015,6,True) for i in range(n*2)]; kon(bm,'Zwój liny',ma or S.m_['lina'],True)
def magazyn(noc_=False):
    m=S.m_; czysc(('Magazyn',),-30,-20,-71.5,-63); X0,X1,Y0,Y1=-29.2,-20.8,-70.0,-63.9
    chata(X0,X1,Y0,Y1,2.95,5.0,-25,1.25,[(5.95,7.45,1.3,2.35)],[(2.5,3.8,1.5,2.35)],[],noc_,szyld='MAGAZYN',kolor=(.42,.20,.12)); r=random.Random(4)
    for x0,x1 in ((-28.9,-25.3),(-24.7,-21.1)):   # regały pod północną ścianą
        [bele((x,Y1-d,ZF),(x,Y1-d,2.62),.05) for x in (x0,(x0+x1)/2,x1) for d in (.25,.72)]
        for z in (.30,.95,1.60,2.25):
            bm=bmesh.new(); [deska(bm,((x0+x1)/2,Y1-.28-.145*i,z),(x1-x0+.12,.138,.04),None,.008) for i in range(4)]; kon(bm,'Półka regału',m['jas2']); x=x0+.35
            while x<x1-.2:
                t=r.choice('skzbcwp'); y=Y1-.48; zz=z+.022
                if t in 'sk': w=r.uniform(.42,.58); h=r.uniform(.26,.40); bm=bmesh.new(); k=3; [deska(bm,(x,y+s*.19,zz+h*(i+.5)/k),(w,.022,h/k-.008),None,.004,seg=1) for i in range(k) for s in (-1,1)]; [deska(bm,(x+s*(w/2-.011),y,zz+h*(i+.5)/k),(.022,.36,h/k-.008),None,.004,seg=1) for i in range(k) for s in (-1,1)]; deska(bm,(x,y,zz+.01),(w-.03,.36,.02),None,.003,seg=1); [deska(bm,(x+a*(w/2-.04),y-.206,zz+h/2),(.05,.016,h),None,.004,seg=1) for a in (-1,1)]; kon(bm,'Skrzynka',m[r.choice(('jas','jas2','des'))]); [kulka((x+r.uniform(-w/2+.09,w/2-.09),y+r.uniform(-.1,.1),zz+h-.02),.07,m[r.choice(('sk','skc','skz'))],seg=14) for _ in range(4)] if t=='s' else None; x+=w/2+.32
                elif t=='z': zwoj((x,y,zz+.02),.17,4); x+=.42
                elif t=='b': S.tocz((x,y,zz),[(.12,0),(.13,.01),(.13,.30),(.12,.31),(.02,.315)],mat('puszka','#4A4B42',.4,.7,szum=.3,skala=40),24); x+=.32
                elif t=='c': [lampa_naft((x+.18*i,y,zz),0) for i in range(2)]; x+=.42
                elif t=='w': S.worek((x,y,zz+.13),0,.72); x+=.60
                else: bm=bmesh.new(); [deska(bm,(x,y,zz+.03+.055*i),(.46,.36,.05),Matrix.Rotation(r.uniform(-.05,.05),4,'Z'),.02,seg=3) for i in range(5)]; kon(bm,'Koce w stosie',r.choice((m['bordo'],mat('koc zielony','#26382A',.96,szum=.9,skala=200,sheen=.3),m['plo'])),True); x+=.56
    bm=bmesh.new(); ciosana(bm,(X0+.50,-67.8,.94),(.76,2.6,.10),None,.025,.007); kon(bm,'Warsztat',m['sied']); [bele((X0+.50+a*.25,-67.8+b*1.1,ZF),(X0+.50+a*.25,-67.8+b*1.1,.90),.075) for a in (-1,1) for b in (-1,1)]; bm=bmesh.new(); deska(bm,(X0+.62,-68.6,1.05),(.22,.14,.14),None,.02); deska(bm,(X0+.82,-68.6,1.05),(.06,.16,.14),None,.015); walec(bm,(X0+.70,-68.6,1.02),(X0+1.02,-68.6,1.02),.016,10); walec(bm,(X0+1.0,-68.72,1.02),(X0+1.0,-68.48,1.02),.010,8); kon(bm,'Imadło',m['zel']); lampa_naft((X0+.42,-67.0,.99),12)
    stl=mat('stal drążka','#8E8C88',.34,1,szum=.25,skala=120); bm=bmesh.new(); deska(bm,(X0+.17,-66.0,1.95),(.05,2.2,.14),None,.01); kon(bm,'Wieszak narzędzi',m['des'])
    for i in range(6):
        y=-66.9+.36*i; bele((X0+.27,y,.75),(X0+.24,y,1.95),.017,ma=m['jasny']); bm=bmesh.new()
        if i%3==0: V=[bm.verts.new(v) for v in ((X0+.255,y-.04,1.88),(X0+.255,y+.16,1.93),(X0+.255,y+.17,1.72),(X0+.255,y-.04,1.78))]; bm.faces.new(V); e=bmesh.ops.extrude_face_region(bm,geom=bm.faces[:]); [setattr(v.co,'x',v.co.x+.022) for v in e['geom'] if isinstance(v,bmesh.types.BMVert)]
        elif i%3==1: deska(bm,(X0+.25,y,.62),(.02,.23,.32),None,.008)
        else: deska(bm,(X0+.25,y,1.90),(.07,.24,.08),None,.012)
        kon(bm,'Narzędzie',stl)
    for i in range(4): zwoj((X1-.20,-68.9+.62*i,1.85-.12*(i%2)),.22,4,'x'); bm=bmesh.new(); walec(bm,(X1-.14,-68.9+.62*i,2.02-.12*(i%2)),(X1-.30,-68.9+.62*i,2.05-.12*(i%2)),.012,8); kon(bm,'Hak',m['zel'])
    [S.beczka(X1-.55-.62*(i//2),-69.1+.66*(i%2),.27,.80) for i in range(3)]; [S.worek((X1-.65-.06*(i%2),-66.6+.48*(i%3) if i<3 else -66.35+.48*(i-3),ZF+.14+(.28 if i>2 else 0)),.2*i,.86) for i in range(5)]; [S.opona((X0+1.9,Y0+.75,ZF+.16+.31*i),.50,.15) for i in range(3)]
    [bele((-26.6+.16*i,Y0+.35,ZF),(-26.6+.16*i,Y0+.18,2.3),.035,ma=m['jasny']) for i in range(4)]
    for x,y in ((-27.0,-67.2),(-23.0,-67.2)): bm=bmesh.new(); rura(bm,[(x,y,2.9),(x,y,2.42)],.007,6); kon(bm,'Zawieszenie',m['zel']); klosz((x,y,2.32),(x,y,.8),62 if noc_ else 52,118,.5)
    sag(X1+.6,-67,0,math.pi/2,2.0,5); [S.beczka(x,Y0-.55) for x in (-28.4,)]; S.skrzynia((-21.6,Y0-.62),.8,.6,.5)
def buduj(noc_=False):
    S.materialy(); medyczny(noc_); magazyn(noc_); trawa_wokol([(-29.7,-20.3,-89.7,-81.4),(-29.7,-20.3,-71.7,-63.4)],22000,(-36,-14,-93,-58),123)
if __name__=='__main__':
    szer,spp,widoki=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3].split(','); pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; t0=time.time(); otworz(BAZA+'oboz.blend','PREMIUM · punkt medyczny i magazyn'); buduj(pora=='noc'); print('budowa',round(time.time()-t0),'s',flush=True); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_budynki.blend',compress=True)
    KAM={'med_zewn':((-20.6,-95.4,1.95),(-25.2,-87.0,2.0),58),'med_srodek':((-24.0,-87.7,1.8),(-25.8,-83.2,1.05),86),'mag_zewn':((-29.8,-77.4,1.95),(-24.8,-69.0,2.0),58),'mag_srodek':((-23.9,-69.7,1.8),(-25.6,-65.0,1.2),86)}
    if pora=='noc': noc(1.0); e=.9
    else: slonce(-60,32,3.6,(1,.86,.68)); e=.8
    for w in widoki:
        if 'srodek' in w and not any(o.name.startswith('dopełnienie') for o in bibl.kol.objects): [pole((-25,y,3.9),42,4.0,(1,.86,.68)) for y in (-84.9,-66.9)]
        render(BAZA+f"v/bu_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e if 'srodek' in w else (-.15 if pora!='noc' else 1.0))
