"""siatka z gry -> zamknieta bryla Manifold (dziury zatkane scianami, ktore potem znikaja) i z powrotem"""
import numpy as np,manifold3d as m3
def spaw(V,eps=1e-5):
    _,f,inv=np.unique(np.round(V/eps).astype(np.int64),axis=0,return_index=True,return_inverse=True); return f,inv.ravel()
def petle(t):
    """petle otwartych krawedzi (kierunek przeciwny do trojkatow)"""
    e=np.vstack([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]); k=e[:,0].astype(np.int64)*(t.max()+1)+e[:,1]; r=e[:,1].astype(np.int64)*(t.max()+1)+e[:,0]
    u,c=np.unique(k,return_counts=True); cnt=dict(zip(u.tolist(),c.tolist())); wolne={}
    # ile razy krawedz (a,b) nie ma przeciwnej (b,a)
    n=0; B=int(t.max()+1)
    for kk,cc in cnt.items():
        a,b=divmod(kk,B); d=cc-cnt.get(b*B+a,0)
        if d>0: wolne.setdefault(b,[]).extend([a]*d); n+=d
    L=[]; zle=0
    while wolne:
        s=next(iter(wolne)); p=[s]
        while True:
            l=wolne.get(p[-1])
            if not l: zle+=1; break
            q=l.pop(); 
            if not l: del wolne[p[-1]]
            if q in p:
                i=p.index(q); L.append(p[i:]); p=p[:i+1]
                if len(p)==1 and p[0] not in wolne: break
                if p[-1] not in wolne: break
            else: p.append(q)
    return L,n,zle
def bryla(V,P,T,idn=None):
    """V polozenia, P wlasnosci na wierzcholek, T trojkaty -> Manifold; face_id>=len(T) to zaslepki"""
    f,inv=spaw(V); t=inv[T]; ok=(t[:,0]!=t[:,1])&(t[:,1]!=t[:,2])&(t[:,0]!=t[:,2]); ids=np.flatnonzero(ok); T=T[ok]; t=t[ok]
    L,n,zle=petle(t); Vw=V[f]; nV=[V]; nP=[P]; c=len(V); nT=[T]; rep=f   # rep: wierzcholek spawany -> ktorys oryginalny
    mf=[];mt=[]
    g=inv!=np.arange(len(V)) ; frm=np.flatnonzero(rep[inv]!=np.arange(len(V))); mf.append(frm); mt.append(rep[inv[frm]])
    nF=[]; LF=[]
    for li,l in enumerate(L):
        if len(l)<3: continue
        a=rep[np.array(l)]; q=P[a].copy(); q[:,3:]=q[0,3:]; i0=c; nV.append(V[a]); nP.append(q); mf.append(np.arange(c,c+len(a))); mt.append(a); c+=len(a); i=np.arange(i0,i0+len(a))   # kolor jak na brzegu, normalne z sasiedztwa
        if len(l)==3: f=i[None]
        else: s=V[a].mean(0); n=q[:,:3].mean(0); n/=max(1e-9,np.linalg.norm(n)); nV.append(s[None]); nP.append(np.r_[n,q[0,3:]][None]); f=np.stack([i,np.roll(i,-1),np.full(len(i),c)],1); c+=1
        nT.append(f); nF.append(np.full(len(f),10**7+li)); X=V[a]; X0=X.mean(0); LF.append((li,float(np.linalg.norm(np.cross(X-X0,np.roll(X,-1,0)-X0),axis=1).sum()/2),X0))
    VV=np.vstack(nV); PP=np.vstack(nP); TT=np.vstack(nT); fid=np.concatenate([ids]+nF)
    M=m3.Mesh64(vert_properties=np.hstack([VV,PP]).astype(np.float64),tri_verts=TT.astype(np.uint64),merge_from_vert=np.concatenate(mf).astype(np.uint64),merge_to_vert=np.concatenate(mt).astype(np.uint64),face_id=fid.astype(np.uint64),**({} if idn is None else dict(run_index=np.array([0,3*len(TT)],np.uint64),run_original_id=np.array([idn],np.uint32))))
    return m3.Manifold(M),dict(petli=len(L),otwarte=n,zle=zle,pole={i:a for i,a,_ in LF},sr={i:x for i,_,x in LF},petle=L,rep=rep,najdluzsze=sorted((len(l) for l in L))[-6:])
if __name__=='__main__':
    import pickle; from ciecie import w_aucie,nor_aucie
    for p in('klasyk_star_zielony','klasyk_star_pomaranczowy','klasyk_syrena_niebieska','klasyk_zuk_bus'):
        N=pickle.load(open(f'nowe_{p}.pkl','rb')); x=[x for x in N if x['name']==p+'_korpus'][0]; V=w_aucie(x); P=np.hstack([nor_aucie(x),x['mesh']['uv']]); M,r=bryla(V,P,x['mesh']['tri'][0]); print(p,M.status(),r['petli'],sorted(((round(a,4),np.round(r['sr'][i],2).tolist(),len(r['petle'][i])) for i,a in r['pole'].items()),key=lambda q:-q[0])[:26],'obj',round(M.volume(),3),'tri',M.num_tri())
