"""Mapy PBR liczone od razu w 4096 x 4096 (zadnego powiekszania). Wszystko kafelkuje sie bez szwu.
Uklad tablic: os 0 = +V (w gore), os 1 = +U. Przy zapisie wiersze sa odwracane (wiersz 0 obrazu = gora)."""
import numpy as np,scipy.fft as sf,cv2,os
N=4096; OUT='/home/claude/boisko2/out/glb/tekstury/'; cv2.setNumThreads(2)
_f=None
def _freq():
    global _f
    if _f is None:
        fy=sf.fftfreq(N,1/N).astype(np.float32)[:,None]; fx=sf.rfftfreq(N,1/N).astype(np.float32)[None,:]; _f=(fx,fy)
    return _f
def noise(seed,lo,hi,beta=1.0,ax=1.,ay=1.):
    """Szum kafelkujacy o dlugosciach fali 1/hi..1/lo kafla (cykle na kafel lo..hi), widmo f^-beta, odchylenie 1."""
    fx,fy=_freq(); f=np.sqrt((fx*ax)**2+(fy*ay)**2); r=np.random.default_rng(seed).standard_normal((N,N),dtype=np.float32)
    F=sf.rfft2(r,workers=2); w=np.zeros_like(f); m=(f>=lo)&(f<=hi); w[m]=f[m]**(-beta); F*=w; o=sf.irfft2(F,s=(N,N),workers=2).astype(np.float32); return (o-o.mean())/o.std()
def blur(a,s): return cv2.GaussianBlur(np.pad(a,int(4*s)+1,mode='wrap'),(0,0),s)[int(4*s)+1:-int(4*s)-1,int(4*s)+1:-int(4*s)-1] if s>0 else a
def ss(a,lo,hi): t=np.clip((a-lo)/(hi-lo),0,1); return t*t*(3-2*t)
def mix(a,b,t): return a+(b-a)*(t[...,None] if np.ndim(a)>np.ndim(t) or np.ndim(b)>np.ndim(t) else t)
def hexc(h): return np.array([int(h[i:i+2],16)/255 for i in(0,2,4)],np.float32)
def normal(h,tu,tv,k=1.):
    """h w metrach, kafel tu x tv metrow; zielony kanal +V (OpenGL/glTF)"""
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*tu/N)*k; dy=(np.roll(h,-1,0)-np.roll(h,1,0))/(2*tv/N)*k; z=1/np.sqrt(dx*dx+dy*dy+1); return np.stack([-dx*z,-dy*z,z],-1)
def png(name,a,jpg=False):
    Q=94 if name.endswith('ORM_4K') else 97
    a=np.clip(a[::-1]*255+.5,0,255).astype(np.uint8); assert a.shape[:2]==(N,N)
    a=a[...,::-1] if a.shape[-1]==3 else a[...,[2,1,0,3]]; fn=OUT+name+('.jpg' if jpg else '.png')
    cv2.imwrite(fn,a,[cv2.IMWRITE_JPEG_QUALITY,Q,cv2.IMWRITE_JPEG_SAMPLING_FACTOR,cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444] if jpg else [cv2.IMWRITE_PNG_COMPRESSION,7]); print(os.path.basename(fn),round(os.path.getsize(fn)/1e6,1),'MB',flush=True)
def save(name,base,h,tu,tv,rough,metal=0.,ao=None,k=1.,which='BNO'):
    if 'B' in which: png(f'BO_{name}_BaseColor_4K',base,True)
    if 'N' in which: png(f'BO_{name}_Normal_4K',normal(h,tu,tv,k)*.5+.5)
    if 'O' in which:
        o=np.empty((N,N,3),np.float32); o[...,0]=1 if ao is None else ao; o[...,1]=rough; o[...,2]=metal; png(f'BO_{name}_ORM_4K',o,True)
def aoh(h,s,gain): return np.clip(1-np.clip(blur(h,s)-h,0,None)*gain,.25,1)
