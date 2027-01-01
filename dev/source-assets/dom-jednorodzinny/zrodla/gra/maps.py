"""Mapy do gry: przelicza materiały z Blendera (kolor, nasycenie, kontrast, fugi) na zwykłe tekstury 4K dla glTF."""
import sys; sys.path.insert(0,'/home/claude/dom/src')
import re,json,numpy as np,os
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
SRC='/home/claude/dom/tex4k'; OUT='/home/claude/game/tex'
# parametry pbr() przechwycone z mats.py / interior.py
import types
calls={}
class Any:
    def __getattr__(s,k): return Any()
    def __call__(s,*a,**k): return Any()
    def __iter__(s): return iter(())
    def __getitem__(s,k): return Any()
def cap(name,tex,size,**k): calls[name]=dict(tex=tex,size=size,**k); return Any()
src=open('/home/claude/dom/src/mats.py').read(); plains={}
def plain(name,col,rough=.5,metal=0,spec=.5,coat=0,sheen=0,emit=None,estr=0,**k): plains[name]=dict(col=col,rough=rough,metal=metal,emit=emit,estr=estr); return Any()
ns=dict(pbr=cap,plain=plain,glass=lambda *a,**k:None,sheer=lambda *a,**k:None,leaf=lambda *a,**k:None,pi=np.pi,M=Any())
body=src.split('def make():')[1]; body=body[:body.index("    for nm,sc,lo in")]; exec('def make():'+body,ns); ns['make']()
inter=open('/home/claude/dom/src/interior.py').read()
for ln in re.findall(r"(?:pbr|plain)\('[a-z_0-9]+'[^;\n]*\)",inter):
    try: exec(ln,ns)
    except Exception as e: print('pomijam',ln[:60],e)
lin=lambda a:np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4).astype(np.float32); srgb=lambda a:np.where(a<=.0031308,a*12.92,1.055*np.clip(a,0,1)**(1/2.4)-.055)
load=lambda t,k:np.asarray(Image.open(f'{SRC}/{t}_{k}.jpg').convert('RGB' if k!='rough' else 'L'),dtype=np.float32)/255
def save(a,n,q=86,ss=2):
    Image.fromarray((np.clip(a,0,1)*255+.5).astype('uint8')).save(f'{OUT}/{n}.jpg',quality=q,subsampling=ss,optimize=True)
W=np.array([.2126,.7152,.0722],dtype=np.float32); cache={}; G={}
def hsv_apply(c,h,s,v):
    mx=c.max(2);mn=c.min(2);d=mx-mn; S=np.where(mx>0,d/np.maximum(mx,1e-8),0); H=np.zeros_like(mx); m=d>1e-9; r,g,b=c[...,0],c[...,1],c[...,2]
    i=m&(mx==r); H[i]=((g-b)[i]/d[i])%6; i=m&(mx==g)&(mx!=r); H[i]=(b-r)[i]/d[i]+2; i=m&(mx==b)&(mx!=r)&(mx!=g); H[i]=(r-g)[i]/d[i]+4; H=(H/6+h+.5)%1; S=np.clip(S*s,0,1); V=mx*v
    k=lambda n:(n+H*6)%6; f=lambda n:V-V*S*np.clip(np.minimum(k(n),4-k(n)),0,1); return np.stack([f(5),f(3),f(1)],2)
res={}
for k in ('kraweznik',): calls[k]['contrast']=.7
calls['dywan']['contrast']=1; calls['tkanina_sofa']['contrast']=1
for k in ('deska_y','pole'): calls.pop(k,None)
lim={}
for n,p in calls.items():
    if p.get('recolor') or p.get('rnd'):
        k=f"{p['tex']}_szary_k{int(p.get('contrast',1)*100)}" if not p.get('tiles') else n; m=max(p['recolor']) if p.get('recolor') else max(max(c) for _,c in p['rnd']); lim[k]=max(lim.get(k,0),m)
for name,p in calls.items():
    t=p['tex']; size=p['size']; R=p.get('rough',(1,0)); con=p.get('contrast',1); hsv=p.get('hsv'); tiles=p.get('tiles'); rc=p.get('recolor'); rnd=p.get('rnd')
    if tiles: size=2.4
    fac=(1,1,1); var=None
    if rc or rnd:
        key=f'{t}_szary_k{int(con*100)}' if not tiles else name
        if key not in cache:
            g=(lin(load(t,'diff'))@W); g=(g/g.mean())**con if con!=1 else g/g.mean(); s=min(float(np.percentile(g,99.3)),1/lim[key]); cache[key]=s; g=np.clip(g/s,0,1)
            if tiles:
                n=4096; px=n/size; lw=5; L=np.zeros((n,n),bool)
                for a,ax in ((tiles[0],1),(tiles[1],0)):
                    for q in range(int(round(size/a))):
                        c=int(q*a*px); idx=np.arange(c-lw//2,c+lw//2+1)%n
                        if ax: L[:,idx]=True
                        else: L[idx,:]=True
                np.save(f'/tmp/L_{name}.npy',L); fc=np.array(tiles[3])/np.array(rc)/s; g3=np.repeat(g[...,None],3,2); g3[L]=np.clip(fc,0,1); save(srgb(g3),key+'_BaseColor')
            else: save(srgb(g),key+'_BaseColor')
        s=cache[key]; base=key+'_BaseColor'
        if rc: fac=tuple(float(min(1,c*s)) for c in rc); 
        if rnd:
            n=4 if name in('dachowka','kostka') else 3; var=[]
            for i in range(n):
                x=(i+.5)/n; st=rnd
                for (x0,c0),(x1,c1) in zip(st[:-1],st[1:]):
                    if x0<=x<=x1: f=(x-x0)/(x1-x0); var.append([float(min(1,(a+(b-a)*f)*s)) for a,b in zip(c0,c1)]); break
    else:
        key=f'{name}'; c=lin(load(t,'diff')); c=hsv_apply(c,*hsv) if hsv else c
        if p.get('tint'): c=c*np.array(p['tint'],dtype=np.float32)
        if name=='trawnik': c*=.80
        if tiles:
            n=4096; px=n/size; lw=5; L=np.zeros((n,n),bool)
            for a,ax in ((tiles[0],1),(tiles[1],0)):
                for q in range(int(round(size/a))):
                    cc=int(q*a*px); idx=np.arange(cc-lw//2,cc+lw//2+1)%n
                    if ax: L[:,idx]=True
                    else: L[idx,:]=True
            np.save(f'/tmp/L_{name}.npy',L); c[L]=tiles[3]
        save(srgb(np.clip(c,0,1)),key+'_BaseColor'); base=key+'_BaseColor'
    ok=f"{t}_ORM_{int(R[0]*100)}_{int(R[1]*100)}" if not tiles else f'{name}_ORM'
    if ok not in cache:
        r=np.clip(load(t,'rough')*R[0]+R[1],0,1)
        if tiles: r[np.load(f'/tmp/L_{name}.npy')]=.85
        o=np.ones(r.shape+(3,),np.float32); o[...,1]=r; o[...,2]=0; im=Image.fromarray((o*255).astype('uint8')).resize((2048,2048),Image.LANCZOS); im.save(f'{OUT}/{ok}.jpg',quality=82,optimize=True); cache[ok]=1
    nk=f'{t}_Normal' if not tiles else f'{name}_Normal'
    if nk not in cache:
        n_=load(t,'nor')
        if tiles:
            from PIL import ImageFilter
            L=np.load(f'/tmp/L_{name}.npy').astype(np.float32); h=-np.asarray(Image.fromarray((L*255).astype('uint8')).filter(ImageFilter.GaussianBlur(2)),dtype=np.float32)/255; gy,gx=np.gradient(h); n_=n_.copy(); k=1/max(.2,p.get('nor',1)); n_[...,0]-=gx*1.2*k; n_[...,1]+=gy*1.2*k; n_=np.clip(n_,0,1)
        save(n_,nk,76,0); cache[nk]=1
    res[name]=dict(base=base,orm=ok,nor=nk,size=size,fac=fac,var=var,nors=p.get('nor',1),rot=p.get('rot',0)); print(name,base,ok,[round(x,3) for x in fac],var and len(var),flush=True)
json.dump(dict(pbr=res,plain=plains),open('/home/claude/game/mats.json','w'),indent=1)
