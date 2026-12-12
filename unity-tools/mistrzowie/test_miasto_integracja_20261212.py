"""Exercise the Estate selector without downloading the entire Unity import."""
import hashlib
import json
from pathlib import Path
import struct
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import osiedle_uslugi as services


class ImportOsiedla(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.out = Path(tmp.name)
        self.archive = self.out / "source.zip"
        self.raw = b"skip" + bytes(range(36)) + b"image..."
        self.manifest = {"doors": [], "collision": {"boxes": []}, "meshes": []}
        self.g = {
            "asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}],
            "nodes": [{"children": []}],
            "buffers": [{"byteLength": len(self.raw)}],
            "bufferViews": [{}, {"buffer": 0, "byteOffset": 4, "byteLength": 36},
                            {"buffer": 0, "byteOffset": 40, "byteLength": 8}],
            "accessors": [{}, {"min": [-1, -1, -1], "max": [1, 1, 1], "bufferView": 1,
                               "type": "VEC3", "componentType": 5126, "count": 3}],
            "meshes": [{}, {"primitives": [{"attributes": {"POSITION": 1}, "material": 1}]}],
            "materials": [{}, {"pbrMetallicRoughness": {"baseColorTexture": {"index": 1}}}],
            "textures": [{}, {"source": 1}], "images": [{}, {"bufferView": 2, "mimeType": "image/png"}]}
        nodes = self.g["nodes"]
        for key, cz in services.SITES.items():
            for dx in range(5):
                name = key + str(dx)
                nodes[0]["children"].append(len(nodes))
                nodes.append({"name": name, "mesh": 1, "translation": [86 + dx, 2, cz]})
                self.manifest["meshes"].append({"name": name, "collider": not dx, "dynamicDoor": False})
            leaf = "DoorLeaf_" + key
            nodes[0]["children"].append(len(nodes))
            nodes.append({"name": leaf, "translation": [86, 0, cz+15], "children": [len(nodes)+1]})
            nodes.append({"name": key + "_leaf", "mesh": 1})
            self.manifest["doors"].append({"x": 86, "z": cz+15, "leaves": [{"name": leaf}]})
            self.manifest["collision"]["boxes"].append({"minX": 81, "maxX": 91, "minZ": cz-15, "maxZ": cz})
        nodes[0]["children"].append(len(nodes))
        nodes.append({"name": "elsewhere", "translation": [-86, 2, 14], "mesh": 1})

    def run_import(self):
        desc = json.dumps(self.g).encode()
        desc += b" " * (-len(desc) % 4)
        glb = (struct.pack("<4sIII4s", b"glTF", 2, 28+len(desc)+len(self.raw), len(desc), b"JSON")
               + desc + struct.pack("<I4s", len(self.raw), b"BIN\0") + self.raw)
        with zipfile.ZipFile(self.archive, "w") as archive:
            archive.writestr("estate-manifest.json", json.dumps(self.manifest))
            archive.writestr("braxhorn-estate.glb", glb)
        with patch.object(services, "DIGEST", hashlib.sha256(self.archive.read_bytes()).hexdigest()):
            services.prepare(self.archive, self.out)

    def test_isolation_preserves_pivots_materials_colliders_and_binary(self):
        self.run_import()
        for key, cz in services.SITES.items():
            g = json.loads((self.out / (key + ".gltf")).read_text())
            d = json.loads((self.out / (key + ".json")).read_text())
            self.assertEqual(len(d["boxes"]), 1)
            self.assertEqual(d["collisionMeshes"], [key+"0"])
            self.assertEqual([door["z"] for door in d["doors"]], [cz+15])
            self.assertEqual({n["name"] for n in g["nodes"] if "name" in n},
                             {key+str(i) for i in range(5)} | {key+"_leaf", "DoorLeaf_"+key})
            self.assertEqual(len(g["meshes"]), 1)
            self.assertEqual(g["meshes"][0]["primitives"][0]["attributes"]["POSITION"], 0)
            self.assertEqual(g["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"], 0)
            self.assertEqual((self.out / g["images"][0]["uri"]).read_bytes(), self.raw[40:])
            self.assertEqual((self.out / g["buffers"][0]["uri"]).read_bytes(), self.raw[4:40])

    def test_missing_pivot_is_fatal(self):
        self.manifest["doors"][0]["leaves"][0]["name"] = "missing"
        with self.assertRaisesRegex(ValueError, "Incomplete Estate"):
            self.run_import()

    def test_wrong_package_is_fatal(self):
        self.archive.write_bytes(b"wrong package")
        with self.assertRaisesRegex(ValueError, "digest mismatch"):
            services.prepare(self.archive, self.out)

    def test_truncated_binary_is_fatal(self):
        self.raw = self.raw[:16]
        with self.assertRaisesRegex(ValueError, "Invalid Estate buffer range"):
            self.run_import()


if __name__ == "__main__":
    unittest.main()
