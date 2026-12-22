# Miasto Mistrzów • wznowienie MM127

Gałąź `gpt/miasto-mistrzow-kasyno-t11-20261105`. Stan z 21.12.2026. Kontynuuj od porównania przekazanych materiałów do wlewów. Najpierw porównaj zmiany od ostatniego zapisu z listą poniżej. Zachowaj pracę innych wykonawców. Po każdym wdrożeniu aktualizuj odpowiedni wiersz razem z kodem i paczką.

Jak oddać model, sprawdzić go w Unity i puścić build: [MODELE_I_BUILD_KROK_PO_KROKU.md](MODELE_I_BUILD_KROK_PO_KROKU.md).

## Co jest zapisane w repozytorium

- `61379ed9` zastępuje lokalizację Z935 z `a787f6d2`. Własny komisariat X400, więzienie, depozyt 80 aut, dwie zatoki, H4 przy wyjeździe i szpital Z650. Nie dokładać kolejnego holownika ani starego komisariatu.
- `f2068c1a` obejmuje pokłady, kabiny i kolizje W01 oraz W02. `80b91dd5` obejmuje zapis W1, W2, W3 i Isoli. `2c3e4aa1` rozdziela montaż A2, BOKS 1, MMA i X800.
- `7d612639` i `7f2b5612` obejmują apartamenty przy X800 i otoczenie. `94a230da` obejmuje MMA 4.2 z obsadą. `2de43f79` obejmuje Kasyno Wawer V15 z barem i obsadą.

Na wersji `61379ed9` przeszły 2282 testy źródłowe w 303 modułach. Częściową kompilację przeprowadzono z użyciem zastępników zależności. Wynik dotyczy wyłącznie tej wersji i nie potwierdza działania w Unity ani na telefonie. Po zmianie sprawdź dotknięte moduły i ich zależności. Bez uruchamiania APK.

Pakiet K01–K12 z BRAXHORN_Promenada_3D.zip jest podłączony przez BraxPromenada12Montaz. Zachowano tarasy i lampy. Weryfikacja sceny obejmuje podłogi, 60 podstawowych punktów obsługi i trzy osie obrotu w K10. W K01 i K02 działanie obsługi podlega osobnemu sprawdzeniu. Test w Unity i na telefonie pozostaje otwarty.

Wiadukt Panorama V2 z 30_Panorama_V2.blend jest podłączony przez BraxNabrzezeMM127. Zachowano transformację V10 i animację całej sceny. Skrypt kontroluje położenie, schody i szklane elementy. Przejście obu wejść w Unity pozostaje do potwierdzenia.

Aquapark V10 z 31_Aquapark.blend zastępuje wywołania budujące starą wersję. BraxChampionsAquaparkV10 odczytuje niecki, dziesięć osi zjazdów i obieg 24 kół z danych modelu. Sprawdzono położenie każdego końca trasy w odpowiedniej niecce. Do sprawdzenia w Unity pozostają import klipu, kontakt z wodą, otwieranie drzwi i przejazdy. Sterowanie wyposażeniem SPA i szafkami wymaga odrębnej logiki gry.

Wawer Nieruchomości ma dwa osobne biura. Wawer_Promenada.blend zawiera Monikę, jej zdjęcia i lokal na plaży. Wawer_T12.blend zawiera wnętrze T12 i Ewę. W obu eksportach są szkielet 56 kości, klip z ruchem twarzy i odrębny głos WAV. Stara wizualizacja biura nie powinna nakładać się na nową. Sprawdzić w Unity drzwi plaży, siedzenia, ruch ust i obie rozmowy.

Obsada pawilonów obejmuje tylko Maksa w K01 i Lenę w K02. Klipy i audio pochodzą z K01_Maks.blend oraz MM127_K02_Lena.zip. Cena espresso to 9 zł, cappuccino 12 zł, dwóch gałek 14 zł i gofra z owocami 19 zł według cennika projektu. Wybór wywołuje jedną sekwencję. W trybie testowym cena widoczna przy odbiorze nie zmienia salda ani historii. Na logice zamówień i portfela przeszło 12 prób odbioru z saldem 0 zł w symulacji. Sprawdzić ręce, produkty, synchronizację głosu i mimikę w grze. Eksport glTF nie gwarantuje przeniesienia modyfikatorów Shrinkwrap opuszków Leny.

Drugi bar plażowy FALA ma własny model GLB, wersję LOD1 i osobną geometrię COL z BRAXHORN_FALA_3D.zip. Punkt odniesienia (318.6, 0.20711, −133). Pierwszy Beach Bar i lokal E1 pozostają niezależne.

Luca w istniejącym wózku ma pięć zawołań, powitanie i wydanie zamówienia. Sprawdzić słyszalność w znacznej odległości kamery od gracza, podczas skrętu, na postoju, w czasie obsługi oraz po pauzie. Głośność zależy od dystansu do gracza. Sprawdzanie po zapisie wymaga siedmiu par WAV i JSON.

BRAXHORN_Zaloga.blend dodaje 10 osób z indywidualnymi nagraniami i animacjami. DJ Leon w Sunset, Bruno i Nina w Beach Barze, Ada i Oskar w FALI, Maja i Robert w Yacht Clubie, Igor i Ola w RIVA, Klara przy szafkach. AKCJA uruchamia rozmowę z najbliższą osobą. Sprawdzić w Unity nagłośnienie Sunset, dostęp do obsługi przez ladę i jednoczesną dostępność zwykłych usług w lokalach. Ewa i Monika są już w dwóch biurach, więc nie montować ich ponownie.

Stacja Z330 V5 pochodzi z 35_Stacja_Z330.blend (SHA-256 cff1e3dd1f0e15ba0218d07060916ae0147cb94c80c6e7c2ee9d4d66d7596340). Zastępuje generator stacji z Osiedla i poprzednie sterowanie myjni. Punkt (330.97222, 0.12211, 449.17221). Zachowano dwa zjazdy i podróż do stacji oraz myjni. Na placu nie ma pokazowego coupé. Model zawiera 39 punktów i 98 brył. W sklepie są dwie zmiany, 20 kwestii w dwóch ścieżkach i osobny przycisk rozmowy przy kasie. Trzecia postać ma ruch tankowania przy stanowisku 03, bez nagranej kwestii. Kasa oblicza rachunek i wydaje towar wyłącznie w symulacji, bez osobnego portfela. Sprawdzenie w Unity pozostaje otwarte, zwłaszcza drzwi, podział na strefy, rozmowy i dopasowanie pistoletu do aut gracza. Stan paliwa i usług dotyczy danego auta w bieżącej sesji, bez podłączenia zużycia w silniku.

## Otwarte wdrożenia oryginałów

| Kolejność | Źródło i miejsce | Co pozostało |
|---|---|---|
| 6 | BRAXHORN_Wlewy_16_V3.zip i BRAXHORN_P4_Eksport.zip | Porównać 16 pojazdów z mapowaniem wlewów i sprawdzić wolne miejsca P4 przy X400. Nie zastępować aut innych wykonawców bez porównania wersji. |
| 7 | `BRAXHORN_H4_V3_Unity.zip` • centrum fitness H4 V3 • działka H4 „SIŁA / RUCH”, 90 × 40 m, środek planu X 1030, Z 380, naprzeciw salonu aut przy Z330 | **Do następnej budowy po #133.** Przed montażem potwierdzić miejsce, poziom posadzki i dojście. Wstawić raz oryginał V3 zgodnie z `START.md` i `Spasowanie.md`, zachować wygląd. Podłączyć 119 stanowisk w 27 kategoriach i sklep Nutrition z R1. Sprawdzić `Assets/BraxhornFitnessH4/` w imporcie oraz obecność jednej instancji w scenie, przejścia i kolizje. Holownik H4 przy X400 to osobny obiekt. |

Powyższa kolejka obejmuje rozpoznane braki. Dla następnych przekazań porównać nowe paczki z rejestrem w `unity-tools/mistrzowie/montaz_wlasciciela.py` i miejscem wywołania w kodzie. Zachować dostarczone postacie, animacje twarzy i ciała, audio oraz interakcje. Prywatne pliki modeli i nagrań umieszczać wyłącznie w zaszyfrowanych paczkach projektu. Za potwierdzenie przyjąć odczyt wersji z gałęzi, a test w Unity odnotować oddzielnie.
