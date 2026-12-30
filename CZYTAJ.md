# WIEŻOWCE, MUZEUM I PARK, wersja 3 (30.12.2026)

Zlecenie właściciela z 29.12: wieżowce, muzeum i park mają być jak najbardziej realistyczne, w środku biura i miejsca na bójki, pod spodem nielegalne walki, przejścia, korytarze i wentylacja. Nic nie jest puste ani niedostępne.
Wersja 3 zastępuje paczkę `wiezowce-r2`. Właściciel nie chce tu oktagonów (30.12, 00:43): ma być dziko, na ustawki, poza klatką. Wszystkie oktagony i klatka z siatki są usunięte.
To jest zrobione i obejrzane w Blenderze. W Unity i w grze nic z tego jeszcze nie było uruchomione.

## Gdzie to włożyć
1. `WIEZE2` do `Assets/R1/WIEZE2`.
2. Zawartość `_tekstury` do `Assets/R1/_tekstury` (57 nowych plików, reszta tekstur już tam jest w 4K). Modele szukają ich w `../_tekstury/`.
3. Stare wieże, stare muzeum i stary park tego kwartału zostają wyłączone. ATLANTA zostaje stara (`Wieza_ATLANTA_212m.glb`) i dostaje dodatki. LONDON: użyć `LONDON.glb` z tej paczki, bo ma wycięte szkło w miejscu drzwi.

## Ustawienie
- Środek kwartału w grze (302.9, 0.21, 1025.2), skala 1.2944.
- Miejsce i obrót każdego budynku: `SPIS.json`, pola `x`, `z`, `obrot_unity`. Pozycja = środek + 1.2944 × (x, 0, z), obrót tylko wokół osi Y.
- `PARK_teren.glb`, `PARK_rzeczy.glb` i `PARK_kolizje.glb`: w środku kwartału, obrót 0, skala 1.2944.
- W plikach `.json` budynków punkt [x, y, z] ma Z w górę. Po wczytaniu przez glTFast to lokalnie (-x, z, -y).
- W `PARK_teren.json` punkt to [wschód, północ, wysokość], czyli w Unity (x, wysokość, północ).

## Co jest w plikach (przykład KORONA)
| Plik | Co to jest | Kiedy wczytać |
|---|---|---|
| `KORONA_LOD0/1/2.glb` | bryła | zawsze, przełączać wg odległości: do ok. 90 m, do ok. 300 m, dalej |
| `KORONA_bryla_kolizje.glb` | kolizje tarasu, ścian i dachu | razem z bryłą |
| `KORONA_drzwi.glb` + `.json` | drzwi zewnętrzne, każde skrzydło osobno | blisko budynku |
| `KORONA_wnetrze.glb` + `_kolizje` + `.json` | parter, piętro 1, piętro 2 | dopiero gdy gracz jest przy wejściu |
| `KORONA_podziemie.glb` + `_kolizje` + `.json` | całe podziemie, osobno od wieży | dopiero na schodach w dół, po wyjściu zwolnić |

- W LOD0 parter i piętra mają prawdziwe szyby i bez wnętrza widać przez nie pustkę. Z bliska trzymać wnętrze razem z LOD0, z daleka LOD1, gdzie szyby są nieprzezroczyste.
- `wytnij_w_ziemi` w opisie podziemia: prostokąt [x0, x1, y0, y1], w którym teren miasta ma mieć dziurę na schody.
- `wejscia`: skąd i dokąd się schodzi. `windy`: przystanki, także taras i dach. Szyb windy nie jest wymodelowany, więc winda przenosi gracza za zamkniętymi drzwiami. Kamera i dźwięk do zrobienia u Ciebie.
- `ruchome`: drzwi, śmigła wentylatora i tajny regał, który zasłania wejście do tunelu wentylacyjnego. Obiekty mają środek w osi ruchu.
- `miejsca`: ponad 300 punktów na bójki, ustawki, walki, spotkania i odbiór pieniędzy. Każdy ma pozycję, wolny promień i opis.
- `do_rozwalenia`: początki nazw lekkich rzeczy (krzesła, hokery, stoliki, skrzynki, beczki, opony, worki). Dać im fizykę, żeby w bójce latały i się przewracały. Część z nich ma też kształt w pliku `_kolizje`, więc przy fizyce sprawdzić, czy nie zderzają się same ze sobą.
- Światła o rodzaju `ogien` stoją przy beczkach i paleniskach. Tam dać płomień z gry, w modelu jest tylko żar.
- `swiatla`: pozycja, zasięg, kolor. Lumeny są dobrane do podglądu w Blenderze, w grze ustawić na oko. Nie włączać wszystkich naraz: tylko najbliższe, bez cieni, a resztę wypalić.
- Pliki `_kolizje` mają być niewidoczne, tylko jako Mesh Collider.

## Muzeum
- Nowa bryła `MUZEUM_LOD0/1/2.glb`, sala z tymi samymi eksponatami `MUZEUM_wnetrze.glb` (bez starej skorupy), przedsionek i kolizje bryły `MUZEUM_dodatki`, drzwi `MUZEUM_drzwi`.
- Kolizje w środku sali zrobić z eksponatów i kolumn, tak jak było.

## Park
- `PARK_dane.json` ma te same pola co dawny `park.json`: maska trawy, drzewa (x, z, rodzaj, obrót, wielkość) i fontanna. Drzewa i trawę bierze się z gry, w paczce ich nie ma.
- Wielka fontanna jest jedna, w tym samym miejscu (0, -26) i z tym samym brzegiem wody 5.98 m. Wodę i strumienie dać z gotowej fontanny z gry. Dwie małe przed muzeum są zwykłe.
- Staw w ogrodzie leży 22 cm pod trawą, dno do 95 cm, więc w terenie potrzebny jest dołek.
- `PARK_rzeczy.glb` ma 788 obiektów z 38 wzorów. Rysować przez instancje i chować małe rzeczy od ok. 60 m.

## Materiały do podmiany na te z gry
- `szklo`, `szklo_mleczne`: szkło przezroczyste. `szklo_okna`, `szklo_fas*`: szyby z obrazkiem pokoju, dać odbicie nieba.
- `woda`: woda z gry. `siatka`: wycinana przezroczystość, dwustronna. `led_*`, `ekran`: świecą.

## Czego pilnować
- Ma śmigać tak samo jak bez parku. Najpierw zmierzyć klatki bez kwartału, potem z nim. Park wraca do gry dopiero, gdy wynik jest równy.
- Nazwy budynków są robocze, właściciel ich nie zatwierdził.
- Żadnych wielkich ani czerwonych napisów na ekranie, nic nie podpowiadać.

## Co sprawdzone, a co nie
- Sprawdzone programem na siatkach kolizji: gracz o promieniu 30 cm dojdzie od drzwi do każdego miejsca w 13 wieżach i podziemiach, na tarasy i dachy, po parku, do muzeum, w ATLANCIE i LONDONIE.
- Obejrzane na zdjęciach z Blendera: wszystkie bryły, każdy rodzaj pomieszczenia przynajmniej raz i wszystkie cztery rodzaje hal pod ziemią.
- Niesprawdzone: wygląd w Unity, płynność, działanie drzwi i wind, walka w tych miejscach, strona wody i dźwięku.

## Budynki
- ZENIT (za Wieza_szklana_212m): 212 m; bar, biuro nieruchomości, skarbiec, zarząd, sala balowa; pod ziemią krąg z płonących beczek; trójkąty LOD0 40600, LOD1 7664, LOD2 6816, wnętrze 396140, podziemie 107739; miejsc 22
- DIAGON (za Wieza_szklana_183m): 183 m; galeria, kawiarnia, magazyn z bramą, biura, zarząd; pod ziemią plac między kontenerami; trójkąty LOD0 39720, LOD1 6320, LOD2 4312, wnętrze 363495, podziemie 76203; miejsc 22
- KASKADA (za Wieza_szklana_125m): 125 m; siłownia, kawiarnia, garaż, biura, speluna z bilardem; pod ziemią ring z palet i opon; trójkąty LOD0 36941, LOD1 4308, LOD2 3452, wnętrze 448397, podziemie 96895; miejsc 23
- MIEDZIANA (za Wieza_szklana_111m): 111 m; sklep BRAXHORN, restauracja, stara sala bokserska, studio telewizyjne i serwerownia, sala konferencji prasowych; pod ziemią ring z palet i opon; trójkąty LOD0 38204, LOD1 4192, LOD2 2728, wnętrze 653060, podziemie 98239; miejsc 21
- POLARIS (za Wieza_szklana_154m): 154 m; optyk, restauracja, kuchnia, klinika sportowa, pokoje i salon; pod ziemią pusty basen; trójkąty LOD0 50481, LOD1 7232, LOD2 5144, wnętrze 360491, podziemie 68015; miejsc 21
- BASTION (za Wieza_jasna_smukla_93m): 93 m; siłownia, kawiarnia, garaż, piętro w budowie, studio telewizyjne i serwerownia; pod ziemią plac między kontenerami; trójkąty LOD0 117894, LOD1 11304, LOD2 5128, wnętrze 304853, podziemie 76203; miejsc 22
- IMPERIAL (za Wieza_biala_smukla_105m): 112 m; restauracja, galeria, kuchnia, sala konferencji prasowych, sala balowa; pod ziemią pusty basen; trójkąty LOD0 156762, LOD1 18226, LOD2 7606, wnętrze 513114, podziemie 70331; miejsc 20
- AERO (za Wieza_z_ladowiskiem_118m): 118 m; bar, galeria, garaż, pokoje i salon, melina ekipy; pod ziemią plac między kontenerami; trójkąty LOD0 64570, LOD1 6330, LOD2 4960, wnętrze 361979, podziemie 79947; miejsc 24
- KORONA (za Wieza_bezowa_piramida_111m): 111 m; bar, sklep BRAXHORN, magazyn z bramą, biura, nocny klub z parkietem; pod ziemią krąg z płonących beczek; trójkąty LOD0 209912, LOD1 13886, LOD2 6026, wnętrze 558611, podziemie 107739; miejsc 23
- WAWER (za Wieza_biala_105m): 116 m; biuro nieruchomości, galeria, skarbiec, biura, zarząd; pod ziemią krąg z płonących beczek; trójkąty LOD0 296269, LOD1 20778, LOD2 8750, wnętrze 525776, podziemie 114515; miejsc 21
- OGRODOWA (za Wieza_szklana_96m): 96 m; barber, galeria, kuchnia, pokoje i salon, klinika sportowa; pod ziemią pusty basen; trójkąty LOD0 103739, LOD1 10016, LOD2 3208, wnętrze 297999, podziemie 70331; miejsc 21
- MERKURY (za Wieza_bezowa_szeroka_105m): 105 m; optyk, restauracja, kuchnia, klinika sportowa, sala konferencji prasowych; pod ziemią pusty basen; trójkąty LOD0 232468, LOD1 15462, LOD2 6674, wnętrze 666156, podziemie 74599; miejsc 20
- GRANIT (za Wieza_bezowa_piramida_108m): 108 m; barber, kawiarnia, stara sala bokserska, biura, pokoje i salon; pod ziemią ring z palet i opon; trójkąty LOD0 141952, LOD1 15134, LOD2 6442, wnętrze 400453, podziemie 96895; miejsc 20
