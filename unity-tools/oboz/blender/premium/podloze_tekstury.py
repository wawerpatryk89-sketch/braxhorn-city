"""Własne, bezszwowe tekstury gruntu 2K (kolor, wysokość, normalna, chropowatość): trawa, ubita ziemia, żwir, płyty z kamienia polnego. Wszystko liczone od zera — bez cudzych zdjęć."""
import numpy as np,cv2,math,sys,time
N=2048; K='/home/claude/blend/tex_grunt/'; rng=np.random.default_rng(22); t0=time.time()
fx=np.fft.fftfreq(N)*N; R=np.sqrt(fx[None]**2+fx[:,None]**2); R[0,0]=1
def szum(b=1.8,lo=1,hi=700,z=None):
    """Bezszwowy szum fraktalny, wynik 0–1 (równy rozkład)."""
    r=np.random.default_rng(z) if z is not None else rng; a=np.fft.fft2(r.standard_normal((N,N)))*R**(-b)*(R>=lo)*(R<=hi); a=np.fft.ifft2(a).real.astype(np.float32); s=np.sort(a.ravel()[::37]); return np.interp(a,s,np.linspace(0,1,len(s))).astype(np.float32)
def gl(a,s): p=int(s*4)+2; b=cv2.copyMakeBorder(a,p,p,p,p,cv2.BORDER_WRAP); return cv2.GaussianBlur(b,(0,0),s)[p:-p,p:-p]
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def mix(a,b,t): return a+(b-a)*(t[...,None] if np.ndim(t)==2 else t)
def kol(h): return np.array([int(h[i:i+2],16) for i in (1,3,5)],np.float32)
def zapisz(n,c,h,ch,metr,moc=1.0):
    """h w metrach, metr = bok kafla w metrach."""
    c=np.clip(c,0,255).astype(np.uint8); px=metr/N; gx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*px)*moc; gy=(np.roll(h,-1,0)-np.roll(h,1,0))/(2*px)*moc; nn=np.dstack([-gx,gy,np.ones_like(h)]); nn/=np.linalg.norm(nn,axis=2,keepdims=True)
    hh=(h-np.percentile(h,.3))/(np.percentile(h,99.7)-np.percentile(h,.3)); hh=np.clip(hh,0,1)
    cv2.imwrite(K+n+'_kolor.jpg',c[...,::-1],[1,94]); cv2.imwrite(K+n+'_normal.jpg',((nn*.5+.5)*255).astype(np.uint8)[...,::-1],[1,95]); cv2.imwrite(K+n+'_wys.png',(hh*255).astype(np.uint8)); cv2.imwrite(K+n+'_chrop.jpg',(np.clip(ch,0,1)*255).astype(np.uint8),[1,92]); print(n,'średni kolor',c.reshape(-1,3).mean(0).round(),round(time.time()-t0),'s',flush=True)
def kamyki(h,c,ile,r0,r1,barwy,wys=.55,zag=.35,maska=None):
    """Wciska w grunt kamyki: kopuły z własnym kolorem, zawijane na krawędziach."""
    Rr=np.sort(rng.uniform(0,1,ile)**2.6*(r1-r0)+r0)[::-1]
    for r in Rr:
        x,y=rng.integers(0,N,2)
        if maska is not None and rng.random()>maska[y,x]: continue
        q=int(r*1.5)+2; g=np.arange(-q,q+1); X,Y=np.meshgrid(g,g); a=rng.uniform(0,math.pi); e=rng.uniform(.62,1); u=(X*math.cos(a)+Y*math.sin(a))/r; v=(-X*math.sin(a)+Y*math.cos(a))/(r*e); th=np.arctan2(v,u); f1,f2=rng.uniform(0,6.28,2); rr=np.sqrt(u*u+v*v)/(1+.10*np.sin(2*th+f1)+.08*np.sin(3*th+f2)); m=rr<1
        d=np.clip(1-rr**2.6,0,1)**.5*r*wys*PX; iy=(y+g)%N; ix=(x+g)%N; I=np.ix_(iy,ix); b=h[I]; nowe=b.min()*.35+b.mean()*.65-r*zag*PX+d; w=m&(nowe>b); b[w]=nowe[w]; h[I]=b
        k=barwy[rng.integers(len(barwy))]*rng.uniform(.80,1.18); kc=c[I]; cie=.70+.30*np.clip(1-rr,0,1)**.4; kc[w]=(k[None]*cie[w][:,None]); c[I]=kc
def plama(im,h,ile,dl,sz,barwy,wys,ciemno):
    pts=rng.uniform(0,N,(ile,2)); kat=rng.uniform(0,2*math.pi,ile); L=rng.uniform(*dl,ile); S=rng.uniform(*sz,ile); zg=rng.normal(0,.55,ile); kc=barwy[rng.integers(0,len(barwy),ile)]*rng.uniform(.78,1.18,(ile,1)); 
    for i in range(ile):
        x,y=pts[i]; a=kat[i]; l=L[i]; s=S[i]; o=[]
        for t in (0,.34,.68,1): b=a+zg[i]*t; x_=x+math.cos(b)*l*t; y_=y+math.sin(b)*l*t; w=s*(1-t**1.6)*.5+.18; o.append((x_-math.sin(b)*w,y_+math.cos(b)*w,x_+math.sin(b)*w,y_-math.cos(b)*w))
        for (ox,oy) in ((0,0),)+(((N,0),) if x>N-l-4 else ((-N,0),) if x<l+4 else ())+(((0,N),) if y>N-l-4 else ((0,-N),) if y<l+4 else ()):
            for j in range(3):
                A,B=o[j],o[j+1]; P=np.array([[A[0]-ox,A[1]-oy],[B[0]-ox,B[1]-oy],[B[2]-ox,B[3]-oy],[A[2]-ox,A[3]-oy]],np.float32); Pi=(P*16).astype(np.int32); jas=ciemno+(1-ciemno)*(j+1)/3
                cv2.fillConvexPoly(im,Pi,tuple(float(v) for v in kc[i]*jas),cv2.LINE_AA,4); cv2.fillConvexPoly(h,Pi,float(wys*(j+1.2)/3),cv2.LINE_AA,4)
co=sys.argv[1:] or ['trawa','ziemia','zwir','plyty','piasek']
# ---- trawa: ok. 3 m na kafel, źdźbła od ciemnych przy ziemi do jasnych na wierzchu, trochę suchych i koniczyny ----
if 'trawa' in co:
    M=2.6; PX=M/N; im=np.zeros((N,N,3),np.uint8); im[:]=np.clip(mix(kol('#2b2417'),kol('#3d3422'),szum(1.4)),0,255); h=np.zeros((N,N),np.uint8)
    Z=np.array([kol(x) for x in ('#586028','#667030','#4f5824','#737a36','#5c6630')]); S=np.array([kol(x) for x in ('#8f8450','#a3955e','#7a7040')])
    for ile,dl,sz,b,w,ci in ((52000,(26,58),(3.2,5.2),Z*.52,70,.55),(6000,(26,60),(2.6,4.2),S*.62,90,.6),(46000,(24,56),(3,5),Z*.78,130,.6),(5000,(24,60),(2.4,3.8),S*.85,150,.7),(36000,(20,50),(2.8,4.6),Z*1.06,195,.66),(9000,(18,42),(2.6,4.2),Z*1.24,240,.74),(1700,(20,50),(2.2,3.4),S*1.02,235,.8)): plama(im,h,ile,dl,sz,b,w,ci)
    for _ in range(260):   # koniczyna
        x,y=rng.uniform(20,N-20,2); a=rng.uniform(0,6.28); r=rng.uniform(5,8.5); k=kol('#667a38')*rng.uniform(.8,1.15)
        for j in range(3): cx,cy=x+math.cos(a+j*2.094)*r*.9,y+math.sin(a+j*2.094)*r*.9; cv2.circle(im,(int(cx*16),int(cy*16)),int(r*.86*16),tuple(float(v) for v in k),-1,cv2.LINE_AA,4); cv2.circle(h,(int(cx*16),int(cy*16)),int(r*.86*16),225,-1,cv2.LINE_AA,4)
    c=im.astype(np.float32); hh=gl(h.astype(np.float32)/255,.8); ao=np.clip(.62+.75*(hh-gl(hh,9)+.18),.55,1.12); d=szum(2.2,1,14); c=c*ao[...,None]*mix(np.float32(.90),np.float32(1.10),d)[...,None] if False else c*(ao*(.92+.16*d))[...,None]
    zapisz('trawa',c,hh*.020,.86-.10*hh,M,.55)
# ---- ubita ziemia: jasna sucha skorupa, grudki, kamyki, igły, odciski podeszew ----
if 'ziemia' in co:
    M=3.0; PX=M/N; a=szum(2.3,1,60); b=szum(1.5,6,500); g=szum(.9,60,900); h=.018*a+.007*b+.0022*g
    for _ in range(34):   # odciski butów: wgniecenia z bieżnikiem
        x,y=rng.integers(0,N,2); an=rng.uniform(0,6.28); Lb=.29/PX; q=int(Lb*.62); gr=np.arange(-q,q+1); X,Y=np.meshgrid(gr,gr); u=(X*math.cos(an)+Y*math.sin(an))/Lb; v=(-X*math.sin(an)+Y*math.cos(an))/Lb; sz_=.165+.045*np.sin(u*5.2+.9)+.02*(u>0); m=ss(1.03,.94,np.maximum(abs(u)/.5,0)**4+(abs(v)/sz_)**4)*(1-.8*ss(.03,.0,abs(u+.13))); bi=.5+.5*np.sin(u*78); I=np.ix_((y+gr)%N,(x+gr)%N); si=rng.uniform(.35,1); h[I]=h[I]*(1-.55*m*si)+m*si*(.0035-.007+.0030*bi*(m>.6)); rant=ss(.0,.5,m)*ss(1,.5,m); h[I]+=rant*.003*si
    c=mix(kol('#6e5a42'),kol('#9b8261'),np.clip(.55*a+.45*b,0,1)); c=mix(c,kol('#54432f'),ss(.62,.95,1-b)*.55); c*=(.90+.20*g)[...,None]
    kamyki(h,c,5200,1.6,11,np.array([kol(x) for x in ('#8d8375','#a39a8b','#75695b','#93806a','#6b655e','#b3aa99')]),.55,.45)
    im=np.clip(c,0,255).astype(np.uint8); hu=np.zeros((N,N),np.uint8); Sg=np.array([kol(x) for x in ('#7a4f2c','#8f6236','#5f3f26','#a07a48')]); plama(im,hu,2600,(26,60),(1.5,2.4),Sg,255,.8); plama(im,hu,1200,(10,26),(1.4,2.4),np.array([kol('#5f6b2c'),kol('#7a7a3a')]),255,.7); c=im.astype(np.float32); h+=hu/255*.0016
    ao=np.clip(1+(h-gl(h,7))*46,.70,1.14); zapisz('ziemia',c*ao[...,None],h,.90-.06*b,M,1.0)
# ---- piasek ćwiczebny: przekopany stopami, ziarno, drobne kamyki ----
if 'piasek' in co:
    M=3.2; PX=M/N; a=szum(2.4,1,40); b=szum(1.7,8,300); g=szum(.5,200,1000); h=.020*a+.006*b+.0009*g
    for _ in range(46):
        x,y=rng.integers(0,N,2); an=rng.uniform(0,6.28); Lb=.28/PX; q=int(Lb*.75); gr=np.arange(-q,q+1); X,Y=np.meshgrid(gr,gr); u=(X*math.cos(an)+Y*math.sin(an))/Lb; v=(-X*math.sin(an)+Y*math.cos(an))/Lb; rr=(abs(u)/.52)**2.6+(abs(v)/(.18+.04*np.sin(u*5)))**2.6; m=ss(1.25,.35,rr); rant=ss(2.6,1.5,rr)*ss(.8,1.4,rr); si=rng.uniform(.4,1); I=np.ix_((y+gr)%N,(x+gr)%N); h[I]+=-.011*m*si+.0022*rant*si
    h=gl(h,6.5)+.0024*(szum(1.2,30,500)-.5)+.0011*g; c=mix(kol('#9c8059'),kol('#c9ad80'),np.clip(.5*a+.35*b+.15*g,0,1)); c*=(.86+.28*g)[...,None]; kamyki(h,c,1500,1.3,5,np.array([kol(x) for x in ('#8d8375','#b9a88a','#7a6a55')]),.5,.4); ao=np.clip(1+(h-gl(h,14))*30,.72,1.12); zapisz('piasek',c*ao[...,None],h,.93-.05*g,M,1.0)
# ---- żwir ----
if 'zwir' in co:
    M=2.0; PX=M/N; h=.010*szum(1.8,2,60)+.003*szum(.9,50,700); c=mix(kol('#5d5345'),kol('#7d715f'),szum(1.3))
    kamyki(h,c,30000,3.2,13,np.array([kol(x) for x in ('#9a9184','#b1a999','#7f766a','#a08d74','#6f6a63','#c0b8a8','#8a7a66','#94928d')]),.75,.18); ao=np.clip(1+(h-gl(h,6))*58,.52,1.15); d=szum(2.4,1,9); zapisz('zwir',c*(ao*(.93+.14*d))[...,None],h,.82+.1*szum(1.0),M,.9)
# ---- płyty z kamienia polnego, 4 m na kafel ----
if 'plyty' in co:
    M=3.6; PX=M/N; n=9; P=np.array([[(i+.5+rng.uniform(-.34,.34)+(.5 if j%2 else 0))/n*N,(j+.5+rng.uniform(-.34,.34))/n*N] for j in range(n) for i in range(n)],np.float32)%N
    wx=(szum(2.2,3,40)-.5)*46; wy=(szum(2.2,3,40)-.5)*46; Y,X=np.mgrid[0:N,0:N].astype(np.float32); X+=wx; Y+=wy
    F1=np.full((N,N),1e9,np.float32); F2=F1.copy(); id1=np.zeros((N,N),np.int32); D=[]
    for i,(px,py) in enumerate(P): dx=np.abs(X-px)%N; dx=np.minimum(dx,N-dx); dy=np.abs(Y-py)%N; dy=np.minimum(dy,N-dy); d=np.sqrt(dx*dx+dy*dy); m=d<F1; F2=np.where(m,F1,np.minimum(F2,d)); id1=np.where(m,i,id1); F1=np.where(m,d,F1)
    kr=(F2-F1)*.5; pl=szum(1.7,4,300); kr=kr+(pl-.5)*7; kam=ss(9.5,17,kr); fz=ss(9,46,kr)**.55
    s1=szum(1.9,2,120); s2=szum(1.2,20,800); s3=szum(2.0,1,30); poz=rng.uniform(-.006,.008,len(P))[id1]; nx=rng.uniform(-1,1,len(P))[id1]; ny=rng.uniform(-1,1,len(P))[id1]
    warst=np.sin((s1*3+s3*2)*9)*.5+.5; hk=.030*fz+poz+.007*s1+.0016*s2+.0022*warst; hs=.004*szum(1.6,3,200)+.0015*s2
    B=np.array([kol(x) for x in ('#8d8473','#7c7362','#9c8f78','#887862','#777063','#a39781','#917f67','#827b6c')]); bk=B[rng.integers(0,len(B),len(P))]*rng.uniform(.88,1.12,(len(P),1)); ck=bk[id1].astype(np.float32); ck=mix(ck,ck*.74,ss(.45,.9,s1)); ck=mix(ck,np.minimum(ck*1.24,235),ss(.6,.95,warst*.6+s2*.4)*.6); por=ss(.80,.97,szum(1.5,8,300)); ck=mix(ck,kol('#a9a88f'),por*.45); ck=mix(ck,kol('#6b6040'),ss(40,12,kr)*.38)
    cs=mix(kol('#4f4432'),kol('#7a6a50'),s2); h=hs.copy(); c=cs; kamyki(h,c,9000,1.8,7,np.array([kol(x) for x in ('#9a9184','#7f766a','#a08d74','#6f6a63')]),.7,.2); mch=ss(.55,.80,szum(2.0,2,90))*ss(26,4,kr); c=mix(c,mix(kol('#474d22'),kol('#6c7038'),s2),mch*.9); h=h+mch*.008*(.6+.8*s2)
    h=h*(1-kam)+hk*kam; c=mix(c,ck,kam); mk=ss(.70,.93,szum(1.9,3,160))*kam*ss(60,14,kr); c=mix(c,mix(kol('#54592c'),kol('#787a42'),s2),mk*.75); h+=mk*.003
    ao=np.clip(1+(h-gl(h,11))*20,.55,1.10); zapisz('plyty',c*ao[...,None],h,.80-.14*kam+.12*mch+.06*s2,M,.9)
