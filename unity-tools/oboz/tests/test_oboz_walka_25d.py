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
        for forbidden in ('BraxObozPlan', 'BraxObozPrzyciski', 'Time.deltaTime'):
            self.assertNotIn(forbidden,engine)
        # Camp stance is now an explicit opt-in. Non-camp callers keep the
        # native fighting idle; camp callers cannot raise guard on entry alone.
        self.assertIn('bool campRest=false',engine)
        self.assertIn('guard=guard&&rig.CombatStarted',engine)
        self.assertIn('BraxObozCyklKroku.Rest',engine)
        self.assertIn('true,ZaczalCios',fight)
        self.assertIn('r.ActivateCombat();',engine)
        self.assertIn('other.ActivateCombat();',engine)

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

    def test_special_launches_only_on_last_unblocked_swing(self):
        rules = read('BraxWalka25D')
        specials = re.findall(r'new Move\("ENERGY_SPECIAL",([^;]+?)\)\)', rules)
        self.assertEqual([move.count('S(') for move in specials], [1, 7, 2])
        fight = read('BraxPojedynek3D')
        detect, apply = fight.split('void ApplyContact(', 1)
        self.assertIn('SwingIndex=swingIndex;', detect)
        self.assertIn('new ContactEvent(zone,attack,blocked,k,n)', detect)
        apply = apply.split('void Finish(', 1)[0]
        # The strike index survives a simultaneous interruption. Hit counts
        # cannot identify the final swing after a block or a miss.
        ordered = [
            'if(hit.Blocked){f.Charge(4);return;}',
            'f.Damage(hit.Attack.Damage,practice);',
            'if(f.Hp<=0f){other.Play("KO",State.Out);return;}',
            'bool special=hit.Attack==this[side].Style.Special;',
            'bool knockdown=special ? hit.SwingIndex==hit.Attack.Swings.Length-1',
            'if(knockdown)', 'other.Fly=special;', 'State.Falling', 'State.Hit'
        ]
        positions = [apply.index(step) for step in ordered]
        self.assertEqual(positions, sorted(positions))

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

    def test_v271_presentation_keys_are_monotone(self):
        code = read('BraxAnimacjeWalki')
        anchors = {
            'BRAX': {'LIGHT_PUNCH': .74578916, 'HEAVY_PUNCH': .89184555, 'COMBO': 2.70212139,
                     'GT_RearArchDrop_vs_NYXA': 2.58666665, 'GETUP': .91666666},
            'NYXA': {'LIGHT_PUNCH': .62028986, 'HEAVY_PUNCH': .90750916, 'COMBO': 2.80308484,
                     'PAIR207_NYXA_ClimbCrush': 1.42528729, 'GETUP': 2.16450208},
        }
        for fighter, expected in anchors.items():
            block = code.split(f'if(fighter=="{fighter}")',1)[1].split('}',1)[0]
            found = {}
            for clip, args in re.findall(r'case "([^"]+)": return new Timing\(([^)]+)\)',block):
                numbers = [float(a.strip().rstrip('f')) for a in args.split(',')]
                self.assertIn(len(numbers), (1,3,5))
                for seq in ([0]+numbers[1::2]+[numbers[0]], [0]+numbers[2::2]):
                    self.assertTrue(all(a<b for a,b in zip(seq,seq[1:])), (fighter,clip,seq))
                found[clip] = numbers[0]
            for clip, duration in expected.items():
                self.assertAlmostEqual(found[clip],duration)
        fight = read('BraxPojedynek3D')
        self.assertIn('Time=Timing.Sample(Elapsed,Clip.length)',fight)
        self.assertIn('b.Timing=a.Timing',fight)

    def test_two_original_3d_paths_per_pair(self):
        code = read('BraxTorChwytu')
        mapping = dict(re.findall(r'case "([^"]+)": return (\w+);',code))
        self.assertEqual(set(mapping),set(re.findall(r'new Pair\("([^"]+)"',read('BraxWalka25D'))))
        sizes = {'RearArchDrop':(195,98),'PunchSlam':(149,75),'ClinchKnee':(131,66),
                 'Armbreak':(195,195),'ClimbCrush':(125,125),'DropBack':(107,107)}
        sizes.update({
            'VEXARollFlip': (155, 155),
            'VEXASpinOver': (149, 149),
            'VEXATumbleLaunch': (158, 158),
            'KROVBackLift': (90, 90),
            'KROVBackThrow': (69, 69),
            'KROVBackSlam': (73, 73),
            'NINARollOver': (181, 181),
            'NINAClimbRoll': (141, 141),
            'NINARollToss': (135, 135),
            'DANNYKneeKick': (146, 146),
            'DANNYGroundSlaps': (220, 220),
            'DANNYFaceSlam': (158, 158),
        })
        self.assertEqual(set(mapping.values()),set(sizes))
        for take, counts in sizes.items():
            block = code.split(take+'=new BraxTorChwytu(',1)[1].split(');',1)[0]
            initial = float(block.split('f,',1)[0])
            tracks = [[float(a) for a in re.findall(r'(-?[\d.]+)f',group)]
                      for group in re.findall(r'new float\[\] \{([^}]+)\}',block)]
            self.assertEqual(tuple(map(len,tracks)),counts)
            self.assertEqual([t[0] for t in tracks],[0.,0.])
            final = initial - sum(t[-1] for t in tracks)
            self.assertEqual(final<0,take in ('RearArchDrop','ClimbCrush','DropBack','Armbreak','VEXASpinOver','VEXATumbleLaunch','KROVBackLift','KROVBackThrow','KROVBackSlam','NINAClimbRoll'))
        fight = read('BraxPojedynek3D')
        self.assertIn('a.ChangeSide(FacingRight(holder))',fight)
        self.assertIn('b.ChangeSide(FacingRight(other))',fight)
        self.assertIn('duel.FacingRight(0)',read('BraxObozWalka'))

    def test_both_finishers_end_with_throw_and_recovery(self):
        code = read('BraxPojedynek3D')
        section = code.split('void PairStep(',1)[1].split('void FollowPair(',1)[0]
        self.assertIn('a.Play("WALK_BACK",State.Free)',section)
        self.assertIn('b.Play("GETUP",State.Rising)',section)
        self.assertNotIn('GROUND_COMBO',code+read('BraxWalka25D'))
        for forbidden in ('ArenaMatch','CombatRules','CombatConfiguration','ActionClock','config.bytes','gait-layers'):
            self.assertNotIn(forbidden,read('BraxAnimacjeWalki')+read('BraxTorChwytu'))

    def test_motion_cache_checks_every_entry_before_reuse(self):
        code = read('Arena/Editor/ObozArenaImport')
        self.assertIn('Complete(gotowa, id, poses)',code)
        self.assertIn('Complete(imported, id, poses)',code)
        self.assertIn('action.clip.name != action.id',code)
        self.assertIn('expected.Count == 0 && camp.Count == 0',code)
