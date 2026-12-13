"""Regression: each camp scene generator restores verified motion files before Unity.

Offline checks only: no Unity, private asset downloads, source changes or APK.
"""
import hashlib
import importlib.util
import json
import re
from pathlib import Path
import unittest
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[3]
APK_WORKFLOW = ROOT / ".github/workflows/oboz-unity-build.yml"
CONTENT_WORKFLOW = ROOT / ".github/workflows/oboz-content-base.yml"
MANIFEST = ROOT / "unity-city/Assets/Editor/Oboz/CharacterManifest.json"
RESTORE_STEP = "      - name: Przywroc animacje casual i Moniki (wymagane dla wszystkich 7 postaci)\n"
CHECK_STEP = "      - name: Sprawdz wszystkie klipy postaci PRZED uruchomieniem Unity\n"


def step_text(source: str, name: str) -> str:
    if source.count(name) != 1:
        raise AssertionError("Expected exactly one step: " + name.strip())
    return source.split(name, 1)[1].split("\n      - name: ", 1)[0]


class CampAnimationWorkflowRegression(unittest.TestCase):
    def test_seven_characters_declare_original_idle(self):
        data = json.loads(MANIFEST.read_text(encoding="utf-8"))
        self.assertEqual(len(data["characters"]), 7)
        for person in data["characters"]:
            clips = {c["name"]: c["path"] for c in person["clips"]}
            self.assertTrue({"Idle", "Walk", "Run"} <= clips.keys(), person["id"])
            self.assertEqual(clips["Idle"], "Assets/Source/Prywatne/Oboz/animations/casual/Idle.anim")
            self.assertTrue(clips["Walk"] and clips["Run"])

    def assert_restoration_and_guard(self, source: str, entry: str, conditional: bool):
        restore = step_text(source, RESTORE_STEP)
        check = step_text(source, CHECK_STEP)
        self.assertIn("run: python3 unity-tools/oboz/motion_candidates.py", restore)
        self.assertIn("KLUCZ:", restore)
        self.assertIn("BRAXHORN_KEYSTORE_PASS", restore)
        self.assertIn("BRAXHORN_OBOZ_MISSING_ANIMATION", check)
        self.assertIn("p.stat().st_size==0", check)
        self.assertIn("raise SystemExit(1)", check)
        condition = "if: inputs.content_action == 'export-candidate'"
        if conditional:
            self.assertIn(condition, restore)
            self.assertIn(condition, check)
        else:
            self.assertNotIn("\n        if:", restore)
            self.assertNotIn("\n        if:", check)
        self.assertLess(source.index(RESTORE_STEP), source.index(CHECK_STEP))
        self.assertLess(source.index(CHECK_STEP), source.index(entry))

    def test_apk_checks_all_clips_before_buildplayer(self):
        source = APK_WORKFLOW.read_text(encoding="utf-8").split("  oboz-content-only:", 1)[0]
        self.assert_restoration_and_guard(source, "buildMethod: BraxObozBuild.BuildAndroidReview", False)

    def test_content_export_checks_all_clips_before_unity(self):
        source = APK_WORKFLOW.read_text(encoding="utf-8").split("  oboz-content-only:", 1)[1]
        self.assert_restoration_and_guard(source, "buildMethod: BraxObozContentBase.ExportInCI", True)

    def test_content_base_checks_all_clips_before_unity(self):
        source = CONTENT_WORKFLOW.read_text(encoding="utf-8")
        self.assert_restoration_and_guard(source, "buildMethod: BraxObozContentBase.ExportInCI", False)

    def test_sparse_checkouts_include_workflow_fixtures(self):
        # This test is executed inside each of these sparse-checkout jobs.
        # Without the actual YAML fixtures, a regression check would fail
        # before examining the restored motion-clip gate.
        apk = APK_WORKFLOW.read_text(encoding="utf-8")
        content_only = apk.split("  oboz-content-only:", 1)[1]
        baseline = CONTENT_WORKFLOW.read_text(encoding="utf-8")
        self.assertIn("            .github/workflows/\n", content_only)
        self.assertIn("            .github/workflows/\n", baseline)

    def test_full_league_restore_has_dependencies_in_its_own_job(self):
        # Separate jobs do not share the Android job's Python environment.
        # Pitbull textures need host Pillow; both native converters need Blender
        # and their source manifests/exporters from the complete oboz directory.
        restore = "python3 unity-tools/oboz/arena_fighters.py restore"
        # This BRAX export also calls bake_movements -> load_models for the
        # complete intake roster. Two copied models cannot satisfy that path.
        export = ("unity-tools/oboz/animacje/blender/eksport_oboz.py -- "
                  "unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData/BRAX/model.bytes")
        checked = 0
        for path in APK_WORKFLOW.parent.glob("*oboz*.yml"):
            for job in re.split(r"(?m)^  [\w-]+:\s*$", path.read_text(encoding="utf-8")):
                if restore not in job and export not in job:
                    continue
                with self.subTest(workflow=path.name):
                    if export in job:
                        self.assertIn(restore, job.split(export, 1)[0])
                    before = job.split(restore, 1)[0]
                    self.assertRegex(before, r"python3 -m pip install[^\n]*Pillow==11\.2\.1")
                    self.assertIn('echo "$PWD/blender-${VERSION}-linux-x64" >> "$GITHUB_PATH"', before)
                    checkouts = [step for step in re.split(r"(?m)^      - ", before)
                                 if re.search(r"uses:\s*actions/checkout@", step)]
                    self.assertEqual(len(checkouts), 1, "A real source checkout must precede restoration")
                    # A complete checkout already contains every exporter and
                    # manifest. A sparse checkout must explicitly include the
                    # whole camp directory; a filename or a comment is not enough.
                    if re.search(r"(?m)^\s+sparse-checkout:\s*", checkouts[0]):
                        self.assertIn("            unity-tools/oboz/\n", checkouts[0])
                    checked += 1
        self.assertGreaterEqual(checked, 4)

    def test_full_motion_export_can_read_exact_studio_idle_from_checkout(self):
        tool = ROOT / "unity-tools/oboz/animacje/blender/camp_motion.py"
        spec = importlib.util.spec_from_file_location("workflow_camp_motion", tool)
        motion = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(motion)
        # sources() reads the ZIP directly, not owner_trainer_assets' installed
        # character. No trainer model restore is needed for this dependency.
        archive = ROOT / "unity-tools/oboz/trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip"
        with ZipFile(archive) as source:
            for name, expected in ((motion.IDLE_FILE, motion.IDLE_SHA),
                                   (motion.WALK_FILE, motion.WALK_SHA)):
                with self.subTest(source=name):
                    self.assertEqual(hashlib.sha256(source.read("Animacje/" + name)).hexdigest(), expected)
        workflow = (APK_WORKFLOW.parent / "oboz-animacje-real-preflight.yml").read_text(encoding="utf-8")
        self.assertIn("            unity-tools/oboz/\n", workflow)
        self.assertIn("      contents: write\n", workflow)


if __name__ == "__main__":
    unittest.main()
