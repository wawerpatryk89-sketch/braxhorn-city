#!/usr/bin/env python3
"""Export the pinned City Liga boxer, preserving his mesh, skin and 57 actions.

Run through bokser_fighter.py. This is an asset conversion, not a Unity build.
Only basis/unit conversion and the vertex splits required by UV seams occur.
"""
import gzip
import hashlib
import json
import math
from pathlib import Path
import struct
import sys
import zlib

import bpy
from mathutils import Matrix

HERE = Path(__file__).resolve().parent
SOURCE = json.loads((HERE / 'bokser_source.json').read_text())


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def matrix(m):
    return [float(m[r][c]) for c in range(4) for r in range(4)]


def dump(path, data, packed=False):
    raw = (json.dumps(data, ensure_ascii=False, separators=(',', ':'), allow_nan=False)+'\n').encode()
    Path(path).write_bytes(gzip.compress(raw, mtime=0) if packed else raw)


def png_pixel(path, rgba):
    # The source material has constant metallic=1 and roughness=1. A constant
    # packed texture expresses those same inputs in the existing camp shader.
    def chunk(kind, value):
        return struct.pack('>I', len(value))+kind+value+struct.pack('>I', zlib.crc32(kind+value)&0xffffffff)
    Path(path).write_bytes(b'\x89PNG\r\n\x1a\n'+
        chunk(b'IHDR', struct.pack('>2I5B', 1,1,8,6,0,0,0))+
        chunk(b'IDAT', zlib.compress(bytes((0,*rgba))))+chunk(b'IEND', b''))


def export(blend, output):
    if sha(blend) != SOURCE['blend_sha256']:
        raise ValueError('BOKSER: source blend does not match the accepted Liga package')
    if bpy.app.version < (4,3,0):
        raise RuntimeError('BOKSER: Blender 4.3 or newer is required for the source file')
    bpy.ops.wm.open_mainfile(filepath=str(blend), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    rig, = [o for o in scene.objects if o.type == 'ARMATURE']
    obj, = [o for o in scene.objects if o.type == 'MESH']
    mesh = obj.data
    expected = {a['klip']:a for a in SOURCE['actions']}
    if set(bpy.data.actions.keys()) != set(expected) or len(mesh.vertices) != SOURCE['source_vertices']:
        raise ValueError('BOKSER: source action set or geometry changed')
    if len(rig.data.bones) != SOURCE['source_bones'] or len(mesh.materials) != 1:
        raise ValueError('BOKSER: unexpected skeleton/material layout')
    if [k.name for k in mesh.shape_keys.key_blocks][1:] != SOURCE['blend_shapes']:
        raise ValueError('BOKSER: facial channels changed')
    if any(o.constraints or (o.animation_data and o.animation_data.drivers) for o in (rig,obj)):
        raise ValueError('BOKSER: unverified object constraints or drivers')
    if any(p.constraints for p in rig.pose.bones) or any(m.type != 'ARMATURE' for m in obj.modifiers):
        raise ValueError('BOKSER: unverified rig/mesh modifier')
    fps = scene.render.fps / scene.render.fps_base
    if fps != 30 or len(mesh.uv_layers) != 2:
        raise ValueError('BOKSER: source FPS or UV layout changed')
    rig.animation_data.action = None
    for track in rig.animation_data.nla_tracks:
        track.mute = True
    for p in rig.pose.bones:
        p.matrix_basis = Matrix.Identity(4)
    for key in mesh.shape_keys.key_blocks:
        key.value = 0
    bpy.context.view_layer.update()
    # A uniform unit normalisation; no relative body dimension is changed.
    points = [obj.matrix_world @ v.co for v in mesh.vertices]
    height = max(v.z for v in points)-min(v.z for v in points)
    unit_scale = SOURCE['height_metres']/height
    # Native Arena poses face +X before the runtime's shared +X -> +Z turn.
    basis = Matrix.Rotation(math.pi/2,4,'Y') @ Matrix.Rotation(-math.pi/2,4,'X')
    basis = Matrix.Scale(unit_scale,4) @ basis
    rig_world = basis @ rig.matrix_world
    mesh_world = basis @ obj.matrix_world
    rows = [{'id':'BOKSER:Stage','name':'Stage','parent':-1,'path':'','matrix':matrix(Matrix.Identity(4))},
            {'id':'BOKSER:Armature','name':'Armature','parent':0,'path':'Armature','matrix':matrix(rig_world)}]
    bones, index = [], {}
    def add(bone):
        if bone.parent and bone.parent.name not in index:
            add(bone.parent)
        if bone.name in index:
            return
        parent = index[bone.parent.name] if bone.parent else 1
        name = bone.name.replace(':','')
        local = bone.parent.matrix_local.inverted() @ bone.matrix_local if bone.parent else bone.matrix_local
        index[bone.name] = len(rows)
        rows.append({'id':'BOKSER:'+name,'name':name,'parent':parent,
                     'path':rows[parent]['path']+'/'+name,'matrix':matrix(local)})
        bones.append(bone)
    for bone in rig.data.bones:
        add(bone)
    mesh_index = len(rows)
    rows.append({'id':'BOKSER:'+obj.name,'name':obj.name,'parent':0,'path':obj.name,'matrix':matrix(mesh_world)})
    mesh.calc_loop_triangles()
    source_bones = {b.name:i for i,b in enumerate(bones)}
    weights = []
    for v in mesh.vertices:
        values = []
        for group in v.groups:
            if group.weight <= 0:
                continue
            name = obj.vertex_groups[group.group].name
            if name not in source_bones:
                raise ValueError('BOKSER: weighted non-skeleton group '+name)
            values.append((source_bones[name],float(group.weight)))
        total = sum(w for _,w in values)
        if total <= 0 or abs(total-1) > .001:
            raise ValueError('BOKSER: source vertex weights are not normalized')
        weights.append([(i,w/total) for i,w in values])
    vertices, lookup, triangles = [], {}, []
    positions, normals, uv0, uv1 = [], [], [], []
    for tri in mesh.loop_triangles:
        for loop_index in tri.loops:
            vi = mesh.loops[loop_index].vertex_index
            normal = tuple(mesh.corner_normals[loop_index].vector)
            first = tuple(mesh.uv_layers[0].data[loop_index].uv)
            second = tuple(mesh.uv_layers[1].data[loop_index].uv)
            key = (vi,normal,first,second)
            if key not in lookup:
                lookup[key] = len(vertices)
                vertices.append(vi)
                positions.extend(mesh.vertices[vi].co)
                normals.extend(normal); uv0.extend(first); uv1.extend(second)
            triangles.append(lookup[key])
    # The source contains twelve loose vertices. They have no loop UVs and
    # are invisible, but keep their skin and facial data rather than silently
    # deleting source geometry during the seam split.
    used = set(vertices)
    for vertex in mesh.vertices:
        if vertex.index not in used:
            vertices.append(vertex.index)
            positions.extend(vertex.co); normals.extend(vertex.normal)
            uv0.extend((0.,0.)); uv1.extend((0.,0.))
    def attribute(values,size):
        return {'itemSize':size,'array':values}
    attrs = {'position':attribute(positions,3),'normal':attribute(normals,3),
             'uv':attribute(uv0,2),'uv2':attribute(uv1,2)}
    max_influences = max(map(len,weights))
    for group in range(max(2,(max_influences+3)//4)):
        ids, values = [], []
        for vi in vertices:
            four = weights[vi][group*4:group*4+4]
            ids.extend([i for i,_ in four]+[0]*(4-len(four)))
            values.extend([w for _,w in four]+[0.]*(4-len(four)))
        suffix = '' if group == 0 else str(group+1)
        attrs['skinIndex'+suffix] = attribute(ids,4)
        attrs['skinWeight'+suffix] = attribute(values,4)
    shapes = []
    original = mesh.shape_keys.key_blocks[0]
    for key in list(mesh.shape_keys.key_blocks)[1:]:
        delta = [float(value) for vi in vertices for value in (key.data[vi].co-original.data[vi].co)]
        shapes.append({'name':key.name,'weight':100,'deltaVertices':delta})
    record = {'node':mesh_index,'attributes':attrs,'index':triangles,
              'bones':[index[b.name] for b in bones],'bindMatrix':matrix(mesh_world),
              'inverses':[matrix((rig_world @ b.matrix_local).inverted()) for b in bones],
              'blendShapes':shapes}
    output.mkdir(parents=True,exist_ok=True)
    (output/'actions').mkdir(exist_ok=True)
    dump(output/'model.bytes',{'schema':1,'who':'BOKSER','nodes':rows,'meshes':[record]},True)
    material = mesh.materials[0]
    principled, = [n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']
    def connected(socket):
        links = principled.inputs[socket].links
        if len(links) != 1:
            raise ValueError('BOKSER: expected source '+socket+' image')
        return links[0].from_node
    color_node = connected('Base Color')
    normal_node = connected('Normal')
    if normal_node.type != 'NORMAL_MAP' or normal_node.inputs['Strength'].default_value != 1:
        raise ValueError('BOKSER: unverified normal conversion')
    normal_image = normal_node.inputs['Color'].links[0].from_node.image
    for name,image in [('color',color_node.image),('normal',normal_image),('mimika',bpy.data.images['Mimika.png'])]:
        if not image.packed_file:
            raise ValueError('BOKSER: missing packed source texture '+name)
        (output/(name+'.png')).write_bytes(image.packed_file.data)
    metallic, roughness = (principled.inputs[k].default_value for k in ('Metallic','Roughness'))
    if principled.inputs['Metallic'].is_linked or principled.inputs['Roughness'].is_linked:
        raise ValueError('BOKSER: unexpected metal/roughness texture')
    png_pixel(output/'metallicSmoothness.png',(round(metallic*255),0,0,round((1-roughness)*255)))
    dump(output/'material.json',{'diffuse':[1,1,1],'doubleSided':not material.use_backface_culling,
                               'sourceMetallic':metallic,'sourceRoughness':roughness})
    actions, contacts = [], {}
    probes = ('LeftHandMiddle1','RightHandMiddle1','LeftToeBase','RightToeBase',
              'LeftForeArm','RightForeArm','LeftLeg','RightLeg')
    for name,source in expected.items():
        action = bpy.data.actions[name]
        start,end = map(int,action.frame_range)
        if start != 1 or end != source['klatki']:
            raise ValueError('BOKSER: incorrect native clip range '+name)
        # Clear every unkeyed digit before switching source actions. Action
        # sampling must not inherit the last pose of another gesture.
        for p in rig.pose.bones:
            p.matrix_basis = Matrix.Identity(4)
        rig.animation_data.action = action
        # Blender 5.x does not auto-pick the converted 'Legacy Slot'; without a slot every sample is the bind pose.
        if getattr(rig.animation_data, 'action_slot', True) is None and len(action.slots) == 1:
            rig.animation_data.action_slot = action.slots[0]
        count = end-start+1
        sample_rows = rows[:-1]
        raw = bytearray(struct.pack('<4sii',b'BAP1',len(sample_rows),count))
        for row in sample_rows:
            path = row['path'].encode();raw += struct.pack('<i',len(path))+path
        raw += struct.pack(f'<{count}f',*(i/fps for i in range(count)))
        traces = []
        for frame in range(start,end+1):
            scene.frame_set(frame)
            matrices = [Matrix.Identity(4),rig_world]
            for bone in bones:
                pose = rig.pose.bones[bone.name]
                local = rig.pose.bones[bone.parent.name].matrix.inverted() @ pose.matrix if bone.parent else pose.matrix
                matrices.append(local)
            for m in matrices:
                t,q,s = m.decompose()
                values = (*t,q.x,q.y,q.z,q.w,*s)
                if not all(map(math.isfinite,values)):
                    raise ValueError('BOKSER: nonfinite source sample '+name)
                raw += struct.pack('<10f',*values)
            traces.append([list(rig_world @ rig.pose.bones['mixamorig:'+b].matrix.translation) for b in probes])
        target = output/'actions'/(name+'.bytes')
        target.write_bytes(gzip.compress(raw,mtime=0))
        actions.append({'id':name,'file':'actions/'+name+'.bytes','duration':(count-1)/fps,
                        'sha256':sha(target),'frames':count,'fps':fps})
        if name.startswith('ATTACK_') or name in ('COMBO','SUPER_COMBO'):
            contacts[name] = {'fps':fps,'probes':probes,'positions':traces}
    # Runtime semantics resolve to the genuine named source clips. They are
    # references, not renamed copies used to fill an Arena action count.
    aliases = {'IDLE':'FIGHT_IDLE','BLOCK':'BLOCK_HIGH','BLOCK_LOW':'BLOCK_BODY',
               'RUN':'CITY_RUN','LEAN':'EVADE','LIGHT_PUNCH':'ATTACK_01',
               'AUTO_JOY':'GESTURE_JOY','AUTO_ANGER':'GESTURE_ANGER','AUTO_TAUNT':'GESTURE_ANGER',
               'WIN_ROUND':'VICTORY','WIN_MATCH':'VICTORY','LOSE_MATCH':'DEFEAT',
               'FLY':'KO','FLY_LAND':'LAND','FLY_DOWN':'KO_HOLD','ENERGY_SPECIAL':'SUPER_COMBO'}
    dump(output/'fighter.json',{'id':'BOKSER','base':SOURCE['source_id'],'displayName':SOURCE['displayName'],
        'npc':False,'complete':True,'actions':actions,'aliases':aliases,
        'headReactions':['HIT_HEAD','HIT_HEAD_RIGHT','HIT_HEAD_HEAVY'],
        'bodyReactions':['HIT_BODY','HIT_BODY_SIDE','HIT_BODY_HEAVY']})
    dump(output/'contacts.json',contacts)
    report = {'schema':1,'id':'BOKSER','source_archive_sha256':SOURCE['archive_sha256'],
              'source_blend_sha256':SOURCE['blend_sha256'],'exporter_sha256':sha(__file__),
              'manifest_sha256':sha(HERE/'bokser_source.json'),'blender':bpy.app.version_string,
              'source_height':height,'height_metres':SOURCE['height_metres'],'unit_scale':unit_scale,
              'source_vertices':len(mesh.vertices),'exported_vertices':len(vertices),
              'loose_vertices':len(mesh.vertices)-len(used),
              'triangles':len(triangles)//3,'bones':len(bones),'max_weights':max_influences,
              'blend_shapes':SOURCE['blend_shapes'],'actions':len(actions),
              'unity_sampled':False,'phone_verified':False}
    report['files'] = {p.relative_to(output).as_posix():sha(p) for p in sorted(output.rglob('*')) if p.is_file()}
    dump(output/'source.json',report)
    print('BOKSER_NATIVE_EXPORT '+json.dumps({k:v for k,v in report.items() if k!='files'}))


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    export(Path(args[0]).resolve(),Path(args[1]).resolve())
