"""MIASTO R1 — żużel: kierownica się kręci; szyld „BDG KLUB ŻUŻLOWY” na stadionie.

9.12.2026, 04:17–04:19 właściciel: „Motory kręcą kierownicą?”, „Kurwa kierownica ma się kręcić to chyba proste”; 04:55:
„Szyld BDG klub Żużlowy”.
"""
import json
import math
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path.insert(0, str(T / "zuzel")); sys.path.insert(0, str(T / "osiedle_bdg"))


class Kierownica(unittest.TestCase):
    def test_prostowanie_przodu(self):
        import skret as S
        # sztuczny przód: kierownica (rura w poprzek nad 33 cm) skręcona o 60° wokół pionu przez swój środek, widelec o 40° wokół osi skrętu
        cf = np.array([-.75, -.38, 0.0]); H = np.array([-.48, .40, 0.0])
        bar = np.array([[-.48, .40, z] for z in np.linspace(-.5, .5, 41)])
        fork = np.array([[-.75 + .27 * t, -.38 + .78 * t, dz] for t in np.linspace(0, .9, 30) for dz in (-.07, .07)])
        d = (H - cf) / np.linalg.norm(H - cf)
        bar_s = (bar - H) @ S.obrot(np.array([0, 1.0, 0]), math.radians(60)).T + H
        fork_s = (fork - cf) @ S.obrot(d, math.radians(40)).T + cf
        af_s = S.obrot(d, math.radians(40)) @ np.array([0, 0, 1.0]); af_s[1] = 0; af_s /= np.linalg.norm(af_s)
        rama = np.array([[x, 0.0, 0.0] for x in np.linspace(-.2, .9, 30)])
        v = np.concatenate([bar_s, fork_s, rama])
        w, przod, gora, d2, _, _, katy = S.wyprostuj(v, cf, af_s)
        self.assertTrue(przod[:len(bar) + len(fork)].all()); self.assertFalse(przod[-len(rama):].any())
        self.assertLess(np.abs(w[:len(bar), 0] - H[0]).max(), .01)                    # kierownica znów w poprzek
        self.assertLess(np.abs(w[:len(bar), 1] - H[1]).max(), .01)                    # i pozioma
        self.assertAlmostEqual(abs(katy[0]), 60, delta=1.0)
        self.assertTrue(np.allclose(w[-len(rama):], rama))                           # rama nietknięta

    def test_pliki_i_paczka(self):
        from repo_pliki import w_repo
        ust = json.loads((R / "unity-city/Assets/Source/Claude/Zuzel/zuzel_ustawienie.json").read_text(encoding="utf-8"))
        pk = R / "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-zuzel-skret-01"
        man = json.loads((pk / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(man["target"], "bydgoszcz_zuzel_skret")
        self.assertEqual(sorted(f for f in man["files"] if f.endswith(".glb")),
                         ["bydgoszcz_zuzel_skret/motor_%s.glb" % k for k in ("czerwony", "niebieski", "zielony", "zolty")])
        for cz in man["parts"]: self.assertTrue(w_repo(pk / cz["name"]), cz["name"])
        for kol, m in ust["motory"].items():
            self.assertIn("os_skretu", m)
            j = _json_glb(R / ("unity-city/Assets/Source/Claude/Zuzel/zuzel_kola_%s.glb" % kol))
            w = next(n for n in j["nodes"] if n["name"] == "os_skretu")
            M = np.array(w["matrix"]).reshape(4, 4).T
            self.assertTrue(np.allclose(M[:3, 1], m["os_skretu"], atol=1e-4))         # oś Y zawiasu = oś skrętu
            self.assertTrue(np.allclose(M[:3, 3], m["os_przod"], atol=1e-4))          # w środku osi przedniego koła
            self.assertNotIn("mesh", w)

    def test_gra(self):
        z = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1Zuzel.cs").read_text(encoding="utf-8")
        v = (R / "unity-city/Assets/Claude/BraxVessel.cs").read_text(encoding="utf-8")
        self.assertIn('public const string PaczkaSkret = "bydgoszcz_zuzel_skret";', z)
        self.assertIn('var osS = Znajdz(k.transform, "os_skretu"); var przodM = skretna ? Znajdz(m.transform, "przod") : null;', z)
        for x in ("przodM.SetParent(zawias, true);", "if (v.kolP) v.kolP.SetParent(zawias, true);", "if (tab) tab.SetParent(zawias, true);", "v.przod = zawias;"):
            self.assertIn(x, z)
        self.assertLess(z.index("v.kolP = Os(kp"), z.index("if (v.kolP) v.kolP.SetParent(zawias, true);"))
        # kontra w ślizgu: kierownica przeciwnie do ślizgu tyłu, do 45°
        self.assertIn("float celSkretu = zuzel ? Mathf.Clamp(-Slizg * .85f + move.x * 30f * Mathf.Lerp(1f, .3f, v01), -45f, 45f)", v)
        self.assertIn("przod.localRotation = Quaternion.AngleAxis(skretS, Vector3.up);", v)


def _json_glb(p):
    import struct
    with open(p, "rb") as plik:
        d = plik.read()
    jl = struct.unpack_from("<I", d, 12)[0]
    return json.loads(d[20:20 + jl])


class Szyld(unittest.TestCase):
    def test_szyld_klubu(self):
        import paleta
        from PIL import Image
        for m, (w, h) in (("st_baner_klub", (2400, 390)), ("st_szyld_klub", (1920, 420))):
            self.assertEqual(paleta.P[m]["nakl"], m + ".png")
            self.assertEqual(Image.open(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / (m + ".png")).size, (w, h))
            self.assertEqual(Image.open(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / (m + ".png")).mode, "RGB")
        src = (T / "osiedle_bdg/tekstury_32a.py").read_text(encoding="utf-8")
        self.assertIn('napis("BDG KLUB ŻUŻLOWY", BOLD,', src)
        o = json.loads((T / "osiedle_bdg/gen/osiedle_opis.json").read_text(encoding="utf-8"))
        tekst = json.dumps(o, ensure_ascii=False)
        self.assertIn('"szyld": {"tekst": "BDG KLUB ŻUŻLOWY", "baner_dachu_m": [16.0, 2.6], "szyld_pawilonu_m": [6.4, 1.4]}', tekst)


if __name__ == "__main__":
    unittest.main()
