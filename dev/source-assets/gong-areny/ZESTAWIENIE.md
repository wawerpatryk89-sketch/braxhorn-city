# GONG: zestawienie

## Wymiary

| Wymiar | Wartość |
|---|---|
| Wysokość | 4,98 m |
| Szerokość z liną | 4,83 m |
| Głębokość | 1,73 m |
| Cokół | 4,50 × 1,70 × 0,45 m |
| Średnica dzwonu | 1,93 m |
| Uchwyt liny nad ziemią | 1,3 m w spoczynku, 1,0 m po naciągnięciu |

- 1 jednostka = 1 m, skala 1, 1, 1. Punkt początkowy (0, 0, 0): środek spodu cokołu.
- Przód: oś -Y w Blenderze (tablica, napisy na dzwonie). Lina jest po lewej stronie.

## Ruchome części

| Oś | Co obraca | Zakres względem spoczynku |
|---|---|---|
| OS_Ramie | ramię z rękawicą | od -14,45° (uderzenie) do +24° (naciągnięcie) |
| OS_Lina (pod OS_Ramie) | lina z uchwytem | zwisa pionowo i lekko się buja |
| OS_Dzwon | dzwon z jarzmem | około ±5° po uderzeniu |

- Plus oznacza ruch przeciwny do wskazówek zegara, patrząc z przodu. W pełnym zakresie nic się nie przecina.
- Animacja `Uderzenie`: 6 s, 30 kl./s, rękawica trafia w dzwon w klatce 30 (1,0 s).
- KOL_Uchwyt_interakcja: bryła wokół liny. Potrzebna tylko, gdy gracz ma sam uderzać w gong.

## Trójkąty

| Element | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Cokol | 5 416 | 2 016 | 552 |
| Stojak | 11 576 | 3 584 | 1 148 |
| Dzwon | 8 462 | 3 234 | 858 |
| Ramie | 38 415 | 9 895 | 2 395 |
| Lina | 2 032 | 664 | 272 |
| Litery_GONG | 1 199 | 348 | 225 |
| Litery_Dzwon | 8 999 | 3 791 | 1 815 |
| Litery_BRAX | 5 506 | 2 476 | 1 048 |
| **Razem** | **81 605** | **26 008** | **8 313** |

Kolizje: 16 brył wypukłych, 648 trójkątów. Kolizje dzwonu, ramienia i liny ruszają się razem z osiami.

## Materiały

| Materiał | Zastosowanie | Mapy |
|---|---|---|
| Wstega | skręcony hak, słupek, ramię | 4096 px |
| Dzwon | kuta tarcza dzwonu | 2048 px |
| Rekawica | rękawica z mankietem | 2048 px |
| Granit | cokół | 2048 px, powtarzalny |
| Braz, StareZloto | okucia, litery, lamówki | 1024 px, powtarzalne |
| Stal, Lina | kotwy, lina | 512 px, powtarzalne |

- Mapy: BaseColor (sRGB), Normal (OpenGL, Y+), ORM (R = AO, G = chropowatość, B = metaliczność).
- UVMap: tekstury. UV2_Swiatlo: oświetlenie.

## Znak przed walką i uruchomienie w grze

Gong nie wybija godzin, robi to wieża zegarowa. Gong odzywa się tylko godzinę czasu gry przed walką w arenie, trzema uderzeniami. W dni bez walk milczy.

1. Modele GONG_LOD0, LOD1, LOD2 i KOLIZJE umieść pod jednym pustym obiektem.
2. Dodaj do niego skrypt `skrypt/Gong.cs` i przypisz AudioSource oraz `dzwiek/gong_znak.wav` (pole Uderzenie Znaku).
3. Gdy walka zostaje ustalona, wywołaj `ZaplanujWalke(20f)` dla 20:00. Można zaplanować kilka walk.
4. Co klatkę podawaj czas gry: `UstawCzasGry(13.5f)` oznacza 13:30. Resztę gong robi sam.
5. Po śnie lub szybkiej podróży wywołaj `UstawCzasBezDzwonienia(godzina)`. Pominięte znaki przepadają.
6. Po wczytaniu gry wywołaj `OdwolajWszystkieWalki()`, ustaw czas i zaplanuj walki od nowa.

- `ZaplanujWalke` bierze najbliższą podaną godzinę, także po północy. Walkę planuj najwyżej dobę naprzód.
- Gdy do walki zostało mniej niż godzina, znaku nie będzie, a metoda zwraca `false`.
- `OdwolajWalke(20f)` odwołuje walkę razem ze znakiem.
- `poZnaku` uruchamia się raz na znak. Można tam podpiąć komunikat „Za godzinę walka w arenie”.
- Gdy znak wypada o pełnej godzinie, gong czeka, aż wieża skończy ją wybijać (od 5 do 24 s). Dzięki temu dźwięki się nie nakładają. Bez wieży wyłącz `czekajNaWieze`.
- Gracz nie może sam uderzyć w gong. Zmienia to `pozwolGraczowi`, wtedy działa `Uderz()`.
- Żeby gong było słychać w całej dzielnicy, ustaw w AudioSource: Spatial Blend 1, Min Distance około 25 m, Max Distance około 500 m.

Skrypt obraca osie we wszystkich LOD naraz, więc nie potrzebuje animacji z GLB. Użyj jednego albo drugiego. Jeśli ramię odchyla się w złą stronę, zmień `znakObrotu` z -1 na 1.

Skrypt skompilowano i sprawdzono poza Unity, między innymi dla walk po północy, kilku walk w dniu, odwołania i przeskoku czasu. W samym Unity nie był uruchamiany.

## Dźwięk

- `gong_znak.wav`: znak przed walką, niższy ton i echo zabudowy, 11 s, mono, 48 kHz.
- `gong_uderzenie.wav`: jedno uderzenie, 7 s, mono, 48 kHz.
- `gong_koniec_rundy.wav`: trzy uderzenia, 8 s, mono, 48 kHz.
- Dźwięki są zsyntetyzowane, bez cudzych nagrań. Font Anton na licencji OFL.
