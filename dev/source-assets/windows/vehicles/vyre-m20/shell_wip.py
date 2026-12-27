"""Build the intermediate M20 shell and cabin from a fresh manual N34 R2 in memory."""
import bpy,sys,hashlib
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]).resolve()
if out.exists() or out.suffix != '.blend':
    raise ValueError("Give a new output .blend path. Existing files are protected.")
if hashlib.sha256(Path(bpy.data.filepath).read_bytes()).hexdigest() != '2b05602e7fc18148a82d776f9015478a63056d28ca99269a3ec490c282e528aa':
    raise RuntimeError("The required input is the unmodified VYRE N34 R2 manual scene.")
import os,bpy,bmesh,numpy as np,sys,json,math,re
from math import *
from mathutils import Vector as V,Matrix as M,Euler
from collections import defaultdict, Counter
def getverts(ob,local=False):
    a=np.empty(3*len(ob.data.vertices),np.float32);ob.data.vertices.foreach_get('co',a);a=a.reshape(-1,3).astype(float)
    if not local:a=a@np.array(ob.matrix_world)[:3,:3].T+np.array(ob.matrix_world)[:3,3]
    return a
def tri(ob):
    me=ob.data
    me.calc_loop_triangles()
    a=np.empty(3*len(me.loop_triangles),np.int32)
    me.loop_triangles.foreach_get('vertices',a)
    return a.reshape(-1,3)

def uv(o):
    me=o.data
    for l in list(me.uv_layers):me.uv_layers.remove(l)
    layer=me.uv_layers.new(name='SurfaceUV');me.update()
    idx=np.zeros(len(me.loops),np.int32);me.loops.foreach_get('vertex_index',idx);xyz=getverts(o,True)[idx]
    faces=np.zeros(len(me.polygons)*3,np.float32);me.polygons.foreach_get('normal',faces);faces=faces.reshape(-1,3)
    length=np.empty(len(me.polygons),np.int32);me.polygons.foreach_get('loop_total',length)
    N=faces.repeat(length,axis=0);q=np.argmax(abs(N),axis=1)
    ua=(q+1)%3;va=(q+2)%3;li=np.arange(len(idx))
    t=np.ascontiguousarray(np.array([xyz[li,ua]*np.where(N[li,q]<0,-1.,1.),xyz[li,va]]).T,dtype=np.float32)
    layer.data.foreach_set('uv',t.ravel())
    me.update()

sc=bpy.context.scene
ob=bpy.data.objects
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active=None
bpy.context.preferences.filepaths.save_version=0
from pathlib import Path
from functools import lru_cache
Matrix=M
def material(name,*args,**kwargs):
    if name.startswith('E_Garnet | Candy'): return bpy.data.materials['N34_Candy_Midnight']
    return bpy.data.materials.get(re.sub(r'[^A-Za-z0-9_]+','_',name))
paint=material('E_Garnet | Candy clearcoat',(.256,.008,.022),.63,.245,.62)
trim=material('E_Ebony | Satin trim','1c1c23',.22,.31,.1)
gap=material('E_Panel gap','09090d',.02,.58)
shadow=material('E_Duct lining','111217',.01,.685)
steel=material('E_Inox','b6b9c3',.9,.245)
chrome=material('E_Mirror chrome','e4e6ee',.967,.121)
silver=material('E_Fins','888b96',.8,.31)
graph=material('E_Graphite','33363c',.48,.285,.28)
carbon=material('E_Splitter','1c1f23',.41,.295,.51)
glass=material('E_Solar blue | laminated',(.067,.119,.149),.23,.094,.36,.225)
tint=material('E_Privacy quarter',(.03,.055,.077),.18,.098,.52,.42)
clear=material('E_Optical lens',(.42,.54,.67),.22,.106,.54,.18)
black=material('E_Piano black','111219',.34,.174,.47)
lamp=material('E_Projector','314660',.65,.105,.52,1,.1)
amber=material('E_Amber prism','fd7a16',.35,.206,.58,1,.135)
dr=material('E_Garnet optics','640413',.27,.20,.64)
red=material('E_Ruby optics','dd0617',.36,.213,.6,1,.22)
white=material('E_Opal lightguide','dae9fa',.33,.241,.5,1,.51)
satin=material('E_Shadow chrome','626973',.83,.183)
headlining=material('E_Headliner','27272c',0,.87)
def span(a,b,n):return [a+i*(b-a)/n for i in range(n+1)]
def clip(x,a=0,b=1):return min(b,max(x,a))
def le(a,b,t):return a+(b-a)*t
def vs(a,b,t):return tuple(le(x,y,t) for x,y in zip(a,b))
def sp(a,p):return copysign(abs(a)**p,a)
def smooth(t):return t*t*(3-2*t)
def ga(x,d):return exp(-((x/d)**2))
def spline(data):
    # non-uniform cubic Hermite
    x=[q[0] for q in data]; ys=[q[1] for q in data]
    d=[(ys[i+1]-ys[i])/(x[i+1]-x[i]) for i in range(len(x)-1)]
    m=[d[0]]+[0 if l*r<=0 else 2*l*r/(l+r) for l,r in zip(d,d[1:])]+[d[-1]]
    @lru_cache(None)
    def f(t):
        if t<=x[0]:return ys[0]+(t-x[0])*m[0]
        if t>=x[-1]:return ys[-1]+(t-x[-1])*m[-1]
        import bisect
        i=bisect.bisect_right(x,t)-1
        h=x[i+1]-x[i];q=(t-x[i])/h
        return le(ys[i],ys[i+1],smooth(q))+h*q*(1-q)*(m[i]*(1-q)-m[i+1]*q)
    return f
def xycurve(cp,n=6):
    fs=[spline(list(enumerate(t))) for t in zip(*cp)]
    return [tuple(f(t) for f in fs) for t in span(0,len(cp)-1,n*(len(cp)-1))]
def sq(t,rx,ry,p=.5):return rx*sp(cos(t),p),ry*sp(sin(t),p)
def ring(rx,ry,p=.5,n=48):return [sq(i*tau/n,rx,ry,p) for i in range(n)]
groups=defaultdict(list)
group='Body_Surface'
def setgroup(s):
    global group
    group=s
def obj(name,me,mat):
    ob=bpy.data.objects.new(name,me)
    bpy.context.collection.objects.link(ob)
    me.materials.append(mat);groups[group].append(ob)
    return ob
def mesh(name,verts,faces,mat,flip=False,sm=True,uv=None):
    if flip: faces=[f[::-1] for f in faces]
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    if sm:m.polygons.foreach_set('use_smooth',[True]*len(faces))
    if uv:
        layer=m.uv_layers.new(name='UVMap')
        for l in m.loops:layer.data[l.index].uv=uv[l.vertex_index]
    return obj(name,m,mat)
def grid(name,rows,mat,reverse=False,loop=False,cap=False,smooth=True):
    n=len(rows[0]);k=len(rows)
    vs=[v for row in rows for v in row];fs=[]
    for j in range(k-1):
        for i in range(n if loop else n-1):
            a=j*n+i;b=j*n+(i+1)%n;fs.append((a,b,b+n,a+n))
    if cap:fs.extend([tuple(reversed(range(n))),tuple(range((k-1)*n,k*n))])
    uv=[(i/(n-1),j/(k-1)) for j in range(k) for i in range(n)]
    return mesh(name,vs,fs,mat,reverse,smooth,uv)
def tube(name,pts,r,mat,n=8,close=False):
    points=[]
    for p in pts:
        if not points or (V(p)-points[-1]).length>1e-6: points.append(V(p))
    if close and (points[0]-points[-1]).length<1e-6:points.pop()
    if len(points)<2:return
    rows=[];up=None
    for i,p in enumerate(points):
        tangent=(points[(i+1)%len(points) if close else min(i+1,len(points)-1)]-points[i-1 if close else max(i-1,0)]).normalized()
        if up==None: up=tangent.orthogonal().normalized()
        yy=tangent.cross(up).normalized();up=yy.cross(tangent).normalized()
        rr=r[i] if isinstance(r,list) else r
        rows.append([p+rr*(up*cos(a*tau/n)+yy*sin(a*tau/n)) for a in range(n)])
    if close:rows.append(rows[0])
    return grid(name,rows,mat,False,True,not close)
def line(a,b,r,mat,n=12):return tube('Pin',[a,b],r,mat,n)
def lathe(name,cent,axis,profile,mat,n=36,cap=False):
    C=V(cent);ax=V(axis).normalized();e1=ax.orthogonal().normalized();e2=ax.cross(e1).normalized()
    return grid(name,[[C+ax*t+r*(e1*cos(a*tau/n)+e2*sin(a*tau/n)) for a in range(n)] for t,r in profile],mat,False,True,cap)
def box(name,loc,sz,mat,bev=.004,rot=None,seg=3):
    verts=[(x*sz[0]/2,y*sz[1]/2,z*sz[2]/2) for z in (-1,1) for y in (-1,1) for x in (-1,1)]
    fs=[(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(2,6,7,3),(0,4,6,2)]
    o=mesh(name,verts,fs,mat,False,False);o.location=loc
    if rot:o.rotation_euler=rot
    if bev:
        mo=o.modifiers.new('Machined edge','BEVEL');mo.width=min(bev,min(sz)*.49);mo.segments=seg;mo.harden_normals=True
    return o
def ell(name,loc,sca,mat,p1=1,p2=1,n=24,h=12,rot=(0,0,0)):
    M=Euler(rot).to_matrix()
    return grid(name,[[V(loc)+M@V((x*sp(cos(a),p2),y*sp(cos(a),p2),sca[2]*sp(sin(a),p2))) for x,y in ring(*sca[:2],p1,n)]for a in span(-pi/2+.001,pi/2-.001,h)],mat,False,True,True)
def finalise():
    bpy.context.view_layer.update()
    dg=bpy.context.evaluated_depsgraph_get()
    for name,obs in groups.items():
        for o in obs:
            if len(o.modifiers)>0:
                ev=o.evaluated_get(dg);objm=bpy.data.meshes.new_from_object(ev)
                o.modifiers.clear();o.data=objm
        root=obs[0]
        with bpy.context.temp_override(active_object=root,object=root,selected_editable_objects=obs,selected_objects=obs):
            if len(obs)>1:bpy.ops.object.join()
        root.data.transform(root.matrix_world);root.matrix_world=Matrix.Identity(4)
        root.name=name;root.data.name=name+'_HQ'
    bpy.context.view_layer.update()
def center(y):return -1.31 if y<0 else 1.28
def collection(n):
    k=bpy.data.collections.new(n);sc.collection.children.link(k);return k
doors=bpy.data.collections['07  /  Drzwi i klapy'];power=bpy.data.collections['08  /  Silnik i bagaznik'];mech=bpy.data.collections['09  /  Mechanizmy']
def putin(o,c):
    for old in list(o.users_collection):old.objects.unlink(o)
    c.objects.link(o)
def empty(n,p,c=mech):
    e=bpy.data.objects.new(n,None);e.empty_display_type='PLAIN_AXES';e.empty_display_size=.057;c.objects.link(e);e.location=p
    return e
def parent(o,p):
    if isinstance(o,str):o=ob[o]
    if isinstance(p,str):p=ob[p]
    # parents are at rest during build
    o.parent=p;o.matrix_parent_inverse=M.Translation(p.location).inverted()
    return o
def shiftOrigin(o,pos):
    if isinstance(o,str):o=ob[o]
    oldmat=o.matrix_world.copy()
    o.location=pos;o.data.transform(M.Translation(V(pos)).inverted()@oldmat);o.rotation_euler=(0,0,0);o.scale=(1,1,1);o.data.update()
    return o
def sd(s):return 'L' if s>0 else 'R'
ctrl=ob['VYRE  |  STEROWANIE'];defs={"Zaplon": 1, "Predkosc": 0.0, "Gaz": 0.0, "Sprzeglo": 0.0, "Hamulec": 0.0, "Bieg": 0, "Reczny": 0.0, "Skret": 0.0, "Paliwo": 0.7, "Woda": 86.0, "Olej": 2.55, "Klakson": 0, "Swiatla": 0, "Halogeny": 0, "Kierunek": 0, "Awaryjne": 0, "Wycieraczki": 0, "Spryskiwacz": 0, "Radio": 0, "Glosnosc": 0.53, "Pasmo": 1, "Strojenie": 0.5, "Dmuchawa": 0, "Cieplo": 0.3, "Nawiew": 0.65, "Blokada": 0, "Drzwi_L": 0.0, "Szyba_L": 0.0, "Lusterko_L": 0.0, "Fotel_L": 0.0, "Drzwi_R": 0.0, "Szyba_R": 0.0, "Lusterko_R": 0.0, "Fotel_R": 0.0, "Maska": 0.0, "Klapa": 0.0, "Wlew": 0.0, "Schowek": 0.0, "Lampka": 0, "Dzwiek": 0.79};defs.update(Para=.83,Pokrywa=0.,Lampy=0.)
ctrl['Pokrywa']=0.;ctrl.id_properties_ui('Pokrywa').update(default=0.,min=0.,max=1.,description='Pokrywa silnika za kabiną')
ctrl['Lampy']=0.;ctrl.id_properties_ui('Lampy').update(default=0.,min=0.,max=1.,description='Podnoszenie reflektorów. Włączone światła mijania lub drogowe otwierają je automatycznie.')
for k,v in defs.items():ctrl[k]=v
ctrl.update_tag();sc.frame_set(1);bpy.context.view_layer.update()
for c in bpy.data.collections:
    if 'N34' in c.name:c.name=c.name.replace('N34','M20').replace('Midnight violet','Rosso').replace('R6 Twin Turbo','R4 Turbo')
ext=collection('14  /  M20   •   Rosso');nw=collection('15  /  M20   •   DOHC Turbo')
def var(dr,key,src,dp):
    v=dr.variables.new();v.name=key;v.type='SINGLE_PROP';v.targets[0].id=src;v.targets[0].data_path=dp
def drv(o,attr,idx,expr,**kwargs):
    if isinstance(o,str):o=ob[o]
    fc=o.driver_add(attr,idx) if idx is not None else o.driver_add(attr)
    dr=fc.driver;dr.type='SCRIPTED'
    for k,what in kwargs.items():
        if isinstance(what,str):var(dr,k,ctrl,'["'+what+'"]')
        else:var(dr,k,*what)
    dr.expression=expr
    return fc
def rot(o,i,expr,**kw):return drv(o,'rotation_euler',i,expr,**kw)
def move(o,i,expr,**kw):return drv(o,'location',i,expr,**kw)
def around(o,angle,**kw):
    o=ob[o] if isinstance(o,str) else o
    mat=o.matrix_basis.copy();ang=o.rotation_euler.copy()
    # Local-Y rotation uses an aligned carrier. Resting mesh and pivot are unchanged.
    z=empty('Axis_'+o.name,mat.translation);z.rotation_euler=ang
    o.parent=z;o.matrix_parent_inverse=M.Identity(4);o.matrix_basis=M.Identity(4)
    rot(o,1,angle,**kw)
    return z
def pp(n,expr,**kwargs):
    ctrl[n]=0.
    drv(ctrl,'["'+n+'"]',None,expr,**kwargs)
def mat(n,c,m=.55,r=.24,coat=0):
    a=bpy.data.materials.new(n);a.use_nodes=True
    a.diffuse_color=(*c,1);a.metallic=m;a.roughness=r
    bs=a.node_tree.nodes.get('Principled BSDF')
    for k,v in [('Base Color',(*c,1)),('Roughness',r),('Metallic',m),('Coat Weight',coat),('Coat Roughness',.108)]:bs.inputs[k].default_value=v
    return a
def color(m,c,r=None):
    if isinstance(m,str):m=bpy.data.materials[m]
    m.diffuse_color=(*c,1)
    bs=m.node_tree.nodes.get('Principled BSDF')
    for k,v in [('Base Color',(*c,1)),('Roughness',r)]:
        if v!=None:
            for a in list(bs.inputs[k].links):m.node_tree.links.remove(a)
            bs.inputs[k].default_value=v
    if r is not None:m.roughness=r
    return m
def M0(n):return bpy.data.materials[n]
def circ(n):return M0('Circuit_'+n)
def update(o,fun):
    if isinstance(o,str):o=ob[o]
    if o.type!='MESH':return
    tr=o.matrix_world.copy();itr=tr.inverted()
    def change(vs):
        for v in vs:v.co=itr@V(fun(*(tr@v.co)))
    change(o.data.vertices)
    if o.data.shape_keys:
        for k in o.data.shape_keys.key_blocks:change(k.data)
    o.data.update()
def drop(n):
    if n in ob:ob.remove(ob[n],do_unlink=True)
def erase(n,func):
    o=ob[n];bm=bmesh.new();bm.from_mesh(o.data)
    gone=[]
    for v in bm.verts:
        if v.tag:continue
        vs=[v];v.tag=True
        for k in vs:
            for e in k.link_edges:
                h=e.other_vert(k)
                if not h.tag:h.tag=True;vs.append(h)
        pts=np.array([o.matrix_world@x.co for x in vs])
        if func(pts.min(0),pts.max(0)):gone+=vs
    print('Removed',n,len(gone),flush=True)
    bmesh.ops.delete(bm,geom=gone,context='VERTS');bm.to_mesh(o.data);bm.free();o.data.update()
def finish(col):
    finalise()
    for name in list(groups):
        q=ob[name];putin(q,col);uv(q)
    groups.clear()
def hollow(p,axis,r,depth,wall,m,n=40):
    lathe('Pipe',p,axis,[(0,r-wall),(0,r),(depth-.002,r),(depth,r-.001),(depth,r-wall),(0,r-wall)],m,n,False)
def rr(w,h,r,N=5):
    r=min(r,h*.98,w*.98)
    return [(cx*(w-r)+r*cos((i+j/N)*pi/2),cz*(h-r)+r*sin((i+j/N)*pi/2)) for i,(cx,cz) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for j in range(N+1)]
ft=bpy.data.fonts.load('/usr/share/fonts/truetype/dejavu/DejaVuSans-BoldOblique.ttf')
fm=bpy.data.fonts.load('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf')
def text3(t,p,w,h,m,y=1,rx=None,extr=.00065,bold=False):
    da=bpy.data.curves.new('Stamp','FONT');da.font=fm if bold else ft;da.body=t;da.align_x='CENTER';da.align_y='CENTER';da.resolution_u=4;da.extrude=extr
    o=bpy.data.objects.new('Letter',da);sc.collection.objects.link(o)
    bpy.context.view_layer.update();mesh0=o.to_mesh()
    a=np.array([v.co[:] for v in mesh0.vertices]);a[:,:2]-=.5*(a.max(0)[:2]+a.min(0)[:2]);a[:,0]*=w/np.ptp(a[:,0]);a[:,1]*=h/np.ptp(a[:,1])
    rot=Euler(rx if rx else (pi/2,0,pi if y>0 else 0)).to_matrix()
    pt=[V(p)+rot@V(v) for v in a];fs=[tuple(f.vertices)for f in mesh0.polygons]
    o.to_mesh_clear();ob.remove(o,do_unlink=True);bpy.data.curves.remove(da);mesh('Insignia',pt,fs,m,sm=False)
def patch(n,mat,fun,U,W,flip=False,sm=True):
    return grid(n,[[fun(u,w) for u in U]for w in W],mat,flip,smooth=sm)
def ornament(name,y,z,sg):
    setgroup(name)
    box('Bracket',(0,y,z),(.409,.019,.113),gap,.007)
    box('Roll edge',(0,y+sg*.011,z),(.401,.005,.105),satin,.002)
    box('Plate',(0,y+sg*.014,z),(.397,.003,.101),black,.001)
    for k in [-1,1]:lathe('Fastener',(k*.182,y+sg*.016,z),(0,sg,0),[(0,.004),(.002,.0037)],chrome,10,True)
    text3('VYRE',(.061*sg,y+sg*.0162,z+.008),.186,.042,ice,sg)
    text3('M20',(-.103*sg,y+sg*.0162,z+.008),.101,.039,ice,sg)
    text3('B R A X H O R N   C I T Y',(0,y+sg*.0162,z-.03),.182,.0105,silver,sg,bold=True)
ice,brass,alum,violet,rub,gun,ruby=[M0('N34_'+tag)for tag in ['Porcelain','Satin_bronze','Alloy','Anodized','Hose','DarkTitanium','Enameled']]
color(paint,(.437,.008,.018),.202)
bs=paint.node_tree.nodes.get('Principled BSDF')
bs.inputs['Metallic'].default_value=.475;bs.inputs['Coat Weight'].default_value=.77;bs.inputs['Coat Tint'].default_value=(1,.919,.89,1)
for tag,c,r in [('I_Oxblood',(.201,.009,.014),.32),('I_Carmine',(.386,.012,.021),.293),('I_Biscuit_leather',(.12,.081,.065),.435),('I_Seat_microsuede',(.375,.235,.141),.66),('I_Linen_piping',(.61,.385,.169),.45),('I_Saddle_piping',(.243,.017,.013),.43),('I70_Thread',(.7,.282,.122),.36),('I_Thread',(.58,.365,.202),.35),('N34_Brushed_titanium',(.133,.092,.057),.28),('N34_Steering_leather',(.026,.019,.016),.36),('W_Brake_enamel',(.66,.039,.013),.231),('W_Forged',(.49,.487,.477),.19),('N34_Anodized',(.43,.025,.015),.28)]:color(tag,c,r)
for k in 'N34_Wings N34_Wells N34_Skirt N34_Bumper N34_Front N34_Lights N34_Rear N34_Bay N34_PlateF N34_PlateR N34_Wing N34_BonnetSide N34_TailSides N34_CabinLettering N34_HoodSocket N34_Hardware N34_Pulley_0 N34_Pulley_1 N34_Pulley_2 DoorSkin_L DoorSkin_R Tailgate Bonnet Cargo LuggageFinish Cabin_Rear N34_Wheel_FL N34_Wheel_FR N34_Wheel_RL N34_Wheel_RR Glass_Covers Bay_Cowl Bay_Trim'.split():drop(k)
mot=ob['Engine_R6'];mot.name='Engine_R4'
for drv0 in mot.animation_data.drivers:
    if drv0.data_path=='rotation_euler':drv0.array_index=0
mot.location.y=1.245
for k in ['L','R']:
    o=ob['Trim_Exhaust_'+k];o.location.y-=.136
    ob['Low_'+k].location=(.632*(1 if k=='L' else -1),-1.958,.762)
    for name in ['Brake_'+k,'Amber_'+k]:ob[name].location.y-=.13
    for name in ['MountBack_'+k,'JackBase_'+k]:ob[name].location=(.499*(1 if k=='L' else -1),1.743,.638)
    for name in ['UpperBack_'+k,'JackRod_'+k]:
        ob[name].location=(.515*(1 if k=='L' else -1),2.011,.823)
        ob[name].matrix_parent_inverse=M.Translation((0,1.694,.881)).inverted()
for o in ob:
    if o.name.startswith('Vapour_'):
        y=o.animation_data.drivers.find('location',index=1).driver
        y.expression=y.expression.replace('2.30+','2.164+')
ob['Pivot_Hatch'].location=(0,1.694,.881)
for k in ['L','R']:
    for n in ['Upper_'+k,'StrutRod_'+k]:ob[n].location.z=.71
bpy.context.view_layer.update()
# Keep the entire front glass, wipers, doors and sight line of our flat dash.
# A shorter roof and a steep recessed backlight turn into two flying buttresses.
def cabinwarp(x,y,z):
    a=clip((y-.35)/1.27);h=clip((z-.858)/.41)
    dy=-.326*smooth(clip((y-.494)/1.059))*smooth(h)
    dz=-.028*smooth(clip((y-.44)/.57))*h-.034*smooth(clip((y-.73)/.87))*(1-h)
    return x,y+dy,z+dz
for nm in ['Body_Roof','N34_Headliner','N34_Seals','Glass_RearN34','Glass_Side','Glass_L','Glass_R']:update(nm,cabinwarp)
# Front part, mouldings and interior panels keep their factory hinge clearances.
def flatten(x,y,z):
    if y<-.92:z-=.156*clip((-y-.92)/1.05)*smooth(clip((z-.19)/.36))
    if y>.8:z-=.18*smooth(clip((y-.8)/.45))*smooth(clip((z-.3)/.45))
    return x,y,z
update('Body_Floor',flatten)
def curve34(points,n=6):
    pts=[V(p) for p in points]
    out=[]
    for j in range(len(pts)-1):
        a,b,c,d=pts[max(0,j-1)],pts[j],pts[j+1],pts[min(len(pts)-1,j+2)]
        for t in span(0,1,n)[:-1]:out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t**3))
    return out+[pts[-1]]
up=(0,0,1);forward=(0,-1,0)
def stud(p,r=.007,metal=steel,axis=up):
    lathe('seat',p,axis,[(0,r*1.35),(.002,r*1.35)],gun,12,True)
    lathe('M8',p,axis,[(.002,r),(.006,r),(.007,r*.81)],metal,6,True)
def charge(path,r=.032,mt=alum,seal=(.14,.86),belt=violet):
    pts=curve34(path,7)
    tube('Manifold',pts,r,mt,16)
    for pct in seal:
        i=max(1,min(len(pts)-2,int(pct*len(pts))))
        lathe('Clamp',pts[i],pts[i+1]-pts[i-1],[(-.025,r),(-.023,r+.004),(.023,r+.004),(.025,r)],belt,20)
        for k in [-.017,.017]:lathe('Band',pts[i],pts[i+1]-pts[i-1],[(k-.003,r+.005),(k+.003,r+.005)],chrome,20)
# The hip line rises slightly over a rear-mounted transverse engine.
NW=spline([(-2.057,.833),(-1.95,.907),(-1.728,.948),(-1.322,.982),(-.98,.957),(-.70,.924),(-.345,.917),(.22,.91),(.541,.924),(.722,.944),(1.02,.983),(1.295,.998),(1.573,.968),(1.931,.923),(2.087,.866)])
NH=spline([(-2.057,.517),(-1.96,.598),(-1.786,.697),(-1.52,.774),(-1.327,.799),(-1.00,.814),(-.65,.833),(-.08,.839),(.39,.852),(.8,.87),(1.27,.889),(1.52,.884),(1.65,.875),(1.87,.872),(2.087,.855)])
def nlow(y):return NH(y)-(.069-.025*ga(y+1.31,.53))
def side34(s,y,z,d=0):
    t=clip((nlow(y)-z)/.6)
    return (s*(NW(y)-.039*t*t-.024*ga(z-.44,.12)*ga(y-.09,.87)+.008*ga(z-(.537+.059*y),.034)+d),y,z)
def high(s,y,t):
    a=t*pi/2
    return (s*(.817+(NW(y)-.817)*cos(a)**.75),y,le(nlow(y),NH(y),sin(a)**.92))
nf=-2.057;nb=2.087
for s,k in [(1,'L'),(-1,'R')]:
    setgroup('M20_Wings')
    for a,b,w in [(nf,-1.682,0),(-1.682,-.938,1),(-.938,-.7,0),(-.7,.726,0),(.726,.902,0),(.902,1.658,1),(1.658,nb,0)]:
        ys=[le(a,b,(1-cos(q))*.5) for q in span(0,pi,64)] if w else span(a,b,max(8,round((b-a)*34)))
        if a==-.7:setgroup('DoorSkin_'+k)
        else:setgroup('M20_Wings')
        patch('Shoulder',paint,lambda y,t:high(s,y,t),ys,span(0,1,13),s<0)
        def zbase(y):return .196 if a==-.7 else .123 if not w else .336+sqrt(max(0,(.372 if y<0 else .378)**2-(y-center(y))**2))
        def body(u,y):
            z=le(zbase(y),nlow(y),u)
            return side34(s,y,z)
        patch('Side panel',paint,lambda y,t:body(t,y),ys,span(0,1,22),s<0)
        if a==-.7:
            setgroup('M20_Skirt')
            patch('Under door',paint,lambda y,t:side34(s,y,le(.117,.1959,t)),ys,[0,1],s<0)
        if a==-.7:setgroup('DoorSkin_'+k)
        else:setgroup('M20_Wings')
        if a>=-.938 and b<=.902:
            for z,m,d,r in [(.537,paint,.003,.0034),(.532,graph,.0005,.0018),(.27,paint,.002,.0032)]:
                tube('Die line',[side34(s,y,z+(.059*y if z>.3 else .011*y),d) for y in ys],r,m,8)
    setgroup('M20_Wells')
    for c,r in [(-1.31,.372),(1.28,.378)]:
        def archpts(rad):
            return [(c-rad,z)for z in span(.123,.336,7)[:-1]]+[(c-rad*cos(t),.336+rad*sin(t))for t in span(0,pi,64)]+[(c+rad,z)for z in span(.336,.123,7)[1:]]
        grid('Overfender',[[side34(s,y,z,d)for y,z in archpts(r+offset)] for offset,d in [(.041,-.0005),(.035,.001),(.018,.009),(.008,.010),(.003,.009),(.0001,.004),(.0001,-.002),(.001,-.017)]],paint,s<0)
        grid('Liner',[[side34(s,y,z,d)for y,z in archpts(r+.001)] for d in [-.016,-.095,-.238,-.362,-.434]],shadow,s<0)
        path=[(s*(.535 if c<0 else .568),y,z)for y,z in archpts(r+.001)]
        mesh('Felt',path,[tuple(range(len(path)))],shadow,s>0,False)
        tube('Lip',[side34(s,y,z,-.012) for y,z in archpts(r)],.0046,trim)
    setgroup('DoorSkin_'+k)
    for y in [-.7,.726]:
        tube('Seal',[side34(s,y,z,.0004)for z in span(.196,nlow(y),29)]+[high(s,y,t) for t in span(.05,1,14)],.0024,gap)
    tube('Door edge',[side34(s,y,.196,.001)for y in span(-.7,.726,36)],.0023,gap)
    # slim handle geometry is set to the shoulder of this body
    update('Latch_'+k,lambda x,y,z:(x+s*.003,y,z))
    setgroup('M20_Skirt')
    for pf,mt in [
     ([(-.046,.129),(-.003,.19),(.006,.195),(.025,.188),(.031,.158),(.056,.139),(.061,.115),(.053,.108),(-.01,.108)],paint),
     ([(.005,.124),(.073,.111),(.078,.106),(.078,.090),(-.056,.087)],carbon)]:
        def spoint(y,d,z):return side34(s,y,z,d+.017*ga(y+.863,.13)+.026*ga(y-.83,.146))
        grid('Rocker',[[spoint(y,d,z+.039*ga(y-.882,.112)) for d,z in pf]for y in span(-.941,.908,54)],mt,s<0,True,True)
    tube('Sill insert',[side34(s,y,.154,.034)for y in span(-.775,.693,42)],.0036,satin,7)
for s,k in [(1,'L'),(-1,'R')]:
    setgroup('DoorSkin_'+k+'_Scoop')
    def scoop(a,q):
        y=.473+.197*q*sp(cos(a),.633)+.028*sin(a)
        z=.42+.075*q*sp(sin(a),.704)+.065*(y-.45)
        return y,z
    for ringseq,material in [([(1.37,-.001),(1.16,.017),(1.04,.024),(.965,.022),(.88,.017)],paint),([(.887,.017),(.79,.012),(.38,.009),(.012,.008)],shadow)]:
        grid('Scoop',[[side34(s,*scoop(a,q),d)for a in span(0,tau,52)[:-1]]for q,d in ringseq],material,s<0,True)
    for i in [-1,0,1]:
        tube('Grille',[side34(s,y,.42+.065*(y-.45)+i*.022,.015)for y in span(.345,.595,8)],.0032,graph,7)
    setgroup('M20_Trim')
    for y in span(-.65,1.363,2)[:1]:tube('Weather strip',[high(s,v,.97) for v in span(-.65,1.407,57)],.0042,satin,8)
    ell('Amber marker',side34(s,-1.815,.431,.003),(.009,.058,.021),amber,.43,.45,24,9)
    for j in range(7):
        a=(-1.639+j*.099)
        z=.337+sqrt(.398**2-(a+1.31)**2)
        if z<nlow(a):stud(side34(s,a,z,.005),.006,steel,(s,0,0))
    update('PetrolFlap' if s<0 else 'Body_Hardware',lambda x,y,z:(x-copysign(.012,x),y,z))
    if s<0:update('FillerDisc',lambda x,y,z:(x+.012,y,z))
    for c,y,rear in [(.811,-1.31,False),(.817,1.28,True)]:
        wh='Wheel_'+('R' if rear else 'F')+k
        setgroup('M20_'+wh)
        for i in range(6):
            rows=[]
            for r,d,w in [(.054,.052,.023),(.078,.06,.021),(.118,.063,.017),(.151,.062,.015),(.192,.056,.017),(.205,.051,.023)]:
                a=i*tau/6+.19+(.059 if rear else 0)+r*.82
                rows.append([(s*(c+d+dx),y+r*sin(a)+t*cos(a),.335+r*cos(a)-t*sin(a))for dx,t in ring(.0098,w,.36,20)])
            grid('Spoke',rows,M0('W_Forged'),s<0,True,True)
        for i in range(32):
            a=i*tau/32
            lathe('Rivet',(s*(c+.053),y+.21*sin(a),.335+.21*cos(a)),(s,0,0),[(0,.0036),(.003,.0036),(.004,.003)],gun,7,True)
setgroup('M20_Script')
text3('M20',(-.505,-.386,.676),.033,.010,ice,extr=.00025)
text3('M 2 0',(.463,-.33583,.62806),.013,.0034,ice,rx=(pi/2-.349,0,pi),extr=.0001,bold=True)
finish(ext)
for k in ['L','R']:
    for n in ['DoorSkin_'+k,'DoorSkin_'+k+'_Scoop']:parent(n,'Pivot_Door_'+k)
for k in ['FL','FR','RL','RR']:
    name='Wheel_'+k;o=ob['M20_'+name];w=ob[name]
    shiftOrigin(o,w.matrix_world.translation);parent(o,w)

# Do not leave the donor engine in the work-in-progress body.
drop('Engine_R4')
sc.name='VYRE M20  /  WIP 01  /  nadwozie'
bpy.data.texts['START_PL.txt'].clear()
bpy.data.texts['START_PL.txt'].write('Wersja robocza M20. Zakres w README.md. Brak silnika i obu zderzaków.')
for o in bpy.data.objects:
    if o.type=='MESH' and o.name.startswith('M20_'):o.data.update()
bpy.ops.object.select_all(action='DESELECT')
ctrl.select_set(True)
bpy.context.view_layer.objects.active=ctrl
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=str(out),compress=True,relative_remap=False)
print('WIP SAVED',out,flush=True)
