import itertools
import json
from pathlib import Path
import unittest


class PadCapacity(unittest.TestCase):
    def test_packed_pair_slots_are_inside_separate_surfaces(self):
        points = Path(__file__).resolve().parents[1] / 'nowe/gen/punkty_gra.json'
        actions = {a['id']: a for a in json.loads(points.read_text())['akcje']}
        origin = actions['zadania/tarcze']['pos']
        centres = [actions[f'zadania/tarcze/para_{i}']['pos'] for i in range(1, 6)]
        self.assertEqual(origin, [16, 0, -54])
        for x, y, z in centres:
            self.assertLessEqual(abs(x-origin[0])+3.1, 12.5)
            self.assertLessEqual(abs(z-origin[2])+3.1, 7.5)
            self.assertAlmostEqual(y, .22)
        for a,b in itertools.combinations(centres, 2):
            self.assertGreaterEqual(max(abs(a[0]-b[0]),abs(a[2]-b[2]))-6.2, 1.19999)
        for role in ('nyxa','brax'):
            pos = actions['zadania/tarcze/'+role]['pos']
            self.assertLess(abs(pos[0]-centres[0][0]),3)
            self.assertLess(abs(pos[2]-centres[0][2]),3)
