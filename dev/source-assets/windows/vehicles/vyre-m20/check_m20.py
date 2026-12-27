"""Non-destructive checks for the two M20 scenes. Use Blender 4.3.2 in background."""
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

sc = bpy.context.scene
ob = sc.objects
ctrl = ob["VYRE  |  STEROWANIE"]


def require(result, message):
    if not result:
        raise RuntimeError(message)


def go(frame, **values):
    for k, v in values.items():
        ctrl[k] = v
    ctrl.update_tag()
    sc.frame_set(frame)
    bpy.context.view_layer.update()


def volume(name):
    obj = ob[name]
    mesh = obj.data
    require(not mesh.shape_keys and not obj.modifiers, "Expected rigid mesh " + name)
    mesh.calc_loop_triangles()
    xyz = np.empty(3 * len(mesh.vertices), dtype=np.float32)
    ids = np.empty(3 * len(mesh.loop_triangles), dtype=np.int32)
    mesh.vertices.foreach_get("co", xyz)
    mesh.loop_triangles.foreach_get("vertices", ids)
    mat = np.array(obj.matrix_world)
    world = xyz.reshape(-1, 3) @ mat[:3, :3].T + mat[:3, 3]
    return BVHTree.FromPolygons(world.tolist(), ids.reshape(-1, 3).tolist(), all_triangles=True)


def workshop():
    go(1)
    sides = ["M20_Wings", "M20_Skirt", "M20_Wells"]
    front = ["Bonnet", "M20_BonnetSide", "M20_FrontStore", "M20_Wells", "M20_Bumper"]
    static = {n:volume(n) for n in set(sides + front)}
    for j in range(97):
        u = j / 96.0
        go(j + 1, Lampy=u, Drzwi_L=u, Drzwi_R=u)
        for k in ("L", "R"):
            door = "DoorSkin_" + k
            lamp = "M20_Pop_" + k
            require(abs(ob[lamp].rotation_euler.x + u * .823) < 1e-5, lamp)
            require(abs(abs(ob["Pivot_Door_" + k].rotation_euler.z) - u * 1.04) < 1e-5, door)
            for name, targets in [(door, sides), (door + "_Scoop", sides), (lamp, front)]:
                moving = volume(name)
                for target in targets:
                    require(not moving.overlap(static[target]), f"{j}/96 {name} -> {target}")
    tracks = sc.sequence_editor.sequences
    for i, t in enumerate([.120, .620, .202, .504, .875]):
        go(102 + i, Zaplon=1, Pasmo=int(i >= 2), Radio=1, Strojenie=t, Glosnosc=.75)
        levels = [tracks[f"Radio{k}"].volume for k in range(1, 6)]
        require(levels[i] > .5 and sum(v > .02 for v in levels) == 1, f"Radio {i+1}")
    print("M20 OK | 97 positions per door and light, 5 local radio stations", flush=True)


def demo():
    motion, cameras = [], set()
    for frame in range(1, 457):
        sc.frame_set(frame)
        cameras.add(sc.camera.name)
        motion.append((ob["Engine_R4"].matrix_world.translation.z, ctrl["RPM"],
                       ob["Needle_RPM"].rotation_euler.y, ob["SpeakerCone_L"].location.x,
                       ob["M20_EngineCover"].rotation_euler.x, ob["Pivot_Hatch"].rotation_euler.x,
                       ob["Pivot_Hood"].rotation_euler.x, ctrl["Cykl"]))
    m = np.array(motion)
    require(len(cameras) == 14 and sc.frame_end == 456 and sc.render.fps == 24, "timeline")
    require(np.ptp(m[104:127, 0]) > .003 and np.corrcoef(m[:, 1], m[:, 2])[0, 1] < -.99999, "engine")
    require(np.ptp(m[265:301, 3]) > .001 and m[:, 7].max() > .99, "speaker/wipers")
    require(m[:, 4].max() > 1.1 and m[:, 5].max() > 1.0 and m[:, 6].min() < -1.09, "covers")
    require(np.allclose(m[[0, -1], 4:7], 0), "covers should close")
    print("M20 OK | 456 frames, 14 cameras, engine, tachometer, speaker, covers, wipers", flush=True)


if __name__ == "__main__":
    require("M20" in sc.name, "Use VYRE M20 only")
    if "Sterowanie" in sc.name:
        workshop()
    elif "Pokaz" in sc.name:
        demo()
    else:
        raise RuntimeError("Unknown M20 scene")
