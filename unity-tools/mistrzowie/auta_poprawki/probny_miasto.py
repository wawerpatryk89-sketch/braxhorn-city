# radiowozy i SPKP: prawdziwy importer gry na modelach z wydanej wersji; zamkniete = jak bylo, otwarte = rusza sie tylko to, co ma
import sys,re,pickle,struct,os,subprocess,shutil,glob,numpy as np
from scipy.spatial import cKDTree
from probny_k6 import napis,wy,W
import probny_k6
from buduj import kwat; from miasto_popr import PL as PM; from klas_kola import PL as PK
PL={**{p:f'miasto/{f}.pkl' for p,f in PM.items()},**{p:glob.glob('klasyki/'+w)[0] for p,w in PK.items()}}
K=1.2944444; shutil.rmtree(W,ignore_errors=True); [os.makedirs(W+x) for x in('we','wy','Assets/Braxhorn/AutaPoprawki/Dane')]
for f in glob.glob('wynik/*.bytes'): shutil.copy(f,W+'Assets/Braxhorn/AutaPoprawki/Dane/')
ORG={}; probny_k6.mats.clear()
for p,f in PL.items():
    N=pickle.load(open(f,'rb')); par0=[x['parent'] for x in N]
    for suf,nz in(('','ORIGINAL '+p+' '),('_lod1','LOD1 '+p)) if p in PM else (('','KLASYK | '),):
        r=[i for i,x in enumerate(N) if x['name'].startswith(nz) and x['parent']==(0 if p in PM else -1)][0]; ids=[r]; zb={r}
        zm=True
        while zm:
            zm=False
            for i,x in enumerate(N):
                if x['parent'] in zb and i not in zb: zb.add(i); ids.append(i); zm=True
        m={i:k for k,i in enumerate(ids)}; P=[]
        with open(W+f'we/{p}{suf}.bin','wb') as o:
            o.write(napis(p)+napis(suf)+struct.pack('<i',len(ids)))
            for k,i in enumerate(ids):
                x=N[i]; L=x['L'] if k else x['W']; sk=np.linalg.norm(L[:3,:3],axis=0); b=x['name'].encode(); n=len(b); h=b''
                while n>=128: h+=bytes([n&127|128]); n>>=7
                o.write(h+bytes([n])+b+struct.pack('<i',m[x['parent']] if k else -1)+struct.pack('<10f',*L[:3,3],*kwat(L[:3,:3]/sk),*sk)); g=x.get('mesh')
                if not g: o.write(struct.pack('<i',-1)); continue
                o.write(struct.pack('<ii',len(g['tri']),len(g['v']))+g['v'].astype('<f4').tobytes())
                for j,t in enumerate(g['tri']): o.write(struct.pack('<i',t.size)+t.astype('<i4').tobytes())
                P.append((x['name'],(g['v']@x['W'][:3,:3].T+x['W'][:3,3])/K,g['tri']))
        ORG[p+suf]=P
class D(dict):
    def __missing__(s,k): return k
probny_k6.mats=D()
r=subprocess.run('cd test && dotnet build -c Release -o bin -v q 2>&1 | grep -E " error |rror\\(s\\)" | head -5; dotnet bin/test.dll '+W,shell=True,capture_output=True,text=True); print(r.stdout[-2500:],r.stderr[-800:])
def pkt(L): return np.vstack([v[np.unique(np.concatenate([t.ravel() for t in T]))] for _,v,T in L if sum(map(len,T))])
for k,P in ORG.items():
    Z=[(n,v,t) for n,_,v,t in wy(W+f'wy/{k}_zamk.bin')]; A,B=pkt(P),pkt(Z); d1=cKDTree(B).query(A)[0]*1000; d2=cKDTree(A).query(B)[0]*1000; print(k,'tri',sum(len(t) for _,_,T in P for t in T),'->',sum(len(t) for _,_,T in Z for t in T),'| zamkniete: punkty starego dalej niz 1 mm od nowego',int((d1>1).sum()),'nowego od starego',int((d2>1).sum()),'max mm',round(d2.max(),1))
    if os.path.exists(W+f'wy/{k}_otw.bin') and not k.endswith('_lod1'):
        O=wy(W+f'wy/{k}_otw.bin'); print('   rusza sie:',sorted({n[:44] for (n,_,a,_),(_,_,b,_) in zip(wy(W+f'wy/{k}_zamk.bin'),O) if len(a) and np.abs(a-b).max()>1e-3}))
