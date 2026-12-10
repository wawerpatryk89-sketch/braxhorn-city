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
/// THE BOARD, 1 : 1 since the owner's word of 1.12 18:20 ("1 do 1 to ma wyglądać z zewnątrz, tak samo w środku. Plus moje
/// murale ... Każdy filar ... grubości, szerokości ma być idealnie"; asked: the piers "jak na planszy", the console "czarna
/// jak na planszy"): outside dark coursed stone, light ashlar piers with wall lights, recesses of violet faceted panels,
/// violet lines on the copings, his mural "PULS CLUB" over the centre block, a glazed portal under a black canopy with warm
/// panels, black marble forecourt; inside matt charcoal walls, dark polished stone floors, black marble bars, plum velvet,
/// gold, warm lights, violet and magenta LED; his murals on the console, the stage's wall and the bars, his waves behind
/// the bottles.
///
/// THE SITE (the executor's choice - his city plan put a club in a tower's podium, this plan is a building of its own): the
/// free land east of the aquapark at the corner of roads Z70 and X800, x 683..783, z 87..165 (layout.PULS_SITE - the
/// foundation lays nothing there). The building x 690..750, z 105..153, its front south to road Z70 (across it: E1); a
/// forecourt 18 m deep before it, the guests' car park east of it entered from road Z70 by a street mouth
/// (layout.PULS_DRIVE_MOUTHS), deliveries behind.
///
/// Made here: the site, the shell, the slabs, the stairs, the elevations, the rooms' walls, the stage and the console, the
/// bars and their stools (the region's) and pendants, the sofas (upholstered in the velvet scan), the corridor's rope posts, the
/// cloakroom (the game's own coats), the toilets (the game's porcelain, mirrors and door), the sound system (cabinets with
/// real drivers whose cones move with the music), the balustrades (in bays, a post at every division - the owner's rule of
/// 30.11), the LED lines. Taken from the game's own models: the DJ's mixer, the lasers, the mirror ball, the back-bar
/// units, the palms. NOT made (no real models yet, and nothing is faked from blocks): moving heads and spots on the
/// trusses, basins and toilets as scanned objects; his dancers' pictures for the corridor wait for him (tancerz_1..4).
/// </summary>
public static class BraxChampionsPuls
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Puls";
    public const string Nazwa = "PULS";
    /// <summary>In the city only once it is finished (step 1 is a shell: the owner's rule "od razu na gotowo"). Goes with
    /// layout.PULS_W_SWIECIE (the site's reservation) - test_puls_20261201.py keeps the two together.</summary>
    public const bool WSwiecie = true;   // (owner 2.12 03:24 "dyskotekę do końca ... dopiero potem możesz bolid puścić"; 04:47 "puszczaj bullet")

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
    /// <summary>(owner 1.12 20:34 "drugi rząd lóż ... musisz mi to pokazać") the galleries' second row of booths and the drink
    /// rail at the balustrade - shown to him as a proposal, in the game only on his word.</summary>
    public const bool DrugiRzadGalerii = false;
    public const float X0 = 683f, X1 = 783f, Z0 = 87f, Z1 = 165f, Y = .16f;
    public const float RoadZEdge = 80f;                                               // road Z70's north kerb (the sidewalk z 80..87)
    public const float AisleX0 = 764f, AisleX1 = 770f;                                // the car park's 6 m aisle = the street mouth
    public const float BayW = 2.5f, BayL = 5f;
    // ---- the building: the plan's origin (its X 0, Z 0) in the world, its size, its levels
    public const float BX0 = 690f, BZ0 = 105f, PW = 40f, PD = 32f;                       // (x Skala: 60 x 48 m, world x 690..750, z 105..153)
    public const float Wall = .4f, FFL0 = Y + .02f, F1 = FFL0 + 5.4f, F2 = FFL0 + 10.4f, RoofB = FFL0 + 15.4f, RoofT = FFL0 + 16f, Slab = .3f, H1 = 5.4f;
    public const float VoidX0 = 8f, VoidX1 = 32f, VoidZ0 = 8f, VoidZ1 = 31.6f;       // no slab here (plan 02 / 03)
    public const float StageX0 = 12f, StageX1 = 28f, StageZ0 = 25f, StageZ1 = 29f, StageH = 1.2f;   // (19:40, the board: the stage's lip 0.43 of the desk's face - his plan said 0.60)
    /// <summary>The DJ's desk (the board's hall: 55 % of the stage's width with its steps, its face 2.3 times the stage's lip,
    /// 4 : 1 - 12 m x 2.8 m on the 24 m stage), centred on the stage's front.</summary>
    public const float KonX0 = 16f, KonX1 = 24f, KonH = 2.8f, KonSchod = 2.25f;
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
    static Material ekranDj, ledZielony, ledPomarancz;                                   // (2.12 01:07) the DJ's set: its screens, play and cue
    static Material[] szklo;
    static Material fuga, szkloDrzwi, szkloBal, kafel, ziemia, welurC, orzech, blatStol, dywanObszycie, szafkaWc, skora;
    // (owner 18:55-18:58, the board side by side: "nic nie jest podobne") the board's rooms' own finishes: the corridor's dark
    // wood panels and light marble floor, the black marble of the vanities and counters in warm light, the toilets' grey
    // marble floor and violet cubicle doors
    static Material panelKor, marmurKor, marmurWc, drzwiWc, drewnoLed;
    public static int Plaszczy;
    static Material ledZloty;
    public static int Latarni, Glosnikow, Slupkow, Flaszek, Drzwi_, Kinkietow, Zeber;
    static readonly Vector3 MeanCartago03 = new Vector3(95, 91, 83), MeanDywan = new Vector3(52.8f, 46.9f, 36.8f);   // (dirty_carpet's 1K colour map, sRGB)
    // the mean colours of the two woods of the owner's list (their 1K colour maps, sRGB)
    static readonly Vector3 MeanFloorTiles06 = new Vector3(121, 111, 107), MeanStoneWall05 = new Vector3(78, 70, 58), MeanLargeSandstone01 = new Vector3(146, 133, 104);
    static readonly Vector3 MeanWisnia = new Vector3(47, 28, 15), MeanLen = new Vector3(145, 171, 205);
    static readonly Vector3 MeanBlueMetal = new Vector3(41f, 62.3f, 76.4f);                   // (Poly Haven blue_metal_plate's 1K colour map, sRGB, measured 2.12)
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
        kamien = BraxChampionsFoundation.Fotoskan("puls_kamien", "stone_wall_05", 2.6f, new Color(.10f, .088f, .08f), MeanStoneWall05);   // (20:03: near-black, warm - never grey)   // the board's dark ashlar (regular blocks)
        cegla = BraxChampionsFoundation.Fotoskan("puls_cegla", "grey_cartago_03", 4.0f, new Color(.06f, .058f, .066f), MeanCartago03);   // the black plinths
        fuga = BraxChampionsHarbour.Surface("puls_zebra_tlo", new Color(.05f, .02f, .08f), .5f, 0f, new Color(.07f, .015f, .12f));   // dark, violet only in its light       // the fluted panels' violet-lit ground
        szkloDrzwi = BraxChampionsHarbour.Surface("puls_szklo_drzwi", new Color(.16f, .10f, .22f, .38f), .05f, 0f, new Color(.10f, .03f, .18f), true);
        // (owner 1.12 17:12: "na zewnątrz te słupy szare, co to jest - żadnego szarego wykończenia, zajebista cegła ... te
        // listwy białe złote mogą być") the piers, their heads and the string courses are deep red-brown brick (the region's
        // brick cladding scan, its own colour); every line of light on the outside is gold, none white
        // (owner 1.12 17:53, of the entrance's picture: "te brązowe nie pasują, mówiłem!! Czarny marmur") THE PIERS, their heads,
        // the towers and the string courses are BLACK MARBLE - the forecourt's veined marble, near black - with the gold lines
        pilaster = BraxChampionsFoundation.Fotoskan("puls_pilaster", "large_sandstone_blocks_01", 3.2f, new Color(.91f, .87f, .76f), MeanLargeSandstone01);   // the board's light ashlar: cream (owner 19:05 "albo białe, albo kremowe ... na pewno nie szare"; 19:12 he chose this stone, no. 5 of five: "piątka mi odpowiada, ale ma być kremowe")
        ledZloty = BraxChampionsHarbour.Surface("puls_led_zloty", new Color(1f, .72f, .22f), .3f, 0f, new Color(1.9f, 1.25f, .38f));
        beton = BraxChampionsFoundation.SourceMaterial("puls_beton", "concrete_wall_008", 2.4f, new Color(.07f, .062f, .075f));        // dark panels (20:03: near-black, never grey)
        // (owner 1.12 20:03: "masz zakaz używania szarego koloru. Gdziekolwiek, globalnie ... coś a la marmur czarny") nothing
        // grey anywhere: the black of the frames, doors, trusses and of the DJ desk is black marble (it was a black METAL, which
        // the sky's reflection turned grey on every lit side), the steel black too, the roof near-black, the kerbs black marble
        dach = BraxChampionsFoundation.SourceMaterial("puls_dach", "concrete_floor_02", 2f, new Color(.07f, .065f, .075f));
        czern = BraxChampionsFoundation.Fotoskan("puls_czern", "grey_cartago_03", 2.4f, new Color(.04f, .037f, .045f), MeanCartago03);   // black marble (doors, frames, trusses, the DJ desk)
        stal = czern;                                                                                                                  // (20:03: no grey steel - the masts, rails, speaker hardware black)
        // the board's gold accents (2.12 03:22 owner: "tekstura z Poly Haven ... błyszczące się złoto prawdziwe, nie szare matowe"):
        // polished gold from Poly Haven Blue Metal Plate (zloto_polerowane.py), not ambientCG Metal048A tinted ochre
        zloto = BraxChampionsFoundation.ZlotoPolerowane("puls_zloto");
        // inside (plan 01 "ciemny gres / beton", "czarne panele", "okładzina akustyczna", "śliwkowy welur")
        // (owner 1.12 16:19, of the hall's picture: "patrz jak to wygląda, tam są tekstury? Marmury itd." - the scans were
        // there but tinted so dark, and the walls so smooth, that every face read as flat colour) THE STONE MUST SHOW: the
        // hall's floors, walls, gallery fronts, bar fronts and tops are Poly Haven's dark veined marble in large slabs
        // (grey_cartago_03: white veins that hold under a dark tint - marble_01 is almost plain; his rule of 16.11 "tylko
        // Poly Haven" rules out the black Marble016 of ambientCG)
        // (18:20, his board 1 : 1) THE HALL'S FLOOR: dark polished stone in square tiles a metre each (Poly Haven Granite
        // Tile), its colour from the club's violet light; the walls and piers matt charcoal; the galleries' fronts grey stone
        // (owner 1.12 23:38 of the cream chequer "tych na pewno nie ma być w tym kolorze"; the grey one broke his rule "zero
        // szarego"; 23:51 "Podłoga A") THE FLOORS ARE THE TABLES' AND BARS' BLACK MARBLE WITH WHITE VEINS: Nero Marquina (Poly
        // Haven Marble Rock 02 inverted, nero_marquina.py) in 1.6 m of the map, polished a little less than the tops
        posadzka = BraxChampionsFoundation.SourceMaterialMaps("puls_posadzka", "nero_marquina", "marble_rock_02", 1.6f, Color.white);
        czoloK = BraxChampionsFoundation.Fotoskan("puls_czolo_kamien", "grey_cartago_03", 4.2f, new Color(.11f, .095f, .13f), MeanCartago03);   // (20:03: black marble, no grey)   // the board's grey stone fronts
        // (owner 1.12 21:45 "czarny marmur z białymi żyłkami ... w barze też ma być, DJ ma być co innego") the bars' fronts:
        // the tables' Nero Marquina (Poly Haven Marble Rock 02 inverted), in warm light like the tables (set with blatStol)
        marmurBar = BraxChampionsFoundation.SourceMaterialMaps("puls_nero_bar", "nero_marquina", "marble_rock_02", 1.2f, Color.white);
        parkiet = BraxChampionsFoundation.SourceMaterialMaps("puls_parkiet", "nero_marquina", "marble_rock_02", 1.6f, Color.white);   // the dance floor in the same stone
        // (owner 1.12 17:31: "podłoga mogła być chyba w innym kolorze niż ściany"; 18:13: "kto kazał ci w ogóle zmieniać
        // ściany w środku na cegłę?" - the dark wood panels put on the walls at 17:31 read as brick and were never asked
        // for: gone) THE WALLS AND PIERS INSIDE ARE BLACK MARBLE, as the outside (17:53 "czarny marmur"), in the warm light
        // of the gold wall lights - black with grey veins - while the floor stays the violet-lit marble: walls and floor
        // differ in colour, not in stone
        // the board's dark walls and piers (2.12 03:22 the review, "goła czarna ściana" banned 02:37): not the charcoal concrete at
        // .075 that read as bare black, but the floor's and the bar's black marble with white veins (Nero Marquina from Poly
        // Haven Marble Rock 02), its veins a little softer on the walls
        sciana = BraxChampionsFoundation.SourceMaterialMaps("puls_sciana", "nero_marquina", "marble_rock_02", 2.4f, new Color(.78f, .78f, .8f));
        sciana.SetFloat("_BumpScale", .1f); sciana.SetFloat("_Roughness", .38f);
        sufit = BraxChampionsFoundation.SourceMaterial("puls_sufit", "concrete_wall_008", 2.4f, new Color(.09f, .085f, .10f));
        welur = BraxChampionsFoundation.Fotoskan("puls_welur", "velour_velvet", .5f, new Color(.26f, .05f, .19f), BraxChampionsFoundation.MeanVelvet);    // plum velvet, deep (04:26: it read pink)
        welurC = BraxChampionsFoundation.Fotoskan("puls_welur_c", "velour_velvet", .5f, new Color(.15f, .025f, .11f), BraxChampionsFoundation.MeanVelvet);   // (20:20) the sofas' frames and arms a shade deeper than their cushions (the board)
        dywan = BraxChampionsFoundation.Fotoskan("puls_dywan", "velour_velvet", .6f, new Color(.50f, .03f, .06f), BraxChampionsFoundation.MeanVelvet);     // the red carpet
        // (21:32 his choice, no. 2 of five: "daj dwójkę") the red carpet a real carpet scan with its pile (Poly Haven Dirty
        // Carpet, 1.5 m a tile so its rows do not repeat), red; the velvet stays the ropes'
        dywanW = BraxChampionsFoundation.Fotoskan("puls_dywan_w", "dirty_carpet", 1.5f, new Color(.50f, .03f, .06f), MeanDywan);
        dywanObszycie = BraxChampionsFoundation.Fotoskan("puls_dywan_obszycie", "velour_velvet", .3f, new Color(.28f, .02f, .04f), BraxChampionsFoundation.MeanVelvet);   // (21:20) the runner's bound edges
        blat = BraxChampionsFoundation.Fotoskan("puls_blat", "grey_cartago_03", 3.6f, new Color(.06f, .055f, .065f), MeanCartago03);               // black marble tops (20:03: they read grey)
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
        stozek = BraxChampionsFoundation.Fotoskan("puls_membrana", "rough_linen", .22f, new Color(.80f, .79f, .76f), MeanLen);   // (23:14 his choice no. 1 of three: white cones on the black - the woven fibre scan)
        // (2.12 01:42 "z czego zrobiłeś te głośniki? Co za teksturę użyłeś?") the black metal was the region's library metal, an
        // ambientCG map (Metal048A) - his rule is Poly Haven only - and the "steel" was the black marble scan, stone on steel.
        // THE BLACK METAL AND THE STEEL ARE NOW POLY HAVEN'S Blue Metal Plate (painted steel with fine scratches and scuffs)
        // painted black: the speakers' corners, handles and dust caps, the rigging, the trusses, the DJ's gear
        kopulka = BraxChampionsFoundation.Fotoskan("puls_metal_czarny", "blue_metal_plate", .6f, new Color(.06f, .056f, .064f), MeanBlueMetal);
        stal = kopulka;
        foreach (var m in new[] { obudowa, guma }) Klub(m, .8f);
        // (23:07 "te bębny w innym kolorze niż głośniki") the cones in the warm light, so their own colour reads (not washed violet)
        BraxChampionsInteriorLight.Apply(stozek, .95f); stozek.SetFloat("_SunIntensity", 0f);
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
        ekranDj = BraxChampionsHarbour.Surface("puls_ekran_dj", new Color(.05f, .09f, .16f), .2f, 0f, new Color(.20f, .45f, .85f));      // the players' and the laptop's screens
        ledZielony = BraxChampionsHarbour.Surface("puls_led_zielony", new Color(.2f, 1f, .4f), .3f, 0f, new Color(.25f, 1.1f, .4f));      // PLAY, the meters
        ledPomarancz = BraxChampionsHarbour.Surface("puls_led_pomarancz", new Color(1f, .6f, .15f), .3f, 0f, new Color(1.2f, .55f, .1f)); // CUE, the meters' peak
        asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("puls_asfalt", "clean_asphalt", 3f, Color.white);
        chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("puls_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("puls_trawa", "sparse_grass", 2f, Color.white);
        kraweznik = cegla;                                                                                                             // (20:03: black marble kerbs, not grey granite)
        roleta = BraxChampionsFoundation.SourceMaterial("puls_roleta", "painted_metal_shutter", 2.4f, new Color(.075f, .068f, .08f));   // the deliveries' roller shutters (the board's rear; 21:35 near-black - grey is banned)
        granit = BraxChampionsFoundation.Fotoskan("puls_granit", "granite_tile_04", 2f, new Color(.08f, .075f, .085f), BraxChampionsFoundation.MeanGraniteTile04);   // (21:35 grey is banned)
        // (owner 1.12 17:30, of the entrance's picture: "akurat ta kostka tu nie pasuje, może czarny marmur?") THE FORECOURT
        // AND THE WALKS ARE BLACK MARBLE: the hall's veined marble in large slabs, tinted near black, in daylight
        // (2.12 03:22 the review: the Grey Cartago at .08 still read dark grey-brown in daylight) the hall's own floor outside:
        // Nero Marquina in large slabs, honed for the street (rougher than inside)
        plac = BraxChampionsFoundation.SourceMaterialMaps("puls_plac", "nero_marquina", "marble_rock_02", 4.8f, Color.white);
        plac.SetFloat("_BumpScale", .15f); plac.SetFloat("_Roughness", .55f);
        farba = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("puls_farba", new Color(.95f, .95f, .93f), .6f, 0f));
        // a club is dim, but nothing in it is black for want of light: the interior light on everything inside
        foreach (var m in new[] { dywan, czern, stal })                                  // (the gold keeps its own reflection: ZlotoPolerowane)
            BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
        // (owner 1.12 04:26 "to na pewno nie wygląda tak, jak ma wyglądać": the hall read grey) THE CLUB'S OWN LIGHT: his
        // board's hall is lit by violet LED from above and its magenta bounce off the floor, not by a white room's light -
        // the surfaces of the hall take that as their irradiance (the shader has no GI: per material, as InteriorLight)
        Klub(parkiet, 1.15f, KlubPodlogaNiebo); Klub(posadzka, 1.0f, KlubPodlogaNiebo); Klub(sufit, 1.1f); Klub(blat, 1.3f); Klub(czoloK, 1.0f);
        // the black marble of the walls stands in the warm light of the gold wall lights, not in the floor's violet
        BraxChampionsInteriorLight.Apply(sciana, .75f); sciana.SetFloat("_SunIntensity", 0f);
        // the hall's carpet: its own warm light, without the sun as well
        foreach (var m in new[] { dywanW, dywanObszycie }) { BraxChampionsInteriorLight.Apply(m, 1.0f); m.SetFloat("_SunIntensity", 0f); }
        Klub(welur, .85f); Klub(welurC, .85f);                                          // plum stays plum in violet light (warm light browned it)
        foreach (var m in new[] { kamien, cegla, pilaster, beton, dach, plac }) BraxChampionsInteriorLight.Facade(m);
        pilaster.SetColor("_SkyColor", new Color(.80f, .77f, .70f));                    // (19:12 "kremowe, nie szare": the shade under the blue sky read grey)
        foreach (var m in new[] { fuga, szkloDrzwi }) { m.SetFloat("_SunIntensity", .35f); EditorUtility.SetDirty(m); }
        // the galleries' glass balustrades (the board): clear glass, a faint violet in it
        szkloBal = BraxChampionsHarbour.Surface("puls_szklo_bal", new Color(.70f, .66f, .80f, .16f), .05f, 0f, new Color(.05f, .02f, .09f), true);
        szkloBal.SetFloat("_SunIntensity", 0f); EditorUtility.SetDirty(szkloBal);
        // the toilets' walls: large dark stone tiles (the board)
        kafel = BraxChampionsFoundation.Fotoskan("puls_wc_kafel", "granite_tile", 3.2f, new Color(.085f, .07f, .06f), BraxChampionsFoundation.MeanGraniteTile);   // (the board: warm dark stone; 21:35 grey is banned)
        ziemia = BraxChampionsFoundation.SourceMaterial("puls_ziemia", "brown_mud_leaves_01", .6f, new Color(.45f, .38f, .32f));   // soil with leaves in the planters
        orzech = BraxChampionsFoundation.SourceMaterial("puls_orzech", "smoked_walnut_veneer", .9f, new Color(.22f, .145f, .105f));   // (20:53) the tables' turned walnut legs and aprons
        // (21:03 "na stolikach czarny marmur ... z białymi dodatkami"; 21:04 "jaki ten blat jest?" - it read as violet plastic)
        // black marble with white veins: Poly Haven's Marble Rock 02 inverted (nero_marquina.py), polished - its normal flattened
        blatStol = BraxChampionsFoundation.SourceMaterialMaps("puls_nero", "nero_marquina", "marble_rock_02", .9f, Color.white);
        blatStol.SetFloat("_BumpScale", .1f); blatStol.SetFloat("_Roughness", .35f); EditorUtility.SetDirty(blatStol);
        // (owner 1.12 23:55 of the corridor's cherry panels "ściana korytarza jest brzydka ogólnie", his choice no. 4 of four:
        // black) the corridor's wall panels are the black stone of the doors and frames (Poly Haven Grey Cartago 03 in black),
        // the panels and their joints kept; (23:59 "ta ściana nie ma żadnej tekstury" - at .04 the stone was lost on the phone)
        // as black as the WC's black marble (.09), where the stone's veins still show
        panelKor = BraxChampionsFoundation.Fotoskan("puls_panel_czarny", "grey_cartago_03", 1.2f, new Color(.09f, .085f, .095f), MeanCartago03);
        marmurKor = BraxChampionsFoundation.Fotoskan("puls_marmur_jasny", "marble_01", 2.4f, new Color(.76f, .74f, .71f), BraxChampionsFoundation.MeanMarble01);   // (the board: light polished marble, quiet veins)
        marmurWc = BraxChampionsFoundation.Fotoskan("puls_marmur_wc", "grey_cartago_03", 2.4f, new Color(.09f, .085f, .095f), MeanCartago03);   // (20:03: black marble, no grey)   // (the board: dark grey polished marble)
        foreach (var m in new[] { panelKor, marmurKor, marmurWc }) { BraxChampionsInteriorLight.Apply(m, .95f); m.SetFloat("_SunIntensity", 0f); }
        // (23:21 "czy wszędzie są tekstury": the cubicle doors were a flat colour) the board's violet doors as violet-stained
        // lacquered wood - Poly Haven's Lacquered Cherry Wood, its grain under the stain
        drzwiWc = BraxChampionsFoundation.Fotoskan("puls_drzwi_wc", "lacquered_cherry_wood", 1.2f, new Color(.13f, .05f, .17f), MeanWisnia);
        BraxChampionsInteriorLight.Apply(drzwiWc, .95f); drzwiWc.SetFloat("_SunIntensity", 0f);
        // the VIP wall's slats and lattice ground: wood lit warm from behind (the board: golden-brown, glowing)
        drewnoLed = BraxChampionsHarbour.Surface("puls_drewno_led", new Color(.42f, .24f, .11f), .45f, 0f, new Color(.42f, .22f, .08f));
        BraxChampionsInteriorLight.Apply(kafel, .8f); kafel.SetFloat("_SunIntensity", 0f);
        // (21:42 "umywalki to kpina ... brać zrobione dobre, zaakceptowane") the WC vanity's cabinet: the arena changing rooms' accepted
        // one - Poly Haven teak veneer smoked dark (A1 athletes: teak cabinet, dark stone top, the region's basin, gold taps)
        szafkaWc = BraxChampionsFoundation.SourceMaterial("puls_wc_szafka", "teak_veneer", 1.2f, new Color(.40f, .27f, .18f));
        szafkaWc.SetFloat("_Roughness", .38f); EditorUtility.SetDirty(szafkaWc);
        // (22:55 "obite skórą") the club armchairs' black leather: Poly Haven's leather (the E1 stool's), a soft sheen
        skora = BraxChampionsFoundation.LibraryLeather("puls_skora_czarna", Color.white);
        BraxChampionsInteriorLight.Apply(skora, 1.4f); skora.SetFloat("_SunIntensity", 0f);   // (black on the dark balcony: more of the warm light, so its sheen and buttons read)
        skora.SetFloat("_Roughness", .30f); EditorUtility.SetDirty(skora);
        marmurBar.SetFloat("_BumpScale", .1f); marmurBar.SetFloat("_Roughness", .35f); EditorUtility.SetDirty(marmurBar);
        foreach (var pod in new[] { posadzka, parkiet }) { pod.SetFloat("_BumpScale", .1f); pod.SetFloat("_Roughness", .40f); EditorUtility.SetDirty(pod); }
        foreach (var m in new[] { orzech, ziemia, blatStol, szafkaWc, marmurBar }) { BraxChampionsInteriorLight.Apply(m, .95f); m.SetFloat("_SunIntensity", 0f); }   // (20:53) the tables' walnut, the planters' soil; (21:06) the tables' marble in warm light, not the club's violet (its white veins read violet)
        BraxKatalog.Materials();
    }

    public static readonly Color KlubNiebo = new Color(.56f, .26f, 1f), KlubZiemia = new Color(.86f, .24f, .78f);
    /// <summary>(owner 18:57, the hall beside the board: its floor read violet; the board's is dark grey stone with violet
    /// in its shine) the floors' light from above: grey with a violet cast.</summary>
    public static readonly Color KlubPodlogaNiebo = new Color(.58f, .55f, .66f);
    static void Klub(Material m, float moc) => Klub(m, moc, KlubNiebo);
    static void Klub(Material m, float moc, Color niebo)
    {
        if (!m) return;
        m.SetColor("_SkyColor", niebo); m.SetColor("_GroundColor", KlubZiemia); m.SetFloat("_AmbientIntensity", moc);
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
        ZestawowButelek = TrojkatyButelek = LampyWlasciciela = Fotele = PolekButelek = 0; butelkiTri = -1; butelkiSrc = null;
        Lampy = Miejsc = Loz = Przesel = Lamel = Hokerow = RegalyWlasciciela = Butelek = Roslin = Palm = Flag = Snopow = Sof = Nowa = Latarni = Glosnikow = Slupkow = Flaszek = Drzwi_ = Kinkietow = Zeber = Plaszczy = 0;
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
                  " balustradeBays=" + Przesel + " slats=" + Lamel + " stools=" + Hokerow + " balconyArmchairs=" + Fotele + " ownerBackBars=" + RegalyWlasciciela + " ownerBottleSets=" + ZestawowButelek + " (" + TrojkatyButelek + " tris) ownerBarLamps=" + LampyWlasciciela + " bottles=" + Butelek +
                  " plants=" + Roslin + " palms=" + Palm + " beams=" + Snopow + " sofas=" + Sof + " novaModels=" + Nowa + " carParkLamps=" + Latarni + " speakers=" + Glosnikow + " ownerSpeakers=" + GlosnikowWlasciciela + " ropePosts=" + Slupkow + " barBottles=" + Flaszek + " doors=" + Drzwi_ + " hallWallLights=" + Kinkietow + " flags=" + Flag + " ledFloor=" + BraxChampionsPulsEfekty.ParkietLedow + " lights=" + Lampy + " triangles=" + Trojkaty + " colliders=" + Kolizje + " (owner 1.12 03:56, his plan)");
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
        b.BoxMinMax(dywanW, cx - 1.5f, cx + 1.5f, FFL0, FFL0 + .012f, Z0 + .5f, wz0);   // (21:32) the same carpet as inside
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
    /// <summary>(2.12 00:10 "tam nic nie jest wykończone") a wall's face clad in the corridor's black stone panels: 0.4 m wide, black
    /// joints of 12 mm, 3 cm proud, floor to ceiling; over an opening (u0, u1, head) only above its head. Along X: the face is
    /// the plane z = plane, the panels stand on its side `s` (+1 / -1); along Z the same with x. PLAN units, y metres.</summary>
    static void Okladzina(BraxChampionsMeshBatch b, bool wzdluzX, float plane, float s, float a, float e, float y1, params (float u0, float u1, float h)[] otwory)
    {
        float w0 = Mathf.Min(plane, plane + s * .03f), w1 = Mathf.Max(plane, plane + s * .03f);
        void Pas(float u0, float u1, float ya, float yb)
        {
            if (u1 - u0 < .005f || yb - ya < .01f) return;
            if (wzdluzX) B(b, panelKor, u0, u1, ya, yb, w0, w1); else B(b, panelKor, w0, w1, ya, yb, u0, u1);
        }
        for (float u = a + .02f; u < e - .02f; u += .4f / Skala)
        {
            float u1 = Mathf.Min(u + .4f / Skala - .008f, e - .02f);
            var cuts = new List<float> { u, u1 };
            foreach (var o in otwory) { if (o.u0 > u && o.u0 < u1) cuts.Add(o.u0); if (o.u1 > u && o.u1 < u1) cuts.Add(o.u1); }
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float p = cuts[i], q = cuts[i + 1], mid = (p + q) * .5f, y0 = 0f;
                foreach (var o in otwory) if (mid > o.u0 && mid < o.u1) y0 = o.h;
                Pas(p, q, y0, y1 - .02f);
            }
        }
    }
    /// <summary>Okladzina on any storey: the panels from yb (metres over FFL0) to y1, an opening's head counted from yb.</summary>
    static void OkladzinaY(BraxChampionsMeshBatch b, bool wzdluzX, float plane, float s, float a, float e, float yb, float y1, params (float u0, float u1, float h)[] otwory)
    {
        float w0 = Mathf.Min(plane, plane + s * .03f), w1 = Mathf.Max(plane, plane + s * .03f);
        for (float u = a + .02f; u < e - .02f; u += .4f / Skala)
        {
            float u1 = Mathf.Min(u + .4f / Skala - .008f, e - .02f);
            var cuts = new List<float> { u, u1 };
            foreach (var o in otwory) { if (o.u0 > u && o.u0 < u1) cuts.Add(o.u0); if (o.u1 > u && o.u1 < u1) cuts.Add(o.u1); }
            cuts.Sort();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float pa = cuts[i], qa = cuts[i + 1], mid = (pa + qa) * .5f, ya = yb;
                foreach (var o in otwory) if (mid > o.u0 && mid < o.u1) ya = yb + o.h;
                if (qa - pa < .005f || y1 - .02f - ya < .01f) continue;
                if (wzdluzX) B(b, panelKor, pa, qa, ya, y1 - .02f, w0, w1); else B(b, panelKor, w0, w1, ya, y1 - .02f, pa, qa);
            }
        }
    }

    /// <summary>A FLIGHT OF STAIRS as built (owner 2.12 03:12-03:14 "Ty to nazywasz schodami? ... zrób porządne schody"):
    /// PLAN X xa..xb, from zs (its foot, at ys) to ze, n steps of `rise` (18-19 cm) on treads of 30 cm, 2.25 m wide. Every
    /// step a solid block of the floor's black marble (closed riser, tread), a gold nosing strip on its edge, a warm step
    /// light at its riser's foot; both sides a stringer in the bar's marble from the steps down to a smooth sloped underside
    /// 22 cm under them (no stepped slats from below); on the open side (`otwartaLewa`: X xa, else X xb) a glass balustrade
    /// side-mounted on the stringer, gold posts every 1.2 m, a gold rail 0.95 m over the nosings, a violet line along the
    /// stringer's foot; on the other side a gold wall rail 0.9 m on brackets. yf = the storey's floor (the underside stops
    /// there).</summary>
    static void Bieg(BraxChampionsMeshBatch b, bool prawa, float xa, float xb, float zs, float ze, float ys, int n, float rise, bool otwartaLewa, float yf)
    {
        float M(float x) => prawa ? PW - x : x;
        void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y0, y1, Mathf.Min(z0, z1), Mathf.Max(z0, z1));
        void Q2(Material m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) { b.Quad(m, p0, p1, p2, p3); b.Quad(m, p3, p2, p1, p0); }
        float dir = Mathf.Sign(ze - zs), L = Mathf.Abs(ze - zs), H = n * rise;
        float Pod(float z) => Mathf.Max(yf, ys + Mathf.Abs(z - zs) / L * H - .22f);              // the underside
        float Nos(float z) => ys + rise + (Mathf.Abs(z - zs) - Tread) / Tread * rise;            // the line over the nosings
        for (int i = 0; i < n; i++)
        {
            float z0 = zs + dir * i * Tread, z1 = zs + dir * (i + 1) * Tread, yt = ys + (i + 1) * rise;
            Bx(posadzka, xa + .004f, xb - .004f, yt - rise, yt, z0, z1);                         // the step
            Bx(zloto, xa + .02f, xb - .02f, yt - .02f, yt + .003f, z0 - dir * .004f, z0 + dir * .02f);   // the gold nosing
            Bx(ledCieply, xa + .05f, xb - .05f, yt - rise + .01f, yt - rise + .022f, z0 - dir * .005f, z0);   // the step light
            foreach (float x in new[] { xa, xb })                                                  // the stringers
                Q2(marmurBar, P(M(x), Pod(z0), z0), P(M(x), Pod(z1), z1), P(M(x), yt, z1), P(M(x), yt, z0));
        }
        Q2(marmurBar, P(M(xa), Pod(zs), zs), P(M(xb), Pod(zs), zs), P(M(xb), Pod(ze), ze), P(M(xa), Pod(ze), ze));   // the underside
        // the open side: glass side-mounted on the stringer, gold posts and rail; the violet line along the stringer's foot
        float xo = otwartaLewa ? xa - .015f : xb + .015f, xw = otwartaLewa ? xb + .035f : xa - .035f;
        float za = zs + dir * Tread * .5f, zb = ze - dir * Tread * .5f;
        int np = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(zb - za) * Skala / 1.2f));
        for (int k = 0; k <= np; k++)
        {
            float z = Mathf.Lerp(za, zb, (float)k / np);
            b.Tube(zloto, P(M(xo), Nos(z) - rise - .05f, z), P(M(xo), Nos(z) + .95f, z), .02f, 8);
            if (k < np)
            {
                float zn = Mathf.Lerp(za, zb, (k + 1f) / np), g = dir * .03f;
                Q2(szkloBal, P(M(xo), Nos(z + g) - rise - .02f, z + g), P(M(xo), Nos(zn - g) - rise - .02f, zn - g), P(M(xo), Nos(zn - g) + .9f, zn - g), P(M(xo), Nos(z + g) + .9f, z + g));
            }
        }
        b.Tube(zloto, P(M(xo), Nos(za) + .95f, za), P(M(xo), Nos(zb) + .95f, zb), .025f, 10);
        b.Tube(ledFiolet, P(M(otwartaLewa ? xa - .004f : xb + .004f), Pod(za) + .04f, za), P(M(otwartaLewa ? xa - .004f : xb + .004f), Pod(zb) + .04f, zb), .01f, 6);
        // the wall rail on the middle wall, on three brackets
        b.Tube(zloto, P(M(xw), Nos(za) + .9f, za), P(M(xw), Nos(zb) + .9f, zb), .022f, 10);
        float xs = otwartaLewa ? xb + .004f : xa - .004f;
        for (int k = 0; k < 3; k++) { float z = Mathf.Lerp(za, zb, (k + .5f) / 3f); b.Tube(zloto, P(M(xs), Nos(z) + .86f, z), P(M(xw), Nos(z) + .88f, z), .008f, 6); }
    }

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
        // (owner 2.12 00:28 "podłoga jest świecąca, mruga ... kwadraciki ... zmieniają kolory") R1's LED DANCE FLOOR, NOVA's own
        // (BraxChampionsPulsEfekty.ParkietLed: shader Braxhorn/NovaParkiet on R1's beat) of 1 m tiles before the DJ; (00:40 "ten
        // kwadrat zrobić dużo większy", 00:41 "ta impreza jest większa niż tamta, dużo", 00:46 "większe nie znaczy szersze")
        // A SQUARE 18 x 18 m: X 14..26, Z 11.9..23.9 (to the stage's steps at Z 24), under the mirror ball (Z 16.5) - 324 m2,
        // R1's NOVA has 9.5 x 9 m (85 m2) in a hall of 370 m2, this hall's floor is 860 m2. The board's pulse line in the
        // floor moved before it (see the hall's floor). Flush on the black marble, a gold frame 6 cm wide and 2 cm high
        // (R1's is steel - no grey here)
        {
            const float lx0 = 14f, lx1 = 26f, lz0 = 11.9f, lz1 = 23.9f, ly = .0068f;
            var sr = P(20f, 0f, (lz0 + lz1) * .5f) * K;
            var led = BraxChampionsPulsEfekty.ParkietLed(korzen ? korzen.TransformPoint(sr) : sr, 1f * K);
            if (led) b.QuadUV(led, P(lx0, ly, lz0), P(lx0, ly, lz1), P(lx1, ly, lz1), P(lx1, ly, lz0), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));   // facing up
            float r = .06f / Skala;
            foreach (var (xa, xb, za, zb) in new[] { (lx0 - r, lx1 + r, lz0 - r, lz0), (lx0 - r, lx1 + r, lz1, lz1 + r), (lx0 - r, lx0, lz0, lz1), (lx1, lx1 + r, lz0, lz1) })
                B(b, zloto, xa, xb, .006f, .026f, za, zb);
        }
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
            // (owner 7.12 23:02 "ścianki ... są przejścia i szatnia jest otwarta dla każdego": on the ground floor this
            // doorway led from the stairs straight into the cloakroom (left) and the guards' room (right) - an open way
            // in behind the counter. A black double door PERSONEL, shut for good, as the stage's. The upper floors' doorways
            // stay open: they are the way from the stairs to the galleries.)
            if (p == 0) Drzwi(b, false, c, .2f, 3f, 4.6f, y0, 2.3f, prawa ? 1 : -1, "PERSONEL", true, false, false, czern, false);
            float d0 = Mathf.Min(M(5.5f), M(6.7f)), d1 = Mathf.Max(M(5.5f), M(6.7f));
            Mur(b, sciana, true, 7f, .2f, Mathf.Min(M(Wall), M(7.2f)), Mathf.Max(M(Wall), M(7.2f)), y0, y1, (d0, d1, 2.3f));
        }
        // (2.12 03:12 owner: "Ty to nazywasz schodami?" - the risers stood a step too low, under the treads: floating slats
        // with gaps, a stepped underside, a bare steel tube for a rail, a black room without a light) the stairwell's walls in
        // the corridor's black stone panels, storey by storey, and a lamp over each landing
        for (int p = 0; p < 3; p++)
        {
            float y0 = Levels[p] - FFL0, y1 = p < 2 ? Levels[p + 1] - FFL0 - Slab : H;
            float sx = prawa ? -1f : 1f, d0 = Mathf.Min(M(5.5f), M(6.7f)), d1 = Mathf.Max(M(5.5f), M(6.7f));
            float xa = Mathf.Min(M(Wall), M(7f)), xe = Mathf.Max(M(Wall), M(7f));
            OkladzinaY(b, false, M(Wall), sx, Wall, 7f, y0, y1);                                           // the outer side wall
            OkladzinaY(b, true, Wall, 1f, xa, xe, y0, y1);                                                 // the front wall
            OkladzinaY(b, false, M(7f), -sx, Wall, 7f, y0, y1, (3f, 4.6f, 2.3f));         // to the cloakroom / guards
            OkladzinaY(b, true, 7f, -1f, xa, xe, y0, y1, (d0, d1, 2.3f));                                  // to the hall
        }
        for (int p = 0; p < 2; p++)
        {
            float y0 = Levels[p] - FFL0, rise = (Levels[p + 1] - Levels[p]) / Risers[p]; int pol = Risers[p] / 2;
            float zA1 = StairZ + pol * Tread, yL = y0 + pol * rise;
            // flight A (up, +Z, X 3.8..5.3, open on its X 5.3 side) and flight B (up, -Z, X 2.2..3.7, open on its X 2.2
            // side): solid black marble flights - closed risers, a gold nosing and a warm step light on every step, a
            // smooth underside, a glass balustrade with a gold rail on the open side, a gold wall rail on the middle wall
            Bieg(b, prawa, 3.8f, 5.3f, StairZ, zA1, y0, pol, rise, false, y0);
            Bieg(b, prawa, 2.2f, 3.7f, zA1, StairZ, yL, Risers[p] - pol, rise, true, y0);
            // the landing (to the room's back wall), its slab in the same marble
            Bx(posadzka, 2.2f, 5.3f, yL - .04f, yL, zA1, WellZ1); Bx(marmurBar, 2.2f, 5.3f, yL - .2f, yL - .04f, zA1, WellZ1);
            Bx(zloto, 2.2f, 5.3f, yL - .012f, yL + .003f, zA1 - .004f, zA1 + .02f);                         // its gold nosing
            W.KolizjaMM(Mathf.Min(PX(M(2.2f)), PX(M(5.3f))) * K, Mathf.Max(PX(M(2.2f)), PX(M(5.3f))) * K, (FFL0 + yL - .2f) * K, (FFL0 + yL) * K, PZ(zA1) * K, PZ(WellZ1) * K);
            // the walking slopes
            W.Rampa(P(M(4.55f), yL, zA1) * K, P(M(4.55f), y0, StairZ) * K, FlightW * Skala * K);
            W.Rampa(P(M(2.95f), y0 + Risers[p] * rise, StairZ) * K, P(M(2.95f), yL, zA1) * K, FlightW * Skala * K);
            // the middle wall between the flights in the same marble under a gold cap
            float yw = yL + pol * rise + 1.0f;
            Bx(marmurBar, 3.7f, 3.8f, y0, yw, StairZ, zA1); Bx(zloto, 3.69f, 3.81f, yw, yw + .02f, StairZ, zA1);
            // a lamp over the landing
            W.Lampa("PULS | schody " + (prawa ? "S2" : "S1") + " (półpiętro " + (p + 1) + ")", P(M(3.75f), yL + 2.2f, 5.9f) * K, 1.0f, 8f * K, new Color(1f, .9f, .78f)); Lampy++;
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
    /// <summary>(owner 19:12, his board: "ten filar ... jest narożny") the front measured again on the board: a light corner
    /// tower at each end (12.5 % of the front, wrapped round the corner), a violet bay (10 %), the centre block (55 %); the
    /// heights from the same picture: the centre 19.8 m, the towers 0.89 of it, the bays 0.85.</summary>
    public const float HA = 16.0f, HB = 16.8f, HP = 17.6f, HC = 19.8f, Cokol = 1.2f, Wneka0 = 4.1f, Portal = 4.8f;
    public const float FL0 = 0f, FL1 = 5f, RB0 = 5f, RB1 = 9f, CB0 = 9f, CB1 = 31f;
    public const float PortalX0 = 15.5f, PortalX1 = 24.5f;
    const float Ok = .12f;                                                              // the cladding's thickness (plan)
    /// <summary>(owner 18:56, of the pictures side by side: "z zewnątrz budynek ma inny kształt w ogóle ... ten budynek nie
    /// jest kwadratowy") the board's front is volumes, not a clad box: the centre block stands 2.4 m out of the wall line
    /// (PSr), the corner towers 1.8 m out (PFil, wrapped round the corner), the side towers 1.2 m and the side
    /// exit's block 1.5 m (PBok, PBlok); the violet bays stay in the wall line - so each has its own roof line.</summary>
    public const float PSr = 1.6f, PFil = 1.2f, PBok = .4f, PBlok = 1.0f;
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
        Bf(b, f, ledFiolet, u0, u1, top - .12f, top - .01f, Ok + .08f, Ok + .095f);     // (the board: a bold violet line under the coping)
        Bf(b, f, ledFiolet, u0, u1, top - .58f, top - .53f, Ok + .07f, Ok + .085f);
    }

    static void Elewacje(BraxChampionsMeshBatch b)
    {
        float Hroof = RoofT - FFL0;
        // ---- FRONT, symmetric about X 20 (the board's left half measured, mirrored)
        foreach (bool prawa in new[] { false, true })
        {
            float M(float x) => prawa ? PW - x : x;
            void Fb(Material m, float x0, float x1, float y0, float y1, float w0, float w1, bool kol = false) => Bf(b, 0, m, M(x0), M(x1), y0, y1, w0, w1, kol);
            // the bay: dark stone behind violet triangles from 4.1 m, a black plinth, a violet line under its black coping
            Fb(kamien, RB0, RB1, 0f, HB, 0f, Ok);                                         // (behind the triangles, unseen)
            float rb0 = Mathf.Min(M(RB0 + .15f), M(RB1 - .15f)), rb1 = Mathf.Max(M(RB0 + .15f), M(RB1 - .15f));
            Fasety(b, rb0, rb1, .12f, HB - .25f, -Ok);                                   // (19:33 "od góry do dołu")
            Fb(ledFiolet, RB0, RB1, HB - .05f, HB - .01f, Ok, Ok + .02f); Fb(czern, RB0, RB1, HB, HB + .08f, 0f, Ok + .06f);
            // the corner tower: light ashlar, its front face 5 units (7.5 m) 1.8 m out of the wall, wrapped round the corner
            // (the side's first pier is its other face, as tall), its cap at 17.6 m, a pair of wall lights at 7.5 m
            Filar(b, 0, Mathf.Min(M(-Ok - PBok), M(FL1)), Mathf.Max(M(-Ok - PBok), M(FL1)), HP, PFil, 7.5f, 2);
        }
        // the centre block (2.4 m out): dark stone, his mural over its whole face, the glazed portal cut out of its foot
        float sr = Ok + PSr;                                                            // the block's face, plan units out of the wall line
        Bf(b, 0, kamien, CB0, PortalX0, 0f, HC, 0f, sr, true); Bf(b, 0, kamien, PortalX1, CB1, 0f, HC, 0f, sr, true);
        Bf(b, 0, kamien, PortalX0, PortalX1, Portal, HC, 0f, sr);
        Bf(b, 0, cegla, CB0, PortalX0 - .7f, 0f, 1.0f, sr, sr + .05f); Bf(b, 0, cegla, PortalX1 + .7f, CB1, 0f, 1.0f, sr, sr + .05f);
        Bf(b, 0, czern, CB0 - .08f, CB1 + .08f, HC - .5f, HC, sr, sr + .4f);            // its coping, a violet line on its top edge
        Bf(b, 0, ledFiolet, CB0 - .08f, CB1 + .08f, HC - .05f, HC - .01f, sr + .4f, sr + .42f);
        Bf(b, 0, czern, CB0 - .08f, CB1 + .08f, HC - .05f, HC + .04f, 0f, sr + .4f);    // the roof of the block's top
        // the vestibule between the glass and the wall: the hall's stone floor 8 mm over the forecourt, warm downlights
        B(b, posadzka, PortalX0, PortalX1, .002f, .008f, -sr, 0f);
        for (float x = PortalX0 + 1f; x < PortalX1 - .5f; x += 1.75f)
            b.Cylinder(ledCieply, P(x, Portal - .006f, -sr * .5f), .09f, .006f, 12);
        float zs = -sr;
        var front = Obraz("mural_front");
        if (front)
        {
            // (owner 17:03, his picture of the entrance) HIS MURAL IS THE CENTRE BLOCK'S FACE: 27.5 x 18.2 m from the plinth
            // to the coping, never stretched - its middle 86 % (16 : 9 cut to the block's 1.51 : 1), the portal cut out
            float fx0 = CB0, fx1 = CB1, fy0 = 1.0f, fy1 = HC - .5f, fz = zs - .015f;
            float A = (fx1 - fx0) * Skala / (fy1 - fy0), f = Mathf.Min(1f, A / (16f / 9f)), u0 = (1f - f) * .5f, g = Mathf.Min(1f, 16f / 9f / A), v0 = (1f - g) * .5f;
            void Q(float xa, float xb, float ya, float yb)
            {
                Vector2 U(float x, float y) => new Vector2(u0 + f * (x - fx0) / (fx1 - fx0), v0 + g * (y - fy0) / (fy1 - fy0));
                b.QuadUV(front, P(xb, yb, fz), P(xb, ya, fz), P(xa, ya, fz), P(xa, yb, fz), U(xb, yb), U(xb, ya), U(xa, ya), U(xa, yb));
            }
            Q(fx0, PortalX0, fy0, fy1); Q(PortalX1, fx1, fy0, fy1); Q(PortalX0, PortalX1, Portal, fy1);
            // the row of black wall-wash lamps under the coping (his picture)
            for (float x = CB0 + 1.05f; x < CB1 - .5f; x += 2.3f) { B(b, czern, x - .12f, x + .12f, HC - .72f, HC - .55f, zs - .55f, zs); B(b, ledZloty, x - .09f, x + .09f, HC - .74f, HC - .72f, zs - .52f, zs - .2f); }
        }
        else
        {
            float w = BraxChampionsLetters3D.Text(b, ledBialy, czern, "PULS", P(20f, 11.2f, zs), 180f, 2.4f * Skala, .16f, .14f, 0f) / Skala;
            Puls(b, 20f - w * .5f - 5.2f, 20f - w * .5f - .4f, 13f, zs - .04f, 2.4f); Puls(b, 20f + w * .5f + .4f, 20f + w * .5f + 5.2f, 13f, zs - .04f, 2.4f);
        }
        // THE PORTAL (the board: glass doors in black frames, three bays; violet light inside): the double doors X 17..23
        // stand open inwards, fixed glass either side (X 15.5..17, 23..24.5), a glass transom over all, black mullions
        float zg = -sr - .02f;
        foreach (float mx in new[] { PortalX0, DoorX0, 19f, 21f, DoorX1, PortalX1 })
            KB(b, czern, mx - .05f, mx + .05f, 0f, Portal, zg - .06f, zg + .06f);
        B(b, czern, PortalX0, PortalX1, DoorH - .05f, DoorH + .05f, zg - .06f, zg + .06f); B(b, czern, PortalX0, PortalX1, Portal - .08f, Portal, zg - .06f, zg + .06f);
        foreach (var (x0, x1) in new[] { (PortalX0 + .05f, DoorX0 - .05f), (DoorX1 + .05f, PortalX1 - .05f) })
        {
            KB(b, szkloDrzwi, x0, x1, .02f, DoorH - .05f, zg - .006f, zg + .006f);
            B(b, czern, x0, x1, 0f, .2f, zg - .05f, zg + .05f);
        }
        B(b, szkloDrzwi, PortalX0 + .05f, PortalX1 - .05f, DoorH + .05f, Portal - .08f, zg - .006f, zg + .006f);
        // (21:31 "drzwi wszystkie otwierane prawidłowo") three pairs of glass doors that open as the guest walks up (they stood
        // open as fixed leaves): 2 x 1.42 m each, 4.35 m high, black frames round violet glass, long gold pulls
        foreach (var (u0, u1) in new[] { (DoorX0 + .05f, 19f - .05f), (19f + .05f, 21f - .05f), (21f + .05f, DoorX1 - .05f) })
            Drzwi(b, true, zg - .06f, .12f, u0, u1, 0f, DoorH - .05f, 1, null, false, true);
        // the canopy: a black slab 1 m deep-faced with two violet lines, five warm panels in its soffit, 2.8 units out
        float c0 = -sr, c1 = c0 - 2.8f, yc0 = Portal + .5f, yc1 = Portal + 1.5f;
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
            // (owner 19:19-19:20 "widzisz te filary, jakie są szerokie? ... robisz jakąś analizę, obliczenia?") the side measured on
            // the board in pixels: a bay 130 px, a pier 35-60 px (0.45 of a bay), the exit's block 280 px (2.15 bays) - over the
            // side's 32 units: bays 3.25 (4.9 m), piers 1.45 (2.2 m) 0.6 m out, the block 7 (10.5 m)
            foreach (var (u0, u1) in new[] { (-Ok, 2.4f), (5.65f, 7.1f), (10.35f, 11.8f), (15.05f, 16.5f) }) Filar(b, f, u0, u1, u0 < 0f ? HP : HA + 1.2f, PBok, 5.5f, u0 < 0f ? 2 : 1);   // (the first: the corner tower's side face)
            // (owner 19:15 "między filarami mają być te fioletowe"; 19:33 "od góry do dołu ... te między filarami, co są
            // wszystkie") between all the side's towers the front's violet triangles from the ground to the violet line
            // under the black coping at the roof's line - no stone under them
            foreach (var (u0, u1) in new[] { (2.4f, 5.65f), (7.1f, 10.35f), (11.8f, 15.05f), (16.5f, 19.75f), (26.75f, 30f) })
            {
                FasetyF(b, f, u0 + .15f, u1 - .15f, .12f, HA - .25f, Ok);                    // (19:33: all of them, the ground to the coping)
                Bf(b, f, ledFiolet, u0, u1, HA - .12f, HA - .01f, Ok, Ok + .02f);
                Zeber++;
            }
            // the wide block round the side exit (Z 23.2..24.8): the side's tallest volume, 1.5 m out; the exit a niche in it
            float hb = HA + 2.4f, wb = Ok + PBlok;
            Bf(b, f, cegla, 19.7f, 23.0f, 0f, Cokol, Ok, wb + .06f, true); Bf(b, f, cegla, 25.0f, 26.8f, 0f, Cokol, Ok, wb + .06f, true);
            Bf(b, f, pilaster, 19.75f, 23.0f, Cokol, hb - .6f, Ok, wb, true); Bf(b, f, pilaster, 25.0f, 26.75f, Cokol, hb - .6f, Ok, wb, true);
            Bf(b, f, pilaster, 23.0f, 25.0f, 3.05f, hb - .6f, Ok, wb);
            Bf(b, f, pilaster, 19.69f, 26.81f, hb - .6f, hb, Ok, wb + .06f);
            Bf(b, f, ledCieply, 19.69f, 26.81f, hb - .035f, hb - .005f, wb + .06f, wb + .075f);
            Bf(b, f, czern, 19.67f, 26.83f, hb, hb + .08f, Ok, wb + .09f);
            KinkietF(b, f, 21.375f, 5.5f, wb); KinkietF(b, f, 25.875f, 5.5f, wb);
            Bf(b, f, kamien, 23.0f, 25.0f, 2.4f, 3.05f, Ok, Ok + .06f); Bf(b, f, kamien, 23.0f, 23.2f, 0f, 2.4f, Ok, Ok + .06f); Bf(b, f, kamien, 24.8f, 25.0f, 0f, 2.4f, Ok, Ok + .06f);
            // (21:31) the exit's door is its leaves, which open (Drzwi below), not a slab on the face
            Bf(b, f, czern, 23.0f, 25.0f, 2.95f, 3.05f, Ok + .06f, wb);                   // its soffit
            Bf(b, f, czern, 22.8f, 25.2f, 3.05f, 3.3f, wb, wb + .75f); Bf(b, f, ledCieply, 23.0f, 25.0f, 3.03f, 3.05f, wb + .15f, wb + .7f);
            Filar(b, f, 30f, PD, HA + 1.2f, PBok, 5.5f, 1);
        }
        // ---- BACK (the board's car park view) - (owner 1.12 23:04-23:08: the long back wall was one bare black plane, "do
        // poprawy") built as the sides are: the dark stone face and its plinth, seven light stone piers 1.45 units (2.2 m)
        // proud 0.6 m with their wall lights, the front's violet faceted panels between them from the ground to the violet
        // line under the coping - over the delivery door (X 3-5.4) and the two roller shutters (X 14.6-17.5, 22.6-25.5) only
        // from above their heads, so every opening stays as it is
        Bf(b, 3, kamien, 0f, PW, 0f, HA, 0f, Ok); Bf(b, 3, cegla, 0f, PW, 0f, Cokol, Ok, Ok + .05f);
        Bf(b, 3, czern, -.08f, PW + .08f, HA, HA + .08f, 0f, Ok + .06f);
        foreach (var (u0, u1) in new[] { (0f, 1.45f), (6.0f, 7.45f), (11.9f, 13.35f), (19.4f, 20.85f), (26.8f, 28.25f), (32.65f, 34.1f), (38.55f, 40f) })
            Filar(b, 3, u0, u1, HA + 1.2f, PBok, 5.5f, 1);
        foreach (var (u0, u1, y0) in new[] { (1.45f, 6.0f, 3.2f), (7.45f, 11.9f, .12f), (13.35f, 19.4f, 4.4f), (20.85f, 26.8f, 4.4f), (28.25f, 32.65f, .12f), (34.1f, 38.55f, .12f) })
        {
            FasetyF(b, 3, u0 + .15f, u1 - .15f, y0, HA - .25f, Ok);
            Bf(b, 3, ledFiolet, u0, u1, HA - .12f, HA - .01f, Ok, Ok + .02f);
            Zeber++;
        }
        foreach (int f in new[] { 1, 2 }) Bf(b, f, czern, -.08f, PD + .08f, HA, HA + .08f, 0f, Ok + .06f);
        // the planted beds at the front's foot (the board: low clipped shrubs before the wings, bollard lights before them)
        Rabaty(b);
        // the doors through the walls themselves: the side exits' leaves (shut: emergency doors), the store's delivery door
        // (21:31) they open as well: black leaves swinging on their jambs (the city's doors), shut behind the player
        // (2.12 02:24 the store is shut and empty: its deliveries' door stays shut for good)
        foreach (bool prawa in new[] { false, true }) Drzwi(b, false, prawa ? PW - Wall - .02f : .31f, .1f, 23.2f, 24.8f, .02f, 2.34f, prawa ? -1 : 1, null, false, false, false, czern);
        Drzwi(b, true, PD - .24f, .1f, 3f, 5.4f, .02f, 2.54f, -1, null, false, false, false, czern, false);
    }

    /// <summary>The board's beds at the front's foot: either wing from its corner tower to the centre block, 1.8 m deep before
    /// the towers, granite kerbs 30 cm, soil, the region's own clipped shrubs (R1's park library) every 1.2 m; a bollard light
    /// every 3 m before them (a black post, a warm head - the board's lights). A missing shrub model is a build warning.</summary>
    static void Rabaty(BraxChampionsMeshBatch b)
    {
        var krzewy = new List<GameObject>();
        foreach (var id in new[] { "shrub_01", "shrub_02", "shrub_03" }) { var m = BraxRegion.Model(id); if (m) krzewy.Add(m); }
        if (krzewy.Count == 0) BraxBuildQuality.Warn("DO POPRAWKI PULS_KRZEWY: shrub_01..03");
        float w0 = Ok + PFil + .1f, w1 = w0 + 1.2f; int n = 0;
        foreach (bool prawa in new[] { false, true })
        {
            float xa = prawa ? PW - (CB0 - .3f) : .3f, xb = prawa ? PW - .3f : CB0 - .3f;
            KW(b, kraweznik, PX(xa), PX(xb), FFL0, FFL0 + .3f, PZ(-w1), PZ(-w0));
            b.BoxMinMax(trawa, PX(xa) + .12f, PX(xb) - .12f, FFL0 + .3f, FFL0 + .31f, PZ(-w1) + .12f, PZ(-w0) - .12f);
            for (float x = xa + .5f; x < xb - .3f; x += .8f)
            {
                if (krzewy.Count == 0) break;
                var p = new Vector3(PX(x), FFL0 + .31f, PZ(-(w0 + w1) * .5f));
                var o = BraxChampionsModel.Postaw(korzen, krzewy[n % krzewy.Count], "PULS | krzew przed frontem", p * K, (x * 97f) % 360f, 1f, false, true);
                if (o) { o.transform.localScale = Vector3.one; float hh = BraxMiastoAssety.Granice(o).size.y; if (hh > 1e-3f) o.transform.localScale = Vector3.one * (1.0f * K / hh); Roslin++; }
                n++;
            }
            for (float x = xa + .6f; x < xb; x += 2f)
            {
                var p = P(x, 0f, -w1 - .5f);
                b.Cylinder(czern, p, .07f, .85f, 10); b.Cylinder(ledCieply, p + Vector3.up * .85f, .075f, .16f, 10); b.Cylinder(czern, p + Vector3.up * 1.01f, .09f, .03f, 10);
                W.Kolizja((p + Vector3.up * .5f) * K, new Vector3(.18f, 1f, .18f) * K, Quaternion.identity);
            }
        }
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

    // a recess of violet faceted panels (the board: triangular 3D tiles lit violet): pyramids 2 m (three across a bay), 41 cm deep, in a black frame
    static void Fasety(BraxChampionsMeshBatch b, float x0, float x1, float y0, float y1, float z)
    {
        B(b, czern, x0 - .1f, x1 + .1f, y0 - .1f, y1 + .1f, z - .04f, z);
        int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) * Skala / 2f)), ny = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 2f)); float sx = (x1 - x0) / nx, sy = (y1 - y0) / ny;   // (the board: about 2 m)
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++)
            {
                Vector3 a = P(x0 + i * sx, y0 + j * sy, z - .04f), c = P(x0 + (i + 1) * sx, y0 + j * sy, z - .04f), e = P(x0 + (i + 1) * sx, y0 + (j + 1) * sy, z - .04f), f = P(x0 + i * sx, y0 + (j + 1) * sy, z - .04f);
                // the apex off-centre, alternating: the facets catch the light differently (the board's triangles)
                float ox = ((i + j) % 2 == 0 ? .3f : .7f), oy = ((i * 3 + j) % 3 == 0 ? .3f : .65f);
                Vector3 t = P(x0 + (i + ox) * sx, y0 + (j + oy) * sy, z - .45f);
                var jasna = (i + j) % 2 == 0 ? ledFiolet : panelFiolet;
                foreach (var (m, u, v) in new[] { (panelFiolet, c, a), (jasna, e, c), (panelFiolet, f, e), (panelFiolet, a, f) })
                { b.Triangle(m, u, v, t); b.Triangle(m, v, u, t); }
            }
    }

    /// <summary>The violet faceted bay on any face (u along it, w out of the structure's face, as Bf): pyramids 1 m, 22 cm
    /// deep, in a black frame - the front's Fasety for the sides.</summary>
    static void FasetyF(BraxChampionsMeshBatch b, int f, float u0, float u1, float y0, float y1, float w)
    {
        Bf(b, f, czern, u0 - .1f, u1 + .1f, y0 - .1f, y1 + .1f, w, w + .04f);
        int nu = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) * Skala / 2f)), ny = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 2f)); float su = (u1 - u0) / nu, sy = (y1 - y0) / ny;
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < ny; j++)
            {
                Vector3 a = Pf(f, u0 + i * su, y0 + j * sy, w + .04f), c = Pf(f, u0 + (i + 1) * su, y0 + j * sy, w + .04f), e = Pf(f, u0 + (i + 1) * su, y0 + (j + 1) * sy, w + .04f), g = Pf(f, u0 + i * su, y0 + (j + 1) * sy, w + .04f);
                float ou = ((i + j) % 2 == 0 ? .3f : .7f), oy = ((i * 3 + j) % 3 == 0 ? .3f : .65f);
                Vector3 t = Pf(f, u0 + (i + ou) * su, y0 + (j + oy) * sy, w + .45f);
                var jasna = (i + j) % 2 == 0 ? ledFiolet : panelFiolet;
                foreach (var (m, q, v) in new[] { (panelFiolet, c, a), (jasna, e, c), (panelFiolet, g, e), (panelFiolet, a, g) })
                { b.Triangle(m, q, v, t); b.Triangle(m, v, q, t); }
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

    /// <summary>A DOOR THAT OPENS (owner 1.12 17:31 "wejście do kibli takie otwierane"; 21:31 "nie zapomnij tych drzwi
    /// wszystkich otwieranych zrobić prawidłowo"): a pair of leaves in an opening of a wall, each swinging on its own jamb -
    /// the city's door (BraxCityDoor): shut, they block; as the player walks up they open away from him, and shut behind
    /// him after 3 s (with the city's door sound). Lacquered cherry leaves (his list: "drzwi") with a gold meeting stile,
    /// gold pull handles and kick plates on both faces (or, `szklo`, black frames round violet glass - the entrance); what
    /// it leads to said by a small black plate with gold letters 9 cm on the left leaf's outer face. The wall as in Mur
    /// (along X: its z = c..c+t, the opening u0..u1; PLAN metres), `strona` +1 / -1: the room is on the wall's c+t / c side.
    /// `otwierane` false (2.12 02:24 owner: "zamykaj te zaplecze i magazyn, wyjebać go"): the same leaves, shut for good -
    /// no BraxCityDoor, static, their colliders block; the room behind them is not built.</summary>
    static void Drzwi(BraxChampionsMeshBatch b, bool wzdluzX, float c, float t, float u0, float u1, float y, float h, int strona, string napis, bool rama = true, bool szklo = false, bool jedno = false, Material skrz = null, bool otwierane = true)
    {
        skrz = skrz ? skrz : drewno;
        float mid = c + t * .5f, wf = strona > 0 ? c + t : c, uc = (u0 + u1) * .5f;
        void Bx(Material m, float ua, float ub, float ya, float yb, float wa, float wb)
        {
            float w0 = Mathf.Min(wa, wb), w1 = Mathf.Max(wa, wb), a0 = Mathf.Min(ua, ub), a1 = Mathf.Max(ua, ub);
            if (wzdluzX) B(b, m, a0, a1, ya, yb, w0, w1); else B(b, m, w0, w1, ya, yb, a0, a1);
        }
        if (rama)
        {
            Bx(zloto, u0 - .04f, u1 + .04f, y + h, y + h + .06f, wf, wf + strona * .008f);
            foreach (float uj in new[] { u0 - .04f, u1 }) Bx(zloto, uj, uj + .04f, y, y + h, wf, wf + strona * .008f);
        }
        // the leaves: a root in the wall's middle, its x along the opening, its z the wall's normal (as BraxChampionsInteriorDoor)
        var rot = wzdluzX ? Quaternion.identity : Quaternion.Euler(0f, -90f, 0f);
        // the leaves' local z towards the approach side - the frame's side (2.12 02:30: it was the other way, every plate -
        // PERSONEL, the balconies' WC - faced into the room behind its door; the root's yaw -90 turns local +z to world -x)
        float zOut = (wzdluzX ? 1f : -1f) * strona;
        var root = new GameObject("PULS | drzwi " + (string.IsNullOrEmpty(napis) ? "zaplecza" : napis) + (otwierane ? " (otwierane przy podejściu)" : " (zamknięte na stałe)")).transform;
        root.SetParent(korzen, false); root.position = (wzdluzX ? P(uc, y, mid) : P(mid, y, uc)) * K; root.rotation = rot;
        float W = (u1 - u0) * Skala, lw = jedno ? W - .012f : W * .5f - .006f, gr = szklo ? .06f : .05f;
        int n = jedno ? 1 : 2;
        var zawiasy = new Transform[n]; var strony = new float[n];
        for (int i = 0; i < n; i++)
        {
            float s = i == 0 ? 1f : -1f;                                                 // the left leaf runs +x from its jamb, the right -x
            var zw = new GameObject("PULS drzwi | skrzydło " + (i == 0 ? "lewe" : "prawe") + " (zawias)").transform;
            zw.SetParent(root, false); zw.localPosition = new Vector3(-s * W * .5f * K, 0f, 0f);
            var mb = new BraxChampionsMeshBatch(); float cx = s * lw * .5f, hl = h - .02f;
            Vector3 V(float x, float yy, float z) => new Vector3(x, yy, z);
            if (!szklo)
            {
                mb.Box(skrz, V(cx, .01f + hl * .5f, 0f), V(lw, hl, gr), Quaternion.identity);
                if (!jedno) foreach (float f in new[] { -1f, 1f }) mb.Box(zloto, V(s * (lw - .006f), hl * .5f, f * (gr * .5f + .002f)), V(.012f, hl - .08f, .004f), Quaternion.identity);
                foreach (float f in new[] { -1f, 1f }) mb.Box(zloto, V(cx, .08f, f * (gr * .5f + .0015f)), V(lw - .06f, .12f, .003f), Quaternion.identity);   // kick plates
            }
            else
            {
                // black stiles and rails 6 cm round violet glass (the entrance's glass leaves)
                mb.Box(szkloDrzwi, V(cx, .01f + hl * .5f, 0f), V(lw - .1f, hl - .2f, .012f), Quaternion.identity);
                mb.Box(czern, V(cx, .06f, 0f), V(lw, .12f, gr), Quaternion.identity); mb.Box(czern, V(cx, hl - .04f, 0f), V(lw, .08f, gr), Quaternion.identity);
                foreach (float e in new[] { .03f, lw - .03f }) mb.Box(czern, V(s * e, hl * .5f, 0f), V(.06f, hl, gr), Quaternion.identity);
            }
            // a gold pull 0.5 m (1.2 m on the glass) on two stand-offs, both faces, near the free edge
            float xh = s * (lw - .12f), y0h = szklo ? .9f : .85f, y1h = szklo ? 2.1f : 1.35f;
            foreach (float f in new[] { -1f, 1f })
            {
                float zf = f * (gr * .5f + .045f);
                mb.Tube(zloto, V(xh, y0h, zf), V(xh, y1h, zf), .013f, 8);
                foreach (float yy in new[] { y0h + .05f, y1h - .05f }) mb.Tube(zloto, V(xh, yy, f * gr * .5f), V(xh, yy, zf), .008f, 6);
            }
            if (i == 0 && !string.IsNullOrEmpty(napis))
            {
                float pw = napis.Length > 3 ? .16f * Skala : .1f * Skala, pc = s * lw * .45f, zp = zOut * (gr * .5f + .002f);
                mb.Box(czern, V(pc, 1.65f, zp), V(pw * 2f, .18f, .004f), Quaternion.identity);
                foreach (float yy in new[] { 1.558f, 1.742f }) mb.Box(zloto, V(pc, yy, zp + zOut * .001f), V(pw * 2f, .005f, .004f), Quaternion.identity);
                BraxChampionsLetters3D.Text(mb, zloto, czern, napis, V(pc, 1.605f, zp + zOut * .002f), zOut > 0 ? 0f : 180f, .09f, .008f, .14f, pw * 2f - .06f);
            }
            var g = mb.Build(zw, "drzwi " + (napis ?? "zaplecza") + " " + Drzwi_ + (i == 0 ? "L" : "P"), Folder, false, K);
            if (otwierane) foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) GameObjectUtility.SetStaticEditorFlags(mf.gameObject, (StaticEditorFlags)0);   // it moves
            var col = zw.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(cx, h * .5f, 0f) * K; col.size = new Vector3(lw, h, gr) * K;
            zawiasy[i] = zw; strony[i] = s;
        }
        if (!otwierane) { Drzwi_++; return; }                                           // shut for good: nothing to open
        var drzwi = root.gameObject.AddComponent<BraxCityDoor>();
        drzwi.id = "puls_drzwi_" + Drzwi_; drzwi.label = "PULS | " + (string.IsNullOrEmpty(napis) ? "drzwi zaplecza" : napis); drzwi.leaves = zawiasy; drzwi.sides = strony;
        Drzwi_++;
    }

    /// <summary>The hall's wall light on a pier's face towards the floor (the board: a tall bar of warm gold light on every
    /// pier, at each level; 17:31: the lights were flat white strips): a gold back plate 0.3 x 1.5 m, a slim bar of amber
    /// light 1.2 m standing off it, black caps.</summary>
    static void KinkietSali(BraxChampionsMeshBatch b, bool prawa, float y, float z)
    {
        float f = prawa ? VoidX1 : VoidX0, s = prawa ? -1f : 1f;
        void Bx(Material m, float e0, float e1, float ya, float yb, float hz) => B(b, m, Mathf.Min(f + s * e0, f + s * e1), Mathf.Max(f + s * e0, f + s * e1), ya, yb, z - hz, z + hz);
        // (the board: a tall bright tube 1.3 x 0.2 m in a black frame on each pillar's face to the floor)
        Bx(czern, 0f, .03f, y - .78f, y + .78f, .1f);
        Bx(ledCieply, .03f, .07f, y - .65f, y + .65f, .067f);
        Bx(czern, .03f, .08f, y + .65f, y + .72f, .08f); Bx(czern, .03f, .08f, y - .72f, y - .65f, .08f);
        Kinkietow++;
    }

    // ================================================================ the ground floor (plan 01)
    static void Parter(BraxChampionsMeshBatch b)
    {
        float h = H1 - Slab;
        // the front row's walls: cloakroom | hall (a counter 1.1 m with its opening over it, the sign SZATNIA), hall |
        // guards (a door), the row | the main hall (the wide opening X 14..26)
        Mur(b, sciana, false, 13f, .2f, Wall, 7f, 0f, h, (1.6f, 5.4f, 2.5f));
        Szatnia(b);                                                                  // (18:20) the board's cloakroom
        Korytarz(b);                                                                 // (18:20) the board's entrance corridor
        PokojeObslugi(b);                                                            // (2.12 02:05) the guards', the store, the bar's back room - finished
        Mur(b, sciana, false, 26.8f, .2f, Wall, 7f, 0f, h, (3f, 4.2f, 2.3f), (.52f, 1.14f, 2.15f));
        // (owner 22:36 "czy jest tam w ogóle wejście jakiekolwiek na kasę, albo od tyłu jakieś drzwiczki") the cashier's way in: a
        // staff door 0.93 m behind the desk, from the guards' room (OCHRONA), black, opening as the club's doors do
        Drzwi(b, false, 26.8f, .2f, .52f, 1.14f, .02f, 2.1f, -1, "PERSONEL", true, false, true, czern);
        Mur(b, sciana, true, 7f, .2f, 7.2f, 32.8f, 0f, h, (DrzwiSaliX0, DrzwiSaliX1, DrzwiSaliH));   // (21:20) the hall shut off: only its doors
        // THE CASH DESK (HOL / KASA). (22:26 his picture: a violet box) it was built as the bar is; (2.12 00:10 "kasa jest tak
        // schowana ... i tam nic nie jest wykończone") it stood across the back room's street end, out of sight of the corridor,
        // in a bare room. Now it is a TICKET WINDOW IN THE CORRIDOR, as at a club's door and as the cloakroom opposite: the
        // counter fills the corridor wall's opening (Z 2.0..4.6, 3.9 m) flush with the panelled wall, the guests pay standing
        // in the corridor between the rope line and the wall (3.8 m), the cashier stands behind it in the room, which is
        // shut to the guests and reached by the staff door (PERSONEL) and the guards' door (OCHRONA). Measured: a standing
        // counter 1.05-1.10 m, 0.75 m deep with a 7.5 cm overhang to the guests; the bar's black marble with white veins, a
        // black plinth set back, a violet line under the overhang, a gold kick strip; two tills facing the cashier.
        {
            const float cx0 = PortalX1, cx1 = PortalX1 + .5f, cz0 = 2.05f, cz1 = 4.55f;
            KB(b, czern, cx0 + .05f, cx1 - .02f, 0f, .1f, cz0, cz1);
            KB(b, marmurBar, cx0, cx1, .1f, 1.04f, cz0, cz1);
            B(b, blatStol, cx0 - .05f, cx1 + .03f, 1.04f, 1.1f, cz0, cz1);
            B(b, ledFiolet, cx0 - .045f, cx0 - .035f, 1.02f, 1.035f, cz0 + .02f, cz1 - .02f);
            B(b, zloto, cx0 - .004f, cx0, .1f, .13f, cz0, cz1);
            foreach (float tz in new[] { 2.85f, 3.75f })
            {
                var tp = P(cx0 + .3f, 1.1f, tz);                                               // a till: a foot, a stem, a tilted screen
                b.Cylinder(czern, tp, .07f, .012f, 20, Quaternion.identity, true);
                b.Tube(czern, tp + Vector3.up * .012f, tp + Vector3.up * .16f, .014f, 8);
                var scr = Quaternion.Euler(-20f, 90f, 0f);
                b.RoundedBox(czern, tp + Vector3.up * .23f, new Vector3(.26f, .18f, .025f), .008f, scr, 2);
                b.RoundedBox(ekran, tp + Vector3.up * .23f + scr * new Vector3(0f, 0f, .0135f), new Vector3(.235f, .155f, .002f), .002f, scr, 1);
            }
            // the window's head lit for the guests: three warm spots in its black reveal (the cloakroom's head has its spots)
            foreach (float zs in new[] { 2.6f, 3.3f, 4.0f }) b.Cylinder(ledCieply, P(PortalX1 + .075f, 2.944f, zs), .03f, .006f, 10, Quaternion.identity, false, true);
            // (owner 22:42 "napis kasa, wypierdolić. Kasa, lampy, wypierdolić. Takie same są jak tam") no sign and none of the bar's
            // pendants; (00:07 "daj światło, ale jakieś normalne, nie takie same jak na barze ... lampę") a linear LED pendant as
            // over a reception desk, along the counter over the cashier's side: a black aluminium profile 1.80 m x 75 x 60 mm, a
            // warm opal diffuser under it, its underside 2.25 m over the floor, on two steel cables from round ceiling cups
            float lx = cx0 + .32f, lz = 3.3f, ly = 2.25f;
            b.RoundedBox(kopulka, P(lx, ly + .03f, lz), new Vector3(.075f, .06f, 1.80f), .008f, Quaternion.identity, 2);
            b.RoundedBox(ledCieply, P(lx, ly + .0015f, lz), new Vector3(.055f, .004f, 1.76f), .0015f, Quaternion.identity, 1);
            foreach (float dz in new[] { -.70f, .70f })
            {
                float zz = lz + dz / Skala;
                b.Tube(kopulka, P(lx, ly + .06f, zz), P(lx, h - .03f, zz), .003f, 6);
                b.Cylinder(kopulka, P(lx, h - .03f, zz), .045f, .03f, 16, Quaternion.identity, false, true);
            }
            W.Lampa("PULS | kasa (lampa nad ladą)", P(lx, ly - .15f, lz) * K, 1.1f, 6f * K, new Color(1f, .87f, .70f)); Lampy++;
        }
        // THE CASHIER'S ROOM FINISHED (00:10): its four walls clad as the corridor (the black stone panels 0.4 m wide with black
        // joints, floor to ceiling round the openings), a violet line round the ceiling, recessed downlights, low black metal cabinets
        // with the bar's marble top and gold pulls along the back wall either side of the guards' door, and the guards' doorway
        // given a pair of black leaves (it stood open behind the cashier)
        Okladzina(b, false, PortalX1 + .15f, 1f, Wall, 7f, h, (2.0f, 4.6f, 3.0f));
        Okladzina(b, false, 26.8f, -1f, Wall, 7f, h, (.52f, 1.14f, 2.15f), (3f, 4.2f, 2.3f));
        Okladzina(b, true, Wall, 1f, PortalX1 + .15f, 26.8f, h);
        Okladzina(b, true, 7f, -1f, PortalX1 + .15f, 26.8f, h);
        Drzwi(b, false, 26.8f, .2f, 3f, 4.2f, .02f, 2.25f, -1, null, true, false, false, czern);
        foreach (var (za, ze) in new[] { (1.3f, 2.85f), (4.35f, 6.75f) })
        {
            KB(b, czern, 26.52f, 26.74f, 0f, .08f, za + .02f, ze - .02f);
            KB(b, kopulka, 26.5f, 26.77f, .08f, .86f, za, ze);   // black metal fronts (22:36 the cloakroom's wood colour was 'tragedia')
            B(b, blatStol, 26.47f, 26.77f, .86f, .9f, za - .02f, ze + .02f);
            for (float zd = za + .5f / Skala; zd < ze - .1f; zd += .5f / Skala) B(b, czern, 26.495f, 26.5f, .1f, .84f, zd - .002f, zd + .002f);
            for (float zd = za + .25f / Skala; zd < ze; zd += .5f / Skala) b.Tube(zloto, P(26.485f, .55f, zd), P(26.485f, .75f, zd), .007f, 6);
        }
        foreach (var (xa, xb2, za, ze) in new[] { (PortalX1 + .15f, 26.8f, Wall, Wall + .01f), (PortalX1 + .15f, 26.8f, 6.99f, 7f), (PortalX1 + .15f, PortalX1 + .16f, Wall, 7f), (26.79f, 26.8f, Wall, 7f) })
            B(b, ledFiolet, xa, xb2, h - .06f, h - .04f, za, ze);
        foreach (float zd in new[] { 1.4f, 3.3f, 5.6f })
        {
            var dp = P(26.0f, h - .012f, zd);
            b.Cylinder(kopulka, dp, .075f, .012f, 20, Quaternion.identity, false, true);
            b.Cylinder(ledCieply, dp + Vector3.down * .002f, .055f, .004f, 20, Quaternion.identity, false, true);
        }
        W.Lampa("PULS | kasa (oczka)", P(26.0f, h - .7f, 4.2f) * K, .8f, 7f * K, new Color(1f, .87f, .70f)); Lampy++;
        // the red carpet runs on through the hall to the dance floor's edge
        // (21:20 "czy ten dywan jest dywanem?" - a flat red board 12 mm) a runner: its pile 2 cm with eased edges, its long
        // edges bound in a deeper red 4 cm wide, running under the hall's doors to the floor's edge
        b.RoundedBox(dywanW, P(20f, .01f, (Wall + 7.9f) * .5f), new Vector3(3f * Skala - .08f, .02f, (7.9f - Wall) * Skala), .006f, Quaternion.identity, 1);
        foreach (float xs in new[] { 18.5f + .02f / Skala, 21.5f - .02f / Skala }) b.RoundedBox(dywanObszycie, P(xs, .0105f, (Wall + 7.9f) * .5f), new Vector3(.04f, .021f, (7.9f - Wall) * Skala), .008f, Quaternion.identity, 1);
        // the piers along the dance floor (X = 8 and X = 32, every 4 m) carrying the galleries, to the roof; a warm wall
        // light on each towards the floor (the board), a violet line up its floor-side edge
        foreach (bool prawa in new[] { false, true })
            for (float z = 8f; z <= 24.1f; z += 4f)
            {
                float x0 = prawa ? VoidX1 : VoidX0 - .5f, xf = prawa ? VoidX1 - .03f : VoidX0;
                KB(b, sciana, x0, x0 + .5f, 0f, RoofB - FFL0, z - .5f, z + .5f);                 // (the board: 1.5 m wide to the floor)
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
            // the booths (owner 1.12 20:05 "taki wielki plac jest ... więcej miejsca sofy", measured): three U booths 3.50 x
            // 2.55 m round a 0.90 m table, one in each bay of the floor's piers (Z 10 / 14 / 18, the bays 4.5 m), their backs
            // at X 5.2 (1.6 m off the bar's stools), open to the floor; 1.67 m between them for a palm. (They were L booths
            // 3.75 x 3.45 m at 3.9 m centres: the sofas ran on into one long bench, 0.8-1 m of floor round a small table.)
            foreach (float zl in new[] { 10f, 14f, 18f })
                Loza(b, M(5.2f + LozaSalaD * .5f / Skala), 0f, zl, prawa ? -90f : 90f, false, StolA, StolA, true);
            // the toilets' enclosure (a door from the passage along the floor) and the wall behind the exit's passage
            Mur(b, sciana, true, 21f, .15f, Mathf.Min(M(Wall), M(7.5f)), Mathf.Max(M(Wall), M(7.5f)), 0f, h);
            Mur(b, sciana, true, 23f, .15f, Mathf.Min(M(Wall), M(7.5f)), Mathf.Max(M(Wall), M(7.5f)), 0f, h);
            Mur(b, sciana, false, prawa ? PW - 7.5f - .15f : 7.5f, .15f, 21f, 23.15f, 0f, h, (21.5f, 22.5f, 2.2f));
            Toalety(b, prawa);                                                      // (18:20) the board's toilets, their door opens on approach
            // the back rooms' wall along Z = 25 (store / plant | bar's back room), a staff door each; the stage's side walls
            Mur(b, sciana, true, StageZ0, .2f, Mathf.Min(M(Wall), M(StageX0)), Mathf.Max(M(Wall), M(StageX0)), 0f, h, (Mathf.Min(M(5f), M(6.2f)), Mathf.Max(M(5f), M(6.2f)), 2.2f));   // (21:35 off the subs' stack, which stood before it: from the exit's passage)
            Drzwi(b, true, StageZ0, .2f, Mathf.Min(M(5f), M(6.2f)), Mathf.Max(M(5f), M(6.2f)), 0f, 2.2f, -1, "PERSONEL", true, false, false, null, false);   // (2.12 02:24 shut for good)
            Mur(b, sciana, false, prawa ? StageX1 : StageX0 - .2f, .2f, StageZ0, PD - Wall, 0f, H1);
            // (2.12 03:22 "zrób to wszystko": the black block either side of the stage, photo 41) the back rooms' wall under the
            // void (X 8..12 / 28..32, to the top of their ceiling) and the stage's side walls over its floor faced in the bar's
            // black marble on gold joints, as the walled-up back of the balcony over them - no bare black wall to the hall
            MarmurSciana(b, true, StageZ0, -1f, Mathf.Min(M(VoidX0), M(StageX0)), Mathf.Max(M(VoidX0), M(StageX0)), 0f, H1, out _, out _);
            MarmurSciana(b, false, prawa ? StageX1 : StageX0, prawa ? -1f : 1f, StageZ0, StageZ1, StageH, H1 - StageH, out _, out _);
        }
    }

    // a bar (plans 01-03): a back wall of lit shelves, a black marble counter with a violet LED line, a plum velvet front
    // (PLAN metres; the gallery bars run along X at the back, the ground ones along Z at the side)
    /// <summary>THE LONG BAR (owner 1.12 17:10: "jak na dużą imprezę bar jest do dupy, jak na wiejską, taki mały ... murale
    /// byle jak zrobione ... powoli i dokładnie"): 18.6 m of marble counter along the outer wall under each gallery. Its
    /// back wall: his mural (the stone head) 7.1 x 4 m in the middle, whole and unbroken in a gold frame under a warm line,
    /// one row of bottles along its foot; either side of it a wall of bottles - five lit shelves on a warm backlit panel,
    /// some 25 bottles a shelf; a marble base cabinet the whole length. The counter: marble front over a violet line,
    /// marble top, a brass foot rail, the region's black leather stools every 0.9 m and brass pendants over the counter, a
    /// return at the near end, the staff's way in at the far one; his waves behind the bottles (TloPolek).</summary>
    static void Bar(BraxChampionsMeshBatch b, bool prawa, float y, float z0, float z1)
    {
        float M(float x) => prawa ? PW - x : x;
        void Kb(Material m, float x0, float x1, float y0, float y1, float a, float c) => KB(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y + y0, y + y1, a, c);
        void Bb(Material m, float x0, float x1, float y0, float y1, float a, float c) => B(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y + y0, y + y1, a, c);
        const float top = 4.95f, cab = .95f;
        float zc = (z0 + z1) * .5f, mw = (top - cab) * 16f / 9f / Skala * .5f;            // the mural's half width in plan units
        Bb(czern, Wall, Wall + .06f, 0f, top + .1f, z0, z1);
        Kb(marmurBar, Wall + .06f, Wall + .62f, 0f, cab - .05f, z0, z1); Bb(blatStol, Wall + .06f, Wall + .66f, cab - .05f, cab, z0, z1);
        Bb(ledCieply, Wall + .06f, Wall + .1f, top, top + .04f, z0, z1);
        var mural = Obraz("mural_bar");
        var odcinki = new List<(float a, float c)>();
        var runy = new List<(Vector3 a, Vector3 e, Action kod)>();   // (22:08) his bottles, the whole bar at once
        if (mural)
        {
            float xm = M(Wall + .08f), zr = prawa ? zc - mw : zc + mw, zl = prawa ? zc + mw : zc - mw;
            b.QuadUV(mural, P(xm, y + top, zr), P(xm, y + cab, zr), P(xm, y + cab, zl), P(xm, y + top, zl), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f));
            // its gold frame (50 mm, 25 mm proud) and the row of bottles along its foot
            Bb(zloto, Wall + .08f, Wall + .1f, cab, cab + .05f, zc - mw - .035f, zc + mw + .035f); Bb(zloto, Wall + .08f, Wall + .1f, top - .05f, top, zc - mw - .035f, zc + mw + .035f);
            Bb(zloto, Wall + .08f, Wall + .1f, cab, top, zc - mw - .035f, zc - mw); Bb(zloto, Wall + .08f, Wall + .1f, cab, top, zc + mw, zc + mw + .035f);
            runy.Add((P(M(Wall + .32f), y + cab, zc - mw + .06f), P(M(Wall + .32f), y + cab, zc + mw - .04f),
                () => { for (float z = zc - mw + .12f; z < zc + mw - .08f; z += .15f) Flaszka(b, P(M(Wall + .32f), y + cab, z), Flaszek); }));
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
                runy.Add((P(M(Wall + .19f), y + ys + .03f, za + .03f), P(M(Wall + .19f), y + ys + .03f, zb - .03f),
                    () => { for (float z = za + .09f; z < zb - .06f; z += .15f) Flaszka(b, P(M(Wall + .19f), y + ys + .03f, z), Flaszek); }));
            }
        }
        StawButelki(runy, .33f);
        // the counter
        Kb(marmurBar, 2.6f, 3.1f, .1f, 1.04f, z0, z1); Bb(blatStol, 2.5f, 3.35f, 1.04f, 1.1f, z0 - .05f, z1 + .05f);
        Bb(ledFiolet, 3.1f, 3.12f, .04f, .09f, z0, z1); Bb(ledFiolet, 3.33f, 3.35f, 1.0f, 1.04f, z0 - .05f, z1 + .05f);
        Kb(marmurBar, Wall + .62f, 2.6f, .1f, 1.04f, z0, z0 + .5f); Bb(blatStol, Wall + .62f, 2.6f, 1.04f, 1.1f, z0 - .05f, z0 + .55f);
        Kb(marmurBar, 1.7f, 2.6f, .1f, 1.04f, z1 - .5f, z1); Bb(blatStol, 1.65f, 2.6f, 1.04f, 1.1f, z1 - .55f, z1 + .05f);     // the staff's way in: 1.6 m by the wall
        b.Tube(zloto, P(M(3.42f), y + .2f, z0 + .1f), P(M(3.42f), y + .2f, z1 - .1f), .022f, 8);
        for (float z = z0 + .2f; z < z1; z += 1.2f) b.Tube(zloto, P(M(3.42f), y + .2f, z), P(M(3.12f), y + .2f, z), .014f, 6);
        for (float z = z0 + .4f; z < z1 - .25f; z += .6f) Hoker(b, P(M(3.85f), y, z), prawa ? Vector3.right : Vector3.left);
        for (float z = z0 + .7f; z < z1 - .5f; z += 1.1f) Lampa(b, P(M(2.95f), y + 1.90f, z), y + H1 - Slab);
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

    /// <summary>A PENDANT OVER A BAR (owner 1.12 22:03 "te lampy nad barem nie mogą być jakieś ładniejsze, takie bardziej
    /// realistyczne?"): his library's bar lamp (osiedle_wnetrza: Mark Peters' "Bar Ceiling Light", CC BY) - the one over the E1
    /// bar and the sky casino's bar, fitted 0.50 m tall as there; without the pack Poly Haven's Modern Ceiling Lamp 01 (the hotel
    /// restaurant's, a glass dome 0.43 m); the brass cylinder of the board only when neither is here. p = its lowest point:
    /// measured, 0.80 m over the counter's top (the rule 0.75-0.90 m; they hung 1.45 m over it); a black cable to `sufit`.</summary>
    static void Lampa(BraxChampionsMeshBatch b, Vector3 p, float sufit)
    {
        float top = float.NaN;
        if (BraxMiastoAssety.Jest(R.Biblioteka))
        {
            var src = BraxMiastoAssety.Model(R.Biblioteka, "bar_lampa_markpeters");
            if (src)
                try
                {
                    var o = (GameObject)UnityEngine.Object.Instantiate(src, korzen, false);
                    o.name = "PULS bar | lampa wisząca | bar_lampa_markpeters (biblioteka właściciela, CC BY)";
                    o.transform.position = Vector3.zero; o.transform.rotation = korzen.rotation * src.transform.localRotation;
                    o.transform.localScale = src.transform.localScale;
                    var bb = BraxMiastoAssety.Granice(o);
                    if (bb.size.y > 1e-4f) { o.transform.localScale *= .50f * K / bb.size.y; bb = BraxMiastoAssety.Granice(o); }
                    var t = korzen.TransformPoint(p * K);
                    o.transform.position += new Vector3(t.x - bb.center.x, t.y - bb.min.y, t.z - bb.center.z);
                    BraxMiastoAssety.Przygotuj(o, true, true);
                    top = korzen.InverseTransformPoint(BraxMiastoAssety.Granice(o).max).y / K; LampyWlasciciela++;
                }
                catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI PULS_LAMPA_BAR: " + ex.Message); }
        }
        if (float.IsNaN(top) && R.Postaw(korzen, R.LampaWiszaca, "PULS bar | lampa wisząca (Poly Haven)", p, 0f))
        {
            top = p.y + .95f;
            b.Cylinder(ledCieply, p + Vector3.up * .02f, .19f, .004f, 24, Quaternion.identity, true, true);   // the lit bulb's glow in the dome's mouth
        }
        if (float.IsNaN(top))
        {
            b.Cylinder(zloto, p, .14f, .55f, 16, Quaternion.identity, true, false);
            b.Cylinder(ledCieply, p + Vector3.down * .004f, .125f, .006f, 16, Quaternion.identity, false, true);
            top = p.y + .55f;
        }
        if (FFL0 + sufit > top + .05f) b.Tube(czern, new Vector3(p.x, top, p.z), new Vector3(p.x, FFL0 + sufit, p.z), .006f, 4);
    }
    public static int LampyWlasciciela;

    /// <summary>A BAR STOOL (owner 1.12 22:04 of the board's velvet bar chair: "te twoje wypierdol ... nie widać, żeby była
    /// tam tekstura ... tam to chociaż wiemy, że są dobre"; "czarne by lepiej pasowały"): the region's leather stool, the one
    /// he praised on 30.11 ("hokery robiliśmy takie ładne ... w dyskotece") - his library's leather high bar stool
    /// (osiedle_wnetrza, NosTeam, CC BY), as at the E1 bar and the showroom; without the pack the E1's black leather stool.
    /// Measured: the counters' tops at 1.10 m (the drink rail 1.08), so the seat at 0.78 m - 0.32 below (the rule: 0.25-0.35);
    /// one stool every 0.90 m (0.60-0.75 m is the least). `do_` is where the sitter looks (towards the counter).</summary>
    static void Hoker(BraxChampionsMeshBatch b, Vector3 p, Vector3 do_)
    {
        do_.y = 0f; do_.Normalize();
        R.HokerSkorzany(korzen, b, "PULS | hoker", p, Quaternion.LookRotation(do_).eulerAngles.y, .78f, kopulka);   // black frame (20:03: no grey)
        W.Kolizja((p + Vector3.up * .4f) * K, new Vector3(.42f, .8f, .42f) * K, Quaternion.identity);
        W.Siedzisko((p + Vector3.up * .78f) * K, do_, "PULS | hoker");
        Hokerow++;
    }

    /// <summary>HIS BOTTLES (owner 1.12 22:08 "alkohol, butelki to są moje oryginalne, prawdziwe produkty, tak? Które mam w innych
    /// dyskotekach" - they were not: turned in code) - his library's whisky and wine (osiedle_wnetrza: Helyeouka's "Whiskey and
    /// Wine Low-Poly Bottles", CC BY), the set the E1 bar stands, fitted to `wys` metres tall and stood side by side along each
    /// run a..e (nominal metres, the bottles' feet), its long side along the run. A WHOLE BAR decides at once (StawButelki), so
    /// no wall mixes his bottles with turned ones: his, when the pack is here and the bar's sets fit the club's budget of
    /// 300 000 triangles for his bottles (a set's own count read from its meshes); else every run's turned bottles.</summary>
    static void StawButelki(List<(Vector3 a, Vector3 e, Action kod)> runy, float wys)
    {
        // 8.12 (owner 20:18: "Alkochol w puls i wszędzie gdzie jest ma być ten mój prawdziwy !"): the budget was 300 000
        // triangles - the first bar took it (160 sets) and the club's other bars (104, 104 and 148 sets in build 94) stood
        // TURNED bottles. Now every bar stands his: the budget holds them all (516 sets x 1 862), and a bar that would still
        // pass it gets his bottles on every second place - never turned ones while his pack is here.
        const int Budzet = ButelkiBudzet;
        bool jego = ZmierzButelki();
        int potrzeba = 0;
        if (jego) foreach (var r in runy) potrzeba += IleZestawow(r.a, r.e, wys);
        if (jego && potrzeba > 0)
        {
            int co = TrojkatyButelek + potrzeba * butelkiTri <= Budzet ? 1 : 2;
            if (co > 1) BraxBuildQuality.Warn("DO POPRAWKI PULS_BUTELKI_BUDZET: a bar's " + potrzeba + " sets x " + butelkiTri + " tris over the budget of " + Budzet + " - his bottles on every second place there");
            foreach (var r in runy) if (ButelkiWlasciciela(r.a, r.e, wys, co) == 0) r.kod();
            return;
        }
        if (!jego && !brakZgloszony) { brakZgloszony = true; BraxBuildQuality.Warn("DO POPRAWKI ALKOHOL_BRAK: PULS - nie ma butelek właściciela (" + R.Biblioteka + "/bar_butelki_helyeouka); na barach butelki toczone"); }
        foreach (var r in runy) r.kod();
    }
    public const int ButelkiBudzet = 1000000;
    static bool brakZgloszony;
    static GameObject butelkiSrc; static Bounds butelkiB0; static int butelkiTri = -1;
    static bool ZmierzButelki()
    {
        if (butelkiTri == 0) return false;
        if (butelkiTri > 0) return butelkiSrc;
        butelkiTri = 0;
        if (!BraxMiastoAssety.Jest(R.Biblioteka)) return false;
        butelkiSrc = BraxMiastoAssety.Model(R.Biblioteka, "bar_butelki_helyeouka"); if (!butelkiSrc) return false;
        try
        {
            var tmp = (GameObject)UnityEngine.Object.Instantiate(butelkiSrc); tmp.transform.position = Vector3.zero; tmp.transform.rotation = butelkiSrc.transform.localRotation;
            butelkiB0 = BraxMiastoAssety.Granice(tmp); int tri = 0;
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) tri += mf.sharedMesh.triangles.Length / 3;
            UnityEngine.Object.DestroyImmediate(tmp);
            if (butelkiB0.size.y < 1e-4f || tri == 0) return false;
            butelkiTri = tri; return true;
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI PULS_BUTELKI: " + ex.Message); return false; }
    }
    static float DlugoscZestawu(float wys) => Mathf.Max(butelkiB0.size.x, butelkiB0.size.z) * wys / butelkiB0.size.y;   // nominal metres
    static int IleZestawow(Vector3 a, Vector3 e, float wys)
    {
        var d = e - a; d.y = 0f; float L = d.magnitude, szer = DlugoscZestawu(wys);
        return L < .05f ? 0 : Mathf.FloorToInt((L + .03f) / (szer + .03f));
    }
    static int ButelkiWlasciciela(Vector3 a, Vector3 e, float wys, int co = 1)
    {
        if (!ZmierzButelki()) return 0;
        try
        {
            int n = IleZestawow(a, e, wys); if (n < 1) return 0;
            var d = e - a; d.y = 0f; d.Normalize();
            float s = wys * K / butelkiB0.size.y;
            bool longX = butelkiB0.size.x >= butelkiB0.size.z;
            float yaw = longX ? Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            int stoi = 0;
            // 8.12 (owner 21:09 "butelki ... się wczytują, akurat jak się jest blisko przy nich ... a tamtych nie widać"): one
            // shelf's run is one group drawn only near Brax (BraxChampionsBlisko), the copies not static (one model in memory)
            var grupa = BraxChampionsAlkohol.Blisko(korzen, "PULS | bar, półka " + (++PolekButelek));
            for (int i = 0; i < n; i += Mathf.Max(1, co), stoi++)
            {
                var o = (GameObject)UnityEngine.Object.Instantiate(butelkiSrc, grupa, false);
                o.name = "PULS | whisky i wino " + (ZestawowButelek + 1) + " | bar_butelki_helyeouka (biblioteka właściciela, CC BY)";
                o.transform.position = Vector3.zero; o.transform.rotation = korzen.rotation * Quaternion.Euler(0f, yaw, 0f) * butelkiSrc.transform.localRotation;
                o.transform.localScale = butelkiSrc.transform.localScale * s;
                var bb = BraxMiastoAssety.Granice(o); var t = korzen.TransformPoint(Vector3.Lerp(a, e, (i + .5f) / n) * K);
                o.transform.position += new Vector3(t.x - bb.center.x, t.y - bb.min.y, t.z - bb.center.z);
                BraxChampionsAlkohol.NaBlisko(o);                    // 8.12 indoors: no sun to cast a bottle's shadow (half the cost)
                ZestawowButelek++; TrojkatyButelek += butelkiTri;
            }
            BraxChampionsAlkohol.Zamknij(grupa);
            return stoi;
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI PULS_BUTELKI: " + ex.Message); return 0; }
    }
    public static int ZestawowButelek, TrojkatyButelek, Fotele, PolekButelek;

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

    /// <summary>THE CLUB ARMCHAIR (owner 1.12 22:55 "co to są za fotele ... sofy fotelowe, premium, obite skórą ... masz stworzyć
    /// zajebiste"): a Chesterfield club armchair in black leather (Poly Haven's leather, the E1 stool's), measured on the real
    /// ones - 0.96 m wide, 0.90 deep, the back and the arms one line 0.74 m high (the Chesterfield's), the seat 0.46 m on a
    /// cushion 0.55 x 0.66 m, 16 cm thick. The back's and the arms' inner faces deep-buttoned in diamonds some 0.18 m with a
    /// button in every crossing; their tops one roll of leather 12 cm round, rounded at the corners; the arm fronts round
    /// scrolls 0.20 m with a button; brass nailheads 4.5 cm apart along the foot of the front and the sides; four turned
    /// walnut feet 9 cm on brass cups. Some 5 000 triangles. o = its footprint's middle on the floor, facing rot * forward.</summary>
    static void FotelKlubowy(BraxChampionsMeshBatch b, Vector3 o, Quaternion rot)
    {
        Vector3 L(float x, float y, float z) => o + rot * new Vector3(x, y, z);
        const float Sz = .96f, Gl = .90f, hw = Sz * .5f, hd = Gl * .5f, ar = .20f, Ht = .74f, rr = .06f, y0 = .09f, bt = .22f;
        void Cu(float x0, float x1, float ya, float yb, float z0, float z1, float r, float puf, int seg, int mid, bool tyl = true)
            => b.Cushion(skora, L((x0 + x1) * .5f, (ya + yb) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, yb - ya, z1 - z0), r, puf, rot, seg, mid, false, tyl);
        // the feet: turned walnut on brass cups
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var f = L(sx * (hw - .07f), 0f, sz * (hd - .07f));
                b.Cylinder(zloto, f, .024f, .012f, 8, rot, true);
                b.Lathe(orzech, f + Vector3.up * .012f, new[] { new Vector2(.022f, 0f), new Vector2(.026f, .025f), new Vector2(.031f, .05f), new Vector2(.034f, .066f),
                                                               new Vector2(.034f, y0 - .012f), new Vector2(0f, y0 - .012f) }, 8, rot, false, false);
            }
        // the body: the base under the seat, the back's shell, the arms - each a soft leather cushion with rounded edges
        Cu(-hw, hw, y0, .30f, -hd, hd, .03f, .006f, 1, 1);
        Cu(-hw, hw, y0, Ht - rr, -hd, -hd + bt, .04f, .006f, 2, 1);
        Cu(-hw, -hw + ar, y0, Ht - rr, -hd, hd - .02f, .04f, .006f, 2, 1);
        Cu(hw - ar, hw, y0, Ht - rr, -hd, hd - .02f, .04f, .006f, 2, 1);
        Cu(-hw + ar + .005f, hw - ar - .005f, .30f, .46f, -hd + bt + .005f, hd - .01f, .05f, .02f, 2, 1, false);   // the seat cushion
        // the rolled tops: along the back and down both arms, a ball at each back corner
        float zr = -hd + bt * .5f, xa = hw - ar * .5f, yr = Ht - rr;
        b.Tube(skora, L(-xa, yr, zr), L(xa, yr, zr), rr, 10);
        foreach (float sx in new[] { -1f, 1f })
        {
            b.Tube(skora, L(sx * xa, yr, zr), L(sx * xa, yr, hd - .03f), rr, 10);
            b.Lathe(skora, L(sx * xa, yr - rr, zr), new[] { new Vector2(0f, 0f), new Vector2(rr * .7f, rr * .29f), new Vector2(rr, rr), new Vector2(rr * .7f, rr * 1.71f), new Vector2(0f, 2f * rr) }, 10, rot, false, false);
            // the arm's front: a round scroll with a button at its heart
            var sc = L(sx * xa, .52f, hd - .02f);
            b.Cylinder(skora, sc, .1f, .02f, 14, rot * Quaternion.Euler(90f, 0f, 0f), true, true);
            b.Cylinder(skora, sc + rot * Vector3.forward * .02f, .014f, .008f, 8, rot * Quaternion.Euler(90f, 0f, 0f), true);
        }
        // the deep buttoning: a diamond quilt over a face from `a` along ua (w) and up (ya..ya+h), swelling off it towards n
        float Obw(float d, float w2) => Mathf.Pow(Mathf.Sin(Mathf.PI * .5f * Mathf.Clamp01(d / w2)), .6f);
        void Pik(Vector3 a, Vector3 ua, Vector3 n, float w, float ya, float h)
        {
            int k = Mathf.Max(2, Mathf.RoundToInt(w / .18f)); float cw = w / k, ch = h * .5f;
            float G(float x, float yy)
            {
                float t = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * (x / cw + yy / ch)) * Mathf.Sin(Mathf.PI * (x / cw - yy / ch))), .35f);
                return Obw(Mathf.Min(x, w - x), .05f) * Obw(Mathf.Min(yy, h - yy), .04f) * (.025f + .035f * t);
            }
            bool odwr = Vector3.Dot(Vector3.Cross(ua, Vector3.up), n) < 0f;
            b.Surface(skora, (u, v) => { var q = a + ua * (w * u) + Vector3.up * (ya + h * v) + n * G(w * u, h * v); return L(q.x, q.y, q.z); }, k * 5, 10, odwr);
            for (int i = -k; i <= 2 * k; i++)
                for (int j = 1; j <= 3; j += 2)
                {
                    float x = cw * (i + .5f * j), yy = ch * .5f * j;
                    if (x < .05f || x > w - .05f || yy > h - .03f) continue;
                    var q = a + ua * x + Vector3.up * (ya + yy) + n * (G(x, yy) - .004f);
                    b.Cylinder(skora, L(q.x, q.y, q.z), .011f, .01f, 4, rot * Quaternion.LookRotation(n) * Quaternion.Euler(90f, 0f, 0f), true);
                }
        }
        float hp = yr - .46f;                                                       // the quilted height: the seat's top to the roll
        Pik(new Vector3(-hw + ar, 0f, -hd + bt), Vector3.right, Vector3.forward, Sz - 2f * ar, .46f, hp);
        Pik(new Vector3(-hw + ar, 0f, hd - .04f), Vector3.back, Vector3.right, Gl - bt - .04f, .46f, hp);
        Pik(new Vector3(hw - ar, 0f, -hd + bt), Vector3.forward, Vector3.left, Gl - bt - .04f, .46f, hp);
        // brass nailheads along the foot of the front and the sides (2.12 the phone's budget: every 6 cm, 4 sides - 50 chairs)
        for (float x = -hw + .03f; x <= hw - .03f; x += .06f) b.Cylinder(zloto, L(x, .14f, hd + .001f), .0075f, .004f, 4, rot * Quaternion.Euler(90f, 0f, 0f), true);
        foreach (float sx in new[] { -1f, 1f })
            for (float z = -hd + .03f; z <= hd - .03f; z += .06f) b.Cylinder(zloto, L(sx * (hw + .001f), .14f, z), .0075f, .004f, 4, rot * Quaternion.Euler(0f, 0f, -90f * sx), true);
        W.Kolizja(L(0f, .37f, 0f) * K, new Vector3(Sz, .74f, Gl) * K, rot);
        W.Siedzisko(L(0f, .46f, .08f) * K, rot * Vector3.forward, "PULS | fotel"); Fotele++;
    }

    /// <summary>THE BOARD'S SOFA, upholstered (owner 1.12 20:03-20:06: "wszystkiego soft, wszystkiego tekstury jak realne",
    /// "w R1 mam takie zajebiste loże porobione z materiałów", "żadnych klocków", "wymiary, liczysz"). Real measures: 0.90 m
    /// deep, the seat at 0.45 m, the back's top at 0.90 m, seat cushions 15 cm thick and some 0.62 m deep in front of the
    /// back's padding, one cushion per 0.65 m (a person's place). Every part a soft cushion (rounded edges, the faces filled
    /// out as foam pushes the cover - BraxChampionsMeshBatch.Cushion) in Poly Haven's velvet: the frame (the back's shell
    /// with its rolled top), the deck under the seat, the seat cushions, the rolled arms where the sofa ends; the back's
    /// padding a sheet over the frame's face swelling 10 cm with vertical channels 0.21 m (the hall's booths) or diamond
    /// tufting 0.26 m with buttons (the VIP's, as on his board). A black plinth set in 5 cm, so the sofa floats on its
    /// shadow. o = the footprint's middle on the floor; it faces rot * forward.</summary>
    static void SofaWelur(BraxChampionsMeshBatch b, Vector3 o, Quaternion rot, float len, bool pikowana, bool lewy, bool prawy, bool zewnatrz = false)
    {
        Vector3 L(float x, float y, float z) => o + rot * new Vector3(x, y, z);
        void Cu(float x0, float x1, float y0, float y1, float z0, float z1, float r, float puf, int seg, int mid, bool tyl = true, bool rama = false)
            => b.Cushion(rama ? welurC : welur, L((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), r, puf, rot, seg, mid, false, tyl);
        const float ar = .19f;
        float hl = len * .5f, a0 = -hl + (lewy ? ar : 0f), a1 = hl - (prawy ? ar : 0f), dl = a1 - a0;
        b.Box(czern, L(0f, .05f, 0f), new Vector3(len - .1f, .1f, .80f), rot, false);
        Cu(-hl, hl, .10f, .90f, -.45f, -.30f, .05f, .006f, 2, 1, true, true);                   // the frame: the back's shell, its top rolled
        // (owner 7.12 23:02 "te sofy ... mają prześwitne, są źle zbudowane": the deck and the seat cushions had no back face -
        // over a cushion's rounded back edge one looked into it and through it; the back's padding began at the seat's top
        // with an open lower edge. Every cushion is closed all round now and runs back into the frame; the padding
        // starts 4 cm under the seat's top, behind the cushions.)
        Cu(a0, a1, .10f, .31f, -.31f, .45f, .035f, .008f, 1, 1, true, true);                    // the deck
        int n = Mathf.Max(1, Mathf.RoundToInt(dl / .65f)); float sw = dl / n;
        for (int i = 0; i < n; i++) Cu(a0 + i * sw + .006f, a0 + (i + 1) * sw - .006f, .30f, .45f, -.305f, .445f, .05f, .022f, 2, 1, true);
        // the back's padding over the frame's face (z -0.30): rolled into the frame at its top and ends
        const float yb0 = .41f, yb1 = .88f, zb = -.292f;
        float hb = yb1 - yb0;
        int k = Mathf.Max(2, Mathf.RoundToInt(dl / (pikowana ? .26f : .21f))); float cw = dl / k, ch = hb * .5f;
        float Obw(float d, float w) => Mathf.Pow(Mathf.Sin(Mathf.PI * .5f * Mathf.Clamp01(d / w)), .6f);
        float Glab(float u, float v)
        {
            float x = dl * u, y = hb * v, t;
            if (!pikowana) t = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * x / cw)), .45f);
            else t = Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * (x / cw + y / ch)) * Mathf.Sin(Mathf.PI * (x / cw - y / ch))), .35f);
            return Obw(Mathf.Min(x, dl - x), .07f) * Obw(hb - y, .06f) * (.085f + (pikowana ? .05f : .045f) * t);
        }
        b.Surface(welur, (u, v) => L(a0 + dl * u, yb0 + hb * v, zb + Glab(u, v)), k * (pikowana ? 5 : 4), pikowana ? 10 : 6);
        if (pikowana)
            // the buttons where the diamonds' creases cross
            for (int i = -k; i <= 2 * k; i++)
                for (int j = 1; j <= 3; j++)
                {
                    float x = cw * (i + .5f * j), y = ch * .5f * j;
                    if (x < .06f || x > dl - .06f || y > hb - .05f) continue;
                    b.Cylinder(welur, L(a0 + x, yb0 + y, zb + Glab(x / dl, y / hb) - .004f), .011f, .012f, 5, rot * Quaternion.Euler(90f, 0f, 0f), true);
                }
        if (lewy) Cu(-hl, -hl + ar, .10f, .64f, -.45f, .45f, .085f, .018f, 3, 1, true, true);   // the rolled arms
        if (prawy) Cu(hl - ar, hl, .10f, .64f, -.45f, .45f, .085f, .018f, 3, 1, true, true);
        // (the board: the sides' outer faces and the arms in vertical channels 0.19 m, stitched, as on his VIP's right side)
        // a channelled cover over a flat face: from `a` along ua (w) and up (h), swelling 2-4.5 cm off it towards n
        void Kanaly(Vector3 a, Vector3 ua, Vector3 n, float w, float y0, float h)
        {
            int kk = Mathf.Max(1, Mathf.RoundToInt(w / .19f)); float kw = w / kk;
            float G2(float u, float v) => Obw(Mathf.Min(u * w, w - u * w), .04f) * Obw(Mathf.Min(v * h, h - v * h), .04f) * (.02f + .025f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * u * w / kw)), .45f));
            bool odwr = Vector3.Dot(Vector3.Cross(ua, Vector3.up), n) < 0f;
            b.Surface(welurC, (u, v) => { var q = a + ua * (w * u) + Vector3.up * (y0 + h * v) + n * G2(u, v); return L(q.x, q.y, q.z); }, kk * 4, 5, odwr);
        }
        // (inside the cushions' rounded edges, so no cover stands off a rounding)
        if (zewnatrz) Kanaly(new Vector3(hl - .05f, 0f, -.45f), Vector3.left, Vector3.back, len - .1f, .14f, .70f);
        if (lewy) Kanaly(new Vector3(-hl, 0f, -.43f), Vector3.forward, Vector3.left, .80f, .14f, .40f);
        if (prawy) Kanaly(new Vector3(hl, 0f, .37f), Vector3.back, Vector3.right, .80f, .14f, .40f);
        W.Kolizja(L(0f, .3f, 0f) * K, new Vector3(len, .6f, .9f) * K, rot);
        W.Siedzisko(L(0f, .45f, .1f) * K, rot * Vector3.forward, "PULS | sofa"); Sof++;
    }

    /// <summary>A square post tapering from half-width w0 at y0 to w1 at y1 (a leg), its four faces mapped so the wood's grain
    /// runs UP the post as in a real leg (the planar mapping laid it across), the top closed. o = its axis on the floor.</summary>
    static void Slupek(BraxChampionsMeshBatch b, Material m, Vector3 o, Quaternion rot, float y0, float y1, float w0, float w1)
    {
        float sl = (o.x * 1.7f + o.z * 2.3f) % 1f;                                 // each post its own piece of the grain
        for (int k = 0; k < 4; k++)
        {
            var q = rot * Quaternion.Euler(0f, 90f * k, 0f);
            Vector3 V(float x, float y, float z) => o + q * new Vector3(x, y, z);
            b.QuadUV(m, V(w0, y0, w0), V(w0, y0, -w0), V(w1, y1, -w1), V(w1, y1, w1),
                     new Vector2(y0, sl + w0), new Vector2(y0, sl - w0), new Vector2(y1, sl - w1), new Vector2(y1, sl + w1));
        }
        b.Quad(m, o + rot * new Vector3(-w1, y1, -w1), o + rot * new Vector3(-w1, y1, w1), o + rot * new Vector3(w1, y1, w1), o + rot * new Vector3(w1, y1, -w1));
    }

    /// <summary>THE BOOTH'S TABLE, his no. 1 (owner 1.12 20:58 "ten najbardziej pasuje mi", "chłopaki takie rzeczy sami robią"):
    /// Poly Haven's gothic coffee table made here by hand, measured on it - 1.443 x 1.443 x 0.559 m, brought to the booth's
    /// 0.42 m (a hand under the seat) by x 0.751, so 1.084 m square. Dark walnut (Poly Haven's smoked walnut veneer): a
    /// top of a moulded frame 8.5 cm round a panel of lacquered cherry 1.4 cm lower, a stepped moulding under it; four square
    /// legs 0.11 m inset 4.5 cm - an upper block, a moulded capital at 0.27-0.30, the leg tapering to 8.5 cm at the floor;
    /// on each side a moulded arch springing from the capitals to just under the top, seven turned drops hanging from it, a
    /// roundel with a trefoil in each corner over the arch. o = the middle of its footprint, a = its side (m).</summary>
    static void Stolik(BraxChampionsMeshBatch b, Vector3 o, Quaternion rot, float a, float nieuzywane, bool vip, int butelek)
    {
        // (2.12 03:22 the phone's budget: ~47 tables were 393k triangles, now ~240k) the carving's 1-2 cm members with fewer
        // sides - the arch 4, its drops 4, the roundels and trefoils 3, the frame and capitals one bevel: the same shapes
        float s = a / 1.443f;                                                      // (1.084 m: x 0.751)
        Vector3 L(float x, float y, float z) => o + rot * new Vector3(x * s, y * s, z * s);
        const float A = 1.443f * .5f, H = .559f, ram = .085f, nog = .115f, wc = .045f;
        float xn = A - wc - nog * .5f;                                             // a leg's axis from the middle
        // the top: the moulded frame, the panel 1.4 cm lower, the stepped moulding under the frame
        foreach (float z in new[] { -1f, 1f })
        {
            b.RoundedBox(orzech, L(0f, H - .0375f, z * (A - ram * .5f)), new Vector3(2f * A, .075f, ram) * s, .012f * s, rot, 1);
            b.RoundedBox(orzech, L(z * (A - ram * .5f), H - .0375f, 0f), new Vector3(ram, .075f, 2f * A - 2f * ram) * s, .012f * s, rot, 1);
        }
        b.Box(blatStol, L(0f, H - .014f - .03f, 0f), new Vector3(2f * A - 2f * ram + .01f, .06f, 2f * A - 2f * ram + .01f) * s, rot, false);
        b.RoundedBox(orzech, L(0f, H - .075f - .008f, 0f), new Vector3(2f * A - .04f, .016f, 2f * A - .04f) * s, .006f * s, rot, 1);
        // the legs: an upper block, a moulded capital, a tapering square shaft
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var os = L(sx * xn, 0f, sz * xn);
                Slupek(b, orzech, os, rot, .30f * s, .47f * s, nog * .5f * s, nog * .5f * s);
                b.RoundedBox(orzech, L(sx * xn, .285f, sz * xn), new Vector3(.14f, .03f, .14f) * s, .008f * s, rot, 1);
                Slupek(b, orzech, os, rot, .012f * s, .27f * s, .0425f * s, .06f * s);
                b.RoundedBox(orzech, L(sx * xn, .006f, sz * xn), new Vector3(.092f, .012f, .092f) * s, .004f * s, rot, 1);
            }
        // each side: the arch from capital to capital, its drops, a roundel with a trefoil in each corner
        float c = xn - nog * .5f, ya = .30f, yk = .455f, h = yk - ya, R = (c * c + h * h) / (2f * h), yc = yk - R;
        float Yl(float t) => yc + Mathf.Sqrt(Mathf.Max(0f, R * R - t * t));
        var kropla = new[] { new Vector2(0f, 0f), new Vector2(.007f, .012f), new Vector2(.015f, .03f), new Vector2(.01f, .05f), new Vector2(.018f, .066f),
                             new Vector2(.011f, .082f), new Vector2(.007f, .097f), new Vector2(.011f, .11f), new Vector2(.008f, .122f) };
        for (int k = 0; k < 4; k++)
        {
            var q = rot * Quaternion.Euler(0f, 90f * k, 0f);
            Vector3 Lk(float t, float y, float d) => o + q * new Vector3(t * s, y * s, d * s);
            float d0 = A - .075f;                                                  // the arch's plane, near the legs' outer faces
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float t0 = -c + 2f * c * i / n, t1 = -c + 2f * c * (i + 1) / n;
                b.Tube(orzech, Lk(t0, Yl(t0), d0), Lk(t1, Yl(t1), d0), .021f * s, 4);
            }
            for (int i = 0; i < 7; i++)
            {
                float t = -c + 2f * c * (i + .5f) / 7f, y = Yl(t) - .015f;
                b.Lathe(orzech, Lk(t, y - .122f, d0), kropla, 4, q, false, false);
            }
            foreach (float sg in new[] { -1f, 1f })
            {
                float tc = sg * (c - .07f), yc2 = .41f; const int m = 8;
                for (int i = 0; i < m; i++)
                {
                    float a0 = i * Mathf.PI * 2f / m, a1 = (i + 1) * Mathf.PI * 2f / m;
                    b.Tube(orzech, Lk(tc + Mathf.Cos(a0) * .045f, yc2 + Mathf.Sin(a0) * .045f, d0), Lk(tc + Mathf.Cos(a1) * .045f, yc2 + Mathf.Sin(a1) * .045f, d0), .008f * s, 3);
                }
                for (int l = 0; l < 3; l++)
                {
                    float al = Mathf.PI * .5f + l * Mathf.PI * 2f / 3f, lx = tc + Mathf.Cos(al) * .02f, ly = yc2 + Mathf.Sin(al) * .02f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a0 = i * Mathf.PI * .4f, a1 = (i + 1) * Mathf.PI * .4f;
                        b.Tube(orzech, Lk(lx + Mathf.Cos(a0) * .016f, ly + Mathf.Sin(a0) * .016f, d0), Lk(lx + Mathf.Cos(a1) * .016f, ly + Mathf.Sin(a1) * .016f, d0), .005f * s, 3);
                    }
                }
            }
        }
        W.Kolizja(L(0f, H * .5f, 0f) * K, new Vector3(2f * A, H, 2f * A) * K * s, rot);
        // on the top: the gold ice bucket with the champagne, the bottles, candles in glass
        float Ht = H * s, hw = A * s;
        Vector3 Lt(float x, float z) => o + rot * new Vector3(x, Ht - .014f * s, z);
        var kub = Lt(hw * .45f, -hw * .25f);
        b.Lathe(zloto, kub, new[] { new Vector2(0f, 0f), new Vector2(.075f, 0f), new Vector2(.08f, .006f), new Vector2(.098f, .2f), new Vector2(.104f, .206f),
                                    new Vector2(.096f, .212f), new Vector2(.09f, .2f), new Vector2(.073f, .012f), new Vector2(0f, .012f) }, 16, rot, false, false);
        Flaszka(b, kub + Vector3.up * .012f, 2);
        foreach (float sx in new[] { -.55f, -.2f })
        {
            b.Cylinder(szkloDrzwi, Lt(sx * hw, hw * .3f), .035f, .08f, 10, rot, false);
            b.Cylinder(ledCieply, Lt(sx * hw, hw * .3f) + Vector3.up * .002f, .016f, .045f, 8, rot, true);
        }
        // (22:08) his whisky and wine on the table (one set where it fits), else the turned bottles
        if (butelek > 0)
            StawButelki(new List<(Vector3 a, Vector3 e, Action kod)> { (Lt(-hw * .15f - butelek * .13f * .5f, -hw * .3f), Lt(-hw * .15f + butelek * .13f * .5f, -hw * .3f),
                () => { for (int i = 0; i < butelek; i++) Flaszka(b, Lt(-hw * .15f + (i - (butelek - 1) * .5f) * .13f, -hw * .3f), Flaszek + i); }) }, .30f);
    }

    /// <summary>A palm in the board's tall black planter (owner 20:04 "żadnych klocków"): a tapered planter turned round,
    /// 0.38 m at its foot, 0.50 m at its top, 0.90 m high, black lacquer, a gold rolled rim, soil with leaves at 0.89 m; the
    /// region's palm brought to `h` over it (the palms are drawn in the game, not in the preview).</summary>
    static void Doniczka(BraxChampionsMeshBatch b, Vector3 p, float h)
    {
        var id = Quaternion.identity;
        b.Lathe(czern, p, new[] { new Vector2(0f, 0f), new Vector2(.182f, 0f), new Vector2(.19f, .012f), new Vector2(.25f, .86f) }, 20, id, false, false);
        b.Lathe(zloto, p, new[] { new Vector2(.25f, .86f), new Vector2(.262f, .866f), new Vector2(.266f, .89f), new Vector2(.262f, .912f),
                                  new Vector2(.246f, .918f), new Vector2(.236f, .905f), new Vector2(.236f, .884f) }, 20, id, false, false);
        b.Cylinder(ziemia, p + Vector3.up * .884f, .237f, .002f, 16, id, true);
        W.Kolizja((p + Vector3.up * .45f) * K, new Vector3(.5f, .9f, .5f) * K, Quaternion.identity);
        var palm = BraxMiastoAssety.Model("miasto_palmy", "palma"); if (!palm) return;
        var o = BraxChampionsModel.Postaw(korzen, palm, "PULS | roślina w donicy", (p + Vector3.up * .885f) * K, (p.x * 37f + p.z * 11f) % 360f, 1f, false, false);
        if (!o) return;
        o.transform.localScale = Vector3.one; float hb = BraxMiastoAssety.Granice(o).size.y;
        if (hb > 1e-3f) o.transform.localScale = Vector3.one * (h * K / hb);
        BraxMiastoAssety.LodyZWezlow(o, new[] { .25f, .08f, .012f });
        Roslin++;
    }

    /// <summary>A BOOTH (LOŻA) of his board, MEASURED (owner 1.12 20:05 "taki wielki plac jest ... więcej miejsca sofy",
    /// 20:06 "bez obliczeń ... nic nie robisz"): a U of upholstered sofas tight round the table, as on the board - the
    /// sofas 0.90 m deep, 0.40 m from the seat's front to the table's edge (the measure of knees and of a reach to the
    /// glass), the sides running 0.35 m past the table. Width = table + 2 x 0.40 + 2 x 0.90, depth = 0.90 + 0.40 + table +
    /// 0.35: the VIP's (table 1.30 x 0.90) 3.90 x 2.55 m for 9, the hall's (0.90 x 0.90) 3.50 x 2.55 m for 7; the floor
    /// inside 2.3 m2 (it was 19.7). Centre (x, z) in PLAN units at floor y, the open side towards yaw's forward.</summary>
    static void Loza(BraxChampionsMeshBatch b, float x, float y, float z, float yaw, bool vip, float tw, float td, bool tylWidac = false)
    {
        const float SD = .90f, G = .40f, Wolne = .35f;
        var rot = Quaternion.Euler(0f, yaw, 0f); var c = P(x, y, z);
        float W2 = tw * .5f + G + SD, D2 = (SD + G + td + Wolne) * .5f;
        SofaWelur(b, c + rot * new Vector3(0f, 0f, -D2 + SD * .5f), rot, 2f * W2, vip, false, false, tylWidac);
        float zs0 = -D2 + SD, side = D2 - zs0;
        SofaWelur(b, c + rot * new Vector3(-W2 + SD * .5f, 0f, zs0 + side * .5f), rot * Quaternion.Euler(0f, 90f, 0f), side, vip, true, false, true);
        SofaWelur(b, c + rot * new Vector3(W2 - SD * .5f, 0f, zs0 + side * .5f), rot * Quaternion.Euler(0f, -90f, 0f), side, vip, false, true, true);
        // (owner 7.12 23:02 "źle zbudowane": the side sofas' backs ended at the back sofa's front, so each back corner of
        // the U showed the back sofa's bare end from outside - a 0.75 m step in the booth's wall. A corner piece of the
        // frame's upholstery, the backs' height, closes each; 4 mm proud of the back sofa's end, so no two faces lie in one plane.)
        foreach (float sx in new[] { -1f, 1f })
            b.Cushion(welurC, c + rot * new Vector3(sx * (W2 - .073f), .50f, (-D2 + zs0) * .5f), new Vector3(.154f, .80f, zs0 + D2 + .008f), .05f, .006f, rot, 2, 1, false, true);
        Stolik(b, c + rot * new Vector3(0f, 0f, zs0 + G + td * .5f), rot, tw, td, vip, vip ? 4 : 2);
        Loz++;
    }
    /// <summary>The booths' measures (metres): the VIP's and the hall's footprint, width along the wall x depth.</summary>
    public const float StolA = 1.084f, LozaVipW = StolA + 2.60f, LozaVipD = StolA + 1.65f, LozaSalaW = LozaVipW, LozaSalaD = LozaVipD;   // (20:58 his table no. 1: 1.084 m square)

    // ================================================================ the board's rooms: the corridor, the cloakroom, the toilets
    /// <summary>THE BOARD'S ENTRANCE CORRIDOR (owner 18:20 "1 do 1"): from the glass doors to the hall a corridor 13.5 m wide
    /// (X 15.5..24.5, the portal's width) between dark walls: the red carpet with gold rope posts and red ropes down both
    /// its sides, his dancers' pictures as light boxes in violet frames on both walls (tancerz_1..4 when he sends them; a
    /// dark violet glass till then), palms in tall black planters, tall warm wall lights, a coffered ceiling with a warm
    /// and a violet cove line; at its end, in the hall's opening, a glazed screen with its doors open. An opening in each
    /// wall leads to the cloakroom (left) and to the cash desk (right).</summary>
    static void Korytarz(BraxChampionsMeshBatch b)
    {
        float h = H1 - Slab;
        foreach (bool prawa in new[] { false, true })
        {
            float xw = prawa ? PortalX1 : PortalX0 - .15f, xf = prawa ? PortalX1 : PortalX0;       // the wall, its face to the corridor
            Mur(b, sciana, false, xw, .15f, Wall, 7f, 0f, h, (2.0f, 4.6f, 3.0f));
            float s = prawa ? -1f : 1f;
            // two light boxes on each wall (1.3 x 2.6 m), one each side of the opening
            int nr = prawa ? 3 : 1;
            foreach (float zc in new[] { 1.15f, 5.8f })
            {
                float z0 = zc - .43f, z1 = zc + .43f, y0 = .9f, y1 = 3.5f, xx = xf + s * .02f;
                B(b, czern, Mathf.Min(xf, xf + s * .06f), Mathf.Max(xf, xf + s * .06f), y0 - .08f, y1 + .08f, z0 - .06f, z1 + .06f);
                var obraz = Obraz("tancerz_" + nr++);
                Vector3 a = P(xx + s * .045f, y1, prawa ? z0 : z1), bq = P(xx + s * .045f, y0, prawa ? z0 : z1), c = P(xx + s * .045f, y0, prawa ? z1 : z0), d = P(xx + s * .045f, y1, prawa ? z1 : z0);
                if (obraz) b.QuadUV(obraz, a, bq, c, d, new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f));
                else b.Quad(fuga, a, bq, c, d);
                foreach (var (ya, yb, za, zb) in new[] { (y0 - .04f, y0, z0 - .04f, z1 + .04f), (y1, y1 + .04f, z0 - .04f, z1 + .04f), (y0, y1, z0 - .04f, z0), (y0, y1, z1, z1 + .04f) })
                    B(b, ledFiolet, Mathf.Min(xf, xf + s * .07f), Mathf.Max(xf, xf + s * .07f), ya, yb, za, zb);
            }
            // (the board) the walls clad in dark wood panels 0.4 m wide, black joints, floor to ceiling but the opening
            for (float z = Wall + .02f; z < 7f - .1f; z += .4f / Skala)
            {
                float z1 = Mathf.Min(z + .4f / Skala - .012f, 7f - .02f);
                bool wOtworze = z1 > 2.0f && z < 4.6f;
                float x0 = Mathf.Min(xf, xf + s * .03f), x1 = Mathf.Max(xf, xf + s * .03f);
                if (!wOtworze) B(b, panelKor, x0, x1, 0f, h - .02f, z, z1);
                else B(b, panelKor, x0, x1, 3.0f, h - .02f, Mathf.Max(z, 2.0f), Mathf.Min(z1, 4.6f));
                if (wOtworze && z < 2.0f) B(b, panelKor, x0, x1, 0f, h - .02f, z, 2.0f);
                if (wOtworze && z1 > 4.6f) B(b, panelKor, x0, x1, 0f, h - .02f, 4.6f, z1);
            }
            // tall warm wall lights between the pictures and the opening, palms by the doors and by the hall
            foreach (float zl in new[] { 1.85f, 5.05f }) B(b, ledCieply, Mathf.Min(xf, xf + s * .05f), Mathf.Max(xf, xf + s * .05f), 2.2f, 3.6f, zl - .05f, zl + .05f);
            foreach (float zp in new[] { .95f + .4f, 6.4f }) Doniczka(b, P(xf + s * .45f, 0f, zp), 1.9f);
            // (2.12 00:23 of the gold rope posts and red ropes down the carpet's sides: "to i tak jest zrobione z gówna, to weź to
            // usuń lepiej ... lepiej by tego nie było") none in the corridor: the carpet and the way to both windows are free
        }
        // the floor: light polished marble (the board), 6 mm over the hall's stone, under the carpet
        B(b, marmurKor, PortalX0, PortalX1, 0f, .006f, Wall, 7f);
        // the coffered ceiling: a dark coffer between two warm cove lines, a violet line round its edge
        float yc = h - .01f;
        B(b, sciana, 16.3f, 23.7f, yc - .35f, yc - .33f, 1.0f, 6.6f);
        foreach (float xl in new[] { 16.25f, 23.7f }) B(b, ledCieply, xl, xl + .05f, yc - .37f, yc - .33f, 1.0f, 6.6f);
        foreach (float zl in new[] { .95f, 6.6f }) B(b, ledFiolet, 16.3f, 23.7f, yc - .37f, yc - .33f, zl, zl + .05f);
        for (float zz = 1.6f; zz < 6.2f; zz += 1.2f) foreach (float xx in new[] { 17.4f, 20f, 22.6f }) B(b, ledCieply, xx - .07f, xx + .07f, yc - .36f, yc - .355f, zz - .07f, zz + .07f);
        DrzwiSali(b);
    }

    /// <summary>THE HALL'S DOORS (owner 1.12 21:20 "czy tam nie powinna być jakaś ścianka i takie wejście do hali, odizolowane
    /// trochę, czy pomieszczenie"), measured on his board: at the corridor's end a dark wall and in it four glowing violet
    /// glass doors, 0.46 of the wall's width and 0.78 of its height - here 6.20 x 4.00 m of the corridor's 13.50 x 5.10.
    /// Four leaves of 1.55 m in a black marble frame with a violet line round it: the outer two fixed, the middle two
    /// sliding apart as the player walks up (BraxDrzwiAutomatyczne, the hotel's and the metro's doors; shut, they block),
    /// running 7 cm before the fixed ones. The wall's corridor face clad in the corridor's wood panels.</summary>
    public const float DrzwiSaliX0 = 20f - 3.1f / Skala, DrzwiSaliX1 = 20f + 3.1f / Skala, DrzwiSaliH = 4.0f;
    static void DrzwiSali(BraxChampionsMeshBatch b)
    {
        const float zc = 7.1f, lw = 1.55f, hd = DrzwiSaliH;
        float x0 = DrzwiSaliX0, x1 = DrzwiSaliX1, lp = lw / Skala, h = H1 - Slab;
        // the frame: black marble jambs and head 15 cm, the violet line round the opening on the corridor's side
        KB(b, czern, x0 - .1f, x0, 0f, hd + .15f, 6.98f, 7.22f); KB(b, czern, x1, x1 + .1f, 0f, hd + .15f, 6.98f, 7.22f);
        B(b, czern, x0 - .1f, x1 + .1f, hd, hd + .15f, 6.98f, 7.22f);
        B(b, ledFiolet, x0 - .1f, x1 + .1f, hd + .15f, hd + .18f, 6.975f, 6.99f);
        foreach (float xl in new[] { x0 - .1f, x1 + .08f }) B(b, ledFiolet, xl, xl + .02f, 0f, hd + .15f, 6.975f, 6.99f);
        // the fixed leaves: violet glass in black stiles and rails
        foreach (float xa in new[] { x0, x1 - lp })
        {
            KB(b, szkloDrzwi, xa + .02f, xa + lp - .02f, .1f, hd - .06f, zc - .006f, zc + .006f);
            B(b, czern, xa, xa + lp, 0f, .1f, zc - .02f, zc + .02f); B(b, czern, xa, xa + lp, hd - .06f, hd, zc - .02f, zc + .02f);
            B(b, czern, xa, xa + .03f, 0f, hd, zc - .02f, zc + .02f); B(b, czern, xa + lp - .03f, xa + lp, 0f, hd, zc - .02f, zc + .02f);
        }
        // the corridor's wood panels on the wall's corridor face either side of the doors (as its side walls)
        for (float x = PortalX0 + .02f; x < PortalX1 - .1f; x += .4f / Skala)
        {
            float xe = Mathf.Min(x + .4f / Skala - .012f, PortalX1 - .02f);
            float da = x0 - .12f, db = x1 + .12f;                                        // the doors' frame with its margin
            if (xe <= da || x >= db) { B(b, panelKor, x, xe, 0f, h - .02f, 6.97f, 7f); continue; }
            if (x < da) B(b, panelKor, x, da, 0f, h - .02f, 6.97f, 7f);               // a panel cut by the frame: full height beside it,
            if (xe > db) B(b, panelKor, db, xe, 0f, h - .02f, 6.97f, 7f);
            B(b, panelKor, Mathf.Max(x, da), Mathf.Min(xe, db), hd + .2f, h - .02f, 6.97f, 7f);   // over it above the doors
        }
        // the two sliding leaves, each its own moving object
        var root = new GameObject("PULS | drzwi do sali (automatyczne, rozsuwane)").transform;
        root.SetParent(korzen, false); root.position = P(20f, 0f, zc - .07f / Skala) * K;
        var d = root.gameObject.AddComponent<BraxDrzwiAutomatyczne>();
        d.nazwa = "PULS"; d.przesuw = lw * K; d.zasieg = 3.2f * K;
        Transform Skrzydlo(string nazwa, float x)
        {
            var piv = new GameObject("PULS drzwi sali | skrzydło " + nazwa).transform; piv.SetParent(root, false); piv.localPosition = new Vector3(x * K, 0f, 0f);
            var mb = new BraxChampionsMeshBatch(); float w = lw * .5f;
            mb.Box(szkloDrzwi, new Vector3(0f, hd * .5f + .02f, 0f), new Vector3(lw - .06f, hd - .14f, .012f), Quaternion.identity);
            mb.Box(czern, new Vector3(0f, .055f, 0f), new Vector3(lw, .09f, .04f), Quaternion.identity);
            mb.Box(czern, new Vector3(0f, hd - .035f, 0f), new Vector3(lw, .05f, .04f), Quaternion.identity);
            foreach (float sx in new[] { -1f, 1f }) mb.Box(czern, new Vector3(sx * (w - .015f), hd * .5f, 0f), new Vector3(.03f, hd, .04f), Quaternion.identity);
            float xh = x < 0f ? w - .12f : -w + .12f;                                   // a gold pull bar 1.2 m by the meeting stile
            mb.Tube(zloto, new Vector3(xh, .95f, -.06f), new Vector3(xh, 2.15f, -.06f), .016f, 8);
            foreach (float yy in new[] { 1.0f, 2.1f }) mb.Tube(zloto, new Vector3(xh, yy, -.02f), new Vector3(xh, yy, -.06f), .01f, 6);
            mb.Box(ledFiolet, new Vector3(x < 0f ? w - .032f : -w + .032f, hd * .5f, -.021f), new Vector3(.006f, hd - .2f, .004f), Quaternion.identity);
            var g = mb.Build(piv, "drzwi sali " + nazwa, Folder, false, K);
            foreach (var f in g.GetComponentsInChildren<MeshFilter>(true)) GameObjectUtility.SetStaticEditorFlags(f.gameObject, (StaticEditorFlags)0);   // it moves
            var col = piv.gameObject.AddComponent<BoxCollider>(); col.center = new Vector3(0f, hd * .5f, 0f) * K; col.size = new Vector3(lw, hd, .06f) * K;
            return piv;
        }
        d.skrzydloL = Skrzydlo("lewe", -lw * .5f); d.skrzydloP = Skrzydlo("prawe", lw * .5f);
        Drzwi_++;
    }

    /// <summary>THE BOARD'S CLOAKROOM: the counter in the cloakroom's wall (X 13, Z 1.6..5.4) with a front of gold vertical
    /// flutes lit from under its dark top, two gold rails of coats behind it (the catalogue's coats, sewn on hangers), warm
    /// spots over them, a dark slatted panel over the opening with SZATNIA in white light and the hanger drawn in white
    /// neon, a tall warm light either side, violet lines along its edges.</summary>
    static void Szatnia(BraxChampionsMeshBatch b)
    {
        const float x = 13.2f;
        KB(b, czern, x, x + .2f, 0f, 1.05f, 1.6f, 5.4f); B(b, blatStol, x - .15f, x + .32f, 1.05f, 1.1f, 1.55f, 5.45f);   // (22:26 it read grey: the bar's black marble)
        for (float z = 1.68f; z < 5.36f; z += .09f) B(b, marmurBar, x + .2f, x + .235f, .06f, 1.0f, z, z + .05f);   // (22:42 his choice no. 2 of four: "szatnia 2" - the bar's black marble with white veins, not the cherry)   // (the board: dark wood flutes)
        B(b, ledCieply, x + .2f, x + .3f, 1.0f, 1.03f, 1.62f, 5.38f);
        // (owner 7.12 23:02 "szatnia jest otwarta dla każdego": Brax jumps 1.07 m - over a counter 1.05 m. The opening over
        // the counter is shut for bodies up to its lintel; hands, eyes and light go through as before.)
        W.KolizjaMM(PX(x + .05f) * K, PX(x + .15f) * K, (FFL0 + 1.05f) * K, (FFL0 + 2.55f) * K, PZ(1.6f) * K, PZ(5.4f) * K);
        // the slatted panel over the opening
        B(b, czern, x - .1f, x + .22f, 2.55f, h1(), 1.4f, 5.6f);
        for (float z = 1.45f; z < 5.55f; z += .12f) B(b, sciana, x + .22f, x + .25f, 2.6f, h1() - .05f, z, z + .06f);
        // (owner 1.12 22:42 "napis szatnia, wypierdolić. Nie chcę takiego") no letters and no neon hanger on the panel
        // (owner 19:35 "obok szatni są filary ... a ty powiesiłeś lampki") the board measured (counter 1.1 m = 310 px): a dark
        // wood pillar each side of the window, 0.4 m wide and 0.25 m out of the wall, floor to ceiling, and on each a light
        // tube 0.11 x 1.4 m from the counter's height, in a black frame
        foreach (float zp in new[] { 1.6f - .27f, 5.4f })
        {
            KB(b, marmurBar, x + .2f, x + .37f, 0f, h1(), zp, zp + .27f);
            float zc = zp + .135f;
            B(b, czern, x + .37f, x + .39f, 1.05f, 2.55f, zc - .055f, zc + .055f);
            B(b, ledCieply, x + .39f, x + .405f, 1.1f, 2.5f, zc - .037f, zc + .037f);
        }
        // the window's head: a header 0.3 m out, its underside lit warm wood with spots, a violet line along its top edge
        B(b, czern, x + .2f, x + .4f, 2.5f, 2.72f, 1.6f, 5.4f);
        B(b, drewnoLed, x + .2f, x + .4f, 2.494f, 2.5f, 1.6f, 5.4f);
        for (float zs = 1.95f; zs < 5.2f; zs += .55f) b.Cylinder(ledCieply, P(x + .3f, 2.488f, zs), .035f, .006f, 10);
        B(b, ledFiolet, x + .4f, x + .415f, 2.66f, 2.72f, 1.6f, 5.4f);                 // (the board: violet along the window's head)
        B(b, zloto, x - .02f, x + .02f, 1.1f, 2.55f, 3.47f, 3.53f);                      // the gold mullion between its two windows
        // the coats on two gold rails, warm spots over them
        var ctx = new BraxKatalog.Ctx { m = b, root = korzen, cols = korzen, unit = K, water = null, inst = korzen, seat = (p, f, l) => { } };
        BraxKatalog.ClothesMaterials();
        int n = 0;
        foreach (float xr in new[] { 12.2f, 10.6f })
        {
            b.Tube(zloto, P(xr, 2.1f, 1.3f), P(xr, 2.1f, 5.7f), .02f, 8);
            foreach (float zz in new[] { 1.3f, 5.7f }) b.Tube(zloto, P(xr, 2.1f, zz), P(xr, h1(), zz), .015f, 6);
            for (float zz = 1.5f; zz < 5.6f; zz += .3f / Skala)
            {
                BraxKatalog.Garment(ctx, P(xr, 2.12f, zz), Vector3.forward, 2, BraxKatalog.Coats[(n * 7 + 3) % BraxKatalog.Coats.Length]); n++;
            }
            for (float zz = 1.8f; zz < 5.5f; zz += 1.1f) B(b, ledCieply, xr - .06f, xr + .06f, h1() - .02f, h1() - .01f, zz - .06f, zz + .06f);
        }
        Plaszczy = n;
        W.Lampa("PULS | szatnia", P(11.4f, h1() - .5f, 3.5f) * K, 1.1f, 7f * K, new Color(1f, .78f, .5f)); Lampy++;
    }
    static float h1() => H1 - Slab;

    /// <summary>THE BOARD'S TOILETS (the ground floor's, X 0.4..7.5, Z 21..23 each side): a vanity along the south wall (the
    /// arena's accepted set: smoked teak cabinet, black stone top) with the region's three vessel basins, gold taps and three mirrors (real mirrors, the region's) in warm light
    /// frames; three cubicles along the north wall with dark doors and violet light lines between them; walls in large
    /// dark stone tiles, a violet cove line round the ceiling, a palm at the end; the door from the passage opens by
    /// itself when one walks up (the region's interior door).</summary>
    static void Toalety(BraxChampionsMeshBatch b, bool prawa)
    {
        float M(float x) => prawa ? PW - x : x;
        void Bm(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool kol = false)
        { if (kol) KB(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y0, y1, z0, z1); else B(b, m, Mathf.Min(M(x0), M(x1)), Mathf.Max(M(x0), M(x1)), y0, y1, z0, z1); }
        float zs = 21.15f, zn = 23f, xa = Wall + .1f, xb = 7.35f, hh = h1();
        // the walls' tiles (on the room's inner faces) and the cove
        Bm(kafel, xa, xb, 0f, hh, zs, zs + .01f); Bm(kafel, xa, xb, 0f, hh, zn - .01f, zn); Bm(kafel, Wall, Wall + .01f, 0f, hh, zs, zn);
        foreach (float zz in new[] { zs + .01f, zn - .03f }) Bm(ledFiolet, xa, xb, hh - .12f, hh - .09f, zz, zz + .02f);
        // the vanity (owner 1.12 21:42 "umywalki to kpina ... wiszą w powietrzu ... brać zrobione dobre, zaakceptowane"): the
        // arena changing rooms' accepted set - a smoked teak cabinet 0.60 m deep on a black plinth set back 6 cm, its doors'
        // joints and gold pulls, a black marble top 4 cm at 0.86 m (1 cm proud at the front), and on it the region's one
        // washbasin (BraxUmywalka, owner 12.11 15:58): the G1 vessel bowl 42 cm standing ON the top, a tall gold tap from
        // the top behind it, a soap dispenser - the same call as A1's and the hotel's
        Bm(marmurWc, xa, xb, 0f, .006f, zs + .01f, zn - .01f);                              // the floor: dark polished marble
        float v0 = 1.0f, v1 = 5.4f, gl = .60f / Skala;                                     // 4.4 units = 6.6 m; 0.60 m deep
        Bm(czern, v0 + .02f, v1 - .02f, .006f, .1f, zs + .01f, zs + .01f + gl - .06f / Skala, true);   // the plinth, set back
        Bm(szafkaWc, v0, v1, .1f, .82f, zs + .01f, zs + .01f + gl - .02f / Skala, true);              // the cabinet
        Bm(blatStol, v0 - .01f, v1 + .01f, .82f, .86f, zs + .01f, zs + .01f + gl);   // the top: the tables' black marble (the cartago read grey, in tiles)
        float drz = (v1 - v0) / 8f, fz = zs + .01f + gl - .02f / Skala;                     // eight doors 0.83 m
        for (int d = 1; d < 8; d++) Bm(czern, v0 + d * drz - .003f, v0 + d * drz + .003f, .12f, .80f, fz, fz + .004f);
        Bm(czern, v0, v1, .795f, .80f, fz, fz + .004f);                                     // the doors' top joint under the stone
        for (int d = 0; d < 8; d++)
        {
            float xp = v0 + (d + (d % 2 == 0 ? .85f : .15f)) * drz;                        // the pulls meet at each pair's middle
            b.Tube(zloto, P(M(xp), .52f, fz + .03f / Skala), P(M(xp), .72f, fz + .03f / Skala), .008f, 8);
            foreach (float yy in new[] { .53f, .71f }) b.Tube(zloto, P(M(xp), yy, fz), P(M(xp), yy, fz + .03f / Skala), .005f, 6);
        }
        for (int i = 0; i < 3; i++)
        {
            float xc = Mathf.Lerp(v0, v1, (i + .5f) / 3f);
            // the bowl's centre 34 cm off the wall (A1: wall + .34), the tap 27 cm behind it - 7 cm off the wall
            BraxUmywalka.Postaw(b.Quad, (mm, pa, pb, rr) => b.Tube(mm, pa, pb, rr, 12), BraxKatalog.Porcelain, zloto,
                P(M(xc), .86f, zs + .01f + .34f / Skala), Vector3.back, .27f);
            // the mirror 0.9 x 1.3 m in a warm light frame (the board: tall, nearly touching)
            var mc = P(M(xc), 1.75f, zs + .012f);
            float mw = .9f / Skala;
            if (W.Grupa) BraxChampionsMirror.Wall("PULS | WC: lustro", mc * K, Vector3.forward, .9f * K, 1.3f * K, zloto);
            Bm(ledCieply, xc - mw * .5f - .03f, xc + mw * .5f + .03f, 2.4f, 2.44f, zs + .01f, zs + .03f); Bm(ledCieply, xc - mw * .5f - .03f, xc + mw * .5f + .03f, 1.06f, 1.1f, zs + .01f, zs + .03f);
            Bm(ledCieply, xc - mw * .5f - .03f, xc - mw * .5f, 1.1f, 2.4f, zs + .01f, zs + .03f); Bm(ledCieply, xc + mw * .5f, xc + mw * .5f + .03f, 1.1f, 2.4f, zs + .01f, zs + .03f);
        }
        // three cubicles along the north wall: dark partitions and doors, a violet line on each partition's front
        float c0 = 1.0f, cw = 1.0f, cz = zn - .87f;
        for (int i = 0; i <= 3; i++) { float xx = c0 + i * cw; Bm(czern, xx - .02f, xx + .02f, .1f, 2.2f, cz, zn - .01f, true); Bm(ledFiolet, xx - .01f, xx + .01f, .1f, 2.2f, cz - .015f, cz); }
        for (int i = 0; i < 3; i++)
        {
            float xx = c0 + i * cw;
            // (21:31 "drzwi wszystkie otwierane prawidłowo") each cubicle's door opens as the player walks up (the region's door)
            float ua = PX(M(xx + .03f)) * K, ub = PX(M(xx + cw - .03f)) * K;
            BraxChampionsInteriorDoor.Single("puls_wc_kabina_" + (prawa ? "p" : "l") + i, "PULS | WC kabina", true, PZ(cz - .01f) * K, Mathf.Min(ua, ub), Mathf.Max(ua, ub), (FFL0 + .12f) * K, 2.03f * K, drzwiWc, zloto);
        }
        Doniczka(b, P(M(6.6f), 0f, 22.1f), 1.6f);
        // the door from the passage (X 7.5): opens by itself (the region's interior door)
        float px = prawa ? PW - 7.5f - .075f : 7.5f + .075f;
        BraxChampionsInteriorDoor.Single("puls_wc_" + (prawa ? "p" : "l"), "PULS | WC", false, PX(px) * K, PZ(21.5f) * K, PZ(22.5f) * K, FFL0 * K, 2.2f * K, sciana, zloto);
    }

    /// <summary>THE WALLED-UP BACK OF THE RIGHT BALCONY (2.12 02:37 "nie czarną ścianę ... bez tekstu, bez niczego"; 03:07
    /// "wypierdol całą łazienkę ... zamuruj je w pizdu, nie ma być żadnej łazienki u góry"): the room X 32.15..39.6, Z
    /// 25.15..31.6 on levels 1 and 2 is shut and empty - a wall on the void's edge (it was a balustrade, open to the hall)
    /// and the wall at Z 25 without its door. Both faces one sees - to the hall and to the balcony - in the bar's black
    /// marble with white veins on gold joints (MarmurSciana); the hall's face carries two of the piers' lights.</summary>
    static void Zamurowanie(BraxChampionsMeshBatch b, float y, float h)
    {
        KB(b, sciana, VoidX1, VoidX1 + .15f, y, y + h, StageZ0, PD - Wall);
        MarmurSciana(b, false, VoidX1, -1f, StageZ0, PD - Wall, y, h, out float sw, out int n);   // to the hall
        foreach (int i in new[] { 2, n - 3 }) KinkietSali(b, true, y + 2.75f, StageZ0 + (i + .5f) * sw);
        MarmurSciana(b, true, StageZ0, -1f, VoidX1, PW - Wall, y, h, out _, out _);                // to the balcony
    }
    /// <summary>A wall's face in the bar's black marble with white veins (Poly Haven's Nero Marquina): slabs about 1.2 m wide
    /// in two rows on gold joints 12 mm, a black skirting 10 cm under a gold base, a violet line at its foot, a gold cap and a
    /// warm cove over it. The face at `c` (PLAN), looking to its `kier` side, along X (`wzdluzX`) or Z from u0 to u1.</summary>
    static void MarmurSciana(BraxChampionsMeshBatch b, bool wzdluzX, float c, float kier, float u0, float u1, float y, float h, out float sw, out int n)
    {
        void Bw(Material m, float ua, float ub, float ya, float yb, float da, float db)
        {
            float w0 = Mathf.Min(c + kier * da, c + kier * db), w1 = Mathf.Max(c + kier * da, c + kier * db);
            if (wzdluzX) B(b, m, ua, ub, ya, yb, w0, w1); else B(b, m, w0, w1, ya, yb, ua, ub);
        }
        n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) * Skala / 1.2f)); sw = (u1 - u0) / n;
        float m0 = y + .12f, m1 = y + h - .08f, mj = (m0 + m1) * .5f;
        Bw(czern, u0, u1, y, y + .1f, 0f, .03f);                                                // the skirting
        Bw(zloto, u0, u1, y + .1f, y + .12f, 0f, .032f);                                        // the gold base
        Bw(ledFiolet, u0, u1, y + .012f, y + .03f, .03f, .045f);                                // the violet line at its foot
        Bw(marmurBar, u0, u1, m0, m1, 0f, .012f);                                               // the slabs
        for (int i = 1; i < n; i++) Bw(zloto, u0 + i * sw - .006f / Skala, u0 + i * sw + .006f / Skala, m0, m1, .012f, .016f);
        Bw(zloto, u0, u1, mj - .006f, mj + .006f, .012f, .016f);
        Bw(zloto, u0, u1, m1, m1 + .02f, 0f, .032f);                                            // the gold cap
        Bw(ledCieply, u0, u1, m1 + .02f, y + h - .02f, .01f, .03f);                             // the warm cove over it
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
            // three bays 8.25 m along the wall (from Z 8.05), each now TWO booths (owner 1.12 20:05 "więcej miejsca sofy",
            // measured): U booths 3.90 x 2.55 m round a 1.30 x 0.90 m table, their backs 9 cm off the wall, an 18 cm screen
            // of black marble 1.35 m high with a gold cap between them and between the bays (as deep as the booths). The
            // board's VIP wall behind each VIP booth, in the board's proportions. (A bay was one booth 6.60 x 5.40 m: 22
            // places round a table for four, 19.7 m2 of empty floor inside it.)
            float xs = Wall + .06f + LozaVipD / Skala, xl = Wall + .06f + LozaVipD * .5f / Skala;
            void Ekran(float zz)
            {
                // (20:04 "żadnych klocków": not a slab) a screen of smoked violet glass 1.35 m high in a gold frame on a black
                // marble foot, as deep as the booths
                float xa = Mathf.Min(M(Wall + .02f), M(xs)), xb = Mathf.Max(M(Wall + .02f), M(xs));
                B(b, czern, xa, xb, y, y + .06f, zz - .03f, zz + .03f);
                KB(b, szkloDrzwi, xa + .02f, xb - .02f, y + .06f, y + 1.33f, zz - .005f, zz + .005f);
                foreach (float xq in new[] { xa + .012f, xb - .012f }) b.Tube(zloto, P(xq, y + .06f, zz), P(xq, y + 1.35f, zz), .02f, 8);
                b.Tube(zloto, P(xa + .012f, y + 1.35f, zz), P(xb - .012f, y + 1.35f, zz), .02f, 8);
                b.Tube(zloto, P(xa + .012f, y + .07f, zz), P(xb - .012f, y + .07f, zz), .012f, 6);
            }
            for (int i = 0; i < 3; i++)
            {
                float z = 8.4f + i * 5.5f + 2.4f, dz = (LozaVipW + .18f) * .5f / Skala;
                foreach (float s in new[] { -1f, 1f })
                {
                    Loza(b, M(xl), y, z + s * dz, prawa ? -90f : 90f, p == 2, StolA, StolA);
                    if (p == 2) ScianaVip(b, prawa, y, z + s * dz, LozaVipW);
                }
                Ekran(z);
                if (i > 0) Ekran(z - 2.75f);
            }
            // (owner 1.12 22:47 "tam, gdzie jest pusto, to robisz po jakimś zajebistym fotelu ... na balkonach"; 22:55 "sofy
            // fotelowe, premium, obite skórą ... jeden po prawej stronie, po lewej, stolik po środku i po drugiej trzecie"; 22:56
            // "tam, gdzie stały te fotele, tam mają stać") between each two of the balcony's edge piers (X 7.5-8, every 4 m: the
            // spans Z 8.5-11.5 ... 20.5-23.5, 4.5 m clear) a group round his table no. 1 (1.084 m, 0.42 m high) set 0.50 m off
            // the glass: a club armchair either side of it facing each other along the balcony, a third across it from the
            // glass facing the dance floor - each 0.35 m from the table's edge (the rule 0.35-0.45). Measured: the group
            // 3.58 m along the balcony (0.46 m to each pier), 2.83 m deep from the glass.
            if (!DrugiRzadGalerii)
                for (float z = 10f; z <= 22.1f; z += 4f)
                {
                    float xt = VoidX0 - (.50f + StolA * .5f) / Skala, od = (StolA * .5f + .35f + .45f) / Skala;
                    Stolik(b, P(M(xt), y, z), Quaternion.Euler(0f, prawa ? -90f : 90f, 0f), StolA, StolA, p == 2, 2);
                    FotelKlubowy(b, P(M(xt), y, z - od), Quaternion.identity);                   // facing +z, to the table
                    FotelKlubowy(b, P(M(xt), y, z + od), Quaternion.Euler(0f, 180f, 0f));
                    FotelKlubowy(b, P(M(xt - od), y, z), Quaternion.Euler(0f, prawa ? -90f : 90f, 0f));   // across, facing the glass
                }
            // (owner 20:34 "drugi rząd lóż ... musisz mi to pokazać"; the 20:30 proposal, measured across the gallery's 11.40 m:
            // the wall's booths 0.09 + 2.55, an aisle 2.40, a second row of the same booths open to the dance floor 2.55, an
            // aisle 2.40, at the balustrade a black marble drink rail 0.35 m at 1.08 m on gold posts with bar chairs every
            // 0.65 m facing the floor, 1.40 m in all = 11.39 m)
            if (DrugiRzadGalerii)
            {
                float xr = xs + 2.22f / Skala;                                      // (the aisles (11.40 - 0.09 - 2 x 2.734 - 1.40) / 2 = 2.22 m)
                for (int i = 0; i < 3; i++)
                {
                    float z = 8.4f + i * 5.5f + 2.4f, dz = (LozaVipW + .18f) * .5f / Skala;
                    foreach (float s in new[] { -1f, 1f }) Loza(b, M(xr + LozaVipD * .5f / Skala), y, z + s * dz, prawa ? -90f : 90f, p == 2, StolA, StolA, true);
                }
                {
                    float xb1 = VoidX0 - .04f, xb0 = xb1 - .35f / Skala, za = 8.2f, zb = StageZ0 - .2f;
                    var ga = P(M((xb0 + xb1) * .5f), y + 1.055f, (za + zb) * .5f);
                    b.RoundedBox(blat, ga, new Vector3(.35f, .05f, (zb - za) * Skala), .012f, Quaternion.identity, 2);
                    B(b, ledCieply, Mathf.Min(M(xb0 + .02f), M(xb1)), Mathf.Max(M(xb0 + .02f), M(xb1)), y + 1.022f, y + 1.03f, za + .02f, zb - .02f);
                    for (float zz = za + .1f; zz < zb; zz += 1.0f) b.Tube(zloto, P(M((xb0 + xb1) * .5f), y, zz), P(M((xb0 + xb1) * .5f), y + 1.03f, zz), .018f, 8);
                    W.Kolizja(ga * K, new Vector3(.35f, .05f, (zb - za) * Skala) * K, Quaternion.identity);
                    for (float zz = za + .35f / Skala; zz < zb - .2f / Skala; zz += .65f / Skala) Hoker(b, P(M(xb0 - .32f / Skala), y, zz), prawa ? Vector3.left : Vector3.right);
                }
            }
            // the back of the gallery (Z 25..31.6): the bar on the left, the toilets on the right (a wall, a door, the sign)
            if (!prawa) BarTyl(b, y, p == 2);
            else
            {
                // (2.12 03:07 owner: "zamuruj je w pizdu, nie ma być żadnej łazienki u góry ... mogą schodzić na dół") no
                // toilets upstairs: the back of the right balcony walled up - no door, nothing behind it
                Mur(b, sciana, true, StageZ0, .15f, VoidX1, PW - Wall, y, y + h);
                Zamurowanie(b, y, h);
            }
            // the gallery's end at the back wall is shut towards the void by the balustrade - the bar's side; the walled-up
            // side by its wall (2.12 02:37: the room behind it was open to the hall over the balustrade)
            if (!prawa) Balustrada(b, VoidX0, StageZ0, VoidX0, PD - Wall, y);
        }
    }

    /// <summary>THE BOARD'S VIP WALL behind a VIP booth, MEASURED on his board against the sofa's back (lb, metres; the
    /// fractions of it from the viewer's left): the panel of wood slats lit warm through their joints 0.073..0.393 (slats
    /// 11 cm, joints 3.75 cm), the pulse in violet neon on black 0.393..0.663, the gold lattice lit warm 0.663..0.783, the VIP
    /// sign (black in a gold frame, the crown over gold letters) 0.155 wide x 1.08 that high, its middle at 0.905; from
    /// 0.95 m (over the sofa's back) to 3.5 m.</summary>
    static void ScianaVip(BraxChampionsMeshBatch b, bool prawa, float y, float z, float lb)
    {
        float M(float x) => prawa ? PW - x : x;
        void Wb(Material m, float w0, float w1, float y0, float y1, float z0, float z1) => B(b, m, Mathf.Min(M(Wall + w0), M(Wall + w1)), Mathf.Max(M(Wall + w0), M(Wall + w1)), y0, y1, Mathf.Min(z0, z1), Mathf.Max(z0, z1));
        // the viewer faces the wall: on the left gallery his right is +z, on the right one -z
        float kier = prawa ? -1f : 1f, lp = lb / Skala, zl = z - kier * lp * .5f;
        float Zt(float t) => zl + kier * t * lp;
        float y0 = y + .95f, y1 = y + 3.5f;
        float s0 = Zt(.073f), s1 = Zt(.393f), p1 = Zt(.663f), l1 = Zt(.783f), zc = Zt(.905f);
        // the slats: wood lit warm 11 cm wide, dark joints 3.75 cm between them
        Wb(czern, 0f, .006f, y0, y1, s0, s1);
        float sa = Mathf.Min(s0, s1), sb = Mathf.Max(s0, s1);
        for (float zz = sa + .02f; zz < sb - .05f; zz += .1f) Wb(drewnoLed, .006f, .05f, y0, y1, zz, Mathf.Min(zz + .075f, sb - .02f));
        // the pulse in violet neon on black
        Wb(czern, 0f, .02f, y0, y1, s1, p1);
        float xn = prawa ? PW - Wall - .05f : Wall + .05f;
        for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
        {
            var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
            float za = s1 + kier * .08f + t0 * (p1 - s1 - kier * .16f), zb2 = s1 + kier * .08f + t1 * (p1 - s1 - kier * .16f);
            b.Tube(ledFiolet, P(xn, (y0 + y1) * .5f + h0 * .7f, za), P(xn, (y0 + y1) * .5f + h1 * .7f, zb2), .022f, 6);
        }
        // the gold lattice on a warm glow
        Wb(drewnoLed, 0f, .006f, y0, y1, p1, l1);
        float la = Mathf.Min(p1, l1), lz = Mathf.Max(p1, l1), sz = (lz - la) / 2f;
        for (int i = -6; i <= 6; i++)
        {
            float xq = xn - (prawa ? -.01f : .01f);
            Vector3 A = P(xq, y0, la + i * sz), Bq = P(xq, y1, la + i * sz + (y1 - y0) / Skala);
            Vector3 C = P(xq, y0, la + i * sz + (y1 - y0) / Skala), D = P(xq, y1, la + i * sz);
            foreach (var (q0, q1) in new[] { (A, Bq), (C, D) })
            {
                float z0 = (q0.z - BZ0) / Skala, z1 = (q1.z - BZ0) / Skala;
                float t0 = Mathf.Clamp01((la - z0) / (z1 - z0)), t1 = Mathf.Clamp01((lz - z0) / (z1 - z0));
                float ta = Mathf.Min(t0, t1), tb = Mathf.Max(t0, t1); if (tb - ta < .02f) continue;
                b.Tube(zloto, Vector3.Lerp(q0, q1, ta), Vector3.Lerp(q0, q1, tb), .014f, 4);
            }
        }
        foreach (float zz in new[] { la, lz }) Wb(zloto, .006f, .03f, y0, y1, zz - .015f, zz + .015f);
        // the VIP sign: 0.155 of the sofa wide (0.60 m on the VIP's 3.90), 1.08 of that high, over the sofa's right end
        float ws = .0775f * lp, hs = .155f * lb * 1.08f, ys = y0 + .35f;
        Wb(czern, 0f, .03f, ys, ys + hs, zc - ws, zc + ws);
        Wb(zloto, .03f, .045f, ys, ys + .035f, zc - ws, zc + ws); Wb(zloto, .03f, .045f, ys + hs - .035f, ys + hs, zc - ws, zc + ws);
        Wb(zloto, .03f, .045f, ys, ys + hs, zc - ws, zc - ws + .023f); Wb(zloto, .03f, .045f, ys, ys + hs, zc + ws - .023f, zc + ws);
        BraxChampionsLetters3D.Text(b, zloto, czern, "VIP", P(M(Wall + .035f), ys + hs * .16f, zc), prawa ? -90f : 90f, .2f, .02f, .12f, ws * Skala * 2f * .78f);
        float yk = ys + hs * .58f, kw = ws * .55f;
        b.Tube(zloto, P(M(Wall + .05f), yk, zc - kw), P(M(Wall + .05f), yk, zc + kw), .014f, 6);
        for (int i = 0; i < 5; i++)
        {
            float zz = zc - kw + i * kw * .5f, hh = (i % 2 == 0 ? .14f : .09f) * hs / .65f;
            b.Tube(zloto, P(M(Wall + .05f), yk, zz), P(M(Wall + .05f), yk + hh, zz + (i - 2) * .008f), .01f, 5);
            b.Cylinder(zloto, P(M(Wall + .05f), yk + hh, zz + (i - 2) * .008f), .016f, .025f, 8);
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
        KB(b, marmurBar, xa, xb, y, y + .9f, zb - .62f, zb - .06f); B(b, blatStol, xa, xb, y + .9f, y + .95f, zb - .66f, zb - .06f);
        // (17:58) his picture of light waves behind the bottles (the viewer looks towards +z: his right is +x)
        float zq = zb - .064f;
        if (!TloPolek(b, P(xb - .1f, y + top, zq), P(xb - .1f, y + 1.05f, zq), P(xa + .1f, y + 1.05f, zq), P(xa + .1f, y + top, zq), 0f))
            B(b, polkaTlo, xa + .1f, xb - .1f, y + 1.05f, y + top, zb - .075f, zb - .06f);
        var runyG = new List<(Vector3 a, Vector3 e, Action kod)>();   // (22:08) his bottles, the whole bar at once
        for (int i = 0; i < 4; i++)
        {
            float ys = y + 1.27f + i * .72f;
            B(b, czern, xa + .1f, xb - .1f, ys, ys + .03f, zb - .3f, zb - .075f);
            B(b, ledCieply, xa + .1f, xb - .1f, ys - .015f, ys, zb - .3f, zb - .28f);
            runyG.Add((P(xa + .14f, ys + .03f, zb - .19f), P(xb - .12f, ys + .03f, zb - .19f),
                () => { for (float x = xa + .2f; x < xb - .15f; x += .15f) Flaszka(b, P(x, ys + .03f, zb - .19f), Flaszek); }));
        }
        StawButelki(runyG, .33f);
        B(b, vip ? zloto : ledCieply, xa, xb, y + top, y + top + .04f, zb - .1f, zb - .06f);
        for (float x = Wall + .7f; x < VoidX0 - 1.4f; x += .9f / Skala) Hoker(b, P(x, y, zb - 3.8f), Vector3.forward);
        KB(b, marmurBar, Wall + .2f, VoidX0 - 1.2f, y + .1f, y + 1.04f, zb - 3.1f, zb - 2.6f); B(b, blatStol, Wall + .15f, VoidX0 - 1.15f, y + 1.04f, y + 1.1f, zb - 3.35f, zb - 2.5f);
        B(b, vip ? zloto : ledFiolet, Wall + .2f, VoidX0 - 1.2f, y + .04f, y + .09f, zb - 3.12f, zb - 3.1f);
        b.Tube(zloto, P(Wall + .3f, y + .2f, zb - 3.42f), P(VoidX0 - 1.3f, y + .2f, zb - 3.42f), .022f, 8);
        for (float x = Wall + .4f; x < VoidX0 - 1.3f; x += 1.2f) b.Tube(zloto, P(x, y + .2f, zb - 3.42f), P(x, y + .2f, zb - 3.12f), .014f, 6);
        for (float x = Wall + .9f; x < VoidX0 - 1.6f; x += 1.1f) Lampa(b, P(x, y + 1.90f, zb - 2.85f), Levels[2] - FFL0 > y + 1f && y < 6f ? Levels[2] - FFL0 - Slab : RoofB - FFL0);
        BraxChampionsLetters3D.Text(b, vip ? zloto : ledBialy, czern, vip ? "BAR VIP" : "BAR", P((Wall + VoidX0) * .5f, y + top + .2f, zb - .08f), 180f, .3f, .03f, .14f, 0f);
    }

    // ================================================================ the DJ stage (plan 01, the board)
    static void Scena(BraxChampionsMeshBatch b)
    {
        // the platform 16 x 4 m, 0.60 m: black panels, a violet line under its lip; steps either side of the booth
        KB(b, sciana, StageX0, StageX1, 0f, StageH - .04f, StageZ0, PD - Wall); B(b, parkiet, StageX0, StageX1, StageH - .04f, StageH, StageZ0 - .06f, PD - Wall);
        Led(b, ledFiolet, StageX0, StageH - .1f, StageZ0 - .07f, StageX1, StageH - .1f, StageZ0 - .07f);
        foreach (float sx in new[] { KonX0 - .3f - KonSchod, KonX1 + .3f })              // (19:40, the board: 3.4 m beside the console)
        {
            for (int i = 0; i < 5; i++)                                                  // six risers of 20 cm, treads 30 cm, magenta noses
            {
                KB(b, sciana, sx, sx + KonSchod, 0f, (i + 1) * .2f, StageZ0 - 1f + i * .2f, StageZ0 - .8f + i * .2f + .001f);
                Led(b, ledMagenta, sx, (i + 1) * .2f - .02f, StageZ0 - 1f + i * .2f - .005f, sx + KonSchod, (i + 1) * .2f - .02f, StageZ0 - 1f + i * .2f - .005f);
            }
        }
        // the wall behind the stage (the backstage behind it, a door at its end) carrying the LED wall 14 x 6 m with the
        // sign PULS and its pulse line
        Mur(b, sciana, true, StageZ1, .2f, StageX0, StageX1, 0f, RoofB - FFL0, (StageX1 - 1.6f, StageX1 - .4f, StageH + 2.2f));
        Drzwi(b, true, StageZ1, .2f, StageX1 - 1.6f, StageX1 - .4f, StageH, 2.2f, -1, null, false);
        Zaplecze(b);                                                                    // (2.12 01:53) the backstage behind it, finished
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
        // THE DJ'S STATION, 1 : 1 WITH THE BOARD (owner 19:40: "stanowisko DJ-a ... to nie jest to samo ... tam są schodki,
        // podesty ... ma być 1 do 1. Inaczej nie puszczę"). Measured on the board's hall (its stage with the steps 310 px,
        // the desk 210 x 57 px, the stage's lip 25 px): a black desk over half the stage, 12 m x 2.8 m on its front.
        // (19:53 "ono jest lekko zaokrąglone, nie jest proste ... taki okrąg zrobiony") its front is an arc: the 12 m chord
        // bowed 0.8 m towards the floor (radius 22.9 m), 0.8 m deep, made of 24 segments - its face, its top 6 cm with a
        // white edge, a magenta line at its foot. On its face white LED slats either side (16 each, 14 cm), and in its middle
        // (19:53 "tamto zdjęcie usuń, wrzuć te, tak żeby było na całości") HIS PICTURE konsola_srodek 2.6 x 2.6 m over the
        // whole height of the face, following the arc in 12 strips, never stretched (1 : 1). The NOVA mixer on its top, the
        // DJ on a riser 1.5 m behind it (his chest at the top, as on the board), the steps 3.4 m beside it.
        float kz = StageZ0 + .05f, kh = KonH; const float top = .06f, cieciwa = (KonX1 - KonX0) * Skala, strzalka = .8f, glab = .8f;
        float R = (cieciwa * cieciwa * .25f + strzalka * strzalka) / (2f * strzalka), th = (float)Math.Asin(cieciwa * .5f / R);
        var Ck = P(20f, 0f, kz) + Vector3.forward * R;                                    // the arc's centre, behind the desk
        Vector3 Luk(float t, float r, float y) => new Vector3(Ck.x + r * Mathf.Sin(t), FFL0 + y, Ck.z - r * Mathf.Cos(t));
        float y0 = StageH, y1 = StageH + kh, rw = R - glab;
        // the front face, the slab's lip and top, the back, both ends; a collider each segment
        void Pas(Material m, float r, float ya, float yb, float t0, float t1) => b.Quad(m, Luk(t0, r, ya), Luk(t0, r, yb), Luk(t1, r, yb), Luk(t1, r, ya));
        const int seg = 24;
        for (int i = 0; i < seg; i++)
        {
            float t0 = -th + i * 2f * th / seg, t1 = t0 + 2f * th / seg, tm = (t0 + t1) * .5f;
            Pas(czern, R, y0, y1, t0, t1);                                                     // the face
            b.Quad(czern, Luk(t1, rw, y0), Luk(t1, rw, y1), Luk(t0, rw, y1), Luk(t0, rw, y0));  // the back
            Pas(czern, R + .04f, y1, y1 + top, t0, t1);                                        // the top's lip
            b.Quad(obudowa, Luk(t0, R + .04f, y1 + top), Luk(t0, rw - .02f, y1 + top), Luk(t1, rw - .02f, y1 + top), Luk(t1, R + .04f, y1 + top));   // its top: (2.12 01:07) the DJ's work surface, a black rubber mat as on a club's booth (the stone read grey under the gear's light)
            b.Quad(czern, Luk(t1, R + .04f, y1), Luk(t1, R, y1), Luk(t0, R, y1), Luk(t0, R + .04f, y1));                                          // its overhang's underside
            Pas(ledBialy, R + .046f, y1 + .015f, y1 + top - .015f, t0, t1);                    // the top's white edge
            Pas(ledMagenta, R + .01f, y0 + .01f, y0 + .04f, t0, t1);                           // the foot's magenta line
            var sr = Luk(tm, R - glab * .5f, y0 + kh * .5f); var roz = new Vector3(2f * R * Mathf.Sin((t1 - t0) * .5f), kh, glab);
            W.Kolizja(sr * K, roz * K, Quaternion.Euler(0f, -tm * Mathf.Rad2Deg, 0f));
        }
        foreach (float tk in new[] { -th, th })                                                // the ends
        {
            if (tk < 0f) b.Quad(czern, Luk(tk, rw, y0), Luk(tk, rw, y1 + top), Luk(tk, R + .04f, y1 + top), Luk(tk, R + .04f, y0));
            else b.Quad(czern, Luk(tk, R + .04f, y0), Luk(tk, R + .04f, y1 + top), Luk(tk, rw, y1 + top), Luk(tk, rw, y0));
        }
        // (20:00) the desk's ends were wrapped back by black cheeks 2.6 m tall to behind the riser - (2.12 01:07 "tam nie ma jak
        // wejść, kurwa, człowiek") they shut the DJ in: gone. The ends are finished instead: a white frame round each end face
        // and a magenta line at its foot, as the front
        foreach (float tk in new[] { -th, th })
        {
            Vector3 ea(float r, float y) => Luk(tk, r, y);
            float rr = R + .04f, ri = rw;
            b.Tube(ledBialy, ea(rr - .03f, y0 + .06f), ea(rr - .03f, y1 + top - .03f), .012f, 6); b.Tube(ledBialy, ea(ri + .03f, y0 + .06f), ea(ri + .03f, y1 + top - .03f), .012f, 6);
            b.Tube(ledBialy, ea(rr - .03f, y1 + top - .03f), ea(ri + .03f, y1 + top - .03f), .012f, 6); b.Tube(ledMagenta, ea(rr - .03f, y0 + .03f), ea(ri + .03f, y0 + .03f), .015f, 6);
        }
        // his picture in the middle: a square as tall as the face (less 10 cm a side), in a thin white frame
        float bok = kh - .2f, fc = bok * .5f / R, py0 = y0 + .1f, py1 = py0 + bok;
        var srodek = Obraz("konsola_srodek");
        if (srodek)
        {
            const int pasy = 12;
            for (int j = 0; j < pasy; j++)
            {
                float ta = -fc + j * 2f * fc / pasy, tb = ta + 2f * fc / pasy, ua = (float)j / pasy, ub = (float)(j + 1) / pasy;
                b.QuadUV(srodek, Luk(tb, R + .012f, py1), Luk(tb, R + .012f, py0), Luk(ta, R + .012f, py0), Luk(ta, R + .012f, py1),
                         new Vector2(ub, 1f), new Vector2(ub, 0f), new Vector2(ua, 0f), new Vector2(ua, 1f));
            }
        }
        else BraxBuildQuality.Warn("DO POPRAWKI PULS_KONSOLA_SRODEK: " + GrafikiFolder + "konsola_srodek.png");
        float fr = .03f / R;
        Pas(ledBialy, R + .016f, py0 - .03f, py0, -fc - fr, fc + fr); Pas(ledBialy, R + .016f, py1, py1 + .03f, -fc - fr, fc + fr);
        Pas(ledBialy, R + .016f, py0, py1, -fc - fr, -fc); Pas(ledBialy, R + .016f, py0, py1, fc, fc + fr);
        // the white slats either side of it in a framed panel (owner 20:00, the desk from the side: "myślisz, że to jest
        // OK?" - flat stripes on a black box): a light rail over and under each panel, a black frame 4 cm proud round it,
        // 20 slats 10 cm at a 22 cm pitch (the board: a slat half its pitch)
        float ys0 = y0 + .22f, ys1 = y1 - .2f, sw = .10f / R;
        foreach (float sg in new[] { -1f, 1f })
        {
            float ta = fc + .14f / R, tb = th - .12f / R, krok = (tb - ta - sw) / 19f;
            float pa = sg < 0f ? -tb - .03f / R : ta - .03f / R, pb = sg < 0f ? -ta + .03f / R : tb + .03f / R;
            Pas(ledBialy, R + .02f, ys0 - .05f, ys0 - .03f, pa, pb); Pas(ledBialy, R + .02f, ys1 + .03f, ys1 + .05f, pa, pb);   // the rails
            Pas(czern, R + .04f, ys0 - .09f, ys0 - .05f, pa, pb); Pas(czern, R + .04f, ys1 + .05f, ys1 + .09f, pa, pb);       // the frame
            Pas(czern, R + .04f, ys0 - .05f, ys1 + .05f, pa, pa + .04f / R); Pas(czern, R + .04f, ys0 - .05f, ys1 + .05f, pb - .04f / R, pb);
            for (int i = 0; i < 20; i++)
            {
                float t0 = ta + i * krok, t1 = t0 + sw;
                if (sg < 0f) { float u = -t1; t1 = -t0; t0 = u; }
                Pas(ledBialy, R + .012f, ys0, ys1, t0, t1);
            }
        }
        W.Lampa("PULS | konsola DJ", P(20f, StageH + 1.5f, kz - 1.4f) * K, 1.0f, 9f * K, new Color(1f, .82f, .58f)); Lampy++;
        // (2.12 01:07 "nie ma miejsca na konsolę ... nie ma nic, żeby konsoleta stała, cały sprzęt DJ-a ... tam nie ma jak
        // wejść") THE DJ'S BOOTH MADE WORKABLE, measured as a club's: the desk's top (0.80 m deep, 2.86 m over the stage) is the
        // work surface, so the DJ's floor is 1.75 m over the stage - the top at 1.11 m over his feet (a booth's 0.95-1.10 m), the
        // whole of him from the waist up seen from the hall. The riser follows the desk's arc (strips of 0.75 m, its front 1 cm
        // off the desk's back), 9 m wide (X 17..23) and 2.6-3.0 m deep to Z 27.6, black rubber (the PA's coat), a magenta
        // line round its edge, a gold rail 1.0 m round its back and sides; up to it from the stage's floor a flight each side
        // (10 risers of 17.5 cm, treads 28 cm, 1.05 m wide, magenta noses, a gold hand rail), clear of the desk's ends. The NOVA
        // mixer (a flat 2-box model) is replaced by the set below.
        const float pod = 1.75f, rzB = 27.6f, st = .175f, tr = .28f / Skala, sz0 = 26.55f, sz1 = 27.25f;
        float ZTylu(float xp) { var wx = P(xp, 0f, 0f).x; float t = (float)Math.Asin(Mathf.Clamp((wx - Ck.x) / rw, -1f, 1f)); return (Ck.z - rw * Mathf.Cos(t) - BZ0) / Skala; }
        for (int i = 0; i < 12; i++)
        {
            float xa = 17f + i * .5f, xb = xa + .5f, za = Mathf.Max(ZTylu(xa), ZTylu(xb)) + .01f / Skala;
            KB(b, obudowa, xa, xb, StageH, StageH + pod, za, rzB);
        }
        B(b, ledMagenta, 17f, 23f, StageH + pod - .03f, StageH + pod - .01f, rzB, rzB + .01f);
        foreach (float xs in new[] { 17f, 23f }) B(b, ledMagenta, xs < 20f ? xs - .01f : xs, xs < 20f ? xs : xs + .01f, StageH + pod - .03f, StageH + pod - .01f, ZTylu(xs), rzB);
        foreach (float sg in new[] { -1f, 1f })
        {
            float xe = sg < 0f ? 17f : 23f;                                                   // the riser's edge the flight meets
            for (int k = 0; k < 10; k++)
            {
                float xo = xe + sg * (10 - k) * tr, xi = xe + sg * (9 - k) * tr;             // step k from the bottom
                KB(b, obudowa, Mathf.Min(xo, xi), Mathf.Max(xo, xi), StageH, StageH + (k + 1) * st, sz0, sz1);
                Led(b, ledMagenta, xo - sg * .004f, (k + 1) * st - .015f + StageH, sz0, xo - sg * .004f, (k + 1) * st - .015f + StageH, sz1);
            }
            // the hand rail on the flight's back side, from its foot to the riser, 0.9 m over the noses
            float xb0 = xe + sg * 10 * tr;
            b.Tube(zloto, P(xb0, StageH + st + .9f, sz1 - .03f), P(xe, StageH + pod + .9f, sz1 - .03f), .02f, 8);
            foreach (var (xx, yy) in new[] { (xb0, StageH + st), (xe, StageH + pod) }) b.Tube(zloto, P(xx, yy, sz1 - .03f), P(xx, yy + .9f, sz1 - .03f), .018f, 8);
        }
        // the gold rail round the riser's back and sides (1.0 m), open where the flights come up
        {
            float ry = StageH + pod, rh = 1.0f; Vector3 Pt(float x, float z, float y) => P(x, y, z);
            void Odcinek(Vector3 a2, Vector3 e2)
            {
                b.Tube(zloto, a2 + Vector3.up * rh, e2 + Vector3.up * rh, .02f, 8);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a2, e2) / 1.4f));
                for (int k = 0; k <= n; k++) { var pp = Vector3.Lerp(a2, e2, (float)k / n); b.Tube(zloto, pp, pp + Vector3.up * rh, .016f, 8); }
                b.Tube(zloto, a2 + Vector3.up * rh * .5f, e2 + Vector3.up * rh * .5f, .01f, 6);
                var c2 = (a2 + e2) * .5f + Vector3.up * rh * .5f; var dl = e2 - a2;
                W.Kolizja(c2 * K, new Vector3(Mathf.Abs(dl.x) + .05f, rh, Mathf.Abs(dl.z) + .05f) * K, Quaternion.identity);
            }
            Odcinek(Pt(17.03f, ZTylu(17f) + .03f, ry), Pt(17.03f, sz0, ry));
            Odcinek(Pt(17.03f, sz1, ry), Pt(17.03f, rzB - .02f, ry));
            Odcinek(Pt(17.03f, rzB - .02f, ry), Pt(22.97f, rzB - .02f, ry));
            Odcinek(Pt(22.97f, rzB - .02f, ry), Pt(22.97f, sz1, ry));
            Odcinek(Pt(22.97f, sz0, ry), Pt(22.97f, ZTylu(23f) + .03f, ry));
        }
        // the desk's back to the DJ: a warm light strip under its top's edge
        for (int i = 0; i < seg; i++)
        {
            float t0 = -th + i * 2f * th / seg, t1 = t0 + 2f * th / seg;
            b.Quad(ledCieply, Luk(t1, rw - .003f, y1 - .04f), Luk(t1, rw - .003f, y1 - .015f), Luk(t0, rw - .003f, y1 - .015f), Luk(t0, rw - .003f, y1 - .04f));
        }
        // THE DJ'S SET on the desk's top, made from code as the region's stools are, measured on the club standard (a Pioneer
        // CDJ-3000 329 x 453 x 118 mm, jog wheel 206 mm, a 9" screen; a DJM-A9 mixer 396 x 463 x 108 mm): four players either
        // side of a four-channel mixer, 30 cm from the DJ's edge, a laptop on its stand right of them, two booth monitors at
        // the set's ends turned to his head; each part square to the arc where it stands
        {
            float yTop = y1 + top;
            (Vector3 p, Quaternion q) Na(float dx, float d)
            { float r = rw + d, t = (float)Math.Asin(Mathf.Clamp(dx / r, -1f, 1f)); return (Luk(t, r, yTop), Quaternion.Euler(0f, -t * Mathf.Rad2Deg, 0f)); }
            float[] gracze = { -.885f, -.545f, .545f, .885f };
            foreach (float dx in gracze) { var (pp, qq) = Na(dx, .30f); OdtwarzaczDJ(b, pp, qq); }
            { var (pp, qq) = Na(0f, .30f); MikserDJ(b, pp, qq); }
            { var (pp, qq) = Na(1.34f, .33f); LaptopDJ(b, pp, qq); }
            foreach (float dx in new[] { -1.62f, 1.62f })
            {
                var (pp, qq) = Na(dx, .48f); const float sm = .42f;
                b.RoundedBox(czern, pp + Vector3.up * .01f, new Vector3(.32f, .02f, .28f), .005f, qq, 1);          // a pad under it
                Kolumna(b, Gora, pp + Vector3.up * (.02f + 1.22f * sm * .5f), qq.eulerAngles.y, -8f, sm);
            }
            W.Lampa("PULS | konsola DJ (nad sprzętem)", Na(0f, -.4f).p * K + Vector3.up * 1.6f * K, .4f, 3.5f * K, new Color(1f, .9f, .78f)); Lampy++;   // soft, from over the DJ: the gear lit, the black top not washed grey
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
            Slup(p + Vector3.up * .15f, new Vector3(p.x, RoofB, p.z));
        }
        // (2.12 01:27 "na sztywnym, przymocowane do sufitu") the trusses carry the flown speakers, so they stand on rigid black
        // square columns 120 x 120 mm from the roof's slab (a plate 400 x 400 mm at each end), not on rods; the stage truss on
        // four, two of them over the speakers
        foreach (float x in new[] { StageX0 + .5f, StageX0 + 2f, StageX1 - 2f, StageX1 - .5f }) Slup(P(x, yr + .15f, StageZ0 + .3f), P(x, RoofB - FFL0, StageZ0 + .3f));
        void Slup(Vector3 a, Vector3 e)
        {
            b.Box(stal, (a + e) * .5f, new Vector3(.12f, e.y - a.y, .12f), Quaternion.identity);
            b.Box(kopulka, e + Vector3.down * .01f, new Vector3(.4f, .02f, .4f), Quaternion.identity);
            b.Box(kopulka, a + Vector3.up * .01f, new Vector3(.3f, .02f, .3f), Quaternion.identity);
        }
        // a violet ring of light inside the truss ring (the board's lit circle over the floor)
        for (int i = 0; i < 48; i++)
        {
            float a0 = i * Mathf.PI * 2f / 48f, a1 = (i + 1) * Mathf.PI * 2f / 48f;
            b.Tube(ledCieply, c + new Vector3(Mathf.Cos(a0) * 5.1f * Skala, -.2f, Mathf.Sin(a0) * 5.1f * Skala), c + new Vector3(Mathf.Cos(a1) * 5.1f * Skala, -.2f, Mathf.Sin(a1) * 5.1f * Skala), .04f, 6);   // (the board: a warm ring)
        }
        // the pulse line in the dance floor (the board): a magenta trace across it, flush; (2.12 00:46, the LED floor made an
        // 18 m square over its place, Z 13.7..17.4) it runs before the LED floor, by the hall's doors: its base at Z 9.6, its
        // peaks half as high (Z 8.94..10.8, clear of the floor's violet edge at 8.36 and the LED's frame at 11.86)
        for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
        {
            var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
            Vector3 a = P(Mathf.Lerp(12f, 28f, t0), .012f, 9.6f + h0 * 1.2f), e = P(Mathf.Lerp(12f, 28f, t1), .012f, 9.6f + h1 * 1.2f);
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
        // 10.12 (owner 02:55 "tych flag to porób w jednym miejscu, jak jest puls, na przykład ... po parę sztuk ... podubluj"):
        // two masts either side of the carpet, 3 m apart (the outer pair as far from the palms before the front as the inner)
        foreach (float dx in new[] { -27f, -24f, 24f, 27f })                            // (16:48: clear of the sign - they stood before its letters)
        {
            var p = new Vector3(cx + dx, FFL0, Z0 + 7.5f);
            b.Cylinder(stal, p, .07f, 10f, 12); W.Kolizja((p + Vector3.up * 1.2f) * K, new Vector3(.3f, 2.4f, .3f) * K, Quaternion.identity);
            // 10.12 (owner 02:44 "na przykład przed dyskoteką"): the violet banner with its white pulse line and PULS waving from
            // the mast (BraxChampionsFlagi, its picture flagi_miasta.py), 1.3 x 4.6 m as it hung
            // his PULS CLUB banner (BraxChampionsFlagi.Flaga), 3.4 m tall; without his picture the violet pulse banner as it hung
            BraxChampionsFlagi.Flaga(g, "PULS: baner PULS CLUB (powiewa) " + (dx < 0f ? "zachodni " : "wschodni ") + Mathf.Abs(dx).ToString("0"),
                BraxChampionsFlagi.PulsClub, BraxChampionsFlagi.PulsBaner, new Vector3(p.x + .07f, FFL0 + 9.8f, p.z) * K, Vector3.right, 3.4f, K, .05f, 2.4f);
            Flag++;
        }
        // (17:03, his picture of the entrance) gold rope posts either side of the carpet, a red rope between them - made as
        // R1's NOVA makes its own, from the kit; four black planters by the doors for the palms below
        foreach (float sx in new[] { 18.25f, 21.75f })
        {
            Vector3? poprz = null;
            foreach (float sz in new[] { -Ok - PSr - 1.3f, -Ok - PSr - 3.1f, -Ok - PSr - 4.9f })
            {
                var sp = P(sx, .012f, sz);
                b.Cylinder(zloto, sp, .16f, .03f, 16); b.Cylinder(zloto, sp, .028f, .92f, 10); b.Cylinder(zloto, sp + Vector3.up * .92f, .05f, .07f, 12);
                W.Kolizja((sp + Vector3.up * .5f) * K, new Vector3(.2f, 1f, .2f) * K, Quaternion.identity);
                if (poprz.HasValue) b.Tube(dywan, poprz.Value + Vector3.up * .88f, sp + Vector3.up * .88f, .022f, 6, 8, .22f);
                poprz = sp; Slupkow++;
            }
        }
        float zd = -Ok - PSr - .75f;                                                     // (the planters before the block's face)
        var donice = new[] { P(15.1f, 0f, zd), P(24.9f, 0f, zd), P(11.6f, 0f, zd), P(28.4f, 0f, zd) };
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
        // the sides' neon pulse (the board's side view): magenta over the violet bay beside the exit's block (Z 16.5..19.75)
        foreach (bool prawa in new[] { false, true })
        {
            float x = prawa ? PW + d + .35f : -d - .35f;
            for (int i = 0; i + 1 < PulsKsztalt.Length; i++)
            {
                var (t0, h0) = PulsKsztalt[i]; var (t1, h1) = PulsKsztalt[i + 1];
                b.Tube(ledMagenta, P(x, 8.2f + h0 * 4.2f, 16.65f + t0 * 2.95f), P(x, 8.2f + h1 * 4.2f, 16.65f + t1 * 2.95f), .09f, 6);   // (the board: as tall as a storey)
            }
            foreach (float z in new[] { 16.65f, 19.6f }) b.Tube(czern, P(x, 8.2f, z), P(prawa ? PW + d + .07f : -d - .07f, 8.2f, z), .025f, 5);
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
    /// dust cap. The cones are objects of their own that MOVE WITH THE MUSIC (BraxChampionsMembrany reads the hall's music
    /// from BraxClaudeMuzyka - (2.12 04:04) the set from R1's Stary Rynek balcony, without its pack Industrial Pulse): bass
    /// drivers on the kick, the tops' on the mids (owner 04:23 "żeby te membrany chodziły ... jak bas leci").</summary>
    const int Glowna = 0, Sub = 1, Gora = 2, SubPion = 3;   // (2.12 04:06) SubPion: the same 2 x 21" sub STANDING - 0.74 wide, 1.30 tall
    struct Przetwornik { public string id; public float otwor, kosz, rant, glebokosc, cewka, kopulka; public int boki; }
    static readonly Przetwornik G21 = new Przetwornik { id = "21 cali", otwor = .255f, kosz = .292f, rant = .224f, glebokosc = .19f, cewka = .076f, kopulka = .056f, boki = 24 };
    static readonly Przetwornik G18 = new Przetwornik { id = "18 cali", otwor = .215f, kosz = .25f, rant = .188f, glebokosc = .16f, cewka = .066f, kopulka = .048f, boki = 24 };
    static readonly Przetwornik G12 = new Przetwornik { id = "12 cali", otwor = .150f, kosz = .178f, rant = .130f, glebokosc = .105f, cewka = .048f, kopulka = .034f, boki = 18 };
    static readonly List<Transform> membrany = new List<Transform>();
    static readonly List<float> skoki = new List<float>();
    static readonly List<int> pasma = new List<int>();
    static readonly List<Vector3> zrodla = new List<Vector3>();
    static readonly Dictionary<string, (Mesh mesh, Material mat)[]> stozki = new Dictionary<string, (Mesh mesh, Material mat)[]>();
    public static int Kolumn, Membran, Utworow;
    /// <summary>The hall is built at 1.5 x (Skala): its PA too - the mains x 1.8 (they hang 8-11.5 m up in a hall 36 m
    /// wide), the stacks x 1.5, the fills x 1.25 (3-4.6 m over the floor).</summary>
    public const float SkalaGlownej = 1.8f, SkalaStosu = 1.5f, SkalaWypelnien = 1.25f;
    public const string MuzykaPlik = "Assets/Claude/Audio/industrial_pulse_petla.ogg";
    static GameObject muzykaSali; static float[] mapaSetu;   // (2.12 04:04) the hall's music and its beat map, for the light show

    static void Naglosnienie(BraxChampionsMeshBatch b)
    {
        membrany.Clear(); skoki.Clear(); pasma.Clear(); zrodla.Clear(); stozki.Clear(); Kolumn = Membran = 0;
        // (10.12 04:52) his speakers in place of the PA from code (GlosnikiWlasciciela); without his pack the PA from code
        if (!GlosnikiWlasciciela(b))
        {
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
            // (the board) beside the stage's stairs, on the floor: a block of four subs, two by two, against the stage's front.
            // (owner 2.12 04:06, of this block: "te głośniki, co leżą na ziemi. One nie powinny stać? ... te wielkie") the four
            // subs STAND: each turned upright (0.74 x 1.30 m at s = 1, its two drivers one over the other), two columns of two
            // - the block 2.2 m wide and 3.9 m tall instead of 4.0 x 2.2 m lying, its front against the stage as before
            {
                const float s = SkalaStosu; var stopa = new Vector3(PX(prawa ? 29.4f : 10.6f), FFL0, PZ(StageZ0 - 1f));   // (the board: at the stage's outer corners, clear of its steps)
                foreach (float dx in new[] { -.375f, .375f })
                    for (int k = 0; k < 2; k++) Kolumna(b, SubPion, stopa + new Vector3(dx * s, (.015f + .65f + k * 1.3f) * s, 0f), 180f, 0f, s);
                W.Kolizja((stopa + new Vector3(0f, 1.315f * s, .5f * s)) * K, new Vector3(1.5f * s, 2.63f * s, 1f * s) * K, Quaternion.identity);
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
        }
        // THE MUSIC and the cones that move with it: one source for the whole building (BraxClaudeMuzyka: full inside,
        // muffled through the walls outside, louder near a speaker), one component reading it for every cone. (owner 2.12
        // 04:04 "W miasto R1 na Starym Rynku na balkonie jest set. Puść go w tej dyskotece") the SET from R1's balcony - the
        // owner's pack, staged in CI (BraxChampionsPulsEfekty.SetZBalkonu: streamed, Vorbis 0.3, its beat map drives the
        // lights); without the pack (no KLUCZ) the hall's old loop
        // 8.12 (owner 21:12 "Tu masz muzykę, którą musimy dać do pulsa ... za każdym razem jak się wejdzie, to leci inna";
        // "wejście i wyjście, przełącza muzykę. Ale jest wszystko razem zapętlone"; 21:33 "set ma być pierwszy, tak jak był"):
        // the balcony's set first, then his tracks, IN TURN - a game starts with the set, every later entry into the hall the
        // next one, at a track's end the next one, the list round and round (BraxChampionsPulsPlaylista)
        var lista = BraxChampionsPulsEfekty.Playlista();
        mapaSetu = lista.Count > 0 ? lista[0].mapa : null;
        var klip = lista.Count > 0 ? lista[0].klip : null;
        var g = new GameObject("PULS | muzyka (" + (lista.Count > 0 ? lista.Count + " utworów na zmianę, w pętli" : "Industrial Pulse") + ") i membrany głośników").transform;
        g.SetParent(korzen, false); g.position = P(20f, 3f, 16.5f) * K;
        muzykaSali = g.gameObject;
        if (!klip && File.Exists(MuzykaPlik)) { BraxClaudeOsiedle.StreamAudio(MuzykaPlik); klip = AssetDatabase.LoadAssetAtPath<AudioClip>(MuzykaPlik); }
        if (!klip) BraxBuildQuality.Warn("DO POPRAWKI PULS_MUZYKA: " + BraxChampionsPulsEfekty.SetDj + " / " + MuzykaPlik);
        else if (!BraxChampionsPulsEfekty.ZSetu) BraxBuildQuality.Warn("DO POPRAWKI PULS_SET: brak paczki seta z balkonu (" + BraxChampionsPulsEfekty.SetDj + ") - " + (lista.Count > 0 ? "grają same utwory właściciela" : "gra Industrial Pulse"));
        var mz = g.gameObject.AddComponent<BraxClaudeMuzyka>();
        mz.utwor = klip; mz.glosnosc = .55f; mz.wygaszenie = 3f;
        // 9.12 (owner: "Przy głośniku słychać ją mocno"): loud at a speaker (x1.8: full volume at the stacks and cabinets), half way
        // 4 m from it, the hall's quiet corners at 0.45 - not the same everywhere inside as the sum of all the speakers made it
        mz.przyGlosniku = 1.8f;
        if (lista.Count > 0)
        {
            var pl = g.gameObject.AddComponent<BraxChampionsPulsPlaylista>();
            pl.muzyka = mz; pl.utwory = lista.Select(u => u.klip).ToArray(); pl.tytuly = lista.Select(u => u.tytul).ToArray(); pl.bpm = lista.Select(u => u.bpm).ToArray();
            var mapy = new List<float>(); var od = new List<int>(); var ile = new List<int>();
            foreach (var u in lista) { od.Add(mapy.Count); ile.Add(u.mapa != null ? u.mapa.Length : 0); if (u.mapa != null) mapy.AddRange(u.mapa); }
            pl.mapy = mapy.ToArray(); pl.mapaOd = od.ToArray(); pl.mapaIle = ile.ToArray();
            Utworow = lista.Count;
        }
        Vector3 smin = new Vector3(PX(Wall), FFL0, PZ(Wall)) * K, smax = new Vector3(PX(PW - Wall), RoofB, PZ(PD - Wall)) * K;
        mz.wnetrze = new Bounds((smin + smax) * .5f, smax - smin);
        mz.glosniki = zrodla.Select(v => v * K).ToArray();
        var mem = g.gameObject.AddComponent<BraxChampionsMembrany>();
        mem.muzyka = mz; mem.membrany = membrany.ToArray(); mem.skok = skoki.ToArray(); mem.pasmo = pasma.ToArray(); mem.zasieg = 75f * K;
    }

    // ================================================================ HIS SPEAKERS (owner 10.12 04:52)
    /// <summary>(owner 10.12.2026 04:52 "Masz tutaj głośniki, które masz podmienić w tej imprezie Puls, co mamy. I mają być
    /// większe, mniejsze, masz ładnie porozmieszczać i przy głośniku ma być zawsze głośniej") his BRAXHORN AUDIO party
    /// speakers (his encrypted pack braxhorn-sklep-glosniki-01 -> glosniki_01: unity-tools/mistrzowie/glosniki/glosniki_01.py)
    /// in place of the PA from code, in four sizes:
    ///   - the two BIG ones hung where the mains hung (1.12 17:52 "wiszące dwa duże wyżej"): STAGE 1800 x 2.3 (2.4 m), on the
    ///     same rigid steel from the stage's truss (ZawieszenieSztywne), tilted 12 degrees to the floor, turned 8 degrees in;
    ///   - a TOWER on each of the stage's front corners where the standing subs stood: THUNDER XL x 2.0 (2.9 m);
    ///   - the dance floor's back corners: STAGE 1800 x 1.6 (1.7 m), aimed at its middle;
    ///   - the FILLS under the link and the galleries: PULSE 1200 x 1.0 (1.24 m) in their yokes from the soffit;
    /// their cones pump with the music (BraxChampionsMembrany: his MEMBRANE parts, their origin on the rim, Z out), each its
    /// far level (LOD1, 10 %), each a source of the hall's music - loud by any of them (przyGlosniku 1.8). False (and the PA
    /// from code) when his pack is not in this checkout.</summary>
    const string PaczkaGlosnikow = "glosniki_01";
    public static int GlosnikowWlasciciela;
    [Serializable] class MembranaGl { public string nazwa; public float[] c; public float r, glebokosc; }
    [Serializable] class ProfilGl { public float szerokosc, wysokosc, glebokosc, przod; public float[] min, max; public MembranaGl[] membrany; }
    static readonly Dictionary<string, ProfilGl> profileGl = new Dictionary<string, ProfilGl>();

    static ProfilGl ProfilGlosnika(string m)
    {
        if (profileGl.TryGetValue(m, out var p)) return p;
        string json = BraxMiastoAssety.Baza + PaczkaGlosnikow + "/" + m + ".json";
        p = File.Exists(json) && BraxMiastoAssety.Model(PaczkaGlosnikow, m) ? JsonUtility.FromJson<ProfilGl>(File.ReadAllText(json)) : null;
        if (p != null && (p.min == null || p.min.Length != 3 || p.max == null || p.max.Length != 3 || p.wysokosc < .3f)) p = null;
        profileGl[m] = p; return p;
    }

    static bool GlosnikiWlasciciela(BraxChampionsMeshBatch b)
    {
        profileGl.Clear(); GlosnikowWlasciciela = 0;
        if (ProfilGlosnika("pulse_1200") == null || ProfilGlosnika("thunder_xl") == null || ProfilGlosnika("stage_1800") == null)
        {
            BraxBuildQuality.Warn("DO POPRAWKI PULS_GLOSNIKI: brak głośników właściciela (paczka braxhorn-sklep-glosniki-01, install_sklep_modele.py) - nagłośnienie z kodu jak było");
            return false;
        }
        float yr = RoofB - FFL0 - 2.6f, linaDo = FFL0 + yr - .15f;                    // the stage truss's bottom chord (as the PA from code)
        var stage = ProfilGlosnika("stage_1800"); var thunder = ProfilGlosnika("thunder_xl"); var pulse = ProfilGlosnika("pulse_1200");
        float zsS = (stage.min[2] + stage.max[2]) * .5f, zsP = (pulse.min[2] + pulse.max[2]) * .5f;
        foreach (bool prawa in new[] { false, true })
        {
            float sg = prawa ? 1f : -1f;
            // the big one hung: its top's middle where the main's was, tilted 12 degrees to the floor, turned 8 degrees in
            {
                var q = Quaternion.Euler(12f, 180f + sg * 8f, 0f);
                var wierzch = new Vector3(PX(prawa ? 26.8f : 13.2f), linaDo - 3.2f, PZ(StageZ0 + .3f));
                var t = GlosnikWlasciciela("stage_1800", new Vector3(0f, stage.wysokosc, zsS), wierzch, q, 2.3f, false, "wiszący duży " + (prawa ? "prawy" : "lewy"));
                var pL = t.TransformPoint(new Vector3(-stage.szerokosc * .3f, stage.wysokosc + .01f, zsS)) / K;
                var pP = t.TransformPoint(new Vector3(stage.szerokosc * .3f, stage.wysokosc + .01f, zsS)) / K;
                var przod = t.TransformPoint(new Vector3(0f, stage.wysokosc + .01f, stage.przod - .06f)) / K;
                ZawieszenieSztywne(b, pL, pP, przod, linaDo);
            }
            // the tower on the stage's front corner (where the standing subs stood), facing the dance floor
            GlosnikWlasciciela("thunder_xl", new Vector3(0f, 0f, thunder.przod), new Vector3(PX(prawa ? 29.4f : 10.6f), FFL0, PZ(StageZ0 - 1f)),
                               Quaternion.Euler(0f, 180f, 0f), 2.0f, true, "wieża przy scenie " + (prawa ? "prawa" : "lewa"));
            // the dance floor's back corner, aimed at its middle
            {
                var c = P(prawa ? 30.6f : 9.4f, 0f, 9.4f); var k = P(20f, 0f, 16.5f) - c; k.y = 0f; k.Normalize();
                GlosnikWlasciciela("stage_1800", new Vector3(0f, 0f, stage.przod), c + k * .4f, Quaternion.LookRotation(k, Vector3.up), 1.6f, true, "tylny róg parkietu " + (prawa ? "prawy" : "lewy"));
            }
        }
        // the fills: in a yoke under the soffit 3.1..4.3 m over the floor, tilted 10 degrees, aimed at the dance floor
        float sufit = FFL0 + Levels[1] - FFL0 - Slab;
        void Wypelnienie(float x, float z, Vector3 cel)
        {
            var c = P(x, 3.7f, z); var k = cel - c; float yaw = Mathf.Atan2(k.x, k.z) * Mathf.Rad2Deg;
            var t = GlosnikWlasciciela("pulse_1200", new Vector3(0f, pulse.wysokosc * .5f, zsP), c, Quaternion.Euler(10f, yaw, 0f), 1.0f, false, "wypełnienie");
            // the yoke: two arms on pivots at its sides, a bar over it, a pipe to the soffit with its plate
            var yq = Quaternion.Euler(0f, yaw, 0f); var prawo = yq * Vector3.right; var pc = t.TransformPoint(new Vector3(0f, pulse.wysokosc * .5f, zsP)) / K;
            float W2 = pulse.szerokosc * .5f, hy = pulse.wysokosc * .5f + .12f;
            foreach (float su in new[] { -1f, 1f })
            {
                var a0 = pc + prawo * su * (W2 + .035f);
                b.Box(czern, a0 + Vector3.up * hy * .5f, new Vector3(.05f, hy, .05f), yq);
                b.Cylinder(stal, pc + prawo * su * W2, .04f, .06f, 12, yq * Quaternion.Euler(0f, 0f, su < 0f ? 90f : -90f), true);
            }
            b.Box(czern, pc + Vector3.up * hy, new Vector3(pulse.szerokosc + .12f, .05f, .05f), yq);
            b.Tube(czern, pc + Vector3.up * hy, new Vector3(pc.x, sufit, pc.z), .03f, 8);
            b.Box(czern, new Vector3(pc.x, sufit - .01f, pc.z), new Vector3(.18f, .02f, .18f), yq);
        }
        foreach (float x in new[] { 11f, 16f, 24f, 29f }) Wypelnienie(x, 7.72f, P((x + 20f) * .5f, 0f, 16f));
        foreach (float z in new[] { 14f, 22f })
        {
            Wypelnienie(VoidX0 - .45f, z, P(20f, 0f, (z + 16.5f) * .5f));
            Wypelnienie(VoidX1 + .45f, z, P(20f, 0f, (z + 16.5f) * .5f));
        }
        Debug.Log("MISTRZOWIE_PULS_GLOSNIKI_WLASCICIELA " + GlosnikowWlasciciela + " (2 wiszące STAGE 1800 x2.3, 2 wieże THUNDER XL x2.0, 2 tylne STAGE 1800 x1.6, 8 wypełnień PULSE 1200 x1.0) membran=" + Membran + " zrodel=" + zrodla.Count);
        return true;
    }

    /// <summary>His speaker `m` x s turned by q: its point `kotwica` (its own metres: across, up from its feet, forward) on
    /// `gdzie` (nominal world). Its cones to the hall's membranes, its far level, a box round it (kolizja), a source of the
    /// hall's music at its front's middle.</summary>
    static Transform GlosnikWlasciciela(string m, Vector3 kotwica, Vector3 gdzie, Quaternion q, float s, bool kolizja, string opis)
    {
        var p = ProfilGlosnika(m); var src = BraxMiastoAssety.Model(PaczkaGlosnikow, m);
        var g = UnityEngine.Object.Instantiate(src);
        g.name = "PULS nagłośnienie | " + opis + " (" + m + " x" + s.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ", głośnik właściciela)";
        var t = g.transform; t.SetParent(korzen, false); t.localScale = Vector3.one * s * K; t.rotation = q;
        t.position = gdzie * K - q * (kotwica * s * K);
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterials = r.sharedMaterials.Select(BraxRegion.CityMaterial).ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // his cones: their origin on the rim, Z out of the speaker - the hall's BraxChampionsMembrany pumps them with the bass
        foreach (var x in g.GetComponentsInChildren<Transform>(true))
            if (x.name.StartsWith("MEMBRANE", StringComparison.OrdinalIgnoreCase))
            {
                GameObjectUtility.SetStaticEditorFlags(x.gameObject, (StaticEditorFlags)0);   // it moves: never batched
                membrany.Add(x); skoki.Add(1f); pasma.Add(0); Membran++;
            }
        var l1 = BraxMiastoAssety.Model(PaczkaGlosnikow, m + "_lod1");
        if (l1)
        {
            var d = UnityEngine.Object.Instantiate(l1, t, false); d.name = m + " LOD1";
            foreach (var r in d.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = r.sharedMaterials.Select(BraxRegion.CityMaterial).ToArray();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var lod0 = g.GetComponentsInChildren<Renderer>(true).Where(r => !r.transform.IsChildOf(d.transform)).ToArray();
            var grupa = g.AddComponent<LODGroup>();
            grupa.SetLODs(new[] { new LOD(.18f, lod0), new LOD(.008f, d.GetComponentsInChildren<Renderer>(true)) }); grupa.RecalculateBounds();
        }
        if (kolizja)
            W.Kolizja(t.TransformPoint(new Vector3(0f, p.wysokosc * .5f, (p.min[2] + p.max[2]) * .5f)), new Vector3(p.szerokosc, p.wysokosc, p.glebokosc) * s * K, q);
        zrodla.Add(t.TransformPoint(new Vector3(0f, p.wysokosc * .5f, p.przod)) / K);
        Kolumn++; Glosnikow++; GlosnikowWlasciciela++;
        return t;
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
    // ---- THE DJ'S SET (2.12 01:07), local frame: the origin on the desk's top under the unit's middle, +z to the DJ
    /// <summary>A CDJ-3000-class player, 329 x 453 x 118 mm: a black metal body with a matt top, a 9" screen tilted at its far
    /// end, the 206 mm jog wheel in a white light ring with its centre display, PLAY (green) and CUE (orange) by the DJ, the
    /// tempo fader on the right, eight hot cue pads in a row.</summary>
    static void OdtwarzaczDJ(BraxChampionsMeshBatch b, Vector3 o, Quaternion q)
    {
        const float W = .329f, H = .118f, D = .453f;
        Vector3 L(float x, float y, float z) => o + q * new Vector3(x, y, z);
        b.RoundedBox(kopulka, L(0f, H * .5f, 0f), new Vector3(W, H, D), .012f, q, 2);
        b.RoundedBox(obudowa, L(0f, H + .001f, 0f), new Vector3(W - .02f, .002f, D - .02f), .001f, q, 1);
        var qs = q * Quaternion.Euler(-12f, 0f, 0f);
        b.RoundedBox(czern, L(0f, H + .012f, -.14f), new Vector3(.225f, .018f, .15f), .004f, qs, 1);
        b.RoundedBox(ekranDj, L(0f, H + .022f, -.14f), new Vector3(.20f, .002f, .125f), .001f, qs, 1);
        var j = L(0f, H, .065f);
        b.Cylinder(ledBialy, j, .106f, .006f, 32, q, true);
        b.Cylinder(obudowa, j + q * Vector3.up * .006f, .100f, .014f, 32, q, true);
        b.Cylinder(kopulka, j + q * Vector3.up * .020f, .045f, .002f, 24, q, true);
        b.Cylinder(ekranDj, j + q * Vector3.up * .022f, .032f, .002f, 24, q, true);
        b.Cylinder(ledZielony, L(-.125f, H, .195f), .02f, .008f, 16, q, true);
        b.Cylinder(ledPomarancz, L(-.125f, H, .148f), .02f, .008f, 16, q, true);
        b.RoundedBox(czern, L(.138f, H + .001f, .07f), new Vector3(.012f, .004f, .16f), .001f, q, 1);
        b.RoundedBox(kopulka, L(.138f, H + .01f, .09f), new Vector3(.03f, .014f, .02f), .003f, q, 1);
        var pady = new[] { ledMagenta, ledFiolet, ledBialy, ledZielony, ledPomarancz, ledMagenta, ledFiolet, ledBialy };
        for (int i = 0; i < 8; i++) b.RoundedBox(pady[i], L(-.119f + i * .034f, H + .003f, -.045f), new Vector3(.026f, .005f, .02f), .002f, q, 1);
    }
    /// <summary>A DJM-A9-class four-channel mixer, 396 x 463 x 108 mm: four strips of five knobs, a level meter of ten lights
    /// beside each, the channel faders, the crossfader by the DJ, its small screen at the far end.</summary>
    static void MikserDJ(BraxChampionsMeshBatch b, Vector3 o, Quaternion q)
    {
        const float W = .396f, H = .108f, D = .463f;
        Vector3 L(float x, float y, float z) => o + q * new Vector3(x, y, z);
        b.RoundedBox(kopulka, L(0f, H * .5f, 0f), new Vector3(W, H, D), .012f, q, 2);
        b.RoundedBox(obudowa, L(0f, H + .001f, 0f), new Vector3(W - .02f, .002f, D - .02f), .001f, q, 1);
        b.RoundedBox(ekranDj, L(0f, H + .003f, -.19f), new Vector3(.08f, .002f, .045f), .001f, q, 1);
        foreach (float x in new[] { -.135f, -.045f, .045f, .135f })
        {
            for (int k = 0; k < 5; k++) { b.Cylinder(czern, L(x, H, -.15f + k * .045f), .012f, .018f, 12, q, true); b.Cylinder(ledBialy, L(x, H + .018f, -.15f + k * .045f), .003f, .002f, 6, q, true); }
            b.RoundedBox(czern, L(x, H + .001f, .14f), new Vector3(.008f, .003f, .09f), .001f, q, 1);
            b.RoundedBox(kopulka, L(x, H + .011f, .15f), new Vector3(.022f, .016f, .014f), .003f, q, 1);
            for (int k = 0; k < 10; k++) b.RoundedBox(k < 7 ? ledZielony : k < 9 ? ledPomarancz : ledMagenta, L(x + .026f, H + .002f, .17f - k * .012f), new Vector3(.007f, .003f, .008f), .001f, q, 1);
        }
        b.RoundedBox(czern, L(0f, H + .001f, .205f), new Vector3(.10f, .003f, .008f), .001f, q, 1);
        b.RoundedBox(kopulka, L(.02f, H + .011f, .205f), new Vector3(.016f, .016f, .024f), .003f, q, 1);
    }
    /// <summary>A laptop on a stand: a black post and tilted plate, the laptop 32 x 22 cm, its lit screen leaning back to the DJ.</summary>
    static void LaptopDJ(BraxChampionsMeshBatch b, Vector3 o, Quaternion q)
    {
        Vector3 L(float x, float y, float z) => o + q * new Vector3(x, y, z);
        b.RoundedBox(kopulka, L(0f, .004f, 0f), new Vector3(.16f, .008f, .14f), .003f, q, 1);
        b.RoundedBox(kopulka, L(0f, .085f, -.02f), new Vector3(.025f, .16f, .025f), .004f, q, 1);
        var qp = q * Quaternion.Euler(12f, 0f, 0f);
        b.RoundedBox(kopulka, L(0f, .17f, 0f), new Vector3(.26f, .008f, .2f), .003f, qp, 1);
        b.RoundedBox(czern, L(0f, .185f, 0f), new Vector3(.32f, .015f, .22f), .005f, qp, 1);
        var zawias = L(0f, .185f, 0f) + qp * new Vector3(0f, .007f, -.11f);
        var qe = q * Quaternion.Euler(-15f, 0f, 0f);
        var sc = zawias + qe * new Vector3(0f, .105f, 0f);
        b.RoundedBox(czern, sc, new Vector3(.32f, .21f, .008f), .004f, qe, 1);
        b.RoundedBox(ekranDj, sc + qe * new Vector3(0f, 0f, .0045f), new Vector3(.30f, .19f, .001f), .001f, qe, 1);
    }

    // ================================================================ THE STAFF'S ROOMS (2.12 02:05, owner: "zrób to, co masz zrobić")
    // they were empty boxes behind their doors. Finished as a club's are, with the club's own pieces, made from code:
    //  - OCHRONA (X 27..32.8, Z 0.4..7; doors to the cash desk, to S2): the walls in the corridor's black stone panels, a CCTV
    //    desk 5.4 m along the front wall with eight wall screens over it and two monitors on it, two office chairs, six black
    //    lockers with gold pulls along the back wall;
    //  - (2.12 02:24 owner: "zamykaj te zaplecze i magazyn, wyjebać go") the STORE (X 0.4..11.8, Z 25.2..31.6) and the BAR'S
    //    BACK ROOM (X 28.2..39.6) are shut: their doors don't open and nothing is built behind them.
    static void PokojeObslugi(BraxChampionsMeshBatch b)
    {
        float h = H1 - Slab;
        var ctx = new BraxKatalog.Ctx { m = b, root = korzen, cols = korzen, unit = K, water = null, inst = korzen, seat = (pp, f, l) => { } };
        // ---- OCHRONA
        {
            const float x0 = 27f, x1 = 32.8f, z0 = Wall, z1 = 7f;
            Okladzina(b, false, x0, 1f, z0, z1, h, (.52f, 1.14f, 2.15f), (3f, 4.2f, 2.3f));
            Okladzina(b, false, x1, -1f, z0, z1, h, (3f, 4.6f, 2.3f));
            Okladzina(b, true, z0, 1f, x0, x1, h); Okladzina(b, true, z1, -1f, x0, x1, h);
            LiniaSufitu(b, x0, x1, z0, z1, h);
            // the CCTV desk along the front wall, the screens on the wall over it
            const float da = 28.1f, db = 31.9f, dz = z0 + .06f + .8f / Skala;
            KB(b, czern, da, db, 0f, .72f, z0 + .06f, dz); B(b, blatStol, da - .02f, db + .02f, .72f, .76f, z0 + .06f, dz + .03f);
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < 4; i++)
                {
                    var sc = P(da + .35f + i * (db - da - .7f) / 3f, 1.45f + r * .58f, z0 + .1f);
                    b.RoundedBox(kopulka, sc, new Vector3(.74f, .45f, .05f), .01f, Quaternion.identity, 1);
                    b.RoundedBox(ekranDj, sc + Vector3.forward * .027f, new Vector3(.70f, .40f, .004f), .002f, Quaternion.identity, 1);
                    b.Box(kopulka, sc + Vector3.forward * .03f, new Vector3(.70f, .008f, .003f), Quaternion.identity); b.Box(kopulka, sc + Vector3.forward * .03f, new Vector3(.008f, .40f, .003f), Quaternion.identity);   // four cameras a screen
                }
            foreach (float mx in new[] { 29.1f, 30.9f })
            {
                BraxKatalog.Monitor(ctx, P(mx, .76f, z0 + .06f + .35f / Skala), Vector3.forward, (int)(mx * 3f) % 4, 27f);
                BraxKatalog.KeyboardMouse(ctx, P(mx, .76f, dz - .18f / Skala), Vector3.forward);
                FotelBiurowy(b, P(mx, 0f, dz + .55f / Skala), 180f);
            }
            // six lockers along the back wall
            for (int i = 0; i < 6; i++)
            {
                float la = 28.2f + i * .5f / Skala, lb = la + .5f / Skala - .006f;
                KB(b, kopulka, la, lb, 0f, 1.9f, z1 - .5f / Skala, z1 - .01f);
                B(b, czern, la + .02f, lb - .02f, 1.6f, 1.62f, z1 - .5f / Skala - .004f, z1 - .5f / Skala);        // the vent slot
                b.Tube(zloto, P(lb - .05f, .95f, z1 - .5f / Skala - .02f), P(lb - .05f, 1.15f, z1 - .5f / Skala - .02f), .008f, 6);
            }
            Oczka(b, x0, x1, z0, z1, h, 2f, 2f); W.Lampa("PULS | ochrona", P(30f, h - .6f, 3.7f) * K, 1.0f, 8f * K, new Color(1f, .9f, .78f)); Lampy++;
        }
        // ---- the STORE and the BAR'S BACK ROOM: (2.12 02:24 owner "zamykaj te zaplecze i magazyn, wyjebać go") not built -
        // their PERSONEL doors and the store's deliveries' door are shut for good, nothing behind them (about 150k triangles
        // and two lights saved)
    }
    static void LiniaSufitu(BraxChampionsMeshBatch b, float x0, float x1, float z0, float z1, float h)
    {
        foreach (var (xa, xb2, za, zb) in new[] { (x0, x1, z1 - .03f, z1 - .02f), (x0, x1, z0 + .02f, z0 + .03f), (x0 + .02f, x0 + .03f, z0, z1), (x1 - .03f, x1 - .02f, z0, z1) })
            B(b, ledFiolet, xa, xb2, h - .07f, h - .05f, za, zb);
    }
    static void Oczka(BraxChampionsMeshBatch b, float x0, float x1, float z0, float z1, float h, float dx, float dz)
    {
        for (float x = x0 + dx * .5f; x < x1; x += dx)
            for (float z = z0 + dz * .5f; z < z1; z += dz)
            {
                var dp = P(x, h - .012f, z);
                b.Cylinder(kopulka, dp, .075f, .012f, 20, Quaternion.identity, false, true);
                b.Cylinder(ledCieply, dp + Vector3.down * .002f, .055f, .004f, 20, Quaternion.identity, false, true);
            }
    }
    /// <summary>An office chair: a five-star base on castors, a gas column, a leather seat and back (the club's leather),
    /// black arms. p on the floor, yaw the way it faces.</summary>
    static void FotelBiurowy(BraxChampionsMeshBatch b, Vector3 p, float yaw)
    {
        var q = Quaternion.Euler(0f, yaw, 0f); Vector3 L(float x, float y, float z) => p + q * new Vector3(x, y, z);
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.PI * .4f; var e = L(Mathf.Cos(a) * .32f, .07f, Mathf.Sin(a) * .32f);
            b.Tube(kopulka, L(0f, .09f, 0f), e, .018f, 6); b.Cylinder(obudowa, e + Vector3.down * .07f, .03f, .05f, 10);
        }
        b.Cylinder(kopulka, L(0f, .09f, 0f), .028f, .36f, 12);
        b.Cushion(skora, L(0f, .48f, 0f), new Vector3(.5f, .09f, .48f), .03f, .02f, q, 3, 2, false, true);
        b.Cushion(skora, L(0f, .82f, -.25f), new Vector3(.48f, .58f, .08f), .03f, .02f, q * Quaternion.Euler(-8f, 0f, 0f), 3, 2, false, true);
        b.Tube(kopulka, L(0f, .5f, -.2f), L(0f, .6f, -.26f), .02f, 6);
        foreach (float sx in new[] { -1f, 1f }) { b.Tube(kopulka, L(sx * .27f, .5f, -.1f), L(sx * .27f, .68f, .02f), .015f, 6); b.RoundedBox(obudowa, L(sx * .27f, .69f, .02f), new Vector3(.06f, .03f, .24f), .012f, q, 1); }
        W.Kolizja(L(0f, .5f, 0f) * K, new Vector3(.6f, 1f, .6f) * K, q);
    }

    /// <summary>THE BACKSTAGE (2.12 01:53, the owner: "zrób to, co masz zrobić" - it was an empty slot 24 x 3.6 m behind the stage's
    /// wall, its floor at the hall's level 1.2 m under its door, open to the roof). Now the DJs' and dancers' green room at the
    /// stage's level: a floor of black rubber on the stage's body, which runs on under it at 1.2 m (the door opens onto it), a ceiling at 3.0 m, its walls in
    /// the corridor's black stone panels with a violet line under the ceiling; a lounge of two of the balconies' leather
    /// club armchairs at one of the club's tables; a make-up counter 4.2 m with the bar's marble top, a mirror 2.6 x 1.0 m
    /// framed by 18 warm bulbs, two of the region's leather stools; a drinks fridge with a lit glass door; three black road
    /// cases with gold corners by the door; warm downlights. X 12..28 (the stage's walls), Z 29.2..31.6.</summary>
    static void Zaplecze(BraxChampionsMeshBatch b)
    {
        const float x0 = 12f, x1 = 28f, z0 = 29.2f, z1 = 31.6f, hs = 3.0f; float y = StageH, ys = StageH + hs;
        B(b, obudowa, x0, x1, y, y + .006f, z0, z1);                                                 // the floor: black rubber over the stage's body, which runs on under it
        B(b, sufit, x0, x1, ys, ys + .08f, z0, z1);
        Okladzina(b, true, z1, -1f, x0, x1, ys);
        Okladzina(b, true, z0, 1f, x0, x1, ys, (StageX1 - 1.6f, StageX1 - .4f, StageH + 2.2f));
        Okladzina(b, false, x0, 1f, z0, z1, ys); Okladzina(b, false, x1, -1f, z0, z1, ys);
        foreach (var (xa, xb2, za, zb) in new[] { (x0, x1, z1 - .03f, z1 - .02f), (x0, x1, z0 + .02f, z0 + .03f), (x0 + .02f, x0 + .03f, z0, z1), (x1 - .03f, x1 - .02f, z0, z1) })
            B(b, ledFiolet, xa, xb2, ys - .07f, ys - .05f, za, zb);
        // the lounge: a table, an armchair either side
        float od = (StolA * .5f + .35f + .45f) / Skala;
        Stolik(b, P(14.9f, y, 30.35f), Quaternion.identity, StolA, StolA, false, 2);
        FotelKlubowy(b, P(14.9f - od, y, 30.35f), Quaternion.Euler(0f, 90f, 0f));
        FotelKlubowy(b, P(14.9f + od, y, 30.35f), Quaternion.Euler(0f, -90f, 0f));
        // the make-up counter along the back wall, its mirror in a frame of bulbs, two stools
        {
            const float ka = 18.2f, kb = 22.4f, kz = z1 - .34f, kh = .78f;
            KB(b, czern, ka, kb, y, y + kh, kz, z1 - .02f);
            B(b, blatStol, ka - .02f, kb + .02f, y + kh, y + kh + .04f, kz - .03f, z1 - .02f);
            B(b, ledCieply, ka, kb, y + kh - .03f, y + kh - .01f, kz - .032f, kz - .028f);
            float mx = (ka + kb) * .5f, mw = 2.6f, mh = 1.0f, my = y + kh + .25f + mh * .5f;
            if (W.Grupa) BraxChampionsMirror.Wall("PULS | zaplecze: lustro z żarówkami", P(mx, my, z1 - .03f) * K, Vector3.back, mw * K, mh * K, czern);
            B(b, czern, mx - (mw * .5f + .12f) / Skala, mx + (mw * .5f + .12f) / Skala, my - mh * .5f - .12f, my + mh * .5f + .12f, z1 - .025f, z1 - .015f);   // the frame board
            for (int i = 0; i < 8; i++)                                                                   // the bulbs: 8 along the top, 5 a side
                b.RoundedBox(ledCieply, P(mx + (-mw * .5f + .15f + i * (mw - .3f) / 7f) / Skala, my + mh * .5f + .06f, z1 - .06f), Vector3.one * .07f, .035f, Quaternion.identity, 2);
            foreach (float sg in new[] { -1f, 1f })
                for (int i = 0; i < 5; i++) b.RoundedBox(ledCieply, P(mx + sg * (mw * .5f + .06f) / Skala, my - mh * .5f + .1f + i * (mh - .2f) / 4f, z1 - .06f), Vector3.one * .07f, .035f, Quaternion.identity, 2);
            foreach (float hx in new[] { 19.4f, 21.2f }) Hoker(b, P(hx, y, 30.7f), Vector3.forward);
        }
        // the drinks fridge: a black body, a lit glass door, three shelves of bottles
        {
            const float fa = 22.9f, fb = 23.5f, fz0 = z1 - .45f, fh = 1.85f;
            KB(b, czern, fa, fb, y, y + fh, fz0, z1 - .02f);
            B(b, ledCieply, fa + .02f, fb - .02f, y + .1f, y + fh - .1f, fz0 - .004f, fz0 - .002f);
            B(b, szkloDrzwi, fa + .01f, fb - .01f, y + .06f, y + fh - .06f, fz0 - .02f, fz0 - .01f);
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 6; i++)
                {
                    var bp = P(fa + .05f + i * .085f, y + .35f + r * .45f, fz0 + .08f);
                    b.Cylinder(szklo[(i + r) % szklo.Length], bp, .035f, .22f, 10); b.Cylinder(szklo[(i + r) % szklo.Length], bp + Vector3.up * .22f, .013f, .08f, 8);
                }
        }
        // three road cases by the door: black, black metal edges, gold corners
        foreach (var (cx, cy, cw, ch, cd) in new[] { (24.4f, 0f, 1.2f, .7f, .6f), (24.4f, .7f, 1.0f, .55f, .55f), (25.4f, 0f, .8f, .9f, .6f) })
        {
            var c = P(cx, y + cy + ch * .5f, z1 - .03f - cd * .5f / Skala);
            b.RoundedBox(obudowa, c, new Vector3(cw, ch, cd), .02f, Quaternion.identity, 1);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f }) b.RoundedBox(zloto, c + new Vector3(sx * (cw * .5f - .03f), sy * (ch * .5f - .03f), sz * (cd * .5f - .03f)), Vector3.one * .07f, .015f, Quaternion.identity, 1);
            b.Box(kopulka, c + Vector3.up * (ch * .5f - .06f) + Vector3.back * (cd * .5f + .002f), new Vector3(cw - .1f, .02f, .004f), Quaternion.identity);
            W.Kolizja(c * K, new Vector3(cw, ch, cd) * K, Quaternion.identity);
        }
        // warm downlights and two lamps
        for (float xl = 13f; xl < 27.5f; xl += 2f) { var dp = P(xl, ys - .012f, 30.4f); b.Cylinder(kopulka, dp, .075f, .012f, 20, Quaternion.identity, false, true); b.Cylinder(ledCieply, dp + Vector3.down * .002f, .055f, .004f, 20, Quaternion.identity, false, true); }
        foreach (float xl in new[] { 15f, 21f, 26f }) { W.Lampa("PULS | zaplecze", P(xl, ys - .5f, 30.4f) * K, .9f, 6f * K, new Color(1f, .86f, .68f)); Lampy++; }
    }

    /// <summary>A flown speaker held rigid (2.12 01:27, owner: no cables, no chains - "by latały"): the stage truss's chord at
    /// height `sufit` over the stage's front (Z = StageZ0 + 0.3), a clamp beam 100 x 100 mm from it to each pick, a drop tube
    /// 100 x 100 mm down to the pick with plates top and bottom, an X of steel flats 60 x 10 mm between the two drops, and a
    /// raking strut 80 x 80 mm from the cabinet's top front edge (`przod`) back up to the chord. All black (no grey).</summary>
    static void ZawieszenieSztywne(BraxChampionsMeshBatch b, Vector3 pickL, Vector3 pickP, Vector3 przod, float sufit)
    {
        float zK = P(0f, 0f, StageZ0 + .3f).z, yB = sufit - .05f;                       // the truss's middle line, the clamp beams' axis
        void Belka(Vector3 a, Vector3 e, float bok)                                      // a square steel member from a to e
        {
            var d = e - a; float l = d.magnitude; if (l < 1e-3f) return;
            b.Box(stal, (a + e) * .5f, new Vector3(bok, bok, l), Quaternion.LookRotation(d / l, Mathf.Abs(d.y / l) > .95f ? Vector3.forward : Vector3.up));
        }
        Vector3 Gora(Vector3 pk) => new Vector3(pk.x, yB, pk.z);
        foreach (var pk in new[] { pickL, pickP })
        {
            Belka(new Vector3(pk.x, yB, zK - .2f), new Vector3(pk.x, yB, pk.z + (pk.z > zK ? .08f : -.08f)), .1f);   // the clamp beam
            b.Box(kopulka, new Vector3(pk.x, sufit + .01f, zK), new Vector3(.18f, .02f, .36f), Quaternion.identity);   // its clamp on the chord
            Belka(Gora(pk) + Vector3.down * .05f, pk + Vector3.up * .02f, .1f);                                   // the drop
            b.Box(kopulka, pk + Vector3.up * .01f, new Vector3(.2f, .02f, .2f), Quaternion.identity);               // its foot plate on the frame
        }
        float yA = yB - .15f, yE = Mathf.Max(pickL.y, pickP.y) + .2f;                    // the X between the drops
        if (yA - yE > .3f)
        {
            Belka(new Vector3(pickL.x, yA, pickL.z), new Vector3(pickP.x, yE, pickP.z), .03f);
            Belka(new Vector3(pickP.x, yA, pickP.z), new Vector3(pickL.x, yE, pickL.z), .03f);
        }
        var szczyt = new Vector3(przod.x, yB, zK + (przod.z > zK ? .15f : -.15f));
        Belka(przod + Vector3.up * .02f, szczyt, .08f);                                  // the raking strut
        b.Box(kopulka, przod + Vector3.up * .01f, new Vector3(.18f, .02f, .18f), Quaternion.identity);
    }

    static void Kolumna(BraxChampionsMeshBatch b, int typ, Vector3 o, float yaw, float pochyl, float s, float sufit = float.NaN)
    {
        float W = typ == Glowna ? 1.2f : typ == Sub ? 1.3f : typ == SubPion ? .74f : .72f, H = typ == Glowna ? 2f : typ == Sub ? .74f : typ == SubPion ? 1.3f : 1.22f,
              D = typ == Glowna ? .9f : typ == Sub || typ == SubPion ? 1f : .62f;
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
                b.Cylinder(stal, c + (ux * Mathf.Cos(a) + vy * Mathf.Sin(a)) * rb + n * f, .0075f * s, .005f * s, 4, rN, true);   // (2.12 the budget: 4 sides, 15 mm bolts)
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
        // the shell: top, bottom and sides with softened edges, the back - (owner 1.12 23:07, his pictures of club PA: DAP
        // Audio, Vonyx - not the walnut and brass of 22:47, "nie nadają się kompletnie") a PA cabinet's black textured coating,
        // steel corner protectors on all eight corners, a recessed handle in each side; the drivers in the open, their cones
        // a colour of their own against the black ("te okrągłe widać, te bębny w innym kolorze") and pumping with the bass
        b.RoundedBox(obudowa, L(0f, H * .5f - t * .5f, -D * .5f), Rm(W, t, D), .012f * s, q, 2);
        b.RoundedBox(obudowa, L(0f, -H * .5f + t * .5f, -D * .5f), Rm(W, t, D), .012f * s, q, 2);
        b.RoundedBox(obudowa, L(-W * .5f + t * .5f, 0f, -D * .5f), Rm(t, H - 2f * t, D), .012f * s, q, 2);
        b.RoundedBox(obudowa, L(W * .5f - t * .5f, 0f, -D * .5f), Rm(t, H - 2f * t, D), .012f * s, q, 2);
        b.Box(obudowa, L(0f, 0f, -D + t * .5f), Rm(W - 2f * t, H - 2f * t, t), q);
        foreach (float su in new[] { -1f, 1f })
            foreach (float sv in new[] { -1f, 1f })
                foreach (float zc in new[] { -.03f, -D + .03f })
                    b.RoundedBox(kopulka, L(su * (W * .5f - .025f), sv * (H * .5f - .025f), zc), Rm(.07f, .07f, .07f), .018f * s, q, 1);   // the corner protectors
        if (typ != Glowna)
            foreach (float su in new[] { -1f, 1f })
            {
                b.Box(czern, L(su * (W * .5f + .001f), H * .12f, -D * .5f), Rm(.004f, .10f, .22f), q);                          // the handle's dish
                b.Tube(kopulka, L(su * (W * .5f + .012f), H * .12f, -D * .5f - .08f), L(su * (W * .5f + .012f), H * .12f, -D * .5f + .08f), .011f * s, 8);
            }
        float iu = W * .5f - t, iv = H * .5f - t;                                      // the baffle's half size
        if (typ == Glowna)
        {
            // two rows of two 18" drivers, the horn over them, a steel plate at the top
            foreach (float cv in new[] { -.705f, -.165f })
            {
                foreach (float cu in new[] { -.27f, .27f }) Otwor(G18, cu, cv, .26f, .6f, 0);
                Prost(-iu, -.53f, cv - .26f, cv + .26f); Prost(-.01f, .01f, cv - .26f, cv + .26f); Prost(.53f, iu, cv - .26f, cv + .26f);
            }
            Prost(-iu, iu, -.445f, -.425f); Prost(-iu, iu, .095f, .215f); Prost(-iu, -.5f, .215f, .715f); Prost(.5f, iu, .215f, .715f); Prost(-iu, iu, .715f, iv);
            Tuba(.465f, 1f, .5f, .12f, .06f, .34f);
            b.Box(stal, L(0f, .84f, -zb + .004f), Rm(.42f, .07f, .008f), q);
            // (the board's flown speakers glow violet along their edges)
            b.Box(ledFiolet, L(0f, H * .5f + .004f, .004f), Rm(W + .01f, .016f, .016f), q); b.Box(ledFiolet, L(0f, -H * .5f - .004f, .004f), Rm(W + .01f, .016f, .016f), q);
            b.Box(ledFiolet, L(-W * .5f - .004f, 0f, .004f), Rm(.016f, H, .016f), q); b.Box(ledFiolet, L(W * .5f + .004f, 0f, .004f), Rm(.016f, H, .016f), q);
            // the fly frame on top, the side rigging plates
            b.Box(czern, L(0f, H * .5f + .025f, -D * .5f), Rm(W + .06f, .05f, .1f), q);
            var picki = new List<Vector3>();
            foreach (float su in new[] { -1f, 1f })
            {
                foreach (float zr in new[] { -.2f, -.8f }) b.Box(stal, L(su * (W * .5f + .004f), H * .5f - .14f, D * zr), Rm(.008f, .2f, .1f), q);
                var pick = L(su * .42f, H * .5f + .07f, -D * .5f);
                b.Tube(stal, pick + Vector3.down * .04f * s, pick + Vector3.up * .04f * s, .012f * s, 6);
                picki.Add(pick + Vector3.up * .04f * s);
            }
            // (2.12 01:22-01:27 "na czym te głośniki wysokie wiszą? Chyba na lince ... duże głośniki na lince? Przecież by latały,
            // jakby muzyka leciała ... na sztywnym, przymocowane do sufitu") a 2 x 3.6 m cabinet on a cable or a chain swings with
            // its own bass. It is FIXED: from the truss's bottom chord (itself on rigid columns from the roof) a black square
            // steel tube 100 x 100 mm down to each pick on a clamp beam across the chord, the two tubes braced by an X of steel
            // flats, and a raking strut 80 x 80 mm from the cabinet's top front edge back up to the chord - it can neither swing
            // nor tip
            if (!float.IsNaN(sufit)) ZawieszenieSztywne(b, picki[0], picki[1], L(0f, H * .5f + .05f, D * .5f), sufit);
        }
        else if (typ == SubPion)
        {
            // (2.12 04:06 "te wielkie ... One nie powinny stać?") the sub standing: its two 21" drivers one over the other,
            // the steel corners, four rubber feet under its narrow bottom
            foreach (float cv in new[] { -.305f, .305f }) Otwor(G21, 0f, cv, .30f, .65f, 0);
            Prost(-iu, iu, -iv, -.605f); Prost(-iu, iu, -.005f, .005f); Prost(-iu, iu, .605f, iv); Prost(-iu, -.3f, -.605f, .605f); Prost(.3f, iu, -.605f, .605f);
            foreach (float su in new[] { -1f, 1f })
                foreach (float sv in new[] { -1f, 1f }) b.RoundedBox(stal, L(su * (W * .5f - .028f), sv * (H * .5f - .028f), -.028f), Vector3.one * .07f * s, .022f * s, q, 1);
            foreach (float su in new[] { -1f, 1f })
                foreach (float zf in new[] { -.14f, -D + .14f }) b.Cylinder(guma, L(su * (W * .5f - .12f), -H * .5f - .015f, zf), .035f * s, .015f * s, 10, q, true, true);
        }
        else if (typ == Sub)
        {
            foreach (float cu in new[] { -.305f, .305f }) Otwor(G21, cu, 0f, .30f, .65f, 0);
            Prost(-iu, -.605f, -.3f, .3f); Prost(-.005f, .005f, -.3f, .3f); Prost(.605f, iu, -.3f, .3f); Prost(-iu, iu, -iv, -.3f); Prost(-iu, iu, .3f, iv);
            foreach (float su in new[] { -1f, 1f })
                foreach (float sv in new[] { -1f, 1f }) b.RoundedBox(stal, L(su * (W * .5f - .028f), sv * (H * .5f - .028f), -.028f), Vector3.one * .07f * s, .022f * s, q, 1);
            foreach (float su in new[] { -1f, 1f })
                foreach (float zf in new[] { -.14f, -D + .14f }) b.Cylinder(guma, L(su * (W * .5f - .14f), -H * .5f - .015f, zf), .035f * s, .015f * s, 10, q, true, true);
        }
        else
        {
            foreach (float cv in new[] { -.375f, .045f })
            {
                Otwor(G12, 0f, cv, .2f, .5f, 1);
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
                float xh = su * (W * .5f + .032f), vh = typ == Sub ? .05f : typ == SubPion ? .36f : .25f;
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
            // (2.12 03:24 owner: "kompresja wszystkiego") his pictures compressed on the phone as the region's other murals
            // (BraxChampionsArenaMuralTextureImport): ASTC 4x4 at 2048 at most, no CPU copy
            if (ti.isReadable) { ti.isReadable = false; dirty = true; }
            var android = ti.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.format != TextureImporterFormat.ASTC_4x4 || android.maxTextureSize != 2048)
            { android.overridden = true; android.maxTextureSize = 2048; android.format = TextureImporterFormat.ASTC_4x4; android.compressionQuality = 100; ti.SetPlatformTextureSettings(android); dirty = true; }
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
                float xc0 = prawa ? VoidX1 - .1f : VoidX0, xc1 = prawa ? VoidX1 : VoidX0 + .1f, xk = prawa ? VoidX1 - .115f : VoidX0 + .1f;
                B(b, czoloK, xc0, xc1, y - 1.3f, y - .02f, VoidZ0, ze);
                B(b, ledCieply, xk, xk + .015f, y - 1.28f, y - 1.24f, VoidZ0, ze); B(b, ledFiolet, xk, xk + .015f, y - .08f, y - .04f, VoidZ0, ze);
            }
            B(b, czoloK, VoidX0 + .1f, VoidX1 - .1f, y - 1.3f, y - .02f, VoidZ0, VoidZ0 + .1f);
            B(b, ledCieply, VoidX0 + .115f, VoidX1 - .115f, y - 1.28f, y - 1.24f, VoidZ0 + .1f, VoidZ0 + .115f); B(b, ledFiolet, VoidX0 + .115f, VoidX1 - .115f, y - .08f, y - .04f, VoidZ0 + .1f, VoidZ0 + .115f);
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
                foreach (float s in new[] { -1f, 1f }) B(b, ledFiolet, xe, xe + .04f, .1f, H - .1f, z + s * .5f + (s < 0f ? -.012f : 0f), z + s * .5f + (s < 0f ? 0f : .012f));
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
            foreach (float z in new[] { 12f, 16f, 20f }) Doniczka(b, P(prawa ? PW - 7.15f : 7.15f, 0f, z), 1.8f);   // (20:05: between the booths, by the piers; none before the toilets' door)
    }

    // a box truss 0.3 m (four chords, verticals and diagonals each panel) along the points pt(0..n)
    static void Krata(BraxChampionsMeshBatch b, int n, Func<int, Vector3> pt, bool zamknieta)
    {
        const float s = .15f;
        for (int i = 0; i < n; i++)
        {
            Vector3 a = pt(i), e = pt(i + 1);
            var dir = (e - a).normalized; var bok = Vector3.Cross(Vector3.up, dir).normalized * s; var up = Vector3.up * s;
            foreach (var o in new[] { bok + up, bok - up, -bok + up, -bok - up }) b.Tube(stal, a + o, e + o, .022f, 4);
            b.Tube(stal, a + bok + up, e + bok - up, .012f, 3); b.Tube(stal, a - bok + up, e - bok - up, .012f, 3);
            b.Tube(stal, a + bok + up, e - bok + up, .012f, 3); b.Tube(stal, a + bok - up, a - bok - up, .012f, 3);
            b.Tube(stal, a + bok + up, a + bok - up, .012f, 3); b.Tube(stal, a - bok + up, a - bok - up, .012f, 3); b.Tube(stal, a + bok + up, a - bok + up, .012f, 3);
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
        // (2.12 04:04 "Dokładnie to samo 1:1 z miasta R1") R1's blinkers: sixteen PAR LED cans hung under the ring between the
        // lasers and the heads (R1's truss carries 14 on a smaller ring), and two white strobes on the stage's truss over the DJ
        var pary = new[] { 15f, 30f, 57.5f, 82f, 98f, 122.5f, 150f, 165f, 195f, 210f, 237.5f, 262f, 278f, 302.5f, 330f, 345f }.Select(a => NaPierscieniu(a, -.47f)).ToArray();
        var stroby = new[] { P(17.5f, yr - .47f, StageZ0 + .3f), P(22.5f, yr - .47f, StageZ0 + .3f) };
        Vector3 smin = new Vector3(PX(Wall), FFL0, PZ(Wall)) * K, smax = new Vector3(PX(PW - Wall), RoofB, PZ(StageZ1)) * K; var sala = new Bounds((smin + smax) * .5f, smax - smin);
        BraxChampionsPulsEfekty.Zbuduj(korzen, (srodek + Vector3.down * 1.5f) * K, 1.7f * K, sala, lasery.Select(v => v * K).ToArray(), glowice.Select(v => v * K).ToArray(),
                                       pary.Select(v => v * K).ToArray(), stroby.Select(v => v * K).ToArray(), P(20f, .8f, 16.5f) * K, czern, parkietu.ToArray(), muzykaSali, mapaSetu, K);
    }
}
