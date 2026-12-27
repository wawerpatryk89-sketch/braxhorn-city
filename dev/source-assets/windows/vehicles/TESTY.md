# Kontrola źródeł VYRE na PC

W Blenderze 4.3.2 na Linuksie odtworzono pliki z części. Dla każdej z czterech scen skrypt sprawdził rozmiar i SHA-256, otworzył plik i porównał dane z odpowiednim JSON. Kontrola obejmuje typy i wartości sterowania w klatce 1, hierarchię siatek, ścieżki z osadzonym dźwiękiem, kamery oraz poprawność sterowników Blendera.

| Scena | Wejścia | Ścieżki dźwiękowe | Sterowniki | Wynik |
| --- | ---: | ---: | ---: | --- |
| G30 R3 pokaz | 41 | 2 | 524 | Zgodne |
| G30 R3 sterowanie | 41 | 17 | 543 | Zgodne |
| N34 R2 pokaz | 41 | 2 | 522 | Zgodne |
| N34 R2 sterowanie | 41 | 17 | 541 | Zgodne |

## Dodatkowe kontrole N34 R2

- W 129 siatkach auta jest 689 686 trójkątów przed optymalizacją. Kontrola wykrywała m.in. niewłaściwe współrzędne, zdegenerowane trójkąty, luźne elementy i błędy orientacji ścian. Nie wykazała tych błędów.
- Największe odchylenie odbitych wierzchołków dachu od ich odpowiedników wyniosło 0,0013 mm. Sprawdzono próbki położeń wycieraczek, maski, klapy, skrzydła, drzwi kierowcy i skrętu przednich kół. Wybrane pary powierzchni nie kolidowały w badanych pozycjach. Nie sprawdzono wszystkich par obiektów w każdej kombinacji ustawień.
- Odczytano 456 klatek demonstracji. Potwierdzono ruch silnika i membrany głośnika, powiązanie obrotomierza z obrotami, ruch wycieraczek i klap oraz parę po rozruchu. Sprawdzono wybór pięciu stacji, próbki widoczności zegarów z trzech wysokości i odtworzenie dźwięku bez dostępu do plików źródłowych.
- Zdekodowano 19 s filmu H.264 w 1280 × 720, z dźwiękiem stereo AAC 48 kHz. Klatki studyjne i dźwięk demonstracji nie są testem wydajności gry.

Polecenie `python restore_vyre.py --blender blender` powtarza kontrolę integralności i porównanie czterech scen z JSON. Dodatkowe kontrole N34 opisane powyżej wykonano osobno. Działania w edytorze Unity i na Windows nie zostały sprawdzone.
