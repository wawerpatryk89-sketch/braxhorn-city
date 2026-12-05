# MIASTO MISTRZÓW — wzorzec obrazu i mechaniki dla całej gry — 5.12.2026

Właściciel 5.12: „jeżeli w tym mieście zrobimy parametry ustawienie perfekcyjne na rysowanie, cienie, odbicia itd, to potem
na podstawie tego zrobię w Miasto R1 tak samo”, „chodzi o mechanikę całej gry”, „zrób wszystko tak jak powinno być, jak to robią
duże gry”, „zależy mi na jak najwyższym realizmie”, „cokolwiek robisz nie może być utraty jakości materiałów”.

Spis **faktycznych parametrów** gałęzi `gpt/miasto-mistrzow-kasyno-t11-20261105` z plikami, ocena wartości Miasta R1
(`claude/miasto-opus-20261031`, odczyt a4ba703) i decyzje. **Nic nie było sprawdzone w Unity ani na telefonie** — to stan
kodu i rachunek, nie dowód obrazu.

## 1. Światło — jedno dla wszystkich shaderów (commit 82d4180)

Było: dwa oświetlenia w jednej scenie. Budynki, bruk, auta, meble (`Braxhorn/ChampionsPBR`) miały własne słońce 2,4/π
(biała ściana zwrócona do słońca 0,73) i własne niebo (0,27 na powierzchni do góry); piasek, trawa, morze, Brax i ludzie
(prawdziwe słońce Unity) — 1,02 i 0,34. Piasek przy promenadzie był o 35 % jaśniejszy od bruku obok przy tym samym albedo.
Siła cieni 0,67: w każdym cieniu świeciła trzecia część słońca (słońce : cień 1,8 : 1 — cienie wyblakłe).

Jest (luminancja liniowa białej powierzchni), `BraxChampionsExplorer.JednoSwiatlo` + `BraxChampionsSwiatlo`:

| | wartość | uzasadnienie |
|---|---|---|
| słońce na powierzchni zwróconej do niego | 1,0 | 18 % szarości w słońcu = środkowa szarość zdjęcia (poprawna ekspozycja dnia) |
| niebo na powierzchni do góry | 0,30 | słońce : cień na ziemi 2,9 : 1 — słoneczny dzień |
| siła cieni | 0,9 | fizycznie 1,0; 0,9 łagodzi schodki krawędzi cienia na telefonie |
| biała ściana (albedo 0,8) w słońcu | 0,98 | nie przepala się (detal materiału zostaje) |
| ChampionsPBR | słońce ×1,366, niebo ×1,128 | ich własne stałe sprowadzone do tych samych liczb |
| kolor kadru | nasycenie 1,15, kontrast 1,06 | zasada kolorów właściciela 31.10, to samo co Osiedle i R1 |

**Ocena R1:** ekspozycja 1,62 + słońce 1,24 = białe i jasne fasady w słońcu przepalają się (> 1,0) — utrata detalu materiału;
siła cieni 0,8 = 20 % słońca w cieniu. Do przeniesienia do R1: te same liczby co wyżej (jedno światło), nie ekspozycja 1,62.

## 2. Tryby grafiki gracza — `unity-city/Assets/Claude/BraxGrafika.cs`

| | NISKA | ŚREDNIA | WYSOKA telefon | WYSOKA komputer |
|---|---|---|---|---|
| cienie słońca | brak (wł. 25.11) | miękkie, 2 kaskady, 80 m | miękkie, 4 kaskady, **150 m** | 4 kaskady, 150 m |
| lodBias | **0,7** | 1,25 | 2,0 | 2,2 |
| anizotropia | **włączona** | wymuszona | wymuszona | wymuszona |
| tekstury na telefonie | połowa | **połowa (wstrzymane pełne)** | **połowa (wstrzymane pełne)** | pełne |
| MSAA | 4× na każdym poziomie, w buildzie | | | 4× |

**Pełne tekstury na telefonie** (jak R1 od 9.11, ZASADA-1 B.4) są **wstrzymane**: właściciel 5.12 „telefon odpala normalnie,
tylko wywala przy PULS i Salon” — gra już teraz się zamyka przy dwóch miejscach z połową tekstur; pełne to do 4× pamięci
tekstur. Najpierw przyczyna zamykania (dziennik gry niżej), potem pełne tekstury z pomiarem.

**Dziennik gry** (`Claude/BraxStartLog.cs`): co 3 s w grze wpis przy zmianie miejsca albo pamięci o 48 MB (miejsce, x/z, pamięć,
tekstury). Gdy gra zamknie się sama, następny start pokazuje ostatnie wpisy — widać, przy czym i z jaką pamięcią.

## 3. Do zrobienia w obrazie (kolejność)

1. Odbicia we wnętrzach: pieczone sondy odbić z rzutowaniem na pudło (salon, hotele, kasyna, sklepy) i odczyt sondy w
   ChampionsPBR (dziś wnętrza odbijają niebo z zewnątrz).
2. Upływ czasu (właściciel 5.12 o R1: „za sztuczne, za bardzo wymodelowane, brak upływu czasu”): brud przy ziemi, zacieki pod
   gzymsami i oknami, zużycie krawędzi, różnice między budynkami — warstwa w ChampionsPBR (tekstury Poly Haven).
3. Dół wieżowców (właściciel 5.12: „wygląda jakby ta ładna górna część była doklejona”).

## 4. Mechanika — portfel i ceny (commit 82a4621)

`Claude/Runtime/BraxPortfel.cs`: jedna kwota w złotych dla całej gry, 50 000 000 zł na testy przy pierwszym uruchomieniu,
BRAK ŚRODKÓW bez zapłaty, wyciąg 40 operacji, kwota obok MENU (zmiana +/− na zielono/czerwono).

| co | cena | plik |
|---|---|---|
| żetony kasyna | 1 żeton = 1 zł; przy stole / automacie (dotknij ŻETONY) i w kasie; wypłata w kasie | `BraxChampionsStanowisko.cs`, `BraxChampionsKasynoObsluga.cs` |
| powitanie w klubie kasyna | 1 000 żetonów raz | `BraxChampionsKasynoObsluga.cs` |
| LOTOTO kupon | 3 zł duży / 2 zł mały; wygrane do portfela | `BraxChampionsLototo.cs` |
| zdrapki LOTOTO (w kolekturze, z kuponu: ZDRAPKI) | SZCZĘŚLIWA 7 5 zł (do 25 000), ZŁOTY SKARB 10 zł (do 100 000), BRAX MILIONER 20 zł (do 1 000 000); wygrana do portfela | `BraxChampionsZdrapka.cs` |
| kino | 32 zł bilet | `BraxChampionsKino.cs` |
| aquapark | 79 zł / 3 godziny (zjeżdżalnie i leniwa rzeka) | `BraxChampionsBilety.cs` |
| kład | 150 zł / 30 min | `BraxChampionsKlad.cs` |
| bilard | 40 zł / godzinę stołu | `BraxChampionsBilard.cs` |
| kręgle | 25 zł / gra | `BraxChampionsKregle.cs` |
| auta przed areną (Revuelto, kolekcja) | wolne do jazdy — tymczasowe auta właściciela | `BraxChampionsCar.cs` |
| auta salonu BRAXHORN AUTO PREMIUM (tylko BRAXHORN) | kupno przy aucie (KUP), potem własne na zawsze, odbiór na parkingu salonu: 690 000–4 900 000 | `Claude/Runtime/BraxGaraz.cs`, `BraxChampionsSalonSprzedaz.cs` |
| klasyki stajni PRL (wynajem) | za godzinę: Fiat 126p i Trabant 120, Syrena 140, Fiat 125p i Polonez 150, Nysa i Żuk 170, Warszawa 180, Bosna Bar 200, Star 280; tuning +60, milicja +40. Kolejna rozpoczęta godzina w czasie jazdy dolicza się sama, po końcu wynajmu auto wraca do stajni | `Claude/Runtime/BraxGaraz.cs`, `BraxChampionsCar.cs` |
| przelot helikopterem BRAXHORN | 18 000 zł za lot | `BraxChampionsHelikopter.cs` |
| hotel Sobczak | 690 zł / doba, karta do jednego pokoju, przedłużenie | `BraxChampionsHotel.cs` |
| kino: gala na żywo | 45 zł | `BraxChampionsKino.cs` |
| zakłady BRAXHORN BET | stawka 10–50 000 zł, podatek 12 % od stawki, 10 % od wygranej ponad 2 280 zł, max 1 000 000 zł | `BraxChampionsBukmacher.cs` |

## 5. Rozgrywki (commity 5d75a25, 1b86eed, 0a45512)

- **Bilard**: 8-bil wg zasad WPA z rywalem (komputer: łatwy / średni / mistrz) albo trening; zasady na ekranie; linia celowania
  z bilą-duchem i torem bili; podkręcenie (góra / dół / boki); prawdziwe tarcie sukna (poślizg, toczenie, cofnięcie, przebitka);
  faule → biała w ręce rywala; prawdziwy stojak 8-bil; widok z góry bez postaci.
- **Kręgle**: rywal na tym samym torze rzuca swoją ramkę po Twojej, wyższy wynik wygrywa; zasady na ekranie; DOUBLE, TURKEY;
  krzywa podkręcenia rysowana na torze.
- **Gale BRAXHORN**: piątek i niedziela 20:00, 5 walk (walka wieczoru 5 rund), ta sama karta i wyniki na każdym telefonie (jak
  LOTOTO), transmisja w każdym włączonym telewizorze, na ekranach BET i w kinie; tryb oglądania (OGLĄDAJ TV, USIĄDŹ I OGLĄDAJ).
- **Bukmacher BRAXHORN BET**: kursy z marżą 7 %, typ zwycięzcy i sposobu (KO/TKO, poddanie, decyzja), pojedyncze i AKO,
  rozliczenie przy kasie po gali.
- **Automaty** (właściciel 5.12: „automaty i Lotto … prawdziwą rozgrywkę i kasyno”): automat ekranowy ma DARMOWE SPINY
  (GWIAZDA na bębnach 2, 3 i 4 — średnio raz na 296 spinów — 10 spinów za tę samą stawkę, bez pobrania stawki i bez dopłaty
  do jackpotu; zwrot automatu z darmowymi spinami 97,2 %, bez nich 93,9 %); po wygranej na stołku RYZYKO (czerwona / czarna,
  uczciwe 50 %, do 5 razy, limit 100 000; wstanie od automatu oddaje stawkę ryzyka); AUTO 10 (staje przy dużej wygranej, na
  darmowych spinach i bez kredytu); licznik nalicza wygraną jak w prawdziwej maszynie, wygrywające linie rysowane na bębnach,
  DUŻA / MEGA WYGRANA (×15 / ×50 stawki). `BraxChampionsAutomaty.cs`.
- **Zdrapki LOTOTO**: kupione w kolekturze (kupon → ZDRAPKI), dziewięć pól pod srebrną warstwą zdrapywaną palcem (albo ODKRYJ
  WSZYSTKO), trzy takie same kwoty wygrywają; wynik losowany przy zakupie z tabeli zdrapki (wygrywa co 3.–3,5. zdrapka, zwrot
  56–57 % jak w prawdziwych zdrapkach), przegrana nigdy nie ma trzech takich samych kwot. `BraxChampionsZdrapka.cs`.
- **Dźwięki kasyn** (właściciel 5.12: „Dźwięki tak samo automaty karty Lotto wszystko”): robione przez grę (bez nagrań i
  licencji) — dźwignia, przycisk, silnik bębnów, stop bębna, wygrana, fanfara dużej wygranej, licznik, karty (rozdanie,
  odkrycie), żetony, kulka ruletki (toczenie i stuki), kości sic bo, klapka koła fortuny, bęben LOTOTO i kula do rynny,
  zdrapywanie; dźwięk 3D przy stole / maszynie, cichnie do zera w 18 m. `BraxChampionsKasynoDzwieki.cs`.

## 6. Kolor kadru (commit ea6a077)

Sprawdzone: przejście Osiedla i R1 (nasycenie ×1,15 dla wszystkich kolorów, kontrast ×1,06 liniowo) przepala kolory już nasycone
i obcina 2,8 % najjaśniejszych i najciemniejszych pikseli. W Mistrzach: nasycenie jak „vibrance” (przygaszone kolory więcej,
nasycone prawie nic, średnio +15 %), kontrast krzywą S bez obcinania, dithering przeciw pasom na niebie (`ChampionsKolor.shader`).
Do przeniesienia do R1 i na Osiedle.

## 7. Płynność — pomiar na telefonie (właściciel 5.12: „musi być minimum 30 klatek”)

Cel: 30 kl./s w NISKA i ŚREDNIA, 60 w WYSOKA (z obniżeniem do 45/30, gdy telefon się grzeje — `BraxTouchControls.StrazKlatek`).
Bez pomiaru z telefonu nie wiadomo, gdzie gra się tnie, więc gra mierzy to sama (`Claude/BraxStartLog.cs`):

- czas każdej klatki; co 3 s średnia kl./s, najdłuższa klatka i przycięcia (klatki ponad 50 ms — widoczne szarpnięcie);
- okno poniżej 27 kl./s albo z przycięciem → wpis „7 KLATKI · miejsce · x z · … (doczytywanie obszaru)” w dzienniku gry;
- obok: „8 obszar wczytany / zwolniony · scena · czas” i „8 sprzątanie pamięci · ms” — widać, czy szarpnięcie to doczytanie
  budynku albo sprzątanie pamięci;
- dla każdego miejsca suma z całej gry: najsłabsze miejsca przed PAUZA/KONIEC („PŁYNNOŚĆ · …”) i w każdym ZGŁOŚ (plik .txt
  w `Android/data/com.braxhorn.mistrzowie/files/zgloszenia/`); dziennik: `files/braxhorn_start.txt`.

Naprawione od razu: wpisy dziennika w czasie gry robiły fsync (zapis na flash potrafi trwać dziesiątki ms — samo w sobie
szarpnięcie przy każdej zmianie miejsca) — teraz tylko etapy startu; dane kolizji siatek liczone przy buildzie
(`PlayerSettings.bakeCollisionMeshes`, jak w R1), nie na telefonie w klatce, w której wchodzi obszar — do potwierdzenia w logu
buildu i na telefonie; napisy portfela i wynajmu tworzone przy zmianie, nie co klatkę. Miasto R1 to osobna gałąź i osobny rejon:
ten sam pomiar można tam przenieść po słowie właściciela.

## 8. Dalej

Dół wieżowców, odbicia we wnętrzach (sondy), upływ czasu na budynkach, przyczyna zamykania gry przy PULS i Salonie (po zrzucie
z dziennika gry i raporcie APK), miejsca poniżej 30 kl./s z dziennika gry (po pierwszej grze na nowym APK). Zrobione 5.12:
wnętrze jachtu (salon z kodu, szyby, drzwi przesuwne), klasyki stajni PRL na wynajem, rozgrywka automatów, zdrapki LOTOTO,
dźwięki kasyn.
