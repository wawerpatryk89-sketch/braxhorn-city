"""Pre-Unity checks must fail closed, including skipped tests."""
from pathlib import Path
import unittest

import yaml
from strict_preflight import accepted
from test_checkpoint_118 import decision


class StrictPreflight(unittest.TestCase):
    def test_only_complete_pass_is_accepted(self):
        result = unittest.TestResult()
        case = unittest.FunctionTestCase(lambda: None)
        self.assertFalse(accepted(result, 0))
        case.run(result)
        self.assertTrue(accepted(result, 1))
        self.assertFalse(accepted(result, 2))
        for field in ("skipped", "errors", "failures", "expectedFailures", "unexpectedSuccesses"):
            with self.subTest(field=field):
                outcome = unittest.TestResult()
                case.run(outcome)
                getattr(outcome, field).append((case, "reason"))
                self.assertFalse(accepted(outcome, 1))

    def test_apk_paths_require_same_revision_preflight(self):
        root = Path(__file__).resolve().parents[2]
        workflow = root / ".github/workflows/mistrzowie-apk.yml"
        jobs = yaml.safe_load(workflow.read_text())["jobs"]
        gate = jobs["source-tests"]
        self.assertEqual(gate["uses"], "./.github/workflows/mistrzowie-a1-t11-source-preflight.yml")
        self.assertNotIn("continue-on-error", gate)
        for job in ("mm-import", "prepare-part1", "exploration-apk"):
            self.assertIn("source-tests", jobs[job]["needs"])
            for state in ("skipped", "failure", "cancelled", "success"):
                values = {"needs": {"source-tests": {"result": state},
                                    "prepare-part1": {"result": "skipped"},
                                    "prepare-player": {"result": "skipped"}},
                          "inputs": {"etap": "apk", "commit": "a"*40,
                                     "pelne_zapisy": job == "mm-import",
                                     "wznow_po_110": job == "prepare-part1"},
                          "github": {"event_name": "workflow_dispatch", "sha": "a"*40,
                                     "ref": "refs/heads/gpt/miasto-mistrzow-kasyno-t11-20261105"}}
                with self.subTest(job=job, state=state):
                    self.assertTrue(decision(gate["if"], values))
                    self.assertEqual(decision(" ".join(jobs[job]["if"].splitlines()), values),
                                     state == "success")
