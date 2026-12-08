"""Właściciel 8.12.2026 02:25: "co to są za testy, że padają? Trzeba to naprawić."
Jedyny z nich, który pokazywał błąd w grze: lakier salonu z atlasu (BRAX_SALON_LAKIER, 6.12) był tylko w shaderze miasta,
a materiały regionu build przenosi na Braxhorn/ChampionsPBR (cienie słońca) - tam kolor z konfiguratora nie działał."""
import re
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / "unity-city/Assets"
CITY = (A / "CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8")
PBR = (A / "Mistrzowie/BraxChampionsPBR.shader").read_text(encoding="utf-8")
EXPLORER = (A / "Editor/Mistrzowie/BraxChampionsExplorer.cs").read_text(encoding="utf-8")
SALON = (A / "Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
LAKIER = (A / "Mistrzowie/BraxChampionsLakierSalonu.cs").read_text(encoding="utf-8")


def bez_spacji(t):
    return re.sub(r"\s+", " ", t)


class LakierSalonuWCieniach(unittest.TestCase):
    def test_materialy_salonu_ida_na_shader_regionu(self):
        # the showroom's atlas paint is a material of the city's shader with the keyword on ...
        self.assertIn('m.EnableKeyword("BRAX_SALON_LAKIER");', SALON)
        self.assertIn('mat.IsKeywordEnabled("BRAX_SALON_LAKIER")', LAKIER)
        # ... and every material of that shader in the scene is moved to the region's
        self.assertIn("if (m.shader == from && seen.Add(m)) { int queue = m.renderQueue; m.shader = to; m.renderQueue = queue;", EXPLORER)
        self.assertIn('public const string ShadowShader = "Braxhorn/ChampionsPBR";', EXPLORER)

    def test_shader_regionu_ma_ten_sam_lakier(self):
        for linia in ('[HideInInspector] _SalonProfilLakieru("Showroom paint surface", Vector) = (0,0,1,0)',
                      '[HideInInspector] _SalonKolor("Showroom paint colour", Color) = (1,1,1,1)',
                      '[HideInInspector] _SalonLakierAktywny("Custom showroom paint", Float) = 0',
                      "#pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER",
                      "half4 _SalonProfilLakieru, _SalonKolor;", "half _SalonLakierAktywny;"):
            self.assertIn(linia, CITY)
            self.assertIn(linia, PBR)
        # the same four lines of the paint, word for word
        blok = re.search(r"half2 errorRM = .*?albedo = lerp\(albedo, WorkingColour\(_SalonKolor\.rgb\) \* detail, mask\);", CITY, re.S).group(0)
        self.assertIn(bez_spacji(blok), bez_spacji(PBR))
        # in the lit pass, after the ARM map is read and before the roughness is taken from it
        i = PBR.index("half2 errorRM")
        self.assertLess(PBR.index("half3 arm = tex2D(_ARM"), i)
        self.assertLess(i, PBR.index("half roughness = clamp(arm.g * _Roughness, .085, 1);"))
        self.assertLess(i, PBR.index('Tags { "LightMode"="ShadowCaster" }'))
        self.assertEqual(PBR.count("#if defined(BRAX_SALON_LAKIER)"), 2)
        self.assertEqual(PBR.count("#pragma shader_feature_local_fragment _ BRAX_SALON_LAKIER"), 1)


if __name__ == "__main__":
    unittest.main()
