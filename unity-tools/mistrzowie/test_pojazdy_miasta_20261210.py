"""MIASTO MISTRZÓW - the city's service vehicles (owner 9.12.2026 22:10-22:11: the police by the police station, two ambulances
by the hospital, the SPKP bus, one taxi at a taxi rank by the beach, all driveable: "Drzwi się muszą otwierać ... Koła się
muszą kręcić, kierownica też się musi kręcić"). Reads files only; never starts Unity, a build or a workflow."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
POJ = (ED / "BraxChampionsPojazdyMiasta.cs").read_text(encoding="utf-8")
NARZ = (ROOT / "unity-tools/mistrzowie/pojazdy/pojazdy_miasta.py").read_text(encoding="utf-8")
DRZWI = (ROOT / "unity-tools/mistrzowie/pojazdy/pojazdy_drzwi.py").read_text(encoding="utf-8")
KLUCZE = ("policja_bx10001", "policja_bx10002", "spkp_bx10003", "ambulans_bx10004", "taxi_bx10005")


class Pojazdy(unittest.TestCase):
    def test_lista_wlasciciela(self):
        pliki = re.findall(r'plik = "(\w+)", nazwa = "([^"]+)", x = ([\d.]+)f, z = ([^,]+), yaw = (-?[\d.]+)f', POJ)
        self.assertEqual([p[0] for p in pliki], ["policja_bx10001", "policja_bx10002", "spkp_bx10003", "ambulans_bx10004",
                                                 "ambulans_bx10004", "taxi_bx10005"])        # two ambulances at least, one taxi
        for k in KLUCZE:
            self.assertIn('"%s": dict(src=' % k, NARZ)
            self.assertIn('"%s":' % k, DRZWI)
        self.assertNotIn("Autobus", POJ.split("public static readonly Pojazd[] Pojazdy")[1].split("};")[0])   # "na razie autobusu nie"

    def test_miejsca(self):
        # the police station 1010..1036, the hospital 850..881 (BraxChampionsSzpitalPolicja), on Z935's kerb (z 925)
        for nazwa, x0, x1 in (("POLICJA", 1010, 1037), ("AMBULANS", 850, 881)):
            for x, z in re.findall(r'nazwa = "%s[^"]*", x = ([\d.]+)f, z = 925f \+ ([\d.]+)f \+ \.3f' % nazwa, POJ):
                self.assertTrue(x0 < float(x) < x1, (nazwa, x))
        self.assertIn('nazwa = "TAXI BX 10005", x = 540.5f, z = -60f + 1.5f, yaw = -90f', POJ)   # E1's taxi lay-by
        sp = (ED / "BraxChampionsSzpitalPolicja.cs").read_text(encoding="utf-8")
        self.assertIn("FrontZ = 918f, SzpitalX0 = 850f, PolicjaX0 = 1010f", sp)
        e1 = (ED / "BraxChampionsE1.cs").read_text(encoding="utf-8")
        self.assertIn("RoadEdgeS=-47f,BayDepth=3.0f,BayX0=-13f,BayX1=23f", e1)

    def test_jezdzi_drzwi_kola_kierownica(self):
        self.assertIn("var car = root.AddComponent<BraxChampionsCar>();", POJ)
        self.assertIn('var kola = new[] { W("Wheel FL"), W("Wheel FR"), W("Wheel RL"), W("Wheel RR") };', POJ)
        self.assertIn("car.rollingWheels = kola; car.steeringWheels = new[] { kola[0], kola[1] };", POJ)
        self.assertIn("car.kierownicaModelu = kier;", POJ)
        self.assertIn("BraxChampionsDrzwiSalonuBuild.Przygotuj(copy.transform, p.plik, false, K);", POJ)
        self.assertIn("car.doorHinge = drzwi.ZawiasKierowcy; drzwi.enabled = false;", POJ)
        ex = (ED / "BraxChampionsExplorer.cs").read_text(encoding="utf-8")
        self.assertIn("BraxChampionsPojazdyMiasta.Generate(rig.transform);", ex)
        self.assertTrue((ED / "BraxChampionsPojazdyMiasta.cs.meta").exists())

    def test_paczka_zaszyfrowana(self):
        pack = ROOT / "unity-city/Prywatne/braxhorn-sklep-pojazdy-miasta-01"
        m = json.loads((pack / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "pojazdy_miasta_01")
        for k in KLUCZE:
            for f in (k + ".glb", k + "_lod1.glb"):
                self.assertIn("pojazdy_miasta_01/" + f, m["files"])
        self.assertEqual(list(pack.rglob("*.glb")), [])                                         # the repository is public
        for p in m["parts"]:
            self.assertTrue((pack / p["name"]).exists())


if __name__ == "__main__":
    unittest.main()
