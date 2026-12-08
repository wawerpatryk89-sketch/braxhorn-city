"""MIASTO R1 8.12 (właściciel 21:37–21:41, 18 zrzutów Street View dookoła Starego Rynku).

„Parasolki z tymi siedzeniami porobić wszędzie tam, gdzie są. Parasolki mają być otwarte… wszystkie”; „urząd miasta…
sprawdź, czy zrobiłeś dobrze, bo on chyba nie wygląda podobnie”; „weź ten kiosk trochę przenieść na bok”.
Test czyta źródła generatora, paletę i zapisany opis Rynku (gen/rynek_opis.json). Unity i gra NIE są tu uruchamiane.
"""
import json
import re
import sys
import unittest
from pathlib import Path

TU = Path(__file__).resolve().parent
sys.path.insert(0, str(TU / "osiedle_bdg"))
import paleta  # noqa: E402

OG = (TU / "rynek_bdg/ogrodki_rynku.py").read_text(encoding="utf-8")
WSCH = (TU / "rynek_bdg/pierzeja_wsch.py").read_text(encoding="utf-8")
RYNEK = (TU / "rynek_bdg/rynek.py").read_text(encoding="utf-8")
ZACH = (TU / "rynek_bdg/pierzeja_zach.py").read_text(encoding="utf-8")
OPIS = json.loads((TU / "rynek_bdg/gen/rynek_opis.json").read_text(encoding="utf-8"))


def cialo(src, nazwa):
    m = re.search(r"^def " + nazwa + r"\(.*?(?=^def |\Z)", src, re.S | re.M)
    return m.group(0) if m else ""


class ParasoleOtwarte(unittest.TestCase):
    def test_pierzeja_wschodnia_bez_zlozonych(self):
        c = cialo(WSCH, "przed_pierzeja")
        self.assertNotIn("parasol_zlozony(", c)
        self.assertIn("OG.wschod(S, U, G, R_o, przejscia)", c)

    def test_ogolny_ogrodek_zawsze_otwarty(self):
        c = cialo(RYNEK, "ogrodek")
        self.assertIn("otw = True", c)
        self.assertNotIn("otw = R_.random() < .55", c)

    def test_ogrodki_przy_trzech_pierzejach(self):
        self.assertIn('OGRODKI_RYNKU["polnoc"] = OG.polnoc(Spn, PN.LICA', RYNEK)
        self.assertIn('OGRODKI_RYNKU["poludnie"] = OG.poludnie(Spl, Upl, Gpl', RYNEK)
        o = OPIS["teren"]["ogrodki_rynku"]
        self.assertGreaterEqual(o["pierzeje"]["polnoc"], 6)            # apteka + antykwariat 3, pizza / bar 1, kawiarnia 2
        self.assertGreaterEqual(o["pierzeje"]["poludnie"], 6)          # sześć lokali, w każdym co najmniej jeden parasol
        self.assertGreaterEqual(o["poczworne"], 8)
        self.assertGreaterEqual(o["masztowe"], 10)
        self.assertEqual(o["czasze"], 4 * o["poczworne"] + o["masztowe"])   # każda czasza otwarta, żadnej złożonej
        self.assertGreaterEqual(o["stoliki"], 40)

    def test_parasol_nad_glowa_i_tylko_ze_skanow(self):
        self.assertIn("OKAP = 2.45", OG)                                # przejście pod czaszą
        uzyte = set(re.findall(r'"((?:parasol|meble_ogrodka|lawka_drewno|pw_[a-z_]+|pz_ros_[a-z]+))"', OG))
        for m in uzyte:
            self.assertIn(m, paleta.P, m)
            v = paleta.P[m]
            self.assertTrue(v.get("tex") or v.get("alfa"), m + ": materiał bez skanu / zdjęcia rośliny")


class UrzadMiasta(unittest.TestCase):
    def test_urzad_jasny_na_tynku_z_listy_wlasciciela(self):
        for k in ("pz_krem", "pz_krem_bon", "pz_skrzydlo", "pz_bialy_urz"):
            v = paleta.P[k]
            self.assertEqual(v["tex"], "white_rough_plaster", k)        # jasny tynk z listy właściciela (7.12), nie beton
            self.assertEqual(v["m"], 2.5, k)
            self.assertGreaterEqual(min(v["kol"]), 185, k)              # biały, nie szarobeżowy (było 182/157/132)
            self.assertLessEqual(max(v["tint"]), 1.16, k)               # rozjaśnienie najwyżej ×1,15 (reguła 7.12)
        r, g, b = paleta.P["pz_rama"]["kol"]
        self.assertTrue(r > 2 * g and r > 2 * b)                        # ramy okien wiśniowe

    def test_opaski_urzedu_w_jego_materiale(self):
        i0 = ZACH.index("# ================================================================ URZĄD MIASTA")
        i1 = ZACH.index("def blok_obrys(")
        self.assertNotIn('"pw_bialy"', ZACH[i0:i1].replace('OPASKA = "pw_bialy"', ""))
        self.assertIn('OPASKA = "pz_bialy_urz"', ZACH)
        self.assertIn('finally: OPASKA = "pw_bialy"', ZACH)             # reszta strony zachodniej bez zmian


class KioskMostowa(unittest.TestCase):
    def test_kiosk_poza_osia_widoku_na_most(self):
        k = {n: (x, z) for n, x, z, *_ in OPIS["teren"]["kioski_miejsca"]}
        self.assertIn("Mostowa przy moście", k)
        x, z = k["Mostowa przy moście"]
        # oś widoku z Mostowej na środek mostu: (−131; −174) → (−108; −123); kiosk co najmniej 5 m w bok od niej
        ax, az, bx, bz = -131.0, -174.0, -108.0, -123.0
        dl = ((bx - ax) ** 2 + (bz - az) ** 2) ** .5
        odl = abs((bx - ax) * (az - z) - (ax - x) * (bz - az)) / dl
        self.assertGreaterEqual(odl, 5.0, "kiosk %.1f m od osi widoku na most" % odl)



class TynkTylkoZListyWlasciciela(unittest.TestCase):
    """8.12 22:12–22:16: „to nie są tekstury… wszystkie te gówniane zakazane w grze”, „jeżeli gdzie zobaczę tę teksturę
    w twoim mieście…”, „tylko i wyłącznie te, co ostatnio podesłałem, plus normalne cegły, płytki, kamienie”."""

    def test_zakazane_pochodne_nigdzie(self):
        zle = sorted(k for k, v in paleta.P.items() if v.get("tex") in ("tynk_plamy", "tynk_kamienica", "tynk_stary"))
        self.assertEqual(zle, [])
        fr = (TU / "fetch_region.py").read_text(encoding="utf-8")
        for t in ("tynk_plamy", "tynk_kamienica", "tynk_stary"):
            self.assertNotIn('"%s"' % t, fr, t + ": pochodna nie może być nawet budowana")

    def test_tynk_elewacji_tylko_z_listy(self):
        self.assertEqual(sorted(k for k, v in paleta.P.items() if v.get("tex") == "white_stucco_02"), [])
        lista = {t for r in paleta.TYNKI_SKANY.values() for t in r}
        for k in ("pole_a_1", "pole_b_3", "szczyt4_5", "pas_dol_7", "tynk_32a", "szczyt_28a", "p38_elewacja", "r14_tynk_22", "gd_sciana_jasna"):
            self.assertIn(paleta.P[k]["tex"], lista, k)

    def test_blok_ma_jeden_skan_w_rodzinie_barwy_i_swoje_kolory(self):
        for nr in range(1, 9):                                          # cztery materiały bloku: najwyżej po jednym skanie na rodzinę barwy
            skany = {paleta.P["%s_%d" % (m, nr)]["tex"] for m in ("pole_a", "pole_b", "szczyt4", "pas_dol")}
            self.assertLessEqual(len(skany), 3, nr)
        for k, v in paleta.P.items():
            if v.get("tex") in {t for r in paleta.TYNKI_SKANY.values() for t in r} and "tint" in v:
                self.assertLessEqual(max(v["tint"]), 1.16, k)           # bez przepalania jasnych ścian do płaskiej farby


if __name__ == "__main__":
    unittest.main()
