import sys,json,struct; sys.path.insert(0,'.'); import numpy as np
from sch import wczytaj,U,h,g
from scipy.spatial import cKDTree
D='/mnt/user-data/uploads/BRAXHORN/'
P=[]
def sciez(d,skad):
    for n,s in d.items():
        q=np.array(s['punkty'],float); 
        for a,b in zip(q[:-1],q[1:]):
            m=max(1,int(np.hypot(*(b-a)[[0,2]])/.4)); 
            for i in range(m): P.append((*(a+(b-a)*i/m),1.05,0))
        P.append((*q[-1],1.05,0)); 
    print(skad,len(d),'ścieżek')
j=json.load(open(D+'paczki/dzungla-i-dojscia/WyspaZwierzat/Dane/dojscia_i_wieze.json')); sciez(j['sciezki'],'dojścia')
k=json.load(open(U+'Dane/skoki_z_wodospadow.json')); print({a:type(b).__name__ for a,b in k.items()})
if 'sciezki' in k: sciez(k['sciezki'],'skoki')
ns=len(P); czubki={}
for f in ('kolizje_dojscia_i_wieze','kolizje_skoki','kolizje_budowli'):
    o,_=wczytaj(U+'Kolizje/'+f+'.glb')
    for n,m,v,t in o:
        if not any(q in n for q in ('schod','stopnie','kladka','pomost','wyjscie','widok')) or n in('KOL_pomost_przystan','KOL_kladka_laguna'): continue
        a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; nn=np.cross(b-a,c-a); l=np.linalg.norm(nn,axis=1)+1e-9; s=(abs(nn[:,1])/l>.8)&(l/2>.01)
        pr=[]
        for u in np.linspace(0.02,.96,6):
            for w in np.linspace(0.02,.96,6):
                if u+w<=1: pr.append(a[s]*(1-u-w)+b[s]*u+c[s]*w)
        if not pr or s.sum()==0: continue
        pr=np.concatenate(pr); kom=np.floor(pr[:,[0,2]]/.3).astype(int); naj={}
        for p,q in zip(map(tuple,kom),pr):
            if p not in naj or q[1]>naj[p][1]: naj[p]=q
        for q in naj.values(): P.append((*q,.55,1))
P=np.array(P); print('punktów',len(P),'ze ścieżek',ns)
# żeby punkty barierek (wyższe) nie liczyły się jako stopnie: w promieniu 0.8 m bierz tylko te, które nie wystają >0.7 nad medianę
T=cKDTree(P[:,[0,2]]); ok=np.ones(len(P),bool)
for i in range(ns,len(P)):
    q=[x for x in T.query_ball_point(P[i,[0,2]],.9) if x>=ns]; 
    if P[i,1]>np.median(P[q,1])+.55: ok[i]=False
ok&=(g(P[:,0],P[:,2])-P[:,1])<2.2; print('odrzucone barierki i to, co pod ziemią',(~ok).sum()); P=P[ok]
# KORYTO nad wielkim wodospadem (28.12, 16:08–16:09: „jeziorko ma iść w głąb terenu”): na ostatnich 11 m przed progiem ziemia leżała pół metra nad wodą
o,_=wczytaj(U+'Modele/woda/jeziora_rzeka_wodospady.glb'); q=[v for n,m,v,t in o if n=='woda_potok_gorny'][0].reshape(-1,9,3); W=[]; pr=np.array([246.559,87.59,148.75]); kd=np.array([-.8644,0,-.5028])
for i in range(len(q)-1):
    for f in np.linspace(0,1,4)[:-1]:
        r=q[i]*(1-f)+q[i+1]*f; c=r.mean(0); po=(r[-1]-r[0]); po/=np.linalg.norm(po); s0=(c-pr)@kd; dn=1.15 if s0<-3 else 1.15-(s0+3)/3*.72
        for u,w,g0 in ((0,3.2,1.),(-4.2,2.1,.8),(4.2,2.1,.8),(-6.3,.9,.5),(6.3,.9,.5)): p=c+po*u; W.append((p[0],87.62-dn*g0+.05,p[2],w,2))
for f in np.linspace(0,1.6,5):
    c=pr+kd*f
    for u in np.arange(-7,7.1,1.): po=np.array([kd[2],0,-kd[0]]); p=c+po*u; W.append((p[0],87.22,p[2],.7,2))
P=np.concatenate([P,np.array(W)]); print('KORYTO punktów',len(W))
open('/mnt/user-data/outputs/u/przejscia.bytes','wb').write(struct.pack('<i',len(P))+P.astype('<f4').tobytes())
# teren
N=4097; lim=np.full((N,N),1e9,'f4')
for x,y,z,w,ty in P:
    tol=.22 if ty==0 else -.05; r=w+2.2; i0,i1=int(np.ceil((x-r+1024)*2)),int((x+r+1024)*2); k0,k1=int(np.ceil((z-r+1024)*2)),int((z+r+1024)*2); gx=np.arange(i0,i1+1)/2-1024; gz=np.arange(k0,k1+1)/2-1024; d=np.hypot(gx[None]-x,gz[:,None]-z); L=y+tol+np.maximum(0,d-w)*2.6; L[d>r]=1e9; s=lim[k0:k1+1,i0:i1+1]; np.minimum(s,L,out=s)
n=np.where(h-lim>6,h,np.minimum(h,lim));
# ŁAGODNE BRZEGI JEZIOR (28.12, zdjęcie z gry: przy jeziorku pół metra pionowej ściany z rozmazanym żwirem)
from scipy.ndimage import distance_transform_edt, maximum_filter
from matplotlib.path import Path as MP
BR=[]; nb=n.copy()
for j in json.load(open(U+'Dane/jeziora.json'))['jeziora']:
    lv=j['poziom_y']; b=np.array(j['brzeg_xz'],float); x0,z0=b.min(0)-18; x1,z1=b.max(0)+18; i0,i1,k0,k1=[int((v+1024)*2) for v in (x0,x1,z0,z1)]; s=nb[k0:k1,i0:i1]; X,Z=np.meshgrid(np.arange(i0,i1)/2-1024,np.arange(k0,k1)/2-1024)
    wn=MP(b).contains_points(np.c_[X.ravel(),Z.ravel()]).reshape(X.shape); 
    if 'pod_szczytem' in j['nazwa']: wn|=(np.abs((X-246.559)*.5028+(Z-148.75)*-.8644)<8.5)&(((X-246.559)*-.8644+(Z-148.75)*-.5028)<0)&(((X-246.559)*-.8644+(Z-148.75)*-.5028)>-18)
    w=(s<lv-.02)&(distance_transform_edt(~wn)<3); d=distance_transform_edt(~w)*.5; L=lv+.06+d*.30; stromo=maximum_filter(s,size=17)>lv+2.4; m=(d>0)&(d<5)&(s>L+.03)&(s<lv+1.6)&~stromo
    print('brzeg',j['nazwa'],'punktów',m.sum(),'najwięcej %.2f'%((s-L)[m].max() if m.any() else 0)); s[m]=L[m]
    for a_,c_ in zip(X[m],Z[m]): BR.append((a_,0,c_))
BR=np.array(BR); yy=nb[((BR[:,2]+1024)*2).astype(int),((BR[:,0]+1024)*2).astype(int)]; BR=np.c_[BR[:,0],yy+.05,BR[:,2],np.zeros(len(BR)),np.full(len(BR),3.)]; WS=np.concatenate([P,BR]); open('/mnt/user-data/outputs/u/przejscia.bytes','wb').write(struct.pack('<i',len(WS))+WS.astype('<f4').tobytes()); n=nb; print('punktów razem',len(WS))
d=h-n; print('teren obniżony w',(d>.02).sum(),'punktach, najwięcej',d.max().round(2),'m, objętość',(d.sum()*.25).round(),'m3')
wy=np.argwhere(d>1.0); 
import collections; print('gdzie ponad 1 m (metry w poziomie):',collections.Counter((int(b/2-1024)//20*20,int(a/2-1024)//20*20) for a,b in wy).most_common(14))
np.save('/tmp/ter_nowy.npy',n.astype('f4'))
# rośliny
L=open(D+'ProjektURP/Assets/WyspaZwierzat/Dane/rozmieszczenie_roslin.csv').read().split('\n'); T=cKDTree(P[:,[0,2]]); out=[]; us=collections.Counter(); prz=0
def ny(x,z):
    a=(x+1024)*2; b=(z+1024)*2; i=int(a); k=int(b); u=a-i; w=b-k; return n[k,i]*(1-u)*(1-w)+n[k,i+1]*u*(1-w)+n[k+1,i]*(1-u)*w+n[k+1,i+1]*u*w
zas={'krz':2.3,'ban':2.1,'dz_':1.9,'pal':1.8,'lia':1.6,'s_s':1.9,'pap':1.0,'kam':0,'tra':1.0,'pie':1.6}
for l in L:
    c=l.split(';')
    if len(c)==6 and c[0]!='model' and not c[0].startswith(('koral','wod','rog','rde','gab','muszl','trawa_mor','kamyki','kamien_w','skala_raf')):
        x,y,z,sk=float(c[1]),float(c[2]),float(c[3]),float(c[5]); q=T.query_ball_point((x,z),3.2)
        if q:
            dy=P[q,1]-y; blisko=[i for i,e in zip(q,dy) if -2.5<e<3.5]
            if blisko:
                dd=min(np.hypot(P[i,0]-x,P[i,2]-z)-(P[i,3]-.55) for i in blisko); r=zas.get(c[0][:3],1.0)
                if c[0].startswith('s_skala') or c[0].startswith('s_klif'): r=1.5+1.0*sk
                if dd<r*(max(.8,min(1.3,sk)) if c[0][:3]=='krz' else 1): us[c[0].rstrip('0123456789').rstrip('_')]+=1; continue
        st=float(g(x,z)); no=ny(x,z)
        if st-no>.03: c[2]='%.2f'%(y+no-st); prz+=1; l=';'.join(c)
    out.append(l)
open('/mnt/user-data/outputs/u/rozmieszczenie_roslin.csv','w').write('\n'.join(out)); print('usunięte',dict(us),'niżej',prz)
