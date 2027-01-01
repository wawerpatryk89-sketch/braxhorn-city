from lib import *
Z1=.15; C1=2.75; Z2=3.15; C2=5.70; SOF=5.85; H=12.4
def window(c,w,s0,s1,z0,z1,d=.16,sash=2,name='Okno',sill=True,insill=True,handle=True,mat='antracyt'):
    mb=MB(name+'_rama',c); g=MB(name+'_szyba',c); f=.055;D=.075
    for a,b,l,h in ((s0,s0+f,z0,z1),(s1-f,s1,z0,z1),(s0+f,s1-f,z0,z0+f),(s0+f,s1-f,z1-f,z1)): w.box(mb,a,b,d,d+D,l,h,mat,.0025)
    n=sash; wd=(s1-s0-2*f)/n
    for i in range(n):
        a=s0+f+i*wd;b=a+wd; q=.062; k=d+.012; l=z0+f;h=z1-f
        for a2,b2,l2,h2 in ((a+.003,a+q,l+.003,h-.003),(b-q,b-.003,l+.003,h-.003),(a+q,b-q,l+.003,l+q),(a+q,b-q,h-q,h-.003)): w.box(mb,a2,b2,k,k+.072,l2,h2,mat,.003)
        w.box(g,a+q-.01,b-q+.01,k+.026,k+.030,l+q-.01,h-q+.01,'szyba'); w.box(g,a+q-.01,b-q+.01,k+.046,k+.050,l+q-.01,h-q+.01,'szyba')
        if handle:
            hs=b-q/2 if i==0 else a+q/2; zc=(l+h)/2 if h-l<1.8 else z0+1.05
            w.box(mb,hs-.014,hs+.014,k+.072,k+.082,zc-.035,zc+.035,'antracyt_mat',.003); w.box(mb,hs-.009,hs+.009,k+.082,k+.115,zc-.009,zc+.009,'antracyt_mat',.002); w.box(mb,hs-.009,hs+.009,k+.105,k+.119,zc-.11,zc+.012,'antracyt_mat',.004)
    if sill: w.box(mb,s0-.02,s1+.02,-.045,d+.01,z0-.022,z0+.004,mat,.003)
    if insill: w.box(mb,s0-.03,s1+.03,d+D,.44,z0-.03,z0+.002,'marmur',.004)
    mb.done(); o=g.done(); return o
def planks(mb,w,s0,s1,z0,z1,d0,d1,h=.178,gap=.008):
    n=round((z1-z0)/(h+gap)); p=(z1-z0)/n
    for i in range(n):
        cuts=[s0,s1]
        if s1-s0>1.2 and i%2: cuts=[s0,s0+(s1-s0)*RNG.choice((.38,.5,.64)),s1]
        for a,b in zip(cuts,cuts[1:]): w.box(mb,a+(.0015 if a!=s0 else 0),b-(.0015 if b!=s1 else 0),d0,d1,z0+i*p+gap/2,z0+(i+1)*p-gap/2,'deska_elewacja',.0025)
def unit(c):
    F=W('front',0);B=W('back',H);Lw=W('left',-7.4)
    w1=(-6.65,-4.70,4.15,5.60);w2=(-2.75,-.85,4.15,5.60); strip=(-6.65,-.85,4.15,5.60)
    # --- ściana frontowa górna (warstwa zewn. + nośna)
    mb=MB('Sciana_front_gora',c); wall(mb,F,-7.4,0,2.6,SOF,0,.12,[strip],'tynk_bialy'); wall(mb,F,-7.4,0,2.6,SOF,.12,.40,[w1,w2],'folia_dach','farba_biala','farba_biala')
    F.box(mb,-4.70,-2.75,.10,.12,4.15,5.6,'folia_dach'); mb.done()
    mb=MB('Okladzina_front',c); planks(mb,F,-4.695,-2.755,4.155,5.595,.055,.08); mb.done()
    # --- ściana boczna
    gw=(7.6,8.9,.15,2.45);b1=(7.95,8.45,3.75,5.6);b2=(10.05,10.55,3.75,5.6)
    mb=MB('Sciana_bok',c); wall(mb,Lw,.12,H-.40,-.3,SOF,0,.12,[(7.95,10.55,2.75,5.6),gw],'tynk_bialy'); wall(mb,Lw,.12,H-.40,-.3,SOF,.12,.40,[gw,b1,b2],'folia_dach','farba_biala','farba_biala'); mb.done()
    mb=MB('Okladzina_bok',c); planks(mb,Lw,7.955,10.545,2.755,3.745,.055,.08); planks(mb,Lw,8.455,10.045,3.755,5.595,.055,.08); mb.done()
    # --- tył
    ter=(-6.4,-3.4,.15,2.45);kit=(-2.7,-.7,1.2,2.45);mas=(-6.2,-4.0,3.25,5.6);bat=(-2.1,-.9,4.15,5.6)
    mb=MB('Sciana_tyl',c); wall(mb,B,-7.4,0,-.3,SOF,0,.40,[ter,kit,mas,bat],'tynk_bialy','farba_biala','farba_biala'); mb.done()
    # --- parter front
    mb=MB('Naroznik',c); mb.box(-7.0,-6.65,0,1.4,-.3,2.6,'tynk_bialy'); mb.box(-7.4,-7.0,0,.12,-.3,2.6,'tynk_bialy'); mb.done()
    nw=(-6.25,-5.85,.28,2.35);dr=(-5.15,-4.05,.15,2.40);R=W('front',1.05)
    mb=MB('Sciana_wneki',c); wall(mb,R,-6.65,-4.0,-.3,2.75,0,.35,[nw,dr],'tynk_taupe','farba_biala','tynk_taupe'); mb.box(-6.65,-4.0,.40,1.05,2.6,2.75,'tynk_bialy'); mb.done()
    gar=(-3.10,-.65,-.05,2.45); G=W('front',.12)
    mb=MB('Sciana_garaz_front',c); wall(mb,G,-4.0,0,-.3,2.75,0,.36,[(-3.10,-.65,-.3,2.45)],'folia_dach','farba_biala','tynk_taupe'); mb.done()
    mb=MB('Panele_taupe',c)
    for a,b in ((-4.0,-3.10),(-.65,0)):
        z=-.05
        for i in range(4): zz=[-.05,.62,1.28,1.94,2.6]; mb.box(a,b,.085,.121,zz[i]+.006,zz[i+1]-.006,'tynk_taupe',.006)
    mb.box(-3.10,-.65,.085,.121,2.45,2.594,'tynk_taupe',.004)
    for i in range(4): mb.box(-4.036,-3.999,.085,1.05,zz[i]+.006,zz[i+1]-.006,'tynk_taupe',.006)
    mb.done()
    # brama garażowa
    mb=MB('Brama_garazowa',c); n=5; h=(2.45+.0)/n
    for i in range(n):
        mb.box(-3.08,-.67,.30,.345,.005+i*h,(i+1)*h-.006,'brama',.006)
        for k in (1,2): mb.box(-3.07,-.68,.2975,.31,.005+i*h+k*h/3-.003,.005+i*h+k*h/3+.001,'czarny')
        mb.box(-3.08,-.67,.346,.36,.01+i*h,(i+1)*h-.01,'plastik_bialy',.004)
    mb.box(-3.09,-.66,.322,.338,.0,2.445,'czarny'); mb.box(-3.10,-3.075,.27,.36,0,2.45,'antracyt',.003); mb.box(-.675,-.65,.27,.36,0,2.45,'antracyt',.003); mb.box(-3.10,-.65,.27,.36,2.43,2.45,'antracyt',.003)
    for x in (-3.16,-.59): mb.box(x-.03,x+.03,.48,.52,.05,2.4,'stal'); mb.box(x-.03,x+.03,.5,3.1,2.42,2.47,'stal')
    mb.box(-2.1,-1.65,2.7,3.3,2.45,2.62,'plastik_bialy',.02); mb.box(-1.9,-1.85,.5,3.0,2.49,2.53,'stal'); mb.done()
    # drzwi wejściowe
    mb=MB('Drzwi_wejsciowe',c); g=MB('Drzwi_wejsciowe_szyba',c); D=W('front',1.05)
    for a,b,l,hh in ((-5.15,-5.08,.15,2.329),(-4.12,-4.05,.15,2.329),(-5.15,-4.05,2.33,2.4)): D.box(mb,a,b,.10,.19,l,hh,'antracyt',.004)
    D.box(mb,-5.15,-4.05,.08,.20,.13,.165,'stal',.003)
    D.box(mb,-5.075,-4.72,.115,.185,.17,2.325,'antracyt_mat',.005); D.box(mb,-4.54,-4.125,.115,.185,.17,2.325,'antracyt_mat',.005); D.box(mb,-4.72,-4.54,.115,.185,.17,.34,'antracyt_mat',.003); D.box(mb,-4.72,-4.54,.115,.185,2.16,2.325,'antracyt_mat',.003)
    D.box(g,-4.72,-4.54,.145,.153,.34,2.16,'szklo_mleczne')
    for zz2 in (.55,1.95): D.box(mb,-4.495,-4.475,.06,.115,zz2,zz2+.02,'stal',.002)
    mb.cyl((-4.485,1.05+.055,.42),(-4.485,1.05+.055,2.1),.016,mat='stal'); mb.cyl((-4.46,1.05+.185,1.15),(-4.46,1.05+.23,1.15),.011,mat='stal'); D.box(mb,-4.58,-4.45,.222,.242,1.14,1.16,'stal',.004)
    mb.done(); g.done()
    # podest
    mb=MB('Podest_wejscia',c); mb.box(-6.65,-4.04,-.45,1.06,-.1,.135,'plyty_taras',.012); mb.box(-5.05,-4.15,.35,.95,.135,.15,'guma',.005); mb.done()
    # okna
    window(c,F,*w1,d=.13,name='Okno_pokoj1'); window(c,F,*w2,d=.13,name='Okno_pokoj2')
    window(c,Lw,*b1,d=.13,sash=1,name='Okno_sypialnia_bok1'); window(c,Lw,*b2,d=.13,sash=1,name='Okno_sypialnia_bok2'); window(c,Lw,*gw,d=.13,sash=1,name='Okno_salon_bok',insill=False)
    window(c,R,*nw,d=.10,sash=1,name='Okno_wc',insill=False)
    window(c,B,*ter,d=.13,sash=2,name='Okno_taras',insill=False); window(c,B,*kit,d=.13,name='Okno_kuchnia',insill=False); window(c,B,*mas,d=.13,name='Okno_sypialnia',insill=False); window(c,B,*bat,d=.13,sash=1,name='Okno_lazienka')
    # balustrada szklana francuskiego okna
    mb=MB('Balustrada_sypialnia',c); g=MB('Balustrada_sypialnia_szklo',c)
    for x in (-6.28,-3.95): B.box(mb,x-.025,x+.025,-.09,0,3.3,4.25,'antracyt',.004)
    B.box(g,-6.27,-3.96,-.065,-.053,3.3,4.25,'szklo'); B.box(mb,-6.3,-3.93,-.08,-.04,4.25,4.28,'antracyt',.004); mb.done(); g.done()
    # lampy elewacyjne, domofon, numer
    mb=MB('Kinkiet_wejscie',c); mb.box(-5.52,-5.44,.97,1.05,1.72,2.02,'antracyt_mat',.006); mb.box(-5.505,-5.455,.985,1.035,1.716,1.722,'swiatlo_cieple'); mb.box(-5.505,-5.455,.985,1.035,2.018,2.024,'swiatlo_cieple'); mb.done()
    mb=MB('Domofon',c); mb.box(-5.42,-5.32,1.03,1.05,1.35,1.55,'antracyt_mat',.004); mb.box(-5.395,-5.345,1.027,1.032,1.48,1.53,'ekran',.002); mb.cyl((-5.37,1.03,1.42),(-5.37,1.022,1.42),.016,mat='stal'); mb.done()
    # skrzynka elektryczna + rynna pionowa
    mb=MB('Rura_spustowa',c)
    for y in (.22,H-.25):
        mb.tube([(-7.93,y,5.86),(-7.90,y,5.76),(-7.6,y,5.5),(-7.47,y,5.36),(-7.455,y,5.2),(-7.455,y,.25),(-7.50,y,.06),(-7.58,y,.02)],.045,'antracyt',12)
        for z in (.8,2.6,4.6): mb.box(-7.51,-7.40,y-.052,y+.052,z,z+.025,'antracyt',.003)
    mb.done()
    # cokół
    mb=MB('Cokol',c)
    Lw.box(mb,0,H,-.006,.01,-.3,.10,'tynk_komin'); B.box(mb,-7.4,0,-.006,.01,-.3,.10,'tynk_komin'); F.box(mb,-7.4,-6.65,-.006,.01,-.3,.10,'tynk_komin'); mb.done()
    # --- stropy
    mb=MB('Strop_parter',c); mb.box(-7.0,0,.4,12.0,-.3,.135,'beton'); mb.done()
    mb=MB('Strop_pietro',c)
    for r in ((-7.0,-.0,.40,3.32),(-7.0,0,6.38,12.0),(-5.05,0,3.32,6.38)): mb.box(*r,2.75,3.135,'sufit')
    mb.box(-5.06,-5.0,3.32,6.38,2.72,3.15,'dab',.004); mb.done()
    mb=MB('Strop_poddasze',c); mb.box(-7.0,0,.4,12.0,5.70,5.84,'sufit'); mb.done()
    mb=MB('Sciana_wspolna',c); mb.box(-.12,0,.4,12.0,.1,5.72,'farba_biala'); mb.done()
def chimney(c):
    mb=MB('Komin',c); x0,x1,y0,y1=-5.75,-4.45,5.1,5.75; mb.box(x0,x1,y0,y1,6.5,9.35,'tynk_komin',.01); mb.box(x0-.06,x1+.06,y0-.06,y1+.06,9.35,9.42,'antracyt',.008); mb.box(x0-.04,x1+.04,y0-.04,y1+.04,9.29,9.35,'antracyt',.004)
    for x in (-5.45,-4.75): mb.cyl((x,5.42,9.42),(x,5.42,9.62),.10,mat='antracyt',seg=20); mb.cyl((x,5.42,9.66),(x,5.42,9.69),.15,.02,mat='antracyt',seg=20); 
    for x in (-5.45,-4.75):
        for a in (0,2.1,4.2): mb.cyl((x+.09*math.cos(a),5.42+.09*math.sin(a),9.6),(x+.09*math.cos(a),5.42+.09*math.sin(a),9.67),.006,mat='antracyt',seg=6)
    pt=math.radians(27); mb.box(-.90,.90,-.47,.47,0,.05,'antracyt',.006,xf=T(-5.1,5.425,6.0+2.9*math.tan(pt)+.055)@Euler((0,-pt,0)).to_matrix().to_4x4()); mb.done()
def roof(c):
    ov=.6; X=7.4+ov; Y0=-ov; Y1=H+ov; half=(Y1-Y0)/2; pit=math.radians(27); ze=6.0; zr=ze+half*math.tan(pit); rx=X-half; ym=(Y0+Y1)/2
    c_=math.cos(pit);s_=math.sin(pit)
    planes=[('przod',(-X,Y0,ze),(1,0,0),(0,c_,s_),2*X),('tyl',(X,Y1,ze),(-1,0,0),(0,-c_,s_),2*X),('lewo',(-X,Y1,ze),(0,-1,0),(c_,0,s_),Y1-Y0),('prawo',(X,Y0,ze),(0,1,0),(-c_,0,s_),Y1-Y0)]
    sl=half/c_
    for nm,O,e,u,L in planes:
        O=np.array(O,float);e=np.array(e,float);u=np.array(u,float);n=np.cross(e,u); mb=MB('Dachowki_'+nm,c)
        tw=.305;ex=.345; rows=int(sl/ex)+2
        for j in range(rows):
            t0=j*ex-.05; x0=max(0,t0*c_)-tw; x1=L-max(0,t0*c_)+tw; i0=int(np.floor(x0/tw))-1; 
            for i in range(i0,int(x1/tw)+2):
                a=i*tw+(tw/2 if j%2 else 0); b=a+tw-.004
                if b<x0 or a>x1: continue
                jt=RNG.uniform(-.0025,.0025); lo=.062+jt;hi=.030+jt;th=.026;ch=.007;t1=t0+ex*1.22
                P=lambda s,t,k: O+e*s+u*t+n*k
                v=[P(a,t0,lo-th),P(b,t0,lo-th),P(a,t0,lo-ch),P(b,t0,lo-ch),P(a+ch*.5,t0+ch,lo),P(b-ch*.5,t0+ch,lo),P(a+ch*.5,t1,hi),P(b-ch*.5,t1,hi),P(a,t1,hi-th),P(b,t1,hi-th),P(a,t1,hi-ch),P(b,t1,hi-ch)]
                f=[(0,1,3,2),(2,3,5,4),(4,5,7,6),(0,2,10,8),(1,9,11,3),(2,4,6,10),(3,11,7,5)]
                ou=(RNG.random()*3,RNG.random()*3); uv=[[(float((np.array(v[q])-O)@e)+ou[0],float((np.array(v[q])-O)@u)+ou[1]) for q in fc] for fc in f]
                mb.add(v,f,'dachowka',uv=uv)
        ob=mb.done(origin=tuple(O)); bm=bmesh.new(); bm.from_mesh(ob.data); off=Vector(O)
        # przycięcie do krawędzi narożnych
        el=Vector(e); inn=Vector((u[0],u[1],0)).normalized()
        for base,d in ((Vector(O),(inn-el)),(Vector(O+e*L),(inn+el))): bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=base-off,plane_no=d,clear_outer=True)
        top=Vector((0,ym,0)) if nm in('przod','tyl') else Vector((-rx if nm=='lewo' else rx,0,0))
        if nm in('przod','tyl'): bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],plane_co=top-off,plane_no=inn,clear_outer=True)
        bm.to_mesh(ob.data); bm.free()
    # gąsiory
    mb=MB('Gasiory',c)
    def caps(p0,p1,r=.115):
        p0=np.array(p0,float);p1=np.array(p1,float);d=p1-p0;Ln=np.linalg.norm(d);d/=Ln; up=np.array((0,0,1.)); sd=np.cross(d,up);sd/=np.linalg.norm(sd);up=np.cross(sd,d); m=int(Ln/.36)+1;st=Ln/m
        for i in range(m):
            a=i*st-.02;b=(i+1)*st+.05; A=np.linspace(-.25,np.pi+.25,11); o=(RNG.random()*3,RNG.random()*3); V=[];
            for q,(t,rr) in enumerate(((a,r+.012),(a+.012,r+.018),(b,r))): V+= [p0+d*t+sd*np.cos(x)*rr+up*(np.sin(x)*rr*.82-.01) for x in A]
            k=11; f=[];uv=[]
            for q in range(2):
                for h in range(k-1): f.append((q*k+h,q*k+h+1,(q+1)*k+h+1,(q+1)*k+h)); uv.append([(h*.035+o[0],q*.3+o[1]),((h+1)*.035+o[0],q*.3+o[1]),((h+1)*.035+o[0],(q+1)*.3+o[1]),(h*.035+o[0],(q+1)*.3+o[1])])
            f.append(tuple(range(k))[::-1]); uv.append([(o[0]+x*.02,o[1]) for x in range(k)]); mb.add(V,f,'dachowka',uv=uv,smooth=True)
    lift=.045
    for sx in (-1,1):
        for y in (Y0,Y1): caps((sx*X,y,ze+lift),(sx*rx,ym,zr+lift))
    caps((-rx-.05,ym,zr+lift+.01),(rx+.05,ym,zr+lift+.01),.125); mb.done()
    # pełne deskowanie pod dachówką
    mb=MB('Deskowanie',c); dz=-.005
    v=[(-X,Y0,ze+dz),(X,Y0,ze+dz),(X,Y1,ze+dz),(-X,Y1,ze+dz),(-rx,ym,zr+dz),(rx,ym,zr+dz)]; mb.add(v,[(0,1,5,4),(1,2,5),(2,3,4,5),(3,0,4),(3,2,1,0)],'folia_dach'); mb.done()
    mb=MB('Podbitka',c); mb.box(-X+.03,X-.03,Y0+.03,Y1-.03,5.845,5.865,'antracyt_mat'); 
    for a in ((-X,X,Y0,Y0+.03),(-X,X,Y1-.03,Y1),(-X,-X+.03,Y0,Y1),(X-.03,X,Y0,Y1)): mb.box(*a,5.82,6.02,'antracyt',.004)
    for k in range(-46,47): mb.box(k*.17-.004,k*.17+.004,Y0+.03,Y1-.03,5.8435,5.846,'czarny')
    mb.done()
    # rynny
    mb=MB('Rynny',c); r=.066
    def gut(p0,p1):
        p0=np.array(p0,float);p1=np.array(p1,float);d=(p1-p0)/np.linalg.norm(p1-p0); sd=np.cross(d,(0,0,1.)); 
        for rr,rev in ((r,0),(r-.004,1)):
            A=np.linspace(np.pi,2*np.pi,11); P=np.array([[p+sd*np.cos(a)*rr+np.array((0,0,np.sin(a)*rr)) for a in A] for p in (p0,p1)]); mb.grid(P[:,::-1] if rev else P,'antracyt')
        for s in (-1,1): mb.cyl(p0+sd*s*r,p1+sd*s*r,.007,mat='antracyt',seg=8)
        for p in (p0,p1): mb.add([p+sd*np.cos(a)*r+np.array((0,0,np.sin(a)*r)) for a in np.linspace(np.pi,2*np.pi,11)],[tuple(range(11))],'antracyt')
    o=.072; z=5.985
    gut((-X-o,Y0-o,z),(X+o,Y0-o,z)); gut((-X-o,Y1+o,z),(X+o,Y1+o,z)); gut((-X-o,Y0-o,z),(-X-o,Y1+o,z)); gut((X+o,Y0-o,z),(X+o,Y1+o,z)); mb.done()
    mb=MB('Piorunochron',c); mb.cyl((-5.6,5.42,9.4),(-5.6,5.42,11.1),.008,.003,mat='stal',seg=8); mb.cyl((-rx,ym,zr+.1),(-rx,ym,zr+.9),.006,.003,mat='stal',seg=8); mb.cyl((-rx,ym,zr+.2),(rx,ym,zr+.2),.004,mat='stal',seg=6); mb.done()
def mirror(src,dst):
    """Druga połowa bliźniaka: lustrzane duplikaty współdzielące siatki."""
    bpy.context.view_layer.update(); S=Matrix.Diagonal((-1,1,1,1))
    for ob in list(src.objects):
        if ob.parent and ob.parent.name in src.objects: continue
        n=ob.copy(); n.name=ob.name+'_P'; dst.objects.link(n); W0=ob.matrix_world.copy()
        if ob.get('rot'):
            l,r,s=W0.decompose(); e=r.to_euler('XYZ'); n.matrix_world=Matrix.LocRotScale(Vector((-l.x,l.y,l.z)),Euler((e.x,-e.y,-e.z)),s)
        else: n.matrix_world=S@W0
