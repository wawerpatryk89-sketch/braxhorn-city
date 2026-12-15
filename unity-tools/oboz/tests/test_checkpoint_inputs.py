"""Clean-runner regressions for #81 (FBX) and #82 (saved import settings)."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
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

    def transfer(self, legacy=False, exact=False):
        put(self.old, ci.STATE, json.dumps(self.state).encode())
        archive = self.base / "world.enc"
        with patch.object(world, "is_sidecar", return_value=False) if legacy else patch.object(world, "is_sidecar", ci.is_sidecar):
            world.run("pack", self.old, archive)
        world.run("restore-checked", self.new, archive, exact_resume=exact)

    screen = "Assets/Oboz/Textures/BraxhornTreadmillScreen.jpg"
    stub = b"fileFormatVersion: 2\nguid: e9b54b3c23c94b22b606bf663ce51dc9\n"
    recipe = stub + b"TextureImporter:\n  textureType: 0\n"
    saved = recipe + b"  npotScale: 0\n"

    def importer(self, name, before, after):
        group = "inputFiles" if name.startswith(ci.SOURCE) else "files"
        self.state[group].extend([put(self.old, name, self.raw), put(self.old, name + ".meta", after)])
        put(self.new, name, self.raw)
        put(self.new, name + ".meta", before)

    def checkout(self):
        for args in (["init", "-q"], ["add", "unity-city"],
                     ["-c", "user.name=Fixture", "-c", "user.email=test@example.invalid",
                      "commit", "--no-gpg-sign", "-qm", "clean checkout"]):
            subprocess.run(["git", *args], cwd=self.new.parent, check=True)

    def forest_inputs(self):
        textures, prototypes = [], []
        self.state["inputFiles"].append(put(self.old, ci.PACKAGES, b"manifest"))
        put(self.new, ci.PACKAGES, b"manifest")
        self.state["inputFiles"].append(put(self.old, ci.LOCK, b"locked"))
        for index, name in enumerate(sorted(world.ATLASES)):
            self.importer(name, self.recipe, self.saved)
            (self.new / name).unlink()
            saved = self.raw + bytes([index])
            rec = put(self.old, name, saved)
            self.state["inputFiles"][-2] = rec
            copy = "Assets/PlayableGenerated/Oboz/Vegetation/Billboard-" + str(index) + ".png"
            put(self.old, copy, saved)
            row = dict(bytes=rec["bytes"], sha256=rec["sha256"])
            textures.append(dict(row, file=name[len(world.VEG):]))
            prototypes.append(dict(billboard=dict(row, relativeFile=name[len(world.VEG):])))
        catalog = dict(textures=textures, prototypes=prototypes, sourceInstallFileBytes=1000)
        raw = lambda: (json.dumps(catalog, ensure_ascii=False, indent=2) + "\n").encode()
        self.state["inputFiles"].append(put(self.old, world.CATALOG, raw()))
        self.checkout()  # .meta files are tracked, renders are not.
        for index, name in enumerate(sorted(world.ATLASES)):
            rec = put(self.new, name, self.raw + b"fresh")
            catalog["sourceInstallFileBytes"] += rec["bytes"] - textures[index]["bytes"]
            for row in (textures[index], prototypes[index]["billboard"]):
                row.update(bytes=rec["bytes"], sha256=rec["sha256"])
        put(self.new, world.CATALOG, raw())

    def old_forest_transfer(self):
        # Reproduce the absence of generated inputs in the #80 archive.
        with patch.object(world, "GENERATED", set()), patch.object(world, "is_sidecar", return_value=False):
            put(self.old, ci.STATE, json.dumps(self.state).encode())
            world.run("pack", self.old, self.base / "world.enc")
        with patch.dict(os.environ, GITHUB_ACTIONS="true"):
            world.run("restore-checked", self.new, self.base / "world.enc", exact_resume=True)

    def test_83_all_six_differences_and_verified_upm_bootstrap(self):
        self.forest_inputs()
        self.old_forest_transfer()
        report = self.base / "report.json"
        with self.assertRaises(ValueError):
            ci.check(self.new, report)
        self.assertEqual(json.loads(report.read_text())["differences"], ["missing " + ci.LOCK])
        result = ci.check(self.new, report, bootstrap_80=True)
        self.assertEqual((result["pendingUPM"], result["recoverable"]), (1, 1))
        with self.assertRaises(ValueError):
            ci.verify_lock(self.new, report)
        put(self.new, ci.LOCK, b"edited")
        with self.assertRaises(ValueError):
            ci.verify_lock(self.new, report)
        with self.assertRaises(ValueError):
            ci.check(self.new, report, bootstrap_80=True)
        put(self.new, ci.LOCK, b"locked")
        ci.verify_lock(self.new, report)
        self.assertEqual(ci.check(self.new)["unresolved"], 0)

    def test_new_world_retains_original_renders_without_unity_copies_and_lock(self):
        self.forest_inputs()
        for copy in (self.old / "Assets/PlayableGenerated/Oboz/Vegetation").glob("*.png"):
            copy.unlink()
        with patch.dict(os.environ, GITHUB_ACTIONS="true"):
            self.transfer(exact=True)
        self.assertEqual(ci.check(self.new)["pendingUPM"], 0)
        for name in world.GENERATED:
            self.assertEqual((self.new / name).read_bytes(), (self.old / name).read_bytes())

    def test_unverified_old_copy_does_not_partially_install(self):
        self.forest_inputs()
        put(self.old, "Assets/PlayableGenerated/Oboz/Vegetation/Billboard-1.png", self.raw + b"x")
        with self.assertRaisesRegex(ValueError, "byte-identical"):
            self.old_forest_transfer()
        for name in world.ATLASES:
            self.assertEqual((self.new / name).read_bytes(), self.raw + b"fresh")
        self.assertFalse((self.new / ci.STATE).exists())

    def test_old_catalog_unrelated_change_rejected(self):
        self.forest_inputs()
        file = self.new / world.CATALOG
        file.write_bytes(file.read_bytes().replace(b"1008", b"1009"))
        with self.assertRaisesRegex(ValueError, "catalog"):
            self.old_forest_transfer()

    def test_tracked_render_not_replaced(self):
        self.forest_inputs()
        subprocess.run(["git", "add", "-f", sorted(world.ATLASES)[0]], cwd=self.new, check=True)
        with self.assertRaisesRegex(ValueError, "authored input"):
            self.old_forest_transfer()

    def test_unsafe_or_changed_packages_rejected(self):
        self.forest_inputs()
        put(self.new, ci.PACKAGES, b"changed")
        with self.assertRaisesRegex(ValueError, "package inputs"):
            self.old_forest_transfer()
        self.assertFalse((self.new / ci.LOCK).exists())

    def test_untracked_local_render_preserved(self):
        self.forest_inputs()
        with patch.dict(os.environ, GITHUB_ACTIONS="false"):
            with self.assertRaisesRegex(ValueError, "authored input"):
                self.transfer(exact=True)
        self.assertFalse((self.new / ci.LOCK).exists())

    def test_nonexact_restore_leaves_local_render_and_package_files_alone(self):
        self.forest_inputs()
        self.transfer()
        for name in world.ATLASES:
            self.assertEqual((self.new / name).read_bytes(), self.raw + b"fresh")
        self.assertFalse((self.new / ci.LOCK).exists())

    def test_bootstrap_not_allowed_without_package_records(self):
        self.transfer()
        with self.assertRaisesRegex(ValueError, "bootstrap"):
            ci.check(self.new, self.base / "report.json", bootstrap_80=True)

    def test_exact_resume_restores_verified_importers_and_old_fbx_together(self):
        forest = ci.SOURCE[0] + "environment/vegetation/forest.png"
        for name in (self.screen, forest):
            self.importer(name, self.recipe, self.saved)
        self.checkout()
        shop = "Assets/Source/Prywatne/Miasto/sklep_sprzet_01/_tekstury/color.jpg"
        chef = "Assets/Source/Rocketbox/Chef.fbx"
        self.importer(shop, self.stub, self.saved)
        self.importer(chef, self.stub, self.stub + b"ModelImporter:\n  serializedVersion: 22200\n")
        self.transfer(legacy=True, exact=True)
        self.assertEqual(ci.check(self.new)["recoverable"], 1)
        for name in (self.screen, forest, shop, chef):
            self.assertEqual((self.new / (name+".meta")).read_bytes(), (self.old / (name+".meta")).read_bytes())
        world.run("restore-checked", self.new, self.base / "world.enc", exact_resume=True)
        self.assertEqual(ci.check(self.new)["unresolved"], 0)

    def test_cache_preserves_original_recipe_and_strict_audit_rejects_it(self):
        self.importer(self.screen, self.recipe, self.saved)
        self.checkout()
        self.transfer()
        self.assertEqual((self.new / (self.screen + ".meta")).read_bytes(), self.recipe)
        with self.assertRaises(ValueError):
            ci.check(self.new)

    def test_edited_recipe_and_changed_pixels_are_preserved_and_block(self):
        forest = ci.SOURCE[0] + "tree.png"
        for name in (self.screen, forest):
            self.importer(name, self.recipe, self.saved)
        self.checkout()
        custom = self.recipe + b"  isReadable: 1\n"
        put(self.new, self.screen + ".meta", custom)
        put(self.new, forest, b"z" * len(self.raw))
        self.transfer(exact=True)
        self.assertEqual((self.new / (self.screen + ".meta")).read_bytes(), custom)
        self.assertEqual((self.new / (forest + ".meta")).read_bytes(), self.recipe)
        with self.assertRaises(ValueError):
            ci.check(self.new)

    def test_invalid_or_duplicate_guid_wrong_type_and_untracked_settings_block(self):
        for i, value in enumerate([self.saved.replace(b"e9b54", b"09b54"), self.saved + self.stub,
                                   self.saved.replace(b"TextureImporter", b"ModelImporter"),
                                   self.saved + b"TextureImporter:\n"]):
            self.importer(self.screen + str(i) + ".png", self.recipe, value)
        self.checkout()
        self.importer(self.screen, self.recipe, self.saved)
        self.transfer(exact=True)
        report = self.base / "report.json"
        with self.assertRaises(ValueError):
            ci.check(self.new, report)
        self.assertEqual(json.loads(report.read_text())["importerChecks"], 5)

    def test_bad_staged_hash_and_linked_input_do_not_replace_importer(self):
        name = ci.SOURCE[0] + "test.png"
        self.importer(name, self.recipe, self.saved)
        self.checkout()
        put(self.old, name + ".meta", self.saved.replace(b"Scale: 0", b"Scale: 1"))
        self.transfer(exact=True)
        self.assertEqual((self.new / (name + ".meta")).read_bytes(), self.recipe)
        with self.assertRaises(ValueError):
            ci.check(self.new)
        (self.new / name).unlink()
        (self.new / name).symlink_to(self.old / name)
        with self.assertRaises(ValueError):
            ci.check(self.new)

    def test_all_metadata_and_package_lock_errors_reported_before_recovery(self):
        lock = "Packages/packages-lock.json"
        self.state["inputFiles"].append(put(self.old, lock, b"locked"))
        self.transfer(legacy=True)
        put(self.new, lock, b"edited")
        (self.new / (self.texture + ".meta")).unlink()
        for i in range(33):
            put(self.new, self.folder + str(i) + ".meta", self.stub)
        report = self.base / "report.json"
        with self.assertRaises(ValueError):
            ci.check(self.new, report)
        result = json.loads(report.read_text())
        self.assertEqual((result["unresolved"], result["importerChecks"], len(result["differences"])), (35, 34, 35))
        self.assertFalse((self.new / self.texture).exists())

    def test_exact_resume_requires_checked_mode(self):
        with self.assertRaisesRegex(ValueError, "verified checkpoint"):
            world.run("restore", self.new, self.base / "world.enc", exact_resume=True)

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
