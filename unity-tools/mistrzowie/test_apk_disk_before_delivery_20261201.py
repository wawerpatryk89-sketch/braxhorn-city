"""MIASTO MISTRZÓW - the APK run must not end red with a good APK because the runner's disk is full.

Run 65 (28.11.2026): Unity built the APK (3.36 GB), the artifact was uploaded, then the delivery check could not
download it back and the import memory could not be saved - "no space left on device" (146G disk, 822M free). The
finished Android packaging output is freed between the uploads and the delivery check. Static check, no Unity."""
import unittest
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]


class ApkDiskBeforeDelivery(unittest.TestCase):
    def test_packaging_output_freed_after_the_uploads_before_the_check(self):
        steps = yaml.safe_load((ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8"))["jobs"]["exploration-apk"]["steps"]
        names = [s.get("name", "") for s in steps]
        i = next(k for k, n in enumerate(names) if n.startswith("Free the finished Android packaging output"))
        self.assertLess(names.index("Immediately save APK as Actions artifact"), i)
        self.assertLess(names.index("Independently save APK as a unique test release"), i)
        self.assertLess(i, names.index("Confirm at least one real APK delivery before optional reports"))
        self.assertLess(i, next(k for k, n in enumerate(names) if n.startswith("Save Champions import memory")))
        step = steps[i]
        self.assertTrue(step["continue-on-error"])                      # freeing space can never fail the run
        self.assertIn("steps.apk_stage.outcome == 'success'", step["if"])   # only once the APK is staged
        lines = [x.strip() for x in step["run"].splitlines() if x.strip().startswith("rm ")]
        # only what every run deletes at its start anyway, and Unity's temp - never the import memory, the APK, the content
        self.assertEqual(lines, ["rm -rf unity-city/Library/Bee/Android unity-city/Temp"])
        self.assertIn("test -s mistrzowie-apk/manifest.json", step["run"])


if __name__ == "__main__":
    unittest.main()
