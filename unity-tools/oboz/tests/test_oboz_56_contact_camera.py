"""Source regression for the #56 camera and contact defects; not a Unity device test."""
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3] / "unity-city/Assets"
def src(p): return (ROOT / p).read_text(encoding="utf-8")
class Camp56(unittest.TestCase):
    def test_pad_contact_not_frame_alone(self):
        s=src("Oboz/BraxObozTarcze.cs")
        self.assertIn("if (trwaAkcja && !trafil && KontaktZTarcza(biezacy))",s)
        self.assertIn("Vector3.Dot(v,pad.forward)",s)
        self.assertIn("if (!kosc || !druga) return false;",s)
    def test_independent_exercise_shot(self):
        s=src("Oboz/BraxObozCwiczenie.cs")
        self.assertNotIn("orientacjaKamery = gracz.view.transform.rotation;",s)
        self.assertIn("Quaternion.LookRotation(Vector3.up * (1.05f * K)",s)
        self.assertIn("brax.WrocDoSwobodnegoRuchu()",s)
    def test_no_horizontal_arena_pivot_on_locomotion(self):
        s=src("Oboz/BraxObozZawodnik.cs")
        self.assertNotIn("ObozArenaWidok.Przesuniecie",s)
        self.assertIn("poza.transform.localPosition = Vector3.up * rawGround[id]",s)
    def test_pad_side_camera_and_bag_hit(self):
        self.assertIn("Quaternion.LookRotation(-przod).eulerAngles.y+62f",src("BraxGymPlayer.cs"))
        g=src("BraxGymPlayer.cs")
        self.assertIn("if(!kameraTarcz)AutoYaw(dt,snap);",g)
        self.assertNotIn("if(!kameraTarcz && direction.sqrMagnitude",g)
        self.assertIn("if(ruchy!=null && !acting && direction.sqrMagnitude>.01f)",g)
        self.assertIn("moveDir=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;",g)
        self.assertIn("(BezPrzesuniecia&&!BraxMinigra.TarczeTrwaja)",src("Oboz/BraxObozZawodnik.cs"))
        self.assertIn("przod = Vector3.ProjectOnPlane(gracz.transform.forward,Vector3.up).normalized;",src("Oboz/BraxObozTarcze.cs"))
        self.assertIn('brax.Reakcja("HeadHit")',src("Oboz/BraxObozWahadlo.cs"))
    def test_repetition_requires_rope_or_grip(self):
        s=src("Oboz/BraxObozCwiczenie.cs")
        self.assertIn("przeszlaPodObiema=przeszlaPodLewa && przeszlaPodPrawa;",s)
        self.assertIn("if(!przeszlaPodObiema)",s)
        self.assertIn("czasBezChwytu > .12f",s)
        self.assertIn("DlugoscKrzywejSkakanki(m,obrotSkakanki,false)",s)
    def test_measured_jump_phase_and_descent(self):
        s=src("Oboz/BraxObozCwiczenie.cs")
        self.assertIn("-.25f-2f*Mathf.PI*phase",s)
        self.assertIn("Mathf.SmoothStep(startowaWysZjazdu, 0f, czasZjazdu / dlugoscZjazdu)",s)
        self.assertNotIn("RozpocznijCyklZjazdu",s)
        self.assertIn("PowierzchniaDrazka(p,out var grip)&&Vector3.Distance(p,grip)<=.025f*K",s)
        self.assertIn("UtrzymajChwytDrazka()",s)
        self.assertIn("SprawdzWysokiDrazek()",s)
    def test_pad_contact_after_pose_and_bag_camera(self):
        self.assertIn("RozliczCiosPoUstawieniuTarcz();",src("Oboz/BraxObozTarcze.cs"))
        self.assertIn("bag.aktywnaKamera",src("Oboz/BraxObozWahadlo.cs"))
if __name__ == "__main__": unittest.main()
