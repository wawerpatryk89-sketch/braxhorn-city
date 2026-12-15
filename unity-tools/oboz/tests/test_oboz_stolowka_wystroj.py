"""Source geometry in local metres. Does not simulate Unity rendering or physics."""
from pathlib import Path
import re
import unittest


ROOT = Path(__file__).resolve().parents[3]
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"
DECOR = (EDITOR / "BraxObozWnetrze.cs").read_text(encoding="utf8")
ROOF = (EDITOR / "BraxObozCampus.cs").read_text(encoding="utf8")
SHELL = (ROOT / "tools/build_oboz_service_models.py").read_text(encoding="utf8")
CHEF = (ROOT / "unity-city/Assets/Oboz/BraxObozObsluga.cs").read_text(encoding="utf8")


def measures(source, pattern):
    match = re.search(pattern, source)
    if not match:
        raise AssertionError("Missing geometric reference " + pattern)
    return tuple(map(float, match.groups()))


class CanteenMounts(unittest.TestCase):
    def test_print_backs_touch_boards_and_clear_openings(self):
        width, depth = measures(SHELL, r"Builder\('canteen'\);b.shell\(([\d.]+),([\d.]+)\)")
        frame, = measures(DECOR, r"gruboscRamy=([\d.]+)f")
        board, = measures(DECOR, r"odsuniecie=\(gruboscKolizji-([\d.]+)f-gruboscRamy\)\*\.5f")
        self.assertIn("hit.point", DECOR)
        self.assertIn("kierunek*odsuniecie", DECOR)
        photos = re.findall(r"Fotografia\(sala,new Vector3\(([\d.]+)(\*sign|f),[\d.]+f,(-?[\d.]+)f\),"
                            r"(\d+),([\d.]+)f,.*?,mosiadz,grafit,true\)", DECOR)
        self.assertEqual({int(p[3]) for p in photos}, {180, 0, 90})
        self.assertEqual(sum(2 if p[1] == "*sign" else 1 for p in photos), 4)
        for x, _, z, yaw, image_width in photos:
            x, z, yaw = float(x), float(z), int(yaw)
            axis, span, start = {180: (-1, depth, z), 0: (1, depth, z), 90: (1, width, x)}[yaw]
            name = {180: "Front", 0: "Rear", 90: "Wall"}[yaw]
            line = next(s for s in SHELL.splitlines() if "self.box('" + name + " cladding'" in s)
            self.assertIn(str(board).lstrip("0"), line)
            half_width = (float(image_width) + .104) / 2
            if yaw == 180:
                self.assertGreater(abs(x) - half_width, .90 / 2 + .07)  # door jamb
            if yaw == 90:
                self.assertGreater(abs(z) - half_width, 2.6 / 2)  # east sill
            hit = axis * (span - .14) / 2
            ray_length = (hit - start) * axis + .25
            self.assertTrue(0 < ray_length < .50)
            centre = hit + axis * (.14 - board - frame) / 2
            self.assertAlmostEqual(centre + axis * frame / 2, axis * (span - .12) / 2)

    def test_lamp_caps_meet_rails_supported_by_replacement_roof(self):
        eave, = measures(ROOF, r"rise=half\*\.38f,eave=([\d.]+)f")
        down, height = measures(ROOF, r'"Pas dolny wiązara".*?eave-([\d.]+)f,z\).*?width,([\d.]+)f')
        origin, drop, size = measures(DECOR, r"wierzchWiazara=([\d.]+)f-([\d.]+)f\+([\d.]+)f\*\.5f")
        cap, = measures(DECOR, r"Shaft\(1,U\*\.48f,U\*([\d.]+)f,")
        suspension, = measures(DECOR, r"Swiatlo\(new Vector3\(x,wierzchWiazara-([\d.]+)f,z")
        rail_bottom = origin - drop + size / 2
        self.assertAlmostEqual(rail_bottom, eave - down + height / 2)
        self.assertIn("wierzchWiazara+wysokoscBelki*.5f", DECOR)
        self.assertAlmostEqual(cap, suspension)
        self.assertGreater(rail_bottom - suspension - .002 - .16, 2.1)

    def test_brass_sits_on_slats_without_protruding_past_counter(self):
        def panel(name):
            return measures(DECOR, r'"' + name + r'".*?U\*([\d.]+)f-F\*([\d.]+)f,'
                            r'new Vector3\([^,]+,([\d.]+)f,([\d.]+)f\)')
        sy, sz, sh, sd = panel("Lamela")
        by, bz, bh, bd = panel("Listwa mosiężna")
        cy, ch, cd = measures(DECOR, r'"Blat dębowy",p\+U\*([\d.]+)f,new Vector3\([^,]+,([\d.]+)f,([\d.]+)f')
        self.assertAlmostEqual(bz - bd / 2, sz + sd / 2)
        self.assertAlmostEqual(bz + bd / 2, cd / 2)
        self.assertLess(by + bh / 2, min(sy + sh / 2, cy - ch / 2))
        feeder, = measures(CHEF, r"podajnik=new Vector3\([^,]+,([\d.]+)f,")
        floor, = measures(DECOR, r"var p=new Vector3\(-2.14f,([\d.]+)f,3.934f\)")
        self.assertAlmostEqual(feeder, floor + cy + ch / 2)
