from wy import *
from prz import Kol
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
import pickle
from scipy.spatial import cKDTree
Hn=np.load('/tmp/Hn2.npy'); K=Kol(['kolizje_klify','kolizje_skany_na_klifach','kolizje_skaly_wodospadow'],['']); W=[]
for f in('8_dojscia_i_wieze','9_skoki_i_nowe_miejsca'):
    for nm,m,v,t in glb(U+'Modele/budowle/'+f+'.glb'):
        if not nm.endswith('_LOD0') or not any(q in nm for q in('schody_n','schodki','kladka','widok','podest','wieza_wid')) or 'lina' in m: continue
        _,inv=np.unique(v.round(3),axis=0,return_inverse=True); inv=inv.ravel(); T=inv[t]; n=inv.max()+1; c=connected_components(coo_matrix((np.ones(len(T)*2),(np.r_[T[:,0],T[:,1]],np.r_[T[:,1],T[:,2]])),shape=(n,n)),directed=False)[1][inv]; o=np.argsort(c); g_=np.split(o,np.flatnonzero(np.diff(c[o]))+1); r=0;mx=0
        TT=cKDTree(v[:,[0,2]])
        for q in g_:
            p=v[q]; lo,hi=p.min(0),p.max(0); s=hi-lo
            if s[1]<1.6 or max(s[0],s[2])>.55: continue
            low=p[p[:,1]<lo[1]+.12]; x,z=low[:,0].mean(),low[:,2].mean(); nb=TT.query_ball_point((x,z),.45)
            if (v[nb,1]<lo[1]-.25).any(): continue
            gr=float(g(Hn,x,z)); y=[a for a in K.y(x,z) if a<lo[1]+.8]; gr=max([gr]+y) if gr<lo[1]+1 else gr
            if lo[1]-gr>.12: r+=1; mx=max(mx,lo[1]-gr); sz=np.ptp(low[:,[0,2]],axis=0).max(); W.append((x,lo[1],z,gr,max(.1,min(sz,.3)),nm))
        if r: print(nm,m,'wiszacych slupow',r,'najwyzej nad ziemia %.1f'%mx)
pickle.dump(W,open('/tmp/slupy.pkl','wb')); print(len(W))
