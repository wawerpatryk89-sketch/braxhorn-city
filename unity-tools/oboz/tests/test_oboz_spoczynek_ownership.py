"""Camp animation ownership/entry contracts. Source checks, not a Unity visual test."""
from pathlib import Path
import re
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"


def source(name):
    return (ASSETS / name).read_text(encoding="utf8")


def method(text, signature):
    start = text.index(signature)
    begin = text.index("{", start)
    depth = 1
    at = begin + 1
    while depth:
        depth += (text[at] == "{") - (text[at] == "}")
        at += 1
    return text[begin + 1:at - 1]


class RestOwnership(unittest.TestCase):
    def setUp(self):
        self.player = source("Oboz/BraxObozZawodnik.cs")
        self.partner = source("Oboz/BraxObozNyxa.cs")
        self.native = source("Oboz/BraxObozRuchLigi.cs")
        self.input = source("BraxGymPlayer.cs")

    def test_schedule_has_exclusive_pose_ownership(self):
        for text, signature in [(self.player, "void Ruch("),
                                (self.player, "void LateUpdate("),
                                (self.partner, "void Update("),
                                (self.input, "void Update("),
                                (self.input, "void LateUpdate(")]:
            with self.subTest(signature=signature):
                body = method(text, signature)
                self.assertIn("ProwadzonyPrzezLige", body)
                gate = body.index("ProwadzonyPrzezLige")
                self.assertIn("return", body[gate:])
                for writer in ("SampleAnimation", "PlayRawLocomotion", "ruchy.Ruch", "body.Move"):
                    self.assertNotIn(writer, body[:gate])
        for text, prop in [(self.player, "Przejete"), (self.partner, "Przejeta")]:
            declaration = next(line for line in text.splitlines() if "public bool " + prop in line)
            self.assertIn("ProwadzonyPrzezLige", declaration)

    def test_entry_reset_clears_old_guard_and_pending_reactions(self):
        for text, timer in [(self.player, "guardLeft"),
                            (self.partner, "guardLeft"), (self.native, "gardaDo")]:
            body = method(text, "void PrzywrocSpoczynek(")
            self.assertRegex(body, timer + r"\s*=\s*0f")
        self.assertIn("bufor=null", method(self.player, "void PrzywrocSpoczynek("))
        self.assertIn("reakcja=null", method(self.native, "void PrzywrocSpoczynek("))

    def test_frame_updates_do_not_erase_a_new_hit(self):
        for text, signature in [(self.player, "void Ruch("),
                                (self.partner, "void Update("),
                                (self.native, "bool Spoczynek(")]:
            body = method(text, signature)
            self.assertNotIn("PrzywrocSpoczynek()", body)
            self.assertNotRegex(body, r"(?:guardLeft|gardaDo)\s*=\s*0f")
        briefing = next(line for line in self.partner.splitlines() if "liga.ZbiorkaTrwa" in line)
        self.assertIn("Graj(Stand", briefing)

    def test_received_hit_uses_native_reaction_then_guard(self):
        self.assertIn("OtrzymajCios(bool wGlowe=true)=>Reakcja", self.player)
        self.assertIn("Walcz()", method(self.player, "bool Reakcja("))
        for text in [self.partner, self.native]:
            body = method(text, "bool OtrzymajCios(")
            self.assertIn("headReactions", body)
            self.assertIn("bodyReactions", body)
            self.assertTrue("GuardSeconds" in body or "ZadanyCios()" in body)
        self.assertIn("KrokReakcji(dt)", method(self.native, "bool Spoczynek("))
        self.assertIn("WPostawie?BraxObozCyklKroku.Guard:BraxObozCyklKroku.Rest", self.native)

    def test_bout_owned_hit_remembers_guard_without_sampling_second_pose(self):
        body = method(self.native, "bool OtrzymajCios(")
        gate = body.index("if(!pokazReakcje)return true;")
        self.assertLess(body.index("ZadanyCios()"), gate)
        self.assertNotIn("Probkuj(", body[:gate])
        self.assertNotIn("reakcja=", body[:gate])

    def test_first_authored_attack_keeps_combat_activation(self):
        body = method(self.player, "void Zacznij(")
        self.assertIn("Strike(id)", body)
        self.assertIn("Walcz()", body)
        self.assertIn("GuardSeconds = 8f", source("Oboz/BraxObozCyklKroku.cs"))

    def test_standing_rest_advances_the_studio_loop(self):
        body = method(self.native, "bool Spoczynek(")
        self.assertIn("czas+=", body)
        self.assertIn("Probkuj(id,czas,dt,true)", body)
        self.assertNotIn('"IDLE"', body)

    def test_furniture_pose_uses_measured_surface_and_native_length_ik(self):
        body = method(self.native, "bool PozaOdpoczynku(")
        self.assertIn("seat.surfaceY", body)
        self.assertIn("BraxObozPosilek.Ustaw", body)
        self.assertIn("thighLength", body)
        self.assertIn("shinLength", body)
        self.assertIn("joint==biodra?", body)
        self.assertNotIn("localScale=", body)
        self.assertNotIn("model.rotation=", body)
        self.assertNotIn("model.localRotation=", body)
        self.assertNotRegex(body, r'"(?:KO|DOWN|GETUP|RECOVERY_[A-Z_]+)"')

    def test_bed_rise_has_seated_stage_and_final_release(self):
        body = method(self.native, "bool PozaOdpoczynku(")
        self.assertIn("seat.lie", body)
        self.assertIn("hipsSit", body)
        self.assertIn("hipsLie", body)
        self.assertIn("recline", body)
        self.assertIn("Wstawanie(BraxSeat seat,float postep,float dt)", self.native)
        self.assertIn("1f-Mathf.Clamp01(postep)", self.native)
        self.assertIn("KoniecNoclegu()=>PrzywrocSpoczynek()", self.native)


if __name__ == "__main__":
    unittest.main()
