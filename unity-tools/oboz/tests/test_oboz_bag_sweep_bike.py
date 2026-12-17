"""Contracts for free strikes, NPC bike support and the actual Unity review fixtures."""
from pathlib import Path
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"


def source(path):
    return (ASSETS / path).read_text(encoding="utf-8")


class BagAndBike(unittest.TestCase):
    def test_camp_selects_once_after_retargeting_the_visible_athlete(self):
        league = source("Oboz/BraxObozLiga.cs")
        late = league.split("void LateUpdate()", 1)[1]
        self.assertLess(late.index(".Pokaz("), late.index("RozliczWorekGracza();"))
        free = league.split("void RozliczWorekGracza()", 1)[1].split("void LateUpdate()", 1)[0]
        for token in ("Gracz.SwobodnyCios", "Gracz.BezPrzesuniecia", "ModelZawodnika(gra)",
                      "new BraxPojedynek3D.ContactBones(model)", "czas<poprzedniCzasCiosu",
                      "!trafionyWorek", "swing.Open(", "poprzedniePunkty[n]", "kostka.position"):
            self.assertIn(token, free)
        self.assertEqual(free.count("kontakt.Zastosuj("), 1)
        self.assertLess(free.rindex("kontakt.Sprawdz("), free.index("kontakt.Zastosuj("))

    def test_legacy_distance_event_cannot_duplicate_a_camp_contact(self):
        bag = source("Claude/Runtime/BraxWorek.cs")
        old = bag.split("void Cios(", 1)[1].split("static float Wejscie(", 1)[0]
        self.assertLess(old.index("if(pauseWith)return;"), old.index("TryStrike("))
        stations = source("Oboz/BraxObozLigaZajecia.cs")
        self.assertLess(stations.index("bag.pauseWith=walka.gracz;"),
                        stations.index("if(!PodejscieDoWorka("))
        contact = bag.split("float Przeciecie(", 1)[1].split("public bool StrikeFromNpc", 1)[0]
        for token in ("przedRuchem.MultiplyPoint3x4(od)", "korpus.center", "korpus.height",
                      "korpus.radius", "t>=pierwszy", "Worek=null", "TrafionyPrzezGracza?.Invoke("):
            self.assertIn(token, contact)
        self.assertNotIn("TryStrike(", contact)

    def test_unity_fixture_exercises_capsule_bounds_order_and_single_dispatch(self):
        fixture = source("Editor/Oboz/BraxObozTrainingRegression.cs")
        for token in ("Sweep(start+above,finish+above)", "Sweep(start+side,finish+side,true)",
                      "Sweep(inside,start)", "Sweep(inside,body.center)", "Sweep(finish,start)",
                      "strike.Worek==bag", "events==1", "finally{BraxWorek.TrafionyPrzezGracza-=Record;"):
            self.assertIn(token, fixture)

    def test_bike_requires_four_contacts_and_no_credit_on_failure(self):
        stations = source("Oboz/BraxObozLigaZajecia.cs")
        bike = stations.split("static bool PrzygotujRower(", 1)[1].split("#if UNITY_EDITOR", 1)[0]
        self.assertEqual(bike.count("ChwytSprzetu(slot,"), 2)
        self.assertEqual(bike.count("ProwadzNoge(motion,"), 2)
        self.assertEqual(bike.count(".sharedMesh.bounds.max.y"), 2)
        self.assertIn("palce.position-kostka.position", bike)
        self.assertIn("if(!PodparcieRoweru(state,motion,phase))state.blednaPodpora=true;", stations)
        scoring = stations.split("ProbkujStanowisko(i,motion.Dlugosc", 1)[1]
        self.assertLess(scoring.index("if(state.blednaPodpora)return false;"),
                        scoring.index("BraxObozPlan.ZapiszProbe("))

    def test_retry_excludes_failed_bike_and_respects_player_and_retry_window(self):
        stations = source("Oboz/BraxObozLigaZajecia.cs")
        self.assertEqual(stations.count("BladRoweru(i);"), 2)
        self.assertIn("++state.ustawienieRoweru<RozstawRoweru.Length", stations)
        self.assertIn("state.wstrzymanyRower=state.miejsce", stations)
        self.assertIn("slot.obiekt==state.wstrzymanyRower.obiekt)continue;", stations)
        self.assertNotIn("if(proba==P.Rower&&state.wstrzymanyRower!=null)return false;", stations)
        self.assertIn("state.ponowRowerPo=Time.time+25f;", stations)
        self.assertIn("Time.time>=state.ponowRowerPo||ZajetePrzezGracza(state.wstrzymanyRower)", stations)
        self.assertIn("state.wstrzymanyRower=null;state.ustawienieRoweru=0;", stations)
        self.assertIn("if(ZajetePrzezGracza(slot))", stations)
        failure = stations.split("void BladRoweru(", 1)[1].split("bool WybierzMiejsce(", 1)[0]
        self.assertNotIn("ZapiszProbe", failure)
        self.assertNotIn("Energia", failure)

    def test_additive_validation_restores_the_original_scene_before_export(self):
        for file, local in (("BraxObozBuild", "scene"), ("BraxObozContentBase", "loaded")):
            review = source("Editor/Oboz/" + file + ".cs").split(
                "EditorSceneManager.OpenScene(BraxObozActors.ScenePath, OpenSceneMode.Additive)", 1)[1]
            with self.subTest(file=file):
                active = review.index("SceneManager.SetActiveScene(" + local + ")")
                check = review.index("BraxObozValidation.Check(")
                cleanup = review.index("finally", check)
                self.assertLess(active, check)
                self.assertLess(cleanup, review.index("SceneManager.SetActiveScene(previous)", cleanup))
                self.assertNotIn("SaveScene(", review[:cleanup])

    def test_editor_samples_a_complete_rotation_only_on_disposable_copies(self):
        report = source("Editor/Oboz/BraxObozValidation.cs")
        for token in ("liga.modele.Length!=10", "i<liga.modele.Length", "Instantiate(st,frame.transform,false)",
                      "Instantiate(zrodlo.transform,rodzic,false)", "SprawdzObrotRoweru(kopia,ruch)",
                      "finally{UnityEngine.Object.DestroyImmediate(frame);}", "rowerNpc=rowerNpc.ToArray()"):
            self.assertIn(token, report)
        review = source("Oboz/BraxObozLigaZajecia.cs").split("public static string SprawdzObrotRoweru", 1)[1].split("#endif", 1)[0]
        for token in ("const int n=48", "k<=n", "PrzygotujRower(state)", "PodparcieRoweru(state,motion,phase)"):
            self.assertIn(token, review)
        self.assertNotIn("ZapiszProbe", review)


if __name__ == "__main__":
    unittest.main()
