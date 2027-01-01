# Dom jednorodzinny: raport z gotowego GLB

Wymiary odczytałem wprost z pliku GLB i przeliczyłem na układ Unity: X w prawo od ulicy, Y w górę, Z w głąb działki. Odczyt odtwarza zasadę glTFast (odwrócona oś X). Walidator glTF Khronos: 0 błędów. Ostrzeżenia dotyczą tylko tangensów, które glTFast liczy sam.

## Wymiary

| Element | W pliku |
|---|---|
| Działka | 30,00 × 30,00 m |
| Dom po licu ścian (z garażem) | 22,70 × 14,00 m |
| Dachy z okapami | 25,18 × 15,95 m |
| Kalenica głównego dachu nad gruntem | 10,02 m |
| Front domu od krawędzi działki | 12,50 m |
| Posadzka parteru / piętra nad gruntem | 0,30 / 3,70 m |
| Wysokość pomieszczeń, parter / piętro | 2,90 / 2,70 m |
| Brama garażowa | 4,95 × 2,39 m |
| Drzwi wejściowe, skrzydło | 0,95 × 2,33 m |
| Brama wjazdowa, skrzydło | 5,75 m, po otwarciu wjazd ok. 3,6 m |
| Skala węzłów | 1 we wszystkich |

## Sprawdzenia

- Gotowy GLB wczytany od nowa do Blendera i wyrenderowany z tych samych kamer co wzorzec: bryła, dachy, okna, kostka, ogrodzenie i meble zgadzają się. Trawa, tuje i krzewy są uproszczone do gry, więc z bliska różnią się od zdjęcia.
- Trasa pieszo ulica – furtka – hol – salon (29,2 m) i hol – schody – sypialnia (23,2 m), postać Ø 0,60 × 1,80 m, otwarte drzwi: bez zderzeń z nieruchomymi kolizjami. Najmniejszy odstęp od osi: 0,40 i 0,33 m.
- Schody mają w kolizji gładką rampę, nie stopnie.
- W edytorze Unity niczego nie uruchamiałem. Sprawdź tam progi LOD, jasność lamp i kolejność rysowania szyb z firanami.

## Części ruchome

Każda ma klip `Otworz_…` i `Zamknij_…`. Kolider jest dzieckiem ruchomego węzła. Poza spoczynkowa to zamknięcie.

| Węzeł | Oś (Unity X; Y; Z) | Ruch otwarcia |
|---|---|---|
| Drzwi_Wejsciowe | (−3,93; 0,30; 18,25) | obrót Y o 95° do środka |
| Drzwi_Garaz_Hol | (−4,60; 0,30; 19,11) | obrót Y o 95° do garażu |
| Drzwi_Gabinet | (0,01; 0,30; 21,56) | obrót Y o 95° do gabinetu |
| Drzwi_WC | (−1,74; 0,30; 22,56) | obrót Y o 95° do holu |
| Drzwi_Loft_L | (−0,50; 0,30; 19,41) | przesuw Z +0,76 m |
| Drzwi_Pokoj_Dziecka | (−0,21; 3,70; 19,76) | obrót Y o 90° do pokoju |
| Drzwi_Pokoj_Nastolatka | (2,02; 3,70; 19,76) | obrót Y o 92° do pokoju |
| Drzwi_Lazienka | (−0,58; 3,70; 21,16) | obrót Y o 92° do łazienki |
| Drzwi_Sypialnia | (3,62; 3,70; 21,16) | obrót Y o 92° do sypialni |
| Drzwi_Garderoba | (3,06; 3,70; 21,46) | obrót Y o 95° do garderoby |
| Drzwi_Pralnia_Ogrod | (−11,20; 0,28; 26,36) | obrót Y o 95° na zewnątrz |
| Brama_Wjazdowa | (−8,32; 0,00; 0,13) | przesuw X −3,60 m |
| Furtka | (−3,32; 0,00; 0,00) | obrót Y o 95° do środka |
| Brama_Garazowa | 4 segmenty | w górę i pod sufit, klip 4 s |

`Drzwi_Loft_P` stoją na stałe, lewe skrzydło chowa się za nie. Duże przeszklenia tarasowe są nieruchome.

## Budowa GLB

- Węzły: `BRYLA`, `DACH`, `STOLARKA`, `SZKLO`, `PLAC`, `OGROD`, `OGRODZENIE`, `LAMPY`, `WNETRZE` (każde pomieszczenie osobno), `RUCHOME`, `KOLIZJE`, `KOLIZJE_SZKLO`, `PUNKTY`.
- Trójkąty LOD0 / LOD1 / LOD2, wszystko razem z wnętrzem i ogrodem: 1 020 931 / 356 605 / 124 793. Pokoje i kępki trawy mają własne LOD-y i znikają osobno.
- Kolizje: 339 brył nieruchomych. `COL_BOX_…` to pudełka z początkiem w środku bryły, `COL_CONVEX_…` to dachy i rampy schodów.
- Światła: 19 punktowych, po jednym na pomieszczenie i strefę. Nazwy `…_Swiatlo`, 5–26 kandeli. Jasność dobierz w Unity.
- Materiały: 167, tekstury: 212. Tynk, dachówka, kostka, podłogi, drewno, kamień, tkaniny i większe meble mają kolor i normalne 4096 × 4096, mapy połysku 2048. Średnie rekwizyty 2048, drobiazgi 1024.
- Pamięć karty przy kompresji BC7: ok. 1,5 GB, gdy całość jest w pamięci. Jeśli to za dużo, najpierw ogranicz tekstury w `WNETRZE` albo ładuj wnętrze dopiero przy wejściu.
- Punkty pomocnicze: `PUNKT_Front_Budynku`, `PUNKT_Wejscie`, `PUNKT_Hol`, `PUNKT_Auto_Garaz`, `PUNKT_Wolne_Miejsce_Garaz`, `PUNKT_Podjazd`, `PUNKT_Taras`, `PUNKT_Salon`, `PUNKT_Kuchnia`, `PUNKT_Sypialnia`, `PUNKT_Ogrod_Tyl`.

To wersja na PC. Na telefon jest za ciężka i wymaga osobnej, lżejszej paczki.
