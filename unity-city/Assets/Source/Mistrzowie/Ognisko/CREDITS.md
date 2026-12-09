# Ognisko na plaży — prawdziwe drewno i kamienie

`drewno.bytes` — siatki ze skanów Poly Haven, uproszczone dla telefonu (meshoptimizer / gltfpack 1.3.0 ze szwami UV,
jak opony toru), zapisane przez `unity-tools/mistrzowie/ognisko/drewno_lod.py`. Tekstury to własne mapy 4K tych skanów
(`prepare_assets.py`). Używa `BraxChampionsOgnisko` (właściciel 9.12.2026 16:35: „ma być drewnem, powiedziałem”).

| Kawałek | Model | Skąd | Autor | Licencja |
|---|---|---|---|---|
| kloda (6 108 trójkątów z 101 802) | Dead Tree Trunk | https://polyhaven.com/a/dead_tree_trunk | Poly Haven | CC0 |
| dry_branches_medium_01_a / b / c (ok. 2 000 każda z ok. 5 600) | Dry Branches Medium 01 | https://polyhaven.com/a/dry_branches_medium_01 | Poly Haven | CC0 |
| namaqualand_stones_01_a … e (230–530 trójkątów każdy z 70 124 razem) | Namaqualand Stones 01 | https://polyhaven.com/a/namaqualand_stones_01 | Poly Haven | CC0 |

Płomienie (9.12.2026 17:26, właściciel: „Zobacz, mam gifa, ogniska ... coś z tego zrobisz?”) to jego własny ogień: jego GIF
`ognisko_animowane_do_gry.gif` (12 klatek, 10 na sekundę), z którego `unity-tools/mistrzowie/ognisko/ogien_wlasciciela.py`
wycina same płomienie (bez jego kamieni i polan) do arkusza 4 × 3. Repozytorium jest publiczne, więc GIF i arkusz są tylko
w zaszyfrowanej paczce `unity-city/Prywatne/braxhorn-mistrzowie-ognisko-20261209` (CI: `install_owner_media.py` →
`Assets/Source/Mistrzowie/OgniskoWlasciciel/ogien/ogien_klatki.png`, poza Gitem).
