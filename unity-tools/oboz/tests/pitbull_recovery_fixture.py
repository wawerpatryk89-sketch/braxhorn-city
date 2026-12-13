"""Measure real recovery meshes and seams; requires private generated assets.

This is an independent NumPy skin evaluation, not a Unity/play-mode test.
The original 43 source clips and native geometry are compared byte for byte
with the pre-recovery export before the corrected copy is staged.
"""
import argparse
import hashlib
import json
from pathlib import Path
import sys

import numpy as np

TOOLS=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(TOOLS/'tarcze'))
from arena_rig import Postac


def sha(file):return hashlib.sha256(file.read_bytes()).hexdigest()


def measure(source,camp,previous):
    p=Postac(str(source/'PITBULL'));donor=Postac(str(source/'BRAX'))
    p.akcja('CAMP_GUARD',camp/'PITBULL/CAMP_GUARD.bytes')
    report=json.loads((source/'PITBULL/source.json').read_text())
    manifest=json.loads((TOOLS/'pitbull_source.json').read_text())
    model_digest=sha(source/'PITBULL/model.bytes')
    assert sha(previous/'model.bytes')==model_digest,'Recovery changed the native model'
    for action in manifest['actions']:
        name='actions/'+action['id']+'.bytes'
        assert sha(previous/name)==sha(source/'PITBULL'/name),'Recovery changed a source T performance: '+name
    clips=['RECOVERY_FALL','RECOVERY_LAND','RECOVERY_DOWN','RECOVERY_GETUP']
    names=[r['name'].removeprefix('mixamorig') for r in p.nodes if r['name'].startswith('mixamorig')]
    assert len(names)==65
    geometry={};ends={}
    for clip in clips:
        pin=report['recovery_ground'][clip];original=pin['source'];ts=p.akcja(clip)[1]
        actual=[];expected=[]
        for f,time in enumerate(ts):
            world=p.swiat(p.lokal(clip,f));actual.append(float(p.skin(world)[:,1].min()))
            frame=0 if pin['mode']=='hold' else f
            sw=donor.swiat(donor.lokal(original,frame));height=float(donor.skin(sw)[:,1].min())
            transition=pin.get('transition')
            if transition:
                alpha=float(np.clip((time-ts[-1]+transition['seconds'])/transition['seconds'],0.,1.))
                weight=alpha*alpha*(3.-2.*alpha)
                sw=donor.swiat(donor.lokal(transition['source'],0))
                height=height*(1.-weight)+float(donor.skin(sw)[:,1].min())*weight
            expected.append(pin['native_standing_floor_m']+
                            max(0.,height-pin['reference_standing_floor_m'])*pin['leg_length_ratio'])
        error=float(np.max(np.abs(np.array(actual)-expected)))
        assert error<.00001,(clip,error)
        assert min(actual)>=pin['native_standing_floor_m']-.00001,(clip,'floor penetration')
        geometry[clip]={'frames':len(ts),'duration':float(ts[-1]),'floor_error_max_m':error,
            'standing_floor_relative_min_m':min(actual)-pin['native_standing_floor_m'],
            'standing_floor_relative_max_m':max(actual)-pin['native_standing_floor_m'],
            'source':original,'mode':pin['mode'],'transition':transition}
        for frame in (0,len(ts)-1):
            world=p.swiat(p.lokal(clip,frame))
            ends[(clip,'first' if frame==0 else 'last')]=np.array([p.pozycja(world,b) for b in names])
    for first,second in zip(clips,clips[1:]):
        error=float(np.max(np.linalg.norm(ends[(first,'last')]-ends[(second,'first')],axis=1)))
        assert error<.0001,(first,second,error)
        geometry[first+'→'+second]={'joint_position_max_difference_m':error,'joint_count':len(names)}
    hip,head,left,right=[names.index(n) for n in ('Hips','Head','LeftArm','RightArm')]
    a,b=ends[('RECOVERY_DOWN','last')],ends[('RECOVERY_GETUP','first')]
    va=a[head]-a[hip];vb=b[head]-b[hip]
    angle=float(np.degrees(np.arccos(np.clip(np.dot(va,vb)/(np.linalg.norm(va)*np.linalg.norm(vb)),-1,1))))
    assert angle<.001,angle
    geometry['DOWN→GETUP']={'torso_axis_angle_degrees':angle,
        'hip_planar_difference_m':float(np.linalg.norm((a[hip]-b[hip])[[0,2]])),
        'max_joint_reposition_m':float(np.max(np.linalg.norm(a-b,axis=1))),
        'joint_count':65,'root_yaw_applied_degrees':0}
    a=ends[('RECOVERY_GETUP','last')];world=p.swiat(p.lokal('CAMP_GUARD',0))
    b=np.array([p.pozycja(world,k) for k in names])
    def forward(value):
        side=(value[right]-value[left])*[1,0,1];direction=np.cross(side,[0,1,0])
        return direction/np.linalg.norm(direction)
    angle=float(np.degrees(np.arccos(np.clip(np.dot(forward(a),forward(b)),-1,1))))
    assert angle<30,angle
    assert (a[head]-a[hip])[1]>.5,'Recovery did not end upright'
    geometry['GETUP→CAMP_GUARD']={'facing_angle_degrees':angle,
        'head_relative_hip_difference_m':float(np.linalg.norm((a[head]-a[hip])-(b[head]-b[hip]))),
        'max_joint_reposition_m':float(np.max(np.linalg.norm(a-b,axis=1))),
        'joint_count':65,'ends_upright':True,'root_yaw_applied_degrees':0,
        'note':'Upright stance change, not an identical-pose seam; runtime blends the stance.'}
    info=json.loads((source/'PITBULL/fighter.json').read_text())
    assert len(info['actions'])==47
    assert sum(a['id'].startswith('RECOVERY_') for a in info['actions'])==4
    return {'schema':1,'id':'PITBULL','model_sha256':model_digest,'model_unchanged':True,
        'original_T_performances':43,'original_performances_unchanged':True,
        'explicit_recovery_clips':4,'native_entries':47,'checks':geometry,
        'source_manifest_sha256':sha(TOOLS/'pitbull_source.json'),
        'exporter_sha256':sha(TOOLS/'pitbull_export_bpy.py'),
        'unity_sampled':False,'phone_verified':False}


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',type=Path,required=True)
    parser.add_argument('--camp',type=Path,required=True)
    parser.add_argument('--previous',type=Path,required=True)
    parser.add_argument('--out',type=Path,required=True)
    args=parser.parse_args()
    result=measure(args.source,args.camp,args.previous)
    args.out.write_text(json.dumps(result,indent=2)+'\n')
    print(json.dumps(result))
