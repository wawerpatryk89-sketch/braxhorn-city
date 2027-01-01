# Leśny hangar: raport po ponownym imporcie GLB

GLB zaimportowałem do pustej sceny w Blenderze 5.3 i zmierzyłem siatkę. Osobno odczytałem sam plik i przeliczyłem go na układ Unity (X w prawo od ulicy, Y w górę, Z w głąb). Walidator glTF Khronos: 0 błędów.

## Wymiary po imporcie

| Element | Zamówione | Po imporcie |
|---|---|---|
| Cała działka, szerokość × głębokość | 32 × 36 m | 32,000 × 36,000 m |
| Hala po licu ścian | 18 × 14 m | 18,000 × 14,000 m |
| Wysokość przy ścianie / w kalenicy, od posadzki | 5 / 6,8 m | 5,000 / 6,799 m |
| Front / tył / lewa / prawa | 14 / 8 / 5 / 9 m | 14,000 / 8,000 / 5,000 / 9,000 m |
| Cokół poniżej posadzki | 0,4 m | 0,400 m |
| Brama hali, światło modelu i kolizji | 6 × 4,2 m | 6,0 × 4,2 m |
| Składzik w świetle | 4 × 3 m | 4,0 × 3,0 m |
| Wolne pole | 8 × 10 m | 8,0 × 10,0 m, wolne do wysokości 4,2 m |
| Drzwi boczne i tylne, światło | – | 1,0 × 2,1 m |
| Brama wjazdowa / furtka od ulicy / furtka do lasu | – | 6,0 / 1,1 / 1,2 m |
| Początek zestawu | środek frontu działki | (0; 0; 0) |
| Punkt frontu budynku | środek frontu, posadzka | (−2,00; 0,15; 14,00) |

Dach z okapami i rynnami ma 18,66 × 15,56 m. Posadzka leży 0,15 m nad gruntem, przy bramie jest najazd. Krawędź placu schodzi 0,30 m pod grunt. Skala wszystkich węzłów wynosi 1.

## Sprawdzenia

- Otwarte bramy, drzwi i furtki: światło wolne w modelu hali i w kolizjach. Zamknięte blokują przejście.
- Wyjazd: pas 2,6 × 3,5 m z wolnego pola do ulicy bez przeszkód.
- Przejście piesze z tyłu (furtka do lasu – tylne drzwi), 1,0 m: wolne.
- Szczelność przy zamkniętych bramach: z wnętrza nie uciekł żaden ze 175 000 promieni, osobno dla LOD0, LOD1 i LOD2.

## Części ruchome

Każda ma klip `Otworz_…` i `Zamknij_…`. Kolider jest dzieckiem ruchomego węzła, więc przesuwa się razem z nim.

| Węzeł | Oś (Unity X; Y; Z) | Ruch otwarcia | Klip |
|---|---|---|---|
| Brama_Hali_L | (−0,85; 0,15; 13,90) | przesuw X −3,05 m | `Brama_Hali` |
| Brama_Hali_P | (2,25; 0,15; 13,90) | przesuw X +3,05 m | `Brama_Hali` |
| Drzwi_Boczne | (7,07; 0,15; 26,65) | obrót Y −100° | `Drzwi_Boczne` |
| Drzwi_Tylne | (−7,80; 0,15; 28,07) | obrót Y −100° | `Drzwi_Tylne` |
| Drzwi_Skladzik | (−3,35; 0,15; 24,64) | obrót Y +100° | `Drzwi_Skladzik` |
| Brama_Wjazd_L | (−2,38; 0; 0,22) | obrót Y −90° | `Brama_Wjazd` |
| Brama_Wjazd_P | (3,78; 0; 0,22) | obrót Y +90° | `Brama_Wjazd` |
| Furtka_Przod | (6,17; 0; 0,18) | obrót Y +95° | `Furtka_Przod` |
| Furtka_Las | (−6,17; 0; 35,82) | obrót Y +95° | `Furtka_Las` |
| Szafa_Drzwi_L / _P | (−5,40 / −4,40; 0,22; 27,10) | obrót Y +105° / −105° | `Szafa` |
| Skrzynia_Wieko | (−3,07; 0,61; 27,60) | obrót X +95° | `Skrzynia` |
| Wrak_Drzwi_L | na korpusie wraku | obrót o 48°, spoczynek lekko uchylony | `Wrak_Drzwi` |
| Wrak_Klapa | na korpusie wraku | obrót o 78° | `Wrak_Klapa` |

Szafę, skrzynię, beczki i cały wrak można przestawiać jednym węzłem: `Szafa`, `Skrzynia`, `Beczka_1…6`, `WRAK`. W pliku Blender: klatka 1 zamknięte, 61 otwarte, 181 ponownie zamknięte.

## Budowa GLB

- Węzły: `BRYLA`, `COKOL`, `WNETRZE`, `SZKLO`, `LAMPY`, `RUCHOME`, `PLAC`, `OGRODZENIE`, `KLIMAT`. Każdy można odłączyć osobno. Ściany i dach są pełne z obu stron, więc po wyłączeniu `WNETRZE` nie ma prześwitów.
- `KLIMAT` to wrak, zarośla, kałuże, złom, warsztat, plandeki, mech i zacieki. Lampa nad warsztatem jest osobno w `LAMPY/Lampa_Warsztat`.
- Trójkąty LOD0 / LOD1 / LOD2: 104 726 / 45 212 / 14 666.
- Kolizje: 103 proste bryły. `COL_BOX_…` to pudełka z początkiem w środku bryły, `COL_CONVEX_…` to bryły wypukłe (dach, szczyty, najazd). Szyby są osobno w `KOLIZJE_SZKLO`.
- Światła: 6 lamp, dwie pod okapem. Słońce i księżyc są tylko w pliku Blender.
- Tekstury: 28 plików 4096 × 4096 i 1 plik 2048 × 2048 (siatka ogrodzenia). Wszystkie wygenerowane od razu w tej rozdzielczości. W kolorach nie ma wypalonych cieni ruchomych części.
- Punkty pomocnicze: `PUNKT_PolePojazdu_8x10`, `PUNKT_Podest_Srodek`, `PUNKT_Podejscie_Tyl`.

## Unity

- GLB wymaga pakietu glTFast albo UnityGLTF. Oba odwracają oś X, dlatego przód wychodzi na −Z.
- W edytorze Unity ani w URP niczego nie uruchamiałem. Sprawdź tam progi LOD, jasność lamp i kolejność rysowania dekali z przezroczystością.
- Lampy mają w GLB 30 (okap), 26 (hala), 12 (warsztat) i 7 (składzik) kandeli. Wartości dobrane pod URP bez fizycznej ekspozycji.
- Same tekstury zajmą około 0,6 GB pamięci karty przy kompresji BC7. Jeśli to za dużo, najpierw zmniejsz `LH_Klimat…`, `LH_Wrak…` i `LH_Dekale…`.
