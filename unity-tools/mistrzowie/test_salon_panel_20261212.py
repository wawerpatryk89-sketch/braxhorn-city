"""The right of the showroom controls crosses the white wall on a wide phone (film 13146).
The original round panel needs an opaque stretchable middle underneath its labels."""
from pathlib import Path
import re
import unittest

ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets"
GUI = (ASSETS / "Claude/BraxGui.cs").read_text(encoding="utf-8")
KONF = (ASSETS / "Mistrzowie/BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")
UI = (ASSETS / "Mistrzowie/BraxChampionsStanowisko.cs").read_text(encoding="utf-8")


class Panel(unittest.TestCase):
    def test_round_background_stretches_across_the_label(self):
        self.assertIn("int n = p * 2 + 2;", GUI)
        border = re.search(r"border = new RectOffset\(([^)]+)\)", GUI).group(1)
        self.assertEqual(border.split(", "), ["p"] * 4)
        for p in range(2, 97):
            n = 2 * p + 2
            self.assertEqual(n - p - p, 2)
            for x in (p, p + 1):
                # SDF of the filled centre, in pixels, before the original GUI tint.
                q = abs(x + .5 - n * .5) - (n * .5 - p)
                self.assertGreaterEqual(.5 - (q - p), 1)
        self.assertIn("BraxGui.Zaokraglony(dol, s * .03f, Szklo)", UI)
        self.assertIn("BraxGui.Zaokraglony(r, pr, c)", UI)

    def test_doors_and_price_stay_inside_safe_area(self):
        self.assertIn("float ax = r.xMax - akcje - p;", KONF)
        self.assertIn("new Rect(ax + spojrz + p, y, szerDrzwi, h)", KONF)
        self.assertIn("new Rect(ax, y2, akcje, h)", KONF)
        for width, height, left, right in [(2400, 1080, 110, 0), (2400, 1080, 0, 110),
                                            (1920, 1080, 0, 0), (1280, 720, 48, 48), (1024, 768, 0, 0)]:
            s = min(width, height)
            m, p = .024 * s, max(3, s * .009)
            w = width - left - right - 2 * m
            actions = max(.36 * s, min(w * .24, w * .32))
            ax = left + m + w - actions - p
            view = (actions - p) * .48
            for x, size in ((ax + view + p, actions - view - p), (ax, actions)):
                self.assertGreater(size, 0)
                self.assertGreater(x, left + m)
                self.assertLess(x + size, width - right - m)


if __name__ == "__main__":
    unittest.main()
