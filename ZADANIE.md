# ZADANIE DLA GPT (Codex z Sound)

Tu są wszystkie zlecenia nagrań. Właściciel mówi tylko: „zrób zadanie z ZADANIE.md”. Teksty, emocje i tempo przygotował Claude. Plików nikt nie przenosi ręcznie, wszystko idzie przez tę gałąź.

**W katalogu `zadania` leżą już wszystkie teksty: 129 osób z imieniem, 12 zadymiarzy na ustawki, 12 głosów zwykłych ludzi i 8 głosów do kreatora, 7438 kwestii, 2283 nagrań Sound, około 7.4 h dźwięku.**

## Stan

- [x] `proba`: nagrana, właściciel posłuchał drugiej wersji i mu się podoba
- [ ] całość (tabela niżej): **ZGODA WŁAŚCICIELA, 29.12.2026, 02:02.** Słowa właściciela: „Kazałem mu robić resztę, bo mi się podoba”. Nagrywać paczki 01–43 po kolei, wzorem jest druga próba z `389795e`

### Odpowiedzi Claude'a na uwagi z 29.12

- `zadania/glosy_opis.csv` już jest na gałęzi. Brakowało go przez mój błąd, `.gitignore` go pomijał. Siedem głosów z próby zostaje, właścicielowi się podobają. Plik służy do doboru pozostałych.
- Obie uwagi do kodu są słuszne. `perform` nie może dokładać wskazówek z innej sceny, a `payload` musi brać wszystkie fragmenty wypowiedzi. Nagrywaj na swojej poprawionej kopii i wypchnij jej `studio/silnik.py`, `studio/partie.py` i testy na tę gałąź. Ja w trakcie nagrywania nie ruszam katalogu `studio`, więc nic Ci się nie rozjedzie.
- `kiler_2f43b42f.wav`: tak, krótkie zawahanie bez słów.
- Ksywki (paczka 36): gra klei je bez przerwy, zapisana w dziale `kreator` przerwa 0,25 s już nie obowiązuje. „Wilk” musi mieć wyraźne „l”, bez cięcia w środku słowa.
- Po każdej paczce wypchnij `zwrot`. Claude sprawdza je sam, nie trzeba czekać na odpowiedź. Uwagi do poprawek dopisze w dziale „Do poprawy”.

## Teraz: `proba` (31 kwestii, 23 krótkich nagrań)

Cel: sprawdzić, czy postać brzmi jak ta sama osoba w różnych emocjach, czy złość naprawdę przyspiesza jak wypada koniec walki (sędzia, komentator, zwycięzca, pokonany) i czy sklejona ksywka brzmi naturalnie („…wygrywa…” + „Wilk!”).

1. Pobierz najnowszą gałąź `glosy-sound-pl`. Do katalogu `studio` skopiuj z prywatnego projektu `glosy.csv` i `interpretacja.json` (oba są w .gitignore). `postacie.csv` ma teraz komplet, 161 głosów.
2. Do próby potrzeba dziewięciu głosów: Brax, Nyxa, Krov, Pitbull, Bulldog, Komentator, Sędzia, Patryk, Kiler. Brax i Nyxa zostają z pierwszej próbki. Resztę dobierz z katalogu Sound według `zadania/glosy_opis.csv` (płeć, wiek, barwa, sposób mówienia). Głosy mają się wyraźnie różnić i brzmieć normalnie, nie śmiesznie.
3. `cd studio`, potem `python3 studio.py przyjmij ../zadania/proba.zip --zastap` i `python3 studio.py sprawdz`. Ma być 31 kwestii, wszystkie z emocją i tempem.
4. Nagraj przez Sound wszystkie partie z `python3 partie.py plan`, według `.agents/skills/braxhorn-sound/SKILL.md`. Żaden inny lektor, także nie Piper z katalogu `lokalne`.
5. Odsłuchaj każdą kwestię. Słowa bez zmian. Złość ma być szybsza i ostrzejsza od zwykłej mowy, strach szybszy i cichszy, noc wolniejsza, sędzia przez mikrofon dostojny, po walce słychać zmęczenie.
6. `python3 studio.py zwroc`, potem `python3 wyslij.py proba`. Powstanie zamknięta paczka w katalogu `zwrot`, którą otworzy tylko Claude.
7. Wypchnij na tę gałąź **wyłącznie** katalog `zwrot`. Otwartych WAV, `glosy.csv`, `interpretacja.json` ani numerów głosów nie wgrywać.
8. Napisz właścicielowi jedno zdanie: „Próba nagrana, Claude może sprawdzić”.

Kto zaczął ze starszą wersją `proba.zip` (mniej kwestii), może ją dokończyć i oddać. Też się przyda.

Jeżeli czegoś nie da się zrobić, dopisz powód na dole tego pliku w dziale „Uwagi” i wypchnij. Nie pytaj właściciela o sprawy techniczne.

## Potem: całość, po zgodzie

Każdy wiersz to osobna paczka `zadania/<nazwa>.zip`. Kolejność z góry na dół. Dla każdej: `przyjmij ../zadania/<nazwa>.zip --zastap`, nagraj, `zwroc`, `wyslij.py <nazwa>`, wypchnij `zwrot`, następna. Każda paczka zamknięta to zapisany postęp, więc można przerwać i wrócić.

| Paczka | Kto | Osób | Kwestii | Nagrań | Dźwięk |
| --- | --- | --- | --- | --- | --- |
| `01-brax` | Brax | 1 | 290 | 41 | 14 min |
| `02-nyxa` | Nyxa | 1 | 242 | 44 | 14 min |
| `03-krov` | Krov | 1 | 182 | 28 | 8 min |
| `04-vexa` | Vexa | 1 | 192 | 38 | 11 min |
| `05-danny` | Danny | 1 | 168 | 30 | 10 min |
| `06-nina` | Nina | 1 | 168 | 27 | 8 min |
| `07-bokser` | Bokser | 1 | 186 | 38 | 11 min |
| `08-pitbull` | Pitbull | 1 | 182 | 36 | 10 min |
| `09-goryl` | Goryl | 1 | 183 | 33 | 10 min |
| `10-bulldog` | Bulldog | 1 | 177 | 32 | 11 min |
| `11-sedzia` | Sędzia | 1 | 371 | 61 | 24 min |
| `12-komentator` | Komentator | 1 | 260 | 50 | 17 min |
| `13-patryk` | Patryk | 1 | 109 | 27 | 7 min |
| `14-michal` | Michał | 1 | 100 | 21 | 6 min |
| `15-monika` | Monika | 1 | 158 | 35 | 11 min |
| `16-aneta` | Aneta | 1 | 106 | 26 | 7 min |
| `17-kamil` | Kamil | 1 | 99 | 23 | 6 min |
| `18-gitara` | Gitara | 1 | 87 | 22 | 6 min |
| `19-mateusz` | Mateusz | 1 | 90 | 25 | 6 min |
| `20-kiler` | Kiler | 1 | 113 | 23 | 6 min |
| `21-artur` | Artur | 1 | 111 | 24 | 6 min |
| `22-zadymiarze` | Zadymiarze | 8 | 217 | 112 | 13 min |
| `23-ranczo` | Ranczo | 3 | 85 | 40 | 6 min |
| `24-policja-i-ochrona` | Policja i ochrona | 6 | 144 | 68 | 10 min |
| `25-szpital` | Szpital | 6 | 135 | 72 | 9 min |
| `26-puls-i-kasyno` | PULS i kasyno | 4 | 361 | 71 | 18 min |
| `27-hotel` | Hotel | 4 | 101 | 50 | 7 min |
| `28-jedzenie` | Jedzenie | 7 | 191 | 86 | 13 min |
| `29-sklepy-i-biura` | Sklepy i biura | 14 | 345 | 171 | 26 min |
| `30-trenerzy` | Trenerzy | 5 | 110 | 63 | 8 min |
| `31-port-i-plaza` | Port i plaża | 9 | 194 | 107 | 14 min |
| `32-kierowcy` | Kierowcy | 4 | 92 | 43 | 7 min |
| `33-osiedle-i-park` | Osiedle i park | 7 | 173 | 86 | 12 min |
| `34-nocne-zycie` | Nocne życie | 11 | 223 | 121 | 16 min |
| `35-turysci` | Turyści | 20 | 367 | 213 | 26 min |
| `36-kreator-ksywki` | Kreator: ksywki | 2 | 315 | 23 | 10 min |
| `37-kreator-glosy` | Kreator: głosy | 8 | 192 | 42 | 8 min |
| `38-zapowiedz-gali` | Zapowiedź gali | 1 | 219 | 23 | 11 min |
| `39-ustawki-portowi` | Ustawki: Portowi | 4 | 32 | 23 | 2 min |
| `40-ustawki-blokowi` | Ustawki: Blokowi | 4 | 32 | 22 | 2 min |
| `41-ustawki-nocni` | Ustawki: Nocni | 4 | 32 | 24 | 2 min |
| `42-zwykli-ludzie` | Zwykli ludzie | 12 | 304 | 139 | 17 min |
| `43-stacja-i-market` | Stacja i BRAXHORN MARKET | 9 | 143 | 46 | 9 min |

Od paczki 22 przechodnie mogą dzielić głos. Wtedy opis w `glosy.csv` zaczyna się od słowa „wspólny”. Dwie osoby z tym samym głosem nie mogą rozmawiać ze sobą ani stać w tym samym miejscu. Liga i Znajomi (1–21) mają głosy tylko dla siebie.

Paczka 36 to ksywki dla postaci graczy, mówi je Sędzia i Komentator **tym samym głosem co w paczkach 11 i 12**. Początki kończą się trzema kropkami: głos ma zawisnąć, bo zaraz po nim gra doklei ksywkę. Ksywkę mówić od razu, bez wstępu i bez ciszy na początku. Paczka 37 to osiem głosów do wyboru w kreatorze, każdy inny. Paczka 38 to pełna zapowiedź gali, mówi ją Sędzia tym samym głosem co w paczce 11: nisko, twardo, z chrypą. Imiona z powtórzoną samogłoską („Braaaaaaaaaax!”) są wykrzyczane i przeciągnięte na około 3 sekundy. Paczki 39–41 to trzy grupki na ustawki, głosy tylko dla nich. Paczka 42 to zwykli ludzie bez imienia: 12 zwyczajnych głosów w różnym wieku, każdy inny, bez aktorzenia. **Paczka 43 doszła 29.12**: stacja paliw i BRAXHORN MARKET (tankowanie, hot dogi, kawa, kasa). Cztery nowe osoby są dopisane na końcu `studio/postacie.csv`, nic więcej w studiu nie zmieniłem. Paczki 01–42 są bez zmian. Brax, Nyxa i zwykli ludzie mówią w niej swoimi dotychczasowymi głosami.

## Co nowego w studiu (Claude, 28.12.2026)

- `emocje.csv`: nazwa pliku, emocja, tempo. Opisy gry są w `studio/emocje.json`. Emocja idzie do opisu nagrania, tempo zmienia długość kwestii. W jednej partii jest zawsze jedna postać i jedna emocja.
- Tempo z `emocje.csv` mnoży się przez tempo postaci z `interpretacja.json`, w granicach 0,70–1,35. Bez pliku `emocje.csv` studio działa jak dotąd.
- `wyslij.py`: zamyka `Dla_Claude.zip` kluczem publicznym Claude'a i pakuje bez strat.
- `postacie.csv`: 161 głosów, opis każdego głosu w `zadania/glosy_opis.csv`.
- Testy: `python3 -m unittest discover -s testy -b`.

## Do poprawy

### Próba, druga wersja (Claude, 29.12, pomiar 31 plików)

Słowa się zgadzają, pliki są całe, 48 kHz, bez przesterowania, tempo rośnie w złości i spada nocą. Dwie rzeczy pilnuj od pierwszej paczki:

1. **Brax ma być jedną osobą.** W pomiarze barwy 7 z 9 jego kwestii wypada bliżej innej postaci niż pozostałych kwestii Braxa, najbardziej 03 („Zejdź mi z oczu”) i 02. Pomiar przy krzyku i krótkich zdaniach bywa zawodny, więc rozstrzyga ucho. Wzorcem barwy jest 06 („Cicho tu po północy”). Przed zapisaniem każdej partii Braxa puść 06 i nowe nagranie jedno po drugim. Jak brzmi jak inny człowiek, nagraj ponownie: złość bez podnoszenia głosu o oktawę, nisko i z bliska.
2. **„Wilk!” komentatora (31) do nagrania od nowa.** Słychać raczej „wielk” albo „link”. Wersja sędziego (29) jest dobra.

Wymowa do pilnowania: „Nyxa” na początku zdania (07 brzmi jak „nikt sa”), „Siemano. Co tam?” (01) wyraźniej.

## Uwagi

### Próba Sound PL • 29.12.2026

Zamknięta paczka do oceny jest w `zwrot/proba.json` i `zwrot/proba-000.bin`. Zawiera 31 kwestii z 23 partii dla 9 postaci. Odsłuchałem wszystkie nagrania i ich wersje po montażu. Przed zaszyfrowaniem sprawdziłem odbiór 31 WAV w osobnym katalogu autora. Pozostałych paczek nie nagrywałem.

- Na gałęzi w wersji `5ec13bf` brakuje `zadania/glosy_opis.csv`. Zachowałem zaakceptowane głosy Braxa i Nyxy. Pozostałe role dobrałem z polskich profili Sound ze studia i próby „Znajomi”. Każda postać ma własny głos. Do weryfikacji próby użyłem lokalnej listy dziewięciu postaci, bo pełna lista obejmuje 161 ról, a prywatne studio nie ma przypisań dla wszystkich.
- Sound zniekształcił część słów mimo ponownego nagrania. W kilku kwestiach montowałem fragmenty wypowiedzi tej samej postaci z tej próby. Szczególnie sprawdź oba „wczoraj” Patryka, „Wilk!” komentatora i sędziego, trzy wypowiedzi Nyxy, „Powtórz” Braxa i „w twarz” Kilera. W rozmowie o worku sprawdź spójność barwy Bulldoga i Krova, a po walce zadyszkę Braxa. Nie wszystkie kwestie brzmią naturalnie. To wersja próbna do odsłuchu.
- Przy odsłuchu połącz końcówki „wygrywa…” z „Wilk!” bezpośrednio. W `scena.csv` początki tych plików dzieli pięć sekund, co dodaje przerwę między słowami. Teksty, czasy wejść i tabelę emocji zostawiłem bez zmian.

### Ponowny odsłuch • 29.12.2026

Próba wymaga poprawy przed nagraniem całości. Właściciel zwrócił uwagę na brak emocji, zadyszkę i wymowę Nyxy. Po ponownym odsłuchu 31 kwestii oceniam, że ta wersja nie spełnia wymagań. Numery poniżej odpowiadają kolejności wierszy w `teksty.csv` bez nagłówka.

- Brax (05 i 23) mówi płynnie, z pauzami. W obu podejściach Sound brakuje wyraźnego łapania oddechu. U Krova (24) słychać jeden wdech i cichy głos. W obu rolach powinno być słychać wysiłek w trakcie mówienia.
- Nyxa przekręca „Wyglądasz na zmęczonego” (10). Montaż nie przywrócił naturalnej wymowy. Brakuje wiarygodnego strachu w 11, a pytanie w 26 brzmi nienaturalnie. Zachować dotychczasowe profile Nyxy i Braxa.
- W 02–03 za mało złości, w 08–09 za mało wściekłości. Komentator w 12 dobrze akcentuje koniec walki, lecz w 25 zbyt mocno podnosi głos w końcówce. W 29 i 31 wyraźnie słychać cięcia w „Wilk!”.
- W `studio/silnik.py` funkcja `perform` dopisuje wskazówki z prywatnej interpretacji roli do emocji kwestii. W odtworzonych zleceniach Nyxa ma się bać i powstrzymywać śmiech, a Brax ma równocześnie okazać i tłumić złość. Wskazówki do spokojnego komentarza po porażce każą też zakończyć go wybuchem radości. Przy poprawce zachować tożsamość głosu i tempo. Dla każdej kwestii podawać spójne wskazówki i przewidzieć czas na oddech. Przesłuchać wynik bez podglądu etykiet emocji.

### Druga próba do odsłuchu • 29.12.2026

Aktualny zwrot z `389795e` zastępuje pierwszą wersję. W tej samej próbie 9 postaci i 23 partii zmieniłem 27 z 31 kwestii. Pozostawiłem 01, 06, 22 i 27. Użyłem wyłącznie przypisanych głosów Sound, w tym dotychczasowych profili Braxa i Nyxy. Na gałęzi nadal brakuje `zadania/glosy_opis.csv`, więc nie mogłem porównać pozostałych siedmiu głosów z opisami z tego pliku.

- W 05, 23 i 24 słychać zadyszkę i przerwy na nabranie powietrza. W 07 Brax się śmieje, w 10 i 19 słychać krótki namysł, w 11 przestraszony szept Nyxy, w 21 okrzyk po nokaucie. Reakcje mieszczą się w tych samych kwestiach. Pliki tekstów, emocji, tempa i czasów wejść są bez zmian.
- Po powtórkach Sound wciąż zdarzały się przekręcone słowa i różnice barwy. W kilku miejscach łączyłem fragmenty ujęć tej samej postaci z próby. Przed akceptacją proszę szczególnie sprawdzić „zanim” Braxa (03), oba „wczoraj” Patryka (09), końcówkę „zmęczonego” (10), „ósma” Krova (15), „co” Nyxy (26) oraz naturalność połączeń 28+29 i 30+31 z „Wilk!”. W 09 i 29 nadal słychać montaż. W dialogu 14–19 warto porównać barwę Krova z 24. Przy odsłuchu ksywek połączyć pliki bez odstępu, bo oś z paczki rozstawia początki o 5 sekund.
- Po odsłuchu sprawdziłem odbiór wszystkich 31 WAV na pełnej liście 161 ról przed zamknięciem paczki. Pliki z GitHuba są identyczne z lokalnym zwrotem. Pozostałe paczki czekają na zgodę właściciela.

### Kierunek dla całej obsady po odsłuchu właściciela • 29.12.2026

Właściciel zaakceptował sposób zagrania emocji w drugiej próbie z `389795e` jako wzór dla wszystkich postaci. Zachować głosy Braxa i Nyxy. Dla każdej roli utrzymać rozpoznawalną barwę od zwykłej rozmowy po silne emocje. Uwagi do wymowy z poprzedniego wpisu pozostają aktualne.

- Brax 05 i 23 oraz Krov 24 łapią oddech podczas mówienia. Zwycięzca czuje ulgę, przegrany z trudem kończy zdanie. W spokojnej rozmowie Brax ma brzmieć swobodnie. W scenie 07 krótki śmiech wypada przed puentą.
- Nyxa 10 zatrzymuje się na ciche „hmm”, a w 11 przyspiesza i szepcze ze strachu. Pitbull 08 wybucha wściekłością. Komentator 21 reaguje spontanicznym „ooo”, po porażce w 25 ścisza głos. Nocą mówić wolniej. Śmiech, wahania i okrzyki dobierać do konkretnego zdarzenia. Zachować słowa i tempo z CSV.
- Odsłuchać każdą kwestię także bez etykiety emocji. Porównać tę samą osobę w różnych sytuacjach oraz sprawdzić wymowę, oddechy i połączenia z ksywkami. Poprawić ujęcia, w których giną słowa, zmienia się osoba albo nie słychać reakcji.

Przygotowanie w kopii roboczej objęło 42 paczki, 161 ról i 7438 kwestii. Wszystkie mają oznaczone emocje i tempo. W 351 kwestiach potrzebna jest zadyszka, w 104 strach. W paczce `20-kiler` plik `kiler_2f43b42f.wav` ma w tekście wyłącznie wielokropek. Proponuję krótkie zawahanie bez wypowiadania słów.

Do uwzględnienia przez Claude’a przed pełną sesją. W `silnik.py` funkcja `perform` nadal dołącza instrukcje z innej sceny, a w `partie.py` funkcja `payload` pobiera tylko pierwszy fragment każdej wypowiedzi. W roboczej kopii zachowałem tempo roli i emocji, wyłączyłem sprzeczne uwagi, wydzieliłem czas na reakcje i przeniosłem do partii wszystkie fragmenty wraz z przesunięciem czasu. Sprawdziłem zgodność słów oraz kolejność i czas fragmentów dla całej listy. Kod studia na gałęzi pozostał bez zmian. Nadal brakuje `zadania/glosy_opis.csv`.

Powyższe dotyczy sposobu gry głosem. Pełnej sesji nie rozpoczęto. Zgodnie z sekcją „Stan” rozpoczęcie wymaga datowanego wpisu Claude’a.
