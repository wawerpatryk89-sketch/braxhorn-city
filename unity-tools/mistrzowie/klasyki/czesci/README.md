# Stajnia: auta z części Tripo i ze skanów muzeum (narzędzia robocze, 02.12.2026)

**Stan: praca przerwana przez właściciela 02.12.2026 o 20:42.** Narzędzia zostały do sprawdzenia przez innego wykonawcę. Nic z tego nie jest w paczce gry ani w Unity. Pełny opis stanu, decyzji i błędów jest w projekcie: `claude/braxhorn-city-STAJNIA-PRZEKAZANIE-02-12.md`.

Ścieżki w skryptach są ustawione na katalog roboczy czatu `/home/claude/pv` i trzeba je zmienić:
- `/home/claude/pv/klasyki_src` to rozszyfrowana paczka klasyków;
- `/home/claude/pv/bake_env` to wirtualne środowisko z `bpy` 4.4;
- `/home/claude/pv/three` to `npm i three` do podglądu.

Modeli właściciela, skanów i paczek nigdy nie wolno commitować, bo repozytorium jest publiczne.

| Plik | Co robi |
|---|---|
| `czesci_auto.py IN.glb ROLE.json OUT.glb` | Auto z części Tripo bez tekstur. Każda część dostaje rolę: lakier, chrom, guma, szyba, kolo, lampy_nowe, … Lakier jest łączony i wypalany (normal mapa z pełnego modelu), malowany w teksturze (kolor, pas, napis), dostaje nowe szyby z obrysu, znaczki 3D właściciela i tablice. |
| `muzeum_bake.py SCAN.glb OUT L [--odwroc] [--tri N] [--bez-norm] [--tylko-normal]` | Blender: model zmniejszony do N trójkątów, nowe UV, wypalenie koloru, normalnych, chropowatości i alfy. **Poprawka z 02.12:** zaznaczenie UV i małe marginesy. Wcześniej wyspy zajmowały 4% mapy, teraz około 34%. |
| `muzeum_glb.py DIR OUT.glb [--odwroc]` | Składa wypalone mapy w jeden GLB (RGBA, normal, MR), przodem do +Z. |
| `muzeum_mo.py SCAN.glb CFG.json OUT.glb` | Skan muzeum jako milicja: lakier znaleziony w teksturze (bez kół, lamp i czarnych części) i przemalowany z zachowaniem cieni skanu. Do tego pas, napis MILICJA, kogut, tablice, ciemne szyby i wnętrze. |
| `felgi_kod.py`, `kolo_klasyk.py` | Felgi z kodu salonu (`BraxChampionsFelgiKod.cs`) przepisane do Pythona, plus próba felgi stalowej. **Właściciel: felgi salonu nie idą na klasyki.** Plik zostaje jako wzór. |
| `promien.py` | Promień wzdłuż osi Z na zbiorze trójkątów (bez rtree), używany do znaczków i tablic. |
| `render_sf.js` | Podgląd three.js. Opcja `solo` pokazuje każdą część osobno na czerwono, `hide` ukrywa części po nazwie, `orto` daje rzut. |
| `konfig/*.json` | Role części i malowanie: maluch, Polonez MO, Nysa MO, furgon MO, Fiat 125p MO. |

`szyba_jasna_unity.patch` to niezastosowana zmiana `BraxChampionsKlasyki.cs`. Robi szkło klasyków przezroczystym (alfa 0,47). Wejść może dopiero razem z nową paczką aut, które mają wnętrze. Ze starą paczką auta bez wnętrza pokazywałyby puste środki.
