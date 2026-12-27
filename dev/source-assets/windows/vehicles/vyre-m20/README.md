# VYRE M20 · stan roboczy 01

Kolejne auto po G30 i N34. Wzorem jest niskie, czerwone, dwumiejscowe coupé z lat dziewięćdziesiątych z trzeciego zdjęcia. Nie ma jeszcze akceptacji. Zostaw nazwę fikcyjnej marki VYRE. Wykonanie w Blenderze dla BRAXHORN CITY na Windows.

## Odtworzenie etapu

Pracuj w katalogu `dev/source-assets/windows/vehicles`. Skrypt wejściowy sprawdza SHA-256 źródła i wymaga nowej nazwy pliku wynikowego. Operuje na kopii załadowanej do pamięci, oryginał N34 pozostaje bez zmian.

```sh
python restore_vyre.py n34
blender -b vyre-n34/02_Sterowanie.blend --python-exit-code 9 -P vyre-m20/shell_wip.py -- vyre-m20/M20_WIP01.blend
```

[Skrypt](shell_wip.py) buduje boczne panele, nadkola, progi, wloty, felgi i wstępną bryłę kabiny. Baza mechanizmów oraz klasyczne zegary pochodzą z N34. Nowe kanały Lampy i Pokrywa są na tym etapie rezerwą do podłączenia. [Próbka R4](R4_start.wav) zawiera rozruch i przegazówki. Jest efektem przygotowanym dla M20. Ścieżki w roboczej scenie nadal pochodzą z auta bazowego.

## Do wykonania

1. Zaprojektuj klinowy przód z chowanymi reflektorami, wąskimi bursztynowymi kierunkowskazami, dolnymi lampami, czarnym splitterem i dwoma kanałami na masce. Pod maską powinien być schowek z kołem zapasowym.
2. Dokończ tylną szybę, oba słupki i wysoki spojler. Za fotelami umieść poprzeczny, czterocylindrowy silnik turbo z otwieraną pokrywą. Zachowaj osobny tylny bagażnik.
3. Podłącz światła, klapy, napęd i dźwięk R4. Sprawdź symetrię, szczeliny, prześwity i widok z fotela kierowcy. Sprawdź sterowanie i dźwięki po ponownym otwarciu obu scen.
4. Do akceptacji przygotuj ujęcia przodu, tyłu, profilu, dachu oraz wnętrza i krótki film MP4 ze stereofonicznym dźwiękiem. Pokaż rozruch, pracę silnika, parę przy wydechu, klapy, drzwi, zegary, radio, głośnik i wycieraczki. Poczekaj na akceptację przed przejściem do kolejnego auta.
