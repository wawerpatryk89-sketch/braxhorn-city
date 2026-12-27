# SCANDAL • trzy busy i salon na Windows

Gałąź `miasto-scandal` zawiera salon na cztery auta oraz trzy niezależne pojazdy do zadania 263 w Mieście Mistrzów. Zamknięte paczki można pobrać w dowolnej kolejności. Skrypt pobierania znajduje się w projekcie. Każdy pojazd ma osobny spis, nazwy plików i folder modelu.

| Pojazd | Parametr Nazwa | Spis do pobrania | Folder |
|---|---|---|---|
| SCANDAL VIP Sport, niebieski | `scandal` | [scandal.json](scandal.json) | BraxhornScandal |
| SCANDAL II, rubinowy | `scandal-ii` | [scandal-ii.json](scandal-ii.json) | BraxhornScandalII |
| SCANDAL S8 R3, biały | `scandal-s8-r3` | [scandal-s8-r3.json](scandal-s8-r3.json) | BraxhornScandalS8 |

## Salon SCANDAL Mini Bus i Van • BUDDA R2

Pilot na Windows dla Claude’a, konto 2

```text
pobierz miasto-scandal scandal-salon-r2
```

[Spis części i sumy SHA-256](scandal-salon-r2.json) • zadanie 273

Po pobraniu otwórz `paczki/scandal-salon-r2/ODBIOR.md`. Do importu przenieś tylko `BraxhornScandalSalonR2/SCANDAL_BUDDA_R2.glb` z jego folderem. Podglądy, opis i wykaz materiałów zostaw poza Assets.

Model zawiera budynek z piętrem, otoczenie i cztery statyczne vany BUDDA. Wszystkie cztery są już na podestach. Paczka jest samodzielna. Trzy osobne pojazdy opisane niżej mają własne paczki.

Sprawdzono odczyt GLB w Blenderze i 39 osadzonych map 4K. W Unity 6 URP na Windows pozostają do sprawdzenia materiały, oświetlenie, kolizje, droga na piętro i wydajność. Miejsce na mapie wskaże właściciel.

## SCANDAL S8 R3 • przekazanie dla Claude’a, konto 2

Pilot na Windows

```text
pobierz miasto-scandal scandal-s8-r3
```

Otwórz `paczki/scandal-s8-r3/ODBIOR.md`. To trzeci bus. Wcześniejsze dwa pozostają pod swoimi nazwami. Zestaw zawiera model GLB z osobnymi szybami, 15 dźwięków, paletę, źródłową paczkę Blender i Unity 6 z FBX, film z dźwiękiem i dwa podglądy. W zestawieniu sylwetek R3 jest na dole. Do importu wybierz `BraxhornScandalS8/SCANDAL_S8_R3.glb`. Oryginalny ZIP w `Zrodla` otwieraj poza Assets. Nie kopiuj całego katalogu do projektu.

Wymiary z importu GLB w Blenderze to 5,955 × 2,606 × 1,941 m, z lusterkami. Rozstaw osi 3,830 m. Kontrola importu potwierdziła 644 816 trójkątów i 20 animowanych obiektów. Do sprawdzenia w Unity na Windows pozostają jazda, kolizje, obsługa kabiny, nawigacja, lusterka, światła, wsiadanie i oba wydechy. Zadania 263 i 273. Ten zapis sam nie zmienia sceny gry.

## SCANDAL II R3 • lusterka

Nowa paczka `scandal-ii` zastępuje poprzednią czerwoną wersję. Paczka niebieska pozostała w R2. Obudowy boczne mają 81 mm grubości prostopadle do szkła. Geometria po obu stronach ma różne kąty względem kierowcy. Sprawdzono linie widzenia z jednego położenia głowy w Blenderze. Podczas integracji podłączyć `ScandalMirrors.BindImported` i `SetViewer` zgodnie z `BraxhornScandalII/Opis.md`. Osobne sterowanie obejmuje dwa obrazy boczne oraz kamerę tylną w lusterku centralnym. Zmiany obejmują model i kod. Test w Unity na Windows pozostaje do wykonania.

## Zmiany R2

Poprawiono litery w grillu, na tyle i na pokrywach silnika obu modeli. Pierwszy zachowuje tablice TPI JA 50. W drugim obniżono dach z 2,375 m do 2,125 m nad podłożem (pomiar bez anteny). Przeprojektowano maskę z wylotami, reflektory, dolne wloty i siatkę grilla. W drugim busie skok przednich szyb wynosi 42 cm. Kamera i kolizja dachu wymagają ustawień dla tego profilu.

Każdy zaszyfrowany pakiet ma własny spis części i ich sum SHA-256. Po pobraniu sprawdzić wymiary i położenie zawiasów we właściwej skali. Testy wykonano na zasobach, bez uruchamiania Unity ani gry.

## SCANDAL II

Drugi model ma 577 959 trójkątów, 56 materiałów, 12 osadzonych obrazów, dziesięć osobnych obiektów szklanych oraz 20 kanałów ruchu. GLB przeszedł walidację z wynikiem 0 błędów i 0 ostrzeżeń. Kontrola sztywnych przekształceń objęła 360 klatek. Po lewej stronie zestawu zegarów umieszczono obrotomierz. Na środku deski znajduje się wyświetlacz GPS_Screen. Do zestawu dołączono dźwięki, ustawienia materiałów i osobny moduł C# do prowadzenia po trasie demonstracyjnej w Unity 6. Moduł wymaga Unity UI. Jego źródła i instrukcja znajdują się w folderze ScandalII.

GLB prezentuje statyczną mapę. Przy integracji z grą przypisać do ekranu wyjście nawigacji, podłączyć sieć drogową miasta oraz kamerę kierowcy. Sprawdzić reakcję na dotyk, zmianę trasy, cyfry prędkości, ruch drzwi i maski, kolizje, lampy oraz wydech w Play Mode. Zasoby pozostają poza aktywną sceną. Bez włączania kompilacji, edytora ani zdalnego pulpitu. Wersja z generatorem toru FBX do oddzielnych prób jest w prywatnym archiwum Windows.

## SCANDAL VIP Sport

Paczka do zadania 263 w Mieście Mistrzów. Właściciel zaakceptował wygląd i dźwięk pierwszego busa. Wariant drugi pozostaje oddzielny.

| Parametr pobierania | Wartość |
| --- | --- |
| Gałąź | `miasto-scandal` |
| Nazwa paczki | `scandal` |
| Spis | [pc/scandal.json](scandal.json) |
| Narzędzie | [pobierz_paczke.ps1](../unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1) |

Paczka zawiera model GLB w metrach, 51 materiałów, 11 osadzonych map, paletę materiałów z nazwami map oraz 12 efektów WAV i 3 pętle silnika OGG z opisem pochodzenia. Mapy wskazane przez paletę można wydzielić z GLB. Chropowatość i metaliczność są parametrami materiałów. Brak osobnej mapy AO. Osobne obiekty szyb i kloszy dziedziczą ruch właściwych drzwi i nadwozia. Przy rozdzieleniu szkła zachowano binarne dane geometrii, tekstur i animacji. Sprawdzono 536 878 trójkątów oraz 20 kanałów demonstracji. Walidator glTF zwrócił 0 błędów i 0 ostrzeżeń.

Do odbioru na komputerze właściciela użyć pobierania paczek Windows. Skrypt zamykający pochodzi z gałęzi Windows. Otwierać w kolejności ze spisu. Nie umieszczać rozpakowanych plików w publicznym repozytorium.

Przed jazdą w Unity wyłączyć automatyczne odtwarzanie klipu demonstracyjnego. Zastosować materiały URP i kontroler pojazdów gry. Sprawdzić zawiasy, uszczelki, podszybie i pozycję kierowcy, a następnie kamerę wewnętrzną, skręt, kolizje, lampy, dźwięki i obie smugi wydechu. Animacja wsiadania z filmu jest przykładowa i wymaga podpięcia postaci gracza. Zadanie przekazane do integracji. Bez uruchamiania edytora ani kompilacji gry.
