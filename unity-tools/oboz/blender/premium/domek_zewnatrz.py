# Próbka „premium”: domek 3 i jego otoczenie. Tylko Blender — gra bez zmian.
import bpy,bmesh,math,random,sys,time
import numpy as np
from mathutils import Vector,Matrix,noise
T0=time.time(); random.seed(7); np.random.seed(7)
tryb=sys.argv[1]; spp=int(sys.argv[2]); szer=int(sys.argv[3])
bpy.ops.wm.open_mainfile(filepath='/home/claude/blend/oboz.blend'); sc=bpy.context.scene
ob={o['unity_id']:o for o in bpy.data.objects if 'unity_id' in o}
kol=bpy.data.collections.new('PRÓBKA PREMIUM'); sc.collection.children.link(kol)
licz=[0]
def dodaj(n,me): licz[0]+=1; o=bpy.data.objects.new(f'{n} {licz[0]:05d}',me); kol.objects.link(o); return o
def lin(h): h=h.lstrip('#'); return [((int(h[i:i+2],16)/255+.055)/1.055)**2.4 if int(h[i:i+2],16)>10 else int(h[i:i+2],16)/255/12.92 for i in (0,2,4)]
def mat(n,h,r=.7,m=0,e=None,moc=0):
    a=bpy.data.materials.new(n); a.use_nodes=True; b=next(x for x in a.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*lin(h),1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m
    if e: b.inputs['Emission Color'].default_value=(*lin(e),1); b.inputs['Emission Strength'].default_value=moc
    return a
def bsdf(a): return next(x for x in a.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
def kopia(o,mnoznik,szor=None,nazwa='premium'):
    # Ta sama tekstura właściciela/CC0, tylko ciemniejsza bejca.
    for i,s in enumerate(o.material_slots):
        if not s.material: continue
        k=s.material.name+' · '+nazwa; a=bpy.data.materials.get(k)
        if not a:
            a=s.material.copy(); a.name=k; b=bsdf(a); nt=a.node_tree; w=b.inputs['Base Color']
            mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(*mnoznik,1)
            if w.is_linked: nt.links.new(w.links[0].from_socket,mx.inputs[6])
            else: mx.inputs[6].default_value=w.default_value
            nt.links.new(mx.outputs[2],w)
        s.link='OBJECT'; s.material=a
def klocek(bm,c,r,obr=None,faz=.012):
    m=Matrix.Translation(c)@(obr or Matrix())@Matrix.Diagonal((*r,1)); g=bmesh.ops.create_cube(bm,size=1,matrix=m); e={x for v in g['verts'] for x in v.link_edges}
    bmesh.ops.bevel(bm,geom=list(e),offset=min(faz,min(r)*.3),segments=2,affect='EDGES',profile=.6)
def zapisz(n,bm,ma,gladko=False):
    me=bpy.data.meshes.new(n); bm.to_mesh(me); bm.free(); me.materials.append(ma); o=dodaj(n,me)
    if gladko: me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
    return o
gr=next(o for o in bpy.data.objects if 'Podłoże — trawnik' in o.get('unity_sciezka','')); inv=gr.matrix_world.inverted()
from mathutils.bvhtree import BVHTree
bvh=BVHTree.FromPolygons([gr.matrix_world@v.co for v in gr.data.vertices],[tuple(p.vertices) for p in gr.data.polygons])
def ziemia(x,y): h=bvh.ray_cast(Vector((x,y,20)),Vector((0,0,-1)))[0]; return h.z if h else 0
if tryb=='po':
    D={o['unity_sciezka'].split('/',1)[1]:o for o in ob.values() if '/Domek 3/' in o['unity_sciezka']}
    deski=ob[2656].material_slots[0].material
    # 1. drewno: bale miodowo-brązowe, konstrukcja i ganek w ciemnej bejcy, blacha dachu antracytowa
    kopia(ob[1046],(.62,.42,.27),nazwa='bejca miodowa'); kopia(ob[2656],(.33,.27,.23),nazwa='bejca ciemna'); kopia(ob[2751],(.20,.17,.15),nazwa='bejca ciemna futryna'); kopia(ob[2091],(.20,.23,.22),nazwa='antracyt')
    # 2. szczyt dachu zamknięty deskami na zakład + okienko strychu
    x=-46.10; ym=-18.0; pol=3.12; dol=2.86; gora=4.02
    bm=bmesh.new(); y=ym-pol
    while y<ym+pol-.02:
        s=.165; h=max(.03,(gora-dol)*(1-abs(y+s/2-ym)/ (pol+.45))-.05); klocek(bm,Vector((x-(.012 if int(round((y-ym)/s))%2 else 0),y+s/2,dol+h/2)),(.035,s-.006,h),faz=.006); y+=s
    szc=zapisz('Szczyt z desek',bm,deski); kopia(szc,(.42,.34,.28),nazwa='bejca szczyt')
    me=szc.data; uv=me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        for li in p.loop_indices: v=me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv=(v.z*.9,v.y*.9+p.index//26*.37)
    # 3. okno strychu i światło w środku
    cieple=mat('ciepłe szkło','#FFC46B',.25,0,'#FFB45A',3.2); czarny=mat('stal czarna','#16181A',.42,.85); mosiadz=mat('mosiądz','#B08A45',.32,1)
    bm=bmesh.new(); klocek(bm,Vector((x-.03,ym,3.36)),(.03,.62,.34),faz=.004); zapisz('Okienko strychu',bm,cieple)
    bm=bmesh.new()
    for c,r in (((x-.05,ym,3.55),(.07,.76,.06)),((x-.05,ym,3.17),(.07,.76,.06)),((x-.05,ym-.35,3.36),(.07,.06,.44)),((x-.05,ym+.35,3.36),(.07,.06,.44)),((x-.05,ym,3.36),(.05,.03,.34))): klocek(bm,Vector(c),r)
    zapisz('Rama okienka',bm,czarny)
    # 4. drzwi: zielona bejca, okucia, wizjer
    kopia(ob[3136],(.13,.24,.15),nazwa='zielone drzwi')
    bm=bmesh.new()
    for z in (.62,1.86): klocek(bm,Vector((-46.235,-18.03,z)),(.014,.74,.055),faz=.005)
    for z in (.62,1.86):
        for d in (-.3,-.1,.1,.28): klocek(bm,Vector((-46.25,-18.03+d,z)),(.018,.022,.022),faz=.006)
    zapisz('Okucia drzwi',bm,czarny)
    bm=bmesh.new()
    for i in range(5):
        klocek(bm,Vector((-46.232,-18.36+i*.18,1.22)),(.006,.008,2.04),faz=.002)
    zapisz('Fugi desek drzwi',bm,mat('fuga','#0A0F0A',.95))
    # 5. kinkiety po obu stronach drzwi
    for dy in (-1.02,1.02):
        bm=bmesh.new(); klocek(bm,Vector((-46.2,ym+dy,2.12)),(.05,.12,.2)); klocek(bm,Vector((-46.31,ym+dy,2.2)),(.2,.03,.03)); klocek(bm,Vector((-46.4,ym+dy,2.14)),(.19,.19,.035)); klocek(bm,Vector((-46.4,ym+dy,1.86)),(.15,.15,.025))
        for a in (-.065,.065):
            for b in (-.065,.065): klocek(bm,Vector((-46.4+a,ym+dy+b,2.0)),(.012,.012,.27),faz=.002)
        zapisz('Kinkiet',bm,czarny)
        bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=16,v_segments=10,radius=.055,matrix=Matrix.Translation((-46.4,ym+dy,1.99))); zapisz('Żarówka',bm,mat('żarówka','#FFD9A0',.3,0,'#FFB25C',26),True)
        l=bpy.data.lights.new('ganek','POINT'); l.energy=26; l.color=(1,.62,.3); l.shadow_soft_size=.06; lo=bpy.data.objects.new('ganek',l); lo.location=(-46.62,ym+dy,2.0); kol.objects.link(lo)
    # 6. podmurówka z kamienia
    kamM=[]
    for i,h in enumerate(('#7B7A74','#8C877C','#6A6B69','#97907F')):
        a=mat(f'kamień {i}',h,.88); nt=a.node_tree; b=bsdf(a); nz=nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=9; nz.inputs['Detail'].default_value=8; cr=nt.nodes.new('ShaderNodeValToRGB'); c0=lin(h); cr.color_ramp.elements[0].color=(*[x*.45 for x in c0],1); cr.color_ramp.elements[0].position=.32; cr.color_ramp.elements[1].color=(*[min(1,x*1.25) for x in c0],1); cr.color_ramp.elements[1].position=.68
        tc=nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Object'],nz.inputs['Vector']); nt.links.new(nz.outputs[0],cr.inputs[0]); nt.links.new(cr.outputs[0],b.inputs['Base Color']); bu=nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=.55; bu.inputs['Distance'].default_value=.03; nt.links.new(nz.outputs[0],bu.inputs['Height']); nt.links.new(bu.outputs[0],b.inputs['Normal']); kamM.append(a)
    kamS=[]
    for i in range(8):
        bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=3,radius=.5); sf=Vector((random.uniform(0,50),i*7,3))
        for v in bm.verts:
            d=v.co.normalized(); v.co=d*(.42+.13*noise.noise(d*1.4+sf)+.04*noise.noise(d*4+sf)); v.co=Vector((max(-.36,min(.36,v.co.x)),max(-.33,min(.33,v.co.y)),max(-.3,min(.3,v.co.z))))
        me=bpy.data.meshes.new(f'kamień {i}'); bm.to_mesh(me); bm.free(); me.materials.append(kamM[i%4]); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); kamS.append(me)
    def kamien(x,y,z,sk,kat=None):
        o=dodaj('Kamień',random.choice(kamS)); r=kat if kat is not None else random.uniform(0,6.28)
        o.matrix_world=Matrix.Translation((x,y,z))@Matrix.Rotation(r,4,'Z')@Matrix.Rotation(random.uniform(-.25,.25),4,'X')@Matrix.Diagonal((*sk,1)); return o
    def rzad(p,q,odst=.3):
        p,q=Vector(p),Vector(q); n=max(1,int((q-p).length/odst))
        for i in range(n+1):
            c=p.lerp(q,i/n)
            if abs(c.y-ym)<.95 and c.x<-46: continue
            kamien(c.x+random.uniform(-.04,.04),c.y+random.uniform(-.04,.04),.08+random.uniform(-.03,.03),[random.uniform(.36,.5),random.uniform(.3,.4),random.uniform(.34,.46)],random.uniform(-.2,.2)+(math.pi/2 if abs(q.y-p.y)>1 else 0))
    rzad((-46.24,-21.2),(-46.24,-14.8)); rzad((-46.2,-21.22),(-37.9,-21.22))
    # 7. sąg drewna pod okapem od strony kamery
    kora=ob[255].material_slots[0].material; ciecia=[mat(f'przekrój drewna {i}',h,.85) for i,h in enumerate(('#A87C4E','#8F6640','#B98F61','#7C5737'))]; rdzen=mat('rdzeń','#6E4A2C',.9)
    def polano(x,y,z,r,dl):
        bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=11,radius1=r,radius2=r*.95,depth=dl,matrix=Matrix.Translation((x,y,z))@Matrix.Rotation(math.pi/2+random.uniform(-.03,.03),4,'X')@Matrix.Rotation(random.uniform(0,6),4,'Z'))
        for f in [f for f in bm.faces if len(f.verts)>4]:
            bmesh.ops.inset_region(bm,faces=[f],thickness=r*.14,depth=0); f.material_index=1; bmesh.ops.inset_region(bm,faces=[f],thickness=r*.52,depth=0); f.material_index=2
            for e in f.edges:
                for g in e.link_faces:
                    if g is not f: g.material_index=1
        me=bpy.data.meshes.new('Polano'); bm.to_mesh(me); bm.free(); me.materials.append(kora); me.materials.append(random.choice(ciecia)); me.materials.append(rdzen)
        u=me.uv_layers.new(name='UVMap')
        for p in me.polygons:
            p.use_smooth=abs(p.normal.y)<.5
            for li in p.loop_indices: v=me.vertices[me.loops[li].vertex_index].co; u.data[li].uv=(v.y*1.5,math.atan2(v.z-z,v.x-x)*.3)
        dodaj('Polano',me)
    zz=.14; n=15
    for w in range(7):
        for i in range(n-(w%2)): polano(-44.6+i*.172+(w%2)*.086+random.uniform(-.012,.012),-21.62+random.uniform(-.03,.03),.17+w*.148,random.uniform(.058,.08),.42)
    # 8. trawa, paprocie, krzaki — zagęszczone przy ścianach, ścieżkach i słupach, rzadsze na wydeptanym
    def kepka(n,wysk,rozr,kolory,szerk):
        bm=bmesh.new(); cl=bm.loops.layers.color.new('Kolor')
        for _ in range(n):
            a=random.uniform(0,6.283); r=rozr*math.sqrt(random.random())*.5; h=wysk*random.uniform(.55,1.1); prz=h*random.uniform(.18,.62); b=Vector((math.cos(a)*r,math.sin(a)*r,0)); k=a+random.uniform(-.9,.9); d=Vector((math.cos(k),math.sin(k),0)); bok=Vector((-d.y,d.x,0))*szerk*random.uniform(.7,1.25)
            c1=random.choice(kolory); pk=[(0,1),(.4,.85),(.75,.5),(1,.02)]; prev=None
            for t,s in pk:
                p=b+d*(prz*t*t)+Vector((0,0,h*(t-.12*t*t))); L=bm.verts.new(p-bok*s); R=bm.verts.new(p+bok*s)
                if prev:
                    f=bm.faces.new((prev[0],prev[1],R,L)); f.smooth=True
                    for l,tt in zip(f.loops,(prev[2],prev[2],t,t)): q=.45+.75*tt; l[cl]=(c1[0]*q,c1[1]*q,c1[2]*q,1)
                prev=(L,R,t)
        me=bpy.data.meshes.new('kępka'); bm.to_mesh(me); bm.free(); me.materials.append(trawaM); return me
    trawaM=bpy.data.materials.new('trawa premium'); trawaM.use_nodes=True; nt=trawaM.node_tree; b=bsdf(trawaM); vc=nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name='Kolor'; nt.links.new(vc.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.62; b.inputs['Transmission Weight'].default_value=0
    ziel=[lin(c) for c in('#7D9A45','#5F8236','#8FA552','#55742F','#B0AE66','#A79C62')]
    trawy=[kepka(38,.17,.36,ziel,.005) for _ in range(4)]+[kepka(22,.33,.3,ziel,.0055) for _ in range(3)]
    def paproc():
        bm=bmesh.new(); cl=bm.loops.layers.color.new('Kolor')
        for i in range(11):
            a=i/11*6.283+random.uniform(-.2,.2); d=Vector((math.cos(a),math.sin(a),0)); bok=Vector((-d.y,d.x,0)); dl=random.uniform(.5,.75); c1=lin(random.choice(('#4F7A32','#5E8A3A','#456B2B')))
            pt=lambda t:d*(dl*t)+Vector((0,0,dl*(1.15*t-1.05*t*t)))
            for j in range(1,15):
                t=j/15; q=.55+.6*t
                for zn in(-1,1):
                    w=dl*.34*math.sin(math.pi*min(1,t*.92+.12))*1.0; p0,p1=pt(t),pt(t+.045); k=pt(t+.05)+bok*zn*w-Vector((0,0,w*.22)); k2=pt(t+.075)+bok*zn*w*.55-Vector((0,0,w*.08))
                    f=bm.faces.new([bm.verts.new(v) for v in(p0,k,k2,p1)])
                    for l in f.loops: l[cl]=(c1[0]*q,c1[1]*q,c1[2]*q,1)
        me=bpy.data.meshes.new('paproć'); bm.to_mesh(me); bm.free(); me.materials.append(trawaM); return me
    papr=[paproc() for _ in range(3)]
    def wolne(x,y,m=0):
        if -46.3-m<x<-37.6 and -21.2-m<y<-14.8+m: return False       # domek
        if abs(y-ym)<.95 and -52.6<x<-46: return False                  # wejście
        if -52.6-m<x<-49.35+m: return False                             # ścieżka
        if x<-52.6 and abs(y-ym)<1.1: return False
        if -45<x<-41.9 and -21.95<y<-21.2: return False                # drewno
        return True
    def krawedz(x,y):
        return min(abs(x+46.3) if -21.4<y<-14.6 else 9,abs(y+21.25) if -46.3<x<-37.6 else 9,abs(x+49.35),abs(x+52.6),math.hypot(x+52.35,y+23),math.hypot(x+43,y+24.8),abs(abs(y-ym)-.95) if -49.3<x<-46 else 9)
    ile=0
    for _ in range(60000):
        x,y=random.uniform(-58,-38),random.uniform(-31,-11)
        if not wolne(x,y): continue
        g=noise.noise(Vector((x*.32,y*.32,3)))*.5+.5; k=math.exp(-krawedz(x,y)/.42); p=.05+.95*max(k,max(0,(g-.42)*2.0))
        if random.random()>p*.62: continue
        o=dodaj('Trawa',random.choice(trawy[:4] if random.random()<.8 else trawy[4:])); s=random.uniform(.65,1.25)*(1.0 if k>.3 else .8); o.location=(x,y,ziemia(x,y)-.01); o.rotation_euler=(random.uniform(-.1,.1),random.uniform(-.1,.1),random.uniform(0,6.28)); o.scale=(s,s,s*random.uniform(.8,1.15)); ile+=1
    for _ in range(900):
        x,y=random.uniform(-47.6,-38),random.uniform(-24.5,-13)
        if wolne(x,y,.12) and random.random()<math.exp(-min(abs(y+21.25),abs(x+46.3) if y>-21.4 else 9)/.35)*.2: o=dodaj('Paproć',random.choice(papr)); s=random.uniform(.55,1.0); o.location=(x,y,ziemia(x,y)-.02); o.rotation_euler=(0,0,random.uniform(0,6.28)); o.scale=(s,)*3
    for _ in range(75):
        x,y=random.uniform(-56,-39),random.uniform(-29,-12)
        if wolne(x,y,.05) and krawedz(x,y)<1.3: s=random.uniform(.12,.42); kamien(x,y,ziemia(x,y)+.03,(s,s*random.uniform(.8,1.2),s*.8))
    # 9. grunt: miękkie zielone placki zamiast jednolitego brązu
    ca=gr.data.color_attributes['Kolor']; n=len(gr.data.vertices); kolr=np.empty(n*4,np.float32); ca.data.foreach_get('color',kolr); kolr=kolr.reshape(-1,4); mw=gr.matrix_world
    for v in gr.data.vertices:
        p=mw@v.co
        if -62<p.x<-34 and -36<p.y<-6: kolr[v.index,1]=max(kolr[v.index,1],min(.85,.25+.75*max(0,noise.noise(Vector((p.x*.32,p.y*.32,3)))*.5+.5-.3)*2)); 
    ca.data.foreach_set('color',kolr.ravel()); print('trawa',ile,flush=True)
    # 10. światło: niskie, złote słońce od strony wejścia, chłodne cienie
    sun=next(o for o in bpy.data.objects if o.type=='LIGHT' and o.data.type=='SUN'); sun.data.energy=4.2; sun.data.color=(1,.80,.56); sun.data.angle=math.radians(1.2)
    sun.rotation_euler=(Vector((-46,-18,0))-Vector((-60,-33,8.6))).to_track_quat('-Z','Y').to_euler()
    sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=.25
print('scena gotowa',round(time.time()-T0,1),'s',flush=True)
c=bpy.data.cameras.new('k'); o=bpy.data.objects.new('k',c); sc.collection.objects.link(o); sc.camera=o; c.sensor_fit='VERTICAL'; c.clip_end=2500; c.angle=math.radians(46)
p,q=Vector((-51.0,-25.6,1.72)),Vector((-44.9,-18.3,1.72)); o.location=p; o.rotation_euler=(q-p).to_track_quat('-Z','Y').to_euler()
r=sc.render; r.engine='CYCLES'; sc.cycles.samples=spp; sc.cycles.use_denoising=True; sc.cycles.max_bounces=6; sc.cycles.transparent_max_bounces=12; r.resolution_x=szer; r.resolution_y=round(szer*.5); r.image_settings.file_format='JPEG'; r.image_settings.quality=93; r.filepath=f'/home/claude/blend/v/probka_{tryb}.jpg'
t=time.time(); bpy.ops.render.render(write_still=True); print('PROBKA',tryb,round(time.time()-t,1),'s')
if len(sys.argv)>4: bpy.ops.wm.save_as_mainfile(filepath=sys.argv[4],compress=True)
