"""Wspólny materiał roślin przy torze i dworcu po wznowieniu generowania."""
from pathlib import Path
import unittest

ED = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor/Mistrzowie"
LAS = (ED / "BraxChampionsLasKladow.cs").read_text(encoding="utf-8")
DWORZEC = (ED / "BraxChampionsLasDworca.cs").read_text(encoding="utf-8")
BUILD = (ED / "BraxChampionsBuild.cs").read_text(encoding="utf-8")


class MaterialLasu(unittest.TestCase):
    def test_dyrektywa_nie_rozdziela_if_od_else(self):
        # Parser kontroli CI czyta również nieaktywne gałęzie preprocesora.
        self.assertNotRegex(LAS, r"(?m)^[ \t]*#if\s+UNITY_EDITOR\s+else\b")
        self.assertIn("if (!nowy && m.shader != shader) m.shader = shader;", LAS)
        self.assertIn("if (!nowy) { EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); }", LAS)

    def test_zachowaj_guid_po_wznowieniu(self):
        kod = LAS.split("public static Material Material()", 1)[1].split("public static void SprawdzMaterial", 1)[0]
        self.assertIn('const string SciezkaMaterialu = Out + "/Materials/tor_kladow_las.mat"', LAS)
        self.assertIn("AssetDatabase.LoadAssetAtPath<Material>(SciezkaMaterialu)", kod)
        self.assertNotIn("DeleteAsset", kod)
        self.assertIn("bool nowy = !m;", kod)
        self.assertIn("if (nowy) AssetDatabase.CreateAsset(m, SciezkaMaterialu);", kod)
        self.assertIn("AssetDatabase.SaveAssetIfDirty(m)", kod)
        self.assertIn("var mat = Wspolny();", LAS)
        self.assertIn("var mat = L.Wspolny();", DWORZEC)

    def test_test_scen_przed_podzialem_i_po_przywroceniu(self):
        for scena in ("scene", "gotowa"):
            self.assertIn("BraxChampionsLasKladow.SprawdzMaterial(" + scena + ");", BUILD)
        kod = LAS.split("public static void SprawdzMaterial", 1)[1].split("sealed class Paczka", 1)[0]
        for nazwa in ("TOR DO KŁADÓW | las: drzewa ", "TOR DO KŁADÓW | las: podszyt ", "LAS DWORCA | drzewa "):
            self.assertIn('new GameObject("' + nazwa + '"', LAS + DWORZEC)
            self.assertIn('r.name.StartsWith("' + nazwa + '"', kod)
        for zapis in ("m.mainTexture != tex", "m.shader.name != BraxCityMaterials.ShaderName",
                      "m.shader.name != BraxChampionsExplorer.ShadowShader", "ShaderUtil.ShaderHasError(m.shader)", "r.sharedMaterial != m",
                      "drzewa == 0 || podszyt == 0 || dworzec == 0"):
            self.assertIn(zapis, kod)
