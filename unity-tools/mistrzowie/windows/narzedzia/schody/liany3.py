# PNACZA I KRZAKI NA SKALACH: dosuwa do prawdziwej powierzchni skaly (z zalamaniami z kroku skaly2), a czego sie nie da, to usuwa
from wy import *
import sys,struct,collections,time
sys.argv=['x']; src=open('liany.py').read().split("for f in ('klify'")[0]; exec(src)
t0=time.time()
def Hz(x,y,z):
    M=0xffffffff; h=((x*73856093)&M)^((y*19349663)&M)^((z*83492791)&M); h=((h^(h>>13))*1274126177)&M; h^=h>>16; return (h&0xffffff)/8388607.5-1.
def Sz(x,y,z):
    i,j,k=[np.floor(q).astype(np.int64) for q in(x,y,z)]; u,v,w=x-i,y-j,z-k; u,v,w=[q*q*(3-2*q) for q in(u,v,w)]; L=lambda a,b,t:a+(b-a)*t
    return L(L(L(Hz(i,j,k),Hz(i+1,j,k),u),L(Hz(i,j+1,k),Hz(i+1,j+1,k),u),v),L(L(Hz(i,j,k+1),Hz(i+1,j,k+1),u),L(Hz(i,j+1,k+1),Hz(i+1,j+1,k+1),u),v),w)
def Prz(p):
    o=np.zeros_like(p); a=.52; f=.24; h1=lambda i,b,c: 1. if Hz(np.int64(i),np.int64(b),np.int64(c))>0 else -1.
    for i in range(4):
        px,py,pz=p[:,0]*f,(p[:,1]*1.55+p[:,0]*.22)*f,p[:,2]*f; r=1-2*np.abs(Sz(px+91.7,py+13.1,pz+7.3)); o[:,0]+=a*(Sz(px+3.1,py+47.2,pz+11.9)*.7+r*.45*h1(i,5,9)); o[:,1]+=a*.55*Sz(px+71.3,py+5.7,pz+31.1); o[:,2]+=a*(Sz(px+17.9,py+23.3,pz+53.7)*.7+r*.45*h1(i,7,3)); f*=2.15; a*=.47
    return o
k=probki(glb(U+'Modele/skaly/klify.glb'),2.2); D=np.frombuffer(open('/tmp/drogi_punkty.bytes','rb').read()[4:],'<f4').reshape(-1,3); S=np.array([1,.55,1]); od,_=cKDTree(D*S).query(k*S,distance_upper_bound=30,workers=-1); w=np.clip((od-1.7)/2.5,0,1); w=w*w*(3-2*w)*(1-np.clip((od-20)/8,0,1)); w[~np.isfinite(od)]=0; z=w>0; k[z]+=Prz(k[z].astype(float))*w[z,None]; print('klif',len(k),'przesunietych',z.sum(),round(time.time()-t0))
PK=np.concatenate([k,probki(glb(U+'Modele/skaly/skany_na_klifach.glb'),3.),probki(glb(U+'Modele/skaly/skaly_wodospadow.glb'),3.)]); T=cKDTree(PK); print('punktow',len(PK),round(time.time()-t0))
LI=open('/tmp/rozmieszczenie_roslin2.csv').read().split('\n'); out=[LI[0]]; li=[l.split(';') for l in LI[1:] if l.count(';')==5]; A=np.array([[float(x) for x in l[1:]] for l in li]); N_=np.array([l[0] for l in li]); usun=np.zeros(len(li),bool); us=collections.Counter(); po=collections.Counter(); xz=cKDTree(PK[:,[0,2]])
def odl(Q): d,_=T.query(Q,distance_upper_bound=4.,workers=-1); te=np.abs(Q[:,1]-g(Hn,Q[:,0],Q[:,2])); return np.minimum(np.minimum(d,te),4.)
for kn in('liany_1','liany_2'):
    G=[x for x in glb(U+'Modele/rosliny/%s.glb'%kn) if x[0].endswith('LOD0')]; V=np.concatenate([v for n,m,v,t in G if 'lis' in m]); V=V[rng.choice(len(V),36,replace=False)]; s=np.where(N_==kn)[0]; B=A[s].copy(); naj=np.full(len(s),9.); zle=np.zeros(len(s)); start=None
    for sk in(1.,.72,.55):
        for ka in [0]+list(range(20,360,20)):
            for ps in(0.,-.35):
                X=A[s]; o=np.radians(X[:,3]+ka); W=V[None]*(X[:,4]*sk)[:,None,None]; W[:,:,2]+=ps; c,q=np.cos(o)[:,None],np.sin(o)[:,None]; Q=np.stack([X[:,0,None]+W[:,:,0]*c+W[:,:,2]*q,X[:,1,None]+W[:,:,1],X[:,2,None]-W[:,:,0]*q+W[:,:,2]*c],2); d=odl(Q.reshape(-1,3)).reshape(len(s),-1); koszt=np.minimum(d,2.5).mean(1)+(.10 if sk<1 else 0)+(.12 if sk<.6 else 0)+(.02 if ka else 0)
                if start is None: start=d.mean(1).copy()
                le=koszt<naj; naj[le]=koszt[le]; zle[le]=(d[le]>1.1).mean(1); B[le,3]=(X[le,3]+ka)%360; B[le,4]=X[le,4]*sk; B[le,0]=X[le,0]+ps*np.sin(o[le]); B[le,2]=X[le,2]+ps*np.cos(o[le])
    A[s]=B; u=(naj>.95)|(zle>.30); usun[s[u]]=True; print(kn,'przed',np.percentile(start,[25,50,75,90]).round(2),'po',np.percentile(naj[~u],[25,50,75,90,99]).round(2),'usunieto',u.sum(),'z',len(s),round(time.time()-t0))
# reszta roslin ladowych: stoi na ziemi albo na skale, nie obok
lad=np.array([n[:3] in('krz','pap','ban','pal','dz_','tra','aka','bao','s_n','s_s','s_k') and not n.startswith('trawa_morska') for n in N_])&(A[:,1]>.6); ii=np.where(lad)[0]; te=g(Hn,A[ii,0],A[ii,2]); d,jj=T.query(A[ii,:3],distance_upper_bound=3,workers=-1); w=(np.minimum(d,np.abs(A[ii,1]-te))>.40)&(A[ii,1]>te); print('ladowych',len(ii),'wisi',w.sum())
ds=0
for i,t_,dd,j in zip(ii[w],te[w],d[w],jj[w]):
    y=A[i,1]; q=xz.query_ball_point(A[i,[0,2]],.45); h=PK[q,1] if q else np.array([]); h=h[h<y+.2]; b=max(t_,h.max() if len(h) else -99); 
    if dd<2.2 and dd<y-b: A[i,:3]=PK[j]-[0,.05,0]; ds+=1
    elif y-b>5: usun[i]=True; us[N_[i]]+=1
    else: A[i,1]=b-.06; po[N_[i]]+=1
print('dosuniete do skaly',ds,'opuszczone',sum(po.values()),dict(po.most_common(8)),'usuniete',dict(us.most_common(8)))
for l,a,u in zip(li,A,usun):
    if not u: out.append('%s;%.2f;%.2f;%.2f;%.1f;%.3f'%(l[0],*a))
open('/tmp/rozmieszczenie_roslin3.csv','w').write('\n'.join(out)); print('roslin',len(li),'->',len(out)-1,round(time.time()-t0))
