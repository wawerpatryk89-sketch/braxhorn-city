"""Cross-check exercise bindings and the equipment actually placed in the camp."""
import re
import unittest
from pathlib import Path

assets = Path(__file__).resolve().parents[3] / "unity-city" / "Assets"
runtime = assets / "Oboz"
editor = assets / "Editor" / "Oboz"


def read(name, base=runtime):
    return (base / ("BraxOboz" + name + ".cs")).read_text(encoding="utf8")


class Loads(unittest.TestCase):
    def test_pairs_are_symmetric_and_match_total_kg(self):
        code = read("Obciazenie")
        def values(name):
            match = re.search(r'\b' + name + r'\s*=\s*\{([^}]+)\}', code)
            return list(map(int, match[1].split(',')))
        self.assertEqual(values("Gryf"), [
            20 + sum(pair for i, pair in enumerate([5, 10, 20, 30, 40]) if mask & (1 << i))
            for mask in values("Pary")])
        for name in ["Gryf", "Hantle", "Kule", "Sanie", "Opor"]:
            self.assertEqual(sorted(set(values(name))), values(name))
        equipment = read("TrainingStations", editor)
        for key, name in (("Hantle", "dumbbell_"), ("Kule", "kettlebell_")):
            sizes = re.search(r'for\(int i=1;i<=(\d+);i\+\+\)Place\("' + name, equipment)
            self.assertEqual(int(sizes[1]), len(values(key)))
        self.assertIn("Enumerable.Range(1,10)", read("GymEquipment", editor))
        self.assertIn("StringComparison.Ordinal", read("CwiczeniaBudowa", editor))

    def test_interrupted_and_failed_sets_do_not_complete_the_daily_goal(self):
        src = read("TrainingStation")
        result = src.split("void Wynik(Plan plan,float wynik)", 1)[1].split("void Update()", 1)[0]
        failed, completed = result.split("completedSets++;")
        self.assertIn("if(BraxMinigra.NieudanaProba)", failed)
        self.assertIn("if(pelne>0)", failed)
        self.assertIn("BraxObozPlan.ZapiszProbeCzesciowa(Konkurencja()", failed)
        self.assertNotIn("BraxObozPlan.Zmierz", failed)
        self.assertIn("BraxObozPlan.Zmierz(dyscyplina,punkty)", completed)
        self.assertIn("Wybor.Indeks-1", failed)
        self.assertIn("return;", failed)
        self.assertNotIn("BraxObozPlan.Stanowisko", failed)
        self.assertIn("BraxObozPlan.Stanowisko", completed)
        self.assertNotIn("completedSets", src.split("void PoZakonczeniu", 1)[1].split("void OnDisable",1)[0])

    def test_partial_phases_never_round_up_to_loaded_repetitions(self):
        src = (runtime / "BraxMinigra.cs").read_text(encoding="utf8")
        score = src.split("void OcenFaze(", 1)[1].split("void RysujSerie(", 1)[0]
        for part in ("if(techniczne || obciazenie.Aktywne)", "bezBledu &= trafienie;",
                     "if(indeksFazy+1==liczbaFaz)", "if(bezBledu)czysteCykle++;"):
            self.assertIn(part, score)
        self.assertIn("UkonczoneCykle=>instancja.czysteCykle", src)
        self.assertIn("hantle ? 4 : 2", src)
        self.assertIn("(techniczne || obciazenie.Aktywne))wynik=czysteCykle/", src)
        result = read("TrainingStation").split("void Wynik(", 1)[1]
        self.assertIn("*BraxMinigra.UkonczoneCykle", result)
        self.assertNotIn("Mathf.RoundToInt(program.cykle*wynik)", result)
        self.assertLess(result.index("if(punkty==0 && dyscyplina!=P.LinaPara)"), result.index("completedSets++;"))

    def test_unscored_practice_precedes_costs_and_partner_credit(self):
        src = read("TrainingStation")
        self.assertIn("Punktowana => BraxObozPlan.MoznaZapisacProbe", src)
        start = src.split("bool Zacznij(", 1)[1].split("P Konkurencja()", 1)[0]
        self.assertIn("punktowana && !BraxStatystyki.MaEnergie", start)
        self.assertIn("proba=new BraxObozPlan.ProbaTreningowa(Konkurencja())", start)
        guard_code=read("Plan").split("public struct ProbaTreningowa",1)[1].split("public static int ZajeciaWymagane",1)[0]
        for check in ("dzien=MoznaZapisacProbe(zawodnik,proba)?Dzien:0", "oboz==Oboz", "dzien==Dzien",
                      "zawodnik==Liga.zawodnik", "MoznaZapisacProbe(zawodnik,konkurencja)"):
            self.assertIn(check,guard_code)
        result = src.split("void Wynik(", 1)[1]
        guard = result.index("if(!proba.Punktowana)")
        end = result.index("return;", guard)
        self.assertLess(result.index("wykonawca.Zakoncz(this)"), guard)
        for effect in ("BraxStatystyki.ZuzyjEnergie", "BraxStatystyki.Dodaj", "liga.Wynik(liga.partner",
                       "BraxObozPlan.ZapiszProbeCzesciowa", "BraxObozPlan.Zmierz", "completedSets++;"):
            self.assertLess(end, result.index(effect))

    def test_attachments_and_collisions_are_restored(self):
        src = read("RuchStanowiska")
        close = src.split("public void Zakoncz(", 1)[1]
        self.assertIn("OdlozTalerze();", close)
        self.assertIn("enabled=stanKolizjiGryfu[i]", src)
        self.assertIn("enabled=widocznoscTalerzy[i]", src)
        self.assertIn("wybraneSanie.sharedMesh=pelneSanie", close)
        self.assertIn("stacja.wariantySan[stacja.Wybor.Indeks]", src)
        self.assertIn("rozmiary[opcja.Indeks]", read("TrainingStation"))
        self.assertIn("ProwadzDlon(barkL", src)
        self.assertIn("ProwadzDlon(barkP", src)
