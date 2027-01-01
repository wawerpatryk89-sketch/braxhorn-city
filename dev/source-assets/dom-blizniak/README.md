# Dom bliźniak z wnętrzem i podwórkiem

Dom dwulokalowy odtworzony ze zdjęcia właściciela, dla Unity URP na Windowsie. Zrobiony w Blenderze 5.3. Nie jest ustawiony na mapie.

| Plik | Zawartość | Trójkąty |
|---|---|---|
| `Dom_01_Bryla.gltf` | ściany, dach, okna, drzwi, bramy garażowe, obie połówki | 71 tys. |
| `Dom_02_Wnetrze.gltf` | 12 grup na połówkę (pokoje, schody, ściany), wszystko umeblowane | 1,76 mln |
| `Dom_03_Podworko.gltf` | ogrodzenie, brama, furtki, podjazd, patio, tarasy, rabaty, bryły żywopłotów | 169 tys. |
| `punkty.json` | pozycje 50 świateł, 179 roślin i 13 żywopłotów w układzie Unity | – |
| `Dom_blizniak.blend` | plik roboczy: sceny dzień, wnętrza i wieczór, 21 kamer | – |
| `widoki/` | 01–09 rendery z Blendera, 10–12 podgląd plików glTF po ponownym imporcie | – |

Pliki `.gltf`, `.bin` i folder `textures` muszą leżeć razem. Nic nie jest w Git LFS.

## Jak pobrać tylko ten folder

Całe repozytorium waży około 77 GB, więc nie klonuj go w całości:

```
git clone --depth 1 --filter=blob:none --sparse --branch claude/dom-blizniak-20270101 https://github.com/wawerpatryk89-sketch/braxhorn-city
cd braxhorn-city
git sparse-checkout set dev/source-assets/dom-blizniak
```

## Jak wstawić do Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`) i skopiuj cały folder do `Assets`.
2. Wstaw trzy pliki `.gltf` w punkt (0; 0; 0), w skali 1. Mają wspólny początek i pasują do siebie.
3. Początek zestawu to środek frontowej krawędzi działki na poziomie gruntu. Przód patrzy na −Z.
4. Światła i rośliny ustaw według `punkty.json`. W plikach glTF ich nie ma.

## Wymiary po ponownym imporcie

| Element | Wymiar |
|---|---|
| Działka | 31 × 38 m |
| Dom po licu ścian | 14,8 × 12,4 m |
| Dach z okapem i rynnami | 16,3 × 13,9 m |
| Kalenica | 9,5 m |
| Podłoga parteru / piętra | 0,15 m / 3,15 m |
| Lico frontu od ogrodzenia | 11,0 m |
| Brama wjazdowa / furtki | 4,4 m / 1,04 m |
| Drzwi wejściowe | 1,1 × 2,25 m |
| Brama garażowa | 2,45 × 2,45 m |

Walidator glTF Khronos: 0 błędów we wszystkich trzech plikach. Wymiary domu są oszacowane z proporcji na zdjęciu, a układ pokoi jest propozycją.

## Czego nie ma

- **LOD-ów, kolizji i animacji drzwi.** Skrzydła drzwi, bramy i furtki są osobnymi obiektami, ale oś obrotu mają na środku spodu, nie w zawiasie.
- **Trawy, liści i drzew.** W Blenderze to miliony instancji, za ciężkie do gry. Zamiast nich są zielone bryły żywopłotów i pozycje w `punkty.json`.
- **Ulicy i sąsiedniego domu.** Są tylko w pliku Blendera.
- **Testu w Unity.** Pliki sprawdzałem ponownym importem do Blendera, nie w edytorze Unity.

## Na co uważać

- Prawa połówka to lustrzane odbicie: 211 obiektów wnętrza i 44 bryły ma skalę −1 w osi X.
- Wnętrza obu połówek mają razem 1,76 mln trójkątów. Każda grupa (`Lewa_03_Kuchnia`, `Prawa_08_Sypialnia` itd.) jest osobnym węzłem, więc można ją doczytywać albo wyłączać.
- Tekstury: 137 map 4K i 105 map 2K w `textures`, do tego 26 map koloru 4K w `textures/kolor` dla Unity.
- Z listy `MATERIALY-WLASCICIELA.md` użyte są tylko `rough_linen` i `waffle_pique_cotton`. Pozostałe tekstury dobrałem do zdjęcia, też z Poly Haven (CC0).
