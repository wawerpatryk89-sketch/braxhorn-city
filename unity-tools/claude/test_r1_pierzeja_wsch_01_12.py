"""MIASTO R1 — Stary Rynek, pierzeja wschodnia nr 15–27 (1.12.2026, właściciel 16:53: „to jest te całe budynki, gdzie jest
balkon. Od tego zacznij poprawki”; 17:19: nazwy firm zmienione). Pilnujemy: szerokości z OSM, siedem kamienic z własnymi
bryłami, oficyny w podwórzach zostają generatorowi, balkon DJ na II piętrze B5, materiały w palecie, szyldy bez prawdziwych
nazw lokali, naklejki do gry wypalone."""
import importlib.util
import json
import re
import sys
import unittest
from pathlib import Path

TU = Path(__file__).resolve().parent
ROOT = TU.parents[1]
sys.path.insert(0, str(TU / "rynek_bdg")); sys.path.insert(0, str(TU / "osiedle_bdg"))


class PierzejaWschodnia(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        import rynek
        import pierzeja_wsch as PW
        cls.PW = PW
        d = rynek.wczytaj()
        cls.polys = {b["osm"]: b["poly"] for b in d["budynki"] if b["osm"] in PW.WSZYSTKIE}
        cls.U = PW.Uklad(cls.polys); cls.G = PW.granice(cls.U, cls.polys)

    def test_szerokosci_z_osm(self):
        G = self.G; w = {k: b - a for k, (a, b) in G.items()}
        self.assertEqual(len(self.polys), 6)
        self.assertAlmostEqual(self.U.L, 66.87, delta=.1)
        self.assertAlmostEqual(w["B5"], 6.86, delta=.1); self.assertAlmostEqual(w["B6"], 5.78, delta=.1); self.assertAlmostEqual(w["B7"], 13.67, delta=.1)
        self.assertAlmostEqual(sum(w[k] for k in ("B1", "B2", "B3", "B4")), 40.56, delta=.1)
        self.assertTrue(19.5 < w["B1"] < 21.0 and 6.0 < w["B2"] < 6.6 and 7.0 < w["B3"] < 7.6 and 6.3 < w["B4"] < 6.9)
        ks = list(G); self.assertEqual(ks, ["B1", "B2", "B3", "B4", "B5", "B6", "B7"])
        for a, b in zip(ks, ks[1:]): self.assertAlmostEqual(G[a][1], G[b][0], places=6)

    # 3.12: generator liter szyldów (szyldy3d.glify) używa matplotlib, którego nie ma w CI (requirements walidacji) —
    # w CI ten test się pomija; gen jest w repo, reszta testów pierzei sprawdza wynik bez generowania.
    @unittest.skipUnless(importlib.util.find_spec("matplotlib"), "brak matplotlib (szyldy3d.glify) — generator pierzei tylko lokalnie")
    def test_bryly_i_materialy(self):
        import paleta
        from kit import Siatka
        S = Siatka(); bryly, opis, U, G = self.PW.zbuduj(S, self.polys)
        grupy = {g for g, m in S.dane()}
        self.assertTrue({"pierzeja_b%d" % i for i in range(1, 8)} <= grupy)
        brak = sorted({m for g, m in S.dane() if m not in paleta.P and m not in ("okno", "okno_klatka")})
        self.assertEqual(brak, [])
        self.assertEqual(set(bryly), set(G)); self.assertTrue(all(q.is_valid and q.area > 60 for q in bryly.values()))
        # B5 (balkon) — bryła z frontem na obrysie OSM w134510002
        self.assertLess(bryly["B5"].exterior.distance(self.polys["w134510002"].centroid), 25)
        tr = sum(len(c["i"]) // 3 for c in S.dane().values())
        self.assertLess(tr, 260000, "pierzeja: za dużo trójkątów")

    def test_wysokosci_ze_zdjec(self):
        PW = self.PW
        self.assertAlmostEqual(PW.WYS_OKAPU, 11.85, delta=.2)
        kal = PW.WYS_OKAPU + (PW.GLEB["B1"] / 2 + PW.OKAP_RZAD) * PW.SPADEK_RZAD
        self.assertTrue(17.0 <= kal <= 18.0, kal)
        self.assertTrue(16.8 <= PW.H_B5 <= 17.8 and 17.0 <= PW.B6_SZCZYT <= 18.5 and 19.0 <= PW.B7_KAL <= 20.5)
        import balkon_dj
        self.assertAlmostEqual(balkon_dj.P0 + (balkon_dj.PIETRO - 1) * balkon_dj.HK, 9.4, places=6)   # II piętro B5 (drzwi od 9,45)
        src = (TU / "rynek_bdg" / "pierzeja_wsch.py").read_text(encoding="utf-8")
        self.assertIn("10.0 if i != 1 else 9.45", src)                                          # drzwi balkonowe w środkowej osi

    def test_rynek_podpina_pierzeje(self):
        src = (TU / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn("import pierzeja_wsch as PW", src)
        self.assertIn('nb.update(poly=q, nazwa="oficyna", pietra="3", oficyna=True)', src)
        self.assertIn('kub = PW_BRYLY.get("B5")', src)
        self.assertIn("and not b.get(\"oficyna\")", src)
        self.assertIn("list(PW_BRYLY.values())", src)

    def test_szyldy_bez_prawdziwych_nazw(self):
        zakazane = ("pasibus", "alior", "zahir", "chupitos", "eljazz")
        for p in (TU / "rynek_bdg" / "pierzeja_wsch.py", TU / "osiedle_bdg" / "tekstury_32a.py", TU / "osiedle_bdg" / "paleta.py"):
            t = p.read_text(encoding="utf-8").lower()
            for z in zakazane: self.assertNotIn(z, t, "%s: %s" % (p.name, z))
        self.assertEqual(self.PW.NAZWY["B1"], "BURGERBUS")

    def test_naklejki_wypalone_do_gry(self):
        import paleta
        src = ROOT / "unity-city/Assets/Source/Claude/Bydgoszcz"
        for m in ("pw_szyld_b1", "pw_szyld_b3", "pw_szyld_b4", "pw_szyld_b6", "pw_szyld_b7", "pw_szczyt_graffiti"):
            self.assertEqual(paleta.P[m]["nakl"], m + ".png")
            self.assertTrue((src / (m + ".png")).exists(), m)
            from PIL import Image
            self.assertEqual(Image.open(src / (m + ".png")).mode, "RGB")


if __name__ == "__main__":
    unittest.main()
