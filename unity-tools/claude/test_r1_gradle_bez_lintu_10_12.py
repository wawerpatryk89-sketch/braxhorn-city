# -*- coding: utf-8 -*-
"""MIASTO R1 — APK bez lintu Androida (10.12.2026, run 48534521833: „Archive's size exceeds the limit of 4GByte” w
:unityLibrary:bundleReleaseLocalLintAar). Poprawka pakowania leży poza Assets i jest kopiowana do Assets PO kluczu świata,
żeby zapisane miasto zostało ważne (z gotowego świata powstaje samo APK)."""
import pathlib
import unittest

R = pathlib.Path(__file__).resolve().parents[2]
WF = R / ".github/workflows/claude-region-build.yml"
CS = R / "unity-tools/claude/gradle/BraxGradleBezLintu.cs"


class GradleBezLintu(unittest.TestCase):
    def test_poprawka_gradle(self):
        s = CS.read_text(encoding="utf-8")
        self.assertTrue(s.startswith("#if UNITY_ANDROID"), "UnityEditor.Android tylko przy celu Android (inne obrazy Unity bez modułu)")
        self.assertTrue(s.rstrip().endswith("#endif"))
        self.assertIn("class BraxGradleBezLintu : IPostGenerateGradleAndroidProject", s)
        self.assertIn("checkReleaseBuilds false", s)
        self.assertIn("tasks.withType(Zip).configureEach { zip64 = true }", s)
        self.assertIn('Path.Combine(korzen ?? biblioteka, "launcher")', s)
        self.assertIn("if (File.ReadAllText(plik).Contains(Znacznik)) continue;", s, "dopisek tylko raz")
        self.assertNotIn("throw", s, "błąd poprawki = ostrzeżenie, build idzie dalej")

    def test_kopiowana_po_kluczu_przed_unity(self):
        w = WF.read_text(encoding="utf-8").split("\n")
        krok = next(i for i, l in enumerate(w) if l.strip() == "- name: Pakowanie APK bez lintu Androida (poza kluczem swiata)")
        unity = next(i for i, l in enumerate(w) if l.strip() == "- name: Kompilacja aplikacji Android (APK) z tej samej sceny")
        klucz = max(i for i, l in enumerate(w) if "rejon_buildu.py --platforma android" in l and i < unity)
        przywroc = max(i for i, l in enumerate(w) if l.strip() == "- name: Przywroc sprawdzony checkpoint miasta" and i < unity)
        self.assertLess(klucz, krok); self.assertLess(przywroc, krok); self.assertLess(krok, unity)
        blok = "\n".join(w[krok:unity])
        self.assertIn("cp unity-tools/claude/gradle/BraxGradleBezLintu.cs", blok)
        self.assertIn("unity-city/Assets/Editor/Claude/BraxGradleBezLintu.cs", blok)

    def test_poza_kluczem_swiata(self):
        # klucz świata liczy unity-city (Assets, Packages, ProjectVersion, Docs) i sam rejon_buildu.py — nie unity-tools/claude/gradle
        self.assertFalse((R / "unity-city/Assets/Editor/Claude/BraxGradleBezLintu.cs").exists(),
                         "w repo plik nie może leżeć w Assets — zmieniłby klucz zapisanego miasta")
        k = (R / "unity-tools/claude/rejon_buildu.py").read_text(encoding="utf-8")
        self.assertNotIn("unity-tools/claude/gradle", k)


if __name__ == "__main__":
    unittest.main()
