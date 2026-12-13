"""MIASTO R1 — Długa 76 1:1 ze zdjęcia IMG_3101 (metoda wykonawcy Miasta Mistrzów), 9.12.2026.

05:34 właściciel: „Zobacz ten żółty budynek… jakie on ma gzymsy… a u ciebie nie ma nic. To jest raz. Po drugie tekstury…
szyby… tragedia”; 05:39: „stary rynek cały, osiedle, wszystko”; 06:31 (wybór tynku na arkuszu): „Może być 3”.

Sprawdzane (liczby z pomiaru na wyprostowanym zdjęciu, opis w rynek_bdg/dluga76.py):
  • proporcje: 7 osi symetrycznie wokół środka lica, rozstaw 2,42 / 2,61 / 2,15 m; okna I p. 1,05 × 2,29, II p. 1,05 × 1,68;
    ryzalit c ± 3,97 wysunięty 0,12; szczyt do 14,05 m; gzyms koronujący do 12,40;
  • bryła z generatora: ryzalit przed licem, wierzchołek szczytu 14,05 ± 0,05, gzymsy z wysięgiem ≥ 0,3 m (przekrój, nie
    płaska listwa), naczółki nad trzema oknami II p. ryzalitu, przezroczyste szyby witryn i wnętrza za nimi, rolety II p.,
    dach bez spadków poniżej okapu, budżet trójkątów (≤ 30 tys.);
  • tynk: gładki white_stucco w barwie ze zdjęcia (196/152/81), mnożnik ≤ 1 (bez rozjaśniania skanu), mapa zabrudzeń na UV2
    (brud.py) z neutralnym brzegiem, w grze słowo _BRAX_BRUD w CityStaticPBR i pole brud_uv2 w materiale Bydgoszczy;
  • okna mieszkań z atlasem pokoi, firankami i odbiciem tej samej panoramy co niebo R1;
  • Rynek: generator stawia Długą 76 z dluga76.py zamiast ogólnej kamienicy.
"""
import json
import math
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path[:0] = [str(T), str(T / "osiedle_bdg"), str(T / "rynek_bdg")]
from repo_pliki import w_repo  # noqa: E402


def _zbuduj():
    from shapely.geometry import Polygon
    from kit import Siatka
    import dluga76 as D76
    d = json.loads((T / "rynek_bdg" / "dane" / "rynek_osm.json").read_text(encoding="utf-8"))
    P = {b["osm"]: Polygon(b["obrys"]).buffer(0) for b in d["budynki"] if b["osm"] in (D76.OSM, "w139710867")}
    S = Siatka()
    D76.zbuduj(S, P[D76.OSM], P["w139710867"])
    return S, D76._lico(Siatka(), P[D76.OSM]), D76


class Dluga76(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.S, cls.F, cls.D76 = _zbuduj()
        cls.dane = cls.S.dane()

    def _pkt(self, mat):
        c = self.dane.get(("dluga76", mat))
        self.assertIsNotNone(c, mat)
        v = np.array(c["v"]); r = v - self.F.o
        return r @ self.F.t, v[:, 1], r @ self.F.n

    def test_proporcje_z_pomiaru(self):
        D = self.D76; L = self.F.L
        self.assertAlmostEqual(L, 16.77, delta=.05)
        osie = sorted(L / 2 + o for o in D.OSIE)
        self.assertEqual(len(osie), 7)
        for a, b in zip(osie, osie[::-1]): self.assertAlmostEqual(a + b, L, delta=1e-6)        # symetria
        self.assertEqual([round(b - a, 2) for a, b in zip(osie, osie[1:])], [2.15, 2.61, 2.42, 2.42, 2.61, 2.15])
        self.assertAlmostEqual(D.OKNO_SZ, 1.05)
        self.assertAlmostEqual(D.P1[1] - D.P1[0], 2.29, delta=.01)
        self.assertAlmostEqual(D.P2[1] - D.P2[0], 1.68, delta=.01)
        self.assertEqual((D.RYZ, D.RYZ_W, D.SZCZYT, D.H_SCIANY), (3.97, .12, 14.05, 12.40))
        self.assertEqual(D.SKLEPY, {"A": (0.55, 4.58), "B": (5.49, 9.31), "C": (10.35, 16.11)})

    def test_ryzalit_i_szczyt(self):
        u, v, w = self._pkt("d76_tynk")
        c = self.F.L / 2
        ryz = (np.abs(u - c) < 3.9) & (v > 5) & (v < 12) & (np.abs(w - .12) < .005)
        self.assertGreater(int(ryz.sum()), 20, "lico ryzalitu 0,12 m przed ścianą")
        szczyt = v[(np.abs(u - c) < .3)].max()
        self.assertAlmostEqual(szczyt, 14.05, delta=.05)

    def test_gzymsy_z_przekroju(self):
        u, v, w = self._pkt("d76_tynk")
        kor = (v > 12.2) & (v < 12.42) & (u > -1.0) & (u < 4.5)
        self.assertGreater(w[kor].max(), .34, "gzyms koronujący wysunięty jak na zdjęciu (przekrój z płytą okapu)")
        nad = (v > 7.14) & (v < 7.36) & (u > .4) & (u < 2.2)
        self.assertGreater(w[nad].max(), .1, "gzymsy nadokienne I p. na konsolach")
        us, vs, ws = self._pkt("d76_sztukateria")
        for o in (-2.42, 0.0, 2.42):                                       # naczółki nad oknami II p. w ryzalicie
            sel = (np.abs(us - (self.F.L / 2 + o)) < .1) & (vs > 10.9) & (vs < 11.2)
            self.assertTrue(sel.any(), f"naczółek nad osią {o}")

    def test_szyby_wnetrza_rolety(self):
        self.assertNotIn(("dluga76", "d76_roleta"), self.dane, "11:10: okna jak w Mieście Mistrzów — bez rolet ze zdjęcia")
        for m in ("d76_szyba", "d76_wn_posadzka", "d76_wn_sufit", "d76_stolek_zolty", "d76_stolek_czerwony",
                  "d76_lampa", "d76_blat", "d76_szyld_atm", "d76_szyld_asia", "okno"):
            self.assertIn(("dluga76", m), self.dane, m)
        u, v, w = self._pkt("d76_wn_posadzka")
        self.assertLess(w.min(), -5.0, "lokal ma głębokość (posadzka 5–6 m w głąb)")

    def test_dach_bez_spadkow(self):
        u, v, w = self._pkt("d76_dach")
        self.assertGreater(v.min(), 11.2, "połać nie schodzi w dół przez skrzydło (obrys wklęsły — części osobno)")
        self.assertLess(v.max(), 18.0)

    def test_budzet_trojkatow(self):
        n = sum(len(c["i"]) // 3 for (g, m), c in self.dane.items() if g == "dluga76")
        self.assertLess(n, 30000, n)
        self.assertGreater(n, 15000, "detal (gzymsy, ornament, stolarka) — nie gołe pudełko")

    def test_tynk_i_zabrudzenia(self):
        import paleta as PL
        p = PL.P["d76_tynk"]
        self.assertEqual((p["tex"], p["kol"], p["brud_uv2"]), ("white_stucco", [196, 152, 81], "d76_brud.png"))
        for k, v_ in PL.P.items():
            if k.startswith("d76_") and v_.get("tex"): self.assertLessEqual(max(v_["tint"]), 1.0, k)
        png = R / "unity-city/Assets/Source/Claude/Bydgoszcz/d76_brud.png"
        self.assertTrue(w_repo(png))
        if png.is_file():
            from PIL import Image
            a = np.asarray(Image.open(png).convert("RGB"), float) / 255
            self.assertEqual(a.shape[:2], (1024, 1024))
            self.assertTrue((a[:5] > .99).all() and (a[:, :5] > .99).all(), "brzeg neutralny (gzymsy bez UV2 nie ciemnieją)")
            self.assertLess(a.min(), .85, "zacieki widoczne")
        for nm in ("d76_szyld_atm.png", "d76_szyld_asia.png"):
            self.assertTrue(w_repo(R / "unity-city/Assets/Source/Claude/Bydgoszcz" / nm), nm)

    def test_gra_brud_i_okna(self):
        sh = (R / "unity-city/Assets/CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8")
        self.assertIn("#pragma shader_feature_local _ _BRAX_BRUD", sh)
        self.assertIn("albedo *= WorkingColour(tex2D(_BrudTex, i.uv.zw).rgb);", sh)
        cs = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn("public string brud_uv2;", cs)
        self.assertIn('mt.EnableKeyword("_BRAX_BRUD")', cs)
        self.assertIn('m.SetFloat("_F0", .04f); m.SetFloat("_RoomLight", .42f);', cs)
        self.assertIn('m.SetFloat("_Firanki", .36f);', cs)
        self.assertIn('BraxRegion.TeksturaRaz(BraxRegionHoryzont.PanoramaMiasta)', cs)
        self.assertIn('m.SetTexture("_NieboTex", panorama)', cs)
        self.assertIn('m.SetFloat("_NieboObrot", -Mathf.PI * .5f)', cs)
        self.assertIn('m.SetTexture("_Rooms", atlas)', cs)
        ok = (R / "unity-city/Assets/Claude/Shaders/BydgoszczOkno.shader").read_text(encoding="utf-8")
        self.assertIn("fir * .5", ok)
        self.assertIn("float2 roomUV : TEXCOORD1", ok)
        self.assertIn("tex2Dlod(_Rooms,", ok)
        self.assertIn("clamp(h.xy * cell, edge, cell - edge)", ok)
        self.assertIn("MT_NieboUV(R, _NieboObrot)", ok)
        self.assertIn("BraxDoba(tex2Dgrad(_NieboTex,", ok)
        self.assertIn("float3 R = reflect(V, N)", ok)
        self.assertIn("OdbicieR1(R, rough)", ok)
        self.assertIn("float inv = 1 - saturate(dot(-V, N))", ok)
        self.assertIn("float inv2 = inv * inv", ok)
        self.assertIn("_F0 + (1 - _F0) * inv2 * inv2 * inv", ok)
        self.assertIn("col * _RoomLight * _Tint.rgb", ok)
        self.assertIn("lerp(pokoj, env, fres)", ok)
        self.assertNotIn("#pragma surface", ok)
        self.assertNotIn("o.Emission", ok)
        self.assertEqual(ok.count("CGPROGRAM"), 1)
        self.assertIn('mg.SetFloat("_ReflectionStrength", .6f)', cs)

    def test_rynek_stawia_dluga76(self):
        src = (T / "rynek_bdg" / "rynek.py").read_text(encoding="utf-8")
        self.assertIn("import dluga76 as D76", src)
        self.assertIn('budynki = [b for b in budynki if b["osm"] != D76.OSM]', src)
        # obrys zostaje przeszkodą (trawa, latarnie, drzewa) i sąsiadem dla ogólnej Długiej 74 (ściana wspólna ślepa)
        self.assertIn("list(GB_BRYLY.values()) + list(D76_BRYLY.values())", src)
        self.assertIn('[{"poly": q, "osm": "dluga76"} for q in D76_BRYLY.values()]', src)
        self.assertIn("sas += [q for q in D76_BRYLY.values() if q.distance(b[\"poly\"]) < 1.2]", src)


if __name__ == "__main__":
    unittest.main()
