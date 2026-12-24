# Fale przy brzegu (wersja na komputer): ZAAKCEPTOWANE 24.12.2026 o 18:26, do przeniesienia do gry w następnej aktualizacji

Film pokazany właścicielowi 24.12.2026 (trzecia wersja: czysta zielona fala, piana tylko na grzbiecie, wbieganie na piasek). To nie jest jeszcze gra: ten sam ruch i ten sam wygląd trzeba przenieść na kartę graficzną w Unity.

- `sim.c`: ruch wody w pasie 62 m od brzegu (równania płytkiej wody, siatka 10 cm), łamanie z nachylenia czoła fali, piana i zawirowania unoszone prądem (siatka 5 cm), krople i mgiełka. W grze: compute shader / RenderTexture.
- `swiat.py`: dno z łachą piasku, fala nadchodząca z morza (8 okresów, powtarza się co 128 m wzdłuż brzegu).
- `tekstury.py`: tekstury piany (okrągłe dziury, bez wielokątów), grubej piany i drobnych fal wiatrowych.
- `gl.py`: cieniowanie wody, piany, piasku i nieba (GLSL, do przepisania na HLSL w `Braxhorn/ChampionsMorze`; 1 m = 2,589 jednostki).
- `film.py 46.3 8 1920 1080 1.25 30 fale.mp4` (z wody) i `VF=34 PLAZA=1 film.py 47.2 8 …` (z plaży): filmy pokazane właścicielowi; `dzwiek.py`: szum przyboju z siły łamania.

Budowanie: `gcc -O3 -march=native -ffast-math -fopenmp -shared -fPIC sim.c -o sim.so -lm`, potem `python3 tekstury.py`.
