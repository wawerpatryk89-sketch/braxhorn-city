"""Sprawdza wymiary z siatek BYD2, granice wystawy i zasięg zmian w C#. Nie uruchamia Unity."""
import gzip
import json
import math
from pathlib import Path
import re
import struct
import unittest

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Claude"
BDG = (ED / "Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
SKLEP = (ED / "Region/BraxSupermarket.cs").read_text(encoding="utf-8")
WNETRZA = (ED / "Region/BraxSupermarketWnetrza.cs").read_text(encoding="utf-8")
TOWAR = (ED / "Region/BraxSklepyTowar.cs").read_text(encoding="utf-8")
PBR = {"mk_sciana": (26, 0), "biuro_sciana": (14, 0), "market_bialy": (4, 4),
       "lastryko": (6, 0), "polka_biala": (564, 0), "polka_biala_front": (168, 0),
       "rtv_panel": (146, 0), "rtv_podloga": (2, 0)}


def siatki():
    szukane = PBR.keys() | {"apteka_krzyz", "mk_oprawa"}
    wynik, trojkaty = {}, {}
    with gzip.open(ROOT / "unity-tools/claude/osiedle_bdg/gen/osiedle.bin", "rb") as f:
        def liczba():
            return struct.unpack("<i", f.read(4))[0]
        if f.read(4) != b"BYD2":
            raise ValueError("Nagłówek siatek")
        paleta = json.loads(f.read(liczba()))["materialy"]
        for _ in range(liczba()):
            g, m = (f.read(liczba()).decode() for _ in range(2))
            nv, ni = liczba(), liczba()
            if g == "o1#0" and m in szukane:
                wynik[m] = list(struct.iter_unpack("<14f", f.read(nv * 56)))
                trojkaty[m] = list(struct.iter_unpack("<3I", f.read(ni * 4)))
                if wynik.keys() == szukane:
                    return wynik, trojkaty, paleta
            else:
                f.seek(56 * nv + 4 * ni, 1)
    raise ValueError(szukane - wynik.keys())


class Market(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.v, cls.tri, cls.paleta = siatki()
        cls.m = {k: [v[:3] for v in vs] for k, vs in cls.v.items()}

    def podzial(self, material):
        fx, fz = map(float, re.search(r"SklepFront = new Vector3\(([-.\d]+)f, .*?, ([-.\d]+)f", BDG).groups())
        zx, zz = map(float, re.search(r"PunktZerowy = new Vector2\(([-.\d]+)f, ([-.\d]+)f", BDG).groups())
        yaw = math.radians(float(re.search(r"SklepYaw = ([.\d]+)f", BDG)[1]))
        c, s = math.cos(yaw), math.sin(yaw)
        lokalne, typ = [], []
        for x, y, z, _, ny, *_ in self.v[material]:
            x += (zx - fx) / 1.294
            z += (zz - fz) / 1.294
            u, d = x*c - z*s, z*c + x*s + 4.8
            lokalne.append((u, y, d))
            if not (-2.05 <= u <= 9.4 and 1.15 <= d <= 36.1 and 0 <= y <= 3.9):
                typ.append(0)
            elif material == "market_bialy":
                sufit = 2 if abs(y - 3.4) < .01 else int(abs(y - 3.85) < .01)
                typ.append(sufit if ny <= -.99 else 0)
            elif material == "lastryko":
                typ.append(int(ny >= .99 and abs(y - .145) <= .01))
            else:
                typ.append(1)
        grupy = [[], [], []]
        for a, b, c in self.tri[material]:
            cel = typ[a] if typ[a] == typ[b] == typ[c] else 0
            grupy[cel].append((a, b, c))
        return grupy, lokalne

    def test_podzial_nie_dotyka_elewacji_biur_ani_schodow(self):
        for material, oczekiwane in PBR.items():
            with self.subTest(material=material):
                grupy, _ = self.podzial(material)
                self.assertEqual(tuple(map(len, grupy[1:])), oczekiwane)
                self.assertCountEqual(sum(grupy, []), self.tri[material])
                wierzcholki = [{v for t in g for v in t} for g in grupy]
                self.assertTrue(wierzcholki[0].isdisjoint(wierzcholki[1] | wierzcholki[2]))
                self.assertTrue(wierzcholki[1].isdisjoint(wierzcholki[2]))
                if material in ("market_bialy", "biuro_sciana", "lastryko"):
                    self.assertGreater(len(grupy[0]), 0)

    def test_wspolne_uv_na_progu_i_powierzchnia_sufitow(self):
        for material, znak in (("lastryko", -1), ("market_bialy", 1)):
            grupy, lokalne = self.podzial(material)
            prog, pole = {}, [0., 0.]
            for k, grupa in enumerate(grupy[1:]):
                for tri in grupa:
                    u = [(lokalne[i][0], znak*lokalne[i][2]) for i in tri]
                    pole[k] += abs((u[1][0]-u[0][0])*(u[2][1]-u[0][1]) -
                                   (u[2][0]-u[0][0])*(u[1][1]-u[0][1])) * .5
                    for i, a in zip(tri, u):
                        if abs(lokalne[i][2]-4.8) < .01:
                            prog.setdefault(a, set()).add(self.v[material][i][11])
                    self.assertAlmostEqual(math.dist(u[0], u[1]),
                                           math.dist(self.m[material][tri[0]], self.m[material][tri[1]]), places=4)
            self.assertEqual(len(prog), 2)
            self.assertTrue(all(max(stare)-min(stare) > 3.5 for stare in prog.values()))
            if material == "market_bialy":
                self.assertAlmostEqual(pole[0], 3.76 * (36 - 1.22), delta=.005)
                self.assertAlmostEqual(pole[1], 7.37 * (7.8 + 14.6), delta=.005)

    def test_pelne_skany_i_odrebne_materialy_sufitow(self):
        sam_sklep = WNETRZA.split("static Material SkanPasazu(")[1].split("sealed class Zabudowa")[0]
        self.assertEqual(set(re.findall(r'case "(\w+)":', sam_sklep)), set(PBR))
        miejsce = BDG.split("var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;")[1][:500]
        self.assertIn('przedrostek == "osiedle"', miejsce)
        self.assertIn('g == "o1#0"', miejsce)
        self.assertIn("BraxSupermarket.WykonczPowierzchnie(mn, mesh, mr,", miejsce)
        self.assertLess(sam_sklep.index("BraxR1Barwa.Ustaw(mat, skan, barwa);"),
                        sam_sklep.index("if (kasetony) BraxR1Wykonczenia.Kasetony(mat);"))
        self.assertIn("mesh.SetTriangles(trojkaty, materialy.Count, false)", sam_sklep)
        self.assertIn("mr.sharedMaterials = materialy.ToArray()", sam_sklep)
        self.assertIn("uv[i] = new Vector2(p.x, znak * p.z) * K", sam_sklep)
        wymaga = WNETRZA.split("static Material PelnySkanSklepu(")[1].split("static Material MaterialSklepu(")[0]
        self.assertEqual(set(re.findall(r'!mat.GetTexture\("(\w+)"\)', wymaga)), {"_MainTex", "_BumpMap", "_ARM"})
        pobieranie = (ROOT / "unity-tools/claude/fetch_region.py").read_text(encoding="utf-8")
        for skany in re.findall(r"out skan, (.*)\);", sam_sklep):
            for skan in re.findall(r'"(\w+)"', skany):
                self.assertIn('"' + skan + '"', pobieranie)
        for klucz in PBR:
            self.assertEqual(len(self.paleta[klucz]["kol"]), 3)
            self.assertFalse(self.paleta[klucz].get("nakl"))

    def test_wysokosci_i_krzyz(self):
        kod = re.search(r"PasazAptekaPolki = \{([^}]+)", SKLEP)[1]
        poziomy = [float(n) for n in re.findall(r"([.\d]+)f", kod)]
        wierzchy = {round(y, 3) for _, y, _ in self.m["polka_biala"]}
        self.assertEqual(len(poziomy), 5)
        self.assertTrue(set(poziomy[1:]) <= wierzchy)
        gora = float(re.search(r": ([.\d]+)f - PasazAptekaPolki\[j\]", SKLEP)[1])
        self.assertLess(gora + .004 / 1.294, min(y for _, y, _ in self.m["apteka_krzyz"]))
        self.assertIn("2f * bb.size.y * skala + .005f * K <= maxWys", TOWAR)

    def test_serie_mieszcza_sie_w_modulach(self):
        serie = re.findall(r'"sk:lek_(\d+)\*(\d)"', TOWAR.split('"apteka" =>')[1].split('}')[0])
        self.assertEqual(len(serie), 24)
        przedzialy = re.findall(r"Mathf.Lerp\(([.\d]+)f, ([.\d]+)f, wariant\)", TOWAR.split("float szer = n >= 4 ?")[1].split(";")[0])
        self.assertEqual(len(przedzialy), 2)
        for numer, liczba in serie:
            n = int(liczba)
            lo, hi = map(float, przedzialy[int(n < 4)])
            szer = lo + (hi - lo) * ((int(numer)*7) % 11) / 10
            self.assertLess(n*szer + (n-1)*.01/1.294, (13-5.2-.6)/7-.08)

    def test_okladzina_przed_sciana_i_poza_portalem(self):
        fx, fz = map(float, re.search(r"SklepFront = new Vector3\(([-.\d]+)f, .*?, ([-.\d]+)f", BDG).groups())
        yaw = math.radians(float(re.search(r"SklepYaw = ([.\d]+)f", BDG)[1]))
        u = [(x + (-145.9-fx)/1.294)*math.cos(yaw) - (z + (508.8-fz)/1.294)*math.sin(yaw)
             for x, _, z in self.m["mk_sciana"]]
        sciana = max(x for x in u if x < 0)
        front = float(re.search(r"s.Plyta\(tynk,.*?,d,([-.\d]+)f", WNETRZA)[1])
        self.assertGreater(front-sciana, .025)
        self.assertLess(front-sciana, .06)
        portal = re.search(r"HalaOsiedleBokZ0 = ([.\d]+)f, HalaOsiedleBokZ1 = ([.\d]+)f", SKLEP)
        for a, b in re.findall(r"new Vector2\(([.\d]+)f,([.\d]+)f\)", WNETRZA):
            self.assertTrue(float(b) < 4.8 + float(portal[1]) or float(a) > 4.8 + float(portal[2]))

    def test_ochrona_materialow_tylko_dla_marketu(self):
        kod = (ED / "BraxClaudeBezSwiecenia.cs").read_text(encoding="utf-8")
        self.assertIn('label == "miasto" && KloszMarketuR1(r, m)', kod)
        self.assertIn('r.name == "o1#0 [mk_oprawa]"', kod)
        self.assertIn('r.name == "Supermarket 1: oprawy LED"', kod)
        self.assertIn("barwa.maxColorComponent > .45f", kod)
        self.assertEqual(SKLEP.count("marketR1: true"), 2)
        self.assertIn("if (bok && s == sP)", SKLEP)


if __name__ == "__main__":
    unittest.main()
