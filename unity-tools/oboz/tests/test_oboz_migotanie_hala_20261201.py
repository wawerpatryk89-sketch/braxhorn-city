"""Obóz 01.12 wieczór — właściciel po filmach z APK 5e822b1: „wszystko migota, źle się rysuje, zamula gra”,
„kępy trawy … wypierdol”, „arena ma być poprawiona”. Testy źródeł: bez Unity, bez APK."""
import json
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[3]
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"
OBOZ = ROOT / "unity-city/Assets/Oboz"
NOWE = ROOT / "unity-tools/oboz/nowe"


def czytaj(p):
    return Path(p).read_text("utf-8")


class Migotanie(unittest.TestCase):
    def test_farba_bieznii_5_mm_nad_tartanem(self):
        t = czytaj(EDITOR / "BraxObozTrackGeometry.cs")
        self.assertIn("internal const float TrackPaintOffset=.005f;", t)
        self.assertIn("SprintPaintY=TrackSurfaceY+.003f,SprintPaintThickness=.004f", t)
        self.assertNotIn("new Vector3(lineWidth,.001f,length)", t)

    def test_napisy_obozu_z_przesunieciem_glebi(self):
        sh = czytaj(OBOZ / "ObozNapis.shader")
        self.assertIn('Shader "Braxhorn/ObozNapis"', sh)
        self.assertIn("Offset -1, -8", sh)
        self.assertTrue((OBOZ / "ObozNapis.shader.meta").is_file())
        self.assertIn('Shader.Find("Braxhorn/ObozNapis")', czytaj(EDITOR / "BraxObozMaterials.cs"))

    def test_tablica_przed_slupami_i_napis_na_desce(self):
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn("przod = t + np.array([-.07 - .07, 0, 0])", g)
        n = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn("Dopasuj(tm, 1.74f * K, .74f * K);", n)
        self.assertIn("p + new Vector3(5.74f * K, -1.75f * K, 0)", n)

    def test_grafika_obozu_po_braxgrafika(self):
        g = czytaj(OBOZ / "BraxObozGrafika.cs")
        self.assertIn("[DefaultExecutionOrder(10000)]", g)
        self.assertIn("SkinWeights.Unlimited", g)
        self.assertIn("bliskoOtwarte = .3f", g)
        self.assertIn("ShadowQuality.All", g)
        self.assertIn("camera.AddComponent<BraxObozGrafika>();", czytaj(EDITOR / "BraxObozActors.cs"))
        self.assertIn("sun.shadowBias=.08f;sun.shadowNormalBias=.6f;", czytaj(EDITOR / "BraxObozAtmosphere.cs"))
        self.assertIn("QualitySettings.antiAliasing = 2;", czytaj(EDITOR / "BraxObozBuild.cs"))
        # wspólny BraxGrafika (miasto, osiedle) bez zmian w tym rejonie
        self.assertNotIn("Oboz", czytaj(ROOT / "unity-city/Assets/Claude/BraxGrafika.cs"))

    def test_scena_przebudowana_po_zmianie_siatek_nowych_czesci(self):
        self.assertIn('"../unity-tools/oboz/nowe/gen"', czytaj(EDITOR / "BraxObozBuild.cs"))


class HalaTurniejowa(unittest.TestCase):
    def test_wyposazenie_turnieju(self):
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn('turniej_hala(s, g + "/turniej", c + UP * .15)', g)
        akcje = json.loads(czytaj(NOWE / "gen/punkty_gra.json"))["akcje"]
        napisy = {a["id"]: a for a in akcje if a.get("tylko")}
        for k in ("turniej/baner", "turniej/podium1", "turniej/podium2", "turniej/podium3", "turniej/drabinka",
                  "turniej/logo", "turniej/wejscie"):
            self.assertIn(k, napisy)
            self.assertEqual(napisy[k]["czesc"], "arena2")
        self.assertEqual(napisy["turniej/logo"]["pochyl"], 90)
        pal = json.loads(czytaj(NOWE / "gen/paleta.json"))
        self.assertGreater(pal["lampa_klosz"]["emisja"], 0)
        self.assertTrue(pal["lampa_klosz"]["tex"])

    def test_gra_stawia_same_napisy_bez_stanowisk(self):
        n = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn("if (a.tylko) { SamNapis(parent, a, p, font); continue; }", n)
        self.assertIn('m.EnableKeyword("_EMISSION")', n)
        self.assertIn('"lampa_klosz", "dywan_bordo"', n)


if __name__ == "__main__":
    unittest.main()
