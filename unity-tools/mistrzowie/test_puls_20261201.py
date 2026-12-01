"""MIASTO MISTRZÓW - the discotheque PULS (owner 1.12.2026 03:36 "plan budowy dyskoteki masz. Jak puścisz build, to
dyskotekę rób"; 03:56 his plan PULS_plan_budowy_Unity.pdf and his board of nine pictures - encrypted pack
braxhorn-mistrzowie-puls-plan-20261201, the numbers in docs/zlecenia/MISTRZOWIE_PULS_PLAN_20261201.md).
The generator keeps the plan's numbers, the site matches the layout, nothing is faked from blocks. Static, no Unity."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout as L  # noqa: E402

SRC = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs").read_text(encoding="utf-8")


def stala(nazwa):
    m = re.search(r"\b" + nazwa + r" = ([-0-9.]+)f", SRC)
    assert m, nazwa
    return float(m.group(1))


class Puls(unittest.TestCase):
    def test_plan_saved_encrypted_and_written_out(self):
        pack = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-puls-plan-20261201"
        m = json.loads((pack / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(m["files"]), ["puls/zrodlo/PULS_plan_budowy_Unity.pdf", "puls/zrodlo/PULS_plansza_wlasciciel.png"])
        self.assertEqual(sorted(p.name for p in pack.iterdir()), ["manifest.json", "part-000.cms", "recipient.crt", "recipient.pem.enc"])
        # the repository is public: his files nowhere in the clear
        self.assertFalse([p for p in (ROOT / "docs").rglob("*PULS*") if p.suffix.lower() in (".pdf", ".png", ".jpg")])
        doc = (ROOT / "docs/zlecenia/MISTRZOWIE_PULS_PLAN_20261201.md").read_text(encoding="utf-8")
        for t in ("40 × 32 m", "X 8–32, Z 8–25", "X 12–28, Z 25–29", "4,80 × 4,80 m", "13,50 m", "26 / 24 stopnie"):
            self.assertIn(t, doc)

    def test_the_plans_numbers(self):
        # plan 01: 40 x 32 m, walls 0.40, entrance X 17..23, dance floor / void X 8..32 from Z 8, stage X 12..28, Z 25..29, +0.60
        self.assertEqual((stala("PW"), stala("PD"), stala("Wall")), (40, 32, .4))
        self.assertEqual((stala("DoorX0"), stala("DoorX1")), (17, 23))
        self.assertEqual((stala("VoidX0"), stala("VoidX1"), stala("VoidZ0"), stala("VoidZ1")), (8, 32, 8, 31.6))
        self.assertEqual((stala("StageX0"), stala("StageX1"), stala("StageZ0"), stala("StageZ1"), stala("StageH")), (12, 28, 25, 29, .6))
        # owner 1.12 04:51, of the pictures of the plan built 1:1: "Za mały ten budynek, to nie jest premium" - the plan's
        # unit is 1.5 m (60 x 48 m) and the storeys higher: 0 / +5.40 / +10.40, the roof's top 16.00 (the plan: "wymiary
        # proponowane, do zatwierdzenia"); gallery slabs 0.30, the stairs still "ok. 17-18 cm" a riser
        self.assertEqual(stala("Skala"), 1.5)
        self.assertIn("static float PX(float x) => BX0 + x * Skala;", SRC); self.assertIn("static float PZ(float z) => BZ0 + z * Skala;", SRC)
        for t in ("F1 = FFL0 + 5.4f", "F2 = FFL0 + 10.4f", "RoofB = FFL0 + 15.4f", "RoofT = FFL0 + 16f", "Slab = .3f", "Risers = { 30, 28 }"):
            self.assertIn(t, SRC)
        for n, storey in ((30, 5.4), (28, 5.0)):
            self.assertTrue(.17 <= storey / n <= .18 + 1e-9)                      # "ok. 17-18 cm"
        # what keeps its real size although the plan grew: a tread 0.30 m, a balustrade bay at most 1.5 m
        self.assertIn("Tread = .30f / Skala", SRC); self.assertIn("BalBay = 1.5f / Skala", SRC)
        # plans 02 / 03: no slab in the void - the galleries' slabs stop at X 8 / 32, the link at Z 8
        self.assertIn("Strop(b, y, 7f, 33f, Wall, VoidZ0);", SRC)
        self.assertIn("Strop(b, y, Wall, VoidX0, 7f, PD - Wall); Strop(b, y, VoidX1, PW - Wall, 7f, PD - Wall);", SRC)
        # three boxes a side on each gallery, six booths a side on the ground: 2 x (2 x 3 + 6) = 24
        self.assertIn("for (int p = 1; p <= 2; p++) Galeria(b, p);", SRC)

    def test_step_2_the_halls_own_light_and_finish(self):
        # owner 1.12 04:26, of the first pictures: "To na pewno nie wygląda tak, jak ma wyglądać" - the hall read grey
        # (white room light, the shadowless city sun on the floors through the roof, a tile grid on the walls)
        klub = SRC[SRC.index("static void Klub("):SRC.index("// ---- plan coordinates -> the world")]
        for t in ('"_SkyColor", KlubNiebo', '"_GroundColor", KlubZiemia', 'm.SetFloat("_SunIntensity", 0f);'):
            self.assertIn(t, klub)
        for m in ("parkiet", "posadzka", "sufit", "blat", "welur"):
            self.assertRegex(SRC, r"Klub\(" + m + r", [0-9.]+f\)")
        self.assertNotIn("concrete_tile_facade", SRC)                              # no tile grid on the walls
        # owner 16:19 "tam są tekstury? Marmury itd.": the hall's stone is a veined marble that shows (Poly Haven
        # grey_cartago_03, registered for the build) - floors, the galleries' fronts, the bars' fronts and tops (the walls
        # are wood since 17:31: test_the_material_plan_doors_and_console)
        for mid in ("puls_posadzka", "puls_parkiet", "puls_czolo_kamien", "puls_marmur_bar", "puls_blat"):
            m = re.search(r'Fotoskan\("' + mid + r'", "grey_cartago_03", [0-9.]+f, new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\), MeanCartago03\)', SRC)
            self.assertIsNotNone(m, mid); self.assertGreaterEqual(min(float(g) for g in m.groups()), .10, mid)
        tools = ROOT / "unity-tools/mistrzowie"
        self.assertIn("'grey_cartago_03',", (tools / "prepare_assets.py").read_text(encoding="utf-8"))
        fx = json.loads((tools / "pbr-provider-preflight.json").read_text(encoding="utf-8"))["grey_cartago_03"]
        for kind in ("Diffuse", "nor_gl", "Rough", "arm"):
            self.assertTrue(fx[kind]["4k"]["jpg"]["url"].startswith("https://dl.polyhaven.org/file/ph-assets/Textures/jpg/4k/grey_cartago_03/"))
        # two floors never in one plane: the slab under the building 20 mm under the finish, which covers the whole footprint
        self.assertIn("KW(b, granit, wx0, wx1, Y - .3f, FFL0 - .02f, wz0, wz1);", SRC)
        self.assertIn("B(b, posadzka, 0f, PW, -.02f, 0f, 0f, PD);", SRC)
        # the board's hall: lit gallery fronts, slatted walls, the owner's back-bar units (his library) and the region's stool
        wyk = SRC[SRC.index("static void Wykonczenie("):SRC.index("// a box truss 0.3 m")]
        for t in ("B(b, czoloK,", "Bm(lamelaTlo,", "Lamel++"):
            self.assertIn(t, wyk)
        self.assertIn("Wykonczenie(b);", SRC)
        self.assertIn('BraxMiastoAssety.Model(R.Biblioteka, "bar_polki_butelki_windupbird")', SRC)
        self.assertEqual(SRC.count("R.HokerSkorzany(korzen, b,"), 2)
        # still not in the city: lamps, loudspeakers and the DJ's players wait for real models (nothing faked from blocks)
        self.assertIn("public const bool WSwiecie = false;", SRC)

    def test_the_boards_beams_of_light(self):
        # owner 1.12 16:06, his board sent again: "Widzisz to, jak na tym obrazku ta impreza wygląda? Tak, żeby wyglądała
        # jak na tym obrazku" - the board's hall is made by its beams: see-through cones of light and their pools on the
        # floor, in the board's three colours, lit by nothing but themselves, never in the floor's plane
        self.assertIn("Snopy(b);", SRC)
        snop = SRC[SRC.index("static void Snop("):SRC.index("static void Snopy(")]
        for t in ("b.Quad(snop[barwa],", "b.Triangle(poswiata[barwa],", "b.Triangle(plama[barwa], dokad + up,"):
            self.assertIn(t, snop)
        self.assertIn('foreach (var m in new[] { snop[i], plama[i], poswiata[i] }) { m.SetFloat("_SunIntensity", 0f); m.SetFloat("_AmbientIntensity", 0f);', SRC)
        self.assertIn("float yr = RoofB - FFL0 - 2.6f, yf = .014f;", SRC)             # the pools 14 mm over the finish
        # lamp bodies on the trusses still wait for a real model: none is faked here
        self.assertNotIn("moving head", snop.lower())

    def test_real_sofas_and_the_djs_real_gear(self):
        # owner 1.12 16:27: "gdzie zajebiste stanowisko DJ, gdzie VIP room, gdzie strefa sof" - the booths' seating was
        # velvet-coloured blocks: it is the region's real tufted leather sofa now (Poly Haven sofa_02), an L on the ground
        # floor, a U on the galleries, a bottle on the VIP's tables; no block seating is left
        loza = SRC[SRC.index("static void Loza("):SRC.index("Loz++;")]
        self.assertIn('R.Postaw(korzen, R.Sofa, "PULS loża | sofa pikowana"', loza)
        self.assertIn("if (vip) Butelka(", loza)
        self.assertNotIn("Lb(welur", loza)
        self.assertIn("prawa ? -90f : 90f, true, p == 2);", SRC)
        # the DJ's console carries the game's own real club models (the NOVA club's, credited), never blocks; a missing
        # model is a build warning
        nova = SRC[SRC.index("static void Nova("):SRC.index("static void Butelka(")]
        self.assertIn('AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Source/Claude/Nova/" + plik)', nova)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PULS_NOVA_BRAK: "', nova)
        self.assertIn('Nova("dj_mixer.glb"', SRC); self.assertIn('Nova("laser_light.glb"', SRC)
        for f in ("dj_mixer.glb", "laser_light.glb", "CREDITS.md"):
            self.assertTrue((ROOT / "unity-city/Assets/Source/Claude/Nova" / f).is_file(), f)

    def test_vip_stage_and_outside_of_16_27(self):
        # owner 1.12 16:27 "gdzie VIP room ... gdzie zdjęcia z zewnątrz": the VIP level's boxes are alcoves (partitions
        # 2.3 m, gold caps) under a gold-framed VIP plate; the stage's LED wall has its equaliser; outside the sides carry
        # the neon pulse, the rear its roller shutters, DOSTAWY and wall lights, the car park a planted bed with palms
        self.assertIn("float hs = vip ? 2.3f : 1.25f; var czapa = vip ? zloto : czern;", SRC)
        self.assertIn('"VIP", P(M(.525f), y + 2.32f, z), prawa ? -90f : 90f, .55f', SRC)
        self.assertIn("for (int i = 0; i < 48; i++)", SRC[SRC.index("static void Scena("):SRC.index("static void Krata(")] if "static void Krata(" in SRC else SRC)
        zew = SRC[SRC.index("static void Zewnatrz2("):SRC.index("static void Butelka(")]
        for t in ("b.Tube(ledMagenta, P(x, H - 5.5f + h0 * 2.4f", "B(b, roleta,", '"DOSTAWY"', "KW(b, kraweznik, bx0, bx1, Y, Y + .3f, bz0, bz1);"):
            self.assertIn(t, zew)
        self.assertIn("Zewnatrz2(b);", SRC)
        self.assertIn("miejsca.Add(new Vector3(X1 - 3.9f, Y + .31f, z));", SRC)
        self.assertIn("'painted_metal_shutter'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8"))

    def test_the_outside_is_masonry_not_grey_strips(self):
        # owner 1.12 16:48, of the six pictures: "stanowczo nie. Z zewnątrz, co to jest? Nie ma tam wykończenia, jakieś
        # szare słupy" - the body is dark coursed stone, the piers cream ashlar (real masonry scans), with a coping, two
        # string courses and base blocks; no grey tile strips, no near-black tiles
        self.assertIn('SourceMaterial("puls_kamien", "rustic_stone_wall"', SRC)
        self.assertIn('SourceMaterial("puls_cegla", "rustic_stone_wall"', SRC)
        # 17:12 "te słupy szare ... żadnego szarego wykończenia, zajebista cegła ... listwy białe złote mogą być": the piers
        # are brick, the outside's lines of light gold - no white or warm-white line is left in the elevations' code
        self.assertIn('SourceMaterial("puls_pilaster", "exterior_wall_cladding_02"', SRC)
        for a, e in (("static void Elewacje(", "static void Led("), ("static void Kinkiet(", "static void KinkietBok("), ("static void Zewnatrz2(", "static void Butelka(")):
            blok = SRC[SRC.index(a):SRC.index(e, SRC.index(a) + 10)]
            self.assertNotIn("ledBialy", blok, a); self.assertNotIn("ledCieply", blok, a); self.assertIn("ledZloty", blok, a)
        self.assertNotIn('"puls_pilaster", "granite_tile_04"', SRC)
        zew = SRC[SRC.index("static void Zewnatrz2("):SRC.index("static void Butelka(")]
        self.assertIn("foreach (float yg in new[] { DoorH + 2.1f, H - 1.25f })", zew)      # the string courses
        self.assertIn("B(b, czern, -o, PW + o, H - .04f, H + .2f, -o, -d);", zew)           # the coping
        tools = (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
        for slug in ("'rustic_stone_wall'", "'exterior_wall_cladding_02'"):
            self.assertIn(slug, tools)
        self.assertIn("foreach (float dx in new[] { -24f, 24f })", SRC)                    # the flags clear of the sign
        # 16:54 "nadal nic nie ma. Działaj": the roof line steps as on the board (a set-back attic over the centre, its
        # corner piers as towers, a set-back band on the wings), light lies on the paving, the car park has its lamps
        for t in ("B(b, kamien, 10.2f, 29.8f, H + 1.2f, H + 3.2f, -d - .1f, 1.6f);", "B(b, pilaster, px, px + 1f, H + 1f, H + 4.2f,",
                  "Plama(plamaCiepla,", "Plama(plamaFiolet,", "Latarni++"):
            self.assertIn(t, zew)

    def test_the_owners_murals_console_and_speakers(self):
        # owner 1.12 16:56-17:00: three pictures of his own - "PULS" on the DJ console's front ("ładną, drewnianą ... po
        # bokach drewno, u góry zajebisty sprzęt ... głośniki muszą być"), the DJ and her dancers "za DJ-em. Mural, nie
        # plakat", the stone head "na ścianę za barem ... i na to półki poukładasz". The repository is public: they live
        # only in the encrypted pack, never in the clear.
        pack = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-puls-grafiki-20261201"
        man = json.loads((pack / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(man["files"]), ["grafiki/mural_bar.png", "grafiki/mural_front.png", "grafiki/mural_konsola_dj.png",
                                                 "grafiki/mural_scena.png", "grafiki/wzor_wejscie.png"])
        for part in man["parts"]:
            self.assertEqual((pack / part["name"]).stat().st_size, part["bytes"])
        self.assertFalse(any(ROOT.glob("unity-city/Assets/Source/Mistrzowie/PulsWlasciciel/**/*.png")))
        inst = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-puls-grafiki-20261201", "PulsWlasciciel",', inst)
        # 17:03, his picture of the entrance and its mural "PULS CLUB": "tak zrób wejście do klubu, a resztę jak w projekcie
        # - elewacja, słupy itd." - the mural is the centre block's whole front between its corner piers (30 x 16.9 m,
        # 16 : 9), the doors cut out of its foot; the wings keep the project's piers and recesses
        self.assertIn("float fx0 = 10f, fx1 = 30f, fy0 = .1f, fy1 = H + 1f, fz = zs - .015f;", SRC)
        self.assertIn("Q(fx0, DoorX0, fy0, fy1); Q(DoorX1, fx1, fy0, fy1); Q(DoorX0, DoorX1, DoorH, fy1);", SRC)
        self.assertAlmostEqual((30 - 10) * 1.5 / (16 + 1 - .1), 16 / 9, delta=.01)
        self.assertIn("Slupkow++", SRC); self.assertIn('"PULS | palma w donicy przy wejściu"', SRC)
        for n in ("mural_konsola_dj", "mural_scena", "mural_bar", "mural_front"):
            self.assertIn('Obraz("' + n + '")', SRC)
        # a mural is a wall, not a poster: the stage's is 14 plan units (21 m) wide from the stage's floor up
        self.assertIn("float mx0 = StageX0, mx1 = StageX1, my0 = StageH + .2f, my1 = StageH + .2f + (StageX1 - StageX0) * Skala * 9f / 16f", SRC)
        # (the console itself: test_the_material_plan_doors_and_console)
        glo = SRC[SRC.index("static void Glosnik("):SRC.index("public const string GrafikiFolder")]
        for t in ("new Vector3(.34f, .54f, .30f) * s", "b.Cylinder(membrana,", "Glosnikow++"):
            self.assertIn(t, glo)                                                 # the game's own speaker design, at club size
        self.assertGreaterEqual(SRC.count("Glosnik(b, P("), 2)

    def test_the_material_plan_doors_and_console(self):
        # owner 1.12 17:30-17:31, of the pictures: "akurat ta kostka tu nie pasuje, może czarny marmur?"; "ta konsola ...
        # słabo wygląda"; "wejście do kibli takie otwierane ... za dużo tych kibli, wszędzie kible widzę"; "podłoga mogła
        # być chyba w innym kolorze niż ściany ... nie masz planu, nie badasz tekstur, które by pasowały"
        tools = ROOT / "unity-tools/mistrzowie"
        fx = json.loads((tools / "pbr-provider-preflight.json").read_text(encoding="utf-8"))
        prep = (tools / "prepare_assets.py").read_text(encoding="utf-8")
        # the walls and the console / doors are the two finishing woods of HIS Poly Haven list, both in the build's assets
        self.assertIn('Fotoskan("puls_sciana", "dark_paneled_wood", 4.2f,', SRC)
        self.assertIn('Fotoskan("puls_drewno", "lacquered_cherry_wood", 1.0f,', SRC)
        for slug in ("dark_paneled_wood", "lacquered_cherry_wood"):
            self.assertIn(slug, fx); self.assertIn("'" + slug + "'", prep)
        self.assertNotIn("smoked_walnut_veneer", SRC)
        # the floor is violet stone, the walls warm wood: the walls take the warm interior light, not the club's violet
        self.assertIn("BraxChampionsInteriorLight.Apply(sciana, 1.0f); sciana.SetFloat(\"_SunIntensity\", 0f);", SRC)
        self.assertNotRegex(SRC, r"Klub\(sciana,")
        # the forecourt and the walks are black marble (the veined marble near black), the slab under the building is not seen
        m = re.search(r'plac = BraxChampionsFoundation\.Fotoskan\("puls_plac", "grey_cartago_03", [0-9.]+f, new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\), MeanCartago03\)', SRC)
        self.assertIsNotNone(m); self.assertLessEqual(max(float(g) for g in m.groups()), .13)
        teren = SRC[SRC.index("static void Teren("):SRC.index("// the red carpet from the sidewalk")]
        self.assertEqual(teren.count("KW(b, plac,"), 3); self.assertEqual(teren.count("KW(b, granit,"), 1)
        # no doorway of the hall stands open and none carries lit letters: four toilets' doors, two staff doors, the
        # backstage's - shut leaves with a small plate
        self.assertEqual(SRC.count('Drzwi(b, '), 4)                                # the ground's toilets and staff doors (both sides), a gallery's toilets (two levels), the backstage: 7 doors
        self.assertNotRegex(SRC, r'Text\(b, [A-Za-z0-9 ?:=]+, czern, (p == 2 \? "WC VIP" : )?"WC"')
        drzwi = SRC[SRC.index("static void Drzwi("):SRC.index("static void KinkietSali(")]
        for t in ("Bx(drewno,", "true);", "Bx(zloto,", ".09f, .008f,", "Drzwi_++"):
            self.assertIn(t, drzwi)
        # the piers' wall lights are gold fittings with amber light, not white strips
        self.assertEqual(SRC.count("KinkietSali(b, prawa,"), 2)
        self.assertNotIn("B(b, ledCieply, xf, xf + .03f,", SRC)
        m = re.search(r'ledCieply = BraxChampionsHarbour\.Surface\("puls_led_cieply", new Color\(1f, ([0-9.]+)f, ([0-9.]+)f\)', SRC)
        self.assertLess(float(m.group(2)), .6)                                    # amber, not white
        # the console: a body with his mural 3 : 1, two wings turned to the floor with bars of light, gear that shows
        self.assertIn("float kz = StageZ0 + 1.2f, kx0 = 17.4f, kx1 = 22.6f, kh = 2.6f, pod = 1.6f;", SRC)
        self.assertIn("float ux0 = 20f - 2.4f, ux1 = 20f + 2.4f, uy0 = StageH + .1f, uy1 = StageH + 2.5f", SRC)
        self.assertAlmostEqual((2.4 * 2 * 1.5) / (2.5 - .1), 3.0, delta=.01)
        self.assertIn("const float Lw = 3f, Tw = .7f, zak = .45f, kat = 28f;", SRC)
        import math
        # a wing with its top's overhang stays on the stage (its front edge at plan Z 25)
        self.assertLess((3 * math.sin(math.radians(28)) + .16) / 1.5, 1.2)
        # the stairs (8 treads of 28 cm) end behind the wings
        self.assertLess(8 * .28, 3 * math.cos(math.radians(28)))
        kon = SRC[SRC.index("float kz = StageZ0 + 1.2f"):SRC.index("// THE LOUDSPEAKERS")]
        for t in ('Nova("dj_mixer.glb"', 'Nova("laser_light.glb"', "Glosnik(b, P(", "W.Kolizja(", "hw = kh - .1f"):
            self.assertIn(t, kon)

    def test_the_long_bar_and_no_static_beams(self):
        # owner 1.12 17:10: "weź te światła powyłączaj, bo nie mogę ocenić lokalu ... jak na dużą imprezę bar jest do dupy,
        # jak na wiejską, taki mały, murale byle jak zrobione ... powoli i dokładnie"
        self.assertIn("public const bool SnopyWlaczone = false;", SRC); self.assertIn("if (SnopyWlaczone) Snopy(b);", SRC)
        self.assertIn("Bar(b, prawa, 0f, 8.4f, 20.8f);", SRC)                       # 12.4 plan units = 18.6 m a side
        bar = SRC[SRC.index("    static void Bar("):SRC.index("    static void Flaszka(")]
        # his mural whole in the middle, in a gold frame, no shelf across its face; walls of bottles either side
        self.assertIn("float zc = (z0 + z1) * .5f, mw = (top - cab) * 16f / 9f / Skala * .5f;", bar)
        self.assertEqual(bar.count("b.QuadUV(mural,"), 1)
        self.assertIn("for (int i = 0; i < 5; i++)", bar); self.assertIn("Bb(polkaTlo,", bar); self.assertIn("b.Tube(zloto,", bar)
        self.assertNotIn("Loza(b, M(1.9f)", SRC)                                    # the wall column of booths made way

    def test_the_light_show_is_r1s(self):
        # owner 1.12 16:57: "światełka, kula, lasery na dyskotece mają być takie same jak miasto R1. Tak samo mają mrugać.
        # Tam jest zajebiście zrobione." - R1's club NOVA rebuilt part for part and driven by the same runtime component
        ef = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPulsEfekty.cs").read_text(encoding="utf-8")
        self.assertTrue((ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPulsEfekty.cs.meta").is_file())
        self.assertIn("efekty.gameObject.AddComponent<BraxNovaEfekty>()", ef)
        self.assertTrue((ROOT / "unity-city/Assets/Claude/Runtime/BraxNovaEfekty.cs").is_file())
        for shader in ("Braxhorn/NovaIskry", "Braxhorn/NovaKropki", "Braxhorn/WnetrzaPromien"):
            self.assertIn('"' + shader + '"', ef)
        for sh in ("NovaIskry.shader", "NovaKropki.shader", "BraxWnetrzaPromien.shader"):
            self.assertTrue((ROOT / "unity-city/Assets/Claude/Shaders" / sh).is_file(), sh)
        # R1's counts and names (BraxStrob finds the beams by "wachlarz" / "snop"): 56 sparks, 260 spots, fans of 7 beams
        nova = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxMiastoNova.cs").read_text(encoding="utf-8")
        for t in ("i < 56", "i < 260", "2.39996f", "46f, 7,"):
            self.assertIn(t, ef); self.assertIn(t, nova)
        for n in ('"Kula lustrzana (obrót)"', '"Wachlarz promieni lasera "', '"Snop głowicy"', '"disco_ball.glb"', '"laser_light.glb"'):
            self.assertIn(n, ef)
        # the generator hangs it on the truss ring: four lasers, six heads, the six lamps over the floor
        self.assertIn("BraxChampionsPulsEfekty.Zbuduj(korzen,", SRC)
        self.assertIn("if (nr++ < 6 && l) parkietu.Add(l);", SRC)
        self.assertEqual(SRC[SRC.index("var lasery = new[]"):SRC.index("var glowice = new[]")].count("NaPierscieniu("), 4)
        self.assertEqual(SRC[SRC.index("var glowice = new[]"):SRC.index("Vector3 smin")].count("NaPierscieniu("), 6)
        # the player the component looks for is this region's player too
        self.assertTrue(any("BraxGymPlayer" in f.read_text(encoding="utf-8", errors="ignore") for f in (ROOT / "unity-city/Assets/Mistrzowie").glob("*.cs")))

    def test_balustrades_in_bays_with_posts(self):
        # owner 30.11 (the global rule): "nie rób takiej jednej całej rampy, rób takie przedziałki"; plans 02 / 03: 1.20 m,
        # solid below, metal above, a violet line on the gallery's edge
        self.assertEqual(stala("BalH"), 1.2)
        cialo = SRC[SRC.index("static void Balustrada("):SRC.index("// ================================================================ the elevations")]
        self.assertIn("int n = Mathf.Max(1, Mathf.CeilToInt(L / BalBay));", cialo)
        self.assertIn("for (int i = 0; i <= n; i++)", cialo)                      # a post at every division
        self.assertIn("b.Tube(ledFiolet", cialo)

    def test_site_matches_the_layout_and_is_registered(self):
        x, z, w, d = L.PULS_SITE
        self.assertEqual((stala("X0"), stala("X1"), stala("Z0"), stala("Z1")), (x, x + w, z, z + d))
        self.assertEqual(L.PULS_DRIVE_STRIPS, [(stala("AisleX0"), stala("RoadZEdge"), stala("AisleX1") - stala("AisleX0"), 7.0)])
        # in the world only once finished: the generator's switch and the layout's go together (a reserved site with no
        # building would be a hole in the city's lawn, a building on an unreserved site would stand in the grass)
        w_swiecie = 'public const bool WSwiecie = true;' in SRC
        self.assertIn('public const bool WSwiecie = ' + ('true' if w_swiecie else 'false') + ';', SRC)
        self.assertEqual(L.PULS_W_SWIECIE, w_swiecie)
        self.assertEqual(L.PULS_SITE in L.MOUTH_CUTS, w_swiecie); self.assertEqual(L.PULS_DRIVE_MOUTHS[0] in L.DRIVE_MOUTHS, w_swiecie)
        # the building inside its site, the forecourt before the front, nothing on a road's sidewalk, clear of the neighbours
        bx, bz = stala("BX0"), stala("BZ0")
        self.assertTrue(x < bx and bx + 40 * 1.5 < x + w and z + 10 <= bz and bz + 32 * 1.5 < z + d)
        self.assertGreaterEqual(z, 70 + 17); self.assertLessEqual(x + w, 800 - 17)
        self.assertGreaterEqual(x, 632 + 40)                                      # the aquapark ends at x 632
        inv = json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))["buildings"]
        for b in inv:
            poza = b["x"] + b["w"] / 2 <= x or b["x"] - b["w"] / 2 >= x + w or b["z"] + b["d"] / 2 <= z or b["z"] - b["d"] / 2 >= z + d
            self.assertTrue(poza, b["id"])
        builds = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertEqual(builds.count("if(BraxChampionsPuls.WSwiecie)BraxChampionsFoundation.Optional(\"dyskoteka PULS (Z70 / X800)\",()=>BraxChampionsPuls.Zbuduj(null));"), 1)
        self.assertTrue((ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs.meta").exists())

    def test_nothing_faked_and_every_surface_a_scan(self):
        # the owner's rules: no props made of blocks (the lamps, loudspeakers, players wait for real models), every surface
        # textured, the lines of his board are LED light, black is black
        for brak in ("moving heads", "loudspeakers", "basins and toilets"):
            self.assertIn(brak, SRC[:SRC.index("public static class")])
        mat = SRC[SRC.index("static void Materialy()"):SRC.index("// ---- plan coordinates")]
        self.assertGreaterEqual(mat.count("Fotoskan(") + mat.count("SourceMaterial(") + mat.count("LibraryMetal("), 18)
        for led in ("puls_led_fiolet", "puls_led_magenta", "puls_led_bialy"):
            self.assertIn(led, mat)
        self.assertIn('"velour_velvet"', mat)                                    # "śliwkowy welur"
        self.assertNotIn("PrimitiveType", SRC)


if __name__ == "__main__":
    unittest.main()
