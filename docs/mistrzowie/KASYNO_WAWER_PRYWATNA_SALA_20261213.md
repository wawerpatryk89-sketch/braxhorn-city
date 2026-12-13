# MIASTO MISTRZÓW — prywatna sala KASYNA WAWER

## Zlecenie właściciela, 13.12.2026

Właściciel zlecił budowę w istniejącej grze: wejście z salonu VIP za przesuwanym regałem z alkoholem, panel z ośmiocyfrowym kodem, trzy bordowe sofy ze złotem w U, marmurowy stolik, scena z rurą przed lożą, osobna klatka dla jednej tancerki, alkohol i głośniki. Zapowiedział dostarczenie modeli 3D.

Ostatnia zmiana szyldu zastępuje wcześniejszy tekst. Dokładny napis:

**Braxhorn: heaven on earth**

W modelu są dwie linie: `Braxhorn:` / `heaven on earth`. Wielkość liter i dwukropek są zachowane. To zamknięte bryły ze skosem krawędzi i głębokością 43,6 mm, nie płaska tekstura. Źródło: `HeavenOnEarthSign.bytes`, odtwarzalne skryptem `build_private_club_sign.py` w Blenderze; dołączona licencja fontu DejaVu.

## Zapisane źródła funkcji

- `BraxChampionsKasynoSalonVip`: osobna ruchoma grupa obejmuje szafkę, blat, panel, półki, butelki i collider. Regał jedzie 1,65 m w prawo. Ruchome obiekty nie uczestniczą w statycznym batchingu. Istniejący frontowy kontuar jest odsunięty o 35 cm, aby zostawić przejście za nim; roślina z jego lewego końca przeniesiona do przedniego narożnika VIP.
- `BraxChampionsPrivateAccess`: panel 0–9, czyszczenie, cofanie, maskowanie kodu, zatwierdzanie i anulowanie. Błędny kod nie otwiera drzwi. Zapisany jest SHA-256 uzgodnionego kodu; to mechanika lokalnej gry. Wyjście od środka otwiera się bez kodu. Gracz w obszarze ruchu blokuje start zamykania, a wejście w tor zamykającego regału powoduje ponowne otwarcie.
- `BraxChampionsCasinoPrivateClub`: fizyczny otwór przez wszystkie warstwy ściany, korytarz i schody do B2, podłogi, ściany, sufit, bordowe panele, złote listwy, oświetlenie, szyld. Wycięcia obejmują też północną płytę działki i bazową siatkę terenu w `legacy_foundation.py`.
- `BraxChampionsKasynoPrivateFurniture`: ustalone miejsca na sofy, stolik i głośniki, bar z istniejącymi modelami alkoholu właściciela, okrągła scena z rurą i oddzielna złota klatka z wejściem. Nie powstaje zastępcza postać tancerki.
- `BraxChampionsPrivateSeats`: miejsca siedzące aktywują się tylko w pobliżu właściwej wysokości. Ogólny wybór siedziska w grze sprawdza samo X/Z; bez tej osłony można byłoby przeskoczyć z VIP do B2 przez „usiądź”. Wysokości siedzenia są przeliczane po zastosowaniu K.

## Geometria połączenia

Wymiary poniżej są w nominalnym układzie kasyna; istniejące K = 2,33/1,80 jest zastosowane raz na końcu budowy hali.

| Element | Parametry |
| --- | --- |
| Wejście za regałem | X −31,8…−30,4; szerokość 1,4 m; wysokość 2,4 m |
| B2 | Podłoga Y −8,6; wysokość 3,2 m; obrys X −36…−25, Z 16,7…26,7 |
| Klatka schodowa | X −32…−28,6; Z 29,25…36,93 |
| Schody | 3 biegi po 16 stopni; stopnica 28 cm; podstopnica ok. 18,43 cm; spoczniki 1,4 m |
| Kolizje z B1 | Klatka za północną ścianą garażu; sufit B2 poniżej płyty garażu; powrotny korytarz pod najniższym spocznikiem ma ponad 2,8 m |
| Loża | Trzy sofy w U otwartym na +Z; stolik pośrodku; scena przed otwartą stroną; klatka z boku |

## Modele oczekiwane od właściciela

Nie dołączono zastępczych sześcianów ani interakcji siedzenia w pustym miejscu. Gdy model nie jest dostępny, pozostaje nazwany punkt w hierarchii edytora i ostrzeżenie `T11_PRIVATE_MODEL_PENDING`.

Folder modeli: `Assets/Source/Mistrzowie/CasinoT11/PrivateClub/Models`.

| Nazwa bazowa pliku | Liczba instancji | Ustawienie / wymiar |
| --- | ---: | --- |
| `sofa_burgundy_gold` | 3 | Bordo i złoto, szerokość 2,85 m, front +Z, góra +Y; siedzisko projektowo 46 cm |
| `table_marble_gold` | 1 | Premium marmur i złoto, szerokość 2,25 m, środek U |
| `speaker` | 2 | Głośniki przy scenie, szerokość 45 cm |
| Tancerka i animacja | 1 | Do osobnego osadzenia w klatce po dostarczeniu modelu i klipu |

Obsługiwane pliki mebli: `.prefab`, `.glb`, `.gltf`, `.fbx`. Skala dopasowania jest jednorodna; materiały modelu pozostają jego materiałami. Przed przyjęciem konkretnego modelu trzeba sprawdzić orientację, proporcje, rzeczywistą wysokość poduszek, kolizje i tekstury. Model tancerki nie jest automatycznie podmieniany na inną postać.

## Dowód i ograniczenia

- Kontrola źródeł C# sprawdza składnię i konflikty zakresów. **Nie zastępuje kompilacji Unity.**
- Testy tej zmiany razem z istniejącymi testami VIP, garażu T11, materiałów 2K i obsługi kasyna na telefonie: **32/32 zaliczone**. Zgodność zapisanego skrótu z kodem podanym przez właściciela sprawdzona osobno; sam kod nie jest wypisywany w logu.
- Testy `test_private_club_20261213.py` sprawdzają wymiary trasy, prześwit regału, zgodność otworu w terenie, układ U/sceny, połączenie mechanizmu kodowego oraz zamknięcie, orientację i głębokość rzeczywistej siatki szyldu.
- Lokalny podgląd szyldu jest renderem modelu Blender, **nie zrzutem uruchomionej gry**.
- W tej sesji nie ma edytora Unity. Nie przeprowadzono kompilacji projektu, testu Play Mode, testu fizyki na urządzeniu ani budowy nowego APK.
- Pełny zastany zestaw testów w częściowym checkout miał przed zmianami 1620 testów, 15 niepowodzeń, 161 błędów i 5 pominięć. Część wynika z niepobranych źródeł/assetów; istnieje też niezależna rozbieżność liczby wywołań buildera w CI. Nie deklarujemy zielonego całego projektu.

## Następny etap

Osadzić dostarczone modele, sprawdzić skalę, siedzenie i animację. Ta zmiana dodaje geometrię sceny oraz otwór w terenie, więc kolejne wydanie wymaga regeneracji świata dla nowego SHA. Nie wystarczy sam drugi przebieg APK na starszej zapisanej scenie. Obecne uruchomienia odzyskiwania APK i ich przypięty `SOURCE_SHA` nie zostały zmienione. Nowy workflow / APK uruchamia się wyłącznie na odrębne wyraźne polecenie właściciela zgodnie z AGENTS.md.
