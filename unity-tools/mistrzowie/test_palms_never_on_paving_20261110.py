"""Owner 10.11 12:39 (APK 37): "Palma na chodniku", "palma w kostce rośnie". Gates for every tree placement source."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"


class PalmsNeverOnPaving(unittest.TestCase):
    def test_foundation_root_disk_and_generator_frontage(self):
        src = (TOOLS / "legacy_foundation.py").read_text(encoding="utf-8")
        self.assertIn("r=1.5 if band in DESIGNED_BEDS else 2.0", src)
        self.assertIn("for k in range(8)]", src)                         # 8 directions, not 4
        self.assertIn("if any(inside((x,z),r) for r in GENERATOR_FRONTAGE):return", src)
        self.assertIn("GENERATOR_FRONTAGE=[(1030-16-2.5,710-43.2-2.5,32+5,13.2+5)]", src)   # hotel drop-off + fountains
        # the frontage list is defined before the first plant() call
        self.assertLess(src.index("GENERATOR_FRONTAGE=["), src.index("for x,z in PALM_BEDS:plant("))

    def test_casino_flora_stands_in_its_planters(self):
        casino = (ED / "BraxChampionsCasinoT11.cs").read_text(encoding="utf-8")
        flora=(ED / "BraxChampionsWawerFlora.cs").read_text(encoding="utf-8")
        self.assertNotIn('Model("miasto_palmy"',casino)
        self.assertIn("ZielenT11();",casino)
        palms = re.search(r"foreach\(var at in new\[\]\{(.*?)\}\)\s*\{\s*float yaw=", flora, re.S).group(1)
        spots = [(float(a), float(b)) for a, b in re.findall(r"Vector2\((-?[\d.]+)f?,(-?[\d.]+)\)", palms)]
        planters = {(-43, -32), (37.6, -32), (-43, 33), (43, 33), (-26, -33), (26, -33)}
        self.assertEqual(set(spots), planters)
        self.assertIn('Roslina("Strelitzia",at.x,.818f,at.y,yaw,1.02f)',flora)          # on the lawn bed, not the stone apron (.22)
        self.assertIn('"Planter lawn bed"', casino)

    def test_trunk_not_model_origin_on_the_spot(self):
        # owner 10.11 15:17-15:18 ("uważaj na te palmy ... na chodnikach", "na bank ... na 100%"): Postaw puts the model
        # origin on the spot; a leaning palm's origin is not under its trunk. Every region palm is moved trunk-on-spot.
        helper = (ED / "BraxChampionsPalmTrunk.cs").read_text(encoding="utf-8")
        self.assertIn("if (p.y < minY + .6f) { s += p; n++; }", helper)
        self.assertIn('t.name.EndsWith("_LOD0")', helper)
        sites = {"BraxChampionsFoundation.cs": ("BraxChampionsPalmTrunk.OnSpot(o,at);", 1),
                 "BraxChampionsApartments.cs": ("BraxChampionsPalmTrunk.OnSpot(o,world);", 1),
                 "BraxChampionsArenaFront.cs": ("BraxChampionsPalmTrunk.OnSpot(instance,world);", 2),
                 "BraxChampionsCasinoT11.cs": ("BraxChampionsPalmTrunk.OnSpot(instance,location);", 0)}
        for name, (call, n) in sites.items():
            src = (ED / name).read_text(encoding="utf-8")
            self.assertEqual(src.count(call), n, name)
            # every Postaw of a palm in the file is followed by the trunk alignment
            self.assertEqual(len(re.findall(r"Postaw\([^;]*palm", src, re.I)), n, name)
        found = (ED / "BraxChampionsFoundation.cs").read_text(encoding="utf-8")
        self.assertLess(found.index("BraxChampionsPalmTrunk.Reset();"), found.index("BraxChampionsPalmTrunk.OnSpot(o,at);"))
        for proj in ("apartments_preview", "arena_preview", "casino_preview"):
            self.assertIn("BraxChampionsPalmTrunk.cs", (TOOLS / proj / (proj + ".csproj")).read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
