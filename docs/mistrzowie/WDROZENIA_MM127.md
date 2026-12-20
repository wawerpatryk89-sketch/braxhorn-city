# Miasto Mistrzów • wznowienie MM127

Gałąź `gpt/miasto-mistrzow-kasyno-t11-20261105`. Stan z 21.12.2026. Kontynuuj od K01–K12. Najpierw porównaj zmiany od ostatniego zapisu z listą poniżej. Zachowaj pracę innych wykonawców. Po każdym wdrożeniu aktualizuj odpowiedni wiersz razem z kodem i paczką.

## Co jest zapisane w repozytorium

- `61379ed9` zastępuje lokalizację Z935 z `a787f6d2`. Własny komisariat X400, więzienie, depozyt 80 aut, dwie zatoki, H4 przy wyjeździe i szpital Z650. Nie dokładać kolejnego holownika ani starego komisariatu.
- `f2068c1a` obejmuje pokłady, kabiny i kolizje W01 oraz W02. `80b91dd5` obejmuje zapis W1, W2, W3 i Isoli. `2c3e4aa1` rozdziela montaż A2, BOKS 1, MMA i X800.
- `7d612639` i `7f2b5612` obejmują apartamenty przy X800 i otoczenie. `94a230da` obejmuje MMA 4.2 z obsadą. `2de43f79` obejmuje Kasyno Wawer V15 z barem i obsadą.

Na wersji `61379ed9` przeszły 2282 testy źródłowe w 303 modułach. Częściową kompilację przeprowadzono z użyciem zastępników zależności. Wynik dotyczy wyłącznie tej wersji i nie potwierdza działania w Unity ani na telefonie. Po zmianie sprawdź dotknięte moduły i ich zależności. Bez uruchamiania APK.

## Otwarte wdrożenia oryginałów

| Kolejność | Źródło i miejsce | Co pozostało |
|---|---|---|
| 1 | BRAXHORN_Promenada_3D.zip, K01–K12 | Przed przerwaniem wysłano 14 części CMS i zaszyfrowany certyfikat jako obiekty Git. Brak ich w drzewie gałęzi. Odzyskać przygotowany indeks z katalogu roboczego, jeżeli jest dostępny. W przeciwnym razie użyć oryginału z Biblioteki. Podłączyć modele, kolizje i wszystkie 60 punktów obsługi. Usunąć podwójne bryły, szyldy, towar i wyposażenie. Zachować tarasy i oświetlenie. Obsada pawilonów powstaje osobno. |
| 2 | MM127_V10, 30_Panorama_V2.blend oraz BRAXHORN_Panorama_V2.blend | Wiadukt z widokiem na morze. Użyć transformacji z V10. Zakres w Unity X 620–900, Z od −185 do −159. Sprawdzić dojścia, barierki i ruchome elementy. |
| 3 | MM127_V10, 31_Aquapark.blend oraz BRAXHORN_Aquapark_Mewy.blend | Działka X426 Z87 w planie. Zastąpić stary generator po zweryfikowaniu pełnego modelu. Zachować wnętrza, baseny, zjeżdżalnie, wodę i animacje. Nie stosować ponownego skalowania współrzędnych sceny V10. |
| 4 | BRAXHORN_FALA_3D.zip, 29_Promenada_FALA.blend | Lokalny model drugiego baru wraz z LOD i kolizjami. Położenie Unity (318.60, 0.20711, −133). Zachować pierwszy Beach Bar i E1. |
| 5 | 35_Stacja_Z330.blend, BRAXHORN_Stacja_V5.blend, BRAXHORN_Stacja_WAV_V3.zip | Sprawdzić zgodność z pakietem Unity stacji, stanowiska obsługi, animacje i głosy, kasę, tankowanie i myjnię. Położenie Unity (330.97222, 0.12211, 449.17221). Zachować oba wjazdy. |
| 6 | BRAXHORN_Wlewy_16_V3.zip i BRAXHORN_P4_Eksport.zip | Porównać 16 pojazdów z mapowaniem wlewów i sprawdzić wolne miejsca P4 przy X400. Nie zastępować aut innych wykonawców bez porównania wersji. |

Powyższa kolejka obejmuje rozpoznane braki. Dla następnych przekazań porównać nowe paczki z rejestrem w `unity-tools/mistrzowie/montaz_wlasciciela.py` i miejscem wywołania w kodzie. Zachować dostarczone postacie, animacje twarzy i ciała, audio oraz interakcje. Prywatne pliki modeli i nagrań umieszczać wyłącznie w zaszyfrowanych paczkach projektu. Za potwierdzenie przyjąć odczyt wersji z gałęzi, a test w Unity odnotować oddzielnie.
