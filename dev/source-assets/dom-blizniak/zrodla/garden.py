from furn import *
R_=np.random.default_rng(12)
SRC=None
def src(name):
    c=bpy.data.collections.get(name) or bpy.data.collections.new(name); c.use_fake_user=True; return c
def leaf(L,Wd,fold=.25,curl=.12,w1=.42):
    h=Wd*fold; return np.array([(0,0,0),(Wd/2,L*w1,h),(0,L*.5,0),(-Wd/2,L*w1,h),(0,L,-L*curl),(Wd*.3,L*.75,h*.5),(-Wd*.3,L*.75,h*.5)]),[(0,1,2),(2,1,5),(2,5,4),(0,2,3),(2,6,3),(2,4,6)]
def rotm(rx,ry,rz): return np.array(Euler((rx,ry,rz)).to_matrix())
def twig(c,name,mat,n,Ln,leafL,leafW,spread=1.1,stem=.0012,bark='kora',flat=False,cluster=1,droop=0,jit=.25,seed=0,tip=True):
    """Gałązka wzdłuż +Z z n liśćmi."""
    r=np.random.default_rng(seed); mb=MB(name,c); pts=[(droop*Ln*(t**2),0,Ln*t) for t in np.linspace(0,1,5)]; mb.tube(pts,[stem*1.6,stem*1.4,stem*1.1,stem*.8,stem*.5],bark,4,caps=False)
    for i in range(n):
        t=(i+.6)/n if not tip or i<n-1 else 1.0; p=np.array((droop*Ln*t*t,0,Ln*t)); az=i*2.4 if not flat else (i%2)*pi+r.normal(0,.2); s=r.uniform(1-jit,1+jit)*(1-.25*t)
        v,f=leaf(leafL*s,leafW*s,r.uniform(.1,.35),r.uniform(0,.3)); up=spread*(1-.55*t)+r.normal(0,.18)
        M1=rotm(pi/2-up,0,0); v=v@M1.T; v=v@rotm(0,0,az).T; mb.add(v+p,f,mat,uv=[[(0,0)]*3]*len(f),smooth=True)
    return mb.done(origin=(0,0,0))
def make_sources():
    g=src('zr_trawnik')
    for k in range(6):
        r=np.random.default_rng(100+k); mb=MB(f'Trawa_{k}',g); n=95; V=[];F=[]
        for i in range(n):
            a=r.uniform(0,2*pi);d=.16*math.sqrt(r.uniform()); h=r.uniform(.032,.072); w=r.uniform(.0022,.0042); b=r.uniform(0,2*pi); ln=r.uniform(.1,.75)*h; x,y=d*math.cos(a),d*math.sin(a); cx,sx=math.cos(b),math.sin(b); o=len(V)
            V+=[(x-sx*w/2,y+cx*w/2,0),(x+sx*w/2,y-cx*w/2,0),(x+cx*ln*.35-sx*w*.4,y+sx*ln*.35+cx*w*.4,h*.6),(x+cx*ln*.35+sx*w*.4,y+sx*ln*.35-cx*w*.4,h*.6),(x+cx*ln,y+sx*ln,h)]; F+=[(o,o+1,o+3,o+2),(o+2,o+3,o+4)]
        mb.add(V,F,'trawa',uv=[[(0,0)]*len(f) for f in F],smooth=True); mb.done(origin=(0,0,0))
    c=src('zr_zywoplot'); [twig(c,f'Zywoplot_{k}','lisc_zywoplot',13,.13,.040,.022,1.15,seed=k) for k in range(5)]
    c=src('zr_bukszpan'); [twig(c,f'Bukszpan_{k}','lisc_bukszpan',18,.07,.019,.011,1.1,stem=.0008,seed=20+k) for k in range(5)]
    c=src('zr_tuja')
    for k in range(5):
        r=np.random.default_rng(200+k); mb=MB(f'Tuja_{k}',c); mb.tube([(0,0,0),(0,0,.17)],[.002,.0006],'tuja',4,caps=False)
        for i in range(11):
            t=.08+.9*i/11; s=1 if i%2 else -1; L=.105*(1-t*.75)*r.uniform(.8,1.2); a=s*(.95+r.normal(0,.08)); p=np.array((0,0,.17*t)); d=np.array((math.sin(a),r.normal(0,.12),math.cos(a))); d/=np.linalg.norm(d)
            for q in range(6):
                u=q/6; pp=p+d*L*u; 
                for sg in (-1,1):
                    a2=a+sg*.62; d2=np.array((math.sin(a2),r.normal(0,.15),math.cos(a2))); l2=.030*(1-u*.5); w=np.array((d2[2],0,-d2[0]))*.0042; mb.add([pp,pp+d2*l2*.5+w,pp+d2*l2,pp+d2*l2*.5-w],[(0,1,2,3)],'tuja',uv=[[(0,0)]*4])
        mb.done(origin=(0,0,0))
    c=src('zr_brzoza'); [twig(c,f'Brzoza_{k}','lisc_brzoza',17,.42,.058,.044,1.0,droop=.1,seed=40+k,stem=.0016) for k in range(5)]
    c=src('zr_klon'); [twig(c,f'Klon_{k}','lisc_klon',13,.30,.085,.075,1.1,seed=60+k,stem=.002) for k in range(5)]
    c=src('zr_lisciaste'); [twig(c,f'Lisciaste_{k}','lisc_drzewo',18,.42,.10,.066,1.05,seed=80+k,stem=.003) for k in range(5)]
    c=src('zr_sosna')
    for k in range(4):
        r=np.random.default_rng(300+k); mb=MB(f'Sosna_{k}',c); mb.tube([(0,0,0),(.01,0,.2),(0,0,.42)],[.006,.004,.002],'kora',5,caps=False); V=[];F=[]
        for i in range(230):
            t=r.uniform(.15,1); a=r.uniform(0,2*pi); e=r.uniform(.45,1.0); d=np.array((math.cos(a)*math.sin(e),math.sin(a)*math.sin(e),math.cos(e))); p=np.array((0,0,.42*t)); L=r.uniform(.07,.115); w=np.cross(d,(0,0,1));w=w/np.linalg.norm(w)*.0017; o=len(V); V+=[p-w,p+w,p+d*L]; F.append((o,o+1,o+2))
        mb.add(V,F,'igly',uv=[[(0,0)]*3]*len(F)); mb.done(origin=(0,0,0))
    c=src('zr_hort_lisc'); [twig(c,f'Hortensja_lisc_{k}','lisc_hortensja',7,.16,.12,.075,1.0,seed=90+k,stem=.002) for k in range(4)]
    c=src('zr_hort_kwiat')
    for k in range(3):
        r=np.random.default_rng(400+k); mb=MB(f'Hortensja_kwiat_{k}',c); n=150
        for i in range(n):
            ph=math.acos(1-2*(i+.5)/n*.82); th=i*2.39996; d=np.array((math.cos(th)*math.sin(ph),math.sin(th)*math.sin(ph),math.cos(ph)*.82+.1)); nn=d/np.linalg.norm(d); p=d*.085*r.uniform(.92,1.05); q=np.array(Vector(nn).to_track_quat('Z','Y').to_matrix())@rotm(0,0,r.uniform(0,2)).T
            for a in range(4):
                e=a*pi/2; s=.0135; v=np.array([(0,0,0),(s*math.cos(e-.5),s*math.sin(e-.5),.002),(s*1.35*math.cos(e),s*1.35*math.sin(e),.004),(s*math.cos(e+.5),s*math.sin(e+.5),.002)]); mb.add(v@q.T+p,[(0,1,2,3)],'kwiat_hortensja',uv=[[(0,0)]*4],smooth=True)
        mb.done(origin=(0,0,0))
    c=src('zr_trawa_ozdobna')
    for k in range(3):
        r=np.random.default_rng(500+k); mb=MB(f'Trawa_ozdobna_{k}',c); V=[];F=[]
        for i in range(330):
            a=r.uniform(0,2*pi); d=.07*math.sqrt(r.uniform()); H=r.uniform(.45,.85); ln=r.uniform(.15,.55)*H; w=.0035; cx,sy=math.cos(a),math.sin(a); o=len(V); m=6
            for j in range(m):
                t=j/(m-1); x=d+ln*t**1.9; z=H*(t-.22*t**3*ln/H*2); ww=w*(1-t*.9); V+=[(cx*x-sy*ww,sy*x+cx*ww,z),(cx*x+sy*ww,sy*x-cx*ww,z)]
            F+=[(o+2*j,o+2*j+1,o+2*j+3,o+2*j+2) for j in range(m-1)]
        mb.add(V,F,'trawa_ozdobna',uv=[[(0,0)]*4]*len(F),smooth=True)
        for i in range(26):
            a=r.uniform(0,2*pi); H=r.uniform(.85,1.15); ln=r.uniform(.1,.4); cx,sy=math.cos(a),math.sin(a); P=[(cx*ln*t**2,sy*ln*t**2,H*t) for t in np.linspace(0,1,7)]; mb.tube(P,.0011,'trawa_ozdobna',3,caps=False); e=np.array(P[-1]); d=np.array(P[-1])-np.array(P[-2]); d/=np.linalg.norm(d)
            for j in range(34): u=r.uniform(-.12,.03); q=e+d*u; n=r.normal(size=3); n/=np.linalg.norm(n); dd=d*.8+n*.5; dd/=np.linalg.norm(dd); w=np.cross(dd,n); w/=np.linalg.norm(w)+1e-9; L=.022; mb.add([q,q+dd*L*.5+w*.0016,q+dd*L,q+dd*L*.5-w*.0016],[(0,1,2,3)],'klos',uv=[[(0,0)]*4])
        mb.done(origin=(0,0,0))
    c=src('zr_lawenda')
    for k in range(3):
        r=np.random.default_rng(600+k); mb=MB(f'Lawenda_{k}',c)
        for i in range(60):
            a=r.uniform(0,2*pi); H=r.uniform(.22,.40); ln=r.uniform(.03,.17); cx,sy=math.cos(a),math.sin(a); P=[(cx*(.02+ln*t),sy*(.02+ln*t),H*t) for t in (0,.5,1)]; mb.tube(P,.0011,'lisc_bukszpan',3,caps=False); 
            for j in range(3): t=.1+.14*j; p=np.array(P[0])*(1-t)+np.array(P[2])*t; v,f=leaf(.035,.005); mb.add(v@rotm(.5,0,a+j).T+p,f,'lisc_bukszpan',uv=[[(0,0)]*3]*len(f))
            for j in range(9): p=np.array(P[2])+np.array((0,0,-.045+j*.007)); n=r.uniform(0,6.28); s=.0055; mb.add([p,p+(s*math.cos(n),s*math.sin(n),.003),p+(0,0,.008),p+(-s*math.cos(n),-s*math.sin(n),.003)],[(0,1,2,3)],'kwiat_lawenda',uv=[[(0,0)]*4])
        mb.done(origin=(0,0,0))
def tree(name,c,H,kind,seed):
    """Drzewo = szkielet (pień, konary, gałęzie) + punkty gałązek. Zwraca kolekcję."""
    r=np.random.default_rng(seed); col_=src('drzewo_'+name); K=dict(
        brzoza=dict(h0=.16,n1=52,ang=(.55,1.05),crown=lambda t:(.40*(1-t)**.7*min(1,t*5+.35))*H*.66,bark='kora_brzoza',tr=.0125,coll='zr_brzoza',droop=.9,n2=10,n3=8,ts=(.9,1.35)),
        klon=dict(h0=.36,n1=24,ang=(.6,1.0),crown=lambda t:(.38*np.sin(np.pi*min(1,.18+t*.78))**.8)*H*.78,bark='kora',tr=.011,coll='zr_klon',droop=.1,n2=6,n3=5,ts=(.8,1.15)),
        lisciaste=dict(h0=.20,n1=36,ang=(.7,1.15),crown=lambda t:(.42*np.sin(np.pi*min(1,.25+t*.70))**.7)*H*.80,bark='kora',tr=.019,coll='zr_lisciaste',droop=.15,n2=11,n3=9,ts=(1.0,1.5)),
        klon_duzy=dict(h0=.44,n1=40,ang=(.6,1.15),crown=lambda t:(.40*np.sin(np.pi*min(1,.22+t*.74))**.75)*H*.85,bark='kora',tr=.014,coll='zr_klon',droop=.25,n2=10,n3=8,ts=(.9,1.3)),
        sosna=dict(h0=.34,n1=44,ang=(1.15,1.55),crown=lambda t:(.27*(1-t)**.65*min(1,t*6+.5)+.02)*H*.85,bark='kora',tr=.016,coll='zr_sosna',droop=-.35,n2=7,n3=6,ts=(1.1,1.7)))[kind]
    mb=MB('Pien_'+name,col_); n=15; P=np.zeros((n,3)); P[:,2]=np.linspace(0,H*.97,n); wob=np.cumsum(r.normal(0,.0085*H/3,(n,2)),0); wob-=wob[0]; P[:,:2]=wob*np.linspace(0,1,n)[:,None]**.5; Rr=H*K['tr']*(1-np.linspace(0,1,n)**.9*.95)+.004; Rr[0]*=1.45; mb.tube(P,Rr,K['bark'],12,caps=False)
    at=lambda z: np.array([np.interp(z,P[:,2],P[:,k]) for k in range(3)]); TP=[];TD=[]
    for i in range(K['n1']):
        t=(i+r.uniform(0,.9))/K['n1']; z=H*(K['h0']+(1-K['h0'])*t*.97); b=at(z); az=i*2.39996+r.normal(0,.3); L=max(.18*H/10,K['crown'](t)*r.uniform(.8,1.2)); th=K['ang'][0]+(K['ang'][1]-K['ang'][0])*(1-t)+r.normal(0,.08); d=np.array((math.cos(az)*math.sin(th),math.sin(az)*math.sin(th),math.cos(th)))
        m=7; Q=[b]; dd=d.copy()
        for j in range(m-1): dd=dd+r.normal(0,.10,3)+np.array((0,0,(.06 if kind!='brzoza' else .02))); dd/=np.linalg.norm(dd); Q.append(Q[-1]+dd*L/(m-1))
        Q=np.array(Q); r0=min(np.interp(z,P[:,2],Rr)*.55,.009*L+.006); mb.tube(Q,np.linspace(r0,.003,m),K['bark'],6,caps=False)
        n2=max(2,int(K['n2']*min(1.3,L/(.14*H)))) 
        for k in range(n2):
            u=.22+.78*(k+r.uniform(0,.8))/n2; u=min(u,1); pj=u*(m-1); j=min(int(pj),m-2); p=Q[j]+(Q[j+1]-Q[j])*(pj-j); bd=Q[j+1]-Q[j]; bd/=np.linalg.norm(bd); sd=r.normal(size=3); sd-=bd*(sd@bd); sd/=np.linalg.norm(sd); 
            if kind=='sosna': sd[2]=sd[2]*.35+.15; sd/=np.linalg.norm(sd)
            l2=L*r.uniform(.22,.42)*(1.15-u*.6); d2=bd*.65+sd*.8; d2/=np.linalg.norm(d2); S=[p]
            for q in range(4): d2=d2+np.array((0,0,-K['droop']*.22))+r.normal(0,.09,3); d2/=np.linalg.norm(d2); S.append(S[-1]+d2*l2/4)
            S=np.array(S); mb.tube(S,np.linspace(max(.0025,r0*.3),.0014,5),K['bark'],4,caps=False)
            for q in range(K['n3']):
                v=.15+.85*(q+r.uniform())/K['n3']; v=min(v,.999); e=v*4; j2=int(e); pp=S[j2]+(S[j2+1]-S[j2])*(e-j2); td=(S[j2+1]-S[j2]); td/=np.linalg.norm(td); nn=r.normal(size=3); td=td*.6+nn/np.linalg.norm(nn)*.65+np.array((0,0,-K['droop']*.55+(.15 if kind in('klon','lisciaste') else 0))); TP.append(pp);TD.append(td)
        TP.append(Q[-1]);TD.append(dd)
    TP=np.array(TP); n=len(TP); ob=mb.done(origin=(0,0,0)); scatter('Liscie_'+name,col_,TP,euler_from_normal(TD,r.uniform(0,6.28,n)),r.uniform(*K['ts'],n),r.integers(0,5 if kind!='sosna' else 4,n),bpy.data.collections[K['coll']]); return col_
def inst(c,name,coll,x,y,z=0,rz=0,s=1):
    o=bpy.data.objects.new(name,None); o.instance_type='COLLECTION'; o.instance_collection=coll; o.location=(x,y,z); o.rotation_euler=(0,0,rz); o.scale=(s,)*3 if not isinstance(s,tuple) else s; o.empty_display_size=.3; c.objects.link(o); return o
def hedge(c,name,x0,x1,y0,y1,z0,z1,coll,dens,core,seed=0,out=.0,ss=(.85,1.25),bulge=.03):
    """Żywopłot: ciemny rdzeń + gałązki na powierzchni."""
    r=np.random.default_rng(seed); mb=MB(name+'_rdzen',c); i=.045; mb.cushion((x0+x1)/2,(y0+y1)/2,(z0+z1)/2-i/2,x1-x0-2*i,y1-y0-2*i,z1-z0-i,'rdzen',r=.05,puff=0,n=10,noise=.01); mb.done(); P=[];N=[]
    F=[((x0,x1),(z0,z1),'y',y0,-1),((x0,x1),(z0,z1),'y',y1,1),((y0,y1),(z0,z1),'x',x0,-1),((y0,y1),(z0,z1),'x',x1,1),((x0,x1),(y0,y1),'z',z1,1)]
    for (a0,a1),(b0,b1),ax,v,s in F:
        n=int((a1-a0)*(b1-b0)*dens); a=r.uniform(a0,a1,n);b=r.uniform(b0,b1,n); k=v+bulge*(np.sin(a*3.1+seed)*np.sin(b*4.3+1))*.6+r.normal(0,.014,n)-s*.05; o=np.zeros((n,3)); nn=np.zeros((n,3))
        if ax=='y': o[:,0]=a;o[:,2]=b;o[:,1]=k;nn[:,1]=s
        if ax=='x': o[:,1]=a;o[:,2]=b;o[:,0]=k;nn[:,0]=s
        if ax=='z': o[:,0]=a;o[:,1]=b;o[:,2]=k;nn[:,2]=s
        nn+=r.normal(0,.42,(n,3)); nn[:,2]+=.35; P.append(o);N.append(nn)
    P=np.concatenate(P);N=np.concatenate(N);n=len(P); og=np.array(((x0+x1)/2,(y0+y1)/2,z0)); scatter(name,c,P-og,euler_from_normal(N,r.uniform(0,6.28,n)),r.uniform(*ss,n),r.integers(0,5,n),bpy.data.collections[coll],loc=og)
def ball(coll_name,seed,R,dens=900,src_='zr_bukszpan',flat=.92):
    r=np.random.default_rng(seed); c=src(coll_name); n=int(4*pi*R*R*dens); i=np.arange(n); ph=np.arccos(1-2*(i+.5)/n); th=i*2.39996; d=np.c_[np.cos(th)*np.sin(ph),np.sin(th)*np.sin(ph),np.cos(ph)]; P=d*R*(1+r.normal(0,.03,n))[:,None]-d*.045; P[:,2]=P[:,2]*flat+R*.82; k=P[:,2]>.0; P=P[k];d=d[k];n=len(P)
    mb=MB('rdzen_'+coll_name,c); mb.cushion(0,0,R*.82,2*R-.11,2*R-.11,(2*R-.11)*flat,'rdzen',r=R,puff=0,n=12,noise=.004); mb.done(origin=(0,0,0)); scatter('liscie_'+coll_name,c,P,euler_from_normal(d+r.normal(0,.35,(n,3)),r.uniform(0,6.28,n)),r.uniform(.8,1.2,n),r.integers(0,5,n),bpy.data.collections[src_]); return c
def hydr(coll_name,seed):
    r=np.random.default_rng(seed); c=src(coll_name); n=150; d=r.normal(size=(n,3)); d[:,2]=np.abs(d[:,2])*1.0+.1; d/=np.linalg.norm(d,axis=1)[:,None]; P=d*np.array((.48,.48,.60))*r.uniform(.62,.98,n)[:,None]; P[:,2]+=.08
    scatter('liscie_'+coll_name,c,P,euler_from_normal(d+r.normal(0,.3,(n,3)),r.uniform(0,6,n)),r.uniform(.8,1.25,n),r.integers(0,4,n),bpy.data.collections['zr_hort_lisc'])
    m=19; i=np.arange(m); ph=np.arccos(1-(i+.5)/m*.95); th=i*2.39996+r.normal(0,.15,m); dd=np.c_[np.cos(th)*np.sin(ph),np.sin(th)*np.sin(ph),np.cos(ph)]; Q=dd*np.array((.54,.54,.66)); Q[:,2]+=.11; scatter('kwiaty_'+coll_name,c,Q,euler_from_normal(dd+(0,0,.35),r.uniform(0,6,m)),r.uniform(.85,1.3,m),r.integers(0,3,m),bpy.data.collections['zr_hort_kwiat'])
    mb=MB('lodygi_'+coll_name,c); [mb.tube([(0,0,0),q*.5+(0,0,.05),q],[.006,.005,.003],'kora',5,caps=False) for q in Q]; mb.done(origin=(0,0,0)); return c
def inside(px,py,poly):
    P=np.asarray(poly); n=len(P); r=np.zeros(len(px),bool); j=n-1
    for i in range(n):
        xi,yi=P[i];xj,yj=P[j]; c=((yi>py)!=(yj>py))&(px<(xj-xi)*(py-yi)/(yj-yi+1e-12)+xi); r^=c; j=i
    return r
def rect(a,b,c,d): return [(a,c),(b,c),(b,d),(a,d)]
def blob(cx,cy,rx,ry,seed,n=40):
    r=np.random.default_rng(seed); t=np.linspace(0,2*pi,n,endpoint=False); k=1+.10*np.sin(2*t+r.uniform(0,6))+.06*np.sin(3*t+r.uniform(0,6)); return [(cx+rx*k[i]*math.cos(a),cy+ry*k[i]*math.sin(a)) for i,a in enumerate(t)]
FY=-11.0; LX=15.5; BY=27.0
def slab(mb,poly,z,t,mat,edge=None):
    n=len(poly); v=[(x,y,z) for x,y in poly]+[(x,y,z-t) for x,y in poly]; mb.add(v,[tuple(range(n))]+[(i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n)],mat)
def edging(mb,pts,z=.018,w=.06,closed=False,mat='beton'):
    P=[np.array(p,float) for p in pts]; 
    if closed: P.append(P[0])
    for a,b in zip(P,P[1:]):
        L=np.linalg.norm(b-a); n=max(1,round(L/1.0)); ang=math.atan2(b[1]-a[1],b[0]-a[0])
        for i in range(n): mb.box(i*L/n+.001,(i+1)*L/n-.001,-w/2,w/2,-.15,z,mat,.006,xf=T(a[0],a[1],0,rz=ang))
def ground(c):
    global LAWN,NOT
    drive=[(-4.7,FY-.2),(4.7,FY-.2),(4.7,-1.9),(6.95,-1.9),(6.95,.45),(-6.95,.45),(-6.95,-1.9),(-4.7,-1.9)]; flare=[(-4.72,-11.9),(-4.72,FY-.19),(4.72,FY-.19),(4.72,-11.9),(6.2,-13.6),(-6.2,-13.6)]
    mb=MB('Podjazd',c); slab(mb,drive,.0,.2,'kostka'); slab(mb,flare,-.004,.2,'kostka'); mb.done()
    mb=MB('Chodnik',c); slab(mb,rect(-60,-4.72,-12.9,-11.9),-.006,.2,'kostka_chodnik'); slab(mb,rect(4.72,60,-12.9,-11.9),-.006,.2,'kostka_chodnik'); slab(mb,rect(-60,60,-23.0,-21.0),-.006,.2,'kostka_chodnik'); mb.done()
    mb=MB('Jezdnia',c); slab(mb,rect(-70,70,-20.3,-13.74),-.105,.2,'asfalt'); mb.done()
    mb=MB('Krawezniki',c)
    for i in range(-60,60):
        low=-6.3<i+.5<6.3; mb.box(i+.002,i+.998,-13.75,-13.60,-.35,-.055 if low else .0,'beton',.012); mb.box(i+.002,i+.998,-20.45,-20.30,-.35,.0,'beton',.012)
    edging(mb,[(-60,-11.88),(-4.75,-11.88)]); edging(mb,[(4.75,-11.88),(60,-11.88)]); edging(mb,[(-60,-12.92),(-5.6,-12.92)]); edging(mb,[(5.6,-12.92),(60,-12.92)]); edging(mb,[(-4.73,FY+.3),(-4.73,-1.93),(-6.98,-1.93),(-6.98,-.03)]); edging(mb,[(4.73,FY+.3),(4.73,-1.93),(6.98,-1.93),(6.98,-.03)]); mb.done()
    # tarasy
    terr=[]
    for s in (-1,1):
        mb=MB('Taras_tyl_'+('L' if s<0 else 'P'),c); a,b=sorted((s*.35,s*7.2)); slab(mb,rect(a,b,12.41,16.2),.10,.4,'plyty_taras'); mb.done(); terr.append(rect(a,b,12.4,16.25))
    mb=MB('Patio',c); slab(mb,rect(-13.9,-9.3,1.2,6.4),.045,.3,'plyty_taras'); [slab(mb,rect(-9.1+i*.0-.0,-8.5,y,y+.5),.02,.2,'plyty_taras') for i,y in enumerate((.9,))] if False else None
    for i in range(7): slab(mb,rect(-9.15+i*.0+.0-.0,-8.55,-1.6-i*1.25,-1.15-i*1.25),.015,.1,'plyty_taras') if False else None
    mb.done(); patio=rect(-13.95,-9.25,1.15,6.45)
    mb=MB('Opaska_zwirowa',c)
    for s in (-1,1): a,b=sorted((s*7.42,s*7.95)); slab(mb,rect(a,b,-.02,12.4),.0,.2,'zwir'); edging(mb,[(s*7.98,0),(s*7.98,12.45)]); slab(mb,rect(*sorted((s*7.21,s*7.98)),12.4,12.9),.0,.2,'zwir')
    mb.done()
    # rabaty
    beds=[[(-4.78,-9.6),(-4.78,-2.0),(-7.03,-1.96),(-7.05,-.1),(-9.1,-.1),(-9.35,-1.6),(-8.3,-3.4),(-7.1,-4.9),(-6.5,-6.9),(-6.2,-8.6),(-5.6,-9.6)]]; beds.append([(-x,y) for x,y in beds[0]][::-1])
    beds+= [rect(-15.35,-14.1,-10.6,26.8),rect(14.1,15.35,-10.6,26.8),rect(-14.1,14.1,25.6,26.8),blob(-11.3,-7.6,1.7,1.1,3),blob(10.6,-7.4,1.9,1.0,5),rect(-.55,.55,16.3,25.6),blob(-10.5,19.5,1.9,1.5,8),blob(10.2,20.5,1.9,1.5,9)]
    strips=[rect(-15.5,-4.72,-11.86,-11.1),rect(4.72,15.5,-11.86,-11.1)]
    mb=MB('Rabaty_kora',c)
    for b in beds+strips: slab(mb,b,.012,.1,'ziemia_kora')
    mb.done(); mb=MB('Obrzeza_rabat',c)
    for b in beds[:2]: edging(mb,[p for p in b[4:]+b[:1]],z=.02,w=.012,mat='antracyt')
    for b in beds[5:7]+beds[8:]: edging(mb,b,z=.02,w=.012,closed=True,mat='antracyt')
    mb.done()
    # teren
    mb=MB('Teren',c); slab(mb,rect(-130,130,-13.6,150),-.02,.3,'trawa_podloze'); slab(mb,rect(-130,130,-90,-20.45),-.02,.3,'trawa_podloze'); mb.done()
    house=rect(-7.45,7.45,-.1,12.45); NOT=[drive,flare,house,patio,rect(-7.99,7.99,-.1,12.95)]+terr+beds
    Z=[('Trawnik_przod',(-14.1,14.1,-10.9,0),30,1),('Trawnik_boki',(-14.1,14.1,0,12.5),22,2),('Trawnik_tyl',(-14.1,14.1,12.5,25.6),32,3),('Trawnik_pas_ulica',(-26,26,-13.58,-12.95),40,4),('Trawnik_naprzeciw',(-20,20,-20.95,-20.5),24,6)]
    for nm,(a,b,y0,y1),dn,sd in Z:
        r=np.random.default_rng(sd); n=int((b-a)*(y1-y0)*dn); x=r.uniform(a,b,n);y=r.uniform(y0,y1,n); ok=np.ones(n,bool)
        for p in NOT: ok&=~inside(x,y,p)
        x=x[ok];y=y[ok];n=len(x); e=np.zeros((n,3)); e[:,2]=r.uniform(0,6.28,n); e[:,:2]=r.normal(0,.10,(n,2)); scatter(nm,c,np.c_[x,y,np.full(n,-.022)],e,r.uniform(.85,1.35,n)*(1+.12*np.sin(x*.9)*np.cos(y*.7)),r.integers(0,6,n),bpy.data.collections['zr_trawnik'])
def slats(mb,x0,x1,z0,z1,xf=None,h=.105,gap=.052,mat='antracyt_mat',t=.02):
    n=int((z1-z0+gap)/(h+gap)); p=(z1-z0+gap)/n
    for i in range(n): mb.box(x0,x1,-t/2,t/2,z0+i*p,z0+i*p+h,mat,.003,xf=xf)
def fence(c):
    H=1.48; pil=[-4.16,-2.52,2.52,4.16]; mb=MB('Slupki_murowane',c)
    for x in pil: mb.box(x-.27,x+.27,FY-.2,FY+.2,-.3,H+.06,'beton',.008); mb.box(x-.295,x+.295,FY-.225,FY+.225,H+.06,H+.115,'beton',.012)
    mb.done()
    def leafgate(name,x0,x1,handle=None):
        mb=MB(name,c); X=T(0,FY,0); z0,z1=.06,H; f=.05
        for a,b,l,h in ((x0,x0+f,z0,z1),(x1-f,x1,z0,z1),(x0+f,x1-f,z0,z0+f),(x0+f,x1-f,z1-f,z1)): mb.box(a,b,-.025,.025,l,h,'antracyt',.004,xf=X)
        slats(mb,x0+f,x1-f,z0+f+.03,z1-f-.02,xf=X)
        if handle is not None:
            mb.box(handle-.035,handle+.035,-.032,.032,.82,1.10,'antracyt',.004,xf=X)
            for s in (-1,1): mb.cyl((handle,s*.03,1.0),(handle,s*.075,1.0),.009,mat='stal',seg=12,xf=X); mb.box(handle-.012,handle+.12 if handle<(x0+x1)/2 else handle+.012,s*.07-.007,s*.07+.007,.99,1.01,'stal',.004,xf=X); mb.cyl((handle,s*.032,.88),(handle,s*.037,.88),.014,mat='stal',seg=16,xf=X)
        for z in (.25,1.25): 
            hx=x0-.02 if handle is None or handle>(x0+x1)/2 else x1+.02; mb.cyl((hx,0,z-.05),(hx,0,z+.05),.016,mat='antracyt',seg=12,xf=X)
        return mb.done()
    leafgate('Brama_skrzydlo_L',-2.21,-.012); leafgate('Brama_skrzydlo_P',.012,2.21); leafgate('Furtka_L',-3.86,-2.82,-2.90); leafgate('Furtka_P',2.82,3.86,2.90)
    mb=MB('Naped_bramy',c)
    for s in (-1,1): mb.box(*sorted((s*2.05,s*1.25)),FY+.05,FY+.15,.45,.56,'antracyt_mat',.01); mb.box(*sorted((s*2.25,s*2.0)),FY+.06,FY+.14,.42,.60,'antracyt',.005)
    mb.done()
    mb=MB('Panele_ogrodzenia',c); X=T(0,FY,0)
    def run(p0,p1,H1=H,z0=.08):
        p0=np.array(p0,float);p1=np.array(p1,float); L=np.linalg.norm(p1-p0); n=max(1,round(L/2.45)); a=math.atan2(*(p1-p0)[::-1]); w=L/n; XF=T(*p0,0,rz=a)
        for i in range(n): slats(mb,i*w+.032,(i+1)*w-.032,z0+.04,H1-.03,xf=XF)
        for i in range(n+1): mb.box(i*w-.032,i*w+.032,-.032,.032,-.2,H1,'antracyt',.004,xf=XF); mb.box(i*w-.036,i*w+.036,-.036,.036,H1,H1+.006,'antracyt',.002,xf=XF)
        mb.box(0,L,-.03,.03,-.25,z0-.02,'beton',.005,xf=XF)
    run((-4.47,FY),(-LX,FY)); run((4.47,FY),(LX,FY)); mb.done()
    for nm,a,b in (('lewy',(-LX,FY),(-LX,BY)),('prawy',(LX,FY),(LX,BY)),('tyl',(-LX,BY),(LX,BY)),('dzialowy',(0,16.3),(0,BY))): mb=MB('Ogrodzenie_'+nm,c); run(a,b,1.35 if nm=='dzialowy' else H); mb.done()
    # przegroda między tarasami
    mb=MB('Przegroda_tarasy',c)
    for i in range(30): mb.box(-.02,.02,12.45+i*.125,12.45+i*.125+.07,.12,2.05,'deska_elewacja',.004)
    for z in (.3,1.1,1.85): mb.box(.02,.05,12.42,16.2,z,z+.06,'antracyt',.003)
    for y in (12.45,14.3,16.15): mb.box(.05,.11,y-.03,y+.03,-.2,2.0,'antracyt',.004)
    mb.done()
    mb=MB('Domofon_furtka',c)
    for x in (-2.52,2.52): mb.box(x-.05,x+.05,FY-.222,FY-.198,1.12,1.34,'antracyt_mat',.005); mb.box(x-.03,x+.03,FY-.2235,FY-.221,1.27,1.32,'ekran'); mb.cyl((x,FY-.226,1.19),(x,FY-.221,1.19),.014,mat='stal',seg=18)
    for x in (-4.16,4.16): mb.box(x-.19,x+.19,FY-.215,FY-.196,.85,1.15,'antracyt_mat',.004); mb.box(x-.15,x+.15,FY-.219,FY-.214,1.08,1.11,'czarny'); mb.cyl((x+.12,FY-.219,.95),(x+.12,FY-.214,.95),.009,mat='stal',seg=14)
    mb.done()
    for x,t_ in ((-2.52,'12A'),(2.52,'12B')):
        cu=bpy.data.curves.new('Numer_'+t_,'FONT'); cu.body=t_; cu.size=.13; cu.extrude=.006; cu.align_x='CENTER'; cu.materials.append(M['antracyt']); o=bpy.data.objects.new('Numer_'+t_,cu); o.location=(x,FY-.206,.92); o.rotation_euler=(pi/2,0,0); c.objects.link(o)
def lounge(c):
    """Zestaw wypoczynkowy na patio"""
    z=.045; mb=MB('Meble_patio',c)
    def seat(x0,x1,y0,y1,back):
        mb.box(x0,x1,y0,y1,z+.10,z+.16,'dab_ogrod',.006); [mb.box(x-.03,x+.03,y-.03,y+.03,z,z+.10,'dab_ogrod',.004) for x in (x0+.05,x1-.05) for y in (y0+.05,y1-.05)]
        lx=x1-x0;ly=y1-y0
        if back in('y1','y0'):
            n=max(1,round(lx/.8)); Y=y1 if back=='y1' else y0; s=1 if back=='y1' else -1; mb.box(x0,x1,*sorted((Y,Y-s*.04)),z+.16,z+.66,'dab_ogrod',.005)
            for i in range(n): a=x0+lx/n*(i+.5); mb.cushion(a,(y0+y1)/2-s*.05,z+.25,lx/n-.01,ly-.12,.17,'len_jasny',r=.05,puff=.015); mb.pillow(lx/n-.06,.46,.19,'len_jasny',xf=T(a,Y-s*.17,z+.54,rx=-.22 if s>0 else .22),seed=i)
        else:
            n=max(1,round(ly/.8)); X0=x0 if back=='x0' else x1; s=-1 if back=='x0' else 1; mb.box(*sorted((X0,X0-s*.04)),y0,y1,z+.16,z+.66,'dab_ogrod',.005)
            for i in range(n): a=y0+ly/n*(i+.5); mb.cushion((x0+x1)/2-s*.05,a,z+.25,lx-.12,ly/n-.01,.17,'len_jasny',r=.05,puff=.015); mb.pillow(ly/n-.06,.46,.19,'len_jasny',xf=T(X0-s*.17,a,z+.54,rz=pi/2,rx=-.22 if s<0 else .22),seed=i+9)
    seat(-13.5,-11.1,4.95,5.8,'y1'); seat(-13.5,-12.65,2.5,4.85,'x0'); seat(-10.7,-9.85,3.1,3.95,'x1')
    mb.pillow(.46,.46,.16,'len_rudy',xf=T(-11.6,5.42,z+.60,rx=-.35,rz=.2)); mb.pillow(.46,.46,.16,'len_zielony',xf=T(-13.15,2.95,z+.60,rz=pi/2-.1,rx=-.35))
    for i in range(7): mb.box(-12.1,-11.05,3.35+i*.115,3.35+i*.115+.105,z+.34,z+.37,'dab_ogrod',.003)
    for x in (-12.02,-11.13):
        for y in (3.43,4.08): mb.box(x-.03,x+.03,y-.03,y+.03,z,z+.34,'dab_ogrod',.004)
    mb.done(); put('ceramic_vase_02',c,-11.6,3.75,z+.37,s=.8); put('periwinkle_plant',c,-11.6,3.75,z+.55,sub=0,s=.9)
    mb=MB('Parasol',c); X=T(-9.9,5.9,z); mb.cyl((0,0,0),(0,0,.07),.28,mat='beton',seg=40,xf=X); mb.cyl((0,0,.05),(0,0,2.55),.022,mat='antracyt',seg=16,xf=X); n=8; rr=1.45; V=[(0,0,2.62)]+[(rr*math.cos(i*2*pi/n),rr*math.sin(i*2*pi/n),2.16) for i in range(n)]+[(rr*1.0*math.cos(i*2*pi/n),rr*1.0*math.sin(i*2*pi/n),2.02) for i in range(n)]; mb.add(V,[(0,1+i,1+(i+1)%n) for i in range(n)]+[(1+i,1+n+i,1+n+(i+1)%n,1+(i+1)%n) for i in range(n)],'len_naturalny',xf=X); [mb.cyl((0,0,2.58),(rr*math.cos(i*2*pi/n),rr*math.sin(i*2*pi/n),2.15),.006,mat='dab_ogrod',seg=6,xf=X) for i in range(n)]; mb.done()
def terraces(c):
    z=.10
    for s in (-1,1):
        x=s*4.4; put('outdoor_table_chair_set_01',c,x,14.5,z,rz=.35*s)
        mb=MB('Grill_'+('L' if s<0 else 'P'),c); X=T(s*1.35,15.2,z); mb.lathe([(.0,.52),(.14,.535),(.24,.60),(.285,.70),(.285,.735)],'czarny_metal',40,xf=X); mb.lathe([(.29,.735),(.285,.80),(.23,.92),(.12,.985),(0,1.0)],'czarny_metal',40,xf=X); mb.tube([(-.05,0,.99),(-.05,0,1.04),(.05,0,1.04),(.05,0,.99)],.008,'dab',8,xf=X)
        for a in (.5,2.6,4.7): mb.cyl((.17*math.cos(a),.17*math.sin(a),.58),(.30*math.cos(a),.30*math.sin(a),0),.012,mat='stal',seg=10,xf=X)
        mb.done(); plant(c,'pachira_aquatica_01#'+str(s),s*6.75,15.7,z,7,s=.95,pr=.22,ph=.42,pm='antracyt_mat'); plant(c,'pachira_aquatica_01#b'+str(s),s*6.8,12.9,z,4,s=.95,pr=.19,ph=.36,pm='antracyt_mat')
    for s in (-1,1):
        mb=MB('Donica_wejscie_'+str(s),c); x,y=s*4.42,-.62; mb.box(x-.19,x+.19,y-.19,y+.19,0,.46,'antracyt_mat',.008); mb.box(x-.17,x+.17,y-.17,y+.17,.455,.462,'ziemia'); mb.done(); inst(c,'Bukszpan_donica',bpy.data.collections['kula_1'],x,y,.42,rz=s)
    mb=MB('Lampki_podjazd',c)
    for s in (-1,1):
        for y in (-9.0,-6.2,-3.4): x=s*4.95; mb.box(x-.035,x+.035,y-.035,y+.035,-.1,.55,'antracyt_mat',.004); mb.box(x-.033,x+.033,y-.033,y+.033,.50,.525,'swiatlo_cieple')
    mb.done(); put('garden_hose_wall_mounted_01',c,-7.50,9.9,.55,rz=-pi/2); put('watering_can_metal_01',c,-7.7,9.35,.01,rz=.6)
    mb=MB('Skrzynka_gazowa',c); [mb.box(*sorted((s*7.40,s*7.60)),1.5,2.05,.25,.85,'plastik_bialy',.008) for s in (-1,1)]; [mb.box(*sorted((s*7.60,s*7.606)),1.53,2.02,.28,.82,'tynk_taupe',.002) for s in (-1,1)]; mb.done()
def plants(c):
    simple('rdzen',(.012,.022,.006),.95); [ball(f'kula_{i}',700+i,R) for i,R in enumerate((.20,.26,.33,.42))]; [hydr(f'hortensja_{i}',800+i) for i in range(3)]
    C=bpy.data.collections; h=col('Zywoploty',c); r=random.Random(4)
    # niski żywopłot przed ogrodzeniem + kule
    for s in (-1,1):
        a,b=sorted((s*4.95,s*10.2)); hedge(h,f'Zywoplot_ulica_{"L" if s<0 else "P"}1',a,b,-11.62,-11.10,0,.78,'zr_zywoplot',420,0,seed=3+s); a,b=sorted((s*10.2,s*15.4)); hedge(h,f'Zywoplot_ulica_{"L" if s<0 else "P"}2',a,b,-11.62,-11.10,0,.78,'zr_zywoplot',300,0,seed=8+s)
    for s in (-1,1):
        x=5.15
        while x<15.3: inst(c,'Kula_bukszpan',C[f'kula_{r.choice((0,0,1))}'],s*x,-11.73+r.uniform(-.03,.03),0,r.uniform(0,6),r.uniform(.68,.92)); x+=r.uniform(.72,1.15)
    # tuje wzdłuż granic
    for nm,q in dict(lewa1=(-15.3,-14.55,-10.6,2),lewa2=(-15.3,-14.55,2,14.5),lewa3=(-15.3,-14.55,14.5,26.7),prawa1=(14.55,15.3,-10.6,2),prawa2=(14.55,15.3,2,14.5),prawa3=(14.55,15.3,14.5,26.7),tyl1=(-14.5,0,26.0,26.75),tyl2=(0,14.5,26.0,26.75),srodek=(-.35,.35,16.45,25.9)).items(): hedge(h,'Tuje_'+nm,*q,0,1.45 if nm=='srodek' else 1.95,'zr_tuja',95,0,seed=sum(map(ord,nm)),ss=(1.3,2.1),bulge=.08)
    # rabaty przy podjeździe
    for s in (-1,1):
        for x,y,k in ((5.45,-8.7,0),(5.35,-7.5,1),(5.7,-6.35,2),(5.45,-5.2,0)): inst(c,'Hortensja',C[f'hortensja_{k}'],s*x,y,0,r.uniform(0,6),r.uniform(.72,.92))
        for x,y,k,sc in ((5.25,-9.3,1,.9),(5.95,-7.6,1,1),(6.55,-5.35,2,1),(5.35,-4.2,2,.95),(6.9,-3.0,3,1),(7.5,-1.0,2,1),(8.6,-.75,3,1),(5.25,-2.5,1,1),(7.95,-2.3,1,1)): inst(c,'Kula_bukszpan',C[f'kula_{k}'],s*x,y,0,r.uniform(0,6),sc)
        for x,y in ((6.15,-4.2),(6.35,-2.35),(7.2,-3.7),(8.15,-1.45),(7.55,-1.75),(9.0,-1.35),(6.1,-8.5)): inst(c,'Trawa_ozdobna',C['zr_ozd_%d'%r.randrange(3)],s*x,y,0,r.uniform(0,6),r.uniform(.75,1.0))
        for i in range(11): inst(c,'Lawenda',C['zr_law_%d'%r.randrange(3)],s*(5.05+.05*(i%2)),-3.2-i*.0-.34*i*.9,0,r.uniform(0,6),r.uniform(.8,1.1)) if i<9 else None
    for cx,cy in ((-11.3,-7.6),(10.6,-7.4),(-10.5,19.5),(10.2,20.5)):
        for i in range(5): a=i*1.25+r.uniform(0,.4); k=r.choice(('kula_2','hortensja_1','kula_3','hortensja_0','zr_ozd_0','zr_ozd_2')); inst(c,'Krzew',C[k],cx+1.05*math.cos(a),cy+.62*math.sin(a),0,r.uniform(0,6),r.uniform(.8,1))
    for i in range(30): s=r.choice((-1,1)); k=r.choice(('zr_ozd_0','zr_ozd_1','hortensja_2','kula_2','kula_3','zr_ozd_2')); inst(c,'Krzew_granica',C[k],s*(14.2+r.uniform(-.05,.1)),r.uniform(-10,24),0,r.uniform(0,6),r.uniform(.75,1.0))
    # młode drzewka z palikami
    for s,x,y in ((-1,-6.05,-3.55),(1,7.3,-4.1)):
        inst(c,'Mlody_klon',C['drzewo_klon_mlody_%d'%(0 if s<0 else 1)],x,y,0,1.3*s); mb=MB('Paliki',c)
        for a in (.3,2.4,4.5): mb.cyl((x+.30*math.cos(a),y+.30*math.sin(a),-.1),(x+.27*math.cos(a),y+.27*math.sin(a),1.45),.028,mat='dab_ogrod',seg=12)
        for a,b in ((.3,2.4),(2.4,4.5),(4.5,.3)): mb.cyl((x+.27*math.cos(a),y+.27*math.sin(a),1.36),(x+.27*math.cos(b),y+.27*math.sin(b),1.36),.018,mat='dab_ogrod',seg=8); mb.tube([(x+.27*math.cos(a),y+.27*math.sin(a),1.2),(x+.03,y,1.22)],.006,'guma',6)
        mb.done()
def trees(c):
    C=bpy.data.collections; [tree(f'brzoza_{i}',None,H,'brzoza',10+i) for i,H in enumerate((12.5,11))]; [tree(f'lisciaste_{i}',None,H,'lisciaste',20+i) for i,H in enumerate((11.5,9.5))]; [tree(f'sosna_{i}',None,H,'sosna',30+i) for i,H in enumerate((15,12.5))]; [tree(f'klon_mlody_{i}',None,H,'klon',40+i) for i,H in enumerate((3.9,3.7))]; tree('klonduzy_0',None,10.0,'klon_duzy',55)
    r=random.Random(8); I=lambda k,x,y,s=1,rz=None: inst(c,'Drzewo_'+k.split('_')[0],C['drzewo_'+k],x,y,-.02,r.uniform(0,6.28) if rz is None else rz,s)
    for a in (('brzoza_0',18.3,11.5,1.10),('brzoza_1',21.2,9.5,1.12),('brzoza_0',23.5,15,1.05),('brzoza_1',17.6,20,1.0),('brzoza_0',-19,20,1.0),('brzoza_1',-16.9,16,.95),('sosna_0',-24,26),('sosna_1',-21,30,1.1),('sosna_0',-29,22,.95),('lisciaste_0',-20.5,10,.8),('lisciaste_1',-24,14,1.0),('lisciaste_0',-27,8,1.0),('sosna_1',-31,14,1.0),('lisciaste_0',-8,33,1.05),('sosna_0',-2,36,.95),('brzoza_0',4,33,1.0),('lisciaste_1',10,34,1.25),('sosna_1',15,37,1.1),('lisciaste_0',21,30,1.0),('brzoza_1',-13,31,1.1),('sosna_0',27,34,1.0),('lisciaste_1',31,26,1.3),('brzoza_0',26,23,.9),
        ('lisciaste_0',-8.0,-21.6,1.0,.4),('klonduzy_0',-8.3,-13.27,1.0,.8),('lisciaste_1',2.2,-24.4,.95),('lisciaste_0',10.5,-24.2,.85),('lisciaste_1',-16.5,-24,1.0),('lisciaste_0',19,-25,.95)): I(*a)
    for i in range(210):
        a=math.radians(r.uniform(-20,200)); d=r.uniform(40,58) if i%2 else r.uniform(58,92); k=r.choice(('sosna_0','sosna_1','lisciaste_0','lisciaste_1','brzoza_0','sosna_0','lisciaste_0')); I(k,d*math.cos(a),8+d*math.sin(a)*.95,r.uniform(1.0,1.45))
def neighbour(c,roofc):
    o=inst(c,'Sasiad_dach',roofc,33.5,6.5,-2.95,rz=math.radians(0),s=(.82,.82,1.0)); mb=MB('Sasiad_dom',c); X=T(33.5,6.5,0); mb.box(-6.1,6.1,0,10.2,-.2,2.95,'tynk_bialy',xf=X); 
    for a,b in ((-5.0,-3.0),(-1.6,.2),(2.0,4.4)): mb.box(a,b,-.03,.02,.9,2.3,'antracyt',.01,xf=X); mb.box(a+.07,b-.07,-.035,-.028,.97,2.23,'szyba_ciemna',xf=X)
    for a,b in ((1.5,3.2),(5.5,7.6)): mb.box(-6.13,-6.08,a,b,.9,2.3,'antracyt',.01,xf=X); mb.box(-6.135,-6.125,a+.07,b-.07,.97,2.23,'szyba_ciemna',xf=X)
    mb.done()
def extra_mats():
    pbr('kostka_chodnik','pavement_06',1.6,sat=.15,val=1.85,tint=(.99,.97,.94),macro=.12,nstr=1.0,gamma=.9,rot=math.pi/2)
    pbr('zwir','gravel_floor_02',.9,sat=.6,val=1.25,nstr=1.6,macro=.1)
    pbr('dab_ogrod','oak_veneer_01',1.2,tint=(.80,.68,.55),grain=True,sat=.75,island=.10,nstr=.8,rmul=0,radd=.6)
    simple('szyba_ciemna',(.02,.025,.03),.03,spec=.9)
def build(c,roofc):
    extra_mats(); make_sources()
    for k in range(3):  # pojedyncze kolekcje dla instancji
        for a,b,n in (('zr_ozd_','zr_trawa_ozdobna','Trawa_ozdobna_'),('zr_law_','zr_lawenda','Lawenda_')): q=src(a+str(k)); q.objects.link(bpy.data.objects[n+str(k)])
    trees(col('Drzewa',c)); print('  drzewa',flush=True); ground(col('Nawierzchnie_trawnik',c)); print('  grunt',flush=True); fence(col('Ogrodzenie_bramy',c)); plants(col('Rosliny',c)); print('  rosliny',flush=True); z=col('Patio_tarasy',c); lounge(z); terraces(z); neighbour(col('Sasiedztwo',c),roofc)
