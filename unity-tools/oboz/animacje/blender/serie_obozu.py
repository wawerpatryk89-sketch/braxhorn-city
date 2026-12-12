"""Full-body, two-phase training cycles authored for the camp's Brax skeleton."""
import math
from pathlib import Path

import bpy
from mathutils import Quaternion
from chwyt_sprzetu import exercise_grip, supported_grip, check_loaded_grip, palm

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
    "PORECZE": (pose(5, 0, -55, -7, 0), pose(15, 5, -76, -56, 12)),
    "FALE": (pose(25, 44, -30, (58, 8), (92, 54)), pose(25, 44, -30, (8, 58), (54, 92))),
    "STOPIEN": (pose(8, (68, 8), (-9, -5), (0, 22), (54, 73)), pose(5, (9, 35), (-4, -45), (24, 0), (71, 45))),
    "ROZGRZEWKA": (pose(4, 10, -6, -8, 8), pose(2, 19, -10, 128, 150)),
    "ROWER": (pose(37, (78, 35), (-36, -18), 50, 79), pose(37, (35, 78), (-18, -36), 50, 79)),
    "WYCISKANIE": (pose(-86, 85, 0, 173, 176), pose(-86, 85, 0, 106, 170)),
    "BRZUSZKI": (pose(-112, 72, -15, 98, 147), pose(-12, 72, -15, 92, 141)),
    "HANTLE": (pose(4, 12, -9, 3, 14), pose(1, 10, -7, (3, 9), (14, 147))),
    "KETTLEBELL": (pose(48, 62, -24, (5,-12), (43,-4)), pose(1, 10, -5, (-18,83), (9,89))),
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
    if exercise == "HANTLE":
        stroke = (phase*2.) % 1.
        active = -1 if phase<.5 else 1
        angles = interpolate(CYCLES[exercise], stroke)
        if active == 1:
            angles[5:7] = reversed(angles[5:7])
            angles[7:9] = reversed(angles[7:9])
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

    if exercise=="PRZECIAGANIE" and rig.reach<=.54:
        angles[0]=6.+(angles[0]-6.)*(21./31.)
    spine = rig.point("Neck") - rig.point("Hips")
    rig.turn("Hips", spine, -direction(-angles[0]))
    if exercise in ("SANIE","PRZECIAGANIE"):
        # Load passes from the planted foot through the trunk to the opposite
        # shoulder. Solve both chains afterwards, so the contacts stay fixed.
        swing=math.sin(2*math.pi*phase)
        driving=exercise=="SANIE"
        yaw=(10. if driving else 5.)*swing
        pitch=(6.*swing*swing-2.) if driving else 3.*swing
        roll=(-4. if driving else 2.)*swing
        for name, weight in (("Spine",.35),("Spine1",.38),("Spine2",.27),("Neck",-.56),("Head",-.23)):
            bone=rig.bones[name]
            matrix=rig.world@bone.matrix
            turn=(Quaternion(up,math.radians(weight*yaw)) @
                  Quaternion(up.cross(front),math.radians(weight*pitch)) @
                  Quaternion(front,math.radians(weight*roll)))
            posed=turn.to_matrix().to_4x4()@matrix
            posed.translation=matrix.translation
            bone.matrix=rig.inverse@posed
            bpy.context.view_layer.update()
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

    if exercise == "ROWER":
        # Distribute extension up the back and neck. Keep the rider looking
        # along the track; the head responds slightly to the pedal stroke.
        tilt = up.cross(front).normalized()
        nod = math.sin(2*math.pi*phase)
        for name, degrees in (("Spine2",-4),("Neck",-12+1.6*nod),("Head",-11+.8*nod)):
            bone = rig.bones[name]
            m = rig.world@bone.matrix
            corrected = Quaternion(tilt,math.radians(degrees)).to_matrix().to_4x4()@m
            corrected.translation = m.translation
            bone.matrix = rig.inverse@corrected
            bpy.context.view_layer.update()
    def foot_level():
        return min(rig.point(s+"Foot").dot(up) for s in ("Left", "Right"))
    if exercise == "ROWER":
        # Complete pedal circles in opposite phases with the pelvis on the seat.
        rig.shift(up * ((rest["Hips"]-rest["LeftFoot"]).dot(up) * -.23))
        middle = rig.point("Hips") + front*.34 - up*.565
        for hand, sign in (("Left", 1), ("Right", -1)):
            a = 2*math.pi*phase + (0 if sign==1 else math.pi)
            pedal = middle + side * (sign*.19)
            pedal += (front*math.sin(a)+up*math.cos(a))*.217
            rig.limb(hand+"UpLeg", hand+"Leg", hand+"Foot", pedal, front+side*(sign*.22))
            rig.turn(hand+"Foot", rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),rest[hand+"ToeBase"]-rest[hand+"Foot"])
    elif exercise == "BRZUSZKI":
        # The original decline bench drops 25 degrees toward the head. Set the
        # pelvis at its high end and hook both feet under the lower roller.
        hips=rig.point("Hips")
        rig.shift(up*(rest["Hips"]-hips).dot(up))
        hips=rig.point("Hips")
        chest=rig.point("Spine2")
        torso=(rig.point("Neck")-hips).normalized()
        outward=side.cross(torso).normalized()
        if outward.dot(front)*torso.dot(up)<0:
            outward=-outward
        for hand,sign in (("Left",1),("Right",-1)):
            ankle=hips+side*(sign*.105)+front*.312-up*.211
            rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",ankle,up+front*.3)
            rig.turn(hand+"Foot",rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),front+up*.32)
            wrist=chest-side*(sign*.054)+outward*.148+torso*(.065 if hand=="Left" else .015)
            rig.limb(hand+"Arm",hand+"ForeArm",hand+"Hand",wrist,-torso+side*sign*.82)
            rig.turn(hand+"Hand",rig.point(hand+"HandMiddle1")-rig.point(hand+"Hand"),rig.point(hand+"Hand")-rig.point(hand+"ForeArm"))
    elif exercise == "PORECZE":
        # Set the top from the actual arm lengths and rail spacing. Lower
        # both shoulders while the two palm sockets stay on the same rails.
        descent = (1-math.cos(2*math.pi*phase))*.5
        lift = float("inf")
        anchors = {}
        for hand, sign in (("Left",1),("Right",-1)):
            grip = rig.origin + side*(sign*.5) + front*(.015*rig.unit)
            grip += up*((rest["Hips"]-rig.origin).dot(up)+.09*rig.unit)
            axis = front*sign
            _,along,inward = palm(rig,hand,axis,-up)
            offset = rig.point(hand+"HandMiddle1")-rig.point(hand+"Hand")+inward*.058-along*.005
            shoulder = rig.point(hand+"Arm")
            delta = shoulder-(grip-offset)
            horizontal = delta-up*delta.dot(up)
            length = sum((rig.point(hand+a)-rig.point(hand+b)).length for a,b in (("Arm","ForeArm"),("ForeArm","Hand")))
            lift = min(lift,math.sqrt(max(0,(length*.985)**2-horizontal.length_squared))-delta.dot(up))
            anchors[hand] = grip
        rig.shift(up*(lift+(.028-descent*.175)*rig.unit))
        for hand,sign in (("Left",1),("Right",-1)):
            error=supported_grip(rig,hand,anchors[hand],front*sign,.040,-front+side*(sign*.20),-up)
            if error>.005:
                raise ValueError(f"{hand} missed the dip rail by {error:.3f} m")
    elif exercise=="STOPIEN":
        # Lead foot plants first, then the trailing foot. Reverse on descent.
        u=phase if phase<.5 else 1.-phase
        def ease(x):
            x=min(1.,max(0.,x))
            return x*x*(3.-2.*x)
        body=ease((u-.065)/.39)
        rig.shift(front*(.32*body)+up*(.2*body-.045))
        for hand,delay in (("Left",0.),("Right",.235)):
            t=min(1.,max(0.,(u-delay)/.235))
            foot=rest[hand+"Foot"]+front*(.32*ease((t-.18)/.8))
            foot+=up*(.20*ease(t/.72)+.10*math.sin(math.pi*t))
            rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",foot,front)
            rig.turn(hand+"Foot",rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),rest[hand+"ToeBase"]-rest[hand+"Foot"])
    else:
        ground = min(rest[s+"Foot"].dot(up) for s in ("Left","Right"))
        rig.shift(up*(ground-foot_level()))
    if exercise=="HANTLE":
        # Transfer load toward the working arm. Keep both feet planted and
        # counterbalance with the thorax and the free shoulder.
        pulse=(1-math.cos(2*math.pi*stroke))*.5
        rig.shift(side*(active*.018*rig.unit*pulse))
        for name,angle in (("Spine",3.),("Spine1",2.),("Spine2",2.)):
            if name in rig.bones:
                b=rig.bones[name]
                m=rig.world@b.matrix
                q=Quaternion(up, math.radians(angle)*pulse*(-active))@Quaternion(front, math.radians(1.3)*pulse*(-active))
                changed=q.to_matrix().to_4x4()@m
                changed.translation=m.translation
                b.matrix=rig.inverse@changed
                bpy.context.view_layer.update()
        for hand,sign in (("Left",1),("Right",-1)):
            goal=rest[hand+"Foot"]+side*(sign*.025*rig.unit)+front*(sign*.044*rig.unit)
            rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",goal,front)
            rig.turn(hand+"Foot",rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),rest[hand+"ToeBase"]-rest[hand+"Foot"])
    if exercise=="KETTLEBELL":
        for hand, sign in (("Left",1),("Right",-1)):
            target=rig.origin+side*(sign*.18)+front*.07
            target+=up*(rest[hand+"Foot"]-rig.origin).dot(up)
            rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",target,front)
            rig.turn(hand+"Foot",rig.point(hand+"ToeBase")-rig.point(hand+"Foot"),rest[hand+"ToeBase"]-rest[hand+"Foot"])
    # Fixed grip on handlebars and sled. Stay within reach on the measured rig.
    if exercise == "PRZECIAGANIE":
        # Both players brace on the mat. The rope runs beside the hip,
        # through each calibrated grip. Nyxa has a longer hip attachment.
        pull=.5-.5*math.cos(2*math.pi*phase)
        hips=rig.point("Hips")
        base=rig.origin+up*(.865-rig.origin.dot(up)-(.065 if rig.reach>.54 else .042)*pull)
        rig.shift(base-hips-front*.048*pull)
        # Clearance determined from the textured athlete meshes. Account
        # for padded fingers and the palm skin beyond the skeletal socket.
        thick=rig.reach>.54
        socket=.062 if thick else .036
        center=rig.origin+front*(.315-.188*pull)-side*(.265 if thick else .21)
        center+=up*(1.065-.14*pull+.022*swing-rig.origin.dot(up))
        for hand, sign in (("Left",1),("Right",-1)):
            ankle=rig.origin+side*(sign*.155)+front*(sign*.155+.04)
            ankle+=up*(rest[hand+"Foot"]-rig.origin).dot(up)
            foot_error=rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",ankle,front+side*sign*.25)
            shoe=rig.bones[hand+"Foot"]
            fixed=shoe.bone.matrix_local.copy()
            fixed.translation=shoe.matrix.translation
            shoe.matrix=fixed
            bpy.context.view_layer.update()
            grip=center+front*(sign*.079)+up*(sign*.014*(pull-.5))
            error=supported_grip(rig,hand,grip,front*sign,socket-(.006 if thick and sign==1 else 0.),-up+side*(sign*.50),up+side*sign*.35)
            if error>.003 or foot_error>.003:
                raise ValueError(f"Rope contact {phase=} {hand=} error={error:.5f} foot={foot_error:.5f}")
    if exercise=="SANIE":
        # The two lanes are 16 m. One complete clip is a left and a right
        # stride. Cancel the exact sled travel under the supporting sole.
        stride=16./24.
        bend=math.sin(phase*2*math.pi)**2
        hips=rig.origin-up*rig.origin.dot(up)+up*(.837+.025*bend)
        rig.shift(hips-rig.point("Hips")+side*(.033*swing)+front*(.037*bend-.016))
        for hand,sign in (("Left",1),("Right",-1)):
            u=(phase+(0. if sign==1 else .5))%1.
            t=min(1.,2*u)
            swing=t*t*(3.-2.*t)
            z=-.09+stride*((-.5-2.*u+2.*swing) if u<.5 else (1.5-2.*u))
            ankle=rig.origin+side*(sign*.121)+front*z
            ankle+=up*((rest[hand+"Foot"]-rig.origin).dot(up)+.136*math.sin(math.pi*t)**2)
            error=rig.limb(hand+"UpLeg",hand+"Leg",hand+"Foot",ankle,front+side*sign*.13)
            shoe=rig.bones[hand+"Foot"]
            fixed=shoe.bone.matrix_local.copy()
            fixed.translation=shoe.matrix.translation
            shoe.matrix=fixed
            bpy.context.view_layer.update()
            if error>.002:
                raise ValueError(f"Sled foot {phase=} {hand=} missed by {error:.4f}")
    if exercise in ("ROWER","SANIE"):
        for hand,sign in (("Left",1),("Right",-1)):
            if exercise=="ROWER":
                grip=rig.point("Hips")+front*.79+up*.235+side*(sign*.29)
                error=supported_grip(rig,hand,grip,side*sign,.049 if sign==1 else .052,-up+side*(sign*.45),front-up*.25)
                if error>.002:
                    raise ValueError(f"Bike grip {phase=} {hand=} missed by {error:.4f}")
            else:
                grip=rig.origin+side*(sign*.24)+front*.88+up*(1.085-rig.origin.dot(up))
                error=supported_grip(rig,hand,grip,up*sign,.046 if sign==1 else .055,-up+side*(sign*.5),front)
                if error>.002:
                    raise ValueError(f"Sled grip {phase=} {hand=} missed by {error:.4f}")
    exercise_grip(rig,exercise,phase)


def bake_stations(rig, rows, matrices, indices, output, write_clip, partner=False):
    for exercise in (("PRZECIAGANIE",) if partner else CYCLES):
        frames = 48 if exercise in ("BALE","HANTLE") else 24
        name = "OBOZ_" + exercise + ("_NYXA" if partner else "")
        rig.obj.animation_data_create()
        rig.obj.animation_data.action = None
        rig.reset()
        rest = {n:rig.point(n).copy() for n in rig.bones}
        rig.obj.animation_data.action = bpy.data.actions.new(name)
        samples = []
        grip_arcs = []
        shaft_heights = []
        for f in range(frames+1):
            rig.reset()
            station_pose(rig,exercise,f/frames,rest)
            samples.append([rig.point(n).copy() for n in ("LeftHand","RightHand","LeftFoot","RightFoot","Hips","Head")])
            if exercise in ("HANTLE","WYCISKANIE"):
                radius = .0192 if exercise=="WYCISKANIE" else .021
                right, arc = check_loaded_grip(rig,"Right",radius)
                grip_arcs.append(arc)
                left, arc = check_loaded_grip(rig,"Left",radius)
                grip_arcs.append(arc)
                if exercise=="WYCISKANIE":
                    if abs((left-right).length-.386*rig.unit)>.003 or abs((left-right).dot(rig.up))>.003:
                        raise ValueError(f"{name}: hands are off the bar at frame {f}")
                    shaft_heights.append(((left+right)*.5).dot(rig.up))
            rig.keys(f)
        motion = max((a-b).length for sample in samples for a,b in zip(sample,samples[0]))/rig.unit
        closure = max((a-b).length for a,b in zip(samples[-1],samples[0]))/rig.unit
        if not math.isfinite(motion) or motion < .025 or closure > .012:
            raise ValueError(f"{name}: motion={motion} closure={closure}")
        if grip_arcs:
            print(f"CAMP_GRIP {name} minimum_finger_wrap_degrees={min(grip_arcs):.1f}")
        if shaft_heights and max(shaft_heights)-min(shaft_heights)<.24*rig.unit:
            raise ValueError(f"{name}: incomplete bar travel")
        if exercise=="HANTLE":
            for col,peak in ((0,3*frames//4),(1,frames//4)):
                if (samples[peak][col]-samples[0][col]).dot(rig.up)<.21*rig.unit:
                    raise ValueError(f"{name}: arm {col} never completed its curl")
        if exercise=="PORECZE" and (samples[0][4]-samples[frames//2][4]).dot(rig.up)<.14*rig.unit:
            raise ValueError(f"{name}: insufficient dip depth")
        if exercise=="HANTLE" and max((sample[5]-samples[0][5]).length for sample in samples)<.025*rig.unit:
            raise ValueError(f"{name}: torso stayed rigid during the curl")
        write_clip(Path(output)/(name+".bytes"),rig,rows,matrices,indices,name,frames)
        print(f"CAMP_EXERCISE {name} frames={frames+1} motion={motion:.3f} closure={closure:.4f}")
