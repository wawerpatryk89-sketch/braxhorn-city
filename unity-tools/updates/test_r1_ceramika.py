"""Exercise the real #223 transition with a temporary checkpoint and a small stand-in archive."""
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import r1_ceramika as migration
from test_postep_miasta import zrob_postep
from etap_r1 import profil


class R1Migration(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.project = Path(temp.name)
        zrob_postep(self.project, migration.OLD, 13)
        self.path = self.project / migration.STAN
        state = json.loads(self.path.read_bytes())
        state.update(commit=migration.COMMIT, ostatniKrok=migration.SZYBY,
                     kroki=[str(i) for i in range(47)] + [migration.SZYBY])
        self.path.write_text(json.dumps(state))
        self.archive = self.project / "checkpoint.enc"
        self.archive.write_bytes(b"test archive")
        pin = patch.object(migration, "ARCHIVE", hashlib.sha256(self.archive.read_bytes()).hexdigest())
        pin.start()
        self.addCleanup(pin.stop)
        self.key = "braxhorn-rejon-v1-miasto-android-" + "3" * 40
        self.log = "\n".join(f"BRAXHORN_KLUCZ grupa={n} plikow=1 MB=0.0 sha={h}"
                             for n, h in migration.GROUPS.items())
        self.log += "\nBRAXHORN_KLUCZ rejon=miasto platforma=android klucz=" + self.key

    def run_migration(self):
        migration.migrate(self.project, self.key, self.archive, self.log)

    def test_valid_only_changes_local_key_and_keeps_resume_profile(self):
        original = json.loads(self.path.read_bytes())
        self.run_migration()
        self.assertEqual(json.loads(self.path.read_bytes()), dict(original, klucz=self.key))
        self.assertEqual(self.archive.read_bytes(), b"test archive")
        self.assertEqual(profil(self.project, self.key, "13:48", False), "-nographics")
        with self.assertRaises(ValueError):
            self.run_migration()

    def test_no_migration_with_different_scene_code_source_or_archive(self):
        original = self.path.read_bytes()
        for field, bad in [("commit", "0"*40), ("zapis", 12), ("ostatniKrok", "inne"),
                           ("klucz", self.key), ("kroki", ["wrong"]*48)]:
            content = json.dumps(dict(json.loads(original), **{field: bad}))
            self.path.write_text(content)
            with self.subTest(field=field), self.assertRaises(ValueError):
                self.run_migration()
            self.assertEqual(self.path.read_text(), content)
        self.path.write_bytes(original)
        for group in migration.GROUPS:
            with self.subTest(group=group), self.assertRaises(ValueError):
                migration.migrate(self.project, self.key, self.archive,
                                  self.log.replace(migration.GROUPS[group], "1"*12))
        self.archive.write_bytes(b"bad")
        with self.assertRaises(ValueError):
            self.run_migration()
        self.assertEqual(self.path.read_bytes(), original)
