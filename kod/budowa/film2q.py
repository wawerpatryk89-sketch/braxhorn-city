# odtworzony ruch z filmu -> 52 kości w świecie, względem pozy T (lewa ręka +x, przód +z)
import sys; sys.path[:0]=['/home/claude/nagr/py','/home/claude/brax/py','/home/claude/work']
import numpy as np,pickle; from scipy.ndimage import gaussian_filter1d as gf; import cialo as C; from cialo import qm,qi,rot,zm,probki,I,K
def n_(v): return v/np.maximum(1e-9,np.linalg.norm(v,axis=-1,keepdims=True))
def rama(d0,o0,d,o): # obrót: kierunek d0->d, oś o0->o
    d,o=n_(d),None if o is None else o; o=n_(o-d*(o*d).sum(-1,keepdims=True)); k=np.cross(d,o); A=np.stack([np.broadcast_to(x,d.shape) for x in(d0,o0,np.cross(d0,o0))],-1); B=np.stack([d,o,k],-1); return zm(B@np.swapaxes(A,-1,-2))
def os_zaw(a,f,zap,mn=.20): # oś zawiasu z kierunków dwóch kości; przy prostej kończynie trzyma oś zapasową
    x=np.cross(n_(a),n_(f)); s=np.linalg.norm(x,axis=-1,keepdims=True); w=np.clip((s-mn*.4)/(mn*.6),0,1); w=w*w*(3-2*w); z=np.broadcast_to(zap,x.shape); z=n_(z-n_(a)*(z*n_(a)).sum(-1,keepdims=True)); return n_(gf(n_(x)*w+z*(1-w),2,axis=0))
def half(q): q=np.where(q[...,3:]<0,-q,q); r=q+np.array([0,0,0,1.]); return n_(r)
def skret(q,ax): # część obrotu wokół osi ax
    p=(q[...,:3]*ax).sum(-1); t=np.concatenate([ax*p[:,None],q[...,3:]],-1); return n_(t)
def zamien(plik,piona,a,b,nach=True,ziemia=True,lezy=False,sm=1.2,nogi=None):
    z=pickle.load(open(plik,'rb')); M=z['M'].copy(); N=z['N']; f=z['f']; i=N.index; c,s=np.cos(piona),np.sin(piona); y,zz=M[...,1].copy(),M[...,2].copy(); M[...,1]=c*y-s*zz; M[...,2]=s*y+c*zz; wz=z['wz']
    M=gf(M,sm,axis=0); i0,i1=int(round(a*f)),min(len(M),int(round(b*f))+1)
    if nogi: M=nogi(M,i)
    P=lambda k:M[:,i(k)]; mid=lambda k:P(k)*[0,1,1]; n=len(M); q=np.zeros((n,52,4)); q[...,3]=1
    # tułów: miednica i klatka razem (plecy proste, jak u ćwiczącego)
    up=n_(mid('S')-mid('H')); lat=np.tile([1.,0,0],(n,1)); T=rama(np.array([0,1.,0]),np.array([1.,0,0]),up,lat)
    if lezy: up=np.broadcast_to(n_(np.median(up,0)),up.shape); T=rama(np.array([0,1.,0]),np.array([1.,0,0]),up,lat)
    for k in('Hips','Spine','Spine1','Spine2','LeftShoulder','RightShoulder'): q[:,I[k]]=T
    # głowa: kąt nos-uszy z obrazu, szyja w połowie
    bl=z['glowa']; kt=z['kat']; kb=gf(bl,2,axis=0); ka=kt[kb.argmin(1)]+piona*0; tu=np.arctan2(up[:,2],up[:,1]) # pochylenie tułowia
    ka=ka-piona; g=-(ka+.10)  # obrót wokół x: nos w dół = plus
    g=np.unwrap(g); g=gf(np.median(np.stack([np.roll(g,k) for k in range(-3,4)]),0),3)
    d=(g-tu+np.pi)%(2*np.pi)-np.pi; d=np.clip(d,-.75,.75); d=d*0+np.median(d) if lezy else d; qx=lambda a:np.stack([np.sin(a/2),0*a,0*a,np.cos(a/2)],-1); q[:,I['Head']]=qx(tu+d); q[:,I['Neck']]=qx(tu+d*.5)
    # ręka lewa
    a1,f1=P('E')-P('S'),P('W')-P('E'); ho=os_zaw(a1,f1,rot(T,np.array([0,-1.,0])) if nach else rot(T,np.array([0,-1.,0]))); qa=rama(np.array([1.,0,0]),np.array([0,-1.,0]),a1,ho); qf=rama(np.array([1.,0,0]),np.array([0,-1.,0]),f1,ho)
    # dłoń: nachwyt, kciuki do środka; kierunek śródręcza z punktu palca wskazującego
    F=P('I')-P('W'); F=n_(F*[0,1,1]+n_(f1)*[0,1,1]*.02); kc=np.tile([-1.,0,0],(n,1)) if nach else np.tile([1.,0,0],(n,1)); Nn=np.cross(F,kc); qh=rama(np.array([1.,0,0]),np.array([0,-1.,0]),F,Nn)
    rel=qm(qi(qf),qh); tw=skret(C.ciag(rel),np.array([1.,0,0])); tw=C.ciag(tw); an=2*np.unwrap(np.arctan2(tw[:,0],tw[:,3])); an=an-2*np.pi*np.round(an.mean()/2/np.pi); qf=qm(qf,np.stack([np.sin(an*.25),0*an,0*an,np.cos(an*.25)],-1)) # pół skrętu w przedramieniu
    L={'LeftArm':qa,'LeftForeArm':qf,'LeftHand':qh}
    # noga lewa
    t1,s1=P('K')-P('H'),P('A')-P('K'); hk=os_zaw(t1,s1,np.array([1.,0,0]),.3); L['LeftUpLeg']=rama(np.array([0,-1.,0]),np.array([1.,0,0]),t1,hk); L['LeftLeg']=rama(np.array([0,-1.,0]),np.array([1.,0,0]),s1,hk)
    st=P('T')-P('P'); st=gf(st,2,axis=0); px=np.cross(np.array([0,1.,0]),st*[1,0,1]+[0,0,1e-4]); L['LeftFoot']=rama(np.array([0,0,1.]),np.array([1.,0,0]),st,px); L['LeftToeBase']=L['LeftFoot']
    mr=np.array([1,-1,-1,1.])
    for k,v in L.items(): q[:,I[k]]=v; q[:,I['Right'+k[4:]]]=v*mr
    for s_,k in((22,'LeftHand'),(37,'RightHand')):
        for m in range(15): q[:,s_+m]=q[:,I[k]]
    H=mid('H'); st_=(.245+.246+.039)*wz; gr=M[:,[i('P'),i('T')],1].min()-(0 if ziemia is True else ziemia); h=np.stack([0*H[:,1],(H[:,1]-gr)/st_,(H[:,2]-H[i0:i1,2].mean())/st_],1)
    q,h=q[i0:i1],h[i0:i1]; T_=(len(q)-1)/f; m=int(round(T_*30))+1; return probki(C.ciag(q),m,True),probki(h,m),T_
def nogi_zwis(npz): # film od tyłu: głębokość nóg jest dwuznaczna; kolano zgina się tylko do tyłu, rozstaw kolan i kostek zmierzony na obrazie względem bioder
    d=np.load(npz); A,v=d['A'],d['v']; od_=lambda a,b:np.linalg.norm(A[:,a]-A[:,b],axis=1); ok=(v[:,26]>.7)&(v[:,24]>.9); rk,ra=np.nanmedian((od_(25,26)/od_(23,24))[ok]),np.nanmedian((od_(27,28)/od_(23,24))[ok]); print('   rozstaw kolan i kostek względem bioder',rk.round(2),ra.round(2))
    def f(M,i):
        M=M.copy(); H,K0,A0=M[:,i('H')].copy(),M[:,i('K')].copy(),M[:,i('A')].copy(); l1=np.median(np.linalg.norm(K0-H,axis=1)); l2=np.median(np.linalg.norm(A0-K0,axis=1)); vy=gf(K0[:,1]-H[:,1],2); wy=gf(A0[:,1]-K0[:,1],2); hx=np.median(H[:,0])
        dx=hx*rk-H[:,0]; z=np.sqrt(np.maximum(.0025,l1*l1-dx**2-vy**2)); K=H+np.stack([dx,vy,z],-1); dx2=hx*ra-hx*rk+0*dx; z2=np.sqrt(np.maximum(.0025,l2*l2-dx2**2-wy**2)); An=K+np.stack([dx2,wy,-z2],-1)
        K=H+n_(K-H)*l1; An=K+n_(An-K)*l2; s0,s1=n_(A0-K0),n_(An-K)
        for k in('P','T'):
            w=M[:,i(k)]-A0; ax=np.cross(s0,s1); c=(s0*s1).sum(-1); q=n_(np.concatenate([ax,(1+c)[:,None]],-1)); M[:,i(k)]=An+rot(q,w)
        M[:,i('K')]=K; M[:,i('A')]=An; print('   kolano zgięte o',np.degrees(np.arccos(np.clip((n_(K-H)*s1).sum(-1),-1,1))).round(0)[::8]); return M
    return f
def obr_(M0,th): c,s=np.cos(th),np.sin(th); M=M0.copy(); M[...,1]=c*M0[...,1]-s*M0[...,2]; M[...,2]=s*M0[...,1]+c*M0[...,2]; return M
def srodek(M,i,mb): # środek ciężkości człowieka ze sztangą (części ciała wg de Levy) względem środka stóp, w przód
    P=lambda k:M[:,i(k),2]; H,S,E,W,Kk,A=[P(k) for k in 'HSEWKA']; c=.50*(H*.55+S*.45)+.08*(S+(S-H)*.35)+2*(.027*(S+E)/2+.022*(E+W)/2+.10*(H*.57+Kk*.43)+.0465*(Kk*.57+A*.43)+.0145*A); return ((c*75+W*mb)/(75+mb)-(P('P')+P('T'))/2).mean()
def nogi_z(plik,piona): # nóg nie widać w kadrze: ten sam człowiek stoi prosto ze sztangą w innym filmie, stamtąd są nogi
    z=pickle.load(open(plik,'rb')); M=obr_(z['M'],piona); i=z['N'].index; w=M[:,i('S'),1]-M[:,i('H'),1]; t=w>np.quantile(w,.8); D={k:np.median(M[t][:,i(k)]-M[t][:,i('H')],0) for k in 'KAPT'}
    def f(M,i):
        M=M.copy()
        for k,d in D.items(): M[:,i(k)]=M[:,i('H')]+d
        return M
    return f
def pion_z_rownowagi(plik,nogi,mb):
    z=pickle.load(open(plik,'rb')); i=z['N'].index; a,b=-.1,.5
    for _ in range(40):
        m=(a+b)/2
        if srodek(nogi(obr_(z['M'],m),i),i,mb)<0: a=m
        else: b=m
    M=nogi(obr_(z['M'],m),i); u=M[:,i('S')]-M[:,i('H')]; print('   pion z równowagi',np.degrees(m).round(1),'tułów pochylony o',np.degrees(np.arctan2(u[:,2],u[:,1])).round(0)[::12]); return m
def petla(x,ok=.35): # sklejenie końca z początkiem: najbliższe pozy + krótkie przejście
    q,h,T=x; n=len(q); J=[0,1,2,3,7,8,9,10,11,12]; best=(9,0,n-1)
    k=max(4,int(ok*30))
    for a in range(0,max(1,n//3)):
        for b in range(a+40,n-k):
            e=(1-np.abs((q[a,J]*q[b,J]).sum(-1))).sum()+2*np.linalg.norm(h[a]-h[b]); va=(1-np.abs((q[a+2,J]*q[b+2,J]).sum(-1))).sum()
            if e+va<best[0]: best=(e+va,a,b)
    _,a,b=best; qq=q[a:b+1].copy(); hh=h[a:b+1].copy()
    for j in range(k): # początek miesza się z tym, co było po końcu
        u=(j+1)/(k+1); u=u*u*(3-2*u); qq[j]=C.slerp(q[b+j],q[a+j],u) if b+j<n else qq[j]; hh[j]=h[b+j]*(1-u)+h[a+j]*u if b+j<n else hh[j]
    qq[-1]=qq[0]*np.sign((qq[0]*qq[-1]).sum(-1,keepdims=True)+1e-12) if b<n else qq[-1]; hh[-1]=hh[0]; print('   pętla',round(a/30,2),round(b/30,2),'koszt',round(best[0],3)); return qq,hh,(len(qq)-1)/30
