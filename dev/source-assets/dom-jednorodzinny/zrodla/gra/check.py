import sys; sys.path.insert(0,'/home/claude/dom/src')
import bpy,math,shot,re
a=sys.argv[1:]; lod=int(a[0]); cams=a[1].split(','); W,H=int(a[2]),int(a[3]); back='back' in a; sam=int(next((x[1:] for x in a if x.startswith('s') and x[1:].isdigit()),16)); col='col' in a
bpy.ops.wm.open_mainfile(filepath='/home/claude/dom/out/Dom.blend'); sc=bpy.context.scene
keep={o.name:(o.matrix_world.copy(),o.data.lens) for o in bpy.data.objects if o.type=='CAMERA'}
ev={}
for i,c in enumerate(sorted(keep),1): sc.frame_set(i); ev[c]=sc.view_settings.exposure
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
bpy.ops.import_scene.gltf(filepath='/home/claude/game/out/Dom_Jednorodzinny.glb')
r=bpy.data.objects['Dom_Jednorodzinny']; r.rotation_mode='XYZ'; r.rotation_euler=(0,0,math.pi); r.location=(2,-12.5,-.30)
for o in bpy.data.objects:
    m=re.search(r'_LOD(\d)$',o.name)
    if m: o.hide_render=int(m[1])!=lod
    if o.name.startswith('COL_'): o.hide_render=not col
if lod:   # brak poziomu = obiekt niewidoczny
    pass
if 'otw' in a:   # poza otwarta z klipów Otworz_
    import json,struct,numpy as np
    from mathutils import Quaternion
    f=open('/home/claude/game/out/Dom_Jednorodzinny.glb','rb').read(); n=struct.unpack('<I',f[12:16])[0]; J=json.loads(f[20:20+n]); B=f[28+n:]
    for an in J['animations']:
        if an['name'].startswith('Otworz_'):
            for c in an['channels']:
                ac=J['accessors'][an['samplers'][c['sampler']]['output']]; bv=J['bufferViews'][ac['bufferView']]; k=4 if ac['type']=='VEC4' else 3; v=np.frombuffer(B,np.float32,ac['count']*k,bv['byteOffset']).reshape(-1,k)[-1]; o=bpy.data.objects[J['nodes'][c['target']['node']]['name']]
                o.animation_data_clear()
                if k==3: o.location=(v[0],-v[2],v[1])
                else: o.rotation_mode='QUATERNION'; o.rotation_quaternion=Quaternion((v[3],v[0],-v[2],v[1]))
if back:
    for m in bpy.data.materials:
        if m.use_backface_culling:
            nt=m.node_tree; o=next(n for n in nt.nodes if n.type=='OUTPUT_MATERIAL'); s=o.inputs[0].links[0].from_socket; g=nt.nodes.new('ShaderNodeNewGeometry'); e=nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=(1,0,1,1); e.inputs[1].default_value=3; x=nt.nodes.new('ShaderNodeMixShader'); nt.links.new(g.outputs['Backfacing'],x.inputs[0]); nt.links.new(s,x.inputs[1]); nt.links.new(e.outputs[0],x.inputs[2]); nt.links.new(x.outputs[0],o.inputs[0])
cc=sc.collection
for n,(mw,l) in keep.items(): d=bpy.data.cameras.new(n); d.lens=l; d.sensor_width=36; d.clip_start=.05; d.clip_end=2000; o=bpy.data.objects.new(n,d); o.matrix_world=mw; cc.objects.link(o)
for m in bpy.data.materials:   # Unity liczy trawę normalną w górę z obu stron; Cycles wymaga do tego przepuszczania światła
    if m.name=='karta_trawa':
        nt=m.node_tree; N=nt.nodes; L=nt.links; b=next(n for n in N if n.type=='BSDF_PRINCIPLED'); src=b.inputs['Base Color'].links[0].from_socket; al=b.inputs['Alpha'].links[0].from_socket; o=next(n for n in N if n.type=='OUTPUT_MATERIAL'); d=N.new('ShaderNodeBsdfDiffuse'); t=N.new('ShaderNodeBsdfTranslucent'); q=N.new('ShaderNodeBsdfTransparent'); x=N.new('ShaderNodeAddShader'); y=N.new('ShaderNodeMixShader'); [L.new(src,k.inputs[0]) for k in (d,t)]; L.new(d.outputs[0],x.inputs[0]); L.new(t.outputs[0],x.inputs[1]); L.new(al,y.inputs[0]); L.new(q.outputs[0],y.inputs[1]); L.new(x.outputs[0],y.inputs[2]); L.new(y.outputs[0],o.inputs[0])
for o in bpy.data.objects:
    if o.name.startswith('Trawa_kepki'): o.visible_shadow=False
shot.world('/home/claude/dom/hdri/sky_4k.hdr',104)
me=bpy.data.meshes.new('pole'); me.from_pydata([(-400,-400,-.36),(400,-400,-.36),(400,400,-.36),(-400,400,-.36)],[],[(0,1,2,3)]); mt=bpy.data.materials.new('pole'); mt.use_nodes=True; b=next(n for n in mt.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(.10,.16,.03,1); b.inputs['Roughness'].default_value=1; me.materials.append(mt); cc.objects.link(bpy.data.objects.new('pole',me))
for c in sorted(keep):
    k=c.split('_')[1]
    if k not in cams: continue
    shot.setup(sam,(W,H),ev=ev[c]); sc.render.use_simplify=True; sc.cycles.texture_limit_render='2048'; sc.cycles.transparent_max_bounces=32
    for o in bpy.data.objects:
        if o.type=='LIGHT': o.hide_render=k in('01','02','03','15'); o.data.energy=55; o.data.shadow_soft_size=.25
    rg=next((x[4:] for x in a if x.startswith('reg=')),None)
    if rg: q=[float(v) for v in rg.split(',')]; sc.render.use_border=True; sc.render.use_crop_to_border=True; sc.render.border_min_x,sc.render.border_min_y,sc.render.border_max_x,sc.render.border_max_y=q
    shot.render(c,f'/tmp/g/{"z_" if rg else ""}{c}_L{lod}{"_back" if back else ""}{"_col" if col else ""}{"_otw" if "otw" in a else ""}.png')
