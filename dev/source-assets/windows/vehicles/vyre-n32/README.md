# VYRE N32 R1 · do oceny właściciela

Srebrne coupé z rzędowym silnikiem R6 Twin Turbo z przodu. Czwarty samochód VYRE do BRAXHORN CITY na PC. Wersja robocza jest zapisana w `work_in_progress.n32`. G30 R3, N34 R2 i M20 R3 pozostają w zestawie zatwierdzonym. Przed włączeniem N32 do gry zaczekaj na decyzję właściciela.

[Przód i tył](VYRE_N32_R1.jpg) · [Dach](VYRE_N32_R1_Dach.jpg) · [Tył i bagażnik](VYRE_N32_R1_Tyl.jpg) · [Zegary i fotele](VYRE_N32_R1_Kokpit.jpg) · [Film z dźwiękiem](VYRE_N32_R1_Film.mp4) · [22 ujęcia](VYRE_N32_R1_Podglad.pdf)

![Srebrne VYRE N32 z przodu i z tyłu](VYRE_N32_R1.jpg)

## Kontynuacja w Claude Code

Na gałęzi `pc-vyre-windows` przejdź do `dev/source-assets/windows/vehicles` zgodnie z [instrukcją pobierania](../README.md). Odtwórz obie sceny w Blenderze 4.3.2. Polecenie bez nazwy modelu pomija wersje robocze.

```sh
python restore_vyre.py n32 --blender blender
```

Części `.001` do `.003` to fragmenty danych. Skrypt sprawdza każdą sumę SHA-256 i składa pliki. Do pobrania bez kontroli scen w Blenderze wystarczy `python restore_vyre.py n32`. Otwieraj dopiero pliki o rozszerzeniu `.blend`. W paczce ZIP z Biblioteki pliki są już scalone.

| Otwórz | Zastosowanie |
| --- | --- |
| `02_Sterowanie.blend` | Źródło do edycji. Zaznacz `VYRE  \|  STEROWANIE` i otwórz właściwości niestandardowe obiektu. [41 parametrów](02_Sterowanie.json) i [opis sterowania](START.txt). |
| `01_Pokaz.blend` | Spacja uruchamia 19 sekund animacji przy 24 klatkach/s. [Kamery i ścieżki](01_Pokaz.json). |

W scenie sterowania ustaw `Zaplon` na 2 i zmieniaj `Gaz` od 0 do 1. Dla radia ustaw `Radio` na 1, `Pasmo` na 1, `Strojenie` na 0,202 i włącz odtwarzanie. Stacje korzystają z pięciu lokalnych pętli. Przesunięcie membrany w pokazie jest zsynchronizowane z dźwiękiem. Film to szybki podgląd siatek z Blendera. Przód i tył na pierwszych dwóch stronach PDF wyrenderowano w Cycles. Odbicia i para wyglądają w obu trybach inaczej.

| Klatki pokazu | Co sprawdzić |
| --- | --- |
| 1–65 | Sylwetka i otwarcie maski |
| 66–127 | Rozruch, para przy wydechach i drgania silnika |
| 128–192 | Ruch wskazówki obrotomierza, komora R6 i zamknięcie maski |
| 193–301 | Wycieraczki, radio i membrana głośnika |
| 302–456 | Drzwi kierowcy, klapa, wnętrze bagażnika i tył |

## Co zachować przy edycji

- Nadwozie N32 ma gładką maskę, podwójne reflektory z bursztynowymi narożnikami, srebrne felgi o sześciu ramionach, cztery okrągłe lampy, niski spojler i cztery końcówki wydechu. W kokpicie są analogowe zegary, brązowe i jasne obicia oraz drewniany panel.
- Podstawą była scena N34 R2. Zachowano układ sterowników, R6 i część wnętrza. N32 ma własne nagrania silnika, nową rozpórkę, inne panele, dach, oświetlenie i koła. Zmieniając N32, pracuj na jego kopii, aby zachować zaakceptowane N34.
- Dach jest stały. Zachowaj osobne poszycie `Body_Roof`, dwie ramy ze słupkami `N32_Rail_L` i `N32_Rail_R`, poprzeczki `N32_Header_F` i `N32_Header_R`. Dolne listwy `N32_Base_F` i `N32_Base_R`, podsufitka, szyby i uszczelki mają osobne siatki.
- Po zmianie nadwozia powtórz [testy geometrii i mechanizmów](../TESTY.md#vyre-n32-r1). Sprawdź narożniki przedniego zderzaka, styki nadkoli, szczelinę maski, przejście słupków w dach i widoczność tarcz.

## Przed eksportem do Unity 6

Jednostką jest metr, przód to −Y, góra +Z. W obu inwentarzach jest 136 siatek i 796 060 trójkątów bez studia i pary. Z kopii sceny przygotuj lżejsze warianty LOD, kolizje, materiały i prawidłowe osie obrotu. Sterowniki, radio i efekty wymagają powiązania z kodem gry. Prędkość i temperatura są parametrami testowymi, przebieg jest dekoracyjny. Jazda, fizyka, wydajność i sterowanie w Unity na PC pozostają do wdrożenia i sprawdzenia.
