"""Fast binding and source-integrity checks; no Unity or visual claim."""
import ast
import gzip
import importlib.util
import math
from pathlib import Path
import re
import struct
from tempfile import TemporaryDirectory
import unittest

TOOLS=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('global_camp_motion',TOOLS/'animacje/blender/camp_motion.py')
motion=importlib.util.module_from_spec(spec)
spec.loader.exec_module(motion)


def pose_file(path,paths,angles=(0.,.2,0.),times=(0.,.5,1.)):
    data=bytearray(struct.pack('<4sii',b'BAP1',len(paths),len(angles)))
    for name in paths:
        raw=name.encode();data+=struct.pack('<i',len(raw))+raw
    data+=struct.pack('<'+str(len(times))+'f',*times)
    for angle in angles:
        for _ in paths:
            data+=struct.pack('<10f',0,1,0,0,0,math.sin(angle/2),math.cos(angle/2),1,1,1)
    path.write_bytes(gzip.compress(data,mtime=0))


class GlobalCampMotion(unittest.TestCase):
    def test_body_animation_and_real_target_paths_are_required(self):
        paths=['rig/mixamorigHips','rig/mixamorigHips/mixamorigSpine']
        rows=[{'path':p} for p in paths]
        with TemporaryDirectory() as folder:
            p=Path(folder)/'motion.bytes'
            pose_file(p,paths)
            result=motion.inspect_clip(p,rows)
            self.assertEqual(result['frames'],3)
            self.assertGreater(result['body_arc_degrees'],10.)
            self.assertEqual(result['duration'],1.)
            with self.assertRaisesRegex(ValueError,'target'):
                motion.inspect_clip(p,rows[:1])

    def test_static_idle_cannot_pass_as_rest_animation(self):
        with TemporaryDirectory() as folder:
            p=Path(folder)/'idle.bytes';names=['rig/mixamorigHips']
            pose_file(p,names,(0.,0.,0.))
            with self.assertRaisesRegex(ValueError,'Static body'):
                motion.inspect_clip(p,[{'path':names[0]}])

    def test_finger_only_motion_cannot_hide_a_rigid_body(self):
        with TemporaryDirectory() as folder:
            p=Path(folder)/'idle.bytes';names=['rig/mixamorigLeftHandIndex1']
            pose_file(p,names)
            with self.assertRaisesRegex(ValueError,'Static body'):
                motion.inspect_clip(p,[{'path':names[0]}])

    def test_broken_streams_are_rejected_before_import(self):
        with TemporaryDirectory() as folder:
            p=Path(folder)/'motion.bytes'
            for names,times in [(['same','same'],(0.,.5,1.)),(['bone'],(0.,.5,.5)),(['bone'],(0.,math.nan,1.))]:
                with self.subTest(names=names,times=times):
                    pose_file(p,names,times=times)
                    with self.assertRaises(ValueError):motion.read_bap(p)
            pose_file(p,['bone']);raw=gzip.decompress(p.read_bytes());p.write_bytes(gzip.compress(raw[:-1]))
            with self.assertRaises(ValueError):motion.read_bap(p)

    def test_native_root_reset_is_preserved(self):
        # Empty paths are Unity's actual root binding, not a missing bone.
        # Native attacks must restore a rig after a preceding motion.
        with TemporaryDirectory() as folder:
            p=Path(folder)/'native.bytes'
            paths=['','Armature','Armature/mixamorigHips']
            pose_file(p,paths)
            actual,times,poses=motion.read_bap(p)
            self.assertEqual(actual,paths)
            self.assertEqual(len(poses),len(times))
            self.assertGreater(motion.inspect_clip(p,[{'path':n} for n in paths])['body_arc_degrees'],10.)

    def test_every_actual_station_cycle_is_in_each_character_contract(self):
        tree=ast.parse((TOOLS/'animacje/blender/serie_obozu.py').read_text())
        cycles=next(n.value for n in tree.body if isinstance(n,ast.Assign) and any(isinstance(t,ast.Name) and t.id=='CYCLES' for t in n.targets))
        expected={ast.literal_eval(k) for k in cycles.keys}|{'DRAZEK','LINA','SKAKANKA','START_BIEGU','UNIK_LEWY','UNIK_PRAWY'}
        self.assertEqual(set(motion.EXERCISES),expected)
        cs=(TOOLS.parents[1]/'unity-city/Assets/Oboz/Arena/Runtime/FighterDefinition.cs').read_text()
        required=set(re.findall(r'"OBOZ_([A-Z_]+)"',cs))
        self.assertEqual(required,expected|{n.removeprefix('OBOZ_') for n in motion.PAD_MOTIONS})
        importer=(TOOLS.parents[1]/'unity-city/Assets/Oboz/Arena/Editor/ObozArenaImport.cs').read_text()
        self.assertIn('CampClips.Concat(CampMotionContract.Exercises)',importer)
        self.assertNotIn('BraxObozRuchLigi.',importer)
        runtime=(TOOLS.parents[1]/'unity-city/Assets/Oboz/BraxObozRuchLigi.cs').read_text()
        self.assertIn('Cwiczenia = CampMotionContract.Exercises',runtime)
        import json
        arena=TOOLS.parents[1]/'unity-city/Assets/Oboz/Arena'
        editor=json.loads((arena/'Editor/Oboz.Arena.Editor.asmdef').read_text())
        shared=json.loads((arena/'Runtime/Oboz.Arena.Runtime.asmdef').read_text())
        self.assertIn(shared['name'],editor['references'])
        self.assertTrue(shared['autoReferenced'])
        self.assertIn('AnimationUtility.GetCurveBindings(motion)',importer)

    def test_nonparticipant_boss_never_receives_camp_motions(self):
        actors=motion.participants()
        self.assertNotIn('BOSS',actors)
        self.assertEqual(len(actors),len(set(actors)))
        self.assertIn('BRAX',actors);self.assertIn('NYXA',actors)


if __name__=='__main__':unittest.main()
