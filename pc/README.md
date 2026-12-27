# BRAXHORN Character Lab 71 dla Windows

Samodzielny edytor postaci. Gałąź `character-lab` zawiera [spis paczki](./character-lab.json) oraz 182 zaszyfrowane części. Skrypt pobierze je w kolejności ze spisu i sprawdzi sumy SHA-256.

## Pobranie na Shadow

W PowerShell otwórz folder [paczka_pc](../unity-tools/mistrzowie/windows/paczka_pc) w lokalnym projekcie z kluczem właściciela. Uruchom

```powershell
.\pobierz_paczke.ps1 -Galaz character-lab -Nazwa character-lab
```

Po komunikacie `GOTOWE 167 plikow` uruchom studio z tego samego okna

```powershell
& ..\paczki\character-lab\BRAXHORN_Character_Lab_71\START.cmd
```

Przy pierwszym uruchomieniu program sprawdzi 96 części danych, wypakuje je do folderu `www` i otworzy przeglądarkę. Gdyby karta się nie pojawiła, otwórz na tym samym komputerze `http://127.0.0.1:41771/index.html`. Zostaw okno serwera otwarte podczas pracy.

Program działa poza Unity. Instrukcja zapisu i wymiany profili jest w pliku `README.md` obok `START.cmd`. Nie kopiuj całego studia do `Assets`. Przechowuj klucz prywatny i rozpakowane pliki poza publicznym repozytorium.
