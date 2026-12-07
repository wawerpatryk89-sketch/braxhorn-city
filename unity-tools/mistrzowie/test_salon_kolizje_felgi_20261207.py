"""Owner 7.12 in the salon (APK 95): "Auta już stoją dobrze ale kolizji nie mają"; a photo of the BRAXHORN HYPER: "Co to w
ogóle za koła są w tych autach" (a black disc with a small star in its middle).

- collisions: the build gives every display car a box on its root (APK 94 log: 11 of 11 placed) and no code removes it - the
  cause is not known. The salon now checks its cars when it comes, gives a box to a car without a working one and writes
  what it found to the owner's log;
- wheels: the HYPER stood on a graphite rim and the TITAN on a black one - dark metal shows next to nothing in the hall, so
  only the nuts were seen. Both on rims that are seen (silver SPORT Y, titanium RACING 6)."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
SPRZ = (A / "Mistrzowie/BraxChampionsSalonSprzedaz.cs").read_text(encoding="utf-8")
SALON = (A / "Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
FELGI = (A / "Editor/Mistrzowie/BraxChampionsFelgiKod.cs").read_text(encoding="utf-8")


class KolizjeAut(unittest.TestCase):
    def setUp(self):
        i = SPRZ.index("void KolizjeEkspozycji()")
        self.f = SPRZ[i:SPRZ.index("\n    }\n", i)]

    def test_the_build_still_gives_the_box(self):
        self.assertIn("var box = root.gameObject.AddComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size;", SALON)
        self.assertIn("s.auta[i] = root;", SALON)

    def test_checked_when_the_salon_comes_before_anything_else(self):
        self.assertIn("void Start() { KolizjeEkspozycji(); for (int i = 0; i < auta.Length; i++) if (BraxGaraz.Ma(Id(i))) Dostarcz(i); }", SPRZ)

    def test_a_working_box_is_left_alone(self):
        self.assertIn("if (b.enabled && !b.isTrigger && b.size.x > .8f * skala && b.size.y > .5f * skala && b.size.z > 2.5f * skala) { dobry = b; break; }", self.f)
        self.assertIn("if (dobry) { KolizjeByly++; continue; }", self.f)

    def test_a_missing_one_is_made_round_the_body_in_the_cars_frame(self):
        self.assertIn("var lb = r.localBounds; var m = t.worldToLocalMatrix * r.transform.localToWorldMatrix;", self.f)
        self.assertIn("var box = t.gameObject.AddComponent<BoxCollider>(); box.center = o.center; box.size = o.size;", self.f)
        self.assertNotIn("isTrigger = true", self.f)

    def test_what_was_found_goes_to_the_owners_log(self):
        self.assertIn('BraxStartLog.Etap("8 salon · kolizje aut na ekspozycji: były " + KolizjeByly + ", dodane " + KolizjeDodane + " z " + auta.Length, false);', self.f)


class FelgiWidoczne(unittest.TestCase):
    def wzor(self, plik):
        a = SALON[SALON.index('plik = "' + plik + '"'):]
        a = a[:a.index("},")]
        nr = int(re.search(r"felga = (\d+)", a).group(1))
        wzory = re.findall(r'new Wzor \{ nazwa = "([^"]+)".*?kolor = (\d)', FELGI)
        return wzory[nr]

    def test_no_dark_rim_under_a_body_without_its_own_wheels(self):
        # kolor: 0 silver, 1 graphite, 2 black, 3 bronze, 4 titanium (BraxChampionsFelgiKod.Kolor)
        self.assertIn("static Material Kolor(int k) => k == 1 ? grafit : k == 2 ? czern : k == 3 ? braz : k == 4 ? tytan : srebro;", FELGI)
        for plik in ("storm_bx10016", "hyper_bx10017", "titan_bx10015"):
            nazwa, kolor = self.wzor(plik)
            self.assertNotIn(kolor, ("1", "2"), (plik, nazwa))

    def test_the_two_changed(self):
        self.assertEqual(self.wzor("hyper_bx10017"), ("SPORT Y", "0"))
        self.assertEqual(self.wzor("titan_bx10015"), ("RACING 6", "4"))
        self.assertEqual(self.wzor("storm_bx10016"), ("BRAXHORN 20", "0"))       # as it was
        self.assertNotIn("czarne felgi 21 cali", SALON)


if __name__ == "__main__":
    unittest.main()
