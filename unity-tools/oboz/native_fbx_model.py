"""Lossless mesh/skin transfer from an actual FBX to the camp's native format.

Blender only. Triangulation and normal/UV seam splits preserve every source
vertex; no remeshing, weight replacement, body proportion or material redesign.
"""
import gzip
import hashlib
import json
import math
from pathlib import Path

import bpy
from mathutils import Matrix,Vector


def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def matrix(m):return [float(m[r][c]) for c in range(4) for r in range(4)]
def dump(path,value):
    raw=json.dumps(value,ensure_ascii=False,separators=(',',':'),allow_nan=False).encode()
    Path(path).write_bytes(gzip.compress(raw,mtime=0))


def export_model(file,output,source):
    if sha(file)!=source['model_sha256']:raise ValueError('Unexpected native model source')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file),use_anim=False,use_image_search=True)
    rig,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    obj,=[o for o in bpy.context.scene.objects if o.type=='MESH']
    mesh=obj.data
    if len(mesh.vertices)!=source['source_vertices'] or len(rig.data.bones)!=source['source_bones']:
        raise ValueError('Native model geometry/skeleton changed')
    if any(o.constraints for o in (rig,obj)) or any(p.constraints for p in rig.pose.bones):
        raise ValueError('Unverified source constraint')
    if len(mesh.materials)!=1 or any(m.type!='ARMATURE' for m in obj.modifiers):
        raise ValueError('Unverified mesh modifier/material layout')
    if any(m.use_deform_preserve_volume for m in obj.modifiers if m.type=='ARMATURE'):
        raise ValueError('Dual quaternion skinning requires a different native representation')
    if rig.animation_data:
        rig.animation_data.action=None
        for track in rig.animation_data.nla_tracks:track.mute=True
    for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
    if mesh.shape_keys:
        for key in mesh.shape_keys.key_blocks:key.value=0
    bpy.context.view_layer.update()
    points=[obj.matrix_world@v.co for v in mesh.vertices]
    height=max(v.z for v in points)-min(v.z for v in points)
    scale=source['height_metres']/height
    up=Matrix.Rotation(-math.pi/2,4,'X')
    def point(name):return rig.matrix_world@rig.data.bones['mixamorig:'+name].head_local
    forward=sum((point(s+'ToeBase')-point(s+'Foot') for s in ('Left','Right')),Vector())
    forward=up.to_3x3()@forward;forward.y=0
    if forward.length<.01:raise ValueError('Source model has no stable facing direction')
    yaw=math.atan2(forward.z,forward.x)
    basis=Matrix.Scale(scale,4)@Matrix.Rotation(yaw,4,'Y')@up
    rig_world=basis@rig.matrix_world;mesh_world=basis@obj.matrix_world
    actor=source['id']
    rows=[{'id':actor+':Stage','name':'Stage','parent':-1,'path':'','matrix':matrix(Matrix.Identity(4))},
          {'id':actor+':Armature','name':'Armature','parent':0,'path':'Armature','matrix':matrix(rig_world)}]
    bones=[];indices={}
    def add(b):
        if b.parent and b.parent.name not in indices:add(b.parent)
        if b.name in indices:return
        parent=indices[b.parent.name] if b.parent else 1
        name=b.name.replace(':','')
        local=b.parent.matrix_local.inverted()@b.matrix_local if b.parent else b.matrix_local
        indices[b.name]=len(rows);bones.append(b)
        rows.append({'id':actor+':'+name,'name':name,'parent':parent,'path':rows[parent]['path']+'/'+name,'matrix':matrix(local)})
    for b in rig.data.bones:add(b)
    mi=len(rows);rows.append({'id':actor+':'+obj.name,'name':obj.name,'parent':0,'path':obj.name,'matrix':matrix(mesh_world)})
    by_name={b.name:i for i,b in enumerate(bones)}
    weights=[]
    for v in mesh.vertices:
        values=[]
        for g in v.groups:
            if g.weight<=0:continue
            name=obj.vertex_groups[g.group].name
            if name not in by_name:raise ValueError('Weighted non-skeleton vertex group '+name)
            values.append((by_name[name],float(g.weight)))
        total=sum(w for _,w in values)
        if total<=0 or abs(total-1)>.001:raise ValueError('Unnormalised native skin weights')
        weights.append([(i,w/total) for i,w in values])
    mesh.calc_loop_triangles()
    verts=[];lookup={};index=[];positions=[];normals=[]
    channels=[[] for _ in mesh.uv_layers]
    for tri in mesh.loop_triangles:
        for loop in tri.loops:
            vi=mesh.loops[loop].vertex_index
            n=tuple(mesh.corner_normals[loop].vector)
            uvs=tuple(tuple(uv.data[loop].uv) for uv in mesh.uv_layers)
            key=(vi,n,uvs)
            if key not in lookup:
                lookup[key]=len(verts);verts.append(vi)
                positions.extend(mesh.vertices[vi].co);normals.extend(n)
                for channel,uv in zip(channels,uvs):channel.extend(uv)
            index.append(lookup[key])
    used=set(verts)
    for v in mesh.vertices:
        if v.index in used:continue
        verts.append(v.index);positions.extend(v.co);normals.extend(v.normal)
        for channel in channels:channel.extend((0.,0.))
    def attr(values,n):return {'itemSize':n,'array':values}
    attrs={'position':attr(positions,3),'normal':attr(normals,3)}
    for i,channel in enumerate(channels):attrs['uv' if i==0 else 'uv'+str(i+1)]=attr(channel,2)
    maximum=max(map(len,weights))
    for group in range(max(2,(maximum+3)//4)):
        ids=[];values=[]
        for vi in verts:
            four=weights[vi][group*4:group*4+4]
            ids.extend([i for i,_ in four]+[0]*(4-len(four)))
            values.extend([w for _,w in four]+[0.]*(4-len(four)))
        suffix='' if group==0 else str(group+1)
        attrs['skinIndex'+suffix]=attr(ids,4);attrs['skinWeight'+suffix]=attr(values,4)
    shapes=[]
    if mesh.shape_keys:
        original=mesh.shape_keys.key_blocks[0]
        for key in list(mesh.shape_keys.key_blocks)[1:]:
            shapes.append({'name':key.name,'weight':100,
                           'deltaVertices':[float(v) for i in verts for v in key.data[i].co-original.data[i].co]})
    record={'node':mi,'attributes':attrs,'index':index,'bones':[indices[b.name] for b in bones],
            'bindMatrix':matrix(mesh_world),'inverses':[matrix((rig_world@b.matrix_local).inverted()) for b in bones],
            'blendShapes':shapes}
    output.mkdir(parents=True,exist_ok=True)
    dump(output/'model.bytes',{'schema':1,'who':actor,'nodes':rows,'meshes':[record]})
    return rows,{'source_height':height,'height_metres':source['height_metres'],'unit_scale':scale,
                 'native_facing_yaw':math.degrees(yaw),'source_vertices':len(mesh.vertices),
                 'exported_vertices':len(verts),'loose_vertices':len(mesh.vertices)-len(used),
                 'triangles':len(index)//3,'bones':len(bones),'max_weights':maximum,
                 'uv_channels':len(channels),'blend_shapes':[s['name'] for s in shapes]}
