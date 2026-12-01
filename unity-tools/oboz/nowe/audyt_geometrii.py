"""OBÓZ — audyt geometrii nowych części „po milimetrze” (właściciel 1.12, 20:51: „sprawdzasz wszystko po milimetrze”).

Liczy z tych samych trójkątów, które czyta gra (CZESCI_GRY z oboz_nowe.py):
  1. MIGOTANIE: dwie powierzchnie zwrócone w tę samą stronę, w odstępie < 2 mm (po K: < 2,6 mm świata), nakładające
     się na ≥ 1 cm² — z dystansu w 24-bitowym buforze głębi telefonu migoczą. Liczy się każda para różnych siatek
     (inna grupa albo materiał) i para z tej samej siatki o różnym materiale tekstury (UV) — tu: ta sama siatka też,
     bo nakładające się deski tego samego materiału mają różne UV i też migoczą.
  2. NAPISY: każdy napis leży na powierzchni (deska, baner, fartuch, płótno) — w odległości ≤ 2 cm od trójkąta
     zwróconego w stronę widza; nic nie wisi w powietrzu.
Wynik: lista problemów; pusty = czysto. Użycie: python3 audyt_geometrii.py [część ...]
"""
import math
import sys
from collections import defaultdict
from pathlib import Path

import numpy as np
from shapely.geometry import Polygon

sys.path.insert(0, str(Path(__file__).resolve().parent))
import oboz_nowe as on  # noqa: E402
from kit import Siatka  # noqa: E402

PROG_MM = 2.0          # odstęp płaszczyzn uznany za współpłaszczyznowy (mm przed K)
POLE_CM2 = 1.0         # minimalna wspólna powierzchnia


def trojkaty(s):
    """[(źródło, materiał, v0, v1, v2, normalna)] — źródło = pełna nazwa grupy."""
    out = []
    for (g, m), c in s.dane().items():
        v = np.asarray(c["v"], float); idx = c["i"]
        for k in range(0, len(idx), 3):
            a, b, cc = v[idx[k]], v[idx[k + 1]], v[idx[k + 2]]
            n = np.cross(b - a, cc - a); L = np.linalg.norm(n)
            if L < 1e-10:
                continue
            out.append((g, m, a, b, cc, n / L))
    return out


def _baza(n):
    t = np.cross(n, [0, 1, 0]) if abs(n[1]) < .9 else np.cross(n, [1, 0, 0])
    t /= np.linalg.norm(t); b = np.cross(n, t)
    return t, b


def migotanie(tr):
    """Pary trójkątów tej samej orientacji, w odstępie < PROG_MM, nakładające się — tylko z różnych brył
    (inna grupa lub materiał) albo różnych brył tej samej grupy (rozpoznanie po rozłącznych wierzchołkach)."""
    kosz = defaultdict(list)
    for i, (g, m, a, b, c, n) in enumerate(tr):
        if n[1] < -.9 and max(a[1], b[1], c[1]) < .3:
            continue                    # spody leżące na gruncie / posadzce (do 30 cm) — nikt nie patrzy od spodu
        nk = tuple(np.round(n, 2))
        d = float(np.dot(n, a))
        kosz[(nk, int(math.floor(d * 1000 / PROG_MM)))].append(i)
    problemy = {}
    for (nk, dk), lista in kosz.items():
        kandydaci = lista + kosz.get((nk, dk + 1), [])
        if len(kandydaci) < 2:
            continue
        n = np.array(nk, float); n /= np.linalg.norm(n); t, b = _baza(n)
        poly = {}
        for i in kandydaci:
            _, _, a, bb, c, _ = tr[i]
            P = Polygon([(float(np.dot(p, t)), float(np.dot(p, b))) for p in (a, bb, c)])
            if P.is_valid and P.area > 1e-8:
                poly[i] = P
        ids = sorted(poly)
        for x in range(len(ids)):
            i = ids[x]; gi, mi, ai, bi, ci, _ = tr[i]; di = float(np.dot(n, ai))
            for y in range(x + 1, len(ids)):
                j = ids[y]; gj, mj, aj, bj, cj, _ = tr[j]
                if abs(float(np.dot(n, aj)) - di) * 1000 > PROG_MM:
                    continue
                if gi == gj and mi == mj and _wspolne_wierzcholki((ai, bi, ci), (aj, bj, cj)):
                    continue                                   # sąsiednie trójkąty tej samej ściany
                if not poly[i].intersects(poly[j]):
                    continue
                pole = poly[i].intersection(poly[j]).area * 1e4
                if pole >= POLE_CM2:
                    k = tuple(sorted([(gi, mi), (gj, mj)]))
                    problemy[k] = problemy.get(k, 0) + pole
    return problemy


def _wspolne_wierzcholki(A, B):
    return any(np.allclose(p, q, atol=1e-6) for p in A for q in B)


def napisy_na_powierzchni(tr, akcje):
    """Napis „tylko” leży ≤ 2 cm od trójkąta zwróconego do widza (kierunek z yaw/pochyl jak w Unity)."""
    zle = []
    for a in akcje:
        if not a.get("napis") or a.get("stanowisko") or a.get("punkt"):
            continue
        yaw = math.radians(a.get("yaw", 90) if a.get("tylko") else 90); pit = math.radians(a.get("pochyl", 0) or 0)
        # Unity: przód TextMesh = obrót * (0, 0, −1); Euler(pochyl, yaw, 0) = Ry(yaw)·Rx(pochyl)
        v = np.array([0, math.sin(pit), -math.cos(pit)])
        widz = np.array([v[0] * math.cos(yaw) + v[2] * math.sin(yaw), v[1], -v[0] * math.sin(yaw) + v[2] * math.cos(yaw)])
        p = np.array(a["pos"], float); ok = False
        for g, m, A, B, C, n in tr:
            if np.dot(n, widz) < .9:
                continue
            d = float(np.dot(n, p - A))
            if abs(d) > .02:
                continue
            q = p - n * d; t, b = _baza(n)
            P = Polygon([(float(np.dot(x, t)), float(np.dot(x, b))) for x in (A, B, C)])
            from shapely.geometry import Point
            if P.buffer(1e-4).contains(Point(float(np.dot(q, t)), float(np.dot(q, b)))):
                ok = True; break
        if not ok:
            zle.append(a["id"])
    return zle


def audyt(czesci=None):
    wynik = {}
    for nazwa, fn in on.CZESCI_GRY.items():
        if czesci and nazwa not in czesci:
            continue
        on.PUNKTY = {"modele": [], "akcje": [], "ruchome": []}
        s = Siatka(); fn(s)
        tr = trojkaty(s)
        wynik[nazwa] = {"migotanie": migotanie(tr), "napisy_bez_powierzchni": napisy_na_powierzchni(tr, on.PUNKTY["akcje"]),
                        "trojkaty": len(tr)}
    return wynik


if __name__ == "__main__":
    w = audyt(sys.argv[1:] or ["arena2", "zadania", "arena3", "byk"])
    for nazwa, r in w.items():
        print("==", nazwa, "trójkąty", r["trojkaty"])
        for (a, b), pole in sorted(r["migotanie"].items(), key=lambda kv: -kv[1])[:40]:
            print("  MIGOTANIE %.0f cm²: %s | %s  <->  %s | %s" % (pole, a[0], a[1], b[0], b[1]))
        for i in r["napisy_bez_powierzchni"]:
            print("  NAPIS BEZ POWIERZCHNI:", i)
