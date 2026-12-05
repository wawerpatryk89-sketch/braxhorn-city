"""Form a power grip on the finger chains without changing their lengths."""
import math
import bpy
from mathutils import Matrix, Quaternion

DIGITS = ("Index", "Middle", "Ring", "Pinky")


def frame(across, long):
    a=across.normalized()
    d=(long-a*long.dot(a)).normalized()
    return Matrix((a,d,a.cross(d))).transposed()


def palm(rig, hand, across, long):
    prefix=hand+"Hand"
    wrist=rig.point(prefix)
    basis=frame(rig.point(prefix+"Index1")-rig.point(prefix+"Pinky1"),rig.point(prefix+"Middle1")-wrist)
    target=frame(across,long)
    bone=rig.bones[prefix]
    mat=rig.world@bone.matrix
    oriented=(target@basis.transposed()).to_4x4()@mat
    oriented.translation=mat.translation
    bone.matrix=rig.inverse@oriented
    bpy.context.view_layer.update()
    return target.col[0].copy(),target.col[1].copy(),target.col[2].copy()*(-1 if hand=="Left" else 1)


def aim_handle(rig,hand,goal,axis,long,radius,pole):
    _,along,inward=palm(rig,hand,axis,long)
    wrist=rig.point(hand+"Hand")
    offset=rig.point(hand+"HandMiddle1")+inward*(radius+.018)-along*.005-wrist
    return rig.limb(hand+"Arm",hand+"ForeArm",hand+"Hand",goal-offset,pole)


def cylinder(rig,hand,across,long,radius):
    axis,along,inward=palm(rig,hand,across,long)
    prefix=hand+"Hand"
    middle=rig.point(prefix+"Middle1")
    center=middle+inward*(radius+.018)-along*.005
    def in_plane(v):return v-axis*v.dot(axis)
    for finger in DIGITS:
        root=prefix+finger
        for segment in (1,2,3):
            bone=root+str(segment)
            a=rig.point(bone)
            delta=rig.point(root+str(segment+1))-a
            radial=in_plane(a-center)
            length=delta.length
            # The phalanx clears the solid shaft while the pad touches it.
            next_r=max(math.hypot(radius+.010,length*.53),length-radial.length+.001)
            cosine=(radial.length_squared+next_r**2-length**2)/(2*radial.length*next_r)
            angle=math.acos(max(-1.,min(1.,cosine)))
            sweep=1 if axis.cross(-inward).dot(along)>0 else -1
            aim=Quaternion(axis,sweep*angle)@radial.normalized()*next_r-radial
            rig.turn(bone,delta,aim)
    thumb=prefix+"Thumb"
    distal=(rig.point(thumb+"4")-rig.point(thumb+"3")).length
    direction=(-axis*.78+along*.48+inward*.4).normalized()
    tip=center+axis*.028-along*(radius+.012)+inward*.008
    last=tip-direction*distal
    rig.limb(thumb+"1",thumb+"2",thumb+"3",last,axis-inward*.3)
    rig.turn(thumb+"3",rig.point(thumb+"4")-rig.point(thumb+"3"),tip-rig.point(thumb+"3"))
    return center


def bench(rig, phase):
    # The same shaft crosses both hands at a constant width in every frame.
    side,up,front=rig.side,rig.up,rig.forward
    mid=(rig.point("LeftHand")+rig.point("RightHand"))*.5
    shoulders=(rig.point("LeftArm")+rig.point("RightArm"))*.5
    mid+=side*(shoulders-mid).dot(side)
    long=up+front*.12
    offsets={}
    for hand,sign in (("Left",1),("Right",-1)):
        _,along,inward=palm(rig,hand,-side*sign,long)
        offsets[hand]=rig.point(hand+"HandMiddle1")+inward*.0372-along*.005-rig.point(hand+"Hand")
    mid+=(offsets["Left"]+offsets["Right"])*.5
    # At the bottom the shaft crosses the lower chest; elbows fold to either side.
    descent=(1.-math.cos(2.*math.pi*phase))*.5
    mid-= (up*.120 + front*.105)*(rig.unit*descent)
    targets={}
    correction=0.
    for hand,sign in (("Left",1),("Right",-1)):
        shoulder=rig.point(hand+"Arm")
        wrist=rig.point(hand+"Hand")
        reach=(shoulder-rig.point(hand+"ForeArm")).length+(wrist-rig.point(hand+"ForeArm")).length
        p=mid+side*(sign*.193*rig.unit)-offsets[hand]
        horiz=p-shoulder
        height=horiz.dot(up)
        cap=math.sqrt(max(0.,(reach-.004)**2-(horiz-up*height).length_squared))
        correction=max(correction,height-cap)
        targets[hand]=p
    for hand,sign in (("Left",1),("Right",-1)):
        t=targets[hand]-up*correction
        rig.limb(hand+"Arm",hand+"ForeArm",hand+"Hand",t,side*sign-front*.34-up*.38)
        cylinder(rig,hand,-side*sign,long,.0192)


def exercise_grip(rig,name,phase):
    side,up,front=rig.side,rig.up,rig.forward
    if name=="WYCISKANIE":
        bench(rig,phase)
        return
    for hand,sign in (("Left",1),("Right",-1)):
        wrist=rig.point(hand+"Hand")
        forearm=wrist-rig.point(hand+"ForeArm")
        if name=="HANTLE" and hand=="Right":
            cylinder(rig,hand,side,forearm,.021)
        elif name=="KETTLEBELL" and hand=="Right":
            cylinder(rig,hand,-side,forearm,.013)
        elif name=="PORECZE":
            cylinder(rig,hand,front*sign,-up+front*.28,.040)
        elif name=="ROWER":
            cylinder(rig,hand,side*sign,front-up*.25,.021)
        elif name in ("FALE","PRZECIAGANIE"):
            cylinder(rig,hand,front*sign,up+side*sign*.35,.023 if name=="FALE" else .030)
        elif name=="SANIE":
            cylinder(rig,hand,up*sign,front,.022)


def check_loaded_grip(rig, hand, radius):
    """Measure the four complete digital chains around the shaft and the thumb tip."""
    prefix = hand + "Hand"
    wrist = rig.point(prefix)
    across = (rig.point(prefix+"Index1")-rig.point(prefix+"Pinky1")).normalized()
    long_axis = rig.point(prefix+"Middle1") - wrist
    long_axis = (long_axis-across*long_axis.dot(across)).normalized()
    normal = across.cross(long_axis)
    if normal.dot(rig.point(prefix+"Thumb1")-wrist) < 0:
        normal = -normal
    center = rig.point(prefix+"Middle1") + normal*(radius+.018) - long_axis*.005

    def radial(point):
        delta = point-center
        return delta - across*delta.dot(across)

    arcs = []
    for digit in DIGITS:
        pts = [radial(rig.point(prefix+digit+str(i))) for i in range(1,5)]
        arcs.append(math.degrees(sum(a.angle(b) for a,b in zip(pts,pts[1:]))))
    thumb = radial(rig.point(prefix+"Thumb4")).length-radius
    if min(arcs) < 165 or not -.003 <= thumb <= .025:
        raise ValueError(f"{hand} open grip: four-finger arcs {arcs}, thumb clearance {thumb:.4f} m")
    return center, min(arcs)
