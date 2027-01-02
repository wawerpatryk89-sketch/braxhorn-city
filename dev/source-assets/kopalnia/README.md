# Kopalnia węgla w lesie

Gotowa do wstawienia, ale **nie ustawiona na mapie**. Miejsce w lesie wybiera właściciel. Zrobiona w Blenderze 5.3 dla Unity 6.7 URP na Windows.

Mała działająca kopalnia pod ziemią. Kolejka wozi węgiel z przodka, taśma podnosi go do silosu, pod silosem ładuje się ciężarówka BRAXHORN i jedzie z węglem do elektrowni. Gracz zjeżdża windą na poziom 15 m, chodzi chodnikami i może wyjść skośną upadową obok taśmy. Jest też gotowa misja „Towar pod węglem".

**Potrzebuje paczki `dev/source-assets/elektrocieplownia`**: bierze z niej ciężarówkę, pył i tekstury stali oraz węgla.

- `unity/Kopalnia/`: cały folder do `Assets/`, razem z plikami `.meta`.
- `widoki/rzut.png`: plan z wymiarami, otworami w terenie i miejscem na drogę. **Zacznij od niego.**
- `widoki/`: rendery z Blendera, nie z Unity.
- `ZESTAWIENIE.md`: trójkąty, materiały, skrypty, misja, źródła.
- `zrodla/`: skrypty, z których powstały modele, tekstury i dźwięki, oraz próby działania. Nie idą do gry.

Pliki leżą w zwykłym gicie, bez LFS.

## Jak wstawić na mapę

1. Wstaw najpierw paczkę `elektrocieplownia` i raz wybierz `Tools > Elektrociepłownia > Przebuduj prefab i materiały`.
2. Skopiuj `unity/Kopalnia` do `Assets/Kopalnia` razem z plikami `.meta`.
3. Otwórz scenę miasta i wybierz `Tools > Kopalnia > 1. Wstaw kopalnię do otwartej sceny`. Za pierwszym razem trwa to dłużej, bo ustawia import tekstur 4K i składa prefab.
4. Przesuń kopalnię w las. Punkt zerowy to środek placu, +Z to północ, droga dochodzi od południa. Obracaj tylko wokół osi Y. Skala taka jak miasta, równa w trzech osiach. **Y kopalni = poziom placu.**
5. `Tools > Kopalnia > 2. Dopasuj teren`. Narzędzie wyrównuje teren pod placem, robi skarpę 22 m, wycina dwa otwory i usuwa drzewa oraz trawę z placu. Działa na obiekcie Terrain, Ctrl+Z cofa.
6. Doprowadź drogę do punktu `Połączenie z drogą`: x -32,25, z -78, szerokość 7 m, wysokość 0. Prawy pas wjazdu to x -30,5, wyjazdu x -34.
7. `Tools > Kopalnia > 3. Sprawdź ustawienie`. Raport mówi, czy teren nie wystaje, czy są otwory, czy pas ciężarówki jest wolny i czy droga dochodzi równo. Popraw wszystko, co ma napis POPRAW.

### Gdy teren nie jest obiektem Terrain

Zrób ręcznie w układzie kopalni:

| Co | Gdzie |
|---|---|
| Równy teren 12 cm poniżej placu | x od -49 do 79, z od -82 do 44, dalej skarpa |
| Otwór 1, szyb | koło o promieniu 2,7 m, środek x 56, z -14 |
| Otwór 2, upadowa | prostokąt x 50,5-70, z 20,2-26 |
| Pod ziemią nic innego | x 50-120, z -20-68, głębokość do 20 m |

Otwory są przykryte budynkiem szybu i nasypem, z góry ich nie widać.

### Uwaga: gracz pod terenem

Kopalnia leży **pod** powierzchnią terenu. Jeśli gra ma skrypt, który wyciąga gracza spadającego pod mapę, wyłącz go w obszarze z tabeli, inaczej wyrzuci gracza z chodnika.

## Ciężarówka: kopalnia i elektrownia

1. `Tools > Kopalnia > 4. Dodaj ciężarówkę z automatycznym kursem`.
2. W komponencie `Kurs Wegla` wskaż obiekt `Elektrocieplownia`.
3. Ustaw puste obiekty na prawym pasie drogi od kopalni do elektrowni: co 20-60 m i na każdym zakręcie. Przeciągnij je do pola `Droga Tam`. Powrót liczy się sam na drugim pasie.

Auto samo ładuje się pod silosem, staje na wadze, jedzie, wysypuje w elektrowni i wraca. Wyłącz wtedy `autoRun` w ciężarówce, która jest w prefabie elektrowni, żeby dwa auta nie spotkały się przy wysypie. Gracz może robić to samo ręcznie: wystarczy stanąć pod silosem.

## Koparka

Koparki tu nie ma, bo poprawia ją inny wykonawca. Miejsce na nią to punkt `Miejsce na koparkę` przy hałdach: x -2,5, z -6,5. Do czasu, aż będzie gotowa, ciężarówkę ładuje silos.

## Jak podłączyć do gry

| Kiedy | Wywołanie |
|---|---|
| Własny przycisk UŻYJ (AKCJA w mieście) | `Uzycie.Akcja = () => mojPrzycisk;` |
| Własne podpowiedzi na ekranie | `Uzycie.Podpowiedz = tekst => ...;` |
| Start misji | `KopalniaMisja.Zacznij()` |
| Punkt na mapie albo GPS | `KopalniaMisja.PunktCelu` |
| Wynik misji | zdarzenia `onWykonana`, `onNieudana` w Inspectorze |
| Prąd w kopalni | `KopalniaWegla.Instance.UstawPrad(false)` |
| Winda bez gracza | `KopalniaWinda.Jedz(true = w górę)` |
| Ile węgla jest w silosie | `KopalniaWegla.Instance.Silos` w tonach |

## Do sprawdzenia i do zrobienia

- **W edytorze Unity nic z tego nie było uruchamiane.** Skrypty kompilują się z bibliotekami Unity 2021, a 60 prób działania przeszło na tych samych skryptach z małym zastępstwem silnika (`zrodla/proba_dzialania`). Import, materiały URP, prefab, światło pod ziemią i wydajność trzeba sprawdzić na PC.
- **Górników jeszcze nie ma.** Stanowiska pracy są gotowe w obiekcie `Stanowiska górników`. Ludzie będą osobną paczką.
- **URP: ustaw Rendering Path na Forward+ albo Deferred.** Pod ziemią świeci naraz do 10 lamp.
- **URP: w pliku ustawień URP musi być włączone `Terrain Holes`.** Bez tego otwory działają w kolizji, ale teren dalej je zasłania.
- **Tekstury zajmują dużo miejsca.** Gdy brakuje pamięci karty, wybierz `Tools > Kopalnia > Tekstury 2K`.
- **Android nie jest przygotowany.**

Najpierw osobno: `Tools > Kopalnia > Zbuduj scenę demo`, potem Play. Scena ma własny teren, gracza, misję i dwie ciężarówki.
