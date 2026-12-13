"""Kontrola shaderów i materiałów dla R1, bez uruchamiania Unity."""
import gzip
import math
import json
import struct
import unittest
from pathlib import Path

T = Path(__file__).resolve().parent
A = T.parents[1] / "unity-city/Assets"
REG = A / "Editor/Claude/Region"
PBR = (A / "CityRebuild/Shaders/CityStaticPBR.shader").read_text(encoding="utf-8")
SZKLO = (REG / "BraxR1Szklo.cs").read_text(encoding="utf-8")
S = A / "Claude/Shaders"


class SzkloISufity(unittest.TestCase):
    def test_wszystkie_tafle_z_palety_bez_folii_i_luster(self):
        przez = set()
        for nazwa in ["osiedle", "rynek"]:
            with gzip.open(T / (nazwa + "_bdg/gen") / (nazwa + ".bin")) as f:
                self.assertEqual(f.read(4), b"BYD2")
                m = json.loads(f.read(struct.unpack("<I", f.read(4))[0]))["materialy"]
            przez |= {n for n, d in m.items() if d.get("przezr", 0) > 0 and not d.get("tex") and n != "kub_folia"}
        self.assertEqual(len(przez), 9)
        for n in przez:
            self.assertIn('n == "' + n + '"', SZKLO.split("bool Powlekane")[0])
        self.assertNotIn("kub_folia", SZKLO)
        self.assertNotIn("lustro_szklo", SZKLO)
        self.assertIn('n == "market_szklo"', SZKLO.split("bool Powlekane")[1])
        importer = (REG / "BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertLess(importer.index("BraxR1Szklo.Powlekane"), importer.index("if (d.okno ||"))

    def test_transmisja_i_odbicie(self):
        self.assertIn("BlendMode.OneMinusSrcAlpha", SZKLO)
        self.assertIn("1.0h - (1.0h - pochlanianie) * (1.0h - F.g)", PBR)
        self.assertIn("panorama * F", PBR)
        for absorpcja in [.18, .22, .39, .45, .58]:
            poprzednia = 1
            for kat in range(91):
                f = .04 + .96 * (1 - math.cos(math.radians(kat)))**5
                t = (1 - absorpcja) * (1 - f)
                self.assertLessEqual(t, poprzednia)
                self.assertAlmostEqual(t + f + absorpcja * (1 - f), 1)
                poprzednia = t
            self.assertAlmostEqual(poprzednia, 0)

    def test_blik_w_cieniu_i_w_oddali(self):
        cg = (S / "BraxR1Szklo.cginc").read_text(encoding="utf-8")
        self.assertIn("_WorldSpaceLightPos0", cg)
        self.assertIn("_LightColor0", cg)
        self.assertIn("* widocznosc", cg)
        for shader in (PBR, *( (S / x).read_text(encoding="utf-8") for x in ["BydgoszczOkno.shader", "SzkloFasady.shader"] )):
            self.assertIn("UNITY_LIGHT_ATTENUATION", shader)
            self.assertIn("R1Blik(", shader)
            self.assertIn("R1Szorstkosc(", shader)
        def blik(d, kat, widocznosc):
            r = .085 + (.32-.085) * min(1, max(0, (d-30)/250))
            s = max(4*r**4, .0002)
            return (s/(s+2-2*math.cos(kat)))**2 * min(1, .001/s) * widocznosc
        self.assertAlmostEqual(blik(1, 0, 1), 1)
        self.assertEqual(blik(1, 0, 0), 0)
        self.assertLess(blik(280, 0, 1), .025)
        self.assertLess(blik(1, math.pi/6, 1), .00001)

    def test_jeden_spod_dachu_i_osobne_materialy(self):
        sklep = (REG / "BraxSupermarket.cs").read_text(encoding="utf-8")
        self.assertEqual(sklep.count("sSufit.Quad("), 1)
        self.assertIn("new Vector3(hw, H + .35f, D), 4)", sklep)
        self.assertIn('sSufit, mSufit, true', sklep)
        self.assertIn('sF, mFas, true', sklep)
        self.assertIn('BraxR1Wykonczenia.Sufit(', sklep)
        for n in ["MiastoNova", "MiastoSport", "MiastoNutrition", "MiastoWyspaArena", "RegionTylyB", "RegionMiastoBKomis", "UlicePierzeje"]:
            self.assertIn("BraxR1Wykonczenia.Sufit(", (REG / ("Brax" + n + ".cs")).read_text(encoding="utf-8"))
        self.assertNotIn('"Sypialnia: materac", A, sufit,', (REG / "BraxRegionTylyB.cs").read_text(encoding="utf-8"))
        self.assertIn("fwidth(i.uv.xy)", PBR)
        self.assertIn("2.0 * _R1Modul.z / modul", PBR)

    def test_materialy_po_obrobce_siatki(self):
        kod = (A / "Editor/BraxGymBuild.cs").read_text(encoding="utf-8")
        self.assertLess(kod.index("BraxClaudeSiatki.Apply("), kod.index("BraxR1Wykonczenia.Sprawdz(scene)"))
        self.assertLess(kod.index("BraxR1Wykonczenia.Sprawdz(scene)"), kod.index("BraxR1Zdjecia.Wykonaj(scene)"))
        for prop in ("_MainTex", "_BumpMap", "_ARM", "_R1Panorama", "_NieboTex", "_Rooms"):
            self.assertIn(prop, (REG / "BraxR1Wykonczenia.cs").read_text(encoding="utf-8"))


if __name__ == "__main__":
    unittest.main()
