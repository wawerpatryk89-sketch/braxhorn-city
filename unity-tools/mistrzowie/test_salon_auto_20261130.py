"""30.11.2026 (owner 01:35 "salon samochodowy Braxhorn Auto Premium piętrowy"; 02:28 "powoli, dokładnie"; 02:31 "popatrz sobie na
internecie"): BraxChampionsSalonAuto - the two-storey showroom on the corner of X1130 / Z330, its car park entered from Z330."""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

POLYHAVEN = re.findall(r"'([a-z0-9_]+)'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
                       .split("POLYHAVEN_SLUGS=(", 1)[1].split("POLYHAVEN_MAPS", 1)[0])


def const(name):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, SRC).group(1))


class Dzialka(unittest.TestCase):
    def test_site_matches_the_layout_and_stays_off_its_neighbours(self):
        x0, x1, z0, z1 = (const(n) for n in ("X0", "X1", "Z0", "Z1"))
        self.assertEqual(layout.SALON_SITE, (x0, z0, x1 - x0, z1 - z0))
        self.assertIn(layout.SALON_SITE, layout.MOUTH_CUTS)                  # the foundation lays nothing there
        # inside the two sidewalks (X1130's west one from x 1113, Z330's south one from z 313)
        self.assertLessEqual(x1, 1130 - 17)
        self.assertLessEqual(z1, 330 - 17)
        # east of the gallery's square, north of its east yard (layout.G1_SITE_RECTS), the metro line (z 245) south of it
        for (gx, gz, gw, gd) in layout.G1_SITE_RECTS:
            overlap = min(x1, gx + gw) - max(x0, gx) > 1e-6 and min(z1, gz + gd) - max(z0, gz) > 1e-6
            self.assertFalse(overlap, (gx, gz, gw, gd))
        self.assertGreater(z0, 245)
        # the gallery keeps only T15's park (T14 is the showroom's)
        g1 = (ED / "BraxChampionsG1.cs").read_text(encoding="utf-8")
        self.assertIn("foreach(var (x0,x1,z0,z1) in new[]{(-80f,-30f,80f,130f)})", g1)
        self.assertIn('BraxChampionsSalonAuto.Zbuduj(null)', (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8"))
        self.assertTrue((ED / "BraxChampionsSalonAuto.cs.meta").exists())

    def test_street_mouth_into_the_car_park_aisle(self):
        a0, a1 = const("AisleX0"), const("AisleX1")
        self.assertEqual(a1 - a0, 6.0)
        self.assertEqual(layout.SALON_DRIVE_STRIPS, [(a0, 313.0, a1 - a0, 7.0)])
        self.assertEqual(layout.SALON_DRIVE_MOUTHS, [("SALON_AUTO", a0 - 3.0, 320.0, a1 + 3.0, 320.0)])
        for m in layout.SALON_DRIVE_MOUTHS:
            self.assertIn(m, layout.DRIVE_MOUTHS)
        self.assertIn('id = "SALON AUTO street mouth", alongX = true, edge = RoadZEdge, dir = -1f,', SRC)
        self.assertEqual(const("RoadZEdge"), 320.0)
        # 25 m and more from the cross street X1130's axis (the junction's kerb arcs)
        self.assertGreater(1130 - (a1 + 3), 25)


class Budynek(unittest.TestCase):
    def test_two_storeys_real_heights(self):
        ffl0, ffl1, roof = const("FFL0"), const("FFL1"), const("Roof")
        self.assertGreater(ffl1 - const("Slab1") - ffl0, 4.5)                # the hall's clear height
        self.assertGreater(roof - const("SlabR") - ffl1, 4.0)                # the gallery's
        # the owner's board (05:31): one black box - a tall black wall over the glass with the name, a red line under it
        self.assertIn("public const float RoofA = Roof;", SRC)
        self.assertGreaterEqual(const("FasciaTop") - (roof - const("SlabR")), 3.5)
        self.assertIn('BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3(xb, y1, BZ1 + p), 0f, 1.5f,', SRC)
        self.assertIn("b.BoxMinMax(czerwien, BX0 - .03f, BX1 + p + .03f, ycR, ycR + .14f, BZ1 + p, BZ1 + p + .03f);", SRC)
        self.assertNotIn("zloto", SRC)                                        # black, grey and red: no gold
        # the stairs: 29 risers of 18 cm, 28 cm treads (2h + s = 64 cm, the comfortable stair)
        rise = (ffl1 - ffl0) / 29
        self.assertAlmostEqual(rise, .18, places=2)
        self.assertTrue(.60 <= 2 * rise + .28 <= .65)
        self.assertIn("public const int Risers = 29;", SRC)
        self.assertIn("W.Rampa(", SRC)

    def test_glass_street_sides_and_the_atrium_on_the_modules(self):
        bx0, ax0 = const("BX0"), 1040 + 14 * 2.48
        self.assertIn("AX0 = BX0 + 14 * ModN", SRC)
        self.assertAlmostEqual((1102 - 1040) / 2.48, 25, places=6)
        self.assertAlmostEqual((302 - 262) / 2.5, 16, places=6)
        self.assertAlmostEqual((const("AZ0") - 262) / 2.5 % 1, 0, places=6)
        self.assertAlmostEqual((302 - const("WestGlassZ0")) / 2.5 % 1, 0, places=6)
        # the entrance into the atrium, on the turntable's axis (the board's plan), a clear bay between mullions
        self.assertIn("DoorX0 = BX0 + 20 * ModN, DoorX1 = BX0 + 21 * ModN", SRC)
        self.assertIn("TurnX = BX0 + 20.5f * ModN", SRC)
        self.assertGreater(1040 + 20 * 2.48, ax0)

    def test_every_void_guarded_and_collided(self):
        for s in ("Balustrada(b, AX0, BX1 - .3f, AZ0, AZ0, y);", "Balustrada(b, AX0, AX0, AZ0, BZ1 - .3f, y);",
                  "Balustrada(b, StairHoleX0, StairX1, StairHoleZ1, StairHoleZ1, y);", "Balustrada(b, LiftX0, LiftX0, BZ0 + Wall, LiftZ1, y);"):
            self.assertIn(s, SRC)
        self.assertIn("W.KolizjaMM(x0 * K, x1 * K, y * K, (y + 1.1f) * K", SRC)

    def test_real_materials_no_flat_walls(self):
        for slug in ("rectangular_facade_tiles", "white_stucco_02", "marble_01", "teak_veneer", "brown_leather", "leather_white",
                     "granite_tile_04", "granite_tile_03", "clean_asphalt", "blue_metal_plate", "concrete_floor_02", "fabric_pattern_05",
                     "floor_tiles_02", "granite_tile"):
            self.assertIn(slug, POLYHAVEN)
        self.assertIn('LibraryMarbleWhite("salon_auto_posadzka"', SRC)
        self.assertIn('LibraryMetal("salon_auto_czern"', SRC)
        # the only plain colours: glass, the screen, the letters' white, the paint on the asphalt
        plain = re.findall(r'BraxChampionsHarbour\.Surface\("(salon_auto_[a-z_]+)"', SRC)
        self.assertEqual(sorted(plain), ["salon_auto_biel", "salon_auto_czerwien", "salon_auto_ekran", "salon_auto_farba", "salon_auto_niebieski", "salon_auto_szklo"])
        self.assertNotIn("_EmissionColor", SRC)                               # nothing glows (the owner's rule)


class Auta(unittest.TestCase):
    def test_six_cars_of_the_collection_unchanged_real_length(self):
        auta = re.findall(r'new Auto \{ plik = "(car_[a-z0-9]+)", nazwa = "([^"]+)", dlugosc = ([0-9.]+)f', SRC)
        self.assertEqual([a[0] for a in auta], ["car_rev", "car_r8", "car_918", "car_s4", "car_dc", "car_mus"])
        osiedle = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedleAutaModel.cs").read_text(encoding="utf-8")
        for plik, _, dl in auta:
            self.assertIn('{ "%s", %sf }' % (plik, dl), osiedle)              # the estate's own real lengths
        import prepare_kolekcja_aut as p
        for plik, _, _ in auta:
            if plik != "car_rev":
                self.assertIn(plik + ".glb", p.CARS)
        self.assertIn("copy.transform.localScale *= a.dlugosc * K / bounds.size.z;", SRC)
        self.assertIn("SALON_AUTO_NIE_STOI_NA_KOLACH", SRC)

    def test_the_revuelto_turns_on_its_turntable(self):
        self.assertIn("var spin = obr.gameObject.AddComponent<BraxChampionsObrot>();", SRC)
        self.assertIn('rodzic = obr;', SRC)
        # the board's zones: the services on the pylon, KOMIS, SERWIS, the tuning zone, SALON VIP, the sales desks
        for s in ('"SALON AUT", "KOMIS", "SKUP AUT", "SERWIS", "TUNING", "DETAILING"', '"KOMIS"', '"SERWIS / ODBIÓR AUTA"', '"STREFA TUNINGU"', '"SALON VIP"', '"BIURA SPRZEDAŻY"'):
            self.assertIn(s, SRC)
        # its sweep (half the car's diagonal) inside the disc, clear of the atrium's columns
        r, tx, tz = const("TurnR"), 1040 + 20.5 * 2.48, const("TurnZ")
        self.assertGreater(r, ((4.95 / 2) ** 2 + (2.27 / 2) ** 2) ** .5)
        # the atrium clear of columns (two steel girders carry its roof); the gallery's edge 6 m and more behind the disc
        self.assertIn("if (atrium) b.BoxMinMax(czern, cx - .2f, cx + .2f, yA - .7f, yA, AZ0, BZ1 - .25f);", SRC)
        self.assertGreater(tz - const("AZ0"), r + .9 + 5)


if __name__ == "__main__":
    unittest.main()
