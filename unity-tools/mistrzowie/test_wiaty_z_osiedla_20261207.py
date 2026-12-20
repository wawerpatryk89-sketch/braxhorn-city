"""7.12.2026 (owner 18:00, photo of the estate's bus stop: "te wiaty autobusowe chyba to są lepsze niż u nas ... może byś to
zabrał"; 18:01 "wiaty autobusowe to wymień, te nasze wypierdol, daj te ... i też musi dać tam tę ławkę"): the estate's
shelter (with its bench, bin and sign D-15) at every bus stop of the city instead of the city's own."""
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsZOsiedla.cs").read_text(encoding="utf-8")
WIATY = SRC.split("public static class BraxChampionsWiaty", 1)[1]
ULICE = (ROOT / "unity-city/Assets/Editor/Claude/BraxClaudeOsiedleUlice.cs").read_text(encoding="utf-8")
INFRA = (ROOT / "unity-tools/mistrzowie/build_infrastructure.py").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K
KS = min(max(K, .85), 1.25)                # BraxClaudeOsiedle.Ks: the estate's street furniture scale


def const(name, src=WIATY):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, src).group(1))


class NaszeWylatuja(unittest.TestCase):
    def test_the_citys_own_shelter_is_not_built_at_bus_stops(self):
        loop = INFRA.split("for id,x,z,axis in BUS_STOPS:", 1)[1].split("\n# ", 1)[0]
        self.assertNotIn("shelter(", loop)
        self.assertIn("mark(id+('A' if side>0 else 'B'),'bus_stop',(x,.16,z))", loop)      # the stop itself stays
        self.assertIn("localbox('paint',x,z,axis,0,.007,side*6.9,32,.012,.13)", loop)       # and its bay's lines
        # 20 December. The same authored shelter sits on the tram platforms.
        self.assertNotIn(" shelter(id,x,z,axis,1,True)", INFRA)
        self.assertIn("mark(id,'tram_stop',(x,.30,z))", INFRA)
        self.assertIn("BraxTransportMM.Buses(parent,out Postawione)",WIATY)
        self.assertIn('Load(t,"Wiata",id)',(ED/"BraxTransportMM.cs").read_text())
        self.assertIn("BUS_STOP_OFF=14.6", INFRA)
        self.assertIn("v=0 if tram_stop else side*14.6", INFRA)                              # the old shelter's place = the new one's


class Miejsca(unittest.TestCase):
    def stops(self):
        rows = re.findall(r'\("(U\d\d)", (-?\d+), (-?\d+), \'([xz])\'\)', WIATY)
        return [(i, int(x), int(z), a) for i, x, z, a in rows]

    def test_every_bus_stop_of_the_layout_both_sides(self):
        self.assertEqual(self.stops(), [tuple(s) for s in layout.BUS_STOPS])
        self.assertEqual(len(self.stops()), 16)
        self.assertIn("foreach (var p in Przystanki) foreach (int strona in new[] { -1, 1 }) miejsca.Add(Miejsce(p.x, p.z, p.os, strona));", WIATY)
        self.assertEqual(const("OdOsi"), 14.6)
        self.assertEqual(const("ChodnikMiasta"), layout.PAVING_Y)

    def test_on_the_sidewalk_open_to_the_road(self):
        # the sidewalk: 10..17 plan units off the road's axis (legacy_foundation.zone), in the world x K
        kerb, back = const("Kraweznik") * K, 17 * K
        c = const("OdOsi") * K
        d = 1.5 * KS                                              # Przystanek(): the shelter's depth
        self.assertIn("float k = Ks, w = 3.2f * k, d = 1.5f * k, h = 2.45f * k;", ULICE)
        slab_road, slab_back = c - .25 - (d + .5) / 2, c - .25 + (d + .5) / 2      # its slab, 0.25 m towards the road
        self.assertGreater(slab_road, kerb + 2.0)                 # room to walk between the kerb and the shelter
        self.assertLess(slab_back, back - .5)
        sign = kerb + const("ZnakZaKraweznikiem")
        self.assertTrue(kerb < sign < slab_road - 1.0)            # the sign by the kerb, clear of the shelter
        self.assertIn("return (os0 + n * (OdOsi * K), -n, os0 + n * (Kraweznik * K + ZnakZaKraweznikiem) + jazda * ZnakWzdluz, -jazda);", WIATY)

    def test_the_sign_as_on_the_estate(self):
        # the estate's own stop: shelter at x 8.4 (east of the road), its sign 5.8 m further along +z, facing -z
        self.assertIn("Przystanek(new Vector3(8.4f, 0, 9.8f), Vector3.left, new Vector3(4.85f, 0, 15.6f), Vector3.back,", ULICE)
        self.assertAlmostEqual(15.6 - 9.8, const("ZnakWzdluz"), places=5)
        # n = +x  ->  cross(n, up) = +z: the same end and the same face
        n, up = (1, 0, 0), (0, 1, 0)
        cross = (n[1] * up[2] - n[2] * up[1], n[2] * up[0] - n[0] * up[2], n[0] * up[1] - n[1] * up[0])
        self.assertEqual(cross, (0, 0, 1))
        self.assertIn("var jazda = Vector3.Cross(n, Vector3.up);", WIATY)


class ZOsiedla(unittest.TestCase):
    def test_the_estates_own_shelter_with_bench_bin_and_sign(self):
        body = SRC.split("public static Transform WiatyDlaMiasta", 1)[1].split("public static class BraxChampionsParkCentralny", 1)[0]
        self.assertIn("foreach (var m in miejsca) Przystanek(m.c, m.f, m.znak, m.lico, 0f, 0f, 0f, 0f, false);", body)
        fn = ULICE.split("static void Przystanek(", 1)[1].split("static void KrataZDrzewem", 1)[0]
        for part in ("Bench(c - f * (d * .18f) + Vector3.up * .12f, yaw);", "KoszZKlapa(", 'ZnakPionowy(znak, znakLico, "D-15");', "OBox(GlassClear,"):
            self.assertIn(part, fn)
        # the yellow stop line of the estate is not painted: its loop does not run for s0 = s1
        self.assertIn("for (float s = s0; s + 1f <= s1; s += 1f)", fn)

    def test_on_the_citys_sidewalk_level(self):
        # the estate's shelter stands on a slab whose top (0.12) lies 2 cm under the estate's sidewalk (0.14)
        self.assertIn("OBox(Pavers, c + f * .25f + Vector3.up * .06f, new Vector3(w + 1.6f * k, .12f, d + .5f), yaw);   // 2 cm pod chodnikiem", ULICE)
        self.assertEqual(const("ChodnikPrzystanku", SRC), .14)
        self.assertIn("CzescDlaMiasta(nazwa, new Vector3(0f, yChodnika - ChodnikPrzystanku, 0f), () =>", SRC)
        self.assertIn("BraxClaudeOsiedle.WiatyDlaMiasta(Nazwa + ", WIATY)
        self.assertIn("ChodnikMiasta * K, miejsca, out int n);", WIATY)

    def test_in_the_build_and_counted(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn('()=>BraxChampionsWiaty.Zbuduj(null));', b)
        self.assertLess(b.index("BraxChampionsParkCentralny.Zbuduj(null)"), b.index("BraxChampionsWiaty.Zbuduj(null)"))
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI WIATY postawiono "', WIATY)
        self.assertIn('Debug.Log("MISTRZOWIE_WIATY shelters="', WIATY)


if __name__ == "__main__":
    unittest.main()
