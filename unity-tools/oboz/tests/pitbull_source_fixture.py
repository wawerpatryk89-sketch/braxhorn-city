"""Independently compare actual Pitbull FBX skinning/UVs with its native export.

The poses come from the generated own-rig clips and are applied to the untouched
source skin in Blender. This tests geometry transfer, not Unity rendering.
"""
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix
import numpy as np

HERE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE));sys.path.insert(0,str(HERE/'tarcze'))
import pitbull_fighter as intake
from arena_rig import Postac


def run(source,native,output):
    assert intake.sha(source)==intake.SOURCE['model_sha256']
    assert intake.verify(native)==47
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source),use_anim=False,use_image_search=True)
    rig,=[o for o in bpy.context.scene.objects if o.type=='ARMATURE']
    obj,=[o for o in bpy.context.scene.objects if o.type=='MESH']
    rig.animation_data_clear()
    for p in rig.pose.bones:p.matrix_basis=Matrix.Identity(4)
    bpy.context.view_layer.update()
    native_rig=Postac(str(native));report=json.loads((native/'source.json').read_text())
    basis=Matrix.Scale(report['unit_scale'],4)@Matrix.Rotation(math.radians(report['native_facing_yaw']),4,'Y')@Matrix.Rotation(-math.pi/2,4,'X')
    record,=native_rig.model['meshes']
    original={tuple(v.co):v.index for v in obj.data.vertices}
    assert len(original)==len(obj.data.vertices),'Source duplicate positions need an explicit mapping'
    positions=np.array(record['attributes']['position']['array']).reshape(-1,3)
    mapping=np.array([original[tuple(v)] for v in positions],dtype=int)
    assert set(mapping)==set(range(len(obj.data.vertices))),'Original source vertices lost'
    triangles=np.array(record['index'],dtype=int);obj.data.calc_loop_triangles()
    expected=np.array([list(t.vertices) for t in obj.data.loop_triangles]).reshape(-1)
    assert np.array_equal(mapping[triangles],expected),'Source topology/winding changed'
    uv=np.array(record['attributes']['uv']['array']).reshape(-1,2)[triangles]
    expected=np.array([tuple(obj.data.uv_layers[0].data[i].uv) for t in obj.data.loop_triangles for i in t.loops])
    assert np.max(np.abs(uv-expected))<1e-7,'Source UVs changed'
    assert not obj.data.shape_keys and not record['blendShapes'],'Source has no facial shapes'
    for a,b in [('Color.png','color.png'),('Normal.png','normal.png')]:
        assert (source.with_suffix('.fbm')/a).read_bytes()==(native/b).read_bytes(),'Source texture changed'
    samples=[('CombatIdle',0),('CombatIdle',33),('Jab',12),('Cross',18),('Hook',26),
             ('SideKick',20),('RoundhouseKick',33),('Knee',26),('Combo',40),
             ('SuperCombo',19),('HitHead',12),('Fall',100),('GetUp',15)]
    checked=[]
    for action,frame in samples:
        local=native_rig.lokal(action,frame)
        for row in native_rig.nodes:
            if not row['name'].startswith('mixamorig'):continue
            p=rig.pose.bones['mixamorig:'+row['name'][9:]]
            value=Matrix(local[native_rig.po_sciezce[row['path']]].tolist())
            p.matrix=p.parent.matrix@value if p.parent else value
            bpy.context.view_layer.update()
        evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=evaluated.to_mesh()
        try:expected=np.array([tuple(basis@evaluated.matrix_world@v.co) for v in mesh.vertices])
        finally:evaluated.to_mesh_clear()
        actual=native_rig.skin(native_rig.swiat(local))[:,:3]
        error=float(np.max(np.linalg.norm(actual-expected[mapping[triangles]],axis=1)))
        assert error<.0001,f'{action}: source skin mismatch {error}m'
        checked.append({'action':action,'frame':frame,'max_vertex_error_m':error})
    result={'schema':1,'source_model_sha256':intake.sha(source),'source_vertices':len(original),
            'exported_vertices':len(mapping),'triangles':len(triangles)//3,'own_source_performances':43,
            'actions':47,'shapes':0,'uv_channels':1,'poses':checked,
            'max_vertex_error_m':max(p['max_vertex_error_m'] for p in checked),'unity_sampled':False,'phone_verified':False}
    output.parent.mkdir(parents=True,exist_ok=True);output.write_text(json.dumps(result,indent=2)+'\n')
    print('PITBULL_NATIVE_GEOMETRY '+json.dumps(result))


if __name__=='__main__':
    run(*(Path(p).resolve() for p in sys.argv[sys.argv.index('--')+1:]))
