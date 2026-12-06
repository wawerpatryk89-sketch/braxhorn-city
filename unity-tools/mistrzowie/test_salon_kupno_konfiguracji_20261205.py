"""KUPNO SKONFIGUROWANEGO AUTA (5.12, as the big games: configure, then buy what was configured). The owner's configurator
(30.11: paint, rims 17-21", calipers, the nick's plates, every BRAXHORN model) only showed the car; the salon sold the
display cars in their own paint. Now KUP at the configurator (a second touch confirms) buys the model as the screen shows
it, the configuration is kept with the car and that car waits on the salon's car park at every start."""
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
KONF = (A / "Mistrzowie/BraxChampionsKonfigurator.cs").read_text(encoding="utf-8")
SP = (A / "Mistrzowie/BraxChampionsSalonSprzedaz.cs").read_text(encoding="utf-8")
SAL = (A / "Editor/Mistrzowie/BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
RUCH = (A / "Editor/Mistrzowie/BraxChampionsRuchome.cs").read_text(encoding="utf-8")


def cialo(src, sygnatura):
    i = src.index(sygnatura)
    return src[i:src.index("\n    }\n", i)]


class Konfigurator(unittest.TestCase):
    def test_kup_under_zobacz_auto_with_a_confirmation(self):
        p = cialo(KONF, "public void Panel(int i, U ui)")
        self.assertIn('"KUP · " + BraxPortfel.Kwota(cena)', p)
        self.assertIn('"POTWIERDŹ · " + BraxPortfel.Kwota(cena)', p)
        self.assertIn('"TWOJE · PARKING SALONU"', p)
        self.assertIn("if (!potwierdz) potwierdzDo = Time.unscaledTime + 4f;", p)
        self.assertIn("sprzedaz.KupZKonfiguratora(plik, wybrany, felga, rozmiar, zacisk);", p)
        self.assertLess(p.index("potwierdzDo = -1f;"), p.index("sprzedaz.KupZKonfiguratora("))
        # looked for once, never every frame
        self.assertIn("if (!sprzedaz && !szukano) { szukano = true; sprzedaz = FindAnyObjectByType<BraxChampionsSalonSprzedaz>(); }", p)
        self.assertIn("Zmiana();", cialo(KONF, "public void Wstal(int i)"))
        self.assertIn("potwierdzDo = -1f;", cialo(KONF, "void Zmiana()"))

    def test_each_stock_identifier_sets_its_own_price_and_cancels_previous_confirmation(self):
        p = cialo(KONF, "public void Panel(int i, U ui)")
        self.assertIn("modele[model]?.plik", p)
        self.assertIn("sprzedaz.Cena(plik)", p)
        self.assertIn("sprzedaz.Ma(plik)", p)
        self.assertIn("potwierdzDo = -1f;", cialo(KONF, "public void UstawModel("))
        self.assertIn("Zmiana();", cialo(KONF, "public void Maluj("))
        self.assertIn("Zmiana();", cialo(KONF, "public void Zaloz("))
        self.assertIn("Zmiana();", cialo(KONF, "void ZapiszNick("))
        self.assertIn("Zmiana();", cialo(KONF, "void WybierzZaciski("))

    def test_factory_finish_and_the_red_wall_swatch_have_distinct_persistent_choices(self):
        self.assertIn("int LakierPola(int pole) => pole == 0 ? Ile : pole;", KONF)
        self.assertIn("lakiery[indeks == Ile ? 0 : indeks]", KONF)
        self.assertIn("int lakier = LakierPola(k);", KONF)
        self.assertIn("Wybierz(lakier); ZmienTryb(TrLakier);", KONF)
        self.assertIn("wybrany = Mathf.Clamp(k, 0, Ile);", KONF)
        self.assertIn("BraxChampionsLakierSalonu.Ustaw(blok,", KONF)

    def test_catalogue_pages_share_the_real_wall_and_stay_open_after_selection(self):
        katalog = cialo(KONF, "void KatalogNaScianie(")
        self.assertIn("ui.Rzut(Punkt(.035f, .19f)", katalog)
        self.assertIn("int k = strona * ModeleNaStronie + j;", katalog)
        self.assertIn("if (k >= modele.Length) break;", katalog)
        self.assertIn("sprzedaz.Cena(md.plik)", katalog)
        self.assertIn(")) WybierzModel(k);", katalog)
        for method in ["void WybierzModel(", "void WybierzFelgi(", "void WybierzRozmiar("]:
            self.assertNotIn("naAuto = true", cialo(KONF, method))
        self.assertIn("strona + 1 < stron", KONF)
        self.assertIn("int PojemnoscStrony => tryb == TrModel ? ModeleNaStronie : NaStronie;", KONF)
        self.assertIn("drzwi.ZamknijNatychmiast();", cialo(KONF, "public void UstawModel("))
        self.assertIn("drzwi.ZamknijNatychmiast();", cialo(KONF, "public void Wstal("))

    def test_the_editor_links_them(self):
        self.assertIn("if (konfigurator) { s.konfigurator = konfigurator; konfigurator.sprzedaz = s; }", SAL)
        self.assertLess(SAL.index("PodlaczKonfigurator();\n        Sprzedawca(g);"), len(SAL))
        # the configurator's models are copied and driven: never static-batched
        self.assertIn("foreach (var m in c.modele) if (m != null && m.korzen) D(m.korzen.transform);", RUCH)


class Podglad(unittest.TestCase):
    def test_the_screen_shows_the_car_as_configured(self):
        self.assertIn("KadrBoczny(podgladKam.aspect", KONF)
        self.assertIn("podgladKam.orthographicSize = wysokosc;", KONF)
        self.assertIn("srodek - kier * Vector3.forward * (gleb + 2f)", KONF)
        self.assertIn("podgladMat.mainTexture = podgladRT;", KONF)
        self.assertIn("podglad.sharedMaterial = podgladMat; if (podgladMonitor) podgladMonitor.sharedMaterial = podgladMat;", KONF)
        self.assertIn("podgladDo = Time.unscaledTime + .1f;", KONF)                       # ten pictures a second
        self.assertIn("bool blisko = BraxChampionsStanowisko.Gra(this, 0) ||", KONF)    # only at the configurator
        self.assertIn("if (!blisko) return;", KONF)
        # the screens never film themselves
        self.assertLess(KONF.index("podgladKam.cullingMask = 1 << WarstwaPodgladu;"), KONF.index("podgladKam.Render();"))
        self.assertIn("r.gameObject.layer = WarstwaPodgladu;", KONF)
        self.assertIn("widoczneCzesci[i].gameObject.layer = stareWarstwy[i];", KONF)
        self.assertIn("if (!Zywy) Obraz();", KONF)


class Sprzedaz(unittest.TestCase):
    def test_bought_from_the_wallet_and_kept_with_its_configuration(self):
        k = cialo(SP, "public bool KupZKonfiguratora(")
        self.assertIn("if (!BraxGaraz.Kup(Id(i), nazwy[i], ceny[i])) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return false; }", k)
        self.assertLess(k.index("MoznaDostarczyc(i, true)"), k.index("BraxGaraz.Kup("))
        self.assertLess(k.index("BraxGaraz.Kup("), k.index("Konfiguracje()[plik] = new[] { lakier, felga, rozmiar, zacisk }; ZapiszKonfiguracje();"))
        self.assertIn('const string KluczKonfig = "braxhorn_salon_konfiguracje";', SP)
        # the saved lines: plik and four numbers, tab-separated
        z = cialo(SP, "static Dictionary<string, int[]> Konfiguracje()")
        self.assertIn("var p = s.Split('\\t'); if (p.Length != 5) continue;", z)

    def test_delivered_as_configured(self):
        d = cialo(SP, "void Dostarcz(int i)")
        self.assertIn("if (md != null) src = md.korzen.transform;", d)
        self.assertLess(d.index("if (md != null) Skonfiguruj(md, kopia.transform, konf);"), d.index("var kola = Kola("))
        s = cialo(SP, "void Skonfiguruj(")
        # everything found in the copy before the unchosen sets go out (their going changes the children's order)
        self.assertLess(s.index("felgi[n] = Tr(md.felgiGrupy[n])"), s.index("else Wyjmij(felgi[n]);"))
        self.assertLess(s.index("lak.Add((x, md.gniazda[n]))"), s.index("else Wyjmij(felgi[n]);"))
        self.assertIn("foreach (var x in wlasne) x.enabled = felga == 0;", s)
        self.assertIn("felgi[n].GetChild(c).localScale = Vector3.one * (cale[rozmiar] / 19f);", s)   # as the configurator scales them
        self.assertIn("bool seryjny = lakier == 0 || !kf.MaLakier(lakier);", s)
        self.assertIn("BraxChampionsLakierSalonu.Ustaw(blok, mat, seryjny ? fabryczny : kf.KolorLakieru(lakier), seryjny);", s)
        self.assertIn("BraxChampionsKonfigurator.ZaciskiKolory[zacisk] : ms[g].GetColor(Kolor)", s)
        self.assertIn("car.doorHinge = drzwi.ZawiasKierowcy;", d)
        self.assertIn("car.steeringWheels = kierowane;", d)
        self.assertIn("var tex = BraxTablica.Zrob(kf.tablica.bytes, nick);", s)
        self.assertIn("static void Wyjmij(Transform t) { t.gameObject.SetActive(false); t.SetParent(null, false); Destroy(t.gameObject); }", SP)
        o = cialo(SP, "static Transform Odpowiednik(")
        self.assertIn("droga.Add(x.GetSiblingIndex());", o)
        self.assertIn("if (x != korzen) return null;", o)

    def test_display_cars_unchanged(self):
        d = cialo(SP, "void Dostarcz(int i)")
        self.assertIn("else if (i < kolaKodu.Length && kolaKodu[i])", d)       # a display car keeps its code wheels
        self.assertIn('return BraxGaraz.Ma(Id(i)) ? nazwy[i] + " · TWOJE · ODBIÓR NA PARKINGU SALONU" : "KUP · " + nazwy[i] + " · " + BraxPortfel.Kwota(ceny[i]);', SP)


if __name__ == "__main__":
    unittest.main()
