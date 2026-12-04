"""Source contract for Camp 3D walk; not a Unity/device acceptance test."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3] / "unity-city/Assets"
class RawExplorationWalk(unittest.TestCase):
    def test_free_path_has_no_arena_clock(self):
        source = (ROOT / "Oboz/BraxObozZawodnik.cs").read_text(encoding="utf-8")
        move = source.split("public void Ruch(",1)[1].split("public Vector3 ZabierzPrzesuniecie",1)[0]
        self.assertNotIn("zegar.",move)
        self.assertIn("PlayRawLocomotion(Predkosc, dt);",move)
        raw = source.split("void PlayRawLocomotion(",1)[1].split("bool Has(",1)[0]
        for forbidden in ("ObozArenaWidok", "CombatRules", "zegar.", "Konfiguracja[", "AnchorAt", "PivotAt"):
            self.assertNotIn(forbidden,raw)
        self.assertIn("SampleCampClip(data.clip",raw)
        self.assertNotIn("poza.Sample(",raw)
        self.assertIn("clip.SampleAnimation(poza.gameObject",source)
        self.assertIn("BlendCampPose(dt)",raw)
        self.assertIn("data.clip.length",raw)
        self.assertIn("poza.transform.localRotation = rawFacing[id]",raw)
        self.assertIn("poza.transform.localScale = rawScale",raw)
    def test_generic_sampler_disables_root_motion(self):
        source=(ROOT / "Oboz/BraxObozZawodnik.cs").read_text(encoding="utf-8")
        self.assertIn("animator.applyRootMotion=false",source)
if __name__ == "__main__": unittest.main()
