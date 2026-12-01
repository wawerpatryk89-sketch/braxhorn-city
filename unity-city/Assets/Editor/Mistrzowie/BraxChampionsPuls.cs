using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using R = BraxChampionsRekwizyt;
using W = BraxWnetrzaKit;

/// <summary>
/// PULS - the city's discotheque (owner 1.12.2026 03:36 "plan budowy dyskoteki masz. Jak puścisz build, to dyskotekę rób";
/// 03:56 his plan PULS_plan_budowy_Unity.pdf, 4 pages, and his board of nine pictures - both in the encrypted pack
/// braxhorn-mistrzowie-puls-plan-20261201, their numbers written out in docs/zlecenia/MISTRZOWIE_PULS_PLAN_20261201.md).
///
/// THE PLAN, as it is (X across 0..40, Z deep 0..32, the front / entrance at Z = 0, 1 unit = 1 m):
///   - the box 40 x 32 plan units, outer walls 0.40, a flat roof, masonry, no glass front (his plan: 1 unit = 1 m, 13.50 m
///     high; since his word of 1.12 04:51 "za mały ten budynek" 1 unit = 1.5 m and 16 m high - see Skala);
///   - ground (0.00): the front row S1 | SZATNIA | HOL / KASA | OCHRONA | S2 (Z 0..7), the entrance X 17..23; the dance
///     floor 24 x 17 m (X 8..32, Z 8..25); the DJ stage 16 x 4 m (X 12..28, Z 25..29) raised 0.60 m, the backstage behind
///     it; either side of the floor a bar (Z 8..13), six booths (Z 13..21), toilets (Z 21..23), a side exit (Z 23..25);
///     the store / plant room and the bar's back room behind (Z 25..31.6);
///   - +1 (4.50) and +2 VIP (8.80): two side galleries 7.60 m wide (a 2.40 m walk along the balustrade, three boxes
///     4.80 x 4.80 m each side, a bar at the left gallery's back, toilets at the right one's), the link over the front
///     row (Z 0.4..8), the void over the floor and the stage (X 8..32, Z 8..31.6) - no slab there; balustrades 1.20 m,
///     solid below, metal above; gallery slabs 0.30 m;
///   - S1 / S2: two flights with a landing per storey, 26 / 24 risers (17-18 cm).
/// THE BOARD: dark stone and brick, light stone piers with up / down wall lights, recesses of violet faceted panels, violet
/// LED lines on the cornices and the canopy, the white sign PULS with a violet pulse line, a red carpet; inside black and
/// graphite, violet and magenta LED, plum velvet, warm wall lights on the piers.
///
/// THE SITE (the executor's choice - his city plan put a club in a tower's podium, this plan is a building of its own): the
/// free land east of the aquapark at the corner of roads Z70 and X800, x 683..783, z 87..165 (layout.PULS_SITE - the
/// foundation lays nothing there). The building x 690..750, z 105..153, its front south to road Z70 (across it: E1); a
/// forecourt 18 m deep before it, the guests' car park east of it entered from road Z70 by a street mouth
/// (layout.PULS_DRIVE_MOUTHS), deliveries behind.
///
/// Made here: the site, the shell, the slabs, the stairs, the elevations and the sign, the rooms' walls, the stage, the
/// bars, the booths' fixed seating, the balustrades (in bays, a post at every division - the owner's rule of 30.11), the LED
/// lines. NOT made (no real models yet, and nothing is faked from blocks): moving heads and spots on the trusses,
/// loudspeakers, the DJ's players, rope posts, basins and toilets, the cloakroom's hangers.
/// </summary>
public static class BraxChampionsPuls
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Puls";
    public const string Nazwa = "PULS";
    /// <summary>In the city only once it is finished (step 1 is a shell: the owner's rule "od razu na gotowo"). Goes with
    /// layout.PULS_W_SWIECIE (the site's reservation) - test_puls_20261201.py keeps the two together.</summary>
    public const bool WSwiecie = false;

    // ---- the site (nominal metres, world); the ground at the city's sidewalk level
    /// <summary>OWNER 1.12.2026 04:51, of step 1 / 2: "Za mały ten budynek, to nie jest premium" - his plan's unit (it said
    /// "wymiary proponowane, do zatwierdzenia") is 1.5 m, not 1 m: the building 60 x 48 m, the dance floor 36 x 25.5 m, and
    /// the storeys higher (5.40 / 5.00 / 5.00 m: 16 m to the roof's top). The plan's numbers below stay in PLAN units;
    /// what must keep its real size (treads, balustrade bays, seats, lamps, letters) is divided or multiplied by Skala.</summary>
    public const float Skala = 1.5f;
    /// <summary>OWNER 1.12 17:10: "weź te światła powyłączaj, bo nie mogę ocenić lokalu" - the static cones of light are not
    /// built (they hid the room in every picture); the hall's light show comes back as R1's moving lights (BraxNovaEfekty),
    /// which run only with the player near.</summary>
    public const bool SnopyWlaczone = false;
    public const float X0 = 683f, X1 = 783f, Z0 = 87f, Z1 = 165f, Y = .16f;
    public const float RoadZEdge = 80f;                                               // road Z70's north kerb (the sidewalk z 80..87)
    public const float AisleX0 = 764f, AisleX1 = 770f;                                // the car park's 6 m aisle = the street mouth
    public const float BayW = 2.5f, BayL = 5f;
    // ---- the building: the plan's origin (its X 0, Z 0) in the world, its size, its levels
    public const float BX0 = 690f, BZ0 = 105f, PW = 40f, PD = 32f;                       // (x Skala: 60 x 48 m, world x 690..750, z 105..153)
    public const float Wall = .4f, FFL0 = Y + .02f, F1 = FFL0 + 5.4f, F2 = FFL0 + 10.4f, RoofB = FFL0 + 15.4f, RoofT = FFL0 + 16f, Slab = .3f, H1 = 5.4f;
    public const float VoidX0 = 8f, VoidX1 = 32f, VoidZ0 = 8f, VoidZ1 = 31.6f;       // no slab here (plan 02 / 03)
    public const float StageX0 = 12f, StageX1 = 28f, StageZ0 = 25f, StageZ1 = 29f, StageH = .6f;
    public const float DoorX0 = 17f, DoorX1 = 23f, DoorH = 3.6f;
    public const float BalH = 1.2f, BalBay = 1.5f / Skala;                                    // the balustrade: its height, a bay at most this long
    public static readonly float[] Levels = { FFL0, F1, F2 };
    public static readonly int[] Risers = { 30, 28 };                                 // S1 / S2, per storey (plan 04)
    public const float Tread = .30f / Skala, FlightW = 1.5f, StairZ = 1.9f, WellX0 = 2.2f, WellX1 = 5.3f, WellZ1 = 6.9f;

    public static int Trojkaty, Kolizje, Lampy, Miejsc, Loz, Przesel, Lamel, Hokerow, RegalyWlasciciela, Butelek, Roslin, Palm, Flag, Snopow, Sof, Nowa;
    static Material kamien, cegla, pilaster, beton, czern, stal, zloto, posadzka, parkiet, sciana, sufit, welur, dywan, blat, ledFiolet, ledMagenta,
                    ledBialy, ledCieply, panelFiolet, ekran, asfalt, chodnik, kraweznik, trawa, granit, farba, dach, czolo, lamelaTlo, dywanW, roleta, plac;
    static Material[] snop, plama, poswiata;
    static Material czoloK, marmurBar, plamaCiepla, plamaFiolet, drewno, siatka, membrana, polkaTlo;
    static Material[] szklo;
    static Material ledZloty;
    public static int Latarni, Glosnikow, Slupkow, Flaszek, Drzwi_, Kinkietow;
    static readonly Vector3 MeanCartago03 = new Vector3(95, 91, 83);
    // the mean colours of the two woods of the owner's list (their 1K colour maps, sRGB)
    static readonly Vector3 MeanPanele = new Vector3(42, 21, 17), MeanWisnia = new Vector3(47, 28, 15);
    static Transform korzen;

    static void Materialy()
    {
        // outside (plan 04 "grafitowy kamień / cegła klinkierowa", "pionowe panele z betonu architektonicznego"; the board:
        // light stone piers) - every surface a scan
        // (owner 1.12 16:48, of the six pictures: "stanowczo nie. Z zewnątrz ... nie ma tam wykończenia, jakieś szare
        // słupy") THE STONE OF HIS BOARD: the body in dark coursed stone blocks, the piers in cream ashlar - real masonry
        // scans the region already has, instead of near-black tiles and grey tile strips
        kamien = BraxChampionsFoundation.SourceMaterial("puls_kamien", "rustic_stone_wall", 3.4f, new Color(.31f, .34f, .43f));
        cegla = BraxChampionsFoundation.SourceMaterial("puls_cegla", "rustic_stone_wall", 3.0f, new Color(.25f, .28f, .37f));          // the wings and sides: the same stone, a shade darker
        // (owner 1.12 17:12: "na zewnątrz te słupy szare, co to jest - żadnego szarego wykończenia, zajebista cegła ... te
        // listwy białe złote mogą być") the piers, their heads and the string courses are deep red-brown brick (the region's
        // brick cladding scan, its own colour); every line of light on the outside is gold, none white
        pilaster = BraxChampionsFoundation.SourceMaterial("puls_pilaster", "exterior_wall_cladding_02", 2.2f, new Color(.98f, .95f, .92f));
        ledZloty = BraxChampionsHarbour.Surface("puls_led_zloty", new Color(1f, .72f, .22f), .3f, 0f, new Color(1.9f, 1.25f, .38f));
        beton = BraxChampionsFoundation.SourceMaterial("puls_beton", "concrete_wall_008", 2.4f, new Color(.17f, .17f, .19f));        // dark panels (the board; the light tint read grey-brown)
        dach = BraxChampionsFoundation.SourceMaterial("puls_dach", "concrete_floor_02", 2f, new Color(.5f, .5f, .52f));
        czern = BraxChampionsFoundation.LibraryMetal("puls_czern", new Color(.05f, .05f, .055f));                                     // black metal (doors, frames, trusses)
        stal = BraxChampionsFoundation.LibraryMetal("puls_stal", new Color(.70f, .72f, .75f));
        zloto = BraxChampionsFoundation.LibraryMetal("puls_zloto", new Color(.83f, .66f, .28f));                                      // the board's gold accents (VIP)
        // inside (plan 01 "ciemny gres / beton", "czarne panele", "okładzina akustyczna", "śliwkowy welur")
        // (owner 1.12 16:19, of the hall's picture: "patrz jak to wygląda, tam są tekstury? Marmury itd." - the scans were
        // there but tinted so dark, and the walls so smooth, that every face read as flat colour) THE STONE MUST SHOW: the
        // hall's floors, walls, gallery fronts, bar fronts and tops are Poly Haven's dark veined marble in large slabs
        // (grey_cartago_03: white veins that hold under a dark tint - marble_01 is almost plain; his rule of 16.11 "tylko
        // Poly Haven" rules out the black Marble016 of ambientCG)
        posadzka = BraxChampionsFoundation.Fotoskan("puls_posadzka", "grey_cartago_03", 5.4f, new Color(.17f, .16f, .20f), MeanCartago03);
        czoloK = BraxChampionsFoundation.Fotoskan("puls_czolo_kamien", "grey_cartago_03", 4.2f, new Color(.16f, .14f, .21f), MeanCartago03);   // the galleries' fronts: dark stone between two violet lines (17:31: bright violet, it read as patchwork)
        marmurBar = BraxChampionsFoundation.Fotoskan("puls_marmur_bar", "grey_cartago_03", 3.6f, new Color(.26f, .25f, .30f), MeanCartago03);
        parkiet = BraxChampionsFoundation.Fotoskan("puls_parkiet", "grey_cartago_03", 6.0f, new Color(.20f, .19f, .24f), MeanCartago03);   // polished black stone (it carries the hall's violet light)
        // (owner 1.12 17:31, of the hall's pictures: "podłoga mogła być chyba w innym kolorze niż ściany ... nie masz planu,
        // nie badasz tekstur, które by pasowały") THE PLAN OF THE HALL'S MATERIALS, from HIS list first
        // (MATERIALY-WLASCICIELA, ZASADY 5.8), three families that do not repeat one another:
        //   STONE  - the floors, the bars, the tops, the galleries' fronts: dark veined marble (grey_cartago_03; his list
        //            has no marble, so this one is from outside it) in the hall's violet light;
        //   WOOD   - the walls, the piers, the stage's body: his "Dark Paneled Wood" (panele ścienne) - deep mahogany
        //            coffers, 60 cm each at this hall's size - in WARM light, so the walls are red-brown where the floor is
        //            violet; the console, the doors and the DJ's floor: his "Lacquered Cherry Wood" (meble, lady, drzwi);
        //   GOLD   - frames, wall lights, rails, door furniture; plum velvet and leather on the seats.
        sciana = BraxChampionsFoundation.Fotoskan("puls_sciana", "dark_paneled_wood", 4.2f, new Color(.17f, .088f, .07f), MeanPanele);   // its own colour, not lightened: lighter and smaller it read as brick
        sufit = BraxChampionsFoundation.SourceMaterial("puls_sufit", "concrete_wall_008", 2.4f, new Color(.09f, .085f, .10f));
        welur = BraxChampionsFoundation.Fotoskan("puls_welur", "velour_velvet", .5f, new Color(.26f, .05f, .19f), BraxChampionsFoundation.MeanVelvet);    // plum velvet, deep (04:26: it read pink)
        dywan = BraxChampionsFoundation.Fotoskan("puls_dywan", "velour_velvet", .6f, new Color(.50f, .03f, .06f), BraxChampionsFoundation.MeanVelvet);     // the red carpet
        dywanW = BraxChampionsFoundation.Fotoskan("puls_dywan_w", "velour_velvet", .6f, new Color(.50f, .03f, .06f), BraxChampionsFoundation.MeanVelvet);  // the carpet inside
        blat = BraxChampionsFoundation.Fotoskan("puls_blat", "grey_cartago_03", 3.6f, new Color(.16f, .16f, .18f), MeanCartago03);               // black marble tops
        // the light of his board (owner's rule 10.11: the lines on his boards are LED light and may glow)
        ledFiolet = BraxChampionsHarbour.Surface("puls_led_fiolet", new Color(.62f, .16f, .95f), .3f, 0f, new Color(1.25f, .30f, 1.9f));
        ledMagenta = BraxChampionsHarbour.Surface("puls_led_magenta", new Color(.95f, .12f, .78f), .3f, 0f, new Color(1.8f, .22f, 1.4f));
        ledBialy = BraxChampionsHarbour.Surface("puls_led_bialy", new Color(1f, .98f, .96f), .3f, 0f, new Color(1.7f, 1.65f, 1.6f));
        // (17:31, of the hall's picture: the warm lines and wall lights read as white paper) warm light is amber-gold, as on his board
        ledCieply = BraxChampionsHarbour.Surface("puls_led_cieply", new Color(1f, .78f, .46f), .3f, 0f, new Color(1.55f, 1.0f, .42f));
        panelFiolet = BraxChampionsHarbour.Surface("puls_panel_fiolet", new Color(.26f, .07f, .42f), .42f, .15f, new Color(.17f, .035f, .30f));   // the recesses' faceted panels, lit violet (16:48: deeper, they glared)
        // step 2 (the board's hall): the galleries' fronts are stone washed violet by the LED lines over and under them; the
        // slatted walls behind the booths glow warm between black slats
        czolo = BraxChampionsHarbour.Surface("puls_czolo", new Color(.20f, .11f, .30f), .5f, 0f, new Color(.13f, .04f, .22f));
        lamelaTlo = BraxChampionsHarbour.Surface("puls_lamela_tlo", new Color(.30f, .17f, .08f), .6f, 0f, new Color(.70f, .38f, .15f));
        // (owner 1.12 16:06, his board again: "tak, żeby wyglądała jak na tym obrazku") THE BEAMS that make its hall: light
        // itself, drawn as see-through cones of its colour (violet, magenta, blue - the board's three) and the pool each
        // throws on the floor; they take neither the sun nor the room's light, only their own
        var barwy = new[] { new Color(.62f, .20f, 1f), new Color(1f, .16f, .80f), new Color(.20f, .45f, 1f) };
        snop = new Material[3]; plama = new Material[3]; poswiata = new Material[3];
        for (int i = 0; i < 3; i++)
        {
            var k = barwy[i];
            snop[i] = BraxChampionsHarbour.Surface("puls_snop_" + i, new Color(k.r, k.g, k.b, .10f), .9f, 0f, k * .85f, true);
            plama[i] = BraxChampionsHarbour.Surface("puls_plama_" + i, new Color(k.r, k.g, k.b, .24f), .2f, 0f, k * 1.1f, true);
            poswiata[i] = BraxChampionsHarbour.Surface("puls_poswiata_" + i, new Color(k.r, k.g, k.b, .09f), .2f, 0f, k * .9f, true);
            foreach (var m in new[] { snop[i], plama[i], poswiata[i] }) { m.SetFloat("_SunIntensity", 0f); m.SetFloat("_AmbientIntensity", 0f); EditorUtility.SetDirty(m); }
        }
        // light lying on the paving outside (16:54 "nadal nic nie ma"): warm under the canopy and at the piers' feet, violet
        // before the lit recesses - see-through, lit by themselves
        plamaCiepla = BraxChampionsHarbour.Surface("puls_plama_ciepla", new Color(1f, .78f, .48f, .12f), .3f, 0f, new Color(.62f, .45f, .25f), true);   // fainter on the black marble (it lay there as a sand disc)
        plamaFiolet = BraxChampionsHarbour.Surface("puls_plama_fiolet", new Color(.62f, .20f, 1f, .20f), .3f, 0f, new Color(.55f, .17f, .9f), true);
        foreach (var m in new[] { plamaCiepla, plamaFiolet }) { m.SetFloat("_SunIntensity", 0f); m.SetFloat("_AmbientIntensity", 0f); EditorUtility.SetDirty(m); }
        // the DJ console's wood (owner 16:57 "zajebistego drewna") in the hall's warm light, without the sun; the speakers'
        // grille and cones (the game's speaker design)
        drewno = BraxChampionsFoundation.Fotoskan("puls_drewno", "lacquered_cherry_wood", 1.0f, new Color(.23f, .12f, .07f), MeanWisnia);   // his "Lacquered Cherry Wood": the console, the doors
        BraxChampionsInteriorLight.Apply(drewno, 1.0f); drewno.SetFloat("_SunIntensity", 0f);
        siatka = BraxChampionsHarbour.Surface("puls_glosnik_siatka", new Color(.10f, .105f, .11f), .7f, .3f);
        membrana = BraxChampionsHarbour.Surface("puls_glosnik_membrana", new Color(.02f, .02f, .022f), .45f, 0f);
        foreach (var m in new[] { siatka, membrana }) { BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls); m.SetFloat("_SunIntensity", 0f); }
        // the long bar's walls of bottles: a warm backlit panel, five glasses lit through from behind
        polkaTlo = BraxChampionsHarbour.Surface("puls_polka_tlo", new Color(.30f, .17f, .07f), .5f, 0f, new Color(.56f, .30f, .10f));   // deep amber, not orange
        var barwySzkla = new[] { new Color(.62f, .30f, .05f), new Color(.10f, .36f, .14f), new Color(.80f, .84f, .88f), new Color(.12f, .22f, .62f), new Color(.45f, .06f, .10f) };
        szklo = new Material[barwySzkla.Length];
        for (int i = 0; i < szklo.Length; i++)
        {
            szklo[i] = BraxChampionsHarbour.Surface("puls_szklo_" + i, barwySzkla[i], .08f, 0f, barwySzkla[i] * .45f);
            BraxChampionsInteriorLight.Apply(szklo[i], 1.0f); szklo[i].SetFloat("_SunIntensity", 0f);
        }
        polkaTlo.SetFloat("_SunIntensity", 0f);
        ekran = BraxChampionsHarbour.Surface("puls_ekran", new Color(.06f, .02f, .10f), .25f, 0f, new Color(.10f, .03f, .18f));        // the stage's LED wall, dark violet
        asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("puls_asfalt", "clean_asphalt", 3f, Color.white);
        chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("puls_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("puls_trawa", "sparse_grass", 2f, Color.white);
        kraweznik = BraxChampionsFoundation.SourceMaterial("puls_kraweznik", "granite_tile_03", 1f, Color.white);
        roleta = BraxChampionsFoundation.SourceMaterial("puls_roleta", "painted_metal_shutter", 2.4f, new Color(.24f, .24f, .26f));   // the deliveries' roller shutters (the board's rear)
        granit = BraxChampionsFoundation.Fotoskan("puls_granit", "granite_tile_04", 2f, new Color(.40f, .40f, .41f), BraxChampionsFoundation.MeanGraniteTile04);
        // (owner 1.12 17:30, of the entrance's picture: "akurat ta kostka tu nie pasuje, może czarny marmur?") THE FORECOURT
        // AND THE WALKS ARE BLACK MARBLE: the hall's veined marble in large slabs, tinted near black, in daylight
        plac = BraxChampionsFoundation.Fotoskan("puls_plac", "grey_cartago_03", 4.8f, new Color(.105f, .10f, .115f), MeanCartago03);
        farba = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("puls_farba", new Color(.95f, .95f, .93f), .6f, 0f));
        // a club is dim, but nothing in it is black for want of light: the interior light on everything inside
        foreach (var m in new[] { dywan, czern, stal, zloto })
            BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
        // (owner 1.12 04:26 "to na pewno nie wygląda tak, jak ma wyglądać": the hall read grey) THE CLUB'S OWN LIGHT: his
        // board's hall is lit by violet LED from above and its magenta bounce off the floor, not by a white room's light -
        // the surfaces of the hall take that as their irradiance (the shader has no GI: per material, as InteriorLight)
        Klub(parkiet, 1.7f); Klub(posadzka, 1.5f); Klub(sufit, 1.1f); Klub(blat, 1.3f); Klub(czoloK, 1.4f); Klub(marmurBar, 1.8f);
        // the wood of the walls stands in warm light (the board: gold wall lights on black-brown walls), not in the violet
        BraxChampionsInteriorLight.Apply(sciana, 1.0f); sciana.SetFloat("_SunIntensity", 0f);
        // the hall's carpet: its own warm light, without the sun as well
        BraxChampionsInteriorLight.Apply(dywanW, 1.0f); dywanW.SetFloat("_SunIntensity", 0f);
        Klub(welur, .85f);                                                              // plum stays plum in violet light (warm light browned it)
        foreach (var m in new[] { kamien, cegla, pilaster, beton, dach, plac }) BraxChampionsInteriorLight.Facade(m);
    }

    public static readonly Color KlubNiebo = new Color(.56f, .26f, 1f), KlubZiemia = new Color(.86f, .24f, .78f);
    static void Klub(Material m, float moc)
    {
        if (!m) return;
        m.SetColor("_SkyColor", KlubNiebo); m.SetColor("_GroundColor", KlubZiemia); m.SetFloat("_AmbientIntensity", moc);
        // the city's sun has no shadows: indoors it lit the floors grey through the roof (as the osiedle's interiors and the
        // nutrition shop: no sun inside)
        m.SetFloat("_SunIntensity", 0f);
        EditorUtility.SetDirty(m);
    }

    // ---- plan coordinates -> the world (X across, Z deep, y over the ground floor's level)
    static float PX(float x) => BX0 + x * Skala;
    static float PZ(float z) => BZ0 + z * Skala;
    /// <summary>A box in PLAN metres (y over the ground floor), with its collider.</summary>
    static void KB(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        B(b, m, x0, x1, y0, y1, z0, z1);
        W.KolizjaMM(PX(x0) * K, PX(x1) * K, (FFL0 + y0) * K, (FFL0 + y1) * K, PZ(z0) * K, PZ(z1) * K);
    }
    /// <summary>A box in PLAN metres, no collider.</summary>
    static void B(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
        => b.BoxMinMax(m, PX(x0), PX(x1), FFL0 + y0, FFL0 + y1, PZ(z0), PZ(z1));
    static Vector3 P(float x, float y, float z) => new Vector3(PX(x), FFL0 + y, PZ(z));
    // a box in WORLD metres with its collider (the site)
    static void KW(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, z0 * K, z1 * K);
    }

    /// <summary>The whole discotheque with its site, under parent (or the scene's root).</summary>
    public static Transform Zbuduj(Transform parent)
    {
        Materialy();
        Directory.CreateDirectory(Folder);
        obrazy.Clear();
        Lampy = Miejsc = Loz = Przesel = Lamel = Hokerow = RegalyWlasciciela = Butelek = Roslin = Palm = Flag = Snopow = Sof = Nowa = Latarni = Glosnikow = Slupkow = Flaszek = Drzwi_ = Kinkietow = 0;
        var g = new GameObject("MIASTO MISTRZÓW | DYSKOTEKA " + Nazwa + " | Z70 / X800 (owner 1.12)").transform;
        g.SetParent(parent, false); g.position = Vector3.zero;
        int k0 = W.Kolizje; W.Start(g); W.Grupa = g; W.Wnetrze = false;
        var b = new BraxChampionsMeshBatch();
        korzen = g; R.Zeruj();
        Teren(g, b);
        Bryla(b);
        Schody(b, false); Schody(b, true);
        Elewacje(b);
        Parter(b);
        for (int p = 1; p <= 2; p++) Galeria(b, p);
        Scena(b);
        Wykonczenie(b);
        if (SnopyWlaczone) Snopy(b);
        Zewnatrz2(b);
        Zielen(g, b);
        Swiatla();
        b.Build(g, "PULS | bryła i wnętrze", Folder, true, K);
        Trojkaty = b.Triangles;
        W.Zapisz("mistrzowie_puls");
        Kolizje = W.Kolizje - k0;
        Debug.Log("MISTRZOWIE_PULS site=" + X0 + ".." + X1 + "x" + Z0 + ".." + Z1 + " building=" + PW * Skala + "x" + PD * Skala + " m (plan " + PW + "x" + PD + " x " + Skala + ") levels=3 boxes=" + Loz + " bays=" + Miejsc +
                  " balustradeBays=" + Przesel + " slats=" + Lamel + " stools=" + Hokerow + " ownerBackBars=" + RegalyWlasciciela + " bottles=" + Butelek +
                  " plants=" + Roslin + " palms=" + Palm + " beams=" + Snopow + " sofas=" + Sof + " novaModels=" + Nowa + " carParkLamps=" + Latarni + " speakers=" + Glosnikow + " ropePosts=" + Slupkow + " barBottles=" + Flaszek + " doors=" + Drzwi_ + " hallWallLights=" + Kinkietow + " flags=" + Flag + " lights=" + Lampy + " triangles=" + Trojkaty + " colliders=" + Kolizje + " (owner 1.12 03:56, his plan)");
        return g;
    }

    // ================================================================ the site: forecourt, car park, deliveries, mouth
    static void Teren(Transform g, BraxChampionsMeshBatch b)
    {
        float wx0 = BX0, wx1 = BX0 + PW * Skala, wz0 = BZ0, wz1 = BZ0 + PD * Skala, ParkX0 = wx1 + 6f;
        // the forecourt (to the sidewalk) and the walks round the building: black marble slabs flush with the floor
        KW(b, plac, X0, ParkX0, Y - .3f, FFL0, Z0, wz0);
        KW(b, plac, X0, wx0, Y - .3f, FFL0, wz0, wz1);                                // the west walk (the side exit)
        KW(b, plac, wx1, ParkX0, Y - .3f, FFL0, wz0, wz1);                            // the east walk (the side exit, to the car park)
        // under the building: 20 mm under the floor's finish (1.12 04:40: its top lay IN the floor's top and showed through
        // it as grey paving - two faces in one plane; the finish now covers the whole footprint, the doorways too)
        KW(b, granit, wx0, wx1, Y - .3f, FFL0 - .02f, wz0, wz1);
        // the red carpet from the sidewalk to the doors (the board), 3 m wide
        float cx = PX((DoorX0 + DoorX1) * .5f);
        b.BoxMinMax(dywan, cx - 1.5f, cx + 1.5f, FFL0, FFL0 + .012f, Z0 + .5f, wz0);
        // planted beds either side of the carpet's far end and along the west edge (granite kerbs 30 cm, lawn)
        foreach (var (x0, x1, z0, z1) in new[] { (X0 + .5f, wx0 - 3f, wz0 + 2f, wz1 - 2f), (X0 + 2f, cx - 9f, Z0 + 1.5f, Z0 + 5.5f), (cx + 9f, ParkX0 - 2f, Z0 + 1.5f, Z0 + 5.5f) })
        {
            KW(b, kraweznik, x0, x1, FFL0, FFL0 + .3f, z0, z1);
            b.BoxMinMax(trawa, x0 + .12f, x1 - .12f, FFL0 + .3f, FFL0 + .31f, z0 + .12f, z1 - .12f);
        }
        // the guests' car park (east) and the delivery yard (behind): asphalt 2 cm under the walks
        KW(b, asfalt, ParkX0, X1, Y - .3f, Y, Z0, Z1);
        KW(b, asfalt, X0, ParkX0, Y - .3f, Y, wz1, Z1);
        // bays 2.5 x 5 m either side of the aisle, white lines 12 cm; the first 7 m behind the mouth stay clear
        const float linia = .12f;
        foreach (var (bx0, bx1) in new[] { (AisleX0 - BayL, AisleX0), (AisleX1, AisleX1 + BayL) })
            for (float z = Z0 + 7f; z + BayW <= Z1 - 1f + .01f; z += BayW)
            {
                b.BoxMinMax(farba, bx0, bx1, Y - .005f, Y + .005f, z - linia * .5f, z + linia * .5f);
                Miejsc++;
            }
        // the street mouth across Z70's north sidewalk into the aisle (the city kerb open, R 3 m arcs)
        BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec
        {
            id = "PULS street mouth", alongX = true, edge = RoadZEdge, dir = 1f,
            u0 = AisleX0, u1 = AisleX1, R = 3f, depth = 7f, topEnd = Y, unit = K, assetDir = Folder
        }, asfalt, chodnik, kraweznik);
        // low light posts along the forecourt and the car park (the board's bollard lights): a black post, a lit head
        var slupki = new List<(float, float)>();
        for (float x = X0 + 4f; x < ParkX0 - 1f; x += 8f) if (Mathf.Abs(x - cx) > 4f) slupki.Add((x, Z0 + .8f));
        for (float z = Z0 + 10f; z < Z1 - 2f; z += 12f) { slupki.Add((ParkX0 + .4f, z)); slupki.Add((X1 - .5f, z)); }
        foreach (var (x, z) in slupki)
        {
            float y0 = x > ParkX0 ? Y : FFL0;
            b.Cylinder(czern, new Vector3(x, y0, z), .06f, .8f, 10);
            b.Cylinder(ledCieply, new Vector3(x, y0 + .8f, z), .065f, .14f, 10);
            b.Cylinder(czern, new Vector3(x, y0 + .94f, z), .08f, .03f, 10);
            W.KolizjaMM((x - .08f) * K, (x + .08f) * K, y0 * K, (y0 + 1f) * K, (z - .08f) * K, (z + .08f) * K);
        }
    }

    // ================================================================ the shell: walls, slabs, roof
    // a wall along X (plane z = c .. c + t) or along Z (plane x = c .. c + t) from a to e, y0..y1, with openings (u0, u1, head)
    static void Mur(BraxChampionsMeshBatch b, Material m, bool wzdluzX, float c, float t, float a, float e, float y0, float y1, params (float u0, float u1, float h)[] otwory)
    {
        void Kawalek(float u0, float u1, float v0, float v1)
        {
            if (u1 - u0 < .01f || v1 - v0 < .01f) return;
            if (wzdluzX) KB(b, m, u0, u1, v0, v1, c, c + t); else KB(b, m, c, c + t, v0, v1, u0, u1);
        }
        float u = a;
        foreach (var (o0, o1, h) in otwory.OrderBy(o => o.u0))
        {
            Kawalek(u, o0, y0, y1); Kawalek(o0, o1, y0 + h, y1);
            // the reveal: black steel round the opening's sides and head
            if (wzdluzX) { B(b, czern, o0, o1, y0 + h - .05f, y0 + h, c - .02f, c + t + .02f); foreach (float s in new[] { o0, o1 - .05f }) B(b, czern, s, s + .05f, y0, y0 + h, c - .02f, c + t + .02f); }
            else { B(b, czern, c - .02f, c + t + .02f, y0 + h - .05f, y0 + h, o0, o1); foreach (float s in new[] { o0, o1 - .05f }) B(b, czern, c - .02f, c + t + .02f, y0, y0 + h, s, s + .05f); }
            u = o1;
        }
        Kawalek(u, e, y0, y1);
    }

    static void Bryla(BraxChampionsMeshBatch b)
    {
        float H = RoofB - FFL0;
        // the outer walls (inside face: black acoustic panels; the outside is clad in Elewacje): front with the entrance,
        // the sides with the exits (Z 23..25, 2.4 m), the back with the delivery door of the store (X 3..5.4)
        Mur(b, sciana, true, 0f, Wall, 0f, PW, 0f, H, (DoorX0, DoorX1, DoorH));
        Mur(b, sciana, true, PD - Wall, Wall, 0f, PW, 0f, H, (3f, 5.4f, 2.6f));
        Mur(b, sciana, false, 0f, Wall, Wall, PD - Wall, 0f, H, (23.2f, 24.8f, 2.4f));
        Mur(b, sciana, false, PW - Wall, Wall, Wall, PD - Wall, 0f, H, (23.2f, 24.8f, 2.4f));
        // the floors: the ground (dark stone; the dance floor polished black), the two galleries' slabs with the void
        B(b, posadzka, 0f, PW, -.02f, 0f, 0f, PD);
        B(b, parkiet, VoidX0, VoidX1, 0f, .006f, VoidZ0, StageZ0);
        W.KolizjaMM(PX(0) * K, PX(PW) * K, (FFL0 - .3f) * K, FFL0 * K, PZ(0) * K, PZ(PD) * K);
        for (int p = 1; p <= 2; p++)
        {
            float y = Levels[p] - FFL0;
            // the link over the front row (but the two stairwells), the two side galleries
            Strop(b, y, 7f, 33f, Wall, VoidZ0);
            Strop(b, y, Wall, VoidX0, 7f, PD - Wall); Strop(b, y, VoidX1, PW - Wall, 7f, PD - Wall);
            foreach (bool prawa in new[] { false, true })
            {
                float M(float x) => prawa ? PW - x : x;
                void S(float x0, float x1, float z0, float z1) => Strop(b, y, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), z0, z1);
                S(Wall, WellX0, Wall, 7f); S(WellX1, 7f, Wall, 7f); S(WellX0, WellX1, Wall, StairZ); S(WellX0, WellX1, WellZ1, 7f);
            }
        }
        // the ground floor's back rooms keep their own ceiling under the void (X 8..12 and 28..32 are open above them)
        Strop(b, H1, VoidX0, StageX0, StageZ0, PD - Wall); Strop(b, H1, StageX1, VoidX1, StageZ0, PD - Wall);
        // the roof: its slab, a parapet outside (Elewacje); the ceiling black
        B(b, sufit, Wall, PW - Wall, H, H + .02f, Wall, PD - Wall);
        KB(b, dach, 0f, PW, H + .02f, RoofT - FFL0, 0f, PD);
    }

    // a gallery slab (PLAN metres, its top at y): the floor finish, the black soffit, a collider
    static void Strop(BraxChampionsMeshBatch b, float y, float x0, float x1, float z0, float z1)
    {
        if (x1 - x0 < .01f || z1 - z0 < .01f) return;
        B(b, posadzka, x0, x1, y - .03f, y, z0, z1);
        B(b, sufit, x0, x1, y - Slab, y - .03f, z0, z1);
        W.KolizjaMM(PX(x0) * K, PX(x1) * K, (FFL0 + y - Slab) * K, (FFL0 + y) * K, PZ(z0) * K, PZ(z1) * K);
    }

    // ================================================================ S1 / S2: two flights with a landing per storey
    // (S1: its room X 0.4..7, Z 0.4..7; the first flight goes back (+Z) at X 3.8..5.3 from Z 1.9, the landing against the
    // room's back wall, the second flight returns (-Z) at X 2.2..3.7; the walk round the well X 5.3..6.8. S2 mirrored.)
    static void Schody(BraxChampionsMeshBatch b, bool prawa)
    {
        float M(float x) => prawa ? PW - x : x;
        void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y0, y1, z0, z1);
        // the room's walls: to the cloakroom / the guards (X = 7) with a door per storey, to the hall's side (Z = 7) with a
        // door per storey at the walk round the well
        float H = RoofB - FFL0;
        for (int p = 0; p < 3; p++)
        {
            float y0 = Levels[p] - FFL0, y1 = p < 2 ? Levels[p + 1] - FFL0 - Slab : H;
            float c = prawa ? PW - 7.2f : 7f;
            Mur(b, sciana, false, c, .2f, Wall, 7f, y0, y1, (3f, 4.6f, 2.3f));
            float d0 = Mathf.Min(M(5.5f), M(6.7f)), d1 = Mathf.Max(M(5.5f), M(6.7f));
            Mur(b, sciana, true, 7f, .2f, Mathf.Min(M(Wall), M(7.2f)), Mathf.Max(M(Wall), M(7.2f)), y0, y1, (d0, d1, 2.3f));
        }
        for (int p = 0; p < 2; p++)
        {
            float y0 = Levels[p] - FFL0, rise = (Levels[p + 1] - Levels[p]) / Risers[p]; int pol = Risers[p] / 2;
            float zA1 = StairZ + pol * Tread, yL = y0 + pol * rise;
            // flight A (up, +Z) and flight B (up, -Z): stone treads on black risers
            for (int i = 0; i < pol; i++)
            {
                float z0 = StairZ + i * Tread, yt = y0 + (i + 1) * rise;
                Bx(posadzka, 3.8f, 5.3f, yt - .04f, yt, z0, z0 + Tread + .02f); Bx(czern, 3.82f, 5.28f, yt - rise, yt - .04f, z0 + Tread - .02f, z0 + Tread);
                float zb = zA1 - i * Tread, yb = yL + (i + 1) * rise;
                Bx(posadzka, 2.2f, 3.7f, yb - .04f, yb, zb - Tread - .02f, zb); Bx(czern, 2.22f, 3.68f, yb - rise, yb - .04f, zb - Tread, zb - Tread + .02f);
            }
            // the landing (to the room's back wall), its slab
            Bx(posadzka, 2.2f, 5.3f, yL - .04f, yL, zA1, WellZ1); Bx(sufit, 2.2f, 5.3f, yL - .2f, yL - .04f, zA1, WellZ1);
            W.KolizjaMM(Mathf.Min(PX(M(2.2f)), PX(M(5.3f))) * K, Mathf.Max(PX(M(2.2f)), PX(M(5.3f))) * K, (FFL0 + yL - .2f) * K, (FFL0 + yL) * K, PZ(zA1) * K, PZ(WellZ1) * K);
            // the walking slopes
            W.Rampa(P(M(4.55f), yL, zA1) * K, P(M(4.55f), y0, StairZ) * K, FlightW * Skala * K);
            W.Rampa(P(M(2.95f), y0 + Risers[p] * rise, StairZ) * K, P(M(2.95f), yL, zA1) * K, FlightW * Skala * K);
            // the middle wall between the flights (black, to the handrail's height over the upper flight) and the red-less
            // rail: black posts, a steel handrail either side
            Bx(czern, 3.7f, 3.8f, y0, yL + pol * rise + 1.0f, StairZ, zA1);
            b.Tube(stal, P(M(5.26f), y0 + 1.0f, StairZ), P(M(5.26f), yL + 1.0f, zA1), .022f, 8);
            b.Tube(stal, P(M(2.24f), yL + 1.0f, zA1), P(M(2.24f), yL + pol * rise + 1.0f, StairZ), .022f, 8);
            // a violet LED line under each flight's outer edge
            b.Tube(ledFiolet, P(M(5.32f), y0 + .06f, StairZ), P(M(5.32f), yL + .06f, zA1), .012f, 6);
            // the well's balustrade on the storey above (round the opening, but where the flight arrives)
            float yu = Levels[p + 1] - FFL0;
            Balustrada(b, M(WellX1), WellZ1, M(WellX1), StairZ, yu);
            Balustrada(b, M(WellX0), WellZ1, M(WellX1), WellZ1, yu);
            Balustrada(b, M(WellX0), StairZ, M(WellX0), WellZ1, yu);
            if (p == 1) Balustrada(b, M(3.75f), StairZ, M(WellX1), StairZ, yu);   // (the top storey: no flight leaves here)
        }
    }

    /// <summary>The balustrade of plans 02 / 03 (1.20 m, solid below, metal above) from (xa, za) to (xb, zb) at floor y, PLAN
    /// metres: bays of at most 1.5 m, each its own panel, a black post at every division (the owner's rule of 30.11 "nie rób
    /// takiej jednej całej rampy, rób takie przedziałki"), a steel rail, a violet LED line on the slab's edge.</summary>
    static void Balustrada(BraxChampionsMeshBatch b, float xa, float za, float xb, float zb, float y)
    {
        float L = Mathf.Sqrt((xb - xa) * (xb - xa) + (zb - za) * (zb - za));
        if (L < .2f) return;
        int n = Mathf.Max(1, Mathf.CeilToInt(L / BalBay)); bool wzdluzX = Mathf.Abs(xb - xa) > Mathf.Abs(zb - za);
        for (int i = 0; i < n; i++)
        {
            float t0 = (float)i / n, t1 = (float)(i + 1) / n;
            float x0 = Mathf.Lerp(xa, xb, t0), x1 = Mathf.Lerp(xa, xb, t1), z0 = Mathf.Lerp(za, zb, t0), z1 = Mathf.Lerp(za, zb, t1);
            float g = .03f;                                                             // the gap to the posts
            if (wzdluzX) B(b, czern, Mathf.Min(x0, x1) + g, Mathf.Max(x0, x1) - g, .06f + y, .72f + y, z0 - .02f, z0 + .02f);
            else B(b, czern, x0 - .02f, x0 + .02f, .06f + y, .72f + y, Mathf.Min(z0, z1) + g, Mathf.Max(z0, z1) - g);
            // the metal top: two rails between the posts
            foreach (float h in new[] { .9f, BalH })
                b.Tube(h > 1f ? stal : czern, P(x0, y + h, z0), P(x1, y + h, z1), h > 1f ? .025f : .012f, h > 1f ? 6 : 4);
            Przesel++;
        }
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n, x = Mathf.Lerp(xa, xb, t), z = Mathf.Lerp(za, zb, t);
            B(b, czern, x - .03f, x + .03f, y, y + BalH + .02f, z - .03f, z + .03f);
        }
        b.Tube(ledFiolet, P(xa, y - .12f, za), P(xb, y - .12f, zb), .014f, 6);        // the plan's violet line: the gallery's edge
        var c = P((xa + xb) * .5f, y + BalH * .5f, (za + zb) * .5f);
        W.Kolizja(c * K, new Vector3(wzdluzX ? L * Skala : .08f, BalH, wzdluzX ? .08f : L * Skala) * K, Quaternion.identity);
    }

    // ================================================================ the elevations (plan 04, the board)
    static void Elewacje(BraxChampionsMeshBatch b)
    {
        float H = RoofT - FFL0, d = .12f;
        // the cladding: graphite clinker on the wings and the sides, dark stone on the centre block and the plinth
        B(b, cegla, 0f, 9f, .6f, H, -d, 0f); B(b, cegla, 31f, PW, .6f, H, -d, 0f);
        B(b, kamien, 9f, DoorX0, 0f, H + 1f, -d - .5f, 0f); B(b, kamien, DoorX1, 31f, 0f, H + 1f, -d - .5f, 0f); B(b, kamien, DoorX0, DoorX1, DoorH, H + 1f, -d - .5f, 0f);
        B(b, kamien, 9f, 31f, H, H + 1f, 0f, 1.2f);                                    // the centre block's raised parapet
        B(b, cegla, -d, 0f, .6f, H, 0f, PD); B(b, cegla, PW, PW + d, .6f, H, 0f, PD); B(b, cegla, 0f, PW, .6f, H, PD, PD + d);
        B(b, kamien, -d - .03f, PW + d + .03f, 0f, .6f, -d - .03f, 0f); B(b, kamien, -d - .03f, 0f, 0f, .6f, 0f, PD + d + .03f);
        B(b, kamien, PW, PW + d + .03f, 0f, .6f, 0f, PD + d + .03f); B(b, kamien, 0f, PW, 0f, .6f, PD, PD + d + .03f);
        // the parapet's coping and the violet LED line under it, all round; a second line on the centre block
        foreach (var (x0, x1, z0, z1) in new[] { (-d - .1f, PW + d + .1f, -d - .1f, .3f), (-d - .1f, PW + d + .1f, PD - .3f, PD + d + .1f), (-d - .1f, .3f, 0f, PD), (PW - .3f, PW + d + .1f, 0f, PD) })
            B(b, czern, x0, x1, H, H + .12f, z0, z1);
        Led(b, ledFiolet, -d - .02f, H - .25f, -d - .02f, 9f, H - .25f, -d - .02f); Led(b, ledFiolet, 31f, H - .25f, -d - .02f, PW + d + .02f, H - .25f, -d - .02f);
        Led(b, ledFiolet, 9f, H + .8f, -d - .52f, 31f, H + .8f, -d - .52f);
        Led(b, ledFiolet, -d - .02f, H - .25f, -d, -d - .02f, H - .25f, PD + d); Led(b, ledFiolet, PW + d + .02f, H - .25f, -d, PW + d + .02f, H - .25f, PD + d);
        Led(b, ledFiolet, -d, H - .25f, PD + d + .02f, PW + d, H - .25f, PD + d + .02f);
        // FRONT: a light stone pier each side of the centre block with an up / down wall light; a recess of violet
        // faceted panels on each wing
        foreach (float px in new[] { 6f, 31f })
        {
            B(b, pilaster, px, px + 3f, 0f, H - .6f, -d - .35f, -d);
            Kinkiet(b, px + .8f, 3.2f, -d - .35f, 0f); Kinkiet(b, px + 2.2f, 3.2f, -d - .35f, 0f);     // (16:06, the board: a pair on each pier)
        }
        foreach (float rx in new[] { 1f, 34f }) Fasety(b, rx, rx + 5f, 1.4f, H - 1.6f, -d);
        // (owner 04:51 "to nie jest premium": the front read as a black wall with two panels) the board's rhythm - a light
        // stone pier with its wall light at BOTH sides of each violet recess (the wings' outer corners too), a warm line of
        // light under every pier's head, the centre block's corners as full-height stone piers standing proud of it
        foreach (float px in new[] { 0f, 39f })
        {
            B(b, pilaster, px, px + 1f, 0f, H - .6f, -d - .35f, -d);
            Kinkiet(b, px + .5f, 3.2f, -d - .35f, 0f);
        }
        foreach (var (px, sz) in new[] { (0f, 1f), (6f, 3f), (31f, 3f), (39f, 1f) })
        {
            B(b, pilaster, px - .04f, px + sz + .04f, H - .6f, H - .3f, -d - .43f, -d);                // the pier's head
            B(b, ledZloty, px + .05f, px + sz - .05f, H - .66f, H - .6f, -d - .40f, -d - .36f);       // light under it, down the stone
        }
        foreach (float px in new[] { 9f, 30f })
        {
            B(b, pilaster, px, px + 1f, 0f, H + 1f, -d - .85f, -d - .5f);
            B(b, ledZloty, px + .42f, px + .58f, 1.2f, H - .2f, -d - .87f, -d - .85f);                // a warm slot up each corner pier
        }
        // the portal: a lit stone frame round the doors under the canopy (the board's bright entrance)
        // (owner 1.12 17:03, his picture of the entrance and its mural "PULS CLUB": "tak zrób wejście do klubu, a resztę jak
        // w projekcie - elewacja, słupy itd.") with his mural the doors stand in a black frame, not in cream stone
        var front = Obraz("mural_front");
        foreach (float px in new[] { DoorX0 - 1.2f, DoorX1 + .6f }) B(b, front ? czern : pilaster, px, px + .6f, 0f, DoorH + .5f, -d - .75f, -d - .5f);
        B(b, ledZloty, DoorX0 - .1f, DoorX1 + .1f, DoorH + .05f, DoorH + .13f, -d - .56f, -d - .5f);
        // the canopy over the entrance (X 13..27, 4 m out): a black slab, a violet LED edge, warm lines in its soffit
        B(b, czern, 13f, 27f, DoorH + .5f, DoorH + 1.1f, -4.6f, -d - .5f);
        Led(b, ledFiolet, 13f, DoorH + .8f, -4.62f, 27f, DoorH + .8f, -4.62f); Led(b, ledFiolet, 12.98f, DoorH + .8f, -4.6f, 12.98f, DoorH + .8f, -d - .5f); Led(b, ledFiolet, 27.02f, DoorH + .8f, -4.6f, 27.02f, DoorH + .8f, -d - .5f);
        // (16:06, the board) the soffit's lit coffers: two rows of warm panels in black frames
        foreach (float z in new[] { -3.9f, -2.3f })
            for (float x = 13.9f; x <= 25.2f; x += 2.25f) B(b, ledZloty, x, x + 1.5f, DoorH + .48f, DoorH + .5f, z, z + .9f);
        Led(b, ledFiolet, 13f, DoorH + 1.02f, -4.62f, 27f, DoorH + 1.02f, -4.62f);
        foreach (float sx in new[] { 13.3f, 26.5f }) B(b, czern, sx, sx + .2f, 0f, DoorH + .5f, -4.4f, -4.2f);   // its two posts
        W.KolizjaMM(PX(13.3f) * K, PX(13.5f) * K, FFL0 * K, (FFL0 + DoorH) * K, PZ(-4.4f) * K, PZ(-4.2f) * K);
        W.KolizjaMM(PX(26.5f) * K, PX(26.7f) * K, FFL0 * K, (FFL0 + DoorH) * K, PZ(-4.4f) * K, PZ(-4.2f) * K);
        // the doors (plan 04 "drzwi pełne, czarny metal"): three pairs of black metal leaves standing open inwards, the
        // frame's two mullions, a warm strip either side of the portal
        foreach (float mx in new[] { 19f - .06f, 21f - .06f }) KB(b, czern, mx, mx + .12f, 0f, DoorH, .02f, .14f);
        foreach (var (hx, kier) in new[] { (DoorX0 + .06f, 1f), (19f - .06f, -1f), (19f + .06f, 1f), (21f - .06f, -1f), (21f + .06f, 1f), (DoorX1 - .06f, -1f) })
        {
            float x0 = kier > 0 ? hx : hx - .05f;
            KB(b, czern, x0, x0 + .05f, .02f, DoorH - .08f, Wall, Wall + .92f);
            B(b, stal, x0 + (kier > 0 ? .05f : -.03f), x0 + (kier > 0 ? .08f : 0f), 1.0f, 1.4f, Wall + .78f, Wall + .82f);   // the pull
        }
        foreach (float sx in new[] { DoorX0 - .5f, DoorX1 + .32f }) B(b, ledZloty, sx, sx + .18f, .3f, DoorH - .2f, -d - .53f, -d - .5f);
        // the sign: PULS in lit white capitals 2.4 m, the violet pulse line running through it (the board)
        float ys = 10.4f, zs = -d - .5f;
        if (front)
        {
            // HIS MURAL IS THE CENTRE BLOCK'S WHOLE FRONT between its two corner piers: 30 x 16.9 m (16 : 9), its sign
            // "PULS CLUB" part of it, the doors cut out of its foot (three faces, one picture); a row of black wall-wash
            // lamps under the coping lights it down (his picture)
            float fx0 = 10f, fx1 = 30f, fy0 = .1f, fy1 = H + 1f, fz = zs - .015f;
            void Q(float xa, float xb, float ya, float yb)
            {
                Vector2 U(float x, float y) => new Vector2((x - fx0) / (fx1 - fx0), (y - fy0) / (fy1 - fy0));
                b.QuadUV(front, P(xb, yb, fz), P(xb, ya, fz), P(xa, ya, fz), P(xa, yb, fz), U(xb, yb), U(xb, ya), U(xa, ya), U(xa, yb));
            }
            Q(fx0, DoorX0, fy0, fy1); Q(DoorX1, fx1, fy0, fy1); Q(DoorX0, DoorX1, DoorH, fy1);
            for (float x = 11.4f; x < 29f; x += 2.45f)
            {
                B(b, czern, x - .12f, x + .12f, H + .72f, H + .9f, zs - .55f, zs); B(b, ledZloty, x - .09f, x + .09f, H + .7f, H + .72f, zs - .52f, zs - .2f);
            }
        }
        else
        {
            float w = BraxChampionsLetters3D.Text(b, ledZloty, czern, "PULS", P(20f, ys, zs), 180f, 2.4f * Skala, .16f, .14f, 0f) / Skala;
            Puls(b, 20f - w * .5f - 5.2f, 20f - w * .5f - .4f, ys + 1.8f, zs - .04f, 2.4f);
            Puls(b, 20f + w * .5f + .4f, 20f + w * .5f + 5.2f, ys + 1.8f, zs - .04f, 2.4f);
        }
        // SIDES and BACK: a light stone pier every 8 m with a wall light, between them a concrete panel with a vertical
        // violet line (plan 04); the side exits' and the delivery door's black leaves
        for (float z = 3f; z < PD - 2f; z += 8f)
            foreach (bool prawa in new[] { false, true })
            {
                float xo = prawa ? PW + d : -d - .3f;
                B(b, pilaster, xo, xo + .3f, 0f, H - .6f, z - 1f, z + 1f);
                KinkietBok(b, prawa ? xo + .3f : xo, 3.2f, z, prawa);
                if (z + 4f < PD - 2f && !(z + 4f > 22.5f && z + 4f < 25.5f))
                {
                    float xp = prawa ? PW + d : -d - .06f;
                    B(b, beton, xp, xp + .06f, 1.2f, H - 1.6f, z + 2.6f, z + 5.4f);
                    Led(b, ledFiolet, prawa ? xp + .08f : xp - .02f, 1.6f, z + 4f, prawa ? xp + .08f : xp - .02f, H - 2f, z + 4f);
                }
            }
        for (float x = 4f; x < PW - 2f; x += 8f)
        {
            B(b, pilaster, x - 1f, x + 1f, 0f, H - .6f, PD + d, PD + d + .3f);
            if (x + 4f < PW - 2f) { B(b, beton, x + 2.6f, x + 5.4f, 1.2f, H - 1.6f, PD + d, PD + d + .06f); Led(b, ledFiolet, x + 4f, 1.6f, PD + d + .08f, x + 4f, H - 2f, PD + d + .08f); }
        }
        foreach (bool prawa in new[] { false, true })
        {
            float x0 = prawa ? PW - Wall + .02f : .33f;
            KB(b, czern, x0, x0 + .05f, .02f, 2.36f, 23.2f, 24.8f);                      // a side exit's leaf (shut: an emergency door)
        }
        KB(b, czern, 3f, 5.4f, .02f, 2.56f, PD - .2f, PD - .14f);                       // the store's delivery door
    }

    // a straight LED line (PLAN metres)
    static void Led(BraxChampionsMeshBatch b, Material m, float x0, float y0, float z0, float x1, float y1, float z1)
        => b.Tube(m, P(x0, y0, z0), P(x1, y1, z1), .03f, 6);

    // the board's wall light on a front pier: a black body, light up and down the stone
    static void Kinkiet(BraxChampionsMeshBatch b, float x, float y, float z, float _)
    {
        B(b, czern, x - .12f, x + .12f, y - .22f, y + .22f, z - .12f, z);
        B(b, ledZloty, x - .09f, x + .09f, y + .22f, y + .235f, z - .1f, z - .02f); B(b, ledZloty, x - .09f, x + .09f, y - .235f, y - .22f, z - .1f, z - .02f);
        foreach (var (y0, y1) in new[] { (y + .3f, y + 3.2f), (y - 2.6f, y - .3f) }) B(b, ledZloty, x - .05f, x + .05f, y0, y1, z - .004f, z - .001f);   // the wash on the stone
        W.Lampa("PULS | kinkiet", P(x, y, z - .5f) * K, .9f, 9f * K, new Color(1f, .88f, .72f)); Lampy++;
    }
    static void KinkietBok(BraxChampionsMeshBatch b, float x, float y, float z, bool prawa)
    {
        float x0 = prawa ? x : x - .12f;
        B(b, czern, x0, x0 + .12f, y - .22f, y + .22f, z - .12f, z + .12f);
        B(b, ledZloty, x0 + .02f, x0 + .1f, y + .22f, y + .235f, z - .09f, z + .09f); B(b, ledZloty, x0 + .02f, x0 + .1f, y - .235f, y - .22f, z - .09f, z + .09f);
        // (16:27 "zdjęcia z zewnątrz") its light up and down the stone, as on the front's piers (the board's side)
        float xw = prawa ? x + .001f : x - .004f;
        foreach (var (y0, y1) in new[] { (y + .3f, y + 3.2f), (y - 2.6f, y - .3f) }) B(b, ledZloty, xw, xw + .003f, y0, y1, z - .04f, z + .04f);
    }

    // a recess of violet faceted panels (the board: triangular 3D tiles lit violet): pyramids 1 m, 22 cm deep, in a black frame
    static void Fasety(BraxChampionsMeshBatch b, float x0, float x1, float y0, float y1, float z)
    {
        B(b, czern, x0 - .1f, x1 + .1f, y0 - .1f, y1 + .1f, z - .04f, z);
        int nx = Mathf.RoundToInt((x1 - x0) * Skala), ny = Mathf.RoundToInt((y1 - y0) / 1f); float sx = (x1 - x0) / nx, sy = (y1 - y0) / ny;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++)
            {
                Vector3 a = P(x0 + i * sx, y0 + j * sy, z - .04f), c = P(x0 + (i + 1) * sx, y0 + j * sy, z - .04f), e = P(x0 + (i + 1) * sx, y0 + (j + 1) * sy, z - .04f), f = P(x0 + i * sx, y0 + (j + 1) * sy, z - .04f);
                // the apex off-centre, alternating: the facets catch the light differently (the board's triangles)
                float ox = ((i + j) % 2 == 0 ? .3f : .7f), oy = ((i * 3 + j) % 3 == 0 ? .3f : .65f);
                Vector3 t = P(x0 + (i + ox) * sx, y0 + (j + oy) * sy, z - .26f);
                var jasna = (i + j) % 2 == 0 ? ledFiolet : panelFiolet;
                foreach (var (m, u, v) in new[] { (panelFiolet, c, a), (jasna, e, c), (panelFiolet, f, e), (panelFiolet, a, f) })
                { b.Triangle(m, u, v, t); b.Triangle(m, v, u, t); }
            }
    }

    // the pulse line of his sign (an ECG trace) between x0 and x1 at height y, facing the street (PLAN metres)
    public static readonly (float t, float h)[] PulsKsztalt = { (0f, 0f), (.34f, 0f), (.40f, .18f), (.46f, 0f), (.50f, -.22f), (.56f, 1f), (.63f, -.55f), (.69f, .12f), (.75f, 0f), (1f, 0f) };
    static void Puls(BraxChampionsMeshBatch b, float x0, float x1, float y, float z, float amp)
    {
        for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
        {
            var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
            b.Tube(ledFiolet, P(Mathf.Lerp(x0, x1, t0), y + h0 * amp, z), P(Mathf.Lerp(x0, x1, t1), y + h1 * amp, z), .05f, 8);
        }
    }

    /// <summary>A SHUT DOOR in an opening of an inner wall (owner 1.12 17:31, of the hall's picture: "wejście do kibli takie
    /// otwierane ... za dużo tych kibli, wszędzie kible widzę"): the toilets', the staff's and the backstage's doorways
    /// stood open as black holes under lit letters. Each is now a pair of lacquered cherry leaves (his list: "drzwi") in a
    /// gold frame, a gold meeting stile and two pull handles, shut; what it leads to is said by a small black plate with
    /// gold letters 9 cm on the leaf, not by a lit sign. The wall as in Mur (along X: its z = c..c+t, the opening u0..u1;
    /// PLAN metres), `strona` +1 / -1: the room is on the wall's c+t / c side.</summary>
    static void Drzwi(BraxChampionsMeshBatch b, bool wzdluzX, float c, float t, float u0, float u1, float y, float h, int strona, string napis, bool rama = true)
    {
        float mid = c + t * .5f; const float d = .025f;                                 // the leaves 75 mm, in the wall's middle
        void Bx(Material m, float ua, float ub, float ya, float yb, float wa, float wb, bool kolizja = false)
        {
            float w0 = Mathf.Min(wa, wb), w1 = Mathf.Max(wa, wb), a0 = Mathf.Min(ua, ub), a1 = Mathf.Max(ua, ub);
            if (wzdluzX) { if (kolizja) KB(b, m, a0, a1, ya, yb, w0, w1); else B(b, m, a0, a1, ya, yb, w0, w1); }
            else { if (kolizja) KB(b, m, w0, w1, ya, yb, a0, a1); else B(b, m, w0, w1, ya, yb, a0, a1); }
        }
        float f = mid + strona * d, wf = strona > 0 ? c + t : c, uc = (u0 + u1) * .5f;   // the leaves' face, the wall's face
        float A(float e) => f + strona * e;
        Bx(drewno, u0 + .034f, u1 - .034f, y, y + h - .05f, mid - d, mid + d, true);
        Bx(zloto, uc - .006f, uc + .006f, y + .02f, y + h - .07f, f, A(.004f));        // the meeting stile
        foreach (float sg in new[] { -1f, 1f })
        {
            float uh = uc + sg * .1f;                                                    // a pull handle 0.5 m on two stand-offs
            Bx(zloto, uh - .011f, uh + .011f, y + .85f, y + 1.35f, A(.03f), A(.046f));
            foreach (float yy in new[] { y + .9f, y + 1.27f }) Bx(zloto, uh - .008f, uh + .008f, yy, yy + .03f, f, A(.03f));
            Bx(zloto, uc + sg * .02f, uc + sg * ((u1 - u0) * .5f - .034f), y + .02f, y + .14f, f, A(.003f));   // a kick plate
        }
        if (rama)
        {
            Bx(zloto, u0 - .04f, u1 + .04f, y + h, y + h + .06f, wf, wf + strona * .008f);
            foreach (float uj in new[] { u0 - .04f, u1 }) Bx(zloto, uj, uj + .04f, y, y + h, wf, wf + strona * .008f);
        }
        if (string.IsNullOrEmpty(napis)) return;
        float up = uc - (u1 - u0) * .25f, pw = napis.Length > 3 ? .16f : .1f;          // the plate on the left leaf, at eye level
        Bx(czern, up - pw, up + pw, y + 1.56f, y + 1.74f, f, A(.005f));
        Bx(zloto, up - pw, up + pw, y + 1.555f, y + 1.56f, f, A(.006f)); Bx(zloto, up - pw, up + pw, y + 1.74f, y + 1.745f, f, A(.006f));
        var pp = wzdluzX ? P(up, y + 1.605f, A(.005f)) : P(A(.005f), y + 1.605f, up);
        BraxChampionsLetters3D.Text(b, zloto, czern, napis, pp, wzdluzX ? (strona > 0 ? 0f : 180f) : (strona > 0 ? 90f : -90f), .09f, .008f, .14f, pw * 2f * Skala - .06f);
        Drzwi_++;
    }

    /// <summary>The hall's wall light on a pier's face towards the floor (the board: a tall bar of warm gold light on every
    /// pier, at each level; 17:31: the lights were flat white strips): a gold back plate 0.3 x 1.5 m, a slim bar of amber
    /// light 1.2 m standing off it, black caps.</summary>
    static void KinkietSali(BraxChampionsMeshBatch b, bool prawa, float y, float z)
    {
        float f = prawa ? VoidX1 : VoidX0, s = prawa ? -1f : 1f;
        void Bx(Material m, float e0, float e1, float ya, float yb, float hz) => B(b, m, Mathf.Min(f + s * e0, f + s * e1), Mathf.Max(f + s * e0, f + s * e1), ya, yb, z - hz, z + hz);
        Bx(zloto, 0f, .012f, y - .75f, y + .75f, .1f);
        Bx(ledCieply, .012f, .05f, y - .6f, y + .6f, .028f);
        Bx(czern, .012f, .058f, y + .6f, y + .68f, .04f); Bx(czern, .012f, .058f, y - .68f, y - .6f, .04f);
        Kinkietow++;
    }

    // ================================================================ the ground floor (plan 01)
    static void Parter(BraxChampionsMeshBatch b)
    {
        float h = H1 - Slab;
        // the front row's walls: cloakroom | hall (a counter 1.1 m with its opening over it, the sign SZATNIA), hall |
        // guards (a door), the row | the main hall (the wide opening X 14..26)
        Mur(b, sciana, false, 13f, .2f, Wall, 7f, 0f, h, (1.6f, 5.4f, 2.5f));
        KB(b, blat, 12.8f, 13.4f, 0f, 1.1f, 1.6f, 5.4f); B(b, ledFiolet, 13.4f, 13.42f, .08f, .12f, 1.6f, 5.4f);
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "SZATNIA", P(13.22f, 2.75f, 3.5f), 90f, .34f, .04f, .14f, 0f);
        Mur(b, sciana, false, 26.8f, .2f, Wall, 7f, 0f, h, (3f, 4.2f, 2.3f));
        Mur(b, sciana, true, 7f, .2f, 7.2f, 32.8f, 0f, h, (14f, 26f, 3.6f));
        // the cash desk in the hall (HOL / KASA): a black stone counter against the guards' wall, a violet line under its top
        KB(b, blat, 24.2f, 26.6f, 0f, 1.1f, 1.2f, 2.0f); B(b, ledFiolet, 24.2f, 26.6f, .98f, 1.02f, 1.18f, 1.2f);
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "KASA", P(25.4f, 2.6f, Wall + .02f), 0f, .34f, .04f, .14f, 0f);
        // the red carpet runs on through the hall to the dance floor's edge
        B(b, dywanW, 18.5f, 21.5f, 0f, .012f, Wall, 7.9f);
        // the piers along the dance floor (X = 8 and X = 32, every 4 m) carrying the galleries, to the roof; a warm wall
        // light on each towards the floor (the board), a violet line up its floor-side edge
        foreach (bool prawa in new[] { false, true })
            for (float z = 8f; z <= 24.1f; z += 4f)
            {
                float x0 = prawa ? VoidX1 : VoidX0 - .5f, xf = prawa ? VoidX1 - .03f : VoidX0;
                KB(b, sciana, x0, x0 + .5f, 0f, RoofB - FFL0, z - .25f, z + .25f);
                KinkietSali(b, prawa, 2.75f, z);
            }
        // either side of the floor: the bar (Z 8..13), six booths (Z 13..21), the toilets (Z 21..23), the exit's passage
        foreach (bool prawa in new[] { false, true })
        {
            float M(float x) => prawa ? PW - x : x;
            void Kb(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => KB(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y0, y1, z0, z1);
            void Bb(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y0, y1, z0, z1);
            // the bar: its back wall of lit shelves against the outer wall, the counter facing the floor
            Bar(b, prawa, 0f, 8.4f, 20.8f);
            // the booths: 2 columns x 3 rows of fixed plum velvet seating round a lit table
            // (the wall column X 0.5..3.3 opens onto a 1.2 m aisle, the floor column X 4.5..7.5 onto the floor's edge)
            for (int r = 0; r < 3; r++)
            {
                // (17:10: the wall column of booths made way for the long bar; the floor column stands 1.6 m off its stools)
                Loza(b, M(6.35f), 0f, 14.5f + r * 2.6f, 2.5f, 2.3f, prawa ? -90f : 90f);
            }
            // the toilets' enclosure (a door from the passage along the floor) and the wall behind the exit's passage
            Mur(b, sciana, true, 21f, .15f, Mathf.Min(M(Wall), M(7.5f)), Mathf.Max(M(Wall), M(7.5f)), 0f, h);
            Mur(b, sciana, true, 23f, .15f, Mathf.Min(M(Wall), M(7.5f)), Mathf.Max(M(Wall), M(7.5f)), 0f, h);
            Mur(b, sciana, false, prawa ? PW - 7.5f - .15f : 7.5f, .15f, 21f, 23.15f, 0f, h, (21.5f, 22.5f, 2.2f));
            Drzwi(b, false, prawa ? PW - 7.5f - .15f : 7.5f, .15f, 21.5f, 22.5f, 0f, 2.2f, prawa ? -1 : 1, "WC");
            // the back rooms' wall along Z = 25 (store / plant | bar's back room), a staff door each; the stage's side walls
            Mur(b, sciana, true, StageZ0, .2f, Mathf.Min(M(Wall), M(StageX0)), Mathf.Max(M(Wall), M(StageX0)), 0f, h, (Mathf.Min(M(9f), M(10.2f)), Mathf.Max(M(9f), M(10.2f)), 2.2f));
            Drzwi(b, true, StageZ0, .2f, Mathf.Min(M(9f), M(10.2f)), Mathf.Max(M(9f), M(10.2f)), 0f, 2.2f, -1, "PERSONEL");
            Mur(b, sciana, false, prawa ? StageX1 : StageX0 - .2f, .2f, StageZ0, PD - Wall, 0f, H1);
        }
    }

    // a bar (plans 01-03): a back wall of lit shelves, a black marble counter with a violet LED line, a plum velvet front
    // (PLAN metres; the gallery bars run along X at the back, the ground ones along Z at the side)
    /// <summary>THE LONG BAR (owner 1.12 17:10: "jak na dużą imprezę bar jest do dupy, jak na wiejską, taki mały ... murale
    /// byle jak zrobione ... powoli i dokładnie"): 18.6 m of marble counter along the outer wall under each gallery. Its
    /// back wall: his mural (the stone head) 7.1 x 4 m in the middle, whole and unbroken in a gold frame under a warm line,
    /// one row of bottles along its foot; either side of it a wall of bottles - five lit shelves on a warm backlit panel,
    /// some 25 bottles a shelf; a marble base cabinet the whole length. The counter: marble front over a violet line,
    /// marble top, a brass foot rail, the region's leather stools every 0.9 m, a return at the near end, the staff's way
    /// in at the far one.</summary>
    static void Bar(BraxChampionsMeshBatch b, bool prawa, float y, float z0, float z1)
    {
        float M(float x) => prawa ? PW - x : x;
        void Kb(Material m, float x0, float x1, float y0, float y1, float a, float c) => KB(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y + y0, y + y1, a, c);
        void Bb(Material m, float x0, float x1, float y0, float y1, float a, float c) => B(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y + y0, y + y1, a, c);
        const float top = 4.95f, cab = .95f;
        float zc = (z0 + z1) * .5f, mw = (top - cab) * 16f / 9f / Skala * .5f;            // the mural's half width in plan units
        Bb(czern, Wall, Wall + .06f, 0f, top + .1f, z0, z1);
        Kb(marmurBar, Wall + .06f, Wall + .62f, 0f, cab - .05f, z0, z1); Bb(blat, Wall + .06f, Wall + .66f, cab - .05f, cab, z0, z1);
        Bb(ledCieply, Wall + .06f, Wall + .1f, top, top + .04f, z0, z1);
        var mural = Obraz("mural_bar");
        var odcinki = new List<(float a, float c)>();
        if (mural)
        {
            float xm = M(Wall + .08f), zr = prawa ? zc - mw : zc + mw, zl = prawa ? zc + mw : zc - mw;
            b.QuadUV(mural, P(xm, y + top, zr), P(xm, y + cab, zr), P(xm, y + cab, zl), P(xm, y + top, zl), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            // its gold frame (50 mm, 25 mm proud) and the row of bottles along its foot
            Bb(zloto, Wall + .08f, Wall + .1f, cab, cab + .05f, zc - mw - .035f, zc + mw + .035f); Bb(zloto, Wall + .08f, Wall + .1f, top - .05f, top, zc - mw - .035f, zc + mw + .035f);
            Bb(zloto, Wall + .08f, Wall + .1f, cab, top, zc - mw - .035f, zc - mw); Bb(zloto, Wall + .08f, Wall + .1f, cab, top, zc + mw, zc + mw + .035f);
            for (float z = zc - mw + .12f; z < zc + mw - .08f; z += .15f) Flaszka(b, P(M(Wall + .32f), y + cab, z), Flaszek);
            odcinki.Add((z0 + .15f, zc - mw - .2f)); odcinki.Add((zc + mw + .2f, z1 - .15f));
        }
        else odcinki.Add((z0 + .15f, z1 - .15f));
        foreach (var (za, zb) in odcinki)
        {
            Bb(polkaTlo, Wall + .06f, Wall + .075f, cab + .1f, top - .05f, za, zb);
            Bb(czern, Wall + .06f, Wall + .32f, cab + .1f, top - .05f, za - .04f, za); Bb(czern, Wall + .06f, Wall + .32f, cab + .1f, top - .05f, zb, zb + .04f);
            for (int i = 0; i < 5; i++)
            {
                float ys = cab + .32f + i * .72f;
                Bb(czern, Wall + .075f, Wall + .3f, ys, ys + .03f, za, zb);
                Bb(ledCieply, Wall + .28f, Wall + .3f, ys - .015f, ys, za, zb);
                for (float z = za + .09f; z < zb - .06f; z += .15f) Flaszka(b, P(M(Wall + .19f), y + ys + .03f, z), Flaszek);
            }
        }
        // the counter
        Kb(marmurBar, 2.6f, 3.1f, .1f, 1.04f, z0, z1); Bb(blat, 2.5f, 3.35f, 1.04f, 1.1f, z0 - .05f, z1 + .05f);
        Bb(ledFiolet, 3.1f, 3.12f, .04f, .09f, z0, z1); Bb(ledFiolet, 3.33f, 3.35f, 1.0f, 1.04f, z0 - .05f, z1 + .05f);
        Kb(marmurBar, Wall + .62f, 2.6f, .1f, 1.04f, z0, z0 + .5f); Bb(blat, Wall + .62f, 2.6f, 1.04f, 1.1f, z0 - .05f, z0 + .55f);
        Kb(marmurBar, 1.7f, 2.6f, .1f, 1.04f, z1 - .5f, z1); Bb(blat, 1.65f, 2.6f, 1.04f, 1.1f, z1 - .55f, z1 + .05f);     // the staff's way in: 1.6 m by the wall
        b.Tube(zloto, P(M(3.42f), y + .2f, z0 + .1f), P(M(3.42f), y + .2f, z1 - .1f), .022f, 8);
        for (float z = z0 + .2f; z < z1; z += 1.2f) b.Tube(zloto, P(M(3.42f), y + .2f, z), P(M(3.12f), y + .2f, z), .014f, 6);
        for (float z = z0 + .4f; z < z1 - .25f; z += .6f) { R.HokerSkorzany(korzen, b, "PULS | bar: hoker", P(M(3.85f), y, z), prawa ? 90f : -90f); Hokerow++; }
    }

    /// <summary>A bottle on the bar's shelves, turned from its profile (body, shoulder, neck, cap - eight sides): five
    /// shapes and five glasses in turn, lit from the panel behind. Made in code so that hundreds can stand (the scanned
    /// bottles are 7 000 triangles each).</summary>
    static void Flaszka(BraxChampionsMeshBatch b, Vector3 p, int i)
    {
        var (r, h, rn, hn) = new[] { (.038f, .20f, .013f, .085f), (.043f, .17f, .015f, .06f), (.033f, .24f, .012f, .07f), (.047f, .15f, .016f, .05f), (.036f, .21f, .013f, .10f) }[i % 5];
        var m = szklo[(i * 7 + i / 5) % szklo.Length]; var id = Quaternion.identity;
        b.Cylinder(m, p, r, h, 8, id, false, false); b.Cylinder(m, p + Vector3.up * h, r, .045f, 8, id, false, false, rn);
        b.Cylinder(m, p + Vector3.up * (h + .045f), rn, hn, 8, id, false, false); b.Cylinder(zloto, p + Vector3.up * (h + .045f + hn), rn * 1.15f, .018f, 8, id, true, false);
        Flaszek++;
    }

    /// <summary>A booth (LOŻA): real tufted leather sofas in an L or a U round a low marble table with a lit foot. Centre
    /// (x, z) in PLAN metres at floor y, w x d overall, the open side towards yaw (90: +X, -90: -X, 0: +Z, 180: -Z).</summary>
    static void Loza(BraxChampionsMeshBatch b, float x, float y, float z, float w, float d, float yaw, bool u = false, bool vip = false)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f); var c = P(x, y, z); w *= Skala; d *= Skala;   // (04:51: the booths grow with the building)
        // local frame: the open side at +z, the back at -z; w across x, d along z
        void Lb(Material m, float x0, float x1, float y0, float y1, float z0, float z1, float r = 0f, bool kol = false)
        {
            var s = new Vector3(x1 - x0, y1 - y0, z1 - z0); var p = c + rot * new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f);
            if (r > 0f) b.RoundedBox(m, p, s, r, rot); else b.Box(m, p, s, rot);
            if (kol) W.Kolizja(p * K, s * K, rot);
        }
        float hw = w * .5f, hd = d * .5f;
        // (owner 1.12 16:27 "gdzie strefa sof": the seating was velvet-coloured blocks) REAL SOFAS: the region's tufted black
        // leather sofa (Poly Haven sofa_02 at 2.2 m, as in the salon's lounge) - one or two along the back, one at each
        // side on the galleries (a U), one side on the ground floor (an L, the free side for coming in); behind them marble
        // screens 1.25 m with a black cap and a violet line at their foot
        const float SL = 2.2f, SD = 1.0f, G = .12f;
        // (the VIP level's boxes are alcoves: their side partitions 2.3 m, gold caps - the board's VIP room)
        float hs = vip ? 2.3f : 1.25f; var czapa = vip ? zloto : czern;
        Lb(sciana, -hw, hw, 0f, 1.25f, -hd, -hd + G, 0f, true); Lb(sciana, -hw, -hw + G, 0f, hs, -hd + G, hd - .6f, 0f, true); Lb(sciana, hw - G, hw, 0f, hs, -hd + G, hd - .6f, 0f, true);
        Lb(czapa, -hw - .02f, hw + .02f, 1.25f, 1.29f, -hd - .02f, -hd + G + .02f); Lb(czapa, -hw - .02f, -hw + G + .02f, hs, hs + .04f, -hd + G + .02f, hd - .58f); Lb(czapa, hw - G - .02f, hw + .02f, hs, hs + .04f, -hd + G + .02f, hd - .58f);
        if (vip) foreach (float sx in new[] { -hw + G, hw - G - .015f }) Lb(ledCieply, sx, sx + .015f, .3f, 2.1f, hd - .66f, hd - .62f);   // a warm upright at each partition's end
        Lb(ledFiolet, -hw + G, hw - G, .02f, .05f, -hd + G, -hd + G + .015f);
        void Sofa(float lx, float lz, float lyaw) { if (R.Postaw(korzen, R.Sofa, "PULS loża | sofa pikowana", c + rot * new Vector3(lx, 0f, lz), yaw + lyaw, true, 1.22f)) Sof++; }
        int nb = Mathf.Max(1, Mathf.FloorToInt((w - 2f * G) / (SL + .06f)));
        for (int i = 0; i < nb; i++) Sofa((i - (nb - 1) * .5f) * (SL + .06f), -hd + G + SD * .5f, 0f);
        float zs = -hd + G + SD + .1f + SL * .5f;
        Sofa(-hw + G + SD * .5f, zs, 90f); if (u) Sofa(hw - G - SD * .5f, zs, -90f);
        // the table: a marble top on a black foot with a lit line, before the back sofa (a bottle on the VIP's)
        float tx = u ? 0f : .35f, zt = -hd + G + SD + .85f;
        Lb(czern, tx - .32f, tx + .32f, .04f, .36f, zt - .27f, zt + .27f); Lb(ledMagenta, tx - .34f, tx + .34f, 0f, .04f, zt - .29f, zt + .29f); Lb(blat, tx - .45f, tx + .45f, .36f, .42f, zt - .4f, zt + .4f, 0f, true);
        if (vip) Butelka(c + rot * new Vector3(tx, .42f, zt), 3);
        Loz++;
    }

    // ================================================================ the galleries (plans 02 / 03)
    static void Galeria(BraxChampionsMeshBatch b, int p)
    {
        float y = Levels[p] - FFL0, h = (p < 2 ? Levels[p + 1] - FFL0 - Slab : RoofB - FFL0) - y;
        // the balustrades along the void: the two galleries' edges and the link's
        Balustrada(b, VoidX0, VoidZ0, VoidX0, StageZ0, y); Balustrada(b, VoidX1, VoidZ0, VoidX1, StageZ0, y);
        Balustrada(b, VoidX0, VoidZ0, VoidX1, VoidZ0, y);
        foreach (bool prawa in new[] { false, true })
        {
            float M(float x) => prawa ? PW - x : x;
            // three boxes 4.8 x 4.8 m (plan: X 0.6..5.4, from Z 8.4), each a booth open to the walk, low black screens between
            for (int i = 0; i < 3; i++)
            {
                float z = 8.4f + i * 5.5f + 2.4f;
                Loza(b, M(3f), y, z, 4.4f, 3.6f, prawa ? -90f : 90f, true, p == 2);
                if (i > 0) KB(b, sciana, Mathf.Min(M(.6f), M(5.4f)), Mathf.Max(M(.6f), M(5.4f)), y, y + 1.5f, z - 2.75f - .06f, z - 2.75f + .06f);
                if (p == 2)
                {
                    // VIP: a gold line over the box and its plate on the screen's end (the board)
                    // (owner 16:27 "gdzie VIP room"; the board's gold VIP plate) a black plate 3 x 1.4 m in a gold frame on
                    // the slatted wall over each VIP box, gold letters 0.55 m, a warm line of light under it
                    float pa = Mathf.Min(M(.47f), M(.52f)), pb = Mathf.Max(M(.47f), M(.52f)), ra = Mathf.Min(M(.52f), M(.535f)), rb = Mathf.Max(M(.52f), M(.535f));
                    B(b, czern, pa, pb, y + 1.9f, y + 3.3f, z - 1f, z + 1f);
                    B(b, zloto, ra, rb, y + 1.9f, y + 1.95f, z - 1f, z + 1f); B(b, zloto, ra, rb, y + 3.25f, y + 3.3f, z - 1f, z + 1f);
                    B(b, zloto, ra, rb, y + 1.95f, y + 3.25f, z - 1f, z - .967f); B(b, zloto, ra, rb, y + 1.95f, y + 3.25f, z + .967f, z + 1f);
                    BraxChampionsLetters3D.Text(b, zloto, czern, "VIP", P(M(.525f), y + 2.32f, z), prawa ? -90f : 90f, .55f, .03f, .16f, 0f);
                    B(b, ledCieply, ra, rb, y + 1.82f, y + 1.86f, z - .9f, z + .9f);
                }
            }
            // the back of the gallery (Z 25..31.6): the bar on the left, the toilets on the right (a wall, a door, the sign)
            if (!prawa) BarTyl(b, y, p == 2);
            else
            {
                Mur(b, sciana, true, StageZ0, .15f, VoidX1, PW - Wall, y, y + h, (VoidX1 + 2.6f, VoidX1 + 3.6f, 2.2f));
                Drzwi(b, true, StageZ0, .15f, VoidX1 + 2.6f, VoidX1 + 3.6f, y, 2.2f, -1, p == 2 ? "WC VIP" : "WC");
            }
            // the gallery's end at the back wall is shut towards the void by the balustrade
            Balustrada(b, prawa ? VoidX1 : VoidX0, StageZ0, prawa ? VoidX1 : VoidX0, PD - Wall, y);
        }
    }

    // the gallery's bar across its back (X 0.4..8, against the back wall): shelves on the back wall, the counter before them
    static void BarTyl(BraxChampionsMeshBatch b, float y, bool vip)
    {
        // (owner 1.12 17:10 "bar ... jak na wiejską, taki mały": the galleries' bars in the long bar's manner) the back wall
        // is a wall of bottles its whole width (10.5 m): four lit shelves on the amber backlit panel over a marble base
        // cabinet; a marble counter with a brass foot rail, the region's stools; gold for the VIP level
        float zb = PD - Wall, xa = Wall + .2f, xb = VoidX0 - .4f; const float top = 4.2f;
        B(b, czern, xa, xb, y, y + top + .1f, zb - .06f, zb);
        KB(b, marmurBar, xa, xb, y, y + .9f, zb - .62f, zb - .06f); B(b, blat, xa, xb, y + .9f, y + .95f, zb - .66f, zb - .06f);
        B(b, polkaTlo, xa + .1f, xb - .1f, y + 1.05f, y + top, zb - .075f, zb - .06f);
        for (int i = 0; i < 4; i++)
        {
            float ys = y + 1.27f + i * .72f;
            B(b, czern, xa + .1f, xb - .1f, ys, ys + .03f, zb - .3f, zb - .075f);
            B(b, ledCieply, xa + .1f, xb - .1f, ys - .015f, ys, zb - .3f, zb - .28f);
            for (float x = xa + .2f; x < xb - .15f; x += .15f) Flaszka(b, P(x, ys + .03f, zb - .19f), Flaszek);
        }
        B(b, vip ? zloto : ledCieply, xa, xb, y + top, y + top + .04f, zb - .1f, zb - .06f);
        for (float x = Wall + .7f; x < VoidX0 - 1.4f; x += .9f / Skala) { R.HokerSkorzany(korzen, b, "PULS | bar galerii: hoker", P(x, y, zb - 3.8f), 0f); Hokerow++; }
        KB(b, marmurBar, Wall + .2f, VoidX0 - 1.2f, y + .1f, y + 1.04f, zb - 3.1f, zb - 2.6f); B(b, blat, Wall + .15f, VoidX0 - 1.15f, y + 1.04f, y + 1.1f, zb - 3.35f, zb - 2.5f);
        B(b, vip ? zloto : ledFiolet, Wall + .2f, VoidX0 - 1.2f, y + .04f, y + .09f, zb - 3.12f, zb - 3.1f);
        b.Tube(zloto, P(Wall + .3f, y + .2f, zb - 3.42f), P(VoidX0 - 1.3f, y + .2f, zb - 3.42f), .022f, 8);
        for (float x = Wall + .4f; x < VoidX0 - 1.3f; x += 1.2f) b.Tube(zloto, P(x, y + .2f, zb - 3.42f), P(x, y + .2f, zb - 3.12f), .014f, 6);
        BraxChampionsLetters3D.Text(b, vip ? zloto : ledBialy, czern, vip ? "BAR VIP" : "BAR", P((Wall + VoidX0) * .5f, y + top + .2f, zb - .08f), 180f, .3f, .03f, .14f, 0f);
    }

    // ================================================================ the DJ stage (plan 01, the board)
    static void Scena(BraxChampionsMeshBatch b)
    {
        // the platform 16 x 4 m, 0.60 m: black panels, a violet line under its lip; steps either side of the booth
        KB(b, sciana, StageX0, StageX1, 0f, StageH - .04f, StageZ0, PD - Wall); B(b, parkiet, StageX0, StageX1, StageH - .04f, StageH, StageZ0 - .06f, PD - Wall);
        Led(b, ledFiolet, StageX0, StageH - .1f, StageZ0 - .07f, StageX1, StageH - .1f, StageZ0 - .07f);
        foreach (float sx in new[] { 14f, 24.4f })
        {
            for (int i = 0; i < 3; i++)
            {
                KB(b, sciana, sx, sx + 1.6f, 0f, (i + 1) * .15f, StageZ0 - .9f + i * .3f, StageZ0 - .6f + i * .3f + .001f);
                Led(b, ledMagenta, sx, (i + 1) * .15f - .02f, StageZ0 - .9f + i * .3f - .005f, sx + 1.6f, (i + 1) * .15f - .02f, StageZ0 - .9f + i * .3f - .005f);
            }
        }
        // the wall behind the stage (the backstage behind it, a door at its end) carrying the LED wall 14 x 6 m with the
        // sign PULS and its pulse line
        Mur(b, sciana, true, StageZ1, .2f, StageX0, StageX1, 0f, RoofB - FFL0, (StageX1 - 1.6f, StageX1 - .4f, StageH + 2.2f));
        Drzwi(b, true, StageZ1, .2f, StageX1 - 1.6f, StageX1 - .4f, StageH, 2.2f, -1, null, false);
        // (owner 1.12 16:59, his second picture - the DJ and her dancers, 16 : 9: "to możesz powiesić za DJ-em. Mural zrobić,
        // ale mural, nie plakat") HIS MURAL IS THE STAGE'S WALL: 21 x 11.8 m, from the stage's floor up, lit like an LED wall,
        // a magenta line round it. Without his pack the wall keeps the LED screen with the sign and the equaliser.
        var tlo = Obraz("mural_scena");
        if (tlo)
        {
            // (17:10 "murale byle jak zrobione": it hung on the wall with bare margins) it IS the wall now, edge to edge:
            // 24 x 13.5 m, the backstage doorway cut out of its foot (three faces, one picture)
            float mx0 = StageX0, mx1 = StageX1, my0 = StageH + .2f, my1 = StageH + .2f + (StageX1 - StageX0) * Skala * 9f / 16f, mz = StageZ1 - .02f;
            float dx0 = StageX1 - 1.6f, dx1 = StageX1 - .4f, dy = StageH + 2.2f;
            void Q(float xa, float xb, float ya, float yb)
            {
                Vector2 U(float x, float yy) => new Vector2((x - mx0) / (mx1 - mx0), (yy - my0) / (my1 - my0));
                b.QuadUV(tlo, P(xb, yb, mz), P(xb, ya, mz), P(xa, ya, mz), P(xa, yb, mz), U(xb, yb), U(xb, ya), U(xa, ya), U(xa, yb));
            }
            Q(mx0, dx0, my0, my1); Q(dx1, mx1, my0, my1); Q(dx0, dx1, dy, my1);
            Led(b, ledMagenta, mx0, my0, mz - .02f, mx1, my0, mz - .02f); Led(b, ledMagenta, mx0, my1, mz - .02f, mx1, my1, mz - .02f);
            Led(b, ledMagenta, mx0, my0, mz - .02f, mx0, my1, mz - .02f); Led(b, ledMagenta, mx1, my0, mz - .02f, mx1, my1, mz - .02f);
        }
        else
        {
            B(b, czern, 13f, 26f, StageH + .5f, StageH + 8.6f, StageZ1 - .1f, StageZ1); B(b, ekran, 13.15f, 25.85f, StageH + .65f, StageH + 8.45f, StageZ1 - .12f, StageZ1 - .1f);
            float w = BraxChampionsLetters3D.Text(b, ledBialy, czern, "PULS", P(19.5f, StageH + 4.2f, StageZ1 - .13f), 180f, 1.3f * Skala, .05f, .14f, 0f) / Skala;
            Puls(b, 19.5f - w * .5f - 3.2f, 19.5f - w * .5f - .3f, StageH + 5.2f, StageZ1 - .15f, 1.35f);
            Puls(b, 19.5f + w * .5f + .3f, 19.5f + w * .5f + 3.2f, StageH + 5.2f, StageZ1 - .15f, 1.35f);
            // (owner 16:27) the LED wall lives: 48 lit bars of an equaliser across it under the sign, a magenta frame round it
            for (int i = 0; i < 48; i++)
            {
                float x = 13.55f + i * .25f, hgt = .5f + 2.3f * Mathf.Abs(Mathf.Sin(i * 1.7f) + .5f * Mathf.Sin(i * .6f)) / 1.5f;
                B(b, i % 3 == 0 ? ledMagenta : ledFiolet, x, x + .12f, StageH + .9f, StageH + .9f + hgt, StageZ1 - .135f, StageZ1 - .12f);
            }
            Led(b, ledMagenta, 13.15f, StageH + .65f, StageZ1 - .13f, 25.85f, StageH + .65f, StageZ1 - .13f); Led(b, ledMagenta, 13.15f, StageH + 8.45f, StageZ1 - .13f, 25.85f, StageH + 8.45f, StageZ1 - .13f);
            Led(b, ledMagenta, 13.15f, StageH + .65f, StageZ1 - .13f, 13.15f, StageH + 8.45f, StageZ1 - .13f); Led(b, ledMagenta, 25.85f, StageH + .65f, StageZ1 - .13f, 25.85f, StageH + 8.45f, StageZ1 - .13f);
        }
        // (owner 1.12 16:56-16:58: "ładną, drewnianą, zrób takiego zajebistego drewna ... na nią nałożysz to na przód, po
        // bokach drewno, u góry zajebisty sprzęt ... głośniki muszą być, cały osprzęt") THE DJ'S CONSOLE: a walnut body
        // 7.2 x 2.05 m on the stage's front with HIS MURAL "PULS" 6 x 2 m (3 : 1, his picture 1:1) lit on its face, walnut
        // either side of it and on its top, the DJ's riser 1 m behind it with steps at both ends; on the top the game's
        // real gear (the NOVA club's mixer and two lasers); a warm line under the top's lip, a magenta one at the foot
        // (17:10 "konsoli DJ nie widzę": at 7 m it was lost in a hall 36 m wide) THE CONSOLE IS A TOWER NOW: 9 m wide and
        // 3.05 m high on the stage's front, his mural 8.4 x 2.8 m in a gold frame on its face, the DJ 2 m over the stage
        // behind it, ten steps up at either end
        // (17:31, of the stage's picture: "ta konsola ... słabo wygląda") it was a flat board with a picture, its 30 cm of
        // walnut and a 1 m mixer lost on 9 m, its yellow stairs in full view. THE CONSOLE IS A PIECE OF FURNITURE NOW, in
        // his lacquered cherry: a body 7.8 x 2.6 m with HIS MURAL 7.2 x 2.4 m (3 : 1) in a gold frame on its face; either
        // side a wing 3 m turned 28 degrees towards the floor, seven bars of amber light up its face (13 m across in all);
        // a counter top 8 cm thick with a gold edge over a warm line; the DJ's floor 1.6 m over the stage behind it (the
        // top at his waist), the stairs at both ends behind the wings; on the top the game's gear at a club's size - the
        // NOVA mixer 1.7 m, a speaker 1.1 m high at either end of it towards the floor, a laser on each wing
        float kz = StageZ0 + 1.2f, kx0 = 17.4f, kx1 = 22.6f, kh = 2.6f, pod = 1.6f; const float kd = .6f, top = .08f;
        KB(b, drewno, kx0, kx1, StageH, StageH + kh, kz, kz + kd);
        B(b, drewno, kx0 - .02f, kx1 + .02f, StageH + kh, StageH + kh + top, kz - .1f, kz + kd + .04f);
        B(b, zloto, kx0 - .02f, kx1 + .02f, StageH + kh + .02f, StageH + kh + top - .015f, kz - .106f, kz - .1f);          // the top's gold edge
        var mural = Obraz("mural_konsola_dj");
        float ux0 = 20f - 2.4f, ux1 = 20f + 2.4f, uy0 = StageH + .1f, uy1 = StageH + 2.5f, uz = kz - .012f;
        if (mural)
        {
            b.QuadUV(mural, P(ux1, uy1, uz), P(ux1, uy0, uz), P(ux0, uy0, uz), P(ux0, uy1, uz), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            B(b, zloto, ux0 - .035f, ux1 + .035f, uy0 - .05f, uy0, uz - .02f, uz); B(b, zloto, ux0 - .035f, ux1 + .035f, uy1, uy1 + .05f, uz - .02f, uz);
            B(b, zloto, ux0 - .035f, ux0, uy0, uy1, uz - .02f, uz); B(b, zloto, ux1, ux1 + .035f, uy0, uy1, uz - .02f, uz);
        }
        else BraxBuildQuality.Warn("DO POPRAWKI PULS_MURAL_KONSOLA: " + GrafikiFolder + "mural_konsola_dj.png");
        B(b, ledCieply, kx0, kx1, StageH + kh - .03f, StageH + kh, kz - .09f, kz - .06f); B(b, ledMagenta, kx0, kx1, StageH + .005f, StageH + .03f, kz - .05f, kz - .01f);
        W.Lampa("PULS | konsola DJ", P(20f, StageH + 1.5f, kz - 1.4f) * K, 1.0f, 9f * K, new Color(1f, .82f, .58f)); Lampy++;
        // the wings (world metres from here: they stand at an angle): 10 cm lower than the body, so no two tops share a plane
        const float Lw = 3f, Tw = .7f, zak = .45f, kat = 28f; float hw = kh - .1f;
        foreach (bool prawa in new[] { false, true })
        {
            float sg = prawa ? 1f : -1f; var rot = Quaternion.Euler(0f, sg * kat, 0f);
            Vector3 ex = rot * Vector3.right, ez = rot * Vector3.forward, nf = -ez;      // along the wing, its back, its face
            var naroznik = P(prawa ? kx1 : kx0, StageH, kz);                              // the body's front corner the wing grows from
            var srodek = naroznik + ex * (sg * (Lw - zak) * .5f) + ez * (Tw * .5f);
            b.Box(drewno, srodek + Vector3.up * (hw * .5f), new Vector3(Lw + zak, hw, Tw), rot);
            W.Kolizja((srodek + Vector3.up * (hw * .5f)) * K, new Vector3(Lw + zak, hw, Tw) * K, rot);
            b.Box(drewno, srodek + Vector3.up * (hw + top * .5f) + nf * .06f, new Vector3(Lw + zak + .04f, top, Tw + .2f), rot);
            b.Box(zloto, naroznik + ex * (sg * Lw * .5f) + Vector3.up * (hw + top * .5f) + nf * (.16f + .004f), new Vector3(Lw, top - .035f, .008f), rot);
            b.Box(ledMagenta, naroznik + ex * (sg * Lw * .5f) + Vector3.up * .018f + nf * .03f, new Vector3(Lw, .025f, .05f), rot);
            for (int i = 0; i < 7; i++)                                                  // the bars of light, in gold channels
            {
                var pb = naroznik + ex * (sg * (.36f + i * (Lw - .72f) / 6f)) + Vector3.up * (hw * .5f);
                b.Box(zloto, pb + nf * .006f, new Vector3(.11f, hw - .5f, .012f), rot);
                b.Box(ledCieply, pb + nf * .02f, new Vector3(.05f, hw - .62f, .018f), rot);
            }
            Nova("laser_light.glb", "PULS scena | laser (klub NOVA)", naroznik + ex * (sg * (Lw - .5f)) + ez * (Tw * .5f) + Vector3.up * (hw + top), 180f, .4f);
            // a speaker at the end of the body's top, towards the floor (the gear must show over a top 3.3 m up)
            Glosnik(b, P((prawa ? kx1 : kx0) - sg * .32f, StageH + kh + top + .27f * 2f, kz + .28f), 180f + sg * 12f, 2f);
        }
        Nova("dj_mixer.glb", "PULS scena | mikser DJ (klub NOVA)", P(20f, StageH + kh + top, kz + .3f), 180f, 1.7f);
        // the DJ's floor and the stairs up to it at both ends, behind the wings (9 risers of 17.8 cm)
        KB(b, drewno, kx0, kx1, StageH, StageH + pod, kz + kd, kz + 1.8f);
        foreach (bool prawa in new[] { false, true })
            for (int k = 0; k < 8; k++)
            {
                const float bieg = .28f / Skala; float xa = prawa ? kx1 + k * bieg : kx0 - (k + 1) * bieg;
                KB(b, drewno, xa, xa + bieg, StageH, StageH + pod * (8 - k) / 9f, kz + .75f, kz + 1.75f);
            }
        // THE LOUDSPEAKERS (16:57 "głośniki muszą być"; the game's own speaker - the osiedle's and R1's black cabinet with
        // a grille, two cones and a logo strip, BraxClaudeGlosniki - at a club's size): a stack of three each side of the
        // stage's front, two flown from the stage's truss each side
        foreach (float gx in new[] { 13.1f, 26.9f })
        {
            for (int k = 0; k < 3; k++) Glosnik(b, P(gx, StageH + .9f + k * 1.78f, StageZ0 + .75f), 180f, 3.2f);
            W.KolizjaMM(PX(gx - .4f) * K, PX(gx + .4f) * K, (FFL0 + StageH) * K, (FFL0 + StageH + 5.4f) * K, PZ(StageZ0 + .4f) * K, PZ(StageZ0 + 1.1f) * K);
        }
        float yg = RoofB - FFL0 - 2.6f;
        foreach (float gx in new[] { 14.6f, 16f, 24f, 25.4f })
        {
            Glosnik(b, P(gx, yg - 1.25f, StageZ0 + .3f), 180f, 2.2f);
            b.Tube(czern, P(gx, yg - .62f, StageZ0 + .3f), P(gx, yg - .15f, StageZ0 + .3f), .03f, 6);
        }
        b.Tube(czern, P(20f, RoofB - FFL0, 16.5f), P(20f, RoofB - FFL0 - 3.25f, 16.5f), .03f, 6);   // the mirror ball's rod (the ball: BraxChampionsPulsEfekty)
        // the trusses (steel lattice - structure, made here; the lamps that hang on them need real models): a ring 11 m
        // over the dance floor, a straight truss over the stage's front, hung from the roof
        float yr = RoofB - FFL0 - 2.6f; var c = P(20f, yr, 16.5f);
        Krata(b, 48, i => c + new Vector3(Mathf.Cos(i * Mathf.PI * 2f / 48f) * 5.5f * Skala, 0f, Mathf.Sin(i * Mathf.PI * 2f / 48f) * 5.5f * Skala), true);
        Krata(b, 24, i => P(StageX0 + i * (StageX1 - StageX0) / 24f, yr, StageZ0 + .3f), false);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * .5f + Mathf.PI * .25f; var p = c + new Vector3(Mathf.Cos(a) * 5.5f * Skala, 0f, Mathf.Sin(a) * 5.5f * Skala);
            b.Tube(czern, p + Vector3.up * .3f, new Vector3(p.x, RoofB, p.z), .02f, 6);
        }
        foreach (float x in new[] { StageX0 + 2f, StageX1 - 2f }) b.Tube(czern, P(x, yr + .3f, StageZ0 + .3f), P(x, RoofB - FFL0, StageZ0 + .3f), .02f, 6);
        // a violet ring of light inside the truss ring (the board's lit circle over the floor)
        for (int i = 0; i < 48; i++)
        {
            float a0 = i * Mathf.PI * 2f / 48f, a1 = (i + 1) * Mathf.PI * 2f / 48f;
            b.Tube(ledFiolet, c + new Vector3(Mathf.Cos(a0) * 5.1f * Skala, -.2f, Mathf.Sin(a0) * 5.1f * Skala), c + new Vector3(Mathf.Cos(a1) * 5.1f * Skala, -.2f, Mathf.Sin(a1) * 5.1f * Skala), .03f, 6);
        }
        // the pulse line in the dance floor (the board): a magenta trace across it, flush
        for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
        {
            var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
            Vector3 a = P(Mathf.Lerp(12f, 28f, t0), .012f, 15f + h0 * 2.4f), e = P(Mathf.Lerp(12f, 28f, t1), .012f, 15f + h1 * 2.4f);
            var dir = (e - a).normalized; var n = new Vector3(-dir.z, 0f, dir.x) * .07f;
            b.Quad(ledMagenta, a - n, a + n, e + n, e - n); b.Quad(ledMagenta, e - n, e + n, a + n, a - n);
        }
    }

    // ================================================================ step 2: the finish (the board's hall: light and life)
    /// <summary>The owner's back-bar units with their bottles (his library "osiedle_wnetrza", windupbird's model, CC BY - the
    /// E1 bar's) from a to e (nominal metres, their feet at a.y, their backs on that line), their fronts towards doSali, at
    /// most `wys` high; bottles 0.33 m. Returns the number placed (0: the pack is not restored here).</summary>
    static int Regaly(Vector3 a, Vector3 e, Vector3 doSali, float wys)
    {
        if (!BraxMiastoAssety.Jest(R.Biblioteka)) return 0;
        var src = BraxMiastoAssety.Model(R.Biblioteka, "bar_polki_butelki_windupbird"); if (!src) return 0;
        try
        {
            var tmp = (GameObject)UnityEngine.Object.Instantiate(src); tmp.transform.position = Vector3.zero; tmp.transform.rotation = src.transform.localRotation;
            float maxB = 0f; int ile = 0;
            foreach (var t in tmp.GetComponentsInChildren<Transform>(true))
                if (t != tmp.transform && (t.name.StartsWith("Object") || t.name.StartsWith("Box"))) { float h = BraxMiastoAssety.Granice(t.gameObject).size.y; if (h > 1e-4f) { maxB = Mathf.Max(maxB, h); ile++; } }
            var b0 = BraxMiastoAssety.Granice(tmp); UnityEngine.Object.DestroyImmediate(tmp);
            if (b0.size.y < 1e-4f) return 0;
            if (ile < 3) maxB = b0.size.y * .2f;
            float s = Mathf.Min(.33f * K / maxB, wys * K / b0.size.y);
            bool longX = b0.size.x >= b0.size.z; float yawD = Mathf.Atan2(doSali.x, doSali.z) * Mathf.Rad2Deg, yaw = longX ? yawD : yawD - 270f;
            float wr = Mathf.Max(b0.size.x, b0.size.z) * s / K, L = (e - a).magnitude;
            int n = Mathf.Clamp(Mathf.FloorToInt((L + .1f) / (wr + .1f)), 1, 12);
            for (int i = 0; i < n; i++)
            {
                var o = (GameObject)UnityEngine.Object.Instantiate(src, korzen, false);
                o.name = "PULS bar | regał z butelkami " + (i + 1) + " | bar_polki_butelki_windupbird (biblioteka właściciela, CC BY)";
                o.transform.position = Vector3.zero; o.transform.rotation = korzen.rotation * Quaternion.Euler(0f, yaw, 0f) * src.transform.localRotation;
                o.transform.localScale = src.transform.localScale * s;
                var bb = BraxMiastoAssety.Granice(o); var t = korzen.TransformPoint(Vector3.Lerp(a, e, (i + .5f) / n) * K);
                // its feet on the cabinet, its back on the wall line (the side away from the room)
                float bx = Mathf.Abs(doSali.x) > .5f ? (doSali.x > 0f ? bb.min.x : bb.max.x) : bb.center.x;
                float bz = Mathf.Abs(doSali.z) > .5f ? (doSali.z > 0f ? bb.min.z : bb.max.z) : bb.center.z;
                o.transform.position += new Vector3(t.x - bx, t.y - bb.min.y, t.z - bz);
                BraxMiastoAssety.Przygotuj(o, true, true); RegalyWlasciciela++;
            }
            return n;
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI PULS_REGAL_BAR: " + ex.Message); return 0; }
    }

    /// <summary>The forecourt of his board: the region's own palms (the owner's library miasto_palmy, as on the salon's
    /// forecourt and the villas' lawns) in the planted beds before the front and along the west walk, and a flag either
    /// side of the carpet - a steel mast 10 m, a violet banner with the white pulse line.</summary>
    static void Zielen(Transform g, BraxChampionsMeshBatch b)
    {
        float cx = PX((DoorX0 + DoorX1) * .5f), yl = FFL0 + .31f;
        foreach (float dx in new[] { -24f, 24f })                                       // (16:48: clear of the sign - they stood before its letters)
        {
            var p = new Vector3(cx + dx, FFL0, Z0 + 7.5f);
            b.Cylinder(stal, p, .07f, 10f, 12); W.Kolizja((p + Vector3.up * 1.2f) * K, new Vector3(.3f, 2.4f, .3f) * K, Quaternion.identity);
            b.BoxMinMax(czolo, p.x + .09f, p.x + 1.39f, FFL0 + 5.2f, FFL0 + 9.8f, p.z - .012f, p.z + .012f);
            foreach (float zs in new[] { -.03f, .03f })
                for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
                {
                    var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
                    b.Tube(ledBialy, new Vector3(p.x + .74f + h0 * .45f, FFL0 + 9.4f - t0 * 3.8f, p.z + zs), new Vector3(p.x + .74f + h1 * .45f, FFL0 + 9.4f - t1 * 3.8f, p.z + zs), .018f, 5);
                }
            Flag++;
        }
        // (17:03, his picture of the entrance) gold rope posts either side of the carpet, a red rope between them - made as
        // R1's NOVA makes its own, from the kit; four black planters by the doors for the palms below
        foreach (float sx in new[] { 18.25f, 21.75f })
        {
            Vector3? poprz = null;
            foreach (float sz in new[] { -1.3f, -3.1f, -4.9f })
            {
                var sp = P(sx, .012f, sz);
                b.Cylinder(zloto, sp, .16f, .03f, 16); b.Cylinder(zloto, sp, .028f, .92f, 10); b.Cylinder(zloto, sp + Vector3.up * .92f, .05f, .07f, 12);
                W.Kolizja((sp + Vector3.up * .5f) * K, new Vector3(.2f, 1f, .2f) * K, Quaternion.identity);
                if (poprz.HasValue) b.Tube(dywan, poprz.Value + Vector3.up * .88f, sp + Vector3.up * .88f, .022f, 6, 8, .22f);
                poprz = sp; Slupkow++;
            }
        }
        var donice = new[] { P(15.1f, 0f, -1.7f), P(24.9f, 0f, -1.7f), P(11.6f, 0f, -1.7f), P(28.4f, 0f, -1.7f) };
        foreach (var dn in donice)
        {
            b.BoxMinMax(czern, dn.x - .65f, dn.x + .65f, dn.y, dn.y + 1.1f, dn.z - .65f, dn.z + .65f);
            b.BoxMinMax(ledCieply, dn.x - .5f, dn.x + .5f, dn.y + .02f, dn.y + .05f, dn.z - .67f, dn.z - .65f);
            W.KolizjaMM((dn.x - .65f) * K, (dn.x + .65f) * K, dn.y * K, (dn.y + 1.1f) * K, (dn.z - .65f) * K, (dn.z + .65f) * K);
        }
        var palm = BraxMiastoAssety.Model("miasto_palmy", "palma");
        if (!palm) { BraxBuildQuality.Warn("DO POPRAWKI PULS_PALMY: miasto_palmy/palma"); return; }
        foreach (var dn in donice)
        {
            // a palm in its planter: the region's palm brought to 3.6 m (a potted palm, not a street tree)
            var world = (dn + Vector3.up * 1.05f) * K;
            var o = BraxChampionsModel.Postaw(g, palm, "PULS | palma w donicy przy wejściu", world, (dn.x * 53f) % 360f, 1f, false, true);
            if (!o) continue;
            o.transform.localScale = Vector3.one; float hb = BraxMiastoAssety.Granice(o).size.y;
            if (hb > 1e-3f) o.transform.localScale = Vector3.one * (3.6f * K / hb);
            BraxMiastoAssety.LodyZWezlow(o, new[] { .25f, .08f, .012f });
            Palm++;
        }
        var miejsca = new List<Vector3>();
        foreach (float dx in new[] { 13f, 21f, 29f }) { miejsca.Add(new Vector3(cx - dx - 2f, yl, Z0 + 3.5f)); miejsca.Add(new Vector3(cx + dx + 2f, yl, Z0 + 3.5f)); }
        for (float z = BZ0 + 8f; z < BZ0 + PD * Skala - 4f; z += 14f) miejsca.Add(new Vector3(X0 + 2.2f, yl, z));
        for (float z = Z0 + 14f; z < Z1 - 8f; z += 11f) miejsca.Add(new Vector3(X1 - 3.9f, Y + .31f, z));             // the car park's bed
        foreach (var s in miejsca)
        {
            var world = s * K;
            var o = BraxChampionsModel.Postaw(g, palm, "PULS | palma przed frontem", world, (s.x * 31f + s.z * 7f + 3600f) % 360f, 1f, false, true);
            if (!o) continue;
            o.transform.localScale = Vector3.one;
            BraxMiastoAssety.LodyZWezlow(o, new[] { .25f, .08f, .012f });
            BraxChampionsPalmTrunk.OnSpot(o, world);
            Palm++;
        }
    }

    /// <summary>One beam: a see-through cone from the truss (radius 0.11 m) to its pool on the floor (radius r), 20 sides,
    /// and the pool itself 14 mm over the floor's finish (never in its plane).</summary>
    static void Snop(BraxChampionsMeshBatch b, int barwa, Vector3 skad, Vector3 dokad, float r)
    {
        const int n = 20; var d = (dokad - skad).normalized; var u = Vector3.Cross(d, Vector3.right).normalized; var v = Vector3.Cross(d, u);
        for (int i = 0; i < n; i++)
        {
            float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
            Vector3 k0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), k1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
            // the cone's foot on the floor's plane, so its rim is the pool's rim
            Vector3 f0 = dokad + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r, f1 = dokad + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
            b.Quad(snop[barwa], skad + k0 * .11f, skad + k1 * .11f, f1, f0);
            // the pool: a soft glow to the cone's rim, its bright heart 6 mm higher (no two faces in one plane)
            b.Triangle(poswiata[barwa], dokad, f1, f0);
            var up = Vector3.up * .006f; b.Triangle(plama[barwa], dokad + up, Vector3.Lerp(dokad, f1, .5f) + up, Vector3.Lerp(dokad, f0, .5f) + up);
        }
        Snopow++;
    }

    static void Snopy(BraxChampionsMeshBatch b)
    {
        float yr = RoofB - FFL0 - 2.6f, yf = .014f; var c = P(20f, yr - .2f, 16.5f);
        // eight from the ring, crossing over the floor's middle (the board), and one straight down its centre
        for (int i = 0; i < 8; i++)
        {
            float a = (i + .5f) * Mathf.PI / 4f, at = a + Mathf.PI * (i % 2 == 0 ? .78f : 1.22f), rt = (i % 2 == 0 ? 5.5f : 9.5f);
            var skad = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 5.5f * Skala;
            var dokad = new Vector3(c.x + Mathf.Cos(at) * rt, FFL0 + yf, c.z + Mathf.Sin(at) * rt * .8f);
            Snop(b, i % 3, skad, dokad, 2.4f);
        }
        // six from the stage's truss, fanned out over the floor before the stage
        for (int i = 0; i < 6; i++)
        {
            float t = (i + .5f) / 6f, x = Mathf.Lerp(StageX0 + 1.2f, StageX1 - 1.2f, t);
            Snop(b, (i + 1) % 3, P(x, yr - .2f, StageZ0 + .3f), P(Mathf.Lerp(9.5f, 30.5f, t), yf, 21.5f - Mathf.Abs(t - .5f) * 5f), 2.1f);
        }
    }

    /// <summary>A real model of the game's NOVA club (Assets/Source/Claude/Nova, CC BY 4.0, credited there) set on p (nominal
    /// metres), scaled to `szer` wide; without it a build warning, nothing faked in its place.</summary>
    static void Nova(string plik, string nazwa, Vector3 p, float yaw, float szer)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Source/Claude/Nova/" + plik);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI PULS_NOVA_BRAK: " + plik); return; }
        var o = BraxChampionsModel.Postaw(korzen, src, nazwa, p * K, yaw, 1f, true, false); if (!o) return;
        var b0 = BraxMiastoAssety.Granice(o); float wr = Mathf.Max(b0.size.x, b0.size.z);
        if (wr > 1e-4f) o.transform.localScale *= szer * K / wr;
        var b1 = BraxMiastoAssety.Granice(o); var t = p * K;
        o.transform.position += new Vector3(t.x - b1.center.x, t.y - b1.min.y, t.z - b1.center.z);
        Nowa++;
    }

    /// <summary>The outside of his board beyond the front (owner 1.12 16:27 "gdzie zdjęcia z zewnątrz"): the pulse line in
    /// magenta neon on both side walls, the rear's deliveries (two roller shutters under warm lines, the word DOSTAWY, a wall
    /// light on every rear pier), a planted bed with palms along the car park's street side.</summary>
    static void Zewnatrz2(BraxChampionsMeshBatch b)
    {
        float H = RoofT - FFL0; const float d = .12f;
        // (16:48 "nie ma tam wykończenia") the finish of a built house: a black metal coping standing out over every wall's
        // head, two string courses of the cream stone round the whole building, a dark stone base block under every pier
        float o = d + .28f;
        B(b, czern, -o, PW + o, H - .04f, H + .2f, -o, -d); B(b, czern, -o, PW + o, H - .04f, H + .2f, PD + d, PD + o);
        B(b, czern, -o, -d, H - .04f, H + .2f, -d, PD + d); B(b, czern, PW + d, PW + o, H - .04f, H + .2f, -d, PD + d);
        B(b, czern, 8.8f, 31.2f, H + .96f, H + 1.2f, -d - .7f, -d - .5f);                // the centre block's own, over its sign
        foreach (float yg in new[] { DoorH + 2.1f, H - 1.25f })
        {
            B(b, pilaster, -d - .06f, 9f, yg, yg + .22f, -d - .06f, -d); B(b, pilaster, 31f, PW + d + .06f, yg, yg + .22f, -d - .06f, -d);
            B(b, pilaster, -d - .06f, -d, yg, yg + .22f, -d, PD + d); B(b, pilaster, PW + d, PW + d + .06f, yg, yg + .22f, -d, PD + d);
            B(b, pilaster, -d - .06f, PW + d + .06f, yg, yg + .22f, PD + d, PD + d + .06f);
        }
        foreach (var (px, sz) in new[] { (0f, 1f), (6f, 3f), (31f, 3f), (39f, 1f) }) B(b, kamien, px - .06f, px + sz + .06f, 0f, .9f, -d - .45f, -d);
        foreach (float px in new[] { 9f, 30f }) B(b, kamien, px - .06f, px + 1.06f, 0f, .9f, -d - .95f, -d - .5f);
        // (owner 1.12 16:54 "tam i tak nic nie ma, nadal nic nie ma. Działaj") THE BOARD'S STEPPED BODY: over the centre
        // block a second, set-back attic with its own coping and violet line; the centre's corner piers rise over it as
        // two towers with stepped heads; the wings get a set-back upper band, so the roof line steps in three
        B(b, kamien, 10.2f, 29.8f, H + 1.2f, H + 3.2f, -d - .1f, 1.6f); B(b, czern, 10f, 30f, H + 3.2f, H + 3.42f, -d - .3f, 1.8f);
        Led(b, ledFiolet, 10.2f, H + 3.1f, -d - .12f, 29.8f, H + 3.1f, -d - .12f);
        foreach (float px in new[] { 9f, 30f })
        {
            B(b, pilaster, px, px + 1f, H + 1f, H + 4.2f, -d - .85f, -d - .5f); B(b, pilaster, px - .08f, px + 1.08f, H + 4.2f, H + 4.5f, -d - .93f, -d - .42f);
            B(b, pilaster, px + .15f, px + .85f, H + 4.5f, H + 4.9f, -d - .8f, -d - .55f); B(b, ledZloty, px + .42f, px + .58f, H + 1.2f, H + 4f, -d - .87f, -d - .85f);
        }
        foreach (var (xa, xb) in new[] { (.6f, 8.4f), (31.6f, 39.4f) })
        {
            B(b, cegla, xa, xb, H + .2f, H + 1.1f, .5f, 1.1f); B(b, czern, xa - .15f, xb + .15f, H + 1.1f, H + 1.28f, .35f, 1.25f);
            Led(b, ledFiolet, xa, H + 1.02f, .48f, xb, H + 1.02f, .48f);
        }
        // light on the paving: warm under the canopy's coffers and at every front pier's foot, violet before the recesses
        void Plama(Material m, float x, float z, float rx, float rz)
        {
            var c = P(x, .016f, z);
            for (int i = 0; i < 18; i++)
            {
                float a0 = i * Mathf.PI / 9f, a1 = (i + 1) * Mathf.PI / 9f;
                b.Triangle(m, c, c + new Vector3(Mathf.Cos(a1) * rx, 0f, Mathf.Sin(a1) * rz), c + new Vector3(Mathf.Cos(a0) * rx, 0f, Mathf.Sin(a0) * rz));
            }
        }
        for (float x = 14.6f; x <= 25.5f; x += 2.25f) Plama(plamaCiepla, x + .05f, -2.6f, 1.6f, 2.6f);
        foreach (float px in new[] { .5f, 6.8f, 8.2f, 31.8f, 33.2f, 39.5f }) Plama(plamaCiepla, px, -d - 1.2f, 1.3f, 1.5f);
        foreach (float rx in new[] { 3.5f, 36.5f }) Plama(plamaFiolet, rx, -d - 1.8f, 3.6f, 2.4f);
        // the car park's lamps: a black steel post 6 m with an arm and a lit head, along its west edge and its bed
        foreach (var (lx, kier) in new[] { (BX0 + PW * Skala + 7.2f, 1f), (X1 - 6.9f, -1f) })
            for (float z = Z0 + 16f; z < Z1 - 8f; z += 16f)
            {
                b.BoxMinMax(czern, lx - .07f, lx + .07f, Y, Y + 6f, z - .07f, z + .07f);
                b.BoxMinMax(czern, Mathf.Min(lx, lx + kier * 1.5f), Mathf.Max(lx, lx + kier * 1.5f), Y + 5.9f, Y + 6f, z - .06f, z + .06f);
                b.BoxMinMax(ledZloty, Mathf.Min(lx + kier * .6f, lx + kier * 1.5f), Mathf.Max(lx + kier * .6f, lx + kier * 1.5f), Y + 5.86f, Y + 5.9f, z - .1f, z + .1f);
                W.Kolizja(new Vector3(lx, Y + 1.2f, z) * K, new Vector3(.3f, 2.4f, .3f) * K, Quaternion.identity); Latarni++;
            }
        // the sides' neon pulse (the board's side view): over the bay Z 12..18, standing proud of the pier line
        foreach (bool prawa in new[] { false, true })
        {
            float x = prawa ? PW + d + .5f : -d - .5f;
            for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
            {
                var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
                b.Tube(ledMagenta, P(x, H - 5.5f + h0 * 2.4f, 12.3f + t0 * 5.4f), P(x, H - 5.5f + h1 * 2.4f, 12.3f + t1 * 5.4f), .07f, 6);
            }
            foreach (float z in new[] { 12.3f, 17.7f }) b.Tube(czern, P(x, H - 5.5f, z), P(prawa ? PW + d : -d, H - 5.5f, z), .025f, 5);   // its two stand-offs
        }
        // the rear: roller shutters 3.9 x 3.6 m in black frames in two bays, a warm line over each, DOSTAWY over the first
        float zb = PD + d;
        foreach (float x in new[] { 14.7f, 22.7f })
        {
            B(b, czern, x - .12f, x + 2.72f, 0f, 3.78f, zb, zb + .17f); B(b, roleta, x, x + 2.6f, .02f, 3.6f, zb + .17f, zb + .2f);
            B(b, ledZloty, x, x + 2.6f, 3.84f, 3.9f, zb, zb + .12f);
            W.KolizjaMM(PX(x - .12f) * K, PX(x + 2.72f) * K, FFL0 * K, (FFL0 + 3.78f) * K, PZ(zb) * K, PZ(zb + .2f) * K);
        }
        BraxChampionsLetters3D.Text(b, ledZloty, czern, "DOSTAWY", P(16f, 4.25f, zb + .2f), 0f, .42f, .04f, .14f, 0f);
        for (float x = 4f; x < PW - 2f; x += 8f)
        {
            float zf = zb + .3f;                                                         // the rear piers' face
            B(b, czern, x - .12f, x + .12f, 2.98f, 3.42f, zf, zf + .12f);
            B(b, ledZloty, x - .09f, x + .09f, 3.42f, 3.435f, zf + .02f, zf + .1f); B(b, ledZloty, x - .09f, x + .09f, 2.965f, 2.98f, zf + .02f, zf + .1f);
            foreach (var (y0, y1) in new[] { (3.5f, 6.4f), (.6f, 2.9f) }) B(b, ledZloty, x - .04f, x + .04f, y0, y1, zf + .001f, zf + .004f);
        }
        // the car park's street side: a planted bed in a granite kerb (its palms: Zielen)
        float bx0 = X1 - 6.4f, bx1 = X1 - 1.4f, bz0 = Z0 + 9f, bz1 = Z1 - 5f;
        KW(b, kraweznik, bx0, bx1, Y, Y + .3f, bz0, bz1);
        b.BoxMinMax(trawa, bx0 + .12f, bx1 - .12f, Y + .3f, Y + .31f, bz0 + .12f, bz1 - .12f);
    }

    /// <summary>The game's loudspeaker (the design of BraxClaudeGlosniki, the osiedle's and R1's: a black cabinet 0.34 x 0.54
    /// x 0.30 m with a grille, a woofer and a tweeter cone and a logo strip) in this region's own mesh and materials, `s`
    /// times its size, its centre at p (nominal metres), its front towards yaw.</summary>
    static void Glosnik(BraxChampionsMeshBatch b, Vector3 p, float yaw, float s)
    {
        var r = Quaternion.Euler(0f, yaw, 0f); var przod = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
        b.Box(czern, p, new Vector3(.34f, .54f, .30f) * s, r);
        b.Box(siatka, p + r * new Vector3(0f, 0f, .152f) * s, new Vector3(.31f, .51f, .008f) * s, r);
        b.Cylinder(membrana, p + r * new Vector3(0f, -.085f, .156f) * s, .105f * s, .006f * s, 20, przod);
        b.Cylinder(membrana, p + r * new Vector3(0f, .15f, .156f) * s, .04f * s, .006f * s, 14, przod);
        b.Box(stal, p + r * new Vector3(0f, .245f, .158f) * s, new Vector3(.12f, .012f, .004f) * s, r);
        Glosnikow++;
    }

    /// <summary>One of the owner's pictures for PULS (his encrypted pack braxhorn-mistrzowie-puls-grafiki-20261201, staged
    /// by install_owner_media.py), lit from behind like a printed light box; null where the pack is not restored.</summary>
    public const string GrafikiFolder = "Assets/Source/Mistrzowie/PulsWlasciciel/grafiki/";
    static readonly Dictionary<string, Material> obrazy = new Dictionary<string, Material>();
    static Material Obraz(string plik)
    {
        if (obrazy.TryGetValue(plik, out var gotowy) && gotowy) return gotowy;
        string path = GrafikiFolder + plik + ".png";
        if (!File.Exists(path)) return null;
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti)
        {
            bool dirty = false;
            if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; dirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
            if (ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
            if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!tex) return null;
        var m = BraxChampionsHarbour.Surface("puls_obraz_" + plik, new Color(.06f, .06f, .065f), .2f, 0f, new Color(.95f, .95f, .97f));
        m.SetTexture("_MainTex", tex); m.SetTexture("_EmissionMap", tex); m.SetFloat("_SunIntensity", 0f); EditorUtility.SetDirty(m);
        obrazy[plik] = m;
        return m;
    }

    static void Butelka(Vector3 p, int i)
    { if (R.Postaw(korzen, R.Butelka(i), "PULS bar | butelka", p, 37f * i)) Butelek++; }

    static void Wykonczenie(BraxChampionsMeshBatch b)
    {
        float H = RoofB - FFL0;
        // the galleries' fronts towards the hall (the board: a band of stone washed violet, an LED line over and under
        // it): the two side galleries and the link, 0.9 m, 30 mm proud of the slabs' edges
        for (int p = 1; p <= 2; p++)
        {
            float y = Levels[p] - FFL0, ze = p == 2 ? PD - Wall : StageZ0;
            foreach (bool prawa in new[] { false, true })
            {
                float x0 = prawa ? VoidX1 - .03f : VoidX0, xl = prawa ? VoidX1 - .045f : VoidX0 + .03f;
                B(b, czoloK, x0, x0 + .03f, y - .9f, y - .02f, VoidZ0, ze);
                foreach (float yl in new[] { y - .88f, y - .08f }) B(b, ledFiolet, xl, xl + .015f, yl, yl + .04f, VoidZ0, ze);
            }
            B(b, czoloK, VoidX0 + .03f, VoidX1 - .03f, y - .9f, y - .02f, VoidZ0, VoidZ0 + .03f);
            foreach (float yl in new[] { y - .88f, y - .08f }) B(b, ledFiolet, VoidX0 + .045f, VoidX1 - .045f, yl, yl + .04f, VoidZ0 + .03f, VoidZ0 + .045f);
            // under each gallery: a warm cove line along the outer wall and a violet one behind the front
            float yc = y - Slab;
            foreach (bool prawa in new[] { false, true })
            {
                float M(float x) => prawa ? PW - x : x;
                void Bm(Material m, float xa, float xb, float ya, float yb, float za, float zb) => B(b, m, Mathf.Min(M(xa), M(xb)), Mathf.Max(M(xa), M(xb)), ya, yb, za, zb);
                Bm(ledCieply, Wall + .02f, Wall + .06f, yc - .03f, yc, 8.2f, 24.8f);
                Bm(ledFiolet, 7.3f, 7.34f, yc - .03f, yc, 8.4f, 24.6f);
            }
        }
        // the piers: the warm wall light of the ground floor again at each gallery (the board), a violet line up both of
        // each pier's sides by its front edge
        foreach (bool prawa in new[] { false, true })
            for (float z = 8f; z <= 24.1f; z += 4f)
            {
                float xf = prawa ? VoidX1 - .03f : VoidX0, xe = prawa ? VoidX1 + .05f : VoidX0 - .09f;
                for (int p = 1; p <= 2; p++) KinkietSali(b, prawa, Levels[p] - FFL0 + 1.9f, z);
                foreach (float s in new[] { -1f, 1f }) B(b, ledFiolet, xe, xe + .04f, .1f, H - .1f, z + s * .25f + (s < 0f ? -.012f : 0f), z + s * .25f + (s < 0f ? 0f : .012f));
            }
        // the slatted walls behind the booths (the board's lamellas): black slats 80 mm every 130 mm before a warm glow -
        // the ground floor's booths (Z 13.2..20.8) and the galleries' boxes (Z 8.4..24.9)
        for (int p = 0; p <= 2; p++)
        {
            if (p == 0) continue;                                                        // (17:10: the ground floor's wall is the long bar's)
            float y = Levels[p] - FFL0, z0 = p == 0 ? 13.2f : 8.4f, z1 = p == 0 ? 20.8f : 24.9f, ya = y + 1.05f, yb = y + (p == 0 ? 4.8f : 4.3f);
            foreach (bool prawa in new[] { false, true })
            {
                float M(float x) => prawa ? PW - x : x;
                void Bm(Material m, float xa, float xb, float za, float zb) => B(b, m, Mathf.Min(M(xa), M(xb)), Mathf.Max(M(xa), M(xb)), ya, yb, za, zb);
                Bm(lamelaTlo, Wall, Wall + .015f, z0, z1);
                B(b, ledCieply, Mathf.Min(M(Wall + .02f), M(Wall + .1f)), Mathf.Max(M(Wall + .02f), M(Wall + .1f)), yb, yb + .04f, z0, z1);   // a warm cove over the slats
                for (float z = z0; z < z1 - .07f; z += .13f) { Bm(czern, Wall + .015f, Wall + .07f, z, z + .08f); Lamel++; }
                Bm(czern, Wall, Wall + .08f, z0 - .04f, z0); Bm(czern, Wall, Wall + .08f, z1, z1 + .04f);
            }
        }
        // the dance floor's lit edge (a violet line flush in the stone, round the floor) and the stage's wall: violet LED
        // bars either side of the screen, over the backstage door's height
        foreach (var (xa, xb, za, zb) in new[] { (8.3f, 31.7f, 8.3f, 8.36f), (8.3f, 31.7f, 24.64f, 24.7f), (8.3f, 8.36f, 8.36f, 24.64f), (31.64f, 31.7f, 8.36f, 24.64f) })
            B(b, ledFiolet, xa, xb, .006f, .014f, za, zb);
        // (the LED bars beside the screen made way for his mural, which is the whole wall)
        // plants in their pots (Poly Haven; the model is heavy, so only the two at the hall's opening - a light version first)
        foreach (float x in new[] { 13.55f, 26.45f })
            if (R.Postaw(korzen, R.RoslinaNiska, "PULS | roślina przy wejściu na salę", P(x, 0f, 7.6f), x * 31f, true)) Roslin++;
    }

    // a box truss 0.3 m (four chords, verticals and diagonals each panel) along the points pt(0..n)
    static void Krata(BraxChampionsMeshBatch b, int n, Func<int, Vector3> pt, bool zamknieta)
    {
        const float s = .15f;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = pt(i), e = pt(i + 1);
            var dir = (e - a).normalized; var bok = Vector3.Cross(Vector3.up, dir).normalized * s; var up = Vector3.up * s;
            foreach (var o in new[] { bok + up, bok - up, -bok + up, -bok - up }) b.Tube(czern, a + o, e + o, .022f, 4);
            b.Tube(czern, a + bok + up, e + bok - up, .012f, 3); b.Tube(czern, a - bok + up, e - bok - up, .012f, 3);
            b.Tube(czern, a + bok + up, e - bok + up, .012f, 3); b.Tube(czern, a + bok - up, a - bok - up, .012f, 3);
            b.Tube(czern, a + bok + up, a + bok - up, .012f, 3); b.Tube(czern, a - bok + up, a - bok - up, .012f, 3); b.Tube(czern, a + bok + up, a - bok + up, .012f, 3);
        }
    }

    // ================================================================ the light
    static void Swiatla()
    {
        var fiolet = new Color(.72f, .30f, 1f); var magenta = new Color(1f, .30f, .85f);
        var punkty = new List<(Vector3 p, Color c, float moc, float zasieg)>
        {
            (P(20f, 11f, 16.5f), fiolet, 1.5f, 20f), (P(14f, 7f, 12f), magenta, 1.1f, 14f), (P(26f, 7f, 12f), fiolet, 1.1f, 14f),
            (P(14f, 7f, 21f), fiolet, 1.1f, 14f), (P(26f, 7f, 21f), magenta, 1.1f, 14f), (P(20f, 5.2f, 26.5f), magenta, 1.3f, 12f),
            (P(20f, 3.2f, 3.5f), new Color(1f, .9f, .8f), 1.0f, 10f), (P(4f, 3.2f, 10.5f), fiolet, .9f, 9f), (P(36f, 3.2f, 10.5f), fiolet, .9f, 9f),
            (P(20f, 4.4f, -2.5f), new Color(1f, .9f, .78f), 1.0f, 10f),
            (P(4f, 3.4f, 17f), new Color(1f, .86f, .72f), .9f, 9f), (P(36f, 3.4f, 17f), new Color(1f, .86f, .72f), .9f, 9f),   // (step 2) the booths under the galleries
        };
        foreach (int p in new[] { 1, 2 })
            foreach (float x in new[] { 4f, 36f }) punkty.Add((P(x, Levels[p] - FFL0 + 3f, 20f), p == 1 ? fiolet : magenta, 1.0f, 14f));
        var parkietu = new List<Light>(); int nr = 0;
        foreach (var (p, c, moc, zasieg) in punkty)
        {
            var l = W.Lampa("PULS | światło", p * K, moc, zasieg * Skala * K, c); Lampy++;
            if (nr++ < 6 && l) parkietu.Add(l);                                         // the six over the floor: their colour changes on the beat
        }
        // (owner 1.12 16:57: "światełka, kula, lasery ... takie same jak miasto R1. Tak samo mają mrugać") R1's light show on
        // this hall's truss ring: the ball under its middle, four lasers and six moving heads round it - BraxChampionsPulsEfekty
        float yr = RoofB - FFL0 - 2.6f, rr = 5.5f * Skala; var srodek = P(20f, yr, 16.5f);
        Vector3 NaPierscieniu(float stopnie, float dy) => srodek + new Vector3(Mathf.Cos(stopnie * Mathf.Deg2Rad) * rr, dy, Mathf.Sin(stopnie * Mathf.Deg2Rad) * rr);
        var lasery = new[] { NaPierscieniu(45f, -.25f), NaPierscieniu(135f, -.25f), NaPierscieniu(225f, -.25f), NaPierscieniu(315f, -.25f) };
        var glowice = new[] { NaPierscieniu(0f, -.25f), NaPierscieniu(70f, -.25f), NaPierscieniu(110f, -.25f), NaPierscieniu(180f, -.25f), NaPierscieniu(250f, -.25f), NaPierscieniu(290f, -.25f) };
        Vector3 smin = new Vector3(PX(Wall), FFL0, PZ(Wall)) * K, smax = new Vector3(PX(PW - Wall), RoofB, PZ(StageZ1)) * K; var sala = new Bounds((smin + smax) * .5f, smax - smin);
        BraxChampionsPulsEfekty.Zbuduj(korzen, (srodek + Vector3.down * 1.5f) * K, 1.7f * K, sala, lasery.Select(v => v * K).ToArray(), glowice.Select(v => v * K).ToArray(),
                                       P(20f, .8f, 16.5f) * K, czern, parkietu.ToArray(), K);
    }
}
