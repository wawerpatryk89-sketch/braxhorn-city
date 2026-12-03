"""OBÓZ — 1.12.2026, właściciel 00:28: gruszki „nie wyglądają jak gruszki … musi być premium”, „trawa musi być długa,
rosnąć trawa, błoto musi być, dużo rzeczy musi być”, byk na rondzie. Testy statyczne bez Unity.

Pilnują: gruszki refleksowe (guma sufit–podłoga, kotwica), szybkościowa pod okrągłą deską, gruszki do uników na linach
przy stanowisku (nie w środku świata), rekwizyty przy każdym stanowisku i za placem, błoto w terenie przy nowych
częściach, dzika (dłuższa, gęstsza) trawa w strefach WildGrass, podgląd liczy teren tymi samymi liczbami co gra.
"""
import importlib.util
import json
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
NOWE = ROOT / "unity-tools/oboz/nowe"
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"


def zrodlo(p):
    return Path(p).read_text("utf8")


def funkcja(src, nazwa):
    a = src.index("def " + nazwa + "(")
    b = src.find("\ndef ", a + 4)
    return src[a:b if b > 0 else len(src)]


def podglad_teren():
    spec = importlib.util.spec_from_file_location("podglad_teren", NOWE / "podglad_teren.py")
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    return m


class SprzetPremium(unittest.TestCase):
    src = zrodlo(NOWE / "oboz_nowe.py")

    def test_gruszki_prawdziwe(self):
        g = funkcja(self.src, "gruszki")
        self.assertEqual(g.count("gruszka_podwojna("), 1, "jedna pętla po dwóch gruszkach refleksowych")
        self.assertIn("(-1.0, \"skora_czerwona\"", g); self.assertIn("(1.0, \"skora_czarna\"", g)
        self.assertIn("gruszka_szybka(", g)
        self.assertNotIn("stozek(", g, "bez walca ze stożkiem udającego gruszkę")
        d = funkcja(self.src, "gruszka_podwojna")
        self.assertIn('"guma"', d); self.assertIn("KOTWICA", d); self.assertIn("skorzana(", d)
        self.assertEqual(d.count("linka("), 2, "guma do sufitu i do podłogi")
        sz = funkcja(self.src, "gruszka_szybka")
        self.assertIn("DESKA_ODBICIOWA", sz); self.assertIn("KROPLA", sz)

    def test_gruszki_do_unikow_przy_stanowisku(self):
        w = funkcja(self.src, "wahadlo_unikow")
        self.assertIn("gruszka_unikow(s, grupa, c[0], c[2] + z", w)
        punkty = json.loads(zrodlo(NOWE / "gen/punkty_gra.json"))
        gruszki = [p for p in punkty["ruchome"] if p["id"].startswith("wahadlo_")]
        self.assertEqual(len(gruszki), 3)
        self.assertEqual(len({p["grupa"] for p in gruszki}), 3)
        stanowisko = next(p for p in punkty["akcje"] if p["id"] == "zadania/wahadlo")
        x, _, z = stanowisko["pos"]
        self.assertEqual({(p["pos"][0], round(p["pos"][2] - z, 2)) for p in gruszki},
                         {(x, -1.6), (x, 0), (x, 1.6)})
        self.assertIn('linka(s, g, "lina", c + np.array', w)
        self.assertNotIn("stozek(", w)

    def test_rekwizyty_wszedzie(self):
        nazwy = re.findall(r'\("\w+", -?\d+, "[^"]+", "[^"]+", (\w+)\)', self.src)
        self.assertEqual(len(nazwy), 9)
        for n in nazwy:
            self.assertIn("rekwizyty(s, g, c", funkcja(self.src, n), n + ": ławka w skórze, manierka, ręcznik, wiadro")
        r = funkcja(self.src, "rekwizyty")
        self.assertIn("lawka_skorzana(", r); self.assertIn("MANIERKA", r); self.assertIn("WIADRO", r)
        self.assertIn("rekwizyty_placu(s)", funkcja(self.src, "plac_zadan"))
        self.assertEqual(len(re.findall(r'\(-?\d+, "(opony|skrzynie|beczki|worki|traktor)"\)', self.src)), 9)

    def test_nowe_materialy_z_poly_haven(self):
        p = json.loads((NOWE / "gen/paleta.json").read_text("utf8"))
        for k in ("opona", "lina", "recznik", "recznik_bordo", "stal_zeliwo", "bloto"):
            self.assertTrue(p[k]["tex"], k)
        self.assertEqual(p["bloto"]["tex"], "mud_forest")
        self.assertTrue((ROOT / "unity-city/Assets/Source/Public/Oboz/nowe/mud_forest.meta").exists())
        self.assertIn('"bloto", pts(R + 9.5', self.src, "arena leśna na błocie")


class TrawaIBloto(unittest.TestCase):
    def test_bez_dzikiej_trawy_w_srodku(self):
        # Właściciel 1.12, 18:54 (zdjęcie przy domku 3): „jakieś kępy trawy … rośnie byle gdzie” — dzika trawa 39c69f3a
        # cofnięta; trawa tylko przy płocie (decyzja 1.12, 16:49), środek ubita ziemia i błoto.
        plan = json.loads((EDITOR / "CampusLayout.json").read_text("utf8"))
        self.assertNotIn("wildGrass", plan)
        veg = zrodlo(EDITOR / "BraxObozVegetation.cs")
        self.assertNotIn("WildGrass", veg); self.assertNotIn("DzikaSkala", veg)
        self.assertNotIn("AddLawnGrass(grass)", veg, "właściciel 01.12 20:13: rozsiane kępy wyrzucone")
        self.assertIn("rozsiane_kępy=0 kępy_ronda=0", veg)
        self.assertNotIn("WildGrass", zrodlo(EDITOR / "BraxObozCampusLayout.cs"))

    def test_bloto_przy_nowych_czesciach(self):
        env = zrodlo(EDITOR / "BraxObozEnvironment.cs")
        for s in ("Mathf.Max(46.2f-px,0f,px-56.8f)", "new Vector2(-54f,5f)", "new Vector2(44f,-57.5f)", "(px<52f?4.5f:2.2f)"):
            self.assertIn(s, env)
        pt = zrodlo(NOWE / "podglad_teren.py")
        for s in ("max(46.2 - px, 0, px - 56.8)", "math.hypot(px + 54, pz - 5)", "math.hypot(px - 44, pz + 57.5)", "(4.5 if px < 52 else 2.2)"):
            self.assertIn(s, pt, "podgląd liczy błoto tak samo jak gra")

    @unittest.skipUnless(importlib.util.find_spec("numpy"), "podgląd wymaga numpy (szybkie CI go nie ma)")
    def test_podglad_terenu(self):
        m = podglad_teren()
        self.assertGreater(m.maska(45.6, -12)[2], .5, "błoto przy tablicach placu")
        self.assertGreater(m.maska(-54 + 15.5, 5)[2], .5, "błoto wokół areny leśnej")
        self.assertLess(m.maska(64, -12)[2], .3, "za rekwizytami nie ma błota, rośnie trawa")
        self.assertEqual(m.kepy(), [], "właściciel 1.12 20:13: żadnych kęp trawy — podgląd jak gra")


if __name__ == "__main__":
    unittest.main()


class Kompresja(unittest.TestCase):
    """Właściciel 1.12, 16:49: „wszystko kompresowane, wszystko, bez tracenia na jakości” + ZASADA-1 C."""

    def test_apk_bez_lz4(self):
        b = zrodlo(EDITOR / "BraxObozBuild.cs")
        self.assertIn("options = BuildOptions.None", b)
        self.assertNotIn("CompressWithLz4", b)
        self.assertNotIn("CompressWithLz4HC", b)
        self.assertIn("MobileTextureSubtarget.ASTC", b)

    def test_tekstury_nowych_czesci_astc_z_mipmapami(self):
        m = zrodlo(EDITOR / "BraxObozMaterials.cs")
        f = m[m.index("public static bool ConfigurePublicMap"):m.index("public static Material OwnerTrackPbr")]
        self.assertIn("TextureImporterFormat.ASTC_4x4 : TextureImporterFormat.ASTC_6x6", f)
        self.assertIn("importer.mipmapEnabled=true", f)
        self.assertIn("ConfigureStreaming(", f)
        n = zrodlo(EDITOR / "BraxObozNowe.cs")
        self.assertIn("BraxObozMaterials.ConfigurePublicMap(imp, rola)", n)
        self.assertIn("android.format = TextureImporterFormat.ASTC_4x4", n, "maska siatki klatki też skompresowana")
        self.assertIn("imp.isReadable = false", n)
