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
    c=ref_collection()
    rmat('REF_Trawa','5d7150',.95);rmat('REF_Chodnik','8f908d',.9);rmat('REF_Jezdnia','4a4c4e',.9);rmat('REF_Bryla','c9c7c1',.9);rmat('REF_Okno','56646d',.25);rmat('REF_OknoZyje','56646d',.25);rmat('REF_Drzewo','5f7a50',.95);rmat('REF_Pien','6a5947',.95)
    mb=MB(); g=sbox(-170,-150,170,42).difference(S.CUT); mb.sheet(g,0,'REF_Trawa'); mb.sheet(sbox(-170,42,170,46),0,'REF_Chodnik'); mb.sheet(sbox(-170,46,170,56),-.12,'REF_Jezdnia'); mb.quad([(-170,0,46),(170,0,46),(170,-.12,46),(-170,-.12,46)],'REF_Chodnik',(0,0,1)); mb.sheet(sbox(-170,56,170,150),0,'REF_Chodnik')
    add(c,'REF_Grunt_Ulica',mb)
    mb=MB()
    for s,nm in((-1,'T04'),(1,'T05')):
        a,b=sorted((s*50,s*66)); mb.box(a,b,0,19.5,-28,36,'REF_Bryla'); xf=s*50
        for fl in range(6):
            for k in range(14): z=-25+4.4*k; mb.box(*sorted((xf-s*.03,xf+s*.05)),1.1+3.1*fl,2.9+3.1*fl,z,z+2.0,'REF_OknoZyje' if (k*7+fl*5+(s>0)*3)%11<3 else 'REF_Okno')
            for k in range(3): x=a+1.8+4.9*k; mb.box(x,x+2.4,1.1+3.1*fl,2.9+3.1*fl,35.95,36.03,'REF_Okno')
    add(c,'REF_Bryly_T04_T05',mb)
    rng=np.random.default_rng(4); mb=MB()
    for i in range(46):
        x=rng.uniform(-95,95); z=rng.uniform(-95,-50); h=rng.uniform(6,11); mb.tube([(x,0,z),(x,h*.5,z)],.16,'REF_Pien',6)
        for k in range(4): mb.sphere((x+rng.uniform(-1,1)*h*.12,h*(.5+.13*k),z+rng.uniform(-1,1)*h*.12),h*(.26-.045*k),'REF_Drzewo',9,6)
    add(c,'REF_Drzewa_Park',mb)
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
def lamps(on):
    for o in bpy.data.objects:
        if o.type=='LIGHT' and not o.name.startswith('REF'): o.hide_render=not on
    for n,v in(('BO_Emisja_Maszt',14),('BO_Emisja_Wnetrze',6),('BO_Emisja_Tablica',3.2)):
        for m in bpy.data.materials:
            if m.name.startswith(n): next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED').inputs['Emission Strength'].default_value=v if on else (0.9 if 'Tablica' in n else 0)
def night_context():
    m=bpy.data.materials['REF_OknoZyje']; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Emission Color'].default_value=(1,.62,.3,1); b.inputs['Emission Strength'].default_value=.16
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
    """Tylko podglad po deszczu: ciemniejsza, gladsza nawierzchnia i kaluze z szumu w skali swiata."""
    for n,r,dark,pud in(('BO_Kostka',.38,.62,.56),('REF_Chodnik',.4,.62,.57),('REF_Jezdnia',.3,.6,.55),('BO_Kraweznik',.35,.65,.6),('BO_StrefaGosp',.35,.7,.6),('BO_StrefaGosc',.35,.7,.6),('BO_TrawaA',.55,.8,.9),('BO_TrawaB',.55,.8,.9),('BO_Linia',.45,.85,.9),('BO_Dach',.3,.7,.6)):
        m=bpy.data.materials.get(n)
        if not m: continue
        nt=m.node_tree; b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); c0=b.inputs['Base Color'].default_value[:3]
        g=nt.nodes.new('ShaderNodeNewGeometry'); ns=nt.nodes.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value=.55; ns.inputs['Detail'].default_value=3; nt.links.new(g.outputs['Position'],ns.inputs['Vector'])
        rr=nt.nodes.new('ShaderNodeMapRange'); rr.inputs['From Min'].default_value=pud-.03; rr.inputs['From Max'].default_value=pud+.03; rr.inputs['To Min'].default_value=r; rr.inputs['To Max'].default_value=.03; nt.links.new(ns.outputs[0],rr.inputs['Value']); nt.links.new(rr.outputs[0],b.inputs['Roughness'])
        cr=nt.nodes.new('ShaderNodeMapRange'); cr.data_type='FLOAT_VECTOR'; 
        mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; A=[s for s in mx.inputs if s.type=='RGBA']; A[0].default_value=(*[x*dark for x in c0],1); A[1].default_value=(*[x*dark*.72 for x in c0],1); f2=nt.nodes.new('ShaderNodeMapRange'); f2.inputs['From Min'].default_value=pud-.06; f2.inputs['From Max'].default_value=pud+.02; nt.links.new(ns.outputs[0],f2.inputs['Value']); nt.links.new(f2.outputs[0],mx.inputs[0]); nt.links.new([s for s in mx.outputs if s.type=='RGBA'][0],b.inputs['Base Color']); nt.nodes.remove(cr)
def cam(pos,tgt,lens=28,name='KAM'):
    c=bpy.data.cameras.new(name); c.lens=lens; c.clip_end=600; c.clip_start=.05; o=bpy.data.objects.new(name,c); ref_collection().objects.link(o); o.location=U2B(pos); o.rotation_euler=(Vector(U2B(tgt))-Vector(U2B(pos))).to_track_quat('-Z','Y').to_euler(); return o
def engine(w,h,spp,exposure=0):
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.device='CPU'; s.cycles.samples=spp; s.cycles.use_adaptive_sampling=True; s.cycles.adaptive_threshold=.03; s.cycles.use_denoising=True; s.cycles.denoiser='OPENIMAGEDENOISE'; s.cycles.max_bounces=5; s.cycles.transparent_max_bounces=24; s.cycles.caustics_reflective=False; s.cycles.caustics_refractive=False; s.cycles.sample_clamp_indirect=4
    s.render.resolution_x=w; s.render.resolution_y=h; s.render.resolution_percentage=100; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast'; s.view_settings.exposure=exposure; s.render.image_settings.file_format='JPEG'; s.render.image_settings.quality=90; s.render.use_persistent_data=True
RED=('Gospodarz','4f8a30');WHT=('Gosc','d9dcdc');BLK=('Sedzia','1d2022');GRY=('Widz','7c8288');ORG=('Skala','c8742c')
