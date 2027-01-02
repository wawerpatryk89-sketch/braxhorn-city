"""obrysy drzwi: punkty odczytane z mapy, potem dociagniete do srodka ciemnego szwu (Viterbi w pasie +-1,2 cm)"""
import numpy as np,cv2,sys
S=677.895; F='/home/claude/work/foto/'
OB={'klasyk_star_zielony':(2.1,1.65,1288),'klasyk_star_pomaranczowy':(2.3,1.55,1288),'klasyk_syrena_niebieska':(.35,.85,1017),'klasyk_zuk_bus':(1.25,1.25,1288)}
# (px,py) z arkusza 2576 szer.; 'L' lewa polowa, 'P' prawa; przy punkcie True = ostry rog
PK={
'klasyk_star_zielony':{
 'L':[(872,33,1),(882,300),(888,500),(893,700),(902,868,2),(816,867),(735,868),(679,873),(635,886),(601,903),(567,929),(541,951),(514,983,1),(188,983,1),(186,700),(184,495),(245,340),(275,260),(330,110),(359,40,1)],
 'P':[(1703,33,1),(1690,480),(1685,600),(1682,866,2),(1760,866),(1841,868),(1897,873),(1941,886),(1975,903),(2009,929),(2035,951),(2062,982,1),(2388,982,1),(2385,500),(2350,400),(2310,280),(2262,140),(2222,40,1)]},
'klasyk_star_pomaranczowy':{
 'L':[(850,17,1),(852,200),(858,450),(862,560),(868,700),(870,845,1),(800,850),(740,862),(680,885),(620,920),(565,965),(525,1008),(508,1029,1),(285,1028,1),(282,800),(278,600),(279,470),(346,290),(406,140),(455,17,1)],
 'P':[(1720,17,1),(1718,200),(1715,450),(1713,700),(1712,840,1),(1790,848),(1850,862),(1910,890),(1960,925),(2005,965),(2040,1000),(2070,1028,1),(2300,1027,1),(2296,800),(2292,600),(2289,460),(2230,290),(2170,140),(2121,17,1)]},
'klasyk_syrena_niebieska':{
 'L':[(1077,137,1),(1075,360),(1072,600),(1072,834,1),(405,836,1),(406,700),(408,560),(415,490),(425,450),(440,425),(462,412),(500,350),(545,287),(600,222),(650,174),(690,152),(740,144),(850,139)],
 'P':[(1500,137,1),(1502,360),(1503,600),(1503,834,1),(2172,836,1),(2171,700),(2170,560),(2166,490),(2158,455),(2146,430),(2122,412),(2077,350),(2030,287),(1976,222),(1926,174),(1886,152),(1838,144),(1728,139)]},
'klasyk_zuk_bus':{
 'L':[(1112,131,1),(1111,500),(1113,700),(1114,1040,1),(760,1040,1),(720,1000),(690,960),(655,922),(600,893),(546,872,1),(545,720),(546,600),(548,300),(548,131,1)],
 'P':[(1460,131,1),(1462,500),(1463,700),(1464,1042,1),(1824,1041,1),(1860,1000),(1890,950),(1920,915),(1960,886),(2032,862,1),(2032,740),(2031,500),(2031,300),(2030,131,1)]}}
# odcinki bez widocznego szwu: nie dociagac (numery punktow poczatkowych)
def obrys(p,s,rysuj=True):
    zc,yc,H=OB[p]; pk=PK[p][s]; o=0 if s=='L' else 1288; A=np.array([(q[0]-o,q[1]) for q in pk],float); ostry=np.array([len(q)>2 for q in pk]); f=1900/1288
    img=cv2.imread(f'{F}kd4_{p}_{s}.jpg',0).astype(np.float32); bh=cv2.morphologyEx(img,cv2.MORPH_BLACKHAT,np.ones((27,27),np.uint8)); bh=cv2.GaussianBlur(bh,(0,0),2.2)
    A=A*f; n=len(A); wyn=[]; rogi=[i for i in range(n) if ostry[i]]
    if len(rogi)<2: rogi=rogi+[(rogi[0]+n//2)%n]
    lancuchy=[]
    for a,b in zip(rogi,rogi[1:]+[rogi[0]+n]):
        P=A[[i%n for i in range(a,b+1)]]; d=np.r_[0,np.cumsum(np.hypot(*np.diff(P,axis=0).T))]; m=max(3,int(d[-1]/8)); u=np.linspace(0,d[-1],m); Q=np.stack([np.interp(u,d,P[:,k]) for k in(0,1)],1)
        # wygladzona normalna
        t=np.gradient(Q,axis=0); k=np.ones(5)/5; t=np.stack([np.convolve(np.pad(t[:,i],2,'edge'),k,'valid') for i in(0,1)],1); t/=np.linalg.norm(t,axis=1,keepdims=True); N=np.stack([-t[:,1],t[:,0]],1)
        of=np.arange(-8,9); X=Q[:,None]+N[:,None]*of[None,:,None]; xs=np.clip(X[...,0],0,img.shape[1]-1).astype(np.float32); ys=np.clip(X[...,1],0,img.shape[0]-1).astype(np.float32); sc=cv2.remap(bh,xs,ys,cv2.INTER_LINEAR)-np.abs(of)*.25
        bez=pk[a%n][2]==2; sc=sc*(0 if bez else 1)-np.abs(of)*(99 if bez else 0); D=sc[0].copy(); bk=[]
        for i in range(1,m):
            c=D[:,None]-6*np.abs(of[:,None]-of[None,:]); j=c.argmax(0); bk.append(j); D=c[j,np.arange(17)]+sc[i]
        j=int(D.argmax()); w=[j]
        for q in reversed(bk): j=int(q[j]); w.append(j)
        w=of[np.array(w[::-1])].astype(float); kk=min(31,len(w)//2*2-1) if len(w)>8 else 1; w=np.convolve(np.pad(w,kk//2,'edge'),np.ones(kk)/kk,'valid'); lancuchy.append((Q+N*w[:,None],np.abs(w).mean()))
    # rogi: przeciecie sasiednich odcinkow
    R=[]; L=[l for l,_ in lancuchy]
    for i,l in enumerate(L):
        pr=L[i-1]; a,b=pr[max(0,len(pr)-6)],pr[-1]; c,d=l[min(5,len(l)-1)],l[0]; M=np.array([b-a,-(d-c)]).T
        try: r=a+(b-a)*np.linalg.solve(M,c-a)[0]
        except np.linalg.LinAlgError: r=(b+d)/2
        if np.hypot(*(r-(b+d)/2))>25: r=(b+d)/2
        R.append(r)
    pts=[]
    for i,l in enumerate(L): pts.append(R[i]); pts+=list(l[2:-2])
    pts=np.array(pts); h=img.shape[0]; sg=-1 if s=='L' else 1; z=zc+sg*(pts[:,0]-950)/1000; y=yc+(h/2-pts[:,1])/1000
    if rysuj:
        im=cv2.imread(f'{F}kd4_{p}_{s}.jpg'); cv2.polylines(im,[np.round(pts*8).astype(np.int32)],True,(255,0,255),2,cv2.LINE_AA,3); cv2.imwrite(f'{F}kd5_{p}_{s}.jpg',im)
    return np.stack([z,y],1),[round(float(b),1) for _,b in lancuchy]
if __name__=='__main__':
    import shapely.geometry as sg
    for p in PK:
        for s in 'LP': q,b=obrys(p,s); g=sg.Polygon(q); print(p,s,'pkt',len(q),'poprawny',g.is_valid,'pole %.3f'%g.area,'przesuniecie mm',b,np.round(g.bounds,3))
        a=[cv2.imread(f'{F}kd5_{p}_{s}.jpg') for s in 'LP']; cv2.imwrite(f'{F}kd5_{p}.jpg',cv2.resize(np.hstack(a),None,fx=.6,fy=.6,interpolation=cv2.INTER_AREA))
