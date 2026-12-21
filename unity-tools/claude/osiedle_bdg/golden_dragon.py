"""MIASTO R1 — GOLDEN DRAGON, szkółka kickboxingu przy M. Skłodowskiej-Curie 18: wnętrze.

Właściciel 30.11, 17:36: „Golden Dragon musi zrobić w środku salkę bokserską, zajebistą. Ring, sprzęt mamy wszędzie…
Tam musi być wejście do tego, tam musi być salka bokserska z ringiem.” 18:23–18:26: „Szatnia jest, wszystko jest? Tu masz
mural, daj tam zamiast napisu”, „ten ring to pod sufit jest”, „te tandetne ławki po co? jak ja mam sprzęt oryginalny”.
18:51–18:53: „to miał być mural w dobrym, widocznym miejscu, a nie przy drzwiach”, „mural nie wisi, mural jest na ścianie, w ścianie.
Mural to jest mural, nie plakat” — mural malowany w tylnej ścianie sali (na wprost obu wejść, tło ringu), w płaszczyźnie tynku, bez
ramy, od narożnika do stropu; ściana tylna czarna. 21:00: „te napisy, DYSCYPLINA… nie widać” — napis przeniesiony nad portal, od sali.
Zdjęć wnętrza nie ma — układ jest projektem (do akceptacji na renderach), w obrysach z OSM:
- aneks od ulicy (5,3 × 5,4 m): sala worków widoczna przez okno z chodnika,
- nr 18–16 z oficyną: sala 9,7 × 19,85 m wysoka na 6,2 m (ring ma 2,9 m — pod stropem jednej kondygnacji wyglądał jak
  wciśnięty pod sufit),
- parter sąsiedniej oficyny (OSM w217962142) za tylną ścianą sali: korytarz, szatnia męska i damska, prysznice z WC; drzwi do
  szatni w zachodnim narożniku tylnej ściany (środek ściany zajmuje mural).
Wejście jak na zdjęciach o147/o148: furtka „16” → przejście pod daszkiem → drzwi w ścianie nr 16 (otwarte do środka).

Ring i sprzęt to WYŁĄCZNIE modele właściciela z paczek globalnych (silownia_ring_01, silownia_boks_01/02,
silownia_sprzet_01, sklep_walka_01, sklep_sprzet_01) — stawia je gra z listy „modele” w osiedle_punkty.json. Z kodu jest tylko
to, co stałe w budynku: posadzki, ściany, sufit z belkami i oprawami, stelaże na worki, lada, regał, mata, drabinki, szafki
i ławki szatni, kabiny, umywalki. Mural na ścianie to plik właściciela (paczka szyfrowana bydgoszcz_golden_dragon).
Układ: s — wzdłuż frontu na zachód, w — w głąb (jak sklodowskiej_16_24), y — wysokość; posadzka +0,12 (poziom kostki).
"""
import math
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import UP, nrm  # noqa: E402

F = .12                                   # posadzka
SALA = (18.2, 27.9, .35, 20.2)            # s0, s1, w0, w1
H_SALI = 6.2                              # sala na dwie kondygnacje (ring 2,9 m + rama świateł + zapas)
ANEKS_WN = (18.15, 23.5, -5.45, -.03)     # wnętrze aneksu
H_ANEKSU_WN = 3.75
PORTAL = (18.9, 22.9, 2.9)                # przejście aneks ↔ sala: s0, s1, wysokość
RING = (23.05, 10.6)                      # środek ringu (s, w); 7.12: ring z kodu, podest 6,0 × 6,0 m, 0,9 m
RAMA_SWIATEL = 4.8                        # rama świateł nad ringiem (1,8 m nad narożnikami ringu; od wejścia nie zasłania muralu)
BELKA_WORKOW = 2.77                       # spód belki, z której wiszą worki (worek z łańcuchami ma 1,75 m; dół 0,9 m nad posadzką)
MURAL = (18.2, 26.2)                      # mural właściciela w tylnej ścianie: s od narożnika wschodniego, góra = strop
MURAL_PIKS = (1672, 941, 28, 916)         # plik właściciela: szer., wys., kadr w pionie (wiersze 0–27 to oprawy w stropie, od 916 podłoga)
DRZWI_SZATNI = (26.55, 27.55)             # w tylnej ścianie sali, w narożniku zachodnim (obok muralu)
H_SZATNI = 2.8
KORYTARZ = (23.0, 24.8, 21.5, 28.0); KORYTARZ_B = (24.8, 28.1, 21.5, 23.0)    # korytarz w kształcie L: od drzwi z sali na wschód
SZATNIA_M = (17.7, 22.85, 21.5, 28.0); SZATNIA_D = (24.95, 28.1, 23.15, 28.0)
LAZIENKA = (19.5, 27.5, 28.15, 32.6)
PASY = ((F, 1.25, "gd_sciana_czarna"), (1.25, 1.33, "gd_zloto"))
TABLICZKI = ("SZATNIE", "SZATNIA MĘSKA", "SZATNIA DAMSKA", "PRYSZNICE  ·  WC", "WC")     # wiersze atlasu gd_tabliczki.png (od góry)


def _R():
    import sklodowskiej_16_24 as R
    return R


def strefa(w):
    """Sala dzielona na trzy strefy w głąb (osobne siatki): każda bierze cztery najbliższe światła (światła punktowe w grze
    liczone są w wierzchołkach — BraxClaudeBezSwiecenia), dlatego ściany, posadzka i sufit mają wierzchołki co ~1,6 m."""
    return "_a" if w < 6.8 else "_b" if w < 14.6 else "_c"


def sciana_wn(S, g, pasy, A, B_, srodek, otwory=()):
    """Ściana wnętrza od A do B (s, w), licem do punktu `srodek`; pasy (y0, y1, materiał); otwory (u0, u1, y0, y1) liczone
    wzdłuż ściany od A (metry). Dzielona na odcinki do 1,6 m (wierzchołki pod światło)."""
    R = _R(); a = R.P3(A[0], 0., A[1]); b = R.P3(B_[0], 0., B_[1]); L = float(np.linalg.norm(b - a)); t = (b - a) / L
    c = R.P3(srodek[0], 0., srodek[1]) - (a + b) / 2
    wA, wB = A[1], B_[1]
    if np.dot(np.cross(UP, t), c) < 0:
        a, b, t = b, a, -t; otwory = [(L - u1, L - u0, v0, v1) for (u0, u1, v0, v1) in otwory]; wA, wB = wB, wA
    n_ = max(1, int(math.ceil(L / 1.6)))
    for k in range(n_):
        ua, ub = L * k / n_, L * (k + 1) / n_
        gk = g + (strefa(wA + (wB - wA) * (ua + ub) / 2 / L) if g == "gd_sala" else "")
        for (y0, y1, mat) in pasy:
            dz = [(max(u0, ua) - ua, min(u1, ub) - ua, max(v0, y0) - y0, min(v1, y1) - y0) for (u0, u1, v0, v1) in otwory
                  if v1 > y0 + 1e-6 and v0 < y1 - 1e-6 and u1 > ua + 1e-6 and u0 < ub - 1e-6]
            if any(u0 <= 1e-6 and u1 >= ub - ua - 1e-6 and v0 <= 1e-6 and v1 >= y1 - y0 - 1e-6 for (u0, u1, v0, v1) in dz): continue   # cały odcinek w otworze
            S.sciana(gk, mat, a + t * ua + UP * y0, t, ub - ua, y1 - y0, dz, uv0=(ua, y0))


def oscieze(S, g, mat, s0, s1, y0, y1, wa, wb, prog=None):
    """Ościeże otworu w ścianie biegnącej wzdłuż s (grubość wa…wb): dwa boki i nadproże (prog = materiał progu na posadzce)."""
    P3 = _R().P3; t3 = _R().t3
    S.quad(g, mat, P3(s0, y0, wa), P3(s0, y0, wb), P3(s0, y1, wb), P3(s0, y1, wa), kier=t3)
    S.quad(g, mat, P3(s1, y0, wa), P3(s1, y0, wb), P3(s1, y1, wb), P3(s1, y1, wa), kier=-t3)
    S.quad(g, mat, P3(s0, y1, wa), P3(s1, y1, wa), P3(s1, y1, wb), P3(s0, y1, wb), kier=-UP)
    if prog: S.quad(g, prog, P3(s0, y0, wa), P3(s1, y0, wa), P3(s1, y0, wb), P3(s0, y0, wb), kier=UP)


def oscieze_w(S, g, mat, w0, w1, y0, y1, sa, sb, prog=None):
    """Ościeże otworu w ścianie biegnącej wzdłuż w (grubość sa…sb)."""
    P3 = _R().P3; m3 = _R().m3
    S.quad(g, mat, P3(sa, y0, w0), P3(sb, y0, w0), P3(sb, y1, w0), P3(sa, y1, w0), kier=m3)
    S.quad(g, mat, P3(sa, y0, w1), P3(sb, y0, w1), P3(sb, y1, w1), P3(sa, y1, w1), kier=-m3)
    S.quad(g, mat, P3(sa, y1, w0), P3(sb, y1, w0), P3(sb, y1, w1), P3(sa, y1, w1), kier=-UP)
    if prog: S.quad(g, prog, P3(sa, y0, w0), P3(sb, y0, w0), P3(sb, y0, w1), P3(sa, y0, w1), kier=UP)


def plyta(S, g, mat, s0, s1, w0, w1, y, gora=True, siatka=False):
    """Pozioma płyta (posadzka, sufit); siatka=True — pola do 1,7 m (wierzchołki pod światło), w sali wg stref."""
    P3 = _R().P3; ns = max(1, int(math.ceil((s1 - s0) / 1.7))) if siatka else 1; nw = max(1, int(math.ceil((w1 - w0) / 1.7))) if siatka else 1
    o = P3(s0, y, w0)
    for i in range(ns):
        for j in range(nw):
            sa, sb = s0 + (s1 - s0) * i / ns, s0 + (s1 - s0) * (i + 1) / ns; wa, wb = w0 + (w1 - w0) * j / nw, w0 + (w1 - w0) * (j + 1) / nw
            gk = g + (strefa((wa + wb) / 2) if g == "gd_sala" and siatka else "")
            S.quad(gk, mat, P3(sa, y, wa), P3(sb, y, wa), P3(sb, y, wb), P3(sa, y, wb), kier=UP if gora else -UP, uv_o=o, t=_R().t3)


def tablica(S, g, mat, sw, n, szer, y0, h, odsun=.025, uv=(0., 0., 1., 1.)):
    """Obraz na ścianie (naklejka na UV1): środek dołu w (s, w), normalna n (do patrzącego), czytelny od strony n;
    uv = wycinek atlasu (u0, v0, u1, v1). 10.12: odsunięcie 2,5 cm (było 1,5 — z daleka migotało, zasada ≥ 2 cm)."""
    c = _R().P3(sw[0], y0, sw[1]) + n * odsun; r = np.array([-n[2], 0., n[0]])
    q = [c - r * szer / 2, c + r * szer / 2, c + r * szer / 2 + UP * h, c - r * szer / 2 + UP * h]
    u = [(uv[0], uv[1]), (uv[2], uv[1]), (uv[2], uv[3]), (uv[0], uv[3])]
    idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), n) > 0 else [0, 2, 1, 0, 3, 2]
    S.tri_list(g, mat, q, nrm(n), r, u, u, idx)


def mural_w_scianie(S, g, mat, sa, sb, w, n, y0, y1, piks=None):
    """Mural malowany w ścianie biegnącej wzdłuż s (płaszczyzna w): pola siatki do 1,6 m (światło w wierzchołkach) w tej samej
    płaszczyźnie co tynk — ściana ma w tym miejscu otwór, więc nic nie odstaje i nie ma ramy. UV1 = kadr pliku (piks)."""
    R = _R(); W_, H_, k0, k1 = piks or MURAL_PIKS
    v_d, v_g = 1. - k1 / H_, 1. - k0 / H_
    r = np.array([-n[2], 0., n[0]]); szer = sb - sa; c = R.P3((sa + sb) / 2, 0., w)
    nu, nv = max(1, int(math.ceil(szer / 1.6))), max(1, int(math.ceil((y1 - y0) / 1.6)))
    P = lambda f, y: c + r * (f - .5) * szer + UP * y
    V = lambda y: v_d + (y - y0) / (y1 - y0) * (v_g - v_d)
    for i in range(nu):
        for j in range(nv):
            fa, fb = i / nu, (i + 1) / nu; ya, yb = y0 + (y1 - y0) * j / nv, y0 + (y1 - y0) * (j + 1) / nv
            S.quad(g, mat, P(fa, ya), P(fb, ya), P(fb, yb), P(fa, yb), uv_o=c - r * szer / 2, uv1=[(fa, V(ya)), (fb, V(ya)), (fb, V(yb)), (fa, V(yb))],
                   t=r, kier=n)


def tabliczka(S, g, k, sw, n, szer=.9, y=2.22, h=.2):
    """Tabliczka nad drzwiami: wiersz k atlasu gd_tabliczki.png (TABLICZKI)."""
    nw = len(TABLICZKI); tablica(S, g, "gd_tabliczki", sw, n, szer, y, h, uv=(0., 1. - (k + 1) / nw, 1., 1. - k / nw))


def skrzynka(S, g, mat, s0, s1, w0, w1, y0, y1, bez=()):
    R = _R()
    S.box(g, mat, R.P3(s0, y0, w0), R.t3, UP, R.m3, s1 - s0, y1 - y0, w1 - w0, bez=bez)


def oprawa(S, g, s, w, y, wzdluz_s=True, dl=1.5):
    """Oprawa liniowa pod sufitem: czarna obudowa i świecący klosz od spodu."""
    a, b_ = (dl, .16) if wzdluz_s else (.16, dl)
    skrzynka(S, g, "r14_kute", s - a / 2, s + a / 2, w - b_ / 2, w + b_ / 2, y - .07, y, bez=("-y",))
    plyta(S, g, "gd_oprawa", s - a / 2 + .02, s + a / 2 - .02, w - b_ / 2 + .02, w + b_ / 2 - .02, y - .071, gora=False)


def poducha(S, g, mat, o, ex, ey, ez, sx, sy, sz, r, wypuklosc=0., kroki=(22.5, 45.), pole=.5):
    """Bryła o zaokrąglonych krawędziach (poducha, deska, noga): narożnik o, osie ex/ey/ez, wymiary; r — promień krawędzi
    (gąbka pod obiciem / zaoblone drewno); wypuklosc — lico górne wypchnięte (miękkie siedzisko). Normalne gładkie, UV w metrach
    wzdłuż dłuższego boku każdej ściany (słoje drewna wzdłuż deski)."""
    E = [nrm(np.asarray(e, float)) for e in (ex, ey, ez)]; h = np.array([sx, sy, sz]) / 2.; r = min(r, *(h * .999))
    c = np.asarray(o, float) + sum(E[k] * h[k] for k in range(3)); wn = h - r

    def os_(k):                                                   # współrzędne wzdłuż osi: zaokrąglenie równym kątem (kroki), środek co ≤ pole
        kat = [0.] + [r * math.tan(math.radians(f)) for f in kroki]
        n_ = max(1, int(math.ceil(2 * wn[k] / pole)))
        sr = [-wn[k] + 2 * wn[k] * i / n_ for i in range(n_ + 1)]
        return sorted(set([round(-wn[k] - x, 6) for x in kat[1:]] + [round(x, 6) for x in sr] + [round(wn[k] + x, 6) for x in kat[1:]]))
    for k in range(3):
        for zn in (-1., 1.):
            a_, b_ = [j for j in range(3) if j != k]
            if h[b_] > h[a_]: a_, b_ = b_, a_                            # u wzdłuż dłuższego boku lica
            ua, vb = os_(a_), os_(b_); pts, ns, uv = [], [], []
            for v_ in vb:
                for u_ in ua:
                    q = np.zeros(3); q[k] = zn * h[k]; q[a_] = u_; q[b_] = v_
                    w_ = np.clip(q, -wn, wn); d = q - w_; dl = np.linalg.norm(d); nl = d / dl if dl > 1e-9 else np.eye(3)[k] * zn
                    pl = w_ + nl * r
                    if wypuklosc and nl[1] > .3: pl[1] += wypuklosc * nl[1] * max(0., 1 - (pl[0] / h[0]) ** 2) * max(0., 1 - (pl[2] / h[2]) ** 2)
                    pts.append(c + sum(E[j] * pl[j] for j in range(3))); ns.append(sum(E[j] * nl[j] for j in range(3)))
                    uv.append((float(pl[a_]), float(pl[b_])))
            nu = len(ua); idx = []
            for j in range(len(vb) - 1):
                for i in range(nu - 1):
                    A, B, C, D = j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i
                    t1 = [A, B, C, A, C, D]
                    if np.dot(np.cross(pts[B] - pts[A], pts[C] - pts[A]), ns[A] + ns[C]) < 0: t1 = [A, C, B, A, D, C]
                    idx += t1
            S.tri_list(g, mat, pts, ns, E[a_], uv, None, idx)


def lawka(S, g, s0, s1, w0, w1):
    """Ławka szatni (22:53: „obić materiałem z Poly Haven… poduszki miękkie”): rama z ciemnego drewna — boki z zaoblonymi
    krawędziami, półka na buty z trzech listew, deska pod siedziskiem; siedzisko z gąbki obite czarną skórą (wypchnięte lico,
    zaokrąglone krawędzie); mosiężne stopki."""
    R = _R(); t3, m3 = R.t3, R.m3
    dl_s = (s1 - s0) > (w1 - w0)
    ex, ez = (t3, m3) if dl_s else (m3, t3)                         # ex wzdłuż ławki
    L, D = ((s1 - s0), (w1 - w0)) if dl_s else ((w1 - w0), (s1 - s0))
    o = R.P3(s0, F, w0)
    P = lambda x, y, z: o + ex * x + UP * y + ez * z
    nb = 2 if L < 2.4 else 3
    for k in range(nb):                                             # boki (nogi) z deski 5 cm
        x = .1 + (L - .25) * k / (nb - 1)
        poducha(S, g, "gd_drewno", P(x, .012, .03), ex, UP, ez, .05, .343, D - .06, .012, kroki=(45.,), pole=1.)
        for zz in (.05, D - .11): skrzynka_osi(S, g, "gd_zloto", P(x - .005, 0., zz), ex, ez, .06, .012, .06)
    for k in range(3):                                              # półka na buty
        poducha(S, g, "gd_drewno", P(.15, .11, .06 + k * (D - .2) / 2), ex, UP, ez, L - .3, .022, .08, .006, kroki=(45.,), pole=1.)
    poducha(S, g, "gd_drewno", P(0., .355, 0.), ex, UP, ez, L, .03, D, .01, kroki=(45.,), pole=1.)                       # deska pod siedziskiem
    poducha(S, g, "gd_skora", P(.012, .385, .012), ex, UP, ez, L - .024, .085, D - .024, .035, wypuklosc=.012, kroki=(30., 45.), pole=.5)


def skrzynka_osi(S, g, mat, o, ex, ez, sx, sy, sz):
    S.box(g, mat, o, ex, UP, ez, sx, sy, sz)


def szafki(S, g, o_sw, wzdluz, do_pokoju, n_):
    """Rząd szafek ubraniowych przy ścianie: korpus grafitowy 0,42 × 0,5 × 1,8 m na cokole, drzwi z lakierowanej blachy z
    wywietrznikami i złotą rączką. o_sw — narożnik przy ścianie (s, w), wzdluz / do_pokoju — wektory jednostkowe 3D."""
    R = _R(); o = R.P3(o_sw[0], F, o_sw[1]); a, n = wzdluz, do_pokoju
    S.box(g, "r14_kute", o, a, UP, n, n_ * .42, .1, .46)
    S.box(g, "gd_szafka", o + UP * .1, a, UP, n, n_ * .42, 1.8, .5)
    for k in range(n_):
        d = o + a * (k * .42 + .015) + UP * .13 + n * .5
        S.box(g, "gd_szafka_drzwi", d, a, UP, n, .39, 1.74, .015, bez=("-z",))
        for y in (1.5, 1.56, 1.62): S.box(g, "r14_kute", d + a * .1 + UP * y + n * .015, a, UP, n, .19, .02, .004, bez=("-z",))
        S.box(g, "gd_zloto", d + a * .31 + UP * .85 + n * .015, a, UP, n, .03, .12, .025, bez=("-z",))


def pokoj(S, g, r, H, pasy, pod, otw):
    """Pomieszczenie prostokątne r = (s0, s1, w0, w1): ściany (otw: 'n' = w0, 's' = w1 — otwory po s; 'e' = s0, 'w' = s1 — po w),
    posadzka, sufit."""
    s0, s1, w0, w1 = r; sr = ((s0 + s1) / 2, (w0 + w1) / 2)
    sciana_wn(S, g, pasy, (s0, w0), (s1, w0), sr, [(a - s0, b - s0, y0, y1) for (a, b, y0, y1) in otw.get("n", ())])
    sciana_wn(S, g, pasy, (s0, w1), (s1, w1), sr, [(a - s0, b - s0, y0, y1) for (a, b, y0, y1) in otw.get("s", ())])
    sciana_wn(S, g, pasy, (s0, w0), (s0, w1), sr, [(a - w0, b - w0, y0, y1) for (a, b, y0, y1) in otw.get("e", ())])
    sciana_wn(S, g, pasy, (s1, w0), (s1, w1), sr, [(a - w0, b - w0, y0, y1) for (a, b, y0, y1) in otw.get("w", ())])
    plyta(S, g, pod, s0, s1, w0, w1, F, siatka=True); plyta(S, g, "gd_sufit", s0, s1, w0, w1, H, gora=False, siatka=True)


def zbuduj(S, g="gd_sala"):
    """Wnętrze: zwraca listę modeli właściciela [paczka, plik, x, z, kier_x, kier_z, y] i świateł [x, y, z, moc, zasięg]
    (metry osiedla; gra: osiedle_punkty.json „modele” i „swiatla”)."""
    R = _R(); P3, t3, m3, n3 = R.P3, R.t3, R.m3, R.n3
    s0, s1, w0, w1 = SALA; HS = H_SALI
    a0, a1, aw0, aw1 = ANEKS_WN; HA = H_ANEKSU_WN
    d0, d1 = R.DRZWI16; p0, p1, ph = PORTAL; z0, z1 = DRZWI_SZATNI; HD = 2.15
    jasna = "gd_sciana_jasna"
    modele = []

    def M(paczka, plik, s, w, kier=None, y=F):
        k = t3 if kier is None else kier; p = R.P2(s, w)
        modele.append([paczka, plik, round(float(p[0]), 2), round(float(p[1]), 2), round(float(k[0]), 4), round(float(k[2]), 4), round(float(y), 2)])

    # ---------------- SALA GŁÓWNA (nr 18–16 z oficyną, wysoka na dwie kondygnacje) ----------------
    sr = ((s0 + s1) / 2, (w0 + w1) / 2)
    pasy = PASY + ((1.33, 3.0, jasna), (3.0, 4.6, jasna), (4.6, HS, jasna))
    sciana_wn(S, g, pasy, (s0, w0), (s1, w0), sr, [(p0 - s0, p1 - s0, F, ph), (d0 - s0, d1 - s0, F, 2.22)])      # od ulicy: portal do aneksu i drzwi
    sciana_wn(S, g, pasy, (s0, w0), (s0, w1), sr)                                                                # wschodnia
    sciana_wn(S, g, pasy, (s1, w0), (s1, w1), sr)                                                                # zachodnia
    # tylna (na wprost obu wejść, za ringiem): cała czarna nad złotym pasem, mural właściciela w płaszczyźnie tynku od narożnika
    # wschodniego do stropu, drzwi do szatni w narożniku zachodnim
    ma, mb = MURAL; mh = (mb - ma) * (MURAL_PIKS[3] - MURAL_PIKS[2]) / MURAL_PIKS[0]; my = HS - mh
    sciana_wn(S, g, PASY + ((1.33, HS, "gd_sciana_czarna"),), (s0, w1), (s1, w1), sr, [(z0 - s0, z1 - s0, F, HD), (ma - s0, mb - s0, my, HS)])
    mural_w_scianie(S, g + "_c", "gd_mural", ma, mb, w1, n3, my, HS)
    plyta(S, g, "gd_podloga", s0, s1, w0, w1, F, siatka=True)
    plyta(S, g, "gd_sufit", s0, s1, w0, w1, HS, gora=False, siatka=True)
    swiatla = [[sx, HS - .7, wx, .95, 9.5] for wx in (2.2, 5.2, 8.6, 12.6, 16.2, 18.9) for sx in (20.4, 25.7)] + [[20.8, HA - .5, wx, .6, 5.5] for wx in (-1.5, -4.0)]
    # belki stropu (stalowe, czarne) w poprzek sali i oprawy liniowe między nimi
    # (ostatnie 1,5 m przed tylną ścianą bez belek i opraw — nic nie wisi na tle muralu)
    for w in np.arange(w0 + 2.2, w1 - 1.5, 3.3):
        skrzynka(S, g, "r14_kute", s0, s1, w - .1, w + .1, HS - .34, HS, bez=("+y",))
    for w in np.arange(w0 + 1.1, w1 - 1.5, 2.2):
        for s in (s0 + 1.9, (s0 + s1) / 2, s1 - 1.9): oprawa(S, g, s, w, HS - .36, dl=1.8)
    # 7.12, 18:06 (właściciel: „w Golden Dragon ma być normalny ring, nie ten zjebany, i w normalnej skali”; wcześniej 16:55: model
    # Tripo „nie ma skali, nie ma miejsca na nic”): ring z kodu w skali treningowego ringu bokserskiego — liny 5,0 × 5,0 m w świetle,
    # fartuch 0,5 m (podest 6,0 × 6,0 m, wolne przejścia 1,85 m po bokach i do szatni), podest 0,9 m, cztery liny 0,40 / 0,70 /
    # 1,00 / 1,30 m nad matą ringu, słupki narożne 1,55 m z poduszkami (czerwony, niebieski, dwa białe), rozpórki lin pośrodku
    # boków, schodki od wejścia; nad ringiem rama świateł jak dotąd
    rs, rw = RING; RL, RA, HP = 2.5, .5, F + .9; gr = g + "_c"
    ring_a0, ring_a1, ring_b0, ring_b1 = rs - RL - RA, rs + RL + RA, rw - RL - RA, rw + RL + RA
    skrzynka(S, gr, "gd_ring_fartuch", ring_a0, ring_a1, ring_b0, ring_b1, F, HP - .05)
    skrzynka(S, gr, "gd_ring_mata", ring_a0, ring_a1, ring_b0, ring_b1, HP - .05, HP, bez=("-y",))
    for (u0, u1, v0, v1) in ((ring_a0, ring_a1, ring_b0, ring_b0 + .06), (ring_a0, ring_a1, ring_b1 - .06, ring_b1), (ring_a0, ring_a0 + .06, ring_b0, ring_b1), (ring_a1 - .06, ring_a1, ring_b0, ring_b1)):   # złota lamówka
        skrzynka(S, gr, "gd_zloto", u0, u1, v0, v1, HP, HP + .005, bez=("-y",))
    rogi = ((rs - RL, rw - RL, "gd_poducha_czerw"), (rs + RL, rw - RL, "gd_poducha_biala"), (rs + RL, rw + RL, "gd_poducha_nieb"), (rs - RL, rw + RL, "gd_poducha_biala"))
    for (ss, ww, mp) in rogi:
        S.rura(gr, "r14_kute", P3(ss, HP, ww), P3(ss, HP + 1.55, ww), .055, seg=10)
        ds, dw = (.13 if ss > rs else -.13), (.13 if ww > rw else -.13)       # poduszka od środka ringu
        skrzynka(S, gr, mp, min(ss, ss - ds) - .1, max(ss, ss - ds) + .1, min(ww, ww - dw) - .1, max(ww, ww - dw) + .1, HP + .3, HP + 1.42)
    for y in (.40, .70, 1.00, 1.30):
        for k in range(4):
            (sa, wa, _), (sb, wb, _) = rogi[k], rogi[(k + 1) % 4]
            S.rura(gr, "gd_ring_lina", P3(sa, HP + y, wa), P3(sb, HP + y, wb), .022, seg=6)
    for k in range(4):                                                           # rozpórki: pionowe pasy łączące liny pośrodku boków
        (sa, wa, _), (sb, wb, _) = rogi[k], rogi[(k + 1) % 4]; sm, wm = (sa + sb) / 2, (wa + wb) / 2
        S.rura(gr, "gd_ring_lina", P3(sm, HP + .38, wm), P3(sm, HP + 1.32, wm), .015, seg=4)
    for k, y in enumerate((.3, .6)):                                             # schodki od strony wejścia (prawy przedni róg)
        skrzynka(S, gr, "gd_ring_fartuch", rs + .9, rs + 2.1, ring_b0 - .6 + k * .3, ring_b0, F, F + y + .3)
    yr = RAMA_SWIATEL
    for (sa, wa, sb, wb) in ((rs - 2.6, rw - 2.6, rs + 2.6, rw - 2.6), (rs + 2.6, rw - 2.6, rs + 2.6, rw + 2.6), (rs + 2.6, rw + 2.6, rs - 2.6, rw + 2.6), (rs - 2.6, rw + 2.6, rs - 2.6, rw - 2.6)):
        S.rura(g, "r14_kute", P3(sa, yr, wa), P3(sb, yr, wb), .04, seg=6)
    for (ds, dw) in ((-2.6, -2.6), (2.6, -2.6), (2.6, 2.6), (-2.6, 2.6)):
        S.rura(g, "r14_kute", P3(rs + ds, yr, rw + dw), P3(rs + ds, HS, rw + dw), .02, seg=5)
    for (ds, dw, wz) in ((0, -2.6, True), (0, 2.6, True), (-2.6, 0, False), (2.6, 0, False)): oprawa(S, g, rs + ds, rw + dw, yr - .05, wz, dl=2.2)
    # tabliczka nad drzwiami do szatni (obok muralu); drabinki gimnastyczne na ścianie zachodniej za ringiem (dwa przęsła) — przejście
    # do szatni wzdłuż tej ściany zostaje wolne (1,2 m)
    tabliczka(S, g + "_c", 0, ((z0 + z1) / 2, w1), n3)
    for wd in (16.4, 17.4):
        for w_ in (wd, wd + .86): skrzynka(S, g + "_c", "gd_drewno", s1 - .14, s1 - .02, w_, w_ + .06, F + .04, 2.5)
        for y in np.arange(.3, 2.5, .2): S.rura(g + "_c", "gd_drewno", P3(s1 - .08, y, wd + .06), P3(s1 - .08, y, wd + .86), .018, seg=6)
    # nad portalem do sali worków, od strony sali (21:00: w aneksie zasłaniał go stelaż worków): DYSCYPLINA · SZACUNEK · SIŁA
    tablica(S, g + "_a", "gd_napis_aneks", ((p0 + p1) / 2, w0), m3, 4.2, ph + .35, 1.3)
    # ściana zachodnia: tablica z grafikiem treningów w złotej ramie
    tablica(S, g + "_a", "gd_grafik", (s1, 5.2), -t3, 2.4, 1.5, 1.3, odsun=.032)
    S.box(g + "_a", "gd_zloto", P3(s1, 1.46, 5.2 - 1.23), m3, UP, -t3, 2.46, 1.38, .008, bez=("-z",))
    # ---- strefa wejścia: lada recepcji ze złotym blatem i regał ze sprzętem na ścianie od ulicy ----
    skrzynka(S, g + "_a", "gd_sciana_czarna", 25.9, 27.5, 1.9, 2.5, F, F + 1.02)
    skrzynka(S, g + "_a", "gd_zloto", 25.85, 27.55, 1.85, 2.55, F + 1.02, F + 1.06)
    tablica(S, g + "_a", "gd_lada", (26.7, 2.5), m3, 1.5, F + .14, .63)
    for y in (.75, 1.3, 1.85):                                                       # regał: trzy półki na konsolach
        skrzynka(S, g + "_a", "gd_drewno", 25.5, 27.75, w0, w0 + .38, y - .04, y)
        for s in (25.6, 26.62, 27.65): skrzynka(S, g + "_a", "r14_kute", s - .015, s + .015, w0, w0 + .34, y - .2, y - .04)
    polki = (("silownia_boks_01", "rekawica_czarno_zlota_1"), ("silownia_boks_01", "rekawica_czarno_zlota_2"), ("silownia_boks_02", "rekawica_czerwona_1"),
             ("silownia_boks_02", "rekawica_czerwona_2"), ("sklep_walka_01", "rekawice_bokserskie_braxhorn_czarno_zlote"))
    for k, (pk, pl) in enumerate(polki): M(pk, pl, 25.72 + k * .46, w0 + .2, m3, 1.3)
    for k, (pk, pl) in enumerate((("sklep_walka_01", "kask_bokserski_czerwony"), ("sklep_walka_01", "kask_bokserski_niebieski"), ("sklep_walka_01", "kask_z_krata_czarno_zloty"),
                                  ("silownia_boks_02", "ochraniacz_tulowia_czerwony"))): M(pk, pl, 25.8 + k * .58, w0 + .2, m3, 1.85)
    for k, (pk, pl) in enumerate((("silownia_boks_01", "lapa_bokserska_czarno_zlota_1"), ("silownia_boks_01", "lapa_bokserska_czarno_zlota_2"),
                                  ("silownia_boks_01", "tarcza_thai_czarno_zlota_1"), ("silownia_boks_02", "tarcza_thai_czerwona_1"))): M(pk, pl, 25.8 + k * .58, w0 + .2, m3, .75)
    # ---- strefa tylna wschodnia: mata (tatami) z workami na ścianie i gruszkami; zachodnia: ciężary (sprzęt właściciela na gumowej płycie) ----
    gc = g + "_c"
    m_s0, m_s1, m_w0, m_w1 = s0 + .25, 23.1, 15.2, w1 - .25
    skrzynka(S, gc, "gd_mata", m_s0, m_s1, m_w0, m_w1, F, F + .04, bez=("-y",))
    skrzynka(S, gc, "gd_mata_brzeg", m_s0 - .08, m_s1 + .08, m_w0 - .08, m_w0, F, F + .04, bez=("-y",))
    skrzynka(S, gc, "gd_mata_brzeg", m_s1, m_s1 + .08, m_w0, m_w1, F, F + .04, bez=("-y",))
    M("silownia_boks_01", "worek_stojacy_czarno_zloty", 20.5, 19.0, t3, F + .04)              # pod muralem (niższe niż jego dół)
    M("silownia_boks_02", "gruszka_refleks_na_stojaku", 22.4, 19.0, t3, F + .04)
    gs, gw, gy = 22.2, 16.8, 1.55                                                    # gruszka podwójnie zaczepiona: kula na 1,55 m między poprzeczką a kotwą
    M("silownia_boks_02", "gruszka_podwojnie_zaczepiona", gs, gw, t3, gy - .3)
    for s in (gs - .7, gs + .7): S.rura(gc, "r14_kute", P3(s, F + .04, gw), P3(s, 2.6, gw), .03, seg=6)
    S.rura(gc, "r14_kute", P3(gs - .7, 2.6, gw), P3(gs + .7, 2.6, gw), .03, seg=6)
    S.rura(gc, "gd_guma", P3(gs, gy + .3, gw), P3(gs, 2.6, gw), .008, seg=4); S.rura(gc, "gd_guma", P3(gs, F + .04, gw), P3(gs, gy - .3, gw), .008, seg=4)
    # stelaż na worki przy ścianie wschodniej nad matą: belka na dwóch wspornikach ściennych z zastrzałami (przy zachodniej stał
    # w przejściu do szatni)
    bw0_, bw1_ = 15.6, 19.6; bs = s0 + .75
    skrzynka(S, gc, "r14_kute", bs - .05, bs + .05, bw0_, bw1_, BELKA_WORKOW, BELKA_WORKOW + .12)
    for w in (bw0_ + .25, bw1_ - .25):
        skrzynka(S, gc, "r14_kute", s0, bs, w - .04, w + .04, BELKA_WORKOW + .02, BELKA_WORKOW + .1)
        S.rura(gc, "r14_kute", P3(s0 + .02, BELKA_WORKOW - .7, w), P3(bs, BELKA_WORKOW + .02, w), .025, seg=6)
    for w in (16.4, 18.6): M("silownia_boks_01", "worek_wiszacy_czarno_zloty", bs, w, t3, BELKA_WORKOW - 1.75)
    skrzynka(S, gc, "gd_guma_plyta", 24.6, s1 - 1.35, 15.6, w1 - .3, F, F + .02, bez=("-y",))
    M("silownia_sprzet_01", "stojak_hantli_3_poziomy", 25.55, w1 - .75, t3, F + .02)
    M("silownia_sprzet_01", "lawka_plaska", 25.1, 17.5, m3, F + .02)
    M("silownia_sprzet_01", "lawka_regulowana", 26.1, 17.5, m3, F + .02)
    for k in range(2): M("sklep_sprzet_01", "kettlebell_16kg", 24.9 + k * .4, 16.0, t3, F + .02)
    # ---------------- ANEKS OD ULICY: sala worków (widać ją przez okno z chodnika) ----------------
    ga = "gd_aneks"; sra = ((a0 + a1) / 2, (aw0 + aw1) / 2)
    pasy_a = PASY + ((1.33, HA, jasna),)
    ok = R.OKNO_ANEKSU
    sciana_wn(S, ga, pasy_a, (a0, aw0), (a1, aw0), sra, [(ok[0] - a0, ok[1] - a0, ok[2], ok[3])])                # od ulicy, z oknem
    sciana_wn(S, ga, pasy_a, (a0, aw0), (a0, aw1), sra)
    sciana_wn(S, ga, pasy_a, (a1, aw0), (a1, aw1), sra)
    sciana_wn(S, ga, pasy_a, (a0, aw1), (a1, aw1), sra, [(p0 - a0, p1 - a0, F, ph)])                              # do sali: portal
    plyta(S, ga, "gd_podloga", a0, a1, aw0, aw1, F, siatka=True)
    plyta(S, ga, "gd_sufit", a0, a1, aw0, aw1, HA, gora=False, siatka=True)
    wg = R.ANEKS[2] + .14                                                                                     # płaszczyzna szyby okna aneksu
    for (sa, kk) in ((ok[0], t3), (ok[1], -t3)):                                                                 # ościeże okna od środka
        S.quad(ga, jasna, P3(sa, ok[2], wg), P3(sa, ok[2], aw0), P3(sa, ok[3], aw0), P3(sa, ok[3], wg), kier=kk)
    S.quad(ga, jasna, P3(ok[0], ok[3], wg), P3(ok[1], ok[3], wg), P3(ok[1], ok[3], aw0), P3(ok[0], ok[3], aw0), kier=-UP)
    S.quad(ga, "gd_drewno", P3(ok[0], ok[2], wg), P3(ok[1], ok[2], wg), P3(ok[1], ok[2], aw0 + .12), P3(ok[0], ok[2], aw0 + .12), kier=UP)   # parapet
    S.quad(ga, "r14_listwa", P3(ok[0] + .04, ok[2] + .08, wg + .006), P3(ok[1] - .04, ok[2] + .08, wg + .006),
           P3(ok[1] - .04, R.SLEMIE_ANEKSU - .04, wg + .006), P3(ok[0] + .04, R.SLEMIE_ANEKSU - .04, wg + .006), kier=m3)   # tył plakatów w dolnych polach
    oscieze(S, ga, "gd_zloto", p0, p1, F, ph, aw1, w0, prog="gd_podloga")                                        # portal: ościeże w złocie
    bw = -2.75                                                                                                   # stelaż z trzema workami
    skrzynka(S, ga, "r14_kute", a0, a1, bw - .05, bw + .05, BELKA_WORKOW, BELKA_WORKOW + .12)
    for s in (a0 + .06, a1 - .06): skrzynka(S, ga, "r14_kute", s - .06, s + .06, bw - .06, bw + .06, F, BELKA_WORKOW)
    for s in (19.25, 20.8, 22.35): M("silownia_boks_01", "worek_wiszacy_czarno_zloty", s, bw, t3, BELKA_WORKOW - 1.75)
    for (s, w) in ((19.4, -1.1), (22.2, -1.1), (20.8, -4.3)): oprawa(S, ga, s, w, HA - .02)
    # ---------------- DRZWI „16”: otwarte do środka (wejście z przejścia za furtką) ----------------
    gd = "gd_drzwi"
    oscieze(S, gd, jasna, d0, d1, F, 2.22, 0., w0, prog="gd_podloga")
    S.box(gd, "r14_drzwi_szare", P3(d1 - .045, F + .01, w0), m3, UP, t3, d1 - d0 - .04, 2.08, .045)              # skrzydło przy zachodnim ościeżu
    for ds, kk in ((-.048, -t3), (.003, t3)):
        S.quad(gd, "szyba_drzwi", P3(d1 + ds, 1.35, w0 + .3), P3(d1 + ds, 1.35, w0 + .66), P3(d1 + ds, 1.8, w0 + .66), P3(d1 + ds, 1.8, w0 + .3), kier=kk)
    S.box(gd, "stal", P3(d1 - .1, 1.05, w0 + .8), m3, UP, t3, .12, .03, .05)
    # ---------------- SZATNIE, PRYSZNICE, WC (parter oficyny za tylną ścianą sali) ----------------
    HZ = H_SZATNI; pasy_z = PASY + ((1.33, HZ, jasna),); plytki = ((F, HZ, "gd_plytki"),)
    k0, k1, kw0, kw1 = KORYTARZ; kb0, kb1, kbw0, kbw1 = KORYTARZ_B; ms0, ms1, mw0_, mw1_ = SZATNIA_M; ds0, ds1, dw0, dw1 = SZATNIA_D
    ls0, ls1, lw0, lw1 = LAZIENKA
    dm, dd, dl = (23.0, 23.9), (25.0, 25.9), (23.45, 24.35)                              # drzwi: męska (po w), damska (po w), łazienka (po s)
    oscieze(S, gd, jasna, z0, z1, F, HD, w1, kbw0, prog="gd_podloga")                    # przejście sala → korytarz (przez dwie ściany)
    pokoj(S, "gd_korytarz", KORYTARZ, HZ, pasy_z, "gd_podloga", {"e": [dm + (F, HD)], "w": [dd + (F, HD), (kbw0, kbw1, F, HZ)], "s": [dl + (F, HD)]})
    pokoj(S, "gd_korytarz", KORYTARZ_B, HZ, pasy_z, "gd_podloga", {"n": [(z0, z1, F, HD)], "e": [(kbw0, kbw1, F, HZ)]})
    pokoj(S, "gd_szatnia_m", SZATNIA_M, HZ, pasy_z, "gd_podloga", {"w": [dm + (F, HD)]})
    pokoj(S, "gd_szatnia_d", SZATNIA_D, HZ, pasy_z, "gd_podloga", {"e": [dd + (F, HD)]})
    pokoj(S, "gd_lazienka", LAZIENKA, HZ, plytki, "gd_plytki_podloga", {"n": [dl + (F, HD)]})
    oscieze_w(S, "gd_korytarz", jasna, dm[0], dm[1], F, HD, ms1, k0, prog="gd_podloga")
    oscieze_w(S, "gd_korytarz", jasna, dd[0], dd[1], F, HD, k1, ds0, prog="gd_podloga")
    oscieze(S, "gd_korytarz", jasna, dl[0], dl[1], F, HD, kw1, lw0, prog="gd_plytki_podloga")
    tabliczka(S, "gd_korytarz", 1, (k0, (dm[0] + dm[1]) / 2), t3); tabliczka(S, "gd_korytarz", 2, (k1, (dd[0] + dd[1]) / 2), -t3)
    tabliczka(S, "gd_korytarz", 3, ((dl[0] + dl[1]) / 2, kw1), n3)
    oprawa(S, "gd_korytarz", (k0 + k1) / 2, 24.7, HZ - .02, False); oprawa(S, "gd_korytarz", (kb0 + kb1) / 2, (kbw0 + kbw1) / 2, HZ - .02)
    # szatnia męska: szafki przy dwóch ścianach, dwie ławki pośrodku, wieszaki na desce
    gm = "gd_szatnia_m"
    szafki(S, gm, (ms0, 21.75), m3, t3, 13)                                              # ściana wschodnia (róg wolny: drzwiczki nie trą o rząd tylny)
    szafki(S, gm, (18.5, mw1_), t3, -m3, 9)                                              # ściana tylna
    lawka(S, gm, 19.4, 21.6, 23.4, 23.8); lawka(S, gm, 19.4, 21.6, 25.4, 25.8)
    skrzynka(S, gm, "gd_drewno", 18.6, 22.3, mw0_, mw0_ + .03, 1.6, 1.74)
    for s in np.arange(18.8, 22.2, .3): S.rura(gm, "gd_zloto", P3(s, 1.67, mw0_ + .03), P3(s, 1.67, mw0_ + .13), .012, seg=5)
    for w in (23.2, 26.3): oprawa(S, gm, 20.3, w, HZ - .02)
    # szatnia damska: szafki przy ścianie zachodniej i tylnej, ławka
    gz = "gd_szatnia_d"
    szafki(S, gz, (ds1, 27.4), -m3, -t3, 9); szafki(S, gz, (25.15, dw1), t3, -m3, 5)
    lawka(S, gz, 25.9, 26.3, 23.7, 26.4)                                                 # 23:01: przejście ≥ 0,9 m do szafek
    oprawa(S, gz, 26.4, 25.6, HZ - .02, False)
    # prysznice (trzy kabiny), dwie kabiny WC z zamkniętymi drzwiami, blat z dwiema umywalkami
    gl = "gd_lazienka"
    for k in range(4):                                                                   # ścianki kabin prysznicowych przy tylnej ścianie
        s = ls0 + .1 + k * 1.25
        if k > 0: skrzynka(S, gl, "gd_scianka", s - .02, s + .02, lw1 - 1.3, lw1, F + .15, 2.1)
        if k < 3:
            sc = s + .625
            S.rura(gl, "stal_nierdzewna", P3(sc, 1.1, lw1 - .04), P3(sc, 2.15, lw1 - .04), .012, seg=6)
            S.rura(gl, "stal_nierdzewna", P3(sc, 2.15, lw1 - .04), P3(sc, 2.15, lw1 - .4), .012, seg=6)
            S.rura(gl, "stal_nierdzewna", P3(sc, 2.09, lw1 - .4), P3(sc, 2.15, lw1 - .4), .09, seg=10)
            skrzynka(S, gl, "stal_nierdzewna", sc - .07, sc + .07, lw1 - .06, lw1, 1.05, 1.17)
            skrzynka(S, gl, "kratka", sc - .08, sc + .08, lw1 - .75, lw1 - .59, F, F + .004, bez=("-y",))
    for k in range(2):                                                                   # kabiny WC: ścianki, front z drzwiami, tabliczka
        s = ls1 - 2.5 + k * 1.25
        skrzynka(S, gl, "gd_scianka", s - .02, s + .02, lw1 - 1.6, lw1, F + .15, 2.1)
        skrzynka(S, gl, "gd_scianka", s + .02, s + .25, lw1 - 1.62, lw1 - 1.58, F + .15, 2.1)
        skrzynka(S, gl, "gd_scianka", s + .97, s + 1.23, lw1 - 1.62, lw1 - 1.58, F + .15, 2.1)
        skrzynka(S, gl, "gd_szafka_drzwi", s + .26, s + .96, lw1 - 1.625, lw1 - 1.595, F + .15, 2.05)
        skrzynka(S, gl, "gd_zloto", s + .86, s + .9, lw1 - 1.66, lw1 - 1.625, 1.0, 1.12)
        tablica(S, gl, "gd_tabliczki", (s + .61, lw1 - 1.625), n3, .3, 1.6, .15, uv=(.3, 0., .7, 1. / len(TABLICZKI)))
    b0, b1 = ls0 + .3, ls0 + 3.1                                                         # blat z umywalkami przy ścianie od korytarza
    skrzynka(S, gl, "gd_blat", b0, b1, lw0, lw0 + .52, .82, .86)
    for s in (b0, b1 - .04): skrzynka(S, gl, "gd_scianka", s, s + .04, lw0, lw0 + .5, F, .82)
    for sc in (b0 + .7, b1 - .7):
        for (sa, sb, wa, wb, ya, yb) in ((sc - .23, sc + .23, lw0 + .1, lw0 + .12, .86, .99), (sc - .23, sc + .23, lw0 + .42, lw0 + .44, .86, .99),
                                         (sc - .23, sc - .21, lw0 + .12, lw0 + .42, .86, .99), (sc + .21, sc + .23, lw0 + .12, lw0 + .42, .86, .99),
                                         (sc - .21, sc + .21, lw0 + .12, lw0 + .42, .86, .885)):
            skrzynka(S, gl, "gd_ceramika", sa, sb, wa, wb, ya, yb)
        S.rura(gl, "stal_nierdzewna", P3(sc, .86, lw0 + .06), P3(sc, 1.1, lw0 + .06), .012, seg=6)
        S.rura(gl, "stal_nierdzewna", P3(sc, 1.1, lw0 + .06), P3(sc, 1.08, lw0 + .22), .011, seg=6)
    for s in (21.5, 25.5): oprawa(S, gl, s, 30.4, HZ - .02)
    swiatla += [[(k0 + k1) / 2, 2.4, 24.7, .5, 4.5], [(kb0 + kb1) / 2, 2.4, (kbw0 + kbw1) / 2, .5, 4.0], [20.3, 2.4, 23.2, .6, 5.0], [20.3, 2.4, 26.3, .6, 5.0], [26.5, 2.4, 25.6, .6, 5.0], [21.5, 2.4, 30.4, .6, 5.5], [25.5, 2.4, 30.4, .6, 5.5]]
    sw = []
    for (sx, y, wx, moc, zas) in swiatla:
        p = R.P2(sx, wx); sw.append([round(float(p[0]), 2), round(float(y), 2), round(float(p[1]), 2), moc, zas])
    return modele, sw
