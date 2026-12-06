"""Measure the attachment cross-section on the shipped GLBs, including their scene transforms."""
import json
import math
from pathlib import Path
import runpy
import struct
import unittest

from rafa_sprawdz import czytaj_glb

ROOT = Path(__file__).resolve().parents[2]
REEF = ROOT / "unity-city/Assets/Source/Mistrzowie/Rafa"
GLTF = runpy.run_path(str(ROOT / "unity-tools/city-rebuild/audit_assets.py"))


def sub(a, b):
    return tuple(x-y for x, y in zip(a, b))


def dot(a, b):
    return sum(x*y for x, y in zip(a, b))


def profile(model):
    doc, binary = czytaj_glb((REEF / model["plik"]).read_bytes())
    up = model["gora"]
    points, faces = [], []

    def read(index, components):
        acc = doc["accessors"][index]
        view = doc["bufferViews"][acc["bufferView"]]
        item = struct.Struct("<" + {5121: "B", 5123: "H", 5125: "I", 5126: "f"}[acc["componentType"]]*components)
        start = view.get("byteOffset", 0) + acc.get("byteOffset", 0)
        stride = view.get("byteStride", item.size)
        return [item.unpack_from(binary, start+i*stride) for i in range(acc["count"])]

    def visit(index, parent):
        node = doc["nodes"][index]
        m = GLTF["matmul"](parent, GLTF["local_matrix"](node))
        if "mesh" in node:
            for prim in doc["meshes"][node["mesh"]]["primitives"]:
                local = read(prim["attributes"]["POSITION"], 3)
                offset = len(points)
                for x, y, z in local:
                    points.append(tuple(m[i]*x+m[i+4]*y+m[i+8]*z+m[i+12] for i in range(3)))
                ids = [idx[0] for idx in read(prim["indices"], 1)] if "indices" in prim else range(len(local))
                faces.extend(tuple(offset+i for i in ids[t:t+3]) for t in range(0, len(ids), 3))
        for child in node.get("children", []):
            visit(child, m)

    for node in doc["scenes"][doc.get("scene", 0)]["nodes"]:
        visit(node, GLTF["IDENTITY"])
    heights = [dot(p, up) for p in points]
    lo, hi = min(heights), max(heights)
    y = lo + (hi-lo)*model["styk"]
    size = model["wysokosc_m"]/(hi-lo)
    cross = []
    for f in faces:
        for a, b in zip(f, f[1:]+f[:1]):
            if (heights[a] < y) != (heights[b] < y):
                t = (y-heights[a])/(heights[b]-heights[a])
                cross.append(tuple(x+(z-x)*t for x, z in zip(points[a], points[b])))
    mid = [(min(c[i] for c in cross)+max(c[i] for c in cross))*.5 for i in range(3)]
    # Radius in the calibrated horizontal plane (independent of glTF/Unity X mirroring).
    radial = max(math.sqrt(max(0, dot(d, d)-dot(d, up)**2)) for d in (sub(p, mid) for p in points))
    span = max(math.dist(min(cross, key=lambda q: q[i]), max(cross, key=lambda q: q[i])) for i in range(3))
    return (hi-y)*size, radial*size, span*size, len(cross)


class PodstawaRafy(unittest.TestCase):
    def test_all_colonies_have_measured_footprints_and_real_intersections(self):
        models = json.loads((REEF / "rafa.json").read_text(encoding="utf-8"))["modele"]
        for model in (m for m in models if "wysokosc_m" in m):
            with self.subTest(model=model["plik"]):
                self.assertAlmostEqual(dot(model["gora"], model["gora"]), 1, places=4)
                self.assertTrue(0 < model["styk"] <= .45)
                height, radius, span, intersections = profile(model)
                self.assertGreater(intersections, 3)
                self.assertGreater(span, .01)
                self.assertGreater(radius, .01)
                self.assertAlmostEqual(height, model["wysokosc_m"]*(1-model["styk"]), places=5)
                # The thin stalk and the MBARI outcrop have substantially different
                # measured contact and crown shapes; both used to be spaced by height.
                if model["plik"] == "koral_mbari.glb":
                    self.assertAlmostEqual(radius, 1.615, delta=.02)
                    self.assertGreater(span, 2.60)
                if model["plik"] == "koral_rozgaleziony.glb":
                    self.assertAlmostEqual(radius, .312, delta=.01)
                    self.assertLess(span, .23)


if __name__ == "__main__":
    unittest.main()
