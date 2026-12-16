"""Regression for the ambientCG outage in build #87. Always use pinned CC0 bytes."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

HERE = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location("grass_maps", HERE / "public_materials.py")
materials = importlib.util.module_from_spec(spec)
spec.loader.exec_module(materials)


class OfflineGrass(unittest.TestCase):
    def test_original_maps_survive_outage_and_repeat_import(self):
        entry, = [a for a in json.loads(materials.MANIFEST.read_text())['archives'] if a['asset'] == 'Grass001']
        with tempfile.TemporaryDirectory() as tmp, patch.object(materials.subprocess, 'run', side_effect=AssertionError("network")):
            root = Path(tmp)
            folder = root / "unity-tools/oboz/cc0/Grass001"
            folder.mkdir(parents=True)
            for src in (HERE / "cc0/Grass001").glob('*.part*'):
                (folder / src.name).symlink_to(src)
            materials.restore_archive(entry, root)
            before = {}
            for item in entry['files']:
                target = root / item['path']
                self.assertTrue(materials.matches(target, item))
                before[target] = target.with_suffix('.jpg.meta').read_bytes()
            materials.restore_archive(entry, root)
            for target, meta in before.items():
                self.assertEqual(meta, target.with_suffix('.jpg.meta').read_bytes())
            # A damaged last channel must not install even the first new channel.
            first = root / entry['files'][0]['path']
            first.write_bytes(b'previous')
            bad = folder / 'AmbientOcclusion.jpg.part1'
            bad.unlink()
            bad.write_bytes(b'truncated')
            with self.assertRaisesRegex(ValueError, 'checksum'):
                materials.restore_archive(entry, root)
            self.assertEqual(first.read_bytes(), b'previous')
