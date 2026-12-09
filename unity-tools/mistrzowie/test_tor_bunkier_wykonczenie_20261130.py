"""Owner 30.11 15:07-15:08 (the review photos): "zobacz w ogóle napis do bunkra, jak to w ogóle wygląda, jak ta droga
wygląda, po co te rampy … to ma być naprawdę premium"; "wykończenie … elewacje, chodniki, asfalty, pasy … wszystko".

Static checks of the finish: the bunker's name fits its cut, the road has lines, verges and a real asphalt, the gate's
leaves are framed ribbed steel, the tunnel is tiled like the hall, the grandstand has its cheek walls. The freestyle zone
was removed at 15:38 ("Go"): the road to the bunker now starts at the paddock.
"""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
BU = (ED / "BraxChampionsBunkier.cs").read_text(encoding="utf-8")
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
TOOLS = ROOT / "unity-tools/mistrzowie"
PREP = (TOOLS / "prepare_assets.py").read_text(encoding="utf-8")
SLUGS = PREP.split("POLYHAVEN_SLUGS=(", 1)[1].split("POLYHAVEN_MAPS", 1)[0]
PRE = json.loads((TOOLS / "pbr-provider-preflight.json").read_text(encoding="utf-8"))


def const(src, name):
    return float(re.search(r"\b" + name + r" = (-?[\d.]+)f", src).group(1))


class NapisBunkra(unittest.TestCase):
    def test_name_fits_the_cut(self):
        # the cut's clear width less 0.5 m each side; the text is shrunk to it (maxWidth), never wider than the walls
        self.assertIn("public const float NapisSzer = 2f * WykopPol - 1f;", BU)
        portal = BU[BU.index("static void Wykop()"):BU.index("static void Quad(")]
        call = portal[portal.index('"STAJNIA PRL"'):]
        call = call[:call.index(";")]
        self.assertIn("NapisSzer", call)
        self.assertNotIn("Tunel + 2f", call)                        # it ran 8 m wide over a 6 m cut
        self.assertLess(2 * const(BU, "WykopPol") - 1, 2 * const(BU, "WykopPol"))

    def test_name_on_its_band(self):
        portal = BU[BU.index("static void Wykop()"):BU.index("static void Quad(")]
        self.assertIn("W.MM(fascia,", portal)                       # the graphite band from wall to wall
        self.assertIn("T.zloto, T.czern, \"STAJNIA PRL\"", portal)   # brass letters, black returns


class DrogaDoBunkra(unittest.TestCase):
    def test_real_asphalt_pinned(self):
        self.assertIn('asfalt = T.asfalt ? T.asfalt : BraxChampionsFoundation.SourceMaterial("tor_kladow_asfalt", "asphalt_pit_lane", 2.0f', BU)
        # the bunker's road as wide as the Quad Park's from the city (7 m), its lamps the same (owner 30.11 16:11)
        self.assertEqual(const(BU, "DrogaPol"), const(TOR, "DrogaPol"))
        self.assertGreater(const(BU, "DrogaPol"), const(BU, "WykopPol"))
        self.assertEqual(2 * const(BU, "WykopPol"), const(BU, "Tunel"))
        self.assertIn("Latarnie(iD);", BU)
        self.assertIn("malowanie.Cylinder(T.stal, dol, .08f, 7.5f, 10);", BU)
        self.assertIn("'asphalt_pit_lane'", SLUGS)
        for kind in ("Diffuse", "nor_gl", "Rough", "arm"):
            e = PRE["asphalt_pit_lane"][kind]["4k"]["jpg"]
            self.assertTrue(e["url"].startswith("https://dl.polyhaven.org/") and len(e["md5"]) == 32 and e["size"] > 0)

    def test_lines_and_verges(self):
        droga = BU[BU.index("static void Droga("):BU.index("static void Wykop(")]
        self.assertIn("Pobocza(g, iD);", droga)
        self.assertIn("Linie(iD);", droga)
        linie = BU[BU.index("static void Linie("):BU.index("static void Wykop(")]
        self.assertIn("malowanie.Quad(T.biel,", linie)               # white paint
        self.assertIn("Mathf.Repeat(s[i], 6f) < 3f", linie)          # the dashed centre: 3 m line, 3 m gap
        self.assertIn("s[j] < sD - 6f", linie)                       # no centre line in the cut
        self.assertIn("+ .008f", linie)                              # 8 mm over the asphalt, never on its plane
        self.assertIn('malowanie.Build(grupa, "BUNKIER | wjazd (linie na asfalcie, latarnie)"', BU)
        pob = BU[BU.index("static void Pobocza("):BU.index("static void Linie(")]
        self.assertIn('"bunkier_pobocza"', pob)
        self.assertIn("pobocze, false", pob)
        self.assertIn('pobocze = BraxChampionsFoundation.SourceMaterial("bunkier_pobocze", "gravel_ground_01"', BU)

    def test_road_from_the_paddock(self):
        self.assertIn("for (float x = T.PX0; x > startLuku; x -= Krok) p.Add(new Vector2(x, 958f));", BU)
        self.assertIn("yy = Mathf.Lerp(T.PaddockY - .02f, yy, T.Smooth(0f, 14f, T.DoPaddocku(p[i].x, p[i].y)));", BU)
        self.assertIn("x > T.PX0 + 20f", BU)

    def test_gate_and_tunnel_finished(self):
        self.assertIn('brama = BraxChampionsFoundation.SourceMaterial("bunkier_brama", "painted_metal_shutter"', BU)
        portal = BU[BU.index("static void Wykop()"):BU.index("static void Quad(")]
        self.assertIn("W.MM(brama,", portal)
        self.assertGreaterEqual(portal.count("W.MM(stal, sx0 * K"), 1)    # the leaves' stiles
        hala = BU[BU.index("static void Hala("):BU.index("// the classics:")]
        self.assertIn("Mur(px, xk, OsZ - hz - sc, OsZ - hz, f, 0f, TunelH);", hala)
        self.assertIn("Mur(px, xk, OsZ + hz, OsZ + hz + sc, f, 0f, TunelH);", hala)
        self.assertNotIn("tunelSciana", BU)


class TorWykonczenie(unittest.TestCase):
    def test_grandstand_seats(self):
        # owner 30.11 16:11 ("Jak trybuna bez krzeseł? … obicie z Poly Haven … drewno"): seats made here - teak shells, black
        # leather cushions, steel pedestals, on all six tiers, two aisles with half steps
        self.assertIn("Krzesla(b, gx0, gx1, gz, y);", TOR)
        self.assertIn('SourceMaterial("tor_kladow_trybuna_teak", "teak_veneer"', TOR)
        self.assertIn('SourceMaterial("tor_kladow_trybuna_skora", "leather_white", .3f,', TOR)
        for slug in ("teak_veneer", "leather_white"):
            self.assertIn("'" + slug + "'", SLUGS)
        self.assertIn("for (int r = 0; r < 6; r++)", TOR[TOR.index("static void Krzesla("):])

    def test_grandstand_cheeks(self):
        pd = TOR[TOR.index("static BraxChampionsTorCzas Paddock("):]
        self.assertIn("b.BoxMinMax(panelTrybuny, gx0, gx1, y + 2.7f, y + 3.6f", pd)
        self.assertIn("foreach (var (cx0, cx1) in new[] { (gx0 - .25f, gx0), (gx1, gx1 + .25f) })", pd)
        self.assertIn('panelTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_panel", "concrete_tile_facade"', TOR)
        for slug in ("corrugated_iron_02", "concrete_tile_facade", "painted_metal_shutter", "gravel_ground_01"):
            self.assertIn("'" + slug + "'", SLUGS)

    def test_grandstand_textures(self):
        # owner 9.12 14:42 ("Tam ta trybuna nie jest zła, tylko trochę tych tekstur dodaj"): the tiers and the aisles' steps of
        # precast concrete, the roof's soffit light planks, a steel fascia on its front edge, an I-beam rafter over each column
        self.assertIn('betonTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_beton", "concrete_wall_009", 2.4f, Color.white);', TOR)
        self.assertIn('sufitTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_sufit", "hinoki_planks", 1.6f,', TOR)
        for slug in ("concrete_wall_009", "hinoki_planks"):
            self.assertIn("'" + slug + "'", SLUGS)
        pd = TOR[TOR.index("static BraxChampionsTorCzas Paddock("):]
        self.assertIn("b.BoxMinMax(betonTrybuny, gx0, gx1, y, ty, z0, z0 + .85f);", pd)
        self.assertIn("b.BoxMinMax(sufitTrybuny, gx0 - .5f, gx1 + .5f, ry - .04f, ry, rz0 + .1f, rz1 - .1f);", pd)
        self.assertIn("b.BoxMinMax(stal, gx0 - .62f, gx1 + .62f, ry - .22f, ry + .34f, rz0 - .05f, rz0);", pd)
        self.assertEqual(pd.count("rz0 + .1f, rz1 - .2f);"), 3)                                   # the I-beam: two flanges, the web
        kr = TOR[TOR.index("static void Krzesla("):TOR.index("static BraxChampionsTorCzas Paddock(")]
        self.assertIn("b.BoxMinMax(betonTrybuny, ax, ax + przejscie,", kr); self.assertNotIn("BoxMinMax(beton,", kr)


if __name__ == "__main__":
    unittest.main()
