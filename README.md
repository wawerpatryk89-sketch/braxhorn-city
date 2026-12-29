GŁOSY Z ELEVENLABS, PACZKA PRÓBNA (28.12.2026)

Trzy paczki, razem 159 różnych osób i 950 kwestii, na razie tylko po polsku:
- pc/glosy-elevenlabs.json: 89 głosów prosto z ElevenLabs, 526 kwestii
- pc/glosy-mieszkancy2.json: 58 dodatkowych mieszkańców, 343 kwestie (m41-m75 i k25-k47)
- pc/glosy-brax-michal.json: Brax, Michał i 10 mieszkańców (m76-m85), 81 kwestii

Druga paczka to lekkie przeróbki głosów mieszkańców z pierwszej: trochę niżej i z innym rozmiarem gardła. Właściciel zdecydował o tym 28.12 o 17:46, choć GLOSY_LISTA.md odradza zmianę wysokości. Z którego głosu jest przeróbka, pisze w spis.csv. Oryginału i jego przeróbki lepiej nie stawiać obok siebie, bo mówią te same kwestie.
WAV, mono, 48 kHz, 16 bitów, szczyt -3 dB. Nazwy według GLOSY_LISTA.md: <głos>_<numer>.wav
Pliki leżą w GlosyElevenLabs/Resources/ZycieMM/Glosy, czyli tam, skąd czyta je BraxGlosy.cs. Spis wszystkich paczek: spis.csv obok tego pliku.

CHARAKTERY I TEKSTY: charaktery.json (28.12.2026, komplet)
Wszystkie 129 osób jest gotowych: Liga 12, Znajomi 9, Mieszkańcy 108. Każda ma kartę, plan na 3 dni, reakcje na deszcz i policję, opis głosu i kwestie po polsku i angielsku. Razem 5647 zdań i 197 rozmów, a z dodatkowymi działami 7582 zdania. Karty są wymyślone na potrzeby gry i nie opisują prawdziwych osób.
plan_miasta.txt: ten sam plan dnia w formacie plan.txt, do wklejenia (128 osób po 3 dni).
Dział silnik_zycia w charaktery.json: jak mieszkańcy mają działać (kolejność decyzji, godziny otwarcia, obsada, deszcz, policja, rozmowy, testy). Lista rzeczy do sprawdzenia w Unity jest na końcu działu.
Przy każdej kwestii jest pole emocja i tempo (1,22 = o 22% szybciej). Kto się wścieka, mówi szybciej; 17 najspokojniejszych osób w złości cichnie i zwalnia. Opisy gry są w dziale emocje.
Dział po_walce: co po kolei mówią sędzia, komentator, zwycięzca i pokonany i co ma być na ekranie (kto wygrał, kto przegrał, jak). Sędzia ma każdą parę, oba narożniki, każde imię i każdy koniec walki. Dział gra_w_sieci: zasady i kwestie, gdy dwóch graczy bierze tę samą postać albo ktoś się rozłączy. W Unity jeszcze niezrobione.
Dział kreator: postać robiona przez gracza. Nick jest tylko na ekranie, sędzia mówi ksywkę wybraną z listy 100, a postać dostaje jeden z 8 głosów (dodatkowe 507 kwestii, poza liczbą 5592).
Dział sceny: Brax i Nyxa razem na mieście. Zaczepka, spojrzenie, pytanie, odpowiedź i akcja w 13 wersjach, odpuszczanie, bójka, po bójce, zwykłe spacery oraz scena z rękawicami, gdy los da ich parę (nie walczą ze sobą).
Dział miejsca: obsługa i klient w każdym miejscu (kasyno z każdą grą i liczbami, biuro nieruchomości, bary, sklepy, bank, hotel, szpital, komisariat, salon, stacja, taxi, tor, port).
Dział sklepy (29.12): stacja paliw i BRAXHORN MARKET. Tankowanie, cała rozmowa przy hot dogu, kawa, kasa, dzienna i nocna zmiana.
Dział tlum: zwykli ludzie bez imienia w każdym miejscu, 12 wspólnych głosów, rozmowy i przypadkowe zaczepki Braxa. Trybuny tylko krótko krzyczą.
Dział grupki_na_ustawki: 12 zadymiarzy, Portowi, Blokowi i Nocni. Dział zapowiedz_gali: teksty z GLOSY_ZAPOWIADAJACY.md.
wyspa_teksty_na_pozniej.json: szkic tekstów na wyspę, odłożony przez właściciela 28.12. Nie nagrywać i nie wkładać, dopóki nie wróci do tematu.
Pole rekwizyt przy kwestii: bez tego przedmiotu na scenie kwestię pominąć. Wyglądu i ruchów postaci nie zmieniać.
To same teksty: nic z tego nie jest nagrane i czeka na zgodę właściciela. Właściciel wybiera jeszcze między ElevenLabs a Sound z ChatGPT (gałąź glosy-sound-pl).

WAŻNE: to nagrania z darmowego planu, tylko do prób w grze, nie do sprzedaży. Szczegóły w LICENCJA.txt.

Kto jest w paczce
- Główne postacie, wersje wybrane przez właściciela 28.12: patryk, monika, kamil, kiler, mateusz, gitara, aneta, wiechu, ewa, martyna, krov, nyxa, pitbull, vexa, goryl, danny, bokser, nina, bulldog
- brax: wersja 1, wskazana przez właściciela 28.12 o 18:20 („chyba 1”, więc może się jeszcze zmienić)
- michal: wersja 1, dobrana przez czat od głosów na polecenie właściciela
- Arena: zap, komentator, sedzia (wybrane) oraz zap2, zap3, komentator2, komentator3, sedzia2, sedzia3 (zapasowe, np. na Arenę Dwa)
- Mieszkańcy: m3-m85 (mężczyźni) i k2-k47 (kobiety). Właściciel chce jak najwięcej różnych osób, więc jest ich więcej niż na liście (m3-m14, k2-k11). Przydział w grze trzeba poszerzyć. m76-m83 to niewybrane wersje Braxa, m84-m85 to niewybrane wersje Michała. Najbliżej Braxa brzmi m83, lepiej nie stawiać go obok niego.

Czego brakuje
- Angielskiego oraz reszty kwestii. Każdy głos ma na razie od 5 do 8 kwestii.
- Zapisu na koncie: darmowy plan mieści 3 głosy (BRAX Zapowiadacz, BRAX Patryk, BRAX Krov). Reszta ma w spisie id wersji.

Nazwy bez numeru z listy (np. komentator_to_jest_nokaut) to kwestie, których na listach nie ma.
Nie sprawdzono: brzmienia w Unity, ruchu ust, sklejania zapowiedzi. Kwestie z uwagą „do odsłuchu” automat słabo zrozumiał.
Jeśli w projekcie są już pliki o tych samych nazwach, stare trzeba usunąć, inaczej gra może wczytać stary głos.
