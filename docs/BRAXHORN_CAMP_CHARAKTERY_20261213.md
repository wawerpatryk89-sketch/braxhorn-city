# BRAXHORN CAMP — charaktery zawodników i personelu

Stan prac z 13.12.2026 na gałęzi `codex/oboz-pobudka-0500-20261213`, po bazie `02a64143`. Dokument dotyczy kodu i testów poza Unity. Nie potwierdza jeszcze obrazu sceny, odsłuchu ani kontaktu modeli w grze.

## Tożsamość pozostaje przy postaci

Każda z dziesięciu postaci ma jeden profil przypisany do stabilnego ID, niezależnie od tego, czy jest obecnie graczem, partnerem, rywalem czy samodzielnym NPC. `Dla(int)` odczytuje ID składu, a `Dla(string)` ten sam obiekt profilu. Wybór postaci nie kopiuje charakteru BRAXA na nowego gracza. Nieznane ID jest odrzucane; nie otrzymuje ogólnego zastępczego charakteru.

Wypowiedzi wybranego gracza używają jego tożsamości. System dialogu nie przemieszcza go, nie wybiera za niego ciosów i nie przejmuje ręcznego sterowania. Parametry taktyczne są wykorzystywane przez `BraxObozAiWalki` dla strony prowadzonej przez AI.

## Macierz dziesięciu zawodników

Z/D/R oznacza zaczepność, dyscyplinę i ryzyko w zakresie 0–1. Są to parametry decyzji, nie procent szansy zwycięstwa. Każda kombinacja jest inna.

| Widoczna postać / stałe ID | Charakter | Z / D / R | Przykład reakcji na porażkę |
| --- | --- | --- | --- |
| BRAX / `BRAX` | Pewny siebie lider, mobilizuje grupę | 0,55 / 0,88 / 0,58 | „Dzisiaj byłeś lepszy. Wiem, co poprawić.” |
| NYXA / `NYXA` | Zdyscyplinowana, bezpośrednia i cięta | 0,43 / 0,98 / 0,38 | „Ten błąd więcej nie przejdzie.” |
| VEXA / `VEXA` | Prowokuje, lubi rywalizację i riposty | 0,95 / 0,68 / 0,78 | „Dobra. Ten rewanż już mam na liście.” |
| KROV / `KROV` | Małomówny, surowy, naciska w walce | 0,70 / 0,89 / 0,72 | „Zapamiętam tę rundę.” |
| MIŚ / `BEAR` | Spokojny siłacz, rozładowuje napięcie humorem | 0,22 / 0,80 / 0,35 | „No dobra, tę rundę oddaję. Następnej pilnuję.” |
| NINA / `NINA` | Ambitna, ceni wyniki i dokładną technikę | 0,34 / 0,94 / 0,44 | „Przeanalizuję każdą straconą rundę.” |
| DANNY / `DANNY` | Gadatliwy showman, lubi uwagę i dowcipy | 0,76 / 0,64 / 0,83 | „No dobra. Występ do poprawki, trenerze.” |
| BOKSER / `BOKSER` | Rzeczowy profesjonalista, ceni kontrolę | 0,16 / 0,99 / 0,27 | „Zbyt późna reakcja. Poprawię ją.” |
| PITBULL / `PITBULL` | Porywczy, zaczepny, szybko podnosi tempo | 0,98 / 0,58 / 0,95 | „Chcę rewanżu. Ale najpierw poprawię ten błąd.” |
| AZRAK / `DEMON` | Opanowany, onieśmielający, mówi krótko | 0,62 / 0,92 / 0,65 | „Jeszcze nie koniec pracy.” |

Produkcja korzysta ze wspólnych, testowalnych właściwości profilu: tempo podejścia, próg uniku i gardy, czas gardy, wybór rzutu/mocnego ciosu, preferencja uniku/odskoku i kombinacji oraz oczekiwanie po akcji. Przykładowo PITBULL ma parametr tempa 1,786 i turniejowego oczekiwania 0,2914 s; BOKSER odpowiednio 1,212 i 0,5743 s. To wartości wejściowe AI — animacja, dystans, energia, reakcje i kolizje nadal ograniczają wykonanie. Same współczynniki dotychczasowego AI zachowano, przenosząc ich obliczenia do profilu.

## Macierz istniejącego personelu

Generator ma cztery typowane instancje personelu: trenera, kucharkę i dwóch odrębnych ochroniarzy. Ochroniarz powstaje tylko wtedy, gdy są jego oryginalne źródła i miejsce przy bramie. Brak modelu nie tworzy zastępczej postaci. Nie znaleziono tworzonego lekarza ani recepcjonisty; sam punkt medyczny jest obiektem usługowym, nie nowym NPC.

| ID / istniejący model | Charakter | Rzeczywiste użycie |
| --- | --- | --- |
| `TRENER` / dotychczasowy trener | Surowy, wymagający; chwali wykonanie, ucina wymówki | Własny tekst pobudki, przydziału, nocnego podsumowania i upomnienia po rzeczywistym trafieniu. Istniejące nagrania pozostają. |
| `KUCHARKA` / `Chef_Female_01` | Ciepła i stanowcza; pilnuje porządku oraz spokojnego posiłku | Własne zwroty przy faktycznym podaniu i odebraniu naczyń. Odpowiada konkretny obsłużony zawodnik. |
| `ochrona_56f0f236` / oryginalny model tego ID | Spokojny formalista, mówi krótko, pilnuje przejścia | Osobne powitanie w interakcji przy bramie; przerwa przed kolejną rozmową 67,2 s aktywnego czasu. |
| `ochrona_1c96d333` / oryginalny model tego ID | Czujny i rozmowny, łagodzi napięcie suchym humorem | Inne powitanie w interakcji przy bramie; przerwa 53,2 s aktywnego czasu. |

Ochroniarze używają istniejącego rejestru `IBraxInterakcja`. Interakcja wymaga bliskości, wolnej kolejki, widoczności bez ściany, braku pauzy i sceny przejmującej gracza. Gracz sam wybiera rozmowę. Nie zmieniono modeli, materiałów, skali, animacji ani stanowisk ochroniarzy. Personel nie dostaje miejsca w lidze ani sterownika walki zawodnika.

## Zdarzenia podłączone do produkcji

| Zdarzenie | Właściciel i efekt |
| --- | --- |
| Pobudka | `Rozmowy.Pobudka`: dwa istniejące nagrania trenera, jego tekst i dziesięć odmiennych odpowiedzi. Start zbiórki może przerwać niedokończone odpowiedzi; dialog nie zatrzymuje wstawania/dojścia. |
| Przydział | Dni 1–5 używają `Przydzial`, dni 6–7 `PrzydzialTurnieju`. Postać nie mówi o pięciu zadaniach i dwóch sparingach podczas turnieju. Rzeczywisty opis zadania pozostaje oddzielnym podpisem. |
| Zaczepka i odpowiedź | Obecna rozmowa bliskiej, wolnej pary; tekst obu uczestników i odstęp zależą od ich tożsamości. |
| Przed walką | `PrzedWalka(a,b)` po faktycznym uruchomieniu pierwszej rundy NPC albo po starcie walki gracza/rewanżu. Dwa różne teksty przypisane do uczestników. |
| Wygrana, porażka, remis | `WynikWalki(a,b,wynik)` po zakończeniu meczu; wynik −1/0/1 oznacza remis/A/B. Obie strony otrzymują właściwy kontekst. Tożsamość wybranego gracza jest zachowana w danych meczu. |
| Podanie i sprzątanie | `Personel("KUCHARKA",...)` po `Podano`/`Odebrano`. Odpowiedź osoby przy danym miejscu jest unikalna także wtedy, gdy tą osobą steruje gracz. |
| Nocne ognisko | Dotychczasowe nagrania trenera, jego profil oraz dziesięć odmiennych tekstów podsumowania. |
| Upomnienie | Tekst trenera i odpowiedź charakteru zawodnika po potwierdzonym kontakcie; brak klipu nie daje fikcyjnego trafienia. |
| Brama | `BraxObozOchroniarzRozmowa` dodany w `BraxObozActors.Ochrona` wyłącznie do powstałego oryginalnego modelu. Powitanie ochroniarza i odpowiedź aktualnie wybranego gracza. |

Jest jedna ograniczona kolejka dialogu. Bliska walka lub zdarzenie obsługi może zastąpić luźną rozmowę; odległy wynik walki nie kasuje rozmowy przy graczu. Kolejka obsługuje pauzę i brak/wyłączenie aktora. Przypięcie `Liga.Rozmowy` jest jawne, a wyłączenie starego komponentu nie usuwa nowszego przypięcia.

**Nowe indywidualne kwestie to napisy.** Nie utworzono nowych nagrań, głosów ani pozorowanego ruchu ust bez audio. Tworzenie źródła audio i wywołanie mowy odbywa się tylko dla rzeczywiście istniejących nagrań. Ogólne nagrane odpowiedzi zawodników nadal mogą współdzielić banki BRAX/NYXA.

## Wykonane kontrole

- `DialogueSimulation.cs` + `CharacterSimulation.cs`: **1467 sprawdzeń PASS**, wykonujących produkcyjne `BraxObozCharaktery`, `BraxObozRozmowy`, `BraxObozGlosy` i `BraxObozOchroniarzRozmowa` z kontrolowanymi zastępnikami silnika.
- Sprawdzono kompletność i odmienność 14 profili w 14 kontekstach; wszystkie 90 przypisań gracza/partnera dla każdej z dziesięciu tożsamości; właściwe reakcje wyniku; zmianę odprawy trening/turniej; parametry wykorzystywane przez produkcyjne AI; pobudkę całej dziesiątki i przerwanie przez zbiórkę; personel, brak fikcyjnego audio, pauzę, odstępy, rejestrację/wyrejestrowanie interakcji i zwalnianie przypięcia dialogu.
- `python3 -m unittest -v test_oboz_charaktery test_oboz_instrukcje`: **9/9 testów PASS**; pierwszy uruchamia powyższe 1467 sprawdzeń, więc nie sumować ich jako niezależnych testów.
- Parser sześciu dotkniętych plików C#: **0 błędów składni i zakresów**. `git diff --check`: bez błędów.

Testy nie są kompilacją Unity ani próbą rzeczywistej fizyki, dźwięku i UI. W Unity należy obejrzeć reakcje każdego wybranego gracza, walkę NPC w pobliżu i daleko, posiłek, obie rozmowy przy bramie, pauzę i nocną odprawę. Należy potwierdzić obecność dwóch źródłowych ochroniarzy w złożonej scenie i czytelność napisów podczas wyniku walki.

## Pliki i odtworzenie kontroli

Profile i kolejka: `unity-city/Assets/Oboz/BraxObozCharaktery.cs`, `BraxObozRozmowy.cs`. Interakcja: `BraxObozOchroniarzRozmowa.cs`; podpięcie: `unity-city/Assets/Editor/Oboz/BraxObozActors.cs`. Integracje: `BraxObozLigaWalki.cs`, `BraxObozWalka.cs`, `BraxObozPosilekLigi.cs`, `BraxObozTrener.cs`, `BraxObozTrenerInterwencja.cs` w katalogu `Assets/Oboz`.

Testy znajdują się w `unity-tools/oboz/tests`. W tym katalogu można wykonać powyższe polecenie Python z dostępnym SDK .NET 8 albo ustawić `BRAX_DOTNET` na jego lokalną ścieżkę. Bez SDK test zgłasza brak możliwości wykonania, bez deklaracji sprawdzonego zachowania.
