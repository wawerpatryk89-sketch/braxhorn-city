"""M20 R3 • Blender 4.3.2 • run on 02_Sterowanie.blend with --python-exit-code 9.
Does not write to disk. Run at the unedited rest pose. Uses world coordinates in metres.
"""
from itertools import combinations
import bpy
import bmesh
import numpy as np
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
scene = bpy.context.scene
objs = scene.objects
control = objs["VYRE  |  STEROWANIE"]
assert "Sterowanie" in scene.name
panels = ("Body_Roof", "M20_Rail_L", "M20_Rail_R", "M20_Header_F", "M20_Header_R",
          "M20_Base_F", "M20_Base_R")
static_parts = panels + ("Glass_Canopy", "Glass_RearN34", "Glass_Side",
                         "N34_Headliner", "Cabin_Mirror", "M20_TailSides", "N34_Seals")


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


scene.frame_set(1)
bpy.context.view_layer.update()
static = {name: geometry(name) for name in static_parts}
for name in panels:
    bm = bmesh.new()
    bm.from_mesh(objs[name].data)
    bm.normal_update()
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges), name + " invalid edges"
    assert all(v.is_manifold for v in bm.verts), name + " non-manifold vertex"
    assert min(f.calc_area() for f in bm.faces) > 1e-14, name + " degenerate face"
    assert bm.calc_volume(signed=True) > 0, name + " orientation"
    first = next(iter(bm.verts))
    found, queue = {first}, [first]
    for v in queue:
        for e in v.link_edges:
            other = e.other_vert(v)
            if other not in found:
                found.add(other)
                queue.append(other)
    assert len(found) == len(bm.verts), name + " disconnected"
    bm.free()
    tree, idx = static[name]
    for i, j in tree.overlap(tree):
        if i < j:
            assert not set(idx[i]).isdisjoint(idx[j]), (name, "self-intersection", i, j)
    print("SHELL", name, "OK", flush=True)

for name in panels + ("Glass_Canopy", "Glass_RearN34", "N34_Headliner", "N34_Seals", "Glass_Side"):
    other = {"M20_Rail_L": "M20_Rail_R", "M20_Rail_R": "M20_Rail_L"}.get(name, name)
    xyz = vertices(objs[name])
    assert np.isfinite(xyz).all(), name
    target = vertices(objs[other])
    tree = KDTree(len(target))
    for i, point in enumerate(target):
        tree.insert(point, i)
    tree.balance()
    error = max(tree.find((-x, y, z))[2] for x, y, z in xyz)
    print(f"Mirror max {name} {error*1000:.6f} mm", flush=True)
    assert error < .00001, name + " asymmetry"

for a, b in combinations(static_parts, 2):
    if (a in panels and b != "N34_Seals") or (b == "Cabin_Mirror" and a != "N34_Seals"):
        assert not static[a][0].overlap(static[b][0]), (a, b, "static contact")
print("STATIC OK", flush=True)
# Signed increments along every strip of the exterior. A flat top is allowed.
o = objs["Body_Roof"]
grid = vertices(o)[:o["outer_count"]].reshape(-1, 81, 3)
assert (np.diff(grid[:, :, 0], axis=1) > 0).all(), "transverse fold"
assert (np.diff(grid[:, :, 1], axis=0) > 0).all(), "longitudinal fold"
for line in [*grid, *grid.transpose(1, 0, 2)]:
    peak = line[:, 2].argmax()
    assert (np.diff(line[:peak+1, 2]) >= 0).all() and (np.diff(line[peak:, 2]) <= 0).all(), "secondary crown"
print("CROWN", grid.shape, grid[:, :, 2].max(), flush=True)
rear = vertices(objs["Glass_RearN34"]).reshape(62, 81, 3)
offsets = np.abs(rear[:, :, 1] - rear[:, 40:41, 1])
assert offsets.max() < .009, "backlight bow"
assert np.all(np.diff(rear[:, :, 1], axis=0) > 0) and np.all(np.diff(rear[:, :, 2], axis=0) < 0)
front = vertices(objs["Glass_Canopy"]).reshape(-1, 81, 3)
assert np.all(np.diff(front[:, :, 1:3], axis=0) > 0), "windshield fold"
print("SCREENS OK", flush=True)
groups = [
    (("Wiper_Driver", "Wiper_Passenger", "Bonnet"), panels + ("Glass_Canopy", "N34_Seals")),
    (("M20_Wing", "Tailgate", "M20_EngineCover"), panels + ("Glass_RearN34", "N34_Seals")),
    (("DoorSkin_L", "DoorSkin_R", "Glass_L", "Glass_R"), panels + ("Glass_Side", "N34_Headliner")),
]
blades = {name: [] for name in ("Wiper_Driver", "Wiper_Passenger")}
travel = []
pairs = 0
for i in range(34):
    # Sweep the full door and cover range with raised windows, then lower the windows with doors closed.
    for k in ("Drzwi_L", "Drzwi_R", "Maska", "Pokrywa", "Klapa"):
        control[k] = i / 16 if i <= 16 else 0.
    for k in ("Szyba_L", "Szyba_R"):
        control[k] = max(i - 17, 0) / 16
    control["Zaplon"] = 2
    control["Wycieraczki"] = 3
    control.update_tag()
    scene.frame_set(1 + i)
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    for name, samples in blades.items():
        samples.append(vertices(objs[name].evaluated_get(graph)))
    travel.append(vertices(objs["Glass_L"].evaluated_get(graph))[:, 2].max())
    for moving, targets in groups:
        for name in moving:
            swept = geometry(name)[0]
            for fixed in targets:
                assert not swept.overlap(static[fixed][0]), (i, name, fixed)
                pairs += 1
for name, samples in blades.items():
    delta = np.max(np.linalg.norm(np.array(samples) - samples[0], axis=2))
    print(f"{name}: max displacement {delta*1000:.1f} mm", flush=True)
    assert delta > .15, name
assert np.ptp(travel) > .30, "window did not move"
print("M20 R3 roof OK | 34 poses", pairs, "pair checks", flush=True)
