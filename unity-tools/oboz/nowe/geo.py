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
