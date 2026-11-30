"""OBÓZ — bryły pomocnicze nad kit.Siatka: prostopadłościan ze środka i obrotu, walec z denkami, stożek,
graniastosłup z wielokąta, poduszka z fazą (obicia ławek), bal z korą i ciętymi czołami.

Wszystko w metrach rzeczywistych (przed K = 1,294 — gra mnoży cały obóz przez K, jak P() w generatorze obozu).
Układ: x wschód, y góra, z północ. yaw w stopniach, obrót wokół osi y (od osi x w stronę z).
"""
import math

import numpy as np

from kit import UP, nrm

X = np.array([1., 0., 0.]); Z = np.array([0., 0., 1.])


def osie(yaw):
    a = math.radians(yaw)
    ex = np.array([math.cos(a), 0., math.sin(a)])
    ez = np.array([-math.sin(a), 0., math.cos(a)])
    return ex, ez


def bx(s, g, m, c, size, yaw=0.0, bez=()):
    """Prostopadłościan o środku c i wymiarach size=(sx, sy, sz) w osiach obróconych o yaw."""
    ex, ez = osie(yaw); c = np.asarray(c, float); sx, sy, sz = size
    o = c - ex * sx / 2 - UP * sy / 2 - ez * sz / 2
    s.box(g, m, o, ex, UP, ez, sx, sy, sz, bez=bez)


def bx_dol(s, g, m, c, size, yaw=0.0, bez=()):
    """Jak bx, ale c to środek podstawy (stoi na y = c.y)."""
    c = np.asarray(c, float)
    bx(s, g, m, c + UP * size[1] / 2, size, yaw, bez)


def walec(s, g, m, a, b, r, seg=12, kapsle=True, m_kaps=None):
    a = np.asarray(a, float); b = np.asarray(b, float)
    s.rura(g, m, a, b, r, seg)
    if not kapsle:
        return
    ax = nrm(b - a); p = nrm(np.cross(ax, UP if abs(ax[1]) < .9 else X)); q = np.cross(ax, p)
    for c0, n in ((a, -ax), (b, ax)):
        pts = [c0] + [c0 + (p * math.cos(2 * math.pi * k / seg) + q * math.sin(2 * math.pi * k / seg)) * r for k in range(seg)]
        uv = [(0, 0)] + [(math.cos(2 * math.pi * k / seg) * r, math.sin(2 * math.pi * k / seg) * r) for k in range(seg)]
        idx = []
        for k in range(seg):
            i1, i2 = 1 + k, 1 + (k + 1) % seg
            tri = [0, i1, i2]
            if np.dot(np.cross(pts[i1] - pts[0], pts[i2] - pts[0]), n) < 0:
                tri = [0, i2, i1]
            idx += tri
        s.tri_list(g, m_kaps or m, pts, n, p, uv, None, idx)


def stozek(s, g, m, podstawa, wierzch, r, seg=8):
    a = np.asarray(podstawa, float); b = np.asarray(wierzch, float); ax = nrm(b - a)
    p = nrm(np.cross(ax, UP if abs(ax[1]) < .9 else X)); q = np.cross(ax, p)
    for k in range(seg):
        f0, f1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        d0 = p * math.cos(f0) + q * math.sin(f0); d1 = p * math.cos(f1) + q * math.sin(f1)
        pts = [a + d0 * r, a + d1 * r, b]
        n = nrm(np.cross(pts[1] - pts[0], pts[2] - pts[0]))
        if np.dot(n, d0 + d1) < 0:
            pts = [pts[1], pts[0], pts[2]]; n = -n
        s.tri_list(g, m, pts, n, nrm(pts[1] - pts[0]), [(0, 0), (r, 0), (r / 2, float(np.linalg.norm(b - a)))], None, [0, 1, 2])


def wielokat(s, g, m, pts2, y, gora=True):
    """Płaski wielokąt wypukły (x, z) na wysokości y, wachlarz od środka; gora = normalna w górę."""
    c = np.mean(np.asarray(pts2, float), 0)
    P = [np.array([c[0], y, c[1]])] + [np.array([x, y, z]) for x, z in pts2]
    n = UP if gora else -UP
    idx = []
    for k in range(len(pts2)):
        i1, i2 = 1 + k, 1 + (k + 1) % len(pts2)
        tri = [0, i1, i2]
        if np.dot(np.cross(P[i1] - P[0], P[i2] - P[0]), n) < 0:
            tri = [0, i2, i1]
        idx += tri
    s.tri_list(g, m, P, n, X, [(p[0], p[2]) for p in P], None, idx)


def graniastoslup(s, g, m, pts2, y0, y1, m_gora=None, dno=False):
    """Bryła z wielokąta wypukłego (x, z): boki + wierzch (+ dno)."""
    n = len(pts2); c = np.mean(np.asarray(pts2, float), 0)
    for k in range(n):
        (x0, z0), (x1, z1) = pts2[k], pts2[(k + 1) % n]
        a = np.array([x0, y0, z0]); b = np.array([x1, y0, z1])
        mid = (a + b) / 2; kier = nrm(np.array([mid[0] - c[0], 0, mid[2] - c[1]]))
        s.quad(g, m, a, b, b + UP * (y1 - y0), a + UP * (y1 - y0), kier=kier)
    wielokat(s, g, m_gora or m, pts2, y1, True)
    if dno:
        wielokat(s, g, m, pts2, y0, False)


def poduszka(s, g, m, c_dol, size, yaw=0.0, faza=.03):
    """Obicie (skóra/materiał): prostopadłościan z fazą górnych krawędzi; c_dol = środek spodu."""
    ex, ez = osie(yaw); c = np.asarray(c_dol, float); sx, sy, sz = size; f = min(faza, sx / 3, sz / 3, sy / 2)
    def P(u, v, h): return c + ex * u + ez * v + UP * h
    hx, hz = sx / 2, sz / 2
    dol = [P(-hx, -hz, 0), P(hx, -hz, 0), P(hx, hz, 0), P(-hx, hz, 0)]
    sr = [P(-hx, -hz, sy - f), P(hx, -hz, sy - f), P(hx, hz, sy - f), P(-hx, hz, sy - f)]
    gr = [P(-hx + f, -hz + f, sy), P(hx - f, -hz + f, sy), P(hx - f, hz - f, sy), P(-hx + f, hz - f, sy)]
    cen = c + UP * (sy / 2)
    for i in range(4):
        j = (i + 1) % 4
        mid = (dol[i] + dol[j]) / 2; kier = nrm(mid - c); kier[1] = 0
        s.quad(g, m, dol[i], dol[j], sr[j], sr[i], kier=nrm(kier))
        mid2 = (sr[i] + sr[j] + gr[i] + gr[j]) / 4
        s.quad(g, m, sr[i], sr[j], gr[j], gr[i], kier=nrm(mid2 - cen))
    s.quad(g, m, gr[0], gr[1], gr[2], gr[3], kier=UP)


def bal(s, g, a, b, r, seg=14, m="bal_kora", m_czolo="bal_ciety"):
    """Okrągły bal z korą, czoła cięte (słoje)."""
    walec(s, g, m, a, b, r, seg, kapsle=True, m_kaps=m_czolo)


def obrot(p, yaw, c=(0, 0, 0)):
    ex, ez = osie(yaw); p = np.asarray(p, float)
    return np.asarray(c, float) + ex * p[0] + UP * p[1] + ez * p[2]


# =====================================================================================================================
# 1.12 (właściciel: „są niby jak gruszki, ale nie wygląda jak gruszki … musi być premium”): bryły obrotowe ze skóry ze
# szwami, torusy (opony, kółka, obręcze), linki z ugięciem.
# =====================================================================================================================
def _baza(os_):
    ax = nrm(np.asarray(os_, float)); p = nrm(np.cross(ax, UP if abs(ax[1]) < .9 else X)); q = np.cross(ax, p)
    return ax, p, q


def obrotowa(s, g, m, c, profil, seg=20, os_=UP):
    """Bryła obrotowa: profil = [(r, h), ...] od dołu do góry wzdłuż osi os_ przez punkt c; r = 0 zamyka biegun.
    Normalne gładkie z pochylenia profilu, UV w metrach (u po obwodzie największego promienia, v po łuku profilu)."""
    c = np.asarray(c, float); ax, p, q = _baza(os_)
    pr = [(float(r), float(h)) for r, h in profil]; n = len(pr)
    rmax = max(r for r, _ in pr) or 1e-3
    luk = [0.0]
    for k in range(1, n):
        luk.append(luk[-1] + math.hypot(pr[k][0] - pr[k - 1][0], pr[k][1] - pr[k - 1][1]))
    nrm2 = []
    for k in range(n):
        a, b = pr[max(0, k - 1)], pr[min(n - 1, k + 1)]
        dr, dh = b[0] - a[0], b[1] - a[1]; L = math.hypot(dr, dh) or 1.0
        nrm2.append((dh / L, -dr / L))
    for k in range(n - 1):
        (r0, h0), (r1, h1) = pr[k], pr[k + 1]
        if r0 < 1e-6 and r1 < 1e-6:
            continue
        for j in range(seg):
            f0, f1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
            d0 = p * math.cos(f0) + q * math.sin(f0); d1 = p * math.cos(f1) + q * math.sin(f1)
            pts = [c + d0 * r0 + ax * h0, c + d1 * r0 + ax * h0, c + d1 * r1 + ax * h1, c + d0 * r1 + ax * h1]
            ns = [nrm(d0 * nrm2[k][0] + ax * nrm2[k][1]), nrm(d1 * nrm2[k][0] + ax * nrm2[k][1]),
                  nrm(d1 * nrm2[k + 1][0] + ax * nrm2[k + 1][1]), nrm(d0 * nrm2[k + 1][0] + ax * nrm2[k + 1][1])]
            t0 = -p * math.sin(f0) + q * math.cos(f0); t1 = -p * math.sin(f1) + q * math.cos(f1)
            u0, u1 = j / seg * 2 * math.pi * rmax, (j + 1) / seg * 2 * math.pi * rmax
            uv = [(u0, luk[k]), (u1, luk[k]), (u1, luk[k + 1]), (u0, luk[k + 1])]
            sr = (d0 + d1) * .5
            if r0 < 1e-6:
                idx, uz = [0, 2, 3], None
            elif r1 < 1e-6:
                idx = [0, 1, 2]
            else:
                idx = [0, 1, 2, 0, 2, 3]
            # zewnętrzna strona: normalna trójkąta zgodna z normalną gładką
            a_, b_, c_ = pts[idx[0]], pts[idx[1]], pts[idx[2]]
            if np.dot(np.cross(b_ - a_, c_ - a_), ns[idx[0]] + ns[idx[1]] + ns[idx[2]]) < 0:
                idx = [idx[i] for i in (0, 2, 1)] + ([idx[i] for i in (3, 5, 4)] if len(idx) == 6 else [])
            s.tri_list(g, m, pts, ns, [t0, t1, t1, t0], uv, None, idx)


def szwy(s, g, m, c, profil, ile=6, r_szwu=.004, os_=UP, faza=0.0, odstep=.002):
    """Szwy panelu wzdłuż południków bryły obrotowej (lamówka ze skóry): ile pasków co 360/ile stopni."""
    c = np.asarray(c, float); ax, p, q = _baza(os_)
    for i in range(ile):
        f = 2 * math.pi * i / ile + faza; d = p * math.cos(f) + q * math.sin(f)
        pts = [c + d * (r + odstep) + ax * h for r, h in profil if r > .01]
        for a, b in zip(pts, pts[1:]):
            s.rura(g, m, a, b, r_szwu, 4)


def torus(s, g, m, c, R, r, seg=20, seg2=8, os_=UP, profil=None):
    """Torus wokół osi os_ (opona, obręcz, kółko). profil: opcjonalny przekrój [(dr, dh)] zamiast okręgu (bieżnik)."""
    c = np.asarray(c, float); ax, p, q = _baza(os_)
    prz = profil or [(r * math.cos(2 * math.pi * k / seg2), r * math.sin(2 * math.pi * k / seg2)) for k in range(seg2)]
    nk = len(prz); obw = 2 * math.pi * R
    for j in range(seg):
        f0, f1 = 2 * math.pi * j / seg, 2 * math.pi * (j + 1) / seg
        d0 = p * math.cos(f0) + q * math.sin(f0); d1 = p * math.cos(f1) + q * math.sin(f1)
        for k in range(nk):
            (a0, b0), (a1, b1) = prz[k], prz[(k + 1) % nk]
            pts = [c + d0 * (R + a0) + ax * b0, c + d1 * (R + a0) + ax * b0, c + d1 * (R + a1) + ax * b1, c + d0 * (R + a1) + ax * b1]
            mid = (pts[0] + pts[1] + pts[2] + pts[3]) / 4
            sr = c + (d0 + d1) * .5 * R * math.cos(math.pi / seg) + ax * (b0 + b1) * .5
            n = nrm(mid - (c + nrm((d0 + d1) * .5) * R))
            idx = [0, 1, 2, 0, 2, 3]
            if np.dot(np.cross(pts[1] - pts[0], pts[2] - pts[0]), n) < 0:
                idx = [0, 2, 1, 0, 3, 2]
            ns = [nrm(pp - (c + nrm(dd) * R)) for pp, dd in zip(pts, (d0, d1, d1, d0))]
            u0, u1 = j / seg * obw, (j + 1) / seg * obw
            s.tri_list(g, m, pts, ns, [nrm(d1 - d0)] * 4, [(u0, 0), (u1, 0), (u1, r), (u0, r)], None, idx)


def linka(s, g, m, a, b, r, ugiecie=0.0, n=6, seg=5):
    """Linka / lina z a do b, z ugięciem w dół w środku (m), z n odcinków."""
    a = np.asarray(a, float); b = np.asarray(b, float)
    pts = [a + (b - a) * (k / n) - UP * ugiecie * 4 * (k / n) * (1 - k / n) for k in range(n + 1)]
    for p0, p1 in zip(pts, pts[1:]):
        s.rura(g, m, p0, p1, r, seg)
