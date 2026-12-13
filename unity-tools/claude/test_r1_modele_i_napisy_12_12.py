"""Regresje importu R1. Pliki modeli, naklejki fasad i powierzchnie URP."""
from pathlib import Path
from unittest import TestCase
import re

E = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor"
C = E / "Claude"
R = C / "Region"
MODEL = (C / "BraxClaudeGlbTekstury.cs").read_text(encoding="utf-8")
PAKIET = (C / "BraxMiastoAssetyTekstury.cs").read_text(encoding="utf-8")
PBR = (E / "CityRebuild/Materials/BraxCityMaterials.cs").read_text(encoding="utf-8")


class Modele(TestCase):
    def test_szyldy_osobno_bez_nadpisywania_alfy_tynkiem(self):
        ozn = PBR.split("static bool GrafikaR1(", 1)[1].split("static bool SkanR1(", 1)[0]
        for tekst in ('role != "colour"', 'BraxRejonBuildu.Rejon != "miasto"', "BuildTarget.Android",
                      "Claude/Bydgoszcz/", "Claude/Zuzel/numery/", "bydgoszcz_szyldy", "bydgoszcz_market",
                      "bydgoszcz_golden_dragon", "bydgoszcz_mural_wysz5"):
            self.assertIn(tekst, ozn)
        self.assertIn("GrafikaR1(sourcePath, role) ? PrefiksNapisuR1", PBR)
        self.assertIn("if (NapisR1(importer.assetPath)) jakosc = 100", PBR)
        self.assertIn("importer.DoesSourceTextureHaveAlpha()", PBR)
        prefiks = dict(re.findall(r'const string (Prefiks\w+) = "([^"]+)"', PBR))
        self.assertFalse(prefiks["PrefiksNapisuR1"].startswith(prefiks["PrefiksR1"]))

    def test_budynki_i_sklepy_maja_ten_sam_profil_w_obu_importerach(self):
        self.assertIn("using UnityEngine;", PAKIET)
        self.assertIn('BraxRejonBuildu.Rejon != "miasto"', PAKIET)
        profile = PAKIET.split("switch (path.Substring", 1)[1].split("default:", 1)[0]
        for paczka in ("miasto_centrum", "miasto_kamienice", "miasto_wiezowce", "miasto_sklepy",
                       "bydgoszcz_market", "osiedle_wnetrza"):
            self.assertIn('case "' + paczka + '"', profile)
        for inna in ("miasto_statki", "miasto_pojazdy", "bydgoszcz_elektronika"):
            self.assertNotIn(inna, profile)
        for kod in (PAKIET, MODEL):
            self.assertRegex(kod, r'platform == "Android" && (?:BraxMiastoAssetyTekstury\.)?BliskieR1\(assetPath\)')
            self.assertLess(kod.index("ProfilAndroid(ps)"), kod.index("SetPlatformTextureSettings(ps)"))
        for ustawienie in ("ps.maxTextureSize = 2048", "TextureImporterFormat.ASTC_6x6", "ps.compressionQuality = 100"):
            self.assertIn(ustawienie, PAKIET)
        self.assertRegex(MODEL, r'bydgoszcz_elektronika/"\) && t.sRGBTexture\)[\s\S]*?ps.maxTextureSize = 1024;')

    def test_brak_jednego_kanalu_mimo_obecnosci_pozostalych(self):
        pakiety = (R / "BraxMiastoAssety.cs").read_text(encoding="utf-8")
        self.assertIn("BraxClaudeGlbTekstury.Textured(p, true)", pakiety)
        self.assertIn("Textured(glb, true)", MODEL)
        self.assertIn("AssetDatabase.GetAssetPath(m.GetTexture(slot)) == cel", MODEL)
        for slot in ("baseColorTexture", "normalTexture", "metallicRoughnessTexture", "occlusionTexture"):
            self.assertRegex(MODEL, rf'SprawdzSlot\(mat\.[^;]*{slot}, "{slot}"\)')
        for katalog in ("_tekstury/", "_tekstury_glb/"):
            self.assertIn('plik.StartsWith("' + katalog + '")', MODEL)
        self.assertIn('plik.Contains("../")', MODEL)
        self.assertIn("if (braki.Count == 0) return jakakolwiek", MODEL)
        self.assertIn("BRAX_R1_GLB_MAPY", MODEL)

    def test_uv_normalnej_dla_standard_i_urp(self):
        kod = (R / "BraxRegion.cs").read_text(encoding="utf-8")
        self.assertIn('!src.GetTexture("_BaseMap")', kod)
        self.assertIn('src.GetTexture("_MainTex")) baseMap = "_MainTex"', kod)
        for x in ("Scale", "Offset"):
            self.assertIn(f'c2.SetTexture{x}("_BumpMap", src.GetTexture{x}(baseMap))', kod)
        self.assertIn('BraxCityMaterials.Value(src, "_BumpScale", 1f)', kod)
        self.assertIn('normalna.textureType == TextureImporterType.NormalMap', kod)
