"""MIASTO R1 — Stary Rynek w Bydgoszczy: ogródki kawiarni z OTWARTYMI parasolami przy pierzejach.

Właściciel 8.12 21:37 (18 zrzutów Street View z czerwca 2025 dookoła Rynku, IMG_3971–3988): „masz te parasolki z tymi
siedzeniami porobić wszędzie tam, gdzie są. Parasolki mają być otwarte, nie mają być zamknięte. Wszystkie mają być otwarte”.

Co jest na zdjęciach (i tu, 1:1 co do miejsca i rodzaju; nazwy lokali zmienione jak w całym Rynku):
  PÓŁNOC   apteka + antykwariat (IMG_3971): trzy systemy „cztery parasole na jednym słupie” (czarny słup z drewnianą okładziną,
           cztery ramiona), ciemne krzesła i stoliki, szare donice z tujami i trawami na krawędzi;
           pizza / retro bar (IMG_3973): jeden system poczwórny, stoliki także bez parasola, łuk z kwiatami przy wejściu, donice;
           kawiarnia na rogu Mostowej (IMG_3972): dwa duże parasole kwadratowe, gęsta zieleń w donicach dookoła.
  WSCHÓD   burger + niebieska kamienica (IMG_3986): systemy poczwórne; bank — wejście bez ogródka (IMG_3985);
           kebab … Chupinos (IMG_3983–3985): rząd parasoli na masztach, skrzynie z kwiatami (zostają z 1.12).
  POŁUDNIE żółta z czerwoną witryną (IMG_3981–3982): parasole kwadratowe; Faraon (IMG_3981): system poczwórny + kwadratowe;
           różowa: system; Burito (IMG_3980): trzy duże kwadratowe z drewnianymi żebrami; bistro (IMG_3979–3980): system;
           kremowa na końcu (IMG_3979): kwadratowe. Biblioteka — bez ogródka (schody i studzienka).
Na zdjęciach część parasoli jest złożona (zdjęcia robione rano) — w grze WSZYSTKIE otwarte (decyzja właściciela).

Materiały tylko ze skanów (zasada „nic bez tekstury”): płótno `parasol` (rough_linen), stal `meble_ogrodka`, drewno
`lawka_drewno`, donice `pw_donica_ciemna`; rośliny — karty ze zdjęć roślin (pw_kwiaty, pw_trawa_ozd, pz_ros_tuja), jak 1.12.
Układ: s wzdłuż fasady, t < 0 przed fasadą (jak pierzeja_wsch): chodnik 0–2,6 m wolny, ogródek 2,8–7,6 m.
"""
import math

import numpy as np

from kit import UP, nrm
import pierzeja_wsch as PW

G_OGR = "pierzeja_ogrodki"
Y0 = .12
PLAC = (-180.0, -265.0)                      # środek płyty Rynku (zarys dawnego ratusza)
OKAP = 2.45                                  # dolna krawędź czaszy nad posadzką (przejście pod parasolem)
LICZNIK = {"poczworne": 0, "masztowe": 0, "czasze": 0, "stoliki": 0, "donice": 0}


def uklad(a, b, plac=PLAC):
    """Układ fasady z dwóch punktów lica (współrzędne generatora): t < 0 po stronie placu."""
    U = PW.Uklad.__new__(PW.Uklad)
    A = np.array(a, float); es = np.array(b, float) - A; U.L = float(np.linalg.norm(es)); es = es / U.L
    et = np.array([-es[1], es[0]])
    if np.dot(np.array(plac, float) - A, et) > 0: et = -et
    U.A = A; U.es = es; U.et = et
    U.S3 = np.array([es[0], 0., es[1]]); U.T3 = np.array([et[0], 0., et[1]])
    return U


def czasza(S, g, c, e1, e2, bok, okap=OKAP, strzalka=.5, falbana=.2, zebra="lawka_drewno"):
    """Otwarta czasza kwadratowa bok × bok: cztery połacie płótna do wierzchołka (obie strony), falbana, osiem żeber.
    c — punkt na posadzce pod środkiem. Zwraca wierzchołek."""
    h = bok / 2; top = c + UP * (okap + strzalka)
    rog = [c + UP * okap + e1 * (sx * h) + e2 * (sz * h) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in range(4):
        p0, p1 = rog[i], rog[(i + 1) % 4]
        for kk in (UP, -UP):
            if np.dot(np.cross(p1 - p0, top - p0), kk) > 0: q, uv = [p0, p1, top], [(0, 0), (bok, 0), (bok / 2, bok * .55)]
            else: q, uv = [p0, top, p1], [(0, 0), (bok / 2, bok * .55), (bok, 0)]
            S.tri_list(g, "parasol", q, kk, nrm(p1 - p0), uv, None, [0, 1, 2])
        out = nrm(np.cross(UP, p1 - p0))
        if np.dot(out, (p0 + p1) / 2 - (c + UP * okap)) < 0: out = -out
        for kk in (out, -out): S.quad(g, "parasol", p0, p1, p1 - UP * falbana, p0 - UP * falbana, kier=kk)
    piasta = top - UP * .07
    for i in range(4):
        S.rura(g, zebra, piasta, rog[i] - UP * .03, .014, seg=4)
        S.rura(g, zebra, piasta, (rog[i] + rog[(i + 1) % 4]) / 2 - UP * .03, .012, seg=4)
    LICZNIK["czasze"] += 1
    return top


def parasol_masztowy(S, g, c, e1, e2, bok=3.2, maszt="lawka_drewno"):
    """Duży parasol kwadratowy na maszcie środkowym (IMG_3972, 3980, 3981: białe płótno, drewniany maszt i żebra)."""
    top = czasza(S, g, c, e1, e2, bok, zebra=maszt)
    S.rura(g, maszt, c, top + UP * .1, .035, seg=8)
    S.box(g, "meble_ogrodka", c - (e1 + e2) * .3, e1, UP, e2, .6, .07, .6)
    for sx, sz in ((1, 0), (-1, 0), (0, 1), (0, -1)):                                  # zastrzały pod czaszą
        S.rura(g, maszt, c + UP * (OKAP - .75), c + UP * (OKAP - .04) + (e1 * sx + e2 * sz) * (bok * .3), .012, seg=4)
    LICZNIK["masztowe"] += 1


def parasol_poczworny(S, g, c, e1, e2, bok=2.4, h=3.25):
    """Cztery parasole na jednym słupie (IMG_3971, 3973, 3986: czarny słup, dół w drewnie, cztery ramiona na boki) —
    wszystkie cztery czasze otwarte; razem dach 2·bok × 2·bok."""
    S.box(g, "meble_ogrodka", c - (e1 + e2) * .06, e1, UP, e2, .12, h, .12)
    S.box(g, "lawka_drewno", c - (e1 + e2) * .075, e1, UP, e2, .15, 1.5, .15)
    S.box(g, "meble_ogrodka", c - (e1 + e2) * .35, e1, UP, e2, .7, .08, .7)
    for sx, sz in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
        k = c + (e1 * sx + e2 * sz) * (bok / 2)
        S.rura(g, "meble_ogrodka", c + UP * (h - .1), k + UP * (h - .22), .035, seg=6)
        top = czasza(S, g, k, e1, e2, bok, strzalka=.45, zebra="meble_ogrodka")
        S.rura(g, "meble_ogrodka", top, k + UP * (h - .22), .012, seg=4)
    LICZNIK["poczworne"] += 1


def luk_kwiatowy(S, g, U, s, t, szer=1.5, h=2.3):
    """Łuk z kwiatami przy wejściu do ogródka (IMG_3973): dwa pręty i półkole z giętej rury, kwiaty po łuku."""
    a = U.P(s - szer / 2, Y0, t); b = U.P(s + szer / 2, Y0, t); r = szer / 2; sr = (a + b) / 2 + UP * (h - r)
    S.rura(g, "meble_ogrodka", a, a + UP * (h - r), .02, seg=6); S.rura(g, "meble_ogrodka", b, b + UP * (h - r), .02, seg=6)
    pts = [sr + U.S3 * (-math.cos(k * math.pi / 8) * r) + UP * (math.sin(k * math.pi / 8) * r) for k in range(9)]
    for p0, p1 in zip(pts, pts[1:]): S.rura(g, "meble_ogrodka", p0, p1, .02, seg=6)
    for k, p in enumerate([a + UP * .9, a + UP * 1.5] + pts[1:8:2] + [b + UP * 1.5, b + UP * .9]):
        PW.karta(S, g, "pw_kwiaty", p - UP * .22, .5, .44, k * .9)


def donice_brzegu(S, U, R_, sa, sb, t, rosliny=("pw_kwiaty",), przerwy=(), g=G_OGR, co=2.4, mat="pw_donica_ciemna"):
    """Donice na zewnętrznej krawędzi ogródka (t = krawędź), z przerwami na wejścia."""
    wolne = lambda s: all(abs(s - c) > w + .7 for c, w in przerwy)
    for i, s in enumerate(np.arange(sa + .7, sb - .5, co)):
        if not wolne(s): continue
        ros = rosliny[i % len(rosliny)]
        c = PW.donica(S, g, U, s - .6, s + .6, t - .2, t + .35, .5, mat)
        if ros == "pw_kwiaty":
            for j in (-1, 1): PW.karta(S, g, ros, c - UP * .05 + U.S3 * j * .28, .75, .55, R_.uniform(0, 3))
        elif ros == "pw_trawa_ozd":
            for j in (-1, 1): PW.karta(S, g, ros, c - UP * .03 + U.S3 * j * .26, .8, .95, R_.uniform(0, 3))
        else:
            PW.karta(S, g, ros, c - UP * .03, .75, 1.55, R_.uniform(0, 3))
        LICZNIK["donice"] += 1


def stoliki(S, U, R_, sa, sb, rzedy, przerwy=(), g=G_OGR, co=2.2):
    wolne = lambda s: all(abs(s - c) > w + .4 for c, w in przerwy)
    for j, t in enumerate(rzedy):
        for s in np.arange(sa + .9 + (.9 if j % 2 else 0), sb - .8, co):
            if wolne(s): PW.stolik(S, g, U, s + R_.uniform(-.15, .15), t, R_); LICZNIK["stoliki"] += 1


def pas(S, U, R_, sa, sb, typ, bok, t_sr=-5.2, przerwy=(), meble=True, brzeg=("pw_kwiaty",), g=G_OGR):
    """Ogródek w pasie fasady s ∈ [sa, sb]: parasole typu „4” (system poczwórny) albo „m” (kwadratowy na maszcie), stoliki
    z krzesłami w dwóch rzędach pod czaszami i donice na krawędzi od placu. Zwraca listę środków parasoli (s)."""
    if sb - sa < 2.6: return []
    szer = 2 * bok if typ == "4" else bok
    if sb - sa < szer + .2:                                              # wąska kamienica: jeden mniejszy parasol na maszcie
        typ, bok = "m", min(bok, sb - sa - .3); szer = bok
    krok = szer + (.5 if typ == "4" else .35)
    n = max(1, int((sb - sa + .3) / krok)); luz = (sb - sa) - n * krok
    wolne = lambda s: all(abs(s - c) > w + szer * .3 for c, w in przerwy)
    srodki = []
    for i in range(n):
        s = sa + luz / 2 + krok * (i + .5)
        if not wolne(s): continue
        c = U.P(s, Y0, t_sr)
        if typ == "4": parasol_poczworny(S, g, c, U.S3, U.T3, bok)
        else: parasol_masztowy(S, g, c, U.S3, U.T3, bok)
        srodki.append(float(s))
    gl = bok if typ == "4" else bok / 2
    if meble:
        stoliki(S, U, R_, sa, sb, (t_sr + min(1.35, gl * .58), t_sr - min(1.35, gl * .58)), przerwy, g)
    if brzeg:
        donice_brzegu(S, U, R_, sa, sb, min(PW.T_OGR1, t_sr - gl - .25), brzeg, przerwy, g)
    return srodki


# ---------------------------------------------------------------- pierzeje
def wschod(S, U, G, R_, przejscia):
    """Pierzeja wschodnia: parasole OTWARTE zamiast złożonych (stoliki, skrzynie z kwiatami i bambus zostają z 1.12)."""
    n = 0
    for k in sorted(G):
        s0, s1 = G[k]
        if k == "B3": continue                                           # bank: wejście bez ogródka (IMG_3985)
        typ, bok = ("4", 2.4) if k in ("B1", "B2") else ("m", 2.6)
        n += len(pas(S, U, R_, s0 + .4, s1 - .4, typ, bok, przerwy=przejscia, meble=False, brzeg=None))
    return n


def polnoc(S, LICA, R_):
    """Pierzeja północna (apteka, antykwariat, pizza / retro bar, kawiarnia) — ogródki wg IMG_3971–3973."""
    L = {(k, nm): (a, b) for k, nm, a, b in LICA}
    if not all((k, "front") in L for k in ("sr1", "sr3", "sr5", "sr7")): return 0
    n = 0
    # apteka + antykwariat: ogródek zaczyna się za witryną apteki (zielone drzwi) i idzie przed arkadami antykwariatu
    U = uklad(L[("sr1", "front")][0], L[("sr3", "front")][1])
    n += len(pas(S, U, R_, 7.6, U.L - .9, "4", 2.4, brzeg=("pz_ros_tuja", "pw_trawa_ozd", "pw_kwiaty")))
    # pizza / retro bar: system poczwórny przed barem, stoliki bez parasola przed pizzerią, łuk z kwiatami
    U = uklad(*L[("sr5", "front")])
    n += len(pas(S, U, R_, U.L - 6.2, U.L - .5, "4", 2.4, brzeg=("pw_kwiaty", "pw_trawa_ozd")))
    stoliki(S, U, R_, .4, U.L - 6.6, (-3.9, -6.3))
    donice_brzegu(S, U, R_, .2, U.L - 6.4, PW.T_OGR1, ("pw_kwiaty",), przerwy=[(U.L - 7.0, .6)])
    luk_kwiatowy(S, G_OGR, U, U.L - 7.0, PW.T_OGR0 - .1)
    # kawiarnia na rogu Mostowej: dwa duże parasole kwadratowe, zieleń gęsto dookoła
    U = uklad(*L[("sr7", "front")])
    n += len(pas(S, U, R_, .3, U.L - .3, "m", 3.4, brzeg=("pz_ros_tuja", "pw_kwiaty", "pw_trawa_ozd", "pz_ros_tuja")))
    donice_brzegu(S, U, R_, .2, U.L - .2, PW.T_OGR0 + .1, ("pw_kwiaty", "pz_ros_tuja"), co=3.0)
    return n


def poludnie(S, U, G, R_):
    """Pierzeja południowa (od biblioteki do Stefana Batorego) — ogródki wg IMG_3979–3982; biblioteka bez ogródka."""
    plan = {"L2": ("m", 3.0, ("pw_kwiaty",)), "L3": ("4", 2.4, ("pw_trawa_ozd", "pw_kwiaty")), "L4": ("4", 2.4, ("pw_kwiaty",)),
            "L5": ("m", 3.6, ("pw_kwiaty",)), "L6": ("4", 2.4, ("pw_kwiaty", "pw_trawa_ozd")), "L7": ("m", 3.4, ("pw_kwiaty",))}
    n = 0
    for k, (typ, bok, ros) in plan.items():
        if k not in G: continue
        s0, s1 = G[k]
        n += len(pas(S, U, R_, s0 + .4, s1 - .4, typ, bok, przerwy=[((s0 + s1) / 2, .55)] if s1 - s0 > 9 else (), brzeg=ros))
    return n
