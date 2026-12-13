"""Compile and execute the camera's production math without Unity stubs."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile
import unittest
from xml.sax.saxutils import escape

ROOT=Path(__file__).resolve().parents[3]


class CameraMath(unittest.TestCase):
    def test_perspective_hud_clearance_and_transitions(self):
        sdk=os.environ.get('BRAX_DOTNET') or shutil.which('dotnet')
        if not sdk:
            local=Path('/tmp/braxhorn-camp-dotnet/dotnet')
            if local.is_file(): sdk=str(local)
        if not sdk: self.skipTest('local .NET SDK not available; no rendered-camera claim')
        helper=ROOT/'unity-city/Assets/Oboz/BraxObozKadrGeometria.cs'
        harness=Path(__file__).with_name('camera_math')/'Program.cs'
        with tempfile.TemporaryDirectory(prefix='brax-camera-math-') as name:
            tmp=Path(name)
            (tmp/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
            project=tmp/'CameraMath.csproj'
            project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                '<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>'
                '<EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
                '</PropertyGroup><ItemGroup>'
                f'<Compile Include="{escape(str(helper))}" />'
                f'<Compile Include="{escape(str(harness))}" />'
                '</ItemGroup></Project>')
            env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1',DOTNET_CLI_HOME=str(tmp/'cli'))
            run=subprocess.run([sdk,'run','--project',str(project),'--configuration','Release'],
                cwd=tmp,env=env,text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,timeout=60)
            self.assertEqual(run.returncode,0,run.stdout)
            self.assertIn('CAMERA_MATH_PASS',run.stdout)
            print(run.stdout.strip())


if __name__=='__main__': unittest.main()
