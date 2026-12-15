# MIASTO MISTRZÓW — prywatna sala KASYNA WAWER

## Sala B2, aktualizacja 15.12.2026

Projekt obejmuje wejście z salonu VIP za przesuwanym regałem z alkoholem, panel z ośmiocyfrowym kodem, trzy bordowe sofy ze złotem w U, marmurowy stolik, scenę z rurą przed lożą, osobną klatkę, barek i nagłośnienie.

Na ścianie pozostaje szyld

**Braxhorn: heaven on earth**

Tytuł zajmuje dwie linie. Dedykacja Patryka W. na osobnej tablicy ma nowy skład i wypukłe litery.

## Droga gracza

1. Wejdź do strefy VIP kasyna i użyj AKCJI przy panelu obok baru. Ósma cyfra zatwierdza kod. Błąd pozostawia regał w miejscu. Dotychczasowy kod pozostaje bez zmian.
2. Prawidłowy kod przesuwa regał z półkami, butelkami i kolizją o 1,65 m. Kontuar pozostaje na miejscu. Panel powrotny działa od środka bez ponownego wpisywania kodu.
3. Zejdź schodami do B2. Na wejściu rusza kurtyna i pokaz. Własny barek w B2 i ruchomy regał w VIP korzystają z tych samych modeli butelek co bar na Osiedlu i w klubie PULS.
4. Zostaw wolne przejście przed otwartą klatką. Postać wchodzi, obraca się i zamyka drzwi dłonią. Przeszkoda wstrzymuje jednocześnie postać i zawias. Po wejściu drzwi reagują na AKCJĘ przy klamce. Do tancerki można zagadać z boku.
5. AKCJA przy prezencie otwiera pudełko. Przed wyjściem tancerki gracz musi zejść z drogi klapy. Po wyjściu z sali odczekaj 10 sekund po zakończeniu sekwencji, żeby obejrzeć wejście ponownie.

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

## Ruch i dialog

| Miejsce | Części w pierwszym cyklu | Długość |
| --- | --- | --- |
| Scena | Pole_Dolphin, Pole_Chair_Turn, Pole_Side_Hook | 22,7 s |
| Klatka | Cage_Hair_Wave, Cage_Profile, Cage_Knee_Rise | 25,5 s |
| Wejście do klatki | Cage_Enter_Close, ruch drzwi od 4,50 do 5,90 s | 7,6 s |
| Prezent | Gift_Reveal, następnie Floor_Dance | 8 s i 4 s |

Brunetka z loży zachowuje wygląd oryginalnej postaci 01. Na scenie występuje Nora, nowa postać na bazie siatki i szkieletu 01, z osobno opracowanymi rysami, sylwetką, włosami i materiałem. Zastępuje poprzednią postać 02. W klatce występuje postać 03 z wygładzonymi włosami i skorygowaną powierzchnią twarzy. Wewnętrzny uchwyt ma środek 1,268 m nad podestem. Drzwi i wejście korzystają ze wspólnego czasu.

Obie tancerki wykonują trzy układy w kolejności ABC, BAC, ACB. Każda kończy swoje układy w tej samej pozie, z której zaczyna kolejny. Postać w klatce wchodzi tylko raz na początku pokazu. Ruch korzysta z kroków i obrotów z zasobów właściciela oraz autorskiej choreografii z ustalonymi punktami podparcia stóp i chwytu. Filmy właściciela posłużyły jako odniesienie. Układy przy rurze zawierają obroty i uniesienia nóg bez pełnego odwrócenia głową w dół.

Każda postać ma dwie polskie kwestie z tego samego głosu syntetycznego. Narzędzie mimiki Osiedla generuje osiem faz powiek i warg. Ruch żuchwy i zaokrąglenie ust zmieniają geometrię twarzy. Górne zęby są widoczne w teksturze podczas mowy. Kanały ust mają 50 próbek na sekundę po dwa bajty. Plik gestów głowy zawiera po trzy kąty co 1/30 s. Kąt przed konwersją osi wynosi (wartość − 128) / 12 stopni. Czas obu ścieżek wyznacza odtwarzany dźwięk.

## Zasoby i odtworzenie

Paczki `braxhorn-mistrzowie-wawer-b2-20261215` i `braxhorn-mistrzowie-wawer-b2-show-20261215` zawierają odpowiednio 18 i 24 pliki. Istniejący etap `install_owner_media.py` odtwarza je w katalogu `CasinoT11/PrivateClub` przed importem modeli. Repozytorium przechowuje szyfrowane części CMS, manifesty i metadane Unity. Materiały i autorzy są wymienieni w `TEXTURE_SOURCES.md`.

## Kontrola przed wydaniem

W katalogu `unity-tools/mistrzowie` wykonaj `python -m unittest test_private_club_20261213 test_private_show_20261215`. Testy modeli korzystają z odtworzonych plików. Bez nich testy zawartości są pomijane. W Unity sprawdź powiązania klipów po imporcie, przełączanie kolejności, blokadę drzwi, wejście i wyjście ze strefy, siedzenia, kwestie, głośność oraz zachowanie przy niskiej liczbie klatek. Podglądy 3D powstały z plików GLB poza Unity. Weryfikacja w Unity i na urządzeniu pozostaje do wykonania.
