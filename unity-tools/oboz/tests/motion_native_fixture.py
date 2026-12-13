"""Verify real locomotion on explicitly supplied native models, outside Unity.

blender --background --factory-startup --disable-autoexec --python-exit-code 1 \
  --python <this file> -- <SourceData> <verified-city-motion.zip> <CampMotion> BOKSER

This focused check does not claim that all camp participants or exercises have
passed. The complete pipeline separately requires every actor and all24 clips.
"""
import gzip
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory

HERE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE/'animacje/blender'))
sys.path.insert(0,str(HERE/'animacje'))
sys.path.insert(0,str(HERE/'tarcze'))
import camp_motion as motion
from arena_rig import Postac
from audyt_chodu import load_motions,measure,measure_stance


def run(models,package,output,actors):
    assert actors and set(actors).issubset(motion.participants()), 'Only actual participants may be checked'
    rows={actor:json.loads(gzip.decompress((models/actor/'model.bytes').read_bytes()))['nodes'] for actor in actors}
    report={actor:{} for actor in actors}
    with TemporaryDirectory(prefix='oboz-real-motion-') as temp:
        source=Path(temp)
        motion.sources(source,package)
        for clip,file in motion.MOTIONS.items():
            take=motion.samples(source/file,clip)
            for actor in actors:
                dest=output/actor/(clip+'.bytes')
                dest.parent.mkdir(parents=True,exist_ok=True)
                dest.write_bytes(motion.retarget(rows[actor],take,clip))
                report[actor][clip]=motion.inspect_clip(dest,rows[actor])
    for actor in actors:
        person=Postac(str(models/actor))
        load_motions(person)
        for clip in ('CAMP_REST','CAMP_GUARD'):
            duration,travel,lift=measure_stance(person,clip)
            report[actor][clip].update(foot_travel_m=float(travel),left_lift_m=float(lift[0]),right_lift_m=float(lift[1]))
        for clip in ('CAMP_WALK','CAMP_RUN'):
            n,drift,seam,angle,speed,axes,legacy,corrected=measure(person,clip)
            report[actor][clip].update(stride_mps=float(speed),seam_m=float(seam),toe_heading_degrees=float(angle),
                calibrated_stance_error_degrees=float(corrected),left_stance_degrees=float(axes[0]),right_stance_degrees=float(axes[1]))
    result={'schema':1,'source_idle_sha256':motion.IDLE_SHA,'source_idle_range':motion.IDLE_RANGE,
            'checked_characters':report,'only_locomotion':True,'unity_sampled':False,'phone_verified':False}
    path=output/('locomotion-'+'-'.join(actors)+'.json')
    path.write_text(json.dumps(result,indent=2)+'\n')
    print('NATIVE_CAMP_LOCOMOTION '+json.dumps(result))


if __name__=='__main__':
    args=sys.argv[sys.argv.index('--')+1:]
    run(*(Path(p).resolve() for p in args[:3]),args[3:])
