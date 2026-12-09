"""Ustawki - druga miejscówka: stara żwirownia w lesie toru kładów. Właściciel 8.12.2026 22:23-22:45: tajne ustawki, bez kibiców,
"Ma to być realistycznie", "Nie przesadzać"; 9.12 04:24: "Takiej jakości wymagam wszędzie"; 05:47 pod mostem zostaje ("chyba
może być to pod mostem") - następna żwirownia.

Sprawdzane: dół w lesie na północ od drogi do bunkra i na zachód od padoku, wpięty w grunt toru (Teren zostawia jego komórki,
Grunt ma jego wgłębienie, daleki ląd schodzi pod dno, las go omija - reszta lasu drzewo w drzewo), tekstury tylko Poly Haven
przypięte w CI, rekwizyty Poly Haven przypięte, ściany rzucają cień, jedna kolizja, bez lampy (w lesie nie ma prądu), podgląd
z tego samego kodu. Nic nie było uruchomione w Unity ani na telefonie."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
ZW = (ED / "BraxChampionsZwirownia.cs").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
LAS = (ED / "BraxChampionsLasKladow.cs").read_text(encoding="utf-8")
BUNKIER = (ED / "BraxChampionsBunkier.cs").read_text(encoding="utf-8")
HORYZONT = (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8")
PREP = (TOOLS / "prepare_assets.py").read_text(encoding="utf-8")
MOD = (TOOLS / "prepare_arena_lobby_models.py").read_text(encoding="utf-8")
PB = TOOLS / "podglad_budynek"


def c(name, src=ZW):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


def wezly():
    blok = ZW[ZW.index("public static readonly Vector2[] Wezly"):]
    blok = blok[:blok.index("};")]
    return [(float(a), float(b)) for a, b in re.findall(r"new Vector2\((-?[0-9.]+)f, (-?[0-9.]+)f\)", blok)]


class Miejsce(unittest.TestCase):
    def test_w_lesie_miedzy_droga_do_bunkra_a_plotem(self):
        sx, sz, px, pz = c("SX"), c("SZ"), c("PolX"), c("PolZ")
        self.assertEqual((sx, sz), (-222.0, 996.0))
        # the bunker's road along z 958 (7 m, its trees kept 4 m off) south, the fence (z 1050 - 26) north: the floor and
        # its walls (up to ~16 m past the middle here) with forest both sides
        self.assertIn("p.Add(new Vector2(x, 958f));", BUNKIER)
        self.assertGreater(sz - pz - 6.5 - 958 - 3.5 - 4, 10)
        self.assertGreater(1050 - 26 - (sz + pz + 6.5), 8)
        # west of the paddock (x -160), clear of its 12 m: the floor's east edge 47 m in
        self.assertGreater(-160 - (sx + px), 40)
        self.assertEqual(c("PX0", TOR), -160.0)

    def test_droga_z_padoku_zjazd_do_dna(self):
        w = wezly()
        self.assertEqual(len(w), 5)
        self.assertEqual(w[-1][0], c("PX0", TOR) - .5)                      # at the paddock's open west edge
        self.assertTrue(c("PZ0", TOR) < w[-1][1] < c("PZ1", TOR))
        self.assertTrue(952 < w[-1][1] < 1005)                              # between its light masts (z 952, 1005)
        self.assertIn("(-157f, 952f), (-157f, 1005f)", TOR)
        self.assertAlmostEqual(w[0][0], c("SX") + c("PolX"), places=3)      # the ramp's foot: the floor's east edge
        self.assertIn("spadek = (T.Naturalna(Wezly[1].x, Wezly[1].y) - Dno) / dlRampy;", ZW)
        self.assertIn('"blok betonowy w poprzek drogi"', ZW)                 # no cars; a quad and a man pass

    def test_realistyczny_dol(self):
        self.assertEqual(c("Glebokosc"), 3.4)
        self.assertEqual(c("Stok"), .62)                                    # sand at rest, 32 deg
        self.assertIn("Mathf.Lerp(2.4f, .8f, e)", ZW)                        # the face 67 deg fresh .. 39 slumped
        self.assertIn("Zatoka(th, 2.3f, .32f)", ZW)                          # bays, a spur: not an ellipse
        self.assertIn("Smin(q.nat, cut, Lip)", ZW)                           # the lip rounded under the forest floor
        self.assertIn("Koleiny(q.sw, q.t)", ZW)
        for zakaz in ("Swiatlo(", "Latarnie", "Lampa(", "kibic"):
            self.assertNotIn(zakaz, ZW)                                       # no lamp, nothing for spectators


class WpieteWTor(unittest.TestCase):
    def test_grunt_teren_docisk(self):
        self.assertIn("public static float Grunt(float x, float z, out float ziemia, bool bunkier) => Grunt(x, z, out ziemia, bunkier, true);", TOR)
        self.assertIn("float hz = BraxChampionsZwirownia.Grunt(x, z, h);", TOR)
        self.assertLess(TOR.index("float hb = BraxChampionsBunkier.Grunt(x, z, h);"), TOR.index("float hz = BraxChampionsZwirownia.Grunt(x, z, h);"))
        self.assertIn("if (BraxChampionsZwirownia.Dziura(X0 + (i + .5f) * krok, Z0 + (j + .5f) * krok)) continue;", TOR)
        d = TOR[TOR.index("public static float Docisk"):]
        self.assertLess(d.index("if (DoKrawedzi(x, z) < RimBand && dr > PasDrogi) return float.PositiveInfinity;"),
                        d.index("if (BraxChampionsZwirownia.Strefa(x, z)) return Mathf.Min(Grunt(x, z) - 1f, BraxChampionsZwirownia.Dno - 1.5f);"))
        # the pit's own ground on the terrain's corners (without the pit), its cells' edges straight as the terrain's
        self.assertIn("T.Grunt(T.X0 + i * Krok, T.Z0 + j * Krok, out _, true, false)", ZW)
        self.assertEqual(re.search(r"const float Krok = ([0-9.]+)f;", ZW).group(1), re.search(r"const float krok = ([0-9.]+)f;", TOR[TOR.index("static void Teren(Transform g)"):]).group(1))

    def test_kolejnosc_budowy(self):
        z = TOR[TOR.index("public static Transform Zbuduj(Transform parent)"):]
        self.assertLess(z.index("Teren(g);"), z.index("BraxChampionsZwirownia.Zbuduj(g);"))
        self.assertLess(z.index("BraxChampionsBunkier.Zbuduj(g);"), z.index("BraxChampionsZwirownia.Zbuduj(g);"))
        self.assertLess(z.index("BraxChampionsZwirownia.Zbuduj(g);"), z.index("BraxChampionsLasKladow.Zbuduj(g);"))
        self.assertLess(ZW.index("Ziemia(g);"), ZW.index("try { Rzeczy(g); }"))

    def test_las_drzewo_w_drzewo(self):
        # the pit's trees left out AFTER their draw: the random sequence and every other tree of the forest unchanged
        self.assertIn("if (!BraxChampionsZwirownia.Wolne(x, z) && !PrzedEkranami(x, z)) drzewa.Add(dr);", LAS)   # (9.12 11:18 the screens' view too)
        self.assertIn("if (!BraxChampionsZwirownia.Wolne(x, z) && !PrzedEkranami(x, z)) drzewa.Add(mloda);", LAS)   # (9.12 11:18 the screens' view too)
        wolne = LAS[LAS.index("public static bool Wolne(float x, float z)"):LAS.index("// ---------------------------------------------------------------- the placing")]
        self.assertNotIn("Zwirownia", wolne)
        # the trees of 24.11: two places that add them; 9.12 the forest's layers (Warstwy, their own seed) kept off the pit and the
        # screens' view by the same checks before each of theirs
        drzewa = LAS[LAS.index("public static List<Drzewo> Drzewa()"):LAS.index("        Warstwy();")]
        self.assertEqual(drzewa.count("drzewa.Add("), 2)
        warstwy = LAS[LAS.index("static void Warstwy()"):LAS.index("// ---------------------------------------------------------------- the build")]
        self.assertIn("bool Wolno(float x, float z) => T.WTorze(x, z) && !Wolne(x, z) && !BraxChampionsZwirownia.Wolne(x, z) && !PrzedEkranami(x, z);", warstwy)
        self.assertEqual(warstwy.count("drzewa.Add("), 3); self.assertEqual(warstwy.count("if (!Wolno(x, z)) continue;"), 2)

    def test_cien_i_jedna_kolizja(self):
        self.assertIn("ShadowCastingMode cien = ShadowCastingMode.Off)", TOR)
        self.assertIn("r.shadowCastingMode = cien;", TOR)
        self.assertIn('"zwirownia_sciany", va, nrm, uvSciany, scianaDolu, scianaMat, false, ShadowCastingMode.On', ZW)
        self.assertEqual(ZW.count("T.ZapiszKolizje("), 1)
        self.assertNotRegex(ZW, r"T\.Zapisz\([^;]*, true[,)]")


class TylkoPolyHaven(unittest.TestCase):
    def test_tekstury_przypiete(self):
        fx = json.loads((TOOLS / "pbr-provider-preflight.json").read_text())
        for slug in ("excavated_soil_wall", "dense_sand", "forrest_sand_01", "gravel_floor_02", "forrest_ground_03", "pine_bark"):
            self.assertIn("'%s'" % slug, PREP)
            self.assertIn(slug, fx)
            for mapa in ("Diffuse", "nor_gl", "Rough", "arm"):
                self.assertIn("dl.polyhaven.org", fx[slug][mapa]["4k"]["jpg"]["url"])
        for slug in ("excavated_soil_wall", "dense_sand", "forrest_sand_01", "gravel_floor_02"):
            self.assertIn('"%s"' % slug, ZW)
        self.assertNotIn("ambientcg", ZW.lower())
        self.assertIn("T.sciolka", ZW)                                        # the track's own forest floor round it
        self.assertIn("T.kora", ZW)                                           # the track's logs' bark

    def test_modele_przypiete(self):
        for slug in ("old_tyre", "concrete_road_barrier_02"):
            self.assertIn("'%s': ('1k', {" % slug, MOD)
            self.assertIn('"%s"' % slug, ZW)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI ZWIROWNIA: brak modelu "', ZW)


class Podglad(unittest.TestCase):
    def test_ten_sam_kod(self):
        proj = (PB / "budynek.csproj").read_text()
        prog = (PB / "Program.cs").read_text()
        ctx = (PB / "KontekstToru.cs").read_text()
        self.assertIn("BraxChampionsZwirownia.cs", proj)
        self.assertIn("KontekstToru.cs", proj)
        self.assertIn('scena == "zwirownia"', prog)
        # copied line for line from the game
        for linia in ('float pn = Smooth(-150f, -176f, x + brzeg * 12f) * Smooth(930f, 948f, z + brzeg * 8f);',
                      'float kepa = Smooth(.60f, .70f, n) * wschod;',
                      'if (!BraxChampionsZwirownia.Wolne(x, z) && !PrzedEkranami(x, z)) drzewa.Add(dr);'):
            self.assertIn(linia.strip(), LAS)
            self.assertIn(linia.strip(), ctx)
        for linia in ('float hills = 75f * Fbm(x / 1100f + 3.1f, z / 1100f - 7.7f) * Smooth(60, 1200, d);',
                      'return h * (1 - .65f * Smooth(8500, RingOut, r));'):
            self.assertIn(linia, HORYZONT)
            self.assertIn(linia, ctx)
        self.assertIn("las_atlas.png", (PB / "render_blender.py").read_text())


if __name__ == "__main__":
    unittest.main()
