"""Regression tests for the one-time full-world transition after #237."""
import json
from pathlib import Path
import tempfile
import unittest

import r1_world_231 as migration


class World231Transition(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.project = Path(temporary.name)
        scenes = [f"Assets/PlayableGenerated/scene-{i}.unity" for i in range(184)]
        dependencies = [f"Assets/PlayableGenerated/dep-{i}.asset" for i in range(30463)]
        for name in scenes + dependencies:
            path = self.project / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(b"x")
            Path(str(path) + ".meta").write_bytes(b"guid")
        for name in ("Assets/Source/Premium/unity-premium-report.json",
                     "Assets/Source/Premium/source-refinements.json",
                     "ProjectSettings/ProjectSettings.asset",
                     "ProjectSettings/QualitySettings.asset"):
            path = self.project / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(b"x")
        marker = self.project / "Assets/PlayableGenerated/pamiec-rejonu.json"
        marker.write_text(json.dumps({
            "rejon": "miasto", "klucz": migration.OLD, "platforma": "Android",
            "sceny": scenes, "zaleznosci": dependencies,
            "ustawieniaNaDysku": True, "ustawienia": {"quality": "R1"},
        }))
        lines = [f"BRAXHORN_KLUCZ grupa={name} plikow=1 MB=0.1 sha={digest}"
                 for name, digest in migration.GROUPS.items()]
        lines += [f"BRAXHORN_KLUCZ podgrupa={name} sha={digest}"
                  for name, digest in migration.SUBGROUPS.items()]
        lines.append("BRAXHORN_KLUCZ rejon=miasto platforma=android klucz=" + migration.NEW)
        self.log = "\n".join(lines)

    def migrate(self, **overrides):
        values = dict(project=self.project, key=migration.NEW, log=self.log,
                      source_run=migration.SOURCE_RUN, source_sha=migration.SOURCE_SHA,
                      artifact_digest=migration.ARTIFACT_DIGEST)
        values.update(overrides)
        migration.migrate(**values)

    def test_exact_completed_world_is_migrated(self):
        self.migrate()
        marker = json.loads((self.project / "Assets/PlayableGenerated/pamiec-rejonu.json").read_text())
        self.assertEqual(marker["klucz"], migration.NEW)

    def test_other_run_sha_digest_or_target_is_rejected(self):
        for name, value in (("source_run", "49958300343"), ("source_sha", "0" * 40),
                            ("artifact_digest", "sha256:" + "0" * 64),
                            ("key", migration.OLD)):
            with self.subTest(name=name), self.assertRaisesRegex(ValueError, "#231"):
                self.migrate(**{name: value})

    def test_changed_input_group_is_rejected(self):
        bad = self.log.replace("sha=af15fbf48ae7", "sha=000000000000")
        with self.assertRaisesRegex(ValueError, "Niezgodne grupy"):
            self.migrate(log=bad)


if __name__ == "__main__":
    unittest.main()
