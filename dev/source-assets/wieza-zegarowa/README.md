# Wieża zegarowa z dzwonem

Gotowe do wstawienia, ale **nie ustawione na mapie**. Miejsce wybiera właściciel. Zrobione w Blenderze 5.3 dla Unity 6 URP na PC.

Wieża art déco z wapienia, 42,8 m wysokości, podstawa 11,7 × 11,7 m. Cztery tarcze pokazują czas gry, dzwon wybija pełne godziny, po zmroku rozjaśniają się tarcze, okna i lampy. Wnętrza nie ma, drzwi się nie otwierają.

- `WIEZA_LOD0.glb`, `WIEZA_LOD1.glb`, `WIEZA_LOD2.glb`: model z teksturami, osiami ruchu i próbką bicia `Bicie_3`.
- `WIEZA_KOLIZJE.glb`: bryły kolizji `KOL_…`, bez tekstur.
- `skrypt/WiezaZegarowa.cs`: wskazówki, bicie godzin i światła. Zwykły skrypt gry, nie do `Assets/Editor`.
- `dzwiek/dzwon_wiezy.wav`: jedno uderzenie dzwonu.
- `WIEZA.blend`: plik roboczy, czyta mapy z `tekstury/`.
- `ZESTAWIENIE.md`: wymiary, trójkąty, materiały, osie i opis skryptu.
- `WIEZA_demo.html`: podgląd działania w przeglądarce, nie idzie do gry.
- `widoki/`: rendery. Ulica, niebo i reflektory są tylko w podglądzie.

Pliki leżą w zwykłym gicie, bez LFS.

## Jak wstawić do Unity

1. Projekt Windows ma już glTFast 6.20.0. Wrzuć cztery pliki GLB i folder `dzwiek`.
2. Utwórz pusty obiekt `WIEZA` i wstaw pod niego wszystkie cztery modele z pozycją (0; 0; 0), obrotem 0 i skalą 1. Wymiary są rzeczywiste.
3. Na obiekcie `WIEZA` dodaj LODGroup z trzema poziomami: LOD0, LOD1, LOD2.
4. Obiektom `KOL_…` dodaj MeshCollider z opcją Convex i wyłącz Mesh Renderer. Bez tego widać bryły kolizji. `KOL_Drzwi_interakcja` to strefa przed drzwiami, nie ściana. Ustaw ją jako trigger albo pomiń.
5. Na obiekcie `WIEZA` dodaj `WiezaZegarowa.cs` i AudioSource, w polu Uderzenie Dzwonu ustaw `dzwon_wiezy.wav`.
6. Co klatkę podawaj czas gry przez `UstawCzasGry(godzina)`. Reszta działa sama.
7. Reflektory podświetlające mury w nocy postaw w scenie. Model ma tylko świecące tarcze, okna i lampy.

Nie włączaj naraz klipu `Bicie_3` i skryptu, bo poruszają tymi samymi osiami.

Gong areny (gałąź `claude/gong-areny-20270101`) sam czeka, aż wieża skończy bić, więc dźwięki się nie nakładają.

Skrypt skompilowano i sprawdzono poza Unity. W edytorze nie był uruchamiany.
