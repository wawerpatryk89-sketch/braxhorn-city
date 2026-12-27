# BRAXHORN CITY · Motocykle na Windows

Do przekazania Claude Code. Materiały są oddzielone od aktywnego projektu Unity. Nie zmieniono scen, ustawień ani gałęzi gry.

| Motocykl | Model i kod Unity 6 | Instrukcja |
| --- | --- | --- |
| VAREL R4 · sportowy V4 | [VarelR4](VAREL_R4/Assets/Braxhorn/VarelR4) | [VAREL](VAREL_R4/START_PL.txt) |
| KORVEN C19 · chopper V-twin | [KorvenC19](KORVEN_C19/Assets/Braxhorn/KorvenC19) | [KORVEN](KORVEN_C19/START_PL.txt) |
| ARVEX T3 900 · nowy kokpit R2 do akceptacji | [ArvexT3](ARVEX_T3/Assets/Braxhorn/ArvexT3) | [ARVEX R2](ARVEX_T3/START_PL.txt) |
| VELTOR V2 1100 · reflektory R2 do oceny | [VeltorV2](VELTOR_V2/Assets/Braxhorn/VeltorV2) | [VELTOR](VELTOR_V2/START_PL.txt) |

**VELTOR V2 1100, reflektory R2.** [Przód](VELTOR_V2/Podglad/VELTOR_V2_lampy.jpg) · [Z boku](VELTOR_V2/Podglad/VELTOR_V2_profil.jpg) · [Zgaszone](VELTOR_V2/Podglad/VELTOR_V2_zgaszone.jpg). Oba okrągłe moduły osadzono w czarnym panelu. Po pobraniu nowej wersji wykonaj `python przygotuj.py VELTOR_V2` w świeżym katalogu z częściami. W projekcie testowym zastąp pliki VELTOR-a z zachowaniem istniejących identyfikatorów .meta i ponownie uruchom generator. Wcześniejszy prefab nie ma drugiego źródła światła. Film pokazuje rozruch i przód przez pierwsze 4,8 s. Test w Unity 6 na Windows pozostaje do wykonania.

**ARVEX T3 900, kokpit R2.** W folderze [Podglad](ARVEX_T3/Podglad) otwórz [licznik](ARVEX_T3/Podglad/ARVEX_T3_licznik.jpg) i [widok obudowy](ARVEX_T3/Podglad/ARVEX_T3_obudowa.jpg). Po pobraniu plików włącz ARVEX_T3.mp4 od 9,2 s. Zmieniono tylko kokpit. Zachowano poprawione brzmienie i niebieskie owiewki. W klasie ArvexT3Motor metoda SetGear przyjmuje bieg 0–6 oraz wartość −1 do automatycznej estymacji.

## Pobranie w osobnym katalogu

Wykonaj w pustym katalogu poza kopią gry. Należy pobrać również katalog `_parts`, który zawiera części dużych plików. Wystarczy Git i Python 3.9 lub nowszy.

```bash
git clone --filter=blob:none --single-branch --no-tags --depth=1 --sparse --branch codex/motocykle-windows-20261227 https://github.com/wawerpatryk89-sketch/braxhorn-city.git braxhorn-moto
cd braxhorn-moto
git sparse-checkout set Handoff/Motocykle_Windows
cd Handoff/Motocykle_Windows
python przygotuj.py
```

Na Linuksie można użyć `python3 przygotuj.py`. Do odtworzenia jednego modelu dodaj nazwę katalogu jako argument, np. `python przygotuj.py KORVEN_C19`. Skrypt składa pliki binarne i sprawdza każdą sumę SHA-256. Zatrzymuje się przy błędzie lub gdy istniejący plik ma inną zawartość. Nie usuwa części.

## Praca z plikami

1. Otwórz `START_PL.txt` i `KONTROLA_PL.txt` wybranego modelu. Pliki źródłowe są w `Blender`, a filmy z dźwiękiem i obrazy w `Podglad`.
2. Do osobnego projektu testowego Unity 6 dla Windows w potoku URP albo Built-in przenieś tylko katalog `Assets/Braxhorn/<nazwa>` z wybranego modelu. Zachowaj dokładną ścieżkę, od niej zależy generator.
3. Po kompilacji skryptów wybierz z menu BRAXHORN nazwę modelu i polecenie utworzenia prefabu i sceny testowej. Otwórz wygenerowaną scenę. W Play Mode sprawdź pracę kół, światła, reakcję na gaz i emisję spalin.
4. Metoda `SetRide(on, rpm, gas, speedMs, steer, braking)` pobiera parametry z kontrolera pojazdu. Prędkość podawaj w m/s. Wartość gazu i hamulca to 0–1, skręt to −1 do 1.
5. Pakiety obejmują oprawę pojazdu i generator demonstracji. Do jazdy po mieście trzeba podłączyć fizykę, kolizje, kierowcę i sterowanie. Nie przeprowadzono kompilacji w Unity 6 ani testu na Windows.

Pełne archiwa każdego motocykla mają własne listy sum kontrolnych. Nie scalaj całej gałęzi przekazania z główną gałęzią gry.
