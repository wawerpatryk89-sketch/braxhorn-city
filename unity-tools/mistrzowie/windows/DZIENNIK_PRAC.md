# DZIENNIK PRAC — Miasto Mistrzów, Windows

Najnowsze na górze. Wzór:

```
## 31.12.2026, 13:25 — Claude (wieżowce, muzeum, park) — decyzja: `wiezowce-r4` sprawdzamy w grze
- Właściciel obejrzał nowe zdjęcia (9 ujęć na pełnych teksturach) i chce teraz zobaczyć kwartał w grze. Lista do sprawdzenia jest na tablicy.
- W paczce jest ostatnia wersja modeli z 12:00, wszystkie kawałki na GitHubie porównane z oryginałem.
- Czeka: cztery podziemia misji z `podziemia-r1` (Rynek, Bartodzieje, Las, Wyspa) mają tekstury 1–2K, trzeba je podnieść do 4K. Lepiej zrobić to po obejrzeniu kwartału w grze, żeby od razu uwzględnić uwagi.

## 31.12.2026, 09:33 — Claude (wieżowce, muzeum, park) — POPRAWKA `wiezowce-r4`, nieuruchamiana w Unity
- Właściciel powiększył zdjęcia i zobaczył słabą jakość. Zdjęcia były robione na teksturach zmniejszonych do 2K i na kilku próbkach. Przy powiększeniu wyszły też wady modeli, których wcześniej nie zauważyłem.
- Poprawione w paczce `wiezowce-r4` (ta sama gałąź, nowa zawartość): ławki w parku były rozłożone na części; ogień w beczkach był białymi stożkami, teraz jest żar i osobny ruchomy płomień (`KwartalOgien.cs`); butelki, klosze, frędzle sof, etykiety, siatki głośników miały zgubioną przezroczystość; kartki książek były poszarpane; żarówki w żyrandolach nie świeciły; kominek w GRANICIE od nowa.
- Żywopłoty w całym parku od nowa z zeskanowanych liści (wcześniej było widać goły, omszały klocek), w donicach strzyżone krzewy, sosny mają świeższe igły i nie mają przypadkowych trójkątów w koronach.
- Ściany odwrócone tyłem: Blender je pokazuje, gra by ich nie narysowała. W nawie muzeum były tak ustawione obie górne ściany. Program sprawdził wszystkie budynki z miejsc misji, z ulicy i z parku; ściany muzeum odwrócone, cienkie rzeczy (zasłony, ramy, papiery) oznaczone jako dwustronne.
- Napisy 3D nie miały polskich liter („EGLUGA” zamiast „ŻEGLUGA”). Poprawione, wszystkie wnętrza przebudowane.
- Powierzchnie leżące dokładnie jedna w drugiej (w grze by migotały): ok. 6000 m², głównie elewacje. Rozsunięte o 2 mm we wszystkich modelach, zostało ok. 6 m² w miejscach zakrytych.
- **Sprawdzone:** dojście we wszystkich wieżach, podziemiach, w parku i w muzeum jeszcze raz po przebudowie; każdy użyty skan obejrzany osobno; ostatni kawałek paczki pobrany z GitHuba i porównany.
- **Niesprawdzone:** Unity, płynność, nowy skrypt ognia w ruchu (tylko skompilowany).
- Cztery podziemia misji z paczki `podziemia-r1` mają jeszcze stare beczki i stary ogień.

## 31.12.2026, 06:09 — Claude (wieżowce, muzeum, park) — ODDANE: `wiezowce-r4`, nieuruchamiane w Unity
- **Właściciel odrzucił r3** po obejrzeniu w Unity (brak detalu, małe tekstury, źle w dzień i w nocy). Kwartał zrobiony od nowa na tym samym układzie: 13 wież, LONDON, ATLANTA, muzeum, 13 podziemi, park.
- Dwie zamknięte paczki: `wiezowce-r4` (gałąź `miasto-wiezowce-r4`: modele, skrypty, `CZYTAJ_CODEX.md`) i `wiezowce-r4-tekstury` (gałąź `miasto-wiezowce-r4-tekstury`). Potrzebne są obie.
- 794 tekstury, kwadratowe mają 4096 × 4096, atlasy okien 8192. Zanim się je zaimportuje, wgrać `KwartalImport.cs`, bo Unity domyślnie zmniejszy wszystko do 2048.
- Meble i rzeczy to skany na wolnej licencji (CC0). Muzeum w środku jest nowe, stare eksponaty wyłączyć w całości i niczego po swojej stronie nie przesuwać. Bez broni, bez oktagonów i klatek.
- Lampy mają komplet danych (położenie, kierunek, typ, barwa, jasność, zasięg, kąt, tryb dzień/noc). Okna, listwy i klosze świecą osobnymi siatkami.
- **Sprawdzone:** dojście do każdego miejsca w wieżach, podziemiach, parku i muzeum programem na siatkach kolizji; zdjęcia dzień i noc z ponownie wczytanych plików GLB; skrypty się kompilują.
- **Niesprawdzone:** wygląd w Unity, płynność, skrypty w ruchu, drzwi, windy, walka w tych miejscach. Wnętrza są cięższe niż w r3 (do 3,5 mln trójkątów z powtórzeniami), więc trzymać wczytane tylko tam, gdzie jest gracz, i zmierzyć klatki przed i po.
- Wpadka: czarne tło między listkami w teksturze drzew zlewało liście w plamy. Wycinanie poprawione w samym pliku tekstury.

## 29.12.2026, 00:10 — Claude, czat z 20:24 — ZROBIONE, W TRAKCIE (kolejka pilota 2421)
- **Shadow wyłączył się o 22:50 i wrócił o 22:54.** Po 6 godzinach wyłącza się sam, czyli ok. **4:54**. Przypomnienie w czacie stoi na 4:20: zatrzymać grę, zapisać, wypchnąć.
- Po restarcie Unity zapisane siatki tracą nazwę: przez to krok `skaly3` zgubił ścianę przy schodach i 52 skały. Naprawione krokiem **`zwyspa skaly4`** (przywraca wzory, potem cofnięcie, zagęszczenie i ściana). Pochodzenie cięć siedzi teraz w `Dane/ciecia_spis.txt`.
- Kroki wyspy można łączyć za jednym otwarciem sceny: `zwyspa koro+rosliny+karta+zwierzeta+gady`.
- Właściciel grał 23:41–23:57 i zgłosił punkty 416–425 (`NASTEPNA_AKTUALIZACJA.md`). Napisane i wgrane, **jeszcze nieobejrzane w ruchu**:
  - mgła w lesie tylko o świcie i po deszczu (`BraxOkoMM`), przejście między mapami cienia szumem (`MMPodstawa.hlsl`, `BraxCienWsp`), cienie roślin gasną stopniowo (`Rosliny.compute`), mapa cieni 4096 i dalsze kaskady (`BraxWyspaGra.Glebia`);
  - rośliny zdejmowane z pasa drogi przy każdym kroku `rosliny` (`BraxWyspaZw.ZDrogi`, zdjęło 288 sztuk);
  - jeep: przejeżdża po rzeczach do 55 cm, koło bierze najwyższą ziemię (`BraxAutoWyspa`), silnik pali po zamknięciu drzwi (`Odpal`), **wsiadanie i wysiadanie od nowa** (`Mistrzowie/BraxWsiadanieWyspa.cs`);
  - Koro: auto jest intruzem, wali pięściami w maskę (`WAuto`), obce zwierzęta goni; kwiat Aurelia w jaskini pod świetlikiem;
  - tygrys podkrada się do stojącego jeepa i wskakuje na maskę (`SkokNaMaske.Podchody`, `Rezyser`);
  - **kto może zabić** (`BraxZdrowieMM.Zabojcy`): tygrys, hiena, Koro, rekin, krokodyl. Słoń i reszta tylko odpychają. W aucie się nie ginie. Nie zmieniać bez właściciela;
  - słonie się rozpychają (`Zwierze.Rozpychaj`), drapieżnik staje o długość pyska przed ofiarą (`Charakter.Dosieg`), tygrys powala już przy pierwszym trafieniu.
- **Wpadka 00:05:** dopisałem `_BraxWyspa` w `MMPodstawa.hlsl`, a ta nazwa jest już w `BraxNoc.cginc`. Wszystkie shadery wyspy przestały się kompilować i ekran był różowy. Poprawione w 2421. Nauka: przed dodaniem nazwy do wspólnego pliku szukać jej w `*.cginc` i `*.hlsl`.
- Czeka na następne wgranie: kałuże bez białych obwódek (`_BraxKaluze` w `MiastoPBR.hlsl`, ustawiane w `BraxWyspaGra` dla materiałów `bud_droga*`).
- Nie zrobione: bryzgi przy brzegu, twardy biały pas na fali, twarz Braxa przy ataku (siatka do obejrzenia: `zwyspa glowa`), postacie Koraku (czekają na „pasują” właściciela; źródła pobrane do `paczki\koraku-zrodla`), lwy (do kupienia w Fab albo Asset Store).

## 28.12.2026, 22:40 — Claude, czat z 20:24 — ZROBIONE, W TRAKCIE (kolejka pilota 2407)
**Obejrzane w grze:**
- Tygrys powala Braxa, staje nad nim i gryzie do końca, ciało leży na trawie (`Powalenie.cs`, próba: `zwyspa powal`).
- Schody domek/szczyt/oko odsłonięte, szlak na szczyt przechodzi się 37 m bez zacięcia.
**Wgrane, jeszcze niesprawdzone:** wioska Koraku (`zwyspa wioska`, potem `rosliny` i `karta`), ognisko i pochodnie (`BraxOgienMM`), ściana skał przy schodach od nowa (`skaly3`), piana przed wodospadem, duże bryzgi (`Rozbryzg`), skok na główkę (`SkokZBrzegu`).
**Narzędzia:** `nagraj nazwa sekundy 720` nagrywa film z gry do `pilot\nazwa.mp4`; `zwyspa pasek nazwa ile co [kąt biegu] [zwłoka] [przycisk]` robi klatki ruchu na jednym obrazie.

## 28.12.2026, 20:24 — Claude, nowy czat (przejął po koncie 2) — ZACZYNAM
- Naprawa wyspy według listy z PRZEKAZANIE.md, rozdział „Stan 28.12.2026, 20:20”, punkt 3, po kolei. Nic nowego nie dokładam.

## 28.12.2026, 15:00–17:02 — Claude, konto 2 — PRACUJE NAD WYSPĄ (Shadow niedostępny od ok. 16:55)
**Zrobione i obejrzane w grze:**
- Liście bez smug: rośliny rysowane kartą podają wektory ruchu (`WyspaRoslinaRuch.shader`, przebieg „BRAX ruch roślin”). Porównanie `zwyspa ruch0` / `ruch1` z tego samego miejsca.
- Chmury z prawdziwego zdjęcia nieba (Poly Haven, CC0): `BraxChmuryFoto.cs`, `Resources/Niebo/chmury.png`.
- Turkusowa płyta nad wodospadem usunięta: tafla jeziora wystawała 10 m poza skałę. `zwyspa progi` przycina tafle na progach, `przejscia` kopie koryto; głazy na progu stoją jak w pliku kolegi.
- Zieleń ciemniejsza i mniej cytrynowa; krzak między kamerą a Braxem znika w całości; w cieniu obraz jaśnieje mocniej; deski pomostu ciemniejsze.
- Dźwięk: 3 wodospady, dżungla dzień i noc, sawanna, fale, brzeg jezior (`BraxNaturaMM`), kroki na 7 podłożach i szelest krzaków (`BraxKrokiMM`), same nagrania CC0. Liczniki kroków i szelestów rosną w biegu; **uchem nikt jeszcze nie potwierdził**. Dawne kroki liczone w grze wyłączone.
- Klatki, droga w dżungli: 13–14 → 21 (krzaki przed kamerą) → 30 (lżejsze korony, cienie 2048). Obchód 16:53: 38, 17, 28, 20, 20, 21, 37, 30, 31, 22 kl/s. **Cel 30 wszędzie jeszcze nieosiągnięty.**

**Gotowe w plikach, niewgrane na Shadow:** kora drzew uproszczona (`Przerzedz`, parametr `kora`), łagodne brzegi jezior (`przejscia.bytes`, punkty typu 3), krok `r1 wieze-*` dla 15 wieżowców (potrzebny `pilot/wieze_plan.txt`), narzędzie `luki` (dziury w wątku rysowania).
**Dalej:** wgrać to, zmierzyć pomost, bramę, drogę i domek strażnika (`zwyspa gpu`), pływanie w jeziorach (napisane, niesprawdzone), utknięcie przy szybie kopalni (267,1; 89,1; 195,4), potem Bartodzieje z Rynkiem.

## 28.12.2026, 02:06 — Claude, konto 2: wykonawca oddał Bartodzieje i Stary Rynek „realizm, wersja 2”
- Gałąź `miasto-r1-budynki`, folder `realizm`, ostatni zapis 63dd9766 (28.12, 01:47): 26 paczek, 1085 plików, 963 MB do pobrania, 2,3 GB po rozpakowaniu. **Zastępuje `probka` i `ustawki`**; zostaje tylko pierwsza paczka i ta. Wykonawca pisze, że nie otwierał jej w Unity.
- Zawartości jeszcze nikt od nas nie widział: pliki otwiera tylko `klucz.xml` na Shadow, a Shadow od ok. 00:38 jest wyłączony.
- Do zrobienia, gdy Shadow wróci (po wyspie): `pobierz refs/heads/miasto-r1-budynki/realizm miasto-r1-realizm`, przeczytać `CZYTAJ_REALIZM.md`, nałożyć na `Assets/R1` zamiast próbki i ustawek, obejść, porównać blok 32a: telefon / teraz / prawdziwe zdjęcie. Właściciel dostaje jedno zdjęcie, nic na żywo.

## 28.12.2026, 00:41 — Claude, konto 2: CAŁA NOWA WYSPA złożona, czeka na sprawdzenie w grze
- Osiem paczek z `miasto-wyspa` w `Assets/WyspaZwierzat` (170 plików, 1349 MB; liście poprawione według `strony_lisci.py`, sumy sha256 zgodne). Kroki: `zwyspa nowa`, `wysokosci`, `obrazy`, `grunt`, `modele`, `skaly`, `rosliny`, `trawa`, `barwy`, `karta`, `budowle`, `pomost`, `jeziora`, `tory`, `koro`, `morze2`. Wszystkie wykonane i zapisane w scenie.
- Moja droga z parkingu nałożona na nowy teren (`paczki/wjazd2`, tylko na Shadow).
- Koro i Aurelia (`zwyspa koro`): model i ruchy właściciela, ryk i bicie w pierś to prawdziwe nagrania CC0 (freesound 397054, 367821), pomruk i oddech to niedźwiedź grizzly (519599). Koro ostrzega i szarżuje, ale Braxa nie rani.
- **Jeszcze nieobejrzane w grze.** Pierwsze uruchomienie pokazało menu zamiast wyspy (wyścig z `playModeStartScene`, poprawione w `BraxWindowsPraca.cs`, niewgrane). O ok. 00:38 komputer Shadow przestał odpowiadać.
- Następne: `zwyspa graj`, `zwyspa obchod` (40 miejsc z `pilot/obchod_wyspa.txt`), poprawki.

## 26.12.2026, 20:16–21:45 (Claude, konto 2) — PRACUJE
- Wyspa według zdjęć kolegi (życzenia 211–231). Właściciel jeździ po niej jeepem na padzie. Obejrzane na zdjęciach z gry: dżungla i palmy, pomost z kładką aż do lądu, brama na słupach, drogowskazy, bar, parking z ośmioma jeepami, sawanna z zebrami, turkusowe morze, jezioro z wodospadem, kłębiaste chmury, odciski butów, ślady opon i kurz.
- Rośliny rysuje karta (55 tys. sztuk). Dwie przyczyny, dla których nie było ich widać: `RWByteAddressBuffer` na buforze rozkazów nic nie zapisywał (teraz `RWBuffer<uint>`, skrypt sam sprawdza, która droga działa), a `RenderMeshIndirect` przesuwa wszystko o środek `worldBounds` (wierzchołek liczony od razu w świecie, `MM_SWIAT`).
- Droga z parkingu na pętlę: 70 m, jeep przejechał ją sam w próbie (`zwyspa wsiadz`, `zwyspa wjazd`). Ścieżka od pomostu do wypożyczalni. Dane w `wjazd.zip` tylko na Shadow (nie w repozytorium).
- Jeep: bryła zderzeń zaczyna się 0,46 m nad ziemią (kłody, stromy brzeg), a wysokość auta liczy się osobno (`przeswit`); bez tego siedział w piachu (21:30).
- Na wyspie najpierw głębia, potem barwa (`BraxWyspaGra.Glebia`). Morze ma przez to kolejkę 2510.
- Pomiar karty 21:38 (`zwyspa gpu`, `zwyspa gpukoniec`): 22,5 ms, z tego 2,8 ms na schowany widok sceny. Na klatkę szło 37–50 ms, bo Unity rysowało pod grą całą resztę okien; przygotowane: pusta karta na całe okno edytora w czasie gry (`BraxEkran`), jeszcze niesprawdzone.
- Lepszy sprawdzacz skryptów edytora: z bibliotekami UnityEngine i zaślepkami UnityEditor (poprzedni nie widział powtórzonej nazwy zmiennej, 21:32 skrypty się nie skompilowały).
- 21:57–22:15: po zamknięciu widoku sceny w czasie gry 48 kl/s przy promie, 35 na plaży (było ok. 20). Na sawannie nadal 16–22, do zmierzenia i poprawienia.
- Prom P&M AURELIA stoi przy nabrzeżu wyspy: napis, wejście na pokład i trap położony skosem na pomoście obejrzane na zdjęciach (`zwyspa prom`, `zwyspa promwejscie`). Rejs i bilet jeszcze nie.
- Zwierzęta 30–50 j. od drogi, obejrzane: żyrafy, słonie, zebry, hieny. Nowe w pilocie: `zwyspa stada` (spis) i `zwyspa stado:N` (stawia przy stadzie).
- 22:14: właściciel powierzył Claude, konto 2, prowadzenie całego projektu; każda zmiana idzie do niego do akceptacji (232). Wysłane do akceptacji: prom i zwierzęta przy drodze.
- 22:21–22:45: słonie (234). Przyczyny: `skala` brana w `Awake`, zanim stado przeskalowało sztukę (krok za krótki o 30 %, stopy się ślizgały); brak brył zderzeń; omijanie patrzyło 2,8 j. od środka ciała, a sam łeb wystaje dalej; `Stado.Grunt` brał czubek pnia za grunt i dawał cel w środku drzewa; czujność liczyła się od kamery albo z za małej odległości. Teraz `Zwierze.Bryla` (wymiary z siatek), `Omijanie`, `Wolne`, `Wolno`, `MiedzyCialami`, a człowiekiem zajmuje się całe stado (`Stado.Obrona`: Patrza → Zwarte → Straszy → Odchodza). Obejrzane na zdjęciach: patrzenie, uszy i trąba, odejście stada, szarża.
- Węże i żółwie wykonawcy (235): `nowezwierze <nazwa>` pobiera GLB i wyjmuje mapy do `Tekstury`, `zwyspa gady` rozstawia 58 sztuk, `zwyspa gad:N` stawia przy sztuce. Obejrzane: boa zwija się i kąsa, pyton na drzewie, żółw w skorupie.
- Sawanna 16–20 kl/s: `lodBias` 3,4 trzymał pełne modele zwierząt, a skórę postaci liczył procesor (`gpuSkinning: 0`). Po poprawkach (22:47): **34 kl/s zamiast 16** w tym samym miejscu, karta 30 ms zamiast 63. Bez trawy 77, więc trawa przeniesiona z terenu Unity na kartę z trzema poziomami dokładności (`BraxRoslinyMM.Trawy`, trzeba raz zrobić `zwyspa karta`): **55–58 kl/s** na sawannie, 49 przy słoniach (23:29), karta 18,6 ms, wygląd na zdjęciach bez straty.
- Licznik zderzeń (`zwyspa zwlicz1` / `zwlicz0`), minuta przy słoniach: 119 próbek po 47 sztuk, 46 razy ciało w ciele, 2 razy w pniu. Dodany zakaz kroku i obrotu, który wpycha ciało głębiej.
- 22:56–23:11: Shadow się wyłączył i nie chciał wstać. Projekt cały. Nowe: `kopia spis` i `kopia` (`BraxKopia`) pakują to, czym ProjektURP różni się od oryginału. 23:26 zrobiona pierwsza: 21 643 pliki, 4,8 GB, 60 scen, 7 paczek (1,85 GB), zabrana z Shadow do przestrzeni roboczej Claude (konto 2). Zaszyfrowana kopia na GitHubie jeszcze NIE: `klucz.xml` jest tylko na dysku Shadow, więc paczki zamknięte `publiczny.pem` byłyby bez niego nie do otwarcia.
- Drugi licznik zderzeń (91 próbek po 33 sztuki): słonie 3 razy, pnie 0. Zostały dwie hieny, które śpią i jedzą jedna na drugiej.
- Zostało: płynność na sawannie, drzwi i wsiadanie do jeepa do obejrzenia, reszta gatunków zwierząt, cienka biała kreska na północy (nie jest to żaden obiekt sceny), ślady na piasku znikają po ok. minucie.

## 26.12.2026, 18:20–20:08 (Claude, konto 2)
- Pokaz pogody na plaży (wichura, ulewa, burza, huragan). Film wejścia na arenę puszczony i sprawdzony do końca (200 s, potem walka): Brax leżał w podłodze (szkielet `BraxCialo` zmierzony na leżąco, poprawione i zapisane w scenie), sędzia miał strój tylko na części ciała (prefaby A1 i A2 poprawione), światła filmu były ok. 70 razy za mocne.
- Sztuczny głos zapowiadającego odrzucony i skasowany w całości (zakaz, punkt 208). Kolega od głosów dostał zlecenie na próbę.
- Wyspa Zwierząt wgrana i złożona, 20:03 pierwszy raz w grze w całości: `Wyspa_Gra` + `Wyspa_Zwierzat`, stada Slon 2, Zebra 3, Zyrafa 2, Hiena 3, Tygrys 1, Krokodyl 1, Malpa 3. Obejrzane: żyrafy z młodymi. Dodane moduły Unity: terrain, terrainphysics, particlesystem, wind, screencapture.
- Do zrobienia: płynność na wyspie (20–25 kl/s przy lesie, 60 bez), kolizje kamieni i głazów, góry miasta w tle zamiast otwartego morza, trawa z map gęstości (`zwyspa trawa`), jeepy, skutery, łodzie, wodospady, nowe gatunki, podmiana miasto–wyspa w czasie rejsu. Arena: czarna mata w klatce (materiał `oktagon_mata` jest jasny), osobny spiker, w hali nieobejrzana nowa kamera walki.

## data, godzina — kto — ZACZYNAM / ZROBIONE / KOŃCZĘ
- Co (numer z listy) i gdzie w Unity (scena, obiekt)
- Sprawdzone w ruchu: tak / nie, co widać
- Co zostało albo nie wyszło
```

---

## 26.12.2026, 14:55 — Claude, konto 2 — PRACUJE
- Wgrane i bez błędów: myjki, pracownik stacji, 20 napisów Areny 2, skrypty zwierząt, prefab słonia, nowy pełny ekran. W ruchu jeszcze nieobejrzane.
- Migotanie przy arenie: zmierzone na zdjęciach. Z dwoma oknami gry zmieniało się 3,4–5 % punktów chodnika, z jednym 0 %, a gra przyspieszyła z 7 do 27 klatek.
- Trwa `migotanie napraw` w całym mieście (punkt 185).
- Napisane i sprawdzone poza Unity: naprawa krzywych liter (184), nowe postacie na nasze animacje (187), własne głosy osób (188), dźwięki krokodyla (189).

## 26.12.2026, 06:05 — Claude, konto 2 — ZROBIONE, CZĘŚĆ NIESPRAWDZONA W RUCHU
- Sprawdzone w Play: czyste niebo z chmurkami i spokojne morze (właściciel: „jest ok”), słońce, wyspy daleko na horyzoncie (165).
- Zapisane w scenach, nieobejrzane w Play: napisy Akademii, siłowni i stacji od nowa z fontu, palmy odsunięte od byków (44 poprawki), różowe auta i baner (174), pełny ekran (167), morze przy wichurze (162).
- Napisane poza Unity, niewgrane: myjki (171a), pracownik przy każdym dystrybutorze i nikt obcy na stacji (172a), nowe litery na Arenę 2 (175), szukanie krzywych liter i migotania.
- Nie wyszło: szukanie migotania w całym mieście przerwane, Shadow wyłączył się ok. 05:45. Wynik przepadł, powtórzyć.
- Lista urosła do punktu 175.

## 26.12.2026, 03:00 — Claude, konto 2 — ZROBIONE, W TRAKCIE
- Przejście na URP w `ProjektURP` (punkt 116): miasto widoczne i sprawdzone w ruchu, migotanie usunięte, kamera niżej (129), zmienne teksty na wczytywaniu (131).
- Lista urosła do punktu 131. Postacie robią osobne czaty z `POSTACIE_LISTA.md`.
- Następne: klatki, potem morze i pogoda na URP.

## 25.12.2026, 23:25 — Claude, konto 2 — ZROBIONE, NIESPRAWDZONE W RUCHU
- Projekt67 otwarty w Unity 6.7, kod kompiluje się bez błędów. Trwa wczytywanie zasobów od nowa (około 2 godzin od 23:14).
- Nowy interfejs z muzyką napisany i wgrany do Projekt67. W Unity jeszcze nieobejrzany.
- Morze i pogoda połączone ze zmianami na 6.7, czekają na akceptację interfejsu.
- Lista: punkty 86–97.

## 25.12.2026, 22:54 — Claude, konto 2 — ZACZYNAM
- Próba Unity 6.7 na kopii. `BRAXHORN\Projekt` kopiuje się do `BRAXHORN\Projekt67`. Oryginał bez zmian, Unity jeszcze nieotwarte.
- Galeria pobrana w całości (`postep.txt`, 22:32:43).
- Muzyka startowa: pętla w projekcie zgadza się z nagraniem właściciela („Championship Ready”, 2,9–23,6 s). Granie w menu niesprawdzone.
- Lista: dopisany punkt 86 (rzeczy z miasta R1).

## 25.12.2026, 22:33 — Claude, konto 1 — KOŃCZĘ
- Lista do punktu 85. Właściciel przechodzi na drugie konto. Następne: sprawdzić koniec galerii w `postep.txt`, potem „Następne kroki” w PRZEKAZANIE.md.

## 25.12.2026, 22:33 — Claude, konto 1 — ZROBIONE, NIESPRAWDZONE W RUCHU
- Projekt pobrany w całości na Shadow. Unity jeszcze nieotwarte.
- Muzyka startowa włożona do projektu jako plik. Do sprawdzenia w Play.
- Projekt trzech ekranów (uruchamianie, wczytywanie, ustawienia) zaakceptowany przez właściciela jako obraz: `BRAXHORN\interfejs`.
- Lista urosła do punktu 83.

## 25.12.2026, 22:10 — Claude, konto 1 — PRACUJE
- W Unity jeszcze nic nie zmieniono. Projekt pobiera się na Shadow od 22:04 (o 22:09: 10 z 61 paczek).
- 22:15: 23 z 61 paczek. Unity Hub działa, właściciel jest zalogowany, wersja 6.7 (6000.7.1f1) też jest zainstalowana.
- Decyzja 22:18: na 90% przechodzimy od razu na Unity 6.7, jeśli próba na kopii się uda. Kroki w PRZEKAZANIE.md.
- Następne: próba 6.7, potem przód siłowni (miganie, palma przed bykiem).
- Przygotowane wcześniej poza Unity i niesprawdzone w grze: patrz tabela w PRZEKAZANIE.md.

### 26.12.2026, 14:55–16:25, Claude (konto 2)
- W scenie Mistrzowie_Explore: **Michał** (dwa stroje) i **Patryk** (nowy model), pracownik stacji z ruchami właściciela.
- **Litery na szyldach**: 2470 poprawionych (szpital, stadion, aquapark, kasyno, wieżowce, stacja, miasto). `litery napraw`, raport `pilot/litery_naprawa.txt`.
- Migotanie: miasto i większość scen naprawione; `migotanie napraw` trzeba dokończyć (przerwane wyłączeniem Shadowa ok. 16:00).
- Wgrane do projektu: małpa, słoń, krokodyl i reszta zwierząt z głosami.
- **Napisane, jeszcze NIE wgrane i NIE widziane w Unity** (Shadow wyłączony): wejście zawodników jak w filmie (`BraxWejscieMM`, pilot `wejscie krov`), nagrywanie próby do mp4 (`BraxNagranieMM`, pilot `nagraj`), publiczność na trybunach (`BraxTrybunyMM`, `BraxTrybuny`, pilot `trybuny`), charaktery zwierząt, woda z trąby, rany od zwierząt i szpital (`BraxZdrowieMM`), próbny głos zapowiadającego.
- Kolejność po włączeniu Shadowa: `wgraj` → `wgraj arena` → `nowezwierze ZolwOlbrzymi|ZolwMorski|Ara` → `prefaby` → `trybuny 12` → `migotanie napraw` → Play → `wejscie krov`.


## 27.12.2026, 01:10 – Claude, konto 2
- Zwierzęta: postawa na prawdziwym gruncie (`Postawa.cs`), długi charakter (`Dzien.cs`, `TygrysDzien.cs`, 20 scen tygrysa), spotkanie z człowiekiem bez ataku (`AtakujLudzi = false`), tygrys na masce jeepa (`SkokNaMaske.cs`), stada wzdłuż drogi (33), kamera safari (`BraxSafariMM.cs`, Y na padzie). Wgrane paczką 2196 bez błędów; w grze sprawdzone tylko to, że działa i że tygrysy wybierają sceny. Ruchu tygrysów nie obejrzałem.
- Rośliny: płynne przejście LOD (compute + shader), wiatr słabszy, kolor dalekich kart dopasowany.
- Miasto R1 (Stary Rynek, Bartodzieje): paczka z gałęzi `miasto-r1-budynki` pobrana i rozpakowana na Shadow (`paczki\miasto-r1`, 53 paczki). Napisany `BraxMiastoR1.cs` (pilot: `r1 tekstury|modele|scena|gra|graj`) i `BraxR1Podpis.cs`. **Nie wgrane i nie uruchomione w Unity.** Właściciel wstrzymał: najpierw wyspa.
- Pomiar miasta 00:58–01:04: 15 kl/s w mżawce z pomiarem, 26 w słońcu; wyspa nie jest wtedy wczytana. Szczegóły w punkcie 254.
- Reklama z obrazu startowego pod „Horns First” (16:9 nieruchoma, 9:16 montowana w rytm) oddana właścicielowi; plików nie ma w repozytorium.
- Życzenia 238–256 dopisane. Zlecenia dla wykonawcy wyspy: `ZLECENIE_WYSPA_REALIZM.md`.

## 27.12.2026, 01:46 – Claude, konto 2
- Długie charaktery: `DzienStadny.cs` (wspólne gesty stada), `HienaDzien`, `ZebraDzien`, `SlonDzien`, `ZyrafaDzien`, `MalpaDzien`, `KrokodylDzien`. Stado nadal wędruje i chodzi do wody, sceny dzieją się w przerwach (`Dzien.WStadzie`).
- Poprawka: każda sztuka ma własne usposobienie (wcześniej całe stado miało jedno, bo przy narodzinach wszystkie nazywały się tak samo).
- Postawa (głowa, szyja, łapy na gruncie) włączona także dla hieny, zebry, słonia i żyrafy: ten sam układ kości co tygrys, obejrzane w grze na zdjęciach, bez zniekształceń.
- Drapieżnik z charakterem schodzi z drogi, gdy auto jedzie prosto na niego.
- Hieny z charakterem nie skradają się do człowieka; polują stadem na zebry, małpy i żyrafy, chodzą za tygrysem.
- Do sprawdzania: `zwyspa safari:Gatunek:kąt:odległość:sztuka:pochylenie`, `zwyspa safari:seria:nazwa:ile:co`, `zwyspa safari:scena:nazwa_sceny`, `zwyspa safari:koniec`, `zwyspa dni:Gatunek`, `zwyspa postawa:lista`.

## 27.12.2026, 02:20 – Claude, konto 2
- Ara ma długi charakter: `Zwierzeta/Ara/AraDzien.cs` (żerowanie, czujka, nawoływanie z odpowiedzią stada, para przy sobie, kłótnia o ziarno, lot we dwoje, oblot, drzemka, ciekawość wobec człowieka, zlot na nocleg, sen w nocy). Ara nie ma `Charakter`, więc dzień prowadzi sama `Ara.cs` (`dzien.Krok()`); strach przed człowiekiem przerywa scenę. Gdy jedna zrywa się przed człowiekiem, reszta stada w pobliżu leci za nią. Nocą stado ar nie przenosi się.
- Żółwie: `Zwierzeta/ZolwOlbrzymi/ZolwDzien.cs` (olbrzymi: skubanie, wygrzewanie rano, cień w upał, drzemka, wędrówka, spotkanie z drugim żółwiem, noc w skorupie; morski na plaży: leży, przesuwa się, patrzy). Tworzony w `Charakter` jak u pozostałych.
- Węże: rytm doby i usposobienie sztuki w `Wspolne/Waz.cs` (w dzień głównie zwinięte, rano wygrzewanie, o zmierzchu i nocą pełzanie i drzewa).
- `Zwierze.DzienZ`: wspólny dostęp do dnia także dla gatunków bez `Charakter`; `zwyspa dni:Gatunek` i `safari:scena` działają też dla ary.
- Do sprawdzania łowów: `Charakter.koniecLowow` (czym skończyło się ostatnie polowanie) i ofiara z odległością w `zwyspa dni:Gatunek`.
- Sprawdzone w grze: tygrys sam z siebie upolował o zmierzchu (skradanie, zdobycz, żer dwóch sztuk, sen po jedzeniu). Pokaz `safari:pokaz:polowanie` kończy się od razu napisem „UCIEKŁA” – do wyjaśnienia.
- Zegar zwierząt: na wyspie nie ma `BraxZycie`, więc `Natura.Godzina` stała na 12:00 (wieczne południe, nigdy noc). Teraz godzina idzie prosto z zegara nieba. Paczka 2217 wysłana o 02:20, **wynik kompilacji i sprawdzenie dnia i nocy nieznane**: o 02:21 Shadow się rozłączył.
- 02:21–04:33 przerwa: brak połączenia z Shadow, przypomnienie o myszce z 02:25 nie wyszło. Żółwie i ara sprawdzone w grze przed przerwą (sceny działają, bez wyjątków); węże i zegar tylko skompilowane u mnie.
- 04:33: właściciel wrócił. Nowe życzenia 262 (goryl, król dżungli) i 263 (auta od GPT).

## 27.12.2026, 04:52 – Claude, konto 2
- Shadow włączony przez właściciela o 04:35, Unity otwarte (kopie scen po nagłym wyłączeniu zachowane w `Assets/_Recovery`). Paczka z zegarem wgrana, „błędy skryptów False”.
- Sprawdzone w grze: `zwyspa dni` pokazuje godz. 9.0, 12.6 z upałem i 1.7 noc; ary nocą śpią przy stadzie. Polowanie tygrysa na hieny przeszło całe: skradanie z 50 do 25 j., pościg, skok, zdobycz, żer, sen po jedzeniu; drugi tygrys przyszedł do padliny.
- Padlinożerca nie zjada już własnego gatunku (hieny szły jeść zabitą hienę z klanu). Kamera pokazu polowania patrzy z góry (wcześniej siedziała w trawie).
- Krab: usposobienie sztuki, w upał zakopuje się na dłużej, grozi szczypcami drugiemu krabowi (mniejszy ustępuje). Rekin: o świcie i zmierzchu częściej płetwa nad wodą i wyskok. Tylko skompilowane, w grze nieoglądane (`safari:Krab` nie znajduje krabów).
- 04:48: właściciel chce teraz Stary Rynek i Bartodzieje w grze do obejrzenia. `rozstawienie.txt` wygenerowane (4641 powtarzanych obiektów obu dzielnic, bez lasu i stadionu), ruszył `r1 tekstury`.
- 04:51–04:59 **Stary Rynek i Bartodzieje są w grze** (`BraxMiastoR1`): `r1 tekstury` (590 tekstur, 2470 MB, 165 s), `r1 modele` (766 modeli, 1090 MB, 57 s, wszystkie wczytane), `r1 scena` (706 obiektów, 4641 powtarzanych, w tym 937 drzew; 36,6 mln trójkątów, z tego 30 mln wnętrza; 11 390 kolizji; materiały 11 575 → 1558), `r1 gra`, `r1 graj`. W grze 40–55 kl/s. Sceny `Assets/R1/R1_Osiedle.unity` i `R1_Gra.unity`; przeniesienie `r1 rynek`, `r1 bartodzieje`. W lewym dolnym rogu nazwa obiektu, na który patrzy gracz (do poprawek dla wykonawcy).
- Nie wstawione: las, stadion, wieże, Golden Dragon, muzeum, światła z `swiatla.json` (noc będzie ciemna), syntetyczny komentator (zakaz). Obejrzane tylko dwa zdjęcia (rynek, blok na Bartodziejach); wnętrza, kolizje i noc niesprawdzone.
- Goryl Koro z GPT: życzenie 266, zlecenie na poprawę wspinaczki dane właścicielowi.

## 27.12.2026, 05:25 – Claude, konto 2
- Właściciel 05:09–05:12: „rób swoje zwierzęta na wyspie”, „wszystkie modele dać, które wykonawca stworzył, wszystkie ożywić, każdemu charakter”. Okazało się, że **kraba, rekina, puchacza i bielika nie było w grze** (modele tylko na gałęzi `miasto-zwierzeta`). Skrypty i dźwięki puchacza i bielika dołączone do paczki (dopisane `Uciekaj`, puchacz bierze noc z zegara gry), modele pobrane `nowezwierze Krab|Rekin|Puchacz|Bielik`, prefaby zbudowały się same, rozstawienie w `zwyspa gady`: Krab 41 (punkty „krab” z planu, po trzy), Rekin 4 („rekin”), Bielik 3 („orzel”), Puchacz 3 (co trzeci punkt „tukan”). Obejrzane w grze na zdjęciach: wszystkie cztery są.
- Dźwięki nie idą w zwykłej paczce (`pak.sh` bierze tylko kod): osobny zip i `wgraj dzwieki`.
- Rekin krąży wokół pływającego, ale nie gryzie, dopóki `Charakter.AtakujLudzi` jest wyłączone.
- Puchacz i bielik nie mają grzęd (siadają na ziemi): punkty na gałęziach musi dać wykonawca wyspy.
- **Widok pod wodą na wyspie**: `Windows/Wyspa/BraxWyspaPodWoda.cs` (mgła w kolorze wody, tło kamery, zasłona ekranu jak w basenach miasta; głębiej i nocą ciemniej). Właściciel 05:20 ze zdjęciem żółwia: „tu nie ma wody w ogóle”.
- 05:38: widok pod wodą sprawdzony w grze na żółwiu morskim i rekinie (toń, dno znika z odległością, lustro nad głową).
- Grzędy z gry, bez czekania na wykonawcę: puchacz na wierzchołkach pni najbliższych drzew (`zwyspa gady`, do 4 na sztukę), bielik na najwyższych niestromych miejscach skał w promieniu 70 m; oba zaczynają grę na pierwszej grzędzie (`grzedaNaStart`). W grze: puchacze siedzą w rozwidleniach drzew, bieliki na skale.
- Krew pod zdobyczą: `Windows/Wyspa/Krew.cs` + `WyspaKrew.shader` (plama rośnie 16 s, schnie i brunatnieje, znika z padliną po 150 s), wywołanie w `Charakter.Padnij`. W grze: czerwona plama przy łbie zabitej hieny, w wysokiej trawie słabo widoczna. Polowanie we dwa tygrysy przeszło całe.

## 27.12.2026, 05:55 – Claude, konto 2
- 05:45: właściciel został z zablokowanym padem w mojej kamerze po pokazie polowania („tu nic nie widzę, nic nie mogę”). Oddane od razu (`safari:koniec`); pokaz puszczony z pilota kończy teraz kamerę sam po 6 s.
- 05:46–05:48 właściciel ogląda na żywo i ocenia: za spokojnie (życzenie 270). Wgrane o 05:50: `Dzien.Zywo` (gdy kamera bliżej niż ok. 100–170 m: sceny z ruchem 3,4× chętniej i z krótszą przerwą, leżenie i sen 0,12×, zaczęte leżenie przerywane po 7–13 s, krótsze przerwy między scenami, chętniej przyjmowane zaproszenia; nocą gatunki dzienne śpią dalej), `Stado.Biegiem` (hieny 0,8, małpy 0,65, zebry 0,6, żyrafy i tygrysy 0,4, słonie 0,08 marszów biegiem), sen po jedzeniu 16 s zamiast 90 przy człowieku, ary lecą 14–21 m nad ziemią, zmiana gatunku w kamerze także LB/RB i lewą gałką, sztuki X.
- Po wgraniu sprawdzone tylko, że gra chodzi i tygrysy przy drodze biorą „zapasy”; ruchu przy graczu nie oglądałem, żeby nie zabierać właścicielowi kamery.
- Małpa nie ma animacji wspinania i skoków po drzewach (tylko ziemia): zlecenie dla wykonawcy. Goryla Koro nie ma na żadnej gałęzi repozytorium (sprawdzone 05:54).


### 27.12.2026, 06:00–06:25 — przegląd ruchów, małpa na pniu, odbiór busów SCANDAL (Claude, konto 2)
- **Przegląd ruchów w Unity** (paczka 2237, `zwyspa safari:przeglad`): obejrzane zdjęcia tygrysa, hieny, zebry, słonia, żyrafy i małpy. Pozy chodu, biegu, jedzenia i snu wyglądają poprawnie. Co widać źle: (1) wysoka trawa sawanny i dżungli zasłania hieny, zebry i małpy prawie całe, z poziomu zwierzęcia nie widać ich wcale; (2) kamera przeglądu wchodzi w krzaki (tygrys w biegu: 4 z 5 zdjęć to liście); (3) słoń stoi na krawędzi piaskowego uskoku przy wodzie; (4) żółw nie dokończył przeglądu, bo odstęp 44 s był za krótki. Ślizgu stóp ze zdjęć nie da się ocenić: trzeba pomiaru.
- **Małpa na drzewie**: klipy zrobione w Blenderze na jej własnym szkielecie (57 kości, poza spoczynkowa zgodna z plikiem wykonawcy co do 0,0002): `Wspina` (14 klatek, 22 cm na cykl przy skali 1), `Schodzi` (to samo wspak), `Na_pniu` (4 s, trzyma się i rozgląda). Plik `Assets/Zwierzeta/Malpa/Malpa_Drzewo.glb` ma sam szkielet; `ZwierzetaPrefab.Doklej()` (pilot: `klipy`) dopisuje jego klipy do gotowego prefabu. W grze: scena dnia „wspinaczka na drzewo”, ucieczka na drzewo przed drapieżnikiem (3 razy na 4), na pniu jest poza zasięgiem (`Zwierze.Niedostepne`: nie jest wybierana na zdobycz, pościg się kończy), pod drzewem drapieżnik albo człowiek bliżej niż ok. 4 m: wchodzi wyżej i krzyczy; na cienkim pniu jedna małpa, na grubym do trzech z różnych stron. Pień jest brany z `promien` i `wysokosc` wykonawcy wyspy (prosty walec): krzywych pni i gałęzi skrypt nie zna, skoków między drzewami nie ma. Sprawdzanie: `zwyspa safari:drzewo:<sztuka>:<ile zdjęć>:<co ile s>` → `pilot\dr_<nr>.png`.
- **Busy SCANDAL od GPT** (gałąź `miasto-scandal`, ostatnia zmiana aae0a25a z 05:43; pobrane pilotem `pobierz miasto-scandal scandal` i `scandal-ii`, obejrzane w Blenderze, nie w Unity): SCANDAL VIP Sport 6,39 × 2,62 (z lusterkami) × 2,53 m, 536 878 trójkątów, 51 materiałów; SCANDAL II 6,42 × 2,62 × 2,28 m, 571 585 trójkątów, 56 materiałów. Koła 78 cm stoją na zerze, rozstaw osi 3,83 m, osobne obiekty: 4 koła z hamulcami, drzwi przednie, przesuwne prawe, dwoje tylnych, maska z zawiasem, szyby, kierownica, wskazówki, wycieraczki; jeden klip demonstracyjny 286 klatek. Uwagi: napis z tyłu czyta się „SCAN DAL” (przerwa na styku drzwi); brak poziomów LOD (pół miliona trójkątów nadaje się na auto gracza, nie do ruchu ulicznego); brak punktów na wydech i lampy (dym i światła trzeba dorobić w grze); dźwięk silnika to własna synteza GPT, nie nagranie (`ATTRIBUTION_V8.txt`). Do gry jeszcze niewstawione.
- **Małpa na pniu sprawdzona w Unity** (06:22–06:38, paczki 2239–2241). Pierwsze dwie próby nieudane: (1) małpa nie zdążyła dojść do pnia, (2) wskakiwała i po 1–2 s schodziła, bo `Stado` brało małpę na pniu za uwięzioną w przeszkodzie i kazało jej wyjść (`Uwiezlo`). Poprawka: `Zwierze.SamoSteruje` (stado nie rozsuwa i nie „ratuje” sztuki na pniu), na pniu przy zagrożeniu rozkazy stada są pomijane, mózg czeka do zejścia. Po poprawce ślad z gry (`zwyspa malpy`, 06:37:46): 6 z 11 małp na pniach, wysokości 2,7–8,5 m, przenoszą się wyżej i niżej, schodzą same; pnie o promieniu 0,20–0,78 m.
- **Stanowisko prób** (`zwyspa safari:pien:<promień>:<ile zdjęć>:<co ile s>`): w dżungli trawa i krzaki zasłaniają wszystko, więc na pomoście 7 m przed graczem staje próbny pień (walec) z kopią małpy; ten sam kod co w dżungli. Obejrzane zdjęcia `dr_11…28` (wspinanie, wiszenie, schodzenie, pień 0,24 m): małpa pionowo, przodem do pnia, patrzy w górę, dłonie i stopy na korze, ręce na zmianę, ogon wisi, siatka się nie skręca. Słabsze: tułów trzyma ok. 15 cm od pnia, na grubym pniu ręce szeroko „na żabę”. Wskoku na pień i zeskoku na zdjęciach nie mam (nadpisała je druga próba). Nie ma: siedzenia na gałęzi, skoków między drzewami, krzywych pni.
- Dodany pomiar ślizgu stóp do przeglądu ruchów (`Slizg`, wynik `zwyspa safari:slizg`): jeszcze niewgrany.
- Character Lab 71 (studio postaci właściciela, prywatne repozytorium): brak dostępu, właściciel przekazał wykonawcy prośbę o paczkę (06:39).

### 27.12.2026, 06:53–07:05 — kontrola gałęzi wykonawców: goryl, motory, SCANDAL II R3, studio postaci (Claude, konto 2)
- **Goryl Koro V4** (gałąź `miasto-koro`, 901c41b8 z 06:10, paczki `koro-v4`, `koro-v2`, `koro-archiwum`): `koro-v4` pobrana pilotem na Shadow (`paczki\koro-v4`), ZIP obejrzany w Blenderze (`narzedzia_blender/koro.py`). `Koro.fbx`: 306 843 trójkąty w 7 siatkach (Black, Coat, Gloss, Hide, Horn, Light, Wet), kolor w wierzchołkach `Pigment` razy `Koro_Albedo.png`, szkielet 41 kości (w tym 16 palców), 11 klipów 24 kl/s w miejscu: Idle 4,0 s, Alert 1,0, Walk 1,25, Charge 0,58, Climb 1,33, Descend 1,33, Watch 3,0 (na pniu), Smash 1,0, RendThrow 1,58, Roar 3,25, Display 3,08. Wysokość 2,91 m na czterech, 3,87 m w ryku, szerokość 2,5 m. Klatki kluczowe wyglądają dobrze (chód na kłykciach, szarża, objęcie pnia, chwyt z wyrzutem, bicie w pierś). W Unity jeszcze nie sprawdzony. Odgłosy są generowane (pisze to sam wykonawca): do gry potrzebne prawdziwe nagrania. `Koro.shader` jest próbny: przed wstawieniem sprawdzić w URP. Nie wstawiać na wyspę przed jaskinią (zlecenie właściciela z 05:54).
- **Motocykle** (gałąź `codex/motocykle-windows-20261227`, fd17e528 z 06:40, `Handoff/Motocykle_Windows`): VAREL R4 (sportowy V4, 271 981 trójkątów, 2,07 m), KORVEN C19 (chopper), ARVEX T3 900 (nowy kokpit R2 do akceptacji), VELTOR V2 1100. Obejrzane tylko zdjęcia wykonawcy; modeli nie otwierałem. Wykonawca nie kompilował w Unity 6. **Leżą jawnie w publicznym repozytorium** (FBX, tekstury, WAV, zdjęcia), wbrew zasadzie właściciela: zgłoszone właścicielowi, niczego nie ruszam.
- **SCANDAL II R3** (a9a37ad4 z 06:27): cieńsze lusterka, widok kierowcy i regulacja. Nie pobrane ponownie (`pobierz` nie nadpisuje istniejącego folderu: do poprawienia).
- **BRAXHORN Character Lab 71** (gałąź `character-lab`, 17455092 z 06:54, paczka `character-lab`, 182 części, 273 MB, 167 plików): pobieranie pilotem od 07:00. Samodzielny edytor postaci poza Unity: `START.cmd` uruchamia lokalny serwer `127.0.0.1:41771` i przeglądarkę.
- **Character Lab 71 obejrzany i uruchomiony** (07:03–07:08; u mnie w przeglądarce bez okna, na Shadow leży w `paczki\character-lab`, jeszcze tam nieuruchamiany): suma danych zgodna, zero błędów w konsoli, nic nie łączy się z internetem. Baza: jeden mężczyzna atleta, 37 017 trójkątów, szkielet 65 kości z nazwami Mixamo, 43 morfy (16 sylwetki, 23 twarzy, 4 mimiki); wzrost 160–205 cm, wiek, siwizna, 6 pozycji fryzur, 6 zarostu, 5 odcieni skóry; 76 plików ubrań i dodatków (część z własnym szkieletem), 76 animacji (pliki FBX właściciela). **Czego nie ma:** (1) sylwetka działa tylko w górę od atlety (suwaki 0–100), więc szczupłej osoby nie da się zrobić; (2) nie ma ciała kobiety (Monika, Aneta odpadają); (3) zapis tylko jako JSON z ustawieniami, bez GLB: do gry potrzebny import profilu po stronie Unity; (4) jedna baza twarzy: suwaki nie dadzą twarzy znajomego 1:1.

### 27.12.2026, 07:10–07:15 — dostęp wykonawców do studia postaci (Claude, konto 2; polecenie właściciela „daj im dostęp”)
- Studio zaszyfrowane jeszcze raz, dla wykonawców: gałąź `character-lab-wykonawcy` (7 części, 276 MB, 1188 plików). Każdy czat robi własny klucz i wypycha tylko część publiczną do `studio/klucze/`; konto 2 dopisuje mu `studio/dostep/<czat>.json` (kontrola co pół godziny). Bez haseł w czatach i w repozytorium.
- Sprawdzone od początku do końca kluczem próbnym (usunięty): pobranie, otwarcie, pliki identyczne z oryginałem, zdjęcie postaci bez okna. Żaden wykonawca jeszcze klucza nie wypchnął.

### 27.12.2026, 12:33 — salon SCANDAL: szukanie miejsca (Claude, konto 2)
- Shadow był odłączony do 12:52. Po podłączeniu otwarte Unity (Keep Backups) i pobrana paczka `scandal-salon-r2`: GLB 402 MB, 5,84 mln trójkątów z wystąpieniami, 39 tekstur 4096, 113 materiałów, posadzka parteru 16,52 × 12,22 m. Obejrzane dwa zdjęcia wykonawcy; w Unity jeszcze nie importowany. Przed wstawieniem: odchudzić (LOD, tekstury 2K, vany jako wspólna siatka).
- Miejsce policzone z planu R1 (`plan_ustawienia.json`, `SPIS.csv`): `laka_przy_Sportowej`, 68 × 86 m, 329 m od Starego Rynku i 432 m od marketu na Bartodziejach. Do usunięcia albo przesunięcia ok. 38 drzew; róg `budynek_osiedle_117` (59 × 25 m) zachodzi na zachodni brzeg. Na Starym Rynku zabudowa jest zbyt gęsta. Dojazdu i wysokości terenu w Unity nie sprawdzałem.
- Doszło też: SCANDAL S8 R3 (biały bus), motocykle: siedem sztuk i próba jazdy, VYRE N32 R1 do oceny, sześć drzew sawanny od wykonawcy wyspy, paczki publiczności 03 i 05. Nic z tego jeszcze nie pobrane. Kluczy wykonawców do studia postaci brak.

### 28.12.2026 — dostęp do Character Lab 71 dla zespołu Claude (ChatGPT Work)

- [Character Lab 71 dla wykonawców Claude](https://github.com/wawerpatryk89-sketch/braxhorn-city/tree/character-lab-claude) zawiera kompletny edytor, sklepik, garderobę z 76 modelami, ruchy i kod źródłowy. Paczka jest zamknięta, a przydziały obejmują wszystkie kategorie. Poprzednie gałęzie i przydział do starszej paczki pozostały dostępne.
- Sprawdzono lokalne otwarcie, dodanie kolejnego odbiorcy oraz porównanie wszystkich 1 258 plików po rozpakowaniu. Testowano na kluczach próbnych. Nie uruchamiano Unity ani Shadow. Rejestracja nowych czatów jest opisana w README gałęzi `character-lab-claude`.

### 28.12.2026, 20:20 — KOŃCZĘ, przekazanie do nowego czatu (Claude, konto 2)
- Właściciel przerwał pracę o 20:14: gra się psuje, zmienia czat. Pełny stan i lista napraw: `PRZEKAZANIE.md`, rozdział „Stan 28.12.2026, 20:20”.
- Wgrane dziś i nieprzyjęte: wnętrza przystani z ludźmi, drogowskazy, wzgórze nad legowiskiem, liny, skoki. Przeskok przez przeszkody w próbie nie zadziałał.
- Moje błędy: za mocne lampy we wnętrzach, postacie wstawione bez pokazania, kilka dużych rzeczy naraz bez obejrzenia, pomiar zwierząt, który nie pokazał tego, co widać na jego filmach.
- Kolejka pilota skończona na 2382, następny numer 2383. Nic mojego nie jest zaplanowane na później.

### 29.12.2026, 00:10–02:20 — obraz, woda, wyspa z góry, Rynek (Claude, konto 2)
- **Właściciel o 01:35–01:48:** kończę z animacjami po stronie Claude, przejmuje je GPT (punkt 449). Claude robi obraz całej gry, wodę i wyspę, potem miasto do końca. O 02:10: charaktery zwierząt od GPT wejdą dopiero razem z animacjami.
- **Obraz:** jasność liczona z całego kadru i ograniczona przez jego najjaśniejsze miejsca (`Oko.compute`, `BraxOkoMM`), wyostrzanie (`Ostrosc.shader`), kontrast i nasycenie w profilach zapisane. Na 22 zdjęciach wyspy przepalonych pikseli ok. 0,03 %.
- **Woda:** rzeki i jeziora (`WyspaWoda.shader`), morze wokół całej wyspy z policzonych fal (`ChampionsMorze.shader`, `Fale.compute`), woda przy plaży dopasowana barwą, szew i ciemne plamy usunięte (`Woda.shader`). Jedna wersja wywaliła kompilator (różowe morze, 02:09), poprawiona i sprawdzona o 02:10.
- **Przelot:** `zwyspa przelot` i `zwyspa przelot:plik.txt` ustawiają samą kamerę w punktach z `pilot\przelot.txt` i zapisują `prz_NAZWA.jpg`. Tak sprawdzać wyspę z góry i w deszczu.
- **Miasto:** nowa wersja Rynku i Bartodziejów (realizm, wersja 2) w projekcie, 15 drzew w donicach. Ławki: 21 źle stojących policzonych, przestawia je `BraxR1Lawki` przy `r1 scena`.
- **Wgrane, a nieobejrzane w ruchu:** wysiadanie kwadratem z zaklinowanego jeepa, odsuwanie od poręczy, spokojne strefy zwierząt, napis o nurkowaniu, otwarte poręcze wieży.
- **Mój błąd:** o 01:53 gra zatrzymała mu się bez uprzedzenia, bo stare polecenie zostało w kolejce. Nowe polecenie w kolejce nie odwołuje poprzedniego.
- **02:15–02:26:** ławki wgrane do sceny (19 przestawionych, 2 usunięte). Rynek i Bartodzieje obejrzane z nowym obrazem: przepalonych pikseli 0,1–0,2 %. Nowe miejsca krokodyli i rekinów oraz poprawka koron drzew są w kodzie, w grze jeszcze nie. **KOŃCZĘ na Shadow:** gra zatrzymana, sceny zapisane, kolejka pusta, następny numer 2469.

### 29.12.2026, 14:13–14:30 — start dnia (Claude, konto 2)
- **Wgrane:** paczka z nocy, `zwyspa zwierzeta` i `zwyspa gady` (krokodyle w trzech miejscach, pięć rekinów).
- **Cień pod drzewami** rozjaśniony według zdjęć właściciela: `Gora` 2,7 zamiast 1,15. Obejrzane w dwóch miejscach dżungli i na pomoście.
- **Napisane, niewgrane:** łódki do pływania, ryby. **O 14:30 gra stoi na pomoście wyspy i właściciel wchodzi. Ostatni numer pilota 2472.**

### 29.12.2026, 14:30–15:06, konto 2
- **Obejrzane w grze (14:50):** pas strzechy wiszący nad pomostem statków usunięty, cztery wiaty mają własne dachy (`zwyspa wiaty`); chmury bez ziarna (`chmury.png` odszumione, kopia wejściowa u wykonawcy).
- **Stopy Braxa:** `zwyspa stopyspis` mierzy, `zwyspa stopy` naprawia. Idle: zawracanie stóp 20/s → 0. Kopia klipu w `BRAXHORN\Kopie\ruch_braxa`. Punch, Kick, Jump jeszcze drżą.
- **Wgrane, w grze nieobejrzane:** wiatr narastający przed ulewą, zwierzęta tylko na ziemi (bez pomostów i tarasów), łódki, ryby.
- **Telewizor właściciela (Samsung):** ustawiony z nim krok po kroku, wartości w punkcie 464.
- Wyostrzanie w kodzie na 0; w wersji na komputerze jest jeszcze .40, wyłączane na żywo `obraz ostrosc 0`.
- Nowe narzędzia: `zwyspa pomiar nazwa s` (kości Braxa co klatkę do csv), `zwyspa seria nazwa n` (kolejne klatki png). Ostatni numer pilota 2482.

### 29.12.2026, 15:06–15:45, konto 2
- **Smugi za rogami:** przyczyna zmierzona podglądem ruchu na ekranie (nasze shadery bez przebiegu „MotionVectors”), naprawione i obejrzane 15:32.
- **Tygrysy:** nowe klipy i pełny charakter napisane, szczegóły w punkcie 469. Czekają na wgranie i obejrzenie.
- **15:33–15:41 Shadow się zrestartował** w trakcie zatrzymywania gry. Unity otwarte od nowa 15:42, kopie sceny po awarii zachowane w `Assets/_Recovery` (do przejrzenia, nic nie kasować bez sprawdzenia).
- Nowe polecenia pilota: `ekranpc` (wypisuje rozdzielczości, zmienia tylko z liczbami), `obraz dlss N`, `obraz dlsstryb N`, `obraz brzeg 0/1`. Ostatni numer pilota 2494.

### 29.12.2026, 15:45–16:30, konto 2
- ZACZYNAM: klatki („mało klatek”, 15:59), liście mają się ruszać (16:00), napis BRAXHORN ISLAND z pomostu (15:57).
- **Klatki, pomiar karty przy przystani (45 ms, 22 kl./s):** rośliny w obrazie 13 ms, w przebiegu głębi 6 ms, w cieniach 8 ms. Budynki, teren i zwierzęta razem około 6 ms. Niższa rozdzielczość daje tylko 4 ms, a dalsze rośliny z mniejszą liczbą trójkątów 6 ms, ale właściciel od razu zobaczył gorszy obraz (16:02), więc obu dróg nie używać.
- **Napisane:** zasłonięty listek nie liczy światła (`RZasloniete`), roślina spoza części mapy cienia odpada, dokładny cień bliżej (`SZCZEGOL_CIEN .4`), liście ruszają się do 30 m i mówią wygładzaniu, dokąd się ruszyły (`RuchBlisko 31`), napis z daleka ma czarne odstępy między literami, z bliska logo bez zmian (`BraxNapisDal`, polecenie `zwyspa napisdal`).
- Przełączniki do pomiaru w grze: `zwyspa t-ros0/1` (rośliny), `t-cien0/1` (ich cienie), `t-zw0/1` (zwierzęta), `rosl:glebia 0/1`, `rosl:ruch m`.
- **Obejrzane w grze:** napis BRAXHORN ISLAND z pomostu (16:24, litery osobno, tło czarne); obraz w pełnej rozdzielczości ostry (16:15, 16:18).
- **Klatki, przed i po (karta, kamera gracza):** molo 37,5 → 32,4 ms, klatek 16% więcej; domek nad przystanią 42 → 35 ms, klatek tylko 5% więcej (22 → 23–24). Za mało, praca trwa, punkt 473.
- **Nienaprawione:** tygrysy przy przystani (punkt 476).
- KOŃCZĘ 16:30: gra zatrzymana czysto 16:26, wszystko wgrane i wypchnięte. Ostatni numer pilota 2518. Następny krok: klatki (473), potem 476.

### 29.12.2026, 17:00–…, konto 2
- ZACZYNAM: wyspa odłożona (17:17), teraz miasto: park wieżowców w pustym kwartale obok areny (plan x 84–384, z 664–921).
- **Wyspa, dokończone i wgrane przed odłożeniem:** odrzucanie zasłoniętych liści, lżejsze siatki roślin, tygrysy w głębi wyspy (dziennik gry 17:26: żadnego w spokojnej strefie), 24 leżaki i wieżyczka przeniesione z lasu na plażę, dwa nakładające się morza przy brzegu. **Nieobejrzane w grze:** leżaki i woda przy brzegu. Klatek 32–33 przy domku nad przystanią (cel 50, ogranicza procesor).
- **Park wieżowców:** osobna scena `Assets/R1/R1_Wieze.unity` z 15 wież i muzeum (`r1 wieze-scena`, plan w `pilot/wieze_plan.txt`). Pierwsze zdjęcia 17:39: układ dobry, jedna biała wieża z 300 j. traci ściany. Poprawka napisana (`Sciany`, `Dalej` w `BraxMiastoR1.cs`), **niesprawdzona**.
- **Ziemia parku:** `BraxParkWiez.cs` czyta `pilot/park.json` (liczy go `unity-tools/mistrzowie/park_wiezowcow.py`): alejki, krawężniki, plac w kręgi i 12 promieni jak przy Lincoln Center, 105 ławek, 79 lamp, 29 słupków, około 1060 drzew i krzewów z modeli Starego Rynku. **Napisane, skompilowane 17:53, sceny jeszcze nie widziałem.**
- **Fontanna w parku** (właściciel 17:44–17:48): podstawa według prawdziwej Revson Fountain w Nowym Jorku (pierścień 11,6 m), woda według jego filmu: program zaworów i kolorów odczytany z klatek, 40 s. Shadery `Windows/Fontanna/`. **Nieobejrzana.**
- Shadow wyłączył się około 17:55 w trakcie budowania sceny; właściciel włącza go od nowa.
- **18:22–18:41 park w grze** (scena doczytywana do miasta): kostka czysta, trawa nie wchodzi na chodniki (`BraxMaskaTrawy`), siłownia w wieży ATLANTA dostała szklane ściany, muzeum kamienny parter (nieobejrzany). Właściciel zobaczył 9–10 klatek i zamglony obraz: „prędzej miałem ponad 50 klatek”, „ma wszystko śmigać tak samo”. **Mój błąd: park poszedł prosto do działającego miasta.** Obietnica: wraca dopiero, gdy miasto z nim ma tyle samo klatek co bez niego.
- **Park wyłączony**: plik `pilot/bez_dzielnic.txt` z `1` (czyta go `BraxDzielniceMM`).
- **18:53–19:07 pomiar miasta BEZ parku:** na starcie 32 klatki, na placu parku 37 (z parkiem było 28–29). Po obróceniu kamery padem na miasto **10**: zlecanie rysowania rośnie z 7 do 59 ms, karta z 21 do 55 ms. Widać to też 28.12 i 27.12 (7–16 klatek), więc to stara wada miasta, a nie sam park. Ślad w dzienniku gry: „Ran out of Graphics Ring Buffer space” dokładnie w chwili, gdy klatki spadają.
- Pamięć: karta 17,6 GB zajęte z 15,1; siatki 5,3 GB, tekstury 7,4 GB. Komputer ma 16 GB RAM. Po zbudowaniu sceny zawsze `restart` przed graniem.
- Nowe polecenia: `pamiec` (co zajmuje pamięć → `pamiec.txt`), `komputer` (liczniki Windows → `komputer.txt`), `ile` (po kolei wyłącza jedną rzecz i mierzy → `ile.txt`; obraz mruga, uprzedzić właściciela), `ile kierunki`, `ile kto` (co jest w kadrze → `ile_kto.txt`), `ile spis`.

### 30.12.2026, 20:30, Claude (scenariusz i podziemia)
- Scenariusz całej gry oddany: gałąź `miasto-scenariusz`, zamknięta paczka `scenariusz-r1`, ogłoszenie na tablicy. Sam tekst, w Unity nic nie robiłem.
- Na Shadow nie wchodziłem. Projektu ani scen nie ruszałem.

### 30.12.2026, 21:20, Claude (scenariusz i podziemia)
- Paczka ze scenariuszem w wersji 3: `scenariusz-r3` na gałęzi `miasto-scenariusz`, starsze usunięte z gałęzi. Poprawki po uwagach właściciela. Na Shadow nie wchodziłem.

### 30.12.2026, 21:50, Claude (scenariusz i podziemia)
- `scenariusz-r4`: dopisany rozdział o lidze, trzy filmy i dział `liga` w `MISJE.json`. Cały tekst przeczytany jeszcze raz i porównany z `plan.txt`, `BraxLigaMM.cs` i `charaktery.json`. W Unity nic nie uruchamiałem.

### 30.12.2026, 23:14, Claude (scenariusz i podziemia)
- `scenariusz-r5`: sprawdzony jeszcze raz początek gry, trzy drobne poprawki w tekście. Właściciel kazał zapisać. W Unity nic nie uruchamiałem.
