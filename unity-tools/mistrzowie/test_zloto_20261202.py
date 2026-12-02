"""PULS 2.12 03:22, owner: "tekstura z Poly Haven, jak masz złoto. Błyszczące się złoto prawdziwe, nie jakieś tam szare
matowe" - the club's gold from a Poly Haven scan (zloto_polerowane.py), metallic, polished, its own warm reflection."""
from pathlib import Path
import sys
import unittest

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
PULS = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs").read_text(encoding="utf-8")
FOUND = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsFoundation.cs").read_text(encoding="utf-8")
PREP = (HERE / "prepare_assets.py").read_text(encoding="utf-8")


class ZlotoPolerowane(unittest.TestCase):
    def test_puls_gold_is_poly_haven_polished(self):
        self.assertIn('zloto = BraxChampionsFoundation.ZlotoPolerowane("puls_zloto");', PULS)
        self.assertNotIn('LibraryMetal("puls_zloto"', PULS)
        self.assertIn("foreach (var m in new[] { dywan, czern, stal })", PULS)   # the gold keeps its own reflection
        f = FOUND[FOUND.index("public static Material ZlotoPolerowane("):FOUND.index("public static Material LibraryMetal(")]
        for t in ('"zloto_polerowane_diff_4k.jpg"', '"zloto_polerowane_nor_4k.png"', '"zloto_polerowane_arm_4k.png"', 'SetFloat("_Metallic",1f)',
                  'SetFloat("_ReflectionStrength",1f)', 'SetColor("_SkyColor",new Color(1f,.94f,.82f))'):
            self.assertIn(t, f)

    def test_prepared_from_pinned_poly_haven_scan(self):
        self.assertIn("import zloto_polerowane", PREP); self.assertIn("report.extend(zloto_polerowane.main(DEST))", PREP)
        self.assertIn("'blue_metal_plate',", PREP)
        self.assertLess(PREP.index("report.extend(zloto_polerowane.main(DEST))"), PREP.index("source-materials.json"))

    def test_maps_gold_metallic_polished(self):
        from PIL import Image
        import zloto_polerowane as z
        diff = Image.new("RGB", (64, 32), (40, 60, 80)); rough = Image.new("L", (64, 32), 128)
        for x in range(64):
            diff.putpixel((x, x % 32), (200, 200, 200)); rough.putpixel((x, (x * 3) % 32), 250)
        col, arm, nor = z.make(diff, rough, 32)
        r, g, b = col.getpixel((5, 7))
        self.assertGreater(r, 230); self.assertTrue(180 < g < 225); self.assertTrue(95 < b < 140)      # gold, never grey
        a = arm.getpixel((5, 7)); self.assertEqual(a[0], 255); self.assertEqual(a[2], 255)              # no occlusion, metallic 1
        self.assertTrue(all(20 <= arm.getpixel((x, y))[1] <= 80 for x in range(32) for y in range(32)))  # roughness .08 .. .31
        self.assertGreater(nor.getpixel((3, 3))[2], 230)                                                 # a faint normal


if __name__ == "__main__":
    unittest.main()
