# Baza_04: baza utrzymania dróg

Park przemysłowy na działce 84 × 48 m, 12 obiektów, podziemia z pięcioma zejściami i trasy po dachach. Zrobiony w Blenderze 5.3.1 dla Unity URP na PC. Nie jest ustawiony na mapie i nie był uruchamiany w Unity.

- `Baza_04.blend`: edytowalny plik roboczy, korzysta z tekstur z folderu `Tekstury/`.
- `Baza_04_*.glb`: modele w jednym układzie współrzędnych, LOD0 do LOD2. Każdy budynek i jego wnętrze osobno, osobno też teren, ogrodzenie, rekwizyty, światła, punkty i kolizje (`Baza_04_Kolizje.glb`).
- `Baza_04_Podglad_1K.glb`: cały park w jednym pliku z teksturami 1K, tylko do szybkiego obejrzenia. Nie wstawiaj go do sceny razem z modułami.
- `Tekstury/`: mapy PBR 4K. Modele szukają ich w tym folderze, więc trzymaj go obok plików GLB.
- `Dokumentacja/README.md`: pełny opis, import, wymiary, elementy ruchome, światła, współrzędne otworów w terenie.
- `Dokumentacja/Baza_04_Rzut_i_tory.pdf`: rzut z wymiarami, podziemia, tory dostawczaka i trasy gracza.
- `Dokumentacja/Baza_04_LOD_i_kolizje.cs.txt`: pomocniczy skrypt edytora do LODGroup i koliderów, nie był uruchamiany w Unity.
- `Rendery/`: ujęcia w dzień, o zmierzchu i w nocy oraz plansze zamknięte i otwarte.

## Przed wstawieniem do sceny

1. Teren pod działką trzeba obniżyć do około −3,8 m albo wyciąć w nim otwory w miejscach zejść, inaczej zasłoni kanały.
2. Środek frontu działki na poziomie gruntu to punkt (0, 0, 0). X w prawo, Z w głąb, 1 jednostka = 1 m.
3. Import GLB nie tworzy LODGroup ani koliderów, trzeba je dodać.

GLB, blend i tekstury są w Git LFS. Po sklonowaniu pobierz je poleceniem `git lfs pull`. Przycisk Download ZIP na GitHubie może dać zamiast nich same małe wskaźniki.
