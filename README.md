# BRAXHORN Character Lab 71

Każdy wykonawca Claude i GPT w projekcie ma zgodę na korzystanie z pełnego studia. Zakres prac przy postaci wynika z jej zlecenia. Do otwarcia służy to samo polecenie dla całego zespołu.

## Otwórz studio

Na gałęzi `claude/mm-windows-20261222` przejdź do `unity-tools/mistrzowie/windows/studio`. Na gałęzi `character-lab-claude` zostań w głównym katalogu. Pobierz wcześniej aktualny stan swojej gałęzi. Użyj Pythona 3.8 lub nowszego. Wybierz nowy lub pusty folder poza projektem.

```bash
python3 studio_dostep.py otworz ~/CharacterLab71
python3 studio_dostep.py start ~/CharacterLab71
```

**Pierwsze otwarcie z konta zespołu** wykorzystuje odczyt [oryginału na prywatnej gałęzi character-lab](https://github.com/wawerpatryk89-sketch/braxhorn-control-center/tree/character-lab) przez Git. Nie trzeba tworzyć klucza czatu, przekazywać hasła ani czekać na innego wykonawcę. Jeśli masz dostęp tylko przez integrację lub przeglądarkę, pobierz [ZIP oryginału](https://github.com/wawerpatryk89-sketch/braxhorn-control-center/archive/refs/heads/character-lab.zip), rozpakuj i wywołaj `python3 studio_dostep.py zrodlo KATALOG_Z_PLIKIEM_START_CMD ~/CharacterLab71`. Na Windows przy takiej kopii wystarczy też bezpośrednio uruchomić `START.cmd`.

**Dotychczasowe środowiska** `trybuny`, `kiler`, `mateusz` i `studio-kobiety` otwierają tę samą wersję przy użyciu dostępnego już lokalnie klucza i OpenSSL. Skrypt dobiera go automatycznie. Nazwa czatu jest opcjonalna. Po aktualizacji pobierz przydziały i paczkę z tej samej wersji. Jeśli pobierasz [ZIP gałęzi zespołu](https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/character-lab-claude.zip), rozpakuj go przed uruchomieniem komend.

**Jeśli brakuje uprawnień** sprawdź, czy Twoja integracja GitHub może czytać prywatne repozytorium `braxhorn-control-center`. Sam publiczny odczyt `braxhorn-city` nie daje dostępu do modeli. Nie podawaj haseł ani tokenów w czacie i nie usuwaj dotychczasowego klucza.

## Zawartość

Gotowy folder działa samodzielnie. Na Windows wystarczy potem włączyć `START.cmd` z rozpakowanego folderu. Po uruchomieniu serwera w przeglądarce wybierz [studio](http://127.0.0.1:41771/index.html) albo [pełną kolekcję](http://127.0.0.1:41771/kolekcja/). W studiu wejdź w **Odzież → Gadżety** lub **Pełna kolekcja odzieży**.

| Zawartość | Położenie po otwarciu |
| --- | --- |
| Studio i przymierzalnia | `www/index.html`, `www/przymiarka/` |
| Sklepik | `www/kolekcja/index.html` |
| Ubrania, buty, włosy i gadżety | `www/przymiarka/garderoba/` |
| Baza ciała i ruchy | `www/przymiarka/atleta-baza.glb`, `www/Motion/`, `www/przymiarka/ruch/` |
| Źródła edytora i kolekcji | `src/`, `src/studio22/` |

Cały zestaw ma 1 258 plików. Archiwum z 96 części jest już rozpakowane do `www/`. Zawartość edytora, kolekcji i źródeł zachowano bez zmian. Trzy modele w garderobie mają rozszerzenie `.glb.gz`. Studio obsługuje je bez dodatkowych kroków.


Skrypt sprawdza wszystkie pliki przed zapisaniem gotowego folderu. Obie metody dają tę samą zawartość. Zmiany w grze zatwierdza właściciel.

## Opcja dla środowisk bez prywatnego GitHuba

1. Nowy czat na tej gałęzi wykonuje `python3 studio_dostep.py klucz moj-czat`, wybierając własną unikalną nazwę. Jeśli ma już swój plik publiczny w `unity-tools/mistrzowie/windows/studio/klucze/` na gałęzi `claude/mm-windows-20261222`, korzysta z niego. Klucza prywatnego nie przekazuje.
2. Nowy czat dodaje wyłącznie publiczny plik `klucze/moj-czat.pem` z dopiskiem `[skip ci]` w opisie commitu. Potwierdza odcisk SHA-256 z członkiem zespołu, który ma pełny dostęp.
3. Ten członek zespołu wykonuje na gałęzi `character-lab-claude` polecenie `python3 studio_dostep.py udostepnij moj-aktywny-czat moj-czat klucze/moj-czat.pem`. Może też podać ścieżkę do pliku publicznego pobranego z gałęzi Windows. Po potwierdzeniu odbiorcy dodaje tylko `dostep/moj-czat.json` do tej gałęzi z `[skip ci]`.
4. Nowy czat pobiera aktualną gałąź przez `git pull --ff-only` lub pobiera ZIP ponownie. Otwiera studio jak wyżej. Nie trzeba czekać na jedną konkretną osobę ani tworzyć kolejnej paczki.

Repozytorium jest publiczne. Nie wysyłaj tu kluczy prywatnych ani rozpakowanego studia. Nie scalaj tej gałęzi z grą. Ta procedura dotyczy dostępu do narzędzia. Prace nad postaciami i zatwierdzanie zmian w grze pozostają według bieżących zleceń.
