"""Compare a real native export with Blender's evaluated source mesh.

This is a conversion regression, not evidence of Unity rendering or play.
Private inputs are supplied explicitly and never copied into Git:
blender --background --factory-startup --disable-autoexec --python-exit-code 1 \
  --python <this file> -- <source.blend> <native-folder> <report.json>
"""
import hashlib
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix
import numpy as np

HERE = Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE/'tarcze'))
sys.path.insert(0,str(HERE))
from arena_rig import Postac
import bokser_fighter as intake


def run(blend, native, output):
    assert intake.sha(blend) == intake.SOURCE['blend_sha256'], 'Wrong source blend'
    assert intake.verify(native) == 57
    bpy.ops.wm.open_mainfile(filepath=str(blend), load_ui=False, use_scripts=False)
    rig, = [o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    obj, = [o for o in bpy.context.scene.objects if o.type=='MESH']
    for track in rig.animation_data.nla_tracks:
        track.mute = True
    for k in obj.data.shape_keys.key_blocks:
        k.value = 0
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    stage = Postac(str(native))
    report = json.loads((native/'source.json').read_text())
    basis = Matrix.Scale(report['unit_scale'],4) @ Matrix.Rotation(math.pi/2,4,'Y') @ Matrix.Rotation(-math.pi/2,4,'X')
    record, = stage.model['meshes']
    original = {tuple(v.co):v.index for v in obj.data.vertices}
    assert len(original)==len(obj.data.vertices), 'Source contains duplicate positions; index mapping must be explicit'
    exported = np.array(record['attributes']['position']['array']).reshape(-1,3)
    mapping = np.array([original[tuple(v)] for v in exported],dtype=int)
    assert set(mapping)==set(range(len(obj.data.vertices))), 'Source vertices were lost'
    triangles = np.array(record['index'],dtype=int)
    obj.data.calc_loop_triangles()
    source_triangles = np.array([list(t.vertices) for t in obj.data.loop_triangles]).reshape(-1)
    assert np.array_equal(mapping[triangles],source_triangles), 'Source topology or winding changed'
    for key,channel in [('uv',0),('uv2',1)]:
        actual = np.array(record['attributes'][key]['array']).reshape(-1,2)[triangles]
        expected = np.array([tuple(obj.data.uv_layers[channel].data[i].uv)
                             for t in obj.data.loop_triangles for i in t.loops])
        assert np.max(np.abs(actual-expected)) < 1e-7, 'Source UV channel changed'
    basis_shape = obj.data.shape_keys.key_blocks[0]
    for shape in record['blendShapes']:
        native_delta = np.array(shape['deltaVertices']).reshape(-1,3)
        key = obj.data.shape_keys.key_blocks[shape['name']]
        source_delta = np.array([tuple(key.data[i].co-basis_shape.data[i].co) for i in mapping])
        assert np.max(np.abs(native_delta-source_delta)) < 1e-7, 'Facial geometry changed'
    color = next(n.image for n in obj.data.materials[0].node_tree.nodes
                 if n.type=='TEX_IMAGE' and n.outputs['Color'].links
                 and any(l.to_socket.name=='Base Color' for l in n.outputs['Color'].links))
    assert (native/'color.png').read_bytes()==color.packed_file.data, 'Packed color texture changed'
    poses = [('FIGHT_IDLE',1),('FIGHT_IDLE',31),('ATTACK_01',13),('ATTACK_02',35),
             ('ATTACK_03',27),('ATTACK_04',31),('ATTACK_05',21),('ATTACK_06',34),
             ('COMBO',49),('SUPER_COMBO',113),('HIT_HEAD',8),('CITY_RUN',12)]
    checked = []
    for action,frame in poses:
        for bone in rig.pose.bones:
            bone.matrix_basis = Matrix.Identity(4)
        rig.animation_data.action = bpy.data.actions[action]
        bpy.context.scene.frame_set(frame)
        evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
        actual_mesh = evaluated.to_mesh()
        try:
            expected = np.array([tuple(basis @ evaluated.matrix_world @ v.co) for v in actual_mesh.vertices])
        finally:
            evaluated.to_mesh_clear()
        actual = stage.skin(stage.swiat(stage.lokal(action,frame-1)))[:,:3]
        errors = np.linalg.norm(actual-expected[mapping[triangles]],axis=1)
        maximum = float(np.max(errors))
        assert maximum < 0.0001, f'{action}/{frame}: skin error {maximum:.8f}m'
        checked.append({'action':action,'frame':frame,'max_vertex_error_m':maximum})
    result = {'schema':1,'source_blend_sha256':intake.sha(blend),'source_exporter_sha256':intake.sha(intake.EXPORTER),
              'source_vertices':len(original),'exported_vertices':len(mapping),'triangles':len(triangles)//3,
              'own_actions':57,'shapes':len(record['blendShapes']),'uv_channels':2,'poses':checked,
              'max_vertex_error_m':max(p['max_vertex_error_m'] for p in checked),
              'unity_sampled':False,'phone_verified':False}
    output.parent.mkdir(parents=True,exist_ok=True)
    output.write_text(json.dumps(result,indent=2)+'\n')
    print('BOKSER_NATIVE_GEOMETRY '+json.dumps(result))


if __name__=='__main__':
    args = sys.argv[sys.argv.index('--')+1:]
    run(*(Path(p).resolve() for p in args))
