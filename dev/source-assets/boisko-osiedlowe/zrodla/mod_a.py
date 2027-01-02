_PC={}
def part_():
    k=2 if LV.L==2 else 0
    if k not in _PC:
        o=S.LINES
        if k: S.LINES=o.simplify(.03).buffer(0)
        _PC[k]=S.partition(); S.LINES=o
    return _PC[k]
def m01():
    global KOL
    module('01_Nawierzchnia'); G=empty('NAWIERZCHNIA'); KOL=empty('KOLIZJE_Nawierzchnia'); P=part_()
    mm=dict(Linie='BO_Linia',TrawaA='BO_TrawaA',TrawaB='BO_TrawaB',Kraweznik='BO_Kraweznik',StrefaGosp='BO_StrefaGosp',StrefaGosc='BO_StrefaGosc',Kostka='BO_Kostka')
    mb=MB(); [mb.sheet(f,0,mm[k]) for k in('TrawaA','TrawaB','Linie') for f in P[k]]; obj('Murawa',mb,G)
    mb=MB(); [mb.sheet(f,0,mm[k]) for k in('Kostka','Kraweznik','StrefaGosp','StrefaGosc') for f in P[k]]; c=list(S.CUT.exterior.coords)
    for a,b in zip(c[:-1],c[1:]):
        n=np.array([b[1]-a[1],0,-(b[0]-a[0])]); mid=((a[0]+b[0])/2+n[0]*1e-4,(a[1]+b[1])/2+n[2]*1e-4)
        if S.CUT.contains(Point(mid)): n=-n
        mb.quad([(a[0],0,a[1]),(b[0],0,b[1]),(b[0],-.3,b[1]),(a[0],-.3,a[1])],'BO_Kraweznik',tuple(n))
    obj('Nawierzchnia_Kostka',mb,G)
    mb=MB()
    for x0,z0,x1,z1 in(S.DR_S,S.DR_N):
        mb.quad([(x0,-.15,z0),(x1,-.15,z0),(x1,-.15,z1),(x0,-.15,z1)],'BO_Kraweznik',(0,1,0)); mb.quad([(x0,0,z0),(x1,0,z0),(x1,-.15,z0),(x0,-.15,z0)],'BO_Kraweznik',(0,0,1)); mb.quad([(x0,0,z1),(x1,0,z1),(x1,-.15,z1),(x0,-.15,z1)],'BO_Kraweznik',(0,0,-1))
        for x in(x0,x1): mb.quad([(x,0,z0),(x,0,z1),(x,-.15,z1),(x,-.15,z0)],'BO_Kraweznik',(1 if x==x0 else -1,0,0))
        x=x0; st=1. if LV.L==0 else 1.1 if LV.L==1 else 70.4
        while x<x1-.01:
            e=min(x+st,x1); g=.003 if LV.L==0 else 0
            if LV.L<2: mb.aq('RUSZT',(x+g,-.003,z0+.008),(e-g,-.003,z0+.008),(e-g,-.003,z1-.008),(x+g,-.003,z1-.008))
            else: mb.quad([(x,-.003,z0+.008),(e,-.003,z0+.008),(e,-.003,z1-.008),(x,-.003,z1-.008)],'BO_StalCiemna',(0,1,0))
            if LV.L==0:
                for s_ in(x+g,e-g): mb.quad([(s_,-.003,z0+.008),(s_,-.003,z1-.008),(s_,-.03,z1-.008),(s_,-.03,z0+.008)],'BO_StalCiemna',(-1 if s_==x+g else 1,0,0))
            x=e
    obj('Odwodnienie_Liniowe',mb,G)
    if LV.L==0: _c('COL_MESH_Grunt',MB().prism(S.CUT,'XZ',-.3,0,'BO_Kolizja'),KOL,(0,0,0),(0,0,0))
    # slady uzytkowania: osobne siatki 4-8 mm nad nawierzchnia
    g=np.random.default_rng(12); mb=MB(); DG=empty('SLADY_UZYTKOWANIA',parent=G)
    for s in(-1,1):
        for x,z,w,r,y in((29.9,5.1,3.4,12,.004),(30.4,3.0,2.6,80,.006),(30.3,7.3,2.7,200,.006),(27.7,5.3,2.4,140,.006),(23.9,5.0,1.5,40,.004)): mb.decal('WYDEPT_A',s*x,z+s*.15,w,w*g.uniform(.85,1.05),r+90*s,y)
        mb.decal('WYDEPT_B',s*6.0,-16.6,1.7,7.2,90,.004); mb.decal('WYDEPT_A',s*31.6,-15.6,1.5,1.5,30*s,.004); mb.decal('WYDEPT_A',s*31.6,25.6,1.4,1.4,70*s,.004)
    mb.decal('WYDEPT_A',0,5,2.8,2.6,25,.004); mb.decal('WYDEPT_B',-3.8,-17.9,1.6,2.6,0,.006)
    for i in range(44):
        s=(-1)**i; a=i%4
        x,z=((s*g.uniform(25,31),g.uniform(.5,9.5)) if a==0 else (g.uniform(-7,7),g.uniform(-1,11)) if a==1 else (s*g.uniform(8,24),g.uniform(-14,24)) if a==2 else (g.uniform(-9,9),g.uniform(-18.2,-13))); w=g.uniform(1.3,1.8); mb.decal('KORKI_A' if g.random()<.5 else 'KORKI_B',x,z,w,w,g.uniform(0,360),.008,flip=g.random()<.5)
    obj('Slady_Murawa',mb,DG,lods=(0,1)); mb=MB()
    for z,rot in((-18.86,0),(28.86,180)):
        x=-35.2; k=0
        while x<35.1: w=min(5.87,35.2-x); mb.decal('GRANULAT',x+w/2,z,w,.68,rot,.0055,part=(0,w/5.87) if (k%2==0) else (1-w/5.87,1),flip=k%3==1); x+=w; k+=1
    for x,z,w,r in((-3.8,-20.35,2.6,180),(5.2,-20.2,2.2,180),(-14,30.1,2.0,0)): mb.decal('GRANULAT',x,z,w,.55,r,.006,part=(.2,.2+w/6))
    obj('Slady_Granulat',mb,DG,lods=(0,1)); mb=MB()
    for s in(-1,1): mb.decal('KALUZA',s*11.5,-20.72,4.7,1.5,0 if s<0 else 180,.004); mb.decal('ZMIANA',s*6.0,-20.05,2.3,.82,0,.006); mb.decal('STOPY',s*9.6,-20.1,1.5,1.5,-60*s,.008)
    for x,z,w,d,r in((38.2,38.5,2.1,3.2,0),(37.9,31,2.1,3.4,2),(38.1,14,2.1,3.4,-1),(37.9,-3,2.1,3.4,1),(33.5,-21.4,2.1,3.4,90),(24,-21.6,2.1,3.4,88)): mb.decal('OPONA',x,z,w,d,r,.004)
    for x,z,w,d,r in((14.2,-35.6,2.2,.8,20),(38.3,35.2,1.6,.6,100),(-2.2,33.4,1.2,.5,0),(13.3,-26.5,1.7,.7,60)): mb.decal('PLAMA',x,z,w,d,r,.006)
    for x,z,w,d,r in((-3.8,-30.65,3.0,.68,0),(4.95,-30.69,1.9,.60,0),(8.75,-30.69,1.9,.60,0),(11.37,-37.5,3.2,.7,270),(-14,40.6,2.4,.7,180),(-14,-40.6,2.4,.7,0),(-8,-30.76,5.0,.46,0),(1,-30.76,4.6,.46,0)): mb.decal('BRUD',x,z,w,d,r,.004)
    obj('Slady_Kostka',mb,DG,lods=(0,1))

x0,z0,x1,z1=S.PAV; T=.35; ix0,ix1,iz0,iz1=x0+T,x1-T,z0+T,z1-T
DH=(-4.7,-2.9); DA=(4.45,5.45); DW=(8.25,9.25); ST=(-38.7,-36.3)
FRONT=[(*DH,0,2.25),(*DA,0,2.12),(*DW,0,2.12),(-10.2,-5.5,1.95,2.55),(-2.1,2.6,1.95,2.55),(5.75,6.45,1.2,2.55),(7.1,7.95,1.95,2.55)]
BACK=[(-10.2,-5.5,2.15,2.6),(-2.1,2.6,2.15,2.6),(4.2,9.8,2.15,2.6)]; WEST=[(-36.0,-32.2,1.95,2.55)]; EAST=[(*ST,0,2.35),(-34.9,-33.3,2.15,2.6)]
OA=(-33.6,-32.6);OB=(-35.6,-34.6);SHA=(-6.6,-5.6);SHB=(-0.9,0.1); g_=.006
def leaf_x(n,hx,dx,w,h,zf,out,yaw,m,cn,RU,th=.05,y0=F+.01,plate=None,kick=True):
    pv=(hx,y0,zf); a,b=sorted((hx,hx+dx*w)); c,d=sorted((zf,zf-out*th)); mb=MB().box(a,b,y0,y0+h,c,d,m,ch=.003); kx=hx+dx*(w-.08)
    for s,e in((zf,out),(zf-out*th,-out)):
        if LV.L<2:
            mb.box(kx-.022,kx+.022,y0+.90,y0+1.12,*sorted((s,s+e*.006)),'BO_StalOcynk'); mb.box(kx-.011,kx+.011,y0+1.03,y0+1.052,*sorted((s+e*.006,s+e*.045)),'BO_StalOcynk'); mb.box(*sorted((kx+.011*dx,kx-.125*dx)),y0+1.03,y0+1.05,*sorted((s+e*.032,s+e*.05)),'BO_StalOcynk')
            if kick: mb.box(a+.04,b-.04,y0+.03,y0+.26,*sorted((s,s+e*.0025)),'BO_StalOcynk',ch=0)
    if LV.L==0:
        for yy in(.25,1.0,h-.25): mb.tube([(hx,y0+yy-.05,zf+out*.004),(hx,y0+yy+.05,zf+out*.004)],.008,'BO_StalOcynk',8)
    if plate and LV.L<2:
        s=zf; r=-1 if out>0 else 1; cx=(a+b)/2; z_=s+out*.0055; w_=.11; mb.box(cx-w_,cx+w_,y0+1.45,y0+1.45+2*w_,*sorted((s,s+out*.003)),'BO_BialyLakier',ch=0); mb.aq(plate,(cx-r*w_,y0+1.45,z_),(cx+r*w_,y0+1.45,z_),(cx+r*w_,y0+1.45+2*w_,z_),(cx-r*w_,y0+1.45+2*w_,z_))
    o=obj(n,mb,RU,pivot=pv); col(n,a,b,y0,y0+h,c,d,parent=o,rel=pv); clip(o,cn,yaw); return o
def leaf_z(n,hz,dz,w,h,xf,out,yaw,m,cn,RU,th=.05,y0=F+.01,plate=None):
    pv=(xf,y0,hz); a,b=sorted((hz,hz+dz*w)); c,d=sorted((xf,xf-out*th)); mb=MB().box(c,d,y0,y0+h,a,b,m,ch=.003); kz=hz+dz*(w-.08)
    for s,e in((xf,out),(xf-out*th,-out)):
        if LV.L<2:
            mb.box(*sorted((s,s+e*.006)),y0+.90,y0+1.12,kz-.022,kz+.022,'BO_StalOcynk'); mb.box(*sorted((s+e*.006,s+e*.045)),y0+1.03,y0+1.052,kz-.011,kz+.011,'BO_StalOcynk'); mb.box(*sorted((s+e*.032,s+e*.05)),y0+1.03,y0+1.05,*sorted((kz+.011*dz,kz-.125*dz)),'BO_StalOcynk'); mb.box(*sorted((s,s+e*.0025)),y0+.03,y0+.26,a+.04,b-.04,'BO_StalOcynk',ch=0)
    if LV.L==0:
        for yy in(.25,1.0,h-.25): mb.tube([(xf+out*.004,y0+yy-.05,hz),(xf+out*.004,y0+yy+.05,hz)],.008,'BO_StalOcynk',8)
    if plate and LV.L<2:
        cz=(a+b)/2; r=1 if out>0 else -1; s=xf; x_=s+out*.0055; w_=.11; mb.box(*sorted((s,s+out*.003)),y0+1.45,y0+1.45+2*w_,cz-w_,cz+w_,'BO_BialyLakier',ch=0); mb.aq(plate,(x_,y0+1.45,cz-r*w_),(x_,y0+1.45,cz+r*w_),(x_,y0+1.45+2*w_,cz+r*w_),(x_,y0+1.45+2*w_,cz-r*w_))
    o=obj(n,mb,RU,pivot=pv); col(n,c,d,y0,y0+h,a,b,parent=o,rel=pv); clip(o,cn,yaw); return o
def colwall(n,u0,u1,ops,h,f):
    i=0;u=u0
    for a,b,t in sorted([(a,b,d) for a,b,c,d in ops if c<=0]): i+=1; col(f'{n}_{i}',*f(u,a,0,h)); i+=1; col(f'{n}_{i}',*f(a,b,t,h)); u=b
    i+=1; col(f'{n}_{i}',*f(u,u1,0,h))
def plate_z(mb,reg,cx,cy,z,w,h,r=-1,th=.004,back='BO_StalCiemna',sub=None):
    """tabliczka na scianie; r=-1 czytana od +Z, r=+1 od -Z"""
    o=-r; mb.box(cx-w/2,cx+w/2,cy-h/2,cy+h/2,*sorted((z,z+o*th)),back,ch=0); q=z+o*(th+.0016); mb.aq(reg,(cx-r*w/2,cy-h/2,q),(cx+r*w/2,cy-h/2,q),(cx+r*w/2,cy+h/2,q),(cx-r*w/2,cy+h/2,q),sub)
def plate_x(mb,reg,cz,cy,x,w,h,r=1,th=.004,back='BO_StalCiemna',sub=None):
    """r=+1 czytana od +X, r=-1 od -X"""
    mb.box(*sorted((x,x+r*th)),cy-h/2,cy+h/2,cz-w/2,cz+w/2,back,ch=0); q=x+r*(th+.0016); mb.aq(reg,(q,cy-h/2,cz-r*w/2),(q,cy-h/2,cz+r*w/2),(q,cy+h/2,cz+r*w/2),(q,cy+h/2,cz-r*w/2),sub)
def m02():
    global KOL
    module('02_Pawilon_Bryla'); G=empty('PAWILON_BRYLA'); KOL=empty('KOLIZJE_Pawilon_Bryla'); WT,WI='BO_TynkGrafit','BO_TynkJasny'; L=LV.L
    mb=MB(); mb.prism(wop(x0,x1,H,FRONT),'XY',z1-T,z1-.04,(WI,WT),WT); mb.prism(wop(x0,x1,H,BACK),'XY',z0,z0+T,(WT,WI),WT); mb.prism(wop(iz0,iz1,H,WEST),'ZY',x0,x0+T,(WT,WI),WT); mb.prism(wop(iz0,iz1,H,EAST),'ZY',x1-T,x1,(WI,WT),WT); obj('Pawilon_Sciany',mb,G)
    obj('Pawilon_Sufit',MB().sheet(S.R((ix0,iz0,ix1,iz1)),H-.006,'BO_Sufit',(0,-1,0)),G)
    mb=MB(); R=S.R; fl=[('BO_Plytka',R((ix0,iz0,-4.975,-36.725))),('BO_Plytka',R((-2.625,iz0,3.125,-36.725))),('BO_Plytka',R((3.125,-35.325,ix1,iz1))),('BO_Beton',R((3.125,iz0,ix1,-35.325))),('BO_Posadzka',R((ix0,-36.725,-4.975,iz1))),('BO_Posadzka',R((-4.975,iz0,-2.625,iz1))),('BO_Posadzka',R((-2.625,-36.725,3.125,iz1)))]
    for m,p in fl: mb.sheet(p,F,m)
    for a,b in(DH,DA,DW): mb.box(a,b,-.02,F,iz1,z1-.04,'BO_StalOcynk',ch=0)
    mb.box(ix1,x1,-.02,F,*ST,'BO_StalOcynk',ch=0); obj('Pawilon_Posadzka',mb,G)
    mb=MB().box(S.ROOF[0],S.ROOF[2],H,H+S.ROOF_T,S.ROOF[1],S.ROOF[3],'BO_StalCiemna',ch=.008); t=H+S.ROOF_T; mb.box(-11.15,11.15,t,t+.06,-40.15,-29.55,'BO_Dach',ch=.01)
    if L<2:
        for a,b,c,d in((-11.3,11.3,-29.5,-29.4),(-11.3,11.3,-40.3,-40.2),(-11.3,-11.2,-40.2,-29.5),(11.2,11.3,-40.2,-29.5)): mb.box(a,b,t,t+.085,c,d,'BO_StalCiemna')
    if L==0:
        for i in range(1,11): z=-40.15+i*.98; mb.box(-11.14,11.14,t+.06,t+.068,z-.045,z+.045,'BO_Dach',ch=.003)
        for x,z in((-7.9,-38.0),(.2,-38.0),(8.6,-34.0)): mb.tube([(x,t+.04,z),(x,t+.42,z)],.08,'BO_StalOcynk',14); mb.tube([(x,t+.42,z),(x,t+.48,z)],[.15,.05],'BO_StalOcynk',14); mb.tube([(x,t+.05,z),(x,t+.10,z)],[.16,.09],'BO_Dach',14)
    obj('Pawilon_Dach',mb,G)
    mb=MB(); occ=[(a-.07,b+.07,c,d+.07) for a,b,c,d in FRONT]
    if L<2:
        x=x0+.03
        while x<x1-.05:
            sg=sbox(0,.06,1,2.92)
            for a,b,c,d in occ:
                if x+.05>a and x<b: sg=sg.difference(sbox(-1,c-.08 if c>0 else -1,2,d))
            for p in polys(sg):
                b=p.bounds
                if b[3]-b[1]>.1: mb.box(x,x+.05,b[1],b[3],z1-.04,z1,'BO_Drewno')
            x+=.11
    else:
        p=sbox(x0,.06,x1,2.92)
        for a,b,c,d in occ: p=p.difference(sbox(a,c-.08 if c>0 else -1,b,d))
        mb.prism(p,'XY',z1-.039,z1,'BO_DrewnoDaleko')
    obj('Pawilon_Lamele',mb,G)
    mb=MB()
    for ops,zc in((FRONT,z1-.2),(BACK,z0+.17)):
        for a,b,c,d in ops:
            if c>0: mb.box(a+.03,b-.03,c+.03,d-.03,zc-.01,zc+.01,'BO_Szklo',ch=0)
    for a,b,c,d in WEST: mb.box(x0+.16,x0+.18,c+.03,d-.03,a+.03,b-.03,'BO_Szklo',ch=0)
    for a,b,c,d in EAST[1:]: mb.box(x1-.18,x1-.16,c+.03,d-.03,a+.03,b-.03,'BO_Szklo',ch=0)
    obj('Pawilon_Szyby',mb,G)
    mb=MB(); SC='BO_StalCiemna'                          # oscieznice, ramy okien, parapety, rynna, rury
    def fr(f,a,b,c,d,w=.05):
        e=.0015; f(a+e,a+w,c+e,d-e); f(b-w,b-e,c+e,d-e); f(a+w,b-w,d-w,d-e)
        if c>0: f(a+w,b-w,c+e,c+w)
    if L<2:
        for a,b,c,d in FRONT:
            if c>0: fr(lambda p,q,r,s:mb.box(p,q,r,s,z1-.235,z1-.165,SC),a,b,c,d); mb.box(a+.002,b-.002,c+.002,c+.016,z1-.16,z1+.02,'BO_StalOcynk')
            else:
                for p,q in((a-.055,a-.001),(b+.001,b+.055)): mb.box(p,q,F,d+.055,z1-.039,z1+.006,SC)
                mb.box(a-.0005,b+.0005,d+.001,d+.055,z1-.039,z1+.006,SC)
        for a,b,c,d in BACK: fr(lambda p,q,r,s:mb.box(p,q,r,s,z0+.135,z0+.205,SC),a,b,c,d); mb.box(a+.002,b-.002,c+.002,c+.016,z0-.03,z0+.13,'BO_StalOcynk')
        for a,b,c,d in WEST: fr(lambda p,q,r,s:mb.box(x0+.135,x0+.205,r,s,p,q,SC),a,b,c,d); mb.box(x0-.03,x0+.13,c+.002,c+.016,a+.002,b-.002,'BO_StalOcynk')
        for a,b,c,d in EAST:
            if c>0: fr(lambda p,q,r,s:mb.box(x1-.205,x1-.135,r,s,p,q,SC),a,b,c,d); mb.box(x1-.13,x1+.03,c+.002,c+.016,a+.002,b-.002,'BO_StalOcynk')
            else:
                for p,q in((a-.055,a-.001),(b+.001,b+.055)): mb.box(x1+.001,x1+.02,F,d+.055,p,q,SC)
                mb.box(x1+.001,x1+.02,d+.001,d+.055,a-.0005,b+.0005,SC)
        for x in(-10.7,10.7):
            mb.tube([(x,3.0,-40.36),(x,2.8,-40.2),(x,2.55,-40.07),(x,.12,-40.07),(x,.03,-40.15)],.04,'BO_StalOcynk',12)
            if L==0:
                for y in(.6,1.5,2.4): mb.box(x-.05,x+.05,y,y+.025,-40.12,-40.001,'BO_StalOcynk')
        mb.tube([(-11.3,3.05,-40.36),(11.3,3.05,-40.36)],.055,'BO_StalOcynk',12)
    obj('Pawilon_Stolarka_Rynny',mb,G); mb=MB()
    if L<2:
        plate_z(mb,'P_SZATNIA',-5.0,1.75,z1+.001,.24,.24); plate_z(mb,'P_APTECZKA',4.14,1.75,z1+.001,.24,.24); plate_z(mb,'P_WC',9.58,1.75,z1+.001,.24,.24); plate_x(mb,'P_MAGAZYN',-36.02,1.75,x1+.001,.24,.24)
        mb.box(x1+.001,x1+.17,.55,1.45,-35.9,-35.3,SC); mb.aq('ROZDZIELNIA',(x1+.1716,.56,-35.89),(x1+.1716,.56,-35.31),(x1+.1716,1.44,-35.31),(x1+.1716,1.44,-35.89)); plate_z(mb,'PLAKAT',7.55,1.25,z1+.001,.52,.75)
    obj('Pawilon_Tabliczki',mb,G,lods=(0,1)); mb=MB()
    for x in(3.9,7.1): mb.box(x-.05,x+.05,H+S.ROOF_T+.066,5.25,-30.95,-30.85,SC); mb.tube([(x,3.40,-32.2),(x,4.9,-30.93)],.03,SC,8)
    if L==0:
        for x in(3.9,7.1): mb.box(x-.12,x+.12,H+S.ROOF_T+.061,H+S.ROOF_T+.073,-31.02,-30.78,'BO_StalOcynk'); [mb.box(x-.07,x+.07,y,y+.04,-30.848,-30.842,'BO_StalOcynk') for y in(3.75,4.95)]
    obj('Tablica_Stelaz',mb,G); mb=MB(); mk=MB(); LG=empty('SWIATLA_Okap')
    for i,x in enumerate((-8.6,-3.8,.6,4.95,8.75)):
        mb.box(x-.16,x+.16,H-.035,H-.001,-30.36,-30.04,SC); mk.quad([(x-.13,H-.037,-30.33),(x+.13,H-.037,-30.33),(x+.13,H-.037,-30.07),(x-.13,H-.037,-30.07)],'BO_Emisja_Wnetrze',(0,-1,0)); light(f'Okap_{i+1:02d}_Swiatlo','SPOT',(x,H-.06,-30.2),110,LG,aim=(x,0,-30.0),angle=130,blend=.9,size=.12)
    obj('Okap_Oprawy',mb,G,lods=(0,1)); obj('Okap_Klosze',mk,G,lods=(0,1)); mb=MB()
    for a,b,y in((-10.9,-5.8,1.2),(-2.5,3.0,1.2)):                 # zacieki pod oknami tylnej sciany
        for k in range(3): w=(b-a)/3; u=a+k*w; mb.aq('ZACIEK',(u,y,z0-.003),(u+w,y,z0-.003),(u+w,2.12,z0-.003),(u,2.12,z0-.003),at='DEK')
    obj('Slady_Pawilon',mb,G,lods=(0,1))
    RU=empty('RUCHOME_Pawilon'); zf=z1-.045
    leaf_x('Drzwi_Hol_L',DH[0]+g_,1,.892,2.21,zf,1,-92,'BO_ZielenMarki','Drzwi_Hol',RU); leaf_x('Drzwi_Hol_P',DH[1]-g_,-1,.892,2.21,zf,1,92,'BO_ZielenMarki','Drzwi_Hol',RU)
    leaf_x('Drzwi_Apteczka',DA[0]+g_,1,.988,2.08,zf,1,-92,'BO_BialyLakier','Drzwi_Apteczka',RU,plate='P_APTECZKA'); leaf_x('Drzwi_WC',DW[1]-g_,-1,.988,2.08,zf,1,92,SC,'Drzwi_WC',RU,plate='P_WC')
    leaf_z('Drzwi_Magazynek_L',ST[0]+g_,1,1.192,2.31,x1-.005,1,100,SC,'Drzwi_Magazynek',RU); leaf_z('Drzwi_Magazynek_P',ST[1]-g_,-1,1.192,2.31,x1-.005,1,-100,SC,'Drzwi_Magazynek',RU)
    sign('Napis_Szatnie','SZATNIE',.34,(-3.8,2.62,z1+.014),'BO_BialyLakier',G); sign('Napis_Apteczka','PIERWSZA POMOC',.15,(4.95,2.35,z1+.014),'BO_BialyLakier',G); sign('Napis_WC','WC',.2,(8.75,2.35,z1+.014),'BO_BialyLakier',G)
    colwall('Sciana_Front',x0,x1,FRONT,H,lambda a,b,c,d:(a,b,c,d,z1-T,z1)); colwall('Sciana_Tyl',x0,x1,BACK,H,lambda a,b,c,d:(a,b,c,d,z0,z0+T)); colwall('Sciana_Zachod',iz0,iz1,WEST,H,lambda a,b,c,d:(x0,x0+T,c,d,a,b)); colwall('Sciana_Wschod',iz0,iz1,EAST,H,lambda a,b,c,d:(x1-T,x1,c,d,a,b))
    col('Pawilon_Posadzka',x0,x1,-.05,F,z0,z1); col('Pawilon_Dach',S.ROOF[0],S.ROOF[2],H,H+S.ROOF_T+.06,S.ROOF[1],S.ROOF[3]); col('Rozdzielnia',x1,x1+.17,.55,1.45,-35.9,-35.3)

LW_,LD,LH=.5,.5,1.85; LY=F+.08; _LM={}
def m03():
    global KOL
    module('03_Pawilon_Wnetrze'); G=empty('PAWILON_WNETRZE'); KOL=empty('KOLIZJE_Pawilon_Wnetrze'); RU=empty('RUCHOME_Wnetrze'); W='BO_TynkJasny'; L=LV.L; SC='BO_StalCiemna'; ZN='BO_StalOcynk'
    mb=MB(); tr=MB()
    def pz(n,xa,xb,za,zb,ops=()):
        mb.prism(wop(za,zb,H,[(a,b,F,2.12) for a,b in ops],F),'ZY',xa,xb,W); colwall(n,za,zb,[(a,b,0,2.12) for a,b in ops],H,lambda a,b,c,d:(xa,xb,max(c,F),d,a,b))
        if L<2:
            for a,b in ops:
                for p,q in((a-.05,a+.004),(b-.004,b+.05)): tr.box(xa-.012,xb+.012,F-.004,2.17,p,q,SC)
                tr.box(xa-.0115,xb+.0115,2.114,2.1695,a+.005,b-.005,SC)
    def px(n,za,zb,xa,xb,ops=()):
        mb.prism(wop(xa,xb,H,[(a,b,F,2.12) for a,b in ops],F),'XY',za,zb,W); colwall(n,xa,xb,[(a,b,0,2.12) for a,b in ops],H,lambda a,b,c,d:(a,b,max(c,F),d,za,zb))
        if L<2:
            for a,b in ops:
                for p,q in((a-.05,a+.004),(b-.004,b+.05)): tr.box(p,q,F-.004,2.17,za-.012,zb+.012,SC)
                tr.box(a+.005,b-.005,2.114,2.1695,za-.0115,zb+.0115,SC)
    pz('Dzialowa_Hol_Zachod',-5.05,-4.90,iz0,iz1,[OA]); pz('Dzialowa_Hol_Wschod',-2.70,-2.55,iz0,iz1,[OB]); pz('Dzialowa_Szatnia_B',3.05,3.20,iz0,iz1)
    px('Natryski_A',-36.80,-36.65,ix0,-5.05,[SHA]); px('Natryski_B',-36.80,-36.65,-2.55,3.05,[SHB]); px('Magazynek',-35.40,-35.25,3.20,ix1); pz('Apteczka_WC',6.70,6.85,-35.25,iz1); obj('Sciany_Dzialowe',mb,G)
    if L==0:                                                                # cokoly 8 cm
        def sk(xa,xb,za,zb): tr.box(xa,xb,F-.004,F+.08,za,zb,SC,ch=.003)
        for a,b in((-5.05,OA),(-4.90,OA)): s=-1 if a==-5.05 else 1; z_=-36.65 if s<0 else iz0; sk(*sorted((a+s*.0005,a+s*.012)),z_+.02,OA[0]-.052); sk(*sorted((a+s*.0005,a+s*.012)),OA[1]+.052,iz1-.001)
        for s,a in((-1,-2.70),(1,-2.55)): z_=-36.65 if s>0 else iz0; sk(*sorted((a+s*.0005,a+s*.012)),z_+.02,OB[0]-.052); sk(*sorted((a+s*.0005,a+s*.012)),OB[1]+.052,iz1-.001)
        sk(-4.88,-2.72,iz0+.0005,iz0+.012); sk(3.201,3.212,-35.24,iz1-.001)
    obj('Osciezyny_Cokoly',tr,G,lods=(0,1))
    mb=MB(); CF=-33.05; ACC=(7.6,8.55);STD=(9.6,10.35)
    def cab(i,a,b,c,d): mb.box(a,b,.12,2.1,c,d,'BO_SiedziskoCiemne'); col(f'Kabina_{i}',a,b,.02,2.1,c,d)
    cab(1,9.05,9.10,-35.25,CF-.05); cab(2,6.85,ACC[0],CF-.05,CF); cab(3,ACC[1],STD[0],CF-.05,CF); cab(4,STD[1],ix1,CF-.05,CF)
    if L==0:
        for x in(6.95,7.5,8.65,9.5,10.45): mb.tube([(x,F,CF-.025),(x,.12,CF-.025)],.014,ZN,8)
    obj('WC_Kabiny',mb,G); mb=MB()
    for x in(7.5,9.9):
        mb.tube([(x,F,-34.86),(x,.2,-34.84),(x,.40,-34.78)],[.11,.12,.185],'BO_Ceramika',18); mb.tube([(x,.40,-34.78),(x,.43,-34.78)],.195,'sw:bialy',18); mb.box(x-.19,x+.19,.43,.82,-35.24,-35.06,'BO_Ceramika',ch=.02); col(f'WC_Miska_{x:.0f}',x-.2,x+.2,F,.85,-35.25,-34.58)
        if L==0: mb.box(x-.05,x+.05,.821,.832,-35.17,-35.13,'sw:chrom'); mb.tube([(x+.42,.72,-35.2),(x+.42,.72,-35.08)],.055,'sw:papier',12)
    def basin(a,b,c,d,f):
        mb.box(a,b,.74,.86,c,d,'BO_Ceramika',ch=.02)
        if L<2: cx,cz=(a+b)/2,(c+d)/2; mb.tube([(cx,.8605,cz),(cx,.8615,cz)],min(b-a,d-c)*.36,'BO_Ceramika',16); mb.box(cx-.045,cx+.045,.35,.74,cz-.045,cz+.045,ZN); f(cx,cz)
    for z in(-32.2,-31.65):
        def tap(cx,cz): mb.tube([(ix1-.06,.86,cz),(ix1-.06,1.0,cz),(ix1-.16,1.03,cz),(ix1-.19,.98,cz)],.013,'sw:chrom',8); mb.box(ix1-.012,ix1-.001,1.15,1.85,cz-.22,cz+.22,SC); mb.quad([(ix1-.016,1.17,cz-.2),(ix1-.016,1.17,cz+.2),(ix1-.016,1.83,cz+.2),(ix1-.016,1.83,cz-.2)],'sw:lustro',(-1,0,0)); mb.box(ix1-.1,ix1-.001,1.18,1.36,cz+.235,cz+.305,'sw:bialy')
        basin(ix1-.45,ix1-.001,z-.25,z+.25,tap)
    basin(8.6,9.049,-34.2,-33.7,lambda cx,cz:mb.tube([(9.0,.86,cz),(9.0,1.0,cz),(8.9,1.02,cz),(8.87,.98,cz)],.013,'sw:chrom',8))
    for x in(6.95,8.0): mb.tube([(x,.80,-35.245),(x,.80,-34.42),(x,.66,-34.42),(x,.66,-35.245)],.016,'sw:chrom',8)
    if L<2: mb.box(6.855,7.02,1.05,1.35,-32.6,-32.3,'sw:bialy'); mb.tube([(7.3,F,-31.6),(7.3,.55,-31.6)],[.13,.16],'sw:grafit',14)
    col('WC_Umywalki',ix1-.45,ix1,.6,.9,-32.45,-31.4); obj('WC_Wyposazenie',mb,G)
    def showers(n,a,b):
        mb=MB(); mb.box(a+.001,b-.001,F+.001,2.25,iz0+.0005,iz0+.012,'BO_Plytka',ch=0); mb.box(a+.0005,a+.012,F+.001,2.2485,iz0+.0125,-36.801,'BO_Plytka',ch=0); mb.box(b-.012,b-.0005,F+.001,2.2485,iz0+.0125,-36.801,'BO_Plytka',ch=0)
        for i in range(5):
            x=a+(b-a)*(i+.5)/5; mb.tube([(x,1.08,iz0+.05),(x,2.12,iz0+.05),(x,2.2,iz0+.11),(x,2.22,iz0+.28)],.011,'sw:chrom',8); mb.tube([(x,2.22,iz0+.28),(x,2.19,iz0+.285),(x,2.18,iz0+.285)],[.03,.095,.095],'sw:chrom',16); mb.box(x-.08,x+.08,1.05,1.11,iz0+.0125,iz0+.075,'sw:chrom'); 
            if L==0: mb.tube([(x-.1,1.08,iz0+.045),(x-.08,1.08,iz0+.045)],.028,'sw:chrom',12); mb.tube([(x+.08,1.08,iz0+.045),(x+.1,1.08,iz0+.045)],.028,'sw:chrom',12); mb.box(x+.24,x+.36,1.25,1.265,iz0+.0125,iz0+.11,'sw:chrom')
        k=5
        for i in range(k): u=a+.15+(b-a-.3)*i/k; w=(b-a-.3)/k; mb.aq('RUSZT',(u,F+.0025,iz0+.53),(u+w-.004,F+.0025,iz0+.53),(u+w-.004,F+.0025,iz0+.66),(u,F+.0025,iz0+.66)) if L<2 else None
        if L==0:
            for i in range(8): x=a+.5+i*.42; (mb.tube([(x,1.62,-36.802),(x,1.60,-36.86),(x,1.64,-36.88)],.007,'sw:chrom',6) if not any(p-.06<x<q+.06 for p,q in(SHA,SHB)) else None)
        obj(n,mb,G)
    showers('Natryski_Gospodarze',ix0,-5.05); showers('Natryski_Goscie',-2.55,3.05)
    # szafki: korpus i drzwi wspolne dla calego rzedu
    if L<2:
        mb=MB(); TOP=LH-.10; bx=((-.25,.25,0,.02,0,LD-.02),(-.25,.25,LH-.02,LH,0,LD),(-.25,-.235,.02,LH-.02,0,LD-.02),(.235,.25,.02,LH-.02,0,LD-.02),(-.235,.235,.02,LH-.02,0,.012),(-.25,.25,TOP+.002,LH-.02,LD-.02,LD))
        for b in bx+(((-.235,.235,1.5,1.518,.012,LD-.03),) if L==0 else ()): mb.box(*b,SC,ch=.003)
        if L==0: mb.tube([(-.235,1.42,.24),(.235,1.42,.24)],.01,ZN,8); [mb.tube([(u,1.42,.24),(u,1.37,.24)],.004,ZN,5) for u in(-.1,.06)]
        MK=mb.mesh(f'Szafka_Korpus_LOD{L}')
        def dm(m):
            mb=MB().box(.003,.491,.004,TOP-.002,0,.018,m,ch=.003); mb.box(.435,.455,.82,.98,.018,.03,ZN); 
            if L==0: mb.tube([(.445,.78,.018),(.445,.78,.026)],.011,'sw:chrom',10); [mb.box(.17,.32,1.5+k*.035,1.512+k*.035,.018,.0208,SC,ch=0) for k in range(5)]; [mb.box(.17,.32,.12+k*.035,.132+k*.035,.018,.0208,SC,ch=0) for k in range(4)]; [mb.tube([(.002,y,.012),(.002,y+.07,.012)],.006,ZN,6) for y in(.2,1.45)]
            return mb.mesh(f'Szafka_Drzwi_{m[3:]}_LOD{L}')
        DM={'Gosp':dm('BO_ZielenMarki'),'Gosc':dm('BO_BialyLakier')}
    nb=MB()
    def locker(t,i,p,yaw):
        n=f'Szafka_{t}_{i:02d}'; a=math.radians(yaw); rx,rz=np.array([math.cos(a),0,-math.sin(a)]),np.array([math.sin(a),0,math.cos(a)])
        if L<2: o=obj(n,MB(),G,yaw=yaw,loc=(p[0],LY,p[1]),data=MK,lods=(0,1)); d=obj(n+'_Drzwi',MB(),o,loc=(-.246,0,LD-.02),data=DM[t],lods=(0,1)); clip(d,n,-105)
        c=np.array((p[0],LY+LH-.051,p[1]))+rz*(LD+.0022); u=np.array((0,1,0))
        if L<2: nb.aq('NUMERY',c+rx*.056-u*.028,c-rx*.056-u*.028,c-rx*.056+u*.028,c+rx*.056+u*.028,(i-1,7,2))
        else:                                                                # z daleka: korpus i drzwi jako dwa proste pudelka, os drzwi bez zmian
            m='BO_ZielenMarki' if t=='Gosp' else 'BO_BialyLakier'; obj(n,MB().box(-.25,.25,0,LH,0,LD-.02,SC),G,lods=(2,)); obj(n+'_Drzwi',MB().box(.003,.491,.004,LH-.102,0,.018,m),D[n],lods=(2,))
    mbp=MB()
    def pl(n,a,b,c,d): mbp.box(a,b,F+.001,LY,c,d,'BO_SiedziskoCiemne'); col(n,a,b,F,LY+LH,c,d)
    for i in range(7): locker('Gosp',i+1,(ix0+.002,-36.15+.5*i),90); locker('Gosp',i+8,(-9.75+.5*i,iz1-.002),180); locker('Gosc',i+1,(3.048,-36.15+.5*i),-90); locker('Gosc',i+8,(-1.35+.5*i,iz1-.002),180)
    pl('Szafki_Gosp_A',ix0,ix0+LD-.02,-36.4,-32.9); pl('Szafki_Gosp_B',-10.0,-6.5,iz1-LD+.02,iz1); pl('Szafki_Gosc_A',3.05-LD+.02,3.05,-36.4,-32.9); pl('Szafki_Gosc_B',-1.6,1.9,iz1-LD+.02,iz1)
    obj('Szafki_Cokoly',mbp,G); obj('Szafki_Numery',nb,G,lods=(0,1))
    mb=MB()
    def bench(n,a,b,z):
        for k in range(3): mb.box(a,b,.43,.465,z-.2+k*.14,z-.2+k*.14+.12,'BO_Drewno')
        for x in(a+.25,(a+b)/2,b-.25):
            for s in(-1,1): mb.box(x-.02,x+.02,F+.001,.39,*sorted((z+s*.165,z+s*.125)),SC)
            mb.box(x-.02,x+.02,.39,.43,z-.18,z+.18,SC)
        col(n,a,b,F,.465,z-.2,z+.2)
    bench('Lawka_Szatnia_Gosp',-9.4,-6.6,-34.35); bench('Lawka_Szatnia_Gosc',-1.0,1.8,-34.0)
    if L<2:                                                                # wieszaki, tablica taktyczna, koszulki
        for xa,xb,z in((-10.1,-7.2,-36.648),(.5,2.3,-36.648)):
            mb.box(xa,xb,1.62,1.74,z+.0005,z+.022,'BO_Drewno')
            if L==0:
                for i in range(int((xb-xa)/.25)): x=xa+.14+.25*i; mb.tube([(x,1.68,z+.022),(x,1.67,z+.07),(x,1.71,z+.085)],.006,ZN,6)
        plate_x(mb,'TAKTYKA',-35.75,1.55,-5.051,1.2,.8,-1,.02,ZN); plate_x(mb,'TAKTYKA',-33.4,1.55,-2.549,1.2,.8,1,.02,ZN); plate_x(mb,'PLAKAT',-36.6,1.5,-4.899,.55,.79,1)
        plate_z(mb,'P_NATRYSK',-6.85,1.8,-36.649,.2,.2); plate_z(mb,'P_NATRYSK',-1.15,1.8,-36.649,.2,.2); plate_z(mb,'P_WYJSCIE',-3.8,2.5,iz1-.001,.34,.34,1)
    obj('Szatnie_Lawki',mb,G); mb=MB()                                      # pierwsza pomoc
    mb.box(3.28,3.98,.52,.62,-35.1,-33.2,'BO_Skaj',ch=.02); mb.box(3.28,3.98,.621,.70,-35.1,-34.7,'BO_Skaj',ch=.025)
    for a in(3.34,3.92):
        for b in(-35.0,-33.3): mb.tube([(a,F+.001,b),(a,.52,b)],.016,'sw:chrom',8)
    mb.box(4.5,5.9,F+.001,1.9,-35.245,-34.85,'BO_BialyLakier',ch=.006); mb.box(6.06,6.69,.71,.75,-33.9,-32.7,'BO_BialyLakier'); mb.box(6.1,6.66,F+.001,.71,-33.88,-33.45,'BO_BialyLakier'); [mb.box(6.1,6.14,F+.001,.71,z,z+.04,ZN) for z in(-32.76,)]; mb.box(6.25,6.699,.74,.88,-35.2,-34.7,'BO_Ceramika',ch=.02)
    if L<2:
        mb.box(5.1985,5.2015,.1,1.85,-34.853,-34.8475,SC,ch=0); [mb.box(x-.008,x+.008,.95,1.15,-34.85,-34.825,ZN) for x in(5.15,5.25)]; [mb.box(6.095,6.1,y,y+.005,-33.86,-33.47,SC,ch=0) for y in(.25,.48)]; mb.tube([(6.64,.88,-34.95),(6.64,1.05,-34.95),(6.52,1.07,-34.95),(6.5,1.02,-34.95)],.012,'sw:chrom',8); mb.tube([(6.35,.75,-33.1),(6.35,.9,-33.1)],.04,'sw:czerwien',12); mb.box(6.2,6.42,.751,.756,-33.55,-33.25,'sw:papier',ch=0); mb.tube([(5.55,F,-32.9),(5.55,.48,-32.9)],[.15,.02],SC,12); mb.tube([(5.55,.48,-32.9),(5.55,.55,-32.9)],.18,'BO_Skaj',18)
    obj('Apteczka_Meble',mb,G); col('Apteczka_Kozetka',3.28,3.98,F,.7,-35.1,-33.2); col('Apteczka_Szafa',4.5,5.9,F,1.9,-35.25,-34.85); col('Apteczka_Biurko',6.05,6.7,F,.75,-33.9,-32.7)
    pv=(6.69,1.55,-32.1); mb=MB().box(6.55,6.695,1.3,1.8,-32.35,-31.85,'BO_BialyLakier',ch=.008); mb.aq('APTECZKA_FRONT',(6.548,1.31,-31.86),(6.548,1.31,-32.34),(6.548,1.79,-32.34),(6.548,1.79,-31.86)); obj('Apteczka_Scienna',mb,G,pivot=pv)
    mb=MB()                                                                # magazynek
    for a,b in((3.3,5.3),(5.5,7.5)):
        for yy in(.15,.75,1.35,1.95): mb.box(a+.006,b-.006,yy,yy+.03,iz0+.026,iz0+.514,ZN)
        for x in(a,b-.04):
            for z in(iz0+.02,iz0+.48): mb.box(x,x+.04,F+.001,2.0,z,z+.04,SC)
        col(f'Magazynek_Regal_{a:.0f}',a,b,F,2.0,iz0,iz0+.54)
    mb.box(3.36,4.54,.15,.2,-36.39,-35.51,SC)
    for x in(3.35,4.52):
        for z in(-36.4,-35.53): mb.box(x,x+.03,F+.001,1.1,z,z+.03,SC)
    for yy in(.6,1.07): mb.box(3.37,4.53,yy-.005,yy+.02,-36.395,-36.375,SC); mb.box(3.37,4.53,yy-.005,yy+.02,-35.525,-35.505,SC)
    if L<2:
        for i in range(8): mb.sphere((3.55+.26*(i%4),.311+.2*(i//4),-36.15+.3*(i//4)),.11,'',14,8,atlas='PILKA')
        for i in range(5): mb.sphere((3.5+.3*i,.89,iz0+.27),.11,'',14,8,atlas='PILKA')
        for k in range(2):
            for i in range(7): mb.tube([(5.75+.3*k,.78+.035*i,iz0+.27),(5.75+.3*k,.80+.035*i,iz0+.27)],[.10,.035],'sw:pomarancz',14,cap=False) if L==0 or i==6 else None
        for i,(x,s) in enumerate(((6.5,'zielen'),(6.9,'pomarancz'),(7.2,'granat'))): mb.box(x-.16,x+.14,.781,.86+.04*i,iz0+.1,iz0+.45,'sw:'+s,ch=.01)
        for x in(3.7,4.3,6.0,6.8): mb.box(x-.25,x+.25,1.381,1.62,iz0+.06,iz0+.46,'sw:szary' if x!=6.0 else 'sw:grafit',ch=.01)
        mb.tube([(10.2,F,-35.55),(10.28,1.6,-35.45)],.013,'BO_Drewno',8); mb.box(9.95,10.42,F+.001,.09,-35.62,-35.5,'sw:guma'); [mb.tube([(9.4+.1*i,F,-35.47),(9.4+.1*i,1.55,-35.44)],.014,'sw:bialy',8) for i in range(4)]
    obj('Magazynek_Wyposazenie',mb,G); col('Magazynek_Kosz_Pilek',3.35,4.55,F,1.1,-36.4,-35.5)
    leaf_z('Drzwi_Szatnia_Gosp',OA[1]-g_,-1,.988,2.08,-5.068,-1,95,'BO_ZielenMarki','Drzwi_Szatnia_Gosp',RU,plate='P_SZATNIA'); leaf_z('Drzwi_Szatnia_Gosc',OB[0]+g_,1,.988,2.08,-2.532,1,95,'BO_BialyLakier','Drzwi_Szatnia_Gosc',RU,plate='P_SZATNIA')
    leaf_x('Drzwi_Kabina_Dostepna',ACC[0]+g_,1,.938,1.96,CF+.005,1,-95,'BO_Skaj','Drzwi_Kabina_Dostepna',RU,th=.03,y0=.12,kick=False); leaf_x('Drzwi_Kabina',STD[0]+g_,1,.738,1.96,CF+.005,1,-95,'BO_Skaj','Drzwi_Kabina',RU,th=.03,y0=.12,kick=False)
    mb=MB();mo=MB(); LP=[(-8.5,-34.0),(-7.8,-38.2),(-3.8,-35.5),(.25,-34.0),(.25,-38.2),(5.0,-33.3),(8.7,-32.2),(7.0,-37.5)]
    for a,b in LP: mo.box(a-.62,a+.62,H-.04,H-.008,b-.1,b+.1,'BO_BialyLakier'); mb.box(a-.6,a+.6,H-.06,H-.041,b-.08,b+.08,'BO_Emisja_Wnetrze',ch=0)
    obj('Lampy_Wnetrze_Oprawy',mo,G,lods=(0,1)); obj('Lampy_Wnetrze_Klosze',mb,G); LG=empty('SWIATLA_Wnetrze')
    for i,(a,b) in enumerate(LP): light(f'Lampa_Wnetrze_{i+1:02d}_Swiatlo','POINT',(a,H-.35,b),150,LG,size=.15,colr=(1,.97,.93))
    mb=MB()
    for a,z in((-7.9,-38.4),(.3,-38.4)): mb.decal('KALUZA',a,z,4.6,1.7,0 if a<0 else 180,F+.006)
    for x,z,r,s_ in((-6.1,-35.9,180,1.7),(-.4,-35.95,180,1.7),(-6.5,-33.75,120,1.5)): mb.decal('STOPY',x,z,s_,s_,r,F+.008)
    for x,z,w,d,r in((-3.8,-31.72,2.1,.7,180),(-5.4,-33.1,1.0,.6,90),(-2.2,-35.1,1.0,.6,270),(4.95,-31.7,1.8,.6,180),(8.75,-31.7,1.8,.6,180),(10.3,-37.5,2.6,.7,90)): mb.decal('BRUD',x,z,w,d,r,F+.004)
    obj('Slady_Wnetrze',mb,G,lods=(0,1))

def m04():
    global KOL
    module('04_Ogrodzenie_Bramy'); G=empty('OGRODZENIE'); RU=empty('RUCHOME_Ogrodzenie'); KOL=empty('KOLIZJE_Ogrodzenie'); SC='BO_StalCiemna'; L=LV.L; mp=MB();mf=MB(); f=S.FENCE;FH=S.FENCE_H; PS=set()
    def post(x,z,ax):
        mp.box(x-.03,x+.03,-.4,FH+.08,z-.03,z+.03,SC,ch=.005)
        if L==0:
            mp.box(x-.034,x+.034,FH+.08,FH+.095,z-.034,z+.034,SC)
            for y in(.25,1.05,1.85): mp.box(*((x-.045,x+.045,y,y+.03,z-.036,z+.036) if ax=='x' else (x-.036,x+.036,y,y+.03,z-.045,z+.045)),'BO_StalOcynk')
    def run(n,ax,c,a,b):
        k=max(1,math.ceil((b-a)/2.5-1e-6)); st=(b-a)/k; P=(lambda u,y:(u,y,c)) if ax=='x' else (lambda u,y:(c,y,u)); nn=(0,0,1) if ax=='x' else (1,0,0)
        if L==2: mf.quad([P(a,.05),P(b,.05),P(b,FH),P(a,FH)],'BO_Panel',nn,[(a,.05),(b,.05),(b,FH),(a,FH)])
        else:
            for i in range(k):
                u0,u1=a+i*st+.03,a+(i+1)*st-.03; mf.quad([P(u0,.05),P(u1,.05),P(u1,FH),P(u0,FH)],'BO_Panel',nn,[(u0,.05),(u1,.05),(u1,FH),(u0,FH)])
        for i in range(k+1):
            p=a+i*st; key=(round(p,3),c) if ax=='x' else (c,round(p,3))
            if key not in PS: PS.add(key); post(*key,ax)
        col('Ogrodzenie_'+n,*((a,b,0,FH,c-.05,c+.05) if ax=='x' else (c-.05,c+.05,0,FH,a,b)))
    gs,gp,gv=S.GATE_STREET,S.GATE_PARK,S.GATE_SERV
    run('Ulica_1','x',f,-f,gs[0]); run('Ulica_2','x',f,gs[1],gv[0]); run('Ulica_3','x',f,gv[1],f); run('Park_1','x',-f,-f,gp[0]); run('Park_2','x',-f,gp[1],f); run('Zachod','z',-f,-f,f); run('Wschod','z',f,-f,f)
    obj('Ogrodzenie_Slupki',mp,G); obj('Ogrodzenie_Panele',mf,G)
    def gate(n,hx,d,w,z,yaw,cn):
        pv=(hx,0,z); mb=MB(); a,b=sorted((hx,hx+d*w)); t=.02
        for yy in(.08,FH-.04): mb.box(a,b,yy,yy+.04,z-t,z+t,SC)
        for x in(a,b-.04): mb.box(x,x+.04,.12,FH-.04,z-t+.0005,z+t-.0005,SC)
        mb.quad([(a+.04,.12,z),(b-.04,.12,z),(b-.04,FH-.04,z),(a+.04,FH-.04,z)],'BO_Panel',(0,0,1),[(a+.04,.12),(b-.04,.12),(b-.04,FH-.04),(a+.04,FH-.04)]); kx=hx+d*(w-.055); mb.box(kx-.045,kx+.045,.95,1.2,z-.035,z+.035,'BO_ZielenMarki',ch=.006)
        if L<2:
            for s in(-1,1): mb.box(*sorted((kx+.01*d,kx-.12*d)),1.07,1.09,*sorted((z+s*.06,z+s*.075)),'BO_StalOcynk'); mb.box(kx-.01,kx+.01,1.07,1.09,*sorted((z+s*.035,z+s*.06)),'BO_StalOcynk')
        if L==0:
            for y in(.3,1.0,1.7): mb.tube([(hx-d*.008,y,z),(hx-d*.008,y+.12,z)],.013,'BO_StalOcynk',10)
            if 'Serwis' in n and n.endswith('L'): mb.tube([(kx-d*.16,.02,z-.035),(kx-d*.16,.6,z-.035)],.01,'BO_StalOcynk',8)
        o=obj(n,mb,RU,pivot=pv); col(n,a,b,.05,FH,z-.03,z+.03,parent=o,rel=pv); clip(o,cn,yaw)
    gate('Furtka_Ulica',gs[0]+.05,1,1.21,f,95,'Furtka_Ulica'); gate('Furtka_Park',gp[0]+.05,1,1.21,-f,-95,'Furtka_Park'); hw=(gv[1]-gv[0]-.1)/2-.01; gate('Brama_Serwisowa_L',gv[0]+.05,1,hw,f,92,'Brama_Serwisowa'); gate('Brama_Serwisowa_P',gv[1]-.05,-1,hw,f,-92,'Brama_Serwisowa')
    mb=MB().box(-12.9,-9.1,1.15,1.85,f+.035,f+.055,SC)
    if L<2:
        plate_z(mb,'REGULAMIN',-15.45,1.35,f+.036,.6,.9,-1,.006)
        if L==0:
            for x in(-12.6,-11.0,-9.4):
                for y in(1.25,1.72): mb.box(x-.02,x+.02,y,y+.03,f-.04,f+.035,'BO_StalOcynk')
    obj('Szyld_Plansza',mb,G); sign('Szyld_Napis','BOISKO OSIEDLOWE',.34,(-11.0,1.5,f+.068),'BO_BialyLakier',G)
