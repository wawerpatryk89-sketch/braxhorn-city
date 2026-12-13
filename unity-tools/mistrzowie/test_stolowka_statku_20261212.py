"""P&M dining rooms. Measured on the owner's original MSC_Divina_PM and Aurelia_PM models."""
import itertools
import math
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "unity-city/Assets"
EDITOR = ASSETS / "Editor/Mistrzowie"
BUILDER = (EDITOR / "BraxChampionsHarbourStolowka.cs").read_text(encoding="utf-8")
SHIPS = (EDITOR / "BraxChampionsHarbourWycieczkowce02.cs").read_text(encoding="utf-8")
MENU = (ASSETS / "Mistrzowie/BraxStolowkaStatku.cs").read_text(encoding="utf-8")


def layout(index):
    """Read the two coordinate sets in the generator, in original GLB space."""
    def value(name):
        return re.search(rf"{name} = divina \? ([^:]+) : ([^;]+);", BUILDER)[index + 1]

    def sequence(name):
        return [float(v) for v in re.findall(r"-?[\d.]+(?=f)", value(name))]

    count = int(value("przyStole"))
    radius = float(value("promien")[:-1])
    height = float(value("siedzisko")[:-1])
    shift = float(value("przesuniecie")[:-1])
    for x, z in itertools.product(sequence("rzedy"), sequence("kolumny")):
        for i in range(count):
            a = 2 * math.pi * i / count
            yield (x, z), (x + radius * math.cos(a), height, z + radius * math.sin(a)), shift


class Stolowka(unittest.TestCase):
    def test_seats_and_place_settings_on_the_original_furniture(self):
        for idx, (tables, chairs, deck, tabletop, radius, offset) in enumerate([
                (32, 128, 16.20, 16.9975, 1.00, 2.95),
                (10, 60, 5.90, 6.6975, 1.02, 2.60)]):
            positions = list(layout(idx))
            self.assertEqual(len({row[0] for row in positions}), tables)
            self.assertEqual(len({row[1] for row in positions}), chairs)
            for (cx, cz), (x, y, z), shift in positions:
                self.assertAlmostEqual(shift, offset)
                self.assertAlmostEqual(y - deck, .51)
                self.assertAlmostEqual(y + .29 - tabletop, .0025)
                plate = math.hypot(x - cx, z - cz) - .80
                self.assertLess(plate + .188, radius)
                self.assertLess(math.hypot(plate - .192, .232) + .039, radius)
                self.assertGreater(abs(z), 1.85)  # central aisle
        self.assertIn("(srodek + odStolu * promien) * K", BUILDER)
        self.assertIn("Quaternion.LookRotation(-odStolu, Vector3.up)", BUILDER)
        self.assertIn("krzeslo.forward * .80f + krzeslo.up * .29f", MENU)

    def test_both_ships_use_real_seats_and_the_existing_station(self):
        self.assertRegex(SHIPS, r"StolowkaStatku\(root,\s*model,\s*nazwa\)")
        self.assertIn("punkt.AddComponent<BraxSeat>()", BUILDER)
        self.assertIn("punkt.SetActive(false)", BUILDER)
        self.assertIn("BraxChampionsStanowisko.Rejestruj(this, miejsca[i], i)", MENU)
        self.assertIn("IBraxStanowiskoBezKredytu", MENU)
        self.assertIn("BraxChampionsStanowisko.Wstan()", MENU)
        for f in (EDITOR / "BraxChampionsHarbourStolowka.cs.meta", ASSETS / "Mistrzowie/BraxStolowkaStatku.cs.meta"):
            self.assertRegex(f.read_text(), r"guid: [0-9a-f]{32}")

    def test_choose_eat_drink_and_leave(self):
        pack = (ROOT / "unity-tools/mistrzowie/restore_private.py").read_text().split("KIOSK_MODELS=")[1].split("]")[0]
        models = re.findall(r'"(\w+)"', MENU.split("Pliki = ")[1].split(";")[0])
        self.assertEqual(len(set(models)), 3)
        for name in models:
            self.assertIn(repr(name), pack)
        self.assertIn('BraxMiastoAssety.Model("miasto_sklepy", plik)', BUILDER)
        self.assertIn('GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0)', BUILDER)
        for text in ("WODA", "SOK POMARAŃCZOWY", "SOK JABŁKOWY", "ZJEDZ", "WYPIJ"):
            self.assertIn('"' + text + '"', MENU)
        self.assertIn("dania[danie].gameObject.SetActive(false)", MENU)
        self.assertIn("plyn.sharedMaterial = napoje[k]", MENU)
        self.assertIn("plyn.enabled = ubylo < 1f", MENU)
        self.assertLess(MENU.index("if (t < 1f) return;"), MENU.index("energia.Refill()"))
        self.assertIn("nakrycie.gameObject.SetActive(false)", MENU.split("public void Wstal")[1])
        self.assertNotIn("BraxPortfel", MENU)


if __name__ == "__main__":
    unittest.main()
