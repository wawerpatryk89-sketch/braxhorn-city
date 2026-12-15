"""Analytic bench layout, in authoring metres. Unity NavMesh, collider
hits and the actual seated skeletons are checked separately in the editor.
"""
from itertools import combinations
from math import cos, dist, hypot, pi, sin
from pathlib import Path
import re
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city" / "Assets"
EDITOR = ASSETS / "Editor" / "Oboz"
LOGS = (EDITOR / "BraxObozCampfireSupport.cs").read_text(encoding="utf8").split("void CampfireLogBenches")[1]
DAY = (ASSETS / "Oboz" / "BraxObozTrenerDzien.cs").read_text(encoding="utf8")


def measures(source, pattern):
    match = re.search(pattern, source)
    if not match:
        raise AssertionError("Missing geometry " + pattern)
    return tuple(map(float, match.groups()))


def point(angle, radius, along):
    return (radius*cos(angle) - along*sin(angle), radius*sin(angle) + along*cos(angle))


class CampfireBenches(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.orbit, = measures(LOGS, r"centre=radial\*([.\d]+)f")
        cls.half, cls.radius = measures(LOGS, r"centre\+tangent\*([.\d]+)f\+Vector3.up\*centreY,([.\d]+)f,wood")
        cls.clearance, = measures(LOGS, r"local-radial\*([.\d]+)f")
        cls.pair_a, cls.pair_b, lo, hi = measures(
            LOGS, r"number==(\d+)\|\|number==(\d+)\?new\[\]\{(-[.\d]+)f,([.\d]+)f\}")
        cls.count, = measures(LOGS, r"for\(int i=0;i<(\d+);i\+\+\)")
        cls.count = int(cls.count)
        divisor, = measures(LOGS, r"number\*Mathf.PI/([.\d]+)f")
        cls.angles = [i * pi / divisor for i in range(cls.count)]
        cls.seats = []
        for i, angle in enumerate(cls.angles):
            for offset in ([lo, hi] if i in (cls.pair_a, cls.pair_b) else [0]):
                cls.seats.append((point(angle, cls.orbit, offset),
                                  point(angle, cls.orbit - cls.clearance, offset), offset))

    def test_diagonal_roll_and_both_contacts(self):
        height, = measures(LOGS, r"targetTop=centreFloor.point.y\+([.\d]+)f\*K")
        joint, = measures(LOGS, r"topY=\(underside.point.y-bench.position.y\)/K\+([.\d]+)f")
        foot, = measures(LOGS, r"supports=new\[\]\{centre-tangent\*([.\d]+)f")
        # A rotated box has two nonzero vertical projections on the four
        # diagonals. Measuring the actual crown removes the resulting gap.
        defect = [self.radius * (abs(sin(a)) + abs(cos(a)) - 1) for a in self.angles]
        self.assertEqual(sum(err > joint for err in defect), 4)
        self.assertAlmostEqual(max(defect) - joint, .04627417, places=6)
        self.assertIn("Quaternion.LookRotation(Vector3.up,tangent)", LOGS)
        self.assertIn("targetTop-crown.point.y", LOGS)
        self.assertIn("out var underside", LOGS)
        self.assertIn("contact.point.y-targetTop", LOGS)
        self.assertAlmostEqual(height, .45)
        self.assertAlmostEqual(height - 2*self.radius + joint, .15)
        self.assertGreater(self.half - foot, self.radius)
        # Allow either end to lie on the 2 cm forest-arena surface.
        for top_floor in (0, .02):
            bottom = top_floor + height - 2*self.radius
            for end_floor in (0, .02):
                self.assertGreaterEqual(bottom + joint - end_floor, .13 - 1e-6)
                self.assertLess(abs(top_floor + height - end_floor - .45), .03)
        env = (EDITOR / "BraxObozEnvironment.cs").read_text(encoding="utf8")
        self.assertLess(env.index("BraxObozNowe.Buduj(root)"), env.index("CampfireFromOriginalRocks();"))

    def test_ten_seats_and_independent_standing_capsules(self):
        self.assertEqual((self.count, len(self.seats), self.half * 2), (8, 10, 2.10))
        self.assertIn("slot=number+(number>0?1:0)+(number>4?1:0)", LOGS)
        self.assertIn("var forward=camp.position-contact.point", LOGS)
        self.assertAlmostEqual(min(dist(a[0], b[0]) for a,b in combinations(self.seats, 2)), 1.04)
        self.assertAlmostEqual(min(dist(a[1], b[1]) for a,b in combinations(self.seats, 2)), 1.04)
        motion = (ASSETS / "Oboz" / "BraxObozLigaZajecia.cs").read_text(encoding="utf8")
        body, = measures(motion, r"float radius = ([.\d]+)f \* K;")
        for seat, stand, offset in self.seats:
            self.assertGreaterEqual(hypot(*seat), 5 - 1e-6)
            self.assertGreaterEqual(hypot(*stand), 4.2)
            self.assertGreater(self.half - abs(offset), body)
            self.assertGreater(dist(seat, stand) - self.radius, body + .12)
            # Both feet face the centre. Allow for convergence at paired places.
            self.assertGreater(self.orbit / hypot(*seat), .99)
        for a, b in combinations(self.seats, 2):
            self.assertGreater(dist(a[1], b[1]) - 2*.12, 2*body)

    def test_coach_walks_between_logs(self):
        entry = measures(DAY, r"ogien\+new Vector3\(([.\d]+)f,0f,([.\d]+)f\)\*K")
        stop = measures(DAY, r"var p=ogien\+new Vector3\(([.\d]+)f,0f,([.\d]+)f\)\*K")
        for step in range(101):
            x,z = [a + (b-a)*step/100 for a,b in zip(entry,stop)]
            for angle in self.angles:
                normal = x*cos(angle) + z*sin(angle) - self.orbit
                tangent = max(0, abs(z*cos(angle) - x*sin(angle)) - self.half)
                self.assertGreater(hypot(normal, tangent), self.radius + .30)
            for seat, stand, _ in self.seats:
                self.assertGreater(min(dist((x,z), seat), dist((x,z), stand)), .70)

    def test_editor_observes_legs_and_two_route_segments_per_athlete(self):
        nav = (EDITOR / "BraxObozTrainingSetup.cs").read_text(encoding="utf8")
        pose = (EDITOR / "BraxObozDayReview.cs").read_text(encoding="utf8")
        self.assertIn("BraxObozTrener.PunktPoPosilku(meal.podejscie,seat.numer)", nav)
        self.assertIn("b.domek*2+b.numer==seat.numer", nav)
        self.assertIn("evening.Count!=20", nav)
        self.assertIn("route.complete=found&&path.status==NavMeshPathStatus.PathComplete", nav)
        self.assertIn("offset.y < .085f", pose)
        self.assertIn('motion.Kosc(side == 0 ? "LeftToeBase" : "RightToeBase")', pose)
        self.assertIn('feet.TryGetSolePosition', pose)
        self.assertIn("at.y - floor.point.y", pose)
