from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase, mock
import json
import importlib.util
import struct

p = Path(__file__).resolve().parents[1] / 'shared_bus.py'
spec = importlib.util.spec_from_file_location('shared_bus',p)
bus = importlib.util.module_from_spec(spec)
spec.loader.exec_module(bus)


class Equipped(TestCase):
    def test_only_owner_revision(self):
        with TemporaryDirectory() as t:
            archive = Path(t)/'wrong.zip'
            archive.write_bytes(b'not a model')
            with self.assertRaisesRegex(ValueError,'Wrong private estate pack'):
                bus.install(archive,Path(t)/'vehicles')
            self.assertFalse((Path(t)/'vehicles').exists())

    def test_reject_empty_or_unpacked(self):
        for uri in ([],[dict(uri='./old.png')]):
            content = json.dumps(dict(nodes=[],images=uri,buffers=[])).encode()
            raw = struct.pack('<4sIIII',b'glTF',2,20+len(content),len(content),0x4e4f534a)+content
            with self.assertRaisesRegex(ValueError,'External' if uri else 'Missing seats'):
                bus.check_glb(raw)

    def test_never_download_from_published_release(self):
        with mock.patch.dict(bus.os.environ, {'GITHUB_REPOSITORY':'test/test'}), \
             mock.patch.object(bus.subprocess,'check_output', return_value=b'{"draft":false}'):
            with self.assertRaisesRegex(ValueError,'Wrong vehicle repository'):
                bus.fetch(Path('.'))
