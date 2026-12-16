"""Run the real League scoreboard and in-progress save migration before Unity."""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET


class LeagueMigration(unittest.TestCase):
    def test_save_continuity_and_scoreboard(self):
        sdk = os.environ.get("BRAX_DOTNET") or shutil.which("dotnet")
        if not sdk:
            local = Path("/tmp/braxhorn-camp-dotnet/dotnet")
            if local.is_file():
                sdk = str(local)
        if not sdk:
            self.skipTest("No .NET SDK for League save migration")
        source = Path(__file__).resolve().with_name("LigaSimulation.csproj")
        project = ET.parse(source)
        # Keep bin/obj out of the shared directory containing all test projects.
        for item in project.iter("Compile"):
            item.set("Include", str((source.parent / item.attrib["Include"]).resolve(strict=True)))
        with tempfile.TemporaryDirectory(prefix="brax-league-") as tmp:
            path = Path(tmp) / source.name
            project.write(path, encoding="utf-8")
            env = dict(os.environ, DOTNET_CLI_HOME=str(path.parent / "cli"),
                       DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
            result = subprocess.run([sdk, "run", "--project", str(path), "--configuration", "Release"],
                                    cwd=tmp, env=env, text=True, timeout=90,
                                    stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            self.assertEqual(result.returncode, 0, result.stdout)
            self.assertRegex(result.stdout, r"LEAGUE_BOARD_CHECKS=[1-9][0-9]* OK")
            print(result.stdout.strip())
