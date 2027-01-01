import sys; from texlib import *
N=4096
def grid(n=N):
    y,x=np.mgrid[0:n,0:n].astype(F); return x+.5,y+.5
def cracks(n,cells,seed,w,wa=30):
    wx=noise(n,seed+1,20,400,1.4)*wa; wy=noise(n,seed+2,20,400,1.4)*wa
    d,_=worley(n,cells,seed,2,1,np.stack([wx,wy],-1))
    e=d[...,1]-d[...,0]
    return 1-ss(0,w,e)
def cegla():
    X,Y=grid(); bw,bh=N/12,N/40; mm=3120/N
    X=X+noise(N,1,8,60,1)*1.6; Y=Y+noise(N,2,8,60,1)*1.4+noise(N,20,300,2000,1.5)*2
    row=np.floor(Y/bh).astype(int)%40; Xo=X+(row%2)*bw/2
    colm=np.floor(Xo/bw).astype(int)%12
    fx=(Xo%bw); fy=(Y%bh)
    r=np.random.default_rng(3); R=r.random((40,12,4)).astype(F); rid=R[row,colm]
    m=6.5+rid[...,3]*1.5
    ed=np.minimum(np.minimum(fx,bw-fx),np.minimum(fy,bh-fy))
    b=ss(m-2.2,m+3.0,ed)                      # 1 = cegla, 0 = spoina
    fine=noise(N,4,2.2,14,.6); med=noise(N,5,10,90,1.2); big=noise(N,6,300,2600,1.6); big2=noise(N,7,200,1500,1.4)
    pal=np.array([[.41,.245,.20],[.46,.285,.225],[.37,.215,.185],[.49,.33,.265],[.335,.215,.195],[.44,.27,.215]],F)
    pi=(rid[...,0]*5.999).astype(int); c=pal[pi]*(0.88+.24*rid[...,1:2]); g_=c.mean(-1,keepdims=True); c=(g_+(c-g_)*.62)*.98
    c=c*(1+.055*fine[...,None]+.075*med[...,None])
    mort=solid(N,(.47,.45,.415))*(1+.06*fine[...,None]+.06*med[...,None])
    spall=ss(1.15,1.55,med*.55+big2*.75+(rid[...,2]-.5)*1.6)*b
    c=lerp(c,C(.50,.34,.27)*(1+.09*fine[...,None]),spall*.75)
    c=lerp(mort,c,b)
    soot=ss(-.4,2.6,big); c=c*(1-.24*soot[...,None])
    eff=ss(1.0,2.4,big2-.35*big)*ss(-.6,1.2,med); c=lerp(c,C(.62,.60,.56),eff*.33)
    miss=ss(1.5,1.9,noise(N,8,30,300,1.3))*(1-b)
    h=b*(5.0+(rid[...,1]-.5)*1.6)+fine*.16+med*.28-spall*(2.4+fine*.4)-miss*5-(1-b)*.0+(1-b)*fine*.3
    rough=.88+.05*fine*.4-.06*soot
    save('T_Cegla',c,h,rough,np.zeros_like(h),mm,3000/N)
def tynk():
    mm=4000/N; fine=noise(N,11,2.2,9,.3); med=noise(N,12,12,120,1.3); big=noise(N,13,300,2500,1.7); tr=noise(N,14,30,500,1.4,1,3)
    c=solid(N,(.60,.585,.545))*(1+.022*fine[...,None]+.03*med[...,None]+.045*big[...,None])
    pe=noise(N,15,40,900,1.65); pe=pe+.55*noise(N,19,500,3000,1.7); pm=ss(2.35,2.45,pe+.10*fine+.08*med)
    c=lerp(c,C(.47,.44,.405)*(1+.07*fine[...,None]+.08*med[...,None]),pm)
    rim=ss(2.22,2.35,pe+.1*fine+.08*med)*(1-pm); c=c*(1+.05*rim[...,None])
    cr=cracks(N,7,16,2.6,60)*ss(.2,1.0,noise(N,17,300,1800,1.5)); c=c*(1-.45*cr[...,None])
    dirt=ss(.3,2.4,noise(N,18,200,2200,1.5,.40,1)); c=lerp(c,c*C(.80,.80,.77),dirt)
    h=fine*.16+med*.22+tr*.55-pm*(3.2+fine*.25)-cr*1.4+rim*.35
    save('T_Tynk',c,h,.86+.03*fine-.04*dirt+.06*pm,np.zeros_like(h),mm)
def lamperia():
    mm=4000/N; fine=noise(N,21,3,12,.4); med=noise(N,22,15,160,1.3); big=noise(N,23,300,2500,1.7); orange=noise(N,24,8,26,.2)
    c=solid(N,(.40,.435,.385))*(1+.012*fine[...,None]+.03*med[...,None]+.05*big[...,None])
    ch=noise(N,25,10,260,1.45); m1=ss(1.95,2.03,ch+.05*fine); m2=ss(2.25,2.32,ch+.05*fine)
    c=lerp(c,C(.60,.60,.55)*(1+.04*fine[...,None]),m1); c=lerp(c,C(.50,.46,.415)*(1+.06*fine[...,None]),m2)
    s=np.zeros((N,N),np.float32); r=np.random.default_rng(26)
    for i in range(420):
        x,y=r.random(2)*N; a=r.normal(0,.35); L=r.exponential(90)+15
        for ox in(-N,0,N): cv2.line(s,(int(x+ox),int(y)),(int(x+ox+np.cos(a)*L),int(y+np.sin(a)*L)),float(r.random()*.8+.2),1,cv2.LINE_AA)
    c=lerp(c,C(.50,.54,.49),s*.55); d=ss(.4,2.3,big); c=c*(1-.13*d[...,None])
    h=orange*.06+med*.12-m1*.35-m2*1.6-s*.12
    save('T_Lamperia',c,h,.36+.05*med*.5+.28*m1+.2*m2+.12*d+s*.1,np.zeros_like(h),mm)
def beton():
    mm=4000/N; fine=noise(N,31,2.3,12,.45); med=noise(N,32,12,150,1.3); big=noise(N,33,300,2600,1.7); ver=noise(N,34,60,1600,1.4,.14,1)
    c=solid(N,(.475,.478,.465))*(1+.03*fine[...,None]+.045*med[...,None]+.06*big[...,None])
    d,i=worley(N,88,35,1); r=np.random.default_rng(36).random(88*88).astype(F); rad=np.where(r>.72,(r-.72)*26+1.2,0)[i]
    pit=1-ss(.65,1.05,d[...,0]/(rad+1e-3)); c=c*(1-.36*pit[...,None])
    cr=cracks(N,5,37,2.4,70)*ss(.5,1.2,noise(N,38,300,1800,1.5)); c=c*(1-.42*cr[...,None])
    st=ss(.5,2.3,ver); c=lerp(c,c*C(.74,.74,.71),st*.8)
    ag=ss(1.55,1.75,noise(N,39,20,500,1.5)+.12*fine); stones=noise(N,40,7,22,.2)
    c=lerp(c,(C(.44,.43,.405))*(1+.13*stones[...,None]),ag*.8)
    h=fine*.10+med*.20-pit*1.6-cr*1.3-ag*(1.2-stones*.5)
    save('T_Beton',c,h,.82+.03*fine-.07*st+.05*ag,np.zeros_like(h),mm)
def plac():
    mm=6000/N; X,Y=grid(); S=N/2; wob=noise(N,41,20,200,1.2)
    dx=np.abs((X+wob*1.0+S/2)%S-S/2); dy=np.abs((Y+wob*1.0+S/2)%S-S/2); j=np.minimum(dx,dy); jm=1-ss(4.0,7.5,j)
    sl=(np.floor(X/S)%2+2*(np.floor(Y/S)%2)).astype(int); tint=np.array([1.0,.93,1.055,.965],F)[sl]
    fine=noise(N,42,2.2,8,.35); med=noise(N,43,10,130,1.25); big=noise(N,44,300,3000,1.7); stones=noise(N,45,5,14,.1)
    c=solid(N,(.455,.455,.44))*(tint*(1+.045*fine+.05*med+.055*big))[...,None]
    wear=ss(-.2,1.5,noise(N,46,60,1200,1.5)); c=lerp(c,C(.43,.42,.395)*(1+.17*stones[...,None]),wear*.5)
    cr=cracks(N,4,47,2.6,90)*ss(.0,.8,noise(N,48,300,2000,1.5)); c=c*(1-.5*cr[...,None])
    chip=(1-ss(6,34+10*med,j))*ss(.7,1.2,noise(N,49,25,260,1.3)); c=lerp(c,C(.36,.35,.33)*(1+.15*stones[...,None]),chip)
    mossn=ss(.55,1.5,noise(N,50,80,900,1.4)); jc=lerp(solid(N,(.17,.165,.155)),C(.205,.24,.13)*(1+.22*fine[...,None]+.15*stones[...,None]),mossn)
    c=lerp(c,jc,jm); hal=(1-ss(8,42,j))*mossn*(1-jm)*ss(-.3,1.0,med); c=lerp(c,C(.27,.30,.19),hal*.4)
    oil=ss(3.4,4.6,noise(N,51,150,1400,1.7)); c=c*(1-.20*oil[...,None])
    dust=ss(.3,2.,noise(N,52,200,2500,1.6)); c=lerp(c,C(.50,.48,.435),dust*.22)
    h=fine*.13+med*.35+stones*.35*wear-jm*(7-3.5*mossn)-cr*2.4-chip*(3-stones*.6)+big*.35
    save('T_PlacBeton',c,h,.88-.30*oil+.03*fine,np.zeros_like(h),mm)
def asfalt():
    mm=3000/N; d,i=worley(N,300,53,2,.95); rnd=np.random.default_rng(54).random(300*300).astype(F)[i]
    st=ss(0,5,d[...,1]-d[...,0]); fine=noise(N,55,2.2,8,.3); med=noise(N,56,20,300,1.3); big=noise(N,57,400,2600,1.7)
    base=.275+.085*(rnd-.5)+.018*med+.022*big
    c=np.stack([base*1.0,base*.995,base*.975],-1)*(1+.05*fine[...,None]); c=lerp(C(.135,.133,.13)*np.ones((N,N,1),F),c,st*.75+.25)
    pick=ss(.965,.985,rnd)*st; c=lerp(c,C(.42,.40,.37),pick*.6)
    cr=cracks(N,6,58,3.2,80)*ss(.3,1.,noise(N,59,300,1800,1.5)); c=c*(1-.45*cr[...,None])
    dust=ss(.4,2.2,noise(N,60,150,2000,1.6)); c=lerp(c,C(.40,.385,.35),dust*.25)
    h=st*(1.5+1.1*rnd)+med*.35-cr*3+fine*.08
    save('T_Asfalt',c,h,.90-.05*pick+.02*fine,np.zeros_like(h),mm)
def grunt():
    mm=4000/N; fine=noise(N,61,2.3,10,.4); med=noise(N,62,15,220,1.3); big=noise(N,63,300,2800,1.7)
    soil=C(.27,.235,.19)*(1+.10*fine[...,None]+.12*med[...,None]+.10*big[...,None]); h=med*2.2+fine*.45; c=soil
    for k,(cells,seed,cov,hh) in enumerate([(230,64,.45,3.5),(110,66,.33,8.0)]):
        w=np.stack([noise(N,seed+20,14,60,1)*2.6,noise(N,seed+21,14,60,1)*2.6],-1)
        d,i=worley(N,cells,seed,1,.9,w); q=np.random.default_rng(seed+1).random((cells*cells,3)).astype(F)[i]
        rad=N/cells*(.24+.26*q[...,0]); on=(q[...,1]<cov+.10*med)
        t=np.clip(1-(d[...,0]/rad)**2,0,1)*on; m=ss(.02,.18,t); g=.27+.17*q[...,2]
        sc=np.stack([g,g*.955,g*.87],-1)*(1+.06*fine[...,None]); c=lerp(c*(1-.25*ss(0,.02,t)[...,None]*(1-m[...,None])),sc,m); h=np.where(t>0,np.maximum(h,h*.4+np.sqrt(t)*hh),h)
    ov=np.zeros((N,N,3),np.float32); al=np.zeros((N,N),np.float32); r=np.random.default_rng(68)
    for i in range(5200):   # igliwie i drobne galazki
        x,y=r.random(2)*N; a=r.random()*np.pi; L=r.uniform(28,62); col=[(.34,.235,.13),(.27,.19,.11),(.42,.32,.19)][r.integers(3)]
        for ox in(-N,0,N):
            for oy in(-N,0,N):
                p=(int(x+ox),int(y+oy)); e=(int(x+ox+np.cos(a)*L),int(y+oy+np.sin(a)*L))
                if max(p[0],e[0])<0 or min(p[0],e[0])>N or max(p[1],e[1])<0 or min(p[1],e[1])>N: continue
                cv2.line(ov,p,e,col,2,cv2.LINE_AA); cv2.line(al,p,e,1.,2,cv2.LINE_AA)
    c=lerp(c,ov/np.maximum(al,1e-3)[...,None],al*.85); h=h+al*1.3
    save('T_Grunt',c,h,.95+.02*fine,np.zeros_like(h),mm)
def posadzka():
    mm=4000/N; fine=noise(N,71,2.5,14,.5); med=noise(N,72,20,240,1.3); big=noise(N,73,300,2800,1.7); arc=noise(N,74,40,900,1.5,1,1.6)
    c=solid(N,(.40,.40,.385))*(1+.022*fine[...,None]+.045*med[...,None]+.075*big[...,None])
    pol=ss(-.4,1.5,arc); c=c*(1-.07*pol[...,None])
    oil=ss(1.55,3.0,noise(N,75,160,1600,1.7)); c=c*(1-.24*oil[...,None])*np.where(oil[...,None]>0,C(1.0,.985,.95),1)
    cr=cracks(N,4,76,2.2,80)*ss(.1,.8,noise(N,77,300,1800,1.5)); c=c*(1-.5*cr[...,None])
    pt=ss(2.45,2.52,noise(N,78,10,200,1.35)); c=lerp(c,C(.33,.32,.30)*(1+.12*fine[...,None]),pt)
    dust=ss(.1,2.,noise(N,79,150,2200,1.6)); c=lerp(c,C(.50,.485,.45),dust*.26)
    h=fine*.05+med*.13-cr*1.2-pt*2.2
    save('T_Posadzka',c,h,.62-.14*pol-.16*oil+.18*dust+.2*pt,np.zeros_like(h),mm)
def terakota():
    mm=2000/N; X,Y=grid(); S=N/10; ed=np.minimum(np.minimum(X%S,S-X%S),np.minimum(Y%S,S-Y%S)); ix=(X//S).astype(int)%10; iy=(Y//S).astype(int)%10
    R=np.random.default_rng(81).random((10,10,4)).astype(F)[iy,ix]; g=1-ss(3.0,5.5,ed)
    fine=noise(N,82,2.5,14,.5); med=noise(N,83,20,240,1.3); big=noise(N,84,300,2600,1.7)
    dark=((ix+iy)%2)[...,None].astype(F); c=lerp(solid(N,(.50,.455,.375)),C(.355,.27,.215),dark[...,0])*(.93+.14*R[...,:1])*(1+.025*fine[...,None]+.03*med[...,None])
    spk=ss(1.6,2.2,noise(N,85,3,9,.2)); c=c*(1-.12*spk[...,None])
    ch=(1-ss(5,40+16*med,ed))*ss(1.05,1.35,noise(N,86,20,240,1.3)+R[...,1]*.5-.25); c=lerp(c,C(.47,.38,.31)*(1+.08*fine[...,None]),ch)
    brk=cracks(N,3,87,2,60)*(R[...,2]>.9); c=c*(1-.6*brk[...,None])
    c=lerp(c,C(.225,.21,.19)*(1+.15*fine[...,None]),g); d=ss(.2,2.2,big); c=c*(1-.15*d[...,None])
    h=-g*1.8+med*.05-ch*2+(R[...,3]-.5)*.7*(1-g)-brk*.8
    save('T_Terakota',c,h,.42+.10*d+.4*g+.35*ch+.05*med,np.zeros_like(h),mm)
def metal(name,seed,paint,var,rust,bare,mm,rp=.55):
    fine=noise(N,seed,2.5,10,.4); med=noise(N,seed+1,15,200,1.3); big=noise(N,seed+2,300,2600,1.7); str_=noise(N,seed+3,20,1600,1.3,.12,1)
    c=solid(N,paint)*(1+.012*fine[...,None]+.03*med[...,None]+var*big[...,None]); chalk=ss(-.3,2.,str_); c=lerp(c,c*.72+C(.55,.56,.53)*.28,chalk*.6)
    rn=.86*noise(N,seed+4,6,420,1.5)+.80*noise(N,seed+5,400,2600,1.7); m=ss(rust,rust+.10,rn+.07*fine); halo=ss(rust-.55,rust+.05,rn)*(1-m)
    rc=lerp(C(.235,.125,.075)*np.ones((N,N,1),F),C(.40,.225,.115),ss(-1.2,1.4,noise(N,seed+6,4,60,.9)))*(1+.12*fine[...,None])
    c=lerp(c,C(.36,.245,.15),halo*.30); c=lerp(c,rc,m)
    dr=ss(1.0,2.6,noise(N,seed+7,10,900,1.25,.06,1))*ss(rust-1.4,rust-.2,rn); c=lerp(c,C(.33,.21,.125),dr*.28*(1-m))
    s=np.zeros((N,N),np.float32); r=np.random.default_rng(seed+8)
    for i in range(260):
        x,y=r.random(2)*N; a=r.random()*np.pi; L=r.exponential(80)+12
        for ox in(-N,0,N): cv2.line(s,(int(x+ox),int(y)),(int(x+ox+np.cos(a)*L),int(y+np.sin(a)*L)),float(r.random()*.7+.3),1,cv2.LINE_AA)
    s*=(1-m); c=lerp(c,C(*bare),s*.7)
    h=fine*.02+med*.05+m*(.25+fine*.14)-s*.1+halo*.12
    save(name,c,h,rp+.10*chalk+.03*med+.34*m-.12*s,s*.75*(1-m),mm)
def blacha(): metal('T_BlachaZielona',91,(.335,.385,.335),.045,2.45,(.55,.55,.53),2000/N,.50)
def stal(): metal('T_StalRdza',111,(.255,.26,.262),.05,1.65,(.50,.50,.49),2000/N,.56)
def ocynk():
    mm=2000/N; w=np.stack([noise(N,131,10,80,1)*7,noise(N,132,10,80,1)*7],-1); d,i=worley(N,110,133,1,1,w); q=np.random.default_rng(134).random((110*110,2)).astype(F)[i]
    fine=noise(N,135,2.5,10,.4); med=noise(N,136,20,260,1.3); st=noise(N,137,30,1600,1.35,.12,1)
    g=.56+.085*(q[...,0]-.5)+.018*med; c=np.stack([g*.985,g,g*1.01],-1)*(1+.012*fine[...,None])
    wr=ss(.9,2.3,st+.4*med); c=lerp(c,C(.60,.60,.585),wr*.5); dr=ss(.8,2.4,noise(N,138,150,1900,1.6)); c=c*(1-.24*dr[...,None])
    rs=ss(2.35,2.5,noise(N,139,6,240,1.4)+.06*fine); c=lerp(c,C(.36,.215,.12)*(1+.12*fine[...,None]),rs)
    h=med*.05+fine*.012+(q[...,1]-.5)*.03+rs*.2
    save('T_Ocynk',c,h,.44+.10*(q[...,1]-.5)+.28*wr+.12*dr+.35*rs,1-.75*wr*.6-rs,mm)
def ryfel():
    mm=2000/N; X,Y=grid(); S=N/50; ix=(X//S).astype(int); iy=(Y//S).astype(int); u=(X%S)/S-.5; v=(Y%S)/S-.5; k=((ix+iy)%2)*2-1
    a=(u+k*v)*.7071; b=(u-k*v)*.7071; e=(a/.46)**2+(b/.115)**2; bump=np.clip(1-e,0,1)**.5
    fine=noise(N,141,2.5,12,.4); med=noise(N,142,20,260,1.3); rn=noise(N,143,8,500,1.5); m=ss(1.0,1.15,rn+.06*fine)*(1-ss(.3,.8,bump)); wear=ss(.35,.9,bump)*ss(-.8,1.,noise(N,144,300,2000,1.6))
    c=solid(N,(.245,.25,.25))*(1+.03*fine[...,None]+.05*med[...,None]); c=lerp(c,C(.29,.17,.10)*(1+.14*fine[...,None]),m); c=lerp(c,C(.50,.495,.48),wear*.8)
    save('T_BlachaRyflowana',c,bump*1.6+fine*.03+med*.05+m*.15,.60-.24*wear+.25*m,wear*.9,mm)
def szklo_zbr():
    mm=2000/N; X,Y=grid(); S=N/160; d=np.minimum(np.abs((X+S/2)%S-S/2),np.abs((Y+S/2)%S-S/2)); w=1-ss(.6,1.7,d)
    med=noise(N,151,24,300,1.4); big=noise(N,152,300,2600,1.7); st=noise(N,153,20,1600,1.4,.10,1); fine=noise(N,154,4,12,.4)
    dust=ss(-1.2,2.4,.6*big+.55*st+.35*med+.12*fine); a=.60+.31*dust; a=np.maximum(a,w*.93)
    c=lerp(solid(N,(.57,.60,.565)),C(.63,.615,.555),dust); c=lerp(c,C(.21,.205,.19),w*.85); a=np.round(a*64)/64
    save('T_SzkloZbrojone',np.round(c*128)/128,noise(N,155,14,60,.6)*.05+w*.05,.34+.42*dust,w*.4,mm,alpha=a,ao=np.ones_like(a))
def szklo():
    mm=2000/N; med=noise(N,161,24,300,1.4); big=noise(N,162,300,2600,1.7); st=noise(N,163,16,1600,1.4,.08,1); fine=noise(N,164,4,14,.4)
    dust=ss(-.4,2.8,.6*big+.6*st+.3*med+.12*fine); a=np.round((.17+.42*dust)*64)/64
    c=lerp(solid(N,(.40,.44,.43)),C(.56,.545,.485),dust)
    save('T_SzkloBrudne',np.round(c*128)/128,med*.01,.09+.5*dust,np.zeros_like(a),mm,alpha=a,ao=np.ones_like(a))
def siatka():
    n=2048; mm=500/n; y,x=np.mgrid[0:n,0:n].astype(F); S=n/10
    A=((x+y)%S); B=((x-y)%S); dA=np.minimum(A,S-A)/1.4142; dB=np.minimum(B,S-B)/1.4142; r=6.5
    hA=np.sqrt(np.clip(1-(dA/r)**2,0,1)); hB=np.sqrt(np.clip(1-(dB/r)**2,0,1)); ov=(((x+y)//S+(x-y)//S)%2); a=np.maximum(hA,hB); al=ss(.02,.2,a)
    h=np.where(ov>0,np.maximum(hA*1.6,hB),np.maximum(hA,hB*1.6))*1.4; med=noise(n,171,10,160,1.3); fine=noise(n,172,3,12,.4); g=.47+.03*med
    c=np.stack([g,g*1.01,g],-1); rs=ss(.7,1.5,med+.3*fine); c=lerp(c,C(.33,.21,.13),rs*.75)
    save('T_Siatka',np.round(c*64)/64,h,.52+.3*rs,.85-.8*rs,mm,alpha=al,ao=np.ones((n,n),F))
ALL=dict(cegla=cegla,tynk=tynk,lamperia=lamperia,beton=beton,plac=plac,asfalt=asfalt,grunt=grunt,posadzka=posadzka,terakota=terakota,blacha=blacha,stal=stal,ocynk=ocynk,ryfel=ryfel,szklo_zbr=szklo_zbr,szklo=szklo,siatka=siatka)
if __name__=='__main__':
    for k in (sys.argv[1:] or ALL): ALL[k]()
