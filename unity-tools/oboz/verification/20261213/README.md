# OBÓZ TRENINGOWY — przebieg tygodnia i tablica wyników

Data: 13 grudnia 2026. Gałąź docelowa: `codex/oboz-przebudowa-pbr-20261105`.
Baza prac: `df5f5043ee8a57d282333ad0a92d29fbc74b0a2d`.

## Zakres zmian

| Obszar | Zaimplementowane zachowanie |
| --- | --- |
| Obsada | Dziesięć miejsc: BRAX, NYXA, VEXA, KROV, BEAR, NINA, DANNY, BOKSER, PITBULL i AZRAK. Wewnętrzny identyfikator AZRAKA to oryginalny `DEMON`; nie jest aliasem BOSSA. BOSS nie uczestniczy w nowym obozie. |
| Spoczynek | Ten sam zatwierdzony klip Rokoko co w studio, przeniesiony na każdy z dziesięciu szkieletów. Spoczynek działa również podczas blokady sterowania, rozmowy i czytania instrukcji. |
| Ruch i ćwiczenia | 28 wspólnych klipów na osobę: lokomocja, ćwiczenia i cztery uderzenia do tarcz. Własne style walki zawodników pozostają oddzielne od ruchu obozowego. |
| Zbiórka | Coach kończy odprawę, rozdziela zadania, wywołuje uczestników i otrzymuje odpowiedzi. Dopiero potem grupa się rozchodzi. |
| Siedem dni | Dni 1–5: zadania i odpowiednio 1, 1, 2, 2, 1 sparing na zawodnika. Dni 6–7: turniej każdy z każdym, 45 par. Przed pierwszą walką turnieju gracz ogląda werdykty treningów na tablicy. |
| Postęp | Treningi, wyniki dzienne i tygodniowe, pary, rundy, rozstrzygnięcia i poprzedni obóz mają zapis. Brak próby pozostawia puste pole. Powtórne wywołanie zapisu sparingu nie dopisuje drugiego wyniku. |
| Tarcze | Cztery rzeczywiste ruchy. Każdy przycisk jest wskazany przez pełne trzy sekundy; błędne naciśnięcie nie odbiera całego pozostałego okna. Dwanaście okien tworzy serię. |
| Tor | Cztery rzeczywiste pasy i maksymalnie czterech biegaczy. Podejście na start, odliczanie, automatyczne prowadzenie po pasie, naprzemienne naciśnięcia L/P. Wynik otrzymują rzeczywiści uczestnicy danego wyścigu. |
| Bieżnia | Naciskanie L/P zamiast utrzymywania joysticka. Wolny chód wymaga spokojnego rytmu, szybsze tempo częstszych naciśnięć. Przytrzymanie przycisku i wielokrotne użycie jednej strony nie daje kolejnych kroków. |
| Instrukcje | Oddzielna karta każdej rozgrywki: sterowanie, cel, czas, zasady wyniku i zapis. Start po zamknięciu karty i zwolnieniu przycisków; obsługa pauzy i powtórki. |
| Tablica | Fizyczny model FBX z własnymi mapami PBR. Ekran 16:9, dziesięć wierszy, 30 plansz, dzienny i tygodniowy lider, historie par, wyniki rund, zwycięzca, strony i archiwum. |
| Nawigacja | Budowniczy sceny stawia tablicę z boku placu zbiórki przed przygotowaniem NavMesh. Kontroluje miejsce, podłoże i strefę podejścia; rzeczywisty raport umiejscowienia powstanie podczas składania sceny. |

## Dowody animacji i źródła

Wspólny spoczynek pochodzi z katalogu studia w wersji
`6e884d05a9de1ca0af71f1e11c6ef723c83b1dd7`:

- Plik: `TrainerCamp_Idle_fb2ab37c561a.fbx`.
- SHA-256: `fb2ab37c561a82bb921267ed47b45e84305049b2a8dcaa3216b7b8491ef9504d`.
- Zakres: 36.657303370786515–40.65628192032686 s.
- Pełny eksport i pomiar 28 × 10 = 280 klipów wykonano w Blenderze. Pomiar sprawdza między innymi rzeczywisty ruch ciała, pozycję stóp, orientację chodu i ciągłość pętli. Nie jest testem sceny Unity.

Oryginalna ósemka z Areny zachowuje 1371 natywnych wpisów animacji. BOKSER
pochodzi z oryginalnego modelu i 57 animacji. PITBULL zachowuje 43 źródłowe
animacje; cztery dodatkowe klipy odzyskiwania pozycji są jawnie przeniesione
z rzeczywistej sekwencji BRAXA na szkielet PITBULLA. Ich celem jest zgodne
połączenie upadku, lądowania, leżenia i wstawania bez odwracania całej postaci.
Razem biblioteka natywna ma 1475 wpisów, a wspólne klipy obozowe są dodatkowe.
Szczegóły pomiarów i ograniczenia zawiera osobny raport animacji w tym katalogu.

Źródłowe paczki zawodników pozostają prywatnymi zasobami pipeline. Publiczny
commit obejmuje kod odtworzenia, manifesty i kontrole, nie kopie prywatnych
paczek ani poświadczenia. `Postacie` jest draft release w tym samym
repozytorium gry; bieżący workflow pobiera je przez istniejący token repo.

## Tablica i ilustracje

Model ma sześć siatek i 15 178 trójkątów. Źródłowy ekran mierzy 4,8 × 2,7 m,
obudowa 5,12 m szerokości, całość 3,76 m wysokości. K = 1,294 dotyczy tylko
instancji w obozie. Pomiar wyeksportowanego i ponownie zaimportowanego FBX
jest w `../../tablica/model_audit.json`.

Mapy materiału są rzeczywistymi obrazami 2048 × 2048. Trzydzieści gotowych
plansz ma po 3840 × 2160. Dwadzieścia siedem ilustracji kategorii jest
wyświetlane w bocznym polu 816 × 816; oryginały mają 1254 × 1254 i nie zostały
sztucznie powiększone do 2K. Tabela i nagłówki są składane dokładnie w kodzie,
a nazwy i wyniki nakładane w grze. W bitmapach nie ma wymyślonych osiągnięć.

Jedna aktualna plansza jest utrzymywana w pamięci. Otwarcie czytelnego
podglądu prosi o mip 0; zamknięcie przywraca automatyczny dobór poziomu.
Budżet silnika może zmienić faktycznie dostępny poziom. Nie wykonywano
pomiaru VRAM, rozmiaru APK ani jakości kompresji na telefonie.

Źródło modelu, generator, specyfikacja i render Blender/Cycles znajdują się
w `../../tablica/`. Render nie jest zrzutem z działającej gry.

## Zakres potwierdzenia

Testy C# ligi, planu, wyników i biegu uruchamiają produkcyjną logikę poza
Unity. Testy kart, odprawy i tablicy używają minimalnych zastępników API
Unity. Potwierdzają przejścia stanów i dane, nie renderowanie, faktyczny
dotyk, kolizje ani zgodność całego Playera z Androidem.

Końcowa bramka: **600 testów, zero pominiętych, zero błędów**. Kontrola
zakresów C#: **378 plików, zero błędów**. Symulacja ligi: **30 tygodni,
45 par turniejowych na tydzień, 10 675 sprawdzeń**. Symulacja biegu:
**193 381 sprawdzeń** w zakresie 15–120 FPS. Te wyniki nie potwierdzają
wydajności ani obsługi dotyku na urządzeniu.

`test-results.json` zawiera rozdzielone wyniki i polecenia odtworzenia.
`source-tests.log` zachowuje całą końcową bramkę, również testy, które
wcześniej wymagały przywrócenia brakujących zależności roboczego checkoutu.
Po tej bramce poprawiono zależności czterech workflowów i wykonano
**7 testów ich regresji — PASS**. Pełny eksport Braxa odtwarza całą
dziesiątkę; izolowane pomiary drążka/tarcz zachowują węższy zakres.
Szczegóły są w `pipeline-validation.json`. Nie zmieniono wyzwalaczy ani
warunków startu. Dostęp do draftów rozszerzono tylko w pomocniczym jobie
`original-rig-exports`; nie wykonano go na runnerze.

## Pozostające ograniczenia, bez udawania testu gry

1. W tym środowisku nie ma uruchamialnego Unity Editor ani połączonego
   urządzenia Android. Nie wykonano Play Mode, importu sceny w Unity,
   przebiegu tygodnia na telefonie ani nowego APK.
2. Odprawa i odpowiedzi używają istniejących nagrań trenera, BRAXA i NYXY.
   Pozostali uczestnicy korzystają z tych banków; nie powstało osiem
   odrębnych, indywidualnie nagranych głosów. PITBULL nie ma źródłowych
   blendshape'ów twarzy, więc nie deklarujemy pełnej mimiki tej postaci.
3. NPC wykonują autonomiczny obwód obsługiwanych stanowisk. Część wyników
   rywali pochodzi z istniejącej symulacji i jest jawnie oznaczona gwiazdką
   w historii. Nie każdy złożony trening w parach jest pełną fizyczną
   inscenizacją dziesięciu zawodników.
4. Faktyczne dojście NPC, ustawienie tablicy w wygenerowanej scenie, kontakt
   uderzeń i czytelność UI w ruchu wymagają próby w Unity i na telefonie.
   Zablokowana ścieżka nie jest traktowana jak wykonane zadanie.
5. Zmienione modele i źródła muszą przejść normalne odtworzenie i składanie
   sceny podczas przyszłego autoryzowanego buildu. Stary APK nie otrzymuje
   nowych zmian przez sam zapis kodu na GitHubie.

Nie uruchomiono workflow_dispatch, Unity Player build ani publikacji APK
w ramach tego zadania.
