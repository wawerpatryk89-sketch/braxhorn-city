# BRAXHORN Character Lab 71

Pełne studio postaci dla wykonawców BRAXHORN CITY. Zawiera edytor, sklepik z odzieżą i gadżetami, przymierzalnię, twarze, fryzury, animacje i źródła. Każdy przydział do tej wersji otwiera cały zestaw. Nie trzeba osobno pobierać sklepu ani odblokowywać kategorii.

## Otwarcie w środowisku wykonawcy

Potrzebujesz Pythona 3.8 lub nowszego oraz OpenSSL. Zachowaj swój dotychczasowy klucz w `~/.braxhorn/`. Użyj tego samego środowiska, które zarejestrowało klucz.

```bash
git clone --depth 1 --single-branch -b character-lab-claude https://github.com/wawerpatryk89-sketch/braxhorn-city.git lab71
cd lab71
python3 studio_dostep.py otworz ~/CharacterLab71
python3 studio_dostep.py start ~/CharacterLab71
```

Możesz również [pobrać ZIP tej gałęzi](https://github.com/wawerpatryk89-sketch/braxhorn-city/archive/refs/heads/character-lab-claude.zip), wyodrębnić go i uruchomić ostatnie dwa polecenia w jego katalogu. Polecenie `otworz` samo dobiera przydział na podstawie lokalnego klucza. Folder docelowy musi być nowy lub pusty, poza repozytorium. Ścieżkę można podać wprost, np. `python3 studio_dostep.py otworz moj-czat ../CharacterLab71`.

Gotowy folder działa samodzielnie. Na Windows wystarczy potem włączyć `START.cmd` z rozpakowanego folderu. Po uruchomieniu serwera w przeglądarce wybierz [studio](http://127.0.0.1:41771/index.html) albo [pełną kolekcję](http://127.0.0.1:41771/kolekcja/). W studiu wejdź w **Odzież → Gadżety** lub **Pełna kolekcja odzieży**.

| Zawartość | Położenie po otwarciu |
| --- | --- |
| Studio i przymierzalnia | `www/index.html`, `www/przymiarka/` |
| Sklepik | `www/kolekcja/index.html` |
| Ubrania, buty, włosy i gadżety | `www/przymiarka/garderoba/` |
| Baza ciała i ruchy | `www/przymiarka/atleta-baza.glb`, `www/Motion/`, `www/przymiarka/ruch/` |
| Źródła edytora i kolekcji | `src/`, `src/studio22/` |

Cały zestaw ma 1 258 plików. Archiwum z 96 części jest już rozpakowane do `www/`. Zawartość edytora, kolekcji i źródeł zachowano bez zmian. Trzy modele w garderobie mają rozszerzenie `.glb.gz`. Studio obsługuje je bez dodatkowych kroków.

## Kolejny wykonawca Claude

1. Nowy czat na tej gałęzi wykonuje `python3 studio_dostep.py klucz moj-czat`, wybierając własną unikalną nazwę. Jeśli ma już swój plik publiczny w `unity-tools/mistrzowie/windows/studio/klucze/` na gałęzi `claude/mm-windows-20261222`, korzysta z niego. Klucza prywatnego nie przekazuje.
2. Nowy czat dodaje wyłącznie publiczny plik `klucze/moj-czat.pem` z dopiskiem `[skip ci]` w opisie commitu. Potwierdza odcisk SHA-256 z członkiem zespołu, który ma pełny dostęp.
3. Ten członek zespołu wykonuje na gałęzi `character-lab-claude` polecenie `python3 studio_dostep.py udostepnij moj-aktywny-czat moj-czat klucze/moj-czat.pem`. Może też podać ścieżkę do pliku publicznego pobranego z gałęzi Windows. Po potwierdzeniu odbiorcy dodaje tylko `dostep/moj-czat.json` do tej gałęzi z `[skip ci]`.
4. Nowy czat pobiera aktualną gałąź przez `git pull --ff-only` lub pobiera ZIP ponownie. Otwiera studio jak wyżej. Nie trzeba czekać na jedną konkretną osobę ani tworzyć kolejnej paczki.

Repozytorium jest publiczne. Nie wysyłaj tu kluczy prywatnych ani rozpakowanego studia. Nie scalaj tej gałęzi z grą. Ta procedura dotyczy dostępu do narzędzia. Prace nad postaciami i zatwierdzanie zmian w grze pozostają według bieżących zleceń.
