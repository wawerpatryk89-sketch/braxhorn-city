# Miasto Mistrzów: Wyspa Zwierząt (zaszyfrowana)

Cała wyspa safari: teren, klify, groty, woda, budynki z wnętrzami, rośliny, kolizje, punkty startowe i miejsca dla zwierząt. Do tego jeep w 8 kolorach z dźwiękiem silnika, skuter i łódź. Unity 6.7, URP, Windows, modele GLB z mapami PBR, 1 jednostka = 1 metr.

Pliki są zaszyfrowane tak samo jak budynki z R1. Potrzebny jest ten sam sekret `KLUCZ`. Nie ma go tutaj i nie wolno go nigdzie publikować.

## Jak wgrać

1. Pobierz tę gałąź (około 560 MB):

   `git clone --depth 1 --single-branch -b miasto-wyspa https://github.com/wawerpatryk89-sketch/braxhorn-city wyspa-paczka`

2. Ustaw zmienną środowiskową `KLUCZ` i uruchom w folderze `wyspa-paczka`:

   `python otworz.py ../wyspa-otwarta`

   Potrzebny jest Python 3.12 lub nowszy i Git. Skrypt sprawdza wszystkie części i 200 plików. Na czas otwierania potrzeba około 2 GB miejsca.

3. Skopiuj `wyspa-otwarta/WyspaZwierzat` do `Assets/` i zacznij od `INSTRUKCJA.md`. Potrzebny jest pakiet `com.unity.cloud.gltfast`.

## Co trzeba wiedzieć

- **Całość nie była jeszcze uruchomiona w Unity.** Pełna lista jest w środku, w `NIESPRAWDZONE.md`. Licencje są w `LICENCJE.md`, zawartość w `SPIS.md`.
- Koła, wycieraczki, kierownica i lusterka są osobnymi częściami. Ruch trzeba podłączyć w kodzie gry.
- Skuter i łódź nie mają własnego dźwięku silnika.
- Zwierzęta są na gałęzi `miasto-zwierzeta`, a miejsca dla nich w `Dane/zwierzeta_punkty.json`.
- Deszczu i wody morskiej tu nie ma, bo gra ma swoje.

Ta gałąź jest osobna: ma tylko wyspę, bez kodu gry. Nie trzeba jej scalać.
