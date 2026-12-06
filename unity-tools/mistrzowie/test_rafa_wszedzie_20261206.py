"""Regression contracts for underwater reef distribution and the original MBARI mobile asset."""
import json
import re
import struct
import unittest
from pathlib import Path

import rafa_sprawdz


ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "unity-city/Assets"
REEF = ASSETS / "Source/Mistrzowie/Rafa"
RUNTIME = (ASSETS / "Mistrzowie/BraxChampionsRafa.cs").read_text(encoding="utf-8")
BUILD = (ASSETS / "Editor/Mistrzowie/BraxChampionsRafaBuild.cs").read_text(encoding="utf-8")


def gltf_document(path):
    with path.open("rb") as stream:
        magic, version, length, chunk_length, chunk_type = struct.unpack("<4sIIII", stream.read(20))
        assert (magic, version, length, chunk_type) == (b"glTF", 2, path.stat().st_size, 0x4E4F534A)
        return json.loads(stream.read(chunk_length))


class RafaWszedzie(unittest.TestCase):
    def test_mobile_scan_keeps_the_source_atlas_and_its_licence_in_the_game(self):
        errors, warnings, models = rafa_sprawdz.sprawdz(REEF)
        self.assertEqual((errors, warnings), ([], []))
        self.assertGreaterEqual(sum(m["rodzaj"] == "koral" for m in models), 13)
        self.assertEqual(sum(m["rodzaj"] == "gabka" for m in models), 1)
        self.assertEqual(sum(m["rodzaj"] == "plaszczka" for m in models), 1)
        live = {m["plik"]: m for m in models if m["plik"] in {
            "agaricia_agaricites.glb", "orbicella_franksi.glb", "corallium_rubrum.glb"}}
        self.assertEqual(len(live), 3)
        for model in live.values():
            self.assertEqual(model["licencja"], "CC BY 4.0")
            self.assertLessEqual(model["_trojkaty"], 15_000)
            self.assertEqual(model["_tekstury"], [(1024, 1024)])
        specimens = [m for m in models if m["autor"].startswith("Smithsonian")]
        self.assertEqual(len({m["zrodlo_glb"] for m in specimens}), 9)
        self.assertEqual(len({m["sha256_zrodla"] for m in specimens}), 9)
        for model in specimens:
            self.assertEqual(model["licencja"], "CC0 1.0")
            self.assertTrue(model["zrodlo_glb"].startswith("https://3d-api.si.edu/content/"))
            self.assertLessEqual(model["_trojkaty"], 7000)
            self.assertTrue(all(max(size) <= 768 for size in model["_tekstury"]))
        geometries = set()
        for model in specimens:
            doc = gltf_document(REEF / model["plik"])
            positions = doc["meshes"][0]["primitives"][0]["attributes"]["POSITION"]
            box = doc["accessors"][positions]
            self.assertAlmostEqual(box["min"][1], 0, places=5, msg=model["tytul"])
            geometries.add(tuple(round(b-a, 5) for a,b in zip(box["min"],box["max"])))
        self.assertEqual(len(geometries), len(specimens))
        self.assertEqual(sum(m["rodzaj"] == "ryba" for m in models), 5)
        mbari = next(m for m in models if m["autor"] == "MBARI")
        self.assertEqual(mbari["licencja"], "CC BY 4.0")
        self.assertEqual(mbari["tytul"], "Deep-sea corals")
        self.assertIn("344a3591be974ba8a089f3c443ffdf8a", mbari["url"])
        self.assertLessEqual(mbari["_trojkaty"], 15_000)
        self.assertGreater(mbari["_trojkaty"], 6_000)
        self.assertEqual(mbari["_tekstury"], [(1024, 1024)])
        doc = gltf_document(REEF / mbari["plik"])
        for mesh in doc["meshes"]:
            for primitive in mesh["primitives"]:
                attr = primitive["attributes"]
                self.assertTrue({"POSITION", "NORMAL", "TEXCOORD_0"} <= attr.keys())
                material = doc["materials"][primitive["material"]]
                ref = material["pbrMetallicRoughness"]["baseColorTexture"]["index"]
                image = doc["images"][doc["textures"][ref]["source"]]
                self.assertEqual(image["mimeType"], "image/jpeg")
                self.assertGreater(doc["bufferViews"][image["bufferView"]]["byteLength"], 50_000)
        credits = (REEF / "ATTRIBUTION.txt").read_bytes()
        self.assertEqual(credits, (ASSETS / "StreamingAssets/Mistrzowie/Rafa-Autorzy.txt").read_bytes())
        for model in models:
            self.assertIn(model["url"].encode(), credits)
        self.assertIn(mbari["zmiany"].encode(), credits)

    def test_real_sea_and_submerged_villa_sand_names(self):
        sea = (ASSETS / "Editor/Mistrzowie/BraxChampionsDnoMorza.cs").read_text(encoding="utf-8")
        villas = (ASSETS / "Editor/Mistrzowie/BraxChampionsWilleDzialki.cs").read_text(encoding="utf-8")
        for label in re.findall(r'Dno(?:Miasta|Dalekie) = "([^"]+)"', RUNTIME):
            self.assertIn('new GameObject("' + label + '")', sea)
        self.assertIn('"WILLA " + d.nr + " | grunt: " + nazwa + " | kolizja"', villas)
        for nr in (2, 3):
            self.assertIn(f'"WILLA {nr} | grunt: piasek | kolizja"', RUNTIME)
        self.assertIn("JestDnem(hit.collider.name) && powierzchnia - hit.point.y >= glebokoscMin", RUNTIME)
        self.assertIn("hit.normal.y >= MinNormalna", RUNTIME)
        self.assertIn("foreach (var kotwa in profil.punkty)", RUNTIME)
        self.assertIn("float podparcie = hit.point.y - v.y", RUNTIME)
        self.assertIn("OverlapBoxNonAlloc", RUNTIME)

    def test_static_sites_and_swimming_schools_have_independent_lifetimes(self):
        self.assertIn("Dictionary<Vector2Int, List<Koral>>", RUNTIME)
        self.assertIn("readonly List<Lawica> lawice", RUNTIME)
        self.assertIn("grupyKoralowcow.Add(o);", BUILD)
        self.assertIn("rafa.wzory = wzory.ToArray();", BUILD)
        self.assertIn("stos.Count > 0 ? stos.Pop() : Instantiate", RUNTIME)
        self.assertIn("if (pole != null)", BUILD)
        self.assertNotIn("orbita", RUNTIME)
        gate = RUNTIME.index("!BraxChampionsPodWoda.PodMorzem")
        self.assertGreater(RUNTIME.index("Korale(p); ostatnioRyb = 0; Ryby(p);", gate), gate)

    def test_whole_formation_checks_an_oriented_swept_volume_before_each_draw(self):
        self.assertIn("!Physics.CheckBox(s, new Vector3(l.szer, (gora - dol) * .5f, d.magnitude * .5f + l.szer)", RUNTIME)
        self.assertIn("Mathf.Min(a.y, b.y) - l.wys", RUNTIME)
        self.assertIn("Mathf.Max(a.y, b.y) + l.wys < powierzchnia", RUNTIME)
        motion = RUNTIME[RUNTIME.index("void Ryby(Vector3 p)"):RUNTIME.index("void Schowaj()")]
        self.assertLess(motion.index("!WolnyPas(l.pozycja, next, l)"), motion.index("l.pozycja = next"))
        self.assertLess(motion.index("l.pozycja = next"), motion.index("Rysuj(l);"))
        self.assertIn("if (!Dno(cel.x, cel.z, out var koniec)) return false", RUNTIME)
        self.assertIn("rozstaw * 1.15f + g.promienCiala", RUNTIME)
        self.assertIn("Mathf.Clamp(g.ileWLawicy, 1, 10)", RUNTIME)
        self.assertIn("BraxGrafika.Tryb.Niska ? 24", RUNTIME)

    def test_animated_school_is_sized_from_its_skinned_swim_cycle(self):
        self.assertIn("r.BakeMesh(tmp, false)", BUILD)
        self.assertIn("clip.SampleAnimation(animationRoot, clip.length * i / 24f)", BUILD)
        self.assertIn("miara.localScale = Vector3.one * skala", BUILD)
        self.assertIn("float dlugosc = Mathf.Max(bounds.size.x, bounds.size.z)", BUILD)
        self.assertIn("promienCiala = bounds.extents.magnitude * skala", BUILD)


if __name__ == "__main__":
    unittest.main()
