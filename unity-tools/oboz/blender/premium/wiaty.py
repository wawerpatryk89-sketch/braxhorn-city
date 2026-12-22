"""Ring 1 pod gołym niebem, pawilon z Ringiem 2 i workami, wiata z dziesięcioma workami."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from chata import *
import arena_glowna as A
def czysc(warunek,x0,x1,y0,y1):
    print('stare',usun(warunek))
    for o in [o for o in bpy.data.objects if (o.type=='LIGHT' and o.data.type!='SUN' or o.name.startswith('Napis · ')) and x0<o.matrix_world.translation.x<x1 and y0<o.matrix_world.translation.y<y1]: bpy.data.objects.remove(o)
def ring_w(cx,cy,dz,kat,otw=0.0):
    k=bibl.kol; st=set(k.objects); z=(A.CX,A.CY); A.CX,A.CY=0.,0.; A.ring_premium(otw,False); A.CX,A.CY=z; przestaw([o for o in k.objects if o not in st],(cx,cy,dz),kat)
def worek_tr(x,y,zb,L=1.35,r=.19):
    """Skórzany worek na łańcuchu, zszywany z pasów."""
    m=S.m_; zt=zb-.62; S.tocz((x,y,zt-L),[(r*.80,0),(r*.96,.03),(r,.09),(r*1.02,L*.5),(r,L-.06),(r*.9,L)],m['sk'],34,n='Worek skórzany'); bm=bmesh.new(); [rura(bm,okrag((x,y,zt-L+z),r*q,36),.007,6,True) for z,q in ((.07,1.0),(.36,1.018),(.70,1.02),(1.04,1.016),(L-.05,1.0))]; [rura(bm,[(x+r*1.01*math.cos(a),y+r*1.01*math.sin(a),zt-L+.06+t*(L-.12)) for t in np.linspace(0,1,9)],.005,5) for a in np.linspace(0,2*math.pi,5)[:-1]]; kon(bm,'Szwy worka',m['lina']); bm=bmesh.new(); [walec(bm,(x,y,zt-L+z-.05),(x,y,zt-L+z+.05),r*1.024,34) for z in (.18,)]; kon(bm,'Pas worka',m['skc'])
    bm=bmesh.new(); [rura(bm,[(x+r*.92*math.cos(a),y+r*.92*math.sin(a),zt-.01),(x+.02*math.cos(a),y+.02*math.sin(a),zt+.27)],.009,6) for a in np.linspace(.4,2*math.pi+.4,5)[:-1]]
    for i in range(5): n=A.ogniwo(bm); bmesh.ops.transform(bm,matrix=Matrix.Translation((x,y,zt+.31+.085*i))@Matrix.Rotation(i%2*math.pi/2,4,'Z')@Matrix.Scale(.9,4),verts=n)
    kon(bm,'Łańcuch worka',m['zel'],True); wiazanie((x,y,zb+.15),(1,0,0),.17,3)
def rama_workow(x0,x1,y,zb,xs,slupy=True):
    bele((x0-.35,y,zb+.15),(x1+.35,y,zb+.15),.165); 
    if slupy:
        for x in (x0,x1): bele((x,y,0),(x,y,zb+.25),.18,.165,seg=22); cegly_kamienne((x,y,0),.32,.32,.40,S.m_['kam'],.18,.27); wiazanie((x,y,zb+.15),(1,0,0),.17,7); s=1 if x==x0 else -1; bele((x,y,zb-.75),(x+s*.8,y,zb+.05),.075)
    [worek_tr(x,y,zb) for x in xs]
def ring1(noc_=False):
    m=S.m_; czysc(lambda p:p[16:].startswith('Ring 1'),-31,-15,7,23); ring_w(-23,15,-.07,math.pi/2,.0); plac(-28.6,-17.4,9.4,20.6)
    for a,b in ((-20.3,9.6),(-25.7,9.6),(-20.3,20.4),(-25.7,20.4)): lawa(a,b,0)
    for a,b in ((-17.6,12.3),(-17.6,17.7),(-28.4,11.4),(-28.4,18.6)): lawa(a,b,math.pi/2)
    [maszt((x,y),(-23,15),5.4,1500 if noc_ else 900,.8 if False else 1.2,2,1.0,86) for x,y in ((-29.4,21.4),(-16.6,21.4),(-29.4,8.6),(-16.6,8.6))]
def plac(x0,x1,y0,y1): S.plac(x0,x1,y0,y1,'zrębki')
def lawa(x,y,kat,L=2.3):
    m=S.m_; O=Matrix.Translation((x,y,0))@Matrix.Rotation(kat,4,'Z'); bm=bmesh.new(); ciosana(bm,O@Vector((0,0,.47)),(L,.38,.10),O.to_3x3().to_4x4(),.025,.007); kon(bm,'Ława',m['sied']); [bele(O@Vector((s*(L/2-.35),-.18,.26)),O@Vector((s*(L/2-.35),.18,.26)),.165) for s in (-1,1)]
def pawilon(noc_=False):
    m=S.m_; zost=lambda p:'mural BRAXHORN' in p; czysc(lambda p:(p[16:].startswith('Pawilon treningowy') or p[16:].startswith('Ring 2') or p[16:].startswith('4 worków')) and not ('Oryginalny mural' in p),-23,23,41,61)
    X0,X1,Y0,Y1=-21.,21.,43.,59.; bm=bmesh.new(); q=X0
    podl(X0,X1,Y0,Y1,'x')
    for y in (43.5,58.5):
        xs=[-20,-10,-2.6,2.6,10,20] if y<50 else [-20,-10,0,10,20]
        for x in xs:
            bele((x,y,0),(x,y,5.25),.25,.225,seg=24); cegly_kamienne((x,y,0),.42,.42,.62,m['kam'],.2,.32); wiazanie((x,y,5.0),(0,0,1),.23,8)
            for s in (-1,1): (X0<x+s*1.6<X1) and bele((x+s*.05,y,3.9),(x+s*1.45,y,5.22),.10)
        bele((X0-.4,y,5.45),(0.05,y,5.45),.23); bele((-.05,y,5.45),(X1+.4,y,5.45),.23); wiazanie((0,y,5.45),(1,0,0),.235,14)
    for x in (-20,-15,-10,-5,0,5,10,15,20):
        bele((x,43.1,5.62),(x,58.9,5.62),.17); bele((x,51,5.6),(x,51,7.55),.12); [bele((x,51+s*7.4,5.75),(x,51+s*.1,7.6),.13) for s in (-1,1)]; [bele((x,51+s*3.6,5.65),(x,51+s*.15,6.9),.085) for s in (-1,1)]
    dach(X0-.6,X1+.6,Y0-.5,Y1+.5,5.72,8.0,'gont',.5,os='x')
    for x in (X0+.92,X1-.92):   # ściany pod muralami właściciela
        d=1 if x<0 else -1; bm=bmesh.new(); [deska(bm,(-20.16 if x<0 else 19.96,45.8+.26*i,2.95),(.07,.252,5.5),None,.010) for i in range(41)]; kon(bm,'Ściana pod muralem',m['des']); [bele((-20.34 if x<0 else 19.79,y,0),(-20.34 if x<0 else 19.79,y,5.7),.13) for y in (45.7,51,56.3)]
    bm=bmesh.new(); [deska(bm,(0,43.19,4.40+.262*i),(12.4-.05*(i%2),.08,.255),None,.012) for i in range(4)]; kon(bm,'Szyld pawilonu',m['des']); bm=bmesh.new(); [deska(bm,(s*4.9,43.07,4.8),(.09,.014,1.06),None,.004) for s in (-1,1)]; kon(bm,'Okucie szyldu',m['zel']); napis('BRAXHORN · OBÓZ TRENINGOWY',(0,43.07,4.78),ROT,.86,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.012,ANT); [klosz((x,42.0,5.05),(x*.95,43.1,4.7),60,112,.6) for x in (-4,0,4)]; bm=bmesh.new(); [rura(bm,[(x,43.2,5.2),(x,42.4,5.35),(x,42.0,5.2)],.016,8) for x in (-4,0,4)]; kon(bm,'Wysięgnik lampy',m['zel'])
    [glowa_byka((x,42.80,3.55),(0,-1,-.05),.92) for x in (-2.6,2.6)]
    ring_w(-12,51,.03,math.pi/2,.0); rama_workow(9.1,14.9,49,2.55,(10.9,13.1)); rama_workow(9.1,14.9,53,2.55,(10.9,13.1)); [bele((x,49,2.72),(x,53,2.72),.12) for x in (9.1,14.9)]
    for x in (-18.2,-5.6): [lawa(x,y,math.pi/2,2.6) for y in (47.6,54.4)]
    lawa(3.2,56.6,0,3.0); S.beczka(5.2,56.9); S.beczka(-19.2,57.2); [S.pilka((6.6+.42*i,56.9,.12+.17),.17) for i in range(3)]
    for x,y,mo in ((-14.5,48.6,1),(-9.5,48.6,1),(-14.5,53.4,1),(-9.5,53.4,1),(12,47.4,.6),(12,54.6,.6),(3,51,.5),(17.5,51,.5)): bm=bmesh.new(); rura(bm,[(x,y,6.2),(x,y,4.55)],.010,6); kon(bm,'Zawieszenie',m['zel']); klosz((x,y,4.42),(x+(-12-x)*.35 if x<0 else x,y+(51-y)*.35,1.0),(520 if noc_ else 300)*mo,104,.85)
    [choragiew((x,43.27,4.05),0,.85,2.1,liny=5.25) for x in (-15,15,-7.6,7.6)]
def podl(X0,X1,Y0,Y1,os_='x'):
    pod=[drewno(f'podłoga hali {i}',q) for i,q in enumerate(((.60,.44,.31),(.52,.38,.27),(.67,.49,.34)))]; pk=[[],[],[]]; y=Y0
    while y<Y1-.01:
        w=min(random.uniform(.24,.32),Y1-y); x=X0-random.uniform(0,3)
        while x<X1: l=random.uniform(3.6,5.6); a,b=max(x,X0),min(x+l,X1); b-a>.1 and pk[random.randrange(3)].append(((a+b)/2,y+w/2,b-a-.006,w-.006)); x+=l
        y+=w
    for i in range(3): A.grupa('Podłoga pawilonu',pk[i],lambda bm,p:deska(bm,(p[0],p[1],.09),(p[2],p[3],.06),None,.005,seg=1),pod[i],30)
    for a,b in (((X0,Y0),(X1,Y0)),((X0,Y1),(X1,Y1)),((X0,Y0),(X0,Y1)),((X1,Y0),(X1,Y1))):
        a,b=Vector((*a,.03)),Vector((*b,.03)); e_=(b-a).normalized()*(.128 if a.y==b.y else -.10); a,b=a-e_,b+e_; L=(b-a).length; n=round(L/3); [bele(a.lerp(b,i/n),a.lerp(b,(i+1)/n-.004),.13) for i in range(n)]
def worki10(noc_=False):
    m=S.m_; czysc(lambda p:p[16:].startswith('10 worków'),-31,-14,-44.5,-35.5); X0,X1=-29.2,-16.8; plac(X0-.7,X1+.7,-43.2,-36.8); xs=(-27.4,-25.2,-23.0,-20.8,-18.6)
    for y in (-42,-38): rama_workow(X0,X1,y,2.35,xs); bele((-23,y,0),(-23,y,2.4),.15) if False else None
    [bele((x,-42.6,2.72),(x,-37.4,2.72),.13) for x in (X0,-25.1,-21,X1)]; [bele((x,-40,2.72),(x,-40,3.75),.09) for x in (X0,-23,X1)]; [bele((x,-40+s*2.7,2.85),(x,-40,3.8),.09) for x in (X0,-25.1,-21,X1) for s in (-1,1)]; dach(X0-.9,X1+.9,-43.1,-36.9,2.92,4.05,'gont',.35,os='x')
    bm=bmesh.new(); deska(bm,(-23,-43.35,2.58),(3.6,.08,.52),None,.03); kon(bm,'Szyld worków',m['des']); napis('WORKI',(-23,-43.40,2.57),ROT,.46,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.010,ANT); [klosz((x,-40,2.62),(x,-40,.6),110 if noc_ else 60,118,.6) for x in (-27,-23,-19)]; bm=bmesh.new(); [rura(bm,[(x,-40,3.7),(x,-40,2.75)],.009,6) for x in (-27,-23,-19)]; kon(bm,'Zawieszenie',m['zel']); lawa(-30.6,-40,math.pi/2); S.beczka(-30.6,-37.8)
def buduj(noc_=False):
    S.materialy(); ring1(noc_); pawilon(noc_); worki10(noc_); trawa_wokol([(-28.8,-17.2,9.2,20.8),(-21.3,21.3,42.7,59.3),(-30,-16,-43.4,-36.6)],52000,(-36,26,-50,64),211)
if __name__=='__main__':
    szer,spp,widoki=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3].split(','); pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; t0=time.time(); otworz(BAZA+'oboz.blend','PREMIUM · ringi i worki'); buduj(pora=='noc'); print('budowa',round(time.time()-t0),'s',flush=True); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_wiaty.blend',compress=True)
    KAM={'ring1':((-32.6,9.6,2.6),(-22.8,15.0,1.35),60),'pawilon':((8.6,33.2,2.1),(-1.5,46,3.0),64),'pawilon_srodek':((1.6,45.2,2.1),(-11,52,1.9),70),'worki4':((6.6,46.0,1.9),(12.6,51.8,1.7),62),'worki10':((-31.8,-46.6,2.0),(-22.6,-40,1.6),58)}
    if pora=='noc': noc(1.0); e=.9
    else: slonce(-125,32,3.6,(1,.87,.70)); e=-.1
    for w in widoki: render(BAZA+f"v/wi_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e+(1.1 if w in ('pawilon_srodek','worki4') and pora!='noc' else 0))
