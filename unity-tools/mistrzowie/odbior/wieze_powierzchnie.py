"""Wypalenie dwóch proceduralnych materiałów z V10 do albedo i normalnej stycznej."""
from pathlib import Path
import sys
import bpy

out=Path(sys.argv[sys.argv.index('--')+1])
surfaces = [('T15','MM • T15 • wapien jasny',4.64,3.0), ('T19','MM • T19 • klinkier',2.192,1.312)]
# A separate scene keeps every source object intact and out of the bake.
sc=bpy.data.scenes.new('Bake')
bpy.context.window.scene=sc
sc.render.engine='CYCLES'
sc.cycles.samples=4
sc.render.bake.margin=0
sc.render.bake.use_pass_direct=False
sc.render.bake.use_pass_indirect=False
sc.render.bake.use_pass_color=True
sc.render.bake.normal_space='TANGENT'
sc.render.bake.normal_g='POS_Y'
bpy.ops.mesh.primitive_plane_add(size=1)
p=bpy.context.object
for key,matname,width,height in surfaces:
    p.data.materials.clear()
    mat=bpy.data.materials[matname].copy()
    p.data.materials.append(mat)
    nodes=mat.node_tree.nodes
    brick=next(n for n in nodes if n.type=='TEX_BRICK')
    scale=nodes.new('ShaderNodeVectorMath')
    scale.operation='MULTIPLY'
    scale.inputs[1].default_value=(width,height,1)
    links=mat.node_tree.links
    links.new(brick.inputs['Vector'].links[0].from_socket,scale.inputs[0])
    links.new(scale.outputs[0],brick.inputs['Vector'])
    for v in p.data.vertices:
        v.co.x=(width/2 if v.co.x>0 else -width/2)
        v.co.y=(height/2 if v.co.y>0 else -height/2)
    tex=nodes.new('ShaderNodeTexImage')
    for kind in ['DIFFUSE','NORMAL']:
        tex.image=bpy.data.images.new(key+kind,width=1024,height=1024,alpha=False)
        if kind=='NORMAL':tex.image.colorspace_settings.name='Non-Color'
        nodes.active=tex
        result=bpy.ops.object.bake(type=kind)
        assert 'FINISHED' in result
        tex.image.filepath_raw=str(out/(key+'_'+kind+'.png'))
        tex.image.file_format='PNG'
        tex.image.save()
