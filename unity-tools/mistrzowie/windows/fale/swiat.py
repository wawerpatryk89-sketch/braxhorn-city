import numpy as np,ctypes as C,time
from scipy import ndimage as ni
G=9.81
NX,NZ,DX,Z0=1280,620,.1,-8.
L=NX*DX
FX,FZ,FD,FX0,FZ0=1720,1000,.05,-43.,-5.
f32=np.float32
def P(a): return a.ctypes.data_as(C.POINTER(C.c_float))
def szum(n,okr,ziarno,skok=2):
    """gładki szum okresowy (1D/2D przez FFT), odchylenie 1"""
    r=np.random.default_rng(ziarno).normal(size=n);k=np.sqrt(sum(np.square(m) for m in np.meshgrid(*[np.fft.fftfreq(q,1/q) for q in n],indexing='ij')))
    a=np.fft.ifftn(np.fft.fftn(r)*np.exp(-(k/okr)**2)*(k>0)).real;return (a/a.std()).astype(f32)
def dno_raw(x,z):
    s=szum((NX,),6,3);s2=szum((NX,),9,8);s3=szum((NX,),14,5)
    i=((x/DX)%NX).astype(int)
    zz=z-1.1*s3[i]
    y=np.where(zz<0,-.075*zz,-.050*zz)
    y=np.where(zz<-6,.45+(-zz-6)*.09,y)
    y+=.32*(1+.55*s2[i])*np.exp(-((z-23-2.2*s[i])/4.6)**2)-.14*np.exp(-((z-14-2*s[i])/4)**2)
    return y
X=(np.arange(NX)+.5)*DX; Zs=Z0+(np.arange(NZ)+.5)*DX
bed=dno_raw(X[None,:].repeat(NZ,0),Zs[:,None].repeat(NX,1)).astype(f32)
bed+=(szum((NZ,NX),70,4)*.012*np.clip(Zs/4,0,1)[:,None]).astype(f32)
GLEB=2.35   # od z=47 dno opada łagodnie
bed=np.where(Zs[:,None]>40,bed*(1-np.clip((Zs[:,None]-40)/6,0,1))+np.clip((Zs[:,None]-40)/6,0,1)*(-np.minimum(.05*Zs[:,None],9)),bed).astype(f32)
# fala z otwartego morza: okres, numer wzdłuż brzegu, amplituda, faza
SW=np.array([[7.2,0,.150,0.3],[6.5,1,.165,2.1],[7.8,-1,.165,4.0],[6.2,2,.140,1.2],[5.6,-2,.130,.4],[8.6,0,.080,5.1],[4.8,3,.070,3.3],[4.4,-3,.060,1.9]])
ZT=np.arange(0,1024)*.5   # tablica faz po z
def tablica():
    h=np.minimum(.05*np.maximum(ZT,8),9);T=np.zeros((len(SW),len(ZT),4),f32)
    for m,(Tp,n,a,ph) in enumerate(SW):
        w=2*np.pi/Tp;k=w/np.sqrt(G*h)
        for _ in range(30): k=k-(G*k*np.tanh(k*h)-w*w)/(G*np.tanh(k*h)+G*k*h/np.cosh(np.minimum(k*h,40))**2)
        kx=2*np.pi*n/L;kz=np.sqrt(np.maximum(k*k-kx*kx,1e-4));th=np.concatenate([[0],np.cumsum((kz[1:]+kz[:-1])/2*.5)])
        cg=w/k*.5*(1+2*k*h/np.sinh(np.minimum(2*k*h,60)));A=a*np.sqrt(cg[np.searchsorted(ZT,50)]/cg)
        T[m,:,0]=(th+ph)%(2*np.pi) if 0 else th+ph;T[m,:,1]=A;T[m,:,2]=w;T[m,:,3]=kx
    return T
TAB=tablica();SIG=np.sqrt((SW[:,2]**2).sum()/2);BETA=.55
def otwarte(x,z,t):
    q=np.zeros(np.broadcast(x,z).shape)
    for m in range(len(SW)):
        q=q+np.interp(z,ZT,TAB[m,:,1])*np.cos(np.interp(z,ZT,TAB[m,:,0])+TAB[m,0,2]*t+TAB[m,0,3]*x)
    y=q/SIG;return SIG*(np.exp(BETA*y)-np.exp(BETA*BETA/2))/BETA
def grzbiet(e):
    """0 u stóp fali, 1 na grzbiecie: piana zostaje przy grzbiecie, ściana fali jest czysta"""
    import cv2
    q=np.concatenate([e[:,-20:],e,e[:,:20]],1);k=np.ones((53,1),np.uint8);hi=cv2.GaussianBlur(cv2.dilate(q,k),(0,0),4.);lo=cv2.GaussianBlur(cv2.erode(q,k),(0,0),4.)
    return np.clip((q-lo)/np.maximum(hi-lo,.10),0,1)[:,20:-20].astype(f32)
class Swiat:
    def __init__(s,kr=120000):
        s.l=C.CDLL('./sim.so');s.t=0.;s.klatka=0
        s.l.sim_brk.restype=s.l.sim_mok.restype=C.POINTER(C.c_float)
        s.l.sim_init(NX,NZ,C.c_float(DX),C.c_float(Z0),P(bed),P(np.zeros((NZ,NX),f32)))
        s.jr=int((44-Z0)/DX);z=Zs[s.jr:,None];s.hz=np.sqrt(G/np.maximum(-bed[s.jr:],.3));s.w=None
        n=512;k=np.fft.fftfreq(n,1/n);kx,kz=np.meshgrid(k,k);kk=np.hypot(kx,kz);TL=16.
        def psi(z):
            r=np.random.default_rng(z).normal(size=(n,n));e=np.where(kk>0,np.power(np.maximum(kk,1),-1.33),0)*np.exp(-(kk/150)**2)*(kk>8)
            f=np.fft.fft2(r)*e;a=np.fft.ifft2(f*1j*kz).real;b=-np.fft.ifft2(f*1j*kx).real;q=np.sqrt((a*a+b*b).mean());return a/q,b/q
        a,b=psi(1);s.psi=np.stack([a,b],-1).astype(f32).copy()
        s.l.piana_init(FX,FZ,C.c_float(FD),C.c_float(FX0),C.c_float(FZ0),n,C.c_float(TL),P(s.psi))
        s.l.krople_init(kr);s.kr=np.zeros((kr,8),f32)
        s.wy=np.zeros((NZ,NX,4),f32);s.F=np.zeros((FZ,FX,2),f32);s.D=np.zeros((NZ,NX,4),f32);s.M=np.zeros((NZ,NX,4),f32)
        s.brk=np.ctypeslib.as_array(s.l.sim_brk(),(NZ,NX));s.mok=np.ctypeslib.as_array(s.l.sim_mok(),(NZ,NX))
    def cel(s,t):
        x=X[::8];z=Zs[s.jr:][:,None];e=otwarte(x[None,:],z,t)
        e=np.concatenate([e,e[:,:1]],1);i=(np.arange(NX))/8.;a=i.astype(int);f=(i-a)
        # próbki są co 8 komórek
        e=(e[:,a]*(1-f)+e[:,a+1]*f).astype(f32)
        return np.ascontiguousarray(e),np.ascontiguousarray((-e*s.hz).astype(f32)),np.zeros_like(e)
    def krok(s,dt=1/30.,piana=True,krople=False,podz=5,gest=1.6):
        for q in range(podz):
            d=dt/podz;s.t+=d
            if q%2==0 or q==0:E,W,U=s.cel(s.t);
            s.l.sim_krok(C.c_float(d),s.jr,P(E),P(W),P(U))
        s.l.sim_klatka(C.c_float(dt),P(s.wy));s.klatka+=1;ok=72
        if piana:
            s.l.piana_krok(C.c_float(dt),C.c_float(s.t),int(s.klatka%ok==0),int(s.klatka%ok==ok//2))
        s.nk=s.l.krople_krok(C.c_float(dt),C.c_float(-40),C.c_float(40),C.c_float(gest),P(s.kr)) if krople else 0
        a=(s.klatka%ok)/ok;s.waga=1-abs(2*a-1)   # waga pola 0
    def wez(s):
        s.l.piana_wez(P(s.F),P(s.D));s.l.walec_licz(P(s.M))
        # gładki garb zamiast pionowej ściany: czoło fali ma szerokość, jaką ma prawdziwa woda
        import cv2
        e=s.wy[...,0];q=np.concatenate([e[:,-40:],e,e[:,:40]],1);g=cv2.GaussianBlur(q,(0,0),sigmaX=3.2,sigmaY=4.4)[:,40:-40];g2=cv2.GaussianBlur(q,(0,0),sigmaX=6.,sigmaY=13.)[:,40:-40]
        w=np.clip((s.wy[...,3]-.06)/.34,0,1);w=w*w*(3-2*w);g=g+.45*(g-g2)
        s.wy[...,0]=e+(np.maximum(g,bed)-e)*w;s.M[...,2]=s.wy[...,0];s.M[...,0]=grzbiet(s.wy[...,0]);mokro=cv2.GaussianBlur(s.M[...,1].copy(),(0,0),5.);s.M[...,1]=np.clip(mokro*1.15,0,1)
