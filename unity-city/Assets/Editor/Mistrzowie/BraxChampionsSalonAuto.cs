using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using R = BraxChampionsRekwizyt;
using W = BraxWnetrzaKit;

/// <summary>
/// BRAXHORN AUTO PREMIUM - the city's two-storey car showroom (owner 30.11.2026 01:35: "salon samochodowy Braxhorn Auto Premium
/// piętrowy"; 02:28 "powoli, dokładnie"; 02:31 "popatrz sobie na internecie"). The models: the brand flagships - Lamborghini
/// Centro Milano (a double-height glass hall, the cars the subject), BMW of Manhattan (a two-storey glass atrium seen from the
/// street, polished floors, metal stairs to the gallery, a handover area), the Porsche Centres (a glass box under a deep black
/// fascia, a pylon at the corner, a customer car park and a separate delivery bay).
///
/// The site: the corner of roads X1130 and Z330, east of the gallery's square (the tower plot T14 and the lawn to the two
/// sidewalks): x 1015..1113, z 255..313 (layout.SALON_SITE - the foundation lays nothing there, this lays all its ground).
///   - THE CUSTOMERS' CAR PARK (west): asphalt, entered straight from road Z330 by a street mouth (R 3 m kerbs,
///     BraxChampionsDriveMouth, layout.SALON_DRIVE_MOUTHS) into a 6 m two-way aisle, 2.5 x 5 m bays either side, two for the
///     disabled by the side entrance; a granite seat wall along the gallery's square; the handover bay's apron off the aisle.
///   - THE FORECOURT (north and east, to the sidewalks): large granite slabs, four of the city's palms in granite planters, the
///     corner pylon BRAXHORN / AUTO PREMIUM, three flags.
///   - THE BUILDING (after the owner's board of 30.11 05:31 "BRAXHORN AUTO PREMIUM", black - grey - red; finished after his
///     word of 06:37-06:39: "Gdzie jest premium? Gdzie jest wszystko wykończone teksturą? Wszystko, każda jedna ściana ...
///     Zero sztucznych rzeczy"): 62 x 40 m, two storeys (the ground 5.4 m floor to floor, the gallery 4.6 m), one black
///     box: glass from the floor to 9.55 m in black mullions (2.48 / 2.5 m) on the street sides, over it a 3.85 m wall of
///     graphite facade panels 0.9 m out with BRAXHORN (white, 1.5 m) and AUTO PREMIUM between two red bars, a red line
///     under it all round; the back and the car park side clad in the same panels (Poly Haven Concrete Tile Facade). The
///     entrance a black portal (the canopy on two fins). The pylon at the car park's mouth lists the services (SALON AUT,
///     KOMIS, SKUP AUT, SERWIS, TUNING, DETAILING). Planters with ferns before the glass, bollard lamps on the forecourt.
///   - THE FINISH (the board's): a light grey polished tile floor (Grey Tiles), graphite panelled walls and square
///     columns, black trapezoidal steel ceilings (Corrugated Iron 02) with lines of lamps (linear fittings between the
///     columns' lines), red lacquer accents, graphite wool rugs. The furniture and the plants are real Poly Haven models
///     (BraxChampionsRekwizyt): leather sofas, armchairs and chairs, tables, stools, pendant lamps, cabinets, shelving,
///     tool chests; the screens and monitors the catalogue's working ones (BraxKatalog).
///   - INSIDE, ground (the board's plan): the entrance from the north straight into the double-height atrium - the
///     Lamborghini Revuelto turning on its black turntable before the door, the reception behind it before a black marble
///     brand wall; KOMIS / SKUP AUT: the three used cars in a row before its wall; the clients' café (a marble bar, low
///     tables) and the lounge by the side entrance; BIURA SPRZEDAŻY: two glass offices; the configurator's video wall, the
///     wheel wall and the red tool cabinets (STREFA TUNINGU); the car lift and the steel stairs (29 x 18 cm, 28 cm treads)
///     to the gallery; SERWIS / ODBIÓR AUTA behind glass (two two-post lifts, a workbench, shelving, its 6 m gate to the
///     car park).
///   - INSIDE, the gallery: the finance and leasing advisers' desks along the north glass, the lounge over the car park,
///     the atelier table, the management's glass office, SALON VIP (the bar, two lounges and a 98" screen over the atrium);
///     1.1 m glass balustrades round every void.
/// Six cars of the estate collection (public/assets/cars-src, unchanged GLBs, real length x K, as BraxChampionsKolekcjaAut):
/// on display - not driveable (the A1 car park has the driveable ones); AKCJA at each: its name and what it is.
/// Nothing glows (the owner's rule): the light is the sky through the glass and a few warm points; the lamps are fittings.
/// </summary>
public static class BraxChampionsSalonAuto
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/SalonAuto";
    public const string Nazwa = "BRAXHORN AUTO PREMIUM";

    // ---- the site (nominal metres, world), its ground at the city's sidewalk level
    public const float X0 = 1015f, X1 = 1113f, Z0 = 255f, Z1 = 313f, Y = .16f;
    public const float RoadZEdge = 320f;                                             // road Z330's south kerb (the sidewalk z 313..320)
    // the car park: seat wall, west bays, the aisle (the street mouth's width), east bays, the kerb strip, the walk to the building
    public const float HedgeX1 = 1016f, BayW = 2.5f, BayD = 5f, AisleX0 = 1021f, AisleX1 = 1027f, EastBaysX1 = 1032f, WalkX0 = 1033f;
    public const float EastBaysZ0 = 276f, ApronZ0 = 262f, ApronZ1 = 276f;           // the east row stops for the handover apron
    // ---- the building
    public const float BX0 = 1040f, BX1 = 1102f, BZ0 = 262f, BZ1 = 302f, Wall = .35f;
    // (owner's board 30.11 05:31 "BRAXHORN AUTO PREMIUM": one black box - glass below, a tall black upper wall with the name in
    // white and a red line under it; black, grey and red, no gold)
    public const float FFL0 = .18f, FFL1 = 5.4f, Roof = 10f, Slab1 = .4f, SlabR = .45f, FasciaTop = 13.4f, FasciaP = .9f;
    public const float RoofA = Roof;                                                 // the atrium under the main roof
    public const float ModN = 2.48f, ModE = 2.5f;                                    // the mullions: 25 bays north, 16 east
    public const float AX0 = BX0 + 14 * ModN, AZ0 = 282f;                           // the atrium: x AX0..BX1, z AZ0..BZ1 (double height)
    public const float DoorX0 = BX0 + 20 * ModN, DoorX1 = BX0 + 21 * ModN, DoorH = 3f;   // the main entrance (north): into the atrium, on the turntable's axis
    public const float WestGlassZ0 = 284.5f;                                         // the west side glazed from here to the north corner
    public const float GateZ0 = 266f, GateZ1 = 272f, GateH = 4.3f;                  // the handover room's gate (west)
    public const float SideZ0 = 287f, SideZ1 = 289.5f, SideH = 2.6f;               // the side entrance from the car park (west)
    public const float HandX1 = 1051.6f, HandZ1 = 281f;                            // the handover room: x BX0..HandX1, z BZ0..HandZ1
    public const float LiftX0 = 1053.5f, LiftX1 = 1057.5f, LiftZ0 = BZ0 + Wall, LiftZ1 = 269.4f;
    // the stairs: 29 risers of 18 cm from FFL0 to FFL1, 28 treads of 28 cm rising to +x, their top riser on the slab's edge at StairX1
    public const int Risers = 29;
    public const float Rise = (FFL1 - FFL0) / Risers, Tread = .28f, StairX1 = 1074f, StairX0 = StairX1 - (Risers - 1) * Tread;
    public const float StairZ0 = BZ0 + Wall + .25f, StairZ1 = StairZ0 + 1.6f, StairHoleX0 = 1067f, StairHoleZ1 = StairZ1 + .3f;
    public static readonly float[] ColX = { 1052.4f, 1064.8f, 1077.2f, 1089.6f }, ColZ = { 275.333f, 288.667f };
    public const float ColR = .3f;
    // the turntable in the atrium
    public const float TurnX = BX0 + 20.5f * ModN, TurnZ = 294f, TurnR = 3.3f, TurnH = .12f;   // before the entrance (the board's plan)

    /// <summary>The cars on display: the source GLB (the estate's), its name, real length; where it stands (the floor's
    /// point under its middle) and its yaw (0: the front to +z, the street).</summary>
    public struct Auto { public string plik, nazwa, opis; public float dlugosc, x, z, yaw; public bool pietro, obrotnica; }
    public static readonly Auto[] Auta =
    {
        new Auto { plik = "car_rev", nazwa = "LAMBORGHINI REVUELTO", dlugosc = 4.95f, x = TurnX, z = TurnZ, yaw = 0f, obrotnica = true,
                   opis = "V12 hybryda, 1015 KM, 350 km/h. Gwiazda salonu - na obrotnicy w atrium." },
        new Auto { plik = "car_r8", nazwa = "AUDI R8 5.2 FSI QUATTRO", dlugosc = 4.43f, x = 1070f, z = 294.5f, yaw = -30f,
                   opis = "V10 5.2, 525 KM, napęd quattro. Gotowe do jazdy próbnej." },
        new Auto { plik = "car_918", nazwa = "PORSCHE 918 SPYDER", dlugosc = 4.64f, x = 1088.5f, z = 268.5f, yaw = -20f,
                   opis = "Hybryda V8, 887 KM, 345 km/h. Egzemplarz kolekcjonerski." },
        // the used cars' row before the KOMIS wall (the board's "Komis / odkup aut": a row of cars along the wall)
        new Auto { plik = "car_mus", nazwa = "FORD MUSTANG GT ROUSH", dlugosc = 4.61f, x = 1054.5f, z = 280.4f, yaw = 22f,
                   opis = "Komis: 1996, edycja Jack Roush Stage 3. Sprawdzony, z gwarancją BRAXHORN." },
        new Auto { plik = "car_s4", nazwa = "AUDI S4", dlugosc = 4.72f, x = 1058.6f, z = 280.4f, yaw = 22f,
                   opis = "Komis: auto używane z gwarancją BRAXHORN." },
        new Auto { plik = "car_dc", nazwa = "DODGE CHALLENGER", dlugosc = 5.0f, x = 1062.7f, z = 280.4f, yaw = 22f,
                   opis = "Komis: V8 HEMI, klasyka muscle car. Skup i sprzedaż." },
    };
    public static readonly List<(string plik, Vector3 p, float yaw, float dlugosc)> Ekspozycja = new List<(string, Vector3, float, float)>();
    public static readonly List<Vector3> Palmy = new List<Vector3>();
    public static int Trojkaty, Kolizje, Samochody, Lampy;

    static Material posadzka, sufit, sciana, okladzina, fascia, czern, czerwien, podnosnikNiebieski, biel, stal, szklo, marmurCzarny, marmur, skora, drewno, asfalt, farba,
                    niebieski, granit, kraweznik, trawa, podnosnik, dach, flagaCzarna, flagaZlota, chodnik, posadzkaSerwis, dywan, guma, sciolka, zebra, zaluzja,
                    butelkaZielona, butelkaBursztyn, butelkaBiala;
    static Transform korzen;
    static BraxKatalog.Ctx kat;
    public static int Roslin;

    static void Materialy()
    {
        // (owner 30.11 06:37-06:39: "Gdzie jest premium? Gdzie jest wszystko wykończone teksturą? Wszystko, każda jedna ściana
        // ... Zero sztucznych rzeczy" - his board's finish: a light grey polished floor, black panelled walls, a black ceiling
        // with lines of lamps, red accents; every surface a photoscan, nothing a plain colour but the glass and the road paint)
        // the floor: large smooth grey tiles (Poly Haven Grey Tiles, 2.2 m - a warm scan brought to a cool light grey)
        posadzka = BraxChampionsFoundation.Fotoskan("salon_auto_posadzka", "grey_tiles", 2.2f, new Color(.69f, .70f, .715f), new Vector3(110, 96, 73));
        // the ceilings: a black trapezoidal steel deck (Corrugated Iron 02, painted graphite); the walls inside and the
        // cladding outside: graphite facade panels with their joints (Concrete Tile Facade); the tall upper wall darker
        sufit = BraxChampionsFoundation.SourceMaterial("salon_auto_sufit", "corrugated_iron_02", 2.7f, new Color(.5f, .505f, .545f));
        sciana = BraxChampionsFoundation.SourceMaterial("salon_auto_sciana", "concrete_tile_facade", 2.09f, new Color(1.4f, 1.4f, 1.4f));
        okladzina = BraxChampionsFoundation.SourceMaterial("salon_auto_okladzina", "concrete_tile_facade", 2.09f, new Color(1.45f, 1.45f, 1.45f));
        fascia = BraxChampionsFoundation.SourceMaterial("salon_auto_fascia", "concrete_tile_facade", 2.09f, new Color(1.1f, 1.1f, 1.1f));
        czern = BraxChampionsFoundation.LibraryMetal("salon_auto_czern", new Color(.11f, .11f, .12f));           // graphite powder-coated aluminium (frames; audit 30.11: at .05 a black void)
        czerwien = BraxChampionsFoundation.SourceMaterial("salon_auto_czerwien", "leather_white", .5f, new Color(.80f, .04f, .05f));   // the red accent: lacquer with a fine grain
        stal = BraxChampionsFoundation.LibraryMetal("salon_auto_stal", new Color(.72f, .74f, .76f));             // brushed steel
        biel = BraxChampionsFoundation.LibraryMetal("salon_auto_biel", new Color(.94f, .94f, .92f));              // white powder-coated aluminium (the letters, the lamps' lenses)
        szklo = BraxChampionsHarbour.Surface("salon_auto_szklo", new Color(.58f, .66f, .70f, .16f), .03f, .1f, null, true);   // clear low-iron glass
        marmurCzarny = BraxChampionsFoundation.LibraryMarble("salon_auto_marmur_czarny", Color.white, 1.2f);
        marmur = BraxChampionsFoundation.SourceMaterial("salon_auto_marmur", "marble_01", 1.5f, Color.white);
        skora = BraxChampionsFoundation.LibraryLeather("salon_auto_skora", Color.white);                          // black leather
        drewno = BraxChampionsFoundation.SourceMaterial("salon_auto_drewno", "teak_veneer", 1f, Color.white);
        asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("salon_auto_asfalt", "clean_asphalt", 3f, Color.white);
        chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("salon_auto_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        farba = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("salon_auto_farba", new Color(.95f, .95f, .93f), .6f, 0f));
        niebieski = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("salon_auto_niebieski", new Color(.05f, .28f, .66f), .6f, 0f));
        granit = BraxChampionsFoundation.Fotoskan("salon_auto_granit", "granite_tile_04", 2f, new Color(.47f, .47f, .48f), new Vector3(113, 101, 85));   // the forecourt: the beige scan brought to a cool grey (the board's)
        kraweznik = BraxChampionsFoundation.SourceMaterial("salon_auto_kraweznik", "granite_tile_03", 1f, Color.white);
        trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("salon_auto_trawa", "sparse_grass", 2f, Color.white);
        posadzkaSerwis = BraxChampionsFoundation.Fotoskan("salon_auto_posadzka_serwis", "garage_floor", 2f, new Color(.47f, .475f, .485f), new Vector3(124, 109, 87));   // the workshop's sealed concrete, grey
        dywan = BraxChampionsFoundation.SourceMaterial("salon_auto_dywan", "fabric_pattern_05", 1.1f, new Color(.55f, .55f, .57f));   // grey woven rugs (audit 30.11: the dark herringbone read as flat black rectangles)
        guma = BraxChampionsFoundation.SourceMaterial("salon_auto_guma", "rubber_tiles", .35f, new Color(1.05f, 1.05f, 1.06f));   // the tyres' rubber
        zebra = BraxChampionsFoundation.SourceMaterial("salon_auto_zebra", "corrugated_iron_02", 2.7f, new Color(.72f, .725f, .78f));   // the clad sides' upper storey: ribbed charcoal steel
        zaluzja = BraxChampionsFoundation.SourceMaterial("salon_auto_zaluzja", "painted_metal_shutter", 2f, new Color(.7f, .7f, .72f));   // the roof plant's louvres
        butelkaZielona = BraxChampionsHarbour.Surface("salon_auto_butelka_zielona", new Color(.10f, .28f, .12f, .78f), .05f, 0f, null, true);   // bottle glass
        butelkaBursztyn = BraxChampionsHarbour.Surface("salon_auto_butelka_bursztyn", new Color(.45f, .22f, .05f, .8f), .05f, 0f, null, true);
        butelkaBiala = BraxChampionsHarbour.Surface("salon_auto_butelka_biala", new Color(.82f, .88f, .9f, .45f), .04f, 0f, null, true);
        sciolka = BraxChampionsFoundation.SourceMaterial("salon_auto_sciolka", "forest_floor", 2.14f, new Color(.66f, .63f, .58f));   // the planters' bark mulch
        podnosnik = BraxChampionsFoundation.SourceMaterial("salon_auto_podnosnik", "blue_metal_plate", 1.5f, new Color(.55f, .57f, .60f));
        podnosnikNiebieski = BraxChampionsFoundation.SourceMaterial("salon_auto_podnosnik_niebieski", "blue_metal_plate", 1.5f, Color.white);   // the service lift (blue painted steel)
        dach = BraxChampionsFoundation.SourceMaterial("salon_auto_dach", "concrete_floor_02", 2f, new Color(.85f, .85f, .86f));
        flagaCzarna = BraxChampionsFoundation.SourceMaterial("salon_auto_flaga_czarna", "fabric_pattern_05", .55f, new Color(.12f, .12f, .13f));
        flagaZlota = BraxChampionsFoundation.SourceMaterial("salon_auto_flaga_czerwona", "fabric_pattern_05", .55f, new Color(1.5f, .12f, .12f));   // the red flag
    }

    // a box in nominal metres, its collider too
    static void KB(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, z0 * K, z1 * K);
    }

    /// <summary>The whole showroom with its site, under parent (or the scene's root).</summary>
    public static Transform Zbuduj(Transform parent)
    {
        Materialy();
        Directory.CreateDirectory(Folder);
        Ekspozycja.Clear(); Palmy.Clear(); Samochody = Lampy = 0;
        var g = new GameObject("MIASTO MISTRZÓW | SALON " + Nazwa + " | X1130 / Z330 (owner 30.11)").transform;
        g.SetParent(parent, false); g.position = Vector3.zero;
        int k0 = W.Kolizje; W.Start(g); W.Grupa = g; W.Wnetrze = false;
        var b = new BraxChampionsMeshBatch();
        korzen = g; Roslin = 0; R.Zeruj();
        kat = new BraxKatalog.Ctx { m = b, root = g, cols = g, unit = K, water = null, inst = g, seat = (pp, ff, ll) => { } };
        Teren(g, b);
        Bryla(b);
        Parter(b);
        Pietro(b);
        Szyldy(b);
        b.Build(g, "SALON AUTO | bryła i wnętrze", Folder, true, K);
        Trojkaty = b.Triangles;
        foreach (var a in Auta)
        {
            try { if (Postaw(g, a)) Samochody++; }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_AUTO " + a.nazwa + " (" + a.plik + ".glb): " + e.Message); }
        }
        int palm = PalmyNaPlacu(g);
        Swiatla();
        W.Zapisz("mistrzowie_salon_auto");
        Kolizje = W.Kolizje - k0;
        Debug.Log("MISTRZOWIE_SALON_AUTO " + Nazwa + " site=" + X0 + ".." + X1 + "x" + Z0 + ".." + Z1 + " building=" + (BX1 - BX0) + "x" + (BZ1 - BZ0) +
                  " floors=2 cars=" + Samochody + "/" + Auta.Length + " bays=" + Miejsc + " palms=" + palm + " lights=" + Lampy +
                  " triangles=" + Trojkaty + " colliders=" + Kolizje + " models=" + R.Postawione + " missing=" + R.Brak + " plants=" + Roslin + " (owner 30.11 01:35 \"salon ... piętrowy\")");
        if (Samochody < Auta.Length) BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_AUTA " + Samochody + "/" + Auta.Length + " cars on display");
        return g;
    }

    // ================================================================ the site: car park, forecourt, mouth
    public static int Miejsc;
    static void Teren(Transform g, BraxChampionsMeshBatch b)
    {
        // the asphalt: the car park from the seat wall to the kerb strip, the handover apron to the building (its gate)
        KB(b, asfalt, HedgeX1, EastBaysX1, Y - .3f, Y, Z0, Z1);
        KB(b, asfalt, EastBaysX1, BX0, Y - .3f, Y, ApronZ0, ApronZ1);
        // the granite: the walk along the car park (x WalkX0..BX0), the forecourt north and east, the service path south;
        // the kerb strip between the east bays and the walk: a granite kerb 13 cm with a lawn; the granite flush with the
        // showroom's floor (2 cm over the asphalt and the sidewalks: no step to the doors)
        float yg = FFL0;
        KB(b, granit, WalkX0, BX0, Y - .3f, yg, ApronZ1, Z1);
        KB(b, granit, WalkX0, BX0, Y - .3f, yg, Z0, ApronZ0);
        KB(b, granit, BX0, X1, Y - .3f, yg, BZ1, Z1);                                   // north forecourt
        KB(b, granit, BX1, X1, Y - .3f, yg, Z0, BZ1);                                   // east forecourt
        KB(b, granit, BX0, BX1, Y - .3f, yg, Z0, BZ0);                                  // the service path behind
        foreach (var (z0, z1) in new[] { (EastBaysZ0, Z1), (Z0, ApronZ0) })
        {
            KB(b, kraweznik, EastBaysX1, WalkX0, Y - .3f, Y + .15f, z0, z1);
            b.BoxMinMax(trawa, EastBaysX1 + .12f, WalkX0 - .12f, Y + .15f, Y + .16f, z0 + .12f, z1 - .12f);
        }
        // along the gallery's square (west edge): a granite seat wall 45 cm (as the square's own park edges), lawn on it
        KB(b, kraweznik, X0, HedgeX1, Y - .3f, Y + .45f, Z0, Z1);
        b.BoxMinMax(trawa, X0 + .1f, HedgeX1 - .1f, Y + .45f, Y + .46f, Z0 + .1f, Z1 - .1f);
        // the bays: west row the whole length (but the throat at the mouth), east row from the apron's end; white lines 12 cm
        const float linia = .12f; float yl = Y;
        Miejsc = 0;
        for (float z = Z0 + 1.5f; z + BayW <= Z1 - 6f + .01f; z += BayW)
        {
            b.BoxMinMax(farba, HedgeX1 + .3f, AisleX0, yl - .005f, yl + .005f, z - linia * .5f, z + linia * .5f);
            Miejsc++;
        }
        b.BoxMinMax(farba, HedgeX1 + .3f, AisleX0, yl - .005f, yl + .005f, Z0 + 1.5f + (Miejsc) * BayW - linia * .5f, Z0 + 1.5f + Miejsc * BayW + linia * .5f);
        int wschod = 0; float zBezStref = 0f;
        for (float z = EastBaysZ0 + .5f; z + BayW <= Z1 - 6f + .01f; z += BayW)
        {
            b.BoxMinMax(farba, AisleX1, EastBaysX1 - .1f, yl - .005f, yl + .005f, z - linia * .5f, z + linia * .5f);
            // the two disabled bays: by the side entrance's walk (blue, the white sign)
            if (z >= SideZ0 - 4f && z < SideZ0 - 4f + 2 * BayW - .01f)
            {
                b.BoxMinMax(niebieski, AisleX1 + .1f, EastBaysX1 - .2f, yl - .006f, yl + .002f, z + .1f, z + BayW - .1f);
                b.BoxMinMax(farba, AisleX1 + 2.1f, AisleX1 + 2.9f, yl - .004f, yl + .006f, z + .85f, z + 1.65f);
            }
            wschod++; zBezStref = z + BayW;
        }
        b.BoxMinMax(farba, AisleX1, EastBaysX1 - .1f, yl - .005f, yl + .005f, zBezStref - linia * .5f, zBezStref + linia * .5f);
        Miejsc += wschod;
        // the aisle's arrows (two-way) and the stop line at the mouth
        b.BoxMinMax(farba, AisleX0 + .3f, AisleX1 - .3f, yl - .005f, yl + .005f, Z1 - .6f, Z1 - .3f);
        foreach (var (ax, kier) in new[] { (AisleX0 + 1.5f, -1f), (AisleX1 - 1.5f, 1f) })
        {
            float zc = 296f;
            b.BoxMinMax(farba, ax - .08f, ax + .08f, yl - .005f, yl + .005f, zc - 1.2f, zc + 1.2f);
            var t = new Vector3(ax, yl + .005f, zc + kier * 1.9f);
            b.Triangle(farba, new Vector3(ax - .4f, yl + .005f, zc + kier * 1.2f), t, new Vector3(ax + .4f, yl + .005f, zc + kier * 1.2f));
            b.Triangle(farba, new Vector3(ax + .4f, yl + .005f, zc + kier * 1.2f), t, new Vector3(ax - .4f, yl + .005f, zc + kier * 1.2f));
        }
        // the street mouth across Z330's south sidewalk into the aisle (the city kerb open, R 3 m arcs)
        BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec
        {
            id = "SALON AUTO street mouth", alongX = true, edge = RoadZEdge, dir = -1f,
            u0 = AisleX0, u1 = AisleX1, R = 3f, depth = 7f, topEnd = Y, unit = K, assetDir = Folder
        }, asfalt, chodnik, kraweznik);
        // the car park's lamps: two posts on the kerb strip and two on the seat wall (4.5 m, a black head)
        foreach (var (lx, lz) in new[] { ((EastBaysX1 + WalkX0) * .5f, 290f), ((EastBaysX1 + WalkX0) * .5f, 305f), ((X0 + HedgeX1) * .5f, 280f), ((X0 + HedgeX1) * .5f, 262f) })
        {
            float y0 = lz > ApronZ1 || lz < ApronZ0 ? Y + .15f : Y;
            b.Cylinder(czern, new Vector3(lx, y0, lz), .07f, 4.5f, 10);
            b.BoxMinMax(czern, lx - .5f, lx + .5f, y0 + 4.5f, y0 + 4.62f, lz - .16f, lz + .16f);
            W.Kolizja(new Vector3(lx, y0 + 2.25f, lz) * K, new Vector3(.16f, 4.5f, .16f) * K, Quaternion.identity);
        }
        // the forecourt: four granite planters with the city's palms, the pylon at the corner, three flags (east)
        foreach (var (px, pz) in new[] { (1046f, 308.5f), (1070.5f, 308.5f), (1108f, 262.5f), (1108f, 278f) })
        {
            float h = .55f, e = 1.2f;
            KB(b, granit, px - e, px + e, yg, yg + h, pz - e, pz - e + .2f);
            KB(b, granit, px - e, px + e, yg, yg + h, pz + e - .2f, pz + e);
            KB(b, granit, px - e, px - e + .2f, yg, yg + h, pz - e + .2f, pz + e - .2f);
            KB(b, granit, px + e - .2f, px + e, yg, yg + h, pz - e + .2f, pz + e - .2f);
            b.BoxMinMax(trawa, px - e + .2f, px + e - .2f, yg + h - .08f, yg + h - .07f, pz - e + .2f, pz + e - .2f);
            Palmy.Add(new Vector3(px, yg + h - .07f, pz));
        }
        // long graphite planters with ferns before the glass (north and east), clear of the entrance's portal; low bollard
        // lamps along the forecourt's street edge (a black post, a white lens ring - nothing glows)
        foreach (float px in new[] { 1045.5f, 1053.5f, 1061.5f, 1069.5f, 1077.5f, 1083.8f, 1098.2f }) Donica(b, px, yg, BZ1 + 1.5f, 2.6f, .8f, .55f);
        foreach (float pz in new[] { 266f, 272f, 284f, 290f, 296f }) Donica(b, BX1 + 1.5f, yg, pz, .8f, 2.6f, .55f);
        for (float bx = 1042f; bx < 1110f; bx += 6.2f)
        {
            if (Mathf.Abs(bx - (DoorX0 + DoorX1) * .5f) < 2.5f) continue;
            b.Cylinder(czern, new Vector3(bx, yg, Z1 - 1.1f), .08f, .85f, 12);
            b.Cylinder(biel, new Vector3(bx, yg + .85f, Z1 - 1.1f), .085f, .06f, 12);
            b.Cylinder(czern, new Vector3(bx, yg + .91f, Z1 - 1.1f), .095f, .03f, 12);
            W.Kolizja(new Vector3(bx, yg + .47f, Z1 - 1.1f) * K, new Vector3(.2f, .94f, .2f) * K, Quaternion.identity);
        }
        Pylon(b, 1036.5f, 309.6f);                                                    // at the car park's mouth, facing the road
        int nf = 0;
        foreach (float fz in new[] { 286f, 291f, 296f })
        {
            float fx = 1110.5f, fy = yg;
            b.Cylinder(stal, new Vector3(fx, fy, fz), .06f, 8f, 12);
            b.Cylinder(stal, new Vector3(fx, fy, fz), .16f, .1f, 12);
            var cloth = nf++ == 1 ? flagaZlota : flagaCzarna;
            // the flag: 1.2 x 2.4 m hanging from its yard (a feather of cloth, both sides)
            var a = new Vector3(fx, fy + 7.8f, fz); var c0 = new Vector3(fx, fy + 5.4f, fz); var d0 = new Vector3(fx - .05f, fy + 5.42f, fz - 1.2f); var e0 = new Vector3(fx - .05f, fy + 7.8f, fz - 1.2f);
            b.Quad(cloth, a, e0, d0, c0); b.Quad(cloth, a, c0, d0, e0);
            BraxChampionsLetters3D.Text(b, nf == 2 ? czern : czerwien, czern, "B", new Vector3(fx - .04f, fy + 6.35f, fz - .6f), 90f, .55f, .005f, .12f, 0f);
            W.Kolizja(new Vector3(fx, fy + 4f, fz) * K, new Vector3(.14f, 8f, .14f) * K, Quaternion.identity);
        }
    }

    // the pylon at the car park's mouth (the board's): 2.8 x 0.7 x 8.5 m, black, BRAXHORN / AUTO PREMIUM over a red line, the
    // services under it each after a red slash; both faces (to the road and to the car park)
    static readonly string[] Uslugi = { "SALON AUT", "KOMIS", "SKUP AUT", "SERWIS", "TUNING", "DETAILING" };
    static void Pylon(BraxChampionsMeshBatch b, float px, float pz)
    {
        float y0 = FFL0, h = 8.5f;
        b.Box(fascia, new Vector3(px, y0 + h * .5f, pz), new Vector3(2.8f, h, .7f), Quaternion.identity);
        b.Box(czern, new Vector3(px, y0 + h + .06f, pz), new Vector3(3f, .12f, .8f), Quaternion.identity);
        b.Box(czern, new Vector3(px, y0 + .15f, pz), new Vector3(3f, .3f, .8f), Quaternion.identity);
        W.Kolizja(new Vector3(px, y0 + h * .5f, pz) * K, new Vector3(2.8f, h, .7f) * K, Quaternion.identity);
        foreach (float s in new[] { 1f, -1f })
        {
            float yaw = s > 0 ? 0f : 180f;
            var n = new Vector3(0f, 0f, s); var q = Quaternion.Euler(0f, yaw, 0f);
            var c = new Vector3(px, 0f, pz) + n * .36f;
            BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3(c.x, y0 + 7.4f, c.z), yaw, .4f, .04f, .1f, 2.5f);
            BraxChampionsLetters3D.Text(b, biel, czern, "AUTO PREMIUM", new Vector3(c.x, y0 + 6.85f, c.z), yaw, .2f, .03f, .16f, 2.4f);
            b.Box(czerwien, new Vector3(c.x, y0 + 6.55f, c.z) + n * .01f, new Vector3(2.2f, .05f, .02f), q);
            for (int i = 0; i < Uslugi.Length; i++)
            {
                float yy = y0 + 5.7f - i * .78f;
                // a red slash, then the service (the text's middle a little right of the pylon's, as seen)
                b.Box(czerwien, new Vector3(c.x, yy + .11f, c.z) + q * new Vector3(1.05f, 0f, 0f) + n * .01f, new Vector3(.05f, .3f, .02f), q * Quaternion.Euler(0f, 0f, 25f));
                BraxChampionsLetters3D.Text(b, biel, czern, Uslugi[i], new Vector3(c.x, yy, c.z) + q * new Vector3(-.15f, 0f, 0f), yaw, .22f, .03f, .12f, 1.9f);
            }
        }
    }

    // ================================================================ the building's shell
    static void Bryla(BraxChampionsMeshBatch b)
    {
        float yc0 = FFL1 - Slab1, ycR = Roof - SlabR;
        // the ground floor: the slab on the cut ground, the stone floor
        KB(b, granit, BX0, BX1, Y - .3f, FFL0 - .02f, BZ0, BZ1);                           // its plinth (granite edge round the glass)
        b.BoxMinMax(posadzka, BX0 + .02f, BX1 - .02f, FFL0 - .02f, FFL0, BZ0 + .02f, BZ1 - .02f);
        // the west and south walls: graphite ceramic outside, white plaster inside, the openings cut
        Sciana(b, true, BX0, BZ0 - .02f, WestGlassZ0, new[] { (GateZ0, GateZ1, GateH) });
        SzkloZachod(b);
        Sciana(b, false, BZ0, BX0 + Wall, BX1, new[] { (1095f, 1096.1f, 2.2f) });
        // the service door's leaf (audit 30.11: its opening was a hole to the outside): grey steel, closed, a bar handle each side
        KB(b, podnosnik, 1095.05f, 1096.05f, FFL0, FFL0 + 2.14f, BZ0 + .14f, BZ0 + .19f);
        foreach (float hz in new[] { BZ0 + .08f, BZ0 + .19f }) b.BoxMinMax(stal, 1095.88f, 1095.92f, FFL0 + .9f, FFL0 + 1.2f, hz, hz + .06f);
        // the glass street sides: north (x along) and east (z along)
        Szklo(b, true);
        Szklo(b, false);
        // the gallery's slab: everything but the atrium, the stairwell and the lift (pieces, each with its collider)
        var kawalki = new[]
        {
            (BX0 + Wall, LiftX0, BZ0 + Wall, BZ1),
            (LiftX0, LiftX1, LiftZ1, BZ1),
            (LiftX1, StairHoleX0, BZ0 + Wall, BZ1),
            (StairHoleX0, StairX1, StairHoleZ1, BZ1),
            (StairX1, AX0, BZ0 + Wall, BZ1),
            (AX0, BX1, BZ0 + Wall, AZ0),
        };
        foreach (var (x0, x1, z0, z1) in kawalki)
        {
            KB(b, sufit, x0, x1, yc0, FFL1 - .02f, z0, z1);
            b.BoxMinMax(posadzka, x0, x1, FFL1 - .02f, FFL1, z0, z1);
        }
        // the main roof (all but the corner cube): the slab (its underside the ceilings), the plant on it (two air handlers)
        foreach (var (x0, x1, z0, z1) in new[] { (BX0, AX0, BZ0, BZ1), (AX0, BX1, BZ0, AZ0) })
        {
            KB(b, sufit, x0, x1, ycR, Roof - .05f, z0, z1);
            b.BoxMinMax(dach, x0, x1, Roof - .05f, Roof, z0, z1);
        }
        // the roof plant: two air handlers (audit 30.11: they were two white boxes) - a steel casing on a base frame, louvres on
        // its long sides, two fan cowls with their grilles on top, the duct down into the roof
        foreach (var (hx, hz) in new[] { (1050f, 268f), (1060f, 268f) })
        {
            b.BoxMinMax(czern, hx - 2.1f, hx + 2.1f, Roof, Roof + .15f, hz - 1.3f, hz + 1.3f);
            b.BoxMinMax(stal, hx - 2f, hx + 2f, Roof + .15f, Roof + 1.6f, hz - 1.2f, hz + 1.2f);
            foreach (float sz in new[] { -1f, 1f })
                b.BoxMinMax(zaluzja, hx - 1.7f, hx + .3f, Roof + .4f, Roof + 1.4f, hz + sz * 1.2f - (sz < 0 ? .03f : 0f), hz + sz * 1.2f + (sz > 0 ? .03f : 0f));
            foreach (float fx in new[] { -1f, .9f })
            {
                b.Cylinder(stal, new Vector3(hx + fx, Roof + 1.6f, hz), .55f, .28f, 20);
                b.Cylinder(czern, new Vector3(hx + fx, Roof + 1.88f, hz), .5f, .02f, 20);
            }
            b.BoxMinMax(stal, hx + 2f, hx + 2.9f, Roof + .5f, Roof + 1.2f, hz - .4f, hz + .4f);
            b.BoxMinMax(stal, hx + 2.3f, hx + 2.9f, Roof, Roof + .5f, hz - .4f, hz + .4f);
        }
        // the main fascia: a black band from the gallery's ceiling to 11.3 m, 0.9 m out over the glass on the street sides (its
        // underside a black soffit: the glass in its shade), the parapet's height on the clad sides; a steel coping; it stops
        // at the corner cube
        float p = FasciaP;
        b.BoxMinMax(fascia, BX0 - .02f, BX1 + p, ycR, FasciaTop, BZ1, BZ1 + p);                                 // north
        b.BoxMinMax(fascia, BX1, BX1 + p, ycR, FasciaTop, BZ0 - .02f, BZ1);                                    // east
        b.BoxMinMax(okladzina, BX0 - .02f, BX0 + Wall, Roof, FasciaTop, BZ0 - .02f, BZ1);                      // west parapet
        b.BoxMinMax(okladzina, BX0 + Wall, BX1, Roof, FasciaTop, BZ0 - .02f, BZ0 + Wall);                      // south parapet
        b.BoxMinMax(stal, BX0 - .04f, BX1 + p + .02f, FasciaTop, FasciaTop + .04f, BZ1 - .02f, BZ1 + p + .02f);
        b.BoxMinMax(stal, BX1 - .02f, BX1 + p + .02f, FasciaTop, FasciaTop + .04f, BZ0 - .04f, BZ1 - .02f);
        b.BoxMinMax(fascia, BX0 + Wall, BX1 - .2f, Roof, FasciaTop, BZ1 - .2f, BZ1);                            // its back over the roof
        b.BoxMinMax(fascia, BX1 - .2f, BX1, Roof, FasciaTop, BZ0 + Wall, BZ1);
        // the red line under the black wall, all along the street sides and the car park side (the board's red line; painted
        // steel - nothing glows)
        b.BoxMinMax(czerwien, BX0 - .03f, BX1 + p + .03f, ycR, ycR + .14f, BZ1 + p, BZ1 + p + .03f);
        b.BoxMinMax(czerwien, BX1 + p, BX1 + p + .03f, ycR, ycR + .14f, BZ0 - .02f, BZ1 + p);
        b.BoxMinMax(czerwien, BX0 - .1f, BX0 - .065f, ycR, ycR + .14f, BZ0 - .02f, BZ1);
        // the atrium's part of the roof
        float yA = RoofA - SlabR;
        KB(b, sufit, AX0, BX1, yA, RoofA - .05f, AZ0, BZ1);
        b.BoxMinMax(dach, AX0, BX1, RoofA - .05f, RoofA, AZ0, BZ1);
        // the columns: square, clad in graphite panels, 56 cm, from floor to roof
        foreach (float cx in ColX)
            foreach (float cz in ColZ)
            {
                // the atrium is clear (the board: the turntable and the reception in one open hall): no columns in it, its
                // roof on two black steel girders across it instead
                bool atrium = cx > AX0 && cz > AZ0;
                if (atrium) b.BoxMinMax(fascia, cx - .2f, cx + .2f, yA - .7f, yA, AZ0, BZ1 - .25f);
                else { Slup(b, cx, cz, FFL0, yc0); Slup(b, cx, cz, FFL1, ycR); }
            }
        // the entrance canopy: black, 3.2 m out, over the sliding doors
        float cx0 = DoorX0 - 1.4f, cx1 = DoorX1 + 1.4f;
        b.BoxMinMax(fascia, cx0, cx1, DoorH + .35f, DoorH + .7f, BZ1, BZ1 + 3.2f);
        b.BoxMinMax(sufit, cx0 + .05f, cx1 - .05f, DoorH + .33f, DoorH + .35f, BZ1 + .05f, BZ1 + 3.15f);
        // its two side fins down to the paving: the entrance a black portal (the board's), a red line on its front edge
        foreach (float px in new[] { cx0, cx1 - .3f }) KB(b, fascia, px, px + .3f, FFL0, DoorH + .35f, BZ1 + .3f, BZ1 + 3.2f);
        b.BoxMinMax(czerwien, cx0, cx1, DoorH + .35f, DoorH + .41f, BZ1 + 3.2f, BZ1 + 3.225f);
        BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3((cx0 + cx1) * .5f, DoorH + .46f, BZ1 + 3.2f), 0f, .16f, .02f, .3f, 0f);
        foreach (float lx in new[] { cx0 + 1.2f, (cx0 + cx1) * .5f, cx1 - 1.2f })
        {
            b.Cylinder(czern, new Vector3(lx, DoorH + .27f, BZ1 + 1.7f), .08f, .06f, 14);                              // a downlight under the canopy
            b.Cylinder(biel, new Vector3(lx, DoorH + .255f, BZ1 + 1.7f), .055f, .015f, 14);
        }
        // the side entrance's small canopy (west)
        b.BoxMinMax(fascia, BX0 - 1.8f, BX0, SideH + .3f, SideH + .55f, SideZ0 - .9f, SideZ1 + .9f);
        // the handover gate: its steel frame and the door rolled up in its box over the opening
        b.BoxMinMax(czern, BX0 - .3f, BX0 + .05f, GateH, GateH + .55f, GateZ0 - .25f, GateZ1 + .25f);
        foreach (float gz in new[] { GateZ0 - .12f, GateZ1 + .12f }) b.BoxMinMax(czern, BX0 - .25f, BX0 + .05f, FFL0, GateH, gz - .12f, gz + .12f);
        BraxChampionsLetters3D.Text(b, biel, czern, "SERWIS / ODBIÓR AUTA", new Vector3(BX0 - .3f, GateH + .12f, (GateZ0 + GateZ1) * .5f), -90f, .26f, .02f, .14f, GateZ1 - GateZ0);
    }

    // a clad wall: along z (west, at x = c) or along x (south, at z = c) from a to e, the openings (u0, u1, h) cut, inside graphite panels
    static void Sciana(BraxChampionsMeshBatch b, bool wzdluzZ, float c, float a, float e, (float u0, float u1, float h)[] otwory)
    {
        float yTop = Roof;
        void Kawalek(float u0, float u1, float y0, float y1)
        {
            if (u1 - u0 < .01f || y1 - y0 < .01f) return;
            if (wzdluzZ)
            {
                b.BoxMinMax(okladzina, c - .02f, c + .02f, y0, y1, u0, u1);
                b.BoxMinMax(sciana, c + .02f, c + Wall, y0, y1, u0, u1);
                W.KolizjaMM((c - .02f) * K, (c + Wall) * K, y0 * K, y1 * K, u0 * K, u1 * K);
            }
            else
            {
                b.BoxMinMax(okladzina, u0, u1, y0, y1, c - .02f, c + .02f);
                b.BoxMinMax(sciana, u0, u1, y0, y1, c + .02f, c + Wall);
                W.KolizjaMM(u0 * K, u1 * K, y0 * K, y1 * K, (c - .02f) * K, (c + Wall) * K);
            }
        }
        float u = a;
        foreach (var (o0, o1, h) in otwory.OrderBy(o => o.u0))
        {
            Kawalek(u, o0, FFL0, yTop);
            Kawalek(o0, o1, FFL0 + h, yTop);
            // the reveal: black steel round the opening's sides and head
            if (wzdluzZ) { b.BoxMinMax(czern, c - .04f, c + Wall, FFL0 + h - .06f, FFL0 + h, o0, o1); foreach (float s in new[] { o0, o1 - .06f }) b.BoxMinMax(czern, c - .04f, c + Wall, FFL0, FFL0 + h, s, s + .06f); }
            else { b.BoxMinMax(czern, o0, o1, FFL0 + h - .06f, FFL0 + h, c - .04f, c + Wall); foreach (float s in new[] { o0, o1 - .06f }) b.BoxMinMax(czern, s, s + .06f, FFL0, FFL0 + h, c - .04f, c + Wall); }
            u = o1;
        }
        Kawalek(u, e, FFL0, yTop);
        // outside (audit 30.11: the clad sides were blank dark planes): a granite plinth, the storey over the gallery's band
        // and the parapet in ribbed charcoal steel, a panel-clad fin every 6.2 m, the gallery's floor a graphite band
        void Zewn(Material m, float u0, float u1, float y0, float y1, float d0, float d1)
        { if (u1 - u0 < .01f) return; if (wzdluzZ) b.BoxMinMax(m, c - d1, c - d0, y0, y1, u0, u1); else b.BoxMinMax(m, u0, u1, y0, y1, c - d1, c - d0); }
        float up = a;
        foreach (var (o0, o1, h) in otwory.OrderBy(o => o.u0)) { Zewn(granit, up, o0 - .12f, FFL0 - .02f, FFL0 + .5f, .02f, .07f); up = o1 + .12f; }
        Zewn(granit, up, e, FFL0 - .02f, FFL0 + .5f, .02f, .07f);
        Zewn(zebra, a, e, FFL1 + .25f, FasciaTop, .02f, .05f);
        Zewn(fascia, a, e, FFL1 - .45f, FFL1 + .25f, .02f, .08f);
        for (float uf = a + 3.1f; uf < e - 1f; uf += 6.2f)
        {
            bool wOtworze = false; foreach (var (o0, o1, h) in otwory) if (uf > o0 - .4f && uf < o1 + .4f) wOtworze = true;
            if (!wOtworze) Zewn(fascia, uf - .1f, uf + .1f, FFL0 + .5f, FasciaTop, .02f, .22f);
        }
    }

    // the glass street side: north (x along at z = BZ1) or east (z along at x = BX1); mullions every module, the gallery's
    // slab edge a black band (not in the atrium), the doors in the north
    static void Szklo(BraxChampionsMeshBatch b, bool polnoc)
    {
        float a = polnoc ? BX0 : BZ0, e = polnoc ? BX1 : BZ1, mod = polnoc ? ModN : ModE, topMain = Roof - SlabR, topA = RoofA - SlabR;
        float atrium = polnoc ? AX0 : AZ0;
        int n = Mathf.RoundToInt((e - a) / mod);
        float c = polnoc ? BZ1 : BX1;
        void Box(Material m, float u0, float u1, float y0, float y1, float v0, float v1)
        {
            if (polnoc) b.BoxMinMax(m, u0, u1, y0, y1, c + v0, c + v1); else b.BoxMinMax(m, c + v0, c + v1, y0, y1, u0, u1);
        }
        void Kol(float u0, float u1, float y0, float y1)
        {
            if (polnoc) W.KolizjaMM(u0 * K, u1 * K, y0 * K, y1 * K, (c - .05f) * K, (c + .05f) * K);
            else W.KolizjaMM((c - .05f) * K, (c + .05f) * K, y0 * K, y1 * K, u0 * K, u1 * K);
        }
        for (int i = 0; i <= n; i++)
        {
            float u = a + i * mod;
            // the mullion: 8 cm, 25 cm deep (inside), black; the corner one wider
            float w = i == 0 || i == n ? .12f : .08f;
            Box(czern, u - w * .5f, u + w * .5f, FFL0, u >= atrium - .01f ? topA : topMain, -.25f, .02f);
        }
        for (int i = 0; i < n; i++)
        {
            float u0 = a + i * mod + .04f, u1 = a + (i + 1) * mod - .04f, um = (u0 + u1) * .5f;
            bool wAtrium = um > atrium;
            float top = wAtrium ? topA : topMain;
            bool drzwi = polnoc && um > DoorX0 && um < DoorX1;
            if (drzwi)
            {
                // the sliding doors: the opening 3 m high, a transom over it, the two leaves parked open inside the glass
                Box(szklo, u0, u1, FFL0 + DoorH + .1f, top, -.02f, .02f);
                Box(czern, u0, u1, FFL0 + DoorH, FFL0 + DoorH + .1f, -.2f, .02f);
                Box(szklo, u0 - .7f, u0 + .1f, FFL0, FFL0 + DoorH, -.14f, -.11f);
                Box(szklo, u1 - .1f, u1 + .7f, FFL0, FFL0 + DoorH, -.14f, -.11f);
                Kol(u0, u1, FFL0 + DoorH, top);
                continue;
            }
            if (wAtrium) Box(szklo, u0, u1, FFL0, top, -.02f, .02f);
            else
            {
                Box(szklo, u0, u1, FFL0, FFL1 - Slab1 - .1f, -.02f, .02f);
                Box(szklo, u0, u1, FFL1 + .25f, top, -.02f, .02f);
            }
            Kol(u0, u1, FFL0, top);
        }
        // the gallery's slab edge: a black band across the glass outside the atrium, the slab's own edge behind it
        float bandEnd = polnoc ? AX0 : AZ0;
        Box(fascia, polnoc ? a : a, bandEnd, FFL1 - Slab1 - .1f, FFL1 + .25f, .02f, .06f);
        Box(fascia, polnoc ? a : a, bandEnd, FFL1 - Slab1 - .1f, FFL1 + .25f, -.25f, -.02f);
    }

    // a square column clad in graphite panels, 56 cm, its steel foot
    static void Slup(BraxChampionsMeshBatch b, float x, float z, float y0, float y1)
    {
        b.BoxMinMax(sciana, x - ColR + .02f, x + ColR - .02f, y0, y1, z - ColR + .02f, z + ColR - .02f);
        b.BoxMinMax(stal, x - ColR, x + ColR, y0, y0 + .1f, z - ColR, z + ColR);
        W.Kolizja(new Vector3(x, (y0 + y1) * .5f, z) * K, new Vector3(ColR * 2f, y1 - y0, ColR * 2f) * K, Quaternion.identity);
    }

    /// <summary>An alloy wheel on the wall at c, its face to +z (audit 30.11: the first ones were a ring and a flat disc - clocks):
    /// the tyre with its shoulders, the rim's barrel and lip, ten spokes dished to the hub, the hub's cap, a red caliper behind.</summary>
    static void Kolo(BraxChampionsMeshBatch b, Vector3 c, int wzor)
    {
        var q = Quaternion.Euler(90f, 0f, 0f);                                             // the lathe's axis (y) to +z
        b.Lathe(guma, c + new Vector3(0f, 0f, -.12f), new[] { new Vector2(.235f, 0f), new Vector2(.31f, 0f), new Vector2(.335f, .03f), new Vector2(.342f, .12f), new Vector2(.335f, .21f), new Vector2(.31f, .24f), new Vector2(.235f, .24f) }, 28, q, false, false);
        b.Lathe(stal, c + new Vector3(0f, 0f, -.1f), new[] { new Vector2(.2f, 0f), new Vector2(.235f, .0f), new Vector2(.24f, .2f), new Vector2(.248f, .225f), new Vector2(.236f, .235f), new Vector2(.222f, .2f), new Vector2(.2f, .2f) }, 28, q, false, false);
        b.Cylinder(czern, c + new Vector3(0f, 0f, -.06f), .2f, .01f, 20, q, true, false);                              // the brake's shadow behind the spokes
        b.Box(czerwien, c + new Vector3(.13f, .09f, -.03f), new Vector3(.07f, .14f, .05f), Quaternion.Euler(0f, 0f, -35f));   // the caliper
        int n = wzor % 2 == 0 ? 10 : 5; float szer = wzor % 2 == 0 ? .028f : .055f;
        for (int k = 0; k < n; k++)
        {
            var r = Quaternion.Euler(0f, 0f, k * 360f / n);
            b.Box(stal, c + r * new Vector3(0f, .135f, .06f), new Vector3(szer, .2f, .028f), r * Quaternion.Euler(-9f, 0f, 0f));
        }
        b.Cylinder(stal, c + new Vector3(0f, 0f, .03f), .055f, .05f, 16, q, true, false);
        b.Cylinder(czerwien, c + new Vector3(0f, 0f, .08f), .028f, .006f, 12, q, true, false);
    }

    /// <summary>The configurator's own pictures (audit 30.11: the catalogue's television stills - a football pitch, a skyline - on
    /// a car configurator), drawn 320 x 180: 0 - the car's side in the chosen red; 1 - the wheel; 2 - the paints and leathers.</summary>
    static Material ObrazKonfiguratora(int k)
    {
        const int w = 320, h = 180; var px = new Color32[w * h];
        Color32 C(float r, float g, float bl) => new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(bl * 255f), 255);
        void Rect(int x0, int y0, int x1, int y1, Color32 c) { for (int yy = Mathf.Max(0, y0); yy < Mathf.Min(h, y1); yy++) for (int xx = Mathf.Max(0, x0); xx < Mathf.Min(w, x1); xx++) px[yy * w + xx] = c; }
        void Dysk(float cx, float cy, float r, Color32 c) { for (int yy = Mathf.Max(0, (int)(cy - r)); yy <= Mathf.Min(h - 1, (int)(cy + r)); yy++) for (int xx = Mathf.Max(0, (int)(cx - r)); xx <= Mathf.Min(w - 1, (int)(cx + r)); xx++) if ((xx - cx) * (xx - cx) + (yy - cy) * (yy - cy) <= r * r) px[yy * w + xx] = c; }
        void Wielokat(Vector2[] p, Color32 c)
        {
            for (int yy = 0; yy < h; yy++)
            {
                var xs = new List<float>();
                for (int i = 0; i < p.Length; i++)
                {
                    var a = p[i]; var e = p[(i + 1) % p.Length];
                    if ((a.y <= yy && e.y > yy) || (e.y <= yy && a.y > yy)) xs.Add(a.x + (yy - a.y) / (e.y - a.y) * (e.x - a.x));
                }
                xs.Sort();
                for (int i = 0; i + 1 < xs.Count; i += 2) Rect(Mathf.RoundToInt(xs[i]), yy, Mathf.RoundToInt(xs[i + 1]), yy + 1, c);
            }
        }
        // the studio: a graphite wall fading down to a lighter floor, a red line under the top (row 0 is the picture's bottom)
        for (int yy = 0; yy < h; yy++) { float t = yy / (float)h; var c = yy < 44 ? C(.20f + .1f * (1f - yy / 44f), .20f + .1f * (1f - yy / 44f), .22f + .1f * (1f - yy / 44f)) : C(.05f + .07f * t, .05f + .07f * t, .06f + .07f * t); Rect(0, yy, w, yy + 1, c); }
        Rect(0, h - 14, w, h - 11, C(.8f, .04f, .05f));
        var czerwony = C(.78f, .05f, .06f); var ciemny = C(.03f, .03f, .035f); var srebro = C(.72f, .74f, .76f);
        if (k == 0)
        {
            Rect(40, 36, 284, 40, C(.1f, .1f, .11f));                                                                    // the car's shadow
            Wielokat(new[] { new Vector2(36, 52), new Vector2(40, 70), new Vector2(92, 80), new Vector2(128, 104), new Vector2(192, 106), new Vector2(236, 86), new Vector2(280, 78), new Vector2(290, 64), new Vector2(288, 50), new Vector2(40, 46) }, czerwony);
            Wielokat(new[] { new Vector2(120, 84), new Vector2(134, 99), new Vector2(188, 101), new Vector2(222, 86) }, C(.08f, .1f, .13f));   // the glass
            Rect(168, 84, 170, 100, czerwony);                                                                           // the pillar
            foreach (float cx in new[] { 90f, 238f }) { Dysk(cx, 50f, 22f, ciemny); Dysk(cx, 50f, 14f, srebro); Dysk(cx, 50f, 4f, ciemny); }
            Rect(274, 62, 290, 66, C(.95f, .9f, .7f)); Rect(36, 60, 44, 64, C(.6f, .05f, .05f));                         // the lamps
        }
        else if (k == 1)
        {
            Dysk(160f, 84f, 74f, ciemny); Dysk(160f, 84f, 56f, srebro); Dysk(160f, 84f, 50f, C(.12f, .12f, .13f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad, s1 = Mathf.Sin(a), c1 = Mathf.Cos(a);
                Wielokat(new[] { new Vector2(160f - 7f * c1, 84f + 7f * s1), new Vector2(160f + 7f * c1, 84f - 7f * s1), new Vector2(160f + 50f * s1 + 10f * c1, 84f + 50f * c1 - 10f * s1), new Vector2(160f + 50f * s1 - 10f * c1, 84f + 50f * c1 + 10f * s1) }, srebro);
            }
            Dysk(160f, 84f, 11f, srebro); Dysk(160f, 84f, 5f, czerwony);
        }
        else
        {
            Color32[] lakiery = { czerwony, C(.05f, .05f, .06f), C(.85f, .86f, .87f), C(.1f, .2f, .5f), C(.95f, .6f, .05f), C(.2f, .35f, .2f) };
            Color32[] skory = { C(.08f, .07f, .06f), C(.45f, .22f, .1f), C(.75f, .7f, .6f), C(.5f, .05f, .05f), C(.3f, .3f, .32f), C(.85f, .82f, .75f) };
            for (int i = 0; i < 6; i++)
            {
                Rect(26 + i * 46, 96, 62 + i * 46, 132, lakiery[i]); Rect(26 + i * 46, 44, 62 + i * 46, 80, skory[i]);
            }
            Rect(23, 93, 65, 95, srebro); Rect(23, 133, 65, 135, srebro); Rect(23, 93, 25, 135, srebro); Rect(63, 93, 65, 135, srebro);   // the chosen paint's frame
        }
        return BraxKatalog.Screen("salon_konfigurator_" + k, w, h, px);
    }

    // a real piece (BraxChampionsRekwizyt) under the showroom's root
    static GameObject Model(string sciezka, string nazwa, float x, float y, float z, float yaw, bool kolizja = true, float skala = 1f, bool podSufit = false)
        => R.Postaw(korzen, sciezka, "SALON AUTO | " + nazwa, new Vector3(x, y, z), yaw, kolizja, skala, podSufit);

    /// <summary>A graphite planter (sx x sz, h high) with bark mulch: ferns in it, or (roslina 1 / 2) a potted plant sunk to its rim.</summary>
    static int donic;
    static void Donica(BraxChampionsMeshBatch b, float px, float py, float pz, float sx, float sz, float h, int roslina = 0)
    {
        float hx = sx * .5f, hz = sz * .5f;
        KB(b, fascia, px - hx, px + hx, py, py + h, pz - hz, pz + hz);
        b.BoxMinMax(sciolka, px - hx + .04f, px + hx - .04f, py + h, py + h + .012f, pz - hz + .04f, pz + hz - .04f);
        if (roslina > 0)
        {
            float pot = roslina == 2 ? .53f : .34f;
            b.BoxMinMax(sciolka, px - hx + .04f, px + hx - .04f, py + h + .012f, py + h + .02f, pz - hz + .04f, pz + hz - .04f);
            if (Model(roslina == 2 ? R.Roslina : R.RoslinaNiska, "roślina w donicy", px, py + h + .02f - pot * .92f, pz, 47f * donic, false)) Roslin++;
        }
        else
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(sx, sz) / .75f)); bool wzdluzX = sx >= sz;
            for (int i = 0; i < n; i++)
            {
                float u = (i + .5f) / n - .5f, fx = px + (wzdluzX ? u * (sx - .3f) : (i % 2 == 0 ? -.06f : .06f)), fz = pz + (wzdluzX ? (i % 2 == 0 ? -.06f : .06f) : u * (sz - .3f));
                if (Model(R.Paproc(donic + i), "paproć w donicy", fx, py + h - .02f, fz, 61f * (donic + i), false, 1f + .2f * ((donic + i) % 3))) Roslin++;
            }
        }
        donic++;
    }

    // ================================================================ the ground floor
    static void Parter(BraxChampionsMeshBatch b)
    {
        float y = FFL0;
        // ---- the handover room "ODBIÓR AUTA": glass in black frames (east and north), its door to the hall; the gate west
        Przeszklenie(b, true, HandX1, BZ0 + Wall, HandZ1, y, FFL1 - Slab1, (276.5f, 278.3f));
        Przeszklenie(b, false, HandZ1, BX0 + Wall, HandX1, y, FFL1 - Slab1, (1044f, 1045.8f));
        BraxChampionsLetters3D.Text(b, biel, czern, "SERWIS / ODBIÓR AUTA", new Vector3((BX0 + HandX1) * .5f, y + 3.9f, BZ0 + Wall + .01f), 0f, .28f, .03f, .14f, 9f);
        BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3((BX0 + HandX1) * .5f, y + 2.8f, BZ0 + Wall + .01f), 0f, .22f, .02f, .14f, 0f);
        // the service bay (the board's SERWIS): two blue two-post lifts (their arms folded down), red roll cabinets, tyres
        foreach (float zc in new[] { 265.6f, 275.2f })
        {
            foreach (float px in new[] { 1042.6f, 1045.8f })
            {
                KB(b, podnosnikNiebieski, px - .14f, px + .14f, y + .012f, y + 3.6f, zc - .2f, zc + .2f);
                b.BoxMinMax(czern, px - .3f, px + .3f, y + .012f, y + .04f, zc - .5f, zc + .5f);
                b.BoxMinMax(stal, px - .08f, px + .08f, y + .5f, y + 3.3f, zc + .2f, zc + .24f);                         // the carriage's rail
            }
            b.BoxMinMax(podnosnikNiebieski, 1042.6f, 1045.8f, y + 3.5f, y + 3.6f, zc - .1f, zc + .1f);
            foreach (float px in new[] { 1042.74f, 1045.66f }) foreach (float sg in new[] { -1f, 1f })
                b.Box(czern, new Vector3(px + (px < 1044f ? .55f : -.55f), y + .22f, zc + sg * .9f), new Vector3(1.1f, .06f, .1f), Quaternion.Euler(0f, sg * (px < 1044f ? -35f : 35f), 0f));
        }
        // the workshop's sealed concrete floor; a red roll cabinet (steel top, drawer pulls) with a mechanic's tool chest on
        // it; steel-and-oak shelving and two jerrycans by the west wall; a stack of four tyres
        b.BoxMinMax(posadzkaSerwis, BX0 + Wall, HandX1 - .05f, y, y + .012f, BZ0 + Wall, HandZ1 - .05f);
        KB(b, czerwien, 1048.2f, 1049.6f, y, y + .95f, BZ0 + Wall + .05f, BZ0 + Wall + .6f);
        b.BoxMinMax(stal, 1048.15f, 1049.65f, y + .95f, y + .98f, BZ0 + Wall + .03f, BZ0 + Wall + .62f);
        for (int i = 0; i < 4; i++) b.BoxMinMax(stal, 1048.3f, 1049.5f, y + .14f + i * .2f, y + .16f + i * .2f, BZ0 + Wall + .6f, BZ0 + Wall + .615f);
        Model(R.SkrzynkaNarzedzi, "serwis: skrzynka narzędziowa", 1048.9f, y + .98f, BZ0 + Wall + .32f, 0f, false);
        if (Model(R.Regal, "serwis: regał", BX0 + Wall + .4f, y, 274.6f, 90f))
        {
            // on its shelves (0.66 m all its width, 1.32 m its left half - measured from the model): a tool chest, a jerrycan, two tyres
            float rx0 = BX0 + Wall + .4f, rz0 = 274.6f;
            Model(R.SkrzynkaNarzedzi, "serwis: skrzynka na regale", rx0, y + .66f, rz0 + .5f, 90f, false);
            Model(R.Kanister, "serwis: kanister na regale", rx0 + .05f, y + .66f, rz0 - .5f, 170f, false);
            for (int i = 0; i < 2; i++)
                b.Lathe(guma, new Vector3(rx0, y + 1.32f + i * .235f, rz0 + .5f), new[] { new Vector2(.2f, 0f), new Vector2(.31f, .02f), new Vector2(.33f, .115f), new Vector2(.31f, .21f), new Vector2(.2f, .23f) }, 20);
        }
        Model(R.Kanister, "serwis: kanister", BX0 + Wall + .35f, y, 276.5f, 70f, false); Model(R.Kanister, "serwis: kanister", BX0 + Wall + .75f, y, 276.9f, 100f, false);
        for (int i = 0; i < 4; i++)
            b.Lathe(guma, new Vector3(1050.6f, y + .012f + i * .235f, 263.3f), new[] { new Vector2(.2f, 0f), new Vector2(.31f, .02f), new Vector2(.33f, .115f), new Vector2(.31f, .21f), new Vector2(.2f, .23f) }, 20);
        W.Kolizja(new Vector3(1050.6f, y + .48f, 263.3f) * K, new Vector3(.66f, .96f, .66f) * K, Quaternion.identity);
        for (int i = 0; i < 3; i++)
            b.Lathe(guma, new Vector3(1050.7f, y + .012f + i * .235f, 264.1f + .0f + .72f), new[] { new Vector2(.2f, 0f), new Vector2(.31f, .02f), new Vector2(.33f, .115f), new Vector2(.31f, .21f), new Vector2(.2f, .23f) }, 20);
        W.Kolizja(new Vector3(1050.7f, y + .36f, 264.82f) * K, new Vector3(.66f, .72f, .66f) * K, Quaternion.identity);
        // the workbench by the west wall (north of the gate): an oak top on a steel frame, a second tool chest, a vice's place
        {
            float wx = BX0 + Wall + .38f, wz = 279.6f;
            b.BoxMinMax(drewno, wx - .34f, wx + .34f, y + .88f, y + .94f, wz - 1.1f, wz + 1.1f);
            foreach (float sz in new[] { -1.02f, 1.02f }) b.BoxMinMax(stal, wx - .3f, wx + .3f, y + .012f, y + .88f, wz + sz - .025f, wz + sz + .025f);
            b.BoxMinMax(stal, wx - .3f, wx + .3f, y + .24f, y + .27f, wz - 1f, wz + 1f);
            W.KolizjaMM((wx - .34f) * K, (wx + .34f) * K, y * K, (y + .94f) * K, (wz - 1.1f) * K, (wz + 1.1f) * K);
            Model(R.SkrzynkaNarzedzi, "serwis: skrzynka na stole", wx, y + .94f, wz + .3f, 90f, false);
        }
        // two leather armchairs and a side table by the north glass of the room (the client waits for the keys)
        Model(R.Fotel, "odbiór auta: fotel", 1047.2f, y + .012f, 279.6f, 180f); Model(R.Fotel, "odbiór auta: fotel", 1049.4f, y + .012f, 279.6f, 180f);
        Model(R.StolikBoczny, "odbiór auta: stolik", 1048.3f, y + .012f, 279.8f, 0f);
        // ---- the car lift: a steel plate in a black frame, four posts to the gallery, a gate at the top (the gallery)
        b.BoxMinMax(podnosnik, LiftX0 + .05f, LiftX1 - .05f, y, y + .02f, LiftZ0 + .05f, LiftZ1 - .05f);
        b.BoxMinMax(czern, LiftX0, LiftX1, y, y + .025f, LiftZ1 - .08f, LiftZ1);
        foreach (float px in new[] { LiftX0 + .1f, LiftX1 - .1f })
            foreach (float pz in new[] { LiftZ0 + .1f, LiftZ1 - .1f })
            {
                b.BoxMinMax(czern, px - .1f, px + .1f, y, FFL1 + 1.1f, pz - .1f, pz + .1f);
                W.Kolizja(new Vector3(px, (y + FFL1) * .5f, pz) * K, new Vector3(.2f, FFL1 - y, .2f) * K, Quaternion.identity);
            }
        BraxChampionsLetters3D.Text(b, biel, czern, "WINDA SAMOCHODOWA", new Vector3((LiftX0 + LiftX1) * .5f, y + 3.6f, BZ0 + Wall + .01f), 0f, .16f, .02f, .14f, 3.6f);
        // ---- the stairs: black steel stringers, the treads the stone floor's slab, 1.6 m wide
        Schody(b);
        // ---- the reception behind the turntable, facing the entrance (the board's plan): the brand wall (black marble) under
        // the gallery's edge, the counter before it
        float rx = TurnX, wz0 = AZ0 - .9f, wz1 = AZ0 - .5f, rz = wz1 + 2.2f, wx0 = rx - 6f, wx1 = rx + 6f;
        b.BoxMinMax(marmurCzarny, wx0, wx1, y, y + 4.2f, wz0, wz1);
        W.KolizjaMM(wx0 * K, wx1 * K, y * K, (y + 4.2f) * K, wz0 * K, wz1 * K);
        b.BoxMinMax(czerwien, wx0, wx1, y + 4.2f, y + 4.25f, wz0 - .02f, wz1 + .02f);
        BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3(rx, y + 2.6f, wz1 + .01f), 0f, .6f, .04f, .14f, 10f);
        BraxChampionsLetters3D.Text(b, biel, czern, "AUTO PREMIUM", new Vector3(rx, y + 2.05f, wz1 + .01f), 0f, .24f, .02f, .2f, 6f);
        b.BoxMinMax(czerwien, rx - 2.4f, rx + 2.4f, y + 1.82f, y + 1.87f, wz1, wz1 + .02f);
        KB(b, marmurCzarny, rx - 2.6f, rx + 2.6f, y, y + 1.05f, rz - .3f, rz + .3f);                          // the counter
        b.BoxMinMax(marmur, rx - 2.7f, rx + 2.7f, y + 1.05f, y + 1.1f, rz - .38f, rz + .38f);
        b.BoxMinMax(czerwien, rx - 2.6f, rx + 2.6f, y + .1f, y + .13f, rz + .3f, rz + .31f);                  // its red line
        foreach (float sx in new[] { -1.2f, 1.2f })
        {
            Model(R.Krzeslo, "recepcja: krzesło", rx + sx, y, rz - .95f, 0f, false);                             // the staff's chairs behind it, facing the door
            BraxKatalog.Monitor(kat, new Vector3(rx + sx, y + 1.1f, rz - .1f), Vector3.back, sx < 0f ? 0 : 1, 24f);
            BraxKatalog.KeyboardMouse(kat, new Vector3(rx + sx, y + 1.1f, rz - .26f), Vector3.back);
        }
        if (Model(R.RoslinaMala, "recepcja: roślina na ladzie", rx + 2.3f, y + 1.1f, rz, 0f, false)) Roslin++;
        Donica(b, wx0 - .7f, y, wz1 - .2f, .7f, .7f, .6f, 1); Donica(b, wx1 + .7f, y, wz1 - .2f, .7f, .7f, .6f, 1);
        Donica(b, DoorX0 - 1.4f, y, BZ1 - 1f, .7f, .7f, .6f, 1); Donica(b, DoorX1 + 1.4f, y, BZ1 - 1f, .7f, .7f, .6f, 1);
        W.Akcja("salon_auto_recepcja", "RECEPCJA SALONU", "Witamy w BRAXHORN AUTO PREMIUM: salon, komis i skup aut, serwis, tuning, detailing. Doradca zaraz podejdzie - zapraszamy do salonu i na piętro.",
                new Vector3(rx, y, rz + 1.2f) * K);
        // ---- KOMIS / SKUP AUT (the board's used-car zone, the hall's west part): its black wall between the two columns, the
        // used car before it
        {
            float kz0 = ColZ[0] - ColR, kz1 = ColZ[0] + ColR, kx0 = ColX[0], kx1 = ColX[1], km = (kx0 + kx1) * .5f;
            b.BoxMinMax(marmurCzarny, kx0, kx1, y, y + 4.2f, kz0, kz1);
            W.KolizjaMM(kx0 * K, kx1 * K, y * K, (y + 4.2f) * K, kz0 * K, kz1 * K);
            b.BoxMinMax(czerwien, kx0, kx1, y + 4.2f, y + 4.25f, kz0 - .02f, kz1 + .02f);
            BraxChampionsLetters3D.Text(b, biel, czern, "KOMIS", new Vector3(km, y + 2.7f, kz1 + .01f), 0f, .6f, .04f, .16f, 0f);
            BraxChampionsLetters3D.Text(b, biel, czern, "SKUP AUT", new Vector3(km, y + 2.15f, kz1 + .01f), 0f, .26f, .02f, .22f, 0f);
            b.BoxMinMax(czerwien, km - 1.6f, km + 1.6f, y + 1.95f, y + 2.0f, kz1, kz1 + .02f);
            W.Akcja("salon_auto_komis", "KOMIS · SKUP AUT", "Auta używane z gwarancją BRAXHORN. Skup aut za gotówkę - wycena na miejscu.", new Vector3(km, y, kz1 + 2.2f) * K);
        }
        BraxChampionsLetters3D.Text(b, biel, czern, "BIURA SPRZEDAŻY", new Vector3(1065f, y + 3.6f, BZ0 + Wall + .01f), 0f, .16f, .02f, .16f, 0f);
        // ---- the sales offices (the board's BIURA SPRZEDAŻY): two glass rooms side by side, the way to the stairs behind
        // them; in each a teak desk on black steel, a monitor, the adviser's leather chair and two for the clients, a rug, a plant
        {
            float ox0 = 1058.4f, oxm = 1064f, ox1 = 1069.6f, oz0 = 265.6f, oz1 = 271.4f, yt = FFL1 - Slab1;
            Przeszklenie(b, false, oz1, ox0, oxm, y, yt, (1060.6f, 1061.8f));
            Przeszklenie(b, false, oz1, oxm, ox1, y, yt, (1066.2f, 1067.4f));
            Przeszklenie(b, false, oz0, ox0, ox1, y, yt, (ox1, ox1));
            foreach (float px in new[] { ox0, oxm, ox1 }) Przeszklenie(b, true, px, oz0, oz1, y, yt, (oz1, oz1));
            foreach (float dx in new[] { (ox0 + oxm) * .5f, (oxm + ox1) * .5f })
            {
                float dz = 268.2f;
                b.BoxMinMax(dywan, dx - 2.2f, dx + 2.2f, y, y + .012f, dz - 1.9f, dz + 2.1f);
                b.BoxMinMax(drewno, dx - 1f, dx + 1f, y + .72f, y + .76f, dz - .45f, dz + .45f);
                foreach (float sx in new[] { -.92f, .92f }) b.BoxMinMax(czern, dx + sx - .04f, dx + sx + .04f, y + .012f, y + .72f, dz - .4f, dz + .4f);
                W.KolizjaMM((dx - 1f) * K, (dx + 1f) * K, y * K, (y + .76f) * K, (dz - .45f) * K, (dz + .45f) * K);
                BraxKatalog.Monitor(kat, new Vector3(dx - .2f, y + .76f, dz - .05f), Vector3.back, 2, 27f);
                BraxKatalog.KeyboardMouse(kat, new Vector3(dx - .2f, y + .76f, dz - .28f), Vector3.back);
                if (Model(R.RoslinaMala, "biuro sprzedaży: roślina", dx + .75f, y + .76f, dz + .15f, 0f, false)) Roslin++;
                Model(R.Krzeslo, "biuro sprzedaży: krzesło doradcy", dx - .2f, y + .012f, dz - 1.05f, 0f, false);        // the adviser, facing the hall
                foreach (float sx in new[] { -.5f, .5f }) Model(R.Krzeslo, "biuro sprzedaży: krzesło klienta", dx + sx, y + .012f, dz + 1.05f, 180f, false);
                Donica(b, dx + 2.3f, y, oz0 + .5f, .6f, .6f, .5f);
            }
        }
        // ---- the configurator: a 6 x 2.6 m screen on the south wall, a standing table before it
        float kx = 1080f;
        for (int i = 0; i < 3; i++) BraxKatalog.Tv(kat, new Vector3(kx + (i - 1) * 2.2f, y + 2.2f, BZ0 + Wall + .005f), Vector3.forward, 98f, 1 + i, false, "SALON AUTO | konfigurator: ekran " + (i + 1), ObrazKonfiguratora(i));
        b.BoxMinMax(czerwien, kx - 3.4f, kx + 3.4f, y + 3.02f, y + 3.07f, BZ0 + Wall, BZ0 + Wall + .02f);
        BraxChampionsLetters3D.Text(b, biel, czern, "KONFIGURATOR", new Vector3(kx, y + 3.75f, BZ0 + Wall + .01f), 0f, .18f, .02f, .16f, 4f);
        KB(b, marmurCzarny, kx - .9f, kx + .9f, y, y + 1f, 266.2f, 266.8f);
        b.BoxMinMax(marmur, kx - 1f, kx + 1f, y + 1f, y + 1.04f, 266.1f, 266.9f);
        BraxKatalog.Laptop(kat, new Vector3(kx, y + 1.04f, 266.5f), Vector3.forward, 1);
        foreach (float sx in new[] { -.55f, .55f }) Model(R.Hoker, "konfigurator: hoker", kx + sx, y, 267.5f, 180f, false);
        // the tuning zone's red tool cabinets by the south wall (steel top, drawer pulls), a tool chest on them
        KB(b, czerwien, 1084f, 1087.6f, y, y + .95f, BZ0 + Wall + .05f, BZ0 + Wall + .6f);
        b.BoxMinMax(stal, 1083.95f, 1087.65f, y + .95f, y + .98f, BZ0 + Wall + .03f, BZ0 + Wall + .62f);
        for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++)
            b.BoxMinMax(stal, 1084.15f + k * 1.2f, 1085.05f + k * 1.2f, y + .14f + i * .2f, y + .16f + i * .2f, BZ0 + Wall + .6f, BZ0 + Wall + .615f);
        Model(R.SkrzynkaNarzedzi, "strefa tuningu: skrzynka narzędziowa", 1085.8f, y + .98f, BZ0 + Wall + .32f, 0f, false);
        b.BoxMinMax(czerwien, 1083.6f, 1099.6f, y + 4.3f, y + 4.36f, BZ0 + Wall, BZ0 + Wall + .02f);                    // the zone's red line on the wall
        W.Akcja("salon_auto_konfigurator", "KONFIGURATOR", "Wybierz kolor, felgi i skórę - doradca przygotuje ofertę.", new Vector3(kx, y, 267.6f) * K);
        // ---- the lounge (north-west, by the glass and the side entrance): a rug, two black leather sofas, two cognac
        // armchairs, a marble coffee table; a big plant pot
        float lx = 1045.5f, lz = 296f;
        b.BoxMinMax(dywan, lx - 3f, lx + 3f, y, y + .012f, lz - 2.4f, lz + 2.4f);
        Model(R.Sofa, "salonik: sofa", lx, y + .012f, lz - 1.65f, 0f);                                   // facing the table
        Model(R.Sofa, "salonik: sofa", lx, y + .012f, lz + 1.65f, 180f);
        Model(R.Fotel, "salonik: fotel", lx - 2.25f, y + .012f, lz, 90f); Model(R.Fotel, "salonik: fotel", lx + 2.25f, y + .012f, lz, -90f);
        Model(R.Stolik, "salonik: stolik", lx, y + .012f, lz, 90f);
        Donica(b, BX0 + Wall + .6f, y, BZ1 - .9f, .7f, .7f, .75f, 2); Donica(b, lx + 4.2f, y, BZ1 - .9f, .7f, .7f, .6f, 1);
        // ---- the clients' café (the board's STREFA KLIENTA / KAWIARNIA, the hall's north-west middle): a black marble bar
        // with a marble top, four stools on the glass side, pendant lamps over it; two low tables with cognac lounge chairs
        {
            float cx = 1058f, cz = 297.8f;
            KB(b, marmurCzarny, cx - 2.1f, cx + 2.1f, y, y + 1.05f, cz - .3f, cz + .3f);
            b.BoxMinMax(marmur, cx - 2.2f, cx + 2.2f, y + 1.05f, y + 1.1f, cz - .4f, cz + .4f);
            b.BoxMinMax(czerwien, cx - 2.1f, cx + 2.1f, y + .1f, y + .13f, cz + .3f, cz + .315f);
            for (int i = 0; i < 4; i++) Model(R.Hoker, "kawiarnia: hoker", cx - 1.5f + i * 1f, y, cz + .85f, 180f, false);
            foreach (float sx in new[] { -1.1f, 1.1f }) Model(R.LampaWiszaca, "kawiarnia: lampa", cx + sx, FFL1 - Slab1, cz, 0f, false, 1f, true);
            BraxChampionsLetters3D.Text(b, biel, czern, "KAWIARNIA", new Vector3(cx, y + .6f, cz + .31f), 0f, .16f, .02f, .3f, 0f);
            W.Akcja("salon_auto_kawiarnia", "KAWIARNIA SALONU", "Kawa dla klientów salonu - zapraszamy.", new Vector3(cx, y, cz + 1.7f) * K);
            foreach (var (tx, tz) in new[] { (1053.2f, 291.2f), (1061.2f, 290.6f) })
            {
                Model(R.StolikOkragly, "kawiarnia: stolik", tx, y, tz, 0f);
                Model(R.FotelKoniak, "kawiarnia: fotel", tx - 1.45f, y, tz, 90f); Model(R.FotelKoniak, "kawiarnia: fotel", tx + 1.45f, y, tz, -90f);
            }
        }
        // by the east glass, looking at the Porsche: two cognac lounge chairs and a side table
        Model(R.FotelKoniak, "hala: fotel", 1099.6f, y, 276.2f, -90f); Model(R.FotelKoniak, "hala: fotel", 1099.6f, y, 278.4f, -90f);
        Model(R.StolikBoczny, "hala: stolik", 1099.8f, y, 277.3f, 0f);
        // ---- the turntable in the atrium: a black polished disc 6.6 m, a steel rim, in a 12 cm step of black marble
        Obrotnica(b);
        // ---- the wheel wall (south wall by the configurator): eight wheels on steel brackets, two rows - tyre, rim, its spokes
        for (int i = 0; i < 8; i++)
        {
            float wx = 1088.6f + (i % 4) * 2.6f, wy = y + (i < 4 ? 1.1f : 2.6f), wzc = BZ0 + Wall + .25f;
            Kolo(b, new Vector3(wx, wy, wzc), i);
            b.BoxMinMax(stal, wx - .05f, wx + .05f, wy - .05f, wy + .05f, BZ0 + Wall, wzc - .12f);                     // the bracket
        }
        BraxChampionsLetters3D.Text(b, biel, czern, "STREFA TUNINGU", new Vector3(1092.5f, y + 3.6f, BZ0 + Wall + .01f), 0f, .2f, .02f, .16f, 8f);
        // ---- two palms in the atrium, in black planters (the atrium is 9.5 m high)
        foreach (var (px, pz) in new[] { (1099.6f, 299.6f), (1077.4f, 299.4f) })
        {
            KB(b, fascia, px - .8f, px + .8f, y, y + .9f, pz - .8f, pz + .8f);
            b.BoxMinMax(sciolka, px - .72f, px + .72f, y + .9f, y + .905f, pz - .72f, pz + .72f);
            Palmy.Add(new Vector3(px, y + .905f, pz));
        }
        Oprawy(b);
    }

    // the ceilings' lamps (the board's lines of light on the black ceilings): linear fittings 2.4 m long - a black body, a
    // white lens under it - in rows between the columns' lines, on the ground floor's, the gallery's and the atrium's
    // ceilings. Fittings, not glowing strips (the owner's rule): the light itself is the warm points of Swiatla.
    public static int Opraw;
    static void Oprawy(BraxChampionsMeshBatch b)
    {
        float y0 = FFL1 - Slab1, y1 = Roof - SlabR, yA = RoofA - SlabR; const float pol = 1.2f;
        Opraw = 0;
        for (int k = 0; k < 25; k += 2)
        {
            float x = BX0 + ModN * (k + .5f);
            for (float z = BZ0 + 2f; z < BZ1 - 1.4f; z += 3.6f)
            {
                bool atrium = x > AX0 && z - pol > AZ0;
                if (x > AX0 && !atrium && z + pol > AZ0) continue;                                       // across the atrium's edge
                bool otwor = (x > LiftX0 - .2f && x < LiftX1 + .2f && z - pol < LiftZ1 + .2f) || (x > StairHoleX0 - .2f && x < StairX1 + .2f && z - pol < StairHoleZ1 + .2f);
                foreach (float yc in atrium ? new[] { yA } : otwor ? new[] { y1 } : new[] { y0, y1 })
                {
                    b.BoxMinMax(czern, x - .055f, x + .055f, yc - .07f, yc, z - pol, z + pol);
                    b.BoxMinMax(biel, x - .04f, x + .04f, yc - .085f, yc - .07f, z - pol + .03f, z + pol - .03f);
                    Opraw++;
                }
            }
        }
    }

    // the west side's glazed north end (the lounge behind it, the gallery over it): mullions every 2.5 m, the side door
    static void SzkloZachod(BraxChampionsMeshBatch b)
    {
        float c = BX0, ycR = Roof - SlabR, yb0 = FFL1 - Slab1 - .1f, yb1 = FFL1 + .25f;
        int n = Mathf.RoundToInt((BZ1 - WestGlassZ0) / ModE);
        for (int i = 0; i <= n; i++)
        {
            float u = WestGlassZ0 + i * ModE;
            b.BoxMinMax(czern, c - .02f, c + .25f, FFL0, ycR, u - .04f, u + .04f);
        }
        for (int i = 0; i < n; i++)
        {
            float u0 = WestGlassZ0 + i * ModE + .04f, u1 = WestGlassZ0 + (i + 1) * ModE - .04f, um = (u0 + u1) * .5f;
            bool drzwi = um > SideZ0 && um < SideZ1;
            if (drzwi)
            {
                b.BoxMinMax(czern, c - .02f, c + .2f, FFL0 + SideH, FFL0 + SideH + .1f, u0, u1);
                b.BoxMinMax(szklo, c - .02f, c + .02f, FFL0 + SideH + .1f, yb0, u0, u1);
                b.BoxMinMax(szklo, c + .11f, c + .14f, FFL0, FFL0 + SideH, u0 - .6f, u0 + .1f);                       // the leaves slid open
                b.BoxMinMax(szklo, c + .11f, c + .14f, FFL0, FFL0 + SideH, u1 - .1f, u1 + .6f);
                W.KolizjaMM((c - .05f) * K, (c + .05f) * K, (FFL0 + SideH) * K, ycR * K, u0 * K, u1 * K);
            }
            else
            {
                b.BoxMinMax(szklo, c - .02f, c + .02f, FFL0, yb0, u0, u1);
                W.KolizjaMM((c - .05f) * K, (c + .05f) * K, FFL0 * K, ycR * K, u0 * K, u1 * K);
            }
            b.BoxMinMax(szklo, c - .02f, c + .02f, yb1, ycR, u0, u1);
        }
        // the slab's band (black, both sides), the slab's own edge to the glass, the roof slab's edge outside
        b.BoxMinMax(fascia, c - .06f, c - .02f, yb0, yb1, WestGlassZ0, BZ1);
        b.BoxMinMax(fascia, c + .02f, c + .25f, yb0, yb1, WestGlassZ0, BZ1);
        KB(b, sufit, c + .25f, c + Wall, FFL1 - Slab1, FFL1, WestGlassZ0, BZ1);
        b.BoxMinMax(fascia, c - .06f, c + .02f, ycR, Roof, WestGlassZ0, BZ1);
    }

    // a glass partition (black frames every 1.5 m) along z (at x = c) or along x (at z = c), a door gap (open)
    static void Przeszklenie(BraxChampionsMeshBatch b, bool wzdluzZ, float c, float a, float e, float y0, float y1, (float d0, float d1) drzwi)
    {
        void Bx(Material m, float u0, float u1, float v0, float v1, float yy0, float yy1)
        { if (wzdluzZ) b.BoxMinMax(m, c + v0, c + v1, yy0, yy1, u0, u1); else b.BoxMinMax(m, u0, u1, yy0, yy1, c + v0, c + v1); }
        void Kol(float u0, float u1, float yy0, float yy1)
        { if (wzdluzZ) W.KolizjaMM((c - .05f) * K, (c + .05f) * K, yy0 * K, yy1 * K, u0 * K, u1 * K); else W.KolizjaMM(u0 * K, u1 * K, yy0 * K, yy1 * K, (c - .05f) * K, (c + .05f) * K); }
        float dh = 2.4f;
        foreach (var (u0, u1) in new[] { (a, drzwi.d0), (drzwi.d1, e) })
        {
            if (u1 - u0 < .05f) continue;
            int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.5f)); float m = (u1 - u0) / n;
            for (int i = 0; i <= n; i++) Bx(czern, u0 + i * m - .03f, u0 + i * m + .03f, -.04f, .04f, y0, y1);
            Bx(szklo, u0, u1, -.012f, .012f, y0, y1);
            Kol(u0, u1, y0, y1);
        }
        if (drzwi.d1 - drzwi.d0 > .05f)
        {
            Bx(czern, drzwi.d0, drzwi.d1, -.04f, .04f, y0 + dh, y0 + dh + .06f);
            Bx(szklo, drzwi.d0, drzwi.d1, -.012f, .012f, y0 + dh + .06f, y1);
            Kol(drzwi.d0, drzwi.d1, y0 + dh, y1);
        }
        Bx(czern, a, e, -.05f, .05f, y1 - .06f, y1);
    }

    // the open-riser stairs: two black steel stringers, 29 risers of 18 cm, the treads the floor's stone (5 cm) on steel
    static void Schody(BraxChampionsMeshBatch b)
    {
        for (int i = 0; i < Risers - 1; i++)
        {
            float x0 = StairX0 + i * Tread, x1 = x0 + Tread + .03f, yt = FFL0 + (i + 1) * Rise;
            b.BoxMinMax(posadzka, x0, x1, yt - .05f, yt, StairZ0 + .05f, StairZ1 - .05f);
            b.BoxMinMax(czern, x0 + .02f, x1 - .02f, yt - .07f, yt - .05f, StairZ0 + .08f, StairZ1 - .08f);
        }
        // the stringers: sloped plates from the floor to the slab's edge
        foreach (float sz in new[] { StairZ0, StairZ1 - .03f })
        {
            var a0 = new Vector3(StairX0 - .1f, FFL0, sz); var a1 = new Vector3(StairX1, FFL1, sz);
            float h = .32f;
            var n = new Vector3(0f, 0f, .03f);
            b.Quad(czern, a0, a1, a1 - new Vector3(0f, h, 0f), a0 + new Vector3(.28f, -.0f, 0f));
            b.Quad(czern, a0 + n, a0 + new Vector3(.28f, 0f, 0f) + n, a1 - new Vector3(0f, h, 0f) + n, a1 + n);
            b.Quad(czern, a0, a0 + n, a1 + n, a1);
        }
        // the walking slope (one sloped collider) and the handrail on the open side (glass to 1.0 m over the nosings, a steel rail)
        W.Rampa(new Vector3(StairX1, FFL1, (StairZ0 + StairZ1) * .5f) * K, new Vector3(StairX0, FFL0, (StairZ0 + StairZ1) * .5f) * K, (StairZ1 - StairZ0) * K);
        float zr = StairZ1 + .02f;
        for (int i = 0; i < Risers - 1; i += 3)
        {
            float x0 = StairX0 + i * Tread, x1 = Mathf.Min(StairX1, x0 + 3 * Tread), y0 = FFL0 + (i + 1) * Rise;
            b.BoxMinMax(szklo, x0, x1, y0, y0 + 1f, zr - .01f, zr + .01f);
        }
        b.Tube(stal, new Vector3(StairX0, FFL0 + 1.1f, zr), new Vector3(StairX1, FFL1 + 1.0f, zr), .025f, 8);
        W.Kolizja(new Vector3((StairX0 + StairX1) * .5f, (FFL0 + FFL1) * .5f + .6f, zr) * K, new Vector3(StairX1 - StairX0, .9f, .06f) * K,
                  Quaternion.Euler(0f, 0f, Mathf.Atan2(FFL1 - FFL0, StairX1 - StairX0) * Mathf.Rad2Deg));
    }

    static void Obrotnica(BraxChampionsMeshBatch b)
    {
        float y = FFL0;
        // the ring round the disc (static): black marble 12 cm, a steel edge on the disc's line
        b.Lathe(marmurCzarny, new Vector3(TurnX, y, TurnZ), new[] { new Vector2(TurnR + .02f, 0f), new Vector2(TurnR + .9f, 0f), new Vector2(TurnR + .9f, TurnH), new Vector2(TurnR + .02f, TurnH) }, 48);
        b.Lathe(stal, new Vector3(TurnX, y, TurnZ), new[] { new Vector2(TurnR + .02f, TurnH), new Vector2(TurnR + .06f, TurnH), new Vector2(TurnR + .06f, TurnH + .01f), new Vector2(TurnR + .02f, TurnH + .01f) }, 48);
        W.Kolizja(new Vector3(TurnX, y + TurnH * .5f, TurnZ) * K, new Vector3((TurnR + .9f) * 1.75f, TurnH, (TurnR + .9f) * 1.75f) * K, Quaternion.identity);
    }

    // ================================================================ the gallery (first floor)
    static void Pietro(BraxChampionsMeshBatch b)
    {
        float y = FFL1;
        // the balustrades: glass 1.1 m with a steel handrail round the atrium, the stairwell and the lift; a gate at the lift
        Balustrada(b, AX0, BX1 - .3f, AZ0, AZ0, y);                                      // the atrium's south edge
        Balustrada(b, AX0, AX0, AZ0, BZ1 - .3f, y);                                      // its west edge
        Balustrada(b, StairHoleX0, StairX1, StairHoleZ1, StairHoleZ1, y);                // the stairwell (its open side the stair's top)
        Balustrada(b, StairHoleX0, StairHoleX0, BZ0 + Wall, StairHoleZ1, y);
        Balustrada(b, LiftX0, LiftX0, BZ0 + Wall, LiftZ1, y);
        Balustrada(b, LiftX1, LiftX1, BZ0 + Wall, LiftZ1, y);
        // the lift's gate (closed: the platform is down)
        b.BoxMinMax(stal, LiftX0, LiftX1, y, y + 1.1f, LiftZ1 - .03f, LiftZ1 + .03f);
        for (float x = LiftX0 + .2f; x < LiftX1; x += .2f) b.BoxMinMax(czern, x - .01f, x + .01f, y + .05f, y + 1.05f, LiftZ1 - .02f, LiftZ1 + .02f);
        W.KolizjaMM(LiftX0 * K, LiftX1 * K, y * K, (y + 1.1f) * K, (LiftZ1 - .05f) * K, (LiftZ1 + .05f) * K);
        // ---- the atelier: the client's table (teak, 3.2 x 1.4 m), six chairs, the samples on it (leather, carbon, wheels)
        float tx = 1048f, tz = 274f;
        b.BoxMinMax(drewno, tx - 1.6f, tx + 1.6f, y + .72f, y + .77f, tz - .7f, tz + .7f);
        foreach (float sx in new[] { -1.4f, 1.4f }) b.BoxMinMax(czern, tx + sx - .05f, tx + sx + .05f, y, y + .72f, tz - .6f, tz + .6f);
        W.KolizjaMM((tx - 1.6f) * K, (tx + 1.6f) * K, y * K, (y + .77f) * K, (tz - .7f) * K, (tz + .7f) * K);
        foreach (float sx in new[] { -1f, 0f, 1f }) { Model(R.Krzeslo, "atelier: krzesło", tx + sx, y, tz - 1.15f, 0f, false); Model(R.Krzeslo, "atelier: krzesło", tx + sx, y, tz + 1.15f, 180f, false); }
        b.BoxMinMax(dywan, tx - 2.6f, tx + 2.6f, y, y + .012f, tz - 2f, tz + 2f);
        Model(R.Kredens, "atelier: kredens", tx, y, BZ0 + Wall + .32f, 0f);
        foreach (float sx in new[] { -1.9f, 1.9f }) Model(R.LampaWiszaca, "atelier: lampa", tx + sx * .5f, Roof - SlabR, tz, 0f, false, 1f, true);
        Material[] probki = { skora, dywan, marmurCzarny, drewno, czerwien, stal };
        for (int i = 0; i < probki.Length; i++) b.BoxMinMax(probki[i], tx - 1.2f + i * .45f, tx - .9f + i * .45f, y + .77f, y + .79f, tz - .15f, tz + .15f);
        b.Cylinder(guma, new Vector3(tx + 1.2f, y + .77f, tz + .3f), .23f, .09f, 20);                           // a wheel's tyre sample
        b.Cylinder(stal, new Vector3(tx + 1.2f, y + .86f, tz + .3f), .16f, .01f, 20);
        BraxChampionsLetters3D.Text(b, biel, czern, "ATELIER", new Vector3(tx, y + 2.8f, BZ0 + Wall + .01f), 0f, .3f, .03f, .16f, 5f);
        W.Akcja("salon_auto_atelier", "ATELIER BRAXHORN", "Skóra, karbon, felgi, kolor - personalizacja auta przy stole z doradcą.", new Vector3(tx, y, tz - 2f) * K);
        // ---- the lounge by the west glass (the view over the car park): two sofas facing the glass, a low table before each
        foreach (float sz in new[] { 290.5f, 297.5f })
        {
            b.BoxMinMax(dywan, 1041.2f, 1046f, y, y + .012f, sz - 1.7f, sz + 1.7f);
            Model(R.Sofa, "piętro: sofa z widokiem", 1044.6f, y + .012f, sz, -90f);
            Model(R.Stolik, "piętro: stolik", 1042.6f, y + .012f, sz, 0f);
        }
        Donica(b, BX0 + Wall + .6f, y, 294f, .7f, .7f, .6f, 1);
        // ---- along the north glass (over the street): the finance and leasing advisers' four desks - teak on black steel, a
        // monitor, the adviser's chair and one for the client, a rug under each pair, plants between
        for (int i = 0; i < 4; i++)
        {
            float dx = 1052.5f + i * 5.2f, dz = 297.6f;
            if (i % 2 == 0) b.BoxMinMax(dywan, dx - 1.6f, dx + 6.8f, y, y + .012f, dz - 2.2f, dz + 2f);
            b.BoxMinMax(drewno, dx - .9f, dx + .9f, y + .72f, y + .76f, dz - .4f, dz + .4f);
            foreach (float sx in new[] { -.82f, .82f }) b.BoxMinMax(czern, dx + sx - .04f, dx + sx + .04f, y + .012f, y + .72f, dz - .35f, dz + .35f);
            W.KolizjaMM((dx - .9f) * K, (dx + .9f) * K, y * K, (y + .76f) * K, (dz - .4f) * K, (dz + .4f) * K);
            BraxKatalog.Monitor(kat, new Vector3(dx + .2f, y + .76f, dz + .08f), Vector3.forward, i, 24f);
            BraxKatalog.KeyboardMouse(kat, new Vector3(dx + .2f, y + .76f, dz + .26f), Vector3.forward);
            Model(R.Krzeslo, "piętro: krzesło doradcy", dx + .2f, y + .012f, dz + 1f, 180f, false);
            Model(R.Krzeslo, "piętro: krzesło klienta", dx - .1f, y + .012f, dz - 1f, 0f, false);
            if (i < 3) Donica(b, dx + 2.6f, y, dz + 1.6f, .6f, .6f, .5f);
        }
        BraxChampionsLetters3D.Text(b, biel, czern, "FINANSOWANIE / LEASING", new Vector3(1060.3f, y + .34f, 295.38f), 180f, .14f, .02f, .3f, 0f);
        b.BoxMinMax(marmurCzarny, 1057.2f, 1063.4f, y, y + .7f, 295.4f, 295.6f);                              // the zone's low sign wall
        W.KolizjaMM(1057.2f * K, 1063.4f * K, y * K, (y + .7f) * K, 295.4f * K, 295.6f * K);
        // ---- the director's office (glass, between the lift and the stairwell): a desk, his chair, two for the clients
        Przeszklenie(b, false, 268.5f, LiftX1 + .3f, StairHoleX0 - .3f, y, Roof - SlabR, (1061f, 1062.6f));
        Przeszklenie(b, true, LiftX1 + .3f, BZ0 + Wall, 268.5f, y, Roof - SlabR, (268.5f, 268.5f));   // no door
        Przeszklenie(b, true, StairHoleX0 - .3f, BZ0 + Wall, 268.5f, y, Roof - SlabR, (268.5f, 268.5f));
        float ox = 1062.2f, oz = 264.6f;
        b.BoxMinMax(drewno, ox - 1.1f, ox + 1.1f, y + .72f, y + .77f, oz - .5f, oz + .5f);
        b.BoxMinMax(czern, ox - 1.05f, ox + 1.05f, y, y + .72f, oz - .45f, oz - .4f);
        W.KolizjaMM((ox - 1.1f) * K, (ox + 1.1f) * K, y * K, (y + .77f) * K, (oz - .5f) * K, (oz + .5f) * K);
        Model(R.Krzeslo, "dyrekcja: krzesło", ox, y, oz - 1f, 0f, false);
        foreach (float sx in new[] { -.6f, .6f }) Model(R.Krzeslo, "dyrekcja: krzesło gościa", ox + sx, y, oz + 1.1f, 180f, false);
        BraxKatalog.Monitor(kat, new Vector3(ox - .4f, y + .77f, oz - .05f), Vector3.back, 0, 27f);
        BraxKatalog.KeyboardMouse(kat, new Vector3(ox - .4f, y + .77f, oz - .28f), Vector3.back);
        Model(R.Komoda, "dyrekcja: komoda", LiftX1 + 1.1f, y, BZ0 + Wall + .3f, 0f);
        Donica(b, StairHoleX0 - .85f, y, BZ0 + Wall + .5f, .6f, .6f, .6f, 1);
        BraxChampionsLetters3D.Text(b, biel, czern, "DYREKCJA", new Vector3(1062.2f, y + 3.2f, 268.5f + .05f), 0f, .2f, .02f, .16f, 3f);
        // ---- the BRAXHORN CLUB over the atrium: the bar along the south wall, four stools; two sofas facing the atrium
        float bx0 = 1081f, bx1 = 1095f, bz = BZ0 + Wall;
        b.BoxMinMax(marmurCzarny, bx0, bx1, y, y + 1.05f, bz + .7f, bz + 1.3f);
        b.BoxMinMax(marmur, bx0 - .1f, bx1 + .1f, y + 1.05f, y + 1.1f, bz + .62f, bz + 1.38f);
        W.KolizjaMM(bx0 * K, bx1 * K, y * K, (y + 1.1f) * K, (bz + .62f) * K, (bz + 1.38f) * K);
        b.BoxMinMax(drewno, bx0, bx1, y + 1.2f, y + 3.6f, bz, bz + .3f);                                         // the back bar's teak wall
        for (int i = 0; i < 3; i++) b.BoxMinMax(stal, bx0 + .3f, bx1 - .3f, y + 1.6f + i * .55f, y + 1.63f + i * .55f, bz + .3f, bz + .55f);
        BraxChampionsLetters3D.Text(b, biel, czern, "SALON VIP", new Vector3((bx0 + bx1) * .5f, y + 3.75f, bz + .01f), 0f, .32f, .03f, .14f, bx1 - bx0 - 1f);
        // the bottles on the back bar's three shelves, glasses on the counter (audit 30.11: the shelves were empty)
        Material[] szkla = { butelkaZielona, butelkaBursztyn, butelkaBiala, butelkaBursztyn, butelkaZielona, butelkaBiala };
        for (int rzad = 0; rzad < 3; rzad++)
        {
            int nb = 0;
            for (float x = bx0 + .55f; x < bx1 - .5f; x += nb % 5 == 4 ? .62f : .2f)
            {
                float hb = .26f + .05f * ((nb + rzad) % 3), rb = .036f + .004f * (nb % 2);
                b.Lathe(szkla[(nb + rzad * 2) % szkla.Length], new Vector3(x, y + 1.63f + rzad * .55f, bz + .42f + (nb % 2) * .04f),
                        new[] { new Vector2(rb, 0f), new Vector2(rb, hb * .62f), new Vector2(.014f, hb * .8f), new Vector2(.014f, hb), new Vector2(0f, hb) }, 10);
                b.Cylinder(nb % 3 == 0 ? czerwien : czern, new Vector3(x, y + 1.63f + rzad * .55f + hb, bz + .42f + (nb % 2) * .04f), .016f, .02f, 8);   // the cap
                nb++;
            }
        }
        for (int i = 0; i < 12; i++)
        {
            var gp = new Vector3(bx0 + 1.1f + i * 1.1f, y + 1.1f, bz + .95f + (i % 2) * .12f);
            b.Lathe(butelkaBiala, gp, new[] { new Vector2(.03f, 0f), new Vector2(.034f, .01f), new Vector2(.006f, .02f), new Vector2(.006f, .09f), new Vector2(.04f, .13f), new Vector2(.036f, .2f) }, 10, Quaternion.identity, true, false);
        }
        b.BoxMinMax(czerwien, bx0, bx1, y + .1f, y + .13f, bz + 1.3f, bz + 1.315f);                              // the bar's red line
        b.BoxMinMax(czerwien, bx0, bx1, y + 3.6f, y + 3.65f, bz + .3f, bz + .32f);
        for (int i = 0; i < 5; i++) Model(R.Hoker, "salon VIP: hoker", bx0 + 1.5f + i * 2.75f, y, bz + 1.85f, 180f, false);
        foreach (float px in new[] { bx0 + 3.5f, bx1 - 3.5f }) Model(R.LampaWiszaca, "salon VIP: lampa nad barem", px, Roof - SlabR, bz + 1f, 0f, false, 1f, true);
        foreach (float sx in new[] { 1083f, 1093f })
        {
            b.BoxMinMax(dywan, sx - 2.6f, sx + 2.6f, y, y + .012f, 276.4f, 281.2f);                          // the rug
            Model(R.Sofa, "salon VIP: sofa", sx, y + .012f, 277.4f, 0f);                                     // facing the atrium
            Model(R.Fotel, "salon VIP: fotel", sx - 2f, y + .012f, 279.6f, 90f); Model(R.Fotel, "salon VIP: fotel", sx + 2f, y + .012f, 279.6f, -90f);
            Model(R.Stolik, "salon VIP: stolik", sx, y + .012f, 279.5f, 90f);
        }
        // a 98" screen on a black marble wall at the lounge's west end, between it and the stairs' landing (the board's VIP
        // screen); plants at the glass corners
        b.BoxMinMax(marmurCzarny, 1075.9f, 1076.2f, y, y + 2.6f, 276.3f, 279.7f);
        W.KolizjaMM(1075.9f * K, 1076.2f * K, y * K, (y + 2.6f) * K, 276.3f * K, 279.7f * K);
        b.BoxMinMax(czerwien, 1075.88f, 1076.22f, y + 2.6f, y + 2.65f, 276.3f, 279.7f);
        BraxKatalog.Tv(kat, new Vector3(1076.205f, y + 1.45f, 278f), Vector3.right, 98f, 1, false, "SALON AUTO | salon VIP: ekran", ObrazKonfiguratora(0));
        Donica(b, BX1 - .8f, y, AZ0 - .8f, .7f, .7f, .6f, 1); Donica(b, 1076.05f, y, 275.6f, .6f, .6f, .6f); Donica(b, BX1 - .8f, y, BZ0 + Wall + .6f, .7f, .7f, .75f, 2);
    }

    // a glass balustrade 1.1 m along a line (x0,z0)-(x1,z1) on the slab at y, a steel handrail, its collider
    static void Balustrada(BraxChampionsMeshBatch b, float x0, float x1, float z0, float z1, float y)
    {
        bool wzdluzX = Mathf.Abs(z1 - z0) < .01f;
        if (wzdluzX)
        {
            b.BoxMinMax(szklo, x0, x1, y + .05f, y + 1.05f, z0 - .01f, z0 + .01f);
            b.BoxMinMax(stal, x0, x1, y, y + .05f, z0 - .03f, z0 + .03f);
            b.BoxMinMax(stal, x0, x1, y + 1.05f, y + 1.1f, z0 - .03f, z0 + .03f);
            W.KolizjaMM(x0 * K, x1 * K, y * K, (y + 1.1f) * K, (z0 - .05f) * K, (z0 + .05f) * K);
        }
        else
        {
            b.BoxMinMax(szklo, x0 - .01f, x0 + .01f, y + .05f, y + 1.05f, z0, z1);
            b.BoxMinMax(stal, x0 - .03f, x0 + .03f, y, y + .05f, z0, z1);
            b.BoxMinMax(stal, x0 - .03f, x0 + .03f, y + 1.05f, y + 1.1f, z0, z1);
            W.KolizjaMM((x0 - .05f) * K, (x0 + .05f) * K, y * K, (y + 1.1f) * K, z0 * K, z1 * K);
        }
    }

    // ================================================================ the names on the fascia
    static void Szyldy(BraxChampionsMeshBatch b)
    {
        // on the black upper wall (the board): BRAXHORN in white 1.5 m capitals, AUTO PREMIUM under it between two red bars -
        // over the entrance on the front (north), in the side's middle on the east
        float y1 = Roof - SlabR + 1.75f, y2 = Roof - SlabR + .62f, p = FasciaP;
        float wA = BraxChampionsLetters3D.Width("AUTO PREMIUM", .58f, .22f);
        float xb = (DoorX0 + DoorX1) * .5f, zc = (BZ0 + BZ1) * .5f;
        BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3(xb, y1, BZ1 + p), 0f, 1.5f, .1f, .1f, 0f);
        BraxChampionsLetters3D.Text(b, biel, czern, "AUTO PREMIUM", new Vector3(xb, y2, BZ1 + p), 0f, .58f, .06f, .22f, 0f);
        BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3(BX1 + p, y1, zc), 90f, 1.5f, .1f, .1f, 0f);
        BraxChampionsLetters3D.Text(b, biel, czern, "AUTO PREMIUM", new Vector3(BX1 + p, y2, zc), 90f, .58f, .06f, .22f, 0f);
        foreach (float sg in new[] { -1f, 1f })
        {
            float d = wA * .5f + 1.5f;
            b.BoxMinMax(czerwien, xb + sg * d - .9f, xb + sg * d + .9f, y2 + .22f, y2 + .34f, BZ1 + p, BZ1 + p + .04f);
            b.BoxMinMax(czerwien, BX1 + p, BX1 + p + .04f, y2 + .22f, y2 + .34f, zc + sg * d - .9f, zc + sg * d + .9f);
        }
    }

    // ================================================================ the cars, the palms, the lights
    static string Plik(Auto a) => a.plik == "car_rev" ? BraxChampionsCarBuilder.OwnerCar : BraxChampionsKolekcjaAut.Folder + a.plik + ".glb";

    static bool Postaw(Transform g, Auto a)
    {
        float y = a.pietro ? FFL1 : a.obrotnica ? FFL0 + TurnH : FFL0;
        Ekspozycja.Add((a.plik, new Vector3(a.x, y, a.z), a.yaw, a.dlugosc));
        string path = Plik(a);
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
        if (!source) throw new InvalidOperationException("the collection GLB is not imported: " + path);
        // the turntable's disc turns with the car on it (BraxChampionsObrot: only while the camera is near, never static-batched)
        Transform rodzic = g;
        if (a.obrotnica)
        {
            var obr = new GameObject("SALON AUTO | obrotnica (kręci się)").transform;
            obr.SetParent(g, false); obr.position = new Vector3(TurnX, FFL0, TurnZ) * K;
            var db = new BraxChampionsMeshBatch();
            db.Cylinder(marmurCzarny, new Vector3(0f, 0f, 0f), TurnR, TurnH, 48, true);                 // polished black stone
            db.Cylinder(stal, new Vector3(0f, 0f, 0f), TurnR + .02f, TurnH - .01f, 48, false);              // its steel edge
            for (int i = 0; i < 12; i++)
            {
                float ang = i * Mathf.PI / 6f;
                db.Box(stal, new Vector3(Mathf.Cos(ang) * (TurnR - .25f), TurnH + .002f, Mathf.Sin(ang) * (TurnR - .25f)), new Vector3(.3f, .004f, .02f), Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f));
            }
            db.Build(obr, "SALON AUTO | obrotnica tarcza", Folder, true, K);
            var spin = obr.gameObject.AddComponent<BraxChampionsObrot>(); spin.os = Vector3.up; spin.stopniNaSekunde = 6f; spin.zasieg = 140f;   // a turn a minute
            var rb = obr.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            rodzic = obr;
        }
        var root = new GameObject("SALON AUTO | " + a.nazwa + " | ekspozycja").transform;
        root.SetParent(rodzic, false);
        root.position = new Vector3(a.x, y, a.z) * K;
        root.rotation = Quaternion.Euler(0f, a.yaw, 0f);
        var copy = UnityEngine.Object.Instantiate(source, root, false);
        copy.name = "ORIGINAL " + a.plik + " GLB from the estate collection, unchanged mesh + per-car PBR instance";
        copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity;
        BraxChampionsCarBuilder.ApplyCarPbr(copy);
        Physics.SyncTransforms();
        BraxChampionsCarBuilder.PlaceWheelsDown(copy, root);
        var bounds = BraxChampionsCarBuilder.BoundsLocal(root);
        if (bounds.size.z <= .01f || bounds.size.x <= .01f) throw new InvalidOperationException("invalid length/width");
        copy.transform.localScale *= a.dlugosc * K / bounds.size.z;                       // its real length x K
        Physics.SyncTransforms();
        bounds = BraxChampionsCarBuilder.BoundsLocal(root);
        copy.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);   // the wheels on the floor
        Physics.SyncTransforms();
        bounds = BraxChampionsCarBuilder.BoundsLocal(root);
        if (!(bounds.size.z >= 3.8f * K && bounds.size.z <= 5.6f * K && bounds.size.y < bounds.size.z * .45f && bounds.size.x < bounds.size.z * .6f))
            throw new InvalidOperationException("SALON_AUTO_NIE_STOI_NA_KOLACH " + a.nazwa + " length=" + bounds.size.z.ToString("F2") + " height=" + bounds.size.y.ToString("F2"));
        foreach (var c in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var box = root.gameObject.AddComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size;
        W.Akcja("salon_auto_" + a.plik, a.nazwa, a.nazwa + " - " + a.opis, (new Vector3(a.x, y, a.z) + Quaternion.Euler(0f, a.yaw, 0f) * new Vector3(-1.9f, 0f, .4f)) * K);
        return true;
    }

    static int PalmyNaPlacu(Transform g)
    {
        var palm = BraxMiastoAssety.Model("miasto_palmy", "palma");
        if (!palm) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_PALMY: miasto_palmy/palma"); return 0; }
        int n = 0;
        foreach (var s in Palmy)
        {
            var world = s * K;
            var o = BraxChampionsModel.Postaw(g, palm, "SALON AUTO | palma na placu", world, (s.x * 31f + s.z * 7f + 3600f) % 360f, 1f, false, true);
            if (!o) continue;
            o.transform.localScale = Vector3.one;
            // a palm under the atrium's roof: never through it (its crown 0.6 m under the ceiling at most)
            bool wSrodku = s.x > BX0 && s.x < BX1 && s.z > BZ0 && s.z < BZ1;
            if (wSrodku)
            {
                float top = float.MinValue; foreach (var rr in o.GetComponentsInChildren<Renderer>(true)) top = Mathf.Max(top, rr.bounds.max.y);
                float max = (RoofA - SlabR - .6f) * K, h = top - world.y;
                if (top > max && h > .01f) o.transform.localScale = Vector3.one * ((max - world.y) / h);
            }
            BraxMiastoAssety.LodyZWezlow(o, new[] { .25f, .08f, .012f });
            BraxChampionsPalmTrunk.OnSpot(o, world);
            n++;
        }
        return n;
    }

    // a few warm points (no glowing strips): the hall, the atrium over the Revuelto, the handover room, the gallery
    static void Swiatla()
    {
        var cieply = new Color(1f, .93f, .84f);
        var punkty = new List<Vector3>
        {
            new Vector3(1058f, FFL1 - Slab1 - .4f, 290f), new Vector3(1070f, FFL1 - Slab1 - .4f, 272f), new Vector3(1088f, FFL1 - Slab1 - .4f, 271f),
            new Vector3(TurnX, RoofA - SlabR - .6f, TurnZ), new Vector3(1046f, FFL1 - Slab1 - .4f, 271f),
            new Vector3(1052f, Roof - SlabR - .4f, 292f), new Vector3(1088f, Roof - SlabR - .4f, 271f), new Vector3(1048f, Roof - SlabR - .4f, 274f),
        };
        foreach (var p in punkty) { W.Lampa("SALON AUTO | lampa", p * K, 1.3f, 14f * K, cieply); Lampy++; }
    }
}
