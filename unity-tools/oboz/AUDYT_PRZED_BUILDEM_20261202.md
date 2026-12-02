# OBÓZ — globalny audyt przed buildem (zasada właściciela 2.12.2026, 04:49)

Stan na gałęzi `codex/oboz-przebudowa-pbr-20261105`, Claude, 2.12.2026 (rano + aktualizacja 17:45). Ostatni zbudowany SHA: `5e822b16` (1.12, 15:55).
**Warunek właściciela dla buildu:** w buildzie cała trójka (Brax, Nyxa, trener) i audyt. Polecenie 2.12, 17:18: „do buildu ma trafić
Brax, Nyxa, trener z mimiką, mowa, charakter (wstępny) i funkcjonalność obozu na próbę”.
**Trener:** sesja nie może wgrać pliku do szkicu (bramka GitHuba: `gh release upload` → 403, REST `uploads.github.com` → 415 „only JSON”).
Właściciel 2.12 ok. 17:25 wybrał „Tak, wrzuć publicznie”: paczka V4 leży w `unity-tools/oboz/trener/` (SHA `85a399f9…`),
instalator bierze ją, gdy nie ma jej w szkicu (sprawdzone: `preflight` PASS, `restore` → 32 pliki, 27 klipów, MouthOpen_V4 + Blink_V4).

## 1. Zmiany od ostatniego buildu
- **73 pliki C#** (+7227/−485), w tym:
  - cały silnik walki Areny w `Oboz/Arena` (34 pliki; kopia z projektu Areny, edytor 6000.3.27f2 — obóz buduje na **6000.0.58f2**);
  - 17 plików edytora obozu;
  - 20 plików skryptów gry.
- **Moje zmiany z nocy:**
  - mimika na geometrii: `BraxObozMimika`, `BraxObozTwarzRuch`, dane `unity-tools/oboz/twarz/twarz_*.json`;
  - trener V4: instalator i `BraxObozTrenerBudowa`;
  - charakter trenera, sędzia, Nyxa na polecenia: `BraxObozTrener`, `BraxObozNyxa`, `BraxObozWalka.Startuje`;
  - kwestie: `BraxObozKwestie`, 124;
  - głosy: `BraxObozGlosy`, `BraxObozGlosyBudowa`, nagrania w `Assets/Oboz/Glosy` (commit `83f36ec`: 124 kwestie, propozycja trener 1 / Brax 2 / Nyxa 1; do wymiany po wyborze właściciela).

- **Po południu 2.12 (po uwagach właściciela):**
  - Brax — mimika v2 (zaakceptowana 16:19): `twarz_rig2.py`/`eksport2.py`, dane schematu 2 (trójkąty skóry na linii warg zastąpione
    podzielonymi, nowa skóra w podsiatce skóry), zęby w rzędzie po łuku, czarne źrenice; `BraxObozMimika.cs` czyta schemat 1 i 2;
    `silaMowy = .6`.
  - Nyxa — mimika v2 tą samą metodą (film do wglądu właściciela 2.12 wieczór).
  - Gesty z gardy — odrzucone przez właściciela, NIE weszły (nic w gałęzi).

## 2. Sprawdzone bez Unity
- Testy źródeł obozu: wszystkie OK (`python3 -m unittest discover -s unity-tools/oboz/tests`).
- `check_csharp_scopes.py`: 383 pliki, 0 błędów (składnia i zakresy).
- Ręczny przegląd wywołań w moim kodzie: każda użyta metoda i pole istnieje w projekcie (BraxGui, BraxObozNyxa, BraxObozMiejsceWalki, BraxGymPlayer.view, Mesh API Unity 6.0).
- **Niesprawdzone:** kompilacja Unity. Kompilatora C# 9 nie da się uruchomić w sesji: `mcs` zna tylko C# 7, a pobranie Roslyna zostało zablokowane. Pierwszy build może paść na kompilacji, najpewniej w kodzie Areny (inna wersja Unity) albo w plikach poprzednika.

## 3. Kompresja i import
- **Trener:** tekstury 2048 z GLB jako PNG; reguła `characters/` w `BraxObozImport`: Android 2048 ASTC 4×4, mipmapy, streaming, bez Read/Write. Kolor sRGB, szorstkość i metal liniowo.
- **Mimika v2:** atlas kolorów 83×1 px (RGBA32). Brax: siatka postaci − 39 trójkątów warg + 699 wierzch. nowej skóry + 21,9 tys. wierzch.
  dodatków (zęby, wnętrze, język, dziąsła, powieki, źrenice); Nyxa: + 687 / 13,7 tys. 2 kształty (JawOpen, Blink).
  Kontrola danych: siatka odtworzona z JSON tak jak w C# i wyrenderowana (zgodna z podglądem); kolejność wierzchołków trójkątów
  zgodna z normalną po zamianie osi z (dodatki 100 %, skóra 100 %) — przód trójkąta widoczny przy cullingu.
- **Głosy:** Vorbis mono 24 kHz, jakość 0,55, CompressedInMemory, ok. 10–15 KB/s. 124 kwestie = 123 pliki (jedna kwestia powtarza się u Nyxy), 3,4 MB. Whisper (small, pl): średnia zgodność z napisem 0,94; 12 słabych ujęć nagranych ponownie. Test `test_nagrania_wszystkich_kwestii` pilnuje pokrycia, `.meta` i długości (bez doklejonego bełkotu).
- **Uwaga:** build obozu nadal przywraca stare nagrania Pipera dla postaci tła (`restore_dialogue.py`, kwestie sparing/worek/odpoczynek). To ten sam silnik co na osiedlu — decyzja właściciela, czy zostają.
- Brax i Nyxa: tekstury Areny bez zmian (import Areny 1:1).

## 4. Migotanie
- **Powieki:** przy otwartym oku powieka ma zerową powierzchnię (niewidoczna). Zamknięta leży 1,4–1,8 mm nad skórą. Przy bliskiej płaszczyźnie 0,3 m precyzja głębi na 10 m to < 0,1 mm, więc z-fightingu nie ma.
- **Wnętrze pyska:** wewnątrz głowy (sprawdzane promieniem, zapas 1,5 mm). Zęby i dziąsła ≥ 1,2–1,5 mm za skórą (sprawdzane promieniem),
  przy zamkniętym pysku niewidoczne (podglądy zamkniętego pyska bez prześwitów). Pas grubości warg przy zamkniętym pysku złożony
  na linii warg (zerowa powierzchnia, ciemna tekstura linii warg) — bez migotania na skórze.
- **Murale i tarcze poprzednika:** w buildzie sprawdza je audyt sceny (`BraxObozSceneAudit`: „Mural odsunięty lub wbity”).

## 5. Rysowanie
- Siatki Areny mają granice 1000 m (import Areny), więc nie znikają przy podmianie siatki na wersję z mimiką. Trener: `updateWhenOffscreen`.
- Nyxa przestaje być rysowana dalej niż 70 jednostek (jej skrypt), a w biegu na polecenie jest zawsze widoczna.
- Trener przestawia się tylko na start walki (do ringu) i z powrotem poza kadrem, więc niczego nie przenika.

## 6. Funkcje do sprawdzenia na telefonie
- **Trener:** zbiórka, polecenia (worki, tarcze, sparing), doping, ponaglenia, ocena 1–6, sędzia (start, podpowiedzi, werdykt).
- **Nyxa:** bieg ruchem RUN z Areny na stanowisko, trening w cieniu przy workach (1,9 m od worka), mata tarcz, ring; po przeszkodzie pojawia się poza kadrem.
- **Brax i Nyxa:** mruganie, usta przy kwestiach (z głosem, gdy jest nagranie).
- **Stacje (bez zmian w tej nocy):** minigry Rytm, Siła, Refleks, Tarcze, statystyki, energia, sen.

## 7. Ryzyka
1. Kompilacja (pkt 2).
2. Trener z FBX z Blendera: awatar Humanoid z nazw `mixamorig:` (65 kości). Kolejność podsiatek z FBX daje kolory wnętrza ust; przy innej kolejności kolory dobierane są po liczbie trójkątów.
3. Bieg Nyxy po linii prostej, bez NavMesh: przy przeszkodzie omija bokiem, a gdy gracz nie patrzy — pojawia się na miejscu.
