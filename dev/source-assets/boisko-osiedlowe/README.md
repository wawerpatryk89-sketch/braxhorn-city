# Osiedlowe boisko z szatniami (między apartamentami T04 i T05)

**Etap 1, do pierwszego odbioru: bryła z funkcjonalnym rozkładem i sprawdzone wymiary.** To jeszcze nie jest gotowy model do gry. Działka 88 × 84 m, zrobione w Blenderze 5.3.1 dla Unity URP na PC. Nie jest wstawione do miasta, projekt główny bez zmian.

- `glb/`: 9 modułów GLB z kolizjami i klipami ruchu. Wszystkie mają ten sam początek układu.
- `Boisko_Osiedlowe.blend`: plik roboczy, sceny `DZIEN` i `NOC`. Kolekcje `REF_…` to podgląd (manekiny, domy, drzewa), nie eksportować.
- `Boisko_Rzut_wymiary.pdf`: rzut działki i pawilonu z wymiarami, wejściami i zapleczem.
- `Raport_importu.md`: wymiary po ponownym imporcie, osie, nazwy, trójkąty, obrys wycięcia, lista rzeczy na etap 2.
- `Test_ruchu_z_importu.mp4`: furtka, brama, trasa z szatni, strzał, odbicie od słupka, odłączana tablica.
- `BoiskoSetup.cs`: skrypt do `Assets/Editor`. Kompiluje się z bibliotekami Unity 2021.1, nie był uruchamiany w edytorze.
- `punkty.json`: punkty, osie i obrys wycięcia gruntu.

**Szare bloki, drzewa, ulica i kolorowe manekiny na zdjęciach to atrapy tylko do podglądu. Nie ma ich w plikach GLB i nie idą do gry.** Domy T04 i T05 zostają te, które są już w mieście.

- `tekstury/`, `widoki/`, `zrodla/`: mapy źródłowe, rendery, skrypty budowy.

Pliki tego etapu są małe i leżą w zwykłym gicie, bez LFS. Mapy 4K z etapu 2 trafią do LFS, jak w innych modułach.

## Jak obejrzeć w Unity

1. Zainstaluj glTFast (`com.unity.cloud.gltfast`) i wrzuć folder `glb` do projektu testowego.
2. Utwórz pusty obiekt `BOISKO` i wstaw pod niego wszystkie 9 modułów z pozycją (0; 0; 0), obrotem 0 i skalą 1. **Bez mnożnika skali miasta.**
3. Włóż `BoiskoSetup.cs` do `Assets/Editor`, zaznacz `BOISKO` i wybierz Braxhorn > Boisko > 1. Kolizje i wyzwalacze. Bez tego widać bryły kolizji.
4. Wybierz 2. Dzien albo 3. Noc.

Docelowe miejsce w świecie: `BOISKO` na (1234; 0,2071; 746), obrót 0. Ulica jest po stronie +Z, park po stronie −Z. Wstawienie, wycięcie gruntu i podłączenie ulic robi integrator.
