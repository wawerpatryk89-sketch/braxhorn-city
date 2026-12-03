"""Ring pressure and camera ownership source contracts; not Unity play mode."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class CameraRing(unittest.TestCase):
    def test_start_and_camera_reset(self):
        g=(R/"BraxGymPlayer.cs").read_text()
        self.assertIn("if(ruchy!=null)PrzywrocKamereObozu();else UpdateCamera(1f)",g)
        self.assertIn("yaw=transform.eulerAngles.y+180f",g)
        self.assertIn("distance=Mathf.Max(5.8f,defaultCameraDistance+1.2f)",g)
        self.assertIn("distance=BraxKameraStandard.Pieszo",g)
        c=(R/"Oboz/BraxObozCwiczenie.cs").read_text()
        self.assertIn("if (Skakanka || Drazek) cel = pozycjaCwiczenia",c)
        self.assertIn("Physics.SphereCast(target,.16f",c)
    def test_two_fighters_drive_rope_and_limits(self):
        w=(R/"Oboz/BraxObozWalka.cs").read_text()
        l=(R/"Claude/Runtime/BraxLina.cs").read_text()
        b=(R/"Editor/Oboz/BraxObozArenaConstruction.cs").read_text()
        self.assertIn("lina.NaciskZawodnikow(kosciWalki)",w)
        self.assertIn("lina.PrzejmijNaciskWalki(false)",w)
        self.assertIn("OgraniczDoRingu(swiat)",w)
        self.assertIn("mecz.CorrectCampBoundary(i,old+dx/swiat)",w)
        self.assertIn("public double CorrectCampBoundary", (R/"Oboz/Arena/Domain/ArenaMatch.CampBoundary.cs").read_text())
        self.assertIn("foreach(var zestaw in kosci)",l)
        self.assertIn("!prowadziWalka && gracz",l)
        self.assertIn("dt/.004f",l)
        self.assertIn("line.oboz=true;line.maksUgiecie=.20f*K",b)
        self.assertIn("mid.x+outward.x*.20f",b)
if __name__=="__main__":unittest.main()
