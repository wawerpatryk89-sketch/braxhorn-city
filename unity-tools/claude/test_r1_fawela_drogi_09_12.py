"""MIASTO R1 — drogi faweli (9.12.2026, właściciel 20:12–20:14: „na slumsach drogi wąskie strasznie… nierówno się łączą
z miastem… pół drogi wchodzi w drogę… zakończenie też jest chujowe”).

Sprawdzane: jedna szerokość wszystkich dróg faweli = szerokość łączników z miasta (2 × LacznikH = 7,0 j. = 5,4 m),
nawrotki z krawężnikiem na każdym ślepym końcu (w planie faweli), teren i inne drogi liczone ze wszystkich nawrotek,
składnia C# (tree-sitter, gdy dostępny).
"""
import importlib.util
import re
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[2]
REG = R / "unity-city/Assets/Editor/Claude/Region"


class FawelaDrogi(unittest.TestCase):
    def setUp(self):
        self.f = (REG / "BraxRegionFawela.cs").read_text(encoding="utf-8")
        self.d = (REG / "BraxRegionFawelaDrogi.cs").read_text(encoding="utf-8")
        self.w = (REG / "BraxMiastoDworzec.cs").read_text(encoding="utf-8")

    def test_szerokosc_jak_lacznik(self):
        self.assertIn("public const float SzerDrogi = 2f * BraxMiastoDworzec.LacznikH;", self.f)
        lh = float(re.search(r"LacznikH = ([\d.]+)f", self.w).group(1))
        self.assertGreaterEqual(2 * lh / 1.294, 5.4 - 1e-6)          # dwa kierunki ≥ 5,4 m
        wywolania = re.findall(r'NowaDroga\("[^"]+", ([^,]+),', self.f)
        self.assertEqual(len(wywolania), 4)
        self.assertEqual(set(wywolania), {"SzerDrogi"})

    def test_nawrotki_na_slepych_koncach(self):
        self.assertIn("internal static readonly List<NawrotkaKonca> Nawrotki", self.f)
        self.assertIn("if (e.y >= BraxMiastoGranice.Z0 - 1.5f) continue;", self.f)
        self.assertIn("NaDrodze(o, e.x, e.y, out _, 20f) < o.szer * .5f + d.szer", self.f)
        self.assertIn("c.x = Mathf.Clamp(c.x, BraxMiastoGranice.FawelaX0 + NawrotkaR + 1f", self.f)
        self.assertIn("c.y = Mathf.Max(c.y, PlanSzczyt + NawrotkaR + 1f);", self.f)
        self.assertIn("foreach (var nw in Nawrotki) { float dn", self.f)      # teren pod nawrotkami

    def test_siatka_wszystkich_nawrotek(self):
        self.assertIn("foreach (var nw in Nawrotki)", self.d)
        self.assertIn("Mathf.Cos(am) * nw.wjazd.x + Mathf.Sin(am) * nw.wjazd.y > .82f", self.d)
        self.assertIn("if (nw.d == d && Mathf.Sqrt(Sq(x - nw.c.x)", self.d)
        self.assertNotIn("Mathf.Cos((a0 + a1) * .5f) < -.82f", self.d)

    @unittest.skipUnless(importlib.util.find_spec("tree_sitter_c_sharp"), "brak tree-sitter-c-sharp")
    def test_skladnia(self):
        import tree_sitter_c_sharp as tcs
        from tree_sitter import Language, Parser
        p = Parser(Language(tcs.language()))
        for tekst in (self.f, self.d):
            drzewo = p.parse(tekst.encode("utf-8"))
            self.assertFalse(drzewo.root_node.has_error)


if __name__ == "__main__":
    unittest.main()
