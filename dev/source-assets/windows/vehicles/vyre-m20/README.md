# VYRE M20 R3 · wersja do oceny

Czerwone dwumiejscowe coupé dla BRAXHORN CITY na PC. Właściciel ocenia auta po kolei. G30 R3 i N34 R2 zostały zaakceptowane. M20 R3 czeka na decyzję. Kolejny model z listy to srebrne coupé przełomu lat osiemdziesiątych i dziewięćdziesiątych. Rozpocznij je po akceptacji M20.

[Podział w 6 s](VYRE_M20_R3_Podzial.mp4) · [Siatka](VYRE_M20_R3_Siatka.jpg) · [Dach z bliska](VYRE_M20_R3_Dach.jpg) · [Przód i tył](VYRE_M20_R3.jpg) · [Film 19 s](VYRE_M20_R3_Film.mp4) · [31 ujęć PDF](VYRE_M20_R3_Podglad.pdf) · [Instrukcja sterowania](START.txt)

## Dach i szyby

Najwyższy punkt dachu obniżono o 10,67 mm względem R2. Zmieniono przejście nad przednią szybą i dopasowano uszczelki oraz podsufitkę. Skrócono i przesunięto uchwyt lusterka wewnętrznego. Lustro pozostało na tej samej wysokości.

| Część | Obiekt | Oznaczenie na filmie technicznym |
| --- | --- | --- |
| Poszycie środkowe | `Body_Roof` | Czerwone |
| Ramy boczne ze słupkami | `M20_Rail_L`, `M20_Rail_R` | Niebieskie |
| Przednia i tylna poprzeczka | `M20_Header_F`, `M20_Header_R` | Złote |
| Dolne obramowania szyb | `M20_Base_F`, `M20_Base_R` | Jasnoszare |

Pięć części dachu i dwie dolne listwy są osobnymi obiektami w kolekcji 15 w obu scenach samochodu. W pojeździe dach jest zamocowany na stałe. Przy dalszej edycji zachowaj osobne siatki i ich położenie. Pierwsze cztery strony PDF pokazują podział i siatkę, strony 5–10 pokazują połączenia na aucie.

Plik [03_Dach.blend](03_Dach.blend) jest kompletną sceną pomocniczą, dostępną bez scalania. Klatki 1 i 144 pokazują montaż, 72 pokazuje rozsunięte części. Kolory kontrolne i animacja rozsunięcia występują tylko w tej scenie. Nie eksportuj jej jako elementu samochodu. Skrypt [check_split.py](check_split.py) porównuje części w trzech scenach. [check_roof.py](check_roof.py) sprawdza geometrię w samochodzie. Polecenia znajdują się w [TESTY.md](../TESTY.md).

## Kontynuacja dla Claude Code

Pobierz gałąź i folder z [instrukcji głównej](../README.md). Otwórz terminal w katalogu `dev/source-assets/windows/vehicles` i wykonaj poniższe polecenie.

```sh
python restore_vyre.py m20 --blender blender
```

Jeśli Blender nie znajduje się w PATH, podaj jego pełną ścieżkę zamiast ostatniego słowa. Bez opcji `--blender` skrypt scala sceny i weryfikuje sumy SHA-256. Sceny 01 i 02 są w repozytorium w częściach .001 i .002. Zachowaj je bez zmian. Utwórz kopię po scaleniu do dalszej edycji.

- [02_Sterowanie.blend](02_Sterowanie.json) jest edytowalną sceną bazową. Link prowadzi do opisu jej obiektów, hierarchii i zakresów sterowania w JSON. W Blenderze zaznacz `VYRE  |  STEROWANIE` i otwórz właściwości niestandardowe. Styl kabiny to płaska deska, mechaniczne zegary i analogowa skala radia.
- [01_Pokaz.blend](01_Pokaz.json) zawiera 14 ujęć, 456 klatek przy 24 kl./s oraz dwie spakowane ścieżki. Spacja uruchamia pokaz. Klatka 37 pokazuje przedni schowek, 100 wydech, 111 silnik, 135 zegary, 227 deskę, 249 radio, 280 głośnik, 339 drzwi, 400 tylny bagażnik.
- [Próbka silnika](R4_start.wav) jest źródłowym efektem rozruchu. W scenie do edycji zastosowano cztery pętle silnika, w pokazie osobny miks. Pięć lokalnych stacji radia to próbki. Głośnik reaguje w filmie na przygotowaną ścieżkę audio.
- `shell_wip.py` odtwarza tylko historyczny etap nadwozia. Obie sceny auta R3 zawierają nowszą geometrię. Nie uruchamiaj tego skryptu na gotowym M20.

[Testy i instrukcja ponownego sprawdzenia](../TESTY.md) · [Skrypt Blendera](check_m20.py)

## Elementy do podłączenia w grze

| Parametr | Obiekt w Blenderze | Funkcja |
| --- | --- | --- |
| Maska | Pivot_Hood | Przedni schowek z kołem zapasowym |
| Pokrywa | M20_EngineCover | Komora R4 między kabiną a bagażnikiem |
| Klapa | Pivot_Hatch | Tylny bagażnik ze skrzydłem |
| Lampy, Swiatla | M20_Pop_L, M20_Pop_R | Otwarcie ręczne lub automatyczne przy światłach mijania i drogowych |
| Zaplon, Gaz, Paliwo | Engine_R4, Needle_RPM | Animacja pracy napędu i jej powiązanie ze wskazówką |
| Para | Vapour_* | Kondensacja przy czterech końcówkach wydechu |
| Drzwi_L, Drzwi_R | Pivot_Door_L, Pivot_Door_R | Ruch drzwi z bocznymi wlotami |
| Wycieraczki | Wiper_Driver, Wiper_Passenger | Trzy tryby pracy |
| Radio, Glosnosc, Pasmo, Strojenie | SpeakerCone_L, SpeakerCone_R oraz kanały Radio1–5 | Lokalne audio i ruch membran |

Jednostki, osie, kolejność części i sumy kontrolne znajdują się w [manifeście](../vyre.json) w sekcji `work_in_progress.m20`. Identyfikatory `Glass_RearN34`, `N34_Seals` i `N34_Headliner` pochodzą z bazy N34. Ich geometria jest dostosowana do M20. Używaj bieżących siatek i zachowaj punkty obrotu oraz przesunięcie podnoszonych lamp.

Blender 4.3.2 na Linuksie służył do weryfikacji. Film wykorzystuje szybki podgląd geometrii studyjnej z własnym cieniowaniem. Do wykonania w Unity 6 pozostają eksport na kopii, LOD, fizyka jazdy, kolizje, kod interakcji, dźwięk przestrzenny i testy na Windows. Zachowaj wygląd oraz układ wnętrza. Nie dołączaj M20 do wydania przed zatwierdzeniem.

![Siatka R3](VYRE_M20_R3_Siatka.jpg)

![Profil i szyby po korekcie](VYRE_M20_R3_Dach.jpg)

![VYRE M20 R3](VYRE_M20_R3.jpg)
