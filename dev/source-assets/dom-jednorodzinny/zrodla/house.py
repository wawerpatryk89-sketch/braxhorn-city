from lib import *
ZG=-.30; C1=2.9; F2=3.4; C2=6.1
def polyn(b,pts,n,mat,**k):
    P=[Vector(p) for p in pts]; c=Vector((0,0,0))
    for i in range(1,len(P)-1): c+=(P[i]-P[0]).cross(P[i+1]-P[0])
    b.poly(pts if c.dot(Vector(n))>0 else pts[::-1],mat,**k)
def wall(name,axis,do,di,u0,u1,z0,z1,ops=(),mo='tynk',mi='farba',mr=None,grooves=(),caps=(1,1),plinth=None):
    """ściana z otworami; do/di – współrzędna lica zewnętrznego i wewnętrznego"""
    fx=lambda z,d:next((t+d for t in (0,F2,C1,C2) if abs(z-t)<1e-6),z)
    ops=[(q[0],q[1],fx(q[2],-.03),fx(q[3],.05)) for q in ops]
    b=MB(); mr=mr or mo; s=1 if di>do else -1; G=.022; gw=.032
    P=(lambda u,d,z:(u,d,z)) if axis=='x' else (lambda u,d,z:(d,u,z)); N=(lambda u,d,z:(u,d,z)) if axis=='x' else (lambda u,d,z:(d,u,z))
    U=sorted({u0,u1,*[o for q in ops for o in q[:2] if u0<o<u1]}); zs={z0,z1,*[o for q in ops for o in q[2:4] if z0<o<z1]}
    gr=[(g-gw/2,g+gw/2) for g in grooves if z0<g<z1]
    for a,c in gr: zs|={a,c}
    if plinth: zs.add(plinth)
    Z=[]; 
    for z in sorted(zs):
        if not Z or z-Z[-1]>1e-4: Z.append(z)
    solid=lambda i,k: 0<=i<len(U)-1 and 0<=k<len(Z)-1 and not any(q[0]-1e-6<=U[i] and U[i+1]<=q[1]+1e-6 and q[2]-1e-6<=Z[k] and Z[k+1]<=q[3]+1e-6 for q in ops)
    def dep(k):
        zc=(Z[k]+Z[k+1])/2
        if plinth and zc<plinth: return do+s*.02
        return do+s*G if any(a<zc<c for a,c in gr) else do
    for k in range(len(Z)-1):
        d=dep(k); za,zb=Z[k],Z[k+1]; m='cokol' if plinth and zb<=plinth+1e-5 else mo
        for i in range(len(U)-1):
            if not solid(i,k): continue
            ua,ub=U[i],U[i+1]
            e0=abs(d-do) if i==0 and caps[0] else 0; e1=abs(d-do) if i==len(U)-2 and caps[1] else 0
            polyn(b,[P(ua+e0,d,za),P(ub-e1,d,za),P(ub-e1,d,zb),P(ua+e0,d,zb)],N(0,-s,0),m)
            polyn(b,[P(ua,di,za),P(ub,di,za),P(ub,di,zb),P(ua,di,zb)],N(0,s,0),mi)
            for (ni,uu,sg,cap,e) in ((i-1,ua,-1,caps[0],e0),(i+1,ub,1,caps[1],e1)):
                if not solid(ni,k) and ((0<=ni<len(U)-1) or cap):
                    uu2=uu-sg*e; polyn(b,[P(uu2,d,za),P(uu2,di,za),P(uu2,di,zb),P(uu2,d,zb)],N(sg,0,0),m if not (0<=ni<len(U)-1) else mr)
            for (nk,zz,sg) in ((k-1,za,-1),(k+1,zb,1)):
                if not solid(i,nk): polyn(b,[P(ua,d,zz),P(ub,d,zz),P(ub,di,zz),P(ua,di,zz)],(0,0,sg),mr)
                else:
                    d2=dep(nk)
                    if s*(d2-d)>1e-6: polyn(b,[P(ua,d,zz),P(ub,d,zz),P(ub,d2,zz),P(ua,d2,zz)],(0,0,sg),m)
    return b.obj(name)
def iw(name,axis,a,bb,u0,u1,lvl,ops=(),mo='farba',mi='farba',z1=None):
    z0=-.03 if lvl==0 else F2-.03; z1=z1 or (C1 if lvl==0 else C2); return wall(name,axis,a,bb,u0,u1,z0,z1,[(o[0],o[1],z0,z0+.03+(o[2] if len(o)>2 else 2.1)) for o in ops],mo,mi,'farba')
def win(name,axis,d,u0,u1,z0,z1,div=(),fw=.07,fd=.08,sillo=None,silli=None,hs=False,trans=None):
    """okno: d – płaszczyzna szyby, div – słupki; sillo/silli=(d0,d1) parapety"""
    B=(lambda n,ua,ub,da,db,za,zb,m,**k: box(n,ua,ub,da,db,za,zb,m,**k)) if axis=='x' else (lambda n,ua,ub,da,db,za,zb,m,**k: box(n,da,db,ua,ub,za,zb,m,**k))
    with Group(name) as g:
        m='grafit'; B('Rama',u0,u0+fw,d-fd/2,d+fd/2,z0,z1,m,bev=.004); B('Rama',u1-fw,u1,d-fd/2,d+fd/2,z0,z1,m,bev=.004); B('Rama',u0+fw,u1-fw,d-fd/2,d+fd/2,z0,z0+fw*(1 if not hs else .6),m,bev=.004); B('Rama',u0+fw,u1-fw,d-fd/2,d+fd/2,z1-fw,z1,m,bev=.004)
        es=[u0+fw]+list(div)+[u1-fw]
        for x in div: B('Slupek',x-.045,x+.045,d-fd/2,d+fd/2,z0,z1,m,bev=.004)
        mb=MB(); P=(lambda u,z:(u,d,z)) if axis=='x' else (lambda u,z:(d,u,z))
        for a,c in zip(es[:-1],es[1:]): mb.poly([P(a,z0+.03),P(c,z0+.03),P(c,z1-.03),P(a,z1-.03)],'szyba')
        mb.obj('Szyba')
        if trans: B('Slemie',u0,u1,d-fd/2,d+fd/2,trans-.035,trans+.035,m,bev=.004)
        if sillo: B('Parapet_zewn',u0-.0,u1+.0,sillo[0],sillo[1],z0-.03,z0-.005,'grafit',bev=.003)
        if silli: B('Parapet_wewn',u0-.02,u1+.02,silli[0],silli[1],z0-.03,z0,'marmur',bev=.004)
        if hs:
            h=(u0+u1)/2; sg=1 if (silli or (0,1))[1]>0 else 1
    return g.at(0,0,0)
def clip(poly,f):
    out=[]
    for i in range(len(poly)):
        a,b=poly[i],poly[(i+1)%len(poly)]; fa,fb=f(a),f(b)
        if fa>=0: out.append(a)
        if (fa>=0)!=(fb>=0): t=fa/(fa-fb); out.append((a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t))
    return out
def tiles(mb,poly,mat='dachowka',W=.30,E=.345):
    """połać: poly[0]->poly[1] to okap; każda dachówka jest osobną geometrią"""
    P=[Vector(p) for p in poly]; o=P[0]; U=(P[1]-P[0]).normalized(); n=U.cross(P[2]-P[1] if len(P)>2 else P[2]-P[0]).normalized()
    if n.z<0: n=-n
    V=n.cross(U).normalized()
    if V.z<0: V=-V
    q=[((p-o).dot(U),(p-o).dot(V)) for p in P]; area=sum(q[i][0]*q[(i+1)%len(q)][1]-q[(i+1)%len(q)][0]*q[i][1] for i in range(len(q)))
    if area<0: q=q[::-1]
    w=lambda u,v,h:o+U*u+V*v+n*h
    mb.poly([w(u,v,-.03) for u,v in q],'dach_pod')
    vmax=max(v for _,v in q); umin=min(u for u,_ in q); umax=max(u for u,_ in q); r=0; v0=-.02
    while v0<vmax:
        off=(r%2)*W/2; u=umin-W+off
        while u<umax+W:
            R_=[(u+.0015,v0),(u+W-.0015,v0),(u+W-.0015,v0+E),(u+.0015,v0+E)]; c=R_
            for i in range(len(q)):
                a,b=q[i],q[(i+1)%len(q)]; ex,ey=b[0]-a[0],b[1]-a[1]
                if i==next((k for k in range(len(q)) if abs(q[k][1])<1e-6 and abs(q[(k+1)%len(q)][1])<1e-6),-1): continue
                c=clip(c,lambda p:(ex*(p[1]-a[1])-ey*(p[0]-a[0])))
                if len(c)<3: break
            if len(c)>=3:
                tw=(RNG.random()-.5)*.004; j=RNG.random()*.003
                H=lambda p:.040-.030*((p[1]-v0)/E)+j+tw*((p[0]-u)/W-.5)
                ou,ov=RNG.random()*3,RNG.random()*3
                # miękko zaokrąglona krawędź czołowa
                f=clip(c,lambda p:p[1]-(v0+.012)); lo=clip(c,lambda p:(v0+.012)-p[1])
                if len(f)>=3: mb.poly([w(p[0],p[1],H(p)) for p in f],mat,uv=[(p[0]+ou,p[1]+ov) for p in f])
                if len(lo)>=3: mb.poly([w(p[0],p[1],H(p)-.006*(1-(p[1]-v0)/.012)) for p in lo],mat,uv=[(p[0]+ou,p[1]+ov) for p in lo])
                for i in range(len(c)):
                    a,b=c[i],c[(i+1)%len(c)]; fa=.006*max(0,1-(a[1]-v0)/.012); fb=.006*max(0,1-(b[1]-v0)/.012)
                    mb.poly([w(a[0],a[1],-.01),w(b[0],b[1],-.01),w(b[0],b[1],H(b)-fb),w(a[0],a[1],H(a)-fa)],mat,uv=[(a[0]+ou,0),(b[0]+ou,0),(b[0]+ou,.04),(a[0]+ou,.04)])
            u+=W
        v0+=E; r+=1
def caps(mb,a,b,mat='dachowka',L=.40):
    a,b=Vector(a),Vector(b); t=(b-a); D=t.length; t.normalize(); s=t.cross(Vector((0,0,1))).normalized(); up=s.cross(t).normalized()
    if up.z<0: up=-up
    k=0; prof=[(-.13,-.055),(-.115,-.005),(-.06,.04),(0,.055),(.06,.04),(.115,-.005),(.13,-.055)]
    while k*L*.9<D:
        d0=k*L*.9; d1=min(D,d0+L); base=a+t*d0
        lo=[base+s*x*1.03+up*(z+.040) for x,z in prof]; hi=[a+t*d1+s*x+up*(z+.022) for x,z in prof]
        vs=lo+hi; n=len(prof); mb.mesh(vs,[(i+1,i,i+n,i+n+1) for i in range(n-1)],mat,smooth=True); mb.poly(lo,mat); k+=1
def gutter(pts,name='Rynna'):
    """półokrągła rynna wzdłuż łamanej okapu"""
    mb=MB(); r=.068; n=8
    for a,b in zip(pts[:-1],pts[1:]):
        a,b=Vector(a),Vector(b); t=(b-a).normalized(); s=Vector((-t.y,t.x,0))
        pr=[(r*math.cos(pi+pi*i/n),r*math.sin(pi+pi*i/n)) for i in range(n+1)]; a=a-t*.06; b=b+t*.06
        vs=[a+s*x+Vector((0,0,z)) for x,z in pr]+[b+s*x+Vector((0,0,z)) for x,z in pr]+[a+s*x*.93+Vector((0,0,z*.93)) for x,z in pr]+[b+s*x*.93+Vector((0,0,z*.93)) for x,z in pr]; m=n+1
        mb.mesh(vs,[(i,i+1,i+1+m,i+m) for i in range(n)]+[(2*m+i+1,2*m+i,3*m+i,3*m+i+1) for i in range(n)],'rynna')
        for e in (vs[:m],vs[m:2*m]): mb.poly(e,'rynna')
    return mb.obj(name)
def pipe(pts,r=.045):
    o=tube('Rura_spustowa',pts,r,'rynna',16); return o
def eaves(rect,zs,ze,sides,wallrect=None,name='Okap'):
    """podbitka, deska czołowa, rynna. rect – obrys okapu; zs – spód podbitki; ze – górna krawędź okapu"""
    x0,x1,y0,y1=rect; t=.03
    for s in sides:
        if s=='f': box('Deska_czolowa',x0,x1,y0,y0+t,zs-.02,ze-.01,'grafit')
        if s=='k': box('Deska_czolowa',x0,x1,y1-t,y1,zs-.02,ze-.01,'grafit')
        if s=='l': box('Deska_czolowa',x0,x0+t,y0+t,y1-t,zs-.02,ze-.01,'grafit')
        if s=='r': box('Deska_czolowa',x1-t,x1,y0+t,y1-t,zs-.02,ze-.01,'grafit')
def build():
    use('01_Bryla')
    gz=[.93,1.65,2.37]
    W=wall
    # --- parter: ściany zewnętrzne
    W('Sciana_F_front','x',0,.4,0,7.5,ZG,3.0,[(0,1.75,.93,2.37),(5.72,7.5,.93,2.37)],grooves=gz,plinth=-.12)
    W('Sciana_F_lewa','y',0,.4,.4,6.0,ZG,3.0,[(.4,1.45,.93,2.37)],grooves=gz,plinth=-.12,caps=(0,0))
    W('Sciana_F_prawa','y',7.5,7.1,.4,4.4,ZG,3.0,[(.4,1.45,.93,2.37)],grooves=gz,plinth=-.12,caps=(0,0))
    W('Sciana_wejscie','x',5.6,6.0,-2.4,0,ZG,C1,[(-2.0,-.5,-.02,2.4)],plinth=-.12,caps=(0,0))
    W('Sciana_G_front','x',5.0,5.35,-10,-2.4,ZG,3.0,[(-8.3,-3.35,ZG,2.1)],grooves=gz,plinth=-.12)
    W('Sciana_G_lewa','y',-10,-9.65,5.35,13.65,ZG,3.0,[(7.6,9.4,1.5,2.1)],grooves=gz,plinth=-.12,caps=(0,0))
    W('Sciana_G_tyl','x',14,13.65,-10,-2.8,ZG,3.0,[(-9.2,-8.3,-.02,2.1),(-6.6,-5.4,1.1,2.1)],grooves=gz,plinth=-.12)
    W('Sciana_G_prawa','y',-2.8,-3.15,12.5,13.65,ZG,3.0,plinth=-.12,caps=(0,0))
    W('Sciana_M_front_dol','x',4.0,4.4,7.5,8.5,ZG,C1,plinth=-.12,caps=(0,1))
    W('Sciana_M_zach','y',-2.8,-2.4,5.35,12.1,ZG,C1,[(6.6,7.5,0,2.05)],caps=(0,0),mo='farba')
    # --- M: piętro front, lewa, prawa (obie kondygnacje), tył
    W('Sciana_M_front_gora','x',4.0,4.4,-2.8,8.5,C1+.05,6.5,[(-2.8,-.5,4.5,6.0),(6.95,8.5,4.5,6.0)])
    W('Sciana_M_lewa_gora','y',-2.8,-2.4,4.4,12.1,C1+.05,6.5,[(4.4,5.7,4.5,6.0)],caps=(0,0))
    W('Sciana_M_prawa','y',8.5,8.1,4.4,12.1,ZG,6.5,[(4.7,6.75,0,2.5),(7.4,11.6,0,C1),(8.72,11.6,F2,C2),(4.4,5.6,4.5,6.0)],caps=(0,0),plinth=-.12)
    W('Sciana_M_tyl','x',12.5,12.1,-2.8,8.5,ZG,6.5,[(-1.85,-.85,2.3,5.7),(.35,.95,1.5,2.2),(2.3,3.9,.9,2.4),(5.1,8.0,0,2.5),(.9,2.5,4.45,6.0),(3.9,4.5,5.0,6.0),(5.9,6.7,3.5,6.0),(7.1,7.9,3.5,6.0)],plinth=-.12)
    # --- R
    W('Sciana_R_front','x',7.0,7.4,8.5,12.7,ZG,6.5,[(9.1,12.7,0,2.5),(10.6,12.7,3.95,6.0)],plinth=-.12,caps=(0,1))
    W('Sciana_R_prawa','y',12.7,12.3,7.4,11.6,ZG,6.5,[(7.4,9.0,0,2.5),(7.4,8.9,3.95,6.0)],plinth=-.12,caps=(0,0))
    W('Sciana_R_tyl','x',12.0,11.6,8.5,12.7,ZG,6.5,[(9.3,10.9,.5,2.5),(9.4,11.2,4.3,6.0)],plinth=-.12,caps=(0,1))
    # --- stropy i posadzki konstrukcyjne
    sl=lambda n,x0,x1,y0,y1,z0,z1,m='sufit': box(n,x0,x1,y0,y1,z0,z1,m,bev=0)
    sl('Plyta_fundamentowa',.08,7.42,.08,6,-.31,-.02,'beton'); sl('Plyta_fundamentowa',-2.72,8.42,5.68,12.42,-.31,-.02,'beton'); sl('Plyta_fundamentowa',7.4,8.42,4.08,6,-.31,-.02,'beton'); sl('Plyta_fundamentowa',8.4,12.62,7.08,11.92,-.31,-.02,'beton'); sl('Plyta_garaz',-9.92,-2.86,5.08,13.92,-.5,-.285,'beton')
    sl('Sufit_kuchnia',.3,7.2,.3,4.0,C1,3.0); sl('Strop',-.3,8.45,4.0,12.1,C1,F2-.02); sl('Strop',-2.5,-.3,5.5,8.67,C1,F2-.02); sl('Strop_wysiegnik',-2.8,-.0,4.0,5.65,C1-.12,C1+.05,'podbitka'); sl('Strop_wysiegnik_gora',-2.72,-.08,4.08,5.65,C1+.05,F2-.02,'podbitka'); sl('Strop',8.45,12.4,7.3,11.7,C1,F2-.02); sl('Sufit_garaz',-9.8,-2.8,5.2,13.8,2.75,2.95)
    sl('Sufit_pietro',-2.6,8.25,4.2,12.3,C2,6.25); sl('Sufit_pietro',8.25,12.5,7.2,11.8,C2,6.25)
    # --- ścianki wewnętrzne parter
    iw('Scianka_hol_salon','y',1.5,1.62,4.4,12.1,0,[(6.5,8.1,2.4)]); iw('Scianka_garderoba','x',4.28,4.4,.4,1.62,0)
    iw('Scianka_gabinet_tyl','y',4.6,4.72,9.0,12.1,0); iw('Scianka_gabinet','x',9.0,9.12,1.62,4.72,0,[(2.0,2.9)])
    iw('Scianka_WC','x',10.0,10.12,-.2,1.5,0,[(.25,1.05)]); iw('Scianka_schody','y',-.32,-.2,8.67,12.1,0,z1=C1)
    wall('Scianka_pralnia','x',11.5,11.62,-9.65,-2.8,ZG,2.75,[(-5.2,-4.3,ZG,1.8)],'farba','farba')
    # --- ścianki piętro
    iw('Scianka_kor_front','x',7.2,7.32,-2.4,8.1,1,[(.9,1.8),(4.0,4.9)]); iw('Scianka_dzieci','y',2.6,2.72,4.4,7.2,1)
    iw('Scianka_kor_tyl','x',8.6,8.72,-.2,8.5,1,[(1.4,2.3),(5.6,6.5)]); iw('Scianka_schody_g','y',-.32,-.2,8.6,12.1,1); iw('Scianka_laz','y',3.2,3.32,8.72,12.1,1); iw('Scianka_gard','y',5.0,5.12,8.72,12.1,1,[(8.95,9.85)])
    # --- posadzki
    fl=lambda n,x0,x1,y0,y1,z,m: box('Podloga_'+n,x0,x1,y0,y1,z-.02,z,m,bev=0,rnd=False)
    fl('kuchnia',.35,7.15,.35,4.4,0,'gres'); fl('salon_jadalnia',1.55,8.5,4.4,9.06,0,'deska_x'); fl('salon',4.66,8.5,9.06,12.32,0,'deska_x'); fl('salon_R',8.5,12.52,7.18,11.7,0,'deska_x'); fl('prog_kuchnia',7.15,8.2,4.3,4.4,0,'deska_x')
    fl('hol',-2.45,1.55,5.95,8.67,0,'gres'); fl('hol',-.32,1.55,8.67,10.06,0,'gres'); fl('hol_wneka',.35,1.55,4.35,5.95,0,'gres'); fl('podest',-2.45,-.3,8.67,12.2,0,'gres'); fl('wc',-.26,1.55,10.06,12.2,0,'gres_ciemny'); fl('gabinet',1.55,4.66,9.06,12.2,0,'deska_x')
    fl('garaz',-9.7,-2.75,5.0,11.56,-.28,'beton_garaz'); fl('pralnia',-9.7,-2.75,11.56,13.7,-.28,'gres_ciemny')
    fl('korytarz',-.3,8.45,7.26,8.66,F2,'deska_x'); fl('korytarz',-2.45,-.3,7.26,8.67,F2,'deska_x'); fl('pokoj_A',-2.5,2.66,4.3,7.26,F2,'deska_x'); fl('pokoj_B',2.66,8.2,4.3,7.26,F2,'deska_x'); fl('lazienka',-.26,3.26,8.66,12.2,F2,'gres'); fl('garderoba',3.26,5.06,8.66,12.2,F2,'deska_x'); fl('sypialnia',5.06,8.5,8.66,12.2,F2,'deska_x'); fl('sypialnia_R',8.5,12.4,7.3,11.7,F2,'deska_x')
    # --- listwy przypodłogowe (główne pomieszczenia)
    def lis(x0,x1,y0,y1,z=0): box('Listwa',x0,x1,y0,y1,z,z+.09,'bialy_lakier',bev=.004)
    for a in [(1.62,1.635,4.4,6.45),(1.62,1.635,8.15,9.0),(2.95,4.72,8.985,9.0),(4.72,4.735,9.0,12.1),(1.62,1.95,8.985,9.0),(8.0,8.1,12.085,12.1),(4.72,5.05,12.085,12.1)]: lis(*a)
    for a in [(5.12,5.135,9.9,12.1),(6.55,8.1,8.72,8.735),(5.12,5.85,12.085,12.1),(8.5,9.35,11.585,11.6),(11.25,12.3,11.585,11.6),(12.285,12.3,8.95,11.6),(-2.4,2.6,7.185,7.2),(2.72,8.1,7.185,7.2),(-2.4,.9,7.32,7.335),(1.85,3.95,7.32,7.335),(4.95,8.1,7.32,7.335),(2.35,5.55,8.585,8.6)]: lis(*a,z=F2)
    use('02_Dach')
    T28=math.tan(math.radians(28)); mb=MB()
    def hip(x0,x1,y0,y1,z,t,capsx=True):
        h=(y1-y0)/2; w=(x1-x0)/2
        if w>=h:
            zr=z+h*t; a=(x0+h,y0+h,zr); b=(x1-h,y0+h,zr)
            tiles(mb,[(x0,y0,z),(x1,y0,z),b,a]); tiles(mb,[(x1,y1,z),(x0,y1,z),a,b]); tiles(mb,[(x0,y1,z),(x0,y0,z),a]); tiles(mb,[(x1,y0,z),(x1,y1,z),b])
        else:
            zr=z+w*t; a=(x0+w,y0+w,zr); b=(x0+w,y1-w,zr)
            tiles(mb,[(x0,y0,z),(x1,y0,z),a]); tiles(mb,[(x1,y1,z),(x0,y1,z),b]); tiles(mb,[(x0,y1,z),(x0,y0,z),a,b]); tiles(mb,[(x1,y0,z),(x1,y1,z),b,a])
        for p in ((x0,y0,z),(x1,y0,z)): caps(mb,p,a if (p[0]==x0 or w<h) else b)
        for p in ((x0,y1,z),(x1,y1,z)): caps(mb,p,(b if w<h else (a if p[0]==x0 else b)))
        if (Vector(a)-Vector(b)).length>.1: caps(mb,a,b)
    hip(-3.9,9.6,2.9,13.6,6.78,T28); mb.obj('Dach_glowny'); mb=MB()
    # skrzydło R – połacie wchodzą w dach główny
    x0,x1,y0,y1,z=4.6,13.8,5.9,13.1,6.78; h=3.6; a=(x0,y0+h,z+h*T28); b=(x1-h,y0+h,z+h*T28)
    tiles(mb,[(9.58,y0,z),(x1,y0,z),b,(x0+1.4,y0+h,z+h*T28)]); tiles(mb,[(x1,y1,z),(9.58,y1,z),(x0+1.4,y0+h,z+h*T28),b]); tiles(mb,[(x1,y0,z),(x1,y1,z),b]); caps(mb,(x1,y0,z),b); caps(mb,(x1,y1,z),b); caps(mb,(7.6,y0+h,z+h*T28),b); mb.obj('Dach_skrzydlo'); mb=MB()
    # garaż – kalenica dochodzi do ściany piętra
    x0,x1,y0,y1,z=-10.9,-2.8,4.1,14.9,3.3; h=5.4; r=(x0+h,y0+h,z+h*T28); q=(x1,y0+h,z+h*T28)
    tiles(mb,[(x0,y0,z),(x1,y0,z),q,r]); tiles(mb,[(x1,y1,z),(x0,y1,z),r,q]); tiles(mb,[(x0,y1,z),(x0,y0,z),r]); caps(mb,(x0,y0,z),r); caps(mb,(x0,y1,z),r); caps(mb,r,q); mb.obj('Dach_garaz'); mb=MB()
    # parterowy wykusz frontowy
    x0,x1,y0,y1,z=-.9,8.4,-.9,4.0,3.3; zt=z+4.9*math.tan(math.radians(20)); dx=2.35
    tiles(mb,[(x0,y0,z),(x1,y0,z),(x1-dx,y1,zt),(x0+dx,y1,zt)]); tiles(mb,[(x0,y1,z),(x0,y0,z),(x0+dx,y1,zt)]); tiles(mb,[(x1,y0,z),(x1,y1,z),(x1-dx,y1,zt)]); caps(mb,(x0,y0,z),(x0+dx,y1,zt)); caps(mb,(x1,y0,z),(x1-dx,y1,zt)); mb.obj('Dach_front'); mb=MB()
    hip(9.15,14.1,1.5,7.0,3.3,math.tan(math.radians(20))); mb.obj('Dach_taras')
    # podbitki, deski, rynny
    sl('Podbitka_F',-.88,8.38,-.88,4.0,2.96,3.02,'podbitka'); sl('Podbitka_G',-10.88,-2.8,4.12,14.88,2.96,3.02,'podbitka'); sl('Podbitka_M',-3.88,9.58,2.92,13.58,6.45,6.52,'podbitka'); sl('Podbitka_R',8.4,13.78,5.92,13.08,6.451,6.521,'podbitka'); sl('Podbitka_taras',9.17,14.08,1.52,6.98,2.96,3.02,'podbitka')
    eaves((-.9,8.4,-.9,4.0),2.96,3.3,'flr'); eaves((-10.9,-2.8,4.1,14.9),2.96,3.3,'flk'); eaves((-3.9,9.6,2.9,13.6),6.45,6.78,'flk'); box('Deska_czolowa',9.57,9.6,2.93,5.95,6.43,6.77,'grafit'); box('Deska_czolowa',9.57,9.6,13.05,13.57,6.43,6.77,'grafit'); box('Deska_czolowa',9.6,13.8,5.9,5.93,6.43,6.77,'grafit'); box('Deska_czolowa',9.6,13.8,13.07,13.1,6.43,6.77,'grafit'); box('Deska_czolowa',13.77,13.8,5.93,13.07,6.43,6.77,'grafit'); eaves((9.15,14.1,1.5,7.0),2.96,3.3,'flr')
    g=.075
    gutter([(-.9-g,4,3.27),(-.9-g,-.9-g,3.27),(8.4+g,-.9-g,3.27),(8.4+g,4,3.27)]); gutter([(-2.8,4.1-g,3.27),(-10.9-g,4.1-g,3.27),(-10.9-g,14.9+g,3.27),(-2.8,14.9+g,3.27)]); gutter([(9.6+g,5.85,6.75),(9.6+g,2.9-g,6.75),(-3.9-g,2.9-g,6.75),(-3.9-g,13.6+g,6.75),(9.6+g,13.6+g,6.75),(9.6+g,13.15,6.75)]); gutter([(9.7,5.9-g,6.75),(13.8+g,5.9-g,6.75),(13.8+g,13.1+g,6.75),(9.7,13.1+g,6.75)]); gutter([(9.15-g,7,3.27),(9.15-g,1.5-g,3.27),(14.1+g,1.5-g,3.27),(14.1+g,7,3.27)])
    # ciemny pas pod podbitką
    for a in [(0,7.5,-.006,.0),(-10,-2.4,4.994,5.0)]: box('Pas',*a,2.78,2.96,'grafit_mat',bev=0)
    box('Pas',-.006,0,0,5.6,2.78,2.96,'grafit_mat',bev=0); box('Pas',7.5,7.506,0,4,2.78,2.96,'grafit_mat',bev=0); box('Pas',-10.006,-10,5,14,2.78,2.96,'grafit_mat',bev=0); box('Pas',-2.806,8.506,3.994,4,6.25,6.45,'grafit_mat',bev=0); box('Pas',-2.806,-2.8,4,12.5,6.25,6.45,'grafit_mat',bev=0); box('Pas',8.5,8.506,4,7,6.25,6.45,'grafit_mat',bev=0); box('Pas',8.5,12.706,6.994,7,6.25,6.45,'grafit_mat',bev=0); box('Pas',12.7,12.706,7,12,6.25,6.45,'grafit_mat',bev=0); box('Pas',-2.8,8.5,12.5,12.506,6.25,6.45,'grafit_mat',bev=0); box('Pas',8.5,12.7,12,12.006,6.25,6.45,'grafit_mat',bev=0)
    # rury spustowe
    pipe([(3.75,-.975,3.2),(3.75,-.975,3.08),(3.75,-.05,2.72),(3.75,-.05,ZG)]); pipe([(-9.93,4.03,3.2),(-9.93,4.03,3.05),(-9.93,4.94,2.7),(-9.93,4.94,ZG)]); pipe([(.55,2.82,6.7),(.55,2.82,6.55),(.55,3.95,6.2),(.55,3.95,4.75)]); pipe([(-2.6,13.68,6.7),(-2.6,13.68,6.5),(-2.6,12.55,6.1),(-2.6,12.55,ZG)]); pipe([(12.6,13.18,6.7),(12.6,13.18,6.5),(12.6,12.05,6.1),(12.6,12.05,ZG)]); pipe([(13.55,1.42,3.2),(13.55,1.42,3.0),(13.55,1.95,2.8),(13.55,1.95,ZG)])
    # komin i okno dachowe
    box('Komin',4.6,5.25,9.6,10.5,8.2,10.75,'grafit_mat',bev=.01); box('Czapa_komina',4.52,5.33,9.52,10.58,10.75,10.83,'beton',bev=.01)
    for i in (0,1): cyl('Wylot',.09,10.83,11.05,4.93,9.85+.4*i,'stal')
    with Group('Okno_dachowe') as gr:
        box('Rama_dach',-.5,.5,-.7,.7,.02,.12,'grafit',bev=.01); box('Szyba_dach',-.42,.42,-.6,.6,.10,.125,'ekran',bev=.003)
    a28=math.radians(28); yy=7.0; gr.at(-5.6,yy,3.3+(yy-4.1)*T28+.03); gr.e.rotation_euler=(a28,0,0)
    box('Lawa_kominiarska',3.7,6.1,8.9,9.15,9.62,9.65,'grafit')
    use('03_Okna_drzwi')
    t=.15  # cofnięcie szyby
    so=lambda y,s=-1:(y-.035,y+.12) if s<0 else (y-.12,y+.035)
    # narożne – wykusz
    win('Okno_naroznik_FL','x',t,t-.04,1.75,.93,2.37,sillo=(-.035,.12),silli=(.2,.44)); win('Okno_naroznik_FL2','y',t,t+.04,1.45,.93,2.37,sillo=(-.035,.12),silli=(.2,.44))
    win('Okno_naroznik_FR','x',t,5.72,7.5-t+.04,.93,2.37,sillo=(-.035,.12),silli=(.2,.44)); win('Okno_naroznik_FR2','y',7.5-t,t+.04,1.45,.93,2.37,sillo=(7.38,7.535),silli=(7.06,7.3))
    # narożne – piętro
    win('Okno_pietro_L','x',4+t,-2.8+t-.04,-.5,4.5,6.0,sillo=(3.965,4.12),silli=(4.2,4.44)); win('Okno_pietro_L2','y',-2.8+t,4+t+.04,5.7,4.5,6.0,sillo=(-2.835,-2.68),silli=(-2.6,-2.36))
    win('Okno_pietro_P','x',4+t,6.95,8.5-t+.04,4.5,6.0,sillo=(3.965,4.12),silli=(4.2,4.44)); win('Okno_pietro_P2','y',8.5-t,4+t+.04,5.6,4.5,6.0,sillo=(8.38,8.535),silli=(8.06,8.3))
    win('Okno_R_gora','x',7+t,10.6,12.7-t+.04,3.95,6.0,sillo=(6.965,7.12),silli=(7.2,7.44)); win('Okno_R_gora2','y',12.7-t,7+t+.04,8.9,3.95,6.0,sillo=(12.58,12.735),silli=(12.26,12.5))
    # przeszklenia salonu i jadalni
    win('HS_jadalnia','y',8.5-t,4.7,6.75,0,2.5,div=[5.72],hs=True); win('HS_taras','x',7+t,9.1,12.7-t+.04,0,2.5,div=[10.9],hs=True); win('Fix_taras','y',12.7-t,7+t+.04,9.0,0,2.5,hs=True); win('HS_ogrod','x',12.5-t,5.1,8.0,0,2.5,div=[6.55],hs=True)
    for (x,y,dx,dy) in ((8.27,5.62,-.03,0),(10.8,7.23,0,.03),(6.45,12.27,0,-.03)): box('Klamka_HS',x-.015,x+.015,y-.015,y+.015,.85,1.15,'czarny_metal',bev=.006)
    win('Okno_schody','x',12.5-t,-1.85,-.85,2.3,5.7,trans=4.0,sillo=(12.38,12.535)); win('Okno_WC','x',12.5-t,.35,.95,1.5,2.2,sillo=(12.38,12.535),silli=(12.06,12.3)); win('Okno_gabinet','x',12.5-t,2.3,3.9,.9,2.4,div=[3.1],sillo=(12.38,12.535),silli=(12.0,12.3)); win('Okno_lazienka','x',12.5-t,.9,2.5,4.45,6.0,div=[1.7],sillo=(12.38,12.535),silli=(12.06,12.3)); win('Okno_garderoba','x',12.5-t,3.9,4.5,5.0,6.0,sillo=(12.38,12.535))
    for a in ((5.9,6.7),(7.1,7.9)): win('Porte_fenetre','x',12.5-t,*a,3.5,6.0,sillo=(12.38,12.535)); box('Balustrada_szklo',a[0]-.03,a[1]+.03,12.5,12.512,3.55,4.55,'szklo',bev=0)
    win('Okno_salon_R','x',12-t,9.3,10.9,.5,2.5,sillo=(11.88,12.035),silli=(11.56,11.8)); win('Okno_R_tyl','x',12-t,9.4,11.2,4.3,6.0,div=[10.3],sillo=(11.88,12.035),silli=(11.56,11.8)); win('Okno_garaz','y',-10+t,7.6,9.4,1.5,2.1,div=[8.5],sillo=(-10.035,-9.88)); win('Okno_pralnia','x',14-t,-6.6,-5.4,1.1,2.1,div=[-6.0],sillo=(13.88,14.035))
    # brama garażowa segmentowa
    with Group('Brama_garazowa') as g:
        for i in range(4): box('Segment',-8.3,-3.35,5.14,5.19,ZG+.01+i*.598,ZG+.01+i*.598+.592,'grafit_mat',bev=.007)
        box('Uszczelka',-8.3,-3.35,5.135,5.2,ZG,ZG+.02,'guma',bev=.004)
        for x in (-8.32,-3.35): box('Prowadnica',x-.02,x+.05,5.2,5.24,ZG,2.1,'grafit_mat')
    g.at(0,0,0)
    # drzwi wejściowe
    with Group('Drzwi_wejsciowe') as g:
        for a in ((-2.0,-1.93),(-.57,-.5),(-.98,-.91)): box('Oscieznica',*a,5.7,5.8,-.02,2.4,'grafit')
        box('Oscieznica',-2.0,-.5,5.7,5.8,2.33,2.4,'grafit'); box('Skrzydlo',-1.93,-.98,5.715,5.785,0,2.33,'grafit_mat',bev=.004); box('Prog',-2,-.5,5.66,5.84,-.03,0,'stal')
        for z in (.45,.95,1.45,1.95): box('Listwa_inox',-1.9,-1.28,5.710,5.716,z,z+.008,'stal',bev=.001)
        mb=MB(); mb.poly([(-.91,5.75,0),(-.57,5.75,0),(-.57,5.75,2.33),(-.91,5.75,2.33)],'szyba'); mb.obj('Szyba_boczna')
        tube('Pochwyt',[(-1.08,5.65,.4),(-1.08,5.65,1.95)],.017,'stal',16)
        for z in (.55,1.8): tube('Mocowanie',[(-1.08,5.65,z),(-1.08,5.72,z)],.009,'stal')
        box('Czytnik',-1.13,-1.04,5.70,5.716,1.02,1.13,'czarny_polysk')
    g.at(0,0,0)
    with Group('Drzwi_pralnia_ogrod') as g: box('Skrzydlo',-9.2,-8.3,13.83,13.89,-.02,2.1,'grafit_mat',bev=.006); tube('Klamka',[(-8.42,13.9,1.02),(-8.42,13.95,1.02),(-8.55,13.95,1.02)],.01,'stal')
    g.at(0,0,0)
    # drzwi wewnętrzne
    def door(axis,d,u0,u1,z,ang=0,h=2.1,hinge=0,mat='bialy_lakier',side=1):
        """d – środek ściany; ang – uchylenie"""
        w=u1-u0; B=(lambda n,a,b,c,e,f,g_,m,**k: box(n,a,b,c,e,f,g_,m,**k)) if axis=='x' else (lambda n,a,b,c,e,f,g_,m,**k: box(n,c,e,a,b,f,g_,m,**k))
        for a in ((u0-.06,u0+.012),(u1-.012,u1+.06)):
            for s in (-1,1): B('Opaska',*a,d+s*.06,d+s*.072,z,z+h-.0125,mat)
            B('Oscieze',max(a[0],u0),min(a[1],u1),d-.06,d+.06,z,z+h,mat)
        for s in (-1,1): B('Opaska',u0-.06,u1+.06,d+s*.06,d+s*.072,z+h-.012,z+h+.06,mat)
        with Group('Drzwi') as g:
            box('Skrzydlo',0,w-.03,-.02,.02,.008,h-.015,mat,bev=.003)
            for s in (-1,1):
                box('Szyld',w-.13,w-.08,s*.02,s*.028,.98,1.03,'czarny_metal'); tube('Klamka',[(w-.105,s*.024,1.005),(w-.105,s*.062,1.005),(w-.225,s*.062,1.005)],.0085,'czarny_metal')
        hu=u0+.015 if hinge==0 else u1-.015; base=0 if axis=='x' else 90; rot=base+(ang if hinge==0 else 180-ang)
        if axis=='x': g.at(hu,d,z,rot)
        else: g.at(d,hu,z,rot)
    use('04_Drzwi_wewnetrzne')
    door('y',-2.6,6.6,7.5,0,0,2.05); door('x',9.06,2.0,2.9,0,0); door('x',10.06,.25,1.05,0,0); door('x',7.26,.9,1.8,F2,-75,hinge=1); door('x',7.26,4.0,4.9,F2,0); door('x',8.66,1.4,2.3,F2,0); door('x',8.66,5.6,6.5,F2,75); door('y',5.06,8.95,9.85,F2,0)
    # szklane przesuwne hol/salon
    for (a,b,d) in ((6.5,7.32,1.50),(7.28,8.1,1.55)):
        for (u,v) in ((a,a+.035),(b-.035,b)): box('Rama_loft',d-.015,d+.015,u,v,.01,2.38,'czarny')
        for z in (.01,.8,1.6,2.345): box('Rama_loft',d-.015,d+.015,a+.035,b-.035,z,z+.035,'czarny')
        box('Szyba_loft',d-.003,d+.003,a+.02,b-.02,.03,2.36,'szyba',bev=0)
