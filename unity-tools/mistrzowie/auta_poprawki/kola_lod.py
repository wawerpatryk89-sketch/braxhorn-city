import pickle,re,glob,os,sys,numpy as np
from okraglosc import sub,kat
K=1.2944
def poziom(x):
    m=re.search(r'_LOD([0-9])$',x['name']); 
    if m: return int(m.group(1))
    return 1 if 'LOD1' in x['path'] else 0
KOLO=re.compile(r'^Wheel[ _]?(FL|FR|RL|RR)$|^(Front|Rear) (left|right) wheel assembly$')
def kola(N):
    """{(kolo, poziom): [indeksy siatek]}"""
    out={}
    for i,x in enumerate(N):
        j=x['parent'] if x.get('mesh') else -1
        if not x.get('mesh') or not x['active']: continue
        k=i
        while k>=0 and not KOLO.match(N[k]['name']): k=N[k]['parent']
        if k>=0: out.setdefault((k,poziom(x)),[]).append(i)
    return out
if __name__=='__main__':
    for fol in sys.argv[1:]:
        for f in sorted(glob.glob(f'{fol}/*.pkl')):
            N=pickle.load(open(f,'rb')); d={}
            for (k,l),ii in kola(N).items():
                P=[N[i]['mesh']['v']@N[i]['W'][:3,:3].T+N[i]['W'][:3,3] for i in ii]; c=N[k]['W'][1:3,3]
                r=kat(np.vstack(P)[:,1:3]-c); t=sum(sum(map(len,N[i]['mesh']['tri'])) for i in ii)
                d.setdefault(l,[]).append((r[2],r[1],t))
            print(os.path.basename(f)[:45].ljust(46),{l:'splaszcz %.1f mm, bok %.0f st, tri %d'%(max(a[0] for a in v),max(a[1] for a in v),max(a[2] for a in v)) for l,v in sorted(d.items())})
