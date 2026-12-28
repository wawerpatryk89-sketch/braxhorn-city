import json,numpy as np,cv2,re,heapq
from skimage.morphology import skeletonize
S=2048; W='/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/WyspaZwierzat/'; j=json.load(open(W+'Dane/nawigacja_drogi_unity.json')); T=np.load('/tmp/ter_nowy.npy'); m=np.zeros((S,S),np.uint8); P=j['punkty']; q=lambda x,z:(int(round(x+1024)),int(round(z+1024)))
auto=np.zeros((S,S),np.uint8)
for a,b in j['polaczenia']: cv2.line(m,q(P[a][0],P[a][2]),q(P[b][0],P[b][2]),1,3); cv2.line(auto,q(P[a][0],P[a][2]),q(P[b][0],P[b][2]),1,9)
for k,v in j['sciezki_piesze'].items(): cv2.polylines(m,[np.array([q(a[0],a[2]) for a in v],np.int32)],False,1,3)
for t in np.load('/home/claude/sciezki/trasy.npy',allow_pickle=True): t=np.array(t,float); cv2.polylines(m,[np.array([q(a[0],a[1]) for a in t],np.int32)],False,1,3)
m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8)); sk=skeletonize(m>0); ys,xs=np.nonzero(sk); nr={(y,x):i for i,(y,x) in enumerate(zip(ys,xs))}; N=len(ys); G=[[] for _ in range(N)]
for i,(y,x) in enumerate(zip(ys,xs)):
    for dy in (-1,0,1):
        for dx in (-1,0,1):
            if (dy or dx) and (y+dy,x+dx) in nr: G[i].append((nr[(y+dy,x+dx)],(dy*dy+dx*dx)**.5))
src=open('/home/claude/urp/A/Windows/Mapa/BraxMapaWyspyMM.cs',encoding='utf-8').read(); M=[(a,b,float(x),float(z)) if a!='Przystań' else (a,b,-20.,-300.) for a,b,x,z in re.findall(r'new P\("([^"]+)", "([^"]+)", (-?[\d.]+), (-?[\d.]+)',src)]+[('Polana Koro',"Koro's clearing",493.,-117.)]
pts=np.stack([xs-1024.,ys-1024.],1); D={}; NEXT={}
for a,b,x,z in M:
    d=np.hypot(pts[:,0]-x,pts[:,1]-z); s=int(d.argmin()); 
    if d[s]>75: print('daleko od ścieżki:',a,round(d[s])); 
    if d[s]>130: continue
    di=np.full(N,1e9); nx=np.full(N,-1); di[s]=0; h=[(0.,s)]
    while h:
        w,u=heapq.heappop(h)
        if w>di[u]: continue
        for v,c in G[u]:
            if w+c<di[v]: di[v]=w+c; nx[v]=u; heapq.heappush(h,(w+c,v))
    D[a]=di; NEXT[a]=nx
st=np.array([len(g) for g in G]); roz=[i for i in range(N) if st[i]>=3]
# gałęzie: idź od rozstaju 14 m
gr=[]; uz=set()
for i in roz:
    if i in uz: continue
    kl=[k for k in roz if np.hypot(*(pts[k]-pts[i]))<9]; uz|=set(kl); c=pts[kl].mean(0); 
    kr=[k for k in range(N) if abs(np.hypot(*(pts[k]-c))-13)<1.0]; ga=[]
    for k in kr:
        if all(np.hypot(*(pts[k]-pts[g]))>6 for g in ga): ga.append(k)
    if len(ga)>=3: gr.append((c,ga))
print('rozstajów',len(gr))
Z=[]
for c,ga in gr:
    i0=int(np.hypot(*(pts-c).T).argmin()); opis=[]
    for a,b,x,z in M:
        if a not in D or D[a][i0]>1500 or np.hypot(x-c[0],z-c[1])<30: continue
        # którędy: gałąź, przez którą prowadzi najkrótsza droga
        u=i0; n=0
        while u>=0 and np.hypot(*(pts[u]-c))<13 and n<60: u=int(NEXT[a][u]); n+=1
        if u<0: continue
        g=min(ga,key=lambda k:np.hypot(*(pts[k]-pts[u])))
        opis.append((D[a][i0]+max(0,np.hypot(x-c[0],z-c[1])*0),a,b,g))
    opis.sort(); wy={}
    for d,a,b,g in opis:
        if len(wy.setdefault(g,[]))<2: wy[g].append((d,a,b))
    if len(wy)>=2: Z.append((c,wy))
Z.sort(key=lambda z:-sum(1./(1+w[0][0]) for w in z[1].values())); W2=[]
for c,wy in Z:
    n_=min(w[0][0] for w in wy.values()); mi=48 if n_<130 else 85 if n_<230 else 150
    if all(np.hypot(*(c-q[0]))>mi for q in W2): W2.append((c,wy))
print('drogowskazów',len(W2)); L=[]
for c,wy in W2:
    # słup poza jezdnią: najdalej od ścieżek w promieniu 3–6 m
    dt=cv2.distanceTransform(1-(m|auto),cv2.DIST_L2,5) if 'DT' not in globals() else DT; DT=dt; best=None
    for r in (3.5,4.5,5.5,7.,8.5):
        for al in range(0,360,15):
            x=c[0]+np.cos(np.radians(al))*r; z=c[1]+np.sin(np.radians(al))*r; w=dt[int(z+1024),int(x+1024)]; h=T[int((z+1024)*2),int((x+1024)*2)]; h0=T[int((c[1]+1024)*2),int((c[0]+1024)*2)]
            if w<1.6 or abs(h-h0)>1.2: continue
            sc=min(w,2.6)-r*.18-abs(h-h0)*.6
            if best is None or sc>best[0]: best=(sc,x,z,h)
    if best is None: print('brak miejsca',c.round()); continue
    ta=[]
    for g,l in wy.items():
        d=pts[g]-c; kat=float(np.degrees(np.arctan2(d[0],d[1]))%360)
        for w,a,b in l: ta.append((kat,a,b,int(round((w+13)/10.)*10)))
    ta.sort(key=lambda t:t[3]); L.append(dict(x=round(best[1],2),z=round(best[2],2),y=round(float(best[3]),2),tab=ta[:5]))
json.dump(L,open('/home/claude/ph/drogowskazy.json','w'),ensure_ascii=False)
for l in L: print(l['x'],l['z'],[(round(t[0]),t[1],t[3]) for t in l['tab']])
