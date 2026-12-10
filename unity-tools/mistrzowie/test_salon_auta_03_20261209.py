"""MIASTO MISTRZÓW — dwa nowe auta BRAXHORN w salonie (właściciel 9.12.2026 22:38: „Samo sprawdzić ten samochód. Bez żadnej
marki. Możemy go zrobić z naszą marką Braxhorn i go wstawić do salonu”; 22:46 „tylko zaś się drzwi otwierają ... Kierownica ma
się kręcić koła, wiadomo, to jest podstawa”)."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SALON = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
CAR = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsCar.cs").read_text(encoding="utf-8")
SPRZ = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsSalonSprzedaz.cs").read_text(encoding="utf-8")
TOOL = (ROOT / "unity-tools/mistrzowie/salon/auta_salonu_03.py").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-salon-auta-03"


class Auta03(unittest.TestCase):
    def test_w_salonie(self):
        self.assertIn('public const string PaczkaAut3 = "pojazdy_salon_03";', SALON)
        self.assertIn('new Auto { plik = "hypergt_bx10018", paczka = PaczkaAut3, nazwa = "BRAXHORN HYPER GT", dlugosc = 4.6f, x = 1070f, z = 294.5f, yaw = -30f,', SALON)
        self.assertIn('new Auto { plik = "grancoupe_bx10019", paczka = PaczkaAut3, nazwa = "BRAXHORN GRAN COUPÉ", dlugosc = 4.73f, x = 1058.6f, z = 282f, yaw = -25f, pietro = true,', SALON)
        self.assertEqual(SALON.count('kola = "Wheel ", opis'), 4)     # 10.12: + VANTA X, R9 SPYDER (auta_salonu_04)
        self.assertIn('case "hypergt_bx10018": return 3900000;', SALON)
        self.assertNotIn("PHOENIX", SALON.upper())                                         # BRAXHORN only

    def test_przygotowanie(self):
        for w in ('"Wheel " + r', '"BX_DoorPivot_" + r', 'wezel("BX_Kierownica"'):
            self.assertIn(w, TOOL)
        self.assertIn("NAPISY = (", TOOL)                                                  # the foreign lettering painted out
        self.assertIn('b.inputs["Emission Strength"].default_value = 0', TOOL)            # nothing glowing

    def test_paczka(self):
        man = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(man["target"], "pojazdy_salon_03")
        for k in ("hypergt_bx10018", "grancoupe_bx10019"):
            self.assertIn("pojazdy_salon_03/%s.glb" % k, man["files"])
            self.assertIn("pojazdy_salon_03/%s_lod1.glb" % k, man["files"])
        for part in man["parts"]:
            self.assertNotEqual((PACK / part["name"]).read_bytes()[:4], b"glTF")           # never in the clear

    def test_kierownica_sie_kreci(self):
        self.assertIn("public Transform kierownicaModelu;", CAR)
        self.assertIn("kierownicaModelu.localRotation = kierownicaModeluSpoczynek * Quaternion.AngleAxis(-steerInput * kierownicaObrot, Vector3.forward);", CAR)
        self.assertIn('if (t.name == "BX_Kierownica") { car.kierownicaModelu = t; break; }', SPRZ)
        self.assertIn("wheel.localRotation = Quaternion.Euler(wheelAngle, 0, 0);", CAR)       # the wheels roll


if __name__ == "__main__":
    unittest.main()
