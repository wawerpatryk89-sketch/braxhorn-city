"""Run the production motion and rental ledger on .NET 8 in isolation."""
import shutil
import subprocess
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
RIVA = HERE.parents[2] / "unity-city/Assets/Braxhorn/Riva"

if __name__ == "__main__":
    with tempfile.TemporaryDirectory(prefix="riva-sim-") as tmp:
        dest = Path(tmp)
        for src in (HERE/"Scenarios.cs", RIVA/"RivaMotion.cs", RIVA/"RivaRental.cs"):
            shutil.copy(src, dest)
        (dest/"sim.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
            '<TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit>'
            '</PropertyGroup></Project>'
        )
        subprocess.run(["dotnet", "run", "--project", str(dest/"sim.csproj")], check=True)
