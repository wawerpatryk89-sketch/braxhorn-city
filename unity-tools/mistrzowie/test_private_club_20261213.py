"""Fast source/geometry gates for the new T11 room. Not Unity physics or an APK play test."""
import ast
from collections import Counter
import gzip
import hashlib
import json
import math
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
SRC = ROOT / "unity-city/Assets/Source/Mistrzowie/CasinoT11/PrivateClub"
ROOM = (ED / "BraxChampionsCasinoPrivateClub.cs").read_text()
FURNITURE = (ED / "BraxChampionsKasynoPrivateFurniture.cs").read_text()
ACCESS = (RT / "BraxChampionsPrivateAccess.cs").read_text()
OWNER = (ED / "BraxChampionsPrivateOwnerAssets.cs").read_text()


def number(name):
    match = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f?\b", ROOM)
    if not match:
        raise AssertionError("Missing geometry dimension: " + name)
    return float(match.group(1))


class RouteGeometry(unittest.TestCase):
    def test_closed_shelf_covers_door_and_open_shelf_clears_it(self):
        x0, x1 = number("PrivateDoorX0"), number("PrivateDoorX1")
        cabinet_left, cabinet_right = -30 - 3.84 / 2, -30 + 3.84 / 2
        self.assertLessEqual(cabinet_left, x0)
        self.assertGreaterEqual(cabinet_right, x1)
        self.assertGreaterEqual(cabinet_left + number("PrivateSlide") - x1, .10)
        self.assertLessEqual(cabinet_right + number("PrivateSlide"), -25.2)
        self.assertGreaterEqual(x1 - x0, 1.2)

    def test_three_flights_reach_b2_with_walkable_risers_and_headroom(self):
        vip_y = .215 + .032
        floor = number("PrivateFloor")
        flights, steps = number("PrivateFlights"), number("PrivateSteps")
        drop = (vip_y - floor) / flights
        run = number("FlightZ1") - number("FlightZ0")
        self.assertAlmostEqual(run, steps * number("PrivateTread"))
        self.assertLessEqual(drop / steps, .20)
        self.assertLess(math.degrees(math.atan2(drop, run)), 40)
        self.assertAlmostEqual(vip_y - flights * drop, floor)
        lowest_intermediate = vip_y - (flights - 1) * drop
        self.assertGreaterEqual(lowest_intermediate - .14 - floor, 2.7)
        for landing in (number("FlightZ0") - (number("ShaftZ0") + .2), number("ShaftZ1") - .2 - number("FlightZ1")):
            self.assertGreaterEqual(landing + 1e-6, number("FlightWidth"))

    def test_stairwell_and_ceiling_do_not_cut_existing_garage(self):
        self.assertGreater(number("ShaftZ0"), 29.16)  # real B1 retaining wall's rear face
        b2_ceiling_top = number("PrivateFloor") + number("PrivateHeight") + .12
        self.assertLess(b2_ceiling_top, -4.28)        # real B1 floor slab's underside
        self.assertGreater(number("PrivateFloor") * (2.33 / 1.8), -20)  # player's existing below-world rescue
        self.assertLess(number("ShaftZ1"), 44)     # existing rear service road starts here

    def test_terrain_cut_matches_the_real_stairwell(self):
        source = (ROOT / "unity-tools/mistrzowie/legacy_foundation.py").read_text()
        tree = ast.parse(source)
        rect = next(ast.literal_eval(n.value) for n in tree.body if isinstance(n, ast.Assign)
                    and any(isinstance(t, ast.Name) and t.id == "T11_PRIVATE_STAIRS" for t in n.targets))
        self.assertAlmostEqual(rect[0] - 495, number("ShaftX0"))
        self.assertAlmostEqual(rect[1] - 465, number("ShaftZ0"))
        self.assertAlmostEqual(rect[2], number("ShaftX1") - number("ShaftX0"))
        self.assertAlmostEqual(rect[3], number("ShaftZ1") - number("ShaftZ0"))
        zone = next(n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name == "zone")
        self.assertTrue(any("T11_PRIVATE_STAIRS" in ast.unparse(n.test) and
                            any(isinstance(r, ast.Return) and isinstance(r.value, ast.Constant) and r.value.value is None for r in n.body)
                            for n in zone.body if isinstance(n, ast.If)))
        rects = next(n for n in tree.body if isinstance(n, ast.Assign) and any(isinstance(t, ast.Name) and t.id == "rects" for t in n.targets))
        self.assertIn("T11_PRIVATE_STAIRS", ast.unparse(rects.value))

    def test_booth_has_three_sofas_and_stage_is_before_the_table(self):
        block = re.search(r"var sofas = new\[\] \{(.*?)\};", FURNITURE, re.S).group(1)
        sofas = [(float(x), float(z)) for x, z in re.findall(r"new Vector3\((-?[\d.]+)f, floor, (-?[\d.]+)f\)", block)]
        self.assertEqual(len(sofas), 3)
        back, left, right = sofas
        self.assertLess(left[0], back[0]); self.assertGreater(right[0], back[0])
        self.assertAlmostEqual(left[1], right[1]); self.assertGreater(left[1], back[1])
        table = re.search(r'"STOLIK.*?new Vector3\((-?[\d.]+)f, floor(?: \+ [\d.]+f)?, (-?[\d.]+)f\)', FURNITURE).groups()
        stage = re.search(r'"WAWER scena z kurtyną", new Vector3\((-?[\d.]+)f, floor, (-?[\d.]+)f\)', OWNER).groups()
        tx, tz = map(float, table); sx, sz = map(float, stage)
        # Measured supplied small-stage footprint: 2.8656 by 1.50 m, front toward -Z.
        # The former circular placeholder's radius is no longer the room's occupied envelope.
        front = sz - .75
        self.assertAlmostEqual(tx, back[0]); self.assertAlmostEqual(sx, tx)
        self.assertGreater(front - max(z + 2.85 / 2 for x, z in sofas[1:]), .9)
        self.assertGreater(front - (tz + .365), 1.0)
        self.assertGreater((-26.70 - .805) - (sx + 2.8656 / 2), 1.2)
        self.assertGreater(26.5 - (sz + .75), 1.2)  # real entrance aisle behind the stage



class AccessSourceContract(unittest.TestCase):
    def test_motion_cannot_bypass_the_pin_via_old_interaction(self):
        self.assertRegex(ROOM, r"motor\.punkty\s*=\s*new Transform\[0\]")
        self.assertIn("SprawdzKod(wpis, kodSha256, cyfryKodu)", ACCESS)
        rejected = ACCESS.split("if (!SprawdzKod(", 1)[1].split("if (!Zmien(true))", 1)[0]
        self.assertIn("return;", rejected)
        self.assertNotIn("Ustaw(", rejected)
        self.assertIn("Blisko(wyjscie, gracz)", ACCESS)

    def test_pin_configuration_is_exact_length_and_sha256_not_displayed(self):
        digest = re.search(r'kodSha256\s*=\s*"([a-f0-9]+)"', ACCESS).group(1)
        self.assertEqual(len(digest), hashlib.sha256().digest_size * 2)
        self.assertRegex(ACCESS, r"cyfryKodu\s*=\s*8\s*;")
        self.assertIn("new string('●', wpis.Length)", ACCESS)
        self.assertNotRegex(ACCESS, r"Debug\.[A-Za-z]+\([^;]*\bwpis\b")

    def test_shelf_physics_and_bottles_move_together(self):
        vip = (ED / "BraxChampionsKasynoSalonVip.cs").read_text()
        self.assertIn("BraxChampionsAlkohol.Wzdluz(reg,", vip)
        self.assertIn("reg.gameObject.AddComponent<BoxCollider>()", vip)
        self.assertIn("reg.GetComponentsInChildren<Transform>(true)", vip)
        self.assertIn("SetStaticEditorFlags(t.gameObject, 0)", vip)
        self.assertNotIn("W.Kolizja(new Vector3(bx, y + 1.3f", vip)

    def test_b2_seats_start_inactive_and_use_floor_distance(self):
        seat_source = (RT / "BraxChampionsPrivateSeats.cs").read_text()
        self.assertIn("seat.enabled = false; seats.Add(seat)", FURNITURE)
        self.assertIn("Mathf.Abs(player.transform.position.y - seat.surfaceY)", seat_source)
        self.assertIn("seat.surfaceY = seat.transform.position.y", seat_source)


class RealSignMesh(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = json.loads(gzip.decompress((SRC / "HeavenOnEarthSign.bytes").read_bytes()))

    def test_exact_owner_text_and_nominal_scale(self):
        self.assertEqual(self.data["label"], "Braxhorn: heaven on earth")
        self.assertEqual(self.data["lines"], ["Braxhorn:", "heaven on earth"])
        self.assertEqual(self.data["scaleK"], 1)
        self.assertEqual(self.data["frontAxis"], "+Z")
        self.assertTrue(self.data["mirroredForUnity"])

    def test_all_glyphs_are_closed_solid_meshes_with_depth(self):
        count = 0
        for mesh in self.data["meshes"]:
            points = [tuple(round(x, 6) for x in mesh["positions"][i:i+3]) for i in range(0, len(mesh["positions"]), 3)]
            edges, directed = Counter(), Counter()
            self.assertTrue(all(math.isfinite(x) for p in points for x in p))
            self.assertGreater(max(p[2] for p in points) - min(p[2] for p in points), .04)
            for i in range(0, len(mesh["triangles"]), 3):
                tri = [points[index] for index in mesh["triangles"][i:i+3]]
                self.assertEqual(len(set(tri)), 3)
                for a, b in zip(tri, tri[1:]+tri[:1]):
                    edges[tuple(sorted((a, b)))] += 1; directed[a, b] += 1
                count += 1
            self.assertTrue(all(n == 2 for n in edges.values()), "Open or nonmanifold glyph")
            self.assertTrue(all(n == directed[b, a] for (a, b), n in directed.items()), "Inconsistent winding")
        self.assertLess(count, 40000)

    def test_new_runtime_scripts_have_distinct_stable_metas(self):
        guids = []
        for path in [RT / "BraxChampionsPrivateAccess.cs", RT / "BraxChampionsPrivateSeats.cs", ED / "BraxChampionsCasinoPrivateClub.cs", ED / "BraxChampionsKasynoPrivateFurniture.cs", SRC / "HeavenOnEarthSign.bytes"]:
            guids.append(re.search(r"guid: ([a-f0-9]{32})", Path(str(path) + ".meta").read_text()).group(1))
        self.assertEqual(len(guids), len(set(guids)))


if __name__ == "__main__":
    unittest.main()
