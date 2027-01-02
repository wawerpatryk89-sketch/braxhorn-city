# Crimson Roadster · czerwony roadster na Windowsa

Model i paczka Unity są tylko w zamkniętej paczce. Pobranie na komputerze właściciela:

```text
pobierz miasto-crimson-roadster crimson-roadster
```

W `paczki/crimson-roadster`:

- `CrimsonRoadster.unitypackage`: model, tekstury 4K, dźwięk V8, jazda, spaliny. Przeciągnąć do okna Project. Prefab i scena demo budują się same (Tools > Crimson Roadster).
- `CrimsonRoadster.blend`: źródło, Blender 5.
- `render`: cztery zdjęcia 4K. `Silnik_V8_demo.mp3`: próbka dźwięku.
- `zrodla`: skrypty, z których powstał model, dźwięk i tekstury.
- `CZYTAJ.txt`: sterowanie i strojenie.

Kod C# jest też otwarty: `unity-tools/mistrzowie/crimson_roadster`.

**Przed wstawieniem do Miasta Mistrzów**

- Model jest w metrach 1:1. Świat gry ma skalę 1,294, nałożyć ją raz, razem z kołami i zawieszeniem.
- Trójkąty: 501 tys. z bliska, 117 tys. i 23 tys. z daleka. To wersja na Windowsa, na Androida trzeba osobnej.
- W edytorze Unity jeszcze nieuruchamiane. Skrypty kompilują się z bibliotekami Unity 2021, linijki tylko dla Unity 6 są niesprawdzone. Kod napędu przeszedł próbę poza Unity: 0–100 km/h w 4,8 s.
- Byk na masce jest wymodelowany z płaskiego logo, nie z `Braxhorn_Znaki_Aut.glb`. Do podmiany, gdy będzie dostępny.
