# Magazyn przeładunkowy: raport po ponownym imporcie GLB

GLB zaimportowałem do pustej sceny w Blenderze 5.3.1 i zmierzyłem siatkę po imporcie. Walidator glTF Khronos: 0 błędów. Współrzędne podaję w układzie Unity (X w prawo od ulicy, Y w górę, Z w głąb).

## Wymiary po imporcie

| Element | Zamówione | Po imporcie |
|---|---|---|
| Cała działka, szerokość × głębokość | 42 × 46 m | 42,000 × 46,000 m |
| Hala po licu ścian | 24 × 20 m | 24,000 × 20,000 m |
| Okap / kalenica nad gruntem | 7 / 8,5 m | 7,000 / 8,500 m |
| Front / tył / lewa / prawa | 14 / 12 / 6 / 12 m | 14,000 / 12,000 / 6,000 / 12,000 m |
| Brama 1 i 2, światło modelu i kolizji | 4,5 × 4,5 m | 4,500 × 4,500 m |
| Oś przejazdu od prawej ściany | 6 m | 6,000 m |
| Wolny pas w hali | 5,5 m | 5,5 m bez przeszkód do wysokości 4,5 m |
| Biuro / antresola | 5 × 4 / 8 × 4 m | 5,0 × 4,0 / 8,0 × 4,0 m, pokład 3,0 m nad posadzką |
| Drzwi zewnętrzne, światło | – | 1,0 × 2,1 m |
| Początek zestawu | środek frontu działki | (0; 0; 0) |
| Punkt frontu budynku | środek frontu, posadzka | (−3,00; 0,10; 14,00) |

Rynny wystają poza ściany: dach ma 24,54 × 20,12 m. Posadzka leży 0,10 m nad gruntem, przy bramach są podjazdy. Krawędź placu schodzi 0,30 m pod grunt, żeby zakryć styk z terenem. Skala wszystkich węzłów wynosi 1.

## Sprawdzenia

- Zamknięte bramy: z wnętrza hali nie uciekł żaden z 60 000 promieni, osobno dla modelu i dla kolizji.
- Tor pojazdu: auto 5,93 m (rozstaw osi 3,665 m) i 6,97 m (4,325 m), oba 2,35 m z lusterkami. Żadne nie zahacza o model ani o kolizje. Najmniejszy zapas to 1,075 m po bokach w świetle bram.
- Druga droga piesza: hala, przejście za regałami, tylne drzwi. Światło 1,40 m.
- Punkt obserwacji widzi obie bramy i pole rozładunku.

## Części ruchome

Każda ma klipy `_Otwieranie` i `_Zamykanie`. Poza spoczynkowa to zamknięcie. Kolider jest dzieckiem ruchomego węzła, więc przesuwa się razem z nim.

| Węzeł | Oś (Unity X; Y; Z) | Ruch otwarcia |
|---|---|---|
| Brama_1_Panel_1…6 | (3,00; 0,10; 14,26) | 6 paneli po torze w górę, potem poziomo w głąb hali |
| Brama_2_Panel_1…6 | (3,00; 0,10; 33,74) | jak wyżej, w stronę frontu |
| BramaPlacu_Wjazd | (−0,05; 0; 0,25) | przesuw X −6,12 m |
| BramaPlacu_Wyjazd | (12,45; 0; 0,25) | przesuw X −5,12 m |
| Furtka_Boczna | (−18,60; 0; 0,10) | obrót Y −95° |
| Drzwi_Sluzbowe | (−8,82; 0,11; 13,96) | obrót Y +108° |
| Drzwi_Boczne | (−15,05; 0,11; 22,02) | obrót Y +108° |
| Drzwi_Tylne | (−13,28; 0,11; 34,05) | obrót Y +108° |
| Drzwi_Biuro | (−9,74; 0,11; 15,28) | obrót Y +100° |
| Drzwi_Skrytka | (−5,63; 0,11; 15,40) | obrót Y +105° |

W pliku Blender: klatka 0 zamknięte, 135 otwarte, 275 ponownie zamknięte. Sceny `DZIEN` i `NOC` mają te same obiekty i różne światło.

## Budowa GLB

- Poziomy szczegółowości: końcówki `_LOD0`, `_LOD1`, `_LOD2`. Trójkąty: 143 648 / 34 788 / 11 054.
- Węzeł `WNETRZE` można wyłączyć z daleka. Razem z nim warto wyłączyć `LAMPY_WNETRZE`, `SWIATLA_WNETRZE` i `DEKALE_WNETRZE`. Posadzka należy do bryły, więc zostaje. Skrzynie są osobno w `SKRZYNIE_GRUPA_A` i `SKRZYNIE_GRUPA_B`.
- Kolizje: 236 prostych brył. `COL_…_BOX` to pudełka, `COL_…_CVX` to bryły wypukłe (dach, szczyty, podjazdy, schody).
- Szyby w kolizjach są osobno, nazwy zawierają `_Szyba`.
- Światła nocne na zewnątrz: `SWIATLA_NOC`. Światło słońca jest tylko w pliku Blender, żeby nie dublować słońca miasta.
- Tekstury: 39 plików 4096 × 4096 i 7 plików 2048 × 2048 (drewno i warianty koloru farby na stali). Wszystkie wygenerowane od razu w 4K. W kolorach nie ma wypalonych cieni.

## Unity

- GLB wymaga pakietu glTFast albo UnityGLTF. Oba odwracają oś X, dlatego przód wychodzi na −Z.
- Import GLB nie tworzy sam grup LOD ani koliderów. Bez tego kroku wszystkie poziomy i siatki kolizyjne widać naraz. Robi to `MagazynSetup.cs`: włóż go do `Assets/Editor`, zaznacz model i wybierz Braxhorn > Magazyn > 1. LOD i kolizje.
- Skrypt kompiluje się z bibliotekami Unity 2021.1. W edytorze Unity ani w URP niczego nie uruchamiałem. Sprawdź tam progi LOD i jasność lamp.
- Same tekstury 4K zajmą około 0,9 GB pamięci karty przy kompresji BC7. Jeśli to za dużo dla jednego budynku, najpierw zmniejsz `AtlasDetale`, `ScianaBiura` i `BlachaRyflowana`.
