"""Wycinanie drzwi po linii szwu modelu. Uklad: metry auta, x bok, y gora, z przod (Unity)."""
import pickle,numpy as np,copy,re
import shapely, shapely.geometry as sg, mapbox_earcut as earcut
from czesci import skladowe
K=1.2944
def cr2(a,b): return a[...,0]*b[...,1]-a[...,1]*b[...,0]
def w_aucie(x): return (x['mesh']['v']@x['W'][:3,:3].T+x['W'][:3,3])/K
def nor_aucie(x):
    n=x['mesh']['n'];
    if n is None: return None
    n=n@np.linalg.inv(x['W'][:3,:3]); return n/np.maximum(1e-9,np.linalg.norm(n,axis=1))[:,None]
class Siatka:
    """v,n,uv + lista trojkatow na slot materialu"""
    def __init__(s,sloty): s.v=[];s.n=[];s.u=[];s.t=[[] for _ in range(sloty)];s.c=0
    def dodaj(s,slot,v,n,u,t):
        if not len(t): return
        uz,inv=np.unique(t,return_inverse=True); s.v.append(v[uz]);s.n.append(n[uz]);s.u.append(u[uz]);s.t[slot].append(inv.reshape(-1,3)+s.c);s.c+=len(uz)
    def gotowa(s):
        if not s.c: return None
        return dict(v=np.vstack(s.v),n=np.vstack(s.n),uv=np.vstack(s.u),tri=[np.vstack(t) if t else np.zeros((0,3),int) for t in s.t])
def tnij(v,n,u,t,poly):
    """dzieli trojkaty wielokatem w rzucie bocznym (z,y). zwraca (v,n,u, tri_w, tri_poza, krawedzie ciecia)"""
    uz,iv=np.unique(t,return_inverse=True); v,n,u,t=v[uz],n[uz],u[uz],iv.reshape(-1,3)   # tylko uzyte wierzcholki
    P=v[t][:,:,[2,1]]; prep=shapely.prepared.prep(poly); kr=poly.exterior
    tp=shapely.polygons(P); shapely.prepare(poly)
    w=shapely.covers(poly,tp); poza=~shapely.intersects(poly,tp)
    a2=np.abs(cr2(P[:,1]-P[:,0],P[:,2]-P[:,0])); wasko=a2<1e-9
    cen=shapely.points(P.mean(1)); wc=shapely.covers(poly,cen); w=np.where(wasko,wc,w); poza=np.where(wasko,~wc,poza)
    wsr=t[w]; zew=t[poza]; mies=np.where(~w&~poza)[0]
    V=[v];N=[n];U=[u];c=len(v); ws=[wsr];ze=[zew]; 
    for i in mies:
        T=t[i]; p=P[i]; M=np.array([p[1]-p[0],p[2]-p[0]]).T; Mi=np.linalg.inv(M); tr=tp[i]; ori=np.sign(np.linalg.det(M))
        for cel,g in ((ws,tr.intersection(poly)),(ze,tr.difference(poly))):
            for q in (getattr(g,'geoms',[g])):
                if q.geom_type!='Polygon' or q.area<1e-10: continue
                rr=[np.array(q.exterior.coords)[:-1]]+[np.array(h.coords)[:-1] for h in q.interiors]; r=np.vstack(rr); end=np.cumsum([len(a) for a in rr]).astype(np.uint32)
                f=earcut.triangulate_float64(r,end).reshape(-1,3).astype(np.int64)
                if not len(f): continue
                ab=(r-p[0])@Mi.T; B=np.stack([1-ab[:,0]-ab[:,1],ab[:,0],ab[:,1]],1)
                V.append(B@v[T]); nn=B@n[T]; N.append(nn/np.maximum(1e-9,np.linalg.norm(nn,axis=1))[:,None]); U.append(B@u[T])
                fo=np.sign(cr2(r[f[:,1]]-r[f[:,0]],r[f[:,2]]-r[f[:,0]])); f=np.where((fo*ori<0)[:,None],f[:,::-1],f)
                cel.append(f+c); c+=len(r)
    return np.vstack(V),np.vstack(N),np.vstack(U),np.vstack(ws),np.vstack(ze)
def brzeg(v,t,poly,tol=2e-4):
    """krawedzie siatki lezace na wielokacie (jednokrotne po zespawaniu)"""
    q=np.round(v/2e-5).astype(np.int64); _,f,inv=np.unique(q,axis=0,return_index=True,return_inverse=True); T=inv.ravel()[t]
    e=np.vstack([T[:,[0,1]],T[:,[1,2]],T[:,[2,0]]]); es=np.sort(e,1); u,ix,cn=np.unique(es,axis=0,return_index=True,return_counts=True); e=e[ix[cn==1]]; e=e[e[:,0]!=e[:,1]]
    a,b=v[f[e[:,0]]],v[f[e[:,1]]]; ln=poly.exterior
    d=lambda p:shapely.distance(ln,shapely.points(p[:,[2,1]]))
    ok=(d(a)<tol)&(d(b)<tol)&(d((a+b)/2)<tol); return a[ok],b[ok]
def sciana(a,b,wgl,s,do_srodka):
    """pas od krawedzi poszycia w glab auta; normalna w strone srodka/na zewnatrz wielokata"""
    g=np.array([-s,0,0.]); wa,wb=(wgl if isinstance(wgl,tuple) else (np.full(len(a),wgl),np.full(len(b),wgl))); a2=a+g*wa[:,None]; b2=b+g*wb[:,None]; v=np.stack([a,b,b2,a2],1).reshape(-1,3); k=len(a); i=np.arange(k)*4
    n=np.cross(b-a,a2-a); n/=np.maximum(1e-12,np.linalg.norm(n,axis=1))[:,None]
    m=(a+b)/2; zw=((do_srodka-m[:,[2,1]])*n[:,[2,1]]).sum(1)
    return v,n,i,zw

def plaszczyzna(v,n,u,t,os_,x0,s):
    """czyste ciecie plaszczyzna v[os_]*s > x0; zwraca (v,n,u,tri_za,tri_przed)"""
    uz,iv=np.unique(t,return_inverse=True); v,n,u,t=v[uz],n[uz],u[uz],iv.reshape(-1,3); d=v[:,os_]*s-x0; g=d[t]>=0; k=g.sum(1)
    za=[t[k==3]];prz=[t[k==0]];V=[v];N=[n];U=[u];c=len(v)
    for m in(1,2):
        q=t[k==m]; 
        if not len(q): continue
        sam=(g[k==m]==(m==1)).argmax(1); r=np.arange(len(q)); a,b,e=q[r,sam],q[r,(sam+1)%3],q[r,(sam+2)%3]; idx=[]
        for o in(b,e):
            f=(d[a]/(d[a]-d[o]))[:,None]; V.append(v[a]+(v[o]-v[a])*f); nn=n[a]+(n[o]-n[a])*f; N.append(nn/np.maximum(1e-9,np.linalg.norm(nn,axis=1))[:,None]); U.append(u[a]+(u[o]-u[a])*f); idx.append(np.arange(c,c+len(q))); c+=len(q)
        ab,ae=idx; maly=np.stack([a,ab,ae],1); duzy=np.vstack([np.stack([ab,b,e],1),np.stack([ab,e,ae],1)])
        (za if m==1 else prz).append(maly); (prz if m==1 else za).append(duzy)
    return np.vstack(V),np.vstack(N),np.vstack(U),np.vstack(za),np.vstack(prz)
