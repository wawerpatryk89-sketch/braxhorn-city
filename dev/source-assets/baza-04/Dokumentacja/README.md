# Baza_04: opis paczki

Baza utrzymania dróg, 84 × 48 m, 12 obiektów, podziemia z pięcioma zejściami i trasy po dachach.

Układ Unity: X w prawo, Y w górę, Z w głąb, metry. Początek (0, 0, 0) leży na środku frontu przy gruncie. Każdy GLB wstawiasz w (0, 0, 0) bez obrotu i skali.

## Zawartość

| Element | Co to jest |
|---|---|
| `Baza_04_*.glb` | 29 modułów, korzystają ze wspólnego folderu `Tekstury` |
| `Baza_04_Podglad_1K.glb` | całość LOD0 w jednym pliku z teksturami 1K, tylko do obejrzenia |
| `Baza_04.blend` | plik roboczy, Blender 5.3; klatka 1 = zamknięte, klatka 60 = otwarte |
| `Tekstury/` | mapy, `zrodla_wysokosci/` i `zrodla_generator/` |
| `Dokumentacja/` | rzut parteru, podziemia, trasy, ten opis, `Baza_04_dane.json`, pomocniczy skrypt edytora |
| `Rendery/` | ujęcia dzień i noc, stany zamknięte i otwarte |

## Import do Unity

Próbny import robiłem w Blenderze, z przeliczeniem osi według reguły glTFast. W samym Unity zestaw nie był jeszcze otwierany.

1. Skopiuj cały folder `Baza_04` do `Assets`. Nie rozdzielaj GLB i `Tekstury`: pliki GLB czytają mapy po ścieżce względnej.
2. Użyj importera glTFast (`com.unity.cloud.gltfast`). Zestaw jest przygotowany pod jego zamianę osi, czyli odwrócenie X.
3. LOD-y są dziećmi każdego obiektu: `_LOD0`, `_LOD1`, `_LOD2`. glTFast nie tworzy LODGroup, więc trzeba dodać ją na obiekcie nadrzędnym i przypisać trzy poziomy. Bez tego zobaczysz trzy poziomy naraz. Nakładki `*_Slady` na większości budynków nie mają LOD2, bo z daleka mają zniknąć.
4. `Baza_04_Kolizje` to same bryły: wyłącz im renderery i dodaj Box Collider. Każda bryła to prostopadłościan z własnym obrotem, więc Box Collider dopasuje się sam. Bryły `KOL_RUCH_*` mają ten sam pivot co element ruchomy. `COL_*_Szyba` to szyby, oddzielone na wypadek strzelania i widoczności.
5. Teren w Unity trzeba pod działką obniżyć do około −3,8 m albo wyciąć w nim otwory (Paint Holes) w miejscach zejść, inaczej zasłoni kanały. Współrzędne otworów są w tabeli niżej.
6. Emisja i światła są osobno. Włączenie obwodu to włączenie obiektów `*_Emisja` i `*_Zrodlo` w danej grupie oraz zamiana kontrolki `_OFF` na `_ON`. Siłę emisji dobierz w materiale.

`Baza_04_LOD_i_kolizje.cs.txt` robi punkty 3 i 4 za Ciebie: zmień nazwę na `.cs`, wrzuć do folderu `Editor`, zaznacz wstawione moduły i wybierz Tools > Baza 04. To dodatek, nie uruchamiałem go w Unity, więc najpierw sprawdź go na kopii sceny.

Jeśli wolisz URP/Lit zamiast shaderów glTFast, użyj map z tabeli poniżej. Dla `T_Siatka` włącz w imporcie Mip Maps Preserve Coverage, inaczej siatka zniknie z daleka.

## Mapy i kanały

| Plik | Kanały | Slot URP/Lit | Przestrzeń |
|---|---|---|---|
| `_BaseColor` (jpg lub png) | RGB kolor, A przezroczystość (szkło, ślady, siatka) | Base Map | sRGB |
| `_Normal.jpg` | normalna OpenGL, Y+ | Normal Map | liniowa, typ Normal map |
| `_MaskURP.png` | R metaliczność, G okluzja, A gładkość, B puste | Metallic Map oraz Occlusion Map | liniowa |
| `_ORM.jpg` | R okluzja, G szorstkość, B metaliczność | używany przez GLB | liniowa |

Zestawów jest 24: 23 w natywnym 4096 × 4096, siatka ogrodzenia 2048 × 2048 na kafelku 0,5 m. Wszystkie powstały w docelowej rozdzielczości z kodu w `zrodla_generator/`, bez powiększania i bez cudzych grafik. Mapy wysokości podają 0 do 100% zakresu.

## Trójkąty i rozmiar

| Moduł | LOD0 | LOD1 | LOD2 | GLB |
|---|---:|---:|---:|---:|
| Teren | 11 008 | 1 602 | 799 | 0,57 MB |
| Ogrodzenie | 8 568 | 2 824 | 1 684 | 1,16 MB |
| Hala_Zewn | 11 246 | 5 024 | 3 438 | 1,24 MB |
| Hala_Wnetrze | 7 100 | 2 896 | 1 574 | 0,74 MB |
| Warsztat_Zewn | 2 880 | 1 964 | 1 326 | 0,41 MB |
| Warsztat_Wnetrze | 10 536 | 3 870 | 1 480 | 1,06 MB |
| Portiernia_Zewn | 1 046 | 790 | 560 | 0,19 MB |
| Portiernia_Wnetrze | 618 | 514 | 274 | 0,11 MB |
| Rozdzielnia_Zewn | 1 188 | 892 | 594 | 0,20 MB |
| Rozdzielnia_Wnetrze | 3 170 | 1 558 | 508 | 0,37 MB |
| Podziemia | 5 117 | 3 547 | 1 317 | 0,64 MB |
| Przepompownia | 6 438 | 3 196 | 1 890 | 0,67 MB |
| Wiata | 3 478 | 1 020 | 520 | 0,37 MB |
| Barak_Zewn | 2 206 | 1 408 | 896 | 0,33 MB |
| Barak_Wnetrze | 2 308 | 1 420 | 872 | 0,34 MB |
| Kotlownia_Zewn | 5 124 | 2 702 | 1 268 | 0,49 MB |
| Kotlownia_Wnetrze | 5 256 | 2 452 | 1 234 | 0,51 MB |
| Sklad_Silosy | 12 214 | 5 194 | 2 810 | 1,34 MB |
| Stacja_Paliw | 3 214 | 1 810 | 852 | 0,32 MB |
| Kontenery | 3 970 | 1 260 | 948 | 0,45 MB |
| Rurociag | 3 776 | 2 222 | 1 120 | 0,45 MB |
| Sprzet | 18 264 | 11 775 | 5 396 | 2,12 MB |
| Klimat | 51 954 | 19 710 | 9 672 | 4,37 MB |
| Rekwizyty | 9 364 | 4 704 | 1 142 | 0,77 MB |
| Zielen | 6 746 | 4 494 | 2 200 | 0,97 MB |
| Swiatla | 9 322 | 5 996 | 2 366 | 1,16 MB |
| Hala_Wyposazenie | 8 512 | 3 617 | 1 522 | 0,85 MB |
| Warsztat_Wyposazenie | 7 982 | 3 692 | 1 585 | 0,88 MB |
| Barak_Wyposazenie | 2 312 | 1 323 | 492 | 0,27 MB |
| **Razem** | **224 917** | **103 476** | **50 339** | **23,3 MB** |
| Kolizje | 946 brył | | | 1,15 MB |

Tekstury: kolor 137 MB, normalne 129 MB, ORM 62 MB, maski URP 182 MB, źródła wysokości 40 MB. Cała paczka przed spakowaniem: 595 MB.

## Wymiary po próbnym imporcie GLB

Pliki GLB wczytane z powrotem i zmierzone na siatkach, w układzie Unity.

| Element | Zadane | X | Y | Z | Uwagi |
|---|---|---:|---:|---:|---|
| Teren (X, Y, Z) | 84 x 0,6 x 48 | 84,00 | 0,60 | 48,00 |  |
| Hala, mury | 14 x 14 | 14,00 | 7,48 | 14,01 | ze szczytami |
| Hala, dach | kalenica 7,6 | 14,00 | 1,50 | 14,30 | z rynnami |
| Warsztat, mury i dach | 10 x 4,2 x 10 | 10,04 | 4,20 | 10,04 | z cokołem i obróbką po 2 cm |
| Portiernia, mury | 4 x 3 | 4,03 | 2,80 | 3,03 | z cokołem 1,5 cm |
| Portiernia, dach | h 3,0 | 4,28 | 0,30 | 3,28 | z okapem |
| Rozdzielnia, mury | 5 x 4 | 5,03 | 2,98 | 4,01 | z cokołem 1,5 cm |
| Rozdzielnia, dach | h 3,2 | 5,24 | 0,30 | 4,24 | z okapem |
| Antresola | 8 x 3, +3,2 | 8,11 | 3,18 | 3,06 | z kątownikami i stopami słupów, wierzch +3,20 |
| Schody | - | 4,78 | 4,22 | 1,12 |  |
| Kolektor | bez zadanego | 71,00 | 2,55 | 10,30 | z murami, płytą i rynną |
| Przepompownia, mury | 5 x 6 | 5,02 | 3,20 | 6,02 | część naziemna |
| Wiata z garażami, dach | bez zadanego | 21,01 | 1,10 | 6,88 |  |
| Barak, mury | 5 x 12 | 5,82 | 2,82 | 12,02 | ze schodkami |
| Kotłownia, mury | 8 x 8 | 8,07 | 5,15 | 8,08 |  |
| Komin | bez zadanego | 2,57 | 15,60 | 2,10 | z podstawą i czopuchem |
| Silosy | bez zadanego | 6,51 | 9,95 | 2,69 | dwa zbiorniki z ramą |
| Pomost przy silosach | +4,2 | 14,53 | 5,39 | 1,38 | ze schodami i barierką, podest +4,20 |
| Stacja paliw, dach | bez zadanego | 8,00 | 4,85 | 5,86 |  |
| Estakada | bez zadanego | 35,99 | 5,18 | 5,88 |  |
| Ogrodzenie | h 2,1 | 84,00 | 2,10 | 47,99 | w obrysie działki |

| Sprawdzenie | Wynik |
|---|---|
| Wolny prostokąt 16 × 17 m | pusty dla siatek i kolizji, przy skrzydłach zamkniętych, w połowie i otwartych |
| Brama wjazdowa | 8,00 m w świetle słupków, skrzydła po otwarciu poza ±4,10 m |
| Brama hali | 4,50 × 4,20 m, skrzydło po otwarciu od Z 17,34 |
| Furtka | 1,40 m, po otwarciu 95° |
| Przejście od lasu | 1,60 m |
| Wolne za rozdzielnią | 2,09 m do słupa estakady |
| Zawracanie 5,2 × 2,1 m | jednym ciągiem, obrys mieści się w prostokącie, najmniejszy odstęp od kolizji 0,35 m |
| Wjazd do hali | odstęp 0,87 m, w bramie hali 0,90 m |
| Dojazd na zaplecze | odstęp 0,79 m |
| Cofanie do garażu 2 | odstęp 0,19 m, więc ciasno; oś tylna dojeżdża do Z 42,4, dalej stoją skrzynie |
| Pętla gracza na powierzchni | 225 m, kapsuła 0,30 × 1,80 m, bez skakania, z wejściem do wszystkich budynków |
| Podziemia | każde z pięciu zejść łączy się z kolektorem, przejście do skrytki i sali pomp wolne, przy otwartych drzwiach i kracie |
| Trasy górą | pomost silosów, dach warsztatu z kładką na rozdzielnię, podest kotłowni: przejście wolne |
| Schody i rampy | kolizja jako rampa, 17° do 37°; ustaw Slope Limit co najmniej 45° |
| Ściany od środka | 441 000 promieni z 49 punktów; zostało kilkanaście trafień w odwrotne strony cienkich detali (pług, taczka, złom, obrzeże kanału) |
| Ruchome części | 54 elementy w 6 położeniach, nie wchodzą w ściany, wyposażenie ani w siebie; trzpienie zaworów i pałąk kłódki celowo przechodzą przez ucho |

## Otwory w terenie

| Zejście | X | Z | Dno |
|---|---|---|---:|
| kanał naprawczy w hali | −19,00 do −11,60 | 18,50 do 19,60 | −2,10 |
| właz przy portierni | 9,55 do 10,45 | 6,85 do 7,75 | −3,00 |
| schody na zapleczu | −28,00 do −21,80 | 31,50 do 32,90 | −3,00 |
| schody w przepompowni | −39,20 do −38,00 | 28,10 do 32,75 | −3,00 |
| otwarty kanał | 36,25 do 41,00 | 28,20 do 31,80 | −3,20 |
| rampa do otwartego kanału | 37,60 do 40,60 | 31,79 do 39,60 | −3,00 |

## Elementy ruchome

Pivot leży na osi zawiasu lub na torze przesuwu. Zero to stan zamknięty. Kąty według Unity, obrót lokalny.

| Obiekt | Moduł | Ruch | Otwarte |
|---|---|---|---:|
| `Brama_Skrzydlo_L` | Ogrodzenie | przesuw X | −4,10 m |
| `Brama_Skrzydlo_P` | Ogrodzenie | przesuw X | +4,10 m |
| `Furtka` | Ogrodzenie | obrót Y | +95° |
| `Hala_Drzwi_Front` | Hala_Zewn | obrót Y | −100° |
| `Hala_Drzwi_Tyl` | Hala_Zewn | obrót Y | −100° |
| `Hala_Brama` | Hala_Zewn | przesuw Z | +4,72 m |
| `HalaW_Schowek_Drzwi` | Hala_Wnetrze | obrót Y | −105° |
| `Kantorek_Drzwi` | Hala_Wnetrze | obrót Y | −88° |
| `Kantorek_Szafka_Drzwi_L` | Hala_Wnetrze | obrót Y | −105° |
| `Kantorek_Szafka_Drzwi_P` | Hala_Wnetrze | obrót Y | +105° |
| `Warsztat_Drzwi_Plac` | Warsztat_Zewn | obrót Y | −100° |
| `Warsztat_Drzwi_Tyl` | Warsztat_Zewn | obrót Y | −100° |
| `WarsztatW_Drzwi_Szatnia` | Warsztat_Wnetrze | obrót Y | +92° |
| `WarsztatW_SkrzynkaKlucze_Front` | Warsztat_Wnetrze | obrót Y | +115° |
| `WarsztatW_Szafa_Drzwi_L` | Warsztat_Wnetrze | obrót Y | +110° |
| `WarsztatW_Szafa_Drzwi_P` | Warsztat_Wnetrze | obrót Y | −110° |
| `WarsztatW_SzafkaBHP_1` | Warsztat_Wnetrze | obrót Y | +105° |
| `WarsztatW_SzafkaBHP_2` | Warsztat_Wnetrze | obrót Y | +105° |
| `WarsztatW_SzafkaBHP_3` | Warsztat_Wnetrze | obrót Y | +105° |
| `WarsztatW_SzafkaBHP_4` | Warsztat_Wnetrze | obrót Y | +105° |
| `Portiernia_Drzwi` | Portiernia_Zewn | obrót Y | +95° |
| `PortierniaW_Szuflada` | Portiernia_Wnetrze | przesuw Z | +0,36 m |
| `Rozdzielnia_Drzwi` | Rozdzielnia_Zewn | obrót Y | +100° |
| `RozdzielniaW_Szafa_Klapa` | Rozdzielnia_Wnetrze | obrót Y | +115° |
| `RozdzielniaW_Dzwignia` | Rozdzielnia_Wnetrze | obrót X | +80° |
| `RozdzielniaW_Wylacznik_1_Portiernia` | Rozdzielnia_Wnetrze | obrót X | +60° |
| `RozdzielniaW_Wylacznik_2_Plac` | Rozdzielnia_Wnetrze | obrót X | +60° |
| `RozdzielniaW_Wylacznik_3_Hala` | Rozdzielnia_Wnetrze | obrót X | +60° |
| `RozdzielniaW_Wylacznik_4_Warsztat` | Rozdzielnia_Wnetrze | obrót X | +60° |
| `RozdzielniaW_Wylacznik_5_Zaplecze` | Rozdzielnia_Wnetrze | obrót X | +60° |
| `RozdzielniaW_Wylacznik_6_Podziemia` | Rozdzielnia_Wnetrze | obrót X | +60° |
| `Wlaz_Pokrywa` | Podziemia | obrót X | −112° |
| `Podz_Drzwi_Skrytka` | Podziemia | obrót Y | −95° |
| `Podz_Krata` | Podziemia | obrót Y | +100° |
| `Pomp_Drzwi` | Przepompownia | obrót Y | −100° |
| `Pomp_Zawor_1` | Przepompownia | obrót Z | +360° |
| `Pomp_Zawor_2` | Przepompownia | obrót Z | +360° |
| `Pomp_Zawor_3` | Przepompownia | obrót X | +360° |
| `Pomp_Wlacznik` | Przepompownia | obrót X | +80° |
| `Garaz_1_Wrota_L` | Wiata | obrót Y | +105° |
| `Garaz_1_Wrota_P` | Wiata | obrót Y | −105° |
| `Garaz_2_Wrota_L` | Wiata | obrót Y | +105° |
| `Garaz_2_Wrota_P` | Wiata | obrót Y | −105° |
| `Barak_Drzwi_Plac` | Barak_Zewn | obrót Y | −95° |
| `Barak_Drzwi_Tyl` | Barak_Zewn | obrót Y | +100° |
| `BarakW_Drzwi` | Barak_Wnetrze | obrót Y | +92° |
| `Kotl_Drzwi_Boczne` | Kotlownia_Zewn | obrót Y | −100° |
| `Kotl_Wrota_L` | Kotlownia_Zewn | obrót Y | +110° |
| `Kotl_Wrota_P` | Kotlownia_Zewn | obrót Y | −110° |
| `KotlW_Zawor` | Kotlownia_Wnetrze | obrót Z | +360° |
| `Kontener_2_Drzwi_A` | Kontenery | obrót Y | +175° |
| `Kontener_2_Drzwi_B` | Kontenery | obrót Y | −95° |
| `Toaleta_Drzwi` | Sprzet | obrót Y | −100° |
| `Klodka_Palak` | Rekwizyty | obrót Y | +120° |

Kolejność w rozdzielni: klapa, potem dźwignia, potem wyłączniki. Dźwignia mieści się za zamkniętą klapą. Pałąk kłódki najpierw unieś o 0,018 m, potem obróć. Zawory obracają się o pełne 360°, a `Pomp_Wlacznik` i pokrywa włazu działają jak dźwignie.

## Światła

Intensywności to wartości startowe do dostrojenia w scenie, nie były sprawdzane w Unity.

| Źródło | Grupa | Typ | Barwa | Zasięg | Start URP |
|---|---|---|---:|---:|---:|
| `Lampka_Portiernia_Zrodlo` | Portiernia | Spot | 3400 K | 5 m | 2,2 |
| `Lampka_Portiernia_Odbicie` | Portiernia | Point | 3400 K | 4 m | 0,6 |
| `Lampa_Plac_Zrodlo` | Plac | Spot | 2300 K | 26 m | 14,0 |
| `Lampa_Hala_1_Zrodlo` | Hala | Spot | 7500 K | 13 m | 7,0 |
| `Lampa_Hala_2_Zrodlo` | Hala | Spot | 7500 K | 13 m | 7,0 |
| `Lampa_Warsztat_1_Zrodlo` | Warsztat | Point | 5200 K | 8 m | 2,8 |
| `Lampa_Warsztat_2_Zrodlo` | Warsztat | Point | 5200 K | 8 m | 2,8 |
| `Lampa_Warsztat_3_Zrodlo` | Warsztat | Point | 5200 K | 8 m | 2,8 |
| `Lampa_Wiata_1_Zrodlo` | Zaplecze | Spot | 7500 K | 12 m | 5,5 |
| `Lampa_Wiata_2_Zrodlo` | Zaplecze | Spot | 7500 K | 12 m | 5,5 |
| `Lampa_Pompownia_Zrodlo` | Zaplecze | Point | 4000 K | 8 m | 2,4 |
| `Lampa_Pompownia_Wnetrze_Zrodlo` | Zaplecze | Point | 4300 K | 7 m | 2,4 |
| `Lampa_Kotlownia_Zrodlo` | Zaplecze | Point | 3800 K | 9 m | 2,8 |
| `Lampa_Kotlownia_W1_Zrodlo` | Zaplecze | Point | 4300 K | 9 m | 3,2 |
| `Lampa_Kotlownia_W2_Zrodlo` | Zaplecze | Point | 4300 K | 7 m | 2,2 |
| `Lampa_Stacja_Zrodlo` | Zaplecze | Point | 7000 K | 10 m | 4,0 |
| `Lampa_Pomost_Zrodlo` | Zaplecze | Point | 7000 K | 9 m | 2,6 |
| `Lampa_Barak_1_Zrodlo` | Zaplecze | Point | 3800 K | 7 m | 2,2 |
| `Lampa_Barak_2_Zrodlo` | Zaplecze | Point | 3800 K | 6 m | 1,9 |
| `Lampa_Garaz_1_Zrodlo` | Zaplecze | Point | 4300 K | 7 m | 2,0 |
| `Lampa_Garaz_2_Zrodlo` | Zaplecze | Point | 4300 K | 7 m | 2,0 |
| `Lampa_Kanal_01_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_02_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_03_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_04_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_05_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_06_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_07_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_08_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_09_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_10_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Lampa_Kanal_11_Zrodlo` | Podziemia | Point | 4200 K | 8 m | 2,4 |
| `Lampa_Kanal_12_Zrodlo` | Podziemia | Point | 4200 K | 8 m | 2,4 |
| `Lampa_Kanal_13_Zrodlo` | Podziemia | Point | 6500 K | 8 m | 2,4 |
| `Ognisko_Zrodlo` | Ognisko | Point | 1900 K | 9 m | 2,6 |
| `Lampa_Kantorek_Zrodlo` | Kantorek | Point | 3200 K | 6 m | 1,8 |

Obwody 5 i 6 (Zaplecze, Podziemia) obejmują nową część. `GRUPA_Ognisko` i `GRUPA_Kantorek` (lampka przy tablicy) nie zależą od rozdzielni i domyślnie są zgaszone. Świateł jest razem 36, więc w URP użyj Forward+ albo włączaj tylko grupę, w której jest gracz.

Przed prądem działa tylko grupa Portiernia. `Lampka_Portiernia_Odbicie` to słabe wypełnienie, dzięki któremu narożniki pozostają czytelne.

## Decyzje, które warto znać

- **Działka ma 84 × 48 m zamiast 48 × 26 m.** Pierwotne budynki i wolny prostokąt stoją w tych samych miejscach co w briefie, więc istniejące punkty misji się nie przesuwają. Nowe zaplecze jest za Z 26 oraz po bokach.
- **Tylny płot przesunął się na Z 48.** Przejście od lasu z odchyloną siatką jest teraz przy X −3, Z 48. Na dawnej linii Z 26 zostały resztki starej siatki.
- **Podziemia schodzą do −3,2 m**, czyli poniżej cokołu 0,6 m.
- **Miejsca pod misje:** skrytka z radiostacją za stalowymi drzwiami, sala pomp z trzema zaworami i włącznikiem, garaż 2 ze świeżymi śladami opon, barak z obozowiskiem, tablica w kantorku, kontener z towarem, dachy i pomost jako punkty obserwacyjne. Skryptów misji w paczce nie ma.
- **Brama hali przesuwa się po wewnętrznej stronie ściany**, żeby nie wystawać na wolny prostokąt.
- **W rozdzielni nie ma lampy**, zgodnie z listą świateł. Gracz widzi tam tylko kontrolki, więc przyda się latarka.
- **Sprzęt drogowy (walec, pług, posypywarka, przyczepa, wózek widłowy) to nieruchome rekwizyty.** Aut w paczce nie ma. Każdy rekwizyt jest osobnym obiektem, więc można go przestawić lub usunąć.
- **Ślady, zacieki, kałuże i mech** to osobne przezroczyste nakładki `*_Slady`, które można wyłączyć.
- **Woda w kolektorze** to zwykła przezroczysta płaszczyzna `M_Woda`, bez własnego shadera.

Tło za działką, niebo i chmury na ujęciach są tylko w renderach, nie ma ich w plikach. Wnętrza na planszach stanów są doświetlone lampą pomocniczą. W ujęciach brudne szkło rozprasza światło dzienne, czego zwykły przezroczysty materiał w URP nie robi. W Unity dodaj więc przy świetlikach i oknach słabe światło wypełniające albo policz oświetlenie pośrednie, inaczej wnętrza w dzień będą ciemniejsze niż tutaj.