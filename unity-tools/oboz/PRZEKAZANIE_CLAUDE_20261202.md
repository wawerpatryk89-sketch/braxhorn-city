# OBÓZ — PRZEKAZANIE PRACY (Claude, 2.12.2026, 03:55)

Właściciel 2.12.2026, 03:52: zlecenie dla tego wykonawcy zakończone — „całe zlecenie zapisać i przekazać nowemu
wykonawcy”. Poniżej stan bez upiększeń. **Faktem jest tu tylko to, co sprawdzone w plikach albo pomiarem; reszta
oznaczona jako niesprawdzona.**

## 0. Gdzie co leży

| Co | Gdzie |
|---|---|
| Kod obozu (wypchnięty, testy źródeł OK) | gałąź `codex/oboz-przebudowa-pbr-20261105` |
| Mimika Braxa i Nyxy — robota NIEZAAKCEPTOWANA, nie trafia do buildu obozu | gałąź `claude/oboz-mimika-przekazanie-20261202` (od obozu, jeden commit na wierzchu) |
| Dokument z historią nocy 1/2.12 | projekt claude.ai: `claude/braxhorn-city-OBOZ-TRENER-NAKLADANIE-ANIMACJI-02-12.md` |
| Zasady obowiązujące wszystkich | `AGENTS.md` na `main` (m.in. GLOBALNY STANDARD POSTACI I ANIMACJI v1.0 z 1.12) i na gałęzi obozu, `ZASADY.md` (gałęzie Areny/pokoju) |

## 1. Decyzje i zakazy właściciela z tej nocy (obowiązują następcę)

- **Gwizdek trenera — odrzucony.** „Zero akceptacji”, „barki latają”. Nie wstawiać. Kod narzędzia został tylko jako ślad.
- **Filmy z narzędzia przeglądarkowego nie są dowodem ruchu.** Ruch ocenia się w **pokoju prób** (prawdziwy silnik).
  Mimikę właściciel chce widzieć jako filmiki w czacie — ale bez zasłaniania, bez napisów na obrazie, kamera prosto
  na twarz, z daleka i z bliska.
- **Brax i Nyxa mają ruchy z Areny** (te z gry Areny, nie stare do chodzenia po mieście) + dorabiane później.
  Nie dobierać im ruchów z biblioteki (zakaz z 18.11, zapisany w kodzie pokoju).
- **Standard wyglądu każdej postaci (ZASADY 6.1, 18.11): połysk 0, metal 0, faktura ×1,3.**
- Build APK tylko na wyraźne słowo właściciela, pojedynczo, `workflow_dispatch`. Commit/push to nie zgoda na build.
- Trener ma mieć mimikę tak jak Brax i Nyxa („jak nie ma, to zrób”).

## 2. Stan obozu (gałąź `codex/oboz-przebudowa-pbr-20261105`)

Wypchnięte i przetestowane źródłowo (409 testów, zakresy C# 0 błędów). **Nic z tego nie było skompilowane w Unity.**

- **Największe ryzyko:** od ostatniego zbudowanego SHA `5e822b16` (1.12, 15:55) zmieniło się ok. 70 plików C#
  (przesiadka na Braxa i Nyxę z Areny, walka, tarcze z Nyxą, plan dnia, trener, standard wyglądu). Pierwszy build
  może paść na kompilacji.
- **Tarcze z Nyxą (v4) + wgniecenie poduszki** — policzone na siatkach (blokada ciała 0,0 cm w pomiarze), czekają na
  akceptację właściciela (`tarcze_ciosy_v4.jpg`, `wgniecenie.jpg`). Uwaga: przy krawędziach tarcz możliwa szczelina
  do ok. 1,5 cm (poduszka liczona jako prostopadłościan).
- **Murale na całych ścianach** (domki, pawilon, siłownia) — czekają na akceptację (`murale_cale_sciany.jpg`).
  Audyt sceny liczy teraz 7 murali (było błędnie 4).
- **Trener** (`BraxObozTrener.cs`, `BraxObozTrenerBudowa.cs`): stoi przy starcie, wydaje polecenia worki → tarcze →
  sparing, sprawdza z prawdziwych zdarzeń gry, upomina, ocenia 1–6. Postać z paczki właściciela, 8 animacji stojących
  z rozstawem ramion (ręka w ciele 0,0 cm w pomiarze). **W buildzie go nie będzie**, dopóki oryginalny plik
  `BRAXHORN_CAMP_TRENER_MODEL_ANIMACJE_ODCHUDZONY.zip` (41 154 829 B, SHA-256 `a14d7ff0…501b`) nie trafi do prywatnego
  szkicu `postacie-globalne-20261112` albo `oboz-owner-remodel-20261105` (`owner_trainer_assets.py` szuka w obu).
- **Standard bez połysku:** Brax i Nyxa w scenie obozu dostają shader `Braxhorn/Oboz Postac Areny`
  (`Assets/Oboz/ObozPostacAreny.shader`); shader Areny `SourcePBR.shader` zostaje kopią 1:1 (pilnuje go suma SHA-256).
  Trener: materiał `ObozCharacter` ustawiony na standard.
- Narzędzie `unity-tools/oboz/animacje/naloz_mixamo.*` — nakładanie animacji Mixamo na szkielet Mixamo z pomiarami
  (długości kości, ręka w ciele). Do pomiarów, nie do akceptacji.

## 3. Mimika Braxa i Nyxy — NIEZAAKCEPTOWANA (gałąź `claude/oboz-mimika-przekazanie-20261202`)

Co jest:
- `unity-tools/oboz/twarz/twarz_postaci.py` — robi to samo co wspólny `osiedle_twarz.add_face`, ale na siatce Areny
  (model.bytes), bez Blendera; funkcje obrazu (atlas, powieki, usta, zęby) bierze z `osiedle_twarz.py` **z main bez
  zmian** (ZASADY 6.0 — rejon nie trzyma kopii potoku). Wynik: atlas 8 faz + `twarz.bin` (UV2, kształty BraxJaw
  i BraxRound na wierzchołek).
- `punkty.json` — punkty oczu i ust zmierzone na siatkach Areny (punkty z pokoju prób były dla modeli z biblioteki
  i trafiały obok oczu, u Nyxy w nos).
- `zrob_twarze.sh` + krok w `oboz-unity-build.yml` (nie blokuje) — dane twarzy w buildzie.
- `Assets/Editor/Oboz/BraxObozTwarz.cs` + wywołanie w `BraxObozActors.Postac` — kopia siatki z UV2 i kształtami,
  wspólny shader `Braxhorn/Obsada Osiedla` i skrypt `BraxMimikaOsiedla` (oba przyniesione z main bajt w bajt).
- `twarz_film.py/.html/.js` — film mimiki (prawdziwa siatka, ruchy Areny IDLE i PREFIGHT_TALK, głos z pokoju prób).

Dlaczego odrzucone (właściciel 03:50–03:51):
- **usta prawie się nie otwierają** — przy otwarciu 16 / 14 (skala 256) to ok. 1,5 cm, na pysku minotaura niewidoczne;
  trzeba wyraźnie więcej (wartość do dobrania — 40 / 36 nie były sprawdzone),
- **mrugania nie widać** — mruganie trwa 0,2 s jak u człowieka, przy pochylonej głowie i świecących oczach znika;
  do oceny pokazać wolniej i z kamerą na wysokości oczu,
- kamera była nad pyskiem, a głowa w pozach Areny pochylona,
- trwało to za długo.

Uwaga techniczna: zamknięte powieki u minotaurów mają widoczne pionowe smugi (wspólny algorytm próbkuje skórę
spod oka kolumnami — przy sierści wychodzą pasy). W ruchu (0,2 s) słabo widoczne, na stopklatce tak.

W grze: mruganie działa zawsze, usta ruszają się tylko z głosem (`BraxMimikaOsiedla.Wypowiedz(AudioSource)`) —
Brax i Nyxa w obozie nie mają jeszcze nagranych kwestii. **Nic z mimiki nie było uruchomione w Unity.**

## 4. Pokój prób

- Osobna gałąź `claude/pokoj-prob-postaci`, workflow `postacie-proba.yml` (ok. 15 min, lekki APK).
- Build pokoju z Braxem i Nyxą (run 46792071271, 2.12 03:03) **padł po 2 min**: pokój celowo odrzuca Braxa i Nyxę,
  bo składa postacie z FBX z ruchami z biblioteki, a to właściciel wyłączył 18.11. Puszczony bez przeczytania tej
  zasady — błąd wykonawcy. Żeby Brax i Nyxa weszli do pokoju z ruchami z Areny, pokój musi umieć wczytać eksport Areny
  (tak jak robi to obóz: `ObozArenaImport`, `arena_fighters.py`). Tego nie zrobiono.

## 5. Ograniczenie tej sesji (dla właściciela)

Sesja Claude w tym środowisku **nie mogła wysyłać plików do wydań GitHuba** (sieć przepuszczała tylko polecenia
tekstowe; `gh release upload` → 403). Kod szedł normalnie. Nowa sesja może nie mieć tego ograniczenia — warto
sprawdzić na początku jednym małym plikiem.

## 6. Błędy tego wykonawcy (żeby ich nie powtarzać)

- pisanie faktów bez sprawdzenia („mimiki się nie da”, „pokój jest z gałęzi Areny”, „Brax i Nyxa mają inny szkielet”
  — mają ten sam szkielet Mixamo, w pozie A),
- filmy z narzędzia podawane jako dowód ruchu; film „z bliska” z napisami zasłaniającymi obraz,
- build pokoju bez przeczytania jego zasad,
- zmiana pliku Areny pilnowanego sumą (od razu cofnięta),
- za długi czas pracy bez pokazania wyniku.
