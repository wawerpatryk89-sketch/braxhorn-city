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
from sprawdz_szesc import SPEC

KONCZYNY = {name: bone for _, name, bone, *_ in SPEC}
KONCZYNY["COMBO"] = "LeftHand"  # starszy pomiar pięciu tarcz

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
    'RG_lewy':  dict(akcja='LIGHT_PUNCH', klatka=27, opis='LEWY PROSTY — górna tarcza', druga='garda', N='brax', U='gora', z=(-.06, .30)),
    'RG_prawy': dict(akcja='DOUBLE_PUNCH', klatka=13, opis='PRAWY PROSTY — górna tarcza', druga='garda', N='brax', U='gora', z=(-.06, .30)),
    'RD_hak':   dict(akcja='COMBO', klatka=33, opis='HAK NA KORPUS — dolna tarcza przed brzuchem', druga='garda', N='tor', U='dol', przysiad=.07, z=(.12, .25, .38, .5)),
    # NG: kopnięcie wysokie Areny to kopnięcie frontalne wznoszące (stopa idzie 50–60° w górę i kończy NAD głową Nyxy).
    # Tarcze łapią stopę w locie, w klatce 39 na wysokości jej twarzy: para tarcz czołem do toru stopy (pochylone
    # w dół), łokcie nisko. Tarcza zatrzymuje cios — dalsza część animacji jest ucinana (klatka końca z pomiaru).
    'NG':       dict(akcja='HEAVY_KICK', klatka=39, opis='KOPNIĘCIE GÓRA — obie tarcze przed twarzą, czołem do stopy', druga='para', N='tor', U='gora'),
    'ND':       dict(akcja='LIGHT_KICK', klatka=36, opis='KOPNIĘCIE DÓŁ — tarcza przy udzie', druga='garda', N='tor', U='dol', przysiad=.16, z=(.12, -.05, -.2, -.35, -.5)),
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
    def __init__(self, D, z=None):
        k = np.pi + PSI; c, s = np.cos(k), np.sin(k)
        self.R = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]]); self.z = Z_NYXY if z is None else float(z); self.p = np.array([D, 0, self.z]); self.D = D
        self.przod = self.R @ X; self.prawo = np.cross(self.przod, UP)          # jej przód i jej prawa strona (świat)
    def do(self, p): return self.R.T @ (np.asarray(p, float) - self.p)          # świat → osie modelu
    def ze(self, p): return self.R @ np.asarray(p, float) + self.p
    def wdo(self, v): return self.R.T @ np.asarray(v, float)
    def ramka(self, p, wektor=False):                                              # (prawo, góra, przód) Nyxy
        q = np.asarray(p, float) - (0 if wektor else self.p)
        return np.array([np.dot(q, self.prawo), q[1], np.dot(q, self.przod)])


def kontakt(P, akcja, fr):
    kosc = KONCZYNY[akcja]
    def pkt(k):
        sw = P.swiat(P.lokal(akcja, k)); nazwa = 'mixamorig' + kosc
        if 'Foot' in kosc:
            return (sw[P.i(nazwa)][:3, 3] + sw[P.i(nazwa.replace('Foot', 'ToeBase'))][:3, 3]) / 2, sw
        return sw[P.i(nazwa + 'Middle1')][:3, 3], sw
    p, sw = pkt(fr); p0, _ = pkt(fr - 3)
    return kosc, p, nrm(p - p0), sw


# ZASADA BEZ PRZENIKANIA (właściciel 1.12, 23:02): „jeżeli dojdzie ręka … to nie wejdzie w ciało, tylko dojdzie do niej
# i dalej nie przejdzie”. Liczone na SIATCE Braxa (nie na punkcie kości — but ma ponad 10 cm grubości):
#   • przód tarczy jest styczny do pięści / stopy w klatce trafienia i przed nią nic Braxa nie wchodzi w poduszkę,
#   • po trafieniu tarcza razem z ręką Nyxy ustępuje o tyle, ile kończyna idzie dalej — najwyżej MAKS_UGIECIA;
#     klatka końca ciosu jest skracana, jeśli animacja Areny pchałaby kończynę głębiej,
#   • kończyna Braxa nie wchodzi w ciało Nyxy.
MAKS_UGIECIA = .12
NAD_PODUSZKA = .24        # promień, w którym punkt uderzający jest „nad poduszką” (poduszka 21 × 40 cm) — strażnik w grze
PODUSZKA = (.105, -.31, .09, .035, PRZOD_TARCZY)     # pół szerokości, y od–do, z tył–przód (osie tarczy)
_SIATKA = {}


def siatka_braxa(akcja, f):
    if (akcja, f) not in _SIATKA: _SIATKA[(akcja, f)] = B.skin(B.swiat(B.lokal(akcja, f)))[:, :3]
    return _SIATKA[(akcja, f)]


def konczyna(kosc):
    """Maska wierzchołków kończyny uderzającej (dłoń z przedramieniem / stopa z golenią)."""
    strona = 'Left' if kosc.startswith('Left') else 'Right'; d = B.dominujace()
    if 'Hand' in kosc: return np.char.startswith(d, 'mixamorig' + strona + 'Hand') | (d == 'mixamorig' + strona + 'ForeArm')
    return np.isin(d, ['mixamorig' + strona + k for k in ('Foot', 'ToeBase', 'Toe_End', 'Leg')])


def przod_konczyny(akcja, fr, kosc, P, v):
    """Jak daleko przed punktem kości (wzdłuż kierunku ciosu) sięga powierzchnia pięści / buta w klatce trafienia."""
    V = siatka_braxa(akcja, fr)[konczyna(kosc)] - P
    wzdluz = V @ v; bok = np.linalg.norm(V - np.outer(wzdluz, v), axis=1)
    return float(wzdluz[bok < .09].max())


def w_poduszce(V, M, za=0.):
    """Największa głębokość [m] wierzchołków pod przodem poduszki tarczy o macierzy M (0 = nic w poduszce).
    za > 0: liczy także to, co przeszło na wylot, do za metrów za przodem (cios Braxa — pomiar się nie nasyca)."""
    L = (V - M[:3, 3]) @ M[:3, :3]; px, y0, y1, z0, z1 = PODUSZKA
    if za: z0 = z1 - za
    wsr = (np.abs(L[:, 0]) < px) & (L[:, 1] > y0) & (L[:, 1] < y1) & (L[:, 2] > z0) & (L[:, 2] < z1)
    return float((z1 - L[wsr, 2]).max()) if wsr.any() else 0.


def odstep(V, M):
    """Szczelina [m] między przodem poduszki a najbliższym wierzchołkiem V nad poduszką (None = nic nad poduszką)."""
    L = (V - M[:3, 3]) @ M[:3, :3]; px, y0, y1, z0, z1 = PODUSZKA
    nad = (np.abs(L[:, 0]) < px) & (L[:, 1] > y0) & (L[:, 1] < y1) & (L[:, 2] >= z1) & (L[:, 2] < z1 + .5)
    return float((L[nad, 2] - z1).min()) if nad.any() else None


_BRYLA = np.stack(np.meshgrid(np.linspace(-.105, .105, 9), np.linspace(-.31, .09, 15), np.linspace(0., PRZOD_TARCZY, 7), indexing='ij'), -1).reshape(-1, 3)


def tarcza_w_tarczy(M1, M2):
    """Głębokość [m], na jaką bryły dwóch tarcz (płyta z uchwytem + poduszka) wchodzą w siebie (0 = rozłączne)."""
    def w(A, B_):
        L = (_BRYLA @ A[:3, :3].T + A[:3, 3] - B_[:3, 3]) @ B_[:3, :3]
        ins = (np.abs(L[:, 0]) < .105) & (L[:, 1] > -.31) & (L[:, 1] < .09) & (L[:, 2] > 0) & (L[:, 2] < PRZOD_TARCZY)
        if not ins.any(): return 0.
        return float(np.minimum.reduce([.105 - np.abs(L[ins, 0]), L[ins, 1] + .31, .09 - L[ins, 1], L[ins, 2], PRZOD_TARCZY - L[ins, 2]]).max())
    return max(w(M1, M2), w(M2, M1))


# WGNIECENIE PODUSZKI (właściciel 2.12, 00:56: „delikatnie, żeby coś było widać”): pod ciosem skóra ugina się, a tarcza
# o tyle samo wychodzi pięści / stopie naprzeciw — kończyna siedzi w dołku, nie wisi nad nim i w nic nie wchodzi.
# Dołek ma płaskie dno (promień r0) i łagodny brzeg (SIGMA); głębokość jest liczona z siatki Braxa tak, żeby brzeg dołka
# nie wszedł w kończynę w żadnej klatce, dopóki wgniecenie trwa. Te same liczby w BraxObozWgniecenieTarczy.cs.
WGN_SIGMA = .04; WGN_NARASTANIE = .035; WGN_POWROT = .22; WGN_CEL = {0: .025, 1: .025, 2: .030, 3: .030}


def faza_wgniecenia(t):
    if t < 0 or t > WGN_NARASTANIE + WGN_POWROT: return 0.
    if t < WGN_NARASTANIE: x = t / WGN_NARASTANIE; return x * x * (3 - 2 * x)
    return float(np.exp(-(t - WGN_NARASTANIE) / (WGN_POWROT * .35)))


def profil_wgniecenia(L, sx, sy, r0):
    r = np.hypot(L[:, 0] - sx, L[:, 1] - sy)
    return np.exp(-np.maximum(0., r - r0) ** 2 / (2 * WGN_SIGMA ** 2))


def zapas_wgniecenia(akcja, fr, koniec, M, tabela, sx, sy, r0):
    """Największa głębokość dołka [m], przy której wysunięta tarcza nie wchodzi brzegiem dołka w Braxa (klatki styku…końca)."""
    px, y0, y1, z0, z1 = PODUSZKA; s_max = 9.
    for f in range(fr, min(koniec, fr + 16) + 1):
        a = faza_wgniecenia((f - fr) / 60.)
        if a <= 1e-3 and f > fr: continue
        a = max(a, 1.) if f == fr else a                   # w klatce styku licz jak przy pełnym dołku (szczyt wypada między klatkami)
        M2 = M.copy(); M2[:3, 3] = M[:3, 3] - M[:3, 2] * tabela[min(f - fr, len(tabela) - 1)]
        L = (siatka_braxa(akcja, f) - M2[:3, 3]) @ M2[:3, :3]
        nad = (np.abs(L[:, 0]) < px) & (L[:, 1] > y0) & (L[:, 1] < y1) & (L[:, 2] > z1 - .02) & (L[:, 2] < z1 + .08)
        if not nad.any(): continue
        p = profil_wgniecenia(L[nad], sx, sy, r0); rosnie = p < .995
        if rosnie.any(): s_max = min(s_max, float((np.maximum(0., L[nad][rosnie, 2] - z1) / (a * (1 - p[rosnie]))).min()))
    return s_max


def odstep_min(V, Ms):
    o = [x for x in (odstep(V, M) for M in Ms) if x is not None]
    return min(o) if o else None


def min_szczelina(klatki, maska, Ms):
    """(najmniejsza szczelina [m] kończyna–tarcze w podanych klatkach, indeks tej klatki); (None, None) gdy nigdy nad tarczą."""
    naj = (None, None)
    for i, V in enumerate(klatki):
        o = odstep_min(V[maska], Ms)
        if o is not None and (naj[0] is None or o < naj[0]): naj = (o, i)
    return naj


def w_ciele(V, VN, zapas=0.):
    """Największa głębokość [m] wierzchołków V pod powierzchnią siatki VN (pozycje + normalne): najbliższy wierzchołek
    w promieniu 8 cm i strona jego normalnej. zapas > 0 = wymagany odstęp od skóry."""
    from scipy.spatial import cKDTree
    d, i = cKDTree(VN[:, :3]).query(V, distance_upper_bound=.08)
    ok = np.isfinite(d)
    if not ok.any(): return 0.
    gl = zapas - np.einsum('ij,ij->i', V[ok] - VN[i[ok], :3], VN[i[ok], 3:6])
    return float(max(0., gl.max()))


def siatka_nyxy(lok, ust):
    VN = N.skin(N.swiat(lok)); VN[:, :3] = VN[:, :3] @ ust.R.T + ust.p; VN[:, 3:6] = VN[:, 3:6] @ ust.R.T
    return VN


def bez_rak_nyxy():
    """Maska wierzchołków Nyxy bez dłoni i przedramion (te trzymają tarcze i dotykają ich z założenia)."""
    d = N.dominujace(); m = np.ones(len(d), bool)
    for s in ('Left', 'Right'): m &= ~(np.char.startswith(d, 'mixamorig' + s + 'Hand') | (d == 'mixamorig' + s + 'ForeArm'))
    return m


def kary_ciala(akcja, fr, maska, w1, w2, ust, do):
    """(kończyna Braxa w ciele Nyxy z zapasem 3 cm, ciało Nyxy w poduszkach jej tarcz) — metry, do oceny ułożenia."""
    VN = siatka_nyxy((w2 or w1)[1], ust)
    a = max(w_ciele(siatka_braxa(akcja, f)[maska], VN, .03) for f in range(max(0, fr - 6), min(do, fr + 10) + 1, 2))
    cialo = VN[bez_rak_nyxy(), :3]
    b = max(w_poduszce(cialo, macierz_tarczy(w[2], w[4], w[5])) for w in (w1, w2) if w is not None)
    if w2 is not None: b += tarcza_w_tarczy(macierz_tarczy(w1[2], w1[4], w1[5]), macierz_tarczy(w2[2], w2[4], w2[5]))
    return a, b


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
    for s_ in ('Left', 'Right'):                                 # uda i golenie: tarcza (oś poduszki) i przedramię obok, nie w nodze
        for a_, b_ in (('UpLeg', 'Leg'), ('Leg', 'Foot')):
            A_, B_ = N.pozycja(sw, s_ + a_), N.pozycja(sw, s_ + b_)
            wnik += max(0., .21 - odcinek_do_odcinka(srodek - U * .13, srodek + U * .13, A_, B_)) + max(0., .14 - odcinek_do_odcinka(El, Wr, A_, B_))
    wyprost = float(np.linalg.norm(Wr - S) / (np.linalg.norm(El - S) + np.linalg.norm(Wr - El)))
    blad = float(np.linalg.norm(Wr - ust.do(W)))
    koszt = (blad * 20 + wnik * 30 + abs(skret) * .25 + max(0., abs(skret) - np.radians(45)) * 2.5
             + abs(nadg) * .1 + max(0., abs(nadg) - np.radians(90)) * 2.5
             + max(0., .55 - wyprost) * 6 + max(0., wyprost - .94) * 6 + (wyprost - .74) ** 2 * 1.5)
    return koszt, proba, dict(skret_ramienia=float(np.degrees(skret)), skret_nadgarstka=float(np.degrees(nadg)),
                              w_ciele_cm=wnik * 100, blad_cm=blad * 100, wyprost=wyprost)


def kara_naturalnosci(info):
    # Prefer valid anatomy over proximity to the initial guard target.
    # Keep the original acceptance limits; do not hide invalid geometry.
    a=abs(info['skret_ramienia']); w=abs(info['skret_nadgarstka'])
    return 100 * (max(0.,a-54)/55 + max(0.,w-124)/125
                  + max(0.,info['blad_cm']-1.4)/1.5 + max(0.,info['w_ciele_cm']-3.9)/4
                  + max(0.,.51-info['wyprost']) + max(0.,info['wyprost']-.97))

def trzymaj(lok, reka, Pc, Nc, Uc, ust, zakres=180, ile=350, odchyl=(0,)):
    """Ułożenie tarczy w ręce Nyxy: obrót tarczy wokół normalnej ±zakres, pochylenie ±20°, odchylenie przodu w bok
    (odchyl, stopnie — tarcza może patrzeć lekko skosem), punkt uderzenia w obrębie poduszki (wzdłuż ±10 cm,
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
                for s in np.arange(-.10, .101, .05):
                    for tt in (-.06, 0, .06):
                        G = Pc - Nb * PRZOD_TARCZY + Ub * (SRODEK_Y + s) - lat * tt
                        W = G - Ub * CHWYT; E = W - Ub * l2
                        brak = abs(np.linalg.norm(E - S) - l1)
                        kand.append((brak * 10 + abs(a) * .1 + abs(g) * .25 + abs(b) * .4 + abs(s) * 3. + abs(tt) * 1.5, len(kand), W, E, Nb))
    kand.sort(key=lambda k: k[0])
    najl = None
    for koszt0, _, W, E, Nb in kand[:ile]:
        koszt, proba, info = ocen(lok, reka, W, E, Nb, ust)
        ocena=koszt0+koszt+kara_naturalnosci(info)
        if najl is None or ocena < najl[0]: najl = (ocena, proba, W, E, Nb, info)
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


def uloz(c, baza, reka, Ps, tor, U0, ust, ile=260):
    """Tarcza „cel” pod punkt Ps (i druga: w gardzie później albo w parze obok). Zwraca (koszt, cel, druga | None)."""
    Nrm0 = ust.przod if c['N'] == 'brax' else -tor
    Uc = nrm(U0 + .15 * ust.przod) if c['N'] == 'brax' else nrm(U0 - Nrm0 * np.dot(U0, Nrm0))
    w1 = trzymaj(baza, reka, Ps, Nrm0, Uc, ust, ile=ile, odchyl=(-15, 0, 15))
    if c['druga'] == 'garda': return w1[0], w1, None
    druga = 'Left' if reka == 'Right' else 'Right'           # para: druga tarcza równolegle, tuż obok pierwszej, po swojej stronie
    M0 = macierz_tarczy(w1[2], w1[4], w1[5]); bok = ust.prawo * (1. if druga == 'Right' else -1.)
    lat = M0[:3, 0] if np.dot(M0[:3, 0], bok) > 0 else -M0[:3, 0]
    for odsun in (.23, .26, .29, .32, .36):                      # tarcze pary obok siebie — stykają się, nie wchodzą w siebie
        Pc = M0[:3, 3] + M0[:3, 2] * PRZOD_TARCZY - M0[:3, 1] * SRODEK_Y + lat * odsun
        w2 = trzymaj(w1[1], druga, Pc, M0[:3, 2], M0[:3, 1], ust, ile=ile, odchyl=(-20, 0, 20))
        if tarcza_w_tarczy(M0, macierz_tarczy(w2[2], w2[4], w2[5])) < .001: break
    return w1[0] + w2[0], w1, w2


def scena(nazwa, c):
    akcja, fr = c['akcja'], c['klatka']
    kosc, P, v, swB = kontakt(B, akcja, fr)
    vh = nrm(np.array([v[0], 0, v[2]]))                      # kierunek uderzenia w poziomie
    przod_k = przod_konczyny(akcja, fr, kosc, P, v)
    Ps = P + v * przod_k                                     # przód pięści / buta — z siatki Braxa, nie „3 cm na oko”
    U0 = UP if c['U'] == 'gora' else -UP
    # Kierunek, z którego kończyna naprawdę dochodzi (3D, nie tylko w poziomie): tarcza „tor” staje czołem do niego,
    # z pochyleniem najwyżej 50° — kopnięcie wysokie Areny wznosi się (64°), poziomą tarczę przecinałoby od spodu.
    el = float(np.clip(np.arcsin(v[1]), -np.radians(50), np.radians(50))); tor = vh * np.cos(el) + UP * np.sin(el)
    dojscie = [siatka_braxa(akcja, f) for f in range(max(0, fr - 10), fr + 1)]
    cofniecie = 0.; maska = konczyna(kosc)
    # Dwa przebiegi: po pierwszym znane jest dosunięcie tarczy do siatki Braxa, drugi dobiera odległość Nyxy i rękę
    # już pod właściwy punkt (inaczej cofnięta tarcza wchodziłaby w Nyxę).
    def baza_nyxy():
        b = N.lokal(*BAZA_NYXY)
        if c.get('przysiad'): N.przysiad(b, c['przysiad'], np.array([1., 0, 0]))
        return b
    zety = c.get('z', (Z_NYXY,)); rece = (c['reka_tarcz'],) if c.get('reka_tarcz') else ('Left', 'Right')
    for przebieg in range(2):
        najl = None
        # Odległość Nyxy, jej krok w bok i ręka pod cios: wybór po naturalności ręki z tarczą „cel” (przy parze tarcz —
        # obu rąk) z karą za kończynę Braxa w jej ciele i jej ciało w tarczach. Siatka zgrubna, potem pełne ułożenie.
        for z in zety:
            for D in np.arange(Ps[0] + .30, Ps[0] + .78, .06):
                ust = Ust(float(D), z)
                for reka in rece:
                    suma, w1, w2 = uloz(c, baza_nyxy(), reka, Ps, tor, U0, ust, ile=70)
                    suma += 120 * sum(kary_ciala(akcja, fr, maska, w1, w2, ust, KONIEC[nazwa]))
                    if najl is None or suma < najl[0]: najl = (suma, reka, ust)
        _, cel, ust = najl; zety = (ust.z,); rece = (cel,)
        _, w1, w2 = uloz(c, baza_nyxy(), cel, Ps, tor, U0, ust)
        # Dosunięcie do siatki: w klatkach dojścia (do trafienia włącznie) nic z Braxa nie może być w poduszce żadnej tarczy.
        for _ in range(8):
            Ms = [macierz_tarczy(w[2], w[4], w[5]) for w in (w1, w2) if w is not None]
            gl = max(w_poduszce(V, M) for V in dojscie for M in Ms)
            if gl >= .003: krok = -(gl + .004)
            else:                                            # nic nie przenika — tarcza ma DOTYKAĆ pięści / stopy, gdy ta dochodzi
                szcz = min_szczelina(dojscie, maska, Ms if c['druga'] == 'para' else Ms[:1])[0]
                if szcz is None or szcz < .008: break
                krok = szcz - .004
            cofniecie -= krok; Ps = Ps + w1[5] * krok
            _, w1, w2 = uloz(c, baza_nyxy(), cel, Ps, tor, U0, ust)
        for _ in range(8):                                   # na koniec tylko w tył: szczelina jest dopuszczalna, przenikanie nie
            Ms = [macierz_tarczy(w[2], w[4], w[5]) for w in (w1, w2) if w is not None]
            gl = max(w_poduszce(V, M) for V in dojscie for M in Ms)
            if gl < .003: break
            cofniecie += gl + .004; Ps = Ps - w1[5] * (gl + .004)
            _, w1, w2 = uloz(c, baza_nyxy(), cel, Ps, tor, U0, ust)
    # Klatka trafienia = klatka dojścia, w której kończyna jest najbliżej tarczy (dotyka jej). Przy ciosie, który
    # sunie po tarczy (kopnięcie wznoszące), to wcześniej niż klatka „hit” Areny.
    Ms = [macierz_tarczy(w[2], w[4], w[5]) for w in (w1, w2) if w is not None]
    _, ktora = min_szczelina(dojscie, maska, Ms if c['druga'] == 'para' else Ms[:1])
    if ktora is not None:
        fr = max(0, fr - 10) + ktora; dojscie = dojscie[:ktora + 1]
        kosc, P, v, swB = kontakt(B, akcja, fr)
    koszt, lokN, Wn, En, U, Nn, info = w1
    druga = 'Left' if cel == 'Right' else 'Right'
    raport = {'cios': nazwa, 'opis': c['opis'], 'akcja': akcja, 'klatka': fr, 'czas_trafienia': round(float(B.akcja(akcja)[1][fr]), 3),
              'kosc': kosc, 'kontakt': [round(float(x), 3) for x in P], 'kontakt_pelny': Ps.tolist(),
              'kierunek': [round(float(x), 3) for x in vh], 'D': round(ust.D, 3), 'z': round(ust.z, 3), 'tarcze': {}}
    raport['tarcze'][cel] = wpis('cel', Wn, En, U, Nn, info, Ps)
    tarcze = [macierz_tarczy(Wn, U, Nn)]
    if w2 is None:                                           # druga ręka w gardzie
        Pc, Nc, Uc = cel_gardy(lokN, druga, ust)
        # Tarcza w gardzie też nie może stać na drodze ciosu ani wchodzić w Nyxę: szukane jest najbliższe gardzie
        # ułożenie (w bok na swoją stronę, niżej, bliżej twarzy), w którym nie dotyka jej ani siatka Braxa w całym
        # ciosie, ani ciało Nyxy.
        caly_cios = [siatka_braxa(akcja, f) for f in range(max(0, fr - 10), KONIEC[nazwa] + 1)]
        bok = ust.prawo * (1. if druga == 'Right' else -1.); maska_n = bez_rak_nyxy(); naj2 = None
        for dy in (0., -.08, -.16, -.24, -.32, .08, -.40, .16):
            for dx in (0., .06, .12, .18, .24, .32):
                for dp in (0., -.06, -.12, -.18):
                    w2 = trzymaj(lokN, druga, Pc + bok * dx + UP * dy + ust.przod * dp, Nc, Uc, ust, ile=140, odchyl=(-40, -20, 0, 20, 40))
                    M2 = macierz_tarczy(w2[2], w2[4], w2[5])
                    zle = max(w_poduszce(V, M2) for V in caly_cios) + w_poduszce(siatka_nyxy(w2[1], ust)[maska_n, :3], M2) + tarcza_w_tarczy(tarcze[0], M2)
                    # czyste ułożenia: wygrywa najbardziej naturalna ręka najbliżej gardy; gdy czystego nie ma — najmniej przenikające
                    ocena = (0. if zle < .002 else 100. + zle * 1000) + w2[0] * .25 + kara_naturalnosci(w2[6]) + dx + abs(dy) + abs(dp)
                    if naj2 is None or ocena < naj2[0]: naj2 = (ocena, w2, zle, (dx, dy, dp))
            if naj2[2] < .002 and kara_naturalnosci(naj2[1][6]) == 0: break # only stop on collision-free, anatomically valid guard
        _, w2, _, przes = naj2
        raport['garda_przesunieta_cm'] = [round(x * 100) for x in przes]
    koszt2, lokN, Wn, En, U, Nn, info = w2
    raport['tarcze'][druga] = wpis(c['druga'], Wn, En, U, Nn, info)
    tarcze.append(macierz_tarczy(Wn, U, Nn))
    raport['ust'] = ust
    # --- kontrola bez przenikania na siatkach (Brax ↔ tarcze, Brax ↔ ciało Nyxy) ---
    VN = siatka_nyxy(lokN, ust)
    koniec = fr; ugiecie = 0.; bez_skrocenia = 0.; w_nyxie = 0.; tabela = [0.]
    celowe = tarcze if c['druga'] == 'para' else tarcze[:1]          # te tarcze ustępują pod ciosem; tarcza w gardzie stoi
    # Ile tarcze mogą ustąpić, zanim wejdą w Nyxę (twarz, bark, udo): tyle wolno pięści / stopie iść dalej po trafieniu.
    cialo_n = VN[bez_rak_nyxy(), :3]; wolne = 0.
    def cofnieta(M, u):
        M2 = M.copy(); M2[:3, 3] = M[:3, 3] - M[:3, 2] * u; return M2
    while wolne + .01 <= MAKS_UGIECIA and max(w_poduszce(cialo_n, cofnieta(M, wolne + .013)) for M in celowe) < .003: wolne += .01
    for f in range(fr + 1, KONIEC[nazwa] + 1):
        Vf = siatka_braxa(akcja, f)
        g = max(w_poduszce(Vf, M, .45) for M in celowe)
        bez_skrocenia = max(bez_skrocenia, g)
        if g > wolne or (len(tarcze) > len(celowe) and max(w_poduszce(Vf, M, .45) for M in tarcze[len(celowe):]) > .003): break
        koniec = f; ugiecie = max(ugiecie, g); tabela.append(round(g + (.003 if g > 0 else 0.), 4))
    raport['wolne_za_tarcza_cm'] = round(wolne * 100)
    # Kończyna, która sunie po tarczy, dotyka jej naprawdę dopiero klatkę–dwie później (tarcza już ustępuje): klatką
    # trafienia jest pierwsza klatka styku, a tabela ugięcia zaczyna się od niej.
    szcz0 = odstep_min(dojscie[-1][maska], celowe)
    if (szcz0 is None or szcz0 > .015) and any(u > 0 for u in tabela):
        i = next(k for k, u in enumerate(tabela) if u > 0)
        fr += i; tabela = tabela[i:]
        kosc, P, v, swB = kontakt(B, akcja, fr)
        raport['klatka'] = fr; raport['czas_trafienia'] = round(float(B.akcja(akcja)[1][fr]), 3)
    # wgniecenie poduszki: tarcza, której kończyna dotyka; środek = środek plamy styku; najmniejsze dno, które daje cel
    Vk = siatka_braxa(akcja, fr)[maska]; ktora_t = 0; plama = None
    for i_, M in enumerate(celowe):
        Lk = (Vk - cofnieta(M, tabela[0])[:3, 3]) @ M[:3, :3]; px_, y0_, y1_, z0_, z1_ = PODUSZKA
        blisko = (np.abs(Lk[:, 0]) < px_) & (Lk[:, 1] > y0_) & (Lk[:, 1] < y1_) & (Lk[:, 2] > z1_ - .01) & (Lk[:, 2] < z1_ + .012)
        if blisko.any() and (plama is None or blisko.sum() > len(plama)): plama = Lk[blisko]; ktora_t = i_
    wgn = {'reka': None, 'srodek': [0., 0.], 'r0': 0., 'glebokosc': 0.}
    if plama is not None:
        sx_, sy_ = float(np.clip(plama[:, 0].mean(), -.085, .085)), float(np.clip(plama[:, 1].mean(), -.29, .07)); cel_gl = WGN_CEL[TYP[nazwa]]
        naj_w = None
        for r0_ in (.04, .055, .07, .085, .10):
            zap = zapas_wgniecenia(akcja, fr, koniec, celowe[ktora_t], tabela, sx_, sy_, r0_)
            if naj_w is None or zap > naj_w[0]: naj_w = (zap, r0_)
            if zap * .9 >= cel_gl: break
        gl_ = min(cel_gl, naj_w[0] * .9)
        reka_w = [k for k, t_ in raport['tarcze'].items() if t_['rola'] != 'garda'][ktora_t] if c['druga'] == 'para' else cel
        if gl_ >= .004: wgn = {'reka': reka_w, 'srodek': [round(sx_, 4), round(sy_, 4)], 'r0': naj_w[1], 'glebokosc': round(gl_, 4)}
    raport['wgniecenie'] = wgn
    raport['szczelina_w_klatce_trafienia_cm'] = round((odstep_min(siatka_braxa(akcja, fr)[maska], [cofnieta(M, tabela[0]) for M in celowe]) or 0.) * 100, 1)
    # podgląd i kontrola: Nyxa w klatce trafienia — ręce z tarczami cofnięte o ugięcie z tej klatki (tak jak w grze)
    if tabela[0] > 0:
        lokN = list(lokN)
        for reka_, t_ in raport['tarcze'].items():
            if t_['rola'] == 'garda': continue
            W_, E_, N_ = (np.array(t_[k]) for k in ('nadgarstek', 'lokiec', 'N'))
            N.ik_zawias(lokN, reka_, ust.do(W_ - N_ * tabela[0]), ust.do(E_ - N_ * tabela[0]))
            N.ustaw_dlon(lokN, reka_, -ust.wdo(N_), DLON[reka_], udzial=0.)
        tarcze = [cofnieta(M, tabela[0]) if M is not tarcze[-1] or c['druga'] == 'para' else M for M in tarcze]
    raport['ugiecie'] = tabela; raport['czas_konca'] = float(B.akcja(akcja)[1][koniec])
    for f in range(max(0, fr - 10), koniec + 1):
        w_nyxie = max(w_nyxie, w_ciele(siatka_braxa(akcja, f)[maska], VN))
    raport['klatka_konca'] = koniec; raport['kierunek_ciosu'] = v.tolist(); raport['przod_konczyny'] = przod_k
    raport['bez_przenikania'] = {
        'przod_konczyny_cm': round(przod_k * 100, 1), 'cofniecie_tarczy_cm': round(cofniecie * 100, 1),
        'w_poduszce_przed_trafieniem_cm': round(max(w_poduszce(V, M) for V in dojscie for M in tarcze) * 100, 2),
        'szczelina_przy_trafieniu_cm': None if odstep_min(dojscie[-1][maska], tarcze if c['druga'] == 'para' else tarcze[:1]) is None
                                       else round(odstep_min(dojscie[-1][maska], tarcze if c['druga'] == 'para' else tarcze[:1]) * 100, 1),
        'ugiecie_tarczy_po_trafieniu_cm': round(ugiecie * 100, 1), 'bez_skrocenia_cm': round(bez_skrocenia * 100, 1),
        'konczyna_w_ciele_nyxy_cm': round(w_nyxie * 100, 1),
        'cialo_nyxy_w_tarczy_cm': round(max(w_poduszce(VN[bez_rak_nyxy(), :3], M) for M in tarcze) * 100, 1),
        'tarcza_w_tarczy_cm': round(tarcza_w_tarczy(tarcze[0], tarcze[1]) * 100, 1)}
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
         '    public sealed class Cios { public string id, napis, akcja, kosc; public int typ, klatka, klatkaKonca; public float d, z, przysiad, czasKonca; public float[] ugiecie; public bool wgnLewa; public Vector4 wgn; public Vector3 kontakt; public Reka lewa, prawa; }',
         '    public const float PrzodTarczy = %.3ff, SrodekPoduszki = %.3ff, Chwyt = %.3ff, ZNyxy = %.3ff, DGardy = %.3ff;' % (PRZOD_TARCZY, SRODEK_Y, CHWYT, Z_NYXY, ustg.D),
         '    // BLOKADA CIAŁA (zasada globalna 1.12): przód tarczy jest styczny do pięści / stopy w klatce trafienia; potem',
         '    // tarcza z ręką ustępuje o ugiecie[klatka − klatka trafienia] (metry Areny, z siatki Braxa), najwyżej MaksUgiecia;',
         '    // głębiej cios się kończy: po klatkaKonca poza Braxa nie idzie dalej (czasKonca = sekunda klipu).',
         '    public const float MaksUgiecia = %.3ff;' % MAKS_UGIECIA,
         '    // Wgniecenie poduszki pod ciosem: wgn = (x, y środka w układzie uchwytu tarczy, promień płaskiego dna, głębokość) w metrach',
         '    // Areny; wgnLewa = tarcza w lewej ręce Nyxy. Głębokość policzona z siatki Braxa — brzeg dołka nie wchodzi w kończynę.',
         '    public const float WgnSigma = %.3ff, WgnNarastanie = %.3ff, WgnPowrot = %.3ff;' % (WGN_SIGMA, WGN_NARASTANIE, WGN_POWROT),
         '    public static readonly Vector3 PrzodNyxy = %s;' % v3(ramka_braxa(ustg.przod)),
         '    public static readonly Reka GardaLewa = %s;' % reka_cs(g['Left'], ustg),
         '    public static readonly Reka GardaPrawa = %s;' % reka_cs(g['Right'], ustg),
         '    public static readonly Cios[] Ciosy =', '    {']
    for r in wyniki:
        k = r['cios']; ust = r['ust']
        w.append('        new Cios { id = "%s", napis = "%s", typ = %d, akcja = "%s", kosc = "%s", klatka = %d, klatkaKonca = %d, d = %.3ff, z = %.3ff, przysiad = %.3ff, kontakt = %s,'
                 % (k, NAPIS[k], TYP[k], r['akcja'], r['kosc'], r['klatka'], r['klatka_konca'], r['D'], r['z'], CIOSY[k].get('przysiad', 0.),
                    v3(ramka_braxa(r['kontakt_pelny']))))
        w.append('            czasKonca = %.4ff, ugiecie = new float[] { %s },' % (r['czas_konca'], ', '.join('%.4ff' % u for u in r['ugiecie'])))
        g_ = r['wgniecenie']
        w.append('            wgnLewa = %s, wgn = new Vector4(%.4ff, %.4ff, %.4ff, %.4ff),' % ('true' if g_['reka'] == 'Left' else 'false', g_['srodek'][0], g_['srodek'][1], g_['r0'], g_['glebokosc']))
        w.append('            lewa = %s,' % reka_cs(r['tarcze']['Left'], ust))
        w.append('            prawa = %s },' % reka_cs(r['tarcze']['Right'], ust))
    w += ['    };', '}', '']
    open(sciezka, 'w', encoding='utf-8').write('\n'.join(w))


if __name__ == '__main__':
    tylko = os.environ.get('TARCZE_TYLKO')          # np. TARCZE_TYLKO=ND,NG — sama diagnostyka, bez zapisu danych
    from multiprocessing import Pool
    with Pool(2) as pula:
        wyniki = pula.starmap(scena, [(k, c) for k, c in CIOSY.items() if not tylko or k in tylko.split(',')])
    if tylko:
        for r in wyniki:
            print(r['cios'], 'D', r['D'], 'z', r['z'], 'koniec', r['klatka_konca'], r['bez_przenikania'])
            for k, t_ in r['tarcze'].items(): print('   ', k, t_['rola'], {a: round(b, 1) for a, b in t_['naturalnosc'].items()})
        sys.exit(0)
    g, ustg = garda()
    zapisz_cs(wyniki, g, ustg, CS)
    for r in wyniki: del r['ust']
    zaokr = lambda o: [zaokr(x) for x in o] if isinstance(o, list) else {k: zaokr(v) for k, v in o.items()} if isinstance(o, dict) else round(o, 4) if isinstance(o, float) else o
    json.dump(zaokr({'ciosy': wyniki, 'garda': g, 'D_gardy': ustg.D, 'Z_nyxy': Z_NYXY, 'psi_stopnie': float(np.degrees(PSI)), 'koniec': {r['cios']: r['klatka_konca'] for r in wyniki}, 'maks_ugiecia': MAKS_UGIECIA, 'typ': TYP}),
              open(os.path.join(TU, 'tarcze_liczby.json'), 'w'), ensure_ascii=False, indent=1)
    print('zapisano', CS)
    for r in wyniki + [{'cios': 'GARDA', 'akcja': '-', 'czas_trafienia': 0, 'kontakt': [], 'D': ustg.D, 'tarcze': g}]:
        print(r['cios'], r['akcja'], 't=%.2f' % r['czas_trafienia'], 'kontakt', r['kontakt'], 'D', r['D'], 'koniec', r.get('klatka_konca'), r.get('bez_przenikania'))
        for k, t in r['tarcze'].items():
            print('   ', k, t['rola'], 'od środka %s cm' % t.get('kontakt_od_srodka_poduszki_cm', '-'), {a: round(b, 1) if abs(b) > 2 else round(b, 2) for a, b in t['naturalnosc'].items()})
