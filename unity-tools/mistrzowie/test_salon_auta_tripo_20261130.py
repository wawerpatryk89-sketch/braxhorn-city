"""Owner 30.11.2026 22:58-23:11, his new cars for the salon's gallery (Tripo bodies of 150 000 triangles without wheels):
"150 000 trójkątów … poniżej to się auta psują. Ty musisz jakieś LOD-y zrobić", "trzeba szyby chyba wymienić, są czarne.
Koła trzeba dorobić i pomalować je. Ładny lakier, żeby był. I znaczek nasz dorobić", "Tylko odnowić je i koło dać". The
tool (auta_tripo.py: arches measured, glass and lacquer in the atlas), the far LOD, the encrypted pack, the game's code
wheels and badge. Static checks, no Unity."""
import json
import re
import sys
import unittest
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
sys.dont_write_bytecode = True
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie/salon"))
import auta_tripo as T  # noqa: E402

SRC = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
FK = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsFelgiKod.cs").read_text(encoding="utf-8")
LOD = (ROOT / "unity-tools/mistrzowie/salon/auta_tripo_lod.mjs").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-salon-auta-02"
KEYS = ("titan_bx10015", "storm_bx10016", "hyper_bx10017")


def nadwozie():
    """a body's side skins with two arches cut out and their recessed tubs (unit length, y up, front +z)"""
    zz, yy = np.meshgrid(np.arange(-.5, .5001, .003), np.arange(0, .2501, .003))
    z, y = zz.ravel(), yy.ravel()
    luki = [(-.30, .05, .08), (.31, .055, .075)]
    w = np.zeros(len(z), bool)
    for cz, cy, r in luki:
        w |= (z - cz) ** 2 + (y - cy) ** 2 < r * r
    pts = []
    for s in (1, -1):
        pts.append(np.c_[np.full((~w).sum(), .2 * s), y[~w], z[~w]])       # the outer skin
        pts.append(np.c_[np.full(w.sum(), .11 * s), y[w], z[w]])           # the tubs, 9 cm in
    return np.vstack(pts), luki


class Narzedzie(unittest.TestCase):
    def test_arches_measured_from_the_mesh(self):
        P, luki = nadwozie()
        tyl, przod = T.kola(P)
        for got, (cz, cy, r) in ((tyl, luki[0]), (przod, luki[1])):
            self.assertAlmostEqual(got[0], cz, delta=.008); self.assertAlmostEqual(got[1], cy, delta=.02); self.assertAlmostEqual(got[2], r, delta=.015)   # (the fit takes the arch's upper part, on this coarse grid)
            self.assertAlmostEqual(got[3], .2, delta=.01)                      # the lip: the skin's x over the arch
        # a body without arches: no guess
        zz, yy = np.meshgrid(np.arange(-.5, .5001, .004), np.arange(0, .2501, .004))
        gladkie = np.vstack([np.c_[np.full(zz.size, .2 * s), yy.ravel(), zz.ravel()] for s in (1, -1)])
        with self.assertRaises(SystemExit):
            T.kola(gladkie)

    def test_his_mesh_stays_the_glass_and_the_lacquer_in_the_atlas(self):
        tool = (ROOT / "unity-tools/mistrzowie/salon/auta_tripo.py").read_text(encoding="utf-8")
        # LOD0 = every one of his triangles ("poniżej to się auta psują"): the tool writes his indices as they are
        self.assertIn('zapisz_glb(out / (a.key + ".glb"), P2, car["N"], car["UV"], car["I"],', tool)
        self.assertNotIn("simplif", tool.split('"""', 2)[2])
        # a full metal has no colour without reflections (his windows and paint black in the game): the metal to a third,
        # the glass no metal at all, smooth; the paint a clear coat's roughness
        self.assertLessEqual(T.METAL, .4); self.assertLessEqual(T.GLASS_ROUGH, .12); self.assertLessEqual(T.PAINT_ROUGH, .3)
        self.assertIn("metal = metal * (1 - g)", tool)
        # the glass (owner 23:43 on the first, dark painted panes with torn edges: "jakie one mają czarne szyby? No, tak
        # nie może być"): by default HIS picture of the glass, its darks opened and evened to one light blue-grey pane
        # with a soft mask - no pane painted over the triangles; black seals stay black
        self.assertIn('def tekstury(car, mg, wyglad="obraz"):', tool)
        self.assertIn('ap.add_argument("--glass-look", choices=("obraz", "jasne", "dymne"), default="obraz"', tool)
        self.assertTrue(.4 <= T.EVEN <= .8)
        self.assertIn("u = EVEN * np.clip((lum - .06) / .14, 0, 1)", tool)
        pane = [float(v) for v in re.search(r"np\.array\(\[([0-9., ]+)\]\) \* \.7\) \* \(\.86", tool).group(1).split(",")]
        self.assertGreater(min(pane), .4); self.assertGreater(pane[2], pane[0])
        self.assertIn("ImageFilter.GaussianBlur(1.6)", tool)
        # the painted panes (kept as options) not black either: the darkest tone a visible blue-grey, lighter to the top
        m = re.search(r"dol, gora = \(np\.array\(\[([0-9., ]+)\]\), np\.array\(\[([0-9., ]+)\]\)\) if wyglad == \"dymne\"", tool)
        dol = [float(v) for v in m.group(1).split(",")]; gora = [float(v) for v in m.group(2).split(",")]
        self.assertGreater(min(dol), .04); self.assertGreater(min(gora), .2); self.assertGreater(dol[2], dol[0]); self.assertGreater(gora[2], gora[0])
        # the tyre in the arch with a gap, the body on its wheels (a clearance), one tyre size on both axles
        self.assertTrue(.9 <= T.TYRE_GAP <= .97)
        self.assertIn("przeswit=round(float(max(0.0, r - cy) * L), 3)", tool)

    def test_far_lod_about_a_fifth(self):
        m = re.search(r"export const LOD1_RATIO = ([0-9.]+), LOD1_ERROR = ([0-9.]+);", LOD)
        self.assertTrue(.15 <= float(m.group(1)) <= .25); self.assertLessEqual(float(m.group(2)), .006)
        self.assertIn("path.join(out, key + '_lod1.glb')", LOD)


class Paczka(unittest.TestCase):
    def test_encrypted_pack_with_his_originals(self):
        m = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "pojazdy_salon_02")
        for k in KEYS:
            self.assertIn("pojazdy_salon_02/%s.glb" % k, m["files"]); self.assertIn("pojazdy_salon_02/%s_lod1.glb" % k, m["files"])
            tex = [f for f in m["files"] if f.startswith("pojazdy_salon_02/_tekstury/%s/" % k)]
            self.assertEqual(len(tex), 3)                                      # one copy of the three maps for LOD0 and LOD1
            self.assertEqual(sum("__lin" in f for f in tex), 2)                # the data maps (normal, roughness / metal) linear
        self.assertIn("pojazdy_salon_02/katalog.json", m["files"])
        # his four files as he sent them (he deletes his own copies), the unused roadster among them
        oryg = [f for f in m["files"] if f.startswith("oryginal/") and f.endswith(".glb")]
        self.assertEqual(len(oryg), 4); self.assertEqual(sum("NIEUZYTY" in f for f in oryg), 1)
        # the repository is public: only the encrypted parts, nothing of his in the clear
        self.assertEqual(sorted(p.name for p in PACK.iterdir()), ["manifest.json", "part-000.cms", "recipient.crt", "recipient.pem.enc"])
        self.assertEqual(sum(p["bytes"] for p in m["parts"]), (PACK / "part-000.cms").stat().st_size)
        self.assertFalse(list((ROOT / "unity-city/Assets/Source").rglob("pojazdy_salon_02")))
        # the shop packs' installer stages every braxhorn-sklep-* pack by its target
        inst = (ROOT / "unity-tools/sklep/install_sklep_modele.py").read_text(encoding="utf-8")
        self.assertIn('packs.glob("braxhorn-sklep-*")', inst)


class Gra(unittest.TestCase):
    def auta(self):
        wynik = {}
        for m in re.finditer(r'new Auto \{ plik = "(\w+)", paczka = PaczkaAut2, nazwa = "([^"]+)", dlugosc = ([0-9.]+)f, x = ([0-9.]+)f, z = ([0-9.]+)f, yaw = (-?[0-9.]+)f, pietro = true,\s*'
                             r'osP = ([0-9.]+)f, osT = (-[0-9.]+)f, kolaX = ([0-9.]+)f, kolaR = ([0-9.]+)f, kolaS = ([0-9.]+)f, przeswit = ([0-9.]+)f, felga = (\d+), cal = (\d+),\s*'
                             r'znaczek = new Vector3\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\), znaczekN = new Vector3\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)', SRC):
            wynik[m.group(1)] = [m.group(2)] + [float(v) for v in m.groups()[2:]]
        return wynik

    def test_three_bodies_on_the_gallerys_plinths_on_code_wheels(self):
        auta = self.auta()
        self.assertEqual(sorted(auta), sorted(KEYS))
        self.assertIn('public const string PaczkaAut2 = "pojazdy_salon_02";', SRC)
        miejsca = re.findall(r"\(([0-9.]+)f, ([0-9.]+)f, (-?[0-9.]+)f\)", re.search(r"MiejscaPietra = \{ (.+?) \};", SRC).group(1))
        wzory = len(re.findall(r"new Wzor \{ nazwa = ", FK)); cale = [int(v) for v in re.search(r"Cale = \{ ([0-9, ]+) \}", SRC).group(1).split(",")]
        zajete = set()
        for k, (nazwa, dl, x, z, yaw, osP, osT, kx, kr, ks, prz, felga, cal, zx, zy, zz, nx, ny, nz) in auta.items():
            self.assertIn(("%g" % x, "%g" % z), {("%g" % float(a), "%g" % float(b)) for a, b, _ in miejsca}); zajete.add((x, z))
            self.assertTrue(3.8 <= dl <= 5.6)                                  # Postaw's own limits
            self.assertTrue(2.3 <= osP - osT <= 3.7, k)                         # a wheelbase
            self.assertTrue(osP < dl / 2 - kr * .7 and -osT < dl / 2 - kr * .7, k)   # the wheels inside the body's length
            self.assertTrue(.28 <= kr <= .45 and .22 <= ks <= .33, k)
            self.assertTrue(.8 <= kx <= 1.15 and kx - ks > .5, k)               # the tyre's outer face; an axle left between the wheels
            self.assertTrue(0 < prz < kr, k)                                    # the body over the floor, under the wheels' tops
            self.assertTrue(0 <= felga < wzory and cal in cale, k)
            # the rim inside the tyre with a sidewall (the code rim's lip: 0.515 m at 19")
            self.assertGreaterEqual(kr - .2576 * cal / 19, .035, k)
            # the badge: on the nose, on the middle line, facing up and forward
            self.assertTrue(abs(zx) < .01 and zz > dl * .4 and ny > .3 and nz > .3 and abs(nx) < .01, k)
        self.assertEqual(len(zajete), 3)
        # the wheels from the car's data alone (the preview draws them too), the body lifted by its clearance on them
        for s in ("try { KolaZKodu(g, a); }", "if (a.kolaR <= 0f || felgiNaAuto == null) return;",
                  "BraxChampionsFelgiKod.Opony(root, Folder + \"/OponyAuto\", K, a.kolaR, a.kolaS, new[] { cal });",
                  "var lico = new Vector3(sg * (a.kolaX - .015f), a.kolaR, oz) * K;",
                  "if (a.kolaR > 0f) copy.transform.localPosition += Vector3.up * a.przeswit * K;",
                  "grupa.SetLODs(new[] { new LOD(.12f, felgi.Concat(gumy).ToArray()), new LOD(.015f, gumy.ToArray()) });"):
            self.assertIn(s, SRC)
        # their far LOD by the first pack's way (Lod1: <plik>_lod1.glb of the car's own pack)
        self.assertIn('static string Plik(Auto a, string dopisek = "") => !string.IsNullOrEmpty(a.paczka) ? BraxMiastoAssety.Baza + a.paczka + "/" + a.plik + dopisek + ".glb"', SRC)
        # not offered at the configurator yet (its switched wheel sets come from a car's own wheels)
        self.assertIn("if (string.IsNullOrEmpty(a.paczka) || a.konfig || a.kolaR > 0f) continue;", SRC)

    def test_badge_his_cap_on_the_nose(self):
        self.assertIn("public static void Znaczek(BraxChampionsMeshBatch b, Vector3 c, Vector3 n, float srednica)", FK)
        zn = FK[FK.index("public static void Znaczek("):FK.index("/// <summary>Design k into the batch")]
        self.assertIn("var lico = kapsel ? kapsel : czern;", zn)                 # his picture (his pack); without it black with a red ring
        self.assertIn("BraxChampionsFelgiKod.Znaczek(zb, a.znaczek + Vector3.up * a.przeswit + a.znaczekN.normalized * .001f, a.znaczekN, .075f);", SRC)

    def test_preview_draws_copied_code_meshes(self):
        stubs = (ROOT / "unity-tools/mistrzowie/apartments_preview/Stubs.cs").read_text(encoding="utf-8")
        self.assertIn("if (g.All<MeshFilter>().Length > 0) KopiaSiatek(g.transform, c.transform);", stubs)


if __name__ == "__main__":
    unittest.main()
