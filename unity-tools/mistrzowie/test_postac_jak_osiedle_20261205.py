"""Owner 5.12: "Brax w parametry postaci mam zaakceptowane z osiedla, takie jak metaliczność, błyszczenie itd. na zero było
chyba, zrób tak samo w tym mieście Braxa". The Osiedle's global character standard (BraxPostacGlobalna, branch
claude/osiedle-42-poprawka) in Miasto Mistrzów, unchanged: gloss 0, metal 0, normals 1.3, four bones, after every scene load."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
RT = ROOT / "unity-city/Assets/Claude/Runtime"
G = (RT / "BraxPostacGlobalna.cs").read_text(encoding="utf-8")
BRAX = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsBrax.cs").read_text(encoding="utf-8")
HERO = (ROOT / "unity-city/Assets/HeroPremium.shader").read_text(encoding="utf-8")


class PostacJakNaOsiedlu(unittest.TestCase):
    def test_the_approved_numbers(self):
        self.assertIn("public const float Gladkosc = 0f;", G)
        self.assertIn("public const float Metalicznosc = 0f;", G)
        self.assertIn("public const float SilaNormalnych = 1.3f;", G)

    def test_reaches_brax_s_hero_shader(self):
        # Brax of the region: Braxhorn/HeroPremium, built glossy (roughness floor .42, metal .30)
        self.assertIn('Shader.Find("Braxhorn/HeroPremium")', BRAX)
        for p in ("_RoughnessFloor", "_MetallicScale", "_BumpScale"):
            self.assertIn(p, HERO)
            self.assertIn('Shader.PropertyToID("' + p + '")', G)
        self.assertIn("if (m.GetFloat(IdHeroSzorstkosc) < matowo) m.SetFloat(IdHeroSzorstkosc, matowo);", G)
        self.assertIn("m.SetFloat(IdHeroMetal, Metalicznosc);", G)
        self.assertIn("if (m.HasProperty(IdHeroNormalne)) m.SetFloat(IdHeroNormalne, SilaNormalnych);", G)
        self.assertIn("o.Smoothness=1-clamp(orm.g,_RoughnessFloor,.96);", HERO)          # floor 1: smoothness .04

    def test_after_every_scene_and_on_every_character(self):
        self.assertIn("[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]", G)
        self.assertIn("UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => Nalozi();", G)
        self.assertIn("if (r.quality != SkinQuality.Bone4) r.quality = SkinQuality.Bone4;", G)

    def test_files_with_their_own_guids(self):
        seen = set()
        for f in ("BraxPostacGlobalna.cs", "BraxObrazWyjatek.cs"):
            g = re.search(r"guid: ([0-9a-f]{32})", (RT / (f + ".meta")).read_text(encoding="utf-8")).group(1)
            self.assertNotIn(g, seen); seen.add(g)
        self.assertIn("public sealed class BraxObrazWyjatek : MonoBehaviour", (RT / "BraxObrazWyjatek.cs").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
