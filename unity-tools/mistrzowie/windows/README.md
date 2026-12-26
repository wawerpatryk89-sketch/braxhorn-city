# Miasto Mistrzów na Windows

> **ZAKAZ WCHODZENIA NA KOMPUTER (właściciel, 26.12.2026, 15:28).** Na komputerze Shadow (`C:\Users\Shadow\BRAXHORN`, Unity, Unity Hub, sterowanie ekranem, folder na komputerze) pracuje **tylko Claude, konto 2**.
> Wszyscy inni: nie łączyć się z tym komputerem, nie prosić właściciela o zgodę na ekran ani na folder, niczego tam nie otwierać i nie zamykać. Swoją pracę oddajecie wyłącznie przez GitHub (gałąź i zamknięta paczka, `paczka_pc/zamknij.py`). Do Unity wkłada ją i sprawdza konto 2.
> Kto ma ten komputer podłączony w swoim czacie, po prostu z niego nie korzysta.
> **Zastępstwo (właściciel, 15:29):** gdy Claude nie może dalej pracować, komputer przejmuje **jeden** czat GPT, dopiero gdy właściciel mu to powie. Zaczyna od `PRZEKAZANIE.md` i `DZIENNIK_PRAC.md`. Nigdy dwóch naraz.

Osobna ścieżka obok wersji na Androida (właściciel 22.12.2026: „On robi pod android ty na Windows”, „Na osobnej gałęzi całkowicie”).

- Gałąź: `claude/mm-windows-20261222`. Pliki wykonawcy Androida są tu bez zmian; `naloz_windows.py` poprawia tylko kopię na maszynie budującej.
- Zapisy wykonawcy (`mistrzowie-etapy-*`) są tylko czytane. Własne trafiają do `mistrzowie-windows-*`, własna kolejka `mistrzowie-windows`.
- Start tylko ręczny, na słowo właściciela: `gh workflow run mistrzowie-backup-after14.yml --ref claude/mm-windows-20261222`.
  Nazwa pliku jest pożyczona od nieużywanego od 5.11 workflow z `main`, bo GitHub uruchamia ręcznie tylko pliki o nazwie obecnej na `main`.
- Wersja miasta i numer montażu: `USTAWIENIA.txt`. Po wciągnięciu nowszej wersji miasta uruchom `zrob_workflow.py` i testy.
- Kod gry pod Windows: `unity-city/Assets/Windows` (cały pod `BRAX_WINDOWS`, na Androidzie nieobecny). Montaż: `unity-city/Assets/Editor/Windows`.
- Centrum fitness H4 V5 wchodzi tylko tutaj. Wersja V3 z listy wdrożeń Androida zostaje sprawą wykonawcy; nie wstawiać obu naraz.
- Pady: `BraxPadSdl` (SDL2 2.32.10, licencja zlib, plik producenta) + `Resources/BraxPady.txt` (SDL_GameControllerDB, 874 pady). Nieznany pad ustawia gracz na ekranie „USTAW PADA” (`BraxPadKreator`), układ zostaje w `pady.txt` na komputerze.
- Restauracja Marina V3 z załogą: `BraxWindowsRestauracja` (montaż), `Assets/Windows/Restauracja` (materiały, załoga, drzwi), paczka `braxhorn-windows-restauracja-marina-v3-20261222`. Z modelu kolegi do gry: `restauracja/` (kafle → materialy → wyciag → zloz → glowy → postacie → kolizje → pakuj_rest); lampy wypalone w wierzchołkach programem `swiatlo.c`.
- Samolot z banerem właściciela: `BraxWindowsSamolot` (montaż), `Assets/Windows/Samolot` (`BraxSamolot`: przelot pierwszego dnia, potem co drugi dzień gry; F8 od razu; przytrzymane V albo RB = zbliżenie), paczka `braxhorn-windows-samolot-20261222` (prywatne zdjęcie, tylko zaszyfrowane). Z modeli do gry: `samolot/`.
- Obraz: tryb WYSOKA (F3) ma dalsze cienie, gęstszą i dalszą trawę, drobne rzeczy widoczne dalej, cienie w zakamarkach i ostrość (`BraxObrazPC`); ŚREDNIA (F2) zostaje jak na telefonie, do porównania. Barwy bez zmian: zasada z 31.10 „bez tintu, bez bloomu”. Tekstury w pełnym rozmiarze, BC7/BC5 (`BraxWindowsTekstury`), postacie z najdokładniejszą kompresją; ludzie ruszają się i rzucają cień dalej, bohater ma prawdziwy cień. Matowa skóra zostaje (zaakceptowana).

Testy bez Unity: `python3 unity-tools/mistrzowie/windows/test_windows.py`.
Sprawdzone 22.12: kod kompiluje się, testy ścieżki przechodzą, obsługa padów i kreator działają na wirtualnych padach SDL, biblioteka Windows wczytuje całą bazę. Niesprawdzone: scena w Unity, gra na Windows, prawdziwy pad.
