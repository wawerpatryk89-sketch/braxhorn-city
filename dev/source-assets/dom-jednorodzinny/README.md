# Dom jednorodzinny z garażem, wnętrzem i podwórkiem

Kompletny obiekt na działce 30 × 30 m, zrobiony w Blenderze 5.3 dla Unity URP na PC. Nie jest ustawiony na mapie.

- `Dom_Jednorodzinny.glb`: model do gry z teksturami, LOD0–LOD2, kolizjami, światłami i animacjami drzwi, bramy garażowej, bramy wjazdowej i furtki.
- `widoki/`: dwa zdjęcia wzorcowe. Tak ma wyglądać w grze.
- `DomJednorodzinnySetup.cs`: skrypt do `Assets/Editor`, ustawia LODGroup, kolidery, lampy i trawę bez cienia. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `Dom_Rzut_wymiary.pdf`: działka, parter i piętro z wymiarami.
- `Raport_importu.md`: wymiary zmierzone w gotowym GLB, osie i zakresy ruchu, trójkąty, pamięć tekstur.
- `Dom_jednorodzinny.blend` + `textures/`: plik roboczy, tekstury czyta z folderu obok.
- `zrodla/`: skrypty budowy, w `zrodla/gra/` skrypty wersji do gry.

GLB jest w Git LFS. Po sklonowaniu pobierz go poleceniem `git lfs pull`.

## Jak wstawić do Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`) i wrzuć `Dom_Jednorodzinny.glb` do projektu.
2. Wstaw model na scenę z obrotem 0 i w skali 1. Wymiary są rzeczywiste, **bez mnożnika skali miasta**.
3. Włóż `DomJednorodzinnySetup.cs` do `Assets/Editor`, zaznacz model i wybierz Braxhorn > Dom jednorodzinny > 1. LOD i kolizje. Bez tego widać naraz wszystkie poziomy szczegółowości i zielone bryły kolizji.
4. Wybierz 2. Dzien albo 3. Noc.
5. Porównaj widok z `widoki/01_Front_4K.jpg`.

Początek zestawu (0; 0; 0) to środek frontowej krawędzi działki na poziomie gruntu, przód patrzy na −Z. Drzewa w tle, ulica i chodnik są tylko na zdjęciach: daje je miasto. Miejsce na mapie wybiera właściciel.

Materiały i modele wyposażenia: Poly Haven i ambientCG, licencja CC0.
