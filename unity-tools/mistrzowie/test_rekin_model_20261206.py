"""Check the imported shark's actual weighted geometry and authored animation samples."""
import hashlib
import json
import unittest
from pathlib import Path

import numpy as np

from rafa_sprawdz import czytaj_glb, wymiary_obrazu


ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets/Source/Mistrzowie/Rekin"


class SharkAsset(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = json.loads((ASSETS / "rekin.json").read_text(encoding="utf-8"))
        cls.doc, cls.binary = czytaj_glb((ASSETS / cls.source["plik"]).read_bytes())
        cls.nodes = cls.doc["nodes"]
        cls.clips = {a["name"]: a for a in cls.doc["animations"]}
        cls.skin = cls.doc["skins"][0]

    @classmethod
    def values(cls, idx):
        a = cls.doc["accessors"][idx]
        v = cls.doc["bufferViews"][a["bufferView"]]
        dtype = np.dtype({5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2",
                          5125: "<u4", 5126: "<f4"}[a["componentType"]])
        n = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}[a["type"]]
        vals = np.ndarray((a["count"], n), dtype, cls.binary,
                          offset=v.get("byteOffset", 0) + a.get("byteOffset", 0),
                          strides=(v.get("byteStride", n * dtype.itemsize), dtype.itemsize))
        if a.get("normalized"):
            return np.maximum(vals / np.iinfo(dtype).max, -1.)
        return vals

    def sampled_channel(self, clip, channel, t):
        sampler = clip["samplers"][channel["sampler"]]
        times = self.values(sampler["input"])[:, 0]
        vals = self.values(sampler["output"])
        i = max(0, int(np.searchsorted(times, t, side="right")) - 1)
        method = sampler.get("interpolation", "LINEAR")
        self.assertIn(method, ("STEP", "LINEAR"))
        if method == "STEP" or i + 1 == len(times) or t <= times[i]:
            return vals[i]
        alpha = float((t - times[i]) / (times[i + 1] - times[i]))
        a, b = vals[i], vals[i + 1]
        if channel["target"]["path"] == "rotation":
            dot = float(np.dot(a, b))
            if dot < 0:
                dot, b = -dot, -b
            if dot < 0.9995:
                angle = np.arccos(np.clip(dot, -1., 1.))
                return (np.sin((1 - alpha) * angle) * a + np.sin(alpha * angle) * b) / np.sin(angle)
        return a + alpha * (b - a)

    def matrices(self, clip, t):
        nodes = [dict(n) for n in self.nodes]
        for ch in clip["channels"]:
            nodes[ch["target"]["node"]][ch["target"]["path"]] = self.sampled_channel(clip, ch, t)
        matrices = {}
        def visit(i, parent):
            n = nodes[i]
            if "matrix" in n:
                local = np.array(n["matrix"]).reshape(4, 4).T
            else:
                q = np.array(n.get("rotation", (0, 0, 0, 1)), dtype=float)
                x, y, z, w = q / np.linalg.norm(q)
                rotation = np.array([[1-2*y*y-2*z*z, 2*x*y-2*z*w, 2*x*z+2*y*w],
                                     [2*x*y+2*z*w, 1-2*x*x-2*z*z, 2*y*z-2*x*w],
                                     [2*x*z-2*y*w, 2*y*z+2*x*w, 1-2*x*x-2*y*y]])
                local = np.eye(4)
                local[:3, :3] = rotation @ np.diag(n.get("scale", (1, 1, 1)))
                local[:3, 3] = n.get("translation", (0, 0, 0))
            matrices[i] = parent @ local
            for child in n.get("children", []):
                visit(child, matrices[i])
        for root in self.doc["scenes"][self.doc.get("scene", 0)]["nodes"]:
            visit(root, np.eye(4))
        return matrices

    def skinned_points(self, clip, time):
        pose = self.matrices(clip, time)
        bind = self.values(self.skin["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
        bones = np.stack([pose[i] for i in self.skin["joints"]]) @ bind
        output = []
        for node in self.nodes:
            if node.get("skin") != 0:
                continue
            for primitive in self.doc["meshes"][node["mesh"]]["primitives"]:
                attrs = primitive["attributes"]
                p = self.values(attrs["POSITION"])
                p = np.column_stack((p, np.ones(len(p))))
                ids = self.values(attrs["JOINTS_0"])
                w = self.values(attrs["WEIGHTS_0"]).astype(float)
                w /= w.sum(axis=1, keepdims=True)
                blend = np.einsum("ij,ijkm->ikm", w, bones[ids])
                output.append(np.einsum("ijk,ik->ij", blend, p)[:, :3])
        return np.vstack(output)

    def test_one_textured_shark_and_complete_attribution(self):
        self.assertEqual([p.name for p in ASSETS.glob("*.glb")], [self.source["plik"]])
        raw=(ASSETS / self.source["plik"]).read_bytes()
        self.assertEqual(hashlib.sha256(raw).hexdigest(), self.source["sha256_modelu"])
        self.assertTrue(self.source["autor"] and self.source["licencja"] and self.source["url"].startswith("https://"))
        self.assertEqual(self.source["przod"].lower(), "+z")
        self.assertGreater(len(self.skin["joints"]), 4)
        textured_body = False
        for mesh in self.doc["meshes"]:
            for p in mesh["primitives"]:
                material = self.doc["materials"][p["material"]]["pbrMetallicRoughness"]
                if "baseColorTexture" not in material:
                    continue
                textured_body = True
                tex = material["baseColorTexture"]["index"]
                image = self.doc["images"][self.doc["textures"][tex]["source"]]
                v = self.doc["bufferViews"][image["bufferView"]]
                offset = v.get("byteOffset", 0)
                dimensions = wymiary_obrazu(self.binary[offset:offset + v["byteLength"]])
                self.assertIsNotNone(dimensions)
                self.assertLessEqual(max(dimensions), 1024)
        self.assertTrue(textured_body)

    def test_all_swim_clips_move_visible_skin(self):
        for name in ("swim", "swim_fast", "turn_L"):
            with self.subTest(name=name):
                clip = self.clips[name]
                duration = max(self.values(s["input"])[-1, 0] for s in clip["samplers"])
                first = self.skinned_points(clip, 0)
                length = np.ptp(first, axis=0).max()
                movement = [np.linalg.norm(self.skinned_points(clip, t) - first, axis=1).max()
                            for t in np.linspace(0, duration, 9)[1:]]
                self.assertGreater(max(movement) / length, .01, "No visible swimming excursion")

    def test_enamel_moves_on_both_dental_arches_and_meets_at_contact(self):
        jaw_node = next(i for i, n in enumerate(self.nodes) if n.get("name") == "lower_jaw")
        jaw_index = self.skin["joints"].index(jaw_node)
        enamel, lower = [], []
        offset = 0
        for n in self.nodes:
            if n.get("skin") != 0:
                continue
            for prim in self.doc["meshes"][n["mesh"]]["primitives"]:
                attrs = prim["attributes"]
                count = len(self.values(attrs["POSITION"]))
                name = self.doc["materials"][prim["material"]]["name"]
                if "enamel" in name.lower():
                    joint = self.values(attrs["JOINTS_0"])
                    weight = self.values(attrs["WEIGHTS_0"])
                    enamel.extend(range(offset, offset + count))
                    lower.extend((weight * (joint == jaw_index)).sum(axis=1) > .5)
                offset += count
        lower = np.asarray(lower, dtype=bool)
        self.assertGreater(lower.sum(), 30)
        self.assertGreater((~lower).sum(), 30)
        def separation(time):
            teeth = self.skinned_points(self.clips["bite"], time)[enamel]
            differences = teeth[lower, None] - teeth[~lower][None, :]
            return np.min(np.linalg.norm(differences, axis=2))
        opened = separation(self.source["szczyt_rozwarcia_s"])
        closed = separation(self.source["kontakt_s"])
        self.assertGreater(opened, .02, "Dental arches must actually separate")
        self.assertLess(closed, .004, "A bite should reach the teeth at the gameplay contact time")

    def test_bite_opens_and_closes_the_weighted_front_of_the_shark(self):
        bite = self.clips["bite"]
        duration = max(self.values(s["input"])[-1, 0] for s in bite["samplers"])
        contact = float(self.source["kontakt_s"])
        self.assertGreater(contact, 0)
        self.assertLess(contact, duration)
        rest = self.skinned_points(bite, 0)
        length = np.ptp(rest[:, 2])
        self.assertGreater(length, max(np.ptp(rest[:, 0]), np.ptp(rest[:, 1])))
        # Project the jaw in head-local axes to distinguish it from a whole-body lunge.
        head = next(i for i, n in enumerate(self.nodes) if n.get("name", "").lower() == "head")
        def head_relative(time):
            points = self.skinned_points(bite, time)
            inverse = np.linalg.inv(self.matrices(bite, time)[head])
            return np.column_stack((points, np.ones(len(points)))) @ inverse.T
        neutral = head_relative(0)
        front = rest[:, 2] > rest[:, 2].max() - length * .21
        times = np.linspace(0, contact, 11)
        shifts = [np.linalg.norm((head_relative(t) - neutral)[front, :3], axis=1) for t in times]
        peak = max(np.quantile(d, .95) for d in shifts)
        head_units = np.ptp(neutral[:, :3], axis=0).max()
        self.assertGreater(peak / head_units, .008, "Bite is only movement of the entire shark")
        returned = np.linalg.norm((head_relative(duration) - neutral)[front, :3], axis=1)
        self.assertLess(np.quantile(returned, .95), peak * .25, "Jaw remains open at end of bite")


if __name__ == "__main__":
    unittest.main()
