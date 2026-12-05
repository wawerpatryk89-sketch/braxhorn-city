"""Cross-check the exported camp clip catalogue and runtime entry/exit contracts."""
import ast
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
ASSETS = ROOT / "unity-city/Assets"
CAMP = ASSETS / "Oboz"


class ExerciseControls(unittest.TestCase):
    def test_station_controls_resolve_to_authored_cycles(self):
        station = (CAMP / "BraxObozTrainingStation.cs").read_text()
        controls = re.findall(r'return new Seria\("([^"]+)","([^"]+)".*?,"([A-Z_]+)"\)', station)
        self.assertEqual(len(controls), 15)
        self.assertEqual(len({(left, right) for left, right, _ in controls}), 15)
        recipes = ROOT / "unity-tools/oboz/animacje/blender/serie_obozu.py"
        cycles = next(node.value for node in ast.parse(recipes.read_text()).body
                      if isinstance(node, ast.Assign) and node.targets[0].id == "CYCLES")
        keys = {key.value for key in cycles.keys}
        self.assertEqual(keys, {exercise for _, _, exercise in controls})
        self.assertEqual(len(keys), 14)
        self.assertEqual(sum(motion == "SKOK_TOR" for _, _, motion in controls), 2)
        self.assertNotIn('clips["Training"]', station)
        self.assertIn('wykonawca.Rozpocznij(this,program.ruch)', station)
        self.assertIn('st.wykonawca=ruch;st.ruchStanowiska=clip', (ASSETS / 'Editor/Oboz/BraxObozCwiczeniaBudowa.cs').read_text())

    def test_grounded_rope_approach_before_first_grip_and_clock(self):
        source = (CAMP / 'BraxObozCwiczenie.cs').read_text()
        walk = source.split('void PodejdzDoLiny(float dt)', 1)[1].split('void ChwycLineZMaty', 1)[0]
        self.assertIn('gracz.body.Move(', walk)
        self.assertIn('brax.KrokDoLiny(dystans', walk)
        self.assertIn('korekta.y = podejscie.y - DolSiatkiSkakanki()', walk)
        self.assertIn('wejscieLiny == WejscieLiny.Gotowy && !zjazd', source)
        step = source.split('void AktualizujLine(float dt)', 1)[1]
        self.assertLess(step.index('PodejdzDoLiny(dt); return;'), step.index('zegarLiny += dt'))
        self.assertLess(step.index('ChwycLineZMaty(dt); return;'), step.index('zegarLiny += dt'))

    def test_crossbar_is_checked_before_scoring(self):
        game = (CAMP / 'BraxMinigra.cs').read_text()
        hurdles = game.split('void KrokTrasy()', 1)[1].split('static Rect PrzerwijTraseRect()', 1)[0]
        self.assertIn('poprzedniKrok.x>=x && krok.x<x', hurdles)
        self.assertIn('!gracz.body.isGrounded && przeciecie.y>=szczyt', hurdles)
        self.assertIn('Mathf.Abs(przeciecie.z-2.4f)<=.45f', hurdles)
        self.assertLess(hurdles.index('&& !przeskoczonyPlotek)return'), hurdles.index('proby++;trafione++'))
        generator = (ROOT / 'unity-tools/oboz/nowe/oboz_nowe.py').read_text()
        self.assertIn('np.linspace(-3.6, 3.6, 5)', generator)
        self.assertIn('.3 + .05 * (i % 3)', generator)

    def test_exercise_sampling_and_immediate_release(self):
        game = (CAMP / 'BraxMinigra.cs').read_text()
        active = (CAMP / 'BraxObozRuchStanowiska.cs').read_text()
        station = (CAMP / 'BraxObozTrainingStation.cs').read_text()
        self.assertIn('if(druga!=drugaFaza)', game)
        self.assertIn('else czekanieNaRuch+=Time.deltaTime', game)
        self.assertIn('float faza=BraxMinigra.FazaRuchuSerii;', active)
        self.assertIn('stacja.ruchStanowiska.SampleAnimation', active)
        self.assertIn('BraxMinigra.Zakonczona+=PoZakonczeniu', station)
        self.assertIn('BraxMinigra.Zakonczona-=PoZakonczeniu', station)
        self.assertIn('if(brax)brax.NaStanowisku=false', active)
