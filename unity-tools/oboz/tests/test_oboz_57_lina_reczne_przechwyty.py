"""Rope #57: static contracts and independent numeric timing model, not Unity render."""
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
        self.assertIn("Quaternion.Slerp(obrotyZjazdu",slide)
        self.assertNotIn('"WSPINAJ SIĘ"', S)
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
