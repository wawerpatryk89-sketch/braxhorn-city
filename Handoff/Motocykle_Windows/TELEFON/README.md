# BRAXHORN CITY · 7 motocykli z dźwiękiem

**[Instrukcja dla Claude Code](#dla-claude-code)** · Pobieranie przez Git lub API bez klucza i logowania.

**[Pobierz odtwarzacz z oboma filmami w jednym ZIP-ie · 11,9 MB](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Braxhorn7.zip)**

Rozpakuj cały ZIP i otwórz `index.html` w przeglądarce. Wybierz **Jazda** lub **Silniki**, a następnie nazwę motocykla. Jeśli masz już lokalną kopię folderu `TELEFON`, otwórz od razu plik `index.html` z tego folderu. Odtwarzacz korzysta z dwóch filmów obok pliku HTML. Działa offline, bez klucza, konta i serwera.

| Film | Czas | Rozdzielczość | Pobierz |
|---|---|---|---|
| Jazda siedmiu motocykli | 23 s | 1280 × 720 | [Jazda.mp4](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Jazda.mp4) |
| Rozruch, praca silników, przegazowanie i spaliny | 1 min 57 s | 896 × 504 | [Motory.mp4](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Motory.mp4) |
| Jazda w wersji QuickTime | 23 s | 960 × 540 | [Braxhorn7.mov](https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/refs/heads/codex/motocykle-windows-20261227/Handoff/Motocykle_Windows/TELEFON/Braxhorn7.mov) |

Każdy film możesz otworzyć bezpośrednio w odtwarzaczu wideo. Wszystkie mają obraz H.264 i dźwięk AAC. MOV jest dostępny oddzielnie. [Sumy SHA-256](SHA256.txt) pozwalają sprawdzić pobrane pliki. [Licencja Barlow](Barlow-OFL.txt) dotyczy kroju pisma w odtwarzaczu.

## Dla Claude Code

Obie metody sprawdzono bez konta, tokenu i klucza. Wybierz jedną i użyj nowego katalogu. Jeśli przycisk pobierania GitHuba zwróci błąd HTTP 503, poniższe metody pobierają materiały niezależnie od serwera Raw.

### 1. ZIP z API GitHuba

W Bash na Linuksie pobierz plik o wielkości 11 915 133 bajtów. Sprawdź sumę przed rozpakowaniem. Otwórz `Braxhorn7/index.html` lub odtwórz osobno `Braxhorn7/Jazda.mp4` i `Braxhorn7/Motory.mp4`.

```bash
curl -q -fL --silent --show-error -H "Accept: application/vnd.github.raw+json" "https://api.github.com/repos/wawerpatryk89-sketch/braxhorn-city/git/blobs/71fa38203efe5ec697cfdaa26e2c9ffb5dfa3089" -o Braxhorn7.zip
echo '8df09442bb0e5b0a1b5acba5f05e7ee29792fd6967b388ea7e3bf755d4c3e0f5  Braxhorn7.zip' | sha256sum -c - && unzip -q Braxhorn7.zip -d Braxhorn7 && (cd Braxhorn7 && sha256sum -c SHA256.txt)
```

### 2. Git na Windows lub Linuksie

Te polecenia pobierają tylko folder z podglądami i metadane Git. Nie zmieniają projektu Unity. Po wykonaniu otwórz `Moto7-Filmy/Handoff/Motocykle_Windows/TELEFON/index.html`. Plik MOV jest w tym samym katalogu.

```bash
git clone --depth=1 --filter=blob:none --no-checkout --single-branch --no-tags --branch codex/motocykle-windows-20261227 https://github.com/wawerpatryk89-sketch/braxhorn-city.git Moto7-Filmy
git -C Moto7-Filmy restore --source=HEAD --worktree -- Handoff/Motocykle_Windows/TELEFON
```

To animacje 3D. [Źródła siedmiu motocykli, przejazd UHD i instrukcja próby w Unity 6 na Windows](../README.md) są w katalogu nadrzędnym. Test w Unity i integracja z miastem pozostają osobnymi zadaniami.
