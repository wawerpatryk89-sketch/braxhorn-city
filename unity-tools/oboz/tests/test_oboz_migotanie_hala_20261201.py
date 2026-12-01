"""Obóz 01.12 wieczór — właściciel po filmach z APK 5e822b1: „wszystko migota, źle się rysuje, zamula gra”,
„kępy trawy … wypierdol”, „arena ma być poprawiona”. Testy źródeł: bez Unity, bez APK."""
import importlib.util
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
        self.assertIn("new Vector3(p.x + 5.74f * K, 0f, p.z)", n)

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
                  "ring/logo", "turniej/wejscie", "turniej/drabinka/r0m0", "turniej/drabinka/r1m0", "turniej/drabinka/status"):
            self.assertIn(k, napisy)
            self.assertEqual(napisy[k]["czesc"], "arena2")
        self.assertEqual(napisy["ring/logo"]["pochyl"], 90)
        pal = json.loads(czytaj(NOWE / "gen/paleta.json"))
        self.assertGreater(pal["lampa_klosz"]["emisja"], 0)
        self.assertTrue(pal["lampa_klosz"]["tex"])

    def test_gra_stawia_same_napisy_bez_stanowisk(self):
        n = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn("if (a.tylko) { SamNapis(parent, a, p, font); continue; }", n)
        self.assertIn('m.EnableKeyword("_EMISSION")', n)
        self.assertIn('"lampa_klosz", "dywan_bordo"', n)


class PoprawkiWlasciciela2051(unittest.TestCase):
    """Właściciel 1.12, 20:51: drabinka — jak działa; arena „tak samo wygląda”, krzesła odwrotnie, schodki po co,
    białe kwadraty, szyld przy przystanku za niski, „sprawdzasz wszystko po milimetrze”."""

    def test_bez_bialych_kwadratow(self):
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn('"plotno_ringu_granat", c + UP * (podest - .05)', g)
        self.assertNotIn('bx_dol(s, g + "/podest", "plotno_ringu", c', g)
        self.assertNotIn('bx_dol(s, g, "plotno_ringu", c + np.array([-.8, .19, 0])', g)
        self.assertNotIn('graniastoslup(s, g, "piasek_areny", [(c[0] - 2.2', g)
        pal = json.loads(czytaj(NOWE / "gen/paleta.json"))
        for k in ("plotno_ringu_granat", "mata_bordo"):
            self.assertLess(max(pal[k]["kol"]), 110, k)

    def test_krzesla_sedziow_przodem_do_ringu(self):
        self.assertIn('krzeslo(s, g + "/sedziowie", c + np.array([e, .15, -5.95]), 180)', czytaj(NOWE / "oboz_nowe.py"))

    def test_schody_ringowe_funkcjonalne(self):
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn("def schody_ringu(s, g, c, d, o, f, podest, szer=.9, n=5, bieg=.3):", g)
        self.assertNotIn('bx_dol(s, g + "/schody", "deski_podest", p, (.3, hh, 1.0))', g)
        a = czytaj(EDITOR / "BraxObozActors.cs")
        self.assertIn('new Vector2(5f, 5f) * K, ArenaTurniejowa == "ARENA 2 · HALA"', a)   # obszar akcji: schody i fartuch
        self.assertIn("turniej.transform.right * (1.7f * K)", a)                           # Nyxa obok schodów
        w = czytaj(OBOZ / "BraxObozWalka.cs")
        self.assertIn('if (miejsce.nazwa == "ARENA 2 · HALA")', w)                        # po walce na chodnik, nie w liny

    def test_drabinka_wypelnia_gra(self):
        d = czytaj(OBOZ / "BraxObozDrabinka.cs")
        self.assertIn("BraxObozPlan.Zmiana += Odswiez", d)
        self.assertIn("BraxObozPlan.WynikTurnieju", d)
        self.assertTrue((OBOZ / "BraxObozDrabinka.cs.meta").is_file())
        p = czytaj(OBOZ / "BraxObozPlan.cs")
        self.assertIn("D.wynikTurnieju = wygrana ? 1 : 2;", p)
        n = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn("try { Drabinka(root); }", n)
        self.assertIn('var go = new GameObject("Napis · " + a.id);', n)

    def test_szyldy_nad_glowa(self):
        c = czytaj(EDITOR / "BraxObozCampus.cs")
        self.assertIn("internal const float SignCentreY=2.75f;", c)
        self.assertIn('Sign(t,"BRAXHORN · PRZYJAZDY",new Vector3(26,SignCentreY,-84),5);', c)
        self.assertIn("Sign(t,label,new Vector3(0,SignCentreY,depth*.5f),signWidth);", c)
        self.assertIn("TABLICA_Y = 2.85", czytaj(NOWE / "oboz_nowe.py"))

    @unittest.skipUnless(importlib.util.find_spec("numpy") and importlib.util.find_spec("shapely"),
                         "audyt wymaga numpy i shapely")
    def test_audyt_po_milimetrze(self):
        import sys
        sys.path.insert(0, str(NOWE))
        import audyt_geometrii
        w = audyt_geometrii.audyt(["arena2", "zadania", "arena3", "byk"])
        for nazwa, r in w.items():
            self.assertEqual(r["migotanie"], {}, nazwa)
            self.assertEqual(r["napisy_bez_powierzchni"], [], nazwa)


if __name__ == "__main__":
    unittest.main()
