"""Mimika na geometrii dla postaci Areny (pozy spoczynkowe, świat, metry; postać patrzy w +x, y w górę).

Kształty:
  JawOpen — żuchwa obraca się wokół zawiasu (oś z); siatka twarzy rozcina się tylko wzdłuż linii warg między kącikami
            (siatka Areny ma osobne wierzchołki dla każdego trójkąta, więc rozcięcie nie zmienia topologii),
            + wnętrze pyska (podniebienie, gardło, dno z językiem), zęby górne (stałe) i dolne (z żuchwą).
  Blink   — powieka: płat skóry nad okiem (tekstura postaci), w spoczynku zwinięty pod łukiem brwiowym, przy 1 zakrywa oko.
Dane wyjściowe niezależne od kolejności wierzchołków (parametry przestrzenne) — to samo da się policzyć w Unity.
"""
import numpy as np


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def obrot_z(kat):
    c, s = np.cos(kat), np.sin(kat)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


class Twarz:
    def __init__(self, P, UV, waga_glowy, par):
        """P: pozycje (n*3 wierszy, trójkąty po kolei), UV, waga_glowy: suma wag kości Head per wierzchołek."""
        self.P, self.UV, self.par = P, UV, par
        q = par['usta']
        self.H = np.array(q['zawias'])                      # zawias żuchwy (x, y), oś = z
        self.kat = np.radians(q['kat'])                      # pełne otwarcie
        kr = q.get('krzywizna', 0.0)
        self.ys = lambda zz: q['y_szwu'] + kr * np.asarray(zz) ** 2
        T = P.reshape(-1, 3, 3)
        cen = T.mean(1)
        dolny = np.repeat(cen[:, 1] < self.ys(cen[:, 2]), 3)   # trójkąt pod linią warg → strona żuchwy
        x, y, z = P[:, 0], P[:, 1], P[:, 2]
        d = self.ys(z) - y                                   # >0 pod szwem
        c = smooth(q['kacik_x'][0], q['kacik_x'][1], x) * (1 - smooth(q['szer'] - .006, q['szer'] + .004, np.abs(z)))
        ramp = smooth(-q['pas'], q['pas'], d)
        opad = smooth(q['zuchwa_x'][0], q['zuchwa_x'][1], x) * smooth(q['podbrodek_y'][0], q['podbrodek_y'][1], y) \
            * smooth(.04, .3, waga_glowy)
        w = np.where(dolny, opad * (c + (1 - c) * ramp), opad * (1 - c) * ramp)
        self.w_jaw = w
        R = obrot_z(-self.kat)
        H3 = np.array([self.H[0], self.H[1], 0.])
        pelne = (P - H3) @ R.T + H3
        self.d_jaw = (pelne - P) * w[:, None]
        self.zuchwa = lambda p, ww: ((p - H3) @ R.T + H3 - p) * ww[:, None]
        self._wnetrze(q)
        self._powieki(par['oczy'])
        self.zrenice = self._zrenice(par['oczy'], par['zrenice']) if par.get('zrenice') else []

    # ---------- wnętrze pyska ----------
    def _wnetrze(self, q):
        szew = np.array(q['szew'])                           # punkty (x, z) linii warg od kącika do kącika (przód pyska)
        n = len(szew)
        tyl = np.array(q['gardlo'])                          # (x_tyl, y_podniebienia, y_dna)
        # profil (s): górna warga → podniebienie → gardło → dno → dolna warga; kolumny wzdłuż szwu
        prof = []
        S = 9
        for j in range(n):
            sx, sz = szew[j]
            ys = float(self.ys(sz))
            # wcięcie 2 mm do środka pyska (w stronę osi)
            ins = np.array([q['os_x'] - sx, 0, -sz]); ins /= max(np.linalg.norm(ins), 1e-9)
            p0 = np.array([sx, ys + .0005, sz]) + ins * .002
            bx = tyl[0]; bz = sz * .55
            kol = []
            for i in range(S):                               # podniebienie: z warg do tyłu
                t = i / (S - 1)
                kol.append((p0 * (1 - t) + np.array([bx, tyl[1], bz]) * t, 0.0, 'g'))
            for i in range(1, S - 1):                        # gardło (ściana tylna)
                t = i / (S - 1)
                kol.append((np.array([bx - .004 * np.sin(np.pi * t), tyl[1] * (1 - t) + tyl[2] * t, bz]), t, 't'))
            for i in range(S):                               # dno: od gardła do dolnej wargi
                t = i / (S - 1)
                p1 = np.array([sx, ys - .0005, sz]) + ins * .002
                kol.append((np.array([bx, tyl[2], bz]) * (1 - t) + p1 * t, 1.0, 'd'))
            prof.append(kol)
        # waga żuchwy wnętrza = jak dolna warga w tym miejscu (zero w kącikach), razy udział (gardło stopniowo)
        V, Wj, typ, tri = [], [], [], []
        m = len(prof[0])
        for j in range(n):
            sx, sz = szew[j]
            px = np.array([sx]); pz = np.array([sz])
            c = smooth(q['kacik_x'][0], q['kacik_x'][1], px) * (1 - smooth(q['szer'] - .006, q['szer'] + .004, np.abs(pz)))
            for (pt, u, t) in prof[j]:
                V.append(pt); Wj.append(float(c[0]) * u); typ.append(t)
        V = np.array(V); Wj = np.array(Wj)
        V = self._jama_w_srodku(V)
        for j in range(n - 1):
            for i in range(m - 1):
                a, b = j * m + i, j * m + i + 1
                c_, d_ = (j + 1) * m + i, (j + 1) * m + i + 1
                tri += [(a, c_, b), (b, c_, d_)]
        tri = np.array(tri)
        # kolor: przód dna różowawy (język), reszta ciemna czerwień → czerń w głębi
        glebia = smooth(0, 1, (V[:, 0].max() - V[:, 0]) / max(V[:, 0].max() - tyl[0], 1e-6))
        kol = np.array(q['kolor_jamy'], float)[None, :] * (1 - .75 * glebia[:, None])
        jez = np.array([t == 'd' for t in typ]) & (glebia < .7)
        kol[jez] = np.array(q['kolor_jezyka'], float) * (1 - .6 * glebia[jez, None])
        self.jama = dict(V=V, tri=tri, kol=kol, d=self.zuchwa(V, Wj))
        # zęby: rząd tępych zębów za wargami (górne stałe, dolne z żuchwą)
        zeby = []
        for gora in (True, False):
            ile = q['zeby'][0 if gora else 1]
            if not ile:
                continue
            # rozmieszczenie wzdłuż środkowej części szwu
            k0, k1 = int(n * .28), int(n * .72)
            pts = szew[k0:k1 + 1]
            dl = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
            for k in range(ile):
                s = (k + .5) / ile * dl[-1]
                xz = np.array([np.interp(s, dl, pts[:, 0]), np.interp(s, dl, pts[:, 1])])
                ys = float(self.ys(xz[1]))
                ins = np.array([q['os_x'] - xz[0], 0, -xz[1]]); ins /= np.linalg.norm(ins)
                bok = np.cross(ins, [0, 1, 0]); bok /= np.linalg.norm(bok)
                szer = dl[-1] / ile * .34; gl = .004; wys = q['zab_wys'] * (1 if gora else 1.15)
                base = np.array([xz[0], ys, xz[1]]) + ins * (.0045 if gora else .004)
                y0, y1 = (ys + .0006 + .002, ys + .0006 - wys + .002) if gora else (ys - .0006 - .002, ys - .0006 + wys - .002)
                base = self._w_srodku(base, -ins, (min(y0, y1), max(y0, y1)), gl, .003)
                # prostopadłościan (8 wierzchołków)
                box = []
                for a in (-1, 1):
                    for b in (0, 1):
                        for yy, zw in ((y0, 1.0), (y1, .72)):
                            box.append(base + bok * szer * a * zw + ins * gl * b * zw + np.array([0, yy - ys, 0]))
                zeby.append((np.array(box), gora))
        V, tri, Wj = [], [], []
        F = [(0, 1, 3), (0, 3, 2), (4, 6, 7), (4, 7, 5), (0, 4, 5), (0, 5, 1), (2, 3, 7), (2, 7, 6), (0, 2, 6), (0, 6, 4), (1, 5, 7), (1, 7, 3)]
        for box, gora in zeby:
            o = len(V)
            V += list(box)
            sx = box[:, 0].mean(); sz = box[:, 2].mean()
            c = smooth(q['kacik_x'][0], q['kacik_x'][1], np.array([sx])) * (1 - smooth(q['szer'] - .006, q['szer'] + .004, np.abs(np.array([sz]))))
            Wj += [0.0 if gora else float(c[0])] * 8
            tri += [(o + a, o + b, o + c_) for a, b, c_ in F]
        V = np.array(V, float).reshape(-1, 3); Wj = np.array(Wj, float)
        tri = np.array(tri, int).reshape(-1, 3)
        self.zeby = dict(V=V, tri=tri, kol=np.array(q['kolor_zebow'], float), d=self.zuchwa(V, Wj) if len(V) else V.copy())
        self.dziasla = []
        if q.get('bryly'):
            self._zeby_bryly(q)

    def _zeby_bryly(self, q):
        """Zęby jako zaokrąglone bryły stykające się bokami (bez przerw jak w płocie), z dziąsłem wzdłuż nasad
        (właściciel 2.12, 14:23: „zęby u Braxa mają przerwy, dziwne”). Kolor per wierzchołek: nasada ciemniejsza, krawędź jasna."""
        from twarz_rig2 import siatka_pasa
        b = q['bryly']
        szew = np.array(q['szew']); n = len(szew)
        k0, k1 = int(n * b.get('od', .28)), int(n * b.get('do', .72))
        pts = szew[k0:k1 + 1]
        dl = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]
        Vs, Ts, Ks, Ws = [], [], [], []
        dz = []
        for gora in (True, False):
            ile = q['zeby'][0 if gora else 1]
            if not ile:
                continue
            krok = dl[-1] / ile
            wys = b['wys_gora' if gora else 'wys_dol']
            for k in range(ile):
                sp = (k + .5) * krok
                xz = np.array([np.interp(sp, dl, pts[:, 0]), np.interp(sp, dl, pts[:, 1])])
                ys = float(self.ys(xz[1]))
                ins = np.array([q['os_x'] - xz[0], 0, -xz[1]]); ins /= np.linalg.norm(ins)
                st = np.array([np.interp(sp + 1e-3, dl, pts[:, 0]) - np.interp(sp - 1e-3, dl, pts[:, 0]), 0,
                               np.interp(sp + 1e-3, dl, pts[:, 1]) - np.interp(sp - 1e-3, dl, pts[:, 1])])
                st /= np.linalg.norm(st)
                ins = ins - st * (ins @ st); ins /= np.linalg.norm(ins)
                srodkowy = 1 + b.get('srodkowe', .08) * np.exp(-((k + .5 - ile / 2) / 1.1) ** 2)
                szer = krok * b.get('szer', .98) * srodkowy
                gleb = b.get('gleb', .0034)
                dol = np.array([0, -1., 0]) if gora else np.array([0, 1., 0])
                nasada = ys + (b['nasada_gora'] if gora else -b['nasada_dol'])
                baza = np.array([xz[0], nasada, xz[1]]) + ins * b['cofniecie_gora' if gora else 'cofniecie_dol']
                baza = self._w_srodku(baza, -ins, (min(nasada, nasada + dol[1] * wys), max(nasada, nasada + dol[1] * wys)),
                                      gleb, .003)
                nu, nv = 14, 9
                V, K = [], []
                for j in range(nv):
                    t = j / (nv - 1)
                    r1 = .5 * (1 - .12 * t ** 4)                 # szerokość prawie stała, zaokrąglone rogi przy krawędzi
                    r2 = .5 * (1 - .7 * t ** 1.6)                # grubość maleje ku krawędzi tnącej
                    c0 = baza + dol * wys * t - ins * .0006 * t   # lekkie pochylenie krawędzi na zewnątrz
                    for i in range(nu):
                        a = 2 * np.pi * i / nu
                        ca, sa = np.cos(a), np.sin(a)
                        # przekrój: zaokrąglony prostokąt (superelipsa) — boki stykają się z sąsiadami
                        sx = np.sign(ca) * abs(ca) ** .45; sy = np.sign(sa) * abs(sa) ** .8
                        V.append(c0 + st * sx * szer * r1 + ins * sy * gleb * r2)
                        K.append(np.array(b['kolor_nasady'], float) * (1 - smooth(.05, .55, t)) +
                                 np.array(q['kolor_zebow'], float) * smooth(.05, .55, t))
                V.append(baza + dol * wys * 1.01 - ins * .0006); K.append(np.array(q['kolor_zebow'], float))
                V = np.array(V); K = np.array(K)
                tri = list(siatka_pasa(V[:-1], nu, nv, zamknij=True))
                o = nu * (nv - 1)
                tri += [(o + i, len(V) - 1, o + (i + 1) % nu) for i in range(nu)]
                cc = smooth(q['kacik_x'][0], q['kacik_x'][1], np.array([xz[0]])) * (1 - smooth(q['szer'] - .006, q['szer'] + .004, np.abs(np.array([xz[1]]))))
                off = sum(len(x) for x in Vs)
                Vs.append(V); Ts.append(np.array(tri) + off); Ks.append(K); Ws.append(np.full(len(V), 0.0 if gora else float(cc[0])))
                dz.append((gora, baza, st, ins, szer, float(cc[0])))
        V = np.concatenate(Vs); W = np.concatenate(Ws)
        self.zeby = dict(V=V, tri=np.concatenate(Ts), kol=np.concatenate(Ks), d=self.zuchwa(V, W), gladkie=True)
        # dziąsło: półwałek wzdłuż nasad każdego rzędu (zakrywa nasady, bez szpar między zębem a wargą)
        for gora in (True, False):
            rz = [d for d in dz if d[0] == gora]
            if not rz:
                continue
            nu = 9
            Vd, Kd, Wd = [], [], []
            pkt = []
            for (_, baza, st, ins, szer, cc) in rz:
                for f in (-.5, 0, .5):
                    pkt.append((baza + st * szer * f, st, ins, cc))
            for (pp, st, ins, cc) in pkt:
                up = np.array([0, 1., 0]) if gora else np.array([0, -1., 0])
                for i in range(nu):
                    a = np.pi * i / (nu - 1)
                    Vd.append(pp + ins * np.cos(a) * q['bryly']['dziaslo_r'] * 1.3 + up * (np.sin(a) * q['bryly']['dziaslo_r'] - .0004)
                              - ins * .0008)
                    Kd.append(np.array(q['bryly']['kolor_dziasla'], float) * (.8 + .2 * np.sin(a)))
                    Wd.append(0.0 if gora else cc)
            Vd = np.array(Vd)
            self.dziasla.append(dict(V=Vd, tri=siatka_pasa(Vd, nu, len(pkt)), kol=np.array(Kd), d=self.zuchwa(Vd, np.array(Wd))))

    def _w_srodku(self, base, na_zewnatrz, zakres_y, glebokosc, zapas):
        """Przesuwa punkt bazowy zęba do środka tak, by na całej jego wysokości przód był `zapas` za skórą."""
        Tt = self.P.reshape(-1, 3, 3); U = self.UV.reshape(-1, 3, 2)
        d = na_zewnatrz / np.linalg.norm(na_zewnatrz)
        os_ = np.array([self.par['usta']['os_x'], 0, 0])
        przes = 0.0
        for y in np.linspace(zakres_y[0], zakres_y[1], 5):
            o = np.array([base[0], y, base[2]]) - d * .03     # punkt 3 cm w głąb pyska
            h, _ = rzut(Tt, U, o, d)
            if h is None:
                continue
            skora = (h - o) @ d                                 # odległość skóry od o
            przod = .03                                         # przód zęba (base) od o
            if przod > skora - zapas:
                przes = max(przes, przod - (skora - zapas))
        return base - d * przes

    def _jama_w_srodku(self, V, zapas=.0015):
        """Każdy wierzchołek wnętrza pyska wewnątrz skóry: promień od środka pyska, cofnięcie gdy wychodzi poza siatkę."""
        Tt = self.P.reshape(-1, 3, 3); U = self.UV.reshape(-1, 3, 2)
        q = self.par['usta']
        sel = np.abs(Tt[:, :, 1].mean(1) - q['y_szwu']) < .05
        Tt, U = Tt[sel], U[sel]
        sr = np.array([(q['os_x'] + q['gardlo'][0]) / 2 + .01, (q['gardlo'][1] + q['gardlo'][2]) / 2, 0.])
        W = V.copy()
        for i, v in enumerate(V):
            d = v - sr; L = np.linalg.norm(d)
            if L < 1e-6:
                continue
            d /= L
            h, _ = rzut(Tt, U, sr, d)
            if h is not None:
                skora = (h - sr) @ d
                if L > skora - zapas:
                    W[i] = sr + d * max(skora - zapas, 0)
        return W

    # ---------- powieki ----------
    def _powieki(self, oczy):
        T = self.P.reshape(-1, 3, 3); UVt = self.UV.reshape(-1, 3, 2)
        self.powieki = []
        for o in oczy:
            C = np.array(o['srodek']); n = np.array(o['normalna'], float); n /= np.linalg.norm(n)
            e1 = np.array(o['wzdluz'], float); e1 -= n * (e1 @ n); e1 /= np.linalg.norm(e1)
            e2 = np.cross(n, e1)
            if e2[1] < 0:
                e2 = -e2
            A, B = o['pol_dl'], o['pol_wys']
            NA, NB = 13, 9
            V0, V1, AB = [], [], []
            for j in range(NB):                       # j=0 górna krawędź → j=NB-1 dolna
                b = 1 - 2 * j / (NB - 1)
                for i in range(NA):
                    a = -1 + 2 * i / (NA - 1)
                    gor = np.sqrt(max(1 - a * a, 0)) * .999
                    bb = b * gor
                    pkt = C + e1 * (a * A) + e2 * (bb * B)
                    hit, _ = rzut(T, UVt, pkt + n * .05, -n, .05)
                    V1.append((hit if hit is not None else pkt) + n * o['odstep'])
                    top = C + e1 * (a * A) + e2 * (gor * B)
                    ht, _ = rzut(T, UVt, top + n * .05, -n, .05)
                    V0.append((ht if ht is not None else top) + n * o['odstep'])   # zwinięta: zerowa powierzchnia na łuku
                    AB.append((a, bb))
            # tekstura: odwzorowanie afiniczne (a, b) → UV z kawałka skóry pod okiem (jedna wyspa UV — bez szwów)
            zr = C - e2 * (B * (1 + o.get('nad_k', 1.2)))
            _, u0 = rzut(T, UVt, zr + n * .05, -n, .05)
            _, ua = rzut(T, UVt, zr + e1 * A * .5 + n * .05, -n, .05)
            _, ub = rzut(T, UVt, zr + e2 * B * .5 + n * .05, -n, .05)
            if u0 is None or ua is None or ub is None:
                u0, ua, ub = np.zeros(2), np.array([1e-3, 0]), np.array([0, 1e-3])
            ka, kb = (ua - u0) / .5, (ub - u0) / .5
            r = o.get('rozciag', 1.0)
            UVs = [u0 + ka * a * r + kb * b * r for a, b in AB]
            V0 = np.array(V0); V1 = np.array(V1)
            tri = []
            for j in range(NB - 1):
                for i in range(NA - 1):
                    a_ = j * NA + i; b_ = a_ + 1; c_ = a_ + NA; d_ = c_ + 1
                    tri += [(a_, c_, b_), (b_, c_, d_)]
            # cień rzęs: ostatnie rzędy ciemniejsze (mnożnik koloru)
            ciemn = np.ones(len(V0))
            for i in range(NA):
                ciemn[(NB - 1) * NA + i] = .35
                ciemn[(NB - 2) * NA + i] = .7
            # średni kolor skóry w pierścieniu 1–2 wysokości oka wokół (tekstura postaci, bez zielonego)
            kol = []
            for kk in range(24):
                fi = 2 * np.pi * kk / 24
                for rr in (1.35, 1.7):
                    pp = C + e1 * np.cos(fi) * A * rr + e2 * np.sin(fi) * B * rr * 1.3
                    _, uu = rzut(T, UVt, pp + n * .05, -n, .05)
                    if uu is not None:
                        kol.append(uu)
            self.powieki.append(dict(V=V0, d=V1 - V0, UV=np.array(UVs), tri=np.array(tri), ciemn=ciemn, uv_skory=np.array(kol)))

    # ---------- źrenice (właściciel 2.12, 14:10: „Braxowi czarne źrenice”) ----------
    def _zrenice(self, oczy, z):
        """Czarna źrenica na środku świecącej tęczówki (środek ciężkości jasnych tekseli oka), dopasowana do powierzchni,
        pod powieką (odstęp mniejszy niż powieki), z małym odblaskiem. Promień = udział połowy wysokości tęczówki."""
        T = self.P.reshape(-1, 3, 3); U = self.UV.reshape(-1, 3, 2)
        wyn = []
        for o in oczy:
            C = np.array(o['srodek'], float); n = np.array(o['normalna'], float); n /= np.linalg.norm(n)
            e1 = np.array(o['wzdluz'], float); e1 -= n * (e1 @ n); e1 /= np.linalg.norm(e1)
            e2 = np.cross(n, e1)
            if e2[1] < 0:
                e2 = -e2
            Cs = np.array(o.get('srodek_zrenicy', C), float)
            Cs = Cs - n * ((Cs - C) @ n)                  # w płaszczyźnie oka (rzut na skórę niżej)
            r = z['r']
            NR, NS = 3, 20
            for typ, rr, odst, srodek, kol in (('zrenica', r, z['odstep'], Cs, z['kolor']),
                                                ('blysk', r * z['blysk_r'], z['odstep'] + .00015,
                                                 Cs + (e2 * .38 - e1 * .32) * r, z['kolor_blysku'])):
                V = [srodek]
                for j in range(1, NR + 1):
                    for i in range(NS):
                        a = 2 * np.pi * i / NS
                        V.append(srodek + (e1 * np.cos(a) * z.get('owal', 1.0) + e2 * np.sin(a)) * rr * j / NR)
                W = []
                for v in V:
                    h, _ = rzut(T, U, v + n * .03, -n, .03)
                    W.append((h if h is not None else v) + n * odst)
                tri = [(0, 1 + i, 1 + (i + 1) % NS) for i in range(NS)]
                for j in range(NR - 1):
                    for i in range(NS):
                        a_ = 1 + j * NS + i; b_ = 1 + j * NS + (i + 1) % NS
                        c_ = a_ + NS; d_ = b_ + NS
                        tri += [(a_, c_, b_), (b_, c_, d_)]
                wyn.append(dict(V=np.array(W), tri=np.array(tri), kol=np.array(kol, float), typ=typ))
        return wyn

    # ---------- stan ----------
    def stan(self, jaw, blink):
        """Warstwy do renderu: (P trójkąty, UV, tekstura|kolor, mnożnik) dla danego stanu."""
        P = self.P + self.d_jaw * jaw
        out = {'twarz': P}
        J = self.jama; Z = self.zeby
        out['jama'] = (J['V'] + J['d'] * jaw)[J['tri']].reshape(-1, 3)
        out['jama_kol'] = J['kol'][J['tri']].reshape(-1, 3)
        out['zeby'] = (Z['V'] + Z['d'] * jaw)[Z['tri']].reshape(-1, 3)
        out['dziasla'] = [((D['V'] + D['d'] * jaw)[D['tri']].reshape(-1, 3), D['kol'][D['tri']].reshape(-1, 3)) for D in self.dziasla]
        out['zrenice'] = [(Z['V'][Z['tri']].reshape(-1, 3), Z['kol']) for Z in self.zrenice]
        out['powieki'] = []
        for pw in self.powieki:
            V = pw['V'] + pw['d'] * blink
            out['powieki'].append((V[pw['tri']].reshape(-1, 3), pw['UV'][pw['tri']].reshape(-1, 2), pw['ciemn'][pw['tri']].reshape(-1)))
        return out


def rzut(T, UVt, o, d, t0=None):
    """Traf promienia (o, d) w siatkę: pierwszy albo (t0) najbliższy odległości t0 — (punkt, uv) albo (None, None)."""
    a, b, c = T[:, 0], T[:, 1], T[:, 2]
    e1, e2 = b - a, c - a
    pv = np.cross(d, e2); det = (e1 * pv).sum(1)
    ok = np.abs(det) > 1e-14; inv = 1 / np.where(ok, det, 1)
    tv = o - a; u = (tv * pv).sum(1) * inv
    qv = np.cross(tv, e1); v = (d * qv).sum(1) * inv; t = (e2 * qv).sum(1) * inv
    m = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > -0.03)
    if not m.any():
        return None, None
    k = np.where(m, np.abs(t - t0) if t0 is not None else np.where(t > 0, t, np.inf), np.inf).argmin()
    uv = (1 - u[k] - v[k]) * UVt[k, 0] + u[k] * UVt[k, 1] + v[k] * UVt[k, 2]
    return o + d * t[k], uv
