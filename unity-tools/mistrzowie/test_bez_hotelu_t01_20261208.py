"""Właściciel 8.12.2026 22:03: "Ten hotel Braxton to w ogóle nam potrzebny jest? Za dużo tych hoteli. Hotel mamy jeden konkretny.
Do tego mamy apartamenty, domki."; 22:10: "Usuń hotel" i "Bank".

Pilnowane: wieża T01 HOTEL BRAXHORN (sama bryła 150 m bez środka) i jej napis BRAXHORN HOTEL nie są już budowane; z zewnętrznych
brył zostaje tylko arena A1; działka T01 w planie to bank z kantorem (wolna do jego budowy)."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
EXT = (TOOLS / "build_exteriors.py").read_text(encoding="utf-8")
SIGNS = (TOOLS / "build_signs.py").read_text(encoding="utf-8")
BUD = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuildings.cs").read_text(encoding="utf-8")
MAPA = (TOOLS / "mapa_miasta.py").read_text(encoding="utf-8")


class BezHotelu(unittest.TestCase):
    def test_bez_wiezy_hotelu(self):
        self.assertNotIn("def hotel(", EXT)
        self.assertNotIn("'T01'", EXT)
        self.assertIn("for id,builder,sign,anchor,yaw in [('A1',arena,'BRAXHORN_arena',[0,12.1,-59.16],180)]:", EXT)
        self.assertIn("d.buildings.Length!=1", BUD)
        self.assertNotIn("d.buildings.Length!=2", BUD)

    def test_bez_napisu_hotelu(self):
        self.assertIn("catalog=[build('BRAXHORN',service) for service in ['arena']]", SIGNS)

    def test_dzialka_dla_banku(self):
        t01 = next(b for b in json.loads((TOOLS / "plan_inventory.json").read_text(encoding="utf-8"))["buildings"] if b["id"] == "T01")
        self.assertEqual((t01["name"], t01["kind"]), ("BANK BRAXHORN + KANTOR", "bank"))
        self.assertEqual((t01["x"], t01["z"], t01["w"], t01["d"]), (885, 815, 120, 110))     # the same plot
        self.assertIn("SKORUPA = []", MAPA)
        self.assertNotIn("\"T01\"", MAPA.split("WOLNE = ")[1].split("\n")[0])


if __name__ == "__main__":
    unittest.main()
