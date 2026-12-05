"""Owner 5.12: "cokolwiek robisz nie może być utraty jakości materiałów"; "parametry ustawienie perfekcyjne na rysowanie, cienie,
odbicia" (a pattern for the whole game); "zrób wszystko tak jak powinno być, jak to robią duże gry"; "zależy mi na jak
najwyższym realizmie"; "telefon odpala normalnie, tylko wywala przy PULS i Salon".
 - the graphics modes (BraxGrafika): WYSOKA shadows to 150 m, NISKA lodBias 0.7 (ZASADA-1); full textures on the phone HELD
   BACK until the PULS / Salon crash is found (half textures as in APK 88);
 - one light for every shader of the region (ChampionsPBR scaled to the scene's sun and sky), shadows 0.9, the frame's colour
   as the owner's colour rule 31.10 (BraxClaudeKolor 1.15 / 1.06, as Osiedle and R1);
 - the session log shows where the previous game closed by itself and with how much memory (BraxStartLog)."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
G = (A / "Claude/BraxGrafika.cs").read_text(encoding="utf-8")
EXP = (A / "Editor/Mistrzowie/BraxChampionsExplorer.cs").read_text(encoding="utf-8")
PBR = (A / "Mistrzowie/BraxChampionsPBR.shader").read_text(encoding="utf-8")
SW = (A / "Mistrzowie/BraxChampionsSwiatlo.cs").read_text(encoding="utf-8")
LOG = (A / "Claude/BraxStartLog.cs").read_text(encoding="utf-8")


def tryb(nazwa):
    start = G.index("case Tryb." + nazwa + ":") if nazwa != "Wysoka" else G.index("default:", G.index("case Tryb.Srednia:"))
    end = G.index("break;", start) if nazwa != "Wysoka" else G.index("static void Rozdzielczosc", start)
    return G[start:end]


def srgb_lin(c):
    return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4


def lum(rgb):
    r, g, b = (srgb_lin(x) for x in rgb)
    return .2126 * r + .7152 * g + .0722 * b


class TrybyGrafiki(unittest.TestCase):
    def test_phone_textures_held_at_half_until_the_crash_is_fixed(self):
        mip = G[G.index("static void Mip(int n)"):G.index("static void Msaa(")]
        self.assertIn("if (Application.isMobilePlatform) n = Mathf.Max(n, 1);", mip)
        self.assertIn("wywala przy PULS i Salon", G)
        self.assertNotIn("streamingMipmapsMemoryBudget", G)          # the build's 768 MB, as APK 88

    def test_shadows_by_mode(self):
        n, s, w = tryb("Niska"), tryb("Srednia"), tryb("Wysoka")
        self.assertIn("QualitySettings.shadows = ShadowQuality.Disable;", n)              # owner 25.11 (R1) "Niska bez cieni"
        self.assertIn("QualitySettings.shadowDistance = 80f; QualitySettings.shadowCascades = 2;", s)
        self.assertEqual(w.count("QualitySettings.shadowDistance = 150f; QualitySettings.shadowCascades = 4;"), 2)
        for t in (s, w):
            self.assertIn("ShadowProjection.StableFit", t)

    def test_lod_and_anisotropy(self):
        self.assertIn("QualitySettings.lodBias = .7f;", tryb("Niska"))
        self.assertIn("AnisotropicFiltering.Enable", tryb("Niska"))
        self.assertIn("QualitySettings.lodBias = 1.25f;", tryb("Srednia"))
        self.assertIn("QualitySettings.lodBias = 2.0f;", tryb("Wysoka"))

    def test_msaa_never_changed_in_play_on_the_phone(self):
        msaa = G[G.index("static void Msaa(int n)"):G.index("static void Klatki(")]
        self.assertIn("if (Application.isMobilePlatform) return;", msaa)


class JednoSwiatlo(unittest.TestCase):
    def consts(self):
        m = re.search(r"public const float SloncePion = ([\d.]+)f, NieboGora = ([\d.]+)f, SilaCieni = ([\d.]+)f;", EXP)
        return tuple(float(x) for x in m.groups())

    def test_numbers_are_a_sunny_day_without_burning_white(self):
        d, a, s = self.consts()
        lit = .785 * d + a                     # the ground, the sun 51.7 deg high (BraxCityMaterials.SunDirection)
        shade = a + (1 - s) * .785 * d
        self.assertAlmostEqual(lit * .18, .18, delta=.03)          # 18 % grey in the sun = the photo's middle grey
        self.assertTrue(2.5 <= lit / shade <= 4.0, lit / shade)    # a sunny day (was 1.8 : 1)
        self.assertLessEqual((d + .22) * .8, 1.0)                  # a white (0.8) wall facing the sun does not burn out
        self.assertGreaterEqual(s, .85)

    def test_champions_pbr_is_scaled_to_the_scene_light(self):
        self.assertIn("float4 _ChampionsSwiatlo;", PBR)
        self.assertIn("half2 swiatlo = _ChampionsSwiatlo.x > 0 ? (half2)_ChampionsSwiatlo.xy : half2(1,1);", PBR)
        self.assertIn("(_SunIntensity * swiatlo.x * nl * saturate(i.baked.x) * sunShadow)", PBR)
        self.assertIn("half3 sky = WorkingColour(_SkyColor.rgb) * swiatlo.y, ground = WorkingColour(_GroundColor.rgb) * swiatlo.y;", PBR)
        # the constants it brings to the scene's numbers are the shader's own defaults
        self.assertIn('_SunIntensity("City sun irradiance", Range(0,5)) = 2.4', PBR)
        self.assertIn('_AmbientIntensity("City ambient irradiance", Range(0,2)) = .65', PBR)
        self.assertIn('_SunColor("City daylight colour", Color) = (1,.98,.94,1)', PBR)
        self.assertIn('_SkyColor("City sky irradiance", Color) = (.60,.68,.78,1)', PBR)
        self.assertIn("const float PbrSlonce = 2.4f, PbrNiebo = .65f;", EXP)
        self.assertIn("PbrBarwaSlonca = new Color(1f, .98f, .94f), PbrBarwaNieba = new Color(.60f, .68f, .78f);", EXP)
        d, a, _ = self.consts()
        sun = d / (2.4 / 3.141592653589793 * lum((1, .98, .94)))
        sky = a / (.65 * lum((.60, .68, .78)))
        self.assertAlmostEqual(sun, 1.366, places=2)
        self.assertAlmostEqual(sky, 1.128, places=2)

    def test_unity_sun_and_ambient_set_from_the_same_numbers(self):
        body = EXP[EXP.index("static void JednoSwiatlo(Light sun)"):]
        self.assertIn("sun.intensity = SloncePion / Lum(sun.color.linear);", body)
        self.assertIn("sun.shadowStrength = SilaCieni;", body)
        self.assertIn("float k = NieboGora / Lum(RenderSettings.ambientSkyColor.linear);", body)
        self.assertIn("var sw = sun.gameObject.AddComponent<BraxChampionsSwiatlo>();", body)
        self.assertIn("JednoSwiatlo(sun);", EXP)
        self.assertIn("Shader.SetGlobalVector(Id, new Vector4(slonce, otoczenie, 0f, 0f));", SW)
        self.assertIn("void OnDisable() { Shader.SetGlobalVector(Id, Vector4.zero); }", SW)

    def test_colour_pass_as_big_games(self):
        self.assertIn('kolor.shader = Shader.Find("Braxhorn/ChampionsKolor"); kolor.nasycenie = 1.15f; kolor.kontrast = 1.06f;', EXP)
        self.assertIn('kolor.shader = Shader.Find("Braxhorn/OsiedleKolor");', EXP)                       # fallback
        self.assertTrue((A / "Claude/Runtime/BraxClaudeKolor.cs").exists())
        sh = (A / "Mistrzowie/ChampionsKolor.shader").read_text(encoding="utf-8")
        self.assertIn('Shader "Braxhorn/ChampionsKolor"', sh)
        self.assertIn("_Nasycenie", sh); self.assertIn("_Kontrast", sh)      # the same properties BraxClaudeKolor sets

    def test_grading_clips_nothing_and_keeps_saturated_colours(self):
        # the shader's maths re-done: the S-curve keeps 0 and 1, mid slope = _Kontrast; vibrance under +25 %, near 0 when saturated
        k = 1.06; a = min(max((k - 1) * 2, 0), 1)
        s = lambda g: g + (g * g * (3 - 2 * g) - g) * a
        self.assertEqual(s(0.0), 0.0); self.assertEqual(s(1.0), 1.0)
        self.assertAlmostEqual((s(.501) - s(.499)) / .002, 1.06, places=3)
        self.assertTrue(all(0 <= s(x / 100) <= 1 for x in range(101)))
        vib = lambda nas: 1 + (1.15 - 1) * 1.6 * (1 - nas)
        self.assertAlmostEqual(vib(0), 1.24); self.assertLess(vib(.9), 1.03)
        self.assertTrue(1.10 <= vib(.4) <= 1.20)

    def test_own_guid(self):
        g = re.search(r"guid: ([0-9a-f]{32})", (A / "Mistrzowie/BraxChampionsSwiatlo.cs.meta").read_text(encoding="utf-8")).group(1)
        for meta in A.rglob("*.meta"):
            if meta.name == "BraxChampionsSwiatlo.cs.meta":
                continue
            self.assertNotIn("guid: " + g, meta.read_text(encoding="utf-8", errors="ignore"), str(meta))


class DziennikGry(unittest.TestCase):
    def test_a_close_in_play_is_shown_at_the_next_start(self):
        self.assertIn('!ost.Contains(" PAUZA") && !ost.Contains(" KONIEC")', LOG)
        self.assertNotIn('Contains(" obszar wczytany"))', LOG)               # a crash right after an area loaded counts
        self.assertIn('"POPRZEDNIA GRA ZAMKNĘŁA SIĘ SAMA. OSTATNIE WPISY:', LOG)
        self.assertIn('Etap(pauza ? "PAUZA (gra w tle)" : "WZNOWIENIE");', LOG)

    def test_play_entries_name_the_place_and_the_memory(self):
        up = LOG[LOG.index("void Update()"):LOG.index("void OnApplicationPause")]
        self.assertIn("nastPuls = t + 3f;", up)
        self.assertIn("BraxZgloszenie.Miejsce(graczLog, p)", up)
        self.assertIn("System.Math.Abs(mem - ostatniaPamiec) < 48", up)
        self.assertIn("Texture.currentTextureMemory", up)
        self.assertIn("internal static string Miejsce(BraxGymPlayer g, Vector3 p)",
                      (A / "Claude/BraxZgloszenie.cs").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
