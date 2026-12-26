# Następna aktualizacja wersji Windows

Lista rzeczy uzgodnionych z właścicielem. Sam zapis tego pliku niczego nie uruchamia.

1. **Nowe fale przy brzegu: zaakceptowane 24.12.2026 o 18:26** („Ok akceptacja zapisz do następnej aktualizacji”).
   - Wzór: katalog `fale/` (ruch wody, piana, krople, cieniowanie), obrazy `fale/wzor/`, film na stronie „Fale na plaży” (https://claude.ai/artifact/R17EQ9xsBXVKsat8yUGDDU, wersja 1798132424-4249).
   - Co właściciel zaakceptował: gładka zielona fala, piana tylko jako postrzępiona linia na grzbiecie, odbicie nieba, fala wbiega na piasek cienką warstwą, zostawia koronkę piany i mokry ślad, cofa się.
   - Czego nie chce: biały walec na całą szerokość, białe łaty albo paski od góry do dołu fali, kwadraty i piksele, wielokątna piana.
   - Kolor wody w grze zostaje.
   - Do zrobienia: przenieść na kartę graficzną w Unity (Braxhorn/ChampionsMorze, 1 m = 2,589 jednostki). Tylko Windows.
2. Taksówka na padzie (dziś tylko klawisz T).
3. Nowa galeria główna z obsługą: gałąź `claude/mm-windows-nastepna-20261223`, wymaga ponownego zbudowania miasta.

## Zgłoszenia właściciela z gry na telewizorze (25.12.2026, wydanie 22, Shadow + pad PS5)

Wszystko do jednej wersji (poza rzeczami wymagającymi przebudowy miasta nie czekamy na nic więcej):

1. **Aquapark**: kanciaste cyprysy, oliwki, agawy i rabaty mają zniknąć (z bliska i z daleka), w ich miejsce naturalne rośliny z jego paczki Flora32; palmy zostają. Przejrzeć resztę aquaparku („dużo braków”).
2. **Wczytywanie**: nic nie może się rysować bliżej niż 100 m (130 j.) od gracza.
3. **Auto szarpie** przy szybkiej jeździe.
4. **Metro**: pociągi mają przyjeżdżać, tablica z minutami na peronie.
5. **Migotanie**: ma zniknąć w całym mieście (komisariat X400, siłownia Braxhorn od ulicy – film IMG_5207).
6. **Rozmowy** z wyborem odpowiedzi zamiast samych dymków.
7. **Pad PlayStation**: kwadrat, krzyżyk, kółko, trójkąt zamiast liter Xbox.
8. **Obraz przeostrzony** (czarne obwódki): czeka na próbę z ostrością telewizora i ŚREDNIĄ.
9. **Najwyższa grafika** ponad WYSOKĄ dla mocnych kart.
10. Komunikat „previous start failed” po zwykłym zamknięciu gry: usunąć na PC.
11. **Salon, konfigurator**: hokery stoją oparciem do lady; nie ma obsługi (sprzedawca z rozmową).
12. **Salon, konfigurator**: podgląd auta postrzępiony (768 pikseli, bez wygładzania); felgi czarne w miniaturach i na ścianie felg obok.
13. **Auto (żółty S62 i pozostałe)**: kierowca siedzi źle, nogi wystają dołem; otwieranie drzwi, wsiadanie i wysiadanie do poprawy.
14. **Przed siłownią Braxhorn**: palma zasłania posąg byka; trawa nierówna, krawędzie poszarpane.
15. **Siłownia**: ćwiczenia powykręcane (ruch liczony z kodu). Na obozie (gałąź `claude/oboz-premium-20261218`, klipy `OBOZ_WYCISKANIE`, `OBOZ_HANTLE`, `OBOZ_BRZUSZKI`, `OBOZ_KETTLEBELL`, `OBOZ_ROWER`, `OBOZ_PORECZE`… z paczki prywatnej, odtwarza `BraxObozRuchStanowiska`) były dobre: przenieść je tutaj.
16. **Rozmowy**: gotowy wzór kolejki rozmów jest w obozie (`BraxObozRozmowy`), dołożyć wybór odpowiedzi.
17. **Mural za ladą NUTRITION** miga: leży w płaszczyźnie kafelków. W sklepie nie ma obsługi.
18. **Pusty teren** między aquaparkiem a PULS (x 560–760, z 75–330): w planie tylko kawiarnia parkowa K12. Propozycja: park z fontanną, kawiarnią i ścieżkami (czeka na jego decyzję).
19. **Budynki wyglądają gorzej, niż powinny**: z bliska widać uproszczone kopie „z daleka” (limit pamięci dzielnic).
20. **Najwyższa grafika**: poziom ULTRA („Rób detale jak najwyższą grafikę”).
21. **Walki**: ćwiczący w ringu (`BraxZajecia.Sparing`) stoją 2 m od siebie i biją powietrze; ciała wtapiają się w ziemię. Od nowa: podejście na dystans, kontakt, blok, unik, reakcja, upadek na macie; ring, liga, ulica. Sprawdzić na nagraniu przed wydaniem.
22. **Holownik** ma pracować: zbiera źle zaparkowane auta na parking policyjny, mandat 20 000 zł, odbiór za opłatą.

## NOWA ZASADA WŁAŚCICIELA (25.12.2026, 20:11): BEZ BUILDÓW, PRACA W UNITY

„Pracujemy tylko przez Unity… Bez żadnych buildów, pracujemy pod Unity i tam sprawdzamy grę.” „Na razie nic nie budujemy, tylko poprawiamy.”
Dawna zgoda na samodzielne uruchamianie buildów Windowsa jest nieaktualna. Każda poprawka ma być zobaczona w ruchu (Play) na komputerze właściciela (Shadow). Unity projektu: 6000.0.85f2.

## Dalsze zgłoszenia (25.12, wieczór)

23. **Napisy globalnie**: Arena 2 (poszarpane litery, byk na szarym prostokącie), wszystkie szyldy w mieście; flagi CHAMPION ARENA od tyłu mają lustrzany napis.
24. **Plan dnia i misje**: gracz nic nie widzi. Są pod WSTECZ/SHARE → L1/R1 (dziennik ligi, program dnia), ale gra o tym nie mówi. Pokazywać zadanie na ekranie i pierwszą misję od razu.
25. **Stacja paliw**: jego pracownik (Z330 V5: `Tankowanie.glb`, klip obsługi 18 s, `Sklep.glb`, głosy zmian) rusza tylko przy dystrybutorze 3 (`Tankowanie_03`) i tylko po starcie tankowania. Na stacji stoją zamiast tego moi mieszkańcy z `plan_dnia.py` (jeden z zepsutą teksturą w paski). Usunąć ich stamtąd, jego pracownik ma obsługiwać wszystkie dystrybutory, sklep i kawę.
26. **Ludzie w powietrzu** (IMG_5229): sylwetki mieszkańców idą po niebie.
27. **Samolot z banerem** (IMG_5216): baner przyklejony do ogona, ma lecieć za samolotem na lince. Auto rwie obraz także przy 53–60 kl./s, więc przyczyną nie jest sama płynność.
28. **Kasyno Wawer** (IMG_5218, 5221–5224): napisy gry nachodzą na napisy automatu (WAWER/Aurum 55, WYPŁATA, żetony, gotówka); Aurum 55 ma prymitywne bębny z rozciągniętymi literami; APEX 16 używa tylko środka ekranu; River Six: karty są tekstem, panel zasłania stół; Grand Derby: konie ledwo widać, pasek postępu przechodzi przez nazwy.
29. **Noc**: palmy mają białe obwódki, trawa i postać są jednolicie szaroniebieskie.
30. **Ludzi na mieście 2–3 razy więcej.**
31. **Noc od nowa** (25.12, 20:15): nie ma księżyca, wszystko szare, brak oświetlenia; samochody bez świateł, budynki się nie świecą; światła zapalają się dopiero tuż przed graczem. Ma być: widoczny księżyc i jego światło, latarnie palące się w całym mieście z daleka, reflektory i tylne światła aut (gracza i mieszkańców), świecące okna, neony i szyldy. „To nie jest gra na telefon.”

## KOLEJNOŚĆ WŁAŚCICIELA (25.12, 20:41)

1. Migotanie. 2. Kolory (w dzień i szczególnie w nocy). 3. Noc: księżyc, oświetlenie (p. 31). 4. Chmury mają się poruszać. 5. Załamanie pogody: deszcz, ostry wiatr; na próbę często, później rzadziej. 6. Potem postacie.

Dopisane 25.12, 20:41–20:43:

32. **Brax jest szary**, postacie zdeformowane: sprawdzić każdą w Unity z bliska i w ruchu; potem więcej postaci.
33. **Interfejs od nowa** („petarda”); ekran startowy jest dobry i jest wzorem. **Dziennik osobno w menu**: plan dnia, misje, terminy i miejsca ligi, przygotowania, trasa.
34. **Misje** (np. umówić się z ekipą na ustawkę).
35. **Aquapark premium** (razem z p. 1).
36. **Wnętrza dużych obiektów** nie mogą być z daleka puste.
37. **Światła** nie mogą zapalać się przed graczem (razem z p. 31).
38. **Czarny Mustang**: usunąć z gry.
39. **Ludzie w powietrzu nad morzem** (razem z p. 26): każdy na ziemi albo w wodzie.
40. **Siłownia na animacjach z obozu** (drążek, ławeczka, wszystkie stanowiska); nic nie zasłania ekranu.
41. **Kasyno w całości**: każda maszyna gra na swoich ładnych obrazkach (bez literek), kolory, napisy nie nachodzą, żaden panel nie zasłania gry.
42. **Auta**: bez szarpania, osobny przycisk driftu (dym spod opon, ślady), trochę mocniejszy skręt przy dużej prędkości, dym z rury.
43. **Myjnia od nowa**: co najmniej 30 s, piana, szczotki, woda, suszenie; auto wyjeżdża czyste; auta z miasta też jeżdżą na myjnię.
44. **Quiz**: prawdziwe pytania jak w teleturniejach, nie o grze.
45. **Autobus jeździ tyłem** (błąd); metro: ma być widać i słychać (razem z p. o metrze).
46. **Dźwięki** w całym mieście. **Rozmowy głosem, bez dymków**: bar, kasyno, ulica; gracz wybiera odpowiedź, Brax mówi.
47. **Ludzi 3 razy więcej** na mieście (zamiast 2–3×).
48. **Bójka na ulicy**: gracz i przeciwnik lądują pod ziemią; całość od nowa (stopy na podłożu, dystans, trafienia, upadki).
49. **Jeden system walki** dla ulicy, szkółki MMA, salek bokserskich i ringów: teraz gracz zapada się pod ziemię i z nikim nie da się zawalczyć. Wyzwanie na sparing w każdej sali.
50. **Konkretny plan dnia i misje**: sparing z daną osobą w danej sali, awanturnik na mieście do uspokojenia, ustawka z ekipą, ochrona klubu, odzyskanie długu, pomoc młodemu przed walką; każda z rozmową, celem na mapie i nagrodą.
51. **Liga: walka co 2 dni gry** (ustalone), przypomnienie i trasa.
52. **Dzień ligowy widać w mieście**: zapowiedzi i transmisja na telebimach i telewizorach, kolejki przed areną, pełne trybuny, sędzia, oprawa jak w filmie.
53. **Dyskoteka**: 10 razy więcej ludzi, głośna muzyka.
54. **Plaża**: głośna muzyka, normalny taniec, dużo więcej plażowiczów w strojach kąpielowych (postacie Microsoft Rocketbox, wcześniej na wyspie R1).

55. **Wiadukt na promenadzie** stoi na przejściu i brzydko wygląda: przesunąć albo zamienić na lekką kładkę; pokazać dwie wersje w Unity.
56. **Muzyka ekranu startowego** od właściciela („Championship Ready”, wycięta, pętla 2,9–23,6 s).
57. **Wiatr**: palmy, drzewa, krzewy, trawa i flagi gną się razem z deszczem.
58. **Kładka na promenadzie**: zamiast schodów łagodny półłuk (wejście po łuku, środek prosty, zejście po łuku), przesunięta z przejścia w stronę zieleni przy domkach.
59. **Ekran USTAWIENIA** premium w stylu ekranu startowego (ten sam obraz, zakładki, pad).
60. **Policja**: przyjeżdża do bójek i innych akcji, pościg pieszo i radiowozem na sygnale, strzela, gdy trzeba, po złapaniu kajdanki.
61. **Postacie „powykręcane”, słaba jakość, nie jego**: właściciel wybiera z arkusza 129 postaci, które zostają; reszta na jego własnych modelach.
62. **Auto bez kierowcy** jeździ po mieście (nazwa niejasna w wiadomości): w każdym jadącym aucie ma siedzieć kierowca.
63. **Domy (wille) bez tekstur**: na zdjęciu 21:39 gładkie, miętowe ściany; miały mieć tekstury.
64. **Po każdej zmianie** napisać właścicielowi, gdzie wejść w Unity i co kliknąć, żeby to sprawdził.
65. **Usunąć z gry postacie z popsutymi teksturami** (arkusz 21:41): 75 autobus, 86 marek, 87 olek, 88 filip, 89 igor, 92 kacper, 93 dawid, 115 karol (modele ms_male_adult_14, ms_sports_male_01, ms_male_adult_10). Kierowca autobusu: inna postać.
66. **Wszystkie postacie właściciela (ok. 120 z ligą) wchodzą do gry**; każda: gruby charakter, konkretny harmonogram dnia, praca, znajomi, auto, gdy trzeba. Porównać paczki właściciela z obsadą miasta i pokazać braki.
67. **Logika**: stroje kąpielowe tylko plaża, basen, aquapark; na mieście ubrani; pracownicy w pracy w godzinach pracy.
68. **Policjanci też rozmawiają głosem**, bez dymków; gracz odpowiada, Brax mówi.
69. **Wycieczkowce** bez tekstur w środku: przywrócić (razem z domami, p. 63).
70. **Wyspy** za blisko plaży: odsunąć od brzegu i od siebie 2–3 razy dalej (niektóre 3 razy).
71. **Wychodzenie z wody**: basen, jacht, wszędzie: złapanie krawędzi i podciągnięcie albo drabinka (animacja była już zrobiona); teraz z basenu nie da się wyjść.
72. **Android wstrzymany** (decyzja właściciela 25.12, 21:46): tylko Windows, najwyższa grafika; Android później z tego.
73. **Skok Braxa w biegu** (25.12, 21:53): biegnie, skacze naturalnie i płynnie biegnie dalej. Dziś jest jeden klip „Jump” (skok z miejsca) na stanie i na bieg. Zrobić w Unity: osobny klip skoku z biegu, dopasowane wybicie i lądowanie do kroku, obejrzeć z boku w ruchu, na stojąco, w marszu i w biegu.
74. **Podział pracy** (25.12, 21:52): animacje i wszystko, co widać, robimy w Unity; kod tylko do drobiazgów, które same się dzieją (burza, deszcz, wiatr, fale, przyciski). Po każdej rzeczy powiedzieć, gdzie wejść w Unity.
75. **Konfigurator aut** (25.12, 21:54): felgi mają wyglądać normalnie i ładnie (prawdziwy kształt, metal, opona, hamulec, dobrze osadzone w nadkolu), cały ekran poprawić; ktoś ma tam siedzieć, prawdziwy człowiek (za kierownicą pokazywanego auta, a w salonie sprzedawca przy biurku). Robić w Unity, obejrzeć z bliska każdą felgę na każdym aucie.
76. **Auto Braxhorn, czarny klin** (25.12, 21:58, zdjęcie spod Galerii Głównej): wszystko, co w modelu jest osobną częścią, ma działać: reflektory podnoszą się do góry (przy włączaniu świateł i po zmroku), tylna klapa się otwiera, tak samo drzwi i reszta ruchomych części. Najpierw rozebrać oryginalny model w Unity i spisać części. Na tym samym zdjęciu widać: auto stoi krzywo, tył w powietrzu, cień oderwany od kół; koła wystają z nadkoli; opony i lakier czarne bez faktury; białe, poszarpane krawędzie; 26 kl./s; techniczne napisy na górze ekranu (kl./s, pamięć, „TEST · BEZ OPŁAT”) do usunięcia; napis „WYSIĄDŹ” zachodzi na auto.
77. **Limuzyna** (25.12, 22:00): zostaje jedna, czysta i zadbana; drugą, brudną, usunąć. Kierowca naprawdę jeździ po mieście i wozi ludzi: mieszkańcy zamawiają, wsiadają, jadą, wysiadają. Gracz też może z niej korzystać. Łatwe wejście: widoczne miejsce, podpis, jeden przycisk, otwierane drzwi. W środku można włączyć muzykę; wszystko w środku ma działać (światła, szyby, barek, wybór celu).
78. **Ekrany uruchamiania i wczytywania** (25.12, 22:22): stare są brzydkie, zrobić w stylu ekranu startowego, razem z ustawieniami (punkt 59). Projekt w `BRAXHORN\interfejs\ekrany_projekt.jpg`.
79. **Komentator na torze kładów** (25.12, 22:24): słychać go w mieście, za daleko. Ma być słyszalny tylko na torze i tuż przy nim, cichnąć z odległością (dźwięk 3D: zasięg i krzywa głośności ustawione w Unity na źródle dźwięku), a w mieście cisza. Sprawdzić, chodząc od toru w stronę miasta.
80. **Billboard/telebim na torze kładów** (25.12, 22:24): ma cały czas pokazywać na żywo jadących zawodników; teraz chyba nie działa, jak powinien. Sprawdzić kamerę i ekran w Play, z trybun i z drogi.
81. **Sparing w klatce albo na ringu** (25.12, 22:28): w Akademii MMA, Sali Bokserskiej i innych salkach po zaproszeniu na sparing gracz i przeciwnik idą razem do klatki albo na ring (co w danej sali jest), wchodzą do środka, ustawiają się naprzeciw siebie i dopiero wtedy zaczynają. Nigdy na środku sali ani w innym przypadkowym miejscu. Zajęty ring: czekają obok na swoją kolej. Po walce wychodzą. Tak samo sparingi mieszkańców między sobą. Razem z punktami 48 i 49 (jeden system walki).
82. **Tymon w Akademii MMA** (25.12, 22:28, zdjęcie): wygląda jak dziecko, sięga Braxowi do piersi, a można z nim sparować. Sparingpartnerzy mają być dorosłymi zawodnikami, wzrostem i budową pasującymi do Braxa. Sprawdzić wszystkich w Akademii i salkach (skala modelu, proporcje, wiek); dziecko nie może być przeciwnikiem w walce: podmienić na dorosłego z postaci właściciela. Na zdjęciu też: rękawica przeciwnika wisi w powietrzu obok ręki, sparing poza klatką (punkt 81).
83. **Walka ligi: gracz nie wie, gdzie i kiedy** (25.12, 22:30): wyskoczyło „dziś walczysz o 20 z Nyxą” i zniknęło; nie wiadomo, na jakiej arenie, i nie ma gdzie tego sprawdzić. Ma być: a) powiadomienie z przeciwnikiem, godziną i nazwą areny, zostaje, dopóki gracz go nie zamknie, z wyborem „Prowadź” i „Dziennik”; b) stały wpis w dzienniku (punkt 33), otwieranym jednym przyciskiem pada i z menu; c) znacznik areny na mapie i trasa; d) przypomnienie 2 godziny i 30 minut przed walką; e) mały stały napis na ekranie w dniu walki. Pilne, robić razem z interfejsem. Dziennik ma być premium, w stylu zaakceptowanych ekranów, i gotowy od pierwszego wejścia do gry (właściciel, 22:30).
84. **Mapa premium** (25.12, 22:31): obecna jest słaba. Zrobić w stylu zaakceptowanych ekranów (`BRAXHORN\interfejs`): prawdziwy, ostry widok miasta z góry (ulice, budynki, plaża, wyspy), czytelne nazwy dzielnic i ikony miejsc, filtry (jedzenie, trening, sklepy, areny, domy), płynne przybliżanie padem i myszą, gracz ze strzałką kierunku, własny znacznik i trasa po ulicach, znacznik dzisiejszej walki i misji. Mała mapka na ekranie gry w tym samym stylu. Otwieranie padem ma być podpowiedziane na ekranie, bo właściciel nie wiedział, którym przyciskiem. Opisy po prawej stronie są za małe, nic nie widać.
85. **Duże litery w całym interfejsie** (25.12, 22:31): właściciel gra na telewizorze z kanapy. Najmniejszy tekst na każdym ekranie (mapa, liga, dziennik, ustawienia, podpowiedzi) co najmniej 32 piksele przy 1920×1080, ważne rzeczy 40 i więcej, mocny kontrast, mało tekstu naraz zamiast ściany drobnych opisów. Sprawdzić z odległości kanapy, a nie przy monitorze.
86. **Najlepsze rzeczy z miasta R1** (25.12, 22:47–22:50): właściciel rezygnuje z R1. Do Miasta Mistrzów na komputer przechodzą: Stary Rynek zrobiony 1 do 1, Bartodzieje **bez tramwaju**, tor żużlowy ze stadionem („podstawa”), dobre wieżowce, muzeum i inne budynki, które są dobre. Tylko najnowsza wersja, jaka powstała (gałąź `claude/miasto-r1-nowe-20261223`, zestawy w `dev/source-assets/r1-blender`). Jak najbardziej realistycznie, układane w Unity z podglądem. Przygotowuje drugi wykonawca: najpierw lista ze zdjęciami do wyboru przez właściciela, potem każdy obiekt osobno (FBX + tekstury PNG, prawdziwe metry), zaszyfrowane jako wydanie `miasto-r1-budynki`. Do projektu na Shadow dopiero po przejściu na Unity 6.7. Poprawia od razu w Blenderze i oddaje gotowe, z teksturami; zaczyna od Rynku, Bartodziejów i toru (22:57). Ustawienie w mieście (23:03): między Miastem Mistrzów a Bydgoszczą odstęp (las i droga przez środek), panorama odsunięta za nowe miasto, wszystko „z głową”. Najpierw plan z góry do akceptacji właściciela.
87. **Kolejność prac od właściciela** (25.12, 23:02–23:10): 1. interfejs z muzyką do akceptacji, 2. morze i pogoda (deszcz, ulewa, wichura) razem z kolorami, kontrastem i nocą, do obejrzenia w grze, potem ustalić, co ile pogoda przychodzi, 3. migotanie w całym mieście, 4. inny wiadukt na promenadzie (punkty 55 i 58), 5. przegląd każdego budynku, 6. kasyno: profesjonalna rozgrywka, 7. postacie i animacje. „Na razie zajmujemy się miastem”, „nawet 1% gówna nie przepuszczę”. Każdą rzecz potwierdza sam w Unity.
88. **Dojazdy do willi bez oświetlenia** (25.12, 23:04): latarnie przy drogach do willi; nic, także światła, nie może się dorysowywać przed graczem (razem z punktami 31 i 37).
89. **Postacie właściciela wyglądają w grze gorzej niż jego pliki** (25.12, 23:08), także Patryk; „ja takich postaci nie przygotowałem”. Wziąć od nowa z jego oryginałów z GitHuba (wydanie „Postacie”, 79 postaci, spis w `postacie_wlasciciela.json`) z ich własnymi animacjami, w pełnej jakości, i porównać z tym, co jest w grze.
90. **Wykręcone ręce w animacjach** (25.12, 23:08): naprawić w Unity na szkielecie postaci, nie kodem.
91. **Około 300 postaci w całej grze** (25.12, 23:08): jego oryginały, do tego postacie Microsoftu, ale bez tych popsutych („potworów”, punkt 65). Reszta to odmiany, które wyglądają jak różni ludzie.
92. **Większe morze i rozsunięte wyspy** (25.12, 23:11; rozwija punkt 70): wyspy dalej od lądu i od siebie, żeby wycieczkowce miały gdzie pływać.
93. **Rejs na wyspę zwierząt** (25.12, 23:11): wycieczkowiec ma pływać w konkretnym celu: na nową wyspę z fajnymi zwierzętami, do zwiedzania, i z powrotem. Zwierzęta może przygotować drugi wykonawca w Blenderze (23:12), wydanie `miasto-zwierzeta`.
94. **Wycieczkowce do sprawdzenia w całości** (25.12, 23:11; razem z punktem 69): brakuje tekstur, chyba nie da się wejść na najwyższy pokład. Sprawdzić każdy pokład, schody, windy i wyjście na dach.
95. **Każda rzecz ma swój dźwięk** (25.12, 23:22; rozwija punkt 46): statek i prom trąbią przy odpływaniu, każde zwierzę ma głos, każdy człowiek mówi, Brax odpowiada głosem, gracz ma możliwość odpowiedzi. Rzecz bez swojego dźwięku nie jest skończona. Rozmowy razem z postaciami, później.
96. **Wyspa zwierząt** (25.12, 23:16–23:21; do punktu 93): duża wyspa, może ją zbudować osobny wykonawca, wydanie `miasto-wyspa-zwierzat`. Mapę powiększamy pod wyspę. Najpierw plan z góry. **Większa wersja (23:37, „ma być na bogato”):** wykonawca robi około 1200 × 900 m (było 800 × 600): góry do około 115 m z jeziorem pod szczytem, trzy wodospady (dwa piętrami z jeziora do jeziora, trzeci z klifu do morza), laguna z kanałami i skalnymi wieżami, sawanna z baobabami i wodopojem z wyspą lwów, pętla i leśne drogi dla jeepa. Po przeliczeniu na skalę gry (1,2944) to około 1550 × 1165 jednostek; tyle miejsca plus woda dla wycieczkowca zostawić w planie z góry. **Wczytywanie (właściciel, 23:37):** wyspa jest osobną sceną; w czasie rejsu miasto znika, a wyspa się wczytuje, w powrotnej drodze odwrotnie. Robić to w tle na pełnym morzu, bez ekranu wczytywania i bez doskakiwania obrazu: statek i gracz zostają, z daleka widać uproszczoną sylwetkę miasta i wyspy, pora dnia i pogoda bez zmian. Wyspa ma leżeć dużo dalej od miasta (23:38), tak żeby miasto całkiem zniknęło za horyzontem, a na miejscu wczytana była sama wyspa. Odległość i długość rejsu pokazać w planie z góry.
97. **Tylko komputer** (25.12, 23:22): „robimy grę pod komputer, nie pod telefon”. Usuwać po kolei hamulce zostawione po wersji na telefon.
98. **Auta: dym i pisk opon** (25.12, 23:23; rozwija punkt 42): dym spod kół przy ruszaniu z piskiem, hamowaniu i w drifcie, ślady gumy na asfalcie, pisk opon zależny od poślizgu. Stan w kodzie: poślizg w `BraxChampionsCar` jest, dymu spod kół, śladów i pisku nie ma; moduł cząsteczek (`com.unity.modules.particlesystem`) jest w projekcie wyłączony jeszcze przez wersję na telefon, na komputerze można go włączyć.
99. **Auta: wszystko działa i jest zadbane** (25.12, 23:23; rozwija punkt 76 na wszystkie auta właściciela): odpalanie i gaszenie silnika, normalne wsiadanie i wysiadanie, otwieranie maski lub klapy z widocznym silnikiem tam, gdzie model ma takie części, każda ruchoma część działa i ma swój dźwięk. „W jak największym detalu, bo nie puszczę”.
100. **Otwieranie drzwi w autach** (25.12, 23:25; razem z punktem 13): „tam jest tragedia”. Sprawdzić w Unity auto po aucie: czy drzwi są osobną częścią, zawias, kąt, szpary, wnętrze za drzwiami.
101. **Tylko auta właściciela** (25.12, 23:25): pracujemy wyłącznie nad jego autami, które mogą wejść do gry. Mustang wypada z gry, nie poprawiać go. Przed usunięciem spisać auta ze zdjęciami i potwierdzić z właścicielem, które zostają.
102. **Auta są na później** (25.12, 23:25): przed rozpoczęciem zapytać właściciela, sam powie, co każde auto ma mieć i co ma robić. Kolejność z punktu 87 bez zmian: teraz interfejs.
103. **Kwadratowe koła do wymiany** (25.12, 23:29): niektóre auta mają kanciaste koła, „masakra”. Spisać w Unity auto po aucie, wymienić całe koła (opona, felga, tarcza, zacisk) na okrągłe, z prawdziwym bieżnikiem i bokiem opony, dobrze osadzone w nadkolu. Nie poprawiać starych.
104. **Salon i konfigurator premium** (25.12, 23:29; rozwija punkty 12 i 75): „strasznie wygląda”, „felgi czarne wszystkie”. Cały salon i ekran od nowa, „jak największe możliwości”. Stan w kodzie: `BraxChampionsKonfigurator` ma sześć zakładek (model, lakier, felgi, rozmiar, zaciski, tablica); 12 wzorów felg robi kod (`BraxChampionsFelgiKod`), materiały są tam srebrne, grafitowe, brązowe i czarne, więc czerń w grze to pewnie brak odbić światła na metalu (do sprawdzenia w Unity). Zamiast felg z kodu prawdziwe modele. Propozycja opcji do wyboru przez właściciela, gdy dojdziemy do aut: lakier połysk/mat/metalik/perła, folia i pasy, felgi i ich kolor, opony, zaciski, przyciemniane szyby, wysokość zawieszenia, wydech z innym dźwiękiem, spoiler i zderzaki, wnętrze (skóra, kolor, szwy), światła, tablica, obracanie i zaglądanie do środka, jazda próbna.
105. **Wysyłka tylko w jedną stronę** (25.12, 23:30): gra powstaje w Unity na Shadow i tam zostaje, na GitHuba idzie tylko kopia, nic nie wraca i nic się tam nie buduje. Po każdym etapie zaakceptowanym przez właściciela jedna kopia całego projektu, wyłącznie zaszyfrowana (repozytorium jest publiczne). Pierwsza po akceptacji interfejsu na 6.7. Do ustalenia: jak wysyłać z Shadow. Końcowy build, jeden, robiony w Unity na Shadow dopiero na słowo właściciela.
106. **Termin: gotowe za miesiąc, około 25.01.2027** (25.12, 23:31). „Rozgrywka i postacie to jest najważniejsze”. Kolejność: najpierw poprawki miasta w kolejności z punktu 87, potem najwięcej czasu na rozgrywkę i postacie. Bydgoszcz (Stary Rynek, Bartodzieje) i wyspa mają przyjść gotowe od drugiego wykonawcy.
107. **Główna wskazówka** (25.12, 23:46): „tworzymy grę na Windowsa bardziej realistyczną niż GTA 6”. Obowiązuje wszystkich wykonawców, wpisana na górze `AGENTS.md`.
108. **Wycieczkowce od nowa w Blenderze** (25.12, 23:41–23:42; razem z punktami 69, 93 i 94): „ma być sztos, bogato”. Mniejszy (PM_AURELIA, 117 × 21 m) jest w środku trochę lepszy, większy (PM_DIVINA, 174 × 31 m) gorszy, żaden nie jest dobry. Dyskoteka na statku „śmieszna, jak z gry sprzed 50 lat”: zrobić od nowa. Zlecić osobnemu wykonawcy, najpierw jeden statek do akceptacji, wydanie `miasto-wycieczkowce`. Obecne modele: `Assets/Braxhorn/FlotaV6/PM_AURELIA.glb` i `PM_DIVINA.glb`.
109. **Kwadratowe drzewa mają zniknąć** (25.12, 23:45): najpierw w aquaparku, potem w całej grze. Wymienić na realistyczne drzewa i palmy, z bliska i z daleka. Przy okazji poprawić cały aquapark. „Ani jednego kwadrata nie chcę widzieć w tej grze”. Robić przy przeglądzie budynków (krok 5 z punktu 87).
110. **Misje na wyspie zwierząt** (25.12, 23:47): właściciel chce przypadkowych misji dla tego, kto tam popłynie, „nie jakieś gówno”; bójki z chuliganami i zadymiaczami potwierdzone. **Propozycje Claude, jeszcze bez akceptacji:** główny wątek kłusownicy (nocny obóz, uwalnianie zwierząt, szef na końcu, nagroda domek na wyspie); ranny słoń, burza w lagunie, zdjęcie rzadkiego zwierzęcia, jaskinia za wodospadem, walka na klifie, czarna pantera „Cień” tropiona przez kilka rejsów, osierocone lwiątko, pościg łodziami, rajd jeepem, lot paralotnią ze szczytu, oprowadzanie turystów za pieniądze, złodziej na statku, noc przetrwania. Losowanie 2–3 na rejs zależnie od pory dnia i pogody.
111. **Postacie: osobny wykonawca już teraz** (25.12, 23:54): poprawić postacie właściciela razem z animacjami, zębami i mimiką, dorobić brakujące. Robi w Blenderze z wydania „Postacie” (szkic), najpierw sam Patryk do akceptacji, potem po 5, oddaje zaszyfrowane jako `miasto-postacie`. Do Unity wstawia konto, które ma zmianę (naraz w Unity pracuje jeden). Rozwija punkty 89–91.
112. **Jedna wspólna liga i osobny projekt na postacie** (25.12, 23:54): liga ogólna, bez podziału na damską i męską, około 30 zawodników, których już mamy; nowych do ligi nie robić, sprawdzić wygląd i animacje walki. Animacje robić centralnie w Unity, w osobnym projekcie tylko na postacie (założyć na Shadow po pokazaniu interfejsu); do miasta wchodzi dopiero to, co właściciel zaakceptuje.
113. **Animacje nigdy w Blenderze** (25.12, 23:55; poprawia punkt 111): postać z Blendera może być, animacje „w żadnym wypadku”, bo stamtąd właściciel ma powykręcanych ludzi. Animacje ustawiać tylko w Unity, w osobnym projekcie na postacie, z realistycznym podglądem w ruchu, z jego gotowych animacji (paczki pozycja A i pozycja T). Wykonawca w Blenderze robi sam model: zęby, oczy, kształty mimiki, dłonie, włosy, tekstury, i oddaje w pozie T bez animacji. Właściciel niczego nie ustawia ręcznie, tylko ogląda i akceptuje.
114. **Jak robimy postacie: plan** (25.12, 23:56 – 26.12, 00:03). „Człowiek jak stoi, to się nie znaczy, że się nie rusza: giba się ciałem, nogę przestawi, głową kręci. Zero sztywności, żadnego stania jak słup.”
   - **Ruch:** tylko z nagrań prawdziwych ludzi (237 plików FBX właściciela, szkielet Mixamo 65 kości), ustawiany w Unity z podglądem. Nie kodem, nie w Blenderze.
   - **Patryk, sprawdzone w plikach:** szkielet i animacje są zgodne, oba w pozie T (ramiona 0 do -6 stopni), więc wykręcanie nie bierze się z różnicy A/T; przyczyny szukać w ustawieniu Avatara albo w sposobie odtwarzania w grze. Twarz bez osobnych oczu, zębów i kształtów mimiki (0 shape keys). Wersja do gry ma 9144 punkty, oryginał 13666: wrócić do oryginału.
   - **Kolejność u każdej postaci:** Avatar w pozie T, stanie jak żywy człowiek (oddech, ciężar ciała, przestawianie nogi, głowa i oczy, u każdego inne), chód i bieg (próba motion matching, darmowe MxM, zgodność z 6.7 do sprawdzenia), stopy na podłożu, walka, rozmowa, twarz. Najpierw sam Patryk do akceptacji.
   - **Nowi ludzie do miasta:** właściciel zgodził się na MetaHuman („bierz je, ile ich jest”). Darmowe do miliona dolarów przychodu, wolno używać w Unity (metahuman.com/license). Potrzebny Unreal Engine i konto Epic; konto i regulamin tylko właściciel. Warunki dla włosów i ubrań w grze na Unity sprawdzić u źródła przed użyciem. Zaczynać dopiero, gdy ruch Patryka jest zaakceptowany.
115. **Ekran startowy i koniec wczytywania: ZAAKCEPTOWANE** (26.12, 00:53: „Dobra, lecimy dalej”). Na plecach Braxa i Nyxy nadruki z koszulek w grze, na rękawie pasek BRAXHORN BUILT DIFFERENT. Duże słońce zachodzi razem z postępem, potem noc i księżyc. Koniec: kamera wlatuje między Braxem a Nyxą w miasto, logo pęka w iskry, całe miasto rozsypuje się na cząsteczki i zza nich wyłania się gra. **Bez napisów i imion na końcu** („napisy do wyjebania”), bez błysku i bez czarnych bloków.
116. **URP zaraz po interfejsie** (26.12, 00:38 i 00:53, decyzja właściciela: „od razu na tego URP-a przechodzimy”), przed pogodą i morzem. Robić na kopii, wersja sprzed zmiany zostaje cała. Przed startem policzyć czas i powiedzieć, czy resetować Shadow (00:39).
117. **Wieżowce: doły i filary do przerobienia, szkło zostaje** (26.12, 00:44): „strasznie wygląda”, zrobić porządną podstawę lub elewację. Propozycja Claude: podstawa 2–4 piętra z kamienia, przeszklone oświetlone lobby, witryny, zadaszone wejście, filary obłożone kamieniem i stalą, podświetlone od dołu. Robić przy przeglądzie budynków, już na URP.
118. **Tryb online i kreator postaci** (26.12, 00:45): później multiplayer z ludźmi. Kreator jest już zrobiony u drugiego wykonawcy (studio: fryzury, mimika, cała postać, sklep z ubraniami i gadżetami), właściciel go podeśle. Nie robić drugi raz. Dlatego postacie od razu budować modułowo: ciało, włosy i ubrania osobno, jeden szkielet. Online dopiero po grze dla jednego gracza.
119. **Gra zaczyna się filmem** (26.12, 00:50–00:52, plan na później): rozpad miasta przechodzi od razu w krótki film nagrany „jak w filmie prawdziwym”. Główne postacie: Brax i Nyxa. Start **w bloku na Bartodziejach, w zwykłym mieszkaniu, a nie w Mieście Mistrzów**. Zarys: problemy finansowe, on zapisuje się do szkółki walk, walczy na pieniądze, potem na galach; do tego ustawki na mieście i inne atrakcje po drodze. Scenariusz scena po scenie do akceptacji właściciela; ma też swoje pomysły.
120. **Misje w rejonie robionym przez wykonawcę R1 / Bydgoszczy** (26.12, 01:12): właściciel zlecił mu przygotowanie miejsc pod misje; wspomniał dostarczanie, odbiór pieniędzy od kogoś, bójki i ustawki, „coś, żeby było ciekawe”. Misje robimy później, w jego rejonie. **Propozycje Claude, bez akceptacji:** kurier z paczką na czas (ktoś chce ją zabrać); odbiór długu z wyborem: rozmowa, straszenie albo walka, ze skutkami; ustawka trzech na trzech, czasem pułapka; zastępstwo na małej gali. Spiąć z historią z punktu 119.
121. **Wycieczkowiec P&M od wykonawcy: bryła odrzucona** (26.12, 01:25; do punktu 108): „gówno, lepsze stoją już w mieście z zewnątrz”. Uwagi dla wykonawcy: bez łuków i rur od komina do rufy, dłuższy i smuklejszy, prawdziwy wygięty kadłub z gruszką dziobową, niższy pochylony komin, rzędy balkonów zamiast ścian z listew, zjeżdżalnie w jednym aquaparku. Najpierw sama bryła z 4 stron do akceptacji. Do gry nie wkładać.
122. **Postacie: poprawiać tylko ekipę właściciela** (26.12, 01:55; zawęża punkt 111): „nie wszystkie postacie NPC są złe, akurat te moje” – Patryk, Kamil, Gitara, Monika, Aneta, Kiler i on sam. Zwykłych NPC nie ruszać. Po jednej osobie do akceptacji, zaczynając od Patryka. Podstawą są oryginały z wydania „Postacie” i zdjęcia od właściciela.
123. **Postacie robi kilka czatów z jednej kolejki** (26.12, 02:00): biorą po kolei i odznaczają zrobione. Kolejka i zasady: `POSTACIE_LISTA.md`.
124. **Menu pauzy w stylu nowego interfejsu** (26.12, 02:11): ten sam wzór co ekran startowy, ładne ikonki. Później, po URP, morzu i pogodzie.
125. **Mapa miasta w 3D** (26.12, 02:11): konkretna, najlepiej trójwymiarowa, w miejscu kafelka „Mapa wkrótce” w pauzie. Na końcu, gdy miasto i wyspy są gotowe.
126. **Muzyka z ekranu startowego to główny motyw Braxa** (26.12, 02:25): leci przy jego zapowiedzi i przy wyjściu do walki, w halach i na arenach. Plik: `BraxStartMuzyka` (20,7 s, zaakceptowana 26.12, 01:59). Do wyjścia przygotować dłuższą wersję z budowaniem napięcia. Robić razem z walkami.
