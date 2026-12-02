"""MIASTO MISTRZÓW - 2.12.2026 22:05 (owner: "możesz im zrobić wykończenie w środku z polyheaven ... poprawić w środku tylko"):
klasyki/czesci/wnetrze_polyhaven.py dresses ONLY the interior materials of his accepted car. Checked on a stand-in car: the
old buffer stays byte for byte (body, glass, wheels), no triangle moves or disappears, the interior part gets UV + normals,
his colour stays (as a tint, or a brightened copy when his colour is lighter than the texture), a part that has UV is left
alone, the steering wheel gets its own material and the other parts of its old material keep it."""
import importlib.util
import json
import shutil
import struct
import tempfile
import unittest
from pathlib import Path

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
SKRYPT = HERE / "klasyki/czesci/wnetrze_polyhaven.py"


def modul():
    spec = importlib.util.spec_from_file_location("wnetrze_polyhaven", SKRYPT); W = importlib.util.module_from_spec(spec); spec.loader.exec_module(W)
    return W


def pudelko(dx, dy, dz, o=(0, 0, 0)):
    P = np.array([[x, y, z] for x in (0, dx) for y in (0, dy) for z in (0, dz)], "<f4") + np.array(o, "<f4")
    I = np.array([0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3], "<u2")
    return P, I


def auto(p):
    """body (untouched), seat without UV (vinyl), insert WITH UV (fabric), steering wheel + pedal on one rubber material"""
    b = bytearray(); views = []; acc = []
    def dodaj(a, typ, comp, target=None, mm=False):
        while len(b) % 4: b.append(0)
        v = {"buffer": 0, "byteOffset": len(b), "byteLength": a.nbytes}
        if target: v["target"] = target
        b.extend(a.tobytes()); views.append(v)
        d = {"bufferView": len(views) - 1, "componentType": comp, "count": len(a), "type": typ}
        if mm: d["min"] = a.min(0).tolist(); d["max"] = a.max(0).tolist()
        acc.append(d); return len(acc) - 1
    meshes = []; nodes = []
    for name, mat, uv, (P, I) in (("Body", 0, False, pudelko(.4, .3, 1)), ("Driver_base", 1, False, pudelko(.13, .04, .13, (.05, .1, .4))),
                                    ("Seat_insert", 2, True, pudelko(.1, .02, .1, (.06, .14, .41))), ("Steering_wheel", 3, False, pudelko(.08, .08, .01, (.08, .2, .55))),
                                    ("Pedal_0", 3, False, pudelko(.02, .02, .02, (.08, .08, .6)))):
        at = {"POSITION": dodaj(P, "VEC3", 5126, 34962, True)}
        if uv: at["TEXCOORD_0"] = dodaj(np.random.default_rng(1).random((len(P), 2)).astype("<f4"), "VEC2", 5126, 34962)
        meshes.append({"primitives": [{"attributes": at, "indices": dodaj(I, "SCALAR", 5123, 34963), "material": mat}]}); nodes.append({"name": name, "mesh": len(meshes) - 1})
    j = {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": list(range(len(nodes)))}], "nodes": nodes, "meshes": meshes, "accessors": acc, "bufferViews": views,
         "buffers": [{"byteLength": len(b)}], "materials": [{"name": "Paint", "pbrMetallicRoughness": {"baseColorFactor": [.8, .1, .1, 1]}},
                                                             {"name": "Dark_vinyl", "pbrMetallicRoughness": {"baseColorFactor": [.17, .15, .14, 1]}},
                                                             {"name": "Seat_insert", "pbrMetallicRoughness": {"baseColorFactor": [.9, .85, .8, 1]}},
                                                             {"name": "Rubber", "pbrMetallicRoughness": {"baseColorFactor": [.09, .09, .09, 1]}}]}
    while len(b) % 4: b.append(0)
    j["buffers"][0]["byteLength"] = len(b); js = json.dumps(j).encode(); js += b" " * (-len(js) % 4)
    Path(p).write_bytes(b"glTF" + struct.pack("<II", 2, 28 + len(js) + len(b)) + struct.pack("<I", len(js)) + b"JSON" + js + struct.pack("<I", len(b)) + b"BIN\0" + bytes(b))


class Wnetrze(unittest.TestCase):
    def test_only_the_interior_is_dressed(self):
        W = modul(); tmp = Path(tempfile.mkdtemp())
        try:
            ph = tmp / "ph"; ph.mkdir()
            for ident, kol in (("leather_white", (150, 148, 130)), ("poly_wool_herringbone", (120, 118, 112))):
                for co in ("diff", "nor_gl", "arm"):
                    Image.new("RGB", (16, 16), kol if co == "diff" else (128, 128, 255)).save(ph / ("%s_%s_1k.jpg" % (ident, co)))
            auto(tmp / "a.glb")
            (tmp / "c.json").write_text(json.dumps({"dlugosc": 4.23, "materialy": {"Dark_vinyl": {"tekstura": "leather_white", "kafel": .3}, "Seat_insert": {"tekstura": "poly_wool_herringbone", "kafel": .27}},
                                                    "wezly": {"Steering_wheel": {"material": "Kierownica | skóra", "tekstura": "leather_white", "kafel": .1, "kolor": [.02, .02, .02]}}}))
            W.main(str(tmp / "a.glb"), str(tmp / "c.json"), str(ph), str(tmp / "b.glb"))
            j0, b0 = W.wczytaj(tmp / "a.glb"); j1, b1 = W.wczytaj(tmp / "b.glb")
            self.assertEqual(bytes(b1[:len(b0)]), bytes(b0))                                   # nothing of his data rewritten
            n1 = {n["name"]: j1["meshes"][n["mesh"]]["primitives"][0] for n in j1["nodes"]}; n0 = {n["name"]: j0["meshes"][n["mesh"]]["primitives"][0] for n in j0["nodes"]}
            self.assertEqual(n1["Body"], n0["Body"]); self.assertEqual(j1["materials"][0], j0["materials"][0])            # the body and its paint
            self.assertEqual(n1["Seat_insert"]["attributes"], n0["Seat_insert"]["attributes"])                           # his own UV kept
            self.assertEqual(n1["Pedal_0"], n0["Pedal_0"])                                                               # the wheel's old material stays on the pedal
            self.assertEqual(j1["materials"][n1["Steering_wheel"]["material"]]["name"], "Kierownica | skóra")
            for part in ("Driver_base", "Steering_wheel"):
                at = n1[part]["attributes"]; self.assertEqual(sorted(at), ["NORMAL", "POSITION", "TEXCOORD_0"]); self.assertNotIn("indices", n1[part])
                P0 = W.akcesor(j0, b0, n0[part]["attributes"]["POSITION"]); I0 = W.akcesor(j0, b0, n0[part]["indices"]).ravel()
                P1 = W.akcesor(j1, b1, at["POSITION"]); N1 = W.akcesor(j1, b1, at["NORMAL"]); U1 = W.akcesor(j1, b1, at["TEXCOORD_0"])
                np.testing.assert_array_equal(P1, P0[I0])                                      # the same triangles at the same places
                np.testing.assert_allclose(np.linalg.norm(N1, axis=1), 1, atol=1e-5)
                self.assertGreater(np.ptp(U1, axis=0).min(), 0)
            # a face looking up or down is laid out by x and z in the real car's metres over the tile: 4.23 m car, 30 cm tile
            at = n1["Driver_base"]["attributes"]; P = W.akcesor(j1, b1, at["POSITION"]); N = W.akcesor(j1, b1, at["NORMAL"]); U = W.akcesor(j1, b1, at["TEXCOORD_0"])
            T = P.reshape(-1, 3, 3); gora = np.abs(np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0])[:, 1]) > 1e-9
            self.assertEqual(int(gora.sum()), 4)
            np.testing.assert_allclose(U.reshape(-1, 3, 2)[gora], T[gora][:, :, [0, 2]] * 4.23 / .3, rtol=1e-5)
            self.assertAlmostEqual(float(np.ptp(U.reshape(-1, 3, 2)[gora][:, :, 0])), .13 * 4.23 / .3, places=3)   # 1.83 repeats across the seat
            vin = j1["materials"][1]; pbr = vin["pbrMetallicRoughness"]
            for k in ("baseColorTexture", "metallicRoughnessTexture"): self.assertIn(k, pbr)
            self.assertIn("normalTexture", vin); self.assertEqual(vin["extras"]["polyhaven"]["id"], "leather_white")
            self.assertLess(max(pbr["baseColorFactor"][:3]), 1.0)                              # his dark colour: a tint of the texture
            ins = j1["materials"][2]["pbrMetallicRoughness"]                                    # his colour lighter than the texture: a brightened copy
            self.assertEqual(ins["baseColorFactor"], [1.0, 1.0, 1.0, 1.0])
            self.assertIn("odcien", j1["textures"][ins["baseColorTexture"]["index"]]["name"])
            self.assertEqual(j1["buffers"][0]["byteLength"], len(b1))
        finally:
            shutil.rmtree(tmp)

    def test_the_four_cars_have_their_settings(self):
        for k, dl in (("fiat_125p", 4.23), ("nysa_milicja", 4.5), ("maluch_126p", 3.05)):
            c = json.loads((HERE / "klasyki/czesci/wnetrze" / (k + ".json")).read_text(encoding="utf-8"))
            self.assertEqual(c["dlugosc"], dl); self.assertIn("Steering_wheel", c["wezly"])
            for m in list(c["materialy"].values()) + list(c["wezly"].values()):
                self.assertIn(m["tekstura"], ("leather_white", "poly_wool_herringbone", "polar_fleece")); self.assertGreater(m["kafel"], .05)


if __name__ == "__main__":
    unittest.main()
