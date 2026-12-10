"""MIASTO MISTRZÓW - the APK packed without Android's release lint (owner 10.12.2026 17:03, Miasto R1's failed build:
"Przeczytaj by u ciebie to się nie powtórzyło"): R1's Gradle failed in :unityLibrary:bundleReleaseLocalLintAar over 4 GB;
our build runs the same task and its last APK was 109 MB under 4 GiB."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PLIK = ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsGradleBezLintu.cs"
KOD = PLIK.read_text(encoding="utf-8")


class GradleBezLintu(unittest.TestCase):
    def test_lint_wylaczony(self):
        self.assertIn("public class BraxChampionsGradleBezLintu : IPostGenerateGradleAndroidProject", KOD)
        self.assertIn('"        checkReleaseBuilds false\\n"', KOD)
        self.assertIn('"tasks.withType(Zip).configureEach { zip64 = true }\\n"', KOD)
        self.assertIn('Path.Combine(korzen ?? biblioteka, "launcher")', KOD)          # both modules: unityLibrary and launcher
        self.assertIn("if (File.ReadAllText(plik).Contains(Znacznik)) continue;", KOD)  # never appended twice

    def test_nie_zatrzymuje_buildu(self):
        self.assertIn("catch (System.Exception e) { Debug.LogWarning(", KOD)          # a failed patch never fails the build
        self.assertTrue(KOD.startswith("#if UNITY_ANDROID")); self.assertTrue(KOD.rstrip().endswith("#endif"))
        self.assertTrue(PLIK.with_suffix(".cs.meta").exists())


if __name__ == "__main__":
    unittest.main()
