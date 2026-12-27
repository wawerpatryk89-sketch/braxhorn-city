import bpy,numpy as np
from pathlib import Path
sc=bpy.context.scene
src=Path(bpy.data.filepath)
meshes=[x for x in sc.objects if x.type=='MESH']
assert {m.name for m in meshes} == {'Body_Roof','M20_Rail_L','M20_Rail_R','M20_Header_F','M20_Header_R','M20_Base_F','M20_Base_R'}
assert sc.frame_end==144 and sc.render.fps==24
def pos(f):
    sc.frame_set(f)
    return np.array([o.matrix_world.to_translation()[:] for o in meshes])
positions=np.stack([pos(f) for f in range(1,145)])
assert np.max(abs(positions[0]))<1e-7
assert np.max(abs(positions[0]-positions[-1]))<1e-7
assert np.min(np.linalg.norm(positions[71],axis=1))>.12
assert np.max(abs(positions[:143]-positions[:143][::-1]))<1e-6
print('PASS motion',np.linalg.norm(positions[71],axis=1))
def measure(data):
    v=np.empty(3*len(data.vertices),'f');data.vertices.foreach_get('co',v)
    u=np.empty(len(data.loops),'i');data.loops.foreach_get('vertex_index',u)
    start=np.empty(len(data.polygons),'i');data.polygons.foreach_get('loop_start',start)
    return v,u,start
for scene in ['01_Pokaz.blend','02_Sterowanie.blend']:
    with bpy.data.libraries.load(str(src.with_name(scene)),link=False) as (fl,to):
        to.meshes=[o.data.name for o in meshes]
    for o,d in zip(meshes,to.meshes):
        assert d and all(np.array_equal(x,y) for x,y in zip(measure(d),measure(o.data))), o.name
    print('PASS geometry',scene,len(meshes))
