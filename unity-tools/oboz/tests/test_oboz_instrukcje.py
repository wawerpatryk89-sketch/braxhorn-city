"""Cross-component contracts for per-activity cards and camp input ownership.

InstructionSimulation.cs executes the modal itself. These checks cover the
entry points and authored mechanic values that the isolated harness substitutes.
"""
from pathlib import Path
import re
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"


def source(name):
    return (ASSETS / "Oboz" / (name + ".cs")).read_text(encoding="utf8")


def body(text, signature):
    start = text.index("{", text.index(signature))
    depth = 1
    for pos in range(start + 1, len(text)):
        depth += (text[pos] == "{") - (text[pos] == "}")
        if not depth:
            return text[start + 1:pos]
    raise AssertionError("unclosed method " + signature)


class PerActivityInstructions(unittest.TestCase):
    def test_dialogue_fixture_matches_each_real_athlete_identity(self):
        table = source("BraxLigaTabela")
        fixture = (ASSETS.parents[1] / "unity-tools/oboz/tests/DialogueSimulation.cs").read_text(encoding="utf8")
        for key in ("Id", "Imiona"):
            pattern = r"string\[\]\s+" + key + r"\s*=\s*\{([^}]+)\}"
            expected = re.findall(r'"([^\"]+)"', re.search(pattern, table).group(1))
            actual = re.findall(r'"([^\"]+)"', re.search(pattern, fixture).group(1))
            self.assertEqual(actual, expected)

    def test_each_live_station_program_has_its_own_profile(self):
        station = source("BraxObozTrainingStation")
        program = body(station, "public static Seria Program")
        motions = set(re.findall(r'new Seria\(.*?,"([A-Z_]+)"\)', program))
        instructions = source("BraxObozInstrukcja")
        mapping = body(instructions, "public static Profil DlaStanowiska")
        for motion in motions:
            with self.subTest(motion=motion):
                self.assertIn('case "' + motion + '":', mapping)
        self.assertGreater(len(motions), 12)
        self.assertIn("Typ.Plotki:Typ.Skrzynie", mapping)
        self.assertIn("Typ.Tarcze", mapping)
        self.assertIn("throw new InvalidOperationException", mapping)

    def test_card_precedes_state_cost_or_animation_at_all_station_entries(self):
        for name, method, mutation in [
            ("BraxObozTrainingStation", "bool Zacznij(", "BraxStatystyki.MaEnergie"),
            ("BraxObozCwiczenie", "public bool Wykonaj(", "ZnajdzKosci()"),
            ("BraxObozWahadlo", "public bool Wykonaj(", "BraxStatystyki.MaEnergie"),
            ("BraxObozBieznia", "public bool Wykonaj(", "exit=p"),
            ("BraxObozWyscig", "public bool Wykonaj(", "RozpocznijBieg("),
        ]:
            with self.subTest(component=name):
                start = body(source(name), method)
                self.assertLess(start.index("BraxObozInstrukcja.Przed"), start.index(mutation))
                self.assertLess(start.index("Kontekst("), start.index("BraxObozInstrukcja.Przed"))
        race=source("BraxObozWyscig")
        scheduled=body(race,"public bool RozpocznijSerieDnia(")
        self.assertNotIn("BraxObozInstrukcja.Przed",scheduled)
        self.assertIn("BraxObozHarmonogram.SeriaBiegu", scheduled)
        self.assertIn("RozpocznijBieg(ids,pasy,true)",scheduled)
        # The manual entry point still waits for the player's request.
        self.assertIn("BraxObozInstrukcja.Przed",body(race,"public bool Wykonaj("))
        start=body(race,"bool RozpocznijBieg(")
        self.assertIn("Liga.DrogaDoBiegu",start)
        self.assertNotIn("gracz.TravelTo(",race)
        self.assertIn("gracz.body.enabled=false",start)

    def test_fight_restart_and_mode_change_also_have_cards(self):
        fight = source("BraxObozWalka")
        for method in ("Rozpocznij(BraxObozMiejsceWalki", "ZmienTryb(bool", "PowtorzMecz()"):
            with self.subTest(method=method):
                self.assertIn("BraxObozInstrukcja.Przed", body(fight, method))
        for method in ("void Update()", "void OnGUI()", "void Nacisniety("):
            with self.subTest(method=method):
                self.assertIn("BraxObozInstrukcja.Blokuje(gracz)", body(fight, method))

    def test_touch_keyboard_and_residual_movement_are_blocked_only_in_camp(self):
        player = (ASSETS / "BraxGymPlayer.cs").read_text(encoding="utf8")
        gate = body(player, "public bool BlokadaObozu")
        self.assertIn("ruchy is BraxObozZawodnik", gate)
        self.assertIn("ligaSterowania.ZbiorkaTrwa", gate)
        self.assertIn("BraxObozTablica.Otwarta", gate)
        for method in ("public void MoveInput(", "public void LookInput(", "public void LookDelta(", "public void Command("):
            self.assertIn("BlokadaObozu", body(player, method))
        tick = body(player, "private void Update()")
        self.assertLess(tick.index("if(BlokadaObozu)"), tick.index("simulationTime+=dt"))
        self.assertIn("move=Vector2.zero;speed=vertical=0f;hitPending=jumpPending=false", tick)
        self.assertIn("ruchy.Ruch(0f", tick)  # idle continues during assembly
        controls = source("BraxObozPrzyciski")
        self.assertIn("BlokadaObozu", body(controls, "bool Zajety("))
        self.assertIn("BlokadaObozu", body(controls, "void Nacisniety("))
        self.assertNotIn("Time.timeScale", source("BraxObozInstrukcja"))

    def test_existing_activities_cannot_open_a_bag_card_mid_attempt(self):
        controls = source("BraxObozPrzyciski")
        method = body(controls, "public static bool PrzedWorkiem(")
        for activity in ("BraxMinigra", "BraxObozCwiczenie", "BraxObozWahadlo", "BraxObozBieznia", "BraxObozWyscig"):
            self.assertIn(activity + ".Trwa", method)
        refresh = body(controls, "void OdswiezPodejscieDoWorka()")
        self.assertIn("BraxObozPlan.Dzien", refresh)
        self.assertIn("!PrzyWorku()", refresh)

    def test_card_content_matches_real_trial_counts_and_saved_results(self):
        card = source("BraxObozInstrukcja")
        pads = source("BraxMinigra")
        self.assertIn("new int[12]", pads)
        self.assertIn("SekundyPoleceniaTarcz=3f", pads)
        self.assertIn("12 poleceń, każde trwa pełne 3 s", card)
        self.assertIn("skrzynie?60f:45f", pads)
        self.assertIn("limit 60 s", card)
        self.assertIn("limit 45 s", card)
        treadmill = card.split("case Typ.Bieznia:", 1)[1].split("case Typ.Sprint:", 1)[0]
        self.assertNotRegex(treadmill.upper(), r"JOYST|JOIST|JOJS")
        self.assertIn("LEWY / PRAWY", treadmill)
        self.assertIn("czas w zielonym zakresie", treadmill)
        bag = card.split("case Typ.Gruszka:", 1)[1].split("case Typ.Opona:", 1)[0]
        self.assertIn("nie zapisuje rekordu", bag)
        self.assertIn("niepełna próba nie zalicza całego zadania", card)

    def test_treadmill_minimum_is_elapsed_time_and_score_is_paced_time(self):
        game = source("BraxObozBieznia")
        stop = body(game, "void Stop()")
        seconds = int(re.search(r"if\(seconds>=(\d+)f\)", stop)[1])
        stage = int(re.search(r"StageSeconds=(\d+)f", game)[1])
        self.assertIn("100f*matchedSeconds", stop)
        tick = body(game, "void Tick(")
        self.assertLess(tick.index("if(czekaNaKrok)"), tick.index("seconds+=step"))
        self.assertIn("if(InTempo)matchedSeconds+=step", tick)
        card = source("BraxObozInstrukcja").split("case Typ.Bieznia:",1)[1].split("case Typ.Sprint:",1)[0]
        self.assertIn(f"co najmniej {seconds} s od pierwszego kroku", card)
        self.assertIn(f"co {stage} s", card)
        self.assertIn("czas w zielonym zakresie", card)

    def test_practice_releases_controls_before_returning_without_rewards(self):
        for component,method,release,effect in (
            ("BraxObozCwiczenie","void ZjazdLiny(","Zwolnij();","BraxStatystyki.ZapiszCzasObozu"),
            ("BraxObozCwiczenie","void ZakonczDrazek(","Zwolnij();","BraxStatystyki.ZapiszDrazek"),
            ("BraxObozCwiczenie","void ZakonczSkakanke(","Zwolnij();","BraxStatystyki.ZapiszSkakanke"),
            ("BraxObozWahadlo","void RozliczUnik(","ZakonczSerie();","BraxStatystyki.Dodaj"),
        ):
            with self.subTest(method=method):
                src=source(component)
                start=body(src,"public bool Wykonaj(")
                self.assertIn("new BraxObozPlan.ProbaTreningowa(",start)
                self.assertLess(start.index("proba.Punktowana"),start.index("BraxStatystyki.MaEnergie"))
                settle=body(src,method)
                guard=settle.index("if(!proba.Punktowana)")
                first_return=settle.index("return;",guard)
                self.assertIn(release,settle[guard:first_return])
                for operation in ("BraxObozPlan.Zmierz","BraxStatystyki.ZuzyjEnergie",effect):
                    self.assertLess(first_return,settle.index(operation))
        game=source("BraxObozBieznia")
        stop=body(game,"void Stop()")
        self.assertNotIn("BraxObozPlan.Bieg(",body(game,"void Tick("))
        self.assertIn("proba.Punktowana&&!BraxStatystyki.MaEnergie()",body(game,"public bool Wykonaj("))
        guard=stop.index("if(!proba.Punktowana)return;")
        self.assertLess(stop.index("gracz.PrzywrocPoBiezni()"),guard)
        for operation in ("BraxObozPlan.Bieg(","BraxObozPlan.Zmierz(","BraxStatystyki.ZuzyjEnergie","BraxStatystyki.Dodaj"):
            self.assertLess(guard,stop.index(operation))

    def test_optional_bag_and_partner_cards_use_their_actual_progress(self):
        plan = source("BraxObozPlan")
        circuit = source("BraxObozHarmonogram").split("P[] Obwod",1)[1].split("}",1)[0]
        card = source("BraxObozInstrukcja")
        for kind,task,event in (("Worki","Worki","Worek"), ("Techniki","Technika","Nyxa")):
            with self.subTest(kind=kind):
                self.assertNotIn("P."+task, circuit)
                section = card.split("case Typ."+kind+":",1)[1].split("case Typ.",1)[0]
                self.assertNotIn("planie dnia", section)
                self.assertIn("BraxObozPlan.Postep(BraxObozPlan.Zadanie."+task+")", section)
                self.assertIn("case Zadanie."+task+":",body(plan,"static string Postep("))
                handler = body(plan,"static void "+event+"(")
                self.assertIn("MoznaZapisacProbe(Liga.zawodnik, P."+task+")",handler)
                self.assertIn("PostepLigi(P."+task,handler)

    def test_timed_climb_includes_descent_and_pad_exit_discards_score(self):
        movement = source("BraxObozCwiczenie")
        rope = body(movement,"void AktualizujLine(")
        self.assertLess(rope.index("zegarLiny += dt"),rope.index("if (zjazd)"))
        self.assertIn('ZapiszCzasObozu("LINA",zegarLiny)',body(movement,"void ZjazdLiny("))
        mini = source("BraxMinigra")
        self.assertRegex(body(mini,"void RysujTarcze("),r'"ZAKOŃCZ".*?Przerwij\(\)')
        self.assertIn("instancja.koniec = null",body(mini,"static void Przerwij()"))
        card = source("BraxObozInstrukcja")
        self.assertIn("zatrzymuje się na dole po trzecim",card.split("case Typ.Lina:",1)[1].split("case Typ.",1)[0])
        self.assertIn("ZAKOŃCZ przerywa próbę bez zapisu",card.split("case Typ.Tarcze:",1)[1].split("case Typ.",1)[0])

    def test_station_prompts_and_tournament_draws_match_controls(self):
        card = source("BraxObozInstrukcja")
        self.assertIn("DlaProby(typ,st.Punktowana)",body(card,"public static Profil DlaStanowiska"))
        self.assertIn("Bez zapisu wyniku",body(card,"static Profil DlaProby("))
        self.assertIn("public bool Punktowana => BraxObozPlan.MoznaZapisacProbe",source("BraxObozTrainingStation"))
        self.assertIn('Przycisk(SkokTrasyRect(),"SKOCZ"',source("BraxMinigra"))
        for kind in ("Skrzynie","Plotki"):
            self.assertIn("SKOCZ",card.split("case Typ."+kind+":",1)[1].split("case Typ.",1)[0])
        self.assertIn("bala lub worka",card)
        self.assertIn("drugą stronę",card)
        duel = source("BraxObozWalka")
        self.assertIn("dzienMeczu == 7 && BraxObozPlan.Liga.formatTurnieju == 2 && playerWins == opponentWins",duel)
        final = card.split("case Typ.Turniej:",1)[1].split("default:",1)[0]
        self.assertIn("BraxObozPlan.Liga.formatTurnieju==2",final)
        self.assertIn("W dniu 7",final)
        self.assertIn("dogrywkę",final)

    def test_pending_verdicts_do_not_look_like_finished_tournament(self):
        trainer = source("BraxObozTrener")
        day = body(trainer, "void DzienLigi(")
        self.assertLess(day.index("WerdyktyCzekaja"), day.index("!BraxObozPlan.DzisWalki"))
        self.assertIn("OdprawBieg",body(trainer, "void Zbiorka()"))
        self.assertIn("BraxObozPlan.EtapDnia", source("BraxObozPlanHud"))
        stage=source("BraxObozPlan").split("public static string EtapDnia",1)[1].split("public static int Zlote",1)[0]
        self.assertIn("TABLICĘ WYNIKÓW",stage)
        self.assertLess(stage.index("WerdyktyCzekaja"),stage.index("TURNIEJ · PIERWSZY BLOK"))
        self.assertNotIn("ZatwierdzWerdykty", trainer)


if __name__ == "__main__":
    unittest.main()
