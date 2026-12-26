# Miasto Mistrzów: Champion Arena z zewnątrz (zaszyfrowana)

Budynek areny z zewnątrz, wejście, plac i strefa dostaw. Bez wnętrza: zostaje to, które jest w grze. Unity 6.7, URP, Windows, model GLB z mapami PBR 4K, 1 jednostka = 1 metr.

Pliki są zaszyfrowane tak samo jak Wyspa Zwierząt i budynki z R1. Potrzebny jest ten sam sekret `KLUCZ`. Nie ma go tutaj i nie wolno go nigdzie publikować.

## Jak wgrać

1. Pobierz tę gałąź (około 460 MB):

   `git clone --depth 1 --single-branch -b miasto-arena https://github.com/wawerpatryk89-sketch/braxhorn-city arena-paczka`

2. Ustaw zmienną środowiskową `KLUCZ` i uruchom w folderze `arena-paczka`:

   `python otworz.py ../arena-otwarta`

   Potrzebny jest Python 3.12 lub nowszy i Git. Skrypt sprawdza wszystkie części i pliki. Na czas otwierania potrzeba około 2 GB miejsca.

3. Skopiuj `arena-otwarta/ChampionArena` do `Assets/` i zacznij od `INSTRUKCJA_DLA_WYKONAWCY.md`. Potrzebny jest pakiet `com.unity.cloud.gltfast`.

## Co jest w środku

| Plik | Co to jest |
|---|---|
| `ChampionArena/INSTRUKCJA_DLA_WYKONAWCY.md` | ustawienie, LOD, kolizja, neony, światła nocne, lista odbioru |
| `ChampionArena/champion_arena.glb` | cały model z teksturami |
| `champion_arena_tekstury_4K.zip` | osobne mapy 4K i opis materiałów, zostaw poza `Assets/` |

## Co trzeba wiedzieć

- **Model nie był jeszcze uruchomiony w Unity.**
- Siłę świecenia neonów i światła nocne trzeba ustawić ręcznie, wartości są w instrukcji.

Ta gałąź jest osobna: ma tylko arenę, bez kodu gry. Nie trzeba jej scalać.
