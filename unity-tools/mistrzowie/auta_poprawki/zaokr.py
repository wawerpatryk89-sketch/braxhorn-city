"""Zaokraglanie kol: kazda krawedz lezaca na okregu (oba konce w tej samej odleglosci od osi) dostaje punkty na
prawdziwym luku. Ramiona felg, sruby, zaciski i UV zostaja. Siatka pozostaje szczelna, bo podzial zalezy tylko od krawedzi."""
import numpy as np
def rund(v,tri,at,c,R,prog=4.0,rmin=.25,maks=75.,tol=.014,norm=None,tang=None):
    """v: Nx3 w ukladzie auta (os kola = X), tri: lista trojkatow na material, at: dict atrybutow liniowych"""
    v=v.copy(); tri=[t.copy() for t in tri]; at={k:a.astype(np.float64).copy() for k,a in at.items()}
    norm=None if norm is None else norm.astype(np.float64).copy(); tang=None if tang is None else tang.astype(np.float64).copy()
    dod=0
    for prze in range(6):
        y=v[:,1]-c[0]; z=v[:,2]-c[1]; r=np.hypot(y,z); th=np.arctan2(z,y)
        nt=[];new={}; pos=[];par=[]
        allt=np.vstack([t for t in tri if len(t)])
        e=np.sort(np.vstack([allt[:,[0,1]],allt[:,[1,2]],allt[:,[2,0]]]),1); e=np.unique(e,axis=0)
        i,j=e.T; d=(th[j]-th[i]+np.pi)%(2*np.pi)-np.pi; rm=(r[i]+r[j])/2
        ok=(rm>rmin*R)&(np.abs(r[i]-r[j])<tol*rm)&(np.abs(d)>np.radians(prog))&(np.abs(d)<np.radians(maks))
        e=e[ok]; d=d[ok]
        if not len(e): break
        i,j=e.T; n0=len(v); tm=th[i]+d/2; rr=(r[i]+r[j])/2
        vm=np.stack([(v[i,0]+v[j,0])/2,c[0]+rr*np.cos(tm),c[1]+rr*np.sin(tm)],1)
        def obr(a,sgn):   # obrot wektora o kat sgn*d/2 w plaszczyznie (y,z)
            cs,sn=np.cos(sgn),np.sin(sgn); return np.stack([a[:,0],a[:,1]*cs-a[:,2]*sn,a[:,1]*sn+a[:,2]*cs],1)
        def wek(a): q=obr(a[i,:3],d/2)+obr(a[j,:3],-d/2); q/=np.maximum(1e-9,np.linalg.norm(q,axis=1))[:,None]; return q
        v=np.vstack([v,vm]); 
        for k in at: at[k]=np.vstack([at[k],(at[k][i]+at[k][j])/2])
        if norm is not None: norm=np.vstack([norm,wek(norm)])
        if tang is not None: tang=np.vstack([tang,np.hstack([wek(tang),tang[i,3:4]])])
        M=dict(zip(map(tuple,e.tolist()),range(n0,n0+len(e)))); dod+=len(e)
        key=e[:,0]*(n0+1)+e[:,1]; o=np.argsort(key); ks=key[o]
        def szuk(a,b):
            lo=np.minimum(a,b);hi=np.maximum(a,b);q=lo*(n0+1)+hi; p=np.searchsorted(ks,q); p=np.minimum(p,len(ks)-1); return np.where(ks[p]==q,n0+o[p],-1)
        out=[]
        for t in tri:
            if not len(t): out.append(t); continue
            a,b,g=t.T; ab,bg,ga=szuk(a,b),szuk(b,g),szuk(g,a); wyn=[]
            n=(ab>=0).astype(int)+(bg>=0)+(ga>=0)
            wyn.append(t[n==0])
            for rot in range(3):
                A,B,C=(a,b,g),(b,g,a),(g,a,b); x,y_,w=(a,b,g) if rot==0 else (b,g,a) if rot==1 else (g,a,b)
                xy,yw,wx=(ab,bg,ga) if rot==0 else (bg,ga,ab) if rot==1 else (ga,ab,bg)
                s=(n==1)&(xy>=0); wyn+= [np.stack([x[s],xy[s],w[s]],1),np.stack([xy[s],y_[s],w[s]],1)]
                s=(n==2)&(wx<0)  # xy i yw podzielone
                # czworokat x,xy,yw,w: krotsza przekatna
                X,XY,YW,Wk=x[s],xy[s],yw[s],w[s]
                wyn.append(np.stack([XY,y_[s],YW],1))
                kr=np.linalg.norm(v[X]-v[YW],axis=1)<np.linalg.norm(v[XY]-v[Wk],axis=1)
                wyn+=[np.stack([X[kr],XY[kr],YW[kr]],1),np.stack([X[kr],YW[kr],Wk[kr]],1),np.stack([X[~kr],XY[~kr],Wk[~kr]],1),np.stack([XY[~kr],YW[~kr],Wk[~kr]],1)]
            s=n==3; A,B,C,AB,BG,GA=a[s],b[s],g[s],ab[s],bg[s],ga[s]
            wyn+=[np.stack([A,AB,GA],1),np.stack([AB,B,BG],1),np.stack([GA,BG,C],1),np.stack([AB,BG,GA],1)]
            out.append(np.vstack(wyn))
        tri=out
    return v,tri,at,norm,tang,dod
