"""Extract one landing-to-landing cycle from the owner's Jump Rope FBX."""
import hashlib
import json
import sys
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

source, output = map(Path, sys.argv[sys.argv.index("--") + 1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(source.resolve()))
rig = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
bones = {bone.name.removeprefix("Character1_"): bone for bone in rig.pose.bones}
names = ["Hips", "Spine", "Spine1", "Spine2", "Neck", "Head"]
names += [side + limb for side in ("Left", "Right")
          for limb in ("Shoulder", "Arm", "ForeArm", "Hand", "UpLeg", "Leg", "Foot", "ToeBase")]
names = [name for name in names if name in bones]
world = rig.matrix_world.copy()
rest = {name: world @ bones[name].bone.matrix_local for name in names}
up = Vector((0, 0, 1))
side = (rest["LeftArm"].translation - rest["RightArm"].translation).normalized()
basis = Matrix((side, up.cross(side), up)).transposed().to_quaternion()
scale = (rest["Head"].translation - rest["LeftFoot"].translation).dot(up)
scene = bpy.context.scene
first, last, count = 1430, 1486, 17
scene.frame_set(first)
hips0 = (world @ bones["Hips"].head).z
samples = []
for i in range(count + 1):
    frame = first + (last - first) * i / count
    scene.frame_set(int(frame), subframe=frame % 1)
    row = []
    for name in names:
        pose = world @ bones[name].matrix
        delta = basis.inverted() @ pose.to_quaternion() @ rest[name].to_quaternion().inverted() @ basis
        row.append([round(x, 6) for x in delta])
    height = ((world @ bones["Hips"].head).z - hips0) / scale
    samples.append([round(height, 6), row])
# A single repetition can be retriggered from the same landing pose.
samples[-1] = samples[0]
doc = {"source": source.name, "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
       "frames_in_fbx": [first, last], "bones": names, "samples": samples}
output.write_text(json.dumps(doc, separators=(",", ":")) + "\n")
