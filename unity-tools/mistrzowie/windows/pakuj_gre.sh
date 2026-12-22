#!/usr/bin/env bash
# Folder gry -> części po 1,9 GB (limit GitHuba 2 GiB na plik) i POBIERZ_GRE.bat, który robi resztę na komputerze z Windows.
# Niczego nie usuwa na maszynie: katalogi pomocnicze Unity są po prostu pomijane przy pakowaniu.
set -euo pipefail
nazwa="BRAXHORN Miasto Mistrzow"
out=build/Windows/wydanie
tag="miasto-mistrzow-windows-$GITHUB_RUN_NUMBER"
test -s "build/Windows/$nazwa/Miasto Mistrzow.exe"
test -s "build/Windows/$nazwa/UnityPlayer.dll"
test -d "build/Windows/$nazwa/Miasto Mistrzow_Data"
mkdir "$out"
du -sh "build/Windows/$nazwa"
pakuj() { if command -v pigz > /dev/null; then pigz -1; else gzip -1; fi; }
tar -C build/Windows --exclude='*_BackUpThisFolder_ButDontShipItWithYourGame' --exclude='*_BurstDebugInformation_DoNotShip' -cf - "$nazwa" | pakuj | split -b 1900m -d -a 2 - "$out/gra.part"
python3 nasze/unity-tools/mistrzowie/windows/pobierz_bat.py "$out" "$GITHUB_REPOSITORY" "$tag"
( cd "$out" && sha256sum gra.part* > SUMY.txt )
ls -la "$out"
