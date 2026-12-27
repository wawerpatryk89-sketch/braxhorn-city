"""Blender 4.3.2 | regression check for 02_Sterowanie.blend. Never writes the scene."""
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

scene = bpy.context.scene
objs = scene.objects
control = objs["VYRE  |  STEROWANIE"]
if "Sterowanie" not in scene.name:
    raise RuntimeError("Load the R2 control scene first")


def require(value, why):
    if not value:
        raise RuntimeError(why)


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
    return BVHTree.FromPolygons(vertices(obj).tolist(), faces.reshape(-1, 3).tolist(),
                                all_triangles=True)


scene.frame_set(1)
for name in ("Body_Roof", "Glass_RearN34", "Glass_Canopy", "Glass_Side",
             "N34_Seals", "N34_Headliner"):
    xyz = vertices(objs[name])
    require(np.isfinite(xyz).all(), name + " invalid coordinates")
    tree = KDTree(len(xyz))
    for i, point in enumerate(xyz):
        tree.insert(point, i)
    tree.balance()
    error = max(tree.find((-x, y, z))[2] for x, y, z in xyz)
    print(f"Mirror max {name} {error*1000:.6f} mm", flush=True)
    require(error < .00001, name + " asymmetry")

# A symmetrical crease would pass a pure mirror test. Check the actual profile too.
skin = vertices(objs["Body_Roof"])
line = skin[(abs(skin[:, 0]) < .00001) & (skin[:, 2] > 1.255)]
line = line[np.argsort(line[:, 1])]
peak = line[:, 2].argmax()
# Two adjacent stations can share the same maximum in single precision.
end_peak = np.flatnonzero(line[:, 2] == line[peak, 2])[-1]
require(end_peak-peak <= 1 and (np.diff(line[:, 1]) > 0).all(), "Crown plateau or fold")
require(len(line) > 40 and .35 < line[peak, 1] < .55, "Unexpected roof crown")
require((np.diff(line[:peak+1, 2]) > 0).all() and
        (np.diff(line[end_peak:, 2]) < 0).all(), "Secondary peak or depression")
print("Central crown", len(line), "samples", line[peak], flush=True)

# In this topology the heated screen is a grid of 62 transverse rows of 81 points.
rear = vertices(objs["Glass_RearN34"]).reshape(62, 81, 3)
offsets = np.abs(rear[:, :, 1] - rear[:, 40:41, 1])
require(offsets.max() < .009, "Backlight bows by over 9 mm")
require(np.all(np.diff(rear[:, :, 1], axis=0) > 0), "Fold on rear glass Y")
require(np.all(np.diff(rear[:, :, 2], axis=0) < 0), "Fold on rear glass Z")
print(f"Backlight max sweep {1000*offsets.max():.4f} mm", flush=True)
front = vertices(objs["Glass_Canopy"]).reshape(-1, 81, 3)
require(np.all(np.diff(front[:, :, 1:3], axis=0) > 0), "Fold on windshield")
groups = [
    (("Wiper_Driver", "Wiper_Passenger", "Bonnet"),
     ("Body_Roof", "Glass_Canopy", "N34_Seals")),
    (("M20_Wing", "Tailgate", "M20_EngineCover"),
     ("Body_Roof", "Glass_RearN34", "N34_Seals")),
    (("DoorSkin_L", "DoorSkin_R", "Glass_L", "Glass_R"),
     ("Body_Roof", "Glass_Side", "N34_Headliner")),
]
static = {k: geometry(k) for k in sorted({s for _, targets in groups for s in targets})}
for name in ("M20_TailSides", "Glass_Canopy", "Glass_RearN34", "Glass_Side", "N34_Headliner"):
    require(not static["Body_Roof"].overlap(geometry(name)), name + " intersects roof")
blades = {name: [] for name in ('Wiper_Driver', 'Wiper_Passenger')}
for i in range(17):
    for k in ("Drzwi_L", "Drzwi_R", "Maska", "Pokrywa", "Klapa"):
        control[k] = i / 16
    control["Zaplon"] = 2
    control["Wycieraczki"] = 3
    control.update_tag()
    scene.frame_set(1 + i)
    bpy.context.view_layer.update()
    # These wipers deform through shape keys rather than rotating the root.
    graph = bpy.context.evaluated_depsgraph_get()
    for name, samples in blades.items():
        samples.append(vertices(objs[name].evaluated_get(graph)))
    for moving, targets in groups:
        for name in moving:
            swept = geometry(name)
            for fixed in targets:
                require(not swept.overlap(static[fixed]), f"Pose {i}: {name} intersects {fixed}")
for name, samples in blades.items():
    travel = np.max(np.linalg.norm(np.array(samples) - samples[0], axis=2))
    print(f"{name}: max displacement {travel*1000:.1f} mm", flush=True)
    require(travel > .15, name + " did not sweep")
print("M20 R2 roof OK | 17 poses, 30 pairs each", flush=True)
