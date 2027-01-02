import pickle,sys,os,struct,re,json,numpy as np,meshoptimizer as mo
from ciecie import *; from zaokr import rund; from kola_lod import kola,poziom; from okraglosc import bada,kat
import nowe_drzwi,reszta,metalik,test_zaokr
WY='/home/claude/work/wynik/'; os.makedirs(WY,exist_ok=True)
AUTA={'E7':('E7',None),'SHOOTING_BRAKE_GT':('GT4',None),'S9':('S9',None),'GRAN_COUPE':('grancoupe_bx10019',4.),'HYPER_GT':('hypergt_bx10018',6.),'GRAPHITE':('graphite_bx10014',None),
      'ROADSTER_METALIK':('metalik_bx10010',None),'VANTA_X':('vanta_bx10020',6.5),'R9_SPYDER':('r9_bx10021',6.5)}
LOD1={'GRAN_COUPE':1.5,'HYPER_GT':1.6}
TYLKO={'VANTA_X':('Forged','Gold','Bronze'),'R9_SPYDER':('Forged','Bright','Satin')}   # same felgi; opona jest juz okragla
def zaokr(N,prog,tylko=None):
    for (k,l),ii in kola(N).items():
        if l!=0: continue
        c=N[k]['W'][1:3,3]; R=max(np.hypot(*((N[i]['mesh']['v']@N[i]['W'][:3,:3].T+N[i]['W'][:3,3])[:,1:3]-c).T).max() for i in ii)
        for i in ii:
            x=N[i]; m=x['mesh']; A=x['W'][:3,:3]; v=m['v']@A.T+x['W'][:3,3]; n=m['n']@np.linalg.inv(A); n/=np.maximum(1e-9,np.linalg.norm(n,axis=1))[:,None]
            ak=[t if (tylko is None or x['mats'][j]['name'].startswith(tylko)) else np.zeros((0,3),int) for j,t in enumerate(m['tri'])]
            v2,t2,at,n2,_,d=rund(v,ak,{'uv':reszta.uvz(x)},c,R,prog=prog,norm=n); t2=[t2[j] if len(ak[j]) else t for j,t in enumerate(m['tri'])]
            if d: x['mesh']=dict(reszta.do_wezla(x['W'],dict(v=v2/K,n=n2,uv=at['uv'],tri=t2)),name=m['name'])
    return N
def lod1(N,mn,bl=.0011):
    KK=kola(N); 
    for (k,l),ii in KK.items():
        if l!=1: continue
        k0=[q for (q,ll) in KK if ll==0 and N[q]['name']==N[k]['name'] and N[q]['W'][0,3]*N[k]['W'][0,3]>0]
        if not k0: continue
        zr=KK[(k0[0],0)]
        for i in ii:
            x=N[i]; z=[q for q in zr if N[q]['name']==x['name'] and len(N[q]['mats'])==len(x['mats'])]
            if not z: print('   brak pary',x['name']); continue
            y=N[z[0]]; V=w_aucie(y); nn=nor_aucie(y); uv=reszta.uvz(y); S=Siatka(len(y['mats'])); baza=[re.sub(r'_[0-9a-f]{20,}$','',q['name']) for q in x['mats']]
            for j,t in enumerate(y['mesh']['tri']):
                jj=baza.index(re.sub(r'_[0-9a-f]{20,}$','',y['mats'][j]['name'])); stare=len(x['mesh']['tri'][jj])
                if len(t)<40: S.dodaj(jj,V,nn,uv,t); continue
                uz,iv=np.unique(t,return_inverse=True); P=V[uz].astype(np.float32).copy(); d=np.zeros(t.size,np.uint32); er=np.zeros(1,np.float32)
                n=mo.simplify(d,iv.ravel().astype(np.uint32).copy(),P,target_index_count=int(stare*mn)*3,target_error=bl,options=mo.SIMPLIFY_ERROR_ABSOLUTE,result_error=er)
                S.dodaj(jj,V,nn,uv,uz[d[:n].reshape(-1,3).astype(int)])
            x['mesh']=dict(reszta.do_wezla(x['W'],S.gotowa()),name=x['mesh']['name'])
    return N
def sciezka(N,i,kor):
    r=[]
    while i!=kor:
        p=N[i]['parent']; rod=[j for j,y in enumerate(N) if y['parent']==p and y['name0']==N[i]['name0'] and not y.get('nowy')]; r.append((N[i]['name0'],rod.index(i) if i in rod else 0)); i=p
        if i<0: return None
    return list(reversed(r))
def zapisz(N0,N,plik):
    for i,x in enumerate(N): x['name0']=N0[i]['name'] if i<len(N0) else x['name']; 
    R={}
    for i,x in enumerate(N0):
        if x['name'] in(plik+' | GLB',plik+'(Clone)'): R['']=i
        if x['name'] in('LOD1 '+plik,plik+'_LOD1(Clone)'): R['_lod1']=i
        if x['name'].startswith('ORIGINAL '+plik+' '): R['']=i      # pojazdy miasta
    st={}
    for suf,kor in R.items():
        ops=[]; par0=[x['parent'] for x in N0]
        def pod(i,P):
            while i>=0:
                if i==kor: return True
                i=P[i]
            return False
        P=[x['parent'] for x in N]; stare=lambda i:sciezka([dict(y,parent=par0[j]) for j,y in enumerate(N[:len(N0)])],i,kor)
        for i,x in enumerate(N):
            if i>=len(N0) and not x.get('mesh') and pod(i,P): ops.append(('P',x['name'],x['L'],None))
        for i,x in enumerate(N):
            if i>=len(N0) and x.get('mesh') and pod(i,P):
                src=x['zrodlo_i'] if 'zrodlo_i' in x else [j for j,y in enumerate(N0) if y['name']==x['zrodlo'] and y.get('mesh') and pod(j,par0)][0]; pv=x['parent']
                ops.append(('C',N[pv]['name'],x['name'],stare(src),x['mesh']))
        for i in range(len(N0)):
            if not pod(i,par0): continue
            x=N[i]
            if x.get('przepiety'): ops.append(('R',stare(i),N[x['parent']]['name'],x['L']))
            if x.get('przesuniety'): ops.append(('T',stare(i),x['L']))
            if x.get('usuniety'): ops.append(('D',stare(i))); continue
            if x.get('mesh') and x['mesh'] is not N0[i]['mesh'] and (x.get('zmieniony') or not(len(x['mesh']['v'])==len(N0[i]['mesh']['v']) and all(len(a)==len(b) and (a==b).all() for a,b in zip(x['mesh']['tri'],N0[i]['mesh']['tri'])))): ops.append(('M',stare(i),x['mesh'],N0[i]['mesh']))
        if not ops: continue
        f=open(WY+plik.lower()+suf+'.bytes','wb')
        def s(t): b=t.encode(); n=len(b); o=b''; 
        def st_(t):
            b=t.encode('utf-8'); n=len(b)
            while n>=128: f.write(bytes([n&127|128])); n>>=7
            f.write(bytes([n])); f.write(b)
        def sc(p): f.write(struct.pack('<i',len(p))); [ (st_(a),f.write(struct.pack('<i',k))) for a,k in p ]
        def mat(L): 
            sk=np.linalg.norm(L[:3,:3],axis=0); R=L[:3,:3]/sk; q=kwat(R); f.write(struct.pack('<10f',*L[:3,3],*q,*sk))
        def siat(m,tylko=False):
            sl=[j for j,t in enumerate(m['tri']) if len(t)] if tylko else list(range(len(m['tri']))); 
            f.write(struct.pack('<i',len(sl))); [f.write(struct.pack('<i',j)) for j in sl]; f.write(struct.pack('<i',len(m['v']))); f.write(np.hstack([m['v'],m['n'],m['uv'] if m['uv'] is not None else np.zeros((len(m['v']),2))]).astype('<f4').tobytes())
            for j in sl: f.write(struct.pack('<i',m['tri'][j].size)); f.write(m['tri'][j].astype('<i4').tobytes())
        f.write(b'BXA1'); f.write(struct.pack('<i',len(ops)))
        for o in ops:
            f.write(o[0].encode())
            if o[0]=='P': st_(o[1]); mat(o[2])
            if o[0]=='C': st_(o[1]); st_(o[2]); sc(o[3]); siat(o[4],True)
            if o[0]=='R': sc(o[1]); st_(o[2]); mat(o[3])
            if o[0]=='T': sc(o[1]); mat(o[2])
            if o[0]=='D': sc(o[1])
            if o[0]=='M': sc(o[1]); b=o[3]['v']; lo,hi=(b.min(0),b.max(0)) if len(b) else (np.zeros(3),np.zeros(3)); f.write(struct.pack('<6f',*lo,*hi)); siat(o[2])
        f.close(); st[suf or 'LOD0']={k:sum(1 for o in ops if o[0]==k) for k in 'PCRTDM'}; st[suf or 'LOD0']['MB']=round(os.path.getsize(WY+plik.lower()+suf+'.bytes')/1e6,1)
    return st
def kwat(R):
    from scipy.spatial.transform import Rotation; return Rotation.from_matrix(R).as_quat()
if __name__=='__main__':
    wyn={}
    for a in (sys.argv[1:] or AUTA):
        plik,prog=AUTA[a]; N0=pickle.load(open(f'auta/{a}.pkl','rb')); print('=====',a)
        if a in nowe_drzwi.CFG: N,_=nowe_drzwi.zrob(N0,a,False)
        elif a=='GRAPHITE': N=reszta.graphite()
        elif a=='ROADSTER_METALIK': N=metalik.metalik()
        else:
            N=zaokr([dict(x) for x in N0],prog,TYLKO.get(a)) if prog else [dict(x) for x in N0]
            if a=='GRAN_COUPE': pickle.dump(N,open('nowe_GRAN_COUPE.pkl','wb')); N=reszta.gran()
        if a in LOD1: N=lod1(N,LOD1[a])
        pickle.dump(N,open(f'nowe_{a}.pkl','wb')); st=zapisz(pickle.load(open(f'auta/{a}.pkl','rb')) if False else N0,N,plik); print('  ',st); wyn[a]=st
