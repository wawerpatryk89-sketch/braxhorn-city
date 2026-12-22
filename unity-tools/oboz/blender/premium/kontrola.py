"""Pomiar całego obozu: co na siebie nachodzi, co stoi na ścieżce/bieżni/placu, co wisi w powietrzu."""
import numpy as np,cv2,json,collections
B='/home/claude/blend/'; S=20; X0,X1,Y0,Y1=-92,92,-150,82; W=(X1-X0)*S; H=(Y1-Y0)*S; Tz=np.load(B+'kontrola_tri.npz'); import sys; sys.path.insert(0,B+'premium'); import sciezki; Mz=dict(np.load(B+'mapa.npz')); Mz['sciezka'],Mz['obrzeze']=sciezki.popraw(Mz); O=json.load(open(B+'kontrola.json')); ST=json.load(open(B+'stare.json'))
def rast(T):
    m=np.zeros((H,W),np.uint8)
    if len(T):
        p=np.stack([(T[:,:,0]-X0)*S,(Y1-T[:,:,1])*S],-1); p=np.round(p*16).astype(np.int32)
        for t in p: cv2.fillConvexPoly(m,t,1,8,4)
        for a,b in ((0,1),(1,2),(2,0)): cv2.polylines(m,[np.ascontiguousarray(q) for q in p[:,[a,b]]],False,1,1,8,4)
    return m
def grupy(m,mn):
    n,l,s,c=cv2.connectedComponentsWithStats(m,connectivity=8); return [(round(c[i][0]/S+X0,1),round(Y1-c[i][1]/S,1),round(s[i][4]/S/S,2)) for i in range(1,n) if s[i][4]/S/S>=mn]
R={k:rast(Tz[k]) for k in Tz.files}; sc=cv2.erode(rast(Mz['sciezka']),np.ones((9,9),np.uint8)); plac=Mz['plac']; pl=cv2.erode(rast(plac[plac[:,:,2].max(1)<.3]),np.ones((9,9),np.uint8)); bi=rast(Mz['bieznia'][Mz['bieznia'][:,:,2].max(1)<.115])
print('== NAWIERZCHNIE NA SIEBIE'); print('ścieżka×plac',grupy(sc&pl,.05),'ścieżka×bieżnia',grupy(sc&bi,.05),'plac×bieżnia',grupy(cv2.erode(pl,np.ones((5,5),np.uint8))&bi,.05)); PL_=rast(np.concatenate([T for T in (Tz[k][Tz[k][:,:,2].max(1)<.3] for k in K0) if len(T)])) if 0 else None
print('== CZĘŚCI NA SIEBIE'); K=list(R)
for i,a in enumerate(K):
    for b in K[i+1:]:
        g=grupy(R[a]&R[b],.03)
        if g: print(a,'×',b,g[:8])
print('== NA ŚCIEŻCE / PLACU / BIEŻNI')
for k in K:
    for n,m in (('ścieżka',sc),('plac',pl),('bieżnia',bi)):
        if k=='bieznia' and n=='bieżnia': continue
        g=grupy(R[k]&m,.03)
        if g: print(k,'na:',n,g[:14])
print('== STARE PRZEDMIOTY'); G={}
for s,n,x0,y0,z0,x1,y1,z1 in ST:
    if z1-z0<.35 or z0>2.2 or max(x1-x0,y1-y0)>7 or not(X0<x0 and x1<X1 and Y0<y0 and y1<Y1): continue
    tree='LOD' in n or '/Las' in s; cx,cy=(x0+x1)/2,(y0+y1)/2
    if tree: x0,x1,y0,y1=cx-.35,cx+.35,cy-.35,cy+.35
    sl=(slice(int((Y1-y1)*S),int((Y1-y0)*S)+1),slice(int((x0-X0)*S),int((x1-X0)*S)+1)); hit=[(q,round(float(m[sl].mean()),2)) for q,m in (*R.items(),('ŚCIEŻKA',sc),('PLAC',pl),('BIEŻNIA',bi)) if m[sl].mean()>.12]
    if hit: G.setdefault((round(cx),round(cy)),[]).append((('DRZEWO ' if tree else '')+s.split('/')[-1][:34] if not tree else 'DRZEWO '+n[:24],hit))
for k,v in sorted(G.items()): print(k,v[:3])
print('== WISZĄCE'); 
for c in K:
    L=[o for o in O if o[0]==c]; A=np.array([o[2:] for o in L],np.float32); n=len(A); 
    if not n: continue
    e=.03; kon=np.zeros(n,bool); fr=list(np.where(A[:,2]<.16)[0]); kon[fr]=True
    if c in('budynki','kadra','stolowka','sauna','laznia','domek','arena_glowna','wiaty','silownia','oktagon','arena_lesna','brama'): pass
    while fr:
        i=fr.pop(); a=A[i]; q=np.where(~kon&(A[:,0]<=a[3]+e)&(A[:,3]>=a[0]-e)&(A[:,1]<=a[4]+e)&(A[:,4]>=a[1]-e)&(A[:,2]<=a[5]+e)&(A[:,5]>=a[2]-e))[0]; kon[q]=True; fr+=list(q)
    w=np.where(~kon)[0]
    if len(w): print(c,len(w),collections.Counter(L[i][1].rsplit(' ',1)[0] for i in w).most_common(9),[tuple(round(float(v),2) for v in A[i][:3]) for i in w[:4]])
