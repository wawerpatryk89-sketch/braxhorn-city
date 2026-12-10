"""MIASTO R1 — bolid 48411020264 (ETAP 1, 9/10.12.2026) zabity z braku pamięci (exit code 137): RAM 14,9/15,7 GB + swap 22,9 GB,
ostatnia linia logu — import 71-minutowego seta DJ (Prywatne/Miasto/bydgoszcz_balkon_dj/*.ogg) po 2 godzinach generowania.
Przyczyna: BraxBydgoszcz.Muzyka importowała set z domyślnymi ustawieniami, potem zmieniała je i importowała drugi raz
(SaveAndReimport) przy pełnej pamięci. Poprawka: ustawienia docelowe przed importem (AssetPostprocessor) i import na starcie buildu.
"""
import re
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[2]
A = R / "unity-city/Assets/Editor"


class MuzykaImportNaStarcie(unittest.TestCase):
    def test_ustawienia_przed_importem(self):
        s = (A / "Claude/BraxPrywatnaMuzykaImport.cs").read_text(encoding="utf-8")
        self.assertIn("class BraxPrywatnaMuzykaImport : AssetPostprocessor", s)
        self.assertIn("void OnPreprocessAudio()", s)
        self.assertIn('"/Prywatne/Miasto/bydgoszcz_balkon_dj/"', s)
        for w in ("AudioClipLoadType.Streaming", "AudioCompressionFormat.Vorbis", "loadInBackground = true"):
            self.assertIn(w, s)

    def test_import_na_starcie_buildu_przed_generowaniem(self):
        g = (A / "BraxGymBuild.cs").read_text(encoding="utf-8")
        i_imp = g.index("BraxPrywatnaMuzykaImport.ImportujWczesnie()")
        i_ref = g.index("AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);", g.index("static void BuildInternal"))
        i_gen = g.index("var scene=EditorSceneManager.NewScene", g.index("static void BuildInternal"))
        self.assertLess(i_ref, i_imp); self.assertLess(i_imp, i_gen)

    def test_ta_sama_jakosc_bez_drugiego_importu(self):
        s = (A / "Claude/BraxPrywatnaMuzykaImport.cs").read_text(encoding="utf-8")
        b = (A / "Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertRegex(s, r"JakoscSetu = \.3f")
        self.assertIn("zSetu ? BraxPrywatnaMuzykaImport.JakoscSetu", b)
        self.assertIn('const string SetBalkonu = "Assets/Source/Prywatne/Miasto/bydgoszcz_balkon_dj/', b)


if __name__ == "__main__":
    unittest.main()
