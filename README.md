# MIASTO MISTRZÓW: statek

Zamknięte paczki dla wykonawcy wersji Windows. Otwiera je tylko komputer właściciela
(`unity-tools/mistrzowie/windows/paczka_pc/pobierz_paczke.ps1`).

| Paczka | Stan | Otwarcie |
|---|---|---|
| `serafina-v4` | **NAJNOWSZE, wersja 4 (31.12): CAŁA SERAFINA** 150 × 21 m zrobiona od nowa: kadłub, tarasy, wszystkie sale i kajuty, światło zapisane w plikach, skrypty, instrukcja. Zastępuje `statek`, `serafina` i `serafina-poprawka` | `pobierz_paczke.ps1 miasto-statek serafina-v4` |
| `divina-v4` | **NAJNOWSZE, wersja 4 poprawiona (31.12): CAŁA P&M Divina** 230 × 33 m zrobiona od nowa: kadłub, tarasy, 12 pokładów, wszystkie sale i kajuty, światło zapisane w plikach, skrypty, instrukcja. Zastępuje `divina` i `divina-nowa` | `pobierz_paczke.ps1 miasto-statek divina-v4` |

Starsze paczki (`statek`, `serafina`, `serafina-poprawka`, `divina`, `divina-nowa`, `statek-hol-proba`) usunięte 2.01.2027 na polecenie właściciela.

W środku paczki instrukcja jest w pliku `Statek/INSTRUKCJA.txt`.

**Cała Serafina, wersja 4 (paczka `serafina-v4`):** usunąć `Assets/Statek` i `Assets/SerafinaNowa`, nowy folder trafia do `Assets/Statek`. Kolejność kroków jest w `Statek/INSTRUKCJA.txt`: menu „Miasto Mistrzow/Serafina”, najpierw „1. Ustawienia projektu (raz)”, potem „2. Uloz caly statek”. Paczki `statek`, `serafina` i `serafina-poprawka` nie są już potrzebne.

**Cała P&M Divina, wersja 4 (paczka `divina-v4`):** usunąć `Assets/Divina` i `Assets/DivinaNowa`, nowy folder trafia do `Assets/Divina`. Kolejność kroków jest w `Divina/INSTRUKCJA.txt`: najpierw menu „1. Ustawienia projektu (raz)”, potem „2. Uloz caly statek”. Paczki `divina` i `divina-nowa` nie są już potrzebne.

**Kto pobrał `serafina-v4` albo `divina-v4` przed godziną 10:30 31.12, musi pobrać od nowa** (usunąć `Assets/Statek` albo `Assets/Divina` i folder starej paczki). Ostatnie poprawki w obu statkach:

- podłogi, ściany i ekrany telewizorów nie migoczą już tam, gdzie dwie powierzchnie leżały równo jedna na drugiej (balkony, wnęki szalup, podesty schodów, klub, kabiny),
- zielone znaki wyjścia na Divinie wiszą nad drzwiami (w 14 salach wisiały na środku sali),
- na Serafinie głośniki są przy telebimie, a buty stoją na balkonach (leżały na poziomie wody).

**Kto pobrał `divina-v4` z 30.12 albo z nocy na 31.12, musi pobrać od nowa** (usunąć `Assets/Divina` i folder starej paczki). Co się zmieniło 31.12:

- kolory: jasne materiały (biel, ceramika, miedź, stal) były w plikach za ciemne i bez rysunku, teraz są takie jak w projekcie,
- szklana ściana holu na burcie od nowa, widać przez nią prawdziwy hol; szkło balkonów i okien nie jest już mleczne,
- restauracja: oba akwaria od nowa, z rybami i koralowcami z rafy w grze; ryby pływają (`DivinaRyby.cs`, tory w `ryby.json`),
- zorza na lodowisku i korona w klubie mają swoje obrazy (były białe pasy), smugi reflektorów są delikatne, słabe światełka nie świecą już pełną mocą,
- statek z bardzo daleka nie ma już dziur w kadłubie i kominach.

**Do gry idzie ten statek zamiast starej AURELII przy wyspie** (punkty 186 i 241 z listy).
