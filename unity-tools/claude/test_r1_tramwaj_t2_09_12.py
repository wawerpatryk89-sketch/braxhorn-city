"""MIASTO R1 — tramwaj T2 na Starym Rynku (9.12.2026, właściciel 20:11–20:20: „tramwaj funkcjonalny… gdzie możesz tramwaj”).

Sprawdzane: trasa z generatora (zamknięta, gładka, bez skoków wysokości, łuki ≥ ok. 9 j.), 5 przystanków, szyny pętli dopisane
jako tory_tram, edytor stawia skład T2 z modelu CAF z komponentem BraxTramT1, kontrola sceny dopuszcza T1 + T2,
składnia C# (tree-sitter, gdy dostępny).
"""
import importlib.util
import json
import math
import unittest
from pathlib import Path

TU = Path(__file__).resolve().parent
A = TU.parents[1] / "unity-city/Assets"


class TramwajT2(unittest.TestCase):
    def setUp(self):
        self.j = json.loads((TU / "rynek_bdg/gen/rynek_tramwaj_t2.json").read_text(encoding="utf-8"))
        self.py = (TU / "rynek_bdg/tramwaj_t2.py").read_text(encoding="utf-8")
        self.cs = (A / "Editor/Claude/Region/BraxRynekTramwajT2.cs").read_text(encoding="utf-8")

    def test_trasa(self):
        p = self.j["p"]; n = len(p) // 3
        self.assertGreater(n, 1500)
        self.assertEqual(len(self.j["v"]), n)
        pts = [(p[3 * i], p[3 * i + 1], p[3 * i + 2]) for i in range(n)]
        kroki = [math.dist(pts[i], pts[(i + 1) % n]) for i in range(n)]
        self.assertLess(max(kroki), 1.0)                                   # zamknięta, bez dziur (co 0,5 j.)
        self.assertLess(max(abs(pts[i][1] - pts[(i + 1) % n][1]) for i in range(n)), .1)   # bez skoków przy przyczółkach mostu
        self.assertGreater(max(q[1] for q in pts), 1.9)                    # pomost Mostu Bernardyńskiego (1,6 m × K)
        self.assertGreater(min(self.j["v"]), 3.0)                          # łuki ≥ 9 j. (√(1,1 R))
        dl = sum(kroki); self.assertGreater(dl, 1000.0)

    def test_przystanki(self):
        self.assertEqual(len(self.j["nazwy"]), 5)
        self.assertEqual(len(self.j["przystanki"]), 15)
        self.assertEqual(len(self.j["slupy"]), 25)
        self.assertEqual(len(self.j["wiaty"]), 25)
        self.assertIn("T2 · PĘTLA BERNARDYŃSKA", self.j["nazwy"])
        self.assertIn("T2 · RONDO JAGIELLONÓW", self.j["nazwy"])

    def test_generator(self):
        self.assertIn('TOR_PN = ["w651806625", "w122706414", "w122706410"]', self.py)
        self.assertIn('"klasa": "tory_tram", "nazwa": "T2 — pętla"', self.py)
        r = (TU / "rynek_bdg/rynek.py").read_text(encoding="utf-8")
        self.assertIn("T2_ = TT2.dopisz_szyny(d, wyspa_t2)", r)
        self.assertIn('out / "rynek_tramwaj_t2.json"', r)
        self.assertIn('not u["osm"].startswith("t2_")', r)

    def test_edytor(self):
        self.assertIn('const string Plik = "unity-tools/claude/rynek_bdg/gen/rynek_tramwaj_t2.json";', self.cs)
        self.assertIn("var svc = vehicle.gameObject.AddComponent<BraxTramT1>();", self.cs)
        self.assertIn('BraxMiastoAssety.Model("miasto_pojazdy", "tramwaj_caf")', self.cs)
        self.assertIn("BraxTramwajSklad.Drzwi(czlony.ToArray()", self.cs)
        by = (A / "Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('Bezpiecznie("tramwaj T2 Starego Rynku", () => BraxRynekTramwajT2.Buduj(cityRoot));', by)
        ak = (A / "Editor/Claude/BraxR1SceneAcceptance.cs").read_text(encoding="utf-8")
        self.assertIn("petle<1 || petle>2 || wahadla>1", ak)
        self.assertIn("wahadla==1 && petle!=2", ak)
        self.assertIn("t.przystanki.Length!=4", ak)

    @unittest.skipUnless(importlib.util.find_spec("tree_sitter_c_sharp"), "brak tree-sitter-c-sharp")
    def test_skladnia(self):
        import tree_sitter_c_sharp as tcs
        from tree_sitter import Language, Parser
        p = Parser(Language(tcs.language()))
        self.assertFalse(p.parse(self.cs.encode("utf-8")).root_node.has_error)


if __name__ == "__main__":
    unittest.main()
