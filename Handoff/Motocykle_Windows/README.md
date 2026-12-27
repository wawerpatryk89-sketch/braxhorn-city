# BRAXHORN CITY · Siedem motocykli na Windows

Oddzielne materiały do oceny dla Claude Code. Nie zmieniono aktywnej gry. Każdy wiersz oznacza inny motocykl. R2 i V2 przy nazwach wersji opisują poprawki.

| Model | Rodzaj | Kadr 4K | Źródło Unity |
|---|---|---|---|
| RAXEN N9 950 | Sportowy naked, grafit i pomarańcz | [Kadr](KADRY_4K/RAXEN_N9_4K.jpg) | [RaxenN9](RAXEN_N9/Assets/Braxhorn/RaxenN9) |
| BRAXHORN C18 | Wiśniowy chopper | [Kadr](KADRY_4K/BRAXHORN_C18_4K.jpg) | [BraxhornC18](BRAXHORN_C18/Assets/BraxhornC18) |
| KORVEN C19 | Zielony chopper z siodłem w kolorze koniaku | [Kadr](KADRY_4K/KORVEN_C19_4K.jpg) | [KorvenC19](KORVEN_C19/Assets/Braxhorn/KorvenC19) |
| VELTOR V2 1100 | Sportowy retro, wpuszczone reflektory R2 | [Kadr](KADRY_4K/VELTOR_V2_R2_4K.jpg) | [VeltorV2](VELTOR_V2/Assets/Braxhorn/VeltorV2) |
| ARVEX T3 900 | Sportowy, kokpit R2 | [Kadr](KADRY_4K/ARVEX_T3_R2_4K.jpg) | [ArvexT3](ARVEX_T3/Assets/Braxhorn/ArvexT3) |
| VAREL R4 | Czerwony ścigacz V4 | [Kadr](KADRY_4K/VAREL_R4_4K.jpg) | [VarelR4](VAREL_R4/Assets/Braxhorn/VarelR4) |
| BRAXHORN X1000R | Ścigacz z przodem V2 | [Kadr](KADRY_4K/BRAXHORN_X1000R_V2_4K.jpg) | [BraxhornX1000R](BRAXHORN_X1000R/Assets/BraxhornX1000R) |

![Garaż BRAXHORN CITY](Garaz_7.jpg)

## Odtwarzacz offline dla Claude’a

**[Dla Claude Code · pobieranie przez Git lub API bez klucza](TELEFON/README.md#dla-claude-code)**

**[Pobierz ZIP z dwoma filmami i wyborem 7 modeli · 11,9 MB](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Braxhorn7.zip)**

Rozpakuj całość i otwórz `index.html`. Jeżeli masz już tę gałąź na dysku, otwórz `TELEFON/index.html`. Do oglądania wystarczy przeglądarka lub zwykły odtwarzacz wideo. Pliki są dostępne bez logowania i klucza. [Pełna instrukcja i osobne filmy MP4 oraz MOV](TELEFON/README.md).

## Filmy i dźwięki

[Siedem filmów z dźwiękiem](FILMY/README.md) ma razem 1 min 57 s. Odtwórz pliki z folderu FILMY po wykonaniu polecenia poniżej. Kadry mają rozdzielczość 3840 × 2160, a filmy 1920 × 1080. Pliki źródłowe, podglądy i wspólne materiały pozostają poza scenami gry.

## Podgląd na telefonie

[Pobierz jazdę siedmiu motocykli • 23 s • 5,4 MB](https://github.com/wawerpatryk89-sketch/braxhorn-city/raw/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Jazda.mp4)

[Pobierz prezentację silników • 1 min 57 s • 6,3 MB](https://github.com/wawerpatryk89-sketch/braxhorn-city/raw/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Motory.mp4)

Pliki MP4 w TELEFON są dostępne w całości. Możesz pobrać je pojedynczo, bez skryptu i składania części. Mają obraz H.264 Baseline i dźwięk AAC. Film z jazdy ma 1280 × 720, a prezentacja 896 × 504. Wersja Full HD z jazdy po złożeniu części znajduje się w katalogu JAZDA. W animacji wykorzystano geometrię siedmiu motocykli oraz dźwięki z ich zestawów. Wersja 4K jest po złożeniu w folderze UHD. Kierowca z filmu występuje też w scenie próbnej, z rękami powiązanymi ze skrętem. Tło przejazdu w filmie wykonano osobno. Ruch jest symulowany.

## Pobranie dla Claude

Pracuj w krótkiej ścieżce poza grą. Wymagane są Git i Python 3.9 lub nowszy. Pobierz [Pobierz_Moto7.py](Pobierz_Moto7.py) i uruchom go w pustym katalogu poleceniem `python Pobierz_Moto7.py`. Na Linuksie można użyć `python3`. Skrypt pobiera wydzieloną gałąź, łączy części z `_parts`, sprawdza SHA-256, a następnie składa osobną kopię źródeł Unity z mapami 4K i obsługą dźwięków oraz wydechów. Skrypt nie zapisuje do działającej gry.

Równoważne polecenia ręczne

```bash
git clone --filter=blob:none --single-branch --no-tags --depth=1 --sparse --branch codex/motocykle-windows-20261227 https://github.com/wawerpatryk89-sketch/braxhorn-city.git moto7
cd moto7
git sparse-checkout set Handoff/Motocykle_Windows
cd Handoff/Motocykle_Windows
python Pobierz_Moto7.py
```

Wynik jest w `Handoff/Motocykle_Windows/MOTO7_Unity6_4K/Assets`. Użyj tylko tego folderu w osobnym projekcie Unity 6 URP na Windows. Otwórz [instrukcję](PAKIET_4K/START_PL.txt). W menu BRAXHORN wybierz **Moto 4K → Utwórz tor i 7 motocykli**, otwórz zaznaczoną scenę Proba_7 i włącz Play. Użyj F9 do próby wszystkich siedmiu modeli lub wybierz model klawiszami 1–7. Steruj klawiszami WASD. C przełącza kamerę, R resetuje, a E zmienia stan zapłonu na postoju. Procedura tworzy kopie generatorów z wywołaniem Finish4K przed zapisem prefabów. Wspólne mapy są w PAKIET_4K. C18 i X1000R otrzymują w tej kopii również HeritageMotor, siedem plików dźwiękowych na model i oddzielne emitery spalin. Zewnętrzne filmy są w oddzielnym katalogu, poza Assets.

## Weryfikacja

Cztery starsze foldery zachowano bez zmian. Pliki BLEND, GLB, FBX i archiwalne materiały podglądowe mają podstawowe tekstury. Wygląd 4K jest przypisywany w Unity podczas tworzenia prefabów. Zawartość źródłowych folderów C18 i X1000R pochodzi z paczki dwumodelowej. Ich archiwalne obroty kamery są nieme. Wariant X1000R V1 nie należy do tego zestawu.

Kod i dane są przekazane do testów. Żaden film nie jest zapisem jazdy po mieście. Przed integracją przeprowadź import, Play Mode i próbę na Windows. Odrębna scena testowa zawiera kierowców, sterowanie, kolizje i uproszczony model jazdy. Integracja z postaciami i fizyką miasta pozostaje do wykonania po ocenie. Nie scalaj tej gałęzi z gałęziami miasta.
