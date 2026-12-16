"""Run actual graphics controller lifecycles against recorded Unity setter calls."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile
import unittest
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[3]


class SceneMipOwnership(unittest.TestCase):
    def test_effective_limit_lifecycle_and_no_repeated_setters(self):
        sdk = os.environ.get("BRAX_DOTNET") or shutil.which("dotnet")
        if not sdk:
            local = Path("/tmp/braxhorn-camp-dotnet/dotnet")
            if local.is_file():
                sdk = str(local)
        if not sdk:
            self.skipTest("local .NET SDK unavailable; no graphics behavior claim")
        paths = [ROOT / "unity-tools/oboz/tests/MipSceneSimulation.cs",
                 ROOT / "unity-city/Assets/Claude/BraxGrafika.cs",
                 ROOT / "unity-city/Assets/Oboz/BraxObozKadrGeometria.cs",
                 ROOT / "unity-city/Assets/Oboz/BraxObozGrafika.cs"]
        with tempfile.TemporaryDirectory(prefix="brax-mip-scene-") as name:
            tmp = Path(name)
            (tmp / "NuGet.Config").write_text(
                "<configuration><packageSources><clear /></packageSources></configuration>")
            project = tmp / "MipScene.csproj"
            project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                '<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>'
                '<EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
                '<NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup>' +
                "".join(f'<Compile Include="{escape(str(p))}" />' for p in paths) +
                '</ItemGroup></Project>')
            env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1",
                       DOTNET_CLI_HOME=str(tmp / "cli"))
            run = subprocess.run([sdk, "run", "--project", str(project), "--configuration", "Release"],
                cwd=tmp, env=env, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=60)
            self.assertEqual(run.returncode, 0, run.stdout)
            self.assertIn("MIP_SCENE_SIMULATION PASS", run.stdout)
            self.assertIn("CAMP_CAMERA_RADIUS PASS", run.stdout)
            print(run.stdout.strip())


if __name__ == "__main__":
    unittest.main()
