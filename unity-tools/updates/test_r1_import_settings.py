import pathlib
import tempfile
import unittest
from unittest.mock import patch

import etap_r1
from r1_import_settings import finish, linear_text, prepare


class R1ImportSettings(unittest.TestCase):
    def test_existing_fields_and_line_endings_survive(self):
        source = "PlayerSettings:\r\n  AndroidBundleVersionCode: 208\r\n  m_ActiveColorSpace: 0\r\n  companyName: Braxhorn\r\n"
        expected = source.replace("m_ActiveColorSpace: 0", "m_ActiveColorSpace: 1")
        self.assertEqual(linear_text(source), expected)
        self.assertEqual(linear_text(expected), expected)

    def test_invalid_or_duplicate_field_is_rejected(self):
        for source in ("PlayerSettings:\n", "  m_ActiveColorSpace: 2\n",
                       "  m_ActiveColorSpace: 0\n  m_ActiveColorSpace: 1\n"):
            with self.assertRaises(ValueError):
                linear_text(source)

    def test_existing_world_settings_skip_bootstrap(self):
        with tempfile.TemporaryDirectory() as root:
            project, bootstrap = pathlib.Path(root) / "project", pathlib.Path(root) / "bootstrap"
            settings = project / "ProjectSettings/ProjectSettings.asset"
            settings.parent.mkdir(parents=True)
            source = "PlayerSettings:\n  m_ActiveColorSpace: 0\n  AndroidBundleVersionCode: 208\n"
            settings.write_text(source)
            self.assertFalse(prepare(project, bootstrap))
            self.assertFalse(bootstrap.exists())
            self.assertEqual(settings.read_text(), linear_text(source))
            finish(project, bootstrap)
            self.assertEqual(settings.read_text(), linear_text(source))

    def test_absent_settings_are_created_by_unity_not_a_python_template(self):
        with tempfile.TemporaryDirectory() as root:
            project, bootstrap = pathlib.Path(root) / "project", pathlib.Path(root) / "bootstrap"
            version = project / "ProjectSettings/ProjectVersion.txt"
            version.parent.mkdir(parents=True)
            version.write_text("m_EditorVersion: 6000.0.58f2\n")
            self.assertTrue(prepare(project, bootstrap))
            target = project / "ProjectSettings/ProjectSettings.asset"
            generated = bootstrap / "ProjectSettings/ProjectSettings.asset"
            self.assertFalse(target.exists())
            self.assertFalse(generated.exists())
            self.assertEqual((bootstrap / "ProjectSettings/ProjectVersion.txt").read_bytes(), version.read_bytes())
            with self.assertRaises(FileNotFoundError):
                finish(project, bootstrap)
            # Fixture for Unity output: copy is exact, not a replacement template.
            source = "PlayerSettings:\n  m_ActiveColorSpace: 1\n  unityGeneratedSetting: preserved\n"
            generated.write_text(source)
            finish(project, bootstrap)
            self.assertEqual(target.read_text(), source)

    def test_gamma_bootstrap_is_rejected(self):
        with tempfile.TemporaryDirectory() as root:
            project, bootstrap = pathlib.Path(root) / "project", pathlib.Path(root) / "bootstrap"
            generated = bootstrap / "ProjectSettings/ProjectSettings.asset"
            generated.parent.mkdir(parents=True)
            generated.write_text("PlayerSettings:\n  m_ActiveColorSpace: 0\n")
            with self.assertRaises(ValueError):
                finish(project, bootstrap)
            self.assertFalse((project / "ProjectSettings/ProjectSettings.asset").exists())

    def test_import_continuation_requires_verified_library(self):
        with tempfile.TemporaryDirectory() as root:
            project = pathlib.Path(root)
            with self.assertRaises(ValueError):
                etap_r1.wznow(project, "key", "import", False)
            with self.assertRaises(ValueError):
                etap_r1.wznow(project, "key", "import", False, library=True)
            marker = project / "Library/BraxR1ImportReady.txt"
            marker.parent.mkdir()
            marker.write_text("old-key")
            with self.assertRaises(ValueError):
                etap_r1.wznow(project, "key", "import", False, library=True)
            marker.write_text("key")
            etap_r1.wznow(project, "key", "import", False, library=True)

    def test_first_world_checkpoint_can_follow_import_without_a_numeric_snapshot(self):
        with tempfile.TemporaryDirectory() as root:
            marker = pathlib.Path(root) / "number.txt"
            marker.write_text("1")
            with patch.object(etap_r1, "sprawdz_postep", return_value=(1, 1)):
                self.assertEqual(etap_r1.nastepny(root, "key", "import", "1", marker), "1:1")
                with self.assertRaises(ValueError):
                    etap_r1.nastepny(root, "key", "1:1", "1", marker)

    def test_workflow_saves_import_before_continuation_and_excludes_it_from_apk(self):
        import yaml
        root = pathlib.Path(__file__).resolve().parents[2]
        workflow = yaml.safe_load((root / ".github/workflows/claude-region-build.yml").read_text())
        steps = workflow["jobs"]["android-apk"]["steps"]
        by_id = {step["id"]: step for step in steps if "id" in step}
        positions = {step.get("id"): index for index, step in enumerate(steps)}
        self.assertLess(positions["postep_restore"], positions["r1_settings"])
        self.assertLess(positions["r1_settings"], positions["unity_android"])
        self.assertLess(positions["unity_quiet"], positions["library_pack"])
        self.assertLess(positions["durable_upload"], positions["etap_r1"])
        gate = by_id["etap_r1"]["run"]
        self.assertLess(gate.index('test "$LIBRARY_DURABLE" = true'), gate.index("nastepny=import"))
        self.assertIn('test -z "$WZNOW"', gate)
        self.assertIn("steps.unity_quiet.outputs.quiet == 'true'", by_id["library_pack"]["if"])
        bootstrap = next(step for step in steps if step.get("with", {}).get("buildMethod") == "BraxR1ImportSettings.Prepare")
        main = by_id["unity_android"]
        self.assertEqual(bootstrap["with"]["unityVersion"], main["with"]["unityVersion"])
        # The only permitted difference is the data-only Editor switch. ASTC stays pinned.
        self.assertEqual(bootstrap["with"]["customParameters"], "-setDefaultPlatformTextureFormat astc")
        self.assertEqual(main["with"]["customParameters"],
                         bootstrap["with"]["customParameters"] + " ${{ steps.r1_resume.outputs.editor }}")
        self.assertLess(positions["r1_resume"], positions["unity_android"])
        self.assertIn('--profil "$GITHUB_OUTPUT"', by_id["r1_resume"]["run"])
        self.assertEqual(bootstrap["if"], "steps.r1_settings.outputs.bootstrap == 'true'")
        self.assertIn("steps.etap.outputs.import != 'true'", by_id["gradle_pack"]["if"])


if __name__ == "__main__":
    unittest.main()
