# Miasto Mistrzów: zwierzęta na wyspę

**9 sztuk: małpa, słoń, tygrys, żyrafa, hiena, zebra, krokodyl, żółw morski, żółw olbrzymi.** Unity 6.7, URP, Windows. Dźwięki mają na razie krokodyl i oba żółwie, reszta działa bez nich.

## Jak wgrać
1. W Package Manager dodaj `com.unity.cloud.gltfast`. Bez tego Unity nie otworzy plików GLB.
2. Pobierz całość: https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/miasto-zwierzeta.zip (około 410 MB), rozpakuj i skopiuj folder `Assets/Zwierzeta` do projektu.
3. Prefab zrobi się sam obok pliku GLB. Gdyby nie: menu **Zwierzeta > Zbuduj prefaby**.
4. Przeciągnij prefab na wyspę tyle razy, ile trzeba. Teren musi mieć collider. Każda sztuka ma trochę inną wielkość i zaczyna w innym momencie.

Zacznij od jednego zwierzęcia, np. słonia. **Całość nie była jeszcze uruchomiona w Unity 6.7.**

## Co jest w środku
Model GLB w metrach, przodem do osi Z, z materiałami PBR i teksturami 4096. Trzy poziomy szczegółów, około 79 tys., 39 tys. i 15–18 tys. trójkątów. Szkielet i 7 zapętlonych animacji w miejscu: Stoi, Rozglada_sie, Chodzi, Biegnie, Je, Spi, Reaguje.

| Zwierzę | Chód m/s | Bieg m/s |
|---|---|---|
| Małpa | 0,5 | 2 |
| Słoń | 1,1 | 3,2 |
| Tygrys | 1 | 7,2 |
| Żyrafa | 1,2 | 6 |
| Hiena | 0,92 | 5,8 |
| Zebra | 1,2 | 8,5 |
| Krokodyl | 0,65 | 2,8 |
| Żółw morski | 0,14 | 0,36 |
| Żółw olbrzymi | 0,14 | 0,3 |

Krokodyl ma dodatkową animację `Plywa` (1,1 m/s, punkt zerowy na powierzchni wody) i naprawdę otwierany pysk.

Żółw morski na plaży pełza, a w wodzie sam pływa (0,6 m/s, ucieka 1,6 m/s). Na prefabie zaznacz „W Wodzie” i wpisz „Poziom Wody”.

Żółw olbrzymi chowa się do skorupy, gdy gracz podejdzie na 2,4 m, i wychodzi, gdy gracz odejdzie na 4,5 m. Skrypt robi to sam.

Szczegóły są w `CZYTAJ.txt`, a pochodzenie modeli w `LICENCJE.txt` w folderze każdego zwierzęcia. Krokodyl i oba żółwie są zrobione od zera. Przed sprzedażą gry trzeba sprawdzić plan Tripo i Meshy, na którym powstała pozostała szóstka.

Ta gałąź jest osobna: ma tylko zwierzęta, bez kodu gry. Nie trzeba jej scalać. Z gita: `git fetch origin miasto-zwierzeta && git checkout FETCH_HEAD -- Assets/Zwierzeta`
