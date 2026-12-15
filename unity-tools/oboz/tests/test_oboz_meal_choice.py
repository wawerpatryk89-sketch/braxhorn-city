"""Exercise automatic league meals and the manual free-play card with controlled engine boundaries."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile
import unittest
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[3]


class AutomaticLeagueMeals(unittest.TestCase):
    def test_automatic_service_pause_resume_and_free_play_card(self):
        sdk = os.environ.get("BRAX_DOTNET") or shutil.which("dotnet")
        if not sdk:
            local = Path("/tmp/braxhorn-camp-dotnet/dotnet")
            if local.is_file():
                sdk = str(local)
        if not sdk:
            self.skipTest("local .NET SDK unavailable; no meal behavior claim")
        paths = [ROOT / "unity-tools/oboz/tests/MealChoiceSimulation.cs"]
        paths += [ROOT / "unity-city/Assets/Oboz" / name for name in
                  ("BraxObozKarta.cs", "BraxObozPosilekLigi.cs", "BraxLigaTabela.cs", "BraxObozHarmonogram.cs")]
        with tempfile.TemporaryDirectory(prefix="brax-meal-choice-") as name:
            tmp = Path(name)
            (tmp / "NuGet.Config").write_text(
                "<configuration><packageSources><clear /></packageSources></configuration>")
            project = tmp / "MealChoice.csproj"
            project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                '<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>'
                '<EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
                '<DisableTransitiveFrameworkReferenceDownloads>true</DisableTransitiveFrameworkReferenceDownloads>'
                '<NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup>' +
                "".join(f'<Compile Include="{escape(str(p))}" />' for p in paths) +
                '</ItemGroup></Project>')
            env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1",
                       DOTNET_CLI_HOME=str(tmp / "cli"))
            run = subprocess.run([sdk, "run", "--project", str(project), "--configuration", "Release"],
                cwd=tmp, env=env, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=60)
            self.assertEqual(run.returncode, 0, run.stdout)
            self.assertIn("MEAL_CHOICE_SIMULATION PASS automatic=210 resume=ok free_card=ok", run.stdout)
            print(run.stdout.strip())


if __name__ == "__main__":
    unittest.main()
