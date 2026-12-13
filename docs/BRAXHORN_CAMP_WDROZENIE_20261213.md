# BRAXHORN CAMP — odzyskanie pracy i wdrożenie pełnego dnia

**Data: 13.12.2026. Stan: implementacja w kodzie i wykonane kontrole poza Unity.**
Nie uruchomiono Unity, Play Mode ani budowy APK. Wygląd, kontakty modeli, wydajność i pełny przebieg obozu wymagają odbioru gry.

## 1. Odzyskana praca i nowa gałąź

| Punkt | Potwierdzony stan |
| --- | --- |
| Przerwana praca wykonawcy | `0510cfcd22512befecd249bd4b3007df79ba335b`; 212 zmienionych ścieżek względem `df5f5043ee8a57d282333ad0a92d29fbc74b0a2d`. |
| Trwały odzysk | Gałąź `codex/oboz-odzyskana-praca-20261213`, commit `e555d984733222ab83659183f44a5877c47676c6`. |
| Zgodność odzysku | Oba commity mają identyczne drzewo Git: `54b6e2de27f9617acf680dee8bb228791e080187`. Przywrócono również oryginalny plik Blender tablicy. |
| Obecne wdrożenie | Gałąź `codex/oboz-pobudka-0500-20261213`, oparta na odzyskanym `e555d984` o drzewie identycznym z `0510cfcd`. Zawartość tego raportu jest częścią commita wdrożenia. [Gałąź wdrożenia](https://github.com/wawerpatryk89-sketch/braxhorn-city/tree/codex/oboz-pobudka-0500-20261213). Dokładny identyfikator końcowego commita podano w podsumowaniu przekazania. |

Dziesięciu zawodników, klipy, ćwiczenia, instrukcje i tablica z 30 planszami należą już do odzyskanej bazy. Nowy zakres jest poniżej. Stary `unity-tools/oboz/verification/20261213/README.md` opisuje wcześniejsze zasady, m.in. 45 walk.

## 2. Kolejność dnia i tygodnia

| Etap | Zachowanie zapisane w kodzie |
| --- | --- |
| 05:00 | Pięć domków, po dwie osoby na sąsiednich miejscach. Trener woła nagraniem „Zbiórka!”. Postacie wstają z łóżek i idą przez wnętrze, próg i drzwi do szeregu. |
| Zbiórka | Dojście 10/10, indywidualny przydział, odpowiedzi. Zakończenie odprawy otwiera plan. |
| Bieg i śniadanie | Każdy biegnie 400 m. Trzy serie: **4 + 4 + 2**, z rotacją składu i pasów. Śniadanie dopiero po ukończeniu biegu przez wszystkich. |
| Dni 1–5 | **Pięć zadań na osobę, licząc bieg:** bieg + cztery różne stanowiska. Dwa stanowiska po śniadaniu, obiad całej grupy, dwa kolejne stanowiska. Dopiero potem po dwa sparingi na osobę. |
| Dzień 6 | Poranek, bieg i śniadanie. Dwie grupy po pięć osób: **20 walk grupowych**, przed obiadem i po nim. Start wymaga przyjęcia werdyktów treningu na tablicy. |
| Dzień 7 | Dwa półfinały, walki o miejsca 9., 7. i 5., brąz oraz finał: **7 walk**. Turniej łącznie: **27 walk**, jednoznaczne miejsca 1–10. Remis wymagający rozstrzygnięcia prowadzi do dogrywki. |
| Wieczór | Zakończone zadania/walki → potwierdzenie tablicy → kolacja → nocne ognisko: dziesięć osób siedzi na balach, trener przemawia → domki → sen → kolejny dzień od 05:00. |

Siedem rotowanych stanowisk: **kettlebell, poręcze, brzuszki, rower, liny falowe, stopnie, rozgrzewka**. Worki i technika to opcjonalne mierzone próby gracza, bez zastępowania przydziału. Dwa sparingi dziennie przez pięć dni: dziewięciu różnych rywali i jeden rewanż na osobę. Wyniki pochodzą z zakończonych prób i rzeczywistych walk NPC, bez zbiorczego dopisywania symulowanych wyników.

Pory świata zależą od etapów. Zablokowana trasa jest ponawiana; czas nie zalicza dojścia. Wstawanie z łóżka trwa 2,5 s, siadanie/wstawanie przy stole lub ognisku 1,5 s — to parametry prezentacji.

## 3. Zawodnicy, spoczynek i trener

| Postać widoczna | Indywidualny charakter |
| --- | --- |
| BRAX | Pewny siebie lider, mobilizuje grupę. |
| NYXA | Zdyscyplinowana, bezpośrednia, cięta. |
| VEXA | Prowokuje, rywalizuje, odpowiada ripostą. |
| KROV | Małomówny, surowy, naciska w walce. |
| MIŚ (`BEAR`) | Spokojny siłacz, rozładowuje napięcie humorem. |
| NINA | Ambitna, nastawiona na wyniki i technikę. |
| DANNY | Gadatliwy showman, żartuje i szuka uwagi. |
| BOKSER | Rzeczowy profesjonalista, ceni kontrolę. |
| PITBULL | Porywczy, zaczepny, szybko podnosi tempo. |
| AZRAK (`DEMON`) | Opanowany, onieśmielający, mówi krótko. |

Charakter wpływa na rozmowy, tempo i decyzje AI w walce. Nowe kwestie są **tekstowe**; audio używa istniejących nagrań, dodatkowe postacie banków BRAX/NYXA. Nie powstało dziesięć nowych głosów.

| Wymaganie | Wdrożenie i granica potwierdzenia |
| --- | --- |
| Spoczynek dziesięciu osób | Pętla `CAMP_REST` ze studia/Rokoko także na zbiórce i podczas oczekiwania. Odczyt danych 10/10: po 121 próbek i 66 powiązań kości; źródłowy FBX zgodny ze studiem. |
| Pierwszy cios zadany **lub otrzymany** | W zwykłym obozowym kontrolerze: ruchoma garda na 8 s po faktycznym początku ataku/kontakcie. W pojedynku: `campCombat` pozostaje od pierwszego ciosu do końca meczu. Wejście odprawy/noclegu resetuje dawną gardę jednorazowo; nie kasuje nowych trafień co klatkę. |
| Własność kości | Sceny grupowe przejmują modele; cache uwzględnia zmianę widocznego modelu. Kontakt walki zapamiętuje gardę bez drugiego samplera reakcji. |
| Sen, siedzenie, wstawanie | Rzeczywiste podpory `BraxSeat`, IK według długości kończyn, wstawanie przez siad. Bez użycia nokautu jako snu. Kontakty wymagają Unity. |
| Ostry trener | Podchodzi, ostro upomina i może uderzyć w głowę. Wymaga `PunchDemo` i kontaktu dłoni; odbiorca reaguje i podnosi gardę. Brak klipu nie daje trafienia z timera. Trener/personel nie są częścią dziesiątki. |
| Pauza/interakcje | Timery trenera respektują pauzę; głosy nie nakładają się. Partner oddaje autonomię na interakcję. Podgląd pucharu blokuje ruch i zmianę etapu. |

Rokoko dotyczy zwykłego stania; pozycje ćwiczeń, sen i siedzenie mają własną obsługę. Odzyskane 28 × 10 klipów to warianty na dziesięć szkieletów, nie 280 różnych choreografii.

## 4. Posiłki, tablica, puchar i kamera

| Obszar | Zrealizowane w kodzie |
| --- | --- |
| Trzy posiłki każdego dnia | Cała dziesiątka na własnych modelach, dziesięć wybranych spośród 24 istniejących miejsc. |
| Kucharka i naczynia | Dostawa tac po kolei; NPC jedzą trzy kęsy i piją, gracz używa `ZJEDZ`/`WYPIJ`. Zaliczenie wymaga podania, jedzenia i picia. Koniec posiłku wymaga rzeczywistego zabrania naczyń i odłożenia na blat kuchni. |
| Nakrycia | Sześć statycznych nakryć czasowo ukrywane i przywracane; oryginalny widelec odzyskiwany przed usunięciem tacy. Brak miniatury nie usuwa modelu. |
| Dziewięć modeli menu | Pięć dań i cztery napoje z istniejącej paczki. Lokalnie **nadal zaszyfrowane**. CI wiąże `KLUCZ` z `secrets.BRAXHORN_KEYSTORE_PASS`; nie jest to dowód dostępu do sekretu ani odszyfrowania. Brak modeli jawnie blokuje posiłek i zaliczenie. |
| Tablica/zapis | Zadania, posiłki, pary, wyniki zakończonych walk, potwierdzenie dnia, ognisko i poprzedni obóz zapisują się bez podwójnego zaliczania. Wznowienie w środku rundy nie zostało potwierdzone. Starszy rozpoczęty turniej zachowuje historyczny format; nowy używa grup. |
| Puchar właściciela | Oryginalny GLB i podgląd z SHA-256. Źródło **0,7082 m**, postument **0,90 m**, pozycja **(50,4; 0,15; −62)** przed K=1,294. Podparcie na rzeczywistym blacie, przód rzeźby byka, podświetlenie, podpis zwycięzcy, podgląd. Prywatny draft `oboz-owner-remodel-20261105`, asset `876184862`, **11 672 140 B**, zgodny digest i `draft=true`. |
| Kamera | Osiem narożników obrysu, rezerwa HUD, łagodny dystans i ograniczony obrót. Kolizje uwzględniają warstwę 29 oraz near plane; minimum dystansu nie wypycha przez ścianę. |
| Gruszki/bieżnia | Obrys całej konstrukcji, zakres ruchu i zawodnik; wolny obszar rzeczywistego GUI bieżni. Bez zmiany FOV/modeli. Za ciasne sprawdzane pozycje dają jawny brak miejsca; pełny kadr we wszystkich wnętrzach nie jest zagwarantowany. |

## 5. Wykonane dowody

| Kontrola | Wynik i znaczenie |
| --- | --- |
| `CampScheduleSimulation` | **13 519 sprawdzeń PASS**: harmonogram, zaliczenia, posiłki, sparingi i terminarz. |
| `LigaSimulation` / `BoardSimulation` | **156 / 52 sprawdzenia PASS** produkcyjnej logiki poza Unity. |
| `RaceRegression` | **193 454 sprawdzenia PASS** logiki biegu poza Unity. |
| `DialogueSimulation` | **49 PASS**: kolejka, pobudka z dwoma nagraniami, dziesięć charakterów ogniska, brak nakładania głosów, pauza. |
| Bieżące idle/camera/meals | **38/38 testów PASS** obejmujących spoczynek, posiłki, kartę, kamerę, biegi i zajęcia. |
| Matematyka kamery | **111 436 PASS** produkcyjnego helpera C#: perspektywa/HUD/dystans/płynność. Część zestawu 38 testów; bez Unity Physics/renderowania. |
| Domki i nakrycia | **26 testów PASS** czterech dotkniętych zestawów źródłowych. |
| C# i format | Parser **56 zmienionych plików C#: 0 błędów składni/zakresów**; obejmuje kod Editor i runtime. `git diff --check` czysty. |
| Pełny strict source runner | **PASS: 620 testów w 118,661 s oraz dodatkowe 2 testy kontraktu kompilacji; 0 błędów, 0 porażek, 0 pominięć.** Przywrócono brakujące śledzone pliki checkoutu; wcześniejsze nieudane przebiegi nie są przedstawiane jako sukces. |

Zakresy się pokrywają: nie sumować jako unikalnych testów. Parser/zastępniki API nie dowodzą kompilacji Unity, obrazu ani odsłuchu. Stare testy nie potwierdzają nowej wersji.

## 6. Odbiór wymagany w Unity

1. Odtworzyć źródła: dziewięć produktów, kucharka, klipy, puchar, łóżka, miejsca stołówki/ogniska. Brak ma blokować etap z komunikatem.
2. Na nowym zapisie obejrzeć 05:00: pięć par w domkach, leżenie/siad/wstanie, kontakt z materacem, drzwi i dojście wszystkich do szeregu bez przenikania.
3. Sprawdzić spoczynek 10/10 przy zmianie gracza/partnera, zadany i otrzymany cios, reakcję, gardę oraz powrót do spoczynku. Odprawa nie może kasować nowego trafienia.
4. Przejść bieg 4+4+2, cztery stanowiska i autonomię partnera. Zablokowana trasa musi czekać; sprawdzić kontakty i prawdziwe wyniki.
5. Przejść trzy posiłki wszystkich osób: podanie, trzy kęsy, picie, kontakt dłoni/ust, sprzątanie i blat. Sprawdzić pauzę/wznowienie.
6. Rozegrać sparingi i 27 walk turnieju, także NPC–NPC i dogrywkę. Sprawdzić ring, liny, kontakty, miejsca 1–10, oddanie modeli i brak podwójnego zapisu.
7. Potwierdzić tablicę, kolację, nocne ognisko dziesięciu osób, przemowę, domki i następny dzień. Wznowić zapis; sprawdzić zwycięzcę na pucharze.
8. Sprawdzić rzeczywiste upomnienie trenera i brak klipu; napisy charakterów oraz zgodność istniejących nagrań.
9. Obejrzeć kamerę gruszek/bieżni/posiłku/szeregu/ogniska przy ścianach, obrocie, różnych ekranach/HUD. Przed buildem sprawdzić import, kompresję, migotanie, pamięć i wydajność. Raport nie uruchamia buildu.

## 7. Wskaźniki źródeł

Runtime w `unity-city/Assets/Oboz/`: `BraxObozTrenerDzien.cs`, `BraxObozHarmonogram.cs`, `BraxObozPlan.cs`, `BraxObozLigaWalki.cs`, `BraxObozRuchLigi.cs`, `BraxObozPosilekLigi.cs`, `BraxObozCharaktery.cs`, `BraxObozKadr.cs`.

Budowa w `unity-city/Assets/Editor/Oboz/`: `BraxObozCampusLayout.cs`, `BraxObozKuchnia.cs`, `BraxObozPucharBudowa.cs`. Źródła: `unity-tools/oboz/trophy-source.json`, `.github/workflows/oboz-unity-build.yml`.

Testy w `unity-tools/oboz/tests/`: wymienione symulacje C# i `RaceRegression.cs`, `test_oboz_spoczynek_ownership.py`, `test_oboz_posilek_ligi.py`, `test_oboz_camera_math.py`, `camera_math/Program.cs`. Eksport animacji: `unity-tools/oboz/verification/20261213/animation-validation.json`.
