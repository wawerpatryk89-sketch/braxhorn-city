"""Ring hall elastic ropes and source-preserving boundary adapter."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class RingElastic(unittest.TestCase):
    def test_hall_rope_geometry_and_collision(self):
        n=(R/"Editor/Oboz/BraxObozNowe.cs").read_text()
        for token in ("TrojkatLinyHali","DodajSprezysteLinyHali","line.czerwonyWierzch=true","new[]{white,red}","guard.AddComponent<BoxCollider>()","center+side*(.20f*K)"):
            self.assertIn(token,n)
    def test_adapter_and_existing_ring_source(self):
        a=(R/"Oboz/Arena/Domain/ArenaMatch.CampBoundary.cs").read_text()
        self.assertIn("f.PushSpeed*=-.23",a)
        self.assertIn("public double CorrectCampBoundary",a)
        self.assertNotIn("CorrectCampBoundary",(R/"Oboz/Arena/Domain/ArenaMatch.cs").read_text())
    def test_spawn(self):
        self.assertIn("if(ruchy!=null)PrzywrocKamereObozu();else UpdateCamera(1f)",(R/"BraxGymPlayer.cs").read_text())
if __name__=="__main__":unittest.main()
