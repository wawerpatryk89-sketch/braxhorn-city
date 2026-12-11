"""MIASTO R1 — jezdnie ulic Starówki wyznaczane z korytarza między domami, nie z samej linii OSM.

9.12, 17:46 właściciel: „wszędzie drogi […] albo za wąskie, albo idą krzywo, albo przez dom przechodzą”.
Przyczyna: jezdnia była linią OSM poszerzoną o stałą połowę szerokości klasy. Linie OSM leżą zwykle 1–3 m obok
środka ulicy (i często wchodzą w obrys domu), więc jezdnia szła krzywo względem fasad, dotykała domów z jednej strony,
a w wąskich uliczkach zostawała za wąska.

Teraz dla ulic lokalnych (residential, living_street, unclassified, service) w punktach co 1,5 m wzdłuż linii OSM
mierzony jest przekrój prostopadły: wolny odcinek między budynkami (do 25 m w każdą stronę). Jezdnia leży na środku tego
odcinka, a jej szerokość wynika z szerokości korytarza: chodniki po 20% korytarza (1,6–3,5 m), reszta to jezdnia
(w granicach klasy). Przesunięcia i szerokości są wygładzane wzdłuż ulicy (bez „wężyka”), a na skrzyżowaniach
i placach (gdzie z jednej strony nie ma domu) jezdnia wraca do linii OSM. Na koniec jezdnia nie wchodzi w żaden budynek.
Ulice główne (tertiary i wyżej — tory tramwajowe, dokładnie mapowane) zostają na linii OSM.
"""
import math

import numpy as np
from shapely.geometry import LineString, Point, Polygon
from shapely.ops import unary_union
from shapely.strtree import STRtree

LOKALNE = ("residential", "living_street", "unclassified", "service")
# 9.12 (właściciel 20:12: „nie szerokość auta, tylko 1,5 auta na pas”): ulica dwukierunkowa ≥ 5,4 m (2 × 2,7 m), jeden pas
# (jednokierunkowa w OSM, uliczka Starówki, dojazd) ≥ 3,5 m. Korytarz węższy niż jezdnia 5,4 m + chodniki po 1,2 m daje
# jeden pas (kor − 2,4 m).
SZER_MIN = {"residential": 5.4, "living_street": 4.2, "unclassified": 5.4, "service": 3.5}
SZER_JEDEN_PAS = 3.5
SZER_MAX = {"residential": 8.0, "living_street": 7.0, "unclassified": 7.0, "service": 5.0}
ZASIEG = 25.0          # połowa przekroju (m)
KROK = 1.5             # odstęp przekrojów wzdłuż linii (m)
MAKS_PRZES = 5.0       # jezdnia najwyżej 5 m od linii OSM (dalej to już nie ta ulica)
PROMIEN = 4.0          # łuk krawężnika na narożach skrzyżowań (m)


def chodnik(korytarz):
    return min(3.5, max(1.6, .2 * korytarz))


class Przekroje:
    def __init__(self, budynki):
        self.B = [q for q in budynki if q is not None and not q.is_empty]
        self.T = STRtree(self.B)

    def przekroj(self, p, n):
        """(t0, t1, ograniczony_z_lewej, ograniczony_z_prawej) wolnego odcinka na prostej p + t·n, |t| ≤ ZASIEG,
        zawierającego p (gdy p w budynku — najbliższego dłuższego niż 3 m); None gdy brak."""
        a, b = p - n * ZASIEG, p + n * ZASIEG
        seg = LineString([tuple(a), tuple(b)])
        kand = [self.B[i] for i in self.T.query(seg)]
        if not kand: return (-ZASIEG, ZASIEG, False, False)
        wolne = seg.difference(unary_union([q for q in kand if q.intersects(seg)]))
        kaw = [g for g in getattr(wolne, "geoms", [wolne]) if g.geom_type == "LineString" and g.length > 1e-3]
        odc = []
        for g in kaw:
            c = list(g.coords); ts = sorted(float(np.dot(np.array(q) - p, n)) for q in (c[0], c[-1]))
            odc.append((ts[0], ts[1]))
        if not odc: return None
        zaw = [o for o in odc if o[0] <= 0 <= o[1]]
        if zaw: t0, t1 = zaw[0]
        else:
            dl = [o for o in odc if o[1] - o[0] > 3.0]
            if not dl: return None
            t0, t1 = min(dl, key=lambda o: min(abs(o[0]), abs(o[1])))
        return (t0, t1, t0 > -ZASIEG + 1e-3, t1 < ZASIEG - 1e-3)


def _probki(ln):
    L = ln.length
    n = max(2, int(math.ceil(L / KROK)) + 1)
    pts = np.array([ln.interpolate(L * i / (n - 1)).coords[0] for i in range(n)])
    t = np.gradient(pts, axis=0); t /= np.maximum(np.linalg.norm(t, axis=1)[:, None], 1e-9)
    nn = np.stack([-t[:, 1], t[:, 0]], 1)
    return pts, nn


def _gladz(v, k=7):
    if len(v) < 3: return v
    pad = k // 2; w = np.pad(v, pad, mode="edge")
    return np.convolve(w, np.ones(k) / k, mode="valid")


def _krocz_proc(v, k, q):
    """Krocząca kwantyla q z okna k (NaN pomijane; gdy w oknie mniej niż połowa wartości — NaN)."""
    out = np.full(len(v), np.nan); h = k // 2
    for i in range(len(v)):
        w = v[max(0, i - h):i + h + 1]; w = w[~np.isnan(w)]
        if len(w) * 2 >= min(k, len(v)): out[i] = np.quantile(w, q)
    return out


def jezdnia(ln, klasa, szer_dom, P, jedno=False):
    """Wielokąt jezdni dla linii ln (lokalna klasa) z przekrojów P; zwraca (wielokąt, średnie przesunięcie, średnia szer.).
    Odległość do fasady z każdej strony: dolny kwartyl z okna ok. 16 m (bramy, prześwity i podwórza nie ściągają jezdni)."""
    pts, nn = _probki(ln)
    dl = np.full(len(pts), np.nan); dp = np.full(len(pts), np.nan)
    for i, (p, n) in enumerate(zip(pts, nn)):
        r = P.przekroj(p, n)
        if r is None: continue
        t0, t1, ol, op = r
        if ol: dl[i] = -t0
        if op: dp[i] = t1
    dl = _krocz_proc(dl, 11, .25); dp = _krocz_proc(dp, 11, .25)
    off = np.zeros(len(pts)); w = np.full(len(pts), float(szer_dom))
    wmin = min(SZER_MIN[klasa], SZER_JEDEN_PAS) if jedno else SZER_MIN[klasa]
    for i in range(len(pts)):
        a, b = dl[i], dp[i]
        if not np.isnan(a) and not np.isnan(b) and a + b < 2 * ZASIEG - 2:
            kor = a + b
            w[i] = min(SZER_MAX[klasa], max(min(wmin, kor - 2.4), kor - 2 * chodnik(kor)))
            off[i] = (b - a) / 2
        elif not np.isnan(a):                                       # dom tylko z lewej: nie bliżej niż chodnik od fasady
            off[i] = max(0.0, -a + chodnik(12.0) + w[i] / 2)
        elif not np.isnan(b):
            off[i] = min(0.0, b - chodnik(12.0) - w[i] / 2)
    off = np.clip(off, -MAKS_PRZES, MAKS_PRZES)
    off = _gladz(_gladz(off, 11), 11); w = _gladz(_gladz(w, 11), 11)
    c = pts + nn * off[:, None]
    L_ = c + nn * (w[:, None] / 2); R_ = c - nn * (w[:, None] / 2)
    czesci = []
    for i in range(len(c) - 1):
        q = Polygon([tuple(L_[i]), tuple(L_[i + 1]), tuple(R_[i + 1]), tuple(R_[i])])
        czesci.append(q if q.is_valid else q.buffer(0))
    czesci += [Point(tuple(ci)).buffer(wi / 2, 8) for ci, wi in zip(c[1:-1], w[1:-1])]
    return unary_union(czesci).buffer(0), float(np.mean(np.abs(off))), float(np.mean(w))


def zaokraglij(J, r=PROMIEN, maks=18.0):
    """Łuki na narożach skrzyżowań (krawężnik po łuku, nie pod kątem prostym): domknięcie morfologiczne o promieniu r;
    dokładane są tylko małe kliny w narożach (do maks m²) — nie wielkie płaty między równoległymi dojazdami na podwórzach."""
    D = J.buffer(r, 16, join_style=1).buffer(-r, 16, join_style=1).difference(J)
    kliny = [q for q in getattr(D, "geoms", [D]) if q.geom_type == "Polygon" and q.area <= maks]
    return unary_union([J] + kliny) if kliny else J


JEZDNE = ("primary", "secondary", "tertiary", "primary_link", "secondary_link", "tertiary_link", "residential", "living_street",
          "unclassified", "service")
KROTKI_WYLOT = {True: 0.0, False: 15.0}    # wylot lokalny krótszy niż 15 m od skrzyżowania jest zdjęty; główna — zawrotka
GLOWNE_KL = ("primary", "secondary", "tertiary", "primary_link", "secondary_link", "tertiary_link")
ZAWROTKA_R = 6.0        # promień zawrotki na końcu ulicy przy granicy (m): auto zawraca bez cofania
ODSUNIECIE = 1.5        # zawrotka kończy się tyle przed granicą okna (płot granicy, szew z osiedlem)


def _wylot(m, w, u, ln, linie, okno, maks):
    """Pas jezdni krótkiego wylotu: od skrzyżowania (oś ulicy bliżej niż szer./2 + 7 m od osi innej ulicy) wzdłuż osi ulicy
    do granicy i 3 m za nią; None, gdy skrzyżowanie jest dalej niż maks (m) albo ulica nie ma skrzyżowania."""
    from shapely.ops import substring
    inne = unary_union([l for u2, l in linie if u2 is not u and u2.get("klasa") in JEZDNE])
    if inne.is_empty: return None
    s_m = ln.project(m)
    a_, b_ = ln.interpolate(max(0.0, s_m - 5.0)), ln.interpolate(min(ln.length, s_m + 5.0))
    kier = 1.0 if okno.exterior.distance(b_) > okno.exterior.distance(a_) and okno.contains(b_) else -1.0
    for d in np.arange(1.0, maks + 1.0, 1.0):
        s = s_m + kier * d
        if s < 0 or s > ln.length: return None
        if inne.distance(ln.interpolate(s)) < w / 2 + 7.0:
            s_out = s_m - kier * 3.0
            g = substring(ln, min(s, s_out), max(s, s_out)) if 0 <= s_out <= ln.length else substring(ln, min(s, s_m), max(s, s_m))
            if g.length < .5: return None
            return g.buffer(w / 2 + 1.0, cap_style=2, join_style=2)
    return None


def w_kon(g):
    return g.length


def dojazdy_parkingow(jezdnia, parkingi, okno, przeszkody):
    """Łączy rzeczywiste parkingi z drogą poza budynkami, na poziomie jezdni.
    Za wąskie resztki i niedostępne place nie stają się stanowiskami w grze.
    """
    from shapely.ops import nearest_points
    place, wjazdy = [], []
    wolne = okno.difference(przeszkody)
    for p in getattr(parkingi, "geoms", [parkingi]):
        if p.geom_type != "Polygon" or p.area < 12:
            continue
        if p.intersection(jezdnia).area >= 4 or p.boundary.intersection(jezdnia).length >= 3.5:
            place.append(p)
            continue
        a, b = nearest_points(p, jezdnia)
        if a.distance(b) > 22:
            continue
        if a.distance(b) < 1e-5:
            a = p.representative_point()
            b = nearest_points(a, jezdnia)[1]
        linia = LineString([a, b])
        # Pełna szerokość wjazdu (4,8 m), również na obu końcach.
        wjazd = linia.buffer(2.4, quad_segs=8)
        if wolne.covers(wjazd):
            wjazdy.append(wjazd)
            place.append(p)
    droga = jezdnia.union(unary_union(wjazdy))
    return droga, unary_union(place).difference(droga), wjazdy


def zakoncz(J, okno, ulice, y_szew, konce_osiedla, bud, woda=None, glowne=False, pomin=None):
    """9.12 (właściciel 20:12: „nie może być tak, że idzie droga prosto i płot, i koniec… musi być za zakręt, dalej, albo
    pętla”): koniec ulicy na granicy okna (płot granicy albo szew bez drogi po drugiej stronie):
    • ulica lokalna — zawrotka R 6 m kończąca się 1,5 m przed granicą, chodnik dookoła (CHOD z bufora jezdni); gdy budynki
      nie zostawiają miejsca, jezdnia kończy się zaokrąglona 2 m przed granicą;
    • krótki wylot ulicy lokalnej (skrzyżowanie ≤ 15 m od granicy) jest zdjęty do skrzyżowania;
    • ulica główna (glowne=True) dłuższa — zawrotka dopasowana do szerokości (R = szer./2 + 2,5 m).
    Bez zmian: ulica biegnąca wzdłuż granicy, koniec przechodzący na szwie w drogę sąsiada (±12 m) i końce w strefie pomin.
    Zwraca (jezdnia, [(osm, zawrotka)], raport, pasy usunięte za zawrotkami — do przycięcia szyn)."""
    from shapely.ops import nearest_points
    wew = okno.buffer(-3.0)
    linie = [(u, LineString(u["linia"])) for u in ulice if len(u["linia"]) > 1 and u.get("klasa") in JEZDNE]
    cut = J.buffer(.01).intersection(okno.boundary)
    dodaj, usun, zaw, raport = [], [], [], []
    for g in getattr(cut, "geoms", [cut]):
        if g.length < 2.5 or g.length > 20.0: continue          # dłuższy styk = ulica wzdłuż granicy, nie ślepy koniec
        m = g.centroid
        if pomin is not None and pomin.contains(m): continue
        u, ln = min(linie, key=lambda x: x[1].distance(m))
        glowna = u["klasa"] in GLOWNE_KL
        if glowna and not glowne: continue
        # prawdziwy koniec: oś ulicy wychodzi za granicę albo kończy się przy niej; jezdnia, która tylko muska granicę
        # (ulica biegnie dalej wzdłuż płotu), nie dostaje zawrotki
        za_ = ln.difference(okno)
        wychodzi = (not za_.is_empty) and za_.distance(m) < w_kon(g) / 2 + 3.0
        konczy = min(Point(ln.coords[0]).distance(m), Point(ln.coords[-1]).distance(m)) < w_kon(g) / 2 + 4.0
        if not (wychodzi or konczy): continue
        szew = abs(m.y - y_szew) < 1.0
        if szew and any(abs(m.x - x) < 12.0 for x in konce_osiedla): continue
        q = nearest_points(wew.exterior, m)[0]
        o = np.array([m.x - q.x, m.y - q.y]); o = o / (np.linalg.norm(o) or 1.0)
        s_ = ln.project(m); p1, p2 = ln.interpolate(max(0.0, s_ - 6.0)), ln.interpolate(min(ln.length, s_ + 6.0))
        t_ = np.array([p2.x - p1.x, p2.y - p1.y]); t_ = t_ / (np.linalg.norm(t_) or 1.0)
        if abs(float(np.dot(t_, o))) < .55: continue            # ulica biegnie wzdłuż granicy (tylko ją muska) — bez zawrotki
        w = g.length
        n_ = np.array([-o[1], o[0]])
        pas_w = _wylot(m, w, u, ln, linie, okno, KROTKI_WYLOT[glowna])
        if pas_w is not None:                                    # krótki wylot za skrzyżowaniem — zdjęty do skrzyżowania
            reszta = J.difference(pas_w).intersection(okno.boundary.buffer(2.0)).intersection(m.buffer(w / 2 + 2.0))
            if reszta.area < 1.0:                                # czysto: przy granicy nie zostaje kawałek jezdni
                usun.append(pas_w); raport.append((u["osm"], u.get("nazwa"), "wylot zdjęty do skrzyżowania", round(m.x, 1), round(m.y, 1)))
                continue
        R = max(ZAWROTKA_R, w / 2 + 2.5) if glowna else ZAWROTKA_R
        c = np.array([m.x, m.y]) - o * (R + ODSUNIECIE)
        b_ = w / 2 + 3.0
        pas = Polygon([tuple(c + n_ * b_), tuple(c + n_ * b_ + o * (R + ODSUNIECIE + 2)),
                       tuple(c - n_ * b_ + o * (R + ODSUNIECIE + 2)), tuple(c - n_ * b_)])
        kolo = Point(tuple(c)).buffer(R, 24)
        if J.intersection(kolo).difference(ln.buffer(w / 2 + .5, cap_style=2)).area > .25 * kolo.area:
            # zawrotka wypadłaby na jezdni biegnącej obok (ulica wzdłuż płotu, krótki wylot) — tylko odsunięcie od granicy
            usun.append(J.intersection(okno.boundary.buffer(2.0)).intersection(m.buffer(w / 2 + 3.0)))
            raport.append((u["osm"], u.get("nazwa"), "koniec odsunięty od granicy", round(m.x, 1), round(m.y, 1)))
            continue
        wolne = kolo.difference(bud.buffer(.6))
        if woda is not None: wolne = wolne.difference(woda)
        if wolne.area >= .7 * kolo.area:
            usun.append(pas.difference(kolo)); dodaj.append(wolne); zaw.append((u["osm"], wolne))
            raport.append((u["osm"], u.get("nazwa"), "zawrotka", round(m.x, 1), round(m.y, 1)))
        else:                                                    # ciasno między domami: koniec zaokrąglony przed granicą
            c2 = np.array([m.x, m.y]) - o * (w / 2 + 2.0)
            pas2 = Polygon([tuple(c2 + n_ * b_), tuple(c2 + n_ * b_ + o * (w / 2 + 4)), tuple(c2 - n_ * b_ + o * (w / 2 + 4)), tuple(c2 - n_ * b_)])
            leb = Point(tuple(c2)).buffer(w / 2, 16).intersection(J.buffer(.05))
            usun.append(pas2.difference(leb)); dodaj.append(leb.intersection(pas2)); zaw.append((u["osm"], leb))
            raport.append((u["osm"], u.get("nazwa"), "koniec zaokrąglony", round(m.x, 1), round(m.y, 1)))
    if not usun: return J, zaw, raport, Polygon()
    pasy = unary_union(usun)
    J2 = J.difference(pasy).union(unary_union(dodaj)).difference(bud)
    if woda is not None: J2 = J2.difference(woda)
    return J2.intersection(okno).buffer(0), zaw, raport, pasy
