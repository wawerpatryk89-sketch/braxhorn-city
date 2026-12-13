"""Regression checks for the Android R1 original-source upgrade; no network."""
import hashlib
import io
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from PIL import Image
import fetch_assets as assets


def image_bytes(size):
    output = io.BytesIO()
    Image.new('RGB', size, (70, 80, 90)).save(output, format='PNG')
    return output.getvalue()


def source_spec(url, data, dimensions=None):
    spec = {'url': url, 'size': len(data), 'md5': hashlib.md5(data).hexdigest(),
            'sha256': hashlib.sha256(data).hexdigest()}
    if dimensions:
        spec['dimensions'] = list(dimensions)
    return spec


class OriginalSourceTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        for name, value in (('ROOT', self.root), ('TEXTURES', self.root / 'Textures'),
                            ('MODELS', self.root / 'Models'), ('RECEIPT', [])):
            context = patch.object(assets, name, value)
            context.start()
            self.addCleanup(context.stop)

    def test_shared_workflows_keep_their_existing_profile(self):
        for flag in ('', '0'):
            with self.subTest(flag=flag), patch.dict(os.environ, {'BRAXHORN_R1_SOURCE_2K': flag}):
                self.assertEqual(assets.source_profile(), ('1k', None))

    def test_r1_profile_requires_reviewed_originals_for_all_four_assets(self):
        with patch.dict(os.environ, {'BRAXHORN_R1_SOURCE_2K': '1'}):
            size, review = assets.source_profile()
        self.assertEqual(size, '2k')
        self.assertEqual(set(review['assets']), {'fabric_leather_01', 'fine_grained_wood',
                                               'rubber_tiles', 'hanging_industrial_lamp'})
        maps = [spec for asset in review['assets'].values() for spec in asset['files'].values()
                if spec.get('dimensions')]
        self.assertEqual(len(maps), 14)
        self.assertTrue(all(spec['dimensions'] == [2048, 2048] for spec in maps))

    def test_maps_keep_original_bytes_and_record_actual_dimensions(self):
        data = image_bytes((2048, 2048))
        api, files, downloads = {}, {}, {}
        for channel, suffix, ext in (('Diffuse', 'Albedo', 'jpg'), ('nor_gl', 'Normal', 'png'),
                                     ('arm', 'ARM', 'jpg')):
            name = 'Leather' + suffix + '.' + ext
            spec = source_spec('https://example.invalid/' + name, data, (2048, 2048))
            api[channel] = {'2k': {ext: spec}}
            files[name] = spec
            downloads[spec['url']] = data
        downloads['https://api.polyhaven.com/files/fabric_leather_01'] = json.dumps(api).encode()
        review = {'assets': {'fabric_leather_01': {'files': files}}}
        with patch.object(assets, 'fetch', side_effect=downloads.__getitem__):
            assets.polyhaven_maps('fabric_leather_01', 'Leather', '2k', 'Poly Haven', review)
        for name in files:
            self.assertEqual((assets.TEXTURES / name).read_bytes(), data)
        self.assertEqual([item['source_dimensions'] for item in assets.RECEIPT], [[2048, 2048]] * 3)

    def test_missing_2k_source_never_falls_back_to_1k(self):
        api = {'Diffuse': {'1k': {'jpg': {'url': '1k'}}}}
        with patch.object(assets, 'fetch', return_value=json.dumps(api).encode()) as fetch:
            with self.assertRaises(KeyError):
                assets.polyhaven_maps('fabric_leather_01', 'Leather', '2k', 'Poly Haven')
        self.assertEqual(fetch.call_count, 1)
        self.assertFalse(assets.TEXTURES.exists())

    def test_changed_api_source_cannot_replace_the_reviewed_original(self):
        spec = source_spec('https://example.invalid/original.png', b'original')
        review = {'assets': {'asset': {'files': {'image.png': spec}}}}
        for key, value in (('url', 'https://example.invalid/replacement.png'), ('md5', 'changed'), ('size', 999)):
            with self.subTest(key=key), self.assertRaisesRegex(RuntimeError, 'source changed'):
                assets.reviewed_polyhaven_spec('asset', 'image.png', {**spec, key: value}, review)

    def test_wrong_dimensions_are_rejected_before_writing(self):
        data = image_bytes((1024, 1024))
        spec = source_spec('https://example.invalid/image.png', data, (2048, 2048))
        destination = assets.TEXTURES / 'image.png'
        with patch.object(assets, 'fetch', return_value=data):
            with self.assertRaisesRegex(RuntimeError, 'expected 2K image'):
                assets.save_source(spec, destination, 'source', 'author', 'license')
        self.assertFalse(destination.exists())
        self.assertEqual(assets.RECEIPT, [])

    def test_wrong_reviewed_sha256_is_rejected_before_writing(self):
        data = image_bytes((2048, 2048))
        spec = source_spec('https://example.invalid/image.png', data, (2048, 2048))
        spec['sha256'] = '0' * 64
        destination = assets.TEXTURES / 'image.png'
        with patch.object(assets, 'fetch', return_value=data):
            with self.assertRaisesRegex(RuntimeError, 'changed upstream'):
                assets.save_source(spec, destination, 'source', 'author', 'license')
        self.assertFalse(destination.exists())

    def lamp_fixture(self):
        geometry = b'unchanged geometry'
        image = image_bytes((2048, 2048))
        gltf = json.dumps({'buffers': [{'uri': 'lamp.bin'}],
                           'images': [{'uri': 'textures/lamp_diff_2k.png'}]}).encode()
        files, downloads = {}, {}
        for name, data in (('PendantLamp.gltf', gltf), ('lamp.bin', geometry),
                            ('textures/lamp_diff_2k.png', image)):
            dimensions = (2048, 2048) if name.endswith('.png') else None
            spec = source_spec('https://example.invalid/' + name, data, dimensions)
            files[name] = spec
            downloads[spec['url']] = data
        lamp = {**files['PendantLamp.gltf'],
                'include': {name: spec for name, spec in files.items() if name != 'PendantLamp.gltf'}}
        api = {'gltf': {'2k': {'gltf': lamp}}}
        review = {'assets': {'hanging_industrial_lamp': {'files': files}}}
        downloads['https://api.polyhaven.com/files/hanging_industrial_lamp'] = json.dumps(api).encode()
        return api, review, downloads

    def test_lamp_preserves_gltf_geometry_and_texture_bytes(self):
        _, review, downloads = self.lamp_fixture()
        with patch.object(assets, 'fetch', side_effect=downloads.__getitem__):
            assets.polyhaven_lamp('2k', review)
        for name, spec in review['assets']['hanging_industrial_lamp']['files'].items():
            self.assertEqual((assets.MODELS / 'PendantLamp' / name).read_bytes(), downloads[spec['url']])

    def test_lamp_rejects_unreviewed_dependencies_before_writing(self):
        api, review, _ = self.lamp_fixture()
        api['gltf']['2k']['gltf']['include']['new-image.png'] = {'url': 'unreviewed'}
        with patch.object(assets, 'fetch', return_value=json.dumps(api).encode()):
            with self.assertRaisesRegex(RuntimeError, 'dependencies changed'):
                assets.polyhaven_lamp('2k', review)
        self.assertFalse(assets.MODELS.exists())


if __name__ == '__main__':
    unittest.main()
