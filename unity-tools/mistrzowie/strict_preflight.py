"""Run every source test before Unity. An unexecuted test is a failure."""
from pathlib import Path
import os
import subprocess
import sys
import unittest

ROOT = Path(__file__).resolve().parents[2]
SUITES = ("validation", "updates", "mistrzowie")


def accepted(result, collected):
    return (collected > 0 and result.testsRun == collected and result.wasSuccessful()
            and not result.skipped and not result.expectedFailures)


def suite(name):
    directory = ROOT / "unity-tools" / name
    os.chdir(directory)
    tests = unittest.TestLoader().discover(str(directory))
    count = tests.countTestCases()
    result = unittest.TextTestRunner(verbosity=1).run(tests)
    for case, why in result.skipped:
        print(f"SKIP = ERROR {case.id()} {why}")
    for case, _ in result.expectedFailures:
        print(f"EXPECTED FAILURE = ERROR {case.id()}")
    print(f"MM_TESTS {name} collected={count} run={result.testsRun} "
          f"failures={len(result.failures)} errors={len(result.errors)} skipped={len(result.skipped)} "
          f"expected_failures={len(result.expectedFailures)} unexpected_successes={len(result.unexpectedSuccesses)}")
    return accepted(result, count)


def main():
    # Keep suites isolated: several tests import tools and change sys.path or cwd.
    if len(sys.argv) == 2 and sys.argv[1] in SUITES:
        return 0 if suite(sys.argv[1]) else 1
    failed = []
    env = {k: v for k, v in os.environ.items() if k != "CI" and not k.startswith(("GITHUB_", "RUNNER_"))}
    for name in SUITES:
        if subprocess.run([sys.executable, __file__, name], cwd=ROOT, env=env).returncode:
            failed.append(name)
    if failed:
        print("MM_TESTS FAILED " + ", ".join(failed))
        return 1
    print("MM_TESTS PASS zero failures and zero skips")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
