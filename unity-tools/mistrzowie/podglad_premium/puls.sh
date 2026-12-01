#!/bin/bash
# PODGLĄD (nie gra) dyskoteki PULS (puls_preview) - jak salon.sh. Wymaga katalogu roboczego S (poza repozytorium) z three/
# (npm install three), skydl/sky_4k.hdr (opcja) i katalogiem puls_p z dowiązaniem Assets/Source/Mistrzowie (LetterKit.bytes).
# Widoki: JSON [{"out","eye","target","fov"}] w metrach nominalnych (plan x 1.5 + 690 / 105). Nie uruchamia Unity ani builda.
S=${PODGLAD_S:?ustaw PODGLAD_S na katalog roboczy}; R=$(cd "$(dirname "$0")/../../.." && pwd); H=$R/unity-tools/mistrzowie/hotel_sobczak_preview
P=$R/unity-tools/mistrzowie/puls_preview
(cd $P && timeout 600 dotnet build -c Release -nologo -v q 2>&1 | grep -E " error |Build succeeded" | sort -u | head -20)
cd $S/puls_p && timeout 600 dotnet $P/bin/Release/net8.0/puls_preview.dll 2>&1 | grep -E "DUMP|MISTRZOWIE_PULS|LETTER"
rm -rf bin && python3 $H/geom2bin.py puls_geometry.json bin | tail -1 && python3 $H/fetch_preview_textures.py bin/scene.json tex | tail -1
PREVIEW_PICTURES=$S/puls_p PREVIEW_MODEL_TEX_MAX=${TEXMAX:-512} PREVIEW_SKY_HDR=$S/skydl/sky_4k.hdr PREVIEW_GROUND_TEX=concrete_pavement_02 timeout 2400 node $H/render3d.js bin $S/three/node_modules/three ${1:-views_puls.json} Assets/Source/Mistrzowie tex 2>&1 | grep -v "^wrote" | tail -1
