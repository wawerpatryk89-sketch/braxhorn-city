import pickle,glob,os,numpy as np
from ciecie import *
def popraw(x,lim=-.2):
    """odwraca trojkaty, ktorych uklad wierzcholkow przeczy normalnym"""
    m=x['mesh']; 
    if m['n'] is None or not len(m['v']): return 0,0.
    V=w_aucie(x); nn=nor_aucie(x); ile=0; pole=0.; nt=[]; zn=np.sign(np.linalg.det(x['W'][:3,:3]))
    for t in m['tri']:
        if not len(t): nt.append(t); continue
        g=np.cross(V[t[:,1]]-V[t[:,0]],V[t[:,2]]-V[t[:,0]])*zn; A=np.linalg.norm(g,axis=1); sr=nn[t].mean(1); c=(g*sr).sum(1)/np.maximum(1e-14,A)/np.maximum(1e-9,np.linalg.norm(sr,axis=1)); z=(c<lim)&(A>1e-9); ile+=z.sum(); pole+=A[z].sum()/2*1e4
        t=t.copy(); t[z]=t[z][:,::-1]; nt.append(t)
    return ile,pole,nt
if __name__=='__main__':
    for f in sorted(glob.glob('auta/*.pkl')):
        N=pickle.load(open(f,'rb')); R=[]
        for x in N:
            if x.get('mesh') and x['active'] and 'LOD1' not in x['path'] and len(x['mesh']['v']):
                r=popraw(x)
                if r[0]>6 and r[1]>3: R.append((round(r[1]),r[0],sum(map(len,x['mesh']['tri'])),x['name'][:30],x['mats'][0]['f'].get('_Cull')))
        print(os.path.basename(f)[:-4],'| razem cm2',sum(r[0] for r in R),sorted(R,reverse=True)[:4])
