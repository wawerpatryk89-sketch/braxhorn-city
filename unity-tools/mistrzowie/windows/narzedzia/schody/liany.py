from wy import *
from scipy.spatial import cKDTree
Hn=np.load('/tmp/Hn2.npy'); PK=[]
rng=np.random.default_rng(1)
def probki(G,ge=6.):
    o=[]
    for n,m,v,t in G:
        if any(q in n for q in('LOD1','LOD2','LOD3')): continue
        a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; ar=np.linalg.norm(np.cross(b-a,c-a),axis=1)/2; k=np.maximum(1,(ar*ge+rng.random(len(ar))).astype(int)); i=np.repeat(np.arange(len(t)),k); u=rng.random(len(i)); w=rng.random(len(i)); s=u+w>1; u[s]=1-u[s]; w[s]=1-w[s]; o.append(a[i]*(1-u-w)[:,None]+b[i]*u[:,None]+c[i]*w[:,None])
    return np.concatenate(o)
for f in ('klify','skany_na_klifach','skaly_wodospadow'): PK.append(probki(glb(U+'Modele/skaly/%s.glb'%f)))
PK=np.concatenate(PK); print('punktow skal',len(PK)); T=cKDTree(PK); np.save('/tmp/PK.npy',PK.astype('f4'))
L=[l.split(';') for l in open('/tmp/rozmieszczenie_roslin2.csv').read().split('\n')[1:] if l.count(';')==5]; A=np.array([[float(x) for x in l[1:]] for l in L]); N_=np.array([l[0] for l in L])
te=g(Hn,A[:,0],A[:,2]); d,i=T.query(A[:,:3]); nad=A[:,1]-te
for k in ('liany_1','liany_2'):
    s=N_==k; print(k,s.sum(),'od skaly pct',np.percentile(d[s],[10,50,75,90,95,99]).round(2),'nad ziemia pct',np.percentile(nad[s],[5,25,50,75,95]).round(2),'skala',np.percentile(A[s,4],[0,50,100]))
w=(np.minimum(d,np.abs(nad))>.5); import collections; print('wisi ponad .5',collections.Counter(N_[w]).most_common(20))
np.savez('/tmp/lian.npz',A=A,N=N_,d=d,nad=nad)
