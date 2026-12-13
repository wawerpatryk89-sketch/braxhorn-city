"""MIASTO R1 — kolumny BRAXHORN AUDIO właściciela na imprezie (balkon z DJ-em) i na torze żużlowym, naprawa muzyki za DJ-em.

10.12.2026, 04:52–05:27 właściciel: „Tu masz głośniki… te są lepsze… Duże, mniejsze, różne. Porozwieszaj ładnie… mają membrany
funkcjonować w rytm muzyki… ma być głośniej”; „na DJ-ce już nie słychać muzyki… DJ-kę trzeba poprawić”; „Ty masz zrobić tylko
głośniki na imprezę. Naprawić DJ-a, bo za DJ-em nie słychać muzyki. Głośniki na torze.”
"""
import json
import unittest
from pathlib import Path

import numpy as np

T = Path(__file__).resolve().parent
R = T.parents[1]


class Glosniki(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ry = json.loads((T / "rynek_bdg/gen/rynek_punkty.json").read_text(encoding="utf-8"))
        cls.os = json.loads((T / "osiedle_bdg/gen/osiedle_punkty.json").read_text(encoding="utf-8"))

    def test_paczka_szyfrowana_bez_jawnych_modeli(self):
        d = R / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-glosniki-01"
        man = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(man["target"], "bydgoszcz_glosniki")
        for f in ("pulse_1200", "thunder_xl", "stage_1800"):
            self.assertIn("bydgoszcz_glosniki/%s.glb" % f, man["files"])
        self.assertFalse(list(d.glob("*.glb")))                                   # repo publiczne: nic jawnego od właściciela
        od = (T / "odchudzanie_modeli.py").read_text(encoding="utf-8")
        for f in ("pulse_1200", "thunder_xl", "stage_1800"):
            self.assertIn('"Source/Prywatne/Miasto/bydgoszcz_glosniki/%s.glb"' % f, od)

    def test_impreza_na_balkonie_rozne_kolumny(self):
        g = [w for w in self.ry["glosniki"] if w[8] == "balkon"]
        pliki = [w[0] for w in g]
        self.assertEqual(pliki.count("pulse_1200"), 2)                             # na balkonie przy konsolecie
        self.assertEqual(pliki.count("stage_1800"), 2); self.assertEqual(pliki.count("thunder_xl"), 2)   # stosy na placu
        bal = [w for w in g if w[0] == "pulse_1200"]
        self.assertTrue(all(w[7] == 0 and w[2] > 8.0 for w in bal))               # balkon II piętra (+9,4)
        stos = [w for w in g if w[0] != "pulse_1200"]
        self.assertTrue(all(w[7] == 1 for w in stos))
        th = [w for w in stos if w[0] == "thunder_xl"]
        self.assertTrue(all(abs(w[2] - 1.04) < .01 for w in th))                  # THUNDER na STAGE (1,037 m)
        for w in g:
            self.assertAlmostEqual(w[4] ** 2 + w[5] ** 2, 1.0, places=2)

    def test_muzyka_za_dj_em_i_glosniej(self):
        m = self.ry["muzyka"][0]
        x0, z0, x1, z1, wys, glos = m[1:7]
        self.assertGreaterEqual(glos, .9)                                          # „ma być głośniej”
        for w in [w for w in self.ry["glosniki"] if w[0] == "pulse_1200"]:
            self.assertTrue(x0 <= w[1] <= x1 and z0 <= w[3] <= z1)                # balkon i DJ w sali muzyki (pełne pasmo)
            self.assertLess(w[2], wys)
        # sala sięga za lico kamienicy (za DJ-em) — normalna balkonu z wpisu (ostatnie dwa pola)
        nx, nz = m[-2], m[-1]
        gl = np.array([m[7], m[9]]); naroza = [np.array(p) for p in ((x0, z0), (x0, z1), (x1, z0), (x1, z1))]
        self.assertLess(min(float((p - gl) @ np.array([nx, nz])) for p in naroza), -1.0)

    def test_glosniki_na_masztach_toru(self):
        g = [w for w in self.os.get("glosniki", []) if w[8] == "tor"]
        self.assertEqual(len(g), 6)
        self.assertTrue(all(w[0] == "thunder_xl" and w[2] == 8.0 and w[6] == 12.0 and w[7] == 1 for w in g))

    def test_kod_gry(self):
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1Glosniki.cs").read_text(encoding="utf-8")
        self.assertIn('Paczka = "bydgoszcz_glosniki"', cs)
        self.assertIn('StartsWith("MEMBRANE"', cs); self.assertIn("SetStaticEditorFlags(t.gameObject, 0)", cs)
        self.assertIn("AddComponent<BraxMembrany>()", cs); self.assertIn("kv.Key.glosniki = l.ToArray()", cs)
        by = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertLess(by.index("Muzyka(root, Swiat, punkty, maty, katalogSiatek)"), by.index("BraxR1Glosniki.Postaw(root, Swiat, punkty)"))
        rt = (R / "unity-city/Assets/Claude/Runtime/BraxMembrany.cs").read_text(encoding="utf-8")
        self.assertIn("GetSpectrumData", rt); self.assertIn("Vector3.forward * (skok * poziom)", rt)


    def test_elektronika_w_rtv_bez_konsoli(self):
        # 10.12 05:44 „tu masz jakąś elektronikę” → sklep RTV·GSM w pasażu; 05:27: konsola tylko do Miasta Mistrzów
        import re
        d = R / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-elektronika-01"
        man = json.loads((d / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(man["target"], "bydgoszcz_elektronika"); self.assertFalse(list(d.glob("*.glb")))
        pliki = {k.split("/")[-1][:-4] for k in man["files"] if k.startswith("bydgoszcz_elektronika/") and k.endswith(".glb")}
        self.assertFalse({"play_console", "play_controller"} & pliki)
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxSupermarket.cs").read_text(encoding="utf-8")
        tw = re.findall(r'\("([a-z_0-9]+)", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f, (-?[\d.]+)f\)', cs[cs.index("RtvTowar ="):cs.index("PaczkaElektroniki =")])
        self.assertGreaterEqual(len(tw), 25)
        self.assertTrue({p for p, *_ in tw} <= pliki)
        sys_ = __import__("sys"); sys_.path.insert(0, str(T / "osiedle_bdg")); import ogolny as og
        s0, s1 = [(x[1], x[2]) for x in og.PASAZ_SKLEPY if x[0] == "rtv"][0]
        for p, u, dd, y, _ in tw:
            self.assertTrue(s0 < float(dd) < s1, p); self.assertTrue(1.88 < float(u) < 9.35, p)   # w lokalu RTV
        self.assertIn("RtvPasazu(root.transform, front, yaw)", cs)
        gt = (R / "unity-city/Assets/Editor/Claude/BraxClaudeGlbTekstury.cs").read_text(encoding="utf-8")
        # R1 kończy obsługę Androida przed dawnym ograniczeniem pozostałych platform.
        self.assertRegex(gt, r"UstawModelR1\(t\);\s*continue;[\s\S]*?ps.maxTextureSize = 512;")
        self.assertIn('if (assetPath.Contains("/bydgoszcz_elektronika/")) ps.maxTextureSize = 512;', gt)


if __name__ == "__main__":
    unittest.main()
