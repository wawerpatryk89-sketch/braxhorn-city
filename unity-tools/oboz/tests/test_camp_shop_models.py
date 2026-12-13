import collections
import hashlib
import importlib.util
from io import BytesIO
import json
import os
from pathlib import Path
import struct
import tempfile
import unittest
from unittest.mock import patch

SOURCE = Path(__file__).parents[1] / "camp_shop_models.py"
spec = importlib.util.spec_from_file_location("camp_shop_models", SOURCE)
shop = importlib.util.module_from_spec(spec)
spec.loader.exec_module(shop)


def glb(images):
    data = json.dumps({"asset": {"version": "2.0"}, "images": [{"uri": uri} for uri in images]}).encode()
    data += b" " * (-len(data) % 4)
    return struct.pack("<4sIIII", b"glTF", 2, len(data) + 20, len(data), 0x4E4F534A) + data


class CampShopDelivery(unittest.TestCase):
    def setUp(self):
        from PIL import Image
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.source = self.root / "source"
        self.output = self.root / "Assets/Source/Prywatne/Miasto"
        self.extracted = {}
        self.files = {}
        self.original_selection = dict(shop.SELECTION)
        selections = {}
        for pack, (target, model, _) in self.original_selection.items():
            extracted = self.root / "decrypted" / pack
            maps = {}
            for name, color in (("color.jpg", (130, 70, 20)),
                                ("normal.png", (128, 128, 255)),
                                ("mr.png", (255, 90, 170))):
                image = BytesIO()
                Image.new("RGB", (8, 8), color).save(image, "JPEG" if name.endswith(".jpg") else "PNG")
                maps[target + "/_tekstury/" + name] = image.getvalue()
            files = {target + "/" + model: glb(["_tekstury/" + Path(name).name for name in maps]),
                     **maps, target + "/unused.glb": glb([]), "oryginal/source.glb": glb([])}
            for name, data in files.items():
                path = extracted / name
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_bytes(data)
            manifest = {"target": target, "files": {
                name: hashlib.sha256(data).hexdigest() for name, data in files.items()}}
            metadata = self.source / "unity-city/Prywatne" / pack / "manifest.json"
            metadata.parent.mkdir(parents=True)
            metadata.write_text(json.dumps(manifest))
            self.extracted[pack] = extracted
            self.files.update({name: data for name, data in files.items()
                               if name == target + "/" + model or "/_tekstury/" in name})
            selections[pack] = (target, model, manifest["files"][target + "/" + model])
        selection = patch.object(shop, "SELECTION", selections)
        selection.start()
        self.addCleanup(selection.stop)
        key = patch.dict(os.environ, {"KLUCZ": "fixture-only-not-a-real-key"})
        key.start()
        self.addCleanup(key.stop)

    def opener(self, pack, temporary):
        return self.extracted[pack.name]

    def test_only_yard_models_and_original_pbr_are_staged(self):
        shop.install(self.source, self.output, self.opener)
        staged = {p.relative_to(self.output).as_posix(): p.read_bytes()
                  for p in self.output.rglob("*") if p.is_file() and p.suffix != ".meta"}
        self.assertEqual(staged, self.files)
        self.assertEqual(len(list(self.output.rglob("*.glb"))), 2)
        self.assertFalse((self.output / "oryginal").exists())

    def test_second_pack_failure_changes_no_project_file(self):
        last_pack = list(shop.SELECTION)[-1]
        target, _, _ = shop.SELECTION[last_pack]
        (self.extracted[last_pack] / target / "_tekstury/normal.png").write_bytes(b"damaged")
        with self.assertRaisesRegex(ValueError, "checksum mismatch"):
            shop.install(self.source, self.output, self.opener)
        self.assertFalse(self.output.exists())

    def test_existing_originals_and_guid_survive_repeat_restore(self):
        shop.install(self.source, self.output, self.opener)
        first = self.output / next(iter(self.files))
        meta = Path(str(first) + ".meta")
        meta.write_text("fileFormatVersion: 2\nguid: owner-existing-guid\n")
        before = {p: p.read_bytes() for p in self.output.rglob("*") if p.is_file()}
        shop.install(self.source, self.output, self.opener)
        self.assertEqual({p: p.read_bytes() for p in before}, before)

    def test_conflicting_owner_source_is_not_overwritten(self):
        first = self.output / next(iter(self.files))
        first.parent.mkdir(parents=True)
        first.write_bytes(b"different owner source")
        with self.assertRaisesRegex(ValueError, "Refusing to replace"):
            shop.install(self.source, self.output, self.opener)
        self.assertEqual(first.read_bytes(), b"different owner source")
        self.assertEqual(len(list(self.output.rglob("*.glb"))), 1)

    def test_unlisted_external_glb_resource_is_rejected(self):
        model = self.root / "untrusted.glb"
        for uri in ("../outside.png", "/outside.png", "https://example.org/texture.png", "missing.png"):
            with self.subTest(uri=uri):
                model.write_bytes(glb([uri]))
                with self.assertRaises(ValueError):
                    shop.verify_model_dependencies(model, {"_tekstury/color.jpg"})

    def test_missing_key_is_a_visible_delivery_failure(self):
        with patch.dict(os.environ, {"KLUCZ": ""}), self.assertRaisesRegex(ValueError, "Missing encrypted"):
            shop.install(self.source, self.output, self.opener)
        self.assertFalse(self.output.exists())

    def test_two_models_cover_all_seven_active_yard_placements(self):
        points = json.loads((SOURCE.parent / "nowe/gen/punkty_gra.json").read_text())["modele"]
        yard = [item for item in points if item["czesc"] == "zadania"]
        expected = {(pack, target, model) for pack, (target, model, _) in self.original_selection.items()}
        counts = collections.Counter((item["pakiet"], item["cel"], item["plik"]) for item in yard)
        self.assertEqual(set(counts), expected)
        self.assertEqual(sorted(counts.values()), [1, 6])


if __name__ == "__main__":
    unittest.main()
