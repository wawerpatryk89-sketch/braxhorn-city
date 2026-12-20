"""H4 na Z935 — model właściciela, import, wymiary i zapis postoju."""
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
        pola = int(re.search(r"Pola = (\d+);", PARK)[1])
        tyl, koniec = map(float, re.search(r"Tyl = ([.\d]+)f, Koniec = ([.\d]+)f", PARK).groups())
        self.assertEqual(pola, 3)
        self.assertGreater(((koniec - tyl) * pola / 8 - .10 - 8.883) * k / 2, 1.)
        self.assertGreater((6 - 3.049) * k / 2, 1.)
        self.assertIn("PolicjaX0 + 45f", PARK)
        self.assertIn('Find("Parking Policja")', PARK)
        self.assertIn('c.name == "Aleja i miejsca"', PARK)
        self.assertIn('id=="Policja" ? BraxParkingH4.Pola : 0',
                      (ED / "BraxChampionsSzpitalPolicja.cs").read_text())

    def test_tylko_postoj_i_kontrola_po_zapisie(self):
        build = (ED / "BraxChampionsBuildings.cs").read_text()
        self.assertIn("if (Zbudowane != 2)", (ED / "BraxChampionsSzpitalPolicja.cs").read_text())
        self.assertIn("BraxChampionsSzpitalPolicja.Zbuduj(null), true);", build)
        self.assertLess(build.index("BraxChampionsSzpitalPolicja.Zbuduj"), build.index("BraxParkingH4.Postaw"))
        self.assertEqual(build.count("BraxParkingH4.Postaw"), 1)
        self.assertEqual((ED / "BraxChampionsBuild.cs").read_text().count("BraxParkingH4.Sprawdz(scene);"), 2)
        for token in (MODEL, "serwis.enabled = false", "body.isKinematic = true", "body.useGravity = false",
                      "kola.Length != 6", "j < 3", "Opona(kolo, j).bounds.min.y", "MiesciSie(c.bounds)"):
            self.assertIn(token, PARK)
        self.assertNotIn("H4Zone", PARK)
