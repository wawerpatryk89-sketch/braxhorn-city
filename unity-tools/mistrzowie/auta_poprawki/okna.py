"""tafle szyb dopasowane do otworu: mapa glebokosci od przodu (x,y)->z albo z boku (z,y)->|x|; rama = plytko, otwor = gleboko"""
import numpy as np,cv2,shapely,shapely.geometry as sg
from scipy.spatial import Delaunay
def glebia(U,T,lo,hi,d=.004):
    """U: punkty (a,b,glebokosc); najwieksza glebokosc (najblizej patrzacego) na siatce"""
    n=np.ceil((np.array(hi)-lo)/d).astype(int); Z=np.full(n,-9.); P=U[T]; mn=P[:,:,:2].min(1); mx=P[:,:,:2].max(1); ok=(mx[:,0]>lo[0])&(mn[:,0]<hi[0])&(mx[:,1]>lo[1])&(mn[:,1]<hi[1])
    for p in P[ok]:
        a,b,c=p[:,:2]; D=(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
        if abs(D)<1e-12: continue
        i0=np.maximum(0,np.floor((p[:,:2].min(0)-lo)/d).astype(int)); i1=np.minimum(n-1,np.ceil((p[:,:2].max(0)-lo)/d).astype(int)); 
        if (i1<i0).any(): continue
        X,Y=np.meshgrid(lo[0]+np.arange(i0[0],i1[0]+1)*d,lo[1]+np.arange(i0[1],i1[1]+1)*d,indexing='ij'); w1=((X-a[0])*(c[1]-a[1])-(Y-a[1])*(c[0]-a[0]))/D; w2=((b[0]-a[0])*(Y-a[1])-(b[1]-a[1])*(X-a[0]))/D; h=(w1>=-1e-9)&(w2>=-1e-9)&(w1+w2<=1+1e-9)
        z=np.where(h,p[0,2]*(1-w1-w2)+p[1,2]*w1+p[2,2]*w2,-9.); s=Z[i0[0]:i1[0]+1,i0[1]:i1[1]+1]; np.maximum(s,z,out=s)
    return Z
def tafla(U,T,lo,hi,prog,ziarno,wglab=.015,zakladka=.018,d=.004,gr=.004):
    """prog(a,b): glebokosc linii ramy minus luz; ziarno: punkt w srodku otworu. Zwraca siatke w ukladzie (a,b,glebokosc)"""
    lo=np.array(lo,float); Z=glebia(U,T,lo,hi,d); A,B=np.meshgrid(lo[0]+np.arange(Z.shape[0])*d,lo[1]+np.arange(Z.shape[1])*d,indexing='ij'); pr=prog(A,B); M=(Z<pr).astype(np.uint8); M=cv2.morphologyEx(M,cv2.MORPH_CLOSE,np.ones((7,7),np.uint8)); M=cv2.morphologyEx(M,cv2.MORPH_OPEN,np.ones((7,7),np.uint8))
    n,l=cv2.connectedComponents(M); k=l[int((ziarno[0]-lo[0])/d),int((ziarno[1]-lo[1])/d)]; assert k>0,'ziarno poza oknem'
    m=(l==k).astype(np.uint8); cs,_=cv2.findContours(m,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_NONE); c=max(cs,key=len)[:,0,:]   # (kol=b,wiersz=a)
    H=sg.Polygon(np.stack([lo[0]+c[:,1]*d,lo[1]+c[:,0]*d],1)).buffer(.012).buffer(-.024).buffer(.012).simplify(.0025); H=max(getattr(H,'geoms',[H]),key=lambda q:q.area); H=sg.Polygon(H.exterior)
    pk=[];gl=[]
    for odl in(.014,.020):
        r=H.buffer(odl).exterior
        for w in np.linspace(0,r.length,160,endpoint=False):
            q=r.interpolate(w); i,j=int(round((q.x-lo[0])/d)),int(round((q.y-lo[1])/d))
            if 0<=i<Z.shape[0] and 0<=j<Z.shape[1] and Z[i,j]>pr[i,j]: pk.append((q.x,q.y)); gl.append(Z[i,j])
    pk=np.array(pk);gl=np.array(gl); f=lambda q:np.stack([np.ones(len(q)),q[:,0],q[:,1],q[:,0]**2,q[:,1]**2,q[:,0]*q[:,1]],1); wg=np.ones(len(pk))
    for _ in range(12): w=np.linalg.lstsq(f(pk)*wg[:,None],gl*wg,rcond=None)[0]; e=np.abs(f(pk)@w-gl); wg=1/np.sqrt(1+(e/.006)**2)
    G=H.buffer(zakladka,join_style='mitre').simplify(.002); e=G.exterior; br=np.array([e.interpolate(x).coords[0] for x in np.linspace(0,e.length,max(24,int(e.length/.04)),endpoint=False)]+list(e.coords)[:-1]); a0,b0,a1,b1=G.bounds; X,Y=np.meshgrid(np.arange(a0,a1,.05),np.arange(b0,b1,.05)); wn=np.stack([X.ravel(),Y.ravel()],1); wn=wn[shapely.contains_xy(G.buffer(-.02),wn[:,0],wn[:,1])]; P=np.unique(np.round(np.vstack([br,wn]),5),axis=0); t=Delaunay(P).simplices; t=t[shapely.contains_xy(G.buffer(1e-5),*P[t].mean(1).T)]
    z=f(P)@w-wglab; da=w[1]+2*w[3]*P[:,0]+w[5]*P[:,1]; db=w[2]+2*w[4]*P[:,1]+w[5]*P[:,0]; n=np.stack([-da,-db,np.ones(len(P))],1); n/=np.linalg.norm(n,axis=1,keepdims=True); q=P[t]; zle=((q[:,1,0]-q[:,0,0])*(q[:,2,1]-q[:,0,1])-(q[:,1,1]-q[:,0,1])*(q[:,2,0]-q[:,0,0]))<0; t[zle]=t[zle][:,::-1]; S=np.c_[P,z]
    return dict(v=np.vstack([S+n*gr/2,S-n*gr/2]),n=np.vstack([n,-n]),t=np.vstack([t,t[:,::-1]+len(P)]),pole=H.area,odch=float(np.median(e_:=np.abs(f(pk)@w-gl))),obrys=H)
