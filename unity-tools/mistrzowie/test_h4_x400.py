"""H4 na X400 — model właściciela, import, wymiary i zapis postoju."""
import hashlib
import json
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2] / "unity-city"
H4 = ROOT / "Assets/Braxhorn/H4"
ED = ROOT / "Assets/Editor/Mistrzowie"
PACK = ROOT / "Prywatne/braxhorn-mistrzowie-h4-z935-20261220"
MODEL = "Assets/Braxhorn/H4/Model/BRAXHORN_H4.bxh4"
PARK = (ED / "BraxParkingH4.cs").read_text(encoding="utf-8")


class Holownik(unittest.TestCase):
    def test_paczka_wlasciciela(self):
        m = json.loads((PACK / "manifest.json").read_text())
        self.assertEqual(m["files"][MODEL], "721aab16093966f589d04b347ea72218a339ae2b2712a670e0c3f5706a3aa10f")
        self.assertEqual(len(m["files"]), 11)
        self.assertEqual(len(m["parts"]), 2)
        for part in m["parts"]:
            b = (PACK / part["name"]).read_bytes()
            self.assertEqual(len(b), part["size"])
            self.assertEqual(hashlib.sha256(b).hexdigest(), part["sha256"])
        for path, sha in m["files"].items():
            self.assertTrue(path == MODEL or re.fullmatch(r"Assets/Braxhorn/H4/Audio/\w+\.wav", path))
            self.assertTrue((ROOT / (path + ".meta")).is_file())
            if (ROOT / path).exists():
                self.assertEqual(hashlib.sha256((ROOT / path).read_bytes()).hexdigest(), sha)

    def test_montaz_i_importer(self):
        montaz = Path(__file__).with_name("montaz_wlasciciela.py").read_text()
        for text in (PACK.name, MODEL, "Assets/Braxhorn/H4/Audio/", "Assets/Braxhorn/H4/Model/"):
            self.assertIn(text, montaz)
        importer = H4 / "Editor/H4Importer.cs"
        self.assertIn('ScriptedImporter(4,"bxh4")', importer.read_text())
        guid = re.search(r"^guid: (\w+)", importer.with_suffix(".cs.meta").read_text(), re.M)[1]
        self.assertIn("guid: " + guid, (ROOT / (MODEL + ".meta")).read_text())
        self.assertEqual({p.stem for p in (H4 / "Runtime").glob("*.cs")},
                         {"H4Cargo", "H4Equipment", "H4Motion", "H4Power", "H4Rig", "H4Service"})

    def test_zatoka_dla_zlozonego_h4(self):
        # Obwiednia pojazdu ze złożonym żurawiem we wszystkich LOD, przed skalą świata.
        k = 2.33 / 1.8
        x, z = map(float, re.search(r"X = ([.\d]+)f, Z = ([.\d]+)f", PARK).groups())
        self.assertAlmostEqual(x, 358 - 14)
        self.assertAlmostEqual(z, 425 + 90.534)
        self.assertGreater((min(x - 334.0595, 353.9405 - x) - 8.883 / 2) * k, 1.)
        self.assertGreater((min(z - 511.364, 519.704 - z) - 3.049 / 2) * k, 1.)
        self.assertIn('Find("Nawierzchnia")', PARK)
        self.assertIn('Quaternion.Euler(0f,90f,0f)', PARK)
        self.assertIn("g.transform.localScale = Vector3.one", PARK)
        self.assertIn("BraxSluzbyMM.Policja", PARK)

    def test_tylko_postoj_i_kontrola_po_zapisie(self):
        build = (ED / "BraxChampionsBuildings.cs").read_text()
        self.assertLess(build.index("BraxSluzbyMM.Montuj(false)"), build.index("BraxParkingH4.Postaw"))
        self.assertEqual(build.count("BraxParkingH4.Postaw"), 1)
        self.assertEqual((ED / "BraxChampionsBuild.cs").read_text().count("BraxParkingH4.Sprawdz(scene);"), 2)
        for token in (MODEL, "serwis.enabled = false", "body.isKinematic = true", "body.useGravity = false",
                      "kola.Length != 6", "j < 3", "Opona(kolo, j).bounds.min.y", "MiesciSie(c.bounds)"):
            self.assertIn(token, PARK)
        self.assertNotIn("H4Zone", PARK)
