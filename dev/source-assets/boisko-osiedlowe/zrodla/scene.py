"""Oswietlenie, kontekst pogladowy, manekiny 1,80 m, kamery. Nic z tego nie trafia do GLB."""
import bpy,math,numpy as np,shapely
from mathutils import Vector
from shapely.geometry import box as sbox
import spec as S
from geo import *
def lin(h): 
    c=[int(h[i:i+2],16)/255 for i in(0,2,4)]; return [x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4 for x in c]
def rmat(n,h,rough=.85,alpha=1,emit=0):
    if n in bpy.data.materials: return
    m=bpy.data.materials.new(n); b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED') if m.node_tree and m.node_tree.nodes else None
    if b is None: m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value=(*lin(h),1); b.inputs['Roughness'].default_value=rough; b.inputs['Alpha'].default_value=alpha
    if emit: b.inputs['Emission Color'].default_value=(*lin(h),1); b.inputs['Emission Strength'].default_value=emit
    m.diffuse_color=(*lin(h),alpha)
def ref_collection():
    c=bpy.data.collections.get('REF_Nie_eksportowac') or bpy.data.collections.new('REF_Nie_eksportowac')
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    return c
def add(c,n,mb,pivot=(0,0,0),yaw=0,loc=None):
    o=bpy.data.objects.new(n,mb.mesh(n,pivot)); o.location=U2B(loc if loc is not None else pivot); o.rotation_euler=(0,0,-math.radians(yaw)); c.objects.link(o); return o
def context():
    """tylko do zdjec: trawnik miasta, ulica, drzewa parku. Bez atrap domow."""
    c=ref_collection(); rmat('REF_Trawa','55683f',.95);rmat('REF_Chodnik','8d8c87',.9);rmat('REF_Jezdnia','3f4143',.9);rmat('REF_Lisc','4f6b35',.8);rmat('REF_Lisc2','62793d',.8);rmat('REF_Pien','5b4b3c',.95)
    nt=bpy.data.materials['REF_Trawa'].node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); g=nt.nodes.new('ShaderNodeNewGeometry'); r=nt.nodes.new('ShaderNodeValToRGB'); ns=nt.nodes.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value=.35; ns.inputs['Detail'].default_value=12; nt.links.new(g.outputs['Position'],ns.inputs['Vector']); nt.links.new(ns.outputs[0],r.inputs[0]); r.color_ramp.elements[0].position=.3; r.color_ramp.elements[0].color=(*lin('4a5c36'),1); r.color_ramp.elements[1].position=.72; r.color_ramp.elements[1].color=(*lin('6d7c4b'),1); nt.links.new(r.outputs[0],b.inputs['Base Color'])
    for n,s_ in(('REF_Jezdnia',60),('REF_Chodnik',9)):
        nt=bpy.data.materials[n].node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); g=nt.nodes.new('ShaderNodeNewGeometry'); ns=nt.nodes.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value=s_; ns.inputs['Detail'].default_value=8; nt.links.new(g.outputs['Position'],ns.inputs['Vector']); bm_=nt.nodes.new('ShaderNodeBump'); bm_.inputs['Strength'].default_value=.25; bm_.inputs['Distance'].default_value=.01; nt.links.new(ns.outputs[0],bm_.inputs['Height']); nt.links.new(bm_.outputs[0],b.inputs['Normal'])
    mb=MB(); g=sbox(-260,-260,260,42).difference(S.CUT); mb.sheet(g,0,'REF_Trawa'); mb.sheet(sbox(-260,42,260,46),0,'REF_Chodnik'); mb.sheet(sbox(-260,46,260,55),-.12,'REF_Jezdnia'); mb.quad([(-260,0,46),(260,0,46),(260,-.12,46),(-260,-.12,46)],'REF_Chodnik',(0,0,1)); mb.sheet(sbox(-260,55,260,59),0,'REF_Chodnik'); mb.sheet(sbox(-260,59,260,260),0,'REF_Trawa'); mb.quad([(-260,0,55),(260,0,55),(260,-.12,55),(-260,-.12,55)],'REF_Chodnik',(0,0,-1))
    add(c,'REF_Grunt_Ulica',mb)
    rng=np.random.default_rng(4); var=[]
    for v in range(4):
        mb=MB(); h=9+v*1.3; mb.tube([(0,0,0),(.1,h*.3,.05),(0,h*.62,0)],[.20,.15,.07],'REF_Pien',8)
        for k in range(7): a=rng.uniform(0,6.28); mb.tube([(0,h*(.28+.05*k),0),(math.cos(a)*h*.2,h*(.44+.055*k),math.sin(a)*h*.2)],[.07,.02],'REF_Pien',5)
        vs=[];fs=[]; bl=[(rng.normal(0,h*.13),h*rng.uniform(.42,.93),rng.normal(0,h*.13),h*rng.uniform(.10,.19)) for _ in range(13)]
        for q in range(9000):
            x,y,z,r=bl[q%13]; d=rng.normal(0,1,3); d/=np.linalg.norm(d); p=np.array((x,y,z))+d*r*rng.uniform(.72,1.04); u=rng.normal(0,1,3); u-=u@d*d*.5; u/=np.linalg.norm(u); w=np.cross(d,u); w/=np.linalg.norm(w)+1e-9; s_=rng.uniform(.07,.13); o=len(vs); vs+=[p-u*s_,p+w*s_*.6,p+u*s_,p-w*s_*.6]; fs.append((o,o+1,o+2,o+3))
        mb.add(vs,fs,['REF_Lisc' if q%3 else 'REF_Lisc2' for q in range(9000)],(0,1,0)); var.append(mb.mesh(f'REF_Drzewo_{v}'))
    def put(x,z,s_,k): o=bpy.data.objects.new('REF_Drzewo',var[k%4]); c.objects.link(o); o.location=U2B((x,0,z)); o.scale=(s_,)*3; o.rotation_euler=(0,0,rng.uniform(0,6.28))
    for i in range(150): x=rng.uniform(-150,150); z=-50-abs(rng.normal(0,34)); put(x,z,rng.uniform(.75,1.35),i)
    for i in range(26): s_=(-1)**i; put(s_*rng.uniform(56,110),rng.uniform(-40,38),rng.uniform(.7,1.1),i)
    for i in range(16): put(-120+16*i+rng.uniform(-2,2),62.5,rng.uniform(.7,.95),i)
def mannequin(name,loc,yaw,color,pose='stand',H=1.80):
    """Manekin 1,80 m od podeszwy do czubka glowy."""
    c=ref_collection(); rmat('REF_'+color[0],color[1],.6)
    a=lambda d:math.radians(d); P={}
    if pose=='stand': L=[(4,0),(-2,4)];A=[(6,-8),(-4,-6)];lean=0
    if pose=='run': L=[(48,-62),(-22,-38)];A=[(-42,-88),(38,-80)];lean=12
    if pose=='kick': L=[(-38,-58),(6,-10)];A=[(40,-30),(-30,-50)];lean=-4
    if pose=='sit': L=[(88,-88),(88,-88)];A=[(20,-50),(20,-50)];lean=0
    hip=.94; th,sh=.44,.42; rad=.0
    def limb(x,y,z,u,l,t1,t2):  # katy wzgledem pionu w plaszczyznie YZ, + do przodu
        k=(x,y-l*0-u*math.cos(a(t1)),z+u*math.sin(a(t1))); e=(x,k[1]-l*math.cos(a(t1+t2)),k[2]+l*math.sin(a(t1+t2))); return k,e
    segs=[]; cl=math.cos(a(lean)); sl=math.sin(a(lean))
    up=lambda y,z=0:(0,hip+y*cl,y*sl+z)
    segs.append(('t',up(-.02),up(.18),.125,.135)); segs.append(('t',up(.18),up(.44),.135,.15)); segs.append(('t',up(.44),up(.56),.06,.055)); 
    for s,(t1,t2) in zip((-1,1),L):
        k,e=limb(s*.095,hip,0,th,sh,t1,t2); segs.append(('t',(s*.095,hip,0),k,.085,.058)); segs.append(('t',k,e,.056,.04)); d=a(t1+t2); f=(e[0],e[1]-.045*math.cos(d)+.13*math.sin(d)*1,e[2]+.15*math.cos(d)); f=(e[0],e[1]-.03,e[2]+.15) if pose in('stand','sit') else f; segs.append(('t',(e[0],e[1]-.02,e[2]-.03),f,.045,.035))
    for s,(t1,t2) in zip((-1,1),A):
        sp=up(.45); sp=(s*.19,sp[1],sp[2]); k,e=limb(sp[0]+s*.03,sp[1],sp[2],.28,.27,t1,-t2); segs.append(('t',(s*.12,sp[1]-.01,sp[2]),sp,.06,.055)); segs.append(('t',sp,k,.05,.04)); segs.append(('t',k,e,.038,.03)); segs.append(('s',e,None,.042,0))
    hc=up(.745); mb=MB(); m='REF_'+color[0]
    mb.sphere(hc,.112,m,16,12)
    for s_ in segs:
        if s_[0]=='t': mb.tube([s_[1],s_[2]],[s_[3],s_[4]],m,12); mb.sphere(s_[1],s_[3],m,12,8); mb.sphere(s_[2],s_[4],m,12,8)
        else: mb.sphere(s_[1],s_[3],m,10,7)
    me=mb.mesh(name); o=bpy.data.objects.new(name,me); c.objects.link(o)
    r=o.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=.016; r.use_smooth_shade=True; q=o.modifiers.new('s','SMOOTH'); q.iterations=5; q.factor=.5
    bpy.context.view_layer.update(); me2=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me2; bpy.data.meshes.remove(me)
    n=len(me2.vertices); co=np.empty(n*3); me2.vertices.foreach_get('co',co); co=co.reshape(-1,3); lo=co[:,2].min(); hi=co[:,2].max()
    if pose=='stand': co*=H/(hi-lo); lo=co[:,2].min()
    co[:,2]-=lo; me2.vertices.foreach_set('co',co.reshape(-1)); me2.polygons.foreach_set('use_smooth',[True]*len(me2.polygons)); me2.update()
    o.location=U2B(loc); o.rotation_euler=(0,0,-math.radians(yaw)); return o
def staff(z,x,c=None):
    """lata miernicza 2,0 m, podzial 10 cm"""
    c=ref_collection(); rmat('REF_LataA','f2f2ee',.7);rmat('REF_LataB','c0392b',.7); mb=MB()
    for i in range(20): mb.box(x-.03,x+.03,i*.1,(i+1)*.1,z-.01,z+.01,'REF_LataB' if i%2 else 'REF_LataA')
    add(c,f'REF_Lata_{x:.1f}',mb)
def sky(mode):
    w=bpy.data.worlds.new('Swiat_'+mode); bpy.context.scene.world=w; w.use_nodes=True; nt=w.node_tree; nt.nodes.clear(); out=nt.nodes.new('ShaderNodeOutputWorld'); bg=nt.nodes.new('ShaderNodeBackground'); nt.links.new(bg.outputs[0],out.inputs[0])
    g=nt.nodes.new('ShaderNodeTexGradient'); tc=nt.nodes.new('ShaderNodeTexCoord'); mp=nt.nodes.new('ShaderNodeSeparateXYZ'); r=nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(tc.outputs['Generated'],mp.inputs[0]); nt.links.new(mp.outputs['Z'],r.inputs[0]); nt.links.new(r.outputs[0],bg.inputs[0]); nt.nodes.remove(g)
    cols={'DZIEN':(('dfe8ee',0),('a9c6e0',.18),('5e8fc4',.8),1.0),'NOC':(('1b2230',0),('101623',.25),('070a12',.8),.55),'DESZCZ':(('c3c8cb',0),('a3abb1',.3),('8a939b',.9),.95)}[mode]
    e=r.color_ramp.elements; e[0].position=cols[0][1]; e[0].color=(*lin(cols[0][0]),1); e[1].position=cols[2][1]; e[1].color=(*lin(cols[2][0]),1); k=e.new(cols[1][1]); k.color=(*lin(cols[1][0]),1); bg.inputs[1].default_value=cols[3]
def sun(mode):
    l=bpy.data.lights.new('REF_Slonce','SUN'); l.energy={'DZIEN':4.2,'NOC':.05,'DESZCZ':.35}[mode]; l.angle=math.radians({'DZIEN':.6,'NOC':1,'DESZCZ':25}[mode]); l.color=(1,.95,.87) if mode=='DZIEN' else (.75,.84,1)
    o=bpy.data.objects.new('REF_Slonce',l); ref_collection().objects.link(o); d=Vector(U2B((.62,-.78,-.62))); o.rotation_euler=d.to_track_quat('-Z','Y').to_euler(); return o
def emis(n,v):
    m=bpy.data.materials.get(n)
    if m: next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs['Emission Strength'].default_value=v
def lamps(on):
    for o in bpy.data.objects:
        if o.type=='LIGHT' and not o.name.startswith('REF'): o.hide_render=not on
    emis('BO_Emisja_Maszt',14 if on else 0); emis('BO_Emisja_Wnetrze',6 if on else 0); emis('BO_Emisja_Tablica',3.2 if on else 1.1)
def rain(on):
    for o in bpy.data.objects:
        if o.name.startswith('Mokra_Kostka'): o.hide_render=not on
def night_context():
    for x in (-60,-25,10,45,80):
        l=bpy.data.lights.new('REF_Latarnia','POINT'); l.energy=420; l.color=(1,.8,.58); l.shadow_soft_size=.2; o=bpy.data.objects.new('REF_Latarnia',l); ref_collection().objects.link(o); o.location=U2B((x,7,44.5))
def people(sit=True):
    c=ref_collection(); N_={k:v for k,v in bpy.data.objects.items() if k.startswith('PUNKT_')}; base={}
    def put(pn,pose,col_,dy=0,yaw=None):
        k=(pose,col_[0]); p=N_[pn]; u=B2U(p.location); yw=-math.degrees(p.rotation_euler.z) if yaw is None else yaw
        if k not in base: base[k]=mannequin(f'REF_{pose}_{col_[0]}',(u[0],u[1]+dy,u[2]),yw,col_,pose); return
        o=bpy.data.objects.new(base[k].name,base[k].data); c.objects.link(o); o.location=U2B((u[0],u[1]+dy,u[2])); o.rotation_euler=(0,0,-math.radians(yw))
    for t,col_ in(('Gosp',RED),('Gosc',WHT)):
        for i in range(7): put(f'PUNKT_{t}_{i+1:02d}','stand' if i in(0,2) else 'run' if i!=6 or t=='Gosc' else 'kick',col_)
        for i in(0,1,3,4): put(f'PUNKT_Lawka_{t}_{i+1:02d}','sit',col_,-.46)
    put('PUNKT_Sedzia','stand',BLK); put('PUNKT_Trener_Gosp','stand',BLK,yaw=10); put('PUNKT_Trener_Gosc','stand',GRY,yaw=-15); put('PUNKT_Sedzia_Stolik','sit',BLK,-.46); put('PUNKT_Sedzia_Techniczny','sit',BLK,-.46)
    for i in(3,4,7,11,12,16,18,22,23,27,31,35,36,40,45,46,50,53,57): put(f'PUNKT_Widz_{i:02d}','sit',GRY,-.44)
def wet():
    """Po deszczu: modul 10 na kostce, a dla murawy, dachu i ulicy gladsze i ciemniejsze powierzchnie (w Unity ten sam zabieg robi skrypt)."""
    rain(True)
    for n in('BO_TrawaA','BO_TrawaB','BO_Linia','BO_Dach','BO_StrefaGosp','BO_StrefaGosc','BO_Kraweznik'):
        m=bpy.data.materials.get(n)
        if not m: continue
        q=m.node_tree.nodes.get('CHROPOWATOSC'); k=.62 if 'Traw' in n or 'Linia' in n else .5
        if q: q.inputs[1].default_value*=k
        for x in m.node_tree.nodes:
            if x.type=='MIX': s=[i for i in x.inputs if i.type=='RGBA'][1]; s.default_value=(*[v*.74 for v in s.default_value[:3]],1)
    for n,r,d in(('REF_Chodnik',.28,.55),('REF_Jezdnia',.16,.55)): b=next(x for x in bpy.data.materials[n].node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=r; b.inputs['Base Color'].default_value=(*[v*d for v in b.inputs['Base Color'].default_value[:3]],1)
def cam(pos,tgt,lens=28,name='KAM'):
    c=bpy.data.cameras.new(name); c.lens=lens; c.clip_end=600; c.clip_start=.05; o=bpy.data.objects.new(name,c); ref_collection().objects.link(o); o.location=U2B(pos); o.rotation_euler=(Vector(U2B(tgt))-Vector(U2B(pos))).to_track_quat('-Z','Y').to_euler(); return o
def engine(w,h,spp,exposure=0):
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.cycles.samples=spp; s.cycles.use_adaptive_sampling=True; s.cycles.adaptive_threshold=.03; s.cycles.use_denoising=True; s.cycles.denoiser='OPENIMAGEDENOISE'; s.cycles.max_bounces=5; s.cycles.transparent_max_bounces=24; s.cycles.caustics_reflective=False; s.cycles.caustics_refractive=False; s.cycles.sample_clamp_indirect=4
    s.render.resolution_x=w; s.render.resolution_y=h; s.render.resolution_percentage=100; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast'; s.view_settings.exposure=exposure; s.render.image_settings.file_format='JPEG'; s.render.image_settings.quality=90; s.render.use_persistent_data=True
RED=('Gospodarz','4f8a30');WHT=('Gosc','d9dcdc');BLK=('Sedzia','1d2022');GRY=('Widz','7c8288');ORG=('Skala','c8742c')
