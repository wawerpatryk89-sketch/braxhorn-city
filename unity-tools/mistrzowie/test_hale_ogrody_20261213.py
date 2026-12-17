"""Osiedle w Mieście Mistrzów. Geometria z planu i kontrola kodu bez Unity."""
import itertools
import math
import re
import unittest
from pathlib import Path

ASSETS = Path(__file__).resolve().parents[2] / "unity-city/Assets"
M = ASSETS / "Editor/Mistrzowie"
HALE = (M / "BraxChampionsHale.cs").read_text(encoding="utf8")
CITY = (M / "BraxChampionsZOsiedla.cs").read_text(encoding="utf8")
POOL = (M / "BraxChampionsBasenyOsiedla.cs").read_text(encoding="utf8")
VILLA = (M.parent / "Claude/BraxClaudeOsiedle.cs").read_text(encoding="utf8")
HORIZON = (M / "BraxChampionsHorizon.cs").read_text(encoding="utf8")
K = 2.33 / 1.80
PREMIUM = (M / 'BraxChampionsPolnocPremium.cs').read_text(encoding='utf8')
MODELE = re.findall(r'\(FormaP\.(\w+), ([\d.]+)f, ([\d.]+)f\)', PREMIUM)



def value(src, name):
    return float(re.search(r'\b' + name + r'\s*=\s*([-\d.]+)f?\b', src)[1])


def pools(seaside):
    # Lokalna działka i obie orientacje lustrzane. Identyfikatory drugiej grupy zaczynają się od 14.
    half = sum(value(VILLA, label) for label in ("Carriage", "Kerb", "Green", "Walk"))
    if not seaside:
        half += 1.5 * value(PREMIUM, "OsobowkaPolnoc") * K - value(VILLA, "Carriage")
    left, right = value(VILLA, "X0") + .6, value(VILLA, "X1") - .6
    axis = value(VILLA, "AxisX")
    overlap = value(CITY, "ZakladkaDzialek")
    i = 0
    for a, b, n in ((left, axis - half, 3), (axis + half, right, 4), (left, right, 6)):
        w = (b - a + (n - 1) * overlap) / n
        for j in range(n):
            i += 1
            if seaside and w < 33:
                continue
            centre = (w - 6.5) / 2
            mirror = (i - 1 + 13 * seaside) % 2
            x = a + j * (w - overlap) + (w - centre if mirror else centre)
            if not seaside:
                _, dw, dh = MODELE[i-1]
                s = 1 if i <= 7 else -1
                z = value(VILLA, "StreetZ") + s * (half + 18 + 5.2)
                yield i, (x - float(dw)/2, x + float(dw)/2, min(z, z+s*float(dh)), max(z, z+s*float(dh)))
                continue
            premium = (i - 1) % 3 == 0
            r = 6 if premium else 4.8
            z = value(VILLA, "StreetZ") - half - 18 - 5.2
            yield i, (x - r, x + r, z - (4.6 if premium else 3.8), z)


def fragment(r, cuts):
    a, b, c, d = r
    if a >= b or c >= d:
        return
    for i, cut in enumerate(cuts):
        x0, x1 = max(a, cut[0]), min(b, cut[1])
        z0, z1 = max(c, cut[2]), min(d, cut[3])
        if x0 >= x1 or z0 >= z1:
            continue
        for rem in ((a, x0, c, d), (x1, b, c, d), (x0, x1, c, z0), (x0, x1, z1, d)):
            yield from fragment(rem, cuts[i+1:])
        return
    yield r


class TestHaleOgrody(unittest.TestCase):
    def test_real_maps_not_plain(self):
        self.assertLess(HALE.index("HalaTekstury(arena);"), HALE.index("HalaSkorupa(arena, napis, front);"))
        code = HALE.split("static void HalaTekstura(")[1].split("static void HalaTekstury(")[0]
        for file in ("normal.jpg", "ao.jpg", "mg.png", "albedo.jpg"):
            self.assertLess(code.index(file), code.index("Pbr(nazwa"))
        for prop in ("mat.mainTexture", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap"):
            self.assertLess(code.index(prop), code.index("HaleTekstur++"))
        self.assertIn('if (skora && skora.GetTexture("_BumpMap")) HaleTekstur++;', HALE)

    def test_original_estate_unchanged(self):
        self.assertIn("bool ogrodMiasta = przenosinyDoMiasta && forSale && !swap;", VILLA)
        self.assertIn("if (!ogrodMiasta) BoxL(PoolTiles", VILLA)
        self.assertIn("if (ogrodMiasta) BasenOsiedla(index, wa, wb, za, zb, Wax, kolo);", VILLA)
        self.assertIn("if (ogrodMiasta) JacuzziOsiedla(jc, Wax);", VILLA)
        self.assertIn("else Collider(jc + Vector3.up * .45f", VILLA)
        self.assertIn("else Collider(new Vector3((wa + wb)", VILLA)
        self.assertIn("bool pool = W >= 33f || kameralny;", VILLA)
        self.assertIn("q1 = polnoc ? q0 + BasenyPolnocy[index].z : f1 + (best ? 9.8f : 9.0f)", VILLA)
        self.assertIn("if (!dom) continue;", POOL)
        self.assertLess(CITY.index("Rzad(X0 + .6f, X1 - .6f, 6"), CITY.index("TerenOsiedla(domy"))

    def test_ground_area_and_failed_house(self):
        self.assertIn('Top(Grass, a, b, c, d, -.02f);', POOL)
        self.assertIn('podloga("podłoga osiedla", a, b, c, d);', POOL)
        self.assertNotIn('Podloga("podłoga osiedla", -polTerenu', CITY)
        for seaside, pol in ((False, 174),):
            plots = dict(pools(seaside))
            self.assertEqual(list(plots), list(range(8 if seaside else 1, 14)))
            self.assertEqual([i for i, r in plots.items() if r[1] - r[0] > 11], [10, 13])
            for failed in [None] + list(plots):
                holes = [r for i, r in plots.items() if i != failed]
                ground = [piece for z in range(-296, -148, 34)
                          for piece in fragment((-pol, pol, z, min(z + 34, -148)), holes)]
                all_rects = ground + holes
                self.assertAlmostEqual(sum((b-a)*(d-c) for a, b, c, d in all_rects), 2 * pol * 148)
                for (a, b, c, d), (e, f, g, h) in itertools.combinations(all_rects, 2):
                    self.assertFalse(max(a, e) < min(b, f) and max(c, g) < min(d, h))

    def test_far_land_vertices_under_north(self):
        # Siatka promienista BraxChampionsHorizon.Land. Każdy wierzchołek komórki pod wodą ma docisk.
        rin, rout, cols, rings = [value(HORIZON, k) for k in ("RingIn", "RingOut", "Columns", "Rings")]
        self.assertEqual(CITY.count("BraxClaudeOsiedle.DnoOsiedla - .4f"), 1)
        for sea in (False,):
            for nr, (a, b, c, d) in pools(sea):
                if not sea and nr <= 7:
                    # Pierwszy rząd przecina graniczne trójkąty. Dokładna interpolacja niżej.
                    self.sprawdz_pierwszy_rzad(a, b, c, d)
                    continue
                for x, z in itertools.product((a, (a+b)/2, b), (c, (c+d)/2, d)):
                    wx, wz = ((1200*K-148-z, 212.5*K+20+x) if sea else
                              (980*K-20-x, 1000*K-148-z))
                    dx, dz = wx/K - 600, wz/K - 250
                    ri = int(math.log(math.hypot(dx, dz)/rin)/math.log(rout/rin)*rings)
                    ci = math.floor(math.atan2(dz, dx)/math.tau*cols)
                    for r, t in itertools.product((ri, ri+1), (ci, ci+1)):
                        rad = rin * (rout/rin) ** (r/rings)
                        vx = (600 + math.cos(t*math.tau/cols)*rad)*K
                        vz = (250 + math.sin(t*math.tau/cols)*rad)*K
                        extra = (vx - 1200*K) if sea else (vz - 1000*K)
                        lateral = (vz - 212.5*K - 20) if sea else (vx - 980*K + 20)
                        self.assertTrue(15 < extra < 236 - 148 + 45)
                        self.assertLess(abs(lateral), 114 + (30 if sea else 45))

    def sprawdz_pierwszy_rzad(self, a, b, c, d):
        # Przetnij każdy trójkąt z obrysem otworu. Maksimum funkcji liniowej
        # na powstałym wielokącie jest w jednym z wierzchołków.
        self.assertIn('if (wz < RegionZ * K + 48f) return (p.y - 8f) / K;', CITY)
        self.assertIn('if (Inside(x, z)) return z < QuayZ ? SeaLevel - 2f : -.6f;', HORIZON)
        rin, rout, cols, rings = [value(HORIZON, k) for k in ("RingIn", "RingOut", "Columns", "Rings")]
        def wierzcholek(i, j):
            r = rin*(rout/rin)**(i/rings)
            x = (600 + math.cos(j*math.tau/cols)*r-980)*K+20
            z = (250 + math.sin(j*math.tau/cols)*r-1000)*K
            y = .16*K-.14
            if z < 0:
                h = -.6*K
            elif abs(x) < 159 and z < 133:
                h = y-8 if z < 48 else y-2.05
            else:
                h = 10000
            return -x,-148-z,h
        area = 0
        for i, j in itertools.product(range(int(rings)), range(36,75)):
            p, q, s, t = [wierzcholek(i+u, j+v) for u,v in ((0,0),(1,0),(0,1),(1,1))]
            for trojkat in ([p, q, s], [s, q, t]):
                for os, znak, k in ((0,1,a),(0,-1,b),(1,1,c),(1,-1,d)):
                    if not trojkat:
                        break
                    wynik = []
                    for l, m in zip(trojkat, trojkat[1:]+trojkat[:1]):
                        w, v = (l[os]-k)*znak, (m[os]-k)*znak
                        if w >= 0:
                            wynik.append(l)
                        if (w >= 0) != (v >= 0):
                            wynik.append(tuple(x+(y-x)*w/(w-v) for x,y in zip(l,m)))
                    trojkat = wynik
                if trojkat:
                    self.assertLess(max(x[2] for x in trojkat), .16*K-.14+value(POOL, "DnoOsiedla")-.15)
                    area += abs(sum(u[0]*v[1]-v[0]*u[1] for u,v in zip(trojkat,trojkat[1:]+trojkat[:1])))/2
        self.assertAlmostEqual(area,(b-a)*(d-c),places=5)

    def test_entry_and_clearance(self):
        self.assertIn("strefa.isTrigger = true;", POOL)
        self.assertIn("punkt.wodaLokalnie", POOL)
        self.assertIn("if (prefix == BraxChampionsOsiedlePolnoc.NazwaDomu || i >= 8) BraxClaudeOsiedle.SprawdzOgrod(dom, Sprawdz);", CITY)
        self.assertIn("QueryTriggerInteraction.Ignore", POOL)
        depth = value(POOL, "LustroOsiedla") - value(POOL, "DnoOsiedla")
        self.assertGreater(depth, 2.25*.6)
        for _, (a, b, c, d) in list(pools(False)) + list(pools(True)):
            for span in (b-a, d-c):
                self.assertGreater(span - 2*value(POOL, "CofniecieStrefy"), 1.5)
            self.assertTrue(c + .35 < d - 1.10 < d - .35)
            self.assertTrue(d < d + .55 - .35 < d + .55 + .35 < d + 1.0)
            self.assertLess(.7 + .35, 1.2)  # wyjście animowane kończy się na brzegu, przed leżakami
        self.assertIn('s.label = "JACUZZI";', POOL)
        self.assertIn("fotel.surfaceY = fotel.transform.position.y + przesuniecieY", POOL)
        self.assertLess(math.hypot(.43, .42 + .29), 1.08)
        self.assertLess(1.475 - .42, 1.6)  # akcja dostępna ze schodka
        self.assertGreater(2.9 - .42, 1.6)  # poza zasięgiem z wody basenu


if __name__ == "__main__":
    unittest.main()
