"""Z330 V5 – wjazdy, przebieg montażu i obsada w Mieście Mistrzów."""
import re
import sys
import unittest
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
CITY = (ED / "BraxChampionsStacjaPaliw.cs").read_text(encoding="utf-8")
Z = ROOT / "unity-city/Assets/Mistrzowie/Z330"
CTRL = (Z / "BraxhornStation.cs").read_text(encoding="utf-8")
DATA = (Z / "Z330Layout.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K
SX0, SX1, SZ0, SZ1 = -37.0, 13.0, -64.0, -25.4


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]



class StacjaV5(unittest.TestCase):
    def test_jedna_stacja(self):
        self.assertFalse((ED / "BraxChampionsStacjaZOsiedla.cs").exists())
        self.assertNotIn("StacjaDlaMiasta", CITY)
        self.assertEqual(CITY.count("AddComponent<BraxhornStation>"), 1)
        self.assertIn("Vector3(330.97222f,.12211f,449.17221f)", CITY)
        for model in ["Stacja","Sklep","Tankowanie"]:
            self.assertIn('Model(g.transform,"' + model + '"', CITY)

    def test_bryly_i_obsluga(self):
        self.assertEqual(DATA.count('new Box("'), 98)
        self.assertEqual(DATA.count('new Zone("'), 39)
        self.assertEqual(DATA.count('","fuel",'), 6)
        self.assertIn("GetComponentsInChildren<BoxCollider>", CITY)
        self.assertIn("st.Komplet()", CITY)
        self.assertIn('Punkt("Wjazd")', CITY)
        self.assertIn('Punkt("Wyjazd")', CITY)

    def test_dwie_zmiany_w_sklepie_i_myjnia(self):
        for c in ("Zmiana1.wav","Zmiana2.wav"):
            self.assertIn(c, CITY)
        for c in ("glos.timeSamples","zmiany.SampleAnimation","obsluga.SampleAnimation","DzwiekMyjni()","Liquid();","automatic_wash","pressure_wash"):
            self.assertIn(c, CTRL)

    def test_kasa_testowa(self):
        till = (Z / "BraxhornTill.cs").read_text(encoding="utf-8")
        for c in ("wallet", "BraxPortfel.Zaplac", "PlayerPrefs"):
            self.assertNotIn(c, CTRL+till)
        for c in ("till.Checkout()", "till.Receipt()", "till.Fill(", "till.Service("):
            self.assertIn(c, CTRL)

    def test_dwa_cele_podrozy(self):
        self.assertIn('Dodaj("Podroz • stacja","stacja_paliw"', CITY)
        self.assertIn('Dodaj("Podroz • myjnia","myjnia"', CITY)
        self.assertIn('stacja.GetComponent<BraxhornStation>().Punkt(nazwa)', CITY)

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
        self.assertAlmostEqual(275*K-25,330.97222,places=4)
        self.assertAlmostEqual(z*K,449.17221,places=4)
        for off,strip,mouth in zip((39.25,5.25),layout.STACJA_STRIPS,layout.STACJA_MOUTHS):
            c,half = (275*K-25+off)/K, 3.25/K+.25
            self.assertAlmostEqual(strip[0], c - half, places=9); self.assertAlmostEqual(strip[2], 2 * half, places=9)
            self.assertEqual((strip[1], strip[3]), (340.0, 7.0))
            self.assertTrue(x < strip[0] and strip[0] + strip[2] < x + w)          # the driveway inside the plot's front
            self.assertIn(mouth, layout.DRIVE_MOUTHS); self.assertIn(strip, layout.MOUTH_CUTS)
    def test_way_in_first_for_the_traffic_on_that_side(self):
        # north side of an east-west road: the traffic keeps the kerb on its right -> it drives west (-x); the way in is the east mouth
        n, up = (0, 0, 1), (0, 1, 0)
        drive = (n[1] * up[2] - n[2] * up[1], n[2] * up[0] - n[0] * up[2], n[0] * up[1] - n[1] * up[0])
        self.assertEqual(drive, (-1, 0, 0))
        self.assertGreater(layout.STACJA_MOUTHS[0][1], layout.STACJA_MOUTHS[1][3])
        self.assertEqual(layout.STACJA_MOUTHS[0][0], "STACJA_WJAZD")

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

    def test_in_the_build_and_streamed(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn('()=>BraxChampionsStacjaPaliw.Zbuduj(null),true);', b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Stacja_Paliw", "MIASTO MISTRZÓW | STACJA PALIW", 150f, 280f, 60000),', p)
        self.assertFalse("MIASTO MISTRZÓW | ZJAZDY NA STACJĘ PALIW".startswith("MIASTO MISTRZÓW | STACJA PALIW"))


if __name__ == "__main__":
    unittest.main()
