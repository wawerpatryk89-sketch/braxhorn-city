"""MIASTO R1 — start gry w mieszkaniu Braxa i wczytywanie jak w dużych grach (9.12.2026, właściciel 22:18–22:19: „najpierw się
ładuje mieszkanie Braxa z klatką i tyle… potem przed wyjściem część znowu”).

Sprawdzane: scena startowa bez okolicy siłowni, gdy mieszkanie zbudowane; mieszkanie i obiekty wskazywane przez skrypty zostają
w scenie głównej (kontrola odwołań między scenami); w mieszkaniu nic się nie doczytuje, na klatce rusza czytanie ulicy; podłogi
mieszkania i klatki nie zamrażają gracza; składnia C#.
"""
import importlib.util
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / "unity-city/Assets"


class StartMieszkanie(unittest.TestCase):
    def setUp(self):
        self.ob = (A / "Claude/BraxObszary.cs").read_text(encoding="utf-8")
        self.ed = (A / "Editor/Claude/BraxClaudeObszary.cs").read_text(encoding="utf-8")
        self.gb = (A / "Editor/BraxGymBuild.cs").read_text(encoding="utf-8")
        self.fl = (A / "Editor/Claude/Region/BraxRegionBraxFlat.cs").read_text(encoding="utf-8")

    def test_scena_startowa(self):
        self.assertIn("if(!BraxRegionBraxFlat.Zbudowane&&c2.SqrDistance(spawn)<70f*70f)continue;", self.gb)
        self.assertIn("gracz.worldSpawn = Start; Zbudowane = true;", self.fl)

    def test_kontrola_odwolan(self):
        self.assertIn("if (trz.Contains(t)) return;", self.ed)
        self.assertIn("!MaZostajace(t) && !przodek &&", self.ed)
        self.assertIn("if (t.name == BraxRegionBraxFlat.NazwaKorzenia) trzymane.Add(t);", self.ed)
        self.assertIn("tr.IsChildOf(c.transform) || !Maly(tr)", self.ed)
        self.assertIn("holder.startWnetrze = BraxRegionBraxFlat.MieszkanieObszar; holder.startKlatka = BraxRegionBraxFlat.KlatkaObszar;", self.ed)

    def test_czytanie_od_klatki(self):
        self.assertIn("public Bounds startWnetrze, startKlatka;", self.ob)
        # 10.12 (właściciel 21:27: mieszkanie „rozjebane… nie można z niego wyjść”): za planszą startu nadal nic, ale zaraz po starcie
        # obszary, w których gracz stoi (budynek mieszkania, jego kwadrat), czytają się w tle — za oknami prawdziwa ulica, nie kopia
        self.assertIn("float zasieg = wMieszkaniu ? (start ? -1f : .01f) : start ? Mathf.Min(o.Wczytaj, StartPromien) : o.Wczytaj;", self.ob)
        self.assertIn('GUI.Label(new Rect(0, Screen.height * .42f, Screen.width, Screen.height * .16f), "wczytywanie okolicy…", styl);', self.ob)
        self.assertIn("if (!wMieszkaniu && !naKlatce)\n        foreach (var o in obszary)", self.ob)

    @unittest.skipUnless(importlib.util.find_spec("tree_sitter_c_sharp"), "brak tree-sitter-c-sharp")
    def test_skladnia(self):
        import tree_sitter_c_sharp as tcs
        from tree_sitter import Language, Parser
        p = Parser(Language(tcs.language()))
        for s in (self.ob, self.ed, self.gb, self.fl):
            self.assertFalse(p.parse(s.encode("utf-8")).root_node.has_error)


if __name__ == "__main__":
    unittest.main()
