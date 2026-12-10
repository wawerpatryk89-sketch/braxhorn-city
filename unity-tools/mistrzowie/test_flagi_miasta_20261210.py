"""MIASTO MISTRZÓW - the city's flags wave (owner 9.12.2026 19:47: "każda flaga ma powiewać"; 10.12 02:44: "flagi przed
salonem samochodu, na przykład przed dyskoteką, jak są gdzieś jeszcze"). Reads files only; never starts Unity or a build."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
FLAGI = ROOT / "unity-city/Assets/Source/Mistrzowie/Flagi"


class FlagiMiasta(unittest.TestCase):
    def test_powiewaja(self):
        # 10.12 02:54 - 03:06 their pictures his own (BraxChampionsFlagi.Flaga: his picture, the old flag without it)
        for plik, napis in (("BraxChampionsSalonAuto.cs", 'BraxChampionsFlagi.Flaga(g, "SALON AUTO: flaga "'),
                            ("BraxChampionsPuls.cs", 'BraxChampionsFlagi.Flaga(g, "PULS: baner PULS CLUB (powiewa) "'),
                            ("BraxChampionsG1.cs", 'BraxChampionsFlagi.Flaga(root,"G1: flaga miasta "'),
                            ("BraxChampionsTorKladow.cs", 'BraxChampionsFlagi.Flaga(g, "TOR KŁADÓW: flaga "')):
            self.assertIn(napis, (ED / plik).read_text(encoding="utf-8"), plik)
        sal = (ED / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
        self.assertNotIn("b.Quad(cloth, a, e0, d0, c0)", sal)                                    # no still cloth left
        g1 = (ED / "BraxChampionsG1.cs").read_text(encoding="utf-8")
        self.assertNotIn("Q(mat,a,b,c,d,Vector3.forward);Q(mat,a,b,c,d,Vector3.back);", g1)

    def test_obrazy_i_bezpieczenstwo(self):
        for n in ("g1_granat", "g1_czerwien", "g1_biel", "puls_baner", "braxhorn_bandera"):
            self.assertEqual((FLAGI / (n + ".png")).read_bytes()[:4], b"\x89PNG", n)
        f = (ED / "BraxChampionsFlagi.cs").read_text(encoding="utf-8")
        # a flag that fails never throws into its building's step (the whole building would go with it)
        self.assertIn("try{return NaMaszcieWprost(parent,label,picture,top,fly,width,height,unit,amp,speed);}", f)
        cred = (FLAGI / "CREDITS.md").read_text(encoding="utf-8")
        for n in ("g1_granat.png", "puls_baner.png", "flagi_miasta.py"):
            self.assertIn(n, cred)


if __name__ == "__main__":
    unittest.main()
