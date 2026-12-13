"""Android R1. Profile importu modeli, skanów i grafik oraz wspólne ustawienia telefonu."""
import re
import unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[2]
GRAPHICS=(ROOT/"unity-city/Assets/Claude/BraxGrafika.cs").read_text(encoding="utf-8")
BUILD=(ROOT/"unity-city/Assets/Editor/BraxGymBuild.cs").read_text(encoding="utf-8")
ZONES=(ROOT/"unity-city/Assets/Claude/BraxObszary.cs").read_text(encoding="utf-8")
MANIFEST=(ROOT/"unity-city/Packages/manifest.json").read_text(encoding="utf-8")

def strip_comments(src):
    return re.sub(r'//[^\n]*|/\*[\s\S]*?\*/', '', src)

class CityR1MobileTextureBudget(unittest.TestCase):
    def test_android_r1_przywraca_minimum_2k_takze_po_wznowieniu(self):
        code=strip_comments(BUILD).split("static void CapFacadeTextures(",1)[1].split("static void SizeReport(",1)[0]
        self.assertIn('target == BuildTarget.Android && BraxRejonBuildu.Rejon == "miasto"',code)
        self.assertRegex(code,r'int\s+maxClosePixels\s*=\s*r1\s*\?\s*2048\s*:\s*1024;')
        self.assertIn('if(!r1 && (lower.Contains("sand")',code)
        self.assertIn("if (Math.Max(w,h) > 2048) limit = 4096;",code)
        self.assertIn("imp.maxTextureSize = limit;",code)
        self.assertIn("ps.maxTextureSize=limit",code)
        self.assertIn("if(!r1 && ps.compressionQuality>50)",code)

    def test_obrazy_glb_i_kopie_chronione_do_pakowania(self):
        code=strip_comments(BUILD)
        for etap in ('import','pakowanie'):
            self.assertIn('target == BuildTarget.Android) ModeleAndroidR1("'+etap+'")',code)
        self.assertLess(code.index('CapFacadeTextures(target)'),code.index('ModeleAndroidR1("pakowanie")'))
        self.assertLess(code.index('ModeleAndroidR1("pakowanie")'),code.index('result=BuildAndroidSeparately('))
        self.assertRegex(code,r'if \(r1 && \(BraxCityMaterials.KopiaModeluR1\(path\) \|\| BraxMiastoAssetyTekstury.ZrodloModelu\(path\)\)\)\s*\{\s*kept\+\+;\s*continue;')
        self.assertIn('if (rozmiar < 2048) ponizej2K++',code)
        self.assertIn('ponizej_2K_z_kopiami=',code)

    def test_grafiki_2k_i_mural_4k(self):
        bill=strip_comments((ROOT/"unity-city/Assets/Editor/Claude/BraxGrafikiImport.cs").read_text(encoding="utf-8"))
        self.assertIn('bool zBliska = ekran || plik == "02" || BraxMiastoAssetyTekstury.AndroidR1;',bill)
        self.assertRegex(bill,r'plik\s*==\s*"19"\s*\?\s*4096')
        self.assertRegex(bill,r'zBliska\s*\?\s*2048\s*:\s*1024')

    def test_android_player_not_packed_with_lz4(self):
        code=strip_comments(BUILD)
        self.assertNotIn("CompressWithLz4",code,"LZ4 pogarsza kompresję APK (55 % → 76 %); zdjęte 9.11")
        self.assertNotIn("CompressWithLz4HC",code)

    def test_mobile_texture_memory_jak_miasto_mistrzow(self):
        # 10.12 21:26, 21:39 (właściciel: „całe rysowanie … taką jak jest z Miasta Mistrzów … nic nie robisz po swojemu”,
        # „ustawienia … miałem je kopiować do R1 i miało wszystko tak samo działać”): BraxGrafika.cs wzięty 1:1 z Miasta
        # Mistrzów (988aff0) — na telefonie limit mip ≥ 1 w każdym trybie, bez własnego strumieniowania mipmap R1 (9.11–10.12).
        code=strip_comments(GRAPHICS)
        m=re.search(r'static\s+void\s+Mip\s*\(\s*int\s+n\s*\)\s*\{([^}]*)\}',code)
        self.assertIsNotNone(m)
        self.assertIn("if (Application.isMobilePlatform) n = Mathf.Max(n, 1);",m.group(1))
        self.assertNotIn("streamingMipmapsActive",code)
        self.assertNotIn("streamingMipmapsMemoryBudget",code)

    def test_no_unused_addressables_package(self):
        self.assertNotIn("com.unity.addressables",MANIFEST,"pakiet bez użycia w C# — wydłuża import i zmienia klucz pamięci Library")

    def test_loader_never_retains_lock_on_failed_scene_request(self):
        self.assertIn("try { op = SceneManager.LoadSceneAsync(o.scena, LoadSceneMode.Additive); }", ZONES)
        self.assertIn("if (op == null)", ZONES)
        self.assertIn("o.bladLadowania = true;", ZONES)
        self.assertIn("finally\n        {\n            Laduje = Mathf.Max(0, Laduje - 1);", ZONES)
        self.assertIn("!o.bladLadowania", ZONES)
        self.assertIn("if (zamrozony && player && player.body) player.body.enabled = true;", ZONES)

if __name__=="__main__":
    unittest.main()
