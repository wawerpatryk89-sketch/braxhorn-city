"""Contracts between the training queue, player hint and Play Mode driver."""
from pathlib import Path
import unittest


ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets"


class SharedStationWait(unittest.TestCase):
    def test_hint_requires_waiting_athlete_and_no_available_alternative(self):
        src = (ASSETS / "Oboz/BraxObozLigaZajecia.cs").read_text(encoding="utf-8")
        pick = src.split("bool WybierzMiejsce(int i)", 1)[1].split("bool ZajetePrzezGracza(", 1)[0]
        code = "".join(pick.split())
        blocked = code.index("if(ZajetePrzezGracza(slot))")
        for check in ("!BraxObozPlan.MoznaWykonacProbe(i,proba)", "slot.wlasciciel>=0",
                      "!slot.obiekt.gameObject.activeInHierarchy", "!zajecRuch[i].MaKlip(slot.klip)",
                      "if(shared)continue;"):
            self.assertLess(code.index(check), blocked)
        for check in ("slot.stacja.isActiveAndEnabled", "!walka.gracz.BlokadaObozu", "!Gracz.Przejete",
                      "!BraxMinigra.Trwa", "Time.time>=przypomnienieSprzetuPo",
                      "T.UkonczylProbe(T.zawodnik,proba,dzienZajec)", "TrasaDo(i,slot.dojscie))blokujeGracz=true"):
            self.assertIn(check, code[blocked:])
        self.assertLess(code.index("slot.wlasciciel=i"), code.index("returntrue;"))
        self.assertLess(code.index("returntrue;"), code.index("if(blokujeGracz)"))
        self.assertLess(code.index("if(blokujeGracz)"), code.index("BraxSport.Pokaz("))
        for forbidden in ("MoveInput(", "TravelTo(", "ZapiszProbe("):
            self.assertNotIn(forbidden, pick)

    def test_review_walks_back_only_while_waiting_for_the_group(self):
        src = (ASSETS / "Editor/Oboz/BraxObozDayReview.cs").read_text(encoding="utf-8")
        self.assertIn("assemblyPoint=player.transform.position;", src)
        drive = src.split("static void DriveDay()", 1)[1].split("static int attackIndex", 1)[0]
        wait = drive.split("foreach (P task in tasks)", 1)[1]
        self.assertIn("!BraxObozPlan.WszyscyZadaniaWykonane", wait)
        self.assertIn("!BraxObozPlan.WszyscyPoPierwszychZadaniach", wait)
        self.assertIn("if (waiting && CurrentDay()?.controlAtAssembly == true) MoveTo(assemblyPoint,", wait)
        self.assertNotIn("ZapiszProbe(", drive)
        self.assertNotIn("TravelTo(", drive)

    def test_npc_yields_the_approach_before_idle_or_the_next_session(self):
        src = (ASSETS / "Oboz/BraxObozLigaZajecia.cs").read_text(encoding="utf-8")
        circuit = "".join(src.split())
        end = circuit.split("caseFazaZajec.Schodzi:", 1)[1].split("default:Odpoczynek", 1)[0]
        self.assertIn("state.etap++;OddajStanowisko(i,5f)", end)
        self.assertLess(end.index("IdzTrasa(i,dt)"), end.index("state.skonczyl="))
        self.assertIn("OddajStanowisko(i,2f)", circuit)
        exit_step = circuit.split("voidOddajStanowisko(", 1)[1].split("staticreadonlyfloat[]RozstawRoweru", 1)[0]
        self.assertLess(exit_step.index("ZwolnijSprzet(i)"), exit_step.index("WolnyKrokDojscia("))
        self.assertIn("inne.dojscie-ziemia", exit_step)
        self.assertIn("TrasaDo(i,state.poprzednio)", exit_step)
        for forbidden in ("ZapiszProbe(", "TravelTo(", "SetPositionAndRotation(", "state.etap++"):
            self.assertNotIn(forbidden, exit_step)
