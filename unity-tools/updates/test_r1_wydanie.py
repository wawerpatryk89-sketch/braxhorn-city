"""R1 bez Unity. Odtwarzanie na świeżej maszynie wymaga zgodnego świata i Library."""
import contextlib
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

import yaml
import etap_r1
import unity_cache
import r1_zrodla

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "unity-tools/claude"))
import android_build_cache
import rejon_buildu


class Wydanie(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.projekt = self.root / "unity-city"
        self.projekt.mkdir()
        self.write("Assets/Source/test.bin", "baza")
        # R1_SHA_BAZY ustawia prawdziwy przebieg eksportu. Test podaje własne SHA (#256).
        env = patch.dict(os.environ, R1_SERIA="41", GITHUB_SHA="b"*40, GITHUB_OUTPUT="",
                         R1_SHA_BAZY="", KLUCZ="synthetic-test-password")
        env.start()
        self.addCleanup(env.stop)
        self.jobs = yaml.safe_load((ROOT / r1_zrodla.WORKFLOW).read_text())["jobs"]
        self.kroki = {s.get("id"): s for s in self.jobs["android-apk"]["steps"]}

    def write(self, name, data):
        file = self.projekt / name
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_text(data)
        return file

    def keys(self):
        with contextlib.redirect_stdout(io.StringIO()):
            return (rejon_buildu.klucz(self.projekt, "miasto", "android", "6000.0.58f2"),
                    unity_cache.profile(self.projekt, "miasto", "6000.0.58f2"))

    def test_nowa_seria_lub_commit_wykluczaja_odtworzenie_poprzednika(self):
        key, profile = self.keys()
        with self.assertRaisesRegex(ValueError, "bez profilu"):
            unity_cache.extract(io.BytesIO(), self.root, profile, legacy=True)
        with patch.dict(os.environ, GITHUB_RUN_ID="42"):
            self.assertEqual(self.keys(), (key, profile))
        for change in (dict(R1_SERIA="42"), dict(GITHUB_SHA="c"*40)):
            with patch.dict(os.environ, **change):
                other, now = self.keys()
                self.assertNotEqual(key, other)
                self.assertNotEqual(profile["key"], now["key"])
                self.assertFalse(unity_cache.compatible(profile, now, profile["key"]))
        with patch.dict(os.environ, R1_SERIA="nie-id"), self.assertRaises(ValueError):
            self.keys()

    def test_przekazanie_tekstur_i_weryfikacja_na_nowej_maszynie(self):
        key, profile = self.keys()
        scene = "Assets/PlayableGenerated/Miasto.unity"
        self.write(scene, "scena")
        self.write(scene + ".meta", "guid: abc")
        self.write("Assets/PlayableGenerated/pamiec-rejonu.json", json.dumps(dict(
            klucz=key, rejon="miasto", platforma="Android", sceny=[scene], zaleznosci=[scene],
            ustawieniaNaDysku=True, ustawienia={"przestrzenBarw": 1})))
        for name in ("ProjectSettings", "QualitySettings"):
            self.write("ProjectSettings/" + name + ".asset", "settings")
        for name in ("unity-premium-report", "source-refinements"):
            self.write("Assets/Source/Premium/" + name + ".json", "{}")
        markers = ["Assets/PlayableGenerated/r1-tekstury.txt", "Library/BraxR1TexturesReady.txt"]
        for m in markers:
            self.write(m, key)
        other = self.root / "eksport"
        other.mkdir()
        archive = self.root / "test.enc"
        world = io.BytesIO()
        scope = "6000.0.58f2-Android-miasto"
        with contextlib.redirect_stdout(io.StringIO()):
            unity_cache.pack(self.projekt, archive, profile)
            unity_cache.restore(other, archive, profile)
            android_build_cache.pack(self.projekt, world, scope, key, world_only=True)
            world.seek(0)
            self.assertTrue(android_build_cache.restore(other, world, scope, key, world_only=True))
        etap_r1.wznow(other, key, "eksport", True, True)
        for swiat, library in ((True, False), (False, True)):
            with self.assertRaises(ValueError):
                etap_r1.wznow(other, key, "eksport", swiat, library)
        for marker in markers:
            (other / marker).write_text("poprzednie wydanie")
            with self.assertRaises(ValueError):
                etap_r1.wznow(other, key, "eksport", True, True)
            (other / marker).write_text(key)

    def test_eksport_tylko_po_wyslaniu_teksturowanego_swiata_i_library(self):
        key = "wydanie-41"
        self.write("build/Android/etap-tekstury.txt", key)
        output = self.root / "next"
        env = dict(os.environ, GITHUB_OUTPUT=str(output), IMPORT="", TEKSTURY="true",
                   POSTEP="", SWIAT="", WZNOW="swiat", ZAPIS_SWIATA="success",
                   WORLD_KEY=key, LIBRARY_DURABLE="true", LIBRARY_PACK="true")
        for change in ({"LIBRARY_DURABLE":"false"}, {"LIBRARY_PACK":""},
                       {"ZAPIS_SWIATA":"failure"}, {"WORLD_KEY":"inny"},
                       {"WZNOW":"eksport"}, {}):
            with self.subTest(change=change):
                result = subprocess.run(["bash", "-e", "-c", self.kroki["etap_r1"]["run"]],
                    cwd=self.projekt, env={**env, **change}, capture_output=True)
                self.assertEqual(result.returncode == 0, not change, result.stderr)
                self.assertEqual(output.exists(), not change)
        self.assertEqual(output.read_text(), "nastepny=eksport\n")
        self.assertIn("steps.etap.outputs.tekstury == 'true'", self.kroki["world_pack"]["if"])
        self.assertIn("inputs.wznow == 'eksport'", self.kroki["gradle_pack"]["if"])
        self.assertIn("steps.etap.outputs.tekstury != 'true'", self.kroki["gradle_pack"]["if"])
        self.assertNotIn("gradle:", self.jobs["gradle-r1"]["if"])
        self.assertEqual(self.jobs["gradle-r1"]["env"]["R1_SOURCE"], "${{ github.sha }}")

    def test_pierwszy_etap_nie_siega_po_stare_zapisy(self):
        for name in ("durable_migracja", "legacy_cache", "world_cache", "postep_restore",
                     "bibl_and", "durable_download"):
            self.assertIn("env.R1_SERIA == ''", self.kroki[name]["if"])
        self.assertNotIn("--accept-world-key", self.kroki["world_restore"]["run"])
        self.assertNotIn("RESTORE_KEY=", self.kroki["postep_restore"]["run"])
        self.assertIn("przygotuj_tekstury=tak", self.kroki["r1_resume"]["run"])


if __name__ == "__main__":
    unittest.main()
