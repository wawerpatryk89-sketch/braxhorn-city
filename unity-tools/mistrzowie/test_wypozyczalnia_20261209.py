"""MIASTO MISTRZÓW — wypożyczalnia skuterów wodnych i łodzi (właściciel 9.12.2026 14:42 „Wypożyczalnie skuterów wodnych i łodzi
masz zrobić”, „Oba w marinie”; 17:23 „ma być biuro z prawdziwym szyldem, kurwa, ładnym, pięknym. W środku ma być wypełnione,
tam będzie ktoś siedział i będzie tam pracował”, „wygląda, jakby nad wodą stało”; 17:30 „I oferty, żeby tam były możliwość
wypożyczenia i kupna ... później będziemy ustalać ceny”): biuro na lądzie, na działce Z4 za budkami promenady, przy marinie."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
WY = (ED / "BraxChampionsWypozyczalnia.cs").read_text(encoding="utf-8")
PORT = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
PROM = (ROOT / "unity-tools/mistrzowie/promenade_layout.py").read_text(encoding="utf-8")
FUND = (ROOT / "unity-tools/mistrzowie/legacy_foundation.py").read_text(encoding="utf-8")
PREP = (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")


class NaLadzie(unittest.TestCase):
    def test_dzialka_z4_za_budkami(self):
        self.assertIn("DZIALKI_ZA_BUDKAMI=[(135,-108,70,18),(285,-108,70,18),(565,-108,70,18),(890,-108,70,18)]", PROM)
        self.assertIn("public const float LX0 = 913f, LX1 = 941f, LZ0 = -108f, LZ1 = -90f;", WY)          # inside Z4: x 890-960
        self.assertIn("public const float BX0 = 919f, BX1 = 935f, BZ0 = -101f, BZ1 = -92f;", WY)
        self.assertIn(" if role=='plot_base':return -.25", FUND)
        self.assertIn("m.BoxMinMax(bruk, LX0, LX1, -.32f, Teren, LZ0, LZ1);", WY)                          # flush with the lawn
        self.assertIn('BraxChampionsMeshBatch.Collider(kol, "plac wypożyczalni"', WY)
        self.assertIn("public const float SX0 = 926f, SX1 = 929f, SZ0 = -120f;", WY)                       # the path from the promenade
        self.assertNotIn("BraxChampionsWypozyczalnia.Zbuduj(", PORT)
        current = (ROOT/"unity-city/Assets/Editor/Mistrzowie/BraxPromenadaMontaz.cs").read_text()
        self.assertEqual(current.count('Model(office,"YachtClub/BRAXHORN_Yacht_Club")'), 1)
        self.assertIn('new Vector3(927,0,-96.5f)', current)
        self.assertIn('AddComponent<BraxYachtOffice>()', current)

    def test_nie_na_wodzie(self):
        for slowo in ("SkiPontoonY", "PontoonY", "plywak", "pływający domek"):
            self.assertNotIn(slowo, WY)

    def test_prawdziwe_tekstury(self):
        for slug in ("rectangular_paving", "granite_tile", "white_stucco_02", "hinoki_planks", "smoked_walnut_veneer", "large_floor_tiles_02", "teak_veneer", "marble_01"):
            self.assertIn('"' + slug + '"', WY)
            self.assertIn("'" + slug + "'", PREP)


class Szyld(unittest.TestCase):
    def test_zloty_szyld_i_znak(self):
        self.assertIn('public const string Napis = "WYPOŻYCZALNIA", Podpis = "SKUTERY WODNE • ŁODZIE MOTOROWE";', WY)
        self.assertIn("BraxChampionsLetters3D.Text(m, zloto, zloto, Napis, new Vector3(928.4f, 3.5f, zf), 180f, .56f", WY)
        self.assertIn('var zloto = BraxChampionsFoundation.ZlotoPolerowane("marina_wypozyczalnia_zloto");', WY)
        self.assertIn("BraxChampionsKlubKladow.Znak(m, zloto,", WY)
        self.assertNotIn("TextMesh", WY)
        self.assertNotIn("LegacyRuntime", WY)
        self.assertNotIn("RIVA", WY.upper().replace("RIVAL", ""))                                   # BRAXHORN only

    def test_noca(self):
        self.assertIn("BraxChampionsLatarnieBudowa.Grupa(root.gameObject, lista, true);", WY)
        self.assertIn("m.BoxMinMax(led, BX0 + .65f, BX1 - .65f, Witryna + .01f, Witryna + .035f, zf - .02f, zf);", WY)


class Wnetrze(unittest.TestCase):
    def test_biurko_i_pracownik(self):
        self.assertIn("BraxKatalog.Monitor(kat,", WY)
        self.assertIn("BraxKatalog.KeyboardMouse(kat,", WY)
        self.assertIn("BraxKatalog.Laptop(kat,", WY)
        self.assertIn('"ArenaLobby/modern_arm_chair_01/modern_arm_chair_01_2k.gltf", "fotel pracownika"', WY)
        self.assertIn('Siedzisko(new Vector3(DrzwiX, FFL + .45f, -94.45f), Vector3.back, "FOTEL");', WY)
        self.assertIn('"BRAXHORN obsada: pracownik wypożyczalni (siedzi przy biurku, pracuje)"', WY)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA_PRACOWNIK:', WY)       # reported, not substituted

    def test_wyposazenie_poly_haven(self):
        for rel in ("ArenaLobby/sofa_02/sofa_02_2k.gltf", "HotelSobczak/dining_chair_02/dining_chair_02_2k.gltf",
                    "HotelSobczak/modern_coffee_table_01/modern_coffee_table_01_2k.gltf",
                    "HotelSobczak/modern_ceiling_lamp_01/modern_ceiling_lamp_01_1k.gltf",
                    "Premium/drawer_cabinet/drawer_cabinet_1k.gltf",
                    "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf"):
            self.assertIn('"' + rel + '"', WY)
        self.assertIn('const string path = "Assets/Source/Mistrzowie/ArenaLobby/life_jacket/life_jacket_1k.gltf";', WY)
        mod = (ROOT / "unity-tools/mistrzowie/prepare_arena_lobby_models.py").read_text(encoding="utf-8")
        self.assertIn("'life_jacket': ('1k', {", mod)

    def test_drzwi_automatyczne(self):
        self.assertIn("var auto = d.gameObject.AddComponent<BraxDrzwiAutomatyczne>();", WY)
        self.assertIn("GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);", WY)


class Karty(unittest.TestCase):
    """21:17 „każdy, żeby miał ileś mocy, numerek swój ... Ile koni ma, jaką prędkość osiąga ... wyścigowe ... jedna lepsza od
    drugiej ... wchodzisz do wypożyczalni i sobie wybierasz, chcesz taką, tyle koni”"""

    def test_karta_kazdej_lodzi(self):
        k = (ED / "BraxChampionsMotorowkiKarty.cs").read_text(encoding="utf-8")
        blok = k[k.index("Karty =") : k.index("};", k.index("Karty ="))]
        import re
        karty = re.findall(r'\("([^"]+)", (\d), (\d+), (\d+), ([\d.]+)f\)', blok)
        self.assertEqual(len(karty), 10)
        moc = [int(s) * int(km) for _, s, km, _, _ in karty]; v = [int(x) for *_, x, _ in karty]
        self.assertEqual(len(set(moc)), 10); self.assertEqual(len(set(v)), 10)
        self.assertGreaterEqual(min(v), 80)                                                        # all fast: racing boats
        harb = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
        mot = harb[harb.index("Motorowki=\n"):harb.index("};", harb.index("Motorowki=\n"))]
        pary = re.findall(r'\("(\w+)","(\w+)"\)', mot)
        nazwy = {"riva": "KLASYK", "racer": "RACER", "apex": "APEX X12", "speedster": "SPEEDSTER", "gt": "GRAN TURISMO", "vortex": "VORTEX R12"}
        for (model, _), (nazwa, *_) in zip(pary, karty):
            self.assertTrue(nazwa.startswith(nazwy[model]), (model, nazwa))                         # the card fits its berth's boat
        self.assertIn("v.maxSpeed=PredkoscGry(i);v.accel=v.maxSpeed/BraxChampionsMotorowkiKarty.Karty[i].doMax;", harb)
        self.assertIn("public static float PredkoscGry(int miejsce)=>BraxChampionsMotorowkiKarty.Karty[miejsce].kmh/3.6f*K;", harb)
        self.assertEqual(harb.count("Karta(vessel,bay);"), 2)                         # every motorboat berth (the Riva's, his new ones')
        self.assertEqual(max(v), int(karty[7][3]))                                                 # 23:16 the catamaran the fastest (10.12: berth 08)
        self.assertNotIn('v.label=', harb)                                                         # "MOTORÓWKA" seats the helm

    def test_numer_na_burtach(self):
        harb = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
        self.assertIn('FaceText(root,"Riva: numer "+nr+" na burcie",nr,p,n,.30f,', harb)
        self.assertIn('RivaNumery(model,root.transform,Numer(Miejsce(bay.id)));', harb)
        self.assertIn('hullNumbers="+NumeryNaBurtach+"/20"', harb)
        for x in ("PlaceMotorowka(", "motorowki_01", "KolorMotorowki"):                         # 21:37 his Tripo boats gone
            self.assertNotIn(x, harb)
        self.assertFalse((ROOT / "unity-city/Prywatne/braxhorn-sklep-motorowki-01").exists())
        # 23:12-23:16 his new models: the number and BRAXHORN on both sides (measured bands), the flag, the card
        self.assertIn('FaceText(root,model+": "+(napis?"BRAXHORN":"numer "+nr)+" na burcie ("+z.nazwa+")",napis?"BRAXHORN":nr,Lok(z.p),Kier(z.n),', harb)

    def test_galeria_po_numerach(self):
        start = WY.index("Lodzie =\n"); blok = WY[start:WY.index("};", start)]
        import re
        miejsca = [int(x) for x in re.findall(r'\("\w+", (-?\d+),', blok)]
        self.assertEqual(miejsca, [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, -1, -1])                         # every berth's boat in its number
        self.assertIn('BraxChampionsLetters3D.Text(m, passe, rama, osiagi, new Vector3(x, y0 - .205f, z), 90f, .042f,', WY)


class Oferty(unittest.TestCase):
    def test_wypozycz_i_kup(self):
        self.assertIn('public const string AkcjaWypozycz = "WYPOŻYCZ SKUTER ALBO ŁÓDŹ", AkcjaKup = "KUP SKUTER ALBO ŁÓDŹ";', WY)
        self.assertIn('Akcja(root, "wypozyczalnia_wypozycz", AkcjaWypozycz,', WY)
        self.assertIn('Akcja(root, "wypozyczalnia_kup", AkcjaKup,', WY)
        self.assertIn("var a = g.AddComponent<BraxPunktAkcji>();", WY)
        self.assertIn('Oferta(m, graf, zloto, biel, -95.25f, "WYPOŻYCZENIE");', WY)
        self.assertIn('Oferta(m, graf, zloto, biel, -98.25f, "SPRZEDAŻ");', WY)
        self.assertNotIn("BraxPortfel", WY)                                  # the prices: the owner sets them later (17:30)

    def test_obrazy_naszych_lodzi(self):
        # 18:13-18:14 "obrazki ... na ścianach, jakie mamy łodzie i motorówki. Jachty"; 18:38 "porobić zdjęcia ... Każdego"
        start = WY.index("public static readonly (string plik, int miejsce, string podpis, bool wlasciciela)[] Lodzie =")
        blok = WY[start:WY.index("};", start)]
        self.assertEqual(blok.count("true)"), 8); self.assertEqual(blok.count("false)"), 4)         # his eight: only encrypted
        self.assertIn('public const string ObrazyWlasciciela = "Assets/Source/Prywatne/Miasto/motorowki_02/_tekstury/zdjecia/";', WY)
        self.assertIn("ObrazyLodzi(m, graf, zloto, biel);", WY)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA_OBRAZ: brak "', WY)
        self.assertNotIn("RIVA", blok.upper())                                                     # BRAXHORN only
        narz = (ROOT / "unity-tools/mistrzowie/wypozyczalnia/obrazy_lodzi.py").read_text(encoding="utf-8")
        modele = ROOT / "unity-city/Assets/Source/HarborBeach/Models"
        # (10.12 the light classic no longer at a berth: its photograph no longer taken)
        for plik, glb in (("skuter_wodny", "jetski_01.glb"), ("motorowka", "bateau_riva_boat.glb"), ("motorowka_heban", "bateau_riva_boat.glb"),
                          ("jacht", "yacht.glb")):
            self.assertIn('("%s", "%s",' % (plik, glb), narz)                                     # the marina's own models
            self.assertTrue((modele / glb).exists())
            jpg = ROOT / "unity-city/Assets/Source/Mistrzowie/Wypozyczalnia/obrazy" / (plik + ".jpg")
            self.assertEqual(jpg.read_bytes()[:3], b"\xff\xd8\xff")
        cred = (ROOT / "unity-city/Assets/Source/Mistrzowie/Wypozyczalnia/CREDITS.md").read_text(encoding="utf-8")
        for autor in ("Jungle Jim", "Configcars / maxipub", "Sergei"):
            self.assertIn(autor, cred)
        imp = (ED / "BraxChampionsWypozyczalniaTextureImport.cs").read_text(encoding="utf-8")
        self.assertIn('public const string Folder = "Assets/Source/Mistrzowie/Wypozyczalnia/";', imp)
        self.assertRegex((ED / "BraxChampionsWypozyczalniaTextureImport.cs.meta").read_text(), r"guid: [0-9a-f]{32}\nMonoImporter:")

    def test_meta(self):
        self.assertRegex((ED / "BraxChampionsWypozyczalnia.cs.meta").read_text(), r"guid: [0-9a-f]{32}\nMonoImporter:")


if __name__ == "__main__":
    unittest.main()
