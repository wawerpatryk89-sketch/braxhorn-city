"""MIASTO MISTRZÓW - 5.12.2026 (owner, APK 88): "animacja wsiadania do samochodu jest tragiczna i do tego animacja jazdy na
kładzie", "wsiadanie, wysiadanie i prowadzenie", "wszystko ma być zrobione perfekcyjnie", "parametry miasta, żeby wszystko było jak
najbardziej realistyczne". Static checks of the behaviour in the code (no Unity here). Nothing new is animated: the owner's clips."""
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"


def src(rel):
    return (A / rel).read_text(encoding="utf-8")


def method(text, header):
    i = text.index(header)
    depth, j, started = 0, i, False
    while j < len(text):
        if text[j] == "{": depth += 1; started = True
        elif text[j] == "}":
            depth -= 1
            if started and depth == 0: return text[i:j + 1]
        j += 1
    raise AssertionError("no body: " + header)


class Pomiar(unittest.TestCase):
    def test_the_clips_are_measured_on_braxs_rig_and_the_pose_restored(self):
        c = src("Editor/Mistrzowie/BraxChampionsCarClips.cs")
        self.assertIn("Analiza(animation, targets);", method(c, "public static void Attach("))
        a = method(c, "static void Analiza(")
        self.assertIn("const int N = 48;", a)
        self.assertIn("c.SampleAnimation(animation.gameObject", a)
        self.assertIn("finally", a)
        self.assertIn("wszystkie[i].localRotation = obroty[i];", a)                 # the rig as it was
        self.assertIn("BraxBuildQuality.Warn(", a)                                  # a failure never stops the build
        self.assertNotIn("SetEditorCurve", a)                                       # no clip is changed

    def test_the_data_component_has_its_own_fixed_guid(self):
        self.assertIn("public sealed class BraxPojazdRuch : MonoBehaviour", src("Mistrzowie/BraxPojazdRuch.cs"))
        meta = src("Mistrzowie/BraxPojazdRuch.cs.meta")
        guid = re.search(r"guid: ([0-9a-f]{32})", meta).group(1)
        n = sum(1 for f in A.rglob("*.meta") if guid in f.read_text(encoding="utf-8", errors="ignore"))
        self.assertEqual(n, 1)


class Samochod(unittest.TestCase):
    CAR = src("Mistrzowie/BraxChampionsCar.cs")

    def test_brax_walks_to_the_door_and_turns_where_the_clip_begins(self):
        b = method(self.CAR, "IEnumerator Board(")
        self.assertIn("yield return DoDrzwi(p, doorApproach.position, yawKorzenia + obrotStart);", b)
        self.assertIn('p.clips.CrossFade("Walk"', method(self.CAR, "IEnumerator DoDrzwi("))

    def test_no_glide_no_sinking_no_jump_onto_the_seat(self):
        b = method(self.CAR, "IEnumerator Board(")
        self.assertNotIn("Vector3.Lerp(start, Vector3.Lerp(door, seatedRoot, t), t)", b)       # the old glide
        self.assertIn("podloze + korzenBiodra * BraxPojazdRuch.Probka(biodra, f, 1f)", b)      # the feet on the ground
        self.assertIn("Gladko(siadaOd, siadaDo, f)", b)                                         # the hips down with the knees

    def test_a_hinged_door_opens_while_the_hand_pulls_it(self):
        b = method(self.CAR, "IEnumerator Board(")
        self.assertIn("if (!drzwiOtwarte && f >= drzwiOtworzOd)", b)
        self.assertIn("StartCoroutine(MoveDoor(-65f", b)
        self.assertIn("bool DrzwiZawiasowe => doorHinge && Mathf.Abs(Vector3.Dot(doorAxis.normalized, Vector3.up)) > .7f;", self.CAR)

    def test_no_spin_at_either_end(self):
        b = method(self.CAR, "IEnumerator Board(")
        self.assertIn("float yawKorzenia = yawSiedzenia - obrotKoniec;", b)
        self.assertIn("yawKorzenia + obrotKoniec * Mathf.Clamp01(czas / .3f)", b)
        e = method(self.CAR, "IEnumerator Exit(")
        self.assertNotIn("Quaternion.LookRotation(transform.forward, Vector3.up)", e)           # the old snap at the end
        self.assertIn("yawKorzenia + obrotKoniec * Mathf.Clamp01(czas / .3f)", e)
        self.assertIn("BraxPose.Get(p).Set(BraxPose.Mode.None, null);", e)                      # the hands let go

    def test_the_hands_hold_and_turn_the_wheel(self):
        self.assertIn("pose.Set(BraxPose.Mode.Auto, transform); pose.klip = true; pose.SetGrips(chwytL, chwytP);", self.CAR)
        self.assertIn("kolo.localRotation = koloSpoczynek * Quaternion.AngleAxis(-steerInput * kierownicaObrot, Vector3.forward);", self.CAR)
        self.assertIn("BraxPose.Get(p).Set(BraxPose.Mode.None, null);", method(self.CAR, "public void EmergencyExit("))


class Poza(unittest.TestCase):
    def test_the_pose_is_r1s_with_the_drivers_grips(self):
        p = src("Claude/BraxPose.cs")
        self.assertIn("public enum Mode { None, Ride, Sit, Lie, Drink, Ster, Kierowca, Hulajnoga, Auto, Klad }", p)
        self.assertIn("static void DlonNaUchwyt(", p)
        self.assertIn("|| mode == Mode.Auto)", p)
        self.assertIn("public void SetGrips(Transform left, Transform right)", p)


class Klad(unittest.TestCase):
    K = src("Mistrzowie/BraxChampionsKlad.cs")

    def test_the_hands_on_the_bars_ends(self):
        w = method(self.K, "void Wsiadz(")
        self.assertIn("pozaKladu.Set(BraxPose.Mode.Klad, transform);", w)
        self.assertIn("pozaKladu.StopyNaPodestach(podestL, podestP);", w)
        self.assertIn("pozaKladu.SetGrips(chwytL, chwytP);", w)
        g = src("Editor/Mistrzowie/BraxChampionsKlady.cs")
        self.assertIn('Punkt(klad.kierownica, "Chwyt lewy", p[0])', g)
        self.assertIn('Punkt(klad.transform, "Podest lewy", p[2])', g)
        self.assertIn("Podest(body, m, -1), Podest(body, m, 1)", g)
        self.assertIn("Chwyt(bar, -1), Chwyt(bar, 1)", g)
        self.assertIn("pozaKladu.StojNaKladzie(pochyl, osadzenie, wyprostWLocie);", self.K)

    def test_smooth_on_and_off(self):
        self.assertIn("StartCoroutine(NaSiodlo(", method(self.K, "void Wsiadz("))
        z = method(self.K, "public bool Zsiadz(")
        self.assertIn("if (!force && isActiveAndEnabled) StartCoroutine(ZSiodla(g, cel, obrotZejscia));", z)
        self.assertIn("using System.Collections;", self.K)

    def test_the_rider_leans_into_the_turn(self):
        self.assertIn("Pochyl();", method(self.K, "void LateUpdate("))
        self.assertIn("* szybko * 13f;", method(self.K, "void Pochyl("))


class Grafika(unittest.TestCase):
    def test_srednia_and_wysoka_as_r1(self):
        g = src("Claude/BraxGrafika.cs")
        s = g[g.index("case Tryb.Srednia:"):g.index("default:", g.index("case Tryb.Srednia:"))]
        self.assertIn("QualitySettings.shadows = ShadowQuality.All;", s)
        self.assertIn("QualitySettings.shadowDistance = 80f; QualitySettings.shadowCascades = 2;", s)
        self.assertIn("QualitySettings.lodBias = 1.25f;", s)
        self.assertIn("SkinWeights.FourBones", s)
        self.assertIn("QualitySettings.shadowDistance = 150f; QualitySettings.shadowCascades = 4;", g)   # 5.12 ZASADA-1 D, as R1


if __name__ == "__main__":
    unittest.main()
