# MIASTO R1, 10.12.2026 (właściciel 21:26–21:42: „całe rysowanie, całą mechanikę robisz taką jak jest z Miasta Mistrzów…
# nic nie robisz po swojemu”, „tam bryła uproszczona stoi z daleka, a nie że nie ma nic jak u ciebie”).
# Ustawienia obrazu R1 = ustawienia Miasta Mistrzów (gałąź gpt/miasto-mistrzow-kasyno-t11-20261105 @ 988aff0):
# zasięg kamery (ten sam komponent, 18 km), dociąganie tekstur 768 MB / 2 poziomy / wszystkie kamery, lodBias 2,
# wygładzanie 4×, format tekstur ASTC, limit mip ≥ 1 na telefonie.
import pathlib, unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
BUILD = (ROOT / "unity-city/Assets/Editor/BraxGymBuild.cs").read_text(encoding="utf-8")
OBRAZ = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxR1Obraz.cs").read_text(encoding="utf-8")
GRAF = (ROOT / "unity-city/Assets/Claude/BraxGrafika.cs").read_text(encoding="utf-8")
ZASIEG = ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsZasiegWidzenia.cs"
WORKFLOW = (ROOT / ".github/workflows/claude-region-build.yml").read_text(encoding="utf-8")


class R1RysowanieJakMistrzowie(unittest.TestCase):
    def test_zasieg_kamery_ten_sam_komponent(self):
        self.assertTrue(ZASIEG.exists())
        self.assertTrue(ZASIEG.with_name(ZASIEG.name + ".meta").exists())
        kod = ZASIEG.read_text(encoding="utf-8")
        self.assertIn("public float zasieg = 18000f;", kod)
        self.assertIn("if(fullCity&&!osiedle)camera.gameObject.AddComponent<BraxChampionsZasiegWidzenia>();", BUILD)

    def test_dociaganie_tekstur_i_szczegoly_na_kazdym_poziomie(self):
        for linia in ("QualitySettings.streamingMipmapsActive = true;", "QualitySettings.lodBias = 2f;",
                      "QualitySettings.streamingMipmapsMemoryBudget = 768;",
                      "QualitySettings.streamingMipmapsMaxLevelReduction = 2;",
                      "QualitySettings.streamingMipmapsAddAllCameras = true;"):
            self.assertIn(linia, OBRAZ)
        self.assertIn("QualitySettings.antiAliasing = 4;", OBRAZ)
        petla = OBRAZ.split("for (int q = 0; q < QualitySettings.names.Length; q++)")[1].split("QualitySettings.SetQualityLevel(poziomBylo, false);")[0]
        self.assertIn("streamingMipmapsMemoryBudget = 768", petla)

    def test_tryby_grafiki_bez_wlasnego_dociagania_r1(self):
        self.assertNotIn("streamingMipmapsMemoryBudget", GRAF)
        self.assertIn("if (Application.isMobilePlatform) n = Mathf.Max(n, 1);", GRAF)

    def test_format_tekstur_astc(self):
        self.assertIn("EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;", BUILD)
        self.assertNotIn("androidBuildSubtarget=MobileTextureSubtarget.ETC2", BUILD)
        self.assertIn("customParameters: -setDefaultPlatformTextureFormat astc", WORKFLOW)


if __name__ == "__main__":
    unittest.main()
