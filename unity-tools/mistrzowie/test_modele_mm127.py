"""Poprawa zapisu modeli MM127 przed Unity (#136, 22.12.2026)."""
import copy
import io
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import modele_mm127 as m

ROOT = Path(__file__).resolve().parents[2]


def glb(path, js, dane=b'SIATKA00'):
    js = copy.deepcopy(js)
    js.setdefault('asset', {'version': '2.0'})
    js['buffers'] = [{'byteLength': len(dane)}]
    m.zapisz(path, js, bytearray(dane))


class Modele(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.plik = Path(tmp.name)/'model.glb'

    def dwa_razy(self, nazwa='x'):
        wynik = m.popraw(self.plik, nazwa)
        po = self.plik.read_bytes()
        self.assertFalse(any(m.popraw(self.plik, nazwa).values()))
        self.assertEqual(self.plik.read_bytes(), po)
        return wynik, *m.czytaj(self.plik)

    def test_webp_becomes_png_with_the_same_pixels_and_meshes_stay_in_place(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest('bez Pillow')
        im = Image.new('RGBA', (5, 3), (10, 200, 30, 90))
        im.putpixel((2, 1), (250, 1, 2, 255))
        buf = io.BytesIO()
        im.save(buf, 'WEBP', lossless=True, exact=True)
        siatka = b'SIATKA00'
        glb(self.plik, {'extensionsUsed': ['KHR_materials_clearcoat', m.WEBP], 'extensionsRequired': [m.WEBP],
                        'textures': [{'sampler': 0, 'extensions': {m.WEBP: {'source': 0}}}],
                        'images': [{'mimeType': 'image/webp', 'bufferView': 1, 'name': 'woda'}],
                        'bufferViews': [{'buffer': 0, 'byteLength': 8},
                                        {'buffer': 0, 'byteOffset': 8, 'byteLength': len(buf.getvalue())}]}, siatka+buf.getvalue())
        wynik, js, dane = self.dwa_razy()
        self.assertEqual(wynik['webp'], 1)
        self.assertNotIn('extensionsRequired', js)
        self.assertEqual(js['extensionsUsed'], ['KHR_materials_clearcoat'])
        self.assertEqual(js['textures'], [{'sampler': 0, 'source': 0}])
        self.assertEqual(js['images'], [{'mimeType': 'image/png', 'bufferView': 1, 'name': 'woda'}])
        self.assertEqual((bytes(dane[:8]), js['bufferViews'][0]), (siatka, {'buffer': 0, 'byteLength': 8}))
        v = js['bufferViews'][1]
        with Image.open(io.BytesIO(bytes(dane[v['byteOffset']:v['byteOffset']+v['byteLength']]))) as png:
            self.assertEqual((png.format, png.size, png.tobytes()), ('PNG', im.size, im.tobytes()))

    def test_bar_gets_the_shared_maps_and_a_missing_or_other_map_stops(self):
        try:
            from PIL import Image
        except ImportError:
            self.skipTest('bez Pillow')
        def jpg(rozmiar, kolor):
            buf = io.BytesIO()
            Image.new('RGB', rozmiar, kolor).save(buf, 'JPEG', quality=95)
            return buf.getvalue()
        zaslepka = jpg((1, 1), (120, 80, 40))
        js0 = {'images': [{'uri': '../../maps/teak.jpg', 'mimeType': 'image/jpeg', 'bufferView': 1, 'name': 'teak.jpg'}],
               'bufferViews': [{'buffer': 0, 'byteLength': 8}, {'buffer': 0, 'byteOffset': 8, 'byteLength': len(zaslepka)}]}
        self.plik = self.plik.parent/'BarFala/Fala.glb'
        self.plik.parent.mkdir()
        glb(self.plik, js0, b'SIATKA00'+zaslepka)
        with self.assertRaisesRegex(ValueError, 'brak wspólnej mapy'):
            m.popraw(self.plik, 'x')
        mapa = self.plik.parent.parent/'RS_Play/maps/teak.jpg'
        mapa.parent.mkdir(parents=True)
        mapa.write_bytes(jpg((8, 8), (122, 79, 41)))
        with self.assertRaisesRegex(ValueError, 'nie pasuje do modelu'):
            m.popraw(self.plik, 'x')
        mapa.write_bytes(jpg((512, 512), (122, 79, 41)))
        wynik, js, dane = self.dwa_razy()
        self.assertEqual((wynik['mapy'], js['images']), (1, [{'uri': '../RS_Play/maps/teak.jpg', 'mimeType': 'image/jpeg', 'name': 'teak.jpg'}]))
        self.assertEqual((bytes(dane[:8]), js['bufferViews']), (b'SIATKA00', js0['bufferViews']))

    def test_uv_sets_are_swapped_only_on_primitives_of_that_material(self):
        uv = {'POSITION': 0, 'TEXCOORD_0': 1, 'TEXCOORD_1': 2, 'TEXCOORD_2': 3, 'TEXCOORD_3': 4}
        glb(self.plik, {'materials': [{'pbrMetallicRoughness': {'baseColorTexture': {'index': 0, 'texCoord': 3}}},
                                      {'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}},
                                       'emissiveTexture': {'index': 1, 'texCoord': 2}},
                                      {'normalTexture': {'index': 0, 'texCoord': 1}}],
                        'meshes': [{'primitives': [{'attributes': uv, 'material': i} for i in (0, 1, 2)]}]})
        wynik, js, _ = self.dwa_razy()
        self.assertEqual(wynik['uv'], 2)
        a, b, c = [p['attributes'] for p in js['meshes'][0]['primitives']]
        self.assertEqual((a['TEXCOORD_0'], a['TEXCOORD_3']), (4, 1))
        self.assertEqual((b['TEXCOORD_0'], b['TEXCOORD_1'], b['TEXCOORD_2']), (1, 3, 2))
        self.assertEqual(c, uv)
        self.assertEqual(js['materials'][0]['pbrMetallicRoughness']['baseColorTexture']['texCoord'], 0)
        self.assertEqual(js['materials'][1]['emissiveTexture']['texCoord'], 1)
        self.assertEqual({len(p['attributes']) for p in js['meshes'][0]['primitives']}, {5})

    def test_station_keeps_its_root_name_under_one_new_node(self):
        js0 = {'scenes': [{'nodes': [0]}], 'nodes': [{'name': m.KORZEN, 'children': [1]}, {'name': 'Wjazd', 'translation': [39.25, 0, 0]}]}
        glb(self.plik, js0)
        wynik, js, _ = self.dwa_razy(m.STACJA)
        self.assertEqual((wynik['korzen'], js['scenes'][0]['nodes'], js['nodes'][2]), (1, [2], {'name': 'Stacja', 'children': [0]}))
        self.assertEqual(js['nodes'][:2], js0['nodes'])

    def test_image_library_is_installed_once_when_the_machine_has_none(self):
        # #137 stopped in source-tests: the packs are restored there before any pip step.
        obraz, brak = object(), [ImportError('No module named PIL')]
        def wczytaj(nazwa):
            self.assertEqual(nazwa, 'PIL.Image')
            if brak:
                raise brak.pop()
            return obraz
        with patch.object(m.importlib, 'import_module', side_effect=wczytaj), patch.object(m.subprocess, 'run') as pip:
            self.assertIs(m.pillow(), obraz)
            self.assertIs(m.pillow(), obraz)
        self.assertEqual(pip.call_count, 1)
        self.assertEqual(pip.call_args.args[0][-1], 'pillow==11.3.0')
        self.assertTrue(pip.call_args.kwargs['check'])
        self.assertIn(m.PILLOW, (ROOT/'.github/workflows/mistrzowie-apk.yml').read_text(encoding='utf-8'))

    def test_the_owner_packs_are_prepared_on_every_way_into_unity(self):
        self.assertIn('modele_mm127.prepare(project)', (ROOT/'unity-tools/mistrzowie/montaz_wlasciciela.py').read_text(encoding='utf-8'))
        for nazwa in m.PLIKI:
            self.assertTrue((ROOT/'unity-city'/(nazwa+'.meta')).is_file(), nazwa)


if __name__ == '__main__':
    unittest.main()
