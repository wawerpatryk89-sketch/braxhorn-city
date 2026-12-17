"""Sprint ownership contracts. LigaSimulation.cs exercises the score paths."""
from pathlib import Path
import unittest


ASSETS = Path(__file__).resolve().parents[3] / "unity-city/Assets/Oboz"


def source(component):
    return (ASSETS / f"BraxOboz{component}.cs").read_text(encoding="utf-8")


def between(src, start, end):
    return "".join(src.split(start, 1)[1].split(end, 1)[0].split())


class SprintPartner(unittest.TestCase):
    def test_start_line_can_offer_sprint_without_interrupting_the_circuit(self):
        race = source("Wyscig")
        context = between(race, "public string Kontekst(", "public bool Wykonaj(")
        self.assertIn("(sprint&&Liga?!Liga.PartnerDostepnyDoSprintu:nyxa.Przejeta)", context)
        self.assertNotIn("PrzygotujPartneraDoInterakcji", context)
        rule = between(source("Liga"), "internal bool PartnerDostepnyDoSprintu", "internal void WznowPartnera")
        self.assertIn("!Partner.Przejeta||(zajeciaAktywne&&partnerSamodzielny&&Partner.ProwadzonyPrzezLige", rule)
        for guard in ("!ScenaDnia", "!ZbiorkaTrwa", "!wRingu", "!ZawodyPrzejely(rywal)",
                      "!ZawodnikWalczy(rywal)", "!Partner.NaLapach", "!Partner.NaBiegu",
                      "!Partner.PrzyStole", "!Partner.PrzyLinie", "rywal==T.partner"):
            self.assertIn(guard, rule)

    def test_confirmation_precedes_release_and_failed_acquisition_rolls_back(self):
        race = source("Wyscig")
        action = between(race, "public bool Wykonaj(", "public bool RozpocznijSerieDnia")
        for check in ("Kontekst(p)", "BraxObozInstrukcja.Przed(", "MaEnergie()"):
            self.assertLess(action.index(check), action.index("RozpocznijBieg("))
        start = between(race, "bool RozpocznijBieg(", "static AudioClip Ton(")
        self.assertIn("if(sprint&&Liga){if(!Liga.PartnerDostepnyDoSprintu)returnfalse;"
                      "if(nyxa.ProwadzonyPrzezLige){partnerZObwodu=numeryStarterow[1];"
                      "Liga.PrzygotujPartneraDoInterakcji();}}", start)
        self.assertIn("if(!nyxa.ZajmijBieg()){WznowObwodPartnera();returnfalse;}", start)
        self.assertLess(start.index("PrzygotujPartneraDoInterakcji()"), start.index("nyxa.ZajmijBieg()"))

    def test_finish_cancel_or_disable_restore_only_the_same_athlete(self):
        race = source("Wyscig")
        self.assertIn("if(aktywny==this)Zwolnij(false)", race)
        release = between(race, "void Zwolnij(bool meta)", "static Rect Wyjscie")
        self.assertLess(release.index("BraxObozPlan.Wyscig(proba)"), release.index("nyxa.OddajBieg(false)"))
        self.assertLess(release.index("nyxa.OddajBieg(false)"), release.index("WznowObwodPartnera()"))
        restore = between(race, "void WznowObwodPartnera()", "void Zwolnij(bool meta)")
        self.assertIn("if(partnerZObwodu>=0&&Liga)Liga.WznowPartneraPoSprincie(partnerZObwodu);", restore)
        self.assertIn("partnerZObwodu=-1;", restore)
        resume = between(source("Liga"), "internal void WznowPartneraPoSprincie(", "public bool Wybierz(")
        self.assertIn("starter!=rywal||!zajeciaAktywne||!PartnerDostepnyDoSprintu", resume)
        self.assertIn("RozpocznijSamodzielnegoPartnera();", resume)

    def test_only_the_measured_opponent_gets_the_sprint_exception(self):
        score = between(source("Plan"), "public static void Wyscig(", "public static void Stanowisko(")
        award = score.index("Liga.Wynik(Liga.partner,P.Sprint,czas,Dzien)")
        for guard in ("!bieg.MaGracza", "bieg.IndeksGracza!=0", "bieg.Starterzy.Length!=2",
                      "bieg.Gracz.Uczestnik!=Liga.zawodnik", "bieg.Rywal.Uczestnik!=Liga.partner",
                      "!MoznaZapisacProbe(Liga.zawodnik,P.Sprint)", "starter.WynikZapisany",
                      "!(starter.Meta>0)", "bieg.Tor.Sprint&&starter==bieg.Rywal"):
            self.assertLess(score.index(guard), award)
        self.assertIn("Zapisz(true);starter.WynikZapisany=true;", score[award:])
        self.assertIn("ZapiszProbe(starter.Uczestnik,p,czas)", score)

    def test_sprint_and_oval_share_a_confirmed_emergency_exit_after_finish(self):
        race = source("Wyscig")
        self.assertEqual(race.count("RysujWyjscie(styl);"), 2)
        self.assertIn("else if(CzekamyNaMete)rada=Oczekiwanie;", race)
        self.assertIn("else if(CzekamyNaMete)tekst=Oczekiwanie;", race)
        prompt = between(race, "bool CzekamyNaMete", "void RysujOkrazenie(")
        self.assertIn("(zapis||!proba.MaGracza&&odnotowaneMety>0)&&!proba.Koniec&&!proba.Limit", prompt)
        self.assertIn("BraxIkony.Wroc,Potwierdzenie?BraxGui.Trafienie", prompt)
        self.assertIn("if(CzekamyNaMete&&!Potwierdzenie){potwierdzPrzerwanieDo="
                      "Time.unscaledTime+3f;return;}Zwolnij(zapis);", prompt)
        self.assertIn("aktywny.Zwolnij(false)", race)

    def test_each_new_finish_is_persisted_before_waiting_for_the_rest(self):
        race = source("Wyscig")
        tick = between(race, "void Krok(Vector2", "void LateUpdate()")
        self.assertIn("foreach(varbinproba.Starterzy)if(b.Meta>0)naMecie++;", tick)
        self.assertIn("if(naMecie>odnotowaneMety){odnotowaneMety=naMecie;",tick)
        save="if(punktacja.Punktowana)BraxObozPlan.Wyscig(proba);"
        self.assertLess(tick.index("odnotowaneMety=naMecie;"),tick.index(save))
        self.assertLess(tick.index(save),tick.index("if(proba.Koniec||proba.Limit)"))
        self.assertIn("if(proba!=null&&punktacja.Punktowana)BraxObozPlan.Wyscig(proba);",
                      between(race,"void Zwolnij(bool meta)","static Rect Wyjscie"))
        self.assertIn("if(wynikCzas>=4f)Zwolnij(zapis);", tick)

    def test_retry_of_a_partial_daily_heat_does_not_charge_a_finisher_twice(self):
        race = source("Wyscig")
        start = between(race, "bool RozpocznijBieg(", "static AudioClip Ton(")
        self.assertIn("if(seriaPlanu&&BraxObozPlan.Liga.UkonczylProbe(biegacz.Uczestnik,"
                      "BraxLigaTabela.Proba.Petla,BraxObozPlan.Dzien))biegacz.WynikZapisany=true;", start)
        self.assertIn("odnotowaneMety=0;potwierdzPrzerwanieDo=0f;", start)
        tick = between(race, "void Krok(Vector2", "void LateUpdate()")
        before="boolnowaMeta=metaGracza&&!proba.Gracz.WynikZapisany;"
        after="if(nowaMeta&&proba.Gracz.WynikZapisany)"
        self.assertLess(tick.index(before), tick.index("BraxObozPlan.Wyscig(proba);"))
        self.assertLess(tick.index("BraxObozPlan.Wyscig(proba);"), tick.index(after))
        finish = between(tick,after,"}")
        for key in ("ZapiszCzasObozu(", "ZuzyjEnergie(", "BraxObozPlan.Bieg(", "BraxStatystyki.Dodaj("):
            self.assertIn(key, finish)
            self.assertEqual(race.count(key), 1)
