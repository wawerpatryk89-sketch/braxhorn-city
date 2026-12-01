# OBÓZ — nowe części (30.11.2026)

Właściciel 30.11, 23:18–23:31: obóz „nic nie daje”, mają być **co najmniej 3 areny**, **kilkanaście zadań**
(skoki, tarcze…), **max 10 zawodników**, **byk na rondzie z płotem, duży**, domki „wojskowe, dużo przedmiotów,
kuchenki, porządek”. **Tekstury tylko z Poly Haven**, ławki **obite skórą / materiałem**, **żadnych klocków**,
modele najpierw z **biblioteki**, kompresja bez utraty jakości.

## Co jest

| część | gdzie (metry obozu, przed K) | trójkąty |
|---|---|---|
| `byk` — płot dookoła cokołu: 12 kamiennych słupów z czapą, kute przęsła z grotami | rondo (0, −94), r 4,55 m | ~5 tys. |
| `arena1` — KLATKA pod wiatą z bali 32 × 32 m, trybuny z 3 stron (5 rzędów, siedziska w skórze), lampy, flagi | (0, −6) — **miejsce oktagonu** | ~10,5 tys. |
| `arena2` — RING w hali z bali i desek 24 × 28 m, wrota od północy, trybuny po bokach, stół sędziów | (44, −74) | ~8,6 tys. |
| `arena3` — LEŚNA: krąg z piasku w obwodzie z bali, nasyp z 3 pierścieniami ław w skórze, beczki z ogniem | (−54, 5) | ~7,9 tys. |
| `zadania` — 9 stanowisk przy bieżni 100 m: skoki na skrzynie, drabinka i płotki, skakanka, wahadło uników, gruszki, tarcze i łapy, wspinaczka po linie, noszenie bali i worków, przeciąganie liny | x 52, z +24…−48 | ~5,7 tys. |
| `domki` — wnętrza wojskowe 4 domków: prycze, szafki, skrzynie, koza z drewnem, aneks z kuchenką, półki z ubraniami w kostkę, apteczka, zegar | domki z `BraxObozEnvironment` | ~26,5 tys. (4×) |

## Jak używać

```
python3 oboz_nowe.py gen gra gen/srednie.json      # pliki dla Unity: gen/czesci/*.bin, punkty_gra.json, paleta.json
python3 pobierz_do_unity.py --tylko-meta           # .meta tekstur (stałe GUID) — w CI bez flagi pobiera mapy 2K
python3 oboz_nowe.py <katalog> arena1,kontekst     # GLB do podglądu
python3 pobierz_tekstury.py <katalog>/tex 2k       # tekstury podglądu + srednie.json
python3 podglad_teren.py <katalog>/out             # teren jak w grze (ściółka, żwir, trawnik, błoto) + kępy trawy
# zdjęcia: podglad.html?...&punkty=punkty_plan.json&teren=1&trawa=<promień m>; kępy Grass Medium (Poly Haven, jak
# OwnerAssets) w lib/trawa/grass_medium_0{1,2}/; byk w lib/; PW_CHROMIUM=<ścieżka> gdy Playwright nie ma przeglądarki
node zdjecia.js "podglad.html?plik=...&oko=x,y,z&cel=x,y,z" ujecia.json 1400 900   # zdjęcia (bez serwera HTTP)
python3 plan_napisy.py render.jpg ../../../unity-city/Assets/Editor/Oboz/CampusLayout.json plan.jpg
```

W grze: `unity-city/Assets/Editor/Oboz/BraxObozNowe.cs`, wołane z `BraxObozEnvironment.Prepare` przed roślinnością.
Format BYD2 i `kit.py` — te same co w MIEŚCIE R1 (`unity-tools/claude/osiedle_bdg`).

## Czeka na decyzję właściciela (flagi w BraxObozNowe.cs)

- `Arena1ZamiastOktagonu = false` — arena 1 stoi tam, gdzie dzisiejszy oktagon (0, −5) z ławami z bali i słupami świateł.
  Bez zgody na usunięcie oktagonu arena 1 nie wchodzi do gry.
- `DomkiWojskowe = false` — w domkach są już modele właściciela (łóżka IKEA, szafki metalowe, aneks kuchenny).
  Zamieniamy je na wnętrze wojskowe czy tylko dokładamy drobiazgi?
- Modele z biblioteki (`braxhorn-sklep-boks-01/02`, `-sprzet-01`, `-walka-01`: łapy, tarcze thai, gruszka refleksowa,
  skakanki, kettlebell, rękawice, buty) leżą zaszyfrowane na gałęzi MIASTA R1; w buildzie obozu ich dziś nie ma —
  gra zapisze ostrzeżenie i postawi resztę.

## Sprzęt premium, trawa i błoto (1.12, właściciel 00:28)

- Gruszki: dwie refleksowe (skóra czerwona i czarna, szwy, guma do belki i do żeliwnej kotwicy w podłodze), gruszka
  szybkościowa pod okrągłą deską odbiciową na stalowych ramionach, trzy gruszki do uników na linach + lina do uników
  z taśmami. Bryły obrotowe ze szwami: `geo.obrotowa`, `geo.szwy`; opony `geo.torus`; liny `geo.linka`.
- Rekwizyty przy każdym z 9 stanowisk (ławka obita skórą, manierki, ręcznik, wiadro), piłki lekarskie, opony,
  opona traktorowa; za placem od wschodu 9 grup: opony, skrzynie wojskowe, beczki, mur z worków.
- Arena leśna stoi na błocie (Poly Haven `mud_forest`). Teren gry (`BraxObozEnvironment.Terrain`): błoto wokół płyt
  placu, wokół areny leśnej i przed wrotami hali ringu.
- Trawa (1.12, 20:13 — właściciel: „kępy trawy… wypierdol”): **żadnych kęp Grass Medium** w obozie (kępa wariantu 01
  miała 92 951 wierzchołków — główny koszt klatki przy płocie). Trawnik przy płocie = zielona tekstura podłoża,
  wyspa ronda = PBR Grass001.
- Podgląd: `podglad_teren.py` liczy maskę terenu i kępy tymi samymi liczbami co gra (szum Perlina przybliżony).

## Hala turniejowa (arena 2, 1.12 wieczór)

Właściciel 19:31: „tę arenę trzeba zrobić ładniejszą … pod obóz, bo tam będziemy robić turnieje”. `turniej_hala()`:
rama świateł nad ringiem (10 lamp, klosze świecące emisją — bez świateł czasu rzeczywistego), baner „TURNIEJ OBOZU
BRAXHORN” na ścianie południowej, podium 1–2–3, puchar na stole sędziów, banery na ścianach bocznych, chodnik od wrót
do ringu, drabinka turnieju przy wejściu, logo BRAXHORN na płótnie, z zewnątrz szyld „HALA TURNIEJOWA” i dwa maszty
z flagami. Napisy: akcje `tylko` w `punkty_gra.json` → `BraxObozNowe.SamNapis` (TextMesh, shader `Braxhorn/ObozNapis`
z przesunięciem głębi). Tablice stanowisk stoją przed słupami (słupy nie przecinają liter), napis dopasowany do deski.

## Co obóz daje (1.12)

- `Assets/Oboz/BraxStatystyki.cs` — cztery statystyki 0–100 (Siła, Kondycja, Technika, Odporność, start 10), energia
  100 (trening 15, odnowa 6/min, także przy zamkniętej grze), przyrost maleje z poziomem, zapis PlayerPrefs
  `braxhorn_statystyki_v1`. Drzewko 9 ciosów z `CIOSY.md` (unik 20 tech … finisher wszystkie ≥ 90), egzamin u Misia:
  wszystkie ≥ 60.
- `BraxMinigra.cs` — trzy minigry 20–40 s: RYTM (wskaźnik w zielonym polu), SIŁA (6 s stukania), REFLEKS (trener
  woła LEWO/PRAWO/DÓŁ/CIOS). Wynik 0–1.
- `BraxObozTrainingStation` — każde stanowisko (9 pierwotnych + 9 z placu) odpala minigrę wg nazwy i daje główną
  statystykę + połowę do drugiej; bez energii odsyła do domku.
- Sparing w ringu: wygrana +5 tech/+3 odp, przegrana +2/+4. Worek: cios +siła, kopnięcie +technika, 0,6 energii.
- `BraxObozSen` — „ŚPIJ” w środku każdego z 4 domków = energia do pełna. `BraxStatystykiHud` — pigułka ZAWODNIK
  w lewym górnym rogu: paski, energia, ciosy, następny cios, egzamin.
- Walka jeszcze nie czyta odblokowanych ciosów (kontroler walki) — to następny krok. Energia obozu jest osobna od
  energii Nutrition z miasta (`BraxFighterEnergy`); przy jednym APK trzeba je połączyć.

## Czego nie ma (następny krok)

- Żadnego buildu ani testu w Unity. Kod C# nie był kompilowany (sprawdzony ręcznie i testami źródeł).
