# Zlecenie: publiczność na trybuny (26.12.2026)

> **ZAKAZ WCHODZENIA NA KOMPUTER (właściciel, 26.12.2026, 15:28).** Na komputerze Shadow pracuje tylko Claude, konto 2. Ty oddajesz pracę wyłącznie przez GitHub. Do Unity wkłada ją i sprawdza konto 2.

Gra: Miasto Mistrzów (Braxhorn City), Unity 6000.7.1f1, URP 17.7, Windows. Gala walk w klatce ma wyglądać jak w telewizji i jak w filmie.

## Jak działają trybuny
| Strefa | Kto siedzi | Skąd |
|---|---|---|
| Przy klatce i pierwsze rzędy | prawdziwi mieszkańcy miasta, ekipa właściciela, zawodnicy ligi | są w grze |
| Środek trybun | **publiczność A**: 24 osoby z tego zlecenia | robisz ty |
| Góra i dalekie sektory | **publiczność B**: te same 24 osoby w najlżejszej wersji | robisz ty |

W Unity każda osoba powtarza się w wielu miejscach z innym kolorem ubrania, wzrostem i ruchem. Ruch (siedzenie, klaskanie, wstawanie, wiwat) robi konto 2 z gotowych animacji właściciela. **Nie rób żadnych animacji.**

## Co zrobić: 24 dorosłe osoby
14 mężczyzn i 10 kobiet, wiek 18–70 lat. Każda inna: twarz, fryzura, budowa, karnacja, ubranie.

- Mężczyźni: 5 młodych kibiców, 3 mocno zbudowanych z siłowni, 2 w koszuli i marynarce (goście VIP), 2 po pięćdziesiątce z brzuchem, 1 starszy pan z siwą brodą, 1 w kurtce i czapce z daszkiem.
- Kobiety: 4 młode kibicki, 2 w eleganckim stroju (VIP), 2 po czterdziestce, 1 starsza pani, 1 wysportowana.
- Ubrania zwykłe i różne: bluzy, koszulki, kurtki, koszule, dżinsy. Cztery osoby w koszulkach z napisem `BRAXHORN` (krój Bebas Neue, wolna licencja).
- Dodatki jako osobne części, które można włączyć i wyłączyć: 2 szaliki, 2 czapki, okulary, papierowy kubek, telefon, 3 kartonowe tabliczki bez napisu.

**Twarze wymyślone.** Żadnych prawdziwych osób, aktorów ani sportowców. Bez prawdziwych marek, herbów, klubów i znaków politycznych. Tylko dorośli.

## Wymagania techniczne
- Szkielet Mixamo, 65 kości, oryginalne nazwy `mixamorig:...`, poza T, przód w stronę +Z, podeszwy na wysokości 0, 1 jednostka = 1 metr, prawdziwy wzrost.
- Siedzą, więc sprawdź zgięcie bioder i kolan o 90°: spodnie i kurtki nie mogą się łamać ani przenikać.
- Trzy wersje na jednym szkielecie, w jednym pliku: `<nazwa>_LOD0` do 12 000 trójkątów, `_LOD1` do 3500, `_LOD2` do 700.
- **Jeden materiał i jeden atlas 2048 na osobę**: kolor, normalna (OpenGL), maska (R metal, G cień AO, A gładkość).
- **Włosy mają wyglądać jak prawdziwe** (właściciel, 26.12.2026, 22:45; zastępuje wcześniejsze „włosy jako bryła”). `_LOD0`: pasma z kart z wycinaną przezroczystością (alpha clip, bez półprzezroczystości), osobny materiał i mapa włosów do 1024, do 4000 trójkątów ponad limit postaci. Widać pojedyncze kosmyki, linię włosów przy czole i naturalny przedziałek. Bez siwych plam, dziur i płatków. `_LOD1` i `_LOD2`: prosta bryła w tym samym kształcie i kolorze.
- Osobna mapa `_kolory`: czerwony kanał = góra ubrania, zielony = dół, niebieski = włosy. Gra dzięki temu sama zmienia kolory i nikt się nie powtarza. Kolor tych miejsc w mapie koloru jasnoszary, z zachowanymi fałdami i szwami.
- Bez światła i cieni wypalonych w kolorze.
- Format: FBX i GLB, nazwy plików `widz_01` … `widz_24`.

## Kolejność i odbiór
1. Najpierw **dwie osoby**: `widz_01` (młody kibic) i `widz_02` (młoda kibicka). Pokaż właścicielowi z 3 metrów, z 15 metrów i na siedząco. Stop, czekasz na zgodę.
2. Po zgodzie reszta, paczkami po 6 osób.
3. Do każdej osoby podaj: liczbę trójkątów w trzech wersjach, rozmiary map, źródła i licencje. Wszystko musi być dozwolone w **sprzedawanej grze**.
4. Zamknij paczkę: `python3 unity-tools/mistrzowie/windows/paczka_pc/zamknij.py <folder> widzowie-01` i wypchnij folder `pc` na gałąź `trybuny-widzowie`. Repozytorium jest publiczne, więc modeli nie wrzucaj luzem.
5. Napisz wprost, czego nie sprawdzono.
