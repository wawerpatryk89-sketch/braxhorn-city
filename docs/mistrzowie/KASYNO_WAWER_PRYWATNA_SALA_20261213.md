# MIASTO MISTRZÓW — prywatna sala KASYNA WAWER

## Sala B2, aktualizacja 15.12.2026

Projekt obejmuje wejście z salonu VIP za przesuwanym regałem z alkoholem, panel z ośmiocyfrowym kodem, trzy bordowe sofy ze złotem w U, marmurowy stolik, scenę z rurą przed lożą, osobną klatkę, barek i nagłośnienie.

Ze ścian zdjęto osiem fotografii z ramami. Na scenie za kurtyną jest jeden oryginalny plakat BRAXHORN GO GO w formacie 16∶9 wraz z oprawą. Dedykacja z podświetleniem pozostała na miejscu. Za sceną pozostaje 1,43 m przejścia od schodów w nominalnym układzie kasyna.

Na ścianie pozostaje szyld

**Braxhorn: heaven on earth**

Tytuł zajmuje dwie linie. Dedykacja Patryka W. na osobnej tablicy ma nowy skład i wypukłe litery.

## Droga gracza

1. Wejdź do strefy VIP kasyna i użyj AKCJI przy panelu obok baru. Ósma cyfra zatwierdza kod. Błąd pozostawia regał w miejscu. Dotychczasowy kod pozostaje bez zmian.
2. Prawidłowy kod przesuwa regał z półkami, butelkami i kolizją o 1,65 m. Kontuar pozostaje na miejscu. Panel powrotny działa od środka bez ponownego wpisywania kodu.
3. Zejdź schodami do B2. Na wejściu rusza kurtyna i pokaz. Oba regały pobierają butelki z modelu półek dyskoteki na Osiedlu.
4. Zostaw wolne przejście przed otwartą klatką. Postać wchodzi, obraca się i zamyka drzwi dłonią. Przeszkoda wstrzymuje jednocześnie postać i zawias. Po wejściu drzwi reagują na AKCJĘ przy klamce. Do tancerki można zagadać z boku.
5. AKCJA przy prezencie otwiera pudełko. Przed wyjściem tancerki gracz musi zejść z drogi klapy. Po wyjściu z sali odczekaj 10 sekund po zakończeniu sekwencji, żeby obejrzeć wejście ponownie.

## Geometria połączenia

Drewniane elementy progów kończą się pod płytami marmuru. Przy wejściu VIP płyta ma 10 cm grubości, a w przejściu B2 ma 14 cm. Górna krawędź każdej z 48 podstopnic dochodzi do spodu płyty wyżej. Wysokości podłóg, przebieg ramp i wymiary przejść pozostają takie same. W Unity obejrzyj oba progi przy ruchu kamery w obu kierunkach.

Pod południowym spocznikiem biegnie teraz pełna ścianka z kolizją po prawej stronie w kierunku B2. Ma 1,40 m długości, 20 cm grubości i 2,809 m wysokości. Łączy południową ścianę z przegrodą między biegami. Przejście zachowuje 1,40 m szerokości. Przy odbiorze w Unity sprawdź zejście i powrót w obu kierunkach.

Wymiary poniżej są w nominalnym układzie kasyna; istniejące K = 2,33/1,80 jest zastosowane raz na końcu budowy hali.

| Element | Parametry |
| --- | --- |
| Wejście za regałem | X −31,8…−30,4; szerokość 1,4 m; wysokość 2,4 m |
| B2 | Podłoga Y −8,6; wysokość 3,2 m; obrys X −36…−25, Z 16,7…26,7 |
| Klatka schodowa | X −32…−28,6; Z 29,25…36,93 |
| Schody | 3 biegi po 16 stopni; stopnica 28 cm; podstopnica ok. 18,43 cm; spoczniki 1,4 m |
| Kolizje z B1 | Klatka za północną ścianą garażu; sufit B2 poniżej płyty garażu; powrotny korytarz pod najniższym spocznikiem ma ponad 2,8 m |
| Loża | Trzy sofy w U otwartym na +Z; stolik pośrodku; scena przed otwartą stroną; klatka z boku |

## Muzyka po otwarciu przejścia

Dwa nagrania z 15 grudnia tworzą jedną pętlę o długości 282,87 s. Dołączenie drugiego utworu przypada w okolicy 113,522 s. Oba połączenia mają płynne przejścia. Zachowano śpiew. Sygnały panelu i kwestie postaci są odrębne od muzyki.

Generator tworzy trzy powiązania z plikami Ogg Vorbis w katalogu Audio. Wszystkie trzy kanały obejmują oba utwory. 01 to lewa kolumna, 02 to prawa, a Sub to bas o częstotliwości podziału 105 Hz. Każdy plik ma 12 474 567 próbek mono przy 44 100 Hz. Pętla korzysta ze wspólnego startu PlayScheduled. Zmiana wyłącznie jednego pliku rozstroi zestaw. Przy wymianie muzyki zaktualizuj komplet kanałów, mapę rytmu, manifest i paczkę.

Zamknięcie regału z zewnątrz wygasza dźwięk. Po wewnętrznej stronie muzyka pozostaje aktywna. Na schodach rosną głośność i pasmo. W sali każda kolumna reaguje na położenie słuchacza. Bas steruje ruchem membran, a podczas rozmowy głośność muzyki spada do 41 procent.

## Butelki na półkach

Model źródłowy to `bar_polki_butelki_windupbird.glb` z pakietu `osiedle_wnetrza`. Tej pozycji używa dyskoteka na Osiedlu do wyposażenia regałów. Skrypt `restore_private.py` przywraca model i mapy. Funkcja `ButelkiOsiedla` pobiera elementy typu Object i Box oraz przenosi całe butelki z materiałami do zabudowy VIP i B2. Przesunięcie regału nie zmienia położenia butelek względem półek. Przy braku modelu lub błędnym imporcie sprawdź komunikaty `T11_WINDUPBIRD`. Poprzedni zestaw do nalewania nie jest używany jako zamiennik.

## Ruch i dialog

Czasy w tabelach podano dla materiału źródłowego. Odtwarzanie dziesięciu figur przy rurze, siedmiu tańców w klatce i tańca przy prezencie wykorzystuje 522 uderzenia na pętlę. Zegar audio wyznacza początek, akcenty ruchu i koniec figury. Klatka, dojścia oraz zmiana tancerek zachowują kontrolę zajętości przejścia. Ruch ust jest powiązany z nagraniem kwestii.

### Ana (01) — prezent i scena

Po użyciu **AKCJI przy prezencie** Ana czeka w kucki, wstaje po otwarciu pokrywy i wychodzi przez opuszczoną klapę. Sekwencja `Gift_Reveal` trwa 10,07 s. Następnie Ana tańczy przy loży w pętli `Floor_Dance` o długości źródłowej 12,8 s. Pudełko można zamknąć osobną AKCJĄ przy jego boku.

Aby zaprosić Anę na scenę, podejdź przed jej lewy róg i wybierz **SCENA · ZAPROŚ DO TAŃCA NA RURZE**. Zaproszenie działa również po zamknięciu pudełka. Ana kończy bieżący układ, po czym przechodzi na podest. Dojście `Gift_To_Pole` trwa 9,3 s. Jeśli stoisz na trasie lub na podeście, odsuń się, żeby mogła iść dalej. Przez całą sekwencję gra używa jednej postaci z tym samym głosem.

Pełny cykl przy rurze przed dopasowaniem do rytmu trwa **56,5 s**. Po dziesiątej figurze Ana przechodzi od razu do pierwszej. Ponowne zaproszenie na scenę nie jest potrzebne.

| Początek | Klip | Figura |
| --- | --- | --- |
| 0,00 s | `Gift_Pole` | Obrót z ugięciem nóg |
| 6,67 s | `Gift_Pole_Hook` | Wysoki hak kolanem |
| 11,33 s | `Gift_Pole_Fan` | Wachlarz nogą |
| 15,47 s | `Gift_Pole_Slide` | Zejście i fala tułowia |
| 21,13 s | `Gift_Pole_HipCircle` | Chwyt oburącz, zejście, dwa krążenia bioder i powrót |
| 29,43 s | `Gift_Pole_Alternating` | Rura między nogami, dwa uniesienia każdej nogi na zmianę |
| 38,67 s | `Gift_Pole_Straddle` | Obrót z wyprostowanymi nogami po obu stronach rury |
| 43,30 s | `Gift_Pole_Scissors` | Nożyce w obrocie |
| 46,93 s | `Gift_Pole_Double` | Podwójny obrót ze zmianą kolana |
| 51,13 s | `Gift_Pole_Swan` | Obrót wstecz z wyprostem |

Ostatnia poza każdej części odpowiada pierwszej pozie następnej. Każda tancerka ma osobny zegar. Sterownik przenosi nadwyżkę czasu na kolejny klip i wyznacza pozę raz na klatkę. U Any zmieniono wpływ kości ud i miednicy na pas stroju. Geometria spoczynkowa, tekstury i UV pozostały takie same.

### Brunetka z plaży (02)

Po otwarciu kurtyny zaczyna dziesięć figur o łącznej długości źródłowej 56,5 s. Ruch przeliczono na 65 kości modelu chodzi_czarne_bikini.glb. Zachowano jego wygląd, tekstury 2048 × 2048 i buty. Przy prawym rogu sceny AKCJA uruchamia powitanie lub pytanie o następny obrót. Usta i powieki używają atlasu tej postaci i kształtów BraxJaw i BraxRound.

Po zaproszeniu Any przy lewym rogu brunetka kończy kwestię i figurę. Ruchome części kurtyny wysuwają się po bokach przed scenę i schodzą do środka. Po zasłonięciu podestu brunetka znika za materiałem. Ana kończy taniec na parkiecie i wchodzi na odsłoniętą scenę. Ponowne wejście po resecie przywraca pierwszy występ. Kolejność i działanie kurtyny wymagają weryfikacji w Unity.

### Tancerka w klatce (03)

Wejście `Cage_Enter_Close` trwa 9,8 s i odbywa się raz na początku pokazu. Tancerka wchodzi, odwraca się i zamyka drzwi od środka między 4,50 a 5,90 s. Drzwi i postać korzystają ze wspólnego zegara. Gdy gracz zasłania przejście, obie animacje zatrzymują się razem. Po wejściu AKCJA przy klamce otwiera i zamyka drzwi. Do rozmowy podejdź z boku klatki.

Średnica podstawy wynosi 1,61 m. Przy ustawianiu klatki w sali pręty boczne i pręty w drzwiach otrzymują średnicę 12 mm, a pionowe boki ramy 30 mm. Oś drzwi, uchwyty i osie prętów pozostają na swoich miejscach.

Chód do klatki pochodzi z nagrania `Walking (2)`. Kroki dopasowano do progu o wysokości 15,2 cm. Po zamknięciu drzwi tancerka unosi dłonie nad głowę i wykonuje trzy powolne zejścia z krążeniem bioder. Za każdym razem wraca do góry. Pierwsza seria tańca trwa **68,33 s**.

| Układ | Klip | Czas |
| --- | --- | --- |
| A | `Cage_TripleDip` | 17,53 s |
| B | `Cage_Rhythm` | 8,00 s |
| C | `Cage_Sway` | 9,13 s |
| D | `Cage_Twist` | 8,17 s |
| E | `Cage_Hair_Wave` | 8,20 s |
| F | `Cage_Profile` | 8,80 s |
| G | `Cage_Knee_Rise` | 8,50 s |

Sterownik przeplata serie ABCDEFG i BDAFCGE. Każdy układ ma wspólną pozę początkową i końcową. Zmiana układu nie otwiera drzwi.

### Właściciel kasyna (04)

Przy podnoszeniu szklanki lewa dłoń pozostaje przy biodrze lub na udzie. Każdy paznokieć jest związany z ostatnim paliczkiem. Testy sprawdzają kąty nadgarstków w obu klipach picia oraz przypisanie paznokci do kości.

Trzy wypowiedzi właściciela mają obniżony ton, lekko chropowatą barwę i wzmocnione spółgłoski. Czasy głosek, otwarcia ust i gestów dopasowano do gotowego nagrania.

Właściciel wita gracza, gdy ten podejdzie do niego od przodu. Przechodzi między barem a środkowym miejscem na lewej sofie. Gra rezerwuje dla niego to siedzenie. Właściciel zatrzymuje się, gdy gracz blokuje przejście. Może usiąść, wstać, napić się whisky i rozmawiać zarówno na stojąco, jak i na siedząco. Podczas picia trzeba poczekać, aż odsunie szklankę od ust.

### Rozmowy i mimika

Ana, tancerka w klatce i właściciel mają po trzy kwestie. Brunetka w czarnym bikini ma dwie. Przycisk **AKCJA** pokazuje kolejną kwestię gracza. Odpowiedzi pojawiają się naprzemiennie, z polskim nagraniem i napisem. W danej chwili mówi jedna postać.

Mimika Osiedla steruje mruganiem oraz kształtem żuchwy i warg. Ścieżka ust zawiera dwie wartości na próbkę przy 50 Hz. Właściciel ma dodatkowe gesty głowy zapisane przy 30 Hz. Czas odtwarzania głosu steruje obiema ścieżkami. Tancerki zachowują pozycje głowy zapisane w choreografii, aby ruch przy mówieniu nie naruszał odstępu od dłoni, rury i prętów.

## Zasoby i odtworzenie

Paczki `braxhorn-mistrzowie-wawer-b2-20261215` i `braxhorn-mistrzowie-wawer-b2-show-20261215` zawierają odpowiednio 11 i 41 plików. Istniejący etap `install_owner_media.py` odtwarza je w katalogu `CasinoT11/PrivateClub` przed importem modeli. Repozytorium przechowuje szyfrowane części CMS, manifesty i metadane Unity. Materiały i autorzy są wymienieni w `TEXTURE_SOURCES.md`.

## Korekty animacji z 15 grudnia

Ana zachowuje wszystkie dziesięć figur i ich źródłowe próbki. Zmieniono ustawienie stóp w powietrzu, prowadzenie kolan i przypisanie wierzchołków przy kolanach oraz kostkach. Podczas siódmej i dziesiątej figury lewa szpilka omija tło i kurtynę. W klatce skorygowano kolana, obrót obu nadgarstków oraz tor prawego ramienia przy opuszczaniu dłoni w trzecim tańcu. Obie postacie zachowują szkielety, kształt spoczynkowy, stroje, tekstury i mimikę.

Panel fizyczny ma 12 klawiszy i podświetlony pasek. Wprowadzane cyfry są maskowane w interfejsie po użyciu AKCJI. Kod może wpisać gracz sterujący postacią. Skrypt nie sprawdza tożsamości postaci. Barmana nie wyposażono w autonomiczną obsługę panelu.

## Kontrola przed wydaniem

W katalogu `unity-tools/mistrzowie` wykonaj `python -m unittest test_private_club_20261213 test_private_show_20261215`. Testy modeli korzystają z odtworzonych plików. Bez nich testy zawartości są pomijane. W Unity sprawdź powiązania klipów po imporcie, przełączanie kolejności, blokadę drzwi, wejście i wyjście ze strefy, siedzenia, kwestie, głośność oraz zachowanie przy niskiej liczbie klatek. Podglądy 3D powstały z plików GLB poza Unity. Weryfikacja w Unity i na urządzeniu pozostaje do wykonania.
