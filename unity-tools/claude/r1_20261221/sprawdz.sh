#!/bin/bash
# Test geometrii, Sportowej i animowanych zdarzeń. Pliki pomocnicze poza Assets.
set -euo pipefail
cd "$(dirname "$0")"
src=$PWD
cd ../../..
runtime="$PWD/unity-city/Assets/Claude/Runtime/R1Komentarz"
region="$PWD/unity-city/Assets/Editor/Claude/Region"
gen="$PWD/unity-tools/claude/osiedle_bdg/gen"
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
python3 "$src/test_R1.py"
mcs -optimize+ -out:"$tmp/TestMerge.exe" "$region/BraxR1StadionDane.cs" "$region/BraxR1BlokiDane.cs" "$src/TestMerge.cs"
mono "$tmp/TestMerge.exe" "$gen"
mkdir "$tmp/fallback"
for f in "$gen"/{osiedle.bin,stadion_r1.bin,bloki_0[2-7].bin}; do ln -s "$f" "$tmp/fallback/"; done
mono "$tmp/TestMerge.exe" "$tmp/fallback" missing
printf 'xyz' > "$tmp/fallback/bloki_01.bin"
mono "$tmp/TestMerge.exe" "$tmp/fallback" bad
cp "$src/Komentarz/"*.tsv "$runtime/Resources/R1Spiker/R1ProfilTor.bytes" "$tmp/"
cd "$tmp"
mcs -optimize+ -out:Test.exe "$runtime/R1Relacja.cs" "$runtime/R1Tor.cs" "$src/Komentarz/Testy.cs"
mono Test.exe
mcs -optimize+ -out:Smoke.exe "$runtime/"*.cs "$src/Komentarz/Smoke.cs"
mono Smoke.exe
mcs -optimize+ -out:Trigger.exe "$runtime/"*.cs "$runtime/../BraxZuzelStart.cs" "$src/Komentarz/Trigger.cs"
mono Trigger.exe
