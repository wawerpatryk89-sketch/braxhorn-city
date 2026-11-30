using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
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
///   - THE BUILDING (after the owner's board of 30.11 05:31 "BRAXHORN AUTO PREMIUM", black - grey - red): 62 x 40 m, two
///     storeys (the ground 5.4 m floor to floor, the gallery 4.6 m), one black box: glass from the floor to 9.55 m in black
///     mullions (2.48 / 2.5 m) on the street sides, over it a 3.85 m black wall 0.9 m out with BRAXHORN (white, 1.5 m) and
///     AUTO PREMIUM between two red bars, a red line under it all round; the back (south) and the car park side (west) clad
///     in graphite ceramic (Poly Haven Rectangular Facade Tiles). The pylon at the car park's mouth lists the services
///     (SALON AUT, KOMIS, SKUP AUT, SERWIS, TUNING, DETAILING).
///   - INSIDE, ground (the board's plan): the entrance from the north (sliding glass doors under a black canopy) straight
///     into the double-height atrium - the Lamborghini Revuelto turning on its black turntable before the door, the
///     reception behind it before a black marble brand wall; the show cars either side; KOMIS / SKUP AUT in the hall's west
///     part; the sales desks (BIURA SPRZEDAŻY), the configurator and the wheel wall (STREFA TUNINGU) along the back; the car
///     lift and the steel stairs (29 x 18 cm, 28 cm treads) to the gallery; the service bay SERWIS / ODBIÓR AUTA behind glass
///     (a two-post lift, its 6 m gate to the car park); the lounge by the side entrance. Light polished stone floors, white
///     plaster, round white columns on a 12.4 x 13.3 m grid.
///   - INSIDE, the gallery: two cars along the north glass (seen from the street), the client's atelier table, the
///     management's glass office, SALON VIP (the bar and lounge over the atrium); 1.1 m glass balustrades round every void.
/// Six cars of the estate collection (public/assets/cars-src, unchanged GLBs, real length x K, as BraxChampionsKolekcjaAut):
/// on display - not driveable (the A1 car park has the driveable ones); AKCJA at each: its name and what it is.
/// Nothing glows (the owner's rule): the light is the sky through the glass and a few warm points.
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
        new Auto { plik = "car_s4", nazwa = "AUDI S4", dlugosc = 4.72f, x = 1058.6f, z = 281f, yaw = 25f,
                   opis = "Komis: auto używane z gwarancją BRAXHORN." },
        new Auto { plik = "car_dc", nazwa = "DODGE CHALLENGER", dlugosc = 5.0f, x = 1049f, z = 295.5f, yaw = 25f, pietro = true,
                   opis = "V8 HEMI, klasyka muscle car. Piętro salonu." },
        new Auto { plik = "car_mus", nazwa = "FORD MUSTANG GT ROUSH", dlugosc = 4.61f, x = 1063f, z = 295.5f, yaw = 25f, pietro = true,
                   opis = "1996, edycja Jack Roush Stage 3. Piętro salonu." },
    };
    public static readonly List<(string plik, Vector3 p, float yaw, float dlugosc)> Ekspozycja = new List<(string, Vector3, float, float)>();
    public static readonly List<Vector3> Palmy = new List<Vector3>();
    public static int Trojkaty, Kolizje, Samochody, Lampy;

    static Material posadzka, tynk, okladzina, czern, czerwien, podnosnikNiebieski, biel, stal, szklo, marmurCzarny, marmur, skora, koniak, drewno, asfalt, farba,
                    niebieski, granit, kraweznik, trawa, ekran, podnosnik, dach, flagaCzarna, flagaZlota, chodnik;

    static void Materialy()
    {
        posadzka = BraxChampionsFoundation.LibraryMarbleWhite("salon_auto_posadzka", new Color(.95f, .95f, .95f), BraxChampionsFoundation.FloorTiles02Metres);   // light polished stone, 1 m slabs
        tynk = BraxChampionsFoundation.Fotoskan("salon_auto_tynk", "white_stucco_02", 2f, new Color(.93f, .93f, .92f), new Vector3(174, 173, 170));
        okladzina = BraxChampionsFoundation.SourceMaterial("salon_auto_okladzina", "rectangular_facade_tiles", 1.2f, new Color(.62f, .62f, .64f));   // graphite ceramic
        czern = BraxChampionsFoundation.LibraryMetal("salon_auto_czern", new Color(.05f, .05f, .055f));          // black powder-coated aluminium
        czerwien = BraxChampionsHarbour.Surface("salon_auto_czerwien", new Color(.80f, .04f, .05f), .4f, .1f);   // the red accent (lines, marks)
        stal = BraxChampionsFoundation.LibraryMetal("salon_auto_stal", new Color(.72f, .74f, .76f));             // brushed steel
        biel = BraxChampionsHarbour.Surface("salon_auto_biel", new Color(.94f, .94f, .92f), .45f, 0f);           // the white letters
        szklo = BraxChampionsHarbour.Surface("salon_auto_szklo", new Color(.58f, .66f, .70f, .16f), .03f, .1f, null, true);   // clear low-iron glass
        marmurCzarny = BraxChampionsFoundation.LibraryMarble("salon_auto_marmur_czarny", Color.white, 1.2f);
        marmur = BraxChampionsFoundation.SourceMaterial("salon_auto_marmur", "marble_01", 1.5f, Color.white);
        skora = BraxChampionsFoundation.LibraryLeather("salon_auto_skora", Color.white);                          // black leather
        koniak = BraxChampionsFoundation.SourceMaterial("salon_auto_koniak", "brown_leather", .8f, Color.white);
        drewno = BraxChampionsFoundation.SourceMaterial("salon_auto_drewno", "teak_veneer", 1f, Color.white);
        asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("salon_auto_asfalt", "clean_asphalt", 3f, Color.white);
        chodnik = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!chodnik) chodnik = BraxChampionsFoundation.SourceMaterial("salon_auto_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        farba = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("salon_auto_farba", new Color(.95f, .95f, .93f), .6f, 0f));
        niebieski = BraxChampionsHarbour.Nakladka(BraxChampionsHarbour.Surface("salon_auto_niebieski", new Color(.05f, .28f, .66f), .6f, 0f));
        granit = BraxChampionsFoundation.SourceMaterial("salon_auto_granit", "granite_tile_04", 2f, new Color(1.02f, 1f, .98f));
        kraweznik = BraxChampionsFoundation.SourceMaterial("salon_auto_kraweznik", "granite_tile_03", 1f, Color.white);
        trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("salon_auto_trawa", "sparse_grass", 2f, Color.white);
        ekran = BraxChampionsHarbour.Surface("salon_auto_ekran", new Color(.025f, .03f, .035f), .06f, .3f);       // a screen, off: black glass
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
                  " triangles=" + Trojkaty + " colliders=" + Kolizje + " (owner 30.11 01:35 \"salon ... piętrowy\")");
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
        b.Box(okladzina, new Vector3(px, y0 + h * .5f, pz), new Vector3(2.8f, h, .7f), Quaternion.identity);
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
            KB(b, tynk, x0, x1, yc0, FFL1 - .02f, z0, z1);
            b.BoxMinMax(posadzka, x0, x1, FFL1 - .02f, FFL1, z0, z1);
        }
        // the main roof (all but the corner cube): the slab (its underside the ceilings), the plant on it (two air handlers)
        foreach (var (x0, x1, z0, z1) in new[] { (BX0, AX0, BZ0, BZ1), (AX0, BX1, BZ0, AZ0) })
        {
            KB(b, tynk, x0, x1, ycR, Roof - .05f, z0, z1);
            b.BoxMinMax(dach, x0, x1, Roof - .05f, Roof, z0, z1);
        }
        foreach (var (hx, hz) in new[] { (1050f, 268f), (1060f, 268f) })
        {
            b.BoxMinMax(stal, hx - 2f, hx + 2f, Roof, Roof + 1.6f, hz - 1.2f, hz + 1.2f);
            b.BoxMinMax(czern, hx - 1.6f, hx - .6f, Roof + 1.6f, Roof + 1.62f, hz - .5f, hz + .5f);
        }
        // the main fascia: a black band from the gallery's ceiling to 11.3 m, 0.9 m out over the glass on the street sides (its
        // underside a black soffit: the glass in its shade), the parapet's height on the clad sides; a steel coping; it stops
        // at the corner cube
        float p = FasciaP;
        b.BoxMinMax(czern, BX0 - .02f, BX1 + p, ycR, FasciaTop, BZ1, BZ1 + p);                                  // north
        b.BoxMinMax(czern, BX1, BX1 + p, ycR, FasciaTop, BZ0 - .02f, BZ1);                                     // east
        b.BoxMinMax(okladzina, BX0 - .02f, BX0 + Wall, Roof, FasciaTop, BZ0 - .02f, BZ1);                      // west parapet
        b.BoxMinMax(okladzina, BX0 + Wall, BX1, Roof, FasciaTop, BZ0 - .02f, BZ0 + Wall);                      // south parapet
        b.BoxMinMax(stal, BX0 - .04f, BX1 + p + .02f, FasciaTop, FasciaTop + .04f, BZ1 - .02f, BZ1 + p + .02f);
        b.BoxMinMax(stal, BX1 - .02f, BX1 + p + .02f, FasciaTop, FasciaTop + .04f, BZ0 - .04f, BZ1 - .02f);
        b.BoxMinMax(czern, BX0 + Wall, BX1 - .2f, Roof, FasciaTop, BZ1 - .2f, BZ1);                             // its back over the roof
        b.BoxMinMax(czern, BX1 - .2f, BX1, Roof, FasciaTop, BZ0 + Wall, BZ1);
        // the red line under the black wall, all along the street sides and the car park side (the board's red line; painted
        // steel - nothing glows)
        b.BoxMinMax(czerwien, BX0 - .03f, BX1 + p + .03f, ycR, ycR + .14f, BZ1 + p, BZ1 + p + .03f);
        b.BoxMinMax(czerwien, BX1 + p, BX1 + p + .03f, ycR, ycR + .14f, BZ0 - .02f, BZ1 + p);
        b.BoxMinMax(czerwien, BX0 - .1f, BX0 - .065f, ycR, ycR + .14f, BZ0 - .02f, BZ1);
        // the atrium's part of the roof
        float yA = RoofA - SlabR;
        KB(b, tynk, AX0, BX1, yA, RoofA - .05f, AZ0, BZ1);
        b.BoxMinMax(dach, AX0, BX1, RoofA - .05f, RoofA, AZ0, BZ1);
        // the columns: round, white plaster, 60 cm, from floor to roof (in the atrium to the cube's roof)
        foreach (float cx in ColX)
            foreach (float cz in ColZ)
            {
                // the atrium is clear (the board: the turntable and the reception in one open hall): no columns in it, its
                // roof on two black steel girders across it instead
                bool atrium = cx > AX0 && cz > AZ0;
                if (atrium) b.BoxMinMax(czern, cx - .2f, cx + .2f, yA - .7f, yA, AZ0, BZ1 - .25f);
                else { Slup(b, cx, cz, FFL0, yc0); Slup(b, cx, cz, FFL1, ycR); }
            }
        // the entrance canopy: black, 3.2 m out, over the sliding doors
        float cx0 = DoorX0 - 1.4f, cx1 = DoorX1 + 1.4f;
        b.BoxMinMax(czern, cx0, cx1, DoorH + .35f, DoorH + .7f, BZ1, BZ1 + 3.2f);
        b.BoxMinMax(tynk, cx0 + .05f, cx1 - .05f, DoorH + .33f, DoorH + .35f, BZ1 + .05f, BZ1 + 3.15f);
        // the side entrance's small canopy (west)
        b.BoxMinMax(czern, BX0 - 1.8f, BX0, SideH + .3f, SideH + .55f, SideZ0 - .9f, SideZ1 + .9f);
        // the handover gate: its steel frame and the door rolled up in its box over the opening
        b.BoxMinMax(czern, BX0 - .3f, BX0 + .05f, GateH, GateH + .55f, GateZ0 - .25f, GateZ1 + .25f);
        foreach (float gz in new[] { GateZ0 - .12f, GateZ1 + .12f }) b.BoxMinMax(czern, BX0 - .25f, BX0 + .05f, FFL0, GateH, gz - .12f, gz + .12f);
        BraxChampionsLetters3D.Text(b, biel, czern, "SERWIS / ODBIÓR AUTA", new Vector3(BX0 - .3f, GateH + .12f, (GateZ0 + GateZ1) * .5f), -90f, .26f, .02f, .14f, GateZ1 - GateZ0);
    }

    // a clad wall: along z (west, at x = c) or along x (south, at z = c) from a to e, the openings (u0, u1, h) cut, inside plaster
    static void Sciana(BraxChampionsMeshBatch b, bool wzdluzZ, float c, float a, float e, (float u0, float u1, float h)[] otwory)
    {
        float yTop = Roof;
        void Kawalek(float u0, float u1, float y0, float y1)
        {
            if (u1 - u0 < .01f || y1 - y0 < .01f) return;
            if (wzdluzZ)
            {
                b.BoxMinMax(okladzina, c - .02f, c + .02f, y0, y1, u0, u1);
                b.BoxMinMax(tynk, c + .02f, c + Wall, y0, y1, u0, u1);
                W.KolizjaMM((c - .02f) * K, (c + Wall) * K, y0 * K, y1 * K, u0 * K, u1 * K);
            }
            else
            {
                b.BoxMinMax(okladzina, u0, u1, y0, y1, c - .02f, c + .02f);
                b.BoxMinMax(tynk, u0, u1, y0, y1, c + .02f, c + Wall);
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
        // the floor's band at the gallery: a steel line in the cladding (as the glass sides' black band)
        if (wzdluzZ) b.BoxMinMax(czern, c - .05f, c - .02f, FFL1 - .45f, FFL1 + .25f, a, e);
        else b.BoxMinMax(czern, a, e, FFL1 - .45f, FFL1 + .25f, c - .05f, c - .02f);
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
        Box(czern, polnoc ? a : a, bandEnd, FFL1 - Slab1 - .1f, FFL1 + .25f, .02f, .06f);
        Box(czern, polnoc ? a : a, bandEnd, FFL1 - Slab1 - .1f, FFL1 + .25f, -.25f, -.02f);
    }

    // a round plastered column, 60 cm, its steel foot ring
    static void Slup(BraxChampionsMeshBatch b, float x, float z, float y0, float y1)
    {
        b.Cylinder(tynk, new Vector3(x, y0, z), ColR, y1 - y0, 20, true);
        b.Cylinder(stal, new Vector3(x, y0, z), ColR + .015f, .1f, 20, true);
        W.Kolizja(new Vector3(x, (y0 + y1) * .5f, z) * K, new Vector3(ColR * 1.6f, y1 - y0, ColR * 1.6f) * K, Quaternion.identity);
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
        // the service bay (the board's SERWIS): a blue two-post lift by the south wall, a red tool chest, a tyre rack
        foreach (float px in new[] { 1042.2f, 1045.4f })
        {
            KB(b, podnosnikNiebieski, px - .14f, px + .14f, y, y + 3.6f, 264.2f, 264.6f);
            b.BoxMinMax(czern, px - .3f, px + .3f, y, y + .03f, 263.9f, 264.9f);
        }
        b.BoxMinMax(podnosnikNiebieski, 1042.2f, 1045.4f, y + 3.5f, y + 3.6f, 264.3f, 264.5f);
        foreach (float px in new[] { 1042.34f, 1045.26f }) foreach (float sg in new[] { -1f, 1f })
            b.Box(czern, new Vector3(px + (px < 1044f ? .55f : -.55f), y + .22f, 264.4f + sg * .9f), new Vector3(1.1f, .06f, .1f), Quaternion.Euler(0f, sg * (px < 1044f ? -35f : 35f), 0f));
        KB(b, czerwien, 1048.2f, 1049.6f, y, y + .95f, BZ0 + Wall + .05f, BZ0 + Wall + .6f);
        b.BoxMinMax(stal, 1048.15f, 1049.65f, y + .95f, y + .98f, BZ0 + Wall + .03f, BZ0 + Wall + .62f);
        for (int i = 0; i < 4; i++) b.BoxMinMax(czern, 1048.25f, 1049.55f, y + .12f + i * .2f, y + .14f + i * .2f, BZ0 + Wall + .6f, BZ0 + Wall + .61f);
        // two armchairs and a low table by the north glass of the room (the client waits for the keys)
        Fotel(b, new Vector3(1047.2f, y, 279.4f), 0f); Fotel(b, new Vector3(1049.4f, y, 279.4f), 0f);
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
        foreach (float sx in new[] { -1.2f, 1.2f }) Krzeslo(b, new Vector3(rx + sx, y, rz - .95f), 180f);       // the staff's chairs behind it, facing the door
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
        // ---- the advisers' two desks (teak on black steel), two chairs before each, a screen on each
        foreach (float dx in new[] { 1061.5f, 1068.5f })
        {
            float dz = 268.6f;
            b.BoxMinMax(drewno, dx - 1f, dx + 1f, y + .72f, y + .76f, dz - .45f, dz + .45f);
            foreach (float sx in new[] { -.92f, .92f }) b.BoxMinMax(czern, dx + sx - .04f, dx + sx + .04f, y, y + .72f, dz - .4f, dz + .4f);
            W.KolizjaMM((dx - 1f) * K, (dx + 1f) * K, y * K, (y + .76f) * K, (dz - .45f) * K, (dz + .45f) * K);
            b.BoxMinMax(czern, dx - .03f, dx + .03f, y + .76f, y + 1.0f, dz - .25f, dz - .2f);
            b.BoxMinMax(ekran, dx - .35f, dx + .35f, y + .92f, y + 1.3f, dz - .22f, dz - .19f);
            Krzeslo(b, new Vector3(dx, y, dz - 1f), 180f);                                               // the adviser (facing the hall)
            foreach (float sx in new[] { -.5f, .5f }) Krzeslo(b, new Vector3(dx + sx, y, dz + 1f), 0f);  // the clients
        }
        // ---- the configurator: a 6 x 2.6 m screen on the south wall, a standing table before it
        float kx = 1080f;
        b.BoxMinMax(czern, kx - 3.1f, kx + 3.1f, y + .9f, y + 3.6f, BZ0 + Wall, BZ0 + Wall + .08f);
        b.BoxMinMax(ekran, kx - 3f, kx + 3f, y + 1f, y + 3.5f, BZ0 + Wall + .08f, BZ0 + Wall + .1f);
        BraxChampionsLetters3D.Text(b, biel, czern, "KONFIGURATOR", new Vector3(kx, y + 3.75f, BZ0 + Wall + .01f), 0f, .18f, .02f, .16f, 4f);
        KB(b, marmurCzarny, kx - .9f, kx + .9f, y, y + 1f, 266.2f, 266.8f);
        b.BoxMinMax(marmur, kx - 1f, kx + 1f, y + 1f, y + 1.04f, 266.1f, 266.9f);
        W.Akcja("salon_auto_konfigurator", "KONFIGURATOR", "Wybierz kolor, felgi i skórę - doradca przygotuje ofertę.", new Vector3(kx, y, 267.6f) * K);
        // ---- the lounge (north-west, by the glass and the side entrance): a rug, two black leather sofas, two cognac
        // armchairs, a marble coffee table; a big plant pot
        float lx = 1045.5f, lz = 296f;
        b.BoxMinMax(flagaCzarna, lx - 3f, lx + 3f, y, y + .012f, lz - 2.4f, lz + 2.4f);
        Sofa(b, new Vector3(lx, y + .012f, lz - 1.6f), 180f, 2.4f);                                       // facing the table (yaw 0: facing -z)
        Sofa(b, new Vector3(lx, y + .012f, lz + 1.6f), 0f, 2.4f);
        Fotel(b, new Vector3(lx - 2.2f, y + .012f, lz), -90f); Fotel(b, new Vector3(lx + 2.2f, y + .012f, lz), 90f);
        b.BoxMinMax(czern, lx - .55f, lx + .55f, y + .012f, y + .36f, lz - .4f, lz + .4f);
        b.BoxMinMax(marmur, lx - .65f, lx + .65f, y + .36f, y + .41f, lz - .5f, lz + .5f);
        W.KolizjaMM((lx - .65f) * K, (lx + .65f) * K, y * K, (y + .41f) * K, (lz - .5f) * K, (lz + .5f) * K);
        // ---- the turntable in the atrium: a black polished disc 6.6 m, a steel rim, in a 12 cm step of black marble
        Obrotnica(b);
        // ---- the wheel wall (south wall by the configurator): eight wheels on steel brackets, two rows - tyre, rim, its spokes
        for (int i = 0; i < 8; i++)
        {
            float wx = 1088.6f + (i % 4) * 2.6f, wy = y + (i < 4 ? 1.1f : 2.6f), wzc = BZ0 + Wall + .25f;
            var q = Quaternion.Euler(90f, 0f, 0f);
            b.Cylinder(czern, new Vector3(wx, wy, wzc - .12f), .34f, .24f, 24, q, true, true);
            b.Cylinder(stal, new Vector3(wx, wy, wzc + .121f), .24f, .01f, 24, q, true, false);
            for (int k = 0; k < 5; k++)
            {
                float ang = k * 72f;
                b.Box(stal, new Vector3(wx, wy, wzc + .13f) + Quaternion.Euler(0f, 0f, ang) * new Vector3(0f, .12f, 0f), new Vector3(.05f, .24f, .02f), Quaternion.Euler(0f, 0f, ang));
            }
            b.BoxMinMax(stal, wx - .05f, wx + .05f, wy - .05f, wy + .05f, BZ0 + Wall, wzc - .12f);                     // the bracket
        }
        BraxChampionsLetters3D.Text(b, biel, czern, "STREFA TUNINGU", new Vector3(1092.5f, y + 3.6f, BZ0 + Wall + .01f), 0f, .2f, .02f, .16f, 8f);
        // ---- two palms in the atrium, in black planters (the atrium is 9.5 m high)
        foreach (var (px, pz) in new[] { (1099.6f, 299.6f), (1077.4f, 299.4f) })
        {
            KB(b, czern, px - .8f, px + .8f, y, y + .9f, pz - .8f, pz + .8f);
            b.BoxMinMax(trawa, px - .72f, px + .72f, y + .9f, y + .905f, pz - .72f, pz + .72f);
            Palmy.Add(new Vector3(px, y + .905f, pz));
        }
        Downlighty(b);
    }

    // recessed downlights in the ceilings (steel rims, a dark lens - fittings, not glowing strips: the owner's rule)
    static void Downlighty(BraxChampionsMeshBatch b)
    {
        float y0 = FFL1 - Slab1, y1 = Roof - SlabR, yA = RoofA - SlabR;
        for (float x = BX0 + 2.5f; x < BX1 - 1f; x += 4f)
            for (float z = BZ0 + 2.5f; z < BZ1 - 1f; z += 4f)
            {
                bool atrium = x > AX0 && z > AZ0;
                bool otwor = (x > LiftX0 - .3f && x < LiftX1 + .3f && z < LiftZ1 + .3f) || (x > StairHoleX0 - .3f && x < StairX1 + .3f && z < StairHoleZ1 + .3f);
                foreach (float yc in atrium ? new[] { yA } : otwor ? new[] { y1 } : new[] { y0, y1 })
                {
                    b.Cylinder(stal, new Vector3(x, yc - .012f, z), .11f, .012f, 12, Quaternion.identity, false, true);
                    b.Cylinder(czern, new Vector3(x, yc - .014f, z), .08f, .002f, 12, Quaternion.identity, false, true);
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
        b.BoxMinMax(czern, c - .06f, c - .02f, yb0, yb1, WestGlassZ0, BZ1);
        b.BoxMinMax(czern, c + .02f, c + .25f, yb0, yb1, WestGlassZ0, BZ1);
        KB(b, tynk, c + .25f, c + Wall, FFL1 - Slab1, FFL1, WestGlassZ0, BZ1);
        b.BoxMinMax(czern, c - .06f, c + .02f, ycR, Roof, WestGlassZ0, BZ1);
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

    // a black leather sofa (yaw 0: facing -z), 95 cm deep, seat 42 cm, chrome feet
    static void Sofa(BraxChampionsMeshBatch b, Vector3 c, float yaw, float len)
    {
        var q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float yy, float z) => c + q * new Vector3(x, yy, z);
        b.RoundedBox(skora, P(0f, .27f, 0f), new Vector3(len, .3f, .95f), .06f, q);
        b.RoundedBox(skora, P(0f, .42f, -.05f), new Vector3(len - .36f, .1f, .78f), .04f, q);
        b.RoundedBox(skora, P(0f, .62f, .38f), new Vector3(len, .5f, .2f), .06f, q);
        foreach (float sx in new[] { -1f, 1f })
        {
            b.RoundedBox(skora, P(sx * (len * .5f - .1f), .5f, 0f), new Vector3(.2f, .2f, .95f), .05f, q);
            foreach (float sz in new[] { -1f, 1f }) b.Box(stal, P(sx * (len * .5f - .12f), .06f, sz * .38f), new Vector3(.05f, .12f, .05f), q);
        }
        W.Kolizja(P(0f, .4f, 0f) * K, new Vector3(len, .8f, .95f) * K, q);
    }

    // a cognac leather lounge armchair (yaw 0: facing -z)
    static void Fotel(BraxChampionsMeshBatch b, Vector3 c, float yaw)
    {
        var q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float yy, float z) => c + q * new Vector3(x, yy, z);
        b.RoundedBox(koniak, P(0f, .28f, 0f), new Vector3(.82f, .26f, .82f), .05f, q);
        b.RoundedBox(koniak, P(0f, .62f, .33f), new Vector3(.82f, .46f, .16f), .05f, q);
        foreach (float sx in new[] { -1f, 1f }) b.RoundedBox(koniak, P(sx * .36f, .5f, .02f), new Vector3(.1f, .2f, .78f), .04f, q);
        b.Box(czern, P(0f, .075f, 0f), new Vector3(.7f, .15f, .7f), q);
        W.Kolizja(P(0f, .4f, 0f) * K, new Vector3(.82f, .8f, .82f) * K, q);
    }

    // a black leather office chair on a steel cross (yaw 0: facing -z)
    static void Krzeslo(BraxChampionsMeshBatch b, Vector3 c, float yaw)
    {
        var q = Quaternion.Euler(0f, yaw, 0f);
        Vector3 P(float x, float yy, float z) => c + q * new Vector3(x, yy, z);
        b.Cylinder(stal, P(0f, 0f, 0f), .3f, .04f, 10);
        b.Cylinder(stal, P(0f, .04f, 0f), .03f, .4f, 8);
        b.RoundedBox(skora, P(0f, .48f, 0f), new Vector3(.5f, .08f, .48f), .03f, q);
        b.RoundedBox(skora, P(0f, .8f, .22f), new Vector3(.48f, .55f, .07f), .03f, q);
        W.Kolizja(P(0f, .45f, 0f) * K, new Vector3(.5f, .9f, .5f) * K, q);
    }

    // a bar stool: a steel post, a black leather seat 76 cm
    static void Hoker(BraxChampionsMeshBatch b, Vector3 c)
    {
        b.Cylinder(stal, c, .22f, .03f, 12);
        b.Cylinder(stal, c + Vector3.up * .03f, .03f, .68f, 8);
        b.Cylinder(skora, c + Vector3.up * .7f, .2f, .07f, 14);
        W.Kolizja((c + Vector3.up * .38f) * K, new Vector3(.4f, .77f, .4f) * K, Quaternion.identity);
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
        foreach (float sx in new[] { -1f, 0f, 1f }) { Krzeslo(b, new Vector3(tx + sx, y, tz - 1.15f), 180f); Krzeslo(b, new Vector3(tx + sx, y, tz + 1.15f), 0f); }
        Material[] probki = { skora, koniak, marmurCzarny, drewno, czerwien, stal };
        for (int i = 0; i < probki.Length; i++) b.BoxMinMax(probki[i], tx - 1.2f + i * .45f, tx - .9f + i * .45f, y + .77f, y + .79f, tz - .15f, tz + .15f);
        b.Cylinder(czern, new Vector3(tx + 1.2f, y + .77f, tz + .3f), .23f, .09f, 20);                          // a wheel's tyre sample
        b.Cylinder(stal, new Vector3(tx + 1.2f, y + .86f, tz + .3f), .16f, .01f, 20);
        BraxChampionsLetters3D.Text(b, biel, czern, "ATELIER", new Vector3(tx, y + 2.8f, BZ0 + Wall + .01f), 0f, .3f, .03f, .16f, 5f);
        W.Akcja("salon_auto_atelier", "ATELIER BRAXHORN", "Skóra, karbon, felgi, kolor - personalizacja auta przy stole z doradcą.", new Vector3(tx, y, tz - 2f) * K);
        // ---- the lounge by the west glass (the view over the car park): two sofas facing the glass, a low table before each
        Sofa(b, new Vector3(1044.4f, y, 290.5f), 90f, 2.4f);
        Sofa(b, new Vector3(1044.4f, y, 297.5f), 90f, 2.4f);
        foreach (float sz in new[] { 290.5f, 297.5f })
        {
            b.BoxMinMax(czern, 1042.1f, 1042.9f, y, y + .34f, sz - .5f, sz + .5f);
            b.BoxMinMax(marmur, 1042f, 1043f, y + .34f, y + .38f, sz - .6f, sz + .6f);
            W.KolizjaMM(1042f * K, 1043f * K, y * K, (y + .38f) * K, (sz - .6f) * K, (sz + .6f) * K);
        }
        // ---- the director's office (glass, between the lift and the stairwell): a desk, his chair, two for the clients
        Przeszklenie(b, false, 268.5f, LiftX1 + .3f, StairHoleX0 - .3f, y, Roof - SlabR, (1061f, 1062.6f));
        Przeszklenie(b, true, LiftX1 + .3f, BZ0 + Wall, 268.5f, y, Roof - SlabR, (268.5f, 268.5f));   // no door
        Przeszklenie(b, true, StairHoleX0 - .3f, BZ0 + Wall, 268.5f, y, Roof - SlabR, (268.5f, 268.5f));
        float ox = 1062.2f, oz = 264.6f;
        b.BoxMinMax(drewno, ox - 1.1f, ox + 1.1f, y + .72f, y + .77f, oz - .5f, oz + .5f);
        b.BoxMinMax(czern, ox - 1.05f, ox + 1.05f, y, y + .72f, oz - .45f, oz - .4f);
        W.KolizjaMM((ox - 1.1f) * K, (ox + 1.1f) * K, y * K, (y + .77f) * K, (oz - .5f) * K, (oz + .5f) * K);
        Krzeslo(b, new Vector3(ox, y, oz - 1f), 180f);
        foreach (float sx in new[] { -.6f, .6f }) Krzeslo(b, new Vector3(ox + sx, y, oz + 1.1f), 0f);
        BraxChampionsLetters3D.Text(b, biel, czern, "DYREKCJA", new Vector3(1062.2f, y + 3.2f, 268.5f + .05f), 0f, .2f, .02f, .16f, 3f);
        // ---- the BRAXHORN CLUB over the atrium: the bar along the south wall, four stools; two sofas facing the atrium
        float bx0 = 1081f, bx1 = 1095f, bz = BZ0 + Wall;
        b.BoxMinMax(marmurCzarny, bx0, bx1, y, y + 1.05f, bz + .7f, bz + 1.3f);
        b.BoxMinMax(marmur, bx0 - .1f, bx1 + .1f, y + 1.05f, y + 1.1f, bz + .62f, bz + 1.38f);
        W.KolizjaMM(bx0 * K, bx1 * K, y * K, (y + 1.1f) * K, (bz + .62f) * K, (bz + 1.38f) * K);
        b.BoxMinMax(drewno, bx0, bx1, y + 1.2f, y + 3.6f, bz, bz + .3f);                                         // the back bar's teak wall
        for (int i = 0; i < 3; i++) b.BoxMinMax(stal, bx0 + .3f, bx1 - .3f, y + 1.6f + i * .55f, y + 1.63f + i * .55f, bz + .3f, bz + .55f);
        BraxChampionsLetters3D.Text(b, biel, czern, "SALON VIP", new Vector3((bx0 + bx1) * .5f, y + 3.75f, bz + .01f), 0f, .32f, .03f, .14f, bx1 - bx0 - 1f);
        for (int i = 0; i < 4; i++) Hoker(b, new Vector3(bx0 + 2.5f + i * 3f, y, bz + 1.85f));
        Sofa(b, new Vector3(1083f, y, 278.4f), 180f, 2.4f);
        Sofa(b, new Vector3(1093f, y, 278.4f), 180f, 2.4f);
        foreach (float sx in new[] { 1083f, 1093f })
        {
            b.BoxMinMax(flagaCzarna, sx - 2.2f, sx + 2.2f, y, y + .012f, 277.4f, 281.6f);                   // the rug
            Fotel(b, new Vector3(sx - 1.9f, y + .012f, 280.1f), -90f); Fotel(b, new Vector3(sx + 1.9f, y + .012f, 280.1f), 90f);
            b.BoxMinMax(czern, sx - .5f, sx + .5f, y, y + .34f, 279.7f, 280.5f);
            b.BoxMinMax(marmur, sx - .6f, sx + .6f, y + .34f, y + .38f, 279.6f, 280.6f);
            W.KolizjaMM((sx - .6f) * K, (sx + .6f) * K, y * K, (y + .38f) * K, 279.6f * K, 280.6f * K);
        }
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
