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
| TRENER | Surowy, wymagający; ucina wymówki i ocenia wykonanie. |
| KUCHARKA | Ciepła, stanowcza; pilnuje spokojnego posiłku i porządku. |
| Ochroniarz `ochrona_56f0f236` | Spokojny formalista, mówi krótko i pilnuje przejścia. |
| Ochroniarz `ochrona_1c96d333` | Czujny, rozmowny, rozładowuje napięcie suchym humorem. |

Charakter należy do stabilnego ID: wybranie zawodnika jako playera zachowuje jego wypowiedzi i reakcje, bez przejmowania ręcznego sterowania. Parametry tempa, ryzyka i dyscypliny kierują decyzjami strony prowadzonej przez AI. Po dodatkowym poleceniu właściciela podłączono brakujące reakcje przed walką, po wygranej, porażce i remisie oraz przy posiłkach; personel ma odrębne profile, a obaj istniejący ochroniarze własne interakcje. Odprawa rozróżnia trening i turniej. Nowe kwestie są **tekstowe**; audio używa istniejących nagrań, dodatkowe postacie banków BRAX/NYXA. Nie powstało dziesięć nowych głosów. Pełna macierz i dowody: [BRAXHORN_CAMP_CHARAKTERY_20261213.md](BRAXHORN_CAMP_CHARAKTERY_20261213.md).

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
| Karta podczas wspólnych posiłków | Usunięto pomijanie karty przy posiłkach z planu. Gracz wybiera danie i napój z tej samej karty zdjęć; widzi własne imię oraz śniadanie/obiad/kolację. Potwierdzenie zamraża wybór i przekazuje go do normalnej kolejki kucharki. Oczekiwanie na wybór gracza nie zatrzymuje podawania i sprzątania NPC. Zamkniętą kartę można ponownie otworzyć. Pauza zachowuje wybór, ukończone zapisane posiłki nie są zaliczane ponownie; niezrealizowany posiłek po ponownym uruchomieniu wymaga nowego wyboru. |
| Rzeczywista kucharka | Dostępny lokalnie `Chef_Female_01.fbx`: 544 192 B, zgodny SHA-256 z przypiętym źródłem Rocketbox. Oba klipy stania/chodzenia są zgodne z manifestem; model ma wszystkie wymagane kości podawania i cztery zdekodowane mapy 2048×2048. Zastępczy NPC nie jest potrzebny z powodu braku źródła. Widoczna postać i podawanie nadal wymagają Unity. Dowód: `unity-tools/oboz/verification/20261213/chef-source-validation.json`. |
| Nakrycia | Sześć statycznych nakryć czasowo ukrywane i przywracane; oryginalny widelec odzyskiwany przed usunięciem tacy. Brak miniatury nie usuwa modelu. |
| Dziewięć modeli menu | Odnaleziono oryginalny ZIP użytkownika: pięć dań, cztery napoje, duplikaty oraz dwa warianty wody. Oryginały mają BaseColor 4K. Dokładna przetworzona paczka `menu.tar.gz` nadal wymaga standardowego restore w CI; oryginalne GLB nie są z nią identyczne. Inspektor porównuje 18 hashów, geometrię, UV i rzeczywiste mapy. Brak modeli jawnie blokuje posiłek i zaliczenie. [Dowody źródeł i jakości](BRAXHORN_CAMP_ZRODLA_POSILKOW_20261213.md). |
| Jakość tekstur i miniaturek | Naprawiono konflikt wspólnego presetu Androida z obozem: aktywna scena rejestruje pełne tekstury, bez kolejnych zmian 0→1→0. Dziewięć PNG karty jest importowanych jako sRGB bez zmiany pikseli. Nie dowodzi to 2K wewnątrz przetworzonych GLB; wymiary sprawdza osobny inspektor. |
| Tablica/zapis | Zadania, posiłki, pary, wyniki zakończonych walk, potwierdzenie dnia, ognisko i poprzedni obóz zapisują się bez podwójnego zaliczania. Wznowienie w środku rundy nie zostało potwierdzone. Starszy rozpoczęty turniej zachowuje historyczny format; nowy używa grup. |
| Puchar właściciela | Oryginalny GLB i podgląd z SHA-256. Źródło **0,7082 m**, postument **0,90 m**, pozycja **(50,4; 0,15; −62)** przed K=1,294. Podparcie na rzeczywistym blacie, przód rzeźby byka, podświetlenie, podpis zwycięzcy, podgląd. Prywatny draft `oboz-owner-remodel-20261105`, asset `876184862`, **11 672 140 B**, zgodny digest i `draft=true`. |
| Kamera | Osiem narożników obrysu, rezerwa HUD, łagodny dystans i ograniczony obrót. Kolizje uwzględniają warstwę 29 oraz near plane; minimum dystansu nie wypycha przez ścianę. |
| Gruszki/bieżnia | Obrys całej konstrukcji, zakres ruchu i zawodnik; wolny obszar rzeczywistego GUI bieżni. Bez zmiany FOV/modeli. Za ciasne sprawdzane pozycje dają jawny brak miejsca; pełny kadr we wszystkich wnętrzach nie jest zagwarantowany. |

## 5. Wykonane dowody

Poniższy pełny przebieg 620 testów dotyczy zapisanej bazy `02a64143`. Dodatkowe kontrole nowego zakresu opisano osobno; końcowy raport JSON rozróżnia te przebiegi.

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

Dodatkowo po rozszerzeniu charakterów wykonano **1467 sprawdzeń** rzeczywistej logiki C# dialogu i tożsamości, **54 sprawdzenia** obu produkcyjnych kontrolerów mip oraz **13 testów** inspektora źródeł menu. Zastępniki Unity w tych testach nie potwierdzają kompilacji silnika, obrazu ani użycia pamięci. Przegląd podłączeń walk, posiłków i wejść sprawdził jednorazowe zdarzenia, pauzę oraz zwrot modeli; nie zastępuje nawigacji w scenie.

**Poprzedni przebieg zapisany w `6353edec`: PASS — 635 testów w 72,919 s oraz 2 dodatkowe testy kontraktu; 0 błędów, 0 porażek i 0 pominięć.** Nowy workflow: 22 kroki YAML, 14 treści Bash i 3 fragmenty Python sprawdzone składniowo. Kontrola wykryła i usunęła niezgodny pin Pillow oraz zbyt wąskie założenie testu o sparse checkout; pełny checkout spełnia wymóg dostarczenia całego katalogu. Zmieniony test nadal wymaga pełnego katalogu obozu przy sparse. Szczegóły i hash logu znajdują się w `BRAXHORN_CAMP_WERYFIKACJA_20261213.json`.

**Końcowy przebieg po poprawce karty wspólnych posiłków: PASS — 636 testów w 74,446 s oraz 2 dodatkowe testy kontraktu; 0 błędów, 0 porażek i 0 pominięć.** Obejmuje 699 sprawdzeń produkcyjnych `BraxObozKarta` i `BraxObozPosilekLigi`: wszystkie 10 tożsamości gracza, trzy posiłki, wybór na zdjęciowej karcie, zapis wyboru dla kucharki, obsługę NPC bez zamówienia gracza, ręczne jedzenie/picie, pauzę i wznowienie. Parser wszystkich 413 obecnych śledzonych plików C# w `Assets` wykazał 0 błędów składni. Osobno sprawdzono fizyczne źródła kucharki i sygnatury nowo użytych API odczytu meshy w oficjalnej dokumentacji Unity 6000.0. Żaden z tych wyników nie stanowi kompilacji ani renderu Unity.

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

Istniejący ręczny `oboz-life-review.yml` otrzymuje aktualny `BraxObozDayReview.Run`, ponieważ stary test wymagał już nieistniejącego `BraxObozTrainingRoutine` i poprzedniej obsady. Nowa próba używa tych samych wejść co UI — chodzenia, rytmu, ćwiczeń, jedzenia, picia, walki i tablicy — i obserwuje wyniki produkcyjnych kontrolerów. Nie wpisuje zaliczeń ani wyników. Zakres dnia i całego tygodnia są oddzielne; brak ukończenia ma status `incomplete`/`failed`. Kompilacja, Play Mode, kamera świata, HUD i telefon pozostają odrębnymi dowodami. Workflow nie tworzy APK.

**Ta próba nie została uruchomiona.** Po osobnym pytaniu właściciel odpowiedział „Dobra […] Zobaczymy jak to działa, tak?”. Przyjęto to jako zgodę na jedną przygotowaną próbę `week`, bez APK, i poinformowano go o tym w rozmowie. Następnie wykryto konkretny problem uruchomienia: workflow `oboz-life-review.yml` nie istnieje na domyślnej gałęzi `main`, więc w Actions brakuje przycisku „Run workflow”. Historyczny stan `active` nie dowodzi obecności pliku na main. Odczyt main: `ba517b77a1bfe314ea92ee94625166c0f1689218`; jego istniejący wpis `oboz-unity-build.yml` jest inną rejestracją i nie uruchamia tej próby na naszej gałęzi.

Przygotowano [draft PR #35](https://github.com/wawerpatryk89-sketch/braxhorn-city/pull/35): **jeden plik, 28 dodanych linii** rejestracji ręcznej próby, według już istniejącego wzorca repozytorium. Na main ten wpis tylko zgłasza wybór gałęzi Obozu i kończy się błędem; nie ma checkoutu, Unity, sekretów ani APK. Parser YAML i Bash przechodzą. **PR nie jest scalony, main pozostaje bez zmian.** Projektowa zasada „Nigdy main” wymaga jednorazowego wyjątku właściciela wyłącznie dla tej rejestracji. Nie usunięto ani nie poszerzono bramek istniejących buildów. Po zgodzie właściwa próba ma działać na dokładnym SHA gałęzi Obozu.

Limity workflow: cały job 240 min, Unity 205 min, sam scenariusz do 180 min; to limity, nie przewidywany czas wykonania.

### Zakres audytu przed ewentualnym uruchomieniem

| Obszar | Dowód i pozostała granica |
| --- | --- |
| Kod i powiązania | Parser 413 C#, pełny strict runner 636+2, porównanie wywołań z istniejącymi API, unikalne GUID obu nowych skryptów. Bez kompilacji silnika. |
| Dane, modele i import | Profile mają stałe ID. Oryginały modeli, geometria, UV i skala nie były podmieniane. Menu: odzyskany oryginał, inspektor integralności i map, poprawka sRGB miniaturek. Wymiary przetworzonego menu i jego import pozostają niepotwierdzone. |
| Tekstury i pamięć | Usunięta walka dwóch kontrolerów o mip; inne sceny zachowują dotychczasowe zachowanie. Pozostaje pojedyncze przejście po starcie Androida; RAM/GPU/telefon wymagają pomiaru. |
| Migotanie i rysowanie | Źródłowe testy geometrii oraz matematyki kadru przechodzą. Przygotowany pomiar produkcyjnej kamery obejmuje warstwę 29, near plane, głowę/dłonie/stopy i pełny obrys sprzętu. Brak wyniku renderowania, cieni, LOD i widoczności na telefonie. |
| Rozgrywka | Logika harmonogramu, wyników, tożsamości, dialogu i wejść jest sprawdzona poza Unity. Przygotowana próba musi rzeczywiście przejść trasy, posiłki, zadania, walki, tablicę, ognisko i sen; nie wolno uznać samej obecności sceny za zaliczenie. |

## 7. Wskaźniki źródeł

Runtime w `unity-city/Assets/Oboz/`: `BraxObozTrenerDzien.cs`, `BraxObozHarmonogram.cs`, `BraxObozPlan.cs`, `BraxObozLigaWalki.cs`, `BraxObozRuchLigi.cs`, `BraxObozPosilekLigi.cs`, `BraxObozCharaktery.cs`, `BraxObozKadr.cs`.

Budowa w `unity-city/Assets/Editor/Oboz/`: `BraxObozCampusLayout.cs`, `BraxObozKuchnia.cs`, `BraxObozPucharBudowa.cs`. Źródła: `unity-tools/oboz/trophy-source.json`, `.github/workflows/oboz-unity-build.yml`.

Testy w `unity-tools/oboz/tests/`: wymienione symulacje C# i `RaceRegression.cs`, `test_oboz_spoczynek_ownership.py`, `test_oboz_posilek_ligi.py`, `test_oboz_camera_math.py`, `camera_math/Program.cs`. Eksport animacji: `unity-tools/oboz/verification/20261213/animation-validation.json`.
