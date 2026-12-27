# Zlecenie dla wykonawcy: realizm i życie Starego Rynku i Bartodziejów (R1)

Właściciel, 27.12.2026, 05:03–05:05: „Wiem, że chodzą, ale mało realizm… całe to wygląda mało realistycznie.” „Żeby tam było życie, oprócz ludzi. Ludzi wstawimy. Lokale otwarte, puby, fontanna, woda leci z fontanny, ma być realistycznie.” Obejrzane w grze (Unity 6000.7 URP, DX11), 40–55 kl/s.

```
ZLECENIE: realizm i życie Starego Rynku i Bartodziejów (R1). Obejrzane w grze 27.12, Unity 6000.7 URP, DX11.

ZASADY
- Nie zmieniaj położeń, nazw obiektów ani nazw plików (plan_ustawienia.json i rozstawienie_wzorow.json zostają ważne). Oddaj te same pliki GLB poprawione, na tej samej gałęzi, plus zdjęcia przed i po z tych samych miejsc.
- Bez Unity i bez wchodzenia na Shadow. Ludzi nie rób, wstawiamy ich sami. Bez broni i bez kradzieży.
- Wzorzec jakości: zwiastun GTA 6. Najpierw oddaj próbkę do akceptacji: jedną pierzeję rynku z dwoma otwartymi lokalami, fontannę i jeden blok z podwórkiem. Potem reszta.

A. REALIZM
1. Nawierzchnie. Plac „teren_plac_chroniony” to teraz jedna jasnoszara płaszczyzna. Ma być kostka albo płyty z fugami w skali 1:1, z mapą normalnych i szorstkości, z zabrudzeniami, plamami, łatami, pęknięciami, zagłębieniami na kałuże, krawężnikami z fazą i różnicą poziomów. Tak samo asfalt i chodniki na Bartodziejach: łaty, pęknięcia, wtopione studzienki, oznakowanie poziome, wytarte pasy.
2. Elewacje. Kolory są czyste jak na makiecie. Dodaj zacieki pod parapetami i gzymsami, brudny cokół, odpryski i przebarwienia tynku, rynny i rury spustowe, obróbki blacharskie, kable, skrzynki, numery domów, tabliczki. Gzymsy, obramienia okien i boniowanie jako geometria o głębokości 5–15 cm.
3. Okna i witryny. Szyby osobnym materiałem szkła (gładkie, odbijające), ościeża głębokie na 15–25 cm, za szybą firanki, rolety albo wnętrze.
4. Dachy. Dachówka z geometrią albo mocną mapą normalnych, gąsiory, kominy z czapami, okna dachowe, mech, zacieki.
5. Bloki na Bartodziejach („Sklodowskiej_32a” i podobne). Widoczne łączenia płyt, zacieki pod balkonami, balkony każdy inny (pranie, anteny, rowery, skrzynki, zabudowy), domofony, skrzynki na listy, zadaszenia klatek, śmietniki, wydeptane trawniki.
6. Zieleń. Drzewa miejskie są rzadkie i kanciaste: gęstsza korona, cztery poziomy LOD, kora z mapą normalnych, kraty wokół pni. Trawniki z nierówną krawędzią i kępami.
7. Tekstury PBR (barwa, normalna, szorstkość, metal, AO), bez wypalonych cieni, przy ziemi co najmniej 512 px na metr.
8. Wydajność. Wnętrza to 30 z 36,6 mln trójkątów. Każde wnętrze jako osobny węzeł z trzema poziomami LOD. Budynki LOD0–LOD3. Powtarzalne elementy dalej jako wzory.

B. ŻYCIE (wszystko oprócz ludzi)
9. Lokale otwarte. Puby, kawiarnie, restauracje, kebab, bistro, sklepy: do każdego da się wejść. Drzwi jako osobny węzeł „drzwi_…” z osią w zawiasach, otwór co najmniej 1,3 × 2,5 m (Brax jest duży). W środku pełne wyposażenie: bar z nalewakami i butelkami, stoły nakryte, kufle, talerze, menu, tablice kredowe, kuchnia, lodówki z towarem, kasa, telewizor (ekran osobnym materiałem „ekran_…”, puszczę na nim obraz). Na drzwiach „OTWARTE” i godziny.
10. Fontanna na rynku. Niecka z osobną siatką lustra wody „woda_lustro”, dysze jako puste punkty „emit_woda_…” skierowane osią +Z w stronę strumienia, mokry kamień wokół, monety na dnie. Podaj wysokość strumieni. Wodę uruchamiam w grze.
11. Rzeczy, które się ruszają, jako osobne węzły z poprawną osią: flagi i banery „flaga_…”, markizy i parasole, pranie na balkonach, szyldy na łańcuchach „szyld_wiszacy_…”, wentylatory „smiglo_…”, huśtawki i karuzela na placu zabaw, wskazówki zegara na ratuszu „wskazowka_h”, „wskazowka_m” (pokażą godzinę gry), dzwon.
12. Dym, para i światło. Puste punkty: „emit_dym_…” na kominach i przy grillu kebabu, „emit_para_…” nad kratkami i wyciągami kuchni. Neony i szyldy świetlne osobnym materiałem świecącym „neon_…”. Okna mieszkań z materiałem „okno_noc_…” w 6–8 grupach, żeby wieczorem zapalały się nie wszystkie naraz. Latarnie, sygnalizacja i lampki nad ogródkami jako osobne materiały i punkty światła w swiatla.json.
13. Ślady życia: ogródki z niedopitą kawą i popielniczkami, stragany z warzywami i kwiatami, stojaki z gazetami, rowery i hulajnogi przy stojakach, skrzynki z dostawą pod sklepem, pełne kosze, plakaty, miski z wodą dla psów, karmniki, liście pod murami.
14. Zwierzęta miasta jako osobne modele z klipami: gołąb (stoi, dziobie, chodzi, startuje, leci, ląduje), wróbel, kot (siedzi na parapecie, myje się, idzie), kaczki przy wodzie. Odgłosy tylko z prawdziwych nagrań na wolnej licencji z listą źródeł.
15. Dźwięk miejsc: lista punktów w pliku dzwieki.json (fontanna, gwar pubu zza drzwi, dzwon ratusza, wentylacja, gołębie) z nagraniami na wolnej licencji. Żadnych głosów syntetycznych.
16. Do paczki dołóż zycie.json: każdy punkt i ruchomy węzeł z nazwą, położeniem, rodzajem i parametrami (wysokość strumienia, kąt wychylenia, prędkość), żebym podłączył to w grze bez zgadywania.
```

Po naszej stronie (gra, nie model): ludzie, auta, światło i cienie sceny R1, cień kontaktowy, odbicia w szybach, płynąca woda, dym, para, wiatr na flagach, zapalanie okien i latarni, obraz na ekranach.
