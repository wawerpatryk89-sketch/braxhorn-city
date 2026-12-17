"""30.11.2026 (owner 01:35 "salon samochodowy Braxhorn Auto Premium piętrowy"; 02:28 "powoli, dokładnie"; 02:31 "popatrz sobie na
internecie"): BraxChampionsSalonAuto - the two-storey showroom on the corner of X1130 / Z330, its car park entered from Z330."""
import json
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
        # Zachowaj wolne pola przy galerii i dotychczasową działkę salonu.
        # Compare the local cut-outs with the registered plots in world coordinates.
        g1 = (ED / "BraxChampionsG1.cs").read_text(encoding="utf-8")
        plots = re.search(r"G1Towers\s*=\s*\{([^}]+)\}", g1).group(1)
        cx, cz = layout.G1_CENTRE
        blocks = []
        for values in re.findall(r"\(([^)]+)\)", plots):
            a, b, c, d = (float(v.strip().rstrip("f")) for v in values.split(","))
            blocks.append((cx + a, cx + b, cz + c, cz + d))
        inventory = json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))
        expected = {}
        for lot in inventory["buildings"]:
            if lot["id"] in ("T14", "T15", "T16"):
                x, z, w, d = (lot[k] for k in ("x", "z", "w", "d"))
                expected[lot["id"]] = (x - w / 2, x + w / 2, z - d / 2, z + d / 2)
        self.assertCountEqual(blocks, [expected["T14"], (860,910,255,305), (1055,1105,140,210)])
        for tid in ("T15", "T16"):
            self.assertLess(expected[tid][1], 817)
            self.assertNotIn(expected[tid], blocks)
        self.assertEqual(expected["T15"], (95, 145, 425, 475))
        self.assertEqual(expected["T16"], (95, 145, 520, 590))
        for name, (a, b, c, d) in expected.items():
            if name == "T14":
                self.assertTrue(x0 <= a < b <= x1 and z0 <= c < d <= z1)
            else:
                self.assertTrue(b <= x0 or x1 <= a or d <= z0 or z1 <= c, name)
            for gx, gz, gw, gd in layout.G1_SITE_RECTS:
                self.assertTrue(b <= gx or gx + gw <= a or d <= gz or gz + gd <= c, name)
        self.assertIn('BraxChampionsSalonAuto.Zbuduj(null)', (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8"))
        self.assertTrue((ED / "BraxChampionsSalonAuto.cs.meta").exists())

    def test_street_mouth_into_the_car_park_aisle(self):
        a0, a1 = const("AisleX0"), const("AisleX1")
        self.assertAlmostEqual(a1 - a0, 6.6)
        self.assertGreaterEqual(const("BayW")-const("linia"),1.95003*1.5)
        self.assertEqual(layout.SALON_DRIVE_STRIPS, [(a0, 313.0, round(a1 - a0, 5), 7.0)])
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
        # (21:07 "ja już dostarczałem … cały projekt"): the board's lit white letters and its red LED band
        self.assertIn('BraxChampionsLetters3D.Text(b, ledBialy, czern, "BRAXHORN", new Vector3(xb, y1, BZ1 + p), 0f, 1.5f,', SRC)
        self.assertIn("b.BoxMinMax(ledCzerwony, BX0 - .03f, BX1 + p + .03f, ycR, ycR + .14f, BZ1 + p, BZ1 + p + .03f);", SRC)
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
        self.assertIn("W.KolizjaMM(a * K, e * K, y * K, (y + 1.1f) * K", SRC)   # (22:59: the run in panes between posts; its collider the whole run)

    def test_real_materials_no_flat_walls(self):
        """owner 30.11 06:37-06:39 (the first pictures after his board): "Gdzie jest premium? Gdzie jest wszystko wykończone
        teksturą? Wszystko, każda jedna ściana ... Zero sztucznych rzeczy" - the board's finish: a light grey polished floor,
        black panelled walls, black ceilings with lines of lamps, red accents; real furniture and plants."""
        for slug in ("corrugated_iron_02", "concrete_tile_facade", "marble_01", "teak_veneer", "leather_white",
                     "granite_tile_04", "granite_tile_03", "clean_asphalt", "blue_metal_plate", "concrete_floor_02", "fabric_pattern_05",
                     "garage_floor", "poly_wool_herringbone", "forest_floor", "granite_tile"):
            self.assertIn(slug, POLYHAVEN)
        # (21:07 his board): the floor large white stone slabs, the ceilings black panels (with the LED lines), the walls
        # inside white plaster (a photoscan, tinted), the cladding outside black panels (no graphite)
        self.assertIn('Fotoskan("salon_auto_posadzka", "marble_01", 3.6f, new Color(.90f, .90f, .89f), BraxChampionsFoundation.MeanMarble01)', SRC)
        self.assertIn('Fotoskan("salon_auto_sufit", "concrete_tile_facade", 2.09f, new Color(.05f, .05f, .055f)', SRC)
        self.assertIn('Fotoskan("salon_auto_sciana", "white_stucco_02", 2.5f,', SRC)
        self.assertIn("white_stucco_02", POLYHAVEN)
        for m in ("salon_auto_okladzina", "salon_auto_fascia"):
            self.assertIn('Fotoskan("%s", "concrete_tile_facade", 2.09f, new Color(.0' % m, SRC)
        self.assertIn('LibraryMetal("salon_auto_czern"', SRC); self.assertIn('LibraryMetal("salon_auto_biel"', SRC)
        self.assertIn('SourceMaterial("salon_auto_czerwien", "leather_white", .5f,', SRC)
        self.assertNotIn("tynk", SRC)
        # the only plain colours: the glass and the paint on the asphalt
        plain = re.findall(r'BraxChampionsHarbour\.Surface\("(salon_auto_[a-z_]+)"', SRC)
        # (and the configurator's screen: the owner's picture, lit like every screen; the board's LED lines, white and red)
        self.assertEqual(sorted(plain), ["salon_auto_farba", "salon_auto_konfigurator_", "salon_auto_led_bialy", "salon_auto_led_czerwony",
                                         "salon_auto_niebieski", "salon_auto_szklo", "salon_auto_wydruk_"])
        # the audit of 30.11 07:43: the big planes carry panels (not black metal), the clad sides a plinth, a ribbed upper
        # storey and fins, the rugs a visible weave, the forecourt a cool grey
        self.assertIn('LibraryMetal("salon_auto_czern", new Color(.06f, .06f, .065f));', SRC)   # 21:00 black, not graphite
        self.assertNotRegex(SRC, r"Box\(czern, polnoc \? a : a, bandEnd")
        for s2 in ("Zewn(zebra, a, e, FFL1 + .25f, FasciaTop, .02f, .05f);", "if (!wOtworze) Zewn(fascia, uf - .1f, uf + .1f, FFL0 + .5f, FasciaTop, .02f, .22f);",
                   'Fotoskan("salon_auto_dywan", "fabric_pattern_05", 1.1f, new Color(.075f, .075f, .08f)', 'Fotoskan("salon_auto_granit", "granite_tile_04", 2f,',
                   "KB(b, podnosnik, 1095.05f, 1096.05f, FFL0, FFL0 + 2.14f, BZ0 + .14f, BZ0 + .19f);"):
            self.assertIn(s2, SRC)
        # owner 30.11 08:19 ("nic nie wymyślamy ... Żadnych tandetnych rzeczy"): no prop faked from primitive shapes - the
        # wheels, the screens' drawn picture, the car lifts, the red tool cabinets, the tyre stacks, the roof's air handlers
        # are out; the bar's bottles are real models (Poly Haven wine_bottles_01)
        prep = (ROOT / "unity-tools/mistrzowie/prepare_premium_models.py").read_text(encoding="utf-8")
        for gone in ("static void Kolo(", "Material[] szkla", "podnosnikNiebieski", "salon_auto_butelka",
                     "salon_auto_guma", "salon_auto_zaluzja"):
            self.assertNotIn(gone, SRC)
        # Both screens use the owner's imported artwork. Drawing the picture from scratch would violate the brief.
        self.assertIn('var obraz = ObrazWlasciciela("konfigurator");', SRC)
        self.assertEqual(SRC.count("= ObrazKonfiguratora(b, obraz, podglady[0],"), 2)
        self.assertIn("b.QuadUV(obraz,", SRC)
        self.assertNotIn("new Texture2D(", SRC)
        self.assertIn('Model(R.Butelka(rzad + gr * 2 + k), "salon VIP: butelka",', SRC)
        self.assertIn("'wine_bottles_01': {", prep)
        self.assertIn('SETS = ("rock_moss_set_02", "fern_02", "wine_bottles_01")', prep)
        self.assertIn('Butelki = { "alsace", "bordeaux", "burgundy", "champagne" }', (ED / "BraxChampionsRekwizyt.cs").read_text(encoding="utf-8"))
        self.assertNotIn("_EmissionColor", SRC)                               # nothing glows (the owner's rule)

    def test_real_models_and_the_boards_zones(self):
        rek = (ED / "BraxChampionsRekwizyt.cs").read_text(encoding="utf-8")
        for piece in ("R.Sofa", "R.Fotel", "R.FotelKoniak", "R.Krzeslo", "R.Hoker", "R.Stolik", "R.StolikOkragly", "R.StolikBoczny",
                      "R.LampaWiszaca", "R.Roslina", "R.RoslinaNiska", "R.RoslinaMala", "R.Regal", "R.Komoda", "R.Kredens",
                      "R.SkrzynkaNarzedzi", "R.Kanister", "R.Paproc("):
            self.assertIn(piece, SRC); self.assertIn(piece.split(".")[1].rstrip("("), rek)
        # no box furniture left
        for f in ("static void Sofa(", "static void Fotel(", "static void Krzeslo(", "static void Hoker("):
            self.assertNotIn(f, SRC)
        # working screens and monitors from the catalogue, not black boxes
        self.assertGreaterEqual(SRC.count("BraxKatalog.Tv(kat,"), 2); self.assertGreaterEqual(SRC.count("BraxKatalog.Monitor(kat,"), 4)
        # the ceilings' lines of lamps: LED fittings (a black body, a glowing white lens), one row per column module (the
        # board's dense lines), between the columns' lines, none across a void's edge
        self.assertIn("static void Oprawy(", SRC); self.assertNotIn("Downlighty", SRC)
        self.assertIn("for (int k = 0; k < 25; k++)", SRC)
        self.assertIn("b.BoxMinMax(ledBialy, x - .045f, x + .045f, yc - .075f, yc - .06f, z - pol + .03f, z + pol - .03f);", SRC)
        mod, bx0 = const("ModN"), const("BX0")
        linie = [bx0 + mod * (k + .5) for k in range(25)]
        for cx in (1052.4, 1064.8, 1077.2, 1089.6):
            self.assertGreater(min(abs(x - cx) for x in linie), .3 + .06 + .5)   # clear of every column (and the atrium's girders)
        self.assertIn("if (x > AX0 && !atrium && z + pol > AZ0) continue;", SRC)
        # the board's entrance portal, the planters before the glass, the café, the glass sales offices
        for s in ("foreach (float px in new[] { cx0, cx1 - .3f }) KB(b, fascia,", '"KAWIARNIA"', '"FINANSOWANIE / LEASING"',
                  "Przeszklenie(b, false, oz1, ox0, oxm, y, yt, (1060.6f, 1061.8f), true);"):
            self.assertIn(s, SRC)
        # the sales offices leave the way to the stairs' foot behind them (the stairs 1.6 m wide by the south wall)
        oz0 = float(re.search(r"oz0 = ([0-9.]+)f", SRC).group(1))
        self.assertGreater(oz0 - (const("BZ0") + const("Wall") + .25 + 1.6), 1.2)


class Auta(unittest.TestCase):
    def test_six_cars_of_the_collection_unchanged_real_length(self):
        auta = re.findall(r'new Auto \{ plik = "(car_[a-z0-9]+)", nazwa = "([^"]+)", dlugosc = ([0-9.]+)f', SRC)
        # (owner 30.11 17:37 "w tym salonie mają być wszystkie Braxhorn"; 5.12 "W salonie samochodów ponoć miały być tylko auta
        # Braxhorn"): no car of another make - every car on display is a BRAXHORN
        self.assertEqual(auta, [])
        nazwy = re.findall(r'new Auto \{ plik = "[A-Za-z0-9_]+", paczka = (?:PaczkaAut[2345]?|Prestige), nazwa = "([^"]+)"', SRC)
        self.assertEqual(len(nazwy), SRC.count("new Auto { plik ="))
        self.assertTrue(all(n.startswith("BRAXHORN ") for n in nazwy), nazwy)
        bx = re.findall(r'new Auto \{ plik = "([a-z0-9_]+)", paczka = PaczkaAut, nazwa = "([^"]+)", dlugosc = ([0-9.]+)f, x = ([0-9.]+|TurnX)f?, z = ([0-9.]+|TurnZ)f?, yaw = (-?[0-9.]+)f', SRC)
        self.assertEqual(len(bx), 4)
        self.assertEqual(len(nazwy),15)
        self.assertEqual(SRC.count("paczka = Prestige,"),2)
        self.assertNotIn('plik = "l8_bx10011"', SRC)
        import json
        kat = None
        tool = (ROOT / "unity-tools/mistrzowie/salon/auta_salonu.mjs").read_text(encoding="utf-8")
        for plik, nazwa, dl, x, z, yaw in bx:
            self.assertIn("%s: " % plik, tool); self.assertIn("nazwa: '%s'" % nazwa, tool); self.assertIn("dl: %s" % dl, tool)   # the pack's own
        self.assertIn('public const string PaczkaAut = "pojazdy_salon_01";', SRC)
        self.assertIn("export const TARGET = 'pojazdy_salon_01';", tool)
        # the eight places: clear of each other (centres 5.5 m apart at least) and of the columns (1.6 m from a car's centre)
        pts = [(1090.84 if x == "TurnX" else float(x), 294.0 if z == "TurnZ" else float(z)) for _, _, _, x, z, _ in bx]
        for i, a in enumerate(pts):
            for b in pts[i + 1:]:
                self.assertGreater(((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** .5, 5.5, (a, b))
            for cx in (1052.4, 1064.8, 1077.2, 1089.6):
                for cz in (275.333, 288.667):
                    self.assertGreater(((a[0] - cx) ** 2 + (a[1] - cz) ** 2) ** .5, 1.6, (a, cx, cz))
        # the far LOD of each but the configurator's car
        self.assertIn('else if (!string.IsNullOrEmpty(a.paczka)) Lod1(root, copy, a);', SRC)
        self.assertIn("grupa.SetLODs(new[] { new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true)), new LOD(.015f, lod.GetComponentsInChildren<Renderer>(true)) });", SRC)
        # the KOMIS / SKUP AUT wall stays (the board's buy-back desk), no other make before it
        self.assertIn('"KOMIS · SKUP AUT", "Skup aut za gotówkę - wycena na miejscu. W salonie i komisie tylko auta BRAXHORN', SRC)
        # (30.11 23:06: his three new bodies stand on the gallery - test_salon_auta_tripo_20261130.py; no car of the first pack or of KOMIS there)
        self.assertEqual(len(re.findall(r"paczka = PaczkaAut[2345],[^\n]*pietro = true", SRC)), SRC.count("pietro = true"))
        osiedle = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedleAutaModel.cs").read_text(encoding="utf-8")
        for plik, _, dl in auta:
            self.assertIn('{ "%s", %sf }' % (plik, dl), osiedle)              # the estate's own real lengths
        import prepare_kolekcja_aut as p
        for plik, _, _ in auta:
            if plik != "car_rev":
                self.assertIn(plik + ".glb", p.CARS)
        self.assertIn("ramaModelu.localScale = Vector3.one * K;", SRC)
        self.assertNotIn("PlaceWheelsDown(copy, root)", SRC)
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
        self.assertIn("if (atrium) b.BoxMinMax(fascia, cx - .2f, cx + .2f, yA - .7f, yA, AZ0, BZ1 - .25f);", SRC)
        self.assertGreater(tz - const("AZ0"), r + .9 + 5)


if __name__ == "__main__":
    unittest.main()
