"""Jump-rope #57: source contracts and numeric timing model, not Unity gameplay."""
from pathlib import Path
import unittest, math
ROOT=Path(__file__).resolve().parents[3]
S=(ROOT/"unity-city/Assets/Oboz/BraxObozCwiczenie.cs").read_text("utf-8")
class Skakanka(unittest.TestCase):
    def test_independent_spin_and_jump(self):
        self.assertIn("obrotSkakanki+=dt/okresSkakanki",S)
        self.assertIn("Probkuj(skokSkakanki?czasSkokuSkakanki:0f)",S)
        self.assertIn("public bool SkoczNaSkakance()",S)
        self.assertIn("START SKAKANKA",S)
        self.assertIn("const float step=1f/120f",S)
        self.assertNotIn("czas / klip.length",S)
    def test_back_up_front_under(self):
        def rope(t):
            a=-.25-2*math.pi*t
            return math.sin(a),-math.cos(a)
        self.assertLess(rope(0)[0],0)
        self.assertLess(rope(.25)[0],-.9)
        self.assertGreater(rope(.5)[1],.9)
        self.assertGreater(rope(.75)[0],.9)
        self.assertLess(rope(.96)[1],-.9)
        self.assertIn("przodSkakanki*4.4f",S)
        self.assertIn("DolSiatkiSkakanki()",S)
    def test_real_two_foot_gate_and_miss(self):
        self.assertIn("przeszlaPodObiema=przeszlaPodLewa && przeszlaPodPrawa;",S)
        self.assertIn("przeszlaPodLewa |= LinkaPodStopa(stopaL,palecL,podeszwaL)",S)
        self.assertIn("przeszlaPodPrawa |= LinkaPodStopa(stopaP,palecP,podeszwaP)",S)
        self.assertIn("if(!przeszlaPodObiema)",S)
        self.assertIn("powtorzenia=0;zaczepienieSkakanki=true",S)
        self.assertIn("zaczepienieSkakanki=false;kontaktButaSkakanki=false;obrotSkakanki=0f",S)
        self.assertIn("if(sole-warstwaPodloza<.045f*K)return false",S)
        self.assertIn("UstawRamieSkakanki",S)
        self.assertIn("LinkaDotykaButa(stopaL,palecL,podeszwaL)",S)
        self.assertIn("ZaczepSkakanke(ostatniaBezpiecznaFaza)",S)
        self.assertIn("if(LinkaPrzezTulow())",S)
        self.assertIn("dlugoscSkakanki=DlugoscKrzywejSkakanki",S)
    def test_side_by_side_and_no_floor_radius_inflation(self):
        self.assertIn("srodek.y=Mathf.Min(stopaL.position.y,stopaP.position.y)",S)
        self.assertIn("UstawStopeSkakanki(kolanoL,stopaL,palecL,srodek)",S)
        self.assertIn("UstawStopeSkakanki(kolanoP,stopaP,palecP,srodek)",S)
        self.assertIn("standingHandHeight+.025f*K",S)
        self.assertIn("PunktLuzuSkakanki",S)
        self.assertNotIn("DlugoscKrzywejSkakanki(m,obrotSkakanki,true)",S)
        self.assertIn("early<=.16f",S)
    def test_timing_model(self):
        # The 18 samples/30 fps original jump clip has its apex ~.267 s.
        # At a 0.88 s spin, the crossing is near .96 of a rotation.
        crossing=.96*0.88; duration=17/30
        def airborne(tap):
            f=(crossing-tap)/duration
            return .15<f<.85
        self.assertTrue(airborne(crossing-.267))
        self.assertFalse(airborne(.1))
        self.assertFalse(airborne(crossing))
    def test_progressive_scoring_and_safe_period(self):
        for token in ("powtorzenia++;punktySeriiSkakanki++;", "Mathf.Exp(-PrzyspieszenieSkakanki*powtorzenia)", "klip.length+.12f", "ZapiszSkakanke(punktySeriiSkakanki,najlepszaSeriaSkakanki)", "Mathf.MoveTowards(obrotSkakanki,0f,dt/1.05f)", "zmierzonySkokSkakanki>.17f*K"):
            self.assertIn(token,S)
        self.assertNotIn("powtorzenia>=Cel",S)
        self.assertNotIn("powtorzenia<Cel",S)
        source=(ROOT/"unity-tools/oboz/animacje/blender/skakanka_ruch.json").read_text()
        import json
        duration=(len(json.loads(source)["samples"])-1)/30
        minimum=max(.70,duration+.12)
        periods=[minimum+(0.88-minimum)*math.exp(-.045*n) for n in range(101)]
        self.assertTrue(all(b<a for a,b in zip(periods,periods[1:])))
        self.assertTrue(all(p>=duration+.12 for p in periods))
        self.assertGreater(60/periods[50],75)
        stats=(ROOT/"unity-city/Assets/Oboz/BraxStatystyki.cs").read_text("utf8")
        self.assertIn("D.skakankaRekord=Mathf.Max(D.skakankaRekord,seria)",stats)
if __name__=="__main__":unittest.main()
