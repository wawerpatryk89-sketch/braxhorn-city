"""Sprawdza barwy źródłowe i UV na danych rynek.bin odczytywanych przez Unity."""

import gzip
import json
from pathlib import Path
import re
import struct
import unittest

import numpy as np

T = Path(__file__).resolve().parent
REGION = T.parents[1] / "unity-city/Assets/Editor/Claude/Region"
RYNEK = T / "rynek_bdg/gen/rynek.bin"


def dane(f):
    def liczba():
        return struct.unpack("<I", f.read(4))[0]

    def tekst():
        return f.read(liczba()).decode("utf-8")

    if f.read(4) != b"BYD2":
        raise ValueError("format rynek.bin")
    materialy = json.loads(tekst())["materialy"]

    def siatki():
        for _ in range(liczba()):
            g, m = tekst(), tekst()
            nv, ni = liczba(), liczba()
            v = np.frombuffer(f.read(nv * 56), "<f4").reshape(-1, 14)
            i = np.frombuffer(f.read(ni * 4), "<u4").reshape(-1, 3)
            yield g, m, v, i

    return materialy, siatki()


class Kamienice(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.kod = (REGION / "BraxR1Kamienice.cs").read_text(encoding="utf-8")
        cls.barwy = {n: list(map(int, (r, g, b))) for n, r, g, b in re.findall(
            r'"(\w+)", new Color32\((\d+), (\d+), (\d+), 255\)', cls.kod)}
        cls.poziome = set(re.findall(r'"(\w+)"', cls.kod.split("HashSet<string> Poziome")[1].split("};")[0]))

    def test_barwy_wg_palety_przed_wyborem_skanu(self):
        from osiedle_bdg import paleta
        with gzip.open(RYNEK) as f:
            materialy, _ = dane(f)
        skany = {s for zestaw in paleta.TYNKI_SKANY.values() for s in zestaw}
        tynki = {m for m, d in materialy.items()
                 if m.startswith(paleta.RYNEK_ELEWACJE + ("sp_", "gb_")) and m in paleta._KOL0
                 and d.get("tex") in skany and d.get("szorst", 0) >= .8 and m != "mo_lodziarnia_sufit"
                 and not any(d.get(k) for k in ("brud_uv2", "nakl", "alfa", "okno", "emisja", "przezr", "metal"))}
        oczekiwane = {n: paleta._KOL0[n] for n in tynki}
        for n in ("pz_bialy_urz", "pz_krem", "pz_krem_bon", "pz_skrzydlo"):
            self.assertEqual(materialy[n]["tex"], "white_rough_plaster")
            self.assertEqual(materialy[n]["kol"], paleta.P[n]["kol"])
            oczekiwane[n] = materialy[n]["kol"]
        self.assertEqual(self.barwy, oczekiwane)
        self.assertEqual(self.barwy["pz_bialy_urz"], [210, 208, 200])
        self.assertEqual(self.barwy["pz_krem_bon"], [199, 197, 189])
        self.assertEqual(self.barwy["k_rozowy"], [222, 172, 160])
        self.assertEqual(self.barwy["k_bialy"], [236, 232, 222])
        self.assertEqual(len({tuple(self.barwy[n]) for n in
                              ("k_zolty", "k_jasnozolty", "k_ochra", "k_kremowy2", "k_rozowy")}), 5)
        self.assertNotIn("tynk_plamy", self.kod)

    def test_krzywa_i_zgodnosc_skanow(self):
        from osiedle_bdg import paleta
        with gzip.open(RYNEK) as f:
            materialy, _ = dane(f)
        kod = (REGION / "BraxR1Barwa.cs").read_text(encoding="utf-8")
        srednie = {n: list(map(float, (r, g, b))) for n, r, g, b in re.findall(
            r'"(\w+)", new Color\(([.0-9]+)f, ([.0-9]+)f, ([.0-9]+)f\)', kod)}
        tekstury = (T / "fetch_region.py").read_text(encoding="utf-8")
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        skany_importera = importer.split("HashSet<string> TynkiOsiedla")[1].split("};")[0]
        self.assertIn("BraxR1Barwa.Ustaw(mt, d.tex, kolorTynku)", importer)
        for n in self.barwy:
            m = materialy[n]
            t = m["tex"]
            self.assertIn('"' + t + '"', skany_importera)
            self.assertIn('"' + t + '"', tekstury)
            self.assertEqual(srednie[t], list(paleta.SREDNIE[t]))
            self.assertGreaterEqual(m["szorst"], .8)
            self.assertLess(m.get("metal", 0), .05)
        def linear(x):
            return np.where(x <= .04045, x / 12.92, ((x + .055) / 1.055) ** 2.4)
        z = linear(np.array([srednie[materialy[n]["tex"]] for n in self.barwy]))
        cel = linear(np.array(list(self.barwy.values())) / 255)
        b = z * (1 - cel) / ((1 - z) * cel)
        self.assertTrue(np.allclose(z / (z + b * (1 - z)), cel))
        # Sprawdź też zakres wartości i zachowanie kontrastu dla half na telefonie.
        a = np.linspace(0, 1, 256, dtype=np.float16)[:, None, None]
        po = a / (a + b.astype(np.float16) * (1 - a))
        self.assertTrue(np.isfinite(po).all() and np.min(po) == 0 and np.max(po) == 1)
        self.assertTrue(np.all(np.diff(po.astype(np.float32), axis=0) >= -.001))

    def test_import_i_wylaczenie_nawierzchni(self):
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn("BraxR1Kamienice.Kolor(", importer)
        self.assertIn("BraxR1Kamienice.NaprawUV(", importer)
        self.assertIn('grupa.StartsWith("teren", StringComparison.Ordinal)', self.kod)
        self.assertIn("uv[k] = new Vector2(v[k].x, v[k].z)", self.kod)
        self.assertIn("n[k].y < 0f ? 1f : -1f", self.kod)

    def test_orientacja_reliefu_na_tynkach(self):
        importer = (REGION / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        kod = (REGION / "BraxR1StyczneOsiedla.cs").read_text(encoding="utf-8")
        wywolanie = importer.rindex("BraxR1StyczneOsiedla.Popraw(")
        warunek = importer[wywolanie-260:wywolanie]
        self.assertIn('przedrostek == "rynek"', warunek)
        self.assertIn('!g.StartsWith("teren"', warunek)
        self.assertIn('!ReferenceEquals(uv, uv2)', warunek)
        self.assertLess(importer.index("BraxR1Kamienice.NaprawUV("), wywolanie)
        prog = float(re.search(r"Vector3.Dot\(u, stara\) < ([.\d]+)f", kod).group(1))
        def dot(x, y):
            return (x * y).sum(axis=1)
        zbadane = odwrocone = 0
        with gzip.open(RYNEK) as f:
            _, siatki = dane(f)
            for g, m, v, i in siatki:
                if m not in self.barwy or not len(i):
                    continue
                # Test na metrach z BYD2. Kierunek pochodnej nie zależy od skali K
                # ani od przesunięcia do pozycji świata. Zdegenerowane UV bada osobny test.
                a, b, c = v[i.T].astype(float)
                p, q = (b - a)[:, :3], (c - a)[:, :3]
                s, t = (b - a)[:, 10:12], (c - a)[:, 10:12]
                det = s[:, 0]*t[:, 1] - s[:, 1]*t[:, 0]
                strona = dot(np.cross(p, q), a[:, 3:6])
                ok = (abs(det) > 1e-7) & (abs(strona) > 1e-7)
                w = np.sign(strona * det)
                self.assertFalse(np.intersect1d(i[ok & (w > 0)], i[ok & (w < 0)]).size, (g, m))
                odwrocone += int(np.sum(ok & (a[:, 9] != w)))
                zbadane += int(ok.sum())
                du = (p*t[:, 1:2] - q*s[:, 1:2]) / np.where(ok, det, 1)[:, None]
                # Niezależny kierunek rosnącego V, bez dzielenia przez małą wartość.
                dv = (q*s[:, 0:1] - p*t[:, 0:1]) * np.sign(det[:, None])
                n = v[:, 3:6]
                nowa = np.zeros_like(n, dtype=float)
                for k in range(3):
                    np.add.at(nowa, i[ok, k], du[ok])
                nowa -= n * dot(nowa, n)[:, None]
                nowa /= np.maximum(np.linalg.norm(nowa, axis=1), 1e-8)[:, None]
                zgodne = dot(nowa, v[:, 6:9]) >= prog
                nowa[zgodne] = v[zgodne, 6:9]
                bitangenta = np.cross(n, nowa)
                for k in range(3):
                    self.assertTrue((dot(bitangenta[i[:, k]], dv)[ok] * w[ok] > 0).all(), (g, m))
        self.assertGreater(zbadane, 260000)
        self.assertGreater(odwrocone, 80000)

    def test_uv0_bez_zmiany_innych_scian(self):
        zbadane, poprawione = set(), {}
        with gzip.open(RYNEK) as f:
            materialy, siatki = dane(f)
            for g, m, v, i in siatki:
                if g.startswith(("teren", "dluga64#", "dluga66#", "dluga70#", "dluga72#",
                                 "dluga74#", "dluga76#", "podwale15#")):
                    self.assertNotIn(m, self.barwy)
                    if g.startswith("teren"):
                        continue
                if m not in self.poziome or not len(i):
                    continue
                # Te same osie i współrzędne co w Wczytaj przed zapisaniem siatki.
                p = v[:, :3] * np.float32(2.33 / 1.8) + np.array([-328.5, 0, 1481.35], np.float32)
                tri = p[i]
                pole2 = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])[:, 1]
                wadliwe = ((np.min(np.abs(v[i, 4]), axis=1) >= .999)
                           & (np.ptp(v[i, 11], axis=1) == 0) & (np.ptp(tri[:, :, 1], axis=1) < .0001)
                           & (np.abs(pole2) > .000001))
                if not wadliwe.any():
                    continue
                self.assertFalse(any(materialy[m].get(k) for k in ("okno", "brud_uv2", "alfa", "nakl")))
                self.assertFalse(np.intersect1d(i[wadliwe], i[~wadliwe]).size, (g, m))
                nowe = tri[wadliwe][:, :, [0, 2]]
                ab, ac = nowe[:, 1] - nowe[:, 0], nowe[:, 2] - nowe[:, 0]
                self.assertTrue((np.abs(ab[:, 0] * ac[:, 1] - ab[:, 1] * ac[:, 0]) > .000001).all())
                zbadane.add(m)
                poprawione[g, m] = int(wadliwe.sum())
        self.assertEqual(zbadane, self.poziome)
        self.assertEqual(sum(poprawione.values()), 306)
        for m in ("pt_kamien", "pl_granit_jasny"):
            self.assertEqual(poprawione["plac_teatralny_savoy#0", m], 18)


if __name__ == "__main__":
    unittest.main()
