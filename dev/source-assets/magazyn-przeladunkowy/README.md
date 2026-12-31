# Magazyn przeładunkowy (zachodni skraj Bartodziejów)

Kompletny obiekt na działce 42 × 46 m, zrobiony w Blenderze 5.3.1 dla Unity URP na PC. Nie jest ustawiony na mapie.

- `Magazyn_Przeladunkowy.glb`: model z teksturami, LOD0–LOD2, kolizjami, światłami i animacjami bram i drzwi.
- `Magazyn_Przeladunkowy.blend`: plik roboczy ze scenami `DZIEN` i `NOC`, tekstury w środku.
- `MagazynSetup.cs`: skrypt do `Assets/Editor`, ustawia LODGroup i kolidery. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `Rzut_wymiary_tor_wyjazdu.pdf`: rzut z wymiarami i torem dostawczaka.
- `Raport_importu.md`: wymiary po ponownym imporcie GLB, osie i zakresy ruchu części.
- `widoki/`: rendery w dzień i w nocy.

GLB i blend są w Git LFS. Po sklonowaniu pobierz je poleceniem `git lfs pull`.
