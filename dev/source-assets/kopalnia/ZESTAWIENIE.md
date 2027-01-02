# KOPALNIA: zestawienie

## Wymiary

| Element | Wartość |
|---|---|
| Teren na powierzchni | 124 × 126 m razem z drogą dojazdową, w ogrodzeniu 110 × 78 m |
| Pod ziemią | x 50-120, z -20-68, poziom -15 m |
| Szyb | głębokość 15 m, średnica 4,6 m, klatka 1,55 × 2,5 m |
| Upadowa z taśmą | 58 m, spadek 15 stopni, obok taśmy chodnik dla ludzi |
| Chodniki | 4,8 m szerokości, 3,45 m wysokości, razem 128 m |
| Wieża szybowa | 20,7 m |
| Silos | 90 t, 16 m wysokości, prześwit pod wylotem 4,85 m (ciężarówka ma 4 m) |
| Pas ciężarówki | jednokierunkowa pętla, najmniejszy odstęp zestawu od konstrukcji 0,54 m |

1 jednostka = 1 m. Punkt zerowy: środek placu na poziomie nawierzchni. +Z północ, +X wschód.

## Trójkąty

| Model | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Chodniki z torem, obudową, rurami i kablami (9 odcinków) | 393 186 | 59 350 | 21 970 |
| Upadowa (4 odcinki) | 150 535 | 22 482 | 7 818 |
| Plac i droga | 63 018 | 11 702 | 1 764 |
| Most taśmy | 35 592 | 4 088 | 604 |
| Taśma pod ziemią, konstrukcja | 25 636 | 1 748 | 552 |
| Silos | 14 060 | 6 140 | 2 206 |
| Maszynownia | 11 642 | 4 740 | 2 526 |
| Hałdy i mur | 14 580 | 2 386 | 688 |
| Przodek: węgiel, lej, stemple | 12 052 | 2 426 | 584 |
| Latarnie i słupy | 10 776 | 4 204 | 3 420 |
| Skład drewna | 10 556 | 1 924 | 400 |
| Ogrodzenie i bramy | 9 672 | 2 420 | 0 |
| Łaźnia | 8 938 | 4 394 | 2 978 |
| Nasyp | 9 226 | 1 596 | 180 |
| Budynek szybu | 7 730 | 2 930 | 1 950 |
| Zasyp i przenośnik zgrzebłowy | 6 980 | 2 252 | 868 |
| Szyb | 6 228 | 1 670 | 416 |
| Wentylator | 5 718 | 2 998 | 2 146 |
| Wieża szybowa | 5 478 | 1 958 | 614 |
| Warsztat | 4 756 | 1 184 | 524 |
| Podszybie | 4 116 | 1 424 | 296 |
| Wjazd do upadowej | 2 946 | 1 498 | 1 186 |
| Waga | 2 508 | 1 396 | 740 |
| Części ruchome: taśma, winda, koła, bęben, wentylator, zasuwy | 75 386 | 10 190 | 3 838 |
| Kolejka: lokomotywa i wózek (w scenie 1 + 3) | 12 956 | 6 168 | 3 432 |
| Sprzęt i rekwizyty (22 sztuk) | 198 437 | 55 540 | 13 873 |
| **Razem** | **1 102 708** | **218 808** | **75 573** |

Kolizje: MeshCollider z LOD1, plac z LOD0, części ruchome i sprzęt mają pudełka. Przejście pieszo od szybu do warsztatu, przodka i na powierzchnię jest sprawdzone na siatce kolizji dla postaci o promieniu 0,4 m.

## Jak działa

1. **Przodek:** węgiel zsypuje się z leja do trzech wózków.
2. **Kolejka** jedzie 34 m do wysypu i przechyla wózki po kolei. Staje, gdy na torze stoi gracz. Kurs trwa 2 min 18 s i daje 3,6 t.
3. **Przenośnik zgrzebłowy** podnosi węgiel z zasypu na **taśmę**, a ta wynosi go 112 m dalej do silosu.
4. **Silos** ładuje pełną naczepę w 24 s, 25 t. Zasuwa otwiera się sama, gdy auto stoi pod wylotem.
5. **Waga** przy wyjeździe podaje masę i zmienia światło na zielone.

Pełny silos zatrzymuje taśmę, pełny zasyp kolejkę. Na początku w silosie leży 62 t, czyli dwa pełne kursy. Szybsze wydobycie: pole `tempo` w `KopalniaWegla`.

## Misja „Towar pod węglem"

| Cel | Gdzie |
|---|---|
| 1. Wejdź na teren kopalni | plac |
| 2. Zjedź szybem pod ziemię | szyb, poziom -15 m |
| 3. Zabierz listę przewozową | stół w warsztacie |
| 4. Znajdź i otwórz skrzynię | koniec chodnika, za lejem |
| 5. Uciekaj upadową | prąd siada, winda stoi, 60 s do wybuchu gazu, świecą tylko lampy awaryjne i czołówka |
| 6. Wsiądź do ciężarówki z węglem | auto wskazane w polu `ciezarowka` |
| 7. Wywieź towar | koniec drogi kopalni |

Kto jest pod ziemią w chwili wybuchu, przegrywa. Kto zdążył, widzi kurz bijący z upadowej i szybu. Czas zmienia pole `czasNaUcieczke`: do wyjścia jest około 100 m. Misja w prefabie nie startuje sama, robi to `Zacznij()` albo pole `startNaPlay`. Strażników i dialogów nie ma, dodaj je z gry.

Inne miejsca pod misje: wyłączenie prądu w maszynowni, winda zatrzymana w połowie, kradzież pełnej ciężarówki spod silosu, pościg po pętli placu.

## Skrypty

| Skrypt | Rola |
|---|---|
| `KopalniaWegla` | kolejka, taśma, zasyp, wentylator, prąd, dźwięki |
| `KopalniaWinda` | klatka, bramy, liny, koła na wieży i bęben, przewóz gracza |
| `KopalniaSilos` | załadunek ciężarówki i waga |
| `KopalniaSwiatlo` | ciemność pod ziemią, lampy, lampy awaryjne, czołówka, odgłosy tła |
| `KursWegla` | ciężarówka bez gracza: kopalnia, droga, elektrownia, powrót |
| `KopalniaMisja` | misja |
| `SypkiWegiel` | spadające bryły węgla |
| `Uzycie` | przycisk UŻYJ i podpowiedzi, tu podłącza się gra |
| `MineLogic` | obliczenia bez Unity |
| `Editor/KopalniaBuilder` | import, materiały, prefab, teren, kontrola, scena demo |

Pod ziemią `KopalniaSwiatlo` przygasza słońce i niebo sceny tylko na czas rysowania klatki. Na początku następnej oddaje to, co ustawił system dnia i nocy gry, więc nie trzeba go zmieniać.

## Materiały

Mapy jak w paczce elektrowni: BaseColor (sRGB), Normal (OpenGL, Y+), Mask (R = metaliczność, G = AO, A = gładkość). Wszystkie 4096 px, maski sprzętu 2048. Tekstury powstały ze skanów i zdjęć CC0 z Poly Haven, sklejonych i dobarwionych. Napisy na tablicach są własne, na zeskanowanej blasze.

| Mapy | Zastosowanie | Skan |
|---|---|---|
| RockWall, CoalSeam | skała i pokład węgla | `dark_rock`, `dark_rock_02` |
| MineFloor | spąg chodników | `mud_forest`, `stony_dirt_path` |
| DirtRoad, RoadEdge | plac, droga i ich brzeg | `rocky_trail_02`, `stony_dirt_path`, `brown_mud` |
| ForestFloor | nasyp, teren w demo | `forest_ground_06`, `forest_leaves_04`, `forrest_ground_01` |
| Timber, Planks, Bark | drewno, stemple | `rough_wood`, `weathered_brown_planks`, `pine_bark` |
| Roof, Siding, BrickOld | budynki | `rusty_corrugated_iron`, `weathered_plank_siding`, `medieval_red_brick` |
| Rust, TreadPlate, Sheet, Netting | obudowa, blachy, siatka | `rusty_metal_05`, `metal_plate`, `box_profile_metal_sheet` |
| ConcreteOld | szyb, fundamenty | `brushed_concrete_04` |
| Belt | taśma | guma z zabrudzeniem ze skanu `brown_mud` |
| R_… | sprzęt | `wooden_military_crate`, `picke_dirty_01`, `rusted_spade_01`, `sledgehammer_01`, `binder_notebook`, `metal_toolbox`, `bench_vice_01`, `medical_box`, `Barrel_01`, `hand_truck`, `wooden_bucket_02`, `cardboard_box_01` |

## Dźwięki

21 plików WAV z prawdziwych nagrań CC0 z freesound.org (zbiór FSD50K): taśma, wentylator, maszyna wyciągowa, kolejka, krople, las, sypanie, młot pneumatyczny, wózki, bramy, dzwonki, zasuwa, papier, skrzynia, wstrząs, wybuch. Numery nagrań: 398675, 232882, 395042, 372548, 241701, 395881, 340657, 346957, 341275, 399453, 386218, 386213, 340574, 386145, 204110, 273697, 392668, 405140, 353232, 323238, 405320, 402464, 399326, 367622, 132929.
