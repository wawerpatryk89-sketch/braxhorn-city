"""MIASTO R1 — Stary Rynek: szerokości i zakończenia ulic (9.12.2026, właściciel 20:12: „1,5 auta na pas”, „nie może być,
że droga idzie prosto i płot, i koniec”).

Sprawdzane: ulice dwukierunkowe ≥ 5,4 m z korytarza, jednokierunkowe (OSM oneway) jeden pas ≥ 3,5 m; zawrotka R 6 m
na ślepym końcu ulicy lokalnej przy granicy, 1,5 m przed płotem; ulica biegnąca wzdłuż granicy i ulice główne bez zmian;
raport zakończeń w rynek_opis.json.
"""
import importlib.util
import json
import sys
import unittest
from pathlib import Path

TU = Path(__file__).resolve().parent
sys.path.insert(0, str(TU / "rynek_bdg"))
MA_SHAPELY = importlib.util.find_spec("shapely") is not None and importlib.util.find_spec("numpy") is not None


class RynekSzerKonce(unittest.TestCase):
    def setUp(self):
        self.dk = (TU / "rynek_bdg/drogi_korytarz.py").read_text(encoding="utf-8")
        self.r = (TU / "rynek_bdg/rynek.py").read_text(encoding="utf-8")

    def test_minima(self):
        self.assertIn('SZER_MIN = {"residential": 5.4, "living_street": 4.2, "unclassified": 5.4, "service": 3.5}', self.dk)
        self.assertIn("SZER_JEDEN_PAS = 3.5", self.dk)
        self.assertIn('jedno=u.get("jednokier") in ("yes", "-1")', self.r)

    def test_podpiete_w_generatorze(self):
        self.assertIn("JEZ, zaw_, rap_, pasy_ = DK.zakoncz(JEZ, OKNO, d[\"ulice\"], Y_SZEW, KONCE_OSIEDLA, bud, W, glowne=True)", self.r)
        self.assertIn("ln = ln.difference(PASY_ZAKONCZEN[0].buffer(.5))", self.r)
        self.assertIn("lacznik(d, konce); KONCE_OSIEDLA[:] = konce", self.r)

    def test_raport_w_opisie(self):
        o = json.loads((TU / "rynek_bdg/gen/rynek_opis.json").read_text(encoding="utf-8"))
        z = o.get("zakonczenia", [])
        self.assertGreaterEqual(len(z), 8)
        rodzaje = ("zawrotka", "koniec zaokrąglony", "wylot zdjęty do skrzyżowania", "koniec odsunięty od granicy")
        self.assertTrue(all(r[2] in rodzaje for r in z))
        self.assertTrue(any(r[1] == "Jagiellońska" for r in z))                     # ulice główne też (9.12, 21:49)
        os_ = json.loads((TU / "osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8")).get("zakonczenia", [])
        self.assertGreaterEqual(len(os_), 8)
        self.assertTrue(all(r[2] in rodzaje for r in os_))

    @unittest.skipUnless(MA_SHAPELY, "brak shapely")
    def test_zawrotka_geometria(self):
        import drogi_korytarz as DK
        from shapely.geometry import LineString, box, Polygon
        okno = box(0, 0, 100, 100)
        ulice = [{"osm": "a", "klasa": "residential", "linia": [[50, 20], [50, 100]]},
                 {"osm": "b", "klasa": "service", "linia": [[0, 60], [30, 98], [100, 98.5]]},
                 {"osm": "c", "klasa": "secondary", "linia": [[80, 20], [80, 100]]}]
        J = LineString([(50, 20), (50, 100)]).buffer(2.7, cap_style=2).union(LineString([(80, 20), (80, 100)]).buffer(3.5, cap_style=2))
        J2, zaw, rap, pasy = DK.zakoncz(J.intersection(okno), okno, ulice, -999.0, [], Polygon())
        self.assertEqual([r[0] for r in rap], ["a"])                                  # główna „c” bez glowne=True — bez zmian
        self.assertEqual(rap[0][2], "zawrotka")
        self.assertLess(J2.intersection(box(35, 0, 65, 100)).bounds[3], 100 - DK.ODSUNIECIE + .05)                     # jezdnia „a” nie dochodzi do płotu
        self.assertAlmostEqual(J2.intersection(box(70, 90, 90, 100)).area, J.intersection(box(70, 90, 90, 100)).area, delta=.5)  # główna bez zmian
        self.assertGreater(J2.intersection(box(40, 85, 60, 100)).area, 3.14 * 36 * .9)   # zawrotka R 6 m


if __name__ == "__main__":
    unittest.main()
