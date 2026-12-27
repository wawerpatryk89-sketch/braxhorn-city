# SCANDAL VIP Sport • Windows

Paczka do zadania 263 w Mieście Mistrzów. Właściciel zaakceptował wygląd i dźwięk pierwszego busa. Wariant drugi pozostaje oddzielny.

| Parametr pobierania | Wartość |
| --- | --- |
| Gałąź | `miasto-scandal` |
| Nazwa paczki | `scandal` |
| Spis | [pc/scandal.json](scandal.json) |
| Narzędzie | [pobierz_paczke.ps1](../unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1) |

Paczka zawiera model GLB w metrach, 51 materiałów, 11 osadzonych map, paletę materiałów z nazwami map oraz 12 efektów WAV i 3 pętle silnika OGG z opisem pochodzenia. Mapy wskazane przez paletę można wydzielić z GLB. Chropowatość i metaliczność są parametrami materiałów. Brak osobnej mapy AO. Osobne obiekty szyb i kloszy dziedziczą ruch właściwych drzwi i nadwozia. Przy rozdzieleniu szkła zachowano binarne dane geometrii, tekstur i animacji. Sprawdzono 533 282 trójkąty oraz 20 kanałów demonstracji. Walidator glTF zwrócił 0 błędów i 0 ostrzeżeń.

Do odbioru na komputerze właściciela użyć pobierania paczek Windows. Skrypt zamykający pochodzi z gałęzi Windows. Strumień szyfrowany podzielono po zamknięciu na 18 mniejszych części z sumami SHA-256 bez zmiany zawartości. Otwierać w kolejności ze spisu. Nie umieszczać rozpakowanych plików w publicznym repozytorium.

Przed jazdą w Unity wyłączyć automatyczne odtwarzanie klipu demonstracyjnego. Zastosować materiały URP i kontroler pojazdów gry. Sprawdzić zawiasy, uszczelki, podszybie i pozycję kierowcy, a następnie kamerę wewnętrzną, skręt, kolizje, lampy, dźwięki i obie smugi wydechu. Animacja wsiadania z filmu jest przykładowa i wymaga podpięcia postaci gracza. Zadanie przekazane do integracji. Bez uruchamiania edytora ani kompilacji gry.
