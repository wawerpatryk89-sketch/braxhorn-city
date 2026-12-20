"""Nowe modele MM127 przed generowaniem świata i po wczytaniu zapisu."""
import hashlib
import json
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2] / "unity-city"
ED = ROOT / "Assets/Editor/Mistrzowie"
SRC = (ED / "BraxSluzbyMM.cs").read_text()
PACK = ROOT / "Prywatne/braxhorn-mistrzowie-x400-z650-20261220"
MANIFEST = json.loads((PACK / "manifest.json").read_text())


class Kompleksy(unittest.TestCase):
    def test_usuniete_tylko_kopie_mistrzow(self):
        r1 = ED.parent / "Claude/Region"
        a = (r1 / "BraxRegionTylyB.cs").read_text()
        self.assertIn('nazwa = "SZPITAL MIEJSKI"', a)
        self.assertIn('nazwa = "KOMISARIAT POLICJI"', a)
        self.assertIn("BraxRegionTylyB.BudynkiZachodu(world, cityRoot, Komisariat, Szpital)",
                      (r1 / "BraxRegionMiastoB.cs").read_text())
        self.assertNotIn("BraxZ935Import", a)
        self.assertNotIn("BraxRegionTylyB", SRC)
        for old in (ED / "BraxChampionsSzpitalPolicja.cs", ED / "BraxZ935Import.cs",
                    ROOT / "Assets/Mistrzowie/BraxZ935Pietro.cs", ROOT / "Assets/Source/Mistrzowie/Z935"):
            self.assertFalse(old.exists(), old)

    def test_paczka_i_materialy(self):
        expected = {"Komisariat": 57, "Szpital": 68}
        for part in MANIFEST["parts"]:
            blob = (PACK / part["name"]).read_bytes()
            self.assertEqual(len(blob), part["size"])
            self.assertEqual(hashlib.sha256(blob).hexdigest(), part["sha256"])
        files = MANIFEST["files"]
        self.assertEqual(sum(x.endswith(".jpg") for x in files), 26)
        for name in expected:
            base = "Assets/Braxhorn/" + name + "/"
            for asset in ("Model.bytes", "Surfaces.json"):
                self.assertIn(base + asset, files)
            if (ROOT / base / "Surfaces.json").exists():
                items = json.loads((ROOT / base / "Surfaces.json").read_text())["items"]
                self.assertEqual(len(items), expected[name])
                for surface in items:
                    for key in ("tex", "normal"):
                        filename = surface[key]
                        if filename:
                            self.assertIn("Assets/Braxhorn/Komisariat/" + filename.lstrip("@"), files)
        for file, digest in files.items():
            self.assertTrue(Path(str(ROOT / file) + ".meta").is_file(), file)
            if (ROOT / file).exists():
                self.assertEqual(hashlib.sha256((ROOT / file).read_bytes()).hexdigest(), digest)

    def test_kolejnosc_i_zapis(self):
        buildings = (ED / "BraxChampionsBuildings.cs").read_text()
        load = (ED / "BraxChampionsBuild.cs").read_text()
        areas = (ED / "BraxChampionsPodzial.cs").read_text()
        self.assertNotIn('Mistrzowie_Szpital_Policja', areas)
        self.assertNotIn('BraxChampionsSzpitalPolicja', buildings)
        for arg, area in (("false", "Komisariat_X400"), ("true", "Szpital_Z650")):
            self.assertEqual(buildings.count("BraxSluzbyMM.Montuj(" + arg + "), true);"), 1)
            self.assertEqual(load.count("BraxSluzbyMM.Sprawdz(scene," + arg + ");"), 2)
            self.assertIn('Strefa("Mistrzowie_' + area + '"', areas)
        self.assertIn("BraxChampionsDriveMouth.Build", SRC)
        self.assertEqual(SRC.count('Zjazd("'), 10)

    def test_indeksy_nawierzchni_i_renderu(self):
        # Płaszczyzna w XY, z normalną +Z. Po przeliczeniu osi górna ściana musi trafiać w +Y.
        order = [int(i or 0) for i in re.findall(r"t\[j(?:\+(\d))?\]=b.ReadInt32", SRC)]
        self.assertEqual(sorted(order), [0, 1, 2])
        for basis in ([(0, 0), (0, 1), (-1, 0)], [(0, 0), (-1, 0), (0, -1)]):
            points = [None] * 3
            for i, p in zip(order, basis):
                points[i] = p
            (x, z), (a, b), (c, d) = points
            self.assertGreater((b-z)*(c-x) - (a-x)*(d-z), 0)
        self.assertIn("mesh.SetTriangles(Triangles(b,pos)", SRC)
        self.assertIn("col.triangles=Triangles(b,p)", SRC)
        self.assertIn("Vector3.Cross(ab,ac).sqrMagnitude", SRC)

    def test_skrzydla_i_nawierzchnia(self):
        self.assertIn('szpital ? 69 : 51', SRC)
        self.assertIn('szpital ? 4 : 10', SRC)
        self.assertIn('g.AddComponent<MeshCollider>().sharedMesh=col;', SRC)
        self.assertIn('g.AddComponent<BraxDrzwiSluzb>()', SRC)
        self.assertIn('root.localScale=Vector3.one*K', SRC)
        self.assertIn('!name.StartsWith("Brama • H4"', SRC)
        self.assertTrue((ROOT / "Assets/Mistrzowie/BraxDrzwiSluzb.cs").exists())

    def test_flota_i_karetki(self):
        cars = (ED / "BraxChampionsPojazdyMiasta.cs").read_text()
        park = re.findall(r'x = (\d+[.\d]*)f, z = (\d+[.\d]*)f, yaw = 0f, kmh = \d+f, szer = ([.\d]+)f', cars)
        self.assertEqual(len(park), 6)
        for i, (x, z, width) in enumerate(park):
            if i < 4:
                self.assertAlmostEqual(float(x), 327.46 - i * 7.24)
                self.assertAlmostEqual(float(z), 394.)
                self.assertLess(float(width), 3.62)
            else:
                self.assertAlmostEqual(float(x), 319.132 + (i-4) * 9.364)
                self.assertAlmostEqual(float(z), 585.006)
                self.assertLess(float(width), 4.169)
