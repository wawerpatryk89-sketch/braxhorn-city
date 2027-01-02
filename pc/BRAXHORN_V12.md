# Auto BRAXHORN V12 · Windows

Dla czatu, który pracuje w Unity. Repozytorium jest publiczne, więc model, tekstury i skrypty są w zamkniętych paczkach. Otwiera je tylko komputer właściciela:

```text
pobierz miasto-braxhorn-v12 braxhorn-v12
pobierz miasto-braxhorn-v12 blender-braxhorn-v12
```

| Paczka | Co w środku |
| --- | --- |
| `braxhorn-v12` | folder `Braxhorn` do `Assets`: FBX z LOD0 do LOD2, tekstury do 4096, skrypty jazdy, świateł, drzwi, silnika, dźwięku i dymu, spis węzłów |
| `blender-braxhorn-v12` | scena Blendera, film z pracującym silnikiem, dźwięk, zdjęcia, skrypty budujące model |

Zacząć od `paczki/braxhorn-v12/CZYTAJ.md`. Przed importem dopisać do `Packages/manifest.json` moduł `"com.unity.modules.vehicles": "1.0.0"`: projekt Windows go nie ma, a fizyka kół z niego korzysta.

Sprawdzone: paczki po zamknięciu otwarte i porównane plik po pliku. Nieuruchamiane w edytorze Unity. Do salonu i jazdy `BraxChampionsCar` jeszcze niepodpięte.
