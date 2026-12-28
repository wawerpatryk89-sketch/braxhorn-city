from wy import *
import pickle
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter
h1=raw(U+'Teren/wysokosc_4097_16bit.raw'); h0=raw(PI+'wysokosc_przed_przejsciami.raw'); BIEGI=pickle.load(open('/tmp/biegi.pkl','rb'))
b=open(PI+'przejscia.bytes','rb').read(); n=struct.unpack('<i',b[:4])[0]; Q=np.frombuffer(b,'<f4',n*5,4).reshape(-1,5)
H=h1.copy(); gx=np.arange(N)/2-1024
# geste punkty srodka schodow: x,y(stopien),z,pol szerokosci
S=[]
for nm,o in BIEGI.items():
    P=np.array([e[0] for e in o]); hw=max(1.0,np.median([e[2] for e in o])+.12)
    if np.hypot(*(np.diff(P,axis=0)[:,[0,2]].T)).max()>1.2: print('przerwa w',nm)
    for a,c in zip(P[:-1],P[1:]):
        if np.linalg.norm(c-a)>1.5: continue
        for f in(0,.25,.5,.75): S.append((*(a+(c-a)*f),hw))
    S.append((*P[-1],hw))
    k=P[0]-P[min(3,len(P)-1)]; k[1]=0; k/=np.linalg.norm(k); 
    for f in(.2,.4): S.append((*(P[0]+k*f-[0,.12,0]),hw))
    k=P[-1]-P[-min(4,len(P))]; k[1]=0; k/=np.linalg.norm(k)
    for f in(.25,.5): S.append((*(P[-1]+k*f),hw))
S=np.array(S); np.save('/tmp/S.npy',S); TS=cKDTree(S[:,[0,2]]); print('punkty schodow',len(S))
# obszar: wezly siatki do 4.2 m od schodow
idx=set()
for x,y,z,w in S[::2]:
    i0,i1=int((x-4.4+1024)*2),int((x+4.4+1024)*2)+1; k0,k1=int((z-4.4+1024)*2),int((z+4.4+1024)*2)+1
    kk,ii=np.mgrid[k0:k1,i0:i1]; idx.update((kk*N+ii).ravel().tolist())
idx=np.array(sorted(idx)); X=gx[idx%N]; Z=gx[idx//N]; d,j=TS.query(np.c_[X,Z]); s=d<4.2; idx,X,Z,d,j=idx[s],X[s],Z[s],d[s],j[s]
hb=h0.ravel()[idx].copy()
# sciezki (typ 0) jak przedtem
SC=Q[Q[:,4]==0]; TC=cKDTree(SC[:,[0,2]]); nb=TC.query_ball_point(np.c_[X,Z],3.7)
for a,l in enumerate(nb):
    if not l: continue
    c=SC[l]; dd=np.hypot(c[:,0]-X[a],c[:,2]-Z[a]); L=(c[:,1]+.22+np.maximum(0,dd-c[:,3]-.1)*2.6).min(); 
    if hb[a]>L and hb[a]-L<6: hb[a]=L
# najblizsze schody: wysokosc wazona z kilku punktow
dk,jk=TS.query(np.c_[X,Z],k=6); w=1/(dk+.05)**3; ok=abs(S[jk,1]-S[jk[:,:1],1])<1.2; w=w*ok; ys=(S[jk,1]*w).sum(1)/w.sum(1); hw=S[j,3]
cel=ys-.17; r=cel-hb                               # r>0: ziemia za nisko
podn=np.where(r>0,r*np.clip((2.6-r)/1.4,0,1),r); u=np.clip((d-hw-.35)/(3.0),0,1); g_=1-u*u*(3-2*u)
nowe=hb+podn*g_; wn=d<hw+.35; nowe[wn]=np.minimum(nowe[wn],cel[wn])
Hn=H.ravel().copy(); 
# na skraju obszaru plynnie do dotychczasowej ziemi
kr=np.clip((4.2-d)/.8,0,1); Hn[idx]=h1.ravel()[idx]*(1-kr)+nowe*kr; Hn=Hn.reshape(N,N)
# wygladzenie klinow, bez podnoszenia ponad stopnie
G=gaussian_filter(Hn,1.1); m=np.zeros(N*N,bool); m[idx[d>hw+.1]]=True; m=m.reshape(N,N); wl=np.zeros(N*N,'f4'); wl[idx]=np.clip((4.0-d)/1.0,0,1); wl=wl.reshape(N,N); Hn=np.where(m,Hn*(1-wl)+G*wl,Hn)
v=Hn.ravel(); s=d<hw+.6; v[idx[s]]=np.minimum(v[idx[s]],cel[s]+np.maximum(0,d[s]-hw[s]-.1)*.9); Hn=v.reshape(N,N)
# BUDYNKI: ziemia nie wchodzi do srodka
for nm,x0,x1,z0,z1,y,sk in(('wypozyczalnia',105.0,139.0,-274.8,-259.7,3.92,.75),):
    X2,Z2=np.meshgrid(gx,gx); dd=np.hypot(np.maximum(0,np.maximum(x0-X2,X2-x1)),np.maximum(0,np.maximum(z0-Z2,Z2-z1))); L=y+np.maximum(0,dd-1.6)*sk; mm=(dd<14)&(Hn>L); print(nm,'obnizone',mm.sum(),'max',(Hn-L)[mm].max()); Hn[mm]=L[mm]; e=(dd<16)&(dd>1.0); G=gaussian_filter(Hn,1.6); Hn[e]=G[e]
np.save('/tmp/Hn.npy',Hn)
def spr(h,n):
    q=g(h,S[:,0],S[:,2])-S[:,1]; print(n,'ziemia wzgledem stopnia: p1 %.2f med %.2f p99 %.2f max %.2f'%(*np.percentile(q,[1,50,99]),q.max())); 
spr(h1,'bylo'); spr(Hn,'jest')
gy,gx2=np.gradient(Hn,.5); st=np.hypot(gy,gx2).ravel()[idx[(d>hw+.3)]]; gy,gx2=np.gradient(h1,.5); st1=np.hypot(gy,gx2).ravel()[idx[(d>hw+.3)]]; print('nachylenie obok schodow p90/p99: bylo %.2f %.2f jest %.2f %.2f'%(*np.percentile(st1,[90,99]),*np.percentile(st,[90,99]))); print('zmienionych wezlow',(abs(Hn-h1)>.02).sum())
