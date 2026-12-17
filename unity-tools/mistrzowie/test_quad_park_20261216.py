"""Quad Park: verify both exported rigs and the public fleet without the private pack."""
import math
from pathlib import Path
import re
import struct
import unittest
import zlib

ASSETS = Path(__file__).resolve().parents[2] / 'unity-city/Assets'

class QuadPark(unittest.TestCase):
    def check_vehicle(self, vehicle, track, wheelbase, radius):
        source = ASSETS / 'Source/Mistrzowie/QuadPark' / (vehicle + '.bytes')
        data = zlib.decompress(source.read_bytes(), -15)
        self.assertEqual(data[:4], b'BXQ2')
        offset = 4
        counts = [0]*3
        for part in range(6):
            x, y, z = struct.unpack_from('<fff', data, offset)
            offset += 12
            if part >= 2:
                self.assertAlmostEqual(x, (-1 if part%2 == 0 else 1)*track/2, 5)
                self.assertAlmostEqual(y, radius, 5)
                self.assertAlmostEqual(z, (1 if part < 4 else -1)*wheelbase/2, 5)
            for lod in range(3):
                nv, ni = struct.unpack_from('<ii', data, offset)
                self.assertTrue(3 <= nv <= 65534 and 3 <= ni <= 180000 and ni%3 == 0)
                offset += 8
                vertices = struct.iter_unpack('<3f3h2H', data[offset:offset+nv*22])
                self.assertTrue(all(math.isfinite(v) for rec in vertices for v in rec[:3]))
                offset += nv*22
                self.assertLess(max(struct.unpack_from('<%dH' % ni, data, offset)), nv)
                offset += ni*2
                counts[lod] += ni//3
        self.assertEqual(offset, len(data))
        self.assertGreater(counts[0], counts[1])
        self.assertGreater(counts[1], counts[2])

    def test_apex(self):
        self.check_vehicle('apex', .926, 1.32, .299)

    def test_atlas(self):
        self.check_vehicle('atlas', 1.02, 1.414, .332)

    def test_rental_models_as_in_preview(self):
        palette = []
        for file in (ASSETS/'Editor/Mistrzowie/BraxChampionsKlady.cs', Path(__file__).parent/'tor_preview/TorStubs.cs'):
            text = file.read_text('utf-8').split('[] Flota =', 1)[1].split('};',1)[0]
            palette.append(re.findall(r'\("([a-z]+)",\s*"([a-z]+)"', text))
        self.assertEqual(*palette)
        self.assertEqual(len(set(palette[0])), 12)
        for name in ('raptor','rancher','apex','atlas'):
            self.assertEqual(sum(a == name for a, _ in palette[0]), 3)
