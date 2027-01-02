# Koszykówka i streetball przy Arenie A1: raport po ponownym imporcie GLB

Wszystkie moduły GLB wczytałem do pustej sceny w Blenderze 5.3, zmierzyłem siatki i przeliczyłem na osie Unity (X na wschód, Y w górę, Z na północ). Walidator glTF Khronos: 0 błędów i 0 ostrzeżeń w 11 plikach. W edytorze Unity niczego nie uruchamiałem.

## Rozmiar po wczytaniu

- Obrys modelu: X 64.00 m, Y 10.71 m (od -0.30 do 10.41), Z 91.38 m. Mieści się w działce 64 × 92 m.
- Siatki w pamięci: 6.9 MB i 5.8 MB kluczy kształtu (130 117 wierzchołków, wszystkie LOD).
- Tekstury: 35 plików 4096 × 4096. Obliczeniowo po kompresji BC7/BC5 z mipmapami 0.78 GB, przy odczycie mipmap 2048 0.20 GB. To wyliczenie, nie pomiar w Unity. Włącz Mipmap Streaming.
- Pliki GLB razem: 13.2 MB, tekstury PNG 556 MB.

## Trójkąty i materiały na LOD

Wartości: trójkąty na scenie / liczba materiałów.

| Moduł | Zawartość | LOD0 | LOD1 | LOD2 |
|---|---|---|---|---|
| `KOS_01_Nawierzchnie` | boiska, plac, rabaty, dekale | 7 752 / 7 | 2 604 / 7 | 1 824 / 6 |
| `KOS_02_Kosze` | 3 kosze, siatki, obręcze, piłka | 33 750 / 3 | 6 820 / 2 | 2 080 / 2 |
| `KOS_03_Taras` | taras na 40 osób | 6 798 / 3 | 1 410 / 3 | 322 / 3 |
| `KOS_04_Kiosk` | bryła, wnętrze, rekwizyty, rolety, drzwi, przepustka | 17 486 / 5 | 4 034 / 5 | 1 666 / 5 |
| `KOS_05_Stolik_i_Tablice` | zadaszenie, stolik, zegar, tablica wyników, ławki | 5 734 / 4 | 1 290 / 4 | 702 / 4 |
| `KOS_06_Maszty` | 4 maszty, soczewki, światła | 4 816 / 2 | 1 056 / 2 | 576 / 2 |
| `KOS_07_Mala_Architektura` | poidełko, stojaki, donice, ławki, kosze, barierki | 9 832 / 5 | 3 422 / 5 | 1 626 / 5 |
| `KOS_08_Zielen` | 15 drzew, żywopłoty, trawy | 41 892 / 1 | 15 524 / 1 | 3 798 / 1 |
| `KOS_11_Kaluze` | kałuże po deszczu | 1 524 / 1 | 1 524 / 1 | 1 524 / 1 |
| **Razem** | wszystkie moduły | **129 584 / 14** | **37 684 / 13** | **14 118 / 12** |

Suma materiałów to liczba różnych materiałów w całym zestawie. Moduł `KOS_09_Kolizje` ma 97 brył kolizji, `KOS_10_Gniazda` 96 punktów.

## Pomiary

Wysokości kosza liczę od wierzchu boiska, który leży na Y 0,04.

| Sprawdzenie | Wymagane | Po imporcie |
|---|---|---|
| Cały moduł w działce X | −32…32 m | -32.000…32.000 |
| Cały moduł w działce Z | −46…46 m | -45.935…45.449 |
| Wysokość modelu | maszty 10 m + głowice | 10.414 m; najniżej -0.300 m |
| Skala węzłów w plikach GLB | 1 | 742 węzłów, 0 ze skalą inną niż 1 |
| Boisko_5na5: pole gry X × Z | 15 × 28 m | 15.000 × 28.000 m |
| Boisko_5na5: wolny pas wokół pola | min. 3 m | 3.000 / 3.000 / 3.000 / 3.000 m |
| Polboisko_3na3: pole gry X × Z | 15 × 11 m | 15.000 × 11.000 m |
| Polboisko_3na3: wolny pas wokół pola | min. 3 m | 3.000 / 3.000 / 3.000 / 3.000 m |
| Odstęp między polami | min. 5 m | 22.000 m |
| Kosz 1: górna krawędź obręczy nad boiskiem | 3,05 m | 3.0496 m |
| Kosz 1: średnica wewnętrzna obręczy | 0,450–0,459 m | 0.4570 m |
| Kosz 1: środek obręczy od linii końcowej | 1,575 m | 1.5750 m |
| Kosz 1: tablica, dolna krawędź, odsunięcie lica | 1,80 × 1,05; 2,90; 1,20 m | 1.800 × 1.050; 2.900; 1.194 m |
| Kosz 1: lico osłony słupa za linią końcową | min. 3 m | 3.010 m |
| Kosz 2: górna krawędź obręczy nad boiskiem | 3,05 m | 3.0496 m |
| Kosz 2: średnica wewnętrzna obręczy | 0,450–0,459 m | 0.4570 m |
| Kosz 2: środek obręczy od linii końcowej | 1,575 m | 1.5750 m |
| Kosz 2: tablica, dolna krawędź, odsunięcie lica | 1,80 × 1,05; 2,90; 1,20 m | 1.800 × 1.050; 2.900; 1.194 m |
| Kosz 2: lico osłony słupa za linią końcową | min. 3 m | 3.010 m |
| Kosz 3: górna krawędź obręczy nad boiskiem | 3,05 m | 3.0496 m |
| Kosz 3: średnica wewnętrzna obręczy | 0,450–0,459 m | 0.4570 m |
| Kosz 3: środek obręczy od linii końcowej | 1,575 m | 1.5750 m |
| Kosz 3: tablica, dolna krawędź, odsunięcie lica | 1,80 × 1,05; 2,90; 1,20 m | 1.800 × 1.050; 2.900; 1.194 m |
| Kosz 3: lico osłony słupa za linią końcową | min. 3 m | 3.010 m |
| Przeszkody niższe niż 2,5 m w polach i pasach 3 m | brak | brak |
| Kiosk po licu ścian | 5 × 4 m | 4.994 × 4.007 m |
| Taras: długość × głębokość, górny stopień | niski, 40 osób | 12.20 × 2.42 m, siedzisko 0.90 m, miejsc 40 |
| Maszt 1: wysokość, odległość od pola | 4 szt., min. 3 m | 10.37 m, 5.90 m |
| Maszt 2: wysokość, odległość od pola | 4 szt., min. 3 m | 10.37 m, 5.90 m |
| Maszt 3: wysokość, odległość od pola | 4 szt., min. 3 m | 10.37 m, 4.65 m |
| Maszt 4: wysokość, odległość od pola | 4 szt., min. 3 m | 10.37 m, 4.65 m |
| Wejscie_Ulica: pozycja, wysokość, szerokość | poziom terenu | (-32.00; 0.000; 3.50), nawierzchnia Y 0.000, szer. 6.00 m |
| Wejscie_Arena: pozycja, wysokość, szerokość | poziom terenu | (32.00; 0.000; 3.50), nawierzchnia Y 0.000, szer. 6.00 m |
| Ciągłość kolizji podłoża | 0 dziur | 0 dziur na 35592 próbek, odchyłka od wierzchu maks. 0.0 mm |
| Kosz 1: kolizja obręczy | pusty środek, 16 segmentów | 16 kapsuł, światło Ø 0.448 m, promienie w środku bez trafienia: 24/24 |
| Kosz 2: kolizja obręczy | pusty środek, 16 segmentów | 16 kapsuł, światło Ø 0.448 m, promienie w środku bez trafienia: 24/24 |
| Kosz 3: kolizja obręczy | pusty środek, 16 segmentów | 16 kapsuł, światło Ø 0.448 m, promienie w środku bez trafienia: 24/24 |
| Przejście ulica – arena po meczu (postać Ø 0,7 m) | zawsze drożne | drożne |
| Wolna szerokość przejścia za słupkami | 6 m | 6.00 m |
| Gniazda osiągalne pieszo od wejścia | wszystkie | wszystkie |
| Dojście za stolik sędziów | wolne | wolne |
| Widok na elewację areny z chodnika (oko 1,7 m; pas Z ±30 m, Y 2,5–12 m) | zachowany | 96% promieni bez przeszkód |

Wynik: 42 z 42 sprawdzeń zgodnych. Widok na arenę liczyłem do wschodniej granicy działki, bo nie miałem modelu areny.

## Test rzutu

Symulacja 2000 kroków na sekundę, piłka 0,62 kg o średnicy 24,3 cm. Siatka to sznurki z masą, napięciem i tłumieniem. Klipy w GLB pochodzą z tej symulacji.

| Próba | Przebieg | Wynik |
|---|---|---|
| Czysty rzut z linii rzutów wolnych | próg górny 1,005 s (4,1 m/s w dół), próg dolny 1,054 s, podłoże 1,55 s | trafienie, bez kontaktu z obręczą |
| Od deski z boku | deska 0,885 s (3,3 m/s), próg górny 0,994 s, próg dolny 1,045 s | trafienie od deski |
| Rzut w obręcz | obręcz 0,90 s, podłoże 1,80 s | brak trafienia |
| Piłka od dołu | wejście od dołu 0,189 s, opadnięcie przez obręcz | nie zalicza |

Węzły siatki wychylają się do 17 cm przy czystym rzucie i do 21 cm przy rzucie od deski. Po 0,7 s siatka wraca do spoczynku.

## Migotanie powierzchni

- Linie boisk są wycięte w siatce nawierzchni i nie leżą na niej. Regiony nie nakładają się.
- Dekale leżą 3–9 mm, kałuże 13 mm, a cyfry i szyld 4 mm nad podłożem. Przy głębi 32-bit z odwróconym Z krok głębi w odległości 300 m jest mniejszy niż 0,1 mm.
- Skan trójkątów leżących w jednej płaszczyźnie (do 1 mm): w LOD2 brak, w LOD0 i LOD1 zostały tylko złącza schowane w środku profili, każde poniżej 5 cm².

## Czego nie sprawdziłem

- Importu i wyglądu w Unity, progów LOD w ruchu, jasności lamp w URP i wydajności.
- Spasowania z ulicą, areną i istniejącym gruntem. Tło na renderach to neutralne bryły zastępcze.
- Skrypty C# kompilują się z bibliotekami Unity 2021.1, nie były uruchamiane w edytorze.
