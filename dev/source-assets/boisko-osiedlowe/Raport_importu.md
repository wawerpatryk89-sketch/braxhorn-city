# Osiedlowe boisko z szatniami: raport z pierwszego odbioru

Etap 1: bryła, funkcjonalny rozkład, wymiary. Dziewięć plików GLB odczytałem ponownie i zmierzyłem siatkę. Współrzędne podaję w układzie Unity: X w prawo, Y w górę, +Z do ulicy. Odczyt odtwarza zasadę glTFast (odwrócona oś X). Walidator glTF Khronos: 0 błędów, 0 ostrzeżeń w każdym pliku. W edytorze Unity niczego nie uruchamiałem.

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
| Bramka zachodnia, światło | 5 × 2 m | 5,002 × 2,001 m |
| Wyzwalacz gola, bramka zachodnia | od 32,22 m (cała piłka za linią) | X ±32,220…33,20, szer. 5,00, wys. 1,94 m |
| Bramka wschodnia, światło | 5 × 2 m | 5,002 × 2,001 m |
| Wyzwalacz gola, bramka wschodnia | od 32,22 m (cała piłka za linią) | X ±32,220…33,20, szer. 5,00, wys. 1,94 m |
| Pawilon po licu ścian | 22 × 9 m | 22,000 × 9,000 m |
| Dach pawilonu z okapem | – | 22,60 × 10,90 m, wierzch 3,41 m |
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
| Maszty oświetleniowe | 6 słupów, światło w dół | 6 słupów, wys. 12,00 m; oś 42° od pionu, brzeg stożka 88° (poziom = 90°) |
| Piłkochwyty | za bramkami | 48,4 m × 6,0 m |
| Ogrodzenie | – | wys. 2,05 m |
| Punkty zawodników | 7 na zespół | 7 + 7 |
| Szafki zawodników | – | 28 z otwieranymi drzwiami |
| Trasa z szatni do środka pola, kapsuła Ø 0,70 × 1,80 m | bez przerwy | 41,7 m, najmniejszy odstęp od osi 0,469 m (otwarte drzwi szatni) |
| Próg na trasie | założone ≤ 0,02 m | 0,015 m przy drzwiach holu |
| Kolizja gruntu | jedna ciągła bryła | jeden wielokąt, 0 otworów, 5076,8 m² |
| Ruch skrzydeł: drzwi, furtki, brama | bez kolizji, w granicy działki | najmniejszy luz 4 mm, zapas do granicy 0,97 m |
| Drzwi 28 szafek | bez kolizji | najmniejszy luz 0,11 m |
| Siatka_Bramka_Wschod: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,45 m, kształtów: 3 |
| Siatka_Bramka_Zachod: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,45 m, kształtów: 3 |
| Siatka_Pilkochwyt_Wschod: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,54 m, kształtów: 1 |
| Siatka_Pilkochwyt_Zachod: krawędź przypięta | 0 mm | 0,000 mm, ugięcie do 0,54 m, kształtów: 1 |
| Klipy ruchu w GLB | otwarcie i zamknięcie każdej części | 82 klipów, każdy zawiera ruch |
| Nakładające się powierzchnie w tej samej płaszczyźnie | 0 | 0 par |
| Skala węzłów | 1 | 1 we wszystkich węzłach |
| Trójkąty zdegenerowane | 0 | 0 |

Wartości „założone” są moje, w zleceniu ich nie było. Światło drzwi i furtek jest liczone po otwarciu, razem z grubością skrzydła.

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
| Murawa, kostka, kraty odwodnienia | 0,000 (kraty −0,003) | 0,2071 |
| Progi i posadzka pawilonu | +0,015 | 0,2221 |

## Obrys wycięcia gruntu

Jeden wielokąt bez otworów, 5076,8 m² z 7392 m². Węzeł `OBRYS_Wyciecie_Gruntu` w `Boisko_09_Punkty.glb`, te same punkty w `punkty.json`. Kolejno (X; Z) lokalnie:

(11,0; −40,0) (−12,5; −40,0) (−12,5; −41,5) (−15,5; −41,5) (−15,5; −31,0) (−17,0; −31,0) (−17,0; −22,0) (−38,3; −22,0) (−38,3; 32,0) (−17,0; 32,0) (−17,0; 36,5) (−16,0; 36,5) (−16,0; 41,5) (−12,0; 41,5) (−12,0; 36,5) (9,0; 36,5) (9,0; 32,0) (35,3; 32,0) (35,3; 41,5) (40,5; 41,5) (40,5; −23,5) (17,0; −23,5) (17,0; −39,5) (11,0; −39,5)

Poza obrysem grunt, trawnik, chodnik i jezdnia zostają miejskie. Słupki ogrodzenia i cztery z sześciu masztów stoją w gruncie miasta. Nawierzchnia kończy się 0,5 m przed granicą działki od ulicy i od parku: ten pas dokłada integrator razem z podłączeniem.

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
| `Drzwi_Szatnia_Gosp` | (−5,055; 0,025; −32,606) | +95° | `Drzwi_Szatnia_Gosp` |
| `Drzwi_Szatnia_Gosc` | (−2,545; 0,025; −35,594) | +95° | `Drzwi_Szatnia_Gosc` |
| `Drzwi_Kabina_Dostepna` | (7,606; 0,120; −33,045) | −95° | `Drzwi_Kabina_Dostepna` |
| `Drzwi_Kabina` | (9,606; 0,120; −33,045) | −95° | `Drzwi_Kabina` |
| `Furtka_Ulica` | (−14,600; 0,000; 41,000) | +95° | `Furtka_Ulica` |
| `Furtka_Park` | (−14,600; 0,000; −41,000) | −95° | `Furtka_Park` |
| `Brama_Serwisowa_L` | (36,150; 0,000; 41,000) | +92° | `Brama_Serwisowa` |
| `Brama_Serwisowa_P` | (40,250; 0,000; 41,000) | −92° | `Brama_Serwisowa` |
| `Szafka_Gosp_01…14_Drzwi`, `Szafka_Gosc_01…14_Drzwi` | dziecko szafki, oś na lewej krawędzi | −105° | `Szafka_…` |

- `Tablica_Wynikow` odłącza się jednym węzłem razem z cyframi i kolizją. Miejsce powrotu: `PUNKT_Tablica_Uchwyt`, czyli (5,50; 3,55; −30,85).
- `Torba_Kapitana` i `Pilka_Meczowa` mają własną kolizję.
- Siatki `Siatka_Bramka_Zachod` i `Siatka_Bramka_Wschod` mają kształty `Hit_Srodek`, `Hit_Zplus`, `Hit_Zminus`, a `Siatka_Pilkochwyt_…` kształt `Hit_Srodek`. Klip `Uderzenie_…` to ugięcie i powrót do zera. Drugi kanał UV, składowa X, to swoboda wierzchołka: 0 = krawędź przypięta, 1 = środek. Nadaje się do wag Cloth.

## Test ruchu z ponownego importu

Film `Test_ruchu_z_importu.mp4`. Pozycje, klipy i kolidery pochodzą z wczytanych plików GLB.

- Strzał: piłka 20,6 m/s, wyzwalacz gola zadziałał po 0,41 s, siatka ugięła się o 0,43 m i wróciła do zera. Przypięta krawędź się nie ruszyła.
- Słupek: piłka 17,2 m/s, po odbiciu 13,2 m/s, zmiana kierunku o 137°. Gola nie zaliczono.
- Trasa: 41,5 m z szatni gospodarzy do środka pola, bez przerwy (w filmie ze ściętymi zakrętami, w tabeli po prostych 41,7 m). Najbliższa przeszkoda 0,44 m od osi, kapsuła potrzebuje 0,35 m.

Ruch piłki liczył skrypt testowy (odbicie sprężyste 0,74). W grze robi to fizyka Unity.

## Budowa

| Plik | Zawartość | Rozmiar X × Y × Z, m | Trójkąty | Materiały | Kolizje i wyzwalacze |
|---|---|---|---|---|---|
| `Boisko_01_Nawierzchnia.glb` | murawa, linie, kostka, odwodnienie, ciągła kolizja gruntu | 78,80 × 0,30 × 83,00 | 7 036 | 8 | 1 |
| `Boisko_02_Pawilon_Bryla.glb` | ściany, dach, szyby, drzwi zewnętrzne, oprawy pod okapem | 22,60 × 5,27 × 10,90 | 6 328 | 12 | 20 |
| `Boisko_03_Pawilon_Wnetrze.glb` | ściany działowe, szafki, ławki, natryski, WC, apteczka, magazynek | 21,30 × 2,94 × 8,30 | 7 640 | 12 | 38 |
| `Boisko_04_Ogrodzenie_Bramy.glb` | ogrodzenie, 2 furtki, brama serwisowa, szyld | 82,06 × 2,53 × 82,12 | 3 350 | 4 | 11 |
| `Boisko_05_Bramki_Siatki.glb` | bramki, siatki, piłkochwyty, wyzwalacze goli | 71,37 × 6,60 × 48,67 | 10 252 | 5 | 38 |
| `Boisko_06_Trybuna_Lawki.glb` | trybuna, wiaty z ławkami, stolik sędziego, barierka | 66,24 × 2,67 × 55,47 | 7 436 | 9 | 33 |
| `Boisko_07_Oswietlenie.glb` | 6 masztów, klosze (emisja) i światła osobno | 50,30 × 12,50 × 60,50 | 996 | 4 | 12 |
| `Boisko_08_Rekwizyty.glb` | tablica wyników, piłka, torba kapitana, chorągiewki | 64,06 × 5,25 × 60,85 | 2 396 | 5 | 3 |
| `Boisko_09_Punkty.glb` | punkty i obrys wycięcia gruntu | 78,80 × 0,00 × 83,00 | 0 | 0 | 1 |

Razem 45 434 trójkątów i 29 różnych materiałów. To siatka etapu 1, czyli przyszły LOD0 przed fazami i detalem. LOD1 i LOD2 jeszcze nie ma.

- Kolizje: `COL_BOX_` pudełko, `COL_CONVEX_` bryła wypukła, `COL_SPHERE_` kula, `COL_MESH_Grunt` jedna ciągła płyta. Wyzwalacze: `TRG_BOX_Gol_Zachod`, `TRG_BOX_Gol_Wschod`, aktywne dopiero, gdy cała piłka minie linię.
- Wnętrze wyłącza się węzłami `PAWILON_WNETRZE`, `RUCHOME_Wnetrze`, `SWIATLA_Wnetrze`, małe rekwizyty węzłem `REKWIZYTY`.
- Światła: 6 reflektorów na masztach po 414 cd, 5 opraw pod okapem po 9 cd, 8 lamp wewnątrz po 7 cd. Wartości startowe dla URP bez fizycznej ekspozycji. Emisja jest w osobnych węzłach `…Klosz…` i `Tablica_Cyfry`.
- Punkty: `PUNKT_Gosp_01…07`, `PUNKT_Gosc_01…07`, `PUNKT_Sedzia`, `PUNKT_Lawka_Gosp/Gosc_01…07`, `PUNKT_Trener_…`, `PUNKT_Zmiana_…`, `PUNKT_Widz_01…60`, `PUNKT_Wozek_1…2`, `PUNKT_Torba_Kapitana`, `PUNKT_Spozniony_Zawodnik`, `PUNKT_Trasa_01…07`, `PUNKT_Wejscie_…`, `PUNKT_Wjazd_Serwis`. Pełna lista ze współrzędnymi w `punkty.json`.

## Tekstury w tym etapie

Tylko dwie, obie policzone od razu w 4096 × 4096, bez powiększania, własne (kod w `zrodla/textures.py`), bez obcych licencji:

| Plik | Kanały | Skala |
|---|---|---|
| `BO_Siatka_BaseColorAlpha_4K.png` | RGB kolor sRGB, A krycie (liniowe) | kafel 0,96 m, oczko 12 cm |
| `BO_Panel_BaseColorAlpha_4K.png` | RGB kolor sRGB, A krycie (liniowe) | kafel 1,00 m, oczko 5 × 20 cm |

Pozostałe materiały to jednolite kolory bryły. Pierwszy kanał UV jest w metrach (1 jednostka = 1 m), więc docelowe wzory zachowają skalę świata. W siatkach i panelach UV odpowiada kaflowi tekstury.

Przeliczenie na Unity URP: gładkość = 1 − chropowatość.

## Czego jeszcze nie ma (etap 2)

- materiały PBR 4K, atlasy detali, maska zwilżenia, próby z 0,5 / 2 / 30 m;
- ślady po korkach, wydeptane pola bramkowe, granulat przy odpływie, mokre ślady pod ławką;
- fazy na krawędziach i drobny detal, LOD1 i LOD2;
- na renderach po deszczu mokra nawierzchnia jest tylko w podglądzie, nie w GLB.
