"""Validate the shipped ray geometry, the wing shader and the fish population for the sea."""
import json
import struct
import unittest
from pathlib import Path

import rafa_sprawdz

ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets"
REEF = ASSETS / "Source/Mistrzowie/Rafa"
RUNTIME = (ASSETS / "Mistrzowie/BraxChampionsRafa.cs").read_text(encoding="utf-8")
BUILDER = (ASSETS / "Editor/Mistrzowie/BraxChampionsRafaBuild.cs").read_text(encoding="utf-8")


class SeaLife(unittest.TestCase):
    def test_ray_is_a_distinct_licensed_asset_with_head_forward_and_textured_wings(self):
        rows = json.loads((REEF / "rafa.json").read_text(encoding="utf-8"))["modele"]
        rays = [row for row in rows if row["rodzaj"] == "plaszczka"]
        self.assertEqual(len(rays), 1)
        ray = rays[0]
        self.assertEqual((ray["przod"], ray["licencja"]), ("+z", "CC0 1.0"))
        self.assertGreater(ray["dlugosc_m"], 2)
        data, binary = rafa_sprawdz.czytaj_glb((REEF / ray["plik"]).read_bytes())
        primitive = data["meshes"][0]["primitives"][0]
        accessor = data["accessors"][primitive["attributes"]["POSITION"]]
        view = data["bufferViews"][accessor["bufferView"]]
        self.assertEqual((accessor["componentType"], accessor["type"]), (5126, "VEC3"))
        start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
        stride = view.get("byteStride", 12)
        points = [struct.unpack_from("<3f", binary, start + i * stride) for i in range(accessor["count"])]
        height = max(p[1] for p in points) - min(p[1] for p in points)
        width = max(p[0] for p in points) - min(p[0] for p in points)
        z0 = min(p[2] for p in points)
        z1 = max(p[2] for p in points)
        def tip_width(z):
            cut = [p[0] for p in points if abs(z - p[2]) < (z1 - z0) * .10]
            return max(cut) - min(cut)
        self.assertGreater(width / height, 3)
        self.assertGreater(tip_width(z1), tip_width(z0) * 3)
        indices = data["accessors"][primitive["indices"]]["count"]
        self.assertLessEqual(indices // 3, rafa_sprawdz.TROJKATY_MAX["plaszczka"])
        material = data["materials"][primitive["material"]]["pbrMetallicRoughness"]
        texture = data["textures"][material["baseColorTexture"]["index"]]
        self.assertIn("bufferView", data["images"][texture["source"]])

    def test_ray_slots_are_separate_from_the_fish_budget_and_keep_their_own_motion(self):
        self.assertIn("LimitLawic = 8, LiczbaPlaszczek = 3", RUNTIME)
        self.assertIn("i < LiczbaPlaszczek; i++) lawice.Add(NowaLawica(manta, i))", RUNTIME)
        self.assertIn("i < n; i++) fazy[i] = R()", RUNTIME)
        self.assertIn("g.polWysokosci = polObrysu.y", BUILDER)
        self.assertIn("bb.extents.x * .22f", BUILDER)
        self.assertIn('mat.SetFloat("_Tryb", ray ? 1f : 0f)', BUILDER)
        self.assertIn("wychylenie * 2f", BUILDER)

    def test_replacements_swim_in_through_distant_water(self):
        self.assertIn("WidokRyb - 3f - R() * 3f", RUNTIME)
        self.assertIn("if (nowaOkolica && !l.plynie)", RUNTIME)
        route = RUNTIME[RUNTIME.index("bool WybierzTrase"):RUNTIME.index("bool Wprowadz")]
        self.assertNotIn("kamera", route)
        self.assertIn("Odcinek(l, kier, out l.cel)", route)
        self.assertIn("if (!WolnyPas(l.pozycja, next, l))", RUNTIME)


if __name__ == "__main__":
    unittest.main()
