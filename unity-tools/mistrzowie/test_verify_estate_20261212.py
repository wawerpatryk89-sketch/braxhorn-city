"""Regression tests for the flat estate plots in Miasto Mistrzów #114."""
from contextlib import redirect_stdout
import errno
import importlib.util
import io
import json
import os
from pathlib import Path
import struct
import subprocess
import tempfile
import textwrap
import unittest
from unittest.mock import patch

from PIL import Image

import verify_estate as estate


WF = (estate.ROOT / ".github/workflows/mistrzowie-apk.yml").read_text(encoding="utf-8")


class EstateTests(unittest.TestCase):
    def setUp(self):
        # Negative fixtures must not emit GitHub Actions annotations.
        self.enterContext(redirect_stdout(io.StringIO()))
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name)
        self.folder = self.root / estate.ESTATE
        self.tree = self.folder / "models/drzewo_verdant/drzewo_verdant.glb"
        self.tree.parent.mkdir(parents=True)
        self.tree.write_bytes(struct.pack("<4sII", b"glTF", 2, 12))
        scripts = self.root / "unity-tools/claude"
        scripts.mkdir(parents=True)
        for name in estate.SCRIPTS:
            (scripts / name).write_bytes((estate.ROOT / "unity-tools/claude" / name).read_bytes())

    def fixtures(self):
        self.manifest = self.folder / "osiedle-sources.json"
        self.textures = ["white_stucco_02", "large_grey_tiles", "wood_floor"]
        self.models = ["metal_office_desk", "sofa_03"]
        data = {"textures": dict.fromkeys(self.textures + ["grass004", "kepy_atlas"], "ok"),
                "models": dict.fromkeys(self.models, 2)}
        self.manifest.write_text(json.dumps(data))
        for model in self.models:
            folder = self.folder / "models" / model
            folder.mkdir()
            (folder / (model + ".gltf")).write_text(json.dumps({
                "meshes": [{}], "buffers": [{"uri": "data.bin", "byteLength": 4}]}))
            (folder / "data.bin").write_bytes(b"1234")
        files = [self.folder / "textures" / key / fn
                 for key in self.textures + ["grass004"] for fn in estate.MAPS]
        files += [self.folder / "signs" / (name + ".png") for name in estate.SIGNS]
        files += [self.tree.parent / "liscie.png", self.tree.parent / "kora.png",
                  self.folder / "detail/kepy_atlas.png"]
        for path in files:
            path.parent.mkdir(parents=True, exist_ok=True)
            Image.new("RGB", (2, 2)).save(path)
        (self.folder / "detail/kepy_atlas.json").write_text('{"komorki":[{}]}')

    def test_sparse_checkout_needs_the_downloader_and_the_original_glb(self):
        estate.checkout(self.root)
        self.tree.write_text("version https://git-lfs.github.com/spec/v1")
        with self.assertRaisesRegex(ValueError, "GLB"):
            estate.checkout(self.root)
        (self.root / "unity-tools/claude/fetch_osiedle.py").unlink()
        with self.assertRaisesRegex(ValueError, "fetch_osiedle"):
            estate.checkout(self.root)

    def test_complete_and_incomplete_critical_sources(self):
        self.fixtures()
        self.assertEqual([], estate.verify(self.folder, self.textures, self.models))
        (self.folder / "textures/white_stucco_02/albedo.jpg").unlink()
        (self.folder / "models/metal_office_desk/data.bin").write_bytes(b"1")
        with self.assertRaisesRegex(ValueError, "white_stucco_02.*metal_office_desk"):
            estate.verify(self.folder, self.textures, self.models)

    def test_quality_warnings_do_not_remove_buildings(self):
        self.fixtures()
        data = json.loads(self.manifest.read_text())
        data["textures"]["wood_floor"] = "BRAK: missing map"
        data["models"]["sofa_03"] = "BRAK gltf"
        self.manifest.write_text(json.dumps(data))
        (self.folder / "signs/us_rejestracja.png").unlink()
        (self.folder / "textures/large_grey_tiles/normal.jpg").write_bytes(b"bad")
        desk = self.folder / "models/metal_office_desk/metal_office_desk.gltf"
        desk.write_text(json.dumps(dict(json.loads(desk.read_text()), images=[{"uri": "missing.jpg"}])))
        findings = estate.verify(self.folder, self.textures, self.models)
        self.assertEqual({"sofa_03", "wood_floor", "us_rejestracja", "large_grey_tiles", "metal_office_desk"},
                         {finding.split(":")[0] for finding in findings})
        self.manifest.write_text("{}")
        with self.assertRaisesRegex(ValueError, "osiedle-sources"):
            estate.verify(self.folder, self.textures, self.models)

    def test_fetch_keeps_the_originals_after_optional_downloads_fail(self):
        loader = importlib.util.spec_from_file_location("fetch_osiedle", self.root / "unity-tools/claude/fetch_osiedle.py")
        fetch = importlib.util.module_from_spec(loader)
        loader.loader.exec_module(fetch)
        fetch.ROOT = self.folder
        fetch.TEXTURES = dict.fromkeys(["wood_floor", "white_stucco_02", "large_grey_tiles"], "ok")
        fetch.MODELS = ["sofa_03", "metal_office_desk", "dining_chair_02"]
        content = io.BytesIO()
        Image.new("RGB", (2, 2)).save(content, "PNG")

        def metadata(key):
            if key in ("white_stucco_02", "large_grey_tiles"):
                return {k: {"2k": {"jpg": {"url": k}}} for k in ("Diffuse", "Rough", "nor_gl")}
            if key in ("metal_office_desk", "dining_chair_02"):
                files = {"missing.jpg": {"url": "missing.jpg"}, "mesh.bin": {"url": "mesh.bin"}}
                return {"gltf": {"1k": {"gltf": {"url": "asset.gltf", "include": files}}}}
            raise OSError("offline")

        def body(key):
            if key in ("Diffuse", "Rough"):
                return content.getvalue()
            if key == "asset.gltf":
                return json.dumps({"meshes": [{}], "buffers": [{"uri": "mesh.bin", "byteLength": 4}],
                                   "images": [{"uri": "missing.jpg"}]}).encode()
            if key == "mesh.bin":
                return b"data"
            raise OSError("offline")

        report = {"textures": {}, "models": {}}
        with patch.object(fetch, "files", metadata), patch.object(fetch, "get", body):
            with self.assertRaises(OSError):  # Other regions keep R2's original error handling.
                fetch.fetch_materials(report)
            fetch.fetch_materials(report, mistrzowie=True)
        self.assertEqual(2, report["models"]["metal_office_desk"])
        self.assertEqual(2, report["models"]["dining_chair_02"])
        self.assertTrue(report["models"]["sofa_03"].startswith("BRAK"))
        for key in ("wood_floor", "grass004", "sky"):
            self.assertTrue(report["textures"][key].startswith("BRAK"))
        (self.folder / "osiedle-sources.json").write_text(json.dumps(report))
        estate.verify(self.folder, fetch.TEXTURES, fetch.MODELS)
        (self.folder / "models/metal_office_desk/mesh.bin").unlink()
        with self.assertRaisesRegex(ValueError, "metal_office_desk"):
            estate.verify(self.folder, fetch.TEXTURES, fetch.MODELS)
        with self.assertRaises(OSError), fetch.source(True, {}, "test"):
            raise OSError(errno.ENOSPC, "disk full")

    def test_r2_uses_only_its_step_token_after_verifying_the_estate(self):
        before, remaining = WF.split("- &mm_estate_services", 1)
        estate_step = before.split("- &mm_estate\n", 1)[1]
        self.assertIn("fetch_osiedle.py --mistrzowie", estate_step)
        self.assertIn("verify_estate.py", estate_step)
        self.assertNotIn("GH_TOKEN", estate_step)
        services = remaining.split("- &mm_road_signs", 1)[0]
        self.assertIn("GH_TOKEN: ${{ github.token }}", services)
        self.assertNotIn("KLUCZ", services)
        command = services.split("run: |", 1)[1].strip()
        self.assertIn('python3 unity-tools/mistrzowie/osiedle_uslugi.py || echo "::warning::', command)
        self.assertNotIn("TOKEN", command)
        self.assertEqual(1, len(command.splitlines()))
        self.assertIn("- *mm_estate\n      - *mm_estate_services", WF)

    def test_new_world_uses_local_grass_batches_and_separate_world_key(self):
        start = WF.index("id: swiat_klucz")
        key = WF[start:WF.index("- &mm_world_restore", start)]
        self.assertIn("osiedle-v1", key)
        self.assertIn('"$SOURCE_SHA"', key)
        start = WF.index("id: swap_2bc")
        swap = WF[start:WF.index("gib=$(", start)]
        self.assertIn("steps.czas_2b.outcome == 'success'", swap)
        script = textwrap.dedent(swap.split("run: |\n", 1)[1]).replace("${{ steps.phases.outcome }}", "skipped")
        scene = self.root / "unity-city/Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Explore.unity"
        scene.parent.mkdir(parents=True)
        scene.write_text("scene")
        (self.root / "unity-city/mistrzowie-2a.json").write_text("{}")
        (self.root / "ci_czesc2.patch").write_text("patch")
        hashes = []
        for sha in ("a" * 40, "b" * 40):
            (self.root / "unity-city/mistrzowie.source-commit").write_text(sha)
            subprocess.run(["bash", "-c", script], check=True, cwd=self.root,
                           env=dict(os.environ, RUNNER_TEMP=str(self.root)))
            hashes.append((self.root / "unity-city/mistrzowie-grass-key.txt").read_text().strip())
        self.assertNotEqual(*hashes)
        self.assertIn("steps.swap_2bc.outcome == 'success' && '-braxGrassBatches'", WF)


if __name__ == "__main__":
    unittest.main()
