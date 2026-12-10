# Flagi — flagi miasta (BRAXHORN)

Właściciel 9.12.2026 19:47: „Tak, zrób Braxhorn ... nie żadnej ten. Znaczy Riva ... I tam jak są jakieś flagi, pamiętaj, każda flaga ma powiewać”.

| Plik | Co | Źródła |
|---|---|---|
| `braxhorn_bandera.png` | bandera BRAXHORN 3:2, 1536 × 1024: czarne pole, podwójna złota ramka, złoty byk, napis BRAXHORN | złoty byk z muralu wejściowego właściciela, wzięty z `../ArenaFlags/arena_flags.png` (czarna komórka); napis: Montserrat SemiBold (SIL OFL 1.1, `unity-tools/mistrzowie/fonts/OFL.txt`); splot tkaniny: **Poly Haven — Stretch Poplin** (CC0, Colormass / Rico Cilliers, https://polyhaven.com/a/stretch_poplin), kilka procent jasności |

| `g1_granat.png`, `g1_czerwien.png`, `g1_biel.png` | flagi przed G1 w ich dawnych kolorach (granat, czerwień, biel), gładka tkanina z obszyciem przy maszcie | splot: **Poly Haven — Stretch Poplin** (CC0) |
| `puls_baner.png` | wysoki baner dyskoteki PULS: fiolet, biała linia pulsu, napis PULS | napis: Montserrat SemiBold (SIL OFL 1.1); splot: **Poly Haven — Stretch Poplin** (CC0) |

Generator: `unity-tools/mistrzowie/flagi/make_flagi.py <stretch_poplin_diff_1k.jpg>` (bandera) i `unity-tools/mistrzowie/flagi/flagi_miasta.py <stretch_poplin_diff.jpg>` (G1, PULS; 10.12 właściciel: „flagi przed salonem samochodu, na przykład przed dyskoteką, jak są gdzieś jeszcze”). Salon aut i tor kładów noszą banderę BRAXHORN.
Powiewa w shaderze wierzchołków (`Assets/Editor/Mistrzowie/BraxChampionsFlag.shader`, ten sam co flagi przed areną) — bez skryptu i bez CPU; flaga na maszcie: `BraxChampionsFlagi.NaMaszcie`.
