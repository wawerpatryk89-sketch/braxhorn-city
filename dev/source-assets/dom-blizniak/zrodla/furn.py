from lib import *
from props import put,load
pi=math.pi; h2=pi/2
def loft(mb,secs,mat,seg=40,xf=None,cap0=True,cap1=True,smooth=True,wob=None):
    """secs: (cx,cy,z,rx,ry,wykładnik)"""
    t=np.linspace(0,2*pi,seg,endpoint=False); V=[]
    for k_,(cx,cy,z,rx,ry,e) in enumerate(secs):
        c,s=np.cos(t),np.sin(t)
        if wob: g=wob[0]*(k_/len(secs)); rx=rx*(1+g*3*np.sin(t*wob[1]+wob[2]+k_*.25)); ry=ry*(1+g*.35*np.sin(t*wob[1]*.5+wob[2]))
        V.append(np.c_[cx+rx*np.sign(c)*np.abs(c)**(2/e),cy+ry*np.sign(s)*np.abs(s)**(2/e),np.full(seg,z)])
    v=np.concatenate(V); f=[]
    for i in range(len(secs)-1):
        for k in range(seg): j=(k+1)%seg; f.append((i*seg+k,i*seg+j,(i+1)*seg+j,(i+1)*seg+k))
    mb.add(v,f,mat,smooth=smooth,xf=xf)
    if cap0: mb.add(V[0],[tuple(range(seg))[::-1]],mat,uv=[[(p[0],p[1]) for p in V[0][::-1]]],xf=xf)
    if cap1: mb.add(V[-1],[tuple(range(seg))],mat,uv=[[(p[0],p[1]) for p in V[-1]]],xf=xf)
def garment(mb,x,y,zt,th,wd,ln,mat,axis='x',seed=0):
    """Ubranie na wieszaku: ramiona, prosty korpus, pionowe fałdy."""
    r=random.Random(seed); S=[]; fl=r.uniform(1.0,1.18)
    for f,w in ((0,.16),(.015,.30),(.05,.62),(.09,.90),(.13,1.0),(.3,.97),(.55,.98),(.8,1.02),(1,1.05)): S.append((0,0,-f*ln,th/2*(.55+.45*min(1,f*6))*(1+(fl-1)*f),wd/2*w*(1+(fl-1)*f*.5),2.3))
    S=[(x if axis=='x' else x,y,zt+q[2],*( (q[3],q[4]) if axis=='x' else (q[4],q[3]) ),q[5]) for q in S]; loft(mb,S[::-1],mat,36,wob=None) if False else loft(mb,S,mat,36,wob=(.10,8,r.uniform(0,6)))
def idoor(c,w,s0,s1,z0,d0,d1,name,ang=0,hinge='s0',mat='dab',h=2.05):
    mb=MB('Drzwi_'+name,c); z1=z0+h; t=.07
    for dd in ((d0-.013,d0+.002),(d1-.002,d1+.013)):
        w.box(mb,s0-t+.015,s0+.015,*dd,z0,z1-.0155,mat,.003); w.box(mb,s1-.015,s1+t-.015,*dd,z0,z1-.0155,mat,.003); w.box(mb,s0-t+.015,s1+t-.015,*dd,z1-.015,z1+t-.015,mat,.003)
    w.box(mb,s0+.001,s0+.02,d0+.003,d1-.003,z0,z1-.02,mat); w.box(mb,s1-.02,s1-.001,d0+.003,d1-.003,z0,z1-.02,mat); w.box(mb,s0+.001,s1-.001,d0+.003,d1-.003,z1-.0199,z1-.001,mat)
    L=s1-s0-.046; hs=s0+.023 if hinge=='s0' else s1-.023; p=w.pt(hs,(d0+d1)/2,z0+.008)
    base={'front':0,'left':h2,'right':h2,'back':0}[w.k]+(0 if hinge=='s0' else pi); xf=T(*p,rz=base+ang)
    H=h-.032; mb.box(0,L,-.02,.02,0,H,mat,.002,xf=xf)
    for sg in (-1,1):
        mb.cyl((L-.06,sg*.02,1.0),(L-.06,sg*.026,1.0),.025,mat='czarny_metal',seg=20,xf=xf); mb.cyl((L-.06,sg*.02,1.0),(L-.06,sg*.06,1.0),.008,mat='czarny_metal',seg=10,xf=xf); mb.box(L-.185,L-.05,sg*.052-.007,sg*.052+.007,.992,1.008,'czarny_metal',.003,xf=xf)
    return mb.done()
def openings(s0,s1,z0,h=2.05): return (s0,s1,z0-.01,z0+h)
def skirt(mb,x0,x1,y0,y1,z,gaps=(),mat='lakier_bialy',h=.09,t=.014):
    """gaps: (bok,a,b) bok in 'x0','x1','y0','y1'"""
    for side,a,b in (('x0',y0,y1),('x1',y0,y1),('y0',x0,x1),('y1',x0,x1)):
        cuts=[(a,b)]
        for g in gaps:
            if g[0]!=side: continue
            n=[]
            for p,q in cuts:
                if g[2]<=p or g[1]>=q: n.append((p,q)); continue
                if g[1]>p: n.append((p,g[1]))
                if g[2]<q: n.append((g[2],q))
            cuts=n
        for p,q in cuts:
            if side=='x0': mb.box(x0,x0+t,p,q,z,z+h,mat,.003)
            if side=='x1': mb.box(x1-t,x1,p,q,z,z+h,mat,.003)
            if side=='y0': mb.box(p,q,y0,y0+t,z,z+h,mat,.003)
            if side=='y1': mb.box(p,q,y1-t,y1,z,z+h,mat,.003)
def curtain(c,w,s0,s1,z0,z1,d,mat,name,folds=None,amp=.035,seed=0):
    mb=MB(name,c); r=np.random.default_rng(seed+int(abs(s0)*100)); n=int((s1-s0)/.012); folds=folds or max(3,int((s1-s0)/.11)); u=np.linspace(0,1,n); V=np.linspace(0,1,14); ph=u*folds*2*pi+np.cumsum(r.normal(0,.05,n)); P=np.zeros((14,n,3))
    for i,v in enumerate(V):
        k=.55+.45*v; off=amp*k*np.sin(ph+.25*np.sin(3*v+u*7))+.006*np.sin(ph*2.3+v*4); ss=s0+(s1-s0)*(u+ .006*np.sin(ph*.5+v*5))
        for j in range(n): P[i,j]=w.pt(ss[j],d+off[j],z1-(z1-z0)*v)
    L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P[6],axis=0),axis=1))]; uv=[[(L[j],(1-v)*(z1-z0)) for j in range(n)] for v in V]
    mb.grid(P,mat,uv=uv); return mb.done()
def rod(c,w,s0,s1,z,d,name='Karnisz'):
    mb=MB(name,c); mb.cyl(w.pt(s0,d,z),w.pt(s1,d,z),.011,mat='czarny_metal',seg=12)
    for s in (s0,s1): mb.cyl(w.pt(s-.012,d,z),w.pt(s+.012,d,z),.018,mat='czarny_metal',seg=12)
    for s in (s0+.08,s1-.08): mb.cyl(w.pt(s,0,z),w.pt(s,d,z),.006,mat='czarny_metal',seg=8)
    mb.done()
def frame(c,w,s,z,W_,H_,art,name,pp=.06,fm='czarny_dab',d=0):
    mb=MB(name,c); t=.022; a,b=s-W_/2,s+W_/2; l,h=z-H_/2,z+H_/2
    for q in ((a,a+t,l,h),(b-t,b,l,h),(a+t,b-t,l,l+t),(a+t,b-t,h-t,h)): w.box(mb,q[0],q[1],d+.002,d+.03,q[2],q[3],fm,.002)
    w.box(mb,a+t,b-t,d+.002,d+.012,l+t,h-t,'papier'); i=t+pp; pts=[w.pt(a+i,d+.0135,l+i),w.pt(b-i,d+.0135,l+i),w.pt(b-i,d+.0135,h-i),w.pt(a+i,d+.0135,h-i)]
    n=np.cross(np.subtract(pts[1],pts[0]),np.subtract(pts[2],pts[0])); o=np.subtract(w.pt(s,1,z),w.pt(s,0,z)); ar=(W_-2*i)/(H_-2*i); u1,v1=(1,1/ar) if ar>1 else (ar,1); uv=[(0,0),(u1,0),(u1,v1),(0,v1)]
    if n@o<0: pts=pts[::-1];uv=uv[::-1]
    mb.add(pts,[(0,1,2,3)],art,uv=[uv]); mb.done()
def books(mb,L,hmax=.27,dep=.19,xf=None,fill=1.0,seed=0):
    r=random.Random(seed); x=0
    while x<L*fill-.05:
        t=r.uniform(.014,.042);h=r.uniform(.62,1)*hmax;d=dep*r.uniform(.75,1); m=f'ksiazka{r.randrange(9)}'; lean=0
        mb.box(x,x+t,-d/2,d/2,0,h,m,.0025,xf=xf); mb.box(x+.002,x+t-.002,-d/2+.004,d/2+.003,h-.0005,h+.0008,'papier',xf=xf); x+=t+r.uniform(.0005,.0025)
def sofa(c,name,L,D,mat,xf,n=3,pil=('len_rudy','len_jasny'),arm=.17,leg='czarny_metal'):
    mb=MB(name,c); hL=L/2; mb.cushion(0,0,.21,L-.03,D-.04,.16,mat,r=.04,puff=.0,xf=xf,noise=.002)
    for s in (-1,1): mb.cushion(s*(hL-arm/2),-.01,.33,arm,D,.46,mat,r=.035,puff=.004,xf=xf,noise=.001)
    mb.cushion(0,D/2-.11,.44,L-2*arm+.02,.20,.62,mat,r=.04,puff=.004,xf=xf,noise=.001)
    w=(L-2*arm)/n
    for i in range(n):
        x=-hL+arm+w*(i+.5); mb.cushion(x,-.085,.365,w-.006,D-.20,.18,mat,r=.035,puff=.016,n=20,xf=xf,noise=.0022)
        mb.cushion(0,0,0,w-.012,.17,.44,mat,r=.05,puff=.026,n=20,noise=.003,xf=xf@T(x,D/2-.27,.655,rx=-.20))
    for sx in (-1,1):
        for sy in (-1,1): mb.cyl((sx*(hL-.1),sy*(D/2-.1),0),(sx*(hL-.1),sy*(D/2-.1),.14),.014,mat=leg,seg=12,xf=xf)
    for i,p in enumerate(pil):
        s=-1 if i%2==0 else 1; mb.pillow(.50,.50,.17,p,xf=xf@T(s*(hL-arm-.27),D/2-.44,.685,rz=s*-.28,rx=-.32,ry=s*.06),seed=i+3)
    return mb.done(origin=tuple(xf.translation))
def drape(name,size,body,z0,mat_cells=(70,76),frames=55,th=.0,pin=None,stiff=8,seed=1):
    """Symulacja tkaniny: prostokąt opada na bryłę body (funkcja budująca kolizje). Zwraca siatkę (wierzchołki, oczka)."""
    f=f'/home/claude/work/sim_{name}.npz'
    nx,ny=mat_cells
    if not os.path.exists(f):
        sc=bpy.data.scenes.new('sim'); cur=bpy.context.window.scene if bpy.context.window else None; c=bpy.data.collections.new('sim'); sc.collection.children.link(c); mb=MB('kol',c); M.setdefault('simm',bpy.data.materials.new('simm')); body(mb); b=weld(mb.done()); 
        for m in (b,): 
            m.modifiers.new('c','COLLISION'); m.collision.thickness_outer=.006; m.collision.cloth_friction=12
        r=np.random.default_rng(seed); X=np.linspace(-size[0]/2,size[0]/2,nx);Y=np.linspace(-size[1]/2,size[1]/2,ny); v=[(x,y,z0+.02*math.sin(x*5+seed)*math.cos(y*4)+float(r.normal(0,.0015))) for y in Y for x in X]; fc=[(j*nx+i,j*nx+i+1,(j+1)*nx+i+1,(j+1)*nx+i) for j in range(ny-1) for i in range(nx-1)]
        me=bpy.data.meshes.new('cl'); me.from_pydata(v,[],fc); o=bpy.data.objects.new('cl',me); c.objects.link(o); m=o.modifiers.new('cl','CLOTH'); s=m.settings; s.quality=7; s.mass=.45; s.tension_stiffness=12; s.compression_stiffness=10; s.shear_stiffness=4; s.bending_stiffness=stiff; s.air_damping=3; s.shrink_min=-.055; m.collision_settings.use_self_collision=True; m.collision_settings.self_distance_min=.010; m.collision_settings.distance_min=.008; m.collision_settings.collision_quality=3; m.point_cache.frame_end=frames
        for k in range(1,frames+1):
            sc.frame_set(k); dg=sc.view_layers[0].depsgraph; dg.update()
        e=o.evaluated_get(dg); co=np.zeros(nx*ny*3,np.float32); e.data.vertices.foreach_get('co',co); np.savez(f,co=co.reshape(ny,nx,3)); bpy.data.scenes.remove(sc)
        for q in (o,b): bpy.data.objects.remove(q)
    return np.load(f)['co']
def cloth_obj(c,name,P,mat,xf,th=.02,size=None,sub=1):
    mb=MB(name,c); ny,nx=P.shape[:2]; uv=[[(i/(nx-1)*size[0],j/(ny-1)*size[1]) for i in range(nx)] for j in range(ny)]; mb.grid(P,mat,uv=uv); ob=mb.done(origin=(0,0,0)); ob.matrix_world=xf
    m=ob.modifiers.new('Grubosc','SOLIDIFY'); m.thickness=th; m.offset=1; 
    if sub: s=ob.modifiers.new('Wygladzenie','SUBSURF'); s.levels=sub;s.render_levels=sub
    return ob
def bed(c,name,Wd,Ln,xf,mat='len_szary',pled='pled',duvet='posciel',pil=2,head=True,accent='len_zielony'):
    """Łóżko: głowa przy y=+Ln/2, nogi -y (lokalnie)."""
    mb=MB(name,c); 
    mb.cushion(0,0,.20,Wd+.06,Ln+.06,.24,mat,r=.03,puff=.0,xf=xf,noise=.001)
    for sx in (-1,1):
        for sy in (-1,1): mb.cyl((sx*(Wd/2-.1),sy*(Ln/2-.1),0),(sx*(Wd/2-.1),sy*(Ln/2-.1),.09),.018,mat='czarny_dab',seg=12,xf=xf)
    mb.cushion(0,0,.42,Wd,Ln,.22,'posciel',r=.05,puff=.008,n=18,xf=xf,noise=.002)
    pw=min(.72,Wd/pil-.08)
    for i in range(pil):
        x=(i-(pil-1)/2)*(pw+.07); mb.pillow(pw,.52,.21,'posciel',xf=xf@T(x,Ln/2-.17,.745,rx=-.36),n=30,seed=i+20); 
        if pil>1: mb.pillow(pw*.86,.46,.18,'len_naturalny',xf=xf@T(x*.96,Ln/2-.35,.715,rx=-.46),n=30,seed=i+40)
    mb.pillow(.52,.32,.15,accent,xf=xf@T(.03,Ln/2-.53,.67,rx=-.60,rz=.06),seed=77); mb.done(origin=tuple(xf.translation))
    key=f'{Wd:.2f}x{Ln:.2f}'
    def body(m): m.cushion(0,0,.32,Wd+.07,Ln+.07,.42,'simm',r=.05,puff=.01,n=16,noise=.002); m.box(-3,3,-3,3,-.2,.0,'simm')
    s=(Wd+.62,Ln*.80); P=drape('koldra_'+key,s,body,.66,stiff=14,seed=2)
    cloth_obj(c,name+'_koldra',P,duvet,xf@T(0,-Ln*.13,.028),.035,s)
    s2=(Wd+.75,.72); P2=drape('pled_'+key,s2,body,.66,(90,34),stiff=3,seed=5); cloth_obj(c,name+'_pled',P2,pled,xf@T(0,-Ln*.30,.078),.012,s2)
def toilet(c,name,xf):
    """Miska wisząca, ściana przy y=0, przód w -y."""
    mb=MB(name,c); S=[(0,-.22,.06,.10,.13,2.6),(0,-.235,.14,.145,.20,2.7),(0,-.25,.26,.172,.245,2.8),(0,-.262,.34,.18,.26,2.8),(0,-.264,.355,.178,.258,2.8)]; loft(mb,S,'ceramika',48,xf=xf); mb.box(-.15,.15,-.14,0,.08,.345,'ceramika',.03,xf=xf)
    loft(mb,[(0,-.258,.358,.184,.262,2.7),(0,-.258,.372,.186,.264,2.7),(0,-.258,.376,.182,.26,2.7)],'ceramika',48,xf=xf); loft(mb,[(0,-.258,.380,.184,.262,2.7),(0,-.258,.394,.186,.264,2.7),(0,-.258,.402,.176,.252,2.7)],'ceramika',48,xf=xf)
    mb.box(-.125,.125,-.012,0,.86,1.02,'czarny_metal',.004,xf=xf); mb.box(-.11,-.01,-.017,-.01,.89,.99,'czarny_metal',.003,xf=xf); mb.box(.0,.11,-.017,-.01,.89,.99,'czarny_metal',.003,xf=xf); mb.done(origin=tuple(xf.translation))
def faucet(mb,x,y,z,ang,mat='czarny_metal',h=.26,r=.16,s=1,xf=None):
    d=np.array((math.cos(ang),math.sin(ang),0)); p=np.array((x,y,z)); A=np.linspace(0,pi,14); rr=r/2; pts=[p,p+(0,0,h*.5)]+[p+np.array((0,0,h))+d*(rr-rr*np.cos(a))+np.array((0,0,rr*np.sin(a))) for a in A]+[p+d*r+np.array((0,0,h-.05))]
    mb.cyl(p,p+(0,0,.012),.027,mat=mat,seg=20,xf=xf); mb.tube(pts,.0115*s,mat,12,xf=xf); e=np.cross(d,(0,0,1)); q=p+(0,0,.07); mb.cyl(q,q+e*.045,.010,mat=mat,seg=12,xf=xf); mb.cyl(q+e*.045,q+e*.05+np.array((0,0,.07)),.006,mat=mat,seg=8,xf=xf)
def basin(mb,x,y,z,rx,ry,h=.13,mat='ceramika',xf=None,e=3):
    loft(mb,[(x,y,z,rx*.80,ry*.78,e),(x,y,z+h*.5,rx*.95,ry*.94,e),(x,y,z+h,rx,ry,e),(x,y,z+h+.004,rx-.004,ry-.004,e),(x,y,z+h,rx-.012,ry-.012,e),(x,y,z+h*.5,rx*.90,ry*.88,e),(x,y,z+.03,rx*.70,ry*.66,e),(x,y,z+.022,.03,.03,2)],mat,44,xf=xf,cap1=False); mb.cyl((x,y,z+.018),(x,y,z+.026),.031,mat='chrom',seg=20,xf=xf)
def plant(c,name,x,y,z,sub,s=1,pot='len',rz=0,pr=.17,ph=.32,pm='ceramika'):
    mb=MB('Donica_'+name,c); mb.lathe([(pr*.72,0),(pr*.76,.005),(pr*.97,ph*.8),(pr,ph),(pr-.012,ph+.003),(pr-.02,ph*.93),(pr-.022,ph*.88)],pm,40,xf=T(x,y,z)); mb.cyl((x,y,z),(x,y,z+.01),pr*.74,mat=pm,seg=32); mb.cyl((x,y,z+ph*.86),(x,y,z+ph*.88),pr-.018,mat='ziemia',seg=32); mb.done()
    put(*name.split('#')[0:1],c,x,y,z+ph*.87,rz,s,sub=sub)
def lamp_ring(mb,x,y,z,r): mb.cyl((x,y,z-.012),(x,y,z),r,mat='lakier_bialy',seg=24); mb.cyl((x,y,z-.0135),(x,y,z-.0125),r*.78,mat='swiatlo_led',seg=24)
def light(c,name,x,y,z,power,size=.25,kind='AREA',color=(1,.91,.80),rot=(0,0,0)):
    l=bpy.data.lights.new(name,kind); l.energy=power; l.color=color
    if kind=='AREA': l.shape='DISK'; l.size=size
    else: l.shadow_soft_size=size
    o=bpy.data.objects.new(name,l); o.location=(x,y,z); o.rotation_euler=rot; o.visible_camera=False; o['rot']=1; c.objects.link(o); return o
