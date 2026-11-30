"""30.11.2026 (owner 01:03-01:49): the quad track premium - "Nie można wjechać, jest blokada … nie jest droga poprowadzona,
nie ma zrobionego parkingu", "Ma być dojazd zrobiony z ulicy, idealny", "kłady stoją na jakichś podestach, bez sensu …
jakieś boksy", "to biuro ma być też zrobione premium", "Nie ma ramp do wyskoków"."""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
KLUB = (ED / "BraxChampionsKlubKladow.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

POLYHAVEN = re.findall(r"'([a-z0-9_]+)'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
                       .split("POLYHAVEN_SLUGS=(", 1)[1].split("POLYHAVEN_MAPS", 1)[0])


def const(name, src=TOR):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, src).group(1))


class Wjazd(unittest.TestCase):
    def test_road_straight_on_from_road_z935_by_a_street_mouth(self):
        z, pol = const("DrogaZ"), const("DrogaPol")
        self.assertEqual((z - pol, z + pol), layout.TOR_MOUTH[1:])
        # across the X70 west sidewalk (road edge x 60, the walk to x 53), the kerb open R 3 m beyond the road
        self.assertEqual(layout.TOR_DRIVE_MOUTHS, [("TOR_KLADOW", 60.0, z - pol - 3.0, 60.0, z + pol + 3.0)])
        for m in layout.TOR_DRIVE_MOUTHS:
            self.assertIn(m, layout.DRIVE_MOUTHS)
        for r in [(53.0, z - pol, 7.0, 2 * pol), (0.0, z - pol, 53.0, 2 * pol)] + layout.TOR_MOUTH_CORNERS:
            self.assertIn(r, layout.MOUTH_CUTS)
        # wholly south of road Z935's centre: the X70 road's own asphalt and sidewalk there (north of it the junction's corner)
        self.assertLessEqual(z + pol + 3.0, 935.0)
        self.assertEqual(const("DrogaX1"), 53.0)
        self.assertIn('id = "TOR DO KŁADÓW street mouth", alongX = false, edge = 60f, dir = -1f,', TOR)
        self.assertIn("u0 = DrogaZ - DrogaPol, u1 = DrogaZ + DrogaPol, R = 3f, depth = 7f, topEnd = DrogaMiasto, unit = K", TOR)
        # flush with the city's paving to the region's edge, up to the paddock (smooth, <= 10 %)
        self.assertEqual(const("DrogaMiasto"), .16)
        self.assertLess(1.5 * (2.07 - .16) / -const("DrogaX0"), .10)

    def test_the_fence_gate_and_the_trees_follow_the_road(self):
        self.assertIn("Mathf.Abs(p.y - DrogaZ) < DrogaPol + 1.5f", TOR)
        las = (ED / "BraxChampionsLasKladow.cs").read_text(encoding="utf-8")
        self.assertIn("Mathf.Abs(z - T.DrogaZ) < T.DrogaPol + 8f", las)
        # clear of the start straight (z 915, 8 m, its shoulders) and of its last corner's fillet (-35, 899, R 16)
        self.assertGreater(const("DrogaZ") - const("DrogaPol") - (915 + 4 + 1.2), 5)

    def test_asphalt_kerbs_lines_lamps(self):
        self.assertIn('asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");', TOR)
        self.assertIn('"tor_kladow_asfalt", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);', TOR)
        self.assertNotIn('"tor_kladow_szuter", v.ToArray()', TOR)                         # no gravel road, no gravel paddock
        self.assertIn('kraweznik = BraxChampionsFoundation.SourceMaterial("tor_kladow_kraweznik", "granite_tile_03"', TOR)
        self.assertIn("if (Mathf.Repeat(x, 6f) < 3f)", TOR)                                 # the dashed centre line
        self.assertIn("for (float x = 45f; x > ParkingX1 + 2f; x -= 25f)", TOR)             # the road's lamps
        self.assertIn('"QUAD PARK"', TOR)


class Parking(unittest.TestCase):
    def test_bays(self):
        x0, x1, z0, z1 = (const(n) for n in ("ParkingX0", "ParkingX1", "ParkingZ0", "ParkingZ1"))
        self.assertEqual((x0, x1, z0, z1), (-58.0, -30.0, 926.0, 970.0))
        self.assertIn("var rzedy = new[] { (932f, 937f), (937f, 942f), (948f, 953f), (953f, 958f), (964f, 969f) };", TOR)
        # 2.5 x 5 m bays, 6 m aisles, 35 bays between planted islands (a tree, a lamp), two for the disabled
        self.assertIn("bx0 = ParkingX0 + 2.5f, bx1 = bx0 + 7 * 2.5f", TOR)
        self.assertIn("foreach (int k in new[] { 5, 6 })", TOR)
        self.assertIn("DrzewaParkingu.Add(", TOR)
        self.assertIn("BraxChampionsLasKladow.Dodatkowe.AddRange(T.DrzewaParkingu);", KLUB)
        self.assertLess(KLUB.index("BraxChampionsLasKladow.Dodatkowe.Clear();"), KLUB.index("Dodatkowe.AddRange(T.DrzewaParkingu)"))
        self.assertGreaterEqual(const("ParkingX1") - 5.9, -58.0 + 2.5 + 7 * 2.5 + 1.95)         # the east lane ~6 m past the islands
        # clear of the club's plaza (z 976.5), the VIP terrace (x -91..-63), inside the site's rim band
        self.assertLess(z1, 976.5)
        self.assertGreater(x0, -63.0)
        self.assertGreater(0 - x1, 25.0)
        # the ground under it and the paddock's mast / banner moved off it
        self.assertIn("float dk = DoParkingu(x, z);", TOR)
        self.assertIn("foreach (var (lx, lz) in new[] { (-157f, 952f), (-157f, 1005f), (-33f, 1005f) })", TOR)


class Wypozyczalnia(unittest.TestCase):
    def test_stalls_not_podiums(self):
        kod = "\n".join(l for l in KLUB.split("</summary>", 1)[1].splitlines() if "owner 30.11" not in l)
        self.assertNotIn("podest", kod.lower())
        self.assertNotIn("podium", kod.lower())
        self.assertIn("public const float BoksW = 3.2f, BoksD = 4.2f, BoksTylZ = 995.3f", KLUB)
        self.assertIn('guma = BraxChampionsFoundation.SourceMaterial("tor_kladow_klub_guma", "rubber_tiles"', KLUB)
        self.assertIn("BraxChampionsKlady.Postaw(g, f.model, f.kolor, f.napis, miejsca[i] * K, 180f, czas, wolne, jazda);", KLUB)
        # three either side of the walk to the counter, inside the canopy's columns (x -78.5, -45.5)
        w, d, srodek, przej = const("BoksW", KLUB), const("BoksD", KLUB), const("SrodekX", KLUB), const("Przejscie", KLUB)
        self.assertGreater(srodek - przej / 2 - 3 * w, -78.5 + .2)
        self.assertLess(srodek + przej / 2 + 3 * w, -45.5 - .2)
        self.assertGreater(w, 1.28 + 1.2)                                                    # the Raptor's width and room
        self.assertGreater(d, 2.03 + 1.5)                                                    # the Rancher's length

    def test_office_premium(self):
        # 30.11 02:29 (owner: "to biuro wypożyczalni … kpina, to nie biuro"): the office is the clubhouse's ground floor under the
        # VIP terrace (a storey high), by the car park - floor-to-ceiling glass, clad ends, its entrance to the car park
        for slug in ("terrazzo_tiles", "hinoki_planks", "marble_01", "rectangular_facade_tiles", "white_stucco_02", "rubber_tiles", "blue_metal_plate", "granite_tile_03", "clean_asphalt"):
            self.assertIn(slug, POLYHAVEN)
        self.assertIn("static void Klubowy(BraxChampionsMeshBatch b, float y, float yd)", KLUB)
        self.assertIn("Klubowy(b, y, yd);", KLUB)
        self.assertEqual(const("TH", KLUB), 3.6)
        self.assertGreater(const("TH", KLUB) - .4 - .17, 2.9)                                # 3 m clear inside
        self.assertIn('"WYPOŻYCZALNIA KŁADÓW"', KLUB)
        self.assertNotIn("bx0 = -69f", TOR)                                                  # the small pavilion behind the stalls gone
        # its entrance faces the car park (east), clear of it
        self.assertLess(const("TX1", KLUB) + 2.05, const("ParkingX0"))
        self.assertIn("Sofa(b, new Vector3(lx, y + .17f, cz + 1.25f), 0f, 2.1f);", KLUB)


class Rampy(unittest.TestCase):
    def test_take_off_ramps_on_the_jumps(self):
        self.assertIn("RampyNaTorze(b);", TOR)
        self.assertIn('rampaBlacha = BraxChampionsFoundation.SourceMaterial("tor_kladow_rampa_blacha", "blue_metal_plate"', TOR)
        # the deck on the face's own curve (Tor), 3 cm over it: the ride is the jump's
        self.assertIn("return new Vector3(o.x[i] - o.tz[i] * u, Tor(i, u) + dy, o.z[i] + o.tx[i] * u);", TOR)
        self.assertIn("Pt(s, -w0, .03f)", TOR)


if __name__ == "__main__":
    unittest.main()
