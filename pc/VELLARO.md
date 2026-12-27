# Komis 01 · Vellaro Sera 2600 GT · Windows

Miasto Mistrzów, zadania 263 i 264. Zatwierdzony model do integracji. Źródło i pliki gry są w zamkniętej paczce. Nie dodawać otwartych plików do publicznego repozytorium.

| Parametr | Wartość |
| --- | --- |
| Gałąź | miasto-vellaro |
| Nazwa | vellaro |
| Spis | [vellaro.json](vellaro.json) |
| Narzędzie | [pobierz_paczke.ps1](../unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1) |
| Projekt | V6 2598 cm³, 190 KM, 232 Nm, 5 biegów, napęd tylny |

Na komputerze właściciela w folderze paczka_pc uruchomić `./pobierz_paczke.ps1 -Galaz miasto-vellaro -Nazwa vellaro`. Podział zaszyfrowanego strumienia na części po 1 500 000 bajtów zachowuje jego zawartość. Skrypt pobiera części według spisu i weryfikuje sumy SHA-256.

W środku są zatwierdzona scena Blendera z animacją i dźwiękiem, GLB w metrach, parametry, 11 WAV, raport i instrukcja odbioru. GLB ma 987 766 trójkątów, 34 materiały i 18 osadzonych map. Walidator glTF zwrócił 0 błędów i 0 ostrzeżeń. Porównano 8 kanałów animacji w 11 klatkach.

Przed jazdą wyłączyć klip pokazowy. Przygotować LOD, fizykę, oświetlenie, kamerę i kontroler. Podpiąć cząstki wydechu do Exhaust_L i Exhaust_R. Sprawdzić drzwi, maskę, bagażnik, wsiadanie, skręt, dźwięki i jazdę w Unity na Windows. Gałąź przekazuje materiały do integracji i nie zmienia sceny gry.
