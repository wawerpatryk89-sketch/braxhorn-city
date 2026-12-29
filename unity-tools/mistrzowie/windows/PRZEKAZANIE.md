# PRZEKAZANIE — Miasto Mistrzów, wersja Windows

> **ZAKAZ WCHODZENIA NA KOMPUTER (właściciel, 26.12.2026, 15:28).** Na komputerze Shadow (`C:\Users\Shadow\BRAXHORN`, Unity, Unity Hub, sterowanie ekranem, folder na komputerze) pracuje **tylko Claude, konto 2**.
> Wszyscy inni: nie łączyć się z tym komputerem, nie prosić właściciela o zgodę na ekran ani na folder, niczego tam nie otwierać i nie zamykać. Swoją pracę oddajecie wyłącznie przez GitHub (gałąź i zamknięta paczka, `paczka_pc/zamknij.py`). Do Unity wkłada ją i sprawdza konto 2.
> Kto ma ten komputer podłączony w swoim czacie, po prostu z niego nie korzysta.
> **Zastępstwo (właściciel, 15:29):** gdy Claude nie może dalej pracować, komputer przejmuje **jeden** czat GPT, dopiero gdy właściciel mu to powie. Zaczyna od `PRZEKAZANIE.md` i `DZIENNIK_PRAC.md`. Nigdy dwóch naraz.

Na zmianę pracują dwa konta Claude i ChatGPT Work. Najpierw przeczytaj `AGENTS.md` w głównym katalogu (zasady i zapisywanie postępów). Ten plik mówi, gdzie jesteśmy. **Naraz pracuje tylko jeden.** Postępy każdy wpisuje do `DZIENNIK_PRAC.md` obok.

Repo: `wawerpatryk89-sketch/braxhorn-city`, gałąź `claude/mm-windows-20261222`. Pełna lista życzeń: `NASTEPNA_AKTUALIZACJA.md` (punkty numerowane) obok tego pliku.

> **GŁÓWNA WSKAZÓWKA WŁAŚCICIELA (25.12.2026, 23:46): tworzymy grę na Windows bardziej realistyczną niż GTA 6.**
> Ani jednego kwadratowego, kanciastego albo płaskiego kształtu: drzew, kół, ludzi, mebli, budynków. Wszystko ma wyglądać jak prawdziwe, z bliska i w ruchu. Dotyczy każdego wykonawcy i każdej rzeczy. Co tego nie spełnia, wraca do poprawy.

## Zasady właściciela (25.12.2026)
- Tylko Windows. Android całkowicie wstrzymany. Gałęzi Androida i wykonawcy nie ruszać.
- Żadnych buildów gry, dopóki sam nie powie.
- **Pracujemy w Unity** na jego komputerze: animacje, postacie, światła, kolory, tekstury, budynki, wyspy, ekrany. Kod tylko do drobiazgów, które same się dzieją (burza, deszcz, wiatr, fale, przyciski).
- Animacje bierzemy jego gotowe (te z obozu), nie udajemy ich kodem.
- Jedna rzecz naraz. Obejrzeć w ruchu w Unity, dopiero potem mówić, że działa. Po każdej rzeczy napisać mu, **gdzie wejść i co kliknąć**.
- Grafika najlepsza możliwa, według zaleceń Unity 6 dla Windows.
- Pisać po polsku, krótko, bo czyta na telefonie. Na Shadow PC ma **tylko mysz, bez klawiatury**. Nie wysyłać mu linków do pobierania aplikacji ani do czatu.

## Kolejność
1. migotanie, 2. kolory dzień/noc, 3. noc: księżyc i światła, 4. płynące chmury, 5. pogoda, 6. postacie i animacje. Nowa galeria i nowe morze mają być widoczne szybko. Potem reszta listy.

## Komputer właściciela
Shadow PC Neo: RTX 2000 Ada 16 GB, 16 GB RAM. Unity 6000.0.85f2 zainstalowane. Folder `C:\Users\Shadow\BRAXHORN`:
- `pobieranie\POBIERZ_PROJEKT.bat` – pobiera projekt do `BRAXHORN\Projekt` i galerię do `BRAXHORN\Galeria`; postęp w `pobieranie\postep.txt`
- `pobieranie\klucz.xml` – klucz do rozpakowania. **Nie publikować, nie kasować.**
- `muzyka\menu_muzyka.wav` – jego piosenka do menu, pętla od próbki 139200 do 1133817 (48 kHz)

ChatGPT Work: jeśli nie masz dostępu do Unity na tym komputerze, nie zastępuj tego pisaniem kodu. Powiedz właścicielowi, że nie możesz, i zajmij się tym, co da się zrobić bez zmian w grze (sprawdzanie dokumentacji Unity 6, przegląd listy, opisy).

Nowe konto Claude musi mieć: GitHub podłączony, aplikację Claude na Shadow zalogowaną na to konto, dodany folder BRAXHORN i zgodę na obsługę Unity oraz Unity Hub (zgody nie przechodzą między kontami).

## Stan 29.12.2026, 16:30 — NAJNOWSZY

- **Kolejność życzeń właściciela:** 1. klatki (punkt 473), 2. liście (474), 3. napisy z daleka (475), 4. tygrysy z pełnym charakterem i animacje według `RUCH_INSTRUKCJA.md` (469), 5. wioska z mieszkańcami (470), 6. nauka ustawień telewizora w grze (464), 7. miasto do końca. Po kolei, nie wszystko naraz. Nic na oko, wszystko z pomiaru.
- **Nie zmieniać na żywo jakości obrazu, gdy gra jest włączona u właściciela.** 29.12 o 16:02 zobaczył próbę z gorszymi drzewami i słusznie się wściekł.
- Właściciel ogląda na telewizorze Samsung przez **Chromecast HD (najwyżej 1920×1080)** z aplikacją Shadow, gra na padzie PlayStation. Poproszony o nazwanie wejścia HDMI „PC” i test szybkości w Shadow, odpowiedzi jeszcze nie ma.
- Obraz: DLAA w pełnej rozdzielczości, model K (`obraz dlss 3`, `obraz dlsstryb 4`).
- Shadow sam się wyłącza po 30–40 minutach bez ruchu myszy. Zanim to nastąpi: `stop`, zapis, push.
- W Unity Hub wisi komunikat o ponownym włączeniu logowania dwuetapowego; właściciel ma to sprawdzić sam, wykonawca niczego tam nie klika.
- `Assets/_Recovery` (około 1,3 GB) to kopie scen po awarii 15:33; nie kasować bez jego zgody.

## Stan 29.12.2026, 02:20

**Podział (właściciel, 29.12, 01:36–02:10):** animacje i charaktery zwierząt robi GPT, Claude ich nie rusza. Claude: dokończyć obraz i wodę na wyspie, potem miasto do końca. Nic na oko: najpierw sprawdzić w grze, potem pisać, że działa.

**Zrobione i obejrzane:** obraz (jasność, wyostrzanie, kolory), rzeki, jeziora, morze dookoła, plaża, ulewa z góry, drzewa na Rynku. Szczegóły: `DZIENNIK_PRAC.md`, wpis 00:10–02:20.

**Pierwsza rzecz po włączeniu Shadow:** `wgraj`, `czekaj 55`, `zwyspa zwierzeta`, `zwyspa gady` (po ok. 90 s), potem obejrzeć krokodyle, rekiny i korony drzew. Paczka leży już w `pilot\paczka.zip`.

**Następne, w tej kolejności:**
1. Miasto: obejrzeć z bliska ławki po przestawieniu (459, 19 przestawionych, 2 usunięte), błędy na Rynku i Bartodziejach, które zobaczy właściciel; niebieskawe brzegi koron drzew (poprawka w `P_Wyspa_Roslina.hlsl`, jeszcze nieobejrzana), blade krzewy.
2. Wyspa: krokodyle i rekiny tam, gdzie je spotka (461); łódki, którymi da się popłynąć, i drogowskaz do przystani (456); ryby, które tylko pływają (457); ok. 60 roślin lądowych stojących w wodzie; prosta kreska na końcu rzeki; próg na moście (448); zbyt zielona trawa na wschodnich łąkach z daleka; kałuże i krople na liściach z bliska (455).
3. Znaki przycisków PlayStation (Shadow zgłasza jego pad jako Xbox 360).

**Pilot:** ostatni numer 2468, następny 2469. Polecenie położone w kolejce wykona się po bieżącym i nie odwołuje poprzedniego. Gdy właściciel gra, nie zatrzymywać gry bez uprzedzenia.

## Stan 28.12.2026, 22:05 — (czat z 20:24)

Kolejka pilota: ostatni numer w `DZIENNIK_PRAC.md`. Gra chodzi z `zwyspa graj`. Narzędzia do liczenia poza Unity: `narzedzia/schody/` (potrzebują plików z Shadow w tych samych katalogach co w `wy.py`).

### Co jest zrobione i widziane na zdjęciu z gry
- Schody z kamienia od nowa, droga nie wchodzi na skarpę, ziemia nie wchodzi do budynków.
- Wnętrza bez wypalonego światła, wejścia do kasy i toalet, klocki wycięte także w barze przy plaży i w stacji ratowniczej.
- Wielki wodospad: gęsta woda, piana, mgła i bryzgi u dołu.

### Wgrane, do sprawdzenia w ruchu (właściciel jeszcze nie przyjął)
- Skok tygrysa (`Postawa.cs`, `KlatkaLotu`), stroma skała jako ściana (`Zwierze.Stromo`), rozchodzenie się sztuk (`Rozejdz`), 18 stad tygrysów i węże przy drogach.
- Jeep wypada z drogi (`BraxAutoWyspa.cs`), upadek i turlanie Braxa (`BraxUpadekMM.cs`), ciosy Koro trafiające w ciało (`BraxKoro.Rece`), przeskok przez obły głaz (`BraxSkokMM`).
- Pływanie: poza i bryzgi (`BraxChampionsWater`, `BraxMokrzyMM.Plywanie`), kałuże (`BraxKaluzeMM`).
- Krok `zwyspa skaly3`: skała nie wchodzi w bieg schodów. Zawsze po `skaly2`. Skany są przycinane, nie przesuwane.

### Zostało z listy
- Czarna rama po lewej stronie jadącego auta, skrzyżowanie w dżungli i drewniany most z autem, głaz przy schodach wodospadu.
- Gładkie szare kawałki skał widziane z platformy nad wielkim wodospadem (zdjęcie właściciela 21:29).
- Punkty 383–405 w `NASTEPNA_AKTUALIZACJA.md`, misje i miejsce na wioskę w `MISJE_WYSPA.md`.

## Stan 28.12.2026, 20:20 (konto 2) — starszy: PRZEKAZANIE DO NOWEGO CZATU

Właściciel zmienia czat, bo gra się psuje zamiast iść do przodu. Ma rację w jednym: konto 2 dokładało nowe rzeczy, zanim stare były sprawdzone na jego ekranie. **Nowy czat zaczyna od naprawy, nie od dokładania.**

### 1. Jak zacząć
1. Przeczytaj `AGENTS.md`, `OGLOSZENIA.md`, ten rozdział i ostatni wpis w `DZIENNIK_PRAC.md`. Wpisz „ZACZYNAM”.
2. Poproś właściciela o podłączenie: GitHub, komputer Shadow z folderem `C:\Users\Shadow\BRAXHORN`, zgoda na Unity. Zgody nie przechodzą między czatami.
3. Obejrzyj grę sam i napraw listę z punktu 3 **po kolei, jedno miejsce do końca**. Po każdym miejscu obejrzyj prawdziwy obraz z jego ekranu (`zdjecie`, `zwyspa obchod`), dopiero potem mu mów, że gotowe.
4. Zanim zatrzymasz grę, powiedz mu to. Gdy gra, nie przenoś jego postaci.

### 2. Co jest teraz na Shadow (kolejka 2382, następny wolny numer 2383)
Działa sama wyspa (`zwyspa graj`). Kompilacja bez błędów, przy obchodzie 25–44 kl/s.

| Rzecz | Prawdziwy stan |
|---|---|
| Wnętrza przystani (561 rzeczy, 14 ludzi, 15 lamp) | **Wgrane, właściciel ich nie przyjął.** Klocki z półek wycięte, ale światło prześwietla wszystko na biało |
| Skok i przeskakiwanie | Skok działa. **Przeskok nie działa:** przy głazach 0,42 m i 0,90 m próba pokazała „wolna droga”, przy 1,10 m wskakuje na głaz |
| Scena z Koro | Działa cała (ok. 8 s), właściciel: ruchy słabe |
| Liny przy schodach | Wgrane, na jego zdjęciu stoją słupki bez lin |
| Legowisko pantery | W środku jaskinia. Wejścia z przodu nadal nie widać |
| Drogowskazy na rozstajach (45) | Wgrane, **żaden nie był widziany na zdjęciu** |
| Mapa i zadania, kurz, pryskanie wody, kroki po deskach | Wgrane, niesprawdzone obrazem ani uchem |
| Poprawka kamery Koro (omija krzaki) | Wgrana, niesprawdzona |

**Niewgrane, tylko przygotowane:** stacja ratownicza, bar przy plaży, ludzie na leżakach i spacerowicze. Modele i układ leżą na Shadow w `pilot\przekazanie_28_12`. Skrypty są w repozytorium, ale w tej wersji nie były uruchomione w Unity.

### 3. DO NAPRAWY — jego uwagi z 28.12, 19:18–20:16
**A. Psuje grę, najpierw to**
1. **Brax zapada się w ziemię** po pas przy schodach obok drogi (zdjęcie 20:00). Prawdopodobnie ziemia widoczna i ziemia do chodzenia mają inną wysokość po zmianach terenu (`BraxWyspaPrzejscia.Teren()`). Sprawdzić wszystkie miejsca zmieniane tym krokiem.
2. **Schody zasypane ziemią**, obok sterczą ostre kliny ziemi, słupki bez lin (zdjęcia 19:59 i 20:00).
3. **Nie da się dojść na wielki wodospad**, Brax nie wchodzi po schodach („on tam nawet po schodach nie chodzi”, 19:24).
4. **Zwierzęta: „Masakra”** (filmy 19:52 i 19:55). Żyrafy przy baobabie wyginają się, kładą, znikają i pojawiają w ciągu 3 sekund. Duże szare zwierzę na drodze przed autem skręca się, przewraca i staje na tylnych nogach. Mój pomiar `zwkontrola` pokazywał, że jest dobrze, więc **nie wolno na nim polegać**, trzeba oglądać film z auta.
5. **Tygrys skacze jak „połamaniec”** (19:59).
6. **Światło we wnętrzach przystani**: ściany i podłogi wypalone na biało. Lampy w `BraxWyspaWnetrza.cs` mają `intensity = moc * 5.5` (dużo za mocno), a tynk zmieniłem na prawie biały.
7. **Góra ziemi w środku wypożyczalni jeepów**, za ladą od wschodu.
8. **Postacie we wnętrzach**: „ani animacji nie miały nic, tragedia” (20:25), stoją jak kukły. Przyczyna nieznana, w dzienniku pilota nie ma błędu ruchu. Prowadzi je `BraxObslugaMM.cs`, nowy skrypt, którego ruchu nikt nie obejrzał. Przy recepcji stoi wąsaty mężczyzna w różowej sukience, inni są prześwietleni. Wstawiłem je bez pokazania właścicielowi. Najprościej je wyłączyć (grupa „ludzie” w „Wyspa | wnętrza przystani”) i dodawać po jednej, po jego zgodzie.

**B. Wygląd**
9. **Skały przy drogach to „tragedia”** (19:21, 19:22): z bliska rozciągnięte, rozmyte pasy, ostre stożki, kamera auta wjeżdża w środek skały.
10. **Głaz wisi w powietrzu** na ścianie przy schodach wodospadu (zdjęcie 19:23).
11. **Napis „WYSIĄDŹ / WSIADANIE” na pół ekranu ma w ogóle się nie pokazywać** (19:23).
12. **Czarna rama wisi w powietrzu** po lewej stronie jadącego auta (zdjęcie 19:56).
13. Rośliny wyrastają przez deski pomostu przy przystani.
14. „Żadnych takich g…” (19:50): kolorowe klocki mają zniknąć **wszędzie**. W przystani wycięte, w stacji ratowniczej i barze przy plaży jeszcze są. Sprawdzić każdy budynek wyspy.
15. Do obejrzenia, przysłał bez opisu: rozstaj w dżungli (19:20) i drewniany most z autem (19:57, 19:58).

**C. Czego brakuje**
16. **Auto ma móc wypaść z drogi i spaść w dół**, odpowiednio do każdego miejsca (19:22).
17. **Tygrysów prawie nie widać, przy drogach nic nie ma** (19:58). Mają wskakiwać na maskę auta.
18. **Goryl ma być jeszcze bardziej realistyczny**, ruchy są słabe (19:43).
19. **Wejścia do budynków**: do kasy raz wszedłem, w ostatniej próbie nie. Do toalet nie wszedłem ani razu, postać staje przed stopniem.
20. Przeskoki przez murki i skałki, z ręką (19:00).

### 4. Czego nie wolno
- Żadnych wielkich ani czerwonych napisów na ekranie. O misji tylko z mapy albo zadań. Nigdy nie podpowiadać, że goryla ma odciągnąć ekipa.
- Nie ruszać zawodników ligi. Brax nie jest do zmiany. Animacje i postacie bierzemy jego gotowe.
- Żadnych buildów, tylko Windows, bez broni i bez kradzieży.
- Repozytorium jest publiczne: bez haseł, kluczy, modeli, zdjęć, nagrań, jego animacji i wizerunków ludzi. Nie wpisywać miejscowości, w której mieszka.
- `pobieranie\klucz.xml` nie publikować i nie kasować.
- Na komputerze pracuje tylko jeden czat naraz.

### 5. Kolejność całej pracy (właściciel, 28.12)
1. Wyspa do samego końca (punkt 3).
2. Bartodzieje i cały Stary Rynek (`miasto-r1-realizm`), gęsta trawa, normalne drzewa, żeby nie było pusto. Nic nie pokazywać przed jednym dobrym zdjęciem.
3. 15 wieżowców i Muzeum BRAXHORN z R1. Żaden pusty ani zamknięty. `Wieza_szklana_*` mają nieustalonego autora.
4. Wycieczkowce (Divina przy molo), co najmniej 30 kl/s.
5. Auta jeżdżące po mieście, otwierane drzwi, ludzie dobrze posadzeni.
6. Salon autobusów SCANDAL na łące przy ul. Sportowej.
7. Prace wykonawców z GitHuba i postacie (wzór jakości: Monika). Każdą postać najpierw sprawdzić w Unity. Głosy ElevenLabs: gałąź `glosy-elevenlabs`, wybór głosu Braxa i Michała należy do właściciela.
8. Jego dom (mieszkanie Braxa i Nyxy) obok Bartodziejów. Paczka wykonawcy jest gotowa, do niej 13 zadań w PDF.
9. Dać mu znać, że gotowe. Wtedy czat od reklamy dostaje Shadow na 2–3 godziny i nikt inny nic tam nie rusza.
10. Na końcu film wejścia Braxa (16:9). Każda walka zaczyna się od wejścia zawodników, komentator i sędzia mówią.

Po wstawieniu postaci przyjaciół: misja kwiatu Aurelia z ekipą (życzenia 342–366).

### 6. Narzędzia
- **Pilot:** `C:\Users\Shadow\BRAXHORN\pilot\polecenie.txt`, pierwszy wiersz to numer, potem polecenia. Wyniki `wynik.txt`, błędy `dziennik.txt`. `odnowa` czyści kolejkę. `stop` trwa ok. 100 s, ponowny start ok. 100 s.
- **Pełne składanie wyspy:** `stop, czekaj 2, wgraj, czekaj 60, stan, zwyspa przejscia, rosliny, trawa, sciezki, skala, liny, wnetrza, barwy2, karta, niebo, graj, czekaj 100, stan`. `barwy2` zawsze przed `karta`.
- **Oglądanie:** `zdjecie nazwa` (dokładnie jego ekran), `zwyspa obchod` według `pilot\trasa_wyspa.txt` (przenosi gracza, zdjęcia `duze_*.jpg`), `zwyspa zwfilm:Gatunek:co ile s`, `zwyspa zwfilm:skok`.
- **Układ:** plan w metrach (x wschód, z północ) → świat `(700, -2.59, -6500) + m × 1,2944`.
- **Wnętrza:** `Assets/WyspaZwierzat/Dane/wnetrza.txt` (R rzecz, U wycięcie, L lampa, O osoba), krok `zwyspa wnetrza`. Skrypty, które to robią: `wnetrza_przystani/`.
- **Na Shadow w `pilot\przekazanie_28_12`:** nowsze modele i układ wnętrz oraz `narzedzia.zip` (sprawdzanie skryptów i shaderów, generatory).
- Studio postaci: nowy czat rejestruje własny dostęp według README gałęzi `character-lab-claude`.
- Shadow wyłącza się po ok. 30 minutach bez ruchu myszy.

## Stan 26.12.2026, 22:00 (konto 2) — WYSPA ZWIERZĄT
Wzór wyglądu: zdjęcia kolegi (`Zdjecia/g_*.jpg`, `sklad_*.jpg`, `jeep_*.jpg` w jego paczce). Właściciel gra na padzie, ogląda na telewizorze, pisze z telefonu.

- **Uruchomienie:** pilot `zwyspa graj` (scena `Wyspa_Gra` + `Wyspa_Zwierzat`, bez miasta, bo razem nie mieszczą się w 16 GB). Powrót do miasta: `stop`, `zwyspa koniec`.
- **Kroki składania (przy zatrzymanej grze):** `zwyspa wysokosci`, `grunt`, `rosliny`, `trawa`, `barwy`, `karta` (zawsze po `rosliny`), `morze2`, `budowle`, `pomost`, `znaki`, `pojazdy`, `czasteczki`, `zwierzeta`, `prom` (otwiera scenę miasta, ok. 2 min), `promwejscie`, `niebo`.
- **Próby w grze:** `zwyspa wsiadz`, `wysiadz`, `auto`, `wjazd` (auto samo jedzie z parkingu na pętlę), `akcja` / `co-moge` (przycisk akcji i napis), `slady`, `rosl`, `gpu` i po chwili `gpukoniec` (czas karty), `oknaed`, `co:0.43,0.35` (co jest w tym punkcie obrazu), `t-cien0`, `t-ros0`, `t-traw0`, `t-gl0` (wyłączniki do mierzenia).
- **Układ:** plan w metrach (x wschód, z północ, morze 0) → świat `(700, -2.59, -6500) + m × 1,2944`. Kamera `yaw 180` patrzy na północ, z pomostu na wyspę.
- **Nie wracać do tych błędów:** bufor rozkazów rysowania musi być zapisywany jako `RWBuffer<uint>` (bajtowy przepada bez błędu); przy `RenderMeshIndirect` macierz obiektu to środek `worldBounds`, więc wierzchołek liczony od razu w świecie; widok sceny Unity otwarty w czasie gry kosztuje ok. 20 ms na klatkę (`BraxEkran` zamyka go na czas gry); `przeswit` w `BraxChampionsCar` pilnuje wysokości auta, gdy bryła zderzeń zaczyna się nad ziemią.
- **Dane wyspy (modele, obrazy, maski, `wjazd.zip`) nie idą do repozytorium**, jest publiczne.

## Stan 26.12.2026, 14:55 (konto 2)

Pracujemy tylko w `BRAXHORN\ProjektURP` (Unity 6.7, URP). Pilot: `BRAXHORN\pilot\polecenie.txt` (pierwszy wiersz to numer, ostatni użyty 2062), wyniki w `wynik.txt`. Pliki do wgrania: `pilot\paczka.zip` i `wgraj`, a inne paczki z tego folderu przez `wgraj <nazwa>`.

**W toku:** `migotanie napraw` w całym mieście (kopie scen w `BRAXHORN\Kopie`), potem restart Unity.

**Migotanie „wszystko”:** przyczyna znaleziona i zmierzona. Dwa okna gry rysowały tę samą kamerę w dwóch rozmiarach i wygładzanie krawędzi kasowało się co klatkę. Nowy pełny ekran ma jedno okno (`BraxEkran.cs`), wgrany, jeszcze nieobejrzany.

**Czeka na wgranie i sprawdzenie:** Patryk i Michał na naszych animacjach (`wstaw`, `pozy`, `postac`), naprawa krzywych liter (`litery napraw`), hiena, małpa, tygrys, zebra, żyrafa (`wgraj zwierz2`, `wgraj zwierz3`, `prefaby`), krokodyl (`zwierz4.zip`), własne głosy osób.

**Wyspa Zwierząt (26.12, 20:00):** paczka z `miasto-wyspa` (klucz komputera właściciela) jest w `Assets/WyspaZwierzat`. Składa ją `BraxWyspaZw` (`zwyspa teren|modele|rosliny|trawa|ziemia|zdjecia`) w scenie `Wyspa_Zwierzat`, a `zwyspa gra` robi lekką scenę `Wyspa_Gra` (Brax bez miasta), `zwyspa graj` ją włącza, `zwyspa koniec` wraca do miasta. **Teren rysuje się w grze tylko z modułami `terrain` i `terrainphysics` w `Packages/manifest.json`** (dodane, wzór w `unity67/4_urp_pakiety`). Zasada właściciela: w czasie rejsu miasto znika z pamięci, wchodzi wyspa (punkt 210).

**Czeka na kolegów:** Champion Arena z zewnątrz (gałąź `miasto-arena`) jest zamknięta starym kluczem; trzeba ją zamknąć przez `paczka_pc/zamknij.py`. Wyspa już przyszła i jest wgrana. Monika bez szkieletu, Kamil do akceptacji, wycieczkowiec, głosy (`GLOSY_LISTA.md`).

**W grze jeszcze nieobejrzane:** myjki z wodą i pianą, nowe napisy na Arenie 2, w Akademii, na siłowni i stacji, palmy przy bykach, pracownik stacji, morze przy wichurze, tęcza, księżyc nocą, słoń.

## Stan 26.12.2026, 06:05 (konto 2)

Pracujemy tylko w `BRAXHORN\ProjektURP` (Unity 6.7, URP). `Projekt` to oryginał, `Projekt67` to kopia. Shadow wyłączył się sam ok. 05:45, około pół godziny po ostatnim ruchu myszką. Sceny były wtedy zapisane.

**Zaakceptowane przez właściciela:** niebo z chmurkami, spokojne morze (`d6770da`), wędrujące słońce.

**Zapisane w scenach, w Play jeszcze nieobejrzane:** nowe napisy (Akademia, siłownia, stacja), palmy odsunięte od byków, poprawka różowych aut i banera, pełny ekran bez podwójnego obrazu, morze przy wichurze po przywróceniu. Wyspy obejrzane z plaży: obie widać, małe na horyzoncie.

**Gotowe poza Unity, do wgrania poleceniem 2053:** myjki z wodą i pianą, pracownik przy każdym dystrybutorze, plan dnia bez obcych na stacji, 20 nowych napisów na Arenę 2 (robi je `popraw`), polecenia `litery` i `otworz`. Źródła: `unity67/4_urp`, paczkę robi `pakuj.sh`.

**Po włączeniu Shadow:** `restart` Unity (zwalnia pamięć), wgrać 2053, potem `litery` i `migotanie szukaj` (tylko odczyt), przejrzeć wynik, `migotanie napraw`, `zapisz`. Potem Play i oglądanie rzeczy z listy wyżej. Następne w kolejce: powiększenie stacji (170a), dalej budynek po budynku.

## Stan 26.12.2026, 03:00 (konto 2)
- **Pracujemy w `ProjektURP`** (kopia na URP 17.7, Unity 6000.7.1f1). `Projekt67` to zapas na starym systemie, `Projekt` oryginał 6.0: obu nie ruszać.
- **Miasto działa na URP** i jest sprawdzone w ruchu w kilku miejscach (Arena, promenada, marina, tramwaj): materiały, cienie, odbicia, HDR, AgX, DLSS 4 w trybie DLAA. Drżenie obrazu zmierzone: 0,003 piksela (było 0,87).
- **Pułapki, które kosztowały czas:** renderer musi mieć `postProcessData`, inaczej cała obróbka po cichu nie działa; Rendering Debugger pamięta przełączniki między uruchomieniami, zawsze Reset; `SurfaceCacheGI` przyjmuje najwyżej 2048 materiałów (miasto ma 5582) i przy pełnym mieście zawiesza Unity, włączać tylko po `odbite` z wyborem brył; lampy z modelu Sky Lounge naprawia `BraxLampyURP`.
- **Wgrywanie:** zmiany w `unity67/4_urp`, `pakuj.sh`, paczka do `BRAXHORN\pilot\paczka.zip`, menu 8 albo polecenie `wgraj`. Polecenia pilota: spis w `BraxWindowsPraca.cs`. Zawieszone Unity zamyka `BRAXHORN\zamknij_unity.bat`.
- **Zostało w URP:** klatki (w edytorze 17–29, główny wątek procesora), porządne wersje wody, basenów i luster, światło odbite dla wybranych brył, brzozy i iglaki bez shadera.
- **Dalej:** morze i pogoda z `3_morze_pogoda` przepisane na URP, potem punkty 117, 124–131.
- Okno Claude'a na Shadow zawsze zminimalizowane, żeby nie zasłaniało gry (właściciel, 02:54).

## Stan 26.12.2026, 00:55 (konto 2)
- **Projekt67 działa na Unity 6000.7.1f1**: import skończony, 0 błędów kompilacji. Oryginał `Projekt` nietknięty na 6.0.
- **Interfejs zaakceptowany** (punkt 115), widziany w Unity: start, ustawienia, języki, wczytywanie, lot i rozpad. Kod: `unity67/2_interfejs`. Obrazy, muzyka i dźwięk `lot.wav` są tylko na Shadow (`Assets/Windows/Interfejs/Resources/Interfejs`).
- **NIESPRAWDZONE:** prawdziwe wczytywanie miasta po GRAJ na 6.7, wygląd miasta, klatki na sekundę, przejście rozpadu w grę. Muzyki i dźwięku lotu nikt jeszcze nie ocenił.
- Do usunięcia z projektu: `PirataOne-Regular.ttf` i `PirataOne-OFL.txt` w `Resources/Interfejs` (nieużywane).
- **Teraz: URP** (punkt 116) na kopii, potem morze i pogoda. `BraxInterfejs.cs` z `3_morze_pogoda` jest starszy, przed wgraniem połączyć z nowym.
- Nie otwierać Menedżera zadań na Shadow, blokuje klikanie.

## Stan 25.12.2026, 23:25 (konto 2)
- **Próba 6.7 trwa na kopii `BRAXHORN\Projekt67`.** Oryginał `BRAXHORN\Projekt` nietknięty, na 6.0.
- **Kod kompiluje się na 6000.7.1f1 bez błędów.** Zmiany: `Object.GetInstanceID()` nie istnieje (zastąpione `Numer()` z `BraxNumer.cs`), `SceneHandle` nie zamienia się na int, `objectReferenceInstanceIDValue` → `objectReferenceEntityIdValue`. Pliki: `unity67/1_kompilacja`.
- **Unity wczytuje wszystkie zasoby od nowa** (stara Library z 6.0 nie pasuje). Start 23:14, po 9 minutach około 7–8%, czyli razem około 2 godzin. Nie przerywać, nie wyłączać Shadow. Edytor jest w Safe Mode, po imporcie wyjść z niego.
- Projekt w Unity Hub otwarty jako lokalny, bez łączenia z chmurą Unity.
- **Nowy interfejs wgrany do Projekt67, NIESPRAWDZONY w Unity** (nawet nieskompilowany): `Assets/Windows/Interfejs` (UI Toolkit: `Ekrany.uxml`, `Styl.uss`, `BraxInterfejs.cs`, `BraxUstawieniaPC.cs`), poprawki w `BraxStart`, `BraxGrafika`, `BraxStartLog`, `BraxChampionsObszary`, `BraxPC`, `BraxSterowaniePC`, `BraxObrazPC`. Kopia: `unity67/2_interfejs`, bez obrazu `tlo.jpg` (to `BRAXHORN\interfejs\Tlo_czyste.jpg`). W projekcie nie było obrazu ekranu startowego (`StartMM` pusty), więc GRAJ / USTAWIENIA / WYJŚCIE są teraz prawdziwymi napisami.
- Muzyka gra od uruchomienia do wejścia do miasta bez przerwy; pętla zgadza się z nagraniem właściciela. Do posłuchania w Play.
- Menu **MIASTO MISTRZÓW** (przygotuj, GRAJ, STOP, pilot) wgrane: `BraxWindowsPraca.cs`.
- **Nie dodawać nowego `AssetPostprocessor` dla tekstur**: Unity wczytałoby od nowa wszystkie tekstury miasta. Ustawienia pojedynczych obrazów dawać w pliku `.meta`.
- Morze i pogoda połączone z powyższymi zmianami, gotowe do wgrania po akceptacji interfejsu: `unity67/3_morze_pogoda` (pliki `.bytes` z `nakladka/`). Niesprawdzone.
- Kolejność prac od właściciela: punkt 87 listy. Najpierw interfejs do akceptacji.
- **Limity Shadow (pomoc techniczna Shadow, sprawdzone 25.12):** 210 godzin na miesiąc; sesja najwyżej 6 godzin (Pro 8), potem wyłączenie; wyłącza się też po 30 minutach bez ruchu myszą (Pro 120), nawet gdy pracuje program. Przy długim wczytywaniu właściciel musi ruszać myszą. Kod i pliki przygotowywać bez Shadow, żeby nie zjadać godzin.

### Następne kroki
1. Poczekać na koniec importu, wyjść z Safe Mode, sprawdzić konsolę.
2. Menu MIASTO MISTRZÓW → 1. Przygotuj, potem 2. GRAJ. Obejrzeć uruchamianie, ekran startowy, ustawienia, wczytywanie; posłuchać muzyki; pokazać właścicielowi.
3. Obejrzeć miasto w 6.7: ulica, plaża, siłownia, wnętrze. Dopiero po tym wpisać w `AGENTS.md` nową wersję Unity.
4. Morze i pogoda.

## Stan wcześniejszy, 25.12.2026, 22:33
- **Projekt jest cały na Shadow** (22:29, 61 z 61 paczek, bez błędów): `C:\Users\Shadow\BRAXHORN\Projekt`. Galeria (`BRAXHORN\Galeria`) dociągała się zaraz potem, sprawdzić koniec `postep.txt`.
- **Muzyka startowa włożona jako plik**: `Assets\Windows\Start\Resources\BraxStartMuzyka.ogg` (20,7 s, sama pętla). Wcześniej takiego pliku w sprawdzonych folderach nie było, więc menu pewnie milczało. NIESPRAWDZONE w Unity: import, czy gra, czy nie ma drugiego pliku o tej nazwie (nie przeszukano wszystkich folderów Assets).
- Muzyka dziś cichnie po kliknięciu GRAJ (`BraxStart.cs`), a właściciel chce ją też na ekranie wczytywania.
- **Projekt nie był jeszcze ani razu otwarty w Unity na tym komputerze.**

### Jak się zmieniamy
Właściciel pisze „zapisz do zmiany”: dokończyć lub bezpiecznie przerwać, zapisać scenę w Unity, zaktualizować ten plik, wypchnąć, potwierdzić. Po powrocie pisze „przejmujesz z powrotem”: najpierw `git pull` i przeczytać ten plik. W aplikacji na Shadow zalogowane jest jedno konto naraz.

### Następne kroki
1. Gotowe: projekt pobrany.
2. **Przejście na Unity 6.7** (decyzja właściciela 25.12, 22:18: na 90% przechodzimy od razu, jeżeli to nie jest problem). Zrobić to przed wszystkimi poprawkami:
   - Skopiować `BRAXHORN\Projekt` do `BRAXHORN\Projekt67`. Oryginału na 6.0 nie ruszać, to powrót awaryjny (drugi jest na GitHubie). Potrzeba ok. 110 GB; po pobraniu projektu zostaje ok. 300 GB.
   - Otworzyć oryginał w 6000.0.85f2 i zrobić zdjęcia porównawcze w Play: ulica, plaża, siłownia, wnętrze. Zapisać klatki na sekundę i liczbę błędów w konsoli.
   - Otworzyć kopię w 6000.7.1f1 (jest zainstalowane). Pierwszy import całego miasta może długo trwać.
   - Zostać przy obecnym sposobie rysowania (Built-in Render Pipeline). W 6.7 jest przestarzały, ale działa; Unity gwarantuje go co najmniej do końca 2028. **Nie zgadzać się na automatyczną zamianę na URP** bez osobnej decyzji właściciela, bo własne shadery miasta trzeba by przepisać.
   - Usuwanie błędów kompilacji po zmianie wersji jest dozwolone, to konieczny drobiazg w kodzie.
   - Porównać te same miejsca. **Przechodzimy, jeśli:** kompiluje się, Play działa, obraz jest taki sam albo lepszy, nic nie zniknęło, płynność nie spadła. Jeśli nie: opisać właścicielowi konkretnie, co się psuje, i zostać na 6.0.
   - Wynik wpisać do dziennika, a w `AGENTS.md` poprawić numer wersji Unity.
3. **Pierwsze, co ma zobaczyć właściciel (prośba z 22:21): jego muzyka na ekranie startowym, potem nowy interfejs.**
   - Muzyka: `BRAXHORN\muzyka\menu_muzyka.wav` (próbki pętli wyżej). Plik już włożony do projektu (patrz Stan). Sprawdzić w Play, czy startuje od razu, czy pętla nie trzaska i czy głośność działa w ustawieniach.
   - Muzyka gra bez przerwy przez cały początek: uruchamianie, ekran startowy, ustawienia i wczytywanie, bez zaczynania od nowa przy zmianie ekranu. Łagodnie cichnie, gdy gracz wchodzi do miasta (właściciel, 22:25).
   - Interfejs: menu, ustawienia, mapa, dziennik (osobno w menu) i napisy w grze w stylu ekranu startowego, który mu się podoba. Usunąć techniczne napisy z góry ekranu. Najpierw pokazać jeden ekran do akceptacji, potem reszta. Punkty listy o interfejsie, ustawieniach i dzienniku.
   - **Projekt trzech ekranów jest gotowy jako obraz** (uruchamianie, wczytywanie, ustawienia), wysłany właścicielowi 25.12 ok. 22:27, **zaakceptowany przez niego o 22:25** („O, teraz to wygląda”). Robić w Unity według tego wzoru, resztę interfejsu w tym samym stylu. Na jego komputerze w `BRAXHORN\interfejs`: `ekrany_projekt.jpg` (wzór), `Tlo_czyste.jpg` (jego obraz startowy 3840×2160 bez wtopionych napisów), `ekrany_zrodlo.zip` (układ, wymiary dla 1920×1080, kolory, czcionka Barlow Condensed na licencji OFL). Obrazów nie wrzucać do publicznego repozytorium. W Unity zrobić z tego prawdziwe ekrany: prawdziwy procent i nazwa wczytywanej dzielnicy, ustawienia, które naprawdę działają, obsługa pada i myszy. Okno DIAGNOSTICS z logami nie może się pokazywać graczowi.
   Potem przód siłowni (niżej).
4. Dokładać pliki z `nakladka/Assets` po jednej rzeczy, po każdej sprawdzić. Były pisane dla 6.0. Dają menu **MIASTO MISTRZÓW**: przygotuj projekt, GRAJ, STOP, naprawa migotania, pilot (polecenia plikiem w `BRAXHORN\pilot`).

Dlaczego 6.7: wsparcie Unity 6.0 było zapowiedziane do października 2026, a 6.7 LTS wyszło 9.12.2026 z dwoma latami wsparcia.
Źródła: https://unity.com/releases , https://unity.com/blog/unity-6.7-lts-is-now-available , https://unity.com/topics/render-pipelines-strategy-for-2026

### Przód siłowni (Centrum Fitness H4)
Prośba z 21:59. Same ustawienia na scenie, bez kodu. Współrzędne w metrach planu (w scenie razy 1,2944).
- **Miganie, dwa miejsca:** trawnik miasta `EXTERIOR FOUNDATION/x03_z03_grass` leży dokładnie w płaszczyźnie `Bull_Plinths` (98 m², ok. 1030, 355) i dojścia `H4_Link` (78 m², ok. 1030, 354), na wysokości 0,2. Wyciąć trawę pod nimi albo podnieść oba obiekty o ok. 2 cm. Poza tym w okolicy są już tylko drobiazgi po 0,1 m² na sztandze nad wejściem (`Entrance_Barbell`).
- **Drzewo przed bykiem:** palma `V0597 Palma street_grass` (1035, 351) stoi tuż przed prawym bykiem `Bull_Statue_R` (1036, 354,7). Przesunąć ją na ok. (1045, 351), w połowie drogi do następnej palmy. Sprawdzić z ulicy i z chodnika, czy `V0596` (1015, 351) nie zasłania lewego byka `Bull_Statue_L` (1024, 354,7).
- Przy okazji: trawa przed wejściem jest nierówna, krawędzie poszarpane (punkt 14 listy).

### Przygotowane w `nakladka/`, jeszcze nie w grze
| Rzecz | Sprawdzone? |
|---|---|
| noc, światła, chmury, deszcz, mokra ulica | tylko zdjęcia z małej sceny próbnej |
| fale przy plaży | tylko zdjęcia z małej sceny próbnej |
| naprawa migotania | nie |
| wychodzenie z każdej wody | nie, nawet nie skompilowane |
| całe miasto wczytane na stałe (`BraxPC.CaleMiasto`) | nie, nawet nie skompilowane |
| walka: Brax pod ziemią (`ZmierzStojac`) | przyczyna zmierzona, poprawka nie widziana w ruchu |
| przyciski: F7 następna pogoda, F9 następna pora dnia | nie |

`nakladka/latki_zrodlo.py` pokazuje, co zmieniono w istniejących plikach.

### Ustalenia
- Ostatnie życzenia właściciela: punkty 73–77 (skok w biegu, podział pracy, konfigurator, auto Braxhorn z podnoszonymi lampami i klapą, limuzyna).
- Auto Braxhorn: w kodzie jest zawias tylko drzwi kierowcy; podnoszonych lamp ani klapy nie znaleziono.
- Migotanie: 8 040 par nakładających się powierzchni, 17 230 m².
- Skok w biegu: jeden klip „Jump” (z miejsca) służy na stanie i w biegu. Do obejrzenia „Unarmed Jump Running” i skoki z paczki `Pozycja_T_animacje`.
- Do usunięcia z miasta: 75 autobus, 86 marek, 87 olek, 88 filip, 89 igor, 92 kacper, 93 dawid, 115 karol. Potrzebny nowy kierowca autobusu.
- W planie dnia nie ma 23 modeli z jego paczek. Trzeba sprawdzić, czy część nie jest w mieście pod inną nazwą: boss1, boss2, mis, doberman, tygrys, goryl, boxer, brax, brax2, brax3, dziecko_5d28fedf, dziecko_df656bae, dziecko_4347020f, dziecko_003f4e46, junior_c74e455c, ratownik_cfdf084a, imprezowiczka_4bcf39de, kapitan_c98134ca, postac_ad7aaa66, postac_af6978a9, postac_a60c87f1, postac_a08a3c5c, postac_af7aa794.
- Domy, wille i wycieczkowce straciły tekstury (gładkie, miętowe ściany).

### Pytania bez odpowiedzi
- Które auto to „Bo Lita” (jeździ bez kierowcy).
- Gdzie stoi druga, brudna limuzyna (punkt 77). W scenie pod nazwą „limuzyna” jest tylko jedno auto, to jeżdżące: `ŻYCIE MIASTA/Pojazdy/Auto | limuzyna`.
- Człowiek w konfiguratorze (punkt 75): za kierownicą, przy biurku, czy oba miejsca. Przyjęte: oba.

**Zwierzęta na wyspie (27.12, 05:25):** każdy gatunek z listy ma długi charakter w osobnym pliku `Zwierzeta/<Gatunek>/<Gatunek>Dzien.cs` (tygrys 20 scen, hiena 14, zebra 12, słoń 11, żyrafa 9, małpa 10, krokodyl 6, ara 12, żółw olbrzymi 8 i morski 3 w `ZolwOlbrzymi/ZolwDzien.cs`); silnik scen to `Wspolne/Dzien.cs`, wspólne gesty stada `Wspolne/DzienStadny.cs`. Nagłe rzeczy (strach, polowanie, człowiek) zostają w `Charakter.cs`; ara nie ma `Charakter` i prowadzi swój dzień z `Ara.cs`. Węże mają rytm doby w `Wspolne/Waz.cs`. Prawdziwy atak tygrysa na człowieka jest wyłączony (`Charakter.AtakujLudzi = false`) do decyzji właściciela. Od 05:20 na wyspie są też krab, rekin, puchacz i bielik (modele z gałęzi `miasto-zwierzeta`: `nowezwierze <Nazwa>`, rozstawia `zwyspa gady`); mają zachowanie wykonawcy plus rytm doby, bez osobnego pliku dnia. Stada stawia `zwyspa zwierzeta`, pojedyncze zwierzęta `zwyspa gady`. Oglądanie: w grze Y na padzie (kamera safari), z pilota `zwyspa safari:Gatunek`. W grze sprawdzone zdjęciami, że sceny działają i nie ma wyjątków; ruchu na żywo właściciel jeszcze nie oceniał. Do wyjaśnienia: pokaz `safari:pokaz:polowanie` kończy się od razu („UCIEKŁA”), choć zwykłe polowanie tygrysa działa.

**Stary Rynek i Bartodzieje (27.12, 05:00):** paczka wykonawcy z `paczki\miasto-r1` jest w projekcie w `Assets/R1` i chodzi w grze jako osobna scena testowa (`r1 graj`, potem `r1 rynek` albo `r1 bartodzieje`; kroki składania przy zatrzymanej grze: `r1 tekstury`, `r1 modele`, `r1 scena`, `r1 gra`). Powtarzane obiekty biorą się z `Assets/R1/rozstawienie.txt` (zrobione z `rozstawienie_wzorow.json`, tylko obie dzielnice, kopia w `pilot\rozstawienie.txt`). Nie ma jeszcze świateł, lasu, stadionu, wież. Właściciel ogląda i zbiera poprawki dla wykonawcy; nazwa obiektu jest na ekranie w lewym dolnym rogu. Modeli i tekstur R1 nie ma w repozytorium.

