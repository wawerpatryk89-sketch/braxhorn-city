"""Kontrakt importera i sprawdzenie rozwinięcia UV na geometrii stadionu BYD2."""
from osiedle_bdg.warstwa_stadionu import otworz_byd2
import math
from pathlib import Path
import struct
import unittest

ROOT = Path(__file__).resolve().parents[2]
EDITOR = ROOT / "unity-city/Assets/Editor/Claude/Region"
BIN = ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle.bin"


def wybrane():
    wynik = {}
    with otworz_byd2(BIN, "rb") as f:
        def liczba():
            return struct.unpack("<i", f.read(4))[0]
        if f.read(4) != b"BYD2":
            raise ValueError("format")
        f.read(liczba())
        for _ in range(liczba()):
            g, m = (f.read(liczba()).decode() for _ in range(2))
            nv, ni = liczba(), liczba()
            if g == "stadion#0" and m in ("st_dach", "st_dach_spod", "st_hol", "st_front_szary"):
                wynik[m] = list(struct.iter_unpack("<14f", f.read(nv*56)))
                idx = struct.unpack(f"<{ni}I", f.read(ni*4))
                if idx != tuple(i+j for i in range(0, nv, 4) for j in (0, 1, 2, 0, 2, 3)):
                    raise ValueError(m)
            else:
                f.seek(nv*56 + ni*4, 1)
    return wynik


def osie(p):
    x, z = p[0] + 631.857, p[2] - 199.947
    return .999172*x + .040682*z, .040682*x - .999172*z


class StadionUV(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.siatki = wybrane()

    def test_import_uv0_przed_stycznymi(self):
        src = (EDITOR / "BraxBydgoszcz.cs").read_text(encoding="utf8")
        k = src.index("BraxR1StadionUV.Popraw(")
        self.assertLess(src.index("var idx = new int[ni]"), k)
        self.assertLess(k, src.index("mesh.uv = uv", k))
        self.assertLess(k, src.index("BraxR1StyczneOsiedla.Popraw(", k))
        uv = (EDITOR / "BraxR1StadionUV.cs").read_text(encoding="utf8")
        self.assertIn('StartsWith("stadion#"', uv)
        for m in (*self.siatki, "st_park_sciana", "st_pawilon", "st_tynk_klub", "st_beton_trybuny", "st_schody"):
            self.assertIn('case "' + m + '"', uv)
        for m in ("st_szklo", "st_zuzel", "st_szyld_klub", "st_tasma"):
            self.assertNotIn('case "' + m + '"', uv)

    def test_luk_dachu_ciaglosc_i_skala_zeber(self):
        for m in ("st_dach", "st_dach_spod"):
            v = self.siatki[m]
            w, s = zip(*(osie(p) for p in v))
            y = [p[1] + .06*u for p, u in zip(v, w)]
            k = 8*(max(y)-min(y))/(max(s)-min(s))**2
            self.assertGreater(k, 0)
            polowa = (max(s)+min(s))/2
            uv = []
            for u, t in zip(w, s):
                x = t - polowa
                luk = .5*(x*math.hypot(1, k*x) + math.asinh(k*x)/k)
                uv.append(((-1 if m.endswith("_spod") else 1)*u*math.hypot(1, .06), luk))
            krawedzie = {}
            wspolne = 0
            for i in range(0, len(v), 4):
                for j in range(4):
                    a, b = i+j, i+(j+1)%4
                    self.assertAlmostEqual(math.dist(uv[a], uv[b]), math.dist(v[a][:3], v[b][:3]), delta=.001)
                    if v[a][:3] > v[b][:3]:
                        a, b = b, a
                    klucz = v[a][:3], v[b][:3]
                    if klucz in krawedzie:
                        self.assertEqual(krawedzie[klucz], (uv[a], uv[b]))
                        wspolne += 1
                    krawedzie[klucz] = uv[a], uv[b]
            self.assertGreater(wspolne, 500)

    def test_fugi_placu_i_obu_dojsc(self):
        v = self.siatki["st_hol"]
        plyty = []
        for i in range(0, len(v), 4):
            if v[i][1] < .09:
                continue
            w,x = zip(*(osie(p) for p in v[i:i+4]))
            plyty.append((min(w),max(w),min(x),max(x)))
        brama,plac,a,b,c,d,lewa,prawa=plyty
        self.assertAlmostEqual(lewa[2],a[3],delta=.001)
        self.assertAlmostEqual(prawa[3],c[2],delta=.001)
        for x in (lewa,prawa):
            self.assertAlmostEqual(x[1]-x[0],5.6,delta=.001)
        for x,y in ((brama,plac),(plac,a),(plac,c),(a,b),(c,d)):
            self.assertAlmostEqual(x[1], y[0], delta=.001)
            self.assertGreater(min(x[3],y[3])-max(x[2],y[2]),2.79)
        for k in (a,b,c,d):
            self.assertAlmostEqual(k[3]-k[2],2.8,delta=.001)

    def test_front_luku_kolejne_pionowe_panele(self):
        v = self.siatki["st_front_szary"]
        poprzedni = None
        styki = 0
        for i in range(0, len(v), 4):
            a, b, c, d = [osie(p) for p in v[i:i+4]]
            self.assertGreater(math.dist(a, c), .01)
            self.assertTrue((a == b and c == d) or (a == d and b == c))
            if poprzedni is not None and math.dist(poprzedni, a) < .03/1.294:
                styki += 1
            poprzedni = c
        self.assertGreater(styki, 80)


if __name__ == "__main__":
    unittest.main()
