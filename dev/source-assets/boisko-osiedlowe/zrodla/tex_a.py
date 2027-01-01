import sys,time; from texlib import *
t0=time.time(); W=sys.argv[1:]
U,V=np.meshgrid((np.arange(N,dtype=np.float32)+.5)/N,(np.arange(N,dtype=np.float32)+.5)/N)
if 'trawa' in W:          # kafel 2 m; wlokno 35 mm x 1,5 mm, granulat w szczelinach
    T=2.; px=T/N; g=np.random.default_rng(7); nb=185000
    row=np.round(g.random(nb)*126)/126; x0=(row+g.normal(0,.0012,nb))%1; y0=g.random(nb); ang=g.normal(1.25,.75,nb)+np.where(g.random(nb)<.5,0,np.pi)*(g.random(nb)<.35); ln=g.uniform(.018,.040,nb)/T; top=g.uniform(.25,1,nb); cur=g.normal(0,.55,nb); tone=g.random(nb); K=88
    t=np.linspace(0,1,K)[None,:]; an=ang[:,None]+cur[:,None]*t; dx=np.cos(an)*ln[:,None]/K; dy=np.sin(an)*ln[:,None]/K; X=(x0[:,None]+np.cumsum(dx,1)).astype(np.float32); Y=(y0[:,None]+np.cumsum(dy,1)).astype(np.float32); H=(top[:,None]*(.35+.65*np.sin(t*2.2))).astype(np.float32)
    idx=[];hh=[];tt=[];sh=[]
    for o in(-1.,0.,1.):
        ix=(np.floor((X-np.sin(an)*o*px/T)*N).astype(np.int32))%N; iy=(np.floor((Y+np.cos(an)*o*px/T)*N).astype(np.int32))%N; c=1-(o/1.7)**2
        idx.append((iy*N+ix).ravel()); hh.append((H*(.86+.14*c)).astype(np.float32).ravel()); tt.append(np.broadcast_to(tone[:,None],X.shape).astype(np.float32).ravel()); sh.append(np.broadcast_to(.70+.30*c+.12*t,X.shape).astype(np.float32).ravel())
    idx=np.concatenate(idx);hh=np.concatenate(hh);tt=np.concatenate(tt);sh=np.concatenate(sh); o=np.argsort(hh,kind='stable'); idx=idx[o]
    hm=np.full(N*N,-1,np.float32); hm[idx]=hh[o]; tn=np.zeros(N*N,np.float32); tn[idx]=tt[o]; sd=np.ones(N*N,np.float32); sd[idx]=sh[o]; del idx,hh,tt,sh,o,X,Y,H,dx,dy,an
    hm=hm.reshape(N,N);tn=tn.reshape(N,N);sd=sd.reshape(N,N); bare=hm<0
    gr=noise(11,300,1100,.2); gb=noise(12,300,900,.0); soil=mix(hexc('2b2a27')*np.ones((N,N,1),np.float32),hexc('57503f'),ss(gb,.6,1.6))*(1+.10*gr[...,None]); hg=np.clip(.10+.05*gr,0,.25)
    h=np.where(bare,hg,hm*.9+.1).astype(np.float32); ao=aoh(h,7,1.25); ao=np.clip(ao,.3,1)
    a,b,c=hexc('4c7040'),hexc('5d7f45'),hexc('7f8a52'); col=mix(a*np.ones((N,N,1),np.float32),b,ss(tn,.35,.75)); col=mix(col,c,(tn>.955).astype(np.float32)); col=col*sd[...,None]*(.55+.45*ao[...,None])*(.86+.2*hm.clip(0,1)[...,None]); base=np.where(bare[...,None],soil*.95,col)
    wcol=mix(hexc('d9dcd2')*np.ones((N,N,1),np.float32),hexc('f0f1ea'),ss(tn,.2,.8))*(.80+.20*sd[...,None])*(.62+.38*ao[...,None]); wb=np.where(bare[...,None],soil*1.25,wcol); wb=mix(wb,wb*hexc('b9b6a0'),ss(noise(13,3,40,.8),.6,2.2)*.35)
    r=np.where(bare,.95,.66+.14*(1-sd)+.08*tn).astype(np.float32); hb=blur(h,.7)
    save('Trawa',base,hb*.010,T,T,r,0,ao,k=.55); png('BO_Linia_BaseColor_4K',wb,True)
if 'kostka' in W:         # kafel 2 m; kostka 200 x 100 mm w jodelke, fuga 3 mm, faza 4 mm
    T=2.; C=20; i=np.floor(U*C).astype(int); j=np.floor(V*C).astype(int); fu=U*C-i; fv=V*C-j; t=(i-j)%4
    bx=np.where(t==1,i-1,i); by=np.where(t==2,j-1,j); hor=t<2; lu=np.where(hor,(fu+(t==1))/2,fu); lv=np.where(hor,fv,(fv+(t==2))/2); du=np.minimum(lu,1-lu)*np.where(hor,.2,.1); dv=np.minimum(lv,1-lv)*np.where(hor,.1,.2)
    rc=.004; d=np.where((du<rc)&(dv<rc),rc-np.hypot(rc-du,rc-dv),np.minimum(du,dv)); wob=noise(21,20,260,1.)*.00045; d=d+wob; bid=((bx%C)*53+(by%C)*17+hor*977)%4093
    g=np.random.default_rng(3); tone=g.normal(0,1,4093).astype(np.float32)[bid]; warm=g.random(4093).astype(np.float32)[bid]; tilt=g.normal(0,1,(2,4093)).astype(np.float32)
    fug=1-ss(d,.0012,.0024); faz=ss(d,.0015,.0062); f1=noise(22,250,900,.35); f2=noise(23,30,300,.8); f3=noise(24,2,22,1.2); pit=ss(noise(25,180,700,.2),2.0,2.9)
    h=.0045*faz+f1*.00013+f2*.0001-pit*.0008+(tilt[0][bid]*(lu-.5)+tilt[1][bid]*(lv-.5))*.0007*faz; h=np.where(fug>.5,-.0015+f1*.0004,h)
    c=mix(hexc('8c8b87')*np.ones((N,N,1),np.float32),hexc('978f84'),warm*.7)*(1+.055*tone[...,None]+.045*f1[...,None]+.03*f2[...,None]); agg=ss(noise(26,500,1500,0.),1.7,2.3); c=mix(c,hexc('5d5b57'),agg*.55); agg2=ss(noise(27,500,1500,0.),1.9,2.5); c=mix(c,hexc('c3beb2'),agg2*.5)
    c=c*(1-.13*ss(f3,.4,2.)[...,None]); sand=hexc('6e6555')*(1+.14*f1[...,None]); moss=ss(noise(28,4,60,.9),1.1,2.2); sand=mix(sand,hexc('4c5438'),moss*.7); c=mix(c,sand,fug); c=mix(c,c*.82,(1-faz)*.8)
    save('Kostka',c,h,T,T,np.clip(.80+.05*f1-.05*ss(f3,0,2)+.1*fug,.5,1),0,aoh(h,9,90))
if 'beton' in W:          # kafel 2 m
    T=2.; f1=noise(31,250,850,.3);f2=noise(32,20,250,.9);f3=noise(33,2,20,1.3); por=ss(noise(34,120,520,.1),2.25,3.1); cr=np.abs(noise(35,2,60,1.6)); crk=(1-ss(cr,.0,.012))*ss(noise(36,1,5,1.),.5,1.4)
    h=f1*.00009+f2*.00016-por*.0016-crk*.0011; c=hexc('a3a19a')*(1+.035*f1+.04*f2+.05*f3)[...,None]; c=mix(c,hexc('7f7b70'),ss(f3,.9,2.4)*.35); c=mix(c,hexc('5c5952'),np.clip(por*.7+crk*.75,0,1)); save('Beton',c,h,T,T,np.clip(.84+.05*f2+.04*f1,.55,1),0,aoh(h,6,260))
if 'tynk' in W:           # kafel 3 m, V=0 to poziom podlogi: brud przy cokole
    T=3.; y=V*T; f1=noise(41,300,850,.25);f2=noise(42,40,350,.7);f3=noise(43,2,16,1.3); gz=blur(np.clip(f1,-.5,3),1.1); h=gz*.00033+f2*.00018
    st=noise(44,6,420,.6,ax=.16,ay=1.); low=np.exp(-y/.22); wl=noise(45,3,70,1.,ax=1.,ay=1.); scf=ss(noise(46,20,500,.5,ax=1.,ay=.12),1.9,2.9)*np.exp(-((y-.55)/.45)**2)
    c=hexc('dedcd5')*(1+.018*f1+.02*f2+.018*f3)[...,None]; c=mix(c,hexc('8b7d69'),np.clip(low*(.30+.17*wl),0,.5)); drip=ss(noise(47,8,300,.3,ax=.05,ay=1.) if 0 else noise(47,10,260,.5,ax=1.,ay=9.),1.5,3.)*ss(y,.2,2.6)*.16; c=mix(c,hexc('7c776c'),drip); c=mix(c,hexc('4a4a48'),scf*.28)
    save('Tynk',c,h,T,T,np.clip(.86+.03*f2-.12*scf,.5,1),0,np.clip(aoh(h,5,420)*(1-.25*low),.3,1))
print('czas',round(time.time()-t0,1))
