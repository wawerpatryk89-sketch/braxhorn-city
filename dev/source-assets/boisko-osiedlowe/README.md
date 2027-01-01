# Osiedlowe boisko z szatniami (między apartamentami T04 i T05)

Kompletny moduł na działce 88 × 84 m, zrobiony w Blenderze 5.3.1 dla Unity URP na PC. Nie jest wstawiony do miasta, projekt główny bez zmian.

- `glb/`: 10 modułów GLB z LOD0–LOD2, kolizjami i klipami ruchu. Wszystkie mają ten sam początek układu.
- `glb/tekstury/`: 41 map PBR 4096 × 4096 wspólnych dla wszystkich modułów. **Ten folder musi leżeć obok plików GLB.**
- `Boisko_Osiedlowe.blend`: plik roboczy, sceny `DZIEN` i `NOC`. Czyta mapy z `glb/tekstury`. Kolekcje `REF_…` to tylko podgląd, nie eksportować.
- `Boisko_Rzut_wymiary.pdf`: rzut działki i pawilonu z wymiarami, wejściami i zapleczem.
- `Raport_importu.md`: wymiary po ponownym imporcie, trójkąty i materiały na LOD, osie, nazwy, obrys wycięcia.
- `Materialy_PBR.md`: kanały, skala wzorów, przeliczenie na gładkość, licencja.
- `Test_ruchu_z_importu.mp4`: furtka, brama, trasa z szatni, strzał, odbicie od słupka, odłączana tablica.
- `BoiskoSetup.cs`: skrypt do `Assets/Editor`. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `punkty.json`: punkty, osie i obrys wycięcia gruntu.
- `widoki/`, `zrodla/`: zdjęcia i skrypty budowy.

**Drzewa, trawnik za ogrodzeniem, ulica i postać na zdjęciach są tylko do podglądu. Nie ma ich w plikach GLB.**

GLB, blend i mapy są w Git LFS. Po sklonowaniu pobierz je poleceniem `git lfs pull`.

## Jak wstawić do Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`). Włóż `BoiskoSetup.cs` do `Assets/Editor` **przed** mapami, wtedy od razu dostaną dobre ustawienia importu.
2. Skopiuj cały folder `glb` razem z `tekstury` do projektu.
3. Utwórz pusty obiekt `BOISKO` i wstaw pod niego wszystkie moduły z pozycją (0; 0; 0), obrotem 0 i skalą 1. **Bez mnożnika skali miasta.**
4. Zaznacz `BOISKO` i wybierz Braxhorn > Boisko > 1. LOD, kolizje i wyzwalacze. Bez tego widać naraz wszystkie LOD, bryły kolizji i mokrą warstwę.
5. Wybierz 2. Dzien albo 3. Noc. Mokrą kostkę włącza punkt 4. Deszcz.

Docelowe miejsce w świecie: `BOISKO` na (1234; 0,2071; 746), obrót 0. Ulica jest po stronie +Z, park po stronie −Z. Wstawienie, wycięcie gruntu i podłączenie ulic robi integrator.
