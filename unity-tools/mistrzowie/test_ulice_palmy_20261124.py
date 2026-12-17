"""Every street of the city lined with thick palms (owner 24.11 00:50: "w każdej drodze, przy drogach, jak są gwiazdy, te
grube palmy ... tylko i wyłącznie grube palmy"; his answers: every street of the city; off the streets - the aquapark, the
hotels, the promenade - mixed as on 10.11 08:48).

legacy_foundation.py: both sides of every XROAD and ZROAD, the owner's thick-trunk palma (variant 0) on the grass 4 m past the
sidewalk (21 m off the axis), every 20 m, clear of the junctions; not on the towers' forecourts nor the arena's front lawn
(their own generators plant there); no tree and no thin palm along a street. The far palms of a long row drop sooner."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "unity-tools/mistrzowie"
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (TOOLS / "legacy_foundation.py").read_text(encoding="utf-8")
FOUND = (ED / "BraxChampionsFoundation.cs").read_text(encoding="utf-8")


class UlicePalmy(unittest.TestCase):
    def test_every_street_both_sides_thick_only(self):
        self.assertIn("STREET_PALM_STEP,STREET_PALM_OFF,STREET_PALM_JUNCTION=20,21,25", SRC)
        self.assertIn(" plant(x,z,'palm',0,'street_grass')", SRC)
        self.assertIn("for x in XROAD:\n for side in (-1,1):\n  for z in range(-70+STREET_PALM_JUNCTION,936,STREET_PALM_STEP):", SRC)
        self.assertIn("   street_palm(x+side*STREET_PALM_OFF,z)", SRC)
        self.assertIn("for zr in ZROAD:\n for side in (-1,1):\n  for x in range(70+STREET_PALM_JUNCTION,1131,STREET_PALM_STEP):", SRC)
        self.assertIn("   street_palm(x,zr+side*STREET_PALM_OFF)", SRC)
        # the old mixed rows (trees west of x 800, the variant alternating) are gone from the streets
        self.assertNotIn("plant(x+side*21,z,'palm' if x>=800 else 'tree',len(plants)%2,'street_grass')", SRC)
        street = [l for l in SRC.splitlines() if "'street_grass'" in l and "plant(" in l]
        self.assertEqual(street, [" plant(x,z,'palm',0,'street_grass')"])

    def test_on_the_grass_past_the_sidewalk(self):
        # the asphalt 10 m off the axis, the sidewalk to 17 m: the trunk 21 m off it, 4 m into the grass (root disk 2 m)
        off = int(re.search(r"STREET_PALM_STEP,STREET_PALM_OFF,STREET_PALM_JUNCTION=(\d+),(\d+),(\d+)", SRC).group(2))
        self.assertGreaterEqual(off - 17, 2 + 1)
        self.assertIn("r=1.5 if band in DESIGNED_BEDS else 2.0", SRC)                  # plant() keeps its grass root disk
        xroad = [int(v) for v in re.search(r"XROAD=\[([^\]]+)\]", SRC).group(1).split(",")]
        zroad = [int(v) for v in re.search(r"ZROAD=\[([^\]]+)\]", SRC).group(1).split(",")]
        self.assertEqual(xroad, [70, 400, 800, 1130])
        self.assertEqual(zroad, [-70, 70, 330, 650, 935])

    def test_not_on_the_forecourts_nor_the_arena_lawn(self):
        self.assertIn("if any(inside((x,z),r) for r in STREET_PALM_SKIP):return", SRC)
        # Exercise the generator's actual filter without running the full terrain build.
        buildings = json.loads((TOOLS / "plan_inventory.json").read_text(encoding="utf-8"))["buildings"]
        planted = []
        scope = {"buildings": buildings, "plant": lambda x, z, *_: planted.append((x, z))}
        inside = SRC[SRC.index("def inside(p,r):"):].split("\n\n", 1)[0]
        start = SRC.index("_TOWERS=")
        code = SRC[start:SRC.index("for x in XROAD:", start)]
        exec(inside + "\n" + code, scope)
        self.assertEqual(len(scope["STREET_PALM_SKIP"]), 9)
        # Both ends of every entrance plaza must be protected, including the two west-facing towers.
        aprons = [(x - 27.5, x + 27.5, 597.5, 633.022) for x in (495, 610, 725)]
        aprons += [(x - 27.5, x + 27.5, 347.012, 437.5) for x in (610, 725)]
        aprons += [(87, 95, 425, 475), (87, 95, 520, 590), (125, 175, 347.012, 360)]
        aprons.append((415, 785, 655, 725))
        for x0, x1, z0, z1 in aprons:
            for x in (x0 + .01, (x0 + x1) / 2, x1 - .01):
                for z in (z0 + .01, (z0 + z1) / 2, z1 - .01):
                    scope["street_palm"](x, z)
        self.assertEqual(planted, [])
        scope["street_palm"](885, 309)
        scope["street_palm"](1109, 175)
        self.assertEqual(planted, [])
        # A free stretch of the same street still receives its palms.
        scope["street_palm"](835, 309)
        self.assertEqual(planted, [(835, 309)])
        # the skip list exists before the rows are planted
        self.assertLess(SRC.index("STREET_PALM_SKIP=["), SRC.index("for x in XROAD:\n for side in (-1,1):\n  for z in range(-70+STREET_PALM_JUNCTION"))

    def test_mixed_off_the_streets(self):
        # the promenade and the plots keep their mixed palms (owner 10.11 08:48 still holds off the streets)
        self.assertIn("for x in range(65,1146,25):plant(x,-115,'palm',len(plants)%2,'promenade_soil')", SRC)

    def test_far_palms_of_a_long_row_drop_sooner(self):
        # 7.12: the same thresholds, now the region's shared ones (BraxMiastoAssety.LodyPalmy) with the far levels' fuller fronds
        self.assertIn('BraxMiastoAssety.LodyPalmy(o,p.band=="street_grass");report.palms++;', FOUND)
        assety = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxMiastoAssety.cs").read_text(encoding="utf-8")
        self.assertIn("public static readonly float[] ProgiPalmy = { .10f, .035f, .008f }, ProgiPalmySzpaler = { .10f, .035f, .012f };", assety)
        self.assertIn("LodyZWezlow(o, szpalerUlicy ? ProgiPalmySzpaler : ProgiPalmy);", assety)
        self.assertIn("o=BraxChampionsModel.Postaw(vegetation,palms[p.variant%palms.Length],p.id+\" Palma \"+p.band,at,p.yaw,1f,false,true);", FOUND)


if __name__ == "__main__":
    unittest.main()
