"""Full-body, two-phase training cycles authored for the camp's Brax skeleton."""
import math
from pathlib import Path

import bpy

# Absolute sagittal angles in the character's anatomical frame. Zero on a
# limb is straight down. Positive angles point towards the toes.
# torso, thighs L/R, shins L/R, upper arms L/R, forearms L/R
def pose(torso, thigh, shin, arm, forearm):
    def pair(angle):
        return angle if isinstance(angle, tuple) else (angle, angle)
    return (torso, *pair(thigh), *pair(shin), *pair(arm), *pair(forearm))


CYCLES = {
    "SKOK_TOR": (pose(9, 18, -12, 0, 36), pose(20, (82, 61), (-22, -68), (68, 87), (94, 112))),
    "OPONA": (pose(48, 94, -46, 34, 55), pose(12, 12, -9, 75, 120), pose(30, (38, 6), (-16, -24), 105, 97)),
    "SANIE": (pose(45, (71, 0), (-22, -34), 83, 90), pose(45, (0, 71), (-34, -22), 83, 90)),
    "BALE": (pose(40, 76, -41, 28, 52), pose(-6, 12, -9, 34, 105)),
    "PRZECIAGANIE": (pose(6, (46, 15), (-22, -32), (72, 86), (88, 98)), pose(-25, (68, 34), (-28, -35), (14, 33), (75, 92))),
    "PORECZE": (pose(7, -4, -38, -7, 0), pose(20, -8, -50, -56, 12)),
    "FALE": (pose(25, 44, -30, (58, 8), (92, 54)), pose(25, 44, -30, (8, 58), (54, 92))),
    "STOPIEN": (pose(8, (68, 8), (-9, -5), (0, 22), (54, 73)), pose(5, (9, 35), (-4, -45), (24, 0), (71, 45))),
    "ROZGRZEWKA": (pose(4, 10, -6, -8, 8), pose(2, 19, -10, 128, 150)),
    "ROWER": (pose(30, (78, 35), (-36, -18), 50, 79), pose(30, (35, 78), (-18, -36), 50, 79)),
    "WYCISKANIE": (pose(-86, 85, 0, 173, 176), pose(-86, 85, 0, 106, 170)),
    "BRZUSZKI": (pose(-63, 72, -15, 98, 147), pose(-10, 72, -15, 92, 141)),
    "HANTLE": (pose(0, 8, -5, 6, 12), pose(2, 9, -6, (6, 13), (12, 135))),
    "KETTLEBELL": (pose(54, 62, -24, -12, -4), pose(-4, 6, -3, 83, 89)),
}


def interpolate(keys, phase):
    # Three landmarks on the tire's lift, turnover and release. Otherwise
    # the first control drives the outward stroke and the second returns.
    times = (0., .5, .76, 1.) if len(keys) == 3 else (0., .5, 1.)
    poses = (*keys, keys[0])
    i = next((i for i in range(len(times) - 1) if phase <= times[i + 1]), len(times) - 2)
    u = (phase - times[i]) / (times[i + 1] - times[i])
    u = u * u * (3 - 2 * u)
    return [a + (b - a) * u for a, b in zip(poses[i], poses[i + 1])]


def station_pose(rig, exercise, phase, rest):
    angles = interpolate(CYCLES[exercise], phase)
    if exercise == "BALE":
        # Pick up, carry with two alternating strides, then set the load down.
        t = min(1., max(0., phase*3-1))
        lift = min(phase*3, 1., (1.-phase)*3) * .5
        angles = interpolate(CYCLES[exercise], lift)
        step = math.sin(4*math.pi*t)
        for j, sign in ((0,1),(1,-1)):
            angles[1+j] += 26*sign*step
            angles[3+j] -= 26*max(0., -sign*step)
    up, front, side = rig.up, rig.forward, rig.side
    def direction(angle, lateral=0):
        rad = math.radians(angle)
        return (front * math.sin(rad) - up * math.cos(rad) + side * lateral).normalized()

    spine = rig.point("Neck") - rig.point("Hips")
    rig.turn("Hips", spine, -direction(-angles[0]))
    for j, (hand, sign) in enumerate((("Left", 1), ("Right", -1))):
        def aim(bone, child, goal):
            rig.turn(hand + bone, rig.point(hand + child) - rig.point(hand + bone), goal)
        thigh, shin = angles[1+j], angles[3+j]
        arm, forearm = angles[5+j], angles[7+j]
        aim("UpLeg", "Leg", direction(thigh, sign * .07))
        aim("Leg", "Foot", direction(shin))
        aim("Foot", "ToeBase", rest[hand+"ToeBase"] - rest[hand+"Foot"])
        spread = max(.08,(174-arm)/55) if exercise == "WYCISKANIE" else .45 if exercise == "ROZGRZEWKA" else .07
        aim("Arm", "ForeArm", direction(arm, sign * spread))
        aim("ForeArm", "Hand", direction(forearm, -sign * spread * .45))

    def foot_level():
        return min(rig.point(s+"Foot").dot(up) for s in ("Left", "Right"))
    if exercise == "ROWER":
        # Complete pedal circles in opposite phases with the pelvis on the seat.
        rig.shift(up * ((rest["Hips"]-rest["LeftFoot"]).dot(up) * -.23))
        middle = rig.point("Hips") + front * (.15*rig.unit) - up*(.38*rig.unit)
        for hand, sign in (("Left", 1), ("Right", -1)):
            a = 2*math.pi*phase + (0 if sign==1 else math.pi)
            pedal = middle + side * (sign*.08*rig.unit)
            pedal += (front*math.sin(a)+up*math.cos(a))*(.095*rig.unit)
            rig.limb(hand+"UpLeg", hand+"Leg", hand+"Foot", pedal, front)
            rig.turn(hand+"Foot", rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),rest[hand+"ToeBase"]-rest[hand+"Foot"])
    elif exercise == "PORECZE":
        palms = (rig.point("LeftHand") + rig.point("RightHand")) * .5
        rig.shift(up * (rest["Hips"].dot(up) + .09*rig.unit - palms.dot(up)))
        for hand, sign in (("Left",1),("Right",-1)):
            grip = rig.origin + side*(sign*.18*rig.unit) + front*(.015*rig.unit)
            grip += up*((rest["Hips"]-rig.origin).dot(up)+.09*rig.unit)
            rig.limb(hand+"Arm",hand+"ForeArm",hand+"Hand",grip,-front + side*(sign*.45))
    else:
        ground = min(rest[s+"Foot"].dot(up) for s in ("Left","Right"))
        rise = .13*rig.unit if exercise == "STOPIEN" else 0
        if rise:
            rise *= (1-math.cos(2*math.pi*phase))*.5
        rig.shift(up*(ground + rise - foot_level()))
    # Fixed grip on handlebars and sled. Stay within reach on the measured rig.
    if exercise == "PRZECIAGANIE":
        center = (rig.point("LeftHand") + rig.point("RightHand"))*.5
        for hand, sign in (("Left",1),("Right",-1)):
            grip = center + (front*.088 + side*.016)*sign*rig.unit
            rig.limb(hand+"Arm",hand+"ForeArm",hand+"Hand",grip,-up+side*(sign*.5))
    if exercise in ("ROWER","SANIE"):
        for hand,sign in (("Left",1),("Right",-1)):
            grip = rig.origin + rig.side*(sign*.15*rig.unit)
            grip += front*((.41 if exercise=="ROWER" else .55)*rig.unit)
            grip += up*((.64 if exercise=="ROWER" else .70)*rig.unit)
            rig.limb(hand+"Arm",hand+"ForeArm",hand+"Hand",grip,-up+side*(sign*.5))


def bake_stations(rig, rows, matrices, indices, output, write_clip):
    for exercise in CYCLES:
        frames = 48 if exercise == "BALE" else 24
        name = "OBOZ_" + exercise
        rig.obj.animation_data_create()
        rig.obj.animation_data.action = None
        rig.reset()
        rest = {n:rig.point(n).copy() for n in rig.bones}
        rig.obj.animation_data.action = bpy.data.actions.new(name)
        samples = []
        for f in range(frames+1):
            rig.reset()
            station_pose(rig,exercise,f/frames,rest)
            samples.append([rig.point(n).copy() for n in ("LeftHand","RightHand","LeftFoot","RightFoot","Hips","Head")])
            rig.keys(f)
        motion = max((a-b).length for sample in samples for a,b in zip(sample,samples[0]))/rig.unit
        closure = max((a-b).length for a,b in zip(samples[-1],samples[0]))/rig.unit
        if not math.isfinite(motion) or motion < .025 or closure > .012:
            raise ValueError(f"{name}: motion={motion} closure={closure}")
        write_clip(Path(output)/(name+".bytes"),rig,rows,matrices,indices,name,frames)
        print(f"CAMP_EXERCISE {name} frames={frames+1} motion={motion:.3f} closure={closure:.4f}")
