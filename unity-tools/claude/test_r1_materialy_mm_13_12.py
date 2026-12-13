"""Zestawy wykończeń R1. Źródła, pakowanie kanałów, integracja importera."""
import ast
import gzip
import json
import re
import struct
import tempfile
import unittest
from pathlib import Path

from PIL import Image

import fetch_osiedle


T = Path(__file__).resolve().parent
R = T.parents[1] / 'unity-city/Assets/Editor/Claude/Region'
BYD = (R / 'BraxBydgoszcz.cs').read_text(encoding='utf-8')
MEBLE = (R / 'BraxRegionMeble.cs').read_text(encoding='utf-8')
KONTROLA = (R / 'BraxR1Wykonczenia.cs').read_text(encoding='utf-8')


def paleta(rejon):
    with gzip.open(T / (rejon + '_bdg/gen/' + rejon + '.bin')) as plik:
        if plik.read(4) != b'BYD2':
            raise ValueError(rejon)
        return json.loads(plik.read(struct.unpack('<I', plik.read(4))[0]))['materialy']


class MaterialyR1(unittest.TestCase):
    def test_murawa_kanaly_bez_utraty_szorstkosci(self):
        with tempfile.TemporaryDirectory() as katalog:
            d = Path(katalog) / 'grass004'
            kolor = Image.new('RGB', (3, 1), (80, 100, 30))
            normalna = Image.new('RGB', (3, 1), (128, 127, 255))
            rough = Image.frombytes('L', kolor.size, bytes([0, 79, 255]))
            ao = Image.frombytes('L', kolor.size, bytes([17, 121, 205]))
            fetch_osiedle.save_set(d, kolor, normalna, rough, None, ao)
            with Image.open(d / 'arm.png') as arm, Image.open(d / 'mg.png') as mg:
                self.assertEqual(arm.getchannel('R').tobytes(), ao.tobytes())
                self.assertEqual(arm.getchannel('G').tobytes(), rough.tobytes())
                self.assertEqual(arm.getchannel('B').tobytes(), bytes(3))
                self.assertEqual(mg.getchannel('A').tobytes(), bytes([255, 176, 0]))
            fetch_osiedle.save_set(d, kolor, normalna, rough, None, None)
            with Image.open(d / 'arm.png') as arm:
                self.assertEqual(arm.getchannel('R').tobytes(), bytes([255] * 3))
            fetch_osiedle.save_set(d.parent / 'inne', kolor, normalna, rough, None, None)
            self.assertFalse((d.parent / 'inne' / 'arm.png').exists())
        self.assertIn('Load(os + "arm.png")', MEBLE)
        self.assertIn('d, nr, arm, 1f / metres', MEBLE)
        self.assertIn('!arm && File.Exists(os + "ao.jpg")', MEBLE)
        self.assertIn('nazwa == "st_murawa" && !BraxR1Wykonczenia.Pelny(mt)', BYD)

    def test_skan_dopiero_po_wczytaniu_trzech_map(self):
        sciana = BYD.split('static Material SkanTynku(', 1)[1].split('static Material Material(', 1)[0]
        self.assertLess(sciana.index('BraxR1Wykonczenia.Pelny(skan)'), sciana.index('d.tex = id'))
        self.assertLess(sciana.index('d.tex = id'), sciana.index('return skan;'))
        self.assertLess(sciana.index('return skan;'), sciana.index('BraxRegionMeble.Tex('))
        self.assertNotIn('granite_tile_04', BYD.split('static string ZapasSkanu(', 1)[1].split('static Material SkanTynku(')[0])
        hala = (R / 'BraxSupermarket.cs').read_text(encoding='utf-8')
        self.assertRegex(hala, r'var mPos = MaterialSklepu\([^;]+"floor_tiles_06", "large_floor_tiles_02"')

    def test_zrodla_palety_i_rezerw(self):
        kod = (T / 'fetch_region.py').read_text(encoding='utf-8')
        znane = set()
        for grupa in ast.parse(kod).body:
            if isinstance(grupa, ast.Assign) and getattr(grupa.targets[0], 'id', '') in (
                    'TEXTURES', 'TEXTURES_DWORZEC', 'TEXTURES_WYSPA', 'TEXTURES_BYDGOSZCZ'):
                znane.update(ast.literal_eval(grupa.value))
        for zrodlo, wynik in re.findall(r'odbarwiona\(report, "(\w+)", "(\w+)"', kod):
            if zrodlo in znane:
                znane.add(wynik)
        for rejon in ('osiedle', 'rynek'):
            p = paleta(rejon)
            pozostale = {k: v['tex'] for k, v in p.items() if v.get('tex') and v['tex'] not in znane}
            self.assertTrue(all(t == 'grass004' and k in ('st_murawa', 'trawa') for k, t in pozostale.items()), pozostale)
        rezerwy = BYD.split('static string ZapasSkanu(', 1)[1].split('static Material SkanTynku(')[0]
        self.assertFalse(set(re.findall(r'"(\w+)"', rezerwy)) - znane)

    def test_panorama_z_aktywnej_sceny_lub_wlaczone_jpg(self):
        for fragment in ('obraz.enabled && obraz.gameObject.activeInHierarchy && obraz.nieboHDR',
                         'if (osobnySektor) return null', 'if (hdr != true)', 'else if (hdr == false)',
                         '"_MaPanorame" : "_R1MaJPG"', '"_NieboTex" : "_R1Panorama"',
                         'm.GetFloat(flaga) > .5f', 'Braxhorn/SzkloFasady', 'm.GetTexture(mapa)'):
            self.assertIn(fragment, KONTROLA)
        for k in ('st_park_posadzka', 'st_murawa', 'st_hol', 'st_schody', '_BRAX_R1_TYNK'):
            self.assertIn('"' + k + '"', KONTROLA)


if __name__ == '__main__':
    unittest.main()
