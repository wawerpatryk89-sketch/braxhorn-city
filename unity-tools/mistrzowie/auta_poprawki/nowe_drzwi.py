import sys,re,pickle,numpy as np,shapely,shapely.geometry as sg,mapbox_earcut as earcut
from shapely.ops import unary_union
from ciecie import *
CFG={
 'E7':dict(glb='E7 | GLB',szew=('Body','Seam'),lakier=('Body','Argent'),wnetrze=('Cockpit',),szyby='Windows',karta=('Cockpit','Gasket'),
   lusterko=(.45,.95,.84,1.10),grub=.13,xin=.62,gora=None),
 'SHOOTING_BRAKE_GT':dict(glb='GT4 | GLB',szew=('Body','Seam'),lakier=('Body','Malachite'),wnetrze=('Cockpit',),szyby='Windows',karta=('Cockpit','Gasket'),
   lusterko=(.45,.95,.88,1.10),grub=.13,xin=.62,gora=None),
 'S9':dict(glb='S9(Clone)',szew=('Body','Cavity'),lakier=('Body','Azzurro'),wnetrze=('Cabin','EditionOne_L','EditionOne_R'),szyby=None,karta=('Body','Onyx'),nozyce=True,
   lusterko=(9,9,9,9),grub=.12,xin=.595,gora=.80),
}
def znajdz(N,nazwa,lod):
    for i,x in enumerate(N):
        if x['name']==nazwa and x.get('mesh') and (('LOD1' in x['path'])==(lod==1)): return i
def slot(x,pre):
    for j,q in enumerate(x['mats']):
        if q['name'].startswith(pre): return j
def obrys(N,c,s):
    i=znajdz(N,c['szew'][0],0); x=N[i]; V=w_aucie(x); t=x['mesh']['tri'][slot(x,c['szew'][1])]; l=skladowe(V,t); naj=None
    for k in np.unique(l):
        P=V[np.unique(t[l==k])]
        if (P[:,0]*s>0).all() and np.ptp(P[:,2])>1. and np.ptp(P[:,1])>.45 and np.ptp(P[:,2])<1.9 and np.abs(P[:,0]).max()-np.abs(P[:,0]).min()<.45:
            naj=(k,P) if naj is None or len(P)>len(naj[1]) else naj
    k,P=naj; tt=t[l==k]; pas=unary_union([sg.Polygon(q).buffer(4e-4) for q in V[tt][:,:,[2,1]]])
    zs=(P[:,2].min()+P[:,2].max())/2; tyl=P[P[:,2]<zs]; prz=P[P[:,2]>=zs]; a=tyl[tyl[:,1].argmax()][[2,1]]; b=prz[prz[:,1].argmax()][[2,1]]
    sz=pas.area/(pas.length/2)
    top=[tuple(a),(a[0],c['gora']),(b[0],c['gora']),tuple(b)] if c['gora'] else [tuple(a),tuple(b)]
    cal=unary_union([pas,sg.LineString(top).buffer(6e-4)]); g=max(getattr(cal,'geoms',[cal]),key=lambda q:q.area); pol=sg.Polygon(g.exterior).buffer(-sz/2)
    if c['szyby']:   # listwa pod szyba idzie z drzwiami
        m=N[znajdz(N,'Body',0)]; VB=w_aucie(m)
        for j,q in enumerate(m['mats']):
            if q['name'].startswith('Satin'):
                T=m['mesh']['tri'][j]; L=skladowe(VB,T)
                for kk in np.unique(L):
                    R=VB[np.unique(T[L==kk])]
                    if (R[:,0]*s>0).all() and np.ptp(R[:,1])<.12 and np.ptp(R[:,2])>1. and R[:,1].max()<1.05 and R[:,2].mean()>-.2:
                        pol=unary_union([pol,unary_union([sg.Polygon(z).buffer(3e-3) for z in VB[T[L==kk]][:,:,[2,1]]]).buffer(.008)]); pol=max(getattr(pol,'geoms',[pol]),key=lambda q:q.area); pol=sg.Polygon(pol.exterior)
    return pol.simplify(4e-4),(i,slot(x,c['szew'][1]),k,sz)
def zrob(N,a,gadaj=True):
    c=CFG[a]; N=[dict(x) for x in N]; wyn=[]; raport=[]
    r0=[i for i,x in enumerate(N) if x['name']==c['glb']][0]
    siatki=['Body']+list(c['wnetrze'])+([c['szyby']] if c['szyby'] else [])
    stan={}
    for nm in siatki:
        i=znajdz(N,nm,0); 
        if i is None: continue
        x=N[i]; m=x['mesh']; V=w_aucie(x); nn=nor_aucie(x); uv=m['uv'] if m['uv'] is not None else np.zeros((len(V),2)); stan[nm]=(i,V,nn,uv,[t for t in m['tri']])
    nowe=[]
    for s,zn in((-1,'FL'),(1,'FR')):
        karty=[]; pol,(si,sj,sk,sz)=obrys(N,c,s); duzy=pol.buffer(.02); ld=c['lusterko']; br=[]; czesci={}
        xs_hinge=None
        for nm in siatki:
            if nm not in stan: continue
            i,V,nn,uv,tri=stan[nm]; S=Siatka(len(tri)); nt=[]; 
            for j,t in enumerate(tri):
                if not len(t): nt.append(t); continue
                l=skladowe(V,t); mn=N[i]['mats'][j]['name']; zost=[]
                for k in np.unique(l):
                    tk=t[l==k]; P=V[np.unique(tk)]; lo,hi=P.min(0),P.max(0); ax=np.abs(P[:,0]); str_=(P[:,0]*s>0).all()
                    def do_drzwi(tt): S.dodaj(j,V,nn,uv,tt)
                    if nm=='Body' and mn.startswith(c['szew'][1]) and str_ and np.ptp(P[:,2])>1. and np.ptp(P[:,1])>.45 and np.ptp(P[:,2])<1.9 and ax.max()-ax.min()<.45: zost.append(tk); continue
                    if str_ and nm==c['szyby'] and pol.bounds[0]-.1<lo[2] and hi[2]<pol.bounds[2]+.1: do_drzwi(tk); raport.append((zn,nm,mn[:10],'SZYBA',len(tk))); continue
                    if str_ and nm=='Body' and ax.min()>.77 and ld[0]<lo[2] and hi[2]<ld[1] and ld[2]-.02<lo[1] and hi[1]<ld[3] and ax.max()>.95: do_drzwi(tk); raport.append((zn,nm,mn[:10],'LUSTERKO',len(tk))); continue
                    if str_ and ax.min()>c['xin'] and shapely.covers(duzy,sg.box(lo[2],lo[1],hi[2],hi[1])): do_drzwi(tk); raport.append((zn,nm,mn[:10],'cala',len(tk))); continue
                    if str_ and len(tk)<300 and np.ptp(P[:,2])<.35 and nm!='Body':   # klamki i guziki: w calosci po jednej stronie
                        if hi[1]<1.02 and ax.min()>c['xin'] and pol.contains(sg.Point((lo[2]+hi[2])/2,(lo[1]+hi[1])/2)): do_drzwi(tk)
                        else: zost.append(tk)
                        continue
                    if nm in c['wnetrze'] and not nm.startswith('Edition'):
                        ps=ax[P[:,0]*s>0]   # fotele, pasy i podloga zostaja w aucie; do drzwi ida tylko okladziny boczne
                        if str_ and (ax.min()<.56 or (hi[1]>1.1 and np.ptp(P[:,2])<.4)): zost.append(tk); raport.append((zn,nm,mn[:10],'ZOSTAJE',len(tk),np.round([ax.min(),ax.max(),lo[1],hi[1],lo[2],hi[2]],2).tolist())); continue
                    f=(V[tk][:,:,0].mean(1)*s>(c['xin'] if nm!='Body' else .62)); bb=sg.box(lo[2],lo[1],hi[2],hi[1])
                    if nm.startswith('Edition') or not f.any() or not pol.intersects(bb): zost.append(tk); continue
                    # listwy slupkow i ramy szyby: nie ciac, jesli prawie cale sa poza drzwiami
                    A=shapely.area(shapely.intersection(shapely.polygons(V[tk[f]][:,:,[2,1]]),pol)).sum(); AA=shapely.area(shapely.polygons(V[tk[f]][:,:,[2,1]])).sum()+1e-12
                    if str_ and A/AA<.12 and len(tk)<700: zost.append(tk); continue
                    v2,n2,u2,w,z=tnij(V,nn,uv,tk[f],pol)
                    if len(w):
                        S.dodaj(j,v2,n2,u2,w); raport.append((zn,nm,mn[:10],'cieta',len(w),np.round([ax.min(),ax.max(),lo[1],hi[1],lo[2],hi[2]],2).tolist()))
                        if nm in c['wnetrze'] and len(w)>40: karty+=list(brzeg(v2,w,pol))
                        if nm=='Body' and mn.startswith(c['lakier'][1]): br.append(brzeg(v2,w,pol)); skora=v2[w].reshape(-1,3)
                    # reszta wraca do nadwozia: nowe wierzcholki doklejone
                    off=len(V); V=np.vstack([V,v2]); nn=np.vstack([nn,n2]); uv=np.vstack([uv,u2]); zost+=[tk[~f],z+off]
                nt.append(np.vstack(zost) if zost else np.zeros((0,3),int))
            stan[nm]=(i,V,nn,uv,nt); czesci[nm]=S
        # grubosc drzwi i oscieze
        ba=np.vstack([q[0] for q in br]); bb_=np.vstack([q[1] for q in br]); sr=np.array(pol.centroid.coords[0]); i,V,nn,uv,nt=stan['Body']; lj=slot(N[i],c['lakier'][1])
        from scipy.spatial import cKDTree
        kp=np.vstack(karty); kt=cKDTree(kp[:,[2,1]])
        def glab(p):
            d,ix=kt.query(p[:,[2,1]],k=min(6,len(kp))); xk=np.median(np.abs(kp[ix,0]),axis=1); g=np.clip(np.abs(p[:,0])-xk,.03,.34); return np.where(d[:,0]<.12,g,c['grub'])
        for cel,wg,zwrot in (('drzwi',0.,-1),('nadwozie',.02,1)):
            v,nz,id0,zw=sciana(ba,bb_,(glab(ba)+wg,glab(bb_)+wg),s,sr); od=np.where(zw*zwrot>=0,1,-1); n4=np.repeat(nz*od[:,None],4,0)
            T=np.where((od>0)[:,None],np.stack([id0,id0+1,id0+3],1),np.stack([id0,id0+3,id0+1],1)); T2=np.where((od>0)[:,None],np.stack([id0+1,id0+2,id0+3],1),np.stack([id0+1,id0+3,id0+2],1)); T=np.vstack([T,T2]); u0=np.zeros((len(v),2))
            if cel=='drzwi': czesci['Body'].dodaj(lj,v,n4,u0,T)
            else: off=len(V); V=np.vstack([V,v]); nn=np.vstack([nn,n4]); uv=np.vstack([uv,u0]); nt[lj]=np.vstack([nt[lj],T+off])
        stan['Body']=(i,V,nn,uv,nt)
        ks=np.vstack([ba,bb_])
        # zawias: przednia krawedz, tuz pod poszyciem
        prz=ks[ks[:,2]>np.percentile(ks[:,2],88)]; zx=s*(np.abs(prz[:,0]).max()-.03); zz=float(np.median(prz[:,2]))-.012; zy=float(np.median(prz[:,1])); piv=np.array([zx,zy,zz])
        if c.get('nozyce'): piv=np.array([s*(np.abs(ks[:,0]).max()-.06),.50,.36])
        nowe.append((zn,s,piv,pol,czesci)); raport.append((zn,'zawias',np.round(piv,3).tolist(),'obrys',np.round(pol.bounds,2).tolist(),'szew mm',round(sz*1000,1),'krawedzi',len(ba)))
    def do_wezla(W,g):
        A=W[:3,:3]; Ai=np.linalg.inv(A); n=g['n']@A; n/=np.maximum(1e-9,np.linalg.norm(n,axis=1))[:,None]; return dict(name='',v=(g['v']*K-W[:3,3])@Ai.T,n=n,uv=g['uv'],tri=g['tri'])
    for nm,(i,V,nn,uv,nt) in stan.items():
        S=Siatka(len(nt)); 
        for j,t in enumerate(nt): S.dodaj(j,V,nn,uv,t)
        g=S.gotowa() or dict(v=np.zeros((0,3)),n=np.zeros((0,3)),uv=np.zeros((0,2)),tri=[np.zeros((0,3),int)]*len(nt)); m=do_wezla(N[i]['W'],g); m['name']=N[i]['mesh']['name']; N[i]['mesh']=m; N[i]['zmieniona']=True
    for zn,s,piv,pol,cz in nowe:
        R=N[r0]['W']; W=np.eye(4); W[:3,:3]=R[:3,:3]; W[:3,3]=piv*K; W=W.copy()
        sk=np.linalg.norm(R[:3,:3],axis=0); W[:3,:3]=np.eye(3)*sk   # zawias pionowy, osie auta
        p=len(N); N.append(dict(name='BX_DoorPivot_'+zn,W=W,L=np.linalg.inv(R)@W,parent=r0,active=True,path=N[r0]['path']+'/BX_DoorPivot_'+zn,tid=-1000-p,nowy=True))
        for nm,S in cz.items():
            g=S.gotowa()
            if g is None: continue
            m=do_wezla(W,g); m['name']=nm+'_drzwi_'+zn; src=N[stan[nm][0]]
            N.append(dict(name=nm+'_drzwi_'+zn,W=W.copy(),L=np.eye(4),parent=p,active=True,path=N[p]['path']+'/'+nm,tid=-5000-len(N),mesh=m,mats=src['mats'],ren=True,nowy=True,zrodlo=nm))
    if gadaj:
        for r in raport: print('  ',*r)
    return N,{zn:pol for zn,_,_,pol,_ in nowe}
def obrot_nozyce(t,lewe):
    from otworz import obrotY
    a=np.radians(65*t); c,s=np.cos(a),np.sin(a); X=np.array([[1,0,0],[0,c,-s],[0,s,c]]); y=9*min(1,t/.35); return obrotY(y if lewe else -y)@X
def otworz_nowe(N,kat=65,nozyce=False):
    N=[dict(x) for x in N]
    for i,x in enumerate(N):
        if x['name'].startswith('BX_DoorPivot_'):
            from otworz import obrotY
            a=kat if x['name'].endswith('L') else -kat; W=x['W'].copy(); W[:3,:3]=W[:3,:3]@(obrot_nozyce(kat/65,x['name'].endswith('L')) if nozyce else obrotY(a)); x['W']=W
            for y in N:
                if y['parent']==i: y['W']=W@y['L']
    return N
if __name__=='__main__':
    for a in sys.argv[1:]:
        print('=====',a); N=pickle.load(open(f'auta/{a}.pkl','rb')); N2,_=zrob(N,a); pickle.dump(N2,open(f'nowe_{a}.pkl','wb'))
