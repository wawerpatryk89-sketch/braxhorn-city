"""R1 source handoff: a missing shared cache must not change a continuation."""
import contextlib
import importlib.util
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile
import unittest
import zipfile
from unittest.mock import patch

import yaml

import etap_r1
import r1_zrodla as sources


ROOT = Path(__file__).resolve().parents[2]
RUN = 49093373083
SHA = "2595d9771f30ad9e75ea0adfaa660ccf04932991"


def fixture():
    return {
        "run": {"id": RUN, "head_sha": SHA, "head_branch": sources.BRANCH,
                "path": sources.WORKFLOW, "event": "workflow_dispatch",
                "head_repository": {"full_name": sources.REPOSITORY}},
        "jobs": {"jobs": [dict(name=name, status="completed", conclusion="success")
                          for name in ("source-imports", "cc0-assets")]},
        "artifacts": {"artifacts": [
            dict(id=index + 1, name=prefix + SHA, size_in_bytes=100,
                 expired=False, digest="sha256:" + "a" * 64,
                 workflow_run={"id": RUN, "head_sha": SHA})
            for index, prefix in enumerate(sources.SOURCES.values())]},
    }


def select(data, run=RUN):
    def fetch(path):
        if "/jobs?" in path:
            return data["jobs"]
        if "/artifacts?" in path:
            return data["artifacts"]
        return data["run"]
    return sources.select(run, fetch)


class SourceSelection(unittest.TestCase):
    def test_immutable_artifacts_are_selected_by_their_origin_commit(self):
        result = select(fixture())
        self.assertEqual(result["run_id"], str(RUN))
        self.assertEqual(result["sha"], SHA)
        self.assertEqual(result["cc0_name"], "claude-cc0-" + SHA)
        self.assertEqual(result["imports_name"], "unity6-original-imports-" + SHA)

    def test_handoff_can_start_while_predecessor_finishes_its_dispatch_job(self):
        data = fixture()
        data["run"].update(status="in_progress", conclusion=None)
        self.assertEqual(select(data)["run_id"], str(RUN))

    def test_wrong_run_repository_branch_workflow_event_or_sha_is_rejected(self):
        changes = {"id": RUN + 1, "head_sha": "bad", "head_branch": "main",
                   "path": ".github/workflows/mistrzowie-apk.yml", "event": "pull_request",
                   "head_repository": {"full_name": "somebody/fork"}}
        for field, value in changes.items():
            with self.subTest(field=field), self.assertRaises(ValueError):
                data = fixture()
                data["run"][field] = value
                select(data)

    def test_source_jobs_must_have_succeeded(self):
        for jobs in ([], [fixture()["jobs"]["jobs"][0]]):
            data = fixture()
            data["jobs"]["jobs"] = jobs
            with self.assertRaises(ValueError):
                select(data)
        for status, conclusion in (("completed", "failure"), ("in_progress", None),
                                   ("completed", "skipped")):
            data = fixture()
            data["jobs"]["jobs"][1].update(status=status, conclusion=conclusion)
            with self.assertRaises(ValueError):
                select(data)

    def test_missing_ambiguous_expired_empty_or_unidentified_artifacts_fail_closed(self):
        changes = {"expired": True, "size_in_bytes": 0, "id": 0, "digest": "",
                   "name": "claude-cc0-another-commit",
                   "workflow_run": {"id": RUN + 1, "head_sha": SHA}}
        for field, value in changes.items():
            with self.subTest(field=field), self.assertRaises(ValueError):
                data = fixture()
                data["artifacts"]["artifacts"][1][field] = value
                select(data)
        for artifacts in ([], fixture()["artifacts"]["artifacts"] * 2):
            data = fixture()
            data["artifacts"]["artifacts"] = artifacts
            with self.assertRaises(ValueError):
                select(data)

    def test_invalid_run_id_is_rejected_before_api_access(self):
        def forbidden(_):
            self.fail("Malformed input must not reach GitHub")
        for value in ("", "0", "../1", "1\n2", "-2", "1?x=y"):
            with self.subTest(value=value), self.assertRaises(ValueError):
                sources.select(value, forbidden)

    def test_snapshot_restores_import_key_and_real_changes_are_still_rejected(self):
        spec = importlib.util.spec_from_file_location(
            "r1_key_snapshot_test", ROOT / "unity-tools/claude/rejon_buildu.py")
        region = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(region)
        with tempfile.TemporaryDirectory() as tmp, contextlib.redirect_stdout(io.StringIO()):
            project = Path(tmp) / "unity-city"
            rel = "Assets/Source/Claude/PolyHaven/models/model/model.bin"
            model = project / rel
            model.parent.mkdir(parents=True)
            model.write_bytes(b"exact warm-cache source used by the import")
            archive = Path(tmp) / "source.zip"
            with zipfile.ZipFile(archive, "w") as snapshot:
                snapshot.write(model, rel)
            key = lambda: region.klucz(project, "miasto", "android", "6000.0.58f2")
            imported_key = key()
            marker = project / "Library/BraxR1ImportReady.txt"
            marker.parent.mkdir()
            marker.write_text(imported_key)
            # Reproduce #205: a cold-cache fetch supplies different bytes.
            model.write_bytes(b"newly prepared source after a shared-cache miss")
            self.assertNotEqual(imported_key, key())
            with self.assertRaises(ValueError):
                etap_r1.wznow(project, key(), "import", False, library=True)
            # Restore the original artifact, without changing the key check.
            with zipfile.ZipFile(archive) as snapshot:
                snapshot.extractall(project)
            self.assertEqual(imported_key, key())
            etap_r1.wznow(project, key(), "import", False, library=True)
            model.write_bytes(b"an actual later asset change")
            with self.assertRaises(ValueError):
                etap_r1.wznow(project, key(), "import", False, library=True)


class WorkflowHandoff(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.workflow = yaml.safe_load((ROOT / sources.WORKFLOW).read_text())

    def test_cli_rejects_previous_commit_before_writing_outputs(self):
        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "outputs"
            with patch.dict(os.environ, GITHUB_REPOSITORY=sources.REPOSITORY,
                            GITHUB_REF_NAME=sources.BRANCH, GITHUB_RUN_ID=str(RUN+1),
                            GITHUB_SHA="b"*40, GITHUB_OUTPUT=str(out)), \
                    patch.object(sources, "select", return_value=select(fixture())), \
                    patch("sys.argv", ["r1_zrodla.py", "--run", str(RUN)]):
                with self.assertRaisesRegex(ValueError, "innej wersji"):
                    sources.main()
                self.assertFalse(out.exists())

    def test_continuation_uses_artifacts_and_skips_refetch_and_shared_cache(self):
        for job_name, artifact in (("source-imports", "imports"), ("cc0-assets", "cc0")):
            steps = self.workflow["jobs"][job_name]["steps"]
            downloads = [step for step in steps if step.get("uses", "").startswith("actions/download-artifact@")]
            self.assertEqual(len(downloads), 1)
            download = downloads[0]
            self.assertEqual(download["if"], "inputs.zapis_zrodel != ''")
            self.assertEqual(download["with"]["name"], "${{ steps.zapis_zrodel.outputs." + artifact + "_name }}")
            self.assertEqual(download["with"]["run-id"], "${{ steps.zapis_zrodel.outputs.run_id }}")
            generators = [step for step in steps if "fetch_" in step.get("run", "")]
            self.assertTrue(generators)
            for generator in generators:
                self.assertEqual(generator["if"], "inputs.zapis_zrodel == ''")
            for cache in [s for s in steps if s.get("uses", "").startswith("actions/cache@")]:
                self.assertEqual(cache["if"], "inputs.zapis_zrodel == ''")
            uploads = [step for step in steps if step.get("uses", "").startswith("actions/upload-artifact@")]
            self.assertEqual(len(uploads), 1)
            self.assertNotIn("if", uploads[0])  # every stage carries the snapshot forward

    def test_resume_without_source_snapshot_or_exact_sha_is_rejected(self):
        steps = self.workflow["jobs"]["android-apk"]["steps"]
        check = next(step["run"] for step in steps if step.get("name") == "Potwierdź źródła kontynuacji R1")
        for resume, sha, source_run, success in (("", "", "", True), ("import", SHA, str(RUN), True),
                                               ("import", SHA, "", False), ("import", "b" * 40, str(RUN), False),
                                               ("eksport", SHA, str(RUN), True), ("3:9", SHA, str(RUN), True),
                                               ("gradle:49014060533", SHA, str(RUN), False),
                                               ("", SHA, str(RUN), False)):
            with self.subTest(resume=resume, sha=sha, source_run=source_run):
                env = dict(os.environ, WZNOW=resume, SOURCE_SHA=sha, SOURCE_RUN=source_run, GITHUB_SHA=SHA,
                           BRAX_R1_CERAMIKA="true", SERIA_INPUT=str(RUN-1) if resume else "")
                result = subprocess.run(["bash", "-e", "-c", check], env=env, capture_output=True)
                self.assertEqual(result.returncode == 0, success)

    def test_automatic_dispatch_carries_current_run_as_the_next_source(self):
        step = self.workflow["jobs"]["kontynuacja-r1"]["steps"][0]["run"]
        with tempfile.TemporaryDirectory() as tmp:
            directory = Path(tmp)
            gh = directory / "gh"
            gh.write_text("#!/usr/bin/env python3\nimport json, os, sys\n"
                          "args=sys.argv[1:]\n"
                          "if args[0] == 'api':\n"
                          " print(os.environ['GITHUB_SHA'] if any('/git/ref/' in a for a in args) else '0')\n"
                          "else:\n"
                          " open(os.environ['ARGS_FILE'], 'w').write(json.dumps(args))\n")
            gh.chmod(0o755)
            out = directory / "args.json"
            env = dict(os.environ, PATH=tmp + os.pathsep + os.environ["PATH"], ARGS_FILE=str(out),
                       GITHUB_REPOSITORY=sources.REPOSITORY, GITHUB_REF_NAME=sources.BRANCH,
                       GITHUB_SHA=SHA, GITHUB_RUN_ID=str(RUN + 1), WZNOW="1:3", SERIA=str(RUN))
            subprocess.run(["bash", "-e", "-c", step], env=env, check=True, capture_output=True)
            args = json.loads(out.read_text())
            self.assertIn("zapis_zrodel=" + str(RUN + 1), args)
            self.assertIn("zrodlo=" + SHA, args)
            self.assertIn("wznow=1:3", args)
            self.assertIn("seria_r1=" + str(RUN), args)


if __name__ == "__main__":
    unittest.main()
