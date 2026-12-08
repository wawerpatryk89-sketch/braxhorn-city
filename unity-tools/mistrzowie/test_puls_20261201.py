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
        self.assertEqual((stala("StageX0"), stala("StageX1"), stala("StageZ0"), stala("StageZ1")), (12, 28, 25, 29))
        self.assertEqual(stala("StageH"), 1.2)                                      # (19:40 the board 1:1: its lip 0.43 of the desk; the plan said +0.60)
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
        for t in ('"_SkyColor", niebo', '"_GroundColor", KlubZiemia', 'm.SetFloat("_SunIntensity", 0f);', "=> Klub(m, moc, KlubNiebo);"):
            self.assertIn(t, klub)
        # (18:57, the hall beside the board: "nic nie jest podobne" - its floor read violet) the floors take grey light with a
        # violet cast, the rest of the hall the club's violet
        self.assertIn("Klub(parkiet, 1.15f, KlubPodlogaNiebo); Klub(posadzka, 1.0f, KlubPodlogaNiebo);", SRC)
        for m in ("parkiet", "posadzka", "sufit", "blat", "welur", "czoloK"):
            self.assertRegex(SRC, r"Klub\(" + m + r", [0-9.]+f(, KlubPodlogaNiebo)?\)")
        self.assertNotIn("concrete_tile_facade", SRC)                              # no tile grid on the walls
        # (owner 18:20, his board "1 do 1"; 17:31 "podłoga mogła być w innym kolorze niż ściany") the floors are the board's
        # dark polished stone tiles (Poly Haven granite_tile), the galleries' and bars' fronts and the tops a veined marble
        # (grey_cartago_03); the walls matt charcoal - the floor's tiles and the walls never one surface
        # 19:36 "dałeś podłogę, którą się daje na zewnątrz ... żadna nie nadaje się do środka"; 19:40 of five indoor floors
        # "chyba trójka" (a chequer); 23:38 the cream one "na pewno nie", grey banned; 23:51 "Podłoga A": the tables' and
        # bars' black marble with white veins (Nero Marquina from Poly Haven Marble Rock 02), polished, no chequer left
        for mid in ("puls_posadzka", "puls_parkiet"):
            self.assertIn('SourceMaterialMaps("' + mid + '", "nero_marquina", "marble_rock_02", 1.6f, Color.white)', SRC)
            self.assertNotRegex(SRC, r'Fotoskan\("' + mid + r'", "floor_tiles_06"')
        # 2.12 00:07 the cash desk's own light: a linear LED pendant (not the bar's domes) and two downlights, real lights
        self.assertIn('W.Lampa("PULS | kasa (lampa nad ladą)"', SRC); self.assertIn('W.Lampa("PULS | kasa (oczka)"', SRC)
        self.assertIn("new Vector3(.075f, .06f, 1.80f)", SRC)
        # 00:10 "kasa jest tak schowana ... nic nie jest wykończone": the counter in the corridor wall's opening, flush with it
        # (a ticket window as the cloakroom opposite), the cashier's room clad as the corridor, its cabinets and downlights
        self.assertIn("const float cx0 = PortalX1, cx1 = PortalX1 + .5f, cz0 = 2.05f, cz1 = 4.55f;", SRC)
        self.assertNotIn("KB(b, marmurBar, 24.8f, 26.6f", SRC)
        self.assertIn("static void Okladzina(", SRC); self.assertEqual(SRC.count("Okladzina(b, "), 12)   # the cashier's room 4, the backstage 4 (2.12 01:53), the guards' 4 (02:05)
        # 02:05 the staff's rooms finished: the guards' CCTV desk and lockers, the store's shelving, kegs and crates, the bar's
        # back room's fridges, shelving and desk
        self.assertIn("PokojeObslugi(b);", SRC)
        ob = SRC[SRC.index("static void PokojeObslugi("):SRC.index("static void LiniaSufitu(")]
        for t in ("BraxKatalog.Monitor(ctx,", "FotelBiurowy(b,"):
            self.assertIn(t, ob)
        # 02:24 "zamykaj te zaplecze i magazyn, wyjebać go": the store and the bar's back room not built, their PERSONEL doors
        # and the store's deliveries' door shut for good (no BraxCityDoor), the shelving / kegs / crates helpers gone
        for t in ("Regal(b,", "Beczka(b,", "Skrzynka(b,", "BraxKatalog.Laptop(ctx,", '"PULS | magazyn"', '"PULS | zaplecze baru"'):
            self.assertNotIn(t, ob)
        for t in ("static void Regal(", "static void Skrzynka(", "static void Beczka("):
            self.assertNotIn(t, SRC)
        self.assertIn('Drzwi(b, true, StageZ0, .2f, Mathf.Min(M(5f), M(6.2f)), Mathf.Max(M(5f), M(6.2f)), 0f, 2.2f, -1, "PERSONEL", true, false, false, null, false);', SRC)
        self.assertIn("Drzwi(b, true, PD - .24f, .1f, 3f, 5.4f, .02f, 2.54f, -1, null, false, false, false, czern, false);", SRC)
        drz = SRC[SRC.index("static void Drzwi("):SRC.index("static void KinkietSali(")]
        self.assertIn("Material skrz = null, bool otwierane = true)", drz)
        self.assertLess(drz.index("if (!otwierane) { Drzwi_++; return; }"), drz.index("AddComponent<BraxCityDoor>()"))
        # 02:37 "nie czarną ścianę ... bez tekstu, bez niczego"; 03:07 "wypierdol całą łazienkę ... zamuruj je w pizdu, nie ma być
        # żadnej łazienki u góry": the back of the right balcony walled up - no door, nothing inside, no mirrors; the wall on
        # the void's edge (not the balustrade) and the wall at Z 25 both faced in Nero Marquina on gold joints
        self.assertIn("Zamurowanie(b, y, h);", SRC); self.assertIn("Mur(b, sciana, true, StageZ0, .15f, VoidX1, PW - Wall, y, y + h);", SRC)
        self.assertIn("if (!prawa) Balustrada(b, VoidX0, StageZ0, VoidX0, PD - Wall, y);", SRC)
        self.assertNotIn("Balustrada(b, prawa ? VoidX1 : VoidX0, StageZ0", SRC)
        for t in ("ToaletyBalkon(", "Umywalnia(", '"WC VIP"', 'PULS | WC balkon'):
            self.assertNotIn(t, SRC)
        zm = SRC[SRC.index("static void Zamurowanie("):SRC.index("static void MarmurSciana(")]
        for t in ("MarmurSciana(b, false, VoidX1, -1f,", "MarmurSciana(b, true, StageZ0, -1f,", "KinkietSali(b, true,"):
            self.assertIn(t, zm)
        for t in ("BraxChampionsMirror", "W.Lampa(", "InteriorDoor", "Drzwi("):
            self.assertNotIn(t, zm)
        # 03:24 "kompresja wszystkiego": his pictures ASTC 4x4 at 2048 on the phone (as the region's murals), no CPU copy
        ob = SRC[SRC.index("static Material Obraz("):SRC.index("static void Butelka(")]
        for t in ("android.format = TextureImporterFormat.ASTC_4x4;", "android.maxTextureSize = 2048;", "ti.isReadable = false;", "ti.SetPlatformTextureSettings(android);"):
            self.assertIn(t, ob)
        # 03:22 the black block either side of the stage (photo 41) and the stage's side walls in the same marble
        self.assertIn("MarmurSciana(b, true, StageZ0, -1f, Mathf.Min(M(VoidX0), M(StageX0)), Mathf.Max(M(VoidX0), M(StageX0)), 0f, H1, out _, out _);", SRC)
        self.assertIn("MarmurSciana(b, false, prawa ? StageX1 : StageX0, prawa ? -1f : 1f, StageZ0, StageZ1, StageH, H1 - StageH, out _, out _);", SRC)
        ms = SRC[SRC.index("static void MarmurSciana("):SRC.index("// ================================================================ the galleries")]
        self.assertIn("Bw(marmurBar, u0, u1, m0, m1, 0f, .012f);", ms); self.assertIn("Bw(zloto,", ms)
        # 03:12 "Ty to nazywasz schodami?" / 03:14 "zrób porządne schody": the risers stood a step too low (floating slats); now
        # solid marble flights (closed risers, gold nosing, step light), stringers to a smooth underside, glass balustrade with a
        # gold rail on the open side, a gold wall rail, the stairwells clad in the corridor's panels, a lamp over each landing
        sch = SRC[SRC.index("static void Schody("):SRC.index("/// <summary>The balustrade of plans 02 / 03")]
        for t in ("Bieg(b, prawa, 3.8f, 5.3f, StairZ, zA1, y0, pol, rise, false, y0);", "Bieg(b, prawa, 2.2f, 3.7f, zA1, StairZ, yL, Risers[p] - pol, rise, true, y0);",
                  "OkladzinaY(b, true, 7f, -1f, xa, xe, y0, y1, (d0, d1, 2.3f));", 'W.Lampa("PULS | schody "', "W.Rampa("):
            self.assertIn(t, sch)
        for t in ("Bx(czern, 3.82f, 5.28f, yt - rise", "b.Tube(stal, P(M(5.26f)", "Bx(czern, 3.7f, 3.8f"):
            self.assertNotIn(t, sch)
        bg = SRC[SRC.index("static void Bieg("):SRC.index("// a wall along X (plane z = c .. c + t)")]
        for t in ("Bx(posadzka, xa + .004f, xb - .004f, yt - rise, yt, z0, z1);", "Bx(zloto,", "Bx(ledCieply,", "Q2(marmurBar,", "Q2(szkloBal,", "Nos(z) + .95f"):
            self.assertIn(t, bg)
        # 02:30 the plates (PERSONEL, the balconies' WC) on the approach side, the frame's side - not inside the room
        self.assertIn("float zOut = (wzdluzX ? 1f : -1f) * strona;", drz); self.assertIn("float mid = c + t * .5f, wf = strona > 0 ? c + t : c", drz)
        # 01:53 the backstage finished: rubber floor at the stage's level, a ceiling, panels, a lounge, a make-up counter with a
        # bulb mirror, a fridge, road cases, downlights
        self.assertIn("Zaplecze(b);", SRC)
        zap = SRC[SRC.index("static void Zaplecze("):SRC.index("static void ZawieszenieSztywne(")]
        for t in ("B(b, obudowa, x0, x1, y, y + .006f, z0, z1);", "FotelKlubowy(b,", "Stolik(b,", "Hoker(b,", 'BraxChampionsMirror.Wall("PULS | zaplecze: lustro z żarówkami"', "Okladzina(b, true, z1, -1f, x0, x1, ys);"):
            self.assertIn(t, zap)
        # 01:22-01:27 "duże głośniki na lince? Przecież by latały" - fixed: square steel drops, an X brace, a raking strut, from
        # a truss on rigid columns from the roof; no cables, no chains
        self.assertIn("static void ZawieszenieSztywne(", SRC); self.assertNotIn("WciagnikLancuchowy", SRC)
        self.assertIn("if (!float.IsNaN(sufit)) ZawieszenieSztywne(b, picki[0], picki[1], L(0f, H * .5f + .05f, D * .5f), sufit);", SRC)
        self.assertNotIn("b.Tube(czern, pick, new Vector3(pick.x, sufit, pick.z)", SRC)
        self.assertNotIn("b.Tube(czern, p + Vector3.up * .3f, new Vector3(p.x, RoofB, p.z), .02f, 6);", SRC)
        # 00:28 "podłoga jest świecąca, mruga ... kwadraciki": R1's LED floor (shader Braxhorn/NovaParkiet, _Moc 1.25 as NOVA)
        # (03:22, his 00:50 "kręgi od środka chyba lepsze") PULS's own copy with the rings only; R1's NovaParkiet untouched
        pp = (ROOT / "unity-city/Assets/Mistrzowie/BraxPulsParkiet.shader").read_text(encoding="utf-8")
        self.assertIn('Shader "Braxhorn/PulsParkiet"', pp); self.assertNotIn("tryb", pp); self.assertIn("cos(d * 1.6 - beat * 3.14159)", pp)
        self.assertTrue((ROOT / "unity-city/Assets/Mistrzowie/BraxPulsParkiet.shader.meta").exists())
        nova = (ROOT / "unity-city/Assets/Claude/Shaders/NovaParkiet.shader").read_text(encoding="utf-8")
        self.assertIn("int tryb = (int)fmod(prog, 3.0);", nova)
        # before the DJ, an 18 x 18 m square of 1 m tiles, a gold frame; driven by the same BraxNovaEfekty globals as the lights
        ef = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPulsEfekty.cs").read_text(encoding="utf-8")
        self.assertIn('Mat("Braxhorn/PulsParkiet", "parkiet_led"', ef); self.assertIn('m.SetFloat("_Moc", 1.25f)', ef)
        self.assertIn('m.SetColor("_Baza", new Color(.025f, .012f, .035f));', ef)   # no grey glass between the lit tiles
        self.assertIn("var ef = efekty.gameObject.AddComponent<BraxChampionsPulsSwiatla>();", ef)   # (2.12 04:04) R1's newest, PULS's copy
        self.assertIn("const float lx0 = 14f, lx1 = 26f, lz0 = 11.9f, lz1 = 23.9f, ly = .0068f;", SRC)   # 00:46 "większe nie znaczy szersze": an 18 m square
        self.assertIn("9.6f + h0 * 1.2f", SRC)   # the board's pulse line before it
        self.assertIn("BraxChampionsPulsEfekty.ParkietLed(", SRC)
        nova = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxMiastoNova.cs").read_text(encoding="utf-8")
        self.assertIn('m.SetFloat("_Moc", 1.25f)', nova)
        # 00:17 "gdzie tam jest dojście do kasy?" the rope was opened at the windows; 00:23 "to weź to usuń": no rope posts in
        # the corridor at all (the ones outside by the doors stay until he says)
        kor = SRC[SRC.index("static void Korytarz("):SRC.index("static void Szatnia(")]
        self.assertNotIn("Slupkow++", kor); self.assertNotIn("b.Tube(dywan", kor)
        # 23:55 the corridor's walls: no. 4 of four, black (the doors' black stone), not the cherry panels
        # 23:59 "ta ściana nie ma żadnej tekstury": the WC's black marble tint (.09), its veins visible
        self.assertIn('panelKor = BraxChampionsFoundation.Fotoskan("puls_panel_czarny", "grey_cartago_03", 1.2f, new Color(.09f, .085f, .095f), MeanCartago03);', SRC)
        self.assertNotIn('"puls_panel_drewno"', SRC)
        self.assertIn('foreach (var pod in new[] { posadzka, parkiet }) { pod.SetFloat("_BumpScale", .1f); pod.SetFloat("_Roughness", .40f);', SRC)
        for mid in ("puls_czolo_kamien", "puls_blat"):
            self.assertRegex(SRC, r'Fotoskan\("' + mid + r'", "grey_cartago_03", [0-9.]+f, new Color\([0-9.f, ]+\), MeanCartago03\)', mid)
        # (2.12 03:22 the review, bare black walls banned 02:37) the hall's walls and piers in the floor's Nero Marquina
        self.assertIn('sciana = BraxChampionsFoundation.SourceMaterialMaps("puls_sciana", "nero_marquina", "marble_rock_02", 2.4f, new Color(.78f, .78f, .8f));', SRC)
        self.assertNotIn('"puls_sciana", "concrete_wall_008"', SRC)
        tools = ROOT / "unity-tools/mistrzowie"
        self.assertIn("'grey_cartago_03',", (tools / "prepare_assets.py").read_text(encoding="utf-8"))
        fx = json.loads((tools / "pbr-provider-preflight.json").read_text(encoding="utf-8"))["grey_cartago_03"]
        for kind in ("Diffuse", "nor_gl", "Rough", "arm"):
            self.assertTrue(fx[kind]["4k"]["jpg"]["url"].startswith("https://dl.polyhaven.org/file/ph-assets/Textures/jpg/4k/grey_cartago_03/"))
        # two floors never in one plane: the slab under the building 20 mm under the finish, which covers the whole footprint
        self.assertIn("KW(b, granit, wx0, wx1, Y - .3f, FFL0 - .02f, wz0, wz1);", SRC)
        self.assertIn("B(b, posadzka, 0f, PW, -.02f, 0f, 0f, PD);", SRC)
        # the board's hall: lit gallery fronts, slatted walls, the owner's back-bar units (his library) and the board's bar chair
        wyk = SRC[SRC.index("static void Wykonczenie("):SRC.index("// a box truss 0.3 m")]
        for t in ("B(b, czoloK,", "Bm(lamelaTlo,", "Lamel++"):
            self.assertIn(t, wyk)
        self.assertIn("Wykonczenie(b);", SRC)
        self.assertIn('BraxMiastoAssety.Model(R.Biblioteka, "bar_polki_butelki_windupbird")', SRC)
        # (22:04 "te twoje wypierdol ... nie widać, żeby była tam tekstura ... czarne by lepiej pasowały") the board's velvet
        # bar chair is gone: the region's leather stool (his library's, as at the E1 bar and the showroom), its frame black
        self.assertNotIn("KrzesloBarowe", SRC)
        self.assertEqual(SRC.count("Hoker(b, P("), 4)   # (the third: the drink rail of the 20:30 proposal, off; the fourth: the backstage's make-up counter, 2.12)
        self.assertIn('R.HokerSkorzany(korzen, b, "PULS | hoker", p, Quaternion.LookRotation(do_).eulerAngles.y, .78f, kopulka);', SRC)
        self.assertIn('W.Siedzisko((p + Vector3.up * .78f) * K, do_, "PULS | hoker");', SRC)
        rek = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsRekwizyt.cs").read_text(encoding="utf-8")
        self.assertIn("float yaw = 0f, float h = .78f, Material stal = null)", rek); self.assertIn("var st = stal ? stal : hokerStal;", rek)
        # (22:08 "alkohol, butelki to są moje oryginalne ... które mam w innych dyskotekach?" - they were turned in code) his
        # library's whisky and wine (Helyeouka) on every bar's shelves and the tables, a whole bar at once within a budget
        self.assertIn('BraxMiastoAssety.Model(R.Biblioteka, "bar_butelki_helyeouka")', SRC)
        # 8.12 (owner 20:18 "Alkochol w puls i wszędzie gdzie jest ma być ten mój prawdziwy !"): the budget of 300 000 left three
        # of the club's bars with turned bottles - it holds all the bars' sets now (test_alkohol_wlasciciela_20261208)
        self.assertIn("const int Budzet = ButelkiBudzet;", SRC)
        self.assertIn("public const int ButelkiBudzet = 1000000;", SRC)
        self.assertEqual(SRC.count("StawButelki(runy, .33f);"), 1); self.assertEqual(SRC.count("StawButelki(runyG, .33f);"), 1)
        self.assertNotIn("ButelkiWlasciciela(P(", SRC)
        # (22:03 "te lampy nad barem ... bardziej realistyczne?") his bar lamp (Mark Peters, the E1 and sky casino's), else Poly
        # Haven's pendant; 0.80 m over the counter's top (they hung 1.45 m over it)
        self.assertIn('BraxMiastoAssety.Model(R.Biblioteka, "bar_lampa_markpeters")', SRC)
        self.assertIn('R.Postaw(korzen, R.LampaWiszaca, "PULS bar | lampa wisząca (Poly Haven)", p, 0f)', SRC)
        self.assertIn("Lampa(b, P(M(2.95f), y + 1.90f, z), y + H1 - Slab);", SRC); self.assertIn("Lampa(b, P(x, y + 1.90f, zb - 2.85f),", SRC)
        self.assertNotIn("y + 2.55f, z), y + H1 - Slab", SRC)
        self.assertIn("public const bool DrugiRzadGalerii = false;", SRC)
        # in the city once finished (owner 2.12 03:24: the discotheque to the end, then the build; 04:47 "puszczaj bullet")
        self.assertIn("public const bool WSwiecie = true;", SRC)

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
        # owner 18:21 "każda sofa ... obijać materiałami"; 20:03-20:06 "wszystkiego soft, wszystkiego tekstury jak realne",
        # "żadnych klocków", "taki wielki plac jest ... więcej miejsca sofy", "bez obliczeń ... nic nie robisz": the sofas are
        # soft cushions in the plum velvet (no plain velvet box), measured - 0.90 m deep, the seat at 0.45, the back at 0.90 -
        # in a U tight round the table (0.40 m), the booth table + 2 x 0.40 + 2 x 0.90 wide; the bar chairs and the planters
        # turned, not boxes
        mb = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsMeshBatch.cs").read_text(encoding="utf-8")
        self.assertIn("public void Cushion(Material m, Vector3 c, Vector3 size, float r, float puf, Quaternion rot,", mb)
        sofa = SRC[SRC.index("static void SofaWelur("):SRC.index("static void Stolik(")]
        for t in ("b.Cushion(rama ? welurC : welur,", "Cu(-hl, hl, .10f, .90f, -.45f, -.30f,", "Cu(a0 + i * sw + .006f, a0 + (i + 1) * sw - .006f, .30f, .45f,",
                  "b.Surface(welur, (u, v) => L(a0 + dl * u, yb0 + hb * v, zb + Glab(u, v)),", "pikowana", "Kanaly("):
            self.assertIn(t, sofa)
        self.assertNotIn("b.Box(welur", SRC)
        loza = SRC[SRC.index("static void Loza("):SRC.index("Loz++;")]
        for t in ("const float SD = .90f, G = .40f, Wolne = .35f;", "float W2 = tw * .5f + G + SD, D2 = (SD + G + td + Wolne) * .5f;",
                  "Stolik(b, c + rot * new Vector3(0f, 0f, zs0 + G + td * .5f), rot, tw, td, vip, vip ? 4 : 2);"):
            self.assertIn(t, loza)
        # (20:58 his table no. 1, Poly Haven's gothic coffee table 1.443 m square x 0.559, made here at 0.42 m: x 0.751)
        self.assertIn("public const float StolA = 1.084f, LozaVipW = StolA + 2.60f, LozaVipD = StolA + 1.65f,", SRC)
        self.assertAlmostEqual(1.443 * .42 / .559, 1.084, places=2)
        self.assertAlmostEqual(1.084 + 2 * .40 + 2 * .90, 3.684); self.assertAlmostEqual(.90 + .40 + 1.084 + .35, 2.734)
        self.assertIn("foreach (float zl in new[] { 10f, 14f, 18f })", SRC)
        self.assertIn("Loza(b, M(xl), y, z + s * dz, prawa ? -90f : 90f, p == 2, StolA, StolA);", SRC)
        stol = SRC[SRC.index("static void Stolik("):SRC.index("static void Doniczka(")]
        for t in ("float s = a / 1.443f;", "Slupek(b, orzech, os, rot,", "b.Lathe(orzech, Lk(t, y - .122f, d0), kropla, 4, q, false, false);", "b.Box(blatStol,"):
            self.assertIn(t, stol)
        self.assertIn('blatStol = BraxChampionsFoundation.SourceMaterialMaps("puls_nero", "nero_marquina", "marble_rock_02", .9f, Color.white);', SRC)
        self.assertNotIn("R.Sofa", SRC)
        pot = SRC[SRC.index("static void Doniczka("):SRC.index("static void Loza(")]
        self.assertIn("b.Lathe(czern, p,", pot); self.assertNotIn("b.Box(", pot)
        # the DJ's console carries the game's own real club models (the NOVA club's, credited); a missing model is a warning
        nova = SRC[SRC.index("static void Nova("):SRC.index("static void Zewnatrz2(")]
        self.assertIn('AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Source/Claude/Nova/" + plik)', nova)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PULS_NOVA_BRAK: "', nova)
        # (2.12 01:07 "nie ma nic, żeby konsoleta stała, cały sprzęt DJ-a") NOVA's flat two-box mixer gave way to the DJ's own
        # set made from code: four CDJ-class players, a four-channel mixer, a laptop, two booth monitors
        self.assertNotIn('Nova("dj_mixer.glb"', SRC); self.assertNotIn('Nova("laser_light.glb"', SRC)     # (the board: no lasers on the desk; R1's on the truss)
        for f in ("static void OdtwarzaczDJ(", "static void MikserDJ(", "static void LaptopDJ("):
            self.assertIn(f, SRC)
        for f in ("dj_mixer.glb", "laser_light.glb", "CREDITS.md"):
            self.assertTrue((ROOT / "unity-city/Assets/Source/Claude/Nova" / f).is_file(), f)

    def test_vip_stage_and_outside_of_16_27(self):
        # owner 1.12 16:27 "gdzie VIP room", 18:20 his board 1:1, 20:05 "wymiary, liczysz": behind each VIP booth the board's
        # panels in the board's proportions of the sofa's back - gold slats, the pulse in violet neon, a gold lattice - and
        # the gold-framed VIP sign with its crown; the booths parted by smoked glass in gold frames (no slabs); the rear has
        # roller shutters, the car park its bed
        vip = SRC[SRC.index("static void ScianaVip("):SRC.index("static void BarTyl(")]
        for t in ("Wb(drewnoLed, .006f, .05f, y0, y1, zz,", "b.Tube(ledFiolet,", '"VIP"',
                  "float s0 = Zt(.073f), s1 = Zt(.393f), p1 = Zt(.663f), l1 = Zt(.783f), zc = Zt(.905f);"):
            self.assertIn(t, vip)
        self.assertIn("if (p == 2) ScianaVip(b, prawa, y, z + s * dz, LozaVipW);", SRC)
        self.assertIn("KB(b, szkloDrzwi, xa + .02f, xb - .02f, y + .06f, y + 1.33f, zz - .005f, zz + .005f);", SRC)
        self.assertIn("ScianaVip(b", SRC)
        zew = SRC[SRC.index("static void Zewnatrz2("):SRC.index("public const float SkalaGlownej")]
        for t in ("B(b, roleta,", "KW(b, kraweznik, bx0, bx1, Y, Y + .3f, bz0, bz1);", "Latarni++"):
            self.assertIn(t, zew)
        self.assertIn("Zewnatrz2(b);", SRC); self.assertIn("Elewacje(b);", SRC)
        self.assertIn("miejsca.Add(new Vector3(X1 - 3.9f, Y + .31f, z));", SRC)
        self.assertIn("'painted_metal_shutter'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8"))

    def test_black_marble_with_white_veins_21_03(self):
        # owner 1.12 21:03 "na tych stolikach czarny marmur ... z białymi dodatkami": Poly Haven has no such slab; it is made
        # from its Marble Rock 02 scan inverted (nero_marquina.py) at asset preparation, the scan pinned in the preflight
        import sys
        sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
        import nero_marquina
        from PIL import Image
        prep = (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
        self.assertIn("'marble_rock_02',", prep); self.assertIn("report.append(nero_marquina.main(DEST))", prep)
        fx = json.loads((ROOT / "unity-tools/mistrzowie/pbr-provider-preflight.json").read_text(encoding="utf-8"))
        self.assertIn("marble_rock_02", fx)
        # a white rock with a dark crack becomes a black stone with a white vein
        im = Image.new("RGB", (8, 8), (230, 228, 225)); im.putpixel((3, 3), (20, 20, 20))
        out = nero_marquina.make(im)
        self.assertEqual(out.getpixel((0, 0)), nero_marquina.BLACK); self.assertGreater(min(out.getpixel((3, 3))), 150)

    def test_no_grey_anywhere_20_03(self):
        # owner 1.12 20:03 "masz zakaz używania szarego koloru. Gdziekolwiek, globalnie ... a la marmur czarny": the
        # blacks are black marble (not a metal the sky turns grey), the tops, the bar, the panels near-black
        for nazwa in ("puls_czern", "puls_blat", "puls_marmur_wc", "puls_czolo_kamien"):
            m = re.search(r'Fotoskan\("' + nazwa + r'", "grey_cartago_03", [0-9.]+f, new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)', SRC)
            self.assertTrue(m, nazwa)
            self.assertLess(max(float(v) for v in m.groups()), .14, nazwa)
        m = re.search(r'beton = BraxChampionsFoundation\.SourceMaterial\("puls_beton", "concrete_wall_008", 2\.4f, new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)', SRC)
        self.assertLess(max(float(v) for v in m.groups()), .1)
        self.assertIn("stal = kopulka;", SRC); self.assertIn("kraweznik = cegla;", SRC)   # (2.12 01:42 the steel Poly Haven's painted metal plate, black)
        self.assertIn('kopulka = BraxChampionsFoundation.Fotoskan("puls_metal_czarny", "blue_metal_plate",', SRC); self.assertNotIn('LibraryMetal("puls_kopulka"', SRC)
        self.assertNotIn('LibraryMetal("puls_czern"', SRC); self.assertNotIn('LibraryMetal("puls_stal"', SRC)

    def test_the_outside_is_masonry_not_grey_strips(self):
        # owner 18:20, his board: "1 do 1 to ma wyglądać z zewnątrz ... Każdy filar ... przeliczenia robić. Grubości,
        # szerokości ma być idealnie"; asked, "jak na planszy": the body the board's dark ashlar (stone_wall_05), the piers the
        # board's light ashlar (sandstone_blocks_08), the plinths black marble; no grey strips, no tile cladding
        tools = ROOT / "unity-tools/mistrzowie"
        fx = json.loads((tools / "pbr-provider-preflight.json").read_text(encoding="utf-8"))
        prep = (tools / "prepare_assets.py").read_text(encoding="utf-8")
        self.assertIn('kamien = BraxChampionsFoundation.Fotoskan("puls_kamien", "stone_wall_05",', SRC)
        # 19:12, of five stones shown on the building: "piątka mi odpowiada, ale ma być kremowe" - and cream, not grey (19:05)
        m = re.search(r'pilaster = BraxChampionsFoundation\.Fotoskan\("puls_pilaster", "large_sandstone_blocks_01", 3\.2f, new Color\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\), MeanLargeSandstone01\)', SRC)
        self.assertIsNotNone(m); r_, g_, b_ = (float(x) for x in m.groups())
        self.assertTrue(r_ >= .85 and r_ > g_ > b_ >= .7 and r_ - b_ >= .1, (r_, g_, b_))   # light and warm, never grey (19:27: not glaring)
        self.assertIn('pilaster.SetColor("_SkyColor",', SRC)
        self.assertIn('cegla = BraxChampionsFoundation.Fotoskan("puls_cegla", "grey_cartago_03",', SRC)
        for slug in ("stone_wall_05", "large_sandstone_blocks_01"):
            self.assertIn("'" + slug + "'", prep)
            self.assertTrue(fx[slug]["Diffuse"]["4k"]["jpg"]["url"].startswith("https://dl.polyhaven.org/file/ph-assets/Textures/jpg/4k/" + slug + "/"), slug)
        for brak in ('"exterior_wall_cladding_02"', '"rustic_stone_wall"', '"granite_tile_04", 3'):
            self.assertNotIn(brak, SRC[SRC.index("static void Materialy()"):SRC.index("static void Klub(")])
        # 18:56 "ten budynek nie jest kwadratowy", 19:12 "ten filar ... jest narożny": the front measured again on the board -
        # a corner tower each end (5 units, wrapped round the corner), a violet bay (4), the centre block (22), towers and
        # block standing out of the wall line (1.8 / 2.4 m), each with its own height
        for t in ("HA = 16.0f, HB = 16.8f, HP = 17.6f, HC = 19.8f, Cokol = 1.2f, Wneka0 = 4.1f, Portal = 4.8f",
                  "FL0 = 0f, FL1 = 5f, RB0 = 5f, RB1 = 9f, CB0 = 9f, CB1 = 31f", "PSr = 1.6f, PFil = 1.2f, PBok = .4f, PBlok = 1.0f",
                  "PortalX0 = 15.5f, PortalX1 = 24.5f", "DoorH = 4.4f"):
            self.assertIn(t, SRC)
        self.assertAlmostEqual(2 * (5 + 4) + 22, 40)
        ele = SRC[SRC.index("static void Elewacje("):SRC.index("static void Led(")]
        for t in ("Filar(b, 0, Mathf.Min(M(-Ok - PBok), M(FL1)), Mathf.Max(M(-Ok - PBok), M(FL1)), HP, PFil, 7.5f, 2);",
                  "Fasety(b, rb0, rb1, .12f, HB - .25f, -Ok);", "B(b, czern, 12.4f, 27.6f, yc0, yc1, c1, c0);",
                  "float sr = Ok + PSr;", "Bf(b, 0, kamien, CB0, PortalX0, 0f, HC, 0f, sr, true);",
                  "Filar(b, f, u0, u1, u0 < 0f ? HP : HA + 1.2f, PBok, 5.5f, u0 < 0f ? 2 : 1);",
                  # 19:20 "robisz jakąś analizę, obliczenia?": the side measured on the board - bays 3.25, piers 1.45, the block 7
                  "new[] { (-Ok, 2.4f), (5.65f, 7.1f), (10.35f, 11.8f), (15.05f, 16.5f) }",
                  "new[] { (2.4f, 5.65f), (7.1f, 10.35f), (11.8f, 15.05f), (16.5f, 19.75f), (26.75f, 30f) }",
                  "FasetyF(b, f, u0 + .15f, u1 - .15f, .12f, HA - .25f, Ok);",            # 19:15 "między filarami ... fioletowe", 19:33 "od góry do dołu"
                  "float hb = HA + 2.4f, wb = Ok + PBlok;", "Rabaty(b);",
                  # (23:08 "tam do poprawy") the back as the sides: seven piers, violet facets, over the openings only above them
                  "Filar(b, 3, u0, u1, HA + 1.2f, PBok, 5.5f, 1);", "FasetyF(b, 3, u0 + .15f, u1 - .15f, y0, HA - .25f, Ok);"):
            self.assertIn(t, ele)
        self.assertNotIn("Zebra(b, f,", ele)                                     # 19:33 "te między filarami, co są wszystkie": all violet
        self.assertAlmostEqual(2.4 + 4 * 3.25 + 3 * 1.45 + 7 + 3.25 + 2, 32, delta=.01)
        # the triangles 2 m (the board: three across a bay), the hall's pillars 1.5 m to the floor (53 px of its 835)
        self.assertEqual(SRC.count("* Skala / 2f)"), 2)
        self.assertIn("KB(b, sciana, x0, x0 + .5f, 0f, RoofB - FFL0, z - .5f, z + .5f);", SRC)
        self.assertEqual(ele.count("b.Quad(ledCieply,"), 2)                     # the canopy's five warm panels, both faces
        # the vestibule behind the portal's glass: the hall's stone 8 mm over the forecourt, never in its plane
        self.assertIn("B(b, posadzka, PortalX0, PortalX1, .002f, .008f, -sr, 0f);", ele)
        self.assertIn("Mur(b, sciana, true, 0f, Wall, 0f, PW, 0f, H, (PortalX0, PortalX1, Portal));", SRC)
        fil = SRC[SRC.index("static void Filar("):SRC.index("static void KinkietF(")]
        self.assertIn("pilaster", fil)

    def test_the_owners_murals_console_and_speakers(self):
        # owner 1.12 16:56-17:00 his pictures: "PULS" on the DJ console's front, the DJ and her dancers on the stage's wall
        # ("Mural, nie plakat"), the stone head on the bar's back wall, "PULS CLUB" on the entrance; 17:58 his waves "za
        # butelkami, za półkami ... z prawej i z lewej strony". The repository is public: they live only in the encrypted pack.
        pack = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-puls-grafiki-20261201"
        man = json.loads((pack / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(sorted(man["files"]), ["grafiki/konsola_srodek.png", "grafiki/mural_bar.png", "grafiki/mural_front.png",
                                                 "grafiki/mural_konsola_dj.png", "grafiki/mural_scena.png", "grafiki/tancerz_1.png",
                                                 "grafiki/tancerz_2.png", "grafiki/tancerz_3.png", "grafiki/tancerz_4.png",
                                                 "grafiki/tlo_polek_bar.png", "grafiki/wzor_wejscie.png"])   # (21:10 his four dancers)
        for part in man["parts"]:
            self.assertEqual((pack / part["name"]).stat().st_size, part["bytes"])
        self.assertFalse(any(ROOT.glob("unity-city/Assets/Source/Mistrzowie/PulsWlasciciel/**/*.png")))
        inst = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-puls-grafiki-20261201", "PulsWlasciciel",', inst)
        for n in ('"tlo_polek_bar"', '"konsola_srodek"'):
            self.assertIn(n, (ROOT / "unity-tools/mistrzowie/puls/grafiki_wlasciciela.py").read_text(encoding="utf-8"))
        for n in ("konsola_srodek", "mural_scena", "mural_bar", "mural_front", "tlo_polek_bar"):
            self.assertIn('Obraz("' + n + '")', SRC)
        self.assertNotIn('Obraz("mural_konsola_dj")', SRC)                           # 19:53 "tamto zdjęcie usuń" (it stays in the pack)
        # the entrance's mural is the centre block's whole face from the plinth to the coping, never stretched (the middle
        # of his 16 : 9 cut to the block), the portal cut out of it
        self.assertIn("float fx0 = CB0, fx1 = CB1, fy0 = 1.0f, fy1 = HC - .5f, fz = zs - .015f;", SRC)
        self.assertIn("Q(fx0, PortalX0, fy0, fy1); Q(PortalX1, fx1, fy0, fy1); Q(PortalX0, PortalX1, Portal, fy1);", SRC)
        A = (29.15 - 10.85) * 1.5 / (19.8 - .5 - 1.0)
        self.assertLess(A, 16 / 9)                                                # so it is cut, not stretched
        # the waves behind the bottles: never stretched either - a wall narrower than 3 : 1 shows his picture's side part
        tlo = SRC[SRC.index("static bool TloPolek("):SRC.index("static void Lampa(")]
        self.assertIn("public const float TloProporcja = 2172f / 724f;", SRC)
        self.assertIn("if (A < TloProporcja) { float f = A / TloProporcja;", tlo)
        self.assertGreaterEqual(SRC.count("TloPolek(b, P("), 2)                  # the long bars and the galleries' bars
        self.assertIn("Slupkow++", SRC)
        # a mural is a wall, not a poster: the stage's is 14 plan units (21 m) wide from the stage's floor up
        self.assertIn("float mx0 = StageX0, mx1 = StageX1, my0 = StageH + .2f, my1 = StageH + .2f + (StageX1 - StageX0) * Skala * 9f / 16f", SRC)
        # 17:52 "te dwa małe głośniki wypierdalasz, robisz wiszące dwa duże wyżej z bębnami widocznymi i pracującymi jak
        # muzyka gra i tak samo te stojące i głośniki rozmieszczone porządnie na tyłach też": the console's small speakers
        # are gone; two big mains flown from the stage's truss, a block of four subs each side of the stage, a stack on each
        # back corner, fills under the galleries - real drivers (flange, bolts, rubber surround, cone) whose cones move
        # with the music (BraxChampionsMembrany reads the club's own music's spectrum)
        self.assertNotIn("static void Glosnik(", SRC)
        nag = SRC[SRC.index("static void Naglosnienie("):SRC.index("static void Stos(")]
        for t in ("Kolumna(b, Glowna,", "Kolumna(b, SubPion,", "Stos(b,", "Wypelnienie(VoidX0 - .45f, z,", "AddComponent<BraxClaudeMuzyka>()",
                  "AddComponent<BraxChampionsMembrany>()", "mem.membrany = membrany.ToArray();"):
            self.assertIn(t, nag)
        self.assertIn("public const float SkalaGlownej = 1.8f, SkalaStosu = 1.5f, SkalaWypelnien = 1.25f;", SRC)
        self.assertIn('MuzykaPlik = "Assets/Claude/Audio/industrial_pulse_petla.ogg"', SRC)
        self.assertTrue((ROOT / "unity-city/Assets/Claude/Audio/industrial_pulse_petla.ogg").is_file())
        rt = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsMembrany.cs").read_text(encoding="utf-8")
        self.assertTrue((ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsMembrany.cs.meta").is_file())
        for t in ("GetSpectrumData(", "FFTWindow.BlackmanHarris"):
            self.assertIn(t, rt)

    def test_the_material_plan_doors_and_console(self):
        # owner 1.12 17:31 "wejście do kibli takie otwierane ... za dużo tych kibli"; 18:13-18:18 the walls are not his
        # choice to change ("kto kazał ci zmieniać ściany ... gdzie ja mówiłem, że mają być ściany z czarnego marmuru?") -
        # since 18:20 his board decides: the walls matt charcoal, the floor dark stone tiles, the forecourt black marble
        self.assertIn("BraxChampionsInteriorLight.Apply(sciana, .75f); sciana.SetFloat(\"_SunIntensity\", 0f);", SRC)
        self.assertNotRegex(SRC, r"Klub\(sciana,")
        self.assertNotIn("dark_paneled_wood", SRC)
        # the walls are never wood again: the walnut is the tables' (20:53), its one material, on no wall
        self.assertEqual(SRC.count("smoked_walnut_veneer"), 1); self.assertIn('orzech = BraxChampionsFoundation.SourceMaterial("puls_orzech", "smoked_walnut_veneer",', SRC)
        self.assertNotRegex(SRC, r"Mur\(b, orzech|KB\(b, orzech|B\(b, orzech")
        # (2.12 03:22 the review) the forecourt in the hall's Nero Marquina (the Grey Cartago at .08 read dark grey-brown)
        self.assertIn('plac = BraxChampionsFoundation.SourceMaterialMaps("puls_plac", "nero_marquina", "marble_rock_02", 4.8f, Color.white);', SRC)
        teren = SRC[SRC.index("static void Teren("):SRC.index("// the red carpet from the sidewalk")]
        self.assertEqual(teren.count("KW(b, plac,"), 3); self.assertEqual(teren.count("KW(b, granit,"), 1)
        # no doorway stands open and none carries lit letters: the ground toilets' doors open on approach (the game's
        # interior door), the staff doors, the galleries' toilets and the backstage are shut leaves with a small plate
        # (21:31 "drzwi wszystkie otwierane prawidłowo") every door OPENS: the staff's, the galleries' toilets', the backstage's,
        # the entrance's three glass pairs, the side exits', the deliveries' - the city's door (BraxCityDoor) on hinges; the
        # cubicles and the ground toilets the region's interior door; the hall's the automatic sliding one
        self.assertEqual(SRC.count('Drzwi(b, '), 8)   # (+7.12 23:02 the stairs' ground-floor doorways into the cloakroom and the guards' room shut: PERSONEL; +22:36 the cashier's door behind the cash desk; +2.12 00:10 the guards' door behind the cashier; -2.12 03:07 the balconies' WC walled up)
        self.assertIn('Drzwi(b, false, 26.8f, .2f, 3f, 4.2f, .02f, 2.25f, -1, null, true, false, false, czern);', SRC)
        self.assertIn('Drzwi(b, false, 26.8f, .2f, .52f, 1.14f, .02f, 2.1f, -1, "PERSONEL", true, false, true, czern);', SRC)
        self.assertIn('Mur(b, sciana, false, 26.8f, .2f, Wall, 7f, 0f, h, (3f, 4.2f, 2.3f), (.52f, 1.14f, 2.15f));', SRC)
        # (22:42 "napis szatnia, wypierdolić ... napis kasa, wypierdolić. Kasa, lampy, wypierdolić"; "szatnia 2") no signs, no
        # pendants at the cash desk; the cloakroom's flutes and pillars in the bar's black marble with white veins
        self.assertNotIn('"KASA"', SRC); self.assertNotIn('"SZATNIA"', SRC); self.assertNotIn("Lampa(b, P(lx", SRC)
        sz = SRC[SRC.index("static void Szatnia("):SRC.index("static void Toalety(")]
        self.assertIn("B(b, marmurBar, x + .2f, x + .235f, .06f, 1.0f, z, z + .05f);", sz); self.assertIn("KB(b, marmurBar, x + .2f, x + .37f, 0f, h1(), zp, zp + .27f);", sz)
        self.assertNotIn("panelKor", sz)
        # (22:47 "tam, gdzie jest pusto ... fotel, raz, dwa, trzy i stolik przy tym szklanym czymś ... na balkonach") between each
        # two piers of the balconies' edge three of Poly Haven's leather armchairs and his table, facing the floor, each a seat
        gal = SRC[SRC.index("static void Galeria("):SRC.index("static void Galeria(") + 9000]
        self.assertIn("for (float z = 10f; z <= 22.1f; z += 4f)", gal)
        # (22:55 "sofy fotelowe, premium, obite skórą ... jeden po prawej, po lewej, stolik po środku i po drugiej trzecie"; 22:56
        # "te krzesła ... to z PRL-u") not Poly Haven's chair: his own club armchair in buttoned black leather, round the table
        self.assertNotIn("R.Fotel", SRC)
        self.assertEqual(gal.count("FotelKlubowy(b, P(M("), 3)
        fk = SRC[SRC.index("static void FotelKlubowy("):SRC.index("static void SofaWelur(")]
        for t in ("const float Sz = .96f, Gl = .90f", "Pik(", "b.Tube(skora, L(-xa, yr, zr), L(xa, yr, zr), rr, 10);", 'W.Siedzisko(L(0f, .46f, .08f) * K, rot * Vector3.forward, "PULS | fotel"); Fotele++;'):
            self.assertIn(t, fk)
        self.assertIn('skora = BraxChampionsFoundation.LibraryLeather("puls_skora_czarna", Color.white);', SRC)
        # (23:07 his pictures of club PA, "te okrągłe widać, te bębny w innym kolorze ... żeby one drżały") black PA cabinets
        # with steel corners and side handles (not the walnut and brass of 22:47), the cones pumping harder with the bass
        kol = SRC[SRC.index("static void Kolumna("):SRC.index("static void Kolumna(") + 9000]
        self.assertIn("b.RoundedBox(obudowa, L(0f, H * .5f - t * .5f, -D * .5f), Rm(W, t, D), .012f * s, q, 2);", kol)
        self.assertNotIn("b.RoundedBox(orzech", kol); self.assertIn("// the corner protectors", kol)
        self.assertIn("Otwor(G18, cu, cv, .26f, .6f, 0);", SRC); self.assertIn("BraxChampionsInteriorLight.Apply(stozek, .95f);", SRC)
        self.assertIn('stozek = BraxChampionsFoundation.Fotoskan("puls_membrana", "rough_linen", .22f, new Color(.80f, .79f, .76f), MeanLen);', SRC)   # (23:14 "białe")
        drz = SRC[SRC.index("static void Drzwi("):SRC.index("static void KinkietSali(")]
        for t in ("AddComponent<BraxCityDoor>()", "drzwi.leaves = zawiasy; drzwi.sides = strony;", "AddComponent<BoxCollider>()", "SetStaticEditorFlags"):
            self.assertIn(t, drz)
        self.assertNotIn("KB(b, czern, 3f, 5.4f, .02f, 2.56f, PD - .2f, PD - .14f);", SRC)
        self.assertNotIn("Bm(drzwiWc, xx + .03f, xx + cw - .03f, .12f, 2.15f, cz - .02f, cz, true);", SRC)
        self.assertIn('BraxChampionsInteriorDoor.Single("puls_wc_kabina_"', SRC)
        self.assertNotRegex(SRC, r'Text\(b, [A-Za-z0-9 ?:=]+, czern, (p == 2 \? "WC VIP" : )?"WC"')
        drzwi = SRC[SRC.index("static void Drzwi("):SRC.index("static void KinkietSali(")]
        for t in ("skrz = skrz ? skrz : drewno;", "mb.Box(skrz,", "Bx(zloto,", "Drzwi_++"):
            self.assertIn(t, drzwi)
        # the board's toilets: a black marble vanity with white vessel basins and gold taps, mirrors with warm frames,
        # cubicles, a palm; the board's cloakroom (coats on gold rails) and entrance corridor (red carpet, gold rope posts,
        # his dancers' light boxes when he sends them) - the red carpet runs from the doors to the dance floor
        # (21:20 "czy ten dywan jest dywanem ... czy tam nie powinna być jakaś ścianka i takie wejście do hali") the runner 2 cm
        # with bound edges; the hall shut off by the board's wall and its four violet glass doors, the middle two sliding
        self.assertIn("b.RoundedBox(dywanW, P(20f, .01f, (Wall + 7.9f) * .5f), new Vector3(3f * Skala - .08f, .02f,", SRC)
        self.assertIn("Mur(b, sciana, true, 7f, .2f, 7.2f, 32.8f, 0f, h, (DrzwiSaliX0, DrzwiSaliX1, DrzwiSaliH));", SRC)
        self.assertIn("public const float DrzwiSaliX0 = 20f - 3.1f / Skala, DrzwiSaliX1 = 20f + 3.1f / Skala, DrzwiSaliH = 4.0f;", SRC)
        self.assertAlmostEqual(.46 * 13.5, 6.2, places=1); self.assertAlmostEqual(.78 * 5.1, 4.0, places=1)
        drz = SRC[SRC.index("static void DrzwiSali("):SRC.index("/// <summary>THE BOARD'S CLOAKROOM:")]
        for t in ("AddComponent<BraxDrzwiAutomatyczne>()", "d.skrzydloL = Skrzydlo(", "AddComponent<BoxCollider>()", "SetStaticEditorFlags"):
            self.assertIn(t, drz)
        self.assertNotIn("the glazed screen in the hall's opening", SRC)
        wc = SRC[SRC.index("static void Toalety("):SRC.index("static void Galeria(")]
        for t in ("BraxKatalog.Porcelain", "BraxChampionsMirror.Wall(", "BraxChampionsInteriorDoor.Single(", "Doniczka(b,"):
            self.assertIn(t, wc)
        # (21:42 "umywalki to kpina ... wiszą w powietrzu ... brać zrobione dobre, zaakceptowane") the region's one basin
        # (BraxUmywalka) standing ON the vanity's top at 0.86 m, on the arena's accepted cabinet (teak), its top the black marble
        self.assertIn("BraxUmywalka.Postaw(b.Quad, (mm, pa, pb, rr) => b.Tube(mm, pa, pb, rr, 12), BraxKatalog.Porcelain, zloto,\n                P(M(xc), .86f, zs + .01f + .34f / Skala), Vector3.back, .27f);", wc)
        self.assertIn("Bm(blatStol, v0 - .01f, v1 + .01f, .82f, .86f,", wc); self.assertIn("Bm(szafkaWc, v0, v1, .1f, .82f,", wc)
        self.assertNotIn("b.Lathe(BraxKatalog.Porcelain", wc)
        self.assertIn('szafkaWc = BraxChampionsFoundation.SourceMaterial("puls_wc_szafka", "teak_veneer", 1.2f, new Color(.40f, .27f, .18f));', SRC)
        self.assertIn('BraxUmywalka.cs', (ROOT / "unity-tools/mistrzowie/puls_preview/puls_preview.csproj").read_text(encoding="utf-8"))
        # (21:45 "czarny marmur z białymi żyłkami, tylko stoliki. W barze też ma być, DJ ma być co innego") the bars' fronts
        # and tops are the tables' Nero Marquina; the DJ desk stays its own black and white
        self.assertIn('marmurBar = BraxChampionsFoundation.SourceMaterialMaps("puls_nero_bar", "nero_marquina", "marble_rock_02", 1.2f, Color.white);', SRC)
        self.assertNotIn("Klub(marmurBar", SRC)
        bar = SRC[SRC.index("static void Bar("):SRC.index("static bool TloPolek(")]
        self.assertNotIn("Bb(blat,", bar); self.assertEqual(bar.count("Bb(blatStol,"), 4)
        self.assertIn("B(b, blatStol, xa, xb, y + .9f, y + .95f, zb - .66f, zb - .06f);", SRC)
        dj = SRC[SRC.index("srodek = Obraz(\"konsola_srodek\")") - 3000:SRC.index("srodek = Obraz(\"konsola_srodek\")")]
        self.assertNotIn("marmurBar", dj); self.assertNotIn("blatStol", dj)
        sz = SRC[SRC.index("static void Szatnia("):SRC.index("static void Toalety(")]
        for t in ("BraxKatalog.Garment(ctx,", "Plaszczy = n;"):
            self.assertIn(t, sz)
        kor = SRC[SRC.index("static void Korytarz("):SRC.index("static void Szatnia(")]
        for t in ('Obraz("tancerz_" + nr++)', "Doniczka(b,"):   # (2.12 00:23 the rope posts removed: "weź to usuń")
            self.assertIn(t, kor)
        for t in ("Szatnia(b);", "Korytarz(b);", "Toalety(b, prawa);"):
            self.assertEqual(SRC.count(t), 1, t)
        self.assertEqual(SRC.count("KinkietSali(b, prawa,"), 2)
        m = re.search(r'ledCieply = BraxChampionsHarbour\.Surface\("puls_led_cieply", new Color\(1f, ([0-9.]+)f, ([0-9.]+)f\)', SRC)
        self.assertLess(float(m.group(2)), .6)                                    # amber, not white
        # the DJ's station 1 : 1 with the board (19:40 "ma być 1 do 1. Inaczej nie puszczę"), measured on the board's hall
        # (the stage with its steps 310 px, the desk 210 x 57 px, the stage's lip 25 px): a straight black desk 12 x 2.8 m
        # on the stage's front - 20 white slats in a framed panel on each side, his mural 3 : 1 in the middle; the DJ's set on its
        # top, the DJ on a 1.75 m riser behind it, steps 3.4 m beside it
        self.assertIn("public const float KonX0 = 16f, KonX1 = 24f, KonH = 2.8f, KonSchod = 2.25f;", SRC)
        self.assertAlmostEqual((24 - 16) * 1.5 / (24 * 1.0), 210 / 310 * .75, delta=.05)        # the desk ~ half the stage
        self.assertAlmostEqual(2.8 / 1.2, 57 / 25, delta=.1)                                  # its face 2.3 stage lips (the board)
        kon = SRC[SRC.index("float kz = StageZ0 + .05f, kh = KonH;"):SRC.index("Naglosnienie(b);")]
        # 19:53 "lekko zaokrąglone ... taki okrąg zrobiony": the face an arc (the 12 m chord bowed 0.8 m), his square picture
        # konsola_srodek over the face's whole height in its middle, never stretched
        for t in ("strzalka = .8f, glab = .8f", "R = (cieciwa * cieciwa * .25f + strzalka * strzalka) / (2f * strzalka)", "const int seg = 24;",
                  "for (int i = 0; i < 20; i++)", "float bok = kh - .2f, fc = bok * .5f / R", 'Obraz("konsola_srodek")',
                  # (2.12 01:07 "tam nie ma jak wejść") the cheeks that shut the DJ in are gone; the riser 1.75 m (the top 1.11 m
                  # over his feet) follows the desk's arc, a flight of 10 x 17.5 cm each side, gold rails; the set on the top
                  "const float pod = 1.75f, rzB = 27.6f, st = .175f, tr = .28f / Skala, sz0 = 26.55f, sz1 = 27.25f;",
                  "KB(b, obudowa, xa, xb, StageH, StageH + pod, za, rzB);", "for (int k = 0; k < 10; k++)",
                  "foreach (float dx in gracze) { var (pp, qq) = Na(dx, .30f); OdtwarzaczDJ(b, pp, qq); }",
                  "MikserDJ(b, pp, qq);", "LaptopDJ(b, pp, qq);", "Kolumna(b, Gora, pp + Vector3.up * (.02f + 1.22f * sm * .5f), qq.eulerAngles.y, -8f, sm);"):
            self.assertIn(t, kon)
        self.assertNotIn("KB(b, czern, xa, xa + .08f, StageH, StageH + kh + top, zc0, zc1);", kon)
        self.assertAlmostEqual(1.2 + 2.8 + .06 - (1.2 + 1.75), 1.11, delta=.005)          # the work top over the DJ's feet
        import math
        R = (12 ** 2 / 4 + .8 ** 2) / (2 * .8)
        self.assertAlmostEqual(R - math.sqrt(R * R - 36), .8, delta=1e-6)               # the arc's ends 0.8 m behind its middle
        for t in ("Lw = 3f", "kat = 28f", "pod = 1.6f", "laser_light", "drewno"):
            self.assertNotIn(t, kon)
        self.assertIn("foreach (float sx in new[] { KonX0 - .3f - KonSchod, KonX1 + .3f })", SRC)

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
        self.assertIn("efekty.gameObject.AddComponent<BraxChampionsPulsSwiatla>()", ef)      # (2.12 04:04) R1's newest, copied
        self.assertTrue((ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsPulsSwiatla.cs").is_file())
        for shader in ("Braxhorn/NovaIskry", "Braxhorn/NovaKropki", "Braxhorn/WnetrzaPromien"):
            self.assertIn('"' + shader + '"', ef)
        for sh in ("NovaIskry.shader", "NovaKropki.shader", "BraxWnetrzaPromien.shader"):
            self.assertTrue((ROOT / "unity-city/Assets/Claude/Shaders" / sh).is_file(), sh)
        # R1's counts and names (BraxStrob finds the beams by "wachlarz" / "snop"): 56 sparks, 260 spots, fans of 7 beams
        nova = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxMiastoNova.cs").read_text(encoding="utf-8")
        for t in ("i < 56", "i < 260", "2.39996f", "46f, 7,"):
            self.assertIn(t, ef); self.assertIn(t, nova)
        for n in ('"Kula lustrzana (obrót)"', '"Wachlarz promieni lasera "', '"Snop głowicy"', '"Kula lustrzana - lusterka (świecą)"', '"laser_light.glb"'):
            self.assertIn(n, ef)
        # the generator hangs it on the truss ring: four lasers, six heads, the six lamps over the floor
        self.assertIn("BraxChampionsPulsEfekty.Zbuduj(korzen,", SRC)
        self.assertIn("if (nr++ < 6 && l) parkietu.Add(l);", SRC)
        self.assertEqual(SRC[SRC.index("var lasery = new[]"):SRC.index("var glowice = new[]")].count("NaPierscieniu("), 4)
        self.assertEqual(SRC[SRC.index("var glowice = new[]"):SRC.index("// (2.12 04:04", SRC.index("var glowice = new[]"))].count("NaPierscieniu("), 6)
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
        naglowek = SRC[:SRC.index("public static class")]
        for brak in ("moving heads", "basins and toilets", "tancerz_1..4"):
            self.assertIn(brak, naglowek[naglowek.index("NOT made"):])
        mat = SRC[SRC.index("static void Materialy()"):SRC.index("// ---- plan coordinates")]
        self.assertGreaterEqual(mat.count("Fotoskan(") + mat.count("SourceMaterial(") + mat.count("LibraryMetal("), 18)
        for led in ("puls_led_fiolet", "puls_led_magenta", "puls_led_bialy"):
            self.assertIn(led, mat)
        self.assertIn('"velour_velvet"', mat)                                    # "śliwkowy welur"
        self.assertNotIn("PrimitiveType", SRC)


if __name__ == "__main__":
    unittest.main()
