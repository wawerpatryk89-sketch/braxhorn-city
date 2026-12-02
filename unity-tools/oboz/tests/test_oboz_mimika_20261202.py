"""OBÓZ — mimika na geometrii (2.12.2026): Brax i Nyxa (dane z eksport.py), trener z paczki V4 od GPT. Testy statyczne bez Unity.

Pilnują zachowania: dane twarzy są spójne i pasują do siatki Areny v271 (liczba wierzchołków, zakresy indeksów, długości
tablic), import postaci zakłada mimikę po standardzie wyglądu, brak danych nie zatrzymuje buildu, trener woli paczkę
z mimiką, ruch twarzy ma mruganie i mówienie.
"""
import importlib.util
import json
import sys
import unittest
from pathlib import Path

R = Path(__file__).resolve().parents[3]
TWARZ = R / "unity-tools/oboz/twarz"
ED = R / "unity-city/Assets/Editor/Oboz"
RT = R / "unity-city/Assets/Oboz"
WIERZCHOLKI = {"BRAX": 57972, "NYXA": 67542}
SCHEMAT = {"BRAX": 2, "NYXA": 2}          # Brax: mimika v2 (2.12, po uwagach właściciela: zęby bez przerw, równa krawędź warg)

spec = importlib.util.spec_from_file_location("owner_trainer_assets_m", R / "unity-tools/oboz/owner_trainer_assets.py")
T = importlib.util.module_from_spec(spec)
sys.modules["owner_trainer_assets_m"] = T
spec.loader.exec_module(T)


class Mimika(unittest.TestCase):
    def test_dane_twarzy_spojne(self):
        for kto, n in WIERZCHOLKI.items():
            d = json.loads((TWARZ / ("twarz_" + kto + ".json")).read_text("utf-8"))
            self.assertEqual((d["schema"], d["kto"], d["wierzcholki"]), (SCHEMAT[kto], kto, n))
            self.assertIn("model.bytes sha256", d["zrodlo"])
            m = len(d["dod_kosc"])
            self.assertGreater(m, 1000, kto + ": brak wnętrza pyska / zębów / powiek")
            for k, w in (("dod_v", 3), ("dod_n", 3), ("dod_uv", 2), ("dod_jaw", 3), ("dod_blink", 3)):
                self.assertEqual(len(d[k]), m * w, kto + " " + k)
            self.assertEqual(len(d["jaw_d"]), len(d["jaw_i"]) * 3)
            self.assertTrue(all(0 <= i < n for i in d["jaw_i"]))
            self.assertTrue(all(0 <= k < n for k in d["dod_kosc"]), "wagi dodatków z wierzchołków twarzy")
            self.assertEqual(len(d["dod_tri"]) % 3, 0)
            self.assertTrue(all(0 <= i < m for i in d["dod_tri"]))
            self.assertEqual(len(d["atlas"]) % 3, 0)
            self.assertTrue(all(0.0 <= u <= 1.0 for u in d["dod_uv"]))
            self.assertEqual(len(d["probki_v"]), len(d["probki_i"]) * 3)
            self.assertGreater(len(d["jaw_i"]), 150, kto + ": żuchwa bez wierzchołków")
            self.assertGreaterEqual(d["otwarcie_mm"], 25.0, kto + ": pysk otwiera się za mało (właściciel 2.12: 1,5 cm za mało)")
            # powieki mają ruch (Blink), wnętrze pyska ma ruch z żuchwą
            self.assertTrue(any(abs(x) > 1e-4 for x in d["dod_blink"]))
            self.assertTrue(any(abs(x) > 1e-4 for x in d["dod_jaw"]))

    def test_brax_v2_linia_warg_i_zeby(self):
        """Schemat 2: trójkąty skóry na linii warg zastąpione podzielonymi (równa krawędź), nowa skóra ma UV tekstury,
        wagi z wierzchołków siatki i ruch z żuchwą; zęby w rzędzie po łuku; dodatki w rozsądnym budżecie wierzchołków."""
        d = json.loads((TWARZ / "twarz_BRAX.json").read_text("utf-8"))
        n = d["wierzcholki"]; ms = len(d["skora_kosc"])
        self.assertGreater(len(d["skora_usun"]), 10)
        self.assertEqual(len(set(d["skora_usun"])), len(d["skora_usun"]))
        self.assertTrue(all(0 <= t * 3 + 2 < n for t in d["skora_usun"]))
        for k, w in (("skora_v", 3), ("skora_n", 3), ("skora_uv", 2), ("skora_jaw", 3), ("skora_blink", 3)):
            self.assertEqual(len(d[k]), ms * w, k)
        self.assertTrue(all(0 <= k < n for k in d["skora_kosc"]))
        self.assertEqual(len(d["skora_tri"]) % 3, 0)
        self.assertTrue(all(0 <= i < ms for i in d["skora_tri"]))
        self.assertGreaterEqual(len(d["skora_tri"]) // 3, len(d["skora_usun"]) * 3, "każdy usunięty trójkąt → 3 podzielone")
        self.assertTrue(any(abs(x) > 1e-3 for x in d["skora_jaw"]), "dolna warga rusza się z żuchwą")
        self.assertLess(len(d["dod_kosc"]), 25000, "budżet wierzchołków dodatków (postać gracza na telefonie)")
        m = (ED / "BraxObozMimika.cs").read_text("utf-8")
        for s in ("d.schema != 1 && d.schema != 2", "skora_usun", "usun.Contains(t)", "n + ms + d.dod_tri[i]", "d.skora_kosc[i]",
                  "d.skora_usun ??= new int[0]", "ruch.silaMowy = .6f;"):
            self.assertIn(s, m)
        g = (TWARZ / "twarz_rig2.py").read_text("utf-8")
        self.assertIn("rząd stykających się zębów wzdłuż całego łuku", g)

    def test_import_zaklada_mimike_po_standardzie(self):
        a = (ED / "BraxObozActors.cs").read_text("utf-8")
        i, j = a.find("materiałów BEZ standardu"), a.find("BraxObozMimika.Zaloz(rig, def.id, nazwa)")
        self.assertTrue(0 < i < j, "mimika po standardzie wyglądu postaci")
        m = (ED / "BraxObozMimika.cs").read_text("utf-8")
        for s in ('AddBlendShapeFrame("JawOpen"', 'AddBlendShapeFrame("Blink"', "SetBoneWeights", "BraxBuildQuality.Warn",
                  "_Gladkosc\", 0f", "_MetalMnoznik\", 0f", "probki_i", "../unity-tools/oboz/twarz/"):
            self.assertIn(s, m)
        self.assertNotIn("throw ", m, "brak danych mimiki nie może zatrzymać buildu")

    def test_ruch_twarzy(self):
        r = (RT / "BraxObozTwarzRuch.cs").read_text("utf-8")
        for s in ("public void Mow(float sekundy)", "SetBlendShapeWeight(usta", "SetBlendShapeWeight(mruganie", "Random.Range(2.2f, 5.5f)",
                  "GetOutputData"):
            self.assertIn(s, r)
        for p in ("Editor/Oboz/BraxObozMimika.cs", "Oboz/BraxObozTwarzRuch.cs"):
            self.assertTrue((R / "unity-city/Assets" / (p + ".meta")).is_file(), p + " bez .meta")

    def test_trener_paczka_v4(self):
        self.assertEqual(len(T.spis_v4()), 32)
        self.assertIn("Model/" + T.MODEL_V4, T.spis_v4())
        self.assertEqual(len(T.SHA256_V4), 64)
        b = (ED / "BraxObozTrenerBudowa.cs").read_text("utf-8")
        self.assertIn('ModelMimika = Root + "characters/trener/' + T.MODEL_V4 + '"', b)
        self.assertIn("File.Exists(ModelMimika) ? ModelMimika : ModelBezMimiki", b)
        for s in ('Ksztalt(m, "MouthOpen_V4")', 'Ksztalt(m, "Blink_V4")', "EndsWith(nazwa, StringComparison.Ordinal)", "ZalozMimike(postac);"):
            self.assertIn(s, b)
        o = (R / "unity-tools/oboz/owner_trainer_assets.py").read_text("utf-8")
        self.assertLess(o.find("(NAME_V4, BYTES_V4), (NAME, BYTES)"), len(o))
        self.assertGreater(o.find("(NAME_V4, BYTES_V4), (NAME, BYTES)"), 0, "paczka z mimiką ma pierwszeństwo")


if __name__ == "__main__":
    unittest.main()
