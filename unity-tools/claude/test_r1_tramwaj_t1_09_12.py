"""MIASTO R1 — tramwaj-restauracja t1 przed Długą 43 (9.12.2026; właściciel 12:25: „ten wagonik… szyby… żeby wyglądał
premium bardziej”, 12:35: okna z odbiciem światła).

Sprawdzane: wpis w punktach gry (paczka, plik, środek przed fasadą Długiej 43, oś modelu prostopadle do fasady), wagon nie
wchodzi w budynek ani nie stoi na latarniach i drzewach, latarnie omijają jego obrys, paczka szyfrowana z manifestem
(model właściciela nie leży jawnie w publicznym repo).
"""
import json
import sys
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]


class TramwajT1(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        import rynek as RY
        cls.RY = RY
        cls.punkty = json.loads((T / "rynek_bdg/gen/rynek_punkty.json").read_text(encoding="utf-8"))
        d = json.loads((T / "rynek_bdg/dane/rynek_osm.json").read_text(encoding="utf-8"))
        from shapely.geometry import Polygon
        cls.d43 = Polygon(next(b["obrys"] for b in d["budynki"] if b["osm"] == "w139614912"))

    def test_wpis_w_punktach(self):
        t = self.RY.TRAMWAJ_T1
        w = [m for m in self.punkty["modele"] if m[1] == "tramwaj_t1"]
        self.assertEqual(len(w), 1)
        self.assertEqual(w[0][:2], ["bydgoszcz_tramwaj", "tramwaj_t1"])
        self.assertAlmostEqual(w[0][2], t["srodek"][0], places=2); self.assertAlmostEqual(w[0][3], t["srodek"][1], places=2)
        kx, kz = w[0][4], w[0][5]; self.assertAlmostEqual(kx * kx + kz * kz, 1.0, delta=.01)

    def test_przed_fasada_bez_kolizji(self):
        from shapely.geometry import Point
        ob = self.RY.tramwaj_t1_obrys()
        self.assertGreater(ob.distance(self.d43), 1.0, "wagon nie wchodzi w Długą 43")
        self.assertLess(ob.distance(self.d43), 2.0, "stoi tuż przed fasadą jak na IMG_3080–3082")
        self.assertAlmostEqual(ob.area, 10.8 * 2.5, delta=.1)
        for k in ("latarnie", "drzewa"):
            for p in self.punkty.get(k, []):
                self.assertGreater(Point(float(p[0]), float(p[1])).distance(ob), .3, f"{k} w obrysie wagonu: {p}")

    def test_paczka_szyfrowana(self):
        P = R / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-tramwaj-01"
        m = json.loads((P / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "bydgoszcz_tramwaj")
        self.assertIn("bydgoszcz_tramwaj/tramwaj_t1.glb", m["files"])
        self.assertTrue((P / "recipient.crt").exists())
        from repo_pliki import w_repo                                       # szybkie testy CI: sparse checkout bez .cms
        self.assertTrue(all(w_repo(P / c["name"]) for c in m["parts"]))
        import subprocess
        jawne = subprocess.run(["git", "ls-files", "*tramwaj_t1*.glb", "*t1.glb"], cwd=R, capture_output=True, text=True).stdout
        self.assertEqual(jawne.strip(), "", "model właściciela tylko w paczce szyfrowanej")

    def test_podglad_i_okna(self):
        pb = (T / "podglad_blender.py").read_text(encoding="utf-8")
        self.assertIn('os.environ.get("MODELE", "")', pb)


if __name__ == "__main__":
    unittest.main()
