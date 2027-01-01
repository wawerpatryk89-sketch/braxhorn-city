# TABLICA WALK: zestawienie

Miejska tablica z obracanymi klapkami, jak na dawnych dworcach. Pokazuje najbliższą walkę, trwającą walkę i wynik. Dwustronna: obie strony pokazują to samo.

## Wymiary

| Wymiar | Wartość |
|---|---|
| Wysokość z iglicą | 12,9 m |
| Podest | 16,8 × 3,7 m |
| Dół tablicy nad ziemią | 4,1 m |
| Klapki | 4 wiersze po 18 znaków na stronę, znak 0,56 × 0,86 m |
| Wysokość litery | 0,56 m |
| Zegar | dwie tarcze, średnica 2 m |

- 1 jednostka = 1 m, skala 1, 1, 1. Punkt początkowy (0, 0, 0): środek spodu podestu.
- Przód: oś -Y w Blenderze.
- **Ustawienie przy ulicy:** przodem do nadjeżdżających aut, tak jak bilbord, nie równolegle do jezdni. Przy ustawieniu równoległym tekst widać dopiero na wysokości tablicy.

## Uruchomienie w grze

1. Modele TABLICA_LOD0, LOD1, LOD2 i KOLIZJE umieść pod jednym pustym obiektem, pozycja 0, obrót 0, skala 1.
2. Dodaj LODGroup z trzema poziomami, **zanim** ruszy skrypt. Skrypt sam dopina ruchome klapki do wszystkich poziomów.
3. Dodaj `skrypt/TablicaWalk.cs` i AudioSource. W polach ustaw `terkot_petla.wav` i `klapka_ostatnia.wav`.
4. Obiektom `KOL_…` dodaj MeshCollider z opcją Convex i wyłącz Mesh Renderer.
5. Wywołuj z gry:

| Kiedy | Wywołanie |
|---|---|
| Walka ustalona | `PokazZapowiedz("Patryk Wawer", "Wiktor Żelazny", 20f, "Arena A1")` |
| Walka się zaczyna | `PokazTrwa()` |
| Walka się kończy | `PokazWynik(TablicaWalk.Rog.Czerwony, "KO", 3)` |
| Remis | `PokazWynik(TablicaWalk.Rog.Remis, "PUNKTY")` |
| Walka odwołana | `PokazOdwolanie()` |
| Co klatkę | `UstawCzasGry(13.5f)`, czyli 13:30 na zegarze, do tego światło nocne |
| Po wczytaniu gry | te same wywołania z `odRazu: true`, bez obracania |
| Inny tekst | `UstawWiersz(0, "TURNIEJ", zloty: true)` |

Pierwszy zawodnik stoi w czerwonym narożniku, drugi w niebieskim. Zwycięzca dostaje złote litery i gwiazdę zamiast rękawicy.

## Jak to działa

- Skrypt chowa klapki `Klapki_…` z modelu i rysuje w tym samym miejscu ruchome, z tym samym materiałem. Miejsce bierze ze znaczników `KL_…`. Bez skryptu tablica pokazuje stały przykład.
- Każde okienko przerzuca kolejne znaki, tylko w przód, 18 na sekundę (`tempo`). Cała zmiana trwa do około 4,7 s.
- Świeży wynik wisi 5 minut czasu rzeczywistego (`wynikMinSekund`), nawet gdy gra od razu poda następną walkę. Start tej walki pokazuje się bez czekania.
- Dalej niż 250 m od kamery tekst zmienia się od razu, bez obracania (`zasiegAnimacji`).
- Działają wszystkie polskie litery. Obce znaki zamienia na podstawowe: MÜLLER na MULLER.
- Nazwisko mieści 16 znaków. Dłuższe skraca: WŁADYSŁAW JĘDRZEJEWSKI na W. JĘDRZEJEWSKI.
- Wiersz wyniku mieści 18 znaków razem z rundą, więc długi sposób, na przykład DYSKWALIFIKACJA z numerem rundy, zostanie ucięty. Lepiej podać krótszy albo rundę 0.
- Nocą (od 19:00 do 6:00) świecą litery, zegar, napis i lampy. To świecenie materiałów. Prawdziwych lamp model nie ma, trzeba je postawić w scenie.
- Dźwięk w AudioSource: Spatial Blend 1, Min Distance około 12 m, Max Distance około 120 m.
- Jeśli wskazówki zegara chodzą w złą stronę, zmień `znakObrotu` z -1 na 1. Jeśli na klapkach są złe znaki, zaznacz `teksturaOdGory`. Przy glTFast nie powinno być to potrzebne.

Skrypt skompilowano i sprawdzono poza Unity: zapowiedź, start, wynik, remis, kolejka, zmiany w trakcie obracania, 60, 24 i 10 kl./s. **W samym Unity nie był uruchamiany.**

## Trójkąty

| Element | LOD0 | LOD1 | LOD2 |
|---|---|---|---|
| Podest | 136 | 24 | 24 |
| Słupy z latarniami | 6 980 | 2 434 | 1 080 |
| Korpus | 1 092 | 374 | 330 |
| Panel z okienkami, rama, daszek | 8 388 | 2 796 | 212 |
| Zegar i litery | 7 738 | 3 080 | 1 568 |
| Liny ringu | 2 328 | 744 | 48 |
| Klapki w spoczynku (144) | 576 | 576 | 288 |
| Wskazówki (4) | 440 | 280 | 216 |
| **Razem** | **27 678** | **10 308** | **3 766** |

- Ruchome klapki ze skryptu: 2 siatki po 1 008 trójkątów, 2 wywołania rysowania.
- Zgodność obrysu z LOD0: LOD1 99,8%, LOD2 99,1%.
- Kolizje: 15 brył wypukłych, 222 trójkątów. Pod tablicą nie da się przejść, bo drogę zamykają liny (`KOL_Liny`).

## Materiały

| Materiał | Zastosowanie | Mapy |
|---|---|---|
| Klapki | 140 znaków: białe i złote | 4096 px, Normal i ORM 2048 px |
| Wapien | słupy | 4096 px, powtarzalny |
| Granit | podest, cokoły | 2048 px, powtarzalny |
| Skora | poduszki narożników, liny | 2048 px |
| Emalia | obudowa tablicy | 1024 px, powtarzalny |
| StareZloto, Braz | ramy, żebra, litery, wskazówki | 1024 px, powtarzalne |
| Tarcza | zegar, z mapą świecenia | 1024 px |
| Stal | zaczepy klapek, tuleje lin | 512 px, powtarzalny |
| Napis | litery MIASTO MISTRZÓW, mapy StareZloto, świeci nocą | 1024 px |
| Swiatlo | latarnie, listwy świetlne | sam kolor świecenia |

- Mapy: BaseColor (sRGB), Normal (OpenGL, Y+), ORM (R = AO, G = chropowatość, B = metaliczność). Klapki świecą własną mapą BaseColor.
- UVMap: tekstury. UV2_Swiatlo: oświetlenie, bez nakładania.

Font na klapkach: Barlow Semi Condensed. Font napisu i zegara: Anton. Oba na licencji OFL. Dźwięki są zsyntetyzowane, bez cudzych nagrań.
