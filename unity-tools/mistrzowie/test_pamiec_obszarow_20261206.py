"""THE MEMORY GUARD OF THE AREAS (owner, APK 88 and APK 90: "jak dochodzę do Club Puls albo salon Braxhorn wywala mnie z gry").

PULS stands between the AQUAPARK and the block of the GALERIA G1, the salon inside G1's block: walking up to either read the
two heaviest interiors of the region at once (the APK 90 report: G1 275 MB, Aquapark 127 MB of scene bundle) on top of
everything held from the last 280 m. The streamer now weighs the areas by their bundles, keeps the heavy ones apart, lets
areas go sooner and keeps a memory budget from the phone's RAM (and Android's low-memory signal)."""
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
OBSZ = (A / "Mistrzowie/BraxChampionsObszary.cs").read_text(encoding="utf-8")
CONT = (A / "Updates/BraxContent.cs").read_text(encoding="utf-8")
PODZ = (A / "Editor/Mistrzowie/BraxChampionsPodzial.cs").read_text(encoding="utf-8")
RAPORT = ROOT / "docs/audyty/mistrzowie-apk-90/build-size-90.json"


def const(src, name):
    return float(re.search(r"\b" + name + r"\s*=\s*([\d.]+)f", src).group(1))


class Waga(unittest.TestCase):
    def test_the_scene_bundle_is_found_by_its_name(self):
        self.assertIn('string klucz = "_scenes_" + scene.ToLowerInvariant() + "_";', CONT)
        self.assertIn("o.waga = BraxContent.SceneBytes(o.scena);", OBSZ)
        sceny = re.findall(r'Strefa\("(Mistrzowie_[A-Za-z0-9_]+)"', PODZ)
        self.assertNotIn("Mistrzowie_G1_Galeria_Wnetrze", sceny)          # (an interior plan, its own test below)
        self.assertIn("Mistrzowie_PULS_Dyskoteka", sceny)
        pliki = json.loads(RAPORT.read_text(encoding="utf-8"))["filesBySize"]
        def waga(s):
            # as BraxContent.SceneBytes: "_scenes_<scene>_" then only the 32-digit hash (G1_Galeria is never G1_Galeria_Wnetrze)
            k = "_scenes_" + s.lower() + "_"
            for f in pliki:
                n = f["name"].lower(); i = n.rfind(k)
                if i >= 0 and n.endswith(".bundle") and re.fullmatch(r"[0-9a-f]{32}", n[i + len(k):-len(".bundle")]):
                    return f["bytes"]
            return 0
        self.assertIn('if (hash.Length == 32 && hash.All(ch => (ch >= \'0\' && ch <= \'9\') || (ch >= \'a\' && ch <= \'f\'))) return f.bytes;', CONT)
        prog = 100 * 1024 * 1024
        self.assertIn("public const long CiezkiBajty = 100L * 1024 * 1024;", OBSZ)
        ciezkie = sorted(s for s in sceny if waga(s) >= prog)
        self.assertEqual(ciezkie, ["Mistrzowie_Aquapark", "Mistrzowie_G1_Galeria"])        # the two heaviest interiors
        for s in ("Mistrzowie_PULS_Dyskoteka", "Mistrzowie_Salon_BraxhornAuto"):
            self.assertGreater(waga(s), 0, s)
            self.assertLess(waga(s), prog, s)

    def test_puls_between_the_two_heavy_ones_and_the_salon_in_g1s_block(self):
        ed = A / "Editor/Mistrzowie"
        puls = (ed / "BraxChampionsPuls.cs").read_text(encoding="utf-8")
        aqua = (ed / "BraxChampionsAquapark.cs").read_text(encoding="utf-8")
        g1 = (ed / "BraxChampionsG1.cs").read_text(encoding="utf-8")
        salon = (ed / "BraxChampionsSalonAuto.cs").read_text(encoding="utf-8")
        px0, px1 = const(puls, "X0"), const(puls, "X1")
        ax1 = float(re.search(r"X1=([\d.]+)f", aqua).group(1))
        gx0 = float(re.search(r"G1CentreX=([\d.]+)f", g1).group(1)) + float(re.search(r"G1SiteX0=(-?[\d.]+)f", g1).group(1))
        self.assertLess(ax1, px0)
        self.assertLess(px1, gx0)
        self.assertLess(px0 - ax1, 150)                  # both within the old 150 m of PULS
        self.assertLess(gx0 - px1, 150)
        self.assertGreaterEqual(const(salon, "X0"), gx0)  # the salon's site inside G1's block (x 817..1113)


class Wnetrza(unittest.TestCase):
    """6.12 (owner: "z zewnątrz widać bryły ... jak się wchodzi do środka to ładuje się wnętrze"; "żeby nie było ... w środku
    pusto"): the gallery's interior is an area of its own, read from 30 m of its facades; the building stays."""
    G1 = "".join((A / "Editor/Mistrzowie" / n).read_text(encoding="utf-8") for n in
                 ("BraxChampionsG1.cs", "BraxChampionsG1Kino.cs", "BraxChampionsG1Sklepy.cs", "BraxChampionsG1Lazienki.cs"))

    def test_the_interior_before_its_building(self):
        w = 'Wnetrze("Mistrzowie_G1_Galeria_Wnetrze", "G1 | GALERIA", "G1 building | structure", new[] { "G1 building |", "G1 site |" }, 60f, 100f),'
        self.assertIn(w, PODZ)
        self.assertLess(PODZ.index(w), PODZ.index('Strefa("Mistrzowie_G1_Galeria", "G1 | GALERIA", 150f, 280f, 80000),'))
        self.assertIn("var wezly = plan.wnetrze ? WezlyWnetrza(main, plan, krawedzie) : Wezly(main, plan);", PODZ)
        # no far copy for an interior (its building stands round it), and none is demanded
        self.assertIn("if (!plan.wnetrze)\n        {\n            try { kopia = ZDaleka(", PODZ)
        self.assertIn("if (!kopia && plan.koniec == null && !plan.wnetrze)", PODZ)

    def test_the_names_match_the_gallery(self):
        g1 = self.G1
        self.assertIn('var go=new GameObject("G1 | GALERIA GŁÓWNA + KINO MULTIPLEX', g1)        # the building's root
        self.assertIn('G1Shell();Flush("G1 building | structure, slabs, facades, roof");', g1)  # its envelope
        for zostaje in ('Flush("G1 site |', 'Flush("G1 building | the atrium', 'Flush("G1 building | 3D signs', 'Flush("G1 building | roof'):
            self.assertIn(zostaje, g1)
        for wnetrze in ('Flush("G1 interior | malls, shops, food court, services");', 'Flush("G1 interior | escalators, lifts, stairs");',
                        'var kinoRoot=Group(root,"G1 | KINO MULTIPLEX', 'g1Goods=Group(root,"G1 | towar sklepów', 'g1Mirrors=Group(root,"G1 lustra'):
            self.assertIn(wnetrze, g1)
        for pre in ("G1 building |", "G1 site |"):
            for wn in ("G1 interior |", "G1 | KINO MULTIPLEX", "G1 | towar sklepów", "G1 lustra |"):
                self.assertFalse(wn.startswith(pre))

    def test_parts_inside_the_envelope_references_made_whole(self):
        s = PODZ[PODZ.index("static List<Transform> WezlyWnetrza("):]
        s = s[:s.index("\n    }\n")]
        # the gallery: half a metre in from its envelope; the groups' buildings: the groups half a metre wider
        self.assertIn("var srodek = plan.grupy != null ? new Bounds(obrys.center, obrys.size + Vector3.one) : new Bounds(obrys.center, obrys.size - new Vector3(1f, 0f, 1f));", s)
        self.assertIn("if (plan.grupy != null) foreach (var g0 in grupy) wybrane.Add(g0);", s)
        self.assertIn("if (!Zostaje(c) && Wewnatrz(c)) wybrane.Add(c);", s)
        self.assertIn("if (dz != null && !Zostaje(dz) && !Zakazany(k.d.transform) && Wewnatrz(k.d.transform) && k.d.GetComponentsInChildren<Renderer>(true).Length == 0)", s)
        self.assertIn("else { Oddaj(wd); oddane++; }", s)
        self.assertIn("void Oddaj(Transform x) { wybrane.Remove(x); zakaz.Add(x); }", s)   # what is given back is never taken again

    def test_towers_and_apartments_by_their_interior_groups(self):
        wie = (A / "Editor/Mistrzowie/BraxChampionsWiezowce.cs").read_text(encoding="utf-8")
        apt = (A / "Editor/Mistrzowie/BraxChampionsApartments.cs").read_text(encoding="utf-8")
        self.assertIn('inside=new GameObject("lobby (finished)").transform;inside.SetParent(root,false);', wie)
        self.assertIn('inside=new GameObject("interior (finished, empty)").transform;inside.SetParent(root,false);', apt)
        self.assertIn('static readonly string[] Lobby = { "lobby (finished)" }, Mieszkania = { "interior (finished, empty)" };', PODZ)
        # the groups' names before the plan list (static fields are set in the order they are written)
        self.assertLess(PODZ.index("static readonly string[] Lobby"), PODZ.index("static readonly Plan[] Plany"))
        for t in ("T08", "T10", "T12", "T13"):
            w = 'WnetrzeGrup("Mistrzowie_%s_Wiezowiec_Wnetrze", "%s | ", Lobby),' % (t, t)
            self.assertIn(w, PODZ)
            self.assertLess(PODZ.index(w), PODZ.index('Strefa("Mistrzowie_%s_Wiezowiec"' % t))
        self.assertIn('WnetrzeGrup("Mistrzowie_T09_BraxhornTower_Wnetrze", "T09 | ", Lobby),', PODZ)
        for t in ("T04", "T05", "T06", "T07"):
            w = 'WnetrzeGrup("Mistrzowie_%s_Apartamenty_Wnetrze", "%s | APARTAMENTY", Mieszkania),' % (t, t)
            self.assertIn(w, PODZ)
            self.assertLess(PODZ.index(w), PODZ.index('Strefa("Mistrzowie_%s_Apartamenty"' % t))
        self.assertIn("=> new Plan { scena = scena, poczatek = budynek, grupy = grupy, zostaw = new string[0], wczytaj = wczytaj, zwolnij = zwolnij, wnetrze = true };", PODZ)
        # only invisible things are taken in across a border (a piece of the building never leaves with an interior)
        self.assertIn("k.d.GetComponentsInChildren<Renderer>(true).Length == 0) { wybrane.Add(k.d.transform); dobrane++; }", PODZ)

    def test_entertainment_centre_and_casino(self):
        e1 = (A / "Editor/Mistrzowie/BraxChampionsE1.cs").read_text(encoding="utf-8")
        for n in ('Flush("E1 site |', 'Flush("E1 shell | facades, portal, roof', 'Group(root,"E1 signs |', 'Flush("E1 interior | hall + reception',
                  'Flush("E1 interior | bowling 24 lanes', 'Flush("E1 B1 | garage', 'const string E1Root="E1 | CENTRUM ROZRYWKI'):
            self.assertIn(n, e1)
        w = 'Wnetrze("Mistrzowie_E1_Rozrywka_Wnetrze", "E1 | CENTRUM ROZRYWKI", "E1 shell |", new[] { "E1 site |", "E1 shell |", "E1 signs |", "E1 B1 |", "kolizje" }, 30f, 70f),'
        self.assertIn(w, PODZ)
        self.assertLess(PODZ.index(w), PODZ.index('Strefa("Mistrzowie_E1_Rozrywka"'))
        hall = (A / "Editor/Mistrzowie/BraxChampionsCasinoT11Hall.cs").read_text(encoding="utf-8")
        fac = (A / "Editor/Mistrzowie/BraxChampionsCasinoT11Facade.cs").read_text(encoding="utf-8")
        # Only the prefix is used by the scene splitter. Keep the real lobby and hall.
        self.assertRegex(hall, r'new GameObject\("T11 casino hall \| open, [^"]+"\)')
        self.assertIn('new GameObject("T11 rotunda lobby | chandelier', fac)
        w = 'WnetrzeGrup("Mistrzowie_T11_Kasyno_Wnetrze", "T11 | KASYNO WAWER", new[] { "T11 casino hall |", "T11 rotunda lobby |" }),'
        self.assertIn(w, PODZ)
        self.assertLess(PODZ.index(w), PODZ.index('Strefa("Mistrzowie_T11_Kasyno"'))
        # the groups found anywhere in the building, the top-most of a name only (the hall hangs under the casino's shell)
        self.assertIn("foreach (var t in b0.GetComponentsInChildren<Transform>(true))", PODZ)
        self.assertIn("for (var r = t.parent; r && r != b0; r = r.parent) if (Grupa(r)) { podGrupa = true; break; }", PODZ)

    def test_one_interior_at_a_time(self):
        self.assertIn("return new BraxChampionsObszary.Obszar { scena = plan.scena, granice = gr, wczytaj = plan.wczytaj, zwolnij = plan.zwolnij, wnetrze = plan.wnetrze };", PODZ)
        self.assertIn("public bool wnetrze;", OBSZ)
        g = OBSZ[OBSZ.index("if (doWczytania != null && doWczytania.wnetrze)"):]
        g = g[:g.index("// never two heavy interiors")]
        self.assertIn("if (o != null && o != doWczytania && o.wczytany && o.wnetrze && !Trzymane.Contains(o.scena))", g)
        self.assertIn("if (o.granice.Contains(p)) continue;", g)
        self.assertIn("obaWnetrza ? ZmianaWnetrza : ZapasKolejnosci", OBSZ)
        self.assertLess(OBSZ.index("ZostawPoprzedni(o, p)"), OBSZ.index("StartCoroutine(Zwolnij(o))"))
        self.assertIn("StartCoroutine(Zwolnij(o)); return;", g)
        self.assertIn("ZmianaWnetrza = 5f;", OBSZ)
        self.assertIn("public float Wczytaj => Ciezki ? Mathf.Min(wczytaj, CiezkiWczytaj) : wczytaj;", OBSZ)


class Straznik(unittest.TestCase):
    def test_heavy_ones_closer_and_never_two(self):
        self.assertIn("public const float CiezkiWczytaj = 150f, CiezkiZwolnij = 210f, ZapasZwolnienia = 60f, BliskoZawsze = 25f, NiskaPamiecSekund = 30f, ZmianaWnetrza = 5f;", OBSZ)
        self.assertIn("public float Wczytaj => Ciezki ? Mathf.Min(wczytaj, CiezkiWczytaj) : wczytaj;", OBSZ)
        self.assertIn("public float Zwolnij => Ciezki ? Mathf.Min(zwolnij, CiezkiZwolnij) : Mathf.Min(zwolnij, wczytaj + ZapasZwolnienia);", OBSZ)
        self.assertIn("o.odleglosc < zasieg", OBSZ)
        self.assertIn("float zasieg = start ? Mathf.Min(o.Wczytaj, StartPromien) : o.Wczytaj;", OBSZ)
        self.assertIn("o.odleglosc > o.Zwolnij", OBSZ)
        self.assertIn("if (o != null && o != doWczytania && o.wczytany && o.Ciezki && !o.granice.Contains(p) && !Trzymane.Contains(o.scena))", OBSZ)

    def test_budget_from_the_phone_and_room_made_first(self):
        # 7.12: a third of the phone's memory (two fifths were above what the owner's phone gave the game)
        # 19.12.2026: the same formula, its denominator a quarter in NISKA (TrybNiski), a third otherwise
        self.assertIn("static int Budzet() => Mathf.Clamp(SystemInfo.systemMemorySize * BudzetLicznik / mianownik, 1200, 3600);", OBSZ)
        self.assertIn("static int mianownik = BudzetMianownik;", OBSZ)
        self.assertIn("BudzetMb = Budzet();", OBSZ)
        self.assertIn("public const int MnoznikPamieci = 4, BudzetLicznik = 1, BudzetMianownik = 3;", OBSZ)
        self.assertIn("(UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() + (long)Texture.currentTextureMemory) / (1024 * 1024)", OBSZ)
        g = OBSZ[OBSZ.index("if (pelno)"):]
        # swept before the memory is read again, then the farthest area the player is not in goes, then a far one waits
        self.assertLess(g.index("if (sprzatac) { StartCoroutine(Sprzataj()); return; }"), g.index("Obszar zbedny = null;"))
        self.assertIn("o.wczytany && o.odGracza > BliskoZawsze && !Trzymane.Contains(o.scena)", g)
        self.assertLess(g.index("StartCoroutine(Zwolnij(zbedny)); return;"), g.index("doWczytania = null;"))
        self.assertIn("doWczytania != null && doWczytania.MozeCzekac", g)
        # never in the review player (every area must load there)
        self.assertIn("if (!Wszystko)", OBSZ)

    def test_android_low_memory_and_the_log(self):
        self.assertIn("void OnEnable() { Application.lowMemory += NiskaPamiec; }", OBSZ)
        self.assertIn("void OnDisable() { Application.lowMemory -= NiskaPamiec; }", OBSZ)
        self.assertIn("bool pelno = mem > BudzetMb || Time.unscaledTime < niskaDo;", OBSZ)
        self.assertIn('BraxStartLog.Etap("8 pamięć " + mem + "/" + BudzetMb + " MB · zwalniam "', OBSZ)
        self.assertIn('BraxStartLog.Etap("8 pamięć · budżet obszarów "', OBSZ)
        self.assertIn("pilneSprzatanie = false; ostatnieSprzatanie = Time.unscaledTime;", OBSZ)


if __name__ == "__main__":
    unittest.main()
