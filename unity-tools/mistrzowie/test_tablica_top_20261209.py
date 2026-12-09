"""Tablica TOP 10 toru kładów premium (właściciel 9.12.2026: bez pikseli - obraz generowany ostro, animowany; 04:24
"Takiej jakości wymagam wszędzie"; 10:51 jego zdjęcie do tablicy; "Po co masz nakładać napisy, które są na stałe ...";
10:59 - 11:00 jego cała tablica w trzech wersjach: WYŚCIG, OKRĄŻENIE, SKOK).

Sprawdzane: jego grafika jest tablicą, na nią idą tylko dane (czas, zawodnik, kład, data) w zmierzone pola, strona bez jego
grafiki czeka; grafiki tylko w zaszyfrowanej paczce; litery w foncie premium regionu z atlasu (zakaz tanich napisów 10.11:
bez LegacyRuntime.ttf i fontów systemowych); układ z jednego miejsca dla gry i podglądu; shader bez oświetlenia; nic nie
świeci poza ekranem; tablica w środku toru bez zmian. Nic nie było uruchomione w Unity ani na telefonie."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
TOP = (RT / "BraxChampionsTablicaTop.cs").read_text(encoding="utf-8")
UKLAD = (RT / "BraxChampionsTablicaUklad.cs").read_text(encoding="utf-8")
SHADER = (RT / "ChampionsTablica.shader").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
WYSCIG = (RT / "BraxChampionsWyscig.cs").read_text(encoding="utf-8")
ATLAS = (TOOLS / "build_tablica_atlas.py").read_text(encoding="utf-8")
PB = TOOLS / "podglad_budynek"
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-tablica-top-20261209"


def f(name, src):
    return float(re.search(r"\b%s\s*=\s*(-?[0-9.]+)f?[,;]" % name, src).group(1))


def lista(name, src):
    return [float(v) for v in re.findall(r"(-?[0-9.]+)f", re.search(r"\b%s = \{([^}]*)\}" % name, src).group(1))]


class JegoTablica(unittest.TestCase):
    def test_trzy_strony_w_paczce(self):
        m = json.loads((PACZKA / "manifest.json").read_text())
        for n in ("tlo_tablicy", "szablon_wyscig", "szablon_okrazenie", "szablon_skok"):
            self.assertIn("grafiki/%s.png" % n, m["files"])
        self.assertIn("grafiki/oryginaly/szablon_skok_oryginal.png", m["files"])     # his "ŚKOK" kept as he sent it
        self.assertTrue((PACZKA / "part-000.cms").is_file())
        self.assertFalse(list(ROOT.glob("unity-city/Assets/Source/Mistrzowie/TablicaWlasciciel/**/*.png")))   # never in the clear
        inst = (TOOLS / "install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-tablica-top-20261209", "TablicaWlasciciel",', inst)
        for n in ("szablon_wyscig.png", "szablon_okrazenie.png", "szablon_skok.png"):
            self.assertIn('Wlasciciel + "%s"' % n, TOR)

    def test_zmierzona_siatka(self):
        # his rows' borders and the cells' dividers measured on his pictures (the same to a pixel in all three), 1774 x 887
        self.assertEqual(f("SzS", UKLAD.replace("W / 1774f", "1.0823")), 1.0823)
        gora, dol, kol = lista("SzGora", UKLAD), lista("SzDol", UKLAD), lista("SzKol", UKLAD)
        self.assertEqual(len(gora), 10); self.assertEqual(len(dol), 10)
        for a, b in zip(gora, dol):
            self.assertTrue(45 <= b - a <= 56)
        for a, b in zip(dol, gora[1:]):
            self.assertTrue(5 <= b - a <= 10)
        self.assertEqual(kol, [241.0, 447.0, 817.0, 1043.0, 1250.0])
        self.assertLess(dol[-1] * 1920 / 1774, 960)

    def test_tylko_dane_na_jego_grafice(self):
        s = UKLAD[UKLAD.index("static void StronaSzablonu"):]
        for zakaz in ("Medal0", "Odznaka", '"TOP 10"', '"BRAXHORN"', '"MIEJSCE"', '"ZAWODNIK"'):
            self.assertNotIn(zakaz, s)                                                   # his picture has them
        self.assertIn("T(n, w[1], (c0 + c1) * .5f + dx", s)                             # the value in the CZAS / PUNKTY cell
        self.assertIn("T(n, w[2], (c1 + c2) * .5f + dx", s)
        self.assertIn("T(n, w[4], (c3 + c4) * .5f + dx", s)
        self.assertIn("skosP = SzSkos", s)                                              # his row lit green, its end leaned
        self.assertIn("if (szablon) { StronaSzablonu(k, n, strona, wiersze, t); return; }", UKLAD)

    def test_strona_bez_grafiki_czeka(self):
        self.assertIn("if (!MaSzablony() || (strona < szablony.Length && szablony[strona])) break;", TOP)
        self.assertIn("if (szablon) Czworokat(tloB, U.Przenikanie(t));", TOP)              # his next page fades in
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI TABLICA_TOP_SZABLON "', TOR)


class Litery(unittest.TestCase):
    def test_font_premium_z_atlasu(self):
        self.assertIn("Montserrat-SemiBold-latin.ttf", ATLAS); self.assertIn("Montserrat-SemiBold-latin-ext.ttf", ATLAS)
        self.assertNotIn("/usr/share/fonts", ATLAS)
        for c in "ĄĆĘŁŃÓŚŹŻ0123456789":
            self.assertIn(c, ATLAS)
        self.assertIn("build_tablica_atlas.zbuduj(SRC)", (TOOLS / "build_letter_kit.py").read_text(encoding="utf-8"))   # made in CI
        self.assertNotRegex(TOP + TOR + UKLAD, r'"LegacyRuntime|GetBuiltinResource<Font>|\bFont\.CreateDynamicFontFromOSFont')
        self.assertEqual(f("Kapitaliki", UKLAD), .70)
        self.assertIn("ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;", TOR)  # calm from afar

    def test_mieszcza_sie_w_polach(self):
        self.assertIn("if (s.maxSzer > 0f && szer0 > s.maxSzer)", TOP)
        self.assertIn("Vector3 Q(float gx, float gy) => Pkt(gx + (linia - gy - cap * .5f) * s.pochyl, gy);", TOP)
        self.assertEqual(f("Pochyl", UKLAD.replace("SzSkos = .29f, ", "")), .21)


class Rysowanie(unittest.TestCase):
    def test_strony_i_ruch(self):
        self.assertEqual(f("Okres", UKLAD), 8.0)
        self.assertIn("public static float Wejscie(int i, float t) => Wy((t - .25f - .065f * i) / .5f);", UKLAD)
        self.assertIn("public static float Wyjscie(int i, float t) => We((t - (Okres - .75f) - .035f * i) / .4f);", UKLAD)
        self.assertLess(.25 + .065 * 9 + .5, 8 - .75)
        self.assertNotRegex(UKLAD, r"\busing UnityEditor\b|GameObject|Texture2D")              # pure layout

    def test_shader_i_siatki(self):
        self.assertIn('Shader "Braxhorn/ChampionsTablica"', SHADER)
        self.assertIn("o.color.rgb = GammaToLinearSpace(o.color.rgb);", SHADER)
        self.assertIn("half3 rgb = lerp(t.rgb, half3(1, 1, 1), _TylkoAlfa);", SHADER)
        self.assertNotIn("Lighting On", SHADER)
        self.assertRegex((RT / "ChampionsTablica.shader.meta").read_text(), r"ShaderImporter:")
        self.assertIn("if (ekran) ekran.enabled = false;", TOP)
        self.assertNotRegex(TOP, r"TMPro|UnityEngine\.UI|Canvas\b|TextMesh\b|\bLight\b")
        self.assertIn("if (!(rk && rk.isVisible) && !(rn && rn.isVisible)) return;", TOP)    # nothing when unseen

    def test_edytor(self):
        self.assertIn('var sh = Shader.Find("Braxhorn/ChampionsTablica");', TOR)
        self.assertIn("t.transform.localPosition = new Vector3(TopX, yb + TopH * .5f, zs + .01f) * K;", TOR)   # facing north
        self.assertIn("t.atlas = AtlasTablicy(); t.metryki = AssetDatabase.LoadAssetAtPath<TextAsset>(AtlasJson);", TOR)
        self.assertIn("android.format = TextureImporterFormat.Alpha8;", TOR)

    def test_tablica_w_srodku_bez_zmian(self):
        self.assertIn("public const int TW = 192, TH = 96;", WYSCIG)


class Podglad(unittest.TestCase):
    def test_ten_sam_uklad(self):
        proj = (PB / "budynek.csproj").read_text()
        self.assertIn("BraxChampionsTablicaUklad.cs", proj); self.assertIn("KontekstTablicy.cs", proj)
        self.assertIn('scena == "tablica"', (PB / "Program.cs").read_text())
        malarz = (PB / "tablica_klatki.py").read_text()
        self.assertIn("TablicaAtlas.png", malarz); self.assertNotIn("Liberation", malarz)
        self.assertIn("SZABLONY = ('szablon_wyscig.png', 'szablon_okrazenie.png', 'szablon_skok.png')", malarz)
        kt = (PB / "KontekstTablicy.cs").read_text()
        for linia in ("b.BoxMinMax(czern, x0 - .3f, x1 + .3f, yb - .3f, yt + .3f, TopZ - .25f, TopZ + .15f);",
                      "be.QuadUV(ekran, new Vector3(x1, yb, zs), new Vector3(x1, yt, zs), new Vector3(x0, yt, zs), new Vector3(x0, yb, zs), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));"):
            self.assertIn(linia, TOR); self.assertIn(linia, kt)


if __name__ == "__main__":
    unittest.main()
