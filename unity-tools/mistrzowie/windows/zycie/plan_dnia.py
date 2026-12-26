"""PLAN DNIA MIESZKAŃCÓW MIASTA MISTRZÓW (właściciel 22.12.2026: „Każdy NPC ma być zaprogramowany… Nikt nie ma chodzić losowo… ułóż każdemu plan na 3 dni,
żeby codziennie robił co innego”). Każda osoba: imię, charakter, dom, zajęcie, strój i trzy różne dni; po trzecim dniu wraca pierwszy.
Zasada stroju: kto nie ma ubrania na miasto (same spodenki, strój kąpielowy), bywa tylko na plaży, promenadzie, siłowni, w sali treningowej i na arenie.
Wynik: Assets/Windows/Zycie/Resources/ZycieMM/plan.txt. Uruchomienie bez parametrów zapisuje i sprawdza."""
import os, sys
TU = os.path.dirname(os.path.abspath(__file__))
WYNIK = os.path.join(TU, *['..'] * 4, 'unity-city', 'Assets', 'Windows', 'Zycie', 'Resources', 'ZycieMM', 'plan.txt')

# miejsce: rodzaj | x0 z0 x1 z1 w metrach planu (albo nazwa obiektu w scenie) | czy strój plażowy / sportowy ujdzie | opis dla gracza
MIEJSCA = {
    'T04': ('dom', (858, 540, 882, 600), 0, 'apartamentowiec T04'), 'T05': ('dom', (1028, 540, 1052, 600), 0, 'apartamentowiec T05'),
    'T06': ('dom', (840, 438, 900, 462), 0, 'apartamentowiec T06'), 'T07': ('dom', (1010, 438, 1070, 462), 0, 'apartamentowiec T07'),
    'P1': ('dom', 'MIASTO MISTRZÓW | DOM PÓŁNOC 01', 0, 'Osiedle Północ, dom 1'), 'P2': ('dom', 'MIASTO MISTRZÓW | DOM PÓŁNOC 02', 0, 'Osiedle Północ, dom 2'),
    'P3': ('dom', 'MIASTO MISTRZÓW | DOM PÓŁNOC 03', 0, 'Osiedle Północ, dom 3'), 'P4': ('dom', 'MIASTO MISTRZÓW | DOM PÓŁNOC 04', 0, 'Osiedle Północ, dom 4'),
    'P5': ('dom', 'MIASTO MISTRZÓW | DOM PÓŁNOC 05', 0, 'Osiedle Północ, dom 5'),
    'WILLA': ('dom', 'MIASTO MISTRZÓW | WILLA X1130 V03', 0, 'willa Patryka i Moniki przy X1130'), 'RANCZO_DOM': ('dom', 'MIASTO MISTRZÓW | DOM RODZINY WAWERÓW', 0, 'dom Wawerów na wzgórzu'), 'RANCZO': ('ulica', (264, 1082, 336, 1132), 0, 'ranczo Wawerów'), 'BYKI': ('byki', 'BraxChampionsPokazWawer', 0, 'trybuny przy oborze Wawerów'),
    'BIURO': ('wnetrze', (799, -117, 813, -101), 0, 'biuro nieruchomości Moniki'), 'BIURO_T12': ('wnetrze', (590, 453, 606, 471), 0, 'biuro nieruchomości w T12'),
    'HOTEL': ('wnetrze', (1008, 690, 1052, 730), 0, 'Hotel Sobczak'),
    'SILOWNIA': ('wnetrze', (990, 364, 1070, 397), 1, 'Centrum Fitness'), 'AKADEMIA': ('wnetrze', (219, 25, 251, 50), 1, 'Akademia MMA'),
    'BOKS': ('wnetrze', (1068, 746, 1104, 784), 1, 'Sala Bokserska'), 'ARENA2': ('wnetrze', (214, 457, 274, 500), 1, 'Arena 2'), 'ARENA1': ('wnetrze', (545, 735, 655, 850), 1, 'Champion Arena'),
    'PULS': ('wnetrze', (702, 117, 738, 141), 0, 'dyskoteka PULS'), 'PULS_BAR': ('wnetrze', (692, 107, 748, 150), 0, 'bar w PULS'), 'PRZED_PULS': ('ulica', (707, 90, 733, 103), 0, 'przed dyskoteką PULS'),
    'KASYNO': ('wnetrze', (460, 440, 530, 490), 0, 'kasyno'), 'SALON': ('wnetrze', (1054, 270, 1100, 300), 0, 'salon Braxhorn Auto Premium'),
    'MARINA': ('wnetrze', (838, -117, 886, -94), 0, 'restauracja Marina'), 'KOMISARIAT': ('wnetrze', (300, 400, 372, 452), 0, 'komisariat'), 'PRZED_KOMISARIAT': ('ulica', (376, 418, 398, 432), 0, 'przed komisariatem'),
    'SZPITAL': ('wnetrze', (222, 552, 350, 600), 0, 'szpital'), 'GALERIA': ('wnetrze', (870, 130, 1010, 220), 0, 'Galeria Główna'), 'BANK': ('wnetrze', (845, 780, 925, 850), 0, 'bank'),
    'DWORZEC': ('wnetrze', (205, 120, 265, 150), 0, 'dworzec'), 'STACJA': ('ulica', (258, 350, 292, 374), 0, 'stacja paliw'), 'RYNEK': ('ulica', (912, 258, 1010, 312), 0, 'plac przed galerią'),
    'PARK': ('ulica', (152, 277, 318, 311), 0, 'Park Centralny'), 'LAS': ('ulica', (200, 208, 300, 270), 0, 'las przy dworcu'), 'POLANA': ('ulica', (309, 231, 327, 249), 0, 'polana w lesie'),
    'MOST': ('ulica', (28, 181, 46, 193), 0, 'pod wiaduktem'), 'DACH': ('dach', (0, 0, 1200, 1000), 0, 'dach'),
    'PROMENADA_Z': ('ulica', (90, -145, 420, -127), 1, 'promenada zachodnia'), 'PROMENADA_S': ('ulica', (420, -145, 720, -127), 1, 'promenada'), 'PROMENADA_W': ('ulica', (720, -145, 1080, -127), 1, 'promenada przy porcie'),
    'KAWIARNIA': ('ulica', (133, -127, 147, -120), 1, 'kawiarnia przy promenadzie'), 'LODY': ('ulica', (208, -127, 222, -120), 1, 'lodziarnia'), 'PIZZA': ('ulica', (283, -127, 372, -120), 1, 'pizzeria przy promenadzie'),
    'BURGER': ('ulica', (433, -127, 522, -120), 1, 'burgery przy promenadzie'), 'BAR': ('ulica', (683, -127, 784, -120), 1, 'bar przy promenadzie'), 'KEBAB': ('ulica', (858, -127, 872, -120), 1, 'kebab przy promenadzie'),
    'PLAZA': ('piasek', (470, -214, 585, -178), 1, 'plaża'), 'PLAZA2': ('piasek', (345, -216, 460, -199), 1, 'plaża przy wieży ratownika'), 'MORZE': ('woda', (480, -247, 600, -237), 1, 'morze'),
    'SIATKA': ('piasek', (531, -211, 551, -201), 1, 'boisko do siatkówki'), 'DJ_PLAZA': ('piasek', (611, -206, 634, -194), 1, 'scena Sunset na plaży'), 'PORT': ('ulica', (815, -145, 1000, -128), 0, 'port'),
    'TOR': ('ulica', (-150, 940, -34, 1000), 0, 'tor kładów'), 'REJS': ('ulica', (1090, -168, 1108, -150), 0, 'wycieczkowiec AURELIA'), 'JACHT': ('morze', (0, 0, 1, 1), 1, 'jacht'), 'MOTOROWKA': ('morze', (0, 0, 1, 1), 1, 'motorówka'), 'TRASA': ('auto', (0, 0, 1, 1), 0, 'w trasie'),
}
AUTA = ['s2_spider_bx10008', 'graphite_bx10014', 'roadster_bx10009', 'metalik_bx10010', 'hypergt_bx10018', 'grancoupe_bx10019', 'taxi_bx10005']
OSOBY = []
def os_(id, imie, model, char, rola, dom, dni, trening='', plaza='', wz=1.78, glos='m1', ton=1., auto='', chod='', opis=''):
    OSOBY.append(dict(id=id, imie=imie, model=model, trening=trening, plaza=plaza, char=char, rola=rola, dom=dom, dni=dni, wz=wz, glos=glos, ton=ton, auto=auto, chod=chod, opis=opis))

# ------------------------------------------------ BRAX I NYXA: mieszkają razem w T05
os_('nyxa', 'Nyxa', 'nyxa1', 'pewna', 'zawodnik', 'T05', [
    '6 T05 dom; 7.5 SILOWNIA trening; 10 T05 dom; 11 GALERIA zakupy; 13 MARINA je; 15 PROMENADA_S spacer; 17 AKADEMIA worek; 19.5 T05 dom; 21 PROMENADA_W spacer; 23 T05 spi',
    '6 T05 dom; 7 PROMENADA_Z biega; 9 KAWIARNIA kawa; 10.5 AKADEMIA sparing; 13 PLAZA opala; 15 MORZE plywa; 16 PLAZA opala; 18 T05 dom; 19.5 RYNEK rozmawia; 21.5 T05 spi',
    '6 T05 dom; 8 PARK biega; 10 SILOWNIA trening; 12.5 SALON oglada; 14 BURGER je; 16 BOKS worek; 18.5 T05 dom; 20 MARINA je; 22 PULS tanczy; 24.5 T05 spi'],
    trening='nyxa2', plaza='nyxa3', wz=1.80, glos='k1', ton=.94, auto='roadster_bx10009', chod='ChodK3', opis='Mieszka z Braxem. Trenuje codziennie, lubi promenadę i Marinę.')
# ------------------------------------------------ LIGA: dziesiątka zawodników (Brax to gracz)
os_('krov', 'Krov', 'krov2', 'twardy', 'zawodnik', 'T07', [
    '6 T07 dom; 8 AKADEMIA worek; 10.5 T07 dom; 12 KASYNO automaty; 14.5 MARINA je; 16.5 AKADEMIA sparing; 19 T07 dom; 21 KASYNO automaty; 24 T07 spi',
    '6 T07 dom; 9 PLAZA opala; 11 MORZE plywa; 12 PLAZA opala; 14 BAR je; 16 SILOWNIA trening; 19 T07 dom; 22 PULS_BAR piwo; 25 T07 spi',
    '6 T07 dom; 7.5 SILOWNIA trening; 10 SALON oglada; 12 GALERIA zakupy; 14 BOKS sparing; 17 PARK spacer; 19 T07 dom; 21.5 T07 spi'],
    trening='krov1', plaza='krow3', wz=1.92, glos='m1', ton=.80, auto='hypergt_bx10018', chod='ChodTwardy', opis='Lew. Nie gada dużo, nie lubi przegrywać.')
os_('vexa', 'Vexa', 'vexa', 'szybka', 'zawodnik', 'T04', [
    '6 T04 dom; 7 PARK biega; 9 AKADEMIA sparing; 11.5 T04 dom; 13 GALERIA zakupy; 15 PLAZA opala; 17 SILOWNIA trening; 19.5 T04 dom; 22 PULS tanczy; 25 T04 spi',
    '6 T04 dom; 8 BOKS worek; 10.5 KAWIARNIA kawa; 12 PROMENADA_Z spacer; 14 PLAZA2 opala; 15.5 MORZE plywa; 17 T04 dom; 18.5 AKADEMIA worek; 21 T04 spi',
    '6 T04 dom; 7 PROMENADA_S biega; 9 SILOWNIA trening; 12 RYNEK rozmawia; 14 PIZZA je; 16 BOKS sparing; 18.5 T04 dom; 20 PROMENADA_W spacer; 22 T04 spi'],
    trening='vexa1', plaza='vexa1', wz=1.76, glos='k1', ton=1.02, auto='s2_spider_bx10008', chod='ChodK4', opis='Tygrysica. Najszybsze nogi w lidze.')
os_('danny', 'Danny', '', 'spokojny', 'zawodnik', 'P1', [
    '6 P1 dom; 8 BOKS worek; 11 P1 dom; 13 PLAZA2 opala; 15 PROMENADA_Z spacer; 17 BOKS sparing; 19.5 P1 spi',
    '6 P1 dom; 7.5 PROMENADA_Z biega; 9.5 SILOWNIA trening; 12 P1 dom; 14.5 SIATKA siatka; 16.5 BURGER je; 18 AKADEMIA worek; 20.5 P1 spi',
    '6 P1 dom; 9 AKADEMIA sparing; 12 PLAZA opala; 14 MORZE plywa; 15.5 DJ_PLAZA tanczy; 17.5 SILOWNIA trening; 20 P1 spi'],
    trening='danny', plaza='danny', wz=1.84, glos='m2', ton=.97, auto='graphite_bx10014', chod='Chod1', opis='Pięściarz. Spokojny, trenuje najwięcej z całej ligi.')
os_('nina', 'Nina', 'nina1', 'cicha', 'zawodnik', 'T06', [
    '6 T06 dom; 7 PARK trening; 9 AKADEMIA trening; 12 T06 dom; 14 LODY je; 16 AKADEMIA sparing; 18.5 PARK spacer; 20 T06 spi',
    '6 T06 dom; 6.5 PLAZA trening; 9 SILOWNIA trening; 11.5 GALERIA zakupy; 14 KAWIARNIA kawa; 16.5 BOKS worek; 19 T06 spi',
    '6 T06 dom; 7 LAS trening; 9.5 BOKS sparing; 12.5 MARINA je; 15 PROMENADA_S spacer; 17 AKADEMIA worek; 19.5 T06 spi'],
    trening='nina1', wz=1.70, glos='k1', ton=1.08, chod='ChodK1', opis='Sztuki walki od dziecka. Wstaje pierwsza, ćwiczy w parku.')
os_('bokser', 'Bokser', '', 'pyszny', 'zawodnik', 'P2', [
    '6 P2 dom; 9 BOKS worek; 12 P2 dom; 14 PROMENADA_S spacer; 16 BOKS sparing; 19 P2 spi',
    '6 P2 dom; 8 SILOWNIA trening; 11 PLAZA opala; 13 PLAZA rozmawia; 15.5 BOKS worek; 18 BAR piwo; 21 P2 spi',
    '6 P2 dom; 9 AKADEMIA worek; 12 DJ_PLAZA tanczy; 14 PLAZA2 opala; 17 SILOWNIA trening; 20 P2 spi'],
    trening='boxer_3d_model', plaza='boxer_3d_model', wz=1.80, glos='m2', ton=1.05, chod='Chod2', opis='Młody, pewny siebie. Mówi, że wszystkich położy w pierwszej rundzie.')
os_('pitbull', 'Pitbull', '', 'agresywny', 'zawodnik', 'P3', [
    '6 P3 dom; 8.5 SILOWNIA trening; 11 P3 dom; 13 AKADEMIA sparing; 16 PLAZA opala; 18 AKADEMIA worek; 20.5 P3 spi',
    '6 P3 dom; 8 BOKS sparing; 11 PROMENADA_W spacer; 13 KEBAB je; 15 SILOWNIA trening; 18 P3 spi',
    '6 P3 dom; 7 PLAZA biega; 9 AKADEMIA worek; 12 PLAZA2 opala; 14.5 BOKS worek; 17 PROMENADA_Z spacer; 19.5 P3 spi'],
    trening='pitbul', plaza='pitbul', wz=1.86, glos='m1', ton=.86, chod='ChodCiezki', opis='Rzuca się od pierwszego gongu. Łatwo go sprowokować.')
os_('goryl', 'Goryl', '', 'silny', 'zawodnik', 'P4', [
    '6 P4 dom; 9 SILOWNIA trening; 12.5 P4 dom; 15 SILOWNIA trening; 18 BOKS sparing; 20.5 P4 spi',
    '6 P4 dom; 8 AKADEMIA worek; 11 PLAZA opala; 14 BURGER je; 16 SILOWNIA trening; 19 P4 spi',
    '6 P4 dom; 10 BOKS worek; 13 PROMENADA_S spacer; 15 AKADEMIA sparing; 18 PLAZA opala; 20 P4 spi'],
    trening='gorilla_3d_model', plaza='gorilla_3d_model', wz=1.95, glos='m1', ton=.72, chod='ChodCiezki', opis='Najsilniejszy w lidze. Wolny, ale jeden cios wystarcza.')
os_('bulldog', 'Bulldog', '', 'uparty', 'zawodnik', 'P5', [
    '6 P5 dom; 8 AKADEMIA worek; 11 PLAZA2 opala; 13.5 KEBAB je; 15.5 BOKS worek; 18 AKADEMIA sparing; 20.5 P5 spi',
    '6 P5 dom; 9 BOKS worek; 12 P5 dom; 14 SILOWNIA trening; 17 PROMENADA_W spacer; 19 P5 spi',
    '6 P5 dom; 7.5 SILOWNIA trening; 10.5 AKADEMIA sparing; 13 PLAZA opala; 15 BAR piwo; 17.5 BOKS worek; 20 P5 spi'],
    trening='buldog', plaza='buldog', wz=1.74, glos='m1', ton=.90, chod='ChodCiezki', opis='Nie da się go cofnąć. Zawsze idzie do przodu.')
# ------------------------------------------------ ZADYMIARZE: chodzą po mieście, zaczepiają, z trzech robisz ekipę
def zad(id, imie, model, char, dom, dni, **k): os_(id, imie, model, char, 'zadymiarz', dom, dni, **k)
zad('gruby', 'Gruby', 'zadymiarz_021fef69', 'chamski', 'T06', [
    '6 T06 spi; 10 KEBAB je; 12 RYNEK zaczepia; 14.5 PARK zaczepia; 17 STACJA stoi; 19 PROMENADA_S zaczepia; 22 PRZED_PULS zaczepia; 25 T06 spi',
    '6 T06 spi; 11 BURGER je; 13 PROMENADA_Z zaczepia; 15.5 DWORZEC stoi; 18 PARK piwo; 20.5 RYNEK zaczepia; 23 PULS_BAR piwo; 26 T06 spi',
    '6 T06 spi; 9.5 STACJA stoi; 11.5 LAS zaczepia; 14 KEBAB je; 16 PORT zaczepia; 18.5 POLANA piwo; 22 PRZED_PULS zaczepia; 24.5 T06 spi'],
    wz=1.90, glos='m1', ton=.78, chod='ChodCiezki', opis='WARUNEK bojka|Najgłośniejszy na mieście. Szanuje tylko tego, kto go położy.')
zad('lolo', 'Lolo', 'zadymiarz_163dca80', 'cwany', 'T07', [
    '6 T07 spi; 10 DWORZEC zaczepia; 12.5 GALERIA zakupy; 15 RYNEK zaczepia; 17.5 PARK zaczepia; 20 PIZZA je; 22 PRZED_PULS zaczepia; 24 PULS_BAR piwo; 26 T07 spi',
    '6 T07 spi; 9.5 STACJA stoi; 11.5 PROMENADA_S zaczepia; 14 BAR piwo; 16.5 DWORZEC zaczepia; 19 POLANA piwo; 21.5 PRZED_PULS zaczepia; 24.5 T07 spi',
    '6 T07 spi; 11 KAWIARNIA kawa; 13 PARK zaczepia; 15.5 KASYNO automaty; 18.5 RYNEK zaczepia; 21 T07 dom; 23 PRZED_PULS zaczepia; 25.5 T07 spi'],
    wz=1.80, glos='m2', ton=1.02, chod='ChodLuz', opis='WARUNEK rozmowa|Cwaniak. Pogadaj z nim przez dwa dni, to uwierzy, że jesteś w porządku.')
zad('skala', 'Skała', 'zadymiarz_22d44040', 'twardy', 'T04', [
    '6 T04 dom; 8 SILOWNIA trening; 10.5 RYNEK stoi; 13 BURGER je; 15 PROMENADA_W zaczepia; 17.5 BOKS worek; 20 T04 dom; 22 PRZED_PULS stoi; 25 T04 spi',
    '6 T04 dom; 9 AKADEMIA worek; 11.5 PARK zaczepia; 14 KEBAB je; 16 MOST zaczepia; 18.5 POLANA rozmawia; 21 PULS_BAR piwo; 24.5 T04 spi',
    '6 T04 dom; 8.5 BOKS worek; 11 STACJA stoi; 13 PROMENADA_Z zaczepia; 16 SILOWNIA trening; 19 RYNEK zaczepia; 21.5 T04 spi'],
    wz=1.88, glos='m1', ton=.84, chod='ChodTwardy', opis='WARUNEK sparing|Chodzi na siłownię. Pójdzie za tobą, gdy wygrasz sparing albo walkę w lidze.')
zad('kark', 'Kark', 'zadymiarz_3bdfa236', 'agresywny', 'T06', [
    '6 T06 dom; 7.5 SILOWNIA trening; 10 STACJA stoi; 12 PORT zaczepia; 14.5 BAR piwo; 17 PARK zaczepia; 19.5 T06 dom; 22 PRZED_PULS zaczepia; 25 T06 spi',
    '6 T06 dom; 9 PROMENADA_W zaczepia; 11.5 SILOWNIA trening; 14 PIZZA je; 16 RYNEK zaczepia; 18.5 DWORZEC zaczepia; 21 T06 spi',
    '6 T06 dom; 8 PARK biega; 10 RYNEK zaczepia; 12.5 KEBAB je; 14.5 LAS zaczepia; 17 SILOWNIA trening; 19.5 PROMENADA_S zaczepia; 22 PULS_BAR piwo; 25 T06 spi'],
    wz=1.82, glos='m2', ton=.88, chod='ChodCiezki', opis='WARUNEK bojka|Pierwszy do bicia. Wygraj z nim, to stanie po twojej stronie.')
zad('dres', 'Dres', 'postac_b17fe102', 'chamski', 'P5', [
    '6 P5 spi; 10.5 STACJA piwo; 13 DWORZEC zaczepia; 15.5 PARK zaczepia; 18 KEBAB je; 20 PROMENADA_Z zaczepia; 22.5 PRZED_PULS zaczepia; 25 P5 spi',
    '6 P5 spi; 11 RYNEK zaczepia; 13.5 BURGER je; 15.5 PROMENADA_S zaczepia; 18 MOST piwo; 21 P5 spi',
    '6 P5 spi; 10 PARK piwo; 12.5 PORT zaczepia; 15 KASYNO automaty; 17.5 DWORZEC zaczepia; 20 POLANA piwo; 23 PRZED_PULS zaczepia; 25 P5 spi'],
    wz=1.84, glos='m2', ton=.93, chod='ChodLuz', opis='WARUNEK bojka|Zawsze ma problem. Zawsze ktoś mu coś zrobił.')
zad('kaptur', 'Kaptur', 'postac_b672a641', 'cichy', 'T07', [
    '6 T07 dom; 9 PARK biega; 11 AKADEMIA worek; 13.5 T07 dom; 16 MOST stoi; 18.5 DWORZEC stoi; 21 PRZED_PULS stoi; 24 T07 spi',
    '6 T07 dom; 8.5 LAS biega; 11 KAWIARNIA kawa; 13 AKADEMIA sparing; 16 RYNEK stoi; 18.5 PROMENADA_Z zaczepia; 21 T07 spi',
    '6 T07 dom; 10 GALERIA zakupy; 12.5 PIZZA je; 15 POLANA stoi; 17.5 AKADEMIA worek; 20 PARK zaczepia; 23 PULS_BAR piwo; 25 T07 spi'],
    wz=1.79, glos='m2', ton=.96, chod='ChodLuz', opis='WARUNEK rozmowa|Mało mówi, dużo widzi. Trzeba z nim pogadać dwa razy w różne dni.')
zad('bywalec', 'Bywalec', 'bywalec_baru_ec697965', 'pijany', 'P3', [
    '6 P3 spi; 11 BAR piwo; 14 PROMENADA_W pijany; 16 KASYNO automaty; 19 PULS_BAR piwo; 23 PRZED_PULS pijany; 25.5 P3 spi',
    '6 P3 spi; 12 KEBAB je; 14 BAR piwo; 17.5 PORT pijany; 20 P3 dom; 22 PULS_BAR piwo; 25 P3 spi',
    '6 P3 spi; 10.5 KAWIARNIA kawa; 12.5 KASYNO automaty; 15.5 BAR piwo; 19 PROMENADA_S pijany; 22 PRZED_PULS pijany; 24.5 P3 spi'],
    wz=1.81, glos='m1', ton=.95, chod='ChodLuz', opis='WARUNEK piwo|Siedzi w barze przy promenadzie. Postaw mu piwo.')
zad('bosman', 'Bosman', 'postac_2ec8cc09', 'twardy', 'P4', [
    '6 P4 dom; 8 PORT stoi; 11 BAR piwo; 13.5 PORT zaczepia; 16 STACJA stoi; 18 P4 dom; 21.5 PULS_BAR piwo; 24.5 P4 spi',
    '6 P4 dom; 7 PORT stoi; 10 MARINA je; 12.5 PROMENADA_W zaczepia; 15 LAS stoi; 17.5 BAR piwo; 20 P4 spi',
    '6 P4 dom; 9 DWORZEC stoi; 11.5 PORT stoi; 14 KEBAB je; 16 PROMENADA_W zaczepia; 19 MOST rozmawia; 21.5 P4 spi'],
    wz=1.83, glos='m1', ton=.82, chod='ChodStarszy', opis='WARUNEK sparing|Stary portowiec. Patrzy, czy umiesz się bić uczciwie.')
# ------------------------------------------------ znajomi właściciela: zwykli ludzie z miasta
os_('patryk', 'Patryk', 'patryk', 'wesoły', 'szef', 'WILLA', [
    '6 WILLA dom; 8 KAWIARNIA kawa; 9.5 SALON praca_sprzedaz; 13 MARINA je; 14.5 SALON praca_sprzedaz; 18 SILOWNIA trening; 20 WILLA dom; 22 PULS rozmawia; 25 WILLA spi',
    '6 WILLA dom; 9 SALON praca_sprzedaz; 12.5 BURGER je; 14 SALON praca_sprzedaz; 17 MOTOROWKA motorowka; 19 WILLA dom; 21 KASYNO stol; 24 WILLA spi',
    '6 WILLA dom; 9 SALON praca_sprzedaz; 12 RYNEK rozmawia; 13.5 SALON praca_sprzedaz; 16.5 PROMENADA_W spacer; 19 MARINA je; 21.5 WILLA spi'], wz=1.80, glos='m2', ton=1., auto='grancoupe_bx10019', chod='Chod1', opis='Prowadzi salon Braxhorn Auto Premium. Mieszka z Moniką.')
os_('monika', 'Monika', 'monika', 'wesoła', 'szef', 'WILLA', [
    '6 WILLA dom; 9 BIURO praca_lada; 13 MARINA je; 14.5 BIURO praca_lada; 17.5 PROMENADA_S spacer; 19.5 WILLA dom; 22.5 WILLA spi',
    '6 WILLA dom; 7.5 SILOWNIA trening; 9.5 BIURO praca_lada; 13.5 GALERIA zakupy; 15.5 BIURO praca_lada; 18 WILLA dom; 22 PULS tanczy; 25 WILLA spi',
    '6 WILLA dom; 9 BIURO praca_lada; 12.5 KAWIARNIA rozmawia; 14 BIURO praca_lada; 17 LODY je; 19 MARINA je; 21.5 WILLA spi'], wz=1.68, glos='k1', ton=1.05, auto='s2_spider_bx10008', chod='ChodK1', opis='Prowadzi biuro nieruchomości w porcie. To dla niej lata samolot.')
os_('aneta', 'Aneta', 'aneta', 'konkretna', 'obsluga', 'T06', [
    '6 T06 dom; 8 SILOWNIA praca_lada; 12 PIZZA je; 13.5 SILOWNIA praca_lada; 17 GALERIA zakupy; 19 T06 spi', '6 T06 dom; 9 SILOWNIA praca_lada; 13 RYNEK rozmawia; 14 SILOWNIA praca_lada; 18 PARK spacer; 20 T06 spi',
    '6 T06 dom; 8 SILOWNIA praca_lada; 12.5 PROMENADA_Z spacer; 14 SILOWNIA praca_lada; 16 T06 dom; 19 MARINA je; 22 PULS_BAR rozmawia; 24.5 T06 spi'], wz=1.72, glos='k1', ton=.98, chod='ChodK2', opis='Recepcja w Centrum Fitness. Mieszka z Gitarą.')
os_('gitara', 'Gitara', 'gitara', 'luzak', 'szef', 'T06', [
    '6 T06 spi; 11 BAR piwo; 13 PULS_BAR praca_lada; 15 PROMENADA_W spacer; 17 SILOWNIA trening; 19 T06 dom; 21.5 PRZED_PULS stoi; 23 PULS_BAR praca_lada; 28 T06 spi', '6 T06 spi; 11 KEBAB je; 13 PARK rozmawia; 15 PULS_BAR praca_lada; 17.5 T06 dom; 21.5 PULS_BAR praca_lada; 25 PRZED_PULS stoi; 26.5 PULS_BAR rozmawia; 28.5 T06 spi',
    '6 T06 spi; 10.5 STACJA stoi; 12.5 BURGER je; 15 MOTOROWKA motorowka; 17 T06 dom; 19 MARINA je; 21.5 PRZED_PULS rozmawia; 22.5 PULS praca_lada; 27.5 T06 spi'], wz=1.86, glos='m1', ton=.90, auto='metalik_bx10010', chod='ChodLuz', opis='Prowadzi dyskotekę PULS. Mieszka z Anetą.')
os_('ewa', 'Ewa', 'ewa', 'elegancka', 'szef', 'RANCZO_DOM', [
    '6 RANCZO stoi; 9 BIURO_T12 praca_lada; 13 MARINA je; 14.5 RANCZO oglada; 17 RANCZO rozmawia; 19 RANCZO_DOM dom; 22 RANCZO_DOM spi', '6 RANCZO_DOM dom; 8.5 BIURO_T12 praca_lada; 12.5 GALERIA zakupy; 15 RANCZO zalatwia; 18 RANCZO spacer; 20 RANCZO_DOM spi',
    '6 RANCZO spacer; 9 BIURO_T12 praca_lada; 12 KAWIARNIA kawa; 14 RANCZO zalatwia; 17.5 RANCZO rozmawia; 20 KASYNO stol; 23 RANCZO_DOM spi'], wz=1.70, glos='k1', ton=1.02, auto='graphite_bx10014', chod='ChodVip', opis='Rano biuro nieruchomości w T12, potem ranczo z Wiechem i Martyną.')
os_('wiechu', 'Wiechu', 'wiechu', 'gaduła', 'szef', 'RANCZO_DOM', [
    '6 RANCZO zalatwia; 9 RANCZO kurier; 12 RANCZO telefon; 13.5 STACJA rozmawia; 15.5 RANCZO kurier; 17 RANCZO rozmawia; 20 RANCZO_DOM dom; 22 RANCZO_DOM spi', '6 RANCZO kurier; 10 RYNEK rozmawia; 12.5 STACJA stoi; 14 BURGER je; 16 RANCZO zalatwia; 19 RANCZO piwo; 21 RANCZO_DOM spi',
    '6 RANCZO spacer; 8 RANCZO kurier; 11.5 BANK zalatwia; 14 RANCZO oglada; 17.5 RANCZO rozmawia; 19 BAR piwo; 21.5 RANCZO_DOM spi'], wz=1.76, glos='m1', ton=1.04, chod='ChodStarszy', opis='Prowadzi ranczo z Ewą i Martyną. Codziennie o 17:00 pokazują byki.')
os_('martyna', 'Martyna', 'martyna', 'wesoła', 'szef', 'RANCZO_DOM', [
    '6 RANCZO_DOM dom; 7.5 RANCZO spacer; 10 PARK rozmawia; 12.5 GALERIA zakupy; 16.5 RANCZO oglada; 17 RANCZO rozmawia; 20 RANCZO_DOM dom; 22 PULS tanczy; 25.5 RANCZO_DOM spi', '6 RANCZO oglada; 9 RANCZO zalatwia; 12 LODY je; 14 RANCZO kurier; 18 RANCZO rozmawia; 20 RANCZO_DOM spi',
    '6 RANCZO spacer; 8 SILOWNIA trening; 10.5 RYNEK rozmawia; 14 RANCZO zalatwia; 17.5 RANCZO rozmawia; 20 RANCZO_DOM dom; 22.5 PULS tanczy; 25 RANCZO_DOM spi'], wz=1.69, glos='k1', ton=1.06, chod='ChodK3', opis='Prowadzi ranczo z Ewą i Wiechem. O 17:00 jest pokaz byków.')
os_('kamil', 'Kamil', 'kamil', 'spokojny', 'obsluga', 'P1', [
    '6 P1 dom; 7.5 STACJA praca_sprzedaz; 12 BURGER je; 13 STACJA praca_sprzedaz; 16 SILOWNIA trening; 18.5 P1 dom; 20 KASYNO automaty; 23 P1 spi', '6 P1 dom; 9 STACJA praca_sprzedaz; 13 KEBAB je; 14 STACJA praca_sprzedaz; 17.5 BAR piwo; 20 P1 spi',
    '6 P1 dom; 7 STACJA praca_sprzedaz; 11.5 PARK rozmawia; 12.5 STACJA praca_sprzedaz; 15 MOTOROWKA motorowka; 17 GALERIA zakupy; 19 P1 dom; 22 PULS_BAR piwo; 25 P1 spi'], wz=1.82, glos='m1', ton=1., auto='metalik_bx10010', chod='Chod2', opis='Prowadzi stację paliw z myjnią.')
zad('mateusz', 'Mateusz', 'mateusz', 'cwany', 'P4', [
    '6 P4 dom; 8 SILOWNIA trening; 10.5 KAWIARNIA kawa; 12.5 RYNEK zaczepia; 15 PORT zaczepia; 17 PROMENADA_S zaczepia; 19 BAR piwo; 22 PRZED_PULS zaczepia; 25 P4 spi', '6 P4 dom; 9.5 STACJA zaczepia; 11.5 PARK zaczepia; 13.5 KEBAB je; 15.5 DWORZEC zaczepia; 18 P4 dom; 20.5 KASYNO automaty; 24 P4 spi',
    '6 P4 dom; 7.5 PROMENADA_Z biega; 9.5 P4 dom; 12 GALERIA zakupy; 14 BAR piwo; 16 MOST rozmawia; 19 PROMENADA_W zaczepia; 21.5 P4 spi'], wz=1.80, glos='m2', ton=1.03, auto='roadster_bx10009', chod='ChodMlody', opis='WARUNEK rozmowa|Więcej gada, niż bije. Mieszka z Kilerem. Pogadaj z nim dziś i innego dnia.')
zad('kiler', 'Kiler', 'kiler', 'agresywny', 'P4', [
    '6 P4 dom; 8 SILOWNIA trening; 11 STACJA zaczepia; 13.5 BURGER je; 15.5 AKADEMIA worek; 18 PROMENADA_S zaczepia; 20.5 P4 dom; 22 PRZED_PULS zaczepia; 25 P4 spi', '6 P4 dom; 9 AKADEMIA worek; 12 RYNEK zaczepia; 14 KEBAB je; 16.5 POLANA rozmawia; 19 BAR piwo; 21 PRZED_PULS stoi; 24 P4 spi',
    '6 P4 dom; 7 PARK biega; 9 BOKS worek; 12 PIZZA je; 14.5 PORT zaczepia; 17 MOST zaczepia; 19.5 P4 dom; 21.5 PULS_BAR piwo; 25 P4 spi'], wz=1.83, glos='m1', ton=.88, chod='ChodTwardy', opis='WARUNEK ustawka|Najlepszy na ustawkach. Pójdzie tylko za kimś, kto jedną już wygrał.')

# ------------------------------------------------ OBSŁUGA: każdy ma zmianę, przerwę i życie po pracy (trzy dni różne)
def praca(id, imie, model, char, dom, gdzie, co, od, do, po, wz=1.75, glos='m1', ton=1., chod='Chod1', auto='', rola='obsluga', opis=''):
    """po = trzy listy zajęć po pracy; jeden dzień zmiana wcześniejsza, jeden późniejsza, trzeci dzień krótszy"""
    dni = []
    for k in range(3):
        a, b = od + (0, 1.5, -.5)[k], do + (0, 1.5, -1.5)[k]; m = round((a + b) / 2 * 2) / 2; przed = f'6 {dom} dom; ' if a > 6.4 else ''
        if a <= 6.4: a = 6
        d = f'{przed}{a:g} {gdzie} {co}; {m:g} {po[k][0]}; {m + 1:g} {gdzie} {co}; {b:g} {po[k][1]}; {b + 2:g} {dom} ' + ('spi' if b + 2 > 18 else 'dom; 21.5 ' + dom + ' spi')
        dni.append(d)
    os_(id, imie, model, char, rola, dom, dni, wz=wz, glos=glos, ton=ton, chod=chod, auto=auto, opis=opis)
praca('komendant', 'Komendant Rak', 'ms_police_male_04', 'surowy', 'P1', 'KOMISARIAT', 'praca_biuro', 8, 16, [('KAWIARNIA kawa', 'GALERIA zakupy'), ('BURGER je', 'PARK spacer'), ('RYNEK rozmawia', 'MARINA je')], 1.80, 'm1', .87, 'ChodStraz', rola='policja')
praca('dzielnicowy', 'Dzielnicowy Zięba', 'ms_police_male_01', 'spokojny', 'T06', 'RYNEK', 'patrol', 9, 17, [('KOMISARIAT praca_biuro', 'PARK patrol'), ('PIZZA je', 'PROMENADA_S patrol'), ('KEBAB je', 'DWORZEC patrol')], 1.79, 'm2', .98, 'ChodStraz', rola='policja')
praca('posterunkowy', 'Posterunkowy Lis', 'ms_police_male_07', 'surowy', 'T07', 'KOMISARIAT', 'praca_lada', 7, 15, [('PRZED_KOMISARIAT telefon', 'PROMENADA_Z patrol'), ('STACJA stoi', 'SILOWNIA oglada'), ('LODY je', 'PRZED_KOMISARIAT patrol')], 1.81, 'm2', 1.02, 'ChodStraz', rola='policja')
praca('ordynator', 'Doktor Wolski', 'lekarz_34571d97', 'spokojny', 'P2', 'SZPITAL', 'praca_lekarz', 7.5, 15.5, [('SZPITAL kawa', 'MARINA je'), ('SZPITAL rozmawia', 'SALON oglada'), ('SZPITAL telefon', 'PROMENADA_W spacer')], 1.79, 'm1', .96, 'ChodPan', auto='graphite_bx10014')
praca('chirurg', 'Doktor Sowa', 'lekarka_45b3c59b', 'konkretna', 'T05', 'SZPITAL', 'praca_lekarz', 8, 17, [('SZPITAL je', 'PARK spacer'), ('SZPITAL kawa', 'GALERIA zakupy'), ('SZPITAL rozmawia', 'KAWIARNIA kawa')], 1.70, 'k1', .96, 'ChodK2')
praca('siostra1', 'Pielęgniarka Ola', 'pielegniarka_d4ee82c3', 'ciepła', 'T04', 'SZPITAL', 'praca_lekarz', 7, 15, [('SZPITAL kawa', 'LODY je'), ('SZPITAL telefon', 'PROMENADA_S spacer'), ('SZPITAL je', 'GALERIA zakupy')], 1.68, 'k1', 1.07, 'ChodK1')
praca('siostra2', 'Pielęgniarka Iza', 'pielegniarka_f68b3eae', 'ciepła', 'T06', 'SZPITAL', 'praca_lada', 9, 18, [('SZPITAL rozmawia', 'PARK spacer'), ('SZPITAL je', 'PIZZA je'), ('SZPITAL kawa', 'PROMENADA_Z spacer')], 1.67, 'k1', 1.03, 'ChodK3')
praca('ratmed', 'Ratownik Michał', 'ms_medical_male_03', 'konkretny', 'P3', 'SZPITAL', 'stoi', 6.5, 16, [('STACJA stoi', 'BURGER je'), ('KEBAB je', 'SILOWNIA oglada'), ('SZPITAL rozmawia', 'BAR piwo')], 1.80, 'm2', 1., 'Chod1')
praca('ochrona1', 'Bramkarz Dawid', 'bramkarz_1c96d333', 'surowy', 'P5', 'PRZED_PULS', 'praca_ochrona', 21.5, 29, [('PULS_BAR stoi', 'PRZED_PULS praca_ochrona'), ('PULS_BAR rozmawia', 'PRZED_PULS praca_ochrona'), ('PULS_BAR telefon', 'PRZED_PULS praca_ochrona')], 1.90, 'm1', .83, 'ChodStraz', rola='ochrona')
praca('ochrona2', 'Ochroniarz Bogdan', 'ochroniarz_56f0f236', 'surowy', 'P4', 'ARENA2', 'praca_ochrona', 9, 17, [('ARENA2 telefon', 'BAR piwo'), ('ARENA2 kawa', 'GALERIA zakupy'), ('ARENA2 rozmawia', 'PARK spacer')], 1.86, 'm1', .86, 'ChodStraz', rola='ochrona')
praca('ochrona3', 'Ochroniarz Zenon', 'ochroniarz_banku_5cc1e1e1', 'surowy', 'T07', 'BANK', 'praca_ochrona', 8, 16, [('RYNEK stoi', 'KASYNO automaty'), ('PIZZA je', 'PORT oglada'), ('KAWIARNIA kawa', 'STACJA stoi')], 1.84, 'm2', .85, 'ChodStraz', rola='ochrona')
praca('kelner', 'Kelner Adam', 'kelner_de8be122', 'uprzejmy', 'T06', 'MARINA', 'praca_kelner', 11, 20, [('PORT telefon', 'BAR rozmawia'), ('PROMENADA_W spacer', 'KAWIARNIA kawa'), ('PORT stoi', 'RYNEK rozmawia')], 1.79, 'm2', 1.06, 'Prowadzi')
praca('barman', 'Barman Czarek', 'barman_bffd0461', 'gaduła', 'T04', 'PULS_BAR', 'praca_bar', 21, 29, [('PRZED_PULS telefon', 'PULS_BAR praca_bar'), ('PRZED_PULS stoi', 'PULS_BAR praca_bar'), ('PRZED_PULS rozmawia', 'PULS_BAR praca_bar')], 1.80, 'm1', 1.02, 'Chod2')
praca('barmanka', 'Barmanka Kinga', 'obsluga_61174851', 'wesoła', 'T07', 'PULS_BAR', 'praca_bar', 21.5, 28.5, [('PRZED_PULS stoi', 'PULS_BAR praca_bar'), ('PRZED_PULS telefon', 'PULS_BAR praca_bar'), ('PRZED_PULS rozmawia', 'PULS_BAR praca_bar')], 1.70, 'k1', 1.02, 'ChodK1')
praca('krupierka', 'Krupierka Sonia', 'obsluga_kasyna_7a324450', 'elegancka', 'HOTEL', 'KASYNO', 'praca_lada', 12, 21, [('KASYNO telefon', 'MARINA je'), ('KASYNO kawa', 'HOTEL rozmawia'), ('KASYNO rozmawia', 'PROMENADA_W spacer')], 1.71, 'k1', .97, 'Prowadzi')
praca('krupier', 'Krupier Artur', 'krupier_b6dadfd3', 'uprzejmy', 'T05', 'KASYNO', 'praca_karty', 14, 23, [('KASYNO kawa', 'PULS_BAR rozmawia'), ('KASYNO rozmawia', 'BAR piwo'), ('KASYNO telefon', 'T05 dom')], 1.80, 'm2', .99, 'Chod1')
praca('recepcja', 'Recepcjonistka Lena', 'recepcjonistka_f2a98234', 'uprzejma', 'T04', 'HOTEL', 'praca_lada', 7, 15, [('HOTEL kawa', 'GALERIA zakupy'), ('HOTEL telefon', 'KAWIARNIA rozmawia'), ('HOTEL rozmawia', 'PROMENADA_S spacer')], 1.70, 'k1', 1., 'ChodK2')
praca('pokojowka', 'Hania z hotelu', 'hotel_38f68cb1', 'ciepła', 'P2', 'HOTEL', 'stoi', 8, 16, [('HOTEL telefon', 'PARK spacer'), ('HOTEL kawa', 'LODY je'), ('HOTEL rozmawia', 'GALERIA zakupy')], 1.66, 'k1', 1.04, 'ChodK1')
praca('portier', 'Zosia z hotelu', 'hotel_obsluga_cf969232', 'uprzejma', 'T06', 'HOTEL', 'praca_lada', 13, 21, [('HOTEL je', 'PROMENADA_W spacer'), ('HOTEL kawa', 'RYNEK rozmawia'), ('HOTEL telefon', 'MARINA je')], 1.68, 'k1', 1.01, 'ChodK3')
praca('sprzedawczyni', 'Sprzedawczyni Magda', 'sprzedawczyni_71f0a7dc', 'uprzejma', 'T07', 'GALERIA', 'praca_sprzedaz', 9, 18, [('RYNEK rozmawia', 'SILOWNIA trening'), ('BURGER je', 'PARK spacer'), ('LODY je', 'PULS tanczy')], 1.71, 'k1', 1.03, 'ChodSklep')
praca('kasjerka', 'Kasjerka Beata', 'pracownica_sklepu_fffa1d79', 'gaduła', 'T04', 'GALERIA', 'praca_kasa', 10, 19, [('GALERIA kawa', 'PROMENADA_Z spacer'), ('RYNEK telefon', 'KEBAB je'), ('GALERIA rozmawia', 'KAWIARNIA kawa')], 1.69, 'k1', .99, 'ChodK1')
praca('salon1', 'Doradczyni Klaudia', 'doradczyni_6793f1b2', 'elegancka', 'T05', 'SALON', 'praca_sprzedaz', 9, 17, [('SALON telefon', 'MARINA je'), ('RYNEK rozmawia', 'KASYNO stol'), ('SALON kawa', 'GALERIA zakupy')], 1.72, 'k1', .97, 'ChodVip', auto='s2_spider_bx10008')
praca('salon2', 'Doradca Marcel', 'uslugi_27782fb9', 'uprzejmy', 'HOTEL', 'SALON', 'praca_sprzedaz', 11, 19, [('SALON kawa', 'BAR rozmawia'), ('SALON telefon', 'KASYNO automaty'), ('SALON rozmawia', 'PROMENADA_W spacer')], 1.80, 'm2', 1.04, 'ChodPan')
praca('bankier', 'Doradczyni Renata', 'uslugi_5fc5a54c', 'konkretna', 'T07', 'BANK', 'praca_lada', 8, 16, [('BANK kawa', 'SALON oglada'), ('PIZZA je', 'T07 dom'), ('BANK telefon', 'KAWIARNIA kawa')], 1.71, 'k1', .95, 'ChodK2')
praca('dyrektor', 'Dyrektor Halicki', 'dyrektor_6e378fa7', 'pyszny', 'P1', 'BANK', 'praca_biuro', 9, 15, [('MARINA je', 'KASYNO stol'), ('MARINA rozmawia', 'PORT oglada'), ('BANK telefon', 'SALON oglada')], 1.78, 'm1', .89, 'ChodPan', auto='grancoupe_bx10019')
praca('kasjerd', 'Informacja Dworzec', 'biuro_592f7e58', 'spokojna', 'P3', 'DWORZEC', 'praca_lada', 6, 14, [('DWORZEC kawa', 'PARK spacer'), ('DWORZEC telefon', 'GALERIA zakupy'), ('DWORZEC rozmawia', 'LODY je')], 1.71, 'k1', .98, 'ChodK1')
praca('mechaniczka', 'Mechaniczka Gosia', 'mechaniczka_b4c73190', 'konkretna', 'P5', 'STACJA', 'oglada', 8, 17, [('KEBAB je', 'BOKS worek'), ('STACJA telefon', 'BAR piwo'), ('DWORZEC stoi', 'SILOWNIA trening')], 1.72, 'k1', .93, 'ChodLuz')
praca('kurier', 'Kurier Tomek', 'kurier_c893938f', 'spieszy się', 'T06', 'GALERIA', 'kurier', 8, 12, [('RYNEK kurier', 'BANK kurier'), ('HOTEL kurier', 'SALON kurier'), ('KOMISARIAT kurier', 'KASYNO kurier')], 1.78, 'm2', 1.08, 'ChodMlody', rola='kurier')
praca('trener', 'Trener Mazur', 'trener_boksu_e010ed1a', 'surowy', 'P4', 'BOKS', 'trener', 8, 18, [('BOKS kawa', 'KAWIARNIA rozmawia'), ('BOKS rozmawia', 'BAR piwo'), ('BOKS telefon', 'PROMENADA_S spacer')], 1.84, 'm1', .85, 'Chod2', rola='trener')
praca('kulturysta', 'Trener Oskar', 'kulturysta_6e9de514', 'wesoły', 'T05', 'SILOWNIA', 'trener', 7, 16, [('SILOWNIA je', 'PROMENADA_Z spacer'), ('SILOWNIA rozmawia', 'BURGER je'), ('SILOWNIA kawa', 'SIATKA siatka')], 1.86, 'm2', .95, 'Chod2', rola='trener')
praca('fitness', 'Instruktorka Karolina', 'fitness_c14fe9ef', 'wesoła', 'T04', 'SILOWNIA', 'trening', 9, 17, [('SILOWNIA kawa', 'PROMENADA_S biega'), ('SILOWNIA rozmawia', 'PARK biega'), ('SILOWNIA telefon', 'SIATKA siatka')], 1.70, 'k1', 1.05, 'ChodK1', rola='trener')
praca('cutman', 'Cutman Rysiek', 'cutman_c7343987', 'gaduła', 'P2', 'AKADEMIA', 'trener', 9, 18, [('AKADEMIA kawa', 'BAR piwo'), ('AKADEMIA rozmawia', 'KEBAB je'), ('AKADEMIA telefon', 'KASYNO automaty')], 1.76, 'm1', 1.01, 'ChodStarszy', rola='trener')
praca('kapitan', 'Kapitan Morski', 'kapitan_02d85d24', 'spokojny', 'HOTEL', 'JACHT', 'jacht', 10, 17, [('JACHT jacht', 'MARINA je'), ('JACHT jacht', 'BAR rozmawia'), ('JACHT jacht', 'KASYNO stol')], 1.81, 'm1', .92, 'ChodPoklad', rola='kapitan')
praca('kapitan2', 'Kapitan Lange', 'kapitan_4005caea', 'surowy', 'HOTEL', 'PORT', 'stoi', 7, 15, [('PORT rozmawia', 'PROMENADA_W spacer'), ('MARINA kawa', 'KASYNO stol'), ('PORT telefon', 'BAR piwo')], 1.82, 'm1', .86, 'ChodPoklad')
praca('marynarz', 'Marynarz Jasiek', 'marynarz_73f43eee', 'wesoły', 'P3', 'PORT', 'kurier', 7, 15, [('KEBAB je', 'BAR piwo'), ('PORT kawa', 'DWORZEC stoi'), ('BAR piwo', 'PROMENADA_W spacer')], 1.77, 'm2', 1.05, 'ChodPoklad', rola='kurier')
praca('zaloga', 'Bosmanka Wiola', 'zaloga_f2d97b64', 'konkretna', 'P5', 'PORT', 'oglada', 8, 16, [('PORT telefon', 'GALERIA zakupy'), ('BURGER je', 'PARK spacer'), ('PORT kawa', 'KAWIARNIA rozmawia')], 1.70, 'k1', .94, 'ChodPoklad')
praca('ratownik', 'Ratownik Bartek', 'plazowicz_fd5367ad', 'spokojny', 'T06', 'PLAZA2', 'ratownik', 9, 18, [('PLAZA2 rozmawia', 'PROMENADA_Z biega'), ('LODY je', 'SIATKA siatka'), ('PLAZA2 telefon', 'BURGER je')], 1.82, 'm2', .97, 'ChodPlaza', rola='ratownik')
praca('ratowniczka', 'Ratownik Kuba', 'postac_2b111236', 'konkretny', 'T07', 'PLAZA', 'ratownik', 10, 19, [('PLAZA rozmawia', 'BAR rozmawia'), ('BURGER je', 'PROMENADA_S biega'), ('PLAZA telefon', 'PIZZA je')], 1.80, 'm2', 1.04, 'ChodPlaza', rola='ratownik')
praca('animatorka', 'Animatorka Pola', 'animatorka_plazy_cadd4afc', 'wesoła', 'T05', 'DJ_PLAZA', 'tanczy', 10, 18, [('SIATKA siatka', 'LODY je'), ('PLAZA rozmawia', 'PROMENADA_S spacer'), ('BURGER je', 'KAWIARNIA kawa')], 1.71, 'k1', 1.08, 'SpacerPlazaK')
praca('lodziarz', 'Animator Leszek', 'postac_29e53e84', 'gaduła', 'P1', 'PROMENADA_S', 'spacer', 10, 18, [('PIZZA je', 'BAR piwo'), ('LODY rozmawia', 'PROMENADA_Z spacer'), ('BURGER je', 'PORT oglada')], 1.76, 'm1', 1.06, 'ChodStarszy')
praca('taxi1', 'Taksówkarz Heniek', 'ms_male_adult_05', 'gaduła', 'P4', 'TRASA', 'taxi', 6, 16, [('TRASA taxi', 'KEBAB je'), ('TRASA taxi', 'BAR rozmawia'), ('TRASA taxi', 'STACJA stoi')], 1.79, 'm1', 1., 'Chod1', auto='taxi_bx10005', rola='taxi')
praca('taxi2', 'Taksówkarz Ali', 'ms_male_adult_07', 'spokojny', 'P5', 'TRASA', 'taxi', 14, 28, [('TRASA taxi', 'TRASA taxi'), ('TRASA taxi', 'TRASA taxi'), ('TRASA taxi', 'TRASA taxi')], 1.80, 'm2', .94, 'Chod1', auto='taxi_bx10005', rola='taxi')
praca('szofer', 'Szofer Albert', 'uslugi_67991d47', 'uprzejmy', 'T07', 'TRASA', 'taxi', 8, 27, [('TRASA taxi', 'TRASA taxi'), ('TRASA taxi', 'TRASA taxi'), ('TRASA taxi', 'TRASA taxi')], 1.80, 'm1', .93, 'ChodPan', auto='limuzyna', rola='taxi', opis='Wozi limuzyną. Stoi pod Hotelem Sobczak.')
praca('autobus', 'Kierowca Staszek', 'ms_male_adult_14', 'spokojny', 'P2', 'TRASA', 'autobus', 6, 28, [('TRASA autobus', 'TRASA autobus'), ('TRASA autobus', 'TRASA autobus'), ('TRASA autobus', 'TRASA autobus')], 1.79, 'm1', .98, 'Chod1', rola='autobus')

# ------------------------------------------------ PLAŻA: stroje kąpielowe, nigdzie dalej niż promenada
def plaz(id, imie, model, char, dni, wz, glos, ton, chod): os_(id, imie, '', char, 'plazowicz', 'PLAZA2', dni, plaza=model, wz=wz, glos=glos, ton=ton, chod=chod)
_pl = [  # (id, imię, model, płeć)
    ('edek', 'Edek', 'plazowicz_0493f781', 'm'), ('zbych', 'Zbych', 'plazowicz_54de18b5', 'm'), ('sara', 'Sara', 'plazowiczka_790a1e43', 'k'), ('amara', 'Amara', 'plazowiczka_b7c96761', 'k'), ('lidka', 'Lidka', 'plazowiczka_b287094c', 'k'),
    ('julka', 'Julka', 'aqua_c2165bf6', 'k'), ('tina', 'Tina', 'ms_sports_female_01', 'k'), ('sonia', 'Sonja', 'ms_sports_female_01@b', 'k'), ('wera', 'Wera', 'ms_sports_female_01@c', 'k'), ('nadia', 'Nadia', 'ms_sports_female_01@d', 'k'),
    ('marek', 'Marek', 'ms_sports_male_01', 'm'), ('olek', 'Olek', 'ms_sports_male_01@b', 'm'), ('filip', 'Filip', 'ms_sports_male_01@c', 'm'), ('igor', 'Igor', 'ms_sports_male_01@d', 'm'),
    ('laura', 'Laura', 'ms_sports_female_01@e', 'k'), ('zuza', 'Zuza', 'ms_sports_female_01@f', 'k'), ('kacper', 'Kacper', 'ms_sports_male_01@e', 'm'), ('dawid', 'Dawidek', 'ms_sports_male_01@f', 'm'), ('nela', 'Nela', 'aqua_c2165bf6@b', 'k'), ('rita', 'Rita', 'plazowiczka_b287094c@b', 'k')]
# każda pora dnia ma rozpisane 20 zajęć na 20 osób, więc na plaży zawsze ktoś leży, pływa, tańczy i gra; mecze siatkówki 3 na 3 o 11:00 i 15:00
def _pora(**ile): return [k.replace('__', ' ') for k, n in ile.items() for _ in range(n)]
_pory = [
    (8.5, _pora(PLAZA__opala=5, PLAZA2__opala=4, PROMENADA_Z__biega=2, PROMENADA_S__spacer=2, MORZE__plywa=3, KAWIARNIA__kawa=2, PLAZA__rozmawia=2)),
    (11, _pora(SIATKA__siatka=6, PLAZA__opala=4, PLAZA2__opala=3, MORZE__plywa=3, DJ_PLAZA__tanczy=2, LODY__je=2)),
    (13, _pora(PLAZA__opala=3, PLAZA2__leniuchuje=3, BURGER__je=2, PIZZA__je=2, DJ_PLAZA__tanczy=4, MORZE__plywa=4, PLAZA__rozmawia=2)),
    (15, _pora(SIATKA__siatka=6, MORZE__plywa=3, DJ_PLAZA__tanczy=4, PLAZA__leniuchuje=3, PLAZA2__rozmawia=2, LODY__je=2)),
    (17, _pora(DJ_PLAZA__tanczy=6, PLAZA__opala=4, MORZE__plywa=3, PROMENADA_S__spacer=3, KEBAB__je=2, PLAZA2__rozmawia=2)),
    (19, _pora(DJ_PLAZA__tanczy=9, DJ_PLAZA__rozmawia=5, PROMENADA_Z__spacer=3, PLAZA__leniuchuje=3))]
assert all(len(q) == len(_pl) == 20 for _, q in _pory), [len(q) for _, q in _pory]
for k, (id, im, mod, pl) in enumerate(_pl):
    dni = []
    for d in range(3):
        krok = [(3, 7, 9, 11, 13, 17), (7, 9, 13, 3, 11, 19), (11, 13, 3, 7, 17, 9)][d]; p0 = 7.5 + (k * 7 + d * 3) % 9 * .25 + k * .01; z = [(g, q[(k * krok[i] + d * 5 + i) % 20]) for i, (g, q) in enumerate(_pory)]; z[0] = (p0, z[0][1])
        w = [z[0]]
        for g, c in z[1:]:
            if c != w[-1][1]: w.append((g, c))
        dni.append('6 PLAZA2 poza; ' + '; '.join(f'{g:.4g} {c}' for g, c in w) + '; 21 PLAZA2 poza')
    plaz(id, im, mod, ['leniwy', 'wesoły', 'gaduła', 'spokojny', 'pyszny'][k % 5], dni, (1.79 + (k % 4) * .02) if pl == 'm' else 1.67 + (k % 5) * .015, 'k1' if pl == 'k' else ('m1', 'm2')[k % 2], (1.0 + (k % 5) * .03) if pl == 'k' else .93 + (k % 5) * .04, 'SpacerPlazaK' if pl == 'k' else 'SpacerPlaza')

# ------------------------------------------------ DYSKOTEKA I MIASTO: imprezowicze i zwykli mieszkańcy
_im = [('roksana', 'Roksana', 'imprezowiczka_0dbe3922', 'k', 'T05'), ('naomi', 'Naomi', 'imprezowiczka_11baefe5', 'k', 'T07'), ('diana', 'Diana', 'imprezowiczka_13e8d41d', 'k', 'T04'), ('mia', 'Mia', 'imprezowiczka_5117892a', 'k', 'P2'),
       ('oliwia', 'Oliwia', 'imprezowiczka_63960880', 'k', 'HOTEL'), ('kaja', 'Kaja', 'imprezowiczka_f8ecb176', 'k', 'T06'), ('vip', 'Pani Izabela', 'gosc_vip_f94492be', 'k', 'HOTEL'), ('jaden', 'Jaden', 'imprezowicz_4835b56f', 'm', 'T07'),
       ('victor', 'Victor', 'imprezowicz_52120ed0', 'm', 'HOTEL'), ('pan_vip', 'Pan Orłowski', 'vip_c6de61d4', 'm', 'HOTEL'), ('bella', 'Bella', 'ms_female_party_01', 'k', 'T04')]
_poranek = ['KAWIARNIA kawa', 'HOTEL kawa', 'PARK spacer', 'GALERIA zakupy', 'RYNEK telefon', 'PROMENADA_W spacer', 'BANK zalatwia']
_popol = ['GALERIA zakupy', 'MARINA je', 'SALON oglada', 'PROMENADA_S spacer', 'KASYNO automaty', 'KAWIARNIA rozmawia', 'RYNEK rozmawia', 'PORT oglada', 'PIZZA je', 'PROMENADA_Z spacer', 'KASYNO stol', 'PARK telefon', 'LODY je']
_noc = ['PRZED_PULS rozmawia', 'PULS tanczy', 'PULS_BAR piwo', 'PULS rozmawia', 'KASYNO automaty']
for k, (id, im, mod, pl, dom) in enumerate(_im):
    dni = []
    for d in range(3):
        a = 9 + (k + d) % 4 * .5; p = [_popol[(k * 3 + d * 5) % 13], _popol[(k * 3 + d * 5 + 4 + k % 3) % 13], _popol[(k * 3 + d * 5 + 9) % 13]]; w = 21.5 + (k + d * 2) % 4 * .5; n = [_noc[(k + d) % 5], _noc[(k + d + 1 + (k + d) % 2) % 5], 'PULS tanczy' if (k + d) % 5 != 1 else 'PULS_BAR rozmawia']
        if n[1] == n[0]: n[1] = 'PULS tanczy'
        if dom == 'HOTEL' and d == k % 3 or id == 'naomi' and d == 1: p[0] = 'JACHT jacht'
        dni.append(f'6 {dom} spi; {a:g} {_poranek[(k + d * 3) % 7]}; {a + 2:g} {p[0]}; {a + 4.5:g} {p[1]}; {a + 7:g} {p[2]}; {a + 9:g} {dom} dom; {w:g} {n[0]}; {w + 1.2:.4g} {n[1]}; {w + 3:.4g} {n[2]}; {w + 4.5:.4g} PRZED_PULS ' + ('pijany' if (k + d) % 4 == 0 else 'rozmawia') + f'; {w + 5.5:.4g} {dom} spi')
    os_(id, im, mod, ['wesoła' if pl == 'k' else 'wesoły', 'elegancka' if pl == 'k' else 'elegancki', 'głośna' if pl == 'k' else 'głośny'][k % 3], 'impreza', dom, dni, wz=1.82 if pl == 'm' else 1.69 + (k % 4) * .015, glos='k1' if pl == 'k' else ('m1', 'm2')[k % 2], ton=(.97 + (k % 6) * .022) if pl == 'k' else .94 + (k % 4) * .04, chod=['ChodK2', 'ChodK3', 'ChodVip', 'ChodK5'][k % 4] if pl == 'k' else ['ChodPan', 'ChodMlody'][k % 2], auto='metalik_bx10010' if id == 'victor' else '')
_mi = [('ania', 'Ania', 'ms_female_adult_01', 'k', 'P1'), ('basia', 'Basia', 'ms_female_adult_03', 'k', 'T06'), ('celina', 'Celina', 'ms_female_adult_05', 'k', 'P3'), ('dorota', 'Dorota', 'ms_female_adult_07', 'k', 'T04'), ('ela', 'Ela', 'ms_female_adult_08', 'k', 'T07'),
       ('grazyna', 'Grażyna', 'ms_female_adult_13', 'k', 'P5'), ('hela', 'Hela', 'ms_female_adult_17', 'k', 'T05'), ('jurek', 'Jurek', 'ms_male_adult_01', 'm', 'P2'), ('karol', 'Karol', 'ms_male_adult_10', 'm', 'T06'), ('leszek', 'Lechu', 'ms_male_adult_11', 'm', 'P4'),
       ('mirek', 'Mirek', 'ms_male_adult_12', 'm', 'T07'), ('norbert', 'Norbert', 'ms_male_adult_16', 'm', 'T04'), ('prezes', 'Prezes Nowak', 'ms_business_male_03', 'm', 'P1'), ('mecenas', 'Mecenas Lipska', 'ms_business_female_02', 'k', 'T05'), ('pawel', 'Paweł', 'mlody_mieszkaniec_be2e3b1f', 'm', 'P3'),
       ('szymon', 'Szymon', 'postac_a9954ebe', 'm', 'P5'), ('lekarz3', 'Doktor Kot', 'lekarz_b12b1eaa', 'm', 'T06'), ('czeslaw', 'Czesław', 'postac_50269b85', 'm', 'T04'), ('gienek', 'Gienek', 'postac_2e5a5505', 'm', 'P2'), ('radek', 'Radek', 'uslugi_4f17d9be', 'm', 'T07'), ('sportowiec', 'Sławek', 'ms_sports_male_04', 'm', 'P4'), ('biegaczka', 'Renia', 'ms_sports_female_02', 'k', 'T05')]
_r = ['KAWIARNIA kawa', 'DWORZEC stoi', 'PARK spacer', 'BANK zalatwia', 'PROMENADA_Z spacer', 'STACJA stoi', 'GALERIA zakupy', 'PORT oglada', 'SZPITAL siedzi']
_s = ['TOR oglada', 'GALERIA zakupy', 'PIZZA je', 'RYNEK rozmawia', 'BURGER je', 'PARK rozmawia', 'PROMENADA_S spacer', 'SALON oglada', 'KEBAB je', 'DWORZEC siedzi', 'KASYNO automaty', 'LODY je', 'PORT oglada', 'MARINA je', 'PROMENADA_W spacer', 'LAS spacer', 'BAR piwo']
for k, (id, im, mod, pl, dom) in enumerate(_mi):
    dni = []
    for d in range(3):
        a = 7 + (k * 2 + d * 3) % 7 * .5; i = k * 4 + d * 6; z = []
        while len(z) < 4:
            c = _s[i % 17]; i += 3 + (k + d) % 4
            if c not in z and c.split()[0] != _r[(k + d * 4) % 9].split()[0]: z.append(c)
        kon = [f'{a + 9.5:g} {dom} dom; {a + 11.5:g} {z[3]}; {max(a + 13.5, 20.5):g} {dom} spi', f'{a + 9.5:g} {z[3]}; {a + 11.5:g} {dom} spi', f'{a + 9:g} {dom} dom; 21.5 {dom} spi'][(k + d) % 3]
        dni.append(f'6 {dom} dom; {a:g} {_r[(k + d * 4) % 9]}; {a + 2:g} {z[0]}; {a + 4.5:g} {z[1]}; {a + 7:g} {z[2]}; {kon}')
    os_(id, im, mod, ['spokojny', 'gaduła', 'nieśmiały', 'wesoły', 'zrzędliwy'][k % 5], 'mieszkaniec', dom, dni, wz=1.72 + (k % 6) * .022 + (.0 if pl == 'k' else .05) - (.05 if pl == 'k' else 0), glos='k1' if pl == 'k' else ('m1', 'm2')[k % 2], ton=(.94 + (k * 3 % 7) * .025) if pl == 'k' else .9 + (k * 3 % 7) * .035, chod=['ChodK1', 'ChodK3', 'ChodK4', 'SpacerK'][k % 4] if pl == 'k' else ['Chod1', 'Chod2', 'ChodMlody', 'ChodStarszy', 'ChodLuz'][k % 5])

# każde auto z salonu ma jednego właściciela, więc żadne nie jeździ po mieście dwa razy
WLASCICIELE = dict(nyxa='roadster_bx10009', krov='hypergt_bx10018', vexa='s2_spider_bx10008', danny='graphite_bx10014', patryk='grancoupe_bx10019', monika='r9_bx10021', kamil='metalik_bx10010', ewa='l8_bx10011', mateusz='storm_bx10016', gitara='titan_bx10015', victor='v77_bx10023', ordynator='k88_bx10024', salon1='vanta_bx10020', dyrektor='gt_bx10026', trener='b69_bx10022', prezes='hyper_bx10017', diana='s62_bx10025')
for _o in OSOBY:
    if _o['rola'] != 'taxi': _o['auto'] = WLASCICIELE.get(_o['id'], '')
assert set(WLASCICIELE) <= {o['id'] for o in OSOBY} and len(set(WLASCICIELE.values())) == len(WLASCICIELE)
AKCJE = set('dom spi poza trening worek sparing trucht biega spacer opala leniuchuje plywa siatka tanczy automaty stol zakupy oglada je kawa piwo rozmawia telefon stoi siedzi zalatwia zaczepia pijany patrol trener ratownik kurier jacht motorowka taxi autobus praca_lada praca_biuro praca_lekarz praca_ochrona praca_kelner praca_bar praca_karty praca_sprzedaz praca_kasa'.split())

def dzien(t):
    w = []
    for s in t.split(';'):
        f = s.split(); w.append((float(f[0]), f[1], f[2]))
    return w

# godziny otwarcia, te same co w BraxGodzinyMM.cs
CZYNNE = dict(SALON=(9, 20), BIURO=(9, 18), BIURO_T12=(8.5, 13), BANK=(8, 18), GALERIA=(9, 21), MARINA=(10, 22), SILOWNIA=(6, 23), AKADEMIA=(8, 21), BOKS=(7, 21), KASYNO=(11, 26), PULS=(21.5, 29), PULS_BAR=(21.5, 29))
WIECZOR = [('PULS tanczy', 22, 25), ('PROMENADA_S spacer', 19.75, 21.75), ('PULS_BAR piwo', 22, 24.5), ('PROMENADA_W spacer', 20, 22), ('BAR piwo', 20, 22.5), ('PROMENADA_Z spacer', 20.25, 22), ('PULS rozmawia', 22.25, 24.75)]

def godziny():
    """gość wychodzi przed zamknięciem lokalu i wtedy idzie na promenadę albo do domu; po pracy większość jeszcze gdzieś wychodzi"""
    nr = 0
    for o in OSOBY:
        for k, t in enumerate(o['dni']):
            d = dzien(t); w = []
            for i, (h, m, a) in enumerate(d):
                e = d[i + 1][0] if i + 1 < len(d) else 30.
                if m in CZYNNE and not a.startswith('praca') and a not in ('trener',):
                    od, do = CZYNNE[m]
                    if h < od: w.append((h, 'RYNEK', 'spacer') if h < 9 else (h, 'PROMENADA_S', 'spacer')); h = od if od < e else None
                    if h is not None and h < do: w.append((h, m, a))
                    if e > do + .01: w.append((max(do, h or do), *(('PROMENADA_S', 'spacer') if do < 21.5 else (o['dom'], 'dom'))))
                else: w.append((h, m, a))
            if o['rola'] in ('mieszkaniec', 'obsluga', 'szef', 'trener', 'ratownik') and o['model'] and not any(a in ('taxi', 'autobus') for _, _, a in w):
                n = len(w)
                while n and w[n - 1][1] == o['dom']: n -= 1
                wraca = w[n][0] if n < len(w) else 30.
                nr += 1; gdzie, od, do = WIECZOR[(nr * 3 + k) % 7]
                if wraca <= 21 and nr % 4 and w[0][2] != 'spi' and not (gdzie.startswith('PULS') and w[1][0] < 7.5):
                    od = max(od, wraca + .75); m, a = gdzie.split()
                    if od < do - .7 and (m, a) not in [(x[1], x[2]) for x in w]: w = w[:n] + [(wraca, o['dom'], 'dom'), (od, m, a), (do, o['dom'], 'spi')]
            z = []
            for x in w:
                if z and z[-1][0] >= x[0] - 1e-6: z.pop()
                if z and z[-1][1:] == x[1:]: continue
                z.append(x)
            o['dni'][k] = '; '.join(f'{h:.4g} {m} {a}' for h, m, a in z)

def strojZa(o, m, a):
    """jaki strój w tym miejscu: P plażowy, T treningowy, M na miasto"""
    if m in ('PLAZA', 'PLAZA2', 'MORZE', 'SIATKA', 'DJ_PLAZA') and o['plaza']: return 'P'
    if m in ('SILOWNIA', 'AKADEMIA', 'BOKS', 'ARENA1', 'ARENA2') and o['trening'] and a in ('trening', 'worek', 'sparing', 'trener'): return 'T'
    if a == 'biega' and o['trening']: return 'T'
    return 'M' if o['model'] else ('P' if o['plaza'] else 'T')

def sprawdz():
    b = []; widz = {}; suma = {}
    for o in OSOBY:
        if len(o['dni']) != 3: b.append(o['id'] + ': nie trzy dni')
        for k, t in enumerate(o['dni']):
            d = dzien(t); g = [x[0] for x in d]
            if g != sorted(g) or len(set(g)) != len(g) or g[0] != 6: b.append(f"{o['id']} dzień {k + 1}: godziny {g}")
            for h, m, a in d:
                if m not in MIEJSCA: b.append(f"{o['id']}: nieznane miejsce {m}")
                elif a not in AKCJE: b.append(f"{o['id']}: nieznane zajęcie {a}")
                elif strojZa(o, m, a) != 'M' and not MIEJSCA[m][2] and a not in ('spi', 'dom', 'poza') and not (a == 'biega' and o['model']): b.append(f"{o['id']} dzień {k + 1}: bez ubrania w miejscu {m}")
            klucz = tuple((m, a) for _, m, a in d); r = o['rola']
            if klucz in widz and r not in ('autobus', 'taxi', 'kapitan', 'plazowicz'): b.append(f"{o['id']} dzień {k + 1}: taki sam plan jak {widz[klucz]}")
            widz[klucz] = o['id'] + f' dzień {k + 1}'
        if len({tuple(dzien(t)) for t in o['dni']}) != 3: b.append(o['id'] + ': dni się powtarzają')
    if len({o['id'] for o in OSOBY}) != len(OSOBY) or len({o['imie'] for o in OSOBY}) != len(OSOBY): b.append('powtórzone imię albo id')
    ekipa = [o for o in OSOBY if o['rola'] == 'zadymiarz']
    if len(ekipa) < 7 or any(not o['opis'].startswith('WARUNEK ') for o in ekipa): b.append('zadymiarze: za mało albo bez warunku')
    return b

def zageszczenie():
    """ile osób jest w danym miejscu o danej godzinie (dzień 1..3)"""
    w = {}
    for o in OSOBY:
        for k, t in enumerate(o['dni']):
            d = dzien(t)
            for i, (h, m, a) in enumerate(d):
                e = d[i + 1][0] if i + 1 < len(d) else 30.
                x = h
                while x < e: w.setdefault((k, m), {}).setdefault(int(x), []).append(o['imie']); x += 1.
    return w

def tekst():
    L = ['# PLAN DNIA MIASTA MISTRZÓW, zapisuje unity-tools/mistrzowie/windows/zycie/plan_dnia.py']
    for n, (r, p, lekko, op) in MIEJSCA.items(): L.append(f"M|{n}|{r}|" + (p if isinstance(p, str) else ' '.join(f'{v:g}' for v in p)) + f"|{lekko}|{op}")
    for o in OSOBY:
        L.append('O|' + '|'.join([o['id'], o['imie'], o['model'], o['trening'], o['plaza'], f"{o['wz']:.3f}", o['glos'], f"{o['ton']:.3f}", o['char'], o['rola'], o['dom'], o['auto'], o['chod'] or 'Chod1', o['opis'].split('|')[-1], o['opis'].split('|')[0].replace('WARUNEK ', '') if o['opis'].startswith('WARUNEK') else '']))
        for t in o['dni']: L.append('D|' + ';'.join(f"{h:g} {m} {a}" for h, m, a in dzien(t)))
    return '\n'.join(L) + '\n'

def stacja():
    """Właściciel (26.12, 05:17): na stacji obsługuje gość z animacją tankowania, nikt inny ma tam nie stać. Zostaje tylko Kamil, bo on stację prowadzi."""
    dokad = {'stoi': ['DWORZEC', 'RYNEK', 'PORT'], 'zaczepia': ['PORT', 'RYNEK', 'DWORZEC'], 'rozmawia': ['RYNEK', 'PARK'], 'piwo': ['BAR', 'POLANA'], 'telefon': ['RYNEK', 'DWORZEC'], 'oglada': ['SALON', 'TOR']}
    for o in OSOBY:
        if o['id'] == 'kamil': continue
        for k, t in enumerate(o['dni']):
            c = [x.strip() for x in t.split(';')]
            for i, x in enumerate(c):
                h, m, a = x.split()
                if m != 'STACJA': continue
                obok = {c[j].split()[1] for j in (i - 1, i + 1) if 0 <= j < len(c)}
                c[i] = f"{h} {next(z for z in dokad[a][(len(o['id']) + k) % len(dokad[a]):] + dokad[a] if z not in obok)} {a}"
            o['dni'][k] = '; '.join(c)

if __name__ == '__main__':
    godziny(); stacja(); b = sprawdz(); [print('BŁĄD', x) for x in b]
    if '--sprawdz' not in sys.argv: open(WYNIK, 'w', encoding='utf-8').write(tekst())
    z = zageszczenie(); print(len(OSOBY), 'osób,', sum(len(dzien(t)) for o in OSOBY for t in o['dni']), 'pozycji w planach, błędów', len(b))
    if '-v' in sys.argv:
        for m in MIEJSCA:
            print(f'{m:16}', ' '.join('/'.join(f"{len(z.get((k, m), {}).get(h, [])):2}" for k in range(3)) for h in range(8, 28, 2)))
    sys.exit(1 if b else 0)
