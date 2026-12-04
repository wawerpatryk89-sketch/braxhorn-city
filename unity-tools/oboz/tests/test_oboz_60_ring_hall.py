"""Ring hall elastic ropes and source-preserving boundary adapter."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class RingElastic(unittest.TestCase):
    def test_hall_rope_geometry_and_collision(self):
        n=(R/"Editor/Oboz/BraxObozNowe.cs").read_text()
        for token in ("TrojkatLinyHali","DodajSprezysteLinyHali","line.czerwonyWierzch=true","new[]{white,red}","guard.AddComponent<BoxCollider>()","center+side*(.20f*K)"):
            self.assertIn(token,n)
    def test_ring_owns_boundaries_in_3d(self):
        s=(R/"Oboz/BraxObozWalka.cs").read_text()
        self.assertIn("Physics.CapsuleCast",s)
        self.assertIn("next.x=Mathf.Clamp",s)
        self.assertIn("next.z=Mathf.Clamp",s)
        self.assertIn("lina.NaciskZawodnikow(kosciWalki)",s)
        self.assertFalse((R/"Oboz/Arena/Domain").exists())
    def test_spawn(self):
        self.assertIn("if(ruchy!=null)PrzywrocKamereObozu();else UpdateCamera(1f)",(R/"BraxGymPlayer.cs").read_text())
if __name__=="__main__":unittest.main()
