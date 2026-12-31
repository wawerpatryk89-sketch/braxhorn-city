# BRAXHORN CITY — Two Worlds, One Love

**Zlecenie dla Codexa • teledysk • 01.01.2027**

Do montażu użyj pełnej ścieżki z muzycznego MP4 z kwadratową okładką BRAXHORN CITY (512 × 512). Połącz dwa światy. W grze są Brax i Nyxa, w życiu Patryk i Monika. Gdy wokal wymienia parę, pokaż właśnie tę parę. Motywem łączącym oba światy jest ekran telewizora w odtworzonym mieszkaniu. Kasyno Wawer ma dostać główny drop.

**Montaż 4** · [Lista cięć](TELEDYSK_CIECIA.csv) · [Napis do środkowej sceny](TELEDYSK_NAPIS.srt)

## V4 · trzy portrety przed słowami „to jestem ja”

W ujęciu 83 zastąp wyłącznie klatki **2715–2747** (01:53,125 do 01:54,500). Na trzech kolejnych akcentach rozświetl lewy, środkowy i prawy portret. Pierwsza część zdania pozostaje na dole. W klatce 2748 wróć bez przenikania do Moniki i Patryka z napisem „to jestem ja”. Wszystkie pozostałe klatki i ścieżka AAC zostają jak w V3.

Do odtworzenia w pełnej rozdzielczości użyj [filtra FFmpeg](TELEDYSK_PORTRETY.ff). Plik `F09.jpeg` oznacza prywatny pionowy oryginał 1080 × 1440 z trzema portretami. Nie publikuj zdjęcia, jego lokalizacji ani plików wideo. W poleceniach poniżej użyto lokalnych nazw zastępczych.

1. Sprawdź wymiary, orientację i położenie twarzy. Każde okno ma 156 × 218 px i zaczyna się w punkcie (38, 330), (224, 324) lub (474, 324), licząc od lewego górnego rogu. Wytnij portrety przed animacją. Poza kadrem muszą pozostać wszystkie dane tekstowe, numery, kody i podpisy.
2. W prywatnym katalogu roboczym poza repozytorium umieść plik filtra, zdjęcie oraz montaż V3 pod nazwą `V3.mp4`. Filtr pobiera z niego wyłącznie dolny pasek z napisem.

```sh
ffmpeg -nostdin -n -framerate 24 -i F09.jpeg -ss 113.125 -t 1.5 -i V3.mp4 -filter_complex_threads 7 -filter_complex_script TELEDYSK_PORTRETY.ff -map "[out]" -an -sn -dn -map_metadata -1 -map_chapters -1 -c:v libx264 -preset fast -crf 24 -x264-params qpmax=17 -colorspace bt709 -color_range tv -pix_fmt yuv420p -r 24 -video_track_timescale 24000 -movflags +faststart -threads 7 V08_portrety.mp4
```

3. Sprawdź wszystkie 33 klatki. Użyj pliku `V08_portrety.mp4` w całości, bez dźwięku i bez drugiej warstwy napisów. Gdy składasz całość od zera, zamiast `-ss 113.125 -t 1.5 -i V3.mp4` użyj `-f lavfi -i color=black:s=1280x720:r=24:d=1.5` i nanieś SRT raz na całą oś czasu.
4. Po eksporcie porównaj dźwięk z masterem oraz klatki przed i po wstawce z V3. Plik `BRAXHORN_Portrety_V4.mp4` to prywatny podgląd 640 × 360.

## Sylwester · trzy nagrania do montażu V3

Użyj prywatnego pliku `BRAXHORN_Sylwester_V05-V07.mp4` (1280 × 720, 24 kl./s, 148 klatek, bez dźwięku). Zawiera trzy wybrane fragmenty w kolejności montażu. [Lista cięć](TELEDYSK_CIECIA.csv) podaje pozycje w tym pliku. Oba zakresy w tabeli obejmują ostatnią podaną klatkę.

| Fragment | Klatki w pliku | Klatki teledysku | Wejście | Montaż |
| --- | --- | --- | --- | --- |
| V05 · toast | 0–39 | 1355–1394 | 00:56,458 | Ujęcie 37. Pokaż uniesienie szklanki między scenami z klubu. |
| V06 · wspólny toast | 40–78 | 1474–1512 | 01:01,417 | Ujęcie 41. Przejdź z baru w grze na całą trójkę w jednym kadrze. |
| V07 · pocałunek | 79–147 | 5297–5365 | 03:40,708 | Ujęcia 161 i 162. Wejdź przez pięć klatek przenikania, kontynuuj ruch bez cięcia w klatce 5343 i wygaś obraz do czerni na ostatnich siedmiu klatkach. |

Te ujęcia zastępują dotychczasowy obraz w podanych miejscach. Zachowaj wspólne zdjęcie w ujęciu 159, planszę końcową od klatki 5366, oryginalny dźwięk i napis w połowie utworu. W prywatnym eksporcie V3 wszystkie trzy fragmenty są już wstawione.

Jeśli odtwarzasz wybór z prywatnych oryginałów 30 kl./s, użyj klatek 13–62 z nagrania toastu (191 klatek), 189–237 z nagrania grupowego (305 klatek) i 18–103 z nagrania pionowego (865 klatek). W pionowym nagraniu wytnij kadr 512 × 288 od x = 0, y = 380. W gotowym pliku V05–V07 ten kadr jest już ustawiony.

## Zmiana dla Codexa w połowie teledysku

W **01:54,500** (klatka **2748** z 5496, numeracja od zera) pokaż Patryka z prywatnego nagrania obok Moniki. W tym samym momencie na ekran wchodzą słowa „to jestem ja”. Zachowaj pisownię autora.

> a tak naprawdę na tego co patrzysz to jestem ja

| Czas od początku utworu | Klatki włącznie | Obraz | Napis |
| --- | --- | --- | --- |
| 01:51,500 – 01:53,125 | 2676–2714 | Ujęcie 82. Monika na zdjęciu z portu. | a tak naprawdę na tego co patrzysz |
| 01:53,125 – 01:54,500 | 2715–2747 | Ujęcie 83. Trzy portrety w rytmie utworu. | ten sam napis, bez przerwy |
| 01:54,500 – 01:56,458 | 2748–2794 | Ujęcie 84. Po lewej Monika z portu, po prawej ruchome ujęcie twarzy Patryka. | to jestem ja |
| od 01:56,458 | od 2795 | Wróć do ujęcia 85 przez pięć klatek przenikania. Dalej stosuj listę cięć V4. | bez napisu |

- W prywatnych eksportach V2, V3 i V4 napis jest już widoczny. Przy ponownym montażu użyj SRT od początku osi czasu, tylko raz. Wyśrodkuj tekst w dolnym czarnym pasie. Pierwsza część jest kremowa (Montserrat Bold 35 px), druga jasnozłota (40 px).
- Ujęcie 84 składa się z dwóch paneli 638 × 590 px rozdzielonych czernią o szerokości 4 px. Po lewej użyj `F06_port_k2714`, czyli stopklatki 2714 z ujęcia 82 sprzed nałożenia napisu. Wytnij obszar od x = 366 i y = 65 w obrazie 1280 × 720.
- Po prawej użyj całych 47 klatek prywatnego pliku `V04_spojrzenie.mp4` (512 × 910, 24 kl./s, bez dźwięku). To wyłącznie fragment z twarzą. Przytnij obraz do 438 × 406 px. Przesuwaj początek kadru w poziomie od x = 64 do 0. W pionie ustaw y = 288 i skoryguj ruch kamery od lokalnej klatki 31 przez y = 318 w klatce 38 do y = 288 w klatce 45. Zachowaj proporcje.
- Pozostaw 163 ujęcia, 1280 × 720 px, 24 kl./s i 229 s. Gdy odtwarzasz montaż, trzymaj się numerów klatek w CSV. Oryginalna muzyka biegnie bez przerwy.

## Muzyka i obraz

- Master trwa **229,000 s**. To przesłany klip z kwadratową okładką BRAXHORN CITY, 512 × 512, 30 kl./s, dźwięk AAC stereo 44,1 kHz. Skopiuj wyłącznie jego ścieżkę audio, od początku do końca, w oryginalnym tempie. Wycisz wszystkie inne źródła. Nie dogrywaj muzyki ani efektów. Klimat rap, dubstep i club bass, bez disco polo.
- Zachowaj BRAXHORN CITY 1:1. Użyj oryginalnych ujęć gry, modeli i filmów z projektu. Zachowaj wygląd postaci, aut, szyldów, wnętrz i twarzy. Nie zastępuj miasta inną grą, stockiem ani wygenerowaną imitacją.
- Materiały osobiste i master są przechowywane prywatnie poza repozytorium. Do montażu użyj dziewięciu zdjęć, siedmiu nagrań z telefonu i osobnego MP4 z muzyką z rozmowy właściciela. Nie publikuj surowych plików. W nagraniu ekranu pomiń wprowadzanie kodu, zostaw odsłonięcie wiadomości.

## Plan cięć

Czas licz od początku dostarczonej muzyki. Granice poniżej są w sekundach. Sprawdź akcenty na fali audio.

| Od – do | Obraz i synchronizacja |
| --- | --- |
| 0,00 – 4,17 | Fortepian, miasto, zbliżenia na Braxa i Nyxę na wejściu ich imion. |
| 4,17 – 17,68 | Znak BRAXHORN CITY, północ, nocna jazda, S9 Edition One, detal silnika i bar Wawer. |
| 17,68 – 23,26 | Kamera w salonie, czarny ekran telewizora. Przejdź z gry do prawdziwego mieszkania. |
| 23,26 – 38,38 | Na imionach Patryka i Moniki wspólny kadr. Góry, uśmiech Moniki, wspomnienia znad wody. |
| 38,38 – 65,10 | Polski refren. Przeplataj parę na promenadzie z ujęciami z imprezy, klubu i plaży. W ujęciach 37 i 41 pokaż sylwestrowe toasty. |
| 65,10 – 78,65 | Narastanie. Nocny przejazd, detale S9, czerwony dywan, drzwi kasyna. Zatrzymaj obraz na moment przed basem. |
| 78,65 – 91,80 | Pierwszy drop. Pełna sala z szyldem WAWER, ruletka, kości, Grand Derby, świetlny sufit i bar. Tnij na uderzeniach. |
| 91,80 – 111,50 | Zwrotka Patryka. Monika, krótki motyw bramy i korytarza z gry, potem port i dom. |
| 111,50 – 131,25 | Odpowiedź Moniki. Pokaż Monikę, trzy portrety, a w połowie utworu Monikę i Patryka z podpisem według tabeli powyżej. Dalej wyjazdy, para z gry nad wodą i powrót do mieszkania. |
| 131,25 – 144,32 | Wyciszenie i dialog. Zgraj wirtualny telewizor z nagraniem prawdziwego ekranu i odsłonięciem wiadomości „Dla Ciebie”. |
| 144,32 – 170,77 | Refren. Dwa i trzy akcenty w rytm stuknięć. Odbicia na wodzie, Wasze zdjęcia, Sky Lounge, marina i zachód słońca. |
| 170,77 – 183,59 | Oddech nad morzem, przyspieszenie, wejście na Arenę 2. |
| 183,59 – 208,31 | Drugi drop. Brax i Nyxa w ruchu, światła klubu, wyścig, Wawer. Niech para opuści gardę w końcówce. |
| 208,31 – 229,00 | Na imionach postaci pokaż parę z gry, na imionach ludzi wróć do wspólnego zdjęcia. Pokaż pocałunek Patryka i Moniki tuż przed planszą końcową. Finał „Two worlds. One love. Forever.” i pełne wybrzmienie. |

## Sprawdzone źródła w prywatnej bibliotece projektu

| Plik | Przydatny fragment w sekundach |
| --- | --- |
| `BRAXHORN_CITY_Horns_First_PC.mp4` | 3–6 miasto i auta, 17–21 spacer, 24–27 plaża, 48–55 wyścig w deszczu, 66–71 morze, 74–81 arena, 94–109 portrety i ruch, 112–117 opuszczenie gardy |
| `Braxhorn_City_PC.mp4` | 1–4 logo, 51–61 Arena 2, 75–87 Brax i Nyxa |
| `MM127_Kasyno_Wawer.mp4` | 0–7 szyld i sala, 12–22 stoły, 22–28 Grand Derby, 37–40 powrót na salę |
| `MM127_Wawer_Bar_V3.mp4` | 10–14 nalewanie, 33–40 znak nad barem, 47–51 shaker |
| `BRAXHORN_S9_TV_V3.mp4` | 7–12 auto i tabliczka Patryk #Monika, 18–29 karoseria i V12 |
| `BRAXHORN_Panorama_V2.mp4` | 9–14 Sky Lounge, 19–27 zachód słońca i jacht |
| `BRAXHORN_Miasto_Mistrzow.mp4` | 42–45 komisariat, 60–75 korytarz i cela |
| `Od_ulicy_do_salonu.mp4` | 39–45 próg, 46–54 salon, 55–58 postać na ekranie |
| `Zegar_LCD_polnoc.mp4` | Przełączenie 23:59 na 00:00 |

## Odbiór

Oddaj prywatny MP4 16:9 z obrazem H.264, yuv420p, dźwiękiem AAC i faststart. Obejrzyj przejścia, usuń napisy techniczne z podglądów, sprawdź cały plik dekoderem i porównaj strumień audio z masterem. Główny klip ma trwać 3 min 49 s. Na początku pierwszego dropu w klatce 1888 ma być czytelny szyld WAWER. Drugi drop wchodzi w klatce 4406. W ostatnim ujęciu pokaż tytuł „TWO WORLDS, ONE LOVE” między napisami „BRAXHORN CITY” i „PATRYK × MONIKA”. Zostaw pełne wybrzmienie muzyki.

## Odczyt listy cięć

- Numeracja klatek zaczyna się od 0. Każdy zakres obejmuje `od_kl` i kończy się przed `do_kl_wylacznie`. Ostatnia klatka ma numer 5495. W 174 wierszach danych powtarzają się ujęcia z obrazem dzielonym na panele.
- Każdy panel tego samego ujęcia gra równocześnie, od lewej do prawej. Panele są równej szerokości i dzieli je czarny odstęp 4 px. `BLACK` oznacza czarny ekran. `F01`–`F09` oznaczają zdjęcia, `V01`–`V07` nagrania z telefonu, a `V08` to animowane ujęcie z F09. Prywatne pliki dopasuj lokalnie po opisie w nazwie. Nie umieszczaj ich ani ich adresów w publicznym repozytorium.
- W kolumnie `zrodlo` podano źródło obrazu. Odczytaj z niego `czas_zrodla_s` sekund od `start_s` i dopasuj do długości ujęcia. Zero oznacza zdjęcie lub zatrzymaną klatkę. Wideo z okładką 1254 × 1254 służy tylko za obraz. Dźwięk pobierz z przesłanego MP4 512 × 512.
- `h0` i `h1` określają wysokość obrazu w pikselach na początku i końcu ujęcia. Wyśrodkuj pionowo, uzupełnij czernią. `x` i `y` wskazują środek kadru jako część szerokości i wysokości źródła, licząc od lewego górnego rogu. Zoom 1 oznacza wypełnienie panelu bez rozciągania. Interpoluj między pozycjami 0 i 1, zatrzymując kadr przy brzegu źródła.
- W polu `fx` łączą się oznaczenia efektów. Kreska oznacza zwykłe cięcie. `q` i `x` to przenikanie z ostatniej klatki przez 5 lub 10 klatek. `p` i `f` to słabszy lub silniejszy rozbłysk przez 5 klatek. `k` daje krótki najazd z powrotem do kadru w 7 klatkach. `r` przyspiesza najazd, `s` go wyhamowuje.
- `d` i `i` rozjaśniają z czerni przez 6 lub 17 klatek. `b`, `o` i `e` wygaszają do czerni przez 7, 17 lub 33 klatki. `m` zachowuje kolory zdjęcia, `a` przyciemnia tło napisów końcowych. `jasnosc` jest mnożnikiem jasności. Korekcję barwną i typografię dobierz do prywatnego eksportu.
