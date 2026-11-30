#!/bin/bash
# PODGLĄD (nie gra) salonu BRAXHORN AUTO PREMIUM (salon_preview) - skrypt sesji z 30.11.2026, zachowany dla następnego wykonawcy.
# Wymaga katalogu roboczego S (poza repozytorium) z: three/ (npm install three), skydl/sky_4k.hdr (niebo HDR, opcja),
# modelami pobranymi skryptami prepare_*_models.py --dest (premium_models, hotel_models, lobbytest/out) i dowiązaniami
# Premium / HotelSobczak / ArenaLobby do nich w katalogu obiektu. Widoki: JSON [{"out","eye","target","fov"}] w metrach
# nominalnych (liczby jak 0.6, nie .6). Paczek właściciela (zaszyfrowanych) w podglądzie nie ma. Nie uruchamia Unity ani builda.
S=${PODGLAD_S:?ustaw PODGLAD_S na katalog roboczy}; R=$(cd "$(dirname "$0")/../../.." && pwd); H=$R/unity-tools/mistrzowie/hotel_sobczak_preview
P=$R/unity-tools/mistrzowie/salon_preview
(cd $P && timeout 600 dotnet build -c Release -nologo -v q 2>&1 | grep -E " error |Build succeeded" | sort -u | head -20)
cd $S/salon && timeout 600 dotnet $P/bin/Release/net8.0/salon_preview.dll 2>&1 | grep -E "^AUTO|^PALMA|^DUMP|MISTRZOWIE_SALON|LETTER" > autos.txt; grep -E "DUMP|SALON|LETTER" autos.txt
python3 $R/unity-tools/mistrzowie/podglad_premium/cars.py salon_geometry.json autos.txt $R Assets/Source/Mistrzowie > /dev/null
rm -rf bin && python3 $H/geom2bin.py salon_geometry.json bin | tail -1 && python3 $H/fetch_preview_textures.py bin/scene.json tex | tail -1
PREVIEW_PICTURES=$S/salon PREVIEW_MODEL_TEX_MAX=${TEXMAX:-512} PREVIEW_SKY_HDR=$S/skydl/sky_4k.hdr PREVIEW_GROUND_TEX=concrete_pavement_02 timeout 2400 node $H/render3d.js bin $S/three/node_modules/three ${1:-views.json} Assets/Source/Mistrzowie tex 2>&1 | grep -v "^wrote" | tail -3
