import bpy,json,numpy as np,cv2,re,sys
sys.argv=['x']; src=open('/home/claude/blend/gra/kafle.py').read(); exec(src[:src.index("E=B+'exp")].replace('import bpy,','import bpy,'))
KOL=json.load(open(B+'gra/kolory.json')); bpy.ops.wm.open_mainfile(filepath=B+'premium_stanowiska.blend'); sc=bpy.context.scene; Z=[o for o in bpy.data.objects if o.name.startswith('Zrębki') and o.type=='MESH']; o=max(Z,key=lambda o:len(o.data.polygons)); bpy.data.batch_remove([q for q in bpy.data.objects if q is not o]); v=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',v); M=np.array(o.matrix_world); v=v.reshape(-1,3)@M[:3,:3].T+M[:3,3]; c=np.median(v,0); print('zrębki',o.name,len(o.data.polygons),v.min(0),v.max(0))
def emis(m,typ):
    nt=m.node_tree; nt.nodes.clear(); e=nt.nodes.new('ShaderNodeEmission'); u=nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0],u.inputs[0])
    if typ=='k': e.inputs[0].default_value=(*KOL[m.name]['kol'],1)
    else: g=nt.nodes.new('ShaderNodeNewGeometry'); a=nt.nodes.new('ShaderNodeVectorMath'); a.operation='MULTIPLY_ADD'; a.inputs[1].default_value=(.5,.5,.5); a.inputs[2].default_value=(.5,.5,.5); nt.links.new(g.outputs['Normal'],a.inputs[0]); nt.links.new(a.outputs[0],e.inputs[0])
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=1.5; k=bpy.data.objects.new('c',cam); k.location=(c[0],c[1],5); sc.collection.objects.link(k); sc.camera=k; r=sc.render; r.engine='CYCLES'; sc.cycles.samples=16; sc.cycles.use_denoising=False; r.resolution_x=r.resolution_y=N; r.film_transparent=False; sc.view_settings.view_transform='Raw'; sc.view_settings.exposure=0; r.image_settings.file_format='OPEN_EXR'; r.image_settings.color_depth='32'; R=[]
for typ in 'kn':
    for s in o.material_slots: emis(s.material,typ)
    w.node_tree.nodes['Background'].inputs[0].default_value=(.05,.032,.018,1) if typ=='k' else (.5,.5,1,1); w.node_tree.nodes['Background'].inputs[1].default_value=1
    r.filepath=B+'gra/tex/_z.exr'; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(r.filepath); im.colorspace_settings.name='Non-Color'; R.append(np.array(im.pixels[:],np.float32).reshape(N,N,4)[::-1,:,:3]); bpy.data.images.remove(im)
kk,nn=R; nn=nn*2-1; h=cv2.GaussianBlur(kk.mean(2),(0,0),1.2); zapisz('zrebki',bezszwu(kk,.12),bezszwu(nn,.12))
