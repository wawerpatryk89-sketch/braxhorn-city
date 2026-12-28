from wy import *
import pickle
from scipy.spatial import cKDTree
rng=np.random.default_rng(281226); Hn=np.load('/tmp/Hn2.npy'); BIEGI=pickle.load(open('/tmp/biegi.pkl','rb'))
# skala obok: gdzie jest lita skala, slupka nie ma
K=[]
for f in('kolizje_klify','kolizje_skany_na_klifach','kolizje_skaly_wodospadow'):
    for nm,m,v,t in glb(U+'Kolizje/'+f+'.glb'):
        a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; 
        for u in(.0,.25,.5,.75):
            for w in(.0,.25,.5,.75):
                if u+w<=1: K.append(a*(1-u-w)+b*u+c*w)
K=np.concatenate(K); SP=np.concatenate([[e[0] for e in o] for o in BIEGI.values()]); TT=cKDTree(SP[:,[0,2]]); s=TT.query(K[:,[0,2]])[0]<3; K=K[s]; TK=cKDTree(K); print('punktow skal przy schodach',len(K))
def szum(p,f,s):
    q=p*f+s; i=np.floor(q).astype(int); u=q-i; u=u*u*(3-2*u); r=0
    for a in(0,1):
        for b in(0,1):
            for c in(0,1):
                h=(i[:,0]+a)*73856093^(i[:,1]+b)*19349663^(i[:,2]+c)*83492791; h=((h^(h>>13))*1274126177)&0x7fffffff; r=r+(h/0x7fffffff)*np.where(a,u[:,0],1-u[:,0])*np.where(b,u[:,1],1-u[:,1])*np.where(c,u[:,2],1-u[:,2])
    return r*2-1
def siatka_pudla(nx,ny,nz):
    # powierzchnia szescianu: indeksy wezlow, sklejone krawedzie
    ax=[np.arange(k) for k in(nx,ny,nz)]; W={}; T=[]; P=[]
    def id(i,j,k):
        if (i,j,k) not in W: W[(i,j,k)]=len(P); P.append((i,j,k))
        return W[(i,j,k)]
    def sc(f,na,nb,od):
        for a in range(na-1):
            for b in range(nb-1):
                q=[id(*f(a,b)),id(*f(a+1,b)),id(*f(a+1,b+1)),id(*f(a,b+1))]; q=q[::-1] if od else q; T.extend([[q[0],q[1],q[2]],[q[0],q[2],q[3]]])
    sc(lambda a,b:(a,ny-1,b),nx,nz,True); sc(lambda a,b:(a,b,0),nx,ny,True); sc(lambda a,b:(a,b,nz-1),nx,ny,False); sc(lambda a,b:(0,a,b),ny,nz,True); sc(lambda a,b:(nx-1,a,b),ny,nz,False)
    return np.array(P),np.array(T)
def na_zew(G):      # kazdy trojkat patrzy na zewnatrz
    P,T=G; c=(P.max(0))/2; a,b,d=(P[T[:,i]]-c for i in range(3)); z=(np.cross(b-a,d-a)*(a+b+d)).sum(1)<0; T=T.copy(); T[z]=T[z][:,::-1]; return P,T
G1=na_zew(siatka_pudla(7,4,5)); G2=na_zew(siatka_pudla(3,3,3))
def os_(h,r,n): 
    return np.array([-h,h]) if n==2 else np.concatenate([[-h],np.linspace(-(h-r),h-r,n-2),[h]])
def plyta(c,kx,sx,sz,y,dol,dok,ziar):
    """kamienna plyta: srodek gory c, kierunek szerokosci kx (xz), polowki sx, sz"""
    P,T=G1 if dok else G2; r=.05; hy=(y-dol)/2; X=[os_(sx,r,P[:,0].max()+1),os_(hy,r,P[:,1].max()+1),os_(sz,r,P[:,2].max()+1)]; p=np.stack([X[i][P[:,i]] for i in range(3)],1); h=np.array([sx,hy,sz]); q=np.clip(p,-(h-r),h-r); n=p-q; l=np.linalg.norm(n,axis=1,keepdims=True); n=n/np.maximum(l,1e-9); p=q+n*r
    kz=np.array([-kx[1],kx[0]]); 
    # nieregularny obrys: rogi przesuniete, boki falujace
    ob=ziar.uniform(-1,1,(2,2,2))*[.05,.045]; u=(p[:,0]/sx+1)/2; w=(p[:,2]/sz+1)/2
    for i in(0,1):
        for k in(0,1): f=(u if i else 1-u)*(w if k else 1-w); p[:,0]+=ob[i,k,0]*f; p[:,2]+=ob[i,k,1]*f
    nach=ziar.uniform(-.012,.012,2); 
    W=np.stack([c[0]+p[:,0]*kx[0]+p[:,2]*kz[0],(y+dol)/2+p[:,1]+(p[:,0]*nach[0]/sx+p[:,2]*nach[1]/sz)*(p[:,1]>0),c[2]+p[:,0]*kx[1]+p[:,2]*kz[1]],1); N3=np.stack([n[:,0]*kx[0]+n[:,2]*kz[0],n[:,1],n[:,0]*kx[1]+n[:,2]*kz[1]],1)
    bok=np.sqrt(np.maximum(0,1-n[:,1]**2)); am=.012+.030*bok; W=W+N3*((szum(W,3.1,11.3)*.65+szum(W,8.3,3.7)*.35)*am)[:,None]
    o=(W-W.mean(0)); T=T if (np.cross(o[T[:,0]],o[T[:,1]])*o[T[:,2]]).sum()>0 else T[:,::-1]
    return W,T
def normalne(v,t):
    n=np.zeros_like(v); f=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); 
    for i in range(3): np.add.at(n,t[:,i],f)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)
class Si:
    def __init__(s): s.v=[];s.t=[];s.n=[];s.u=[];s.k=0
    def dodaj(s,v,t,n=None,u=None):
        s.v.append(v); s.t.append(t+s.k); s.n.append(normalne(v,t) if n is None else n); s.u.append(v[:,[0,2]]*.5 if u is None else u); s.k+=len(v)
    def m(s): return np.concatenate(s.v),np.concatenate(s.n),np.concatenate(s.u),np.concatenate(s.t)
def rura(pu,ro,kol,skok,sp,profil=False):
    pu=np.asarray(pu); k=np.gradient(pu,axis=0); k/=np.linalg.norm(k,axis=1,keepdims=True); up=np.array([0,1.,0]); V=[];N_=[];Uv=[]; dl=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pu,axis=0),axis=1))]
    for i,p in enumerate(pu):
        bo=np.cross(up,k[i]); 
        if np.linalg.norm(bo)<1e-3: bo=np.cross([1.,0,0],k[i])
        bo/=np.linalg.norm(bo); up=np.cross(k[i],bo); 
        for j in range(kol+1):
            a=2*np.pi*j/kol; q=bo*np.cos(a)+up*np.sin(a); rr=ro if np.isscalar(ro) else ro[i]; V.append(p+q*rr); N_.append(q); Uv.append((j/kol,dl[i]/skok+sp))
    T=[]; w=kol+1
    for i in range(1,len(pu)):
        for j in range(kol): A=(i-1)*w+j;B=A+1;C=A+w;D=C+1; T+= [[A,B,C],[B,D,C]]
    V=np.array(V);T=np.array(T);N_=np.array(N_); f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); T=T if (f*N_[T[:,0]]).sum()>0 else T[:,::-1]
    return V,T,N_,np.array(Uv)
WE=[]; raport=[]   # (nazwa, [(mat,v,n,u,t)], srodek)
def zapisz_czesc(nz,cz):
    c=np.concatenate([x[1] for x in cz]).mean(0).round(1); WE.append((nz,[(m,v-c,n,u,t) for m,v,n,u,t in cz],c))
nr=0
for nm,o in BIEGI.items():
    P=[list(e[0])+[e[1][0],e[1][1],e[2]] for e in o]; R=[P[0]]
    for q in P[1:]:      # brakujacy kawalek (spocznik): dolozone plyty
        a=R[-1]; L=np.hypot(q[0]-a[0],q[2]-a[2]); m=int(np.ceil(L/.5)) if L>.8 else 1
        for i in range(1,m): f=i/m; R.append([a[j]+(q[j]-a[j])*f for j in range(3)]+a[3:])
        R.append(q)
    P=np.array(R); hw=max(.98,np.median(P[:,5])+.10); C=P[:,:3].copy(); 
    if 'szlak' not in nm: C[:,1]+=.03
    kier=np.gradient(C,axis=0); kier[:,1]=0; kier/=np.linalg.norm(kier,axis=1,keepdims=True); 
    for i in range(2,len(C)-2): pass
    kg=np.array([kier[max(0,i-1):i+2].mean(0) for i in range(len(C))]); kg/=np.linalg.norm(kg,axis=1,keepdims=True)
    blisko=[];dal=[]; dlb=np.r_[0,np.cumsum(np.hypot(*np.diff(C,axis=0)[:,[0,2]].T))]
    for i in range(len(C)):
        g0=np.hypot(*(C[min(i+1,len(C)-1)]-C[max(i-1,0)])[[0,2]])/(2 if 0<i<len(C)-1 else 1); gl=g0/2+.085; kx=np.array([kg[i][2],-kg[i][0]]); c=C[i]+kg[i]*.045; W=hw+rng.uniform(-.06,.10); ile=rng.choice([1,2,3],p=[.22,.53,.25]); 
        zie=min(float(g(Hn,*(c[[0,2]]+kx*s*W+kg[i][[0,2]]*e*gl))) for s in(-1,0,1) for e in(-1,1)); dol=min(C[i,1]-.42,zie-.22); dol=max(dol,C[i,1]-7.)
        gr=np.sort(rng.uniform(.25,.75,ile-1)) if ile<3 else np.array([rng.uniform(.27,.4),rng.uniform(.6,.74)]); gr=np.r_[0,gr,1]
        for a in range(ile):
            x0,x1=-W+2*W*gr[a],-W+2*W*gr[a+1]; sx=(x1-x0)/2-.009; xs=(x0+x1)/2; y=C[i,1]+rng.uniform(-.012,.012); cc=np.array([c[0]+kx[0]*xs,0,c[2]+kx[1]*xs])+kg[i]*rng.uniform(-.02,.02); s0=rng.integers(1<<30)
            blisko.append((i,*plyta(cc,kx,sx,gl,y,dol,True,np.random.default_rng(s0)))); 
        dal.append((i,*plyta(np.array([c[0],0,c[2]]),kx,W,gl,C[i,1],dol,False,np.random.default_rng(i))))
    # porecze
    sl=[];li0=[];li1=[]; pominiete=0; ns=0
    for bok in(-1,1):
        kr=np.stack([C[:,0]+kg[:,2]*bok*(hw+.16),C[:,1],C[:,2]-kg[:,0]*bok*(hw+.16)],1); dd=np.r_[0,np.cumsum(np.linalg.norm(np.diff(kr,axis=0),axis=1))]; n=max(1,int(round(dd[-1]/1.7))); pop=None
        for i in range(n+1):
            s=dd[-1]*i/n; p=np.array([np.interp(s,dd,kr[:,q]) for q in range(3)]); od=TK.query(p+[0,.7,0])[0] if len(K) else 9
            if od<.30: pominiete+=1; pop=None; continue
            zi=float(g(Hn,p[0],p[2])); lo=rng.random(4); dol=min(zi,p[1])-.35; go=p[1]+1.0+.06*lo[0]; 
            if go-dol>4: dol=p[1]-.6
            pr=np.array([(lo[1]-.5)*.07,0,(lo[2]-.5)*.07]); ro=.056+.014*lo[3]; H=go-dol; A=np.array([p[0],dol,p[2]]); B=np.array([p[0],go,p[2]])+pr; f=np.array([0,.45,1-.05/H,1-.012/H,1.]); pu=A+(B-A)*f[:,None]; v,t,n_,u=rura(pu,ro*np.array([1.1,1.,.95,.80,.35]),9,1.25,lo[0]); u[:,0]*=.45; n_[-20:]=n_[-20:]*.4+[0,.9,0]; n_/=np.linalg.norm(n_,axis=1,keepdims=True); sl.append((s/dd[-1],v,t,n_,u)); ns+=1
            e=A+(B-A)*(1-.13/H); a=np.linspace(0,2*np.pi*2.4,34); he=e+np.stack([np.cos(a)*(ro+.018),np.linspace(-.05,.05,34),np.sin(a)*(ro+.018)],1); li0.append((s/dd[-1],*rura(he,.021,6,.15,0)))
            if pop is not None:
                L=np.linalg.norm(e-pop); zw=np.clip(.075*L,.05,.22)*(.8+.45*lo[1]); f=np.linspace(0,1,15); os_l=pop+(e-pop)*f[:,None]; os_l[:,1]-=zw*4*f*(1-f); li0.append((s/dd[-1],*rura(os_l,.024,8,.15,0))); f=np.linspace(0,1,6); os_l=pop+(e-pop)*f[:,None]; os_l[:,1]-=zw*4*f*(1-f); li1.append((s/dd[-1],*rura(os_l,.024,4,.15,0)))
            pop=e
    # kawalki po ok. 9 m drogi
    ka=max(1,int(round(dlb[-1]/9))); 
    for k in range(ka):
        a,b=k/ka,(k+1)/ka+(1e-6 if k==ka-1 else 0); ws=[i for i in range(len(C)) if a<=dlb[i]/dlb[-1]<b]; 
        if not ws: continue
        z0=Si();z1=Si();s0=Si();r0=Si();r1=Si()
        for i,v,t in blisko: 
            if ws[0]<=i<=ws[-1]: z0.dodaj(v,t)
        for i,v,t in dal:
            if ws[0]<=i<=ws[-1]: z1.dodaj(v,t)
        for Z_,L_ in((s0,sl),(r0,li0),(r1,li1)):
            for f,v,t,n_,u in L_:
                if a<=f<b: Z_.dodaj(v,t,n_,u)
        c0=[('schody_kamien',*z0.m())]; c1=[('schody_kamien',*z1.m())]
        if s0.k: c0.append(('porecz_drewno',*s0.m())); c1.append(('porecz_drewno',*s0.m()))
        if r0.k: c0.append(('porecz_lina',*r0.m()))
        if r1.k: c1.append(('porecz_lina',*r1.m()))
        zapisz_czesc('ks_%03d_LOD0'%nr,c0); c=WE[-1][2]; WE.append(('ks_%03d_LOD1'%nr,[(m,v-c,n_,u,t) for m,v,n_,u,t in c1],c)); nr+=1
    # rampa do chodzenia: gladka, od ziemi pod pierwszym stopniem do ostatniego
    A=C[0]-kg[0]*.42; A[1]=min(C[0,1]-.12,float(g(Hn,A[0],A[2]))-.05); B=C[-1]+kg[-1]*.45; B[1]=C[-1,1]-.02; Cw=np.stack([np.convolve(np.pad(C[:,q],3,mode='reflect',reflect_type='odd'),[.08,.14,.18,.20,.18,.14,.08],'valid') for q in range(3)],1); Rr=np.vstack([A,Cw,B]); kk=np.vstack([kg[0],kg,kg[-1]]); L_=np.stack([Rr[:,0]+kk[:,2]*hw,Rr[:,1],Rr[:,2]-kk[:,0]*hw],1); P_=np.stack([Rr[:,0]-kk[:,2]*hw,Rr[:,1],Rr[:,2]+kk[:,0]*hw],1); n=len(Rr); V=np.concatenate([L_,P_,L_-[0,1.2,0],P_-[0,1.2,0]]); T=[]
    for i in range(n-1):
        a,b,c_,d_=i,i+1,n+i,n+i+1; q=[[a,b,c_],[b,d_,c_],[2*n+a,2*n+b,a],[2*n+b,b,a],[c_,d_,2*n+c_],[d_,2*n+d_,2*n+c_]]; T+=q
    T+=[[0,n,2*n],[n,3*n,2*n],[n-1,3*n-1,2*n-1],[2*n-1,3*n-1,4*n-1]]; T=np.array(T); f=np.cross(V[T[0,1]]-V[T[0,0]],V[T[0,2]]-V[T[0,0]]); 
    if f[1]<0: T=T[:,::-1]
    zapisz_czesc('KOL_kamienne_'+nm,[('kolizja',V,normalne(V,T),V[:,[0,2]],T)])
    raport.append((nm,len(C),ns,pominiete))
# podpory, ktore wisialy w powietrzu, dochodza do skaly
SL=pickle.load(open('/tmp/slupy.pkl','rb')); gr_={}
for x,y0,z,gr,a,nz in SL: gr_.setdefault((nz,round(z/12)),[]).append((x,y0,z,gr,a))
for kl,li in gr_.items():
    q=Si()
    for x,y0,z,gr,a in li:
        g2=G2[0].astype(float)-1; v=g2*[a/2*1.06,(y0+.35-gr+.5)/2,a/2*1.06]+[x,(y0+.35+gr-.5)/2,z]; t=G2[1]; H_=y0+.35-gr+.5
        # osobne wierzcholki na scianach, zeby krawedzie byly ostre, a slaj biegl w gore
        vv=v[t].reshape(-1,3); tt=np.arange(len(vv)).reshape(-1,3); n=np.repeat(np.cross(vv[tt[:,1]]-vv[tt[:,0]],vv[tt[:,2]]-vv[tt[:,0]]),3,0); n/=np.linalg.norm(n,axis=1,keepdims=True); u=np.stack([np.where(abs(n[:,0])>.5,vv[:,2],vv[:,0])*1.1,vv[:,1]*.5],1); q.dodaj(vv,tt,n,u)
    zapisz_czesc('ks_%03d_LOD0'%nr,[('podpora_szare',*q.m())]); c=WE[-1][2]; WE.append(('ks_%03d_LOD1'%nr,WE[-1][1],c)); nr+=1
print('kawalkow',nr,'stopni',sum(r[1] for r in raport),'slupkow',sum(r[2] for r in raport),'pominietych przy skale',sum(r[3] for r in raport)); print('trojkatow LOD0 %d LOD1 %d'%tuple(sum(len(t) for n,cz,c in WE if n.endswith(l) for *_,t in cz) for l in('LOD0','LOD1')))
def zapisz_glb(p,WE):
    mats=sorted({m for _,cz,_ in WE for m,*_ in cz}); bufs=[];bv=[];ac=[];me=[];no=[]; of=0
    def dod(a,ct,ty,mm=False):
        nonlocal of
        b=a.tobytes(); b+=b'\0'*(-len(b)%4); bv.append({'buffer':0,'byteOffset':of,'byteLength':len(b)}); d={'bufferView':len(bv)-1,'componentType':ct,'count':len(a),'type':ty}; 
        if mm: d['min']=a.min(0).tolist(); d['max']=a.max(0).tolist()
        ac.append(d); bufs.append(b); of+=len(b); return len(ac)-1
    for nz,cz,c in WE:
        pr=[]
        for m,v,n,u,t in cz:
            v=v.astype('<f4').copy(); n=n.astype('<f4').copy(); v[:,0]*=-1; n[:,0]*=-1; t=t[:,::-1].astype('<u4'); pr.append({'attributes':{'POSITION':dod(v,5126,'VEC3',True),'NORMAL':dod(n,5126,'VEC3'),'TEXCOORD_0':dod(u.astype('<f4'),5126,'VEC2')},'indices':dod(t.reshape(-1),5125,'SCALAR'),'material':mats.index(m)})
        me.append({'name':nz,'primitives':pr}); no.append({'name':nz,'mesh':len(me)-1,'translation':[-float(c[0]),float(c[1]),float(c[2])]})
    j={'asset':{'version':'2.0','generator':'braxhorn'},'scene':0,'scenes':[{'nodes':list(range(len(no)))}],'nodes':no,'meshes':me,'materials':[{'name':m,'pbrMetallicRoughness':{'baseColorFactor':[.5,.5,.5,1],'metallicFactor':0,'roughnessFactor':.9}} for m in mats],'accessors':ac,'bufferViews':bv,'buffers':[{'byteLength':of}]}
    js=json.dumps(j).encode(); js+=b' '*(-len(js)%4); bb=b''.join(bufs); open(p,'wb').write(struct.pack('<III',0x46546C67,2,20+len(js)+8+len(bb))+struct.pack('<II',len(js),0x4E4F534A)+js+struct.pack('<II',len(bb),0x004E4942)+bb); print(p,(20+len(js)+8+len(bb))//1048576,'MB')
WE=sorted(WE,key=lambda w:w[0].startswith("KOL")); cz=len(WE)//3; [zapisz_glb("/tmp/schody_kamienne_%d.glb"%(i+1),WE_) for i,WE_ in enumerate((WE[:cz//2*2],WE[cz//2*2:2*cz],WE[2*cz:]))]; zapisz_glb("/tmp/schody_kamienne.glb",WE)
# kierunek trojkatow: gora plyty ma patrzec w gore
for nz,cz,c in WE[:1]+[w for w in WE if w[0].startswith('KOL')][:1]:
    m,v,n,u,t=cz[0]; f=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); print(nz,'normalne w gore',(f[:,1]>1e-6).sum(),'w dol',(f[:,1]<-1e-6).sum(), 'n.y sr',n[:,1].mean().round(2))
