"""MIASTO R1 — rzeźba terenu i dwa poziomy Brdy (2.12, zdjęcia właściciela IMG_2943–2962: schody Spichlernej z mostu,
taras, nabrzeże dolne, Rybi Rynek).

Do 2.12 cały Stary Rynek leżał na jednej płaszczyźnie (bulwar 0, lustro Brdy −2,4 m). Na zdjęciach z mostu na Mostowej
schodzi się na taras z białą balustradą (~1 m niżej), a z tarasu schodami zabiegowymi na dolne nabrzeże przy barce
Lemara (~2,6 m niżej, 0,8–0,9 m nad wodą); Grodzka opada od Mostowej wzdłuż spichrzy do Rybiego Rynku. Tu:

  • dwa poziomy wody — górna (Młynówka nad Jazem Farnym, OSM w318505759) zostaje −2,4 m, dolna (od jazu i elektrowni
    na wschód: Brda przy Operze, Mostowa, Stary Port) −4,4 m; jaz to próg z betonu w poprzek koryta;
  • pole wysokości H(x, z) na lewym brzegu na wschód od Mostowej (nabrzeże, taras, Grodzka, Rybi Rynek, bulwar
    za Pałacykiem Lloyda): stałe strefy (taras −1,0, spocznik −2,3) i interpolacja liniowa po punktach kontrolnych
    (Delaunay, bez scipy); poza maską brzegu 0;
  • przesunięcie gotowych siatek: nawierzchnie, krawężniki, latarnie, ławki, płoty — wierzchołek po wierzchołku
    (mury nabrzeża ściskane: dół przy wodzie zostaje); budynki w całości (sztywno) o najwyższy punkt gruntu pod
    obrysem + cokół do gruntu po obwodzie; mosty, barka, trybuny i schody Spichlernej mają własne wysokości.
Wartości H to przesunięcie względem dawnej płaszczyzny (nawierzchnia chodnika +0,12 → +0,12 + H)."""

import math

import numpy as np
import shapely
from shapely.geometry import LineString, MultiPoint, Point, Polygon, box
from shapely.ops import unary_union

from kit import UP, nrm

POZIOM_GORNY = -2.4          # Młynówka nad Jazem Farnym (dawny POZIOM_WODY)
POZIOM_DOLNY = -4.4          # dolna Brda: nabrzeże Spichlernej 0,9 m nad wodą, most na Mostowej ~4,6 m
JAZ_FARNY = LineString([(-254.6, -132.6), (-264.9, -102.6)])   # OSM w318505759 przedłużony przez całe koryto
PUNKT_GORNEJ = (-300.0, -123.0)                                 # Młynówka nad jazem

# układ nabrzeża Spichlernej: u wzdłuż muru nabrzeża (na wschód, od narożnika przyczółka mostu), v w głąb lądu (na płd.)
O_SP = np.array([-104.65, -126.05]); T_SP = np.array([0.927891, -0.372851]); N_SP = np.array([-0.372851, -0.927891])


def P_sp(u, v):
    return tuple(float(c) for c in O_SP + T_SP * u + N_SP * v)


def poly_sp(pts):
    return Polygon([P_sp(u, v) for u, v in pts])


H_TARAS = -1.0               # taras z białą balustradą, trybuny (dół), ścieżka wzdłuż spichrza do Grodzkiej
H_SPOCZNIK = -2.3            # spocznik schodów zabiegowych nad wodą
H_NABRZEZE = -3.6            # dolne nabrzeże Spichlernej, parking, bulwar wzdłuż wody na wschód
H_RYBI = -3.4                # Rybi Rynek (plac lekko nad nabrzeżem)
GRODZKA = [(-125.4, -160.6), (-116.5, -163.2), (-106.1, -167.6), (-86.9, -176.1), (-67.8, -184.2), (-55.6, -189.8)]

# strefy stałe (pierwsza trafiona wygrywa)
STREFY = [
    (poly_sp([(17.9, -4.0), (21.05, -4.0), (21.05, 1.65), (17.9, 1.65)]), H_SPOCZNIK),
    (poly_sp([(3.7, -4.0), (17.9, -4.0), (17.9, 3.9), (19.2, 3.9), (19.2, 11.2), (19.2, 28.0), (17.0, 30.6), (6.7, 30.6),
              (6.7, 4.5), (3.7, 4.5)]), H_TARAS),
    (poly_sp([(19.25, -6.0), (46.0, -6.0), (46.0, 11.6), (45.3, 12.2), (19.25, 11.25)]), H_NABRZEZE),
]


def _punkty_kontrolne():
    """(x, z, H) — linia Mostowej i zachód 0, schody z mostu 0 → taras, Grodzka w dół do Rybiego Rynku, nabrzeże dolne,
    Rybi Rynek, bulwar na wschód, pierścień zer na południu (Podwale, Długa — teren Starówki bez zmian)."""
    P = []
    for x, z in ((-107.8, -124.8), (-108.5, -127.3), (-111.2, -137.0), (-114.1, -146.9), (-115.7, -152.5), (-115.0, -155.9),
                 (-117.3, -157.0), (-125.4, -160.6), (-114.2, -122.4), (-120.0, -120.3), (-124.0, -118.9), (-126.0, -135.0),
                 (-128.9, -150.9), (-132.0, -160.0), (-136.0, -170.0), (-140.0, -185.0), (-140.0, -200.0)):
        P.append((x, z, 0.0))
    for v in np.arange(-4.0, 4.6, .9):                                     # góra schodów z mostu (0) i dół (taras)
        P.append(P_sp(.3, v) + (0.0,)); P.append(P_sp(3.7, v) + (H_TARAS,))
    for u, v in ((6.7, 4.5), (6.7, 12.0), (6.7, 20.0), (6.7, 30.6), (12.0, 30.6), (17.0, 30.6), (19.2, 28.0), (19.2, 20.0),
                 (19.2, 11.2), (12.0, 4.5)):
        P.append(P_sp(u, v) + (H_TARAS,))
    for u in (2.0, 4.0):                                                   # skraj trybun przy Mostowej
        for v in (8.0, 16.0, 24.0, 30.0):
            P.append(P_sp(u - 4.5, v) + (0.0,))
    # Grodzka: od skrzyżowania z Mostową (0) w dół do Rybiego Rynku (−3,4), pas ±6 m
    L = LineString(GRODZKA); Lt = L.length
    for s in np.arange(0, Lt + .01, 4.0):
        p = L.interpolate(s); q = L.interpolate(min(Lt, s + .5)); r = L.interpolate(max(0, s - .5))
        t = np.array([q.x - r.x, q.y - r.y]); t /= np.linalg.norm(t); n = np.array([t[1], -t[0]])
        h = H_RYBI * s / Lt
        if n[1] > 0: n = -n                                                # n: na południe (od spichrzy)
        P.append((p.x, p.y, h)); P.append((p.x + n[0] * 7.0, p.y + n[1] * 7.0, h))
    # nabrzeże dolne i parking za spichrzami
    for u in (19.25, 21.3, 26.0, 32.0, 38.0, 45.0):
        for v in (-6.0, 0.0, 6.0, 11.2):
            P.append(P_sp(u, v) + (H_NABRZEZE,))
    for x, z, h in ((-70.7, -146.0, H_NABRZEZE), (-60.0, -150.0, H_NABRZEZE), (-47.0, -155.3, H_NABRZEZE), (-42.3, -158.1, H_NABRZEZE),
                    (-40.0, -163.0, H_NABRZEZE), (-76.0, -152.0, H_NABRZEZE), (-76.0, -168.0, H_NABRZEZE), (-60.0, -162.0, H_NABRZEZE),
                    (-44.0, -168.0, H_NABRZEZE), (-60.0, -176.0, -3.5), (-45.0, -182.0, -3.45),
                    # Rybi Rynek
                    (-38.0, -170.0, H_RYBI), (-30.0, -176.0, H_RYBI), (-20.0, -184.0, H_RYBI), (-35.0, -190.0, H_RYBI),
                    (-12.0, -178.0, H_RYBI), (-24.8, -202.4, H_RYBI), (-15.8, -206.3, H_RYBI), (-43.4, -194.5, H_RYBI),
                    # woda przy Rybim Rynku i bulwar wzdłuż wody na wschód (Pałacyk Lloyda, Nowe Spichrze, Plac Solny)
                    (-35.0, -156.0, H_NABRZEZE), (-20.0, -162.0, H_NABRZEZE), (-8.0, -167.0, -3.5), (5.0, -174.0, -3.5),
                    (20.0, -181.0, -3.5), (35.0, -188.0, -3.5), (50.0, -195.0, -3.5), (65.0, -202.0, -3.5), (80.0, -208.0, -3.5),
                    (100.0, -217.0, -3.5), (165.0, -248.0, -3.5),
                    (0.0, -160.0, -3.5), (40.0, -178.0, -3.5), (80.0, -196.0, -3.5), (120.0, -214.0, -3.5), (165.0, -236.0, -3.5),
                    # Grodzka za Rybim Rynkiem — 2.12 (IMG_2962–2979): odcinek od Pałacyku Lloyda do Mostu Bernardyńskiego
                    # (schody, placyk, Grodzka, parking, PZU, park) w grodzka_brzeg.punkty_kontrolne()
                    (-20.0, -230.0, -3.0), (-45.0, -232.0, -3.0), (-70.0, -205.0, -2.6), (-90.0, -195.0, -1.6), (-110.0, -185.0, -.6),
                    (-20.0, -250.0, -2.2)):
        P.append((x, z, h))
    import grodzka_brzeg as GB
    P += GB.punkty_kontrolne()
    for x, z in ((-128.0, -215.0), (-115.0, -240.0), (-95.0, -262.0), (-70.0, -280.0), (-45.0, -292.0), (-15.0, -300.0), (20.0, -305.0),
                 (55.0, -310.0), (90.0, -318.0), (130.0, -320.0), (175.0, -320.0)):
        P.append((x, z, 0.0))
    return P


# prawy brzeg (Stary Port, IMG_3036–3043, 3110–3117, 2944, 2957–2958): ulica Stary Port i promenada Nabrzeża Urbanyiego
# ok. 1,5 m niżej niż most i Jagiellońska (schody z mostu na Stary Port, IMG_3041–3042); kamienice stoją na zboczu —
# od ulicy wysoki cokół (PKO: trzy stopnie, Poczta: granitowy cokół z okienkami piwnic)
H_PORT = -1.5
H_PROMENADA = -2.6                     # promenada przy wodzie ~2 m nad Brdą (IMG_3112–3115: barka widziana z poziomu pokładu)
D_PROM0, D_PROM1 = 6.0, 9.0            # promenada do 6 m od wody, zielona skarpa do ulicy (IMG_2944, 2958)
D_PORT0, D_PORT1 = 26.0, 60.0          # odległość od wody: do D_PORT0 pełne obniżenie, do D_PORT1 zbocze do 0
X_PORT0, X_PORT1 = -93.0, -80.0        # zachód: przejście od mostu (schody OSM w187908865, w316593176)


class Pole:
    """Pole wysokości H(x, z): strefy stałe, potem interpolacja liniowa w trójkątach Delaunaya punktów kontrolnych,
    poza maską lewego brzegu i poza triangulacją 0; na prawym brzegu (maska_n) obniżenie wg odległości od wody."""

    def __init__(self, maska, maska_n=None, W=None, most=None):
        self.maska = maska; self.maska_n = maska_n if maska_n is not None else Polygon(); self.W = W; self.most = most
        pk = _punkty_kontrolne()
        xy = {}
        for x, z, h in pk:
            k = (round(x, 2), round(z, 2))
            if k not in xy: xy[k] = h
        self.pts = np.array([[k[0], k[1], h] for k, h in xy.items()])
        trojk = shapely.delaunay_triangles(MultiPoint([(p[0], p[1]) for p in self.pts]))
        idx = {(round(p[0], 2), round(p[1], 2)): i for i, p in enumerate(self.pts)}
        self.tri = []
        for t in trojk.geoms:
            c = list(t.exterior.coords)[:3]
            ii = [idx.get((round(x, 2), round(z, 2))) for x, z in c]
            if None in ii: continue
            A = np.array([[self.pts[i][0], self.pts[i][1], 1.0] for i in ii])
            if abs(np.linalg.det(A)) < 1e-9: continue
            self.tri.append((np.linalg.inv(A), np.array([self.pts[i][2] for i in ii]), A[:, 0].min(), A[:, 0].max(), A[:, 1].min(), A[:, 1].max()))
        self.strefy = [(None, p, h) for p, h in STREFY]

    def __call__(self, x, z):
        x = np.atleast_1d(np.asarray(x, float)); z = np.atleast_1d(np.asarray(z, float))
        H = np.zeros(x.shape); ok = np.zeros(x.shape, bool)
        w = shapely.contains_xy(self.maska, x, z)
        for _, p, h in self.strefy:
            m = w & ~ok & shapely.contains_xy(p, x, z)
            H[m] = h; ok |= m
        for Ainv, hv, x0, x1, z0, z1 in self.tri:
            m = w & ~ok & (x >= x0 - 1e-6) & (x <= x1 + 1e-6) & (z >= z0 - 1e-6) & (z <= z1 + 1e-6)
            if not m.any(): continue
            ii = np.nonzero(m)[0]
            lam = np.stack([x[ii], z[ii], np.ones(len(ii))], 1) @ Ainv
            ins = (lam >= -1e-7).all(1)
            jj = ii[ins]
            H[jj] = lam[ins] @ hv; ok[jj] = True
        if self.W is not None and not self.maska_n.is_empty:
            wn = shapely.contains_xy(self.maska_n, x, z) & ~ok
            if wn.any():
                ii = np.nonzero(wn)[0]
                dw = shapely.distance(shapely.points(x[ii], z[ii]), self.W)
                f = np.clip((D_PORT1 - dw) / (D_PORT1 - D_PORT0), 0.0, 1.0)
                g = np.clip((x[ii] - X_PORT0) / (X_PORT1 - X_PORT0), 0.0, 1.0)
                f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g)
                p = np.clip((D_PROM1 - dw) / (D_PROM1 - D_PROM0), 0.0, 1.0)
                H[ii] = (H_PORT * f + (H_PROMENADA - H_PORT) * p) * g
        if self.most is not None:                                         # 2.12: rampy dojazdów do Mostu Bernardyńskiego
            import most_bernardynski as MB
            r = MB.rampa(self.most, x, z)
            m = ~np.isnan(r) & (r > H)
            if not self.maska.is_empty:                                   # 2.12 (IMG_2990): w parku na lewym brzegu bez bocznego
                pld = shapely.contains_xy(self.maska, x, z)                # nasypu — rampa tylko w korytarzu jezdni dojazdu
                w = np.abs((x - self.most["a"][0]) * self.most["n"][0] + (z - self.most["a"][1]) * self.most["n"][1])
                m &= ~(pld & (w > MB.POL_KORYTARZA))
            H[m] = r[m]
            # pod pomostem: nasyp za przyczółkami (północ: za promenadą 9 m od wody, IMG_2992–2994; południe: od wody)
            wp = shapely.contains_xy(self.most["P"], x, z)
            if wp.any() and self.W is not None:
                ii = np.nonzero(wp)[0]
                dw = shapely.distance(shapely.points(x[ii], z[ii]), self.W)
                pn = shapely.contains_xy(self.maska_n, x[ii], z[ii]) if not self.maska_n.is_empty else np.zeros(len(ii), bool)
                nasyp = np.where(pn, dw > MB.D_PRZYCZOLKA + 1.7, dw > MB.D_PRZYCZOLKA_PLD + 1.7)   # skok terenu za ścianą (ukryty); lewy brzeg: ścieżka parku pod mostem
                H[ii[nasyp]] = MB.Y_MOST - .3
                H[ii[pn & ~nasyp]] = H_PROMENADA                          # promenada pod mostem płasko do ściany przyczółka
        return H

    def zasieg(self):
        """Obszar, w którym pole może być różne od zera (do maski trawy w grze)."""
        z = self.maska.intersection(MultiPoint([(p[0], p[1]) for p in self.pts]).convex_hull)
        if self.W is not None and not self.maska_n.is_empty:
            z = z.union(self.maska_n.intersection(self.W.buffer(D_PORT1)).intersection(box(X_PORT0, -1e4, 1e4, 1e4)))
        if self.most is not None:
            import most_bernardynski as MB
            z = z.union(self.most["P"].buffer(MB.RAMPA + MB.POL_KORYTARZA + 25.0))
        return z


def maska_brzegu(d):
    """Lewy (południowy) brzeg Brdy na wschód od Mostowej: na południe od osi rzeki (OSM w409757325), x ≥ −126."""
    brda = next((t for t in d["tereny"] if t["rodzaj"] == "rzeka_river" and t["nazwa"] == "Brda"), None)
    if brda is None: return Polygon()
    os_ = [(x, z) for x, z in brda["linia"] if -140 <= x <= 400]
    os_.sort()
    return Polygon(os_ + [(os_[-1][0], -470.0), (os_[0][0], -470.0)]).buffer(0).intersection(box(-126.0, -470.0, 400.0, 0.0))


def maska_portu(d):
    """Prawy (północny) brzeg Brdy na wschód od mostu na Mostowej: na północ od osi rzeki, x ≥ X_PORT0."""
    brda = next((t for t in d["tereny"] if t["rodzaj"] == "rzeka_river" and t["nazwa"] == "Brda"), None)
    if brda is None: return Polygon()
    os_ = sorted((x, z) for x, z in brda["linia"] if -140 <= x <= 400)
    return Polygon(os_ + [(os_[-1][0], 200.0), (os_[0][0], 200.0)]).buffer(0).intersection(box(X_PORT0, -470.0, 400.0, 200.0))


def woda_gorna(W):
    """Woda nad Jazem Farnym: część Młynówki odcięta linią jazu (składowa z punktem PUNKT_GORNEJ)."""
    cz = W.difference(JAZ_FARNY.buffer(.02))
    g = [q for q in getattr(cz, "geoms", [cz]) if q.distance(Point(PUNKT_GORNEJ)) < 2.0]
    return unary_union(g) if g else Polygon()


class Woda:
    def __init__(self, W):
        self.W = W; self.G = woda_gorna(W); self.Gb = self.G.buffer(.6)

    def poziom(self, x, z):
        x = np.atleast_1d(np.asarray(x, float)); z = np.atleast_1d(np.asarray(z, float))
        return np.where(shapely.contains_xy(self.Gb, x, z), POZIOM_GORNY, POZIOM_DOLNY)

    def p1(self, x, z):
        return float(self.poziom(x, z)[0])


def jaz(S, Wd):
    """Próg Jazu Farnego: betonowa korona 1,2 m w poprzek Młynówki na górnym poziomie, ściana do dolnej wody od strony
    spadu, przelew (pochyła tafla) — tylko odcinki linii jazu nad wodą."""
    L = JAZ_FARNY.intersection(Wd.W)
    n_ = 0
    for seg in getattr(L, "geoms", [L]):
        if seg.is_empty or seg.length < 1.0: continue
        a, b = np.array(seg.coords[0]), np.array(seg.coords[-1]); t = (b - a) / np.linalg.norm(b - a)
        n = np.array([t[1], -t[0]])                                       # w stronę dolnej wody
        if Wd.G.contains(Point(*(a + b) / 2 + n * 2.0)): n = -n
        a3 = np.array([a[0], 0., a[1]]); t3 = np.array([t[0], 0., t[1]]); n3 = np.array([n[0], 0., n[1]]); Lj = seg.length
        S.box("jaz", "beton_most", a3 - n3 * .6 + UP * (POZIOM_DOLNY - .3), t3, UP, n3, Lj, POZIOM_GORNY + .25 - POZIOM_DOLNY + .3, 1.2)
        y0, y1 = POZIOM_GORNY + .02, POZIOM_DOLNY + .05                    # przelew: tafla z korony do dolnej wody
        S.quad("jaz", "woda_brda", a3 + n3 * .62 + UP * y0, a3 + t3 * Lj + n3 * .62 + UP * y0, a3 + t3 * Lj + n3 * 3.2 + UP * y1, a3 + n3 * 3.2 + UP * y1, kier=UP)
        for k in np.arange(2.5, Lj - 1.0, 5.0):                           # filary zasuw
            S.box("jaz", "beton_most", a3 + t3 * (k - .35) - n3 * .8 + UP * (POZIOM_GORNY + .2), t3, UP, n3, .7, 2.2, 1.6)
        n_ += 1
    return n_


# ------------------------------------------------------------------------------------------- Brda za granicą do morza
# 2.12 (właściciel 02:20: „za mostem… ta woda niech se wpływa do morza naszego”): od końca pasu przy Moście Bernardyńskim
# (x 310 m) Brda płynie za granicą gry na wschód do morza miasta — oś jak w OSM od x ≈ 475 m, wcześniej odsunięta od szwu
# z osiedlem (prawdziwe koryto przy x 330–440 m wchodzi na osiedle). Brzeg morza: BraxMiastoGranice.Brzeg (j. gry).
# Lustro rośnie łagodnie od dolnej Brdy (−4,4) do poziomu morza (−1,7 j. = −1,31 m) — spadek 0,8 % niewidoczny.
BRDA_DO_MORZA = [(300.0, -348.0), (335.0, -345.0), (375.0, -340.0), (420.0, -331.0), (475.0, -320.0), (548.1, -307.3),
                 (593.6, -300.4), (636.9, -305.2), (667.6, -311.7), (700.0, -322.0), (760.0, -340.0), (840.0, -352.0)]
BRDA_POL = 26.0                  # pół szerokości koryta [m]
POZIOM_MORZA = -1.7 / 1.294      # BraxMiastoGranice.PoziomMorza (j. gry) w metrach
X_KONIEC_PASU = 310.0


def brzeg_morza_x(z, O, K):
    """x linii brzegu morza (metry od kotwicy) dla z — BraxMiastoGranice.Brzeg w jednostkach gry, przeliczone."""
    gz = O[1] + z * K
    t = min(max((gz - 100.0) / 18.0, 0.0), 1.0); t = t * t * (3 - 2 * t)
    gx = 84.0 + (150.0 - 84.0) * t + (max(0.0, gz - 460.0) + max(0.0, -340.0 - gz)) * .9
    return (gx - O[0]) / K


def brda_do_morza(S, O, K, z_min, luka=None):
    """Woda Brdy od końca pasu do brzegu i zatoka morza za brzegiem (tylko obraz za granicą gry)."""
    import shapely
    os_ = LineString(BRDA_DO_MORZA)
    xb = brzeg_morza_x(-325.0, O, K)
    R = os_.buffer(BRDA_POL, cap_style=2, join_style=1).intersection(box(X_KONIEC_PASU, z_min, xb + 80.0, 0.0))
    ujscie = Polygon([(xb - 60.0, -325.0 + BRDA_POL), (xb + 20.0, -250.0), (xb + 20.0, -400.0), (xb - 60.0, -325.0 - BRDA_POL)])
    R = R.union(ujscie.intersection(box(X_KONIEC_PASU, z_min, 1e4, 0.0)))
    if luka is not None and not luka.is_empty: R = R.union(luka.buffer(.05))
    zs = np.arange(-560.0, -90.0, 10.0)
    brzeg = [(brzeg_morza_x(z, O, K) + 6.0, z) for z in zs]
    morze = Polygon(brzeg + [(brzeg[-1][0] + 420.0, zs[-1]), (brzeg[0][0] + 420.0, zs[0])]).buffer(0)
    def y(x):
        f = min(max((x - X_KONIEC_PASU) / (xb - X_KONIEC_PASU), 0.0), 1.0)      # przed końcem pasu: dolna Brda
        return POZIOM_DOLNY + (POZIOM_MORZA - POZIOM_DOLNY) * f
    n = 0
    for q, plaska in ((R.difference(morze).segmentize(6.0), False), (morze.segmentize(40.0), True)):
        for part in getattr(q, "geoms", [q]):
            if part.geom_type != "Polygon" or part.area < 1: continue
            for tri in shapely.constrained_delaunay_triangles(part).geoms:
                c = [np.array([px, POZIOM_MORZA if plaska else y(px), pz]) for px, pz in list(tri.exterior.coords)[:3]]
                if np.cross(c[1] - c[0], c[2] - c[0])[1] < 0: c[1], c[2] = c[2], c[1]
                S.tri_list("brda_morze", "woda_brda", c, (0., 1., 0.), (1., 0., 0.), [(p_[0], p_[2]) for p_ in c], None, [0, 1, 2]); n += 1
    return n


# ---------------------------------------------------------------------------------------------------- przesunięcie siatek
PO_WIERZCHOLKU = {"teren", "detale", "latarnie", "lawki", "mury", "ogrodki", "ploty", "tory", "zielen", "kioski", "slupki",
                  "donice", "kosze", "rynek_detale", "nawierzchnie", "pachołki", "pacholki"}
BEZ_ZMIAN = ("mosty", "barka", "plac_teatralny_trybuny", "spichlerna", "lina", "jaz", "pomost", "amfiteatr", "brda_morze", "stary_port", "most_b",
             "grodzka_brzeg")


def _baza(g):
    return g.split("/")[0]


def przesun(D, H, Wd, cokol_mat="cokol4", cokol_mat_grup=None, most=None):
    """Przesuwa siatki D (kit.Siatka) wg pola H; zwraca słownik {grupa: przesunięcie} budynków przesuniętych sztywno."""
    cokol_mat_grup = cokol_mat_grup or {}
    grupy = {}
    for (g, m), c in D.cz.items():
        if not c["v"]: continue
        grupy.setdefault(_baza(g), []).append((g, m))
    sztywne = {}
    for b, klucze in grupy.items():
        if b.startswith(BEZ_ZMIAN): continue
        if b in PO_WIERZCHOLKU:
            for k in klucze:
                v = np.array(D.cz[k]["v"]); h = H(v[:, 0], v[:, 2])
                yw = Wd.poziom(v[:, 0], v[:, 2])
                s = np.clip((v[:, 1] - yw) / np.maximum(.12 - yw, .1), 0.0, 1.0)
                if most is not None:                                      # na pomoście Mostu Bernardyńskiego
                    import most_bernardynski as MB
                    w_ = shapely.contains_xy(most["P"].buffer(.3), v[:, 0], v[:, 2])
                    if b == "tory":
                        h = np.where(w_, MB.Y_MOST + .02, h); s = np.where(w_, 1.0, s)
                    else:
                        na = w_ & (v[:, 1] > MB.Y_MOST - .3); h = np.where(na, 0.0, h)
                if not np.any(np.abs(h) > 1e-4): continue
                v[:, 1] += h * s
                D.cz[k]["v"] = [tuple(p) for p in v]
            continue
        V = np.concatenate([np.array(D.cz[k]["v"]) for k in klucze])
        y0 = V[:, 1].min()
        if y0 < -1.0: continue                                           # pod wodą / już na swoim poziomie
        baza = V[V[:, 1] < y0 + .8]
        hb = H(baza[:, 0], baza[:, 2])
        if not np.any(np.abs(hb) > 1e-3): continue
        dy = float(hb.max())
        for k in klucze:
            v = np.array(D.cz[k]["v"]); v[:, 1] += dy; D.cz[k]["v"] = [tuple(p) for p in v]
        sztywne[b] = dy
        if dy - float(hb.min()) > .08:                                    # cokół do gruntu po obwodzie
            try:
                obr = shapely.concave_hull(MultiPoint([(p[0], p[2]) for p in baza]), ratio=.12)
            except Exception:
                obr = MultiPoint([(p[0], p[2]) for p in baza]).convex_hull
            if obr.geom_type != "Polygon" or obr.area < 4: obr = MultiPoint([(p[0], p[2]) for p in baza]).convex_hull
            if obr.geom_type != "Polygon": continue
            obr = obr.segmentize(1.0)
            if obr.geom_type != "Polygon": obr = max(getattr(obr, "geoms", [obr]), key=lambda q: q.area)
            obr = shapely.geometry.polygon.orient(obr, 1.0)
            pts = list(obr.exterior.coords)
            mat = cokol_mat_grup.get(b, cokol_mat)
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                h0, h1 = H(np.array([x0, x1]), np.array([z0, z1]))
                if dy - max(h0, h1) < .03 and dy - min(h0, h1) < .03: continue
                a = np.array([x0, 0., z0]); bb = np.array([x1, 0., z1]); t = bb - a; Ls = np.linalg.norm(t)
                if Ls < .02: continue
                n = nrm(np.array([t[2], 0., -t[0]]))
                if obr.contains(Point(*((a + bb) / 2 + n * .2)[[0, 2]])): n = -n
                e = n * .04
                D.quad(b + "/cokol", mat, a + e + UP * (h0 - .1), bb + e + UP * (h1 - .1), bb + e + UP * (dy + .05), a + e + UP * (dy + .05), kier=n)
    return sztywne
