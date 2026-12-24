#!/bin/bash
# Odpalenie gotowego APK Miasta Mistrzów na wirtualnym telefonie (właściciel 24.12.2026: „Sprawdź apk całego miasta… Odpal… Czy są tekstury").
# Niczego nie buduje: bierze wydane pliki, wkłada dane tak jak gracz (skrzynka BraxContent/inbox) i robi zrzuty ekranu.
PK=com.braxhorn.mistrzowie; Z=${1:?katalog na zrzuty}; D=${2:?katalog z plikami gry}; mkdir -p "$Z"; T0=$SECONDS; NR=0
A="timeout 120 adb"
zrzut() { NR=$((NR+1)); local p; p=$(printf '%02d_%s' $NR "$1"); timeout 60 adb exec-out screencap -p > "$Z/$p.png"; local m; m=$($A shell dumpsys meminfo $PK 2>/dev/null | grep -E 'TOTAL PSS|TOTAL RSS' | head -1 | tr -s ' '); echo "t=$((SECONDS-T0)) s | $p | $(stat -c %s "$Z/$p.png") B | $m | wolne $($A shell cat /proc/meminfo | awk '/MemAvailable/{print int($2/1024)" MB"}')" | tee -a "$Z/przebieg.txt"; }
stuk() { $A shell input swipe "$1" "$2" "$1" "$2" "${3:-1200}"; sleep "${4:-6}"; }
zyje() { [ -n "$($A shell pidof $PK)" ]; }
wlacz() { $A shell am start -n "$($A shell cmd package resolve-activity --brief $PK | tail -1 | tr -d '\r')" ; }
czekaj() { local i; for ((i=0;i<$2;i+=10)); do grep -q "$1" "$Z/logcat.txt" && return 0; zyje || { echo "GRA NIE DZIAŁA (czekałem na: $1)" | tee -a "$Z/przebieg.txt"; return 2; }; sleep 10; [ $((i%120)) = 110 ] && zrzut "czekam_${3:-}"; done; return 1; }

$A shell getprop ro.product.cpu.abilist | tee "$Z/telefon.txt"; $A shell getprop ro.build.version.release >> "$Z/telefon.txt"; $A shell cat /proc/meminfo | head -3 >> "$Z/telefon.txt"
timeout 60 adb root; sleep 5; timeout 60 adb wait-for-device
timeout 900 adb install -r -g "$D"/*.apk || { echo "NIE DA SIĘ ZAINSTALOWAĆ" | tee -a "$Z/przebieg.txt"; exit 3; }
$A shell settings put global window_animation_scale 0; $A shell settings put system screen_off_timeout 2147483647; $A shell svc power stayon true; $A shell settings put secure immersive_mode_confirmations confirmed
$A shell logcat -G 16M; $A logcat -c; (while true; do adb logcat -v time Unity:V AndroidRuntime:E DEBUG:V ActivityManager:I lowmemorykiller:I libc:F '*:S'; sleep 2; done >> "$Z/logcat.txt" 2>/dev/null) &
wlacz; sleep 60; zrzut pierwsze_wlaczenie; zyje || { echo "GRA PADŁA PRZY STARCIE" | tee -a "$Z/przebieg.txt"; tail -60 "$Z/logcat.txt"; exit 4; }
# pliki danych do skrzynki, jak przez „WYBIERZ PLIK DANYCH"; po jednym, bo gra czeka na cały plik
S=/data/media/0/Android/data/$PK/files/BraxContent/inbox; wl=$($A shell stat -c '%u:%g' /data/media/0/Android/data/$PK/files | tr -d '\r'); $A shell mkdir -p $S
czekaj "BRAXHORN_DANE brakuje" 240 dane; zrzut ekran_dane
for f in "$D"/*-dane-*.zip; do n=$(basename "$f"); timeout 900 adb push "$f" /data/local/tmp/"$n" > /dev/null && $A shell "mv /data/local/tmp/$n $S/$n; chown $wl $S/$n; chmod 660 $S/$n"; il=$(grep -c "Plik danych .* wczytany" "$Z/logcat.txt"); for i in $(seq 1 90); do [ "$(grep -c 'Plik danych .* wczytany' "$Z/logcat.txt")" -gt "$il" ] && break; grep -q "Plik odrzucony\|Nie udało się zapisać" "$Z/logcat.txt" && break; sleep 5; done; echo "$n po $((SECONDS-T0)) s" | tee -a "$Z/przebieg.txt"; done
zrzut po_danych; czekaj "wszystkie pliki danych wczytane\|dane gry na miejscu" 300 wczytanie; sleep 20; zrzut ekran_startowy
# START: przycisk bez obrazu (środek lewego z dwóch) i, gdyby był obraz, pole START na obrazie
stuk 588 439 1500 8; grep -q "wybrano: START" "$Z/logcat.txt" || { for xy in "650 440" "560 455" "340 571" "500 560"; do stuk $xy 1500 6; grep -q "wybrano: START" "$Z/logcat.txt" && break; done; }
zrzut po_START; czekaj "4 pierwszy render kamery\|BRAXHORN_UI sterowanie\|miejsca teleportu" 2400 miasto; sleep 45; zrzut miasto_start
for i in 1 2; do $A shell input swipe 125 590 125 480 9000; sleep 4; zrzut spacer_$i; done
menu() { stuk 1555 45 1000 7; }
menu; zrzut menu; stuk 993 522 1000 6; stuk 1000 152 1000 4; zrzut menu_test; stuk 436 307 1000 6; zrzut teleport_strona1; stuk 1384 670 1000 5; zrzut teleport_strona2; $A shell input keyevent 4; sleep 4; $A shell input keyevent 4; sleep 4; $A shell input keyevent 4; sleep 6
# miejsca: strona i kratka na liście teleportu (15 na stronie, po 3 w rzędzie)
for m in "1 0" "1 2" "1 4" "1 6" "1 8" "1 10" "1 12" "1 14" "2 1" "2 4" "2 7" "2 10"; do set -- $m; zyje || break; menu; stuk 993 522 1000 5; stuk 436 307 1000 5; [ "$1" = 2 ] && stuk 1384 670 1000 5; stuk $((286 + ($2 % 3) * 514)) $((158 + ($2 / 3) * 101)) 1000 50; zrzut "miejsce_s$1_k$2"; $A shell input swipe 1000 360 700 360 1500; sleep 12; zrzut "miejsce_s$1_k$2_obrot"; done
zyje && echo "GRA DZIAŁA DO KOŃCA PRÓBY, $((SECONDS-T0)) s" | tee -a "$Z/przebieg.txt" || { echo "GRA ZAMKNĘŁA SIĘ PO $((SECONDS-T0)) s" | tee -a "$Z/przebieg.txt"; }
$A shell dumpsys meminfo $PK > "$Z/pamiec.txt"; $A shell cat /data/media/0/Android/data/$PK/files/braxhorn_start.txt > "$Z/dziennik_gry.txt"; $A shell dumpsys activity exit-info $PK > "$Z/powody_zamkniecia.txt"; exit 0
