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
        self.assertIn("graczStartuje&&BraxObozInstrukcja.Przed",scheduled)
        self.assertLess(scheduled.index("BraxObozInstrukcja.Przed"),scheduled.index("RozpocznijBieg("))
        # Both entry points show the card before the shared method reserves
        # actors, stores the return position or takes control of the player.
        start=body(race,"bool RozpocznijBieg(")
        self.assertIn("powrot=gracz.transform.position",start)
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

    def test_pending_verdicts_do_not_look_like_finished_tournament(self):
        trainer = source("BraxObozTrener")
        day = body(trainer, "void DzienLigi(")
        self.assertLess(day.index("WerdyktyCzekaja"), day.index("!BraxObozPlan.DzisWalki"))
        self.assertIn("TABLICA WYNIKÓW", body(trainer, "void Zbiorka()"))
        self.assertIn("BraxObozPlan.EtapDnia", body(trainer, "string Status()"))
        stage=source("BraxObozPlan").split("public static string EtapDnia",1)[1].split("public static int Zlote",1)[0]
        self.assertIn("TABLICĘ WYNIKÓW",stage)
        self.assertLess(stage.index("WerdyktyCzekaja"),stage.index("TURNIEJ · PIERWSZY BLOK"))
        self.assertNotIn("ZatwierdzWerdykty", trainer)


if __name__ == "__main__":
    unittest.main()
