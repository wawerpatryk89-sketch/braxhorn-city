# OBÓZ — nakładanie animacji Mixamo na model ze szkieletem Mixamo

Właściciel, 2.12.2026, 01:19: „masz stworzyć narzędzie (…) do nakładania animacji Mixamo w szkielecie Mixamo”.
Powód: plansza trenera z 01:15 pokazała skręcony tułów i rozjechane spodenki. Model był nietknięty — błąd zrobił
podgląd, który kopiował obroty kości z klipu na model „na surowo”.

## Dlaczego surowe kopiowanie psuje postać

Klip i model mają te same nazwy kości (`mixamorig:*`), ale:

- model z Tripo jest zapisany Z-w-górę, klipy Mixamo Y-w-górę,
- kości modelu mają inny obrót własny (inne osie lokalne) niż kości szkieletu z klipu,
- poza spoczynkowa modelu to nie jest czyste T (trener: do 10,3° od T), klipów też nie zawsze (Clap, SeatedTalk: 9,1°),
- ścieżki pozycji w klipie należą do szkieletu o innych wymiarach (biodra 30–89 jednostek, model 2,11) i rozciągają ciało.

## Co robi narzędzie (`naloz_mixamo.html` + `naloz_mixamo.js`)

1. Oba szkielety dostają wyprostowaną pozę T: ręce ±X, nogi −Y (jak „Enforce T-Pose” Humanoida w Unity).
2. Obrót każdej kości liczy się w świecie, względem tej pozy: `Q_model(t) = Q_klip(t) · T_klip⁻¹ · T_model`.
3. Biodra: wysokość z klipu × (biodra nad palcami stopy modelu / to samo w klipie) + staw palców nad podeszwą buta;
   stała poprawka na klip — najniższy punkt siatki w całym klipie leży na podłożu.
4. Pozycje i skale pozostałych kości nie są ruszane: długości kości modelu zostają bez zmian.

`SPRAWDZ()` mierzy na skórowanej siatce, klatka po klatce: zmianę długości kości (ma być 0,00 mm), zgodność kierunków
kończyn z klipem (0°), podeszwę względem podłoża, wysokość bioder, drogę bioder oraz **najgłębsze wejście dłoni i
przedramienia w tułów / głowę / nogi** — zasada `docs/zasady/ZASADA_BEZ_PRZENIKANIA_POSTACI_20261201.md` (próg 0,5 cm).

## Użycie

```
npm i three@0.169 playwright          # raz, w katalogu roboczym
node unity-tools/oboz/animacje/naloz_mixamo.js <model.fbx> <zadania.json> <szer> <wys> [wzrost_m]
```

`zadania.json`: `{"zdjecia":[[plik.jpg, klip.fbx, ułamek 0–1, [oko], [cel], x_szkieletu | 0, sekunda | null], …],
"pomiary":[klip.fbx, …], "raport":"plik.json"}`. `x_szkieletu` ≠ 0 rysuje obok surowy szkielet klipu (żółte kreski) —
niezależny wzorzec pozy. Przeglądarka: zmienna `BRAX_CHROMIUM` albo domyślna Playwrighta. Pliki czytane tylko z dysku.

## Obraz z narzędzia to NIE obraz z gry

Właściciel 2.12.2026, 02:45: „czy to będzie tak samo jak w tym twoim wyrenderowanym na pewno?” — **nie ma takiej
gwarancji.** Narzędzie rysuje przeglądarką (three.js), własnym światłem; gra rysuje Unity, a ruch nakłada Humanoid.
Narzędzie służy do układania ruchu i pomiarów (długości kości, wejście w ciało). Wygląd i ruch do akceptacji
właściciel ogląda w **pokoju prób** — osobnym, lekkim buildzie do testów postaci (właściciel 16.11; workflow
`postacie-proba.yml` na gałęzi Areny; tryb filmu z prawdziwego silnika albo lekki APK). Trenera, Braxa i Nyxy z obozu
w pokoju prób jeszcze nie ma. Podgląd trzyma standard wyglądu postaci (ZASADY 6.1: połysk 0, metal 0, faktura ×1,3;
parametry `tlo`, `jasno`, `fov` do filmów na telefon).

## Trener — stan na 2.12.2026 (`trener_pomiary_20261202.json`)

27 klipów z paczki `BRAXHORN_CAMP_TRENER_MODEL_ANIMACJE_ODCHUDZONY.zip`, model 65 kości, 18 576 trójkątów, wzrost 1,80 m:

- długości kości: 0,00 mm różnicy we wszystkich klipach; kierunki kończyn zgodne z klipem (≤ 0,07°),
- **ręka w ciele ponad próg w 24 z 27 klipów** (do 6 cm: Idle, Talk3, Clap, SeatedTalk, Sitting; 0,9–4,5 cm w pozostałych;
  czyste: Wave, SquatDemo, Walk). Trener jest szerszy niż szkielet, na którym nagrano ruch, więc opuszczone ręce
  wchodzą w uda i biodra. **Do zrobienia:** odsunięcie ramienia w narzędziu, potem ten sam ruch w grze.
- **Rozstaw ramion (`"rozstaw"`, jak „Arm Space” w Mixamo) — to idzie do gry w pierwszym teście.** Stałe odwiedzenie
  obu ramion w barku; oś: (dół klatki) × (bok klatki po stronie ręki) — ten sam wzór w
  `BraxObozCharacters.RozstawRamion`. Przy 12° ręka w ciele = 0,0 cm w: Talk, Talk2, Point, Point2, Shout, Wave, Wave2
  (oraz Walk, Run, TrainingJog, JumpingJacks, SquatDemo, SeatedIdle); Idle potrzebuje 16°. Te 8 klipów stojących ma
  trener w obozie (`trener_test_rozstaw_20261202.json`, plansza `trener_do_testu.jpg`). Rozstaw NIE wystarcza dla:
  Clap, Disappointed, Drink, FirmInstruction 1–2, WarmUp, Talk3 (16°), RiseFromSeat, Sitting, SeatedTalk.
  **Uwaga:** w grze ruch nakłada Humanoid Unity, nie to narzędzie — poza może się różnić o drobne kąty, więc 0,0 cm
  jest pomiarem wzorca, a nie gry; do sprawdzenia w buildzie.
- **`ODSUN()` — odsunięcie rąk od ciała, W TOKU, próg 0,5 cm NIE jest jeszcze spełniony.** Obrót ramienia w barku
  (każdy krok sprawdzany na siatce, wygładzony w czasie) na trzech klipach próbnych: Talk3 5,9 → 1,1 cm (obrót do
  17,4°), Talk 3,7 → 2,8 cm, Point 3,0 → 2,8 cm. Sam bark nie wystarcza — potrzebny jeszcze łokieć i obejrzenie
  resztek z bliska. Do tego czasu `"odsun"` w zadaniach jest tylko do prób; plansze i raport są BEZ odsunięcia.
- **`SeatedIdle` — tylko z podparciem rąk** (właściciel 2.12, 01:40: „zjebane siedzenie (…) chyba żeby te ręce były na
  stole”). Tak jest w pliku animacji, nie w narzędziu: dłonie 31–33 cm w bok od bioder, 74 cm nad podłożem, 25 cm
  w przód (uda mają wierzch na ok. 60 cm) — poza z fotela z podłokietnikami. Bez podparcia nie używać; do siedzenia
  bez mebla pod ręce są `Sitting_V6_zrodlo` i `SeatedTalk` (dłonie na udach — po poprawce blokady ciała).
- **Gwizdek, smycz i czapka są wtopione w ciało**: `WYSPY()` pokazuje jeden kawałek geometrii (55 728 wierzchołków, cała
  postać). Gwizdka z piersi nie da się podnieść do ust bez osobnego gwizdka; decyzja właściciela (2.12, 02:04), czy
  wolno przerobić kopię modelu. Kości twarzy i blend shape'ów model nie ma (z głowy: Head, HeadTop_End, Neck).
- **Gwizdek do ust — DRUGI gwizdek w dłoni** (właściciel 2.12, 02:21: „tamten zostaw i zrób drugi… lepiej 2 gwizdki niż
  jeden chujowy”; próba usunięcia gwizdka z piersi na kopii modelu dała łatkę ze szczelinami i została porzucona, kod
  jest w historii: commit `adf64f86`). `trener_gwizdek.js` (moduł postaci, `"dodatek"`): gwizdek z kodu przypięty do
  prawej dłoni, palce zaciśnięte, ręka do ust przez IK bark–łokieć–nadgarstek łukiem przed klatką, usta znalezione na
  siatce pod daszkiem czapki. **To wzorzec z narzędzia — w grze jeszcze nie ma.** Twarz się nie rusza (mimika
  osobno), dźwięk w filmie jest syntezą (ton 2,95 kHz z trelem 36 Hz).
  Wersja 1 (ruch po prostej, 02:30): ręka w ciele 0,1 cm, ustnik 3 mm od warg — właściciel 02:33: „ręka mu jak robot
  idzie”, 02:35: „bark ucieka”. Wersja 2 (02:55) — zasady naturalnego ruchu: start bez skoku (łokieć zaczyna tam,
  gdzie był w klipie), zamach, szybki start i wolne dojście do ust, dłoń obraca się 70 ms po ramieniu, łokieć jako
  zawias (cel osiągany obrotem ramienia wokół własnej osi, nie skręcaniem w łokciu), bark w górę, klatka i głowa
  pomagają, wdech przed gwizdem, opadanie pod ciężarem z kołysaniem, a w każdej klatce blokada ciała (najpierw
  łokieć na zewnątrz, potem odsunięcie nadgarstka). Pomiar wersji 2: **ręka w ciele do 0,9 cm (próg 0,5 — jeszcze
  nie spełniony, najgorzej w 0,5 s ruchu)**, ustnik 5,2 mm od warg. Film `trener_gwizdek_v2.mp4` wysłany.
  Te zasady mają stać się ogólnym narzędziem do dorabiania gestów, których nie ma w paczkach (właściciel 02:35).
- `Clap` zaczyna i kończy w siadzie; `SitDown`, `SeatedIdle`, `SeatedTalk`, `RiseFromSeat`, `Sitting_V6_zrodlo`
  wymagają siedziska; `Walk`, `Run`, `TrainingJog`, `Jump` niosą przesunięcie bioder (1,4–3,3 m) — w grze ruch w miejscu.
- W grze ruch nakłada istniejący potok obozu (`BraxObozCharacters`: Humanoid → klipy Legacy). **Nie był jeszcze
  uruchomiony dla trenera** — to narzędzie jest wzorcem, z którym trzeba porównać wynik z Unity.

Pliki trenera są prywatne: nie trafiają do gita (`unity-tools/oboz/owner_trainer_assets.py` instaluje je ze szkicu
wydania do `unity-city/Assets/Source/Prywatne/`).
