"""MIASTO MISTRZÓW — wypożyczalnia skuterów wodnych i łodzi w marinie (właściciel 9.12.2026 14:42 „Wypożyczalnie skuterów
wodnych i łodzi masz zrobić”; „Oba w marinie”): pływający domek na własnym pomoście przy końcu pomostu skuterów."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
WY = (ED / "BraxChampionsWypozyczalnia.cs").read_text(encoding="utf-8")
PORT = (ED / "BraxChampionsHarbour.cs").read_text(encoding="utf-8")
LAYOUT = (ROOT / "unity-tools/mistrzowie/port_layout.py").read_text(encoding="utf-8")


def c(name):
    return [float(x) for x in re.search(r"public const float " + name + r"[^;]*;", WY).group(0).split("=")[1:] for x in [x.split("f")[0].strip().split(",")[0]]]


class Miejsce(unittest.TestCase):
    def test_przy_skuterach_i_rivach(self):
        self.assertIn("public const float PX0 = 918.05f, PX1 = 936f, PZ0 = -158.5f, PZ1 = -150.25f;", WY)
        self.assertIn("JETSKI_X0,JETSKI_X1=883.0,918.0", LAYOUT)                               # the skis' pontoon ends where it begins
        self.assertIn('add(953.5,957.5,-170,-150,"quay_ramp","MOTOR_ACCESS_FROM_SHORE")', LAYOUT)   # the Rivas' ramp east of it
        self.assertIn("float y = BraxChampionsHarbour.SkiPontoonY;", WY)
        self.assertIn('BraxChampionsFoundation.Optional("wypożyczalnia skuterów i łodzi",()=>BraxChampionsWypozyczalnia.Zbuduj(root));', PORT)

    def test_domek(self):
        self.assertIn('public const string Napis = "WYPOŻYCZALNIA SKUTERÓW I ŁODZI";', WY)
        self.assertIn("BraxChampionsLetters3D.Text(m, bialeLitery, graf, Napis,", WY)
        for slug in ("brown_planks_09", "wood_planks_grey", "teak_veneer"):
            self.assertIn('"' + slug + '"', WY)
            self.assertIn("'" + slug + "'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8"))
        self.assertIn('BraxChampionsMeshBatch.Collider(kol, "pomost wypożyczalni"', WY)              # walkable
        self.assertIn('BraxChampionsMeshBatch.Collider(kol, "domek wypożyczalni"', WY)
        self.assertNotIn("TextMesh", WY)

    def test_kamizelki_prawdziwe(self):
        self.assertIn('const string path = "Assets/Source/Mistrzowie/ArenaLobby/life_jacket/life_jacket_1k.gltf";', WY)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA: brak modelu "', WY)
        mod = (ROOT / "unity-tools/mistrzowie/prepare_arena_lobby_models.py").read_text(encoding="utf-8")
        self.assertIn("'life_jacket': ('1k', {", mod)
        self.assertIn("'life_jacket.bin': (254896, 'f66dcdea0b005218d1b7e9595a95ff26'),", mod)

    def test_noca(self):
        self.assertIn('BraxChampionsLatarnieBudowa.Grupa(root.gameObject, new List<GameObject> { sw, wn }, false);', WY)
        self.assertRegex((ED / "BraxChampionsWypozyczalnia.cs.meta").read_text(), r"guid: [0-9a-f]{32}\nMonoImporter:")


if __name__ == "__main__":
    unittest.main()
