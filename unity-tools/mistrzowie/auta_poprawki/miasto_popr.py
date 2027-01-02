"""Radiowozy i SPKP: czesci drzwi zostawione w nadwoziu, czesci nadwozia jezdzace z drzwiami, okragle kola z daleka -> .bytes dla BraxAutaPoprawki"""
import pickle,sys,re,numpy as np
from czesci import skladowe
import buduj
K=1.2944444
PL={'policja_bx10001':'MIASTO_POJAZD_S_U_BOWY_POLICJA_BX_10001_WORKING_joystick_veh','policja_bx10002':'MIASTO_POJAZD_S_U_BOWY_POLICJA_KOMBI_2_WORKING_joystick_vehi','spkp_bx10003':'MIASTO_POJAZD_S_U_BOWY_POLICJA_SPKP_BX_10003_WORKING_joystic'}
def V(x): return (x['mesh']['v']@x['W'][:3,:3].T+x['W'][:3,3])/K
def czesci(x):
    """(slot, maska trojkatow, dol, gora) kazdej osobnej bryly; x zawsze jako |x|"""
    v=V(x)
    for j,t in enumerate(x['mesh']['tri']):
        if not len(t): continue
        l=skladowe(v,t)
        for c in np.unique(l): m=l==c; P=v[np.unique(t[m])]; lo,hi=P.min(0),P.max(0); a=sorted((abs(lo[0]),abs(hi[0]))); yield j,m,np.array([a[0],lo[1],lo[2]]),np.array([a[1],hi[1],hi[2]]),np.sign(P[:,0].mean())
def wytnij(m,maski):
    """siatka z samych wskazanych trojkatow"""
    tri=[t[maski[j]] if j in maski else np.zeros((0,3),int) for j,t in enumerate(m['tri'])]; u=np.unique(np.concatenate([t.ravel() for t in tri])) if any(len(t) for t in tri) else np.zeros(0,int); r=np.zeros(len(m['v']),int); r[u]=np.arange(len(u))
    return dict(name=m['name'],v=m['v'][u],n=m['n'][u],uv=None if m['uv'] is None else m['uv'][u],tri=[r[t] if len(t) else np.zeros((0,3),int) for t in tri])
def przenies(N,i,wybor,piwot,opis):
    """wybor(slot,dol,gora,strona)->bool; wybrane bryly wezla i dostaja nowy wezel pod zawiasem piwot"""
    x=N[i]; masks={}
    for j,m,lo,hi,s in czesci(x):
        if wybor(j,lo,hi,s): masks[j]=masks.get(j,np.zeros(len(x['mesh']['tri'][j]),bool))|m
    if not masks: return 0
    nowa=wytnij(x['mesh'],masks); reszta={j:~masks[j] if j in masks else np.ones(len(t),bool) for j,t in enumerate(x['mesh']['tri'])}; p=N[piwot]; W=p['W']; A=np.linalg.inv(W)@x['W']
    g=dict(nowa,v=nowa['v']@A[:3,:3].T+A[:3,3],n=nowa['n']@np.linalg.inv(A[:3,:3])); g['n']=g['n']/np.maximum(1e-9,np.linalg.norm(g['n'],axis=1,keepdims=True))
    N[i]=dict(x,mesh=wytnij(x['mesh'],reszta)); nz=x['name']+opis
    N.append(dict(name=nz,W=W.copy(),L=np.eye(4),parent=piwot,active=True,path=p['path']+'/'+nz,tid=-9000-len(N),mesh=g,mats=x['mats'],ren=True,nowy=True,zrodlo=x['name'],zrodlo_i=i)); return sum(int(m.sum()) for m in masks.values())
def nadwozie(N):
    r=1; q=len(N); N.append(dict(name='BXP_nadwozie',W=N[r]['W'].copy(),L=np.eye(4),parent=r,active=True,path=N[r]['path']+'/BXP_nadwozie',tid=-8000,nowy=True)); return q
def drzwi_wezly(N,zn):
    p=[i for i,x in enumerate(N) if x['name']=='BX_DoorPivot_'+zn][0]; return p,[i for i,x in enumerate(N) if x['parent']==p and x.get('mesh') and not x.get('nowy')]
def policja(N):
    b=nadwozie(N)
    for zn in('FL','FR'):
        p,dz=drzwi_wezly(N,zn)
        for i in dz: print('  ',zn,N[i]['name'],'do nadwozia',przenies(N,i,lambda j,lo,hi,s: hi[1]<.50 and hi[2]-lo[2]>.5,b,'_prog_'+zn))
def spkp(N):
    b=nadwozie(N)
    for zn,s0 in(('FL',-1),('FR',1)):
        p,dz=drzwi_wezly(N,zn)
        for i in dz:
            n=N[i]['name']
            w=(lambda j,lo,hi,s: hi[1]<.90) if 'Czarne tworzywo' in n else (lambda j,lo,hi,s: hi[2]<.71 or (lo[2]>1.4 and hi[1]<.95)) if 'Lakier' in n else (lambda j,lo,hi,s: hi[2]<.72) if 'EPDM' in n else (lambda j,lo,hi,s: lo[2]>1.5 and lo[1]>1.5) if 'Zderzak' in n else None
            if w: print('  ',zn,n,'do nadwozia',przenies(N,i,w,b,'_nadwozie_'+zn))
        # boczek wystawal 9 cm za krawedz drzwi, w slupek: sciskamy go do szwu (z .61 -> .73)
        for i in dz:
            if 'Zderzak' not in N[i]['name']: continue
            x=N[i]; m=x['mesh']; v=m['v']@x['W'][:3,:3].T+x['W'][:3,3]; n=0
            for j,mk,lo,hi,s in czesci(x):
                if lo[2]<.66 and hi[2]>1.2 and lo[1]>.7: u=np.unique(m['tri'][j][mk]); z=v[u,2]/K; v[u,2]=(hi[2]-(hi[2]-z)*(hi[2]-.73)/(hi[2]-lo[2]))*K; n+=len(u)
            N[i]=dict(x,mesh=dict(m,v=(v-x['W'][:3,3])@np.linalg.inv(x['W'][:3,:3]).T)); print('  ',zn,'boczek',n,'punktow')
        for i,x in enumerate(list(N)):
            if 'LOD1' in x['path'] or x['parent']!=2: continue
            if x['name'] in(f'Tłoczone poszycie {s0} 217.4',f'Listwa ochronna {s0} 271'):
                N[i]=dict(x,parent=p,L=np.linalg.inv(N[p]['W'])@x['W'],przepiety=True); print('  ',zn,x['name'],'na drzwi w calosci')
            if not x.get('mesh'): continue
            n=x['name']; w=(lambda j,lo,hi,s: s==s0 and lo[0]>1.0 and lo[1]>1.7 and hi[1]<2.1 and lo[2]>1.4 and hi[2]<1.66) if n in('Karoseria | Czarne tworzywo','SPKP | Optyka biała','SPKP | Stal ciemna') else (lambda j,lo,hi,s: s==s0 and lo[2]>.70 and hi[2]<1.0 and lo[1]>1.3) if n=='SPKP | Wnęki | czerń' else None
            if w: print('  ',zn,n,'na drzwi',przenies(N,i,w,p,'_drzwi_'+zn))
def zrob(plik):
    N0=pickle.load(open(f'miasto/{PL[plik]}.pkl','rb')); N=[dict(x) for x in N0]; (spkp if plik.startswith('spkp') else policja)(N); plik.startswith('policja') and buduj.lod1(N,1.1,.0045); return N0,N
if __name__=='__main__':
    for p in PL: print('=====',p); N0,N=zrob(p); pickle.dump(N,open(f'nowe_{p}.pkl','wb')); print('  ',buduj.zapisz(N0,N,p))
