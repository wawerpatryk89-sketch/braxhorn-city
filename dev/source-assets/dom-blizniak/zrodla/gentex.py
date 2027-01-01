# Własne tekstury 4K: biały marmur, kora brzozy, obrazy na ściany
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
O='/home/claude/work/tex/'; N=4096
rng=np.random.default_rng(7)
def fbm(n,oct=6,b=2.0,base=4,seed=0,ax=(1,1)):
    r=np.random.default_rng(seed); out=np.zeros((n,n),np.float32); a=1;tot=0
    for o in range(oct):
        fy=max(1,int(base*ax[0]*2**o)); fx=max(1,int(base*ax[1]*2**o))
        if max(fx,fy)>n: break
        g=r.standard_normal((fy,fx)).astype(np.float32)
        yy=np.linspace(0,fy,n,endpoint=False,dtype=np.float32); xx=np.linspace(0,fx,n,endpoint=False,dtype=np.float32)
        y0=np.floor(yy).astype(int);x0=np.floor(xx).astype(int);ty=yy-y0;tx=xx-x0
        ty=ty*ty*(3-2*ty);tx=tx*tx*(3-2*tx)
        y1=(y0+1)%fy;x1=(x0+1)%fx;y0%=fy;x0%=fx
        top=g[np.ix_(y0,x0)]*(1-tx)+g[np.ix_(y0,x1)]*tx; bot=g[np.ix_(y1,x0)]*(1-tx)+g[np.ix_(y1,x1)]*tx
        out+=a*(top*(1-ty)[:,None]+bot*ty[:,None]); tot+=a*a; a/=b
    return out/np.sqrt(tot)
def save(name,a,q=86): Image.fromarray(np.clip(a*255,0,255).astype(np.uint8)).save(O+name,quality=q,subsampling=0)
def normal(h,s):
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))*s; gy=(np.roll(h,-1,0)-np.roll(h,1,0))*s
    nz=1/np.sqrt(gx*gx+gy*gy+1); return np.stack([-gx*nz*.5+.5, gy*nz*.5+.5, nz*.5+.5],-1)
# marmur
v1=np.abs(fbm(N,7,1.9,3,1)); v2=np.abs(fbm(N,7,1.8,6,2)); cl=fbm(N,5,1.8,2,3); m=fbm(N,4,2,2,4)
vein=np.exp(-(v1/0.022)**1.0)*np.clip(m*.6+.55,0,1); fine=np.exp(-(v2/0.012))*np.clip(-m*.6+.4,0,1)
soft=np.exp(-(v1/0.16))*np.clip(m*.5+.5,0,1)
L=0.90+0.018*cl-0.16*soft-0.36*vein-0.16*fine
c=np.stack([L,L*0.995-0.004*soft,L*0.985-0.012*soft+0.006],-1); save('marble_white_diff_4k.jpg',c)
save('marble_white_rough_4k.jpg',0.13+0.03*cl+0.10*vein); del v1,v2,soft,c
# kora brzozy
pb=fbm(N,6,1.7,3,11,(1,1)); st=fbm(N,6,1.6,2,12,(6,1)); d=fbm(N,4,2,2,13)
base=0.80+0.035*pb+0.04*st; col=np.stack([base,base*.975,base*.93],-1)
mask=np.zeros((N,N),np.float32); yy,xx=np.mgrid[0:N,0:N].astype(np.float32)
def blot(cx,cy,a,b,s):
    x0,x1=int(cx-3*a),int(cx+3*a);y0,y1=int(cy-3*b),int(cy+3*b)
    X=np.arange(x0,x1);Y=np.arange(y0,y1); gx,gy=np.meshgrid(X,Y)
    v=s*np.exp(-np.abs((gx-cx)/a)**2.6-np.abs((gy-cy)/b)**1.8)
    np.maximum.at(mask,(gy%N,gx%N),v.astype(np.float32))
for i in range(1500): blot(rng.uniform(0,N),rng.uniform(0,N),rng.uniform(20,150),rng.uniform(3,9),rng.uniform(.4,1))
for i in range(46): blot(rng.uniform(0,N),rng.uniform(0,N),rng.uniform(120,420),rng.uniform(30,95),1.2)
mask=np.clip(mask*(1+.35*st)-0.15,0,1)
dark=np.stack([np.full((N,N),.085),np.full((N,N),.072),np.full((N,N),.06)],-1)
col=col*(1-mask[...,None])+dark*mask[...,None]; save('birch_bark_diff_4k.jpg',col)
save('birch_bark_nor_4k.jpg',normal(gaussian_filter(st*.5-mask*1.2+pb*.4,1.2),4.0)); save('birch_bark_rough_4k.jpg',0.62+0.25*mask+.03*st)
# obrazy abstrakcyjne
def art(name,pal,seed,w=2048,h=2048):
    n=2048; a=fbm(n,5,2,2,seed);b=fbm(n,5,2,2,seed+1);g=fbm(n,7,1.3,64,seed+2)
    f=a+.8*np.roll(b,300,0)+np.linspace(-1.6,1.6,n)[:,None]
    img=np.zeros((n,n,3),np.float32); ths=np.linspace(-2.0,2.0,len(pal)-1); img[:]=pal[0]
    for t,p in zip(ths,pal[1:]):
        k=1/(1+np.exp(-(f-t)*60)); img=img*(1-k[...,None])+np.array(p,np.float32)*k[...,None]
    img*=1+.045*g[...,None]; save(name,img,90)
art('art_01_2k.jpg',[(.93,.90,.85),(.80,.72,.62),(.46,.50,.46),(.17,.24,.25),(.72,.44,.28),(.90,.86,.80)],21)
art('art_02_2k.jpg',[(.94,.92,.88),(.70,.74,.73),(.34,.42,.46),(.89,.83,.74),(.13,.17,.20)],31)
art('art_03_2k.jpg',[(.92,.89,.84),(.86,.69,.50),(.63,.32,.20),(.95,.92,.87),(.25,.21,.19)],41)
