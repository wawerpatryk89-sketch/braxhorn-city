"""Retarget pinned T performances to a specific native Liga rig.

No Brax combat take or replacement character is used. Camp drills are a
separate later batch. Recovery uses an explicit compatible Arena sequence;
all original T performances remain available under their source role IDs.
"""
import gzip
import hashlib
import json
from pathlib import Path
import struct
import sys

import bpy
import numpy as np
from mathutils import Matrix,Vector,Quaternion

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE));sys.path.insert(0,str(HERE/'animacje/blender'))
from native_fbx_model import export_model,sha
import camp_motion as motion
sys.path.insert(0,str(HERE/'tarcze'))
from arena_rig import Postac,m4
from pitbull_fighter import profile


def save(path,value):path.write_text(json.dumps(value,ensure_ascii=False,separators=(',',':'),allow_nan=False)+'\n')
def packed(paths,times,poses):
    result=bytearray(struct.pack('<4sii',b'BAP1',len(paths),len(times)))
    for path in paths:
        raw=path.encode();result+=struct.pack('<i',len(raw))+raw
    result+=struct.pack(f'<{len(times)}f',*times)
    for frame in poses:
        for value in frame:result+=struct.pack('<10f',*value)
    return gzip.compress(result,mtime=0)


def positions(rows,paths,poses):
    lookup={r['path']:i for i,r in enumerate(rows)}
    base=[Matrix([r['matrix'][i::4] for i in range(4)]) for r in rows]
    probes=('Hips','Head','LeftHandMiddle1','RightHandMiddle1','LeftToeBase','RightToeBase',
            'LeftForeArm','RightForeArm','LeftLeg','RightLeg')
    indices=[next(i for i,r in enumerate(rows) if r['name']=='mixamorig'+b) for b in probes]
    frames=[]
    for frame in poses:
        local=list(base)
        for path,v in zip(paths,frame):
            local[lookup[path]]=Matrix.LocRotScale(Vector(v[:3]),Quaternion((v[6],*v[3:6])),Vector(v[7:]))
        world=[]
        for i,row in enumerate(rows):world.append(world[row['parent']]@local[i] if row['parent']>=0 else local[i])
        frames.append([list(world[i].translation) for i in indices])
    return probes,frames


class Floor:
    """Evaluate the real weighted mesh, including all source skin influences."""
    def __init__(self,person):
        self.parts=[]
        for mesh in person.model['meshes']:
            if not mesh['bones']:continue
            a=mesh['attributes'];points=np.array(a['position']['array']).reshape(-1,3)
            points=np.c_[points,np.ones(len(points))]@m4(mesh['bindMatrix']).T
            ids=np.concatenate([np.array(a[k]['array']).reshape(-1,4) for k in ('skinIndex','skinIndex2')],1).astype(int)
            weights=np.concatenate([np.array(a[k]['array']).reshape(-1,4) for k in ('skinWeight','skinWeight2')],1)
            weights/=np.maximum(weights.sum(axis=1,keepdims=True),1e-9)
            self.parts.append((points,ids,weights,mesh['bones'],[m4(v) for v in mesh['inverses']]))
    def minimum(self,world):
        low=float('inf')
        for points,ids,weights,bones,inverses in self.parts:
            rows=np.stack([(world[b]@inverse)[1] for b,inverse in zip(bones,inverses)])
            y=np.sum(weights*np.einsum('vkj,vj->vk',rows[ids],points),axis=1)
            low=min(low,float(np.min(y)))
        return low


def transition_weight(time,duration,seconds):
    value=max(0.,min(1.,(time-duration+seconds)/seconds))
    return value*value*(3.-2.*value)


def blend_pose(pose,destination,weight):
    result=[]
    for value,target in zip(pose,destination):
        q=Quaternion((value[6],*value[3:6])).slerp(Quaternion((target[6],*target[3:6])),weight)
        result.append(tuple(np.array(value[:3])*(1.-weight)+np.array(target[:3])*weight)+
                      (q.x,q.y,q.z,q.w)+tuple(np.array(value[7:])*(1.-weight)+np.array(target[7:])*weight))
    return result


def recovery_contact(output,source,paths,times,poses,item):
    clip=item['id'];source_clip=item['source']
    target=Postac(str(output));donor=Postac(str(source))
    target_floor=Floor(target);source_floor=Floor(donor)
    baseline=target_floor.minimum(target.swiat(target.lokal('CombatIdle',0)))
    source_baseline=source_floor.minimum(donor.swiat(donor.lokal('IDLE',0)))
    rest=target.swiat(target.lokal());donor_rest=donor.swiat(donor.lokal())
    def leg(r,w):return sum(np.linalg.norm(r.pozycja(w,'Left'+a)-r.pozycja(w,'Left'+b)) for a,b in [('UpLeg','Leg'),('Leg','Foot')])
    ratio=leg(target,rest)/leg(donor,donor_rest)
    hip=target.i('Hips');parent=target.nodes[hip]['parent'];binding=paths.index(target.nodes[hip]['path'])
    expected=[]
    for frame,pose in enumerate(poses):
        world=target.swiat(target.lokal(clip,frame));delta=np.zeros(3)
        # The host owns the fighter's travel through the ring. Keep the source
        # vertical flight and every joint rotation; remove only planar drift
        # that otherwise resets separately at each authored recovery phase.
        delta[[0,2]]=rest[hip][[0,2],3]-world[hip][[0,2],3]
        source_frame=0 if item.get('mode')=='hold' else frame
        source_y=source_floor.minimum(donor.swiat(donor.lokal(source_clip,source_frame)))
        transition=item.get('transition')
        if transition:
            weight=transition_weight(times[frame],times[-1],transition['seconds'])
            final_y=source_floor.minimum(donor.swiat(donor.lokal(transition['source'],0)))
            source_y=source_y*(1.-weight)+final_y*weight
        # Preserve real airborne frames, but never carry a donor glove or toe
        # below the recipient's standing floor into the new skeleton.
        wanted=baseline+max(0.,source_y-source_baseline)*ratio
        delta[1]=wanted-target_floor.minimum(world)
        local=np.linalg.inv(world[parent][:3,:3])@delta
        v=list(pose[binding]);v[:3]=np.array(v[:3])+local;pose[binding]=tuple(v)
        expected.append(wanted)
    return {'source':source_clip,'mode':item.get('mode','take'),'transition':item.get('transition'),
            'planar_travel':'host-controlled','source_skin_floor_preserved':True,
            'native_standing_floor_m':baseline,'reference_standing_floor_m':source_baseline,
            'negative_source_floor_clamped':True,
            'leg_length_ratio':ratio,'expected_floor_min_m':min(expected),'expected_floor_max_m':max(expected)}


def export(file,motions,output,arena,actor="PITBULL"):
    source_spec = profile(actor)
    rows,geometry=export_model(file,output,source_spec)
    (output/'actions').mkdir(exist_ok=True)
    entries=[];contacts={}
    def write(name,paths,times,poses,origin):
        target=output/'actions'/(name+'.bytes');target.write_bytes(packed(paths,times,poses))
        entries.append({'id':name,'file':'actions/'+name+'.bytes','duration':float(times[-1]),
                        'frames':len(times),'sha256':sha(target),'source':origin})
        return target
    for source in source_spec['actions']:
        name=source['id'];path=motions/(name+'.fbx')
        if sha(path)!=source['sha256']:raise ValueError('Wrong T performance '+name)
        take=motion.samples(path,name)
        target=output/'actions'/(name+'.bytes')
        target.write_bytes(motion.retarget(rows,take,name,exercise=True))
        paths,times,poses=motion.read_bap(target)
        # The combat sampler multiplies Stage yaw every sample. A native clip
        # must explicitly restore that root before the shared +X -> +Z turn.
        if '' not in paths:
            paths.insert(0,'');poses=[[tuple((0,0,0,0,0,0,1,1,1,1)),*f] for f in poses]
        write(name,paths,times,poses,source)
        probes,frames=positions(rows,paths,poses)
        contacts[name]={'probes':probes,'times':list(times),'positions':frames}
        print(actor+'_OWN_MOTION',name,len(times),round(times[-1],4),flush=True)
    recovery=source_spec['recovery_source'];source=arena/recovery['fighter']
    if sha(source/'fighter.json')!=recovery['fighter_manifest_sha256']:
        raise ValueError('Wrong Arena recovery manifest')
    model_raw=gzip.decompress((source/'model.bytes').read_bytes())
    prefix=b'{"schema":1,"who":"BRAX","nodes":[{"id":"';start=len(prefix)
    if not model_raw.startswith(prefix) or hashlib.sha256(model_raw[:start]+model_raw[start+36:]).hexdigest()!=recovery['model_canonical_sha256']:
        raise ValueError('Wrong native recovery skeleton')
    source_rows=json.loads(model_raw)['nodes']
    recovery_ground={};recovery_poses={}
    for item in recovery['actions']:
        original=source/item['file']
        if sha(original)!=item['sha256']:raise ValueError('Changed source recovery '+item['source'])
        name=item['id'];target=output/'actions'/(name+'.bytes')
        target.write_bytes(motion.retarget(rows,motion.bap_take(source_rows,original),name,exercise=True))
        paths,times,poses=motion.read_bap(target)
        if '' not in paths:
            paths.insert(0,'');poses=[[tuple((0,0,0,0,0,0,1,1,1,1)),*f] for f in poses]
        if item.get('mode')=='hold':
            times=(0.,item['duration']);poses=[list(poses[0]),list(poses[0])]
        recovery_poses[name]=(paths,times,poses)
    for item in recovery['actions']:
        name=item['id'];paths,times,poses=recovery_poses[name]
        transition=item.get('transition')
        if transition:
            next_paths,_,next_poses=recovery_poses[transition['target_id']]
            if paths!=next_paths:raise ValueError('Incompatible recovery bindings')
            # The source landing and get-up have different leg poses. Join the
            # actual poses explicitly, then hold the exact first get-up pose.
            # This changes no original T take and adds no hidden root turn.
            poses=[blend_pose(pose,next_poses[0],transition_weight(t,times[-1],transition['seconds']))
                   for t,pose in zip(times,poses)]
        # Save the root reset before independent weighted-mesh floor sampling.
        target=output/'actions'/(name+'.bytes')
        target.write_bytes(packed(paths,times,poses))
        recovery_ground[name]=recovery_contact(output,source,paths,times,poses,item)
        write(name,paths,times,poses,dict(item,source_fighter='BRAX',retargeted_to=source_spec['source_id']))
        probes,frames=positions(rows,paths,poses)
        contacts[name]={'probes':probes,'times':list(times),'positions':frames}
        print(actor+'_RECOVERY',name,'source',item['source'],len(times),round(times[-1],4),flush=True)
    aliases={'IDLE':'CombatIdle','BLOCK':'Block','BLOCK_LOW':'BlockAlt','RUN':'Run',
             'WALK_FORWARD':'FootworkAlt','WALK_BACK':'StepBack','LEAN':'Dodge','APPROACH':'FootworkAlt',
             'LIGHT_PUNCH':'Jab','AUTO_JOY':'Victory','AUTO_ANGER':'Taunt','AUTO_TAUNT':'Taunt',
             'WIN_ROUND':'Victory','WIN_MATCH':'Victory','LOSE_MATCH':'Defeat','FALL':'RECOVERY_FALL',
             'LAND':'RECOVERY_LAND','DOWN':'RECOVERY_DOWN','GETUP':'RECOVERY_GETUP','KO':'RECOVERY_FALL','KO_HOLD':'RECOVERY_DOWN',
             'FLY':'RECOVERY_FALL','FLY_LAND':'RECOVERY_LAND','FLY_DOWN':'RECOVERY_DOWN',
             'COMBO':'Combo','ENERGY_SPECIAL':'SuperCombo'}
    save(output/'fighter.json',{'id':actor,'base':source_spec['source_id'],'displayName':actor,'npc':False,'complete':True,
        'actions':entries,'aliases':aliases,'headReactions':['HitHead','HitHeadAlt','HitHeavy','ComboFinisherRecoil'],
        'bodyReactions':['HitBody','HeavyHitRecoil']})
    save(output/'contacts.json',contacts)
    report=dict(geometry,schema=1,id=actor,source_archive_sha256=source_spec['archive_sha256'],
                source_model_sha256=source_spec['model_sha256'],manifest_sha256=sha(HERE/'pitbull_source.json'),
                t_models_sha256=sha(HERE/'league_t_models.json'),exporter_sha256=sha(__file__),model_exporter_sha256=sha(HERE/'native_fbx_model.py'),
                retarget_sha256=sha(HERE/'animacje/blender/camp_motion.py'),blender=bpy.app.version_string,
                source_motion_count=len(source_spec['actions']),actions=len(entries),
                recovery_source_fighter=recovery['fighter'],recovery_actions=len(recovery['actions']),
                recovery_ground=recovery_ground,
                unity_sampled=False,phone_verified=False)
    report['files']={p.relative_to(output).as_posix():sha(p) for p in sorted(output.rglob('*')) if p.is_file()}
    save(output/'source.json',report)
    print(actor+'_NATIVE_EXPORT '+json.dumps({k:v for k,v in report.items() if k!='files'}),flush=True)


if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    if len(args) not in (4, 5):
        raise ValueError('Expected FBX, motions, output, Arena and optional athlete ID')
    export(*(Path(a).resolve() for a in args[:4]), actor=args[4] if len(args)==5 else 'PITBULL')
