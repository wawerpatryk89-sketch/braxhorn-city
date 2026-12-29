# OBRAZ I PŁYNNOŚĆ: co ma być i czego nie ruszać

Dla każdego, kto przejmuje grę po tym czacie (właściciel, 29.12.2026, 19:07: „wszystkie ważne informacje o jakości obrazu, jak to ma chodzić, zapisywać dla innych wykonawców, żeby nie było znowu poprawiania”). Liczby pochodzą z pomiarów na jego komputerze, nie z oceny na oko.

## Zasady
1. **Nic nowego nie wchodzi do miasta, zanim nie ma pomiaru przed i po w tym samym miejscu.** 29.12 park wieżowców wszedł prosto do działającego miasta i właściciel stracił przez to wieczór.
2. **Cel: 50 klatek, także w aucie**, przy pełnej ostrości. Nie ratować klatek gorszym obrazem: od razu to widzi.
3. Nie zmieniać jakości obrazu na żywo, gdy on patrzy. Zanim gra się zatrzyma albo zacznie mrugać, napisać mu to.
4. Mierzyć w dzień (`pora 1300`). W nocy nic nie widzi i słusznie się złości.
5. Przed graniem po budowaniu sceny zawsze `restart` Unity z otwartą małą sceną (`otworz Mistrzowie_Start`). Druga gra bez restartu zjada pamięć.

## Sprzęt
Shadow PC: 8 rdzeni EPYC 9354, **16 GB RAM**, RTX 2000 Ada 15 GB, Unity 6000.7.1f1 URP, Direct3D 11, gra w edytorze na 1920×1080. Ogląda na telewizorze Samsung przez Chromecast HD z aplikacją Shadow (najwyżej 1080p, obraz skompresowany).
- Karta mieści grafikę na styk: Windows pokazuje 14,4–15,0 z 15,1 GB (`komputer`). Licznik Unity pokazuje więcej, bo liczy też kopie.
- RAM jest wąskim gardłem przy wczytywaniu: Unity rezerwuje 45 GB, w pamięci mieści się 4–5 GB, reszta idzie na dysk. Dlatego sprzątanie pamięci (`Resources.UnloadUnusedAssets`) w czasie jazdy zatrzymywało grę.
- Zwykle ogranicza **procesor** (główny wątek), a nie karta.

## Ustawienia, które mają zostać
| Rzecz | Ustawienie | Uwaga |
|---|---|---|
| Wygładzanie | DLSS 4 w trybie DLAA, model K, pełna rozdzielczość | niższa rozdzielczość daje mało, a rozmywa |
| Tekstury | najwyższe, doczytywanie do 7–8 GB | miasto chce 7,4 GB, mieści się |
| Cienie słońca | 4 kaskady, 4096, do 260 j. | koszt ok. 2 ms |
| Przyciemnienie w kątach (SSAO), odbicia na ekranie (SSR) | włączone | po 2–4 ms, do sprawdzenia po poprawkach procesora |
| Szczegóły z daleka (`lodBias`) | 3,4 | zejście do 2 nie dało nic |
| Naklejki (Decal) | wyłączone, gdy żadnej nie ma | `BraxOszczednoscMM` |
| Widok sceny Unity | zamknięty w czasie gry | otwarty zabiera ok. 20 ms |

## Co naprawdę kosztowało (29.12.2026)
- **Liczba zleceń rysowania.** Z ulicy w stronę portu 57 tysięcy na klatkę = 95 ms (10 klatek). W drugą stronę 6 tysięcy = 31 ms. Powód: 11 jachtów i 10 motorówek to prawie 7 tysięcy osobnych części, promenada i wille drugie tyle, dwie trzecie mniejsze niż pół procenta ekranu.
  Rozwiązanie: `BraxKepkiMM.cs` łączy po wczytaniu rzeczy z jednego miejsca albo z jednego jachtu we wspólne siatki. Do 50 j. widać oryginały, dalej kępkę. Po tym 39 ms w tym samym miejscu.
- **Łodzie kołyszące się poza wzrokiem** co klatkę przesuwały tysiące części i kolizji (`BraxVessel.cs`, dalej niż 130 j. stoją).
- **254 osoby z „licz także poza ekranem”** (`updateWhenOffscreen`), teraz tylko w kadrze.
- **Przeszukiwanie całego miasta przy każdej dzielnicy**: postacie, okna nocne, materiały. Teraz tylko nowa scena. Nowych skryptów z `FindObjectsByType` po wczytaniu sceny nie dodawać.
- GPU Resident Drawer w ciężkim widoku zabierał 26 z 95 ms. Sprawdzić jeszcze raz po kępkach.

## Jak mierzyć (pilot, w czasie gry)
`stan`, `ile kierunki` (osiem stron), `ile ciezkie0` (co ile zabiera, widok przytrzymany), `ile kto` (co jest w kadrze), `kepki` (stan, `kepki 0/1` wyłącza i włącza), `profil 1` … `profil 0`, `pamiec`, `komputer`.
