"""Meal ownership/credit/service contracts; no Unity or visual claims."""
from pathlib import Path
import re
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets/Oboz"


def read(name):
    return (ASSETS / (name + ".cs")).read_text(encoding="utf8")


def body(source, signature):
    start = source.index("{", source.index(signature))
    depth, end = 1, start + 1
    while depth:
        depth += (source[end] == "{") - (source[end] == "}")
        end += 1
    return source[start + 1:end - 1]


class WholeRosterMeal(unittest.TestCase):
    def setUp(self):
        self.meal = read("BraxObozPosilekLigi")
        self.guest = read("BraxObozPosilek")
        self.chef = read("BraxObozObsluga")
        self.card = read("BraxObozKarta")

    def test_all_ten_arrive_before_native_models_are_assigned(self):
        start = body(self.meal, "bool RozpocznijPosilekDnia(")
        for gate in ("MoznaJesc(typ)", "liga.ScenaDnia", "liga.GrupaNaMiejscu",
                     "n!=BraxLigaTabela.Limit", "przypisane.Length!=n"):
            self.assertIn(gate, start)
            self.assertLess(start.index(gate), start.index("goscieDnia=nowi"))
        self.assertIn("liga.ModelZawodnika(i)", start)
        self.assertIn("liga.RuchSceny(i)", start)
        self.assertIn("numery.Add(m.numer)", start)
        self.assertIn("BraxLigaTabela.Id[i],true", start)
        self.assertNotIn("nyxa.ramka", start)

    def test_missing_models_block_but_missing_thumbnails_do_not(self):
        validate = body(self.meal, "bool ZrodlaPosilku(")
        for needed in ("szablon", "pustyTalerz", "pustaSzklanka", "obsluga.Gotowa",
                       "dania.Length==0", "napoje.Length==0", "!p.model", "!p.kes"):
            self.assertIn(needed, validate)
        self.assertNotIn("miniatura", validate)
        self.assertIn("if(p.miniatura)GUI.DrawTexture", self.card)
        order = body(self.meal, "void PodajPosilekDnia(")
        self.assertIn("%dania.Length", order)
        self.assertIn("%napoje.Length", order)
        self.assertNotRegex(order, r"%\s*[459]")

    def test_only_completed_real_food_and_drink_can_credit_an_athlete(self):
        tick = body(self.meal, "void KrokPosilkuDnia(")
        credit = tick.index("BraxObozPlan.ZjedzPosilek(i,rodzajPosilku)")
        receipt_gate = tick.index("!zapisanoDnia[i]&&g.podano&&g.zjedzone&&g.wypite")
        self.assertLess(receipt_gate, credit)
        # Completion is event/state based; elapsed time in this controller
        # merely seats the actors and never substitutes for eating a meal.
        self.assertNotRegex(tick, r"(?:czas|timeout|Time\.time)\s*[><]")
        self.assertIn("g.podano=true", body(tick, "if(obsluga.Podano)"))
        self.assertIn("i!=graczDnia&&g.podano&&!g.Zajety", tick)
        self.assertIn("czas>=3*CzasKesa", self.guest)
        self.assertIn("czas>=3.42f", self.guest)

    def test_player_input_is_not_auto_eaten_or_forced_to_brax(self):
        start = body(self.meal, "bool RozpocznijPosilekDnia(")
        self.assertIn("graczDnia=BraxObozPlan.Liga.zawodnik", start)
        self.assertIn("brax=nowi[graczDnia]", start)
        self.assertIn("gracz.seat=miejscaDnia[graczDnia].miejsce", start)
        ui = body(self.card, "void RysujPosilekDnia(")
        self.assertIn('"ZJEDZ"', ui)
        self.assertIn('"WYPIJ"', ui)
        self.assertNotIn("ZAMÓW PONOWNIE", ui)

    def test_tray_does_not_move_during_empty_handed_cleanup_approach(self):
        pickup = body(self.chef, "bool Sprzatnij(")
        self.assertIn("naczyniaWRekach=false", pickup)
        self.assertIn("odbiorNaczyn=zestaw.position", pickup)
        self.assertNotIn("taca.position=", pickup)
        self.assertNotIn("taca.localPosition=", pickup)
        tick = body(self.chef, "void LateUpdate(")
        self.assertIn("if(taca && (!sprzata||naczyniaWRekach))", tick)
        self.assertIn("if(czas>=.72f)naczyniaWRekach=true", tick)
        self.assertIn("etap==Etap.Powrot && sprzata && naczyniaWRekach", tick)

    def test_cleanup_reaches_the_counter_before_scene_completion(self):
        tick = body(self.chef, "void LateUpdate(")
        self.assertIn("sprzata&&taca?Etap.Odlozenie:Etap.Wolna", tick)
        putdown = tick[tick.index("else if(etap==Etap.Odlozenie)"):]
        self.assertLess(putdown.index("taca.position=sala.TransformPoint(podajnik)"),
                        putdown.index("Odebrano=true"))
        scene = body(self.meal, "void KrokPosilkuDnia(")
        self.assertIn("sprzatanieDnia>=0&&obsluga.Odebrano&&obsluga.Wolna", scene)
        self.assertIn("Array.TrueForAll(sprzatnietoDnia,x=>x)&&obsluga.Wolna", scene)
        self.assertIn("BraxObozPlan.WszyscyPoPosilku(rodzajPosilku)", scene)

    def test_original_fork_returns_before_destroying_temporary_tray(self):
        cleanup = body(self.guest, "void PrzygotujSprzatanie(")
        self.assertIn("widelec.SetParent(zestaw,false)", cleanup)
        release = body(self.guest, "void Zwolnij(")
        self.assertLess(release.index("widelec.SetParent(rodzicSztuccow,false)"),
                        release.index("Destroy(zestaw.gameObject)"))
        self.assertIn("else if(!sprzatany)", self.guest)

    def test_shared_authored_table_settings_are_restored_once(self):
        start = body(self.meal, "bool RozpocznijPosilekDnia(")
        end = body(self.meal, "void ZakonczPosilekDnia(")
        self.assertIn("if(!zastawaDnia.ContainsKey(z))", start)
        self.assertIn("z.gameObject.activeSelf", start)
        self.assertIn("para.Key.gameObject.SetActive(para.Value)", end)
        self.assertIn("zastawaDnia.Clear()", end)

    def test_pause_resume_and_saved_credit_keep_real_progress(self):
        tick = body(self.meal, "void KrokPosilkuDnia(")
        self.assertLess(tick.index("gracz.Paused"), tick.index("g.Pozuj()"))
        for check in ("BraxObozPlan.Oboz!=obozPosilku", "BraxObozPlan.Dzien!=dzienPosilku",
                      "BraxObozPlan.Liga.zawodnik!=graczDnia"):
            self.assertIn(check, tick)
        start = body(self.meal, "bool RozpocznijPosilekDnia(")
        self.assertIn("BraxObozPlan.PosilekZjedzony(i,typ)", start)
        self.assertNotIn("ZjedzPosilek", body(self.meal, "void ZakonczPosilekDnia("))
        self.assertIn("void OnDisable()=>Wyczysc();", self.guest)

    def test_one_seated_sampler_precedes_hands_and_preserves_new_hit(self):
        tick = body(self.meal, "void KrokPosilkuDnia(")
        self.assertLess(tick.index("motion.PozaOdpoczynku("), tick.index("g.Pozuj()"))
        self.assertNotIn("PrzywrocSpoczynek", tick)
        self.assertIn("if(!pozycjaLigi)", self.guest)
        self.assertIn("if(PosilekDniaTrwa){KrokPosilkuDnia();return;}", self.guest)


if __name__ == "__main__":
    unittest.main()
