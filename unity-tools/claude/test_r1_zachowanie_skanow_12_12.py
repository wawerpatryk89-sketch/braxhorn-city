"""Kontrola ścieżki R1 po zapisie i wznowieniu świata, przed zapakowaniem APK."""
from pathlib import Path
from unittest import TestCase

E = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor"
BUILD = (E / "BraxGymBuild.cs").read_text(encoding="utf-8")
CAP = BUILD.split("static void CapFacadeTextures(", 1)[1].split("static void SizeReport(", 1)[0]
SKANY = (E / "CityRebuild/Materials/BraxCityMaterials.cs").read_text(encoding="utf-8")


class ZachowanieSkanow(TestCase):
    def test_limit_1k_nie_dotyczy_skanow_obu_bibliotek(self):
        for katalog in ("Claude/PolyHaven", "CityRebuild"):
            self.assertIn('"Assets/Source/' + katalog + '/textures/"', SKANY)
        self.assertIn("SkanR1(sourcePath, role) ? PrefiksR1", SKANY)
        self.assertIn('TextureFolder + "/" + PrefiksR1', SKANY)
        blok = CAP.split("BraxCityMaterials.BliskaKopiaR1(path)", 1)[1].split('if(lower.Contains("sand")', 1)[0]
        self.assertNotIn("maxClosePixels", blok)
        self.assertRegex(blok, r"UstawSkanR1\(skan,kolor\)[\s\S]*?SaveAndReimport\(\)[\s\S]*continue;\s*}\s*$")
        self.assertLess(CAP.index("BraxCityMaterials.BliskaKopiaR1(path)"), CAP.index("ps.maxTextureSize=maxClosePixels"))

    def test_sprawdzamy_ustawienia_po_reimporcie_rowniez_przy_wznowieniu(self):
        self.assertLess(BUILD.index("overrideMaxTextureSize=0"), BUILD.index("CapFacadeTextures(target)"))
        self.assertLess(BUILD.index("CapFacadeTextures(target)"), BUILD.index("result=BuildAndroidSeparately("))
        kontrola = CAP.split("AssetDatabase.StopAssetEditing()", 1)[1]
        for dowod in ("GetSourceTextureWidthAndHeight", 'GetPlatformTextureSettings("Android")',
                      "android.maxTextureSize!=2048", "android.compressionQuality!=100",
                      "TextureImporterFormat.ASTC_6x6", "skan.sRGBTexture!=para.Value", "BRAX_R1_PBR_IMPORT"):
            self.assertIn(dowod, kontrola)
        self.assertNotIn("SaveAndReimport", kontrola)
