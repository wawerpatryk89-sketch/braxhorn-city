"""Camp treadmill source contracts, not Unity play mode."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class Treadmill(unittest.TestCase):
    def test_controller_and_asset(self):
        s=(R/"Oboz/BraxObozBieznia.cs").read_text()
        for token in ("position+=Mathf.Sign(error)*Mathf.Max(0f,Mathf.Abs(error)-PaceTolerance)*K*step","if(InTempo)position=Mathf.MoveTowards(position,0f,.35f*K*step","beltMat.mainTextureOffset","brax.RuchBiezni(runnerSpeed,dt)","seconds+=step;metres+=beltSpeed*step","BraxInterakcje.Dodaj(this)","gracz.body.enabled=true","BraxStatystyki.Stat.Kondycja"):
            self.assertIn(token,s)
        self.assertNotIn("ArenaMatch",s)
        self.assertTrue((R/"Oboz/Textures/BraxhornTreadmillScreen.jpg").read_bytes().startswith(bytes([255,216])))
    def test_fit_to_owner_mesh(self):
        b=(R/"Editor/Oboz/BraxObozBiezniaBudowa.cs").read_text()
        for token in ('sourceParts.Contains("treadmill")',"mesh.triangles","MultiplyPoint3x4","panel==null","belt==null","w*.75f"):
            self.assertIn(token,b)
        self.assertIn("BraxObozBieznia.Steruj(this,move,dt)",(R/"BraxGymPlayer.cs").read_text())
        hud=(R/"Oboz/BraxObozPrzyciski.cs").read_text()
        self.assertIn("BezJoysticka = !BraxObozBieznia.Trwa",hud)
        self.assertIn("return BraxObozBieznia.ZajmujeDotyk(p)",hud)
if __name__=="__main__":unittest.main()
