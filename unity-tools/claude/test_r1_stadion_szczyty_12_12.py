"""Budynek, pawilon i kratownica ze spakowanego modelu gry."""
from osiedle_bdg.warstwa_stadionu import otworz_byd2
import json
import math
from pathlib import Path
import struct
import unittest

BDG = Path(__file__).resolve().parent / "osiedle_bdg"
KROK = 56


def stadion_po_zmianach():
    siatki = {}
    with otworz_byd2(BDG/"gen/osiedle.bin", "rb") as f:
        def n():
            return struct.unpack("<I", f.read(4))[0]
        if f.read(4) != b"BYD2":
            raise ValueError("nagłówek BYD2")
        paleta = json.loads(f.read(n()))["materialy"]
        for _ in range(n()):
            g, m = f.read(n()).decode(), f.read(n()).decode()
            nv, ni = n(), n()
            if g.split("#")[0] not in ("stadion","stadion_tasma","stadion_sygnaly"):
                f.seek(nv*KROK+ni*4,1)
                continue
            if m not in paleta or (g,m) in siatki or ni%3 or not nv or not ni:
                raise ValueError((g,m))
            v, i = f.read(nv*KROK), f.read(ni*4)
            if len(v)!=nv*KROK or len(i)!=ni*4:
                raise ValueError("ucięta siatka")
            siatki[g,m] = (v,i)
        if f.read(1):
            raise ValueError("nadmiarowe dane")
    return siatki


class Szczyty(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.siatki = stadion_po_zmianach()
        cls.wynik = {m:v for (g,m),(v,i) in cls.siatki.items() if g=="stadion#0"}

    def test_integralnosc_wszystkich_siatek(self):
        opis = json.loads((BDG/"gen/osiedle_opis.json").read_bytes())["stadion"]
        self.assertEqual(sum(len(i)//12 for v,i in self.siatki.values()),opis["trojkatow"])
        for para,(v,i) in self.siatki.items():
            self.assertLess(max(x for x, in struct.iter_unpack("<I", i)),len(v)//KROK,para)
            self.assertTrue(all(math.isfinite(x) for x, in struct.iter_unpack("<f",v)),para)

    def test_od_parkingu_zwykle_okna_bez_przelotu(self):
        cx,cz,ax,az = json.loads((BDG/"gen/osiedle_punkty.json").read_bytes())["zuzel_tor"][0][:4]
        def lokalne(m):
            return [((x-cx)*ax+(z-cz)*az,-(x-cx)*az+(z-cz)*ax,y)
                    for x,y,z,*_ in struct.iter_unpack("<14f", self.wynik[m])]
        v = lokalne("st_szklo")
        okna = [v[i:i+4] for i in range(0,len(v),4) if v[i][1]<-77.]
        self.assertEqual(len(okna),28)  # 22 od parkingu i po 3 na szczytach
        for okno in okna:
            self.assertGreaterEqual(min(p[2] for p in okno),.99)
            self.assertLessEqual(max(p[2] for p in okno),6.61)
            self.assertLessEqual(max(p[0] for p in okno)-min(p[0] for p in okno),1.801)
        self.assertNotIn("st_otwor", self.wynik)
        # Dawny środek drzwi od gruntu po nadproże jest objęty murem.
        t = lokalne("st_tynk_klub")
        for y in (.2,1.1,2.1,2.6):
            self.assertTrue(any(all(abs(p[1]+88.731)<.002 for p in q) and
                min(p[0] for p in q)<2.779<max(p[0] for p in q) and
                min(p[2] for p in q)<=y<=max(p[2] for p in q)
                for q in (t[i:i+4] for i in range(0,len(t),4))))

    def test_pawilon_od_toru_i_pas_kratownicy(self):
        tor = json.loads((BDG / "gen/osiedle_punkty.json").read_text())["zuzel_tor"][0]
        cx, cz, ax, az = tor[:4]

        def lokalne(m):
            return [((x-cx)*ax + (z-cz)*az, -(x-cx)*az + (z-cz)*ax, y)
                    for x, y, z, *_ in struct.iter_unpack("<14f", self.wynik[m])]
        szyld = lokalne("st_szyld_klub")
        szklo = lokalne("st_szklo")
        front = [q for q in szklo if q[1] > -76 and q[2] > 10]
        self.assertEqual(len(front), 4 * (14 + 3))
        self.assertEqual(sum(q[0] < min(x[0] for x in szyld) for q in front), 4 * 14)
        self.assertEqual(sum(q[0] > max(x[0] for x in szyld) for q in front), 4 * 3)
        # Na całej długości czoła łuku pas dolny znajduje się 1,7 m pod górnym.
        krat = lokalne("st_kratownica")
        pas = [q for q in krat if abs(q[1] + 65.003) < .12 and
               abs(q[2] - (18 - 4.8 * ((q[0]-2.126)/39.635)**2 - .06*25.728 - 1.7)) < .14]
        self.assertGreater(len(pas), 150)
        self.assertGreater(max(q[0] for q in pas) - min(q[0] for q in pas), 75)

    def test_dwie_sciany_z_szescioma_oknami(self):
        d = json.loads((BDG / "dane/osiedle_osm_stadion.json").read_text())
        bud = next(b for b in d["budynki"] if b["osm"] == "w128527111")
        tor = json.loads((BDG / "gen/osiedle_punkty.json").read_text())["zuzel_tor"][0]
        cx, cz, ax, az = tor[:4]

        def lokalne(x, z):
            return (x-cx)*ax + (z-cz)*az, -(x-cx)*az + (z-cz)*ax
        vs, ws = zip(*(lokalne(x, z) for x, z in bud["obrys"]))
        for v, znak in ((min(vs), -1), (max(vs), 1)):
            for nazwa, cofniecie in (("st_tynk_klub", 0), ("st_szklo", .12)):
                wierzcholki = list(struct.iter_unpack("<14f", self.wynik[nazwa]))
                self.assertEqual(len(wierzcholki) * KROK, len(self.wynik[nazwa]))
                pola = []
                for i in range(0, len(wierzcholki), 4):
                    quad = wierzcholki[i:i+4]
                    punkty = [lokalne(a[0], a[2]) for a in quad]
                    if max(a[1] for a in quad) > 8.601 or any(abs(q[0] - v + znak*cofniecie) > .001 for q in punkty):
                        continue
                    self.assertGreater(min(znak * (ax*a[3] + az*a[5]) for a in quad), .999)
                    ww = [q[1] - min(ws) for q in punkty]
                    yy = [a[1] for a in quad]
                    self.assertGreaterEqual(min(ww), -.001)
                    self.assertLessEqual(max(ww), 12.001)
                    pola.append((max(ww)-min(ww)) * (max(yy)-min(yy)))
                if nazwa == "st_szklo":
                    self.assertEqual(len(pola), 3)
                    self.assertAlmostEqual(sum(pola), 3 * 1.6**2, delta=.005)
                else:
                    self.assertAlmostEqual(sum(pola), 12 * 8.6 - 3 * 1.6**2, delta=.01)


class SkladanieOsiedla(unittest.TestCase):
    def test_to_samo_osiedle_co_przed_rozdzieleniem(self):
        import hashlib
        from osiedle_bdg.warstwa_stadionu import BAZA, suma
        plik = BDG/'gen/osiedle.bin'
        if suma(plik) != BAZA:
            # Generator może w przyszłości zapisać nową kompletną dzielnicę.
            self.assertTrue(stadion_po_zmianach())
            return
        h = hashlib.sha256()
        with otworz_byd2(plik) as f:
            for b in iter(lambda: f.read(1024*1024), b''):
                h.update(b)
        self.assertEqual(h.hexdigest(), '2f7a7ee8ebd95c0bce6486d82c97f7c32f311a2c11e5575cbaa24d58e6746285')


if __name__ == "__main__":
    unittest.main()
