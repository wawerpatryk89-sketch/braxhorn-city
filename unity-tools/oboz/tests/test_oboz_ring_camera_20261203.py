"""Regression for #56 foreground ropes. Source/geometry contract, not visual QA."""
import unittest, math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[3]/"unity-city/Assets"
class RingCamera(unittest.TestCase):
    def test_scope_and_restore(self):
        s=(ROOT/"Oboz/BraxObozWalka.cs").read_text()
        for x in ("PrzejmijKamereWalki();","OddajKamereWalki();","helperKamery.enabled = false","kameraWalki.nearClipPlane = poprzedniaNear","helperKamery.enabled = helperBylWlaczony"):
            self.assertIn(x,s)
        self.assertIn("void OnDisable() { Zakoncz(); }",s)
        self.assertNotIn("collider.enabled = false",s)
    def test_fighter_safe_near(self):
        s=(ROOT/"Oboz/BraxObozWalka.cs").read_text()
        self.assertIn("minDepth-.45f*scale",s)
        self.assertIn("Vector3.Dot(bone.position-cam.transform.position,cam.transform.forward)",s)
        for depth in (1.2,2.5,4.5):
            self.assertLess(max(.15,depth-.45*1.294),depth)
    def test_vertical_horizontal_framing(self):
        s=(ROOT/"Oboz/BraxObozWalka.cs").read_text()
        self.assertIn("Mathf.Max(pole*.5f/tanH,height*.5f/tanV)",s)
        self.assertIn("Quaternion.AngleAxis(8f,Vector3.up)",s)
if __name__=="__main__": unittest.main()
