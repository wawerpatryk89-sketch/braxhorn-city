# Instrukcja dla wykonawców BRAXHORN CITY na Windows

## Tekst do wklejenia w zlecenie

> Wszystkie gotowe materiały z tego zadania przekaż Claude’owi (konto 2) przez osobną gałąź w repozytorium `wawerpatryk89-sketch/braxhorn-city`. Uwzględnij pliki źródłowe, modele, tekstury, animacje, odgłosy, skrypty, instrukcję, testy i podglądy, które powstały w ramach zadania. Zachowaj zatwierdzony wygląd i oznacz jednoznacznie aktualną wersję. Poprzednie wersje trzymaj osobno.
>
> Repozytorium jest publiczne. Materiały zamknij za pomocą projektowego `unity-tools/mistrzowie/windows/paczka_pc/zamknij.py` i aktualnego `publiczny.pem` z gałęzi Windows. Wstaw na własną gałąź katalog `pc` z zaszyfrowanymi częściami, spisem JSON i krótką instrukcją odbioru dla Claude’a. Nie wysyłaj jawnych materiałów, danych prywatnych, haseł ani klucza prywatnego do repozytorium. Nie łącz się z komputerem właściciela, nie scalaj zmian z grą i nie uruchamiaj buildu.
>
> Po zapisie odczytaj gałąź z GitHuba. Sprawdź spis, liczbę części, rozmiary i sumy kontrolne. Podaj dokładną nazwę gałęzi, nazwę paczki, link do instrukcji, identyfikator commitu oraz gotowe polecenie dla Claude’a. Odróżnij sprawdzone elementy od prac do wykonania w Unity. Jeśli nie możesz zakończyć zapisu, opisz przeszkodę i podaj oryginalny plik bezpośrednio właścicielowi.

## Wzór techniczny

1. Pobierz [narzędzie zamykające](../unity-tools/mistrzowie/windows/paczka_pc/zamknij.py) i pasujący klucz publiczny z aktualnej gałęzi projektu Windows. Sprawdź, czy są zgodne z odbiorcą. Spakuj tylko zawartość danego zlecenia. Nie dodawaj danych uwierzytelniających ani niezwiązanych plików.
2. Pracuj w osobnym katalogu. Dla każdej paczki użyj odrębnej nazwy z małych liter łacińskich, cyfr i łączników. Odbiornik akceptuje od 2 do 40 znaków nazwy paczki i od 2 do 60 znaków nazwy gałęzi z tego samego zestawu. Wybierz wolną nazwę gałęzi.
3. Uruchom `python3 zamknij.py <folder> <nazwa>`. Zachowaj spójność plików `pc/<nazwa>.json` i `pc/<nazwa>-NNN.bin`. Nie nadpisuj cudzego wydania. Dodaj w `pc/README.md` przeznaczenie, wersję, minimalną instrukcję i listę czynności pozostałych po odbiorze. Poufne szczegóły należą do zamkniętej paczki.
4. Po udanym zapisie przekaż poniższe dane z rzeczywistymi wartościami. Zmiana w repozytorium nie oznacza, że Claude pobrał lub wdrożył materiały.

```text
Repozytorium   wawerpatryk89-sketch/braxhorn-city
Gałąź          <galaz>
Paczka         <nazwa>
Commit         <pełny SHA>
Instrukcja     https://github.com/wawerpatryk89-sketch/braxhorn-city/blob/<galaz>/pc/README.md
Odbiór         .\pobierz_paczke.ps1 -Galaz <galaz> -Nazwa <nazwa>
Testy          <sprawdzono / do sprawdzenia>
```

Claude uruchamia [skrypt odbioru](../unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1) z folderu `paczka_pc` na komputerze z kluczem odbiorcy. Bez tego klucza może przeczytać instrukcję i indeks. Klucz pozostaje na miejscu.
