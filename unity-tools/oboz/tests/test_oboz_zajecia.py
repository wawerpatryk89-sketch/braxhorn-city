"""Critical ownership/path contracts; these are not scene or animation-contact tests."""
from pathlib import Path
import unittest

A=Path(__file__).resolve().parents[3]/"unity-city/Assets/Oboz"

class Activities(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source=(A/"BraxObozLigaZajecia.cs").read_text()
        cls.main=(A/"BraxObozLiga.cs").read_text()

    def test_paths_require_complete_routes_and_collision_aware_steps(self):
        s=self.source
        self.assertIn("NavMeshPathStatus.PathComplete",s)
        self.assertIn("Physics.CapsuleCast",s)
        self.assertIn("body.Move(step+",s)
        self.assertIn("Mathf.Abs(next.y-actor.position.y)>.25f*K",s)
        self.assertIn("state.bezPostepu>8f",s)
        self.assertIn("BiegZablokowany",s)
        self.assertNotIn("NavMeshAgent.Warp",s)
        self.assertNotIn("Random.",s)

    def test_reservation_does_not_restore_an_unprepared_bike(self):
        release=self.source.split("void ZwolnijSprzet(",1)[1]
        self.assertIn("state.sprzetPrzygotowany&&slot.proba==P.Rower",release)
        self.assertIn("state.sprzetPrzygotowany&&slot.proba==P.Fale",release)
        self.assertIn("state.kolizje[n].enabled=state.kolizjeStan[n]",release)
        self.assertIn("if(slot.wlasciciel==i)slot.wlasciciel=-1",release)
        self.assertIn("state.ciezarStart,state.ciezarObrot",release)

    def test_real_props_and_contacts_gate_the_exercise(self):
        s=self.source
        self.assertIn("ChwytSprzetu(slot",s)
        self.assertIn("collider.Raycast",s)
        self.assertIn("hit.collider.GetComponentInParent<BraxWorek>()==slot.worek",s)
        self.assertIn("StrikeFromNpc",s)
        self.assertIn("if(state.trafienia==0){state.blednaPodpora=true;return false;}",s)
        self.assertIn("if(state.blednaPodpora)return false;",s)
        self.assertNotIn("Instantiate(",s)

    def test_roster_and_race_ownership_are_not_hardcoded_to_two_bodies(self):
        s=self.source
        self.assertIn("new BraxObozRuchLigi[T.N]",s)
        self.assertNotIn('"BOSS"',s)
        self.assertIn("public bool ZawodyPrzejely",s)
        self.assertIn("if(wZawodach[i])return;",s)
        self.assertIn("if(ZawodyPrzejely(i))continue;",self.main)
        self.assertIn("public void OddajPoBiegu",s)
        self.assertIn("motion.MaKlip(\"OBOZ_START_BIEGU\")",s)

    def test_sparring_waits_for_actual_group_work_and_survives_second_round_reload(self):
        gate=self.source.split("public bool GotowiDoSparingu",1)[1].split("public string StatusGotowosciDoSparingu",1)[0]
        self.assertIn("BraxObozPlan.MoznaSparowac",gate)
        self.assertIn("ZbiorkaTrwa",gate)
        self.assertIn("i!=T.zawodnik&&i!=T.partner",gate)
        self.assertIn("!PozostalyGotowy(i)",gate)
        ready=self.source.split("bool PozostalyGotowy(",1)[1].split("public bool GotowiDoSparingu",1)[0]
        self.assertIn("T.SparingiDzis(i,BraxObozPlan.Dzien)>0",ready)
        self.assertIn("obwody[i].skonczyl",ready)
        self.assertNotIn("Time.time",ready)
        self.assertNotIn("bezPostepu",ready)

    def test_briefing_and_idle_keep_running_without_distance_freeze(self):
        s=self.source
        tick=s.split("public void Zajecia(",1)[1].split("bool WybierzMiejsce",1)[0]
        self.assertIn("ZbiorkaTrwa",tick)
        self.assertIn("Odpoczynek(i,dt)",tick)
        self.assertIn("BraxLigaTabela.Termin",s)
        self.assertIn("BraxObozPlan.OpisZajec",s)
        self.assertNotIn("if(wRingu)return",self.main.split("void LateUpdate()",1)[1])
        self.assertNotIn("d>18f",self.main.split("void LateUpdate()",1)[1])

if __name__=="__main__":unittest.main()
