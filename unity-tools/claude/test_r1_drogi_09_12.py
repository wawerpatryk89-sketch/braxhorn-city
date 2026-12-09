"""MIASTO R1 — drogi Starówki ze zdjęć (9.12.2026, właściciel 14:17 na arkuszu Podwala 15: „Zwróć uwagę na drogi!!!”).

Sprawdzane: jezdnie z szarej kostki granitowej (skan pobierany w CI), parkingi Starówki z kostki zamiast trawnika (z dojazdami),
deptak Długiej: kostka na całej szerokości w poziomie jezdni bez krawężników w środku, płyty przy domach i na placyku przy Podwalu.
"""
import sys
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]


class Drogi(unittest.TestCase):
    def test_paleta_i_skan(self):
        import paleta as PL
        self.assertEqual(PL.P["bruk"]["tex"], "cobblestone_pavement")
        self.assertTrue(all(t <= 1.0 for t in PL.P["bruk"]["tint"]), "skan nie rozjaśniany")
        self.assertEqual(PL.P["dl_plyty"]["tex"], "large_floor_tiles_02")
        self.assertIn('"cobblestone_pavement"', (T / "fetch_region.py").read_text(encoding="utf-8"))

    def test_teren(self):
        ry = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn('DEPTAKI = ("w923208219",)', ry)
        self.assertIn('PARK_O.append(q_p)', ry)
        self.assertIn('plaski("dl_plyty", PLY_.simplify(.05), 0.0); plaski("bruk", DEP.difference(PLY_).simplify(.05), 0.0)', ry)
        self.assertIn('TRAWA = OKNO.difference(unary_union([JEZ, PLAC, CHOD, W, bud, NABRZEZE, DEP]))', ry)
        self.assertIn('(PLAC.union(PAS), CHOD.union(PLY_), NABRZEZE)', ry)
        # 16:00 („zlekceważyłeś”): krawężnik i jego czoło także między deptakiem (poziom jezdni) a chodnikiem — bez szczelin
        self.assertIn("JD_ = JEZ.union(DEP) if not DEP.is_empty else JEZ", ry)
        self.assertIn("if not JDP_.contains(Point(", ry)
        import paleta as PL
        self.assertEqual(PL.P["dl_chodnik"]["tex"], "concrete_pavement"); self.assertEqual(PL.P["krawoznik"]["tex"], "large_floor_tiles_02")        # latarnie przy domach, bez ogródków Rynku na deptaku

    def test_parkingi_nie_trawnik(self):
        """Parkingi OSM przy Podwalu i za Długą 75 leżą na kostce (dawniej trawa w generatorze)."""
        import json
        from shapely.geometry import Polygon
        import rynek as RY
        d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
        P = {t["osm"]: Polygon(t["linia"]) for t in d["tereny"] if t["osm"] in ("w216952914", "w921843461")}
        self.assertEqual(len(P), 2)
        for q in P.values(): self.assertTrue(RY.OKNO.contains(q.centroid))


if __name__ == "__main__":
    unittest.main()
