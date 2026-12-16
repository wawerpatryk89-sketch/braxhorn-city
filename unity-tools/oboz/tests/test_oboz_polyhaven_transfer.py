"""Camp source restoration without network, CI or Unity."""
import hashlib
from io import BytesIO
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch
from PIL import Image
from urllib.error import HTTPError, URLError

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
try:
    import facility_public_materials as facility
    from nowe import pobierz_do_unity as palette
    import public_materials
finally:
    sys.path.pop(0)

URL = 'https://dl.polyhaven.org/texture.jpg'


class Reply(BytesIO):
    def __init__(self, body, size=None, final=URL):
        super().__init__(body)
        self.headers = {'Content-Length': str(size if size is not None else len(body))}
        self.final = final

    def geturl(self):
        return self.final


class PolyHavenTransfer(unittest.TestCase):
    @patch('time.sleep')
    def test_transient_outage_then_success_for_both_callers(self, sleep):
        for fetch in (facility.fetch_bytes, palette.pobierz):
            with self.subTest(fetch=fetch.__name__), patch('urllib.request.urlopen', side_effect=[
                URLError(TimeoutError()), HTTPError(URL, 503, 'temp', {}, None), Reply(b'original')
            ]) as read:
                self.assertEqual(fetch(URL), b'original')
                self.assertEqual(read.call_count, 3)

    @patch('time.sleep')
    def test_truncated_response_then_complete_bytes(self, sleep):
        with patch('urllib.request.urlopen', side_effect=[Reply(b'abc', 6), Reply(b'abcdef')]) as read:
            self.assertEqual(palette.pobierz(URL), b'abcdef')
            self.assertEqual(read.call_count, 2)

    @patch('time.sleep')
    def test_permanent_errors_and_redirect_policy(self, sleep):
        with patch('urllib.request.urlopen', side_effect=HTTPError(URL, 404, 'absent', {}, None)) as read:
            with self.assertRaises(HTTPError):
                facility.fetch_bytes(URL)
            self.assertEqual(read.call_count, 1)
        with patch('urllib.request.urlopen', return_value=Reply(b'data', final='http://dl.polyhaven.org/x')):
            with self.assertRaises(ValueError):
                palette.pobierz(URL)
        sleep.assert_not_called()

    @patch('time.sleep')
    def test_retry_budget_propagates_last_failure(self, sleep):
        with patch('urllib.request.urlopen', side_effect=TimeoutError('connection failed')) as read:
            with self.assertRaisesRegex(TimeoutError, 'connection failed'):
                facility.fetch_bytes(URL)
            self.assertEqual(read.call_count, 3)

    def test_existing_palette_file_must_match_official_digest(self):
        original = b'good'
        api = {'Diffuse': {'2k': {'jpg': {'url': URL, 'size': len(original),
                                          'md5': hashlib.md5(original).hexdigest()}}}}
        with TemporaryDirectory() as tmp:
            root = Path(tmp)
            base = root / 'unity-city' / 'materials'
            target = base / 'tiles' / 'Color.jpg'
            target.parent.mkdir(parents=True)
            target.write_bytes(b'bad!')
            meta = target.with_suffix('.jpg.meta')
            meta.write_text('guid: unchanged')
            with patch.object(palette, 'ROOT', root), patch.object(palette, 'BASE', base), \
                    patch.object(palette, 'tekstury', return_value=['tiles']), \
                    patch.object(palette, 'ROLE', {'Color': ('Diffuse',)}), patch.object(sys, 'argv', ['test']):
                with patch.object(palette, 'pobierz', side_effect=[json.dumps(api).encode(), b'bad!']):
                    with self.assertRaises(ValueError):
                        palette.main()
                self.assertEqual(target.read_bytes(), b'bad!')
                with patch.object(palette, 'pobierz', side_effect=[json.dumps(api).encode(), original]):
                    palette.main()
                self.assertEqual(target.read_bytes(), original)
                with patch.object(palette, 'pobierz', return_value=json.dumps(api).encode()) as read:
                    palette.main()
                    self.assertEqual(read.call_count, 1)
                self.assertEqual(meta.read_text(), 'guid: unchanged')

    def test_facility_keeps_original_until_dimensions_and_digest_are_verified(self):
        def image_bytes(side):
            stream = BytesIO()
            Image.new('L', (side, side)).save(stream, format='JPEG')
            return stream.getvalue()

        original = image_bytes(2048)
        small = image_bytes(256)
        with TemporaryDirectory() as tmp:
            root = Path(tmp)
            base = root / 'unity-city' / 'materials'
            target = base / 'tiles' / 'Color.jpg'
            target.parent.mkdir(parents=True)
            target.write_bytes(b'truncated')
            with patch.object(facility, 'ROOT', root), patch.object(facility, 'BASE', base), \
                    patch.object(facility, 'ASSETS', {'tiles': 'sample'}), \
                    patch.object(facility, 'ROLES', {'Color': ('Diffuse', '_diff_')}):
                def metadata(payload):
                    row = {'url': facility.source('tiles', 'Color'), 'size': len(payload),
                           'md5': hashlib.md5(payload).hexdigest()}
                    return json.dumps({'Diffuse': {'2k': {'jpg': row}}}).encode()

                with patch.object(facility, 'fetch_bytes', side_effect=[metadata(small), small]):
                    with self.assertRaisesRegex(ValueError, '2048x2048'):
                        facility.main()
                self.assertEqual(target.read_bytes(), b'truncated')
                with patch.object(facility, 'fetch_bytes', side_effect=[metadata(original), original]):
                    facility.main()
                self.assertEqual(target.read_bytes(), original)
                with patch.object(facility, 'fetch_bytes', return_value=metadata(original)) as read:
                    facility.main()
                    self.assertEqual(read.call_count, 1)
