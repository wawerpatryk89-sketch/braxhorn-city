#!/usr/bin/env bash
# OBÓZ — mimika Braxa i Nyxy w buildzie (właściciel 2.12.2026, 03:17). Wspólny potok twarzy bierze się z main
# (ZASADY 6.0: rejon nie trzyma własnej kopii osiedle_twarz.py). Wynik do katalogu prywatnego poza gitem.
set -euo pipefail
cd "$(dirname "$0")/../../.."
python3 -m pip install --disable-pip-version-check --quiet numpy==1.26.4 Pillow==12.0.0
WSPOLNY="${RUNNER_TEMP:-/tmp}/osiedle_twarz_main.py"
gh api -H "Accept: application/vnd.github.raw" "repos/${GITHUB_REPOSITORY}/contents/unity-tools/claude/osiedle_twarz.py?ref=main" > "$WSPOLNY"
grep -q "def expression" "$WSPOLNY"
ZRODLO=unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData
CEL=unity-city/Assets/Source/Prywatne/Oboz/Twarz
for ID in BRAX NYXA; do
  id=$(echo "$ID" | tr '[:upper:]' '[:lower:]')
  python3 unity-tools/oboz/twarz/twarz_postaci.py arena "$ZRODLO/$ID" "$id" "$CEL/$id" "$WSPOLNY" unity
done
ls -la "$CEL"/*/
