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
        self.assertIn("wszyscyPrzyStole=PodanoDnia==goscieDnia.Length", tick)
        self.assertIn("wszyscyPrzyStole&&g.podano&&!g.Zajety", tick)
        self.assertIn("else if(ZjedzonoDnia==goscieDnia.Length)", tick)
        self.assertIn("if(!g.zjedzone)g.Jedz();else if(!g.wypite)g.Pij();", tick)
        self.assertNotIn("i!=graczDnia", tick)
        self.assertIn("czas>=LiczbaKesow*CzasKesa", self.guest)
        self.assertIn("const int LiczbaKesow=8;", self.guest)   # właściciel 18.12: dłuższy posiłek
        self.assertIn("czas>=3.42f", self.guest)

    def test_director_owns_all_ten_seats_with_no_manual_meal_controls(self):
        start = body(self.meal, "bool RozpocznijPosilekDnia(")
        self.assertIn("graczDnia=BraxObozPlan.Liga.zawodnik", start)
        self.assertIn("brax=nowi[graczDnia]", start)
        self.assertIn("gracz.seat=miejscaDnia[graczDnia].miejsce", start)
        self.assertIn("razem=menu=false", start)
        ui = body(self.card, "void OnGUI(")
        self.assertLess(ui.index("if(PosilekDniaTrwa||brax.Gotowy<1)return;"), ui.index("Guzik("))
        self.assertIn("!PosilekDniaTrwa", body(self.card, "bool WejsciePosilkuGotowe("))
        self.assertNotIn("wyborGraczaPrzyjety", self.meal)
        self.assertNotIn("PotwierdzZamowienie", self.card)
        manual = ui.split("if(!brax.zestaw)",1)[1]
        self.assertIn("dania[danie[0]].miniatura))SprobujZjesc()", manual)
        self.assertIn("napoje[napoj[0]].miniatura))SprobujWypic()", manual)
        self.assertNotIn("Tekst(", manual)
        self.assertNotIn("Guzik(", manual)

    def test_five_facing_pairs_clear_central_aisle_and_counter(self):
        director = read("BraxObozTrenerDzien")
        order = [int(i) for i in re.search(r"MiejscaPrzyStolach=\{([0-9,]+)\}", director).group(1).split(',')]
        slots = [(x+dx, z-.93*face, face) for z in (-1.8, 1.4) for x in (-2.7, 2.7)
                 for face in (1, -1) for dx in (-1.008, 0., 1.008)]
        self.assertEqual(len(order), 10)
        self.assertEqual(len(set(order)), 10)
        self.assertEqual(sum(slots[i][0] < 0 for i in order), 4)
        for a,b in zip(order[::2],order[1::2]):
            x,z,f = slots[a]
            u,v,g = slots[b]
            self.assertEqual(f,-g)
            self.assertAlmostEqual(x,u)
            self.assertAlmostEqual(z+f*1.86,v)
            self.assertGreater(abs(x)-.465,.9)
            self.assertLess(max(z,v),0)
        self.assertIn("t.forward*(1.86f*K)", director)
        self.assertIn("KrokDojscia(dt,odKonca:true)", director)
        self.assertIn("if(typPosilku==BraxObozPlan.Posilek.Obiad)arenaZebrana=false", director)

    def test_only_transit_can_be_compressed_between_camera_cuts(self):
        self.assertIn("SkrotDrogi=>WTrasie&&stol.PosilekAutomatyczny", self.chef)
        self.assertIn("stol.SprzatnietoDnia<BraxLigaTabela.Limit-1",self.chef)
        self.assertIn("stol.PodanoDnia>0",self.chef)
        self.assertIn("if(obsluga.SkrotDrogi)return;", self.guest)
        self.assertIn("kamera.Reset();ujecie=id",self.guest)
        self.assertNotIn("Time.timeScale",self.guest+self.chef)
        self.assertIn("if(czas>=3.39f)",self.chef)
        self.assertIn("if(czas>=2.2f)",self.chef)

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
