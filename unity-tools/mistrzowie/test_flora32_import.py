"""APK #122. Sprawdzenie oryginalnych map i ścieżki importu przed uruchomieniem Unity."""
import json
from pathlib import Path
import re
import unittest


CITY = Path(__file__).resolve().parents[2] / "unity-city"
EDITOR = CITY / "Assets/Editor/Mistrzowie"
FLORA = Path("Assets/Braxhorn/Flora32")


class Flora32Import(unittest.TestCase):
    def test_promenade_and_villas_use_the_original_packed_maps(self):
        pack = CITY / "Prywatne/braxhorn-mistrzowie-montaz-1712/manifest.json"
        files = json.loads(pack.read_text())["files"]
        original = Path(__file__).parent / "odbior/Dokumentacja/Flora32_oryginaly.json"
        hashes = json.loads(original.read_text())
        catalog = json.loads((CITY / FLORA / "Flora32.json").read_text())["entries"]
        models = {e["model"]: e["levels"] for e in catalog}
        slots = set()
        for plan in ("Promenada.json", "Wille.json"):
            for plant in json.loads((CITY / FLORA / plan).read_text())["plants"]:
                for level in models[plant["model"]]:
                    slots.update(level["slots"])
        self.assertIn("Blades", slots)
        guids = set()
        for tag in slots:
            color = ".jpg" if tag in {"Blades", "Birch", "sakura_bark"} else ".png"
            for suffix in (color, "_N.jpg"):
                name = "Textures/" + tag + suffix
                path = (FLORA / name).as_posix()
                self.assertEqual(files[path], hashes[name]["sha256"], path)
                meta = (CITY / (path + ".meta")).read_text()
                guid = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.M).group(1)
                self.assertNotIn(guid, guids)
                guids.add(guid)

    def test_all_flora_loaders_import_2d_before_reading(self):
        for name in ("Flora32Builder", "BraxChampionsWawerFlora", "ZielenA2"):
            with self.subTest(name=name):
                source = (EDITOR / (name + ".cs")).read_text()
                body = source.split("static Texture2D Map(")[1].split("static Material MakeMat")[0]
                self.assertIn("TextureImporterType.NormalMap", body)
                self.assertIn("TextureImporterType.Default", body)
                self.assertIn("Flora32Textures.Import(", body)
                self.assertNotIn("Load<Texture2D>", body)
        code = (EDITOR / "Flora32Builder.cs").read_text()
        steps = ["TextureImporterShape.Texture2D", "WriteImportSettingsIfDirty",
                 "ImportAssetOptions.ForceSynchronousImport", "LoadAssetAtPath<Texture2D>"]
        positions = [code.index(step) for step in steps]
        self.assertEqual(positions, sorted(positions))
        self.assertIn("ImportAssetOptions.ForceUpdate", code)
        self.assertIn("LoadMainAssetAtPath", code)
