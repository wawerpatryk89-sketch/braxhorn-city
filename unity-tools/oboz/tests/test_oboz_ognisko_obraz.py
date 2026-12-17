"""Source regressions for the campfire camera, gestures and coach overlay."""
from pathlib import Path
import unittest


CAMP = Path(__file__).resolve().parents[3] / "unity-city/Assets/Oboz"


def source(name):
    return "".join((CAMP / (name + ".cs")).read_text(encoding="utf-8").split())


class CampfireOverlay(unittest.TestCase):
    def test_evening_hides_both_panels_and_keeps_the_night_fade(self):
        director = source("BraxObozTrenerDzien")
        evening = director.split("publicboolFilmWieczoru=>", 1)[1].split(";", 1)[0]
        self.assertIn("scenaDnia==Scena.Ognisko", evening)
        self.assertNotIn("Scena.PrzyStole", evening)
        self.assertNotIn("Scena.PokazWynikow", evening)
        gui = source("BraxObozTrener").split("voidOnGUI(){", 1)[1]
        before, after = gui.split("if(FilmWieczoru||(rozmowy&&rozmowy.PodsumowanieDniaTrwa))return;", 1)
        self.assertIn("if(scenaDnia==Scena.PokazWynikow)return;", before)
        self.assertIn("PrzejscieNocne();", before)
        self.assertNotIn("BraxGui.", before)
        self.assertIn("PolecenieDnia();", after)
        for token in ("rozmowy.Napis", "rozmowy.PrzydzialTeraz", "Status()", "BraxGui.Napis"):
            self.assertNotIn(token, gui)

    def test_coach_gestures_and_camera_do_not_depend_on_visible_captions(self):
        gesture = source("BraxObozTrener").split("voidGestRozmowy(floatdt)", 1)[1].split("voidDzienLigi(", 1)[0]
        self.assertNotIn("rozmowy.Napis", gesture)
        self.assertIn("if(napisGestu!=rozmowy.KwestiaGestu)", gesture)
        self.assertIn("napisGestu=rozmowy.KwestiaGestu;", gesture)
        director = source("BraxObozTrenerDzien")
        fire = director.split("caseScena.Ognisko:", 1)[1].split("caseScena.WstanieOdOgniska:", 1)[0]
        self.assertIn("GestRozmowy(dt);", fire)
        self.assertIn("ReakcjePrzyOgnisku(dt);", fire)
        self.assertIn("if(scenaDnia==Scena.Ognisko){KameraOgniska();return;}", director)

    def test_touch_and_sports_hud_hide_during_the_film_but_pause_remains_available(self):
        touch = source("../Claude/BraxTouchControls").split("voidOnGUI(){", 1)[1]
        sports = source("../Claude/Runtime/BraxSportHud").split("voidOnGUI(){", 1)[1]
        guard = "if(rezyserObozu&&rezyserObozu.FilmDnia)return;"
        self.assertLess(touch.index("menu.Rysuj(player);"), touch.index(guard))
        self.assertLess(touch.index(guard), touch.index("Hud();"))
        self.assertLess(sports.index("if(rezyserObozu)return;"), sports.index("GUI.Label("))
        self.assertIn("trener.FilmDnia", source("BraxStatystykiHud"))
        self.assertIn("FilmDnia=>FilmPoranka||FilmOdprawy||FilmWieczoru", source("BraxObozTrenerDzien"))
        self.assertIn("walka.gracz.ProwadzonyPrzezLige=true;", source("BraxObozLigaDzien"))
        self.assertIn("zawodnik.gracz.ProwadzonyPrzezLige", source("BraxObozPlanHud"))
        self.assertIn("if(gracz&&gracz.BlokadaObozu)return;", source("BraxObozPrzyciski"))
