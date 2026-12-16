"""The camp material lookup must neither force re-encoding nor skip a changed import profile."""
from pathlib import Path
import unittest

EDITOR = Path(__file__).resolve().parents[3] / "unity-city/Assets/Editor/Oboz"
MATERIALS = (EDITOR / "BraxObozMaterials.cs").read_text(encoding="utf8")
CAMPUS = (EDITOR / "BraxObozNowe.cs").read_text(encoding="utf8")


class TextureLookup(unittest.TestCase):
    def test_existing_import_precedes_only_synchronous_fallback(self):
        lookup = MATERIALS.split("internal static Texture2D LoadImportedTexture", 1)[1].split("static Texture2D Map(", 1)[0]
        self.assertEqual(lookup.count("AssetDatabase.ImportAsset("), 1)
        self.assertIn("ImportAssetOptions.ForceSynchronousImport", lookup)
        self.assertNotIn("ForceUpdate", lookup)
        load = "AssetDatabase.LoadAssetAtPath<Texture2D>(path)"
        self.assertEqual(lookup.count(load), 2)
        self.assertLess(lookup.index(load), lookup.index("if (texture) return texture;"))
        self.assertLess(lookup.index("if (texture) return texture;"), lookup.index("AssetDatabase.ImportAsset("))
        self.assertLess(lookup.index("AssetDatabase.ImportAsset("), lookup.rindex(load))

    def test_changes_are_applied_before_use_even_for_existing_textures(self):
        surface = MATERIALS.split("static Texture2D Map(", 1)[1].split("public static void ReviewSource", 1)[0]
        extra = CAMPUS.split("static Texture2D Mapa(", 1)[1].split("static Material Material(", 1)[0]
        for block in [surface, extra]:
            self.assertLess(block.index("SaveAndReimport()"), block.index("LoadImportedTexture("))
            self.assertNotIn("AssetDatabase.ImportAsset(", block)
        self.assertIn("ConfigurePublicMap(imp, rola)", extra)
        self.assertIn("ConfigureStreaming(importer, path)", surface)
        self.assertIn("if (!texture) throw new InvalidOperationException", surface)
