# Obóz — przegląd stanowisk i animacji, 3 grudnia 2026

Przegląd źródeł gałęzi Obozu, geometrii stanowisk, dostępnych wejść gracza i nazw klipów w archiwach. Bez uruchamiania Unity i APK. „W kodzie” oznacza podpiętą interakcję. „Kandydat” oznacza znaleziony klip lub konkretny materiał do pozyskania. Kandydat wymaga sprawdzenia ruchu na Braxie lub Nyxie.

## Materiał źródłowy

- Dane Areny v271, wykorzystywane przez aktualny import Obozu. Kod rozgrywki wskazuje akcje, a pliki z ruchem Braxa i Nyxy są odtwarzane z artefaktu lub paczki podczas przygotowania projektu. Kontrola kodu nie zastępuje wglądu w pozę i kontakt.
- Archiwa właściciela: „animacje pozycja A.zip” (118 FBX), „pozycja T animacje.zip” (119 FBX), „BRAXHORN_ANIMACJE_03_RUCH.zip” oraz cztery paczki „BRAXHORN_ANIMACJE_04_DODATKI”. Sprawdzono spisy plików pod kątem ćwiczeń i integralność paczek A i T.
- Brax i Nyxa mają pozę A według właściciela. Przy retargetingu zachować ich pozę wiązania i długości kości. Dopasować do niej orientację szkieletu klipu. Paczka A lub T opisuje źródło klipu. O dopasowaniu decyduje rzeczywista poza, osie i kontakt na modelu docelowym.

## Stanowiska z działającą ścieżką w kodzie

| Stanowisko | Animacja | Ścieżka i warunek sprawdzenia w grze |
| --- | --- | --- |
| Worki na placu i w siłowni | Cios, kopnięcia i `COMBO` Braxa z Areny | Zdarzenie klatki trafienia uruchamia impuls worka, jeśli worek jest przed graczem i w zasięgu. Plan liczy także trafienia combo. Przywrócono przycisk Combo przy workach dla gracza mobilnego. Do obejrzenia z przodu i boku: zasięg pięści i stopy, brak punktu poza workiem. |
| Tarcze | `LIGHT_PUNCH`, `DOUBLE_PUNCH`, `COMBO`, `HEAVY_KICK`, `LIGHT_KICK` z Areny. Nyxa ustawia ręce według danych kontaktu | Przycisk „Uderz” pojawia się, gdy Nyxa ustawi tarczę. Przejrzeć wszystkie pięć wariantów, zwłaszcza końcową fazę haka z klipu COMBO i prawy cios wyjęty z DOUBLE_PUNCH. Zaliczenie opiera się na wpisanej klatce kontaktu. Nagrać chwyt Nyxy, komplet przejść i powrót tarcz na stojak. |
| Wahadło uników | Cios z Areny i `LEAN`, przypisany do „Unik”. `Dodging.fbx` z A jako kandydat, gdy zakres istniejącego klipu okaże się niewystarczający | Zdarzenie ciosu plus zasięg dłoni wprawiają gruszkę w ruch. Głowa Braxa przy gruszce daje informację o trafieniu. Obejrzeć kontakt z ręką, kilka przejść wahadła, unik, wygaśnięcie i ponowne rozpędzenie. |
| Trening, sparing i turniej w ringu lub klatce | Istniejący zestaw Brax–Nyxa z Areny | Testować trzy wejścia osobno. Sprawdzić ruch, obronę, reakcje, zakończenie i oddanie kamery po wyjściu. Trening z Nyxą zasila plan techniki. |
| Bieg kondycyjny | `ADVENTURE_WALK`, `ENTRY_RUN` i zapasowe akcje Areny | Dystans bierze się z lokomocji. Jest częścią planu dnia. Osobna konkurencja 100 m wymaga własnych zasad startu i mety. |

## Ćwiczenia wymagające przygotowania

| Stanowisko | Dobór klipu lub brak | Jak aktywować i zaliczać |
| --- | --- | --- |
| Sprint 100 m | A: `Crouched To Sprinting.fbx` na start, `Standing Sprint Forward.fbx` jako alternatywa startu z pozycji stojącej. Do próby ciągłego biegu `ENTRY_RUN` lub T: `Fast Run.fbx`. | Podejście do trenera, zajęcie torów, gwizdek, pomiar od sygnału, falstart i wyjście z toru, wynik po przecięciu mety. Cztery tory w scenie mają po 100 m przed skalą K. Potrzebna logika konkurencji i zawodników na torach. |
| Rozgrzewka i mobilność | A: `Warming Up.fbx`. Paczka ruchu: `JumpingJacks_HUMANIK_TF1_31b41bc.fbx`, `JogginginPlace_HUMANIK_769_268ee4b.fbx`. | Trener pokazuje ruch, Brax wykonuje serię do końca. Zaliczenie z pełnej fazy ruchu lub ukończenia odcinka rozgrzewkowego. |
| Skoki na skrzynie | A: `Jump.fbx`; T: `Big Jump.fbx`; zasób ruchu: `Jumping_Up_7d6cbe5.anim` do obejrzenia | Jedna akcja skoku. Zaliczenie po lądowaniu obiema stopami na właściwej górnej powierzchni. Wysokość i długość skoku muszą odpowiadać realnej skrzyni. |
| Drabinka i płotki | A: `Short Step Forward.fbx`, `Short Left Side Step.fbx`, `Jump.fbx` jako kandydaci. Brak potwierdzonego klipu do pełnego przebiegu drabinki i pokonania płotka. | Liczyć kolejne pola i przeszkody w kierunku biegu. Kontakt z płotkiem nie daje zaliczenia czystego skoku. |
| Skakanka | Paczka ruchu: `Jump_Rope_HUMANIK_WHS_cbaeaf8.fbx`. | Linka obraca się w rytmie nadgarstków, oba końce w dłoniach. Policzyć przeskok dopiero po przejściu linki pod stopami i lądowaniu. |
| Stanowisko „Gruszki” | T: `Speedbag.fbx` dla gruszki pod deską. Gruszki na gumach mogą użyć pojedynczych ciosów Areny. | Rozdzielić gruszkę szybkościową, gruszki na gumach i wahadło. Wynik z kontaktu ręki z danym sprzętem. Obecna funkcja uników jest podpięta do wahadła. |
| Wspinaczka po linie | Kandydat z zewnątrz: Mixamo `Climbing A Rope With Hands And Feet`. Potrzebne też wejście w chwyt i zejście na matę. | Jedna akcja na przechwyt. Zaliczać ruch w górę przy zachowanym chwycie i pracy nóg. Sprawdzić chwyt, brak przenikania i pełne zejście. Wadliwa wersja oparta na pozie walki jest wyłączona. |
| Drążki | Kandydat: pełny zwis i standardowe podciągnięcie z pakietu `Sport Gym Fitness Workout animations Pull-Up Bar`. | Ustalić dwa punkty chwytu na poprzeczce. Zaliczyć po podciągnięciu i powrocie do zwisu. Sprawdzić oba nadgarstki w całym ruchu. |
| Poręcze | Poszukać klipu `Parallel Bar Dip` ze stabilnym podparciem i pełnym wyprostem. | Obie dłonie trzymają uchwyty. Zaliczyć opuszczenie i powrót do podporu. |
| Stopnie treningowe | A: `Short Step Forward.fbx` do podejścia. Potrzebny klip wejścia na stopień i zejścia. | Zaliczać postawienie stopy na blacie i powrót na ziemię. |
| Pchanie sań | Potrzebny klip `Sled Push` z dłoniami na uchwytach. | Sanie ruszają wzdłuż toru po przejęciu uchwytów. Wynik z przesunięcia obiektu. |
| Opony do przewracania | Potrzebny klip `Tire Flip` z podjęciem ciężaru i puszczeniem. | Opona ma obrócić się i spocząć na drugiej stronie. |
| Liny treningowe | Potrzebny klip `Battle Rope Alternating Waves` i dwie rozwinięte, zamocowane liny. Na placu są zwoje. | Ruch ręki wysyła falę po przypisanej linie. Zaliczyć pełny cykl naprzemienny. |
| Noszenie bali i worków | Oddzielne ruchy chwytu, podnoszenia, marszu z ciężarem i odkładania, odpowiednie dla każdego przedmiotu. | Ukończenie odcinka i odłożenie sprzętu w strefie. Sprawdzić chwyt i kolizję obiektu z postacią. |
| Przeciąganie liny | Potrzebny klip `Tug of War` dla obu stron i wspólne punkty chwytu. | Wynik z przeciągnięcia środkowego znacznika przez linię. |

## Próba każdej animacji

1. Zweryfikować źródło i wersję klipu. Zastosować na modelu z docelową pozą wiązania.
2. Obejrzeć pozycję początkową, cały ruch i wyjście z ćwiczenia. W ujęciu z boku i z przodu widać dłonie, łokcie, stopy i sprzęt.
3. Sprawdzić kontakt, orientację dłoni, brak szarpania i samokolizji. Sprawdzić też złe wejście: nieukończony ruch, chybienie, wyjście ze stanowiska lub przerwanie ćwiczenia.
4. Do akceptacji przygotować film każdego właściwego ćwiczenia przed włączeniem go do planu dnia.

Źródła kandydatów: [Adobe Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html), [nazwa klipu wspinaczki w indeksie](https://cdn-avatars.qwak.ai/datasets/Linzhan/Mixamo-Animations-Characters/viewer/animations/train?p=2), [katalog ćwiczeń na drążku](https://www.fab.com/listings/8e445726-06fd-4bc4-beb8-e57c7f05f96b).
