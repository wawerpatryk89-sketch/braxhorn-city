"""Regression contracts for the current camp. These do not start Unity."""
import hashlib
import importlib.util
from pathlib import Path
import re
import unittest
from zipfile import ZipFile

TOOLS = Path(__file__).resolve().parents[1]
ACTORS = TOOLS.parents[1] / 'unity-city/Assets/Oboz'
spec = importlib.util.spec_from_file_location('camp_motion', TOOLS/'animacje/blender/camp_motion.py')
motion = importlib.util.module_from_spec(spec)
spec.loader.exec_module(motion)


def read(name):
    return (ACTORS/(name+'.cs')).read_text(encoding='utf8')


class CampCombat(unittest.TestCase):
    def test_studio_sources_are_present_and_unchanged(self):
        with ZipFile(TOOLS/'trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip') as z:
            for source, sha in ((motion.IDLE_FILE,motion.IDLE_SHA),(motion.WALK_FILE,motion.WALK_SHA)):
                self.assertEqual(hashlib.sha256(z.read('Animacje/'+source)).hexdigest(),sha)
        self.assertAlmostEqual(motion.IDLE_RANGE[1]-motion.IDLE_RANGE[0],3.99897855)
        self.assertEqual(motion.MOTIONS['CAMP_GUARD'],'CombatIdle.fbx')

    def test_importer_and_baker_use_identical_clip_ids(self):
        code = read('Arena/Editor/ObozArenaImport')
        names = set(re.findall(r'"(CAMP_[A-Z]+)"',code))
        self.assertEqual(names,set(motion.MOTIONS))
        self.assertEqual(len(names),6)
        self.assertIn('Sha(MotionFile(',code)
        self.assertIn('bake_movements(source.parent.parent', (TOOLS/'animacje/blender/eksport_oboz.py').read_text())

    def test_single_camera_owner_and_no_arena_player_controller(self):
        site, fight = read('BraxObozArena'), read('BraxObozWalka')
        self.assertNotIn('void Update(',site)
        self.assertNotIn('IBraxInterakcja',site)
        self.assertIn('BraxObozWalka.Trwa) return;',read('BraxObozGrafika'))
        self.assertIn('Vector3 bok=-FightDepth;',fight)
        self.assertIn('i==0?90f:-90f',fight)
        for forbidden in ('ENERGY_SPECIAL','BACKFLIP','BACK_ROLL','ArenaMatch','ActionClock','MaKrokiBoczne'):
            self.assertNotIn(forbidden,fight+read('BraxObozZawodnik'))

    def test_strike_guard_and_interrupt_contract(self):
        fight=read('BraxObozWalka')
        self.assertIn('GuardSeconds = 8f;',read('BraxObozCyklKroku'))
        self.assertIn('f.GuardLeft=BraxObozCyklKroku.GuardSeconds;',fight.split('void Attack(')[1].split('void Evade(')[0])
        hit=fight.split('void ApplyContact(')[1].split('void SeparateTorso(')[0]
        self.assertLess(hit.index('attacker.GuardLeft=enemy.GuardLeft='),hit.index('if(contact.blocked)'))
        self.assertIn('enemy.Chain.Reset();enemy.BufferedStrike=null;',hit)
        self.assertIn('if(f.Hit)return default;',fight)
        self.assertIn('LimitTravel(i,true);',fight)
        self.assertIn('LimitTravel(i,f.Attack || f.Reaction || f.Evade);',fight)
        self.assertIn('BraxObozSeria.CanQueue(',fight)
        self.assertIn('SetPose(i,Stance(i),false)',fight)

    def test_camera_and_avatar_use_same_dead_zone(self):
        camera = read('../BraxGymPlayer')
        self.assertIn('bool joy=mag>=.12f;',camera)
        self.assertIn('if(ruchy!=null && !joy && !kameraTarcz)direction=Vector3.zero;',camera)
        self.assertIn('cameraTarget.x=want.x;cameraTarget.z=want.z;',camera)
        self.assertIn('float natural = rawGait[id].StrideSpeed;',read('BraxObozZawodnik'))
