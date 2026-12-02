"""MIASTO R1 — schody Spichlernej: z mostu na Mostowej na taras i na dolne nabrzeże (zdjęcia właściciela IMG_2943–2962,
2.12 02:18: „od tych schodów… żeby były ładnie zrobione, z mostu zaczną schodzić”).

Układ (u wzdłuż muru nabrzeża na wschód od przyczółka mostu, v w głąb lądu — teren_wys.P_sp; OSM w422651288,
w422651290, w422809635, w422809636; spichrz holenderski w1332613698 ścianą zachodnią na u = 19,2):
  • schody z chodnika mostu (+0,17) na taras (−0,88): spocznik górny, 6 stopni po 0,40 m, od rzeki żeliwna balustrada
    z kwiatami jak na moście (IMG_2943), od trybun niski biały murek (IMG_2944);
  • taras z płyt wzdłuż Brdy (u 3,7–17,95): biała balustrada z tralek na cokole, słupy co ~2,85 m (IMG_2944–2946);
  • schody zabiegowe (IMG_2949, 2951, 2953): bieg A z tarasu ku rzece, spocznik nad wodą (−2,18), bieg B w dół na
    nabrzeże (−3,48); między biegami biały mur, od zewnątrz biały murek z żeliwną balustradą; nad biegiem A tralki;
  • biały budynek pod tarasem (lico u = 19,25, v 3,9–11,2 do narożnika spichrza): drzwi, gabloty, gzyms, cokół,
    na górze żeliwna balustrada z trójkątów (IMG_2951, 2953); przed nim dwie drewniane skrzynie-donice;
  • dolne nabrzeże przy barce Lemara: granitowa krawędź bez balustrady, żeliwne pachołki cumownicze (IMG_2950, 2955);
  • latarnie: smukła żeliwna przy dole schodów, druga na rogu tarasu (IMG_2951, 2953)."""

import math

import numpy as np
from shapely.geometry import box
from shapely.ops import unary_union

from kit import Siatka, UP, nrm
import teren_wys as TW
from teren_wys import P_sp, poly_sp

G = "spichlerna"
Y_M, Y_T, Y_L, Y_Q = .17, TW.H_TARAS + .12, TW.H_SPOCZNIK + .12, TW.H_NABRZEZE + .12
T3 = np.array([TW.T_SP[0], 0., TW.T_SP[1]]); N3 = np.array([TW.N_SP[0], 0., TW.N_SP[1]])
BIAL, STUK, GRAN, PLYT = "pw_bialy", "pt_kolumna", "pl_granit_jasny", "pz_plyty"

# rzuty (u, v)
U_SCH0, U_SCH1, U_SCH_POD = .3, 3.7, 1.3          # schody z mostu: od, do, koniec górnego spocznika
V_SCH = 3.3                                       # szerokość schodów z mostu (od muru nabrzeża)
U_A0, U_A1, U_SR1, U_B1, U_Z1 = 17.95, 19.25, 19.45, 20.85, 21.15   # bieg A, mur środkowy, bieg B, murek zewnętrzny
V_SP, V_GORA = 1.9, 3.9                           # spocznik do v 1,9; góra biegu A / dół biegu B
V_BUD = 11.2                                      # narożnik spichrza


def W3(u, v, y):
    x, z = P_sp(u, v)
    return np.array([x, y, z])


def obrys():
    """Rzut wszystkiego, co buduje ten moduł (bez nawierzchni z generatora pod spodem)."""
    return unary_union([
        poly_sp([(U_SCH0, .32), (U_SCH1, .32), (U_SCH1, V_SCH + .3), (U_SCH0, V_SCH + .3)]),
        poly_sp([(U_SCH1, .32), (U_A0, .32), (U_A0, 4.5), (U_SCH1, 4.5)]),
        poly_sp([(U_A0 - .25, .32), (U_Z1, .32), (U_Z1, V_GORA + .05), (U_A0 - .25, V_GORA + .05)]),
        poly_sp([(U_A0, V_GORA), (U_A1, V_GORA), (U_A1, 4.5), (U_A0, 4.5)]),
        poly_sp([(19.05, V_GORA), (U_A1 + .05, V_GORA), (U_A1 + .05, V_BUD + .05), (19.05, V_BUD + .05)]),
    ])


def bez_krawedzi():
    """Odcinek muru nabrzeża, na którym ten moduł stawia własne cokoły i balustrady (bez granitowej krawędzi generatora)."""
    return poly_sp([(-1.0, -1.5), (U_Z1 + .1, -1.5), (U_Z1 + .1, 1.0), (-1.0, 1.0)])


def bez_balustrady():
    """Nabrzeże przy barce Lemara: krawędź granitowa i pachołki, bez balustrady (IMG_2950, 2955)."""
    return poly_sp([(U_Z1, -1.5), (69.0, -1.5), (69.0, 1.0), (U_Z1, 1.0)])


def pryzmat(S, g, mat, u0, u1, v0, v1, yb, yt, mat_gora=None, os_="u"):
    """Prostopadłościan w układzie (u, v); yb, yt — (y na początku, y na końcu) wzdłuż osi os_ (skos: schody, murki)."""
    yb0, yb1 = (yb, yb) if np.isscalar(yb) else yb
    yt0, yt1 = (yt, yt) if np.isscalar(yt) else yt
    def y(u, v, a, b):
        f = (u - u0) / max(u1 - u0, 1e-6) if os_ == "u" else (v - v0) / max(v1 - v0, 1e-6)
        return a + (b - a) * f
    rog = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    dol = [W3(u, v, y(u, v, yb0, yb1)) for u, v in rog]; gor = [W3(u, v, y(u, v, yt0, yt1)) for u, v in rog]
    S.quad(g, mat_gora or mat, *gor, kier=UP)
    S.quad(g, mat, *dol, kier=-UP)
    sr = (W3((u0 + u1) / 2, (v0 + v1) / 2, 0))
    for k in range(4):
        a, b = k, (k + 1) % 4
        n = nrm(((dol[a] + dol[b]) / 2 - sr) * np.array([1, 0, 1]))
        S.quad(g, mat, dol[a], dol[b], gor[b], gor[a], kier=n)


def stopnie(S, g, u0, u1, v0, v1, y0, y1, n, os_="v", spod=None):
    """n stopni od (v0, y0) do (v1, y1) (os_ "v") albo wzdłuż u; każdy stopień jako bryła do spod (domyślnie najniższy)."""
    spod = min(y0, y1) - .3 if spod is None else spod
    for k in range(n):
        f0, f1 = k / n, (k + 1) / n
        yk = y0 + (y1 - y0) * (k + 1) / n if y1 < y0 else y0 + (y1 - y0) * k / n
        if os_ == "v":
            a, b = sorted((v0 + (v1 - v0) * f0, v0 + (v1 - v0) * f1))
            pryzmat(S, g, STUK, u0, u1, a, b, spod, yk, mat_gora=GRAN)
        else:
            a, b = sorted((u0 + (u1 - u0) * f0, u0 + (u1 - u0) * f1))
            pryzmat(S, g, STUK, a, b, v0, v1, spod, yk, mat_gora=GRAN)


def balustrada_zel(S, g, a, t, n, L, y0, y1=None):
    """Żeliwna balustrada mostu (most_balustrada) od a wzdłuż t; y1 ≠ y0 — pochylona (schody): pochylenie po zbudowaniu."""
    import most_balustrada as MB
    T = Siatka(); a = np.array(a, float)
    MB.balustrada(T, g, a, t, n, L, y0)
    k = 0.0 if y1 is None else (y1 - y0) / L
    for key, c in T.cz.items():
        v = np.array(c["v"])
        if k: v[:, 1] += k * ((v - a) @ nrm(t))
        d = S._c(*key); b0 = len(d["v"])
        d["v"] += [tuple(p) for p in v]
        for f in ("n", "t", "uv", "uv1"): d[f] += c[f]
        d["i"] += [b0 + q for q in c["i"]]


def tralki(S, g, a, t, n, L, y, slupy=True):
    """Biała balustrada tarasu: cokół 0,18, tralki, pochwyt 0,16; słupy 0,4 × 0,4 co ~2,85 m (IMG_2944–2946)."""
    import pierzeja_pld as PLD
    S.box(g, BIAL, a - n * .17 + UP * (y - .02), t, UP, n, L, .2, .34)
    PLD.tralki_pas(S, g, a + UP * (y + .18), t, n, L, h=.92, mat=BIAL, krok=.2, gr=.26)
    if not slupy: return
    m = max(1, int(round(L / 2.85)))
    for k in range(m + 1):
        c = a + t * (L * k / m)
        S.box(g, BIAL, c - t * .2 - n * .2 + UP * y, t, UP, n, .4, 1.14, .4)
        S.box(g, BIAL, c - t * .24 - n * .24 + UP * (y + 1.14), t, UP, n, .48, .08, .48)


def pacholek(S, g, c):
    """Żeliwny pachołek cumowniczy (IMG_2955): cokół, trzon 0,32 m, głowica szersza."""
    S.rura(g, "latarnia_czarna", c, c + UP * .08, .2, seg=10)
    S.rura(g, "latarnia_czarna", c + UP * .08, c + UP * .42, .15, seg=10)
    S.rura(g, "latarnia_czarna", c + UP * .42, c + UP * .52, .2, seg=10, kapsle=True)


CISY = [(7.5, 8.0), (11.0, 9.0), (14.5, 8.6), (17.6, 9.8), (9.0, 5.6), (13.0, 5.6)]


def drzewa():
    """Cisy tarasu jako punkty drzew gry: [x, z, typ, y podstawy]."""
    return [[round(P_sp(u, v)[0], 2), round(P_sp(u, v)[1], 2), "iglaste", round(Y_T + .0, 2)] for u, v in CISY]


def zbuduj(S, W):
    """Buduje schody, taras, biały budynek i nabrzeże dolne. Zwraca listę punktów latarń (do porządku latarń generatora)."""
    import most_balustrada as MB
    from pierzeja_wsch import Lico
    # --- schody z mostu na taras
    pryzmat(S, G, STUK, U_SCH0, U_SCH_POD, .32, V_SCH, Y_T - .3, Y_M, mat_gora=GRAN)
    n_ = 6; tr = (U_SCH1 - U_SCH_POD) / n_
    for k in range(n_):
        pryzmat(S, G, STUK, U_SCH_POD + k * tr, U_SCH_POD + (k + 1) * tr, .32, V_SCH, Y_T - .3, Y_M - (Y_M - Y_T) * (k + 1) / (n_ + 1), mat_gora=GRAN)
    # cokół od rzeki do powierzchni schodów, żeliwna balustrada z kwiatami jak na moście, biały murek od trybun
    pryzmat(S, G, "most_kamien", U_SCH0, U_SCH_POD, .01, .34, Y_T - .3, Y_M)
    pryzmat(S, G, "most_kamien", U_SCH_POD, U_SCH1, .01, .34, Y_T - .3, (Y_M, Y_T))
    balustrada_zel(S, G + "_zel", W3(U_SCH0, .02, 0), T3, -N3, U_SCH_POD - U_SCH0, Y_M)
    balustrada_zel(S, G + "_zel", W3(U_SCH_POD, .02, 0), T3, -N3, U_SCH1 - U_SCH_POD, Y_M, Y_T)
    pryzmat(S, G, STUK, U_SCH0, U_SCH1, V_SCH, V_SCH + .3, Y_T - .3, (Y_M + .5, Y_T + .5), mat_gora=BIAL)
    # --- taras
    pryzmat(S, G, STUK, U_SCH1, U_A0, .32, 4.5, Y_T - .3, Y_T, mat_gora=PLYT)
    pryzmat(S, G, STUK, U_A0, U_A1, V_GORA, 4.5, Y_T - .3, Y_T, mat_gora=PLYT)
    pryzmat(S, G, "mur_nabrzeza", U_SCH1, U_A0, .01, .32, Y_T - .3, Y_T)
    tralki(S, G, W3(U_SCH1 + .25, .2, 0), T3, N3, U_A0 - U_SCH1 - .45, Y_T)
    tralki(S, G, W3(U_A0 - .2, .2, 0), N3, -T3, V_GORA - .5, Y_T)          # nad biegiem A
    pryzmat(S, G, STUK, U_A0 - .02, U_A0 + .02, .32, V_GORA, Y_L - .3, Y_T)  # lico tarasu od studni schodów
    # --- schody zabiegowe: bieg A (z tarasu ku rzece), spocznik, bieg B (na nabrzeże)
    stopnie(S, G, U_A0, U_A1, V_GORA, V_SP, Y_T, Y_L, 9, spod=Y_L - .3)
    pryzmat(S, G, "mur_nabrzeza", U_A0, U_B1, .01, V_SP, TW.POZIOM_DOLNY - .2, Y_L, mat_gora=GRAN)
    stopnie(S, G, U_SR1, U_B1, V_SP, V_GORA, Y_L, Y_Q, 9, spod=Y_Q - .1)
    # mur środkowy (biały) do biegu A, murek zewnętrzny do biegu B; na nich żeliwne balustrady po skosie (cokół +0,15)
    pryzmat(S, G, STUK, U_A1, U_SR1, V_SP, V_GORA, Y_Q - .1, (Y_L, Y_T), mat_gora=BIAL, os_="v")
    pryzmat(S, G, STUK, U_B1, U_Z1, V_SP, V_GORA, Y_Q - .1, (Y_L, Y_Q), mat_gora=BIAL, os_="v")
    pryzmat(S, G, STUK, U_B1, U_Z1, .01, V_SP, TW.POZIOM_DOLNY - .2, Y_L, mat_gora=BIAL)
    balustrada_zel(S, G + "_zel", W3(U_SR1, V_SP, 0), N3, T3, V_GORA - V_SP, Y_L, Y_T)
    balustrada_zel(S, G + "_zel", W3(U_Z1, V_SP, 0), N3, T3, V_GORA - V_SP, Y_L, Y_Q)
    balustrada_zel(S, G + "_zel", W3(U_Z1, .34, 0), N3, T3, V_SP - .34, Y_L)
    balustrada_zel(S, G + "_zel", W3(U_A0, .02, 0), T3, -N3, U_Z1 - U_A0, Y_L)
    # --- biały budynek pod tarasem (lico na wschód) z drzwiami, gablotami, gzymsem; balustrada z trójkątów na górze
    pryzmat(S, G + "_bud", STUK, 19.0, U_A1 + .05, V_GORA, V_BUD + .05, Y_Q - .1, Y_T, mat_gora=PLYT)
    F = Lico(S, G + "_bud", W3(U_A1 + .05, V_GORA, Y_Q - .12), N3, T3, V_BUD - V_GORA)
    hb = Y_T - Y_Q + .12; Lb = V_BUD - V_GORA
    # IMG_2951 (z bliska): od strony spichrza szafki elektryczne, zakratowane okno, gablota z plakatem, brązowe drzwi z daszkiem
    drzwi = box(4.45, .12, 5.45, 2.3)
    okno = box(2.05, .95, 2.75, 2.05); gabl = box(3.35, .35, 3.95, 2.05)
    F.sciana(STUK, .3, hb, otwory=[drzwi, okno, gabl])
    F.sciana("most_kamien", 0, .3, otwory=[drzwi, gabl])
    F.tri("r14_drzwi_braz", drzwi, w=-.08)
    F.tri("okno", okno, w=-.12)
    for k_ in np.arange(2.12, 2.75, .14): pret_ = box(k_, .95, k_ + .025, 2.05); F.tri("latarnia_czarna", pret_, w=.02)
    for v_ in (1.3, 1.7): F.tri("latarnia_czarna", box(2.05, v_, 2.75, v_ + .025), w=.02)
    F.tri("gd_plakaty", gabl, w=-.05)
    for q in (drzwi, okno, gabl): F.osciez("most_kamien" if q is not gabl else "rama_ciemna", q, .08)
    for (u0_, v0_, w_, h_) in ((.25, 1.05, .45, .6), (.85, 1.05, .45, .6), (.25, .22, .5, .62), (1.25, 1.1, .45, .55)):   # szafki
        F.S.box(F.g, "gd_szafka_drzwi", F.P(u0_, v0_, 0), F.t, UP, F.n, w_, h_, .16)
    F.S.box(F.g, "r14_drzwi_braz", F.P(4.3, 2.36, 0), F.t, UP, F.n, 1.3, .06, .38)       # daszek nad drzwiami
    F.S.box(F.g, "tablica_czerwona", F.P(2.9, 2.2, 0), F.t, UP, F.n, .14, .14, .02)
    S.box(G + "_bud", BIAL, W3(U_A1 + .05, V_GORA, Y_T - .3) - N3 * .05, N3, UP, T3, Lb + .1, .3, .14)   # gzyms
    balustrada_zel(S, G + "_zel", W3(U_A1 + .05, V_GORA + .05, 0), N3, T3, Lb - .1, Y_T)
    for v0_, v1_ in ((.45, 1.75), (2.0, 3.1)):                                # drewniane wrota pod schodami (IMG_2951, 2953)
        Fg = Lico(S, G, W3(U_Z1 + .01, v0_, Y_Q), N3, T3, v1_ - v0_)
        Fg.tri("deska_ciemna", box(0, 0, v1_ - v0_, 1.25), w=.02)
        for a_, b_ in (((0, 0), (v1_ - v0_, 1.25)), ((0, 1.25), (v1_ - v0_, 0))):
            import most_balustrada as MB_
            MB_.pret3d(Fg, a_, b_, .1, d=.05)
        S.box(G, "rama_ciemna", Fg.P(0, 1.2, .0), Fg.t, UP, Fg.n, v1_ - v0_, .06, .06)
    # słup na rogu tarasu nad rzeką z latarnią (IMG_2951, 2953)
    c_ = W3(U_A0 - .2, .22, Y_T)
    S.box(G, BIAL, c_ - T3 * .3 - N3 * .3, T3, UP, N3, .6, 1.32, .6)
    S.box(G, BIAL, c_ - T3 * .35 - N3 * .35 + UP * 1.32, T3, UP, N3, .7, .1, .7)
    S.rura(G, "latarnia_czarna", c_ + UP * 1.42, c_ + UP * 1.9, .05, seg=8)
    MB.latarnia_szklana(S, G, c_ + UP * 1.9, T3, N3, r=.17, h=.52)
    # cisy przy ścieżce tarasu i na trawniku (IMG_2945, 2946, 2951): modele drzew z biblioteki (punkty „iglaste”, CISY) —
    # 2.12, 04:08 właściciel: „klocki zaczyna stawiać” — żadnych brył z generatora zamiast roślin
    for v in (6.6, 9.6):                                                      # skrzynie-donice z desek
        S.box(G, "deska_ciemna", W3(U_A1 + .1, v, Y_Q), N3, UP, T3, 1.2, .72, .62)
        S.box(G, "pw_ziel_ciemna", W3(U_A1 + .16, v + .06, Y_Q + .72), N3, UP, T3, 1.08, .12, .5)
    # --- nabrzeże dolne przy barce: pachołki na krawędzi
    for u in np.arange(23.5, 68.0, 7.4):
        pacholek(S, G, W3(u, .28, Y_Q + .25))
    # --- latarnie: przy dole schodów i na rogu tarasu
    MB.latarnia_przesla(S, G, W3(21.7, 4.4, 0), T3, N3, Y_Q)
    MB.latarnia_przesla(S, G, W3(U_A0 - .9, 4.15, 0), T3, N3, Y_T)
    return [W3(21.7, 4.4, Y_Q), W3(U_A0 - .9, 4.15, Y_T)]
