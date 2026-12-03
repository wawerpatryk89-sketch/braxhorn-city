"""Bake camp pull-up and rope-climb exercises on a supplied Mixamo FBX.

blender -b --python drazek_i_lina.py -- model.fbx output_directory
The script keeps the imported bind pose and never changes bone lengths.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector


FPS = 30


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


class Rig:
    def __init__(self, obj):
        self.obj = obj
        self.world = obj.matrix_world.copy()
        self.inverse = self.world.inverted()
        self.bones = {
            bone.name.split(":")[-1].removeprefix("mixamorig"): bone
            for bone in obj.pose.bones
        }
        self.hips = self.bones["Hips"]
        self.up = Vector((0, 0, 1))
        self.side = (self.point("LeftArm") - self.point("RightArm")).normalized()
        forward = self.point("LeftToeBase") - self.point("LeftFoot")
        self.forward = (forward - self.up * forward.dot(self.up)
                        - self.side * forward.dot(self.side)).normalized()
        if self.forward.length < 1e-7:
            raise ValueError("Cannot determine the rig's forward axis from its foot and toe bones")
        self.origin = (self.point("LeftFoot") + self.point("RightFoot")) / 2
        self.unit = (self.point("Head") - self.origin).dot(self.up)
        self.reach = min(sum((self.point(side + a) - self.point(side + b)).length
                             for a, b in (("Arm", "ForeArm"), ("ForeArm", "Hand")))
                         for side in ("Left", "Right"))
        self.pose_bones = list(obj.pose.bones)
        for bone in self.pose_bones:
            bone.rotation_mode = "QUATERNION"

    def reset(self):
        for bone in self.pose_bones:
            bone.matrix_basis.identity()
        bpy.context.view_layer.update()

    def point(self, name):
        return self.world @ self.bones[name].head

    def shift(self, world_delta):
        matrix = self.hips.matrix.copy()
        matrix.translation += self.inverse.to_3x3() @ world_delta
        self.hips.matrix = matrix
        bpy.context.view_layer.update()

    def turn(self, name, current, wanted):
        if current.length < 1e-7 or wanted.length < 1e-7:
            return
        bone = self.bones[name]
        transform = self.world @ bone.matrix
        rotation = current.rotation_difference(wanted).to_matrix().to_4x4()
        moved = rotation @ transform
        moved.translation = transform.translation
        bone.matrix = self.inverse @ moved
        bpy.context.view_layer.update()

    def limb(self, upper, lower, end, target, pole):
        a, b, c = (self.point(n) for n in (upper, lower, end))
        first, second = (a - b).length, (b - c).length
        delta = target - a
        axis = delta.normalized()
        if axis.length < 1e-7:
            raise ValueError(f"Coincident shoulder/hip and target for {end}")
        margin = .0001 * self.unit
        distance = min(first + second - margin, max(abs(first - second) + margin, delta.length))
        bend = pole - axis * axis.dot(pole)
        if bend.length < 1e-7:
            bend = self.forward.cross(axis)
        bend.normalize()
        along = (first * first + distance * distance - second * second) / (2 * distance)
        joint = a + axis * along + bend * math.sqrt(max(0, first * first - along * along))
        self.turn(upper, b - a, joint - a)
        self.turn(lower, self.point(end) - self.point(lower), a + axis * distance - self.point(lower))
        return (self.point(end) - target).length

    def keys(self, frame):
        self.hips.keyframe_insert("location", frame=frame)
        for bone in self.pose_bones:
            bone.keyframe_insert("rotation_quaternion", frame=frame, group=bone.name)

    def wrist(self, side, goal, pole, direction):
        error = self.limb(side + "Arm", side + "ForeArm", side + "Hand", goal, pole)
        hand = self.bones[side + "Hand"]
        middle = side + "HandMiddle1"
        palm = (self.point(middle) - self.point(side + "Hand") if middle in self.bones
                else self.world.to_3x3() @ (hand.tail - hand.head))
        self.turn(side + "Hand", palm, direction)
        return error


def pull_up(rig, t, shoulders):
    travel = smooth(t / .42) * (1 - smooth((t - .56) / .44))
    rig.shift(rig.up * (rig.reach * .6 * travel))
    errors = []
    for side, sign in (("Left", 1), ("Right", -1)):
        grip = shoulders[side] + rig.side * (sign * rig.reach * .08)
        grip += rig.up * (rig.reach * .9) + rig.forward * (rig.reach * .27)
        pole = rig.side * (.65 * sign) - rig.up + rig.forward * .3
        errors.append(rig.wrist(side, grip, pole, rig.forward - rig.up * .3))
    return max(errors)


def rope_climb(rig, t, shoulders):
    # Each wrist travels 2*step = 78% of the shorter full arm length.
    # Reach first, then pull the hips up; the supporting hand stays planted.
    step = rig.reach * .39
    advance = step * (smooth((t - .12) / .36) + smooth((t - .62) / .36))
    rig.shift(rig.up * advance)
    center = (shoulders["Left"] + shoulders["Right"]) / 2
    center += rig.forward * (.30 * rig.reach) + rig.up * (.08 * rig.reach)
    errors = []
    for side, sign, begin in (("Left", 1, 0), ("Right", -1, .5)):
        hand_progress = smooth((t - begin) / .24)
        grip = center + rig.side * (sign * rig.unit * .027)
        grip += rig.up * ((1 - sign) * step * .5 + 2 * step * hand_progress)
        grip -= rig.forward * (rig.unit * .07 * math.sin(math.pi * hand_progress))
        errors.append(rig.wrist(side, grip, rig.side * sign - rig.up * .8, rig.forward))
        foot = rig.origin + rig.forward * (.16 * rig.unit) + rig.side * (sign * rig.unit * .047)
        foot += rig.up * (.22 * rig.unit + advance + (sign + 1) * .035 * rig.unit)
        rig.limb(side + "UpLeg", side + "Leg", side + "Foot", foot, rig.forward + rig.side * (.4 * sign))
    return max(errors)


def bake(rig, name, pose, frames):
    rig.obj.animation_data_create()
    rig.obj.animation_data.action = bpy.data.actions.new(name)
    action = rig.obj.animation_data.action
    action.use_fake_user = True
    rig.reset()
    shoulders = {side: rig.point(side + "Arm") for side in ("Left", "Right")}
    error = 0
    hand_heights = {"Left": [], "Right": []}
    arm_lengths = {side: sum((rig.point(side + a) - rig.point(side + b)).length
                             for a, b in (("Arm", "ForeArm"), ("ForeArm", "Hand")))
                   for side in hand_heights}
    for frame in range(frames + 1):
        rig.reset()
        error = max(error, pose(rig, frame / frames, shoulders))
        if pose is rope_climb:
            for side in hand_heights:
                hand_heights[side].append(rig.point(side + "Hand").dot(rig.up))
        rig.keys(frame)
    if error > .005 * rig.unit:
        raise ValueError(f"{name}: wrist target exceeds reach by {error * 1000:.2f} mm")
    report = {"action": name, "frames": frames + 1, "wrist_error_mm": round(error * 1000, 3)}
    if pose is rope_climb:
        half = frames // 2
        for side, start, end in (("Left", 0, half), ("Right", half, frames)):
            travel = max(hand_heights[side][start:end + 1]) - hand_heights[side][start]
            ratio = travel / arm_lengths[side]
            if ratio < .75:
                raise ValueError(f"{name}: {side} hand vertical reach {ratio:.1%}, required >=75%")
            report[side.lower() + "_reach_ratio"] = round(ratio, 4)
    return report


def main():
    source, output = map(Path, sys.argv[sys.argv.index("--") + 1:])
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source.resolve()), use_anim=False)
    armatures = [obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"]
    if len(armatures) != 1:
        raise ValueError("Expected exactly one armature in the source FBX")
    rig = Rig(armatures[0])
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = 0
    scene.frame_end = 72
    report = [bake(rig, "OBOZ_DRAZEK_PODCIAGANIE", pull_up, 60),
              bake(rig, "OBOZ_LINA_DWA_PRZECHWYTY", rope_climb, 72)]
    scene.frame_set(0)
    bpy.ops.wm.save_as_mainfile(filepath=str((output / "oboz_drazek_i_lina.blend").resolve()), compress=True)
    (output / "pomiary_chwytu.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report))


if __name__ == "__main__":
    main()
