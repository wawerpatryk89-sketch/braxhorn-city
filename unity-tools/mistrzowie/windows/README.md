# Miasto Mistrzów na Windows

Osobna ścieżka obok wersji na Androida (właściciel 22.12.2026: „On robi pod android ty na Windows”, „Na osobnej gałęzi całkowicie”).

- Gałąź: `claude/mm-windows-20261222`. Pliki wykonawcy Androida są tu bez zmian; `naloz_windows.py` poprawia tylko kopię na maszynie budującej.
- Zapisy wykonawcy (`mistrzowie-etapy-*`) są tylko czytane. Własne trafiają do `mistrzowie-windows-*`, własna kolejka `mistrzowie-windows`.
- Start tylko ręczny, na słowo właściciela: `gh workflow run mistrzowie-backup-after14.yml --ref claude/mm-windows-20261222`.
  Nazwa pliku jest pożyczona od nieużywanego od 5.11 workflow z `main`, bo GitHub uruchamia ręcznie tylko pliki o nazwie obecnej na `main`.
- Wersja miasta i numer montażu: `USTAWIENIA.txt`. Po wciągnięciu nowszej wersji miasta uruchom `zrob_workflow.py` i testy.
- Kod gry pod Windows: `unity-city/Assets/Windows` (cały pod `BRAX_WINDOWS`, na Androidzie nieobecny). Montaż: `unity-city/Assets/Editor/Windows`.
- Centrum fitness H4 V5 wchodzi tylko tutaj. Wersja V3 z listy wdrożeń Androida zostaje sprawą wykonawcy; nie wstawiać obu naraz.
- Restauracja Marina V3 czeka na plik modelu; bez niego build daje ostrzeżenie i idzie dalej.

Testy bez Unity: `python3 unity-tools/mistrzowie/windows/test_windows.py`.
Sprawdzone 22.12: kod kompiluje się, testy ścieżki przechodzą. Niesprawdzone: scena w Unity, gra na Windows, pad.
