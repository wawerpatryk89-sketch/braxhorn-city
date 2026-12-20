"""Verify the precise resources the scene builder loads, without requiring Unity."""
import csv
import gzip
import hashlib
from pathlib import Path
import struct
import tempfile
import unittest

import numpy as np
from layout import METRO, METRO_LINE_WAYPOINTS, TRAM_CORNERS, TRAM_STOPS, BUS_STOPS, X_ROADS, Z_ROADS
from meshkit import rounded_route
from transport_mm import export

ASSETS = Path(__file__).resolve().parents[2] / 'unity-city/Assets'
EDITOR = ASSETS / 'Editor/Mistrzowie'
ROOT = ASSETS / 'Mistrzowie/Transport'
DATA = ROOT / 'Dane'
BOARDS = ROOT / 'Plansze'


def manifests(package):
    with (DATA / (package + '.bytes')).open('rb') as f:
        def field():
            size, = struct.unpack('<i', f.read(4))
            return f.read(size).decode('utf8')
        version, n = struct.unpack('<ii', f.read(8))
        if version != 301 or n <= 0:
            raise ValueError(package)
        for _ in range(n):
            fields = [field() for _ in range(5)]
            surfaces = struct.unpack('<7f', f.read(28))
            if not np.isfinite(surfaces).all():
                raise ValueError(fields)
            yield fields
        if f.read(1):
            raise ValueError('Unexpected data in ' + package)


class TransportMM(unittest.TestCase):
    def test_every_mesh_has_valid_indices_uv_and_checksum(self):
        found = set()
        for line in (DATA / 'geoIndex.txt').read_text().splitlines():
            key, block, offset, size = line.split()
            with (DATA / ('geo%03d.bytes' % int(block))).open('rb') as f:
                f.seek(int(offset))
                data = gzip.decompress(f.read(int(size)))
            self.assertNotIn(key, found)
            self.assertEqual(hashlib.sha256(data).hexdigest()[:18], key)
            found.add(key)
            nv, ni = struct.unpack_from('<ii', data)
            self.assertTrue(0 < nv < 65536 and ni > 0 and ni % 3 == 0)
            self.assertEqual(len(data), 8 + 32*nv + 2*ni)
            self.assertTrue(np.isfinite(np.frombuffer(data, '<f4', nv*8, 8)).all())
            self.assertLess(np.frombuffer(data, '<u2', ni, 8 + 32*nv).max(), nv)
        used = set()
        names = ['Wiata','Ulica','Dworzec','Volt','Metro'] + [s['id'] for s in METRO]
        for name in names:
            for group, mat, key, texture, layer in manifests(name):
                used.add(key)
                if texture and mat != 'Stand_D2':
                    self.assertTrue((BOARDS / texture.replace('.webp','.jpg')).is_file(), texture)
                if layer:
                    for suffix in ('_N.png', '_ARM.png'):
                        self.assertTrue((BOARDS / (layer + suffix)).is_file(), layer)
        self.assertEqual(used, found)

    def test_no_parked_model_and_two_visits_to_m1(self):
        builder = (EDITOR / 'BraxChampionsInfrastructure.cs').read_text()
        self.assertNotIn('ChampionsParkedTrain', builder)
        self.assertNotIn('PociagModel(', (EDITOR / 'BraxClaudeMetro.Reuse.cs').read_text())
        self.assertEqual(builder.count('BraxTransportMM.Vehicle(true,Stations)'), 1)
        data = (DATA / 'BraxRouteMetro.bytes').read_bytes()
        version, _, count, number = struct.unpack_from('<ifii', data)
        self.assertEqual(version, 3)
        route = list(struct.iter_unpack('<fffi', data[16+8*count:]))
        self.assertEqual(number, len(route))
        self.assertEqual([s[3] for s in route], [6,5,1,4,3,2,3,4,1,5,6])
        self.assertEqual(route[2][2], route[8][2])
        self.assertTrue(all(end - start >= 20 for start, end, _, _ in route))
        self.assertEqual(route[-1][1], 1200)
        self.assertTrue(all(a[1] < b[0] for a,b in zip(route,route[1:])))

    def test_route_data_matches_both_physical_tracks(self):
        with tempfile.TemporaryDirectory() as tmp:
            metro = rounded_route(METRO_LINE_WAYPOINTS, 60, 3., False)
            tram = rounded_route(TRAM_CORNERS, 25, 1.8, True)
            export(Path(tmp), metro, tram, METRO, TRAM_STOPS)
            for name in ('BraxRouteMetro.bytes','BraxRouteVolt.bytes'):
                self.assertEqual((Path(tmp) / name).read_bytes(), (DATA / name).read_bytes(), name)

    def test_train_shell_and_operating_doors(self):
        metro = list(manifests('Metro'))
        self.assertEqual({g for g,m,h,tx,l in metro if tx=='416db8bcbc60d4.png'}, {'101','102'})
        for pkg, prefix, expected in [('Metro','Drzwi_',8),('Volt','Door_',12)]:
            names = {r[0] for r in manifests(pkg)}
            self.assertEqual(len([s for s in names if s.startswith(prefix) and '_L' in s]), expected)
        self.assertEqual(len({g for g,*_ in metro if g.startswith('Stopien_') and '_L' in g}),4)

    def test_announcement_timing_and_files(self):
        with (DATA / 'Glos.txt').open(encoding='utf-8-sig') as f:
            rows = list(csv.reader(f,delimiter=';'))[1:]
        self.assertEqual(len(rows),57)
        self.assertEqual([r[3] for r in rows if r[4]=='peron'],
                         ['M5','M1','M4','M3','M2','M3','M4','M1','M5','M6'])
        prev = {}
        for start, end, name, stop, channel in rows:
            self.assertTrue(prev.get(channel,0) <= int(start) < int(end) <= 30000)
            prev[channel] = int(end)
            self.assertTrue((ROOT / 'Audio' / (name+'.ogg')).read_bytes().startswith(b'OggS'))

    def test_complete_destination_and_street_boards(self):
        boards = [s[0] for s in TRAM_STOPS] + [s[0]+end for s in BUS_STOPS for end in 'AB']
        boards += ['D2_S'+str(i+1) for i in range(8)] + ['D2_P1','D2_P2']
        boards += ['X'+str(x) for x in X_ROADS] + ['Z'+str(z) for z in Z_ROADS]
        self.assertEqual(len(set(boards)),61)
        for key in boards:
            self.assertTrue((BOARDS / (key+'.png')).is_file(),key)
        for s in METRO:
            ads = {t for g,m,h,t,l in manifests(s['id']) if m.startswith('Plansza  /  ')}
            self.assertEqual(len(ads),4)
        self.assertIn('"metro_M6"', (EDITOR / 'BraxChampionsExplorer.cs').read_text())
