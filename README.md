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
