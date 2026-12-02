"""OBÓZ — przyczyny padnięcia buildów 2.12.2026 noc (46970381017, 46972607157) i błąd shadera podłoża z logów buildów.

1. Gradle: Maven Central → 429 Too Many Requests dla runnera. Lustro Maven Central od Google w settings.gradle (tylko APK obozu).
2. ObozSurface (trawnik, żwir, błoto): 17 samplerów > 16 na GLES3 — telefon dostawał zapasowy „Standard”. Teraz ≤ 12 tekstur.
"""
import re
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[3]
U = R / "unity-city/Assets"
GRADLE_UNITY6 = """pluginManagement {
    repositories {
        gradlePluginPortal()
        google()
        mavenCentral()
    }
}

include ':launcher', ':unityLibrary'

dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.PREFER_SETTINGS)
    repositories {
        google()
        mavenCentral()
        flatDir {
            dirs "${project(':unityLibrary').projectDir}/libs"
        }
    }
}
"""


class InfrastrukturaBuildu(unittest.TestCase):
    def setUp(self):
        self.g = (U / "Editor/Oboz/BraxObozGradleLustro.cs").read_text("utf-8")
        self.s = (U / "Oboz/ObozSurface.shader").read_text("utf-8")

    def test_lustro_gradle_tylko_oboz(self):
        self.assertTrue((U / "Editor/Oboz/BraxObozGradleLustro.cs.meta").is_file())
        self.assertTrue(self.g.startswith("#if UNITY_ANDROID"))
        self.assertIn("IPostGenerateGradleAndroidProject", self.g)
        self.assertIn('public const string Pakiet = "com.braxhorn.oboz";', self.g)
        self.assertIn("if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) != Pakiet) return;", self.g)
        b = (U / "Editor/Oboz/BraxObozBuild.cs").read_text("utf-8")
        self.assertIn('const string Package = "com.braxhorn.oboz";', b)

    def test_wstawienie_lustra_w_oba_bloki(self):
        lustro = re.search(r'Lustro = "([^"]+)"', self.g).group(1)
        self.assertEqual(lustro, "https://maven-central.storage-download.googleapis.com/maven2/")
        wpis = 'maven { url "' + lustro + '" }'
        # ta sama reguła co Wstaw() w C#: (\brepositories\s*\{) → $1 + nowa linia + wpis
        nowy = re.sub(r"(\brepositories\s*\{)", lambda m: m.group(1) + "\n        " + wpis, GRADLE_UNITY6)
        self.assertEqual(nowy.count(lustro), 2)
        for blok in ("pluginManagement", "dependencyResolutionManagement"):
            czesc = nowy.split(blok, 1)[1]
            pierwszy = czesc.split("repositories {", 1)[1].strip().splitlines()[0]
            self.assertEqual(pierwszy.strip(), wpis, blok)                 # lustro pierwsze, reszta zostaje jako zapas
        self.assertIn("mavenCentral()", nowy)
        self.assertIn(r'(\brepositories\s*\{)', self.g)
        self.assertIn("tekst.Contains(Lustro)) return tekst;", self.g)       # drugi raz nic nie dopisuje

    def test_podloze_bez_przekroczenia_samplerow(self):
        blend = self.s.split("#if defined(OBOZ_GROUND_BLEND)\n   // Terrain")[1].split("#else")[0]
        baza = 3                                                            # _RoughnessTex, _MainTex, _BumpMap
        tekstury = set(re.findall(r"tex2D\((\w+)", blend))
        self.assertLessEqual(baza + len(tekstury), 12)
        self.assertNotIn("_LawnAO", blend); self.assertNotIn("_GroundAO", blend)
        self.assertNotIn("sampler2D _GroundColor,_GroundNormal,_GroundRoughness,_GroundAO;", self.s)
        # + 3 wbudowane (mapa cieni, dwie sondy odbić) ≤ 16 na GLES3
        self.assertLessEqual(baza + len(tekstury) + 3, 16)


if __name__ == "__main__":
    unittest.main()
