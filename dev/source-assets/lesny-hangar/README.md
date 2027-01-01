# Leśny hangar sprzętu (skraj lasu na północnym zachodzie)

Kompletny obiekt na działce 32 × 36 m, zrobiony w Blenderze 5.3 dla Unity URP na PC. Nie jest ustawiony na mapie.

- `Braxhorn_LesnyHangar.glb`: model z teksturami, LOD0–LOD2, kolizjami, światłami i animacjami bram, drzwi i furtek.
- `Braxhorn_LesnyHangar.blend`: plik roboczy ze scenami `DZIEN` i `NOC`, tekstury w środku.
- `LesnyHangarSetup.cs`: skrypt do `Assets/Editor`, ustawia LODGroup, kolidery, lampy i grupę `KLIMAT`. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `LesnyHangar_Rzut.pdf`: rzut z wymiarami, torem wyjazdu, przekrojem i osiami części ruchomych.
- `Raport_importu.md`: wymiary po ponownym imporcie GLB, sprawdzenia, osie i zakresy ruchu.
- `widoki/`: rendery w dzień, o zmierzchu i w nocy. `widoki/bez_klimatu/`: starsze rendery samego hangaru, bez grupy `KLIMAT`.

GLB i blend są w Git LFS. Po sklonowaniu pobierz je poleceniem `git lfs pull`.

## Jak wstawić do Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`) i wrzuć GLB do projektu.
2. Wstaw model na scenę w skali 1. Wymiary są rzeczywiste, **bez mnożnika skali miasta**.
3. Włóż `LesnyHangarSetup.cs` do `Assets/Editor`, zaznacz model i wybierz Braxhorn > Lesny hangar > 1. LOD i kolizje. Bez tego widać naraz wszystkie poziomy szczegółowości i zielone bryły kolizji.
4. Wybierz 2. Dzien albo 3. Noc.
5. Wyrównaj teren pod działką. Początek zestawu (0; 0; 0) to środek frontowej krawędzi działki na poziomie gruntu, przód patrzy na −Z.

Miejsce na mapie wybiera właściciel. Las, dojazd, mgłę i poświatę lamp robi się po stronie gry: na renderach są tylko w podglądzie.
