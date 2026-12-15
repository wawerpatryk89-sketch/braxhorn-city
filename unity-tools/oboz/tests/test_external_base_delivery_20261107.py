"""7 Nov rollback: owner requires one normal Obóz APK, no mandatory external base package."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[3]
ASSETS=ROOT/"unity-city/Assets"
START=(ASSETS/"Claude/BraxStart.cs").read_text("utf-8")
RUNTIME=(ASSETS/"Updates/BraxContent.cs").read_text("utf-8")
BUILD=(ASSETS/"Editor/Oboz/BraxObozBuild.cs").read_text("utf-8")
WORKFLOW=(ROOT/".github/workflows/oboz-unity-build.yml").read_text("utf-8")

class SingleApkDelivery(unittest.TestCase):
    def test_start_has_no_required_external_base_picker(self):
        self.assertNotIn("RequiresBaseInstall",START)
        self.assertNotIn("ChooseBasePackage",START)
        self.assertNotIn(".braxbase.zip",START)
        self.assertNotIn("RequiresBaseInstall",RUNTIME)

    def test_full_camp_scenes_are_in_normal_player(self):
        self.assertIn("static readonly string[] Scenes = { StartScene, BraxObozActors.ScenePath };",BUILD)
        self.assertIn("scenes = Scenes",BUILD)
        self.assertIn("BRAXHORN_REUSE_PREPARED_SCENE",BUILD)

    def test_normal_apk_lane_has_no_external_base_and_splits_required_generation(self):
        android=WORKFLOW.split("  android-oboz:",1)[1].split("  oboz-scene-only:",1)[0]
        self.assertNotIn("ExportPreparedExternalInCI",android)
        self.assertNotIn("oboz-base.braxbase.zip",android)
        self.assertNotIn("--content-base",android)
        # #71 was killed during scene serialization after generating and
        # building in one editor. Generation is now the required first phase
        # of this APK, not a separate optional long scene-review build.
        prepare=android.index('buildMethod: BraxObozBuild.PrepareAndroidReviewScene')
        checkpoint=android.index('world.py pack --archive "$RUNNER_TEMP/oboz-prepared-world-next.tar.gz.enc"')
        artifact=android.index('name: oboz-prepared-world-${{ github.run_id }}-${{ github.run_attempt }}')
        compile_apk=android.index('buildMethod: BraxObozBuild.BuildAndroidReviewPrepared')
        self.assertLess(prepare,checkpoint)
        self.assertLess(checkpoint,artifact)
        self.assertLess(artifact,compile_apk)
        self.assertIn('manualExit: true',android[prepare:checkpoint])
        self.assertEqual(android.count('buildMethod: BraxObozBuild.PrepareAndroidReviewScene'),1)
        self.assertEqual(android.count('buildMethod: BraxObozBuild.BuildAndroidReviewPrepared'),1)
        self.assertIn('world.py restore-checked',android[:prepare])
        self.assertIn('steps.prepare_world.outcome',android)

    def test_apk_process_refuses_stale_prepared_world_before_any_regeneration(self):
        method=BUILD.split('public static void BuildAndroidReviewPrepared()',1)[1].split('\n    }',1)[0]
        self.assertIn('RunAndroidReview(false, true);',method)
        guard=BUILD.index('if (requirePrepared)')
        generator=BUILD.index('BraxObozEnvironment.Prepare();')
        self.assertLess(guard,generator)
        self.assertIn('throw new InvalidOperationException',BUILD[guard:generator])
        self.assertIn('saved.inputs != Inputs(current)',BUILD)
        self.assertIn('inputFiles = records.ToArray()',BUILD)
        self.assertIn('if (!saved.files.Any(f => f.path == path))',BUILD)
        self.assertEqual(BUILD.count('TryReuse();'), 1)
        self.assertIn('Hash(file.path) != file.sha256',BUILD)

if __name__=="__main__":
    unittest.main()
