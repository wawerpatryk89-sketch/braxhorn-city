from core import *
W_=6.5; EAVE=6.30; APEX=8.98; SL=(APEX-EAVE)/3.25; YF=0.0; YU=-1.30; YB=11.5
def mats():
    g={}
    g['tynk']=pbr('Tynk biały elewacyjny','white_stucco',tint='#ece8e0',mono=True,contrast=.6,bump=.9,rough=1.0,rough_add=.1,vary=.06)
    g['grafit']=pbr('Tynk grafitowy','white_stucco',tint='#4b4946',mono=True,contrast=1.0,bump=1.0,rough=1.0,rough_add=.05,vary=.10)
    g['farba']=pbr('Farba ścienna ciepła biel','white_stucco',tint='#efece6',mono=True,contrast=.35,bump=.22,scale=.8,rough=.95)
    g['sufit']=pbr('Farba sufitowa','white_stucco',tint='#f6f5f2',mono=True,contrast=.3,bump=.15,rough=1)
    g['beton_g']=pbr('Posadzka garażu','concrete_floor_02',tint='#9a9894',mono=True,contrast=.5,rough=.6)
    g['al']=plain('Aluminium antracyt','#26282b',.42,bump=.05,bscale=900)
    g['blacha']=plain('Blacha antracyt','#2b2d30',.38,metal=.0,coat=.1,rvar=.08)
    g['inox']=plain('Stal szczotkowana','#c9c8c5',.28,metal=1,rvar=.06)
    g['chrom']=plain('Chrom','#dcdcdc',.06,metal=1)
    g['czarny']=plain('Stal czarna mat','#141414',.45,bump=.04,bscale=800)
    g['bialy']=plain('Lakier biały satyna','#f0eeea',.32)
    g['szyba']=glass()
    g['cegla']=pbr('Cegła elewacyjna','concrete_wall_008',tint='#ffffff',mono=True,contrast=1.6,scale=.35,bump=1.3,attr=True,rough=1,rough_add=.1)
    g['fuga']=pbr('Fuga','concrete_wall_008',tint='#8f877c',mono=True,contrast=.7,scale=.3,rough=1,rough_add=.1)
    g['dach']=pbr('Dachówka płaska grafit','concrete_wall_008',tint='#3a3c3f',mono=True,contrast=.6,scale=.5,attr=True,rough=.75)
    g['dab']=pbr('Dąb naturalny','rosewood_veneer_02',tint='#b3977a',mono=True,contrast=1.0,rough=1.0,rough_add=.08)
    g['dab_podl']=pbr('Podłoga dębowa','wood_floor',hsv=(.5,.72,1.75),rough=.95,bump=.7)
    g['jodelka']=pbr('Jodełka dębowa','herringbone_parquet',hsv=(.5,.78,1.25),rough=.95,bump=.7)
    g['gres']=tiles('Gres szary 60x120','#a5a19a',w=.6,h=1.2,tex='concrete_wall_008',rough=.32,grout='#75716b')
    g['gres_b']=tiles('Gres beżowy 60x60','#b9b0a2',w=.6,h=.6,tex='concrete_wall_008',rough=.28,grout='#8b857b')
    g['led']=emission('LED ciepły',(1,.72,.42),9)
    g['spot']=emission('Oczko LED',(1,.8,.56),25)
    g['uszcz']=plain('Guma czarna','#0c0c0c',.8)
    return g
G=None
def cellwall(mb,plane,p0,p1,u0,u1,z0,z1,ops,mA,mB,mR=None):
    """ściana z otworami: czyste lica, bez ścian wewnętrznych"""
    mR=mR or mB
    us=sorted({u0,u1,*[min(max(o[0],u0),u1) for o in ops],*[min(max(o[1],u0),u1) for o in ops]}); zs=sorted({z0,z1,*[min(max(o[2],z0),z1) for o in ops],*[min(max(o[3],z0),z1) for o in ops]})
    nu,nz=len(us)-1,len(zs)-1
    F=np.ones((nu+2,nz+2),bool); F[0]=F[-1]=False; F[:,0]=F[:,-1]=False
    for i in range(nu):
        for k in range(nz):
            cu,cz=(us[i]+us[i+1])/2,(zs[k]+zs[k+1])/2
            if any(o[0]<cu<o[1] and o[2]<cz<o[3] for o in ops): F[i+1,k+1]=False
    def q(a,b,c,d,mat,flip):
        pts=[a,b,c,d]; pts=pts[::-1] if flip else pts
        P=np.array([(p[0],p[2],p[1]) if plane=='y' else (p[2],p[0],p[1]) for p in pts]); 
        n=np.cross(P[1]-P[0],P[2]-P[0]); ax=int(np.argmax(abs(n))); o=[i for i in range(3) if i!=ax]
        mb.raw(P,range(4),[4],P[:,o],mat)
    fl=(plane=='x')
    for i in range(nu):
        for k in range(nz):
            if not F[i+1,k+1]: continue
            a,b,c,d=us[i],us[i+1],zs[k],zs[k+1]
            q((a,c,p0),(b,c,p0),(b,d,p0),(a,d,p0),mA,fl); q((a,c,p1),(b,c,p1),(b,d,p1),(a,d,p1),mB,not fl)
            if not F[i,k+1]: q((a,c,p0),(a,d,p0),(a,d,p1),(a,c,p1),mR,fl)
            if not F[i+2,k+1]: q((b,c,p0),(b,d,p0),(b,d,p1),(b,c,p1),mR,not fl)
            if not F[i+1,k]: q((a,c,p0),(b,c,p0),(b,c,p1),(a,c,p1),mR,not fl)
            if not F[i+1,k+2]: q((a,d,p0),(b,d,p0),(b,d,p1),(a,d,p1),mR,fl)
def window(mb0,gb0,x0,x1,z0,z1,y,div=1,out=-1,handle=True,fr=.055,sash=.05,sill=True,slide=False,parts=None,nm='Okno',ops=None):
    """okno w ścianie prostopadłej do y; y = zewnętrzne lico ramy, out=-1: zewnętrze w kierunku -y"""
    al=G['al']; d=.075; s=-out; ya,yb=y,y+s*d; mb=mb0; gb=gb0
    mb.box(x0,ya,z0,x0+fr,yb,z1,al); mb.box(x1-fr,ya,z0,x1,yb,z1,al); mb.box(x0+fr,ya,z0,x1-fr,yb,z0+fr,al); mb.box(x0+fr,ya,z1-fr,x1-fr,yb,z1,al)
    w=(x1-x0-2*fr)/div
    for i in range(div):
        a=x0+fr+i*w; b=a+w; off=s*(.0+(.05 if slide and i%2 else .012)); yy=ya+off; ye=yy+s*.07
        e=.012 if i else 0; op=(ops or [None]*div)[i]; mb,gb=mb0,gb0
        if op:
            w_=b-a
            if op=='S': mb=part(f'{nm} – skrzydło przesuwne',((a+b)/2,yy,z0+fr),'przesuw',os=(-1. if i else 1.,0.,0.),dyst=w_-.10,nazwa='drzwi tarasowe',czas=1.4)
            else: mb=part(f'{nm} – skrzydło {i+1}',(a if op=='L' else b,ye,z0+fr),'zawias',os=(0.,0.,1.),kat=(82. if op=='L' else -82.)*s,nazwa='okno' if z0>.5 and not 2.9<z0<3.3 else 'drzwi balkonowe' if z0>1 else 'drzwi do ogrodu',czas=.9)
            gb=mb; parts.append(mb)
        mb.box(a,yy,z0+fr,a+sash,ye,z1-fr,al); mb.box(b-sash,yy,z0+fr,b,ye,z1-fr,al); mb.box(a+sash,yy,z0+fr,b-sash,ye,z0+fr+sash,al); mb.box(a+sash,yy,z1-fr-sash,b-sash,ye,z1-fr,al)
        gy=yy+s*.03; A,B,C,D=a+sash-.004,b-sash+.004,z0+fr+sash-.004,z1-fr-sash+.004
        for g in(gy,gy+s*.02): gb.raw([(A,g,C),(B,g,C),(B,g,D),(A,g,D)],range(4),[4],[(0,0),(1,0),(1,1),(0,1)],G['szyba'])
        if handle and (not slide or i==div-1):
            hx=b-sash/2 if i%2==0 else a+sash/2; hz=(z0+z1)/2 if not slide else 1.05+z0
            mb.box(hx-.013,ye,hz-.035,hx+.013,ye+s*.012,hz+.035,G['inox']); mb.box(hx-.009,ye+s*.012,hz-.01,hx+.009,ye+s*.045,hz+.01,G['inox']); mb.box(hx-.010,ye+s*.035,hz-.125,hx+.010,ye+s*.048,hz+.01,G['inox'])
def door_int(mb0,plane,p0,p1,u0,u1,mat,frame,hinge=0,open_=0,z=0,h=2.06,glassy=None,gb=None,parts=None,nm='Drzwi',kat=90):
    """drzwi wewnętrzne z ościeżnicą; open_ w stopniach"""
    ft=.045; fo=.02; mb=mb0
    def bx(a0,q0,za,a1,q1,zb,m,**k):
        if plane=='y': mb.box(a0,q0,za,a1,q1,zb,m,**k)
        else: mb.box(q0,a0,za,q1,a1,zb,m,**k)
    bx(u0,p0-fo,z,u0+ft,p1+fo,z+h+ft,frame); bx(u1-ft,p0-fo,z,u1,p1+fo,z+h+ft,frame); bx(u0+ft,p0-fo,z+h,u1-ft,p1+fo,z+h+ft,frame)
    for q,sg in((p0-fo,-1),(p1+fo,1)):
        bx(u0-.05,q,z,u0+.012,q+sg*.012,z+h+ft+.05,frame); bx(u1-.012,q,z,u1+.05,q+sg*.012,z+h+ft+.05,frame); bx(u0+.012,q,z+h+ft-.012,u1-.012,q+sg*.012,z+h+ft+.05,frame)
    w=u1-u0-2*ft-.004; hu=u0+ft+.002 if hinge==0 else u1-ft-.002; sgn=1 if hinge==0 else -1; pm=(p0+p1)/2
    X=M4((hu,pm,z),(0,0,0)) if plane=='y' else M4((pm,hu,z),(0,0,pi/2))
    mb=part(nm,X[:3,3],'zawias',os=(0.,0.,1.),kat=float(kat),nazwa='drzwi',czas=.8,start=int(open_!=0)); gb=mb; parts.append(mb)
    Xo=np.eye(4); mb.X=X
    a,b=(0,w) if sgn>0 else (-w,0)
    if plane=='x': pass
    if glassy:
        f=.045
        mb.box(a,-.02,.008,a+f,.02,h-.003,glassy); mb.box(b-f,-.02,.008,b,.02,h-.003,glassy); mb.box(a+f,-.02,.008,b-f,.02,.12,glassy); mb.box(a+f,-.02,h-.06,b-f,.02,h-.003,glassy)
        for k in range(1,5): zz=.12+(h-.18)*k/5; mb.box(a+f,-.012,zz-.011,b-f,.012,zz+.011,glassy)
        mb.raw([(a+f,0,.12),(b-f,0,.12),(b-f,0,h-.06),(a+f,0,h-.06)],range(4),[4],[(0,0)]*4,G['szyba'])
    else: mb.box(a,-.02,.008,b,.02,h-.003,mat,c=.002,grain=2)
    hx=(b-.06) if sgn>0 else (a+.06); dr=-1 if sgn>0 else 1
    for sd in(-1,1):
        mb.box(hx-.025,sd*.02,1.0,hx+.025,sd*.027,1.05,G['czarny']); mb.cyl(0,0,0,.035,.009,G['czarny'],12,X=M4((hx,sd*.025,1.025),(-sd*pi/2,0,0))); mb.box(hx-.01,sd*.05,1.016,hx+dr*.13,sd*.064,1.034,G['czarny'])
    mb.X=Xo
def skirting(mb,x0,y0,x1,y1,z,gaps=(),mat=None,h=.08,t=.014,sides='NSEW'):
    """listwy: gaps=[(strona,u0,u1)]"""
    mat=mat or G['bialy']
    for sd in sides:
        a,b=(x0,x1) if sd in'NS' else (y0,y1)
        gs=sorted((g[1],g[2]) for g in gaps if g[0]==sd); cur=a; seg=[]
        for g0,g1 in gs:
            if g0>cur: seg.append((cur,g0))
            cur=max(cur,g1)
        if cur<b: seg.append((cur,b))
        for p,q in seg:
            if sd=='S': mb.box(p,y0,z,q,y0+t,z+h,mat)
            if sd=='N': mb.box(p,y1-t,z,q,y1,z+h,mat)
            if sd=='W': mb.box(x0,p,z,x0+t,q,z+h,mat)
            if sd=='E': mb.box(x1-t,p,z,x1,q,z+h,mat)
def floor(mb,x0,y0,x1,y1,z,mat,holes=()):
    """płyta podłogi z wycięciami"""
    xs=sorted({x0,x1,*[h[0] for h in holes],*[h[2] for h in holes]}); ys=sorted({y0,y1,*[h[1] for h in holes],*[h[3] for h in holes]})
    for i in range(len(xs)-1):
        for j in range(len(ys)-1):
            cx,cy=(xs[i]+xs[i+1])/2,(ys[j]+ys[j+1])/2
            if any(h[0]<cx<h[2] and h[1]<cy<h[3] for h in holes): continue
            P=[(xs[i],ys[j],z),(xs[i+1],ys[j],z),(xs[i+1],ys[j+1],z),(xs[i],ys[j+1],z)]; mb.raw(P,range(4),[4],[(p[0],p[1]) for p in P],mat)
def ceil(mb,x0,y0,x1,y1,z,mat,holes=()):
    k=len(mb.l); floor(mb,x0,y0,x1,y1,z,mat,holes)
    for i in range(k,len(mb.l)): mb.l[i]=mb.l[i][::-1].copy(); mb.uv[i]=mb.uv[i][::-1].copy()
BR=['#a29382','#8d7f70','#ad9f8b','#7d7063','#b5a791','#968876','#a59783','#74685c','#a99b87']
def bricks(mb,x0,x1,z0,z1,y,out=-1,L=.25,H=.052,f=.010):
    """okładzina z pojedynczych cegieł (prawdziwa geometria)"""
    mb.raw([(x0,y,z0),(x1,y,z0),(x1,y,z1),(x0,y,z1)][::1 if out<0 else -1],range(4),[4],[(x0,z0),(x1,z0),(x1,z1),(x0,z1)][::1 if out<0 else -1],G['fuga'])
    n=int((z1-z0)/(H+f)); z=z0+((z1-z0)-n*(H+f)+f)/2
    for r in range(n):
        x=x0+f/2-(R.choice([0,.083,.125,.17])) 
        while x<x1:
            l=L; a=max(x,x0+.002); b=min(x+l,x1-.002)
            if b-a>.03:
                c=np.array(hexc(R.choice(BR))[:3])*R.uniform(.85,1.12); d=.012+R.uniform(-.002,.003)
                mb.box(a,y+(-.01 if out>0 else .01),z,b,y+out*d,z+H,G['cegla'],c=.0025,grain=0,col=c)
            x+=l+f
        z+=H+f
# okna frontowe
FW=[(1.15,2.20),(4.30,5.35)]; FZ=(3.35,5.60)
RWU=[(.75,2.15),(3.75,5.55)]; RZU=(3.02+.0,5.45)
RWG=[(.55,3.95,2),(4.40,6.0,1)]; RZG=(0.02,2.42)
GAR=(3.42,6.02,0,2.28); ENT=(1.62,2.74,0,2.38)
ST=(.12,1.12,1.7,5.7)   # schody
def build_shell(C):
    """jedna sztuka (typ A: wejście po lewej, garaż po prawej) – siatki współdzielone przez 4 segmenty"""
    global G; G=mats(); g=G; out={}; PP=[]
    # --- ściany zewnętrzne
    mb=MB(); gb=MB()
    tb,gr,fa=g['tynk'],g['grafit'],g['farba']
    cellwall(mb,'y',0,.30,.12,6.38,-.25,2.72,[GAR,ENT],gr,fa,gr)
    ops=[(1.05,5.45,FZ[0]-.10,FZ[1]+.10)]
    cellwall(mb,'y',YU,YU+.20,0,6.5,2.60,EAVE,ops,tb,tb,g['al'])
    iops=[(a,b,FZ[0],FZ[1]) for a,b in FW]
    cellwall(mb,'y',YU+.20,YU+.35,.12,6.38,2.60,EAVE,iops,g['fuga'],fa,g['bialy'])
    mb.prism([(0,EAVE),(3.25,APEX),(6.5,EAVE)],YU,YU+.25,tb)
    # opaska okien frontowych
    a,b,z0,z1=1.05,5.45,FZ[0]-.10,FZ[1]+.10; t=.05; ya=YU-.025; yb=YU+.20
    al=g['al']
    mb.box(a-.01,ya,z0-.01,a+t,yb,z1+.01,al); mb.box(b-t,ya,z0-.01,b+.01,yb,z1+.01,al); mb.box(a+t,ya,z0-.01,b-t,yb,z0+t,al); mb.box(a+t,ya,z1-t,b-t,yb,z1+.01,al)
    for x in(2.20,4.30): mb.box(x-.02,ya+.02,z0+t,x+.02,yb,z1-t,al)
    for wa,wb in FW: window(mb,gb,wa+.02,wb-.02,FZ[0]-.05,FZ[1]+.05,YU+.10,1,parts=PP,nm='Okno front '+('A' if wa<2 else 'B'),ops=['L' if wa<2 else 'R'])
    bricks(mb,2.22,4.28,z0+t,z1-t,YU+.06)
    for wa,wb in FW: mb.box(wa-.04,YU+.17,FZ[0]-.03,wb+.04,YU+.35+.16,FZ[0],g['bialy'])
    # strop nad podcieniem (podbitka) + oprawy
    mb.box(0,YU+.004,2.56,6.5,.0,2.62,gr)
    mb.box(.0,YU-.012,2.55,6.5,YU+.03,2.615,g['blacha'])
    for x in(1.3,2.9,4.1,5.4): mb.cyl(x,-.62,2.545,2.56,.045,g['inox'],20); mb.cyl(x,-.62,2.543,2.556,.034,g['spot'],20)
    # tył
    rops=[(a,b,RZG[0],RZG[1]) for a,b,_ in RWG]
    cellwall(mb,'y',YB-.30,YB,0.12,6.38,-.25,2.85,rops,fa,tb,tb)
    ruo=[(RWU[0][0]-.06,RWU[1][1]+.06,RZU[0]-.06,RZU[1]+.06)]
    cellwall(mb,'y',YB-.15,YB,0,6.5,2.85,EAVE,ruo,tb,tb,al)
    cellwall(mb,'y',YB-.30,YB-.15,.12,6.38,2.85,EAVE,[(a,b,*RZU) for a,b in RWU],fa,g['fuga'],g['bialy'])
    mb.prism([(0,EAVE),(3.25,APEX),(6.5,EAVE)],YB-.25,YB,tb)
    a,b=RWU[0][0]-.06,RWU[1][1]+.06; z0,z1=RZU[0]-.06,RZU[1]+.06; yo=YB+.025; yi=YB-.16
    mb.box(a-.01,yi,z0-.01,a+t,yo,z1+.01,al); mb.box(b-t,yi,z0-.01,b+.01,yo,z1+.01,al); mb.box(a+t,yi,z0-.01,b-t,yo,z0+t,al); mb.box(a+t,yi,z1-t,b-t,yo,z1+.01,al)
    for x in(RWU[0][1],RWU[1][0]): mb.box(x-.02,yi,z0+t,x+.02,yo-.02,z1-t,al)
    for k,(wa,wb) in enumerate(RWU):
        window(mb,gb,wa,wb,RZU[0]-.01,RZU[1]+.01,YB-.09,2,out=1,parts=PP,nm='Portfenetr '+'AB'[k],ops=['L','R'])
        # balustrada szklana typu portfenetr
        mb.box(wa+.0,YB+.0,3.98,wb,YB+.022,4.02,al); gb.raw([(wa,YB+.012,3.08),(wa,YB+.012,3.99),(wb,YB+.012,3.99),(wb,YB+.012,3.08)],range(4),[4],[(0,0)]*4,g['szyba'])
    bricks(mb,RWU[0][1]+.02,RWU[1][0]-.02,z0+t,z1-t,YB-.06,out=1)
    for (wa,wb,d) in RWG: window(mb,gb,wa,wb,RZG[0]-.02,RZG[1],YB-.14,d,out=1,slide=d>1,parts=PP,nm='Taras HST' if d>1 else 'Drzwi ogrodowe',ops=[None,'S'] if d>1 else ['L'])
    # lampy ogrodowe
    for x in(.34,4.17,6.2): mb.box(x-.05,YB,1.95,x+.05,YB+.09,2.15,g['czarny']); mb.box(x-.035,YB+.015,1.944,x+.035,YB+.075,1.951,g['spot']); mb.box(x-.035,YB+.015,2.149,x+.035,YB+.075,2.156,g['spot'])
    # brama garażowa segmentowa
    x0,x1,_,zt=GAR; yg=.16
    for k in range(4):
        zz=.01+k*(zt-.01)/4; h=(zt-.01)/4-.006; mb_=mb; mb=part(f'Brama garażowa panel {k+1}',((x0+x1)/2,yg+.02,zz+h/2),'brama',idx=k,wys=(zt-.01)/4,gora=zt+.06,nazwa='bramę',czas=4.5); PP.append(mb)
        if k==0: mb.box(x0+.02,yg-.01,0,x1-.02,yg+.05,.016,g['uszcz']); mb.box((x0+x1)/2-.09,yg-.02,.30,(x0+x1)/2+.09,yg-.008,.325,g['inox'])
        mb.box(x0+.02,yg,zz,x1-.02,yg+.04,zz+h,g['blacha'],c=.004)
        mb.box(x0+.02,yg-.004,zz+h*.5-.004,x1-.02,yg+.002,zz+h*.5+.004,g['uszcz'],c=.001); mb=mb_
    mb.box(x0,yg-.02,0,x0+.05,yg+.05,zt,al); mb.box(x1-.05,yg-.02,0,x1,yg+.05,zt,al); mb.box(x0,yg-.02,zt-.05,x1,yg+.05,zt,al)
    for x in(x0+.03,x1-.03): mb.tube([(x,yg+.08,.05),(x,yg+.08,zt-.1),(x,yg+.14,zt+.05),(x,yg+.30,zt+.09),(x,yg+2.45,zt+.09)],.016,g['inox'],8)
    mb.box((x0+x1)/2-.04,yg+.2,zt+.20,(x0+x1)/2+.04,yg+2.9,zt+.24,g['inox']); mb.rbox((x0+x1)/2,yg+3.0,zt+.12,.32,.42,.16,.02,g['bialy'])
    # drzwi wejściowe
    x0,x1,_,zt=ENT; yd=.14
    mb.box(x0,yd,0,x0+.06,yd+.09,zt,al); mb.box(x1-.06,yd,0,x1,yd+.09,zt,al); mb.box(x0+.06,yd,zt-.06,x1-.06,yd+.09,zt,al); mb.box(x0,yd-.06,-.02,x1,yd+.12,.015,g['inox'])
    dm=g['dab_zew']=pbr('Drewno elewacyjne','oak_wood_planks',tint='#7d5b3c',mono=True,contrast=1.3,rough=1.1,bump=1)
    mb_=mb; mb=part('Drzwi wejściowe',(x0+.065,yd+.075,0),'zawias',os=(0.,0.,1.),kat=92.,nazwa='drzwi',czas=.9); PP.append(mb)
    mb.box(x0+.065,yd+.01,.018,x1-.28,yd+.08,zt-.065,dm,grain=2); mb.box(x1-.28,yd+.01,.018,x1-.235,yd+.08,zt-.065,al); 
    gb.raw([(x1-.23,yd+.045,.018),(x1-.07,yd+.045,.018),(x1-.07,yd+.045,zt-.065),(x1-.23,yd+.045,zt-.065)],range(4),[4],[(0,0)]*4,g['szyba'])
    mb.rod((x1-.36,yd-.055,.55),(x1-.36,yd-.055,1.75),.015,g['inox'],14)
    for z in(.7,1.6): mb.rod((x1-.36,yd-.055,z),(x1-.36,yd+.02,z),.009,g['inox'])
    mb.box(x1-.40,yd+.08,1.0,x1-.33,yd+.088,1.2,g['inox']); mb.box(x1-.45,yd+.11,1.08,x1-.33,yd+.125,1.10,g['inox']); mb.rod((x1-.365,yd+.08,1.09),(x1-.365,yd+.12,1.09),.008,g['inox'])
    mb=mb_; mb.box(x1-.075,yd+.01,.018,x1-.065,yd+.08,zt-.065,al); mb.box(x1-.232,yd+.01,.018,x1-.222,yd+.08,zt-.065,al)
    mb.box(x0-.27,-.008,1.35,x0-.15,.005,1.57,g['czarny']); mb.cyl(0,0,0,.01,.014,g['inox'],16,X=M4((x0-.21,-.006,1.42),(pi/2,0,0)))   # wideodomofon
    for x in(x0-.21,3.12): mb.box(x-.045,-.10,1.88,x+.045,.0,2.10,g['czarny']); mb.box(x-.032,-.085,1.874,x+.032,-.015,1.882,g['spot']); mb.box(x-.032,-.085,2.098,x+.032,-.015,2.106,g['spot'])
    mb.box(x0-.1,-.62,-.045,x1+.1,-.06,-.028,g['uszcz'])   # wycieraczka
    out['Elewacja']=mb; out['Szyby']=gb
    # --- dach
    rb=MB(); th=.16; n=np.array([-SL,1])/math.hypot(SL,1)
    for s in(0,1):
        X=np.eye(4)
        if s: X=np.diag([-1.,1,1,1]); X[0,3]=6.5
        rb.X=X
        p0=np.array([0,EAVE]);p1=np.array([3.25,APEX]); q0=p0+np.array([0,.17]); q1=p1+np.array([0,.17])
        rb.prism([p0,p1,q1,q0],YU+.02,YB-.02,g['blacha'])
        ln=np.linalg.norm(p1-p0); u=(p1-p0)/ln; nr=12; ex=ln/nr; ny=int((YB-YU-.06)/.30); wy=(YB-YU-.06)/ny
        ang=math.atan2(u[1],u[0])
        for r in range(nr):
            for k in range(ny):
                yy=YU+.03+(k+(.5 if r%2 else 0))*wy
                y2=min(yy+wy-.004,YB-.03)
                if r%2 and k==0: pass
                c=.9+.2*R.random(); base=q0+u*(r*ex)
                T=M4((base[0],0,base[1]),(0,-ang,0))@M4((0,0,.0),(0,.035,0))
                rb.box(-.02,yy,.018+.004,ex+.03,y2,.036,g['dach'],c=.0025,col=(c,c,c),X=T,grain=0)
        rb.X=X
        # obróbka szczytowa
        for ya,yb_ in((YU-.045,YU+.05),(YB-.05,YB+.045)):
            rb.prism([p0+np.array([0,-.02]),p1+np.array([0,-.02]),p1+np.array([0,.245]),p0+np.array([0,.245])],ya,yb_,g['blacha'])
    rb.X=np.eye(4)
    for k in range(32):
        y=YU+.02+k*.4; 
        if y<YB-.1: rb.prism([(3.25-.13,APEX+.13),(3.25,APEX+.265),(3.25+.13,APEX+.13)],y,min(y+.41,YB),g['blacha'])
    # komin wentylacyjny
    rb.box(4.35,7.1,7.4,4.95,8.0,9.35,g['grafit']); rb.box(4.29,7.04,9.35,5.01,8.06,9.42,g['blacha'])
    for y in(7.3,7.55,7.8): rb.cyl(4.65,y,9.42,9.62,.07,g['blacha'],20); rb.lathe([(0,9.72),(.11,9.68),(.11,9.665),(0,9.69)],g['blacha'],20,(4.65,y,0))
    out['Dach']=rb
    # --- ściany wewnętrzne, stropy, podłogi
    ib=MB(); dg=MB()
    H1=2.68; fz=2.985; cz=5.72
    cellwall(ib,'x',3.0,3.1,.30,5.7,0,H1,[(4.35,5.25,-1,2.105)],fa,fa,fa)
    cellwall(ib,'y',5.7,5.8,.12,6.38,0,H1,[(1.55,2.75,-1,2.345)],fa,fa,fa)
    cellwall(ib,'y',1.6,1.7,.12,1.42,0,H1,[],fa,fa); cellwall(ib,'x',1.32,1.42,.30,1.6,0,H1,[(.55,1.38,-1,2.105)],fa,fa,fa)
    # piętro
    cellwall(ib,'x',3.2,3.3,YU+.35,2.6,3,cz,[],fa,fa)
    cellwall(ib,'y',2.6,2.7,.12,6.38,3,cz,[(1.55,2.43,-1,5.105),(3.42,4.30,-1,5.105),(4.55,6.25,-1,5.25)],fa,fa,fa)
    cellwall(ib,'y',3.7,3.8,2.2,6.38,3,cz,[],fa,fa); cellwall(ib,'x',4.4,4.48,2.7,3.7,3,cz,[],fa,fa)
    cellwall(ib,'x',2.2,2.3,3.8,5.7,3,cz,[(4.72,5.54,-1,5.105)],fa,fa,fa); cellwall(ib,'y',5.7,5.8,2.2,6.38,3,cz,[],fa,fa)
    cellwall(ib,'y',6.7,6.8,.12,6.38,3,cz,[(1.30,2.18,-1,5.105),(3.42,4.30,-1,5.105),(4.55,6.25,-1,5.25)],fa,fa,fa); cellwall(ib,'x',4.4,4.48,5.8,6.7,3,cz,[],fa,fa)
    cellwall(ib,'x',2.75,2.85,6.8,YB-.30,3,cz,[],fa,fa)
    # ściany między segmentami (od środka)
    for x,ax in((.12,0),(6.38,1)):
        for ya,yb_,za,zb in((.30,YB-.30,0,H1),(YU+.35,YB-.30,2.99,cz)):
            P=[(x,ya,za),(x,yb_,za),(x,yb_,zb),(x,ya,zb)]; P=P if ax==0 else P[::-1]
            if x==.12 and za==0:
                pass
            ib.raw(P,range(4),[4],[(p[1],p[2]) for p in P],fa)
    hole=(.12,2.7,1.12,5.7)
    # pas ściany przy schodach w grubości stropu
    for P in([(.12,2.7,H1),(.12,5.7,H1),(.12,5.7,3),(.12,2.7,3)],[(1.12,5.7,H1),(1.12,2.7,H1),(1.12,2.7,2.985),(1.12,5.7,2.985)],[(1.12,2.7,H1),(.12,2.7,H1),(.12,2.7,2.985),(1.12,2.7,2.985)],[(.12,5.7,H1),(1.12,5.7,H1),(1.12,5.7,2.985),(.12,5.7,2.985)]):
        ib.raw(P,range(4),[4],[(p[0]+p[1],p[2]) for p in P],fa)
    su=g['sufit']
    ceil(ib,.12,.30,6.38,5.75,H1,su,[hole]); ceil(ib,.12,5.75,6.38,YB-.30,H1,su); ceil(ib,.12,YU+.35,6.38,YB-.30,cz,su)
    floor(ib,.12,.30,3.05,5.75,0,g['gres']); floor(ib,3.05,.20,6.38,5.75,-.005,g['beton_g']); 
    out['Ściany wewnętrzne i stropy']=ib
    # drzwi
    db=MB(); w,f=g['bialy'],g['bialy']
    Dd=lambda *q,**k:door_int(db,*q,w,f,parts=PP,**k)
    Dd('x',3.0,3.1,4.35,5.25,nm='Drzwi do garażu',kat=88); Dd('x',1.32,1.42,.55,1.38,nm='Drzwi WC',kat=-85)
    door_int(db,'y',5.7,5.8,1.55,2.75,w,g['czarny'],open_=78,h=2.3,glassy=g['czarny'],parts=PP,nm='Drzwi loftowe do salonu',kat=78)
    Dd('y',2.6,2.7,1.55,2.43,z=3,nm='Drzwi pokój dziecka',kat=-86); Dd('y',2.6,2.7,3.42,4.30,z=3,nm='Drzwi gabinet',kat=-86); Dd('x',2.2,2.3,4.72,5.54,hinge=1,z=3,nm='Drzwi łazienka',kat=80)
    Dd('y',6.7,6.8,1.30,2.18,z=3,nm='Drzwi pokój młodzieżowy',kat=86); Dd('y',6.7,6.8,3.42,4.30,z=3,nm='Drzwi sypialnia',kat=86)
    # listwy
    skirting(db,1.42,.30,3.0,1.6,0,[('S',1.55,2.8),('W',.5,1.43),('N',0,9)]); skirting(db,.12,1.7,3.0,5.7,0,[('W',0,9),('S',1.4,3.1),('E',1.8,4.05),('E',4.3,5.3),('N',0,1.15),('N',1.5,2.8)])
    skirting(db,.12,5.8,6.38,YB-.3,0,[('S',1.5,2.8),('S',3.0,6.4),('N',.5,4.0),('N',4.35,6.05),('E',5.8,6.6),('W',6.9,10.4)])
    skirting(db,.12,YU+.35,3.2,2.6,3,[('N',1.5,2.5)]); skirting(db,3.3,YU+.35,6.38,2.6,3,[('N',3.3,4.35),('N',4.5,6.3)])
    skirting(db,.12,6.8,2.75,YB-.3,3,[('S',1.25,2.23),('N',.7,2.2)]); skirting(db,2.85,6.8,6.38,YB-.3,3,[('S',3.37,4.35),('S',4.5,6.3),('N',3.7,5.6)])
    skirting(db,1.2,2.7,2.2,6.7,3,[('W',0,9),('E',2.6,3.75),('E',4.67,5.59),('E',5.7,9),('S',1.5,2.5),('N',1.25,2.23)]); skirting(db,2.2,2.7,4.4,3.7,3,[('S',2,2.48),('S',3.37,4.35),('W',0,9)])
    out['Drzwi i listwy']=db; out['Szkło drzwi']=dg
    # --- schody
    sb=MB(); n=17; hr=3.0/n; tr=.25; x0,x1=.12,1.12; da=g['dab']
    for i in range(n-1):
        y=1.7+i*tr; z=(i+1)*hr
        sb.box(x0+.005,y-.03,z-.04,x1+.0,y+tr+.01,z,da,c=.004,grain=0); sb.box(x0+.005,y,z-hr,x1-.01,y+.02,z-.04,g['bialy'],c=.001)
        sb.box(x0+.006,y-.02,z-.046,x1-.02,y-.012,z-.040,g['led'],c=.0005) if i%1==0 else None
    sb.box(x0+.005,5.70-.03,2.96,x1,5.72,3.0,da,grain=0); sb.box(x0+.005,5.70,2.96-hr+.04,x1-.01,5.72,2.96,g['bialy'])
    # policzek + zabudowa pod schodami z frontami
    P=[(1.72,0),(5.70,0),(5.70,2.62)]; 
    for i in range(n-2,-1,-1): z=(i+1)*hr-.04; P+=[(1.7+(i+1)*tr,z),(1.7+i*tr+.02,z)]
    sb.prism([(p[0],p[1]) for p in P],1.06,1.10,g['bialy'],plane='yz')
    for a,b in((3.2,4.0),(4.0,4.8),(4.8,5.6)):
        h=(a-1.7)/tr*hr-.15
        for q in(a,b): sb.box(1.0999,q-.0015,.06,1.102,q+.0015,h,g['uszcz'],c=.0004)
        sb.box(1.0999,a,h-.0015,1.102,b,h+.0015,g['uszcz'],c=.0004)
    # balustrada: stalowe pręty od stopni, pochwyt dębowy
    for i in range(n-1):
        for k in(0,1):
            y=1.7+i*tr+.06+k*tr/2; z=(i+1)*hr; zt=(y-1.7)/tr*hr+hr+.92
            if zt<3.02 or i<12: sb.rod((1.075,y,z),(1.075,y,min(zt,2.72 if y>2.7 else zt)),.007,g['czarny'],8)
    ya,yb_=1.7,3.72
    sb.tube([(1.075,1.62,.92+hr*.7),(1.075,2.2,.92+(2.2-1.7)/tr*hr+hr),(1.075,3.55,.92+(3.55-1.7)/tr*hr+hr*.9)],.021,da,12)
    for y in(2.0,3.0,4.0,5.0): z=(y-1.7)/tr*hr+hr+.9; sb.rod((.12,y,z-.05),(.18,y,z),.008,g['czarny'])
    sb.tube([(.18,1.9,.9+.14+hr),(.18,3.5,.9+(3.5-1.7)/tr*hr+hr),(.18,5.6,.9+(5.6-1.7)/tr*hr+hr)],.021,da,12)
    # balustrada na piętrze
    sb.box(1.10,2.7,2.97,1.17,5.7,3.06,da); sb.box(1.11,2.7,3.95,1.16,5.72,3.99,da); 
    for k in range(27): sb.rod((1.135,2.76+k*.112,3.05),(1.135,2.76+k*.112,3.96),.007,g['czarny'],8)
    out['Schody dębowe']=sb
    R_={k:(v.data(k),(0,0,0),{}) for k,v in out.items() if v.v}
    for p in PP: n,pv,pr=p.meta; me=p.data(n); me.transform(Matrix.Translation(-Vector(pv))); R_[n]=(me,pv,pr)
    return R_
def build_common(C,n=4):
    """elementy wspólne budynku: ściany międzysegmentowe, filary, rury, numery"""
    g=G; mb=MB(); L=n*W_
    for i in range(n+1):
        x=i*W_; a,b=(x-.112,x+.112)
        if i==0: a=-.22
        if i==n: b=L+.22
        y0,y1=YU,YB
        if i in(0,n):
            # pełna ściana szczytowa
            aa,bb=(a,0.) if i==0 else (L,b); mb.box(aa,YU,2.56,bb,YB,EAVE+.02,g['tynk'],c=.0015); mb.box(aa,0,-.3,bb,YB,2.56,g['tynk'],c=.0015); mb.box(min(x,x+(.112 if i==0 else -.112)),YU+.25,-.3,max(x,x+(.112 if i==0 else -.112)),YB-.25,EAVE-.05,g['tynk'],c=0)
            xs=a-.05 if i==0 else b-.0; mb.box(xs-.0,YU-.02,EAVE+.02,xs+.05 if i==n else a+.0,YB+.02,EAVE+.12,g['blacha'])
            xg=a-.07 if i==0 else b+.07; 
            a_=np.linspace(pi,2*pi,13); pr=[(math.cos(t)*.065,math.sin(t)*.065) for t in a_]
            G_=np.array([[(xg+p[0],y,EAVE+.10+p[1]) for p in pr] for y in np.linspace(YU,YB,3)]); mb.grid(G_,g['blacha']); mb.grid(G_*[1,1,1]+[0,0,.004],g['blacha'],flip=True)
            for s in(1,-1): pass
            mb.box(min(a,b)-.0,YU,EAVE,max(a,b),YB,EAVE+.18,g['blacha'])
        else:
            mb.box(a,YU+.25,-.3,b,YB-.25,EAVE-.05,g['tynk'],c=.0)
        # filar podcienia
        w=.20; pa,pb=x-w,x+w
        if i==0: pa=-.22
        if i==n: pb=L+.22
        mb.box(pa,YU+.02,-.3,pb,.10,2.58,g['grafit'],c=.004)
        # rura spustowa
        for (yy,sg) in((YU-.055,-1),(YB+.055,1)):
            rx=x if 0<i<n else (x-.10 if i==0 else x+.10)
            mb.rod((rx,yy,EAVE-.18),(rx,yy,-.02 if sg>0 else -.02),.04,g['blacha'],16)
            mb.box(rx-.09,yy-.06*1,EAVE-.2,rx+.09,yy+.06,EAVE+.06,g['blacha'])
            for z in(.5,2.3,4.2,5.7): mb.cyl(rx,yy,z,z+.03,.046,g['blacha'],16)
    # cokół
    for i in range(n):
        pass
    o=mb.obj('Ściany międzysegmentowe i rynny',C)
    for i in range(n):
        cu=bpy.data.curves.new('nr','FONT'); cu.body=f'{i+1}'; cu.size=.28; cu.extrude=.008; cu.align_x='CENTER'; cu.align_y='CENTER'
        t=bpy.data.objects.new(f'Numer domu {i+1}',cu); C.objects.link(t); mir=(i>=2); x=i*W_+(ENT[0]-.55 if not mir else 6.5-ENT[0]+.55); t.location=(x,-.012,2.0); t.rotation_euler=(pi/2,0,0); cu.materials.append(g['inox'])
    return o
