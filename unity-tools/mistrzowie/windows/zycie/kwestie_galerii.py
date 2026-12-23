"""KWESTIE PRACOWNIKÓW GALERII: powitania, rozmowa i to, co poleca dana branża. Bez form rodzaju, żeby tekst pasował do każdej osoby."""
WSPOLNE = {
 'sklep_wita': ['Dzień dobry, zapraszam do środka.', 'O, Brax. Miło, że wpadasz.', 'Cześć, w czym mogę pomóc?', 'Dzień dobry. Szukasz czegoś konkretnego?', 'Witam, proszę śmiało oglądać.', 'Hej, dobrze cię widzieć w galerii.', 'Dzień dobry, już podchodzę.'],
 'sklep_dzien': ['Dobrze, dziękuję. Dzisiaj sporo ludzi.', 'Spokojnie. Dopiero po południu zrobi się tłok.', 'Jeszcze kilka godzin i idę na promenadę.', 'Super. Wieczorem idziemy tańczyć do PULS.', 'Nogi bolą, ale humor jest.', 'Dziękuję, że pytasz. Mało kto pyta.'],
 'sklep_wolne': ['Dzisiaj już po pracy. Wreszcie.', 'Mam wolne, więc korzystam z pogody.', 'W galerii byłam, to znaczy byliśmy od rana. Teraz odpoczynek.', 'Jutro znowu zmiana, ale dzisiaj się bawię.', 'O, nie poznajesz mnie bez firmowego stroju?'],
}
WSPOLNE['sklep_wolne'][2] = 'Od rana w galerii. Teraz czas na odpoczynek.'
BRANZE = {
 'meble': ['Kuchnie robimy na wymiar, co do centymetra.', 'Ta sofa jest z prawdziwej skóry. Proszę usiąść.', 'Kupujesz nową, a starą zabieramy z mieszkania.', 'Welur jest miękki i łatwo się czyści.', 'Szafa pod sam sufit? Żaden problem.', 'Takie łóżko i człowiek nie chce wstawać.'],
 'dom': ['Jedna dobra lampa i pokój wygląda inaczej.', 'Te zasłony świetnie wyciszają wnętrze.', 'Mamy nowe dywany, bardzo miękkie.', 'Czerń i stal, to teraz najmodniejsze.', 'Do tego dobrałabym czerwone dodatki.'],
 'moda': ['Ten krój leży idealnie.', 'Przymierzalnia jest po prawej.', 'Nowa kolekcja weszła dzisiaj rano.', 'Czarna kurtka pasuje do wszystkiego.', 'Na wieczór do klubu polecam coś z czerwienią.', 'Skrócimy rękawy na miejscu.'],
 'buty': ['Proszę przejść się kawałek, nic nie uciska?', 'Mamy wszystkie rozmiary na zapleczu.', 'Te są lekkie jak piórko.', 'Do biegania po promenadzie idealne.', 'Skóra się ułoży po dwóch dniach.'],
 'torby': ['Ta walizka mieści się do samolotu.', 'Zamek jest metalowy, nie puści.', 'Skórzana torba starczy na lata.', 'Na trening polecam większą, z kieszenią na buty.'],
 'uroda': ['Ten zapach trzyma się do rana.', 'Proszę podać nadgarstek, spróbujemy.', 'Krem z filtrem, na naszą plażę koniecznie.', 'Dla Nyxy na prezent? Mam coś wyjątkowego.', 'Dziś drugi kosmetyk za pół ceny.'],
 'elektro': ['Ten ekran ma prawdziwą czerń.', 'Dźwięk słychać tak, jakby zespół stał obok.', 'Podłączymy wszystko u ciebie w domu.', 'Bateria trzyma dwa dni.', 'Do gier weź ten, nie zatnie się nigdy.', 'Gwarancja jest na pięć lat.'],
 'telefony': ['Szybkę wymienię w pół godziny.', 'Aparat robi świetne zdjęcia po zmroku.', 'Etui dorzucam w prezencie.', 'Przeniosę wszystkie kontakty, spokojnie.', 'Ten model przyszedł wczoraj.'],
 'ksiazki': ['Kryminał na wieczór? Mam trzy dobre.', 'To się czyta jednym tchem.', 'Jest też książka o historii naszej ligi.', 'Notes w twardej oprawie, na plan treningów.', 'Cisza i dobra książka, tego trzeba w tym mieście.'],
 'bizuteria': ['To ręczna robota, każdy kamień osobno.', 'Mechanizm chodzi co do sekundy.', 'Grawer robimy od ręki.', 'Pierścionek? Zachowam to w tajemnicy.', 'Stal, szafir i czarna tarcza. Klasyka.'],
 'apteka': ['Na zakwasy polecam magnez.', 'Proszę przeczytać ulotkę.', 'Maść na stłuczenia, dla zawodników najlepsza.', 'Plastry i bandaże schodzą u nas po każdej gali.', 'Dużo wody i odpoczynek, to też działa.'],
 'optyk': ['Zbadam wzrok, to potrwa dziesięć minut.', 'Te okulary są prawie niewidoczne.', 'Na słońce polecam szkła z filtrem.', 'Oprawki dopasuję na miejscu.'],
 'zabawki': ['Ten robot sam składa się w samochód.', 'Dzieci uwielbiają te klocki.', 'Można się bawić, po to tu jesteśmy.', 'Mamy figurki zawodników z ligi.', 'Pluszowy byk? Najlepiej się sprzedaje.'],
 'moto': ['Rower złożę i ustawię pod ciebie.', 'Klocki do wymiany, zrobię od ręki.', 'Ten kask uratował już niejedną głowę.', 'Rama z karbonu, podniesiesz jednym palcem.'],
 'kwiaty': ['Dla kogo ten bukiet?', 'Róże przyjechały dzisiaj o świcie.', 'Podciąć łodygi i postoją dwa tygodnie.', 'Dorzucę kartkę, napiszesz coś od siebie.', 'Czerwone zawsze działają.'],
 'market': ['Reklamówkę podać?', 'Kartą czy gotówką?', 'Świeże owoce są na końcu alejki.', 'Dzisiaj promocja na wodę.', 'Zapraszam do drugiej kasy.', 'Pieczywo jest jeszcze ciepłe.'],
 'lombard': ['Pokaż, co tam masz.', 'Za ten zegarek dam uczciwą cenę.', 'Sprawdzony, działa, z rachunkiem.', 'Tu nikt nie pyta, skąd. Żartuję, pytam.', 'Lepszej ceny w mieście nie znajdziesz.'],
 'pizza': ['Ciasto wyrabiam sam, codziennie rano.', 'Margherita za pięć minut.', 'Prosto z pieca, uwaga, gorąca.', 'Prawdziwa mozzarella, żadne oszustwo.', 'Ostra czy łagodna?'],
 'kebab': ['Na ostro czy łagodnie?', 'Z podwójnym mięsem, dla zawodnika.', 'Sos czosnkowy robimy sami.', 'W bułce czy w cieście?', 'Po treningu nie ma nic lepszego.'],
 'sushi': ['Ryba jest dzisiaj bardzo świeża.', 'Zestaw dla dwojga, z imbirem.', 'Pałeczki czy widelec?', 'Kroję przy tobie, żebyś widział.', 'Z wasabi ostrożnie.'],
 'burger': ['Podwójny z bekonem?', 'Frytki powiększyć?', 'Wołowina z rancza Wawerów.', 'Za trzy minuty będzie gotowe.', 'Burger mistrza, to nasz numer jeden.'],
 'pierogi': ['Ruskie, prosto z garnka.', 'Zjedz, kochany, bo mizernie wyglądasz.', 'Z mięsem czy z kapustą?', 'Okrasa ze skwarkami, jak u mamy.', 'Lepione ręcznie, każdy jeden.'],
 'thai': ['Kurczak z woka, dwie minuty.', 'Bardzo ostre czy trochę?', 'Makaron smażę na dużym ogniu.', 'Kolendra, limonka i chili. Cały sekret.'],
 'salatki': ['Dużo białka, idealne po treningu.', 'Kroję wszystko na świeżo.', 'Sos osobno, żeby nic nie zmiękło.', 'Awokado i kurczak, to bierze Vexa.', 'Zdrowo i kolorowo.'],
 'kawa': ['Espresso czy coś z mlekiem?', 'Ziarna palimy sami.', 'Na miejscu czy na wynos?', 'Do tego ciasto z malinami?', 'Podwójne, jak zawsze?'],
 'lody': ['Dwie gałki czy trzy?', 'Pistacjowe schodzą najszybciej.', 'Można spróbować, proszę.', 'W wafelku czy w kubeczku?', 'Dzisiaj nowy smak, mango z chili.'],
 'kino': ['Seans zaczyna się za kwadrans.', 'Miejsca w środku, najlepszy widok.', 'Popcorn jest jeszcze ciepły.', 'Pod sufitem masz cały kosmos, zobaczysz.', 'Bilety proszę, sala po lewej.'],
 'sport': ['Rękawice dobiorę do dłoni.', 'Te ochraniacze noszą zawodnicy z ligi.', 'Koszulka oddycha, nie zapocisz się.', 'Hantle dowieziemy pod drzwi.', 'Skakanka i jazda, forma zrobi się sama.'],
 'gry': ['Ta premiera była wczoraj.', 'Pad do testów leży obok, spróbuj.', 'Turniej gramy w każdy piątek.', 'Masz na to rekord? Pokaż.'],
 'foto': ['Uśmiech. Świetnie, jeszcze jedno.', 'Zdjęcie do dokumentów od ręki.', 'Obiektyw do nocnych zdjęć, polecam.', 'Portret mistrza powieszę na wystawie.'],
 'fryzjer': ['Krócej po bokach, będzie idealnie.', 'Mam wolny termin za kwadrans.', 'Rogi omijam, bez obaw.', 'Broda też do poprawki?', 'Co powiesz na coś odważniejszego?'],
 'podroze': ['Wycieczkowiec wypływa z naszego portu.', 'Ostatnie dwa miejsca, widok na ocean.', 'Bilety na pociąg też załatwię.', 'Gdzie lecimy, ciepło czy śnieg?'],
 'ochrona': ['Galeria jest czynna do dwudziestej pierwszej.', 'Kino i kawiarnia są na piętrze.', 'Proszę nie biegać po schodach.', 'Wszystko w porządku, miłych zakupów.', 'Zgubione rzeczy czekają u mnie.'],
 'biuro': ['Proszę chwilę poczekać, już sprawdzam.', 'Kawiarnia jest piętro niżej.', 'Zostawię wiadomość, na pewno oddzwonią.', 'Dokumenty będą gotowe jutro rano.'],
}
BRANZE['dom'][4] = 'Do tego pasują czerwone dodatki.'; BRANZE['pizza'][0] = 'Ciasto wyrabiamy codziennie rano.'
def dodaj(KW, GLOS):
    """dopisuje kategorie do kwestie.KW; nagrywane są tylko głosy, które w danej branży naprawdę pracują"""
    import obsada_galerii as g
    gl = {}
    for l in g.LUDZIE: gl.setdefault(l[4], set()).add(l[6])
    gl['moda'].add('k1'); gl['market'].add('k1')                       # Magda i Beata z dotychczasowej obsady
    for k, l in WSPOLNE.items(): KW[k] = ('mk', l)
    for k, l in BRANZE.items(): GLOS['b_' + k] = sorted(gl.get(k, ())); KW['p_' + k] = ('b_' + k, l)
    return gl
