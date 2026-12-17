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
        # Arena 2 uses the dedicated Blender asset. The two boxing halls retain their existing interior.
        self.assertIn("BraxArena2Blender.Wstaw(root", self.h)
        self.assertNotIn("ArenaInterior(pusty, null)", self.h)
        self.assertLess(self.h.index("BraxArena2Blender.Wstaw(root"), self.h.index("HalaSkorupa(arena, napis, front)"))
        self.assertIn("SalaBokserska(pusty, null)", self.h)
        self.assertEqual((const(self.h, 'Arena2Szer'),const(self.h, 'Arena2Gleb'),const(self.h,'HalaWysArena')), (80,60,20))
        self.assertEqual((L.ARENA2_W,L.ARENA2_D),(80,60))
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

    def test_missing_hall_is_reported_on_scene_validation_and_cannot_leave_a_hole(self):
        placement = self.h.split("static void Jedna(")[1]
        self.assertLess(placement.index("DoSali("), placement.index("Zbudowane++;"))
        self.assertIn("BraxBuildQuality.Warn(", placement)
        self.assertEqual(placement.count("BraxChampionsParkCentralny.TrawnikMiasta("), 4)
        check = self.z.split("public static void SprawdzOsiedle(")[1]
        self.assertIn('!o.name.Contains("sam trawnik")', check)
        self.assertIn('Dzialka(BraxChampionsHale.NazwaAreny', check)
        self.assertIn('Klub(BraxChampionsHale.NazwaBoks1', check)
        self.assertIn('Klub(BraxChampionsHale.NazwaBoks2', check)
        self.assertIn('BraxBuildQuality.Issue(new InvalidOperationException', check)
        self.assertIn('kolizja podestu oktagonu', check)
        self.assertIn('kolizja siatki oktagonu', check)
        self.assertIn('GetComponentsInChildren<BraxWorek>()', check)
        self.assertIn('GetComponentsInChildren<BraxLina>()', check)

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
        self.assertIn("if b['id'] not in PARK_REPLACES+STACJA_REPLACES+ARENA2_REPLACES+LAS_DWORCA_REPLACES+BANK_REPLACES]", fund)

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
            x0, x1 = (-126.0, -46.0) if arena else (66.18, 105.82)
            px0, px1 = x0 - self.g - self.bok, x1 + self.g + self.bok
            pz0, pz1 = (self.z1-60 if arena else self.z0) - self.g - self.tyl, self.front_e + front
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
        self.assertIn("PrzesuniecieAreny, 180f, true,", self.h); self.assertIn("BraxBoks1Montaz.Wstaw(parent)", self.h); self.assertIn("PrzesuniecieBoks2, 0f, false,", self.h)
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
        wlasne = L.HALE_SITES + L.HALE_PARKINGI + L.HALE_STRIPS + L.HALE_CORNERS + L.BOKS1_DODATKI + [L.BOKS1_PAS]
        inne = [c for c in L.MOUTH_CUTS if c not in wlasne]
        for s in L.HALE_SITES + L.HALE_PARKINGI + [L.BOKS1_OBRYS, L.BOKS1_PARK17]:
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
        b1 = rect(L.BOKS1_OBRYS)
        self.assertEqual(b1[:2], (1064, 1113))
        self.assertAlmostEqual(b1[2], rect(L.BOKS1_PARKING)[3])
        self.assertAlmostEqual(b1[3]-b1[2], 60)
        self.assertGreater(800 - L.BOKS1_Z, 10)
        for p in L.BOKS1_DODATKI:
            self.assertIn(p, L.MOUTH_CUTS)
        adapter = text(ED / "Mistrzowie" / "BraxBoks1Montaz.cs")
        self.assertIn("H.PrzesuniecieBoks1, 90f,", adapter)
        self.assertIn("H.Boks1ChodnikX, H.ChodnikMiasta, H.Boks1Z", adapter)
        self.assertNotIn("DoSali(", adapter)
        self.assertIn("BraxBoks1Montaz.Komplet(g)", self.z)
        # two boxing halls at the two ends of the city
        self.assertGreater(math.hypot(1113 - L.BOKS2_X, L.BOKS1_Z - 53) * K, 1200)

    def test_every_hall_has_a_car_park_and_a_way_in_from_the_street(self):
        # owner 7.12 21:51: "Dlaczego do hali nie ma podjazdu ani parkingu? To trzeba zrobić."
        c = lambda n: const(self.h, n)
        self.assertEqual((c("ParkingSzer"), c("ParkingJezdnia")), (L.HALA_PARKING, L.HALA_JEZDNIA))
        self.assertEqual(c("ParkingSzer"), 2 * c("ParkingGleb") + c("ParkingJezdnia"))             # bays, lane, bays
        self.assertEqual((c("KrawedzZ330"), c("KrawedzX1130"), c("KrawedzZ70"), c("GlebChodnika")), (340, 1120, 60, 7))
        strona = {n: int(re.search(n + r" = (-?\d)", self.h).group(1)) for n in ("ArenaStrona", "Boks1Strona", "Boks2Strona")}
        self.assertEqual(strona, {"ArenaStrona": 1, "Boks1Strona": 1, "Boks2Strona": 1})
        pol = self.g + self.bok
        os_ = lambda arena, st: (105.82 + pol + L.HALA_PARKING/2 if st > 0 else 66.18 - pol - L.HALA_PARKING/2) if not arena else (-46 + pol + L.HALA_PARKING/2 if st > 0 else -126 - pol - L.HALA_PARKING/2)
        self.assertIn("return strona > 0 ? X1 + HalaSciana + HalaBok + ParkingSzer * .5f : X0 - HalaSciana - HalaBok - ParkingSzer * .5f;", self.h)
        # the lane's middle in the world, by the same moves as the halls: where the street mouths are cut
        pa = (L.ARENA2_X * K - 86.0, L.ARENA2_FRONT_Z * K + self.front_e)
        p1 = (1113 * K - (self.front_e + L.BOKS_PLAC), L.BOKS1_Z * K + 86.0)
        p2 = (L.BOKS2_X * K - 86.0, 53 * K - (self.front_e + L.BOKS_PLAC))
        self.assertAlmostEqual(na_swiat(os_(True, 1), 60, 180.0, pa)[0] / K, L.ARENA2_WJAZD_X, places=3)
        self.assertAlmostEqual(na_swiat(105.82+pol+8, 60, 90.0, p1)[1] / K, L.BOKS1_WJAZD_Z, places=3)
        self.assertAlmostEqual(na_swiat(os_(False, 1), 60, 0.0, p2)[0] / K, L.BOKS2_WJAZD_X, places=3)
        for line in ("public static float ArenaWjazdX => (PrzesuniecieAreny.x - BraxClaudeOsiedle.HalaParkingOs(true, ArenaStrona)) / K;",
                     "public static float Boks1WjazdZ => (PrzesuniecieBoks1.z - BraxClaudeOsiedle.OsWjazduBoks1) / K;",
                     "public static float Boks2WjazdX => (PrzesuniecieBoks2.x + BraxClaudeOsiedle.HalaParkingOs(false, Boks2Strona)) / K;",
                     "public static float PolWjazdu => BraxClaudeOsiedle.ParkingJezdnia * .5f / K + ObrzezeWjazdu;"):
            self.assertIn(line, self.h)
        # each car park lies along its hall's plot, the same depth, and its lane ends on the street's sidewalk
        a, b1, b2 = rect(L.ARENA2_PARKING), rect(L.BOKS1_PARK17), rect(L.BOKS2_PARKING)
        sa, s1, s2 = rect(L.ARENA2_SITE), rect(L.BOKS1_SITE), rect(L.BOKS2_SITE)
        self.assertEqual((a[1], a[2], a[3]), (sa[0], sa[2], sa[3])); self.assertEqual((b1[3], b1[0], b1[1]), (s1[2], s1[0], s1[1])); self.assertEqual((b2[0], b2[2], b2[3]), (s2[1], s2[2], s2[3]))
        self.assertAlmostEqual(b1[1], 1113.0, places=6); self.assertAlmostEqual(b2[3], 53.0, places=6)
        d = rect(L.ARENA2_DROGA)
        self.assertEqual(d[2], 347.0); self.assertAlmostEqual(d[3], a[2], places=6)               # Arena 2: the road from Z330 to the car park
        self.assertTrue(a[0] < d[0] and d[1] < a[1])
        self.assertAlmostEqual(b1[3] - b1[2], 17.)
        self.assertIn(L.BOKS1_PAS, L.MOUTH_CUTS)
        adapter = text(ED / "Mistrzowie" / "BraxBoks1Montaz.cs")
        for value in ("O.HaleMiejsca != 14", "i <= 8", "i <= 6", "2.00f + i * 3.10f", "8.20f + i * 3.10f", "glebokosc = 5.60f", "SzerokoscParkingu = 17f"):
            self.assertIn(value, adapter)
        # Oryginalne rzędy w pozostałych halach.
        for st, front in ((sa, L.ARENA2_PLAC), (s2, L.BOKS_PLAC)):
            glebia = self.tyl + (60 if st == sa else self.z1 - self.z0) + 2 * self.g + front
            self.assertGreaterEqual((c("ParkingMiejsce") - .10) / K, 1.5 * 1.95003)
            self.assertGreaterEqual(c("ParkingGleb")/K,5.6)
            self.assertGreaterEqual(c("ParkingJezdnia")/K,6.6)
            self.assertEqual(int((glebia-2)//c("ParkingMiejsce")), 17 if st == sa else 9)
        self.assertIn("int rzad = Mathf.FloorToInt((pz1 - pz0 - 2f) / ParkingMiejsce);", self.h)
        # three street mouths, cut in the city's kerb and sidewalk, and built by the city's own mouth builder
        self.assertEqual([m[0] for m in L.HALE_MOUTHS], ["HALA_ARENA2", "HALA_BOKS1", "HALA_BOKS2"])
        for m in L.HALE_MOUTHS:
            self.assertIn(m, L.DRIVE_MOUTHS)
        for c_ in L.HALE_PARKINGI + L.HALE_STRIPS + L.HALE_CORNERS:
            self.assertIn(c_, L.MOUTH_CUTS)
        self.assertAlmostEqual(L.HALE_STRIPS[0][2], 2 * (L.HALA_JEZDNIA / 2 / K + .25), places=6)
        self.assertIn("BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec", self.h)
        self.assertIn("u0 = srodek - (wzdluzX ? PolWjazdu : 3f/K+ObrzezeWjazdu), u1 = srodek + (wzdluzX ? PolWjazdu : 3f/K+ObrzezeWjazdu), R = 3f, depth = GlebChodnika,", self.h)
        self.assertIn('("ARENA 2 (Z330 north sidewalk)", true, KrawedzZ330, 1f, ArenaWjazdX)', self.h)
        self.assertIn('("SALA BOKSERSKA 1 (X1130 west sidewalk)", false, KrawedzX1130, -1f, Boks1WjazdZ), ("SALA BOKSERSKA 2 (Z70 south sidewalk)", true, KrawedzZ70, -1f, Boks2WjazdX)', self.h)
        # the mouths stay in the main scene: their root's name starts no streamed area
        pod = text(ED / "Mistrzowie" / "BraxChampionsPodzial.cs")
        zj = re.search(r'NazwaZjazdow = "([^"]+)"', self.h).group(1)
        for poczatek in re.findall(r'Strefa\("[^"]+", "([^"]+)"', pod):
            self.assertFalse(zj.startswith(poczatek), poczatek)
        # the petrol station's way out on the same kerb is clear of Arena 2's mouth
        st = [m for m in L.DRIVE_MOUTHS if m[0] == "STACJA_WYJAZD"][0]
        self.assertGreater(st[1] - L.HALE_MOUTHS[0][3], 10)
        t19 = [b for b in json.loads(text(ROOT / "unity-tools" / "mistrzowie" / "plan_inventory.json"))["buildings"] if b["id"] == "T19"][0]
        self.assertGreater(d[0] - (t19["x"] + t19["w"] / 2), 10)                                # and of the free plot T19

    def test_the_interiors_get_scanned_textures_under_the_estate_s_own_material_names(self):
        # owner 7.12 21:51 / 22:01: "Są wykończone teksturami, wszystko jest premium", "sprawdź ... czy to w ogóle ma tekstury"
        plain = self.osiedle[self.osiedle.index("static Material Plain(string key"):][:300]
        self.assertIn("if (mats.TryGetValue(key, out var have)) return have;", plain)              # a material is taken by its name
        blok = self.h[self.h.index("static void HalaTekstury(bool arena)"):self.h.index("public static float HalaParkingOs")]
        arena_blok, boks_blok = blok.split("else\n        {")
        zrodla = {"arena": self.osiedle[self.osiedle.index("static void ArenaInterior("):][:30000], "boks": self.boks}
        for co, b, ile in (("arena", arena_blok, 7), ("boks", boks_blok, 7)):
            nazwy = re.findall(r'HalaTekstura\("([^"]+)", "([^"]+)"', b)
            self.assertEqual(len(nazwy), ile)
            for nazwa, _ in nazwy:
                self.assertIn('Plain("' + nazwa + '"', zrodla[co], nazwa)                         # the name the interior asks for
        self.assertIn('Plain("fotel VIP skóra czarna"', zrodla["arena"])
        # only texture sets the estate's sources have (the estate's generator uses each of them itself)
        wszystko = "".join(text(p) for p in sorted((ED / "Claude").glob("*.cs")))
        for _, tid in re.findall(r'HalaTekstura\("([^"]+)", "([^"]+)"', blok):
            self.assertTrue(re.search(r'Pbr\("[^"]+", "' + tid + '"', wszystko), tid)
            self.assertIn('"' + tid + '":', text(ROOT / "unity-tools" / "claude" / "fetch_osiedle.py"), tid)      # fetched for this region's build
        # made before the interior is built, and never a wrong colour when a scan is missing
        self.assertLess(self.h.index("HalaTekstury(arena);"), self.h.index("SalaBokserska(pusty, null)"))
        self.assertIn('if (!File.Exists(Tex + id + "/albedo.jpg")) { rep.notes.Add("brak tekstury " + id + " — " + nazwa + " zostaje gładkim kolorem"); return; }', self.h)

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
