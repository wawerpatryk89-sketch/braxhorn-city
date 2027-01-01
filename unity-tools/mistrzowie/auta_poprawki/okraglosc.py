import pickle,glob,os,re,sys,numpy as np
from scipy.spatial import ConvexHull
K=1.2944
def sub(x):
    v=x['mesh']['v']@x['W'][:3,:3].T+x['W'][:3,3]
    for j,t in enumerate(x['mesh']['tri']):
        if len(t): yield (x['mats'][j]['name'] if j<len(x.get('mats',[])) else '?'), v[np.unique(t)]
def kat(q):
    R=np.hypot(*q.T).max()
    try: h=ConvexHull(np.round(q,6))
    except Exception: return None
    H=q[h.vertices]; e=np.linalg.norm(H-np.roll(H,-1,0),axis=1); d=np.abs(h.equations[:,2])
    return R/K*1000,float(np.degrees(2*np.arcsin(min(1,e.max()/2/R)))),float((R-d.min())*1000/K)
def bada(N,lod):
    out={}
    for i,x in enumerate(N):
        nm=x['name']
        if not(re.match(r'(Wheel[ _]?(FL|FR|RL|RR))$',nm) or re.search('wheel assembly$',nm)): continue
        if ('LOD1' in x['path'])!=(lod==1): continue
        kids=[i]
        for j,y in enumerate(N):
            if j>i and y['parent'] in kids: kids.append(j)
        acc={}
        for j in kids:
            y=N[j]
            if y.get('mesh') and y['active'] and y.get('ren',True) and not (lod==0 and re.search('_LOD[12]$',y['name'])):
                for m,p in sub(y): acc.setdefault(m+' | '+y['name'][:22],[]).append(p[:,1:3]-x['W'][1:3,3])
        res=[]
        for m,ps in acc.items():
            r=kat(np.vstack(ps)) if sum(map(len,ps))>8 else None
            if r: res.append((r[0],r[1],r[2],m))
        out[nm]=sorted(res,reverse=True)
    return out
if __name__=='__main__':
    for fol in sys.argv[1:]:
        for f in sorted(glob.glob(f'{fol}/*.pkl')):
            N=pickle.load(open(f,'rb')); print('=====',os.path.basename(f)[:-4])
            for lod in (0,1):
                o=bada(N,lod)
                if not o: continue
                k=sorted(o)[0]
                for r,a,s,m in o[k]:
                    if r>90 and a>6.5 and s>.6: print('  LOD%d %-8s r=%.0f mm  bok=%.1f st  splaszczenie=%.1f mm  %s'%(lod,k[:8],r,a,s,m[:60]))
