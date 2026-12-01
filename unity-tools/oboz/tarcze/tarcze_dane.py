#!/usr/bin/env python3
"""OBÓZ — trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije ciosami Areny.
Dla każdego ciosu: Brax w klatce trafienia (punkt kontaktu z kości: knykcie / śródstopie), Nyxa w gardzie z rękami
ułożonymi tak, że PRZÓD tarczy jest dokładnie w punkcie kontaktu, tarcza leży na grzbiecie przedramienia (uchwyt
w dłoni), a ręka jest w naturalnym ułożeniu: łokieć zgina się w swojej osi, skręt ramienia i nadgarstka w zakresie
człowieka, ręka poza tułowiem i głową, nie złożona „w kostkę” (właściciel 22:35: „deformacje”, „brak ręki”).
Wynik dla gry: unity-city/Assets/Oboz/BraxObozTarczeDane.cs + tarcze_liczby.json (liczby do testów).
  python3 tarcze_dane.py [SourceData] [katalog_podglądu]     # SourceData = przywrócona paczka Areny (arena_fighters.py restore)
Układ: Brax w (0,0,0) patrzy w +x (oś Areny), y w górę, +z = prawa strona Braxa. Nyxa stoi w (D, 0, Z) przodem do
Braxa, obrócona o PSI (barki bardziej równolegle do Braxa niż w postawie bokserskiej — tak stoi trzymający tarcze)."""
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arena_rig import Postac

TU = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(TU, '..', '..', '..'))
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData')
OUT = sys.argv[2] if len(sys.argv) > 2 else None             # katalog podglądu (siatki .bin + sceny .json), opcjonalnie
CS = os.path.join(ROOT, 'unity-city/Assets/Oboz/BraxObozTarczeDane.cs')
UP = np.array([0, 1., 0]); X = np.array([1., 0, 0])
def nrm(v): return v / np.linalg.norm(v)

B = Postac(os.path.join(SRC, 'BRAX')); N = Postac(os.path.join(SRC, 'NYXA'))

# cios: akcja Areny i klatka trafienia (największy wyprost w oknie trafienia Areny); N = dokąd patrzy przód tarczy
# ('brax' = na wprost do Braxa, 'tor' = naprzeciw toru pięści / stopy); U = przedramię w górę albo w dół;
# druga ręka: 'obok' (tarcza obok pierwszej), 'para' (obie razem pod kopnięcie), 'garda' (przed twarzą).
CIOSY = {
    'RG_lewy':  dict(akcja='LIGHT_PUNCH', klatka=27, opis='LEWY PROSTY — górna tarcza', druga='garda', N='brax', U='gora'),
    'RG_prawy': dict(akcja='DOUBLE_PUNCH', klatka=13, opis='PRAWY PROSTY — górna tarcza', druga='garda', N='brax', U='gora'),
    'RD_hak':   dict(akcja='COMBO', klatka=33, opis='HAK NA KORPUS — dolna tarcza przed brzuchem', druga='garda', N='tor', U='dol', przysiad=.07),
    'NG':       dict(akcja='HEAVY_KICK', klatka=42, opis='KOPNIĘCIE GÓRA — obie tarcze przed głową', druga='para', N='tor', U='gora'),
    'ND':       dict(akcja='LIGHT_KICK', klatka=36, opis='KOPNIĘCIE DÓŁ — tarcza przy udzie', druga='garda', N='tor', U='dol', przysiad=.10),
}
BAZA_NYXY = ('IDLE', 0)
Z_NYXY = .12              # wszystkie ciosy Braxa trafiają ~12 cm na prawo od jego osi (postawa bokiem) — tam stoi Nyxa
PSI = np.radians(30)      # obrót Nyxy wokół pionu: lewy bark cofnięty (postawa trzymającego tarcze)
D_GARDY = 1.45

# Tarcza (oboz_nowe.tarcza_tajska): uchwyt = początek, +y wzdłuż przedramienia do dłoni, +z = przód.
PRZOD_TARCZY = .145       # przód poduszki przed uchwytem
SRODEK_Y = .11            # środek poduszki pod uchwytem
CHWYT = .075              # uchwyt w dłoni 7,5 cm od nadgarstka (wzdłuż przedramienia)
KONIEC = {'RG_lewy': 33, 'RG_prawy': 30, 'RD_hak': 52, 'NG': 70, 'ND': 60}     # klatka, po której Brax wraca do gardy
TYP = {'RG_lewy': 0, 'RG_prawy': 0, 'RD_hak': 1, 'NG': 2, 'ND': 3}                  # przycisk: RĘKA GÓRA, RĘKA DÓŁ, NOGA GÓRA, NOGA DÓŁ
NAPIS = {'RG_lewy': 'LEWY PROSTY', 'RG_prawy': 'PRAWY PROSTY', 'RD_hak': 'HAK NA KORPUS', 'NG': 'KOPNIĘCIE GÓRA', 'ND': 'KOPNIĘCIE DÓŁ'}


class Ust:
    """Ustawienie Nyxy w świecie Braxa: model (patrzy w +x) obrócony o 180° + PSI wokół y i postawiony w (D, 0, Z)."""
    def __init__(self, D):
        k = np.pi + PSI; c, s = np.cos(k), np.sin(k)
        self.R = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]); self.p = np.array([D, 0, Z_NYXY]); self.D = D
        self.przod = self.R @ X; self.prawo = np.cross(self.przod, UP)          # jej przód i jej prawa strona (świat)
    def do(self, p): return self.R.T @ (np.asarray(p, float) - self.p)          # świat → osie modelu
    def ze(self, p): return self.R @ np.asarray(p, float) + self.p
    def wdo(self, v): return self.R.T @ np.asarray(v, float)
    def ramka(self, p, wektor=False):                                              # (prawo, góra, przód) Nyxy
        q = np.asarray(p, float) - (0 if wektor else self.p)
        return np.array([np.dot(q, self.prawo), q[1], np.dot(q, self.przod)])


def kontakt(P, akcja, fr):
    kosc = sorted(((int(f), h['bone']) for f, h in P.conf[akcja]['hits'].items()))[0][1]
    def pkt(k):
        sw = P.swiat(P.lokal(akcja, k)); nazwa = 'mixamorig' + kosc
        if 'Foot' in kosc:
            return (sw[P.i(nazwa)][:3, 3] + sw[P.i(nazwa.replace('Foot', 'ToeBase'))][:3, 3]) / 2, sw
        return sw[P.i(nazwa + 'Middle1')][:3, 3], sw
    p, sw = pkt(fr); p0, _ = pkt(fr - 3)
    return kosc, p, nrm(p - p0), sw


DLON = {}


def odcinek_do_odcinka(p1, q1, p2, q2, n=7):
    """Najmniejsza odległość próbek odcinka p1–q1 od odcinka p2–q2."""
    najm = 9.
    for s in np.linspace(0, 1, n):
        x = p1 + (q1 - p1) * s; v = q2 - p2; tt = np.clip(np.dot(x - p2, v) / max(np.dot(v, v), 1e-9), 0, 1)
        najm = min(najm, float(np.linalg.norm(x - (p2 + v * tt))))
    return najm


def ocen(lok, reka, W, E, Nn, ust):
    """Pełne IK na kopii pozy + ocena naturalności (wszystko w osiach modelu Nyxy)."""
    proba = list(lok)
    skret = N.ik_zawias(proba, reka, ust.do(W), ust.do(E))
    nadg = N.ustaw_dlon(proba, reka, -ust.wdo(Nn), DLON[reka], udzial=0.)      # tarcza na grzbiecie przedramienia
    sw = N.swiat(proba)
    S, El, Wr = (N.pozycja(sw, reka + k) for k in ('Arm', 'ForeArm', 'Hand'))
    bio, szy, glo = N.pozycja(sw, 'Hips'), N.pozycja(sw, 'Neck'), N.pozycja(sw, 'Head') + np.array([0, .08, 0])
    wnik = max(0., .16 - odcinek_do_odcinka(S + (El - S) * .45, El, bio, szy)) + max(0., .17 - odcinek_do_odcinka(El, Wr, bio, szy))
    wnik += max(0., .17 - odcinek_do_odcinka(El, Wr, glo, glo + np.array([1e-4, 0, 0])))
    U = nrm(Wr - El); Nl = ust.wdo(Nn); srodek = Wr + U * (CHWYT - SRODEK_Y) + Nl * .07      # środek poduszki
    wnik += max(0., .27 - odcinek_do_odcinka(srodek, srodek + U * 1e-4, bio, szy)) + max(0., .26 - float(np.linalg.norm(srodek - glo)))
    wyprost = float(np.linalg.norm(Wr - S) / (np.linalg.norm(El - S) + np.linalg.norm(Wr - El)))
    blad = float(np.linalg.norm(Wr - ust.do(W)))
    koszt = (blad * 20 + wnik * 30 + abs(skret) * .25 + max(0., abs(skret) - np.radians(45)) * 2.5
             + abs(nadg) * .1 + max(0., abs(nadg) - np.radians(90)) * 2.5
             + max(0., .55 - wyprost) * 6 + max(0., wyprost - .94) * 6 + (wyprost - .74) ** 2 * 1.5)
    return koszt, proba, dict(skret_ramienia=float(np.degrees(skret)), skret_nadgarstka=float(np.degrees(nadg)),
                              w_ciele_cm=wnik * 100, blad_cm=blad * 100, wyprost=wyprost)


def trzymaj(lok, reka, Pc, Nc, Uc, ust, zakres=180, ile=350, odchyl=(0,)):
    """Ułożenie tarczy w ręce Nyxy: obrót tarczy wokół normalnej ±zakres, pochylenie ±20°, odchylenie przodu w bok
    (odchyl, stopnie — tarcza może patrzeć lekko skosem), punkt uderzenia w obrębie poduszki (wzdłuż ±15 cm,
    w poprzek ±6 cm). Szybki odsiew po zasięgu, potem pełne IK i ocena naturalności.
    Zwraca (koszt, poza, nadgarstek, łokieć, U, N, info) — poza w osiach modelu, reszta w świecie."""
    if reka not in DLON: DLON[reka] = N.dlon_w_przedramieniu(reka)
    sw = N.swiat(lok)
    S = ust.ze(N.pozycja(sw, reka + 'Arm'))
    l1 = np.linalg.norm(N.pozycja(sw, reka + 'ForeArm') - N.pozycja(sw, reka + 'Arm'))
    l2 = np.linalg.norm(N.pozycja(sw, reka + 'Hand') - N.pozycja(sw, reka + 'ForeArm'))
    U0 = nrm(Uc - Nc * np.dot(Uc, Nc)); N0 = nrm(Nc); kand = []
    for a in np.radians(np.arange(-zakres, zakres + 1, 4 if zakres < 20 else 10)):
        Ua = U0 * np.cos(a) + np.cross(N0, U0) * np.sin(a)
        for g in np.radians(odchyl):
            Ng = N0 * np.cos(g) + np.cross(Ua, N0) * np.sin(g)
            for b in np.radians(np.arange(-20, 21, 10)):
                ax = nrm(np.cross(Ua, Ng)); Nb = Ng * np.cos(b) + np.cross(ax, Ng) * np.sin(b); Ub = nrm(Ua - Nb * np.dot(Ua, Nb))
                lat = np.cross(Ub, Nb)
                for s in np.arange(-.15, .151, .05):
                    for tt in (-.06, 0, .06):
                        G = Pc - Nb * PRZOD_TARCZY + Ub * (SRODEK_Y + s) - lat * tt
                        W = G - Ub * CHWYT; E = W - Ub * l2
                        brak = abs(np.linalg.norm(E - S) - l1)
                        kand.append((brak * 10 + abs(a) * .1 + abs(g) * .25 + abs(b) * .4 + abs(s) * 1.5 + abs(tt), len(kand), W, E, Nb))
    kand.sort(key=lambda k: k[0])
    najl = None
    for koszt0, _, W, E, Nb in kand[:ile]:
        koszt, proba, info = ocen(lok, reka, W, E, Nb, ust)
        if najl is None or koszt0 + koszt < najl[0]: najl = (koszt0 + koszt, proba, W, E, Nb, info)
    koszt, proba, W, E, Nn, info = najl
    sw = N.swiat(proba)
    En = ust.ze(N.pozycja(sw, reka + 'ForeArm')); Wn = ust.ze(N.pozycja(sw, reka + 'Hand'))
    U = nrm(Wn - En); Nn = nrm(Nn - U * np.dot(Nn, U))
    return koszt, proba, Wn, En, U, Nn, dict(info, koszt=float(koszt))


def bark(lok, reka, ust):
    return ust.ze(N.pozycja(N.swiat(lok), reka + 'Arm'))


def cel_gardy(lok, reka, ust):
    """Tarcza w gardzie: 36 cm przed barkiem tej ręki, na wysokości brody, przodem do Braxa, górą lekko do niego."""
    return bark(lok, reka, ust) + ust.przod * .50 + UP * .04, ust.przod, nrm(UP + .12 * ust.przod)


def macierz_tarczy(Wn, U, Nn):
    M = np.eye(4); M[:3, 0] = np.cross(U, Nn); M[:3, 1] = U; M[:3, 2] = Nn; M[:3, 3] = Wn + U * CHWYT
    return M


def wpis(rola, Wn, En, U, Nn, info, Pc=None):
    G = Wn + U * CHWYT
    w = {'rola': rola, 'nadgarstek': Wn.tolist(), 'lokiec': En.tolist(), 'U': U.tolist(), 'N': Nn.tolist(), 'naturalnosc': info}
    if Pc is not None:
        w['kontakt_od_srodka_poduszki_cm'] = round(float(np.linalg.norm(G + Nn * PRZOD_TARCZY - U * SRODEK_Y - Pc)) * 100, 1)
        w['odleglosc_od_przodu_cm'] = round(float(np.dot(Pc - (G + Nn * PRZOD_TARCZY), Nn)) * 100, 1)
    return w


def scena(nazwa, c):
    akcja, fr = c['akcja'], c['klatka']
    kosc, P, v, swB = kontakt(B, akcja, fr)
    vh = nrm(np.array([v[0], 0, v[2]]))                      # kierunek uderzenia w poziomie
    Ps = P + v * .03                                         # przód pięści / goleni ~3 cm przed kością
    U0 = UP if c['U'] == 'gora' else -UP
    najl = None
    # odległość Nyxy i ręka pod cios: wybór po naturalności ręki z tarczą „cel” (przy parze tarcz — obu rąk)
    for D in np.arange(Ps[0] + .42, Ps[0] + .78, .06):
        ust = Ust(float(D)); baza = N.lokal(*BAZA_NYXY)
        if c.get('przysiad'): N.przysiad(baza, c['przysiad'], np.array([1., 0, 0]))
        Nrm0 = ust.przod if c['N'] == 'brax' else -vh
        Uc = nrm(U0 + .15 * ust.przod) if c['N'] == 'brax' else U0
        for reka in ('Left', 'Right'):
            w1 = trzymaj(baza, reka, Ps, Nrm0, Uc, ust, ile=260, odchyl=(-15, 0, 15))
            druga = 'Left' if reka == 'Right' else 'Right'
            if c['druga'] == 'garda':
                suma = w1[0]; w2 = None
            else:                                            # para: druga tarcza równolegle, tuż obok pierwszej, po swojej stronie
                M0 = macierz_tarczy(w1[2], w1[4], w1[5]); bok = ust.prawo * (1. if druga == 'Right' else -1.)
                lat = M0[:3, 0] if np.dot(M0[:3, 0], bok) > 0 else -M0[:3, 0]
                Pc = M0[:3, 3] + M0[:3, 2] * PRZOD_TARCZY - M0[:3, 1] * SRODEK_Y + lat * .225
                w2 = trzymaj(w1[1], druga, Pc, M0[:3, 2], M0[:3, 1], ust, ile=260, odchyl=(-20, 0, 20)); suma = w1[0] + w2[0]
            if najl is None or suma < najl[0]: najl = (suma, w1, w2, reka, ust)
    _, w1, w2, cel, ust = najl
    koszt, lokN, Wn, En, U, Nn, info = w1
    druga = 'Left' if cel == 'Right' else 'Right'
    raport = {'cios': nazwa, 'opis': c['opis'], 'akcja': akcja, 'klatka': fr, 'czas_trafienia': round(float(B.akcja(akcja)[1][fr]), 3),
              'kosc': kosc, 'kontakt': [round(float(x), 3) for x in P], 'kontakt_pelny': Ps.tolist(),
              'kierunek': [round(float(x), 3) for x in vh], 'D': round(ust.D, 3), 'tarcze': {}}
    raport['tarcze'][cel] = wpis('cel', Wn, En, U, Nn, info, Ps)
    tarcze = [macierz_tarczy(Wn, U, Nn)]
    if w2 is None:                                           # druga ręka w gardzie
        Pc, Nc, Uc = cel_gardy(lokN, druga, ust)
        w2 = trzymaj(lokN, druga, Pc, Nc, Uc, ust, ile=700, odchyl=(-40, -20, 0, 20, 40))
    koszt2, lokN, Wn, En, U, Nn, info = w2
    raport['tarcze'][druga] = wpis(c['druga'], Wn, En, U, Nn, info)
    tarcze.append(macierz_tarczy(Wn, U, Nn))
    raport['ust'] = ust
    if OUT: zapisz_podglad(nazwa, B.skin(swB), lokN, ust, tarcze, [P.tolist(), Ps.tolist()])
    return raport


def zapisz_podglad(nazwa, VB, lokN, ust, tarcze, punkty):
    VN = N.skin(N.swiat(lokN))
    VN[:, :3] = VN[:, :3] @ ust.R.T + ust.p; VN[:, 3:6] = VN[:, 3:6] @ ust.R.T
    post = []
    if VB is not None: VB.astype(np.float32).tofile(f'{OUT}/BRAX@{nazwa}.bin'); post.append(f'BRAX@{nazwa}')
    VN.astype(np.float32).tofile(f'{OUT}/NYXA@{nazwa}.bin'); post.append(f'NYXA@{nazwa}')
    json.dump({'postacie': post, 'tarcze': [M.T.reshape(-1).tolist() for M in tarcze], 'punkty': punkty}, open(f'{OUT}/scena_{nazwa}.json', 'w'))


def garda():
    ust = Ust(D_GARDY); lokN = N.lokal(*BAZA_NYXY); out = {}; tarcze = []
    for reka in ('Left', 'Right'):
        Pc, Nc, Uc = cel_gardy(lokN, reka, ust)
        koszt, lokN, Wn, En, U, Nn, info = trzymaj(lokN, reka, Pc, Nc, Uc, ust, ile=700, odchyl=(-40, -20, 0, 20, 40))
        out[reka] = wpis('garda', Wn, En, U, Nn, info); tarcze.append(macierz_tarczy(Wn, U, Nn))
    if OUT: zapisz_podglad('GARDA', B.skin(B.swiat(B.lokal('IDLE', 0))), lokN, ust, tarcze, [])
    return out, ust


def ramka_braxa(p):
    p = np.asarray(p, float); return np.array([p[2], p[1], p[0]])   # (prawo, góra, przód) Braxa


def v3(v): return 'new Vector3(%.4ff, %.4ff, %.4ff)' % tuple(float(x) for x in v)


def reka_cs(r, ust):
    return ('new Reka { rola = "%s", nadgarstek = %s, lokiec = %s, U = %s, N = %s }'
            % (r['rola'], v3(ust.ramka(r['nadgarstek'])), v3(ust.ramka(r['lokiec'])), v3(ust.ramka(r['U'], True)), v3(ust.ramka(r['N'], True))))


def zapisz_cs(wyniki, g, ustg, sciezka):
    w = ['// WYGENEROWANE przez unity-tools/oboz/tarcze/tarcze_dane.py z eksportu Areny v271 (BRAX, NYXA). Nie edytować ręcznie.',
         '// Trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije dwa ciosy z Areny.',
         '// Ramki: (prawo, góra, przód) postaci, metry Areny (×K w świecie). Brax: korzeń Braxa. Ręce Nyxy: korzeń Nyxy,',
         '// która stoi w punkcie (z, 0, d) ramki Braxa i patrzy w kierunku PrzodNyxy (ramka Braxa).',
         '// Kontakt = przód pięści / goleni w klatce trafienia. przysiad = o ile Nyxa obniża biodra (stopy w miejscu).',
         'using UnityEngine;', '', 'public static class BraxObozTarczeDane', '{',
         '    public sealed class Reka { public string rola; public Vector3 nadgarstek, lokiec, U, N; }',
         '    public sealed class Cios { public string id, napis, akcja, kosc; public int typ, klatka, klatkaKonca; public float d, z, przysiad; public Vector3 kontakt; public Reka lewa, prawa; }',
         '    public const float PrzodTarczy = %.3ff, SrodekPoduszki = %.3ff, Chwyt = %.3ff, ZNyxy = %.3ff, DGardy = %.3ff;' % (PRZOD_TARCZY, SRODEK_Y, CHWYT, Z_NYXY, ustg.D),
         '    public static readonly Vector3 PrzodNyxy = %s;' % v3(ramka_braxa(ustg.przod)),
         '    public static readonly Reka GardaLewa = %s;' % reka_cs(g['Left'], ustg),
         '    public static readonly Reka GardaPrawa = %s;' % reka_cs(g['Right'], ustg),
         '    public static readonly Cios[] Ciosy =', '    {']
    for r in wyniki:
        k = r['cios']; ust = r['ust']
        w.append('        new Cios { id = "%s", napis = "%s", typ = %d, akcja = "%s", kosc = "%s", klatka = %d, klatkaKonca = %d, d = %.3ff, z = %.3ff, przysiad = %.3ff, kontakt = %s,'
                 % (k, NAPIS[k], TYP[k], r['akcja'], r['kosc'], r['klatka'], KONIEC[k], r['D'], Z_NYXY, CIOSY[k].get('przysiad', 0.), v3(ramka_braxa(r['kontakt_pelny']))))
        w.append('            lewa = %s,' % reka_cs(r['tarcze']['Left'], ust))
        w.append('            prawa = %s },' % reka_cs(r['tarcze']['Right'], ust))
    w += ['    };', '}', '']
    open(sciezka, 'w', encoding='utf-8').write('\n'.join(w))


if __name__ == '__main__':
    wyniki = [scena(k, c) for k, c in CIOSY.items()]
    g, ustg = garda()
    zapisz_cs(wyniki, g, ustg, CS)
    for r in wyniki: del r['ust']
    zaokr = lambda o: [zaokr(x) for x in o] if isinstance(o, list) else {k: zaokr(v) for k, v in o.items()} if isinstance(o, dict) else round(o, 4) if isinstance(o, float) else o
    json.dump(zaokr({'ciosy': wyniki, 'garda': g, 'D_gardy': ustg.D, 'Z_nyxy': Z_NYXY, 'psi_stopnie': float(np.degrees(PSI)), 'koniec': KONIEC, 'typ': TYP}),
              open(os.path.join(TU, 'tarcze_liczby.json'), 'w'), ensure_ascii=False, indent=1)
    print('zapisano', CS)
    for r in wyniki + [{'cios': 'GARDA', 'akcja': '-', 'czas_trafienia': 0, 'kontakt': [], 'D': ustg.D, 'tarcze': g}]:
        print(r['cios'], r['akcja'], 't=%.2f' % r['czas_trafienia'], 'kontakt', r['kontakt'], 'D', r['D'])
        for k, t in r['tarcze'].items():
            print('   ', k, t['rola'], 'od środka %s cm' % t.get('kontakt_od_srodka_poduszki_cm', '-'), {a: round(b, 1) if abs(b) > 2 else round(b, 2) for a, b in t['naturalnosc'].items()})
