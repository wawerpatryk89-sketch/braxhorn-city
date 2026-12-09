"""MIASTO R1 — szkło Nowych Spichrzy przy Spichlernej i blok z apartamentami Długa 57 (9.12.2026; właściciel 19:17–19:22,
IMG_4250–4254 i IMG_3103: „złe szkło”, „to też trzeba zmienić”).

Sprawdzane: szklane skrzydło i sklepienie z tafli okien miasta (materiał okno — odbicie nieba wg Fresnela), srebrnoszara
siatka ram, Długa 57 jako blok z jasnymi pilastrami, dużymi szybami i grafitową ostatnią kondygnacją.
"""
import importlib.util
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]


@unittest.skipUnless(importlib.util.find_spec("matplotlib"), "szyldy3d (napisy 3D) wymaga matplotlib — geometria sprawdzana lokalnie")
class SpichrzeGeometria(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        from kit import Siatka
        import grodzka_brzeg as GB
        cls.GB = GB; cls.S = Siatka(); GB.spichrze(cls.S, GB.G, None, 0); cls.d = cls.S.dane()

    def test_szklo_z_tafli_okien(self):
        ok = self.d.get((self.GB.G, "okno")); self.assertIsNotNone(ok)
        v = np.array(ok["v"]); self.assertGreater(len(ok["i"]) // 3, 1500)
        self.assertGreater(v[:, 1].max(), self.GB.NS_HW + 5)                  # sklepienie też z tafli
        uv1 = np.array(ok["uv1"]); self.assertGreater(len(np.unique(np.floor(uv1[:, 0]))), 400)   # każda tafla osobno
        self.assertLess(len(self.d.get((self.GB.G, "gb_szklo"), {"i": []})["i"]) // 3, 60)       # tylko drzwi i pas klatki



class SpichrzeIDluga57(unittest.TestCase):
    def test_szyby_z_tafli_w_kodzie(self):
        src = (T / "rynek_bdg" / "grodzka_brzeg.py").read_text(encoding="utf-8")
        self.assertIn("def _tafle(", src); self.assertIn('S.quad(g, "okno", P3(ua, v0_, ya)', src)
        self.assertNotIn('F.sciana("gb_szklo", 2.3, NS_HW, otw)', src)

    def test_ramy_srebrnoszare(self):
        import paleta as P
        k = P.P["gb_rama_szkla"]["kol"]
        self.assertTrue(all(100 <= c <= 140 for c in k), k)

    def test_dluga57_blok_z_apartamentami(self):
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        for osm in ("w139614968", "w139614982"):
            i = src.index('"%s": dict(' % osm); s = src[i:i + 600]
            for k in ('tynk="k3_kamien"', 'gora_mat="k3_grafit"', 'okna=(2.9, 2.0, 2.3, .4)', 'parter_mat="k3_grafit"'):
                self.assertIn(k, s)
        self.assertNotIn('"w139710852": dict(', src)                          # Podwale 11 bez zgadywanego stylu


if __name__ == "__main__":
    unittest.main()
