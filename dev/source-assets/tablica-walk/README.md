# Tablica walk z obracanymi klapkami

Gotowe do wstawienia, ale **nie ustawione na mapie**. Miejsce wybiera właściciel. Zrobione w Blenderze 5.3 dla Unity 6 URP na PC.

Dwustronna tablica jak na dawnych dworcach, 12,9 m wysokości, podest 16,8 × 3,7 m. Pokazuje najbliższą walkę, trwającą walkę i wynik. Klapki obracają się i terkoczą, na górze jest zegar z czasem gry, w nocy litery świecą.

**Sama z siebie nie wie nic o walkach.** Trzeba ją podłączyć do systemu walk trzema wywołaniami, opis niżej. Bez tego pokazuje stały przykład.

- `TABLICA_LOD0.glb`, `TABLICA_LOD1.glb`, `TABLICA_LOD2.glb`: model z teksturami, osiami zegara `OS_…` i znacznikami klapek `KL_…`.
- `TABLICA_KOLIZJE.glb`: bryły kolizji `KOL_…`, bez tekstur.
- `skrypt/TablicaWalk.cs`: klapki, dźwięk, zegar i światło. Zwykły skrypt gry, nie do `Assets/Editor`.
- `dzwiek/`: `terkot_petla.wav` (pętla) i `klapka_ostatnia.wav` (koniec obracania).
- `TABLICA.blend`: plik roboczy, czyta mapy z `tekstury/`.
- `ZESTAWIENIE.md`: wymiary, trójkąty, materiały i pełny opis skryptu.
- `TABLICA_demo.html`: podgląd działania w przeglądarce, nie idzie do gry.
- `widoki/`: rendery.

Pliki leżą w zwykłym gicie, bez LFS.

## Jak wstawić do Unity

1. Projekt Windows ma już glTFast 6.20.0. Wrzuć cztery pliki GLB i folder `dzwiek`.
2. Utwórz pusty obiekt `TABLICA` i wstaw pod niego wszystkie cztery modele z pozycją (0; 0; 0), obrotem 0 i skalą 1. Wymiary są rzeczywiste.
3. Na obiekcie `TABLICA` dodaj LODGroup z trzema poziomami: LOD0, LOD1, LOD2. Zrób to przed uruchomieniem skryptu, bo skrypt dopina ruchome klapki do wszystkich poziomów.
4. Obiektom `KOL_…` dodaj MeshCollider z opcją Convex i wyłącz Mesh Renderer. Bez tego widać bryły kolizji.
5. Na obiekcie `TABLICA` dodaj `TablicaWalk.cs` i AudioSource. W polu Terkot Petla ustaw `terkot_petla.wav`, w polu Ostatnia Klapka `klapka_ostatnia.wav`.
6. Ustaw tablicę **przodem do nadjeżdżających aut**, jak bilbord. Równolegle do ulicy tekst widać dopiero na wysokości tablicy.

## Jak podłączyć do walk

| Kiedy | Wywołanie |
|---|---|
| Walka ustalona | `PokazZapowiedz("Patryk Wawer", "Wiktor Żelazny", 20f, "Arena A1")` |
| Walka się zaczyna | `PokazTrwa()` |
| Walka się kończy | `PokazWynik(TablicaWalk.Rog.Czerwony, "KO", 3)` |
| Co klatkę | `UstawCzasGry(godzina)`, zegar i światło |
| Po wczytaniu gry | te same wywołania z `odRazu: true` |

Pierwszy zawodnik to czerwony narożnik, drugi niebieski. Wynik wisi 5 minut czasu rzeczywistego, zanim tablica pokaże następną zapowiedź. Następną walkę można podać od razu, poczeka w kolejce.

W chwili ustalenia walki wywołaj też `ZaplanujWalke(20f)` gongu areny (gałąź `claude/gong-areny-20270101`), a czas gry podawaj tak samo wieży zegarowej (gałąź `claude/wieza-zegarowa-20270101`).

Skrypt skompilowano i sprawdzono poza Unity. W edytorze nie był uruchamiany.
