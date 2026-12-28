from wschodach import *
Hn=np.load('/tmp/Hn2.npy'); X=cKDTree(P[:,[0,2]])
def dziel(v,t,cel=.45,zas=3.6):
    for _ in range(6):
        d,_j=X.query(v[:,[0,2]],distance_upper_bound=12); d=np.minimum(d,12); e={}; nv=[]; nt=[]; zm=False; L=lambda a,b:np.linalg.norm(v[a]-v[b])
        E=np.sort(np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]),axis=1); E=np.unique(E,axis=0); l=np.linalg.norm(v[E[:,0]]-v[E[:,1]],axis=1); m=np.maximum(np.minimum(d[E[:,0]],d[E[:,1]])-0,0); s=(l>cel*1.35)&(np.minimum(m,np.maximum(0,(d[E[:,0]]+d[E[:,1]]-l)/2))<zas); E=E[s]
        if not len(E): break
        for k,(a,b) in enumerate(E): e[(a,b)]=len(v)+k
        nv=(v[E[:,0]]+v[E[:,1]])/2; g_=lambda a,b:e.get((min(a,b),max(a,b)),-1)
        for a,b,c in t:
            ab,bc,ca=g_(a,b),g_(b,c),g_(c,a); n=(ab>=0)+(bc>=0)+(ca>=0)
            if n==0: nt.append((a,b,c)); continue
            if n==3: nt+=[(a,ab,ca),(ab,b,bc),(ca,bc,c),(ab,bc,ca)]; continue
            while not(ab>=0 if n==1 else ca<0): a,b,c,ab,bc,ca=b,c,a,bc,ca,ab
            if n==1: nt+=[(a,ab,c),(ab,b,c)]
            else: nt+=[(ab,b,bc),(a,ab,bc),(a,bc,c)]
        v=np.concatenate([v,nv]); t=np.array(nt)
    return v,t
def wyt(v,t):
    v,t=dziel(v,t); d,j=X.query(v[:,[0,2]]); w=1-np.clip((d-(.95+.50))/1.25,0,1); w=w*w*(3-2*w); te=g(Hn,v[:,0],v[:,2])-.15; o=v.copy(); z=(v[:,1]>te)&(v[:,1]-te<16); o[z,1]=v[z,1]*(1-w[z])+te[z]*w[z]; return o,t
if __name__=='__main__':
    for f in ('Modele/skaly/klify.glb','Modele/skaly/skany_na_klifach.glb','Kolizje/kolizje_klify.glb','Kolizje/kolizje_skany_na_klifach.glb'):
        G=[x for x in glb(U+f) if not any(q in x[0] for q in('LOD1','LOD2'))]; zl=sprawdz(G,f+' PRZED'); im={n for _,n in zl}; H=[]
        for n,mt,v,t in G:
            if n in im: a=len(t); v,t=wyt(v,t); print('   ',n,a,'->',len(t)); H.append((n,mt,v,t))
        sprawdz(H,f+' PO')
