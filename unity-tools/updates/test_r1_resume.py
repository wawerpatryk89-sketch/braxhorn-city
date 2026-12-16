"""Regression cases for the R1 checkpoint and transfer boundary. No network or Unity."""
import json
import os
import re
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import etap_r1 as etap
import postep_miasta as pm
from test_postep_miasta import KLUCZ, zrob_postep


class ResumeR1(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        zrob_postep(self.root, KLUCZ, zapis=13)
        self.path = self.root / pm.STAN
        self.data = json.loads(self.path.read_text())
        self.data["kroki"] = [str(i) for i in range(47)] + [etap.SZYBY]
        self.data["ostatniKrok"] = etap.SZYBY
        self.save()

    def save(self):
        self.path.write_text(json.dumps(self.data))

    def test_no_graphics_only_after_glass_on_validated_resume(self):
        self.assertEqual(etap.profil(self.root, KLUCZ, "13:48", False), "-nographics")
        for name, world in [("13:48", True), ("swiat", True), ("import", False), ("", False)]:
            self.assertEqual(etap.profil(self.root, KLUCZ, name, world), "")
        self.data["kroki"].pop()
        self.data["ostatniKrok"] = "46"
        self.save()
        self.assertEqual(etap.profil(self.root, KLUCZ, "13:47", False), "")

    def test_real_workflow_output(self):
        output = self.root / "outputs"
        (self.root / "unity-city").mkdir()
        (self.root / "Assets").rename(self.root / "unity-city" / "Assets")
        args = ["python3", str(Path(etap.__file__).resolve()), "wznow", "--klucz", KLUCZ,
                "--start", "13:48", "--profil", str(output)]
        subprocess.run(args, cwd=self.root, check=True, capture_output=True)
        self.assertEqual(output.read_text(), "editor=-nographics\n")
        output.unlink()
        args[args.index("13:48")] = "14:49"
        self.assertNotEqual(subprocess.run(args, cwd=self.root, capture_output=True).returncode, 0)
        self.assertFalse(output.exists())

    def test_inconsistent_or_missing_inputs_cannot_select_data_mode(self):
        for key, start in [(KLUCZ, "13:47"), ("inny-klucz-01", "13:48"), (KLUCZ, "14:49")]:
            with self.assertRaises(ValueError):
                etap.profil(self.root, key, start, False)
        self.data["ostatniKrok"] = "wrong"
        self.save()
        with self.assertRaises(ValueError):
            etap.profil(self.root, KLUCZ, "13:48", False)
        (self.root / self.data["katalog"] / "statyczne.bin").write_bytes(b"")
        with self.assertRaises(ValueError):
            etap.profil(self.root, KLUCZ, "13:48", False)

    def test_material_cursor_survives_then_is_cleared(self):
        state = dict(od=8192, plan="hash", zrodla=["a/1", "a/2"], cele=["", "copy.mat"])
        step = etap.CZESC + "8192"
        self.data["kroki"].append(step)
        self.data.update(ostatniKrok=step, czescOpraw=json.dumps(state), zapis=14)
        self.save()
        number = self.root / "number"
        number.write_text("14")
        self.assertEqual(etap.nastepny(self.root, KLUCZ, "13:48", "14", number), "14:49")
        self.assertEqual(etap.profil(self.root, KLUCZ, "14:49", False), "-nographics")
        for bad in [None, dict(state, od=8193), dict(state, od=0), dict(state, od=128),
                    dict(state, cele=[]), dict(state, plan=""), dict(state, zrodla=["a/1"]*2)]:
            self.data["czescOpraw"] = json.dumps(bad) if bad else None
            self.save()
            with self.assertRaises(ValueError):
                etap.profil(self.root, KLUCZ, "14:49", False)
        self.data.update(ostatniKrok=etap.OPRAWY, czescOpraw="", zapis=15)
        self.data["kroki"].append(etap.OPRAWY)
        self.save()
        self.assertEqual(etap.profil(self.root, KLUCZ, "15:50", False), "-nographics")

    def test_same_stage_cannot_loop_or_move_after_failed_upload(self):
        marker = self.root / "marker"
        marker.write_text("13")
        for start, sent in [("13:48", "13"), ("12:47", "0"), ("12:47", "14")]:
            with self.assertRaises(ValueError):
                etap.nastepny(self.root, KLUCZ, start, sent, marker)

    def test_failed_second_part_does_not_publish_or_clean_up(self):
        old = dict(schema=1, rodzaj="postep-miasta", current={"sha256": "a"*64, "zapis": 13})
        archive = self.root / "archive"
        archive.write_bytes(b"12345678")
        with patch.dict(os.environ, GITHUB_RUN_ID="224", GITHUB_RUN_ATTEMPT="1"), \
             patch.object(pm, "PART_BYTES", 4), patch.object(pm.time, "sleep"), \
             patch.object(pm, "widok", return_value={"body": json.dumps(old)}), \
             patch.object(pm, "gh", side_effect=["ok"] + [subprocess.CalledProcessError(1, "gh")]*4) as gh:
            with self.assertRaises(subprocess.CalledProcessError):
                pm.wyslij("owner/repo", "tag", archive, KLUCZ, 14)
            self.assertEqual(gh.call_count, 5)
            self.assertTrue(all(c.args[:2] == ("release", "upload") for c in gh.call_args_list))

    def test_real_checkpoint_budget(self):
        # #224, values from Unity at 4096-renderer intervals. Replaying samples
        # establishes a stopping boundary, not an estimate of real Unity allocation.
        values = [15.0, 14.4, 13.5, 12.7, 10.9, 10.9, 10.9, 9.6, 9.1, 3.1, 3.1, 3.1,
                  2.9, 2.9, 2.8, 1.3, 0.0]
        code = Path(__file__).with_name("r1-checkpoint-224.patch").read_text()
        minimum, threshold = map(int, re.search(r"ZapasZapisu = (\d+), ZapasPorcji = (\d+)", code).groups())
        batch = int(re.search(r"PorcjaOpraw = (\d+)", code).group(1))
        self.assertEqual(batch, 128)
        self.assertEqual(next(i*4096 for i, n in enumerate(values) if n < threshold), 12288)
        self.assertGreaterEqual(minimum, 6)
        self.assertGreaterEqual(threshold - (9.1 - 3.0), minimum + 0.89)
        # Include both encrypted archive and upload part, scene, temporary BPS1 payload.
        self.assertGreaterEqual(9 * 1024**3, 2348043024 + pm.PART_BYTES + 211 * 1024**2 + 135931 * 1024)
