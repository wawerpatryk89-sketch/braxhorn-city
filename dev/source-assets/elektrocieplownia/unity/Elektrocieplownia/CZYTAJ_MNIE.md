# Elektrociepłownia do Unity

Zakład w skali 1:1 (1 jednostka = 1 m), z parą zależną od wiatru, czerwonymi światłami przeszkodowymi i misją nocną.

## Start

1. `Assets > Import Package > Custom Package...` i wybierz `Elektrocieplownia.unitypackage`.
2. Menu `Tools > Elektrociepłownia > Zbuduj scenę demo z misją`. Pierwszy raz trwa dłużej, bo Unity kompresuje tekstury 4K.
3. Wciśnij Play.

Do własnej sceny: `Tools > Elektrociepłownia > Wstaw do otwartej sceny`. Skrypt użyje wtedy Twojego słońca, nie uruchomi misji sam i wyłączy pola z drzewami, które są tłem sceny demo.

Wymagania: Unity 2021.3 LTS lub nowszy, URP albo Built-in. HDRP nie jest obsługiwane. W URP ustaw Rendering Path na Forward+ albo Deferred, bo na placu świeci 27 latarni.

| Klawisz | Działanie |
|---|---|
| WASD, mysz, Shift, Spacja | chodzenie, bieg, skok |
| E | użyj |
| F | lot (Spacja w górę, Ctrl w dół) |
| N | dzień / noc |
| Z, X | obrót wiatru o 45 stopni |

## Skrypty

| Skrypt | Do czego służy |
|---|---|
| `PlantWind` | kierunek, siła, porywy, samoczynna zmiana wiatru |
| `SteamPlume` | jedno źródło pary; `SetOutput(0..3)` zakręca lub zwiększa upust |
| `ObstacleLights` | światła przeszkodowe: błyskowe i stałe, `SetPower(bool)` |
| `PlantNight` | pora dnia, okna, latarnie, zasilanie całego zakładu |
| `PowerPlantMission` | kolejka celów z `UnityEvent`, edycja w Inspectorze |
| `CoalTruck` | ciężarówka z węglem: kursy, wysyp, światła, drzwi, wycieraczki; `StartRun()`, `Prowadz(...)`, `UstawWanne(...)` |
| `TruckDriver` | gracz wsiada i prowadzi ciężarówkę |
| `TruckCab` | zegary i lusterka w kabinie |
| `Gra/CiezarowkaWMiescie` | ciężarówka jako auto miasta BRAXHORN, po dodaniu symbolu `BRAXHORN_MIASTO` |
| `PlantAudio` | dźwięki zakładu: wiatr według prędkości, syk według upustu, maszyny według zasilania, syrena po odcięciu prądu |
| `DemoPlayer` | gracz testowy, podmień na swojego |

Kierunek wiatru to strona, z której wieje: 0 = północ (+Z), 90 = wschód (+X).

## Przykłady

```csharp
using Elektrocieplownia;

PlantWind.Instance.SetWind(90f, 9f, 10f);          // wiatr ze wschodu, 9 m/s, przejście 10 s
PlantNight.Instance.SetPower(false);               // gasną lampy, okna i czerwone światła
PlantNight.Instance.UstawCzasGry(godzina);         // co klatkę, noc od 19:00 do 6:00

// strażnik nie widzi gracza przez parę
bool ukryty = SteamPlume.Occlusion(oczyStraznika.position, gracz.position) > 0.6f;

// własny przycisk interakcji
if (mission.Interact()) { /* cel zaliczony */ }
```

## Ciężarówka

W scenie demo pierwszy kurs rusza po 8 sekundach. Auto wjeżdża bramą, cofa pod hałdę, wysypuje węgiel i wyjeżdża. Gdy staniesz mu na drodze, zahamuje i zatrąbi.

Druga ciężarówka stoi przed bramą i czeka na Ciebie. Podejdź do drzwi kierowcy i wciśnij E.

| Klawisz | Działanie |
|---|---|
| WASD, Spacja | jazda, hamulec ręczny |
| V | widok z kabiny lub z zewnątrz |
| L, K, G, B | światła, halogeny, lampy robocze, kogut |
| Z, C, X | kierunkowskazy, awaryjne |
| H, J, I | klakson, wycieraczki, silnik |
| T, Y | wanna w górę, w dół |
| E, O | wysiądź, pomoc |

Samą ciężarówkę wstawisz przez `Tools > Elektrociepłownia > Wstaw samą ciężarówkę`.

Żeby lakier, chrom i szyby odbijały otoczenie, włącz `Realtime Reflection Probes` w Project Settings > Quality. Bez tego odbijają niebo sceny.

## Misja „Zasłona pary"

1. Przejdź przez bramę nr 1.
2. Odkręć zawór przy rurociągu. Para leci z wiatrem, więc od kierunku wiatru zależy, która strona jest osłonięta.
3. Odetnij zasilanie w rozdzielni. Gasną czerwone światła i latarnie.
4. Wejdź do maszynowni.
5. Utrzymaj nastawnię przez 15 s. Zasilanie wraca.
6. Opuść teren.

## Dźwięki

Folder `Audio`: 7 pętli zakładu (wiatr, maszynownia, transformator, syk pary, para z komina, woda w chłodni, syrena), 9 pętli ciężarówki (silnik na postoju i w jeździe, toczenie, cofanie, hydraulika, wysyp, kierunkowskaz, wycieraczki, trzymany klakson) oraz efekty: zawór, zasilanie, zaliczony cel, kroki, hamulec, klakson, klapa, drzwi, rozruch. WAV, 48 kHz, mono. Zostały zsyntetyzowane na potrzeby tej paczki, bez cudzych nagrań. Każdy plik możesz podmienić na własny o tej samej nazwie.

## Wydajność

- Trójkąty całej sceny: około 743 tys. (LOD0), 137 tys. (LOD1), 33 tys. (LOD2), a z drugą ciężarówką przed bramą o 520 tys. więcej. Z tego 520 tys. to ciężarówka oglądana z bliska.
- Za ciężko na karcie z małą pamięcią: `Tools > Elektrociepłownia > Tekstury 2K`.
- Para: zmniejsz `Rate` w `SteamPlume`. Podnieś wtedy trochę `Opacity`.
- Bloom w post-processingu wzmacnia okna i lampy, ale nie jest wymagany.
