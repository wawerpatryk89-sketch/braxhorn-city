# Kontrola źródeł VYRE na PC

W Blenderze 4.3.2 na Linuksie odtworzono pliki z części. Dla każdej z sześciu scen skrypt sprawdził rozmiar i SHA-256, otworzył plik i porównał dane z odpowiednim JSON. Kontrola obejmuje typy i wartości sterowania w klatce 1, hierarchię siatek, ścieżki z osadzonym dźwiękiem, kamery oraz poprawność sterowników Blendera.

| Scena | Wejścia | Ścieżki dźwiękowe | Sterowniki | Wynik |
| --- | ---: | ---: | ---: | --- |
| G30 R3 pokaz | 41 | 2 | 524 | Zgodne |
| G30 R3 sterowanie | 41 | 17 | 543 | Zgodne |
| N34 R2 pokaz | 41 | 2 | 522 | Zgodne |
| N34 R2 sterowanie | 41 | 17 | 541 | Zgodne |
| M20 R2 pokaz, do oceny | 43 | 2 | 527 | Zgodne |
| M20 R2 sterowanie, do oceny | 43 | 17 | 546 | Zgodne |

## Dodatkowe kontrole N34 R2

- W 129 siatkach auta jest 689 686 trójkątów przed optymalizacją. Kontrola wykrywała m.in. niewłaściwe współrzędne, zdegenerowane trójkąty, luźne elementy i błędy orientacji ścian. Nie wykazała tych błędów.
- Największe odchylenie odbitych wierzchołków dachu od ich odpowiedników wyniosło 0,0013 mm. Sprawdzono próbki położeń wycieraczek, maski, klapy, skrzydła, drzwi kierowcy i skrętu przednich kół. Wybrane pary powierzchni nie kolidowały w badanych pozycjach. Nie sprawdzono wszystkich par obiektów w każdej kombinacji ustawień.
- Odczytano 456 klatek demonstracji. Potwierdzono ruch silnika i membrany głośnika, powiązanie obrotomierza z obrotami, ruch wycieraczek i klap oraz parę po rozruchu. Sprawdzono wybór pięciu stacji, próbki widoczności zegarów z trzech wysokości i odtworzenie dźwięku bez dostępu do plików źródłowych.
- Zdekodowano 19 s filmu H.264 w 1280 × 720, z dźwiękiem stereo AAC 48 kHz. Klatki studyjne i dźwięk demonstracji nie są testem wydajności gry.

Polecenie `python restore_vyre.py --blender blender` powtarza kontrolę integralności i porównanie czterech zaakceptowanych scen z JSON. Dodatkowe kontrole N34 opisane powyżej wykonano osobno. Działania w edytorze Unity i na Windows nie zostały sprawdzone.

## VYRE M20 R2 · kontrola wersji do oceny

Sceny odtworzono z czterech plików binarnych i porównano bajt po bajcie ze źródłami. Obie sceny otwarto także po rozpakowaniu ZIP. Panel sterowania i pokaz są odrębne.

- 126 siatek pojazdu, 670 470 trójkątów przed optymalizacją. Kontrola topologii nie wykryła niewłaściwych współrzędnych, trójkątów o polu poniżej 10⁻¹⁴ m², luźnych elementów, krawędzi łączących więcej niż dwie ściany ani niespójnej orientacji sąsiadujących ścian. Nie jest to dowód szczelności całego modelu.
- W teście symetrii porównano pozycje wierzchołków z najbliższymi punktami odbitymi względem płaszczyzny X = 0. Dla dachu największa odległość była mniejsza niż 0,003 mm. Obie lampy oraz tylna szyba były zgodne w precyzji odczytu. Dla maski różnica wyniosła do 0,77 mm, wliczając wewnętrzne przetłoczenia.
- Sprawdzono po 97 położeń obu drzwi z wlotami względem błotników, nadkoli i progów oraz obu podnoszonych reflektorów względem zamkniętej maski, wnęki, schowka, nadkoli i zderzaka. W tych próbkach nie wykryto przenikania siatek. Osobno badano wybrane pary przy ruchu trzech pokryw i skręcie kół w pięciu położeniach oraz wycieraczki i koła w siedmiu położeniach. Nie obejmuje to wszystkich par siatek ani każdej kombinacji sterowania.
- Sprawdzono widoczność pięciu tarcz względem wybranych elementów kabiny z trzech wysokości. Przetestowano automatyczne podnoszenie lamp, blokadę pokryw w ruchu, wybór pięciu lokalnych stacji i miks dźwięku z osadzonych ścieżek. W demonstracji pracujący R4 porusza się w pionie o około 3,9 mm między skrajnymi położeniami podczas zbliżenia. Sprawdzono wszystkie 456 klatek.
- Testy dotyczą Blendera. Nie wykonano integracji, testu działania gry ani pomiarów wydajności w Unity 6 na Windows.

### Dach i szyby

- Linia środkowa dachu rośnie do jednego wierzchołka i opada ku tylnej szybie. Dwa sąsiednie punkty na szczycie mają tę samą wysokość. Sprawdzono 64 przekroje wzdłuż osi środkowej. Maksymalna odległość lustrzanych wierzchołków poszycia wynosi 0,002834 mm.
- Sprawdzono 62 rzędy po 81 punktów tylnej szyby. Porównanie w osi podłużnej środka dolnej krawędzi z narożnikami daje 429,90 mm w poprzedniej wersji i 7,96 mm w R2. Obie szyby, czołowa i tylna, są monotoniczne wzdłuż pojazdu i w pionie w każdej z 81 kolumn.
- Sprawdzono styk dachu z poszyciem z tyłu, szybami i podsufitką. W 17 ustawieniach porównano po 30 par siatek, w tym pokrywy, skrzydło, drzwi z szybami i wycieraczki względem sąsiednich elementów. Test obejmuje ruch piór po odkształceniu siatki. Skrypt [check_roof.py](vyre-m20/check_roof.py) podaje wyniki w milimetrach. Dotyczy układu siatki R2 przed ponowną triangulacją.

### Jak powtórzyć test mechanizmów

W katalogu `dev/source-assets/windows/vehicles` wykonaj kolejno poniższe polecenia. [Skrypt](vyre-m20/check_m20.py) sprawdza ruch drzwi i lamp, ich prześwity dla wymienionych par, wybór stacji oraz animację silnika, wskazówki, głośnika, klap i wycieraczek. Pozostałe kontrole wykonano osobno. Skrypt nie zapisuje zmian w scenach.

```sh
python restore_vyre.py m20 --blender blender
blender -b vyre-m20/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-m20/check_roof.py
blender -b vyre-m20/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-m20/check_m20.py
blender -b vyre-m20/01_Pokaz.blend -noaudio --python-exit-code 9 -P vyre-m20/check_m20.py
```
