"""Prepare Arena BAP clips from the original Brax bind matrices in Blender."""
import math
import gzip
import json
import struct
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Quaternion, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from drazek_i_lina import FPS, Rig, bake, pull_up, rope_climb

TO_BLENDER = Matrix.Rotation(1.5707963267948966, 4, "X")


def build_rig(rows):
    source_world = []
    for index, row in enumerate(rows):
        local = Matrix([row["matrix"][i::4] for i in range(4)])
        parent = row["parent"]
        if parent >= index:
            raise ValueError("Arena nodes must be ordered by parent")
        source_world.append(source_world[parent] @ local if parent >= 0 else local)

    data = bpy.data.armatures.new("Brax Arena")
    obj = bpy.data.objects.new("Brax Arena", data)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bone_indices = {}
    for index, row in enumerate(rows):
        name = row["name"]
        if not name.startswith("mixamorig"):
            continue
        bone = data.edit_bones.new(name)
        m = TO_BLENDER @ source_world[index]
        origin = m.to_translation()
        axis = m.to_quaternion() @ Vector((0, 1, 0))
        bone.head = origin
        bone.tail = origin + axis * .05
        bone.align_roll(m.to_quaternion() @ Vector((0, 0, 1)))
        parent = row["parent"]
        if parent in bone_indices:
            bone.parent = data.edit_bones[rows[parent]["name"]]
        bone_indices[index] = name
    bpy.ops.object.mode_set(mode="OBJECT")
    return Rig(obj), source_world, bone_indices


def write_clip(path, rig, rows, rest, indices, name, frames):
    out = bytearray(struct.pack("<4sii", b"BAP1", len(indices), frames + 1))
    for i in indices:
        encoded = rows[i]["path"].encode()
        out += struct.pack("<i", len(encoded)) + encoded
    out += struct.pack(f"<{frames + 1}f", *(i / FPS for i in range(frames + 1)))
    rig.obj.animation_data.action = bpy.data.actions[name]
    reverse = TO_BLENDER.inverted()
    rest_inverse = {i: rig.obj.data.bones[n].matrix_local.inverted() for i, n in indices.items()}
    for frame in range(frames + 1):
        bpy.context.scene.frame_set(frame)
        world = []
        for i, row in enumerate(rows):
            parent = row["parent"]
            if i in indices:
                delta = rig.obj.pose.bones[indices[i]].matrix @ rest_inverse[i]
                pose = reverse @ delta @ TO_BLENDER @ rest[i]
                local = world[parent].inverted() @ pose if parent >= 0 else pose
                pos, q, scale = local.decompose()
                out += struct.pack("<10f", *pos, q.x, q.y, q.z, q.w, *scale)
            else:
                pose = world[parent] @ rest[parent].inverted() @ rest[i] if parent >= 0 else rest[i]
            world.append(pose)
    path.write_bytes(gzip.compress(out, mtime=0))


def bake_jump_rope(rig, name):
    data = json.loads(Path(__file__).with_name("skakanka_ruch.json").read_text())
    channels = {name: i for i, name in enumerate(data["bones"])}
    basis = Matrix((rig.side, rig.up.cross(rig.side), rig.up)).transposed().to_quaternion()
    rig.reset()
    rest = {name: bone.matrix.copy() for name, bone in rig.bones.items() if name in channels}
    rig.obj.animation_data_create()
    rig.obj.animation_data.action = bpy.data.actions.new(name)
    bind_feet = {h:rig.point(h+"Foot").copy() for h in ("Left","Right")}
    for frame, (height, values) in enumerate(data["samples"]):
        rig.reset()
        rig.shift(rig.up * (height * rig.unit))
        for name, bone in rig.bones.items():
            if name not in channels:
                continue
            delta = basis @ Quaternion(values[channels[name]]) @ basis.inverted()
            matrix = (delta.to_matrix() @ rest[name].to_3x3()).to_4x4()
            matrix.translation = bone.head
            bone.matrix = matrix
            bpy.context.view_layer.update()
        # Countermovement, ankle drive, airborne arc and forefoot landing.
        u = frame/(len(data["samples"])-1)
        flight = max(0.,min(1.,(u-.23)/.51))
        lift = .085*rig.unit*4*flight*(1.-flight)
        load = max(0.,1.-abs(u-.13)/.13)
        land = max(0.,1.-abs(u-.83)/.11)
        rig.shift(rig.up*(lift-.046*rig.unit*(load+land)-height*rig.unit))
        for hand, sign in (("Left",1),("Right",-1)):
            ankle = rig.origin+rig.side*(sign*.066*rig.unit)+rig.up*lift
            ankle += rig.up*(bind_feet[hand]-rig.origin).dot(rig.up)
            rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",ankle,rig.forward)
            pitch = .29*math.sin(math.pi*flight)
            rig.turn(hand+"Foot",rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),
                     rig.forward-rig.up*(.19+pitch))
        from chwyt_sprzetu import cylinder
        for hand,sign in (("Left",1),("Right",-1)):
            cylinder(rig,hand,rig.side*sign,rig.point(hand+"Hand")-rig.point(hand+"ForeArm"),.012)
        rig.keys(frame)
    return len(data["samples"]) - 1


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    pullup_only = "--pull-up-only" in args
    source, output = map(Path, [arg for arg in args if arg != "--pull-up-only"])
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with gzip.open(source, "rt") as file:
        rows = json.load(file)["nodes"]
    rig, rest, indices = build_rig(rows)
    bpy.context.scene.render.fps = FPS
    output.mkdir(parents=True, exist_ok=True)
    exercises = (("OBOZ_DRAZEK", pull_up, 60),) if pullup_only else (
        ("OBOZ_DRAZEK", pull_up, 60), ("OBOZ_LINA", rope_climb, 72))
    for name, move, frames in exercises:
        report = bake(rig, name, move, frames)
        path = output / (name + ".bytes")
        write_clip(path, rig, rows, rest, indices, name, frames)
        print(report)
        if pullup_only:
            import hashlib
            report.update({"clip_sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                           "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                           "fps": FPS, "duration_seconds": frames / FPS,
                           "status": "BAKED_AND_EXPORTED_NOT_PLAYMODE"})
            (output / "pullup-report.json").write_text(json.dumps(report, indent=2) + "\n")
    if pullup_only:
        return
    name = "OBOZ_SKAKANKA"
    frames = bake_jump_rope(rig, name)
    write_clip(output / (name + ".bytes"), rig, rows, rest, indices, name, frames)
    from serie_obozu import CYCLES, bake_stations, bake_race_start
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from use_verified_pullup import validate
    bake_stations(rig, rows, rest, indices, output, write_clip)
    bake_race_start(rig, rows, rest, indices, output, write_clip)
    for exercise in CYCLES:
        bones, count, duration = validate(output / ("OBOZ_" + exercise + ".bytes"))
        frames = 48 if exercise in ("BALE","HANTLE") else 24
        if bones != len(indices) or count != frames+1 or abs(duration - frames / FPS) > .0001:
            raise ValueError(f"{exercise}: invalid animation export {bones=} {count=} {duration=}")
    if source.name=="model.bytes" or (source.parent/"actions"/"LEAN.bytes").is_file():
        from uniki_gruszki import bake_slips
        bake_slips(source.parent,output)
        # Full camp character export only. Pull-up-only and isolated rigs stay independent.
        if source.parent.name == 'BRAX' and (source.parent.parent/'NYXA/model.bytes').is_file():
            # Bake against Nyxa's own rest transforms. Reusing Brax's
            # position curves would change her bone lengths.
            bpy.ops.wm.read_factory_settings(use_empty=True)
            with gzip.open(source.parent.parent/'NYXA/model.bytes', 'rt') as file:
                partner_rows=json.load(file)["nodes"]
            partner_rig, partner_rest, partner_bones=build_rig(partner_rows)
            bpy.context.scene.render.fps=FPS
            bake_stations(partner_rig, partner_rows, partner_rest, partner_bones, output, write_clip, partner=True)
            bake_race_start(partner_rig, partner_rows, partner_rest, partner_bones, output, write_clip, "_NYXA")
            if validate(output/"OBOZ_PRZECIAGANIE_NYXA.bytes")[:2] != (len(partner_bones),25):
                raise ValueError("Invalid tug-of-war partner clip")
            from camp_motion import bake_movements
            bake_movements(source.parent.parent, output.parent/'CampMotion')
    print(f"CAMP_EXERCISE_FILES verified={len(CYCLES)} bones={len(indices)}")


if __name__ == "__main__":
    main()
