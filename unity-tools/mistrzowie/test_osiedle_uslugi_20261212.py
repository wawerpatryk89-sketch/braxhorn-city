"""Exercise the actual GLB slicer with a compact fixture, without GitHub or Unity."""
import hashlib
import json
from pathlib import Path
import struct
import tempfile
import unittest
from unittest.mock import patch
import zipfile

import numpy as np

import osiedle_uslugi as u


def fixture(path, missing=None):
    # One material batch spanning both locations, like dev/osiedle/world.js.
    raw = bytearray()
    g = {"asset": {"version": "2.0"}, "scenes": [{"nodes": [0]}], "scene": 0, "nodes": [],
         "meshes": [], "bufferViews": [], "accessors": [], "materials": [{"pbrMetallicRoughness": {
             "baseColorTexture": {"index": 0}}}], "textures": [{"source": 0, "sampler": 0}], "samplers": [{}]}
    manifest = {"doors": [], "collision": {"boxes": []}, "meshes": []}

    def data(payload):
        raw.extend(bytes(-len(raw) % 4))
        g["bufferViews"].append(dict(buffer=0, byteOffset=len(raw), byteLength=len(payload)))
        raw.extend(payload)
        return len(g["bufferViews"])-1

    def attr(values, kind):
        a = np.array(values, dtype="<f4" if kind != "SCALAR" else "<u2")
        g["accessors"].append(dict(bufferView=data(a.tobytes()), count=len(a), type=kind,
                                   componentType=5126 if kind != "SCALAR" else 5123))
        return len(g["accessors"])-1

    def mesh(vertices, indices=None):
        p = {"attributes": {"POSITION": attr(vertices, "VEC3"),
                            "TEXCOORD_0": attr([(v[0]/4, v[2]/4) for v in vertices], "VEC2")}, "material": 0}
        if indices is not None:
            p["indices"] = attr(indices, "SCALAR")
        g["meshes"].append({"primitives": [p]})
        return len(g["meshes"]) - 1

    def node(name, **kwargs):
        g["nodes"].append(dict(name=name, **kwargs))
        return len(g["nodes"])-1

    g["images"] = [dict(bufferView=data(b"original embedded image"), mimeType="image/png")]
    node("Estate", children=[])
    positions, indices = [], []
    leaf = mesh([(0, 0, 0), (1, 0, 0), (1, 2.5, 0)])
    for prefix, z in (("hospital", 14), ("police", -42)):
        for x0, x1, z0, z1 in [(66, 66, z-15, z+15), (106, 106, z-15, z+15)] + [
                (x, x+18, face, face) for x in (66, 88) for face in (z-15, z+15)]:
            if missing == "wall" and prefix == "police" and x0 == x1 == 66:
                continue
            indices.extend(len(positions)+i for i in (0, 1, 2, 2, 3, 0))
            positions.extend([(x0, 0, z0), (x1, 0, z1), (x1, 4.5, z1), (x0, 4.5, z0)])
            manifest["collision"]["boxes"].append(dict(minX=x0-.1, maxX=x1+.1, minZ=z0-.1, maxZ=z1+.1,
                                                        bottom=0, top=4.5))
        doors = [(prefix+"-front", 86, z+15), (prefix+"-rear", 86, z-15)]
        if prefix == "hospital":
            doors += [(f"hospital-room-{s}-{a}", 86+s*3.1, a) for s in (-1, 1) for a in (6.5, 16.5)]
        else:
            doors += [("police-office", 86, -32.5)]
        for key, x, dz in doors:
            name = "DoorLeaf_"+key+"_0"
            manifest["doors"].append(dict(id=key, x=x, z=dz, leaves=[{"name": name}]))
            if missing == key:
                continue
            body = node("door "+key, mesh=leaf)
            hinge = node(name, translation=[x, .06, dz], children=[body])
            g["nodes"][0]["children"].append(hinge)
    # All movable furnishings in a single anonymous mesh. Outside faces,
    # door leaves and the floor do not count as equipment.
    props = []
    for x, z in [(75, 6), (75, 16), (97, 6), (97, 16), (93, 25), (97, 25), (101, 25), (102, 23)]:
        y = .05 if missing == "equipment" else .8
        props.extend([(x-.2, y, z), (x+.2, y, z), (x, y, z+.2)])
    g["nodes"][0]["children"].append(node("props", mesh=mesh(props)))
    # A crossing road has a vertex inside the site but must not be retained.
    indices.extend(len(positions)+i for i in range(3))
    positions.extend([(86, 0, 14), (-112, 0, 14), (112, 0, 14)])
    merged = node("EstateMesh_70", mesh=mesh(positions, indices))
    g["nodes"][0]["children"].append(merged)
    manifest["meshes"].append(dict(name="EstateMesh_70", collider=True, dynamicDoor=False))
    raw.extend(bytes(-len(raw) % 4))
    g["buffers"] = [{"byteLength": len(raw)}]
    content = json.dumps(g).encode()
    content += b" " * (-len(content) % 4)
    glb = struct.pack("<4sIII4s", b"glTF", 2, 28+len(content)+len(raw), len(content), b"JSON")
    glb += content+struct.pack("<I4s", len(raw), b"BIN\0")+raw
    with zipfile.ZipFile(path, "w") as z:
        z.writestr("City/estate-manifest.json", json.dumps(manifest))
        z.writestr("City/braxhorn-estate.glb", glb)
    return hashlib.sha256(path.read_bytes()).hexdigest()


class EstateServices(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.archive = Path(work.name) / "source.zip"
        self.out = Path(work.name) / "Unity/Assets/Source/Osiedle/Uslugi"
        self.out.parent.mkdir(parents=True)

    def test_both_buildings_share_wall_material_but_never_geometry(self):
        with patch.object(u, "DIGEST", fixture(self.archive)):
            u.prepare(self.archive, self.out)
        for key, z in u.SITES.items():
            path = self.out/key
            meta = json.loads(path.with_suffix(".json").read_text())
            self.assertEqual(len(meta["doors"]), 6 if key == "szpital" else 2)
            self.assertEqual(len(meta["boxes"]), 6)
            self.assertEqual(meta["collisionMeshes"], ["EstateMesh_70"])
            scene = json.loads(path.with_suffix(".gltf").read_text())
            self.assertNotIn("police-office", json.dumps(scene))
            self.assertEqual((self.out/scene["images"][0]["uri"]).read_bytes(), b"original embedded image")
            raw = path.with_suffix(".bin").read_bytes()

            def read(view):
                start = view["byteOffset"]
                self.assertEqual(start % 4, 0)
                return raw[start:start+view["byteLength"]]

            batch = next(n for n in scene["nodes"] if n["name"] == "EstateMesh_70")
            p = scene["meshes"][batch["mesh"]]["primitives"][0]
            positions = u.accessor(scene, read, p["attributes"]["POSITION"])
            uv = u.accessor(scene, read, p["attributes"]["TEXCOORD_0"])
            indices = u.accessor(scene, read, p["indices"])
            np.testing.assert_array_equal(uv, positions[:, (0, 2)]/4)
            self.assertEqual(len(positions), 24)
            self.assertEqual(len(indices), 36)
            self.assertEqual(indices.max(), 23)
            self.assertEqual((positions[:, 2].min(), positions[:, 2].max()), (z-15, z+15))
            self.assertEqual((positions[:, 0].min(), positions[:, 0].max()), (66, 106))
            self.assertTrue(any("DoorLeaf_" in n["name"] and "children" in n for n in scene["nodes"]))

    def test_missing_door_or_wall_never_publishes_half_of_the_pair(self):
        for missing in ("police-rear", "wall", "equipment"):
            digest = fixture(self.archive, missing)
            receipt = json.dumps({"engine": "Unity6", "isDraft": True, "sources": [
                {"sourceRun": 40840263799, "name": u.ARCHIVE_NAME, "sha256": digest}]}).encode()

            def download(asset_id, path):
                path.write_bytes(receipt if asset_id == u.RECEIPT_ID else self.archive.read_bytes())

            with self.subTest(missing=missing), patch.object(u, "DIGEST", digest), \
                    patch.object(u, "RECEIPT_DIGEST", hashlib.sha256(receipt).hexdigest()), \
                    patch.object(u, "download", download), self.assertRaisesRegex(ValueError, "Incomplete Estate"):
                u.build_pair(self.out)
            self.assertFalse(self.out.exists())

    def test_wrong_archive_fails_before_unpack(self):
        self.archive.write_bytes(b"wrong")
        with self.assertRaisesRegex(ValueError, "digest mismatch"):
            u.prepare(self.archive, self.out)
        self.assertFalse(list(self.out.glob("*.gltf")))

    def test_import_failure_keeps_existing_r1_generation_and_reports_source(self):
        editor = u.ROOT/"unity-city/Assets/Editor/Mistrzowie"
        cs = (editor/"BraxChampionsSzpitalPolicja.cs").read_text()
        self.assertLess(cs.index('Ustaw("komisariat"'), cs.index("Zbudowane = 2"))
        self.assertLess(cs.index("DestroyImmediate(para.gameObject)"), cs.index("return ZbudujR1(parent)"))
        self.assertIn("BraxRegionTylyB.BudynkiZachodu", cs)
        self.assertIn("PoliceInterior(estate", cs)
        self.assertIn("SprawdzUsluge(t, plac, id)", cs)
        self.assertIn("SzyldyBudynkowA(estate, physics, id)", cs)
        checks = (editor/"BraxChampionsZOsiedla.cs").read_text()
        self.assertIn("BraxChampionsSzpitalPolicja.SprawdzUsluge", checks)
        self.assertIn('bool uslugiR2 = uslugi && uslugi.name.Contains(" | Osiedle A,");', checks)
        self.assertRegex(checks, r'if \(braki.Count == 0 && uslugiR2\)\s+Debug.Log\("MISTRZOWIE_OSIEDLE_OK ')
        self.assertRegex(checks, r'else if \(braki.Count == 0\)\s+Debug.Log\("MISTRZOWIE_OSIEDLE_ZASTEPCZE_R1 ')
        self.assertEqual(checks.count('"MISTRZOWIE_OSIEDLE_OK '), 1)


if __name__ == "__main__":
    unittest.main()
