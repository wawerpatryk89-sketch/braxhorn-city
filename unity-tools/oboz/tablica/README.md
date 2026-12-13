# BRAXHORN CAMP — tablica osiągnięć

## Model i plansze

Fizyczny model: `unity-city/Assets/Oboz/Tablica3D/BraxhornCampBoard.fbx`.
Edytowalne źródło: `unity-tools/oboz/tablica/BraxhornCampBoard.blend`.
Podgląd: `preview/BraxhornCampBoard.png`. Jest to render Blender/Cycles, nie zrzut Unity.

Model ma sześć siatek i 15 178 trójkątów. Wymiary źródła są w metrach:
ekran 4,8 × 2,7 m, obudowa szerokości 5,12 m, wysokość całkowita 3,76 m.
K = 1,294 stosuje wyłącznie instancja sceny. Siatka ekranu nazywa się `Screen`,
materiał `Braxhorn_Screen`, środek `(0, 2.25, -0.18)`, przód w kierunku −Z.
`model_audit.json` zawiera pomiar FBX po ponownym imporcie w Blenderze.

Cztery mapy PBR mają po 2048 × 2048 px. Albedo jest sRGB, normalna OpenGL,
mapy danych są liniowe. Mapa RMA zawiera R=roughness, G=metallic, B=AO.
Wersja dla Unity Standard ma R=metallic, A=smoothness. Nie trzeba zmieniać
kanałów oryginalnego obrazu. Materiały obudowy współdzielą atlas;
LED i ekran mają osobne materiały.

`ilustracje/` zawiera 27 wygenerowanych ilustracji dyscyplin. Ich oryginalny
rozmiar to 1254 × 1254 px; na planszy zajmują 816 × 816 px, więc nie są
powiększane do pozornego detalu 2K. `ilustracje.json` zapisuje źródła i hashe.
`render_plansze.py` składa dekorację i precyzyjny układ tabeli w 3840 × 2160 px.
Nazwiska, miejsca, terminy i wyniki nie są częścią bitmapy.

W `Assets/Resources/Oboz/TablicaPlansze/` jest 30 pełnych plansz: 28 kategorii
tabeli oraz osobne historie par sparingowych i turniejowych. Każda ma dziesięć
wierszy. Plan dnia używa ilustracji rozgrzewki; obie historie walk używają
ilustracji odpowiedniego rodzaju walki. W `plansze.json` są rozmiary i SHA-256.

## Podłączenie do gry

`BraxObozTablicaBudowa.Postaw` wstawia model przy placu zbiórki przed
przygotowaniem NavMesh. Sprawdza podłoże, prześwit, obudowę, podstawy i strefę
czytania. Nie ustawia tablicy w głównej osi szeregu zawodników. Raport
`tablica-placement-review.json` powstaje dopiero podczas normalnego składania
sceny w Unity. Trasa do tablicy jest również częścią raportu nawigacji ligi.

`BraxObozTablica` automatycznie zmienia kategorię co 10 sekund. Przy historii
walk najpierw przechodzi przez wszystkie strony danej kategorii. Podejście
od strony ekranu udostępnia interakcję. Otwarty podgląd pozwala wybrać dzień,
cały tydzień, kategorię, stronę par oraz poprzedni obóz. Pionowy ekran używa
czytelnej tabeli zamiast pomniejszania pełnego billboardu. Escape/Wstecz
pozostaje przyciskiem normalnej pauzy; po wznowieniu wraca otwarta tablica.

Wyniki są odczytywane przez czysty C# `BraxObozWidokTablicy` z dziennika ligi.
Brak próby oznacza puste pole. Wyświetlane są wszyscy uczestnicy, najlepszy
wynik wybranego dnia, rekord tygodnia i jawni liderzy obu okresów. Remisy
zachowują ex aequo; turniej korzysta z punktów, bilansu rund i wygranych.
Historie par pokazują dzień/rundę, obie osoby, wynik rund i zwycięzcę.
Gwiazdka oznacza rezultat symulacji rywali.

W pamięci utrzymywana jest jedna bieżąca plansza. Zmiana strony zwalnia starą
teksturę; otwarcie podglądu żąda mip 0 na tej teksturze, a zamknięcie oddaje
dobór mipów kamerze. To implementacja polityki, nie pomiar pamięci telefonu.
Import plansz zachowuje 4K/ASTC 4×4, a obudowy 2K/ASTC 4×4. Read/Write jest
wyłączone. Wielkość końcowego APK i zużycie VRAM wymagają faktycznego buildu.
Sam wniosek o mip 0 nie stanowi gwarancji rezydencji: budżet pamięci silnika
może zmienić wybrany poziom. API sprawdzone w dokumentacji Unity 6:
[requestedMipmapLevel](https://docs.unity3d.com/jp/current/ScriptReference/Texture2D-requestedMipmapLevel.html),
[ClearRequestedMipmapLevel](https://docs.unity3d.com/cn/current/ScriptReference/Texture2D.ClearRequestedMipmapLevel.html)
oraz [wymiary obrazu źródłowego](https://docs.unity3d.com/ja/current/ScriptReference/TextureImporter.GetSourceTextureWidthAndHeight.html).

## Odtworzenie grafiki

Z katalogu repozytorium, z CairoSVG w Pythonie:

```bash
python3 unity-tools/oboz/tablica/render_plansze.py
```

Generator modelu i podglądu jest w `blender/board.py`. Czysty model `.blend`
nie zawiera korekty prezentacyjnej sceny podglądu. Dodatkowy plik Studio.blend
jest lokalnym plikiem roboczym i nie służy do importu gry.

## Weryfikacja

```bash
dotnet run --project unity-tools/oboz/tests/LigaSimulation.csproj
dotnet run --project unity-tools/oboz/tests/RaceRegression.csproj
dotnet run --project unity-tools/oboz/tests/BoardSimulation.csproj
dotnet run --project unity-tools/oboz/tests/BoardSimulation.csproj -- --mips-only
```

Liga i bieg uruchamiają produkcyjną logikę C#. Harness tablicy używa rzeczywistych
plików produkcyjnych oraz zastępczych interfejsów Unity: potwierdza odczyt,
układ danych i cykl zasobów, nie potwierdza renderowania, kolizji ani dotyku
na telefonie. Nie wykonano testu Play Mode ani APK w ramach tej zmiany.
