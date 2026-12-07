"""Właściciel 7.12: „Na środku tam daje arenę tą drugą”, „trochę bardziej premium”; 18:03 „Tam są 2 salki bokserskie na
osiedlu, nie? To może 2 weźmiemy, co? Jedną gdzieś w drugim końcu miasta”; 18:56 kwartał T17/T18/H1/H2 „zostaw wolne”.

Arena 2 (hala walk z Osiedla) i dwie sale bokserskie: wnętrza kodem Osiedla, nowe bryły (BraxChampionsHale). Testy czytają
źródła i liczą położenia z tych samych liczb — bez Unity.
"""
import json
import math
import pathlib
import re
import unittest

import layout as L

ROOT = pathlib.Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city" / "Assets" / "Editor"
K = L.K


def text(p):
    return pathlib.Path(p).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f\b", src)
    assert m, name
    return float(m.group(1))


def na_swiat(x, z, obrot, p):
    c, s = math.cos(math.radians(obrot)), math.sin(math.radians(obrot))
    return (p[0] + x * c + z * s, p[1] - x * s + z * c)


def rect(s):
    return (s[0], s[0] + s[2], s[1], s[1] + s[3])


class Hale(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.h = text(ED / "Mistrzowie" / "BraxChampionsHale.cs")
        cls.z = text(ED / "Mistrzowie" / "BraxChampionsZOsiedla.cs")
        cls.osiedle = text(ED / "Claude" / "BraxClaudeOsiedle.cs")
        cls.boks = text(ED / "Claude" / "BraxClaudeOsiedleBoks.cs")
        c = lambda n: const(cls.h, n)
        cls.g, cls.bok, cls.tyl = c("HalaSciana"), c("HalaBok"), c("HalaTyl")
        cls.z0, cls.z1 = c("HalaZ0"), c("HalaZ1")
        cls.front_e = cls.z1 + cls.g

    def test_the_shell_stands_round_the_estate_s_own_interiors(self):
        # the inner faces and the doorways are the ones the estate's interior code is written for
        self.assertIn("const float X0 = 66.18f, X1 = 105.82f, Z0 = 49.18f, Z1 = 78.82f, yF = .06f, yC = 6.8f;", self.boks)
        self.assertIn("const float X0 = -105.82f, X1 = -66.18f, Z0 = 49.18f, Z1 = 78.82f, yF = .055f, yC = 6.86f, cx = -86f, cz = 63.3f, dA = -88.05f, dB = -83.95f, dH = 3.1f;", self.osiedle)
        self.assertIn("public const float HalaZ0 = 49.18f, HalaZ1 = 78.82f, BoksX0 = 66.18f, BoksX1 = 105.82f, ArenaX0 = -105.82f, ArenaX1 = -66.18f;", self.h)
        self.assertIn("public const float BoksDrzwiA = 84f, BoksDrzwiB = 88f, ArenaDrzwiA = -88.05f, ArenaDrzwiB = -83.95f, HalaDrzwiH = 3.1f;", self.h)
        self.assertIn("(X0, 84f, Z0, 1f), (88f, X1, Z0, 1f), (X0, 84f, Z1, -1f), (88f, X1, Z1, -1f)", self.boks)
        # the estate's interiors are called as they are (its files are not changed), with no old model to cut
        self.assertIn("ArenaInterior(pusty, null)", self.h); self.assertIn("SalaBokserska(pusty, null)", self.h)
        self.assertIn("UnityEngine.Object.DestroyImmediate(pusty.gameObject);", self.h)
        # the bags' mesh comes from the estate's gym code; the gym's own four bags do not stay in the boxing hall
        gym = text(ED / "Claude" / "BraxClaudeOsiedleSilowniaA.cs")
        self.assertIn('group = "Osiedle A / siłownia BRAXHORN — worki";', gym)
        self.assertIn("if (!worekMesh) return null;", gym)
        i = self.h.index("GymAWorki(null, 0f, 0f);")
        self.assertIn('const string silownia = "Osiedle A / siłownia BRAXHORN — worki";', self.h)
        self.assertIn("groups.Remove(silownia);", self.h[i:i + 400])
        self.assertLess(i, self.h.index("SalaBokserska(pusty, null)"))
        self.assertIn("static void ArenaInterior(Transform estate, Transform physics)", self.osiedle)
        self.assertIn("static void SalaBokserska(Transform estate, Transform physics)", self.boks)
        # the roof slab lies over both interiors' ceilings (6.84 and 6.88), the parapets over the roof
        self.assertGreater(const(self.h, "HalaStropNad"), 6.88)
        self.assertGreater(const(self.h, "HalaWysBoks"), const(self.h, "HalaDach"))
        self.assertGreater(const(self.h, "HalaWysArena"), const(self.h, "HalaWysBoks"))          # Arena 2: "trochę bardziej premium"

    def test_the_walls_are_solid_and_the_doorway_is_always_open(self):
        for line in ("BoxMinMax(elew, X0 - g, X0, 0f, H, Z0 - g, zf, true); BoxMinMax(elew, X1, X1 + g, 0f, H, Z0 - g, zf, true);",
                     "BoxMinMax(elew, X0, X1, 0f, H, Z0 - g, Z0, true);",
                     "BoxMinMax(elew, X0, dA, 0f, H, Z1, zf, true); BoxMinMax(elew, dB, X1, 0f, H, Z1, zf, true);",
                     "BoxMinMax(elew, dA, dB, dH, H, Z1, zf, true, true);",
                     "BoxMinMax(dach, X0, X1, HalaStropNad, HalaDach, Z0, Z1, true, true);"):
            self.assertIn(line, self.h)
        # the two fixed glass panes leave 2.2 m of the 4 m (4.1 m) opening; nothing else stands in it
        self.assertIn("foreach (var (a, b) in new[] { (dA, dA + .9f), (dB - .9f, dB) })", self.h)
        self.assertGreaterEqual(88 - 84 - 2 * .9, 2.2 - 1e-6)
        # the plot has a floor under the whole of it
        self.assertIn("pod.AddComponent<BoxCollider>().size = new Vector3(px1 - px0, .4f, pz1 - pz0);", self.h)
        self.assertNotIn("throw", self.h)

    def test_the_plots_are_the_ones_cut_out_of_the_foundation(self):
        c = lambda n: const(self.h, n)
        self.assertEqual((c("ArenaX"), c("ArenaFrontZ"), c("ArenaPlac"), c("ArenaAlejaPol")), (L.ARENA2_X, L.ARENA2_FRONT_Z, L.ARENA2_PLAC, L.ARENA2_ALEJA_POL))
        self.assertEqual((c("Boks1Z"), c("Boks2X"), c("BoksPlac")), (L.BOKS1_Z, L.BOKS2_X, L.BOKS_PLAC))
        self.assertEqual((self.g, self.bok, self.tyl), (L.HALA_SCIANA, L.HALA_BOK, L.HALA_TYL))
        self.assertEqual(c("ChodnikMiasta"), L.PAVING_Y)
        # the sidewalks' inner edges the forecourts end on
        self.assertEqual(c("ChodnikZ330"), 330 + 17); self.assertEqual(c("Boks1ChodnikX"), 1130 - 17); self.assertEqual(c("Boks2ChodnikZ"), 70 - 17)
        for s in L.HALE_SITES:
            self.assertIn(s, L.MOUTH_CUTS)
        self.assertIn("A2", L.ARENA2_REPLACES)
        fund = text(ROOT / "unity-tools" / "mistrzowie" / "legacy_foundation.py")
        self.assertIn("if b['id'] not in PARK_REPLACES+STACJA_REPLACES+ARENA2_REPLACES]", fund)

    def test_each_hall_lands_on_its_plot_with_its_doors_to_the_street(self):
        sx = lambda arena: -86.0 if arena else 86.0
        poziom = 0.0
        # (obrót, przesunięcie x z, arena, plac przed frontem, plan rect, the side the doors face)
        hale = [
            (180.0, (L.ARENA2_X * K + sx(True), L.ARENA2_FRONT_Z * K + self.front_e), True, L.ARENA2_PLAC, rect(L.ARENA2_SITE), (0, -1)),
            (90.0, (1113 * K - (self.front_e + L.BOKS_PLAC), L.BOKS1_Z * K + sx(False)), False, L.BOKS_PLAC, rect(L.BOKS1_SITE), (1, 0)),
            (0.0, (L.BOKS2_X * K - sx(False), 53 * K - (self.front_e + L.BOKS_PLAC)), False, L.BOKS_PLAC, rect(L.BOKS2_SITE), (0, 1)),
        ]
        for obrot, p, arena, front, plan, strona in hale:
            x0, x1 = (-105.82, -66.18) if arena else (66.18, 105.82)
            px0, px1 = x0 - self.g - self.bok, x1 + self.g + self.bok
            pz0, pz1 = self.z0 - self.g - self.tyl, self.front_e + front
            rogi = [na_swiat(x, z, obrot, p) for x in (px0, px1) for z in (pz0, pz1)]
            swiat = (min(r[0] for r in rogi) / K, max(r[0] for r in rogi) / K, min(r[1] for r in rogi) / K, max(r[1] for r in rogi) / K)
            for a, b in zip(swiat, plan):
                self.assertAlmostEqual(a, b, places=3)
            # the doors: the middle of the front wall, and one metre out of them, in the world
            d0 = na_swiat(sx(arena), self.front_e, obrot, p); d1 = na_swiat(sx(arena), self.front_e + 1, obrot, p)
            self.assertAlmostEqual(d1[0] - d0[0], strona[0], places=5); self.assertAlmostEqual(d1[1] - d0[1], strona[1], places=5)
        # the build uses the same moves
        self.assertIn("public static Vector3 PrzesuniecieAreny => new Vector3(ArenaX * K + BraxClaudeOsiedle.HalaSrodekX(true), PoziomY, ArenaFrontZ * K + FrontE);", self.h)
        self.assertIn("public static Vector3 PrzesuniecieBoks1 => new Vector3(Boks1ChodnikX * K - (FrontE + BoksPlac), PoziomY, Boks1Z * K + BraxClaudeOsiedle.HalaSrodekX(false));", self.h)
        self.assertIn("public static Vector3 PrzesuniecieBoks2 => new Vector3(Boks2X * K - BraxClaudeOsiedle.HalaSrodekX(false), PoziomY, Boks2ChodnikZ * K - (FrontE + BoksPlac));", self.h)
        self.assertIn("PrzesuniecieAreny, 180f, true,", self.h); self.assertIn("PrzesuniecieBoks1, 90f, false,", self.h); self.assertIn("PrzesuniecieBoks2, 0f, false,", self.h)
        # the plot's paving lies on the city's sidewalk level
        self.assertIn("static float PoziomY => ChodnikMiasta * K - BraxClaudeOsiedle.HalaPlacY;", self.h)
        self.assertEqual(poziom, 0.0)

    def test_the_avenue_joins_arena_2_s_forecourt_to_the_street(self):
        a, s = rect(L.ARENA2_ALEJA), rect(L.ARENA2_SITE)
        self.assertEqual(a[2], 347.0); self.assertAlmostEqual(a[3], s[2], places=6)          # from Z330's sidewalk to the forecourt
        self.assertAlmostEqual((a[0] + a[1]) / 2, L.ARENA2_X, places=6)
        self.assertIn("public static float ArenaAlejaDl => (ArenaFrontZ - ChodnikZ330) * K - ArenaPlac;", self.h)
        self.assertGreaterEqual((a[1] - a[0]) * K - 2 * 1.5, 10.0)                             # 11 m clear between the planters

    def test_nothing_else_stands_there_and_the_owner_s_block_stays_free(self):
        from shapely.geometry import box
        plan = json.loads(text(ROOT / "unity-tools" / "mistrzowie" / "plan_inventory.json"))["buildings"]
        blok = box(87, 667, 383, 918)                                                        # owner 7.12 18:56: T17, T18, H1, H2
        inne = [c for c in L.MOUTH_CUTS if c not in L.HALE_SITES]
        for s in L.HALE_SITES:
            p = box(s[0], s[1], s[0] + s[2], s[1] + s[3])
            self.assertFalse(blok.intersects(p))
            for b in plan:
                q = box(b["x"] - b["w"] / 2, b["z"] - b["d"] / 2, b["x"] + b["w"] / 2, b["z"] + b["d"] / 2)
                if b["id"] not in L.ARENA2_REPLACES:
                    self.assertLess(q.intersection(p).area, 1e-6, b["id"])
            for c in inne:
                self.assertLess(box(c[0], c[1], c[0] + c[2], c[1] + c[3]).intersection(p).area, 1e-6)
            # inside one block: no street or sidewalk under it
            for x in L.X_ROADS:
                self.assertTrue(s[0] + s[2] <= x - 17 + 1e-6 or s[0] >= x + 17 - 1e-6)
            for z in L.Z_ROADS:
                self.assertTrue(s[1] + s[3] <= z - 17 + 1e-6 or s[1] >= z + 17 - 1e-6)
        # the tram stop on X1130 (z 800) is not before the boxing hall's doors
        b1 = rect(L.BOKS1_SITE)
        self.assertGreater(800 - b1[3], 10)
        # two boxing halls at the two ends of the city
        self.assertGreater(math.hypot(1113 - L.BOKS2_X, L.BOKS1_Z - 53) * K, 1200)

    def test_the_ring_s_ropes_follow_the_part(self):
        i = self.z.index("foreach (var l in czesc.GetComponentsInChildren<BraxLina>(true))")
        blok = self.z[i:i + 900]
        self.assertIn("l.a = PrzeniesPunkt(l.a); l.b = PrzeniesPunkt(l.b); l.naZewnatrz = Quaternion.Euler(0f, obrot, 0f) * l.naZewnatrz;", blok)
        self.assertIn("l.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);", blok)
        self.assertIn("l.Zbuduj();", blok)
        self.assertLess(self.z.index("czesc.SetPositionAndRotation(przesuniecie, Quaternion.Euler(0f, obrot, 0f));"), i)
        lina = text(ROOT / "unity-city" / "Assets" / "Claude" / "Runtime" / "BraxLina.cs")
        self.assertIn("public Vector3 a, b;", lina)                                           # world coordinates in the estate's script

    def test_the_halls_are_built_streamed_and_on_the_map(self):
        bud = text(ED / "Mistrzowie" / "BraxChampionsBuildings.cs")
        self.assertIn("()=>BraxChampionsHale.Zbuduj(null));", bud)
        self.assertLess(bud.index("BraxChampionsSzpitalPolicja.Zbuduj(null)"), bud.index("BraxChampionsHale.Zbuduj(null)"))
        pod = text(ED / "Mistrzowie" / "BraxChampionsPodzial.cs")
        for scena, nazwa in (("Mistrzowie_Arena_2", "NazwaAreny"), ("Mistrzowie_Sala_Bokserska_1", "NazwaBoks1"), ("Mistrzowie_Sala_Bokserska_2", "NazwaBoks2")):
            n = re.search(nazwa + r' = "([^"]+)"', self.h).group(1)
            self.assertIn('Strefa("' + scena + '", "' + n + '"', pod)
        mapa = text(ROOT / "unity-tools" / "mistrzowie" / "mapa_miasta.py")
        self.assertNotIn('"A2"', mapa.split("WOLNE = ")[1].split("\n")[0])
        for n in ('("ARENA 2", ', '("BOKS 1", ', '("BOKS 2", '):
            self.assertIn(n, mapa)
        self.assertIn('"SALA BOKSERSKA"', self.h); self.assertIn('"ARENA 2 · OKTAGON"', self.h)
        self.assertIn('Napis3D("BRAXHORN"', self.h)                                           # the only brand
        meta = text(ED / "Mistrzowie" / "BraxChampionsHale.cs.meta")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}\n")


if __name__ == "__main__":
    unittest.main()
