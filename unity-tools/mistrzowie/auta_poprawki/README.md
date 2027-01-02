# Poprawki aut: okrągłe koła i drzwi

Skrypty, którymi policzono paczkę `auta-poprawki` (gałąź `miasto-auta-poprawki`). Zapis warsztatowy: ścieżki do danych gry trzeba podać swoje.

- `eksport.py`: wyjmuje auta salonu z paczek wydanej gry (UnityPy), `okraglosc.py` i `kola_lod.py`: pomiar kół.
- `zaokr.py`: punkty na prawdziwym łuku dla krawędzi leżących na okręgu, wzór felgi i UV bez zmian.
- `nowe_drzwi.py`, `ciecie.py`: drzwi E7, GT i S9 po linii szwu; `reszta.py`: Graphite i Gran Coupé; `odwrocone.py`, `metalik.py`: ściany tyłem do przodu.
- `k6_salon.py`: pickup K6 z pliku właściciela do dwóch GLB salonu (przód +Z, zawiasy, klapa, kierownica, znaczki, paleta materiałów, model z daleka); `probny_k6.py`: kod drzwi gry na gotowym K6.
- `miasto_popr.py`: drzwi SPKP i radiowozów, `klas_kola.py`: koła ciężarówek, Żuka i niebieskiej Syreny z daleka; `probny_miasto.py`: importer gry na tych autach.
- `drzwi_klas.py` (z `kd_obrys.py`, `bryla.py`, `okna.py`, `wnetrze.py`): drzwi, szyby i prawe koło Starów, Żuka i niebieskiej Syreny wycięte z zamkniętej bryły nadwozia (manifold3d), `klas_zapis.py`: zapis, `zamkniete.py`: porównanie zamkniętego nadwozia ze starym.
- `buduj.py`: całość i zapis `.bytes`; `probny.py` i `Silnik.cs.txt`: uruchomienie `BraxAutaPoprawki.cs` poza Unity.

## Format `.bytes`

`BXA1`, liczba operacji, potem operacje. Ścieżka to lista (nazwa, który z rodzeństwa o tej nazwie) od korzenia GLB. Współrzędne lokalne węzła, układ Unity.

- `T` nowe miejsce węzła (używana jest pozycja), `P` nowy zawias, `C` nowa część pod zawiasem (materiały z węzła źródłowego według slotów), `R` przepięcie części pod zawias, `M` nowa siatka węzła (z obrysem starej do kontroli), `D` usunięcie.
