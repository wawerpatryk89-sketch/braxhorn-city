"""MIASTO R1 — osiedle bydgoskie: budynek z obrysu OpenStreetMap (dowolny wielokąt) — szpital, market, szkoła, poczta,
pawilony, bloki przy Wyszyńskiego i Żmudzkiej. Ściany wzdłuż każdego boku obrysu, okna PCV we wnęce co `rozstaw`
na każdej kondygnacji (te same okna co 32a: ościeża, parapet, rama, pokój za szybą), cokół, attyka z obróbką,
płaski dach z papy (triangulacja obrysu) albo dach kopertowy z dachówki (pawilon 30B, IMG_1596).

Wymiary i kolory każdego budynku są w tabeli SPEC w osiedle.py ze źródłem (OSM building:levels albo zdjęcie właściciela).
"""
import math
import sys
from pathlib import Path

import numpy as np
import shapely
from shapely.geometry import Polygon

sys.path.insert(0, str(Path(__file__).resolve().parent))
from kit import Siatka, UP, nrm  # noqa: E402
import blok_32a as B  # noqa: E402

# materiały okna na czas jednego budynku (sp["osc_mat"], sp["rama_mat"]); spichrze: ciemne drewno zamiast białych opasek
STYL = {"opaska": "opaska", "rama": "pcv"}


def zbuduj(poly, sp, nazwa="budynek"):
    """poly — obrys w metrach (shapely), sp — słownik: kond, h_kond, parter (wysokość parteru), tynk, cokol, okna
    (rozstaw, szer, wys, parapet), witryny (True = parter przeszklony), attyka, dach ('plaski'|'koperta'|'szklo'),
    pasy (materiał pasa międzyokiennego, opcjonalnie). Zwraca nową siatkę w układzie świata (metry)."""
    S = Siatka(); stare = (B.S, B.okno_nr[0], B.POZIOM0, B.KOND)
    B.S = S; B.okno_nr[0] = 0
    kond, hk = sp["kond"], sp.get("h_kond", 3.0)
    p0 = sp.get("parter", hk)
    B.POZIOM0, B.KOND = 0.0, hk
    H = p0 + (kond - 1) * hk
    att = sp.get("attyka", .6)
    stary_styl = dict(STYL)
    STYL["opaska"] = sp.get("osc_mat", "opaska"); STYL["rama"] = sp.get("rama_mat", "pcv")
    try:
        P = poly.buffer(0)
        if P.geom_type == "MultiPolygon": P = max(P.geoms, key=lambda q: q.area)
        P = shapely.geometry.polygon.orient(P.simplify(.15), 1.0)          # przeciwnie do zegara: na zewnątrz po prawej
        pts = list(P.exterior.coords); fronty = []
        rozst, ow, oh, opar = sp.get("okna", (3.0, 1.4, 1.4, .9))
        Lmax_front = 0.0
        if sp.get("market") or sp.get("sor"):      # najdłuższy front: market — drzwi do hali; SOR — cięciwa wklęsłego frontu (sor.py)
            fk_ = sp.get("okna_kier") or sp.get("front_kier")
            for (x0_, z0_), (x1_, z1_) in zip(pts, pts[1:]):
                a_ = np.array([x0_, 0., z0_]); b_ = np.array([x1_, 0., z1_]); L_ = float(np.linalg.norm(b_ - a_))
                if L_ < .3: continue
                t_ = (b_ - a_) / L_; n_ = nrm(np.cross(UP, t_))
                if P.contains(shapely.geometry.Point(*(((a_ + b_) / 2 + n_ * .5)[[0, 2]]))): n_ = -n_
                if n_[0] * fk_[0] + n_[2] * fk_[1] > .5: Lmax_front = max(Lmax_front, L_)
        wolne = []                                  # krawędzie obrysu bez sąsiada (dach kamienicy: okap tylko na nich)
        ulica_kr = []                               # krawędzie od ulicy/placu (lukarny, ozdoby)
        # 25.11 (właściciel 15:40–15:52: „pudełka”, „sztuczka, żeby postawić budynek”): każdy budynek ma wejście — drzwi
        # z podestem, schodami i daszkiem na ścianie najbliżej drogi/chodnika (długi budynek: klatka co ok. 24 m)
        wejscie_kr = None
        dj = sp.get("dojscia")
        if dj is not None and not dj.is_empty and not sp.get("market") and not sp.get("sor") and not sp.get("zaplecze"):
            best_ = None
            for idx_, ((xa, za), (xb, zb)) in enumerate(zip(pts, pts[1:])):
                a_ = np.array([xa, 0., za]); b_ = np.array([xb, 0., zb]); L_ = float(np.linalg.norm(b_ - a_))
                if L_ < 5.0: continue
                t_ = (b_ - a_) / L_; n_ = nrm(np.cross(UP, t_)); m_ = (a_ + b_) / 2
                if P.contains(shapely.geometry.Point(*((m_ + n_ * .5)[[0, 2]]))): n_ = -n_
                sc_ = dj.distance(shapely.geometry.Point(*((m_ + n_ * 3.0)[[0, 2]]))) - .15 * L_
                if best_ is None or sc_ < best_[0]: best_ = (sc_, idx_)
            wejscie_kr = best_[1] if best_ else None
        for idx_kr, ((x0, z0), (x1, z1)) in enumerate(zip(pts, pts[1:])):
            a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
            wolne.append(True)
            if L < .3: ulica_kr.append(False); continue
            t = (b - a) / L                         # wzdłuż boku; obrys CCW (x, z) -> zewnętrze po prawej
            # widz z zewnątrz patrzy na ścianę: lewa krawędź = b? sprawdzamy normalną cross(UP, t)
            n = nrm(np.cross(UP, t))
            mid = (a + b) / 2 + n * .5
            if P.contains(shapely.geometry.Point(mid[0], mid[2])):           # normalna do środka — odwróć kierunek
                a, b = b, a; t = -t; n = -n
            # 30.11 (pierzeja Skłodowskiej 14–24, sklodowskiej_16_24.py): ściana z własną elewacją wg zdjęć — tu pomijana
            # (dach, okap i attyka liczą ją normalnie jako krawędź wolną)
            if sp.get("pomin") is not None and sp["pomin"](a, b, n):
                ulica_kr.append(False); continue
            okna = []
            fk = sp.get("okna_kier") or sp.get("front_kier")
            czy_front = bool(fk) and n[0] * fk[0] + n[2] * fk[1] > .5
            if czy_front: fronty.append((a, b, t, n, L))
            if (sp.get("market") or sp.get("sor")) and czy_front and abs(L - Lmax_front) < .01:
                ulica_kr.append(False); continue      # 25.11 20:29: front główny marketu w całości z market_front_glowny (m02/m21/m25); 30.11: front SOR z sor.front
            kier_ok = sp.get("okna_kier")            # okna/witryny tylko na ścianach zwróconych w tę stronę (front marketu)
            sl = sp.get("slepe")                     # kamienice w pierzei: ściany przy sąsiednim budynku bez okien i gzymsów
            slepy = (lambda u: sl.contains(shapely.geometry.Point(*((a + t * u + n * .8)[[0, 2]])))) if sl is not None else (lambda u: False)
            udz_slepe = sum(slepy(u) for u in np.linspace(.3, L - .3, 5)) / 5 if sl is not None else 0.0
            wolne[-1] = udz_slepe < .5
            ul_w = sp.get("ulica_geom")
            pub = ul_w is None or ul_w.contains(shapely.geometry.Point(*(((a + b) / 2 + n * 7.0)[[0, 2]])))
            ulica_kr.append(pub and udz_slepe < .5)
            oz = sp.get("ozdoby") if (pub and udz_slepe < .5) else None
            wyk_osie, balk_os, k, off = set(), None, 0, 0.0
            bal_sp, bal_lista = sp.get("balkony"), []      # 1.12 (p27, p28 — Pestalozziego 16): piony balkonów co druga oś
            # 25.11 (właściciel 15:41, market: „elewacja, okien nie ma”): okna także na ścianach od ulicy (do 22 m od drogi)
            ulica_ok = bool(sp.get("okna_ulica")) and dj is not None and not dj.is_empty and \
                dj.distance(shapely.geometry.Point(*(((a + b) / 2 + n * 6.0)[[0, 2]]))) < 22.0
            front_ok = kier_ok is None or n[0] * kier_ok[0] + n[2] * kier_ok[1] > .5
            if L >= 2.2 and sp.get("okna_on", True) and (front_ok or ulica_ok):
                k = int((L - .8) // rozst)
                if oz and k >= 3 and kond >= 3 and oz.get("wykusz"):         # wykusz na środkowych osiach (1 albo 2)
                    wyk_osie = {k // 2 - 1, k // 2} if k % 2 == 0 else {k // 2}
                elif oz and k >= 2 and kond >= 2 and oz.get("balkon"):
                    balk_os = k // 2
                osie_wej = set()
                if k >= 1 and idx_kr == wejscie_kr:
                    nw_ = max(1, int(round(L / 24.0)))
                    osie_wej = {int((j + .5) * k / nw_) for j in range(nw_)}
                if k >= 1:
                    off = (L - k * rozst) / 2
                    for i in range(k):
                        c = off + (i + .5) * rozst
                        if slepy(c - rozst / 2 + .2) or slepy(c) or slepy(c + rozst / 2 - .2): continue
                        ul_ = sp.get("ulica_geom")             # kamienice: od ulicy/placu pełne okno, od podwórza uproszczone
                        od_ulicy = ul_ is None or ul_.contains(shapely.geometry.Point(*((a + t * c + n * 7.0)[[0, 2]])))
                        rodz = ("okno_l" if od_ulicy else "okno_t") if sp.get("okno_lekkie") else "okno"
                        for f in range(kond):
                            fl = 0 if f == 0 else p0 + (f - 1) * hk
                            if f == 0 and i in osie_wej:
                                okna.append((c - .6, c + .6, .45, 2.65, "drzwi", 0)); continue
                            if f == kond - 1 and sp.get("gora_mat") and not (sp.get("gora_bez_frontu") and czy_front):   # 30.11 (o45, o95): ostatnia kondygnacja z małymi oknami
                                gw, gh = sp.get("gora_okna", (.7, .9))
                                okna.append((c - gw / 2, c + gw / 2, fl + 1.0, fl + 1.0 + gh, "klatka", f)); continue
                            if f == 0 and sp.get("market") and not front_ok:
                                continue                           # bok marketu od ulicy: pas okien piętra, parter pełny
                            if f == 0 and sp.get("witryny") and od_ulicy:
                                drzwi = sp.get("market") and abs(L - Lmax_front) < .01 and abs(c - L / 2) < rozst / 2
                                rw = "otwor" if drzwi else ("witryna_k" if sp.get("okno_lekkie") else "witryna")
                                okna.append((c - rozst / 2 + .15, c + rozst / 2 - .15, .45 if not drzwi else cok + .02, min(p0 - .5, 3.0), rw, 0))
                            elif f >= 1 and i in wyk_osie:
                                continue                           # okno na froncie wykusza (ozdoby_sciany)
                            elif f == 1 and i == balk_os:              # drzwi balkonowe
                                okna.append((c - ow / 2, c + ow / 2, fl + .05, fl + opar + oh, rodz, f))
                            elif bal_sp and f >= 1 and L >= bal_sp.get("min_L", 10.0) and k >= 3 and i % 2 == bal_sp.get("parzystosc", 0):
                                okna.append((c - ow / 2, c + ow / 2, fl + .05, fl + opar + oh, rodz, f))   # drzwi na balkon
                                bal_lista.append((c, fl))
                            elif sp.get("drzwi_bal") and (f, i) == sp["drzwi_bal"][:2] and k == sp["drzwi_bal"][2] and \
                                    n[0] * sp["drzwi_bal"][3][0] + n[2] * sp["drzwi_bal"][3][1] > .8:
                                # 24.11: drzwi na balkon z DJ-em (rynek_bdg/balkon_dj.py) — kondygnacja, oś, liczba osi, ściana
                                okna.append((c - ow / 2, c + ow / 2, fl + .05, fl + opar + oh, rodz, f))
                            else:
                                okna.append((c - ow / 2, c + ow / 2, fl + opar, fl + opar + oh, rodz, f))
            cok = sp.get("h_cokol", .5)
            S.sciana(nazwa, sp.get("cokol", "cokol4"), a + UP * -.25, t, L, cok + .25,
                     [(u0, u1, .25 + .12, cok + .25) for (u0, u1, v0, v1, r, pp) in okna if r == "otwor"] +   # próg wejścia na posadzce
                     [(u0, u1, .25 + v0, .25 + min(v1, cok)) for (u0, u1, v0, v1, r, pp) in okna if r == "drzwi" and v0 < cok] +
                     # 25.11: okna parteru w wysokim cokole (szpital: parter z cegły 3 m) — otwór także w cokole, inaczej
                     # za cegłą zostawała sama biała opaska bez okna
                     [((u0 - B.OPASKA, u1 + B.OPASKA) if r in ("okno", "okno_l") else (u0, u1)) + (.25 + v0, .25 + min(v1 + (B.OPASKA if r in ("okno", "okno_l") else 0), cok))
                      for (u0, u1, v0, v1, r, pp) in okna if r in ("okno", "okno_l", "okno_t", "witryna", "witryna_k") and v0 < cok - .02])
            gora = [(u0, u1, v0 - cok, v1 - cok, r, pp) for (u0, u1, v0, v1, r, pp) in okna]
            if sp.get("pola_kolorow") and L > 4:
                import blok4, random
                R = random.Random(hash((round(x0, 1), round(z0, 1))) & 0xffff)
                kol = sp["pola_kolorow"]; pola = []; u = 0.0; Hh = H + att - cok
                while u < L - .01:                      # pasy pionowe 2–3 przęsła, każdy podzielony na 2–3 pola wysokości
                    w = min(L - u, rozst * R.choice((2, 2, 3))); v = 0.0
                    cuts = sorted(R.sample([hk * k for k in range(2, kond)], min(2, max(0, kond - 2))))
                    for v1 in cuts + [Hh]:
                        if v1 - v > .5: pola.append((u, u + w, v, v1, R.choice(kol)))
                        v = v1
                    u += w
                blok4.sciana_pola(nazwa, a + UP * cok, t, L, Hh, gora, pola, uv1=(L, Hh))
            elif sp.get("parter_mat") and pub and udz_slepe < .5 and p0 - cok > 1.0:   # boniowany parter od ulicy
                hp = p0 - cok - .1
                sciana(nazwa, sp["parter_mat"], a + UP * cok, t, n, L, hp, [o_ for o_ in gora if o_[3] <= hp + 1e-6], (L, hp))
                # 9.12 (Długa 57, IMG_3103): parter w innym materiale ORAZ ostatnia kondygnacja w innym materiale
                hg = p0 + (kond - 2) * hk - cok if (sp.get("gora_mat") and kond >= 2 and not (sp.get("gora_bez_frontu") and czy_front)) else None
                if hg is not None and hg > hp + .5:
                    sciana(nazwa, sp["tynk"], a + UP * (cok + hp), t, n, L, hg - hp,
                           [(u0, u1, v0 - hp, v1 - hp, r, pp) for (u0, u1, v0, v1, r, pp) in gora if v0 >= hp - 1e-6 and v1 <= hg + 1e-6], (L, H + att))
                    sciana(nazwa, sp["gora_mat"], a + UP * (cok + hg), t, n, L, H + att - cok - hg,
                           [(u0, u1, v0 - hg, v1 - hg, r, pp) for (u0, u1, v0, v1, r, pp) in gora if v0 >= hg - 1e-6], (L, H + att))
                else:
                    sciana(nazwa, sp["tynk"], a + UP * (cok + hp), t, n, L, H + att - cok - hp,
                           [(u0, u1, v0 - hp, v1 - hp, r, pp) for (u0, u1, v0, v1, r, pp) in gora if v0 >= hp - 1e-6], (L, H + att))
            elif sp.get("gora_mat") and kond >= 2 and not (sp.get("gora_bez_frontu") and czy_front):   # 30.11 (szpital, o45/o95): ostatnia kondygnacja w innym materiale
                hg = p0 + (kond - 2) * hk - cok
                sciana(nazwa, sp["tynk"], a + UP * cok, t, n, L, hg, [o_ for o_ in gora if o_[3] <= hg + 1e-6], (L, H + att))
                sciana(nazwa, sp["gora_mat"], a + UP * (cok + hg), t, n, L, H + att - cok - hg,
                       [(u0, u1, v0 - hg, v1 - hg, r, pp) for (u0, u1, v0, v1, r, pp) in gora if v0 >= hg - 1e-6], (L, H + att))
            elif udz_slepe >= .5 and sp.get("szczyt_mat"):         # ściana ogniowa przy sąsiedzie: stara cegła (widać ją nad niższym)
                sciana(nazwa, sp["szczyt_mat"], a + UP * cok, t, n, L, H + att - cok, gora, (L, H + att))
            else:
                sciana(nazwa, sp["tynk"], a + UP * cok, t, n, L, H + att - cok, gora, (L, H + att), "szklo" if sp.get("market") else None)
            for (u0, u1, v0, v1, r, pp) in okna:
                if r == "drzwi": wejscie(S, nazwa, a, t, n, u0, u1, v0, v1, sp)
            for (c_, fl_) in bal_lista:                 # płyta, kapinos, balustrada (blok_32a.balkon; n = na zewnątrz)
                B.balkon(nazwa, a, t, n, c_ - .95, c_ + .95, fl_, bal_sp.get("typ", "blacha_ciemna"))
            if sp.get("mur_pruski") and L >= 1.0:
                mur_pruski(S, nazwa, a, t, n, L, okna, p0, hk, kond, H + att, rozst, off, k)
            if oz:
                ozdoby_sciany(S, nazwa, a, t, n, L, okna, sp, oz, p0, hk, kond, H, att, rozst, ow, oh, opar,
                              [off + (i + .5) * rozst for i in sorted(wyk_osie)] if wyk_osie else None,
                              (off + (balk_os + .5) * rozst) if balk_os is not None else None,
                              [off + i * rozst for i in range(1, k)] if L >= 2.2 and k >= 2 else [])
            if sp.get("gzymsy") and L > 1.0 and udz_slepe < .5:   # kamienice (Stary Rynek): gzymsy międzykondygnacyjne i wieńczący
                dz_ = .02 * (len(fronty) % 2)            # sąsiednie boki na innej wysokości o 2 cm — bez wspólnych płaszczyzn w narożach
                # 9.12 (właściciel przy Długiej 76: „jakie on ma gzymsy… a u ciebie nie ma nic”): gzymsy z przekroju
                # (rynek_bdg/detal.py — listwa, wklęska, wałek, płyta okapu) zamiast prostopadłościanów, te same wymiary
                _rb = str(Path(__file__).resolve().parent.parent / "rynek_bdg")
                if _rb not in sys.path: sys.path.append(_rb)
                import detal as DT
                Fg = DT.LicoProste(S, nazwa, a, t, n, L); mg = sp.get("gzyms_mat", "opaska")
                for k in range(kond - 1):                # linie stropów: nad parterem i nad każdym piętrem poza ostatnim
                    yk_ = p0 + k * hk
                    DT.gzyms(Fg, mg, -.06, L + .06, yk_ - .12 + dz_, DT.skala(DT.GZ_KORDON, 1.5, 1.15), n_luk=2)
                DT.gzyms(Fg, mg, -.25, L + .25, H + att - .55 + dz_, DT.skala(DT.GZ_KORONUJACY, 1.21, .82), n_luk=2)
            if sp.get("pas_gorny") and not czy_front:   # pas blachy pod dachem 5 cm przed licem (market: niebieski, IMG_1730)
                pm, ph = sp["pas_gorny"]
                S.box(nazwa, pm, a + UP * (H + att - ph) - t * .05, t, UP, n, L + .1, ph + .05, .06)
        y = H
        for k in range(sp.get("nadbudowki", 0)):          # maszynownie wind / klatki nad dachem (IMG_1722–1726)
            r = list(P.minimum_rotated_rectangle.exterior.coords)[:4]
            e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
            if np.linalg.norm(e1) < np.linalg.norm(e2): r = r[1:] + r[:1]; e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])   # 1.12: jak w dach_koperta
            Lr = np.linalg.norm(e1); ax_ = e1 / Lr; bx_ = e2 / np.linalg.norm(e2)
            c = np.array(r[0]) + ax_ * Lr * (k + 1) / (sp["nadbudowki"] + 1) + e2 / 2
            Q = shapely.geometry.Polygon([tuple(c + ax_ * i * 3.2 + bx_ * j * 4.5) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
            Sn = zbuduj(Q, dict(kond=1, h_kond=3.4, parter=3.4, tynk=sp.get("tynk_nadb", "wysz_bez"), okna_on=False, attyka=.3, h_cokol=.01), nazwa + "_n")
            for (gg, m), cz in Sn.dane().items():
                dd = S._c(gg, m); b0 = len(dd["v"])
                dd["v"] += [(vx, vy + y + att * 0, vz) for (vx, vy, vz) in cz["v"]]
                for f in ("n", "t", "uv", "uv1"): dd[f] += cz[f]
                dd["i"] += [b0 + q for q in cz["i"]]
        if sp.get("market"):                       # posadzka w całym obrysie (+0,12) — wejście i hala sklepu stoją na niej
            for tri in shapely.constrained_delaunay_triangles(P).geoms:
                c3 = [np.array([x, .12, z]) for x, z in list(tri.exterior.coords)[:3]]
                if np.cross(c3[1] - c3[0], c3[2] - c3[0])[1] < 0: c3[1], c3[2] = c3[2], c3[1]
                S.tri_list(nazwa, "posadzka", c3, (0., 1., 0.), (1., 0., 0.), [(q[0], q[2]) for q in c3], None, [0, 1, 2])
        if sp.get("zaplecze"):                     # zaplecze marketu (o92): rampy, bramy, schody od placu rozładunku
            market_tyl(S, nazwa, P, H, att)
        if sp.get("market"):
            market_bok_zach(S, nazwa, P, H, att)
            market_bok_wsch(S, nazwa, P, H, att)
        if sp.get("market") and fronty:
            gl = max(fronty, key=lambda f: f[4])
            for k_, f_ in enumerate(sorted(fronty, key=lambda f: -f[4])):
                if f_[4] >= 8.0: market_front(S, nazwa, f_, H, att, f_ is gl, k_, P)
            # przedsionek: od drzwi we wnęce wejścia „26” (market_uklad: oś L − MARKET_WEJSCIE_B, 1,2 m w głębi) do frontu
            # hali sklepu (4,8 m w głąb) — market_przedsionek (8.12 21:07–21:15, układ właściciela)
            market_przedsionek(S, nazwa, gl)
        if sp.get("ladowisko"):                    # SOR: cofnięta kondygnacja, płyta lądowiska z siatką (IMG_1744–1753)
            Qd = sor_dach(S, nazwa, P, y, sp.get("front_kier", (0, -1)))
        if sp.get("sor") and fronty:
            import sor                              # 30.11: front, daszek, podjazd na +1 i rampy wg o114–o117, o44–o46, o95
            sor.front(S, nazwa, max(fronty, key=lambda f: f[4]), H, att, P)
        if sp.get("dach") == "kamienica":
            # obrys wklęsły (kamienica z oficyną, L/U): części wypukłe (Hertel–Mehlhorn), każda z własnym dachem;
            # krawędź wewnętrzna podziału = szczyt (jak przy sąsiedzie). Wypukła część: połacie bez „nurkowania” pod okap.
            ex = list(P.exterior.coords)
            def wolna_w(m_):
                for k_, ((xa, za), (xb, zb)) in enumerate(zip(ex, ex[1:])):
                    if shapely.geometry.LineString([(xa, za), (xb, zb)]).distance(shapely.geometry.Point(m_)) < .05: return wolne[k_]
                return False
            for Qc in rozklad_wypukly(P):
                Qc = shapely.geometry.polygon.orient(Qc, 1.0); eq = list(Qc.exterior.coords)
                wq = [wolna_w(((xa + xb) / 2, (za + zb) / 2)) for (xa, za), (xb, zb) in zip(eq, eq[1:])]
                uq = [False] * len(wq)
                for kq, ((xa, za), (xb, zb)) in enumerate(zip(eq, eq[1:])):
                    for k_, ((xc, zc), (xd, zd)) in enumerate(zip(ex, ex[1:])):
                        if k_ < len(ulica_kr) and ulica_kr[k_] and shapely.geometry.LineString([(xc, zc), (xd, zd)]).distance(shapely.geometry.Point(((xa + xb) / 2, (za + zb) / 2))) < .05:
                            uq[kq] = True
                if sp.get("dwuspad"):                       # spichrze: dach dwuspadowy — krótkie boki to szczyty
                    dl = [np.hypot(xb - xa, zb - za) for (xa, za), (xb, zb) in zip(eq, eq[1:])]
                    wq = [w_ and d_ > .7 * max(dl) for w_, d_ in zip(wq, dl)]
                dach_kamienica(S, nazwa, Qc, wq, H + att + .02, sp.get("dach_mat", "dachowka"), sp.get("spadek", 42), sp["tynk"],
                               sp.get("kalenica_max", 7.5), uq if sp.get("lukarny") else None, rozst, sp.get("kominy", True),
                               sp.get("szczyt_mat") or sp["tynk"], "belka_ciemna" if sp.get("mur_pruski") else None, sp.get("lukarny_rzedy", 1))
        elif sp.get("dach", "plaski") == "koperta":
            dach_koperta(S, nazwa, P, y + .05, sp.get("dach_mat", "dachowka"), sp.get("spadek", 28))
        else:
            fg_ = max(fronty, key=lambda f: f[4]) if (sp.get("market") or sp.get("sor")) and fronty else None
            dach_plaski(S, nazwa, P, y, att, sp.get("dach_mat", "papa"), (fg_[0], fg_[1]) if fg_ else None)
    finally:
        B.S, B.okno_nr[0], B.POZIOM0, B.KOND = stare
        STYL.update(stary_styl)
    return S


def sciana(g, mat, o, t, n, L, H, okna, uv1, styl=None):
    """Ściana z oknami (te same elementy co blok 32a). styl="szklo": market — witryny i okna jako szkło w białej
    ramie aluminiowej ze szprosami, ościeża 12 cm, bez firanek (zdjęcia nocne 18:47)."""
    S = B.S
    if styl == "szklo":
        S.sciana(g, mat, o, t, L, H, [(u0, u1, v0, v1) for (u0, u1, v0, v1, r, p) in okna], uv1_skala=uv1)
        P = lambda u, v, d=0.0: o + t * u + UP * v - n * d
        for (u0, u1, v0, v1, r, pp) in okna:
            g_ = .12
            for q, kk in (((P(u0, v0), P(u0, v1), P(u0, v1, g_), P(u0, v0, g_)), t), ((P(u1, v0), P(u1, v1), P(u1, v1, g_), P(u1, v0, g_)), -t),
                          ((P(u0, v1), P(u1, v1), P(u1, v1, g_), P(u0, v1, g_)), -UP), ((P(u0, v0), P(u1, v0), P(u1, v0, g_), P(u0, v0, g_)), UP)):
                S.quad(g, mat, *q, kier=kk)
            if r == "otwor":                       # wejście: bez szyby, tylko obramienie (przejście do hali sklepu)
                S.box(g, "market_rama", P(u0 - .03, v1, .02), t, UP, n, u1 - u0 + .06, .08, .1); continue
            S.quad(g, "market_szklo", P(u0, v0, g_), P(u1, v0, g_), P(u1, v1, g_), P(u0, v1, g_), t=t, kier=n)
            fr = "market_rama"; d0 = g_ - .02
            for (a_, b_) in (((u0, v0), (u1, v0)), ((u0, v1), (u1, v1))):
                S.box(g, fr, P(a_[0], a_[1] - .03, d0) + n * 0, t, UP, n, b_[0] - a_[0], .06, .06)
            for u in [u0, u1] + list(np.arange(u0, u1, 1.25 if r == "witryna" else 1.5))[1:]:
                if u1 - u < .3 and u != u1: continue
                S.box(g, fr, P(u - .03, v0, d0), t, UP, n, .06, v1 - v0, .06)
            if r == "witryna": S.box(g, fr, P(u0, v0 + 2.35, d0), t, UP, n, u1 - u0, .06, .06)          # nadświetle
        return
    dz = [(u0 - B.OPASKA, u1 + B.OPASKA, v0, v1 + B.OPASKA) for (u0, u1, v0, v1, r, p) in okna if r not in ("witryna", "okno_t", "witryna_k", "drzwi")] + \
         [(u0, u1, v0, v1) for (u0, u1, v0, v1, r, p) in okna if r in ("witryna", "okno_t", "witryna_k")] + \
         [(u0, u1, max(v0, 0.0), v1) for (u0, u1, v0, v1, r, p) in okna if r == "drzwi" and v1 > .05]
    S.sciana(g, mat, o, t, L, H, dz, uv1_skala=uv1)
    P = lambda u, v, d=0.0: o + t * u + UP * v - n * d
    for (u0, u1, v0, v1, r, pp) in okna:
        if r == "drzwi": continue                                  # wejście — wejscie() rysuje je od poziomu terenu
        if r == "witryna_k":                                       # kamienica: witryna sklepu/lokalu na parterze
            witryna_kamienica(g, P, t, n, u0, u1, v0, v1, pp); continue
        if r == "okno_t":                                          # od podwórza: ościeże, parapet, szyba — bez opaski
            okno_lekkie(g, P, t, n, u0, u1, v0, v1, pp, False); continue
        if r != "witryna":
            for aa, bb, cc, dd in (((u0 - B.OPASKA, v0), (u0, v0), (u0, v1 + B.OPASKA), (u0 - B.OPASKA, v1 + B.OPASKA)),
                                   ((u1, v0), (u1 + B.OPASKA, v0), (u1 + B.OPASKA, v1 + B.OPASKA), (u1, v1 + B.OPASKA)),
                                   ((u0, v1), (u1, v1), (u1, v1 + B.OPASKA), (u0, v1 + B.OPASKA))):
                S.quad(g, STYL["opaska"], P(*aa), P(*bb), P(*cc), P(*dd), t=t, kier=n)
            if r == "okno_l": okno_lekkie(g, P, t, n, u0, u1, v0, v1, pp, True)
            else: B.okno(g, o, t, n, u0, u1, v0, v1, "okno", pp)
        else:
            B.okno(g, o, t, n, u0, u1, v0, v1, "klatka", 0)        # witryna: jedno pole, bez parapetu mieszkaniowego


def wejscie(S, g, a, t, n, u0, u1, v0, v1, sp):
    """Wejście do budynku (25.11): otwór z ościeżem 25 cm, drzwi aluminiowe z szybą i naświetlem, daszek betonowy,
    podest na wysokości progu (+0,45) i 3 stopnie od chodnika. a — narożnik ściany na poziomie terenu, n — na zewnątrz."""
    P = lambda u, v, d=0.0: a + t * u + UP * v - n * d
    G = .25; osc = sp.get("osc_mat") or STYL.get("opaska", "opaska")
    for q, kk in (((P(u0, v0), P(u0, v1), P(u0, v1, G), P(u0, v0, G)), t), ((P(u1, v0), P(u1, v0, G), P(u1, v1, G), P(u1, v1)), -t),
                  ((P(u0, v1), P(u1, v1), P(u1, v1, G), P(u0, v1, G)), -UP)):
        S.quad(g, osc, *q, kier=kk)
    ramy, w = "drzwi_stal", u1 - u0
    S.box(g, ramy, P(u0, v0, G), t, UP, n, w, v1 - v0, .03, bez=("-z",))                        # tło skrzydeł (ościeżnica)
    for (x0, x1) in ((u0, u0 + .07), (u1 - .07, u1), ((u0 + u1) / 2 - .035, (u0 + u1) / 2 + .035)):
        S.box(g, ramy, P(x0, v0, G - .03), t, UP, n, x1 - x0, v1 - v0, .05)
    for y in (v0 + .95, v1 - .55, v1 - .07):
        S.box(g, ramy, P(u0, y, G - .03), t, UP, n, w, .07, .05)
    for (x0, x1) in ((u0 + .07, (u0 + u1) / 2 - .035), ((u0 + u1) / 2 + .035, u1 - .07)):
        S.quad(g, "szyba_drzwi", P(x0, v0 + 1.02, G - .04), P(x1, v0 + 1.02, G - .04), P(x1, v1 - .62, G - .04), P(x0, v1 - .62, G - .04), t=t, kier=n)
    S.quad(g, "szyba_drzwi", P(u0 + .07, v1 - .48, G - .04), P(u1 - .07, v1 - .48, G - .04), P(u1 - .07, v1 - .07, G - .04), P(u0 + .07, v1 - .07, G - .04), t=t, kier=n)
    S.box(g, "stal", P(u0 + w / 2 - .25, v0 + 1.0, G - .09), t, UP, n, .18, .03, .05)             # klamki
    S.box(g, "stal", P(u0 + w / 2 + .07, v0 + 1.0, G - .09), t, UP, n, .18, .03, .05)
    m = .6; dd = 1.2
    S.box(g, "beton_daszek", P(u0 - m, v1 + .35, 0), t, UP, n, w + 2 * m, .14, dd)                 # daszek
    S.box(g, "obrobka", P(u0 - m - .02, v1 + .49, 0), t, UP, n, w + 2 * m + .04, .03, dd + .02)
    S.box(g, "beton_schody", P(u0 - m, -.25, 0), t, UP, n, w + 2 * m, v0 + .25, 1.3)               # podest
    for s_ in range(1, 4):
        S.box(g, "beton_schody", P(u0 - m, -.25, -1.3 - .3 * (s_ - 1)), t, UP, n, w + 2 * m, v0 + .25 - .15 * s_, .3)


def okno_lekkie(g, P, t, n, u0, u1, v0, v1, pietro, rama):
    """Okno kamienicy (Stary Rynek, zdjęcia ref_stare): ościeże 12 cm, parapet blaszany (góra + czoło), rama w kształcie T
    (słupek + ślemię z naświetlem, typowe okno skrzynkowe kamienic) tylko licem, szyba 3 cm za ramą. ~30 trójkątów zamiast
    ~80 okna bloku 32a — kamienic jest 249 i ~25 tys. okien. rama=False (podwórze): bez ramy, sama szyba w ościeżu."""
    S = B.S; G = B.GL_OSC; w = B.RAMA
    S.quad(g, STYL["opaska"], P(u0, v1, 0), P(u0, v1, G), P(u1, v1, G), P(u1, v1, 0), t=t, kier=-UP)
    S.quad(g, STYL["opaska"], P(u0, v0, 0), P(u0, v1, 0), P(u0, v1, G), P(u0, v0, G), kier=t)
    S.quad(g, STYL["opaska"], P(u1, v0, 0), P(u1, v0, G), P(u1, v1, G), P(u1, v1, 0), kier=-t)
    S.quad(g, "parapet", P(u0 - .03, v0, -.05), P(u1 + .03, v0, -.05), P(u1 + .03, v0, G), P(u0 - .03, v0, G), t=t, kier=UP)
    S.quad(g, "parapet", P(u0 - .03, v0 - .03, -.05), P(u1 + .03, v0 - .03, -.05), P(u1 + .03, v0, -.05), P(u0 - .03, v0, -.05), t=t, kier=n)
    d0 = G; vs = v0 + (v1 - v0) * .72; us = (u0 + u1) / 2
    if rama:
        pasy = [((u0, v0), (u1, v0 + w)), ((u0, v1 - w), (u1, v1)), ((u0, v0 + w), (u0 + w, v1 - w)), ((u1 - w, v0 + w), (u1, v1 - w)),
                ((us - .035, v0 + w), (us + .035, vs - .035)), ((u0 + w, vs - .035), (u1 - w, vs + .035))]
        for (a_, b_) in pasy:
            S.quad(g, STYL["rama"], P(a_[0], a_[1], d0), P(b_[0], a_[1], d0), P(b_[0], b_[1], d0), P(a_[0], b_[1], d0), t=t, kier=n)
    fl = B.POZIOM0 + pietro * B.KOND; k = B.okno_nr[0]; W = u1 - u0
    RW = max(W, 2.2) + .8; ru0 = (u0 + u1) / 2 - RW / 2
    gx0, gx1, gy0, gy1 = u0 + .02, u1 - .02, v0 + .02, v1 - .02
    uv1 = [((x - ru0) / RW + k, (y - fl) / B.KOND + pietro) for x, y in ((gx0, gy0), (gx1, gy0), (gx1, gy1), (gx0, gy1))]
    S.quad(g, "okno", P(gx0, gy0, d0 + .03), P(gx1, gy0, d0 + .03), P(gx1, gy1, d0 + .03), P(gx0, gy1, d0 + .03), uv1=uv1, t=t, kier=n)
    B.okno_nr[0] += 1


def witryna_kamienica(g, P, t, n, u0, u1, v0, v1, pietro):
    """Witryna lokalu w parterze kamienicy (zdjęcia ref_stare: Rynek, Mostowa, Focha): ościeże 20 cm, cokolik pod szybą
    z płyty granitowej, rama drewniana/aluminiowa w kolorze grafitu z naświetlem 0,5 m i jednym słupkiem, szyba z wnętrzem
    lokalu (ten sam materiał „okno” co mieszkania — pokój za szybą zamiast pasków klatki schodowej)."""
    S = B.S; G = .20; w = .07; d0 = G - .06
    S.quad(g, "opaska", P(u0, v1, 0), P(u0, v1, G), P(u1, v1, G), P(u1, v1, 0), t=t, kier=-UP)
    S.quad(g, "opaska", P(u0, v0, 0), P(u0, v1, 0), P(u0, v1, G), P(u0, v0, G), kier=t)
    S.quad(g, "opaska", P(u1, v0, 0), P(u1, v0, G), P(u1, v1, G), P(u1, v1, 0), kier=-t)
    S.quad(g, "cokol4", P(u0, v0, 0), P(u1, v0, 0), P(u1, v0, G), P(u0, v0, G), t=t, kier=UP)          # próg / podokiennik
    vt = v1 - .55; us = (u0 + u1) / 2
    pasy = [((u0, v0), (u1, v0 + w)), ((u0, v1 - w), (u1, v1)), ((u0, v0 + w), (u0 + w, v1 - w)), ((u1 - w, v0 + w), (u1, v1 - w)),
            ((u0 + w, vt - w / 2), (u1 - w, vt + w / 2)), ((us - w / 2, v0 + w), (us + w / 2, vt - w / 2))]
    for (a_, b_) in pasy:
        S.quad(g, "rama_witryny", P(a_[0], a_[1], d0), P(b_[0], a_[1], d0), P(b_[0], b_[1], d0), P(a_[0], b_[1], d0), t=t, kier=n)
    for (a_, b_, kk) in (((u0 + w, v0 + w), (u1 - w, v0 + w), UP), ((u0 + w, v1 - w), (u1 - w, v1 - w), -UP)):   # grubość ramy
        S.quad(g, "rama_witryny", P(a_[0], a_[1], d0), P(b_[0], b_[1], d0), P(b_[0], b_[1], d0 + .05), P(a_[0], a_[1], d0 + .05), kier=kk)
    k = B.okno_nr[0]; RW = (u1 - u0) + .8; ru0 = us - RW / 2
    for (y0, y1, pi) in ((v0 + w, vt, 0), (vt, v1 - w, 0)):
        uv1 = [((x - ru0) / RW + k, (y - 0.0) / max(v1 - v0, 1.0) + pi) for x, y in ((u0 + w, y0), (u1 - w, y0), (u1 - w, y1), (u0 + w, y1))]
        S.quad(g, "okno", P(u0 + w, y0, d0 + .05), P(u1 - w, y0, d0 + .05), P(u1 - w, y1, d0 + .05), P(u0 + w, y1, d0 + .05), uv1=uv1, t=t, kier=n)
    B.okno_nr[0] += 1


def mur_pruski(S, g, a, t, n, L, okna, p0, hk, kond, Hs, rozst, off, k, mat="belka_ciemna"):
    """Spichrze nad Brdą (zdjęcia m22–m26, m33–m35): ciemna konstrukcja ryglowa — słupy 16 cm co ok. 0,85 m (przerwane przy
    oknach), rygle na wysokości stropów, parapetów i nadproży, zastrzały w skrajnych polach każdej kondygnacji.
    Belki 3 cm przed licem (bez wspólnej płaszczyzny z wypełnieniem)."""
    P = lambda u, v, d=0.0: a + t * u + UP * v - n * d
    w = .19; e = .03
    pietra = [(.3, p0)] + [(p0 + f * hk, min(p0 + (f + 1) * hk, Hs)) for f in range(kond - 1)]
    m = max(1, int(round(L / 1.05)))
    slupy = [min(max(i * L / m - w / 2, 0), L - w) for i in range(m + 1)]
    for (y0, y1) in pietra:
        okn = [(u0, u1) for (u0, u1, v0, v1, r, pp) in okna if v0 >= y0 - .05 and v1 <= y1 + .05]
        for u in slupy:
            if any(u0 - w < u < u1 for (u0, u1) in okn): continue
            S.box(g, mat, P(u, y0, 0), t, UP, n, w, y1 - y0, e, bez=("-z",))
        for (u0, u1) in okn:                                       # słupki przy oknach
            for u in (u0 - w, u1):
                if 0 <= u <= L - w: S.box(g, mat, P(u, y0, -.002), t, UP, n, w, y1 - y0, e + .002, bez=("-z",))
    poz = [.3] + [p0 + f * hk for f in range(kond - 1)] + [Hs - w]
    for (u0, u1, v0, v1, r, pp) in okna:
        poz += [v0 - w, v1]
    for v in sorted(set(round(x, 2) for x in poz)):
        if v < .2 or v > Hs - w + .01: continue
        S.box(g, mat, P(0, v, -.005), t, UP, n, L, w, e + .005, bez=("-z",))
    # zastrzały (24.11, IMG_2010 Grodzka 11 i IMG_2013 spichrz holenderski): regularna siatka, zastrzały tylko w skrajnych
    # polach każdej kondygnacji („/” przy lewym narożniku, „\” przy prawym), na długich ścianach (>12 pól) dodatkowo w co
    # szóstym polu; pola z oknem bez zastrzałów. Belki zastrzałów 1 cm przed słupami i ryglami (bez wspólnych płaszczyzn).
    for f_, (y0, y1) in enumerate(pietra):
        okn = [(u0, u1) for (u0, u1, v0, v1, r, pp) in okna if v0 >= y0 - .05 and v1 <= y1 + .05]
        pola_ = [(slupy[i] + w, slupy[i + 1]) for i in range(len(slupy) - 1)]
        for i, (ua, ub) in enumerate(pola_):
            if ub - ua < .3 or y1 - y0 < .8: continue
            if any(u0 - w < ub and u1 > ua for (u0, u1) in okn): continue
            if not (i == 0 or i == len(pola_) - 1 or (len(pola_) > 12 and i % 6 == 3)): continue
            lewo = i < len(pola_) / 2
            ya, yb = (y0 + w, y1 - w) if lewo else (y1 - w, y0 + w)
            A = P(ua, ya, -.01); Bq = P(ub, yb, -.01); dl = float(np.linalg.norm(Bq - A)); tt = (Bq - A) / dl
            nn = nrm(np.cross(tt, n)); S.box(g, mat, A - nn * w / 2, tt, nn, n, dl, w, e + .01, bez=("-z",))


def lukarna(S, g, p2, tt, nin, y, tg, ok, mat, tynk, hmin, dF=.7):
    """Lukarna dwuspadowa na połaci od ulicy: ścianka czołowa z oknem 0,8 × 0,95 m 0,7 m za okapem, policzki do połaci,
    daszek z dachówki z kalenicą prostopadłą do okapu. Pomijana, gdy połać jest za krótka (kopertowy narożnik)."""
    w, hl, dF = 1.3, 1.45, .7
    hF = y + tg * (dF + ok) - .04; yT = hF + hl
    dB = (yT + .5 - y) / tg - ok + .05
    pB = p2 + nin * (dB + .3)
    if hmin(*pB) < yT + .45: return
    n3 = np.array([-nin[0], 0., -nin[1]]); t3 = np.array([-n3[2], 0., n3[0]])          # cross(UP, t3) = n3
    c3 = np.array([p2[0], 0., p2[1]]) - n3 * dF
    FL = c3 - t3 * w / 2 + UP * hF
    P = lambda u, v, d=0.0: FL + t3 * u + UP * v - n3 * d
    S.sciana(g, tynk, FL, t3, w, hl, [(.25, 1.05, .3, 1.25)], uv1_skala=(w, hl))
    okno_lekkie(g, P, t3, n3, .25, 1.05, .3, 1.25, 0, True)
    dS = (yT - y) / tg - ok - dF                                   # policzki: trójkąty od czoła do połaci
    for u_, kk in ((0., -t3), (w, t3)):
        a = P(u_, 0); b = P(u_, hl); c = P(u_, hl, dS)
        if np.dot(np.cross(b - a, c - a), kk) < 0: b, c = c, b
        S.tri_list(g, tynk, [a, b, c], kk, n3, [(0, 0), (0, hl), (dS, hl)], None, [0, 1, 2])
    # daszek: kalenica 0,5 m nad czołem, okap 12 cm poza ściankami
    hr = .5; e = .12
    dR = (yT + hr - y) / tg - ok - dF; dE = (yT - .04 - y) / tg - ok - dF
    R0 = P(w / 2, hl + hr, -e); R1 = P(w / 2, hl + hr, dR)
    for s_ in (-1, 1):
        u_e = w / 2 + s_ * (w / 2 + e)
        E0 = P(u_e, hl - .04, -e); E1 = P(u_e, hl - .04, dE)
        q = [E0, R0, R1, E1] if s_ < 0 else [R0, E0, E1, R1]
        nn = nrm(np.cross(q[1] - q[0], q[3] - q[0]))
        if nn[1] < 0: q = q[::-1]
        S.quad(g, mat, *q, kier=UP)
    a = P(0, hl); b = P(w, hl); c = P(w / 2, hl + hr - .02)              # trójkąt szczytu nad oknem
    S.tri_list(g, tynk, [a, b, c] if np.dot(np.cross(b - a, c - a), n3) > 0 else [a, c, b], n3, t3, [(0, 0), (w, 0), (w / 2, hr)], None, [0, 1, 2])


def ozdoby_sciany(S, g, a, t, n, L, okna, sp, oz, p0, hk, kond, H, att, rozst, ow, oh, opar, wyk, balk, osie):
    """Fasada kamienicy od ulicy (zdjęcia 02–03 Rynek): naczółki nad oknami pięter (na I piętrze trójkątne), płyciny pod
    oknami, lizeny między osiami, wykusz na środkowych osiach albo balkon z kutą balustradą na I piętrze. Wszystko
    wysunięte z lica (≥ 3 cm) — bez wspólnych płaszczyzn z tynkiem."""
    P = lambda u, v, d=0.0: a + t * u + UP * v - n * d
    OP = B.OPASKA; mo = "opaska"
    _rb = str(Path(__file__).resolve().parent.parent / "rynek_bdg")
    if _rb not in sys.path: sys.path.append(_rb)
    import detal as DT
    Fo = DT.LicoProste(S, g, a, t, n, L)
    for (u0, u1, v0, v1, r, pp) in okna:
        if r != "okno_l" or pp < 1: continue
        # 9.12: naczółki z przekroju (detal.py) — gzyms nadokienny z kimą i płytą zamiast prostopadłościanu, nad oknami
        # I p. trójkątny z gzymsami skośnymi; te same wymiary co dawniej (0,13 × 0,13, trójkąt 0,36)
        W_ = (u1 - u0) + 2 * OP + .12; uc = (u0 + u1) / 2
        DT.gzyms(Fo, mo, uc - W_ / 2, uc + W_ / 2, v1 + OP, DT.skala(DT.GZ_NADOKIENNY_LEKKI, .96, 1.6), n_luk=1)
        if pp == 1 and oz.get("trojkat"):                                                                    # trójkątny na I p.
            S.tri_list(g, mo, *(lambda A, Bq, C: ([A, Bq, C] if np.dot(np.cross(Bq - A, C - A), n) > 0 else [A, C, Bq], n, t,
                                                    [(0, 0), (W_, 0), (W_ / 2, .3)], None, [0, 1, 2]))(
                P(uc - W_ / 2 + .1, v1 + OP + .13, -.02), P(uc + W_ / 2 - .1, v1 + OP + .13, -.02), P(uc, v1 + OP + .4, -.02)))
            DT.naczolek(Fo, mo, uc, v1 + OP + .13 - .0, W_, .3, DT.skala(DT.GZ_NADOKIENNY, .35, .8), n_luk=2,
                        kroki_skos=DT.skala(DT.GZ_NADOKIENNY, .45, .7))
        if oz.get("plyciny") and v0 - .55 > 0:
            S.box(g, mo, P(u0 - .04, v0 - .52, 0), t, UP, n, (u1 - u0) + .08, .42, .03, bez=("-z",))
    if oz.get("lizeny") and kond >= 2:
        for u in osie:
            if wyk and any(abs(u - c) < rozst * 1.1 for c in wyk): continue
            S.box(g, mo, P(u - .18, p0 + .12, 0), t, UP, n, .36, H + att - p0 - .7, .07, bez=("-z",))
    if wyk:                                                            # wykusz: piętra 1…ostatnie, wysunięty 0,8 m
        ub0 = min(wyk) - rozst / 2 + .15; ub1 = max(wyk) + rozst / 2 - .15; Wb = ub1 - ub0; D = .8
        y0 = p0 + .25; y1 = H - .3
        o_b = P(ub0, y0, -D); okn = []
        for f in range(1, kond):
            fl = p0 + (f - 1) * hk
            for c in wyk: okn.append((c - ow / 2 - ub0, c + ow / 2 - ub0, fl + opar - y0, fl + opar + oh - y0, "okno_l", f))
        sciana(g, sp["tynk"], o_b, t, n, Wb, y1 - y0, okn, (Wb, y1 - y0))
        for (u_, kk) in ((ub0, -t), (ub1, t)):
            S.quad(g, sp["tynk"], P(u_, y0, 0), P(u_, y0, -D), P(u_, y1, -D), P(u_, y1, 0), kier=kk)
        S.quad(g, mo, P(ub0, y0, 0), P(ub1, y0, 0), P(ub1, y0, -D), P(ub0, y0, -D), kier=-UP)
        S.box(g, "blacha_miedz", P(ub0 - .08, y1, 0), t, UP, n, Wb + .16, .18, D + .1)                      # daszek wykusza
        S.box(g, mo, P(ub0 - .05, y0 - .22, 0), t, UP, n, Wb + .1, .22, D + .06)                           # gzyms podstawy
        for (u_, kk) in ((ub0 + .15, 0), (ub1 - .45, 0)):                                                # wsporniki
            S.box(g, mo, P(u_, y0 - .9, 0), t, UP, n, .3, .68, D - .1)
    if balk is not None:                                               # balkon I piętra: płyta, wsporniki, kuta balustrada
        wb = ow + 1.2; D = .85; fl = p0
        S.box(g, "opaska", P(balk - wb / 2, fl - .16, 0), t, UP, n, wb, .16, D)
        for u_ in (balk - wb / 2 + .15, balk + wb / 2 - .45):
            S.box(g, "opaska", P(u_, fl - .7, 0), t, UP, n, .3, .54, D - .15)
        y_ = fl; hr = 1.0
        rog = [P(balk - wb / 2 + .05, y_, -.05), P(balk - wb / 2 + .05, y_, -(D - .05)), P(balk + wb / 2 - .05, y_, -(D - .05)), P(balk + wb / 2 - .05, y_, -.05)]
        for (p_, q_) in zip(rog, rog[1:]):
            Lq = float(np.linalg.norm(q_ - p_)); tq = (q_ - p_) / Lq; nq = nrm(np.cross(UP, tq))
            S.box(g, "stal_balustrada", p_ + UP * hr - nq * .025, tq, UP, nq, Lq, .05, .05)
            S.box(g, "stal_balustrada", p_ + UP * .12 - nq * .015, tq, UP, nq, Lq, .03, .03)
            for k_ in np.arange(.06, Lq, .12): S.rura(g, "stal_balustrada", p_ + tq * k_, p_ + tq * k_ + UP * hr, .011, seg=4)


def rozklad_wypukly(P):
    """Podział wielokąta na części wypukłe: trójkąty z triangulacji z ograniczeniami łączone parami, dopóki suma jest
    wypukła (Hertel–Mehlhorn). Kamienice w pierzei to zwykle 1–3 części."""
    if P.convex_hull.area <= P.area * 1.02: return [P]
    cz = [t for t in shapely.constrained_delaunay_triangles(P).geoms if t.area > 1e-4]
    zmiana = True
    while zmiana:
        zmiana = False
        for i in range(len(cz)):
            for j in range(i + 1, len(cz)):
                wsp = cz[i].intersection(cz[j])
                if wsp.length < .05: continue
                u = cz[i].union(cz[j]).simplify(.01)
                if u.geom_type == "Polygon" and u.convex_hull.area <= u.area * 1.005:
                    cz[i] = u; cz.pop(j); zmiana = True; break
            if zmiana: break
    return cz


def dach_kamienica(S, g, P, wolne, y, mat, spadek, tynk, kal_max=7.5, ulica=None, rozst=2.2, kominy=True, szczyt=None, belki=None, rzedy=1, z_rynnami=True, poziom=0.0):
    """Dach kamienicy w pierzei: połacie tylko od krawędzi wolnych (ulica, podwórze), nad ścianami przy sąsiedzie szczyt
    (ściana ogniowa w tynku budynku) — jak na zdjęciach Rynku i Focha. Wysokość połaci = y + tg(spadek) · odległość od
    krawędzi (okap 0,35 m poza licem), dach = minimum połaci; powyżej kal_max płaski taras (mansardy dużych kamienic).
    Jedna wolna krawędź → dach pulpitowy (oficyny), wszystkie wolne → kopertowy. Bez wspólnych płaszczyzn (szczyt 2 cm
    w głąb od lica, połacie przecięte dokładnie)."""
    from shapely.geometry import Polygon as Pg, LineString as Ls
    tg = math.tan(math.radians(spadek)); ok = .35
    pts = list(P.exterior.coords)[:-1]; nkr = len(pts)
    kr = []                                                   # (punkt na krawędzi, normalna do środka, wolna)
    for i in range(nkr):
        a_ = np.array(pts[i]); b_ = np.array(pts[(i + 1) % nkr]); L = np.linalg.norm(b_ - a_)
        if L < 1e-6: continue
        tt = (b_ - a_) / L; nin = np.array([-tt[1], tt[0]])           # CCW: do środka po lewej
        kr.append((a_, b_, nin, wolne[i] if i < len(wolne) else True))
    wl = [(a_, nin) for (a_, b_, nin, f) in kr if f]
    if not wl or P.area < 8:
        dach_plaski(S, g, P, y - .02, .3, "papa"); return
    # dziedzina: obrys poszerzony o okap tylko po wolnych stronach
    D = P
    for (a_, b_, nin, f) in kr:
        if f:
            tt = (b_ - a_) / max(np.linalg.norm(b_ - a_), 1e-6)
            D = D.union(Pg([tuple(a_ - tt * ok), tuple(b_ + tt * ok), tuple(b_ + tt * ok - nin * ok), tuple(a_ - tt * ok - nin * ok)]))
    D = D.buffer(0).simplify(.02)
    if D.geom_type != "Polygon": D = max(getattr(D, "geoms", [D]), key=lambda q: q.area)
    hcap = kal_max
    dist = lambda k_, p: float(np.dot(np.asarray(p) - wl[k_][0], wl[k_][1])) + ok        # odległość od okapu krawędzi k
    R_ = 1e4; c0 = np.array(P.centroid.coords[0])

    def pol(nv, c):                                           # półpłaszczyzna {p: nv·p <= c} jako duży wielokąt
        L_ = np.linalg.norm(nv)
        if L_ < 1e-9: return Pg([(c0[0] - R_, c0[1] - R_), (c0[0] + R_, c0[1] - R_), (c0[0] + R_, c0[1] + R_), (c0[0] - R_, c0[1] + R_)]) if c >= 0 else Pg()
        nv = nv / L_; c = c / L_; p0 = nv * c; tt = np.array([-nv[1], nv[0]])
        return Pg([tuple(p0 + tt * R_), tuple(p0 + tt * R_ - nv * R_ * 2), tuple(p0 - tt * R_ - nv * R_ * 2), tuple(p0 - tt * R_)])
    # płaszczyzny: k-ta połać h = tg·(n_k·p − n_k·a_k + ok); taras h = hcap
    lin = [(wl[k_][1] * tg, tg * (ok - float(np.dot(wl[k_][1], wl[k_][0])))) for k_ in range(len(wl))] + [(np.zeros(2), hcap)]
    sciany_h = []
    for i, (nv_i, c_i) in enumerate(lin):
        F = D
        for j, (nv_j, c_j) in enumerate(lin):
            if j == i or F.is_empty: continue
            F = F.intersection(pol(nv_i - nv_j, c_j - c_i))      # h_i <= h_j
        for q in getattr(F, "geoms", [F]):
            if q.is_empty or q.geom_type != "Polygon" or q.area < 1e-4: continue
            for tri in shapely.constrained_delaunay_triangles(q).geoms:
                c3 = [np.array([x, y + float(np.dot(nv_i, (x, z))) + c_i, z]) for x, z in list(tri.exterior.coords)[:3]]
                if np.cross(c3[1] - c3[0], c3[2] - c3[0])[1] < 0: c3[1], c3[2] = c3[2], c3[1]
                nn = nrm(np.cross(c3[1] - c3[0], c3[2] - c3[0])); t3 = nrm(np.cross(UP, nn)) if abs(nn[1]) < .999 else np.array([1., 0., 0.])
                uvq = [(float(np.dot(p_, t3)), float(np.dot(p_, nrm(np.cross(nn, t3))))) for p_ in c3]
                S.tri_list(g, mat if i < len(wl) else "papa", c3, nn, t3, uvq, None, [0, 1, 2])
            sciany_h.append((q, nv_i, c_i))
    # podbitka okapu (pasek D − P) i szczyty nad ścianami przy sąsiedzie
    for q in getattr(D.difference(P), "geoms", [D.difference(P)]):
        if q.is_empty or q.geom_type != "Polygon": continue
        for tri in shapely.constrained_delaunay_triangles(q).geoms:
            c3 = [np.array([x, y - .01, z]) for x, z in list(tri.exterior.coords)[:3]]
            if np.cross(c3[1] - c3[0], c3[2] - c3[0])[1] > 0: c3[1], c3[2] = c3[2], c3[1]
            S.tri_list(g, "deska_podbitka", c3, (0., -1., 0.), (1., 0., 0.), [(p_[0], p_[2]) for p_ in c3], None, [0, 1, 2])
    hmin = lambda x, z: y + min(float(np.dot(nv, (x, z))) + c_ for (nv, c_) in lin)
    # 8.12 (właściciel 22:45: „rynny… detale wszędzie”, „to na pewno by polepszyło realizm”): rynna na każdym okapie
    # wolnej krawędzi i rura spustowa przy końcu elewacji (od 14 m na obu końcach) — rynny.py; w narożniku dwóch okapów
    # rynny dochodzą do siebie
    if z_rynnami:
        import rynny as RY
        for i_k, (a_, b_, nin, f) in enumerate(kr):
            if not f: continue
            pa = (ok + RY.R_RYNNA) if kr[(i_k - 1) % len(kr)][3] else 0.0
            pb = (ok + RY.R_RYNNA) if kr[(i_k + 1) % len(kr)][3] else 0.0
            RY.okap(S, g, np.array([a_[0], y, a_[1]]), np.array([b_[0], y, b_[1]]), np.array([-nin[0], 0., -nin[1]]), ok, poziom,
                    klucz=g, rury="auto", przedluz=(pa, pb))
    # lukarny od ulicy (zdjęcia 02–03: rząd lukarn w dachu nad fasadą od Rynku)
    if ulica is not None:
        for i_k, (a_, b_, nin, f) in enumerate(kr):
            if not f or i_k >= len(ulica) or not ulica[i_k]: continue
            Lk = float(np.linalg.norm(b_ - a_)); tt = (b_ - a_) / max(Lk, 1e-6)
            nk = max(0, int((Lk - 2.4) // (2 * rozst)) + 1)
            for rz in range(rzedy):                               # spichrze (IMG_2009): kilka rzędów lukarn, mijankowo
                for j in range(nk + (rz % 2)):
                    s_ = Lk / 2 + (j - (nk - 1 + rz % 2) / 2) * 2 * rozst
                    if s_ < 1.4 or s_ > Lk - 1.4: continue
                    lukarna(S, g, a_ + tt * s_, tt, nin, y, tg, ok, mat, tynk, hmin, dF=.7 + rz * 2.3)
    # kominy z cegły przy ścianach sąsiadów (i jeden na kalenicy w budynku wolnostojącym)
    if kominy:
        pk = [(a_ + b_) / 2 + nin * .6 for (a_, b_, nin, f) in kr if not f and np.linalg.norm(b_ - a_) > 3]
        if not pk: pk = [np.array(P.representative_point().coords[0])]
        szczyt_h = max(hmin(*p_) for p_ in [np.array(q_) for q_ in P.exterior.coords] + [np.array(P.centroid.coords[0])])
        for p_ in pk[:3]:
            if not P.buffer(-.4).contains(shapely.geometry.Point(*p_)): continue
            h0 = hmin(*p_); top = max(h0 + 1.0, szczyt_h + .7)
            o3 = np.array([p_[0] - .35, h0 - .4, p_[1] - .25])
            S.box(g, "cegla_komin", o3, (1., 0., 0.), UP, (0., 0., 1.), .7, top - h0 + .4, .5)
            S.box(g, "obrobka", o3 + np.array([-.06, top - h0 + .4, -.06]), (1., 0., 0.), UP, (0., 0., 1.), .82, .07, .62)
    for (a_, b_, nin, f) in kr:
        if f: continue
        a2 = a_ + nin * .02; b2 = b_ + nin * .02                   # szczyt 2 cm w głąb (bez wspólnej płaszczyzny z sąsiadem)
        odc = Ls([tuple(a2), tuple(b2)])
        for (q, nv, c_) in sciany_h:
            cz = odc.intersection(q.buffer(.03))
            for seg in getattr(cz, "geoms", [cz]):
                if seg.is_empty or seg.geom_type != "LineString": continue
                (x0, z0), (x1, z1) = seg.coords[0], seg.coords[-1]
                h0 = y + float(np.dot(nv, (x0, z0))) + c_ - .01; h1 = y + float(np.dot(nv, (x1, z1))) + c_ - .01
                if max(h0, h1) - y < .03: continue
                p0, p1 = np.array([x0, y - .05, z0]), np.array([x1, y - .05, z1])
                q0, q1 = np.array([x0, h0, z0]), np.array([x1, h1, z1])
                S.quad(g, szczyt or tynk, p0, p1, q1, q0, kier=np.array([-nin[0], 0., -nin[1]]))
                S.quad(g, szczyt or tynk, p1, p0, q0, q1, kier=np.array([nin[0], 0., nin[1]]))      # od strony strychu/sąsiada (niższy sąsiad)
                if belki:                                                  # szczyt spichrza: słupy co 1,1 m do połaci, rygle co 2,6 m
                    nz = np.array([-nin[0], 0., -nin[1]]); dl = float(np.hypot(x1 - x0, z1 - z0)); tz = (p1 - p0) / max(dl, 1e-6)
                    for u in np.arange(.0, dl, .85):
                        # 24.11: wysokość słupa liczona po niższej krawędzi (u albo u + 0,16) — bez wystawania za połać
                        hu = h0 + (h1 - h0) * min(u, u + .16, key=lambda x: h0 + (h1 - h0) * x / max(dl, 1e-6)) / max(dl, 1e-6) - .08
                        if hu - y < .3: continue
                        S.box(g, belki, p0 + tz * u + UP * .05 + nz * .0, tz, UP, nz, .16, hu - y, .03, bez=("-z",))
                    for v in np.arange(y + 1.3, max(h0, h1), 1.3):
                        us_ = [u for u in np.linspace(0, dl, 60) if h0 + (h1 - h0) * u / max(dl, 1e-6) > v + .2]
                        if len(us_) < 2: continue
                        S.box(g, belki, p0 + tz * us_[0] + UP * (v - y - .05) - nz * .0, tz, UP, nz, us_[-1] - us_[0], .16, .035, bez=("-z",))
                    # 24.11 (IMG_2010): ciemna belka 0,24 m wzdłuż połaci nad końcami słupów (krawędź szczytu jak na zdjęciu,
                    # bez schodków z końców słupów); 1,5 cm przed słupami i ryglami
                    A0 = np.array([x0, h0 - .02, z0]); B0 = np.array([x1, h1 - .02, z1]); dd0 = float(np.linalg.norm(B0 - A0))
                    if dd0 > .3:
                        tt0 = (B0 - A0) / dd0; nn0 = nrm(np.cross(tt0, nz))
                        if nn0[1] < 0: nn0 = -nn0
                        S.box(g, belki, A0 - nn0 * .24 + nz * .015, tt0, nn0, nz, dd0, .24, .035, bez=("-z",))
                    # 24.11 (IMG_2010, Grodzka 11): zastrzały w szczycie — w każdym pasie między ryglami w skrajnym pełnym polu
                    # z lewej („/”) i z prawej („\”); 1 cm przed licem, 1 cm przed ryglami (bez wspólnych płaszczyzn)
                    sl_ = list(np.arange(.0, dl, .85))
                    hu_ = lambda u: h0 + (h1 - h0) * u / max(dl, 1e-6)
                    for v in np.arange(y, max(h0, h1) - 1.3, 1.3):
                        pola_ = [(ua, ub) for ua, ub in zip(sl_, sl_[1:]) if min(hu_(ua), hu_(ub)) > v + 1.3 + .25]
                        if len(pola_) < 3: continue
                        for (ua, ub), lewo in ((pola_[0], True), (pola_[-1], False)):
                            va, vb = (v + .06, v + 1.3 - .16) if lewo else (v + 1.3 - .16, v + .06)
                            A = p0 + UP * .05 + tz * (ua + .16) + UP * (va - y); Bq = p0 + UP * .05 + tz * ub + UP * (vb - y)
                            dd_ = float(np.linalg.norm(Bq - A)); tt_ = (Bq - A) / dd_; nn_ = nrm(np.cross(tt_, nz))
                            S.box(g, belki, A - nn_ * .07 + nz * .01, tt_, nn_, nz, dd_, .14, .035, bez=("-z",))


def _zewn(Q, a, b):
    """Normalna zewnętrzna boku a–b wielokąta Q (x, z)."""
    t = nrm(b - a); n = nrm(np.cross(UP, t))
    m = (a + b) / 2 + n * .3
    return t, (-n if Q.contains(shapely.geometry.Point(m[0], m[2])) else n)


def _boki(Q):
    pts = list(Q.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
        if L > .2:
            t, n = _zewn(Q, a, b); yield a, b, t, n, L


def _plyta(S, g, Q, y0, h, m_gora, m_bok, m_spod):
    """Płyta o obrysie Q (x, z) od y0 do y0+h: góra, spód, boki."""
    for tri in shapely.constrained_delaunay_triangles(Q).geoms:
        c = [np.array([x, 0., z]) for x, z in list(tri.exterior.coords)[:3]]
        if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
        S.tri_list(g, m_gora, [q + UP * (y0 + h) for q in c], (0., 1., 0.), (1., 0., 0.), [(q[0], q[2]) for q in c], None, [0, 1, 2])
        S.tri_list(g, m_spod, [q + UP * y0 for q in (c[0], c[2], c[1])], (0., -1., 0.), (1., 0., 0.), [(q[0], q[2]) for q in (c[0], c[2], c[1])], None, [0, 1, 2])
    for a, b, t, n, L in _boki(Q):
        S.quad(g, m_bok, a + UP * y0, b + UP * y0, b + UP * (y0 + h), a + UP * (y0 + h), t=t, kier=n)


def _przod(P, fk, glebokosc):
    """Część obrysu P do `glebokosc` m od najbardziej wysuniętego punktu w kierunku fk (front)."""
    f = np.array(fk, float); f /= np.linalg.norm(f); pr = np.array([-f[1], f[0]])
    s0 = max(float(np.dot(p, f)) for p in P.exterior.coords)
    A = f * (s0 + 20); B_ = f * (s0 - glebokosc)
    return shapely.geometry.Polygon([tuple(A + pr * 900), tuple(A - pr * 900), tuple(B_ - pr * 900), tuple(B_ + pr * 900)])


def sor_dach(S, g, P, y, fk):
    """Dach SOR (IMG_1727, IMG_1744–1753, lotnicze IMG_1751, zdjęcie z internetu w 17:27): nad przednią częścią budynku
    cofnięta o 2 m kondygnacja techniczna — ciemne przeszklenie z pionowymi szprosami, nad nią płyta lądowiska
    wysunięta 1,2 m poza obrys, jasna; po obwodzie siatka bezpieczeństwa z lameli odchylonych na zewnątrz (to, co z ulicy
    wygląda jak „grzebień”). Oznakowanie lądowiska przyszpitalnego wg ICAO zał. 14: biały krzyż z czerwonym H, biała
    obwódka pola, żółty okrąg przyziemienia. Tylna część budynku zostaje z płaskim dachem z papy."""
    przod = _przod(P, fk, 46.0)
    Qc = P.buffer(-2.0, join_style=2).intersection(przod)
    if Qc.geom_type != "Polygon": Qc = max(Qc.geoms, key=lambda q: q.area)
    Qc = Qc.simplify(.2)
    hc = 3.4
    for a, b, t, n, L in _boki(Qc):                       # 30.11 (o117, o46): kondygnacja techniczna z jasnej blachy, u góry ciemny pas pod płytą
        S.quad(g, "sor_blacha", a + UP * y, b + UP * y, b + UP * (y + hc - .9), a + UP * (y + hc - .9), t=t, kier=n)
        S.quad(g, "market_szklo", a + UP * (y + hc - .9), b + UP * (y + hc - .9), b + UP * (y + hc), a + UP * (y + hc), t=t, kier=n)
    yd = y + hc
    Qd = P.buffer(1.2, join_style=2).intersection(przod)
    if Qd.geom_type != "Polygon": Qd = max(Qd.geoms, key=lambda q: q.area)
    Qd = Qd.simplify(.3)
    _plyta(S, g, Qd, yd, .5, "ladowisko", "szpital_bialy", "beton_daszek")
    yt = yd + .5
    # siatka bezpieczeństwa: lamele co 0,5 m, 1,5 m, odchylone 25° na zewnątrz, rama zewnętrzna
    for a, b, t, n, L in _boki(Qd):
        d = nrm(n * math.cos(math.radians(25)) + UP * math.sin(math.radians(25)))
        a0 = a + UP * (yt - .05)
        for u in np.arange(.25, L, .5):
            S.box(g, "lamele", a0 + t * (u - .02), t, d, n, .04, 1.5, .02, bez=("-y",))
        S.rura(g, "lamele", a0 + d * 1.5, a0 + t * L + d * 1.5, .035, seg=6)
    # oznakowanie na środku płyty
    c = np.array([Qd.centroid.x, 0., Qd.centroid.y]); f = np.array([fk[0], 0., fk[1]], float); f = nrm(f); r = nrm(np.cross(UP, f))
    m = min(14.0, math.sqrt(Qd.area) / 2 - 3.0)
    Kw = lambda u, v, du, dv, mat, dy: S.box(g, mat, c + r * u + f * v + UP * (yt + dy), r, UP, f, du, .012, dv, bez=("-y",))
    for (u0, v0, du, dv) in ((-m, -m, 2 * m, .5), (-m, m - .5, 2 * m, .5), (-m, -m + .5, .5, 2 * m - 1), (m - .5, -m + .5, .5, 2 * m - 1)):
        Kw(u0, v0, du, dv, "ladowisko_krzyz", .01)
    R0, R1 = m * .72, m * .72 + .9                             # żółty okrąg przyziemienia
    kat = np.linspace(0, 2 * math.pi, 49)
    for f0, f1 in zip(kat, kat[1:]):
        P_ = lambda rr, q: c + r * (rr * math.cos(q)) + f * (rr * math.sin(q)) + UP * (yt + .014)
        S.quad(g, "ladowisko_okrag", P_(R0, f0), P_(R0, f1), P_(R1, f1), P_(R1, f0), kier=UP)
    k = m * .45; w = k * .42                                  # biały krzyż (ramiona szer. 0,84k) z czerwonym H
    Kw(-k, -w, 2 * k, 2 * w, "ladowisko_krzyz", .02)
    Kw(-w, -k, 2 * w, k - w, "ladowisko_krzyz", .02); Kw(-w, w, 2 * w, k - w, "ladowisko_krzyz", .02)
    hh, hw = w * .8, w * .6; sw = .3 * hw                    # czerwone H w środku krzyża
    Kw(-hw, -hh, sw, 2 * hh, "ladowisko_krzyz_tlo", .03); Kw(hw - sw, -hh, sw, 2 * hh, "ladowisko_krzyz_tlo", .03)
    Kw(-hw + sw, -sw / 2, 2 * hw - 2 * sw, sw, "ladowisko_krzyz_tlo", .03)
    return Qd


def sor_front(S, g, f, H, sp_drogi=None):
    """Front SOR (IMG_1727, IMG_1744–1751): dwa kremowe skrzydła wysunięte 2,5 m na pełną wysokość, między nimi
    wklęsła, łukowa ściana z szarego panelu (bez prawdziwej nazwy, ZASADY 7.4) i pasem okien nad nią; w parterze
    przeszklony pawilon wejścia pod ciemnym dachem czterospadowym ściętym u góry; przed nim podjazd dla karetek —
    pętla z asfaltu między betonowymi murkami wokół ogrodu (lotnicze IMG_1751)."""
    a, b, t, n, L = f
    w = min(6.0, L * .24); wys = 2.5
    for u in (0.0, L - w):                                    # skrzydła
        S.box(g, "szpital_krem", a + t * u - UP * .25, t, UP, n, w, H + .85, wys, bez=("-z",))
        S.box(g, "obrobka", a + t * (u - .04) + UP * (H + .6) - n * .04, t, UP, n, w + .08, .08, wys + .12)
    u0, u1 = w, L - w; um = (u0 + u1) / 2; pol = (u1 - u0) / 2
    d = lambda u: .25 + (wys - .25) * ((u - um) / pol) ** 2     # wklęsły łuk: przy skrzydłach 2,5 m, w środku 0,25 m
    us = np.linspace(u0, u1, 25)
    dd = lambda u: 2 * (wys - .25) * (u - um) / pol ** 2          # pochodna łuku
    luk = np.concatenate([[0.], np.cumsum([math.hypot(q - p, d(q) - d(p)) for p, q in zip(us, us[1:])])])
    for (v0, v1, mat) in ((7.2, H - 3.4, "napis_sor"), (H - 3.4, H - 1.6, "market_szklo"), (H - 1.6, H + .6, "szpital_krem")):
        pts, nn, tt, uv, uv1 = [], [], [], [], []
        for k_, u in enumerate(us):
            T_ = nrm(t + n * dd(u)); N_ = nrm(n - t * dd(u))
            for v in (v0, v1):
                pts.append(a + t * u + n * d(u) + UP * v); nn.append(N_); tt.append(T_); uv.append((luk[k_], v))
                uv1.append((luk[k_] / luk[-1], (v - v0) / (v1 - v0)))      # napis na całym panelu (tekstury_32a.napis_sor)
        idx = []
        for k_ in range(len(us) - 1):
            i0, i1, i2, i3 = 2 * k_, 2 * k_ + 2, 2 * k_ + 3, 2 * k_ + 1
            if np.dot(np.cross(pts[i1] - pts[i0], pts[i3] - pts[i0]), nn[i0]) < 0: idx += [i0, i3, i2, i0, i2, i1]
            else: idx += [i0, i1, i2, i0, i2, i3]
        S.tri_list(g, mat, pts, nn, tt, uv, uv1, idx)
    for p, q in zip(us, us[1:]):                              # spód i góra łuku
        A = a + t * p; B_ = a + t * q
        for yy, kk in ((7.2, -UP), (H + .6, UP)):
            S.quad(g, "obrobka" if kk[1] > 0 else "szpital_krem", A + UP * yy, B_ + UP * yy, B_ + n * d(q) + UP * yy, A + n * d(p) + UP * yy, kier=kk)
    for p in np.linspace(u0 + 1.2, u1 - 1.2, 6):                # szprosy pasa okien
        S.box(g, "stal", a + t * (p - .04) + n * (d(p) + .02) + UP * (H - 3.4), t, UP, n, .08, 1.8, .06)
    # przeszklony pawilon wejścia
    S.box(g, "market_szklo", a + t * (u0 - 1) - UP * .25, t, UP, n, u1 - u0 + 2, 4.25, 7.0, bez=("-z",))
    for p in np.linspace(u0 - 1, u1 + 1, 7):
        S.box(g, "stal", a + t * (p - .05) + n * 7.0, t, UP, n, .1, 4.0, .06)
    # ciemny dach czterospadowy ścięty u góry, okap na +5,0, szczyt +6,1, wysunięty 9,5 m
    x0, x1, zz = u0 - 3.5, u1 + 3.5, 9.5; y0, y1, ins = 5.0, 6.1, 2.6
    E = lambda u, v, yy: a + t * u + n * v + UP * yy
    e0, e1, e2, e3 = E(x0, 0, y0), E(x1, 0, y0), E(x1, zz, y0), E(x0, zz, y0)
    g0, g1, g2, g3 = E(x0 + ins, 0, y1), E(x1 - ins, 0, y1), E(x1 - ins, zz - ins, y1), E(x0 + ins, zz - ins, y1)
    S.quad(g, "dach_ciemny", e3, e2, g2, g3, kier=nrm(n + UP))
    S.quad(g, "dach_ciemny", e2, e1, g1, g2, kier=nrm(t + UP))
    S.quad(g, "dach_ciemny", e0, e3, g3, g0, kier=nrm(-t + UP))
    S.quad(g, "dach_ciemny", g0, g3, g2, g1, kier=UP)
    S.quad(g, "beton_daszek", e0, e1, e2, e3, kier=-UP)
    for (p, q, nn) in ((e3, e2, n), (e2, e1, t), (e0, e3, -t)):        # blenda okapu 0,35 m
        S.quad(g, "obrobka", p - UP * .35, q - UP * .35, q, p, kier=nn)
    for uu in np.linspace(x0 + .5, x1 - .5, 6):
        S.rura(g, "stal", E(uu, zz - .6, 0), E(uu, zz - .6, y0 - .35), .14, seg=8)
    # pod dachem jezdnia dojazdowa z asfaltu do samych drzwi (nie trawnik, nie drzewa) — teren wycięty
    S.quad(g, "asfalt", E(x0, -.05, .005), E(x1, -.05, .005), E(x1, 9.6, .005), E(x0, 9.6, .005), kier=UP)
    S.wyciecia = getattr(S, "wyciecia", []) + [shapely.geometry.Polygon([(q[0], q[2]) for q in (E(x0, -.05, 0), E(x1, -.05, 0), E(x1, 9.6, 0), E(x0, 9.6, 0))])]
    # podjazd: półpierścień R 14–20 m, murki 1,0 m po obu stronach (przerwy tam, gdzie dochodzą drogi z OSM), ogród w środku;
    # teren pod podjazdem i ogrodem wycięty (S.wyciecia -> osiedle.MODELE), żeby jezdnie i pasy nie prześwitywały
    c = a + t * (L / 2) + n * 9.5; R0, R1 = 14.0, 20.0
    kat = np.linspace(0, math.pi, 28)
    P_ = lambda r, f_: c + t * (r * math.cos(f_)) + n * (r * math.sin(f_))
    drogi = sp_drogi or []
    przy_drodze = lambda q: any(dr.distance(shapely.geometry.Point(q[0], q[2])) < 3.2 for dr in drogi)
    for f0, f1 in zip(kat, kat[1:]):
        S.quad(g, "asfalt", P_(R0 - .25, f0) + UP * .005, P_(R0 - .25, f1) + UP * .005, P_(R1 + .25, f1) + UP * .005, P_(R1 + .25, f0) + UP * .005, kier=UP)
        for r in (R0 - .25, R1):
            A_, B_ = P_(r, f0), P_(r, f1); tt = nrm(B_ - A_)
            if przy_drodze((A_ + B_) / 2): continue
            S.box(g, "beton_daszek", A_ - tt * .02, tt, UP, nrm(np.cross(tt, UP)), float(np.linalg.norm(B_ - A_)) + .04, .95, .25, bez=("-y",))
        A_, B_ = P_(R0 - .25, f0) + UP * .08, P_(R0 - .25, f1) + UP * .08
        tri = [c + UP * .08, A_, B_]
        if np.cross(tri[1] - tri[0], tri[2] - tri[0])[1] < 0: tri = [tri[0], tri[2], tri[1]]
        S.tri_list(g, "trawa", tri, (0., 1., 0.), (1., 0., 0.), [(q[0], q[2]) for q in tri], None, [0, 1, 2])
    S.wyciecia = getattr(S, "wyciecia", []) + [shapely.geometry.Polygon([(q[0], q[2]) for q in [P_(R1 + .25, f_) for f_ in kat] + [c]]).buffer(0)]


# 25.11 20:29–20:30 (właściciel: „tyle zdjęć tego marketu… wejście, gdzie jest… wszystkie szczegóły?”; m02 10.2025, m21,
# m22, m25): wejście „26” pod przeszkleniem przy zachodnim końcu frontu, obok białej wieży — oś drzwi (= oś przeszklenia) tyle metrów od końca b.
# Ta sama liczba wyznacza BraxBydgoszcz.SklepFront (hala sklepu za drzwiami; test_sklep_w_markecie_i_maska_trawy).
MARKET_WEJSCIE_B = 9.65


def market_front(S, g, f, H, att, glowny=True, k_=0, P_obrys=None):
    """Front marketu. Główny (najdłuższy, od parkingu) wg zdjęć m02/m21/m22/m25 — market_front_glowny. Pozostałe fronty od
    północy (cofnięta część przy uliczce, m22/m19): podcień 3 m ze słupami, banery, żółte słupki."""
    a, b, t, n, L = f
    if glowny:
        market_front_glowny(S, g, f, H, att, P_obrys); return
    yk = 4.2 + .03 * k_                                   # kolejne fronty minimalnie wyżej — bez wspólnych płaszczyzn na narożach
    S.box(g, "market_elewacja", a + UP * yk, t, UP, n, L, .35, 3.0, bez=("-z",))
    S.box(g, "slup_grafit", a + UP * (yk - .02) + n * 2.95, t, UP, n, L, .4, .08)          # obróbka krawędzi podcienia (grafit)
    for u in np.arange(3.0, L - 1.0, 6.0):                  # słupy podcienia: grafit (właściciel 20:25 — odróżnić od jasnej elewacji)
        S.rura(g, "slup_grafit", a + t * u + n * 2.7, a + t * u + n * 2.7 + UP * yk, .22, seg=16)
        S.rura(g, "stal_ocynk", a + t * u + n * 2.7 + UP * .12, a + t * u + n * 2.7 + UP * .42, .26, seg=16)   # stalowa stopa
    # 8.12 03:01 (właściciel: „kto ci kazał robić samochodziki, kwadraty… zakupy z dowozem”): bez rysowanych banerów
    for u in np.arange(2.0, L - 2.0, 1.6):
        S.rura(g, "slupek_zolty", a + t * u + n * 3.45, a + t * u + n * 3.45 + UP * .9, .08, seg=8)


def market_uklad(L):
    """Podział frontu głównego wzdłuż u (od wschodniego końca a, metry): pilastry, przęsła, „26”, przeszklenie, pas szkła,
    biała wieża, oś drzwi. m21: 5 przęseł z banerami i oknami pasmowymi; pilaster z „26”, przeszklenie ~5,7 m nad
    wejściem (drzwi w jego osi), wąski pionowy pas szkła i pełna biała ściana wieży (~5,2 m) do narożnika.
    dw — pół szerokości wnęki wejścia, dp — pół szerokości przedsionka do hali, gl — głębokość wnęki."""
    uW = L - 5.2; uP = L - 6.8; uG0 = L - 12.5; u26 = uG0 - .8
    pil = [(.05, .5)]; ow = (u26 - .5 - 4 * .45) / 5
    for i in range(4): u_ = pil[-1][1] + ow; pil.append((u_, u_ + .45))
    pil.append((u26, uG0))
    przesla = [(pil[i][1], pil[i + 1][0]) for i in range(5)]
    return dict(uW=uW, uP=uP, uG0=uG0, uG1=uP, u26=u26, pil=pil, przesla=przesla, ud=L - MARKET_WEJSCIE_B, dw=(uP - uG0) / 2 - .12, dp=1.6, gl=1.2)


def market_przedsionek(S, g, f):
    """Przedsionek marketu (właściciel 8.12 21:07–21:15: „wejście → przedsionek: lastryko, sufit kasetonowy z kwadratowymi
    lampami, po prawej sklepik GSM z gadżetami, po lewej stojak z gazetką → rozsuwane drzwi → hala”). Na całą szerokość wnęki
    wejścia (ok. 5,5 m), od witryny (1,2 m w głębi) do frontu hali sklepu (4,8 m — BraxSupermarket.WOsiedlu), wysokość 3,0 m.
    Wchodzącemu (twarzą w głąb budynku, −n) prawa ręka to +t (ku białej wieży)."""
    a_, b_, t_, n_, L_ = f; U_ = market_uklad(L_)
    u0, u1, d0, d1, hh = U_["ud"] - U_["dw"], U_["ud"] + U_["dw"], U_["gl"] + .02, 4.8, 3.0
    Pq = lambda u, d, y: a_ + t_ * u - n_ * d + UP * y
    S.quad(g, "lastryko", Pq(u0, d0, .145), Pq(u1, d0, .145), Pq(u1, d1, .145), Pq(u0, d1, .145), t=t_, kier=UP)      # lastryko
    for (uu, kk) in ((u0, t_), (u1, -t_)):                                                                           # ściany boczne
        S.quad(g, "mk_sciana", Pq(uu, d0, .12), Pq(uu, d1, .12), Pq(uu, d1, hh), Pq(uu, d0, hh), kier=kk)
        S.box(g, "rama_ciemna", Pq(uu, d0, .12), -n_, UP, kk, d1 - d0, .1, .025)                                      # cokolik
    S.quad(g, "mk_sciana", Pq(u0, d0, 2.95), Pq(u1, d0, 2.95), Pq(u1, d0, hh), Pq(u0, d0, hh), kier=-n_)            # pas nad witryną od środka
    # sufit kasetonowy: płyty 0,6 × 0,6 w siatce z białych profili, co druga kaseta w osi — kwadratowa oprawa LED
    S.quad(g, "market_bialy", Pq(u0, d0, hh), Pq(u1, d0, hh), Pq(u1, d1, hh), Pq(u0, d1, hh), t=t_, kier=-UP)
    nu, nd = max(2, int(round((u1 - u0) / .6))), max(2, int(round((d1 - d0) / .6)))
    su, sd = (u1 - u0) / nu, (d1 - d0) / nd
    for i in range(1, nu):
        S.box(g, "market_rama", Pq(u0 + i * su - .025, d0, hh - .06), -n_, UP, t_, d1 - d0, .06, .05, bez=("+y",))
    for j in range(1, nd):
        S.box(g, "market_rama", Pq(u0, d0 + j * sd - .025, hh - .06), t_, UP, -n_, u1 - u0, .06, .05, bez=("+y",))
    for i in range(nu):
        for j in range(nd):
            if (i + j) % 2 or i in (0, nu - 1): continue
            c0, c1 = u0 + i * su + .06, d0 + j * sd + .06
            S.quad(g, "mk_oprawa", Pq(c0, c1, hh - .025), Pq(c0 + su - .12, c1, hh - .025), Pq(c0 + su - .12, c1 + sd - .12, hh - .025), Pq(c0, c1 + sd - .12, hh - .025), t=t_, kier=-UP)
    # po prawej: sklepik GSM — lada z gablotą, ściana z towarem (gadżety ze skanów Poly Haven), szyld
    ug = u1 - .03
    S.quad(g, "gsm_sciana", Pq(ug, d0 + .35, 1.24), Pq(ug, d1 - .35, 1.24), Pq(ug, d1 - .35, 2.35), Pq(ug, d0 + .35, 2.35), uv1=[(1, 0), (0, 0), (0, 1), (1, 1)], kier=-t_)
    S.quad(g, "gsm_szyld", Pq(ug, d0 + .35, 2.45), Pq(ug, d1 - .35, 2.45), Pq(ug, d1 - .35, 2.85), Pq(ug, d0 + .35, 2.85), uv1=[(1, 0), (0, 0), (0, 1), (1, 1)], kier=-t_)
    lu0 = u1 - .62; ld0, ld1 = d0 + .5, d1 - .5
    S.box(g, "rama_ciemna", Pq(lu0, ld0, .12), -n_, UP, t_, ld1 - ld0, .8, .6)                                       # lada
    S.box(g, "mk_szyba", Pq(lu0 - .01, ld0 - .01, .92), -n_, UP, t_, ld1 - ld0 + .02, .28, .62)                         # gablota
    S.box(g, "market_rama", Pq(lu0 - .02, ld0 - .02, 1.2), -n_, UP, t_, ld1 - ld0 + .04, .03, .64)                     # blat gabloty
    # po lewej: stojak z gazetką promocyjną (4 kieszenie schodkowo, rama z rurek)
    us0, ds0 = u0 + .08, d0 + 1.2
    for k_ in range(4):
        y_ = .45 + k_ * .38; dd_ = .05 + k_ * .06
        S.quad(g, "gazetka", Pq(us0 + dd_, ds0, y_), Pq(us0 + dd_, ds0 + .9, y_), Pq(us0 + dd_ + .04, ds0 + .9, y_ + .34), Pq(us0 + dd_ + .04, ds0, y_ + .34),
               uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=t_)
        S.rura(g, "stal_ocynk", Pq(us0 + dd_ + .06, ds0, y_ + .08), Pq(us0 + dd_ + .06, ds0 + .9, y_ + .08), .008, seg=5)
    for dd in (ds0 - .02, ds0 + .92):
        S.rura(g, "stal_ocynk", Pq(us0 + .02, dd, .12), Pq(us0 + .3, dd, 1.95), .012, seg=6)
    # rozsuwane drzwi do hali (otwarte): dwa skrzydła szklane w aluminiowych ramach przy bokach, nad nimi kaseta napędu
    for (ua, ub) in ((u0 + .25, u0 + 1.25), (u1 - 1.25, u1 - .25)):
        S.box(g, "mk_szyba", Pq(ua + .05, d1 - .12, .2), t_, UP, -n_, ub - ua - .1, 2.08, .02)
        for uu in (ua, ub - .05):
            S.box(g, "market_rama", Pq(uu, d1 - .14, .14), t_, UP, -n_, .05, 2.2, .06)
        for yy in (.14, 2.3):
            S.box(g, "market_rama", Pq(ua, d1 - .14, yy), t_, UP, -n_, ub - ua, .06, .06)
    S.box(g, "market_rama", Pq(u0, d1 - .2, 2.36), t_, UP, -n_, u1 - u0, .22, .2)


def market_pergola(S, g, P, U, yt, t, n):
    """9.12 (Street View 10.2025, m0 w powiększeniu): pergola na dachu nad całym frontem od wschodniego końca do
    przeszklenia nad wejściem. Słupki 0,45 × 0,45 m w osiach pilastrów (z przodu i 3,7 m w głębi), na nich ciągła szara
    belka frontowa (lico 2 cm za licem ściany, 0,9 m wysoka) i lżejsza belka tylna, poprzeczki nad słupkami; pod belkami
    lamele przeciwsłoneczne co 0,46 m (40 cm szerokie), prostopadłe do frontu, pochylone 45° — z parkingu widać je jako ząbki
    z prześwitem."""
    u0, u1 = .05, U["uG0"] - .15
    yb0, yb1 = yt + .62, yt + 1.52                 # belka frontowa: spód, wierzch
    D0, D1 = .02, 3.7                              # lico belki frontowej / tylnej (w głąb od lica ściany)
    osie = [(p0_ + p1_) / 2 for (p0_, p1_) in U["pil"][:-1]] + [u1 - .25]
    for c in osie:
        for d0 in (D0 + .05, D1 - .45):
            S.box(g, "market_pergola", P(c - .22, yt + .05, d0 + .45), t, UP, n, .44, yb0 - yt - .05, .45, bez=("-y",))
        S.box(g, "market_pergola", P(c - .1, yb1 - .3, D1 - .45), t, UP, n, .2, .3, D1 - .45 - D0 - .55, bez=("-z", "+z"))
    S.box(g, "market_pergola", P(u0, yb0, D0 + .55), t, UP, n, u1 - u0, yb1 - yb0, .55)
    S.box(g, "market_pergola", P(u0, yb0 + .3, D1), t, UP, n, u1 - u0, yb1 - yb0 - .3, .45)
    a_ = math.radians(45); e1 = t * math.cos(a_) + UP * math.sin(a_); e2 = -t * math.sin(a_) + UP * math.cos(a_)
    yc = yb0 - .2; dl = D1 - .45 - (D0 + .55)
    for u in np.arange(u0 + .3, u1 - .1, .46):
        if any(abs(u - c) < .32 for c in osie): continue
        o = P(u, yc, D1 - .45) - e1 * .2 - e2 * .015
        S.box(g, "market_lamela", o, e1, e2, n, .4, .03, dl, bez=("-z", "+z"))


def _wozek(S, g, o, t, n):
    """Wózek sklepowy (m25): kosz z siatki zwężany ku dołowi, rama z rurki, rączka, podwozie, 4 kółka. o — tylny lewy róg na
    ziemi, t — kierunek jazdy, n — w bok."""
    K = lambda x, y, z: o + t * x + UP * y + n * z
    g0 = [K(0, .98, 0), K(.88, .98, .04), K(.88, .98, .50), K(0, .98, .54)]            # góra kosza (przód węższy)
    d0 = [K(.16, .46, .05), K(.76, .46, .08), K(.76, .46, .46), K(.16, .46, .49)]      # dno kosza
    for i in range(4):
        j = (i + 1) % 4
        S.rura(g, "stal_ocynk", g0[i], g0[j], .012, seg=5); S.rura(g, "stal_ocynk", d0[i], d0[j], .01, seg=5); S.rura(g, "stal_ocynk", g0[i], d0[i], .01, seg=5)
        kk = nrm(np.cross(g0[j] - g0[i], UP))
        S.quad(g, "wozek_siatka", d0[i], d0[j], g0[j], g0[i], kier=kk); S.quad(g, "wozek_siatka", d0[j], d0[i], g0[i], g0[j], kier=-kk)
    S.quad(g, "wozek_siatka", d0[0], d0[1], d0[2], d0[3], kier=UP); S.quad(g, "wozek_siatka", d0[3], d0[2], d0[1], d0[0], kier=-UP)
    S.rura(g, "wozek_raczka", K(-.1, 1.04, 0), K(-.1, 1.04, .54), .02, seg=6)                                        # rączka
    for z in (0, .54):
        S.rura(g, "stal_ocynk", K(-.1, 1.04, z), K(0, .98, z), .012, seg=5); S.rura(g, "stal_ocynk", K(-.02, 1.0, z), K(.08, .16, z + (.03 if z == 0 else -.03)), .014, seg=5)
    for z in (.03, .51):
        S.rura(g, "stal_ocynk", K(.08, .16, z), K(.78, .16, .1 if z < .2 else .44), .014, seg=5)
    S.rura(g, "stal_ocynk", K(.78, .16, .1), K(.78, .16, .44), .014, seg=5); S.rura(g, "stal_ocynk", K(.5, .16, .07), K(.5, .46, .07), .01, seg=5)
    S.rura(g, "stal_ocynk", K(.5, .16, .47), K(.5, .46, .47), .01, seg=5)
    for (x, z) in ((.1, .03), (.1, .51), (.76, .1), (.76, .44)):
        S.rura(g, "opona", K(x, .06, z - .018), K(x, .06, z + .018), .06, seg=10); S.rura(g, "stal_ocynk", K(x, .06, z), K(x, .16, z), .01, seg=4)


def market_front_glowny(S, g, f, H, att, P_obrys=None):
    """Front główny marketu od parkingu (właściciel 20:29–20:30 „tyle zdjęć… wszystkie szczegóły?”; m21 w powiększeniu, m25,
    m22, IMG_2192/2193 z 10.2025):
    • beżowe płyty do +8,3 m, pilastry między przęsłami; nad dachem RAMA: słupki w osiach pilastrów i szara belka
      (IMG_2192: przez ramę widać niebo) — bez podcienia i bez pergoli z lamelami;
    • 5 przęseł: parter cofnięty 20 cm — kremowa ściana z plakatami w białym obramieniu, w 4. przęśle biała brama, nad
      parterem baner z białym pasem (+3,05…+5,15), na piętrze okno pasmowe (+5,4…+6,8, białe ramy);
    • pilaster z białą tabliczką „26”; przeszklenie z białymi poziomymi lamelami od +3,1 do +10,0; pod nim wejście na całą
      szerokość przeszklenia: witryna z ciemnego szkła 1,2 m w głębi, drzwi przesuwne w osi (otwarte — przejście do hali),
      z prawej niebieski bankomat;
    • pas szkła w białych ramach i biała wieża (pełna ściana, 12,4 m) do narożnika;
    • przed 5. przęsłem przyczepa z zapiekankami, przy pilastrze „26” wózki i czerwona skrzynka (m25), żółte słupki 2 m
      od elewacji, znak P na słupku przed frontem;
    • szyld właściciela na szczycie ściany przed ramą, prawym końcem przy przeszkleniu (m21); rotunda na wschodnim końcu."""
    import budki
    a, b, t, n, L = f
    U = market_uklad(L); uW, uP, uG0, uG1, u26, ud, dw, gl = (U[k] for k in ("uW", "uP", "uG0", "uG1", "u26", "ud", "dw", "gl"))
    P = lambda u, v, d=0.0: a + t * u + UP * v - n * d            # d > 0: w głąb budynku, d < 0: przed elewacją
    yt = H + .1; Y0 = -.25; T = "market_plytki"; yr = yt + 1.65     # yt: szczyt ściany z płyt, yr: wierzch ramy nad dachem
    okna = [(u0_ + .15, u1_ - .15) for (u0_, u1_) in U["przesla"]]; OV0, OV1 = 5.4, 6.8
    # ściana z płyt: otwory parteru, okna piętra, cała część od przeszklenia do narożnika (osobne elementy niżej)
    otw = [(u0_, u1_, 0, 2.75 - Y0) for (u0_, u1_) in U["przesla"]] + [(o0, o1, OV0 - Y0, OV1 - Y0) for (o0, o1) in okna] + [(uG0, L, 0, yt - Y0)]
    S.sciana(g, T, P(0, Y0), t, L, yt - Y0, otw, uv1_skala=(L, yt - Y0))
    S.quad(g, "tynk_attyka", P(0, H, .3), P(uG0, H, .3), P(uG0, yt, .3), P(0, yt, .3), t=t, kier=-n)      # ściana od strony dachu
    S.box(g, "obrobka", P(0, yt, .32), t, UP, n, uG0, .05, .48)                                                 # obróbka szczytu ściany
    for (p0_, p1_) in U["pil"]:                                    # pilastry 10 cm przed licem
        S.box(g, T, P(p0_, Y0, 0), t, UP, n, p1_ - p0_, yt - Y0, .1, bez=("-z",))
    # 9.12 (właściciel: „najgorsze gówno… ma być sztos”; Street View 10.2025 m0/m1/m4): na dachu wzdłuż całego frontu pergola —
    # krótkie słupki w osiach pilastrów, ciągła szara belka w licu ściany i lamele przeciwsłoneczne pod nią (prześwit nieba)
    market_pergola(S, g, P, U, yt, t, n)
    # --- parter przęseł: ościeża, kremowa ściana w białym obramieniu, plakaty; 4. przęsło — biała brama (m21)
    for i, (o0, o1) in enumerate(U["przesla"]):
        for q, kk in (((P(o0, Y0), P(o0, 2.75), P(o0, 2.75, .2), P(o0, Y0, .2)), t), ((P(o1, Y0), P(o1, 2.75), P(o1, 2.75, .2), P(o1, Y0, .2)), -t),
                      ((P(o0, 2.75), P(o1, 2.75), P(o1, 2.75, .2), P(o0, 2.75, .2)), -UP)):
            S.quad(g, T, *q, kier=kk)
        S.quad(g, "market_parter", P(o0, Y0, .2), P(o1, Y0, .2), P(o1, 2.75, .2), P(o0, 2.75, .2), t=t, kier=n)
        S.box(g, "market_bialy", P(o0, 2.75, 0), t, UP, n, o1 - o0, .14, .08, bez=("-z",))                      # biały pas pod banerem
        # 9.12 (m2/m3, 10.2025): baner na całe przęsło między parterem a oknem piętra (+2,92…+5,28), w aluminiowej ramie
        # 4 cm przed licem; obraz: zdjęcia towaru (skany Poly Haven CC0) i hasła jak na zdjęciach, bez nazwy sieci
        S.box(g, "market_rama", P(o0 + .04, 2.92, -.005), t, UP, n, o1 - o0 - .08, 2.36, .045, bez=("-z",))
        S.quad(g, "baner_f%d" % (i + 1), P(o0 + .08, 2.96, -.075), P(o1 - .08, 2.96, -.075), P(o1 - .08, 5.24, -.075), P(o0 + .08, 5.24, -.075),
               uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
        if i == 3:                                                      # biała brama na całe przęsło (m21), podział na 3 pola
            S.box(g, "market_bialy", P(o0 + .12, 0, .2), t, UP, n, o1 - o0 - .24, 2.6, .08, bez=("-z", "-y"))
            for j in (1, 2): S.box(g, "obrobka", P(o0 + .12 + j * (o1 - o0 - .24) / 3 - .01, 0, .12), t, UP, n, .02, 2.6, .012, bez=("-z", "-y"))
            # m2: na bramie napis powitalny (bez nazwy sieci i miasta z oryginału)
            S.quad(g, "market_witamy", P(o0 + .9, 1.1, .085), P(o1 - .9, 1.1, .085), P(o1 - .9, 2.1, .085), P(o0 + .9, 2.1, .085),
                   uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
            continue
        # 9.12 (m3, 10.2025): na parterze po dwa plakaty z jedzeniem w białych ramach zatrzaskowych (ok. 1,15 × 0,85 m, dół +1,25)
        for j in range(2):
            if i == 4 and j == 1: continue                              # m21: biała ściana przy „26” (wózki, skrzynka)
            c_ = o0 + (j + .5) * (o1 - o0) / 2; k_ = 1 + (i * 2 + j) % 6
            S.box(g, "market_rama", P(c_ - .6, 1.2, .2), t, UP, n, 1.2, .95, .03, bez=("-z",))
            S.quad(g, "plakat_m%d" % k_, P(c_ - .56, 1.24, .145), P(c_ + .56, 1.24, .145), P(c_ + .56, 2.11, .145), P(c_ - .56, 2.11, .145),
                   uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    # --- okna pasmowe piętra: ościeża, szkło, biała rama (5 kwater, nadświetle), parapet
    for (o0, o1) in okna:
        v0_, v1_ = OV0, OV1
        for q, kk in (((P(o0, v0_), P(o0, v1_), P(o0, v1_, .15), P(o0, v0_, .15)), t), ((P(o1, v0_), P(o1, v1_), P(o1, v1_, .15), P(o1, v0_, .15)), -t),
                      ((P(o0, v1_), P(o1, v1_), P(o1, v1_, .15), P(o0, v1_, .15)), -UP), ((P(o0, v0_), P(o1, v0_), P(o1, v0_, .15), P(o0, v0_, .15)), UP)):
            S.quad(g, T, *q, kier=kk)
        S.quad(g, "market_szklo", P(o0, v0_, .15), P(o1, v0_, .15), P(o1, v1_, .15), P(o0, v1_, .15), t=t, kier=n)
        # 9.12 (m3 w powiększeniu): 4 kwatery w poziomie, 3 rzędy (górny niższy), białe ramy
        for v_ in (v0_, v1_ - .07, v0_ + .5, v0_ + 1.0):
            S.box(g, "market_rama", P(o0, v_, .15), t, UP, n, o1 - o0, .07, .07, bez=("-z",))
        for j in range(5):
            S.box(g, "market_rama", P(o0 + j * (o1 - o0) / 4 - (0 if j == 0 else (.07 if j == 4 else .035)), v0_, .15), t, UP, n, .07, v1_ - v0_, .07, bez=("-z",))
        S.box(g, "obrobka", P(o0 - .05, v0_ - .05, 0), t, UP, n, o1 - o0 + .1, .05, .07, bez=("-z",))
    # --- „26”: biała tabliczka z granatowymi cyframi na pilastrze przy przeszkleniu (m21)
    c26 = (u26 + uG0) / 2
    S.quad(g, "numer_26", P(c26 - .3, 2.72, -.125), P(c26 + .3, 2.72, -.125), P(c26 + .3, 3.32, -.125), P(c26 - .3, 3.32, -.125),
           uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    # --- przeszklenie nad wejściem (u uG0…uG1, +3,1…+10,0): szkło 12 cm w głębi, białe poziome lamele co 0,32 m, słupki
    yg = yr
    # lamele i słupki w teksturze z mipmapami (ZASADA: cienkie pasy z geometrii migoczą), z geometrii tylko rama boczna
    S.quad(g, "market_lamele", P(uG0, 3.1, .145), P(uG1, 3.1, .145), P(uG1, yg, .145), P(uG0, yg, .145), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    for u_ in (uG0, uG1 - .1):
        S.box(g, "market_rama", P(u_, 3.1, .12), t, UP, -n, .1, yg - 3.1, .16)
    S.box(g, "market_rama", P(uG0, 2.95, .12), t, UP, -n, uG1 - uG0, .19, .17)                     # dolna belka (nad wejściem)
    S.box(g, "market_rama", P(uG0 - .02, yg, 1.4), t, UP, n, uG1 - uG0 + .04, .14, 1.45)             # daszek przeszklenia
    S.quad(g, T, P(uG0, H, 1.4), P(uG1, H, 1.4), P(uG1, yg, 1.4), P(uG0, yg, 1.4), t=t, kier=-n)    # tył części nad dachem
    S.quad(g, T, P(uG0, yt, .12), P(uG0, yt, 1.4), P(uG0, yg, 1.4), P(uG0, yg, .12), kier=-t)       # bok nad dachem
    # --- wejście pod przeszkleniem: wnęka na całą szerokość, witryna z ciemnego szkła, drzwi w osi (m21)
    for (u0_, u1_) in ((uG0, ud - dw), (ud + dw, uG1)):
        S.quad(g, "market_bialy", P(u0_, Y0), P(u1_, Y0), P(u1_, 2.95), P(u0_, 2.95), t=t, kier=n)
    for q, kk in (((P(ud - dw, Y0), P(ud - dw, 2.95), P(ud - dw, 2.95, gl), P(ud - dw, Y0, gl)), t),
                  ((P(ud + dw, Y0), P(ud + dw, 2.95), P(ud + dw, 2.95, gl), P(ud + dw, Y0, gl)), -t),
                  ((P(ud - dw, 2.95), P(ud + dw, 2.95), P(ud + dw, 2.95, gl), P(ud - dw, 2.95, gl)), -UP)):
        S.quad(g, "market_bialy", *q, kier=kk)
    for (u0_, u1_) in ((ud - dw, ud - 1.2), (ud + 1.2, ud + dw)):                            # stałe szyby obok drzwi
        S.quad(g, "szyba_drzwi", P(u0_, .12, gl + .03), P(u1_, .12, gl + .03), P(u1_, 2.6, gl + .03), P(u0_, 2.6, gl + .03), t=t, kier=n)
        S.box(g, "market_rama", P((u0_ + u1_) / 2 - .03, .12, gl), t, UP, -n, .06, 2.48, .06)
    S.quad(g, "szyba_drzwi", P(ud - dw, 2.6, gl + .03), P(ud + dw, 2.6, gl + .03), P(ud + dw, 2.95, gl + .03), P(ud - dw, 2.95, gl + .03), t=t, kier=n)     # nadświetle
    S.quad(g, "market_rama", P(ud - dw, 2.6, gl + .01), P(ud + dw, 2.6, gl + .01), P(ud + dw, 2.95, gl + .01), P(ud - dw, 2.95, gl + .01), t=t, kier=-n)
    S.box(g, "market_rama", P(ud - dw, 2.57, gl), t, UP, -n, 2 * dw, .07, .08)
    for u_ in (ud - dw + .04, ud - 1.2, ud + 1.2, ud + dw - .04):                               # ramy witryny i drzwi (aluminium)
        S.box(g, "market_rama", P(u_ - .04, .12, gl), t, UP, -n, .08, 2.45, .1)
    ua = uG1 - .62                                                                             # bankomat (m21/m25: niebieski, przy pasie szkła)
    S.box(g, "bankomat", P(ua - .36, 0, -.02), t, UP, -n, .72, 1.95, .7)
    S.box(g, "market_bialy", P(ua - .36, 1.72, -.72), t, UP, n, .72, .23, .01, bez=("-z",))
    S.quad(g, "bankomat_ekran", P(ua - .2, 1.18, -.73), P(ua + .2, 1.18, -.73), P(ua + .2, 1.5, -.73), P(ua - .2, 1.5, -.73), t=t, kier=n)
    S.box(g, "stal_ocynk", P(ua - .16, .96, -.72), t, UP, n, .32, .05, .14)                    # pulpit z klawiaturą
    # --- pas szkła przy wieży (m21: 3 kolumny małych kwater, białe ramy) i biała wieża
    yw = 12.4; yp = 12.1
    S.quad(g, "market_pas_szkla", P(uP, 0, .125), P(uW, 0, .125), P(uW, yp, .125), P(uP, yp, .125), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    for u_ in (uP, uW - .12):
        S.box(g, "market_rama", P(u_, Y0, .1), t, UP, -n, .12, yp - Y0, .08)
    S.quad(g, "market_bialy", P(uP, yt, .12), P(uP, yp, .12), P(uP, yp, 4.0), P(uP, yt, 4.0), kier=-t)   # bok pasa nad dachem
    S.quad(g, "market_bialy", P(uP, H, 4.0), P(uW, H, 4.0), P(uW, yp, 4.0), P(uP, yp, 4.0), t=t, kier=-n)
    S.box(g, "market_rama", P(uP - .02, yp, -.02), t, UP, -n, uW - uP + .04, .15, 4.04)
    S.box(g, "market_bialy", P(uW, Y0, 4.0), t, UP, n, L - uW, yw - Y0, 4.5, bez=("-y", "+y"))
    S.box(g, "obrobka", P(uW - .02, yw, 4.02), t, UP, n, L - uW + .04, .14, 4.56)
    # --- przed frontem (m21/m25): przyczepa przy 5. przęśle, wózki i czerwona skrzynka przy „26”, znak P, żółte słupki
    o5 = U["przesla"][4]; utr = o5[0] + 1.3
    budki.zapiekanki(S, P(utr, 0, -(.5 + 2.1)), t, n, g)
    uw = u26 - 1.75
    for k_ in range(4): _wozek(S, g, P(uw + k_ * .27, 0, -.25), t, n)
    um = c26 + .05                                                                             # czerwona skrzynka (m25)
    S.box(g, "kiosk_dach", P(um - .04, 0, -.3), t, UP, -n, .08, .5, .08)
    S.box(g, "skrzynka_czerwona", P(um - .25, .5, -.12), t, UP, -n, .5, .78, .42)
    S.box(g, "kiosk_dach", P(um - .2, 1.08, -.54), t, UP, -n, .4, .03, .02)                    # szczelina na listy
    up_ = u26 - 1.6
    S.rura(g, "stal_ocynk", P(up_, 0, -5.5), P(up_, 3.0, -5.5), .035, seg=8)                  # znak P na słupku przed frontem (m21)
    S.quad(g, "znak_p", P(up_ - .3, 2.35, -5.54), P(up_ + .3, 2.35, -5.54), P(up_ + .3, 2.95, -5.54), P(up_ - .3, 2.95, -5.54), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    S.quad(g, "znak_p", P(up_ + .3, 2.35, -5.46), P(up_ - .3, 2.35, -5.46), P(up_ - .3, 2.95, -5.46), P(up_ + .3, 2.95, -5.46), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=-t, kier=-n)
    for k_ in range(-20, 6):
        u_ = ud + 1.0 + 2.0 * k_
        if u_ < .8 or u_ > L - .3 or utr - 3.7 < u_ < u26 + .6: continue
        S.rura(g, "slupek_zolty", P(u_, 0, -2.0), P(u_, .9, -2.0), .08, seg=8)
    # --- szyld właściciela: 9.12 (Street View 10.2025 m0/m1/m2) na szczycie białej wieży przy wejściu, jak logo sieci na
    # zdjęciach (na szczycie ściany frontu stoi dziś pergola, szyldu tam nie ma); kaseton 8 cm przed licem wieży
    ws = min(4.7, L - uW - .4); hs_ = ws / 4; us = uW + (L - uW - ws) / 2; ys = yw - .55 - hs_
    S.box(g, "rama_ciemna", P(us - .04, ys - .04, -.5), t, UP, n, ws + .08, hs_ + .08, .08)
    S.quad(g, "szyld_market", P(us, ys, -.605), P(us + ws, ys, -.605), P(us + ws, ys + hs_, -.605), P(us, ys + hs_, -.605), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=n)
    # --- wschodni koniec frontu: 9.12 (właściciel: „ma być sztos”; Street View 10.2025 m0/m1/m4) — biała dwukondygnacyjna
    # bryła przychodni wysunięta przed lico (na wypukłości obrysu OSM), za nią biała zaokrąglona wieża (market_przychodnia)
    market_przychodnia(S, g, a, t, n, P, Y0, yt, P_obrys)
    # --- przed przychodnią (m0, m4, m5): billboard na dwóch słupach z naświetlaczami i parkomat
    market_billboard(S, g, P(-11.8, 0, -8.5), t, n)


def market_przychodnia(S, g, a, t, n, P, Y0, yt, P_obrys=None):
    """Bryła przychodni na wschodnim końcu frontu (Street View 10.2025 m0/m1/m4; bez nazw firm z oryginału, ZASADY 7.4):
    • od wschodniego narożnika obrysu do lica marketu, wysunięta przed front na głębokość wypukłości OSM (ok. 4,6 m);
    • parter: apteka (witryna i drzwi w aluminiowych ramach, zielony krzyż), wejście do przychodni w zielonych ramach,
      biała ściana z gablotami; nad parterem niebieski baner REJESTRACJA na całą szerokość;
    • piętro: okna w białych ramach z balustradą z poziomych rur; na szczycie zielony pas szyldu (CENTRUM MEDYCZNE);
    • za nią biała okrągła wieża wyższa od bryły (m4: zaokrąglony szczyt nad dachem przychodni)."""
    uE, db = -9.5, 4.6
    if P_obrys is not None:
        pk = [np.array([x_, 0., z_]) for (x_, z_) in P_obrys.exterior.coords]
        na_linii = [float(np.dot(q - a, t)) for q in pk if abs(float(np.dot(q - a, n))) < .4 and float(np.dot(q - a, t)) < -.5 and np.linalg.norm(q - a) < 14]
        if na_linii: uE = min(na_linii)
        wyp = [float(np.dot(q - a, n)) for q in pk if np.dot(q - a, n) > .35 and np.linalg.norm(q - a) < 7.0]
        if wyp: db = max(wyp) + .15
    u0, u1 = uE, .3; W = u1 - u0; yk = yt + 1.0                       # yk: wierzch bryły (pas szyldu nad szczytem ściany)
    MB = "market_bialy"
    S.box(g, MB, P(u0, Y0, 0), t, UP, n, W, yk - Y0, db, bez=("-z", "-y", "+z"))
    S.box(g, "obrobka", P(u0 - .03, yk, .03), t, UP, n, W + .06, .06, db + .06)
    F = -db                                                            # lico frontu bryły (d < 0: przed licem marketu)
    Q = lambda u, v, dd=0.0: P(u, v, F + dd)
    ua0, ua1 = u0 + .45, u0 + 3.9; ue0, ue1 = u0 + 4.3, u0 + 6.5; kw = 3; sz_ = (W - .9) / kw
    okna_ = [(u0 + .45 + k_ * sz_ + .15, u0 + .45 + k_ * sz_ + sz_ - .15) for k_ in range(kw)]
    S.sciana(g, MB, Q(u0, Y0), t, W, yk - Y0, [(ua0 - u0, ua1 - u0, 0, 3.15 - Y0), (ue0 - u0, ue1 - u0, 0, 3.1 - Y0)]
             + [(o0 - u0, o1 - u0, 5.85 - Y0, 7.35 - Y0) for (o0, o1) in okna_])
    for q_, kk in (((Q(ua0, Y0), Q(ua0, 3.15), Q(ua0, 3.15, .15), Q(ua0, Y0, .15)), t), ((Q(ua1, Y0), Q(ua1, 3.15), Q(ua1, 3.15, .15), Q(ua1, Y0, .15)), -t),
                   ((Q(ua0, 3.15), Q(ua1, 3.15), Q(ua1, 3.15, .15), Q(ua0, 3.15, .15)), -UP)):
        S.quad(g, MB, *q_, kier=kk)
    # parter: apteka (wschód), wejście do przychodni, ściana z gablotami (zachód)
    S.quad(g, "szyba_drzwi", Q(ua0, .1, .15), Q(ua1, .1, .15), Q(ua1, 3.1, .15), Q(ua0, 3.1, .15), t=t, kier=n)
    for u_ in np.linspace(ua0, ua1, 4):
        S.box(g, "market_rama", Q(u_ - .04, .05, .2), t, UP, n, .08, 3.1, .08, bez=("-z",))
    for v_ in (.08, 2.55, 3.1):
        S.box(g, "market_rama", Q(ua0, v_, .2), t, UP, n, ua1 - ua0, .07, .08, bez=("-z",))
    S.quad(g, "apteka_szyld", Q(ua0 + .2, 3.25, -.03), Q(ua1 - .2, 3.25, -.03), Q(ua1 - .2, 3.85, -.03), Q(ua0 + .2, 3.85, -.03),
           uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    # wejście do przychodni: zielone ramy 1,2 m w głębi (m0)
    for (q_, kk) in (((Q(ue0, 0), Q(ue0, 3.1), Q(ue0, 3.1, 1.2), Q(ue0, 0, 1.2)), t), ((Q(ue1, 0), Q(ue1, 3.1), Q(ue1, 3.1, 1.2), Q(ue1, 0, 1.2)), -t),
                     ((Q(ue0, 3.1), Q(ue1, 3.1), Q(ue1, 3.1, 1.2), Q(ue0, 3.1, 1.2)), -UP)):
        S.quad(g, MB, *q_, kier=kk)
    S.quad(g, "szyba_drzwi", Q(ue0, .05, 1.2), Q(ue1, .05, 1.2), Q(ue1, 3.05, 1.2), Q(ue0, 3.05, 1.2), t=t, kier=n)
    for u_ in (ue0, (ue0 + ue1) / 2, ue1):
        S.box(g, "rama_zielona", Q(u_ - .05, .05, 1.25), t, UP, n, .1, 3.0, .1, bez=("-z",))
    for v_ in (.14, 2.4, 3.0):
        S.box(g, "rama_zielona", Q(ue0, v_, 1.25), t, UP, n, ue1 - ue0, .08, .1, bez=("-z",))
    for k_ in range(2):                                                # gabloty z informacją (białe ramy)
        c_ = ue1 + .8 + k_ * 1.25
        if c_ + .5 > u1 - .3: break
        S.box(g, "market_rama", Q(c_ - .5, 1.0, .0), t, UP, n, 1.0, 1.35, .04)
        S.quad(g, "przychodnia_tablica", Q(c_ - .46, 1.04, -.065), Q(c_ + .46, 1.04, -.065), Q(c_ + .46, 2.31, -.065), Q(c_ - .46, 2.31, -.065),
               uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    # pas nad parterem i niebieski baner rejestracji na całą szerokość (m0: +4,0…+5,6)
    S.box(g, "obrobka", Q(u0, 3.95, -.06), t, UP, n, W, .06, .06)
    S.box(g, "market_rama", Q(u0 + .15, 4.02, -.005), t, UP, n, W - .3, 1.62, .045)
    S.quad(g, "baner_przychodnia", Q(u0 + .19, 4.06, -.075), Q(u1 - .19, 4.06, -.075), Q(u1 - .19, 5.6, -.075), Q(u0 + .19, 5.6, -.075),
           uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    # piętro: trzy okna w białych ramach (3 × 2 kwatery) z balustradą z poziomych rur (m0)
    for (o0, o1) in okna_:
        v0_, v1_ = 5.85, 7.35
        for q_, kk in (((Q(o0, v0_), Q(o0, v1_), Q(o0, v1_, .15), Q(o0, v0_, .15)), t), ((Q(o1, v0_), Q(o1, v1_), Q(o1, v1_, .15), Q(o1, v0_, .15)), -t),
                       ((Q(o0, v1_), Q(o1, v1_), Q(o1, v1_, .15), Q(o0, v1_, .15)), -UP), ((Q(o0, v0_), Q(o1, v0_), Q(o1, v0_, .15), Q(o0, v0_, .15)), UP)):
            S.quad(g, MB, *q_, kier=kk)
        S.quad(g, "market_szklo", Q(o0, v0_, .15), Q(o1, v0_, .15), Q(o1, v1_, .15), Q(o0, v1_, .15), t=t, kier=n)
        for v_ in (v0_, v1_ - .07, v0_ + .95):
            S.box(g, "market_rama", Q(o0, v_, .15), t, UP, n, o1 - o0, .07, .07, bez=("-z",))
        for j in range(4):
            S.box(g, "market_rama", Q(o0 + j * (o1 - o0) / 3 - (0 if j == 0 else (.07 if j == 3 else .035)), v0_, .15), t, UP, n, .07, v1_ - v0_, .07, bez=("-z",))
        for h_ in (.35, .7, .95):
            S.rura(g, "balustrada_biala", Q(o0 - .05, v0_ + h_, -.08), Q(o1 + .05, v0_ + h_, -.08), .022, seg=6)
        for u_ in (o0 + .05, o1 - .05):
            S.rura(g, "balustrada_biala", Q(u_, v0_ + .02, -.08), Q(u_, v0_ + .97, -.08), .02, seg=6)
    # zielony pas szyldu na szczycie (m0: +7,6…+9,3, na całą szerokość)
    S.box(g, "market_rama", Q(u0 + .1, 7.55, -.005), t, UP, n, W - .2, 1.75, .045)
    S.quad(g, "szyld_przychodnia", Q(u0 + .14, 7.59, -.075), Q(u1 - .14, 7.59, -.075), Q(u1 - .14, 9.26, -.075), Q(u0 + .14, 9.26, -.075),
           uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=t, kier=n)
    # bok od strony marketu (m1): witryna apteki w parterze i mały szyld
    G = lambda d_, v: P(u1, v, -d_)
    S.quad(g, "szyba_drzwi", G(.6, .1) + t * .025, G(db - .5, .1) + t * .025, G(db - .5, 2.9) + t * .025, G(.6, 2.9) + t * .025, kier=t)
    for d_ in np.linspace(.6, db - .5, 3):
        S.box(g, "market_rama", G(d_ - .04, .05), -n, UP, t, .08, 2.9, .06, bez=("-z",))
    for v_ in (.14, 2.85):
        S.box(g, "market_rama", G(.6, v_), -n, UP, t, db - 1.1, .07, .06, bez=("-z",))
    # biała okrągła wieża za przychodnią, przy wschodnim narożniku (m4: zaokrąglona, wyższa od bryły, na niej koniec belki)
    r_ = 1.7; c_ = P(u0 + r_, 0, -db + r_ + .9); yw_ = 12.9
    S.luk(g, MB, c_, n, t, r_, 0, 360, Y0, yw_, seg=28)
    _wachlarz(S, g, "papa", [c_ + UP * yw_] + [c_ + (n * math.cos(f) + t * math.sin(f)) * r_ + UP * yw_ for f in np.linspace(0, 2 * math.pi, 29)][:-1], t, n)
    S.luk(g, "obrobka", c_, n, t, r_ + .03, 0, 360, yw_ - .02, yw_ + .08, seg=28)
    # bok od uliczki przy blokach (m5, m6): przeszklona bryła klatki (ściana kurtynowa w szarych ramach, ścięty narożnik)
    # i szary pylon, z którego szczytu belka idzie nad przeszkleniem do okrągłej wieży (portal)
    e0, e1, s0, s1, sc_, hs = uE - 1.8, uE, .4, 7.5, .6, 12.4
    nar = [(e1, s0), (e0 + sc_, s0), (e0, s0 + sc_), (e0, s1), (e1, s1)]               # obrys w (u, d), od frontu przeciwnie do zegara
    X = lambda u_, d_, v: P(u_, v, d_)
    for (ua_, da_), (ub_, db_), img_ in zip(nar, nar[1:], ("fasada_szklo_1", "fasada_szklo_1", "fasada_szklo_5", "fasada_szklo_1")):
        A_, B_ = X(ua_, da_, .5), X(ub_, db_, .5); kk = nrm(np.cross(UP, B_ - A_))
        if np.dot(kk, X((ua_ + ub_) / 2, (da_ + db_) / 2, 0) - X(e0 + .9, s0 + 3.5, 0)) < 0: kk = -kk
        S.quad(g, img_, A_, B_, B_ + UP * (hs - .9), A_ + UP * (hs - .9), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=kk)
        S.box(g, "market_rama", A_ - UP * .5 - nrm(B_ - A_) * .06, nrm(B_ - A_), UP, kk, float(np.linalg.norm(B_ - A_)) + .12, .5, .08)   # cokół
        S.rura(g, "market_rama", A_ + kk * .04, A_ + kk * .04 + UP * (hs - .9), .07, seg=8)                                              # słupek narożny
    for (ua_, da_), (ub_, db_) in zip(nar, nar[1:]):                                   # gzyms i dach przeszklenia
        A_, B_ = X(ua_, da_, hs - .4), X(ub_, db_, hs - .4); kk = nrm(np.cross(UP, B_ - A_))
        if np.dot(kk, X((ua_ + ub_) / 2, (da_ + db_) / 2, 0) - X(e0 + .9, s0 + 3.5, 0)) < 0: kk = -kk
        S.box(g, "market_bialy", A_ - nrm(B_ - A_) * .1, nrm(B_ - A_), UP, kk, float(np.linalg.norm(B_ - A_)) + .2, .5, .12)
    _wachlarz(S, g, "papa", [X(e0 + .9, s0 + 3.5, hs + .1)] + [X(u_, d_, hs + .1) for (u_, d_) in nar + [(e1, s0)]][:-1], t, n)
    yp_ = 13.8; pu0, pu1, pd0, pd1 = uE - 1.35, uE + 1.2, 8.0, 10.6                     # pylon
    S.box(g, "market_pylon", X(pu0, pd1, Y0), t, UP, n, pu1 - pu0, yp_ - Y0, pd1 - pd0, bez=("-y",))
    S.box(g, "obrobka", X(pu0 - .03, pd1 + .03, yp_), t, UP, n, pu1 - pu0 + .06, .06, pd1 - pd0 + .06)
    A_ = X(uE - .05, 9.3, yp_ - .9); B_ = X(u0 + r_, -db + r_ + .8, yp_ - .9); ex_ = nrm(B_ - A_); ez_ = nrm(np.cross(ex_, UP))
    S.box(g, "market_pylon", A_ - ez_ * .35, ex_, UP, ez_, float(np.linalg.norm(B_ - A_)) + .4, .9, .7)
    # rzuty brył poza obrysem OSM (bez trawy 3D, drzew i linii parkingu pod nimi)
    R_ = lambda u0_, u1_, d0_, d1_: shapely.geometry.Polygon([tuple(X(u_, d_, 0)[[0, 2]]) for (u_, d_) in ((u0_, d0_), (u1_, d0_), (u1_, d1_), (u0_, d1_))])
    S.wyciecia = getattr(S, "wyciecia", []) + [R_(u0, u1, -db, 0), R_(e0, e1, s0, s1), R_(pu0, pu1, pd0, pd1)]


def _wachlarz(S, g, m, pts, t, n):
    """Płaski wielokąt wypukły w poziomie: środek pts[0], obwód pts[1:] (zamknięty). Trójkąty zawsze przodem do góry."""
    k = len(pts) - 1; idx = []
    for i in range(1, k + 1):
        j = i % k + 1
        a_, b_, c_ = pts[0], pts[i], pts[j]
        idx += [0, i, j] if np.dot(np.cross(b_ - a_, c_ - a_), UP) > 0 else [0, j, i]
    S.tri_list(g, m, pts, UP, t, [(float(np.dot(p_, t)), float(np.dot(p_, n))) for p_ in pts], None, idx)


def market_billboard(S, g, o, t, n):
    """Billboard przed przychodnią (m0, m4, m5): tablica 5,0 × 2,4 m w ciemnej ramie na dwóch stalowych słupach, nad nią dwa
    wysięgniki z naświetlaczami; obok parkomat (szary słupek z tabliczką P). Reklama marketu bez marek producentów."""
    k_ = math.radians(24); tt = t * math.cos(k_) - n * math.sin(k_); nn = nrm(np.cross(tt, UP))
    if np.dot(nn, n) < 0: nn = -nn
    W, Hb, y0 = 5.0, 2.45, 2.55
    for s_ in (-1.4, 1.4):
        S.box(g, "rama_ciemna", o + tt * (s_ - .12) - nn * .3, tt, UP, nn, .24, y0 + .2, .24)
    S.box(g, "rama_ciemna", o + tt * (-W / 2 - .08) + UP * (y0 - .08) - nn * .06, tt, UP, nn, W + .16, Hb + .16, .14)
    S.quad(g, "billboard_market", o + tt * -W / 2 + UP * y0 + nn * .105, o + tt * W / 2 + UP * y0 + nn * .105,
           o + tt * W / 2 + UP * (y0 + Hb) + nn * .105, o + tt * -W / 2 + UP * (y0 + Hb) + nn * .105, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=tt, kier=nn)
    for s_ in (-1.25, 1.25):
        p0 = o + tt * s_ + UP * (y0 + Hb + .08); p1 = p0 + UP * .35 + nn * 1.1
        S.rura(g, "rama_ciemna", p0 - nn * .02, p1, .03, seg=6)
        S.box(g, "rama_ciemna", p1 - tt * .2 - UP * .08, tt, UP, -nn, .4, .16, .22)
    pk = o - tt * 3.9 + nn * .4                                        # parkomat (m4, m5)
    S.box(g, "parkomat", pk - tt * .22, tt, UP, nn, .44, 1.65, .32)
    S.quad(g, "znak_p", pk - tt * .16 + UP * 1.2 + nn * .345, pk + tt * .16 + UP * 1.2 + nn * .345, pk + tt * .16 + UP * 1.52 + nn * .345,
           pk - tt * .16 + UP * 1.52 + nn * .345, uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], t=tt, kier=nn)


def market_bok_wsch(S, g, P, H, att):
    """Bok marketu od uliczki przy blokach (Street View 10.2025, o120–o124): w północnej części ściany pionowy pas
    przeszklenia klatki i żółte słupki wzdłuż ściany; dalej na południe parter jest cofnięty (wcięcie obrysu OSM) —
    piętro idzie w linii ściany na białych okrągłych słupach (podcień)."""
    pts = list(P.exterior.coords); kr = []
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
        if L < 15: continue
        t = (b - a) / L; n = nrm(np.cross(UP, t))
        if P.contains(shapely.geometry.Point(*(((a + b) / 2 + n * .5)[[0, 2]]))): n = -n
        if n[0] > .7:
            if t[2] > 0: a, b, t = b, a, -t                # u rośnie na południe
            kr.append((a, b, t, n, L))
    if len(kr) < 2: return
    kr.sort(key=lambda k: -k[0][2]); (a1, b1, t1, n1, L1), (a2, b2, t2, n2, L2) = kr[0], kr[1]
    Q1 = lambda u, d, y: a1 + t1 * u + n1 * d + UP * y
    # 9.12: przeszklona klatka przy północnym końcu i pylon z belką — market_przychodnia (Street View 10.2025 m5/m6)
    for u in np.arange(12.0, L1 - .5, 1.8):
        S.rura(g, "slupek_zolty", Q1(u, 1.6, 0), Q1(u, 1.6, .9), .08, seg=8)
    D = float(np.dot(b1 - a2, n2))                        # wcięcie parteru względem lica części północnej
    if not (2.0 < D < 8.0): return
    Q2 = lambda u, d, y: a2 + t2 * u + n2 * d + UP * y
    Y = 4.4
    S.box(g, "market_elewacja", Q2(0, 0, Y), t2, UP, n2, L2, H + att - Y, D, bez=("-z",))
    S.box(g, "obrobka", Q2(-.03, -.03, H + att), t2, UP, n2, L2 + .06, .06, D + .06)
    for u in np.arange(2.0, L2 - 1.0, 5.0):
        S.rura(g, "market_bialy", Q2(u, D - .45, 0), Q2(u, D - .45, Y), .25, seg=18)
    for u in np.arange(3.0, L2 - 3.0, 6.0):               # okna pasmowe piętra nad podcieniem
        S.quad(g, "market_szklo", Q2(u, D + .02, Y + 1.3), Q2(u + 3.4, D + .02, Y + 1.3), Q2(u + 3.4, D + .02, Y + 2.7), Q2(u, D + .02, Y + 2.7), t=t2, kier=n2)
        for (du, w_) in ((0, .06), (1.67, .06), (3.34, .06)):
            S.box(g, "market_rama", Q2(u + du, D + .02, Y + 1.3), t2, UP, n2, w_, 1.4, .04)
        for dy in (0, 1.34):
            S.box(g, "market_rama", Q2(u, D + .02, Y + 1.3 + dy), t2, UP, n2, 3.4, .06, .04)


def market_bok_zach(S, g, P, H, att):
    """Bok marketu od uliczki ze szlabanem (Street View IMG_2139–2141): podcień — piętro nad chodnikiem na białych
    okrągłych słupach co 4 m, strop 2,2 m od ściany na +4,4, ściana parteru z płyt, pod podcieniem paczkomat (szary
    z żółtym pasem, bez nazwy firmy) i ławka rowerowa; na piętrze dwa banery; przy południowym końcu klatka zewnętrzna:
    stalowe schody dwubiegowe z białą balustradą do drzwi na +3,6."""
    pts = list(P.exterior.coords); best = None
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
        if L < 15: continue
        t = (b - a) / L; n = nrm(np.cross(UP, t))
        if P.contains(shapely.geometry.Point(*(((a + b) / 2 + n * .5)[[0, 2]]))): n = -n
        if n[0] < -.7 and (best is None or L > best[4]): best = (a, b, t, n, L)
    if best is None: return
    a, b, t, n, L = best
    if t[2] < 0: a, b, t = b, a, -t                       # u rośnie na północ
    Q = lambda u, d, y: a + t * u + n * d + UP * y
    D, Y = 2.2, 4.4; u0, u1 = 6.0, L - 1.0                 # podcień od 6 m od południa do narożnika frontu
    S.box(g, "market_elewacja", Q(u0, 0, Y), t, UP, n, u1 - u0, .35, D)
    S.box(g, "slup_grafit", Q(u0, D - .05, Y - .02), t, UP, n, u1 - u0, .4, .08)
    for u in np.arange(u0 + 1.0, u1, 4.0):
        S.rura(g, "market_elewacja", Q(u, D - .3, .12), Q(u, D - .3, Y), .2, seg=16)
    # 8.12 03:01 (właściciel): bez rysowanych banerów na piętrze
    um = u0 + (u1 - u0) * .35                             # paczkomat pod podcieniem, plecami do ściany
    S.box(g, "paczkomat", Q(um, .05, .12), t, UP, n, 3.2, 1.9, .65)
    S.box(g, "slupek_zolty", Q(um, .06, 1.6), t, UP, n, 3.2, .35, .65)
    S.box(g, "paczkomat_ekran", Q(um + 1.3, .71, 1.0), t, UP, n, .3, .4, .02)
    for j in range(3):                                    # stojak na rowery
        S.rura(g, "stal_ocynk", Q(um + 5.0 + j * .8, .4, .12), Q(um + 5.0 + j * .8, .4, .8), .02, seg=6)
        S.rura(g, "stal_ocynk", Q(um + 5.0 + j * .8, 1.2, .12), Q(um + 5.0 + j * .8, 1.2, .8), .02, seg=6)
        S.rura(g, "stal_ocynk", Q(um + 5.0 + j * .8, .4, .8), Q(um + 5.0 + j * .8, 1.2, .8), .02, seg=6)
    # klatka zewnętrzna przy południowym końcu (m11, 10.2025: białe schody z białą balustradą przy białym pilastrze):
    # bieg 1 wzdłuż ściany na spocznik +1,8, bieg 2 z powrotem na podest +3,6. 30.11 (właściciel 19:42 „jak są schody, to
    # musi do czegoś być dojście”): podest górny sięga od ściany na całą szerokość obu biegów — drzwi są NA podeście
    # (dotąd podest był tylko przy zewnętrznym biegu, 1,5 m od drzwi); słupki pod spocznikami, balustrada dookoła.
    us = 1.0; w = 1.2; hs = .18; ds = .28; n1 = 10; MS = "market_bialy"
    for k in range(n1):
        S.box(g, MS, Q(us + k * ds, .1, (k + 1) * hs - .06), t, UP, n, ds, .06, w)
        S.box(g, MS, Q(us + (n1 - 1 - k) * ds, w + .3, 1.8 + (k + 1) * hs - .06), t, UP, n, ds, .06, w)
    S.box(g, MS, Q(us + n1 * ds, .1, 1.72), t, UP, n, 1.3, .1, 2 * w + .2)                  # spocznik
    S.box(g, MS, Q(us - 1.5, .02, 3.52), t, UP, n, 1.5, .1, 2 * w + .28)                    # podest górny od ściany, pod drzwiami
    S.box(g, "drzwi_stal", Q(us - 1.25, .02, 3.62), t, UP, n, 1.0, 2.1, .04)
    S.box(g, "market_rama", Q(us - 1.31, .02, 3.62), t, UP, n, 1.12, 2.16, .02)
    S.box(g, MS, Q(us - 1.5, .0, Y0_ := -.1), t, UP, n, .25, 3.62, .45)                     # biały pilaster przy schodach (m11)
    for (uu, dd, yy) in ((us + n1 * ds + 1.15, 2 * w + .1, 1.72), (us + n1 * ds + 1.15, .2, 1.72), (us - 1.4, 2 * w + .1, 3.52), (us - .1, 2 * w + .1, 3.52)):
        S.rura(g, MS, Q(uu, dd, 0), Q(uu, dd, yy), .05, seg=8)                              # słupki pod spocznikami
    def _bal(p0_, p1_):
        for h_ in (.35, .7, 1.05): S.rura(g, "balustrada_biala", p0_ + UP * h_, p1_ + UP * h_, .02, seg=6)
        k_ = max(1, int(np.linalg.norm(p1_ - p0_) / 1.1))
        for f in np.linspace(0, 1, k_ + 1):
            q_ = p0_ + (p1_ - p0_) * f; S.rura(g, "balustrada_biala", q_, q_ + UP * 1.05, .02, seg=6)
    _bal(Q(us, w + .12, 0), Q(us + n1 * ds, w + .12, 1.8))                                   # bieg 1 — strona zewnętrzna
    _bal(Q(us + n1 * ds, 2 * w + .32, 1.8), Q(us, 2 * w + .32, 3.6))                         # bieg 2 — strona zewnętrzna
    _bal(Q(us + n1 * ds + 1.28, .12, 1.8), Q(us + n1 * ds + 1.28, 2 * w + .32, 1.8))         # spocznik — czoło
    _bal(Q(us + n1 * ds, 2 * w + .32, 1.8), Q(us + n1 * ds + 1.28, 2 * w + .32, 1.8))
    _bal(Q(us - 1.48, .1, 3.6), Q(us - 1.48, 2 * w + .28, 3.6))                              # podest górny — koniec
    _bal(Q(us - 1.48, 2 * w + .28, 3.6), Q(us, 2 * w + .28, 3.6))                            # podest górny — strona zewnętrzna
    _bal(Q(us - .02, .1, 3.6), Q(us - .02, w + .28, 3.6))                                    # podest górny — nad biegiem 1


def market_tyl(S, g, P, H, att):
    """Tył marketu od Zamenhofa (Street View 09–10.2025, IMG_2134–2137, właściciel 17:06 „cały market na około”):
    biała hala z szarym cokołem 0,9 m, dwie rampy rozładunkowe z czarnymi fartuchami i białymi bramami segmentowymi
    na wysokości paki, brama z rzędem okienek, stalowe schody z balustradą do drzwi na rampie, daszki z blachy,
    żółto-czarne odboje na placu, czarny płot z blachy trapezowej przy zachodnim końcu, bluszcz na ścianie.
    Budynek: zaplecze o92 (OSM, 1 kond.) przyklejone do hali od południa; krawędź = najdłuższa ściana na południe.""" 
    pts = list(P.exterior.coords); best = None
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, 0., z0]); b = np.array([x1, 0., z1]); L = float(np.linalg.norm(b - a))
        if L < 15: continue
        t = (b - a) / L; n = nrm(np.cross(UP, t))
        if P.contains(shapely.geometry.Point(*(((a + b) / 2 + n * .5)[[0, 2]]))): n = -n
        if n[2] < -.7 and (best is None or L > best[4]): best = (a, b, t, n, L)
    if best is None: return
    a, b, t, n, L = best
    if t[0] < 0: a, b, t = b, a, -t                       # u rośnie na wschód
    Q = lambda u, d, y: a + t * u + n * d + UP * y
    S.box(g, "cokol", Q(0, .02, 0), t, UP, n, L, .9, .04)                                 # szary cokół
    # rampy: fartuch (czarna rama) wystający 0,6 m, brama segmentowa 2,8 × 2,9 od +1,15, odbojnice, lampa
    for u in (.40 * L, .40 * L + 4.4):
        S.box(g, "pas_czarny", Q(u - 1.75, 0, .9), t, UP, n, .25, 3.7, .6)
        S.box(g, "pas_czarny", Q(u + 1.5, 0, .9), t, UP, n, .25, 3.7, .6)
        S.box(g, "pas_czarny", Q(u - 1.75, 0, 4.4), t, UP, n, 3.5, .45, .6)
        S.box(g, "roleta_biala", Q(u - 1.4, .03, 1.15), t, UP, n, 2.8, 2.9, .02)
        for j in range(2): S.box(g, "szyba_drzwi", Q(u - .6 + j * .8, .06, 3.1), t, UP, n, .5, .3, .01)
        S.box(g, "beton_schody", Q(u - 1.6, 0, 0), t, UP, n, 3.2, 1.15, .35)
        for s_ in (-1, 1):
            S.box(g, "slupek_zolty", Q(u + s_ * 1.2 - .12, .35, .5), t, UP, n, .24, .4, .14)
            S.box(g, "pas_czarny", Q(u + s_ * 1.2 - .12, .35, .65), t, UP, n, .24, .12, .145)
    # brama z rzędem okienek + drzwi na podeście ze schodami stalowymi i daszkiem (na wschód od ramp)
    u = .40 * L + 9.5
    S.box(g, "roleta_biala", Q(u - 1.6, .03, .9), t, UP, n, 3.2, 3.2, .02)
    S.box(g, "pas_czarny", Q(u - 1.75, 0, .9), t, UP, n, 3.5, .1, .1)
    for j in range(4): S.box(g, "szyba_drzwi", Q(u - 1.3 + j * .7, .06, 2.9), t, UP, n, .45, .3, .01)
    ud = u + 4.0
    S.box(g, "beton_schody", Q(ud - 1.5, 0, 0), t, UP, n, 3.0, 1.15, 1.6)                  # podest
    S.box(g, "drzwi_stal", Q(ud - .5, .02, 1.15), t, UP, n, 1.0, 2.1, .03)
    for k in range(6):                                                                    # schody wzdłuż ściany
        S.box(g, "stal_ocynk", Q(ud + 1.5 + k * .28, .1, 1.15 - (k + 1) * .19), t, UP, n, .28, .04, 1.3)
    S.rura(g, "stal_balustrada", Q(ud - 1.5, 1.6, 2.15), Q(ud + 1.5, 1.6, 2.15), .025, seg=6)
    S.rura(g, "stal_balustrada", Q(ud + 1.5, 1.6, 2.15), Q(ud + 1.5 + 6 * .28, 1.6, 1.0), .025, seg=6)
    for uu in (ud - 1.5, ud, ud + 1.5):
        S.rura(g, "stal_balustrada", Q(uu, 1.6, 1.15), Q(uu, 1.6, 2.15), .025, seg=6)
    S.box(g, "obrobka", Q(ud - 1.6, 0, 3.6), t, UP, n, 3.2, .08, 1.3)                     # daszek z blachy
    S.box(g, "obrobka", Q(.40 * L - 2.2, 0, 4.95), t, UP, n, 9.2, .08, 1.3)
    # druga brama (szeroka) i drzwi przy zachodnim końcu
    u = .22 * L
    S.box(g, "roleta_biala", Q(u - 2.0, .03, .12), t, UP, n, 4.0, 3.4, .02)
    for j in range(5): S.box(g, "szyba_drzwi", Q(u - 1.6 + j * .7, .06, 2.2), t, UP, n, .45, .3, .01)
    S.box(g, "drzwi_stal", Q(u - 4.6, .02, .12), t, UP, n, 1.0, 2.1, .03)
    # czarny płot z blachy trapezowej 2,2 m przy zachodnim końcu (zasłania plac śmietników)
    a0 = Q(1.0, 0, 0); a1 = Q(1.0, 8.0, 0); a2 = Q(.20 * L - 3.5, 8.0, 0)
    for (p0, p1) in ((a0, a1), (a1, a2)):
        tt = nrm(p1 - p0); nn = nrm(np.cross(UP, tt)); LL = float(np.linalg.norm(p1 - p0))
        S.box(g, "plot_blacha_czarna", p0 + UP * .08, tt, UP, nn, LL, 2.2, .06)
        for s_ in np.arange(0, LL + .01, 2.5):
            S.box(g, "pas_czarny", p0 + tt * s_ + UP * .0, tt, UP, nn, .08, 2.35, .1)


def dach_plaski(S, g, P, y, att, mat, bez=None):
    """bez — (a, b) krawędzi bez attyki (front główny marketu: nad dachem otwarta rama, IMG_2192)."""
    for tri in shapely.constrained_delaunay_triangles(P).geoms:
        c = [np.array([x, y, z]) for x, z in list(tri.exterior.coords)[:3]]
        if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
        S.tri_list(g, mat, c, (0., 1., 0.), (1., 0., 0.), [(p[0], p[2]) for p in c], None, [0, 1, 2])
    # attyka od środka i obróbka po obwodzie
    pts = list(P.exterior.coords)
    for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
        a = np.array([x0, y + att, z0]); b = np.array([x1, y + att, z1]); L = float(np.linalg.norm(b - a))
        if L < .05: continue
        if bez is not None and min(np.linalg.norm((a - bez[0])[[0, 2]]) + np.linalg.norm((b - bez[1])[[0, 2]]), np.linalg.norm((a - bez[1])[[0, 2]]) + np.linalg.norm((b - bez[0])[[0, 2]])) < .1: continue
        t = (b - a) / L; nn = np.cross(t, UP)
        if P.contains(shapely.geometry.Point(*(((a + b) / 2 + nn * .3)[[0, 2]]))): nn = -nn
        S.quad(g, "tynk_attyka", a - nn * .25 - UP * att, b - nn * .25 - UP * att, b - nn * .25, a - nn * .25, kier=-nn)
        S.box(g, "obrobka", a - t * .04 + nn * .04 - UP * .06, t, UP, -nn, L + .08, .08, .33)


def dach_koperta(S, g, P, y, mat, spadek):
    """Dach kopertowy nad prostokątem opisanym (pawilony): kalenica wzdłuż dłuższego boku, okap 0,4 m."""
    r = list(P.minimum_rotated_rectangle.exterior.coords)[:4]
    e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
    if np.linalg.norm(e1) < np.linalg.norm(e2):
        # 1.12: po obrocie narożników krawędzie liczone od nowa (dawniej e2 = -bok → dach odbity na sąsiednią działkę,
        # budynek bez dachu — przybudówka narożnika Pestalozziego, render pp_gora)
        r = r[1:] + r[:1]; e1 = np.subtract(r[1], r[0]); e2 = np.subtract(r[2], r[1])
    L, W = np.linalg.norm(e1), np.linalg.norm(e2); a = e1 / L; b = e2 / W; o = np.array(r[0])
    ok = .4; h = (W / 2 + ok) * math.tan(math.radians(spadek))
    Q = lambda u, v, yy: np.array([*(o + a * u + b * v)][:1] + [yy] + [*(o + a * u + b * v)][1:])
    c0 = Q(-ok, -ok, y); c1 = Q(L + ok, -ok, y); c2 = Q(L + ok, W + ok, y); c3 = Q(-ok, W + ok, y)
    k0 = Q(W / 2, W / 2, y + h); k1 = Q(L - W / 2, W / 2, y + h)
    for tri in ((c0, c1, k1, k0), (c2, c3, k0, k1)):
        S.quad(g, mat, *tri, kier=UP)
    for (p, q, k) in ((c1, c2, k1), (c3, c0, k0)):
        nn = np.cross(q - p, k - p)
        if nn[1] < 0: p, q = q, p
        S.tri_list(g, mat, [p, q, k], nrm(np.cross(q - p, k - p)), nrm(q - p), [(0, 0), (np.linalg.norm(q - p), 0), (np.linalg.norm(q - p) / 2, h)], None, [0, 1, 2])
    # podbitka okapu
    S.quad(g, "obrobka", c0, c3, c2, c1, kier=-UP)
    # 8.12: rynny dookoła okapu i dwie rury spustowe na przeciwległych narożnikach (rynny.py)
    import rynny as RY
    pr = (ok + RY.R_RYNNA, ok + RY.R_RYNNA)
    for (u0, v0, u1, v1, no, rr) in ((0, 0, L, 0, -b, "koniec"), (L, 0, L, W, a, "brak"), (L, W, 0, W, b, "koniec"), (0, W, 0, 0, -a, "brak")):
        RY.okap(S, g, Q(u0, v0, y), Q(u1, v1, y), np.array([no[0], 0., no[1]]), ok, 0.0, klucz=g, rury=rr, przedluz=pr)
