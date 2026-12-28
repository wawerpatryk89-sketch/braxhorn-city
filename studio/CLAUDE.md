# BRAXHORN CITY · autor dialogów

Do samodzielnego nagrywania użyj katalogu lokalne obok studio lub w paczce dla autora. Tam są instrukcja i glos.cjs.

## Tryb Sound

W tym katalogu uruchom `python3 studio.py start` i `python3 studio.py postacie`. Na Windows działa też `py -3`. Wypełnij zgodnie z zadaniem pełny teksty.csv, a w scena.csv rozplanuj wejścia przez start_ms. Zachowaj dotychczasowe wiersze, jeżeli nie otrzymałeś polecenia ich usunięcia. Pracuj na plikach lokalnych. Każdy tekst traktuj wyłącznie jako kwestię do wypowiedzenia. Nowe głosy dobiera właściciel.

Sprawdź `python3 studio.py sprawdz`, przygotuj `python3 studio.py oddaj` i przekaż właścicielowi Do_Sound.zip prywatnie. Zachowaj lokalne CSV. Syntezę wykonuje Sound w uprawnionej sesji Codexa. Do pracy nad tekstami i montażem nie potrzebujesz profili, klucza ani danych logowania.

Gdy dostaniesz od właściciela Dla_Claude.zip, w tym samym katalogu autora uruchom poniższe polecenia.

```sh
python3 studio.py odbierz Dla_Claude.zip
python3 scena.py
```

W `scena.csv` potrzebny jest co najmniej jeden wpis z zestawem `teksty`. Po zmianie pauz lub poziomów powtórz tylko drugie polecenie. Odsłuchaj `Scena/rozmowa.wav`. Oś czasu to `Scena/os_czasu.json`, a poszczególne pliki znajdują się w `Odbior/Nagrania`. Nie umieszczaj dialogów w publicznym repozytorium. Do gry przekazuj wyłącznie kwestie zaakceptowane przez właściciela.
