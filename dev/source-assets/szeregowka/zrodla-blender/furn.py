from house import *
import house
CL={}
def cloth(name):
    if not CL:
        with bpy.data.libraries.load(W+'/cloth.blend') as (a,b): b.meshes=list(a.meshes)
        for m in b.meshes: CL[m.name.split('.')[0]]=m; m.materials.clear(); m.materials.append(None); m.use_fake_user=False
    return CL[name]
class Room:
    """kontekst: kolekcja + rodzic (segment)"""
    def __init__(s,C,P): s.C=C; s.P=P
    def grp(s,name,loc=(0,0,0),rot=0,scale=1):
        e=bpy.data.objects.new(name,None); e.empty_display_size=.2; s.C.objects.link(e); e.parent=s.P; e.location=loc; e.rotation_euler=(0,0,rot); e.scale=(scale,)*3; return Room(s.C,e)
    def add(s,mb,name,**k): return mb.obj(name,s.C,s.P,**k)
    def part(s,name,pivot,typ,**pr): return part(name,pivot,typ,**pr)
    def done(s,p): return p.emit(s.C,s.P)
    def soft(s,mesh,mat,loc=(0,0,0),rot=(0,0,0),scale=1,name=None):
        o=bpy.data.objects.new(name or mesh,cloth(mesh)); s.C.objects.link(o); o.parent=s.P; o.location=loc; o.rotation_euler=rot; o.scale=scale if hasattr(scale,'__len__') else (scale,)*3
        o.material_slots[0].link='OBJECT'; o.material_slots[0].material=mat; return o
    def put(s,a,loc=(0,0,0),rot=0,sc=1,part=None,center=False,name=None,rx=0,ry=0,pr=None):
        o=put(a,s.C,loc,rot,sc,s.P,part,name,center,rx,ry)
        if pr:
            for q in o: apply_props(q,pr)
        return o
    def light(s,kind,name,loc,e,**k): return light(kind,name,s.C,loc,e,parent=s.P,**k)
def sup(rx,ry,n,N=48,ryb=None):
    t=np.linspace(0,2*pi,N,endpoint=False); c,s=np.cos(t),np.sin(t); r=np.where(s<0,ry,ryb if ryb else ry)
    return np.c_[rx*np.sign(c)*abs(c)**(2/n),r*np.sign(s)*abs(s)**(2/n)]
def loft(mb,secs,mat,N=56,cap0=True,cap1=True,X=None):
    """sekcje: (cx,cy,z,rx,ry,n[,ry_tył])"""
    P=[]
    for q in secs: cx,cy,z,rx,ry,n=q[:6]; p=sup(rx,ry,n,N,q[6] if len(q)>6 else None); P.append(np.c_[p[:,0]+cx,p[:,1]+cy,np.full(N,z)])
    P=np.array(P); P=np.concatenate([P,P[:,:1]],1); mb.grid(P,mat,X=X,flip=True)
    for i,f in((0,1),(-1,0)):
        if (cap0 if i==0 else cap1): q=P[i][:-1]; mb.raw(q[::-1] if f else q,np.arange(N),[N],np.zeros((N,2)),mat,True,None,X)
# ------------------------------------------------ materiały stylów
def fab(kind,color,name=None):
    t={'len':('rough_linen',dict(scale=2,bump=.9,contrast=1.1)),'welur':('velour_velvet',dict(bump=.6,sheen=.7,contrast=.8)),'boucle':('curly_teddy_natural',dict(bump=1.4,sheen=.4,contrast=.8)),'welna':('poly_wool_herringbone',dict(bump=1,sheen=.3)),'dywan':('dirty_carpet',dict(bump=1.5,sheen=.4,contrast=.7)),'bawelna':('waffle_pique_cotton',dict(bump=.5,contrast=.6)),'frotte':('terry_cloth',dict(bump=1.3,sheen=.3,contrast=.8)),'skora':('fabric_leather_01',dict(bump=.7,contrast=1.1,rough=.75))}[kind]
    return pbr(name or f'Tkanina {kind} {color}',t[0],tint=color,mono=True,**t[1])
def fab_tr(color):  # zasłony
    return pbr(f'Zasłona {color}','rough_linen',tint=color,mono=True,scale=2,translucent=.22,bump=.5)
def front(color,r=.38): return plain(f'Front mat {color}',color,r,bump=.02,bscale=600,rvar=.05)
STY=[
 dict(n='skandynawski',sofa=('len','#c9beac'),pill=('#7f8f7d','#e9e1d3','#b98a63'),thr='#8d9a86',rug='#d9d0c1',kf='#cfc5b6',kw='dab',top=('marble','#f1eee8','#9a958c'),floor='dab_podl',cur='#d9d0c0',bed=('len','#b9ad9c'),duv='#f0ece4',bth='#73816f',acc='#7f8f7d',met='czarny',wall='#dcd6ca',art=('gory','luki','liscie'),chair='#8a9784'),
 dict(n='loft',sofa=('welna','#6a6d70'),pill=('#a9683c','#d8d2c8','#3a3d40'),thr='#a9683c',rug='#8f8a83',kf='#2f3234',kw='orzech',top=('beton','#9b9893',''),floor='dab_podl',cur='#8d8a86',bed=('skora','#8a5a38'),duv='#dcd8d1',bth='#3a3d40',acc='#a9683c',met='czarny',wall='#8b8782',art=('kola','abstrakcja','linie'),chair='#9a6038'),
 dict(n='japandi',sofa=('boucle','#e6ddcd'),pill=('#b5694a','#d9c7ac','#6f6a5e'),thr='#b5694a',rug='#cdbfa9',kf='#4c5a50',kw='dab',top=('marble','#ece7dd','#a58f74'),floor='jodelka',cur='#e0d5c2',bed=('len','#a39a88'),duv='#efe7da',bth='#9a8b78',acc='#b5694a',met='mosiadz',wall='#cfc3b0',art=('luki','linie','kola'),chair='#d8cbb5'),
 dict(n='elegancki',sofa=('welur','#2f4258'),pill=('#c8a45c','#e6e0d6','#6d8296'),thr='#c8a45c',rug='#c3c1bd',kf='#eceae5',kw='orzech',top=('marble','#f4f3f1','#7d7f83'),floor='jodelka',cur='#4b5b6d',bed=('welur','#53657a'),duv='#f3f1ed',bth='#3e5166',acc='#c8a45c',met='mosiadz',wall='#c9ced2',art=('abstrakcja','gory','luki'),chair='#3f566f'),
]
def smats():
    g=house.G
    g['orzech']=pbr('Orzech','rosewood_veneer_02',tint='#6b452b',mono=True,contrast=1.7,rough=1.0,rough_add=.05)
    g['mosiadz']=plain('Mosiądz szczotkowany','#b98f4e',.28,metal=1,rvar=.07)
    g['cer']=plain('Ceramika biała','#f4f3ef',.08,coat=.6)
    g['cerm']=plain('Ceramika mat piaskowa','#c9b89f',.6,bump=.25,bscale=60)
    g['cerc']=plain('Ceramika mat antracyt','#35363a',.55,bump=.2,bscale=60)
    g['czszk']=plain('Szkło czarne','#08090a',.04,coat=1)
    g['ekran']=plain('Ekran TV','#050607',.12,coat=.5)
    g['lustro']=plain('Lustro','#f2f4f3',.0,metal=1)
    g['szk']=plain('Szkło lane','#ffffff',.0,trans=1,ior=1.45)
    g['papier']=plain('Papier','#efe9dc',.8)
    g['klosz']=pbr('Abażur lniany','rough_linen',tint='#f0e4cf',mono=True,translucent=.5,bump=.5)
    g['zar']=emission('Żarówka ciepła',(1,.70,.38),30)
    g['mater']=fab('bawelna','#f3f1ec'); g['opal']=plain('Opal świecący','#fff3e0',.3,emit=2.2,ecol=(1,.78,.52))
    g['beton']=pbr('Beton architektoniczny','concrete_wall_008',tint='#9b9893',mono=True,contrast=.9,rough=.7)
    return g
# ------------------------------------------------ szafki funkcjonalne (front w -y, korpus w +y)
def carcass(mb,x0,x1,z0,z1,d,mat,shelves=(),t=.018,y0=0.0,back=True,smat=None):
    mb.box(x0,y0,z0,x0+t,y0+d,z1,mat,grain=2); mb.box(x1-t,y0,z0,x1,y0+d,z1,mat,grain=2); mb.box(x0+t,y0,z0,x1-t,y0+d,z0+t,mat,grain=0); mb.box(x0+t,y0,z1-t,x1-t,y0+d,z1,mat,grain=0)
    if back: mb.box(x0+t,y0+d-.008,z0+t,x1-t,y0+d,z1-t,mat)
    for z in shelves: mb.box(x0+t,y0+.02,z,x1-t,y0+d-.01,z+t,smat or mat,grain=0)
def uchwyt(mb,S,a,b,y=-.02,kind='listwa'):
    """uchwyt między punktami a,b (x,z)"""
    m=house.G[S['met']]; (x0,z0),(x1,z1)=a,b; mb.rod((x0,y-.028,z0),(x1,y-.028,z1),.0055,m,10)
    for q in((x0+(x1-x0)*.1,z0+(z1-z0)*.1),(x0+(x1-x0)*.9,z0+(z1-z0)*.9)): mb.rod((q[0],y,q[1]),(q[0],y-.028,q[1]),.004,m,8)
def cdoor(rm,S,x0,x1,z0,z1,mat,hinge,name='Drzwiczki',naz='szafkę',kat=105,t=.02,extra=None,hnd=True,start=0,gap=.0015,light=None):
    """drzwiczki: hinge L/R/T/B"""
    a0,a1,c0,c1=x0+gap,x1-gap,z0+gap,z1-gap; pv,os,k=dict(L=((a0,-.004,c0),(0.,0.,1.),-kat),R=((a1,-.004,c0),(0.,0.,1.),kat),T=(((a0+a1)/2,-.004,c1),(1.,0.,0.),-kat),B=(((a0+a1)/2,-.004,c0),(1.,0.,0.),kat))[hinge]
    pr=dict(os=os,kat=float(k),nazwa=naz,czas=.6)
    if light: pr['swiatlo']=light
    p=rm.part(name,pv,'zawias',**pr); p.box(a0,-t,c0,a1,0,c1,mat,c=.0015,grain=2)
    if hnd:
        if hinge in'LR': x=(a1-.035) if hinge=='L' else (a0+.035); zc=(c1-.10) if c1<1.0 else (c0+.10) if c0>1.2 else 1.05; uchwyt(p,S,(x,zc-.07),(x,zc+.07),-t)
        else: z=(c0+.035) if hinge=='T' else (c1-.035); xm=(a0+a1)/2; uchwyt(p,S,(xm-.08,z),(xm+.08,z),-t)
    if extra: extra(p)
    return rm.done(p)
def drawer(rm,S,x0,x1,z0,z1,d,mat,name='Szuflada',naz='szufladę',t=.02,fill=None,hnd=True,gap=.0015,inner=None):
    g=house.G; a0,a1,c0,c1=x0+gap,x1-gap,z0+gap,z1-gap; p=rm.part(name,((a0+a1)/2,0,(c0+c1)/2),'przesuw',os=(0.,-1.,0.),dyst=float(d*.82),nazwa=naz,czas=.45); p.box(a0,-t,c0,a1,0,c1,mat,c=.0015,grain=0); im=inner or g['bialy']; h=min((c1-c0)*.62,.16); b0,b1,zb=a0+.022,a1-.022,c0+.014; q=.012
    p.box(b0,0,zb,b0+q,d-.03,zb+h,im); p.box(b1-q,0,zb,b1,d-.03,zb+h,im); p.box(b0+q,d-.03-q,zb,b1-q,d-.03,zb+h,im); p.box(b0+q,0,zb,b1-q,d-.03-q,zb+.008,im)
    if hnd: xm=(a0+a1)/2; z=(c0+c1)/2 if (c1-c0)<.25 else c1-.05; uchwyt(p,S,(xm-.08,z),(xm+.08,z),-t)
    if fill: fill(p,b0+q,b1-q,zb+.009,d-.05)
    return rm.done(p)
def sztucce(p,x0,x1,z,d):
    g=house.G; o=g['dab']; n=5; w=(x1-x0-.01)/n
    for i in range(n+1): p.box(x0+.005+i*w-.003,.03,z,x0+.005+i*w+.003,d-.05,z+.045,o)
    for i in range(n):
        for k in range(5): x=x0+.005+i*w+.02+k*(w-.04)/5; p.box(x,.06,z+.003+k*.002,x+.010,.06+R.uniform(.17,.22),z+.006+k*.002,g['inox'],c=.001)
def garnki(p,x0,x1,z,d):
    g=house.G
    for k,(x,y,r,h) in enumerate(((x0+.13,.16,.10,.11),(x1-.13,.17,.085,.09),(x0+.14,.38,.09,.08),(x1-.13,.39,.10,.06))):
        if x+r<x1 and x-r>x0: p.lathe([(0,0),(r-.008,0),(r,.008),(r,h),(r-.004,h),(r-.006,.01),(0,.008)],g['inox'] if k%2 else g['czarny'],32,(x,y,z)); p.rod((x+r,y,z+h*.7),(x+r+.0,y+.0,z+h*.7+.001),.006,g['czarny'])
def ubrania_zl(p,x0,x1,z,d):
    n=max(1,int((x1-x0)/.24)); w=(x1-x0)/n
    for i in range(n):
        for j in range(2):
            zz=z
            for k in range(2): c=R.choice(['#e9e4da','#3b4754','#8d9a86','#a9683c','#c9cdd0','#6d8296','#d9c7ac']); p.rbox(x0+w*(i+.5),.03+(j+.5)*(d-.06)/2,zz,w*.86,(d-.06)/2*.86,.035,.014,fab('bawelna',c),seg=3); zz+=.034
def wieszaki(mb,x0,x1,y,z,n,plaszcze=False):
    """drążek z ubraniami; x wzdłuż drążka"""
    g=house.G; mb.rod((x0,y,z),(x1,y,z),.013,g['inox'],14)
    for i in range(n):
        x=x0+.06+(x1-x0-.12)*(i+R.uniform(.2,.8))/n; c=R.choice(['#e9e4da','#2f3a46','#8d9a86','#a9683c','#c9cdd0','#6d8296','#1f2226','#b5694a','#d9c7ac']); L=R.uniform(.62,.80) if not plaszcze else R.uniform(.9,1.1); f=fab('len' if i%2 else 'bawelna',c)
        mb.tube([(x,y,z+.012),(x,y+.012,z+.0),(x,y,z-.035),(x,y,z-.055)],.0022,g['inox'],6,caps=False); zs=z-.06
        loft(mb,[(x,y,zs,.012,.05,2.2),(x,y,zs-.025,.022,.14,2.4),(x,y,zs-.06,.030,.205,2.6),(x,y,zs-.25,.034,.20,2.6),(x,y,zs-L*.7,.032,.205,2.6),(x,y,zs-L,.036,.215,2.6)],f,28)
def lustro(rm,loc,n,w,h,okr=0,rodzic=None):
    """znacznik działającego lustra (środek, normalna, wymiary)"""
    rz={'-y':0,'+x':pi/2,'+y':pi,'-x':-pi/2}[n]; r=rm.grp('Lustro',loc,rz); apply_props(r.P,dict(typ='lustro',w=float(w),h=float(h),okr=okr)); r.P.empty_display_size=.1
    if rodzic: m=Vector(r.P.location)-Vector(rodzic.location); r.P.parent=rodzic; r.P.location=m
def wlacznik(rm,loc,n,grupa=None,naz='światło'):
    """włącznik światła; n: normalna '+x','-x','+y','-y'"""
    g=house.G; rz={'-y':0,'+x':pi/2,'+y':pi,'-x':-pi/2}[n]; r=rm.grp('Włącznik',loc,rz); p=r.part('Włącznik światła',(0,0,0),'wlacznik',grupa=grupa or rm.C.name,nazwa=naz); p.box(-.041,-.009,-.041,.041,0,.041,g['bialy'],c=.003); p.box(-.030,-.0135,-.030,.030,-.009,.030,g['bialy'],c=.002); r.done(p)
# ------------------------------------------------ meble
def legs(mb,pts,h,r0,r1,mat,splay=.0,z0=0):
    cx=sum(p[0] for p in pts)/len(pts); cy=sum(p[1] for p in pts)/len(pts)
    for x,y in pts:
        dx,dy=x-cx,y-cy; n=math.hypot(dx,dy) or 1; mb.tube([(x+dx/n*splay,y+dy/n*splay,z0),(x,y,z0+h)],[r1,r0],mat,12)
def sofa(rm,name,loc,rot,L,S,thr=True,pil=True):
    g=house.G; r=rm.grp(name,loc,rot); f=fab(*S['sofa']); mb=MB(); a=.17; D=.95
    mb.rbox(0,.02,.13,L-.02,D-.10,.17,.035,f); mb.rbox(0,D/2-.10,.13,L-.06,.19,.60,.06,f,seg=5)
    for s in(-1,1): mb.rbox(s*(L/2-a/2),0,.10,a,D,.50,.055,f,seg=5)
    legs(mb,[(s*(L/2-.12),t*(D/2-.1)) for s in(-1,1) for t in(-1,1)],.13,.018,.014,g['dab'] if S['met']!='mosiadz' else g['mosiadz'])
    o=r.add(mb,name+' – korpus'); apply_props(o,dict(typ='siad',h=.50,nazwa='usiądź')); n=3 if L>2.9 else 2; w=(L-2*a)/n; M_='100x80' if w>.9 else '80x80'; B_='100x45' if w>.9 else '80x45'; bw=1.0 if w>.9 else .8
    for i in range(n):
        x=-L/2+a+w*(i+.5); r.soft('Seat_'+M_,f,(x,-.07,.385),(0,0,pi*(i%2)),(w/bw*.992,.97,.80),name+' – siedzisko'); r.soft('Back_'+B_,f,(x,.20,.665),(math.radians(74),0,pi*0),(w/bw*.985,.95,.85),name+' – oparcie')
    if pil:
        P=[fab('len',c) for c in S['pill']]
        r.soft('Pillow_50',P[0],(-L/2+a+.24,.03,.685),(math.radians(66),.10,.42),1,'Poduszka'); r.soft('Pillow_60x40',P[1],(-L/2+a+.56,-.05,.63),(math.radians(62),-.05,.12),1,'Poduszka'); r.soft('Pillow_50',P[2],(L/2-a-.24,.04,.685),(math.radians(67),-.12,-.45),.98,'Poduszka')
    if thr: r.soft('Throw_arm',fab('boucle',S['thr']),(L/2-a/2,-.12,-.015),(0,0,pi/2),(1,.80,1),'Pled')
    return r
def chair(rm,name,loc,rot,S,h=.46,bar=False):
    """krzesło kubełkowe tapicerowane"""
    g=house.G; r=rm.grp(name,loc,rot); f=fab('welur' if S['met']=='mosiadz' else 'len',S['chair']); mb=MB(); R_=.235
    bh=.24 if bar else .36; z0=h-.03; na=36; A_=np.linspace(-1.05*pi/2-.35,1.05*pi/2+.35,na)
    # oparcie: przekrój owalny wzdłuż łuku
    prof=[(math.cos(t),math.sin(t)) for t in np.linspace(0,2*pi,17)]
    G_=[]
    for t in A_:
        k=abs(t)/A_[-1]; top=z0+bh*(1-.62*max(0,(k-.35)/.65)**1.6); c=np.array([R_*math.sin(t)*1.04,R_*math.cos(t)*1.0,0]); n=np.array([math.sin(t),math.cos(t),0]); lean=.055
        row=[]
        for (p,q) in prof:
            q2=math.copysign(abs(q)**.45,q); p2=math.copysign(abs(p)**.6,p)*.02; zc=(z0-.02+top)/2+q2*(top-z0+.02)/2; fr=(zc-z0)/max(bh,.01); row.append(c+n*(p2+lean*max(fr,0)*(1-k*.6))+np.array([0,0,zc]))
        G_.append(row)
    G_=np.array(G_); mb.grid(G_,f,flip=False); mb.raw(G_[0][:-1][::1],np.arange(16),[16],np.zeros((16,2)),f,True); mb.raw(G_[-1][:-1][::-1],np.arange(16),[16],np.zeros((16,2)),f,True)
    loft(mb,[(0,0,h-.075,.20,.20,3),(0,0,h-.055,.235,.235,3),(0,0,h-.02,.24,.24,3),(0,0,h+.012,.232,.232,3),(0,0,h+.03,.20,.20,2.8),(0,0,h+.038,.12,.12,2.5)],f)
    wood=g['dab'] if S['met']!='mosiadz' and not bar else g[S['met']]
    legs(mb,[(s*.15,t*.15) for s in(-1,1) for t in(-1,1)],h-.06,.016,.010,wood,splay=.085 if not bar else .07)
    if bar: q=.15+.045; z=.24; P=[(math.cos(t)*q*1.33,math.sin(t)*q*1.33,z) for t in np.linspace(0,2*pi,33)]; mb.tube(P,.008,wood,8,caps=False)
    o=r.add(mb,name); apply_props(o,dict(typ='siad',h=float(h+.02),nazwa='usiądź')); return r
def curtain(rm,x0,x1,z0,z1,y,S,side=1,plane='y',full=None,name='Zasłony'):
    g=house.G
    def cur(mb,a,b,folds,amp,mat,yo,seed):
        rr=np.random.default_rng(seed); nu=int(folds*14); nv=26; u=np.linspace(0,1,nu); v=np.linspace(0,1,nv); ph=np.cumsum(rr.uniform(.7,1.3,nu)); ph=ph/ph[-1]*folds*2*pi
        P=np.zeros((nu,nv,3))
        for j,t in enumerate(v):
            am=amp*(.55+.45*t)+amp*.25*np.sin(u*9+t*2.2+seed); k=.25*np.sin(ph*.5+t*1.5); P[:,j,0]=a+(b-a)*(u+.0*t)+.35*amp*np.sin(2*ph+.4)*(.4+.6*t); P[:,j,1]=yo+am*np.sin(ph+k*t); P[:,j,2]=z1-(z1-z0)*t
        mb.grid(P,mat,uv=np.stack(np.meshgrid(u*(b-a)*1.9,v*(z1-z0),indexing='ij'),-1))
    w=x1-x0; mb=MB(); d=min(.52,w*.19); 
    cur(mb,x0-.22,x0-.22+d,5,.038,fab_tr(S['cur']),y,1); cur(mb,x1+.22-d,x1+.22,5,.038,fab_tr(S['cur']),y,2)
    rm.add(mb,name); mb=MB(); cur(mb,x0-.1,x1+.1 if full is None else full,int(w*9),.018,sheer('Firana woal'),y+.075*side,3); rm.add(mb,'Firana')
    mb=MB(); mb.box(x0-.26,y-.045 if side>0 else y-.12,z1,x1+.26,y+.12 if side>0 else y+.045,z1+.018,g['bialy']); rm.add(mb,'Szyna sufitowa')
def rug(rm,x0,y0,x1,y1,z,color,name='Dywan',pat=None,rnd=False):
    f=fab('dywan',color); mb=MB()
    if rnd:
        r_=(x1-x0)/2; mb.lathe([(0,.012),(r_-.02,.012),(r_,.006),(r_,0)],f,72,((x0+x1)/2,(y0+y1)/2,z)); mb2=mb
    else:
        nx,ny=40,40; xs=np.linspace(x0,x1,nx); ys=np.linspace(y0,y1,ny); X_,Y_=np.meshgrid(xs,ys,indexing='ij'); e=np.minimum(np.minimum(X_-x0,x1-X_),np.minimum(Y_-y0,y1-Y_)); Z=z+.014*np.minimum(e/.02,1)+.0015*np.sin(X_*7)*np.sin(Y_*5)
        mb.grid(np.stack([X_,Y_,Z],-1),f)
        if pat:
            p=fab('dywan',pat)
            for k in range(1,4): 
                t=k*.07; 
                for a,b,c,d in((x0+t,y0+t,x1-t,y0+t+.018),(x0+t,y1-t-.018,x1-t,y1-t),(x0+t,y0+t,x0+t+.018,y1-t),(x1-t-.018,y0+t,x1-t,y1-t)): mb.box(a,b,z+.012,c,d,z+.0165,p,c=.001)
        for s,yy in((-1,y0),(1,y1)):
            for x in np.arange(x0+.01,x1,.018): mb.tube([(x,yy,z+.008),(x+R.uniform(-.006,.006),yy+s*.03,z+.006),(x+R.uniform(-.012,.012),yy+s*.06,z+.003)],.0028,f,4,caps=False)
    rm.add(mb,name)
def picture(rm,loc,axis,w,h,img,frame='czarny',mat_=.06,name='Obraz'):
    """axis: normalna ('+x','-x','+y','-y')"""
    g=house.G; mb=MB(); rz={'-y':0,'+x':pi/2,'+y':pi,'-x':-pi/2}[axis]; X=M4(loc,(0,0,rz)); mb.X=X; f=g[frame]; t=.018
    mb.box(-w/2,-.03,-h/2,-w/2+t,0,h/2,f); mb.box(w/2-t,-.03,-h/2,w/2,0,h/2,f); mb.box(-w/2+t,-.03,-h/2,w/2-t,0,-h/2+t,f); mb.box(-w/2+t,-.03,h/2-t,w/2-t,0,h/2,f)
    a,b=w/2-t,h/2-t; mb.raw([(-a,-.008,-b),(a,-.008,-b),(a,-.008,b),(-a,-.008,b)],range(4),[4],[(0,0)]*4,g['papier'])
    p=picmat('Grafika '+img,W+f'/art/{img}.jpg'); c,d=a-mat_,b-mat_; ar=(1000/1400 if img!='abstrakcja' else 1.6); q=c/d; 
    u=min(1,q/ar); v=min(1,ar/q); mb.raw([(-c,-.0095,-d),(c,-.0095,-d),(c,-.0095,d),(-c,-.0095,d)],range(4),[4],[(.5-u/2,.5-v/2),(.5+u/2,.5-v/2),(.5+u/2,.5+v/2),(.5-u/2,.5+v/2)],p)
    mb.X=np.eye(4); rm.add(mb,name)
BK=['#8a3b2e','#2f4858','#c9a45c','#4f6357','#d9d2c4','#1f2429','#a8795a','#6c7f8d','#e4ddd0','#7a4a55','#3d4f3c','#b9b2a5']
def books(mb,x,y,z,L,d=.0,X=None,lean=True,dirx=1,hm=.27):
    """rząd książek wzdłuż +x od (x,y,z), grzbiety w kierunku -y"""
    e=x+L; g=house.G
    while x<e-.02:
        w=R.uniform(.016,.042); h=R.uniform(.72,1)*hm; dp=R.uniform(.13,.17); c=R.choice(BK); m=plain('Okładka '+c,c,.55); 
        if x+w>e: break
        mb.box(x,y,z,x+.0025,y+dp,z+h,m,c=.0006,X=X); mb.box(x+w-.0025,y,z,x+w,y+dp,z+h,m,c=.0006,X=X); mb.box(x,y-.002,z,x+w,y+.003,z+h,m,c=.001,X=X); mb.box(x+.0025,y+.003,z+.003,x+w-.0025,y+dp-.004,z+h-.004,g['papier'],c=.0004,X=X)
        x+=w+.0012
def bookstack(mb,cx,cy,z,n=3,rot=0):
    g=house.G
    for i in range(n):
        w,d,h=R.uniform(.20,.27),R.uniform(.15,.19),R.uniform(.018,.034); c=R.choice(BK); m=plain('Okładka '+c,c,.55); X=M4((cx,cy,0),(0,0,rot+R.uniform(-.25,.25)))
        mb.box(-w/2,-d/2,z,w/2,d/2,z+.0025,m,c=.0006,X=X); mb.box(-w/2,-d/2,z+h-.0025,w/2,d/2,z+h,m,c=.0006,X=X); mb.box(-w/2,-d/2-.001,z,-w/2+.003,d/2+.001,z+h,m,c=.0006,X=X); mb.box(-w/2+.003,-d/2+.004,z+.0025,w/2-.004,d/2-.004,z+h-.0025,g['papier'],c=.0004,X=X); z+=h
    return z
def vase(mb,x,y,z,h,r,mat,kind=0):
    p=[[(0,0),(.55,0),(.72,.03),(1,.38),(.92,.62),(.45,.88),(.42,1),(.36,1),(.38,.88),(.8,.6),(0,.1)],[(0,0),(.8,0),(.95,.04),(1,.5),(.9,.97),(.86,1),(.8,.98),(.85,.5),(0,.08)],[(0,0),(.5,0),(.95,.2),(1,.33),(.55,.55),(.28,.75),(.3,1),(.24,1),(.22,.75),(0,.2)]][kind]
    # wygładzenie profilu
    P=np.array(p,float); t=np.linspace(0,len(P)-1,44); q=np.c_[np.interp(t,range(len(P)),P[:,0]),np.interp(t,range(len(P)),P[:,1])]
    for _ in range(2): q[1:-1]=(q[:-2]+2*q[1:-1]+q[2:])/4
    mb.lathe([(a*r,b*h) for a,b in q],mat,40,(x,y,z))
def branches(mb,x,y,z,n,h,mat,leaf=None,spread=.35):
    for i in range(n):
        a=R.uniform(0,2*pi); s=R.uniform(.3,1)*spread; H=h*R.uniform(.75,1.05); P=[(x+math.cos(a)*s*t**1.6*H+R.uniform(-.006,.006),y+math.sin(a)*s*t**1.6*H+R.uniform(-.006,.006),z+H*t) for t in np.linspace(0,1,9)]; mb.tube(P,np.linspace(.0026,.0009,9),mat,5,caps=False)
        for k in range(26):
            t=R.uniform(.38,1); j=min(int(t*8),7); p=np.array(P[j])*(1-(t*8-j))+np.array(P[j+1])*(t*8-j); rr=.011*R.uniform(.6,1.3); d=np.array([R.gauss(0,1) for _ in range(3)]); d/=np.linalg.norm(d); p=p+d*.014
            mb.lathe([(0,-rr),(rr*.7,-rr*.5),(rr*.75,rr*.3),(0,rr)],leaf or mat,6,tuple(p))
def pendant(rm,loc,H,S,kind,e=18,name='Lampa wisząca'):
    """loc = punkt na suficie"""
    g=house.G; mb=MB(); x,y,z=loc; m=g[S['met']]; mb.cyl(x,y,z-.025,z,.05,m,28); mb.rod((x,y,z-.02),(x,y,z-H+.12),.0022,g['uszcz'],6)
    zb=z-H
    if kind=='dome': mb.lathe([(.012,.17),(.03,.16),(.055,.13),(.12,.085),(.155,.03),(.16,0),(.155,0),(.15,.03),(.115,.08),(.05,.125),(0,.13)],m,40,(x,y,zb)); mb.lathe([(0,.055),(.03,.05),(.04,.03),(.03,.008),(0,0)],g['zar'],20,(x,y,zb+.035))
    elif kind=='globe': mb.lathe([(.115*math.sin(a),.11-.11*math.cos(a)) for a in np.linspace(0,pi,24)],g['opal'],40,(x,y,zb)); mb.cyl(x,y,zb+.205,zb+.25,.03,m,20)
    elif kind=='drum':
        r=.26; mb.lathe([(r,0),(r,.24)],g['klosz'],48,(x,y,zb)); mb.lathe([(r-.004,.24),(r-.004,0)],g['klosz'],48,(x,y,zb)); mb.lathe([(0,.07),(.035,.05),(.04,.0),(0,-.04)],g['zar'],16,(x,y,zb+.12)); 
        for a in(0,2.1,4.2): mb.rod((x,y,zb+.22),(x+math.cos(a)*r,y+math.sin(a)*r,zb+.235),.002,m,6)
    elif kind=='linear':
        mb.box(x-.55,y-.018,zb,x+.55,y+.018,zb+.05,m); mb.box(x-.54,y-.012,zb-.003,x+.54,y+.012,zb+.002,g['led'])
    rm.add(mb,name); rm.light('POINT',name+' – światło',(x,y,zb+(.02 if kind!='globe' else -.08)),e,size=.05)
def tablelamp(rm,loc,S,e=5,h=.42,name='Lampka'):
    g=house.G; mb=MB(); x,y,z=loc; vase(mb,x,y,z,h*.52,.075,g['cerm'] if S['met']=='czarny' else g['cer'],2); mb.rod((x,y,z+h*.48),(x,y,z+h*.72),.005,g[S['met']])
    r0,r1=.13,.10; z0,z1=z+h*.58,z+h
    mb.lathe([(r0,z0),(r1,z1)],g['klosz'],40,(x,y,0)); mb.lathe([(r1-.003,z1),(r0-.003,z0)],g['klosz'],40,(x,y,0)); mb.lathe([(0,-.03),(.025,-.01),(.025,.02),(0,.045)],g['zar'],14,(x,y,z+h*.76)); o=rm.add(mb,name); gr=f'lampka{R.randint(0,10**9)}'; apply_props(o,dict(typ='lampa',grupa=gr,nazwa='lampkę')); rm.light('POINT',name+' – światło',(x,y,z+h*.78),e,size=.03)['grupa']=gr
def floorlamp(rm,loc,S,rot=0,e=14):
    g=house.G; r=rm.grp('Lampa stojąca',loc,rot); mb=MB(); m=g[S['met']]; 
    for a in(.5,2.6,4.7): mb.tube([(0,0,1.28),(math.cos(a)*.27,math.sin(a)*.27,0)],[.011,.014],g['dab'] if S['met']=='czarny' else m,10)
    mb.cyl(0,0,1.26,1.31,.025,m); r0,r1=.24,.19; mb.lathe([(r0,1.3),(r1,1.62)],g['klosz'],48); mb.lathe([(r1-.003,1.62),(r0-.003,1.3)],g['klosz'],48); mb.lathe([(0,1.36),(.035,1.4),(.03,1.45),(0,1.48)],g['zar'],16); o=r.add(mb,'Lampa stojąca'); gr=f'lampka{R.randint(0,10**9)}'; apply_props(o,dict(typ='lampa',grupa=gr,nazwa='lampę')); r.light('POINT','Lampa stojąca – światło',(0,0,1.43),e,size=.04)['grupa']=gr
def bed(rm,name,loc,rot,W2,S,big=True,frame='tap'):
    """zagłówek w +y, środek łóżka w loc"""
    g=house.G; r=rm.grp(name,loc,rot); mb=MB(); f=fab(*S['bed']); w=W2; L=2.0
    if frame=='tap':
        mb.rbox(0,0,.10,w+.10,L+.10,.20,.03,f); H=1.12; n=max(4,int(w/.2)); ww=(w+.16)/n
        for i in range(n): mb.rbox(-(w+.16)/2+ww*(i+.5),L/2+.10,.08,ww*.998,.10,H-.08,.042,f,seg=5)
    else:
        o=g[S['kw']]; mb.box(-w/2-.03,-L/2-.03,.16,w/2+.03,L/2+.03,.30,o,grain=1); mb.box(-w/2-.05,L/2+.03,.0,w/2+.05,L/2+.07,.95,o,grain=0)
    legs(mb,[(s*(w/2-.1),t*(L/2-.12)) for s in(-1,1) for t in(-1,1)],.12,.02,.016,g[S['met']])
    mb.rbox(0,0,.27,w,L,.22,.05,g['mater'],seg=5); apply_props(r.add(mb,name+' – rama i materac'),dict(typ='lez',h=.56,nazwa='połóż się'))
    d=fab('bawelna',S['duv']); r.soft('Duvet_160' if big else 'Duvet_90',d,(0,-.02,.225),(0,0,0),(1,1,1),'Kołdra')
    P=fab('bawelna',S['duv']); Q=fab('len',S['pill'][0]); T=fab('len',S['pill'][1])
    if big:
        for s in(-1,1): r.soft('Pillow_70x50',P,(s*.39,.72,.66),(math.radians(38),0,s*.05),1,'Poduszka'); r.soft('Pillow_70x50',T,(s*.38,.58,.70),(math.radians(50),0,-s*.06),(.95,.95,.9),'Poduszka')
        r.soft('Pillow_60x40',Q,(.03,.40,.66),(math.radians(56),0,.04),1,'Poduszka ozdobna')
        r.soft('Throw_bed',fab('boucle',S['thr']),(0,-.62,.095),(0,0,0),(1.05,1,1.06),'Narzuta')
    else:
        r.soft('Pillow_70x50',P,(0,.72,.66),(math.radians(34),0,.05),1,'Poduszka'); r.soft('Pillow_50',Q,(.08,.50,.68),(math.radians(56),0,.15),.85,'Poduszka ozdobna')
    return r
def nightstand(rm,loc,rot,S,lamp=True,extra=0):
    g=house.G; r=rm.grp('Stolik nocny',loc,rot); mb=MB(); o=g[S['kw']]; w,d=.46,.38
    mb.box(-w/2,-d/2,.16,w/2,d/2,.18,o,grain=0); mb.box(-w/2,-d/2,.48,w/2,d/2,.50,o,grain=0); mb.box(-w/2,-d/2,.18,-w/2+.018,d/2,.48,o,grain=2); mb.box(w/2-.018,-d/2,.18,w/2,d/2,.48,o,grain=2); mb.box(-w/2+.018,d/2-.012,.18,w/2-.018,d/2,.48,o,grain=0); r2=r.grp('Szuflada',(0,-d/2+.002,0)); drawer(r2,S,-w/2+.0195,w/2-.0195,.333,.479,d-.02,front(S['kf']),'Szuflada stolika',fill=lambda p,a,b,z,dd:bookstack(p,0,.14,z,2)); mb.box(-w/2+.018,-d/2+.02,.325,w/2-.018,d/2-.01,.332,o,grain=0)
    legs(mb,[(s*(w/2-.05),t*(d/2-.05)) for s in(-1,1) for t in(-1,1)],.16,.009,.009,g[S['met']]); bookstack(mb,.0,.02,.182,2)
    if extra==0: bookstack(mb,.12,-.06,.50,2,.3)
    r.add(mb,'Stolik nocny')
    if lamp: tablelamp(r,(-.08,.04,.50),S)
def wardrobe(rm,x0,x1,z0,z1,y,S,n=2,face=-1,mirror=True,name='Szafa przesuwna',depth=.9,xi=(4.48,6.38)):
    """szafa wnękowa: przesuwne skrzydła, w środku półki, drążek i ubrania; lico w kierunku face*y"""
    g=house.G; w=(x1-x0)/n; m=front(S['kf']); al=g[S['met']]
    for i in range(n):
        a,b=x0+i*w-(.02 if i else 0),x0+(i+1)*w; y0=y+(.0 if i%2==0 else .045)*-face; y1=y0-face*.03; mm=g['lustro'] if (mirror and i==n-1) else m
        p=rm.part(f'{name} – skrzydło {i+1}',((a+b)/2,(y0+y1)/2,z0),'przesuw',os=(1. if i==0 else -1.,0.,0.),dyst=float(w-.03),nazwa='szafę',czas=1.0); p.box(a+.02,y0,z0+.02,b-.02,y1,z1-.02,mm,c=.001,grain=2); jl=(mirror and i==n-1)
        for p_,q in((a,a+.02),(b-.02,b)): p.box(p_,y0+face*.004,z0+.01,q,y1,z1-.01,al)
        p.box(a+.02,y0+face*.004,z0+.01,b-.02,y1,z0+.03,al); p.box(a+.02,y0+face*.004,z1-.03,b-.02,y1,z1-.01,al); ob=rm.done(p)
        if jl: lustro(rm,((a+b)/2,max(y0,y1)+.0015 if face>0 else min(y0,y1)-.0015,(z0+z1)/2),'+y' if face>0 else '-y',b-a-.06,z1-z0-.06,0,ob)
    mb=MB(); mb.box(x0,y-.02,z0,x1,y+.09 if face<0 else y-.09,z0+.008,al); o=g[S['kw']]; yb=y-face*depth; lo,hi=min(y-face*.12,yb),max(y-face*.12,yb); xm=(xi[0]+xi[1])/2; yr=(yb-y)*.5+y-face*.06
    mb.box(xm-.01,lo,z0,xm+.01,hi,z0+2.3,o,grain=2); mb.box(xi[0]+.01,lo,z0+2.06,xi[1]-.01,hi,z0+2.08,o,grain=0)
    for k in range(5): mb.box(xi[0]+.01,lo,z0+.06+k*.40,xm-.01,hi,z0+.078+k*.40,o,grain=0)
    for k in range(5):
        for j in range(3):
            zz=z0+.08+k*.40
            for q in range(R.randint(2,5)): c=R.choice(['#e9e4da','#3b4754','#8d9a86','#a9683c','#c9cdd0','#6d8296','#d9c7ac']); mb.rbox(xi[0]+.20+j*.30,(lo+hi)/2,zz,.25,.30,.034,.014,fab('bawelna',c),seg=3); zz+=.033
    wieszaki(mb,xm+.01,xi[1]-.01,yr,z0+1.92,13)
    for k in range(3): mb.box(xm+.10+k*.28,(lo+hi)/2-.15,z0+2.08,xm+.34+k*.28,(lo+hi)/2+.15,z0+2.28,pbr('Pudło lniane','rough_linen',tint='#c9bda9',mono=True,scale=2),c=.006)
    rm.add(mb,name+' – wnętrze')
