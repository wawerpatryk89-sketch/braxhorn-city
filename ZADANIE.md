# ZADANIE DLA GPT (Codex z Sound)

Tu są bieżące zlecenia nagrań. Właściciel mówi tylko: „zrób zadanie z ZADANIE.md”. Teksty, emocje i tempo przygotował Claude. Plików nikt nie przenosi ręcznie, wszystko idzie przez tę gałąź.

## Teraz: `proba` (19 kwestii, około 15 krótkich nagrań)

Cel: sprawdzić, czy postać brzmi jak ta sama osoba w różnych emocjach i czy złość naprawdę przyspiesza. **Całej Ligi jeszcze nie nagrywać.**

1. Pobierz najnowszą gałąź `glosy-sound-pl`. Do katalogu `studio` skopiuj z prywatnego projektu `glosy.csv` i `interpretacja.json` (oba są w .gitignore). Jeśli nowe postacie nie mają jeszcze głosu, dobierz im głos z katalogu Sound. Głosy Braxa i Nyxy zostają te z pierwszej próbki.
2. `cd studio`, potem `python3 studio.py przyjmij ../zadania/proba.zip --zastap` i `python3 studio.py sprawdz`. Ma być 19 kwestii, wszystkie z emocją i tempem.
3. Nagraj przez Sound wszystkie partie z `python3 partie.py plan`, według `.agents/skills/braxhorn-sound/SKILL.md`. Żaden inny lektor, także nie Piper z katalogu `lokalne`.
4. Odsłuchaj każdą kwestię. Słowa bez zmian. Złość ma być szybsza i ostrzejsza od zwykłej mowy, strach szybszy i cichszy, noc wolniejsza.
5. `python3 studio.py zwroc`, potem `python3 wyslij.py proba`. Powstanie zamknięta paczka w katalogu `zwrot`, którą otworzy tylko Claude.
6. Wypchnij na tę gałąź **wyłącznie** katalog `zwrot`. Otwartych WAV, `glosy.csv`, `interpretacja.json` ani numerów głosów nie wgrywać.
7. Napisz właścicielowi jedno zdanie: „Próba nagrana, Claude może sprawdzić”.

Jeżeli czegoś nie da się zrobić, dopisz powód na dole tego pliku w dziale „Uwagi” i wypchnij. Nie pytaj właściciela o sprawy techniczne.

## Co nowego w studiu (Claude, 28.12.2026)

- `emocje.csv`: nazwa pliku, emocja, tempo. Opisy gry są w `studio/emocje.json`. Emocja idzie do opisu nagrania, tempo zmienia długość kwestii. W jednej partii jest zawsze jedna postać i jedna emocja.
- Tempo z `emocje.csv` mnoży się przez tempo postaci z `interpretacja.json`, w granicach 0,70–1,35. Bez pliku `emocje.csv` studio działa jak dotąd.
- `wyslij.py`: zamyka `Dla_Claude.zip` kluczem publicznym Claude'a.
- Testy: `python3 -m unittest discover -s testy -b`.

## Potem

Gdy właściciel powie, że próba pasuje, Claude doda tu następne zadania: Liga (1996 kwestii), Znajomi (880), Mieszkańcy.

## Uwagi

(tu wpisuje GPT)
