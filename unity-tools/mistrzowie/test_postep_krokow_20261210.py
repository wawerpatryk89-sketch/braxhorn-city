"""MIASTO MISTRZÓW - the world built in steps and saved as it goes (owner 10.12.2026 06:29-06:34: "przed każdym padnięciem ma
robić zapis miasta, żeby kontynuację robić, nie od nowa"; "Zapis po każdym kroku ... Strażnik pamięci ... Następny przebieg
otwiera zapisany świat i kontynuuje od pierwszego niezrobionego kroku"): BraxChampionsPostep and its use by the build."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
POSTEP = (ED / "BraxChampionsPostep.cs").read_text(encoding="utf-8")
BUILD = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")
BUD = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")


class Postep(unittest.TestCase):
    def test_the_progress_file_and_its_contents(self):
        self.assertIn('public const string Plik = "mistrzowie-postep.json";', POSTEP)
        for t in ("public string commit", "public List<string> kroki", "public string raport", "dociskWille, dociskTor, dociskOsiedlePolnoc, dociskOsiedleMorze, dociskDomWawerow",
                  "public List<string> klucze", "public List<int> wartosci", "public bool czesc1Gotowa"):
            self.assertIn(t, POSTEP)
        # only this very commit's progress resumes, and never a finished part 1
        self.assertIn("s.commit == commit && s.kroki.Count > 0 && !s.czesc1Gotowa", POSTEP)

    def test_checkpoint_saves_the_scene_and_assets_before_the_list(self):
        z = POSTEP[POSTEP.index("public static void Zapisz("):POSTEP.index("public static void Czesc1Gotowa")]
        a, b, c = z.index("AssetDatabase.SaveAssets();"), z.index("EditorSceneManager.SaveScene(sc)"), z.index("File.WriteAllText(Plik + \".tmp\"")
        self.assertLess(a, b); self.assertLess(b, c)
        self.assertIn("File.Copy(Plik + \".tmp\", Plik, true)", z)            # the list replaced whole, never half written

    def test_checkpoints_every_ten_minutes_and_on_low_memory(self):
        self.assertIn("public const float MinutyMiedzyZapisami = 10f;", POSTEP)
        k = POSTEP[POSTEP.index("static void PoKroku("):POSTEP.index("public static void Zapisz(")]
        self.assertIn("MaloPamieci(out string opis)", k)
        self.assertIn(">= MinutyMiedzyZapisami", k)
        self.assertIn("throw new Przerwij(", k)
        self.assertLess(k.index("Zapisz("), k.index("throw new Przerwij("))     # saved first, then the process ends
        for t in ('"/proc/meminfo"', '"MemAvailable:"', '"SwapFree:"', "MinPamiecKb", "MinSwapKb"):
            self.assertIn(t, POSTEP)

    def test_only_top_steps_are_recorded(self):
        k = POSTEP[POSTEP.index("public static void Krok("):POSTEP.index("static void PoKroku(")]
        self.assertIn("if (Zrobiony(krok))", k)
        self.assertIn("glebokosc > 0", k)                                       # a step inside a step is never saved alone
        self.assertIn("BraxChampionsFoundation.Optional(krok, a)", k)         # the old rule: a failed piece leaves nothing half

    def test_the_press_restored_on_resume(self):
        p = POSTEP[POSTEP.index("public static void PrzywrocStan()"):POSTEP.index("public static void Oznacz(")]
        for t in ("BraxChampionsWilleDzialki.DociskUstawiony = stan.dociskWille", "BraxChampionsTorKladow.DociskUstawiony = stan.dociskTor",
                  "BraxChampionsHorizon.Docisk = d;"):
            self.assertIn(t, p)


class Budowa(unittest.TestCase):
    def test_every_district_is_a_saved_step(self):
        g = BUD[BUD.index("public static int Generate()"):BUD.index("static Renderer MeshObject(")]
        kroki = re.findall(r'BraxChampionsPostep\.Krok\("([^"]+)"', g)
        for n in ("kasyno T11", "E1 centrum rozrywki", "D2 dworzec kolejowo-autobusowy", "G1 galeria główna + kino", "aquapark BRAXHORN",
                  "wille na sprzedaż: wzgórze, wyspa, nabrzeże", "dyskoteka PULS (Z70 / X800)", "apartamentowiec ", "wieżowiec "):
            self.assertIn(n, kroki)
        self.assertIn('BraxChampionsPostep.Krok("budynek "+b.id,()=>', g)
        self.assertIn("},true);", g)                                           # the arena fails loudly, as before
        # no top-level Optional left (the arena's bull inside its step stays a piece of it)
        self.assertEqual(re.findall(r"\n        BraxChampionsFoundation\.Optional\(", g), [])

    def test_resumed_assets_keep_their_guids(self):
        self.assertIn("if(Directory.Exists(Out)&&!BraxChampionsPostep.Wznowienie)throw", BUD)
        s = BUD[BUD.index("static Material Surface("):]
        self.assertIn("AssetDatabase.LoadAssetAtPath<Material>(sciezka)", s)
        self.assertIn("if(istn)EditorUtility.SetDirty(m);else AssetDatabase.CreateAsset(m,sciezka);", s)
        self.assertIn('if(wodaIstn)EditorUtility.SetDirty(water);else AssetDatabase.CreateAsset(water,Out+"/Materials/pool_water.mat");', BUD)

    def test_counts_survive_a_resume(self):
        for k in ("T11", "E1", "D2", "G1"):
            self.assertIn('BraxChampionsPostep.Wartosc("%s")==1;' % k, BUD)
            self.assertIn('BraxChampionsPostep.Licznik("%s",1);' % k, BUD)
        self.assertIn('BraxChampionsPostep.Licznik("apartamentowce",apartmentBuildings);', BUD)
        self.assertIn('BraxChampionsPostep.Licznik("wiezowce",towers);', BUD)

    def test_the_build_resumes_and_stops_cleanly(self):
        self.assertIn("bool postep=czesc!=0;", BUILD)                         # the single-process build (no -braxCzesc) as before
        self.assertIn("if(postep&&BraxChampionsPostep.Wczytaj(report.sourceCommit))", BUILD)
        for k in ('"fundament"', '"infrastruktura"', '"budynki"', '"hotel T03"'):
            self.assertIn("BraxChampionsPostep.Zrobiony(%s)" % k, BUILD)
            self.assertIn("BraxChampionsPostep.Oznacz(%s)" % k, BUILD)
        c = BUILD[BUILD.index("catch(BraxChampionsPostep.Przerwij p)"):]
        self.assertIn("if(czesc==1){ZapiszCzesc1(report,true);return;}", c[:600])
        self.assertIn("public bool niedokonczona;", BUILD)
        self.assertIn("kontynuuj1=czesc1.niedokonczona;", BUILD)
        self.assertIn("if(czesc==2&&!kontynuuj1)", BUILD)
        self.assertIn("if(postep)BraxChampionsPostep.Czesc1Gotowa(stanRaportu());", BUILD)


if __name__ == "__main__":
    unittest.main()
