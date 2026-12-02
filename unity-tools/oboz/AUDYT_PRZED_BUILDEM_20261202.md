# OBÓZ — globalny audyt przed buildem (zasada właściciela 2.12.2026, 04:49)

Stan na gałęzi `codex/oboz-przebudowa-pbr-20261105`, Claude, 2.12.2026 rano. Ostatni zbudowany SHA: `5e822b16` (1.12, 15:55).
**Warunek właściciela dla buildu:** w buildzie cała trójka (Brax, Nyxa, trener) i audyt. Trener wejdzie do buildu dopiero,
gdy plik `BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip` będzie w szkicu wydania `postacie-globalne-20261112`.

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

## 2. Sprawdzone bez Unity
- Testy źródeł obozu: wszystkie OK (`python3 -m unittest discover -s unity-tools/oboz/tests`).
- `check_csharp_scopes.py`: 383 pliki, 0 błędów (składnia i zakresy).
- Ręczny przegląd wywołań w moim kodzie: każda użyta metoda i pole istnieje w projekcie (BraxGui, BraxObozNyxa, BraxObozMiejsceWalki, BraxGymPlayer.view, Mesh API Unity 6.0).
- **Niesprawdzone:** kompilacja Unity. Kompilatora C# 9 nie da się uruchomić w sesji: `mcs` zna tylko C# 7, a pobranie Roslyna zostało zablokowane. Pierwszy build może paść na kompilacji, najpewniej w kodzie Areny (inna wersja Unity) albo w plikach poprzednika.

## 3. Kompresja i import
- **Trener:** tekstury 2048 z GLB jako PNG; reguła `characters/` w `BraxObozImport`: Android 2048 ASTC 4×4, mipmapy, streaming, bez Read/Write. Kolor sRGB, szorstkość i metal liniowo.
- **Mimika:** atlas kolorów 171×1 px (RGBA32, ok. 0,7 KB). Siatka to kopia siatki postaci + ok. 8,7 tys. wierzchołków dodatków + 2 kształty.
- **Głosy:** Vorbis mono 24 kHz, jakość 0,55, CompressedInMemory, ok. 10–15 KB/s. 124 kwestie = 123 pliki (jedna kwestia powtarza się u Nyxy), 3,4 MB. Whisper (small, pl): średnia zgodność z napisem 0,94; 12 słabych ujęć nagranych ponownie. Test `test_nagrania_wszystkich_kwestii` pilnuje pokrycia, `.meta` i długości (bez doklejonego bełkotu).
- **Uwaga:** build obozu nadal przywraca stare nagrania Pipera dla postaci tła (`restore_dialogue.py`, kwestie sparing/worek/odpoczynek). To ten sam silnik co na osiedlu — decyzja właściciela, czy zostają.
- Brax i Nyxa: tekstury Areny bez zmian (import Areny 1:1).

## 4. Migotanie
- **Powieki:** przy otwartym oku powieka ma zerową powierzchnię (niewidoczna). Zamknięta leży 1,4–1,8 mm nad skórą. Przy bliskiej płaszczyźnie 0,3 m precyzja głębi na 10 m to < 0,1 mm, więc z-fightingu nie ma.
- **Wnętrze pyska:** wewnątrz głowy (sprawdzane promieniem, zapas 1,5 mm). Zęby są ≥ 3 mm za skórą, przy zamkniętym pysku niewidoczne.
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
