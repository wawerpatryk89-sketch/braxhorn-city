"""MIASTO MISTRZÓW - the BRAXHORN cars in the salon (owner 30.11.2026 17:37 "w tym salonie mają być wszystkie Braxhorn, nasze
samochody"; 17:50 "Tylko te sportowe samochody wszystkie"; 18:08 "rozmiar … od 17 do 21")."""
import json
import re
import sys
import unittest
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[2]
SALON = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
TOOL = (ROOT / "unity-tools/mistrzowie/salon/auta_salonu.mjs").read_text(encoding="utf-8")
PACKER = (ROOT / "unity-tools/mistrzowie/salon/przygotuj_auta_salonu.py").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-salon-auta-01"
KLUCZE = ["coupe_bx10013", "gt6_bx10007", "graphite_bx10014", "l8_bx10011", "roadster_bx10009", "metalik_bx10010",
          "s2_spider_bx10008", "shooting_bx10012"]


class Paczka(unittest.TestCase):
    def test_the_eight_sports_cars_encrypted(self):
        m = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "pojazdy_salon_01")
        for k in KLUCZE:
            self.assertIn("pojazdy_salon_01/%s.glb" % k, m["files"])
            self.assertIn("pojazdy_salon_01/%s_lod1.glb" % k, m["files"])
            self.assertTrue(any(f.startswith("pojazdy_salon_01/_tekstury/%s/" % k) for f in m["files"]))
        self.assertIn("pojazdy_salon_01/katalog.json", m["files"])
        for p in m["parts"]:
            self.assertTrue((PACK / p["name"]).is_file()); self.assertLess(p["bytes"], 95 * 1024 * 1024)
        for f in ("recipient.crt", "recipient.pem.enc"):
            self.assertTrue((PACK / f).is_file())
        # never in the clear: the repository is public
        self.assertFalse(list((ROOT / "unity-city/Assets/Source/Prywatne/Miasto").glob("pojazdy_salon_01/**/*.glb")))
        # the shop installer stages every braxhorn-sklep-* pack to Assets/Source/Prywatne/Miasto/<target>
        inst = (ROOT / "unity-tools/sklep/install_sklep_modele.py").read_text(encoding="utf-8")
        self.assertIn('packs.glob("braxhorn-sklep-*")', inst)

    def test_the_tool_turns_scales_and_keeps_nothing_glowing(self):
        for k in KLUCZE:
            self.assertIn("  %s:" % k, TOOL)
        self.assertNotIn("Ambulans", TOOL); self.assertNotIn("Policja", TOOL); self.assertNotIn("Taxi", TOOL)   # 17:50 not the service cars
        self.assertIn("const yaw = Math.atan2(f[0], f[1]);", TOOL)                                 # the front to +z
        self.assertIn("k2.FL.srodek[2] > k2.RL.srodek[2] && k2.FL.srodek[0] > k2.FR.srodek[0]", TOOL)   # checked after
        self.assertIn("const s = a.dl / (hi[2] - lo[2]);", TOOL)                                  # its real length
        self.assertIn("m.setEmissiveFactor([0, 0, 0]); m.setEmissiveTexture(null);", TOOL)       # nothing glowing
        self.assertIn("export const LOD0_MAX = 160000, LOD1_RATIO = .25;", TOOL)
        self.assertIn("if (p.getIndices() && p.getIndices().getCount() < 3) throw new Error(", TOOL)   # no part wiped out
        self.assertIn("if (nowe.length < cel3 * .6) continue;", TOOL)
        self.assertIn("quantize({ quantizePosition: 14, quantizeNormal: 10, quantizeTexcoord: 12 })", TOOL)

    def test_shared_textures_outside_the_glb(self):
        # LOD0 and LOD1 point at the same files (named by content): no second copy in the game; the CI step that takes
        # images out of a .glb leaves an image that already has a uri as it is
        self.assertIn('name = "%s_%s%s%s.%s" % (key, hashlib.sha256(b).hexdigest()[:10], "__lin" if lin else "", wrap, ext)', PACKER)
        self.assertIn('img["uri"] = "_tekstury/%s/%s" % (key, name)', PACKER)
        osobno = (ROOT / "unity-tools/mistrzowie/tekstury_glb_osobno.py").read_text(encoding="utf-8")
        self.assertIn('or img.get("uri")', osobno)
        imp = (ROOT / "unity-city/Assets/Editor/Claude/BraxMiastoAssetyTekstury.cs").read_text(encoding="utf-8")
        self.assertIn('assetPath.Contains("/_tekstury/")', imp); self.assertIn('EndsWith("__lin")', imp)

    def test_the_salon_loads_them_from_the_pack(self):
        self.assertIn('!string.IsNullOrEmpty(a.paczka) ? BraxMiastoAssety.Baza + a.paczka + "/" + a.plik + dopisek + ".glb"', SALON)
        self.assertEqual(len(re.findall(r'paczka = PaczkaAut, nazwa = "BRAXHORN', SALON)), 4)
        for k in KLUCZE:
            if k in {"l8_bx10011","coupe_bx10013","shooting_bx10012","gt6_bx10007"}:                                                          # 9.12 22:10 out (dented front)
                self.assertNotIn('plik = "%s", paczka = PaczkaAut' % k, SALON); continue
            self.assertIn('plik = "%s", paczka = PaczkaAut' % k, SALON)
        # the turntable's star: the silver E7 (his poster's front car); the configurator's: the garnet roadster
        self.assertIn('new Auto { plik = "E7", paczka = Prestige, nazwa = "BRAXHORN E7", dlugosc = 4.93f, x = TurnX, z = TurnZ, yaw = 0f, obrotnica = true,', SALON)
        # a missing pack never silently: the car's warning names the pack
        self.assertIn('"the owner\'s pack " + a.paczka', SALON)
        self.assertNotIn("car_rev", SALON); self.assertNotIn("car_s4", SALON); self.assertNotIn("car_r8", SALON)

    def test_the_preview_finds_them_locally(self):
        cars = (ROOT / "unity-tools/mistrzowie/podglad_premium/cars.py").read_text(encoding="utf-8")
        self.assertIn("os.environ.get('PODGLAD_AUTA')", cars)
        self.assertIn("if a.get('normalized'):", cars)


class PlakatIVip(unittest.TestCase):
    def test_his_poster_at_the_reception_and_on_the_billboard(self):
        # 18:12 "Do salonu … miejsce na to i bilbord na mieście"; 18:31 "Na recepcji miałeś dać te zdjęcie"
        inst = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-salon-plakaty-20261130", "SalonWlasciciel",', inst)
        m = json.loads((ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-salon-plakaty-20261130/manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(list(m["files"]), ["plakaty/plakat_sport_cars.png"])
        self.assertFalse(list((ROOT / "unity-city/Assets/Source/Mistrzowie").glob("SalonWlasciciel/plakaty/*.png")))
        self.assertIn("if (!PlakatRecepcji(b, rx, y, wz1))", SALON)                  # the letters only without it
        # 18:43-18:44 "Czemu nie dałeś go na całą tą ścianę … jako mural na tą całą ścianę": from the floor to the gallery's
        # ceiling, the black wall as wide as the poster (0.3 m each side), a red LED line framing it
        self.assertIn("public const float PlakatH = 4.62f, PlakatW = PlakatH * 1672f / 941f,", SALON)
        self.assertIn("float h = PlakatH, w = PlakatW, y0 = y + .1f;", SALON)
        self.assertIn("wx0 = rx - PlakatW * .5f - .3f, wx1 = rx + PlakatW * .5f + .3f, wy1 = FFL1 - Slab1;", SALON)
        self.assertLessEqual(.1 + 4.62 + .06, 5.4 - .4 - .18)                          # under the gallery's ceiling
        self.assertIn("b.BoxMinMax(ledCzerwony, rx - w * .5f - .06f, rx + w * .5f + .06f, y0 - .06f, y0 + h + .06f, wz1, wz1 + .03f);", SALON)
        self.assertIn("        Billboard(b, yg);\n", SALON)
        bill = SALON.split("static void Billboard(", 1)[1].split("\n    }\n", 1)[0]
        self.assertIn("KB(b, okladzina, BillX0, BillX1, yg + .66f, yg + BillH, z0, z1);", bill)   # one solid slab, no thin posts
        self.assertNotIn("Cylinder", bill)
        self.assertIn("foreach (float sg in new[] { 1f, -1f })", bill)                # both faces
        self.assertIn("Vector3 P(float u, float v) => new Vector3(xc + sg * (w * .5f - u * w), v0 + h - v * h, zf + sg * .045f);", bill)
        # on the salon's own site (x 1015..1113, z 255..313), east of the glass (x 1102)
        self.assertIn("BillX0 = 1102.6f, BillX1 = 1109.4f, BillZ = 309.5f", SALON)

    def test_vip_offices(self):
        # 18:32 "A to VIP? Strefa czy wieśniaków? Bo wygląda strasznie"
        o = SALON.split("// ---- the sales offices (the board's BIURA SPRZEDAŻY)", 1)[1].split("// ---- the configurator", 1)[0]
        self.assertIn("KB(b, sciana, ox0, ox1, y, yt, oz0 - .25f, oz0);", o)           # the back wall white, his poster on it
        self.assertIn('BraxChampionsLetters3D.Text(b, ledCzerwony, czerwien, "BIURA VIP"', o)   # red LED letters
        self.assertEqual(o.count("yt, (1060.6f, 1061.8f), true);") + o.count("yt, (1066.2f, 1067.4f), true);") + o.count("(oz1, oz1), true);"), 3)   # frameless glass
        self.assertIn('Model(R.Fotel, "biuro VIP: fotel doradcy"', o)
        self.assertIn('Model(R.FotelKoniak, "biuro VIP: fotel klienta"', o)
        self.assertIn('Model(R.LampaWiszaca, "biuro VIP: lampa"', o)
        self.assertIn('"BIURA VIP"', o)
        self.assertIn("KB(b, marmurCzarny, dx - 1f, dx + 1f, y + .08f, y + .68f, dz - .38f, dz + .38f);", o)
        self.assertNotIn("drewno", o)                                                   # the teak desk is gone


class KonfiguratorModele(unittest.TestCase):
    KONF = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")

    def test_every_braxhorn_car_at_the_configurator(self):
        # 17:44 "wszystkie samochody … powinny być w konfiguratorze"; 17:45 "musi się zgadzać z tym, co mamy na stanie"
        self.assertIn("if (string.IsNullOrEmpty(a.paczka) || a.konfig) continue;", SALON)
        self.assertIn("var k = a; k.x = baza.x; k.z = baza.z; k.yaw = baza.yaw; k.obrotnica = false; k.pietro = false;", SALON)
        self.assertIn("try { Postaw(g, k, true); }", SALON)
        self.assertIn("if (konfModel) { root.gameObject.SetActive(false); return true; }", SALON)       # hidden, no AKCJA
        self.assertIn("if (!konfModel) Ekspozycja.Add(", SALON)
        self.assertIn("konfigurator.modele = konfModele.Select(km => new BraxChampionsKonfigurator.Model", SALON)
        # the paint names agree with the pack's tool (the configurator repaints those materials)
        for plik, farba in re.findall(r'plik = "([a-z0-9_]+)", paczka = PaczkaAut,[^}]*?farba = "([^"]+)"', SALON, re.S):
            self.assertIn("%s:" % plik, TOOL)
            self.assertIn("lakier: '%s'" % farba, TOOL)
        # the plinth takes the longest model
        self.assertIn("L = (a.konfig ? Auta.Where(c => !string.IsNullOrEmpty(c.paczka)).Max(c => c.dlugosc) : a.dlugosc) + .5f", SALON)

    def test_the_screen_switches_the_model(self):
        u = self.KONF.split("public void UstawModel(int m, bool zaloz = true)", 1)[1].split("\n    void WybierzModel", 1)[0]
        self.assertIn("modele[i].korzen.SetActive(i == model);", u)
        self.assertIn("nadwozie = md.nadwozie ?? new Renderer[0]; gniazda = md.gniazda ?? new int[0];", u)
        self.assertIn("wlasny = null;", u)
        self.assertIn("Maluj(wybrany);", u)                                                  # the chosen paint and rims carry over
        self.assertIn('ZapisModel = "brax_salon_konfigurator_model"', self.KONF)
        self.assertIn('indeks == 0 ? "FABRYCZNY"', self.KONF)  # preserve saved factory finishes
        self.assertIn("string podpis = Krotko(md.nazwa);", self.KONF)
        self.assertIn("Color.white : Ramka)) WybierzModel(k);", self.KONF)


class TablicaNick(unittest.TestCase):
    KONF = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")
    TAB = (ROOT / "unity-city/Assets/Mistrzowie/BraxTablica.cs").read_text(encoding="utf-8")

    def test_the_players_nick_on_the_plates(self):
        # 17:51 "tablica rejestracyjna z nickiem gracza … To akceptuję na pewno"
        self.assertTrue((ROOT / "unity-city/Assets/Mistrzowie/BraxTablica.cs.meta").is_file())
        self.assertIn('public const string ZapisNick = "brax_gracz_nick";', self.TAB)
        self.assertIn("case 'Ł': c = 'L'; break;", self.TAB)                                   # Polish letters to Latin
        self.assertIn("public const int MaxZnakow = 9;", self.TAB)
        self.assertIn("float sx = suma > pole ? pole / (float)suma : 1f", self.TAB)              # a long nick narrowed
        self.assertIn("d[0] != 'B' || d[1] != 'X' || d[2] != 'T' || d[3] != 'B'", self.TAB)
        tool = (ROOT / "unity-tools/mistrzowie/salon/tablica_nick.py").read_text(encoding="utf-8")
        self.assertIn('data = bytearray(b"BXTB")', tool)
        self.assertIn('PACK, TARGET = "braxhorn-sklep-salon-tablica-01", "pojazdy_salon_tablica"', tool)
        m = json.loads((ROOT / "unity-city/Prywatne/braxhorn-sklep-salon-tablica-01/manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "pojazdy_salon_tablica"); self.assertEqual(list(m["files"]), ["pojazdy_salon_tablica/tablica.bytes"])
        # its own target: two packs on one target would replace each other (install_sklep_modele removes the folder)
        self.assertNotEqual(m["target"], "pojazdy_salon_01")
        self.assertIn('public const string TablicaPlik = BraxMiastoAssety.Baza + "pojazdy_salon_tablica/tablica.bytes";', SALON)
        self.assertIn('if (ms[i].name.StartsWith("Rejestracja")) km.tablice.Add((r, i));', SALON)
        # the screen: TABLICA, the phone's keyboard, the plates by a property block
        self.assertIn('TouchScreenKeyboard.Open(wpis, TouchScreenKeyboardType.Default, false, false, false, false, "NICK NA TABLICĘ", BraxTablica.MaxZnakow)', self.KONF)
        self.assertIn("blokT.SetTexture(MainTex, tablicaTex);", self.KONF)
        self.assertIn("if (tablica && modele!=null && model<modele.Length && modele[model]?.tablice?.Length>0) tryby.Add(TrTablica);", self.KONF)

    def test_the_calipers_colour(self):
        # 17:44 "tarcze hamulcowe, kolory … żeby było realnie, to można było zmienić podczas gry"
        self.assertIn('if (prestigeZacisk || ms[i].name.StartsWith("Zacisk") || ms[i].name.IndexOf("caliper", StringComparison.OrdinalIgnoreCase) >= 0) km.zaciski.Add((r, i));', SALON)
        self.assertIn('public static readonly string[] ZaciskiNazwy = { "SERYJNE", "CZERWONE", "CZARNE", "ŻÓŁTE", "NIEBIESKIE", "SREBRNE", "POMARAŃCZOWE" };', self.KONF)
        z = self.KONF.split("public void Zaciski(int k)", 1)[1].split("\n    void WybierzZaciski", 1)[0]
        self.assertIn("blokZ.SetColor(Kolor, zacisk == 0 ? zaciskiWlasne[i] : ZaciskiKolory[zacisk]);", z)
        self.assertIn('ZapisZacisk = "brax_salon_konfigurator_zaciski"', self.KONF)
        self.assertIn("if (zaciski.Length > 0) tryby.Add(TrZaciski);", self.KONF)


if __name__ == "__main__":
    unittest.main()
