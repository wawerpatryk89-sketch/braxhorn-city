# Osiedlowe boisko z szatniami: raport po ponownym imporcie GLB

Dziesięć plików GLB odczytałem ponownie i zmierzyłem siatkę. Współrzędne podaję w układzie Unity: X w prawo, Y w górę, +Z do ulicy. Odczyt odtwarza zasadę glTFast (odwrócona oś X). Walidator glTF Khronos: 0 błędów i 0 ostrzeżeń w każdym pliku. W edytorze Unity ani w URP niczego nie uruchamiałem.

## Wymiary i sprawdzenia

| Element | Wymagane | Po imporcie |
|---|---|---|
| Granica działki 88 × 84 m | X ±44, Z ±42 | X ±41,05, Z ±41,50 |
| Zakres w świecie Unity | X 1190–1278, Z 704–788 | X 1192,95–1275,05, Z 704,50–787,50 |
| Pole gry, po zewnętrznych krawędziach linii | 64 × 42 m | 64,000 × 42,000 m |
| Środek pola | (0; 0; +5) | (0,00; 0; 5,00) |
| Linie wpasowane w murawę, bez nakładania warstw | 0 m² | 0,0000 m² nakładki |
| Wybieg do najbliższej przeszkody | min. 3 m | 3,465 m (piłkochwyt) |
| Murawa z wybiegiem 3 m | min. 70 × 48 m | 70,40 × 48,40 m |
| Bramka zachodnia, światło | 5 × 2 m | 5,001 × 2,001 m |
| Wyzwalacz gola, bramka zachodnia | od 32,22 m (cała piłka za linią) | X ±32,220…33,20, szer. 5,00, wys. 1,94 m |
| Bramka wschodnia, światło | 5 × 2 m | 5,001 × 2,001 m |
| Wyzwalacz gola, bramka wschodnia | od 32,22 m (cała piłka za linią) | X ±32,220…33,20, szer. 5,00, wys. 1,94 m |
| Pawilon po licu ścian | 22 × 9 m | 22,000 × 9,000 m |
| Dach pawilonu z okapem | – | 22,60 × 10,90 m, wierzch 3,83 m |
| Pomieszczenia pawilonu | 2 szatnie, 2 natryski, magazynek, WC, apteczka | 8 zamkniętych pomieszczeń |
| Furtka od ulicy, światło po otwarciu | założone min. 1,2 m | 1,220 m |
| Furtka do parku, światło po otwarciu | założone min. 1,2 m | 1,220 m |
| Brama serwisowa, światło po otwarciu | założone min. 4,0 m | 4,040 m |
| Drzwi holu, światło po otwarciu | założone min. 1,6 m | 1,688 m |
| Drzwi szatni gospodarzy, światło po otwarciu | założone min. 0,9 m | 0,944 m |
| Drzwi szatni gości, światło po otwarciu | założone min. 0,9 m | 0,944 m |
| Drzwi apteczki, światło po otwarciu | założone min. 0,9 m | 0,944 m |
| Drzwi WC, światło po otwarciu | założone min. 0,9 m | 0,944 m |
| Drzwi magazynku, światło po otwarciu | założone min. 2,0 m | 2,290 m |
| Przejście do natrysków gospodarzy, światło po otwarciu | założone min. 0,9 m | 1,000 m |
| Przejście do natrysków gości, światło po otwarciu | założone min. 0,9 m | 1,000 m |
| Trybuna | 60 miejsc | 60 siedzisk, 60 punktów |
| Maszty oświetleniowe | 6 słupów, światło w dół | 6 słupów, wys. 12,00 m; oś 41° od pionu, brzeg stożka 88° (poziom = 90°) |
| Piłkochwyty | za bramkami | 48,4 m × 6,0 m |
| Ogrodzenie | – | wys. 2,05 m |
| Punkty zawodników | 7 na zespół | 7 + 7 |
| Szafki zawodników | – | 28 z otwieranymi drzwiami |
| Trasa z szatni do środka pola, kapsuła Ø 0,70 × 1,80 m | bez przerwy | 41,7 m, najmniejszy odstęp od osi 0,469 m (otwarte drzwi szatni) |
| Próg na trasie | założone ≤ 0,02 m | 0,015 m przy drzwiach holu |
| Kolizja gruntu | jedna ciągła bryła | jeden wielokąt, 0 otworów, 5076,8 m² |
| Ruch skrzydeł: drzwi, furtki, brama | bez kolizji, w granicy działki | najmniejszy luz 4 mm, zapas do granicy 0,97 m |
| Drzwi 28 szafek | bez kolizji | najmniejszy luz 0,11 m |
| Siatka_Bramka_Wschod_LOD0: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,45 m, kształtów: 3 |
| Siatka_Bramka_Zachod_LOD0: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,45 m, kształtów: 3 |
| Siatka_Pilkochwyt_Wschod_LOD0: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,54 m, kształtów: 1 |
| Siatka_Pilkochwyt_Zachod_LOD0: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,54 m, kształtów: 1 |
| Klipy ruchu w GLB | otwarcie i zamknięcie każdej części | 82 klipów, każdy zawiera ruch |
| Nakładające się powierzchnie w tej samej płaszczyźnie | 0 | 0 par |
| Skala węzłów | 1 | 1 we wszystkich węzłach |
| Trójkąty zdegenerowane | 0 | 0 |
| Skala wzorów w metrach (UV wobec świata) | 1,00 | 0,77…1,03 (odchyłki tylko na fazach i rurkach) |
| Tekstury | 4096 × 4096 | 41 plików, wszystkie 4096 × 4096 |
| Ten sam materiał w różnych modułach | jednakowy | tak |
| Kolejne LOD lżejsze | LOD0 > LOD1 > LOD2 | 167 712 / 36 764 / 10 776 |

Wartości „założone” są moje, w zleceniu ich nie było. Światło drzwi i furtek jest liczone po otwarciu, razem z grubością skrzydła.

## Trójkąty i materiały na każdy LOD

| | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Trójkąty | 167 712 | 36 764 | 10 776 |
| Różne materiały | 32 | 31 | 31 |
| Podsiatki do narysowania | 419 | 321 | 197 |

| Plik | Zawartość | Rozmiar X × Y × Z, m | Trójkąty LOD0 / 1 / 2 | Materiały LOD0 / 1 / 2 | Kolizje i wyzwalacze |
|---|---|---|---|---|---|
| `Boisko_01_Nawierzchnia.glb` | murawa, linie, kostka, odwodnienie, ślady użytkowania, ciągła kolizja gruntu | 78,80 × 0,31 × 83,00 | 3 002 / 2 406 / 916 | 10 / 9 / 8 | 1 |
| `Boisko_02_Pawilon_Bryla.glb` | ściany, dach, stolarka, rynny, drzwi zewnętrzne, oprawy pod okapem | 22,60 × 5,27 × 11,01 | 22 538 / 7 750 / 740 | 16 / 16 / 13 | 21 |
| `Boisko_03_Pawilon_Wnetrze.glb` | ściany działowe, szafki, ławki, natryski, WC, apteczka, magazynek | 21,30 × 2,95 × 8,31 | 34 012 / 6 990 / 2 490 | 13 / 13 / 12 | 38 |
| `Boisko_04_Ogrodzenie_Bramy.glb` | ogrodzenie, 2 furtki, brama serwisowa, szyld, regulamin | 82,09 × 2,54 × 82,16 | 33 336 / 3 556 / 1 882 | 6 / 6 / 3 | 11 |
| `Boisko_05_Bramki_Siatki.glb` | bramki z kotwami, siatki, piłkochwyty, banery, wyzwalacze goli | 71,40 × 6,62 × 48,70 | 26 344 / 4 504 / 968 | 6 / 6 / 4 | 38 |
| `Boisko_06_Trybuna_Lawki.glb` | trybuna, wiaty z ławkami, stolik sędziego, barierka | 66,29 × 2,67 × 55,54 | 28 120 / 5 692 / 2 512 | 9 / 9 / 8 | 33 |
| `Boisko_07_Oswietlenie.glb` | 6 masztów, klosze (emisja) i światła osobno | 50,30 × 12,54 × 60,50 | 10 704 / 1 140 / 828 | 5 / 5 / 4 | 12 |
| `Boisko_08_Rekwizyty.glb` | tablica wyników, piłka, torba kapitana, chorągiewki, pachołki, woda, ręczniki | 64,12 × 5,25 × 74,82 | 9 600 / 4 726 / 440 | 7 / 6 / 5 | 13 |
| `Boisko_09_Punkty.glb` | punkty i obrys wycięcia gruntu | 78,80 × 0,00 × 83,00 | 0 / 0 / 0 | 0 / 0 / 0 | 1 |
| `Boisko_10_Deszcz.glb` | mokra warstwa na kostce, tylko po deszczu | 78,80 × 0,00 × 83,00 | 56 / 0 / 0 | 1 / 0 / 0 | 0 |

Węzeł `Nazwa` trzyma oś ruchu, a jego dzieci `Nazwa_LOD0…2` siatki. Gdy brakuje LOD2 (ślady, tabliczki, drobne rekwizyty), obiekt pokazuje LOD1, a potem znika. Progi ustawia `BoiskoSetup.cs`.

## Pawilon

| Pomieszczenie | W świetle ścian | Powierzchnia |
|---|---|---|
| Szatnia gospodarzy | 5,60 × 5,30 m | 29,7 m² |
| Szatnia gości | 5,60 × 5,30 m | 29,7 m² |
| Natryski gospodarzy | 5,60 × 2,85 m | 16,0 m² |
| Natryski gości | 5,60 × 2,85 m | 16,0 m² |
| Hol | 2,20 × 8,30 m | 18,3 m² |
| Apteczka | 3,50 × 3,90 m | 13,6 m² |
| WC | 3,80 × 3,90 m | 14,8 m² |
| Magazynek | 7,45 × 4,25 m | 31,7 m² |

## Wysokości wejść

| Miejsce | Lokalnie Y | Świat Y |
|---|---|---|
| Furtka od ulicy, furtka do parku, brama serwisowa | 0,000 | 0,2071 |
| Murawa, kostka, ruszt odwodnienia | 0,000 (ruszt −0,003) | 0,2071 |
| Progi i posadzka pawilonu | +0,015 | 0,2221 |

## Obrys wycięcia gruntu

Jeden wielokąt bez otworów, 5076,8 m² z 7392 m². Węzeł `OBRYS_Wyciecie_Gruntu` w `Boisko_09_Punkty.glb`, te same punkty w `punkty.json`. Kolejno (X; Z) lokalnie:

(11,0; −40,0) (−12,5; −40,0) (−12,5; −41,5) (−15,5; −41,5) (−15,5; −31,0) (−17,0; −31,0) (−17,0; −22,0) (−38,3; −22,0) (−38,3; 32,0) (−17,0; 32,0) (−17,0; 36,5) (−16,0; 36,5) (−16,0; 41,5) (−12,0; 41,5) (−12,0; 36,5) (9,0; 36,5) (9,0; 32,0) (35,3; 32,0) (35,3; 41,5) (40,5; 41,5) (40,5; −23,5) (17,0; −23,5) (17,0; −39,5) (11,0; −39,5)

Poza obrysem grunt, trawnik, chodnik i jezdnia zostają miejskie. Moduł nie zawiera zieleni. Słupki ogrodzenia i cztery z sześciu masztów stoją w gruncie miasta. Nawierzchnia kończy się 0,5 m przed granicą działki od ulicy i od parku: ten pas dokłada integrator razem z podłączeniem.

## Części ruchome

Kolider jest dzieckiem ruchomego węzła. Każda część ma klip `Otworz_…` i `Zamknij_…` (1,2 s). Poza spoczynkowa to zamknięcie.

| Węzeł | Oś (Unity X; Y; Z) | Obrót Y | Klip |
|---|---|---|---|
| `Drzwi_Hol_L` | (−4,694; 0,025; −31,045) | −92° | `Drzwi_Hol` |
| `Drzwi_Hol_P` | (−2,906; 0,025; −31,045) | +92° | `Drzwi_Hol` |
| `Drzwi_Apteczka` | (4,456; 0,025; −31,045) | −92° | `Drzwi_Apteczka` |
| `Drzwi_WC` | (9,244; 0,025; −31,045) | +92° | `Drzwi_WC` |
| `Drzwi_Magazynek_L` | (10,995; 0,025; −38,694) | +100° | `Drzwi_Magazynek` |
| `Drzwi_Magazynek_P` | (10,995; 0,025; −36,306) | −100° | `Drzwi_Magazynek` |
| `Drzwi_Szatnia_Gosp` | (−5,068; 0,025; −32,606) | +95° | `Drzwi_Szatnia_Gosp` |
| `Drzwi_Szatnia_Gosc` | (−2,532; 0,025; −35,594) | +95° | `Drzwi_Szatnia_Gosc` |
| `Drzwi_Kabina_Dostepna` | (7,606; 0,120; −33,045) | −95° | `Drzwi_Kabina_Dostepna` |
| `Drzwi_Kabina` | (9,606; 0,120; −33,045) | −95° | `Drzwi_Kabina` |
| `Furtka_Ulica` | (−14,600; 0,000; 41,000) | +95° | `Furtka_Ulica` |
| `Furtka_Park` | (−14,600; 0,000; −41,000) | −95° | `Furtka_Park` |
| `Brama_Serwisowa_L` | (36,150; 0,000; 41,000) | +92° | `Brama_Serwisowa` |
| `Brama_Serwisowa_P` | (40,250; 0,000; 41,000) | −92° | `Brama_Serwisowa` |
| `Szafka_Gosp_01…14_Drzwi`, `Szafka_Gosc_01…14_Drzwi` | dziecko szafki, oś na lewej krawędzi | −105° | `Szafka_…` |

- `Tablica_Wynikow` odłącza się jednym węzłem razem z cyframi i kolizją. Miejsce powrotu: `PUNKT_Tablica_Uchwyt`, czyli (5,50; 3,55; −30,85).
- `Torba_Kapitana`, `Pilka_Meczowa`, `Pacholek_…`, `Skrzynka_Wody_…` i `Kosz_…` mają własną kolizję.
- Siatki `Siatka_Bramka_…` mają kształty `Hit_Srodek`, `Hit_Zplus`, `Hit_Zminus`, a `Siatka_Pilkochwyt_…` kształt `Hit_Srodek` (LOD0 i LOD1). Klip `Uderzenie_…` to ugięcie i powrót do zera. Drugi kanał UV, składowa X, to swoboda wierzchołka: 0 = krawędź przypięta, 1 = środek. Nadaje się do wag Cloth.

## Test ruchu z ponownego importu

Film `Test_ruchu_z_importu.mp4`. Pozycje, klipy, kolidery i materiały pochodzą z wczytanych plików GLB.

- Strzał: piłka 20,6 m/s, wyzwalacz gola zadziałał po 0,41 s, siatka ugięła się o 0,43 m i wróciła do zera. Przypięta krawędź się nie ruszyła. W filmie siatka ma kolor testowy.
- Słupek: piłka 17,2 m/s, po odbiciu 13,2 m/s, zmiana kierunku o 137°. Gola nie zaliczono.
- Trasa: 41,5 m z szatni gospodarzy do środka pola, bez przerwy (w filmie ze ściętymi zakrętami, w tabeli po prostych 41,7 m). Najbliższa przeszkoda 0,44 m od osi, kapsuła potrzebuje 0,35 m.

Ruch piłki liczył skrypt testowy (odbicie sprężyste 0,74). W grze robi to fizyka Unity.

## Światła

- Maszty: 6 reflektorów po 517 cd, oś 41° od pionu, brzeg stożka 88°, czyli nic nie świeci powyżej poziomu. Najciemniejsze miejsce pola ma 0,40 średniej jasności (obliczenie dla samych reflektorów).
- Pod okapem 5 opraw po 9 cd, wewnątrz 8 lamp po 12 cd. To wartości startowe dla URP bez fizycznej ekspozycji.
- Emisja jest w osobnych węzłach `…Klosz…` i `Tablica_Cyfry`, z osobnymi materiałami `BO_Emisja_…`. W mapach koloru nie ma poświaty ani wypalonych cieni.

Kolizje: `COL_BOX_` pudełko, `COL_CONVEX_` bryła wypukła, `COL_SPHERE_` kula, `COL_MESH_Grunt` jedna ciągła płyta. Wyzwalacze `TRG_BOX_Gol_Zachod` i `TRG_BOX_Gol_Wschod` działają dopiero, gdy cała piłka minie linię. Lista punktów ze współrzędnymi jest w `punkty.json`.

Materiały opisuje `Materialy_PBR.md`.
