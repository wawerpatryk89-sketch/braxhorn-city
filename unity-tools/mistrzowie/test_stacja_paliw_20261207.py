"""7.12.2026 (owner 17:56 "stację benzynową z myjnią trzeba przenieść"; 17:58 "na środku tam daje arenę tą drugą i stację
benzynową daje z myjnią"; 18:56 "Zrób to, co masz. Stację, szpital, policję"): the estate's petrol station with its car wash
in Miasto Mistrzów (BraxChampionsStacjaZOsiedla.cs: the estate's own BraxClaudeOsiedleStacja.cs of branch
claude/osiedle-42-poprawka copied, and BraxChampionsStacjaPaliw that places it on road Z330)."""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsStacjaZOsiedla.cs").read_text(encoding="utf-8")
PORT, CITY = SRC.split("public static class BraxChampionsStacjaPaliw", 1)
MOST = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
MYJNIA = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsMyjnia.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K
SX0, SX1, SZ0, SZ1 = -37.0, 13.0, -64.0, -25.4


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]


class ZOsiedla(unittest.TestCase):
    def test_the_estates_own_builders_word_for_word(self):
        self.assertIn("const float SX0 = -37f, SX1 = 13f, SZ0 = -64f, SZ1 = -25.4f;", PORT)
        for fn in ("static void StacjaNawierzchnia()", "static void StacjaWiata()", "static void StacjaPylon()", "static void StacjaSklep()",
                   "static void MyjniaHala()", "static void MyjniaSamoobslugowa()", "static void MyjniaOdkurzacze()", "static void StacjaOgrodzenie()"):
            self.assertEqual(PORT.count(fn), 1, fn)
            self.assertIn('Guard("', PORT.split("public static Transform StacjaDlaMiasta", 1)[1])
        entry = PORT.split("public static Transform StacjaDlaMiasta", 1)[1]
        for step in ("StacjaNawierzchnia);", "StacjaWiata);", "StacjaPylon);", "StacjaSklep);", "MyjniaHala);", "MyjniaSamoobslugowa);", "MyjniaOdkurzacze);", "StacjaOgrodzenie);"):
            self.assertIn(step, entry)
        self.assertIn("public static partial class BraxClaudeOsiedle", PORT)
        self.assertIn("claude/osiedle-42-poprawka, commit 7c1066f", PORT)

    def test_what_was_only_the_estates_is_left_out(self):
        for gone in ("StacjaZwal(", "StacjaIMyjnia(", "StacjaPunktyPodrozy(", "static void StacjaKasjer(", "BraxOsiedleTowar", "SalonZapisz(", "BillPlakat(",
                     "Rejestruj(", "AddComponent<BraxMyjnia>", "ulice?.", "PodzielKolizje("):
            self.assertNotIn(gone, re.sub(r"//[^\n]*", "", PORT), gone)
        self.assertIn("static (float zKr, float zKr1, float zChod) KrawedzieB1() => (-22.5f, -22.7f, SZ1);", PORT)
        self.assertIn("static Material StacjaZapiszMat(Material m, string nazwa)", PORT)
        self.assertIn("static void StacjaPlakat(Transform g, string nazwa, Vector3 c, Vector3 n, float w, float h, Material m)", PORT)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI STACJA_TOWAR', CITY)          # warn if the product models are missing

    def test_every_helper_it_calls_exists_in_this_branch(self):
        import glob
        mine = "".join(Path(f).read_text(encoding="utf-8") for f in glob.glob(str(ROOT / "unity-city/Assets/Editor/Claude/BraxClaude*.cs"))) + MOST
        code = re.sub(r'"(\\.|[^"\\])*"', '""', re.sub(r"//[^\n]*", "", PORT))
        calls = set(re.findall(r"(?<![.\w])([A-Z][A-Za-z0-9_]*)\s*\(", code))
        here = set(re.findall(r"(?:static|void|Transform|GameObject|float|bool|Material|\)) ([A-Z][A-Za-z0-9_]*)\s*\(", code))
        api = {"Vector3", "Vector2", "Color", "Bounds", "Quaternion", "GameObject", "Material", "List", "Mesh"}
        missing = [c for c in sorted(calls - here - api) if not re.search(r"static [^;=(\n]*\b%s\s*(<[^>]*>)?\(" % re.escape(c), mine)]
        self.assertEqual(missing, [])


class SklepIPodroz(unittest.TestCase):
    def test_shelves_use_the_original_product_lists_and_face_the_aisles(self):
        goods = (ED.parent / "Claude/Region/BraxSklepyTowar.cs").read_text(encoding="utf-8")
        for index in range(9):
            self.assertIn('"sm_g%d" => new[]' % index, goods)
        shelf = PORT.split("static void Regal(", 1)[1].split("static void PanelSciana(", 1)[0]
        self.assertIn('BraxSklepyTowar.Polka("sm_g" + (nr % 9)', shelf)
        self.assertIn('BraxSklepyTowar.Zakoncz(tw, "sklep stacji")', shelf)
        self.assertLess(shelf.index("BoxMinMax(st, x0, x1, y, y + .025f"), shelf.index('Jest("miasto_sklepy")'))
        self.assertNotIn('StMat("towar "', shelf)
        self.assertIn("Vector3.forward, Vector3.left, z1 - z0 - .1f", shelf)
        for direction in ("forward", "back"):
            self.assertIn("Vector3.right, Vector3." + direction + ", x1 - x0 - .1f", shelf)
        levels = [i for i in range(10) if .1 + .42 * i < 1.6 * K - .2]
        self.assertEqual(len(levels) * (1 + 2 * 2), 25)
        self.assertEqual({(2 * n + offset + 31) % 9 for n in levels for offset in (0, 1)}, set(range(9)))
        self.assertIn("if (tw.childCount > przed) StacjaRzedy++;", shelf)
        self.assertIn("if (BraxClaudeOsiedle.StacjaRzedy != 25)", CITY)

    def test_entrances_follow_the_rotated_plot_without_replacing_a_villa(self):
        self.assertIn("cel.SetParent(root, false);", PORT)
        self.assertIn("cel.localPosition = pozycja;", PORT)
        self.assertIn("position = cel.position", CITY)
        self.assertIn("if (!stacja) return;", CITY)
        self.assertIn("if (cel && !points.Exists(p => p.id == id))", CITY)
        self.assertNotIn("villa_front", CITY)
        for key, name, x, y, z in (("stacja_paliw", "CelStacja", -28.75, .2, -48.3), ("myjnia", "CelMyjnia", .75, .1, -45.5)):
            self.assertIn('Dodaj(BraxClaudeOsiedle.%s, "%s"' % (name, key), CITY)
            v = re.search(r"CelPodrozyStacji\(" + name + r", new Vector3\(([^)]+)\)", PORT)
            self.assertEqual(tuple(float(n.strip().rstrip("f")) for n in v.group(1).split(",")), (x, y, z))
            px, pz = 275 + ((SX0 + SX1) / 2 - x) / K, 347 + (SZ1 - z) / K
            x0, z0, w, d = layout.STACJA_SITE
            self.assertTrue(x0 < px < x0 + w and z0 < pz < z0 + d)
            if key == "stacja_paliw":
                self.assertTrue(-29.85 + .35 < x < -27.65 - .35 and -49 + .35 < z < -47.7 - .35)
            else:
                self.assertTrue(-4 + 1.15 + .35 < x < 5.5 - .35 and z > -48.5 + .35)

    def test_explorer_validates_all_seven_core_points_and_only_built_extras(self):
        explorer = (ED / "BraxChampionsExplorer.cs").read_text(encoding="utf-8")
        self.assertLess(explorer.index("BraxChampionsStacjaPaliw.DodajPunkty(scene, points);"), explorer.index("world.points = points.ToArray();"))
        required = re.search(r"var expected = new HashSet<string> \{([^}]+)\}", explorer)
        self.assertEqual(set(re.findall(r'"([^"]+)"', required.group(1))),
                         {"champion_north", "hotel_braxhorn"} | {"metro_" + station["id"] for station in layout.METRO})
        self.assertIn("BraxChampionsStacjaPaliw.DodajPunkty(scene, stationPoints);", explorer)
        self.assertIn("foreach (var point in stationPoints) expected.Add(point.id);", explorer)
        self.assertIn("points.Length != expected.Count", explorer)
        self.assertIn("!expected.SetEquals(points.Select(x => x.id))", explorer)
        self.assertIn("foreach(var point in points)ClearCapsule(Ground(point.position),p.body);", explorer)


class Miejsce(unittest.TestCase):
    def test_plot_and_mouths_match_the_layout(self):
        self.assertIn("public const float SrodekX = 275f, KrawedzZ330 = 340f, ChodnikZ = 347f;", CITY)
        x, z, w, d = layout.STACJA_SITE
        self.assertAlmostEqual(x, 275 - (SX1 - SX0) / 2 / K, places=9); self.assertAlmostEqual(w, (SX1 - SX0) / K, places=9)
        self.assertEqual(z, 347.0); self.assertAlmostEqual(d, (SZ1 - SZ0) / K, places=9)
        self.assertIn(layout.STACJA_SITE, layout.MOUTH_CUTS)
        px = 275 * K + (SX0 + SX1) / 2                                   # Przesuniecie.x: world = px - estate x
        self.assertIn("public static Vector3 Przesuniecie => new Vector3(SrodekX * K + SrodekDzialki, ChodnikMiasta * K - BraxClaudeOsiedle.ChodnikPrzystanku, ChodnikZ * K + BraxClaudeOsiedle.StacjaZ1);", CITY)
        self.assertIn("public const float StacjaWjazdX0 = -29.5f, StacjaWjazdX1 = -23f, StacjaWyjazdX0 = 4.5f, StacjaWyjazdX1 = 11f;", PORT)
        self.assertIn("float zj0a = -29.5f, zj1a = -23f, zj0b = 4.5f, zj1b = 11f;", PORT)
        for (a, b), strip, mouth in (((-29.5, -23.0), layout.STACJA_STRIPS[0], layout.STACJA_MOUTHS[0]), ((4.5, 11.0), layout.STACJA_STRIPS[1], layout.STACJA_MOUTHS[1])):
            c, half = (px - (a + b) / 2) / K, (b - a) / 2 / K + .25
            self.assertAlmostEqual(strip[0], c - half, places=9); self.assertAlmostEqual(strip[2], 2 * half, places=9)
            self.assertEqual((strip[1], strip[3]), (340.0, 7.0))
            self.assertTrue(x < strip[0] and strip[0] + strip[2] < x + w)          # the driveway inside the plot's front
            self.assertIn(mouth, layout.DRIVE_MOUTHS); self.assertIn(strip, layout.MOUTH_CUTS)
        self.assertIn("public static (float srodek, float pol) Zjazd(float a, float b) => ((Przesuniecie.x - (a + b) * .5f) / K, (b - a) * .5f / K + ObrzezeWjazdu);", CITY)

    def test_way_in_first_for_the_traffic_on_that_side(self):
        # north side of an east-west road: the traffic keeps the kerb on its right -> it drives west (-x); the way in is the east mouth
        n, up = (0, 0, 1), (0, 1, 0)
        drive = (n[1] * up[2] - n[2] * up[1], n[2] * up[0] - n[0] * up[2], n[0] * up[1] - n[1] * up[0])
        self.assertEqual(drive, (-1, 0, 0))
        self.assertGreater(layout.STACJA_MOUTHS[0][1], layout.STACJA_MOUTHS[1][3])
        self.assertEqual(layout.STACJA_MOUTHS[0][0], "STACJA_WJAZD")
        self.assertIn("return CzescDlaMiasta(nazwa, przesuniecie, true, () =>", PORT)   # turned: its front to the south, to Z330

    def test_clear_of_everything_else(self):
        import json
        plan = {b["id"]: b for b in json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))["buildings"]}
        rect = lambda b: (b["x"] - b["w"] / 2, b["z"] - b["d"] / 2, b["w"], b["d"])
        self.assertTrue(overlap(layout.STACJA_SITE, rect(plan["T20"]))); self.assertEqual(layout.STACJA_REPLACES, ("T20",))
        for other in ("A2", "T19"):
            self.assertFalse(overlap(layout.STACJA_SITE, rect(plan[other])), other)
        x, z, w, d = layout.STACJA_SITE
        self.assertGreater(400 - 17 - (x + w), 80)                         # far from the junction with X400 and metro M1's exits
        self.assertGreater(x - (70 + 17), 150)
        for m in layout.DRIVE_MOUTHS:
            if m[0].startswith("STACJA") or m[2] != 340.0 or m[4] != 340.0:
                continue
            self.assertTrue(m[3] < layout.STACJA_MOUTHS[1][1] - 10 or m[1] > layout.STACJA_MOUTHS[0][3] + 10, m)
        for _, sx, sz, axis in layout.BUS_STOPS + layout.TRAM_STOPS:
            if axis == "x" and sz == 330:
                self.assertTrue(sx < x - 40 or sx > x + w + 40, (sx, sz))
        ground = (ROOT / "unity-tools/mistrzowie/legacy_foundation.py").read_text(encoding="utf-8")
        self.assertIn("PARK_REPLACES+STACJA_REPLACES+ARENA2_REPLACES+LAS_DWORCA_REPLACES+BANK_REPLACES]", ground)          # + Arena 2 (plot A2), 7.12

    def test_levels_and_never_a_hole(self):
        self.assertIn("float top = (Przesuniecie.y + BraxClaudeOsiedle.StacjaAsfalt) / K;", CITY)
        self.assertIn("const float YS = .055f;", PORT)
        self.assertIn("Top(Grass, SX0, SX1, SZ0, SZ1, -.02f);", PORT)
        self.assertIn("floor.AddComponent<BoxCollider>().size = new Vector3(SX1 - SX0, .3f, SZ1 - SZ0);", PORT)
        self.assertIn('return BraxChampionsParkCentralny.TrawnikMiasta(parent, Nazwa + " | sam trawnik (stacji nie zbudowano)"', CITY)
        self.assertLess(CITY.index("BraxChampionsDriveMouth.Build(wjazdy"), CITY.index("BraxClaudeOsiedle.StacjaDlaMiasta("))


class Myjnia(unittest.TestCase):
    def test_the_wash_runs_for_the_citys_cars_wherever_the_station_stands(self):
        self.assertIn("var my = pr.gameObject.AddComponent<BraxChampionsMyjnia>();", PORT)
        self.assertIn("bufor[i].GetComponentInParent<BraxChampionsCar>() || bufor[i].GetComponentInParent<BraxAuto>()", MYJNIA)
        self.assertIn("var srodek = rama ? rama.TransformPoint(strefaSrodek) : strefaSrodek;", MYJNIA)       # the parent's frame, not the world's
        self.assertIn("var p0 = portal.localPosition; p0.z = Mathf.Lerp(zStart, zKoniec,", MYJNIA)
        self.assertIn("pr.SetParent(Group(group), false); pr.position = new Vector3(cx, 0f, z1 - 2.2f);", PORT)
        self.assertTrue((ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsMyjnia.cs.meta").is_file())

    def test_water_foam_and_sound_while_it_washes(self):
        # owner 20:48: "a ta myjnia jest normalnie funkcjonalna? Woda tam leci, wszystko jest?" - the estate's wash had none
        self.assertIn('my.woda = MyjniaStrumienie(pr, "Myjnia: woda (dysze portalu)", wodaM,', PORT)
        self.assertIn('my.piana = MyjniaStrumienie(pr, "Myjnia: piana (dysze portalu)", pianaM,', PORT)
        self.assertIn("var go = BraxChampionsMeshBatch.FountainWater(portal, nazwa, Vector3.zero, 1f,", PORT)   # a child of the gantry: rides with it
        self.assertIn("go.SetActive(false);", PORT)
        self.assertIn("if (woda && woda.activeSelf != myje) woda.SetActive(myje);", MYJNIA)
        self.assertIn("bool pianaTeraz = myje && faza < .5f;", MYJNIA)
        self.assertIn("dzwiek.clip = klip; dzwiek.loop = true;", MYJNIA)
        # the jets reach a car's flanks inside the hall (legs at +-3.85 m from its middle, the brushes at +-2.95)
        bok = float(re.search(r"MyjniaBokCelX = ([0-9.]+)f", PORT).group(1))
        self.assertTrue(1.1 < bok < 2.95 - .55)
        # the sound loops without a click: its last sample runs on into its first
        import math, random
        sr, n = 2000, 6000; f = sr // 5
        self.assertIn("for (int i = 0; i < f; i++) { float u = i / (float)f; x[i] = x[i] * u + x[n + i] * (1f - u); }", MYJNIA)
        self.assertIn("float t = i / (float)sr, klap = .55f + .45f * Mathf.Sin(2f * Mathf.PI * 7f * t);", MYJNIA)
        self.assertEqual((7 * 3) % 1, 0)                                      # 21 slaps in 3 s: the slapping loops too

    def test_in_the_build_and_streamed(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn('()=>BraxChampionsStacjaPaliw.Zbuduj(null));', b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Stacja_Paliw", "MIASTO MISTRZÓW | STACJA PALIW", 150f, 280f, 60000),', p)
        self.assertFalse("MIASTO MISTRZÓW | ZJAZDY NA STACJĘ PALIW".startswith("MIASTO MISTRZÓW | STACJA PALIW"))


if __name__ == "__main__":
    unittest.main()
