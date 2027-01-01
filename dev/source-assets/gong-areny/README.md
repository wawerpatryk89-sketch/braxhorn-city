# Gong areny: znak godzinę przed walką

Gotowe do wstawienia, ale **nie ustawione na mapie**. Miejsce wybiera właściciel. Zrobione w Blenderze 5.3 dla Unity 6 URP na PC.

Brązowy gong z rękawicą bokserską na ruchomym ramieniu, 4,98 m wysokości, cokół 4,5 × 1,7 m. **Nie wybija godzin.** Odzywa się tylko godzinę czasu gry przed walką w arenie, trzema uderzeniami. Godziny wybija wieża zegarowa (gałąź `claude/wieza-zegarowa-20270101`).

- `GONG_LOD0.glb`, `GONG_LOD1.glb`, `GONG_LOD2.glb`: model z teksturami, osiami ruchu i klipem `Uderzenie`.
- `GONG_KOLIZJE.glb`: bryły kolizji `KOL_…`, bez tekstur.
- `skrypt/Gong.cs`: działanie gongu. Zwykły skrypt gry, nie do `Assets/Editor`.
- `dzwiek/`: `gong_znak.wav` to znak przed walką. Pozostałe dwa są dodatkowe.
- `GONG.blend`: plik roboczy, czyta mapy z `tekstury/`.
- `ZESTAWIENIE.md`: wymiary, trójkąty, materiały, osie i opis skryptu.
- `GONG_demo.html`: podgląd działania w przeglądarce, nie idzie do gry.
- `widoki/`: rendery.

Pliki leżą w zwykłym gicie, bez LFS.

## Jak wstawić do Unity

1. Projekt Windows ma już glTFast 6.20.0. Wrzuć cztery pliki GLB i folder `dzwiek`.
2. Utwórz pusty obiekt `GONG` i wstaw pod niego wszystkie cztery modele z pozycją (0; 0; 0), obrotem 0 i skalą 1. Wymiary są rzeczywiste.
3. Na obiekcie `GONG` dodaj LODGroup z trzema poziomami: LOD0, LOD1, LOD2.
4. Obiektom `KOL_…` dodaj MeshCollider z opcją Convex i wyłącz Mesh Renderer. Bez tego widać bryły kolizji. `KOL_Uchwyt_interakcja` to strefa, nie ściana. Pomiń ją, jeśli gracz nie uderza w gong sam.
5. Na obiekcie `GONG` dodaj `Gong.cs` i AudioSource, w polu Uderzenie Znaku ustaw `gong_znak.wav`.
6. Gdy walka zostaje ustalona, wywołaj `ZaplanujWalke(20f)` dla 20:00. Co klatkę podawaj czas gry przez `UstawCzasGry(godzina)`.

Nie włączaj naraz klipu `Uderzenie` i skryptu, bo poruszają tymi samymi osiami.

Skrypt skompilowano i sprawdzono poza Unity. W edytorze nie był uruchamiany.
