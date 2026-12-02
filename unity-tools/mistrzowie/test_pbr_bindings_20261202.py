"""APK 70 (run 46751787924, 2.12.2026): stage 2 stopped on "Missing restored material or slot:
prom_playground_sandpit_sand _ARM sand_dry_arm.png".

Cause: stage 1 records every texture slot GetTexturePropertyNames lists - which includes slots a material kept from a
former shader - while stage 2 checks each recorded slot with HasProperty. The beach sand (sand_dry) is switched to
Braxhorn/ChampionsPiasek and the playground's sandpit is a copy of it (MaterialFor's shared set for the same Poly Haven
map), so both carry a stale _ARM. Stage 1 must record only the slots the shader has.
"""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BUILD = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsBuild.cs").read_text(encoding="utf-8")


class PbrBindings(unittest.TestCase):
    def test_stage_one_records_only_the_shaders_own_slots(self):
        body = BUILD[BUILD.index("static void VerifyMaterialBindings(bool restored)"):]
        record = body[:body.index("int count = 0;")]
        loop = record[record.index("foreach (var slot in material.GetTexturePropertyNames())"):]
        self.assertLess(loop.index("if (!material.HasProperty(slot)) continue;"), loop.index("rows.Add("))

    def test_stage_two_checks_with_the_same_test(self):
        body = BUILD[BUILD.index("static void VerifyMaterialBindings(bool restored)"):]
        check = body[body.index("int count = 0;"):]
        self.assertIn("!material.HasProperty(fields[1])", check)

    def test_the_sand_that_broke_it_is_still_the_shared_copy(self):
        zones = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPromenadeZones.cs").read_text(encoding="utf-8")
        self.assertTrue(re.search(r'SourceMaterial\("prom_playground_sandpit_sand","coast_sand_02"', zones))
        found = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsFoundation.cs").read_text(encoding="utf-8")
        self.assertIn('materials["sand_dry"]=BraxChampionsPlaza.Piasek(materials["sand_dry"],seaLevel);', found)


if __name__ == "__main__":
    unittest.main()
