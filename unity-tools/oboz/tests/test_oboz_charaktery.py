"""Execute real character/dialogue/guard code with controlled engine boundaries."""
from pathlib import Path
import os
import shutil
import subprocess
import tempfile
import unittest
from xml.sax.saxutils import escape

ROOT=Path(__file__).resolve().parents[3]


class CharacterBehavior(unittest.TestCase):
    def test_identity_context_ai_values_and_staff_interaction(self):
        sdk=os.environ.get('BRAX_DOTNET') or shutil.which('dotnet')
        if not sdk:
            local=Path('/tmp/braxhorn-camp-dotnet/dotnet')
            if local.is_file(): sdk=str(local)
        if not sdk:
            self.skipTest('local .NET SDK unavailable; no Unity or character behavior claim')
        paths=[ROOT/'unity-tools/oboz/tests'/name for name in ('DialogueSimulation.cs','CharacterSimulation.cs')]
        paths += [ROOT/'unity-city/Assets/Oboz'/name for name in
                  ('BraxObozGlosy.cs','BraxObozRozmowy.cs','BraxObozCharaktery.cs','BraxObozOchroniarzRozmowa.cs')]
        with tempfile.TemporaryDirectory(prefix='brax-characters-') as name:
            tmp=Path(name)
            (tmp/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
            project=tmp/'Characters.csproj'
            project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                '<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>'
                '<EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup><ItemGroup>'+
                ''.join(f'<Compile Include="{escape(str(p))}" />' for p in paths)+
                '</ItemGroup></Project>')
            env=dict(os.environ,DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_NOLOGO='1',DOTNET_CLI_HOME=str(tmp/'cli'))
            run=subprocess.run([sdk,'run','--project',str(project),'--configuration','Release','--',str(ROOT)],
                cwd=tmp,env=env,text=True,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,timeout=60)
            self.assertEqual(run.returncode,0,run.stdout)
            self.assertIn('DIALOGUE_SIMULATION PASS',run.stdout)
            print(run.stdout.strip())


if __name__=='__main__': unittest.main()
