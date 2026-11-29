"""R1: regresja źródłowa efektów morskich na lądzie; nie zastępuje testu playera Unity."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2] / "unity-city/Assets/Claude/Runtime"


class AkwenTylkoNaMorzu(unittest.TestCase):
    def test_wspolny_warunek_ladu(self):
        cs = (ROOT / "BraxAkwen.cs").read_text(encoding="utf-8")
        self.assertIn("NadMorzem(Vector3 p) => !BraxMiastoGranice.Lad(p.x, p.z)", cs)
        self.assertIn("if (!NadMorzem(p)) { doSrodka = Vector3.zero; return 0f; }", cs)
        self.assertIn("Mgla(Vector3 p) => !NadMorzem(p) ? 0f :", cs)
        self.assertIn("if (!NadMorzem(p)) return false;", cs)

    def test_nakladka_i_dzwiek_zablokowane_na_ladzie(self):
        cs = (ROOT / "BraxMorzeZaKamera.cs").read_text(encoding="utf-8")
        self.assertRegex(cs, r"if \(!BraxAkwen\.NadMorzem\(p\)\)\s*\{\s*sztorm = mgla = 0f;")
        self.assertIn("if (wiatr.isPlaying) wiatr.Stop();", cs)
        gui = cs.split("void OnGUI()", 1)[1]
        self.assertLess(gui.index("!BraxAkwen.NadMorzem(cam.transform.position)"), gui.index("GUI.DrawTexture"))

    def test_rozbudowa_obejmuje_dawna_granice_morska(self):
        granice = (ROOT / "BraxMiastoGranice.cs").read_text(encoding="utf-8")
        akwen = (ROOT / "BraxAkwen.cs").read_text(encoding="utf-8")
        z1 = float(re.search(r"const float Z1 = ([\d.]+)f", granice).group(1))
        petla = float(re.search(r"const float PetlaN = ([\d.]+)f", akwen).group(1))
        self.assertGreater(z1, petla)
