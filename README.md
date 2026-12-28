# R1 → Miasto Mistrzów: obiekty dla wykonawcy (zaszyfrowane)

Zaszyfrowane pliki techniczne dla projektu Unity. To nie jest gra ani build. Otworzy je tylko komputer, który ma `klucz.xml`.

## Pobranie

Skrypt `pobierz.ps1` z gałęzi `claude/mm-windows-projekt`, bez zmian w skrypcie.

1. Skopiować `pobierz.ps1` i `klucz.xml` do **nowego, osobnego folderu**, bez podfolderu `pobrane`. Nazwy paczek (`projekt-000.bin` itd.) są takie same jak przy projekcie, więc w starym folderze skrypt uzna je za już pobrane i je pominie.
2. Uruchomić w tym folderze:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\pobierz.ps1 -Zrodlo "https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/miasto-r1-budynki" -Cel "C:\BRAXHORN_R1"
```

3. Przeczytać `C:\BRAXHORN_R1\Assets\R1\CZYTAJ_NAJPIERW.md`, potem skopiować `Assets\R1` do projektu Unity.

Skrypt na końcu pisze „PROJEKT GOTOWY. Mozna otworzyc w Unity Hub”. To napis z projektu: tu są same zasoby, nie osobny projekt.

## Co jest w środku

- 53 paczki, 1738 plików, wyłącznie w `Assets/R1`. Po rozpakowaniu 4,8 GB, skrypt wymaga około 12 GB wolnego miejsca.
- Modele GLB, tekstury, plan ustawienia, światła, miejsca na misje, spis z liczbą trójkątów i licencją każdego obiektu.
- Nie ma ustawień projektu, skryptów gry ani buildów.

Paczka nie była otwierana w Unity.

## Próbka z 27.12: Rynek 5 i 7, studzienka, blok 32a z podwórkiem

Folder `probka` na tej gałęzi: 6 paczek, 255 plików, po rozpakowaniu około 0,5 GB. Pierwsza paczka (53 pliki `projekt-*.bin` w głównym folderze) zostaje bez zmian i musi już być w projekcie, bo próbka bierze z niej 226 tekstur.

1. Skopiować `pobierz.ps1` i `klucz.xml` do **kolejnego nowego folderu**, bez podfolderu `pobrane`.
2. Uruchomić w tym folderze:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\pobierz.ps1 -Zrodlo "https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/miasto-r1-budynki/probka" -Cel "C:\BRAXHORN_R1_PROBKA"
```

3. Przeczytać `C:\BRAXHORN_R1_PROBKA\Assets\R1\CZYTAJ_PROBKA.md`, potem skopiować `Assets\R1` na `Assets\R1` w projekcie Unity z nadpisaniem. Nazwy, foldery i punkty zaczepienia są te same.

Cofnięcie: skopiować te same pliki z pierwszej paczki. Próbka nie była otwierana w Unity.

## Ustawki z 27.12: piwnice 30A i 32A, alejka między garażami, polana w lesie

Folder `ustawki` na tej gałęzi: 3 paczki, 43 pliki, po rozpakowaniu około 0,2 GB. Wgrywać jako trzecie, po pierwszej paczce i po próbce, bo bierze z nich 169 tekstur i podmienia blok 32a z próbki.

1. Skopiować `pobierz.ps1` i `klucz.xml` do **kolejnego nowego folderu**, bez podfolderu `pobrane`.
2. Uruchomić w tym folderze:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\pobierz.ps1 -Zrodlo "https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/miasto-r1-budynki/ustawki" -Cel "C:\BRAXHORN_R1_USTAWKI"
```

3. Przeczytać `C:\BRAXHORN_R1_USTAWKI\Assets\R1\CZYTAJ_USTAWKI.md`, potem skopiować `Assets\R1` na `Assets\R1` w projekcie Unity z nadpisaniem.
4. Dodać dwa nowe obiekty z `plan_ustawki.json` i usunąć drzewa z listy w tym samym pliku.

Cofnięcie: blok 30a z pierwszej paczki, blok 32a z próbki, dwa nowe obiekty usunąć. Tej paczki nie otwierano w Unity.

## Realizm z 28.12: całe Bartodzieje i Stary Rynek (NAJNOWSZE)

**Wersja 2 (28.12, ok. 01:30).** Kto pobrał wcześniej, pobiera jeszcze raz do pustego folderu.

Folder `realizm`: 26 paczek, 1085 plików, po rozpakowaniu około 2,3 GB. **Zastępuje foldery `probka` i `ustawki`**: wystarczy pierwsza paczka i ta.

1. Skopiować `pobierz.ps1` i `klucz.xml` do kolejnego nowego folderu, bez podfolderu `pobrane`.
2. Uruchomić:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .\pobierz.ps1 -Zrodlo "https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/miasto-r1-budynki/realizm" -Cel "C:\BRAXHORN_R1_REALIZM"
```

3. Przeczytać `C:\BRAXHORN_R1_REALIZM\Assets\R1\CZYTAJ_REALIZM.md`, potem skopiować `Assets\R1` z nadpisaniem i zaimportować pliki od nowa, razem z materiałami.

Tej paczki nie otwierano w Unity.
