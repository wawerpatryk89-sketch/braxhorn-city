# Flagi — flagi miasta (BRAXHORN)

Właściciel 9.12.2026 19:47: „Tak, zrób Braxhorn ... nie żadnej ten. Znaczy Riva ... I tam jak są jakieś flagi, pamiętaj, każda flaga ma powiewać”.

| Plik | Co | Źródła |
|---|---|---|
| `braxhorn_bandera.png` | bandera BRAXHORN 3:2, 1536 × 1024: czarne pole, podwójna złota ramka, złoty byk, napis BRAXHORN | złoty byk z muralu wejściowego właściciela, wzięty z `../ArenaFlags/arena_flags.png` (czarna komórka); napis: Montserrat SemiBold (SIL OFL 1.1, `unity-tools/mistrzowie/fonts/OFL.txt`); splot tkaniny: **Poly Haven — Stretch Poplin** (CC0, Colormass / Rico Cilliers, https://polyhaven.com/a/stretch_poplin), kilka procent jasności |

Generator: `unity-tools/mistrzowie/flagi/make_flagi.py <stretch_poplin_diff_1k.jpg>`.
Powiewa w shaderze wierzchołków (`Assets/Editor/Mistrzowie/BraxChampionsFlag.shader`, ten sam co flagi przed areną) — bez skryptu i bez CPU; flaga na maszcie: `BraxChampionsFlagi.NaMaszcie`.
