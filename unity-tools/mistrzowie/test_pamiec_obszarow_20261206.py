"""THE MEMORY GUARD OF THE AREAS (owner, APK 88 and APK 90: "jak dochodzę do Club Puls albo salon Braxhorn wywala mnie z gry").

PULS stands between the AQUAPARK and the block of the GALERIA G1, the salon inside G1's block: walking up to either read the
two heaviest interiors of the region at once (the APK 90 report: G1 275 MB, Aquapark 127 MB of scene bundle) on top of
everything held from the last 280 m. The streamer now weighs the areas by their bundles, keeps the heavy ones apart, lets
areas go sooner and keeps a memory budget from the phone's RAM (and Android's low-memory signal)."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
OBSZ = (A / "Mistrzowie/BraxChampionsObszary.cs").read_text(encoding="utf-8")
CONT = (A / "Updates/BraxContent.cs").read_text(encoding="utf-8")
PODZ = (A / "Editor/Mistrzowie/BraxChampionsPodzial.cs").read_text(encoding="utf-8")
RAPORT = ROOT / "docs/audyty/mistrzowie-apk-90/build-size-90.json"


def const(src, name):
    return float(re.search(r"\b" + name + r"\s*=\s*([\d.]+)f", src).group(1))


class Waga(unittest.TestCase):
    def test_the_scene_bundle_is_found_by_its_name(self):
        self.assertIn('string klucz = "_scenes_" + scene.ToLowerInvariant() + "_";', CONT)
        self.assertIn("o.waga = BraxContent.SceneBytes(o.scena);", OBSZ)
        sceny = re.findall(r'Strefa\("(Mistrzowie_[A-Za-z0-9_]+)"', PODZ)
        self.assertIn("Mistrzowie_PULS_Dyskoteka", sceny)
        pliki = json.loads(RAPORT.read_text(encoding="utf-8"))["filesBySize"]
        def waga(s):
            k = "_scenes_" + s.lower() + "_"
            return next((f["bytes"] for f in pliki if k in f["name"].lower()), 0)
        prog = 100 * 1024 * 1024
        self.assertIn("public const long CiezkiBajty = 100L * 1024 * 1024;", OBSZ)
        ciezkie = sorted(s for s in sceny if waga(s) >= prog)
        self.assertEqual(ciezkie, ["Mistrzowie_Aquapark", "Mistrzowie_G1_Galeria"])        # the two heaviest interiors
        for s in ("Mistrzowie_PULS_Dyskoteka", "Mistrzowie_Salon_BraxhornAuto"):
            self.assertGreater(waga(s), 0, s)
            self.assertLess(waga(s), prog, s)

    def test_puls_between_the_two_heavy_ones_and_the_salon_in_g1s_block(self):
        ed = A / "Editor/Mistrzowie"
        puls = (ed / "BraxChampionsPuls.cs").read_text(encoding="utf-8")
        aqua = (ed / "BraxChampionsAquapark.cs").read_text(encoding="utf-8")
        g1 = (ed / "BraxChampionsG1.cs").read_text(encoding="utf-8")
        salon = (ed / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
        px0, px1 = const(puls, "X0"), const(puls, "X1")
        ax1 = float(re.search(r"X1=([\d.]+)f", aqua).group(1))
        gx0 = float(re.search(r"G1CentreX=([\d.]+)f", g1).group(1)) + float(re.search(r"G1SiteX0=(-?[\d.]+)f", g1).group(1))
        self.assertLess(ax1, px0)
        self.assertLess(px1, gx0)
        self.assertLess(px0 - ax1, 150)                  # both within the old 150 m of PULS
        self.assertLess(gx0 - px1, 150)
        self.assertGreaterEqual(const(salon, "X0"), gx0)  # the salon's site inside G1's block (x 817..1113)


class Straznik(unittest.TestCase):
    def test_heavy_ones_closer_and_never_two(self):
        self.assertIn("public const float CiezkiWczytaj = 70f, CiezkiZwolnij = 130f, ZapasZwolnienia = 60f, BliskoZawsze = 25f, NiskaPamiecSekund = 30f;", OBSZ)
        self.assertIn("public float Wczytaj => Ciezki ? Mathf.Min(wczytaj, CiezkiWczytaj) : wczytaj;", OBSZ)
        self.assertIn("public float Zwolnij => Ciezki ? Mathf.Min(zwolnij, CiezkiZwolnij) : Mathf.Min(zwolnij, wczytaj + ZapasZwolnienia);", OBSZ)
        self.assertIn("o.odleglosc < zasieg", OBSZ)
        self.assertIn("float zasieg = start ? Mathf.Min(o.Wczytaj, StartPromien) : o.Wczytaj;", OBSZ)
        self.assertIn("o.odleglosc > o.Zwolnij", OBSZ)
        self.assertIn("if (o != null && o != doWczytania && o.wczytany && o.Ciezki && !o.granice.Contains(p) && !Trzymane.Contains(o.scena))", OBSZ)

    def test_budget_from_the_phone_and_room_made_first(self):
        self.assertIn("BudzetMb = Mathf.Clamp(SystemInfo.systemMemorySize * 2 / 5, 1200, 3600);", OBSZ)
        self.assertIn("(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() + (long)Texture.currentTextureMemory) / (1024 * 1024)", OBSZ)
        g = OBSZ[OBSZ.index("if (pelno)"):]
        # swept before the memory is read again, then the farthest area the player is not in goes, then a far one waits
        self.assertLess(g.index("if (pilneSprzatanie) { StartCoroutine(Sprzataj()); return; }"), g.index("Obszar zbedny = null;"))
        self.assertIn("o.wczytany && !o.granice.Contains(p) && o.odleglosc > BliskoZawsze && !Trzymane.Contains(o.scena)", g)
        self.assertLess(g.index("StartCoroutine(Zwolnij(zbedny)); return;"), g.index("doWczytania = null;"))
        self.assertIn("doWczytania != null && !doWczytania.granice.Contains(p) && doWczytania.odleglosc > BliskoZawsze", g)
        # never in the review player (every area must load there)
        self.assertIn("if (!Wszystko)", OBSZ)

    def test_android_low_memory_and_the_log(self):
        self.assertIn("void OnEnable() { Application.lowMemory += NiskaPamiec; }", OBSZ)
        self.assertIn("void OnDisable() { Application.lowMemory -= NiskaPamiec; }", OBSZ)
        self.assertIn("bool pelno = mem > BudzetMb || Time.unscaledTime < niskaDo;", OBSZ)
        self.assertIn('BraxStartLog.Etap("8 pamięć " + mem + "/" + BudzetMb + " MB · zwalniam "', OBSZ)
        self.assertIn('BraxStartLog.Etap("8 pamięć · budżet obszarów "', OBSZ)
        self.assertIn("pilneSprzatanie = false; ostatnieSprzatanie = Time.unscaledTime;", OBSZ)


if __name__ == "__main__":
    unittest.main()
