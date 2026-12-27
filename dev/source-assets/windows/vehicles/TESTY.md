# Kontrola źródeł VYRE na PC

W Blenderze 4.3.2 na Linuksie odtworzono pliki z części. Dla każdej z ośmiu scen skrypt sprawdził rozmiar i SHA-256, otworzył plik i porównał dane z odpowiednim JSON. Kontrola obejmuje typy i wartości sterowania w klatce 1, hierarchię siatek, ścieżki z osadzonym dźwiękiem, kamery oraz poprawność sterowników Blendera.

| Scena | Wejścia | Ścieżki dźwiękowe | Sterowniki | Wynik |
| --- | ---: | ---: | ---: | --- |
| G30 R3 pokaz | 41 | 2 | 524 | Zgodne |
| G30 R3 sterowanie | 41 | 17 | 543 | Zgodne |
| N34 R2 pokaz | 41 | 2 | 522 | Zgodne |
| N34 R2 sterowanie | 41 | 17 | 541 | Zgodne |
| M20 R3 pokaz | 43 | 2 | 527 | Zgodne |
| M20 R3 sterowanie | 43 | 17 | 546 | Zgodne |
| N32 R1 pokaz | 41 | 2 | 524 | Zgodne |
| N32 R1 sterowanie | 41 | 17 | 543 | Zgodne |

## Dodatkowe kontrole N34 R2

- W 129 siatkach auta jest 689 686 trójkątów przed optymalizacją. Kontrola wykrywała m.in. niewłaściwe współrzędne, zdegenerowane trójkąty, luźne elementy i błędy orientacji ścian. Nie wykazała tych błędów.
- Największe odchylenie odbitych wierzchołków dachu od ich odpowiedników wyniosło 0,0013 mm. Sprawdzono próbki położeń wycieraczek, maski, klapy, skrzydła, drzwi kierowcy i skrętu przednich kół. Wybrane pary powierzchni nie kolidowały w badanych pozycjach. Nie sprawdzono wszystkich par obiektów w każdej kombinacji ustawień.
- Odczytano 456 klatek demonstracji. Potwierdzono ruch silnika i membrany głośnika, powiązanie obrotomierza z obrotami, ruch wycieraczek i klap oraz parę po rozruchu. Sprawdzono wybór pięciu stacji, próbki widoczności zegarów z trzech wysokości i odtworzenie dźwięku bez dostępu do plików źródłowych.
- Zdekodowano 19 s filmu H.264 w 1280 × 720, z dźwiękiem stereo AAC 48 kHz. Klatki studyjne i dźwięk demonstracji nie są testem wydajności gry.

Polecenie `python restore_vyre.py --blender blender` powtarza kontrolę integralności i porównanie sześciu zaakceptowanych scen z JSON. Dodatkowe kontrole N34 opisane powyżej wykonano osobno. Działania w edytorze Unity i na Windows nie zostały sprawdzone.

## VYRE M20 R3 · kontrola zaakceptowanego modelu

Sceny odtworzono z czterech plików binarnych i porównano bajt po bajcie ze źródłami. Obie sceny otwarto także po rozpakowaniu ZIP. Panel sterowania i pokaz są odrębne.

- 132 siatki pojazdu, 728 432 trójkątów przed optymalizacją. Kontrola topologii nie wykryła niewłaściwych współrzędnych, trójkątów o polu poniżej 10⁻¹⁴ m², luźnych elementów, krawędzi łączących więcej niż dwie ściany ani niespójnej orientacji sąsiadujących ścian. Nie jest to dowód szczelności całego modelu.
- W teście symetrii porównano pozycje wierzchołków z najbliższymi punktami odbitymi względem płaszczyzny X = 0. Dla siedmiu elementów dachu i obramowań największa odległość wyniosła 0,000119 mm. Wynik dotyczy współrzędnych modelu.
- Sprawdzono po 97 położeń obu drzwi z wlotami względem błotników, nadkoli i progów oraz obu podnoszonych reflektorów względem zamkniętej maski, wnęki, schowka, nadkoli i zderzaka. W tych próbkach nie wykryto przenikania siatek. Osobno badano wybrane pary przy ruchu trzech pokryw i skręcie kół w pięciu położeniach oraz wycieraczki i koła w siedmiu położeniach. Nie obejmuje to wszystkich par siatek ani każdej kombinacji sterowania.
- Sprawdzono widoczność pięciu tarcz względem wybranych elementów kabiny z trzech wysokości. Przetestowano automatyczne podnoszenie lamp, blokadę pokryw w ruchu, wybór pięciu lokalnych stacji i miks dźwięku z osadzonych ścieżek. W demonstracji pracujący R4 porusza się w pionie o około 3,9 mm między skrajnymi położeniami podczas zbliżenia. Sprawdzono wszystkie 456 klatek.
- Testy dotyczą Blendera. Nie wykonano integracji, testu działania gry ani pomiarów wydajności w Unity 6 na Windows.

### Dach i szyby

- Wszystkie siedem siatek jest zamkniętych i spójnych. Sprawdzono orientację ścian, objętość, spójność wierzchołków i krawędzi oraz przecięcia trójkątów bez wspólnego wierzchołka. Sprawdzono wzajemne położenie części oraz ich styk z szybami, podsufitką i lusterkiem. Część styków z elastycznymi uszczelkami pominięto.
- W 57 rzędach po 81 punktów poszycia sprawdzono kierunek siatki i przebieg każdego przekroju poprzecznego i podłużnego. Brak wtórnych wzniesień i zapadnięć. Najwyższy punkt zmienił wysokość z 1325,07 na 1314,40 mm. Sprawdzono też kierunek siatek obu szyb i głębokość wygięcia tylnej szyby w 62 rzędach.
- Porównano 90 par siatek w 34 położeniach. W 17 próbkach zmieniano otwarcie drzwi i trzech pokryw przy podniesionych szybach, w kolejnych 17 przesuwano szyby przy zamkniętych drzwiach. Wycieraczki pracowały w obu seriach. Żadna z 3060 prób nie wykazała przecięcia testowanych par. Skrypt zakłada układ siatki R3 przed ponowną triangulacją.
- W 03_Dach.blend porównano współrzędne wierzchołków, kolejność indeksów i podział ścian z obiema scenami samochodu. Zgodność 7 z 7 w obu porównaniach. Sprawdzono powrót wszystkich obiektów na miejsce oraz symetrię czasową rozsunięcia. Film pomocniczy ma 144 klatki bez dźwięku, a prezentacja samochodu 456 klatek z dźwiękiem stereo. Oba pliki H.264 mają 1280 × 720 i 24 kl./s.

### Jak powtórzyć test mechanizmów

W katalogu `dev/source-assets/windows/vehicles` wykonaj kolejno poniższe polecenia. [Skrypt](vyre-m20/check_m20.py) sprawdza ruch drzwi i lamp, ich prześwity dla wymienionych par, wybór stacji oraz animację silnika, wskazówki, głośnika, klap i wycieraczek. Pozostałe kontrole wykonano osobno. Skrypt nie zapisuje zmian w scenach.

```sh
python restore_vyre.py m20 --blender blender
blender -b vyre-m20/03_Dach.blend -noaudio --python-exit-code 9 -P vyre-m20/check_split.py
blender -b vyre-m20/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-m20/check_roof.py
blender -b vyre-m20/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-m20/check_m20.py
blender -b vyre-m20/01_Pokaz.blend -noaudio --python-exit-code 9 -P vyre-m20/check_m20.py
```

## VYRE N32 R1

Obie sceny N32 odtworzono z pięciu części. Po ponownym otwarciu porównano dane scen z inwentarzami JSON. Suma SHA-256 każdej sceny zgadza się z oryginałem. Przedstawione wyniki dotyczą Blendera 4.3.2 na Linuksie.

| Próba | Wynik |
| --- | --- |
| Dach | Pięć elementów konstrukcji oraz dwie listwy przeszły kontrolę spójności siatki, jej krawędzi i samoprzecięć. Maksymalna różnica poszycia względem lustrzanego odbicia wyniosła 0,000119 mm. |
| Profile i szyby | Na powierzchni poszycia sprawdzono siatkę 48 × 81 punktów, monotoniczność przekrojów po każdej stronie wierzchołka oraz kierunek ułożenia szyb. |
| Ruch przy dachu | W 34 ustawieniach wykonano 2754 sprawdzenia par siatek. Nie wykryto przecięć w badanych parach. |
| Krawędzie ruchome | W 17 ustawieniach maski, tylnej klapy, skrzydła i poszyć obu drzwi wykonano 442 sprawdzenia z wybranymi sąsiednimi elementami. Nie wykryto przecięć. |
| Stanowisko | 543 sterowniki bez zgłoszonych błędów. Sprawdzono osobny wybór pięciu stacji, światła, dźwięki, wyłączenie przy braku paliwa i blokadę otwarcia przy zadanej prędkości 30 km/h. |
| Pokaz | 456 klatek, 13 kamer, 24 klatki/s. W klatkach 105–127 rozstęp pionowych przemieszczeń silnika wyniósł 3,93 mm. Sprawdzono wskazówkę obrotomierza, ruch głośnika, klap i wycieraczek oraz pojawienie się pary. |
| Dźwięk | Wszystkie 17 plików dźwiękowych stanowiska i 2 ścieżki pokazu są osadzone. Obie sceny odtworzyły dźwięk z katalogu testowego bez zewnętrznego folderu audio. |
| Film N32 | Zdekodowano pełne 19 sekund, 456 klatek H.264 1280 × 720, 24 klatki/s i dźwięk AAC stereo 48 kHz. Indeks MP4 znajduje się przed danymi filmu. |

To próby dyskretne dla par wymienionych w skryptach. Nie obejmują wszystkich położeń i kombinacji. W stałych połączeniach występują przecięcia, między innymi na styku nadkola z błotnikiem, przy osłonie lampy i na mocowaniu rozpórki. Wykonaj osobną geometrię kolizji przed testem w Unity.

### Powtórzenie kontroli

Z katalogu `dev/source-assets/windows/vehicles` uruchom poniższe polecenia. Skrypty kontrolne pracują na oryginalnej pozycji spoczynkowej i kończą pracę bez zapisu zmian do pliku.

```sh
python restore_vyre.py n32 --blender blender
blender -b vyre-n32/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-n32/check_roof.py
blender -b vyre-n32/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-n32/check_n32.py
blender -b vyre-n32/02_Sterowanie.blend -noaudio --python-exit-code 9 -P vyre-n32/check_mechanisms.py
blender -b vyre-n32/01_Pokaz.blend -noaudio --python-exit-code 9 -P vyre-n32/check_mechanisms.py
```
