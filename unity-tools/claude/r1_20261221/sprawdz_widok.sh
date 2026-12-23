#!/bin/bash
# .NET 8 SDK, bez pakietów sieciowych. Kod gry wprost z Assets, symulacja API Unity w TestWidoku.cs.
set -eu
src=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$src/../../.." && pwd)
a="$root/unity-city/Assets"
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
cp "$a/Claude/BraxObszary.cs" "$a/Claude/BraxGrafika.cs" "$a/Claude/BraxProfilTelefonu.cs" \
   "$a/Mistrzowie/BraxChampionsZasiegWidzenia.cs" "$a/Claude/Runtime/BraxObszarZDaleka.cs" \
   "$a/Claude/Runtime/BraxClaudeZasiegWnetrza.cs" "$src/TestWidoku.cs" "$tmp/"
cd "$tmp"
cat > NuGet.Config <<'EOF'
<configuration><packageSources><clear/></packageSources></configuration>
EOF
cat > Widok.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <OutputType>Exe</OutputType>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
EOF
dotnet run --project Widok.csproj --configuration Release
