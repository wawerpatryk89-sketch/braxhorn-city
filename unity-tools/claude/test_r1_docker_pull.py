"""R1 #228. Run the real image acquisition script with offline command doubles."""
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

SCRIPT = Path(__file__).resolve().parent / "gradle/pobierz_obraz_r1.sh"
IMAGE = "unityci/editor:ubuntu-6000.0.58f2-android-3"


class PullR1(unittest.TestCase):
    def simulate(self, error, failures, cached=False, missing=False):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            for name, body in {
                "sleep": 'echo "$1" >> waits',
                "docker": """
if [[ $* == "image inspect $IMAGE" ]]; then
    [[ -f ready ]]
    exit $?
fi
[[ $* == "pull --quiet $IMAGE" ]] || exit 80
echo pull >> calls
if (( $(wc -l < calls) <= FAILURES )); then
    echo "$ERROR" >&2
    exit 17
fi
if [[ $MISSING == no ]]; then touch ready; fi
"""
            }.items():
                exe = root / name
                exe.write_text("#!/bin/bash\n" + body)
                exe.chmod(0o755)
            if cached:
                (root / "ready").touch()
            for f in ["calls", "waits"]:
                (root / f).touch()
            result = subprocess.run(["bash", str(SCRIPT), IMAGE], cwd=temp,
                env=dict(os.environ, PATH=temp + ":" + os.environ["PATH"],
                         ERROR=error, IMAGE=IMAGE, FAILURES=str(failures),
                         MISSING="yes" if missing else "no"),
                capture_output=True, text=True, timeout=5)
            return (result.returncode, len((root / "calls").read_text().splitlines()),
                    (root / "waits").read_text().split())

    def test_cache(self):
        self.assertEqual(self.simulate("", 0, cached=True), (0, 0, []))

    def test_token_limit(self):
        self.assertEqual(self.simulate("failed to authorize: failed to fetch oauth token: "
            "unexpected status from POST request to https://auth.docker.io/token: 429 Too Many Requests", 2),
            (0, 3, ["60", "120"]))

    def test_exhausted(self):
        self.assertEqual(self.simulate("toomanyrequests", 10), (17, 5, ["60", "120", "240", "480"]))

    def test_permanent(self):
        for error in ["unauthorized: 401", "manifest unknown", "no space left on device"]:
            self.assertEqual(self.simulate(error, 1), (17, 1, []))

    def test_verify(self):
        self.assertEqual(self.simulate("", 0, missing=True), (1, 1, []))

    def test_transient(self):
        self.assertEqual(self.simulate("503 Service Unavailable", 1), (0, 2, ["60"]))
