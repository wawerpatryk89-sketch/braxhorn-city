from lib import *
from house import F2,C1,C2,ZG
import numpy as np
def imgmat(name,path,emit=0,rough=.6):
    m,nt,b=newmat(name); t=nt.nodes.new('ShaderNodeTexImage'); t.image=_i(path); nt.links.new(t.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough
    if emit: nt.links.new(t.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=emit; b.inputs['Base Color'].default_value=(0,0,0,1)
    return m
def _i(p): return bpy.data.images.load(p,check_existing=True)
def picture(w,h,mat,loc,rot,frame='czarny',t=.025,pp=.05):
    """obraz w ramie, lico w stronę -y"""
    with Group('Obraz') as g:
        f=.018
        for a in ((-w/2,-w/2+f,-h/2,h/2),(w/2-f,w/2,-h/2,h/2),(-w/2+f,w/2-f,-h/2,-h/2+f),(-w/2+f,w/2-f,h/2-f,h/2)): box('Rama',a[0],a[1],-t,0,a[2],a[3],frame,bev=.002)
        mb=MB(); mb.poly([(-w/2+f,-.010,-h/2+f),(w/2-f,-.010,-h/2+f),(w/2-f,-.010,h/2-f),(-w/2+f,-.010,h/2-f)],'len_bialy'); q=(w/2-f-pp,h/2-f-pp); mb.poly([(-q[0],-.012,-q[1]),(q[0],-.012,-q[1]),(q[0],-.012,q[1]),(-q[0],-.012,q[1])],mat,uv=[(0,0),(1,0),(1,1),(0,1)]); mb.obj('Grafika')
    return g.at(*loc,rot)
def loft(name,rings,mat,closed_top=True,closed_bot=True,ang=60):
    n=len(rings[0]); vs=[Vector(p) for r in rings for p in r]; fs=[(k*n+i,k*n+(i+1)%n,(k+1)*n+(i+1)%n,(k+1)*n+i) for k in range(len(rings)-1) for i in range(n)]; b=MB(); b.mesh(vs,fs,mat)
    if closed_bot: b.poly(vs[:n][::-1],mat,smooth=True)
    if closed_top: b.poly(vs[-n:],mat,smooth=True)
    o=b.obj(name,(0,0,0),merge=True); return shade(o,ang)
def sel(cx,cy,a,b,z,e=2.6,n=56,tail=0):
    out=[]
    for i in range(n):
        t=2*pi*i/n; c,s=math.cos(t),math.sin(t); x=a*math.copysign(abs(c)**(2/e),c); y=b*math.copysign(abs(s)**(2/e),s); out.append((cx+x*(1-tail*(y/b)),cy+y,z))
    return out
def curtain(name,axis,d,u0,u1,z0,z1,mat,folds=None,amp=.045,thick=0):
    n=folds or max(4,int((u1-u0)/.11)); N=n*14; K=10; vs=[];uv=[]; sd=RNG.random()*50; s=0; pu=None
    for i in range(N+1):
        t=i/N; u=u0+(u1-u0)*t; ph=t*n*2*pi+.9*noise.noise(Vector((t*n*.7,sd,0)))
        for k in range(K+1):
            q=k/K; a=amp*(.72+.38*q+.25*noise.noise(Vector((t*n*.5+sd,q*1.5,3)))); dd=d+a*math.sin(ph+.35*noise.noise(Vector((t*5,q*2,sd)))*(q))+.012*noise.noise(Vector((t*20,q*6,sd))); uu=u+.012*math.sin(2*ph); z=z1-(z1-z0)*q; vs.append((uu,dd,z) if axis=='x' else (dd,uu,z)); uv.append((t*(u1-u0)*1.9,z))
    b=MB(); b.mesh(vs,[(i*(K+1)+k,(i+1)*(K+1)+k,(i+1)*(K+1)+k+1,i*(K+1)+k+1) for i in range(N) for k in range(K)],mat,uvs=uv); return b.obj(name)
def rail(axis,d,u0,u1,z): (box('Szyna_karnisz',u0,u1,d-.02,d+.02,z-.02,z,'czarny') if axis=='x' else box('Szyna_karnisz',d-.02,d+.02,u0,u1,z-.02,z,'czarny'))
def fur_rug(x,y,w,h,z,col,dens=30000,L=.018,name='Dywan_wlochaty',round_=False):
    if 'wlos_'+col not in M: m=newmat('wlos_'+col)[0]; c={'krem':(.66,.61,.53),'szary':(.30,.30,.31)}[col]; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.9; b.inputs['Sheen Weight'].default_value=.6; b.inputs['Specular IOR Level'].default_value=.1
    box('Dywan_spod',x-w/2,x+w/2,y-h/2,y+h/2,z,z+.008,'dywan' if col=='krem' else 'dywan_szary',bev=.003); S=.25; pats=[]
    for q in range(3):
        rg=random.Random(q); vs=[];fs=[]
        for _ in range(int(S*S*dens)):
            px,py=rg.uniform(-S/2,S/2),rg.uniform(-S/2,S/2); a=rg.uniform(0,6.28); l=L*rg.uniform(.7,1.15); b=rg.uniform(.15,.75)*l; cw=.0011; dx,dy=math.cos(a),math.sin(a); i=len(vs); vs+=[(px-dy*cw,py+dx*cw,0),(px+dy*cw,py-dx*cw,0),(px+dx*b*.5+dy*cw,py+dy*b*.5-dx*cw,l*.65),(px+dx*b*.5-dy*cw,py+dy*b*.5+dx*cw,l*.65),(px+dx*b,py+dy*b,l)]; fs+=[(i,i+1,i+2,i+3),(i+3,i+2,i+4)]
        mb=MB(); mb.mesh(vs,fs,'wlos_'+col,uvs=[(0,0)]*len(vs)); pats.append(mb.obj('Runo',(0,0,0)))
    nx,ny=round(w/S),round(h/S)
    for i in range(nx):
        for j in range(ny): o=copy(pats[RNG.randrange(3)],(x-w/2+(i+.5)*w/nx,y-h/2+(j+.5)*h/ny,z+.007),RNG.randrange(4)*pi/2,'Runo'); o.scale=(w/nx/S,h/ny/S,1)
    for o in pats: bpy.data.objects.remove(o)
def spots(pts,z,e=22,coln=None):
    for (x,y) in pts:
        lathe('Oprawa',[(.040,-.001),(.050,-.004),(.052,0)],(x,y,z),'czarny',24,cap=False); cyl('LED_oczko',.036,z-.0015,z-.0005,x,y,'led',20,bev=0); light('Swiatlo_oczko','SPOT',(x,y,z-.02),e,.035,(1,.89,.76),spot=105,blend=.8)
def drape(name,w,h,center,z,colliders,mat,res=.035,frames=42,thick=.02,seed=1,rot=0,offs=(0,0),mass=.35,stiff=18,bend=1.6,uvs=1.0,outer=.008):
    """tkanina ułożona symulacją cloth na podanych obiektach (wynik zapisany jako zwykła siatka)"""
    cp=f'{R}/cache_{name}.npy'; nx,ny=int(w/res),int(h/res); vs=[((i/nx-.5)*w+offs[0],(j/ny-.5)*h+offs[1]) for i in range(nx+1) for j in range(ny+1)]
    fs=[(i*(ny+1)+j,(i+1)*(ny+1)+j,(i+1)*(ny+1)+j+1,i*(ny+1)+j+1) for i in range(nx) for j in range(ny)]
    ca,sa=math.cos(rot),math.sin(rot); P=[(center[0]+x*ca-y*sa,center[1]+x*sa+y*ca,z+.01*noise.noise(Vector((x*4,y*4,seed)))+.006*noise.noise(Vector((x*11,y*9,seed)))) for x,y in vs]
    b=MB(); b.mesh(P,fs,mat,uvs=[(x*uvs+5,y*uvs+5) for x,y in vs]); o=b.obj(name,(0,0,0))
    if os.path.exists(cp): a=np.load(cp); o.data.vertices.foreach_set('co',a); o.data.update()
    else:
        for c in colliders:
            c.modifiers.new('Col','COLLISION'); c.collision.thickness_outer=outer if c.name.startswith('Koldra') else .008; c.collision.cloth_friction=12
        m=o.modifiers.new('Cloth','CLOTH'); s=m.settings; s.quality=7; s.mass=mass; s.tension_stiffness=stiff; s.compression_stiffness=stiff; s.shear_stiffness=6; s.bending_stiffness=bend; s.air_damping=2; m.collision_settings.distance_min=.008; m.collision_settings.collision_quality=3; m.collision_settings.use_self_collision=True; m.collision_settings.self_distance_min=.006; m.point_cache.frame_end=frames
        sc=bpy.context.scene
        for f in range(1,frames+1): sc.frame_set(f)
        dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); a=np.empty(len(e.data.vertices)*3,dtype=np.float32); e.data.vertices.foreach_get('co',a); np.save(cp,a); o.modifiers.clear(); o.data.vertices.foreach_set('co',a); o.data.update(); sc.frame_set(1)
        for c in colliders: c.modifiers.remove(c.modifiers['Col'])
    so=o.modifiers.new('Grubosc','SOLIDIFY'); so.thickness=thick; so.offset=1
    ss=o.modifiers.new('Wygladzenie','SUBSURF'); ss.levels=1; ss.render_levels=2; return o
def books(x0,x1,y0,z,hmax=.27,facing=0,seed=0,fill=1.0):
    """rząd książek; x wzdłuż półki, grzbiety w stronę -y"""
    rg=random.Random(seed); cols=['ks_%d'%i for i in range(8)]
    if 'ks_0' not in M:
        for i,c in enumerate([(.62,.58,.50),(.10,.13,.17),(.36,.13,.07),(.16,.20,.14),(.72,.70,.66),(.04,.04,.045),(.48,.33,.14),(.20,.27,.33)]): plain(f'ks_{i}',c,.6,bump=.2,bscale=500)
    mb=MB(); x=x0
    while x<x0+(x1-x0)*fill:
        t=rg.uniform(.014,.042); h=hmax*rg.uniform(.68,1); d=rg.uniform(.13,.19); 
        if x+t>x1: break
        m=cols[rg.randrange(8)]; dy=rg.uniform(0,.015); mb.box(x,x+t-.0012,y0+dy,y0+dy+d,z,z+h,m); mb.box(x+.002,x+t-.003,y0+dy+.004,y0+dy+d+.0005,z+.003,z+h+.0005,'bialy_mat') if False else None
        if rg.random()<.6: mb.box(x+.001,x+t-.0022,y0+dy-.0004,y0+dy,z+h*.72,z+h*.8,'bialy_mat' if m in('ks_1','ks_2','ks_3','ks_5','ks_7') else 'czarny')
        x+=t
    return mb.obj('Ksiazki')
def stack(x,y,z,n=3,seed=0,rot=0):
    rg=random.Random(seed); 
    if 'ks_0' not in M: books(0,.01,0,-50)
    with Group('Albumy') as g:
        h=0
        for i in range(n): t=rg.uniform(.018,.035); w,d=rg.uniform(.24,.31),rg.uniform(.19,.24); a=rg.uniform(-.15,.15); o=box('Album',-w/2,w/2,-d/2,d/2,h,h+t,f'ks_{rg.randrange(8)}',bev=.002); o.rotation_euler[2]=a; p=box('Kartki',-w/2+.004,w/2-.003,-d/2-.0005,d/2-.004,h+.003,h+t-.003,'bialy_mat',bev=0); p.rotation_euler[2]=a; h+=t
    g.at(x,y,z,rot); return z+h
def cab(w,h,d,mat,cols=1,rows=(1,),z0=.10,plinth=True,gap=.003,groove=True,name='Szafka',side=None,handle=False):
    """moduł meblowy: x 0..w, tył y=0, front w stronę -y; rows – proporcje szuflad/frontów od dołu"""
    with Group(name) as g:
        side=side or mat; box('Korpus',0,w,-d+.022,0,z0,h,side,bev=.001)
        if plinth: box('Cokol',.0,w,-d+.07,-d+.085,0,z0,'czarny',bev=0)
        T=sum(rows); H=h-z0-(.02 if groove else 0); z=z0; cw=w/cols
        for r in rows:
            hh=H*r/T
            for c in range(cols):
                box('Front',c*cw+gap/2,(c+1)*cw-gap/2,-d,-d+.02,z+gap/2,z+hh-gap/2-(.018 if groove and len(rows)>1 else 0),mat,bev=.0015,grain=2)
                if handle: box('Uchwyt',(c+1)*cw-.05 if c%2==0 else c*cw+.04,(c+1)*cw-.04 if c%2==0 else c*cw+.05,-d-.025,-d,z+hh*.42,z+hh*.58,'czarny_metal',bev=.002)
            z+=hh
    return g
def chair_dining(mat='tkanina_grafit'):
    with Group('Krzeslo') as g:
        o=soft('Siedzisko',.48,.47,.10,(0,0,.455),mat,r=.045,puff=.018,wr=.002)
        o=soft('Oparcie',.50,.085,.42,(0,.235,.70),mat,r=.04,puff=.01,wr=.002)
        for v in o.data.vertices: v.co.y-=.55*(v.co.x**2)*1.3-.10*max(0,v.co.z)*.9
        for (x,y) in ((-.20,-.19),(.20,-.19),(-.20,.19),(.20,.19)): tube('Noga',[(x*.8,y*.8,.42),(x*1.12,y*1.12,.0)],.011,'czarny_metal')
        tube('Lacznik',[(-.17,-.16,.41),(.17,-.16,.41),(.17,.17,.41),(-.17,.17,.41)],.010,'czarny_metal',closed=True)
        for s in (-1,1): tube('Wspornik',[(s*.15,.18,.41),(s*.15,.265,.47),(s*.15,.285,.72)],.010,'czarny_metal')
    return g
def stool():
    with Group('Hoker') as g:
        soft('Siedzisko',.42,.40,.08,(0,0,.67),'len_szary',r=.035,puff=.015,wr=.002); o=soft('Oparcie',.43,.06,.20,(0,.19,.82),'len_szary',r=.028,puff=.008,wr=.002)
        for v in o.data.vertices: v.co.y-=.7*v.co.x**2
        for (x,y) in ((-.17,-.16),(.17,-.16),(-.17,.16),(.17,.16)): tube('Noga',[(x*.85,y*.85,.64),(x*1.2,y*1.2,0)],.010,'czarny_metal')
        f=1.1; tube('Podnozek',[(-.17*f,-.16*f,.22),(.17*f,-.16*f,.22),(.17*f,.16*f,.22),(-.17*f,.16*f,.22)],.008,'czarny_metal',closed=True)
    return g
def office_chair(mat='tkanina_grafit'):
    with Group('Fotel_biurowy') as g:
        soft('Siedzisko',.50,.50,.09,(0,0,.48),mat,r=.04,puff=.02); o=soft('Oparcie',.46,.07,.58,(0,.25,.86),mat,r=.033,puff=.015)
        for v in o.data.vertices: v.co.y+=.12*v.co.z-.7*v.co.x**2
        cyl('Kolumna',.028,.12,.43,0,0,'chrom'); box('Wspornik',-.03,.03,0,.30,.40,.43,'czarny'); tube('Wspornik',[(0,.27,.42),(0,.33,.55),(0,.31,.8)],.018,'czarny')
        for i in range(5):
            a=2*pi*i/5+.3; tube('Ramie',[(0,0,.11),(.29*math.cos(a),.29*math.sin(a),.075)],.016,'czarny'); sphere('Kolko',.028,(.29*math.cos(a),.29*math.sin(a),.029),'guma',14)
        for s in (-1,1): tube('Podlokietnik',[(s*.22,.05,.44),(s*.29,.03,.50),(s*.29,.02,.66)],.012,'czarny'); box('Podlokietnik',s*.29-.035,s*.29+.035,-.12,.14,.66,.69,'guma',bev=.01)
    return g
def sofaL():
    """narożnik: siedzenie w stronę -y, oparcie +y, szezlong po lewej (-x)"""
    m='tkanina_sofa'
    with Group('Naroznik') as g:
        soft('Podstawa',3.1,.98,.22,(0,0,.21),m,r=.03,puff=.0,wr=.001); soft('Podstawa_szezlong',1.02,.75,.22,(-1.04,-.84,.21),m,r=.03,puff=0,wr=.001)
        soft('Oparcie',3.1,.20,.52,(0,.42,.52),m,r=.05,puff=.01,wr=.003); soft('Bok',.19,.98,.42,(1.48,0,.45),m,r=.05,puff=.01,wr=.003); soft('Bok_L',.19,.98,.42,(-1.48,0,.45),m,r=.05,puff=.01,wr=.003,seed=4)
        soft('Siedzisko_szezlong',.92,1.52,.19,(-.925,-.43,.405),m,r=.055,puff=.035,seed=1); soft('Siedzisko',.90,.80,.19,(-.01,-.075,.405),m,r=.055,puff=.035,seed=2); soft('Siedzisko',.90,.80,.19,(.91,-.075,.405),m,r=.055,puff=.035,seed=3)
        for i,x in enumerate((-.92,-.01,.90)): soft('Poducha_oparcia',.88,.24,.48,(x,.235,.72),m,r=.09,puff=.06,rot=(-.20,0,.02*(i-1)),wr=.008,seed=5+i)
        for i,(x,y,z,s,mt,ry,rz) in enumerate(((-1.12,-.02,.74,.50,'len_rdza',.1,.25),(-.80,-.02,.72,.45,'len_bialy',-.1,-.12),(1.14,-.02,.74,.50,'len_oliwka',-.15,-.3),(.86,-.05,.70,.42,'tkanina_krem',.1,.1))): pillow('Poduszka',s,s,.17,(x,y,z),mt,(pi/2-.32,ry,rz),seed=i+1)
        for (x,y) in ((-1.42,.40),(1.42,.40),(1.42,-.40),(-1.42,-1.1),(-.62,-1.1)): box('Noga',x-.02,x+.02,y-.02,y+.02,0,.11,'czarny')
    return g
def armchair(mat='teddy'):
    with Group('Fotel') as g:
        soft('Siedzisko',.62,.66,.20,(0,-.03,.36),mat,r=.08,puff=.03); o=soft('Oparcie',.82,.20,.50,(0,.31,.56),mat,r=.09,puff=.02)
        for v in o.data.vertices: v.co.y-=.55*v.co.x**2
        for s in (-1,1): soft('Bok',.17,.62,.38,(s*.37,-.02,.42),mat,r=.08,puff=.015,seed=s+3)
        for (x,y) in ((-.26,-.26),(.26,-.26),(-.26,.26),(.26,.26)): tube('Noga',[(x,y,.28),(x*1.15,y*1.15,0)],.014,'orzech')
    return g
def floorlamp(x,y,z):
    with Group('Lampa_podlogowa') as g:
        cyl('Podstawa',.15,0,.02,0,0,'czarny_metal'); tube('Slupek',[(0,0,.02),(0,0,1.45)],.010,'czarny_metal'); lathe('Abazur',[(.20,0),(.17,.28)],(0,0,1.36),'abazur',40,cap=False); light('Swiatlo_lampa','POINT',(0,0,1.5),28,.06,(1,.75,.5))
    return g.at(x,y,z)
def tablelamp(x,y,z,s=1,mat='mosiadz'):
    with Group('Lampka') as g:
        lathe('Podstawa',[(.055,0),(.06,.012),(.05,.05),(.065,.12),(.045,.2),(.012,.23),(.010,.30)],(0,0,0),mat,28); lathe('Abazur',[(.13,0),(.10,.17)],(0,0,.26),'abazur',36,cap=False); light('Swiatlo_lampka','POINT',(0,0,.35),9,.035,(1,.72,.46))
    return g.at(x,y,z,0,s)
def plant(x,y,z,kind='pachira',s=1,pot='donica_biala',rot=0):
    with Group('Roslina') as g:
        r=.17*s; h=.32*s; lathe('Donica',[(r*.78,0),(r*.95,h*.5),(r,h),(r*.93,h),(r*.9,h*.9)],(0,0,0),pot,36,cap=False); cyl('Ziemia',r*.9,h*.88,h*.9,0,0,'ziemia',24)
        if kind=='pachira':
            P=asset('pachira_aquatica_01',False); k=max((q for q in P if 'leaves' in q),key=lambda q:P[q]['dim'][2])
            _pach(h*.9,s)
        elif kind=='calathea':
            ks=sorted(asset('calathea_orbifolia_01',False),key=lambda q:-asset('calathea_orbifolia_01',False)[q]['dim'][2]); place('calathea_orbifolia_01',(0,0,h*.86),0,1.5*s,part=ks[0],join=False)
            place('calathea_orbifolia_01',(.02,.02,h*.86),130,1.25*s,part=ks[1],join=False)
        elif kind=='anturium':
            ks=sorted(asset('anthurium_botany_01',False),key=lambda q:-asset('anthurium_botany_01',False)[q]['dim'][2]); place('anthurium_botany_01',(0,0,h*.86),0,.95*s,part=ks[0],join=False); place('anthurium_botany_01',(0,0,h*.86),150,.8*s,part=ks[1],join=False)
        elif kind=='paproc':
            ks=list(asset('fern_02',False)); place('fern_02',(0,0,h*.9),0,.8*s,part=ks[0],join=False)
    return g.at(x,y,z,rot)
_PA={}
def _pach(z,s):
    """pień + liście jednej rośliny w jednym układzie współrzędnych"""
    if not _PA:
        b4=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{R}/models/pachira_aquatica_01/pachira_aquatica_01.gltf'); new=[o for o in bpy.data.objects if o not in b4]; bpy.context.view_layer.update(); best=None
        for v in 'abcd':
            pr=[o for o in new if o.type=='MESH' and o.name.split('.')[0].endswith('_'+v)]; mz=max((o.matrix_world@Vector(c)).z for o in pr for c in o.bound_box)
            if best is None or mz>best[0]: best=(mz,pr)
        bark=next(o for o in best[1] if 'bark' in o.name); cs=[bark.matrix_world@v.co for v in bark.data.vertices]; zl=min(c.z for c in cs); lo=[c for c in cs if c.z<zl+.05]; c0=Vector((sum(c.x for c in lo)/len(lo),sum(c.y for c in lo)/len(lo),zl))
        for o in best[1]: me=o.data.copy(); me.transform(Matrix.Translation(-c0)@o.matrix_world); _PA[o.name.split('.')[0]]=me
        for o in new: bpy.data.objects.remove(o)
    for k,me in _PA.items(): o=bpy.data.objects.new(k,me); o.location=(0,0,z); o.scale=(s*.92,)*3; link(o)
def tap(x,y,z,h=.34,reach=.2,rot=0,mat='czarny_metal'):
    with Group('Bateria') as g:
        cyl('Baza',.026,0,.03,0,0,mat); R_=reach/2; pts=[(0,0,.02),(0,0,h-R_)]+[(0,-R_+R_*math.cos(a),h-R_+R_*math.sin(a)) for a in [pi*i/14 for i in range(1,15)]]+[(0,-reach,h-R_-.05)]; tube('Wylewka',pts,.012,mat,16); tube('Uchwyt',[(.02,0,.06),(.075,0,.085)],.007,mat)
    return g.at(x,y,z,rot)
def wc(mat='porcelana'):
    """miska podwieszana, tył y=0, w stronę -y"""
    with Group('WC') as g:
        rg=[]
        for z,a,b,cy in ((.10,.09,.12,-.16),(.14,.13,.19,-.20),(.24,.165,.25,-.265),(.34,.178,.268,-.27),(.385,.18,.27,-.27),(.40,.178,.268,-.27)): rg.append(sel(0,cy,a,b,z,2.5))
        rg+= [sel(0,-.285,.145,.215,.40,2.3),sel(0,-.285,.135,.20,.36,2.3),sel(0,-.27,.10,.14,.22,2.2),sel(0,-.25,.05,.06,.17,2)]
        loft('Miska',rg,mat); loft('Deska',[sel(0,-.262,.182,.262,.405,2.5),sel(0,-.262,.185,.265,.41,2.5),sel(0,-.262,.185,.265,.425,2.5),sel(0,-.262,.178,.258,.432,2.5)],'bialy_lakier'); box('Przycisk',-.12,.12,-.012,0,.95,1.10,'czarny_polysk',bev=.004); box('Przycisk_maly',-.11,-.005,-.016,-.01,.965,1.085,'czarny',bev=.003); box('Przycisk_maly',.005,.11,-.016,-.01,.965,1.085,'czarny',bev=.003)
    return g
def basin(x,y,z,a=.25,b=.18,h=.13,mat='porcelana'):
    o=loft('Umywalka',[sel(0,0,a*.72,b*.72,0),sel(0,0,a*.9,b*.9,h*.35),sel(0,0,a,b,h),sel(0,0,a*.965,b*.95,h+.003),sel(0,0,a*.93,b*.91,h-.005),sel(0,0,a*.84,b*.82,h*.45),sel(0,0,a*.6,b*.6,h*.2),sel(0,0,a*.1,b*.1,h*.15)],mat); o.location=(x,y,z); cyl('Korek',.022,z+h*.15,z+h*.15+.006,x,y,'czarny_metal'); return o
def led_mirror(w,h,loc,rot):
    with Group('Lustro_LED') as g:
        if 'lustro' not in M: plain('lustro',(.92,.92,.92),.0,metal=1)
        box('Podswietlenie',-w/2+.02,w/2-.02,-.022,-.004,-h/2+.02,h/2-.02,'led_slaby',bev=0); box('Lustro',-w/2,w/2,-.03,-.024,-h/2,h/2,'lustro',bev=.001)
    return g.at(*loc,rot)
def towel(x,y,z,w=.45,h=.55,rot=0,mat='len_bialy',d=.05):
    vs=[];n=18;k=24
    for i in range(n+1):
        u=i/n
        for j in range(k+1):
            t=j/k; a=pi*min(1,max(0,(t-.46)/.08)); yy=-d/2*math.cos(a) if .46<t<.54 else (-d/2 if t<=.46 else d/2); L=h if t<.5 else h*.88; zz=-(abs(t-.5)-.04)/.46*L if abs(t-.5)>.04 else .025*math.sin(a); wob=.008*math.sin(u*9+t*3)*(1-math.exp(-abs(t-.5)*8)); vs.append(((u-.5)*w,yy+wob,zz))
    b=MB(); b.mesh(vs,[(i*(k+1)+j,(i+1)*(k+1)+j,(i+1)*(k+1)+j+1,i*(k+1)+j+1) for i in range(n) for j in range(k)],mat); o=b.obj('Recznik',(0,0,0)); o.location=(x,y,z); o.rotation_euler[2]=math.radians(rot); m=o.modifiers.new('G','SOLIDIFY'); m.thickness=.007; return o
def bed(w=1.8,l=2.05,head=True,cov='len_bialy',cov2='len',name='Lozko',cushions=True,hm='tkanina_krem',key='A'):
    """głowa w stronę +y, środek w (0,0)"""
    with Group(name) as g:
        fr=soft('Rama',w+.10,l+.06,.24,(0,0,.20),hm,r=.03,puff=0,wr=.001); mt=soft('Materac',w,l,.24,(0,0,.42),'len_bialy',r=.06,puff=.02,wr=.002)
        for (x,y) in ((-w/2+.05,-l/2+.08),(w/2-.05,-l/2+.08),(-w/2+.05,l/2-.1),(w/2-.05,l/2-.1)): box('Noga',x-.025,x+.025,y-.025,y+.025,0,.10,'czarny')
        if head:
            n=max(2,round(w/.45)); s=(w+.14)/n
            for i in range(n): soft('Zaglowek',s-.004,.11,.78,(-w/2-.07+(i+.5)*s,l/2+.085,.70),hm,r=.035,puff=.02,wr=.002,seed=i)
        dv=drape('Koldra_'+key,w+.62,l*.92,(0,-l*.19),.60,[fr,mt],cov,frames=45,thick=.028,seed=3,res=.038)
        if w>1.2: drape('Narzuta_'+key,w+.84,.90,(0,-l*.33),.70,[fr,mt,dv],cov2,frames=50,thick=.014,seed=5,res=.035,outer=.022)
        np_=2 if w>1.2 else 1
        for i in range(np_):
            x=(i-(np_-1)/2)*w*.47; pillow('Poduszka_spanie',.68 if np_==2 else .62,.46,.17,(x,l/2-.20,.70),'len_bialy',(1.02,0,0),seed=i+1)
            if cushions: pillow('Poduszka_spanie',.66 if np_==2 else .6,.44,.16,(x+.01,l/2-.37,.68),cov2,(.86,0,.03*(i-.5)),seed=i+3)
        if cushions and np_==2: pillow('Poduszka_ozd',.58,.32,.14,(0,l/2-.55,.645),'len_rdza',(.95,0,.02),seed=8)
    return g
def garment(x,y,z,L,col,seed,w=.44):
    vs=[];n=28;k=12; rg=random.Random(seed)
    for j in range(k+1):
        t=j/k; hw=(w/2)*(.25+.75*min(1,(t/.10))**.5) if t<.1 else w/2*(1+.08*t); th=.022+.02*t
        for i in range(n): a=2*pi*i/n; r=1+.22*math.sin(a*6+seed)*t; vs.append((math.cos(a)*th*r,math.sin(a)*hw,-t*L))
    b=MB(); b.mesh(vs,[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n) for j in range(k) for i in range(n)],col); o=b.obj('Ubranie',(0,0,0)); o.location=(x,y,z); return o
def hangers(x0,x1,y,z,seed,Ls=(.8,1.15)):
    rg=random.Random(seed); x=x0; cs=['len_bialy','len','len_szary','tkanina_grafit','len_granat','len_oliwka','len_rdza','tkanina_krem','len_blekit']
    while x<x1: garment(x,y,z-.06,rg.uniform(*Ls),cs[rg.randrange(len(cs))],rg.randrange(99)); tube('Wieszak',[(x,y,z-.06),(x,y,z+.012)],.002,'chrom',6); x+=rg.uniform(.055,.085)
def teddy(x,y,z,rot=0,s=1):
    with Group('Mis') as g:
        for (r,p,q) in ((.11,(0,0,.11),(1,.9,1.05)),(.085,(0,-.01,.285),(1,.95,.95)),(.032,(-.065,0,.355),(1,.6,1)),(.032,(.065,0,.355),(1,.6,1)),(.036,(0,-.08,.27),(1,.8,.8)),(.045,(-.12,-.04,.16),(1.5,.8,.8)),(.045,(.12,-.04,.16),(1.5,.8,.8)),(.05,(-.07,-.12,.05),(.9,1.5,.9)),(.05,(.07,-.12,.05),(.9,1.5,.9))): sphere('Mis',r,p,'teddy',24,q)
        for xx in (-.03,.03): sphere('Oko',.008,(xx,-.085,.305),'czarny_polysk',12)
        sphere('Nos',.011,(0,-.113,.278),'czarny',12,(1.3,1,1))
    return g.at(x,y,z,rot,s)
def toilet_paper(x,y,z,rot):
    with Group('Papier') as g: o=cyl('Rolka',.055,0,.10,0,0,'bialy_mat'); o.rotation_euler=(0,pi/2,0); o.location=(-.05,-.08,0); tube('Uchwyt',[(-.07,0,.0),(-.07,-.08,0),(.07,-.08,0)],.006,'czarny_metal')
    return g.at(x,y,z,rot)
# =====================================================================
def kuchnia():
    use('20_Kuchnia'); fr='szalwia'
    # ciąg dolny pod oknami (front w stronę +y)
    ws=[(1.02,.6,(1,1,1)),(1.62,.9,(1,2,2)),(2.52,.9,(1,2,2)),(3.42,.6,(1,)),(4.02,.9,(1,2,2)),(4.92,.6,(1,)),(5.52,.9,(1,)),(6.42,.68,(1,))]
    for x,w,r in ws: cab(w,.87,.60,fr,cols=2 if (w>.8 and r==(1,)) else 1,rows=r).at(x+w,.40,0,180)
    sx0,sx1,sy0,sy1=5.60,6.30,.50,.90
    for a in ((.40,sx0,.40,1.02),(sx1,7.10,.40,1.02),(sx0,sx1,.40,sy0),(sx0,sx1,sy1,1.02)): box('Blat',*a,.87,.90,'marmur',bev=.002,rnd=False)
    box('Blat_bok',.40,1.02,1.02,1.70,.87,.90,'marmur',rnd=False); cab(.68,.87,.60,fr,rows=(1,)).at(.40,1.70,0,90) if False else box('Szafka_narozna',.40,1.0,.42,1.70,.0,.87,fr)
    for a in ((sx0,sx0+.006,sy0,sy1),(sx1-.006,sx1,sy0,sy1),(sx0,sx1,sy0,sy0+.006),(sx0,sx1,sy1-.006,sy1)): box('Zlew',*a,.66,.899,'czarny_metal',bev=0)
    box('Zlew_dno',sx0,sx1,sy0,sy1,.655,.663,'czarny_metal',bev=0); cyl('Odplyw',.045,.663,.668,5.95,.70,'stal'); tap(5.95,.46,.90,.38,.22,180)
    # panel i szafki górne
    box('Panel_marmur',1.79,5.68,.398,.412,.90,1.50,'marmur',bev=0,rnd=False)
    for i in range(6): cab(.62,.92,.34,'dab',rows=(1,),z0=.0,plinth=False,groove=False,name='Szafka_gorna').at(1.88+.62*(i+1),.40,1.50,180)
    box('LED_podszafkowy',1.95,5.5,.66,.68,1.492,1.499,'led',bev=0); light('Swiatlo_podszafkowe','AREA',(3.72,.6,1.47),26,3.5,(1,.89,.76),size_y=.04)
    # słupek z AGD (front +x)
    y=1.72
    for i,k in enumerate(('lod','lod','piek','spiz')):
        if k=='piek':
            cab(.62,.62,.62,'dab',rows=(1,1)).at(.40,y,0,90); cab(.62,2.5,.62,'dab',rows=(1,),z0=1.68,plinth=False).at(.40,y,0,90)
            box('Korpus_AGD',.42,1.0,y,y+.62,.62,1.68,'czarny'); 
            for z0,z1,n in ((.63,1.22,'Piekarnik'),(1.23,1.67,'Ekspres_mikrofala')):
                box(n,1.0,1.022,y+.012,y+.608,z0,z1,'czarny_polysk',bev=.003); tube('Uchwyt_AGD',[(1.022,y+.08,z1-.10),(1.052,y+.08,z1-.10),(1.052,y+.54,z1-.10),(1.022,y+.54,z1-.10)],.008,'stal'); box('Panel_LED',1.0221,1.0228,y+.25,y+.37,z1-.055,z1-.03,'led_zimny',bev=0)
        else: cab(.62,2.5,.62,'dab',rows=(1,) if k=='lod' else (1.2,1),groove=False).at(.40,y,0,90)
        y+=.62
    box('Blenda',.40,1.02,1.70,4.26,2.5,2.9,'farba',bev=0)
    # wyspa
    with Group('Wyspa') as g:
        for i in range(3): cab(.80,.87,.62,fr,rows=(1,2,2),name='Szuflady').at(-1.2+.8*(i+1),.02-.0,0,180) if False else cab(.80,.87,.62,fr,rows=(1,2,2),name='Szuflady').at(-1.2+.8*i,.14,0,0)
        box('Plecy_wyspy',-1.2,1.2,.14,.16,.0,.87,'dab',grain=2)
        mb=MB()
        for i in range(60): mb.box(-1.2+i*.04+.004,-1.2+(i+1)*.04-.008,.16,.178,.02,.865,'dab',grain=2,off=(RNG.random(),RNG.random()))
        mb.obj('Lamele_wyspy')
        box('Blat_wyspy',-1.25,1.25,-.52,.52,.87,.91,'marmur',bev=.003); box('Bok_wyspy',-1.25,-1.21,-.52,.52,0,.87,'marmur',bev=.003); box('Bok_wyspy',1.21,1.25,-.52,.52,0,.87,'marmur',bev=.003)
        box('Plyta_indukcyjna',-.40,.40,-.44,.02,.9101,.915,'czarny_polysk',bev=.002)
        for (x,yy,r) in ((-.22,-.32,.09),(-.22,-.10,.08),(.22,-.32,.08),(.22,-.10,.10)): tube('Pole',[(x+r*math.cos(a),yy+r*math.sin(a),.9153) for a in [2*pi*q/48 for q in range(48)]],.0006,'plastik_szary',6,closed=True)
    g.at(3.95,2.85,0)
    st=stool().at(3.15,3.55,0,175)
    st.dup(3.95,3.57,0,182); st.dup(4.75,3.54,0,190)
    # okap sufitowy i lampa liniowa
    box('Okap_sufitowy',3.35,4.55,2.35,3.0,2.86,2.90,'bialy_lakier',bev=.003); box('Okap_szczelina',3.45,4.45,2.45,2.9,2.855,2.861,'czarny_polysk',bev=0)
    with Group('Lampa_liniowa') as g:
        box('Profil',-.95,.95,-.02,.02,0,.05,'czarny',bev=.003); box('LED',-.94,.94,-.016,.016,-.002,0,'led',bev=0)
        for x in (-.8,.8): tube('Linka',[(x,0,.05),(x,0,1.02)],.0012,'czarny',6)
        light('Swiatlo_wyspa','AREA',(0,0,-.01),30,1.85,(1,.89,.76),size_y=.03)
    g.at(3.95,3.18,1.88)
    # drobiazgi
    t=.90
    place('wooden_cutting_board',(2.25,.62,t),8); place('ceramic_vase_04',(1.3,.62,t),0,.9); place('jug_01',(4.9,.66,t),40,.8)
    with Group('Czajnik') as g: lathe('Korpus',[(.075,0),(.08,.01),(.078,.10),(.055,.19),(.05,.2),(.01,.215)],(0,0,0),'czarny_metal',32); tube('Ucho',[(0,.06,.18),(0,.13,.17),(0,.135,.08),(0,.082,.04)],.010,'czarny'); tube('Dziobek',[(0,-.065,.10),(0,-.12,.16)],.012,'czarny_metal')
    g.at(2.75,.68,t,140)
    with Group('Ekspres') as g:
        box('Korpus',-.12,.12,-.05,.20,0,.34,'czarny',bev=.012); box('Glowica',-.12,.12,-.20,0,.22,.34,'czarny',bev=.012); box('Tacka',-.11,.11,-.20,-.05,0,.025,'stal',bev=.003); cyl('Dysza',.018,.17,.22,0,-.12,'stal'); lathe('Filizanka',[(.022,0),(.036,.055),(.033,.055),(.02,.006)],(0,-.12,.026),'porcelana',24,cap=False); box('Wyswietlacz',-.05,.05,-.2015,-.20,.265,.305,'led_zimny',bev=0)
    g.at(4.45,.66,t,180)
    with Group('Noze') as g:
        box('Blok',-.05,.05,-.07,.07,0,.20,'orzech',bev=.006)
        for i in range(5): box('Trzonek',-.035+i*.0165,-.024+i*.0165,-.02,.005,.19,.29,'czarny',bev=.003)
    g.at(3.35,.58,t,175); 
    for i,(x,h,r) in enumerate(((3.62,.20,.045),(3.74,.16,.045),(3.85,.12,.045))): cyl('Pojemnik',r,t,t+h,x,.52,'szklo',28); cyl('Zawartosc',r*.93,t+.005,t+h*.7,x,.52,('len','zwir','ziemia')[i] if False else ('tkanina_krem','len_rdza','orzech')[i],28); cyl('Wieczko',r,t+h,t+h+.018,x,.52,'dab',28)
    place('wooden_bowl_01',(4.75,2.95,.91),20,1.1)
    for i in range(7): a=i*2.1; place('lemon',(4.75+.065*math.cos(a)*(i>0),2.95+.065*math.sin(a)*(i>0),.945+.03*(i%2)),i*50,.95,tilt=(1.3,i))
    place('wine_bottles_01',(1.18,1.35,t),80,1,part=[k for k in asset('wine_bottles_01',False)][0],join=False); place('wine_bottles_01',(1.16,1.47,t),0,1,part=[k for k in asset('wine_bottles_01',False)][2],join=False)
    for i in range(3): lathe('Kieliszek',[(.034,0),(.034,.002),(.004,.006),(.0035,.085),(.02,.10),(.038,.14),(.036,.20)],(3.05+.1*i,2.98+.03*(i%2),.91),'szklo',28,cap=False)
    place('potted_plant_04',(6.85,.66,t),0,1.1)
    for i in range(3): food=place('food_apple_01',(5.25+.07*i,.62+.05*(i%2),t),i*70,.9)
    curtain
    spots([(1.9,1.5),(3.3,1.5),(4.7,1.5),(6.1,1.5),(1.9,3.7),(6.1,2.6),(6.1,3.7)],C1,24)
def jadalnia():
    use('21_Jadalnia'); cx,cy=5.0,6.05
    with Group('Stol') as g:
        prism('Blat',rrect(0,0,2.5,1.05,.08),.715,.75,'dab',bev=.006); 
        for s in (-1,1):
            for q in (-1,1): tube('Noga',[(s*.95,q*.12,.71),(s*1.0,q*.40,0)],.022,'czarny_metal')
            box('Lacznik',s*.95-.03,s*.95+.03,-.35,.35,.70,.715,'czarny_metal')
    g.at(cx,cy,0)
    for m in (M['dab'],): pass
    c=chair_dining().at(cx-.78,cy-.72,0,183)
    for x in (0,.78): c.dup(cx+x,cy-.73,0,178+5*x)
    for x in (-.78,0,.78): c.dup(cx+x,cy+.72,0,2-4*x)
    c.dup(cx-1.55,cy,0,90); c.dup(cx+1.55,cy+.02,0,-88)
    for x in (-.7,0,.7): place('modern_ceiling_lamp_01',(cx+x,cy,1.62),0,.72); tube('Przewod',[(cx+x,cy,1.62+.66),(cx+x,cy,C1)],.0025,'czarny',8); cyl('Rozeta',.05,C1-.02,C1,cx+x,cy,'czarny'); light('Swiatlo_zwis','POINT',(cx+x,cy,1.60),14,.10,(1,.82,.62))
    for (x,y) in [(cx+a,cy+b) for a in (-.78,0,.78) for b in (-.36,.36)]:
        s=1 if y<cy else -1
        cyl('Podkladka',.18,.7505,.7535,x,y,'len_szary',40,bev=0); lathe('Talerz',[(.07,0),(.13,.012),(.135,.016),(.128,.016),(.07,.006),(.0001,.006)],(x,y,.754),'porcelana',44,cap=False); lathe('Talerzyk',[(.05,0),(.09,.01),(.088,.013),(.05,.006),(.0001,.006)],(x,y,.762),'porcelana',40,cap=False)
        for k,dx in (('w',-.17),('n',.165)): box('Sztucce',x+dx-.007,x+dx+.007,y-.10,y+.10,.754,.757,'stal',bev=.0015)
        lathe('Szklanka',[(.030,0),(.034,.10),(.032,.10),(.028,.006),(.0001,.006)],(x+.16,y+s*.17,.75),'szklo',26,cap=False)
    place('ceramic_vase_02',(cx,cy,.75),0,.85)
    for i in range(9): a=i*.7; tube('Galazka',[(cx+.01*math.cos(a),cy+.01*math.sin(a),.85),(cx+.07*math.cos(a),cy+.07*math.sin(a),1.1),(cx+.17*math.cos(a),cy+.17*math.sin(a),1.22+.05*(i%3))],.0016,'kora',5); sphere('Paczek',.014,(cx+.17*math.cos(a),cy+.17*math.sin(a),1.23+.05*(i%3)),'bialy_mat',12,(1,1,1.5))
    # komoda i obrazy na ścianie holu
    cab(1.8,.74,.42,'orzech',cols=3,rows=(1,),z0=.16,plinth=False,name='Komoda').at(1.62,4.55,0,90)
    for (x,y) in ((1.7,4.62),(1.98,4.62),(1.7,6.25),(1.98,6.25)): box('Noga',x-.015,x+.015,y-.015,y+.015,0,.16,'czarny')
    picture(.75,1.0,'obraz_1',(1.622,5.0,1.62),90); picture(.75,1.0,'obraz_2',(1.622,5.88,1.62),90); tablelamp(1.83,4.75,.74,1.1); place('ceramic_vase_01',(1.83,6.1,.74),30,.9); stack(1.83,5.5,.74,3,4,90)
    plant(7.75,4.72,0,'pachira',1.05)
    rail('y',7.93,4.45,7.0,C1); curtain('Firana','y',7.98,4.5,6.95,.02,C1-.02,'firana'); curtain('Zaslona','y',7.90,4.42,4.72,.02,C1-.02,'zaslona',5); 
    spots([(2.6,5.0),(2.6,7.0),(7.3,5.2),(7.3,7.0),(3.4,8.2),(5.0,8.0)],C1,22)
def salon():
    use('22_Salon')
    # ściana TV: lamele orzechowe + marmur
    mb=MB()
    for i in range(23): mb.box(4.72,4.745,9.05+i*.042,9.05+i*.042+.027,0,2.9,'orzech',grain=2,off=(RNG.random(),RNG.random()))
    for i in range(23): mb.box(4.72,4.745,11.12+i*.042,11.12+i*.042+.027,0,2.9,'orzech',grain=2,off=(RNG.random(),RNG.random()))
    mb.obj('Lamele_TV'); box('Podklad_lameli',4.72,4.724,9.0,12.1,0,2.9,'czarny',bev=0); box('Panel_TV',4.72,4.75,10.02,11.10,.0,2.9,'marmur_czarny',bev=.002) if False else box('Panel_TV',4.72,4.75,10.03,11.10,0,2.9,'marmur_czarny',bev=.002)
    box('Telewizor',4.755,4.785,9.84,11.29,1.02,1.85,'czarny',bev=.004); box('Ekran',4.7851,4.786,9.848,11.282,1.03,1.842,'ekran',bev=0)
    place('modern_wooden_cabinet',(5.02,10.56,0),90); box('Soundbar',4.90,4.98,10.1,11.0,.69,.75,'czarny',bev=.01); plant(5.02,11.55,.68,'anturium',.55); stack(5.02,9.62,.685,4,7,80)
    sofaL().at(8.75,10.35,0,-90)
    drape
    fur_rug(7.0,10.4,2.5,3.25,.0,'krem'); place('coffee_table_round_01',(6.95,10.35,.02),20,.85); stack(6.80,10.25,.437,2,12,20); place('ceramic_vase_03',(7.15,10.50,.437),15,.55); place('wooden_bowl_01',(6.95,10.05,.437),0,.7)
    lathe('Kubek',[(.03,0),(.038,.08),(.035,.08),(.028,.006),(.0001,.006)],(7.22,10.22,.437),'porcelana',26,cap=False)
    place('mid_century_lounge_chair',(7.15,8.05,0),188); armchair().at(11.35,8.9,0,-55); g=armchair().at(11.25,10.75,0,-130)
    with Group('Stolik_boczny') as s: cyl('Blat',.24,.50,.52,0,0,'marmur',40); cyl('Noga',.018,.01,.5,0,0,'czarny_metal'); cyl('Stopa',.15,0,.012,0,0,'czarny_metal',36)
    s.at(11.65,9.85,0); s.dup(6.25,7.75,0); stack(11.65,9.85,.52,2,9,30); place('potted_plant_04',(6.25,7.75,.52),0,.8)
    floorlamp(12.0,7.75+.1,0) if False else floorlamp(9.0,11.3,0)
    # kominek na ścianie wschodniej
    box('Kominek_lewy',12.0,12.3,9.15,9.45,0,2.9,'marmur_czarny',bev=.003); box('Kominek_prawy',12.0,12.3,11.1,11.4,0,2.9,'marmur_czarny',bev=.003); box('Kominek_dol',12.0,12.3,9.45,11.1,0,.42,'marmur_czarny',bev=.003); box('Kominek_gora',12.0,12.3,9.45,11.1,1.02,2.9,'marmur_czarny',bev=.003); box('Palenisko',12.27,12.3,9.45,11.1,.42,1.02,'czarny',bev=0); box('Palenisko_dno',12.0,12.3,9.45,11.1,.415,.425,'czarny_metal',bev=0); box('Szyba_kominek',12.0,12.005,9.45,11.1,.42,1.02,'szyba',bev=0)
    if 'ogien' not in M: plain('ogien',(0,0,0),1,emit=(1,.33,.06),estr=26)
    rg=random.Random(4)
    for i in range(26): y=9.62+i*.053; h=rg.uniform(.12,.34); lathe('Plomien',[(.004,0),(.021,h*.22),(.015,h*.55),(.0005,h)],(12.14+rg.uniform(-.03,.03),y,.45),'ogien',10,rot=(rg.uniform(-.1,.1),rg.uniform(-.1,.1),0))
    light('Swiatlo_ogien','AREA',(12.12,10.27,.6),22,1.3,(1,.42,.14),rot=(0,pi/2,0),size_y=.3)
    picture(1.1,1.45,'obraz_3',(12.0,10.27,1.95),-90)
    fur_rug(10.9,9.8,2.0,2.5,0,'szary'); plant(8.95,7.75,0,'pachira',1.15); plant(5.0,8.55,0,'calathea',.9,'donica') if False else plant(11.95,11.15-.0,0,'calathea',.01) if False else None
    for (u0,u1) in ((9.05,12.2),): rail('x',7.55,u0,u1,C1); curtain('Firana','x',7.52,9.1,12.1,.02,C1-.02,'firana'); curtain('Zaslona','x',7.60,9.05,9.5,.02,C1-.02,'zaslona',5)
    rail('x',11.93,4.9,8.08,C1); curtain('Firana','x',11.97,5.0,8.05,.02,C1-.02,'firana'); curtain('Zaslona','x',11.88,4.85,5.25,.02,C1-.02,'zaslona',5); curtain('Zaslona','x',11.88,7.65,8.07,.02,C1-.02,'zaslona',5)
    spots([(5.6,9.6),(5.6,11.3),(7.4,9.2),(7.4,11.4),(9.4,8.4),(9.4,10.8),(11.2,8.4),(11.2,11.0)],C1,22)
    box('LED_wneka',4.95,8.0,9.0,9.02,2.885,2.9,'led_slaby',bev=0) if False else None
def gabinet():
    use('23_Gabinet')
    with Group('Biurko') as g:
        box('Blat',-.85,.85,-.40,.40,.72,.755,'dab',grain=0,bev=.004)
        for s in (-1,1): box('Noga',s*.78-.025,s*.78+.025,-.36,.36,0,.03,'czarny'); box('Noga',s*.78-.025,s*.78+.025,-.03,.03,.03,.70,'czarny'); box('Noga',s*.78-.025,s*.78+.025,-.36,.36,.69,.72,'czarny')
        cab(.42,.60,.5,'bialy_lakier',rows=(1,1,1.4),z0=.05,name='Kontenerek').at(.28,.25,0,0)
    g.at(3.2,10.75,0,180)
    with Group('Monitor') as g: box('Obudowa',-.41,.41,-.012,.02,.14,.50,'czarny',bev=.004); mb=MB(); mb.poly([(-.402,-.0125,.148),(.402,-.0125,.148),(.402,-.0125,.492),(-.402,-.0125,.492)],'ekran_dom',uv=[(0,.12),(1,.12),(1,.88),(0,.88)]); mb.obj('Obraz_monitor'); box('Stopa',-.12,.12,-.02,.16,0,.012,'czarny',bev=.003); box('Ramie',-.025,.025,.03,.05,0,.3,'czarny')
    g.at(3.2,10.55,.755,180); box('Klawiatura',2.98,3.42,10.86,10.99,.755,.768,'bialy_lakier',bev=.004); box('Mysz',2.80,2.86,10.86,10.96,.755,.785,'bialy_lakier',bev=.014); place('desk_lamp_arm_01',(2.55,10.6,.755),200,.62); stack(3.85,10.7,.755,3,21,10); place('tea_set_01',(3.72,10.98,.755),0,1,part=[k for k in asset('tea_set_01',False) if 'cup_small_01' in k][0],join=False)
    office_chair().at(3.15,11.45,0,175-180+180-5)
    for y in (9.72,10.82): place('wooden_display_shelves_01',(4.40,y,0),180)
    for q,yc in enumerate((9.72,10.82)):
        for c,dy in enumerate((-.345,0,.345)):
            for r,zz in enumerate((.405,.795,1.175)):
                if (q*9+c*3+r)%5==4: place(('ceramic_vase_04','ceramic_vase_02')[c%2],(4.38,yc+dy,zz),40*c,.75); continue
                with Group('Ksiazki') as g: books(0,.285,0,0,.25,seed=q*9+c*3+r,fill=(1,.7,.85)[(c+r)%3])
                g.at(4.27,yc+dy+.142,zz,-90)
    place('modern_arm_chair_01',(2.25,9.85,0),215) if False else None
    for i in range(3): picture(.42,.56,('obraz_2','obraz_3','obraz_1')[i],(1.622,10.1+i*.52,1.6),90,pp=.03)
    plant(1.95,11.75,0,'pachira',.9); box('Dywan',2.0,4.1,9.7,11.9,0,.012,'dywan_szary',bev=.005); rail('x',11.93,2.0,4.3,C1); curtain('Zaslona','x',11.93,2.0,2.3,.02,C1-.02,'len',4); curtain('Zaslona','x',11.93,3.95,4.25,.02,C1-.02,'len',4); spots([(2.4,10.0),(3.8,10.0),(2.4,11.3),(3.8,11.3)],C1,20)
def hol():
    use('24_Hol_schody')
    # schody
    X=((-1.32,-.34),(-2.40,-1.42)); st=.17; tr=.27; y0=8.70; yl=y0+9*tr
    for f,(xa,xb) in enumerate(X):
        prof=[]; base=0 if f==0 else 1.7; s=1 if f==0 else -1; ys=y0 if f==0 else yl
        for i in range(10 if f==0 else 10): 
            y=ys+s*i*tr; prof+=[(y,base+i*st),(y,base+(i+1)*st-.04)]
        end=(ys+s*9*tr,base+10*st-.04); pr=prof[:-1]+[end]
        pr+= [(ys+s*9*tr,base+9*st-.22),(ys+s*tr*.9,base-.0 if f==0 else base-.02-.0)] if f==0 else [(ys+s*9*tr,base+9*st-.22),(ys,base-.20)]
        mb=MB(); mb.poly([(xa,p[0],p[1]) for p in pr],'farba'); mb.poly([(xb,p[0],p[1]) for p in pr],'farba')
        for a,b in zip(pr,pr[1:]+pr[:1]): mb.poly([(xa,a[0],a[1]),(xb,a[0],a[1]),(xb,b[0],b[1]),(xa,b[0],b[1])],'farba')
        mb.obj('Bieg_schodow')
        for i in range(9): y=ys+s*i*tr; box('Stopien_dab',xa,xb,min(y-s*.03,y+s*tr),max(y-s*.03,y+s*tr),base+(i+1)*st-.04,base+(i+1)*st,'dab',grain=0,bev=.005); box('LED_stopien',xa+.1,xb-.1,min(y-s*.012,y-s*.006),max(y-s*.012,y-s*.006),base+(i+1)*st-.046,base+(i+1)*st-.041,'led_slaby',bev=0)
    box('Spocznik',-2.4,-.34,yl-.03 if False else yl,12.1,1.66,1.70,'dab',grain=0,bev=.004); box('Spocznik_plyta',-2.4,-.34,yl,12.1,1.46,1.66,'farba',bev=0); box('Prog_gorny',-2.40,-1.42,8.64,8.72,F2-.04,F2+.001,'dab',grain=0)
    def gl(x,ya,za,yb,zb,h=.92):
        mb=MB()
        for dx in (0,.012): mb.poly([(x+dx,ya,za),(x+dx,yb,zb),(x+dx,yb,zb+h),(x+dx,ya,za+h)],'szklo')
        mb.obj('Balustrada_szklo'); tube('Porecz',[(x+.006,ya,za+h),(x+.006,yb,zb+h)],.019,'czarny_metal',14)
    gl(-1.345,y0-.02,.06,yl,1.72); gl(-1.409,yl,1.78,y0,3.42); gl(-2.0,0,0,0,0) if False else None
    mb=MB(); mb.poly([(-1.42,8.66,F2-.1),(-.32,8.66,F2-.1),(-.32,8.66,F2+1.0),(-1.42,8.66,F2+1.0)],'szklo'); mb.obj('Balustrada_gora'); tube('Porecz',[(-1.42,8.66,F2+1.0),(-.32,8.66,F2+1.0)],.019,'czarny_metal',14)
    # garderoba wnękowa, ławka, konsola
    cab(1.1,2.6,.60,'dab',cols=2,rows=(1,),handle=True,name='Szafa_wneka').at(1.5,4.42,0,180)
    with Group('Lawka') as g:
        box('Siedzisko',0,1.3,0,.38,.40,.45,'dab',grain=0,bev=.004); soft('Poducha',1.28,.36,.06,(.65,.19,.48),'len_szary',r=.025,puff=.008)
        for x in (.05,1.25): box('Noga',x-.02,x+.02,.02,.36,0,.40,'czarny')
        for i in range(2): box('Pudelko',.1+i*.58,.6+i*.58,.03,.34,.02,.24,'len',bev=.01)
    g.at(.42,5.05,0,0) if False else g.at(.0,6.02,0,0) if False else g.at(-.05,6.03,0,0)
    o=box('Panel_wieszak',-.05,1.25,6.0,6.02,0,.001,'dab') if False else None
    with Group('Konsola') as g:
        box('Blat',-.6,.6,-.32,0,.80,.83,'dab',grain=0); 
        for x in (-.57,.57): box('Noga',x-.012,x+.012,-.31,-.01,0,.80,'czarny'); 
        box('Polka',-.57,.57,-.30,-.02,.20,.215,'czarny')
    g.at(1.5,9.05,0,-90); M.get('lustro') or plain('lustro',(.92,.92,.92),0,metal=1)
    o=cyl('Lustro_okragle',.42,0,.02,0,0,'lustro',64); o.rotation_euler=(0,-pi/2,0); o.location=(1.498,9.05,1.62); tube('Rama_lustra',[(1.487,9.05+.42*math.cos(a),1.62+.42*math.sin(a)) for a in [2*pi*q/72 for q in range(72)]],.012,'czarny',10,closed=True)
    place('ceramic_vase_01',(1.33,8.65,.83),0,.8); tablelamp(1.33,9.5,.83,.95); stack(1.34,9.12,.83,2,31,90); place('wicker_basket_01',(1.33,8.8,.216),90,.9)
    box('Chodnik',-1.9,1.2,6.75,7.75,0,.011,'dywan_szary',bev=.005); box('Wycieraczka',-1.95,-.85,6.05,6.6,0,.012,'guma',bev=.004); plant(-2.08,8.62,0,'pachira',.8)
    with Group('Zyrandol') as g:
        for i,(x,y,z) in enumerate(((0,0,0),(.28,.16,.35),(-.24,.2,.6))): sphere('Klosz',.11,(x,y,z),'kula_sw',32); tube('Przewod',[(x,y,z+.11),(x,y,2.5)],.002,'czarny',6)
        light('Swiatlo_hol','POINT',(0,.1,.3),45,.14,(1,.89,.76))
    g.at(-1.37,10.0,3.55)
    spots([(-1.6,6.6),(-.2,6.6),(1.0,6.6),(-1.6,8.0),(-.2,8.0),(1.0,8.0),(.9,5.3),(.6,9.4)],C1,20)
    picture(.7,.94,'obraz_3',(-2.398,7.98,1.72),90)
def wc_room():
    use('25_WC'); box('Okladzina_marmur',-.2,1.5,12.08,12.1,0,1.45,'marmur_czarny',bev=0,rnd=False); box('Zabudowa',-.2,1.5,11.88,12.08,0,1.2,'marmur_czarny',bev=.002,rnd=False)
    wc().at(.95,11.88,0,0); cab(.9,.50,.42,'orzech',cols=1,rows=(1,),z0=.0,plinth=False,groove=False,name='Szafka_umyw').at(-.2,10.45,.36,90); box('Blat_umyw',-.2,.24,10.43,11.37,.86,.885,'marmur',bev=.002); basin(.03,10.9,.885,.21,.17,.12); tap(-.13,10.9,.885,.26,.15,90); led_mirror(.8,.95,(-.198,10.9,1.65),90); toilet_paper(1.5,11.45,.75,-90); plant(.1,11.98,1.2,'anturium',.45); towel(.27,11.25,.80,.28,.35,90) if False else None; spots([(.2,10.7),(1.0,10.7),(.65,11.5)],C1,16); stack(1.3,11.98,1.2,2,5,0)
    for x in (1.15,): cyl('Dyfuzor',.03,1.2,1.28,x,11.98,'szklo_przydymione')
def garaz():
    use('26_Garaz_pralnia'); z=ZG+.02
    place('covered_car',(-7.1,7.9,z),0); 
    with Group('Stol_warsztatowy') as g:
        box('Blat',0,2.0,-.62,0,.86,.91,'dab',grain=0,bev=.004)
        for x in (.05,1.95):
            for y in (-.57,-.05): box('Noga',x-.03,x+.03,y-.03,y+.03,0,.86,'grafit')
        box('Polka',.05,1.95,-.58,-.04,.25,.28,'dab',grain=0); mb=MB(); mb.box(0,2.0,-.02,-.005,1.15,1.95,'plastik_szary'); mb.obj('Tablica_narzedzi')
        for i in range(7): tube('Narzedzie',[(.2+i*.26,-.035,1.75),(.2+i*.26,-.035,1.42+.05*(i%3))],.011,('len_rdza','czarny','granat')[i%3],8); box('Glowka',.165+i*.26,.235+i*.26,-.05,-.022,1.73,1.79,'stal',bev=.003)
    g.at(-9.5,11.48,z); place('metal_tool_chest',(-9.05,11.15,z+.91),0,.9); place('ladder_sectioned_01',(-9.5,9.9,z),80,1,tilt=(0,0)); 
    for x in (-3.85,-6.3): place('steel_frame_shelves_01',(x,11.2,z),0)
    rg=random.Random(2)
    for x in (-3.85,-6.3):
        for s,zz in enumerate((.17,.66,1.16,1.66)):
            u=x-.45
            while u<x+.3: w=rg.uniform(.22,.38); h=rg.uniform(.16,.32); box('Karton',u,u+w,11.02,11.38,z+zz+.02,z+zz+.02+h,('len','plastik_szary','granat','bialy_mat')[rg.randrange(4)],bev=.008); u+=w+.04
    box('Stopien_garaz',-3.5,-2.82,6.5,7.6,z,z+.14,'gres_ciemny',bev=.004)
    for y in (7.2,9.6):
        for x in (-8.3,-4.6): box('Swietlowka',x-.65,x+.65,y-.05,y+.05,2.70,2.75,'bialy_mat'); box('Swietlowka_LED',x-.62,x+.62,y-.035,y+.035,2.696,2.70,'led_zimny',bev=0); light('Swiatlo_garaz','AREA',(x,y,2.69),45,1.2,(1,.95,.88),size_y=.08)
    for i,x in enumerate((-4.9,-4.1)):  # opony
        pass
    for k in range(4): o=lathe('Opona',[(.19,-.1),(.30,-.11),(.33,-.07),(.33,.07),(.30,.11),(.19,.1),(.19,-.1)],(-3.6,8.6,z+.12+.23*k),'guma',44,cap=False); cyl('Felga',.19,z+.05+.23*k,z+.19+.23*k,-3.6,8.6,'stal',30)
    # rower z rurek
    with Group('Rower') as g:
        for x in (-.52,.52): tube('Opona_rower',[(x+.33*math.cos(a),0,.34+.33*math.sin(a)) for a in [2*pi*q/40 for q in range(40)]],.018,'guma',8,closed=True); tube('Obrecz',[(x+.305*math.cos(a),0,.34+.305*math.sin(a)) for a in [2*pi*q/40 for q in range(40)]],.008,'stal',8,closed=True); [tube('Szprycha',[(x,0,.34),(x+.305*math.cos(2*pi*q/18),0,.34+.305*math.sin(2*pi*q/18))],.0012,'chrom',4) for q in range(18)]
        for p in (((-.05,0,.30),(-.18,0,.82)),((-.16,0,.74),(.38,0,.80)),((-.05,0,.30),(.40,0,.70)),((-.05,0,.30),(-.52,0,.34)),((-.16,0,.74),(-.52,0,.34)),((.37,0,.88),(.52,0,.34))): tube('Rama_rower',p,.016,'len_rdza' if False else 'granat',10)
        tube('Kierownica',[(.30,-.28,.96),(.36,0,.93),(.30,.28,.96)],.012,'czarny'); soft('Siodelko',.26,.13,.06,(-.19,0,.86),'czarny',r=.025,puff=.0); tube('Korba',[(-.05,-.1,.18),(-.05,.1,.42)],.009,'stal')
    g.at(-4.2,9.9,z,80)
    # pralnia
    for i,x in enumerate((-4.9,-4.25)):
        with Group('Pralka' if i==0 else 'Suszarka') as g:
            box('Obudowa',-.3,.3,-.58,0,.01,.85,'bialy_lakier',bev=.008); o=lathe('Drzwi',[(.20,0),(.215,.02),(.19,.035),(.16,.03)],(0,0,0),'chrom',44,cap=False); o.rotation_euler=(pi/2,0,0); o.location=(0,-.58,.42); o=cyl('Szyba_drzwi',.165,0,.02,0,0,'ekran',40); o.rotation_euler=(pi/2,0,0); o.location=(0,-.58,.42); box('Panel',-.28,.28,-.585,-.579,.74,.83,'czarny_polysk',bev=.002); o=cyl('Pokretlo',.03,0,.02,0,0,'chrom'); o.rotation_euler=(pi/2,0,0); o.location=(0,-.585,.785)
        g.at(x,13.63,z)
    box('Blat_pralnia',-7.9,-3.92,13.0,13.64,z+.86,z+.89,'dab',grain=0); 
    for i in range(4): cab(.6,.86,.60,'bialy_lakier',rows=(1,),handle=True).at(-7.85+i*.6,13.63,z)
    basin(-6.0,13.3,z+.89,.24,.19,.14); tap(-6.0,13.55,z+.89,.30,.18,0); place('wicker_basket_01',(-7.2,13.32,z+.89),10,1.2); towel
    cyl('Zasobnik_CWU',.30,z+.05,z+1.75,-3.5,12.05,'bialy_lakier',48,bev=.03); [tube('Rura',[(-3.62+.12*k,12.05,z+1.75),(-3.62+.12*k,12.05,2.6),(-3.62+.12*k,11.75,2.6)],.014,'mosiadz',10) for k in range(3)]
    for x in (-8.5,-6.0,-4.0): box('LED_pralnia',x-.3,x+.3,12.4,12.5,2.74,2.75,'led_zimny',bev=0); light('Swiatlo_pralnia','AREA',(x,12.45,2.73),25,.6,(1,.95,.88),size_y=.1)
def sypialnia():
    use('30_Sypialnia'); z=F2
    mb=MB()
    for i in range(63): mb.box(12.272,12.297,8.96+i*.042,8.96+i*.042+.027,z,C2,'orzech',grain=2,off=(RNG.random(),RNG.random()))
    mb.obj('Lamele_sypialnia'); box('Podklad',12.296,12.3,8.95,11.6,z,C2,'czarny',bev=0)
    bed(1.8,2.05,key='master').at(11.06,10.27,z,-90)
    for y in (9.05,11.49-.0):
        w=.42 if y<10 else .20
        y=min(y,11.36)
        cab(.44,.42,.38,'orzech',rows=(1,1),z0=.0,plinth=False,name='Szafka_nocna').at(12.26,y+.22,z+.12,-90); tablelamp(12.08,y+.05,z+.54,.95)
    stack(12.0,9.0-.08,z+.54,2,41,80)
    fur_rug(10.2,10.3,2.5,2.75-.25,z,'krem')
    with Group('Lawka_sypialnia') as g:
        soft('Siedzisko',1.4,.42,.12,(0,0,.42),'teddy',r=.05,puff=.015)
        for x in (-.58,.58): tube('Noga',[(x,-.15,.37),(x,-.15,0)],.012,'mosiadz'); tube('Noga',[(x,.15,.37),(x,.15,0)],.012,'mosiadz')
    g.at(9.65,10.27,z+.02,90)
    place('modern_arm_chair_01',(8.95,7.95,z),-150+180); plant(8.9,11.15,z,'pachira',1.0); plant(11.85,7.95,z,'calathea',.95,'donica')
    with Group('Toaletka') as g:
        box('Blat',-.6,.6,-.45,0,.72,.75,'orzech',grain=0); cab(.5,.72,.43,'orzech',rows=(1,1,1),z0=.50,plinth=False,name='Szuflada').at(-.58,0,0) if False else box('Szuflada',-.58,.58,-.44,-.01,.60,.72,'orzech',grain=0)
        for x in (-.57,.57):
            for y in (-.42,-.03): box('Noga',x-.012,x+.012,y-.012,y+.012,0,.60,'mosiadz')
    g.at(5.12,11.1,z,90); led_mirror(.7,.9,(5.122,11.1,z+1.35),90); place('ceramic_vase_04',(5.3,11.5,z+.75),0,.7); [cyl('Flakon',.02+.004*k,z+.75,z+.83+.02*k,5.28+.03*k,10.75+.07*k,('szklo_przydymione','szklo','mosiadz')[k],20) for k in range(3)]
    with Group('Puf') as g: lathe('Puf',[(.20,0),(.225,.03),(.23,.2),(.225,.37),(.19,.42),(.0001,.43)],(0,0,0),'teddy',40)
    g.at(5.85,11.1,z)
    cab(1.5,.80,.45,'orzech',cols=2,rows=(1,1,1),z0=.10,name='Komoda').at(8.05,9.0+.25,z,-90) if False else cab(1.4,.80,.42,'orzech',cols=2,rows=(1,1,1),name='Komoda').at(6.62+1.4,8.72,z,180); picture(.9,1.2,'obraz_1',(7.3,8.722,z+1.65),180); place('ceramic_vase_02',(6.95,8.95,z+.8),0,.9); tablelamp(7.75,8.95,z+.8)
    rail('x',11.93,5.3,8.08,C2); curtain('Firana','x',11.97,5.6,8.0,z+.02,C2-.02,'firana'); curtain('Zaslona','x',11.88,5.35,5.75,z+.02,C2-.02,'zaslona',5); curtain('Zaslona','x',11.88,7.68,8.06,z+.02,C2-.02,'zaslona',5)
    rail('x',7.52,10.0,12.25,C2); curtain('Firana','x',7.50,10.4,12.2,z+.02,C2-.02,'firana'); curtain('Zaslona','x',7.56,9.95,10.45,z+.02,C2-.02,'zaslona',6); rail('x',11.48,9.1,11.5,C2); curtain('Zaslona','x',11.48,9.1,9.5,z+.02,C2-.02,'zaslona',5); curtain('Firana','x',11.50,9.4,11.3,z+.02,C2-.02,'firana')
    spots([(5.9,9.7),(7.3,9.7),(5.9,11.2),(7.3,11.2),(9.2,8.4),(11.0,8.4),(9.2,10.9)],C2,18)
def garderoba():
    use('31_Garderoba'); z=F2; x0,x1=3.32,3.92
    for y in (8.74,9.58,10.42,11.26,12.06): box('Bok',x0,x1,y,y+.022,z,z+2.5,'dab',grain=2)
    for i,y in enumerate((8.762,9.602,10.442,11.282)):
        b=y+.818 if i<3 else 12.06
        for zz in (.08,2.05,2.48): box('Polka',x0,x1-.01,y,b,z+zz,z+zz+.02,'dab',grain=1)
        box('LED_szafa',x1-.03,x1-.015,y,b,z+2.042,z+2.05,'led',bev=0); box('Plecy',x0,x0+.01,y,b,z,z+2.5,'dab',grain=2)
        if i in (0,2):
            tube('Drazek',[(x0+.3,y,z+1.95),(x0+.3,b,z+1.95)],.012,'czarny_metal')
            with Group('Ubrania') as g: hangers(.05,.76,0,0,i+3,(.85,1.25))
            g.at(x0+.3,y,z+1.95,90)
            for k in range(3): box('Buty_pudelko',x0+.08,x1-.14,y+.04+.26*k,y+.27+.26*k,z+.10,z+.22+.04*(k%2),('bialy_mat','len','czarny')[k],bev=.004)
        elif i==1:
            for zz in (.5,.85,1.2,1.55): box('Polka',x0,x1-.01,y,b,z+zz,z+zz+.02,'dab',grain=1)
            for zz in (.52,.87,1.22,1.57):
                for k in range(3): h=.0; [box('Swetry',x0+.12,x1-.1,y+.03+.26*k,y+.26+.26*k,z+zz+.045*q,z+zz+.045*q+.042,('len','len_szary','len_bialy','len_granat','len_oliwka','len_rdza','tkanina_krem')[(q+k*2+int(zz*9))%7],bev=.016) for q in range(2+(k+int(zz*10))%3)]
        else:
            for q,(a,bb) in enumerate(((.1,.42),(.43,.75),(.76,1.08))): box('Szuflada',x1-.03,x1-.01,y+.003,b-.003,z+a,z+bb,'dab',grain=1)
            tube('Drazek',[(x0+.3,y,z+1.95),(x0+.3,b,z+1.95)],.012,'czarny_metal')
            with Group('Ubrania') as g: hangers(.05,.72,0,0,77,(.62,.78))
            g.at(x0+.3,y,z+1.95,90)
    cab(1.6,.9,.42,'dab',cols=2,rows=(1,1,1),name='Komoda').at(5.0,11.9,z,-90); led_mirror(.7,1.6,(4.998,10.6-.1,z+1.0),-90) if False else None; plant(4.78,10.55-.2,z+.9,'anturium',.4) if False else plant(4.78,10.5,z+.9,'anturium',.45); box('Dywan',4.0,4.55,9.2,11.6,z,z+.012,'dywan',bev=.005); spots([(4.3,9.4),(4.3,10.6),(4.3,11.6)],C2,18)
def lazienka():
    use('32_Lazienka'); z=F2
    box('Trawertyn_tyl',-.2,.9,12.085,12.1,z,C2,'trawertyn',bev=0,rnd=False); box('Trawertyn_tyl',2.5,3.2,12.085,12.1,z,C2,'trawertyn',bev=0,rnd=False); box('Trawertyn_tyl',.9,2.5,12.085,12.1,z,4.42,'trawertyn',bev=0,rnd=False); box('Trawertyn_tyl',.9,2.5,12.085,12.1,6.0,C2,'trawertyn',bev=0,rnd=False); box('Trawertyn_zach',-.2,-.185,8.72,12.085,z,C2,'trawertyn',bev=0,rnd=False); box('Trawertyn_front',-.185,.95,8.72,8.735,z,C2,'trawertyn',bev=0,rnd=False)
    # wanna wolnostojąca
    a,b=.86,.40; rg=[sel(0,0,a*.80,b*.78,0,3),sel(0,0,a*.84,b*.82,.02,3),sel(0,0,a*.92,b*.90,.25,2.9),sel(0,0,a*.99,b*.99,.53,2.8),sel(0,0,a,b,.565,2.8),sel(0,0,a*.995,b*.99,.575,2.8),sel(0,0,a*.965,b*.935,.575,2.8),sel(0,0,a*.95,b*.91,.56,2.8),sel(0,0,a*.90,b*.85,.35,2.8),sel(0,0,a*.80,b*.72,.16,2.7),sel(0,0,a*.6,b*.5,.12,2.5),sel(0,0,a*.1,b*.1,.115,2)]
    o=loft('Wanna',rg,'porcelana'); o.location=(1.68,11.45,z)
    w=sel(0,0,a*.925,b*.88,.44,2.8); mb=MB(); mb.poly([Vector(p) for p in w],'woda_tafla'); o=mb.obj('Woda',(0,0,0)); o.location=(1.68,11.45,z); place('rubber_duck_toy',(1.35,11.38,z+.415),140,.45)
    with Group('Bateria_wanna') as g: tube('Slup',[(0,0,0),(0,0,.95),(0,-.04,1.0),(0,-.22,1.0),(0,-.24,.97)],.014,'czarny_metal',16); cyl('Stopa',.05,0,.012,0,0,'czarny_metal'); box('Mieszacz',-.05,.05,-.03,.03,.70,.75,'czarny_metal',bev=.01); tube('Sluchawka',[(.06,-.03,.60),(.06,-.03,.84)],.011,'czarny_metal')
    g.at(2.72,11.45,z,-90)
    with Group('Polka_wanna') as g: box('Deska',-.07,.07,-.44,.44,0,.02,'orzech',grain=1,bev=.004); cyl('Swieca',.035,.02,.10,0,-.15,'bialy_mat'); cyl('Plomyk',.005,.11,.13,0,-.15,'led',8); cyl('Swieca',.03,.02,.07,0,-.06,'bialy_mat'); towel(0,.2,.03,.22,.18,90) if False else None
    g.at(2.0,11.45,z+.577)
    # prysznic
    box('Brodzik',-.185,.95,8.735,9.95,z,z+.012,'gres_ciemny',bev=.002,rnd=False); mb=MB()
    for dx in (0,.01): mb.poly([(.95+dx,8.95,z+.01),(.95+dx,9.95,z+.01),(.95+dx,9.95,z+2.1),(.95+dx,8.95,z+2.1)],'szklo'); mb.poly([(-.185,9.95+dx,z+.01),(.95,9.95+dx,z+.01),(.95,9.95+dx,z+2.1),(-.185,9.95+dx,z+2.1)],'szklo')
    mb.obj('Kabina_szklo'); 
    for p in ((.945,.965,8.95,9.95),(-.185,.965,9.945,9.965)): box('Profil',*p,z+2.1,z+2.115,'czarny',bev=.001); box('Profil',*p,z+.0,z+.015,'czarny',bev=.001)
    with Group('Deszczownica') as g: tube('Ramie',[(0,0,2.05),(.34,0,2.05)],.011,'czarny_metal'); cyl('Talerz',.14,2.02,2.03,.34,0,'czarny_metal',48); box('Termostat',0,.04,-.14,.14,1.05,1.10,'czarny_metal',bev=.008); tube('Rurka',[(.03,0,1.1),(.03,0,2.05)],.009,'czarny_metal'); tube('Sluchawka',[(.06,.2,1.35),(.08,.2,1.58)],.012,'czarny_metal'); tube('Waz',[(.06,.2,1.35),(.07,.22,.9),(.05,.12,.75),(.03,.06,1.05)],.006,'chrom',8)
    g.at(-.185,9.35,z); box('Odplyw_liniowy',.0,.8,8.80,8.86,z+.012,z+.015,'stal',bev=0); box('Wneka',-.184,-.18,8.85,9.0,z+1.1,z+1.5,'czarny',bev=0); [cyl('Kosmetyk',.027,z+.02,z+.2+.02*k,-.05+.08*k,8.82,('szklo_przydymione','bialy_mat','dab')[k],20) for k in range(3)]
    # umywalki
    for i in range(2): cab(.80,.46,.48,'orzech',cols=1,rows=(1,1),z0=0,plinth=False,groove=False,name='Szafka_umyw').at(3.2,10.72-.8*i+.0,z+.38,-90)
    box('Blat_umyw',2.70,3.2,9.10,10.74,z+.845,z+.87,'marmur',bev=.003); 
    for y in (9.52,10.32): basin(2.93,y,z+.87,.22,.17,.12).rotation_euler[2]=pi/2; tap(3.13,y,z+.87,.27,.16,-90)
    led_mirror(1.55,.95,(3.198,9.92,z+1.62),-90); light('Swiatlo_lustro','AREA',(3.1,9.92,z+1.62),14,1.4,(1,.87,.72),rot=(0,pi/2,0),size_y=.05)
    for k,(y,h) in enumerate(((9.92,.15),(9.84,.12),(10.02,.17))): cyl('Kosmetyk',.025,z+.87,z+.87+h,3.02,y,('szklo_przydymione','porcelana','szklo')[k],20)
    wc().at(-.185,10.75,z,90); toilet_paper(-.185,10.28,z+.72,90); plant(.25,11.75,z,'calathea',.85); place('wicker_basket_01',(2.95,11.0,z),90,1.1); [o for o in (towel(3.10,11.05,z+1.45,.45,.6,90,'len'),)]
    for k in range(7): tube('Grzejnik',[(3.16,10.82,z+1.02+k*.12),(3.16,11.30,z+1.02+k*.12)],.010,'czarny_metal',10)
    for y in (10.82,11.30): tube('Grzejnik',[(3.16,y,z+.95),(3.16,y,z+1.85)],.013,'czarny_metal',10)
    bm=box('Dywanik',1.35,2.25,10.35,10.9,z,z+.015,'dywan',bev=.006); spots([(.35,9.3),(1.7,9.5),(2.6,9.5),(.6,11.2),(1.7,11.5),(2.6,10.8)],C2,17); curtain('Firana','x',11.93+.08,.9,2.5,z+1.0,C2-.06,'firana') if False else None
def pokoj_A():
    use('33_Pokoj_dziecka'); z=F2
    for (a) in ((.0,2.6,4.4,4.406),): box('Farba_dekor',*a,z,z+1.25,'len_blekit',bev=0) if False else box('Farba_dekor',-.5,2.6,4.4,4.404,z,z+1.3,'mieta',bev=0); box('Farba_dekor',2.596,2.6,4.404,7.2,z,z+1.3,'mieta',bev=0); box('Listwa_dekor',-.5,2.596,4.4,4.412,z+1.3,z+1.325,'bialy_lakier',bev=.002); box('Listwa_dekor',2.588,2.6,4.412,7.2,z+1.3,z+1.325,'bialy_lakier',bev=.002)
    bed(.9,2.0,head=True,cov='len_blekit',cov2='tkanina_krem',key='A',hm='len').at(1.42,4.92,z,-90)
    with Group('Biurko_dziecko') as g:
        box('Blat',0,1.25,0,.58,.68,.71,'dab_jasny',grain=0)
        for x in (.04,1.21):
            for y in (.05,.53): tube('Noga',[(x,y,.68),(x,y,0)],.016,'bialy_lakier')
        box('Szuflada',.75,1.2,.03,.55,.55,.68,'bialy_lakier')
    g.at(-2.35,4.46,z); place('desk_lamp_arm_01',(-2.1,4.68,z+.71),60,.5); [cyl('Kredka',.004,z+.79,z+.88,-1.7+.012*math.cos(k),4.6+.012*math.sin(k),('len_rdza','granat','mosiadz','len_oliwka')[k%4],8) for k in range(7)]; cyl('Kubek_kredki',.03,z+.71,z+.80,-1.7,4.6,'bialy_lakier',24)
    c=chair_dining('mieta_tk').at(-1.7,5.35,z,10,.85); cab(1.8,2.3,.58,'bialy_lakier',cols=4,rows=(1,),handle=True,name='Szafa').at(-2.38,7.18,z)
    with Group('Regal_zabawki') as g:
        for x in (0,.48,.96,1.44): box('Bok',x-.01,x+.01,-.32,0,0,.92,'dab_jasny',grain=2)
        for zz in (0,.45,.90): box('Polka',-.01,1.45,-.32,0,zz,zz+.02,'dab_jasny',grain=0)
        for i in range(3): box('Pojemnik',.02+i*.48,.46+i*.48,-.31,-.02,.03,.36,('len_rdza','len','len_blekit')[i],bev=.015)
        books(.02,.44,-.25,.47,.25,seed=14,fill=.9)
    g.at(2.58,7.05,z,-90); teddy(2.38,5.95,z+.47,-90,.95); teddy(2.05,4.72,z+.62,-60,1.0); 
    for i,c in enumerate(('granat','len_rdza','mosiadz','szalwia','bialy_lakier','mieta')): box('Klocek',.2+(i%3)*.10,.28+(i%3)*.10,6.2+.03*i,6.28+.03*i,z+.02+(.08 if i>3 else 0),z+.10+(.08 if i>3 else 0),c if c!='len_rdza' else 'berb_mat',bev=.006,rot=i*.5)
    for k in range(5): lathe('Wieza',[(.02,0),(.085-.012*k,.004),(.09-.012*k,.018),(.085-.012*k,.034),(.02,.038)],(.75,6.35,z+.018+.038*k),('granat','berb_mat','mosiadz','mieta','bialy_lakier')[k],32)
    sphere('Pilka',.11,(-.3,6.45,z+.125),'len_rdza',32); cyl('Dywan_okragly',.95,z,z+.014,.3,6.1,'dywan',72); place('Ukulele_01',(2.45,6.6,z+.92),-90,1,tilt=(0,0)); picture(.55,.73,'obraz_4',(.55,4.404,z+1.75),0) if False else picture(.55,.73,'obraz_4',(1.35,4.404,z+1.85),180,frame='dab_jasny',pp=.03)
    for i in range(7): x=-.3+i*.42; 
    with Group('Lampa_chmurka') as g: [sphere('Chmurka',r,(x,y,0),'kula_sw',24) for r,x,y in ((.16,0,0),(.12,.17,.02),(.12,-.17,0),(.10,.08,.11))]; tube('Przewod',[(0,0,.1),(0,0,.55)],.002,'czarny',6); light('Swiatlo_dziecko','POINT',(0,0,-.2),30,.2,(1,.88,.72))
    g.at(.2,5.9,C2-.55); rail('x',4.52,-2.3,-.3,C2); curtain('Zaslona','x',4.56,-.62,-.28,z+.02,C2-.02,'len_blekit',5); spots([(-1.6,5.8),(1.4,5.8)],C2,16); plant(-2.1,6.35,z,'paproc',.9)
def pokoj_B():
    use('34_Pokoj_nastolatka'); z=F2
    bed(1.2,2.0,head=True,cov='len_granat',cov2='len_szary',key='B',hm='tkanina_grafit').at(3.85,5.08,z,90); 
    box('Panel_sciana',2.72,2.735,4.4,7.2,z,C2,'len_granat',bev=0) if False else box('Farba_granat',2.72,2.724,4.4,7.2,z,C2,'granat',bev=0)
    with Group('Biurko') as g:
        box('Blat',0,1.6,0,.68,.72,.75,'orzech',grain=0)
        for x in (.05,1.55): box('Noga',x-.02,x+.02,.05,.63,0,.72,'czarny')
    g.at(6.45,4.46,z)
    with Group('Laptop') as g:
        box('Baza',-.16,.16,-.11,.11,0,.014,'stal',bev=.004); box('Klawisze',-.14,.14,-.02,.08,.0141,.0148,'czarny',bev=0); o=box('Klapa',-.16,.16,-.005,.003,0,.215,'stal',bev=.003); o.location=(0,.13,.118); o.rotation_euler[0]=-.28; mb=MB(); mb.poly([(-.15,-.0055,-.1),(.15,-.0055,-.1),(.15,-.0055,.1),(-.15,-.0055,.1)],'obraz_ekran2',uv=[(0,0),(1,0),(1,1),(0,1)]); o2=mb.obj('Ekran_laptop',(0,0,0)); o2.location=(0,.13,.118); o2.rotation_euler[0]=-.28
    g.at(7.2,4.85,z+.75,180); tablelamp(7.85,4.7,z+.75,.9,'czarny_metal'); office_chair('len_szary').at(7.2,5.55,z,-10); stack(6.65,4.75,z+.75,3,51,20)
    cab(2.0,2.4,.60,'dab',cols=4,rows=(1,),handle=True,name='Szafa').at(5.3,7.18,z)
    with Group('Regal') as g:
        for zz in (0,.38,.76,1.14,1.52,1.9): box('Polka',0,.9,-.30,0,zz,zz+.02,'dab',grain=0)
        for x in (0,.88): box('Bok',x,x+.02,-.30,0,0,1.92,'dab',grain=2)
        for i,zz in enumerate((.40,.78,1.16,1.54)): books(.03+.1*(i%2),.85,-.24,zz,.26,seed=60+i,fill=(.9,.6,.85,.5)[i])
    g.at(8.08,7.1,z,-90); place('football',(7.75,6.0,z),0,1,part='football_inflated',join=False)
    o=lathe('Pufa_worek',[(.25,0),(.42,.06),(.47,.2),(.40,.42),(.24,.62),(.08,.70),(.0001,.70)],(5.55,6.15,z),'len_rdza',44,cap=False)
    for v in o.data.vertices: n_=noise.noise(v.co*3.2); v.co+=Vector((v.co.x*.14*n_,v.co.y*.14*n_,-.16*max(0,v.co.z-.2)*(1 if v.co.x>0 else .1)))
    box('Dywan',4.9,7.0,5.0,6.5,z,z+.012,'dywan_szary',bev=.005); [picture(.5,.7,('obraz_3','obraz_1')[i],(2.726,4.75+i*.66,z+1.75),90,pp=.03) for i in range(2)]; rail('x',4.52,5.9,8.05,C2); curtain('Zaslona','x',4.56,6.05,6.5,z+.02,C2-.02,'len_szary',5); curtain('Firana','x',4.50,6.5,8.0,z+1.05,C2-.02,'firana'); spots([(3.3,5.6),(4.6,5.9),(5.9,5.9),(7.3,6.0),(4.2,6.6)],C2,34)
    with Group('Gitara') as g: place('Ukulele_01',(0,0,0),0,1.0)
    g.at(5.15,7.0,z+.0,0)
def korytarz():
    use('35_Korytarz_pietro'); z=F2; box('Chodnik',-1.0,7.4,7.62,8.3,z,z+.011,'dywan',bev=.005)
    with Group('Konsola') as g:
        box('Blat',-.65,.65,-.30,0,.78,.81,'orzech',grain=0)
        for x in (-.62,.62): box('Noga',x-.012,x+.012,-.29,-.01,0,.78,'czarny')
    g.at(6.3,7.32,z,180); place('ceramic_vase_01',(5.95,7.47,z+.81),0,.85); tablelamp(6.75,7.47,z+.81,.95); stack(6.35,7.47,z+.81,2,71,0); picture(.9,1.2,'obraz_3',(6.3,7.322,z+1.75),180); picture(.6,.8,'obraz_1',(2.9,7.322,z+1.6),180); plant(7.8,7.62,z,'pachira',.95); picture(.5,.68,'obraz_2',(4.2,8.598,z+1.6),0); place('hanging_picture_frame_02',(3.0,8.59,z+1.35),0)
    spots([(-1.2,7.95),(.6,7.95),(2.4,7.95),(4.2,7.95),(6.0,7.95),(7.6,7.95)],C2,16)
def portale():
    """portale świetlne przyspieszają czyste oświetlenie wnętrz przez okna"""
    use('90_Portale'); 
    def p(x,y,z,w,h,rot): o=light('Portal','AREA',(x,y,z),1,w,(1,1,1),rot,size_y=h); o.data.cycles.is_portal=True
    N_=(-pi/2,0,0); S_=(pi/2,0,0); W_=(0,pi/2,0); E_=(0,-pi/2,0)
    p(.9,.05,1.65,1.7,1.44,(-pi/2+pi,0,0)); p(6.6,.05,1.65,1.7,1.44,(-pi/2+pi,0,0)); p(6.55,12.45,1.25,2.9,2.5,(-pi/2,0,0)); p(10.9,6.9,1.25,3.6,2.5,(pi/2,0,0)); p(10.1,11.95,1.5,1.6,2,(-pi/2,0,0)); p(8.55,5.7,1.25,2.5,2.0,(0,pi/2,0)); p(12.75,8.2,1.25,2.5,1.6,(0,pi/2,0)); p(3.1,12.45,1.65,1.6,1.5,(-pi/2,0,0))
    p(1.7,12.45,5.2,1.6,1.5,(-pi/2,0,0)); p(6.9,12.45,4.75,2.0,2.5,(-pi/2,0,0)); p(11.65,6.95,5,2.1,2.05,(pi/2,0,0)); p(12.75,8.1,5,2.05,1.6,(0,pi/2,0)); p(10.3,11.95,5.15,1.8,1.7,(-pi/2,0,0)); p(-1.65,3.95,5.25,2.3,1.5,(pi/2,0,0)); p(7.7,3.95,5.25,1.6,1.5,(pi/2,0,0)); p(-1.35,12.45,4,1,3.4,(-pi/2,0,0))
def extra_mats():
    for i in range(1,5): imgmat(f'obraz_{i}',f'{R}/art/obraz_{i}.jpg')
    imgmat('ekran_dom',f'{R}/art/ekran.jpg',1.6,.25); imgmat('obraz_ekran2',f'{R}/art/obraz_2.jpg',1.4,.25); plain('kula_sw',(.9,.9,.88),.3,emit=(1,.85,.66),estr=1.6); plain('mieta',(.50,.62,.56),.6); pbr('mieta_tk','rough_linen',.5,recolor=(.36,.50,.44),rough=(.3,.65),nor=1,sheen=.3,spec=.2); plain('berb_mat',(.45,.10,.06),.5); glass('woda_tafla',(.86,.95,.94),1.0); plain('lustro',(.92,.92,.92),0,metal=1)
def build():
    extra_mats()
    for f in (kuchnia,jadalnia,salon,gabinet,hol,wc_room,garaz,sypialnia,garderoba,lazienka,pokoj_A,pokoj_B,korytarz,portale): f(); print(f.__name__,len(bpy.data.objects),flush=True)
