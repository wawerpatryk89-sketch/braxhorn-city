"""MIASTO MISTRZÓW - the world's data beside the APK (owner 10.12.2026 17:16 "będziemy jeszcze więksi ważyć bo dojdzie fabuła
ludzie auta itd a na jakości nie tracimy"; 17:19 "Jeżeli tak jest ok to tak"): the region only switches the shared mechanism
on (unity-tools/updates/test_dane_poza_apk.py tests the mechanism itself) and its build delivers the data files."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUILD = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs").read_text(encoding="utf-8")
WF = (ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")


class DaneMistrzow(unittest.TestCase):
    def test_wlaczone_przed_baza(self):
        self.assertIn('        BraxContentDaneBuild.PozaApk = true;\n        BraxContentBuild.Baseline("mistrzowie",', BUILD)

    def test_dostawa(self):
        i = WF.index("id: dane_gry"); j = WF.index("- name: Save generated scene audit JSON and Markdown as downloadable evidence")
        self.assertLess(WF.index("id: world_save\n"), i); self.assertLess(i, j)
        krok = WF[i:j]
        self.assertIn("python3 unity-tools/updates/dane_poza_apk.py sprawdz unity-city/BraxContentBuild/dane", krok)
        self.assertIn("path: unity-city/BraxContentBuild/dane/", krok)
        self.assertIn('gh release create "$tag" unity-city/BraxContentBuild/dane/*.zip unity-city/BraxContentBuild/dane/spis.json', krok)
        self.assertEqual(krok.count("continue-on-error: true"), 4)                    # the delivery never stops the build
        self.assertIn("(steps.dane_artefakt.outcome == 'success' || steps.dane_wydanie.outcome == 'success')", krok)   # freed only once delivered
        self.assertIn("unity-tools/updates", WF[WF.index("sparse-checkout: |"):WF.index("sparse-checkout: |") + 3000])


if __name__ == "__main__":
    unittest.main()
