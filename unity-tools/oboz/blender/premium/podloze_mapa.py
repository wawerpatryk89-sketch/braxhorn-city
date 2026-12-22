"""Maluje mapę gruntu całego obozu w wysokiej rozdzielczości: R trawa, G ubita ziemia, B żwir, A mokre błoto; reszta to ściółka leśna. Bliska: 8 cm/px, daleka 25 cm/px."""
import numpy as np,cv2,math
B='/home/claude/blend/'; import sys; sys.path.insert(0,B+'premium'); import sciezki; z=dict(np.load(B+'mapa.npz')); z['sciezka'],z['obrzeze']=sciezki.popraw(z); S=12.5; x0,x1,y0,y1=-82,82,-160,85; W=int((x1-x0)*S); H=int((y1-y0)*S); rng=np.random.default_rng(7)
def P(T): return np.stack([(T[...,0]-x0)*S,(y1-T[...,1])*S],-1)
def maska(*k):
    m=np.zeros((H,W),np.uint8)
    for q in k:
        for t in np.round(P(z[q])).astype(np.int32): cv2.fillConvexPoly(m,t,255)
    return m
def odl(m): return cv2.distanceTransform(255-m,cv2.DIST_L2,5)/S if m.any() else np.full((H,W),99,np.float32)
def szum(skale,zi):   # fraktalny, skale w metrach
    r=np.random.default_rng(zi); a=np.zeros((H,W),np.float32); w=0
    for i,s in enumerate(skale): k=r.random((max(3,int(H/S/s)+3),max(3,int(W/S/s)+3)),np.float32); a+=cv2.resize(k,(W,H),interpolation=cv2.INTER_CUBIC)*.62**i; w+=.62**i
    a/=w; q=np.sort(a.ravel()[::53]); return np.interp(a,q,np.linspace(0,1,len(q))).astype(np.float32)
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
WYD=[  # wydeptane skróty: tam, gdzie do wejścia nie prowadzi chodnik (łamana, szerokość m, natężenie)
 ([(4,-15.5),(5.2,-19),(6.4,-22.6)],1.5,1),([(10.6,-20.5),(9.6,-22.8)],1.8,.9),([(-54,-9),(-52.8,-11.6),(-50.6,-13.4)],1.7,1),([(-64,-9.5),(-58.5,-12.4),(-51.4,-14.2)],1.4,.9),([(-31,-39.6),(-36,-41),(-43,-40.2),(-48.8,-40.4)],1.2,.85),([(-16,-40),(-9,-41.5),(-1.4,-41)],1.2,.8),
 ([(-23,9),(-22,1),(-23.8,-10),(-22.8,-25.4)],1.3,.8),([(-17,15),(-9,17.2),(-1.4,16.4)],1.3,.9),([(-5,30),(-1.2,30.6)],1.5,.9),([(6,28),(1.2,28.6)],1.5,.9),([(45.3,-4.8),(45.7,-18),(45.2,-32),(45.8,-45),(44.4,-52.4)],2.0,1),([(15,-107.4),(14.6,-104.6)],1.4,.9),([(-10,-67.4),(-1.4,-68.6)],1.5,.8),([(3,-54),(1.2,-54)],2,.9),([(29,16),(20.5,14)],1.4,.8),([(29,34),(24,36.5),(17.5,38.6)],1.3,.75),([(-50,-12.5),(-52,-3),(-47,8),(-42,16),(-39,23.6)],1.1,.7),([(28.6,-90),(27,-92)],1.6,.8)]
wyd=np.zeros((H,W),np.float32)
for L,sz,na in WYD:
    q=np.array(L,np.float32); d=[]; [d.extend([q[i]+(q[i+1]-q[i])*t for t in np.linspace(0,1,24,endpoint=False)]) for i in range(len(q)-1)]; d.append(q[-1]); d=np.array(d); n=len(d); d=cv2.blur(np.pad(d,((9,9),(0,0)),'edge').astype(np.float32),(1,9))[9:9+n]; d[0]=q[0]; d[-1]=q[-1]; m=np.zeros((H,W),np.uint8); cv2.polylines(m,[np.round(P(d)).astype(np.int32)],False,255,2); D=odl(m); wyd=np.maximum(wyd,na*ss(sz*.95,sz*.28,D+(szum((1.1,.4,.17),int(abs(q[0,0]*7+q[0,1]*3))+5)-.5)*.75))
sc,ni,bi,pl=maska('sciezka','obrzeze'),maska('niskie'),maska('bieznia'),maska('plac','pobocze'); dS,dN,dB,dP=map(odl,(sc,ni,bi,pl)); n1=szum((9,4,1.8,.8,.35),1); n2=szum((3.2,1.3,.55,.25),2); n3=szum((22,11,5),3); n4=szum((1.2,.5,.2),4)
D=z['drzewa']; m=np.zeros((H,W),np.uint8); sl=np.zeros((H,W),np.float32); Y,X=np.mgrid[0:H,0:W].astype(np.float32); X=X/S+x0; Y=y1-Y/S
for d in D[(D[:,0]>x0-6)&(D[:,0]<x1+6)&(D[:,1]>y0-6)&(D[:,1]<y1+6)]: r=float(np.clip(d[4]*.62,1.6,4.2)); sl=np.maximum(sl,ss(r*1.25,r*.35,np.hypot(X-d[0],Y-d[1])+(n4-.5)*1.1))
t=np.hypot(X/80.5,(Y+20)/99.5); las=ss(1.0,1.05,t+(n1-.5)*.05)*ss(-118,-108,Y+(n2-.5)*8)   # za płotem ściółka, przy wjeździe łąka
ruch=ss(26,4,np.minimum(np.hypot((X-8)*.8,Y+4),np.hypot(X-41,(Y+8)*.45)))      # środek obozu i stanowiska są bardziej wydeptane
ziem=np.maximum.reduce([wyd,ss(.95,.12,dN+(n2-.5)*1.2)*.95,ss(.62,.05,dS+(n2-.5)*.85)*.8,ss(.40,.02,dB+(n4-.5)*.4)*.7,ss(.66,.93,n1*.55+n2*.25+ruch*.32)*.9])
zwir=np.maximum(ss(.62,.30,dN+(n4-.5)*.32)*ss(.30,.62,n3*.5+.35),ss(.75,.30,dP+(n4-.5)*.5)); zwir=np.maximum(zwir,ss(.34,.08,dS+(n4-.5)*.3)*ss(.35,.65,n2)*.8)
mok=ss(.80,.93,n2*.55+n3*.25+.22*(wyd>.5))*ss(.35,.8,ziem)
for (px_,py_,r) in ((-50.7,-90.6,1.9),(-57,-44.4,1.7),(44.7,-20.5,1.8),(45.4,-37,1.7),(-23,-6,1.5),(-52.2,-11.9,1.0),(5.4,-19.6,.8),(38,-3.4,1.2)): mok=np.maximum(mok,ss(r,r*.35,np.hypot(X-px_,(Y-py_)*1.25)+(n2-.5)*1.5))
ziem=np.maximum(ziem,mok); traw=(1-las)*(1-.93*sl)*(1-ss(.35,.75,np.maximum(ziem,zwir*.98))); traw*=.80+.20*n3
np.save(B+'grunt_zajete.npy',cv2.dilate(np.maximum.reduce([sc,ni,bi,pl]),np.ones((3,3),np.uint8))>0); zewn=(Y<-124); I=np.dstack([traw,ziem*(1-.6*las),zwir,mok]); np.save(B+'grunt_bliska.npy',(np.clip(I,0,1)*255).astype(np.uint8))
A=(np.clip(I,0,1)*255).astype(np.uint8); cv2.imwrite(B+'tex_grunt/mapa_a.png',A[...,[2,1,0]]); cv2.imwrite(B+'tex_grunt/mapa_mokre.png',A[...,3]); cv2.imwrite(B+'tex_grunt/mapa_ruch.png',(np.dstack([sl,ruch,n3])*255).astype(np.uint8))
pod=np.zeros((H,W,3),np.float32); pod[:]=(38,40,48); 
for k,c in ((0,(50,130,80)),(1,(90,125,165)),(2,(150,160,165)),(3,(30,45,70))): pod=pod*(1-I[...,k:k+1])+np.array(c,np.float32)*I[...,k:k+1]
pod[sc>0]=(200,200,200); pod[bi>0]=(60,60,180); pod[ni>0]=(40,90,150); pod[pl>0]=(95,95,95); cv2.imwrite('/tmp/bt/pod.png',cv2.resize(pod.astype(np.uint8),None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA)); print('OK',A.shape,A.reshape(-1,4).mean(0)/2.55)
