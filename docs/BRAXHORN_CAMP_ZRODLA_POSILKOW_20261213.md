# OBÓZ TRENINGOWY — odzyskane źródła posiłków, 13.12.2026

## Wynik i granica potwierdzenia

Odnaleziono i pobrano oryginalną paczkę użytkownika zawierającą rzeczywiste modele wszystkich pięciu dań i czterech napojów. Oryginały są dostępne bez odczytywania sekretów. Nie są jednak identyczne bajtowo z późniejszymi plikami przypiętymi w `unity-tools/oboz/stolowka/karta.json`. Nie podmieniono plików gry ani manifestu; nie wybrano wariantu wody i nie uproszczono koktajlu.

Nie odzyskano lokalnie dokładnego przetworzonego `menu.tar.gz`. Nie uruchomiono Unity, nowego CI ani APK. Lokalny Editor nie jest dostępny; ten raport potwierdza źródła i strukturę plików, a nie wygląd sceny czy działanie posiłku.

## Źródło i integralność

- [sparkling water 3d model (1).zip](https://chatgpt.com/library?file_id=libfile_67b59da11d108191b0327e2a6eb53aed&account_id=personal), identyfikator `libfile_67b59da11d108191b0327e2a6eb53aed`.
- Rozmowa źródłowa: `6b1d9e3c-e968-83eb-b044-0482c1f13fd5`; plik zapisany 13.12.2026 o 00:35:44 CET, oznaczony jako dostarczony plik, nie wygenerowany obraz.
- ZIP: **202 390 116 bajtów**, SHA-256 `2d1849c71fa9441ade3b125a305e9a38059abcbc96f61584cd0b37efd9c63702`.
- Zawartość: 12 plików GLB, razem **366 057 536 bajtów**. Kawa i kurczak występują po dwa razy z identycznymi bajtami. Dwie wody są różnymi wariantami. W ZIP nie ma miniaturek PNG ani skryptu przygotowania menu.
- Każdy plik ma poprawny nagłówek GLB 2.0, generator `Tripo`, jedną siatkę, jeden materiał i osadzone mapy PBR. Sprawdzono SHA-256 plików i map, wymiary obrazów oraz liczby geometrii z accessorów/indeksów glTF.

Pełne dane, w tym hashe wszystkich GLB i map, zapisano w [owner-menu-source-inventory.json](../unity-tools/oboz/verification/20261213/owner-menu-source-inventory.json). Dokument ten jest inwentaryzacją, **nie manifestem instalacji**.

## Geometria i rozdzielczości oryginałów

Nazwy dań wynikają z nazw dostarczonych plików. Powiązanie z konkretnymi przetworzonymi bajtami `karta.json` pozostaje nieudowodnione.

| Pozycja / oryginalny plik GLB | Wierzchołki | Trójkąty | BaseColor | RM / normal |
|---|---:|---:|---:|---:|
| Kotlet — `schnitzel and potato 3d model.glb` | 11 825 | 18 370 | 4096² | 2048² / 2048² |
| Stek — `steak dinner 3d model.glb` | 11 328 | 18 697 | 4096² | 2048² / 2048² |
| Kurczak — `roasted chicken meal 3d model.glb` | 11 215 | 17 941 | 4096² | 2048² / 2048² |
| Łosoś — `salmon rice broccoli 3d model.glb` | 11 002 | 18 974 | 4096² | 2048² / 2048² |
| Spaghetti — `spaghetti bolognese 3d model.glb` | 11 499 | 18 052 | 4096² | 2048² / 2048² |
| Woda — `sparkling water 3d model (1).glb` | 12 104 | 19 838 | 4096² | 2048² / 2048² |
| Woda — `sparkling water 3d model.glb` | 2 554 784 | 4 918 606 | 4096² | 4096² / 4096² |
| Sok — `orange juice 3d model.glb` | 10 070 | 17 812 | 4096² | 2048² / 2048² |
| Kawa — `iced coffee 3d model.glb` | 10 797 | 18 577 | 4096² | 2048² / 2048² |
| Koktajl — `strawberry smoothie 3d model.glb` | 2 531 001 | 4 998 036 | 4096² | 4096² / 4096² |

Wersja wody z `(1)` ma 6 242 516 B, druga 154 308 864 B; koktajl ma 152 566 068 B. Obie wody i koktajl zachowano bez przetwarzania. Same liczby nie upoważniają do wyboru wariantu ani zmiany geometrii.

## Co mówi historia przygotowania

Commit `ca3f9bf68a6ede8312b12279be313a268af36770`, 13.12.2026 00:54:03 CET, dodał `dining_assets.py`, dziesięć części szyfrowanych i `karta.json`. Jego opis jawnie stwierdza: **„Modele właściciela tylko w pakiecie szyfrowanym dla obozu, tekstury mobilne do 1K.”** Jest to zapis historycznej decyzji wykonawcy; nie dowód obecnej jakości 2K ani zgody na dalsze obniżanie jakości.

Historia obu plików dostawy wskazuje ten jeden commit. W jego pełnym spisie plików, przeszukanych źródłach `docs`, `unity-tools`, `tools` oraz bieżących plikach przygotowania nie znaleziono przepisu wiążącego konkretne GLB z hashami końcowymi, zapisanej redukcji geometrii/UV ani wyboru wody i koktajlu. Żaden z 12 oryginalnych GLB nie zgadza się z którymkolwiek GLB przypiętym w `karta.json`.

Manifest istniejącego etapu dostawy obejmuje 9 GLB i 9 PNG. SHA-256 zaszyfrowanej paczki: `dce04c5f8b091fa02c415ae8c5b41eca9f23dd27bd77d45910e7d079f5b1c0b8`; dokładnego archiwum po odszyfrowaniu: `b8b6f9d81eb820daf25b48d87aabb3b4b8b5b235f9c94ab0b6aed71d3089f88b`. `stage()` wymaga wszystkich 18 nazw i hashów oraz rozmiaru każdego pliku poniżej 4 MiB. Odzyskany ZIP nie jest tym archiwum i nie wolno oznaczać go jako zgodnego z tym manifestem.

## Audyt aktualnej jakości i naprawiony konflikt mip

`dining_assets.py` nie skaluje map: weryfikuje i kopiuje przypięte bajty. W aktualnych skryptach obozu nie znaleziono osobnego ograniczenia importu menu do 1K. `BraxObozImport` dopuszcza zwykłe mapy do 2048 na Androidzie, `BraxObozBuild` ustawia `overrideMaxTextureSize=0`. Znalezione ograniczenia 1K w `BraxCityTextures`, `CapFacadeTextures` i `BraxClaudeGlbTekstury` mają inne zakresy ścieżek. Te ustawienia nie dowodzą jednak jakości map osadzonych w GLB; nie powiększą źródła, które wcześniej zapisano w 1K.

Odnaleziono odrębny konflikt runtime: wspólny `BraxGrafika.Mip()` wymuszał na telefonie co najmniej mip 1, także po wczytaniu sceny i zmianie trybu, podczas gdy `BraxObozSceneInfo` ustawiał mip 0 tylko w `Awake`. Końcowa poprawka zespołu rejestruje aktywnego właściciela pełnych tekstur przez `BraxGrafika.UstawPelneTeksturySceny(owner, aktywne)` z `BraxObozGrafika.OnEnable/OnDisable`. Gdy właściciel jest aktywny, wspólny preset od razu wybiera 0; bez właściciela zachowuje dotychczasową regułę. Odrzucono sam późny setter w `LateUpdate`, który mógł powodować naprzemienne 1→0. Źródła aktualnej poprawki odczytano; pomiar wartości po co najmniej trzech klatkach i po zmianie każdego trybu pozostaje zadaniem harnessu. Pierwsze przejście przed rejestracją właściciela oraz RAM na telefonie nie zostały zmierzone.

Osobny błąd miniaturek: ogólny `BraxObozImport` rozpoznawał kolor po `color`/`diff` w nazwie, więc nazwy `Menu/woda.png`, `kawa.png` itd. trafiały do `sRGBTexture=false`; `Pozycja()` naprawiała typ i kształt tekstury bez jawnego sRGB. Root poprawił ten przypadek: importer w wersji **10** przypisuje sRGB obrazom PNG bezpośrednio w `Menu/`, zachowując piksele. Wyjątek nie obejmuje map w podkatalogach `_textures/` ani osadzonych materiałów GLB. Aktualny warunek i zmianę wersji odczytano ze źródła; rzeczywisty wynik importera dziewięciu miniaturek ma sprawdzić QA.

## Porównanie map bez zmiany modelu

Inventory zawiera **58 odcisków accessorów** geometrii/UV: SHA-256 faktycznych elementów bez przerw `byteStride`, z typem komponentu, liczbą, semantyką oraz powiązaniami materiałów/tekstur. Ponadto zapisano odciski pikseli **30 unikalnych map** i **120 wariantów porównawczych**: maksymalna krawędź 1024, zachowane proporcje, filtry `NEAREST`, `BILINEAR`, `BICUBIC`, `LANCZOS`. Obliczenia wykonano w pamięci, w źródłowym trybie obrazu, potem zapisano tylko SHA-256 kanonicznych pikseli RGBA8. Zapisano wersję Pillow 13.0.0; nie powstała podmieniona tekstura ani plik modelu.

Dokładne trafienie pikseli może potwierdzić konkretną mapę po danym filtrze. **Brak trafienia nie wyklucza pochodzenia**, bo późniejsze stratne kodowanie JPEG lub różnice dekodera mogą zmienić piksele. Sama nazwa ani podobny kolor nie wystarcza do powiązania UV. Ewentualne przywrócenie map do 2K wymaga odczytu obecnych bajtów, dowodu zgodności geometrii/UV i przypisań materiałów oraz odrębnej decyzji; nie ma zgody na podmianę całej wody lub koktajlu. Narzędzie `tools/prepare_glb_mobile_import.py` pokazuje istniejący sposób bezstratnego wyjęcia map do osobnych plików, lecz nie jest podłączone do menu i nie rozwiązuje brakującego dowodu pochodzenia map.

## Uzgodniony dalszy krok QA

Pozostaje istniejąca ścieżka dostawy: `python3 unity-tools/oboz/motion_candidates.py`, uruchomiona jako CLI w zatwierdzonym środowisku CI z dotychczasowym powiązaniem `KLUCZ: ${{ secrets.BRAXHORN_KEYSTORE_PASS }}`. CLI wywołuje `dining_assets.restore()` i sprawdza certyfikat, komplet CMS, hash archiwum oraz 18 hashów plików przed instalacją do `unity-city/Assets/Source/Prywatne/Oboz/Menu`. Import modułu i samo wywołanie `restore()` z zewnątrz nie wykonuje gałęzi menu zależnej od `__main__`.

Po standardowym przywróceniu harness powinien odrębnie sprawdzić 18 hashów na dysku **oraz odczytać rzeczywiste wymiary osadzonych map, geometrię, UV i powiązania materiałów przetworzonych GLB**. Zgodność hashów potwierdza tożsamość paczki, nie jakość 2K. Dopiero takie porównanie pozwoli ustalić pochodzenie wody/koktajlu i możliwość przywrócenia źródłowych map bez zmiany modelu. Żaden sekret ani odszyfrowany prywatny model nie powinien trafić do publicznego raportu.

Do tego odczytu dodano `unity-tools/oboz/inspect_menu_stage.py`, wymagający Pillow z dotychczasowych zależności przygotowania obozu, bez NumPy:

```bash
python3 unity-tools/oboz/inspect_menu_stage.py --out build/CampDayReview/menu-stage-inventory.json
```

Narzędzie zapisuje status, 18 porównań hashów, faktyczne rozmiary map, odciski accessorów/UV i porównania źródeł. Waliduje długości i granice GLB, offsety i stride, indeksy siatki, strukturę PNG/JPEG oraz zdekodowane piksele. Przy braku/uszkodzeniu lub niezgodnym hashu zapisuje `partial_failed` i kończy kodem 1. Źródłowa mapa poniżej 2K jest osobnym `quality: below_target`, nie fikcyjnym potwierdzeniem 2K i nie błędem tożsamości poprawnej paczki. Skrypt nie zapisuje assetów, nie zmienia manifestu ani nie zezwala automatycznie na wymianę map.

Sprawdzenia lokalne: **13/13 testów fixture przeszło** w `unity-tools/oboz/tests/test_inspect_menu_stage.py`. Obejmują uszkodzenia długości/offsetów/stride/indeksów, CRC i ucięte PNG/JPEG, rozdzielenie geometrii i UV, błędny hash, brak pliku, zapis częściowego raportu i ochronę wejść przed nadpisaniem. Osobno parser odczytał rzeczywisty oryginalny sok: 17 812 trójkątów, mapy 4096/2048/2048, zgodne odciski geometrii/UV/materiałów oraz trzy dokładne trafienia map. Nie zastępuje to odczytu wersji przetworzonej.

```bash
python3 -m unittest discover -s unity-tools/oboz/tests -p test_inspect_menu_stage.py -v
```

Uruchomienie inspectora na obecnym lokalnym folderze menu dało oczekiwane **`partial_failed`, 0/18**, ponieważ przypiętych plików nie przywrócono jeszcze w tym środowisku. Raport został zapisany; nie przedstawiono braków jako sukcesu. Standardowy restore i odczyt w harnessie przekazano wykonawcy QA, bez samodzielnego uruchomienia CI.

Oryginały pozostają nienaruszone; nie dodano alternatywnego restore. W ramach tego odczytu nie potwierdzono serwowania modeli w Unity ani na telefonie.
