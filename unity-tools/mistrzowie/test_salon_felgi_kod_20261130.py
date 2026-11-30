"""Owner 30.11 16:51-17:10 on the showroom: "ta konfiguracja … miało być funkcjonalne. Normalnie siadasz, akcja i wybierasz
sobie kolor … felgi możesz wymienić"; "biurko z takim czerwonym akcentem, ładne, marmurowe … hokery"; 16:58 "Te felgi …
tragiczne … do wywalenia wszystkie … zrób lepiej sam"; 16:59 "to nie wygląda, jakby był premium … szary cały … akcenty
czerwone … kolory"; 17:10 "ta półka też mogła być jakaś lepsza … wszystko takie podciemne … ta gra taka ciemna".

Static checks: five rims made in code (a real 19" section, spokes, hub, nuts, cap; textured metals), on the tuning wall and
as the configurator's FELGI on the real car (its own rim hidden, the chosen set on, saved), the stools as the configurator's
seats, the LAKIER / FELGI panel; the bright hall with its red accents and the cars on plinths.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
FK = (ED / "BraxChampionsFelgiKod.cs").read_text(encoding="utf-8")
SALON = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
KONF = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")
PREV = (ROOT / "unity-tools/mistrzowie/salon_preview/salon_preview.csproj").read_text(encoding="utf-8")


def body(src, head, end):
    i = src.index(head)
    return src[i:src.index(end, i + len(head))]


class FelgiZKodu(unittest.TestCase):
    def test_five_designs(self):
        wz = body(FK, "public static readonly Wzor[] Wzory =", "};")
        self.assertEqual(wz.count("new Wzor {"), 12)
        # 17:58 "Tych felg nie więcej rodzai? Popatrz na necie": the year's styles as our own designs, appended (saved choices keep)
        for n in ("SPORT Y", "TURBINA", "CZARNE 5", "SIATKA 10", "BRAXHORN 20", "RACING 6",
                  "SPLIT 5", "KRZYŻ 3P", "KIERUNEK", "MISKA 8", "FORGED 7", "GT 6"):
            self.assertIn('"%s"' % n, wz)
        self.assertIn("podwojne = true", wz); self.assertIn("skret = .62f", wz)      # a Y pair, a turbine

    def test_mesh_dish_and_bolts(self):
        # a mesh: each pair twisted opposite ways, one a hair before the other where they cross
        self.assertIn("float Kat(float v) => th + w.skret * v * (w.krzyz ? strona : 1f) + strona * (w.rozstaw * Mathf.Pow(v, .85f) + .004f);", FK)
        self.assertIn("dz = w.krzyz ? strona * .0025f : 0f;", FK)
        # a deep dish: the spokes end at its foot, a turned bowl to the lip (its back and its edge closed)
        self.assertIn("float r0 = .06f, r1 = w.miska > 0f ? w.miska + .006f : R - .006f;", FK)
        self.assertEqual(FK.count("Obrot(b, mm, T, rot,"), 2); self.assertIn("Obrot(b, beczka, T, rot, a + new Vector2(0f, -.006f)", FK)
        # the three-piece bolts: domed, steel
        self.assertIn("b.Cylinder(nakretka, T(p), .0042f, .0035f, 8, osB, true, false, .0028f);", FK)
        wz = FK.split("public static readonly Wzor[] Wzory", 1)[1].split("};", 1)[0]
        self.assertIn("krzyz = true", wz); self.assertEqual(wz.count("sruby = "), 2); self.assertEqual(wz.count("miska = "), 2)
        # none named after a maker
        for brand in ("BBS", "VOSSEN", "HRE", "ROTIFORM", "ENKEI", "TE37", "RAYS", "OZ "):
            self.assertNotIn(brand, wz.upper())

    def test_a_real_19_inch_rim(self):
        self.assertIn("public const float R = .2415f, Rl = .2575f, W = .216f, Rh = .075f, Pcd = .056f;", FK)
        z = body(FK, "public static void Zbuduj(", "\n    // one edge")
        self.assertIn("new Vector2(R - .027f, -.073f)", z)                            # the drop well
        self.assertIn("for (int i = 0; i < 5; i++)", z)                               # five lug nuts
        self.assertIn(".0098f, .0125f, 6, osZ", z)                                    # hexagonal
        self.assertIn("czerwien", z)                                                  # the cap's red ring
        r = body(FK, "static void Ramie(", "\n    // a lofted patch")
        self.assertIn("Mathf.Pow(1f - v, 1.7f)", r)                                   # concave
        self.assertIn("float Garb(float u) => .0045f * (1f - u * u);", r)             # crowned
        self.assertIn("w.szerRant * .55f * Smooth(.8f, 1f, v)", r)                    # flared into the lip

    def test_every_surface_a_texture(self):
        mats = body(FK, "static void Materialy()", "\n    }")
        self.assertEqual(mats.count("LibraryMetal("), 10)                             # the Metal048A scan in each finish
        self.assertIn('SourceMaterial("felga_czerwien", "leather_white"', mats)
        # the one picture: his BRAXHORN cap (17:43), from his pack, a print (no light)
        self.assertEqual(FK.count("Harbour.Surface("), 1)
        self.assertIn('BraxChampionsHarbour.Surface("felga_kapsel_braxhorn", Color.white, .35f, .35f);', FK)

    def test_shared_templates_for_the_car(self):
        self.assertIn("public static Transform[] Szablony(Transform parent, string folder, float unit, bool zTarcza = false)", FK)
        self.assertIn("kont.gameObject.SetActive(false);", FK)
        self.assertIn("if (zTarcza)", FK)                                             # the brake disc behind the hub on a car

    def test_in_the_preview(self):
        self.assertIn("BraxChampionsFelgiKod.cs", PREV)


class KonfiguratorFelgi(unittest.TestCase):
    def test_the_car_gets_the_rims(self):
        # the BRAXHORN roadster: its four Wheel_ nodes; each whole wheel (rim, tyre, disc) hidden under a code wheel
        self.assertIn('konfig = true, farba = "01 Garnet metallic | lacquer", kola = "Wheel_"', SALON)
        self.assertIn("if (km != null) KonfFelgi(root, copy, a, km);", SALON)
        self.assertEqual(SALON.count('kola = "Wheel_"'), 7); self.assertEqual(SALON.count('kola = "wheel assembly"'), 1)   # the Metalik's wheels
        f = body(SALON, "static void KonfFelgi(", "\n    }\n")
        self.assertIn("t.name.Contains(a.kola) && !(t.parent && t.parent.name.Contains(a.kola))", f)   # the top-most wheel nodes
        self.assertIn("srodki.Count != 4", f)
        self.assertIn("rOut += (hi.y - lo.y) * .25f; szer += (hi.x - lo.x) * .25f;", f)            # the own tyre's size
        self.assertIn("return new Vector3(c.x + sg * (szer * .5f - .015f * K), c.y, c.z);", f)     # the rim's face inside the tyre's
        # 18:08 "rozmiar można dać do wyboru od 17 do 21": a tyre set per size, from the rim's bead to the own tyre's radius
        self.assertIn("public static readonly int[] Cale = { 17, 18, 19, 20, 21 };", SALON)
        self.assertIn('var opony = BraxChampionsFelgiKod.Opony(root, Folder + "/OponyAuto", K, rOut / K, szer / K, Cale);', f)
        self.assertIn("Opona(b, R * cale[k] / 19f, rOut, szer);", FK)
        self.assertIn('guma = BraxChampionsFoundation.Fotoskan("felga_opona", "rubberized_track", .35f,', FK)   # textured rubber
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);", f)  # switched at run time
        self.assertIn("grupa.SetActive(false);", f)
        self.assertIn("felgiNaAuto = BraxChampionsFelgiKod.Szablony(g, Folder + \"/FelgiAuto\", K, true);", SALON)

    def test_the_screen_switches_them(self):
        self.assertIn('ZapisFelg = "brax_salon_konfigurator_felgi"', KONF)
        z = body(KONF, "public void Zaloz(int k)", "\n    }")
        self.assertIn("foreach (var r in felgaWlasna) if (r) r.enabled = felga == 0;", z)
        self.assertIn("felgiGrupy[i].SetActive(i == felga);", z)
        w = body(KONF, "void WybierzFelgi(int k)", "\n    }")
        self.assertIn("PlayerPrefs.SetInt(ZapisFelg, felga);", w)
        self.assertIn("naAuto = true;", w)                                            # shown on the car
        p = body(KONF, "public void Panel(int i, U ui)", "\n    public void Wstal")
        # the button walks the car's modes: MODEL > LAKIER > FELGI > ROZMIAR > ZACISKI > TABLICA
        self.assertIn('static readonly string[] TrNazwy = { "MODEL", "LAKIER", "FELGI", "ROZMIAR", "ZACISKI", "TABLICA" };', KONF)
        self.assertIn("int nast = tryby[(tryby.IndexOf(tryb) + 1) % tryby.Count];", p)
        self.assertIn("if (ui.Dotyk(a, b, c, d)) { tryb = TrFelgi; WybierzFelgi(k); }", p)   # the rims on his picture
        # the size: the chosen rims scaled from 19", that size's tyres on; saved
        z2 = body(KONF, "public void Zaloz(int k)", "\n    void WybierzRozmiar")
        self.assertIn("g.GetChild(c).localScale = Vector3.one * (cale[rozmiar] / 19f);", z2)
        self.assertIn("oponyGrupy[s].SetActive(felga > 0 && s == rozmiar);", z2)
        self.assertIn('ZapisRozm = "brax_salon_konfigurator_rozmiar"', KONF)
        self.assertIn("felgiGrupy = km.felgi ?? new GameObject[0], oponyGrupy = km.opony ?? new GameObject[0],", SALON)
        self.assertIn("konfigurator.cale = Cale;", SALON)
        self.assertIn('new[] { "SERYJNE" }.Concat(BraxChampionsFelgiKod.Wzory.Select(w => w.nazwa))', SALON)
        self.assertIn("public static readonly float[] KonfFelgaDuza = { 806f, 222f, 1050f, 468f };", SALON)

    def test_twelve_on_the_panel_five_on_the_picture(self):
        # his picture shows five small rims (x 699-1177): touch fields only there; all designs on the panel, two rows past seven
        self.assertIn("public const int KonfFelgiSloty = 5;", SALON)
        self.assertIn("for (int i = 0; i < Mathf.Min(KonfFelgiSloty, BraxChampionsFelgiKod.Wzory.Length); i++)", SALON)
        self.assertIn("int rz = nf > 7 ? 2 : 1, wr = (nf + rz - 1) / rz;", KONF)
        self.assertIn("var b = new Rect(srR.x + kc * (bw + p * .5f), y + h * .1f + kr * (bh + p * .5f), bw, bh);", KONF)

    def test_sit_down_and_it_opens(self):
        self.assertIn('konfSiedziska.Add(W.Siedzisko(new Vector3(kx + sx, y + .78f, 267.5f) * K, Vector3.back, "KONFIGURATOR"));', SALON)
        self.assertIn("konfigurator.siedziska = konfSiedziska.Where(x => x).ToArray();", SALON)
        self.assertIn("if (siedziska != null) foreach (var s in siedziska) if (s) BraxChampionsStanowisko.Rejestruj(this, s, 0);", KONF)
        self.assertIn("if (siedziska != null && siedziska.Length > 0) return \"\";", KONF)   # no second AKCJA by the stools
        self.assertIn('R.HokerSkorzany(korzen, b, "SALON AUTO | konfigurator: hoker"', SALON)   # the region's leather stool


class JasnySalon(unittest.TestCase):
    def test_bright_with_red(self):
        # 18:31-21:07 ("Ten sufit i te szare … zakaz", "jaki kolor przeważa", "ja już dostarczałem … cały projekt"): his
        # board as it is - a white stone floor (no yellow grey_tiles, no beige limestone), black ceilings with white LED
        # lines, black columns, white walls, red LED strips; black is black (no graphite library granite)
        self.assertIn('posadzka = BraxChampionsFoundation.Fotoskan("salon_auto_posadzka", "marble_01", 3.6f, new Color(.90f, .90f, .89f), BraxChampionsFoundation.MeanMarble01);', SALON)
        self.assertNotIn('"grey_tiles"', SALON); self.assertNotIn("LibraryMarbleWhite(", SALON); self.assertNotIn("LibraryMarble(", SALON)
        self.assertIn('sufit = BraxChampionsFoundation.Fotoskan("salon_auto_sufit", "concrete_tile_facade", 2.09f, new Color(.05f, .05f, .055f)', SALON)
        self.assertIn('marmur = BraxChampionsFoundation.Fotoskan("salon_auto_marmur", "marble_01", 3.6f, new Color(.92f, .92f, .91f)', SALON)
        self.assertIn('marmurCzarny = BraxChampionsFoundation.Fotoskan("salon_auto_marmur_czarny", "granite_tile", 1.2f, new Color(.09f, .09f, .095f)', SALON)
        self.assertIn("b.BoxMinMax(ledCzerwony, AX0, BX1 - Wall, yc0 + .12f, yc0 + .2f, AZ0, AZ0 + .012f);", SALON)   # the gallery's red LED edge
        self.assertIn('Fotoskan("salon_auto_sciana", "white_stucco_02"', SALON)
        self.assertIn("b.BoxMinMax(blatCzarny, x - ColR + .02f, x + ColR - .02f, y0, y1, z - ColR + .02f, z + ColR - .02f);", SALON)   # black columns
        self.assertIn("b.BoxMinMax(ledCzerwony, HandX1 + .2f, BX1 - Wall, y + 3.2f, y + 3.35f, BZ0 + Wall, BZ0 + Wall + .05f);", SALON)
        # the LED materials glow (CityStaticPBR _EmissionColor), white and red
        self.assertIn('ledBialy = BraxChampionsHarbour.Surface("salon_auto_led_bialy", new Color(1f, .98f, .95f), .3f, 0f, new Color(1.7f, 1.65f, 1.55f));', SALON)
        self.assertIn('ledCzerwony = BraxChampionsHarbour.Surface("salon_auto_led_czerwony", new Color(.90f, .04f, .05f), .3f, 0f, new Color(1.6f, .05f, .06f));', SALON)
        # every material inside takes the interior light (the city's blue-sky / olive-ground ambient made white grey-brown)
        self.assertIn("BraxChampionsInteriorLight.Apply(sufit, BraxChampionsInteriorLight.Ceilings);", SALON)
        self.assertIn("foreach (var m in new[] { okladzina, fascia, zebra, dach }) BraxChampionsInteriorLight.Facade(m);", SALON)
        # the turntable: no red inlay (its lathe caps painted the whole disc), its rings without caps, a white LED ring
        ob = SALON.split("static void Obrotnica(", 1)[1].split("\n    }\n", 1)[0]
        self.assertEqual(ob.count("Quaternion.identity, false, false);"), 2); self.assertIn("b.Lathe(ledBialy,", ob)
        self.assertNotIn("db.Lathe(czerwien", SALON)
        # letters on the white walls black (white on white was gone)
        self.assertIn('Letters3D.Text(b, biel, czern, "STREFA TUNINGU", new Vector3(xc, y + .1f, pz1 + .008f)', SALON)   # on the black plinth
        self.assertNotRegex(SALON, r'Text\(b, biel, czern, "[A-ZĄĆĘŁŃÓŚŹŻ /]+", new Vector3\([^;]*BZ0 \+ Wall \+ \.01f\)')

    def test_cars_on_plinths(self):
        self.assertIn("public const float Podest = .1f;", SALON)
        self.assertIn("float y = a.pietro ? FFL1 + Podest : a.obrotnica ? FFL0 + TurnH : FFL0 + Podest;", SALON)
        pl = body(SALON, "// ---- every other car on a plinth", "\n        }")
        self.assertIn("b.RoundedBox(blatCzarny,", pl); self.assertIn("b.RoundedBox(czerwien,", pl)

    def test_configurator_zone(self):
        self.assertIn("b.BoxMinMax(marmurCzarny, kx - 4.2f, kx + 4.2f, y, y + 4.7f, BZ0 + Wall, BZ0 + Wall + .03f);", SALON)
        # 17:44 "Tutaj się dubluje napis": his picture has its own KONFIGURATOR - the 3D title only without it
        self.assertEqual(SALON.count('"KONFIGURATOR", new Vector3(kx, y + 4.22f'), 1)

    def test_his_cap_and_mural(self):
        self.assertIn('public const string KapselPlik = "Assets/Source/Mistrzowie/SalonWlasciciel/felgi/kapsel_braxhorn.png";', FK)
        self.assertIn("b.TriangleUV(kapsel,", FK)
        self.assertIn('ObrazWlasciciela("plakat_felgi", FelgiFolder, false)', SALON)
        self.assertIn('BraxChampionsHarbour.Surface("salon_auto_wydruk_" + plik', SALON)   # a print, no light
        inst = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-salon-felgi-20261130", "SalonWlasciciel",', inst)
        pack = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-salon-felgi-20261130"
        self.assertTrue((pack / "manifest.json").is_file())
        self.assertTrue((pack / "part-000.cms").is_file())
        # his pictures never in the clear in the repository
        self.assertFalse(list((ROOT / "unity-city/Assets/Source/Mistrzowie").glob("SalonWlasciciel/**/*.png")))
        tool = (ROOT / "unity-tools/mistrzowie/salon/felgi_wlasciciela.py").read_text(encoding="utf-8")
        self.assertIn("CAP_BOX = (93, 43, 1157, 1107)", tool)


if __name__ == "__main__":
    unittest.main()
