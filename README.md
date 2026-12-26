# Miasto Mistrzów: zwierzęta na wyspę

**17 sztuk: papuga ara, bielik, puchacz, małpa, słoń, tygrys, żyrafa, hiena, zebra, krokodyl, żółw morski, żółw olbrzymi, trzy węże (boa, zielony pyton nadrzewny, wąż koralowy), rekin, krab.** Unity 6.7, URP, Windows. Wszystkie mają głos i odgłosy ruchu.

## Jak wgrać
1. W Package Manager dodaj `com.unity.cloud.gltfast`. Bez tego Unity nie otworzy plików GLB.
2. Pobierz całość: https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/miasto-zwierzeta.zip (około 790 MB), rozpakuj i skopiuj folder `Assets/Zwierzeta` do projektu.
3. Prefab zrobi się sam obok pliku GLB. Gdyby nie: menu **Zwierzeta > Zbuduj prefaby**.
4. Przeciągnij prefab na wyspę tyle razy, ile trzeba. Teren musi mieć collider. Każda sztuka ma trochę inną wielkość i zaczyna w innym momencie.

Zacznij od jednego zwierzęcia, np. słonia. **Całość nie była jeszcze uruchomiona w Unity 6.7.**

## Co jest w środku
Model GLB w metrach, przodem do osi Z, z materiałami PBR i teksturami 4096. Trzy poziomy szczegółów, około 69–79 tys., 36–39 tys. i 13–18 tys. trójkątów (węże i rekin 32–34 tys. w środkowym, krab 46, 23 i 9 tys., bielik 64, 33 i 12 tys., puchacz 74, 38 i 14 tys.). Szkielet i 7 zapętlonych animacji w miejscu: Stoi, Rozglada_sie, Chodzi, Biegnie, Je, Spi, Reaguje.

| Zwierzę | Chód m/s | Bieg m/s |
|---|---|---|
| Ara | 0,22 | 0,7 |
| Bielik | 0,36 | 1,25 |
| Puchacz | 0,26 | 0,9 |
| Małpa | 0,5 | 2 |
| Słoń | 1,1 | 3,2 |
| Tygrys | 1 | 7,2 |
| Żyrafa | 1,2 | 6 |
| Hiena | 0,92 | 5,8 |
| Zebra | 1,2 | 8,5 |
| Krokodyl | 0,65 | 2,8 |
| Żółw morski | 0,14 | 0,36 |
| Żółw olbrzymi | 0,14 | 0,3 |
| Boa | 0,25 | 0,7 |
| Zielony pyton | 0,16 | 0,45 |
| Wąż koralowy | 0,16 | 0,5 |
| Rekin (pływa) | 1,1 | 5,2 |
| Krab (bokiem) | 0,15 | 1,15 |

Ara dodatkowo lata: `Start`, `Leci`, `Ladowanie`. Skrypt robi to sam, gdy gracz podejdzie.

Bielik krąży wysoko nad wyspą, nurkuje po rybę (do 19 m/s), wraca z nią na gałąź i zjada. Śpi, woła prawdziwym głosem i odlatuje, gdy gracz podejdzie na 5 m. Na prefabie wpisz „Poziom Wody”, a do pola „Grzedy” przeciągnij puste obiekty ustawione na gałęziach i skałach. Na wyspę wystarczą 2–4 sztuki.

Puchacz w dzień śpi, a w nocy huka, lata prawie bezszelestnie i łapie myszy. Siedząc wodzi głową za graczem. Noc rozpoznaje po głównym świetle sceny, a gdy gra ma własny zegar, porę ustawia się w polu „Pora Dnia”. Grzędy jak u bielika. Na wyspę wystarczą 2–3 sztuki, najlepiej w lesie.

Krokodyl ma dodatkową animację `Plywa` (1,1 m/s, punkt zerowy na powierzchni wody) i naprawdę otwierany pysk.

Żółw morski na plaży pełza, a w wodzie sam pływa (0,6 m/s, ucieka 1,6 m/s). Na prefabie zaznacz „W Wodzie” i wpisz „Poziom Wody”.

Żółw olbrzymi chowa się do skorupy, gdy gracz podejdzie na 2,4 m, i wychodzi, gdy gracz odejdzie na 4,5 m. Skrypt robi to sam.

Węże pełzają po ziemi i same wchodzą na drzewa: owijają się dookoła pnia, odpoczywają na górze i schodzą. Pień musi mieć pionowy `CapsuleCollider`. Węża na gałęzi ustawia się polem „Na Galezi” na prefabie.

Rekin pływa sam. Na prefabie wpisz „Poziom Wody”, a do pola „Ugryzienie” podepnij odbieranie życia. Krąży wokół gracza z płetwą nad wodą, atakuje, a czasem wyskakuje z wody.

Krab chodzi bokiem, a przed graczem ucieka albo zakopuje się w piasku. Na plażę można dać 10–20 sztuk.

Kilka nagrań wymaga podania autora. Gotowy tekst do napisów końcowych jest w `Assets/Zwierzeta/PODPISY.txt`.

Szczegóły są w `CZYTAJ.txt`, a pochodzenie modeli w `LICENCJE.txt` w folderze każdego zwierzęcia. Ara, bielik, puchacz, krokodyl, oba żółwie, węże, rekin i krab są zrobione od zera. Przed sprzedażą gry trzeba sprawdzić plan Tripo i Meshy, na którym powstała pozostała szóstka.

Ta gałąź jest osobna: ma tylko zwierzęta, bez kodu gry. Nie trzeba jej scalać. Z gita: `git fetch origin miasto-zwierzeta && git checkout FETCH_HEAD -- Assets/Zwierzeta`
