# ELEKTROCIEPŁOWNIA: zestawienie

## Wymiary

| Element | Wartość |
|---|---|
| Teren w ogrodzeniu | 420 × 315 m |
| Komin A | 200 m, średnica 19 m u podstawy, 8,6 m u góry |
| Komin B | 150 m |
| Komin absorbera | 92 m |
| Chłodnia | 96 m, średnica u dołu 75 m |
| Kotłownia | 76 × 44 × 58 m |
| Maszynownia | 116 × 34 × 22 m, brama 8 × 7 m od zachodu |
| Zbiornik ciepła | średnica 28 m, wysokość 44 m |
| Ciężarówka z naczepą | 14,7 × 2,5 × 4 m, z lusterkami 3,3 m szerokości, z podniesioną wanną 10,2 m wysokości |

- 1 jednostka = 1 m, skala 1, 1, 1. Punkt początkowy (0, 0, 0): środek spodu kotłowni, poziom gruntu.
- W prefabie +Z to północ, +X to wschód. Brama i front są od -Z.
- Wejść można do maszynowni i nastawni w jej wschodnim końcu. Schody prowadzą na dach kotłowni, filtry, silosy i zbiornik. Drabiny na kominach i chłodni nie mają skryptu wspinania.
- Przy innej skali obiektu para rośnie razem z nim. Zasięg lamp i dźwięku trzeba wtedy poprawić ręcznie.

## Trójkąty

| Model | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Rozdzielnia | 35 040 | 6 136 | 3 116 |
| Ogrodzenie, brama, portiernia | 27 252 | 9 516 | 4 224 |
| Chłodnia | 20 704 | 5 352 | 2 032 |
| Komin A | 18 274 | 2 636 | 486 |
| Maszynownia z wnętrzem | 17 720 | 6 352 | 40 |
| Komin B | 14 858 | 2 320 | 486 |
| Absorber | 12 544 | 2 554 | 494 |
| Kotłownia | 11 514 | 4 010 | 1 260 |
| Plac węglowy | 9 610 | 2 578 | 530 |
| Zbiornik ciepła | 8 876 | 1 922 | 834 |
| Elektrofiltry | 7 884 | 3 072 | 898 |
| Latarnie (27) | 5 940 | 3 564 | 2 700 |
| Silosy | 5 644 | 1 120 | 478 |
| Rurociąg | 4 912 | 2 272 | 1 120 |
| Słupy (2) | 4 624 | 1 952 | 976 |
| Biurowiec | 2 140 | 2 084 | 804 |
| Odgazowywacze | 1 048 | 408 | 304 |
| Taśmociąg | 898 | 858 | 222 |
| Nawierzchnia (80 płyt) | 260 | 260 | 260 |
| **Zakład razem** | **209 742** | **58 966** | **21 264** |
| Ciężarówka z naczepą | 503 439 | 65 005 | 9 199 |
| Wysypany węgiel | 1 080 | 260 | 50 |
| **Razem na mapie** | **714 261** | **124 231** | **30 513** |
| Tło demo: pola i drzewa | 12 468 | 6 324 | 2 652 |

- Kolizje: MeshCollider z siatek LOD1, nawierzchnia to jeden BoxCollider, latarnie mają CapsuleCollider.
- Para: do około 1 200 kłębów naraz, 8 źródeł, 8 wywołań rysowania. Jeden krok symulacji komina to poniżej 0,2 ms na serwerze testowym.

## Materiały

54 materiały `EC_…` tworzy narzędzie w edytorze. Mapy: BaseColor (sRGB), Normal (OpenGL, Y+), Mask (R = metaliczność, G = AO, A = gładkość). Inny układ niż ORM w pozostałych obiektach.

| Mapy | Zastosowanie | Kafel | Zamiennik z listy właściciela |
|---|---|---|---|
| Concrete | beton, cokoły, mur | 6 m | `brushed_concrete_04` |
| Cladding | blacha elewacji, 3 kolory | 4 m | `box_profile_metal_sheet` |
| Brick | biurowiec, rozdzielnia | 3 m | `brick_wall_02`, `brick_wall_006` |
| Gravel | plac | 4 m | `ganges_river_pebbles` |
| Steel | konstrukcje, 4 kolory | 3 m | `rusty_metal_05` na stare elementy |
| Windows + Emission | okna przemysłowe, świecą nocą | 6 m | brak |
| TruckPaint | lakier ciągnika, zielone pasy | 3 m | brak |
| TruckDecals | logo BRAXHORN, tablice, napisy | atlas | brak |
| GrilleMesh | siatka za grillem, tylko BaseColor i Normal | 0,1 m | brak |
| Insulation | płaszcz rur | 2 m | brak |
| Chimney, CoolingTower | własne mapy komina i chłodni | cały obiekt | brak |
| Asphalt, Coal, Grass | jezdnie, węgiel, pole z dema | 8, 4, 12 m | brak |

Wszystkie mapy 4096 px, poza tablicami z napisami i logo oraz siatką grilla (2048) i poświatą lamp (512). Zmiana kafla przy podmianie tekstury wymaga przeliczenia Tiling, bo UV są liczone w metrach podzielonych przez kafel z tabeli. Lżejsza wersja: `Tools > Elektrociepłownia > Tekstury 2K`.

## Światło

- Czerwone światła przeszkodowe: błyskowe na szczytach i co drugim poziomie, 40 błysków na minutę, stałe na pozostałych. Poświata nie potrzebuje bloomu i ma minimalny rozmiar kątowy, więc widać ją z daleka.
- 27 latarni (Spot), 6 lamp w hali i 1 w nastawni (Point), bez cieni.
- Para łapie czerwony blask lamp przy wylotach.

## Skrypty

| Skrypt | Rola |
|---|---|
| `PlantWind` | jeden wiatr dla zakładu, kierunek to strona, z której wieje (0 = +Z, 90 = +X) |
| `SteamPlume` + `SteamSim` | para, `SetOutput(0..3)`, `Occlusion(a, b)`, `CoverAt(punkt)` |
| `ObstacleLights` | czerwone światła |
| `PlantNight` | noc, okna, latarnie, zasilanie |
| `PlantAudio` | dźwięki: wiatr według prędkości, syk według upustu, maszyny według zasilania, syrena po odcięciu prądu |
| `CoalTruck` + `TruckPath` + `CoalSpill` | ciężarówka: kursy, łamanie naczepy, wysyp węgla |
| `PowerPlantMission` | kolejka celów, edycja w Inspectorze |
| `DemoPlayer` | gracz testowy, tylko do dema |
| `Editor/PowerPlantBuilder` | import, materiały, prefab, scena demo |

`PlantNight` po wstawieniu na mapę ma wyłączone `controlSun`, więc nie rusza słońca, mgły ani światła otoczenia.

## Punkty misji

| Cel | Punkt w modelu | Efekt |
|---|---|---|
| Przejdź przez bramę nr 1 | `ANCHOR_Objective_Gate` | |
| Odkręć zawór przy rurociągu | `ANCHOR_Objective_Valve0` | więcej pary, osłona po zawietrznej |
| Odetnij zasilanie w rozdzielni | `ANCHOR_Objective_Switchyard` | gasną światła, wyje syrena |
| Wejdź do maszynowni | `ANCHOR_Objective_Hall` | |
| Utrzymaj nastawnię 15 s | `ANCHOR_Objective_ControlRoom` | wraca zasilanie |
| Opuść teren | `ANCHOR_Objective_Exit` | koniec |

Wolny punkt na dodatkowy cel: `ANCHOR_Objective_Valve1`. Start gracza w demie: `ANCHOR_Spawn`.

Osłona za zaworem przy pełnym upuście, zmierzona w teście: 100% przy wietrze 2 m/s, 99% przy 4 m/s, 86% przy 8 m/s. Po stronie nawietrznej 0%.

## Ciężarówka

Ciągnik 4x2 z trzyosiową naczepą-wywrotką, własny projekt BRAXHORN, bez cudzej marki. Logo z `dev/logos/wide_a.webp` i `public/assets/logo/mark.webp`.

- **Kurs:** wjazd przez bramę nr 1, postój na placu, cofanie pod hałdę, podniesienie wanny do 46 stopni, wysyp, opuszczenie, wyjazd. Dojazd i wyjazd trwają razem około 2,5 minuty, przerwa między kursami 45 s.
- **Jazda:** tylna oś i naczepa idą za przednią osią jak w prawdziwym zestawie. Tor sprawdzony w teście: skręt kół do 21 stopni, złamanie naczepy do 32 stopni, bez zaczepienia o bramę, rury, podpory i latarnie.
- **Przeszkody:** zatrzymuje się i trąbi, gdy przed nią (albo za nią przy cofaniu) stoi `CharacterController` albo obiekt z `Rigidbody`.
- **Ruchome części:** 10 kół, skręt przedniej osi, wanna, klapa, 5 członów siłownika, węgiel w wannie. Węzły `TIR_<część>_LOD0..2`, osie w środkach obrotu.
- **Światła:** reflektory po zmroku, światła stopu, cofania i migające pomarańczowe przy manewrach.
- **Pył węglowy** też zasłania gracza, liczy go `SteamPlume.Occlusion`.
- **Kabina:** przezroczyste szyby, w środku deska, kierownica, fotele i zasłona. Wnętrze i prawdziwe szyby ma tylko LOD0, dalej szyby są ciemne. Kierowcy nie ma, miejsce na niego to `ANCHOR_Kierowca`.
- **Reflektory:** soczewki, listwa dzienna i kierunkowskazy pod przezroczystym kloszem. Nocą świecą soczewki (`EC_LampLens`) i słabiej listwa (`EC_TruckHead`).
- **Odbicia:** sonda `Odbicia` przed kabiną odświeża się co 0,5 s. Działa, gdy w Project Settings > Quality jest włączone `Realtime Reflection Probes`. Bez tego lakier i chrom odbijają niebo sceny. Odstęp zmienia pole `reflectionInterval`.
- **Lusterka** odbijają sondę, nie pokazują prawdziwego widoku do tyłu.
- LOD0 ciężarówki jest ciężki, bo jest robiony pod zbliżenie. Gdy ma jeździć kilka sztuk naraz, podnieś próg LOD0 w `LODGroup`.

| Kiedy | Wywołanie na `CoalTruck` |
|---|---|
| Nowy kurs od razu | `StartRun()` |
| Zdarzenia dla misji | `onArrived`, `onDumped`, `onLeft` w Inspectorze |
| Start bliżej bramy na mapie miasta | pole `startAt`, na przykład 250 |
| Jazda po mieście z własnego kodu | wyłącz `autoRun`, potem co klatkę `Prowadz(tylnaOs, kierunek, skret)` |
| Podniesienie wanny przy własnej jeździe | `UstawWanne(0..1)` |

Do miasta jest osobny prefab: `Tools > Elektrociepłownia > Wstaw samą ciężarówkę`.

## Dźwięki

24 pliki WAV, 48 kHz, mono. Zakład: 7 pętli, zawór, wyłączenie i włączenie zasilania, zaliczony cel, 4 kroki. Ciężarówka: silnik na postoju i w jeździe, toczenie, sygnał cofania, hydraulika, wysyp węgla, hamulec powietrzny, klakson, klapa. Zsyntetyzowane, bez cudzych nagrań.
