"""Rope #57: static contracts and independent numeric timing model, not Unity render."""
import re
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]
S=(ROOT/"unity-city/Assets/Oboz/BraxObozCwiczenie.cs").read_text("utf-8")
class RopeHands(unittest.TestCase):
    def test_alternating_clicks(self):
        self.assertIn("lewaReka != NastepnaLewa", S)
        self.assertIn("zleconeFazyLiny % 2 == 0", S)
        self.assertIn("zleconeFazyLiny - fazyLiny < MaksKolejkaLiny", S)
        self.assertIn("klip.length * .5f : klip.length", S)
        self.assertIn('"LEWA ↑"', S)
        self.assertIn('"PRAWA ↑"', S)
    def test_top_slide_and_three_ground_returns(self):
        self.assertIn("NajwyzszaDlon() >= limitLiny", S)
        self.assertIn("RozpocznijZjazdLiny(false)", S)
        self.assertIn("const int SerieLiny = 3", S)
        slide=S.split("void ZjazdLiny(float dt)",1)[1].split("void AktualizujLine",1)[0]
        self.assertLess(slide.index("if (wysZjazduLiny > .001f"),slide.index("powtorzenia++;"))
        self.assertLess(slide.index("if (anulujLine)"),slide.index("powtorzenia++;"))
        self.assertIn("if (powtorzenia >= SerieLiny)",slide)
        self.assertIn("fazyLiny = zleconeFazyLiny = cykleLiny = 0",slide)
        self.assertIn("zegarLiny += dt",S)
        self.assertIn("PozaChwytuLiny(Mathf.SmoothStep",slide)
        self.assertIn("Quaternion.Slerp(obrotyZjazdu", S)
        self.assertNotIn('"WSPINAJ SIĘ"', S)
    def test_wrong_hand_retries_current_series(self):
        press=S.split("public bool PrzechwytLiny",1)[1].split("void OnEnable",1)[0]
        self.assertIn("bladLiny = true",press)
        self.assertIn("RozpocznijZjazdLiny(false)",press)
        slide=S.split("void ZjazdLiny(float dt)",1)[1].split("void AktualizujLine",1)[0]
        retry=slide.split("if (anulujLine) { Zwolnij(); return; }",1)[1].split("czasySeriiLiny",1)[0]
        self.assertIn("if (bladLiny)",retry)
        self.assertIn("fazyLiny = zleconeFazyLiny = cykleLiny = 0",retry)
        self.assertNotIn("powtorzenia++",retry)
        self.assertNotIn("zegarLiny =",retry)
        self.assertNotIn("startSeriiLiny =",retry)
        self.assertIn("return;",retry)

    def test_automatic_slide_duration_and_landing(self):
        begin = S.split("void RozpocznijZjazdLiny(bool anuluj)", 1)[1].split("void ZjazdLiny", 1)[0]
        slide = S.split("void ZjazdLiny(float dt)", 1)[1].split("bool ChwytLiny", 1)[0]
        self.assertIn("startowaWysZjazdu = wysZjazduLiny", begin)
        self.assertIn("startowaWysZjazdu / (PredkoscZjazduLiny * BraxObozZawodnik.K)", begin)
        self.assertIn("PrzejsciePozyZjazdu, MaksCzasZjazduLiny", begin)
        self.assertIn("czasZjazdu = 0f", begin)
        self.assertIn("Mathf.Min(czasZjazdu + dt, dlugoscZjazdu)", slide)
        self.assertIn("Mathf.SmoothStep(startowaWysZjazdu, 0f, czasZjazdu / dlugoscZjazdu)", slide)
        self.assertIn("if (gracz.Paused) return;\n        if (Lina) AktualizujLine(Time.deltaTime);", S)
        def constant(name):
            return float(re.search(r"\b" + name + r" = ([.\d]+)f", S).group(1))

        speed = constant("PredkoscZjazduLiny")
        limit = constant("MaksCzasZjazduLiny")
        transition = constant("PrzejsciePozyZjazdu")
        for height in (.08, 3., 6., 8.1):
            duration = max(transition, min(limit, height / speed))
            for fps in (15, 30, 60, 120):
                with self.subTest(height=height, fps=fps):
                    elapsed, remaining, frames = 0., height, 0
                    while elapsed < duration:
                        elapsed = min(elapsed + 1 / fps, duration)
                        t = elapsed / duration
                        next_height = height * (1 - t * t * (3 - 2 * t))
                        self.assertTrue(0 <= next_height <= remaining)
                        remaining = next_height
                        frames += 1
                    self.assertEqual(remaining, 0.)
                    self.assertLessEqual(frames, round(1.15 * fps + 1))
        self.assertNotIn("&& MozePrzechwycic && NastepnaLewa",S)
        self.assertNotIn("&& MozePrzechwycic && !NastepnaLewa",S)
    def test_taller_stand_and_reach_contract(self):
        g=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozNowe.cs").read_text("utf-8")
        self.assertIn("const float PodwyzszenieLiny = 2.7f",g)
        self.assertIn("lina.gora + PodwyzszenieLiny",g)
        self.assertIn("Mathf.Abs(p.z + 30f) > .18f",g)
        self.assertIn("v[i].y += PodwyzszenieLiny * K",g)
        self.assertLess(g.index("int moved = PodniesStojakLiny(v, mat)"),g.index("mesh.vertices = v"))
        self.assertAlmostEqual(5.4+2.7,8.1)
        b=(ROOT/"unity-tools/oboz/animacje/blender/drazek_i_lina.py").read_text("utf-8")
        self.assertIn("step = rig.reach * .39",b)
        self.assertIn("if ratio < .75:",b)
        self.assertIn('("Left", 0, half), ("Right", half, frames)',b)
    def test_measured_support_preflight(self):
        self.assertIn("!SprawdzCyklLiny()", S)
        self.assertIn("const int samples=120", S)
        self.assertIn("najdluzsza<=.12f", S)
        self.assertIn("bool chwyt = ChwytLiny(lewa) || ChwytLiny(prawa)", S)
    def test_speed_model(self):
        # Same queue bound and rate interpolation as the controller.
        def climb(interval):
            t=0.; next_t=0.; requested=completed=0; phase=0.; rate=1.8
            dt=1/120
            while completed<20 and t<120:
                if t>=next_t:
                    if requested-completed<3: requested+=1
                    next_t+=interval
                if requested>completed:
                    target=1.8+(4-1.8)*(requested-completed-1)/2
                    rate+=max(-dt*12,min(dt*12,target-rate))
                    phase+=dt*rate
                    if phase>=1.2:
                        completed+=1; phase=0
                t+=dt
            self.assertEqual(completed,20)
            return t
        self.assertLess(climb(.15),climb(1.0))
if __name__=="__main__": unittest.main()
