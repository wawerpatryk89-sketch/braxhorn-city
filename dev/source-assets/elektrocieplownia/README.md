# Elektrociepłownia

Gotowa do wstawienia, ale **nie ustawiona na mapie**. Miejsce wybiera właściciel. Zrobiona w Blenderze 5.3 dla Unity 6 URP na PC.

Cały zakład z kominami 200 i 150 m, chłodnią 96 m, kotłownią i maszynownią, do której się wchodzi. Para wygina się zgodnie z wiatrem, po zmroku błyskają czerwone światła na kominach. Ciężarówka BRAXHORN dowozi węgiel: wjeżdża bramą, cofa pod hałdę, wysypuje i wyjeżdża. Teren w ogrodzeniu ma **420 × 315 m**, więc potrzebuje miejsca na skraju miasta.

Ma własną misję przykładową „Zasłona pary" (6 celów). Po wstawieniu na mapę jest wyłączona.

- `unity/Elektrocieplownia/`: cały folder do `Assets/`, razem z plikami `.meta`. Modele FBX z LOD0-LOD2, tekstury 4K, skrypty, shadery, dźwięki i narzędzie, które składa prefab.
- `ELEKTROCIEPLOWNIA.blend`: plik roboczy, czyta mapy z `unity/Elektrocieplownia/Textures`.
- `ZESTAWIENIE.md`: wymiary, trójkąty, materiały, punkty misji i opis skryptów.
- `zrodla/`: skrypty Pythona, z których powstały modele, tekstury i dźwięki. Nie idą do gry.
- `widoki/`: rendery z Blendera i film ze zmianą wiatru. Parę na nich liczy ten sam skrypt `SteamSim.cs`, który jest w paczce.

Pliki leżą w zwykłym gicie, bez LFS.

## Jak wstawić do Unity

1. Skopiuj `unity/Elektrocieplownia` do `Assets/Elektrocieplownia` razem z plikami `.meta`.
2. Otwórz scenę miasta i wybierz `Tools > Elektrociepłownia > Wstaw do otwartej sceny`. Za pierwszym razem narzędzie ustawia import tekstur 4K, tworzy materiały i składa `Elektrocieplownia.prefab`, więc potrwa to dłużej.
3. Ustaw obiekt `Elektrocieplownia` na mapie. Skala 1, wymiary są rzeczywiste. Front z bramą patrzy na -Z, północ zakładu to +Z.
4. Zostaw wyłączone obiekty `Surroundings` i `TreeBelts`. To pola, droga i drzewa ze sceny demo, na mapie przykryłyby miasto.
5. W URP ustaw Rendering Path na Forward+ albo Deferred. Na placu jest 27 latarni.
6. Ciężarówka jest częścią prefabu i zaczyna kurs sama. Trasa zaczyna się 280 m na południe od bramy. Jeśli tam stoi miasto, ustaw `startAt` w `CoalTruck` na około 250, wtedy auto pojawia się pod bramą.
7. Co klatkę podawaj czas gry: `PlantNight.Instance.UstawCzasGry(godzina)`. Noc trwa od 19:00 do 6:00, tak jak w wieży zegarowej i tablicy walk.

Żeby najpierw obejrzeć całość osobno: `Tools > Elektrociepłownia > Zbuduj scenę demo z misją`, potem Play.

## Jak podłączyć do gry

| Kiedy | Wywołanie |
|---|---|
| Co klatkę | `PlantNight.Instance.UstawCzasGry(godzina)` |
| Zmiana pogody | `PlantWind.Instance.SetWind(skadWieje, mNaSekunde, czasPrzejscia)` |
| Start misji | ustaw `player` w `PowerPlantMission`, potem `Begin()` |
| Przycisk „użyj" | `Interact()` w `PowerPlantMission`, zwraca `true`, gdy cel zaliczony |
| Wynik misji | zdarzenia `onMissionCompleted` i `onMissionFailed` w Inspectorze |
| Strażnik patrzy na gracza | `SteamPlume.Occlusion(oczy, gracz) > 0.6f` znaczy, że zasłania go para |
| Odcięcie prądu | `PlantNight.Instance.SetPower(false)` |
| Ciężarówka: kurs na żądanie, zdarzenia, jazda po mieście | opis w `ZESTAWIENIE.md`, rozdział Ciężarówka |

Skrypty są w przestrzeni nazw `Elektrocieplownia`, więc nie zderzą się z resztą gry. `DemoPlayer` i napisy misji (`showHud`) służą tylko do sceny demo.

## Do sprawdzenia i do zrobienia

- **W edytorze Unity nic z tego nie było uruchamiane.** Skrypty kompilują się z bibliotekami Unity 2021, para, wiatr i trasa ciężarówki są przetestowane poza Unity, ścianki modelu sprawdzone z 24 kamer, a nowej ciężarówki z 8. Import, materiały URP, prefab i wydajność trzeba sprawdzić na PC.
- **Tekstury są wygenerowane, nie z listy właściciela.** Zamienniki z `MATERIALY-WLASCICIELA.md` podaje `ZESTAWIENIE.md`.
- **Android nie jest przygotowany.** Tekstury 4K, 27 latarni i duże powierzchnie pary są ustawione pod PC.
