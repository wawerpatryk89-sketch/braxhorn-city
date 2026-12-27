"""N32 R1 • Swept closures • Blender 4.3.2 • run on 02_Sterowanie.blend with --python-exit-code 9.
Does not write to disk. Run at the unedited rest pose. Uses world coordinates in metres.
"""
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
scene = bpy.context.scene
objs = scene.objects
control = objs["VYRE  |  STEROWANIE"]
assert "Sterowanie" in scene.name
def vertices(obj):
    points = np.empty(3 * len(obj.data.vertices), np.float32)
    obj.data.vertices.foreach_get("co", points)
    matrix = np.asarray(obj.matrix_world)
    return points.reshape(-1, 3) @ matrix[:3, :3].T + matrix[:3, 3]


def geometry(name):
    obj = objs[name].evaluated_get(bpy.context.evaluated_depsgraph_get())
    obj.data.calc_loop_triangles()
    faces = np.empty(3 * len(obj.data.loop_triangles), np.int32)
    obj.data.loop_triangles.foreach_get("vertices", faces)
    faces = faces.reshape(-1, 3)
    return BVHTree.FromPolygons(vertices(obj).tolist(), faces.tolist(), all_triangles=True), faces


# Vehicle parked. Check the closures in 17 discrete poses against adjacent stationary meshes.
scene.frame_set(1)
bpy.context.view_layer.update()
targets = {
    'Bonnet': ['N32_Front', 'N32_Bumper', 'N32_BonnetSide', 'N32_Lights', 'N32_Brace',
               'Glass_Covers', 'N32_Bay', 'Bay_Trim', 'Bay_Cowl', 'Engine_R6'],
    'Tailgate': ['Glass_RearN32', 'N32_TailSides', 'N32_Rear'],
    'N32_Wing': ['Glass_RearN32', 'N32_TailSides', 'N32_Rear'],
}
for side in 'LR':
    targets['DoorSkin_'+side] = ['N32_Wings', 'N32_Wells', 'N32_Skirt', 'N32_Rail_'+side, 'Glass_Side']
static = {key:geometry(key)[0] for key in sorted(set(sum(targets.values(), [])))}
failed, paths, count = [], {name:[] for name in targets}, 0
for i in range(17):
    for prop in ['Maska', 'Klapa', 'Drzwi_L', 'Drzwi_R']:
        control[prop] = i/16
    control.update_tag()
    scene.frame_set(1)
    bpy.context.view_layer.update()
    for name,checks in targets.items():
        movable = geometry(name)[0]
        x = vertices(objs[name].evaluated_get(bpy.context.evaluated_depsgraph_get()))
        paths[name].append(x.mean(axis=0))
        for other in checks:
            count += 1
            hits = movable.overlap(static[other])
            if hits:
                failed.append((i, name, other, len(hits)))
for name, pts in paths.items():
    d = np.linalg.norm(np.array(pts[1:]) - pts[0], axis=1)
    print(name, 'centroid travel (mm)', round(float(d[-1])*1000,2), flush=True)
    assert d[-1] > .10 and np.all(np.diff(d)>0), (name, d)
print('Checks', count, 'contacts', failed, flush=True)
assert not failed
print('N32 R1 closures OK', flush=True)
