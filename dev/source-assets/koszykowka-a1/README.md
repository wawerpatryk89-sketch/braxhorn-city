# Koszykówka i streetball przy Arenie A1

Osobny moduł do Głównego Miasta: działka 64 × 92 m, Blender 5.3, Unity URP na PC. Zakres świata X 550–614, Z 946–1038. Projekt główny nie został zmieniony.

- `GLB/`: 11 modułów ze wspólnym początkiem w środku działki. Tekstury czytają z `../Textures/`, więc folderów nie rozdzielaj.
- `Textures/`: 35 źródłowych map 4096 × 4096.
- `Koszykowka_A1.blend`: plik roboczy. Też czyta `Textures/`.
- `Unity/`: skrypt wstawienia i dwa skrypty działania (kosz, tablica).
- `Koszykowka_Rzut.pdf`: rzut z wymiarami, obrys wycięcia gruntu, przekrój kosza, osie ruchu i gniazda.
- `Obrys_wyciecia.json`: te same współrzędne do wczytania skryptem.
- `Raport_importu.md`: pomiary, trójkąty, materiały, test rzutu.
- `Test_ruchu.mp4`: rzut czysty, od deski, reakcja siatki, uchył obręczy, rolety, drzwi i cyfry, z ponownie wczytanych GLB.
- `widoki/`: rendery z ponownie wczytanych GLB.

## Pobranie na PC

Potrzebne są [Git](https://git-scm.com) i Git LFS. Te polecenia pobierają tylko ten moduł (około 1,2 GB na dysku), bez reszty repozytorium:

```
git lfs install
git clone --filter=blob:none --sparse -b claude/koszykowka-streetball-20270101 https://github.com/wawerpatryk89-sketch/braxhorn-city koszykowka
cd koszykowka
git sparse-checkout set dev/source-assets/koszykowka-a1
git lfs pull --include="dev/source-assets/koszykowka-a1/**"
```

Pliki są w `koszykowka/dev/source-assets/koszykowka-a1`. Jeśli plik PNG albo GLB ma około 130 bajtów, pobrał się tylko wskaźnik LFS: powtórz ostatnie polecenie. Przycisk Download ZIP na GitHubie może dać same wskaźniki, dlatego użyj poleceń. Sumy kontrolne są w `manifest.json`.

## Jak wstawić do Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`). Skopiuj do `Assets` cały folder `koszykowka-a1` bez pliku blend, a potem ustaw w GLB `KOS_02` i `KOS_04` animację Legacy.
2. Skrypt `KoszykowkaSetup.cs` zostaw w folderze `Editor`. Utwórz pusty obiekt `KOSZYKOWKA_A1`, ustaw go na (582; 0,2071; 992), obrót 0, skala 1, i włóż pod niego 11 modułów na pozycji (0; 0; 0). Bez mnożnika skali miasta.
3. Uruchom Braxhorn > Koszykowka > 1. Ustaw import tekstur. Potem zaznacz `KOSZYKOWKA_A1` i uruchom 3. LOD, kolizje i znaczniki trafien. Bez kroku 3 widać naraz wszystkie LOD i zielone bryły kolizji.
4. Wytnij grunt miasta po obrysie z `Obrys_wyciecia.json` na głębokość 0,30 m. Trawnika, chodnika i jezdni w module nie ma.
5. Dzień i noc przełączają pozycje 4 i 5. Kałuże włącza pozycja 6.
6. W skrypcie `KoszykowkaKosz` przypisz Rigidbody piłki. Z kolizji piłki z `COL_BOX_Kosz_n_Tablica` wywołaj `OdbicieOdDeski()`.

Wejścia są na Y 0,000 (świat 0,2071), nawierzchnia na Y 0,040 (świat 0,2471).

## Moduły

- `KOS_01_Nawierzchnie.glb`: boiska, plac, rabaty, dekale.
- `KOS_02_Kosze.glb`: 3 kosze, siatki, obręcze, piłka.
- `KOS_03_Taras.glb`: taras na 40 osób.
- `KOS_04_Kiosk.glb`: bryła, wnętrze, rekwizyty, rolety, drzwi, przepustka.
- `KOS_05_Stolik_i_Tablice.glb`: zadaszenie, stolik, zegar, tablica wyników, ławki.
- `KOS_06_Maszty.glb`: 4 maszty, soczewki, światła.
- `KOS_07_Mala_Architektura.glb`: poidełko, stojaki, donice, ławki, kosze, barierki.
- `KOS_08_Zielen.glb`: 15 drzew, żywopłoty, trawy.
- `KOS_09_Kolizje.glb`: bryły kolizji.
- `KOS_10_Gniazda.glb`: punkty postaci i wejść.
- `KOS_11_Kaluze.glb`: kałuże po deszczu.

Osobno można wyłączyć `Kiosk_Wnetrze`, `Kiosk_Rekwizyty`, `Stolik_Rekwizyty`, `Przepustka`, `Pilka_Meczowa`, `Dekale_Slady_Butow`, `Dekale_Zabrudzenia` i `Kaluze_Po_Deszczu`. Bryła kiosku jest pełna bez wnętrza.

## Nazwy

- `…_LOD0`, `_LOD1`, `_LOD2`: poziomy szczegółowości pod wspólnym węzłem. Tafla tablicy, rolety, cyfry i kałuże mają jeden poziom.
- `COL_BOX_`, `COL_CAPSULE_`, `COL_CONVEX_`, `COL_MESH_`: kolizje. `COL_MESH_Podloze` to jedna ciągła siatka całego podłoża.
- `COL_CAPSULE_Obrecz_n_01…16`: obręcz z pustym środkiem, porusza się razem z obręczą.
- `TRIG_Gora_n`, `TRIG_Dol_n`: progi trafienia. Liczy się tylko przejście z góry na dół w ciągu 0,6 s.
- `GNIAZDO_…`, `Wejscie_Ulica`, `Wejscie_Arena`: punkty, oś +Z pokazuje kierunek patrzenia.

Sprężystość do materiałów fizycznych z testu: obręcz 0,62, tablica 0,72, podłoże 0,76. Piłka 0,62 kg, promień 0,1213 m.

## Mapy PBR

| Materiał | Zastosowanie | Powtórzenie w świecie | Piksele na metr | Mapy |
|---|---|---|---|---|
| `KOS_Nawierzchnia_Petrol / _Cegla / _Linie` | boiska 5 na 5 i 3 na 3 | 3,0 m | 1365 | BC ×3, wspólne N i ORM |
| `KOS_Kostka` | plac i przejście, kostka 40 × 20 cm | 4,0 m | 1024 | BC, N, ORM |
| `KOS_Beton` | obrzeża, taras, donice | 3,0 m | 1365 | BC, N, ORM |
| `KOS_Drewno` | siedziska, elewacja kiosku, 16 desek po 12,5 cm | 2,0 m | 2048 | BC, N, ORM |
| `KOS_Metal` | pasy: grafit, ocynk, pomarańcz obręczy, stal nierdzewna, petrol, biel, guma | 2,0 m wzdłuż U | 2048 | BC, N, ORM |
| `KOS_Gleba` | rabaty i misy drzew | 2,0 m | 2048 | BC, N, ORM |
| `KOS_Detale` | wspólny atlas: osłony, tablice, cyfry, plakaty, piłka, sznur, wnętrze kiosku | atlas | 478–4000 | BC, N, ORM, E |
| `KOS_Emisja` | te same mapy co KOS_Detale i mapa emisji | atlas | – | BC, N, ORM, E |
| `KOS_Szklo` | tablica 1,80 × 1,05 m, przezroczystość w alfie | 1,80 m | 2275 | BC (alfa), N, ORM |
| `KOS_Zielen` | wspólny atlas liści, traw i kory | atlas | ok. 900–1900 | BC (alfa), N, ORM |
| `KOS_Dekale` | ślady butów, plamy, kurz | 2,0 m na ćwiartkę | 1024 | BC (alfa), N, ORM |
| `KOS_Kaluze` | kałuże po deszczu, rzut działki | 64 × 92 m | 64 × 45 | BC (alfa) |
| `KOS_Maska_Zwilzenia` | maska deszczu, rzut działki | 64 × 92 m | 64 × 45 | R, G, B |

- `_BC`: kolor, sRGB. Alfa to przezroczystość (szkło, dekale, kałuże) albo wycięcie 0,5 (zieleń).
- `_N`: normalna w przestrzeni stycznej, liniowa, +Y w górę jak w Unity.
- `_ORM`: dane liniowe. R okluzja, G chropowatość, B metaliczność.
- `_E`: emisja, sRGB. W kolorze nie ma wypalonej poświaty. Cyfry, szyld, lampy i soczewki używają osobnego materiału `KOS_Emisja`.

**Chropowatość na gładkość w URP Lit:** gładkość = 1 − chropowatość, liczone w danych liniowych. Jedna mapa RGBA: R = ORM.B, G = ORM.R, B = 0, A = 1 − ORM.G. Wyłącz sRGB, podepnij ją do Metallic Map i Occlusion Map, Source = Metallic Alpha, suwak Smoothness = 1. Robi to pozycja 2 w menu. Shader z pakietu glTFast czyta ORM bez zmian.

**Maska zwilżenia:** `KOS_Maska_Zwilzenia`, dane liniowe, rzut z góry na całą działkę. R = zwilżenie, G = kałuże, B = odsłonięte niebo (0 pod dachem). Współrzędne: u = (X + 32) / 64, v = (Z + 46) / 92, te same są w drugim zestawie UV nawierzchni. Na renderach użyłem: kolor × (1 − 0,58 · R), chropowatość × (1 − 0,62 · R), w kałużach chropowatość 0,03 i siła normalnej × (1 − 0,97 · G).

Mapy policzyłem od razu w 4096 × 4096, bez powiększania i bez zdjęć.

**Licencja:** tekstury i siatki powstały od zera dla tego projektu. Można ich używać i zmieniać bez opłat i bez podpisu, także komercyjnie. Napisy złożone krojami Anton i Roboto (SIL Open Font License 1.1), w plikach są tylko gotowe obrazy liter.

## Ustalenia projektowe

- Taras stoi po stronie ulicy, widzowie patrzą na boisko i arenę. Wysokie drzewa są tylko na północnym i południowym skraju.
- Osłony słupów koszy stoją 3,06 m za linią końcową, a stopy 3,01 m, więc w pasie 3 m nic nie stoi.
- Trawnik na renderach to podgląd gruntu miasta. Arena w tle to neutralna bryła zastępcza, nie jej model.
