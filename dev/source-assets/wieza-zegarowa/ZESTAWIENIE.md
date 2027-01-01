# WIEŻA ZEGAROWA: zestawienie

## Wymiary

| Wymiar | Wartość |
|---|---|
| Wysokość z iglicą | 42,8 m |
| Podstawa ze schodami | 11,7 × 11,7 m |
| Trzon | 6,6 × 6,6 m |
| Tarcze zegara | 4 sztuki, średnica 4,9 m, środek na wysokości 22,3 m |
| Dzwon | średnica 3,0 m, wylot na wysokości 27,3 m |
| Drzwi | 2,1 × 2,4 m, tylko od frontu |

- 1 jednostka = 1 m, skala 1, 1, 1. Punkt początkowy (0, 0, 0): środek spodu schodów.
- Przód: oś -Y w Blenderze (drzwi i napis MIASTO MISTRZÓW).
- Wnętrza nie ma. Drzwi są zamknięte i nie otwierają się.

## Ruchome części

| Oś | Ruch |
|---|---|
| OS_Godzinowa_Przod, _Prawo, _Tyl, _Lewo | 30° na godzinę |
| OS_Minutowa_Przod, _Prawo, _Tyl, _Lewo | 360° na godzinę |
| OS_Dzwon | kołysanie do 24° w obie strony, pełne wahnięcie 3,4 s |
| OS_Serce (pod OS_Dzwon) | dotyka ścianki dokładnie w chwili uderzenia |

- Kołyszący się dzwon zachowuje co najmniej 0,88 m odstępu od wieży.
- Animacja `Bicie_3`: trzy uderzenia, 30 kl./s. To próbka, w grze steruje skrypt.

## Trójkąty

| Element | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Korpus | 4 164 | 1 512 | 944 |
| Elewacje (okna, portal, tarcze) | 14 160 | 5 412 | 2 448 |
| Dach | 3 474 | 1 798 | 580 |
| Dzwon z jarzmem | 11 432 | 4 216 | 398 |
| Serce dzwonu | 440 | 220 | 132 |
| Litery | 11 494 | 5 411 | 2 223 |
| Wskazówki godzinowe (4) | 456 | 288 | 216 |
| Wskazówki minutowe (4) | 680 | 400 | 280 |
| **Razem** | **46 300** | **19 257** | **7 221** |

- Zgodność obrysu z LOD0: LOD1 99,7%, LOD2 99,1%.
- Kolizje: 23 brył wypukłych, 370 trójkątów. KOL_Drzwi_interakcja to strefa przed drzwiami, nie ściana.

## Materiały

| Materiał | Zastosowanie | Mapy |
|---|---|---|
| Wapien | mury z bloków 90 × 45 cm | 4096 px, powtarzalny |
| Miedz | dach, zielona patyna | 2048 px, powtarzalny |
| Granit | schody, cokół | 2048 px, powtarzalny |
| Okna | szyby, z mapą świecenia | 2048 px |
| Tarcza | tarcze zegara, z mapą świecenia | 2048 px |
| StareZloto, Braz | żebra, promienie, drzwi, wskazówki, dzwon | 1024 px, powtarzalne |
| Stal | belki, serce dzwonu | 512 px, powtarzalny |
| Swiatlo | latarnia, kinkiety, naświetle nad drzwiami | sam kolor świecenia |

- Mapy: BaseColor (sRGB), Normal (OpenGL, Y+), ORM (R = AO, G = chropowatość, B = metaliczność), Emission (Okna i Tarcza).
- UVMap: tekstury. UV2_Swiatlo: oświetlenie, bez nakładania.

## Uruchomienie w grze

1. Modele WIEZA_LOD0, LOD1, LOD2 i KOLIZJE umieść pod jednym pustym obiektem.
2. Dodaj skrypt `skrypt/WiezaZegarowa.cs`, przypisz AudioSource i `dzwiek/dzwon_wiezy.wav`.
3. Co klatkę podawaj czas gry: `UstawCzasGry(13.5f)` oznacza 13:30. Wskazówki, bicie godzin i światła działają z tego jednego wywołania.
4. Po wczytaniu gry, śnie lub szybkiej podróży wywołaj `UstawCzasBezDzwonienia(godzina)`.
5. `Bij(3)` uderza w dzwon dowolną liczbę razy, na przykład na początek walki.

- Pierwsze uderzenie pada 2,55 s po pełnej godzinie, bo dzwon musi się rozkołysać. Kolejne co 1,7 s, dwanaście uderzeń kończy się po 21 s.
- Jeśli godzina gry trwa krócej niż 25 s, wyłącz `liczUderzenia`. Wtedy dzwon bije raz na godzinę.
- Światła rozjaśniają się od 19:00 do 20:00 i gasną od 6:00 do 7:00. Godziny i jasność ustawisz w skrypcie.
- Skrypt zmienia jasność materiałów, nie dodaje lamp. Reflektory podświetlające mury z podglądu nocnego trzeba postawić w scenie.
- Żeby dzwon było słychać w całym mieście, ustaw w AudioSource: Spatial Blend 1, Min Distance około 60 m, Max Distance około 1500 m.
- Jeśli wskazówki chodzą w złą stronę, zmień `znakObrotu` z -1 na 1.

Skrypt skompilowano i sprawdzono poza Unity dla wszystkich 24 godzin, przy 60 i 24 kl./s. W samym Unity nie był uruchamiany.

Dźwięk dzwonu jest zsyntetyzowany (13 s, mono, 48 kHz), bez cudzych nagrań. Font Anton na licencji OFL.
