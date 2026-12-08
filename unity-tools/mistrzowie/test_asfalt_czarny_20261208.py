"""Właściciel 8.12.2026 02:41-02:42: "A ten asfalt na drodze zrobiłeś ciemniejszy, czarny?", "z Poly Haven, prawdziwy
asfalt połóż czarny", "Tamten usuń, nie nakładaj na to przypadkiem."
Jezdnie ulic: Poly Haven asphalt_track (czarny) w miejsce clean_asphalt (szary) - ta sama rola na tych samych siatkach."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
F = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsFoundation.cs").read_text(encoding="utf-8")
PREP = (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
SNAP = json.loads((ROOT / "unity-tools/mistrzowie/pbr-provider-preflight.json").read_text(encoding="utf-8"))


class AsfaltCzarny(unittest.TestCase):
    def test_jezdnia_to_czarny_asfalt_z_poly_haven(self):
        self.assertIn('public const string RoadAsphalt="asphalt_track";', F)
        self.assertIn('foreach(string pair in new[]{"asphalt|"+RoadAsphalt+"|2.0","paving|concrete_pavement_02|1.8"})', F)
        self.assertNotIn('"asphalt|clean_asphalt', F)                      # the old one is gone from the roadway
        # its photo-scan covers 2 x 2 m (Poly Haven: dimensions 2000 x 2000 mm)
        self.assertIn("public const float RoadAsphaltTile=2.0f;", F)
        self.assertIn('tile=a[0]=="asphalt"?RoadAsphaltTile:1.8f', F)

    def test_wymiana_a_nie_druga_warstwa(self):
        # one role, one material: the generator never makes a second asphalt surface for the streets
        self.assertEqual(len(re.findall(r'maps\["asphalt"\]\s*=', F)) + F.count('"asphalt|"+RoadAsphalt'), 1)
        self.assertNotIn("asphalt_overlay", F)
        self.assertNotIn("asphalt_black", F)
        # no tint over it either: the black is the photograph's own
        self.assertNotIn('materials["asphalt"].SetColor', F)

    def test_sciezka_rowerowa_i_parkingi_dzialek_bez_zmian(self):
        m = re.search(r'maps\["cycle_lane"\]=new MapSet\{(.*?)\};', F, re.S).group(1)
        for t in ("clean_asphalt_diff_4k.jpg", "clean_asphalt_nor_gl_4k.exr", "clean_asphalt_arm_4k.png", "tile=2.0f"):
            self.assertIn(t, m)
        self.assertIn('materials["cycle_lane"].SetColor("_Color",new Color(.74f,.12f,.16f,1f));', F)
        r = re.search(r"public static void RestorePavementMaps\(\)(.*?)\n    \}", F, re.S).group(1)
        self.assertIn('("asphalt", "asphalt")', r)
        for kto in ("cycle_lane", "arena_parking_asphalt", "t03_drive_asphalt"):
            self.assertIn('("%s", "cycle_lane")' % kto, r)                 # none of them gets the streets' black maps
            self.assertNotIn('("%s", "asphalt")' % kto, r)

    def test_tekstura_jest_pobierana_i_sprawdzana(self):
        slugs = re.search(r"POLYHAVEN_SLUGS=\((.*?)\)\n", PREP, re.S).group(1)
        self.assertIn("'asphalt_track'", slugs)
        self.assertIn("'clean_asphalt'", slugs)                            # still needed: cycle lane, car parks, the garage
        a = SNAP["asphalt_track"]
        for key, ext in (("Diffuse", "jpg"), ("nor_gl", "exr"), ("Rough", "exr"), ("arm", "png")):
            item = a[key]["4k"][ext]
            self.assertIn("/4k/asphalt_track/asphalt_track_", item["url"])
            self.assertTrue(item["url"].startswith("https://dl.polyhaven.org/file/ph-assets/Textures/"))
            self.assertEqual(len(item["md5"]), 32)
            self.assertGreater(item["size"], 1_000_000)


if __name__ == "__main__":
    unittest.main()
