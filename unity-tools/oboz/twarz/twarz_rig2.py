"""OBÓZ — mimika v2 (postacie Areny po kolei, każda do akceptacji właściciela; Brax i Nyxa zostają na v1).

Różnice względem v1 (twarz_rig.py), z których brały się błędy widoczne na podglądach z 2.12:
  * rozcięcie ust DOKŁADNIE po linii warg z tekstury: trójkąty przecinające linię są dzielone na niej (krawędź warg jest
    gładką krzywą, nie schodkami po krawędziach siatki);
  * wargi mają grubość: pas skóry zawinięty do środka pyska, w kolorze ciemnej linii warg z tekstury;
  * zęby to bryły: siekacze (zaokrąglone dłuta) i kły (zakrzywione stożki) na łuku zębowym, z dziąsłem; gładkie normalne,
    kolor od nasady do czubka (bez płaskich pasków);
  * wnętrze pyska: podniebienie z prążkami, gardło w cieniu, język jako bryła na dnie;
  * powieka z tekstury skóry nad okiem (ta sama sierść), z ciemną krawędzią rzęs z obwódki oka — bez płaskiej łaty.
Układ: świat w pozie spoczynkowej, metry, postać patrzy w +x, y w górę.
"""
import numpy as np


def smooth(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def obrot_z(kat):
    c, s = np.cos(kat), np.sin(kat)
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def norm(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def rzut(T, U, o, d, najdalej=False):
    """Promień (o, d) w trójkąty T (n,3,3) z UV U (n,3,2): (punkt, uv, indeks) pierwszego (albo najdalszego) trafienia."""
    a, b, c = T[:, 0], T[:, 1], T[:, 2]
    e1, e2 = b - a, c - a
    pv = np.cross(d, e2); det = (e1 * pv).sum(1)
    ok = np.abs(det) > 1e-14; inv = 1 / np.where(ok, det, 1)
    tv = o - a; u = (tv * pv).sum(1) * inv
    qv = np.cross(tv, e1); v = (d * qv).sum(1) * inv; t = (e2 * qv).sum(1) * inv
    m = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0)
    if not m.any():
        return None, None, None
    k = np.where(m, t, -np.inf).argmax() if najdalej else np.where(m, t, np.inf).argmin()
    uv = (1 - u[k] - v[k]) * U[k, 0] + u[k] * U[k, 1] + v[k] * U[k, 2]
    return o + d * t[k], uv, k


def siatka_pasa(V, nu, nv, zamknij=False):
    """Trójkąty siatki nu×nv (wiersz po wierszu)."""
    tri = []
    for j in range(nv - 1):
        for i in range(nu - 1 + (1 if zamknij else 0)):
            i2 = (i + 1) % nu
            a, b, c, d = j * nu + i, j * nu + i2, (j + 1) * nu + i, (j + 1) * nu + i2
            tri += [(a, c, b), (b, c, d)]
    return np.array(tri, int)


class Twarz2:
    def __init__(self, P, UV, N, waga_glowy, par):
        self.par = par
        q = par['usta']
        self.q = q
        self.ys = lambda zz: q['y0'] + q['k'] * np.asarray(zz, float) ** 2
        self.H3 = np.array([q['zawias'][0], q['zawias'][1], 0.])
        self.R = obrot_z(-np.radians(q['kat']))
        T = P.reshape(-1, 3, 3)
        self.T0, self.U0 = T, UV.reshape(-1, 3, 2)
        przod = (T[:, :, 0].mean(1) > q['x_przod'])
        self.Tp, self.Up = T[przod], self.U0[przod]
        self._linia()
        self._podziel(P, UV, N, waga_glowy)
        self._wargi()
        self._wnetrze()
        self._zeby()
        self.zrenice = []
        self.powieki_v1 = bool(par.get('powieki_v1'))
        if self.powieki_v1:                                   # powieki i źrenice jak w v1 (Brax: zaakceptowane mruganie)
            import twarz_rig as R1
            d = R1.Twarz.__new__(R1.Twarz); d.P, d.UV, d.par = P, UV, par
            R1.Twarz._powieki(d, par['oczy'])
            self.powieki = d.powieki
            if par.get('zrenice'):
                self.zrenice = R1.Twarz._zrenice(d, par['oczy'], par['zrenice'])
        else:
            self._powieki(par['oczy'])

    # ---------- ruch żuchwy ----------
    def obrot(self, p, w):
        p = np.asarray(p, float)
        return ((p - self.H3) @ self.R.T + self.H3 - p) * np.asarray(w, float)[..., None]

    def waga_dolna(self, p):
        """Waga żuchwy punktu po dolnej stronie linii (jak skóra dolna w tym miejscu)."""
        q = self.q
        x, y, z = p
        c = float(self.kacik(z)) * float(smooth(q['x_przod'] - .01, q['x_przod'] + .005, x))
        ramp = float(smooth(-q['pas'], q['pas'], float(self.ys(z)) - y))
        opad = float(smooth(q['zuchwa_x'][0], q['zuchwa_x'][1], x) * smooth(q['podbrodek_y'][0], q['podbrodek_y'][1], y))
        return opad * (c + (1 - c) * ramp)

    def kacik(self, z):
        """1 w środku ust, 0 za kącikiem (tam skóra się rozciąga, nie rozdziera)."""
        zc = self.q['kacik_z']
        return 1 - smooth(zc - self.q['kacik_pas'], zc, np.abs(z))

    # ---------- linia warg na powierzchni ----------
    def _linia(self):
        q = self.q
        zc = q['kacik_z']
        zs = np.linspace(-zc, zc, q.get('linia_n', 33))
        L, LU = [], []
        for z in zs:
            y = float(self.ys(z))
            h, uv, _ = rzut(self.Tp, self.Up, np.array([1.0, y, z]), np.array([-1., 0, 0]))
            if h is None:
                continue
            L.append(h); LU.append(uv)
        self.linia = np.array(L); self.linia_uv = np.array(LU)
        # kierunek „do środka pyska” (poziomo, ku osi ust)
        self.ins = norm(np.c_[q['os_x'] - self.linia[:, 0], np.zeros(len(self.linia)), -self.linia[:, 2]])

    # ---------- podział trójkątów na linii warg ----------
    def _podziel(self, P, UV, N, wg):
        q = self.q
        T = P.reshape(-1, 3, 3); U = UV.reshape(-1, 3, 2); Nn = N.reshape(-1, 3, 3); G = wg.reshape(-1, 3)
        f = T[:, :, 1] - self.ys(T[:, :, 2])
        cen = T.mean(1)
        # dzielimy z zapasem poza kącikami (tam waga obu stron jest równa) — bez T-połączeń na granicy rozcięcia
        rejon = (cen[:, 0] > q['x_przod'] - .03) & (np.abs(cen[:, 2]) < q['kacik_z'] + .025) & (np.abs(cen[:, 1] - q['y0']) < .03)
        tnij = rejon & (f.min(1) < 0) & (f.max(1) > 0)
        self.usuniete = np.nonzero(tnij)[0]                # indeksy trójkątów bazy zastąpionych podzielonymi
        nowe = []                                          # (3 pkt, 3 uv, 3 n, 3 wg)

        def przec(a, b, fa, fb):
            lo, hi = 0.0, 1.0
            for _ in range(30):                            # f nie jest liniowe (krzywizna linii) — bisekcja
                m = (lo + hi) / 2
                p = a + (b - a) * m
                fm = p[1] - float(self.ys(p[2]))
                if (fm < 0) == (fa < 0):
                    lo = m
                else:
                    hi = m
            return (lo + hi) / 2

        for t in self.usuniete:
            p, uv, n, g, ff = T[t], U[t], Nn[t], G[t], f[t]
            s = ff < 0
            # wierzchołek samotny po swojej stronie
            k = [i for i in range(3) if s[i] != s[(i + 1) % 3] and s[i] != s[(i + 2) % 3]][0]
            i1, i2 = (k + 1) % 3, (k + 2) % 3
            ta = przec(p[k], p[i1], ff[k], ff[i1]); tb = przec(p[k], p[i2], ff[k], ff[i2])

            def lerp(A, i, j, tt):
                return A[i] + (A[j] - A[i]) * tt
            X1 = [lerp(p, k, i1, ta), lerp(uv, k, i1, ta), norm(lerp(n, k, i1, ta)), lerp(g, k, i1, ta)]
            X2 = [lerp(p, k, i2, tb), lerp(uv, k, i2, tb), norm(lerp(n, k, i2, tb)), lerp(g, k, i2, tb)]
            V = lambda i: [p[i], uv[i], n[i], g[i]]   # noqa: E731
            for tri in ((V(k), X1, X2), (X1, V(i1), V(i2)), (X1, V(i2), X2)):
                nowe.append([np.array([v[c] for v in tri]) for c in range(4)])
        zost = np.ones(len(T), bool); zost[self.usuniete] = False
        Pn = np.concatenate([T[zost].reshape(-1, 3)] + [x[0] for x in nowe]) if nowe else P
        Un = np.concatenate([U[zost].reshape(-1, 2)] + [x[1] for x in nowe]) if nowe else UV
        Nn2 = np.concatenate([Nn[zost].reshape(-1, 3)] + [x[2] for x in nowe]) if nowe else N
        Gn = np.concatenate([G[zost].reshape(-1)] + [x[3] for x in nowe]) if nowe else wg
        self.zostale = zost
        self.ile_nowych = len(nowe)
        self.P, self.UV, self.N, self.wg = Pn, Un, Nn2, Gn
        # wagi żuchwy (po podziale każdy trójkąt leży cały po jednej stronie linii)
        Tn = Pn.reshape(-1, 3, 3)
        cen = Tn.mean(1)
        dolny = np.repeat(cen[:, 1] < self.ys(cen[:, 2]), 3)
        x, y, z = Pn[:, 0], Pn[:, 1], Pn[:, 2]
        d = self.ys(z) - y
        c = self.kacik(z) * smooth(q['x_przod'] - .01, q['x_przod'] + .005, x)
        ramp = smooth(-q['pas'], q['pas'], d)
        opad = smooth(q['zuchwa_x'][0], q['zuchwa_x'][1], x) * smooth(q['podbrodek_y'][0], q['podbrodek_y'][1], y) \
            * smooth(.04, .3, Gn)
        # strona liczona dla WIERZCHOŁKA (wspólne wierzchołki sąsiednich trójkątów mają tę samą wagę — skóra rozchodzi się
        # tylko na linii podziału); punkty leżące na linii biorą stronę od swojego trójkąta
        na_linii = np.abs(d) < 1e-7
        dolny = np.where(na_linii, dolny, d > 0)
        w = np.where(dolny, opad * (c + (1 - c) * ramp), opad * (1 - c) * ramp)
        self.w_jaw = w
        self.d_jaw = self.obrot(Pn, w)

    # ---------- grubość warg ----------
    def _wargi(self):
        q = self.q
        L, ins = self.linia, self.ins
        c = self.kacik(L[:, 2])
        uv = self.linia_uv
        gl = q.get('warga_gl', .004)
        warstwy = []
        for gora in (True, False):
            dy = .0012 if gora else -.0012
            cg = c[:, None]
            rzedy = [L + np.array([0, dy * .2, 0]) * cg,
                     L + (ins * gl * .45 + np.array([0, dy, 0])) * cg,
                     L + (ins * gl + np.array([0, dy * 1.6, 0])) * cg]
            V = np.concatenate(rzedy)
            # spoczynek: wargi zamknięte — pas złożony na linii (zerowe pole, niewidoczny)
            V0 = np.concatenate([L, L + ins * .0002, L + ins * .0004])
            # waga: dolna warga z żuchwą (jak skóra dolna przy linii), górna nieruchoma
            opad = smooth(q['zuchwa_x'][0], q['zuchwa_x'][1], V[:, 0]) * smooth(q['podbrodek_y'][0], q['podbrodek_y'][1], V[:, 1])
            cc = np.tile(c, 3)
            w = opad * (cc + (1 - cc) * .5) if not gora else opad * (1 - cc) * .5
            U = np.tile(uv, (3, 1))
            n = len(L)
            tri = siatka_pasa(V, n, 3)
            warstwy.append(dict(V0=V0, V1=V, w=w, UV=U, tri=tri, gora=gora))
        self.wargi = warstwy

    # ---------- wnętrze pyska ----------
    def _wnetrze(self):
        q = self.q
        L, ins = self.linia, self.ins
        c = self.kacik(L[:, 2])
        g = q['gardlo']                                    # (x_tyl, y_podniebienia, y_dna)
        gl = q.get('warga_gl', .004)
        n = len(L)
        S = q.get('jama_s', 7)
        kol, V, Wj, kolory = [], [], [], []
        zg = q.get('zeby', {})
        ng = zg.get('gora', {}).get('dziaslo_dy', .005) + .002 if zg else .005
        nd = -zg.get('dol', {}).get('dziaslo_dy', -.005) + .002 if zg else .005
        gz = max(zg.get('gora', {}).get('glebokosc', .005), zg.get('dol', {}).get('glebokosc', .006)) + .004 if zg else .009
        for j in range(n):
            p, d = L[j], ins[j]
            cj = float(c[j])
            gp = L[j] + (d * gl + np.array([0, .0019, 0])) * cj       # za górną wargą
            dp = L[j] + (d * gl + np.array([0, -.0019, 0])) * cj      # za dolną wargą
            gp2 = L[j] + (d * gz + np.array([0, ng, 0])) * cj         # nad dziąsłem górnym
            dp2 = L[j] + (d * gz + np.array([0, -nd, 0])) * cj        # pod dziąsłem dolnym
            bz = p[2] * .62
            tyl_g = L[j] + (np.array([g[0], g[1], bz]) - L[j]) * cj
            tyl_d = L[j] + (np.array([g[0], g[2], bz]) - L[j]) * cj
            prof = []
            for i in range(S):                                 # podniebienie: warga → nad dziąsło → tył
                t = i / (S - 1)
                pt = (gp * (1 - t / .3) + gp2 * (t / .3)) if t < .3 else (gp2 * (1 - (t - .3) / .7) + tyl_g * ((t - .3) / .7))
                prof.append((pt, 0.0, 'p', t))
            for i in range(1, S - 1):                          # gardło
                t = i / (S - 1)
                pt = tyl_g * (1 - t) + tyl_d * t - d * .006 * np.sin(np.pi * t) * cj
                prof.append((pt, t, 'g', 1.0))
            for i in range(S):                                 # dno: tył → pod dziąsło → warga
                t = i / (S - 1)
                pt = (tyl_d * (1 - t / .7) + dp2 * (t / .7)) if t < .7 else (dp2 * (1 - (t - .7) / .3) + dp * ((t - .7) / .3))
                prof.append((pt, 1.0, 'd', 1 - t))
            for pt, u, typ, glb in prof:
                V.append(pt); Wj.append(cj * u)
                if typ == 'p':
                    prazek = .85 + .15 * np.cos(glb * np.pi * 9) if glb < .6 else 1.0
                    base = np.array(q['kolor_podniebienia'], float) * prazek
                elif typ == 'g':
                    base = np.array(q['kolor_jamy'], float)
                else:
                    base = np.array(q['kolor_jamy'], float) * 1.1
                kolory.append(base * (1 - .8 * smooth(.25, 1, glb if typ != 'g' else 1.0)))
        m = len(V) // n
        V = np.array(V); Wj = np.array(Wj); kolory = np.array(kolory)
        V = self._w_srodku(V)
        self.jama = dict(V=V, tri=siatka_pasa(V, m, n), kol=kolory, d=self.obrot(V, Wj))
        # język: spłaszczona bryła na dnie, z żuchwą
        jz = q.get('jezyk', dict(dl=.034, szer=.024, wys=.007))
        osx = q['os_x']
        nu, nv = 10, 7
        Vt, Kt = [], []
        x_przod = float(L[:, 0].max()) - gl - .007
        for j in range(nv):
            s = j / (nv - 1)                                  # 0 czubek → 1 nasada
            xx = x_przod - s * jz['dl']
            yb = q['y0'] - .0045 - s * (q['y0'] - g[2]) * .6
            sz = jz['szer'] * (.55 + .45 * np.sin(min(s * 1.6, 1) * np.pi / 2))
            for i in range(nu):
                a = np.pi * i / (nu - 1)                      # przekrój: łuk od lewej krawędzi do prawej
                zz = -np.cos(a) * sz / 2
                yy = yb + np.sin(a) * jz['wys'] * (.5 + .5 * np.sin(min(s * 2, 1) * np.pi / 2))
                Vt.append((xx, yy, zz))
                rowk = 1 - .18 * np.exp(-(zz / (sz * .12 + 1e-6)) ** 2)   # bruzda środkowa
                Kt.append(np.array(q['kolor_jezyka'], float) * rowk * (1 - .55 * smooth(.3, 1, s)))
        Vt = np.array(Vt)
        Vt = self._w_srodku(Vt, zapas=.003)
        cz = self.kacik(Vt[:, 2])
        self.jezyk = dict(V=Vt, tri=siatka_pasa(Vt, nu, nv), kol=np.array(Kt), d=self.obrot(Vt, cz))
        _ = osx

    def _w_srodku(self, V, zapas=.0015):
        """Każdy wierzchołek wewnątrz skóry: promień ze środka pyska, cofnięcie, gdy wychodzi poza siatkę."""
        q = self.q
        T = self.T0
        sel = (np.abs(T[:, :, 1].mean(1) - q['y0']) < .06) & (T[:, :, 0].mean(1) > q['zawias'][0])
        Tt, U = T[sel], self.U0[sel]
        sr = np.array([(q['os_x'] + q['gardlo'][0]) / 2, (q['gardlo'][1] + q['gardlo'][2]) / 2, 0.])
        W = V.copy()
        for i, v in enumerate(V):
            d = v - sr; Ld = np.linalg.norm(d)
            if Ld < 1e-6:
                continue
            d /= Ld
            h, _, _ = rzut(Tt, U, sr, d)
            if h is not None:
                sk = (h - sr) @ d
                if Ld > sk - zapas:
                    W[i] = sr + d * max(sk - zapas, 0)
        return W

    # ---------- zęby ----------
    def _luk(self, glebokosc, dy):
        """Łuk zębowy: linia warg przesunięta do środka o `glebokosc` (m), na wysokości linii + dy; parametr = długość."""
        q = self.q
        L, ins = self.linia, self.ins
        c = self.kacik(L[:, 2])
        k = c > .02
        A = L[k] + ins[k] * glebokosc + np.array([0, dy, 0])
        A[:, 1] = self.ys(A[:, 2]) + dy
        s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=1))]
        s -= s[-1] / 2
        _ = q
        return A, s, ins[k]

    def _zab(self, baza, dol, styczna, do_srodka, dl, szer, gleb, ksztalt, krzyw):
        """Bryła zęba: przekrój eliptyczny (szer × gleb) od nasady do czubka; ksztalt 'sieka' (dłuto) albo 'kiel' (stożek).
        dol: kierunek od nasady do czubka; krzyw: wygięcie czubka do środka pyska (m)."""
        nu, nv = (8, 5) if ksztalt == 'rzad' else (10, 6)
        V, K = [], []
        for j in range(nv):
            t = j / (nv - 1)
            if ksztalt == 'kiel':
                r = (1 - t) ** .85 * .5 + .02
                r2 = r
            elif ksztalt == 'rzad':
                r = .5 * (1 - .12 * t ** 4)
                r2 = .5 * (1 - .7 * t ** 1.6)
            else:
                r = .5 * (1 - .25 * t ** 3)
                r2 = .5 * (1 - .75 * t ** 1.5)                # spłaszcza się ku krawędzi tnącej
            srodek = baza + dol * dl * t + do_srodka * krzyw * t ** 2
            for i in range(nu):
                a = 2 * np.pi * i / nu
                ca, sa = np.cos(a), np.sin(a)
                if ksztalt == 'rzad':                         # superelipsa: płaskie boki stykają się z sąsiadem
                    ca, sa = np.sign(ca) * abs(ca) ** .45, np.sign(sa) * abs(sa) ** .8
                pt = srodek + styczna * ca * szer * r + do_srodka * sa * gleb * r2
                V.append(pt)
                odc = smooth(0, .5, t)
                zq = self.q.get('zeby', {})
                K.append(np.array(zq.get('kolor_nasady', (205, 182, 140)), float) * (1 - odc) +
                         np.array(zq.get('kolor', (238, 232, 214)), float) * odc)
        # czubek (zamknięcie)
        V.append(baza + dol * dl * 1.015 + do_srodka * krzyw); K.append(np.array(self.q.get('zeby', {}).get('kolor', (240, 236, 220)), float))
        V = np.array(V, float); K = np.array(K, float)
        tri = list(siatka_pasa(V[:-1], nu, nv, zamknij=True))
        o = nu * (nv - 1)
        for i in range(nu):
            tri.append((o + i, len(V) - 1, o + (i + 1) % nu))
        return V, np.array(tri), K

    def _zeby(self):
        q = self.q
        z = q['zeby']
        bryly = []                                          # (V, tri, K, gora)
        nasady_t = []
        self._nasady = []
        for gora in (True, False):
            u = z['gora' if gora else 'dol']
            gl = u['glebokosc']
            A, s, ins = self._luk(gl, u['dziaslo_dy'])
            S = s[-1]
            if 'rzad' in u:                                   # rząd stykających się zębów wzdłuż całego łuku (zakręca z wargą)
                r_ = u['rzad']
                zakres = r_['zakres'] * S
                cA = self.kacik(A[:, 2])
                lista = []
                for znak in (-1, 1):                          # od środka na boki: ząb za zębem, mniejsze ku kącikom
                    sp = 0.0
                    k = 0
                    while True:
                        c_ = float(np.interp(znak * (sp + r_['szer_mm'] * .5), s, cA))
                        f = r_.get('kacik_min', .72) + (1 - r_.get('kacik_min', .72)) * c_
                        w = r_['szer_mm'] * f * (1 + (r_.get('srodkowe', .06) if k == 0 else 0))
                        if sp + w > zakres:
                            break
                        lista.append((znak * (sp + w / 2) / S, 'rzad', r_['wys'] * (.8 + .2 * f), w * r_.get('szer', .985)))
                        sp += w; k += 1
            else:
                lista = []
                for (pozycja, rodzaj, dl, szer) in u['lista']:
                    lista += [(znak * pozycja, rodzaj, dl, szer) for znak in ((-1, 1) if pozycja > 0 else (1,))]
            for (pozycja, rodzaj, dl, szer) in lista:
                for znak in (1,):
                    ss = pozycja * S
                    i = np.searchsorted(s, ss).clip(1, len(s) - 1)
                    t = (ss - s[i - 1]) / max(s[i] - s[i - 1], 1e-9)
                    baza = A[i - 1] + (A[i] - A[i - 1]) * t
                    stycz = norm(A[i] - A[i - 1])
                    dsr = norm(ins[i - 1] + (ins[i] - ins[i - 1]) * t)
                    dsr = norm(dsr - stycz * (dsr @ stycz))
                    dol = np.array([0, -1., 0]) if gora else np.array([0, 1., 0])
                    gleb = u['rzad'].get('gleb', .0034) if rodzaj == 'rzad' else szer * (.75 if rodzaj == 'sieka' else 1.0)
                    V, tri, K = self._zab(baza, dol, stycz, dsr, dl, szer, gleb, rodzaj,
                                          krzyw=(.0025 if rodzaj == 'kiel' else .0006))
                    bryly.append((V, tri, K, gora))
                    nasady_t.append((baza, stycz, dsr, szer, gleb))
        # przesunięcie zębów do środka, gdy przy zamkniętych ustach wychodziłyby przez skórę
        T = self.T0
        sel = (np.abs(T[:, :, 1].mean(1) - q['y0']) < .05) & (T[:, :, 0].mean(1) > q['os_x'] - .03)
        Tt, U = T[sel], self.U0[sel]
        wyn = []
        for V, tri, K, gora in bryly:
            sr = V.mean(0)
            d = norm(np.array([sr[0] - q['os_x'] + .02, 0, sr[2]]))
            przes = 0.0
            for v in V[::3]:
                o = v - d * .04
                h, _, _ = rzut(Tt, U, o, d)
                if h is None:
                    continue
                sk = (h - o) @ d
                if .04 > sk - q['zeby']['zapas']:
                    przes = max(przes, .04 - (sk - q['zeby']['zapas']))
            wyn.append((V - d * przes, tri, K, gora))
            self._nasady.append((gora, nasady_t[len(wyn) - 1][0] - d * przes) + tuple(nasady_t[len(wyn) - 1][1:]))
        Vs, Ts, Ks, Ws, Cs = [], [], [], [], []
        o = 0
        for (V, tri, K, gora), (_, nb, *_r) in zip(wyn, self._nasady):
            Vs.append(V); Ts.append(tri + o); Ks.append(K); Cs.append(np.repeat(V.mean(0)[None], len(V), 0))
            Ws.append(np.zeros(len(V)) if gora else np.full(len(V), self.waga_dolna(nb)))
            o += len(V)
        V = np.concatenate(Vs); Wz = np.concatenate(Ws)
        self.zeby = dict(V=V, tri=np.concatenate(Ts), kol=np.concatenate(Ks), d=self.obrot(V, Wz), srodki=np.concatenate(Cs))
        # dziąsła: wałek przy nasadach — z tych samych (przesuniętych) nasad co zęby; na zewnątrz nie wychodzi przed ząb
        dz = []
        for gora in (True, False):
            u = z['gora' if gora else 'dol']
            rz = [x for x in self._nasady if x[0] == gora and float(self.kacik(x[1][2])) >= z.get('dziaslo_min_c', 0.0)]
            if not rz:
                continue
            rz.sort(key=lambda x: x[1][2])
            nu = 7
            r = u['dziaslo_r']
            Vd, Kd, pkt, Cd = [], [], [], []
            for (_, baza, st, dsr, szer, gleb) in rz:
                for f in (-.45, .45):
                    pkt.append((baza + st * szer * f, dsr, gleb))
            up = np.array([0, 1., 0]) if gora else np.array([0, -1., 0])
            for (pp, dsr, gleb) in pkt:
                for i in range(nu):
                    a_ = np.pi * i / (nu - 1)                  # 0: do środka pyska, pi: ku wardze
                    rr = r * 1.4 if np.cos(a_) > 0 else gleb * .38
                    Vd.append(pp + dsr * np.cos(a_) * rr + up * (np.sin(a_) * r * .9 - r * .35))
                    Cd.append(pp - up * r * .35)
                    Kd.append(np.array(z.get('kolor_dziasla', (130, 58, 66)), float) * (.82 + .18 * np.sin(a_)))
            Vd = np.array(Vd)
            Wd = np.zeros(len(Vd)) if gora else np.array([self.waga_dolna(v) for v in Vd])
            dz.append(dict(V=Vd, tri=siatka_pasa(Vd, nu, len(pkt)), kol=np.array(Kd), d=self.obrot(Vd, Wd), srodki=np.array(Cd)))
        self.dziasla = dz

    # ---------- powieki ----------
    def _powieki(self, oczy):
        T, U = self.T0, self.U0
        self.powieki = []
        for o in oczy:
            C = np.array(o['srodek']); n = norm(o['normalna'])
            e1 = np.array(o['wzdluz'], float); e1 = norm(e1 - n * (e1 @ n))
            e2 = np.cross(n, e1)
            if e2[1] < 0:
                e2 = -e2
            A, B = o['pol_dl'], o['pol_wys']
            NA, NB = 17, 11
            V0, V1, UVs, M = [], [], [], []
            for j in range(NB):                       # j=0 górny łuk → j=NB-1 krawędź rzęs (przy zamkniętym oku: dolny łuk)
                f = j / (NB - 1)
                for i in range(NA):
                    a = -1 + 2 * i / (NA - 1)
                    gor = np.sqrt(max(1 - a * a, 0))
                    # łuki powieki: górny = granica oka; dolny = granica oka od dołu (lekko wyżej — powieka górna schodzi niżej środka)
                    bb = gor * (1 - 2 * f * o.get('zasieg', .98))
                    pkt = C + e1 * (a * A) + e2 * (bb * B)
                    h, _, _ = rzut(T, U, pkt + n * .05, -n)
                    wypuk = o['odstep'] * (1 + .6 * gor * np.sin(np.pi * f))      # powieka wypukła nad gałką
                    V1.append((h if h is not None else pkt) + n * wypuk)
                    top = C + e1 * (a * A) + e2 * (gor * B)
                    ht, _, _ = rzut(T, U, top + n * .05, -n)
                    V0.append((ht if ht is not None else top) + n * o['odstep'] * .6)
                    # tekstura: odbicie skóry nad okiem — rząd przy rzęsach = obwódka oka (ciemna), wyżej sierść nad okiem
                    odl = (1 - f) * (2 * gor * B) * o.get('rozciag', .8) + B * .05
                    src = C + e1 * (a * A) + e2 * (gor * B + odl)
                    _, uv, _ = rzut(T, U, src + n * .05, -n)
                    UVs.append(uv if uv is not None else np.zeros(2))
                    M.append(.55 + .45 * smooth(0, .25, 1 - f))   # cień rzęs przy samej krawędzi
            V0 = np.array(V0); V1 = np.array(V1)
            self.powieki.append(dict(V=V0, d=V1 - V0, UV=np.array(UVs), tri=siatka_pasa(V1, NA, NB), mnoz=np.array(M)))

    # ---------- stan do podglądu ----------
    def stan(self, jaw, blink):
        def warstwa(D, kol=True):
            V = D['V'] + D['d'] * jaw
            return V[D['tri']].reshape(-1, 3), (D['kol'][D['tri']].reshape(-1, 3) if kol else None)
        out = {}
        out['skora'] = (self.P + self.d_jaw * jaw, self.UV, self.N)
        out['wargi'] = []
        for W in self.wargi:
            V = W['V0'] + ((W['V1'] - W['V0']) + self.obrot(W['V1'], W['w'])) * jaw     # liniowo, jak kształt w Unity
            out['wargi'].append((V[W['tri']].reshape(-1, 3), W['UV'][W['tri']].reshape(-1, 2)))
        out['jama'] = warstwa(self.jama)
        out['jezyk'] = warstwa(self.jezyk)
        out['zeby'] = warstwa(self.zeby)
        out['dziasla'] = [warstwa(d) for d in self.dziasla]
        out['powieki'] = []
        for pw in self.powieki:
            V = pw['V'] + pw['d'] * blink
            m = pw['ciemn'] if self.powieki_v1 else pw['mnoz']
            out['powieki'].append((V[pw['tri']].reshape(-1, 3), pw['UV'][pw['tri']].reshape(-1, 2), m[pw['tri']].reshape(-1)))
        out['zrenice'] = [(Z['V'][Z['tri']].reshape(-1, 3), Z['kol']) for Z in self.zrenice]
        return out
