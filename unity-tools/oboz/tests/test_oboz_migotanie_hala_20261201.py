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
        # 1.12 wieczór: tablice stanowisk są premium (szyld_premium) — płyta 8 cm w ramie MIĘDZY słupami
        # (słupy na ±(szer/2 + 9 cm), więc nie wchodzą w litery), napis = osobna akcja „tylko” na przedniej ścianie
        # płyty (d·0,04 = połowa grubości), stanowisko treningu = akcja „stanowisko” na środku maty.
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn("gora = y_dol + wys; sl = szer / 2 + .09", g)
        self.assertIn('bx(s, g, "drewno_orzech", srodek, (szer, wys, .08), yaw_b)', g)
        self.assertIn("napis(id_ or g, c + UP * ((v_dol + v_gora) / 2) + d * .04, tekst", g)
        self.assertIn('"stanowisko": True', g)
        n = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn("if (a.tylko) { SamNapis(parent, a, p, font); continue; }", n)
        self.assertIn("sx.label = a.napis; sx.footprint = new Vector2(10f, 8f) * K; sx.placZadan = true;", n)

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
        for k in ("turniej/baner", "turniej/podium1", "turniej/podium2", "turniej/podium3", "turniej/drabinka/naglowek",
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
        self.assertIn("D.wynikTurnieju = r;", p)
        self.assertIn("intr=t.Miejsce(t.zawodnik,P.Walki);", "".join(p.split()))
        self.assertIn("t.Porownaj(b,a,BraxLigaTabela.Proba.Walki)",d)
        n = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn("try { Drabinka(root); }", n)
        self.assertIn('var go = new GameObject("Napis · " + a.id);', n)

    def test_szyldy_nad_glowa(self):
        # 21:22: tablice premium (część „szyldy”) zamiast drewnianych z BraxObozCampus.Sign()
        c = czytaj(EDITOR / "BraxObozCampus.cs")
        self.assertNotIn('Sign(t,"BRAXHORN · PRZYJAZDY"', c)
        self.assertNotIn("Sign(t,label,new Vector3(0,SignCentreY,depth*.5f),signWidth);", c)
        self.assertNotIn('Sign(root,"BRAXHORN · 100 M"', czytaj(EDITOR / "BraxObozTrackGeometry.cs"))
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn('szyld_premium(s, "szyldy/przyjazdy", np.array([26., 0, -84.]), S, 4.6, 1.2, 2.45, "PRZYJAZDY"', g)
        self.assertIn('"szyldy"', czytaj(EDITOR / "BraxObozNowe.cs"))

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
