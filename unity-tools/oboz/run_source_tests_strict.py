"""Fail closed on skipped source tests. This is not Unity or Android verification."""
from pathlib import Path
import sys
import unittest
root = Path(__file__).resolve().parent
ok = True
for directory, pattern in [(root / "tests", "test_*.py"), (root, "test_training_compile.py")]:
    suite = unittest.TestLoader().discover(str(directory), pattern=pattern)
    result = unittest.TextTestRunner(verbosity=2).run(suite)
    if result.skipped:
        for case, reason in result.skipped:
            print(f"UNACCEPTABLE_SKIP: {case}: {reason}", file=sys.stderr)
    print(f"SOURCE_TESTS={result.testsRun} SKIPPED={len(result.skipped)} FAILURES={len(result.failures)} ERRORS={len(result.errors)}")
    ok = ok and result.wasSuccessful() and not result.skipped and result.testsRun > 0
sys.exit(0 if ok else 1)
