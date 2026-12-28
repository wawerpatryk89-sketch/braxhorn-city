import sys; sys.argv=['x','/home/claude/ph/przystan.glb']; exec(open('/home/claude/ph/rob/czesci.py').read().split("if __name__")[0])
import json
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
KOL=('turkus','bialy','zolty','czern_mat','limonka','pomarancz','czerwony','lina','but_nieb','granat','lakier','ziemia','lisc_dom','deska','plotno','stal')
def skl(nazwa,mat=KOL):
    W=[]
    for i,x in enumerate(N):
        if x.get('name')!=nazwa or 'mesh' not in x: continue
        t=np.array(x.get('translation',[0,0,0]))
        for k,p in enumerate(j['meshes'][x['mesh']]['primitives']):
            m=j['materials'][p['material']]['name']
            if m not in mat: continue
            P=(acc(p['attributes']['POSITION'])+t)*[-1,1,1]; I=acc(p['indices']).reshape(-1,3).astype(int); _,u=np.unique(np.round(P,3),axis=0,return_inverse=True); u=u.ravel(); T=u[I]; n=u.max()+1; g=coo_matrix((np.ones(len(T)*2),(np.r_[T[:,0],T[:,1]],np.r_[T[:,1],T[:,2]])),shape=(n,n)); c,l=connected_components(g,directed=False); L=l[T[:,0]]
            for q in range(c):
                Q=P[I[L==q].ravel()]
                if len(Q): W.append((m,k,len(Q)//3,np.round(Q.min(0),3).tolist(),np.round(Q.max(0),3).tolist()))
    return W
if __name__=='__main__':
    R={}
    for b in ('kasa','budynek_powitalny','wypozyczalnia_jeepow'):
        W=skl(b); R[b]=W; from collections import Counter; print(b,Counter((w[0],w[2]) for w in W))
    json.dump(R,open('/home/claude/ph/sloty.json','w'))
    for b in R:
        print('==',b)
        for w in sorted((w for w in R[b] if w[0]=='deska'),key=lambda w:(w[3][0],w[3][1])): print('deska',w[3],w[4])
