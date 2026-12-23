"""OBSADA GALERII GŁÓWNEJ (właściciel 23.12.2026: „do wszystkich sklepów pracowników… każdą postać w dwóch strojach… na razie obstawiamy galerię… potem tych
możemy też wykorzystać po pracy albo w dni wolne”). 56 osób zrobionych od zera w Blenderze; każda ma sklep, branżę, zmianę i życie po pracy.
Kolumny: id modelu, imię, płeć, sklep (nazwa jak na szyldzie), branża (ruchy i kwestie), charakter, głos, ton głosu, wzrost, chód."""
SKLEPY = {}      # skrót miejsca -> (nazwa na szyldzie, opis dla gracza)
def s_(k, szyld, opis=None): SKLEPY[k] = (szyld, opis or szyld.title().replace('Gsm', 'GSM').replace('Rtv', 'RTV').replace('Hifi', 'HiFi') + ' w Galerii Głównej'); return k
_ = [s_(*x.split('=')) for x in """G_MEBLE=SOBCZAK MEBLE;G_NOVA=MODA NOVA;G_URBAN=URBAN STYLE;G_KROK=OBUWIE KROK;G_AURA=PERFUMERIA AURA;G_TECHNO=TECHNO SPOT;G_SLOWO=KSIĘGARNIA SŁOWO;G_JUBILER=JUBILER SREBRO;G_APTEKA=APTEKA ZDROWIE;G_OPTYK=OPTYK WIZJA;G_BUTIK=BUTIK BRAXHORN;G_GSM=GSM CENTRUM;G_HOP=ZABAWKI HOP;G_DOM=DOM I WNĘTRZA;G_MOTO=MOTO I ROWERY;G_CZAS=ZEGARKI CZAS;G_TORBY=TORBY I WALIZKI;G_KWIATY=KWIACIARNIA;G_RTV=ŚWIAT RTV;G_LILA=DROGERIA LILA;G_MARKET=BRAXHORN MARKET;G_LOMBARD=LOMBARD GSM;G_PIZZA=PIZZA NAPOLI;G_KEBAB=KEBAB GRILL;G_SUSHI=SUSHI ZEN;G_BURGER=BURGER BAR;G_PIEROGI=PIEROGI U BABCI;G_THAI=THAI WOK;G_SALATKI=SAŁATKI FRESH;G_DOLCE=CAFÉ DOLCE;G_KINO=KINO;G_STYLE=SPORT STYLE;G_DENIM=DENIM 77;G_KIDS=KIDS WORLD;G_GAMES=GAMES ZONE;G_FOTO=FOTO STUDIO;G_ELEG=ELEGANCJA;G_BUTY=BUTY MIEJSKIE;G_NATURA=KOSMETYKI NATURA;G_AUDIO=AUDIO HIFI;G_PAPIER=PAPIERNIA;G_ELECTRO=BRAXHORN ELECTRONICS;G_PODROZE=BIURO PODRÓŻY;G_PANORAMA=CAFÉ PANORAMA;G_PLUS=TELEFONY PLUS;G_LODY=LODY GELATO;G_OUTDOOR=SPORT OUTDOOR;G_FRYZJER=SALON FRYZJERSKI;G_BIURO=BIURO CENTRUM;G_ARENA=SPORT ARENA;G_OCHRONA=OCHRONA""".split(';')]
LUDZIE = [l.split('|') for l in """adam|Adam|m|G_MEBLE|meble|uprzejmy|m2|1.00|1.82|Chod1
lena|Lena|k|G_MEBLE|meble|wesoła|k1|1.03|1.71|ChodK1
oliwia|Oliwia|k|G_NOVA|moda|wesoła|k1|1.07|1.72|ChodK3
dawid|Dawid|m|G_URBAN|moda|luzak|m2|1.05|1.81|ChodLuz
marta|Marta|k|G_KROK|buty|konkretna|k1|.97|1.69|ChodK2
klaudia|Klaudia|k|G_AURA|uroda|elegancka|k1|.99|1.72|ChodVip
bartek|Bartek|m|G_TECHNO|elektro|gaduła|m2|1.02|1.80|Chod2
irena|Irena|k|G_SLOWO|ksiazki|ciepła|k1|.92|1.65|ChodK2
piotr|Piotr|m|G_JUBILER|bizuteria|spokojny|m1|.96|1.79|ChodPan
joanna|Joanna|k|G_APTEKA|apteka|konkretna|k1|.98|1.70|ChodK1
pawel|Paweł|m|G_OPTYK|optyk|spokojny|m1|.92|1.78|ChodStarszy
nadia|Nadia|k|G_BUTIK|moda|elegancka|k1|1.00|1.74|ChodVip
kacper|Kacper|m|G_GSM|telefony|luzak|m2|1.08|1.79|ChodMlody
zuza|Zuza|k|G_HOP|zabawki|wesoła|k1|1.09|1.66|ChodK3
monika_d|Edyta|k|G_DOM|dom|elegancka|k1|.95|1.70|ChodK2
artur|Artur|m|G_MOTO|moto|konkretny|m1|.94|1.83|ChodTwardy
wiktor|Wiktor|m|G_CZAS|bizuteria|spokojny|m1|.88|1.77|ChodStarszy
sandra|Sandra|k|G_TORBY|torby|uprzejma|k1|1.01|1.71|ChodK4
halina|Halina|k|G_KWIATY|kwiaty|ciepła|k1|.93|1.67|ChodK2
marcin|Marcin|m|G_RTV|elektro|uprzejmy|m2|.98|1.82|Chod1
ania|Ania|k|G_LILA|uroda|wesoła|k1|1.06|1.68|ChodK1
teresa|Teresa|k|G_MARKET|market|gaduła|k1|.94|1.66|ChodK2
szymon|Szymon|m|G_MARKET|market|konkretny|m1|1.00|1.81|Chod1
igor|Igor|m|G_LOMBARD|lombard|cwany|m1|.90|1.80|ChodLuz
luca|Luca|m|G_PIZZA|pizza|wesoły|m2|1.01|1.79|Chod2
emre|Emre|m|G_KEBAB|kebab|gaduła|m1|1.03|1.80|ChodLuz
mai|Mai|k|G_SUSHI|sushi|spokojna|k1|1.05|1.63|ChodK1
julia|Julia|k|G_BURGER|burger|wesoła|k1|1.10|1.70|ChodK3
krystyna|Krystyna|k|G_PIEROGI|pierogi|ciepła|k1|.89|1.62|ChodK2
haru|Haru|m|G_THAI|thai|konkretny|m2|1.03|1.76|ChodMlody
iga|Iga|k|G_SALATKI|salatki|wesoła|k1|1.08|1.69|ChodK3
leon|Leon|m|G_DOLCE|kawa|luzak|m1|.98|1.83|ChodLuz
filip|Filip|m|G_KINO|kino|uprzejmy|m2|1.06|1.80|ChodMlody
wiki|Wiktoria|k|G_KINO|kino|wesoła|k1|1.04|1.70|ChodK1
kamila|Kamila|k|G_STYLE|sport|energiczna|k1|1.02|1.73|ChodK4
olek|Olek|m|G_DENIM|moda|luzak|m2|1.00|1.82|ChodLuz
ewelina|Ewelina|k|G_KIDS|zabawki|ciepła|k1|1.00|1.69|ChodK1
maks|Maks|m|G_GAMES|gry|luzak|m2|1.09|1.75|ChodMlody
robert|Robert|m|G_FOTO|foto|gaduła|m1|.95|1.80|ChodPan
aleksander|Aleks|m|G_ELEG|moda|elegancki|m2|.96|1.83|ChodPan
beata|Beata|k|G_BUTY|buty|elegancka|k1|.96|1.70|ChodVip
natalia|Natalia|k|G_NATURA|uroda|ciepła|k1|1.03|1.71|ChodK3
konrad|Konrad|m|G_AUDIO|elektro|spokojny|m1|.86|1.81|Chod1
grazyna|Grażyna|k|G_PAPIER|ksiazki|gaduła|k1|.91|1.65|ChodK2
patrycja|Patrycja|k|G_ELECTRO|elektro|konkretna|k1|.99|1.73|ChodVip
sebastian|Sebastian|m|G_ELECTRO|elektro|uprzejmy|m2|1.02|1.83|Chod1
renata|Renata|k|G_PODROZE|podroze|uprzejma|k1|.95|1.70|ChodVip
tomek|Tomek|m|G_PANORAMA|kawa|wesoły|m2|1.00|1.81|Chod2
ola|Ola|k|G_PANORAMA|kawa|wesoła|k1|1.08|1.68|ChodK3
mikolaj|Mikołaj|m|G_PLUS|telefony|uprzejmy|m2|1.07|1.82|ChodMlody
gosia|Gosia|k|G_LODY|lody|wesoła|k1|1.01|1.68|ChodK1
grzegorz|Grzegorz|m|G_OUTDOOR|sport|konkretny|m1|.97|1.82|Chod1
dominika|Dominika|k|G_FRYZJER|fryzjer|gaduła|k1|1.02|1.71|ChodK4
magda|Magda|k|G_BIURO|biuro|uprzejma|k1|.98|1.70|ChodK2
kuba|Kuba|m|G_ARENA|sport|energiczny|m2|.95|1.86|ChodLuz
darek|Darek|m|G_OCHRONA|ochrona|surowy|m1|.84|1.88|ChodStraz""".split('\n')]
STARSI = {'irena', 'piotr', 'pawel', 'monika_d', 'wiktor', 'halina', 'teresa', 'krystyna', 'robert', 'grazyna', 'renata', 'beata', 'darek'}     # po pracy spokojniej, bez dyskoteki
DOMY = ['T04', 'P1', 'T06', 'T07', 'P3', 'T05', 'P2', 'T04', 'P5', 'T07', 'T06', 'P4']
PO = ['RYNEK rozmawia', 'PROMENADA_S spacer', 'MARINA je', 'KAWIARNIA kawa', 'PARK spacer', 'BAR piwo', 'PIZZA je', 'PROMENADA_W spacer', 'KASYNO automaty', 'BURGER je', 'SALON oglada', 'LODY je', 'PORT oglada']
RANO = ['KAWIARNIA kawa', 'PARK spacer', 'PROMENADA_Z spacer', 'RYNEK telefon', 'PROMENADA_S spacer', 'BANK zalatwia', 'LODY je', 'DWORZEC siedzi']
NOC = ['PULS tanczy', 'PULS tanczy', 'PULS_BAR piwo', 'PULS rozmawia']
def plany():
    """[(id, imię, model, charakter, dom, trzy dni, wzrost, głos, ton, chód, opis)] – w sklepach dwuosobowych zawsze ktoś jest, w jednoosobowych zmiany są przesunięte"""
    ile = {}; w = []
    for l in LUDZIE: ile[l[3]] = ile.get(l[3], 0) + 1
    nr = {}
    for i, (id, imie, plec, g, br, char, glos, ton, wz, chod) in enumerate(LUDZIE):
        dom = DOMY[(i * 5 + 3) % 12]; k = nr.get(g, 0); nr[g] = k + 1; st = id in STARSI; kasa = 'praca_ochrona' if br == 'ochrona' else 'praca_kasa'; dni = []
        for d in range(3):
            zm = (('A', 'B', 'W'), ('B', 'A', 'C'))[k][d] if ile[g] > 1 else 'ABC'[(i + d) % 3]; p = PO[(i * 3 + d * 5) % 13]; q = PO[(i * 3 + d * 5 + 6) % 13]; r = RANO[(i * 3 + d * 5) % 8]; r2 = RANO[(i * 3 + d * 5 + 3) % 8]; n = NOC[(i + d * 3) % 4]; n2 = NOC[(i + d * 3 + 2) % 4]; dr = (i * 7 + d * 3) % 5 * .1
            if n2 == n: n2 = 'PULS_BAR rozmawia'
            przerwa = 'GALERIA kawa' if (i + d) % 2 else 'GALERIA je'; sala = 'praca_sprzedaz' if br != 'ochrona' else kasa
            if zm == 'A': t = f'6 {dom} dom; {8.9 + dr:.4g} {g} {kasa}; {13 + dr:.4g} {przerwa}; {14 + dr:.4g} {g} {sala}; {16 + dr:.4g} {g} {kasa}; {18 + dr:.4g} {p}; {19.6 + dr:.4g} {dom} dom; ' + (f'{22 + dr:.4g} {n}; {24 + dr:.4g} {n2}; {25.6 + dr:.4g} {dom} spi' if not st and (i + d) % 3 == 0 else f'{20.6 + dr:.4g} {q}; {22.3 + dr:.4g} {dom} spi')
            elif zm == 'B': t = f'6 {dom} dom; {8.5 + dr:.4g} {r}; {10.2 + dr:.4g} {r2}; {11.8 + dr:.4g} {g} {kasa}; {16 + dr:.4g} {przerwa}; {17 + dr:.4g} {g} {sala}; {18.6 + dr:.4g} {g} {kasa}; 20.95 ' + (f'{dom} spi' if st else f'PRZED_PULS rozmawia; {21.8 + dr:.4g} {n}; {23.7 + dr:.4g} {n2}; {25.5 + dr:.4g} {dom} spi')
            elif zm == 'C': t = f'6 {dom} dom; {9.8 + dr:.4g} {g} {kasa}; {14.4 + dr:.4g} {przerwa}; {15.4 + dr:.4g} {g} {sala}; {17.4 + dr:.4g} {g} {kasa}; 20.95 ' + (f'{dom} spi' if st or (i + d) % 2 else f'BAR piwo; {22 + dr:.4g} {n}; {24 + dr:.4g} {dom} spi')
            else: t = f'6 {dom} spi; {9.5 + dr:.4g} {r}; {11.3 + dr:.4g} {p}; {13.5 + dr:.4g} {q}; {15.5 + dr:.4g} {r2}; {17.5 + dr:.4g} {dom} dom; {19.6 + dr:.4g} ' + (f'MARINA je; {22 + dr:.4g} {dom} spi' if st else f'PROMENADA_S spacer; {21.8 + dr:.4g} PULS tanczy; {25.7 + dr:.4g} {dom} spi')
            dni.append(t)
        w.append(('g_' + id, imie + ' · ' + SKLEPY[g][0].title().replace('Gsm', 'GSM').replace('Rtv', 'RTV').replace('Hifi', 'HiFi'), f'g_{id}@miasto', char, dom, dni, float(wz), glos, float(ton), chod, f'WARUNEK {br}|Pracuje: ' + SKLEPY[g][1] + '.'))
    return w
