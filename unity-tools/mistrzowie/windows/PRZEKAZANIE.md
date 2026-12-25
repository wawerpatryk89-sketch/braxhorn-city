# PRZEKAZANIE — Miasto Mistrzów, wersja Windows

Właściciel pracuje na zmianę z dwóch kont Claude. Ten plik mówi następnemu, gdzie jesteśmy. **Na koniec swojej zmiany zaktualizuj „Stan”, zapisz i wypchnij. Naraz pracuje tylko jedno konto.**

Repo: `wawerpatryk89-sketch/braxhorn-city`, gałąź `claude/mm-windows-20261222`. Pełna lista życzeń: `NASTEPNA_AKTUALIZACJA.md` (punkty 1–75) obok tego pliku.

## Zasady właściciela (25.12.2026)
- Tylko Windows. Android całkowicie wstrzymany. Gałęzi Androida i wykonawcy nie ruszać.
- Żadnych buildów gry, dopóki sam nie powie.
- **Pracujemy w Unity** na jego komputerze: animacje, postacie, światła, kolory, tekstury, budynki, wyspy, ekrany. Kod tylko do drobiazgów, które same się dzieją (burza, deszcz, wiatr, fale, przyciski).
- Animacje bierzemy jego gotowe (te z obozu), nie udajemy ich kodem.
- Jedna rzecz naraz. Obejrzeć w ruchu w Unity, dopiero potem mówić, że działa. Po każdej rzeczy napisać mu, **gdzie wejść i co kliknąć**.
- Grafika najlepsza możliwa, według zaleceń Unity 6 dla Windows.
- Pisać po polsku, krótko, bo czyta na telefonie. Na Shadow PC ma **tylko mysz, bez klawiatury**. Nie wysyłać mu linków do pobierania aplikacji ani do czatu.

## Kolejność
1. migotanie, 2. kolory dzień/noc, 3. noc: księżyc i światła, 4. płynące chmury, 5. pogoda, 6. postacie i animacje. Nowa galeria i nowe morze mają być widoczne szybko. Potem reszta listy.

## Komputer właściciela
Shadow PC Neo: RTX 2000 Ada 16 GB, 16 GB RAM. Unity 6000.0.85f2 zainstalowane. Folder `C:\Users\Shadow\BRAXHORN`:
- `pobieranie\POBIERZ_PROJEKT.bat` – pobiera projekt do `BRAXHORN\Projekt` i galerię do `BRAXHORN\Galeria`; postęp w `pobieranie\postep.txt`
- `pobieranie\klucz.xml` – klucz do rozpakowania. **Nie publikować, nie kasować.**
- `muzyka\menu_muzyka.wav` – jego piosenka do menu, pętla od próbki 139200 do 1133817 (48 kHz)

Nowe konto musi mieć: GitHub podłączony, aplikację Claude na Shadow zalogowaną na to konto, dodany folder BRAXHORN i zgodę na obsługę Unity oraz Unity Hub (zgody nie przechodzą między kontami).

## Stan 25.12.2026, 21:56
- Gotowy projekt Unity pakuje się na GitHubie: przebieg 51837009554, pliki w wydaniu `miasto-mistrzow-projekt-unity`. **Gotowe dopiero, gdy pojawi się tam `projekt.json`.** Nie uruchamiać drugi raz.
- Galeria spakowana: wydanie `miasto-mistrzow-galeria-unity`.
- Projektu NIE MA jeszcze na komputerze. W Unity nic jeszcze nie zrobiono.

### Następne kroki
1. Jest `projekt.json` → poprosić o dwuklik na `POBIERZ_PROJEKT.bat`, pilnować `postep.txt`.
2. Otworzyć `BRAXHORN\Projekt` w Unity 6000.0.85f2. Sprawdzić, czy projekt otwiera się bez błędów, **zanim** cokolwiek się dołoży.
3. Dokładać pliki z `nakladka/Assets` po jednej rzeczy, po każdej sprawdzić.
4. Dołożone pliki dają menu **MIASTO MISTRZÓW**: przygotuj projekt, GRAJ, STOP, naprawa migotania, pilot (polecenia plikiem w `BRAXHORN\pilot`).

### Przygotowane w `nakladka/`, jeszcze nie w grze
| Rzecz | Sprawdzone? |
|---|---|
| noc, światła, chmury, deszcz, mokra ulica | tylko zdjęcia z małej sceny próbnej |
| fale przy plaży | tylko zdjęcia z małej sceny próbnej |
| naprawa migotania | nie |
| wychodzenie z każdej wody | nie, nawet nie skompilowane |
| całe miasto wczytane na stałe (`BraxPC.CaleMiasto`) | nie, nawet nie skompilowane |
| walka: Brax pod ziemią (`ZmierzStojac`) | przyczyna zmierzona, poprawka nie widziana w ruchu |
| przyciski: F7 następna pogoda, F9 następna pora dnia | nie |

`nakladka/latki_zrodlo.py` pokazuje, co zmieniono w istniejących plikach.

### Ustalenia
- Migotanie: 8 040 par nakładających się powierzchni, 17 230 m².
- Skok w biegu: jeden klip „Jump” (z miejsca) służy na stanie i w biegu. Do obejrzenia „Unarmed Jump Running” i skoki z paczki `Pozycja_T_animacje`.
- Do usunięcia z miasta: 75 autobus, 86 marek, 87 olek, 88 filip, 89 igor, 92 kacper, 93 dawid, 115 karol. Potrzebny nowy kierowca autobusu.
- W planie dnia nie ma 23 modeli z jego paczek. Trzeba sprawdzić, czy część nie jest w mieście pod inną nazwą: boss1, boss2, mis, doberman, tygrys, goryl, boxer, brax, brax2, brax3, dziecko_5d28fedf, dziecko_df656bae, dziecko_4347020f, dziecko_003f4e46, junior_c74e455c, ratownik_cfdf084a, imprezowiczka_4bcf39de, kapitan_c98134ca, postac_ad7aaa66, postac_af6978a9, postac_a60c87f1, postac_a08a3c5c, postac_af7aa794.
- Domy, wille i wycieczkowce straciły tekstury (gładkie, miętowe ściany).

### Pytania bez odpowiedzi
- Które auto to „Bo Lita” (jeździ bez kierowcy).
