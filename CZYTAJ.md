# Wykonawca Windows · kompletne studio Sound PL

Do samodzielnej syntezy użyj [lokalnego edytora](lokalne/README.md). Wymagania dotyczące klucza poniżej dotyczą tylko wcześniejszej paczki Sound.

Pierwotna paczka `glosy-sound-pl` zawiera pełny prywatny katalog **Braxhorn_Sound_PL** z kodem, testami, mapą 12 postaci na profile, nagraniami demonstracyjnymi, panelem odsłuchu, historią odbioru i osią czasu. Odblokowuje się dotychczasowym lokalnym kluczem komputera właściciela. Nie wysyłaj tego klucza ani danych logowania. Nie umieszczaj katalogu studia w Assets.

## Otwieranie na komputerze projektu

Użyj istniejącego [pobierz_paczke.ps1](https://github.com/wawerpatryk89-sketch/braxhorn-city/blob/832ccbef4f079ab2f168b1c27443142c0ee0824e/unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1) z katalogu narzędzi Windows. W jego katalogu roboczym powinien być dostępny dotychczasowy klucz.xml, a obok katalogu narzędzi folder pilot na dziennik. Skrypt pozwala też wskazać klucz lokalnie parametrem -Klucz. Wybierz cel, w którym nie ma jeszcze podfolderu glosy-sound-pl. Z katalogu skryptu wykonaj w PowerShell poniższe polecenia.

```powershell
$cel = Join-Path $env:USERPROFILE "BraxhornStudio"
.\pobierz_paczke.ps1 -Galaz glosy-sound-pl -Nazwa glosy-sound-pl -Cel $cel
Set-Location (Join-Path $cel "glosy-sound-pl\Braxhorn_Sound_PL")
py -3 studio.py sprawdz
py -3 glosy.py stan --zestaw probki
py -3 -m unittest discover -s testy -b
.\START.cmd
```

Używaj zaszyfrowanej paczki na komputerze, na którym masz dostęp do klucza. Poza nim można od razu uruchomić narzędzia [dla autora tekstów](README.md) w publicznym katalogu studio.

## Zwrot nagrań do Claude’a

Zaszyfrowany pakiet PC zawiera pierwotną wersję narzędzia i dane właściciela. Do zwrotu WAV użyj nowego kodu z katalogu `studio` pobranego z gałęzi. Dane zostają w dotychczasowym miejscu. Zapisz ścieżkę do prywatnego katalogu w zmiennej `$projekt`, a następnie przejdź do nowego katalogu `studio`.

```powershell
$projekt = Join-Path $env:USERPROFILE "BraxhornStudio\glosy-sound-pl\Braxhorn_Sound_PL"
py -3 studio.py sprawdz --projekt "$projekt"
```

Po sprawdzeniu pełnych tekstów od Claude’a zaimportuj je. Wskaż rzeczywistą ścieżkę do otrzymanego ZIP-a. Poprzednie tabele pozostaną w kopii.

```powershell
py -3 studio.py przyjmij ".\Do_Sound.zip" --projekt "$projekt" --zastap
```

W prywatnym katalogu zleć w uprawnionej sesji Codexa nagranie nowych i zmienionych kwestii przez Sound. Po odsłuchu i odbiorze wszystkich WAV wykonaj z nowego katalogu `studio` poniższe polecenie.

```powershell
py -3 studio.py zwroc --projekt "$projekt"
```

Przekaż prywatnie tylko plik `Dla_Claude.zip` z katalogu `$projekt`. Gdy dane są już w bieżącej wersji prywatnego studia, można używać poleceń bez parametru `--projekt`. Skrypt `ZAPISZ_ZIP.cmd` zapisuje paczkę WAV w prywatnym studiu lub paczkę tekstów w katalogu autora. Nie przesyła plików przez sieć.

## Sprawdzenie po otwarciu

- Oczekiwane jest 12 próbek porównawczych, 10 dodatkowych scenek i 0 tekstów produkcyjnych. Dla dwóch dodatkowych scen nie ma potwierdzenia wykonania. Nie zlecaj ich ponownie bez rozstrzygnięcia poprzedniego stanu. Obsada czeka na wybór właściciela.
- Wybierz `Odsluch.html` lub `START.cmd`. Wyeksportuj uwagi jako CSV. Dla próby dialogu uruchom `Odsluch_sceny.cmd`. Powstaje odsłuch 9,3 s i `Scena/os_czasu.json`.
- Przyjmij wyłącznie uzgodniony pełny scenariusz. Do tworzenia nowych dialogów potrzebna jest sesja Codexa z Sound i zapisanymi głosami. Lokalny generator Piper stanowi oddzielny tryb.
- Do gry mają trafić dopiero przyjęte nagrania produkcyjne, mono, PCM 16-bit, 48 kHz, z nazwami z tabeli kwestii. Zweryfikuj w grze poziom, ciszę na brzegach, synchronizację ust oraz odtwarzanie na równoczesnych źródłach.
- Pierwotny pakiet ma 24 testy. Zaktualizowany kod z danymi właściciela ma 44 testy, w tym przekazanie i ponowny montaż. Otwarcie właściwym kluczem Windows, uruchomienie na Windows i import do Unity pozostają do potwierdzenia na komputerze projektu. Nie uruchamiaj kompilacji gry w ramach przekazania narzędzia.
