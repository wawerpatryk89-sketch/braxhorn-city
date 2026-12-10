using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>THE MARINA'S RENTAL OF JET SKIS AND BOATS - AN OFFICE ON LAND (owner 9.12.2026 14:42 "Wypożyczalnie skuterów wodnych
/// i łodzi masz zrobić", "Oba w marinie"; 17:23 on the floating hut: "To jest tylko ma być biuro z prawdziwym szyldem, kurwa,
/// ładnym, pięknym. W środku ma być wypełnione, tam będzie ktoś siedział i będzie tam pracował. Wypożyczalnia, biuro to jest",
/// "Na jednym zdjęciu to wygląda, jakby nad wodą stało, na wodzie"; 17:30 "I oferty, żeby tam były możliwość wypożyczenia
/// i kupna ... później będziemy ustalać ceny").
/// On the land behind the promenade's kiosks, facing the marina's jet skis and boats: the reserved plot Z4 (promenade_layout
/// DZIALKI_ZA_BUDKAMI, x 890-960, z -108..-90) gets its middle as the office's lot - paved flush with the lawn round it, a
/// paved path to it across the lawn from the promenade, between the benches. The office: 16 x 9 m, one storey,
///  - white render (Poly Haven White Stucco), timber-clad corner piers (Hinoki Planks), a graphite plinth and parapet;
///  - its front to the sea all glass in graphite frames, automatic sliding doors in the middle, a graphite canopy with
///    a timber soffit over them;
///  - THE SIGN on the graphite fascia: the BRAXHORN mark and WYPOŻYCZALNIA in polished gold 3D letters, SKUTERY WODNE •
///    ŁODZIE MOTOROWE under them in white; a light line under the fascia and a lamp on the letters at night; a low monument
///    sign with the same at the path's start by the promenade;
///  - INSIDE (large stone tiles, white plaster, a light ceiling): the brand wall behind the desk (walnut slats, the gold mark
///    and name), the worker's desk (teak, a white marble top) with a monitor, keyboard and mouse, a laptop, his
///    leather chair (a BraxSeat) and two client chairs before it; the waiting corner (the black leather sofa, an armchair,
///    the coffee table) and over it the framed photographs of our boats (18:13-18:38: every boat of the marina - the
///    owner's motorboats in their colours, the classic in its three, the jet ski, the yacht - twelve); the two OFFER boards (WYPOŻYCZENIE, SPRZEDAŻ) on the east wall; life jackets on a rail; a drawer
///    cabinet, plants, pendant lamps over the desk, light panels; the light inside always on;
///  - two AKCJA points before the desk: WYPOŻYCZ and KUP (a jet ski or a motorboat) - the worker answers; the prices and the
///    payment from the wallet come once the owner sets the prices (17:30).
/// The worker: his place at the desk is marked (BRAXHORN obsada) and his chair is there; the region's character packs have
/// no seated person (postacie_01: walking and standing only) - reported, not substituted.
/// Plan units (nominal metres); the ground at the promenade's paving height (PAVING_Y .16).</summary>
public static class BraxChampionsWypozyczalnia
{
    static float K => BraxClaudeOsiedle.K;
    const string Folder = "Assets/PlayableGenerated/Mistrzowie/Meshes/Harbour";
    public const float LX0 = 913f, LX1 = 941f, LZ0 = -108f, LZ1 = -90f;               // the office's lot on plot Z4
    public const float BX0 = 919f, BX1 = 935f, BZ0 = -101f, BZ1 = -92f;               // the building (its glass front at BZ0)
    public const float SX0 = 926f, SX1 = 929f, SZ0 = -120f;                           // the path from the promenade's edge
    public const float Teren = .16f, FFL = .18f, Sufit = 3.38f, Dach = 3.7f, Attyka = 4.3f, Witryna = 3.05f;
    public const float DrzwiX = 927f, Drzwi = 2f, DrzwiH = 2.45f, Mur = .25f;
    public const string Napis = "WYPOŻYCZALNIA", Podpis = "SKUTERY WODNE • ŁODZIE MOTOROWE";
    public const string AkcjaWypozycz = "WYPOŻYCZ SKUTER ALBO ŁÓDŹ", AkcjaKup = "KUP SKUTER ALBO ŁÓDŹ";
    // 18:13-18:14 (owner: "mógłbyś zrobić obrazki ... na ścianach, jakie mamy łodzie i motorówki. Jachty", "skutery wodne, motorówki
    // i jachty ... będę później więcej tych motorówek robił"): photographs of the marina's own boats (unity-tools/mistrzowie/
    // wypozyczalnia/obrazy_lodzi.py renders the very models that lie at its berths), framed on the waiting corner's wall
    public const string Obrazy = "Assets/Source/Mistrzowie/Wypozyczalnia/obrazy/";
    // 18:38 (owner: his motorboats repainted, "I wtedy dopiero byśmy porobić zdjęcia ... Każdego"): every boat of the marina
    // photographed - his (the photographs of his boats only encrypted, as the boats: motorowki/zdjecia_lodzi.py -> the pack
    // braxhorn-sklep-motorowki-zdjecia-01) and the classic in its three colours, the jet ski, the yacht (this folder); a gallery
    // of twelve over the waiting corner, two rows of six
    // 21:35 his Tripo boats off the marina ("do wyjebania"): the classic's three colours (berths 01-03 show them). 23:12-23:16
    // his two new models (the racer and the Apex X12, two colours each, berths 04-07): their photographs only encrypted, in
    // their boats' pack (braxhorn-sklep-motorowki-02 -> motorowki_02/_tekstury/zdjecia, obrazy_lodzi.py renders them)
    public const string ObrazyWlasciciela = "Assets/Source/Prywatne/Miasto/motorowki_02/_tekstury/zdjecia/";
    // 21:17 (owner: "każdy ... numerek swój ... Ile koni ma, jaką prędkość osiąga ... gdzie wchodzisz do wypożyczalni i sobie
    // wybierasz, chcesz taką, tyle koni"): the motorboats in their numbers' order, each with its card under it
    // (BraxChampionsMotorowkiKarty: "02 • SPORT CZERWIEŃ" in gold, "2 X 1100 KM • 145 KM/H" under it) - the number is the
    // berth's and is on the boat's sides; miejsce -1: the jet ski and the yacht, their name only
    public static readonly (string plik, int miejsce, string podpis, bool wlasciciela)[] Lodzie =
    {
        // (10.12 the berths mixed: five models two of each, the Vortex R12 in cobalt and graphite)
        ("motorowka", 0, "", false), ("racer_czerwony", 1, "", true), ("apex_kobalt", 2, "", true), ("speedster_mahon", 3, "", true),
        ("vortex_kobalt", 4, "", true), ("motorowka_heban", 5, "", false), ("racer_czarny", 6, "", true), ("apex_pomarancz", 7, "", true),
        ("gt_heban", 8, "", true), ("vortex_grafit", 9, "", true),
        ("skuter_wodny", -1, "SKUTER WODNY", false), ("jacht", -1, "JACHT", false),
    };
    public static string PodpisObrazu(int i) => Lodzie[i].miejsce < 0 ? Lodzie[i].podpis
        : BraxChampionsMotorowkiKarty.Numer(Lodzie[i].miejsce) + " • " + BraxChampionsMotorowkiKarty.Karty[Lodzie[i].miejsce].nazwa;
    public static string Osiagi(int i) => Lodzie[i].miejsce < 0 ? ""
        : BraxChampionsMotorowkiKarty.Moc(Lodzie[i].miejsce) + " • " + BraxChampionsMotorowkiKarty.Predkosc(Lodzie[i].miejsce);
    public static int Kamizelek, Modeli, Siedzisk, Obrazow;
    static Transform kol;

    public static void Zbuduj(Transform rodzic)
    {
        Kamizelek = Modeli = Siedzisk = Obrazow = 0;
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        BraxChampionsLatarnieBudowa.Materialy();
        var root = new GameObject("MARINA | wypożyczalnia skuterów wodnych i łodzi (biuro na lądzie)").transform; root.SetParent(rodzic, false);
        kol = new GameObject("kolizje").transform; kol.SetParent(root, false);
        // ---- materials (Poly Haven), the outside's for the facade's light, the inside's for the interior's
        var bruk = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_bruk", "rectangular_paving", 2f, Color.white);
        var kraw = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_krawezniki", "granite_tile", 1f, new Color(.92f, .92f, .92f));
        var tynk = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_tynk", "white_stucco_02", 2f, Color.white);
        var lamele = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_lamele", "hinoki_planks", 1.6f, Color.white);
        BraxChampionsInteriorLight.Facade(tynk); BraxChampionsInteriorLight.Facade(lamele);
        var tynkW = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_tynk_wnetrze", "white_stucco_02", 2f, Color.white);
        var orzech = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_orzech", "smoked_walnut_veneer", 1f, Color.white);
        var podloga = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_posadzka", "large_floor_tiles_02", 2f, Color.white);
        var teak = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_teak", "teak_veneer", 1f, Color.white);
        var marmur = BraxChampionsFoundation.SourceMaterial("marina_wypozyczalnia_marmur", "marble_01", 1.2f, Color.white);
        var sufit = BraxChampionsHarbour.Surface("marina_wypozyczalnia_sufit", new Color(.93f, .93f, .91f), .8f, 0f);
        foreach (var x in new[] { tynkW, orzech, teak, marmur }) BraxChampionsInteriorLight.Apply(x, BraxChampionsInteriorLight.Walls);
        BraxChampionsInteriorLight.Apply(podloga, .85f); BraxChampionsInteriorLight.Apply(sufit, BraxChampionsInteriorLight.Ceilings);
        var panel = BraxChampionsHarbour.Surface("marina_wypozyczalnia_panel_led", new Color(.95f, .95f, .93f), .3f, 0f, new Color(1.6f, 1.5f, 1.3f));
        var szyba = BraxChampionsHarbour.Surface("marina_wypozyczalnia_szyba", new Color(.42f, .48f, .52f, .32f), .05f, 0f, null, true);
        var zloto = BraxChampionsFoundation.ZlotoPolerowane("marina_wypozyczalnia_zloto");
        var biel = BraxChampionsHarbour.Surface("marina_wypozyczalnia_litery", new Color(.94f, .94f, .92f), .35f, 0f);
        var graf = BraxChampionsHarbour.Graphite; var stal = BraxChampionsHarbour.Steel; var led = BraxChampionsLatarnieBudowa.LedDzien;
        var m = new BraxChampionsMeshBatch();
        float cx = (BX0 + BX1) * .5f, cz = (BZ0 + BZ1) * .5f;

        // ---- THE LOT: paved flush with the lawn over the plot's base, granite kerbs where the plot's base stays on either side;
        // the path to it across the lawn from the promenade (between the benches at x 923 and 932), kerbed
        m.BoxMinMax(bruk, LX0, LX1, -.32f, Teren, LZ0, LZ1);
        m.BoxMinMax(kraw, LX0 - .12f, LX0, -.32f, Teren + .03f, LZ0, LZ1);
        m.BoxMinMax(kraw, LX1, LX1 + .12f, -.32f, Teren + .03f, LZ0, LZ1);
        BraxChampionsMeshBatch.Collider(kol, "plac wypożyczalni", new Vector3((LX0 + LX1) * .5f, Teren - .24f, (LZ0 + LZ1) * .5f), new Vector3(LX1 - LX0 + .24f, .48f, LZ1 - LZ0));
        m.BoxMinMax(bruk, SX0, SX1, Teren - .15f, Teren + .012f, SZ0, LZ0);
        m.BoxMinMax(kraw, SX0 - .1f, SX0, Teren - .15f, Teren + .03f, SZ0, LZ0);
        m.BoxMinMax(kraw, SX1, SX1 + .1f, Teren - .15f, Teren + .03f, SZ0, LZ0);
        BraxChampionsMeshBatch.Collider(kol, "ścieżka do wypożyczalni", new Vector3((SX0 + SX1) * .5f, Teren - .06f, (SZ0 + LZ0) * .5f), new Vector3(SX1 - SX0 + .2f, .15f, LZ0 - SZ0));

        // ---- THE BUILDING: walls (render outside, plaster inside), the floor, the ceiling, the roof
        m.BoxMinMax(podloga, BX0 + Mur, BX1 - Mur, Teren, FFL, BZ0, BZ1 - Mur);
        BraxChampionsMeshBatch.Collider(kol, "posadzka wypożyczalni", new Vector3(cx, FFL - .05f, cz), new Vector3(BX1 - BX0, .1f, BZ1 - BZ0));
        m.BoxMinMax(tynk, BX0, BX0 + Mur, Teren, Attyka, BZ0, BZ1);                                               // west
        m.BoxMinMax(tynk, BX1 - Mur, BX1, Teren, Attyka, BZ0, BZ1);                                               // east
        m.BoxMinMax(tynk, BX0 + Mur, BX1 - Mur, Teren, Attyka, BZ1 - Mur, BZ1);                                   // back (to the road)
        m.BoxMinMax(tynkW, BX0 + Mur, BX0 + Mur + .01f, FFL, Sufit, BZ0 + .3f, BZ1 - Mur);
        m.BoxMinMax(tynkW, BX1 - Mur - .01f, BX1 - Mur, FFL, Sufit, BZ0 + .3f, BZ1 - Mur);
        m.BoxMinMax(tynkW, BX0 + Mur, BX1 - Mur, FFL, Sufit, BZ1 - Mur - .01f, BZ1 - Mur);
        foreach (var (a, b, z0, z1) in new[] { (BX0, BX0 + Mur, BZ0, BZ1), (BX1 - Mur, BX1, BZ0, BZ1), (BX0, BX1, BZ1 - Mur, BZ1) })
            BraxChampionsMeshBatch.Collider(kol, "ściana wypożyczalni", new Vector3((a + b) * .5f, (Teren + Attyka) * .5f, (z0 + z1) * .5f), new Vector3(b - a, Attyka - Teren, z1 - z0));
        // the graphite plinth round the render, the timber-clad corner piers of the glass front
        m.BoxMinMax(graf, BX0 - .02f, BX0, Teren, Teren + .3f, BZ0 + .3f, BZ1 + .02f);
        m.BoxMinMax(graf, BX1, BX1 + .02f, Teren, Teren + .3f, BZ0 + .3f, BZ1 + .02f);
        m.BoxMinMax(graf, BX0 - .02f, BX1 + .02f, Teren, Teren + .3f, BZ1, BZ1 + .02f);
        m.BoxMinMax(lamele, BX0 - .02f, BX0 + .6f, Teren, Witryna, BZ0 - .02f, BZ0 + .3f);
        m.BoxMinMax(lamele, BX1 - .6f, BX1 + .02f, Teren, Witryna, BZ0 - .02f, BZ0 + .3f);
        // the ceiling (its light panels), the roof's slab and membrane, the parapet's graphite coping
        m.BoxMinMax(sufit, BX0 + Mur, BX1 - Mur, Sufit, Sufit + .02f, BZ0 + .3f, BZ1 - Mur);
        foreach (var (px, pz) in new[] { (921.6f, -98.6f), (921.6f, -94.6f), (932.4f, -98.6f), (932.4f, -94.6f), (DrzwiX, -99.4f) })
            m.BoxMinMax(panel, px - .3f, px + .3f, Sufit - .012f, Sufit, pz - .3f, pz + .3f);
        m.BoxMinMax(graf, BX0 + Mur, BX1 - Mur, Sufit + .02f, Dach, BZ0 + .3f, BZ1 - Mur);
        m.BoxMinMax(graf, BX0 - .05f, BX1 + .05f, Attyka, Attyka + .06f, BZ0 - .25f, BZ0 + .3f);
        m.BoxMinMax(graf, BX0 - .05f, BX1 + .05f, Attyka, Attyka + .06f, BZ1 - Mur, BZ1 + .05f);
        m.BoxMinMax(graf, BX0 - .05f, BX0 + Mur, Attyka, Attyka + .06f, BZ0 + .3f, BZ1 - Mur);
        m.BoxMinMax(graf, BX1 - Mur, BX1 + .05f, Attyka, Attyka + .06f, BZ0 + .3f, BZ1 - Mur);
        // a service door in the back wall (teak in a graphite frame)
        m.BoxMinMax(graf, 931.4f, 932.6f, Teren, Teren + 2.3f, BZ1, BZ1 + .03f);
        m.BoxMinMax(teak, 931.5f, 932.5f, Teren + .02f, Teren + 2.2f, BZ1 + .03f, BZ1 + .05f);
        m.Box(stal, new Vector3(932.35f, Teren + 1.05f, BZ1 + .08f), new Vector3(.03f, .3f, .03f));

        // ---- THE GLASS FRONT: graphite frames, mullions, the door's opening in the middle; fixed glass either side
        float g0 = BX0 + .6f, g1 = BX1 - .6f, dx0 = DrzwiX - Drzwi * .5f, dx1 = DrzwiX + Drzwi * .5f, zs = BZ0 + .06f;
        m.BoxMinMax(graf, g0, dx0, Teren, FFL + .06f, BZ0, BZ0 + .14f);
        m.BoxMinMax(graf, dx1, g1, Teren, FFL + .06f, BZ0, BZ0 + .14f);
        m.BoxMinMax(graf, dx0, dx1, Teren, FFL + .005f, BZ0 - .05f, BZ0 + .3f);                                  // the threshold
        m.BoxMinMax(graf, g0, g1, Witryna - .08f, Witryna, BZ0, BZ0 + .14f);
        m.BoxMinMax(graf, dx0, dx1, DrzwiH, DrzwiH + .08f, BZ0, BZ0 + .14f);                                     // the door's transom
        var slupki = new[] { g0, 921.7f, 923.85f, dx0, dx1, 930.15f, 932.3f, g1 };
        foreach (float sx in slupki) m.BoxMinMax(graf, sx - .04f, sx + .04f, FFL, Witryna, BZ0, BZ0 + .14f);
        for (int i = 0; i < slupki.Length - 1; i++)
        {
            float a = slupki[i] + .04f, b = slupki[i + 1] - .04f;
            if (Mathf.Abs(slupki[i] - dx0) < .01f) { m.BoxMinMax(szyba, a, b, DrzwiH + .08f, Witryna - .08f, zs - .01f, zs + .01f); continue; }
            m.BoxMinMax(szyba, a, b, FFL + .06f, Witryna - .08f, zs - .01f, zs + .01f);
        }
        BraxChampionsMeshBatch.Collider(kol, "witryna", new Vector3((g0 + dx0) * .5f, (Teren + Witryna) * .5f, BZ0 + .07f), new Vector3(dx0 - g0, Witryna - Teren, .14f));
        BraxChampionsMeshBatch.Collider(kol, "witryna", new Vector3((dx1 + g1) * .5f, (Teren + Witryna) * .5f, BZ0 + .07f), new Vector3(g1 - dx1, Witryna - Teren, .14f));
        // the fascia over the glass to the parapet, its inside face over the window head
        m.BoxMinMax(graf, BX0 - .05f, BX1 + .05f, Witryna, Attyka, BZ0 - .25f, BZ0 + .3f);
        // the canopy over the doors: a graphite slab, its timber soffit, two downlights in it
        m.BoxMinMax(graf, dx0 - 1f, dx1 + 1f, Witryna - .1f, Witryna, BZ0 - 1.6f, BZ0 - .25f);
        m.BoxMinMax(lamele, dx0 - .95f, dx1 + .95f, Witryna - .11f, Witryna - .1f, BZ0 - 1.55f, BZ0 - .25f);
        foreach (float lx in new[] { DrzwiX - .8f, DrzwiX + .8f }) m.Cylinder(led, new Vector3(lx, Witryna - .125f, BZ0 - .9f), .07f, .015f, 16, Quaternion.identity, false, true);

        // ---- THE SIGN on the fascia: the BRAXHORN mark and WYPOŻYCZALNIA in polished gold, the line under them in white;
        // a light line under the fascia (it glows at night)
        float zf = BZ0 - .25f;
        BraxChampionsKlubKladow.Znak(m, zloto, new Vector3(921.05f, 3.62f, zf - .015f), 180f, 1.35f);
        BraxChampionsLetters3D.Text(m, zloto, zloto, Napis, new Vector3(928.4f, 3.5f, zf), 180f, .56f, .08f, .12f, 10.4f);
        BraxChampionsLetters3D.Text(m, biel, graf, Podpis, new Vector3(928.4f, 3.17f, zf), 180f, .17f, .02f, .16f, 7.5f);
        m.BoxMinMax(led, BX0 + .65f, BX1 - .65f, Witryna + .01f, Witryna + .035f, zf - .02f, zf);
        // the monument sign at the path's start by the promenade (east of it, its face to the promenade): a granite plinth,
        // a graphite slab, the gold mark and name, the white line; a light line along its plinth
        float mx0 = SX1 + .7f, mx1 = mx0 + 2.8f, mz = -117.3f, mc = (mx0 + mx1) * .5f;
        m.BoxMinMax(kraw, mx0 - .05f, mx1 + .05f, Teren - .1f, Teren + .25f, mz - .05f, mz + .35f);
        m.BoxMinMax(graf, mx0, mx1, Teren + .25f, Teren + 1.2f, mz, mz + .3f);
        BraxChampionsKlubKladow.Znak(m, zloto, new Vector3(mc, Teren + .9f, mz - .015f), 180f, .55f);
        BraxChampionsLetters3D.Text(m, zloto, zloto, Napis, new Vector3(mc, Teren + .54f, mz), 180f, .2f, .04f, .12f, 2.5f);
        BraxChampionsLetters3D.Text(m, biel, graf, "SKUTERY • ŁODZIE", new Vector3(mc, Teren + .34f, mz), 180f, .09f, .015f, .16f, 2f);
        m.BoxMinMax(led, mx0, mx1, Teren + .25f, Teren + .27f, mz - .06f, mz - .04f);
        BraxChampionsMeshBatch.Collider(kol, "tablica wypożyczalni", new Vector3(mc, Teren + .6f, mz + .15f), new Vector3(mx1 - mx0 + .1f, 1.2f, .4f));

        // ---- INSIDE: THE BRAND WALL behind the desk (walnut slats on graphite, the gold mark and name, a light line at its top)
        float zw = BZ1 - Mur - .01f, zl = zw - .075f;
        m.BoxMinMax(graf, 922.2f, 931.8f, FFL, Sufit, zw - .04f, zw);
        for (float lx = 922.25f; lx < 931.76f; lx += .1f) m.BoxMinMax(orzech, lx, lx + .055f, FFL, Sufit, zl, zw - .04f);    // walnut slats
        Znak2(m, zloto, new Vector3(DrzwiX, 2.78f, zl - .015f), .95f);
        BraxChampionsLetters3D.Text(m, zloto, zloto, Napis, new Vector3(DrzwiX, 2.18f, zl), 180f, .34f, .05f, .12f, 6f);
        m.BoxMinMax(panel, 922.3f, 931.7f, Sufit - .06f, Sufit - .035f, zl - .03f, zl);
        // THE DESK facing the door: teak pedestals and front panel, a white marble top; on it the monitor, the keyboard and
        // mouse, a laptop (the worker sits behind it, north, facing the door)
        const float dz0 = -96.05f, dz1 = -95.15f, dh = .74f;
        m.BoxMinMax(teak, 925.85f, 926.35f, FFL, FFL + dh, dz0 + .05f, dz1 - .05f);
        m.BoxMinMax(teak, 927.65f, 928.15f, FFL, FFL + dh, dz0 + .05f, dz1 - .05f);
        m.BoxMinMax(teak, 926.35f, 927.65f, FFL + .14f, FFL + dh, dz0 + .03f, dz0 + .07f);
        m.BoxMinMax(marmur, 925.8f, 928.2f, FFL + dh, FFL + dh + .035f, dz0, dz1);
        foreach (float px in new[] { 926.1f, 927.9f }) m.BoxMinMax(stal, px - .08f, px + .08f, FFL + .45f, FFL + .47f, dz1 - .06f, dz1 - .04f);   // drawer pulls
        BraxChampionsMeshBatch.Collider(kol, "biurko", new Vector3(DrzwiX, FFL + .39f, (dz0 + dz1) * .5f), new Vector3(2.4f, .78f, dz1 - dz0));
        float yb = FFL + dh + .035f;
        var kat = new BraxKatalog.Ctx { m = m, root = root, cols = kol, unit = K, water = null, inst = root, seat = Siedzisko };
        BraxKatalog.Monitor(kat, new Vector3(926.75f, yb, -95.85f), Vector3.forward, 3, 24f);
        BraxKatalog.KeyboardMouse(kat, new Vector3(926.75f, yb, -95.42f), Vector3.forward);
        BraxKatalog.Laptop(kat, new Vector3(927.75f, yb, -95.55f), Vector3.forward, 4);
        // his leather chair behind it, the two clients' chairs before it
        Model(root, "ArenaLobby/modern_arm_chair_01/modern_arm_chair_01_2k.gltf", "fotel pracownika", new Vector3(DrzwiX, FFL, -94.5f), 180f);
        Siedzisko(new Vector3(DrzwiX, FFL + .45f, -94.45f), Vector3.back, "FOTEL");
        var pracownik = new GameObject("BRAXHORN obsada: pracownik wypożyczalni (siedzi przy biurku, pracuje)").transform; pracownik.SetParent(root, false);
        pracownik.localPosition = new Vector3(DrzwiX, FFL, -94.5f) * K; pracownik.localRotation = Quaternion.Euler(0f, 180f, 0f);
        BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA_PRACOWNIK: brak postaci siedzącej w paczkach regionu (postacie_01: tylko chodzące i stojące) - stanowisko i fotel pracownika są, postać do dodania");
        foreach (float px in new[] { 926.4f, 927.6f })
        {
            Model(root, "HotelSobczak/dining_chair_02/dining_chair_02_2k.gltf", "krzesło klienta", new Vector3(px, FFL, -96.75f), 0f);
            Siedzisko(new Vector3(px, FFL + .46f, -96.8f), Vector3.forward, "KRZESŁO");
        }
        // the pendant lamps over the desk, the drawer cabinet by the brand wall
        foreach (float px in new[] { 926.2f, DrzwiX, 927.8f }) Model(root, "HotelSobczak/modern_ceiling_lamp_01/modern_ceiling_lamp_01_1k.gltf", "lampa nad biurkiem", new Vector3(px, Sufit, -95.6f), 0f, false, true);
        Model(root, "Premium/drawer_cabinet/drawer_cabinet_1k.gltf", "szafka z szufladami", new Vector3(933.3f, FFL, -92.55f), 180f, true);
        // THE WAITING CORNER (west): the black leather sofa against the wall, the coffee table, an armchair
        Model(root, "ArenaLobby/sofa_02/sofa_02_2k.gltf", "sofa dla klientów", new Vector3(919.72f, FFL, -96.9f), 90f, true);
        foreach (float sz in new[] { -97.45f, -96.35f }) Siedzisko(new Vector3(919.85f, FFL + .48f, sz), Vector3.right, "SOFA");
        Model(root, "HotelSobczak/modern_coffee_table_01/modern_coffee_table_01_2k.gltf", "stolik", new Vector3(921.05f, FFL, -96.9f), 90f, true);
        Model(root, "ArenaLobby/modern_arm_chair_01/modern_arm_chair_01_2k.gltf", "fotel dla klienta", new Vector3(922.5f, FFL, -96.9f), -90f, true);
        Siedzisko(new Vector3(922.45f, FFL + .45f, -96.9f), Vector3.left, "FOTEL");
        // the pictures of our boats over the waiting corner (the west wall, facing the room)
        ObrazyLodzi(m, graf, zloto, biel);
        // plants in the corners
        Model(root, "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf", "roślina", new Vector3(919.85f, FFL, -100.35f), 30f, true);
        Model(root, "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf", "roślina", new Vector3(934.15f, FFL, -100.35f), 200f, true);
        Model(root, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", "roślina", new Vector3(922.75f, FFL, -92.8f), 110f, true);
        // the offer boards on the east wall, facing the room: WYPOŻYCZENIE and SPRZEDAŻ (the prices: owner 17:30, later)
        Oferta(m, graf, zloto, biel, -95.25f, "WYPOŻYCZENIE");
        Oferta(m, graf, zloto, biel, -98.25f, "SPRZEDAŻ");
        // the life jackets on a steel rail, the back wall's west part
        m.BoxMinMax(stal, 919.55f, 921.95f, FFL + 1.78f, FFL + 1.82f, zw - .06f, zw);
        foreach (float kx in new[] { 920.0f, 920.75f, 921.5f }) Kamizelka(root, new Vector3(kx, FFL + .95f, zw - .15f), 180f, Kamizelek);
        // the plants flanking the doors outside, under the canopy
        Model(root, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", "roślina przy wejściu", new Vector3(dx0 - .7f, Teren, BZ0 - .55f), 20f, true);
        Model(root, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", "roślina przy wejściu", new Vector3(dx1 + .7f, Teren, BZ0 - .55f), 250f, true);
        m.Build(root, "wypożyczalnia: biuro, plac i szyld", Folder, true);

        // ---- the automatic sliding doors (glass in graphite frames, steel bar handles), behind the glass front's plane
        DrzwiAuto(root, szyba, graf, stal);
        // ---- AKCJA before the desk: rent / buy (the worker answers; the prices and the payment: owner 17:30, later)
        Akcja(root, "wypozyczalnia_wypozycz", AkcjaWypozycz, "Wypożyczamy skutery wodne i łodzie motorowe. Cennik właśnie ustalamy - zapraszam wkrótce!", new Vector3(925.5f, FFL, -97.35f), pracownik);
        Akcja(root, "wypozyczalnia_kup", AkcjaKup, "Skuter wodny albo łódź motorowa na własność - sprzedajemy. Ceny wkrótce, zapraszam!", new Vector3(928.5f, FFL, -97.35f), pracownik);
        // ---- the light inside, always on (as the bank's hall)
        var w = new GameObject("wypożyczalnia: światła wnętrza").transform; w.SetParent(root, false);
        foreach (var p in new[] { new Vector3(921.5f, 3.0f, -96.6f), new Vector3(DrzwiX, 3.0f, -96.6f), new Vector3(932.5f, 3.0f, -96.6f) })
        {
            var o = new GameObject("lampa wypożyczalni"); o.transform.SetParent(w, false); o.transform.localPosition = p * K;
            var l = o.AddComponent<Light>(); l.type = LightType.Point; l.range = 8f * K; l.intensity = 1.05f; l.color = new Color(1f, .93f, .84f);
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex;
        }
        // ---- at night: the canopy's downlights, a lamp on the sign's letters, the monument sign; the light lines glow
        var n = new GameObject("wypożyczalnia: światła nocą").transform; n.SetParent(root, false);
        var lista = new List<GameObject>
        {
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(DrzwiX - .8f, Witryna - .3f, BZ0 - .9f), 7f, 1.1f, "pod daszkiem"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(DrzwiX + .8f, Witryna - .3f, BZ0 - .9f), 7f, 1.1f, "pod daszkiem"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(925.5f, 2.4f, BZ0 - 3.2f), 9f, 1.2f, "na szyld"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(mc, Teren + .5f, mz - 1.2f), 4f, .8f, "na tablicę przy ścieżce")
        };
        BraxChampionsLatarnieBudowa.Grupa(root.gameObject, lista, true);
        Debug.Log("MISTRZOWIE_MARINA_WYPOZYCZALNIA office on land, plot Z4 x " + BX0 + ".." + BX1 + " z " + BZ0 + ".." + BZ1 + ", models=" + Modeli +
                  " jackets=" + Kamizelek + " seats=" + Siedzisk + " boat pictures=" + Obrazow + " (owner 9.12 17:23 \"ma być biuro z prawdziwym szyldem\", 17:30 \"możliwość wypożyczenia i kupna\")");
    }

    // the brand mark on the brand wall (the same strokes as the sign's, flat to the slats)
    static void Znak2(BraxChampionsMeshBatch m, Material mat, Vector3 c, float w) => BraxChampionsKlubKladow.Znak(m, mat, c, 180f, w);

    /// <summary>An offer board on the east wall (its face to the room, -x) centred at z: a graphite panel in a gold frame,
    /// the heading in gold, the two offers in white, a gold rule between.</summary>
    static void Oferta(BraxChampionsMeshBatch m, Material graf, Material zloto, Material biel, float z, string naglowek)
    {
        float x = BX1 - Mur - .01f, y0 = FFL + 1.05f, y1 = FFL + 2.35f, z0 = z - 1.1f, z1 = z + 1.1f;
        m.BoxMinMax(graf, x - .04f, x, y0, y1, z0, z1);
        m.BoxMinMax(zloto, x - .05f, x - .04f, y0, y0 + .025f, z0, z1); m.BoxMinMax(zloto, x - .05f, x - .04f, y1 - .025f, y1, z0, z1);
        m.BoxMinMax(zloto, x - .05f, x - .04f, y0, y1, z0, z0 + .025f); m.BoxMinMax(zloto, x - .05f, x - .04f, y0, y1, z1 - .025f, z1);
        BraxChampionsLetters3D.Text(m, zloto, zloto, naglowek, new Vector3(x - .04f, y1 - .32f, z), -90f, .17f, .015f, .12f, 1.9f);
        m.BoxMinMax(zloto, x - .05f, x - .04f, y1 - .42f, y1 - .41f, z0 + .3f, z1 - .3f);
        BraxChampionsLetters3D.Text(m, biel, graf, "SKUTERY WODNE", new Vector3(x - .04f, y1 - .72f, z), -90f, .1f, .01f, .14f, 1.7f);
        BraxChampionsLetters3D.Text(m, biel, graf, "ŁODZIE MOTOROWE", new Vector3(x - .04f, y1 - .98f, z), -90f, .1f, .01f, .14f, 1.7f);
    }

    /// <summary>The boats' photographs on the west wall over the sofa, facing the room (+x): two rows of six, each a 0.76 x 0.51 m
    /// print on a white mat in a graphite frame, its number and name in gold under it and its engines and top speed in white
    /// under those; a missing picture is reported, its frame left out.</summary>
    static void ObrazyLodzi(BraxChampionsMeshBatch m, Material rama, Material zloto, Material passe)
    {
        float x = BX0 + Mur + .01f, w = .76f, h = .507f;
        for (int i = 0; i < Lodzie.Length && i < 12; i++)
        {
            var (plik, _, _, jego) = Lodzie[i]; string podpis = PodpisObrazu(i), osiagi = Osiagi(i);
            string sciezka = (jego ? ObrazyWlasciciela : Obrazy) + plik + ".jpg";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(sciezka);
            if (!tex) { BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA_OBRAZ: brak " + sciezka + (jego ? " (paczka braxhorn-sklep-motorowki-02)" : " (wypozyczalnia/obrazy_lodzi.py)") + " - bez obrazu " + podpis); continue; }
            var mat = BraxChampionsHarbour.Surface("marina_wypozyczalnia_obraz_" + plik, Color.white, .55f, 0f);
            mat.SetTexture("_MainTex", tex); BraxChampionsInteriorLight.Apply(mat, BraxChampionsInteriorLight.Ceilings);
            float z = -99.95f + (i % 6) * 1.38f, yc = FFL + (i < 6 ? 2.40f : 1.58f);
            float y0 = yc - h * .5f, y1 = yc + h * .5f, z0 = z - w * .5f, z1 = z + w * .5f;
            m.BoxMinMax(rama, x, x + .03f, y0 - .06f, y1 + .06f, z0 - .06f, z1 + .06f);
            m.BoxMinMax(passe, x + .03f, x + .035f, y0 - .035f, y1 + .035f, z0 - .035f, z1 + .035f);
            float xf = x + .037f;
            Vector3 a = new Vector3(xf, y0, z0), b = new Vector3(xf, y1, z0), c = new Vector3(xf, y1, z1), d = new Vector3(xf, y0, z1);
            m.QuadUV(mat, a, b, c, d, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));   // its face to the room (+x)
            BraxChampionsLetters3D.Text(m, zloto, zloto, podpis, new Vector3(x, y0 - .13f, z), 90f, .055f, .008f, .14f, .86f);
            if (osiagi != "") BraxChampionsLetters3D.Text(m, passe, rama, osiagi, new Vector3(x, y0 - .205f, z), 90f, .042f, .006f, .14f, .86f);
            Obrazow++;
        }
    }

    static void DrzwiAuto(Transform root, Material szyba, Material rama, Material inox)
    {
        var d = new GameObject("WYPOŻYCZALNIA | drzwi automatyczne").transform; d.SetParent(root, false);
        d.localPosition = new Vector3(DrzwiX, FFL, BZ0 + .21f) * K;
        var auto = d.gameObject.AddComponent<BraxDrzwiAutomatyczne>(); auto.nazwa = "WYPOŻYCZALNIA"; auto.przesuw = Drzwi * .5f * K; auto.zasieg = 2.6f * K;
        Transform Skrzydlo(string nazwa, float x, bool prawe)
        {
            var t = new GameObject("skrzydło " + nazwa).transform; t.SetParent(d, false); t.localPosition = new Vector3(x, 0f, 0f) * K;
            var s = new BraxChampionsMeshBatch(); float h = Drzwi * .25f - .01f, H = DrzwiH - .02f;
            s.BoxMinMax(szyba, -h + .06f, h - .06f, .1f, H - .06f, -.012f, .012f);
            s.BoxMinMax(rama, -h, h, 0f, .1f, -.03f, .03f); s.BoxMinMax(rama, -h, h, H - .06f, H, -.03f, .03f);
            s.BoxMinMax(rama, -h, -h + .06f, 0f, H, -.03f, .03f); s.BoxMinMax(rama, h - .06f, h, 0f, H, -.03f, .03f);
            float hx = prawe ? -h + .14f : h - .14f;
            foreach (float zf in new[] { -1f, 1f })
            {
                s.Cylinder(inox, new Vector3(hx, .82f, zf * .075f), .016f, 1.15f, 10, Quaternion.identity, true, true);
                foreach (float y in new[] { .9f, 1.89f }) s.BoxMinMax(inox, hx - .01f, hx + .01f, y - .01f, y + .01f, Mathf.Min(0f, zf * .075f), Mathf.Max(0f, zf * .075f));
            }
            var built = s.Build(t, "skrzydło drzwi wypożyczalni " + nazwa, Folder, false, K);
            foreach (var r in built.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            BraxChampionsMeshBatch.Collider(t, "skrzydło drzwi", new Vector3(0f, H * .5f, 0f), new Vector3(Drzwi * .5f, H, .08f));
            return t;
        }
        auto.skrzydloL = Skrzydlo("lewe", -Drzwi * .25f, false); auto.skrzydloP = Skrzydlo("prawe", Drzwi * .25f, true);
    }

    static void Siedzisko(Vector3 p, Vector3 f, string label)
    {
        var s = new GameObject("Siedzisko: " + label); s.transform.SetParent(kol, false);
        s.transform.localPosition = p * K; s.transform.localRotation = Quaternion.LookRotation(f);
        var bs = s.AddComponent<BraxSeat>(); bs.label = label; bs.surfaceY = p.y * K; bs.lie = false;
        Siedzisk++;
    }

    static void Akcja(Transform root, string id, string etykieta, string odpowiedz, Vector3 p, Transform mowca)
    {
        var g = new GameObject("AKCJA " + id + " (" + etykieta + ")"); g.transform.SetParent(root, false); g.transform.localPosition = p * K;
        var a = g.AddComponent<BraxPunktAkcji>(); a.id = id; a.etykieta = etykieta; a.odpowiedz = odpowiedz; a.mowca = mowca; a.promien = 1f * K;
    }

    /// <summary>A Poly Haven model at its real size (BraxChampionsRealSize), turned by yaw: its bounds' middle over p, its foot
    /// on p.y (podSufit: its top under p.y - a pendant lamp); kolizja: a box collider round it.</summary>
    static void Model(Transform g, string rel, string nazwa, Vector3 p, float yaw, bool kolizja = false, bool podSufit = false)
    {
        string path = "Assets/Source/Mistrzowie/" + rel;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA: brak modelu " + path + " (prepare_*_models.py) - bez: " + nazwa); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "WYPOŻYCZALNIA | " + nazwa + " | Poly Haven CC0, real size"; go.transform.SetParent(g, false);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
        go.transform.localScale = Vector3.one * K * BraxChampionsRealSize.Scale(rel);
        go.transform.localPosition = p * K;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            go.transform.position += new Vector3(p.x * K - bb.center.x, podSufit ? p.y * K - bb.max.y : p.y * K - bb.min.y, p.z * K - bb.center.z);
            if (kolizja)
            {
                bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                BraxChampionsMeshBatch.Collider(kol, nazwa, bb.center / K, bb.size / K);
            }
        }
        Modeli++;
    }

    static void Kamizelka(Transform g, Vector3 p, float yaw, int k)
    {
        const string path = "Assets/Source/Mistrzowie/ArenaLobby/life_jacket/life_jacket_1k.gltf";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI MARINA_WYPOZYCZALNIA: brak modelu " + path + " (prepare_arena_lobby_models.py) - bez kamizelek"); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "WYPOŻYCZALNIA | kamizelka ratunkowa " + (k + 1) + " | Poly Haven life_jacket CC0, real size"; go.transform.SetParent(g, false);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
        go.transform.localScale = Vector3.one * K;
        go.transform.localPosition = p * K;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            go.transform.position += new Vector3(p.x * K - bb.center.x, p.y * K - bb.min.y, p.z * K - bb.center.z);
        }
        Kamizelek++;
    }
}
