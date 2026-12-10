"""MIASTO MISTRZÓW - PULS: the owner's party speakers in place of the PA from code (10.12.2026 04:52: "Masz tutaj głośniki, które
masz podmienić w tej imprezie Puls, co mamy. I mają być większe, mniejsze, masz ładnie porozmieszczać i przy głośniku ma być
zawsze głośniej"). Reads files only; never starts Unity, Blender or a build."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PULS = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs").read_text(encoding="utf-8")
NARZ = (ROOT / "unity-tools/mistrzowie/glosniki/glosniki_01.py").read_text(encoding="utf-8")
PACZKA = ROOT / "unity-city/Prywatne/braxhorn-sklep-glosniki-01"


class Narzedzie(unittest.TestCase):
    def test_membrany_na_obreczy(self):
        # his cones keep their own objects, their origin on the rim's middle (glTF +Z = Blender -Y: the least y), Z out
        self.assertIn('membrany = [x for x in meshe() if x.name.upper().startswith("MEMBRANE")]', NARZ)
        self.assertIn("c = Vector(((l.x + h.x) * .5, l.y, (l.z + h.z) * .5))", NARZ)
        self.assertIn('bpy.ops.object.origin_set(type="ORIGIN_CURSOR")', NARZ)
        self.assertIn('korpus = zlacz(reszta, "BX_Korpus")', NARZ)                  # one body, not a hundred parts
        self.assertIn("OBRAZ = 1024", NARZ)
        self.assertIn('eksport(out / (key + "_lod1.glb"), [calosc])', NARZ)


class Paczka(unittest.TestCase):
    def test_zaszyfrowana(self):
        m = json.loads((PACZKA / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], "glosniki_01")
        for k in ("pulse_1200", "thunder_xl", "stage_1800"):
            for f in (k + ".glb", k + "_lod1.glb", k + ".json"):
                self.assertIn("glosniki_01/" + f, m["files"])
        for part in m["parts"]:
            self.assertNotEqual((PACZKA / part["name"]).read_bytes()[:4], b"glTF")
        self.assertFalse(list(PACZKA.glob("*.glb")))


class Sala(unittest.TestCase):
    def test_zamiast_nagłośnienia_z_kodu(self):
        i = PULS.index("static void Naglosnienie(BraxChampionsMeshBatch b)")
        cialo = PULS[i:PULS.index("var lista = BraxChampionsPulsEfekty.Playlista();", i)]
        self.assertIn("if (!GlosnikiWlasciciela(b))", cialo)                       # his speakers, else the PA from code
        self.assertIn("Kolumna(b, Glowna,", cialo)                                   # (the fallback kept)

    def test_wieksze_mniejsze(self):
        g = PULS[PULS.index("static bool GlosnikiWlasciciela("):PULS.index("static Transform GlosnikWlasciciela(")]
        skale = re.findall(r'GlosnikWlasciciela\("(\w+)",.*?, ([\d.]+)f, (?:true|false), "', g, re.S)
        self.assertEqual(sorted(set(float(s) for _, s in skale)), [1.0, 1.6, 2.0, 2.3])   # four sizes
        self.assertEqual({m for m, _ in skale}, {"stage_1800", "thunder_xl", "pulse_1200"})
        self.assertIn("ZawieszenieSztywne(b, pL, pP, przod, linaDo);", g)                 # the big ones hung rigid
        self.assertIn('foreach (float x in new[] { 11f, 16f, 24f, 29f }) Wypelnienie(x, 7.72f,', g)

    def test_glosniej_przy_glosniku_i_membrany(self):
        g = PULS[PULS.index("static Transform GlosnikWlasciciela("):PULS.index("/// <summary>A stack (x SkalaStosu")]
        self.assertIn("zrodla.Add(t.TransformPoint(new Vector3(0f, p.wysokosc * .5f, p.przod)) / K);", g)   # every one a source
        self.assertIn("mz.przyGlosniku = 1.8f;", PULS)                                                     # loud by any of them
        self.assertIn("mz.glosniki = zrodla.Select(v => v * K).ToArray();", PULS)
        self.assertIn('if (x.name.StartsWith("MEMBRANE", StringComparison.OrdinalIgnoreCase))', g)
        self.assertIn("membrany.Add(x); skoki.Add(1f); pasma.Add(0); Membran++;", g)
        self.assertIn("grupa.SetLODs(new[] { new LOD(.18f, lod0), new LOD(.008f,", g)


if __name__ == "__main__":
    unittest.main()
