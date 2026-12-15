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

### Ana (01) — prezent i scena

Po użyciu **AKCJI przy prezencie** Ana czeka w kucki, wstaje po otwarciu pokrywy i wychodzi przez opuszczoną klapę. Sekwencja `Gift_Reveal` trwa 10,07 s. Następnie Ana tańczy przy loży w pętli `Floor_Dance` trwającej 12,8 s. Pudełko można zamknąć osobną AKCJĄ przy jego boku.

Aby zaprosić Anę na scenę, podejdź przed jej lewy róg i wybierz **SCENA · ZAPROŚ DO TAŃCA NA RURZE**. Zaproszenie działa również po zamknięciu pudełka. Ana kończy bieżący układ, po czym przechodzi na podest. Dojście `Gift_To_Pole` trwa 9,3 s. Jeśli stoisz na trasie lub na podeście, odsuń się, żeby mogła iść dalej. Przez całą sekwencję gra używa jednej postaci z tym samym głosem.

Pełny cykl przy rurze trwa **37,57 s**. Osiem klipów łączy się w ustalonej kolejności.

| Kolejność | Klip |
| --- | --- |
| 1 | `Gift_Pole` |
| 2 | `Gift_Pole_Hook` |
| 3 | `Gift_Pole_Fan` |
| 4 | `Gift_Pole_Slide` |
| 5 | `Gift_Pole_Line` |
| 6 | `Gift_Pole_Scissors` |
| 7 | `Gift_Pole_Double` |
| 8 | `Gift_Pole_Swan` |

Ostatnia poza każdej części odpowiada pierwszej pozie następnej. Po ósmej części wraca pierwsza. Sterownik przenosi nadwyżkę czasu na kolejny klip, dzięki czemu na granicach nie powtarza ostatniej klatki.

### Tancerka w klatce (03)

Wejście `Cage_Enter_Close` trwa 7,6 s i odbywa się raz na początku pokazu. Tancerka wchodzi, odwraca się i zamyka drzwi od środka między 4,50 a 5,90 s. Drzwi i postać korzystają ze wspólnego zegara. Gdy gracz zasłania przejście, obie animacje zatrzymują się razem. Po wejściu AKCJA przy klamce otwiera i zamyka drzwi. Do rozmowy podejdź z boku klatki.

Chód do klatki pochodzi z nagrania `Walking (2)`. Kroki dopasowano do progu o wysokości 15,2 cm. Pierwsze trzy tańce wykorzystują ruch z nagrań dostępnych w projekcie. Jedna seria trwa 50,8 s.

| Układ | Klip | Czas |
| --- | --- | --- |
| A | `Cage_Rhythm` | 8,00 s |
| B | `Cage_Sway` | 9,13 s |
| C | `Cage_Twist` | 8,17 s |
| D | `Cage_Hair_Wave` | 8,20 s |
| E | `Cage_Profile` | 8,80 s |
| F | `Cage_Knee_Rise` | 8,50 s |

Sterownik przeplata serie ABCDEF i CEBFAD. Każdy układ ma wspólną pozę początkową i końcową. Zmiana układu nie otwiera drzwi.

### Właściciel kasyna (04)

Przy podnoszeniu szklanki lewa dłoń pozostaje przy biodrze lub na udzie. Każdy paznokieć jest związany z ostatnim paliczkiem. Testy sprawdzają kąty nadgarstków w obu klipach picia oraz przypisanie paznokci do kości.

Trzy wypowiedzi właściciela mają obniżony ton, lekko chropowatą barwę i wzmocnione spółgłoski. Czasy głosek, otwarcia ust i gestów dopasowano do gotowego nagrania.

Właściciel wita gracza, gdy ten podejdzie do niego od przodu. Przechodzi między barem a środkowym miejscem na lewej sofie. Gra rezerwuje dla niego to siedzenie. Właściciel zatrzymuje się, gdy gracz blokuje przejście. Może usiąść, wstać, napić się whisky i rozmawiać zarówno na stojąco, jak i na siedząco. Podczas picia trzeba poczekać, aż odsunie szklankę od ust.

### Rozmowy i mimika

Każda z trzech postaci ma powitanie i dwie odpowiedzi. Przycisk **AKCJA** pokazuje kolejną kwestię gracza. Odpowiedzi pojawiają się naprzemiennie, z polskim nagraniem i napisem. W danej chwili mówi jedna postać.

Mimika Osiedla steruje mruganiem oraz kształtem żuchwy i warg. Ścieżka ust zawiera dwie wartości na próbkę przy 50 Hz. Właściciel ma dodatkowe gesty głowy zapisane przy 30 Hz. Czas odtwarzania głosu steruje obiema ścieżkami. Tancerki zachowują pozycje głowy zapisane w choreografii, aby ruch przy mówieniu nie naruszał odstępu od dłoni, rury i prętów.

## Zasoby i odtworzenie

Paczki `braxhorn-mistrzowie-wawer-b2-20261215` i `braxhorn-mistrzowie-wawer-b2-show-20261215` zawierają odpowiednio 18 i 33 pliki. Istniejący etap `install_owner_media.py` odtwarza je w katalogu `CasinoT11/PrivateClub` przed importem modeli. Repozytorium przechowuje szyfrowane części CMS, manifesty i metadane Unity. Materiały i autorzy są wymienieni w `TEXTURE_SOURCES.md`.

## Kontrola przed wydaniem

W katalogu `unity-tools/mistrzowie` wykonaj `python -m unittest test_private_club_20261213 test_private_show_20261215`. Testy modeli korzystają z odtworzonych plików. Bez nich testy zawartości są pomijane. W Unity sprawdź powiązania klipów po imporcie, przełączanie kolejności, blokadę drzwi, wejście i wyjście ze strefy, siedzenia, kwestie, głośność oraz zachowanie przy niskiej liczbie klatek. Podglądy 3D powstały z plików GLB poza Unity. Weryfikacja w Unity i na urządzeniu pozostaje do wykonania.
