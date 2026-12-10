"""MIASTO R1 — napis na balkonie DJ (Stary Rynek) ma być widać w grze.

8.12.2026, 22:46–22:49 właściciel: „Na balkonie, na Starym Rynku. Brak napisu, miał być napis.” / „w grze się ten nie pokazuje
ten napis, o to chodzi, nie wiem dlaczego.”

Przyczyny (policzone z rynek.bin i z kodu, bez zgadywania):
1. cały balkon (płyta, balustrada, baner, konsoleta) to grupa „wyposazenie_balkon_dj” o wymiarze 3,14 m — w BraxBydgoszcz.Zasiegi
   szła jako „drobne” (próg LOD 0,035) i znikała w całości 86 m × lodBias od kamery (NISKA 60 m, ŚREDNIA 108 m); BraxZasiegDrobnych
   tego nie wydłużał, bo promień w górę ze środka grupy trafia w gzyms kamienicy (balkon uznany za wnętrze);
2. baner miał 2,30 × 0,66 m, dolny wiersz 7,6 cm — z placu na telefonie 2 piksele;
3. tekstura napisu jest strumieniowana jak tynk (bez pierwszeństwa), choć leży na UV2.
"""
import gzip
import json
import math
import re
import struct
import sys
import tempfile
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path.insert(0, str(T / "osiedle_bdg")); sys.path.insert(0, str(T / "rynek_bdg"))


def czytaj_bin(sciezka, chce):
    d = gzip.open(sciezka, "rb").read()
    assert d[:4] == b"BYD2"
    n, = struct.unpack_from("<i", d, 4); o = 8
    nag = json.loads(d[o:o + n].decode("utf-8")); o += n
    ns, = struct.unpack_from("<i", d, o); o += 4
    wyn = []
    for _ in range(ns):
        nazwy = []
        for _k in range(2):
            l, = struct.unpack_from("<i", d, o); o += 4
            nazwy.append(d[o:o + l].decode("utf-8")); o += l
        nv, ni = struct.unpack_from("<ii", d, o); o += 8
        a = np.frombuffer(d, "<f4", nv * 14, o).reshape(nv, 14); o += nv * 56
        idx = np.frombuffer(d, "<u4", ni, o); o += ni * 4
        if chce(*nazwy): wyn.append((nazwy[0], nazwy[1], a.copy(), idx.copy()))
    return nag, wyn


class BalkonNapis(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.nag, cls.siatki = czytaj_bin(T / "rynek_bdg/gen/rynek.bin", lambda g, m: g.split("#")[0] == "wyposazenie_balkon_dj")
        cls.cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")

    def _siatka(self, mat):
        s = [x for x in self.siatki if x[1] == mat]
        self.assertEqual(len(s), 1, mat)
        return s[0][2], s[0][3]

    def test_baner_na_cala_balustrade(self):
        import balkon_dj
        self.assertEqual((balkon_dj.BANER_W, balkon_dj.BANER_H), (2.5, .9))
        a, idx = self._siatka("dj_baner")
        self.assertEqual(len(a), 4)
        v = a[:, :3]
        self.assertAlmostEqual(float(v[:, 1].max() - v[:, 1].min()), .9, places=2)
        szer = float(np.linalg.norm((v.max(0) - v.min(0))[[0, 2]]))
        self.assertAlmostEqual(szer, 2.5, places=2)
        # napis na UV2 rozpięty na całym polu; +u w prawo dla patrzącego z placu (układ gry lewoskrętny: prawo = UP × przód)
        uv2 = a[:, 12:14]
        self.assertEqual(sorted(map(tuple, np.round(uv2, 3).tolist())), [(0, 0), (0, 1), (1, 0), (1, 1)])
        n = a[0, 3:6]; srodek_rynku = np.array([-180., 0., -265.])
        do_placu = srodek_rynku - v.mean(0); do_placu[1] = 0
        self.assertGreater(float(n @ do_placu), 0, "baner patrzy na plac")
        przod = -n; prawo = np.cross([0, 1, 0], przod)
        u0 = v[np.argmin(uv2[:, 0] + uv2[:, 1])]; u1 = v[np.argmax(uv2[:, 0] - uv2[:, 1])]
        self.assertGreater(float((u1 - u0) @ prawo), 0, "napis nie w lustrze")
        # trójkąty przodem do placu (jak w grze: normalna = (v1−v0)×(v2−v0))
        t = idx.reshape(-1, 3)
        for i0, i1, i2 in t:
            self.assertGreater(float(np.cross(v[i1] - v[i0], v[i2] - v[i0]) @ n), 0)

    def test_baner_przed_plotnem_i_balustrada(self):
        b, _ = self._siatka("dj_baner"); p, _ = self._siatka("dj_plotno")
        n = b[0, 3:6]
        self.assertGreater(float((b[:, :3].mean(0) - p[:, :3].mean(0)) @ n), .003)      # baner bliżej placu niż gładki tył
        bal = np.vstack([x[2][:, :3] for x in self.siatki if x[1] == "balustrada_kuta"])
        self.assertGreater(float(b[:, :3].mean(0) @ n), float((bal @ n).max()) + .02)   # i przed balustradą

    def test_obraz_banera_czytelny(self):
        import tekstury_32a as TX
        from PIL import Image
        with tempfile.TemporaryDirectory() as d:
            h1, h2 = TX.baner_dj(Path(d))
            nowy = Image.open(Path(d) / "dj_baner.png").convert("L")
        gra = Image.open(R / "unity-city/Assets/Source/Claude/Bydgoszcz/dj_baner.png")
        self.assertEqual(gra.size, nowy.size)
        self.assertEqual(gra.mode, "RGB")                                               # bez alfy: napis wypieczony na płótnie
        self.assertAlmostEqual(gra.size[0] / gra.size[1], 2.5 / .9, delta=.02)           # ta sama proporcja co pole w siatce
        self.assertLess(float(np.abs(np.asarray(gra.convert("L"), float) - np.asarray(nowy, float)).mean()), 1.0)   # plik w grze = generator
        # litery: górny wiersz co najmniej 22 cm, dolny co najmniej 14 cm (stary baner: 21 i 7,6 cm)
        self.assertGreaterEqual(h1 * .9, .22); self.assertGreaterEqual(h2 * .9, .14)
        a = np.asarray(gra.convert("L"), float)
        ciemne = (a < 70).mean()
        self.assertTrue(.12 < ciemne < .45, ciemne)                                      # druk jest, ale to nie czarna plama
        # oba wiersze sięgają od lewego do prawego marginesu (pełna szerokość)
        H, W = a.shape
        for y0, y1 in ((int(H * .12), int(H * .54)), (int(H * .63), int(H * .88))):
            kol = np.where((a[y0:y1] < 70).any(0))[0]
            self.assertLess(kol.min(), W * .08); self.assertGreater(kol.max(), W * .92)

    def test_balkon_widac_jak_kamienice(self):
        cs = self.cs
        self.assertIn('internal static bool JakBudynek(string grupa, bool maNapis) => maNapis || grupa.StartsWith("wyposazenie_balkon");', cs)
        self.assertIn("Zasiegi(root, napisy)", cs)
        self.assertIn("if (mat && d != null && !string.IsNullOrEmpty(d.nakl)) napisy.Add(mat);", cs)
        self.assertRegex(cs, r'bool drobne = \(g\.name\.StartsWith\("wyposazenie"\) \|\| g\.name\.StartsWith\("budki"\) \|\| g\.name\.StartsWith\("zielen"\)\) && !JakBudynek\(g\.name, maNapis\);')
        m = re.search(r"new LOD\(drobne \? ([\d.]+)f : ([\d.]+)f, rs\)", cs)
        self.assertIsNotNone(m)
        prog_drobne, prog_budynek = float(m.group(1)), float(m.group(2))
        # ta sama grupa co w grze: wymiar (największy bok pudła) i odległość znikania d = wymiar · lodBias / (2·tg(fov/2) · próg)
        v = np.vstack([x[2][:, :3] for x in self.siatki])
        wymiar = float((v.max(0) - v.min(0)).max())
        # 10.12: bez kolumn na statywach (zastąpione kolumnami BRAXHORN AUDIO właściciela, stawia je gra — BraxR1Glosniki): 2,9 m
        self.assertTrue(2.8 < wymiar < 3.4, wymiar)
        tan2 = 2 * math.tan(math.radians(55) / 2)
        stary = wymiar * .7 / (tan2 * prog_drobne); nowy = wymiar * .7 / (tan2 * prog_budynek)
        self.assertLess(stary, 65)                       # NISKA: balkon znikał już ok. 60 m — z połowy Rynku go nie było
        self.assertGreater(nowy, 250)                    # teraz widać z całego placu i z ulic dochodzących
        # materiał banera jest naklejką (napis) — grupa i tak idzie jak budynek, także gdyby zmieniła nazwę
        self.assertEqual(self.nag["materialy"]["dj_baner"]["nakl"], "dj_baner.png")

    def test_gzyms_nad_balkonem(self):
        """Dlaczego BraxZasiegDrobnych nie pomagał: nad środkiem grupy (promień w górę, 40 m) jest gzyms kamienicy —
        skrypt uznaje wtedy obiekt za wnętrze i zostawia próg z buildu. Stąd próg musi być dobry już w buildzie."""
        v = np.vstack([x[2][:, :3] for x in self.siatki])
        o = (v.min(0) + v.max(0)) / 2 + np.array([0, .05, 0])
        _, bud = czytaj_bin(T / "rynek_bdg/gen/rynek.bin", lambda g, m: g.startswith("pierzeja_b5") and m == "pw_bialy")
        trafienia = []
        for _, _, a, idx in bud:
            V = a[:, :3].astype(float); tr = idx.reshape(-1, 3)
            for i0, i1, i2 in tr:
                p0, e1, e2 = V[i0], V[i1] - V[i0], V[i2] - V[i0]
                nrm = np.cross(e1, e2); den = nrm[1]
                if den >= -1e-9: continue                                   # tylko przód trójkąta (jak Physics.Raycast)
                t = float(nrm @ (p0 - o)) / den
                if not 0 < t < 40: continue
                w = o + np.array([0, t, 0]) - p0
                d00, d01, d11, d20, d21 = e1 @ e1, e1 @ e2, e2 @ e2, w @ e1, w @ e2
                dd = d00 * d11 - d01 * d01
                if abs(dd) < 1e-12: continue
                b1 = (d11 * d20 - d01 * d21) / dd; b2 = (d00 * d21 - d01 * d20) / dd
                if b1 >= 0 and b2 >= 0 and b1 + b2 <= 1: trafienia.append(t)
        self.assertTrue(trafienia and min(trafienia) < 10, trafienia)

    def test_napis_ostry(self):
        cs = self.cs
        self.assertIn("internal const int PierwszenstwoNapisu = 2;", cs)
        self.assertIn('NapisOstry(m.GetTexture("_MainTex"));', cs)
        self.assertIn("imp.streamingMipmapsPriority = PierwszenstwoNapisu; imp.SaveAndReimport();", cs)
        # naklejka dalej na UV2, kafel 1:1
        self.assertIn('m.SetFloat("_MainTex_texCoord", 1f); m.SetTextureScale("_MainTex", Vector2.one);', cs)


if __name__ == "__main__":
    unittest.main()
