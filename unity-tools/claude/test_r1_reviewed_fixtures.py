"""R1 #225: a successful HTTP response may be a notice instead of a fixture."""
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch


class ReviewedFixtures(unittest.TestCase):
    def setUp(self):
        spec = importlib.util.spec_from_file_location(
            "fixtures", Path(__file__).resolve().parents[1] / "kickboxing/fetch_assets.py")
        self.mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(self.mod)
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        root = self.mod.ROOT = Path(tmp.name)
        self.mod.MODELS = root / 'unity-city/Assets/Kickboxing/Models'
        self.local = root / 'unity-tools/kickboxing/reviewed'
        self.local.mkdir(parents=True)
        self.receipt = root / 'reviewed-gym-source/unity-city/Assets/Kickboxing/asset-provenance.json'
        self.receipt.parent.mkdir(parents=True)
        self.files = {'Sink.glb': b'sink', 'Toilet.glb': b'wc'}
        self.records = [{'file': 'unity-city/Assets/Kickboxing/Models/' + name,
                         'sha256': hashlib.sha256(data).hexdigest()}
                        for name, data in self.files.items()]
        self.receipt.write_text(json.dumps({'assets': self.records}))
        env = patch.dict(os.environ, GITHUB_REF='refs/heads/claude/miasto-opus-20261031',
                         BRAXHORN_RESTORE_REVIEWED_BAG='1')
        env.start()
        self.addCleanup(env.stop)

    def test_vendor_substitution_is_rejected_before_import(self):
        with patch.object(self.mod, 'fetch', return_value=b'glTF notice'):
            for name in self.files:
                with self.assertRaisesRegex(RuntimeError, name):
                    self.mod.model('fixture', name)
                self.assertFalse((self.mod.MODELS / name).exists())
            self.assertFalse(self.mod.RECEIPT)

    def test_offline_copy_preserves_exact_bytes_and_provenance(self):
        for name, data in self.files.items():
            with patch.object(self.mod, 'fetch', return_value=data):
                self.mod.model('fixture', name)
            original = self.mod.RECEIPT.pop()
            (self.local / name).write_bytes(data)
            with patch.object(self.mod, 'fetch', side_effect=AssertionError):
                self.mod.model('fixture', name)
            self.assertEqual(original, self.mod.RECEIPT.pop())
            self.assertEqual((self.mod.MODELS / name).read_bytes(), data)

    def test_wrong_local_copy_cannot_override_digest(self):
        (self.local / 'Sink.glb').write_bytes(self.files['Toilet.glb'])
        with self.assertRaisesRegex(RuntimeError, 'Sink.glb'):
            self.mod.model('fixture', 'Sink.glb')

    def test_missing_or_ambiguous_record(self):
        for records in [[], self.records * 2]:
            self.receipt.write_text(json.dumps({'assets': records}))
            with self.assertRaisesRegex(RuntimeError, 'Sink.glb'):
                self.mod.model('fixture', 'Sink.glb')

    def test_city_uses_native_fixtures_offline_only_in_r1(self):
        with patch.dict(os.environ, BRAX_R1_CERAMIKA="true"), patch.object(self.mod, 'fetch', side_effect=AssertionError):
            self.mod.fixtures()
            self.assertFalse(self.mod.MODELS.exists())
            with patch.dict(os.environ, GITHUB_REF="refs/heads/other"), self.assertRaises(RuntimeError):
                self.mod.fixtures()

    def test_legacy_path_still_requires_both_reviewed_models(self):
        with patch.dict(os.environ, BRAX_R1_CERAMIKA="false"), patch.object(self.mod, 'model') as model:
            self.mod.fixtures()
            self.assertEqual([x.args[1] for x in model.call_args_list], ['Toilet.glb', 'Sink.glb'])
