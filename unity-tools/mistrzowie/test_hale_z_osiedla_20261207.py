"""Sprawdzamy położenie Areny 2, klubu przy X1130 i Akademii MMA przy Z70."""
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

    def test_three_distinct_builders(self):
        for tag in ("BraxArena2Blender.Wstaw(root", "BraxBoks1Montaz.Wstaw(parent)", "BraxMmaImporter.Postaw(parent, NazwaMma, WejscieMma)"):
            self.assertEqual(self.h.count(tag), 1)
        for tag in ("SalaBokserska(", "GymAWorki(", "HalaSkorupa(", "DoSali(", "ArenaInterior("):
            self.assertNotIn(tag, self.h)
        self.assertEqual((const(self.h, 'Arena2Szer'), const(self.h,'Arena2Gleb')), (80,60))
        self.assertEqual((L.ARENA2_W,L.ARENA2_D),(80,60))

    def test_forecourt_and_entrance(self):
        self.assertIn("pod.AddComponent<BoxCollider>().size = new Vector3(px1 - px0, .4f, pz1 - pz0);", self.h)
        # MM127 measures at the entrance, not at an offset in the estate.
        self.assertAlmostEqual(L.MMA_X * K, 304.194444, places=5)
        self.assertAlmostEqual(53 * K - L.BOKS_PLAC, 62.605556, places=5)
        self.assertAlmostEqual(L.PAVING_Y * K, .20711111, places=5)
        self.assertIn("WejscieMma, 180f, 7f", self.z)
        self.assertEqual(self.z.count("Dzialka(BraxChampionsHale.NazwaMma,"),1)

    def test_missing_hall_is_reported_on_scene_validation_and_cannot_leave_a_hole(self):
        placement = self.h.split("static void ZbudujArene(")[1]
        self.assertIn("ArenaDlaMiasta(", placement)
        self.assertNotIn("ZrodlaOsiedla", placement)
        self.assertIn('Optional("Zieleń A2"',self.h)
        self.assertIn("BraxBuildQuality.Warn(", placement)
        self.assertNotIn("TrawnikMiasta(", placement)
        check = self.z.split("public static void SprawdzOsiedle(")[1]
        self.assertIn('!o.name.Contains("sam trawnik")', check)
        self.assertIn('Dzialka(BraxChampionsHale.NazwaAreny', check)
        self.assertIn('Dzialka(BraxChampionsHale.NazwaBoks1', check)
        self.assertIn('Dzialka(BraxChampionsHale.NazwaMma', check)
        self.assertIn('BraxBuildQuality.Issue(new InvalidOperationException', check)
        self.assertIn('kolizja podestu oktagonu', check)
        self.assertIn('kolizja siatki oktagonu', check)
        self.assertIn('BraxBoks1Montaz.Komplet(boks)', check)
        self.assertIn('mma.GetComponent<BraxMmaAcademy>()', check)
        self.assertIn('bryly.Length == 166', check)
        self.assertIn('klub.people.Length == 10', check)

    def test_the_plots_are_the_ones_cut_out_of_the_foundation(self):
        c = lambda n: const(self.h, n)
        self.assertEqual((c("ArenaX"), c("ArenaFrontZ"), c("ArenaPlac"), c("ArenaAlejaPol")), (L.ARENA2_X, L.ARENA2_FRONT_Z, L.ARENA2_PLAC, L.ARENA2_ALEJA_POL))
        self.assertEqual((c("Boks1Z"), c("MmaX"), c("BoksPlac")), (L.BOKS1_Z, L.MMA_X, L.BOKS_PLAC))
        self.assertEqual((self.g, self.bok, self.tyl), (L.HALA_SCIANA, L.HALA_BOK, L.HALA_TYL))
        self.assertEqual(c("ChodnikMiasta"), L.PAVING_Y)
        # the sidewalks' inner edges the forecourts end on
        self.assertEqual(c("ChodnikZ330"), 330 + 17); self.assertEqual(c("Boks1ChodnikX"), 1130 - 17); self.assertEqual(c("MmaChodnikZ"), 70 - 17)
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
        self.assertIn("WejscieMma => new Vector3(MmaX * K, ChodnikMiasta * K, MmaChodnikZ * K - BoksPlac)", self.h)
        self.assertIn("PrzesuniecieAreny, 180f, ArenaPlac,", self.h)
        self.assertIn("BraxBoks1Montaz.Wstaw(parent)", self.h)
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
        self.assertIn("BraxBoks1Montaz.Komplet(boks)", self.z)
        # The MMA and boxing clubs stay at opposite ends of town.
        self.assertGreater(math.hypot(1113 - L.MMA_X, L.BOKS1_Z - 53) * K, 1200)

    def test_every_hall_has_a_car_park_and_a_way_in_from_the_street(self):
        # owner 7.12 21:51: "Dlaczego do hali nie ma podjazdu ani parkingu? To trzeba zrobić."
        c = lambda n: const(self.h, n)
        self.assertEqual((c("ParkingSzer"), c("ParkingJezdnia")), (L.HALA_PARKING, L.HALA_JEZDNIA))
        self.assertEqual(c("ParkingSzer"), 2 * c("ParkingGleb") + c("ParkingJezdnia"))             # bays, lane, bays
        self.assertEqual((c("KrawedzZ330"), c("KrawedzX1130"), c("KrawedzZ70"), c("GlebChodnika")), (340, 1120, 60, 7))
        strona = {n: int(re.search(n + r" = (-?\d)", self.h).group(1)) for n in ("ArenaStrona", "Boks1Strona")}
        self.assertEqual(strona, {"ArenaStrona": 1, "Boks1Strona": 1})
        pol = self.g + self.bok
        os_ = lambda arena, st: (105.82 + pol + L.HALA_PARKING/2 if st > 0 else 66.18 - pol - L.HALA_PARKING/2) if not arena else (-46 + pol + L.HALA_PARKING/2 if st > 0 else -126 - pol - L.HALA_PARKING/2)
        self.assertIn("return strona > 0 ? X1 + HalaSciana + HalaBok + ParkingSzer * .5f : X0 - HalaSciana - HalaBok - ParkingSzer * .5f;", self.h)
        # the lane's middle in the world, by the same moves as the halls: where the street mouths are cut
        pa = (L.ARENA2_X * K - 86.0, L.ARENA2_FRONT_Z * K + self.front_e)
        p1 = (1113 * K - (self.front_e + L.BOKS_PLAC), L.BOKS1_Z * K + 86.0)
        self.assertAlmostEqual(na_swiat(os_(True, 1), 60, 180.0, pa)[0] / K, L.ARENA2_WJAZD_X, places=3)
        self.assertAlmostEqual(na_swiat(105.82+pol+8, 60, 90.0, p1)[1] / K, L.BOKS1_WJAZD_Z, places=3)
        self.assertAlmostEqual(L.MMA_X + (.5 * L.MMA_SITE[2] + L.HALA_PARKING / (2*K)), L.MMA_WJAZD_X, places=3)
        for line in ("public static float ArenaWjazdX => (PrzesuniecieAreny.x - BraxClaudeOsiedle.HalaParkingOs(true, ArenaStrona)) / K;",
                     "public static float Boks1WjazdZ => (PrzesuniecieBoks1.z - BraxClaudeOsiedle.OsWjazduBoks1) / K;",
                     "public static float MmaWjazdX => ParkingMma.x + ParkingMma.z * .5f;",
                     "public static float PolWjazdu => BraxClaudeOsiedle.ParkingJezdnia * .5f / K + ObrzezeWjazdu;"):
            self.assertIn(line, self.h)
        # each car park lies along its hall's plot, the same depth, and its lane ends on the street's sidewalk
        a, b1, b2 = rect(L.ARENA2_PARKING), rect(L.BOKS1_PARK17), rect(L.MMA_PARKING)
        sa, s1, s2 = rect(L.ARENA2_SITE), rect(L.BOKS1_SITE), rect(L.MMA_SITE)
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
        self.assertEqual([m[0] for m in L.HALE_MOUTHS], ["HALA_ARENA2", "HALA_BOKS1", "HALA_MMA"])
        for m in L.HALE_MOUTHS:
            self.assertIn(m, L.DRIVE_MOUTHS)
        for c_ in L.HALE_PARKINGI + L.HALE_STRIPS + L.HALE_CORNERS:
            self.assertIn(c_, L.MOUTH_CUTS)
        self.assertAlmostEqual(L.HALE_STRIPS[0][2], 2 * (L.HALA_JEZDNIA / 2 / K + .25), places=6)
        self.assertIn("BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec", self.h)
        self.assertIn("u0 = srodek - (wzdluzX ? PolWjazdu : 3f/K+ObrzezeWjazdu), u1 = srodek + (wzdluzX ? PolWjazdu : 3f/K+ObrzezeWjazdu), R = 3f, depth = GlebChodnika,", self.h)
        self.assertIn('("ARENA 2 (Z330 north sidewalk)", true, KrawedzZ330, 1f, ArenaWjazdX)', self.h)
        self.assertIn('("SALA BOKSERSKA 1 (X1130 west sidewalk)", false, KrawedzX1130, -1f, Boks1WjazdZ), ("AKADEMIA MMA (Z70 south sidewalk)", true, KrawedzZ70, -1f, MmaWjazdX)', self.h)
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

    def test_a2_and_mma_have_independent_materials(self):
        a2 = text(ED / "Mistrzowie" / "BraxArena2Blender.cs")
        self.assertIn("BraxArena2Blender.Wstaw(root",self.h)
        self.assertIn("Braxhorn.Mistrzowie.ZielenA2.Wstaw(root",self.h)
        self.assertIn("m.mainTexture=Mapa(", a2)
        mma = text(ED / "Mistrzowie" / "MMA" / "BraxMmaImporter.cs")
        self.assertIn('ctx.AddObjectToAsset("mat/"+i,mat)', mma)
        self.assertIn("smr.sharedMaterials=materials",mma)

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
        self.assertIn("BraxChampionsHale.Zbuduj(null);", bud)
        for name in ("NazwaAreny", "NazwaBoks1", "NazwaMma"):
            self.assertEqual(self.h.count("BraxMontazMM.Jeden(" + name + ","), 1)
        self.assertLess(bud.index("BraxChampionsSzpitalPolicja.Zbuduj(null)"), bud.index("BraxChampionsHale.Zbuduj(null)"))
        pod = text(ED / "Mistrzowie" / "BraxChampionsPodzial.cs")
        for scena, nazwa in (("Mistrzowie_Arena_2", "NazwaAreny"), ("Mistrzowie_Sala_Bokserska_1", "NazwaBoks1"), ("Mistrzowie_Akademia_MMA", "NazwaMma")):
            n = re.search(nazwa + r' = "([^"]+)"', self.h).group(1)
            self.assertIn('Strefa("' + scena + '", "' + n + '"', pod)
        mapa = text(ROOT / "unity-tools" / "mistrzowie" / "mapa_miasta.py")
        self.assertNotIn('"A2"', mapa.split("WOLNE = ")[1].split("\n")[0])
        for n in ('("ARENA 2", ', '("BOKS 1", ', '("AKADEMIA MMA", '):
            self.assertIn(n, mapa)
        self.assertIn('BraxMmaImporter.Postaw(parent, NazwaMma, WejscieMma)', self.h)
        meta = text(ED / "Mistrzowie" / "BraxChampionsHale.cs.meta")
        self.assertRegex(meta, r"guid: [0-9a-f]{32}\n")


if __name__ == "__main__":
    unittest.main()
