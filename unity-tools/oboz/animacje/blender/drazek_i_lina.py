"""Bake camp pull-up and rope-climb exercises on a supplied Mixamo FBX.

blender -b --python drazek_i_lina.py -- model.fbx output_directory
The script keeps the imported bind pose and never changes bone lengths.
"""
import json
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector, Quaternion
sys.path.insert(0, str(Path(__file__).resolve().parent))
from chwyt_sprzetu import cylinder, supported_grip, palm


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
    """Fixed two-hand grip, full hang -> chin over bar -> full hang.

    The actual bind skeleton determines the rise, not a percentage of an
    assumed arm length. All bone lengths stay unchanged.
    """
    radius = .024
    arms = {}
    anchors = {}
    for hand, sign in (("Left",1),("Right",-1)):
        # Pronated grip. The thumb side points in toward the other hand.
        # The line between the index and little knuckles is oblique to a
        # horizontal bar on a real hand. Preserve its bind angle to the palm
        # so a straight wrist does not draw the hands together.
        axis = -rig.side*sign
        long = (rig.up+rig.forward*.16+rig.side*(sign*.065)).normalized()
        wrist = rig.point(hand+"Hand")
        bind_across = (rig.point(hand+"HandIndex1")-rig.point(hand+"HandPinky1")).normalized()
        skew = bind_across.dot((rig.point(hand+"HandMiddle1")-wrist).normalized())
        across = (axis-long*axis.dot(long)).normalized()*math.sqrt(1.-skew*skew)+long*skew
        _, along, inward = palm(rig,hand,across,long)
        elbow = rig.point(hand+"ForeArm")
        knuckles = rig.point(hand+"HandMiddle1") - wrist
        lower = (wrist-elbow).length
        upper = (elbow-shoulders[hand]).length
        fore = knuckles.normalized()
        handle = lower*fore + knuckles + inward*(radius+.018) - along*.005
        upper_dir = (fore-rig.forward*.035).normalized()
        anchors[hand] = shoulders[hand]+upper_dir*upper+handle
        arms[hand] = axis, upper, lower, fore, handle, across, long
    center = (anchors["Left"]+anchors["Right"])*.5
    # Match the two grip levels by elevating the clavicles. Do not bend
    # either elbow to hide asymmetric shoulders on the source skeleton.
    for hand,sign in (("Left",1),("Right",-1)):
        origin = rig.point(hand+"Shoulder")
        clavicle = shoulders[hand]-origin
        desired = clavicle + rig.up*(.025*rig.unit+(center-anchors[hand]).dot(rig.up))
        desired += rig.forward*(center-anchors[hand]).dot(rig.forward)
        planar = desired-rig.side*desired.dot(rig.side)
        outward = math.sqrt(max(0.,clavicle.length_squared-planar.length_squared))
        rig.turn(hand+"Shoulder",clavicle,planar+rig.side*sign*outward)
        anchors[hand] += rig.point(hand+"Arm")-shoulders[hand]
    center = (anchors["Left"]+anchors["Right"])*.5
    height = min(p.dot(rig.up) for p in anchors.values())
    center += rig.up*(height-center.dot(rig.up))
    chin = rig.point("Neck").lerp(rig.point("Head"), .6)
    rise = height+radius+.038*rig.unit-chin.dot(rig.up)
    travel = smooth(t/.46)*(1.-smooth((t-.54)/.46))
    # Follow the elbow down and back around the bar. Using a single IK
    # pole through a near-straight hang can select the opposite elbow arc.
    pitch = rig.up.cross(rig.forward).normalized()
    def pull_geometry(amount):
        bend_upper=Quaternion(pitch,math.radians(-135)*amount)
        bend_fore=Quaternion(pitch,math.radians(42)*amount)
        shifts=[]
        ideal_elbows={}
        ideal_shoulders={}
        for hand,(_,upper,_,fore,handle,_,_) in arms.items():
            upper_vec=(fore-rig.forward*.035).normalized()*upper
            shifts.append(upper_vec+handle-bend_upper@upper_vec-bend_fore@handle)
            ideal_elbows[hand]=anchors[hand]-bend_fore@handle
            ideal_shoulders[hand]=ideal_elbows[hand]-bend_upper@upper_vec
        return (shifts[0]+shifts[1])*.5,ideal_elbows,ideal_shoulders
    lo,hi=0.,1.16
    for _ in range(14):
        mid=(lo+hi)*.5
        if pull_geometry(mid)[0].dot(rig.up)<rise:lo=mid
        else:hi=mid
    displacement,ideal_elbows,ideal_shoulders=pull_geometry(hi*travel)
    rig.shift(displacement)
    for hand,sign in (("Left",1),("Right",-1)):
        hip=rig.point(hand+"UpLeg")
        leg=(hip-rig.point(hand+"Leg")).length+(rig.point(hand+"Leg")-rig.point(hand+"Foot")).length
        foot=hip-rig.up*(leg*(.99-.025*travel))-rig.forward*(leg*(.06+.11*travel))
        foot-=rig.side*(sign*.012*rig.unit)
        rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",foot,rig.forward)
        rig.turn(hand+"Foot",rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),rig.forward-rig.up*(.45+.12*travel))
    errors = []
    for hand,(axis,upper,lower,fore,handle,across,long) in arms.items():
        clav = rig.point(hand+"Shoulder")
        bone = rig.point(hand+"Arm")-clav
        wanted = ideal_shoulders[hand]-clav
        plane = wanted-rig.side*wanted.dot(rig.side)
        outward = math.sqrt(max(0.,bone.length_squared-plane.length_squared))
        sign = 1 if hand=="Left" else -1
        rig.turn(hand+"Shoulder",bone,plane+rig.side*(sign*outward))
        shoulder = rig.point(hand+"Arm")
        goal = center+axis*(anchors[hand]-center).dot(axis)
        pivot = goal-axis*handle.dot(axis)
        projected = shoulder+axis*(pivot-shoulder).dot(axis)
        ray = pivot-projected
        d = ray.length
        line = ray.normalized()
        upper_sq = upper**2-(projected-shoulder).length_squared
        ref = handle-axis*handle.dot(axis)
        x = (upper_sq-ref.length_squared+d*d)/(2*d)
        pole = ideal_elbows[hand]-projected
        pole -= axis*pole.dot(axis)+line*pole.dot(line)
        elbow = projected+line*x+pole.normalized()*math.sqrt(max(0.,upper_sq-x*x))
        dest = pivot-elbow
        rot = Quaternion(axis,math.atan2(axis.dot(ref.cross(dest)),ref.dot(dest)))
        wrist = elbow+(rot@fore)*lower
        rig.turn(hand+"Arm",rig.point(hand+"ForeArm")-shoulder,elbow-shoulder)
        rig.turn(hand+"ForeArm",rig.point(hand+"Hand")-rig.point(hand+"ForeArm"),wrist-elbow)
        socket = cylinder(rig,hand,rot@across,rot@long,radius,shaft_axis=axis)
        errors.append((socket-goal).length)
        direction = rig.point(hand+"Hand")-rig.point(hand+"ForeArm")
        palm_line = rig.point(hand+"HandMiddle1")-rig.point(hand+"Hand")
        if direction.angle(palm_line)>math.radians(.5):
            raise ValueError(f"{hand} wrist folds during pull-up")
    return max(errors)


def rope_climb(rig, t, shoulders):
    # Each wrist travels 2*step = 78% of the shorter full arm length.
    # Reach first, then pull the hips up; the supporting hand stays planted.
    step = rig.reach * .39
    advance = step * (smooth((t - .12) / .36) + smooth((t - .62) / .36))
    rig.shift(rig.up * advance)
    center = (shoulders["Left"] + shoulders["Right"]) / 2
    center += rig.forward * (.43 * rig.reach) - rig.up * (.19 * rig.reach)
    errors = []
    for side, sign, begin in (("Left", 1, 0), ("Right", -1, .5)):
        hand_progress = smooth((t - begin) / .24)
        grip = center + rig.side * (sign * rig.unit * .027)
        grip += rig.up * ((1 - sign) * step * .5 + 2 * step * hand_progress)
        grip -= rig.forward * (rig.unit * .07 * math.sin(math.pi * hand_progress))
        # The supporting hand encircles the 50 mm rope. The opposite hand
        # opens only between releasing its old grip and reaching the new one.
        goal=grip-rig.side*(sign*rig.unit*.027)+rig.forward*.055
        goal+=rig.up*.004
        axis=rig.up*sign
        long=rig.forward
        errors.append(supported_grip(rig,side,goal,axis,.025,rig.side*sign-rig.up*.8,long))
        opening=.84*math.sin(math.pi*hand_progress)
        if opening>.001:
            for digit in ("Thumb","Index","Middle","Ring","Pinky"):
                for segment in (1,2,3):
                    bone=rig.bones[side+"Hand"+digit+str(segment)]
                    bone.rotation_quaternion=bone.rotation_quaternion.slerp(Quaternion(),opening)
            bpy.context.view_layer.update()
        foot = rig.origin + rig.forward * (.16 * rig.unit) + rig.side * (sign * rig.unit * .047)
        # Draw the knees up to capture the rope, then extend through the foot lock.
        tuck = .5 - .5*math.cos(4*math.pi*(t-.06))
        foot += rig.up * (rig.unit*(.14+.14*tuck+(sign+1)*.025)+advance)
        foot += rig.forward*(rig.unit*.045*tuck)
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
    pullup_chin_clearance = []
    pullup_elbows = []
    clearance_over_shaft = []
    wrist_bends = []
    arm_lengths = {side: sum((rig.point(side + a) - rig.point(side + b)).length
                             for a, b in (("Arm", "ForeArm"), ("ForeArm", "Hand")))
                   for side in hand_heights}
    for frame in range(frames + 1):
        rig.reset()
        error = max(error, pose(rig, frame / frames, shoulders))
        if pose is pull_up:
            chin = rig.point("Neck").lerp(rig.point("Head"), .6)
            wrists = (rig.point("LeftHand") + rig.point("RightHand")) / 2
            pullup_chin_clearance.append((chin - wrists).dot(rig.up))
            for hand in ("Left","Right"):
                from chwyt_sprzetu import check_loaded_grip
                shaft, _ = check_loaded_grip(rig,hand,.024,shaft_axis=rig.side)
                across=rig.point(hand+"HandIndex1")-rig.point(hand+"HandPinky1")
                inward=-rig.side if hand=="Left" else rig.side
                if across.normalized().dot(inward)<.85:
                    raise ValueError(f"{hand}: thumb is facing away from the opposite hand")
                clearance_over_shaft.append((chin-shaft).dot(rig.up)-.024)
                fore = rig.point(hand+"Hand")-rig.point(hand+"ForeArm")
                palm_line = rig.point(hand+"HandMiddle1")-rig.point(hand+"Hand")
                wrist_bends.append(math.degrees(fore.angle(palm_line)))
            pullup_elbows.append(min(
                (rig.point(side + "Arm") - rig.point(side + "ForeArm")).angle(
                    rig.point(side + "Hand") - rig.point(side + "ForeArm"))
                for side in ("Left", "Right")
            ))
        if pose is rope_climb:
            for side in hand_heights:
                hand_heights[side].append(rig.point(side + "Hand").dot(rig.up))
        rig.keys(frame)
    if error > .005 * rig.unit:
        raise ValueError(f"{name}: wrist target exceeds reach by {error * 1000:.2f} mm")
    report = {"action": name, "frames": frames + 1, "wrist_error_mm": round(error * 1000, 3)}
    if pose is pull_up:
        if min(pullup_elbows[0], pullup_elbows[-1]) < math.radians(174):
            raise ValueError(f"Pull-up: incomplete elbow extension at hang {math.degrees(pullup_elbows[0]):.2f}")
        if max(clearance_over_shaft)<.025*rig.unit or max(pullup_chin_clearance)<=0:
            raise ValueError(f"Pull-up: incomplete rise {max(clearance_over_shaft)=}, {max(pullup_chin_clearance)=}")
        report["chin_above_bar_mm"] = round(max(clearance_over_shaft)*1000,1)
        report["max_wrist_bend_deg"] = round(max(wrist_bends),2)
        report["chin_above_wrist_mm"] = round(max(pullup_chin_clearance) * 1000, 3)
        report["hang_elbow_deg"] = round(math.degrees(min(pullup_elbows[0], pullup_elbows[-1])), 2)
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
