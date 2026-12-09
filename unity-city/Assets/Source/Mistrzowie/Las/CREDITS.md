# Las toru kładów — karty drzew

`las_atlas.png` (4096 × 4096, 8 × 4 komórek 512 × 1024; przed 9.12.2026 było 8 × 2): każde drzewo z boku pod 0° i 90°, wyrenderowane z prawdziwych
skanów Poly Haven (wyłącznie ich własne tekstury i siatki, nic nie domalowane). Robią to skrypty w `unity-tools/mistrzowie/las`:
`pobierz_drzewo.py` (model 1k + igły w 4K z ich własną maską alfa), `wypal_drzewa.js` (render 2×), `atlas_lasu.py` (zmniejszenie,
pokrycie maski, kolor pod przezroczystością), `zielen_atlasu.py` (30.11.2026, właściciel: „drzewa szare”: igłom oliwkowym
przesunięty odcień ku zieleni i podniesione nasycenie; kora i maska bez zmian). Używa `BraxChampionsLasKladow` (Unity: dwie skrzyżowane karty na drzewo).

| Komórki | Model | Skąd | Autor | Licencja |
|---|---|---|---|---|
| 0–5 (sosna_a, sosna_b, sosna_c) | Pine Tree 01, warianty a / b / c | https://polyhaven.com/a/pine_tree_01 | Poly Haven | CC0 |
| 6–11 (jodla_a, jodla_b, jodla_c) | Fir Tree 01, warianty a / b / c (lista właściciela) | https://polyhaven.com/a/fir_tree_01 | Poly Haven | CC0 |
| 12–13 (mloda_jodla) | Fir Sapling, wariant a | https://polyhaven.com/a/fir_sapling | Poly Haven | CC0 |
| 14–15 (mloda_sosna) | Pine Sapling Small, wariant a | https://polyhaven.com/a/pine_sapling_small | Poly Haven | CC0 |
| 16–19 (paproc_a, paproc_c) | Fern 02, warianty a / c | https://polyhaven.com/a/fern_02 | Poly Haven | CC0 |
| 20–23 (trawa_a, trawa_c) | Grass Medium 01, large_a / tall_a | https://polyhaven.com/a/grass_medium_01 | Poly Haven | CC0 |
| 24–27 (mlodnik_jodla_a, mlodnik_jodla_c) | Fir Sapling Medium, warianty a / c | https://polyhaven.com/a/fir_sapling_medium | Poly Haven | CC0 |
| 28–31 (mlodnik_sosna_b, mlodnik_sosna_c) | Pine Sapling Medium, warianty b / c | https://polyhaven.com/a/pine_sapling_medium | Poly Haven | CC0 |

9.12.2026 (właściciel 14:26: „I naokoło toru ma być ładny las zrobiony”): dwa dolne rzędy — podszyt i młodnik — dokleił
`atlas_podszytu.py` (górne dwa rzędy bajt w bajt jak były; młode drzewa ocieniowane jak drzewa `zielen_atlasu.zielen`, paprocie i
trawa w kolorze skanu). Karty z tych samych skryptów (`pobierz_drzewo.py` — rośliny z jedną mapą „Alpha”, `wypal_drzewa.js` —
macierze świata przed pomiarem, bo warianty b / c stoją w pliku obok a).

Tekstury gruntu i kłód lasu (`forest_floor`, `pine_bark`, Poly Haven CC0) pobiera `unity-tools/mistrzowie/prepare_assets.py`.
