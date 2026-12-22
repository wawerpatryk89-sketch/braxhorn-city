# podgląd plików gry w Blenderze: tylko wypalone światło, tak jak policzy je shader
from wspolne import *
from mathutils import Vector,Matrix
bpy.ops.wm.read_factory_settings(use_empty=True); S=bpy.context.scene; O=json.load(open(G+'opis.json')); T=G+'tex/'
bpy.ops.import_scene.gltf(filepath=G+'Restauracja.glb')
def tex(nt,f,data=False):
    if not os.path.exists(T+f): return None
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(T+f,check_existing=True); t.image.colorspace_settings.name='Non-Color' if data else 'sRGB'; return t
EXP=float(os.environ.get('EXP','.99'))
def swiecacy(m,kf,ef=None,emoc=1,alfa=False,stala=None,kolor=None):
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); L=nt.links.new; o=nt.nodes.new('ShaderNodeOutputMaterial'); e=nt.nodes.new('ShaderNodeEmission')
    a=nt.nodes.new('ShaderNodeVertexColor'); a.layer_name='Color' if False else m.get('vc','Color'); sq=nt.nodes.new('ShaderNodeVectorMath'); sq.operation='MULTIPLY'; L(a.outputs[0],sq.inputs[0]); L(a.outputs[0],sq.inputs[1]); sc=nt.nodes.new('ShaderNodeVectorMath'); sc.operation='SCALE'; sc.inputs['Scale'].default_value=O['emaks']/math.pi*EXP; L(sq.outputs[0],sc.inputs[0])
    if stala is not None: sc.inputs['Scale'].default_value=0
    k=tex(nt,kf) if kf else None; V=lambda op,a,b_=None:(lambda n:(setattr(n,'operation',op),L(a,n.inputs[0]),(setattr(n.inputs[1],'default_value',b_) if isinstance(b_,tuple) else L(b_,n.inputs[1]) if b_ else None),n.outputs[0])[-1])(nt.nodes.new('ShaderNodeVectorMath'))
    q_=sc.outputs[0]; w_=V('DIVIDE',V('MULTIPLY',q_,V('ADD',V('MULTIPLY',q_,(.06,)*3),(1,1,1))),V('ADD',V('MULTIPLY',q_,(.42,)*3),(1,1,1)))
    mu=nt.nodes.new('ShaderNodeVectorMath'); mu.operation='MULTIPLY'; L(w_,mu.inputs[0])
    if stala is not None: r=nt.nodes.new('ShaderNodeRGB'); r.outputs[0].default_value=(*(tuple(stala) if hasattr(stala,'__len__') else (stala,)*3),1); L(r.outputs[0],mu.inputs[0])
    if k: L(k.outputs[0],mu.inputs[1])
    else: mu.inputs[1].default_value=kolor or (.5,.5,.5)
    last=mu
    if ef: q=tex(nt,ef); s2=nt.nodes.new('ShaderNodeVectorMath'); s2.operation='SCALE'; s2.inputs['Scale'].default_value=emoc; L(q.outputs[0],s2.inputs[0]); ad=nt.nodes.new('ShaderNodeVectorMath'); ad.operation='ADD'; L(mu.outputs[0],ad.inputs[0]); L(s2.outputs[0],ad.inputs[1]); last=ad
    L(last.outputs[0],e.inputs[0]); out=e
    if alfa and k: tr=nt.nodes.new('ShaderNodeBsdfTransparent'); mx=nt.nodes.new('ShaderNodeMixShader'); gt=nt.nodes.new('ShaderNodeMath'); gt.operation='GREATER_THAN'; gt.inputs[1].default_value=.4; L(k.outputs[1],gt.inputs[0]); L(gt.outputs[0],mx.inputs[0]); L(tr.outputs[0],mx.inputs[1]); L(e.outputs[0],mx.inputs[2]); out=mx
    L(out.outputs[0],o.inputs[0])
def szklo(m,k,f):
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); o=nt.nodes.new('ShaderNodeOutputMaterial'); t=nt.nodes.new('ShaderNodeBsdfTransparent'); e=nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(*k,1); mx=nt.nodes.new('ShaderNodeMixShader'); mx.inputs[0].default_value=f; nt.links.new(t.outputs[0],mx.inputs[1]); nt.links.new(e.outputs[0],mx.inputs[2]); nt.links.new(mx.outputs[0],o.inputs[0])
vc=next((a.name for x in bpy.data.meshes for a in x.color_attributes),'Color')
for m in list(bpy.data.materials):
    n=m.name; m['vc']=vc
    if n=='szyba': szklo(m,(.02,.03,.03),.12)
    elif n=='krysztal': szklo(m,(.5,.42,.32),.16)
    elif n=='plomien': szklo(m,(3,1,.2),.6)
    elif n=='paleta': swiecacy(m,'paleta_k.png','paleta_e.png',O['swiecenie'])
    elif n=='onyks': swiecacy(m,None,'onyks_e.jpg',1.25,kolor=(.05,.03,.02))
    else: swiecacy(m,n+'_k.png' if os.path.exists(T+n+'_k.png') else n+'_k.jpg',alfa=os.path.exists(T+n+'_k.png'))
KO=json.load(open(G+'kostki.json')); Z=[]
if os.environ.get('LUDZIE','1')=='1':
    for f in sorted(os.listdir(G)):
        if not(f.startswith('zaloga_') and f.endswith('.json')): continue
        I=json.load(open(G+f)); pre=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=G+'Zaloga_'+f[7:-5]+'.glb'); nw=[o for o in bpy.data.objects if o not in pre]; r=[o for o in nw if o.parent is None]
        jl=np.mean(KO[I['kto']]['lampy'],0)*.315; jl=jl/(1+jl*.42)
        for o in r: o.matrix_world=Matrix.Translation(I['miejsce'])@Matrix.Rotation(I['obrot'],4,'Z')@o.matrix_world
        for m in {s.material for o in nw if o.type=='MESH' for s in o.material_slots if s.material}:
            n=re.sub(r'\.\d{3}$','',m.name)[2:]; m['vc']='Color'
            if n.startswith('k_'): q=I['kolory'].get(n,dict(kolor=[.5]*3)); swiecacy(m,None,stala=jl,kolor=q['kolor'][:3])
            elif n.endswith('_wlosy'): swiecacy(m,'wlosy_k.png',alfa=True,stala=jl*.12)
            else: swiecacy(m,n+'_k.png' if os.path.exists(T+n+'_k.png') else n+'_k.jpg',alfa=os.path.exists(T+n+'_k.png'),stala=jl)
S.render.engine='CYCLES'; S.cycles.device='CPU'; S.cycles.samples=6; S.cycles.use_denoising=False; S.cycles.max_bounces=0; S.cycles.transparent_max_bounces=16; S.render.resolution_x=960; S.render.resolution_y=540; S.view_settings.view_transform='Standard'; S.world=bpy.data.worlds.new('w'); S.world.use_nodes=True; S.world.node_tree.nodes['Background'].inputs[0].default_value=(.16,.20,.30,1)
cam=bpy.data.objects.new('k',bpy.data.cameras.new('k')); S.collection.objects.link(cam); S.camera=cam; cam.data.clip_start=.03
KAD={'taras':((-24,-22,2.2),(-4,-4,3.5),24),'hol':((1.5,-7.6,2.1),(3,3,2.4),22),'sala':((2.5,-2.6,2.3),(-14,-.5,1.9),24),'bar':((11.2,2.2,1.95),(11.2,8,2.2),24),'kuchnia':((-9.5,1.4,2.1),(-15.5,6.5,1.7),26),'stolik':((-8.6,-4.3,2.0),(-10.5,-1.6,1.35),32),'antresola':((-6,7.5,6.1),(3,-4,4.2),20),'ulica':((9,20,2.3),(3,9,3.4),26),'kelner':((-10.1,-2.2,2.05),(-10.4,-.93,1.95),50),'hostessa':((.9,-3.3,1.95),(1.36,-1.75,1.75),50),'kelnerka':((-10.9,-1.6,1.95),(-12.35,-.45,1.75),45),'barman':((11.2,4.6,2.0),(11.2,6.4,1.75),45),'stol':((-12.0,-3.2,1.65),(-10.4,-1.95,1.25),35)}
for k in sys.argv[1:]:
    p,c,f=KAD[k]; cam.location=p; cam.rotation_euler=(Vector(c)-Vector(p)).to_track_quat('-Z','Y').to_euler(); cam.data.lens=f; S.frame_set(40); S.render.filepath=W+'podglad_'+k+'.png'; bpy.ops.render.render(write_still=True)
