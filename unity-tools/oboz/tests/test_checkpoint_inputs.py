"""Clean-runner regression for #81: rebuilt or cached FBX imports have identical inputs."""
import hashlib
import json
import os
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import checkpoint_inputs as ci
import world


def put(root, name, data):
    dest = root / name
    dest.parent.mkdir(parents=True, exist_ok=True)
    dest.write_bytes(data)
    return dict(path=name, bytes=len(data), sha256=hashlib.sha256(data).hexdigest())


class CleanRunner(unittest.TestCase):
    folder = ci.SOURCE[0] + "characters/fixture/"
    texture = folder + "model.fbm/Color.png"
    fbx = folder + "model.fbx"
    raw = ci.MAGIC[".png"] + b"exact binary source"
    model = b"FBX" + ci.MAGIC[".png"] + b"other image" + raw + b"more content"

    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.base = Path(work.name)
        self.old = self.base / "old/unity-city"
        self.new = self.base / "new/unity-city"
        inputs = [put(self.old, self.texture, self.raw), put(self.old, self.texture + ".meta", b"original GUID"),
                  put(self.old, self.fbx, self.model)]
        put(self.new, self.fbx, self.model)
        files = [put(self.old, "Assets/PlayableGenerated/Oboz/" + s + ext, b"data")
                 for s in ci.SCENES for ext in ("", ".meta")]
        self.state = dict(files=files, inputFiles=inputs)
        key = patch.dict(os.environ, {"KLUCZ": "unit-test-only"})
        key.start()
        self.addCleanup(key.stop)

    def transfer(self, legacy=False):
        put(self.old, ci.STATE, json.dumps(self.state).encode())
        archive = self.base / "world.enc"
        with patch.object(world, "is_sidecar", return_value=False) if legacy else patch.object(world, "is_sidecar", ci.is_sidecar):
            world.run("pack", self.old, archive)
        world.run("restore-checked", self.new, archive)

    def test_old_snapshot_recovers_from_verified_fbx_by_hash(self):
        self.transfer(True)
        self.assertFalse((self.new / self.texture).exists())
        self.assertEqual(ci.check(self.new)["recoverable"], 1)
        self.assertEqual((self.new / self.texture).read_bytes(), self.raw)
        self.assertEqual((self.new / (self.texture + ".meta")).read_bytes(), b"original GUID")
        self.assertEqual(ci.check(self.new)["recoverable"], 0)

    def test_new_encrypted_snapshot_contains_only_listed_sidecars(self):
        other = self.texture.replace("Color.png", "unused.png")
        put(self.old, other, b"not part of this scene")
        self.transfer()
        self.assertEqual((self.new / self.texture).read_bytes(), self.raw)
        self.assertFalse((self.new / other).exists())
        self.assertEqual(ci.check(self.new)["unresolved"], 0)

    def test_named_pbr_copy_must_match_digest(self):
        self.transfer(True)
        with patch.object(ci, "embedded", return_value=None):
            put(self.new, self.folder + "basecolor.png", b"x" * len(self.raw))
            with self.assertRaises(ValueError):
                ci.check(self.new)
            self.assertFalse((self.new / self.texture).exists())

    def test_changed_fbx_rejected(self):
        self.transfer(True)
        put(self.new, self.fbx, self.model + b"unexpected")
        with self.assertRaises(ValueError):
            ci.check(self.new)
        self.assertFalse((self.new / self.texture).exists())

    def test_no_partial_repair_when_other_sources_are_missing(self):
        self.state["inputFiles"] += [put(self.old, self.folder + name, b"missing") for name in ("a.wav", "b.txt")]
        self.transfer(True)
        report = self.base / "report.json"
        with self.assertRaises(ValueError):
            ci.check(self.new, report)
        self.assertEqual(json.loads(report.read_text())["unresolved"], 2)
        self.assertFalse((self.new / self.texture).exists())

    def test_invalid_sidecar_fails_pack(self):
        put(self.old, self.texture, b"changed")
        with self.assertRaises(ValueError):
            self.transfer()

    def test_existing_authored_file_not_overwritten(self):
        put(self.new, self.texture, b"authored")
        self.transfer()
        with self.assertRaises(ValueError):
            ci.check(self.new)
        self.assertEqual((self.new / self.texture).read_bytes(), b"authored")

    def test_missing_scene_or_conflicting_duplicate(self):
        self.state["files"].pop()
        with self.assertRaises(ValueError):
            ci.records_for(self.state)
        self.state["inputFiles"].append(self.state["inputFiles"][1])
        with self.assertRaises(ValueError):
            ci.records_for(self.state)

    def test_forbid_links_or_escape_but_allow_exact_external_generator_root(self):
        (self.new / "Assets/link").symlink_to(self.new / "Assets/Source")
        for path in ("../secret", "Assets/link/item", "../" + ci.GEN + "../../key",
                     "/tmp/missing", "Assets/a/../b", "Assets\\a.png"):
            with self.subTest(path=path), self.assertRaises(ValueError):
                ci.path_for(self.new, path)
        self.assertEqual(ci.path_for(self.new, "../" + ci.GEN + "mesh.bin"), self.new.parent / ci.GEN / "mesh.bin")
        self.assertFalse(ci.is_sidecar(self.folder + "model.fbm/test.cs"))
        self.assertFalse(ci.is_sidecar("Assets/Editor/unsafe.fbm/Color.png"))

    def test_unregistered_generated_mesh_and_new_script_detected(self):
        self.transfer(True)
        put(self.new, "Assets/Unexpected.cs", b"code")
        put(self.new.parent, ci.GEN + "unexpected.bin", b"new mesh")
        report = self.base / "report.json"
        with self.assertRaises(ValueError):
            ci.check(self.new, report)
        self.assertEqual(json.loads(report.read_text())["unresolved"], 2)

    def test_scene_dependency_hash_checked(self):
        self.transfer()
        put(self.new, self.state["files"][0]["path"], b"other scene")
        with self.assertRaises(ValueError):
            ci.check(self.new)
