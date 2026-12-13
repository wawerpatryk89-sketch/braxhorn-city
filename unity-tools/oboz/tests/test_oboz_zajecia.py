"""Critical ownership/path contracts; these are not scene or animation-contact tests."""
from pathlib import Path
import unittest

A=Path(__file__).resolve().parents[3]/"unity-city/Assets/Oboz"

class Activities(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source=(A/"BraxObozLigaZajecia.cs").read_text()
        cls.main=(A/"BraxObozLiga.cs").read_text()
        cls.plan=(A/"BraxObozPlan.cs").read_text()
        cls.schedule=(A/"BraxObozHarmonogram.cs").read_text()

    def test_paths_require_complete_routes_and_collision_aware_steps(self):
        s=self.source
        self.assertIn("NavMeshPathStatus.PathComplete",s)
        self.assertIn("Physics.CapsuleCast",s)
        self.assertIn("body.Move(step+",s)
        step="".join(s.split("public bool PodejdzDoBiegu",1)[1].split("public void UstawDoBiegu",1)[0].split())
        self.assertIn("rise=next.y-actor.position.y",step)
        self.assertIn("Mathf.Abs(rise)>.25f*K",step)
        self.assertIn("Vector3.up,lift",step)
        self.assertIn("Physics.CheckCapsule",step)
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
        self.assertIn("if(state.trafienia<20)",s)
        self.assertIn("if(current>state.trafienia+10){state.blednaPodpora=true;return false;}",s)
        # The legacy bag adapter does not prove the player's 30 hits, 6 kicks
        # and 3 combos. It is therefore excluded from mandatory NPC tasks.
        pool=self.schedule.split("static readonly P[] Obwod",1)[1].split("};",1)[0]
        self.assertNotIn("P.Worki",pool)
        self.assertNotIn("P.Technika",pool)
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
        self.assertIn("ScenaDnia",gate)
        ready=self.plan.split("public static bool MoznaSparowac",1)[1].split("public static bool DzienUkonczony",1)[0]
        self.assertIn("WszyscyZadaniaWykonane",ready)
        self.assertIn("WszyscyPoPosilku(Posilek.Obiad)",ready)
        self.assertNotIn("Time.time",ready)
        self.assertNotIn("bezPostepu",ready)
        # Reconstruct the circuit from durable task results on reload, including
        # the selected partner; a first sparring is not a substitute for work.
        restore=self.source.split("void ZaplanujZajecia()",1)[1].split("public string Przydzial",1)[0]
        self.assertIn("BraxObozPlan.Zadania(i)",restore)
        self.assertIn("T.UkonczylProbe(i,state.plan[state.etap],dzienZajec)",restore)

    def test_briefing_and_idle_keep_running_without_distance_freeze(self):
        s=self.source
        tick=s.split("public void Zajecia(",1)[1].split("bool WybierzMiejsce",1)[0]
        self.assertIn("ZbiorkaTrwa",tick)
        self.assertIn("Odpoczynek(i,dt)",tick)
        self.assertIn("BraxObozPlan.Zadania(i)",s)
        self.assertIn("BraxObozPlan.OpisZajec",s)
        self.assertNotIn("if(wRingu)return",self.main.split("void LateUpdate()",1)[1])
        self.assertNotIn("d>18f",self.main.split("void LateUpdate()",1)[1])

if __name__=="__main__":unittest.main()
