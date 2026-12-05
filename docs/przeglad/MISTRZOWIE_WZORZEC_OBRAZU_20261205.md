# MIASTO MISTRZÓW — wzorzec obrazu (cienie, tekstury, odbicia) dla całej gry — 5.12.2026

Właściciel 5.12: „jeżeli w tym mieście zrobimy parametry ustawienie perfekcyjne na rysowanie, cienie, odbicia itd, to potem
na podstawie tego zrobię w Miasto R1 tak samo, bukmacherkę, automaty w kasynie itd”, „chodzi o mechanikę całej gry”,
„cokolwiek robisz nie może być utraty jakości materiałów”.

Ten plik to **spis faktycznych parametrów** gałęzi `gpt/miasto-mistrzow-kasyno-t11-20261105` (stan po commicie z tym plikiem)
z plikiem źródłowym, porównanie z Miastem R1 (`claude/miasto-opus-20261031`, odczyt a4ba703) i lista spraw do decyzji
właściciela. **Nic z tego nie było sprawdzone w Unity ani na telefonie** — to stan kodu, nie dowód obrazu.

## 1. Tryby grafiki gracza — `unity-city/Assets/Claude/BraxGrafika.cs` (wspólny plik rejonów)

| | NISKA | ŚREDNIA | WYSOKA telefon | WYSOKA komputer |
|---|---|---|---|---|
| cienie słońca | brak (wł. 25.11 „Niska bez cieni”) | miękkie, 2 kaskady, 80 m, High | miękkie, 4 kaskady, **150 m**, High | miękkie, 4 kaskady, 150 m, VeryHigh |
| rzutowanie cieni | StableFit | StableFit | StableFit | StableFit |
| tekstury (limit mip) | połowa (mip 1) | **pełne (mip 0)** | **pełne (mip 0)** | pełne |
| streaming mipmap (telefon) | budżet 1024 MB przy ≥ 6 GB RAM, inaczej 640 MB; redukcja ≤ 2 poziomy | jw. | jw. | — |
| lodBias | **0,7** | 1,25 | 2,0 | 2,2 |
| anizotropia | **włączona** | wymuszona | wymuszona | wymuszona |
| MSAA | 4× na każdym poziomie jakości, ustawione w buildzie (`BraxChampionsBuild.cs`), nigdy zmieniane w grze na telefonie | | | 4× |
| odbicia w czasie rzeczywistym | nie | nie | nie (nagrzewanie telefonu) | tak |
| kości na wierzchołek | 2 | 4 | 4 | 4 |
| klatki | 30 | 30 | 60 (schodzi 45/30 przy spadkach) | 60 |

Pogrubione = zmiana 5.12 (commit 88613a5): do 5.12 telefon miał **połowę rozdzielczości tekstur w każdym trybie**
(`Mip`: `if (Application.isMobilePlatform) n = Mathf.Max(n, 1)`) — czyli utratę jakości materiałów na każdym telefonie.
Miasto R1 zdjęło to 9.11 (właściciel 17:42 „ma być jak najlepsza jakość”, ZASADA-1 B.4). Ryzyko: więcej pamięci tekstur na
telefonie (tekstury Mistrzów z GLB mają na Androidzie do 2048 px) — pilnuje tego budżet streamingu; **do sprawdzenia na
telefonie** (logcat, brak zamykania gry, ostrość z bliska).

## 2. Scena Miasta Mistrzów (generowana w buildzie)

| co | wartość | plik |
|---|---|---|
| słońce | 1,08, barwa (1, .97, .92), cienie miękkie, siła 0,67, bias 0,05 / normal 0,4, kierunek = słońce materiałów (`BraxCityMaterials.SunDirection`) | `Editor/Mistrzowie/BraxChampionsExplorer.cs` (AddDaylight) |
| otoczenie | trilight: niebo (.55,.63,.71), horyzont (.38,.44,.43), ziemia (.23,.27,.22) | jw. |
| niebo | prawdziwe niebo HDR 360° (`BraxChampionsSky`), panorama wybrzeża i gór (`BraxChampionsHorizon`) | jw. |
| mgła | brak (pod wodą: mgła wody, `BraxChampionsPodWoda`) | jw. |
| kamera | FOV 55, bliska płaszczyzna 0,5 m (0,15 m przy ścianie, `BraxClaudeKamera`), daleka 18 km (`BraxChampionsZasiegWidzenia`), bez HDR, MSAA | `BraxChampionsExplorer.cs` |
| drobne rzeczy | warstwy: < 1,2 m rysowane do 90 j., < 4 m do 260 j. (`layerCullDistances`) | `Mistrzowie/BraxChampionsWydajnosc.cs` |
| tekstury z GLB | osobne pliki w CI, ASTC 6×6, mipmapy ze streamingiem, ≤ 2048 na Androidzie | `unity-tools/mistrzowie/tekstury_glb_osobno.py`, `Editor/Mistrzowie/BraxChampionsGlbOsobno.cs` |
| szkło budynków | odbicie panoramy nieba HDR w szkle (`_SkyGlass`, `_GlassF0`), ogólne odbicie nieba `_ReflectionStrength` 0,4 | `Mistrzowie/BraxChampionsPBR.shader` |
| sondy odbić | jedna pieczona (kasyno T11); reszta odbija niebo sceny | `Editor/Mistrzowie/BraxChampionsCasinoT11.cs` |
| postacie | standard Osiedla: połysk 0, metal 0, normalne 1,3, 4 kości, po każdej scenie | `Claude/Runtime/BraxPostacGlobalna.cs` |

## 3. Porównanie z Miastem R1 (a4ba703)

Mistrzowie mają, R1 nie: 4 kości postaci w ŚREDNIA (R1: 2), daleka płaszczyzna 18 km z panoramą (R1: 1100/1600/2200 m),
standard postaci z Osiedla (R1 — do sprawdzenia na jego gałęzi), plaża/morze/dno/rafa.

R1 ma, Mistrzowie nie (**zmiana wyglądu — tylko za zgodą właściciela**, dlatego nie ruszone):
- przejście koloru kadru jak Osiedle (`BraxClaudeKolor`, nasycenie 1,15, kontrast 1,06) — w Mistrzach brak;
- słońce 1,24 + ekspozycja materiałów miasta 1,62 i otoczenie „minimum Osiedle” niebo (.60,.68,.80) / horyzont (.50,.53,.50) /
  ziemia (.30,.28,.23) (`BraxR1Obraz`) — w Mistrzach słońce 1,08 i ciemniejsze otoczenie;
- siła cieni ≥ 0,80 — w Mistrzach 0,67.

Wspólne już teraz: tryby grafiki (pkt 1), MSAA 4× na każdym poziomie, bias cieni 0,05 / 0,4, bliska płaszczyzna 0,5 / 0,15 m,
cienie miękkie StableFit.

## 4. Do decyzji właściciela (każde zmienia obraz)

1. **Kolor kadru** jak Osiedle/R1 (nasycenie 1,15, kontrast 1,06) — tak / nie.
2. **Światło** wg minimum Osiedla (słońce 1,24, jaśniejsze otoczenie, cienie 0,80) — tak / nie.
3. **Odbicia we wnętrzach**: dziś wnętrza (kasyno poza T11, salon aut, hotele, sklepy) odbijają niebo z zewnątrz. Standard dużych
   gier mobilnych: pieczone sondy odbić z rzutowaniem na pudło (box projection) w każdym wnętrzu — koszt: kilka MB tekstur
   sześciennych i czas buildu. Tak / nie.
4. **Odbicia w czasie rzeczywistym na telefonie** — dziś wyłączone (nagrzewanie); zostawić.

## 5. Mechanika całej gry (kolejność prac)

Kasyno (automaty, ruletka, blackjack), LOTOTO, zakłady bukmacherskie, pojazdy (wsiadanie, jazda, łodzie, jachty), pływanie
i nurkowanie: robione w Mistrzach jako wzorzec — z kodem gry oddzielonym od budowy sceny rejonu (żeby R1 mógł wziąć te same
pliki runtime bez generatorów Mistrzów). Przy każdej pozycji w raporcie: pliki do przeniesienia i co jest rejonowe.

## 6. Jak przenieść do R1

- `BraxGrafika.cs`: zakresy Zasieg zostają rejonowe (R1 1100/1600/2200), mgiełka `Mgielka()` jest tylko w R1 (shader miasta
  R1); reszta trybów jest już taka sama — R1 może wziąć 4 kości w ŚREDNIA.
- Pozycje z pkt 4 przenosić dopiero po decyzji właściciela i obejrzeniu na telefonie w Mistrzach.
