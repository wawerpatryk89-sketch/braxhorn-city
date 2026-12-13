"""Ring hall elastic ropes and source-preserving boundary adapter."""
import unittest
from pathlib import Path
R=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class RingElastic(unittest.TestCase):
    def test_hall_rope_geometry_and_collision(self):
        n=(R/"Editor/Oboz/BraxObozNowe.cs").read_text()
        compact="".join(n.split())
        for token in ("TrojkatLinyHali","DodajSprezysteLinyHali","line.czerwonyWierzch=true","new[]{white,red}","guard.AddComponent<BoxCollider>()","side*(.20f*K)"):
            self.assertIn(token,compact)
        # The north stair must pass through a real opening. Its central ropes
        # and collision are children of the same moving hinge.
        self.assertIn('BraxObozWejscieRingu',n)
        self.assertIn('Odcinek(axis,side,-3.10f,-polWejscia,false)',compact)
        self.assertIn('Odcinek(axis,side,polWejscia,3.10f,false)',compact)
        self.assertIn('rope.transform.SetParent(wejscie.skrzydlo,false)',compact)
        self.assertIn('collision.transform.SetParent(wejscie.skrzydlo,false)',compact)
    def test_ring_owns_boundaries_in_3d(self):
        s=(R/"Oboz/BraxObozWalka.cs").read_text()
        self.assertIn("Physics.CapsuleCast",s)
        self.assertIn("next.x=Mathf.Clamp",s)
        self.assertIn("next.z=0f;",s)
        self.assertIn("lina.NaciskZawodnikow(kosciWalki)",s)
        self.assertFalse((R/"Oboz/Arena/Domain").exists())
    def test_spawn(self):
        self.assertIn("if(ruchy!=null)PrzywrocKamereObozu();else UpdateCamera(1f)",(R/"BraxGymPlayer.cs").read_text())
if __name__=="__main__":unittest.main()
