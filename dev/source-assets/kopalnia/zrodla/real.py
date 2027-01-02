"""the same texture files as tex.py, but every surface comes from photographed scans (Poly Haven, CC0; Asphalt031 ambientCG photogrammetry, CC0).
layout (painted bands on the chimney, window grid, pipe bands) stays; the 'noise' in it is now cut out of photographs too"""
import tex, sys, time, numpy as np
from tex import *; from PIL import Image
S='/home/claude/work/real/src/'; Image.MAX_IMAGE_PIXELS=None
def rs(i,m,w,h,mode='RGB'):
    a=Image.open(f'{S}{i}/{m}.jpg').convert(mode); return np.asarray(a.resize((w,h),Image.LANCZOS) if a.size!=(w,h) else a,F)/255
def L(i,m='col',rep=1,roll=(0,0),mode=None):
    a=rs(i,m,N//rep,N//rep,mode or ('RGB' if m in('col','nor') else 'L')); a=np.tile(a,(rep,rep)+(1,)*(a.ndim-2)); return np.roll(a,roll,(0,1)) if any(roll) else a
def lum(a): return a.mean(-1) if a.ndim==3 else a
PH=['dirty_concrete','concrete_wall_003','rusty_metal_02','concrete_layers_02','brown_mud','peeling_painted_wall','blue_metal_plate']; USE=PH
SOFT=['brown_mud','withered_grass','dirty_concrete','asphalt_04','leafy_grass']; MET=['blue_metal_plate','asphalt_04','concrete_layers_02','scuba_suede']
def soft(*a,**k): return photo(*a,src=SOFT,**k)
def photo(seed,beta=1.,lo=1,hi=N,ax=1.,ay=1.,src=None):
    """a band of detail lifted from a photograph: mean 0, deviation 1, tileable; ax/ay stretch it"""
    R=rng(seed+9000); q_=src or USE; i=q_[int(R.integers(len(q_)))]; rep=1 if lo<5 else 2 if lo<30 else 4
    w=max(64,int(N/rep/max(1,min(ay,16)))); h=max(64,int(N/rep/max(1,min(ax,16)))); a=Image.open(f'{S}{i}/col.jpg').convert('L').resize((w,h),Image.LANCZOS); a=np.asarray(a,F)/255
    nx,ny=-(-N//w),-(-N//h); a=np.tile(a,(ny,nx)) if nx*w==N and ny*h==N else np.asarray(Image.fromarray((np.tile(a,(ny,nx))*255).astype(np.uint8)).resize((N,N),Image.LANCZOS),F)/255
    a=np.roll(a,tuple(int(q) for q in R.integers(0,N,2)),(0,1)); f=sfft.rfft2(a,workers=W); r=np.sqrt(tex._fx**2+tex._fy**2); q=np.exp(-(r/hi)**2)*(1-np.exp(-(r/max(lo,.5))**2)); q[0,0]=0
    o=sfft.irfft2(f*q,s=(N,N),workers=W).astype(F); o-=o.mean(); o/=o.std()+1e-9; o=o if R.random()<.5 else -o; return np.clip(o,-3.5,3.5)
def nsave(name,n,k=1.,q=87):
    n=n*2-1; n[...,:2]*=k; n/=np.sqrt((n**2).sum(-1,keepdims=True))+1e-6; Image.fromarray(((n*.5+.5)*255+.5).astype(np.uint8)).save(f'{OUT}/{name}_Normal.jpg',quality=q,subsampling=0,optimize=True)
def neutral(c,level):  return c/c.reshape(-1,3).mean(0)*level
def concrete():
    A=L('concrete_layers_02',rep=2); B=L('concrete_wall_007',rep=2,roll=(300,900)); m=ss(-.4,.9,soft(1,1,1,9)); B=neutral(B,A.reshape(-1,3).mean(0)*1.06); B=B*.45+B.mean(-1,keepdims=True)*.55*col(1.01,1,.97); st=ss(.9,2.4,soft(2,1,1,60)); c=mix(A,B,m)*(1-.22*st)[...,None]*(1+.05*soft(3,1,1,8))[...,None]
    savec('Concrete',c*1.02); nA,nB=L('concrete_layers_02','nor',2),L('concrete_wall_007','nor',2,(300,900)); nsave('Concrete',mix(nA,nB,m)); r=lerp(L('concrete_layers_02','rough',2),L('concrete_wall_007','rough',2,(300,900)),m); ao=lerp(L('concrete_layers_02','ao',2),L('concrete_wall_007','ao',2,(300,900)),m); savem('Concrete',0,ao,np.clip(1-r,0,.35)+.05*st)
def cladding():
    c=L('factory_wall'); g=c.mean(-1,keepdims=True); base=np.median(c.reshape(-1,3),0); q=c/base*.70; q=q*.55+q.mean(-1,keepdims=True)*.45; savec('Cladding',np.clip(q,0,.9)); nsave('Cladding',L('factory_wall','nor')); savem('Cladding',0,L('factory_wall','ao'),np.clip(1.02-L('factory_wall','rough'),.08,.55))
def steel():
    P=L('blue_metal_plate'); G=L('green_metal_rust',rep=2,roll=(700,1300)); p=P/np.median(P.reshape(-1,3),0); g=G/np.median(G.reshape(-1,3),0); p=p*.35+p.mean(-1,keepdims=True)*.65; m=ss(-.5,.7,soft(5,1,1,7))
    c=mix(np.clip(p,.3,1.5)**.55*.66,np.clip(g,.2,1.55)**.75*.66,m); rust=L('rust_coarse_01',rep=1); R2=L('rusty_metal_02',rep=2,roll=(200,50)); rm=ss(.18,.34,R2[...,0]-R2[...,2])*ss(1.3,2.3,soft(6,1,1,14)+.5*soft(61,1,14,200)); c=mix(c,rust*.95,rm*.92); savec('Steel',c)
    nsave('Steel',mix(L('blue_metal_plate','nor'),L('green_metal_rust','nor',2,(700,1300)),m)); savem('Steel',0,lerp(L('blue_metal_plate','ao'),L('green_metal_rust','ao',2,(700,1300)),m),np.clip(1-lerp(L('blue_metal_plate','rough'),L('green_metal_rust','rough',2,(700,1300)),m),.15,.62)-.3*rm.clip(0,.5))
def asphalt():
    A=L('asphalt_02',rep=2); B=L('Asphalt031',rep=2,roll=(500,200)); C=L('asphalt_04',rep=1); m=ss(-.2,.5,soft(7,1,1,7)); B=neutral(B,A.reshape(-1,3).mean(0)*1.08); big=lum(C)/lum(C).mean(); c=mix(A,B,m)*(1+(big-1)*.9)[...,None]; oil=ss(2.1,3.2,soft(8,1,1,14)); c*=(1-.35*oil)[...,None]
    savec('Asphalt',c); nsave('Asphalt',mix(L('asphalt_02','nor',2),L('Asphalt031','nor',2,(500,200)),m)); savem('Asphalt',0,lerp(L('asphalt_02','ao',2),L('Asphalt031','ao',2,(500,200)),m),np.clip(1-lerp(L('asphalt_02','rough',2),L('Asphalt031','rough',2,(500,200)),m),.06,.4)+.2*oil)
def gravel():
    A=L('gravel_floor_02',rep=2); B=L('rock_ground',rep=2,roll=(800,300)); hA,hB=L('gravel_floor_02','disp',2),L('rock_ground','disp',2,(800,300)); m=ss(-.12,.12,soft(9,1,1,9)*.35+(hB-hB.mean())*1.2-(hA-hA.mean())*.6); c=mix(A*.84,B*1.04,m); savec('Gravel',c,89)
    nsave('Gravel',mix(L('gravel_floor_02','nor',2),L('rock_ground','nor',2,(800,300)),m)); savem('Gravel',0,lerp(L('gravel_floor_02','ao',2),L('rock_ground','ao',2,(800,300)),m),.12)
def coal():
    """fractured stone photographed from above, toned to coal: matt dust in the gaps, a sheen on the broken faces"""
    g=lum(L('gray_rocks',rep=2)); h=L('gray_rocks','disp',2); h=(h-h.min())/(h.max()-h.min()); ao=L('gray_rocks','ao',2); d=lum(L('gravel_stones',rep=2)); up=ss(.25,.6,h); v=np.clip(g/g.mean(),.3,2)**1.5*.20; dust=.165*np.clip(d/d.mean(),.4,1.8); m=(1-up)*.7+.25*ss(.5,1.8,soft(11,1,1,20)); c=lerp(v,dust,np.clip(m*.8,0,.8))
    savec('Coal',c[...,None]*col(.97,.985,1.03),91); nsave('Coal',L('gray_rocks','nor',2),1.15); savem('Coal',0,ao*lerp(.55,1,up),np.clip(.50*up*np.clip(g/g.mean(),.5,1.4)-.28*np.clip(m,0,1)+.06,.04,.6))
def brick():
    A=L('red_brick_03',rep=3)[:N,:N] if N%3==0 else None
    def T(m):
        a=np.asarray(Image.open(f'{S}red_brick_03/{m}.jpg').convert('RGB' if m in('col','nor') else 'L').resize((1365,1365),Image.LANCZOS)); a=np.tile(a,(3,3)+(1,)*(a.ndim-2)); return np.asarray(Image.fromarray(a).resize((N,N),Image.LANCZOS),F)/255
    c=T('col')*(1+.10*soft(13,1,1,10))[...,None]; st=ss(1,2.4,soft(14,1,2,60,ay=6)); c*=(1-.20*st)[...,None]; savec('Brick',c); nsave('Brick',T('nor')); savem('Brick',0,T('ao'),np.clip(1-T('rough'),.05,.35))
def grass():
    """winter meadow: two photographed lawns, dry grass and mud, 8 m"""
    A=L('withered_grass',rep=4); B=L('leafy_grass',rep=4,roll=(333,777)); D=L('forrest_ground_01',rep=4,roll=(99,555)); E=L('brown_mud',rep=4); m1=ss(-.5,.6,soft(15,1,1,7)+.3*soft(16,1,8,60)); m2=ss(.1,1.,soft(17,1,1,9)+.3*soft(18,1,8,60)); m3=ss(1.5,2.2,soft(19,1,1,12)+.3*soft(20,1,8,80))
    f=lambda a,b,d,e: mix(mix(mix(a,b,m1),d,m2),e,m3) if a.ndim==3 else lerp(lerp(lerp(a,b,m1),d,m2),e,m3)
    c=f(A*.72,B*.80,D*.80,E); c=c*.78+c.mean(-1,keepdims=True)*.22; savec('Grass',c,88); q=lambda m:f(L('withered_grass',m,4),L('leafy_grass',m,4,(333,777)),L('forrest_ground_01',m,4,(99,555)),L('brown_mud',m,4)); nsave('Grass',q('nor'),1,85); savem('Grass',0,q('ao'),.08+.14*m3)
def small(name,i,rep,level,sm,k=1.,tint=(1,1,1),q=88):
    """2K tile for the cab: leather, cloth, rubber"""
    w=2048; c=rs(i,'col',w,w); c=c/c.reshape(-1,3).mean(0); c=c*.25+c.mean(-1,keepdims=True)*.75; c=np.clip(c,.3,2)*level*col(*tint); Image.fromarray((np.clip(c,0,1)*255+.5).astype(np.uint8)).save(f'{OUT}/{name}_BaseColor.jpg',quality=q,subsampling=0,optimize=True)
    n=rs(i,'nor',w,w)*2-1; n[...,:2]*=k; n/=np.sqrt((n**2).sum(-1,keepdims=True)); Image.fromarray(((n*.5+.5)*255+.5).astype(np.uint8)).save(f'{OUT}/{name}_Normal.jpg',quality=88,subsampling=0,optimize=True)
    r=rs(i,'rough',w,w,'L'); s_=np.clip(sm-(r-r.mean())*1.2,0,1); ao=rs(i,'ao',w,w,'L'); z=(np.round(np.stack([s_*0,ao,s_*0+1,s_],-1)*85)*3).astype(np.uint8); Image.fromarray(z,'RGBA').save(f'{OUT}/{name}_Mask.png',compress_level=7)
def wnetrze(): small('CabLeather','leather_white',1,.66,.35); small('CabCloth','denim_fabric_04',1,.62,.10); small('CabLiner','scuba_suede',1,.62,.12); small('RubberWorn','rubber_tiles',1,.60,.22,.35) if 0 else None
def guma():
    w=2048; a=rs('brown_mud','col',w,w); d=rs('dirty_concrete','col',w,w); l=lum(d)/lum(d).mean(); m=ss(.9,1.25,l); c=mix(np.full((w,w,3),.55,F)*(.9+.2*(lum(a)/lum(a).mean()-.5))[...,None],np.clip(a*2.0,0,1),m*.45); Image.fromarray((np.clip(c,0,1)*255).astype(np.uint8)).save(f'{OUT}/RubberWorn_BaseColor.jpg',quality=88,subsampling=0,optimize=True)
    n=rs('dirty_concrete','nor',w,w)*2-1; n[...,:2]*=.5; n/=np.sqrt((n**2).sum(-1,keepdims=True)); Image.fromarray(((n*.5+.5)*255+.5).astype(np.uint8)).save(f'{OUT}/RubberWorn_Normal.jpg',quality=86,subsampling=0,optimize=True); s_=.30-.16*m; Image.fromarray((np.round(np.stack([s_*0,s_*0+1,s_*0+1,s_],-1)*85)*3).astype(np.uint8),'RGBA').save(f'{OUT}/RubberWorn_Mask.png',compress_level=7)
tex.spec=photo
class _Z:
    def __getattr__(s,k): return getattr(ndi,k)
    def zoom(s,a,k,order=3):
        q=rs('green_metal_rust','col',2048,2048).mean(-1); p=rs('concrete_wall_003','col',2048,2048).mean(-1); q=np.clip((q/np.median(q)-.5),0,1.2)/1.1; return np.clip(.55*q+.45*np.clip(p/np.median(p)-.15,0,1),0,1)
def signs(): tex.ndi=_Z(); tex.signs(); tex.ndi=ndi
def truckdecals(): tex.ndi=_Z(); tex.truckdecals(); tex.ndi=ndi
def truckpaint():
    """clean lacquer: only a breath of road dust and a few hairline scratches, so reflections stay whole"""
    big=soft(301,1,1,20); d=soft(304,1,4,300); dust=ss(.4,2.6,.6*big+.6*d); c=(.80+.005*big)[...,None]*col(1,1,1); c=mix(c,c*col(.95,.93,.90),dust*.22); savec('TruckPaint',c); saven('TruckPaint',.03*photo(303,1,300,1800),.12,90); savem('TruckPaint',0,1,.93-.05*dust)
def chimney(): tex.chimney()
def cooling(): tex.cooling()
def windows(): tex.windows()
def insulation():
    global USE; USE=MET; tex.insulation(); USE=PH
if __name__=='__main__':
    for t in sys.argv[1:] or ['concrete','cladding','steel','asphalt','gravel','coal','brick','grass','wnetrze','guma','chimney','cooling','windows','insulation','truckpaint','signs','truckdecals']:
        t0=time.time(); globals()[t](); print(t,round(time.time()-t0,1),'s',flush=True)
