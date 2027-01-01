from core import *
import cv2
from scipy.spatial.transform import Rotation as Rot
def leaves_from(setname,hmax=None,eps=.006,keep=None):
    """obrysy liści ze skanu: [(pts_local Nx2, uv Nx2)], nasada w (0,0), wysokość=1"""
    im=cv2.imread(f'{A}/acg/{setname}/{setname}_2K-JPG_Opacity.jpg',0); H,W0=im.shape; _,b=cv2.threshold(im,128,255,cv2.THRESH_BINARY); b=cv2.morphologyEx(b,cv2.MORPH_CLOSE,np.ones((9,9),np.uint8))
    cs,_=cv2.findContours(b,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_SIMPLE); out=[]
    for c in cs:
        if cv2.contourArea(c)<.004*H*W0: continue
        a=cv2.approxPolyDP(c,eps*cv2.arcLength(c,True),True)[:,0].astype(float); uv=np.c_[a[:,0]/W0,1-a[:,1]/H]; p=np.c_[a[:,0],-a[:,1]]; i=np.argmin(p[:,1]); p=p-p[i]; h=p[:,1].max(); p/=h
        ar=np.sum(p[:,0]*np.roll(p[:,1],-1)-np.roll(p[:,0],-1)*p[:,1])
        if ar<0: p=p[::-1]; uv=uv[::-1]
        out.append((p,uv))
    return out if keep is None else [out[i] for i in keep]
def simple_leaf(w=.5,n=3):
    t=np.linspace(0,1,n+2)[1:-1]; L=[(0,0)]+[(-w*math.sin(pi*x**.8)*.5,x) for x in t][::1]+[(0,1)]+[(w*math.sin(pi*x**.8)*.5,x) for x in t][::-1]; p=np.array(L)[::-1]; return [(p,p*.1+.5)]
def frames(d,up,rr):
    """macierz: Y=d (kierunek liścia), Z≈normalna"""
    d=d/np.linalg.norm(d,axis=1)[:,None]; z=up-d*np.sum(up*d,1)[:,None]; z/=np.linalg.norm(z,axis=1)[:,None]+1e-9; x=np.cross(d,z); return np.stack([x,d,z],2)
def put_leaves(mb,P,D,N,size,shapes,mat,rr,cvar=.18,fold=.18,tint=None,curl=.25):
    """wstaw liście: P pozycje, D kierunki, N normalne"""
    n=len(P); F=frames(D,N,rr); k=rr.integers(0,len(shapes),n); size=np.broadcast_to(size,(n,))
    for s,(p,uv) in enumerate(shapes):
        ix=np.where(k==s)[0]
        if not len(ix): continue
        m=len(p); q=np.c_[p,-fold*abs(p[:,0])*-1-curl*p[:,1]**2]; V=np.einsum('nij,mj->nmi',F[ix],q)*size[ix][:,None,None]+P[ix][:,None]
        c=1+rr.normal(0,cvar,(len(ix),1)); c=np.clip(c,.45,1.6); hue=rr.normal(0,cvar*.5,(len(ix),1)); C=np.c_[c*(1+hue),c,c*(1-abs(hue)*.6),np.ones((len(ix),1))]
        if tint is not None: C[:,:3]*=tint
        C=np.repeat(C.clip(0,2)*.5,m,0)
        mb.raw(V.reshape(-1,3),np.arange(len(ix)*m),np.full(len(ix),m),np.tile(uv,(len(ix),1)),mat,True,C)
def rotv(v,ax,a): return Rot.from_rotvec(np.asarray(ax)/np.linalg.norm(ax)*a).apply(v)
def perp(d,rr): 
    r=rr.normal(size=3); r-=d*np.dot(r,d); return r/np.linalg.norm(r)
def tree(name,seed=1,H=7,trunk=2.0,rad=2.4,r0=.09,leaf=.085,nleaf=26000,shapes=None,lmat=None,bark=None,n1=16,n2=9,n3=6,up=.35,droop=.0,cv=.16,tint=None,top=.0):
    rr=np.random.default_rng(seed); mb=MB(); tips=[]
    def br(p,d,L,r,n,wob,g):
        pts=[p]; q=p.copy(); d=d/np.linalg.norm(d)
        for i in range(n): d=d+rr.normal(0,wob,3)+np.array([0,0,g/n]); d/=np.linalg.norm(d); q=q+d*L/n; pts.append(q.copy())
        return np.array(pts)
    tp=br(np.zeros(3),np.array([rr.normal(0,.03),rr.normal(0,.03),1]),H*.94,r0,14,.035,.1); tr=np.linspace(1,.12,15)*r0; tr[0]*=1.35; mb.tube(tp,tr,bark,12,caps=False)
    def at(pts,t): j=min(int(t*(len(pts)-1)),len(pts)-2); f=t*(len(pts)-1)-j; return pts[j]*(1-f)+pts[j+1]*f,(pts[j+1]-pts[j])/np.linalg.norm(pts[j+1]-pts[j])
    az=rr.uniform(0,6)
    for i in range(n1):
        t=trunk/H+(1-trunk/H)*(i+.3)/n1*.98; p,d=at(tp,min(t,.995)); u=(t-trunk/H)/(1-trunk/H); env=rad*(math.sin(pi*min(1,(u*.80+.20)))**.62)*(1-.30*top*u); az+=2.4+rr.normal(0,.25); ang=math.radians(72-38*u); dd=np.array([math.cos(az)*math.sin(ang),math.sin(az)*math.sin(ang),math.cos(ang)]); L=env*rr.uniform(.82,1.12); r1=max(.012,r0*.42*(1-.6*u)); b=br(p,dd,L,r1,8,.07,up); mb.tube(b,np.linspace(r1,r1*.25,9),bark,7,caps=False)
        for j in range(n2):
            t2=.22+.78*(j+rr.uniform(0,.8))/n2; p2,d2=at(b,min(t2,.99)); ax=perp(d2,rr); d3=rotv(d2,ax,math.radians(rr.uniform(32,62)))+np.array([0,0,.15]); L2=L*(.50-.28*t2)*rr.uniform(.8,1.25)+.10; c=br(p2,d3,L2,0,5,.10,up*.6-droop); mb.tube(c,np.linspace(r1*.34,r1*.10,6),bark,5,caps=False)
            for k in range(n3):
                t3=.15+.85*(k+rr.uniform(0,.9))/n3; p3,d4=at(c,min(t3,.99)); d5=rotv(d4,perp(d4,rr),math.radians(rr.uniform(25,60))); L3=L2*.45*rr.uniform(.7,1.2)+.08; w=br(p3,d5,L3,0,3,.14,.1-droop); mb.tube(w,np.linspace(r1*.12+.0012,.0012,4),bark,3,caps=False); tips.append(w)
    nt=len(tips); per=max(3,int(nleaf/nt)); Pp=[];Dd=[]
    T=np.array(tips); t=rr.uniform(.05,1,(nt,per))*3; j=np.minimum(t.astype(int),2); f=(t-j)[...,None]; ix=np.arange(nt)[:,None]; P=T[ix,j]*(1-f)+T[ix,j+1]*f; D=(T[ix,j+1]-T[ix,j]); D/=np.linalg.norm(D,axis=2)[...,None]; D=D*.5+rr.normal(0,.55,D.shape)+np.array([0,0,-.15]); P=P.reshape(-1,3); D=D.reshape(-1,3); ce=np.array([0,0,H*.55]); out=P-ce; out/=np.linalg.norm(out,axis=1)[:,None]; N=np.array([0,0,1.])*.9+out*.5+rr.normal(0,.38,P.shape)
    put_leaves(mb,P,D,N,leaf*rr.uniform(.65,1.2,len(P)),shapes,lmat,rr,cv,tint=tint); return mb.data(name,sharp=0)
def hedge(name,L=1.0,W2=.55,H=1.1,n=5200,leaf=.05,shapes=None,lmat=None,bark=None,seed=3,tint=None):
    rr=np.random.default_rng(seed); mb=MB(); mb.box(-L/2+.05,-W2/2+.11,.05,L/2-.05,W2/2-.11,H-.13,plain('Wnętrze żywopłotu','#10160b',1,spec=0),c=.03)
    a=[L*H,L*H,L*W2]; a=np.array(a)/sum(a); s=rr.choice(3,n,p=a); u=rr.uniform(-.5,.5,n); v=rr.uniform(0,1,n); P=np.zeros((n,3)); N=np.zeros((n,3)); dp=rr.exponential(.035,n).clip(0,.13)-.02; wob=.022*np.sin(u*9+v*7)+.018*np.sin(v*15+u*4)
    for k,sg in((0,-1),(1,1)): m=s==k; P[m]=np.c_[u[m]*L,sg*(W2/2-dp[m]+wob[m]),v[m]**.9*H]; N[m]=(0,sg,.35)
    m=s==2; P[m]=np.c_[u[m]*L,(v[m]-.5)*W2,H-dp[m]+wob[m]]; N[m]=(0,0,1)
    ne=int(n*.10); uu=rr.uniform(-.5,.5,ne*2); vv=rr.uniform(0,1,ne*2); sg=np.r_[-np.ones(ne),np.ones(ne)]; P=np.r_[P,np.c_[sg*(L/2-rr.uniform(-.02,.05,ne*2)),uu*W2,vv*H]]; N=np.r_[N,np.c_[sg,np.zeros(ne*2),np.full(ne*2,.3)]]; n=len(P)
    D=rr.normal(0,.6,(n,3))+N*.45+np.array([0,0,.25]); N=N+rr.normal(0,.45,(n,3)); put_leaves(mb,P,D,N,leaf*rr.uniform(.6,1.25,n),shapes,lmat,rr,.2,tint=tint)
    for i in range(7): x=rr.uniform(-.45,.45)*L; mb.tube([(x,0,0),(x+rr.normal(0,.03),rr.normal(0,.05),.3)],.011,bark,6)
    return mb.data(name,sharp=0)
def ball(name,r=.35,n=4200,leaf=.03,lmat=None,shapes=None,seed=4,sq=.9,tint=None):
    rr=np.random.default_rng(seed); mb=MB(); d=rr.normal(size=(n,3)); d/=np.linalg.norm(d,axis=1)[:,None]; rad=r*(1-rr.exponential(.06,n).clip(0,.35)+.03*np.sin(d[:,0]*9)*np.sin(d[:,1]*8)); P=d*rad[:,None]*[1,1,sq]+[0,0,r*sq*.92]; k=P[:,2]>0; P,d=P[k],d[k]; mb.lathe([(0,0)]+[(r*.78*math.cos(a),r*sq*.92+r*.78*sq*math.sin(a)) for a in np.linspace(-pi/2+.3,pi/2,12)],plain('Wnętrze żywopłotu','#10160b',1,spec=0),16)
    put_leaves(mb,P,d*.6+rr.normal(0,.5,P.shape),d+rr.normal(0,.35,P.shape),leaf*rr.uniform(.6,1.3,len(P)),shapes or simple_leaf(.62,3),lmat,rr,.2,tint=tint); return mb.data(name,sharp=0)
def thuja(name,H=1.9,r=.30,n=6500,lmat=None,seed=5,m=6,sk=1.):
    rr=np.random.default_rng(seed); mb=MB(); z=H*(1-rr.uniform(0,1,n)**.62); u=z/H; R_=r*np.minimum(1,(1-u)**.60*1.25)*(.85+.15*np.minimum(u*8,1)); a=rr.uniform(0,2*pi,n); rad=R_*(1-rr.exponential(.12,n).clip(0,.5)); P=np.c_[np.cos(a)*rad,np.sin(a)*rad,z*.97]; o=np.c_[np.cos(a),np.sin(a),np.zeros(n)]; D=o*.55+np.array([0,0,1.0])+rr.normal(0,.22,(n,3)); N=np.cross(D,np.array([0,0,1.]))*rr.choice([-1,1],n)[:,None]+o*.6+rr.normal(0,.3,(n,3))
    pts=[]
    for i in range(m): t=i/m; pts+=[(.05+.20*math.sin(pi*(t*.85+.08)),t*.92+.06),(.05+.06*(1-t),t*.92+.12)]
    L=[(0,0)]+pts+[(0,1.08)]+[(-x,y) for x,y in pts[::-1]]; sh=[(np.array(L),np.array(L)*.1)]
    mb.lathe([(0,0),(r*.6,.05),(r*.72,H*.3),(r*.4,H*.72),(0,H*.95)],plain('Wnętrze żywopłotu','#10160b',1,spec=0),14); put_leaves(mb,P,D,N,rr.uniform(.07,.13,n)*sk,sh,lmat,rr,.17,fold=.05,curl=.1); return mb.data(name,sharp=0)
def hydrangea(name,seed=6,heads=17,R_=.42,H=.62,col='#eef0df',lmat=None,shapes=None,stem=None,gra=False):
    rr=np.random.default_rng(seed); mb=MB(); fm=leafmat('Kwiat hortensji '+col,color=col,transl=.3,rough=.6); P=[];D=[];N=[]
    pet=[]; 
    for k in range(4): a=k*pi/2; pet.append((math.cos(a)*.30,math.sin(a)*.30)); pet+= [(math.cos(a-.35+.0)*.95,math.sin(a-.35)*.95),(math.cos(a)*1.08,math.sin(a)*1.08),(math.cos(a+.35)*.95,math.sin(a+.35)*.95)]
    # kwiat czteropłatkowy
    Q=[]; 
    for k in range(4): a=k*pi/2; Q+=[(.9*math.cos(a-.45),.9*math.sin(a-.45)),(1.05*math.cos(a),1.05*math.sin(a)),(.9*math.cos(a+.45),.9*math.sin(a+.45)),(.33*math.cos(a+pi/4),.33*math.sin(a+pi/4))]
    if gra: Q=[(1.0*math.cos(a+.4),1.0*math.sin(a+.4)) for a in(0,pi/2,pi,pi*1.5)]
    fl=[(np.array(Q)+[0,.0],np.array(Q)*.1+.5)]
    for h in range(heads):
        a=h*2.4+rr.uniform(-.2,.2); q=math.sqrt((h+.5)/heads); c=np.array([math.cos(a)*q*R_,math.sin(a)*q*R_,H*(1-.42*q*q)+rr.uniform(-.05,.05)]); r=rr.uniform(.075,.115); mb.tube([(c[0]*.25,c[1]*.25,0),(c[0]*.6,c[1]*.6,c[2]*.5),tuple(c)],[.006,.005,.004],stem,5,caps=False)
        n=210; d=rr.normal(size=(n,3)); d/=np.linalg.norm(d,axis=1)[:,None]; d=d[d[:,2]>-.55]; pp=c+d*r*[1,1,.82]; up=np.array([0,0,1.])+rr.normal(0,.5,d.shape); tint=np.array([1,1,1])*rr.uniform(.85,1.05)*np.array([rr.uniform(.9,1.06),1,rr.uniform(.85,1.05)])
        put_leaves(mb,pp,np.cross(d,rr.normal(size=d.shape)),d+rr.normal(0,.25,d.shape),r*.155,fl,fm,rr,.07,fold=0,curl=0,tint=tint)
    n=330; a=rr.uniform(0,2*pi,n); q=np.sqrt(rr.uniform(.03,1,n)); z=rr.uniform(.06,1,n); P=np.c_[np.cos(a)*q*R_*1.0,np.sin(a)*q*R_*1.0,z*H*(1-.40*q*q)*.92]; o=np.c_[np.cos(a),np.sin(a),np.zeros(n)]; put_leaves(mb,P,o+rr.normal(0,.45,P.shape)+[0,0,.1],np.array([0,0,1.])+o*.5+rr.normal(0,.3,P.shape),rr.uniform(.10,.16,n),shapes,lmat,rr,.16); return mb.data(name,sharp=0)
def lavender(name,seed=7,n=150,H=.48):
    rr=np.random.default_rng(seed); mb=MB(); g=leafmat('Łodyga lawendy',color='#7d9070',transl=.3); f=leafmat('Kwiat lawendy',color='#6a55a8',transl=.25,rough=.7); P=[];D=[];PF=[];DF=[]
    for i in range(n):
        a=rr.uniform(0,2*pi); s=rr.uniform(0,1)**.6*.42; h=H*rr.uniform(.72,1.1)*(1-.25*s); b=np.array([math.cos(a)*s*.25,math.sin(a)*s*.25,0]); t=np.linspace(0,1,5); pts=b+np.c_[math.cos(a)*s*h*t**1.5,math.sin(a)*s*h*t**1.5,h*t*(1-.1*s)]; mb.tube(pts,.0013,g,3,caps=False)
        d=pts[-1]-pts[-2]; d/=np.linalg.norm(d); m=20; u=rr.uniform(0,1,m)*.085; PF.append(pts[-1]-d*u[:,None]+d*.012); DF.append(d*.7+rr.normal(0,.6,(m,3)))
    PF=np.concatenate(PF);DF=np.concatenate(DF); put_leaves(mb,PF,DF,rr.normal(size=PF.shape),rr.uniform(.009,.016,len(PF)),simple_leaf(.8,2),f,rr,.2)
    k=900; a=rr.uniform(0,2*pi,k); q=rr.uniform(0,.14,k); P=np.c_[np.cos(a)*q,np.sin(a)*q,rr.uniform(0,.16,k)]; put_leaves(mb,P,np.c_[np.cos(a)*.6,np.sin(a)*.6,np.ones(k)]+rr.normal(0,.3,P.shape),rr.normal(size=P.shape),rr.uniform(.04,.08,k),simple_leaf(.12,2),g,rr,.15); return mb.data(name,sharp=0)
def blades(mb,P,A_,H,lean,w,mat,rr,seg=4,cv=.16,tint=None):
    """źdźbła: paski zwężane"""
    n=len(P); t=np.linspace(0,1,seg+1); dx=np.c_[np.cos(A_),np.sin(A_)]; sd=np.c_[-np.sin(A_),np.cos(A_)]; C=P[:,None,:]+0
    X=P[:,0][:,None]+dx[:,0][:,None]*(lean*H)[:,None]*t**2; Y=P[:,1][:,None]+dx[:,1][:,None]*(lean*H)[:,None]*t**2; Z=P[:,2][:,None]+H[:,None]*(t-.28*lean[:,None]*t**2); ww=(w*(1-t[:-1]**2*.85))[None]*np.ones((n,1))
    V=np.zeros((n,2*seg+1,3)); 
    for i in range(seg): 
        for s,k in((-1,0),(1,1)): V[:,2*i+k]=np.stack([X[:,i]+s*sd[:,0]*ww[:,i]/2,Y[:,i]+s*sd[:,1]*ww[:,i]/2,Z[:,i]],1)
    V[:,-1]=np.stack([X[:,-1],Y[:,-1],Z[:,-1]],1); L=[];F=[]
    for i in range(seg-1): L+=[2*i,2*i+1,2*i+3,2*i+2]; F.append(4)
    L+=[2*seg-2,2*seg-1,2*seg]; F.append(3); m=2*seg+1; Lf=(np.array(L)[None]+np.arange(n)[:,None]*m).ravel(); FF=np.tile(F,n); uvt=np.array([(i%2,(i//2)/seg) for i in range(m)]); UV=np.tile(uvt[L],(n,1)); hv=uvt[L][:,1]
    c=(1+rr.normal(0,cv,(n,1))).clip(.5,1.5); hue=rr.normal(0,.10,(n,1)); dry=(rr.uniform(0,1,(n,1))<.05)*1.; C=np.c_[c*(1+hue+dry*.7),c*(1+dry*.15),c*(1-abs(hue))*(1-dry*.2)]; C=C[:,None]*(.50+.62*hv)[None,:,None]
    if tint is not None: C=C*tint
    C=np.concatenate([C*.5,np.ones(C.shape[:2]+(1,))],2).reshape(-1,4); mb.raw(V.reshape(-1,3),Lf,FF,UV,mat,True,C.clip(0,1))
def grassclump(name,seed,mat,n=150,R_=.16,h=(.028,.060),w=.0030):
    rr=np.random.default_rng(seed); mb=MB(); a=rr.uniform(0,2*pi,n); q=np.sqrt(rr.uniform(0,1,n))*R_; P=np.c_[np.cos(a)*q,np.sin(a)*q,np.full(n,-.004)]; blades(mb,P,rr.uniform(0,2*pi,n),rr.uniform(*h,n),rr.uniform(.1,.9,n),w,mat,rr,3); return mb.data(name,sharp=0)
def ornamental(name,seed=9,n=420,H=.95,mat=None,plume=None):
    rr=np.random.default_rng(seed); mb=MB(); a=rr.uniform(0,2*pi,n); q=rr.uniform(0,.09,n); P=np.c_[np.cos(a)*q,np.sin(a)*q,np.zeros(n)]; blades(mb,P,a+rr.normal(0,.3,n),H*rr.uniform(.45,1,n),rr.uniform(.15,1.1,n),.007,mat,rr,7,.14)
    if plume:
        for i in range(26): aa=rr.uniform(0,2*pi); s=rr.uniform(.1,.42); h=H*rr.uniform(1.05,1.35); t=np.linspace(0,1,7); p=np.c_[np.cos(aa)*s*h*t**2,np.sin(aa)*s*h*t**2,h*t*(1-.15*s)]; mb.tube(p,.0014,plume,3,caps=False); m=60; u=rr.uniform(0,.2,m); d=p[-1]-p[-2]; d/=np.linalg.norm(d); put_leaves(mb,p[-1]-d*u[:,None]+rr.normal(0,.004,(m,3)),d+rr.normal(0,.35,(m,3)),rr.normal(size=(m,3)),rr.uniform(.018,.035,m),simple_leaf(.16,2),plume,rr,.1)
    return mb.data(name,sharp=0)
def scatter(obj,collection,density,smin,smax,seed=0,tilt=.12,name='Rozsiew'):
    ng=bpy.data.node_groups.new(name,'GeometryNodeTree'); ng.interface.new_socket('Geometry',in_out='INPUT',socket_type='NodeSocketGeometry'); ng.interface.new_socket('Geometry',in_out='OUTPUT',socket_type='NodeSocketGeometry'); N=ng.nodes; L=ng.links
    i=N.new('NodeGroupInput'); o=N.new('NodeGroupOutput'); d=N.new('GeometryNodeDistributePointsOnFaces'); d.inputs['Density'].default_value=density; d.inputs['Seed'].default_value=seed; c=N.new('GeometryNodeCollectionInfo'); c.inputs['Collection'].default_value=collection; c.inputs['Separate Children'].default_value=True; c.inputs['Reset Children'].default_value=True
    p=N.new('GeometryNodeInstanceOnPoints'); p.inputs['Pick Instance'].default_value=True; r=N.new('FunctionNodeRandomValue'); r.data_type='FLOAT_VECTOR'; r.inputs[0].default_value=(-tilt,-tilt,0); r.inputs[1].default_value=(tilt,tilt,2*pi); s=N.new('FunctionNodeRandomValue'); s.data_type='FLOAT'; 
    fl=[x for x in s.inputs if x.type=='VALUE']; fl[0].default_value=smin; fl[1].default_value=smax; j=N.new('GeometryNodeJoinGeometry')
    L.new(i.outputs[0],d.inputs[0]); L.new(d.outputs[0],p.inputs['Points']); L.new(c.outputs[0],p.inputs['Instance']); L.new(r.outputs[0],p.inputs['Rotation']); L.new([x for x in s.outputs if x.type=='VALUE'][0],p.inputs['Scale']); L.new(i.outputs[0],j.inputs[0]); L.new(p.outputs[0],j.inputs[0]); L.new(j.outputs[0],o.inputs[0])
    for k,n in enumerate((i,d,c,r,s,p,j,o)): n.location=(k*190,0)
    m=obj.modifiers.new(name,'NODES'); m.node_group=ng; return m
def hidden(name,meshes):
    """kolekcja źródłowa dla rozsiewu (niewidoczna)"""
    c=bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c)
    for m in meshes: c.objects.link(bpy.data.objects.new(m.name,m))
    bpy.context.view_layer.layer_collection.children[name].exclude=True; return c
PL={}
def build_all():
    sl=leaves_from('LeafSet009',eps=.012); mp=leaves_from('LeafSet010',eps=.007); i9=f'{A}/acg/LeafSet009/LeafSet009_2K-JPG_Color.jpg'; i10=f'{A}/acg/LeafSet010/LeafSet010_2K-JPG_Color.jpg'
    print('obrysy',len(sl),len(mp),[len(p) for p,_ in sl],[len(p) for p,_ in mp])
    # UWAGA: atrybut Col jest połowiony, więc val=2
    Lg=leafmat('Liść lipy',i9,hue=.515,sat=.92,val=1.4,transl=.3); Lh=leafmat('Liść grabu',i9,hue=.53,sat=1.05,val=1.10); Lm=leafmat('Liść klonu',i10,hue=.505,sat=.88,val=1.5,transl=.28); Ly=leafmat('Liść klonu żółtawy',i10,hue=.488,sat=.9,val=1.65,transl=.28); Lb=leafmat('Liść bukszpanu',color='#3f5f2a',val=1.9,transl=.2,rough=.3); Lt=leafmat('Łuska tui',color='#3d5a2b',val=1.9,transl=.18); Lhy=leafmat('Liść hortensji',i9,hue=.54,sat=1.1,val=1.15); G_=leafmat('Trawa',color='#5c7a30',val=2.0,transl=.4,rough=.5); Go=leafmat('Trawa ozdobna',color='#7f8f4c',val=2.0,transl=.4); Gp=leafmat('Kłos trawy',color='#cdb78c',val=2.0,transl=.4)
    bk=pbr('Kora klonu','bark_platanus',scale=.6); bk2=pbr('Kora wiśni','sakura_bark',scale=.5); st=leafmat('Łodyga',color='#5c6b38',val=2)
    PL['klon']=tree('Klon',seed=2,H=5.6,trunk=1.7,rad=1.75,r0=.065,leaf=.105,nleaf=23000,shapes=mp,lmat=Lm,bark=bk,n1=17,n2=8,n3=5)
    PL['klon_z']=tree('Klon złocisty',seed=12,H=4.4,trunk=1.35,rad=1.35,r0=.05,leaf=.095,nleaf=15000,shapes=mp,lmat=Ly,bark=bk,n1=15,n2=7,n3=5)
    PL['lipa']=tree('Lipa duża',seed=5,H=10.5,trunk=2.3,rad=3.6,r0=.16,leaf=.115,nleaf=62000,shapes=sl,lmat=Lg,bark=bk,n1=24,n2=10,n3=6)
    PL['grab']=tree('Grab',seed=8,H=7.6,trunk=1.4,rad=2.5,r0=.10,leaf=.10,nleaf=38000,shapes=sl,lmat=Lh,bark=bk2,n1=21,n2=9,n3=5)
    PL['krzew']=tree('Krzew',seed=21,H=1.5,trunk=.12,rad=.62,r0=.016,leaf=.055,nleaf=4200,shapes=sl,lmat=Lg,bark=bk2,n1=14,n2=6,n3=3)
    for k in range(3): PL[f'zyw{k}']=hedge(f'Żywopłot grabowy {k+1}',shapes=sl,lmat=Lh,bark=bk2,seed=30+k)
    for k in range(2): PL[f'zyww{k}']=hedge(f'Żywopłot wysoki {k+1}',H=1.85,W2=.62,n=8200,leaf=.058,shapes=sl,lmat=Lh,bark=bk2,seed=40+k)
    PL['bukszpan']=ball('Bukszpan kula',.34,lmat=Lb); PL['tuja']=thuja('Tuja kolumnowa',lmat=Lt); PL['tuja2']=thuja('Tuja kolumnowa 2',H=1.5,r=.26,n=5200,lmat=Lt,seed=15)
    PL['hort']=hydrangea('Hortensja biała',lmat=Lhy,shapes=sl,stem=st); PL['hort2']=hydrangea('Hortensja różowa',seed=16,col='#e3c3c0',lmat=Lhy,shapes=sl,stem=st,heads=14,R_=.36,H=.55); PL['lawenda']=lavender('Lawenda'); PL['lawenda2']=lavender('Lawenda 2',seed=17,n=120,H=.42)
    PL['trawaoz']=ornamental('Trawa ozdobna',mat=Go,plume=Gp); PL['trawaoz2']=ornamental('Trawa ozdobna 2',seed=19,H=.7,n=340,mat=Go)
    for k in range(5): PL[f'traw{k}']=grassclump(f'Kępka trawy {k+1}',60+k,G_)
    return PL
if __name__=='__main__':
    import sys
    from prev import *
    bpy.ops.wm.read_factory_settings(use_empty=True); import time; t=time.time(); build_all(); print('plants',time.time()-t,{k:len(m.polygons) for k,m in PL.items()})
    c=bpy.context.scene.collection
    def o(k,x,y,z=0,r=0,s=1): q=bpy.data.objects.new(k,PL[k]); c.objects.link(q); q.location=(x,y,z); q.rotation_euler=(0,0,r); q.scale=(s,)*3; return q
    g=MB(); floor_=pbr('Ziemia trawnika','grass_ground',hsv=(.53,1.1,.75)); g.grid(np.stack(list(np.meshgrid(np.linspace(-9,9,20),np.linspace(-4,9,20),indexing='ij'))+[np.zeros((20,20))],-1),floor_); q=g.obj('trawnik',c); scatter(q,hidden('Kępki',[PL[f'traw{k}'] for k in range(5)]),38,.75,1.3)
    o('lipa',-5.5,6); o('klon',-1.5,4.5); o('klon_z',1.5,4.3); o('grab',5.2,6)
    for i in range(4): o(f'zyw{i%3}',-6+i,1.5,0,pi*(i%2))
    for i in range(3): o(f'zyww{i%2}',3.5+i,1.8,0,pi*(i%2))
    o('bukszpan',-1.4,.6); o('tuja',-.4,1.0); o('tuja2',.3,1.1); o('hort',-3.2,-.3); o('hort2',-2.2,-.5); o('lawenda',-1.2,-.6); o('lawenda2',-.7,-.8); o('trawaoz',.5,-.3); o('trawaoz2',1.5,-.4); o('krzew',2.6,.3)
    stage(strength=1.5,rot=60,exp=.3,samples=24,res=(1400,800)); shot(cam('a',(0,-7.5,1.9),(0,2,2.1),26),'/tmp/pl1.png'); shot(cam('b',(-1.0,-3.0,1.1),(-.9,.3,.3),26),'/tmp/pl2.png')
def build_game():
    """odchudzone rośliny do gry: {klucz:(LOD0,LOD1)}"""
    sl=leaves_from('LeafSet009',eps=.03); mp=leaves_from('LeafSet010',eps=.042); q=lambda im,l:[(np.array([(-.38,.0),(.38,.0),(.38,1),(-.38,1)]),np.array([u[1][[0]].repeat(4,0)[0]*0+p for p in [(u[1][:,0].min()*.7+u[1][:,0].max()*.3,u[1][:,1].min()*.6+u[1][:,1].max()*.4)]*4])) for u in l]
    sq,mq=q(0,sl),q(0,mp); G={}; g=M; Lg,Lh,Lm,Ly=g['Liść lipy'],g['Liść grabu'],g['Liść klonu'],g['Liść klonu żółtawy']; bk,bk2=g['Kora klonu'],g['Kora wiśni']; Lb,Lt,Lhy=g['Liść bukszpanu'],g['Łuska tui'],g['Liść hortensji']
    def T(k,nm,sh,shq,lm,b,n0,n1_,lf,**kw): G[k]=(tree(nm+'_LOD0',shapes=sh,lmat=lm,bark=b,nleaf=n0,leaf=lf*1.22,**kw),tree(nm+'_LOD1',shapes=shq,lmat=lm,bark=b,nleaf=n1_,leaf=lf*2.5,**dict(kw,n1=max(6,kw['n1']//2+1),n2=4,n3=2)))
    T('klon','Klon',mp,mq,Lm,bk,8500,1500,.105,seed=2,H=5.6,trunk=1.7,rad=1.75,r0=.065,n1=15,n2=6,n3=4); T('klon_z','Klon_zlocisty',mp,mq,Ly,bk,6000,1100,.095,seed=12,H=4.4,trunk=1.35,rad=1.35,r0=.05,n1=13,n2=5,n3=4); T('lipa','Lipa',sl,sq,Lg,bk,15000,2600,.115,seed=5,H=10.5,trunk=2.3,rad=3.6,r0=.16,n1=20,n2=7,n3=4); T('grab','Grab',sl,sq,Lh,bk2,11000,2000,.10,seed=8,H=7.6,trunk=1.4,rad=2.5,r0=.10,n1=18,n2=6,n3=4); T('krzew','Krzew',sl,sq,Lg,bk2,1700,420,.055,seed=21,H=1.5,trunk=.12,rad=.62,r0=.016,n1=10,n2=4,n3=2)
    for i in range(3): G[f'zyw{i}']=(hedge(f'Zywoplot_{i+1}_LOD0',shapes=sl,lmat=Lh,bark=bk2,seed=30+i,n=2000,leaf=.075),hedge(f'Zywoplot_{i+1}_LOD1',shapes=sq,lmat=Lh,bark=bk2,seed=30+i,n=520,leaf=.13))
    for i in range(2): G[f'zyww{i}']=(hedge(f'Zywoplot_wysoki_{i+1}_LOD0',H=1.85,W2=.62,n=3200,leaf=.085,shapes=sl,lmat=Lh,bark=bk2,seed=40+i),hedge(f'Zywoplot_wysoki_{i+1}_LOD1',H=1.85,W2=.62,n=760,leaf=.15,shapes=sq,lmat=Lh,bark=bk2,seed=40+i))
    G['bukszpan']=(ball('Bukszpan_LOD0',.34,n=1500,leaf=.046,lmat=Lb,shapes=simple_leaf(.62,1)),ball('Bukszpan_LOD1',.34,n=380,leaf=.09,lmat=Lb,shapes=simple_leaf(.62,1)))
    G['tuja']=(thuja('Tuja_LOD0',n=2400,lmat=Lt,m=2,sk=1.25),thuja('Tuja_LOD1',n=500,lmat=Lt,m=1,sk=2.3)); G['tuja2']=(thuja('Tuja_2_LOD0',H=1.5,r=.26,n=2000,lmat=Lt,seed=15,m=2,sk=1.25),thuja('Tuja_2_LOD1',H=1.5,r=.26,n=420,lmat=Lt,seed=15,m=1,sk=2.3)); st=g['Łodyga']
    G['hort']=(hydrangea('Hortensja_biala_LOD0',gra=True,lmat=Lhy,shapes=sl,stem=st),None); G['hort2']=(hydrangea('Hortensja_rozowa_LOD0',gra=True,seed=16,col='#e3c3c0',lmat=Lhy,shapes=sl,stem=st,heads=14,R_=.36,H=.55),None); G['lawenda']=(lavender('Lawenda_LOD0',n=75),None); G['lawenda2']=(lavender('Lawenda_2_LOD0',seed=17,n=65,H=.42),None); G['trawaoz']=(ornamental('Trawa_ozdobna_LOD0',n=260,mat=g['Trawa ozdobna'],plume=g['Kłos trawy']),None); G['trawaoz2']=(ornamental('Trawa_ozdobna_2_LOD0',seed=19,H=.7,n=220,mat=g['Trawa ozdobna']),None)
    for i in range(5): G[f'traw{i}']=(grassclump(f'Kepka_trawy_{i+1}',60+i,g['Trawa'],n=46,R_=.17,w=.0052,h=(.035,.068)),None)
    return G
