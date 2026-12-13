"""MIASTO R1 — stadion żużlowy przy Sportowej (8.12.2026): okno osiedla, granice gry, tor 348 m, tekstury ze skanów."""
import importlib.util
import json
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BDG = ROOT / "unity-tools/claude/osiedle_bdg"
GRANICE = ROOT / "unity-city/Assets/Claude/Runtime/BraxMiastoGranice.cs"
MA_GEO = all(importlib.util.find_spec(m) is not None for m in ("numpy", "shapely"))


class GraniceGry(unittest.TestCase):
    def test_x0_do_sportowej_a_miasto_b_bez_zmian(self):
        g = GRANICE.read_text(encoding="utf-8")
        self.assertIn("public const float X0 = -1139.7f;", g)
        self.assertIn("public const float MiastoBX0 = -872f;", g)
        self.assertIn("StadionZ0 = 425.98f, StadionZ1 = 920.29f", g)
        # poza pasem stadionu na zachód od miasta B i Starego Rynku — teren za granicą
        for r in ("Rect.MinMaxRect(X0, Z1Miasta, OsiedleX0, StadionZ0)", "Rect.MinMaxRect(X0, Z0, MiastoBX0, 156f)",
                  "Rect.MinMaxRect(X0, StadionZ1, MiastoBX0, Z1)"):
            self.assertIn(r, g)
        self.assertAlmostEqual(-145.9 - 768 * 1.294, -1139.7, places=1)
        self.assertAlmostEqual(508.8 - 64 * 1.294, 425.98, places=2)
        self.assertAlmostEqual(508.8 + 318 * 1.294, 920.29, places=2)

    def test_oryginal_miasta_wycinany_od_miasta_b(self):
        h = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionHoryzont.cs").read_text(encoding="utf-8")
        self.assertIn('("zachod", Bx(-3000f, BraxMiastoGranice.MiastoBX0 - .3f', h)


class Paleta(unittest.TestCase):
    def test_tekstury_toru_ze_skanow(self):
        sys.path.insert(0, str(BDG))
        import paleta
        self.assertEqual(paleta.P["st_zuzel"]["tex"], "gravelly_sand")
        self.assertEqual(paleta.P["st_pas_ziemia"]["tex"], "dirt_floor")
        # 8.12 wieczór (właściciel: „nie chcę choćby jednej rzeczy bez tekstury”): każdy materiał stadionu ze skanu,
        # który pobiera build (fetch_region / fetch_polyhaven), bez pochodnych „lakier_blacha” / „blacha_rabek”
        f = (ROOT / "unity-tools/claude/fetch_region.py").read_text(encoding="utf-8")
        self.assertIn('"gravelly_sand", "dirt_floor"', f)
        for k, v in paleta.P.items():
            if not k.startswith("st_"): continue
            if k == "st_szklo":   # przezroczysta tafla z odbiciem nieba zamiast blachy
                self.assertIsNone(v["tex"])
                self.assertTrue(0 < v["przezr"] < .6 and v["szorst"] < .1)
                continue
            self.assertTrue(v.get("tex"), k)
            self.assertNotIn(v["tex"], ("lakier_blacha", "blacha_rabek"), k)
            if v["tex"] != "grass004": self.assertIn('"%s"' % v["tex"], f, k)

    def test_bez_rysowanych_banerow_marketu(self):
        # 8.12 03:01 („samochodziki, kwadraty”): bez rysowanych banerów. 9.12 („ma być sztos”, Street View 10.2025): banery
        # frontu wracają jako zdjęcia towaru (skany Poly Haven, banery_market.py); rysunki z tekstury_32a usunięte
        o = (BDG / "ogolny.py").read_text(encoding="utf-8")
        for s in ('"plakat_%d"', '"baner_%d"'):
            self.assertNotIn(s, o)
        self.assertNotIn("def banery_front", (BDG / "tekstury_32a.py").read_text(encoding="utf-8"))
        self.assertIn("produkt(K, ", (BDG / "banery_market.py").read_text(encoding="utf-8"))


@unittest.skipUnless(MA_GEO, "brak numpy/shapely")
class Tor(unittest.TestCase):
    def setUp(self):
        sys.path.insert(0, str(BDG))

    def test_okno_obejmuje_stadion(self):
        import teren
        from shapely.geometry import Point
        self.assertEqual(teren.OKNO.bounds[0], -768.0)
        for p in ((-631.9, 199.9), (-715.0, 195.0), (-640.0, 312.0), (-516.0, 252.0)):
            self.assertTrue(teren.OKNO.contains(Point(*p)), p)
        self.assertFalse(teren.OKNO.contains(Point(-500.0, 310.0)))          # Stary Rynek (szew z 300 m)

    def test_tor_348_m_z_nachyleniem(self):
        import stadion
        from shapely.geometry import Polygon
        W, Z, yz = stadion.tor_pierscienie()
        self.assertAlmostEqual(Polygon(W).buffer(1., 64).length, 348.0, delta=.02)
        self.assertAlmostEqual(yz.max(), stadion.Y_TOR + 14.7 * .065, delta=.001)
        self.assertAlmostEqual(yz.min(), stadion.Y_TOR + 12 * .04, delta=.001)

    def test_dane_osm_stadionu(self):
        d = json.loads((BDG / "dane/osiedle_osm_stadion.json").read_text(encoding="utf-8"))
        ids = {x["osm"] for k in ("budynki", "ulice", "tereny") for x in d[k]}
        for i in ("w181838623", "w1159341967", "w128527111", "w128463611", "w128527110", "w129806028"):
            self.assertIn(i, ids)
        self.assertIn("ODbL", d["zrodlo"])



@unittest.skipUnless(MA_GEO, "brak numpy/shapely")
class StadionZeZdjec(unittest.TestCase):
    """8.12 wieczór: przebudowa wg IMG_3941–3945 i internetu (park maszyn pod trybuną B, sześć masztów, hala łukowa)."""
    def test_park_otwarty_w_strone_toru(self):
        sys.path.insert(0, str(BDG))
        import stadion
        import numpy as np
        gen = BDG / "gen"
        punkty = json.loads((gen / "osiedle_punkty.json").read_text(encoding="utf-8"))
        opis = json.loads((gen / "osiedle_opis.json").read_text(encoding="utf-8"))["stadion"]
        self.assertEqual(opis["park_maszyn"]["otwartych"], 20)
        self.assertEqual(opis["trybuna_wschodnia"]["napis"], "BYDGOSZCZ")
        self.assertGreater(opis["trybuna_glowna"]["wejscie"]["wysokosc_m"], 2.1)
        for x, z, dx, dz, _, kolor, numer in punkty["zuzel_motory"]:
            self.assertLess(np.dot([dx, dz], stadion.OS_B), -.99, numer)
            self.assertTrue(56.1 < stadion.lok([x, z])[1] < 62.3)
            self.assertTrue(any(np.hypot(x - l[0], z - l[2]) < 1.2 for l in punkty["swiatla"]), numer)
            self.assertTrue((ROOT / "unity-city/Assets/Source/Claude/Zuzel/numery" / f"nr_{numer:02d}.png").is_file())

    def test_bez_linii_boiska_i_z_parkiem_pod_trybuna_b(self):
        src = (BDG / "stadion.py").read_text(encoding="utf-8")
        self.assertNotIn("st_linia_boiska", src)
        self.assertIn("def garaze(", src); self.assertIn("def namiot(", src); self.assertIn("def dach_lukowy(", src)
        opis = json.loads((BDG / "gen/osiedle_opis.json").read_text(encoding="utf-8"))["stadion"]
        self.assertGreaterEqual(opis["park_maszyn"]["boksow"], 20)
        self.assertEqual(opis["masztow"], 6)
        self.assertGreaterEqual(opis["drzew_wokol"], 100)
        self.assertGreaterEqual(opis["trybuna_glowna"]["budynek"]["dach_y"], 16.0)


if __name__ == "__main__":
    unittest.main()
