"""Exercise the actual production preflight with the live controller and fixture files."""
import json
import sys
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "unity-tools/oboz/tarcze"))
from sprawdz_klipy_oboza import parse_slots, verify


class LivePadClipPreflight(unittest.TestCase):
    def setUp(self):
        self.source = (ROOT / "unity-city/Assets/Oboz/BraxObozTarcze.cs").read_text(encoding="utf-8")
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.base = Path(self.tmp.name)
        self.slots = parse_slots(self.source)
        self.actions = []
        for i, (_, choices) in enumerate(self.slots):
            path = f"action-{i}.bytes"
            (self.base / path).write_bytes(b"fixture")
            self.actions.append({"id": choices[0], "file": path})
        (self.base / "fighter.json").write_text(json.dumps({"actions": self.actions}))

    def test_live_four_slots_and_original_clip_names(self):
        self.assertEqual(self.slots, [
            ("LeftHand", ["LIGHT_PUNCH"]), ("RightHand", ["DOUBLE_PUNCH"]),
            ("RightFoot", ["HEAVY_KICK"]), ("RightFoot", ["LIGHT_KICK"])])
        self.assertEqual(verify(self.source, self.base), 4)

    def test_missing_clip_blocks_build(self):
        (self.base / self.actions[-1]["file"]).unlink()
        with self.assertRaisesRegex(ValueError, "brak oryginalnych klipów"):
            verify(self.source, self.base)

    def test_empty_clip_blocks_build(self):
        (self.base / self.actions[0]["file"]).write_bytes(b"")
        with self.assertRaisesRegex(ValueError, "brak oryginalnych klipów"):
            verify(self.source, self.base)

    def test_old_six_slot_count_rejected(self):
        with self.assertRaisesRegex(ValueError, "4 aktywne sloty"):
            parse_slots(self.source.replace("LiczbaCiosow=4", "LiczbaCiosow=6"))

    def test_duplicate_clip_rejected(self):
        with self.assertRaisesRegex(ValueError, "powtórzony klip"):
            parse_slots(self.source.replace('new[]{"DOUBLE_PUNCH"}', 'new[]{"LIGHT_PUNCH"}'))
