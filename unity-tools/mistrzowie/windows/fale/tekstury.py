import numpy as np,os
from scipy import ndimage as ni, fft as sf
f32=np.float32
def fbm(n,lo,hi,sp,z):
    r=np.random.default_rng(z).normal(size=(n,n)).astype(f32);k=np.fft.fftfreq(n,1/n);ky=k[:,None];kx=np.fft.rfftfreq(n,1/n)[None,:];kk=np.hypot(kx,ky)
    e=np.where(kk>0,np.maximum(kk,1e-3)**sp,0)*np.exp(-(kk/hi)**2)*(1-np.exp(-(kk/lo)**2));a=sf.irfft2(sf.rfft2(r,workers=2)*e,workers=2);return (a/a.std()).astype(f32)
def rowno(a):
    i=np.argsort(a,axis=None);o=np.empty(a.size,f32);o[i]=np.linspace(0,1,a.size,dtype=f32);return o.reshape(a.shape)
def piana(n=2048,m=4.0,z=1):
    """próg piany: małe wartości = nitki, które zostają najdłużej; okrągłe dziury upakowane od dużych do najmniejszych"""
    rg=np.random.default_rng(z);q=n//2;T=np.zeros((n,n),f32);zaj=np.zeros((q,q),bool)
    a,b=fbm(n,2,30,-2.2,11)*.085*n/m,fbm(n,2,30,-2.2,12)*.085*n/m;a+=fbm(n,20,200,-2.,13)*.011*n/m;b+=fbm(n,20,200,-2.,14)*.011*n/m
    for R,gor in ((.30,26),(.22,60),(.16,130),(.115,260),(.08,600),(.057,1300),(.04,2600),(.028,5000),(.019,9000),(.013,14000)):
        r=R*q/m;pad=int(r*1.3)+2
        d=ni.distance_transform_edt(~np.pad(zaj,pad,mode='wrap'))[pad:-pad,pad:-pad] if zaj.any() else np.full((q,q),1e9)
        k=np.argwhere(d>r*.90);
        if len(k)==0:continue
        k=k[rg.permutation(len(k))[:gor*14]];blok=np.zeros((q,q),bool);ile=0;w=int(r*1.75)+1;yy,xx=np.mgrid[-w:w+1,-w:w+1];kolo=yy*yy+xx*xx<(r*1.75)**2
        for y,x in k:
            if blok[y,x]:continue
            I=np.ix_((np.arange(y-w,y+w+1))%q,(np.arange(x-w,x+w+1))%q);blok[I]|=kolo;ile+=1
            rr=r*(.80+.28*rg.random());K=rr*2;w2=int(K)+2;cx,cy=2*x+rg.random(),2*y+rg.random();ix,iy=int(cx),int(cy)
            ax=np.arange(ix-w2,ix+w2+1);ay=np.arange(iy-w2,iy+w2+1);dd=((ax-cx)[None,:]**2+(ay-cy)[:,None]**2)/(K*K)
            sila=np.clip(.30+.62*(R/.30)**.33+.22*(rg.random()-.5),0,1);v=sila*np.clip(1-dd,0,1)**.55;J=np.ix_(ay%n,ax%n);T[J]=np.maximum(T[J],v)
            Z=np.ix_((np.arange(y-w,y+w+1))%q,(np.arange(x-w,x+w+1))%q);zaj[Z]|=yy*yy+xx*xx<rr*rr
            if ile>=gor:break
    y,x=np.mgrid[0:n,0:n].astype(f32);T=ni.map_coordinates(T,[y+a,x+b],order=1,mode='grid-wrap')
    T=T+.115*fbm(n,2,14,-2.2,15)+.045*fbm(n,60,420,-2.,16)
    return rowno(T)
def szumy(n=512):
    b=fbm(n,2,90,-2.3,21);k=1-np.abs(fbm(n,5,80,-2.2,22));k=k-k.mean();k/=k.std()
    return np.stack([b,fbm(n,4,60,-2.1,23),k,fbm(n,30,250,-1.8,24)],-1).astype(f32)
def klebki(n=1024):
    """puszysta powierzchnia grubej piany: kule w wielu skalach (wysokość)"""
    rg=np.random.default_rng(5);H=np.zeros((n,n),f32)
    for R,ile,s in ((.075,260,1.),(.04,900,.55),(.02,3600,.3),(.010,13000,.16)):
        U=np.zeros((n,n),f32);r0=R*n
        for cx,cy,q in zip(rg.random(ile)*n,rg.random(ile)*n,rg.random(ile)):
            r=r0*(.6+.8*q);w=int(r)+1;ix,iy=int(cx),int(cy);ax=np.arange(ix-w,ix+w+1);ay=np.arange(iy-w,iy+w+1);d=((ax-cx)[None,:]**2+(ay-cy)[:,None]**2)/(r*r)
            v=np.sqrt(np.clip(1-d,0,1))*(.6+.4*q);I=np.ix_(ay%n,ax%n);U[I]=np.maximum(U[I],v)
        H+=s*U
    y,x=np.mgrid[0:n,0:n].astype(f32);a,b=fbm(n,3,60,-2.2,31)*.012*n,fbm(n,3,60,-2.2,32)*.012*n
    H=ni.map_coordinates(H,[y+a,x+b],order=1,mode='grid-wrap')+.05*fbm(n,60,400,-1.9,33);H-=H.min();return (H/H.max()).astype(f32)
class Zmarszczki:
    """drobne fale wiatrowe z widma (FFT), zapętlone kafelki; do gry idzie to samo na karcie graficznej"""
    def __init__(s,bok,n,wiatr,hs,kmin,kmax,z,g=9.81):
        k=2*np.pi/bok*np.fft.fftfreq(n,1/n);s.kx,s.kz=np.meshgrid(k,k);kk=np.hypot(s.kx,s.kz);r=np.random.default_rng(z)
        with np.errstate(all='ignore'):
            Lw=wiatr**2/g;c=-s.kz/kk;sx=s.kx/kk
            S=np.exp(-1/(kk*Lw)**2)/kk**4*(np.clip(c*.94+sx*.34,0,1)**3+.05)*(kk>kmin)*(kk<kmax)*np.exp(-(kk/kmax)**2)
        S=np.nan_to_num(S);s.h0=(r.normal(size=(n,n))+1j*r.normal(size=(n,n)))*np.sqrt(S);s.w=np.sqrt(g*kk+7.4e-5*kk**3);s.n=n
        s.sk=1.;h=s.licz(0.)[...,0];s.sk=hs/4/h.std()
    def licz(s,t):
        e=np.exp(1j*s.w*t);H=s.h0*e;f=lambda q:sf.ifft2(q,workers=2)
        a=f(H+1j*(1j*s.kx*H));  # dwie rzeczywiste czesci osobno, bo H nie jest hermitowskie
        h=f(H).real;gx=f(1j*s.kx*H).real;gz=f(1j*s.kz*H).real
        return (np.stack([h,gx,gz,gx*gx+gz*gz],-1)*np.array([s.sk,s.sk,s.sk,s.sk**2])*s.n**2).astype(f32)
if __name__=='__main__':
    p=piana();b=klebki();np.savez('/tmp/fala/tex.npz',p=p.astype(np.float16),k=b.astype(np.float16),s=szumy())
    import cv2
    o=np.hstack([p[:900,:900],(p[:900,:900]<.30)*1.,(p[:900,:900]<.6)*1.,b[:900,:900]]);cv2.imwrite('/tmp/fala/tex.jpg',o[::2,::2]*255)
