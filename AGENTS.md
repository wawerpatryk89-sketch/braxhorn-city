# Miasto Mistrzów — zasady dla każdego, kto tu pracuje

> **GŁÓWNA WSKAZÓWKA WŁAŚCICIELA (25.12.2026, 23:46): tworzymy grę na Windows bardziej realistyczną niż GTA 6.**
> Ani jednego kwadratowego, kanciastego albo płaskiego kształtu: drzew, kół, ludzi, mebli, budynków. Wszystko ma wyglądać jak prawdziwe, z bliska i w ruchu. Dotyczy każdego wykonawcy i każdej rzeczy. Co tego nie spełnia, wraca do poprawy.

> **ANIMACJE NIGDY NA OKO (właściciel, 29.12.2026, 01:03): „Nie masz nic robić na oko. Od teraz nic. Chodzi o animację, to nie robimy nigdy żadnej na oko.”**
> Każdy ruch liczyć na prawdziwym modelu i szkielecie: gdzie w każdej chwili są stopy, dłonie, pysk i głowa, czego dotykają, czy nic w nic nie wchodzi. Dopiero policzone wgrywać, potem obejrzeć w grze.

> **ZAKAZ (właściciel, 26.12.2026, 16:12) — czytać przed zrobieniem czegokolwiek z postaciami.**
> 1. **Jeden czat robi jedną postać naraz.** Nigdy dwie. Następną bierze dopiero, gdy właściciel zaakceptuje poprzednią.
> 2. **Zawodników ligi nie ruszać w ogóle:** Brax, Nyxa, Krov, Vexa, Danny, Nina, Bokser, Pitbull, Goryl, Bulldog. **Brax nie jest do zmiany.** Nie poprawiać, nie przerabiać, nie robić od nowa, nie dorabiać strojów, nie robić „lepszych wersji”.
> 3. **Robimy tylko znajomych właściciela z listy ekipy:** Patryk, Monika, Mateusz, Kamil, Gitara, Aneta, Artur (zlecony przez właściciela) oraz zaczęty Kiler (Michał jest gotowy). **Znajomi mają być 1 do 1 jak na zdjęciach.** Nikogo spoza listy.
> 4. Reszta ludzi w mieście to zwykli przechodnie. Teraz ich nie ruszać, to na później. Gdy przyjdzie ich kolej: nie muszą być do nikogo podobni, mają być logiczni i wyglądać jak najlepiej (właściciel, 16:13). Zadymiarzy (N1–N12) i widzów na trybuny robi wyłącznie ten wykonawca, któremu właściciel to zlecił.
> 5. Kto zaczął Braxa, Danny’ego albo innego zawodnika, przerywa i niczego nie oddaje do gry. Czat, który robił trzy postacie naraz, zostaje **tylko przy Arturze** i poprawia go do końca: obecna wersja jest odrzucona przez właściciela (16:13), ma być 1 do 1.

> **ZAKAZ WCHODZENIA NA KOMPUTER (właściciel, 26.12.2026, 15:28).** Na komputerze Shadow (`C:\Users\Shadow\BRAXHORN`, Unity, Unity Hub, sterowanie ekranem, folder na komputerze) pracuje **tylko Claude, konto 2**.
> Wszyscy inni: nie łączyć się z tym komputerem, nie prosić właściciela o zgodę na ekran ani na folder, niczego tam nie otwierać i nie zamykać. Swoją pracę oddajecie wyłącznie przez GitHub (gałąź i zamknięta paczka, `paczka_pc/zamknij.py`). Do Unity wkłada ją i sprawdza konto 2.
> Kto ma ten komputer podłączony w swoim czacie, po prostu z niego nie korzysta.
> **Zastępstwo (właściciel, 15:29):** gdy Claude nie może dalej pracować, komputer przejmuje **jeden** czat GPT, dopiero gdy właściciel mu to powie. Zaczyna od `PRZEKAZANIE.md` i `DZIENNIK_PRAC.md`. Nigdy dwóch naraz.

Pracują na zmianę: Claude (konto 1), Claude (konto 2) i ChatGPT Work. Zasady są te same dla wszystkich.

## Zanim zaczniesz
Przeczytaj po kolei:
1. ten plik,
   **i od razu [OGLOSZENIA.md](unity-tools/mistrzowie/windows/OGLOSZENIA.md) — tablica: co ma zrobić Twój czat. Właściciel nie przekazuje poleceń między czatami,**
2. [PRZEKAZANIE.md](unity-tools/mistrzowie/windows/PRZEKAZANIE.md) — gdzie jesteśmy i co robić dalej,
3. [DZIENNIK_PRAC.md](unity-tools/mistrzowie/windows/DZIENNIK_PRAC.md) — kto co zrobił,
4. [NASTEPNA_AKTUALIZACJA.md](unity-tools/mistrzowie/windows/NASTEPNA_AKTUALIZACJA.md) — pełna lista życzeń właściciela.

Gałąź: `claude/mm-windows-20261222`.

## Zasady właściciela (25.12.2026)
1. **Tylko wersja Windows.** Android jest całkowicie wstrzymany. Gałęzi Androida i wykonawcy nie ruszać.
2. **Pracujemy w Unity, nie w kodzie.** Animacje, postacie, światła, kolory, tekstury, budynki, wnętrza i ekrany ustawiamy w edytorze Unity (teraz 6000.0.85f2; najpierw próba przejścia na 6.7 LTS na kopii, opis w PRZEKAZANIE.md) na komputerze właściciela. Kod tylko do drobiazgów, które same się dzieją (burza, deszcz, wiatr, fale, przyciski).
3. **Najlepsza możliwa grafika**, tak jak Unity 6 zaleca dla Windows. Najpierw aktualna dokumentacja, nic na oko. Postacie jak najbardziej realistyczne: skóra, włosy, oczy, ubrania, proporcje, ruch, mimika, oglądane z bliska. To komputer, nie telefon: żadnych uproszczonych modeli przy graczu. Właściciel niczego słabego nie przepuści; rzecz jest skończona dopiero, gdy sam ją zobaczy i powie, że jest dobra.
4. **Żadnych buildów gry po drodze.** Pracujemy i sprawdzamy tylko w Unity (Play). Będzie jeden build, ostatni, gdy gra jest skończona i właściciel powie, że puszczamy.
5. **Jedna rzecz naraz.** Obejrzeć ją w ruchu w Unity i dopiero wtedy mówić, że działa. Czego nie sprawdzono, to nazwać niesprawdzonym.
6. **Po każdej rzeczy powiedzieć właścicielowi, gdzie wejść w Unity i co kliknąć**, żeby sam zobaczył.
7. Animacje i postacie bierzemy jego gotowe. Nie podmieniać i nie udawać ich kodem.
8. Pisać do niego po polsku, krótko. Na komputerze z grą ma tylko mysz, bez klawiatury.

## Zapisywanie postępów — obowiązkowe
- **Naraz pracuje tylko jeden.** Na początku zmiany: `git pull`, potem wpis „ZACZYNAM” w dzienniku. Jeśli ostatni wpis to czyjeś „ZACZYNAM” bez „KOŃCZĘ”, zapytać właściciela, czy tamten skończył.
- **Po każdej skończonej rzeczy** wpis w dzienniku i wypchnięcie na GitHuba, nie dopiero na koniec.
- **Koniec zmiany** (właściciel pisze „zapisz do zmiany”): zapisać scenę w Unity, zaktualizować „Stan” w PRZEKAZANIE.md, wpis „KOŃCZĘ”, wypchnąć, potwierdzić właścicielowi.
- Nowe życzenia właściciela od razu dopisywać z numerem do listy.
- Repozytorium jest publiczne. Żadnych haseł, kluczy ani prywatnych rzeczy.

## GRA IDZIE NA URP (decyzja właściciela, 26.12.2026)
Dotyczy wszystkich wykonawców: wyspy, Bartodzieje, Stary Rynek, statki, postacie, budynki.
- Silnik: Unity 6000.7.1f1, URP 17.7. Materiały i shadery w Unity ustawia konto 2 przy wkładaniu do gry.
- Oddawać modele w GLB z materiałami PBR: kolor, normalna (OpenGL), chropowatość, metaliczność, AO, świecenie osobno. Bez własnych shaderów i bez materiałów Unity.
- Nie wypalać światła ani cieni w kolorze. Światło liczy gra na żywo.
- Szkło i woda jako osobne obiekty z jasną nazwą, np. `szklo_witryna`, `woda_rzeka`. Skala 1 jednostka = 1 metr.
