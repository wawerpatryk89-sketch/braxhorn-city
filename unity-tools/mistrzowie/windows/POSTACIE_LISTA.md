# Postacie: wspólna kolejka dla wszystkich czatów

Każdy czat bierze **pierwszą wolną** osobę z góry, robi ją do końca i dopiero potem bierze następną. Nikt nie robi osoby zajętej przez kogoś innego.

## Jak odznaczać
1. Przed pracą: `git pull`, wpisz przy osobie status **W ROBOCIE**, swoją nazwę czatu i godzinę, od razu wypchnij (tylko ten plik, z `[skip ci]`). Jeżeli wypchnięcie się nie uda, pobierz zmiany i weź następną wolną.
2. Model gotowy do obejrzenia: status **DO AKCEPTACJI**. Pokaż właścicielowi twarz z bliska i całą sylwetkę z 4 stron.
3. Właściciel zaakceptował: status **GOTOWE** i nazwa pliku. Bierzesz następną wolną osobę.
4. Osoba „W ROBOCIE” bez zmian od 12 godzin jest znowu wolna.

## Ekipa właściciela (najpierw)
| Nr | Osoba | Pliki w wydaniu „Postacie” (nie zmieniać, nie kasować) | Status | Kto, kiedy | Plik gotowy |
|---|---|---|---|---|---|
| 1 | Patryk (właściciel, sam dał swoje zdjęcia) | `Patryk_oryginal_13-11.zip`, `Patryk.zip` | W ROBOCIE | pierwszy czat od postaci | |
| 2 | Kamil | `kamil2.zip` | DO AKCEPTACJI | Claude, czat „Kamil”, 26.12.2026, 14:56 (poprawiona wersja) | |
| 3 | Gitara | `gitara.zip` | WOLNE | | |
| 4 | Monika | `Monika.zip`, `Monika_oryginal_20261114.zip` | DO AKCEPTACJI | Claude, czat „Monika”, 26.12.2026, 14:48 | gałąź `postac-monika`, paczka `monika`: sam model, jeszcze bez szkieletu, mimiki i zębów (nie podpinać animacji) |
| 5 | Aneta | `Aneta_globalna_Unity.zip` | W ROBOCIE | Claude, czat „Kamil”, 26.12.2026, 14:56 | |
| 6 | Kiler | `kiler.zip`; nowe zdjęcia dał właściciel 26.12, 14:29 | W ROBOCIE | Claude, czat „Michał”, 26.12.2026, 14:30 | |
| 8 | Michał | podaje właściciel | GOTOWE, wygląd zaakceptowany na podglądzie (Unity niesprawdzone) | Claude, czat „Michał”, 26.12.2026, 14:27 | gałąź `postac-michal`, paczka `michal` (dwa stroje: codzienny i sportowy) |
| 7 | Mateusz | `mateusz.zip` | WOLNE (potwierdzić z właścicielem) | | |

## Zawodnicy ligi (dopiero po ekipie, najpierw tylko obejrzeć, czy w ogóle wymagają poprawek)
Krov, Vexa, Danny, Nina, Bokser, Pitbull, Goryl, Bulldog. Brax i Nyxa: niczego nie zmieniać bez zgody właściciela.

Zwykłych ludzi z miasta nie poprawiać (właściciel, 26.12.2026, 01:55).

## Wymagania dla każdej osoby
- Podstawą jest oryginał i zdjęcia od właściciela. Twarz podobna do prawdziwej osoby.
- Blender, sam model, **bez animacji**, poza T, szkielet Mixamo 65 kości.
- Osobne części na jednym szkielecie: ciało, włosy, ubrania, buty. Osobne oczy, zęby, język. Kształty mimiki i mowy. Pełne dłonie z palcami.
- Skóra z porami i naturalnym połyskiem, włosy z pasm, ubrania z grubością i szwami.
- Materiały PBR do Unity 6.7 URP (zasady w `AGENTS.md`), bez wypalonego światła. GLB, 1 jednostka = 1 metr.
- Repozytorium jest publiczne: modeli, zdjęć i wizerunków osób nie wrzucać tu w otwartej postaci.

## Jak oddać gotową postać (26.12.2026)
Zamknij ją narzędziem `unity-tools/mistrzowie/windows/paczka_pc/zamknij.py` (hasło niepotrzebne, otworzy ją tylko komputer właściciela) i wypchnij folder `pc` na osobną gałąź `postac-imię`, na przykład `postac-patryk`. Wpisz to w tabeli. Animacje dokłada i sprawdza w Unity Claude, konto 2.
