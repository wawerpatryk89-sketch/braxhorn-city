# Głosy postaci: lista dla wykonawcy

Dziś całe miasto (124 osób) mówi trzema komputerowymi głosami ze zmienioną wysokością, dlatego brzmi to śmiesznie. Każda ważna osoba ma dostać własny głos, a reszta miasta kilkanaście różnych.

## Jak ma brzmieć
- Po polsku, naturalnie: oddech, emocja, tempo mowy jak u człowieka. Krzyk ma być krzykiem, a nie podgłoszoną mową.
- Nagrane z bliska, sucho: bez pogłosu, muzyki i szumu. Pogłos, odległość i głośność robi gra.
- Tekst dokładnie taki jak w tabeli. Wtrącenia („no”, „ej”) tylko jako dodatkowa wersja.
- Bez przyspieszania i zmiany wysokości gotowego głosu, to właśnie robi karykaturę.

## Męskie głosy są najważniejsze
Właściciel (26.12.2026): dużo obecnych głosów jest do wyrzucenia, szczególnie męskich, bo brzmią śmiesznie i miękko. To jest świat walk, siłowni i portu.
- Mężczyźni: niskie, dojrzałe, twarde głosy z klatki piersiowej, z chrypą i luzem ulicy. Bez cienkich, piskliwych i przesłodzonych.
- Zawodnicy, zadymiarze, bramkarze i policjanci: 25–50 lat, pewni siebie, czasem zmęczeni albo zdyszani.
- Uprzejmy kelner czy doradca też ma normalny męski głos, tylko spokojniejszy.
- Różnice między ludźmi mają wynikać z barwy, wieku i sposobu mówienia, nigdy z podnoszenia tonu.

## Prawa
- Narzędzie i głosy muszą mieć zgodę na użycie w **sprzedawanej grze**. Do każdej paczki dołącz plik `LICENCJA.txt`: nazwa narzędzia, plan, data.
- Głos prawdziwej osoby (także kogoś z ekipy) tylko za jej zgodą. Nie robić głosów znanych aktorów ani podobnych do nich.

## Pliki
- WAV, mono, 48 kHz, 16 bitów, szczyt −3 dB, cisza na początku i końcu najwyżej 0,05 s.
- Nazwa: `<głos>_<numer>.wav`, na przykład `patryk_93c50141.wav`. Numer jest w tabeli kwestii.
- Druga wersja tej samej kwestii: `patryk_93c50141_2.wav`. Dwie, trzy wersje przy krótkich okrzykach bardzo pomagają.
- Ruch ust gra zrobi sama z nagrania.
- Oddanie: `unity-tools/mistrzowie/windows/paczka_pc/zamknij.py`, gałąź `glosy-<nazwa>`, jak przy postaciach.

## Kolejność
1. Próbka: po 5 kwestii Patryka, Kamila, Kilera i Krova (męskie najpierw), do tego Monika. **Właściciel słucha i dopiero po jego zgodzie reszta.**
2. Ekipa właściciela.
3. Zawodnicy ligi.
4. Głosy dla reszty miasta.

## 1. Ekipa właściciela: każdy własny głos
| Głos | Osoba | Jaki jest |
|---|---|---|
| `patryk` | Patryk | Wesoły. Prowadzi salon Braxhorn Auto Premium. Mieszka z Moniką |
| `monika` | Monika | Wesoła. Prowadzi biuro nieruchomości w porcie. To dla niej lata samolot |
| `kamil` | Kamil | Spokojny. Prowadzi stację paliw z myjnią |
| `gitara` | Gitara | Luzak. Prowadzi dyskotekę PULS. Mieszka z Anetą |
| `aneta` | Aneta | Konkretna. Recepcja w Centrum Fitness. Mieszka z Gitarą |
| `kiler` | Kiler | Agresywny. Najlepszy na ustawkach. Pójdzie tylko za kimś, kto jedną już wygrał |
| `mateusz` | Mateusz | Cwany. Więcej gada, niż bije. Mieszka z Kilerem. Pogadaj z nim dziś i innego dnia |
| `ewa` | Ewa | Elegancka. Rano biuro nieruchomości w T12, potem ranczo z Wiechem i Martyną |
| `wiechu` | Wiechu | Gaduła. Prowadzi ranczo z Ewą i Martyną. Codziennie o 17:00 pokazują byki |
| `martyna` | Martyna | Wesoła. Prowadzi ranczo z Ewą i Wiechem. O 17:00 jest pokaz byków |
| `michal` | Michał | nowa postać, charakter poda właściciel |

## 2. Zawodnicy ligi: każdy własny głos
| Głos | Osoba | Jaki jest |
|---|---|---|
| `nyxa` | Nyxa | Pewna. Mieszka z Braxem. Trenuje codziennie, lubi promenadę i Marinę |
| `krov` | Krov | Twardy. Lew. Nie gada dużo, nie lubi przegrywać |
| `vexa` | Vexa | Szybka. Tygrysica. Najszybsze nogi w lidze |
| `danny` | Danny | Spokojny. Pięściarz. Spokojny, trenuje najwięcej z całej ligi |
| `nina` | Nina | Cicha. Sztuki walki od dziecka. Wstaje pierwsza, ćwiczy w parku |
| `bokser` | Bokser | Pyszny. Młody, pewny siebie. Mówi, że wszystkich położy w pierwszej rundzie |
| `pitbull` | Pitbull | Agresywny. Rzuca się od pierwszego gongu. Łatwo go sprowokować |
| `goryl` | Goryl | Silny. Najsilniejszy w lidze. Wolny, ale jeden cios wystarcza |
| `bulldog` | Bulldog | Uparty. Nie da się go cofnąć. Zawsze idzie do przodu |

## 3. Reszta miasta: wspólne głosy
Potrzeba **12 męskich** (`m3`–`m14`) i **10 kobiecych** (`k2`–`k11`), w różnym wieku i o różnej barwie. Przydział do osób robi gra. Dobrze, żeby wśród nich były: starszy portowiec, taksówkarz gaduła, bramkarz z niskim głosem, surowy policjant, elegancki kelner, pijak z baru, młody cwaniak, spokojny lekarz, starsza pani, energiczna instruktorka fitness, recepcjonistka, dziewczyna z imprezy.

## 4. Kwestie
Głos męski ma 241 kwestii, kobiecy 149. Osoba mówi tylko to, co jest dla jej płci. „Brax” to imię bohatera, czyta się „braks”.

| Numer | Kto | Tekst | Jak powiedzieć |
|---|---|---|---|
| `93c50141` | wszyscy | No cześć. | na ulicy, mimochodem, przyjaźnie |
| `802dfac8` | wszyscy | Dzień dobry. | na ulicy, mimochodem, przyjaźnie |
| `db2420ca` | wszyscy | O, Brax. Miło cię widzieć. | na ulicy, mimochodem, przyjaźnie |
| `78bd65af` | wszyscy | Siema. | na ulicy, mimochodem, przyjaźnie |
| `6516b54f` | wszyscy | Hej, co słychać? | na ulicy, mimochodem, przyjaźnie |
| `f3edefb0` | wszyscy | Widziałem twoją ostatnią walkę. | na ulicy, mimochodem, przyjaźnie |
| `51c08600` | wszyscy | Ładny dzień dzisiaj. | na ulicy, mimochodem, przyjaźnie |
| `0145ed72` | wszyscy | Spieszę się, pogadamy później. | na ulicy, mimochodem, przyjaźnie |
| `7fc30206` | mężczyźni | Czego chcesz? | niechętnie, przez zęby |
| `0a7a5b5c` | mężczyźni | No, słucham. | niechętnie, przez zęby |
| `3de42ac8` | mężczyźni | Tylko krótko. | niechętnie, przez zęby |
| `74b1b7f6` | mężczyźni | Nie mam czasu na głupoty. | niechętnie, przez zęby |
| `17905882` | mężczyźni | Te, ty! Co się gapisz? | zaczepnie, głośno, z pewnością siebie |
| `2a4d302d` | mężczyźni | Masz jakiś problem? | zaczepnie, głośno, z pewnością siebie |
| `177d14db` | mężczyźni | Zgubiłeś się, byczku? | zaczepnie, głośno, z pewnością siebie |
| `b2be8905` | mężczyźni | To jest nasza dzielnica. | zaczepnie, głośno, z pewnością siebie |
| `6741c7c5` | mężczyźni | No chodź tu, jak jesteś taki kozak. | zaczepnie, głośno, z pewnością siebie |
| `f5613059` | mężczyźni | Rogi ci przeszkadzają? | zaczepnie, głośno, z pewnością siebie |
| `fc42c5ad` | mężczyźni | Patrzcie, jaka gwiazda przyszła. | zaczepnie, głośno, z pewnością siebie |
| `55e85e6b` | mężczyźni | Przejście kosztuje. | zaczepnie, głośno, z pewnością siebie |
| `d9267a90` | mężczyźni | Boisz się, co? | zaczepnie, głośno, z pewnością siebie |
| `3b754ca6` | mężczyźni | Na ringu to każdy mądry. | zaczepnie, głośno, z pewnością siebie |
| `2b6bcd2a` | mężczyźni | Zaraz się policzymy. | cicho i groźnie, bez krzyku |
| `7e789648` | mężczyźni | Sam tego chciałeś. | cicho i groźnie, bez krzyku |
| `8df76367` | mężczyźni | No to dawaj. | cicho i groźnie, bez krzyku |
| `ddeb81b6` | mężczyźni | Teraz ci pokażę. | cicho i groźnie, bez krzyku |
| `fea03d54` | mężczyźni | Koniec gadania. | cicho i groźnie, bez krzyku |
| `0e527853` | mężczyźni | Dobra, idź już. | z góry, odchodząc |
| `dda7428b` | mężczyźni | Tym razem ci daruję. | z góry, odchodząc |
| `c4952cbb` | mężczyźni | Jeszcze się spotkamy. | z góry, odchodząc |
| `2013ab77` | mężczyźni | I tyle z ciebie. | z góry, odchodząc |
| `085e27c4` | mężczyźni | Dobra, dobra. Starczy. | zdyszany po walce, z bólem |
| `3526f831` | mężczyźni | Mocny jesteś, przyznaję. | zdyszany po walce, z bólem |
| `e7b25155` | mężczyźni | Już, koniec. Wygrałeś. | zdyszany po walce, z bólem |
| `5306eeb5` | mężczyźni | Tego się nie spodziewałem. | zdyszany po walce, z bólem |
| `a2eff575` | mężczyźni | I co teraz? | zdyszany, triumf |
| `562879c6` | mężczyźni | Leż i nie wstawaj. | zdyszany, triumf |
| `59a83a74` | mężczyźni | Następnym razem uważaj, do kogo mówisz. | zdyszany, triumf |
| `74904356` | mężczyźni | Masz moje słowo. Idę z tobą. | poważnie, z szacunkiem |
| `56e7334f` | mężczyźni | Szacunek. Od dzisiaj jesteśmy ekipą. | poważnie, z szacunkiem |
| `090cc00f` | mężczyźni | Dobra, wchodzę w to. | poważnie, z szacunkiem |
| `7bbe3fb3` | mężczyźni | Zadzwoń, jak będzie się działo. | poważnie, z szacunkiem |
| `bd76c2f6` | mężczyźni | Jeszcze cię nie znam. | chłodno |
| `0a8e1a90` | mężczyźni | Pogadamy jutro. | chłodno |
| `da8ce94b` | mężczyźni | Najpierw pokaż, co umiesz. | chłodno |
| `a56189c2` | mężczyźni | Może innym razem. | chłodno |
| `2836d3a3` | mężczyźni | Jestem za tobą. | krótko, pewnie |
| `7f28f4f4` | mężczyźni | Prowadź. | krótko, pewnie |
| `1c6b4f3b` | mężczyźni | Dokąd idziemy? | krótko, pewnie |
| `dc9f119c` | mężczyźni | Spokojnie, pilnuję pleców. | krótko, pewnie |
| `b1a5445c` | mężczyźni | Czterech na czterech. Bez sprzętu. | poważnie, przed bójką |
| `75466484` | mężczyźni | Przyszliście. Szacunek. | poważnie, przed bójką |
| `66aab00c` | mężczyźni | No to lecimy. | poważnie, przed bójką |
| `04f40a17` | mężczyźni | Leżącego nie ruszamy. | poważnie, przed bójką |
| `c92763ee` | mężczyźni | Dawaj! | krzyk z całych sił |
| `7e3f864a` | mężczyźni | Chodź! | krzyk z całych sił |
| `2c1725e8` | mężczyźni | Teraz! | krzyk z całych sił |
| `aa1431f5` | mężczyźni | Na nich! | krzyk z całych sił |
| `b9657279` | wszyscy | Dawaj, robimy sparing. | na sali, energicznie |
| `344d8372` | wszyscy | Dobra, pokaż, co masz. | na sali, energicznie |
| `e1fd7ff2` | wszyscy | Rozgrzany? To wchodzimy. | na sali, energicznie |
| `219c6954` | wszyscy | Tylko na serio, bez głaskania. | na sali, energicznie |
| `01050639` | wszyscy | Teraz nie, mam przerwę. | zmęczony po treningu |
| `ea749cd5` | wszyscy | Przyjdź, jak będę trenować. | zmęczony po treningu |
| `3407bcaf` | wszyscy | Złap mnie na sali. | zmęczony po treningu |
| `e9396bc8` | wszyscy | Dobra robota. | zdyszany, z uśmiechem |
| `a1db0af4` | wszyscy | Niezły jesteś. | zdyszany, z uśmiechem |
| `41c299aa` | wszyscy | Dzięki, dużo mi to dało. | zdyszany, z uśmiechem |
| `277662b8` | wszyscy | Jutro powtórka. | zdyszany, z uśmiechem |
| `3b4aa9ce` | wszyscy | Widzimy się w klatce. | pewny siebie zawodnik |
| `3859d0fc` | wszyscy | Dzisiaj wieczorem walka. Przyjdź. | pewny siebie zawodnik |
| `7f6b729b` | wszyscy | Mam formę życia. | pewny siebie zawodnik |
| `3c8570ed` | wszyscy | W tej lidze nie ma słabych. | pewny siebie zawodnik |
| `44d9a31f` | mężczyźni | Spokojnie, tu ma być porządek. | bramkarz: głośno, stanowczo, przy muzyce |
| `dd95ab70` | mężczyźni | Proszę wchodzić po kolei. | bramkarz: głośno, stanowczo, przy muzyce |
| `13861fe7` | mężczyźni | Dzisiaj nie wejdziesz. | bramkarz: głośno, stanowczo, przy muzyce |
| `723ecac0` | mężczyźni | Dobry wieczór, zapraszam. | bramkarz: głośno, stanowczo, przy muzyce |
| `7645099c` | mężczyźni | Koniec imprezy, idziesz do domu. | bramkarz: głośno, stanowczo, przy muzyce |
| `23f10704` | mężczyźni | Rozejść się. | bramkarz: głośno, stanowczo, przy muzyce |
| `f36457fb` | mężczyźni | Proszę zachować spokój. | służbowo, spokojnie |
| `d9677994` | mężczyźni | Wszystko w porządku? | służbowo, spokojnie |
| `8164f49a` | mężczyźni | Miłego dnia. | służbowo, spokojnie |
| `a2a8ba29` | mężczyźni | Rozchodzimy się, nie ma tu nic do oglądania. | służbowo, spokojnie |
| `4426f13b` | mężczyźni | Stój! Policja! | krzyk w biegu |
| `3d0751f2` | mężczyźni | Nie uciekaj! | krzyk w biegu |
| `a35909ba` | mężczyźni | Zatrzymaj się! | krzyk w biegu |
| `dd9f5d5a` | mężczyźni | Ręce na widoku! | krzyk w biegu |
| `e5573518` | mężczyźni | Mam cię. Jesteś zatrzymany. | zdyszany po pościgu |
| `e2a3fc32` | mężczyźni | Koniec biegania. Idziesz z nami. | zdyszany po pościgu |
| `1715f666` | mężczyźni | Uciekł nam. | do radia, zrezygnowany |
| `8b9e44cd` | mężczyźni | Zgubiliśmy go. Wracamy. | do radia, zrezygnowany |
| `b43118f3` | mężczyźni | Posiedzisz i ochłoniesz. | surowo |
| `eb8b1cff` | mężczyźni | Jesteś wolny. Nie chcę cię tu więcej widzieć. | surowo |
| `a792ff5f` | wszyscy | Halo, policja? Biją się tutaj! | zdenerwowany, do telefonu |
| `e99ce0c6` | wszyscy | Proszę szybko przyjechać, jest bójka. | zdenerwowany, do telefonu |
| `871bc52f` | wszyscy | Dzwonię na policję! | zdenerwowany, do telefonu |
| `cd9940bf` | wszyscy | Policja? Tu jest jakaś ustawka. | zdenerwowany, do telefonu |
| `dda20d81` | mężczyźni | Policja! W nogi! | krzyk, panika |
| `6af85a38` | mężczyźni | Spadamy, jadą! | krzyk, panika |
| `c7077ccf` | mężczyźni | Uciekaj, radiowóz! | krzyk, panika |
| `7dd2b2d1` | wszyscy | Konie nakarmione, można odpocząć. | swojsko, spokojnie |
| `8fbb7583` | wszyscy | Na ranczu zawsze jest robota. | swojsko, spokojnie |
| `9e5a7c0c` | wszyscy | Wpadnij do nas na ranczo. | swojsko, spokojnie |
| `5a513707` | mężczyźni | Bilety na dzisiejszą galę! | kasjer na dworcu, uprzejmie, rutynowo |
| `f3948e89` | mężczyźni | Trzy walki dziennie, kto nie był, niech żałuje! | kasjer na dworcu, uprzejmie, rutynowo |
| `bb3d0f44` | mężczyźni | Ostatnie miejsca przy klatce! | kasjer na dworcu, uprzejmie, rutynowo |
| `2ac47399` | wszyscy | Zaraz zaczyna się pokaz byków! | podekscytowany |
| `b6410896` | wszyscy | Chodź bliżej, będzie lepiej widać. | podekscytowany |
| `fcacce16` | wszyscy | Ale wielki! | podekscytowany |
| `5b1066d8` | wszyscy | Codziennie przychodzę i dalej robi wrażenie. | podekscytowany |
| `1b776e34` | wszyscy | Dzień dobry, w czym mogę pomóc? | uprzejmie |
| `25a10e4b` | wszyscy | Zapraszam, proszę się rozejrzeć. | uprzejmie |
| `4d53d219` | wszyscy | Już do pana podchodzę. | uprzejmie |
| `8164f49a` | wszyscy | Miłego dnia. | uprzejmie |
| `cb0d8542` | mężczyźni | Dobry wieczór, stolik czeka. | elegancko |
| `02cd4412` | mężczyźni | Polecam dzisiaj rybę. | elegancko |
| `67bf78c7` | mężczyźni | Zaraz przyniosę kartę. | elegancko |
| `bf28ecf0` | wszyscy | Co podać? | swobodnie, przy muzyce |
| `d4531dc0` | wszyscy | Dla ciebie to samo co zwykle? | swobodnie, przy muzyce |
| `ad27134c` | wszyscy | Na zdrowie. | swobodnie, przy muzyce |
| `8c5f5383` | wszyscy | Proszę usiąść, zaraz zbadam. | spokojnie, rzeczowo |
| `9fcf260e` | wszyscy | Trzeba trochę odpocząć. | spokojnie, rzeczowo |
| `861fcd25` | wszyscy | Następny, proszę. | spokojnie, rzeczowo |
| `d7b914a5` | wszyscy | Ten model ma sześćset koni. | sprzedawca: z zachętą |
| `87137b9f` | wszyscy | Zapraszam na jazdę próbną. | sprzedawca: z zachętą |
| `73c6bfd9` | wszyscy | Lakier na zamówienie, skóra też. | sprzedawca: z zachętą |
| `e0044fdc` | mężczyźni | Ręce wyżej! | krzyczy z narożnika |
| `60478912` | mężczyźni | Pracuj na nogach. | krzyczy z narożnika |
| `7c7f3f26` | mężczyźni | Oddychaj! | krzyczy z narożnika |
| `20b17547` | mężczyźni | Jeszcze jedna runda. | krzyczy z narożnika |
| `437ebdc4` | mężczyźni | Dobrze, właśnie tak. | krzyczy z narożnika |
| `8202551d` | wszyscy | Woda jest super. | leniwie, wakacyjnie |
| `02b50bf5` | wszyscy | Podaj krem. | leniwie, wakacyjnie |
| `1d5fb983` | wszyscy | Ale dzisiaj grzeje. | leniwie, wakacyjnie |
| `7afdddc8` | wszyscy | Kto idzie pływać? | leniwie, wakacyjnie |
| `8a2d41b4` | wszyscy | Zostajemy do wieczora. | leniwie, wakacyjnie |
| `8c9ae708` | wszyscy | Moja! | krótki okrzyk w grze |
| `c56c8553` | wszyscy | Dobra! | krótki okrzyk w grze |
| `42d57d69` | wszyscy | Podaj! | krótki okrzyk w grze |
| `2f0f878c` | wszyscy | Mam! | krótki okrzyk w grze |
| `82ae50e6` | wszyscy | Aut! | krótki okrzyk w grze |
| `bce85114` | wszyscy | Piękna piłka! | krótki okrzyk w grze |
| `f0afeea4` | wszyscy | Głośniej! | krzyk przy muzyce |
| `e76fdbb9` | wszyscy | Uwielbiam ten numer. | krzyk przy muzyce |
| `c9a6de13` | wszyscy | Chodź tańczyć! | krzyk przy muzyce |
| `ef587ba6` | wszyscy | Ale jest klimat. | krzyk przy muzyce |
| `c8b53f6a` | mężczyźni | Ja jestem zupełnie trzeźwy. | pijany, wolno, niewyraźnie |
| `4374bb9d` | mężczyźni | Gdzie ja zaparkowałem? | pijany, wolno, niewyraźnie |
| `53cabb51` | mężczyźni | Kocham was wszystkich. | pijany, wolno, niewyraźnie |
| `14f89a31` | mężczyźni | Jeszcze jeden i idę. | pijany, wolno, niewyraźnie |
| `25db4cfb` | wszyscy | Dawaj, dawaj! | krzyk z trybun |
| `7a0e5bae` | wszyscy | Brawo! | krzyk z trybun |
| `b5f3c808` | wszyscy | Kończ go! | krzyk z trybun |
| `2e17656f` | wszyscy | Jeszcze, jeszcze! | krzyk z trybun |
| `9f7101f2` | wszyscy | Ale cios! | krzyk z trybun |
| `47f591c0` | wszyscy | Brax! Brax! Brax! | krzyk z trybun |
| `a9c2d56d` | wszyscy | Co ty robisz? | przerażony |
| `c70d72a1` | wszyscy | Zostaw mnie! | przerażony |
| `14e476ac` | wszyscy | Pomocy! | przerażony |
| `a4a020ab` | wszyscy | Zwariowałeś? | przerażony |
| `4e259780` | mężczyźni | Dokąd jedziemy? | gadatliwy kierowca |
| `1ffaf5c7` | mężczyźni | Zapraszam do środka. | gadatliwy kierowca |
| `36acf630` | mężczyźni | Jesteśmy na miejscu. | gadatliwy kierowca |
| `460583eb` | mężczyźni | Szybko dojedziemy, dzisiaj luźno. | gadatliwy kierowca |
| `c06233cf` | wszyscy | Tak, już idę. | rozmowa przez telefon, z przerwami |
| `dc5b1088` | wszyscy | Nie, jeszcze nie jadłem. | rozmowa przez telefon, z przerwami |
| `b5018bd4` | wszyscy | Dobrze, to do wieczora. | rozmowa przez telefon, z przerwami |
| `44cf893a` | wszyscy | Zadzwonię za godzinę. | rozmowa przez telefon, z przerwami |
| `1ea3e07e` | wszyscy | Co ty mówisz? Naprawdę? | rozmowa przez telefon, z przerwami |
| `466f33b2` | Nyxa | No, jesteś wreszcie. | tylko Nyxa: ciepło, trochę zaczepnie |
| `0f45109a` | Nyxa | Idę na trening, idziesz ze mną? | tylko Nyxa: ciepło, trochę zaczepnie |
| `0b20b929` | Nyxa | Kolacja o ósmej, pamiętaj. | tylko Nyxa: ciepło, trochę zaczepnie |
| `f032f3b2` | Nyxa | Uważaj na siebie, Brax. | tylko Nyxa: ciepło, trochę zaczepnie |
| `b9acd3b5` | Nyxa | Dzisiaj ty gotujesz. | tylko Nyxa: ciepło, trochę zaczepnie |

## 5. Rozmowy między ludźmi
Dwie osoby mówią na zmianę. Każdy głos nagrywa wszystkie, bo gra dobiera pary sama. Ton: zwykła rozmowa na ulicy.

| Rozmowa | Numer | Tekst |
|---|---|---|
| 1 | `d8fb2c23` | Idziesz dzisiaj na walki? |
| 1 | `f92982b6` | Pewnie. Krov ma walczyć. |
| 1 | `d9c7dc02` | On jest nie do zatrzymania. |
| 1 | `20bd9771` | Zobaczymy. Brax też jest w formie. |
| 2 | `00e73716` | Byłeś już w nowej siłowni? |
| 2 | `107e3a75` | Tak, wczoraj. Sprzęt jest pierwsza klasa. |
| 2 | `1fc48473` | I ile kosztuje karnet? |
| 2 | `3cab996a` | Warto. Trenują tam zawodnicy z ligi. |
| 3 | `4b3d9ed2` | Widziałeś ten samolot nad miastem? |
| 3 | `06840622` | Ten z banerem? Widziałem. |
| 3 | `6ebb73f6` | Ktoś musi ją bardzo kochać. |
| 3 | `e4efa148` | Też bym tak chciała. |
| 4 | `168d32d9` | Wczoraj pod dyskoteką znowu była awantura. |
| 4 | `460b3de4` | Kto tym razem? |
| 4 | `c9cf55aa` | Ci sami co zawsze. Ochrona ich pogoniła. |
| 4 | `d04b0a8e` | Lepiej omijać to miejsce po północy. |
| 5 | `3b0e4fff` | Jadłeś w tej restauracji przy porcie? |
| 5 | `2aa5fa1d` | W Marinie? Ryba była świetna. |
| 5 | `c3c08c29` | To zarezerwuję stolik na jutro. |
| 5 | `1ec9e68a` | Weź taras, jest widok na morze. |
| 6 | `6f51d5a4` | Kupuję nowy samochód. |
| 6 | `3949f733` | Znowu? Dopiero co miałeś nowy. |
| 6 | `35927b0d` | Ale ten ma sześćset koni. |
| 6 | `d8bae04f` | I gdzie ty nim pojedziesz, na plażę? |
| 7 | `98ddc0ea` | Gdzie teraz mieszkasz? |
| 7 | `06dba11e` | W apartamentowcu, dziesiąte piętro. |
| 7 | `080e9a9d` | Ładny widok pewnie. |
| 7 | `1562ddb0` | Najlepszy w mieście. |
| 8 | `65c61ab9` | Znowu przegrałem w kasynie. |
| 8 | `253d5cf4` | Mówiłem ci, nie graj na automatach. |
| 8 | `a1de070f` | Jeszcze się odegram. |
| 8 | `70074991` | Każdy tak mówi. |
| 9 | `6db81dec` | Jak tam w pracy? |
| 9 | `2d7e33b5` | Dużo roboty, ale nie narzekam. |
| 9 | `e9e4a3e2` | To chodź wieczorem na promenadę. |
| 9 | `505d380a` | Dobra, będę o siódmej. |
| 10 | `890c8c2a` | Podobno w lesie przy dworcu się biją. |
| 10 | `fd24a601` | Ustawki. Lepiej tam nie chodzić. |
| 10 | `aafd6375` | Policja nic nie robi? |
| 10 | `6c5eb97e` | Zanim przyjadą, nikogo już nie ma. |
| 11 | `3f62619b` | Ale dzisiaj ciepło. |
| 11 | `872a6a5b` | Idealnie na plażę. |
| 11 | `a72a50b1` | DJ gra od rana. |
| 11 | `44ab3d23` | To bierz ręcznik i idziemy. |
| 12 | `c8bf8754` | Kto według ciebie wygra ligę? |
| 12 | `929c23c8` | Stawiam na Goryla. |
| 12 | `5e5e068a` | Za wolny. Vexa go wypunktuje. |
| 12 | `058f496b` | Zakład? |
| 13 | `fd6d6d83` | Zgubiłam klucze do mieszkania. |
| 13 | `d8e1371a` | Znowu? Zapytaj w recepcji. |
| 13 | `328bab86` | Już pytałam, nie ma. |
| 13 | `f445d4e6` | To zostały u mnie, wczoraj leżały na stole. |
| 14 | `727587ff` | Autobus znowu stał w korku. |
| 14 | `7caf5016` | Weź taksówkę, szybciej będzie. |
| 14 | `bb19152d` | Heniek jeździ jak wariat. |
| 14 | `12856642` | Ale zawsze dojeżdża. |
| 15 | `65655d46` | Pływałeś dzisiaj? |
| 15 | `bd5f2ef9` | Rano, przed śniadaniem. |
| 15 | `e51711f1` | Zimna była? |
| 15 | `691184c2` | Tylko na początku. |
| 16 | `a3cb303a` | Moja córka chce trenować boks. |
| 16 | `be53f8e2` | To dobrze. Zapisz ją do Mazura. |
| 16 | `34457b76` | On nie jest za surowy? |
| 16 | `c05e0ff7` | Surowy, ale dobry. |
| 17 | `d4377e7b` | Wiesz, że Brax i Nyxa mieszkają razem? |
| 17 | `41ca66eb` | Wszyscy to wiedzą. |
| 17 | `31ab4f25` | Ładna z nich para. |
| 17 | `334562f4` | Tylko nikt im tego nie powie w twarz. |
| 18 | `8de4e488` | Idziemy potem na lody? |
| 18 | `e39af958` | Dopiero co jadłeś obiad. |
| 18 | `7cdac43e` | Na lody zawsze jest miejsce. |
| 18 | `00a1dd82` | Dobra, ale ty stawiasz. |

Głosy w metrze, na dworcu i u sprzedawców na plaży są osobno i na razie zostają. Kwestie do misji i filmu dojdą później, tym samym sposobem.
