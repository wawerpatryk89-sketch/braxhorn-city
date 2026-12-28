# skaly wchodzace w swiatlo schodow: punkty trojkatow klifow i skanow w skrzynce nad kazdym stopniem
from wy import *
import pickle,sys,collections
from scipy.spatial import cKDTree
B=pickle.load(open('/tmp/biegi.pkl','rb')); P=[];Dd=[];Ww=[];Nn=[];Ix=[]
for k,l in B.items():
    for i,(p,d,w,t) in enumerate(l): P.append(p);Dd.append(d);Ww.append(float(w));Nn.append(k);Ix.append(i)
P=np.array(P);Dd=np.array(Dd);Ww=np.array(Ww); T=cKDTree(P)
def sprawdz(G,opis):
    zl=collections.defaultdict(lambda:[0,set(),0.])
    for n,mt,v,t in G:
        lo,hi=v.min(0),v.max(0)
        if not len(T.query_ball_point((lo+hi)/2,np.linalg.norm(hi-lo)/2+2)): continue
        a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; s=(a+b+c)/3; d,_=T.query(s,distance_upper_bound=4.5); ok=np.isfinite(d); a,b,c=a[ok],b[ok],c[ok]
        if not len(a): continue
        L=np.maximum(np.linalg.norm(b-a,axis=1),np.maximum(np.linalg.norm(c-a,axis=1),np.linalg.norm(c-b,axis=1))); m=int(np.clip(np.ceil(L.max()/.15),2,30))
        for i in range(m+1):
            for k in range(m+1-i):
                u,w=i/m,k/m; q=a*(1-u-w)+b*u+c*w; dd,j=T.query(q,distance_upper_bound=2.6); g_=np.isfinite(dd); 
                if not g_.any(): continue
                q=q[g_]; j=j[g_]; r=q-P[j]; bok=r[:,0]*Dd[j][:,0]+r[:,2]*Dd[j][:,1]; wzd=-r[:,0]*Dd[j][:,1]+r[:,2]*Dd[j][:,0]; h=r[:,1]; z=(np.abs(bok)<Ww[j]-.05)&(np.abs(wzd)<.5)&(h>.35)&(h<2.1)
                for jj,bb in zip(j[z],bok[z]): e=zl[(Nn[jj],n)]; e[0]+=1; e[1].add(Ix[jj]); e[2]=max(e[2],Ww[jj]-abs(bb))
    print(opis); 
    for (r,n),e in sorted(zl.items(),key=lambda x:-x[1][2]): print('  %s <- %s stopnie %s glebokosc %.2f m'%(r,n,(min(e[1]),max(e[1]),len(e[1])),e[2]))
    return zl
if __name__=='__main__':
    for f in('klify','skany_na_klifach'): sprawdz([x for x in glb(U+'Modele/skaly/%s.glb'%f) if 'LOD1' not in x[0] and 'LOD2' not in x[0]],f)
