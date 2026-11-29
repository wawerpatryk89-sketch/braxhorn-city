"""Source regression only; Unity compilation and a device render remain required."""
import hashlib
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
REG = A / "Editor/Claude/Region"

class MorzeMistrzow(unittest.TestCase):
    def test_original_champions_generator(self):
        data = (ROOT / "unity-tools/claude/morze_plaza_mistrzow.py").read_bytes()
        self.assertEqual(hashlib.sha1(("blob %d\0" % len(data)).encode() + data).hexdigest(),
                         "8105a01ea9b2ff9461233dc2cd426d5dbe0345a7")

    def test_waves_and_sand_contract(self):
        cs = (REG / "BraxR1MorzeMistrzow.cs").read_text(encoding="utf-8")
        for term in ("20f, Okres = 7f, Wbieganie = .27f, ZasiegWbiegania = 22f",
                     "216, 205, 186", "180, 168, 149", "damp_beach_sand_diff_4k.jpg",
                     "plaza_piasek_diff_4k.jpg", "TextureFormat.RGHalf", "pole.Piasek",
                     "TextureImporterFormat.ASTC_6x6", "mz.bezWodyWyspy = island"):
            self.assertIn(term, cs)
        sea = (A / "Claude/Shaders/R1ChampionsMorze.shader").read_text(encoding="utf-8")
        self.assertIn("Cull Back", sea)
        self.assertIn("Cull Front", sea)
        self.assertIn("#pragma fragment fragPod", sea)

    def test_coastal_material_is_wired(self):
        scene = (A / "Editor/CityRebuild/BraxCityRebuild.cs").read_text(encoding="utf-8")
        self.assertIn("BraxR1MorzeMistrzow.ZastosujMorze(root)", scene)
        sand = (REG / "BraxNabrzeze.cs").read_text(encoding="utf-8")
        self.assertIn("BraxR1MorzeMistrzow.UstawPiasek(m, Woda)", sand)
        workflow = (ROOT / ".github/workflows/claude-region-build.yml").read_text(encoding="utf-8")
        self.assertIn("python3 unity-tools/claude/fetch_morze_mistrzow.py", workflow)
