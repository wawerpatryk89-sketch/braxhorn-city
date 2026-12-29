# MIASTO MISTRZÓW: kładka nad promenadą

Zamknięta paczka dla wykonawcy wersji Windows. Otwiera ją tylko komputer właściciela
(`unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1`).

| Paczka | Stan | Otwarcie |
|---|---|---|
| `kladka` | **wersja 2 (30.12)**: łuk zamiast wiaduktu PANORAMA V2, rampy bez schodów, taras, huśtawki, siatka, LOD0–LOD2, kolizje, 57 punktów dla ludzi | `pobierz_paczke.ps1 miasto-kladka kladka` |

Punkty 55 i 58 z listy życzeń. Zawartość odpowiada folderowi `Assets`:

- `Braxhorn/Kladka/KladkaPromenada.glb`: model w pozycjach świata, `miejsca.json`: punkty „usiądź”, „pohuśtaj się”, „popatrz”
- `Editor/Mistrzowie/BraxKladkaPromenada.cs`: wstawianie zamiast `BraxNabrzezeMM127.Panorama`
- `Braxhorn/Kladka/PRZEKAZANIE_KLADKA.md`: **najpierw to przeczytać**: wymiary, dawne i nowe nazwy, co odłączyć
- `Zrodlo~` i `Zdjecia~`: plik Blendera i zdjęcia; Unity pomija te foldery

**Stan:** model nie był jeszcze oglądany w Unity, a skrypt nie był uruchamiany. Zdjęcia są z Blendera.

**Przed usunięciem starego wiaduktu** sprawdzić, czy fontanna nie jest częścią `PanoramaV2.glb` (nazwy 08 i 09). Jeśli jest, zostawić ją osobno.

Zmierzyć klatki przed i po w tym samym miejscu, w dzień i z auta (`OBRAZ_I_PLYNNOSC.md`).
