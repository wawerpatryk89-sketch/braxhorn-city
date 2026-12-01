#!/usr/bin/env python3
"""OBÓZ — trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije ciosami Areny.
Wynik dla gry: unity-city/Assets/Oboz/BraxObozTarczeDane.cs (ułożenie rąk Nyxy i klatki trafień Braxa) + tarcze_liczby.json.
  python3 tarcze_dane.py [SourceData] [katalog_podglądu]     # SourceData = przywrócona paczka Areny (arena_fighters.py restore)
Dla każdego ciosu: Brax w klatce trafienia (punkt kontaktu z kości: knykcie / śródstopie), Nyxa w gardzie z IK rąk tak,
że PRZÓD tarczy jest dokładnie w punkcie kontaktu, a tarcza leży na przedramieniu (uchwyt w dłoni).
Wynik: post/scena_<cios>.json + siatki .bin do podglądu (postacie.html?scena=...), oraz liczby do gry (tarcze_liczby.json).
Układ: Brax w (0,0,0) patrzy w +x (oś Areny), Nyxa w (D,0,0) patrzy w −x; y w górę; +z = prawa strona Braxa = lewa Nyxy."""
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from arena_rig import Postac, z_do

TU = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(TU, '..', '..', '..'))
SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, 'unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData')
OUT = sys.argv[2] if len(sys.argv) > 2 else None             # katalog podglądu (siatki .bin + sceny .json), opcjonalnie
CS = os.path.join(ROOT, 'unity-city/Assets/Oboz/BraxObozTarczeDane.cs')
UP = np.array([0, 1., 0]); X = np.array([1., 0, 0])
def nrm(v): return v / np.linalg.norm(v)

B = Postac(os.path.join(SRC, 'BRAX')); N = Postac(os.path.join(SRC, 'NYXA'))

# cios: akcja Areny, grupa trafienia, ręce Nyxy: (ręka, rola) — rola: 'cel' tarcza w punkcie kontaktu,
# 'para' druga tarcza obok przy kopnięciu, 'garda' tarcza przy twarzy; ułożenie przedramienia: 'gora' / 'dol'
CIOSY = {
    'RG_lewy':  dict(akcja='LIGHT_PUNCH', klatka=27, opis='LEWY PROSTY — górna tarcza (prawa ręka trzymającej)', D=1.24, cel='Right', druga='obok', N='brax', U='gora'),
    'RG_prawy': dict(akcja='DOUBLE_PUNCH', klatka=13, opis='PRAWY PROSTY — górna tarcza (lewa ręka)', D=1.26, cel='Left', druga='obok', N='brax', U='gora'),
    'RD_hak':   dict(akcja='COMBO', klatka=33, opis='HAK NA KORPUS — tarcza przy prawym boku brzucha (prawa ręka)', D=1.08, cel='Right', druga='garda', N='noga', U='dol', przysiad=.07),
    'NG':       dict(akcja='HEAVY_KICK', klatka=42, opis='KOPNIĘCIE GÓRA — obie tarcze przy głowie', D=1.26, cel='Left', druga='para', N='noga', U='gora'),
    'ND':       dict(akcja='LIGHT_KICK', klatka=36, opis='KOPNIĘCIE DÓŁ — tarcza przy udzie (prawa ręka)', D=1.26, cel='Right', druga='garda', N='noga', U='dol', przysiad=.10),
}
Z_NYXY = .12              # wszystkie ciosy Braxa trafiają ~12 cm na prawo od jego osi (postawa bokiem) — tam stoi Nyxa
BAZA_NYXY = ('IDLE', 0)

# Tarcza (oboz_nowe.tarcza_tajska): uchwyt = początek, +y wzdłuż przedramienia do dłoni, +z = przód.
PRZOD_TARCZY = .145       # przód poduszki przed uchwytem
SRODEK_Y = .11            # środek poduszki pod uchwytem
CHWYT = .075              # uchwyt w dłoni 7,5 cm od nadgarstka (wzdłuż przedramienia)


def kontakt(P, akcja, fr):
    hits = P.conf[akcja]['hits']
    kosc = sorted(((int(f), h['bone']) for f, h in hits.items()))[0][1]
    def pkt(k):
        sw = P.swiat(P.lokal(akcja, k)); nazwa = 'mixamorig' + kosc
        if 'Foot' in kosc:
            return (sw[P.i(nazwa)][:3, 3] + sw[P.i(nazwa.replace('Foot', 'ToeBase'))][:3, 3]) / 2, sw
        k2 = [i for i, nd in enumerate(P.nodes) if nd['parent'] == P.i(nazwa) and 'Middle1' in nd['name']]
        return sw[k2[0]][:3, 3], sw
    p, sw = pkt(fr); p0, _ = pkt(fr - 3)
    return fr, kosc, p, nrm(p - p0), sw


def do_nyxy(p, D, korzen):      # świat → surowe osie modelu Nyxy (obrót o 180° wokół y)
    q = p - np.array([D, 0, Z_NYXY]); return np.array([-q[0], q[1], -q[2]]) + korzen


def ze_nyxy(p, D, korzen):
    q = p - korzen; return np.array([-q[0], q[1], -q[2]]) + np.array([D, 0, Z_NYXY])


def trzymaj(lokN, reka, Pc, Nc, Uc, D, korzenN, zakres=35):
    """Ułożenie tarczy w ręce Nyxy (szukanie + IK). Zwraca nadgarstek/łokieć celu, U, N oraz nadgarstek/łokieć po IK."""
    bok = 1. if reka == 'Left' else -1.
    # Szukamy ułożenia tarczy, które ręka da radę złapać z przedramieniem WZDŁUŻ tarczy (pasek na przedramieniu):
    # obrót tarczy wokół normalnej ±35°, pochylenie ±20°, punkt uderzenia w obrębie poduszki (wzdłuż ±15 cm,
    # w poprzek ±6 cm). Koszt: brak zasięgu łokcia + odchylenie od zamierzonego ułożenia.
    sw = N.swiat(lokN)
    S = ze_nyxy(N.pozycja(sw, reka + 'Arm'), D, korzenN)
    l1 = np.linalg.norm(N.pozycja(sw, reka + 'ForeArm') - N.pozycja(sw, reka + 'Arm'))
    l2 = np.linalg.norm(N.pozycja(sw, reka + 'Hand') - N.pozycja(sw, reka + 'ForeArm'))
    U0r = nrm(Uc - Nc * np.dot(Uc, Nc)); Nn0 = nrm(Nc)
    najl = None
    for a in np.radians(np.arange(-zakres, zakres + 1, 4 if zakres < 20 else 5)):
        Ua = U0r * np.cos(a) + np.cross(Nn0, U0r) * np.sin(a)
        for b in np.radians(np.arange(-20, 21, 5)):
            ax = nrm(np.cross(Ua, Nn0)); Nb = Nn0 * np.cos(b) + np.cross(ax, Nn0) * np.sin(b); Ub = nrm(Ua - Nb * np.dot(Ua, Nb))
            lat = np.cross(Ub, Nb)
            for s in np.arange(-.15, .151, .03):
                for tt in (-.06, 0, .06):
                    G = Pc - Nb * PRZOD_TARCZY + Ub * (SRODEK_Y + s) - lat * tt
                    W = G - Ub * CHWYT; E = W - Ub * l2
                    koszt = abs(np.linalg.norm(E - S) - l1) * 10 + abs(a) * .3 + abs(b) * .5 + abs(s) * 1.5 + abs(tt)
                    if najl is None or koszt < najl[0]: najl = (koszt, W, E, Ub, Nb)
    _, W, E, U, Nn = najl
    for it in range(3):
        N.ik_ramie(lokN, reka, do_nyxy(W, D, korzenN), do_nyxy(E + (E - (S + W) / 2) * .5, D, korzenN))
        sw = N.swiat(lokN)
    En = ze_nyxy(N.pozycja(sw, reka + 'ForeArm'), D, korzenN); Wn = ze_nyxy(N.pozycja(sw, reka + 'Hand'), D, korzenN)
    U = nrm(Wn - En); Nn = nrm(Nn - U * np.dot(Nn, U))
    return W, E, U, Nn, Wn, En, S


def scena(nazwa, c):
    akcja = c['akcja']
    sw0 = B.swiat(B.lokal(akcja, 0)); grunt = 0.; biodra = B.pozycja(sw0, 'Hips')
    korzenB = np.zeros(3)                                  # korzeń = początek szkieletu Areny (jak korzeń postaci w Unity)
    fr, kosc, P, v, swB = kontakt(B, akcja, c['klatka'])
    P = P - korzenB
    czas = float(B.akcja(akcja)[1][fr])
    vh = nrm(np.array([v[0], 0, v[2]]))                      # kierunek uderzenia w poziomie
    Ps = P + v * .03                                         # przód pięści / goleni ~3 cm przed kością
    D = c['D']
    lokN = N.lokal(*BAZA_NYXY); swN0 = N.swiat(lokN)
    korzenN = np.zeros(3)
    if c.get('przysiad'): N.przysiad(lokN, c['przysiad'], np.array([1., 0, 0]))
    # cele tarcz (świat)
    U0 = UP if c['U'] == 'gora' else -UP
    if c['N'] == 'brax':
        U0 = nrm(UP + .18 * -X); Nrm0 = -X                 # tarcza na wprost, górą lekko do Braxa
    elif c['N'] == 'pol':
        Nrm0 = nrm(-vh - X)                                  # hak: między Braxem a torem pięści
    else:
        Nrm0 = -vh
    cele = {}
    cel = c['cel']; druga = 'Left' if cel == 'Right' else 'Right'
    cele[cel] = (Ps, Nrm0, U0)
    bok = 1. if druga == 'Left' else -1.                     # lewa Nyxy = +z
    if c['druga'] == 'obok':
        cele[druga] = (np.array([D - .40, 1.20, Z_NYXY + .16 * bok]), -X, nrm(UP + .12 * -X))
    elif c['druga'] == 'para':
        lat = nrm(np.cross(U0, Nrm0)); lat = lat if lat[2] * bok > 0 else -lat
        cele[druga] = (Ps + lat * .215, Nrm0, U0)
    else:                                                    # garda: tarcza przed twarzą
        cele[druga] = (np.array([D - .36, 1.16, Z_NYXY + .1 * bok]), -X, nrm(UP + .1 * -X))
    raport = {'cios': nazwa, 'opis': c['opis'], 'akcja': akcja, 'klatka': fr, 'czas_trafienia': round(czas, 3), 'kosc': kosc,
              'kontakt': [round(float(x), 3) for x in P], 'kontakt_pelny': Ps.tolist(), 'kierunek': [round(float(x), 3) for x in vh], 'D': D, 'tarcze': {}}
    tarcze = []
    kolej = [cel, druga]
    for reka in kolej:
        Pc, Nc, Uc = cele[reka]
        if reka == druga and c['druga'] == 'para':          # druga tarcza równolegle do pierwszej, tuż obok
            M0 = tarcze[0]; lat = M0[:3, 0] if np.dot(M0[:3, 0], np.array([0, 0, 1.])) * (1 if druga == 'Left' else -1) > 0 else -M0[:3, 0]
            Pc = M0[:3, 3] + M0[:3, 2] * PRZOD_TARCZY - M0[:3, 1] * SRODEK_Y + lat * .22; Nc = M0[:3, 2]; Uc = M0[:3, 1]
        W, E, U, Nn, Wn, En, S = trzymaj(lokN, reka, Pc, Nc, Uc, D, korzenN, 12 if (reka == druga and c['druga'] == 'para') else 35)
        blad = float(np.linalg.norm(Wn - W))
        G = Wn + U * CHWYT; Xp = np.cross(U, Nn)
        M = np.eye(4); M[:3, 0] = Xp; M[:3, 1] = U; M[:3, 2] = Nn; M[:3, 3] = G
        tarcze.append(M)
        raport['tarcze'][reka] = {'rola': 'cel' if reka == cel else c['druga'], 'uchwyt': [round(float(x), 3) for x in G],
                                 'nadgarstek': Wn.tolist(), 'lokiec': En.tolist(), 'U': U.tolist(), 'N': Nn.tolist(),
                                 'kontakt_od_srodka_poduszki_cm': round(float(np.linalg.norm(G + Nn * PRZOD_TARCZY - U * SRODEK_Y - Pc)) * 100, 1),
                                 'odleglosc_od_przodu_cm': round(float(np.dot(Pc - (G + Nn * PRZOD_TARCZY), Nn)) * 100, 1),
                                 'blad_dloni_cm': round(blad * 100, 1), 'zasieg_barku_m': round(float(np.linalg.norm(W - S)), 3)}
    # dłonie wzdłuż przedramienia (palce na uchwycie)
    sw = N.swiat(lokN)
    for reka in cele:
        h = N.i(reka + 'Hand'); m = [i for i, nd in enumerate(N.nodes) if nd['parent'] == h and 'Middle1' in nd['name']][0]
        f = N.i(reka + 'ForeArm')
        N.obroc_kosc(lokN, sw, h, z_do(sw[m][:3, 3] - sw[h][:3, 3], sw[h][:3, 3] - sw[f][:3, 3])); sw = N.swiat(lokN)
    # siatki
    VB = B.skin(swB); VB[:, :3] -= korzenB
    VN = N.skin(N.swiat(lokN))
    q = VN[:, :3] - korzenN; VN[:, 0] = -q[:, 0] + D; VN[:, 1] = q[:, 1]; VN[:, 2] = -q[:, 2] + Z_NYXY; VN[:, 3] *= -1; VN[:, 5] *= -1
    if OUT:
        VB.astype(np.float32).tofile(f'{OUT}/BRAX@{nazwa}.bin'); VN.astype(np.float32).tofile(f'{OUT}/NYXA@{nazwa}.bin')
        json.dump({'postacie': [f'BRAX@{nazwa}', f'NYXA@{nazwa}'], 'tarcze': [M.T.reshape(-1).tolist() for M in tarcze],
                   'punkty': [P.tolist(), Ps.tolist()]}, open(f'{OUT}/scena_{nazwa}.json', 'w'))
    return raport


KONIEC = {'RG_lewy': 33, 'RG_prawy': 30, 'RD_hak': 52, 'NG': 70, 'ND': 60}     # klatka, po której Brax wraca do gardy
TYP = {'RG_lewy': 0, 'RG_prawy': 0, 'RD_hak': 1, 'NG': 2, 'ND': 3}                  # przycisk: RĘKA GÓRA, RĘKA DÓŁ, NOGA GÓRA, NOGA DÓŁ
NAPIS = {'RG_lewy': 'LEWY PROSTY', 'RG_prawy': 'PRAWY PROSTY', 'RD_hak': 'HAK NA KORPUS', 'NG': 'KOPNIĘCIE GÓRA', 'ND': 'KOPNIĘCIE DÓŁ'}


def garda(D=1.22):
    lokN = N.lokal(*BAZA_NYXY); korzenN = np.zeros(3)
    out = {}
    for reka, bok in (('Left', 1.), ('Right', -1.)):
        W, E, U, Nn, Wn, En, S = trzymaj(lokN, reka, np.array([D - .36, 1.16, Z_NYXY + .1 * bok]), -X, nrm(UP + .1 * -X), D, korzenN)
        out[reka] = {'rola': 'garda', 'nadgarstek': Wn.tolist(), 'lokiec': En.tolist(), 'U': U.tolist(), 'N': Nn.tolist()}
    return out, D


def ramka_nyxy(p, D, wektor=False):
    p = np.asarray(p, float)
    if wektor: return np.array([-p[2], p[1], -p[0]])
    return np.array([-(p[2] - Z_NYXY), p[1], -(p[0] - D)])     # (prawo, góra, przód) Nyxy


def ramka_braxa(p):
    p = np.asarray(p, float); return np.array([p[2], p[1], p[0]])   # (prawo, góra, przód) Braxa


def v3(v): return 'new Vector3(%.4ff, %.4ff, %.4ff)' % tuple(float(x) for x in v)


def reka_cs(r, D):
    return ('new Reka { rola = "%s", nadgarstek = %s, lokiec = %s, U = %s, N = %s }'
            % (r['rola'], v3(ramka_nyxy(r['nadgarstek'], D)), v3(ramka_nyxy(r['lokiec'], D)),
               v3(ramka_nyxy(r['U'], D, True)), v3(ramka_nyxy(r['N'], D, True))))


def zapisz_cs(wyniki, g, Dg, sciezka):
    w = ['// WYGENEROWANE przez unity-tools/oboz/tarcze/tarcze_dane.py z eksportu Areny v271 (BRAX, NYXA). Nie edytować ręcznie.',
         '// Trening na tarczach tajskich (właściciel 1.12, 21:36): Nyxa trzyma tarcze, Brax bije dwa ciosy z Areny.',
         '// Ramki: (prawo, góra, przód) postaci, metry Areny (×K w świecie). Brax: korzeń Braxa. Ręce Nyxy: korzeń Nyxy,',
         '// która stoi w punkcie (z, 0, d) ramki Braxa przodem do niego. Kontakt = przód pięści / goleni w klatce trafienia.',
         '// przysiad = o ile Nyxa obniża biodra (stopy w miejscu, IK nóg), żeby sięgnąć tarczą nisko.',
         'using UnityEngine;', '', 'public static class BraxObozTarczeDane', '{',
         '    public sealed class Reka { public string rola; public Vector3 nadgarstek, lokiec, U, N; }',
         '    public sealed class Cios { public string id, napis, akcja, kosc; public int typ, klatka, klatkaKonca; public float d, z, przysiad; public Vector3 kontakt; public Reka lewa, prawa; }',
         '    public const float PrzodTarczy = %.3ff, SrodekPoduszki = %.3ff, Chwyt = %.3ff, ZNyxy = %.3ff, DGardy = %.3ff;' % (PRZOD_TARCZY, SRODEK_Y, CHWYT, Z_NYXY, Dg),
         '    public static readonly Reka GardaLewa = %s;' % reka_cs(g['Left'], Dg),
         '    public static readonly Reka GardaPrawa = %s;' % reka_cs(g['Right'], Dg),
         '    public static readonly Cios[] Ciosy =', '    {']
    for r in wyniki:
        k = r['cios']
        w.append('        new Cios { id = "%s", napis = "%s", typ = %d, akcja = "%s", kosc = "%s", klatka = %d, klatkaKonca = %d, d = %.3ff, z = %.3ff, przysiad = %.3ff, kontakt = %s,'
                 % (k, NAPIS[k], TYP[k], r['akcja'], r['kosc'], r['klatka'], KONIEC[k], r['D'], Z_NYXY, CIOSY[k].get('przysiad', 0.), v3(ramka_braxa(r['kontakt_pelny']))))
        w.append('            lewa = %s,' % reka_cs(r['tarcze']['Left'], r['D']))
        w.append('            prawa = %s },' % reka_cs(r['tarcze']['Right'], r['D']))
    w += ['    };', '}', '']
    open(sciezka, 'w', encoding='utf-8').write('\n'.join(w))


if __name__ == '__main__':
    wyniki = [scena(k, c) for k, c in CIOSY.items()]
    g, Dg = garda()
    zaokr = lambda o: [zaokr(x) for x in o] if isinstance(o, list) else {k: zaokr(v) for k, v in o.items()} if isinstance(o, dict) else round(o, 4) if isinstance(o, float) else o
    json.dump(zaokr({'ciosy': wyniki, 'garda': g, 'D_gardy': Dg, 'Z_nyxy': Z_NYXY, 'koniec': KONIEC, 'typ': TYP}),
              open(os.path.join(TU, 'tarcze_liczby.json'), 'w'), ensure_ascii=False, indent=1)
    zapisz_cs(wyniki, g, Dg, CS)
    print('zapisano', CS)
    for r in wyniki:
        print(r['cios'], r['akcja'], 't=%.2f' % r['czas_trafienia'], 'kontakt', r['kontakt'], 'D', r['D'])
        for k, t in r['tarcze'].items(): print('   ', k, t['rola'], 'kontakt od środka %.1f cm' % t['kontakt_od_srodka_poduszki_cm'], 'błąd dłoni %.1f cm' % t['blad_dloni_cm'])
