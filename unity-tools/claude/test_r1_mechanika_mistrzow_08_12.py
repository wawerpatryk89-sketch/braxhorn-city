"""MIASTO R1 8.12 (właściciel 21:01–21:05): mechanika wczytywania i rysowania jak Miasto Mistrzów.

„Całą mechanikę wczytywania, rysowania i jakościowo masz wziąć z miasta mistrzów”, „duże obiekty wczytują się z zewnątrz
bryły, a środek dopiero przy podejściu”, „u ciebie w samej siłowni się już tnie”, „tekstur nie widać tak naprawdę”.
Test pilnuje ZACHOWANIA w źródłach (liczby i kolejność). Unity, Android i APK NIE są tu uruchamiane.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"


def kod(sciezka):
    return re.sub(r'//[^\n]*|/\*[\s\S]*?\*/', '', (A / sciezka).read_text(encoding="utf-8"))


WYD = kod("Claude/Runtime/BraxR1Wydajnosc.cs")
WAR = kod("Editor/Claude/Region/BraxR1WarstwyDrobne.cs")
REGION = kod("Editor/Claude/Region/BraxRegion.cs")
OBSZ = kod("Claude/BraxObszary.cs")
PODZIAL = kod("Editor/Claude/BraxClaudeObszary.cs")
BUILD = kod("Editor/BraxGymBuild.cs")
ZAPIS = kod("Editor/Claude/BraxZapisAssetu.cs")
REJESTR = kod("Editor/CityUpdates/BraxCityZoneRegistry.cs")


class RysowanieJakMistrzowie(unittest.TestCase):
    def test_liczby_sterownika_jak_mistrzowie(self):
        self.assertIn("WarstwaMale = 20, WarstwaDrobne = 21", WYD)
        self.assertIn("ZasiegMale = 260f, ZasiegDrobne = 90f, ZapasLampy = 28f", WYD)
        self.assertIn("kamera.layerCullSpherical = true", WYD)
        self.assertIn("MaxKopii = 40, BudzNaRaz = 2", WYD)            # jedno żywe lustro, reszta kopia 384 × 192
        self.assertIn("new RenderTexture(384, 192, 0", WYD)

    def test_lampy_wnetrz_ze_stref_zostaja_pod_swoim_sterowaniem(self):
        self.assertIn("GetComponentInParent<BraxWidocznoscWnetrza>(true)", WYD)
        self.assertIn("!x.enabled", WYD)                               # lampa zgaszona w buildzie zostaje zgaszona

    def test_drobiazgi_wg_reguly_mistrzow(self):
        self.assertRegex(WAR, r'm < 1\.2f \* K\) \{ g\.layer = BraxR1Wydajnosc\.WarstwaDrobne')
        self.assertRegex(WAR, r'm < 4f \* K\) \{ g\.layer = BraxR1Wydajnosc\.WarstwaMale')
        for wyjatek in ("g.layer != 0", "GetComponent<Collider>()", "GetComponentInParent<Rigidbody>(true)", "GetComponentInParent<LODGroup>(true)"):
            self.assertIn(wyjatek, WAR)
        self.assertIn("AddComponent<BraxR1Wydajnosc>()", WAR)

    def test_krok_po_obrazie_przed_utrwaleniem_siatek(self):
        i = REGION.index("BraxR1Obraz.Zastosuj(root)")
        j = REGION.index("BraxR1WarstwyDrobne.Zastosuj(root)")
        k = REGION.index("PersistMeshes(root)")
        self.assertTrue(i < j < k)

    def test_sala_silowni_nie_rysuje_miasta_za_scianami(self):
        self.assertIn("AddComponent<BraxClaudeZasiegWnetrza>()", WAR)
        self.assertIn("ZasiegWSali = 60f", WAR)
        self.assertIn("sw.bezCieni.Clone()", WAR)                      # pudło sali z BraxGymBuild, nie nowe liczby


class TeksturyWidoczne(unittest.TestCase):
    def test_siatki_z_kodu_maja_gestosc_uv_dla_strumieniowanych_tekstur(self):
        # Unity (Mipmap Streaming, „Custom meshes”): siatka z kodu bez Mesh.RecalculateUVDistributionMetrics = zły poziom mipmap
        i = ZAPIS.index("RecalculateUVDistributionMetrics()")
        self.assertLess(i, ZAPIS.index("AssetDatabase.CreateAsset(obiekt, p)"))


class WczytywanieJakMistrzowie(unittest.TestCase):
    def test_straznik_pamieci_i_liczby(self):
        self.assertIn("CiezkiMb = 400, BudzetLicznik = 1, BudzetMianownik = 3", OBSZ)
        self.assertIn("Mathf.Clamp(SystemInfo.systemMemorySize * BudzetLicznik / BudzetMianownik, 1200, 3600)", OBSZ)
        self.assertIn("CiezkiWczytaj = 150f, CiezkiZwolnij = 210f, ZapasZwolnienia = 60f, BliskoZawsze = 25f, NiskaPamiecSekund = 30f", OBSZ)
        self.assertIn("Wyprzedzenie = 2.5f, MaxWyprzedzenie = 160f, CoIleSprzatanie = 15f, StartPromien = 40f", OBSZ)
        self.assertIn("Application.lowMemory += NiskaPamiec", OBSZ)
        self.assertIn("Resources.UnloadUnusedAssets()", OBSZ)

    def test_najblizszy_pierwszy_i_wyprzedzenie(self):
        self.assertIn("o.granice.SqrDistance(p + naprzod)", OBSZ)
        self.assertIn("o.odleglosc < doWczytania.odleglosc", OBSZ)

    def test_jedno_wnetrze_naraz(self):
        self.assertIn("public bool wnetrze;", OBSZ)
        self.assertIn("obecny.granice.SqrDistance(p)", OBSZ)
        self.assertIn("<= doCelu + ZmianaWnetrza", OBSZ)
        self.assertIn("doCelu > 0f", OBSZ)
        self.assertIn("if (obecny.granice.Contains(p)) return true;", OBSZ)
        kandydat = OBSZ.index("o.odleglosc < zasieg")
        self.assertLess(OBSZ.index("!WstrzymajWnetrze(o, p)", kandydat),
                        OBSZ.index("doWczytania = o;", kandydat))
        self.assertIn("o.granice.Contains(p) && !doWczytania.granice.Contains(p)", OBSZ)
        self.assertIn("StartCoroutine(Zwolnij(o))", OBSZ)
        self.assertIn("ZmianaWnetrza = 5f", OBSZ)

    def test_plansza_tylko_na_starcie_i_nigdy_na_stale(self):
        self.assertIn("if (!start || startRazem == 0) return;", OBSZ)
        self.assertIn("Time.realtimeSinceStartup - startOd > 60f", OBSZ)

    def test_zasady_r1_zostaja(self):
        self.assertIn("OdStartu = 1000000f, Nigdy = 10000000f", OBSZ)
        self.assertIn("NaStale ? float.MaxValue", OBSZ)
        self.assertIn('BraxStartTest.Wylaczony("obszary")', OBSZ)

    def test_wnetrze_marketu_osobno_przed_kwadratami(self):
        i = BUILD.index('BraxClaudeObszary.Wnetrze(scene,"Market"')
        j = BUILD.index("Wydziel(scene,sectorName,w,120f,250f,Generated,.5f,100000)")
        self.assertLess(i, j)
        self.assertIn('"SUPERMARKET BRAXHORN (w markecie osiedla Bydgoszcz)"', BUILD)
        self.assertIn("Wydziel(main, BraxCityZoneRegistry.InteriorSceneName(nazwa), wezly, wczytaj, zwolnij, folder, 0f, 0, true)", PODZIAL)
        self.assertIn("wnetrze = wnetrze, kosztMb = kosztMb", PODZIAL)

    def test_scena_wnetrza_trafia_do_paczki_i_rejestru(self):
        # nazwa zaczyna się jak kwadraty (BraxhornCity_K*), więc listy scen paczki biorą ją bez zmian
        self.assertIn('InteriorPrefix = "BraxhornCity_KW_"', REJESTR)
        self.assertIn('"miasto/scenes/wnetrza/"', REJESTR)
        self.assertIn('Directory.GetFiles(Generated,"BraxhornCity_K*.unity")', BUILD)
        self.assertNotRegex("BraxhornCity_KW_Market", r"^BraxhornCity_K_x(-?\d+)_z(-?\d+)$")


if __name__ == "__main__":
    unittest.main()
