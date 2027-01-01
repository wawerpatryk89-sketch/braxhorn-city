import sys,re,pickle,numpy as np,shapely,shapely.geometry as sg
from ciecie import *; from nowe_drzwi import otworz_nowe
from scipy.spatial import cKDTree
def do_wezla(W,g):
    A=W[:3,:3]; Ai=np.linalg.inv(A); n=g['n']@A; n/=np.maximum(1e-9,np.linalg.norm(n,axis=1))[:,None]; return dict(name='',v=(g['v']*K-W[:3,3])@Ai.T,n=n,uv=g['uv'],tri=g['tri'])
def uvz(x): return x['mesh']['uv'] if x['mesh']['uv'] is not None else np.zeros((len(x['mesh']['v']),2))
POL=[(.725,.205),(.725,.66),(.70,.69),(.68,.76),(.655,.82),(.62,.865),(.57,.893),(.50,.899),(.40,.901),(.25,.905),(0,.917),(-.25,.932),(-.50,.947),(-.555,.952),(-.60,.905),(-.635,.86),(-.647,.81),(-.635,.76),(-.60,.70),(-.50,.555),(-.42,.44),(-.375,.395),(-.40,.368),(-.25,.295),(-.15,.245),(-.07,.205)]
def graphite():
    N=[dict(x) for x in pickle.load(open('auta/GRAPHITE.pkl','rb'))]; pol=sg.Polygon(POL); pv={}
    for i,x in enumerate(N):
        if x['name'].startswith('BX_DoorPivot_') and 'LOD1' not in x['path']: pv[x['name'][-2:]]=i
    r0=N[pv['FL']]['parent']; nad={x['name']:i for i,x in enumerate(N) if x.get('mesh') and 'LOD1' not in x['path'] and x['parent'] not in pv.values()}
    grupy={}
    for zn,p in pv.items():
        for i,x in enumerate(N):
            if x['parent']==p and x.get('mesh'): print('  stare drzwi',zn,x['name'],[q['name'][:14] for q in x['mats']],sum(map(len,x['mesh']['tri'])),'w nadwoziu' if x['name'] in nad else 'TYLKO W DRZWIACH'); grupy.setdefault(x['name'],[]).append((zn,i))
    wyn={'FL':{},'FR':{}}; br={'FL':[],'FR':[]}
    for nm,gr in grupy.items():
        b=nad.get(nm); ms=N[gr[0][1]]['mats']; full=Siatka(len(ms)); zost=Siatka(len(ms)); dr={'FL':Siatka(len(ms)),'FR':Siatka(len(ms))}
        src=[i for _,i in gr]+([b] if b is not None else [])
        for j in range(len(ms)):
            vv=[];nn=[];uu=[];tt=[];c=0
            for i in src:
                x=N[i]; t=x['mesh']['tri'][j]
                if not len(t): continue
                vv.append(w_aucie(x));nn.append(nor_aucie(x));uu.append(uvz(x));tt.append(t+c);c+=len(vv[-1])
            if not tt: continue
            V=np.vstack(vv);Nn=np.vstack(nn);U=np.vstack(uu);T=np.vstack(tt)
            szklo=bool(re.search('glass|szk|szyb',nm+ms[j]['name'],re.I))
            for s,zn in((-1,'FL'),(1,'FR')):
                f=V[T][:,:,0].mean(1)*s>.50
                XC=.685
                if szklo:   # cala przednia szyba boczna jedzie z drzwiami
                    P=V[T][:,:,2].mean(1); w=f&(P>-.72)&(P<.75); dr[zn].dodaj(j,V,Nn,U,T[w]); T=T[~w]; continue
                # lusterko: bryla wystajaca poza poszycie
                C=V[T].mean(1); lus=f&(np.abs(C[:,0])>.905)&(C[:,1]>.80)&(C[:,1]<1.03)&(C[:,2]>.25)&(C[:,2]<.50)&(C[:,1]>.86-(np.abs(C[:,0])-.9)*.3)
                dr[zn].dodaj(j,V,Nn,U,T[lus]); T=T[~lus]; f=f[~lus]
                o=len(V); v3,n3,u3,zt,pt=plaszczyzna(V,Nn,U,T,0,XC,s); V=np.vstack([V,v3]);Nn=np.vstack([Nn,n3]);U=np.vstack([U,u3]); T=np.vstack([zt,pt])+o; f=np.zeros(len(T),bool); f[:len(zt)]=True
                v2,n2,u2,w,z=tnij(V,Nn,U,T[f],pol); dr[zn].dodaj(j,v2,n2,u2,w); a_,b_=brzeg(v2,w,pol)
                if len(a_) and 'nadwozie' in nm: br[zn].append((a_,b_,j))
                o=len(V); V=np.vstack([V,v2]);Nn=np.vstack([Nn,n2]);U=np.vstack([U,u2]); T=np.vstack([T[~f],z+o])
            zost.dodaj(j,V,Nn,U,T)
        wyn['FL'][nm]=(dr['FL'],ms);wyn['FR'][nm]=(dr['FR'],ms)
        if b is not None: wyn.setdefault('nad',{})[nm]=(zost,b)
    for s,zn in((-1,'FL'),(1,'FR')):
        for a_,b_,j in br[zn]:
            # tylko zewnetrzna krawedz poszycia
            m=(a_+b_)/2; kt=cKDTree(m[:,[2,1]]); mx=np.array([np.abs(m[q,0]).max() for q in kt.query_ball_point(m[:,[2,1]],.025)]); ok=np.abs(m[:,0])>mx-.02; a1,b1=a_[ok],b_[ok]; sr=np.array(pol.centroid.coords[0])
            # kolor ze skory: UV punktu na krawedzi
            for cel,wg,zw_ in(('d',.10,-1),('n',.15,1)):
                v,nz,id0,zw=sciana(a1,b1,wg,s,sr); od=np.where(zw*zw_>=0,1,-1); n4=np.repeat(nz*od[:,None],4,0)
                T=np.vstack([np.where((od>0)[:,None],np.stack([id0,id0+1,id0+3],1),np.stack([id0,id0+3,id0+1],1)),np.where((od>0)[:,None],np.stack([id0+1,id0+2,id0+3],1),np.stack([id0+1,id0+3,id0+2],1))])
                nm=[k for k in wyn['nad'] if 'nadwozie' in k][0]; S=wyn[zn][nm][0] if cel=='d' else wyn['nad'][nm][0]
                # uv najblizszego punktu poszycia
                SV=np.vstack(S.v); SU=np.vstack(S.u); d,ix=cKDTree(SV).query(np.repeat(np.stack([a1,b1],1),2,1)[:, [0,2,3,1]].reshape(-1,3)); S.dodaj(j,v,n4,SU[ix],T)
            print('  ',zn,'krawedz',ok.sum(),'z',len(ok))
    usun=[]
    for nm,(S,b) in wyn['nad'].items():
        g=S.gotowa(); m=do_wezla(N[b]['W'],g) if g else dict(v=np.zeros((0,3)),n=np.zeros((0,3)),uv=np.zeros((0,2)),tri=[np.zeros((0,3),int)]*len(N[b]['mats'])); m['name']=nm; N[b]['mesh']=m; N[b]['zmieniona']=True
    for zn,p in pv.items():
        for i,x in enumerate(N):
            if x['parent']==p: x['active']=False; x['usuniety']=True
        N[p]['name']='STARY_'+N[p]['name']; N[p]['usuniety']=True
        s=-1 if zn=='FL' else 1; ks=np.vstack([np.vstack([q[0],q[1]]) for q in br[zn]]); prz=ks[(ks[:,2]>.70)]; R=N[r0]['W']; sk=np.linalg.norm(R[:3,:3],axis=0); W=np.eye(4); W[:3,:3]=np.eye(3)*sk; W[:3,3]=np.array([s*(np.abs(prz[:,0]).max()-.035),.55,.712])*K
        q=len(N); N.append(dict(name='BX_DoorPivot_'+zn,W=W,L=np.linalg.inv(R)@W,parent=r0,active=True,path=N[r0]['path']+'/BX_DoorPivot_'+zn,tid=-1000-q,nowy=True)); print('   zawias',zn,np.round(W[:3,3]/K,3))
        for nm,(S,ms) in wyn[zn].items():
            g=S.gotowa()
            if g is None: continue
            m=do_wezla(W,g); m['name']=nm+'_drzwi_'+zn; N.append(dict(name=nm+'_drzwi_'+zn,W=W.copy(),L=np.eye(4),parent=q,active=True,path=N[q]['path']+'/'+nm,tid=-5000-len(N),mesh=m,mats=ms,ren=True,nowy=True,zrodlo=nm))
    return N
def petle(v,t):
    q=np.round(v/2e-4).astype(np.int64); _,f,inv=np.unique(q,axis=0,return_index=True,return_inverse=True); T=inv.ravel()[t]; T=T[(T[:,0]!=T[:,1])&(T[:,1]!=T[:,2])&(T[:,0]!=T[:,2])]
    e=np.vstack([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]); u,ix,cn=np.unique(np.sort(e,1),axis=0,return_index=True,return_counts=True); e=e[ix[cn==1]]
    nast={}; 
    for a,b in e.tolist(): nast.setdefault(a,[]).append(b)
    out=[]; 
    while nast:
        a=next(iter(nast)); p=[a]; 
        while True:
            l=nast.get(p[-1]); 
            if not l: break
            b=l.pop(); 
            if not nast[p[-1]]: del nast[p[-1]]
            if b==a: out.append((f[p],True)); break
            p.append(b)
            if len(p)>4000: break
        else: pass
        if p[-1]!=a and (not out or out[-1][0][0]!=f[p[0]]): out.append((f[p],False))
    return out
def metalik(maks=.22):
    N=[dict(x) for x in pickle.load(open('auta/ROADSTER_METALIK.pkl','rb'))]; ile=0
    LT=cKDTree(np.vstack([w_aucie(x) for x in N if x.get('mesh') and 'LOD1' not in x['path'] and 'body panels' in x['name']]))
    for x in N:
        if not x.get('mesh') or 'LOD1' in x['path']: continue
        if 'Body trim' in x['name']:   # skrawki tapicerki wklejone w lakier
            V=w_aucie(x); t=x['mesh']['tri'][0]; l=skladowe(V,t,2e-4); u_,cn=np.unique(l,return_counts=True); wyrzuc=[]
            for k in u_:
                T=t[l==k]; P=V[np.unique(T)]
                if np.linalg.norm(np.ptp(P,axis=0))<.13 and np.percentile(LT.query(P)[0],90)<.006: wyrzuc.append(k)
            z=~np.isin(l,wyrzuc); print('   skrawki usuniete',len(wyrzuc),'trojkatow',(~z).sum(),'z',len(t),x['path'][-40:])
            x['mesh']=dict(x['mesh']); x['mesh']['tri']=[t[z]]; x['zmieniona']=True; continue
        if 'body panels' not in x['name']: continue
        V=w_aucie(x); nn=nor_aucie(x); uv=uvz(x); tri=list(x['mesh']['tri']); lat=0; dl=[]
        for j,t in enumerate(tri):
            V2=[V];N2=[nn];U2=[uv];T2=[t]; c=len(V)
            for p,zam in petle(V,t):
                if len(p)<3: continue
                P=V[p]; ob=np.linalg.norm(P-np.roll(P,-1,0),axis=1); L=ob[:-1].sum()+(ob[-1]); dl.append(L)
                if L>maks or (not zam and ob[-1]>.05): continue
                m=P.mean(0); n=nn[p].mean(0); n/=max(1e-9,np.linalg.norm(n)); k=len(p); i=np.arange(k); T=np.stack([(i+1)%k,i,np.full(k,k)],1)+c
                A=np.vstack([P,m]); g=np.cross(A[T[:,1]-c]-A[T[:,0]-c],A[T[:,2]-c]-A[T[:,0]-c]); T=np.where(((g@n)<0)[:,None],T[:,::-1],T)
                V2.append(A);N2.append(np.vstack([nn[p],n]));U2.append(np.vstack([uv[p],uv[p].mean(0)]));T2.append(T);c+=k+1;lat+=1
            V,nn,uv,tri[j]=np.vstack(V2),np.vstack(N2),np.vstack(U2),np.vstack(T2)
        m=do_wezla(x['W'],dict(v=V,n=nn,uv=uv,tri=tri)); m['name']=x['mesh']['name']; x['mesh']=m; x['zmieniona']=True; ile+=lat; print('  ',x['path'][-60:],'latek',lat,'petli',len(dl),'dlugosci',np.round(np.percentile(dl,[50,90,99,100]),3))
    return N
def gran():
    N=pickle.load(open('nowe_GRAN_COUPE.pkl','rb')); N=[dict(x) for x in N]
    pv={x['name'][-2:]:i for i,x in enumerate(N) if x['name'].startswith('BX_DoorPivot_') and 'LOD1' not in x['path']}
    def przepnij(i,zn): N[i]['przepiety']=N[i]['path']; N[i]['L']=np.linalg.inv(N[pv[zn]]['W'])@N[i]['W']; N[i]['parent']=pv[zn]
    for i in range(len(N)):
        x=N[i]
        if 'LOD1' in x['path']: continue
        if x['name'].startswith('window-front.l'): przepnij(i,'FL')
        if x['name'].startswith('rearview-mirror') and '.r_' in x['name']: przepnij(i,'FR')
        if x['name'].startswith('interior-door-panel'):
            m=x['mesh']; V=w_aucie(x); t=m['tri'][0]; L=V[t][:,:,0].mean(1)<0
            for zn,f in(('FL',L),('FR',~L)):
                S=Siatka(1); S.dodaj(0,V,nor_aucie(x),uvz(x),t[f]); W=N[pv[zn]]['W']; g=do_wezla(W,S.gotowa()); g['name']='boczek_'+zn
                N.append(dict(name='boczek_drzwi_'+zn,W=W.copy(),L=np.eye(4),parent=pv[zn],active=True,path=N[pv[zn]]['path']+'/boczek',tid=-7000-len(N),mesh=g,mats=x['mats'],ren=True,nowy=True,zrodlo=x['name']))
            x['active']=False; x['usuniety']=True
    return N
if __name__=='__main__':
    for a,f in (('GRAPHITE',graphite),('ROADSTER_METALIK',metalik),('GRAN_COUPE',gran)):
        print('=====',a); pickle.dump(f(),open(f'nowe_{a}.pkl','wb'))
