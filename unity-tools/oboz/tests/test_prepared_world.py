"""Regression for #78. Exercise encrypted transfer and real source/dependency hashes."""
import hashlib
import json
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import world


def put(base, path, data):
    target = base / path
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_bytes(data)
    return dict(path=path, bytes=len(data), sha256=hashlib.sha256(data).hexdigest())


class PreparedWorld(unittest.TestCase):
    root = 'Assets/PlayableGenerated/Oboz/'
    state = root + 'build-state.json'
    source = 'Assets/Source/Public/Oboz/nowe/brown_leather/Color.jpg'
    # This is the exact two-line, checked-in stub present on a clean runner.
    stub = (Path(__file__).resolve().parents[3] / 'unity-city' / (source + '.meta')).read_bytes()
    complete = stub + b'TextureImporter:\n  mipmaps:\n    enableMipMap: 1\n'

    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.base = Path(temp.name)
        self.project = self.base / 'old' / 'unity-city'
        self.target = self.base / 'fresh' / 'unity-city'
        self.archive = self.base / 'world.enc'
        key = patch.dict(os.environ, {'KLUCZ': 'ephemeral-test-key'})
        key.start()
        self.addCleanup(key.stop)
        self.inputs = [put(self.project, self.source, b'pixels'),
                       put(self.project, self.source + '.meta', self.complete)]
        self.files = []
        for name in ('BraxhornObozStart.unity', 'BraxhornObozReview.unity'):
            self.files.extend([put(self.project, self.root + name, b'scene'),
                               put(self.project, self.root + name + '.meta', b'scene GUID')])
        put(self.target, self.source, b'pixels')
        put(self.target, self.source + '.meta', self.stub)

    def transfer(self):
        record = dict(profile='oboz/android/arm64/il2cpp/gles3/astc/linear/v1', inputs='a'*32,
                      inputFiles=self.inputs, files=self.files)
        put(self.project, self.state, json.dumps(record).encode())
        world.run('pack', self.project, self.archive)
        world.run('restore-checked', self.target, self.archive)

    def test_guid_stub_does_not_erase_the_verified_importer(self):
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), self.complete)
        self.assertEqual((self.target / self.source).read_bytes(), b'pixels')

    def test_current_settings_always_win(self):
        custom = self.stub + b'TextureImporter:\n  mipmaps:\n    enableMipMap: 0\n'
        put(self.target, self.source + '.meta', custom)
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), custom)

    def test_different_guid_is_never_overwritten(self):
        other = b'fileFormatVersion: 2\nguid: ' + b'b'*32 + b'\n'
        put(self.target, self.source + '.meta', other)
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), other)

    def test_new_pixels_cannot_inherit_old_importer(self):
        put(self.target, self.source, b'edited')
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), self.stub)

    def test_stale_metadata_record_does_not_replace_stub(self):
        self.inputs[1]['sha256'] = 'f'*64
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), self.stub)

    def test_legacy_record_without_file_hashes_is_not_authority(self):
        self.inputs.clear()
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), self.stub)

    def test_checkpoint_recovers_missing_script_and_folder_guids_without_source(self):
        name = 'Assets/Editor/Oboz/OnlyHere.cs'
        self.files += [put(self.project, name, b'script'),
                       put(self.project, name + '.meta', self.stub),
                       put(self.project, 'Assets/Source.meta', b'folder GUID')]
        put(self.project, 'Assets/Unrelated.cs.meta', self.stub)
        self.transfer()
        self.assertEqual((self.target / (name + '.meta')).read_bytes(), self.stub)
        self.assertEqual((self.target / 'Assets/Source.meta').read_bytes(), b'folder GUID')
        self.assertFalse((self.target / 'Assets/Unrelated.cs.meta').exists())
        self.assertFalse((self.target / name).exists())

    def test_wrong_script_metadata_hash_rejects_before_install(self):
        record = put(self.project, 'Assets/Editor/Oboz/Code.cs.meta', self.stub)
        record['sha256'] = 'f'*64
        self.files.append(record)
        with self.assertRaisesRegex(ValueError, 'Unverified dependency metadata'):
            self.transfer()
        self.assertFalse((self.target / self.state).exists())

    def test_signed_record_with_mismatched_importer_guid_is_not_enough(self):
        wrong = self.complete.replace(self.stub.split()[3], b'f'*32)
        self.inputs[1] = put(self.project, self.source + '.meta', wrong)
        self.transfer()
        self.assertEqual((self.target / (self.source + '.meta')).read_bytes(), self.stub)
