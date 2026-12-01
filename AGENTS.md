# BRAXHORN CITY — GLOBALNY STANDARD POSTACI I ANIMACJI (v1.0, 2026-12-01)

OBOWIĄZUJE każdego wykonawcę (GPT, Codex, Claude i człowieka) tworzącego, poprawiającego lub importującego postacie. Przed pracą na dowolnej gałęzi odczytaj aktualną wersję tego dokumentu z main. Nie ustalaj ponownie zakresu ani nie zastępuj go własną listą. Zmiany standardu tylko po akceptacji właściciela projektu.

## 1. Wspólna baza każdej standardowej postaci gry (CITY)

Każdy poniższy ruch ma być dostępny jako osobny klip lub jasno wskazany stan/warstwa animacji. Nie wolno pomijać pozycji tylko dlatego, że inny wykonawca ich nie uwzględnił.
- CITY_IDLE: naturalna pozycja spoczynkowa, oddech, drobne ruchy ciała (nie garda).
- CITY_WALK: naturalny chód do przodu, praca rąk i bioder; kobiety — kobiecy chód.
- CITY_RUN: bieg, CITY_SPRINT: szybki bieg, CITY_JUMP: skok i lądowanie. Obrót/zmiana kierunku i płynne przejścia ruchu.
- CITY_SIT_DOWN, CITY_SIT_IDLE, CITY_STAND_UP: siadanie, siedzenie, wstawanie z krzesła/sofy.
- CAR_ENTER, CAR_DRIVE, CAR_EXIT: wsiadanie, siedzenie za kierownicą/prowadzenie, wysiadanie; pozycja pasażera i kontakt z pojazdem.
- DRINK_BOTTLE: chwyt, picie z butelki i opuszczenie ręki.
- TALK: naturalna rozmowa z subtelną gestykulacją, ruch głowy, usta/szczęka.
- GESTURE_WAVE: powitanie/machanie; GESTURE_POINT: wskazywanie; GESTURE_NOD: potakiwanie; GESTURE_SHAKE_HEAD: przeczenie; GESTURE_JOY: radość; GESTURE_ANGER: złość. Gesty mają być dostępne niezależnie, nie tylko zaszyte w rozmowie.
- FACE_BLINK: naturalne mruganie; FACE_TALK: otwieranie i zamykanie ust; FACE_EMOTION: mimika radości, złości i reakcji. Ruch oczu i głowy. Uzębienie górne/dolne, język i wnętrze ust dopasowane do anatomii. Żadnych podwójnych konturów ani wystających zębów przy zamkniętych ustach.

## 2. Każdy zawodnik/zawodniczka ligi: pełny zestaw ARENA + cała baza CITY

| Funkcja | Wymaganie |
|---|---|
| ATTACK_01–06 | DOKŁADNIE 6 podstawowych ataków z odrębnymi ruchami, według standardu ARENA; żadnego samowolnego zwiększania do 10 ani redukowania |
| COMBO | Osobna płynna kombinacja |
| SUPER_COMBO | Osobna szybka, ciągła sekwencja ataków, bez pauz, resetowania gardy i przypadkowego upadku atakującego |
| FIGHT_IDLE, BLOCK, LEAN/EVADE | Garda, bloki góry i korpusu, uniki; wszystkie funkcje obrony jak w Arenie |
| WALK_FORWARD, WALK_BACK, APPROACH | Przemieszczanie bojowe, podejście, cofanie; nie zastępują normalnego chodu CITY |
| HIT_HEAD, HIT_BODY | Reakcje na trafienie głowy i korpusu, odpowiednie reakcje kierunkowe i mocne trafienia |
| PUSH/RECOIL | Odepchnięcie/odrzut i reakcja na odrzut |
| LAUNCH, AIRBORNE, LAND | Odlot w powietrzu po mocnym ciosie, faza lotu, lądowanie; nie zwykłe zataczanie się |
| FALL, DOWN, GETUP | Powalenie, leżenie, wstawanie z ziemi |
| THROW_ATTACKER, THROW_VICTIM | Chwyt/rzut/obalenie i sparowana reakcja przeciwnika, ucieczka z chwytu zgodnie z Areną |
| KO, KO_HOLD | Nokaut i pozostanie na ziemi |
| VICTORY, DEFEAT | Osobne gesty zwycięstwa i porażki |
| WARMUP/ENTRANCE | Rozgrzewka i prezentacja/wyjście zgodnie z funkcjami Areny |

Nazwy powyżej to stabilne identyfikatory funkcji kontrolnej, nie nakaz masowego zmieniania istniejących nazw assetów. Mapuj je do rzeczywistych stanów i klipów. Zachowaj wszystkie pozostałe funkcje istniejącego standardu Areny, również jeżeli są realizowane kodem/warstwą, a nie osobnym FBX. Nie wymuszaj arbitralnej sumy 38, 42 czy 45 klipów: liczba podstawowych ataków jest stała (6), cała reszta ma być kompletna funkcjonalnie. Zestaw źródłowy może mieć więcej klipów, ale nie wolno mylić źródeł z gotowymi animacjami.

## 3. Różnorodność i role
- Każdy zawodnik ma własny styl. Szczególnie ciosy rękami: korzystaj z całej dostępnej biblioteki; nie kopiuj sześciu ataków ani choreografii kombinacji innych zawodników. Zwykłe wspólne ruchy funkcjonalne mogą korzystać ze wspólnych źródeł.
- Dodatkowe ruchy życia w mieście według roli: motor/skuter/hulajnoga, pływanie, leżenie/spanie, taniec, nalewanie/picie, obsługa stanowisk itp., zgodnie z przeznaczeniem postaci. Nie usuwaj wymagań przypisanych do roli.
- Wyjątki wynikające z roli lub anatomii (np. dziecko nie prowadzi samochodu; AT nie prowadzi busa) muszą być zapisane jawnie. Brak klipu nie jest sam w sobie uzasadnieniem wyjątku.
- Nie modyfikuj wyglądu, zatwierdzonych tekstur, modelu ani zaakceptowanych ruchów bez zgody. Pracuj na kopii, retargetuj na właściwy szkielet.

## 4. Kontrola jakości, dowody i odbiór
1. Sprawdź identyfikator modelu i sumę SHA-256 w rejestrze, aby nie dublować pracy.
2. Wypełnij listę wszystkich wymaganych funkcji: nazwa rzeczywistego klipu/stanu, źródło, wersja, status (BRAK / PRZYGOTOWANE / QA / AKCEPTACJA / UNITY PASS / N/D z uzasadnieniem). Puste pola = brak potwierdzenia.
3. Sprawdź nadgarstki, palce, barki, łokcie, kolana, stopy, kontakt z podłożem, przenikanie siatki, root motion, tempo, zapętlenie i przejścia. W rzutach sprawdź oba modele i synchronizację; przy odrzucie pełną fazę lotu i lądowania. W rozmowie naturalne subtelne ruchy, nie sztywne machanie rękami. Mruganie po krzywiźnie oka, bez podwójnych powiek.
4. Renderuj rzeczywisty animowany model, nie obraz wygenerowany AI: pełna postać w dużym kadrze, zbliżenia dłoni/twarzy tam gdzie potrzebne; jeden zbiorczy przegląd ciała, wyraźne COMBO i SUPER COMBO oraz osobny podgląd rozmowy i mimiki. Filmy do akceptacji, nie do końcowego ZIP.
5. Nie nazywaj postaci gotową na podstawie samej liczby klipów. Sprawdź eksport FBX, tekstury, integralność ZIP; wykonaj import i test stanów w Unity przed deklaracją gotowości do gry. Lip-sync z głosem testuj, gdy dostępny jest docelowy dialog; brak testu ujawnij.
6. Po akceptacji: 1 ZIP = 1 postać, model FBX + tekstury + wszystkie potrzebne animacje (w modelu lub osobno) oraz manifest mapowania stanów. Bez filmów. Aktualizuj rejestr: identyfikator/hash, wersja, kompletność, dowody, akceptacja, test Unity, lokalizacja paczki. Nie nadpisuj wcześniejszej zatwierdzonej paczki bez zgody.
7. Nie uruchamiaj buildu APK ani nie modyfikuj innych postaci w ramach zadania bez polecenia. Braki zgłaszaj wprost; nie obiecuj wykonania w tle.

Źródło standardu walki: repozytorium wawerpatryk89-sketch/braxhorn-arena, docs/six-attacks-20261011.md oraz scripts/audit-fighter-packages.mjs. Wymagania CITY i SUPER COMBO: polecenia właściciela projektu. Niniejszy dokument ujednolica zakres, nie potwierdza ukończenia żadnej istniejącej postaci.
