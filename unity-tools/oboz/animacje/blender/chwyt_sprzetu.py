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


def supported_grip(rig,hand,goal,axis,radius,pole,reference):
    """Choose a palm angle around the shaft and an elbow on its IK circle.

    The wrist, elbow and shoulder lengths come from the current character.
    All candidates use the same fixed grip and keep both arm segments rigid.
    """
    axis=axis.normalized()
    _,along,inward=palm(rig,hand,axis,reference)
    wrist=rig.point(hand+"Hand")
    elbow=rig.point(hand+"ForeArm")
    shoulder=rig.point(hand+"Arm")
    knuckles=rig.point(hand+"HandMiddle1")-wrist
    offset=knuckles+inward*(radius+.018)-along*.005
    upper=(shoulder-elbow).length
    lower=(elbow-wrist).length
    preferred=knuckles.normalized()
    best=None
    for degree in range(-180,180,4):
        q=Quaternion(axis,math.radians(degree))
        target=goal-q@offset
        delta=target-shoulder
        d=delta.length
        if d<1e-5:
            continue
        ray=delta/d
        length=max(abs(upper-lower)+.0001,min(d,upper+lower-.0001))
        x=(upper*upper-lower*lower+length*length)/(2*length)
        elbow_center=shoulder+ray*x
        radius_elbow=math.sqrt(max(0.,upper*upper-x*x))
        ideal=target-(q@preferred)*lower-elbow_center
        bias=pole-ray*pole.dot(ray)
        tangent=ideal-ray*ideal.dot(ray)+bias*.025*rig.unit
        bend=tangent.normalized() if tangent.length>.0001 else bias.normalized()
        candidate=elbow_center+bend*radius_elbow
        fore=(shoulder+ray*length-candidate).normalized()
        error=fore.angle(q@preferred)
        score=error*error + 50000*(length-d)**2 + .12*(1.-bend.dot(bias.normalized())) + .065*(1.-math.cos(math.radians(degree)))
        if best is None or score<best[0]:
            best=(score,target,candidate,q)
    _,target,joint,q=best
    rig.turn(hand+"Arm",elbow-shoulder,joint-shoulder)
    rig.turn(hand+"ForeArm",rig.point(hand+"Hand")-rig.point(hand+"ForeArm"),target-joint)
    return (cylinder(rig,hand,axis,q@along,radius)-goal).length


def cylinder(rig,hand,across,long,radius,shaft_axis=None,wrap=None):
    axis,along,inward=palm(rig,hand,across,long)
    prefix=hand+"Hand"
    middle=rig.point(prefix+"Middle1")
    center=middle+inward*(radius+.018)-along*.005
    if shaft_axis is not None:
        axis=shaft_axis.normalized()
    # Bulky gloves place the skeletal socket deeper in the palm. Use the
    # real shaft and finger pad radius to close the fingers independently.
    if wrap is not None:
        radius=wrap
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
    if wrap is not None:
        # End the thumb against the fingers on top of the rope.
        radial=in_plane(tip-center)
        tip+=radial.normalized()*max(0.,wrap+.014-radial.length)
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
        # Keep the shaft position, allowing the wrists to roll around it.
        goal=t+offsets[hand]
        supported_grip(rig,hand,goal,-side*sign,.0192,side*sign-front*.34-up*.38,long)


def exercise_grip(rig,name,phase):
    side,up,front=rig.side,rig.up,rig.forward
    if name=="WYCISKANIE":
        bench(rig,phase)
        return
    for hand,sign in (("Left",1),("Right",-1)):
        wrist=rig.point(hand+"Hand")
        forearm=wrist-rig.point(hand+"ForeArm")
        if name=="HANTLE":
            # Use a supinated grip, with the palm length aligned to the forearm.
            fore = forearm.normalized()
            across = -side*sign
            across = (across-fore*across.dot(fore)).normalized()
            cylinder(rig,hand,across,fore,.021)
        elif name=="KETTLEBELL" and hand=="Right":
            cylinder(rig,hand,-side,forearm,.013)
        elif name=="FALE":
            across = -side*sign
            cylinder(rig,hand,across,forearm,.023)


def check_loaded_grip(rig, hand, radius, shaft_axis=None):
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

    if shaft_axis is not None:
        across=shaft_axis.normalized()

    def radial(point):
        delta = point-center
        return delta - across*delta.dot(across)

    arcs = []
    for digit in DIGITS:
        pts = [radial(rig.point(prefix+digit+str(i))) for i in range(1,5)]
        arcs.append(math.degrees(sum(a.angle(b) for a,b in zip(pts,pts[1:]))))
    thumb = radial(rig.point(prefix+"Thumb4")).length-radius
    # Short fingers cannot sweep the same angle around a fixed-diameter
    # handle. Check the reachable arc of each finger, plus thumb opposition.
    def required(digit):
        roots=[rig.point(prefix+digit+str(i)) for i in range(1,5)]
        length=sum((a-b).length for a,b in zip(roots,roots[1:]))
        return min(165.,math.degrees(length/(radius+.012))*.86)
    if any(arc<required(digit) for digit,arc in zip(DIGITS,arcs)) or not -.003 <= thumb <= .025:
        raise ValueError(f"{hand} open grip: four-finger arcs {arcs}, thumb clearance {thumb:.4f} m")
    return center, min(arcs)
