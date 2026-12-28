# BRAXHORN CITY · Studio głosów PL

**Gałąź robocza dla Claude’a i Codexa.** Projekt pobieraj oddzielnie od gry. Nie scalaj tej gałęzi z grą. Kod jest w [studio](studio), komplet z danymi w zaszyfrowanej [paczce Windows](pc/glosy-sound-pl.json). Wydanie służy do wyboru obsady.

[**Pobierz ZIP gałęzi**](https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/glosy-sound-pl.zip) · [**Instrukcja dla Windows**](CZYTAJ.md) · [**Lista postaci**](studio/postacie.csv)

## Claude może zacząć od razu

Potrzebny jest Python 3.10 lub nowszy. Bez dodatkowych bibliotek. Pobierz powyższy ZIP albo wykonaj poniższe polecenia w oddzielnym katalogu.

```sh
git clone --depth 1 --single-branch --branch glosy-sound-pl https://github.com/wawerpatryk89-sketch/braxhorn-city.git glosy-sound-pl
cd glosy-sound-pl/studio
python3 studio.py start
python3 studio.py postacie
```

Na Windows uruchom **studio/START.cmd** albo użyj `py -3` zamiast `python3`. Start utworzy lokalnie puste tabele, jeśli ich jeszcze nie ma. Nie kasuje wcześniejszych wpisów.

1. Claude wpisuje dokładną polską wypowiedź do `teksty.csv`. Każdy wiersz łączy postać, tekst i unikalną nazwę WAV. Zachowaj nazwy z tabeli gry, również numer kwestii. Umieść w cudzysłowie tekst zawierający przecinek. Wewnętrzny cudzysłów podwój. Zapisz jako UTF-8. Używaj wyłącznie słów do przeczytania.
2. W opcjonalnym `scena.csv` wybierz zestaw `teksty`, tę samą postać i nazwę pliku, początek w milisekundach od początku rozmowy oraz zmianę głośności w dB. Równe czasy i nakładanie się głosów są dozwolone. Wartość 0 dB pozostawia poziom nagrania. Struktura tabel jest w [szablonach](studio/szablony).
3. Uruchom `python3 studio.py sprawdz`. Napraw wskazane wiersze. Potem `python3 studio.py oddaj` przygotuje **Do_Sound.zip** tylko z dwiema tabelami produkcyjnymi. Każda paczka zawiera pełny aktualny scenariusz. Jeśli poprzedni ZIP ma zostać zachowany, zmień mu nazwę przed następnym eksportem.
4. Przekaż ZIP prywatnie do sesji Codex z Sound i przypisaniami postaci. Nie publikuj scenariusza, danych konta ani identyfikatorów w tym publicznym repozytorium.

## Nagrania i odbiór

Komputer właściciela może [otworzyć pełny zestaw](CZYTAJ.md) dotychczasowym kluczem Windows. W prywatnym katalogu studia po sprawdzeniu treści obu tabel uruchom `python3 studio.py przyjmij /sciezka/Do_Sound.zip --zastap`. Powstanie kopia poprzednich CSV. Nagrania i stan wcześniejszych zleceń pozostaną na miejscu. Gdy autor pracuje od razu w prywatnym katalogu na tej samej maszynie, wystarczy edycja tabel bez pośredniego ZIP-a.

Polecenie dla sesji Codexa z podłączonym Sound i dostępem do tych samych profili brzmi „Nagraj nowe i zmienione wiersze z teksty.csv według AGENTS.md. Odsłuchaj każdą kwestię”. Kod przekazuje tekst do Sound bez parafrazy. Każde wykonanie trzeba sprawdzić słowo w słowo. Kolejka pomija zgodne pliki, porównując dane, parametry głosu i sumy WAV. Brak dostępu do Sound zatrzymuje syntezę. Samo pobranie kodu nie przyznaje uprawnień do profili.

W katalogu z odebranymi WAV uruchom `python3 scena.py`. Dostaniesz wspólny odsłuch i oś czasu JSON w folderze `Scena`. Do Unity użyj zaakceptowanych osobnych WAV. Oś obejmuje wejścia całych kwestii, animacja ust jest osobnym etapem.

## Kontrola

```sh
python3 -m unittest discover -s testy -b
```

W trybie autora działa 8 testów. Dalsze 16 wymaga plików z prywatnego pakietu. Testy i walidacja nie wywołują generatora. Oryginalny mechanizm składania zleceń Sound oraz narzędzia panelu i synchronizacji znajdują się w kodzie źródłowym tej gałęzi.
