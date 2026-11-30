"""Owner 30.11.2026 22:58-23:11, his new cars for the salon's gallery (Tripo bodies of 150 000 triangles without wheels):
"150 000 trójkątów … poniżej to się auta psują. Ty musisz jakieś LOD-y zrobić", "trzeba szyby chyba wymienić, są czarne.
Koła trzeba dorobić i pomalować je. Ładny lakier, żeby był. I znaczek nasz dorobić", "Tylko odnowić je i koło dać". The
tool (auta_tripo.py: arches measured, glass and lacquer in the atlas), the far LOD, the encrypted pack, the game's code
wheels and badge. 1.12 00:02-00:04 after two tries at the glass: "weź to zrób normalnie. Przednia szyba musi być jasna",
"Pomalowane lakier perfekcyjnie" - the windows marked on flat views of the body, one clean lacquer. No Unity."""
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
        # LOD0 = every one of his triangles ("poniżej to się auta psują"): his positions (scaled), his UVs, his indices as
        # they are - only the normals are counted anew (smoothed shading), nothing simplified
        self.assertIn('zapisz_glb(out / (a.key + ".glb"), P2, N2, car["UV"], car["I"],', tool)
        self.assertNotIn("simplif", tool.split('"""', 2)[2])
        # a full metal has no colour without reflections (his windows and paint black in the game): the metal to a third,
        # the glass no metal at all, smooth
        self.assertLessEqual(T.METAL, .4); self.assertLessEqual(T.GLASS_ROUGH, .12)
        self.assertIn("metal = metal * (1 - g)", tool)
        # the tyre in the arch with a gap, the body on its wheels (a clearance), one tyre size on both axles
        self.assertTrue(.9 <= T.TYRE_GAP <= .97)
        self.assertIn("przeswit=round(float(max(0.0, r - cy) * L), 3)", tool)

    def test_glass_light_the_windscreen_the_lightest(self):
        # owner 30.11 23:43 on the first, dark panes: "jakie one mają czarne szyby? No, tak nie może być"; 1.12 00:02 on
        # the second (his picture of the glass lightened): "przecież to są czarne … weź to zrób normalnie. Przednia szyba
        # musi być jasna" - a light pane, lighter to the top, the windscreen lighter than the others, a blue-grey cast
        (f0, f1), (b0, b1) = T.GLASS_FRONT, T.GLASS_SIDE
        self.assertGreaterEqual(min(f0), .7); self.assertGreaterEqual(min(b0), .6)
        for k in range(3):
            self.assertGreater(f1[k], f0[k]); self.assertGreater(b1[k], b0[k]); self.assertGreater(f0[k], b0[k]); self.assertGreaterEqual(f1[k], b1[k])
        self.assertGreater(f0[2], f0[0]); self.assertGreater(b0[2], b0[0])
        tool = (ROOT / "unity-tools/mistrzowie/salon/auta_tripo.py").read_text(encoding="utf-8")
        # no pane chosen per triangle by its colour any more (torn edges, a blue stain on the roof, holes in the panes):
        # the old ways are gone from the tool
        for stare in ("def szklo(car", "def maska_uv(", "--glass-look", "EVEN"):
            self.assertNotIn(stare, tool)
        # the old dark glass must not show on the islands' seams: the gutter takes the island's edge
        self.assertIn("base2, rm2, nor2 = base2[idx[0], idx[1]], rm2[idx[0], idx[1]], nor2[idx[0], idx[1]]", tool)

    def test_windows_marked_on_the_flat_view_and_carried_to_the_atlas(self):
        try:
            import scipy  # noqa: F401
        except ImportError:
            self.skipTest("scipy")
        from PIL import Image
        # a door's skin facing +x (1 long, .3 high) with a grey pane painted between blue paint; the atlas = the skin
        S = 256
        P = np.array([[.2, 0, -.5], [.2, 0, .5], [.2, .3, .5], [.2, .3, -.5]], float); N = np.tile([1., 0, 0], (4, 1))
        UV = np.array([[0, 1], [1, 1], [1, 0], [0, 0]], float); I = np.array([[0, 1, 2], [0, 2, 3]])
        base = np.zeros((S, S, 3), np.uint8); base[:] = (20, 85, 110)
        base[40:150, 70:190] = (125, 125, 128)                                   # the pane: z -.227..+.242, y .124..+.253
        base[60:90, 100:150] = (20, 20, 22)                                      # a dark reflection inside it (was a hole)
        car = dict(P=P, N=N, UV=UV, I=I, base=Image.fromarray(base))
        m = T.mapy(car)
        self.assertTrue((m["tid"] >= 0).all())
        np.testing.assert_allclose(m["pos"][128, 128], [.2, .15, 0], atol=.01)
        prof = {"bokP": {"okna": [{"rect": [0, 0, 2000, 2000]}]}}
        mk = T.maski(m, np.asarray(car["base"]).astype(np.float32) / 255, prof)
        front, inne, czarne, V = mk["bokP"]
        self.assertFalse(front.any()); self.assertFalse(czarne.any())            # a side pane (its normal has no forward part)
        self.assertFalse(any(mk[w][0].any() or mk[w][1].any() for w in ("bokL", "gora", "przod", "tyl")))   # no other view sees the skin
        g, fr, sl, cz = T.na_atlas(m, mk)
        self.assertGreater(g[95, 130], .95); self.assertGreater(g[75, 125], .95)  # the pane, the dark reflection in it too
        self.assertLess(g[200, 128], .02); self.assertLess(g[95, 30], .02)        # the paint under it and beside it
        self.assertLess(float(fr.max()), .05)
        # a black seal round the pane, on the paint's side of the edge; none in the pane's middle, none far away
        self.assertGreater(float(sl[152:160, 100:160].max()), .5); self.assertLess(sl[95, 130], .02); self.assertLess(sl[220, 128], .02)
        # the pane's area about his picture's (the outline evened, not grown over the paint)
        self.assertAlmostEqual(float((g > .5).mean()), 110 * 120 / S / S, delta=.02)

    def test_lacquer_one_clean_colour_smooth_shading(self):
        tool = (ROOT / "unity-tools/mistrzowie/salon/auta_tripo.py").read_text(encoding="utf-8")
        # owner 1.12 00:04: "Pomalowane lakier perfekcyjnie … No nie możemy wiochy robić" - Tripo's baked studio lights
        # (white patches, dark sides) go: one colour over the paint; the panel gaps stay; no baked relief under it; a
        # satin clear coat (the bodies are wavy: a mirror coat shows every wave)
        self.assertIn("base2 = base * (1 - p_) + farba[None, None, :] * (1 - LINE_KEEP * linia[..., None]) * p_", tool)
        self.assertTrue(.5 <= T.LINE_KEEP <= .9); self.assertTrue(.25 <= T.PAINT_ROUGH <= .4); self.assertTrue(.15 <= T.PAINT_METAL <= .4)
        self.assertIn("plaski = np.maximum(np.maximum(p_, G), SL)", tool)
        # the shading: a wavy panel's normals come out calm, a hard edge stays hard, his points are not moved
        rng = np.random.default_rng(3)
        n = 21; xx, zz = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, n))
        P = np.c_[xx.ravel(), rng.normal(0, .004, n * n), zz.ravel()]
        I = np.array([[i * n + j, (i + 1) * n + j, i * n + j + 1] for i in range(n - 1) for j in range(n - 1)]
                     + [[i * n + j + 1, (i + 1) * n + j, (i + 1) * n + j + 1] for i in range(n - 1) for j in range(n - 1)])
        surowe = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]]); surowe /= np.linalg.norm(surowe, axis=1, keepdims=True)
        P0 = P.copy(); N2 = T.gladkie_normalne(P, I)
        np.testing.assert_array_equal(P, P0)
        self.assertLess(1 - float(np.abs(N2[:, 1]).mean()), (1 - float(np.abs(surowe[:, 1]).mean())) * .25)
        # two panels meeting along an edge (split vertices along it, as on his atlas's seams): at a right angle each
        # keeps its own normal right up to the edge (an arch's lip, a vent, the pickup's bed are not melted); a gentle
        # crease (30 degrees) is rounded
        def panel(a, b, k=6):
            pts = np.array([a * i / k + b * j / k for i in range(k + 1) for j in range(k + 1)])
            tri = [[i * (k + 1) + j, (i + 1) * (k + 1) + j, (i + 1) * (k + 1) + j + 1] for i in range(k) for j in range(k)] \
                + [[i * (k + 1) + j, (i + 1) * (k + 1) + j + 1, i * (k + 1) + j + 1] for i in range(k) for j in range(k)]
            return pts, np.array(tri)
        z = np.array([0, 0, 1.])
        for kat, ostra in ((90, True), (150, False)):
            d = np.array([np.cos(np.radians(kat)), np.sin(np.radians(kat)), 0])
            PA, IA = panel(z, np.array([1., 0, 0])); PB, IB = panel(d, z)
            nA = np.array([0, 1., 0]); nB = np.cross(d, z)
            N2 = T.gladkie_normalne(np.vstack([PA, PB]), np.vstack([IA, IB + len(PA)]))
            odchA = np.degrees(np.arccos(np.clip(N2[:len(PA)] @ nA, -1, 1))); odchB = np.degrees(np.arccos(np.clip(N2[len(PA):] @ nB, -1, 1)))
            if ostra:
                self.assertLess(float(max(odchA.max(), odchB.max())), .1)
            else:
                self.assertGreater(float(odchA.max()), 5); self.assertLess(float(odchA.max()), 16)

    def test_profiles_of_the_three_cars(self):
        for k in KEYS:
            prof = json.loads((ROOT / "unity-tools/mistrzowie/salon/auta_tripo_profile" / (k + ".json")).read_text(encoding="utf-8"))
            self.assertEqual(len(prof["colour"]), 3)
            for w in T.WIDOKI:
                self.assertIn("okna", prof[w], (k, w))
            self.assertTrue(prof["bokP"]["okna"] and prof["bokL"]["okna"] and prof["gora"]["okna"] and prof["przod"]["okna"], k)
        # the grey pickup (grey paint, grey glass): outlines by hand in every view, the windscreen named, the pillar
        # between the doors black on both sides, the rear pane held to the cab's back wall
        t = json.loads((ROOT / "unity-tools/mistrzowie/salon/auta_tripo_profile/titan_bx10015.json").read_text(encoding="utf-8"))
        self.assertTrue(t["grey"])
        self.assertGreaterEqual(min(t["colour"]), .45)                          # a light grey lacquer, not graphite
        for w in T.WIDOKI:
            self.assertTrue(all("poly" in z and z.get("all") for z in t[w]["okna"]), w)
        for w in ("bokP", "bokL"):
            self.assertEqual(sum(z.get("kind") == "black" for z in t[w]["okna"]), 1); self.assertEqual(sum(z.get("kind") != "black" for z in t[w]["okna"]), 2)
        self.assertTrue(t["gora"]["okna"][0]["front"] and t["przod"]["okna"][0]["front"]); self.assertIn("depth", t["tyl"]["okna"][0])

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
