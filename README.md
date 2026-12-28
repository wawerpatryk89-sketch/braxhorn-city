# BRAXHORN CITY · Studio głosów PL

> **GPT: bieżące zlecenie nagrań jest w [ZADANIE.md](ZADANIE.md).** Teksty, emocje i tempo są gotowe, nagrania wracają zamkniętą paczką w katalogu `zwrot`.

## Generowanie głosu przez Claude’a

[**Pobierz kod**](https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/glosy-sound-pl.zip) · [**Start dla Claude’a**](CLAUDE.md) · [**Edytor i nagrywanie**](lokalne/README.md)

W oddzielnym katalogu uruchom poniższe polecenia. Na Windows zamiast python3 możesz użyć py -3.

```sh
git clone --depth 1 --single-branch --branch glosy-sound-pl https://github.com/wawerpatryk89-sketch/braxhorn-city.git glosy-sound-pl
cd glosy-sound-pl/lokalne
python3 instaluj.py
node glos.cjs --lista
```

Do wypowiedzenia jednej kwestii służy `node glos.cjs Brax "Tekst do wypowiedzenia" wynik.wav`. Aby otworzyć okno z przyciskiem „Mów”, uruchom `python3 otworz.py`. Lokalny edytor i polecenie używają tych samych polskich modeli Piper, 21 ustawień i profili JSON. Samodzielna synteza działa bez kluczy i dostępu do Sound. Całość pozostaje poza główną gałęzią gry.

## Osobny tryb Sound

**Claude może przygotować i zmontować rozmowę bez klucza Windows.** Właściciel nagrywa kwestie w sesji z Sound. Dla Claude’a wystarczą kod w [studio](studio) i zwrócone prywatnie nagrania. Pobranie gałęzi nie daje dostępu do konta Sound.

| Kto | Czynność | Wynik |
| --- | --- | --- |
| Claude | `python3 studio.py oddaj` | `Do_Sound.zip` z tekstem i wejściami |
| Właściciel | Przyjęcie tekstów, nagranie w Sound i odsłuch | Osobne WAV |
| Właściciel | `python3 studio.py zwroc` w aktualnym prywatnym studiu lub [polecenie dla starszej paczki](CZYTAJ.md) | `Dla_Claude.zip` z WAV i spisem |
| Claude | `python3 studio.py odbierz Dla_Claude.zip`, potem `python3 scena.py` | Odsłuch i oś czasu |

Obie paczki pozostają lokalne. Przekazuj je prywatnie. Na Windows w katalogu autora działają też **ZAPISZ_ZIP.cmd**, **ODBIERZ.cmd** i **Odsluch_sceny.cmd**. Można przeciągnąć paczkę z WAV na **ODBIERZ.cmd**.

## Scenariusz dla Sound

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

Kolejka w prywatnym studiu używa `python3 partie.py plan`. Łączy różne teksty jednej roli w nagrania do 30 sekund i przewiduje przerwy. Powtórzona kwestia tej samej roli w nowym zestawie ma jeden fragment i może trafić do kilku plików. Dłuższy wiersz wymaga podziału przez autora. Plan pokazuje sumę sekund, która nie jest odczytem limitu z konta. Wykonanie oraz odbiór opisuje [instrukcja](studio/.agents/skills/braxhorn-sound/SKILL.md).

Po odsłuchaniu wszystkich kwestii uruchom `python3 studio.py zwroc` w aktualnym studiu z danymi właściciela. Polecenie sprawdza kompletność nagrań i historię odbioru. Eksportuje wyłącznie WAV przypisane do bieżącego `teksty.csv` i spis z sumami kontrolnymi. Archiwum nie zawiera tekstów, próbek, danych profili ani historii Sound. Przed kolejnym eksportem przenieś poprzedni ZIP w inne miejsce.

W swoim katalogu autora z tym samym scenariuszem wykonaj `python3 studio.py odbierz Dla_Claude.zip`. Odbiór sprawdza teksty, role, nazwy, format WAV oraz zgodność plików ze spisem. Korzystaj z paczek otrzymanych od właściciela. Poprzedni odbiór można zachować w kopii, dodając `--zastap`. Pliki znajdziesz w `Odbior/Nagrania`. Zmieniaj czasy wejść i poziomy w `scena.csv`, po czym uruchom `python3 scena.py`. Ponowne nagranie jest zbędne przy samych zmianach montażowych. Przy zmianie tekstu wyślij ponownie pełną listę.

Miks `Scena/rozmowa.wav` i oś `Scena/os_czasu.json` wymagają przynajmniej jednego wpisu w `scena.csv`. Do Unity przekazuj dopiero zatwierdzone WAV z katalogiem `Nagrania` obok osi czasu. Pole `clip` jest ścieżką względem katalogu zawierającego ten folder. Włącz jeden sposób odtwarzania, aby uniknąć podwójnego głosu. Oś obejmuje wejścia całych kwestii. Animacja ust jest osobnym etapem.

## Kontrola

```sh
python3 -m unittest discover -s testy -b
```

W trybie autora działa 28 testów. Dalsze 16 wymaga plików z prywatnego pakietu. Testy i walidacja nie wywołują generatora. Kontrolę silnika lokalnego opisuje [instrukcja edytora](lokalne/README.md).
