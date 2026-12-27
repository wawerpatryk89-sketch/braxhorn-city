# VYRE M20 R2 · wersja do oceny

Czerwone dwumiejscowe coupé dla BRAXHORN CITY na PC. Właściciel ocenia auta po kolei. G30 R3 i N34 R2 zostały zaakceptowane. M20 R2 czeka na decyzję. Kolejny model z listy to srebrne coupé przełomu lat osiemdziesiątych i dziewięćdziesiątych. Rozpocznij je po akceptacji M20.

[Dach z bliska](VYRE_M20_R2_Dach.jpg) · [Przód i tył](VYRE_M20_R2.jpg) · [Film 19 s](VYRE_M20_R2_Film.mp4) · [27 ujęć PDF](VYRE_M20_R2_Podglad.pdf) · [Instrukcja sterowania](START.txt)

## Korekta dachu do oceny

Poprzednia tylna szyba zawijała się w stronę skrzydła przy obu słupkach. R2 ma nowy profil dachu, słupki, szybę tylną, dopasowane szyby boczne i czołową, uszczelki, podsufitkę oraz połączenie z poszyciem przy komorze silnika. Po obu stronach dachu został zachowany spadek w stronę tylnego panelu. Maksymalne odchylenie środka dolnej krawędzi tylnej szyby od jej narożników wzdłuż osi auta wynosi 7,96 mm.

Pierwsze sześć stron PDF pokazuje kabinę z zewnątrz. Sprawdź profil i przejścia słupków na ujęciach w osi i pod kątem. Skrypt [check_roof.py](check_roof.py) sprawdza geometrię i wybrane kolizje na kopii sceny. Uruchomienie opisano w [TESTY.md](../TESTY.md). Wewnętrzne nazwy części szyb i uszczelek nadal zawierają N34 ze względu na zgodność z hierarchią. W scenach jest geometria M20 R2.


## Kontynuacja dla Claude Code

Pobierz gałąź i folder z [instrukcji głównej](../README.md). Otwórz terminal w katalogu `dev/source-assets/windows/vehicles` i wykonaj poniższe polecenie.

```sh
python restore_vyre.py m20 --blender blender
```

Jeśli Blender nie znajduje się w PATH, podaj jego pełną ścieżkę zamiast ostatniego słowa. Bez opcji `--blender` skrypt scala sceny i weryfikuje sumy SHA-256. Pliki źródłowe są w repozytorium w częściach .001 i .002. Zachowaj je bez zmian. Utwórz kopię po scaleniu do dalszej edycji.

- [02_Sterowanie.blend](02_Sterowanie.json) jest edytowalną sceną bazową. Link prowadzi do opisu jej obiektów, hierarchii i zakresów sterowania w JSON. W Blenderze zaznacz `VYRE  |  STEROWANIE` i otwórz właściwości niestandardowe. Zaakceptowany styl kabiny to płaska deska, mechaniczne zegary i analogowa skala radia.
- [01_Pokaz.blend](01_Pokaz.json) zawiera 14 ujęć, 456 klatek przy 24 kl./s oraz dwie spakowane ścieżki. Spacja uruchamia pokaz. Klatka 37 pokazuje przedni schowek, 100 wydech, 111 silnik, 135 zegary, 227 deskę, 249 radio, 280 głośnik, 339 drzwi, 400 tylny bagażnik.
- [Próbka silnika](R4_start.wav) jest źródłowym efektem rozruchu. W scenie do edycji zastosowano cztery pętle silnika, w pokazie osobny miks. Pięć lokalnych stacji radia to próbki. Głośnik reaguje w filmie na przygotowaną ścieżkę audio.
- `shell_wip.py` odtwarza tylko historyczny etap nadwozia. Obie sceny R2 zawierają nowszą geometrię. Nie uruchamiaj tego skryptu na gotowym M20.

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

![Profil i szyby po korekcie](VYRE_M20_R2_Dach.jpg)

![VYRE M20 R2](VYRE_M20_R2.jpg)
