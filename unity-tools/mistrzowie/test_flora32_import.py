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
        # Te same źródła co w Flora32Builder.PathFor. Wspólne modele i mapy
        # zachowują oryginalny GUID i nie mogą wrócić jako lokalne duplikaty.
        files = {}
        for name in ("montaz-1712", "rosliny-32-20261220", "wawer-t11-1712",
                     "rancho10-1712", "a2-z935-1712"):
            pack = CITY / "Prywatne" / ("braxhorn-mistrzowie-" + name) / "manifest.json"
            data = json.loads(pack.read_text())["files"]
            self.assertTrue(files.keys().isdisjoint(data))
            files.update(data)
        shared = {e["key"]: e["path"] for e in json.loads((CITY / FLORA / "Wspolne.json").read_text())["sources"]}
        original = Path(__file__).parent / "odbior/Dokumentacja/Flora32_oryginaly.json"
        hashes = json.loads(original.read_text())
        catalog = json.loads((CITY / FLORA / "Flora32.json").read_text())["entries"]
        models = {e["model"]: e["levels"] for e in catalog}
        slots, required = set(), set()
        for plan in ("Promenada.json", "Wille.json"):
            for plant in json.loads((CITY / FLORA / plan).read_text())["plants"]:
                for level in models[plant["model"]]:
                    slots.update(level["slots"])
                    required.add("Models/" + level["file"])
        self.assertIn("Blades", slots)
        guids = set()
        for tag in slots:
            wood = tag.startswith("Trunk") or tag.endswith("_bark") or tag in {"jolcham_oak_bark_01", "Birch", "BH_Bark"}
            color = ".jpg" if wood or tag in {"Blades", "Colors"} else ".png"
            required.update({"Textures/" + tag + color, "Textures/" + tag + "_N.jpg"})
        for name in sorted(required):
            local = (FLORA / name).as_posix()
            path = shared.get(name, local)
            if path != local:
                self.assertNotIn(local, files)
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
