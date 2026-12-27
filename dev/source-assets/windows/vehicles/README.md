# BRAXHORN CITY · VYRE · PC

**Dla Claude Code** — pracuj na gałęzi `pc-vyre-windows` w repozytorium `wawerpatryk89-sketch/braxhorn-city`. Trzy modele zaakceptowane do dalszych prac są gotowe do pobrania, w tym czerwone M20 R3. [Stan M20 i instrukcja kontynuacji](vyre-m20/README.md).

| Model | Stan | Dane dla wykonawcy | Podgląd |
| --- | --- | --- | --- |
| [G30 R3](vyre-g30/README.md) | Zaakceptowany, V6, płaska deska i klasyczne zegary | [Sterowanie i siatki](vyre-g30/02_Sterowanie.json) · [Kamery i audio](vyre-g30/01_Pokaz.json) | [Film](vyre-g30/VYRE_G30_R3_Film.mp4) · [PDF](vyre-g30/VYRE_G30_R3_Kokpit_i_auto.pdf) |
| [N34 R2](vyre-n34/README.md) | Zaakceptowany, fioletowe coupé R6 z poprawionym dachem i słupkami | [Sterowanie i siatki](vyre-n34/02_Sterowanie.json) · [Kamery i audio](vyre-n34/01_Pokaz.json) | [Film](vyre-n34/VYRE_N34_R2_Film.mp4) · [PDF](vyre-n34/VYRE_N34_R2_Podglad.pdf) |
| [M20 R3](vyre-m20/README.md) | Zaakceptowany, dach w pięciu częściach, R4 Turbo za fotelami | [Sterowanie i siatki](vyre-m20/02_Sterowanie.json) · [Kamery i audio](vyre-m20/01_Pokaz.json) | [Podział](vyre-m20/VYRE_M20_R3_Podzial.mp4) · [Dach](vyre-m20/VYRE_M20_R3_Dach.jpg) · [Film](vyre-m20/VYRE_M20_R3_Film.mp4) · [PDF](vyre-m20/VYRE_M20_R3_Podglad.pdf) |
| [N32 R1](vyre-n32/README.md) | Do oceny właściciela, srebrne coupé R6 | [Sterowanie i siatki](vyre-n32/02_Sterowanie.json) · [Kamery i audio](vyre-n32/01_Pokaz.json) | [Przód i tył](vyre-n32/VYRE_N32_R1.jpg) · [Dach](vyre-n32/VYRE_N32_R1_Dach.jpg) · [Film](vyre-n32/VYRE_N32_R1_Film.mp4) · [PDF](vyre-n32/VYRE_N32_R1_Podglad.pdf) |

## Pobranie bez zmiany bieżącej gałęzi gry

Poniższe polecenia pobierają pliki z gałęzi źródłowej do nowego folderu. Wymagają Git i Pythona 3.9 lub nowszego. W Windows można użyć `py -3` zamiast `python`.

```sh
git clone --branch pc-vyre-windows --depth 1 --filter=blob:none --sparse https://github.com/wawerpatryk89-sketch/braxhorn-city.git braxhorn-vyre
cd braxhorn-vyre
git sparse-checkout set dev/source-assets/windows/vehicles
cd dev/source-assets/windows/vehicles
python restore_vyre.py
```

Domyślnie odtwarzane są wyłącznie zaakceptowane modele. Do kontroli roboczego N32 uruchom osobno `python restore_vyre.py n32 --blender blender`. Dla samego M20 wpisz `python restore_vyre.py m20`. Dodaj `--blender blender`, aby sprawdzić dane w obu scenach.

[Manifest](vyre.json) określa nazwy części, kolejność, liczbę bajtów oraz skróty SHA-256. Skrypt scala części binarne i sprawdza każdą z nich oraz całą scenę. Jeśli znajdzie zmieniony plik docelowy, przerywa pracę bez jego nadpisania. Można ograniczyć odtwarzanie do jednego auta poleceniem `python restore_vyre.py n34`. Dla sprawdzenia scen uruchom `python restore_vyre.py --blender blender` z Blenderem 4.3.2 dostępnym w PATH lub podaj ścieżkę do programu.

## Co otworzyć

- `01_Pokaz.blend` zawiera animację studyjną. Odtwarzanie spacją w widoku 3D. Film trwa 19 sekund przy 24 klatkach na sekundę. Oryginalny MP4 powstał z szybkiego podglądu geometrii. Obraz w Cycles i wygląd pary mogą się różnić.
- `02_Sterowanie.blend` służy do dalszej edycji. Zaznacz obiekt `VYRE  |  STEROWANIE` i zmieniaj właściwości niestandardowe. G30, N34 i N32 mają po 41 parametrów wejściowych, a M20 ma 43. W każdej scenie sterowania jest 17 osadzonych ścieżek. Obok sceny znajdziesz instrukcję START.txt.
- Pliki JSON powstały z odczytu scen w Blenderze. Pokazują limity, typy i wartości początkowe parametrów, nadrzędne obiekty, liczbę trójkątów siatek, ścieżki audio i początki ujęć. Pomijają geometrię efektu pary i studia. [Kontrola](TESTY.md) opisuje zakres weryfikacji.

## Dalsza praca w Unity 6 na Windows

Pozostaw oryginalne sceny i zaakceptowany wygląd trzech aut. Eksportuj z kopii sceny sterowania. Jednostką jest metr, przód jest skierowany w stronę −Y, a góra w +Z. Sprawdź zmianę układu osi po imporcie i zachowaj punkty obrotu kół, kierownicy, wskazówek, drzwi, maski i klapy. Odtwórz zależności sterowników Blendera w kodzie gry lub wypal klipy. Wyodrębnij dźwięki z osadzonych danych i przypisz osobno silnik, przełączniki i głośniki. Do efektu pary użyj położeń końcówek wydechu.

Do wykonania pozostają fizyka jazdy, kolizje, optymalizacja, sterowanie w czasie rzeczywistym i test na PC. Nie ma tu potwierdzenia importu do Unity ani gotowego wydania gry. Oceniaj kolejne samochody pojedynczo. Do włączenia następnego projektu do zaakceptowanego zestawu potrzebna jest decyzja właściciela.
