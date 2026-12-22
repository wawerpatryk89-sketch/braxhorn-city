# Miasto Mistrzów • jak oddać model i jak puścić build

Dla właściciela, wykonawcy modeli, GPT i Claude. Stan z 22.12.2026, po buildach #133–#136.

**Najważniejsze:** nowy model najpierw przechodzi próbkę w Unity (ok. 5 minut). Dopiero potem trafia do builda, który trwa wiele godzin.

## 1. Kolejność

1. Wykonawca oddaje plik według punktu 2.
2. GPT lub Claude pakuje go do zaszyfrowanej paczki i dopisuje do gry.
3. Próbka w Unity (punkt 3). Wynik musi brzmieć `PROBKA KONIEC złe=brak`.
4. Właściciel pisze „puszczaj”. Bez tego nikt nie startuje builda.
5. Build. W tym czasie nikt nie wgrywa niczego na gałąź builda.

## 2. Co wykonawca sprawdza przed oddaniem pliku .glb

| Zasada | Co się działo bez niej |
|---|---|
| Obrazy w PNG albo JPEG. Bez WebP. | Aquapark V10 nie wczytał się wcale (#136). |
| Bez kompresji Draco. | glTFast w tym projekcie jej nie czyta. |
| Prawdziwe tekstury w środku pliku. Bez zaślepek 1×1 i odnośników do folderów spoza paczki. | Bar FALA byłby biały, bez siedmiu tekstur. |
| Tekstura używa zestawu UV 0 albo 1. Nigdy 2, 3, 4. | Koszule i kurtka załogi stacji miałyby źle nałożone obrazy. |
| Model bez animacji ma nad sobą dodatkowy pusty węzeł. | Unity zmienia nazwę jedynego głównego węzła na nazwę pliku. Stacja nie znalazła `BRAXHORN_Z330` (#136). |
| Nazwy punktów, drzwi i ruchomych części bez zmian i bez powtórzeń. | Skrypt gry nie znajduje części. |
| Jedna animacja całej sceny, jeśli scena się rusza. | Montaż wymaga dokładnie jednego klipu. |

Do pliku dołącz listę: punkt wstawienia, oczekiwane wymiary, liczba punktów, klipów i postaci. Z tego powstaje test.

## 3. Próbka w Unity, bez APK

Gałąź `claude/mm-probka-modeli`, plik `.github/workflows/mm-probka-modeli.yml`. Startuje sama po wgraniu zmiany na tę gałąź.

1. Dopisz paczkę do `PACZKI` w `unity-tools/mistrzowie/probka/probka_modeli.py` oraz jej folder i pliki `.meta` w `sparse-checkout`.
2. Dopisz test modelu w `unity-tools/mistrzowie/probka/ProbkaModeli.cs`: położenie, punkty, klipy, tekstury.
3. Wgraj na tę gałąź. Ta sama wersja Unity i te same pakiety co w grze.
4. Czytaj w logu:
   - `WYMAGANE, KTÓRYCH glTFast NIE UMIE` musi być `brak`,
   - `PRZEGLĄD … UWAGA` to zaślepki, WebP albo zły zestaw UV,
   - `PROBKA RAPORT … Error` to błąd, którego zwykły log builda nie tłumaczy,
   - `PROBKA KONIEC złe=brak` oznacza zgodę na dalszy krok.

Błąd w zapisie pliku poprawia `unity-tools/mistrzowie/modele_mm127.py`. Nie zmienia siatek, animacji ani wyglądu, a oryginał w paczce zostaje. Gdy wykonawca odda poprawny plik, skrypt nic w nim nie zmieni.

## 4. Dopisanie modelu do gry

1. Paczka w `unity-city/Prywatne/`, zaszyfrowana certyfikatem `recipient.crt`, z sumami SHA-256 w `manifest.json`. Repozytorium jest publiczne, więc modelu nie wgrywa się otwarcie.
2. Wpis w `PACKAGES` w `unity-tools/mistrzowie/montaz_wlasciciela.py`.
3. Plik `.meta` ze stałym GUID dla każdego pliku. Obraz ma mieć pełny `.meta` z `TextureImporter`. Sam GUID powoduje, że Unity czyta obraz jako cubemapę.
4. Montaż w kodzie z kontrolą położenia i liczby części. Nowy obiekt zastępuje stary, stary wychodzi. Usuwanie tylko z listą i zgodą właściciela.
5. Aktualizacja wiersza w `WDROZENIA_MM127.md`.

## 5. Build

- Workflow `mistrzowie-apk.yml`, gałąź `gpt/miasto-mistrzow-kasyno-t11-20261105`, ręcznie: `etap=apk`, `commit=<pełny SHA czubka>`, `pelne_zapisy=true`. Jeden build naraz.
- Etapy zapisują się po kolei: import → miasto → gracz → cienie → trawa → świat → dane → APK. Po awarii zapisane etapy zostają.
- Zmiana samego workflow, `ci_machines.py` i testów: następny build idzie dalej od ostatniego zapisu.
- Zmiana gry (modele, kod w `unity-city`, skrypty przygotowania): wszystkie etapy od początku, razem z importem (ok. 3 godziny). Wyjątek musi być wpisany i sprawdzony w `ci_machines.py`, tak jak `IMPORT_132`.
- Nowe rzeczy zbieraj więc razem, zamiast dorzucać po jednej w trakcie.

## 6. Gdy build padnie

1. Znajdź pierwszy błąd w pierwszym nieudanym kroku. Ostatnie linie zwykle mówią tylko „exit code 1”.
2. Sprawdź kolejne kroki na zapas, nie tylko ten jeden błąd.
3. Popraw, przetestuj, wtedy zapytaj właściciela o zgodę na build.

| Build | Przyczyna | Co zrobiono |
|---|---|---|
| #133 | FALA obrócona | poprawione osie, zapis miasta przed barem |
| #134 | serwer tekstur zwrócił błąd 500 | ponawianie pobierania do ok. 15 minut |
| #135 | GitHub odmówił założenia miejsca na zapisy (403), bo gra nie była czubkiem gałęzi | miejsce nie wskazuje już starszego commita |
| #136 | aquapark w WebP, stacja bez nazwy głównego węzła | `modele_mm127.py` i kontrola modeli na początku etapu miasta |

## 7. Czego nie robić

- Nie startować builda bez słowa „puszczaj” od właściciela.
- Nie wgrywać na gałąź builda, gdy build trwa.
- Nie pomijać obiektu, żeby build przeszedł. Etap z brakującym obiektem nie może się zapisać jako gotowy.
- Nie pisać „działa”, jeśli sprawdzono tylko kod. Osobno podać: testy kodu, próbka w Unity, gra na telefonie.
