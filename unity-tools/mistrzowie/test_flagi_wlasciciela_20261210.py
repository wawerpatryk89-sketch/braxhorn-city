"""MIASTO MISTRZÓW - the owner's own flags (10.12.2026 02:54 - 03:06, made by GPT for him: "GPT robi mi flagi, żebyś miał flagi
fajne"; "tych flag to porób w jednym miejscu ... po parę sztuk ... podubluj"; "Tu masz flagę miasta mistrzów, możesz powiesić
w paru miejscach"; "Kasyno T11 to może być te przy tym wieżowcu"). Reads files only; never starts Unity or a build."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
PACK = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-flagi-20261210"
NAMES = ("braxhorn_auto_czerwona", "braxhorn_auto_zlota", "puls_club", "champion_arena_czarna", "champion_arena_czerwona",
         "kasyno_t11", "port_i_marina", "tor_quadow", "kasyno_wawer", "braxhorn_miasto_mistrzow", "miasto_mistrzow",
         "champion_arena_atlas", "braxhorn_city", "market_braxhorn", "plaza_braxhorn", "braxhorn_tower_sky_kasyno")
# 03:16 of his two collages R1's flags are never cut or packed
R1 = ("bdg", "komis", "silownia", "bydgoszcz")


def czytaj(n):
    return (ED / n).read_text(encoding="utf-8")


class FlagiWlasciciela(unittest.TestCase):
    def test_paczka_zaszyfrowana(self):
        man = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        for n in NAMES:
            self.assertIn("flagi/" + n + ".png", man["files"], n)
        self.assertTrue(any(f.startswith("zrodlo/") for f in man["files"]))
        for f in man["files"]:
            if f.startswith("flagi/"):
                self.assertFalse(any(r in f for r in R1), f)
        for part in man["parts"]:
            self.assertNotEqual((PACK / part["name"]).read_bytes()[:4], b"\x89PNG")
        # his pictures never in the clear in the public repository
        self.assertFalse(list(PACK.glob("*.png")))
        self.assertIn("unity-city/Assets/Source/Mistrzowie/FlagiWlasciciel/", (ROOT / ".gitignore").read_text())
        inst = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-flagi-20261210", "FlagiWlasciciel",', inst)
        self.assertIn('if "zrodlo" in f.relative_to(pk).parts: continue', inst)

    def test_nazwy_w_kodzie(self):
        f = czytaj("BraxChampionsFlagi.cs")
        self.assertIn('public const string Wlasne="Assets/Source/Mistrzowie/FlagiWlasciciel/flagi/";', f)
        for n in NAMES:
            self.assertIn('"' + n + '"', f, n)
        tool = (ROOT / "unity-tools/mistrzowie/flagi/flagi_wlasciciela.py").read_text(encoding="utf-8")
        self.assertIn('PACK = "braxhorn-mistrzowie-flagi-20261210"', tool)
        imp = czytaj("BraxChampionsFlagiTextureImport.cs")
        self.assertIn("public const string Wlasne = BraxChampionsFlagi.Wlasne;", imp)

    def test_kazde_miejsce(self):
        self.assertIn("BraxChampionsFlagi.AutoZlota, BraxChampionsFlagi.AutoCzerwona, BraxChampionsFlagi.Miasto", czytaj("BraxChampionsSalonAuto.cs"))
        self.assertIn("foreach (float fz in new[] { 281f, 286f, 291f, 296f, 301f })", czytaj("BraxChampionsSalonAuto.cs"))
        self.assertIn("foreach (float dx in new[] { -27f, -24f, 24f, 27f })", czytaj("BraxChampionsPuls.cs"))
        self.assertIn("BraxChampionsFlagi.PulsClub, BraxChampionsFlagi.PulsBaner", czytaj("BraxChampionsPuls.cs"))
        self.assertIn("BraxChampionsFlagi.TorQuadow, BraxChampionsFlagi.Miasto, BraxChampionsFlagi.TorQuadow", czytaj("BraxChampionsTorKladow.cs"))
        t11 = czytaj("BraxChampionsCasinoT11.cs")
        self.assertIn('BraxChampionsFoundation.Optional("kasyno T11: flagi przed wejściem",Flagi);', t11)
        for n in ("KasynoWawer", "KasynoT11", "MiastoBaner", "Miasto"):
            self.assertIn("BraxChampionsFlagi." + n, t11)
        port = czytaj("BraxChampionsHarbour.cs")
        self.assertIn("BraxChampionsFlagi.PortMarina", port)
        self.assertIn("BraxChampionsFlagi.MiastoBaner", port)
        g1 = czytaj("BraxChampionsG1.cs")
        self.assertIn("string obraz=G1Obrazy[flagN++%G1Obrazy.Length];", g1)
        for n in ("Miasto", "Market", "BraxhornCity", "MiastoBaner"):
            self.assertIn("BraxChampionsFlagi." + n + ",", g1)
        wie = czytaj("BraxChampionsWiezowce.cs")
        self.assertIn('if(t.id=="T09")', wie)
        self.assertIn("BraxChampionsFlagi.SkyKasyno", wie)
        self.assertIn("3.2f,1f,.065f,false);", wie)                  # made at the origin in nominal metres: unit 1, no test
        plaza = czytaj("BraxChampionsBeachFurnishings.cs")
        self.assertIn('BraxChampionsFoundation.Optional("plaża: flagi PLAŻA BRAXHORN",()=>', plaza)
        self.assertIn("BraxChampionsFlagi.Plaza", plaza)
        arena = czytaj("BraxChampionsArenaFront.cs")
        self.assertIn("BraxChampionsFlagi.Wlasna(BraxChampionsFlagi.ArenaAtlas)", arena)
        self.assertIn("float bw=BannerW,bh=BannerH;", arena)

    def test_bez_wyjatkow_i_dwustronne(self):
        f = czytaj("BraxChampionsFlagi.cs")
        # a free mast never throws into its building's step, never rises through anything solid
        self.assertIn("catch(Exception e){Missing++;BraxBuildQuality.Warn(\"DO POPRAWKI FLAGA \"+label", f)
        self.assertIn("Physics.CheckCapsule(w0,w1", f)
        # his writing reads right from both sides of a city flag; the arena's atlas keeps the old behaviour
        self.assertIn('m.SetFloat("_TwoSidedPrint",1f);', f)
        sh = czytaj("BraxChampionsFlag.shader")
        self.assertIn('_TwoSidedPrint ("Print read the right way from both faces (0 = the back mirrors it)", Float) = 0', sh)
        self.assertIn("if (_TwoSidedPrint > .5 && facing <= 0) uv.x = _MainTex_ST.x + 2.0 * _MainTex_ST.z - uv.x;", sh)


if __name__ == "__main__":
    unittest.main()
