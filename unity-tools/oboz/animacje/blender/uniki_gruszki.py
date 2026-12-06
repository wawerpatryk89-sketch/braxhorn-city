"""Build two independent, grounded bag slips from the character's own LEAN and guard."""
import gzip
import math
from pathlib import Path
import struct
import sys

import numpy as np
from mathutils import Matrix

sys.path.insert(0,str(Path(__file__).resolve().parents[2]/"tarcze"))
from arena_rig import Postac, obrot_osi


def bake_slips(folder, output):
    person=Postac(str(folder))
    guard=person.lokal("IDLE",0)
    neutral=person.swiat(guard)
    def point(bones,name):
        return person.pozycja(bones,name)
    # Match BraxObozZawodnik's idle-facing calibration. Both shoulders
    # are sampled before slicing, so a torso turn cannot swap the buttons.
    idle_frames=person.akcja("PREFIGHT_IDLE")[1]
    across=np.zeros(3)
    for k in np.linspace(0,len(idle_frames)-1,48).astype(int):
        world=person.swiat(person.lokal("PREFIGHT_IDLE",k))
        delta=point(world,"RightArm")-point(world,"LeftArm")
        delta[1]=0
        across+=delta/np.linalg.norm(delta)
    across/=np.linalg.norm(across)
    up=np.array([0.,1.,0.])
    roll_axis=np.cross(up,across)
    existing=person.akcja("LEAN")
    original=[person.lokal("LEAN",i) for i in range(len(existing[1]))]
    heads=np.array([point(person.swiat(p),"Head") for p in original])
    height=point(neutral,"Head")[1]-person.stopy(neutral)
    feet={h:point(neutral,h+"Foot") for h in ("Left","Right")}
    hips=person.i("Hips")
    spine=person.i("Spine")
    indices=[i for i,n in enumerate(person.nodes) if n["name"].startswith("mixamorig")]
    nframes=31
    for side,name in ((-1,"OBOZ_UNIK_LEWY"),(1,"OBOZ_UNIK_PRAWY")):
        trace=(heads-heads[0])@across*side
        peak=int(trace.argmax())
        begin=peak
        while begin and trace[begin]>.1*trace[peak]:
            begin-=1
        end=peak
        while end+1<len(trace) and trace[end]>.1*trace[peak]:
            end+=1
        samples=[]
        reach=[]
        for i in range(nframes):
            phase=i/(nframes-1)
            weight=math.sin(math.pi*phase)**2
            # Reuse the outgoing reach on the return if the source take
            # ended in the slip. The guard is identical at both endpoints.
            start=begin if phase<=.5 or trace[end]>.2*trace[peak] else end
            k=round(start+(peak-start)*weight)
            local=[g.copy() for g in guard]
            if 0<i<nframes-1:
                for idx in indices:
                    local[idx]=np.array(Matrix(guard[idx]).lerp(Matrix(original[k][idx]),weight))
                pelvis=neutral[hips][:3,3]+(across*side*.045-up*.036)*height*weight
                parent=person.nodes[hips]["parent"]
                local[hips][:3,3]=(np.linalg.inv(person.swiat(local)[parent])@np.r_[pelvis,1.])[:3]
                for h in feet:
                    sw=person.swiat(local)
                    foot=person.i(h+"Foot")
                    knee=point(sw,h+"Leg")
                    person.ik_ramie(local,h,feet[h],knee,("UpLeg","Leg","Foot"))
                    parent=person.nodes[foot]["parent"]
                    local[foot][:3,:3]=np.linalg.inv(person.swiat(local)[parent][:3,:3])@neutral[foot][:3,:3]
                sw=person.swiat(local)
                head=point(sw,"Head")
                arm=head-point(sw,"Spine")
                offset=(head-point(neutral,"Head"))@across
                goal=side*.16*height*weight
                # Rotate the upper body about the spine, preserving the
                # pelvis, planted shoes and the original hand guard.
                theta=math.atan2(arm@across,arm@up)
                radius=math.hypot(arm@across,arm@up)
                angle=math.asin(float(np.clip((arm@across+goal-offset)/radius,-.98,.98)))-theta
                person.obroc_kosc(local,sw,spine,obrot_osi(roll_axis,angle))
            sw=person.swiat(local)
            reach.append(side*((point(sw,"Head")-point(neutral,"Head"))@across)/height)
            values=[]
            for idx in indices:
                pos,q,scale=Matrix(local[idx]).decompose()
                values.append((*pos,q.x,q.y,q.z,q.w,*scale))
            samples.append(values)
        if max(reach)<.15 or min(reach)<-.015 or max(abs(reach[0]),abs(reach[-1]))>.001:
            raise ValueError(f"{name}: wrong head path {min(reach):.3f}..{max(reach):.3f}")
        data=bytearray(struct.pack("<4sii",b"BAP1",len(indices),nframes))
        for idx in indices:
            path=person.nodes[idx]["path"].encode()
            data+=struct.pack("<i",len(path))+path
        data+=np.asarray(np.linspace(0,.60,nframes),dtype="<f4").tobytes()
        data+=np.asarray(samples,dtype="<f4").tobytes()
        (output/(name+".bytes")).write_bytes(gzip.compress(data,mtime=0))
        print(f"CAMP_BAG_SLIP {folder.name} {name} source={begin}/{peak}/{end} seconds=.60 head_travel_m={max(reach)*height:.3f}")


