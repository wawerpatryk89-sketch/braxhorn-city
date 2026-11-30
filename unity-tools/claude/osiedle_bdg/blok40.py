"""MIASTO R1 — blok Marii Skłodowskiej-Curie 40 (30.11): 5 kondygnacji, pomarańczowy z łososiowymi pasami.

Źródła (zdjęcia właściciela, Street View 09–10.2025):
  o15 — szczyt południowy na wprost: tabliczka „40” z kamerą przy zachodnim narożniku, kolumna okien dwudzielnych
        w łososiowym pasie (5,1 m od narożnika), pion 5 balkonów z ceglastymi płycinami w ciemnej ramie (7,0–9,7 m),
        daszek z poliwęglanu nad najwyższym; łososiowy pas pod dachem, przy oknie schodzi do nadproża;
  o16 — narożnik płd.-zach.: ściana zachodnia od narożnika: pole pomarańczowe z oknem trójdzielnym, pas łososiowy
        z oknem kuchni (półokrągłe zakończenia: język pod oknem 5. kondygnacji, czapka nad oknem 4., dół pod oknem
        parteru), wąskie pole pomarańczowe, wnęka klatki cała łososiowa z oknami co pół kondygnacji, i lustrzanie;
        rura spustowa przy narożniku, cokół łososiowy;
  o18 — ściana zachodnia z daleka (zza garaży): ten sam układ, między klatkami dwa okna trójdzielne, kominy nad klatkami.
Mapa OSM: obrys 49,6 × 10,5 m, 5 kondygnacji, w zachodniej ścianie trzy WNĘKI klatek (0,8 m w głąb, 2,45 m szerokie).
Wymiary okien i pasów z proporcji na zdjęciach (kondygnacja 2,75 m jak w blokach 28–38; pomiar na o15: 2,77 m).

BEZ ZDJĘCIA (do potwierdzenia przez właściciela, nic nie dodane „na oko” ponad powtórzenie tego, co widać):
  ściana wschodnia (od alei Wyszyńskiego) — te same kolory, pas pod dachem i cokół, okna trójdzielne w rytmie pokoi,
  bez balkonów; szczyt północny — lustrzane powtórzenie południowego; drzwi klatek (zasłonięte garażami) — jak
  w blokach 28–38 (IMG_2124).

Układ lokalny jak w blok4: X wzdłuż bloku (0..L), Z w poprzek (0..W), ściana z wnękami klatek = z = 0 (patrzy na −Z).
"""
import math
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Siatka, UP, nrm, trojkaty  # noqa: E402
import blok_32a as B  # noqa: E402
from blok4 import sciana_pola  # noqa: E402

KOND, POZIOM0, N_KOND = 2.75, 0.50, 5
COKOL = 0.60
NADPROZE = 2.40                       # nadproże okien nad podłogą kondygnacji (wszystkie okna mieszkań na jednej linii)
H_POK, W_POK = 1.45, 1.65             # okno trójdzielne pokoju
H_KUCH, W_KUCH = 1.10, 1.30           # okno dwudzielne w łososiowym pasie (kuchnia; takie samo w szczycie)
H_KL, W_KL = 1.10, 1.00               # okno klatki, jedno skrzydło, co pół kondygnacji
GLOWA5 = POZIOM0 + (N_KOND - 1) * KOND + NADPROZE          # 13,90 — nadproże ostatniej kondygnacji
PAS_GORA = GLOWA5 + .20               # od tej wysokości łososiowy pas pod dachem
ATTYKA = GLOWA5 + 1.10                # 15,00
DACH = ATTYKA - .30
KL_W, KL_GL = 2.45, 0.80              # wnęka klatki (OSM)
D_KUCH, D_POK = 3.27, 6.60            # osie okien od osi klatki (o18 przeliczone rzutem przez 3 punkty z OSM)
LUK = 0.62                            # wysokość półokrągłych zakończeń pasa (o15: 0,66 przy szerokości pasa 1,46)
SZ_OKNO, SZ_BALKON = 5.08, (7.03, 9.72)        # szczyt: oś kolumny okien i płyta balkonu, metry od narożnika zachodniego
SZ_DRZWI, SZ_OKNO_B = (7.37, 8.20), (8.28, 9.20)
POM, LOS, COK = "b40_pomarancz", "b40_losos", "b40_cokol"
SLUPKI = {"pok": (.25, .75), "kuch": (.45,), "szcz": (.35,), "bok": (.5,)}       # podział skrzydeł (ułamek szerokości)
PROG, DRZWI_W, DRZWI_H = 0.12, 1.00, 2.10


def fl(k):
    return POZIOM0 + k * KOND


def luk_pole(g, o, t, ua, ub, va, vb, kier, uv1=None, seg=12):
    """Pole (ua..ub, va..vb): łososiowa półelipsa na pomarańczowym tle. kier = +1 wypukła w górę (podstawa na va),
    −1 w dół (podstawa na vb). Jedna płaszczyzna, trójkąty stykają się krawędziami — nic się nie nakłada."""
    S = B.S; n = nrm(np.cross(UP, t))
    uc, ra, rb = (ua + ub) / 2, (ub - ua) / 2, vb - va
    vbase, vfar = (va, vb) if kier > 0 else (vb, va)
    luk = [(uc + ra * math.cos(f), vbase + kier * rb * math.sin(f)) for f in np.linspace(0, math.pi, seg + 1)]
    luk[0] = (ub, vbase); luk[-1] = (ua, vbase); luk[seg // 2] = (uc, vfar)

    def tr(mat, tris):
        p2 = [p for tri in tris for p in tri]
        P3 = [o + t * u + UP * v for u, v in p2]; idx = []
        for i in range(0, len(P3), 3):
            a, b, c = P3[i:i + 3]
            idx += [i, i + 1, i + 2] if np.dot(np.cross(b - a, c - a), n) > 0 else [i, i + 2, i + 1]
        S.tri_list(g, mat, P3, n, t, [(u - ua, v - va) for u, v in p2], [(u / uv1[0], v / uv1[1]) for u, v in p2] if uv1 else None, idx)
    tr(LOS, [((uc, vbase), luk[i], luk[i + 1]) for i in range(seg)])
    tr(POM, [((ub, vfar), luk[i], luk[i + 1]) for i in range(seg // 2)] + [((ua, vfar), luk[i], luk[i + 1]) for i in range(seg // 2, seg)])


def pas_okienny(ua, ub):
    """Łososiowy pas kolumny okien (o15, o16): półokrągły dół pod oknem parteru, ciągły do nadproża 4. kondygnacji,
    czapka, przerwa pomarańczowa, język pod oknem 5. kondygnacji, wyżej łączy się z pasem pod dachem."""
    p0 = fl(0) + NADPROZE - H_KUCH; g3 = fl(N_KOND - 2) + NADPROZE + B.OPASKA; p4 = fl(N_KOND - 1) + NADPROZE - H_KUCH
    pola = [(ua, ub, 0, COKOL, COK), (ua, ub, COKOL, p0 - LUK, POM), (ua, ub, p0, g3, LOS), (ua, ub, g3 + LUK, p4 - LUK, POM), (ua, ub, p4, ATTYKA, LOS)]
    return pola, [(ua, ub, p0 - LUK, p0, -1), (ua, ub, g3, g3 + LUK, 1), (ua, ub, p4 - LUK, p4, -1)]


def sciana_kolor(g, o, t, Lw, okna, pasy=()):
    """Ściana: cokół, pomarańcz, pas łososiowy pod dachem; pasy = [(ua, ub)] łososiowe kolumny okien."""
    S = B.S; pola, luki = [], []
    gr = sorted({0.0, Lw} | {x for p in pasy for x in p})
    for a, b in zip(gr, gr[1:]):
        if b - a < 1e-6: continue
        if any(abs(a - p[0]) < 1e-6 and abs(b - p[1]) < 1e-6 for p in pasy):
            pp, ll = pas_okienny(a, b); pola += pp; luki += ll
        else:
            pola += [(a, b, 0, COKOL, COK), (a, b, COKOL, PAS_GORA, POM), (a, b, PAS_GORA, ATTYKA, LOS)]
    sciana_pola(g, o, t, Lw, ATTYKA, okna, pola, uv1=(Lw, ATTYKA))
    for l in luki: luk_pole(g, o, t, *l, uv1=(Lw, ATTYKA))
    n = nrm(np.cross(UP, t)); P = lambda u, v, d=0.0: o + t * u + UP * v - n * d
    for (u0, u1, v0, v1, rodzaj, _k) in okna:                # słupki między skrzydłami (białe PCV, w licu ościeżnicy)
        for f in SLUPKI.get(rodzaj, ()):
            us = u0 + (u1 - u0) * f
            S.quad(g, "pcv", P(us - .05, v0 + B.RAMA, B.GL_OSC), P(us + .05, v0 + B.RAMA, B.GL_OSC), P(us + .05, v1 - B.RAMA, B.GL_OSC),
                   P(us - .05, v1 - B.RAMA, B.GL_OSC), t=t, kier=n)


def okno_m(uc, w, h, k, rodzaj):
    return (uc - w / 2, uc + w / 2, fl(k) + NADPROZE - h, fl(k) + NADPROZE, rodzaj, k)


def zachodnia(L, kl_c, rury):
    """Ściana z wnękami klatek (z = 0)."""
    S = B.S; g = "front"; o0 = np.zeros(3); t = np.array([1., 0, 0]); n = np.array([0., 0, -1.])
    okna, pasy = [], []
    for c in kl_c:
        for s in (-1, 1):
            pasy.append((c + s * D_KUCH - W_KUCH / 2 - B.OPASKA, c + s * D_KUCH + W_KUCH / 2 + B.OPASKA))
            for k in range(N_KOND):
                okna.append(okno_m(c + s * D_KUCH, W_KUCH, H_KUCH, k, "kuch")); okna.append(okno_m(c + s * D_POK, W_POK, H_POK, k, "pok"))
    gr = [0.0] + [x for c in kl_c for x in (c - KL_W / 2, c + KL_W / 2)] + [L]
    for a, b in zip(gr[0::2], gr[1::2]):                     # płaskie odcinki między wnękami
        ok = [(u0 - a, u1 - a, v0, v1, r, k) for (u0, u1, v0, v1, r, k) in okna if a < u0 and u1 < b]
        sciana_kolor(g, o0 + t * a, t, b - a, ok, [(p0 - a, p1 - a) for (p0, p1) in pasy if a < p0 and p1 < b])
    for c in kl_c: wneka(g, o0, t, n, c)
    # rura spustowa przy narożniku południowym (o16: szara, na ścianie zachodniej tuż przy narożniku)
    for u in rury:
        S.rura(g, "obrobka", o0 + t * u + n * .09 + UP * .25, o0 + t * u + n * .09 + UP * (ATTYKA - .12), .055, seg=8)
    return okna


def wneka(g, o0, t, n, c):
    """Wnęka klatki (OSM 0,8 × 2,45 m; o16, o18): cała łososiowa do dachu, okna co pół kondygnacji, drzwi na dole."""
    S = B.S; a, b = c - KL_W / 2, c + KL_W / 2; ob = o0 + t * a - n * KL_GL
    for (u, kk) in ((a, t), (b, -t)):                         # boki wnęki
        for (v0, v1, m) in ((0, COKOL, COK), (COKOL, ATTYKA, LOS)):
            S.quad(g, m, o0 + t * u + UP * v0, o0 + t * u - n * KL_GL + UP * v0, o0 + t * u - n * KL_GL + UP * v1, o0 + t * u + UP * v1, kier=kk)
    S.quad(g, "obrobka", o0 + t * a + UP * (ATTYKA - .07), o0 + t * b + UP * (ATTYKA - .07), o0 + t * b - n * KL_GL + UP * (ATTYKA - .07),
           o0 + t * a - n * KL_GL + UP * (ATTYKA - .07), kier=-UP)                                              # podbitka okapu nad wnęką
    okna = [(KL_W / 2 - W_KL / 2, KL_W / 2 + W_KL / 2, fl(k) + .05, fl(k) + .05 + H_KL, "klatka", k) for k in range(1, N_KOND)]
    d0, d1 = KL_W / 2 - DRZWI_W / 2, KL_W / 2 + DRZWI_W / 2; top = PROG + DRZWI_H
    dz = [(u0 - B.OPASKA, u1 + B.OPASKA, v0, v1 + B.OPASKA) for (u0, u1, v0, v1, *_r) in okna] + [(d0, d1, PROG, top)]
    S.sciana(g, COK, ob, t, KL_W, COKOL, [(d0, d1, PROG, COKOL)])
    S.sciana(g, LOS, ob + UP * COKOL, t, KL_W, ATTYKA - COKOL, [(u0, u1, max(0., v0 - COKOL), v1 - COKOL) for (u0, u1, v0, v1) in dz])
    Q = lambda u, v, d=0.0: ob + t * u + UP * v - n * d
    for (u0, u1, v0, v1, r, k) in okna:
        for aa, bb, cc, dd in (((u0 - B.OPASKA, v0), (u0, v0), (u0, v1 + B.OPASKA), (u0 - B.OPASKA, v1 + B.OPASKA)),
                               ((u1, v0), (u1 + B.OPASKA, v0), (u1 + B.OPASKA, v1 + B.OPASKA), (u1, v1 + B.OPASKA)),
                               ((u0, v1), (u1, v1), (u1, v1 + B.OPASKA), (u0, v1 + B.OPASKA))):
            S.quad(g, "opaska", Q(*aa), Q(*bb), Q(*cc), Q(*dd), t=t, kier=n)
        B.okno(g, ob, t, n, u0, u1, v0, v1, r, k)
    # drzwi (BEZ ZDJĘCIA — zasłonięte garażami; jak w blokach 28–38, IMG_2124): we wnęce 0,25 m, brązowe z szybką, próg
    for (pa, pb, kk) in (((d0, PROG), (d0, top), t), ((d1, top), (d1, PROG), -t)):
        S.quad(g, LOS, Q(*pa, 0), Q(*pb, 0), Q(*pb, .25), Q(*pa, .25), kier=kk)
    S.quad(g, LOS, Q(d0, top, 0), Q(d0, top, .25), Q(d1, top, .25), Q(d1, top, 0), kier=-UP)
    S.quad(g, "drzwi_braz", Q(d0, PROG, .25), Q(d1, PROG, .25), Q(d1, top, .25), Q(d0, top, .25), t=t, kier=n)
    S.quad(g, "szyba_drzwi", Q(d0 + .22, PROG + 1.25, .24), Q(d1 - .22, PROG + 1.25, .24), Q(d1 - .22, top - .2, .24), Q(d0 + .22, top - .2, .24), t=t, kier=n)
    S.box(g, "stal", Q(d1 - .16, PROG + 1.0, .25), t, UP, n, .1, .03, .06)
    S.box(g, "beton_schody", Q(KL_W / 2 - .8, -.2, .25), t, UP, n, 1.6, PROG + .2, .25 + KL_GL)
    S.box(g, "lampa", Q(KL_W / 2 - .15, top + .5, 0), t, UP, n, .3, .08, .12)          # o18: jasny punkt pod najniższym oknem klatki
    S.box(g, "domofon", Q(d1 + .15, PROG + 1.1, 0), t, UP, n, .14, .26, .03)


def balkon40(g, o, t, n, u0, u1, flv, daszek=False):
    """Balkon szczytu (o15, o16): jasna płyta 2,7 × 1,1 m, ciemna stalowa rama, 3 ceglaste płyciny od frontu
    (wąska – szeroka – wąska) i po jednej z boków; nad najwyższym daszek z poliwęglanu na łukowych wspornikach."""
    S = B.S; G, Hb, T, sl = 1.10, 1.05, .16, .04
    P = lambda u, v, d=0.0: o + t * u + UP * v - n * d
    S.box(g, "b40_plyta", P(u0, flv - T, 0), t, UP, n, u1 - u0, T, G, bez=("-z",))
    W = u1 - u0; df = -(G - .05)
    slupki = (u0 + .02, u0 + W * .27, u1 - W * .27 - sl, u1 - .02 - sl)
    for uu in slupki: S.box(g, "stal_balustrada", P(uu, flv, df), t, UP, n, sl, Hb, sl)
    for v in (flv + .07, flv + Hb - .04):                                                   # dolna i górna poprzeczka
        S.box(g, "stal_balustrada", P(u0 + .02, v, df), t, UP, n, W - .04, .04, sl)
        for uu in (slupki[0], slupki[3]): S.box(g, "stal_balustrada", P(uu, v, df), t, UP, -n, sl, .04, G - .08)
    v0, v1, dp = flv + .14, flv + Hb - .07, df - sl / 2
    for ua, ub in ((slupki[0] + sl + .02, slupki[1] - .02), (slupki[1] + sl + .02, slupki[2] - .02), (slupki[2] + sl + .02, slupki[3] - .02)):
        for kk in (n, -n):
            S.quad(g, "b40_panel", P(ua, v0, dp), P(ub, v0, dp), P(ub, v1, dp), P(ua, v1, dp), t=t if kk is n else -t, kier=kk)
    for uu in (slupki[0] + sl / 2, slupki[3] + sl / 2):
        a, b = P(uu, v0, -.10), P(uu, v0, df + .04); up_ = UP * (v1 - v0)
        S.quad(g, "b40_panel", a, b, b + up_, a + up_, kier=t); S.quad(g, "b40_panel", b, a, a + up_, b + up_, kier=-t)
    if daszek:
        yd = flv + NADPROZE + .42; seg = 5
        prof = [(1.25 * i / seg, .34 * (i / seg) ** 2) for i in range(seg + 1)]            # wysięg, opad (łuk w dół)
        for (d0_, h0), (d1_, h1) in zip(prof, prof[1:]):
            for kk in (UP, -UP):
                S.quad(g, "b40_poliweglan", P(u0 - .05, yd - h0, -d0_), P(u1 + .05, yd - h0, -d0_), P(u1 + .05, yd - h1, -d1_), P(u0 - .05, yd - h1, -d1_), kier=kk)
            for uu in (u0 - .05, u0 + W * .33, u1 - W * .33, u1 + .05):
                S.rura(g, "stal_balustrada", P(uu, yd - h0 - .03, -d0_), P(uu, yd - h1 - .03, -d1_), .016, seg=6)


def szczyt(g, o, t, W, lustro, tabliczka):
    """Szczyt wg o15. Odległości liczone od narożnika zachodniego; lustro = True, gdy początek ściany jest po wschodniej."""
    S = B.S; n = nrm(np.cross(UP, t))
    U = (lambda a, b: (W - b, W - a)) if lustro else (lambda a, b: (a, b))
    okna = []
    for k in range(N_KOND):
        u0, u1 = U(SZ_OKNO - W_KUCH / 2, SZ_OKNO + W_KUCH / 2); okna.append((u0, u1, fl(k) + NADPROZE - H_KUCH, fl(k) + NADPROZE, "szcz", k))
        u0, u1 = U(*SZ_DRZWI); okna.append((u0, u1, fl(k) + .05, fl(k) + NADPROZE, "drzwi", k))
        u0, u1 = U(*SZ_OKNO_B); okna.append((u0, u1, fl(k) + NADPROZE - H_POK, fl(k) + NADPROZE, "bok", k))
    pas = U(SZ_OKNO - W_KUCH / 2 - B.OPASKA, SZ_OKNO + W_KUCH / 2 + B.OPASKA)
    sciana_kolor(g, o, t, W, okna, [pas])
    b0, b1 = U(*SZ_BALKON)
    for k in range(N_KOND): balkon40(g, o, t, n, b0, b1, fl(k), daszek=(k == N_KOND - 1))
    if tabliczka:                                             # o15: niebieska tabliczka „40” 0,3–0,75 m od narożnika, kamera nad nią
        u0, u1 = U(.30, .75); P = lambda u, v, d=0.0: o + t * u + UP * v - n * d
        S.quad(g, "b40_tabliczka", P(u0, 2.42, -.025), P(u1, 2.42, -.025), P(u1, 3.0, -.025), P(u0, 3.0, -.025), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
        S.box(g, "stal", P(u0, 2.42, -.02), t, UP, n, u1 - u0, .58, .02, bez=("+z",))
        uc = (u0 + u1) / 2
        S.box(g, "pcv", P(uc - .04, 3.22, 0), t, UP, n, .08, .08, .16); S.box(g, "pcv", P(uc - .05, 3.12, -.14), t, UP, n, .10, .10, .22)
    return okna


def wschodnia(L, W, kl_c):
    """BEZ ZDJĘCIA: te same kolory i pas pod dachem, okna trójdzielne w rytmie pokoi (4 na klatkę), bez balkonów."""
    o = np.array([L, 0., W]); t = np.array([-1., 0, 0]); okna = []
    for c in kl_c:
        for dx in (-6.2, -2.07, 2.07, 6.2):
            for k in range(N_KOND): okna.append(okno_m(L - (c + dx), W_POK, H_POK, k, "pok"))
    sciana_kolor("tyl", o, t, L, okna)
    return okna


def dach(L, W, kl_c):
    S = B.S; g = "dach"
    S.quad(g, "papa", np.array([0., DACH, 0]), np.array([0., DACH, W]), np.array([L, DACH, W]), np.array([L, DACH, 0]), kier=UP)
    for (xa, za), (xb, zb) in zip([(0, 0), (0, W), (L, W), (L, 0)], [(0, W), (L, W), (L, 0), (0, 0)]):
        a = np.array([xa, ATTYKA, za]); b = np.array([xb, ATTYKA, zb]); tt = nrm(b - a); nn = np.cross(tt, UP)
        S.box(g, "b40_okap", a - tt * .10 + nn * .10 - UP * .08, tt, UP, -nn, float(np.linalg.norm(b - a)) + .20, .10, .40)   # o15/o16: jasny okap wysunięty przed lico
        S.quad(g, "b40_cokol", a - nn * .30, b - nn * .30, b - nn * .30 - UP * (ATTYKA - DACH), a - nn * .30 - UP * (ATTYKA - DACH), kier=-nn)   # wewnętrzna strona attyki
    X = np.array([1., 0, 0]); Z = np.array([0., 0, 1])
    for c in kl_c:                                            # o18: kominy nad klatkami (dwa na klatkę), satelita: przy zachodniej krawędzi
        for dx, z in ((1.0, W * .30), (-2.1, W * .34)):
            x = c + dx
            S.box(g, "komin", np.array([x - .4, DACH, z - .3]), X, UP, Z, .8, 1.15, .6)
            S.box(g, "obrobka", np.array([x - .46, DACH + 1.15, z - .36]), X, UP, Z, .92, .05, .72)


def zbuduj(L, W, kl_c, poludnie_przy_L=True):
    """kl_c — osie wnęk klatek wzdłuż X (z obrysu OSM). Zwraca (siatka, liczba okien)."""
    stare = (B.POZIOM0, B.KOND, B.S, B.okno_nr[0])
    B.POZIOM0, B.KOND = POZIOM0, KOND
    B.S = Siatka(); B.okno_nr[0] = 0
    try:
        zachodnia(L, kl_c, [L - .28] if poludnie_przy_L else [.28]); wschodnia(L, W, kl_c)
        # szczyt przy x = L: początek ściany w narożniku zachodnim; przy x = 0: w narożniku wschodnim (lustro)
        szczyt("szczyt_E", np.array([L, 0., 0]), np.array([0., 0, 1.]), W, False, poludnie_przy_L)
        szczyt("szczyt_W", np.array([0., 0., W]), np.array([0., 0, -1.]), W, True, not poludnie_przy_L)
        dach(L, W, kl_c)
        S = B.S; okien = B.okno_nr[0]
        for (g, m) in [k for k in S.cz if k[1] == "opaska"]:     # ościeża i opaski okien: białe (o15, o16), nie szare jak w 32A
            S.cz[(g, "b40_opaska")] = S.cz.pop((g, m))
    finally:
        B.POZIOM0, B.KOND, B.S, B.okno_nr[0] = stare
    return S, okien


if __name__ == "__main__":
    from kit import zapisz_glb
    S, n = zbuduj(49.57, 10.46, [8.16, 24.44, 41.07])
    out = Path(sys.argv[1] if len(sys.argv) > 1 else "."); out.mkdir(parents=True, exist_ok=True)
    zapisz_glb(S, out / "blok40.glb")
    print("trojkatow", trojkaty(S), "okien", n, sorted({m for _, m in S.dane()}))
