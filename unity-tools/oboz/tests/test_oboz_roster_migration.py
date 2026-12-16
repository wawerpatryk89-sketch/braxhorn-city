"""Execute the .NET 8 camp regression projects before Unity."""
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest
import xml.etree.ElementTree as ET


class LeagueMigration(unittest.TestCase):
    def run_project(self, name, success):
        sdk = os.environ.get("BRAX_DOTNET") or shutil.which("dotnet")
        if not sdk:
            local = Path("/tmp/braxhorn-camp-dotnet/dotnet")
            if local.is_file():
                sdk = str(local)
        if not sdk:
            self.skipTest(f"No .NET SDK for {name}")
        sdk = str(Path(shutil.which(sdk) or sdk).resolve())
        source = Path(__file__).resolve().with_name(name + ".csproj")
        project = ET.parse(source)
        self.assertEqual(project.findtext("./PropertyGroup/TargetFramework"), "net8.0")
        # Keep bin/obj out of the shared directory containing all test projects.
        for item in project.iter("Compile"):
            item.set("Include", str((source.parent / item.attrib["Include"]).resolve(strict=True)))
        with tempfile.TemporaryDirectory(prefix=f"brax-{name}-") as tmp:
            path = Path(tmp) / source.name
            project.write(path, encoding="utf-8")
            env = dict(os.environ, DOTNET_CLI_HOME=str(path.parent / "cli"),
                       DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
            result = subprocess.run([sdk, "run", "--project", str(path), "--configuration", "Release"],
                                    cwd=tmp, env=env, text=True, timeout=90,
                                    stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            self.assertEqual(result.returncode, 0, result.stdout)
            self.assertRegex(result.stdout, success)
            print(result.stdout.strip())

    def test_save_continuity_and_scoreboard(self):
        self.run_project("LigaSimulation", r"LEAGUE_BOARD_CHECKS=[1-9][0-9]* OK")

    def test_all_seven_days_for_every_athlete(self):
        self.run_project("CampScheduleSimulation", r"CampScheduleSimulation: [1-9][0-9]* behavior checks passed")

    def test_live_board_and_archive(self):
        self.run_project("BoardSimulation", r"BOARD_SIMULATION PASS checks=[1-9][0-9]*")

    def test_race_geometry_cadence_and_daily_heats(self):
        self.run_project("RaceRegression", r"RACE_REGRESSION PASS checks=[1-9][0-9]*")

    def test_exercise_instructions_and_cancellation(self):
        self.run_project("InstructionSimulation", r"INSTRUCTION_SIMULATION PASS checks=[1-9][0-9]*")

    def test_training_load_and_fatigue(self):
        self.run_project("LoadRegression", r"LoadRegression [1-9][0-9]* assertions passed")

    def test_actor_motion_independent_of_camera_and_replanned_path(self):
        self.run_project("PostojSimulation", r"POSTOJ_SIMULATION PASS checks=[1-9][0-9]*")
