#!/bin/bash
# Dwa argumenty wskazują katalogi r1_remont i r1_studio z instalatora.
set -eu
src=$(cd "$(dirname "$0")" && pwd)
repo=$(cd "$src/../../.." && pwd)
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
dst="$tmp/Assets/Source/Prywatne/Miasto"
mkdir -p "$dst/r1_studio"
ln -s "$(realpath "$1")" "$dst/r1_remont"
cp "$2/"*.bytes "$dst/r1_studio/"
for item in "$2/"*.jpg "$2/"*.png; do
    [ -f "$item" ] && ln -s "$(realpath "$item")" "$dst/r1_studio/"
done
python3 "$src/sprawdz_siatki.py" "$dst/r1_remont" "$dst/r1_studio"
mcs -optimize+ -out:"$tmp/Import.exe" "$repo/unity-city/Assets/Editor/Claude/Region/BraxR1Remont.cs" "$src/TestImport.cs"
cd "$tmp"
mono Import.exe
