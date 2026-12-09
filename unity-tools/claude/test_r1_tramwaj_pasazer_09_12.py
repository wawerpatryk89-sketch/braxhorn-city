"""MIASTO R1 — tramwaj T1 funkcjonalny (9.12.2026, właściciel 20:11–20:19: „przejeżdża przeze mnie”, „tramwaj ma być
funkcjonalny… wsiadam do niego i mogę nim jechać”).

Sprawdzane w kodzie: odpychanie gracza od członów (ComputePenetration + CharacterController.Move), interakcja AKCJA
(WSIĄDŹ na przystanku przy otwartych drzwiach, WYSIĄDŹ na postoju), gracz-pasażer w BraxGymPlayer i BraxCityWorld,
składnia C# (tree-sitter, gdy dostępny).
"""
import importlib.util
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[2]
A = R / "unity-city/Assets"


class TramwajPasazer(unittest.TestCase):
    def setUp(self):
        self.t = (A / "Claude/Runtime/BraxTramT1.cs").read_text(encoding="utf-8")
        self.g = (A / "BraxGymPlayer.cs").read_text(encoding="utf-8")
        self.w = (A / "City/BraxCityWorld.cs").read_text(encoding="utf-8")

    def test_kolizja_odpycha_gracza(self):
        self.assertIn("class BraxTramT1 : MonoBehaviour, IBraxInterakcja", self.t)
        self.assertIn("void LateUpdate()", self.t)
        self.assertIn("Physics.ComputePenetration(cc, cc.transform.position, cc.transform.rotation, b,", self.t)
        self.assertIn("cc.Move(kier.normalized * (dl + .03f))", self.t)
        self.assertIn("pudla[i] = czlony[i] ? czlony[i].GetComponent<BoxCollider>() : null", self.t)

    def test_wsiadanie_i_wysiadanie(self):
        self.assertIn('"WSIĄDŹ · TRAMWAJ T1"', self.t)
        self.assertIn('"WYSIĄDŹ · "', self.t)
        self.assertIn("bool DrzwiOtwarte => naPostoju && drzwiStan > .9f", self.t)
        self.assertIn("pasazer.body.enabled = false; pasazer.tramwaj = this;", self.t)
        self.assertIn("BraxInterakcje.Dodaj(this);", self.t); self.assertIn("BraxInterakcje.Usun(this);", self.t)
        self.assertIn("if (gracz && !pasazer)", self.t)                              # nie hamuje przed własnym pasażerem

    def test_gracz_pasazer(self):
        self.assertIn("public BraxTramT1 tramwaj;", self.g)
        self.assertIn("if(tramwaj){tramwaj.Wysiadz(true);}", self.g)
        self.assertIn("if(player.tramwaj)return player.tramwaj.Kontekst(p);", self.w)
        self.assertIn("if(player.tramwaj){return player.tramwaj.Wykonaj(p);}", self.w)

    @unittest.skipUnless(importlib.util.find_spec("tree_sitter_c_sharp"), "tree-sitter-c-sharp niedostępny")
    def test_skladnia(self):
        import tree_sitter_c_sharp as tscs
        from tree_sitter import Language, Parser
        P = Parser(Language(tscs.language()))
        for f in ("Claude/Runtime/BraxTramT1.cs", "BraxGymPlayer.cs", "City/BraxCityWorld.cs"):
            bl = []
            def walk(n):
                if n.type == "ERROR" or n.is_missing: bl.append(n.start_point)
                for c in n.children: walk(c)
            walk(P.parse((A / f).read_bytes()).root_node)
            self.assertEqual(bl, [], f)


if __name__ == "__main__":
    unittest.main()
