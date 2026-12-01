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
    public const float DoorX0 = 17f, DoorX1 = 23f, DoorH = 4.4f;                     // (18:20, the board: tall glass doors under a transom)
    public const float BalH = 1.2f, BalBay = 1.5f / Skala;                                    // the balustrade: its height, a bay at most this long
    public static readonly float[] Levels = { FFL0, F1, F2 };
    public static readonly int[] Risers = { 30, 28 };                                 // S1 / S2, per storey (plan 04)
    public const float Tread = .30f / Skala, FlightW = 1.5f, StairZ = 1.9f, WellX0 = 2.2f, WellX1 = 5.3f, WellZ1 = 6.9f;

    public static int Trojkaty, Kolizje, Lampy, Miejsc, Loz, Przesel, Lamel, Hokerow, RegalyWlasciciela, Butelek, Roslin, Palm, Flag, Snopow, Sof, Nowa;
    static Material kamien, cegla, pilaster, beton, czern, stal, zloto, posadzka, parkiet, sciana, sufit, welur, dywan, blat, ledFiolet, ledMagenta,
                    ledBialy, ledCieply, panelFiolet, ekran, asfalt, chodnik, kraweznik, trawa, granit, farba, dach, czolo, lamelaTlo, dywanW, roleta, plac;
    static Material[] snop, plama, poswiata;
    static Material czoloK, marmurBar, plamaCiepla, plamaFiolet, drewno, polkaTlo, obudowa, guma, stozek, kopulka;
    static Material[] szklo;
    static Material fuga, szkloDrzwi, szkloBal;
    static Material ledZloty;
    public static int Latarni, Glosnikow, Slupkow, Flaszek, Drzwi_, Kinkietow, Zeber;
    static readonly Vector3 MeanCartago03 = new Vector3(95, 91, 83);
    // the mean colours of the two woods of the owner's list (their 1K colour maps, sRGB)
    static readonly Vector3 MeanSandstone08 = new Vector3(165, 146, 116), MeanRockWall16 = new Vector3(48, 43, 36);
    static readonly Vector3 MeanWisnia = new Vector3(47, 28, 15), MeanLen = new Vector3(145, 171, 205);
    static Transform korzen;

    static void Materialy()
    {
        // outside (plan 04 "grafitowy kamień / cegła klinkierowa", "pionowe panele z betonu architektonicznego"; the board:
        // light stone piers) - every surface a scan
        // (owner 1.12 16:48, of the six pictures: "stanowczo nie. Z zewnątrz ... nie ma tam wykończenia, jakieś szare
        // słupy") THE STONE OF HIS BOARD: the body in dark coursed stone blocks, the piers in cream ashlar - real masonry
        // scans the region already has, instead of near-black tiles and grey tile strips
        // (owner 1.12 17:53 "czarny marmur"; 17:12 "żadnego szarego wykończenia") the body, the plinth, the parapets and the
        // coping stones are black marble as well - larger slabs than the piers', so the two read as two stones of one kind
        // (owner 1.12 18:20-18:22: his board "1 do 1", the piers "jak na planszy") THE BOARD'S STONES: the body dark coursed
        // stone (Rock Wall 16, his own list), the plinths black polished stone, the piers light ashlar (below)
        kamien = BraxChampionsFoundation.Fotoskan("puls_kamien", "rock_wall_16", 2.6f, new Color(.17f, .165f, .16f), MeanRockWall16);
        cegla = BraxChampionsFoundation.Fotoskan("puls_cegla", "grey_cartago_03", 4.0f, new Color(.06f, .058f, .066f), MeanCartago03);   // the black plinths
        fuga = BraxChampionsHarbour.Surface("puls_zebra_tlo", new Color(.05f, .02f, .08f), .5f, 0f, new Color(.07f, .015f, .12f));   // dark, violet only in its light       // the fluted panels' violet-lit ground
        szkloDrzwi = BraxChampionsHarbour.Surface("puls_szklo_drzwi", new Color(.16f, .10f, .22f, .38f), .05f, 0f, new Color(.10f, .03f, .18f), true);
        // (owner 1.12 17:12: "na zewnątrz te słupy szare, co to jest - żadnego szarego wykończenia, zajebista cegła ... te
        // listwy białe złote mogą być") the piers, their heads and the string courses are deep red-brown brick (the region's
        // brick cladding scan, its own colour); every line of light on the outside is gold, none white
        // (owner 1.12 17:53, of the entrance's picture: "te brązowe nie pasują, mówiłem!! Czarny marmur") THE PIERS, their heads,
        // the towers and the string courses are BLACK MARBLE - the forecourt's veined marble, near black - with the gold lines
        pilaster = BraxChampionsFoundation.Fotoskan("puls_pilaster", "sandstone_blocks_08", 3.2f, new Color(.71f, .65f, .55f), MeanSandstone08);   // the board's light ashlar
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
        // (18:20, his board 1 : 1) THE HALL'S FLOOR: dark polished stone in square tiles a metre each (Poly Haven Granite
        // Tile), its colour from the club's violet light; the walls and piers matt charcoal; the galleries' fronts grey stone
        posadzka = BraxChampionsFoundation.Fotoskan("puls_posadzka", "granite_tile", 4.2f, new Color(.13f, .13f, .14f), BraxChampionsFoundation.MeanGraniteTile);
        czoloK = BraxChampionsFoundation.Fotoskan("puls_czolo_kamien", "grey_cartago_03", 4.2f, new Color(.30f, .29f, .32f), MeanCartago03);   // the board's grey stone fronts
        marmurBar = BraxChampionsFoundation.Fotoskan("puls_marmur_bar", "grey_cartago_03", 3.6f, new Color(.26f, .25f, .30f), MeanCartago03);
        parkiet = BraxChampionsFoundation.Fotoskan("puls_parkiet", "granite_tile", 4.2f, new Color(.115f, .115f, .125f), BraxChampionsFoundation.MeanGraniteTile);
        // (owner 1.12 17:31: "podłoga mogła być chyba w innym kolorze niż ściany"; 18:13: "kto kazał ci w ogóle zmieniać
        // ściany w środku na cegłę?" - the dark wood panels put on the walls at 17:31 read as brick and were never asked
        // for: gone) THE WALLS AND PIERS INSIDE ARE BLACK MARBLE, as the outside (17:53 "czarny marmur"), in the warm light
        // of the gold wall lights - black with grey veins - while the floor stays the violet-lit marble: walls and floor
        // differ in colour, not in stone
        sciana = BraxChampionsFoundation.SourceMaterial("puls_sciana", "concrete_wall_008", 2.4f, new Color(.075f, .07f, .08f));   // matt charcoal (the board's dark walls and piers)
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
        plamaCiepla = BraxChampionsHarbour.Surface("puls_plama_ciepla", new Color(1f, .78f, .48f, .06f), .3f, 0f, new Color(.4f, .29f, .16f), true);   // fainter on the black marble (it lay there as a sand disc)
        plamaFiolet = BraxChampionsHarbour.Surface("puls_plama_fiolet", new Color(.62f, .20f, 1f, .08f), .3f, 0f, new Color(.3f, .09f, .5f), true);   // (17:53: the pools read as discs painted on the marble)
        foreach (var m in new[] { plamaCiepla, plamaFiolet }) { m.SetFloat("_SunIntensity", 0f); m.SetFloat("_AmbientIntensity", 0f); EditorUtility.SetDirty(m); }
        // the DJ console's wood (owner 16:57 "zajebistego drewna") in the hall's warm light, without the sun; the speakers'
        // grille and cones (the game's speaker design)
        drewno = BraxChampionsFoundation.Fotoskan("puls_drewno", "lacquered_cherry_wood", 1.0f, new Color(.23f, .12f, .07f), MeanWisnia);   // his "Lacquered Cherry Wood": the console, the doors
        BraxChampionsInteriorLight.Apply(drewno, 1.0f); drewno.SetFloat("_SunIntensity", 0f);
        // (owner 1.12 17:52: "te dwa małe głośniki wypierdalasz, robisz wiszące dwa duże wyżej, z bębnami widocznymi i
        // pracującymi, jak muzyka gra, i tak samo te stojące") THE SOUND SYSTEM'S FINISHES, every one a scan: the cabinets in
        // a black textured coating (the rubber scan near black: the fine grain of a PA's polyurea), the surrounds black
        // rubber, the cones woven fibre (the linen scan near black), the dust caps aluminium, the baskets black steel
        obudowa = BraxChampionsFoundation.Fotoskan("puls_kolumna", "rubberized_track", .5f, new Color(.05f, .05f, .055f), BraxChampionsFoundation.MeanRubberTrack);
        guma = BraxChampionsFoundation.Fotoskan("puls_kolumna_guma", "rubberized_track", .2f, new Color(.032f, .032f, .035f), BraxChampionsFoundation.MeanRubberTrack);
        stozek = BraxChampionsFoundation.Fotoskan("puls_membrana", "rough_linen", .22f, new Color(.06f, .06f, .066f), MeanLen);
        kopulka = BraxChampionsFoundation.LibraryMetal("puls_kopulka", new Color(.64f, .65f, .68f));
        foreach (var m in new[] { obudowa, guma, stozek }) Klub(m, .8f);
        BraxChampionsInteriorLight.Apply(kopulka, BraxChampionsInteriorLight.Walls); kopulka.SetFloat("_SunIntensity", 0f);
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
        plac = BraxChampionsFoundation.Fotoskan("puls_plac", "grey_cartago_03", 4.8f, new Color(.08f, .076f, .088f), MeanCartago03);   // (17:53: at .105 it read dark grey in daylight)
        farba = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("puls_farba", new Color(.95f, .95f, .93f), .6f, 0f));
        // a club is dim, but nothing in it is black for want of light: the interior light on everything inside
        foreach (var m in new[] { dywan, czern, stal, zloto })
            BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
        // (owner 1.12 04:26 "to na pewno nie wygląda tak, jak ma wyglądać": the hall read grey) THE CLUB'S OWN LIGHT: his
        // board's hall is lit by violet LED from above and its magenta bounce off the floor, not by a white room's light -
        // the surfaces of the hall take that as their irradiance (the shader has no GI: per material, as InteriorLight)
        Klub(parkiet, 1.15f); Klub(posadzka, 1.0f); Klub(sufit, 1.1f); Klub(blat, 1.3f); Klub(czoloK, 1.0f);
        BraxChampionsInteriorLight.Apply(marmurBar, 1.0f); marmurBar.SetFloat("_SunIntensity", 0f);          // black marble, white veins (the board's bar)
        // the black marble of the walls stands in the warm light of the gold wall lights, not in the floor's violet
        BraxChampionsInteriorLight.Apply(sciana, .75f); sciana.SetFloat("_SunIntensity", 0f);
        // the hall's carpet: its own warm light, without the sun as well
        BraxChampionsInteriorLight.Apply(dywanW, 1.0f); dywanW.SetFloat("_SunIntensity", 0f);
        Klub(welur, .85f);                                                              // plum stays plum in violet light (warm light browned it)
        foreach (var m in new[] { kamien, cegla, pilaster, beton, dach, plac }) BraxChampionsInteriorLight.Facade(m);
        foreach (var m in new[] { fuga, szkloDrzwi }) { m.SetFloat("_SunIntensity", .35f); EditorUtility.SetDirty(m); }
        // the galleries' glass balustrades (the board): clear glass, a faint violet in it
        szkloBal = BraxChampionsHarbour.Surface("puls_szklo_bal", new Color(.70f, .66f, .80f, .16f), .05f, 0f, new Color(.05f, .02f, .09f), true);
        szkloBal.SetFloat("_SunIntensity", 0f); EditorUtility.SetDirty(szkloBal);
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
        Lampy = Miejsc = Loz = Przesel = Lamel = Hokerow = RegalyWlasciciela = Butelek = Roslin = Palm = Flag = Snopow = Sof = Nowa = Latarni = Glosnikow = Slupkow = Flaszek = Drzwi_ = Kinkietow = Zeber = 0;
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
        Mur(b, sciana, true, 0f, Wall, 0f, PW, 0f, H, (PortalX0, PortalX1, Portal));     // the glazed portal (the board)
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
            // (18:20, the board) a glass panel between gold posts under a gold handrail, a violet line along its foot
            float g = .03f;                                                             // the gap to the posts
            if (wzdluzX) { B(b, szkloBal, Mathf.Min(x0, x1) + g, Mathf.Max(x0, x1) - g, .05f + y, BalH - .05f + y, z0 - .006f, z0 + .006f); B(b, ledFiolet, Mathf.Min(x0, x1) + g, Mathf.Max(x0, x1) - g, y + .012f, y + .03f, z0 - .012f, z0 + .012f); }
            else { B(b, szkloBal, x0 - .006f, x0 + .006f, .05f + y, BalH - .05f + y, Mathf.Min(z0, z1) + g, Mathf.Max(z0, z1) - g); B(b, ledFiolet, x0 - .012f, x0 + .012f, y + .012f, y + .03f, Mathf.Min(z0, z1) + g, Mathf.Max(z0, z1) - g); }
            b.Tube(zloto, P(x0, y + BalH, z0), P(x1, y + BalH, z1), .025f, 8);
            Przesel++;
        }
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n, x = Mathf.Lerp(xa, xb, t), z = Mathf.Lerp(za, zb, t);
            B(b, zloto, x - .025f, x + .025f, y, y + BalH + .02f, z - .025f, z + .025f);
        }
        b.Tube(ledFiolet, P(xa, y - .12f, za), P(xb, y - .12f, zb), .014f, 6);        // the plan's violet line: the gallery's edge
        var c = P((xa + xb) * .5f, y + BalH * .5f, (za + zb) * .5f);
        W.Kolizja(c * K, new Vector3(wzdluzX ? L * Skala : .08f, BalH, wzdluzX ? .08f : L * Skala) * K, Quaternion.identity);
    }

    // ================================================================ the elevations: HIS BOARD 1 : 1 (owner 1.12 18:20)
    /// <summary>OWNER 1.12 18:20, his board again: "tu jest wyraźnie wszystko widać, jak to ma wyglądać ... 1 do 1 ... plus
    /// moje murale"; 18:20 "każdy filar, wszystko masz przeliczenia robić - grubości, szerokości ma być idealnie"; 18:22 (the
    /// piers) "jak na planszy". Measured on the board's front (its half from the corner to the axis = 800 px = 20 plan units,
    /// 40 px a unit; heights at the same scale, 26.7 px a metre):
    ///   - outer recess A 150 px = 3.75 u, top 16.0 m; pier 155 px = 3.9 u, its cap 18.2 m; inner recess B 130 px = 3.2 u,
    ///     top 17.2 m; the centre block 730 px = 18.3 u, its top 19.8 m, standing 0.5 m proud;
    ///   - the violet triangle recesses from 4.1 m up, a dark band over each with a violet line on its top edge; the piers
    ///     light ashlar (Poly Haven Sandstone Blocks 08) on a black plinth 1.2 m, two wall lights each at 7.5 m (19 % and
    ///     73 % of the pier's width), a warm line along the cap's edge; the body dark coursed stone (Rock Wall 16);
    ///   - the entrance (his picture of 17:03): his mural "PULS CLUB" on the whole centre block, the black canopy with two
    ///     violet lines and five warm panels, two dark posts with three warm tubes each, glass doors in black frames;
    ///   - the sides (the board's side view): light stone piers between dark fluted panels lit violet at their head, a wide
    ///     stone block round each side exit with its own small canopy; the back: dark stone, warm wall lights, two shutters.</summary>
    public const float HA = 16.0f, HB = 17.2f, HP = 18.2f, HC = 19.8f, Cokol = 1.2f, Wneka0 = 4.1f, Portal = 4.8f;
    public const float RA0 = 0f, RA1 = 3.75f, FL0 = 3.75f, FL1 = 7.65f, RB0 = 7.65f, RB1 = 10.85f, CB0 = 10.85f, CB1 = 29.15f;
    public const float PortalX0 = 15.5f, PortalX1 = 24.5f;
    const float Ok = .12f;                                                              // the cladding's thickness (plan)
    // a box on one face of the building: u along it (plan), y up (m), w outward from the structure's face (plan)
    // face 0 front (u = X, out -Z), 1 left (u = Z, out -X), 2 right (u = Z, out +X), 3 back (u = X, out +Z)
    static void Bf(BraxChampionsMeshBatch b, int f, Material m, float u0, float u1, float y0, float y1, float w0, float w1, bool kol = false)
    {
        float a0 = Mathf.Min(u0, u1), a1 = Mathf.Max(u0, u1), c0 = Mathf.Min(w0, w1), c1 = Mathf.Max(w0, w1);
        void X(float x0, float x1, float z0, float z1) { if (kol) KB(b, m, x0, x1, y0, y1, z0, z1); else B(b, m, x0, x1, y0, y1, z0, z1); }
        if (f == 0) X(a0, a1, -c1, -c0); else if (f == 1) X(-c1, -c0, a0, a1); else if (f == 2) X(PW + c0, PW + c1, a0, a1); else X(a0, a1, PD + c0, PD + c1);
    }
    // a point on a face (u, y, w as Bf)
    static Vector3 Pf(int f, float u, float y, float w) => f == 0 ? P(u, y, -w) : f == 1 ? P(-w, y, u) : f == 2 ? P(PW + w, y, u) : P(u, y, PD + w);

    /// <summary>A light stone pier on a face: from the plinth to `top` (its cap 0.6 m over it, 0.08 wider and deeper), proud
    /// by `w` plan units; a black plinth under it; a warm line along the cap's top edge; wall lights at `yl` (0..2 of them,
    /// at 19 % and 73 % of the width as on the board, one in the middle on narrow piers).</summary>
    static void Filar(BraxChampionsMeshBatch b, int f, float u0, float u1, float top, float w, float yl, int lamp)
    {
        Bf(b, f, cegla, u0 - .05f, u1 + .05f, 0f, Cokol, Ok, Ok + w + .06f, true);
        Bf(b, f, pilaster, u0, u1, Cokol, top - .6f, Ok, Ok + w, true);
        Bf(b, f, pilaster, u0 - .06f, u1 + .06f, top - .6f, top, Ok, Ok + w + .06f);
        Bf(b, f, ledCieply, u0 - .06f, u1 + .06f, top - .035f, top - .005f, Ok + w + .06f, Ok + w + .075f);
        Bf(b, f, czern, u0 - .08f, u1 + .08f, top, top + .08f, Ok, Ok + w + .09f);      // a thin black coping
        if (lamp == 1) KinkietF(b, f, (u0 + u1) * .5f, yl, Ok + w);
        else if (lamp == 2) { KinkietF(b, f, Mathf.Lerp(u0, u1, .19f), yl, Ok + w); KinkietF(b, f, Mathf.Lerp(u0, u1, .73f), yl, Ok + w); }
    }
    /// <summary>The board's wall light on a stone face: a black body 0.24 x 0.44 m, light out of its top and its bottom.</summary>
    static void KinkietF(BraxChampionsMeshBatch b, int f, float u, float y, float w)
    {
        // (measured on the board: 0.36 x 0.8 m on a pier 5.85 m wide) a black body, a lit slot out of its top and bottom
        float du = .18f / Skala, dw = .18f / Skala;
        Bf(b, f, czern, u - du, u + du, y - .4f, y + .4f, w, w + dw);
        Bf(b, f, ledZloty, u - du * .8f, u + du * .8f, y + .4f, y + .42f, w + .01f, w + dw * .9f);
        Bf(b, f, ledZloty, u - du * .8f, u + du * .8f, y - .42f, y - .4f, w + .01f, w + dw * .9f);
        W.Lampa("PULS | kinkiet", Pf(f, u, y, w + .4f) * K, .9f, 9f * K, new Color(1f, .86f, .66f)); Lampy++;
    }
    /// <summary>The board's dark fluted panel (sides and back): a dark violet ground, black vertical fins every 0.25 m, a
    /// violet line along its head (its light falls down the fins), from the plinth to `top`.</summary>
    static void Zebra(BraxChampionsMeshBatch b, int f, float u0, float u1, float top)
    {
        Bf(b, f, kamien, u0, u1, 0f, Cokol, Ok, Ok + .05f);
        Bf(b, f, fuga, u0, u1, Cokol, top - .5f, Ok, Ok + .005f);
        float krok = .25f / Skala, szer = .07f / Skala;
        for (float u = u0 + krok * .5f; u < u1 - szer; u += krok) { Bf(b, f, czern, u, u + szer, Cokol, top - .5f, Ok + .005f, Ok + .07f); Zeber++; }
        Bf(b, f, kamien, u0, u1, top - .5f, top, Ok, Ok + .08f);
        Bf(b, f, ledFiolet, u0, u1, top - .04f, top - .01f, Ok + .08f, Ok + .095f);
        Bf(b, f, ledFiolet, u0, u1, top - .56f, top - .53f, Ok + .07f, Ok + .085f);
    }

    static void Elewacje(BraxChampionsMeshBatch b)
    {
        float Hroof = RoofT - FFL0;
        // ---- FRONT, symmetric about X 20 (the board's left half measured, mirrored)
        foreach (bool prawa in new[] { false, true })
        {
            float M(float x) => prawa ? PW - x : x;
            void Fb(Material m, float x0, float x1, float y0, float y1, float w0, float w1, bool kol = false) => Bf(b, 0, m, M(x0), M(x1), y0, y1, w0, w1, kol);
            // the dark stone body of the wing (behind the recesses) and its black plinth; the parapets at the recesses' heights
            Fb(kamien, RA0, RA1, 0f, HA, 0f, Ok); Fb(kamien, RB0, RB1, 0f, HB, 0f, Ok);
            Fb(cegla, RA0, RA1, 0f, Cokol, Ok, Ok + .05f); Fb(cegla, RB0, RB1, 0f, Cokol, Ok, Ok + .05f);
            // the recesses: the violet triangles from 4.1 m, a dark band over each with a violet line on its top edge
            float ra0 = Mathf.Min(M(RA0 + .15f), M(RA1 - .15f)), ra1 = Mathf.Max(M(RA0 + .15f), M(RA1 - .15f));
            float rb0 = Mathf.Min(M(RB0 + .15f), M(RB1 - .15f)), rb1 = Mathf.Max(M(RB0 + .15f), M(RB1 - .15f));
            Fasety(b, ra0, ra1, Wneka0, HA - 1.3f, -Ok); Fasety(b, rb0, rb1, Wneka0, HB - 1.3f, -Ok);
            Fb(ledFiolet, RA0, RA1, HA - .05f, HA - .01f, Ok, Ok + .02f); Fb(ledFiolet, RB0, RB1, HB - .05f, HB - .01f, Ok, Ok + .02f);
            Fb(czern, RA0 - .05f, RA1, HA, HA + .08f, 0f, Ok + .06f); Fb(czern, RB0, RB1, HB, HB + .08f, 0f, Ok + .06f);
            // the pier: light ashlar 3.9 units (5.85 m), 0.4 proud, its cap at 18.2 m, a pair of wall lights at 7.5 m
            Filar(b, 0, Mathf.Min(M(FL0), M(FL1)), Mathf.Max(M(FL0), M(FL1)), HP, .4f, 7.5f, 2);
        }
        // the centre block (0.5 m proud): dark stone, his mural over its whole face, the glazed portal cut out of its foot
        Bf(b, 0, kamien, CB0, PortalX0, 0f, HC, 0f, Ok + .35f); Bf(b, 0, kamien, PortalX1, CB1, 0f, HC, 0f, Ok + .35f);
        Bf(b, 0, kamien, PortalX0, PortalX1, Portal, HC, 0f, Ok + .35f);
        Bf(b, 0, cegla, CB0, PortalX0 - .7f, 0f, 1.0f, Ok + .35f, Ok + .4f); Bf(b, 0, cegla, PortalX1 + .7f, CB1, 0f, 1.0f, Ok + .35f, Ok + .4f);
        Bf(b, 0, czern, CB0 - .08f, CB1 + .08f, HC - .5f, HC, Ok + .35f, Ok + .75f);        // its coping, a violet line on its top edge
        Bf(b, 0, ledFiolet, CB0 - .08f, CB1 + .08f, HC - .05f, HC - .01f, Ok + .75f, Ok + .77f);
        float zs = -Ok - .35f;
        var front = Obraz("mural_front");
        if (front)
        {
            // (owner 17:03, his picture of the entrance) HIS MURAL IS THE CENTRE BLOCK'S FACE: 27.5 x 18.2 m from the plinth
            // to the coping, never stretched - its middle 86 % (16 : 9 cut to the block's 1.51 : 1), the portal cut out
            float fx0 = CB0, fx1 = CB1, fy0 = 1.0f, fy1 = HC - .5f, fz = zs - .015f;
            float A = (fx1 - fx0) * Skala / (fy1 - fy0), f = A / (16f / 9f), u0 = (1f - f) * .5f;
            void Q(float xa, float xb, float ya, float yb)
            {
                Vector2 U(float x, float y) => new Vector2(u0 + f * (x - fx0) / (fx1 - fx0), (y - fy0) / (fy1 - fy0));
                b.QuadUV(front, P(xb, yb, fz), P(xb, ya, fz), P(xa, ya, fz), P(xa, yb, fz), U(xb, yb), U(xb, ya), U(xa, ya), U(xa, yb));
            }
            Q(fx0, PortalX0, fy0, fy1); Q(PortalX1, fx1, fy0, fy1); Q(PortalX0, PortalX1, Portal, fy1);
            // the row of black wall-wash lamps under the coping (his picture)
            for (float x = 11.9f; x < 28.5f; x += 2.3f) { B(b, czern, x - .12f, x + .12f, HC - .72f, HC - .55f, zs - .55f, zs); B(b, ledZloty, x - .09f, x + .09f, HC - .74f, HC - .72f, zs - .52f, zs - .2f); }
        }
        else
        {
            float w = BraxChampionsLetters3D.Text(b, ledBialy, czern, "PULS", P(20f, 11.2f, zs), 180f, 2.4f * Skala, .16f, .14f, 0f) / Skala;
            Puls(b, 20f - w * .5f - 5.2f, 20f - w * .5f - .4f, 13f, zs - .04f, 2.4f); Puls(b, 20f + w * .5f + .4f, 20f + w * .5f + 5.2f, 13f, zs - .04f, 2.4f);
        }
        // THE PORTAL (the board: glass doors in black frames, three bays; violet light inside): the double doors X 17..23
        // stand open inwards, fixed glass either side (X 15.5..17, 23..24.5), a glass transom over all, black mullions
        float zg = -.02f;
        foreach (float mx in new[] { PortalX0, DoorX0, 19f, 21f, DoorX1, PortalX1 })
            KB(b, czern, mx - .05f, mx + .05f, 0f, Portal, zg - .06f, zg + .06f);
        B(b, czern, PortalX0, PortalX1, DoorH - .05f, DoorH + .05f, zg - .06f, zg + .06f); B(b, czern, PortalX0, PortalX1, Portal - .08f, Portal, zg - .06f, zg + .06f);
        foreach (var (x0, x1) in new[] { (PortalX0 + .05f, DoorX0 - .05f), (DoorX1 + .05f, PortalX1 - .05f) })
        {
            KB(b, szkloDrzwi, x0, x1, .02f, DoorH - .05f, zg - .006f, zg + .006f);
            B(b, czern, x0, x1, 0f, .2f, zg - .05f, zg + .05f);
        }
        B(b, szkloDrzwi, PortalX0 + .05f, PortalX1 - .05f, DoorH + .05f, Portal - .08f, zg - .006f, zg + .006f);
        foreach (var (hx, kier) in new[] { (DoorX0 + .06f, 1f), (19f - .06f, -1f), (19f + .06f, 1f), (21f - .06f, -1f), (21f + .06f, 1f), (DoorX1 - .06f, -1f) })
        {
            // a leaf of black frame and glass, open inwards along the reveal, a long gold pull
            float x0 = kier > 0 ? hx : hx - .05f;
            KB(b, czern, x0, x0 + .05f, .02f, DoorH - .08f, Wall, Wall + .92f);
            B(b, szkloDrzwi, x0 + .012f, x0 + .038f, .1f, DoorH - .16f, Wall + .06f, Wall + .86f);
            B(b, zloto, x0 + (kier > 0 ? .05f : -.03f), x0 + (kier > 0 ? .08f : 0f), .9f, 2.1f, Wall + .78f, Wall + .82f);
        }
        // the canopy: a black slab 1 m deep-faced with two violet lines, five warm panels in its soffit, 2.8 units out
        float c0 = -Ok - .35f, c1 = c0 - 2.8f, yc0 = Portal + .5f, yc1 = Portal + 1.5f;
        B(b, czern, 12.4f, 27.6f, yc0, yc1, c1, c0);
        foreach (float yl in new[] { yc0 + .25f, yc1 - .25f }) Led(b, ledFiolet, 12.4f, yl, c1 - .02f, 27.6f, yl, c1 - .02f);
        foreach (float xl in new[] { 12.38f, 27.62f }) Led(b, ledFiolet, xl, yc1 - .25f, c1, xl, yc1 - .25f, c0);
        for (int i = 0; i < 5; i++)
        {
            // a skewed warm panel (the board's soffit lights), its black frame
            float xa = 14.2f + i * 2.55f, za = c1 + .7f, zb2 = c0 - .5f; Vector3 A = P(xa, yc0 - .01f, za), Bp = P(xa + 1.7f, yc0 - .01f, za), C = P(xa + 1.4f, yc0 - .01f, zb2), D = P(xa - .3f, yc0 - .01f, zb2);
            b.Quad(ledCieply, A, Bp, C, D); b.Quad(ledCieply, D, C, Bp, A);
        }
        // its two posts at the portal's sides: dark, three warm tubes up each face
        foreach (float px in new[] { 13.7f, 25.6f })
        {
            KB(b, kamien, px, px + .7f, 0f, yc0, c0 - .45f, c0);
            for (int i = 0; i < 3; i++) { float tx = px + .2f + i * .15f; b.Tube(ledCieply, P(tx, 1.0f, c0 - .47f), P(tx, yc0 - .6f, c0 - .47f), .03f, 8); }
        }
        // ---- SIDES (the board's side view), Z 0..32 each: a stone pier, a fluted panel, ... a wide stone block round the exit
        foreach (int f in new[] { 1, 2 })
        {
            Bf(b, f, kamien, 0f, PD, 0f, HA, 0f, Ok);
            foreach (var (u0, u1) in new[] { (0f, 2.2f), (6.2f, 7.7f), (11.7f, 13.2f), (17.2f, 18.7f) }) Filar(b, f, u0, u1, HA + .6f, .35f, 5.5f, u1 - u0 > 2f ? 2 : 1);
            foreach (var (u0, u1) in new[] { (2.2f, 6.2f), (7.7f, 11.7f), (13.2f, 17.2f), (18.7f, 21.3f), (27.3f, 30f) }) Zebra(b, f, u0, u1, HA);
            Filar(b, f, 21.3f, 27.3f, HA + .6f, .35f, 5.5f, 2);                     // the wide block round the side exit (Z 23.2..24.8)
            Filar(b, f, 30f, PD, HA + .6f, .35f, 5.5f, 1);
            // the exit: cut through the block, a black door, a small black canopy with a warm line
            Bf(b, f, czern, 23.0f, 25.0f, 0f, 2.75f, Ok + .35f, Ok + .36f);
            Bf(b, f, czern, 22.8f, 25.2f, 2.8f, 3.05f, Ok + .35f, Ok + 1.1f); Bf(b, f, ledCieply, 23.0f, 25.0f, 2.78f, 2.8f, Ok + .5f, Ok + 1.05f);
        }
        // ---- BACK (the board's car park view): dark stone, warm wall lights in pairs, its coping, two roller shutters
        Bf(b, 3, kamien, 0f, PW, 0f, HA, 0f, Ok); Bf(b, 3, cegla, 0f, PW, 0f, Cokol, Ok, Ok + .05f);
        Bf(b, 3, czern, -.08f, PW + .08f, HA, HA + .08f, 0f, Ok + .06f);
        for (float x = 3f; x < PW - 2f; x += 4f) KinkietF(b, 3, x, 4.2f, Ok);
        foreach (int f in new[] { 1, 2 }) Bf(b, f, czern, -.08f, PD + .08f, HA, HA + .08f, 0f, Ok + .06f);
        // the doors through the walls themselves: the side exits' leaves (shut: emergency doors), the store's delivery door
        foreach (bool prawa in new[] { false, true }) { float x0 = prawa ? PW - Wall + .02f : .33f; KB(b, czern, x0, x0 + .05f, .02f, 2.36f, 23.2f, 24.8f); }
        KB(b, czern, 3f, 5.4f, .02f, 2.56f, PD - .2f, PD - .14f);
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
        Bx(zloto, 0f, .012f, y - .95f, y + .95f, .11f);
        Bx(ledCieply, .012f, .05f, y - .8f, y + .8f, .03f);
        Bx(czern, .012f, .058f, y + .8f, y + .88f, .045f); Bx(czern, .012f, .058f, y - .88f, y - .8f, .045f);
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
        for (int k = 0; k < odcinki.Count; k++)
        {
            var (za, zb) = odcinki[k];
            // his picture behind the bottles (17:58); the viewer looks at the left bar towards -x (his right is +z), at the
            // right one towards +x (his right is -z): the wall on his left shows the picture's left part, on his right its right
            float xq = M(Wall + .062f), zr = prawa ? za : zb, zl = prawa ? zb : za;
            float strona = odcinki.Count == 1 ? 0f : ((k == 0) != prawa ? -1f : 1f);
            if (!TloPolek(b, P(xq, y + top - .05f, zr), P(xq, y + cab + .1f, zr), P(xq, y + cab + .1f, zl), P(xq, y + top - .05f, zl), strona))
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
        for (float z = z0 + .4f; z < z1 - .25f; z += .6f) KrzesloBarowe(b, P(M(3.85f), y, z), prawa ? 90f : -90f);
    }

    /// <summary>(owner 1.12 17:58, his picture of violet and magenta light waves on black, 3 : 1: "na barze, jak masz ten
    /// obraz po środku, to za butelkami, za półkami ma być ten obraz, z prawej i z lewej strony ... twoje drewno jest
    /// zjebane") the backdrop of a wall of bottles, lit from behind, in place of the amber panel. The corners in the viewer's
    /// order (right-top, right-bottom, left-bottom, left-top); the picture is never stretched: a wall narrower than 3 : 1
    /// shows the part of it on the side `strona` (-1 its left part, +1 its right part, 0 its middle), a wider one its middle
    /// band. False where his pack is not restored.</summary>
    public const float TloProporcja = 2172f / 724f;
    static bool TloPolek(BraxChampionsMeshBatch b, Vector3 pg, Vector3 pd, Vector3 ld, Vector3 lg, float strona)
    {
        var m = Obraz("tlo_polek_bar"); if (!m) return false;
        float A = Vector3.Distance(ld, pd) / Mathf.Max(.01f, Vector3.Distance(pd, pg)), u0 = 0f, u1 = 1f, v0 = 0f, v1 = 1f;
        if (A < TloProporcja) { float f = A / TloProporcja; u0 = strona < 0f ? 0f : strona > 0f ? 1f - f : (1f - f) * .5f; u1 = u0 + f; }
        else { float g = TloProporcja / A; v0 = (1f - g) * .5f; v1 = v0 + g; }
        b.QuadUV(m, pg, pd, ld, lg, new Vector2(u1, v1), new Vector2(u1, v0), new Vector2(u0, v0), new Vector2(u0, v1));
        return true;
    }

    /// <summary>THE BOARD'S BAR CHAIR: a plum velvet seat 0.44 m at 0.76 m with a low curved back, four slim black legs,
    /// a gold foot ring at 0.3 m (made here: the region's stool was 2 200 triangles a piece, this one 120).</summary>
    static void KrzesloBarowe(BraxChampionsMeshBatch b, Vector3 p, float yaw)
    {
        var r = Quaternion.Euler(0f, yaw, 0f); Vector3 L(float x, float y, float z) => p + r * new Vector3(x, y, z);
        b.Box(welur, L(0f, .73f, 0f), new Vector3(.44f, .08f, .42f), r);
        b.Box(welur, L(0f, 1.0f, -.19f), new Vector3(.42f, .46f, .07f), r * Quaternion.Euler(-8f, 0f, 0f));
        foreach (float sx in new[] { -.18f, .18f }) foreach (float sz in new[] { -.17f, .17f }) b.Tube(czern, L(sx, 0f, sz), L(sx * .92f, .69f, sz * .92f), .014f, 4);
        for (int i = 0; i < 8; i++)
        {
            float a0 = i * Mathf.PI / 4f, a1 = (i + 1) * Mathf.PI / 4f;
            b.Tube(zloto, L(Mathf.Cos(a0) * .2f, .3f, Mathf.Sin(a0) * .2f), L(Mathf.Cos(a1) * .2f, .3f, Mathf.Sin(a1) * .2f), .01f, 4);
        }
        W.Kolizja(L(0f, .5f, 0f) * K, new Vector3(.44f, 1f, .44f) * K, r);
        Hokerow++;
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

    /// <summary>THE BOARD'S SOFA (owner 1.12 18:21 "każda sofa, wszystko ma być tak samo ... sam obijać materiałami"): the
    /// plum velvet sofas of his board, made here and upholstered in Poly Haven's velvet - a black plinth set back so the
    /// sofa floats, a seat base, loose seat cushions (one a 0.75 m), a back of vertical channels 0.19 m wide (the hall's
    /// booths) or of biscuit tufting in three rows (the VIP's), arms of three channels where the sofa ends. o = the middle of
    /// its footprint on the floor; it faces rot * forward; 0.92 m deep, 0.95 m high.</summary>
    static void SofaWelur(BraxChampionsMeshBatch b, Vector3 o, Quaternion rot, float len, bool pikowana, bool lewy, bool prawy)
    {
        Vector3 L(float x, float y, float z) => o + rot * new Vector3(x, y, z);
        // an upholstered piece: a box whose front and top edges are bevelled by r (the padding's roll) - 22 triangles
        void Rb(Material m, float x0, float x1, float y0, float y1, float z0, float z1, float r)
        {
            r = Mathf.Min(r, (x1 - x0) * .45f, (y1 - y0) * .45f, (z1 - z0) * .45f);
            Vector3 V(float x, float y, float z) => L(x, y, z);
            // every face turned to the side it is seen from (want, local)
            void Qd(Vector3 a, Vector3 c2, Vector3 c3, Vector3 d, Vector3 want)
            { if (Vector3.Dot(Vector3.Cross(c2 - a, c3 - a), rot * want) < 0f) b.Quad(m, d, c3, c2, a); else b.Quad(m, a, c2, c3, d); }
            void Tr(Vector3 a, Vector3 c2, Vector3 c3, Vector3 want)
            { if (Vector3.Dot(Vector3.Cross(c2 - a, c3 - a), rot * want) < 0f) b.Triangle(m, a, c3, c2); else b.Triangle(m, a, c2, c3); }
            float xa = x0 + r, xb = x1 - r, yb = y1 - r, zb2 = z1 - r;
            Qd(V(xa, y0, z1), V(xa, yb, z1), V(xb, yb, z1), V(xb, y0, z1), Vector3.forward);
            Qd(V(xa, y1, z0), V(xb, y1, z0), V(xb, y1, zb2), V(xa, y1, zb2), Vector3.up);
            Qd(V(xa, yb, z1), V(xa, y1, zb2), V(xb, y1, zb2), V(xb, yb, z1), new Vector3(0f, 1f, 1f));
            Qd(V(x0, y0, z0), V(x0, y0, zb2), V(x0, yb, zb2), V(x0, yb, z0), Vector3.left);
            Qd(V(x1, y0, z0), V(x1, yb, z0), V(x1, yb, zb2), V(x1, y0, zb2), Vector3.right);
            Qd(V(x0, y0, zb2), V(xa, y0, z1), V(xa, yb, z1), V(x0, yb, zb2), new Vector3(-1f, 0f, 1f));
            Qd(V(x1, y0, zb2), V(x1, yb, zb2), V(xb, yb, z1), V(xb, y0, z1), new Vector3(1f, 0f, 1f));
            Qd(V(x0, yb, z0), V(x0, yb, zb2), V(xa, y1, zb2), V(xa, y1, z0), new Vector3(-1f, 1f, 0f));
            Qd(V(x1, yb, z0), V(xb, y1, z0), V(xb, y1, zb2), V(x1, yb, zb2), new Vector3(1f, 1f, 0f));
            Tr(V(x0, yb, zb2), V(xa, yb, z1), V(xa, y1, zb2), new Vector3(-1f, 1f, 1f)); Tr(V(x1, yb, zb2), V(xb, y1, zb2), V(xb, yb, z1), new Vector3(1f, 1f, 1f));
        }
        float hl = len * .5f, a0 = -hl + (lewy ? .2f : 0f), a1 = hl - (prawy ? .2f : 0f);
        b.Box(czern, L(0f, .05f, .0f), new Vector3(len - .12f, .1f, .8f), rot);
        Rb(welur, a0, a1, .1f, .35f, -.22f, .46f, .035f);
        int n = Mathf.Max(1, Mathf.RoundToInt((a1 - a0) / .75f)); float sw = (a1 - a0) / n;
        for (int i = 0; i < n; i++) Rb(welur, a0 + i * sw + .01f, a0 + (i + 1) * sw - .01f, .35f, .47f, -.2f, .44f, .045f);
        int k = Mathf.Max(2, Mathf.RoundToInt((a1 - a0) / .19f)); float cw = (a1 - a0) / k;
        if (!pikowana) for (int i = 0; i < k; i++) Rb(welur, a0 + i * cw + .004f, a0 + (i + 1) * cw - .004f, .35f, .95f, -.46f, -.22f, .05f);
        else
        {
            Rb(welur, a0, a1, .35f, .95f, -.46f, -.36f, .02f);
            for (int i = 0; i < k; i++) for (int j = 0; j < 3; j++)
                    Rb(welur, a0 + i * cw + .006f, a0 + (i + 1) * cw - .006f, .37f + j * .19f, .37f + (j + 1) * .19f - .012f, -.37f, -.24f, .04f);
        }
        if (lewy) for (int j = 0; j < 3; j++) Rb(welur, -hl, -hl + .2f, .1f, .68f, -.46f + j * .307f + .003f, -.46f + (j + 1) * .307f - .003f, .05f);
        if (prawy) for (int j = 0; j < 3; j++) Rb(welur, hl - .2f, hl, .1f, .68f, -.46f + j * .307f + .003f, -.46f + (j + 1) * .307f - .003f, .05f);
        W.Kolizja(L(0f, .3f, 0f) * K, new Vector3(len, .6f, .92f) * K, rot);
        W.Siedzisko(L(0f, .47f, .1f) * K, rot * Vector3.forward, "PULS | sofa"); Sof++;
    }

    /// <summary>The board's low table: a black gloss cube, a warm line round its foot (gold edges on the VIP's), two candles in
    /// glass and the bottles (code-turned, as the bar's).</summary>
    static void Stolik(BraxChampionsMeshBatch b, Vector3 o, Quaternion rot, float a, bool vip, int butelek)
    {
        Vector3 L(float x, float y, float z) => o + rot * new Vector3(x, y, z);
        b.Box(czern, L(0f, .23f, 0f), new Vector3(a, .4f, a * .8f), rot);
        b.Box(blat, L(0f, .44f, 0f), new Vector3(a + .04f, .04f, a * .8f + .04f), rot);
        b.Box(ledCieply, L(0f, .015f, 0f), new Vector3(a + .03f, .03f, a * .8f + .03f), rot);
        if (vip) foreach (float sz in new[] { -1f, 1f })
            {
                b.Box(zloto, L(0f, .44f, sz * (a * .4f + .023f)), new Vector3(a + .05f, .045f, .008f), rot);
                b.Box(zloto, L(sz * (a * .5f + .023f), .44f, 0f), new Vector3(.008f, .045f, a * .8f + .05f), rot);
            }
        W.Kolizja(L(0f, .23f, 0f) * K, new Vector3(a, .46f, a * .8f) * K, rot);
        foreach (float sx in new[] { -.25f, .22f })
        {
            b.Cylinder(szkloDrzwi, L(sx * a, .46f, -.12f * a), .035f, .08f, 10, rot, false);
            b.Cylinder(ledCieply, L(sx * a, .462f, -.12f * a), .016f, .045f, 8, rot, true);
        }
        for (int i = 0; i < butelek; i++) Flaszka(b, L((i - (butelek - 1) * .5f) * .14f, .46f, .1f * a), Flaszek + i);
    }

    /// <summary>A palm in a tall black planter (the board's plants: by the booths, the bar, the corridor): the region's palm
    /// brought to `h` (the street palm made a potted one, as at the entrance).</summary>
    static void Doniczka(BraxChampionsMeshBatch b, Vector3 p, float h)
    {
        b.Box(czern, p + Vector3.up * .45f, new Vector3(.5f, .9f, .5f), Quaternion.identity);
        b.Box(zloto, p + Vector3.up * .9f, new Vector3(.52f, .02f, .52f), Quaternion.identity);
        W.Kolizja((p + Vector3.up * .45f) * K, new Vector3(.5f, .9f, .5f) * K, Quaternion.identity);
        var palm = BraxMiastoAssety.Model("miasto_palmy", "palma"); if (!palm) return;
        var o = BraxChampionsModel.Postaw(korzen, palm, "PULS | roślina w donicy", (p + Vector3.up * .88f) * K, (p.x * 37f + p.z * 11f) % 360f, 1f, false, false);
        if (!o) return;
        o.transform.localScale = Vector3.one; float hb = BraxMiastoAssety.Granice(o).size.y;
        if (hb > 1e-3f) o.transform.localScale = Vector3.one * (h * K / hb);
        BraxMiastoAssety.LodyZWezlow(o, new[] { .25f, .08f, .012f });
        Roslin++;
    }

    /// <summary>A booth (LOŻA) as on his board: the plum velvet sofas (SofaWelur) in an L (the hall's) or a U (the galleries'),
    /// a black cube table with candles and bottles; the VIP level's an alcove of gold-capped partitions with biscuit-tufted
    /// sofas and a gold-edged table. Centre (x, z) in PLAN metres at floor y, w x d overall, the open side towards yaw.</summary>
    static void Loza(BraxChampionsMeshBatch b, float x, float y, float z, float w, float d, float yaw, bool u = false, bool vip = false)
    {
        var rot = Quaternion.Euler(0f, yaw, 0f); var c = P(x, y, z); w *= Skala; d *= Skala;
        void Lb(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool kol = false)
        {
            var s = new Vector3(x1 - x0, y1 - y0, z1 - z0); var p = c + rot * new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f);
            b.Box(m, p, s, rot); if (kol) W.Kolizja(p * K, s * K, rot);
        }
        float hw = w * .5f, hd = d * .5f; const float G = .12f, SD = .92f;
        if (vip)
        {
            // the alcove: its two side partitions 2.3 m, dark, gold caps, a warm upright at each end (the board's VIP)
            foreach (float sx in new[] { -1f, 1f })
            {
                float x0 = sx < 0 ? -hw : hw - G;
                Lb(sciana, x0, x0 + G, 0f, 2.3f, -hd, hd - .6f, true); Lb(zloto, x0 - .02f, x0 + G + .02f, 2.3f, 2.34f, -hd, hd - .58f);
                Lb(ledCieply, sx < 0 ? -hw + G : hw - G - .015f, sx < 0 ? -hw + G + .015f : hw - G, .3f, 2.1f, hd - .66f, hd - .62f);
            }
        }
        // the sofas: along the back, and down one side (L) or both (U)
        float x0s = -hw + (vip ? G : 0f), x1s = hw - (vip ? G : 0f);
        SofaWelur(b, c + rot * new Vector3((x0s + x1s) * .5f, 0f, -hd + SD * .5f), rot, x1s - x0s, vip, !u, !u);
        float zs0 = -hd + SD, zs1 = hd - .35f, side = zs1 - zs0;
        if (side > .8f)
        {
            SofaWelur(b, c + rot * new Vector3(x0s + SD * .5f, 0f, (zs0 + zs1) * .5f), rot * Quaternion.Euler(0f, 90f, 0f), side, vip, false, true);
            if (u) SofaWelur(b, c + rot * new Vector3(x1s - SD * .5f, 0f, (zs0 + zs1) * .5f), rot * Quaternion.Euler(0f, -90f, 0f), side, vip, true, false);
        }
        // the table in the middle of the seats
        float tx = u ? 0f : SD * .5f, tz = (zs0 + hd) * .5f - .1f;
        Stolik(b, c + rot * new Vector3(tx, 0f, tz), rot, vip ? 1.1f : .9f, vip, vip ? 4 : 2);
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
                if (p == 2) ScianaVip(b, prawa, y, z);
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

    /// <summary>THE BOARD'S VIP WALL behind a +2 box (on the outer wall, the box's 6.6 m): a panel of gold vertical slats lit
    /// from behind, a dark panel with his violet pulse in neon, a panel of gold diamond lattice over a dark violet ground;
    /// over the middle the VIP sign - a black plate in a gold frame, a gold crown over the letters VIP.</summary>
    static void ScianaVip(BraxChampionsMeshBatch b, bool prawa, float y, float z)
    {
        float M(float x) => prawa ? PW - x : x;
        void Wb(Material m, float w0, float w1, float y0, float y1, float z0, float z1) => B(b, m, Mathf.Min(M(Wall + w0), M(Wall + w1)), Mathf.Max(M(Wall + w0), M(Wall + w1)), y0, y1, z0, z1);
        float y0 = y + 1.0f, y1 = y + 3.4f, a = z - 2.2f, t = 4.4f / 3f;
        // left (towards -z): the gold slats on a warm glow
        Wb(ledCieply, 0f, .006f, y0, y1, a, a + t);
        for (float zz = a + .05f; zz < a + t - .04f; zz += .1f) Wb(zloto, .006f, .05f, y0, y1, zz, zz + .045f);
        // middle: dark, the pulse in violet neon
        Wb(czern, 0f, .02f, y0, y1, a + t, a + 2f * t);
        float xn = prawa ? PW - Wall - .05f : Wall + .05f;
        for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
        {
            var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
            b.Tube(ledFiolet, P(xn, (y0 + y1) * .5f + h0 * .9f, a + t + .1f + t0 * (t - .2f)), P(xn, (y0 + y1) * .5f + h1 * .9f, a + t + .1f + t1 * (t - .2f)), .022f, 6);
        }
        // right: the gold lattice on dark violet
        Wb(fuga, 0f, .006f, y0, y1, a + 2f * t, z + 2.2f);
        float zl0 = a + 2f * t, zl1 = z + 2.2f, sz = (zl1 - zl0) / 4f;
        for (int i = -4; i <= 8; i++)
        {
            Vector3 A = P(xn - (prawa ? -.01f : .01f), y0, zl0 + i * sz), Bq = P(xn - (prawa ? -.01f : .01f), y1, zl0 + i * sz + (y1 - y0) / Skala);
            Vector3 C = P(xn - (prawa ? -.01f : .01f), y0, zl0 + i * sz + (y1 - y0) / Skala), D = P(xn - (prawa ? -.01f : .01f), y1, zl0 + i * sz);
            foreach (var (p0, p1) in new[] { (A, Bq), (C, D) })
            {
                // clip the diagonal to the panel (z within zl0..zl1)
                float z0 = (p0.z - BZ0) / Skala, z1 = (p1.z - BZ0) / Skala;
                float t0 = Mathf.Clamp01((zl0 - z0) / (z1 - z0)), t1 = Mathf.Clamp01((zl1 - z0) / (z1 - z0));
                float ta = Mathf.Min(t0, t1), tb = Mathf.Max(t0, t1); if (tb - ta < .02f) continue;
                b.Tube(zloto, Vector3.Lerp(p0, p1, ta), Vector3.Lerp(p0, p1, tb), .012f, 4);
            }
        }
        // the VIP sign over the middle panel
        float ys = y1 + .25f, zc = a + 1.5f * t;
        Wb(czern, 0f, .03f, ys, ys + 1.3f, zc - .65f, zc + .65f);
        Wb(zloto, .03f, .045f, ys, ys + .05f, zc - .65f, zc + .65f); Wb(zloto, .03f, .045f, ys + 1.25f, ys + 1.3f, zc - .65f, zc + .65f);
        Wb(zloto, .03f, .045f, ys, ys + 1.3f, zc - .65f, zc - .62f); Wb(zloto, .03f, .045f, ys, ys + 1.3f, zc + .62f, zc + .65f);
        BraxChampionsLetters3D.Text(b, zloto, czern, "VIP", P(M(Wall + .035f), ys + .2f, zc), prawa ? -90f : 90f, .42f, .03f, .16f, 0f);
        // the crown: a gold band, five points with a ball on each
        float yk = ys + .8f; var bandA = P(M(Wall + .05f), yk, zc - .3f); var bandB = P(M(Wall + .05f), yk, zc + .3f);
        b.Tube(zloto, bandA, bandB, .025f, 6);
        for (int i = 0; i < 5; i++)
        {
            float zz = zc - .3f + i * .15f, hh = i % 2 == 0 ? .26f : .17f;
            b.Tube(zloto, P(M(Wall + .05f), yk, zz), P(M(Wall + .05f), yk + hh, zz + (i - 2) * .02f), .016f, 5);
            b.Cylinder(zloto, P(M(Wall + .05f), yk + hh, zz + (i - 2) * .02f), .025f, .04f, 8);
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
        // (17:58) his picture of light waves behind the bottles (the viewer looks towards +z: his right is +x)
        float zq = zb - .064f;
        if (!TloPolek(b, P(xb - .1f, y + top, zq), P(xb - .1f, y + 1.05f, zq), P(xa + .1f, y + 1.05f, zq), P(xa + .1f, y + top, zq), 0f))
            B(b, polkaTlo, xa + .1f, xb - .1f, y + 1.05f, y + top, zb - .075f, zb - .06f);
        for (int i = 0; i < 4; i++)
        {
            float ys = y + 1.27f + i * .72f;
            B(b, czern, xa + .1f, xb - .1f, ys, ys + .03f, zb - .3f, zb - .075f);
            B(b, ledCieply, xa + .1f, xb - .1f, ys - .015f, ys, zb - .3f, zb - .28f);
            for (float x = xa + .2f; x < xb - .15f; x += .15f) Flaszka(b, P(x, ys + .03f, zb - .19f), Flaszek);
        }
        B(b, vip ? zloto : ledCieply, xa, xb, y + top, y + top + .04f, zb - .1f, zb - .06f);
        for (float x = Wall + .7f; x < VoidX0 - 1.4f; x += .9f / Skala) KrzesloBarowe(b, P(x, y, zb - 3.8f), 180f);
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
        // NOVA mixer 1.7 m and a laser on each wing (17:52: the two speakers on its top are gone - "wypierdalasz")
        float kz = StageZ0 + 1.2f, kx0 = 17.4f, kx1 = 22.6f, kh = 2.6f, pod = 1.6f; const float kd = .6f, top = .08f;
        KB(b, czern, kx0, kx1, StageH, StageH + kh, kz, kz + kd);
        B(b, czern, kx0 - .02f, kx1 + .02f, StageH + kh, StageH + kh + top, kz - .1f, kz + kd + .04f);
        B(b, ledBialy, kx0 - .02f, kx1 + .02f, StageH + kh + .02f, StageH + kh + top - .015f, kz - .106f, kz - .1f);      // the top's white edge (the board)
        var mural = Obraz("mural_konsola_dj");
        float ux0 = 20f - 2.4f, ux1 = 20f + 2.4f, uy0 = StageH + .1f, uy1 = StageH + 2.5f, uz = kz - .012f;
        if (mural)
        {
            b.QuadUV(mural, P(ux1, uy1, uz), P(ux1, uy0, uz), P(ux0, uy0, uz), P(ux0, uy1, uz), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            B(b, ledBialy, ux0 - .035f, ux1 + .035f, uy0 - .05f, uy0, uz - .02f, uz); B(b, ledBialy, ux0 - .035f, ux1 + .035f, uy1, uy1 + .05f, uz - .02f, uz);
            B(b, ledBialy, ux0 - .035f, ux0, uy0, uy1, uz - .02f, uz); B(b, ledBialy, ux1, ux1 + .035f, uy0, uy1, uz - .02f, uz);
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
            b.Box(czern, srodek + Vector3.up * (hw * .5f), new Vector3(Lw + zak, hw, Tw), rot);
            W.Kolizja((srodek + Vector3.up * (hw * .5f)) * K, new Vector3(Lw + zak, hw, Tw) * K, rot);
            b.Box(czern, srodek + Vector3.up * (hw + top * .5f) + nf * .06f, new Vector3(Lw + zak + .04f, top, Tw + .2f), rot);
            b.Box(ledBialy, naroznik + ex * (sg * Lw * .5f) + Vector3.up * (hw + top * .5f) + nf * (.16f + .004f), new Vector3(Lw, top - .035f, .008f), rot);
            b.Box(ledMagenta, naroznik + ex * (sg * Lw * .5f) + Vector3.up * .018f + nf * .03f, new Vector3(Lw, .025f, .05f), rot);
            for (int i = 0; i < 15; i++)                                                 // (the board) dense white LED slats
            {
                var pb = naroznik + ex * (sg * (.2f + i * (Lw - .4f) / 14f)) + Vector3.up * (hw * .5f);
                b.Box(ledBialy, pb + nf * .012f, new Vector3(.045f, hw - .3f, .022f), rot);
            }
            Nova("laser_light.glb", "PULS scena | laser (klub NOVA)", naroznik + ex * (sg * (Lw - .5f)) + ez * (Tw * .5f) + Vector3.up * (hw + top), 180f, .4f);
        }
        Nova("dj_mixer.glb", "PULS scena | mikser DJ (klub NOVA)", P(20f, StageH + kh + top, kz + .3f), 180f, 1.7f);
        // the DJ's floor and the stairs up to it at both ends, behind the wings (9 risers of 17.8 cm), black as the console
        KB(b, czern, kx0, kx1, StageH, StageH + pod, kz + kd, kz + 1.8f);
        foreach (bool prawa in new[] { false, true })
            for (int k = 0; k < 8; k++)
            {
                const float bieg = .28f / Skala; float xa = prawa ? kx1 + k * bieg : kx0 - (k + 1) * bieg;
                KB(b, czern, xa, xa + bieg, StageH, StageH + pod * (8 - k) / 9f, kz + .75f, kz + 1.75f);
            }
        // THE SOUND SYSTEM (owner 17:52): Naglosnienie - two big mains flown from the stage's truss, a stack of two subs and a
        // top each side of the stage's front, fills under the galleries at the back and the sides; the drivers' cones move
        // with the music (BraxChampionsMembrany)
        Naglosnienie(b);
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
            b.Tube(ledCieply, c + new Vector3(Mathf.Cos(a0) * 5.1f * Skala, -.2f, Mathf.Sin(a0) * 5.1f * Skala), c + new Vector3(Mathf.Cos(a1) * 5.1f * Skala, -.2f, Mathf.Sin(a1) * 5.1f * Skala), .04f, 6);   // (the board: a warm ring)
        }
        // the pulse line in the dance floor (the board): a magenta trace across it, flush
        for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
        {
            var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
            Vector3 a = P(Mathf.Lerp(12f, 28f, t0), .012f, 15f + h0 * 2.4f), e = P(Mathf.Lerp(12f, 28f, t1), .012f, 15f + h1 * 2.4f);
            var dir = (e - a).normalized; var n = new Vector3(-dir.z, 0f, dir.x) * .05f; var nh = n * 4f; var dn = Vector3.down * .004f;
            b.Quad(ledBialy, a - n, a + n, e + n, e - n); b.Quad(ledBialy, e - n, e + n, a + n, a - n);           // (the board: a white core
            b.Quad(ledFiolet, a - nh + dn, a + nh + dn, e + nh + dn, e - nh + dn); b.Quad(ledFiolet, e - nh + dn, e + nh + dn, a + nh + dn, a - nh + dn);   //  in a violet glow)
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
        // (18:20 "1 do 1": the copings, string courses, set-back attic, towers and light pools of the earlier passes are
        // not on his board - gone; the board's elevations are Elewacje)
        // the car park's lamps: a black steel post 6 m with an arm and a lit head, along its west edge and its bed
        foreach (var (lx, kier) in new[] { (BX0 + PW * Skala + 7.2f, 1f), (X1 - 6.9f, -1f) })
            for (float z = Z0 + 16f; z < Z1 - 8f; z += 16f)
            {
                b.BoxMinMax(czern, lx - .07f, lx + .07f, Y, Y + 6f, z - .07f, z + .07f);
                b.BoxMinMax(czern, Mathf.Min(lx, lx + kier * 1.5f), Mathf.Max(lx, lx + kier * 1.5f), Y + 5.9f, Y + 6f, z - .06f, z + .06f);
                b.BoxMinMax(ledZloty, Mathf.Min(lx + kier * .6f, lx + kier * 1.5f), Mathf.Max(lx + kier * .6f, lx + kier * 1.5f), Y + 5.86f, Y + 5.9f, z - .1f, z + .1f);
                W.Kolizja(new Vector3(lx, Y + 1.2f, z) * K, new Vector3(.3f, 2.4f, .3f) * K, Quaternion.identity); Latarni++;
            }
        // the sides' neon pulse (the board's side view): magenta over the fluted bay Z 13.2..17.2, on two stand-offs
        foreach (bool prawa in new[] { false, true })
        {
            float x = prawa ? PW + d + .35f : -d - .35f;
            for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
            {
                var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
                b.Tube(ledMagenta, P(x, 8.5f + h0 * 2.6f, 13.5f + t0 * 3.4f), P(x, 8.5f + h1 * 2.6f, 13.5f + t1 * 3.4f), .07f, 6);
            }
            foreach (float z in new[] { 13.5f, 16.9f }) b.Tube(czern, P(x, 8.5f, z), P(prawa ? PW + d + .07f : -d - .07f, 8.5f, z), .025f, 5);
        }
        // the rear (the board's car park view): two roller shutters in black frames, a small black canopy with a warm line
        float zb = PD + d;
        foreach (float x in new[] { 14.7f, 22.7f })
        {
            B(b, czern, x - .12f, x + 2.72f, 0f, 3.78f, zb, zb + .17f); B(b, roleta, x, x + 2.6f, .02f, 3.6f, zb + .17f, zb + .2f);
            B(b, czern, x - .25f, x + 2.85f, 3.85f, 4.1f, zb, zb + .9f); B(b, ledCieply, x, x + 2.6f, 3.83f, 3.85f, zb + .15f, zb + .85f);
            W.KolizjaMM(PX(x - .12f) * K, PX(x + 2.72f) * K, FFL0 * K, (FFL0 + 3.78f) * K, PZ(zb) * K, PZ(zb + .2f) * K);
        }
        // the car park's street side: a planted bed in a granite kerb (its palms: Zielen)
        float bx0 = X1 - 6.4f, bx1 = X1 - 1.4f, bz0 = Z0 + 9f, bz1 = Z1 - 5f;
        KW(b, kraweznik, bx0, bx1, Y, Y + .3f, bz0, bz1);
        b.BoxMinMax(trawa, bx0 + .12f, bx1 - .12f, Y + .3f, Y + .31f, bz0 + .12f, bz1 - .12f);
    }

    // ================================================================ THE SOUND SYSTEM (owner 1.12 17:52)
    /// <summary>OWNER 1.12 17:52, of the DJ console's picture: "te dwa małe głośniki wypierdalasz, robisz wiszące dwa duże
    /// wyżej, z bębnami widocznymi i pracującymi, jak muzyka gra, i tak samo te stojące, i głośniki rozmieszczone porządnie
    /// na tyłach też". A club's PA, built as real cabinets (no grille: the drivers are the face):
    ///   - MAINS: one big three-way cabinet each side of the stage (1.2 x 2.0 x 0.9 m: four 18" drivers and a horn), flown
    ///     from the stage's truss on two steel cables, tilted 12 degrees down to the floor, turned 8 degrees in;
    ///   - STACKS on the stage's front corners and on the dance floor's back corners (aimed at its middle): two subs (1.3 x 0.74 x 1.0 m, two 21" each) and a top (0.72 x 1.22 m, two
    ///     12" and a horn), steel corners, handles, rubber feet;
    ///   - FILLS at the back (four under the link over the entrance) and the sides (two under each gallery), the same top
    ///     in a steel yoke on a pipe from the soffit, tilted 10 degrees, aimed at the floor;
    /// every driver: a black steel basket flange with six bolts, a rubber surround, a woven fibre cone and an aluminium
    /// dust cap. The cones are objects of their own that MOVE WITH THE MUSIC (BraxChampionsMembrany reads the hall's music,
    /// Industrial Pulse - the osiedle's and R1's club track - from BraxClaudeMuzyka): bass drivers on the kick, the tops'
    /// on the mids.</summary>
    const int Glowna = 0, Sub = 1, Gora = 2;
    struct Przetwornik { public string id; public float otwor, kosz, rant, glebokosc, cewka, kopulka; public int boki; }
    static readonly Przetwornik G21 = new Przetwornik { id = "21 cali", otwor = .255f, kosz = .292f, rant = .224f, glebokosc = .19f, cewka = .076f, kopulka = .056f, boki = 24 };
    static readonly Przetwornik G18 = new Przetwornik { id = "18 cali", otwor = .215f, kosz = .25f, rant = .188f, glebokosc = .16f, cewka = .066f, kopulka = .048f, boki = 24 };
    static readonly Przetwornik G12 = new Przetwornik { id = "12 cali", otwor = .150f, kosz = .178f, rant = .130f, glebokosc = .105f, cewka = .048f, kopulka = .034f, boki = 18 };
    static readonly List<Transform> membrany = new List<Transform>();
    static readonly List<float> skoki = new List<float>();
    static readonly List<int> pasma = new List<int>();
    static readonly List<Vector3> zrodla = new List<Vector3>();
    static readonly Dictionary<string, (Mesh mesh, Material mat)[]> stozki = new Dictionary<string, (Mesh mesh, Material mat)[]>();
    public static int Kolumn, Membran;
    /// <summary>The hall is built at 1.5 x (Skala): its PA too - the mains x 1.8 (they hang 8-11.5 m up in a hall 36 m
    /// wide), the stacks x 1.5, the fills x 1.25 (3-4.6 m over the floor).</summary>
    public const float SkalaGlownej = 1.8f, SkalaStosu = 1.5f, SkalaWypelnien = 1.25f;
    public const string MuzykaPlik = "Assets/Claude/Audio/industrial_pulse_petla.ogg";

    static void Naglosnienie(BraxChampionsMeshBatch b)
    {
        membrany.Clear(); skoki.Clear(); pasma.Clear(); zrodla.Clear(); stozki.Clear(); Kolumn = Membran = 0;
        float yr = RoofB - FFL0 - 2.6f, linaDo = FFL0 + yr - .15f;                    // the stage truss's bottom chord
        foreach (bool prawa in new[] { false, true })
        {
            float sg = prawa ? 1f : -1f;
            // the main, flown: x 1.8 (2.2 x 3.6 m, drivers 0.8 m across), its top 1.15 m under the truss, over the stack
            {
                const float H = 2f, D = .9f, s = SkalaGlownej; float yaw = 180f + sg * 8f, pochyl = 12f;
                var q = Quaternion.Euler(pochyl, yaw, 0f);
                var wierzch = new Vector3(PX(prawa ? 26.8f : 13.2f), linaDo - 3.2f, PZ(StageZ0 + .3f));      // (the board: hung lower, over the subs)
                Kolumna(b, Glowna, wierzch - q * new Vector3(0f, (H * .5f + .07f) * s, -D * .5f * s), yaw, pochyl, s, linaDo);
            }
            // (the board) beside the stage's stairs, on the floor: a block of four subs, two by two, against the stage's front
            {
                const float s = SkalaStosu; var stopa = new Vector3(PX(prawa ? 27.4f : 12.6f), FFL0, PZ(StageZ0 - 1f));
                foreach (float dx in new[] { -.66f, .66f })
                    for (int k = 0; k < 2; k++) Kolumna(b, Sub, stopa + new Vector3(dx * s, (.015f + .37f + k * .74f) * s, 0f), 180f, 0f, s);
                W.Kolizja((stopa + new Vector3(0f, .76f * s, .5f * s)) * K, new Vector3(2.64f * s, 1.52f * s, 1f * s) * K, Quaternion.identity);
            }
            // the back (17:52 "na tyłach też"): a stack on each back corner of the dance floor, aimed at its middle
            {
                var c = P(prawa ? 30.6f : 9.4f, 0f, 9.4f); var k = P(20f, 0f, 16.5f) - c; k.y = 0f; k.Normalize();
                Stos(b, c + k * (.5f * SkalaStosu), Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg);
            }
        }
        // the fills: in a yoke under the galleries' soffit, 3.1..4.4 m over the floor, aimed at the dance floor
        float sufit = FFL0 + Levels[1] - FFL0 - Slab;
        void Wypelnienie(float x, float z, Vector3 cel)
        {
            const float s = SkalaWypelnien; var c = P(x, 3.7f, z); var k = cel - c; float yaw = Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg;
            var q = Quaternion.Euler(10f, yaw, 0f);
            Kolumna(b, Gora, c + q * new Vector3(0f, 0f, .31f * s), yaw, 10f, s, sufit);
        }
        foreach (float x in new[] { 11f, 16f, 24f, 29f }) Wypelnienie(x, 7.72f, P((x + 20f) * .5f, 0f, 16f));   // the back: under the link
        foreach (float z in new[] { 14f, 22f })
        {
            Wypelnienie(VoidX0 - .45f, z, P(20f, 0f, (z + 16.5f) * .5f));                                       // the sides: under the galleries
            Wypelnienie(VoidX1 + .45f, z, P(20f, 0f, (z + 16.5f) * .5f));
        }
        // THE MUSIC and the cones that move with it: one source for the whole building (BraxClaudeMuzyka: full inside,
        // muffled through the walls outside, louder near a speaker), one component reading it for every cone
        var g = new GameObject("PULS | muzyka (Industrial Pulse) i membrany głośników").transform;
        g.SetParent(korzen, false); g.position = P(20f, 3f, 16.5f) * K;
        AudioClip klip = null;
        if (File.Exists(MuzykaPlik)) { BraxClaudeOsiedle.StreamAudio(MuzykaPlik); klip = AssetDatabase.LoadAssetAtPath<AudioClip>(MuzykaPlik); }
        if (!klip) BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA: " + MuzykaPlik);
        var mz = g.gameObject.AddComponent<BraxClaudeMuzyka>();
        mz.utwor = klip; mz.glosnosc = .55f; mz.wygaszenie = 3f;
        Vector3 smin = new Vector3(PX(Wall), FFL0, PZ(Wall)) * K, smax = new Vector3(PX(PW - Wall), RoofB, PZ(PD - Wall)) * K;
        mz.wnetrze = new Bounds((smin + smax) * .5f, smax - smin);
        mz.glosniki = zrodla.Select(v => v * K).ToArray();
        var mem = g.gameObject.AddComponent<BraxChampionsMembrany>();
        mem.muzyka = mz; mem.membrany = membrany.ToArray(); mem.skok = skoki.ToArray(); mem.pasmo = pasma.ToArray(); mem.zasieg = 75f * K;
    }

    /// <summary>A stack (x SkalaStosu, 4.1 m high): two subs and a top, its fronts in one plane through `stopa` (the front's
    /// bottom middle, nominal world), turned by yaw; one collider round it.</summary>
    static void Stos(BraxChampionsMeshBatch b, Vector3 stopa, float yaw)
    {
        const float s = SkalaStosu, h = (.015f + 1.48f + 1.22f) * s; var q = Quaternion.Euler(0f, yaw, 0f);
        Kolumna(b, Sub, stopa + Vector3.up * (.015f + .37f) * s, yaw, 0f, s);
        Kolumna(b, Sub, stopa + Vector3.up * (.015f + .74f + .37f) * s, yaw, 0f, s);
        Kolumna(b, Gora, stopa + Vector3.up * (.015f + 1.48f + .61f) * s, yaw, 0f, s);
        W.Kolizja((stopa + q * new Vector3(0f, 0f, -.5f * s) + Vector3.up * h * .5f) * K, new Vector3(1.3f * s, h, 1f * s) * K, q);
    }

    /// <summary>A cabinet (see Naglosnienie): o = the middle of its front (nominal world), turned by yaw, tilted down by
    /// pochyl, every size times s (the hall is built at 1.5 x: its PA is too); `sufit` (world y): a main's cables go up to
    /// it, a hung top's yoke and pipe. The layout numbers below are the cabinet's own metres at s = 1.</summary>
    static void Kolumna(BraxChampionsMeshBatch b, int typ, Vector3 o, float yaw, float pochyl, float s, float sufit = float.NaN)
    {
        float W = typ == Glowna ? 1.2f : typ == Sub ? 1.3f : .72f, H = typ == Glowna ? 2f : typ == Sub ? .74f : 1.22f, D = typ == Glowna ? .9f : typ == Sub ? 1f : .62f;
        const float t = .035f, zb = .022f;                                              // the shell's walls, the baffle set back
        var q = Quaternion.Euler(pochyl, yaw, 0f); Vector3 n = q * Vector3.forward, ux = q * Vector3.right, vy = q * Vector3.up;
        Vector3 L(float u, float v, float z) => o + q * new Vector3(u * s, v * s, z * s);
        Vector3 Rm(float x, float y, float z) => new Vector3(x * s, y * s, z * s);
        // a quad facing `chce` whatever order its corners come in
        void Q(Material m, Vector3 a, Vector3 c2, Vector3 c3, Vector3 d, Vector3 chce)
        { if (Vector3.Dot(Vector3.Cross(c2 - a, c3 - a), chce) < 0f) b.Quad(m, d, c3, c2, a); else b.Quad(m, a, c2, c3, d); }
        void Prost(float u0, float u1, float v0, float v1)
        { if (u1 - u0 > 1e-4f && v1 - v0 > 1e-4f) Q(obudowa, L(u0, v1, -zb), L(u0, v0, -zb), L(u1, v0, -zb), L(u1, v1, -zb), n); }
        var rN = q * Quaternion.Euler(90f, 0f, 0f);                                    // a turned part's axis = the face's normal
        // a driver in its square of the baffle (half side `pol`): the baffle round the hole, the basket's flange with six
        // bolts, the rubber surround rolled forward, the cone and its cap (moving, Membrana)
        void Otwor(Przetwornik p0, float cu, float cv, float pol, float skok, int pasmo)
        {
            const int N = 24;                                                          // a multiple of 8: the square's corners are samples
            for (int i = 0; i < N; i++)
            {
                float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N;
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)), d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1));
                float k0 = pol / Mathf.Max(Mathf.Abs(d0.x), Mathf.Abs(d0.y)), k1 = pol / Mathf.Max(Mathf.Abs(d1.x), Mathf.Abs(d1.y));
                Q(obudowa, L(cu + d0.x * k0, cv + d0.y * k0, -zb), L(cu + d1.x * k1, cv + d1.y * k1, -zb), L(cu + d1.x * p0.otwor, cv + d1.y * p0.otwor, -zb), L(cu + d0.x * p0.otwor, cv + d0.y * p0.otwor, -zb), n);
            }
            var p = Skalowany(p0, s); var c = L(cu, cv, -zb); float f = .01f * s;
            b.Lathe(czern, c, new[] { new Vector2(p.kosz, 0f), new Vector2(p.kosz, f), new Vector2(p.kosz, f), new Vector2(p.otwor, f), new Vector2(p.otwor, f), new Vector2(p.otwor, -.6f * f) }, p.boki, rN, false, false);
            float rb = (p.otwor + p.kosz) * .5f;
            for (int i = 0; i < 6; i++)
            {
                float a = (i + .5f) * Mathf.PI / 3f;
                b.Cylinder(stal, c + (ux * Mathf.Cos(a) + vy * Mathf.Sin(a)) * rb + n * f, .0075f * s, .005f * s, 6, rN, true);
            }
            float zo = p.otwor - .002f * s, sr = (zo + p.rant) * .5f, rr = (zo - p.rant) * .5f; var zaw = new Vector2[7];
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 6f; zaw[i] = new Vector2(sr + rr * Mathf.Cos(a), rr * .85f * Mathf.Sin(a)); }
            b.Lathe(guma, c, zaw, p.boki, rN, false, false);
            Membrana(p, c, q, skok, pasmo);
        }
        // a horn (the compression driver's waveguide): its mouth in the baffle, four walls narrowing to the throat
        void Tuba(float cv, float mw, float mh, float tw, float th, float dh)
        {
            Vector3 M(float su, float sv) => L(su * mw * .5f, cv + sv * mh * .5f, -zb);
            Vector3 T(float su, float sv) => L(su * tw * .5f, cv + sv * th * .5f, -zb - dh);
            var os = L(0f, cv, -zb - dh * .5f);
            foreach (var w in new[] { new[] { -1f, 1f, 1f, 1f }, new[] { 1f, 1f, 1f, -1f }, new[] { 1f, -1f, -1f, -1f }, new[] { -1f, -1f, -1f, 1f } })
            {
                Vector3 A = M(w[0], w[1]), B2 = M(w[2], w[3]), C = T(w[2], w[3]), E = T(w[0], w[1]);
                Q(obudowa, A, B2, C, E, (os - (A + B2 + C + E) * .25f).normalized + n * .5f);
            }
            Q(czern, T(-1f, 1f), T(-1f, -1f), T(1f, -1f), T(1f, 1f), n);                // the throat
            // a black steel lip round the mouth, 12 mm proud
            b.Box(czern, L(0f, cv + mh * .5f + .008f, -zb + .006f), Rm(mw + .032f, .016f, .012f), q); b.Box(czern, L(0f, cv - mh * .5f - .008f, -zb + .006f), Rm(mw + .032f, .016f, .012f), q);
            b.Box(czern, L(-mw * .5f - .008f, cv, -zb + .006f), Rm(.016f, mh, .012f), q); b.Box(czern, L(mw * .5f + .008f, cv, -zb + .006f), Rm(.016f, mh, .012f), q);
        }
        // the shell: top, bottom and sides with softened edges, the back
        b.RoundedBox(obudowa, L(0f, H * .5f - t * .5f, -D * .5f), Rm(W, t, D), .012f * s, q, 2);
        b.RoundedBox(obudowa, L(0f, -H * .5f + t * .5f, -D * .5f), Rm(W, t, D), .012f * s, q, 2);
        b.RoundedBox(obudowa, L(-W * .5f + t * .5f, 0f, -D * .5f), Rm(t, H - 2f * t, D), .012f * s, q, 2);
        b.RoundedBox(obudowa, L(W * .5f - t * .5f, 0f, -D * .5f), Rm(t, H - 2f * t, D), .012f * s, q, 2);
        b.Box(obudowa, L(0f, 0f, -D + t * .5f), Rm(W - 2f * t, H - 2f * t, t), q);
        float iu = W * .5f - t, iv = H * .5f - t;                                      // the baffle's half size
        if (typ == Glowna)
        {
            // two rows of two 18" drivers, the horn over them, a steel plate at the top
            foreach (float cv in new[] { -.705f, -.165f })
            {
                foreach (float cu in new[] { -.27f, .27f }) Otwor(G18, cu, cv, .26f, .4f, 0);
                Prost(-iu, -.53f, cv - .26f, cv + .26f); Prost(-.01f, .01f, cv - .26f, cv + .26f); Prost(.53f, iu, cv - .26f, cv + .26f);
            }
            Prost(-iu, iu, -.445f, -.425f); Prost(-iu, iu, .095f, .215f); Prost(-iu, -.5f, .215f, .715f); Prost(.5f, iu, .215f, .715f); Prost(-iu, iu, .715f, iv);
            Tuba(.465f, 1f, .5f, .12f, .06f, .34f);
            b.Box(stal, L(0f, .84f, -zb + .004f), Rm(.42f, .07f, .008f), q);
            // (the board's flown speakers glow violet along their edges)
            b.Box(ledFiolet, L(0f, H * .5f + .004f, .004f), Rm(W + .01f, .016f, .016f), q); b.Box(ledFiolet, L(0f, -H * .5f - .004f, .004f), Rm(W + .01f, .016f, .016f), q);
            b.Box(ledFiolet, L(-W * .5f - .004f, 0f, .004f), Rm(.016f, H, .016f), q); b.Box(ledFiolet, L(W * .5f + .004f, 0f, .004f), Rm(.016f, H, .016f), q);
            // the fly frame on top, the side rigging plates, two cables to the truss
            b.Box(czern, L(0f, H * .5f + .025f, -D * .5f), Rm(W + .06f, .05f, .1f), q);
            foreach (float su in new[] { -1f, 1f })
            {
                foreach (float zr in new[] { -.2f, -.8f }) b.Box(stal, L(su * (W * .5f + .004f), H * .5f - .14f, D * zr), Rm(.008f, .2f, .1f), q);
                var pick = L(su * .42f, H * .5f + .07f, -D * .5f);
                b.Tube(stal, pick + Vector3.down * .04f * s, pick + Vector3.up * .04f * s, .012f * s, 6);
                if (!float.IsNaN(sufit)) b.Tube(czern, pick, new Vector3(pick.x, sufit, pick.z), .009f * s, 6);
            }
        }
        else if (typ == Sub)
        {
            foreach (float cu in new[] { -.305f, .305f }) Otwor(G21, cu, 0f, .30f, .45f, 0);
            Prost(-iu, -.605f, -.3f, .3f); Prost(-.005f, .005f, -.3f, .3f); Prost(.605f, iu, -.3f, .3f); Prost(-iu, iu, -iv, -.3f); Prost(-iu, iu, .3f, iv);
            foreach (float su in new[] { -1f, 1f })
                foreach (float sv in new[] { -1f, 1f }) b.RoundedBox(stal, L(su * (W * .5f - .028f), sv * (H * .5f - .028f), -.028f), Vector3.one * .07f * s, .022f * s, q, 2);
            foreach (float su in new[] { -1f, 1f })
                foreach (float zf in new[] { -.14f, -D + .14f }) b.Cylinder(guma, L(su * (W * .5f - .14f), -H * .5f - .015f, zf), .035f * s, .015f * s, 10, q, true, true);
        }
        else
        {
            foreach (float cv in new[] { -.375f, .045f })
            {
                Otwor(G12, 0f, cv, .2f, .32f, 1);
                Prost(-iu, -.2f, cv - .2f, cv + .2f); Prost(.2f, iu, cv - .2f, cv + .2f);
            }
            Prost(-iu, iu, -.175f, -.155f); Prost(-iu, iu, .245f, .275f); Prost(-iu, -.28f, .275f, .515f); Prost(.28f, iu, .275f, .515f); Prost(-iu, iu, .515f, iv);
            Tuba(.395f, .56f, .24f, .07f, .04f, .22f);
            if (!float.IsNaN(sufit))
            {
                // the yoke: two arms on pivots at the cabinet's sides, a bar over it, a pipe to the soffit with its plate
                var yq = Quaternion.Euler(0f, yaw, 0f); var prawo = yq * Vector3.right; var pc = L(0f, 0f, -D * .5f); float hy = (H * .5f + .12f) * s;
                foreach (float su in new[] { -1f, 1f })
                {
                    var a0 = pc + prawo * su * (W * .5f + .035f) * s;
                    b.Box(czern, a0 + Vector3.up * hy * .5f, new Vector3(.05f * s, hy, .05f * s), yq);
                    b.Cylinder(stal, pc + prawo * su * W * .5f * s, .04f * s, .06f * s, 12, yq * Quaternion.Euler(0f, 0f, su < 0f ? 90f : -90f), true);
                }
                b.Box(czern, pc + Vector3.up * hy, Rm(W + .12f, .05f, .05f), yq);
                b.Tube(czern, pc + Vector3.up * hy, new Vector3(pc.x, sufit, pc.z), .03f * s, 8);
                b.Box(czern, new Vector3(pc.x, sufit - .01f, pc.z), Rm(.18f, .02f, .18f), yq);
            }
        }
        if (typ != Glowna)
            foreach (float su in new[] { -1f, 1f })
            {
                // the handles: a steel bar on two stand-offs on each side
                float xh = su * (W * .5f + .032f), vh = typ == Sub ? .05f : .25f;
                if (typ == Gora && !float.IsNaN(sufit)) vh = .32f;                        // clear of the yoke's pivot
                b.Tube(stal, L(xh, vh, -D * .32f), L(xh, vh, -D * .68f), .013f * s, 8);
                foreach (float zf in new[] { -D * .32f, -D * .68f }) b.Tube(stal, L(su * W * .5f, vh, zf), L(xh, vh, zf), .009f * s, 6);
            }
        zrodla.Add(L(0f, 0f, 0f)); Kolumn++; Glosnikow++;
    }
    static Przetwornik Skalowany(Przetwornik p, float s) => new Przetwornik
    {
        id = p.id + (Mathf.Abs(s - 1f) < .001f ? "" : " x" + s.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)),
        otwor = p.otwor * s, kosz = p.kosz * s, rant = p.rant * s, glebokosc = p.glebokosc * s, cewka = p.cewka * s, kopulka = p.kopulka * s, boki = p.boki
    };

    /// <summary>A driver's cone and dust cap as an object of its own (the cones move with the music: BraxChampionsMembrany
    /// scales it along its axis - the rim stays on the surround, the cap goes in and out). Its pivot is the rim's middle in
    /// the baffle's plane, its Z the face's normal; one mesh per driver size, shared.</summary>
    static void Membrana(Przetwornik p, Vector3 c, Quaternion q, float skok, int pasmo)
    {
        var piv = new GameObject("PULS nagłośnienie | membrana " + p.id + " (pracuje z muzyką)").transform;
        piv.SetParent(korzen, false); piv.position = c * K; piv.rotation = q;
        if (!stozki.TryGetValue(p.id, out var czesci) || czesci.Length == 0)
        {
            var mb = new BraxChampionsMeshBatch(); var r = Quaternion.Euler(90f, 0f, 0f);
            // the cone from its rim on the surround back to the voice coil, flared a little as a real cone
            var prof = new Vector2[5];
            for (int i = 0; i < 5; i++) { float s = i / 4f; prof[i] = new Vector2(Mathf.Lerp(p.rant, p.cewka, s), -p.glebokosc * (1f - Mathf.Pow(1f - s, 1.35f))); }
            mb.Lathe(stozek, Vector3.zero, prof, p.boki, r, false, false);
            var kop = new Vector2[5];
            for (int i = 0; i < 5; i++) { float a = i / 4f * Mathf.PI * .5f; kop[i] = new Vector2(p.cewka * Mathf.Cos(a), -p.glebokosc + p.kopulka * Mathf.Sin(a)); }
            mb.Lathe(kopulka, Vector3.zero, kop, p.boki, r, false, false);
            var g = mb.Build(piv, "membrana " + p.id, Folder, false, K);
            var lista = new List<(Mesh mesh, Material mat)>();
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(f.gameObject, (StaticEditorFlags)0);   // it moves: never batched
                lista.Add((f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterial));
            }
            stozki[p.id] = lista.ToArray();
        }
        else
            foreach (var (mesh, mat) in czesci)
            {
                var o = new GameObject("membrana " + p.id + " | " + mat.name); o.transform.SetParent(piv, false);
                o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = o.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        membrany.Add(piv); skoki.Add(skok); pasma.Add(pasmo); Membran++;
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
                B(b, ledCieply, xl, xl + .015f, y - .88f, y - .84f, VoidZ0, ze); B(b, ledFiolet, xl, xl + .015f, y - .08f, y - .04f, VoidZ0, ze);
            }
            B(b, czoloK, VoidX0 + .03f, VoidX1 - .03f, y - .9f, y - .02f, VoidZ0, VoidZ0 + .03f);
            B(b, ledCieply, VoidX0 + .045f, VoidX1 - .045f, y - .88f, y - .84f, VoidZ0 + .03f, VoidZ0 + .045f); B(b, ledFiolet, VoidX0 + .045f, VoidX1 - .045f, y - .08f, y - .04f, VoidZ0 + .03f, VoidZ0 + .045f);
            // (the board) warm downlights in the soffits under the galleries and the link
            foreach (bool prawa2 in new[] { false, true })
                for (float zz = 9f; zz < 24.6f; zz += 2.2f)
                    for (float xx = 1.4f; xx < VoidX0 - .4f; xx += 2.2f)
                    { float xm = prawa2 ? PW - xx : xx; B(b, ledCieply, xm - .08f, xm + .08f, y - Slab - .012f, y - Slab - .004f, zz - .08f, zz + .08f); }
            for (float xx = 9.5f; xx < VoidX1 - .4f; xx += 2.4f) for (float zz = 1.8f; zz < 7.6f; zz += 2.2f) B(b, ledCieply, xx - .08f, xx + .08f, y - Slab - .012f, y - Slab - .004f, zz - .08f, zz + .08f);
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
            if (p == 0 || p == 2) continue;                                              // (17:10: the ground floor's wall is the long bar's; 18:20: +2 has the board's VIP walls)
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
        foreach (float x in new[] { 13.55f, 26.45f }) Doniczka(b, P(x, 0f, 7.55f), 1.9f);
        // the board's plants between the hall's booths
        foreach (bool prawa in new[] { false, true })
            foreach (float z in new[] { 13.2f, 15.8f, 18.4f, 21.0f }) Doniczka(b, P(prawa ? PW - 7.75f : 7.75f, 0f, z), 1.8f);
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
