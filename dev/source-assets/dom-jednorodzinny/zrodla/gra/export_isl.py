import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
def islands(P):
    n=len(P); _,inv=np.unique(np.round(P.reshape(-1,3),5),axis=0,return_inverse=True); inv=inv.reshape(n,3); m=inv.max()+1
    _,l=connected_components(coo_matrix((np.ones(2*n),(np.r_[inv[:,0],inv[:,1]],np.r_[inv[:,1],inv[:,2]])),(m,m)),False); return l[inv[:,0]]
