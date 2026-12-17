"""Owner 7.12 (after APK 95, 16:33): "zrobiłeś jeszcze rafę kolorową, sprawdziłeś? ... Rafę kolorową", "Palmy mają się lepiej
rysować, bo one są łyse z daleka ... trzeba jakoś zagęścić jak da radę", "na kładzie trzeba zrobić, żeby on siedział
normalnie, a stać ma przy wyskokach".

- the reef: eight of the fourteen standing models are museum scans of bleached skeletons (beige, brown). The living colony's
  colours (rafa.json: barwy) go over the scan's own colour map by the material's colour factor, measured against the scan's
  mean colour (barwa_skanu); one template a colour, the species' weight shared. The six coloured models stay as they were;
- the palms: one set of LOD thresholds for every palm of the region (the 6.12 fix covered only the streets and the
  promenade) and fuller fronds on the far levels (a lower alpha cut-off on _LOD1/_LOD2 only);
- the quad: the rider sits on the saddle while the wheels are down and stands on the footboards in the air."""
import colorsys
import json
import re
import unittest
from pathlib import Path

import rafa_sprawdz

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
ED = A / "Editor/Mistrzowie"
RAFA_JSON = json.loads((A / "Source/Mistrzowie/Rafa/rafa.json").read_text(encoding="utf-8"))
BUILD = (ED / "BraxChampionsRafaBuild.cs").read_text(encoding="utf-8")
ASSETY = (A / "Editor/Claude/Region/BraxMiastoAssety.cs").read_text(encoding="utf-8")
POSE = (A / "Claude/BraxPose.cs").read_text(encoding="utf-8")
KLAD = (A / "Mistrzowie/BraxChampionsKlad.cs").read_text(encoding="utf-8")
KLADY = (ED / "BraxChampionsKlady.cs").read_text(encoding="utf-8")

STOI = [m for m in RAFA_JSON["modele"] if m["rodzaj"] not in ("ryba", "plaszczka")]


def lin(c):
    return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4


def gam(c):
    return c * 12.92 if c <= .0031308 else 1.055 * c ** (1 / 2.4) - .055


def hexrgb(h):
    return [int(h[i:i + 2], 16) / 255. for i in (1, 3, 5)]


def nasycenie(rgb):
    return (max(rgb) - min(rgb)) / max(max(rgb), 1e-6)


class RafaKolorowa(unittest.TestCase):
    def test_the_pale_scans_have_living_colours(self):
        barwne = [m for m in STOI if m.get("barwy")]
        self.assertEqual(len(STOI), 14)
        self.assertEqual(len(barwne), 8)
        for m in barwne:
            self.assertLess(nasycenie(m["barwa_skanu"]), .56, m["plik"])           # a pale scan (beige, brown)
            self.assertTrue(2 <= len(m["barwy"]) <= 3, m["plik"])
            self.assertEqual(len(set(m["barwy"])), len(m["barwy"]), m["plik"])
            self.assertIn("barwa żywej kolonii", m["zmiany"])                      # the change named with the licence
        # the six already coloured ones untouched
        self.assertEqual(sorted(m["plik"] for m in STOI if not m.get("barwy")),
                         ["agaricia_agaricites.glb", "corallium_rubrum.glb", "koral_mbari.glb", "koral_rozgaleziony.glb",
                          "koral_thesea.glb", "orbicella_franksi.glb"])

    def test_the_colour_reaches_the_screen(self):
        """the build's Mnoznik (linear, clamped .2-10) over the scan's mean colour: saturated and not dark"""
        lo, hi = (float(x) for x in re.search(r"public const float BarwaMin = (\.\d+)f, BarwaMax = (\d+)f;", BUILD).groups())
        for m in STOI:
            for h in m.get("barwy", []):
                wynik = [gam(min(1., lin(s) * min(hi, max(lo, lin(z) / max(.004, lin(s))))))
                         for s, z in zip(m["barwa_skanu"], hexrgb(h))]
                self.assertGreater(nasycenie(wynik), .42, (m["plik"], h, wynik))
                self.assertGreater(max(wynik), .55, (m["plik"], h, wynik))
                # the living colour's own hue, not the scan's brown
                roznica = abs(colorsys.rgb_to_hsv(*wynik)[0] - colorsys.rgb_to_hsv(*hexrgb(h))[0]) * 360
                self.assertLess(min(roznica, 360 - roznica), 30, (m["plik"], h, wynik))

    def test_one_template_a_colour_sharing_the_species_weight(self):
        self.assertIn("public float[] gora, barwa_skanu; public string[] barwy; }", BUILD)
        self.assertIn("var odmiany = Zywe(root, m, w);", BUILD)
        self.assertIn("wagi.Add(Mathf.Max(.01f, m.waga) / odmiany.Count);", BUILD)
        z = BUILD[BUILD.index("static List<GameObject> Zywe(Transform root, Model m, GameObject w)"):BUILD.index("static Material Zywy(")]
        self.assertIn("if (m.barwy == null || m.barwy.Length == 0) return lista;", z)      # no colours: exactly as it was
        self.assertIn("var o = i < barwy.Count - 1 ? UnityEngine.Object.Instantiate(w, root, false) : w;", z)
        self.assertIn("o.SetActive(false);", z)                                           # a template, never drawn itself
        self.assertIn("if (barwy.Count >= MaxBarw) break;", z)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI RAFA "', z)                     # a bad colour: a warning, no stop
        self.assertNotIn("throw", z)
        self.assertIn("Plamy = Koralowce = Gatunki = Barwne = 0; zywe.Clear();", BUILD)

    def test_only_the_colour_factor_changes(self):
        z = BUILD[BUILD.index("static Material Zywy("):BUILD.index("[Serializable] sealed class StrefaKontroli")]
        self.assertIn('var mat = new Material(src) { name = src.name + " | żywa " + (nr + 1) };', z)
        self.assertIn('mat.SetColor("_Color", new Color(N(stary.r, mnoznik.r), N(stary.g, mnoznik.g), N(stary.b, mnoznik.b), stary.a));', z)
        self.assertIn("BraxZapisAssetu.Utworz(mat, Out + \"/Materials/Rafa/\"", z)
        for no in ("SetTexture", "_MainTex", "_Cutoff", "_Roughness"):
            self.assertNotIn(no, z)
        self.assertIn("Mathf.GammaToLinearSpace(z) / Mathf.Max(.004f, Mathf.GammaToLinearSpace(s)), BarwaMin, BarwaMax)", BUILD)

    def test_the_checker_knows_the_same_rule(self):
        bledy, _, _ = rafa_sprawdz.sprawdz()
        self.assertEqual(bledy, [])
        src = Path(rafa_sprawdz.__file__).read_text(encoding="utf-8")
        self.assertIn('re.fullmatch(r"#[0-9A-Fa-f]{6}", b)', src)
        self.assertIn("barwy bez barwa_skanu", src)


class PalmyPelniejsze(unittest.TestCase):
    def test_every_palm_of_the_region_on_the_same_thresholds(self):
        self.assertIn("public static readonly float[] ProgiPalmy = { .10f, .035f, .008f }, ProgiPalmySzpaler = { .10f, .035f, .012f };", ASSETY)
        wolaja = {"BraxChampionsFoundation.cs": 1, "BraxChampionsArenaFront.cs": 2, "BraxChampionsWiezowce.cs": 1, "BraxChampionsWilleKit.cs": 1,
                  "BraxChampionsWilleDzialki.cs": 2, "BraxChampionsApartments.cs": 1, "BraxChampionsAquaparkTeren.cs": 1}
        for plik, ile in wolaja.items():
            s = (ED / plik).read_text(encoding="utf-8")
            self.assertEqual(s.count("BraxMiastoAssety.LodyPalmy("), ile, plik)
            self.assertNotIn(".25f, .08f, .012f", s.replace("{", "").replace("}", ""), plik)   # the old early drop
            self.assertNotRegex(s, r"LodyZWezlow\([^;]*\.25f,\s*\.08f", plik)

    def test_fuller_fronds_only_on_the_far_levels(self):
        f = ASSETY[ASSETY.index("public static void LodyPalmy(GameObject o, bool szpalerUlicy = false)"):ASSETY.index("static Material LiscZDaleka(Material src)")]
        self.assertIn("LodyZWezlow(o, szpalerUlicy ? ProgiPalmySzpaler : ProgiPalmy);", f)
        self.assertIn("for (int k = 1; k < lods.Length; k++)", f)                     # _LOD0 (the near palm) untouched
        m = ASSETY[ASSETY.index("static Material LiscZDaleka(Material src)"):]
        m = m[:m.index("\n    }\n")]
        self.assertIn("public const float LiscZDalekaProg = .55f, LiscZDalekaMin = .15f;", ASSETY)
        self.assertIn('if (!src || !src.HasProperty("_Cutoff")) return src;', m)
        self.assertIn("if (prog <= LiscZDalekaMin) return src;", m)                   # the trunk (opaque) stays
        self.assertIn('c.SetFloat("_Cutoff", Mathf.Max(LiscZDalekaMin, prog * LiscZDalekaProg));', m)
        self.assertIn("if (liscieZDaleka.TryGetValue(src, out var have) && have) return have;", m)   # one copy a material
        for no in ("SetTexture", "maxTextureSize", "mainTexture"):
            self.assertNotIn(no, m)                                                   # the maps stay


class SiadNaKladzie(unittest.TestCase):
    def setUp(self):
        i = POSE.index("public void StojNaKladzie(")
        self.f = POSE[i:POSE.index("\n    }\n", i)]

    def test_the_quad_gives_its_saddle(self):
        self.assertIn("public Transform siodloKlada;", POSE)
        self.assertIn("public void SiodloKlada(Transform siodlo) { siodloKlada = siodlo; }", POSE)
        w = KLAD[KLAD.index("pozaKladu.StopyNaPodestach(podestL, podestP);"):]
        self.assertIn("pozaKladu.SiodloKlada(siodlo);", w[:400])
        self.assertIn("siodloKlada = null;", POSE)                                    # off the quad: forgotten

    def test_seated_on_the_ground_standing_in_the_air(self):
        self.assertIn("float stoi = siodloKlada ? Mathf.SmoothStep(0f, 1f, wLocie) : 1f;", self.f)
        self.assertIn("biodraSiad = siodloKlada.position + u*(noga*siadBiodra) - r*(noga*.004f*przechyl);", self.f)
        self.assertIn("kierTulowia = Vector3.Slerp(kierSiad, kierStojac, stoi);", self.f)
        self.assertIn("hips.position += Vector3.Lerp(biodraSiad - hips.position, ruch + u*korekta, stoi)*w;", self.f)
        # in the air as before (owner 6.12: the standing pose over a jump)
        self.assertIn("Postawa(dt);", KLAD)
        self.assertIn("if (!ziemia) return 1f;", KLAD)
        self.assertIn("Mathf.SmoothStep(0f, 1f, najazd)", KLAD)
        self.assertIn("float wLocie = Mathf.Clamp01(wyprostWLocie);", self.f)

    def test_the_trunk_leans_until_the_arms_reach_the_bars(self):
        self.assertIn("float kat = 18f;", self.f)
        self.assertIn("for (int proba = 0; proba < 12 && tulow.sqrMagnitude > 1e-6f; proba++)", self.f)
        self.assertIn("if (Vector3.Distance(barkL, uchwytL) <= zasiegL && Vector3.Distance(barkP, uchwytP) <= zasiegP) break;", self.f)
        self.assertIn("kat += 4f;", self.f)

    def test_the_build_measures_both_poses(self):
        self.assertIn("poza.SiodloKlada(klad.siodlo);", KLADY)
        self.assertIn("poza.StojNaKladzie(-13f*skret/klad.maxSkret, 1f, 0f);", KLADY)
        self.assertIn("poza.StojNaKladzie(-13f*skret/klad.maxSkret, 1f, 1f);", KLADY)
        self.assertIn("if (p.bladButowSiadM > .03f || p.bladDloniSiadM > .04f || p.biodraSiadMinM < .05f || p.biodraSiadMaxM > .22f)", KLADY)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI POZYCJA_QUADA_SIAD " + JsonUtility.ToJson(p));', KLADY)   # a warning, no stop


if __name__ == "__main__":
    unittest.main()
