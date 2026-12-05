"""Owner 5.12: "cokolwiek robisz nie może być utraty jakości materiałów"; "jeżeli w tym mieście zrobimy parametry ustawienie
perfekcyjne na rysowanie, cienie, odbicia itd, to potem na podstawie tego zrobię w Miasto R1" - "chodzi o mechanikę całej gry".
The graphics modes (BraxGrafika, shared by the regions) as Miasto R1 since 9.11 and ZASADA-1: full textures on the phone in
ŚREDNIA / WYSOKA (half only in NISKA), the phone's texture memory held by the mip streaming budget, WYSOKA shadows to 150 m."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
G = (ROOT / "unity-city/Assets/Claude/BraxGrafika.cs").read_text(encoding="utf-8")


def tryb(nazwa):
    start = G.index("case Tryb." + nazwa + ":") if nazwa != "Wysoka" else G.index("default:", G.index("case Tryb.Srednia:"))
    end = G.index("break;", start) if nazwa != "Wysoka" else G.index("static void Rozdzielczosc", start)
    return G[start:end]


class ObrazWzorzec(unittest.TestCase):
    def test_no_forced_half_textures_on_the_phone(self):
        mip = G[G.index("static void Mip(int n)"):G.index("static void Msaa(")]
        self.assertNotIn("isMobilePlatform", mip)
        self.assertIn("if (QualitySettings.globalTextureMipmapLimit != n) QualitySettings.globalTextureMipmapLimit = n;", mip)
        self.assertIn("Mip(1);", tryb("Niska"))
        self.assertIn("Mip(0);", tryb("Srednia"))
        self.assertEqual(tryb("Wysoka").count("Mip(0);"), 2)        # the phone's WYSOKA and the computer's

    def test_streaming_budget_by_the_phone_s_memory(self):
        aw = G[G.index("void Awake()"):G.index("public static void Ustaw(")]
        self.assertIn("if (Application.isMobilePlatform && SystemInfo.supportsMipStreaming)", aw)
        self.assertIn("QualitySettings.streamingMipmapsActive = true;", aw)
        self.assertIn("QualitySettings.streamingMipmapsMaxLevelReduction = 2;", aw)
        self.assertIn("QualitySettings.streamingMipmapsMemoryBudget = SystemInfo.systemMemorySize >= 6144 ? 1024f : 640f;", aw)
        self.assertLess(aw.index("streamingMipmapsMemoryBudget"), aw.index("Zastosuj();"))   # before the first mode

    def test_shadows_by_mode(self):
        n, s, w = tryb("Niska"), tryb("Srednia"), tryb("Wysoka")
        self.assertIn("QualitySettings.shadows = ShadowQuality.Disable;", n)              # owner 25.11 (R1) "Niska bez cieni"
        self.assertIn("QualitySettings.shadowDistance = 80f; QualitySettings.shadowCascades = 2;", s)
        self.assertEqual(w.count("QualitySettings.shadowDistance = 150f; QualitySettings.shadowCascades = 4;"), 2)
        for t in (s, w):
            self.assertIn("ShadowProjection.StableFit", t)
            self.assertNotIn("HardOnly", t)

    def test_lod_and_anisotropy(self):
        self.assertIn("QualitySettings.lodBias = .7f;", tryb("Niska"))
        self.assertIn("AnisotropicFiltering.Enable", tryb("Niska"))
        self.assertIn("QualitySettings.lodBias = 1.25f;", tryb("Srednia"))
        self.assertIn("QualitySettings.lodBias = 2.0f;", tryb("Wysoka"))
        for t in ("Srednia", "Wysoka"):
            self.assertIn("AnisotropicFiltering.ForceEnable", tryb(t))

    def test_msaa_never_changed_in_play_on_the_phone(self):
        msaa = G[G.index("static void Msaa(int n)"):G.index("static void Klatki(")]
        self.assertIn("if (Application.isMobilePlatform) return;", msaa)
        build = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs").read_text(encoding="utf-8")
        self.assertIn("QualitySettings.antiAliasing=4;", build)   # 4x on every level, set before the start


if __name__ == "__main__":
    unittest.main()
