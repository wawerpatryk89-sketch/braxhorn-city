"""Owner after APK 88 (5.12): "te palmy to łyso wyglądają, co są na mieście", "szczególnie z daleka to palmy są łyse".

The palms' fronds are cut out of their colour maps by alpha (the owner's miasto_palmy, imported by BraxMiastoAssety and
BraxMiastoAssetyTekstury); plain mipmaps average that alpha away, so with distance the fronds thinned to nothing. Each frond
map now keeps its coverage in every mipmap at its material's own cut-off - as the region's grass cards and forest leaves -
without touching the map's size, its compression or the model."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets/Editor"
ASSETY = (A / "Claude/Region/BraxMiastoAssety.cs").read_text(encoding="utf-8")
TEX = (A / "Claude/BraxMiastoAssetyTekstury.cs").read_text(encoding="utf-8")
GRASS = (A / "Mistrzowie/BraxChampionsTrawa3DBuild.cs").read_text(encoding="utf-8")
LAS = (A / "Mistrzowie/BraxChampionsLasTextureImport.cs").read_text(encoding="utf-8")
MATS = (A / "CityRebuild/Materials/BraxCityMaterials.cs").read_text(encoding="utf-8")


class PalmyZDaleka(unittest.TestCase):
    def setUp(self):
        i = ASSETY.index("static void PokrycieLisci(string glb)")
        self.f = ASSETY[i:ASSETY.index("\n    }\n", i) + 6]

    def test_only_the_palms_package_every_time_it_is_loaded(self):
        self.assertIn('if (paczka == "miasto_palmy") PokrycieLisci(p);', ASSETY)
        model = ASSETY[ASSETY.index("public static GameObject Model(string paczka, string plik)"):ASSETY.index("static void PokrycieLisci")]
        self.assertLess(model.index("PokrycieLisci(p);"), model.index("cache[p] = g;"))

    def test_coverage_kept_at_the_materials_own_cut_off(self):
        self.assertIn("int tryb = BraxCityMaterials.AlphaMode(m);", self.f)
        self.assertIn("if (tryb == 0 || !m.HasProperty(\"baseColorTexture\")) continue;", self.f)   # opaque maps untouched
        self.assertIn('BraxCityMaterials.Value(m, "alphaCutoff", .5f)', self.f)
        self.assertIn("imp.mipmapEnabled = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = prog;", self.f)
        # the same cut-off the city material cuts at (BraxRegion.ConvertGltf -> _Cutoff from alphaCutoff)
        self.assertIn("internal static int AlphaMode(Material material)", MATS)
        self.assertIn("internal static float Value(Material material, string property, float fallback)", MATS)

    def test_reimported_only_when_needed_and_nothing_else_changes(self):
        self.assertIn("if (imp.mipmapEnabled && imp.mipMapsPreserveCoverage && Mathf.Abs(imp.alphaTestReferenceValue - prog) < .001f) continue;", self.f)
        for no in ("maxTextureSize", "textureCompression", "compressionQuality", "sRGBTexture", "format"):
            self.assertNotIn(no, self.f)                                            # 2K maps and their compression stay
        # the importer of the city packages never undoes it (it does not set coverage at all)
        self.assertNotIn("mipMapsPreserveCoverage", TEX)

    def test_as_the_regions_grass_and_forest(self):
        self.assertIn("t.mipMapsPreserveCoverage = true;", GRASS)
        self.assertIn("t.mipMapsPreserveCoverage = true;", LAS)


if __name__ == "__main__":
    unittest.main()
