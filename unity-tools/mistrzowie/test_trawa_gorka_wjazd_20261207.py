"""Owner 7.12, two frames of his film of the Quad Park's entrance (APK 95): "Masz dokładnie te dwa miejsca. Tam się trawa
rysuje niepotrzebnie i tam, gdzie to tor idzie w górę, to trzeba poprawić idealnie. Tę górkę. Tam wchodzi na drogę".

- the grass across the road before the gate: the far land (BraxChampionsHorizon), pressed 1 m under the site's ground at
  its cells' corners - cells of 18 x 33 m, corners up to 41 m from the road, where the ground stands metres over it. Round
  the road the far land now goes under the road's lowest point; the build measures it (DO POPRAWKI TOR_WJAZD);
- the track's bank on the road: the last turn's tyre-wall ledge and fill lay over the road's verge and kerb, the stacks at
  the asphalt. Beside the road: no ledge, the ground past the shoulder under the verge and 1:1 at most behind it, no stack."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
TOR = (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8")
OPONY = (ED / "BraxChampionsOponyKladow.cs").read_text(encoding="utf-8")
HOR = (ED / "BraxChampionsHorizon.cs").read_text(encoding="utf-8")


def stala(nazwa, src=TOR):
    return float(re.search(r"\b" + nazwa + r" = (-?[\d.]+)f", src).group(1))


def rogi_komorki(x, z):
    """the four corners of the far land's polar cell over (x, z), as BraxChampionsHorizon.Lad"""
    cx, cz, ri, ro = stala("CentreX", HOR), stala("CentreZ", HOR), stala("RingIn", HOR), stala("RingOut", HOR)
    col, rings = (int(v) for v in re.search(r"Columns = (\d+), Rings = (\d+)", HOR).groups())
    r = math.hypot(x - cx, z - cz); fa = math.atan2(z - cz, x - cx) / (2 * math.pi) * col
    if fa < 0: fa += col
    fr = math.log(r / ri) / math.log(ro / ri) * rings
    c, k = min(col - 1, max(0, int(fa))), min(rings - 1, max(0, int(fr)))
    return [(cx + ri * (ro / ri) ** (rr / rings) * math.cos(cc * 2 * math.pi / col), cz + ri * (ro / ri) ** (rr / rings) * math.sin(cc * 2 * math.pi / col))
            for cc in (c, c + 1) for rr in (k, k + 1)]


class DalekiLadPodDroga(unittest.TestCase):
    def test_pressed_under_the_roads_lowest_point_round_it(self):
        d = TOR[TOR.index("public static float Docisk(float x, float z)"):]
        d = d[:d.index("\n    }\n")]
        self.assertIn("if (DoDrogi(x, z) <= DociskDrogi) return Mathf.Min(Grunt(x, z) - 1f, DrogaMiasto - 1.5f);", d)
        # after the rim's rule (unchanged), before the plain ground - 1 m
        self.assertLess(d.index("if (DoKrawedzi(x, z) < RimBand && dr > PasDrogi) return float.PositiveInfinity;"), d.index("DociskDrogi"))
        self.assertLess(d.index("DociskDrogi"), d.rindex("return Grunt(x, z) - 1f;"))
        self.assertIn("{ float dx = Mathf.Max(Mathf.Max(ParkingX1 - x, x - DrogaX1), 0f), dz = Mathf.Abs(z - DrogaZ); return Mathf.Sqrt(dx * dx + dz * dz); }", TOR)

    def test_every_corner_of_every_cell_over_the_road_is_under_it(self):
        """the road and its verges every metre: each corner of the cell over the point is in the city region (the far land
        0.6 m under the city there) or within DociskDrogi of the road inside the site, never in the rim's unpressed band"""
        z0, pol, x1, xp = stala("DrogaZ"), stala("DrogaPol") + .3 + stala("PoboczeDrogiSzer"), stala("DrogaX1"), stala("ParkingX1")
        zasieg, pas, rim = stala("DociskDrogi"), stala("PasDrogi"), stala("RimBand")
        sx0, sx1, sz0, sz1 = stala("X0"), 0.0, 650.0, 1050.0
        self.assertIn("public const float X0 = -530f, X1 = 0f, Z0 = 650f, Z1 = 1050f;", TOR)
        najdalej = 0.0
        x = x1
        while x >= xp:
            o = -pol
            while o <= pol + 1e-6:
                for px, pz in rogi_komorki(x, z0 + o):
                    if 0 < px < 1200 and -500 < pz < 1000: continue                     # the region: FarHeight -0.6 there
                    self.assertTrue(sx0 < px < sx1 and sz0 < pz < sz1, (x, o, px, pz))  # else inside the site
                    d = math.hypot(max(xp - px, px - x1, 0), abs(pz - z0)); najdalej = max(najdalej, d)
                    self.assertLessEqual(d, zasieg, (x, o, px, pz))
                    w_rimie = min(px - sx0, sx1 - px, pz - sz0, sz1 - pz) < rim and (abs(pz - z0) if px >= -30 else 99) > pas
                    self.assertFalse(w_rimie, (x, o, px, pz))
                o += 1
            x -= 1
        self.assertGreater(najdalej, 36)                                                # (the old 1 m under the ground there was the fault)
        # under the road everywhere: the city's level - 1.5 m against the road at the city's level or higher
        self.assertIn("return Mathf.Lerp(DrogaMiasto, PaddockY, Smooth(0f, -DrogaX0, -x));", TOR)
        self.assertIn("if (Inside(x, z)) return z < QuayZ ? SeaLevel - 2f : -.6f;", HOR)

    def test_measured_at_the_build(self):
        self.assertIn("float lad = BraxChampionsHorizon.Lad(x, DrogaZ + o);", TOR)
        self.assertIn('Debug.Log("MISTRZOWIE_TOR_WJAZD far land over the road from the city: points="', TOR)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI TOR_WJAZD daleki ląd nad drogą z miasta w "', TOR)
        b = TOR[TOR.index("BraxChampionsHorizon.Docisk = (x, z) =>"):]
        self.assertLess(b.index("DociskUstawiony = true;"), b.index("int nad = DalekiLadNadDroga(out float ile, out Vector2 gdzie);"))


class GorkaToruPrzyDrodze(unittest.TestCase):
    def test_the_conflict_in_the_plan(self):
        # the start straight's outer shoulder against the road's kerb: 915 + 7 + 1.2 against 928.5 - 3.5 - 0.3
        self.assertIn("new Vector4(-19f, 915f, 16f, Start)", TOR.replace("  ", " "))
        self.assertLess((928.5 - 3.5 - .3) - (915 + 14 / 2 + stala("Pobocze")), 2.0)
        self.assertEqual(stala("PolkaSzer", OPONY), 2.5)                                 # the ledge lay over the verge and the kerb

    def test_no_ledge_and_no_fill_over_the_verge(self):
        g = TOR[TOR.index("public static float Grunt(float x, float z, out float ziemia, bool bunkier)"):]
        g = g[:g.index("\n    }\n")]
        self.assertIn("float polka = BraxChampionsOponyKladow.Polka(i, u) * Smooth(DrogaWolne + 1f, DrogaWolne + DrogaPolka, dr);", g)
        self.assertIn("float he = Tor(i, Mathf.Sign(u) * brzeg) - .1f, dd = Mathf.Max(0f, e - brzeg - polka);", g)
        self.assertIn("if (dr < DrogaWolne + DrogaSkarpa) h = Mathf.Min(h, y - .30f + Mathf.Max(0f, dr - DrogaWolne));", g)
        # only past the shoulder: under the riding surface and its shoulder the ground stays the track's
        self.assertLess(g.index("if (e <= brzeg) h = Tor(i, u) - .35f;"), g.index("float polka ="))
        self.assertIn("DrogaWolne = DrogaPol + .3f + PoboczeDrogiSzer", TOR)             # the asphalt, the kerb, the verge
        # the road's own bed as it was
        self.assertIn("if (dr <= DrogaPol + 2.5f) h = Mathf.Min(h, y - .40f);", g)

    def test_no_stack_in_the_strip(self):
        w = OPONY[OPONY.index("bool Wolne(Vector3 p)"):]
        w = w[:w.index("return true;")]
        self.assertIn("if (T.PrzyDrodze(p.x, p.z, T.DrogaPolka - 1f) || T.DoParkingu(p.x, p.z) < R + .5f) return false;", w)
        self.assertIn("{ Droga(x, z, out float dr); return dr < DrogaWolne + zapas; }", TOR)
        # a stack stands only where the ledge is nine tenths wide again
        wolne, polka = 3.5 + .3 + stala("PoboczeDrogiSzer"), stala("DrogaPolka")
        t = ((wolne + polka - 1) - (wolne + 1)) / (polka - 1)
        self.assertGreater(t * t * (3 - 2 * t), .89)


if __name__ == "__main__":
    unittest.main()
