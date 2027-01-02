"""zamkniete auto widziane z boku, przodu i z gory: o ile przesunela sie blacha wzgledem oryginalu"""
import pickle,glob,sys,re,numpy as np; sys.path.insert(0,'/home/claude/work')
import okna; from ciecie import w_aucie; from klas_kola import PL
def czesci(N,p):
    V=[];T=[];c=0
    for x in N:
        if not x.get('mesh') or re.search('LOD[12]',x['name']) or 'szyb' in x['name'] or 'kolo' in x['name'] or not(x['name']==p+'_korpus' or 'blacha' in x['name']): continue
        v=w_aucie(x); V.append(v)
        for t in x['mesh']['tri']: T.append(t+c)
        c+=len(v)
    return np.vstack(V),np.vstack(T)
for p,w in PL.items():
    A=czesci(pickle.load(open(glob.glob('klasyki/'+w)[0],'rb')),p); B=czesci(pickle.load(open(f'drzwi_{p}.pkl','rb')),p); o=[]
    for nz,f in (('lewa',lambda V:np.stack([V[:,2],V[:,1],-V[:,0]],1)),('prawa',lambda V:np.stack([V[:,2],V[:,1],V[:,0]],1)),('przod',lambda V:V),('gora',lambda V:np.stack([V[:,0],V[:,2],V[:,1]],1))):
        a=f(A[0]); b=f(B[0]); lo=a.min(0)[:2]; hi=a.max(0)[:2]; ZA=okna.glebia(a,A[1],lo,hi,.005); ZB=okna.glebia(b,B[1],lo,hi,.005); d=np.abs(ZA-ZB); m=(np.abs(ZA)<8); o.append(f"{nz} {100*(d[m]>.003).mean():.2f}%")
    print(p,'blacha przesunieta o ponad 3 mm:',', '.join(o))
