# Miasto Mistrzów: zwierzęta na wyspę

**7 sztuk: małpa, słoń, tygrys, żyrafa, hiena, zebra, krokodyl.** Unity 6.7, URP, Windows. Dźwięki ma na razie tylko krokodyl, reszta działa bez nich.

## Jak wgrać
1. W Package Manager dodaj `com.unity.cloud.gltfast`. Bez tego Unity nie otworzy plików GLB.
2. Pobierz całość: https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/miasto-zwierzeta.zip (około 310 MB), rozpakuj i skopiuj folder `Assets/Zwierzeta` do projektu.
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

Krokodyl ma dodatkową animację `Plywa` (1,1 m/s, punkt zerowy na powierzchni wody) i naprawdę otwierany pysk.

Szczegóły są w `CZYTAJ.txt`, a pochodzenie modeli w `LICENCJE.txt` w folderze każdego zwierzęcia. Krokodyl jest zrobiony od zera. Przed sprzedażą gry trzeba sprawdzić plan Tripo i Meshy, na którym powstała pozostała szóstka.

Ta gałąź jest osobna: ma tylko zwierzęta, bez kodu gry. Nie trzeba jej scalać. Z gita: `git fetch origin miasto-zwierzeta && git checkout FETCH_HEAD -- Assets/Zwierzeta`
