"""Odbicia R1. Kontrola połączeń shaderów i obliczenia referencyjne bez GPU."""
import math
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / "unity-city/Assets"
S = A / "Claude/Shaders"
GLASS = (S / "BraxR1Szklo.cginc").read_text(encoding="utf-8")
WINDOW = (S / "BydgoszczOkno.shader").read_text(encoding="utf-8")
FACADE = (S / "SzkloFasady.shader").read_text(encoding="utf-8")
ASSIGN = (A / "Editor/Claude/Region/BraxR1Szklo.cs").read_text(encoding="utf-8")


class SzkloMistrzow(unittest.TestCase):
    def test_brak_jpg_nie_wylacza_trybu_szkla(self):
        start = ASSIGN.index("var tlo =")
        setup = ASSIGN[start:ASSIGN.index("m.EnableKeyword(Tryb)", start)]
        self.assertNotIn("return m", setup)
        self.assertIn('m.SetFloat("_R1MaJPG", tlo ? 1f : 0f)', setup)
        self.assertIn('m.SetFloat("_ZWrite", przezroczyste ? 0f : 1f)', ASSIGN)
        self.assertIn('GetFloat("_Cull")', ASSIGN)
        self.assertIn('GetFloat("_R1Bryly")', ASSIGN)

    def test_swiatlo_tylko_w_czesci_niezacienionej(self):
        self.assertIn("saturate(wypalony) * saturate(dynamiczny)", GLASS)
        for shader in (WINDOW, FACADE):
            self.assertIn("R1Widocznosc(", shader)
            self.assertIn("R1Blik(", shader)
            self.assertIn("rough, widocznosc,", shader)
        for baked in [0, .2, .5, .8, 1]:
            for dynamic in [0, .2, .5, .8, 1]:
                lit = baked * dynamic
                self.assertLessEqual(lit, min(baked, dynamic))
                self.assertAlmostEqual(lit + (1 - baked) + baked * (1 - dynamic), 1)

    def test_ten_sam_filtr_dla_nieba_i_bliku(self):
        for shader in (WINDOW, FACADE):
            self.assertIn("R1BarwaHDR(R1NieboHDR(R, R1MipSzkla(R, rough)))", shader)
            self.assertIn("float rough = R1Szorstkosc(", shader)
            self.assertEqual(shader.count("R1Szorstkosc("), 1)
        self.assertIn("-log2(clamp(length(R.xz), .05, 1.0))", GLASS)
        for pole in [0, 1e-12, .05, .5, 1]:
            for initial in [.05, .11, .32, 1]:
                levels = []
                for d in range(301):
                    rough = max(initial, .085 + (.32 - .085) * min(1, max(0, (d-30)/250)))
                    level = max(rough * 6, -math.log2(min(1, max(.05, pole))))
                    self.assertTrue(.51 <= level <= 6)
                    levels.append(level)
                self.assertEqual(levels, sorted(levels))
                self.assertGreaterEqual(levels[-1], 1.92)

    def test_ciagly_horyzont_i_grunt_bez_chmur(self):
        self.assertIn("saturate(-R.y * 12.0)", GLASS)
        self.assertIn("unity_AmbientGround.rgb * 1.4h", GLASS)
        for shader in (FACADE, WINDOW):
            self.assertIn("R1OtoczenieSzkla(", shader)
            self.assertNotIn("MT_Mgielka(R)", shader)
        for y in [-1, -.5, -1/12, -1e-7, 0, 1e-7, 1]:
            ground = min(1, max(0, -12*y))
            if y <= -1/12:
                self.assertEqual(ground, 1)
            if abs(y) < 1e-6:
                self.assertLess(ground, 2e-6)

    def test_lampy_noca_i_pierwotna_jasnosc_w_dzien(self):
        self.assertIn("wnetrze * (.60 * zapalone)", FACADE)
        self.assertNotIn("BraxDoba(kolor)", FACADE)
        for light in (0, 1):
            def out(day):
                return .55 * day + .60 * light
            self.assertAlmostEqual(out(1), 1.15 if light else .55)
            self.assertAlmostEqual(out(.1), .655 if light else .055)


if __name__ == "__main__":
    unittest.main()
