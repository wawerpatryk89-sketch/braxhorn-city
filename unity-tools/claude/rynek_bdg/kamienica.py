"""MIASTO R1 — wspólne części kamienic budowanych 1:1 ze zdjęć (9.12.2026; pierwsza: Długa 76, druga: Długa 74).

  • sciana()  — ściana lica (prostokąt albo dowolny kształt, np. ze szczytem) z otworami i z UV2 w układzie mapy zabrudzeń
                fasady (brud.uv), mapa obejmuje lico od u0 do u0 + szer i od chodnika do HB;
  • plyta()   — ściana szczytu jako płyta o grubości (lico, tył, opaska boczna wzdłuż obrysu poza dolną krawędzią);
  • helm()    — hełm na rzucie prostokąta o profilu esowym (barokowy szczyt) z iglicą i kulą;
  • dach()    — dach z połaci (ogolny.dach_kamienica) na obrysie podzielonym na części wypukłe (cięcie równoległe do lica)
                i z wycięciami przy licu (szczyt stojący przed dachem: tam dach zaczyna się za płytą szczytu, bez okapu
                przed szczytem — krawędzie wycięcia nie są okapami).
"""
import math

import numpy as np
from shapely.geometry import Point, Polygon, box
from shapely.geometry.polygon import orient

from kit import UP, nrm
import brud as BR
import detal as D


def sciana(F, mat, v0, v1, otwory=(), u0=0.0, u1=None, mapa=(0.0, None, 14.0), ksztalt=None):
    """mapa = (u początku lica, szerokość lica, HB) — UV2 = brud.uv(u − u_pocz, v, szerokość, HB)."""
    ua, szer, HB = mapa; szer = szer or F.L
    W = ksztalt if ksztalt is not None else box(u0, v0, F.L if u1 is None else u1, v1)
    for q in otwory: W = W.difference(q)
    F.tri(mat, W, uv1=lambda u, v: BR.uv(u - ua, v, szer, HB))


def plyta(F, mat, poly, grubosc, mat_tyl=None, v_dol=None):
    """Płyta w płaszczyźnie lica: przód w = 0 (bez otworów — przód rysuje sciana()), tył w = −grubosc, opaska boczna wzdłuż
    obrysu z pominięciem odcinków leżących na v_dol (tam płyta stoi na murze)."""
    S, g = F.S, F.g
    Bk = poly
    F.tri(mat_tyl or mat, Bk, -grubosc, kier=-1.0)
    q = orient(poly, 1.0); pts = list(q.exterior.coords)
    for (u0, v0), (u1, v1) in zip(pts, pts[1:]):
        if v_dol is not None and abs(v0 - v_dol) < 1e-3 and abs(v1 - v_dol) < 1e-3: continue
        if math.hypot(u1 - u0, v1 - v0) < 1e-6: continue
        a, b = F.P(u0, v0, 0), F.P(u1, v1, 0)
        S.quad(g, mat, a, b, b - F.n * grubosc, a - F.n * grubosc, kier=nrm(F.t * (v1 - v0) - UP * (u1 - u0)))


def helm(S, g, mat, srodek, e1, e2, rx, rz, v0, profil, iglica=(1.0, .05)):
    """Hełm: przekroje prostokątne (pół-szerokości rx·f, rz·f) na wysokościach v0 + h; profil = [(h, f), ...] od dołu.
    iglica = (wysokość nad ostatnim przekrojem, promień u dołu), z kulą w 1/3 wysokości."""
    pierscienie = []
    for h, f in profil:
        c = srodek + UP * (v0 + h)
        pierscienie.append([c + e1 * sx * rx * f + e2 * sz * rz * f for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for A, B in zip(pierscienie, pierscienie[1:]):
        for k in range(4):
            a, b, c2, d = A[k], A[(k + 1) % 4], B[(k + 1) % 4], B[k]
            m = (a + b) / 2 - (srodek + UP * float(np.dot((a + b) / 2, UP)))
            S.quad(g, mat, a, b, c2, d, kier=nrm(m + UP * .3))
    top = pierscienie[-1]; cg = sum(top) / 4
    S.quad(g, mat, top[0], top[1], top[2], top[3], kier=UP)
    hi, r0 = iglica
    S.rura(g, mat, cg, cg + UP * hi, r0 * .6, seg=8)
    kula = cg + UP * hi * .33
    for k in range(6):                                                  # kula z pierścieni
        a0, a1 = math.pi * (k / 6 - .5), math.pi * ((k + 1) / 6 - .5)
        S.rura(g, mat, kula + UP * math.sin(a0) * r0 * 2.2, kula + UP * math.sin(a1) * r0 * 2.2, r0 * 2.2 * max(.2, math.cos((a0 + a1) / 2)), seg=10)


def dach(S, G, P, F, inne, y_okap, mat, tynk, w_ciecia=None, wycinki=(), spadek=35.0, kal_max=6.0):
    """y_okap — wysokość okapu przy licu (wierzch gzymsu); połać przy licu wyżej o 0,35·tg(spadek). w_ciecia — głębokość
    (albo lista głębokości) cięć równoległych do lica: każdy pas obrysu ma być wypukły, inaczej połać z krótkiej skośnej
    krawędzi wnęki przedłużona przez resztę obrysu schodzi metry w dół (Długa 74, 9.12).
    wycinki — prostokąty (u0, u1, głębokość) przy licu: dach tam zaczyna się za płytą szczytu (bez okapu)."""
    import ogolny

    def _sw(u, w): p = F.o + F.t * u + F.n * w; return (float(p[0]), float(p[2]))
    Q0 = P
    for u0, u1, gl in wycinki:
        Q0 = Q0.difference(Polygon([_sw(u0, 5), _sw(u1, 5), _sw(u1, -gl), _sw(u0, -gl)]))
    czesci = [Q0]
    if w_ciecia is not None:                                          # jedna linia cięcia albo kilka (pasy między nimi)
        granice = [40.0] + sorted(np.atleast_1d(w_ciecia).tolist(), reverse=True) + [-80.0]
        czesci = [Q0.intersection(Polygon([_sw(-60, a), _sw(80, a), _sw(80, b), _sw(-60, b)])) for a, b in zip(granice, granice[1:])]
    y_dach = y_okap + .35 * math.tan(math.radians(spadek))
    for czesc in czesci:
        for Qc in getattr(czesc, "geoms", [czesc]):
            if Qc.is_empty or Qc.geom_type != "Polygon" or Qc.area < 4: continue
            Q = orient(Qc.simplify(.01), 1.0); pts = list(Q.exterior.coords)[:-1]; wolne = []
            for i in range(len(pts)):
                a = np.array(pts[i]); b = np.array(pts[(i + 1) % len(pts)]); e = b - a; L_ = np.linalg.norm(e)
                m = (a + b) / 2; na = np.array([e[1], -e[0]]) / max(L_, 1e-9)
                zew = Point(*(m + na * .3))
                w_m = float(np.dot(np.array([m[0], 0, m[1]]) - F.o, F.n)); u_m = float(np.dot(np.array([m[0], 0, m[1]]) - F.o, F.t))
                przy_szczycie = any(u0 - .05 <= u_m <= u1 + .05 and -gl - .05 <= w_m <= -.02 for u0, u1, gl in wycinki)
                wolne.append(not (P.buffer(-.01).contains(zew) or przy_szczycie
                                  or (inne is not None and inne.buffer(.4).contains(Point(*m)))))
            if czesc is not czesci[0] and sum(wolne) > 1:
                # tylne pasy (oficyny, skrzydła): dach pulpitowy od najdłuższej wolnej krawędzi — przy kilku krótkich
                # krawędziach wnęk połacie z ich przedłużeń schodziły do 9 m (Długa 74, 9.12); reszta krawędzi = ściany szczytowe
                dl = [np.linalg.norm(np.array(pts[(i + 1) % len(pts)]) - np.array(pts[i])) if wolne[i] else -1 for i in range(len(pts))]
                k = int(np.argmax(dl)); wolne = [i == k for i in range(len(pts))]
            ogolny.dach_kamienica(S, G, Q, wolne, y_dach, mat, spadek, tynk, kal_max=kal_max, ulica=None, kominy=True)


def lico_z_punktow(S, g, F_ref, a, b):
    """Lico kamienicy z dwóch punktów krawędzi frontu (u, w) w układzie lica odniesienia F_ref (Długa: D74.lico) — dla kamienic
    za zakrętem ulicy (Długa 66 i dalej: lico obrócone o kilka stopni). u nowego lica = 0 w punkcie a, rośnie ku b."""
    from pierzeja_wsch import Lico
    pa = F_ref.P(a[0], 0.0, a[1]); pb = F_ref.P(b[0], 0.0, b[1])
    t = nrm(pb - pa); n = np.array([t[2], 0.0, -t[0]])
    if np.dot(n, F_ref.n) < 0: n = -n
    return Lico(S, g, pa, t, n, float(np.linalg.norm(pb - pa)))
