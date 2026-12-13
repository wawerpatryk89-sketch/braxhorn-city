# Obóz — naprawa wczytywania istniejących zasobów, 13.12.2026

## Zakres i stan

Baza: `b9aa8002135c9c5479e181bf0f2bf058ed7df1db`.
Audyt dotyczy braków potwierdzonych w rzeczywistym generowaniu #71
([run 49052611535](https://github.com/wawerpatryk89-sketch/braxhorn-city/actions/runs/49052611535)).
Trwający #72 używa bazy b9aa800; niniejszych poprawek nie można dopisać do już rozpoczętego wykonania.

Poprzednia naprawa b9aa800 rozdzieliła przygotowanie świata i budowę APK na dwa
procesy Unity oraz przeniosła trwały zapis świata przed BuildPlayer. #71 został
zabity kodem 137 podczas otwierania sceny w BuildPlayer. Jest to zgodne z presją
pamięci, ale sam kod 137 nie dowodzi OOM bez danych systemowych. Z #71 zachowała
się Library/Bee, nie nowy kompletny świat ani APK.

## Potwierdzone przyczyny i zmiany

1. **Ochroniarz 56f0f236:** pobranie źródła było poprawne, ale CharacterPath odrzucał
   jego ID. Lista dopuszczonych identyfikatorów obejmuje teraz obu ochroniarzy.
   Brak gotowej paczki MR nadal powoduje użycie oryginalnych osobnych map.
2. **Ochroniarz 1c96d333:** przypięta paczka v3 ma `MetalSmooth.png`, a importer
   rozpoznawał ją wyłącznie jako metallic. Obsługuje teraz R=metallic oraz
   A=smoothness; roughness jest dokładnym 255-A. Brak kanału A pozostaje jawnym
   błędem integralności. Nie powstaje zastępcza płaska mapa.
3. **Kucharka:** log potwierdza pobranie ośmiu źródeł i wcześniejsze importy
   `f110_body_color.png`, po których LoadAssetAtPath<Texture2D> zwrócił null.
   Loader normalizuje Texture2D, typ i sRGB oraz wymusza synchroniczny import.
   Dodano diagnostykę rzeczywistego typu assetu. Stary log nie pozwala ustalić,
   czy był to konkretnie Cubemap; tego nie uznajemy za udowodnione.
4. **Sześć skakanek i jedna gruszka na stojaku:** siedem rekordów ustawienia
   korzysta z dwóch modeli. Workflow nie dostarczał dwóch istniejących paczek
   sklepu. Selektywny instalator odtwarza dokładnie 2 GLB i 6 map z przypiętego
   R1 `3517bfa41c3519b03c8b1cabd9ae837d3ba0a3c0`, kontroluje SHA-256 i wszystkie
   zewnętrzne zależności GLB, zachowuje istniejące źródła i GUID-y. Najpierw
   weryfikuje obie paczki, potem zapisuje. Odszyfrowane źródła nie trafiają do git.

Dostawa sprzętu jest podpięta do trzech trybów tworzących nowy świat: APK,
scene-only i export-candidate. Nie zmienia update-from-base.

## Dowody zachowania źródeł i jakości

- Odczytano rzeczywistą paczkę `Postac_1c96d333_T_20261115_v3.zip`:
  15 950 142 B, SHA-256 `d31dea30024b8904dedb076e3c763ed0e9a38eecd8f9bf1ff42fe9d1118c74ff`.
- Wynikowe basecolor, normal, metallic i roughness mają 2048x2048 i są zgodne
  piksel po pikselu z oryginalną paczką Tripo właściciela. Maksymalna różnica=0.
- FBX v3 pozostaje identyczny bajtowo:
  `102cc912ba75733cb171e202f272644b3f714bf5609a8e933fd467d069cdd550`.
- Import sześciu map sklepu: Texture2D, kolor sRGB, normal/MR liniowe dla glTF,
  mipmapy, ASTC_4x4, limit Android 2048. Nie zmienia pikseli plików źródłowych.
  Limit 2048 nie dowodzi rozdzielczości źródła: CI wypisuje rzeczywiste wymiary
  każdej mapy i osobno ostrzega o źródle poniżej 2K. Nie zastosowano upscale.
- Nie zmieniono współrzędnych siedmiu ustawień, geometrii modeli, UV, kolorów,
  skali postaci, logiki ćwiczeń, kamer, cieni ani LOD.
- GetVersion importera pozostaje 9, aby nie unieważnić importu całego obozu.
  Nowo dostarczone dwa katalogi mają deterministyczne metadane. Zmiany C#
  unieważniają zapis starego świata przez istniejący BraxObozBuild.Inputs().

## Weryfikacja

- Pełny run_source_tests_strict: **569 + 2 testy PASS, 0 skip, 0 failures, 0 errors**.
- C# syntax/local scopes: **387 plików, 0 błędów**. To nie kompilacja Unity.
- Testy samego walidatora: **14 PASS**.
- PBR packing: **3 PASS**.
- Po dodaniu odczytu wymiarów ponownie wykonano dotknięte testy dostawy:
  **7 PASS**. Sprawdzają atomowość weryfikacji obu paczek, obce zależności,
  odmowę nadpisania źródła, zachowanie GUID i pokrycie wszystkich 7 ustawień.
- YAML, składnia bloków Bash oraz git diff --check: PASS.

Nie wykonywano dodatkowego pełnego Unity, importu ani IL2CPP jako testu.
Rzeczywiste odszyfrowanie dwóch paczek sklepu, import Unity, widoczność nowych
instancji, pamięć, APK i obraz na urządzeniu wymagają właściwego przebiegu.

## Pozostałe elementy wyposażenia

Stara lista H nie jest listą braków w całym obozie. Lampy stołówki/domków,
lampy nowej hali, beczki areny leśnej i skrzynie placu już powstają z kodu.
Nadal nie znaleziono podpiętych: gongu, beczek i opraw starego oktagonu,
opraw przy dojściach, opraw w saunie/medycznym/magazynie/łaźni, osobnego pieca
sauny, balii, apteczki, skrzyń magazynu usługowego oraz syfonu umywalki korytowej.
Listy H z 7.11 zawierają kandydatów PENDING, nie odebrane modele. Nie wybrano
nowych zamienników i nie ukryto tych ostrzeżeń. Nie jest to dowód, że właściciel
nigdy nie dostarczył odpowiednich plików pod innymi nazwami lub w paczkach.

## Dalszy przebieg

Nie przerywać #72 ani nie uruchamiać jego duplikatu. Poprawkę włączyć do gałęzi
Obozu po sprawdzeniu aktualnego SHA i stanu wykonywania. Kolejny APK uruchomić
z `expected_sha` równym rzeczywistemu commitowi, `quality_review=false`,
`first_install=false`, `content_action=none`. Zweryfikować nowy zapis świata
przed eksportem APK; nie ogłaszać odbioru gry na podstawie testów źródłowych.
