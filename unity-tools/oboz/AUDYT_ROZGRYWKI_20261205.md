# Obóz treningowy • audyt rozgrywki, 5 grudnia 2026

Punktem odniesienia był commit ba62fcf87bd82189904b4a63563677ade3e6a52f i przebieg Obozu #69. Log pokazał obecność modelu bieżni oraz błąd pomiaru monitora. Samo sprawdzenie obecności modelu i liczby stanowisk przepuściło tę usterkę.

| Stanowisko | Akcja gracza i wynik | Zakres sprawdzony |
|---|---|---|
| Tarcze | Brax porusza się joystickiem i wybiera cios. Nyxa ustawia tarczę. Zaliczenie zależy od kontaktu. Kamera startuje pod kątem 62° i pozwala się obracać. | Zmieniono kamerę, miejsce treningu, geometrię placu i środki pięciu mat. Jedna aktywna para. |
| Ring, klatka, turniej | Poruszanie w płaszczyźnie walki, krok w głąb, ciosy, garda, blok, unik, rundy i wynik. | Wyłączono starszy kontroler interakcji. Zmieniono tempo obu postaci, dojście do ciosu, końcówkę animacji, kolejkę następnego ciosu i detekcję kontaktu między kośćmi. Usunięto z wyboru nieobsługiwany tryb chwytów. |
| Drążek | Skok na przycisk, chwyt obiema rękami, podciągnięcie do brody i powrót do pełnego zwisu. | Sprawdzono warunki zaliczenia w kodzie i poprawiono pracę kamery przy przeszkodach. |
| Skakanka | Każdy obrót wymaga skoku i przejścia linki pod dwiema stopami. Zaczepienie przerywa serię, trafiony skok podnosi tempo. | Sprawdzono logikę kontaktu i przyspieszania oraz rozdzielono sterowanie kamerą ćwiczenia i chodzenia. |
| Lina wspinaczkowa | Naprzemienne użycie lewej i prawej ręki, upadek przy błędzie i zejście po osiągnięciu szczytu. | Przegląd istniejącej mechaniki i powrotu kamery. |
| Trzy gruszki do uników i dwie do refleksu | Akcja przy konkretnej gruszce, uderzenie i odpowiedź na jej ruch. | Przegląd przypisania fizycznych colliderów. Kontakt wymaga próby na postaciach w grze. |
| Worki bokserskie | Zaliczenia uderzeń i kopnięć, postęp zadania trenera. | Przegląd dotychczasowych zdarzeń i statystyk. |
| Bieżnia | Interwały, joystick reguluje tempo, ekran wyświetla prędkość, czas i dystans. Osobny przycisk przybliża monitor. | Na oryginalnym FBX zidentyfikowano nachylony panel. Poprawiono wybór powierzchni oraz dodano kontrolę zapisanej sceny. |
| Skrzynie do skoków | Dwa obiegi po trzech wysokościach i powrót na ziemię, z limitem czasu. | Cel wymaga właściwej pozycji i lądowania. |
| Drabinka i płotki | Dwa obiegi na czas przez dziesięć kolejnych punktów, joystick i skok. | Punkty przypisano do toru. Przejście punktu drabinki mierzy pozycję w poziomie. |
| Rozgrzewka, poręcze, stopnie | Rozciągnięcie i rozluźnienie, opuszczenie i wypchnięcie lub wejście i zejście. | Odrębne serie, czas każdej fazy, wynik i koszt energii. |
| Opony, pchanie sań, liny treningowe, bale i worki, przeciąganie liny | Dwie fazy ćwiczenia, różne czasy i liczba powtórzeń. | Sterowanie i wynik. Brakuje oryginalnych sań i rozwiniętej liny. W tych seriach ciężary nie podążają fizycznie za postacią. |
| Rower, wyciskanie, ławka do brzuszków, hantle, kettlebell | Akcja przy sprzęcie, seria odpowiednia dla ćwiczenia, ocena rytmu. | Interakcja przypisana do zmierzonych modeli. Osobne animacje ciała dla każdego z tych sprzętów wymagają dalszej pracy. |

Plac ma 25 × 15 m w projekcie obozu. Każda mata ma 6 × 6 m, z platformą 6,2 × 6,2 m. Minimalny odstęp między platformami wynosi 1,2 m. Od północy i południa są wejścia po 3,2 m. Każda mata zapisuje dwa punkty dla zawodników. Film przedstawia trójkąty z generatora placu.

Odbiór w ruchu pozostaje otwarty. Do potwierdzenia w Unity są przede wszystkim kontakt każdej ręki i nogi przy obu orientacjach walki, pudło spoza zasięgu, reakcja na gardę, wyjście spod lin, zachowanie płynności na telefonie, monitor na właściwej stronie bieżni oraz pełna sylwetka podczas ćwiczeń. W tej rewizji nie budowano APK.
