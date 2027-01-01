"""Baza_04 - biblioteka do proceduralnych tekstur PBR. Wszystko liczone natywnie w docelowej rozdzielczosci."""
import numpy as np, cv2, os
from scipy import fft as sfft
from scipy.spatial import cKDTree
from PIL import Image, ImageFile
ImageFile.MAXBLOCK=1<<27
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','out','Tekstury')
F=np.float32
def noise(n,seed,lo,hi,beta=1.0,ax=1.0,ay=1.0):
    """Szum bezszwowy: pasmo dlugosci fali lo..hi [px], ax/ay rozciagaja wzor w osi x/y. Srednia 0, odch. 1."""
    r=np.random.default_rng(seed)
    f=sfft.rfft2(r.standard_normal((n,n),dtype=F),workers=2)
    fy=(sfft.fftfreq(n).astype(F)*ay)[:,None]; fx=(sfft.rfftfreq(n).astype(F)*ax)[None,:]
    k=np.sqrt(fx*fx+fy*fy)+1e-9
    w=k**(-beta)*np.exp(-(k*lo)**4*0.5)*(1-np.exp(-(k*hi)**4*0.5)); w[0,0]=0
    o=sfft.irfft2(f*w.astype(np.complex64),s=(n,n),workers=2).astype(F)
    o-=o.mean(); o/=o.std()+1e-9
    return o
def blur(a,s):
    n=a.shape[0]
    f=sfft.rfft2(a,workers=2); fy=sfft.fftfreq(n).astype(F)[:,None]; fx=sfft.rfftfreq(n).astype(F)[None,:]
    return sfft.irfft2(f*np.exp(-2*(np.pi*s)**2*(fx*fx+fy*fy)).astype(F),s=(n,n),workers=2).astype(F)
def ss(a,b,x):
    t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def worley(n,cells,seed,k=2,jit=1.0,warp=None,ay=1.0):
    """Bezszwowy Worley; zwraca odleglosci [px] i id najblizszej komorki."""
    r=np.random.default_rng(seed); c=n/cells
    gy,gx=np.mgrid[0:cells,0:cells]
    p=np.stack([(gx+0.5+(r.random((cells,cells))-.5)*jit)*c,(gy+0.5+(r.random((cells,cells))-.5)*jit)*c],-1).reshape(-1,2)%n
    t=cKDTree(p,boxsize=n)
    d=np.empty((n,n,k),F); idx=np.empty((n,n),np.int32)
    xs=np.arange(n,dtype=F)+.5
    for y0 in range(0,n,512):
        ys=np.arange(y0,min(n,y0+512),dtype=F)+.5
        q=np.stack(np.meshgrid(xs,ys),-1)
        if warp is not None: q=q+warp[y0:y0+512]
        dd,ii=t.query(q.reshape(-1,2)%n,k=k,workers=2)
        d[y0:y0+len(ys)]=dd.reshape(len(ys),n,k); idx[y0:y0+len(ys)]=ii.reshape(len(ys),n,k)[...,0]
    return d,idx
def lerp(a,b,t):
    if t.ndim==2: t=t[...,None]
    return a*(1-t)+b*t
def C(*v): return np.array(v,F)
def solid(n,c): return np.broadcast_to(C(*c),(n,n,3)).astype(F).copy()
def normal(h_mm,mmx,mmy=None,wrap=True):
    """Normalna OpenGL (Y+) z mapy wysokosci w mm; mmx/mmy = mm na piksel."""
    mmy=mmy or mmx
    if wrap:
        dx=(np.roll(h_mm,-1,1)-np.roll(h_mm,1,1))/(2*mmx); dy=(np.roll(h_mm,-1,0)-np.roll(h_mm,1,0))/(2*mmy)
    else:
        dx=np.gradient(h_mm,axis=1)/mmx; dy=np.gradient(h_mm,axis=0)/mmy
    nx,ny=-dx,dy; l=np.sqrt(nx*nx+ny*ny+1)
    return np.stack([nx/l*.5+.5,ny/l*.5+.5,1/l*.5+.5],-1).astype(F)
def ao_from(h_mm,mm,r=(6,24),k=0.10):
    a=np.ones_like(h_mm)
    for s in r:
        a-=np.clip((blur(h_mm,s/mm)-h_mm)*k,0,.5)
    return np.clip(a,.25,1)
def u8(a): return (np.clip(a,0,1)*255+.5).astype(np.uint8)
SAVED=[]
def save(name,col,h,rough,metal,mm,mmy=None,alpha=None,ao=None,emis=None,wrap=True,q=90):
    os.makedirs(OUT,exist_ok=True)
    n=h.shape[0]
    if ao is None: ao=ao_from(h,mm)
    rough=np.clip(rough,.04,1); metal=np.clip(metal,0,1)
    c=u8(col)
    if alpha is None: Image.fromarray(c).save(f'{OUT}/{name}_BaseColor.jpg',quality=q,subsampling=0 if q>91 else 2,optimize=True)
    else: Image.fromarray(np.dstack([c,u8(alpha)])).save(f'{OUT}/{name}_BaseColor.png',compress_level=6)
    Image.fromarray(u8(normal(h,mm,mmy,wrap))).save(f'{OUT}/{name}_Normal.jpg',quality=87,subsampling=0,optimize=True)
    Image.fromarray(np.dstack([u8(ao),u8(rough),u8(metal)])).save(f'{OUT}/{name}_ORM.jpg',quality=82,subsampling=0,optimize=True)
    # maska URP Lit: R metalicznosc, G okluzja, A gladkosc (co 4 poziomy, mniejszy PNG)
    qz=lambda a:((u8(a)>>2)<<2)
    Image.fromarray(np.dstack([qz(metal),qz(ao),np.zeros((n,n),np.uint8),qz(1-rough)])).save(f'{OUT}/{name}_MaskURP.png',compress_level=6)
    if emis is not None: Image.fromarray(u8(emis)).save(f'{OUT}/{name}_Emission.jpg',quality=90)
    lo,hi=float(h.min()),float(h.max())
    os.makedirs(f'{OUT}/zrodla_wysokosci',exist_ok=True)
    small=(h-lo)/(hi-lo+1e-9)
    Image.fromarray((small*255).astype(np.uint8)).save(f'{OUT}/zrodla_wysokosci/{name}_Height.jpg',quality=78)
    SAVED.append((name,n,lo,hi)); print(name,n,'h[mm]',round(lo,2),round(hi,2),flush=True)
