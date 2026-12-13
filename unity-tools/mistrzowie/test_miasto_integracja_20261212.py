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
        # Shared triangle used at several transforms. Its exact original bytes
        # must survive extraction, even after selecting translated nodes.
        triangle = struct.pack("<9f", -.5, 0, -.5, .5, 0, .5, 0, 1, 0)
        self.raw = b"skip" + triangle + b"image..."
        self.manifest = {"doors": [], "collision": {"boxes": []}, "meshes": []}
        self.g = {
            "asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}],
            "nodes": [{"children": []}],
            "buffers": [{"byteLength": len(self.raw)}],
            "bufferViews": [{}, {"buffer": 0, "byteOffset": 4, "byteLength": 36},
                            {"buffer": 0, "byteOffset": 40, "byteLength": 8}],
            "accessors": [{}, {"min": [-.5, 0, -.5], "max": [.5, 1, .5], "bufferView": 1,
                               "type": "VEC3", "componentType": 5126, "count": 3}],
            "meshes": [{}, {"primitives": [{"attributes": {"POSITION": 1}, "material": 1}]}],
            "materials": [{}, {"pbrMetallicRoughness": {"baseColorTexture": {"index": 1}}}],
            "textures": [{}, {"source": 1}], "images": [{}, {"bufferView": 2, "mimeType": "image/png"}]}
        nodes = self.g["nodes"]
        self.expected = {}
        for key, cz in services.SITES.items():
            for dx in range(5):
                name = key + str(dx)
                nodes[0]["children"].append(len(nodes))
                nodes.append({"name": name, "mesh": 1, "translation": [86 + dx, 2, cz]})
                self.manifest["meshes"].append({"name": name, "collider": not dx, "dynamicDoor": False})
            prefix = "hospital" if key == "szpital" else "police"
            doors = [(prefix+"-front", 86, cz+15), (prefix+"-rear", 86, cz-15)]
            if prefix == "hospital":
                doors += [(f"hospital-room-{s}-{z}", 86+s*3.1, z) for s in (-1, 1) for z in (6.5, 16.5)]
            names = {key+str(i) for i in range(5)}
            if prefix == "hospital":
                for x, z in [(75, 6), (75, 16), (97, 6), (97, 16), (93, 25), (97, 25), (101, 25), (102, 23)]:
                    name = f"interior_{x}_{z}"
                    names.add(name)
                    nodes[0]["children"].append(len(nodes))
                    nodes.append(dict(name=name, mesh=1, translation=[x, .08, z], scale=[.6, 1, 1]))
            for i, (door, x, z) in enumerate(doors):
                leaf = "DoorLeaf_" + door
                body = key + "_leaf" + str(i)
                names.update((leaf, body))
                nodes[0]["children"].append(len(nodes))
                nodes.append({"name": leaf, "translation": [x, .06, z], "children": [len(nodes)+1]})
                nodes.append({"name": body, "mesh": 1})
                self.manifest["doors"].append({"id": door, "x": x, "z": z, "leaves": [{"name": leaf}]})
            walls = [(66, cz, .35, 30), (106, cz, .35, 30)]
            walls += [(x, z, 18, .35) for z in (cz-15, cz+15) for x in (75, 97)]
            for i, (x, z, w, d) in enumerate(walls):
                name = key + "_wall" + str(i)
                names.add(name)
                nodes[0]["children"].append(len(nodes))
                nodes.append({"name": name, "mesh": 1, "translation": [x, 0, z], "scale": [w, 4.5, d]})
                self.manifest["collision"]["boxes"].append(dict(minX=x-w/2, maxX=x+w/2, minZ=z-d/2, maxZ=z+d/2,
                                                                  bottom=0, top=4.5))
            self.manifest["collision"]["boxes"].append(dict(minX=81, maxX=91, minZ=cz-15, maxZ=cz,
                                                              bottom=0, top=1))
            self.expected[key] = names, doors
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
            names, doors = self.expected[key]
            self.assertEqual(len(d["boxes"]), 7)
            self.assertIn(dict(minX=81, maxX=91, minZ=cz-15, maxZ=cz, bottom=0, top=1), d["boxes"])
            self.assertEqual(d["collisionMeshes"], [key+"0"])
            self.assertEqual([(d["id"], d["x"], d["z"]) for d in d["doors"]], doors)
            for door, x, z in doors:
                pivot = next(n for n in g["nodes"] if n.get("name") == "DoorLeaf_" + door)
                self.assertEqual(pivot["translation"], [x, .06, z])
                self.assertEqual(len(pivot["children"]), 1)
                self.assertEqual(g["nodes"][pivot["children"][0]]["mesh"], 0)
            self.assertEqual({n["name"] for n in g["nodes"] if "name" in n},
                             names)
            self.assertEqual(len(g["meshes"]), 1)
            self.assertEqual(g["meshes"][0]["primitives"][0]["attributes"]["POSITION"], 0)
            self.assertEqual(g["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"], 0)
            self.assertEqual((self.out / g["images"][0]["uri"]).read_bytes(), self.raw[40:])
            self.assertEqual((self.out / g["buffers"][0]["uri"]).read_bytes(), self.raw[4:40])

    def test_duplicate_collisions_cannot_cover_a_missing_side_or_wing(self):
        boxes = self.manifest["collision"]["boxes"]
        for base in (0, 7):
            for i in range(6):
                with self.subTest(base=base, section=i):
                    saved = boxes[base+i]
                    boxes[base+i] = boxes[base+(i ^ 1)]
                    with self.assertRaisesRegex(ValueError, "Incomplete Estate"):
                        self.run_import()
                    boxes[base+i] = saved

    def test_each_furnishing_requires_geometry_at_its_own_site(self):
        for node in self.g["nodes"]:
            if not node.get("name", "").startswith("interior_"):
                continue
            with self.subTest(missing=node["name"]):
                saved = node["translation"]
                # Same triangle, still in the building, but elsewhere.
                node["translation"] = [86, .08, 14]
                with self.assertRaisesRegex(ValueError, "Incomplete Estate furnishings"):
                    self.run_import()
                node["translation"] = saved

    def test_missing_pivot_is_fatal(self):
        self.manifest["doors"][0]["leaves"][0]["name"] = "missing"
        with self.assertRaisesRegex(ValueError, "Incomplete Estate"):
            self.run_import()

    def test_colliders_alone_cannot_mask_a_missing_front_wall(self):
        for node in self.g["nodes"]:
            if node.get("name") == "szpital_wall5":
                node["translation"][0] = -86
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
