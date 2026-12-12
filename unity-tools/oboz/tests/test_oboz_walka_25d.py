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
        self.assertEqual(names,{"CAMP_REST","CAMP_WALK","CAMP_RUN","CAMP_GUARD"})
        self.assertIn('Sha(MotionFile(',code)
        self.assertIn('bake_movements(source.parent.parent', (TOOLS/'animacje/blender/eksport_oboz.py').read_text())

    def test_single_camera_owner_and_no_arena_player_controller(self):
        site, fight = read('BraxObozArena'), read('BraxObozWalka')
        self.assertNotIn('void Update(',site)
        self.assertNotIn('IBraxInterakcja',site)
        self.assertIn('BraxObozWalka.Trwa) return;',read('BraxObozGrafika'))
        self.assertIn('Vector3 bok=-FightDepth;',fight)
        self.assertIn('i==0?90f:-90f',fight)
        engine=read("BraxPojedynek3D")+read("BraxWalka25D")
        for forbidden in ('ArenaMatch','ActionClock','CombatRules','MaKrokiBoczne','CombatConfiguration','gait-layers','config.bytes'):
            self.assertNotIn(forbidden,fight+engine+read('BraxObozZawodnik'))
        for forbidden in ('CAMP_', 'BraxObozCyklKroku', 'BraxObozPlan', 'BraxObozPrzyciski', 'Time.deltaTime'):
            self.assertNotIn(forbidden,engine)

    def test_distinct_styles_six_primary_and_paired_finishers(self):
        code=read('BraxWalka25D')
        for name,extra,throws in [
            ("Brax",["DOUBLE_PUNCH","UPPERCUT"],["GT_PunchSlam_vs_NYXA","GT_ClinchKnee_vs_NYXA","GT_RearArchDrop_vs_NYXA"]),
            ("Nyxa",["ELBOW","CLINCH_KNEE"],["PAIR210_NYXA_DropBack","PAIR207_NYXA_Armbreak","PAIR207_NYXA_ClimbCrush"])
        ]:
            section=code.split('readonly Style '+name+'=',1)[1].split(';',1)[0]
            self.assertEqual(re.findall(r'new Move\("([A-Z_]+)"',section)[:7],
                             ["LIGHT_PUNCH","HEAVY_PUNCH","LIGHT_KICK","HEAVY_KICK"]+extra+["COMBO"])
            self.assertEqual(re.findall(r'new Pair\("([^"]+)"',section),throws)

    def test_strike_guard_and_interrupt_contract(self):
        fight=read('BraxPojedynek3D')
        rules=read('BraxWalka25D')
        self.assertIn('GuardSeconds = 8f;',read('BraxObozCyklKroku'))
        self.assertIn('Attack=Queued=null',rules)
        self.assertIn('remaining>.18f',rules)
        self.assertIn('spent|=1<<n',rules)
        self.assertIn('Hits==Attack.Swings.Length',rules)
        self.assertIn('if(!f.Register(n,blocked))continue;',fight)
        self.assertIn('if(!touch||Gap>',fight)
        self.assertIn('if(finisher&&TryPair(side,2))',fight)
        self.assertIn('r.Play("GETUP",State.Rising)',fight)
        self.assertIn('r.SetClip("IDLE")',fight)
        self.assertIn('ToForward*Model.localRotation',fight)
        for token in ("ContactTime","PoseRate","Recovering","f.Hit)return","GuardSeconds","BraxObozSeria"):
            self.assertNotIn(token,fight)
        self.assertFalse((ACTORS/"BraxObozSeria.cs").exists())

    def test_camera_and_avatar_use_same_dead_zone(self):
        camera = read('../BraxGymPlayer')
        self.assertIn('bool joy=mag>=.12f;',camera)
        self.assertIn('if(ruchy!=null && !joy && !kameraTarcz)direction=Vector3.zero;',camera)
        self.assertIn('cameraTarget.x=want.x;cameraTarget.z=want.z;',camera)
        self.assertIn('float natural = rawGait[id].StrideSpeed;',read('BraxObozZawodnik'))

    def test_old_backup_restores_animation_without_2d_rules(self):
        from io import BytesIO
        import tarfile
        from tempfile import TemporaryDirectory
        module = importlib.util.spec_from_file_location("fighters", TOOLS/"arena_fighters.py")
        fighters = importlib.util.module_from_spec(module)
        module.loader.exec_module(fighters)
        with TemporaryDirectory() as temp:
            path = Path(temp)/"archive.tar.gz"
            stage = Path(temp)/"staging"
            with tarfile.open(path,"w:gz") as archive:
                for name in ("BRAX/actions/IDLE.bytes", "BRAX/config.bytes", "NYXA/gait-layers.json",
                             "NYXA/actions/COMBO.bytes", "NYXA/fighter.json", "OTHER/actions/IDLE.bytes"):
                    item = tarfile.TarInfo("SourceData/"+name)
                    item.size = 1
                    archive.addfile(item,BytesIO(b"x"))
            fighters.extract(path,stage,"SourceData/")
            self.assertEqual({p.relative_to(stage).as_posix() for p in stage.rglob("*") if p.is_file()},
                             {"BRAX/actions/IDLE.bytes","NYXA/actions/COMBO.bytes","NYXA/fighter.json"})

    def test_guards_outside_a_bout_use_only_actual_contacts(self):
        nyxa = read("BraxObozNyxa")
        self.assertIn("BraxWalka25D.Nyxa.Attacks",nyxa)
        self.assertIn("kosciBraxa.Touches(odBraxa,brax.CzasCiosu,kosciNyxy,K)",nyxa)
        self.assertIn("kosciNyxy.Touches(odNyxy,campTime,kosciBraxa,K)",nyxa)
        self.assertIn("guardLeft > 0f ? Guard : Rest",nyxa)
        self.assertIn("Garda || WPostawie",read("BraxObozZawodnik"))
        self.assertNotIn("CAMP_GUARD",read("BraxPojedynek3D"))

    def test_modifiers_processed_before_attacks(self):
        buttons = read('BraxObozPrzyciski')
        attack = buttons.index("if(pressed[b])Nacisniety(b)")
        for held in ("Chwyt","Lewo","Prawo"):
            self.assertLess(buttons.index(f"if(pressed[{held}])Nacisniety({held})"),attack)
        self.assertIn("NiskiBlok",buttons)
        self.assertIn("guardStart-t.position.y",buttons)
        self.assertIn("if (nowyRing != ring) Puszczone()",buttons)
        self.assertIn("duel.Press(0,button,forward,guard,grab)",read("BraxObozWalka"))
