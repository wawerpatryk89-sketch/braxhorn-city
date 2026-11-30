"""MIASTO R1 — GOLDEN DRAGON, szkółka kickboxingu przy M. Skłodowskiej-Curie 18: wnętrze.

Właściciel 30.11, 17:36: „Golden Dragon musi zrobić w środku salkę bokserską, zajebistą. Ring, sprzęt mamy wszędzie…
Tam musi być wejście do tego, tam musi być salka bokserska z ringiem.”
Zdjęć wnętrza nie ma — układ jest projektem (do akceptacji na renderach), w obrysie z OSM: aneks od ulicy (5,3 × 5,4 m,
sala worków widoczna przez okno z ulicy) i parter nr 18–16 z oficyną (9,7 × 19,85 m). Wejście jak na zdjęciach o147/o148:
furtka „16” między ceglanymi słupkami → przejście pod daszkiem → drzwi w ścianie nr 16 (otwarte do środka).

Ring i sprzęt to modele właściciela z paczek globalnych (silownia_ring_01, silownia_boks_01/02, silownia_sprzet_01,
sklep_walka_01, sklep_sprzet_01) — stawia je gra z listy „modele” w osiedle_punkty.json; tu jest wszystko, co stałe:
posadzki, ściany, sufit z belkami i oprawami, lustra, stelaże na worki, lada, regał, ławki, mata, napisy.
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
H_SALI = 3.9
ANEKS_WN = (18.15, 23.5, -5.45, -.03)     # wnętrze aneksu
H_ANEKSU_WN = 3.75
PORTAL = (18.9, 22.9, 2.9)                # przejście aneks ↔ sala: s0, s1, wysokość
RING = (23.05, 10.6)                      # środek ringu (s, w); model 7,4 × 6,8 m
BELKA_WORKOW = 2.77                       # spód belki, z której wiszą worki (worek z łańcuchami ma 1,75 m; dół 0,9 m nad posadzką)
PASY = ((F, 1.25, "gd_sciana_czarna"), (1.25, 1.33, "gd_zloto"))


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
    """Ościeże otworu w ścianie o grubości wa…wb: dwa boki i nadproże (prog = materiał progu na posadzce)."""
    P3 = _R().P3; t3 = _R().t3
    S.quad(g, mat, P3(s0, y0, wa), P3(s0, y0, wb), P3(s0, y1, wb), P3(s0, y1, wa), kier=t3)
    S.quad(g, mat, P3(s1, y0, wa), P3(s1, y0, wb), P3(s1, y1, wb), P3(s1, y1, wa), kier=-t3)
    S.quad(g, mat, P3(s0, y1, wa), P3(s1, y1, wa), P3(s1, y1, wb), P3(s0, y1, wb), kier=-UP)
    if prog: S.quad(g, prog, P3(s0, y0, wa), P3(s1, y0, wa), P3(s1, y0, wb), P3(s0, y0, wb), kier=UP)


def plyta(S, g, mat, s0, s1, w0, w1, y, gora=True, siatka=False):
    """Pozioma płyta (posadzka, sufit); siatka=True — pola do 1,7 m (wierzchołki pod światło), w sali wg stref."""
    P3 = _R().P3; ns = max(1, int(math.ceil((s1 - s0) / 1.7))) if siatka else 1; nw = max(1, int(math.ceil((w1 - w0) / 1.7))) if siatka else 1
    o = P3(s0, y, w0)
    for i in range(ns):
        for j in range(nw):
            sa, sb = s0 + (s1 - s0) * i / ns, s0 + (s1 - s0) * (i + 1) / ns; wa, wb = w0 + (w1 - w0) * j / nw, w0 + (w1 - w0) * (j + 1) / nw
            gk = g + (strefa((wa + wb) / 2) if g == "gd_sala" and siatka else "")
            S.quad(gk, mat, P3(sa, y, wa), P3(sb, y, wa), P3(sb, y, wb), P3(sa, y, wb), kier=UP if gora else -UP, uv_o=o, t=_R().t3)


def tablica(S, g, mat, sw, n, szer, y0, h, odsun=.015):
    """Obraz na ścianie (naklejka na UV1): środek dołu w (s, w), normalna n (do patrzącego), czytelny od strony n."""
    c = _R().P3(sw[0], y0, sw[1]) + n * odsun; r = np.array([-n[2], 0., n[0]])
    q = [c - r * szer / 2, c + r * szer / 2, c + r * szer / 2 + UP * h, c - r * szer / 2 + UP * h]; uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
    idx = [0, 1, 2, 0, 2, 3] if np.dot(np.cross(q[1] - q[0], q[3] - q[0]), n) > 0 else [0, 2, 1, 0, 3, 2]
    S.tri_list(g, mat, q, nrm(n), r, uv, uv, idx)


def skrzynka(S, g, mat, s0, s1, w0, w1, y0, y1, bez=()):
    R = _R()
    S.box(g, mat, R.P3(s0, y0, w0), R.t3, UP, R.m3, s1 - s0, y1 - y0, w1 - w0, bez=bez)


def oprawa(S, g, s, w, y, wzdluz_s=True, dl=1.5):
    """Oprawa liniowa pod sufitem: czarna obudowa i świecący klosz od spodu."""
    a, b_ = (dl, .16) if wzdluz_s else (.16, dl)
    skrzynka(S, g, "r14_kute", s - a / 2, s + a / 2, w - b_ / 2, w + b_ / 2, y - .07, y, bez=("-y",))
    plyta(S, g, "gd_oprawa", s - a / 2 + .02, s + a / 2 - .02, w - b_ / 2 + .02, w + b_ / 2 - .02, y - .071, gora=False)


def lawka(S, g, s0, s1, w0, w1):
    """Ławka pod ścianą: siedzisko z ciemnego drewna na stalowych nogach."""
    skrzynka(S, g, "gd_drewno", s0, s1, w0, w1, F + .42, F + .47)
    dl_s = (s1 - s0) > (w1 - w0)
    n_ = max(2, int(round(((s1 - s0) if dl_s else (w1 - w0)) / 1.4)) + 1)
    for k in range(n_):
        f = k / (n_ - 1)
        if dl_s: x = s0 + .08 + (s1 - s0 - .2) * f; skrzynka(S, g, "r14_kute", x, x + .04, w0 + .04, w1 - .04, F, F + .42)
        else: x = w0 + .08 + (w1 - w0 - .2) * f; skrzynka(S, g, "r14_kute", s0 + .04, s1 - .04, x, x + .04, F, F + .42)


def zbuduj(S, g="gd_sala"):
    """Wnętrze: zwraca listę modeli właściciela [paczka, plik, x, z, kier_x, kier_z, y] i świateł [x, y, z, moc, zasięg]
    (metry osiedla; gra: osiedle_punkty.json „modele” i „swiatla”)."""
    R = _R(); P3, t3, m3, n3 = R.P3, R.t3, R.m3, R.n3
    s0, s1, w0, w1 = SALA; HS = H_SALI
    a0, a1, aw0, aw1 = ANEKS_WN; HA = H_ANEKSU_WN
    d0, d1 = R.DRZWI16; p0, p1, ph = PORTAL
    jasna = "gd_sciana_jasna"
    modele = []

    def M(paczka, plik, s, w, kier=None, y=F):
        k = t3 if kier is None else kier; p = R.P2(s, w)
        modele.append([paczka, plik, round(float(p[0]), 2), round(float(p[1]), 2), round(float(k[0]), 4), round(float(k[2]), 4), round(float(y), 2)])

    # ---------------- SALA GŁÓWNA (parter nr 18–16 z oficyną) ----------------
    sr = ((s0 + s1) / 2, (w0 + w1) / 2)
    pasy = PASY + ((1.33, HS, jasna),)
    sciana_wn(S, g, pasy, (s0, w0), (s1, w0), sr, [(p0 - s0, p1 - s0, F, ph), (d0 - s0, d1 - s0, F, 2.22)])      # od ulicy: portal do aneksu i drzwi
    sciana_wn(S, g, pasy, (s0, w0), (s0, w1), sr)                                                                # wschodnia (mural)
    sciana_wn(S, g, pasy, (s1, w0), (s1, w1), sr)                                                                # zachodnia
    sciana_wn(S, g, pasy, (s0, w1), (s1, w1), sr)                                                                # tylna (lustra)
    plyta(S, g, "gd_podloga", s0, s1, w0, w1, F, siatka=True)
    plyta(S, g, "gd_sufit", s0, s1, w0, w1, HS, gora=False, siatka=True)
    # światła sali (w grze punktowe, liczone w wierzchołkach): po cztery na strefę, pod belkami
    swiatla = [[sx, HS - .5, wx, .7, 7.5] for wx in (2.2, 5.2, 8.6, 12.6, 16.2, 18.9) for sx in (20.4, 25.7)] + [[20.8, HA - .5, wx, .6, 5.5] for wx in (-1.5, -4.0)]
    # belki stropu (stalowe, czarne) w poprzek sali i oprawy liniowe między nimi
    for w in np.arange(w0 + 2.2, w1 - .5, 3.3):
        skrzynka(S, g, "r14_kute", s0, s1, w - .08, w + .08, HS - .26, HS, bez=("+y",))
    for w in np.arange(w0 + 1.1, w1, 2.2):
        for s in (s0 + 1.9, (s0 + s1) / 2, s1 - 1.9): oprawa(S, g, s, w, HS - .28)
    # nad ringiem: kwadratowa rama z rury z czterema oprawami (światło na matę)
    rs, rw = RING; yr = HS - .75
    for (sa, wa, sb, wb) in ((rs - 2.6, rw - 2.6, rs + 2.6, rw - 2.6), (rs + 2.6, rw - 2.6, rs + 2.6, rw + 2.6), (rs + 2.6, rw + 2.6, rs - 2.6, rw + 2.6), (rs - 2.6, rw + 2.6, rs - 2.6, rw - 2.6)):
        S.rura(g, "r14_kute", P3(sa, yr, wa), P3(sb, yr, wb), .04, seg=6)
    for (ds, dw) in ((-2.6, -2.6), (2.6, -2.6), (2.6, 2.6), (-2.6, 2.6)):
        S.rura(g, "r14_kute", P3(rs + ds, yr, rw + dw), P3(rs + ds, HS, rw + dw), .02, seg=5)
    for (ds, dw, wz) in ((0, -2.6, True), (0, 2.6, True), (-2.6, 0, False), (2.6, 0, False)): oprawa(S, g, rs + ds, rw + dw, yr - .05, wz, dl=2.2)
    M("silownia_ring_01", "ring_bokserski_01", rs, rw, t3)
    # mural na ścianie wschodniej przy ringu: złoty napis na czarnym polu w złotej ramie
    tablica(S, g, "gd_mural", (s0, rw), t3, 8.0, 1.5, 2.2)
    for (y, h) in ((1.44, .05), (3.71, .05)): S.box(g, "gd_zloto", P3(s0, y, rw - 4.03), m3, UP, t3, 8.06, h, .03, bez=("-z",))
    # ściana tylna: napis nad strefą techniki i ciężarów; przy macie drabinki gimnastyczne (dwa przęsła)
    tablica(S, g, "gd_napis_tyl", ((s0 + s1) / 2, w1), n3, 7.6, 2.55, .9)
    for sd in (19.0, 20.05):
        for s_ in (sd, sd + .86): skrzynka(S, g, "gd_drewno", s_, s_ + .06, w1 - .14, w1 - .02, F + .04, 2.5)
        for y in np.arange(.3, 2.5, .2): S.rura(g, "gd_drewno", P3(sd + .06, y, w1 - .08), P3(sd + .86, y, w1 - .08), .018, seg=6)
    # ściana zachodnia: tablica z grafikiem treningów, ławka dla czekających przy ringu
    tablica(S, g, "gd_grafik", (s1, 5.2), -t3, 2.4, 1.5, 1.3)
    S.box(g, "gd_zloto", P3(s1, 1.46, 5.2 - 1.23), m3, UP, -t3, 2.46, 1.38, .008, bez=("-z",))       # złota rama (płyta 8 mm pod tablicą)
    lawka(S, g, s1 - .45, s1 - .05, 7.4, 13.6)
    # ---- strefa wejścia: lada recepcji ze złotym blatem i regał ze sprzętem na ścianie od ulicy ----
    skrzynka(S, g, "gd_sciana_czarna", 25.5, 27.5, 1.9, 2.5, F, F + 1.02)
    skrzynka(S, g, "gd_zloto", 25.45, 27.55, 1.85, 2.55, F + 1.02, F + 1.06)
    tablica(S, g, "gd_lada", (26.5, 2.5), m3, 1.9, F + .12, .8)
    for y in (.75, 1.3, 1.85):                                                       # regał: trzy półki na konsolach
        skrzynka(S, g, "gd_drewno", 25.4, 27.7, w0, w0 + .38, y - .04, y)
        for s in (25.5, 26.55, 27.6): skrzynka(S, g, "r14_kute", s - .015, s + .015, w0, w0 + .34, y - .2, y - .04)
    polki = (("silownia_boks_01", "rekawica_czarno_zlota_1"), ("silownia_boks_01", "rekawica_czarno_zlota_2"), ("silownia_boks_02", "rekawica_czerwona_1"),
             ("silownia_boks_02", "rekawica_czerwona_2"), ("sklep_walka_01", "rekawice_bokserskie_braxhorn_czarno_zlote"))
    for k, (pk, pl) in enumerate(polki): M(pk, pl, 25.62 + k * .46, w0 + .2, m3, 1.3)
    for k, (pk, pl) in enumerate((("sklep_walka_01", "kask_bokserski_czerwony"), ("sklep_walka_01", "kask_bokserski_niebieski"), ("sklep_walka_01", "kask_z_krata_czarno_zloty"),
                                  ("silownia_boks_02", "ochraniacz_tulowia_czerwony"))): M(pk, pl, 25.7 + k * .58, w0 + .2, m3, 1.85)
    for k, (pk, pl) in enumerate((("silownia_boks_01", "lapa_bokserska_czarno_zlota_1"), ("silownia_boks_01", "lapa_bokserska_czarno_zlota_2"),
                                  ("silownia_boks_01", "tarcza_thai_czarno_zlota_1"), ("silownia_boks_02", "tarcza_thai_czerwona_1"))): M(pk, pl, 25.7 + k * .58, w0 + .2, m3, .75)
    # ---- strefa tylna lewa: mata (tatami) do techniki i gruszki; prawa: ciężary ----
    m_s0, m_s1, m_w0, m_w1 = s0 + .25, 23.2, 15.0, w1 - .25
    skrzynka(S, g, "gd_mata", m_s0, m_s1, m_w0, m_w1, F, F + .04, bez=("-y",))
    skrzynka(S, g, "gd_mata_brzeg", m_s0 - .08, m_s1 + .08, m_w0 - .08, m_w0, F, F + .04, bez=("-y",))
    skrzynka(S, g, "gd_mata_brzeg", m_s1, m_s1 + .08, m_w0, m_w1, F, F + .04, bez=("-y",))
    M("silownia_boks_01", "worek_stojacy_czarno_zloty", 19.3, 16.0, t3, F + .04)
    M("silownia_boks_02", "gruszka_refleks_na_stojaku", 21.0, 18.9, t3, F + .04)
    gs, gw, gy = 22.3, 16.6, 1.55                                                    # gruszka podwójnie zaczepiona: kula na 1,55 m, gumy do sufitu i kotwy
    M("silownia_boks_02", "gruszka_podwojnie_zaczepiona", gs, gw, t3, gy - .3)
    S.rura(g, "gd_guma", P3(gs, gy + .3, gw), P3(gs, HS, gw), .008, seg=4); S.rura(g, "gd_guma", P3(gs, F + .04, gw), P3(gs, gy - .3, gw), .008, seg=4)
    skrzynka(S, g, "r14_kute", gs - .06, gs + .06, gw - .06, gw + .06, F + .04, F + .07)
    # stelaż na worki przy ścianie zachodniej (strefa tylna): belka na dwóch wspornikach ściennych z zastrzałami
    bw0_, bw1_ = 15.6, 19.6; bs = s1 - .75
    skrzynka(S, g, "r14_kute", bs - .05, bs + .05, bw0_, bw1_, BELKA_WORKOW, BELKA_WORKOW + .12)
    for w in (bw0_ + .25, bw1_ - .25):
        skrzynka(S, g, "r14_kute", bs, s1, w - .04, w + .04, BELKA_WORKOW + .02, BELKA_WORKOW + .1)
        A = P3(s1 - .02, BELKA_WORKOW - .7, w); Bq = P3(bs, BELKA_WORKOW + .02, w)
        S.rura(g, "r14_kute", A, Bq, .025, seg=6)
    for w in (16.4, 18.6): M("silownia_boks_01", "worek_wiszacy_czarno_zloty", bs, w, t3, BELKA_WORKOW - 1.75)
    skrzynka(S, g, "gd_guma_plyta", 23.6, s1 - 1.35, 15.2, w1 - .3, F, F + .02, bez=("-y",))          # gumowa płyta pod ciężary
    M("silownia_sprzet_01", "stojak_hantli_3_poziomy", 25.2, w1 - .75, t3, F + .02)
    M("silownia_sprzet_01", "lawka_plaska", 24.4, 16.6, m3, F + .02)
    M("silownia_sprzet_01", "lawka_regulowana", 25.9, 16.6, m3, F + .02)
    for k in range(2): M("sklep_sprzet_01", "kettlebell_16kg", 23.95 + k * .4, w1 - .75, t3, F + .02)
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
    for (sa, sb, kk) in ((ok[0], ok[0], t3), (ok[1], ok[1], -t3)):                                               # ościeże okna od środka
        S.quad(ga, jasna, P3(sa, ok[2], wg), P3(sa, ok[2], aw0), P3(sa, ok[3], aw0), P3(sa, ok[3], wg), kier=kk)
    S.quad(ga, jasna, P3(ok[0], ok[3], wg), P3(ok[1], ok[3], wg), P3(ok[1], ok[3], aw0), P3(ok[0], ok[3], aw0), kier=-UP)
    S.quad(ga, "gd_drewno", P3(ok[0], ok[2], wg), P3(ok[1], ok[2], wg), P3(ok[1], ok[2], aw0 + .12), P3(ok[0], ok[2], aw0 + .12), kier=UP)   # parapet
    S.quad(ga, "r14_listwa", P3(ok[0] + .04, ok[2] + .08, wg + .006), P3(ok[1] - .04, ok[2] + .08, wg + .006),
           P3(ok[1] - .04, R.SLEMIE_ANEKSU - .04, wg + .006), P3(ok[0] + .04, R.SLEMIE_ANEKSU - .04, wg + .006), kier=m3)   # tył plakatów w dolnych polach
    # portal między aneksem a salą: ościeże w złocie, próg z posadzki
    oscieze(S, ga, "gd_zloto", p0, p1, F, ph, aw1, w0, prog="gd_podloga")
    # stelaż z trzema workami: belka przez całą szerokość aneksu na wspornikach przy ścianach
    bw = -2.75
    skrzynka(S, ga, "r14_kute", a0, a1, bw - .05, bw + .05, BELKA_WORKOW, BELKA_WORKOW + .12)
    for s in (a0 + .06, a1 - .06): skrzynka(S, ga, "r14_kute", s - .06, s + .06, bw - .06, bw + .06, F, BELKA_WORKOW)
    for s in (19.25, 20.8, 22.35): M("silownia_boks_01", "worek_wiszacy_czarno_zloty", s, bw, t3, BELKA_WORKOW - 1.75)
    for (s, w) in ((19.4, -1.1), (22.2, -1.1), (20.8, -4.3)): oprawa(S, ga, s, w, HA - .02)
    tablica(S, ga, "gd_napis_aneks", (a0, -2.75), t3, 4.2, 1.6, 1.3)
    lawka(S, ga, a1 - .45, a1 - .05, -5.2, -3.2)
    # ---------------- DRZWI „16”: otwarte do środka (wejście z przejścia za furtką) ----------------
    gd = "gd_drzwi"
    oscieze(S, gd, jasna, d0, d1, F, 2.22, 0., w0, prog="gd_podloga")
    S.box(gd, "r14_drzwi_szare", P3(d1 - .045, F + .01, w0), m3, UP, t3, d1 - d0 - .04, 2.08, .045)              # skrzydło przy zachodnim ościeżu
    for ds, kk in ((-.048, -t3), (.003, t3)):
        S.quad(gd, "szyba_drzwi", P3(d1 + ds, 1.35, w0 + .3), P3(d1 + ds, 1.35, w0 + .66), P3(d1 + ds, 1.8, w0 + .66), P3(d1 + ds, 1.8, w0 + .3), kier=kk)
    S.box(gd, "stal", P3(d1 - .1, 1.05, w0 + .8), m3, UP, t3, .12, .03, .05)
    sw = []
    for (sx, y, wx, moc, zas) in swiatla:
        p = R.P2(sx, wx); sw.append([round(float(p[0]), 2), round(float(y), 2), round(float(p[1]), 2), moc, zas])
    return modele, sw
