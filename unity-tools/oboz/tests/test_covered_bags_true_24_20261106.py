"""Behavioral count contract for physical canopy and bags; no Unity/APK."""
from pathlib import Path
import re
import unittest

ROOT=Path(__file__).resolve().parents[3]
ENV=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozEnvironment.cs").read_text("utf-8")
CAMP=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozCampus.cs").read_text("utf-8")
VAL=(ROOT/"unity-city/Assets/Editor/Oboz/BraxObozValidation.cs").read_text("utf-8")

class CanopyCount(unittest.TestCase):
    def test_bags_for_10_fighters_all_under_actual_roofs(self):
        # Właściciel 1.12, 18:54: obóz na 10 zawodników — 10 worków pod dachem + 4 w pawilonie, bez otwartego rzędu.
        covered=re.search(r"Bags\(-23,\s*-40,\s*true,\s*(\d+)\)",ENV)
        self.assertIsNotNone(covered)
        self.assertIsNone(re.search(r"Bags\(23,\s*-40,\s*false",ENV))
        main_covered=2*int(covered.group(1))
        pavilion=re.search(r"Bags\(12,51,false,(\d+)\);",CAMP)
        self.assertIsNotNone(pavilion)
        pavilion_covered=2*int(pavilion.group(1))
        self.assertIn("foreach(var bag in bags.Skip(first)) covered.Add(bag.transform);",CAMP)
        self.assertEqual(main_covered,10)
        self.assertEqual(main_covered+pavilion_covered,14)
        self.assertIn("scene.coveredBags.Length != 14",VAL)
        self.assertIn("scene.bags.Length != 14",VAL)
