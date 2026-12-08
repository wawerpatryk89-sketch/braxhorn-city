"""Właściciel 8.12.2026 02:43: "zrób dogłębny audyt. Posprawdzaj wszystko ... Pomieszczenia tak samo."
Źródło: własna kontrola builda 94 (6.12) - 40 linii A1_DOORWAY_BLOCKED. Z nich prawdziwe przeszkody w przejściach
(meble, lada, donice, szkło prysznica, schody nad drzwiami) są tu usunięte; reszta to drzwi szaf i kabin WC, za którymi
z natury coś stoi."""
import re
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / "unity-city/Assets/Editor/Mistrzowie"


def src(n):
    return (A / n).read_text(encoding="utf-8")


def const(text, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f", text)
    assert m, name
    return float(m.group(1))


class PrzejsciaWolne(unittest.TestCase):
    def test_terminal_autobusowy_lawki_nie_stoja_w_drzwiach(self):
        d2, aut, meb = src("BraxChampionsD2.cs"), src("BraxChampionsD2Autobusy.cs"), src("BraxChampionsD2Meble.cs")
        tx0, bx = const(d2, "TermX0"), const(d2, "TermBenchX")
        self.assertIn("for(int r=0;r<3;r++)WaitingBench(TermBenchX,14f+r*3.0f,1f);", aut)
        self.assertIn('Door("D2_term_w","D2 terminal autobusowy wejście",tx0,FFL,(tz0+tz1)*.5f,-90f,2.4f,2.6f,true);', aut)
        dl = 6 * .62 + .10                                   # StationBench: 6 seats
        self.assertIn("float L=n*.62f+.10f,half=L*.5f;", meb)
        self.assertGreaterEqual(bx - dl / 2 - tx0, 2.5)      # an aisle from the west door (the test's zone ends 1.2 m in)
        self.assertLess(bx + dl / 2, const(d2, "TermX1") - 3.0 - 6.0)     # and well short of the ticket counter

    def test_masaz_b_donice_obok_drzwi(self):
        aq = src("BraxChampionsAquaparkBudynek.cs")
        self.assertIn('Door("MASAŻ B", 53.5f, -80f, 0f, 1.2f, 2.3f, false);', aq)
        w, e = const(aq, "MasazDonicaW"), const(aq, "MasazDonicaE")
        self.assertIn("foreach (float x in new[] { MasazDonicaW, MasazDonicaE }) BraxChampionsPromenadeFurniture.Planter(m, cols, models, CX + x, CZ - 81.4f,", aq)
        # the planter is 2 m wide; the door 52.9..54.1
        self.assertLessEqual(w + 1.0, 52.9 - .35)
        self.assertGreaterEqual(e - 1.0, 54.1 + .35)
        self.assertGreater(w - 1.0, 49.0 + .2)               # still inside the room (its west wall x 49)
        self.assertLess(e + 1.0, 58.0 - .2)

    def test_willa_1_komoda_i_prysznic(self):
        w = src("BraxChampionsWillaWzgorze.cs")
        z = const(w, "W1GabinetKomodaZ")
        self.assertIn("BraxKatalog.Dresser(c, new Vector3(8.3f + .47f, 0f, W1GabinetKomodaZ), Vector3.right, 2.4f, 2, 3, walnut);", w)
        self.assertIn('Drzwi("łącznik E", false, 8f + T * .5f, -2.4f, -1.4f, 0f, 2.4f,', w)
        self.assertGreaterEqual(z - 1.2, -1.4 + .35)         # the chest (2.4 m) clear of the link's door
        self.assertLessEqual(z + 1.2, 1.3 + .15)             # and of the study door's approach
        p = const(w, "W1PrysznicZ")
        self.assertIn("Prysznic(new Vector3(15.0f, y, W1PrysznicZ));", w)
        self.assertIn('Drzwi("łazienka główna", true, 4.6f, 13.6f, 14.5f, y);', w)
        self.assertGreaterEqual(p - .7, 4.6 + 1.2 + .3)      # the shower's glass beyond the door's approach
        self.assertLessEqual(p + .7, 8.4 - .35 - .3)         # and short of the WC (8.4, 70 cm wide)

    def test_willa_na_klifie_drzwi_do_garazu_nie_pod_niskim_biegiem(self):
        k, kit = src("BraxChampionsWillaKlif.cs"), src("BraxChampionsWilleKit.cs")
        z0, z1, kf1 = const(k, "GarazDrzwiZ0"), const(k, "GarazDrzwiZ1"), const(k, "KF1")
        self.assertIn("Schody(floorGf, 7.36f, 8.7f, 5.0f, 0f, KF1, 23, .27f, 7.36f);", k)
        self.assertIn("new Vector4(GarazDrzwiZ0, GarazDrzwiZ1, 0f, 2.25f)", k)             # the wall's opening with the door
        self.assertIn("W.Rampa(new Vector3(xm, y1, zt), new Vector3(xm, y0, zb), xb - xa);", kit)
        bieg = 23 * .27
        nad = lambda z: (z - 5.0) / bieg * kf1               # the flight's top over the floor at z
        self.assertGreaterEqual(nad(z0) - .25, 2.25)         # the door's full height under the flight (its slab 25 cm)
        self.assertLess(nad(7.5) - .25, 1.8)                 # what it was: lower than Brax at the old south jamb
        self.assertLessEqual(z1, 9.7 - .05)                  # still inside the garage (its floor to z 9.7)
        self.assertAlmostEqual(z1 - z0, .9)

    def test_hotel_pietro_1_drzwi_wolne(self):
        h = src("BraxChampionsHotelSobczakT03.cs")
        d0, d1 = const(h, "ServeryDoorX0"), const(h, "ServeryDoorX1")
        self.assertIn("new Gap(sx<0?-8.2f:7.0f,sx<0?-7.0f:8.2f,2.2f)", h)
        self.assertEqual((d0, d1), (-8.2, -7.0))
        self.assertIn("foreach(var (c0,c1) in new[]{(-10.6f,ServeryDoorX0-.3f),(ServeryDoorX1+.3f,-5f)})", h)
        self.assertNotIn("Box(M.steel,-10.6f,-5f,y0,y0+.9f,-2f,-1.3f,true);", h)          # no counter across the door
        self.assertNotIn("Box(M.whiteTiles,-10.6f,-5f,", h)                              # no tiles across its opening
        s0, s1 = const(h, "SpaDeskX0"), const(h, "SpaDeskX1")
        self.assertGreaterEqual(s0, 8.2 + .35)                # the desk beside the SPA door (x 7.0..8.2), not before it
        self.assertLessEqual(s1 + .05, 11.2 - .1)             # inside the reception band (to x 11.2)
        b0 = const(h, "TreatBedX0")
        self.assertGreaterEqual(b0 - .05, 17.1 + .3)          # the treatment bed off the door's width (16.2..17.1)
        self.assertLessEqual(b0 + 2.65, 21.0 - .3)            # inside the podium


class ListaTowaruPromenady(unittest.TestCase):
    """Build 94: "Promenada: lista modeli Poly Haven niedostępna (Official 25-model source contract is invalid); pawilony bez
    towaru" and "lista ma 29 modeli zamiast 27" - two stale counts that warned in every build."""

    def test_25_towarow_budek_i_4_rosliny_promenady(self):
        import json
        d = json.loads((Path(__file__).resolve().parent / "promenade_polyhaven_models.json").read_text(encoding="utf-8"))
        towar = [a for a in d["assets"] if a.get("kiosks")]
        reszta = [a for a in d["assets"] if not a.get("kiosks")]
        self.assertEqual(len(towar), 25)
        self.assertEqual(sorted(a["id"] for a in reszta), ["flower_empodium", "flower_gazania", "shrub_03", "shrub_04"])
        goods, stock = src("BraxChampionsPromenadeGoods.cs"), src("BraxChampionsPromenadeStock.cs")
        self.assertIn("public const int KioskGoods=25;", goods)
        self.assertIn("c.assets=c.assets.Where(x=>x.kiosks!=null&&x.kiosks.Length>0).ToArray();", goods)
        self.assertIn("c.assets.Length!=KioskGoods", goods)
        self.assertNotIn("c.assets.Length!=25", goods)
        self.assertIn("const int ExpectedSources=%d;" % len(d["assets"]), stock)


if __name__ == "__main__":
    unittest.main()
