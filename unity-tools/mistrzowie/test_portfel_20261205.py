"""Owner 5.12: "zrób od razu portfel playera, daj dużo pieniędzy na testy i za wszystko trzeba płacić, tak samo wynajęcie
kładów, kupno samochodów, kasyna, atrakcje w E1 też ... wynajęcie pokoju w hotelu płatne, wszystko dosłownie jak w normalnym
życiu"; "zrób wszystko tak jak powinno być, jak to robią duże gry".
The player's wallet (BraxPortfel) and what is already paid from it: the casino's chips (bought at the table / machine and the
cage, cashed out at the cage), the lottery coupons and their prizes, the cinema ticket, the aquapark ticket, the quad rental,
the billiards table by the hour, the bowling game."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
M = A / "Mistrzowie"


def src(p):
    return (A / p).read_text(encoding="utf-8")


P = src("Claude/Runtime/BraxPortfel.cs")


class Portfel(unittest.TestCase):
    def test_lots_of_money_for_the_tests_kept_on_the_phone(self):
        self.assertIn("public const long NaTesty = 50000000L;", P)
        self.assertIn('const string Klucz = "braxhorn_portfel_zl"', P)
        self.assertIn("PlayerPrefs.SetString(Klucz, NaTesty.ToString(CultureInfo.InvariantCulture));", P)   # the first start only
        self.assertIn("public static long Stan", P)                                                       # long: over 2^31 zł

    def test_never_pays_more_than_it_has(self):
        body = P[P.index("public static bool Zaplac("):P.index("public static void Wplac(")]
        self.assertIn("if (Stan < kwota)", body)
        self.assertIn('Brak = "BRAK ŚRODKÓW · "', body)
        self.assertIn("return false;", body)
        self.assertLess(body.index("return false;"), body.index("Zapisz(Stan - kwota, -kwota, zaCo);"))

    def test_statement_and_log(self):
        self.assertIn("public const int Wpisow = 40;", P)
        self.assertIn('Debug.Log("BRAXHORN_PORTFEL "', P)
        self.assertIn("public static List<(string kiedy, long kwota, string opis)> Wyciag()", P)

    def test_on_the_screen_beside_menu(self):
        tc = src("Claude/BraxTouchControls.cs")
        self.assertIn("BraxPortfelHud.Rysuj(G(cMenu), rMenu, s);", tc)
        self.assertLess(tc.index("BraxIkony.Menu, Wcis(PMenu)"), tc.index("BraxPortfelHud.Rysuj("))

    def test_amount_format(self):
        def kwota(v):                                       # BraxPortfel.Kwota re-done
            s = str(abs(v)); o = "−" if v < 0 else ""
            for i, ch in enumerate(s):
                if i > 0 and (len(s) - i) % 3 == 0:
                    o += " "
                o += ch
            return o + " zł"
        self.assertEqual(kwota(50000000), "50 000 000 zł")
        self.assertEqual(kwota(-250), "−250 zł")
        self.assertIn("if (i > 0 && (s.Length - i) % 3 == 0) o.Append(' ');", P)

    def test_own_guid(self):
        g = re.search(r"guid: ([0-9a-f]{32})", src("Claude/Runtime/BraxPortfel.cs.meta")).group(1)
        g2 = re.search(r"guid: ([0-9a-f]{32})", src("Mistrzowie/BraxChampionsBilety.cs.meta")).group(1)
        for meta in A.rglob("*.meta"):
            if meta.name in ("BraxPortfel.cs.meta", "BraxChampionsBilety.cs.meta"):
                continue
            t = meta.read_text(encoding="utf-8", errors="ignore")
            self.assertNotIn("guid: " + g, t, str(meta)); self.assertNotIn("guid: " + g2, t, str(meta))


class Kasyno(unittest.TestCase):
    def test_chips_are_bought_for_cash_where_he_plays(self):
        st = src("Mistrzowie/BraxChampionsStanowisko.cs")
        self.assertIn("public static readonly int[] Wymiany = { 1000, 10000, 100000, 1000000 };", st)
        self.assertIn('if (BraxPortfel.Zaplac(ile, "żetony kasyna"))', st)
        self.assertIn("BraxChampionsKasyno.Wplac(ile);", st)
        self.assertIn('gotowka ? "GOTÓWKA" : "ŻETONY"', st)
        self.assertIn("public void Nowa() { trzyma = false; od = Time.unscaledTime; wymiana = false; }", st)

    def test_no_free_chips_but_the_welcome(self):
        self.assertIn("public const int Start = 0;", src("Mistrzowie/BraxChampionsAutomaty.cs"))
        self.assertIn("BraxChampionsKasyno.Wplac(Powitanie);", src("Mistrzowie/BraxChampionsKasynoObsluga.cs"))


class Platne(unittest.TestCase):
    def test_lottery_in_cash(self):
        lo = src("Mistrzowie/BraxChampionsLototo.cs")
        self.assertIn('if (!BraxPortfel.Zaplac(cena, Z.nazwa + " · kupon"))', lo)
        self.assertIn('if (suma > 0) BraxPortfel.Wplac(suma, Z.nazwa + " · wygrana (" + best + " trafień)");', lo)
        self.assertNotIn("BraxChampionsKasyno.", lo)

    def test_cinema_ticket(self):
        k = src("Mistrzowie/BraxChampionsKino.cs")
        self.assertIn("public bool zaDarmo = false;", k)
        self.assertIn("public const int CenaBiletu = 32;", k)
        self.assertIn('if (!zaDarmo && !BraxPortfel.Zaplac(CenaBiletu, "kino · bilet · "', k)

    def test_aquapark_ticket(self):
        b = src("Mistrzowie/BraxChampionsBilety.cs")
        self.assertIn("public const int AquaparkCena = 79; public const float AquaparkCzas = 3f * 3600f;", b)
        for f in ("BraxChampionsZjezdzalnia.cs", "BraxChampionsLeniwaRzeka.cs"):
            t = src("Mistrzowie/" + f)
            self.assertIn("if (!BraxChampionsBilety.Aquapark()) return true;", t)
            self.assertIn("BraxChampionsBilety.AquaparkOpis", t)

    def test_quad_rental(self):
        k = src("Mistrzowie/BraxChampionsKlad.cs")
        self.assertIn("public const int CenaWynajmu = 150; public const float CzasWynajmu = 1800f;", k)
        action = k[k.index("public bool Wykonaj(Vector3 p)"):k.index("public bool Oplac()")]
        self.assertLess(action.index("if (!Oplac()) return true;"), action.index("Wsiadz(g);"))
        payment = k[k.index("public bool Oplac()"):k.index("void Wsiadz(BraxGymPlayer g)")]
        charge = payment.index("if (!BraxPortfel.Zaplac(CenaWynajmu")
        activate = payment.index("wynajetyDo = Time.realtimeSinceStartup + CzasWynajmu;")
        self.assertLess(payment.index("if (!Wynajety)"), charge)
        self.assertLess(charge, activate)
        self.assertIn("return false;", payment[charge:activate])
        self.assertEqual(payment.count("BraxPortfel.Zaplac("), 1)

    def test_e1_billiards_and_bowling(self):
        b = src("Mistrzowie/BraxChampionsBilard.cs"); k = src("Mistrzowie/BraxChampionsKregle.cs")
        self.assertIn("IBraxStanowiskoGotowka", b); self.assertIn("IBraxStanowiskoGotowka", k)
        self.assertIn("public const int CenaGodziny = 40;", b)
        self.assertIn("wynajetyDo[t] = Time.realtimeSinceStartup + 3600f;", b)
        self.assertIn("public const int CenaGry = 25;", k)
        self.assertIn('"NOWA GRA · " + CenaGry + " ZŁ"', k)



class AutaIHelikopter(unittest.TestCase):
    """Owner 5.12: "Auto Braxhorn i helikopter przelot też płatne i to sporo"; "w salonie nie ma tych aut, co wymieniłeś, one
    stoją przed areną tymczasowo dla mnie do poruszania się"."""

    def test_arena_cars_are_free_to_drive(self):
        car = src("Mistrzowie/BraxChampionsCar.cs")
        self.assertIn('return "WSIĄDŹ · " + BraxGaraz.Model(gameObject.name);', car)
        self.assertNotIn("BraxGaraz.Kup(", car)
        # only the classics pay (below): the payment sits behind the classic's flag
        self.assertEqual(car.count("BraxGaraz.Wynajmij("), 2)
        self.assertIn("if (klasyk && !BraxGaraz.Wynajety(idWynajmu))", car)

    def test_classics_are_rented(self):
        """Owner 5.12: "A auta klasyki mają być na wynajem"."""
        g = src("Claude/Runtime/BraxGaraz.cs"); car = src("Mistrzowie/BraxChampionsCar.cs")
        self.assertIn('obiekt.StartsWith("KLASYK | ", StringComparison.Ordinal) || obiekt.StartsWith("STAJNIA PRL | ", StringComparison.Ordinal)', g)
        self.assertIn("public const int MinutWynajmu = 60;", g)
        self.assertIn('if (!BraxPortfel.Zaplac(zl, "wynajem klasyka · " + m + " · " + MinutWynajmu + " min")) return false;', g)
        # the rate: every classic of the stable has its own (the catalogues' names), tuning and milicja cost more
        stawki = dict((k, int(v)) for k, v in re.findall(r'\("([A-ZŻ0-9]+)", (\d+)\)', g[g.index("Stawki ="):]))
        nazwy = ["WARSZAWA MILICJA", "FIAT 126P", "SYRENA 105", "BOSNA BAR", "FIAT 125P", "POLONEZ CARO", "FIAT 125P TUNING", "POLONEZ TUNING",
                 "POLONEZ MILICJA", "NYSA MILICJA", "STAR 200", "STAR 28", "WARSZAWA M20", "NYSA 522", "ŻUK A07", "TRABANT 601",
                 "TRABANT TUNING", "POLONEZ CARO PLUS", "FIAT 126P TUNING", "NYSA 522 MILICJA", "POLONEZ CARO TUNING", "TRABANT 601 TUNING"]
        for n in nazwy:
            self.assertTrue(any(k in n for k in stawki), n)
            zl = next(v for k, v in stawki.items() if k in n) + (60 if "TUNING" in n else 0) + (40 if "MILICJA" in n else 0)
            self.assertTrue(100 <= zl <= 350, (n, zl))
        # at the car: WYNAJMIJ with the rate, paid before he gets in; rented: WSIĄDŹ with the minutes left
        self.assertIn(': "WYNAJMIJ · " + BraxGaraz.Model(gameObject.name) + " · " + BraxGaraz.Stawka(gameObject.name) + " ZŁ / GODZ.";', car)
        body = car[car.index("public bool Wykonaj(Vector3 position)"):]
        self.assertLess(body.index("BraxGaraz.Wynajmij(idWynajmu, gameObject.name)"), body.index("StartCoroutine(Board(player));"))
        self.assertLess(body.index('player.clips.GetClip(name)'), body.index("BraxGaraz.Wynajmij(idWynajmu, gameObject.name)"))
        # the id is the car and its bay (three FIAT 126p TUNING in the stable are three cars)
        self.assertIn('idWynajmu = gameObject.name + " @ " + Mathf.RoundToInt(dom.x) + "," + Mathf.RoundToInt(dom.z);', car)
        # over at the wheel: the next started hour; over and left: back to its bay when the player is 60 m away
        w = car[car.index("void Wynajem()"):]
        w = w[:w.index("\n    }\n") + 6]
        self.assertIn("if (BraxGaraz.Wynajmij(idWynajmu, gameObject.name))", w)
        self.assertIn("float daleko = 60f * Mathf.Max(.01f, worldScale);", w)
        self.assertIn("transform.SetPositionAndRotation(dom, domObrot);", w)
        self.assertLess(w.index("if (min > 0.0 || (transform.position - dom).sqrMagnitude < .25f) return;"), w.index("transform.SetPositionAndRotation(dom, domObrot);"))
        self.assertIn("if (klasyk) Wynajem();", car)

    def test_salon_cars_for_sale_and_delivered_to_its_car_park(self):
        sal = src("Editor/Mistrzowie/BraxChampionsSalonAuto.cs")
        self.assertIn("naSprzedaz.Add((a, root, y));", sal)
        self.assertIn("Sprzedawca(g);", sal)
        for plik, cena in (("E7", "1950000"), ("GT4", "1100000"), ("hyper_bx10017", "4900000"), ("titan_bx10015", "690000")):
            self.assertIn('case "' + plik + '": return ' + cena + ';', sal)
        self.assertNotIn('case "car_', sal)                  # 5.12 only BRAXHORN cars in the salon (none of another make for sale)
        self.assertIn("bay.position = new Vector3((HedgeX1 + AisleX0) * .5f, Y, Z0 + 1.5f + (i + 1.5f) * BayW) * K;", sal)
        sp = src("Mistrzowie/BraxChampionsSalonSprzedaz.cs")
        self.assertIn("if (!BraxGaraz.Kup(Id(i), nazwy[i], ceny[i])) { BraxChampionsGry.Pokaz(BraxPortfel.Brak, 3.5f); return true; }", sp)
        self.assertIn("var kopia = Instantiate(src.gameObject, bay.position, bay.rotation);", sp)      # shared meshes, main scene
        self.assertIn("kopia.SetActive(false);", sp)
        self.assertLess(sp.index("var car = kopia.AddComponent<BraxChampionsCar>();"), sp.index("kopia.SetActive(true);"))
        self.assertIn("BraxChampionsObszary.Trzymane.Add(gameObject.scene.name);", sp)
        self.assertIn("!Trzymane.Contains(o.scena)", src("Mistrzowie/BraxChampionsObszary.cs"))
        # (7.12: the display cars' boxes are checked first - test_salon_kolizje_felgi_20261207)
        self.assertIn("void Start() { KolizjeEkspozycji(); for (int i = 0; i < auta.Length; i++) if (BraxGaraz.Ma(Id(i))) Dostarcz(i); }", sp)

    def test_garage_keeps_them(self):
        g = src("Claude/Runtime/BraxGaraz.cs")
        self.assertIn("public static bool Kup(string id, string model, long cena)", g)
        self.assertIn('if (!BraxPortfel.Zaplac(cena, "zakup auta · " + model)) return false;', g)
        self.assertIn('"SALON KUPIONE | "', g)

    def test_helicopter_flight_paid(self):
        h = src("Mistrzowie/BraxChampionsHelikopter.cs")
        self.assertIn("public const int CenaPrzelotu = 18000;", h)
        body = h[h.index("public bool Wykonaj(Vector3 position)"):]
        self.assertLess(body.index("BraxPortfel.Zaplac(CenaPrzelotu"), body.index("StartCoroutine(Wsiadz(p));"))

    def test_sale_component_own_guid(self):
        g = re.search(r"guid: ([0-9a-f]{32})", src("Mistrzowie/BraxChampionsSalonSprzedaz.cs.meta")).group(1)
        for meta in A.rglob("*.meta"):
            if meta.name == "BraxChampionsSalonSprzedaz.cs.meta":
                continue
            self.assertNotIn("guid: " + g, meta.read_text(encoding="utf-8", errors="ignore"), str(meta))


class Hotel(unittest.TestCase):
    """Owner 5.12: "wynajęcie pokoju w hotelu płatne, wszystko dosłownie jak w normalnym życiu"."""

    def test_reception_rents_a_room_for_a_night(self):
        h = src("Mistrzowie/BraxChampionsHotel.cs")
        self.assertIn("public const int CenaDoby = 690;", h)
        self.assertIn("PlayerPrefs.SetString(KluczDo, od.AddHours(24).Ticks.ToString(CultureInfo.InvariantCulture));", h)
        body = h[h.index("public bool Wykonaj(Vector3 p)"):]
        self.assertLess(body.index("BraxPortfel.Zaplac(CenaDoby"), body.index("PlayerPrefs.SetInt(KluczPokoj, pokoj);"))
        t3 = src("Editor/Mistrzowie/BraxChampionsHotelSobczakT03.cs")
        self.assertIn("var hotel=podiumInside.gameObject.AddComponent<BraxChampionsHotel>();", t3)
        self.assertIn('gosc.localPosition=new Vector3(5.4f,y0,-9.4f);', t3)                 # before the counter (x 6.05..7.1)

    def test_room_doors_open_only_for_their_guest(self):
        h = src("Mistrzowie/BraxChampionsHotel.cs"); d = src("City/BraxCityDoor.cs")
        t3 = src("Editor/Mistrzowie/BraxChampionsHotelSobczakT03.cs")
        self.assertIn('BraxChampionsInteriorDoor.Single("T03_ROOM_DOOR_"+number', t3)
        self.assertIn('d.id="T03_ROOM_DOOR_"+(f*100+nd%100);', t3)                         # renumbered per floor
        self.assertIn("if (Wazny && n == Pokoj) return false;", h)
        self.assertIn("if (gracz && korzen && Mathf.Abs(korzen.InverseTransformPoint(gracz.position).z) > scianaPokoi) return false;", h)
        self.assertIn("public static System.Func<BraxCityDoor,bool> Zamek;", d)
        self.assertIn("if(target<=.5f&&Zamknieta())", d)
        self.assertIn("if(Zamknieta()){", d)


if __name__ == "__main__":
    unittest.main()
