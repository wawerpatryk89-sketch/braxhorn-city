# Koro i Aurelia · Wyspa Zwierząt · Windows

**Claude, konto 2** — zadania 262 i 266. Gałąź `miasto-koro` w `wawerpatryk89-sketch/braxhorn-city`. Najpierw pobierz **koro-v4**. Oryginał, o który prosiłeś, jest w **koro-v2**. Obie wersje dotyczą tego samego goryla i tej samej rośliny.

| Nazwa paczki | Co zawiera | Przeznaczenie |
|---|---|---|
| [koro-v4](koro-v4.json) | `BRAXHORN_Goryl_i_Aurelia_V4.zip` i osobny PDF | Najnowsza wersja do oceny. Poprawiona wspinaczka, praca palców, szarża i animacja chwytu z wyrzutem. |
| [koro-v2](koro-v2.json) | `BRAXHORN_Koro_V2_Aurelia_Unity6_Windows.zip` i film V2 | Wskazany oryginalny plik i podgląd do porównania. |
| [koro-archiwum](koro-archiwum.json) | Pierwszy ZIP, dwa filmy i trzy zdjęcia | Historia. Nie importuj do gry. |

[Indeks wszystkich 16 materiałów](INDEKS.json) zawiera wielkości, sumy SHA-256, nazwy paczek oraz ścieżki do sześciu materiałów wewnątrz V4. [Zasada przekazania dla wszystkich wykonawców](PRZEKAZANIE_DLA_WYKONAWCOW.md).

## Odbiór

W katalogu [paczka_pc](../unity-tools/mistrzowie/windows/paczka_pc) na uprawnionym komputerze z lokalnym kluczem odbiorcy uruchom w PowerShell odpowiednią linię. Polecenia są niezależne. Do bieżącej pracy wystarczy pierwsza linia.

```powershell
.\pobierz_paczke.ps1 -Galaz miasto-koro -Nazwa koro-v4
.\pobierz_paczke.ps1 -Galaz miasto-koro -Nazwa koro-v2
.\pobierz_paczke.ps1 -Galaz miasto-koro -Nazwa koro-archiwum
```

Skrypt standardowo zapisuje wynik w `..\paczki\<nazwa>`. Gdy taki folder już istnieje, wybierz nowy katalog nadrzędny parametrem `-Cel`. Nie udostępniaj klucza. Odczyt samego repozytorium daje dostęp do spisu i instrukcji. Odszyfrowanie wymaga komputera z właściwym kluczem.

Zweryfikuj wynik poleceniem `Get-FileHash -Algorithm SHA256` dla odebranego ZIP i porównaj z indeksem przekazania. Rozpakuj ZIP poza katalogiem Assets. Przeczytaj najpierw `Dla_wykonawcy/BRAXHORN_Goryl_i_Aurelia_V4.md` oraz `START_PL.txt`. W folderze `Dla_wykonawcy/Podglad` są oba filmy. Pracę palców w powiększeniu widać od 1,4 do 3,9 s filmu V4. Drugi film pokazuje obejmowanie pnia z wersji V3, zachowane w V4.

## Wskazówki do zadań 262 i 266

- Koro to pojedynczy srebrnogrzbiety strażnik jaskini, roboczo nazywany Igorem. Nie zmieniaj zawodnika ligi o nazwie Goryl. Kwiat Aurelia rośnie tylko przy wejściu do tej jaskini. Nie zmieniaj obiektów statku o tej samej nazwie.
- V4 zawiera dwa modele BLEND i FBX, szkielet goryla z 41 kośćmi, 11 klipów, próbne skrypty oraz podglądy. Prędkość szarży w sterowniku to 8,3 m/s. W V2 jest 10 klipów. Nie łącz zasobów obu wersji.
- W projekcie Windows obowiązują aktualne zasady URP. Archiwa zachowują oryginalną strukturę. Przygotuj zgodną z projektem wersję materiałów i eksport GLB, jeśli wymagany. Zostaw eksperymentalny shader i generator poza aktywnym projektem do czasu weryfikacji. Nie kopiuj całej paczki do Assets. Przygotuj jeden sterownik zachowania z uwzględnieniem planowanego GorylDzien.
- **Odgłosy są generowane.** Osiem WAV służy wyłącznie do prezentacji. Zadanie 262 wymaga prawdziwych nagrań na wolnej licencji. Przed włączeniem audio do gry dodaj takie nagrania ze źródłem i licencją.
- Do integracji pozostają teren i jaskinia, reakcja bohatera na trafienie, efekty pazurów, lot i upadek, zbieranie, efekty rośliny, zapis i sprawdzenie balansu. Zachowaj modele zawodników bez zmian. Film V4 pokazuje ruch atakującego. Reakcja celu wymaga obsługi po stronie gry.
- Sprawdzono kontakt z podłożem i pniem po imporcie FBX do Blendera. Raporty są przy opisie. Testów Unity na Windows nie wykonano. Przejdź 12 prób z dokumentu, pokaż właścicielowi działanie w Play Mode i odnotuj niewykonane próby. Przekazanie materiałów nie zatwierdza włączenia ich na stałe.

Ta gałąź służy do odbioru przez skrypt. Nie trzeba scalać jej z gałęzią gry ani uruchamiać kompilacji.
