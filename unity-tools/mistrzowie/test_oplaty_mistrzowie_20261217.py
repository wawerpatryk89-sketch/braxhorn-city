"""Portfel w trybie testowym Mistrzów. Cena pozostaje częścią oferty."""
from pathlib import Path
import unittest

A = Path(__file__).resolve().parents[2] / "unity-city/Assets"
W = (A / "Claude/Runtime/BraxPortfel.cs").read_text(encoding="utf-8")


class Oplaty(unittest.TestCase):
    def test_zasieg(self):
        self.assertIn("TestBezOplat = true", W)
        self.assertIn('StartsWith("Mistrzowie_", StringComparison.Ordinal)', W)
        self.assertIn('GetSceneByName("Mistrzowie_Explore").isLoaded', W)
        self.assertIn("TEST · BEZ OPŁAT", W)

    def test_zero_i_zwroty(self):
        self.assertIn("Stac(long kwota) => Zamrozone || kwota <= Stan", W)
        for method, end, result in (("bool Zaplac", "void Wplac", "return true;"), ("void Wplac", "void Zapisz", "return;")):
            body = W[W.index(method):W.index(end)]
            frozen = body.index("if (Zamrozone)")
            self.assertLess(frozen, body.index("Zapisz("))
            self.assertIn(result, body[frozen:body.index("}", frozen)])

    def test_rodeo(self):
        rodeo = (A / "Mistrzowie/BraxWawerZaklady.cs").read_text(encoding="utf-8")
        self.assertIn("BraxPortfel.Stac(Stawka)", rodeo)
        self.assertNotIn("BraxPortfel.Stan < Stawka", rodeo)
        self.assertIn("Rodeo.Test.v1", rodeo)
        self.assertIn("Rodeo.Zaklad.v1", rodeo)
