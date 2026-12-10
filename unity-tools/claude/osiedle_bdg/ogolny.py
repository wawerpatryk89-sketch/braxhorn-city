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
            # 10.12 (właściciel 02:31–02:34: za białą wieżą nic nie ma — „na żadnym zdjęciu marketu nie ma takiej części”):
            # bez podcienia, paczkomatu i schodów market_bok_zach na nowej ścianie zachodniej (osiedle.market_do_wiezy)
            market_bok_wsch(S, nazwa, P, H, att)
        if sp.get("market") and fronty:
            gl = max(fronty, key=lambda f: f[4])
            for k_, f_ in enumerate(sorted(fronty, key=lambda f: -f[4])):
                if f_[4] >= 8.0: market_front(S, nazwa, f_, H, att, f_ is gl, k_, P)
            # przedsionek: od drzwi we wnęce wejścia „26” (market_uklad: oś L − MARKET_WEJSCIE_B, 1,2 m w głębi) do frontu
            # hali sklepu (4,8 m w głąb) — market_przedsionek (8.12 21:07–21:15, układ właściciela)
            market_przedsionek(S, nazwa, gl)
            market_pasaz(S, nazwa, gl)                 # 10.12 04:44: pasaż — apteka, RTV · GSM (pusty), szafki, toalety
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


# 10.12 (właściciel 02:41–02:47: „tak ma z przodu wyglądać… każde okienko, każdy detal… trzymaj się tego zdjęcia”): front
# marketu wg JEGO WZORU — elewacja na wprost 1672 × 941 px (plik tylko u niego i w paczce szyfrowanej). Współrzędne
# elementów zdjęte ze wzoru w pikselach i przeliczone jedną skalą (≈36,4 px/m): lewy brzeg przeszklonej klatki (x 17) →
# u = −10,3 (dalej na wschód jest uliczka OSM w128459452), prawy brzeg białej wieży (x 1658) → u = L, teren (y 717) → v = 0.
WZ_X0, WZ_X1, WZ_U0, WZ_Y0 = 17.0, 1658.0, -10.3, 717.0


def wz(L):
    """(X, V): piksel wzoru -> u (m od wschodniego końca frontu, na zachód), piksel -> v (m nad terenem)."""
    s = (WZ_X1 - WZ_X0) / (L - WZ_U0)
    return (lambda x: L - (WZ_X1 - x) / s), (lambda y: (WZ_Y0 - y) / s)


def market_uklad(L):
    """Podział frontu głównego wzdłuż u (od wschodniego końca a, metry) wg wzoru właściciela: uC1 — koniec przychodni,
    pil/przesla — pilastry i 4 pola okien, us0..uP — przeszklona klatka nad wejściem, uP..uW — szary pilaster i pas szkła,
    uW..L — biała wieża; uG0..uG1 — wnęka wejścia (symetrycznie wokół osi drzwi ud = L − MARKET_WEJSCIE_B, sprzężonej z halą
    BraxSupermarket), dw — pół szerokości przedsionka, gl — głębokość wnęki, yt — szczyt ściany z płyt."""
    X, V = wz(L)
    ud = L - MARKET_WEJSCIE_B
    pil = [(X(606), X(612)), (X(739), X(766)), (X(899), X(924)), (X(1090), X(1117)), (X(1247), X(1267))]
    przesla = [(pil[i][1], pil[i + 1][0]) for i in range(4)]
    # 10.12 03:35 (właściciel: „wejście trochę za małe… słupek stoi w drzwiach”): wnęka od ud − 2,0 do prawego brzegu wejścia
    # ze wzoru (x 1390), drzwi rozsuwane 2,4 × 2,7 m w osi ud, przedsionek 3,8 m
    return dict(uC1=X(610), us0=X(1267), uP=X(1402), uW=X(1452), uG0=ud - 2.0, uG1=X(1390), u26=X(1390), pil=pil, przesla=przesla,
                ud=ud, dw=1.88, dp=1.6, gl=1.2, yt=V(330), X=X, V=V, dd=1.2, hd=2.75)


def market_przedsionek(S, g, f):
    """Przedsionek marketu (właściciel 8.12 21:07–21:15: „wejście → przedsionek: lastryko, sufit kasetonowy z kwadratowymi
    lampami, po prawej sklepik GSM z gadżetami, po lewej stojak z gazetką → rozsuwane drzwi → hala”). Na szerokość wnęki
    wejścia, od witryny (1,2 m w głębi) do frontu hali sklepu (4,8 m — BraxSupermarket.WOsiedlu); sufit 3,85 m (10.12:
    nadświetle nad drzwiami wg wzoru sięga +3,9 — przez nie widać kasetony i lampy). Wchodzącemu (twarzą w głąb, −n) prawa
    ręka to +t (ku białej wieży)."""
    a_, b_, t_, n_, L_ = f; U_ = market_uklad(L_)
    u0, u1, d0, d1, hh = U_["ud"] - U_["dw"], U_["ud"] + U_["dw"], U_["gl"] + .02, 4.8, 3.85
    Pq = lambda u, d, y: a_ + t_ * u - n_ * d + UP * y
    S.quad(g, "lastryko", Pq(u0, d0, .145), Pq(u1, d0, .145), Pq(u1, d1, .145), Pq(u0, d1, .145), t=t_, kier=UP)      # lastryko
    for (uu, kk) in ((u0, t_), (u1, -t_)):                                                                           # ściany boczne
        S.quad(g, "mk_sciana", Pq(uu, d0, .12), Pq(uu, d1, .12), Pq(uu, d1, hh), Pq(uu, d0, hh), kier=kk)
        S.box(g, "rama_ciemna", Pq(uu, d0, .12), -n_, UP, kk, d1 - d0, .1, .025)                                      # cokolik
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
    for (ua, ub) in ((u0 + .25, u0 + 1.0), (u1 - 1.0, u1 - .25)):
        S.box(g, "mk_szyba", Pq(ua + .05, d1 - .12, .2), t_, UP, -n_, ub - ua - .1, 2.08, .02)
        for uu in (ua, ub - .05):
            S.box(g, "market_rama", Pq(uu, d1 - .14, .14), t_, UP, -n_, .05, 2.2, .06)
        for yy in (.14, 2.3):
            S.box(g, "market_rama", Pq(ua, d1 - .14, yy), t_, UP, -n_, ub - ua, .06, .06)
    S.box(g, "market_rama", Pq(u0, d1 - .2, 2.52), t_, UP, -n_, u1 - u0, .22, .2)            # kaseta napędu nad przejściem (> 2,5 m)
    S.quad(g, "mk_sciana", Pq(u0, d1 - .2, 2.74), Pq(u1, d1 - .2, 2.74), Pq(u1, d1 - .2, hh), Pq(u0, d1 - .2, hh), kier=n_)  # nadproże od hali



# 10.12 04:44 (właściciel: „w środku tak samo zaprojektuj… cały sklep z wyposażeniem… sklepik z telewizorami albo z telefonami.
# Później ci je dostarczę. Pusty na razie”) + układ z 8.12 21:07–21:15 („rozsuwane drzwi → po lewej hala sprzedażowa, po prawej
# sklepiki — pierwsza apteka — toaleta na końcu”): pasaż za przedsionkiem na osi drzwi, w głąb budynku.
PASAZ_HALA_DRZWI = (5.8, 8.6)          # d (m od lica frontu): wejście do hali w lewej ścianie pasażu (BraxSupermarket — wejście bokiem)
PASAZ_KONIEC = 36.0                     # d: ściana toalet na końcu pasażu
PASAZ_SKLEPY = (("apteka", 5.2, 13.0, 7.0), ("rtv", 13.4, 28.0, 20.0))   # (rodzaj, d0, d1, oś drzwi)


def _witryna_pasazu(S, g, Pq, t, n, u, d0, d1, dd, hh, szyld, uv_sz):
    """Witryna sklepu w pasażu (lico u, zwrot do pasażu −t): cokół, szyba przezroczysta w ciemnych ramach aluminiowych (słupki co
    ok. 1,5 m), wejście 1,8 m bez szyby z nadświetlem, pas nad witryną (fryz) z szyldem 2,5 cm przed licem."""
    D = -n
    S.box(g, "rama_ciemna", Pq(u, d0, 2.95), D, UP, t, d1 - d0, hh - 2.95, .14)                              # fryz nad witryną
    sw = min(d1 - d0 - .8, 5.2); sa, sb = (d0 + d1) / 2 - sw / 2, (d0 + d1) / 2 + sw / 2                    # szyld 5,2 × 0,64 m (plik 8,1 : 1)
    S.quad(g, szyld, Pq(u - .025, sa, 3.08), Pq(u - .025, sb, 3.08), Pq(u - .025, sb, 3.72), Pq(u - .025, sa, 3.72), uv1=uv_sz, kier=-t)
    w0, w1 = dd - .9, dd + .9
    for (a_, b_) in ((d0, w0), (w1, d1)):
        if b_ - a_ < .2: continue
        S.box(g, "rama_ciemna", Pq(u, a_, .12), D, UP, t, b_ - a_, .2, .1)                                   # cokół witryny
        S.quad(g, "mk_szyba", Pq(u + .05, a_, .32), Pq(u + .05, b_, .32), Pq(u + .05, b_, 2.95), Pq(u + .05, a_, 2.95), kier=-t)
        k = max(1, int(round((b_ - a_) / 1.5)))
        for i in range(k + 1):
            x_ = a_ + (b_ - a_) * i / k
            S.box(g, "rama_ciemna", Pq(u, min(max(x_ - .03, a_), b_ - .06), .32), D, UP, t, .06, 2.63, .1)    # słupki ram
        S.box(g, "rama_ciemna", Pq(u, a_, .32), D, UP, t, b_ - a_, .05, .1)
    S.quad(g, "mk_szyba", Pq(u + .05, w0, 2.45), Pq(u + .05, w1, 2.45), Pq(u + .05, w1, 2.95), Pq(u + .05, w0, 2.95), kier=-t)   # nadświetle
    S.box(g, "rama_ciemna", Pq(u, w0, 2.4), D, UP, t, w1 - w0, .06, .1)
    for x_ in (w0 - .03, w1 - .03):
        S.box(g, "rama_ciemna", Pq(u, x_, .12), D, UP, t, .06, 2.83, .1)


def _lokal(S, g, Pq, t, n, u0, u1, d0, d1, yk, posadzka):
    """Wnętrze lokalu: posadzka, sufit z oprawami LED 60 × 60 w obudowie 3,5 cm, ściany (tył, boki) z gładkiego tynku."""
    S.quad(g, posadzka, Pq(u0, d0, .145), Pq(u1, d0, .145), Pq(u1, d1, .145), Pq(u0, d1, .145), t=t, kier=UP)
    S.quad(g, "market_bialy", Pq(u0, d0, yk), Pq(u1, d0, yk), Pq(u1, d1, yk), Pq(u0, d1, yk), t=t, kier=-UP)
    S.quad(g, "biuro_sciana", Pq(u1, d0, .12), Pq(u1, d1, .12), Pq(u1, d1, yk), Pq(u1, d0, yk), kier=-t)
    for (dd, kk) in ((d0, -n), (d1, n)):
        S.quad(g, "biuro_sciana", Pq(u0, dd, .12), Pq(u1, dd, .12), Pq(u1, dd, yk), Pq(u0, dd, yk), kier=kk)
        S.box(g, "rama_ciemna", Pq(u0, dd, .12), t, UP, -kk, u1 - u0, .08, .02)                                   # cokolik
    for uc in np.arange(u0 + 1.0, u1 - .6, 1.25):                       # oprawy co 1,25 × 1,5 m (jasno jak w sklepie)
        for dc in np.arange(d0 + .9, d1 - .6, 1.5):
            S.box(g, "market_rama_okna", Pq(uc - .3, dc - .3, yk - .035), t, UP, -n, .6, .035, .6, bez=("-y", "+y"))
            S.quad(g, "mk_oprawa", Pq(uc - .29, dc - .29, yk - .035), Pq(uc + .29, dc - .29, yk - .035), Pq(uc + .29, dc + .29, yk - .035), Pq(uc - .29, dc + .29, yk - .035), t=t, kier=-UP)


def _regal_scienny(S, g, Pq, t, n, u, d0, d1, glab=.45, polki=(1.25, 1.6, 1.95, 2.3), modul=1.0):
    """Regał przy ścianie u (lico regału u − glab, zwrot −t): szafki dolne do 0,9 m z frontami szuflad i uchwytami, blat, nad nim
    otwarte półki w modułach z bokami — puste (towar dostarczy właściciel)."""
    D = -n; k = max(1, int(round((d1 - d0) / modul))); m_ = (d1 - d0) / k; ue = u - glab
    S.box(g, "polka_biala", Pq(ue, d0, .145), D, UP, t, d1 - d0, .76, glab)
    for i in range(k):
        a_ = d0 + i * m_
        for (y0, y1) in ((.03, .36), (.39, .74)):                                                             # fronty szuflad
            S.box(g, "polka_biala_front", Pq(ue - .02, a_ + .015, .145 + y0), D, UP, t, m_ - .03, y1 - y0, .02)
        S.box(g, "market_rama", Pq(ue - .05, a_ + m_ / 2 - .08, .145 + .62), D, UP, t, .16, .02, .03)            # uchwyt
    S.box(g, "market_rama", Pq(ue - .02, d0, .905), D, UP, t, d1 - d0, .035, glab + .02)                        # blat
    for i in range(k + 1):
        a_ = min(max(d0 + i * m_ - .01, d0), d1 - .02)
        S.box(g, "polka_biala", Pq(ue + .03, a_, .94), D, UP, t, .02, polki[-1] + .05 - .94, glab - .03)
    for y_ in polki:
        S.box(g, "polka_biala", Pq(ue + .03, d0, y_), D, UP, t, d1 - d0, .025, glab - .03)


def market_pasaz(S, g, f):
    """Pasaż marketu za przedsionkiem (układ właściciela 8.12; 10.12 04:44): na szerokości przedsionka od rozsuwanych drzwi
    (d 4,8) do ściany toalet (PASAZ_KONIEC). Lewa ściana — hala sprzedażowa (BraxSupermarket.WOsiedlu, wejście bokiem
    PASAZ_HALA_DRZWI, nad nim szyld sieci). Prawa — lokale: apteka (pierwsza), sklep RTV · GSM (ściana telewizorów i stoły
    telefonów PUSTE — towar dostarczy właściciel), dalej szafki na bagaż i ławki; na końcu toalety (damska, męska, dla osób
    z niepełnosprawnością). Lastryko, sufit kasetonowy z oprawami jak w przedsionku."""
    a_, b_, t, n, L_ = f; U_ = market_uklad(L_)
    u0, u1, d0, d1, hh = U_["ud"] - U_["dw"], U_["ud"] + U_["dw"], 4.8, PASAZ_KONIEC, 3.85
    uE = L_ - .3                                                            # 0,3 m przed ścianą zachodnią (market_do_wiezy)
    Pq = lambda u, d, y: a_ + t * u - n * d + UP * y
    D = -n
    S.quad(g, "lastryko", Pq(u0, d0, .145), Pq(u1, d0, .145), Pq(u1, d1, .145), Pq(u0, d1, .145), t=t, kier=UP)
    # sufit kasetonowy (jak w przedsionku): profile co ok. 0,6 m, co druga kaseta w osi z oprawą
    S.quad(g, "market_bialy", Pq(u0, d0, hh), Pq(u1, d0, hh), Pq(u1, d1, hh), Pq(u0, d1, hh), t=t, kier=-UP)
    nu, nd = max(2, int(round((u1 - u0) / .6))), max(2, int(round((d1 - d0) / .6)))
    su, sd = (u1 - u0) / nu, (d1 - d0) / nd
    for i in range(1, nu):
        S.box(g, "market_rama", Pq(u0 + i * su - .025, d0, hh - .06), D, UP, t, d1 - d0, .06, .05, bez=("+y",))
    for j in range(1, nd):
        S.box(g, "market_rama", Pq(u0, d0 + j * sd - .025, hh - .06), t, UP, D, u1 - u0, .06, .05, bez=("+y",))
    for i in range(nu):
        for j in range(nd):
            if (i + j) % 2 or i in (0, nu - 1): continue
            c0, c1 = u0 + i * su + .06, d0 + j * sd + .06
            S.quad(g, "mk_oprawa", Pq(c0, c1, hh - .025), Pq(c0 + su - .12, c1, hh - .025), Pq(c0 + su - .12, c1 + sd - .12, hh - .025), Pq(c0, c1 + sd - .12, hh - .025), t=t, kier=-UP)
    # lewa ściana: hala sprzedażowa z wejściem bokiem (portal z ramą, nad nim szyld sieci — ta sama naklejka co na białej wieży)
    h0, h1 = PASAZ_HALA_DRZWI; hp = 2.8
    for (a0, a1, y0, y1) in ((d0, h0, .12, hh), (h1, d1, .12, hh), (h0, h1, hp, hh)):
        S.quad(g, "mk_sciana", Pq(u0, a0, y0), Pq(u0, a1, y0), Pq(u0, a1, y1), Pq(u0, a0, y1), kier=t)
    for (dd, kk) in ((h0, D), (h1, -D)):
        S.quad(g, "mk_sciana", Pq(u0 - .12, dd, .12), Pq(u0, dd, .12), Pq(u0, dd, hp), Pq(u0 - .12, dd, hp), kier=kk)
    S.quad(g, "mk_sciana", Pq(u0 - .12, h0, hp), Pq(u0, h0, hp), Pq(u0, h1, hp), Pq(u0 - .12, h1, hp), kier=-UP)
    for dd in (h0 - .08, h1):
        S.box(g, "market_rama", Pq(u0, dd, .12), D, UP, -t, .08, hp + .08 - .12, .03)
    S.box(g, "market_rama", Pq(u0, h0 - .08, hp), D, UP, -t, h1 - h0 + .16, .08, .03)
    szw = 2.4; szh = szw * 440 / 1600; sc = (h0 + h1) / 2
    S.box(g, "market_bialy", Pq(u0, sc - szw / 2 - .05, 3.0), D, UP, -t, szw + .1, szh + .1, .04)
    S.quad(g, "szyld_wieza", Pq(u0 + .065, sc - szw / 2, 3.05), Pq(u0 + .065, sc + szw / 2, 3.05), Pq(u0 + .065, sc + szw / 2, 3.05 + szh), Pq(u0 + .065, sc - szw / 2, 3.05 + szh),
           uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=t)
    S.box(g, "rama_ciemna", Pq(u0, d0, .12), D, UP, -t, h0 - .08 - d0, .1, .02)
    S.box(g, "rama_ciemna", Pq(u0, h1 + .08, .12), D, UP, -t, d1 - h1 - .08, .1, .02)
    # prawa strona: lokale
    sciana_p = [(d0, PASAZ_SKLEPY[0][1])] + [(PASAZ_SKLEPY[i][2], PASAZ_SKLEPY[i + 1][1]) for i in range(len(PASAZ_SKLEPY) - 1)] + [(PASAZ_SKLEPY[-1][2], d1)]
    for (a0, a1) in sciana_p:
        S.quad(g, "mk_sciana", Pq(u1, a0, .12), Pq(u1, a1, .12), Pq(u1, a1, hh), Pq(u1, a0, hh), kier=-t)
        S.box(g, "rama_ciemna", Pq(u1 - .02, a0, .12), D, UP, t, a1 - a0, .1, .02)
    for (a0, a1) in [(PASAZ_SKLEPY[i][2], PASAZ_SKLEPY[i + 1][1]) for i in range(len(PASAZ_SKLEPY) - 1)]:
        S.quad(g, "biuro_sciana", Pq(u1 + .14, a0, 3.4), Pq(uE, a0, 3.4), Pq(uE, a1, 3.4), Pq(u1 + .14, a1, 3.4), kier=-UP)
    uvp = [(1, 0), (0, 0), (0, 1), (1, 1)]
    for (rodz, s0, s1, sd_) in PASAZ_SKLEPY:
        _witryna_pasazu(S, g, Pq, t, n, u1, s0, s1, sd_, hh, "pasaz_" + rodz, uvp)
        _lokal(S, g, Pq, t, n, u1 + .1, uE, s0, s1, 3.4, "lastryko" if rodz == "apteka" else "rtv_podloga")
        if rodz == "apteka":
            _regal_scienny(S, g, Pq, t, n, uE, s0 + .3, s1 - .3)                                           # ściana tylna
            S.quad(g, "apteka_krzyz", Pq(uE - .025, (s0 + s1) / 2 - .35, 2.5), Pq(uE - .025, (s0 + s1) / 2 + .35, 2.5),
                   Pq(uE - .025, (s0 + s1) / 2 + .35, 3.2), Pq(uE - .025, (s0 + s1) / 2 - .35, 3.2), uv1=uvp, kier=-t)
            # lada z dwoma stanowiskami (monitor, terminal), równoległa do witryny
            lu = u1 + 3.2
            S.box(g, "polka_biala", Pq(lu, s0 + 2.2, .145), D, UP, t, 3.6, .9, .6)
            S.box(g, "market_rama", Pq(lu - .03, s0 + 2.17, 1.045), D, UP, t, 3.66, .04, .66)
            for dc in (s0 + 3.0, s0 + 4.8):
                S.box(g, "rama_ciemna", Pq(lu + .3, dc - .28, 1.13), D, UP, t, .56, .34, .03)                 # monitor
                S.box(g, "rama_ciemna", Pq(lu + .35, dc - .04, 1.085), D, UP, t, .08, .06, .04)
        else:
            # ściana telewizorów: ciemny panel z szynami montażowymi w 3 rzędach i listwą LED — PUSTE (telewizory od właściciela)
            S.box(g, "polka_biala", Pq(uE - .5, s0 + .6, .145), D, UP, t, s1 - s0 - 1.2, .55, .5)
            S.quad(g, "rtv_panel", Pq(uE - .03, s0 + .4, .75), Pq(uE - .03, s1 - .4, .75), Pq(uE - .03, s1 - .4, 3.25), Pq(uE - .03, s0 + .4, 3.25), kier=-t)
            for y_ in (1.25, 1.95, 2.65):
                S.box(g, "market_rama", Pq(uE - .07, s0 + .6, y_), D, UP, t, s1 - s0 - 1.2, .05, .04)
            S.box(g, "mk_oprawa", Pq(uE - .12, s0 + .4, 3.28), D, UP, t, s1 - s0 - .8, .025, .09)
            # ściany boczne: panele lamelowe na akcesoria i telefony (każda lamela osobno, szczelina 1 cm) — puste
            for (dd, kk) in ((s0, 1), (s1, -1)):
                for y_ in np.arange(.5, 2.45, .15):
                    S.box(g, "polka_biala", Pq(u1 + 1.2, dd + kk * .015 - (0 if kk > 0 else .025), y_), t, UP, D, uE - .7 - (u1 + 1.2), .14, .025)
            # stoły ekspozycyjne telefonów: biały blat na cokole, na blacie podstawki z ładowarką (puste)
            for it_, dc in enumerate(np.linspace(s0 + 3.0, s1 - 3.0, 3)):
                tu = u1 + 3.6
                S.box(g, "rama_ciemna", Pq(tu + .2, dc - .7, .145), D, UP, t, 1.4, .72, .5)
                S.box(g, "polka_biala", Pq(tu, dc - .9, .865), D, UP, t, 1.8, .05, .9)
                for k_ in (range(6) if it_ < 2 else ()):                     # trzeci stół — laptopy (BraxSupermarket.RtvPasazu), bez podstawek
                    du = tu + (.25 if k_ < 3 else .65); dk = dc - .6 + (k_ % 3) * .6
                    S.box(g, "rama_ciemna", Pq(du, dk - .04, .915), D, UP, t, .08, .03, .06)
                    S.box(g, "rtv_panel", Pq(du + .02, dk - .035, .945), D, UP, t, .07, .12, .015)
            # lada z kasą przy wejściu
            S.box(g, "polka_biala", Pq(u1 + .8, s0 + .6, .145), D, UP, t, 2.4, 1.0, .6)
            S.box(g, "rama_ciemna", Pq(u1 + .77, s0 + .57, 1.145), D, UP, t, 2.46, .04, .66)
            S.box(g, "rama_ciemna", Pq(u1 + 1.0, s0 + 1.2, 1.185), D, UP, t, .5, .32, .03)
    # szafki na bagaż i ławki (prawa ściana za sklepem RTV)
    zs = PASAZ_SKLEPY[-1][2] + 1.0
    S.box(g, "szafki_bagaz", Pq(u1 - .5, zs, .145), D, UP, t, 2.4, 1.9, .5)
    for i in range(6):
        for j in range(4):
            S.box(g, "szafki_drzwi", Pq(u1 - .52, zs + .01 + i * .4, .17 + j * .47), D, UP, t, .38, .45, .02)
    for dc in (zs + 3.2, zs + 5.4):
        S.box(g, "lawka_drewno", Pq(u1 - .55, dc, .55), D, UP, t, 1.8, .06, .45)
        for x_ in (dc + .1, dc + 1.64):
            S.box(g, "stal_ocynk", Pq(u1 - .5, x_, .145), D, UP, t, .06, .405, .35)
    # koniec pasażu: ściana toalet, trzy drzwi z piktogramami, napis nad nimi
    S.quad(g, "mk_sciana", Pq(u0, d1, .12), Pq(u1, d1, .12), Pq(u1, d1, hh), Pq(u0, d1, hh), kier=n)
    S.box(g, "rama_ciemna", Pq(u0, d1 - .02, .12), t, UP, D, u1 - u0, .1, .02)
    for k_, wc in enumerate(("wc_damska", "wc_meska", "wc_niepeln")):
        c_ = u0 + (u1 - u0) * (k_ + .5) / 3; w_ = .9 if k_ < 2 else 1.0
        S.box(g, "drzwi_wc", Pq(c_ - w_ / 2, d1 - .04, .145), t, UP, D, w_, 2.1, .04)
        S.box(g, "market_rama", Pq(c_ - w_ / 2 - .06, d1 - .03, .12), t, UP, D, .06, 2.19, .03)
        S.box(g, "market_rama", Pq(c_ + w_ / 2, d1 - .03, .12), t, UP, D, .06, 2.19, .03)
        S.box(g, "market_rama", Pq(c_ - w_ / 2 - .06, d1 - .03, 2.25), t, UP, D, w_ + .12, .06, .03)
        S.box(g, "market_rama", Pq(c_ + w_ / 2 - .14, d1 - .07, 1.0), t, UP, D, .1, .025, .03)               # klamka
        S.quad(g, wc, Pq(c_ - .16, d1 - .065, 2.4), Pq(c_ + .16, d1 - .065, 2.4), Pq(c_ + .16, d1 - .065, 2.72), Pq(c_ - .16, d1 - .065, 2.72),
               uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=n)
    S.quad(g, "pasaz_wc", Pq((u0 + u1) / 2 - 1.1, d1 - .025, 2.95), Pq((u0 + u1) / 2 + 1.1, d1 - .025, 2.95), Pq((u0 + u1) / 2 + 1.1, d1 - .025, 3.5),
           Pq((u0 + u1) / 2 - 1.1, d1 - .025, 3.5), uv1=[(0, 0), (1, 0), (1, 1), (0, 1)], kier=n)


# 10.12 04:11 (właściciel: „dostałeś instrukcję, jak masz robić od Miasta Mistrzów… okna wyglądają słabo”): okna jak w banku
# Mistrzów — szyba przezroczysta z odbiciem 0,6, rama z realną głębią (7 cm × 12 cm, osobno słupki i rygle), ościeże ze ściany,
# parapet z blachy z kapinosem; za szybą zbudowane wnętrze (posadzka, sufit z panelami LED, ściany, meble) zamiast ciemnej płyty.
def _odejmij(r, h):
    """Prostokąt r=(u0,u1,v0,v1) minus otwór h — do 4 kawałków (lewy, prawy, dół, góra)."""
    if h[0] >= r[1] or h[1] <= r[0] or h[2] >= r[3] or h[3] <= r[2]: return [r]
    w = []
    if h[0] > r[0]: w.append((r[0], h[0], r[2], r[3]))
    if h[1] < r[1]: w.append((h[1], r[1], r[2], r[3]))
    um0, um1 = max(r[0], h[0]), min(r[1], h[1])
    if h[2] > r[2]: w.append((um0, um1, r[2], h[2]))
    if h[3] < r[3]: w.append((um0, um1, h[3], r[3]))
    return w


def _plyty(S, g, P, t, n, u0, u1, v0, v1, dziury, mat, pw, ph, ua, va, fuga=.012, gr=.025, uvf=None):
    """Płyty elewacyjne jak na wzorze — każda płyta osobną bryłą gr przed licem (d = 0 → −gr), fuga `fuga` między płytami
    (w fudze widać ciemne tło lica), siatka od (ua, va) co pw × ph, płyty przycięte do [u0,u1]×[v0,v1] i omijające `dziury`
    (okna, wejście, pilastry, pasy). uvf(u, v) → UV2 mapy zabrudzeń na licu płyty."""
    import math as _m
    e = fuga / 2
    ku = [ua + i * pw for i in range(_m.floor((u0 - ua) / pw), _m.ceil((u1 - ua) / pw) + 1)]
    kv = [va + j * ph for j in range(_m.floor((v0 - va) / ph), _m.ceil((v1 - va) / ph) + 1)]
    for j in range(len(kv) - 1):
        for i in range(len(ku) - 1):
            r = (max(u0, ku[i]), min(u1, ku[i + 1]), max(v0, kv[j]), min(v1, kv[j + 1]))
            if r[1] - r[0] < .05 or r[3] - r[2] < .05: continue
            cz = [r]
            for h in dziury:
                cz = [q for c in cz for q in _odejmij(c, h)]
            for (a0, a1, b0, b1) in cz:
                a0, a1, b0, b1 = a0 + e, a1 - e, b0 + e, b1 - e
                if a1 - a0 < .04 or b1 - b0 < .04: continue
                uv1 = [uvf(a0, b0), uvf(a1, b0), uvf(a1, b1), uvf(a0, b1)] if uvf else None
                S.quad(g, mat, P(a0, b0, -gr), P(a1, b0, -gr), P(a1, b1, -gr), P(a0, b1, -gr), uv1=uv1, t=t, kier=n)
                for q, kk in (((P(a0, b0, 0), P(a0, b0, -gr), P(a0, b1, -gr), P(a0, b1, 0)), -t), ((P(a1, b0, 0), P(a1, b1, 0), P(a1, b1, -gr), P(a1, b0, -gr)), t),
                              ((P(a0, b0, 0), P(a1, b0, 0), P(a1, b0, -gr), P(a0, b0, -gr)), -UP), ((P(a0, b1, 0), P(a0, b1, -gr), P(a1, b1, -gr), P(a1, b1, 0)), UP)):
                    S.quad(g, mat, *q, kier=kk)


def _okno_alu(S, g, Q, t, n, o0, o1, v0, v1, kol, rygle, mat_sc, mat_rama="market_rama_okna", szyba="market_szyba", gl=.25):
    """Okno w otworze o0..o1 × v0..v1 ściany o licu Q(u, v, 0) (Q(u, v, d): d > 0 w głąb): ościeże gl z materiału ściany,
    rama 7 × 12 cm z osią na gl − 0,08, kol pól (słupki), rygle na podanych wysokościach, szyba w osi ramy, parapet."""
    w, h = .07, .12; dr = gl - .08
    for q, kk in (((Q(o0, v0), Q(o0, v1), Q(o0, v1, gl), Q(o0, v0, gl)), t), ((Q(o1, v0), Q(o1, v1), Q(o1, v1, gl), Q(o1, v0, gl)), -t),
                  ((Q(o0, v1), Q(o1, v1), Q(o1, v1, gl), Q(o0, v1, gl)), -UP), ((Q(o0, v0), Q(o1, v0), Q(o1, v0, gl), Q(o0, v0, gl)), UP)):
        S.quad(g, mat_sc, *q, kier=kk)
    S.quad(g, szyba, Q(o0, v0, dr), Q(o1, v0, dr), Q(o1, v1, dr), Q(o0, v1, dr), t=t, kier=n)
    o = lambda u, v: Q(u, v, dr + h / 2)
    S.box(g, mat_rama, o(o0, v0), t, UP, n, o1 - o0, w, h); S.box(g, mat_rama, o(o0, v1 - w), t, UP, n, o1 - o0, w, h)
    S.box(g, mat_rama, o(o0, v0 + w), t, UP, n, w, v1 - v0 - 2 * w, h); S.box(g, mat_rama, o(o1 - w, v0 + w), t, UP, n, w, v1 - v0 - 2 * w, h)
    for j in range(1, kol):
        uj = o0 + j * (o1 - o0) / kol
        S.box(g, mat_rama, Q(uj - w / 2, v0 + w, dr + .05), t, UP, n, w, v1 - v0 - 2 * w, .1)
    for v_ in rygle:
        S.box(g, mat_rama, Q(o0 + w, v_ - w / 2, dr + .045), t, UP, n, o1 - o0 - 2 * w, w, .09)
    S.box(g, "obrobka", Q(o0 - .04, v0 - .045, dr - h / 2), t, UP, n, o1 - o0 + .08, .045, dr - h / 2 + .06)      # parapet
    S.box(g, "obrobka", Q(o0 - .04, v0 - .075, -.02), t, UP, n, o1 - o0 + .08, .03, .04)                          # kapinos


def _wnetrze_biura(S, g, P, t, n, u0, u1, y0, y1, d0, d1, sciany=(), pola=()):
    """Pomieszczenie za szybami (P(u, v, d): d > 0 w głąb): posadzka, sufit z panelami LED nad każdym polem okna, ściana tylna,
    boczne, ścianki działowe na u w `sciany`; w każdym polu biurka z monitorami i krzesłami przodem do okna."""
    S.quad(g, "biuro_podloga", P(u0, y0, d0), P(u1, y0, d0), P(u1, y0, d1), P(u0, y0, d1), t=t, kier=UP)
    S.quad(g, "market_bialy", P(u0, y1, d0), P(u1, y1, d0), P(u1, y1, d1), P(u0, y1, d1), t=t, kier=-UP)
    S.quad(g, "biuro_sciana", P(u0, y0, d1), P(u1, y0, d1), P(u1, y1, d1), P(u0, y1, d1), t=t, kier=n)
    for (uu, kk) in ((u0, t), (u1, -t)):
        S.quad(g, "biuro_sciana", P(uu, y0, d0), P(uu, y0, d1), P(uu, y1, d1), P(uu, y1, d0), kier=kk)
    for uu in sciany:
        for kk in (t, -t):
            S.quad(g, "biuro_sciana", P(uu + (.005 if kk[0] == t[0] else -.005), y0, d0), P(uu, y0, d1), P(uu, y1, d1), P(uu, y1, d0), kier=kk)
    for (p0, p1) in pola:
        for c_ in np.linspace(p0 + .7, p1 - .7, max(1, int((p1 - p0) / 1.6))):
            for dd in (d0 + .9, d0 + 2.2):
                if dd + .3 > d1: continue
                # oprawa LED 60 × 60 cm w obudowie 3,5 cm pod sufitem (zasada migotania: ≥ 2 cm od sufitu)
                S.box(g, "market_rama_okna", P(c_ - .3, y1 - .035, dd - .3), t, UP, -n, .6, .035, .6, bez=("-y", "+y"))
                S.quad(g, "mk_oprawa", P(c_ - .29, y1 - .035, dd - .29), P(c_ + .29, y1 - .035, dd - .29), P(c_ + .29, y1 - .035, dd + .29), P(c_ - .29, y1 - .035, dd + .29), t=t, kier=-UP)
        for c_ in np.arange(p0 + .55, p1 - 1.0, 1.75):
            S.box(g, "biuro_biurko", P(c_, y0 + .72, d0 + .55), t, UP, -n, 1.4, .04, .7)                 # blat
            for uu in (c_ + .05, c_ + 1.3):
                S.box(g, "rama_ciemna", P(uu, y0, d0 + .6), t, UP, -n, .05, .72, .6)                    # nogi (płyty boczne)
            S.box(g, "rama_ciemna", P(c_ + .45, y0 + .78, d0 + 1.05), t, UP, -n, .5, .32, .03)            # monitor
            S.box(g, "rama_ciemna", P(c_ + .6, y0 + .76, d0 + 1.08), t, UP, -n, .2, .02, .12)
            S.box(g, "fotel_biuro", P(c_ + .45, y0 + .42, d0 + 1.45), t, UP, -n, .5, .1, .5)                # krzesło: siedzisko
            S.box(g, "fotel_biuro", P(c_ + .45, y0 + .52, d0 + 1.88), t, UP, -n, .5, .5, .07)               # oparcie
            S.box(g, "rama_ciemna", P(c_ + .68, y0, d0 + 1.68), t, UP, -n, .04, .42, .04)


def _klatka_schodowa(S, g, X, u0, u1, d0, d1, y_top, kond=3.6):
    """Klatka schodowa za przeszkloną ścianą (X(u, d, y)): spoczniki przy obu końcach, biegi dwuramienne między nimi,
    balustrada z poręczą — widoczna przez szybę jak w prawdziwej klatce."""
    um = (u0 + u1) / 2; L_ = d1 - d0 - 3.0; nb = max(8, int(round(kond / 2 / .175)))
    y = 0.0
    while y + kond <= y_top + .01:
        S.box(g, "cokol", X(u0, d0, y + kond / 2 - .2), X(u1, d0, 0) - X(u0, d0, 0), UP, X(u0, d0 + 1, 0) - X(u0, d0, 0), u1 - u0, .2, 1.4)
        S.box(g, "cokol", X(u0, d1 - 1.4, y + kond - .2), X(u1, d0, 0) - X(u0, d0, 0), UP, X(u0, d0 + 1, 0) - X(u0, d0, 0), u1 - u0, .2, 1.4)
        for k in range(nb):                                     # bieg 1: od spocznika przedniego w górę ku tyłowi (połowa szerokości)
            dd = d0 + 1.4 + k * L_ / nb; yy = y + kond / 2 + (k + 1) * (kond / 2) / nb
            S.box(g, "lastryko", X(u0, dd, yy - .175), X(u1, d0, 0) - X(u0, d0, 0), UP, X(u0, d0 + 1, 0) - X(u0, d0, 0), um - u0 - .05, .175, L_ / nb)
        for k in range(nb):                                     # bieg 2: z parteru/spocznika tylnego niżej (druga połowa szerokości)
            dd = d1 - 1.4 - (k + 1) * L_ / nb; yy = y + (k + 1) * (kond / 2) / nb
            S.box(g, "lastryko", X(um + .05, dd, yy - .175), X(u1, d0, 0) - X(u0, d0, 0), UP, X(u0, d0 + 1, 0) - X(u0, d0, 0), u1 - um - .05, .175, L_ / nb)
        S.rura(g, "stal_ocynk", X(um, d0 + 1.4, y + kond / 2 + .95), X(um, d1 - 1.4, y + kond + .95), .025, seg=6)
        y += kond

def market_pergola(S, g, P, U, yt, t, n):
    """Pergola na dachu wg wzoru: ciągła szara belka (wzór y 255–290) od okrągłej wieży (x 250) do szarej części nad
    przeszkleniem (x 1376), na krótkich słupkach 0,58 m w miejscach ze wzoru (x 448, 592, 725, 921, 1090, 1250); tylna
    lżejsza belka 3,7 m w głębi, pod belkami lamele (z parkingu „ząbki” pod belką i prześwit nieba między słupkami)."""
    X, V = U["X"], U["V"]
    u0, u1 = X(250), X(1376)
    yb0, yb1 = V(290), V(255)                      # belka frontowa: spód, wierzch
    D0, D1 = .02, 3.7                              # lico belki frontowej / tylnej (w głąb od lica ściany)
    pw = X(21) - X(0)
    osie = [X(x) for x in (448, 592, 725, 921, 1090, 1250)]
    for c in osie:
        for d0 in (D0 + .05, D1 - .45):
            S.box(g, "market_pergola", P(c - pw / 2, yt + .02, d0 + .45), t, UP, n, pw, yb0 - yt - .02, .45, bez=("-y",))
        S.box(g, "market_pergola", P(c - .1, yb1 - .3, D1 - .45), t, UP, n, .2, .3, D1 - .45 - D0 - .55, bez=("-z", "+z"))
    S.box(g, "market_pergola", P(u0, yb0, D0 + .55), t, UP, n, u1 - u0, yb1 - yb0, .55)
    S.box(g, "market_pergola", P(u0, yb0 + .3, D1), t, UP, n, u1 - u0, yb1 - yb0 - .3, .45)
    # 10.12: bez lamel pod belkami — na wzorze między słupkami widać niebo
    # lewy koniec (wzór x 250–370): skośny dźwigar od szczytu okrągłej wieży w dół na dach przychodni
    A_, B_ = P(X(250), V(250), .3), P(X(372), V(322), .3); ex_ = nrm(B_ - A_); ey_ = nrm(np.cross(-n, ex_))
    if np.dot(ey_, UP) < 0: ey_ = -ey_
    S.box(g, "market_pergola", A_ - ey_ * .4, ex_, ey_, -n, float(np.linalg.norm(B_ - A_)), .4, .5)
    # maszty odgromowe / anteny (wzór: cienkie pręty nad pergolą)
    for x_, y_ in ((315, 170), (490, 170), (825, 228), (975, 228), (1142, 200), (1216, 200)):
        S.rura(g, "stal_ocynk", P(X(x_), yt, 1.6), P(X(x_), V(y_), 1.6), .03, seg=6)


def market_front_glowny(S, g, f, H, att, P_obrys=None):
    """Front główny marketu od parkingu wg wzoru właściciela (10.12 02:41–02:47; współrzędne — market_uklad / wz):
    • od wschodu: przeszklona klatka (siatka białych ram), biała płetwa, biała okrągła wieża, przychodnia (szyld na szczycie,
      piętro z dwoma pasami okien i balustradą, baner rejestracji, parter: drzwi z szyldem nad nimi, zielona tablica
      gabinetów, biały panel apteki), lampa nad parterem;
    • market: ściana z płyt do +10,6, 4 pola okien (4 × 3 kwatery w białych ramach), pod nimi w jednej linii 5 dużych banerów
      4:3 (pliki właściciela — paczka szyfrowana), jasny pas nad parterem, parter z płyt BEZ małych plakatów (02:47), biały
      panel powitalny; pergola z belką i masztami na dachu;
    • przeszklona klatka z białymi lamelami i oknem 2 × 3 nad wejściem, wejście (drzwi rozsuwane, nadświetle, plakat na
      szybie, bankomaty), niebieska tabliczka „26”, szary pilaster, pionowy pas szkła, biała wieża z szyldem sieci na
      szczycie, żółty kontener; żółte słupki w miejscach ze wzoru."""
    a, b, t, n, L = f
    U = market_uklad(L); X, V = U["X"], U["V"]
    uC1, us0, uP, uW, uG0, uG1, ud, gl, yt = (U[k] for k in ("uC1", "us0", "uP", "uW", "uG0", "uG1", "ud", "gl", "yt"))
    P = lambda u, v, d=0.0: a + t * u + UP * v - n * d            # d > 0: w głąb budynku, d < 0: przed elewacją
    Y0 = -.25; T = "market_plytki"; DF = 4.6; MB = "market_bialy"
    U4 = [(0, 0), (1, 0), (1, 1), (0, 1)]

    def nakl(m, u0, u1, v0, v1, d):
        S.quad(g, m, P(u0, v0, d), P(u1, v0, d), P(u1, v1, d), P(u0, v1, d), uv1=U4, t=t, kier=n)

    # --- podwyższona część frontowa (wzór: ściana z płyt do +10,6, na niej pergola): skrzynia za licem od przychodni do klatki
    cu0 = X(247)
    if yt > H + .2:
        S.box(g, "papa", P(cu0, H, 0), t, UP, -n, us0 - cu0, yt - H, DF, bez=("-x", "+x", "-y", "-z", "+z"))
        S.box(g, MB, P(cu0, H, 0), t, UP, -n, us0 - cu0, yt - H, DF, bez=("+x", "-y", "+y", "-z"))
    # --- ściana z płyt: okna 4 pól, wnęka wejścia (od uG0 do początku klatki)
    OV0, OV1 = V(450), V(387)
    otw = [(o0 - uC1, o1 - uC1, OV0 - Y0, OV1 - Y0) for (o0, o1) in U["przesla"]] + [(uG0 - uC1, us0 - uC1, 0, 3.9 - Y0)]
    # upływ czasu (rynek_bdg/brud.py, instrukcja Mistrzów): ściana lica z UV2 w układzie mapy zabrudzeń (market_brud_front)
    Lw_, Hw_ = us0 - uC1, yt - Y0; k_ = 1 - 2 * .02
    S.sciana(g, "market_fuga", P(uC1, Y0), t, Lw_, Hw_, otw)                                       # tło fug (cień w szczelinach)
    # płyty jak na wzorze (moduł 1,125 m × ok. 0,55 m, siatka od nadproża okien), omijają okna, wejście, pilastry i jasny pas
    ph_ = (yt - OV1) / max(1, round((yt - OV1) / .55))
    dz_ = [(o0, o1, OV0, OV1) for (o0, o1) in U["przesla"]] + [(uG0, us0, Y0, 3.9)] + \
          [(p0_, p1_, 3.9 if p1_ > uG0 else Y0, yt) for (p0_, p1_) in U["pil"]] + [(uC1, uG0, V(598), V(572))]
    _plyty(S, g, P, t, n, uC1, us0, .27, yt, dz_, "market_plytki_front", 1.125, ph_, uC1, OV1,
           uvf=lambda u_, v_: ((.02 * Lw_ / k_ + u_ - uC1) / (Lw_ / k_), (.02 * Hw_ / k_ + v_ - Y0) / (Hw_ / k_)))
    S.box(g, "obrobka", P(uC1, yt, .32), t, UP, n, us0 - uC1, .05, .48)                                        # obróbka szczytu
    for (p0_, p1_) in U["pil"]:                                    # pilastry 10 cm przed licem, na całą wysokość (nad wejściem od +3,9)
        v0p = 3.9 if p1_ > uG0 else Y0
        S.box(g, T, P(p0_, v0p, 0), t, UP, n, p1_ - p0_, yt - v0p, .1, bez=("-z", "+z"))
        # lico pilastra też z płyt (wzór: fugi poziome przechodzą przez pilastry), tło fug 10 cm przed licem ściany
        Pp_ = lambda u_, v_, d_=0.0: P(u_, v_, d_ - .1)
        S.quad(g, "market_fuga", Pp_(p0_, v0p), Pp_(p1_, v0p), Pp_(p1_, yt), Pp_(p0_, yt), t=t, kier=n)
        _plyty(S, g, Pp_, t, n, p0_, p1_, max(v0p, .27), yt, [], "market_plytki_front", 1.125, ph_, p0_, OV1,
               uvf=lambda u_, v_: ((.02 * Lw_ / k_ + u_ - uC1) / (Lw_ / k_), (.02 * Hw_ / k_ + v_ - Y0) / (Hw_ / k_)))
    market_pergola(S, g, P, U, yt, t, n)
    # parter: cokół, jasny pas nad parterem (wzór y 572–598), BEZ plakatów; biały panel powitalny (x 1075–1230)
    S.box(g, "cokol", P(uC1, Y0, 0), t, UP, n, uG0 - uC1, .27 - Y0, .03, bez=("-z",))
    S.box(g, "market_parter", P(uC1, V(598), 0), t, UP, n, uG0 - uC1, V(572) - V(598), .05, bez=("-z",))
    S.box(g, MB, P(X(1075), V(707), -.1), t, UP, n, X(1230) - X(1075), V(597) - V(707), .04)              # przed pilastrem
    nakl("market_witamy", X(1075) + .02, X(1230) - .02, V(707) + .02, V(597) - .02, -.165)
    # 5 dużych banerów w jednej linii pod oknami (pliki właściciela 4:3), aluminiowe ramy 4 cm przed licem
    # proporcja jak na wzorze (≈1,22; pliki 4:3 rozciągnięte w pionie o 9 %), od pasa nad parterem prawie do okien
    bg_ = .06; bw = ((X(1262) - uC1) - 4 * bg_) / 5; bh = bw / 1.22; b0 = uC1 + .01; bt = OV0 - .13
    for i in range(5):
        u0_ = b0 + i * (bw + bg_)
        S.box(g, "market_rama", P(u0_ - .04, bt - bh - .04, -.105), t, UP, n, bw + .08, bh + .08, .045)   # przed pilastrami (lico −0,1)
        nakl("baner_f%d" % (i + 1), u0_, u0_ + bw, bt - bh, bt, -.175)
    # okna: 4 × 3 kwatery (wzór: rzędy y 389 / 407 / 430 / 449) — rama aluminiowa z głębią, szyba przezroczysta, za nią biura
    for (o0, o1) in U["przesla"]:
        _okno_alu(S, g, P, t, n, o0, o1, OV0, OV1, 4, (V(430), V(407)), T)
    pil_u = [(p0_ + p1_) / 2 for (p0_, p1_) in U["pil"][1:-1]]
    _wnetrze_biura(S, g, P, t, n, uC1 + .15, us0 - .15, OV0 - .85, OV1 + .35, .32, 4.3, sciany=pil_u, pola=U["przesla"])
    # --- przeszklona klatka nad wejściem (us0..uP, +4,03…+10,56): białe lamele (tekstura z mipmapami — cienkie pasy z
    # geometrii migoczą), w środku okno 2 × 3 z czystego szkła; białe słupki ram, góra w białej obróbce
    kv0, kv1 = V(570), V(332); cw0, cw1, cv0, cv1 = X(1285), X(1385), V(450), V(392)
    fr = lambda uu, vv: ((uu - us0) / (uP - us0), (vv - kv0) / (kv1 - kv0))
    for (ua_, ub_, va_, vb_) in ((us0, uP, kv0, cv0), (us0, uP, cv1, kv1), (us0, cw0, cv0, cv1), (cw1, uP, cv0, cv1)):
        S.quad(g, "market_lamele", P(ua_, va_, .145), P(ub_, va_, .145), P(ub_, vb_, .145), P(ua_, vb_, .145),
               uv1=[fr(ua_, va_), fr(ub_, va_), fr(ub_, vb_), fr(ua_, vb_)], t=t, kier=n)
    S.quad(g, "market_szyba", P(cw0, cv0, .17), P(cw1, cv0, .17), P(cw1, cv1, .17), P(cw0, cv1, .17), t=t, kier=n)
    _wnetrze_biura(S, g, P, t, n, us0 + .12, uP - .12, cv0 - .9, cv1 + .4, .35, 3.2)                   # spocznik klatki za szybą
    for v_ in np.linspace(cv0, cv1 - .07, 4):
        S.box(g, MB, P(cw0, v_, .145), t, UP, n, cw1 - cw0, .07, .07, bez=("-z",))
    for u_ in (cw0, (cw0 + cw1) / 2 - .035, cw1 - .07):
        S.box(g, MB, P(u_, cv0, .145), t, UP, n, .07, cv1 - cv0, .07, bez=("-z",))
    for u_ in (us0, X(1330), uP - .1):
        S.box(g, MB, P(u_, kv0, .145), t, UP, n, .1, kv1 - kv0, .1, bez=("-z",))
    S.box(g, MB, P(us0, kv1, .145), t, UP, n, uP - us0, V(320) - kv1, .12, bez=("-z",))
    S.box(g, MB, P(uG0, 3.9, 0), t, UP, n, uP - uG0, kv0 - 3.9, .05, bez=("-z",))                         # nadproże nad wejściem
    S.box(g, "papa", P(us0, H, .2), t, UP, -n, uP - us0, V(320) - H, DF - .2, bez=("-x", "+x", "-y", "-z", "+z"))
    S.box(g, MB, P(us0, H, .2), t, UP, -n, uP - us0, V(320) - H, DF - .2, bez=("-x", "-y", "+y", "-z"))
    # skośny przeszklony daszek pod końcem belki pergoli (wzór x 1267–1376, y 332 → 290)
    q0, q1 = P(us0, V(332), .25), P(X(1376), V(290), .25); q2, q3 = q1 + (-n) * 3.4, q0 + (-n) * 3.4
    S.quad(g, "market_szklo", q0, q1, q2, q3, kier=nrm(np.cross(q1 - q0, -n)) if np.dot(np.cross(q1 - q0, -n), UP) > 0 else -nrm(np.cross(q1 - q0, -n)))
    for (pa_, pb_) in ((q0, q1), (q3, q2)):
        S.rura(g, "market_rama", pa_, pb_, .05, seg=6)
    # --- wejście (wnęka uG0..uG1, 1,2 m w głębi, do +3,9): drzwi rozsuwane w osi ud, nadświetle, szyba stała, plakat na szybie
    for q, kk in (((P(uG0, Y0), P(uG0, 3.9), P(uG0, 3.9, gl), P(uG0, Y0, gl)), t), ((P(uG1, Y0), P(uG1, 3.9), P(uG1, 3.9, gl), P(uG1, Y0, gl)), -t),
                  ((P(uG0, 3.9), P(uG1, 3.9), P(uG1, 3.9, gl), P(uG0, 3.9, gl)), -UP)):
        S.quad(g, MB, *q, kier=kk)
    dd_, hd_ = U["dd"], U["hd"]                                                                 # pół szerokości i wysokość drzwi
    S.quad(g, "market_szyba", P(uG0, hd_ + .08, gl + .03), P(uG1, hd_ + .08, gl + .03), P(uG1, 3.88, gl + .03), P(uG0, 3.88, gl + .03), t=t, kier=n)   # nadświetle
    S.quad(g, "market_szyba", P(uG0, .12, gl + .03), P(ud - dd_, .12, gl + .03), P(ud - dd_, hd_, gl + .03), P(uG0, hd_, gl + .03), t=t, kier=n)
    S.quad(g, "market_szyba", P(ud + dd_, .12, gl + .03), P(uG1, .12, gl + .03), P(uG1, hd_, gl + .03), P(ud + dd_, hd_, gl + .03), t=t, kier=n)
    nakl("plakat_wejscie", ud + dd_ + .07, uG1 - .08, .2, min(hd_ - .05, .2 + 2.2), gl + .005)
    S.box(g, "market_rama", P(uG0, hd_, gl), t, UP, -n, uG1 - uG0, .08, .08)
    S.box(g, "market_rama", P(uG0, 3.86, gl), t, UP, -n, uG1 - uG0, .06, .08)
    for u_ in (uG0 + .04, ud - dd_, ud + dd_, uG1 - .04):
        S.box(g, "market_rama", P(u_ - .04, .12, gl), t, UP, -n, .08, 3.76, .1)
    S.box(g, "market_rama", P(ud - .04, hd_, gl), t, UP, -n, .08, 3.88 - hd_, .1)              # słupek tylko w nadświetlu (03:35: nie w drzwiach)
    for s_ in (-1, 1):                                                                         # skrzydła drzwi (rozsunięte do boków)
        S.box(g, "market_rama", P(ud + s_ * (dd_ - .03) - .03, .12, gl - .06), t, UP, -n, .06, hd_ - .12, .04)
    S.box(g, "rama_ciemna", P(ud - dd_, .12, .3), t, UP, -n, 2 * dd_, .015, .8)                # wycieraczka przed drzwiami
    S.box(g, "rama_ciemna", P(ud - .6, 3.62, gl - .02), t, UP, n, 1.2, .2, .18)                # kaseta czujnika i napędu nad drzwiami
    # od uG1 do szarego pilastra: ciemna szyba w licu, przed nią bankomat i niebieski automat (wzór x 1375–1418)
    S.quad(g, "szyba_drzwi", P(uG1, .12, .145), P(uP, .12, .145), P(uP, 3.9, .145), P(uG1, 3.9, .145), t=t, kier=n)
    S.box(g, "market_rama", P(uG1, Y0, .1), t, UP, -n, .1, 3.9 - Y0, .1)
    S.box(g, "rama_ciemna", P(X(1375), 0, -.05), t, UP, n, X(1392) - X(1375), 1.8, .6)
    S.box(g, "bankomat", P(X(1392), 0, -.12), t, UP, n, X(1418) - X(1392), V(652), .6)
    S.quad(g, "bankomat_ekran", P(X(1392) + .12, 1.05, -.745), P(X(1418) - .12, 1.05, -.745), P(X(1418) - .12, 1.4, -.745), P(X(1392) + .12, 1.4, -.745), t=t, kier=n)
    # --- szary pilaster z tabliczką „26” i małą niebieską tablicą, szara część nad klatką, pas szkła, biała wieża
    yw = V(212); uS1 = X(1435)
    S.box(g, "market_pylon", P(uP, Y0, DF), t, UP, n, uS1 - uP, yw - Y0, DF + .1, bez=("-y",))
    S.box(g, "market_pylon", P(X(1376), kv1, DF), t, UP, n, uP - X(1376), yw - kv1, DF + .1, bez=("-y",))
    S.box(g, "obrobka", P(X(1376) - .02, yw, DF + .02), t, UP, n, uS1 - X(1376) + .04, .08, DF + .14)
    S.box(g, MB, P(X(1388), V(573), -.1), t, UP, n, X(1416) - X(1388), V(548) - V(573), .03, bez=("-z",))
    nakl("numer_26n", X(1390), X(1414), V(571), V(550), -.155)
    S.box(g, "bankomat", P(X(1418), V(645), -.1), t, UP, n, X(1432) - X(1418), V(635) - V(645), .02, bez=("-z",))
    sv0, sv1 = V(695), V(280)
    # 10.12 05:22 (właściciel: „po prawej te szybki… przed filarem” — pionowy pas szkła przy białej wieży): 18 kwater jak okna
    # Mistrzów — szyba przezroczysta, biała rama 7 × 12 cm z głębią, osobne ślemiona; za szybą jasny szyb klatki (ściany, nie pustka)
    for (va_, vb_) in ((Y0, sv0), (sv1, yw)):
        S.quad(g, MB, P(uS1, va_, .1), P(uW, va_, .1), P(uW, vb_, .1), P(uS1, vb_, .1), t=t, kier=n)
    Ps_ = lambda u_, v_, d_=0.0: P(u_, v_, d_ + .1)
    _okno_alu(S, g, Ps_, t, n, uS1 + .025, uW - .025, sv0, sv1, 1, tuple(np.linspace(sv0, sv1, 19)[1:-1]), MB, gl=.2)
    S.quad(g, "biuro_sciana", Ps_(uS1, sv0, .9), Ps_(uW, sv0, .9), Ps_(uW, sv1, .9), Ps_(uS1, sv1, .9), t=t, kier=n)
    for (uu_, kk_) in ((uS1 + .025, t), (uW - .025, -t)):
        S.quad(g, "biuro_sciana", Ps_(uu_, sv0, .2), Ps_(uu_, sv0, .9), Ps_(uu_, sv1, .9), Ps_(uu_, sv1, .2), kier=kk_)
    for v_ in np.arange(sv0 + 1.6, sv1 - .3, 3.2):                                                       # oprawy w szybie klatki
        S.box(g, "mk_oprawa", Ps_(uS1 + .08, v_, .86), t, UP, -n, uW - uS1 - .16, .04, .02)
    S.box(g, MB, P(uW, Y0, DF), t, UP, n, L - uW, yw - Y0, DF + .5, bez=("-y", "+y", "+z"))
    S.sciana(g, "market_bialy_wieza", P(uW, Y0, -.5), t, L - uW, yw - Y0, (), uv1_skala=((L - uW) / .96, (yw - Y0) / .96),
             uv1_o=(.02 * (L - uW) / .96, .02 * (yw - Y0) / .96))
    S.quad(g, "papa", P(uW, yw, -.5), P(L, yw, -.5), P(L, yw, DF), P(uW, yw, DF), t=t, kier=UP)
    S.box(g, "obrobka", P(uW - .02, yw, DF + .02), t, UP, n, L - uW + .04, .1, DF + .56)
    nakl("szyld_wieza", X(1472), X(1640), V(288), V(242), -.53)
    # żółty kontener przy wieży (wzór x 1504–1637, y 625–710): skrzynia na nóżkach, podział na pola, tabliczka
    k0, k1, kv = X(1504), X(1637), V(625)
    S.box(g, "market_kontener", P(k0, .15, -.6), t, UP, n, k1 - k0, kv - .15, 1.3)
    for u_ in (k0 + (k1 - k0) / 3, k0 + 2 * (k1 - k0) / 3):
        S.box(g, "rama_ciemna", P(u_ - .01, .3, -1.9), t, UP, n, .02, kv - .45, .012)
    for u_ in (k0 + .1, k1 - .2):
        for d_ in (-.7, -1.8):
            S.box(g, "rama_ciemna", P(u_, 0, d_), t, UP, n, .1, .15, .1)
    S.box(g, MB, P(k1 - .7, kv - .45, -1.9), t, UP, n, .5, .2, .012)
    # --- wschodni koniec: przychodnia, okrągła wieża, płetwa i przeszklona klatka (wzór x 17–610)
    market_przychodnia(S, g, a, t, n, P, Y0, U, P_obrys)
    # --- żółte słupki w miejscach ze wzoru, 0,55 m przed licem stojącej za nimi ściany
    db_ = getattr(S, "_market_db", 4.15)
    for x_ in (35, 90, 170, 225, 393, 480, 565, 650, 695, 754, 800, 849, 895, 947, 1021, 1093, 1119, 1203, 1247, 1281, 1397, 1428, 1460, 1641):
        u_ = X(x_)
        if uG0 - .35 < u_ < uG1 + .35: continue                                                # 03:35: „słupek stoi w drzwiach”
        lico = -db_ if u_ < uC1 else (-.6 if u_ > uW else (-.1 if u_ > uP else 0.0))
        S.rura(g, "slupek_zolty", P(u_, 0, lico - .55), P(u_, .9, lico - .55), .08, seg=8)
    # --- przed przychodnią (m0, m4, m5): billboard na dwóch słupach z naświetlaczami i parkomat
    market_billboard(S, g, P(-11.8, 0, -8.5), t, n)
    R_ = lambda u0_, u1_, d0_, d1_: shapely.geometry.Polygon([tuple(P(u_, 0, d_)[[0, 2]]) for (u_, d_) in ((u0_, d0_), (u1_, d0_), (u1_, d1_), (u0_, d1_))])
    S.wyciecia = getattr(S, "wyciecia", []) + [R_(k0 - .1, k1 + .1, -1.95, 0)]


def market_przychodnia(S, g, a, t, n, P, Y0, U, P_obrys=None):
    """Wschodni koniec frontu wg wzoru właściciela (x 17–610): przychodnia wysunięta przed lico marketu na głębokość
    wypukłości obrysu OSM, przed nią na wschodzie biała okrągła wieża i przeszklona klatka z białą płetwą."""
    X, V = U["X"], U["V"]
    db = 4.6
    if P_obrys is not None:
        pk = [np.array([x_, 0., z_]) for (x_, z_) in P_obrys.exterior.coords]
        wyp = [float(np.dot(q - a, n)) for q in pk if np.dot(q - a, n) > .35 and np.linalg.norm(q - a) < 12.0]
        if wyp: db = max(wyp) + .15
    S._market_db = db
    MB = "market_bialy"; U4 = [(0, 0), (1, 0), (1, 1), (0, 1)]
    u0, u1 = X(247), U["uC1"]; W = u1 - u0; yk = V(320)
    F = -db
    Q = lambda u, v, dd=0.0: P(u, v, F + dd)

    def nakl(m, ua_, ub_, va_, vb_, dd):
        S.quad(g, m, Q(ua_, va_, dd), Q(ub_, va_, dd), Q(ub_, vb_, dd), Q(ua_, vb_, dd), uv1=U4, t=t, kier=n)

    S.box(g, MB, P(u0, Y0, 0), t, UP, n, W, yk - Y0, db, bez=("-z", "-y", "+z"))
    S.box(g, "obrobka", P(u0 - .03, yk, .03), t, UP, n, W + .06, .06, db + .06)
    dz = (X(260), X(330)); db_ = (X(335), X(372)); vd = V(632)
    g1, g2 = (X(265), X(385)), (X(407), X(579)); ov0, ov1 = V(450), V(398)
    otw = [(dz[0] - u0, dz[1] - u0, 0, vd - Y0), (db_[0] - u0, db_[1] - u0, 0, vd - Y0),
           (g1[0] - u0, g1[1] - u0, ov0 - Y0, ov1 - Y0), (g2[0] - u0, g2[1] - u0, ov0 - Y0, ov1 - Y0)]
    S.sciana(g, "market_bialy_przych", Q(u0, Y0), t, W, yk - Y0, otw, uv1_skala=(W / .96, (yk - Y0) / .96), uv1_o=(.02 * W / .96, .02 * (yk - Y0) / .96))
    # parter: drzwi przychodni (szklane dwuskrzydłowe w białej ramie) i boczne drzwi z tabliczką i domofonem
    for (ua_, ub_) in (dz, db_):
        for q_, kk in (((Q(ua_, Y0), Q(ua_, vd), Q(ua_, vd, .18), Q(ua_, Y0, .18)), t), ((Q(ub_, Y0), Q(ub_, vd), Q(ub_, vd, .18), Q(ub_, Y0, .18)), -t),
                       ((Q(ua_, vd), Q(ub_, vd), Q(ub_, vd, .18), Q(ua_, vd, .18)), -UP)):
            S.quad(g, MB, *q_, kier=kk)
        S.quad(g, "market_szyba", Q(ua_, .1, .15), Q(ub_, .1, .15), Q(ub_, vd, .15), Q(ua_, vd, .15), t=t, kier=n)
        for u_ in (ua_, ub_ - .08) + (((ua_ + ub_) / 2 - .04,) if ub_ - ua_ > 1.5 else ()):
            S.box(g, MB, Q(u_, .05, .15), t, UP, n, .08, vd - .05, .08, bez=("-z",))
        for v_ in (.05, vd - .4, vd - .08):
            S.box(g, MB, Q(ua_, v_, .15), t, UP, n, ub_ - ua_, .08, .08, bez=("-z",))
    for s_ in (-1, 1):                                                                         # klamki
        c_ = (dz[0] + dz[1]) / 2 + s_ * .12
        S.rura(g, "stal_ocynk", Q(c_, .9, .05), Q(c_, 1.25, .05), .015, seg=6)
    S.box(g, "rama_ciemna", Q(db_[1] - .3, 1.3, -.02), t, UP, n, .18, .3, .04)                   # domofon
    _wnetrze_biura(S, g, Q, t, n, dz[0] + .05, db_[1] - .05, .1, vd + .45, .3, 3.4)                 # hol przychodni za drzwiami
    S.box(g, MB, Q(db_[0] + .15, 1.2, .1), t, UP, n, .4, .55, .02)                               # kartka na drzwiach
    # szyld nad drzwiami, zielona tablica gabinetów, panel apteki (wzór x 257–375, 385–466, 470–585)
    S.box(g, MB, Q(X(257), V(625), 0), t, UP, n, X(375) - X(257), V(575) - V(625), .06, bez=("-z",))
    nakl("przychodnia_drzwi_szyld", X(257) + .02, X(375) - .02, V(625) + .02, V(575) - .02, -.085)
    S.box(g, "rama_zielona", Q(X(385), V(707), 0), t, UP, n, X(466) - X(385), V(575) - V(707), .05, bez=("-z",))
    nakl("przychodnia_gabinety", X(385) + .03, X(466) - .03, V(707) + .03, V(575) - .03, -.075)
    S.box(g, MB, Q(X(470), V(707), 0), t, UP, n, X(585) - X(470), V(575) - V(707), .04, bez=("-z",))
    nakl("apteka_panel", X(470) + .02, X(585) - .02, V(707) + .02, V(575) - .02, -.065)
    S.box(g, "cokol", Q(u0, Y0, 0), t, UP, n, W, .1 - Y0, .03, bez=("-z",))
    # biały pas nad parterem, lampa, baner rejestracji (plik właściciela, proporcja zachowana)
    S.box(g, MB, Q(u0, V(575), 0), t, UP, n, W, V(560) - V(575), .1, bez=("-z",))
    S.box(g, "rama_ciemna", Q(X(407), V(559), 0), t, UP, n, X(422) - X(407), V(549) - V(559), .25)
    bw = X(586) - X(251); bh = bw * 329 / 1830; bc = (V(463) + V(520)) / 2
    S.box(g, "market_rama", Q(X(251) - .04, bc - bh / 2 - .04, -.005), t, UP, n, bw + .08, bh + .08, .045, bez=("-z",))
    nakl("baner_przychodnia", X(251), X(586), bc - bh / 2, bc + bh / 2, -.075)
    # piętro: dwa pasy okien (3 × 2 i 5 × 2 kwatery) — rama aluminiowa z głębią, szyba przezroczysta, za nią gabinety
    for (o0, o1), kol in ((g1, 3), (g2, 5)):
        _okno_alu(S, g, Q, t, n, o0, o1, ov0, ov1, kol, ((ov0 + ov1) / 2,), MB)
    _wnetrze_biura(S, g, Q, t, n, X(252) + .1, X(581) - .1, ov0 - .85, ov1 + .4, .32, db - .35, sciany=((g1[1] + g2[0]) / 2,), pola=(g1, g2))
    S.box(g, MB, Q(X(252), ov0 - .15, 0), t, UP, n, X(581) - X(252), .15, .32, bez=("-z",))
    for h_ in (.12, .55):
        S.rura(g, "balustrada_biala", Q(X(252), ov0 + h_, -.25), Q(X(581), ov0 + h_, -.25), .02, seg=6)
    for u_ in np.linspace(X(254), X(579), 9):
        S.rura(g, "balustrada_biala", Q(u_, ov0, -.25), Q(u_, ov0 + .57, -.25), .018, seg=6)
    # szyld na szczycie (plik właściciela, proporcja zachowana) i balustrada na dachu
    sw = X(586) - X(252); sh = sw * 265 / 1710; sc_ = (V(327) + V(376)) / 2
    S.box(g, "market_rama", Q(X(252) - .04, sc_ - sh / 2 - .04, -.005), t, UP, n, sw + .08, sh + .08, .045, bez=("-z",))
    nakl("szyld_przychodnia", X(252), X(586), sc_ - sh / 2, sc_ + sh / 2, -.075)
    for h_ in (.28, .55):
        S.rura(g, "balustrada_biala", Q(u0 + .1, yk + .06 + h_, .15), Q(u1 - .1, yk + .06 + h_, .15), .018, seg=6)
    for u_ in np.linspace(u0 + .1, u1 - .1, 8):
        S.rura(g, "balustrada_biala", Q(u_, yk + .06, .15), Q(u_, yk + .61, .15), .016, seg=6)
    # biała okrągła wieża (wzór x 145–250, szczyt y 247, dwa gzymsy y 267–287)
    r_ = (X(250) - X(145)) / 2; c_ = P((X(145) + X(250)) / 2, 0, F + .15); yw_ = V(247)
    S.luk(g, MB, c_, n, t, r_, 0, 360, Y0, yw_, seg=32)
    for (va_, vb_) in ((V(287), V(283)), (V(271), V(267))):
        S.luk(g, "obrobka", c_, n, t, r_ + .06, 0, 360, va_, vb_, seg=32)
        _wachlarz(S, g, "obrobka", [c_ + UP * vb_] + [c_ + (n * math.cos(f_) + t * math.sin(f_)) * (r_ + .06) + UP * vb_ for f_ in np.linspace(0, 2 * math.pi, 33)][:-1], t, n)
    _wachlarz(S, g, "papa", [c_ + UP * yw_] + [c_ + (n * math.cos(f_) + t * math.sin(f_)) * r_ + UP * yw_ for f_ in np.linspace(0, 2 * math.pi, 33)][:-1], t, n)
    S.luk(g, "obrobka", c_, n, t, r_ + .03, 0, 360, yw_ - .02, yw_ + .08, seg=32)
    # biała płetwa (x 120–145, y 320–570) i przeszklona klatka (x 17–120; pod płetwą szkło do x 145): siatka białych ram
    gu0, gu1, gu2 = X(17), X(120), X(145); gd1 = 7.5; gv = V(320); pv0 = V(570)
    S.box(g, MB, P(gu1, pv0, gd1), t, UP, n, gu2 - gu1, gv - pv0, gd1 + db)
    for (ua_, ub_, va_, vb_) in ((gu0, gu2, .27, pv0), (gu0, gu1, pv0, gv)):
        S.quad(g, "market_szyba", Q(ua_, va_), Q(ub_, va_), Q(ub_, vb_), Q(ua_, vb_), t=t, kier=n)
    S.quad(g, "market_szyba", P(gu0, .27, F), P(gu0, .27, gd1), P(gu0, gv, gd1), P(gu0, gv, F), kier=-t)              # bok od uliczki
    # w środku prawdziwa klatka schodowa (obrys marketu w tym miejscu wycięty: osiedle.market_do_wiezy)
    S.quad(g, "lastryko", P(gu0, .12, F), P(gu2, .12, F), P(gu2, .12, gd1), P(gu0, .12, gd1), t=t, kier=UP)
    S.quad(g, "biuro_sciana", P(gu2 - .02, 0, F), P(gu2 - .02, 0, gd1), P(gu2 - .02, gv, gd1), P(gu2 - .02, gv, F), kier=-t)
    S.quad(g, "market_bialy", P(gu0, gv - .02, F), P(gu1, gv - .02, F), P(gu1, gv - .02, gd1), P(gu0, gv - .02, gd1), t=t, kier=-UP)
    _klatka_schodowa(S, g, lambda u_, d_, y_: P(u_, y_, d_), gu0 + .12, gu2 - .1, F + .25, gd1 - .25, gv - 1.0)
    S.box(g, "cokol", P(gu0, Y0, gd1), t, UP, n, gu2 - gu0, .27 - Y0, gd1 + db + .02)
    rzedy = np.arange(.27, gv + .01, (gv - .27) / 16)
    for v_ in rzedy:
        S.box(g, MB, Q(gu0, v_ - .035, -.0), t, UP, n, (gu2 if v_ < pv0 else gu1) - gu0, .07, .07, bez=("-z",))
        S.box(g, MB, P(gu0, v_ - .035, gd1), n, UP, -t, gd1 + db, .07, .07)
    for x_ in (17, 27, 65, 107, 120):
        S.box(g, MB, Q(X(x_) - (.08 if x_ == 120 else 0), .27, 0), t, UP, n, .08, gv - .27, .08, bez=("-z",))
    S.box(g, MB, Q(gu2 - .08, .27, 0), t, UP, n, .08, pv0 - .27, .08, bez=("-z",))
    for d_ in np.linspace(F, gd1, 9):
        S.box(g, MB, P(gu0, .27, d_ - .04), -n, UP, -t, .08, gv - .27, .08)
    S.quad(g, "papa", P(gu0, gv, F), P(gu1, gv, F), P(gu1, gv, gd1), P(gu0, gv, gd1), t=t, kier=UP)
    S.box(g, "obrobka", P(gu0 - .04, gv, gd1 + .02), t, UP, n, gu1 - gu0 + .04, .1, gd1 + db + .06)
    S.quad(g, MB, P(gu0, 0.0, gd1), P(gu1, 0.0, gd1), P(gu1, gv, gd1), P(gu0, gv, gd1), t=t, kier=-n)                # tył klatki
    for h_ in (.12, V(300) - gv):                                                                                         # balustrada
        S.rura(g, "balustrada_biala", Q(X(27), gv + h_, .1), Q(X(100), gv + h_, .1), .018, seg=6)
    for x_ in (27, 50, 75, 100):
        S.rura(g, "balustrada_biala", Q(X(x_), gv, .1), Q(X(x_), V(300), .1), .016, seg=6)
    # szara skrzynia na dachu za klatką (wzór x 47–150, y 252–320)
    S.box(g, "market_pylon", P(X(47), gv, 4.5), t, UP, n, X(150) - X(47), V(252) - gv, 3.0)
    S.box(g, "obrobka", P(X(47) - .03, V(252), 4.53), t, UP, n, X(150) - X(47) + .06, .06, 3.06)
    # rzuty brył przed licem i poza obrysem OSM (bez trawy 3D, drzew i linii parkingu pod nimi)
    R_ = lambda u0_, u1_, d0_, d1_: shapely.geometry.Polygon([tuple(P(u_, 0, d_)[[0, 2]]) for (u_, d_) in ((u0_, d0_), (u1_, d0_), (u1_, d1_), (u0_, d1_))])
    S.wyciecia = getattr(S, "wyciecia", []) + [R_(u0, u1, F - .3, 0), R_(gu0 - .1, gu2, F - .1, gd1), R_(X(145), X(250), F - 1.5, 0)]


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
