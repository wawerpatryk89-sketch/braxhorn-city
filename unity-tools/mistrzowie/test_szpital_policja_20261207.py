"""Szpital i komisariat z R1, działki i parkingi Z935 Miasta Mistrzów."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
SRC = (ED / "BraxChampionsSzpitalPolicja.cs").read_text(encoding="utf-8")
R1 = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionTylyB.cs").read_text(encoding="utf-8")
R1B = (ROOT / "unity-city/Assets/Editor/Claude/Region/BraxRegionMiastoB.cs").read_text(encoding="utf-8")
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie"))
import layout  # noqa: E402

K = layout.K


def const(name):
    return float(re.search(r"\b%s = (-?[0-9.]+)f" % name, SRC).group(1))


def overlap(a, b):
    return a[0] < b[0] + b[2] and b[0] < a[0] + a[2] and a[1] < b[1] + b[3] and b[1] < a[1] + a[3]


class ZR1(unittest.TestCase):
    def test_r1s_own_generator_builds_them_and_r1_keeps_its_own(self):
        self.assertIn("try { BraxRegionTylyB.BudynkiZachodu(null, g, Policja, Szpital); }", SRC)
        self.assertIn("public static void BudynkiZachodu(BraxCityWorld world, Transform cityRoot, Rect kom, Rect szp)", R1)
        self.assertIn('nazwa = "SZPITAL MIEJSKI", korona = "SZPITAL"', R1); self.assertIn('nazwa = "KOMISARIAT POLICJI", korona = "POLICJA"', R1)
        self.assertIn("BraxRegionTylyB.BudynkiZachodu(world, cityRoot, Komisariat, Szpital)", R1B)       # R1 still builds its two
        # the generator works without R1's world (its points are R1's) and takes any parent for its root
        self.assertIn("if (!swiat) return;", R1)
        self.assertIn('root = BraxRegion.Root(cityRoot, "CLAUDE miasto B obszar: ul. Zachodnia — komisariat i szpital");', R1)
        self.assertIn('var T = new GameObject("Wieżowiec " + d.nazwa).transform; T.SetParent(root, false);', R1)
        self.assertIn('o.name == "Wieżowiec " + nazwa', SRC)

    def test_full_buildings(self):
        self.assertEqual((const("Szer"),const("Gleb")),(28,17.5))
        self.assertIn("Rect.MinMaxRect(-214f, -1f, -186f, RZ - 12f)", R1B)
        self.assertIn("Rect.MinMaxRect(-184f, -1f, -156f, RZ - 12f)", R1B)
        self.assertIn("lizena = new Color(.86f, .87f, .88f)", R1)
        self.assertIn("lizena = new Color(.10f, .18f, .36f)", R1)
        for symbol in ["BraxCeramika.ZestawUmywalkowy", "BraxCeramika.MiskaWiszaca", "BraxSzkloFasady.Mat",
                       "BraxDrzwiAutomatyczne", "BraxWinda", "DYŻURNY", "REJESTRACJA", "REHABILITACJA", "SALA ODPRAW"]:
            self.assertIn(symbol,R1)
        self.assertNotIn("LizenySzpitala", SRC)
        self.assertNotIn("UslugaMistrzow", SRC)
        verify=(ED/"BraxChampionsZOsiedla.cs").read_text()
        for name,floors in [("Szpital","0, 1, 2, 3"),("Policja","0, 1, 2, 3")]:
            self.assertIn("BraxChampionsSzpitalPolicja."+name+", new[] { "+floors+" }",verify)
        self.assertIn("plac.Find(",verify)
        self.assertIn("BraxBuildQuality.Issue",verify)

    def test_fronts_face_the_street(self):
        self.assertEqual(layout.SLUZBY_FRONT_Z, const("FrontZ"))
        self.assertIn("FasadaZ = FrontZ - 3f",SRC)
        self.assertEqual(const("PoziomR1"), .15)
        self.assertEqual(const("ChodnikMiasta"),layout.PAVING_Y)
        self.assertLess((layout.PAVING_Y-.15/K)/3,.02)
        self.assertIn('Pole("Dojście do drzwi",plyty,0f,34f,FasadaZ,FrontZ,ChodnikMiasta)',SRC)
        self.assertIn('P(a,c,y)',SRC)
        self.assertIn('srodek - rot * Vector3.up',SRC)
        self.assertIn('2.4f*K+.2f,.2f,.30f',SRC)

    def test_sites_match_the_layout_and_are_free(self):
        self.assertEqual(layout.SZPITAL_SITE,(const("SzpitalX0"),884,50,34))
        self.assertEqual(layout.POLICJA_SITE,(const("PolicjaX0"),880,50,38))
        plan = json.loads((ROOT / "unity-tools/mistrzowie/plan_inventory.json").read_text(encoding="utf-8"))["buildings"]
        block = (800 + 17, 650 + 17, (1130 - 17) - (800 + 17), (935 - 17) - (650 + 17))
        for site in layout.SLUZBY_SITES:
            self.assertIn(site, layout.MOUTH_CUTS)                         # R1's floor (0.15) lies under the city's lawn (0.207)
            self.assertTrue(block[0] < site[0] and site[0] + site[2] < block[0] + block[2] and block[1] < site[1])
            for b in plan:
                self.assertFalse(overlap(site, (b["x"] - b["w"] / 2, b["z"] - b["d"] / 2, b["w"], b["d"])), b["id"])
            for cut in layout.MOUTH_CUTS:
                if cut not in layout.SLUZBY_SITES:
                    self.assertFalse(overlap(site, cut), cut)
        self.assertFalse(overlap(*layout.SLUZBY_SITES))
        for cut in layout.SLUZBY_STRIPS+layout.SLUZBY_CORNERS:
            self.assertIn(cut,layout.MOUTH_CUTS)
            for other in layout.MOUTH_CUTS:
                if other != cut:
                    self.assertFalse(overlap(cut,other),other)

    def test_two_clear_driveways(self):
        self.assertEqual(len(layout.SLUZBY_MOUTHS),2)
        for (x,z,w,d),strip,m in zip(layout.SLUZBY_SITES,layout.SLUZBY_STRIPS,layout.SLUZBY_MOUTHS):
            self.assertEqual(strip, (x+34,z+d,8,7))
            self.assertEqual(m[1:],(x+31,925,x+45,925))
            self.assertIn(m,layout.DRIVE_MOUTHS)
            for n in layout.DRIVE_MOUTHS:
                if n!=m and n[2]==n[4]==925:
                    self.assertTrue(n[3]<m[1] or n[1]>m[3])
            self.assertGreater(m[1]-(x+28/K),9)
        self.assertIn("edge = 925f, dir = -1f, u0 = x+34f, u1 = x+42f",SRC)
        self.assertIn("ciagly = true, depth = 7f, topEnd = ChodnikMiasta",SRC)

    def test_no_holes_no_overlaps_and_parking_dimensions(self):
        for (x,z,w,d),count in zip(layout.SLUZBY_SITES,[2,4]):
            self.assertIn(f"X0, {z:.0f}f, {count});",SRC)
            b=28/K
            h=17.5/K
            pieces=[(0,z,b,915-z-h),(0,915-h,b,h),(b,z,25-b,915-z),(25,z,23,915-z),
                    (48,z,2,915-z),(0,915,34,3),(34,915,8,3),(42,915,8,3)]
            for i,a in enumerate(pieces):
                self.assertTrue(a[2]>0 and a[3]>0 and a[0]>=0 and a[0]+a[2]<=w and a[1]>=z and a[1]+a[3]<=918)
                for o in pieces[:i]:
                    self.assertFalse(overlap(a,o))
            self.assertAlmostEqual(sum(a[2]*a[3] for a in pieces),w*d)
            pitch=4.2 if count==2 else 4.5
            self.assertIn("koniec = 914.9f;",SRC)
            self.assertIn('rozstaw = id=="Szpital" ? 4.2f : 4.5f;',SRC)
            self.assertGreaterEqual((914.9-pitch*count-4-(z+6))/(6-count)-.10,3)
            self.assertGreaterEqual((914.9-z-6)/8-.10,3)
            self.assertGreater(25-b,3)
            h4=3 if count==4 else 0
            self.assertEqual((6-count)+(8-h4)+1+count+int(bool(h4)),13 if h4 else 15)
            self.assertIn('int h4 = id=="Policja" ? BraxParkingH4.Pola : 0;',SRC)
        self.assertIn('int zachod = 6-sluzbowe;',SRC)
        self.assertIn('Farba(blekit,28f,34f,dostep+.05f,rezerwa-.05f',SRC)

    def test_vehicles_fit_marked_bays(self):
        cars=(ED/"BraxChampionsPojazdyMiasta.cs").read_text()
        dims={"spkp_bx10003":(5.97,2.54),"policja_bx10001":(4.72,2.11),"policja_bx10002":(4.72,2.11),
              "ambulans_bx10004":(6.21,2.50)}
        pos=re.findall(r'plik = "(\w+)", nazwa = "[^"]+", x = ([\d.]+)f, z = ([\d.]+)f, yaw = 90f', cars)
        for (x,z,w,d),num in zip(layout.SLUZBY_SITES,[2,4]):
            slots=[(key,float(cz)) for key,cx,cz in pos if float(cx)==x+29.5]
            pitch=4.2 if num==2 else 4.5
            self.assertEqual(sorted(a for k,a in slots),sorted(round(914.9-pitch*(i+.5),2) for i in range(num)))
            for key,cz in slots:
                length,width=dims[key]
                self.assertGreater((9-length)/2,1.3)
                self.assertGreater((pitch-width-.10)/2,.78)
                self.assertLess(cz+width/2+.78,914.9-.05)
                self.assertGreater(cz-width/2,914.9-pitch*num)
        self.assertIn('Mathf.Abs(y - BraxChampionsSzpitalPolicja.PoziomR1)',cars)

    def test_in_the_build_and_streamed(self):
        b = (ED / "BraxChampionsBuildings.cs").read_text(encoding="utf-8")
        self.assertIn("()=>BraxChampionsSzpitalPolicja.Zbuduj(null), true);", b)
        p = (ED / "BraxChampionsPodzial.cs").read_text(encoding="utf-8")
        self.assertIn('Strefa("Mistrzowie_Szpital_Policja", "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT", 150f, 280f, 60000),', p)
        self.assertIn('public const string Nazwa = "MIASTO MISTRZÓW | SZPITAL I KOMISARIAT";', SRC)


if __name__ == "__main__":
    unittest.main()
