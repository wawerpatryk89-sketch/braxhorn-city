import pickle,numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
K=1.2944
def skladowe(v,t,eps=1e-4):
    """numer skladowej (po zespawaniu polozen) dla kazdego trojkata"""
    q=np.round(v/eps).astype(np.int64); _,inv=np.unique(q,axis=0,return_inverse=True); inv=inv.ravel(); T=inv[t]
    n=inv.max()+1; A=coo_matrix((np.ones(len(T)*2),(np.r_[T[:,0],T[:,1]],np.r_[T[:,1],T[:,2]])),shape=(n,n)); _,l=connected_components(A,directed=False)
    return l[T[:,0]]
if __name__=='__main__':
    import sys
    for a,ms in (('E7',('Body','Windows','Cockpit','Dashboard')),('SHOOTING_BRAKE_GT',('Body','Windows','Cockpit')),('S9',('Body','Glass','Cabin','Dash'))):
        N=pickle.load(open(f'auta/{a}.pkl','rb')); print('=====',a)
        for nm in ms:
            x=[x for x in N if x['name']==nm and 'LOD1' not in x['path']][0]; V=(x['mesh']['v']@x['W'][:3,:3].T+x['W'][:3,3])/K
            for q,t in zip(x['mats'],x['mesh']['tri']):
                l=skladowe(V,t)
                for c in np.unique(l):
                    P=V[np.unique(t[l==c])]; lo,hi=P.min(0),P.max(0)
                    if hi[0]<-.40 and hi[2]>-.75 and lo[2]<1.1 and lo[2]>-1.0 : print('  %-9s %-12s n=%5d x[%.2f %.2f] y[%.2f %.2f] z[%.2f %.2f]'%(nm,q['name'][:12],(l==c).sum(),lo[0],hi[0],lo[1],hi[1],lo[2],hi[2]))
