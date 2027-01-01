from lib import *
from house import ZG
def _minus(r,e):
    """prostokąt r minus prostokąt e -> lista docinek"""
    x0,x1,y0,y1=r; a0,a1,b0,b1=e
    if x1<=a0 or x0>=a1 or y1<=b0 or y0>=b1: return [r]
    o=[]; 
    if x0<a0: o.append((x0,a0,y0,y1))
    if x1>a1: o.append((a1,x1,y0,y1))
    m0,m1=max(x0,a0),min(x1,a1)
    if y0<b0: o.append((m0,m1,y0,b0))
    if y1>b1: o.append((m0,m1,b1,y1))
    return [q for q in o if q[1]-q[0]>.022 and q[3]-q[2]>.022]
def pavers(name,rects,mat='kostka',z=ZG,rows=(.12,.16,.16,.20),lens=(.14,.20,.24,.30),axis='x',excl=()):
    mb=MB(); rg=random.Random(3)
    for (x0,x1,y0,y1) in rects:
        v=y0 if axis=='x' else x0; vm=y1 if axis=='x' else x1; ua,ub=(x0,x1) if axis=='x' else (y0,y1); k=0
        while v<vm-.01:
            h=min(rows[rg.randrange(len(rows))],vm-v); h=vm-v if vm-v-h<.06 else h; u=ua
            while u<ub-.005:
                w=lens[rg.randrange(len(lens))]; w=ub-u if ub-u-w<.08 else w
                ps=[(u,u+w,v,v+h) if axis=='x' else (v,v+h,u,u+w)]
                for e in excl: ps=[t for q in ps for t in _minus(q,e)]
                for X0,X1,Y0,Y1 in ps:
                    j=.003; b=.007; dz=(rg.random()-.5)*.004; a=[(X0+j,Y0+j),(X1-j,Y0+j),(X1-j,Y1-j),(X0+j,Y1-j)]; i=[(X0+j+b,Y0+j+b),(X1-j-b,Y0+j+b),(X1-j-b,Y1-j-b),(X0+j+b,Y1-j-b)]; o=(rg.random()*2,rg.random()*2)
                    vs=[(*p,z+dz) for p in i]+[(*p,z+dz-.006) for p in a]+[(*p,z-.04) for p in a]
                    mb.mesh(vs,[(0,1,2,3)]+[(4+q,4+(q+1)%4,(q+1)%4,q) for q in range(4)]+[(8+q,8+(q+1)%4,4+(q+1)%4,4+q) for q in range(4)],mat,uvs=[(p[0]+o[0],p[1]+o[1]) for p in vs],smooth=False)
                u+=w
            v+=h
    return mb.obj(name)
def curb(x0,x1,y0,y1,mat='kraweznik',z=ZG,h=.006,L=.5):
    """krawężnik / opaska z pojedynczych elementów"""
    mb=MB(); lx=x1-x0>y1-y0; a,b=(x0,x1) if lx else (y0,y1); n=max(1,round((b-a)/L)); s=(b-a)/n
    for i in range(n):
        u=a+i*s; p=(u+.002,u+s-.002,y0+.002,y1-.002) if lx else (x0+.002,x1-.002,u+.002,u+s-.002)
        mb.box(p[0],p[1],p[2],p[3],z-.06,z+h,mat,off=(RNG.random()*2,RNG.random()*2),skip='b')
    return mb.obj('Obrzeze')
def grass_patch(name,S,dens,seed):
    rg=random.Random(seed); mb=MB(); n=int(S*S*dens); vs=[];fs=[]
    for _ in range(n):
        x,y=rg.uniform(-S/2,S/2),rg.uniform(-S/2,S/2); a=rg.uniform(0,2*pi); h=rg.uniform(.028,.055); w=rg.uniform(.0014,.0026); ln=rg.uniform(.1,.9)*h; dx,dy=math.cos(a),math.sin(a); px,py=-dy*w,dx*w
        i=len(vs); vs+=[(x-px,y-py,-.005),(x+px,y+py,-.005),(x+dx*ln*.3+px*.9,y+dy*ln*.3+py*.9,h*.55),(x+dx*ln*.3-px*.9,y+dy*ln*.3-py*.9,h*.55),(x+dx*ln,y+dy*ln,h)]; fs+=[(i,i+1,i+2,i+3),(i+3,i+2,i+4)]
    mb.mesh(vs,fs,'zdzblo',uvs=[(0,0)]*len(vs)); return mb.obj(name,(0,0,0))
def pebbles(name,S,n,seed):
    rg=random.Random(seed); bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=1); bv=[v.co.copy() for v in bm.verts]; bf=[[v.index for v in f.verts] for f in bm.faces]; bm.free(); mb=MB(); vs=[];fs=[]
    for _ in range(n):
        r=rg.uniform(.008,.017); s=Vector((rg.uniform(.8,1.35),rg.uniform(.75,1.1),rg.uniform(.55,.85)))*r; m=Matrix.Rotation(rg.uniform(0,6.3),3,'Z')@Matrix.Rotation(rg.uniform(-.5,.5),3,'X'); p=Vector((rg.uniform(-S/2,S/2),rg.uniform(-S/2,S/2),rg.uniform(.0,.022))); i=len(vs); sd=rg.random()*50
        for v in bv: k=1+.18*noise.noise(v*1.3+Vector((sd,0,0))); vs.append(p+m@Vector((v.x*s.x*k,v.y*s.y*k,v.z*s.z*k)))
        fs+=[[i+q for q in f] for f in bf]
    mb.mesh(vs,fs,'zwir'); return mb.obj(name,(0,0,0))
def conifer(name,H,RR,n,mat,seed,shape='cone'):
    """tuja / kula bukszpanowa z gałązek"""
    rg=random.Random(seed); vs=[];fs=[]
    for k in range(n):
        if shape=='cone':
            t=rg.random()**1.25; z=.05+t*(H-.08); rad=RR*(1-t)**.62*(1-.25*math.exp(-t*14)); a=rg.uniform(0,2*pi); d=rad*rg.uniform(.72,1.03); c=Vector((d*math.cos(a),d*math.sin(a),z)); out=Vector((math.cos(a),math.sin(a),.9+1.2*t)).normalized()
        else:
            z=rg.uniform(-.55,1); a=rg.uniform(0,2*pi); q=math.sqrt(max(0,1-z*z)); out=Vector((q*math.cos(a),q*math.sin(a),z)); c=out*RR*rg.uniform(.8,1.02)*(1+.05*noise.noise(out*3)); c.z=c.z*H/(2*RR)+H*.42
        side=out.cross(Vector((rg.uniform(-1,1),rg.uniform(-1,1),rg.uniform(-.3,.3)))).normalized(); L=rg.uniform(.05,.10)*(1 if shape=='cone' else .55); nn=5
        for j in range(nn):
            s=-1 if j%2 else 1; b=c+out*L*(j/nn-.3); e=b+out*L*.42+side*s*L*.42*(1-.5*j/nn) if j<nn-1 else b+out*L*.5; w=(e-b).cross(out.cross(side)).normalized()*.0045*(1 if shape=='cone' else 1.3); i=len(vs); m=(b+e)/2; vs+=[b,m+w,e,m-w]; fs.append((i,i+1,i+2,i+3))
    mb=MB(); mb.mesh(vs,fs,mat,uvs=[(0,0)]*len(vs)); 
    if shape=='cone': mb.mesh([Vector((RR*.62*math.cos(a)*(1-t)**.62,RR*.62*math.sin(a)*(1-t)**.62,.08+t*(H-.35))) for t in (0,.3,.6,.85,1) for a in [2*pi*i/10 for i in range(10)]],[(r*10+i,r*10+(i+1)%10,(r+1)*10+(i+1)%10,(r+1)*10+i) for r in range(4) for i in range(10)],'rdzen')
    else:
        vv=[];ff=[]
        for k in range(9):
            for i in range(14): t=pi*k/8; a=2*pi*i/14; vv.append(Vector((RR*.8*math.sin(t)*math.cos(a),RR*.8*math.sin(t)*math.sin(a),-math.cos(t)*H*.4+H*.42)))
        mb.mesh(vv,[(k*14+i,k*14+(i+1)%14,(k+1)*14+(i+1)%14,(k+1)*14+i) for k in range(8) for i in range(14)],'rdzen')
    return mb.obj(name,(0,0,0))
def tree(name,H,RC,clumps,per,ls,mat,seed,trunk=.16):
    """drzewo liściaste: pień, konary i kępy liści"""
    rg=random.Random(seed); mb=MB(); vs=[];fs=[]; zc=H*.62; hz=H*.40
    def limb(a,b,r0,r1,n=7):
        a,b=Vector(a),Vector(b); t=(b-a).normalized(); s=t.cross(Vector((.3,.9,.1))).normalized(); c=t.cross(s); v=[a+(s*math.cos(2*pi*i/n)+c*math.sin(2*pi*i/n))*r0 for i in range(n)]+[b+(s*math.cos(2*pi*i/n)+c*math.sin(2*pi*i/n))*r1 for i in range(n)]; mb.mesh(v,[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)],'kora')
    top=Vector((rg.uniform(-.2,.2),rg.uniform(-.2,.2),H*.45)); limb((0,0,-.2),top,trunk,trunk*.7); limb(top,(top.x*1.5,top.y*1.4,H*.8),trunk*.7,trunk*.2)
    for k in range(clumps):
        d=Vector((rg.gauss(0,1),rg.gauss(0,1),rg.gauss(0,.9))).normalized(); q=rg.uniform(.45,1)**.6; c=Vector((d.x*RC*q,d.y*RC*q,zc+d.z*hz*q*(1 if d.z>0 else .75))); c*=1+.08*noise.noise(d*2+Vector((seed,0,0))); R0=RC*rg.uniform(.20,.34)
        if k%3==0: limb(Vector((top.x,top.y,H*rg.uniform(.36,.6))),c,trunk*.28,trunk*.05,5)
        for _ in range(per):
            e=Vector((rg.gauss(0,1),rg.gauss(0,1),rg.gauss(0,1))).normalized(); p=c+Vector((e.x,e.y,e.z*.75))*R0*rg.uniform(.5,1.05); n=(e+Vector((rg.uniform(-1,1),rg.uniform(-1,1),rg.uniform(0,1.3)))).normalized(); u=n.cross(Vector((rg.uniform(-1,1),rg.uniform(-1,1),rg.uniform(-1,1)))).normalized(); w=n.cross(u); l=ls*rg.uniform(.7,1.2); i=len(vs); vs+=[p-u*l*.5,p+w*l*.28,p+u*l*.5,p-w*l*.28]; fs.append((i,i+1,i+2,i+3))
    mb.mesh(vs,fs,mat,uvs=[(0,0)]*len(vs)); return mb.obj(name,(0,0,0))
def grassy(name,H,n,seed):
    rg=random.Random(seed); vs=[];fs=[]
    for _ in range(n):
        a=rg.uniform(0,6.28); h=H*rg.uniform(.6,1); l=h*rg.uniform(.25,.8); w=.0028; d=Vector((math.cos(a),math.sin(a),0)); s=Vector((-d.y,d.x,0))*w; b=d*rg.uniform(0,.05); i=len(vs)
        for t in (0,.35,.7,1): p=b+d*l*t*t+Vector((0,0,h*(t-.28*t*t*t))); k=1-.85*t; vs+=[p-s*k,p+s*k]
        fs+=[(i+2*q,i+2*q+1,i+2*q+3,i+2*q+2) for q in range(3)]
    mb=MB(); mb.mesh(vs,fs,'trawa_ozd',uvs=[(0,0)]*len(vs)); return mb.obj(name,(0,0,0))
PLOT=(-13.0,17.0,-12.5,17.5)
def build():
    X0,X1,Y0,Y1=PLOT
    use('10_Podjazd_taras')
    bed2=(-2.6,-1.0,-9.0,-3.5)
    # podjazd
    for i,r in enumerate([(-11.1,.1,Y0+.05,5.1),(.1,8.95,-1.15,.1),(7.45,8.95,.1,.8),(-10.7,-2.05,5.0,14.68),(-2.8,8.5,0,13.05),(.02,8.98,-2.24,-2.1),(.02,.3,-12.4,0),(8.84,8.98,-2.2,-1.0)]): box('Podsypka',*r,ZG-.12,ZG-.014-.0015*i,'podsypka',bev=0)
    pavers('Podjazd_kostka',[(-11.0,0.0,Y0+.05,5.0)],excl=[(bed2[0]-.22,bed2[1]+.22,bed2[2]-.2,bed2[3]+.2),(-2.75,.1,.42,5.1)])
    pavers('Podest_wejscie',[(-2.42,0,.55,5.6)],z=-.16); box('Stopien',-2.58,0.0,.42,.60,ZG-.05,-.155,'kraweznik_ciemny',bev=.008); box('Stopien',-2.58,-2.40,.60,5.0,ZG-.05,-.155,'kraweznik_ciemny',bev=.008); box('Stopien_2',-2.4,0,4.55,5.65,-.2,-.03,'gres_ciemny',bev=.006)
    curb(-2.75,-2.58,.42,5.0); curb(0.0,.16,Y0+.05,-.02); curb(.16,.26,Y0+.05,-2.25,'kraweznik_ciemny'); curb(-11.16,-11.0,Y0+.05,5.0)
    x0,x1,y0,y1=bed2
    for c in ((x0-.22,x1+.22,y1,y1+.2),(x0-.22,x1+.22,y0-.2,y0),(x0-.22,x0,y0,y1),(x1,x1+.22,y0,y1)): curb(*c)
    # opaska wokół domu i rabata frontowa
    pavers('Opaska_front',[(.16,8.86,-1.0,0),(7.52,8.86,0,.74)]); curb(.16,9.0,-1.14,-1.0); curb(.26,9.0,-2.25,-2.11); curb(8.86,9.0,-2.11,-1.14); curb(8.86,9.0,-1.0,.74); pavers('Opaska_lewa',[(-10.6,-10.0,5.0,14.6)],axis='y'); pavers('Opaska_tyl',[(-10.6,-2.8,14.0,14.6),(-2.8,-2.2,12.5,14.6),(-2.2,4.5,12.5,13.1)]); curb(-10.72,-10.6,5.0,14.72,'kraweznik_ciemny'); curb(-10.6,-2.1,14.6,14.72,'kraweznik_ciemny')
    # taras: płyty 80x80 na podniesionym cokole
    mb=MB(); T=.8; g=.004
    def slab(x0,x1,y0,y1,z=-.03):
        nx=max(1,round((x1-x0)/T)); ny=max(1,round((y1-y0)/T)); a=(x1-x0)/nx; b=(y1-y0)/ny
        for i in range(nx):
            for j in range(ny): mb.box(x0+i*a+g/2,x0+(i+1)*a-g/2,y0+j*b+g/2,y0+(j+1)*b-g/2,z-.03,z,'taras',off=(RNG.random()*3,RNG.random()*3),skip='b')
    slab(7.5,14.4,.9,4.0); slab(8.5,14.4,4.0,7.0); slab(12.7,14.4,7.0,9.4); slab(4.6,12.7,12.5,15.3); slab(4.6,12.7,12.0,12.5) if False else None; mb.obj('Taras_plyty'); box('Taras_podbudowa',7.5,14.4,.9,7.0,ZG-.1,-.062,'beton',bev=0); box('Taras_podbudowa',12.7,14.4,7.0,9.4,ZG-.1,-.062,'beton',bev=0); box('Taras_podbudowa',4.6,12.7,12.02,15.3,ZG-.1,-.062,'beton',bev=0)
    mb=MB(); slab(8.52,12.7,12.0,12.5); mb.obj('Taras_plyty_2')
    def edge(x0,x1,y0,y1):
        mb=MB(); lx=x1-x0>y1-y0; a,b=(x0,x1) if lx else (y0,y1); n=round((b-a)/.2); s=(b-a)/n
        for i in range(n):
            u=a+i*s+.0015; v=u+s-.003; mb.box(*((u,v,y0,y1) if lx else (x0,x1,u,v)),ZG-.05,-.025,'kraweznik_ciemny',off=(RNG.random(),RNG.random()))
        mb.obj('Palisada')
    edge(7.5,14.55,.75,.9); edge(14.4,14.55,.9,9.4); edge(12.7,14.55,9.4,9.55); edge(7.35,7.5,.75,.9); edge(4.45,4.6,12.5,15.45); edge(4.6,12.85,15.3,15.45); edge(12.7,12.85,12.0,15.3)
    for x in (9.45,13.4): box('Slup',x,x+.4,1.8,2.2,-.06,2.97,'tynk',bev=.006); box('Cokol_slupa',x-.006,x+.406,1.794,2.206,-.06,.10,'cokol',bev=.003)
    use('11_Trawnik')
    G=MB(); S_=.0
    for r in ((X0-.0,X1,Y0,Y1),): G.poly([(r[0],r[2],ZG-.03),(r[1],r[2],ZG-.03),(r[1],r[3],ZG-.03),(r[0],r[3],ZG-.03)],'trawnik')
    G.obj('Grunt')
    F=MB(); F.poly([(-400,-400,ZG-.06),(400,-400,ZG-.06),(400,400,ZG-.06),(-400,400,ZG-.06)],'pole'); F.obj('Pole')
    hard=[(7.4,9.0,-.1,.8),(-11.16,.26,Y0-.1,5.0),(.16,9.0,-2.25,0),(-10.72,-2.1,5.0,14.72),(-2.8,8.5,0,13.1),(7.35,14.55,.75,9.55),(4.45,12.85,11.9,15.45),(8,12.8,6.9,12.6)]
    hedge=[(X0,X0+.9,Y0+.3,Y1),(X1-.9,X1,Y0+.3,Y1),(X0,X1,Y1-.9,Y1)]
    bad=hard+hedge
    p1=[grass_patch(f'Trawa_1m_{i}',1.0,6500,i) for i in range(4)]; p2=[grass_patch(f'Trawa_025_{i}',.25,7500,20+i) for i in range(4)]
    hit=lambda a,b,c,d:any(a<r[1]-1e-3 and b>r[0]+1e-3 and c<r[3]-1e-3 and d>r[2]+1e-3 for r in bad)
    cnt=[0,0]
    for i in range(int(X1-X0)):
        for j in range(int(Y1-Y0)):
            x,y=X0+i,Y0+j
            if not hit(x,x+1,y,y+1): copy(p1[RNG.randrange(4)],(x+.5,y+.5,ZG-.03),RNG.randrange(4)*pi/2,'Trawa'); cnt[0]+=1
            else:
                for a in range(4):
                    for b in range(4):
                        u,v=x+a*.25,y+b*.25
                        if hit(u,u+.25,v,v+.25):   # dosuń łatę trawy do krawędzi nawierzchni
                            for _ in range(3):
                                for r in bad:
                                    if u<r[1]-1e-3 and u+.25>r[0]+1e-3 and v<r[3]-1e-3 and v+.25>r[2]+1e-3:
                                        e=min(((r[1]-u,0),(r[0]-.25-u,0),(0,r[3]-v),(0,r[2]-.25-v)),key=lambda q:abs(q[0])+abs(q[1])); u+=e[0]; v+=e[1]
                            if abs(u-x-a*.25)+abs(v-y-b*.25)>.26 or not(X0<=u<=X1-.25 and Y0<=v<=Y1-.25): continue
                        if not hit(u+.005,u+.245,v+.005,v+.245): copy(p2[RNG.randrange(4)],(u+.125,v+.125,ZG-.03),RNG.randrange(4)*pi/2,'Trawa'); cnt[1]+=1
    print('trawa',cnt)
    for o in p1+p2: bpy.data.objects.remove(o)
    use('12_Rabaty_rosliny')
    pb=[pebbles(f'Zwir_{i}',.5,1150,i) for i in range(3)]
    def gravel(x0,x1,y0,y1,z=ZG-.035):
        box('Ziemia',x0,x1,y0,y1,z-.05,z,'zwir',bev=0); nx=max(1,round((x1-x0)/.5)); ny=max(1,round((y1-y0)/.5))
        for i in range(nx):
            for j in range(ny): o=copy(pb[RNG.randrange(3)],(x0+(i+.5)*(x1-x0)/nx,y0+(j+.5)*(y1-y0)/ny,z),RNG.randrange(4)*pi/2,'Zwir'); o.scale=((x1-x0)/nx/.5,(y1-y0)/ny/.5,1)
    gravel(.26,8.86,-2.11,-1.14); gravel(*bed2)
    hs=[(X0,X0+.9,Y0+.3,Y1),(X1-.9,X1,Y0+.3,Y1),(X0+.9,X1-.9,Y1-.9,Y1)]
    for h in hs: box('Kora_zywoplot',*h,ZG-.06,ZG-.015,'ziemia',bev=0)
    for o in pb: bpy.data.objects.remove(o)
    tu=[conifer(f'Tuja_{i}',1.75+.12*i,.37,4200,'tuja',i) for i in range(4)]; ku=[conifer(f'Kula_{i}',.46,.25,5200,m,40+i,'ball') for i,m in enumerate(('bukszpan','berberys'))]; gt=[grassy(f'Trawa_ozdobna_{i}',.75,420,i) for i in range(2)]
    def row(x0,y0,x1,y1,step=.58):
        n=int(math.hypot(x1-x0,y1-y0)/step)
        for i in range(n+1):
            t=i/n; o=copy(tu[RNG.randrange(4)],(x0+(x1-x0)*t+RNG.uniform(-.05,.05),y0+(y1-y0)*t+RNG.uniform(-.05,.05),ZG-.03),RNG.uniform(0,6.28),'Tuja'); s=RNG.uniform(.88,1.12); o.scale=(s,s,s*RNG.uniform(.92,1.1))
    row(X0+.5,Y0+.7,X0+.5,Y1-.5); row(X1-.5,Y0+.7,X1-.5,Y1-.5); row(X0+1.1,Y1-.5,X1-1.1,Y1-.5)
    def put(o,x,y,s=1): c=copy(o,(x,y,ZG-.03),RNG.uniform(0,6.28)); c.scale=(s,)*3; return c
    for x,k,s in ((.95,0,1.0),(2.9,1,.85),(5.9,1,.95),(7.9,0,1.05),(4.9,0,.8)): put(ku[k],x,-1.6,s)
    for x,s in ((1.9,.55),(4.3,.7),(6.9,.6)): put(gt[0],x,-1.55,s)
    place('pine_sapling_small',(4.0,-1.6,ZG),20,.75,part='pine_sapling_small_a',join=False); place('pine_sapling_small',(-1.75,-4.7,ZG),70,.95,part='pine_sapling_small_b',join=False); put(ku[0],-1.6,-6.1,1.1); put(ku[1],-2.15,-7.2,.9); put(ku[0],-1.4,-8.2,.85); put(gt[1],-2.2,-5.6,.8); put(gt[1],-1.5,-7.3,.7)
    for p in ((1.55,-1.62,.13),(6.45,-1.62,.15),(-2.1,-6.5,.14)): sphere('Kula_ogrodowa',p[2],(p[0],p[1],ZG+p[2]-.02),'kula')
    for o in tu+ku+gt: bpy.data.objects.remove(o)
    # drzewa i krzewy w ogrodzie
    sp=lambda part,x,y,s,r: place('searsia_lucida',(x,y,ZG-.03),r,s,part=part,join=False)
    ps=sorted(asset('searsia_lucida',False),key=lambda k:-asset('searsia_lucida',False)[k]['dim'][2]); print(ps,[list(map(lambda q:round(q,2),asset('searsia_lucida',False)[k]['dim'])) for k in ps])
    sp(ps[1],14.9,12.5,1.35,100); sp(ps[2],-11.5,15.6,1.2,210); sp(ps[0],1.0,15.7,1.1,300); sp(ps[1],-12.0,9.5,.9,40)
    fp=sorted(asset('fir_sapling',False)); place('fir_sapling',(12.6,-8.6,ZG),30,2.1,part=fp[0],join=False); place('fir_sapling',(14.8,-10.3,ZG),130,1.6,part=fp[1],join=False); place('fir_sapling',(15.2,7.0,ZG),200,1.5,part=fp[0],join=False)
    # dalsze otoczenie
    use('13_Otoczenie')
    rg=random.Random(11); tr=[tree(f'Drzewo_{i}',(9,11,8)[i],(2.9,3.3,3.0)[i],90,150,.24,('lisc_a','lisc_b','lisc_a')[i],i) for i in range(3)]
    for i in range(190):
        a=rg.uniform(0,2*pi); cl=noise.noise(Vector((math.cos(a)*2.3,math.sin(a)*2.3,1))); d=rg.uniform(75,105)+35*cl; x,y=2+d*math.cos(a)*1.25,2+d*math.sin(a); o=copy(tr[rg.randrange(3)],(x,y,ZG-.3),rg.uniform(0,6.28),'Drzewo_tlo'); s=rg.uniform(.75,1.35); o.scale=(s*1.1,s*1.1,s)
    for o in tr: bpy.data.objects.remove(o)
    use('12_Rabaty_rosliny'); o=tree('Drzewo_ogrod',4.6,1.45,80,260,.085,'lisc_b',7,.055); o.location=(13.3,-5.6,ZG-.03); o=tree('Drzewo_ogrod_2',4.0,1.25,70,240,.08,'lisc_a',9,.05); o.location=(-11.3,15.3,ZG-.03); use('13_Otoczenie')
    for i in range(30):
        a=rg.uniform(.10,.90)*pi; d=rg.uniform(70,130); k=rg.random(); x,y=2+d*math.cos(a)*1.5,d*math.sin(a)
        if k<.6: place('searsia_lucida',(x,y,ZG-.3),rg.uniform(0,360),rg.uniform(3.0,5.2),part=ps[rg.randrange(3)],join=False,label='Drzewo_tlo')
        else: place('fir_sapling',(x,y,ZG-.3),rg.uniform(0,360),rg.uniform(6,10),part=fp[rg.randrange(len(fp))],join=False,label='Swierk_tlo')
    box('Chodnik_ulica',-60,60,Y0-2.0,Y0-.35,ZG-.12,ZG-.03,'beton',bev=.01); box('Kraweznik_ulica',-60,60,Y0-2.15,Y0-2.0,ZG-.2,ZG-.02,'kraweznik',bev=.01); box('Jezdnia',-60,60,Y0-7.6,Y0-2.15,ZG-.25,ZG-.045,'asfalt',bev=0); pavers('Zjazd',[(-9.4,-3.0,Y0-2.0,Y0+.05)],z=ZG-.01)
    # ogrodzenie
    use('14_Ogrodzenie')
    def panel(x0,x1,y,z0=ZG+.06,h=1.42,n=9,post=True,t=.02):
        with Group('Przeslo') as g:
            s=h/n
            for i in range(n): box('Lamela',x0+.0,x1-.0,y-t/2,y+t/2,z0+i*s+.008,z0+(i+1)*s-.012,'grafit',bev=.003)
            for x in ((x0+.02),(x1-.02)): box('Ramiak',x-.02,x+.02,y+t/2,y+t/2+.03,z0,z0+h,'grafit')
        return g.at(0,0,0)
    def post(x,y,h=1.55,s=.08,m='grafit'): box('Slupek',x-s/2,x+s/2,y-s/2,y+s/2,ZG-.1,ZG+h,m,bev=.004); box('Daszek',x-s/2-.005,x+s/2+.005,y-s/2-.005,y+s/2+.005,ZG+h,ZG+h+.012,m)
    y=Y0
    def run(a,b,n):
        s=(b-a)/n
        for i in range(n+1): post(a+i*s,y)
        for i in range(n): panel(a+i*s+.045,a+(i+1)*s-.045,y)
        box('Podmurowka',a,b,y-.1,y+.1,ZG-.3,ZG+.035,'beton',bev=.008)
    run(X0,-9.55,2); run(.45,X1,7)
    # brama przesuwna + furtka + słupek z domofonem
    post(-9.3,y,1.62,.14); post(-3.35,y,1.62,.14); gm=panel(-9.2,-3.45,y+.13,n=9); box('Rolka_brama',-9.2,-3.45,y+.10,y+.16,ZG+.01,ZG+.055,'grafit'); box('Naped_bramy',-3.2,-2.95,y+.25,y+.6,ZG-.03,ZG+.33,'grafit_mat',bev=.02)
    box('Slup_murowany',-3.2,-1.5,y-.18,y+.18,ZG-.2,ZG+1.62,'tynk',bev=.006); box('Czapa',-3.25,-1.45,y-.23,y+.23,ZG+1.62,ZG+1.68,'grafit_mat',bev=.006); box('Skrzynka_listy',-3.0,-2.6,y-.195,y-.17,ZG+.95,ZG+1.25,'grafit',bev=.004); box('Szczelina',-2.96,-2.64,y-.199,y-.19,ZG+1.17,ZG+1.195,'czarny'); box('Wideodomofon',-1.85,-1.73,y-.2,y-.17,ZG+1.2,ZG+1.45,'czarny_polysk',bev=.006); box('Obiektyw',-1.81,-1.77,y-.203,y-.198,ZG+1.38,ZG+1.42,'szklo_przydymione',bev=.001)
    for z in (.18,.0): pass
    post(-1.38,y,1.58,.08); post(.35,y,1.58,.08); panel(-1.32,.28,y); tube('Klamka_furtka',[(.16,y-.01,ZG+1.02),(.16,y-.06,ZG+1.02),(.03,y-.06,ZG+1.02)],.01,'stal')
    fx=bpy.data.curves.new('Numer','FONT'); fx.body='25'; fx.size=.34; fx.extrude=.008; fx.materials.append(M['czarny']); o=bpy.data.objects.new('Numer_domu',fx); o.location=(-2.42,y-.19,ZG+1.13); o.rotation_euler=(pi/2,0,0); link(o)
    # siatka panelowa 3D po bokach i z tyłu
    mb=MB(); W=2.5; H=1.53; th=.0025
    def wire(a,b):
        a,b=Vector(a),Vector(b); d=(b-a).normalized(); s=d.cross(Vector((0,0,1)) if abs(d.z)<.9 else Vector((1,0,0))).normalized()*th; u=d.cross(s).normalized()*th; q=[a+s+u,a-s+u,a-s-u,a+s-u,b+s+u,b-s+u,b-s-u,b+s-u]; mb.mesh(q,[(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'grafit',uvs=[(0,0)]*8,smooth=False)
    for i in range(51): wire((i*.05,0,0),(i*.05,0,H))
    for k in range(8):
        z=.0+k*H/7.; off=.02 if k in (1,3,5) else 0; wire((0,-.004+off*0,z),(W,-.004,z))
    pan=mb.obj('Panel_3D',(0,0,0))
    def mesh_run(x,y,dx,dy,n):
        for i in range(n):
            a=(x+dx*2.5*i,y+dy*2.5*i); copy(pan,(a[0],a[1],ZG+.05),math.atan2(dy,dx),'Panel_3D'); post(a[0],a[1],1.66,.05)
        post(x+dx*2.5*n,y+dy*2.5*n,1.66,.05)
    mesh_run(X0,Y0,0,1,12); mesh_run(X1,Y0,0,1,12); mesh_run(X0,Y1,1,0,12); bpy.data.objects.remove(pan)
    for r in ((X0-.03,X0+.03,Y0,Y1),(X1-.03,X1+.03,Y0,Y1),(X0,X1,Y1-.03,Y1+.03)): box('Podmurowka',*r,ZG-.2,ZG+.05,'beton',bev=.005)
    # oświetlenie elewacji i detale
    use('15_Oswietlenie_zewn')
    def kinkiet(x,y,z,nx=0,ny=-1):
        box('Kinkiet',x-.045+nx*.05,x+.045+nx*.05,y-.045+ny*.05,y+.045+ny*.05,z,z+.26,'grafit',bev=.004); box('LED_kinkiet',x-.03+nx*.05,x+.03+nx*.05,y-.03+ny*.05,y+.03+ny*.05,z-.001,z+.0,'led',bev=0); box('LED_kinkiet',x-.03+nx*.05,x+.03+nx*.05,y-.03+ny*.05,y+.03+ny*.05,z+.26,z+.261,'led',bev=0)
    for p in ((-9.25,5.0),(-2.85,5.0)): kinkiet(p[0],p[1],1.35)
    kinkiet(9.0,7.0,1.7) ; kinkiet(4.75,12.5,1.8,0,1); kinkiet(13.6,2.2,1.9,0,1)
    with Group('Naswietlacz') as g: box('Korpus',-.11,.11,-.10,-.04,-.08,.08,'grafit',bev=.01); box('Szybka',-.095,.095,-.104,-.099,-.065,.065,'led_zimny',bev=0); box('Uchwyt',-.02,.02,-.05,0,-.03,.03,'grafit')
    g.at(-6.1,5.0,2.5); g.e.rotation_euler[0]=.35
    for x in (-1.6,-.6): cyl('Oczko_wejscie',.045,2.772,2.782,x,4.9,'led')
    for x in (10.3,11.6,12.9):
        for yy in (3.0,5.4): cyl('Oczko_taras',.045,2.952,2.962,x,yy,'led')
    for p in ((.6,-2.6),(4.5,-2.6),(8.7,-2.6),(.6,-7.0),(-11.4,-2),(-11.4,2.5)): cyl('Slupek_LED',.035,ZG-.03,ZG+.42,p[0],p[1],'grafit'); cyl('Slupek_LED_klosz',.032,ZG+.42,ZG+.47,p[0],p[1],'kula'); cyl('Slupek_LED_czapka',.036,ZG+.47,ZG+.485,p[0],p[1],'grafit')
    # jednostka zewnętrzna pompy ciepła
    with Group('Pompa_ciepla') as g:
        box('Obudowa',-.55,.55,-.2,.2,.12,1.12,'bialy_mat',bev=.02); cyl('Kratka',.36,0,.012,0,0,'grafit_mat'); o=CUR[0].objects[-1]; o.rotation_euler=(pi/2,0,0); o.location=(-.12,-.2,.62)
        for i in range(7): tube('Kratka_ring',[(-.12+(.05+i*.05)*math.cos(a),-.216,.62+(.05+i*.05)*math.sin(a)) for a in [2*pi*q/40 for q in range(40)]],.003,'plastik_szary',6,closed=True)
        for x in (-.4,.4): box('Stopa',x-.05,x+.05,-.22,.22,0,.12,'beton')
    g.at(-10.35,11.3,ZG,90)
    # wyposażenie tarasu
    use('16_Taras_meble')
    place('outdoor_table_chair_set_01',(13.55,5.6,-.03),35)
    with Group('Sofa_ogrodowa') as g:
        box('Podstawa',0,2.3,0,.85,.10,.24,'grafit_mat',bev=.01); box('Oparcie',0,2.3,.77,.85,.24,.62,'grafit_mat',bev=.01); box('Bok',0,.08,0,.77,.24,.52,'grafit_mat',bev=.01); box('Bok',2.22,2.3,0,.77,.24,.52,'grafit_mat',bev=.01)
        for x in (.1,2.2):
            for yy in (.1,.75): cyl('Noga',.02,0,.1,x,yy,'grafit')
        for i in range(3): soft('Siedzisko',.70,.70,.15,(.44+i*.71,.38,.32),'len_szary',puff=.02,seed=i); soft('Oparcie_pod',.68,.16,.42,(.44+i*.71,.68,.60),'len_szary',puff=.03,rot=(-.18,0,0),seed=i+4)
        pillow('Poduszka',.45,.45,.16,(.35,.50,.62),'len_rdza',(1.15,0,.25),1); pillow('Poduszka',.45,.45,.16,(1.95,.50,.62),'len_bialy',(1.15,0,-.2),2)
    g.at(9.75,5.85,-.03)
    with Group('Stolik_ogrodowy') as g:
        box('Blat',-.55,.55,-.32,.32,.34,.37,'dab',grain=0,bev=.005)
        for x in (-.5,.5):
            for yy in (-.27,.27): box('Noga',x-.015,x+.015,yy-.015,yy+.015,0,.34,'grafit')
    g.at(10.9,4.75,-.03)
    def donica(x,y,z,s,h,pl,part,sc,rot=0):
        prism('Donica',rrect(0,0,s,s,.03),0,h,'donica',loc=(x,y,z),bev=.01); box('Ziemia',x-s/2+.03,x+s/2-.03,y-s/2+.03,y+s/2-.03,z+h-.02,z+h+.002,'ziemia',bev=0); place(pl,(x,y,z+h-.01),rot,sc,part=part,join=False)
    donica(9.2,1.25,-.03,.42,.5,'pine_sapling_small','pine_sapling_small_c',.9); donica(14.0,8.7,-.03,.45,.5,'pine_sapling_small','pine_sapling_small_a',.9,50); donica(-.32,5.2,-.03,.34,.55,'pine_sapling_small','pine_sapling_small_c',.62,120); donica(4.95,14.8,-.03,.45,.5,'pine_sapling_small','pine_sapling_small_b',.9,10)
    place('garden_hose_wall_mounted_01',(-10.12,13.0,.35),-90)
    place('football',(3.2,-6.3,ZG),40,1,part='football_inflated',join=False)
