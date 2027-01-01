import sys; from texlib import *
W=sys.argv[1]; U,V=np.meshgrid((np.arange(N,dtype=np.float32)+.5)/N,(np.arange(N,dtype=np.float32)+.5)/N); one=np.ones((N,N,1),np.float32)
if W=='drewno':           # kafel 1,1 x 3,0 m = 10 desek po 11 cm, usłojenie wzdluz V
    p=np.floor(U*10).astype(int)%10; g=np.random.default_rng(5); w1=noise(51,1,10,1.,ax=1.,ay=3.); base=U*10%1; off=g.random(10).astype(np.float32)[p]
    wv=noise(52,1,14,1.2,ax=.8,ay=2.5)*.055; ring=(base*5.5+off*9+wv*8+w1*.35); gr=.5+.5*np.cos(2*np.pi*ring*1.6); fib=noise(53,60,1400,.45,ax=1.,ay=22.); por=ss(noise(54,160,1500,.2,ax=1.,ay=14.),1.5,2.6)
    c=mix(hexc('8f6641')*one,hexc('b88a5c'),np.clip(.5+.42*(gr-.5)*1.6+.13*fib,0,1)); tone=g.normal(0,1,10).astype(np.float32)[p]; c=c*(1+.085*tone)[...,None]; c=mix(c,hexc('7d7a72'),ss(noise(55,2,40,1.,ax=1.,ay=3.),.4,3.)*.22); c=mix(c,hexc('4a3220'),por*.45)
    k=np.zeros((N,N),np.float32)
    for q in range(16):
        cx,cy=(g.integers(0,10)+.25+.5*g.random())/10,g.random(); dx=(U-cx+.5)%1-.5; dy=(V-cy+.5)%1-.5; r=np.hypot(dx*1.1,dy*3.*.62); k=np.maximum(k,1-ss(r,.004,.0115))
    c=mix(c,hexc('4d3220'),k*.75); h=fib*.00006+(gr-.5)*.00022-por*.00016+k*.00015; save('Drewno',c,h,1.1,3.,np.clip(.70+.06*fib-.08*(gr-.5)+.06*ss(tone,0,2),.45,1),0,aoh(h,4,350))
if W=='lakier':           # kafel 1 m, neutralna baza mnozona kolorem materialu; lakier proszkowy, tworzywo, ceramika
    f=noise(61,150,520,.2); m=noise(62,2,24,1.2); d=noise(63,20,320,.9); sc=np.zeros((N,N),np.float32); g=np.random.default_rng(9)
    for q in range(520):
        x,y=g.random(2)*N; a=g.random()*np.pi; L=g.exponential(95)+14; 
        for ox in(-N,0,N):
            for oy in(-N,0,N):
                p0=(int((x+ox)*8),int((y+oy)*8)); p1=(int((x+ox+np.cos(a)*L)*8),int((y+oy+np.sin(a)*L)*8)); 
                if max(p0[0],p1[0])<0 or min(p0[0],p1[0])>N*8 or max(p0[1],p1[1])<0 or min(p0[1],p1[1])>N*8: continue
                cv2.line(sc,p0,p1,float(g.uniform(.15,.8)),1,cv2.LINE_AA,3)
    grime=ss(m+.22*d,.3,3.2); c=hexc('ecebe7')*(1+.012*m+.008*d)[...,None]; c=mix(c,hexc('8d877a'),grime*.20); c=mix(c,hexc('b9b6ae'),sc*.42); h=f*.0000085-sc*.000045
    save('Lakier',c,h,1.,1.,np.clip(.56+.05*d+.13*grime+.10*sc,.3,1),0,1-.10*grime)
if W=='ocynk':            # kafel 1 m, krysztaly cynku 8-25 mm
    from scipy.spatial import cKDTree
    g=np.random.default_rng(15); P=g.random((5200,2)); Q=np.concatenate([P+[i,j] for i in(-1,0,1) for j in(-1,0,1)]); id0=np.tile(np.arange(5200),9); tr=cKDTree(Q)
    X=np.stack([U.ravel(),V.ravel()],1); X+= np.stack([noise(71,8,120,1.).ravel(),noise(72,8,120,1.).ravel()],1)*.0016; d,i=tr.query(X,k=2,workers=2); cid=id0[i[:,0]].reshape(N,N); e=(d[:,1]-d[:,0]).reshape(N,N).astype(np.float32); del d,i,X
    tn=g.normal(0,1,5200).astype(np.float32)[cid]; an=(g.random(5200)*np.pi).astype(np.float32)[cid]; lam=.5+.5*np.sin((U*np.cos(an)+V*np.sin(an))*2*np.pi*240); m=noise(73,2,30,1.1); f=noise(74,200,1500,.3); ox=ss(noise(75,3,140,.9),1.25,2.6)
    c=hexc('b3b8ba')*(1+.036*tn+.022*lam*ss(e,.001,.004)+.012*f)[...,None]; c=mix(c,hexc('8a8f90'),(1-ss(e,0,.0011))*.25); c=mix(c,hexc('d6d7d3'),ox*.5); h=tn*.000012+f*.000006+ox*.00003
    save('Ocynk',c,h,1.,1.,np.clip(.40+.05*tn+.05*m*.5+.30*ox,.22,1),np.clip(1-ox*.55,0,1),None)
if W=='posadzka':         # kafel 2 m, guma z granulatem EPDM, slady podeszew
    f=noise(81,280,850,.15); g1=ss(noise(82,350,900,0.),1.35,1.75); g2=ss(noise(83,350,900,0.),1.75,2.05); m=noise(84,2,20,1.2); d=noise(85,20,400,.8); c=hexc('666b6e')*(1+.07*f+.03*m)[...,None]; c=mix(c,hexc('9ba1a3'),g1*.75); c=mix(c,hexc('5c8446'),g2*.85); c=mix(c,hexc('8d8676'),ss(m+.2*d,.0,3.)*.24)
    h=f*.00009+(g1+g2)*.00008; save('Posadzka',c,h,2.,2.,np.clip(.84+.04*f+.05*ss(m,0,2)-.09*g1,.5,1),0,aoh(h,5,700))
if W=='plytka':           # kafel 2 m, plytki 20 x 20 cm, fuga 3 mm
    C=10; i=np.floor(U*C).astype(int)%C; j=np.floor(V*C).astype(int)%C; fu=U*C%1; fv=V*C%1; d=np.minimum(np.minimum(fu,1-fu),np.minimum(fv,1-fv))*.2+noise(91,10,160,1.)*.00018; g=np.random.default_rng(4); tn=g.normal(0,1,(10,10)).astype(np.float32)[j,i]; tx=g.normal(0,1,(10,10)).astype(np.float32)[j,i]; ty=g.normal(0,1,(10,10)).astype(np.float32)[j,i]
    fg=1-ss(d,.0013,.0023); fz=ss(d,.0013,.0042); f=noise(92,80,700,.5); m=noise(93,2,30,1.1); c=hexc('cfd6d5')*(1+.022*tn+.008*f+.01*m)[...,None]; c=mix(c,hexc('9b9a92')*(1+.05*f)[...,None],fg); c=mix(c,hexc('b9b39f'),ss(m,.7,2.6)*.18)
    h=.0016*fz+f*.000012+(tx*(fu-.5)+ty*(fv-.5))*.00025*fz; save('Plytka',c,h,2.,2.,np.clip(.20+.03*f+.10*ss(m,.5,2.5)+.62*fg,.1,1),0,aoh(h,8,260))
if W=='przezrocza':       # kafel 1 m: kurz, zacieki, rysy; A = krycie (mnozone krycia materialu)
    m=noise(101,2,40,1.1); d=noise(102,40,1200,.4); dr=ss(noise(103,20,420,.4,ax=1.,ay=14.),1.2,3.); sp=ss(noise(104,220,700,.1),2.5,3.1); sm=ss(m+.25*d,.6,2.6); a=np.clip(.62+.16*sm+.22*dr+.30*sp,0,1); c=mix(one*hexc('f2f6f6'),hexc('c9c5b6'),np.clip(sm*.5+dr*.5+sp*.6,0,1)); 
    png('BO_Przezrocza_BaseColorAlpha_4K',np.concatenate([c,a[...,None]],-1)); o=np.ones((N,N,3),np.float32); o[...,1]=np.clip(.45+.25*sm+.3*dr+.3*sp+.04*d,0,1); o[...,2]=0; png('BO_Przezrocza_ORM_4K',o,True)
