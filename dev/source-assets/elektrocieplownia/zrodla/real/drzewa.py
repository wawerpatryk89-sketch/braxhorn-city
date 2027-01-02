"""orthographic cut-outs of scanned Poly Haven trees -> drz/<id>_<k>.png (1024, RGBA, trunk foot at the bottom centre) + size in metres"""
import bpy,sys,json,os,math; from mathutils import Vector
i=sys.argv[1]; os.makedirs('drz',exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f'mod/{i}/m.gltf'); sc=bpy.context.scene; O=[o for o in bpy.data.objects if o.type=='MESH']
for o in O: print('OB',o.name,[round(x,1) for x in o.dimensions],len(o.data.polygons),[m.name for m in o.data.materials])
if len(sys.argv)<3: sys.exit()
w=bpy.data.worlds.new('W'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(1,1,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=1.15
sc.render.engine='CYCLES'; c=sc.cycles; c.device='CPU'; c.samples=48; c.use_denoising=False; c.transparent_max_bounces=32; c.max_bounces=4; c.diffuse_bounces=3; sc.render.film_transparent=True; sc.render.resolution_x=sc.render.resolution_y=int(sys.argv[3]) if len(sys.argv)>3 else 1024; sc.view_settings.view_transform='Standard'; sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGBA'; sc.render.use_persistent_data=True
cd=bpy.data.cameras.new('C'); co=bpy.data.objects.new('C',cd); sc.collection.objects.link(co); sc.camera=co; cd.type='ORTHO'; cd.clip_end=500; roots={}
names=sys.argv[2].split(',')
for k,n in enumerate(names):
    G=[o for o in O if o.name.startswith(n)]
    for o in O: o.hide_render=o not in G
    P=[o.matrix_world@Vector(b) for o in G for b in o.bound_box]; lo=[min(p[a] for p in P) for a in range(3)]; hi=[max(p[a] for p in P) for a in range(3)]; H=hi[2]-lo[2]; tr=G[0].matrix_world.translation; S=max(H,2*max(hi[0]-tr.x,tr.x-lo[0]),2*max(hi[1]-tr.y,tr.y-lo[1]))*1.01
    cd.ortho_scale=S
    for v in range(2):
        a=v*math.pi/2; co.location=(tr.x+100*math.sin(a),tr.y-100*math.cos(a),lo[2]+S/2); co.rotation_euler=(math.pi/2,0,a); sc.render.filepath=f'{os.getcwd()}/drz/{i}_{k}_{v}.png'; bpy.ops.render.render(write_still=True)
    json.dump(dict(S=S,H=H),open(f'drz/{i}_{k}.json','w')); print('TREE',i,n,round(H,1),round(S,1))
