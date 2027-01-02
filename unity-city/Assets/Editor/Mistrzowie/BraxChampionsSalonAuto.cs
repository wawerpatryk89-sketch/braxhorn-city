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
///     black facade panels 0.9 m out with BRAXHORN (lit white, 1.5 m) and AUTO PREMIUM between two red bars, a red LED
///     band under it all round; the back and the car park side clad in the same panels (Poly Haven Concrete Tile Facade). The
///     entrance a black portal (the canopy on two fins). The pylon at the car park's mouth lists the services (SALON AUT,
///     KOMIS, SKUP AUT, SERWIS, TUNING, DETAILING). Planters with ferns before the glass, bollard lamps on the forecourt.
///   - THE FINISH (the board's, 30.11 21:07): a white polished stone floor (Marble 01 slabs), white walls, black square
///     columns, black panelled ceilings with dense lines of white LED fittings (one row per column module), red LED strips
///     and red lacquer accents, black wool rugs. The furniture and the plants are real Poly Haven models
///     (BraxChampionsRekwizyt): leather sofas, armchairs and chairs, tables, stools, pendant lamps, cabinets, shelving,
///     tool chests; the screens and monitors the catalogue's working ones (BraxKatalog).
///   - INSIDE, ground (the board's plan): the entrance from the north straight into the double-height atrium - the
///     BRAXHORN COUPÉ turning on its black turntable before the door, the reception behind it before a black marble
///     brand wall; KOMIS / SKUP AUT: its wall (the buy-back desk; 5.12 only BRAXHORN cars in the salon); the clients' café (a marble bar, low
///     tables) and the lounge by the side entrance; BIURA SPRZEDAŻY: two glass offices; the configurator's video wall, the
///     wheel wall and the red tool cabinets (STREFA TUNINGU); the car lift and the steel stairs (29 x 18 cm, 28 cm treads)
///     to the gallery; SERWIS / ODBIÓR AUTA behind glass (two two-post lifts, a workbench, shelving, its 6 m gate to the
///     car park).
///   - INSIDE, the gallery (owner 30.11 22:46 "zrób tą górę, przygotuj ładnie"): the ground floor's black, white and red -
///     the finance and leasing advisers' black stone desks along the north glass, the lounge over the car park, the atelier
///     before its black wall, the management's glass office, SALON VIP (a black stone bar wall, two lounges and a 98"
///     screen over the atrium), three plinths on the open middle for the cars he is making (MiejscaPietra); 1.1 m glass
///     balustrades round every void.
/// The eight BRAXHORN sports cars (the owner's pack pojazdy_salon_01, real length x K) and his three new bodies on the gallery:
/// on display, each for sale (BraxChampionsSalonSprzedaz) - only BRAXHORN cars (owner 5.12); AKCJA at each: its name and what
/// it is.
/// The board's lines of light glow (owner's rule 10.11: the lines on his boards are LED light, red may glow; 30.11 21:07 "ja
/// już dostarczałem … cały projekt, jak ma wyglądać salon"): white LED lines in the black ceilings, red LED strips (the
/// fascia's band, the skirtings, the gallery's edge, under the counters), a white LED ring round the turntable; the light
/// on the hall is the sky through the glass, the interior light and a few warm points.
/// </summary>
public static partial class BraxChampionsSalonAuto
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/SalonAuto";
    public const string Nazwa = "BRAXHORN AUTO PREMIUM";

    // ---- the site (nominal metres, world), its ground at the city's sidewalk level
    public const float X0 = 1015f, X1 = 1113f, Z0 = 255f, Z1 = 313f, Y = .16f;
    public const float SalonVipButelkaWys = .31f;                                    // his bottles on the VIP bar's shelves (8.12; 55 cm apart)
    public const float RoadZEdge = 320f;                                             // road Z330's south kerb (the sidewalk z 313..320)
    // the car park: seat wall, west bays, the aisle (the street mouth's width), east bays, the kerb strip, the walk to the building
    public const float HedgeX1 = 1016f, BayW = 3.12f, BayD = 5.6f, AisleX0 = 1021.6f, AisleX1 = 1028.2f, EastBaysX1 = 1033.8f, WalkX0 = 1034.8f;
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
    // 7.12 (owner, APK 95, a photo of the hall: "Wszystkie takie miejsca ma być listwa na dole i tylko nie ma być tak gdzie
    // przejście", "wszędzie dosłownie, gdzie są takie szyby, to ma być na dole listwa, tak samo na zewnątrz tego salonu też
    // ma być listwa"): THE SKIRTING - the hall's red one (8 cm, 1.5 cm proud) - now under every glazing as well: the street
    // glass north and east and the west glass (inside and outside, the gallery's floor too), every glass partition (a base
    // rail under the panes: the handover room, the VIP offices, the gallery's room). Never across a door or a way through:
    // the sliding doors, the side entrance, the partitions' door gaps, the service door in the south wall.
    public const float ListwaH = .08f, ListwaD = .015f;
    public const float SerwisX0 = 1095f, SerwisX1 = 1096.1f;                        // the service door in the south wall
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
    public const float TurnX = BX0 + 20.5f * ModN, TurnZ = 294f, TurnR = 2.8f, TurnH = .1f;   // before the entrance (the board's plan)

    /// <summary>The cars on display: the source GLB, its name, real length; where it stands (the floor's point under its
    /// middle) and its yaw (0: the front to +z, the street).</summary>
    // (owner 30.11 17:37 "w tym salonie mają być wszystkie Braxhorn, nasze samochody, które mamy stworzone … Wszystkie najlepsze
    // trzeba wstawić"; 17:50 "Tylko te sportowe samochody"): the eight BRAXHORN sports cars of the draft release "Postacie"
    // (his models) from the pack PaczkaAut (unity-tools/mistrzowie/salon: front +z, real metres, tyres on y = 0, nothing
    // glowing, LOD0 + LOD1 sharing their textures) - the Lamborghini and the two Audis are gone, and (5.12) KOMIS's three used
    // cars of other makes too: only BRAXHORN cars in the salon.
    // paczka: the owner's pack (else the collection's public GLB); farba: its paint material (the configurator repaints it;
    // none: the paint is in the model's own texture); kola: the part of its four wheels' node names (the configurator puts
    // the code wheels in their place); konfig: the car standing at the configurator (every BRAXHORN model can stand there:
    // owner 17:44 "wszystkie samochody … powinny być w konfiguratorze")
    public struct Auto
    {
        public string plik, paczka, nazwa, opis, farba, kola; public float dlugosc, x, z, yaw; public bool pietro, obrotnica, konfig;
        // a body without wheels (his new cars, 30.11 22:58): the wheels made in code at its arches - the axles (z from the
        // body's middle), the tyre's outer face (x), radius and width, the body's clearance (real metres, measured by
        // unity-tools/mistrzowie/salon/auta_tripo.py), the rim's design (BraxChampionsFelgiKod.Wzory) and size (inches)
        public float osP, osT, kolaX, kolaR, kolaS, przeswit; public int felga, cal;
        // the BRAXHORN badge on its nose (23:06 "I znaczek nasz dorobić"): the point on the body and its normal (the same frame)
        public Vector3 znaczek, znaczekN;
    }
    public const float Podest = .1f;                                                // the cars' black plinths (not the turntable's)
    public const string PaczkaAut = "pojazdy_salon_01";
    public const string PaczkaAut2 = "pojazdy_salon_02";                              // his new bodies for the gallery (30.11 23:06)
    public const string PaczkaAut3 = "pojazdy_salon_03";                              // 9.12 22:38-22:46: two more (auta_salonu_03.py)
    public const string PaczkaAut4 = "pojazdy_salon_04";                              // 10.12 12:15-13:01: his Work cars (auta_salonu_04.py)
    public const string PaczkaAut5 = "pojazdy_salon_05";
    public const string PaczkaAut6 = "pojazdy_salon_06";                              // 2.01: the K6 pickup (auta_poprawki/k6_salon.py)
    public static readonly Auto[] Auta =
    {
        new Auto { plik = "E7", paczka = Prestige, nazwa = "BRAXHORN E7", dlugosc = 4.93f, x = TurnX, z = TurnZ, yaw = 0f, obrotnica = true,
                   farba = "Argent", kola = "Wheel_", opis = "Srebrne coupé 2+2. Pełne wnętrze i cyfrowe zegary." },
        // the configurator's car (his screen shows a red car: the garnet roadster) by the configurator; its paint and wheels change
        new Auto { plik = "roadster_bx10009", paczka = PaczkaAut, nazwa = "BRAXHORN ROADSTER", dlugosc = 4.45f, x = 1088.5f, z = 268.5f, yaw = -20f,
                   konfig = true, farba = "01 Garnet metallic | lacquer", kola = "Wheel_", opis = "Auto z konfiguratora: wybierz model, lakier, felgi i rozmiar na ekranie obok." },
        new Auto { plik = "s2_spider_bx10008", paczka = PaczkaAut, nazwa = "BRAXHORN S2 SPIDER", dlugosc = 4.49f, x = 1098.3f, z = 292.5f, yaw = -20f,
                   farba = "01 Sapphire | pearlescent lacquer", kola = "Wheel_", opis = "Otwarty spider z perłowym szafirem i kutymi felgami. BX 10008." },
        new Auto { plik = "graphite_bx10014", paczka = PaczkaAut, nazwa = "BRAXHORN GRAPHITE", dlugosc = 4.71f, x = 1071f, z = 279.5f, yaw = 30f,
                   kola = "Wheel_", opis = "Coupé w grafitowym lakierze, czerwone zaciski. BX 10014." },
        new Auto { plik = "metalik_bx10010", paczka = PaczkaAut, nazwa = "BRAXHORN ROADSTER METALIK", dlugosc = 4.55f, x = 1082f, z = 277f, yaw = -25f,
                   farba = "Sapphire metallic • two-coat lacquer", kola = "wheel assembly", opis = "Roadster w szafirowym metaliku, wnętrze z koniakowej skóry. BX 10010." },
        new Auto { plik = "GT4", paczka = Prestige, nazwa = "BRAXHORN SHOOTING BRAKE GT", dlugosc = 5.065f, x = 1097f, z = 271.5f, yaw = 15f,
                   farba = "Malachite", kola = "Wheel_", opis = "GT w malachitowym lakierze. Jasne wnętrze i dwuramienna kierownica." },
        // 9.12 22:38-22:46 (owner: "Samo sprawdzić ten samochód. Bez żadnej marki. Możemy go zrobić z naszą marką Braxhorn i go
        // wstawić do salonu"; "Macie sobie samochód ... drzwi otwierają ... Kierownica ma się kręcić koła"): checked close up,
        // made BRAXHORN (unity-tools/mistrzowie/salon/auta_salonu_03.py: the foreign lettering painted out; each wheel, front
        // door and the steering wheel on its own node - Wheel FL.., BX_DoorPivot_FL/FR, BX_Kierownica) - the HYPER GT on the
        // L8's place by the turntable, GRAN COUPÉ beside the entrance
        new Auto { plik = "hypergt_bx10018", paczka = PaczkaAut3, nazwa = "BRAXHORN HYPER GT", dlugosc = 4.6f, x = 1070f, z = 294.5f, yaw = -30f,
                   kola = "Wheel ", opis = "Hipersamochód z centralnym silnikiem, żółty lakier i czarny węgiel, tylne skrzydło. BX 10018." },
        new Auto { plik = "grancoupe_bx10019", paczka = PaczkaAut3, nazwa = "BRAXHORN GRAN COUPÉ", dlugosc = 4.73f, x = 1080.5f, z = 293.5f, yaw = 25f,
                   farba = "car-body", kola = "Wheel ", opis = "Gran turismo w srebrnym metaliku, długa maska, czerwone zaciski. BX 10019." },
        // 10.12 (owner 12:15 Braxhorn_R9_Spyder.glb "ten jest kot w chuj"; 12:16 "Ta lakier w konfiguratorze, no ten jest dobry";
        // 13:01 Braxhorn_Vanta_X.glb "lampy przednie dopasować ... Od razu moje znaczki robić"): his cars from his Work, made ready
        // by unity-tools/mistrzowie/salon/auta_salonu_04.py (the VANTA X's light rings thinned, the R9's screen raised; wheels,
        // doors and the steering wheel on their nodes; the BRAXHORN badge's places on the nose, the tail and the wheel's hub) -
        // the two free plinths of the gallery either side of the S9; their paint the configurator's ("Paint")
        new Auto { plik = "vanta_bx10020", paczka = PaczkaAut4, nazwa = "BRAXHORN VANTA X", dlugosc = 4.765f, x = 1046.6f, z = 283.4f, yaw = 25f, pietro = true,
                   farba = "Paint", kola = "Wheel ", opis = "Supersamochód w morskiej zieleni, cienkie światła LED, kokpit z dwoma ekranami. BX 10020." },
        new Auto { plik = "r9_bx10021", paczka = PaczkaAut4, nazwa = "BRAXHORN R9 SPYDER", dlugosc = 4.78f, x = 1070.2f, z = 283.4f, yaw = 25f, pietro = true,
                   farba = "Paint", kola = "Wheel ", opis = "Otwarty roadster w pomarańczowym lakierze, tylne skrzydło, żółte zaciski. BX 10021." },
        new Auto { plik = "b69_bx10022", paczka = PaczkaAut5, nazwa = "BRAXHORN B69", dlugosc = 5.022f, x = 1049.2f, z = 291.1f, yaw = 0f, pietro = true,
                   farba = "Paint", kola = "Wheel_", opis = "Amerykański klasyk. BX 10022." },
        new Auto { plik = "v77_bx10023", paczka = PaczkaAut5, nazwa = "BRAXHORN V77", dlugosc = 4.502f, x = 1058.6f, z = 291.1f, yaw = 0f, pietro = true,
                   farba = "Paint", kola = "Wheel_", opis = "Włoskie V8. Zajrzyj pod tylną pokrywę. BX 10023." },
        new Auto { plik = "k88_bx10024", paczka = PaczkaAut5, nazwa = "BRAXHORN K88", dlugosc = 4.616f, x = 1068.6f, z = 291.1f, yaw = 180f, pietro = true,
                   farba = "Paint", kola = "Wheel_", opis = "Japońskie R6 Twin Turbo. Kierownica po prawej, silnik z przodu. BX 10024." },
        new Auto { plik = "s62_bx10025", paczka = PaczkaAut5, nazwa = "BRAXHORN S62", dlugosc = 4.487f, x = 1058.6f, z = 274.1f, yaw = 0f, pietro = true,
                   farba = "Paint", kola = "Wheel_", opis = "Brytyjski klasyk. BX 10025." },
        new Auto { plik = "gt_bx10026", paczka = PaczkaAut5, nazwa = "BRAXHORN GT V5", dlugosc = 4.759f, x = 1069.7f, z = 274.1f, yaw = 0f, pietro = true,
                   farba = "Paint", kola = "Wheel_", opis = "Sportowe GT V5. BX 10026." },
        // 2.01 (owner, with Braxhorn_K6.glb: "tego K6 popraw tak samo i go do salonu dopisać"): the pickup on the free floor between
        // the west entrance and the GRAPHITE, its nose to the main entrance; four doors and the tailgate open (BX_Klapa)
        new Auto { plik = "k6_bx10027", paczka = PaczkaAut6, nazwa = "BRAXHORN K6", dlugosc = 5.628f, x = 1059f, z = 281.5f, yaw = 60f,
                   farba = "Paint", kola = "Wheel_", opis = "Terenowy pickup, czworo drzwi i otwierana paka. BX 10027." },
        // 9.12 22:10 (owner: "wstawiasz te dobre wszystkie do salonu ... Najważniejsze do salonu postawiać najlepsze auta"; 21:36
        // "w salonie ... takie połatane, że na pewno ich nie puszczę"): compared close up 9.12 - out of the salon the three Tripo
        // bodies of the gallery (STORM, HYPER, TITAN: pack salon-auta-02 stays, the workflow installs it) and the L8 (its front
        // wing and bumper dented); the configurator offers what stands here (konfModele: from this list). The gallery's three
        // plinths and the L8's place wait for better cars.
        // 5.12 (owner: "W salonie samochodów ponoć miały być tylko auta Braxhorn"): the three used cars of other makes that stood
        // before the KOMIS wall (Mustang, 918 Spyder, Challenger - the estate's collection, CC BY-NC-SA) are out of the salon;
        // the KOMIS / SKUP AUT wall stays (the board's buy-back desk). The models stay in the project (the arena's cars).
    };
    public static readonly List<(string plik, Vector3 p, float yaw, float dlugosc)> Ekspozycja = new List<(string, Vector3, float, float)>();
    public static readonly List<Vector3> Palmy = new List<Vector3>();
    public static int Trojkaty, Kolizje, Samochody, Lampy;

    static Material posadzka, sufit, sciana, okladzina, fascia, czern, czerwien, biel, stal, szklo, marmurCzarny, marmur, skora, drewno, asfalt, farba,
                    niebieski, granit, kraweznik, trawa, podnosnik, dach, flagaCzarna, flagaZlota, chodnik, dywan, sciolka, zebra, blatCzarny,
                    marmurJasny, ledBialy, ledCzerwony;
    public const float ScianaSwiatlo = 1.08f;                                         // the white walls' ambient (the hall's other materials: .70)
    static Transform korzen;
    static BraxKatalog.Ctx kat;
    public static int Roslin;

    static void Materialy()
    {
        // (owner 30.11 06:37-06:39: "Gdzie jest premium? Gdzie jest wszystko wykończone teksturą? Wszystko, każda jedna ściana
        // ... Zero sztucznych rzeczy" - his board's finish: a light grey polished floor, black panelled walls, a black ceiling
        // with lines of lamps, red accents; every surface a photoscan, nothing a plain colour but the glass and the road paint)
        // the floor: large smooth grey tiles (Poly Haven Grey Tiles, 2.2 m - a warm scan brought to a cool light grey)
        // (owner 30.11 16:59 "to nie wygląda, jakby był premium … szary cały … dać jakieś akcenty czerwone … kolory", 17:10
        // "wszystko takie podciemne … Ta gra taka ciemna będzie": a bright hall - the large tiles near white, the walls and
        // the ceiling light, white marble columns; the colour in red bands, teak, the black marble pieces, the cars on black
        // plinths edged in red)
        // (owner 30.11 18:31-21:00, the salon in the previews: "Ten sufit i te szare", "wy mnie wkurwiacie z tymi sufitami",
        // "spójrz sobie, jaki kolor przeważa … taki kolor przeważa wszędzie", "Czy to jest premium", "zamiast od razu …
        // zaplanować … jak wygląda to w prawdziwym salonie"; 21:00 "jakieś dodatki czerwone … listwy"; 21:07 "ja już
        // dostarczałem … cały projekt, jak ma wyglądać salon"): his board, as it is - a white polished stone floor, white
        // walls, black ceilings carrying dense lines of white LED light, black columns, red LED strips, the reception's black
        // wall; black is black (no graphite), the colour in the red light and the cars. The cause of the grey: the salon's
        // materials took the city's outdoor ambient (a blue sky, an olive-brown ground: a white ceiling dark grey-brown, a
        // white wall blue-grey) - every material inside now takes the interior light (BraxChampionsInteriorLight: the lit
        // floor and the white ceiling round it), the cladding outside the sunlit ground's bounce (its façade light).
        posadzka = BraxChampionsFoundation.Fotoskan("salon_auto_posadzka", "marble_01", 3.6f, new Color(.90f, .90f, .89f), BraxChampionsFoundation.MeanMarble01);   // large white polished stone slabs (~1.2 m)
        sufit = BraxChampionsFoundation.Fotoskan("salon_auto_sufit", "concrete_tile_facade", 2.09f, new Color(.05f, .05f, .055f), new Vector3(54, 56, 60));   // the board's black ceiling: black panels (its LED lines: Oprawy)
        sciana = BraxChampionsFoundation.Fotoskan("salon_auto_sciana", "white_stucco_02", 2.5f, new Color(.93f, .93f, .92f), new Vector3(174, 173, 170));  // white walls inside
        // the cladding outside (the board's black box, no graphite: 21:00): black composite panels with fine ribs
        okladzina = BraxChampionsFoundation.Fotoskan("salon_auto_okladzina", "concrete_tile_facade", 2.09f, new Color(.06f, .06f, .065f), new Vector3(54, 56, 60));
        fascia = BraxChampionsFoundation.Fotoskan("salon_auto_fascia", "concrete_tile_facade", 2.09f, new Color(.05f, .05f, .055f), new Vector3(54, 56, 60));
        czern = BraxChampionsFoundation.LibraryMetal("salon_auto_czern", new Color(.06f, .06f, .065f));          // black powder-coated aluminium (frames: black, not graphite)
        czerwien = BraxChampionsFoundation.SourceMaterial("salon_auto_czerwien", "leather_white", .5f, new Color(.80f, .04f, .05f));   // the red accent: lacquer with a fine grain
        stal = BraxChampionsFoundation.LibraryMetal("salon_auto_stal", new Color(.72f, .74f, .76f));             // brushed steel
        biel = BraxChampionsFoundation.LibraryMetal("salon_auto_biel", new Color(.94f, .94f, .92f));              // white powder-coated aluminium (the letters, the lamps' lenses)
        szklo = BraxChampionsHarbour.Surface("salon_auto_szklo", new Color(.58f, .66f, .70f, .16f), .03f, .1f, null, true);   // clear low-iron glass
        marmurCzarny = BraxChampionsFoundation.Fotoskan("salon_auto_marmur_czarny", "granite_tile", 1.2f, new Color(.09f, .09f, .095f), BraxChampionsFoundation.MeanGraniteTile);   // black stone (the library's granite was graphite)
        marmurJasny = BraxChampionsFoundation.Fotoskan("salon_auto_marmur_jasny", "marble_01", 3.6f, new Color(.92f, .92f, .91f), BraxChampionsFoundation.MeanMarble01);   // (18:17 the rims' plinth tops: the floor's white stone)
        // the configurator's counter: polished black stone in one slab (marble_01 has no joints; brought to near black)
        blatCzarny = BraxChampionsFoundation.Fotoskan("salon_auto_blat_czarny", "marble_01", 2.6f, new Color(.085f, .085f, .09f), new Vector3(178, 157, 122));
        marmur = BraxChampionsFoundation.Fotoskan("salon_auto_marmur", "marble_01", 3.6f, new Color(.92f, .92f, .91f), BraxChampionsFoundation.MeanMarble01);   // (18:31: no beige - white stone, the tops)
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
        dywan = BraxChampionsFoundation.Fotoskan("salon_auto_dywan", "fabric_pattern_05", 1.1f, new Color(.075f, .075f, .08f), new Vector3(143, 147, 128));   // black wool rugs (22:46: the camel ones read as orange tiles on the white stone; black, white and red only)
        zebra = BraxChampionsFoundation.Fotoskan("salon_auto_zebra", "corrugated_iron_02", 2.7f, new Color(.07f, .07f, .075f), new Vector3(89, 88, 81));   // the clad sides' upper storey: ribbed black metal
        sciolka = BraxChampionsFoundation.SourceMaterial("salon_auto_sciolka", "forest_floor", 2.14f, new Color(.66f, .63f, .58f));   // the planters' bark mulch
        podnosnik = BraxChampionsFoundation.SourceMaterial("salon_auto_podnosnik", "blue_metal_plate", 1.5f, new Color(.55f, .57f, .60f));
        dach = BraxChampionsFoundation.SourceMaterial("salon_auto_dach", "concrete_floor_02", 2f, new Color(.85f, .85f, .86f));
        flagaCzarna = BraxChampionsFoundation.SourceMaterial("salon_auto_flaga_czarna", "fabric_pattern_05", .55f, new Color(.12f, .12f, .13f));
        flagaZlota = BraxChampionsFoundation.SourceMaterial("salon_auto_flaga_czerwona", "fabric_pattern_05", .55f, new Color(1.5f, .12f, .12f));   // the red flag
        // the board's LED lines: white (the ceilings' lines, the letters, the turntable's ring) and red (the strips)
        ledBialy = BraxChampionsHarbour.Surface("salon_auto_led_bialy", new Color(1f, .98f, .95f), .3f, 0f, new Color(1.7f, 1.65f, 1.55f));
        ledCzerwony = BraxChampionsHarbour.Surface("salon_auto_led_czerwony", new Color(.90f, .04f, .05f), .3f, 0f, new Color(1.6f, .05f, .06f));
        // the light: inside - the floor, the walls, the ceilings and everything standing in the hall; outside - the cladding
        foreach (var m in new[] { posadzka, sciana, marmur, marmurJasny, marmurCzarny, blatCzarny, czerwien, stal, biel, czern, skora, drewno, dywan, podnosnik })
            BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
        BraxChampionsInteriorLight.Apply(sufit, BraxChampionsInteriorLight.Ceilings);
        // (22:41 previews: the white walls grey beside the white floor - the floor takes the sun (the shader casts no shadows),
        // a wall only the ambient: white plaster x .83 x .70 = a light grey): the white walls take the interior light in full
        BraxChampionsInteriorLight.Apply(sciana, ScianaSwiatlo);
        foreach (var m in new[] { okladzina, fascia, zebra, dach }) BraxChampionsInteriorLight.Facade(m);
    }

    // a box in nominal metres, its collider too
    static void KB(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        W.KolizjaMM(x0 * K, x1 * K, y0 * K, y1 * K, z0 * K, z1 * K);
    }

    // Shared geometry, before the Unity importer attaches the cars and the runtime configurator.
    static Transform GeometriaSalonu(Transform parent, out int k0)
    {
        Materialy();
        Directory.CreateDirectory(Folder);
        Ekspozycja.Clear(); Palmy.Clear(); Samochody = Lampy = 0;
        konfigurator = null; konfModele.Clear(); konfSiedziska.Clear(); Lody = 0; Plakaty = 0;
        var g = new GameObject("MIASTO MISTRZÓW | SALON " + Nazwa + " | X1130 / Z330 (owner 30.11)").transform;
        g.SetParent(parent, false); g.position = Vector3.zero;
        k0 = W.Kolizje; W.Start(g); W.Grupa = g; W.Wnetrze = false;
        var b = new BraxChampionsMeshBatch();
        korzen = g; Roslin = 0; R.Zeruj();
        kat = new BraxKatalog.Ctx { m = b, root = g, cols = g, unit = K, water = null, inst = g, seat = (pp, ff, ll) => { } };
        felgiNaAuto = BraxChampionsFelgiKod.Szablony(g, Folder + "/FelgiAuto", K, true);   // the rims made in code (owner 30.11 16:58), for the configurator's car
        Teren(g, b);
        Bryla(b);
        Parter(b);
        Pietro(b);
        WystawaPrestige(g, b);
        Szyldy(b);
        b.Build(g, "SALON AUTO | bryła i wnętrze", Folder, true, K);
        Trojkaty = b.Triangles;
        return g;
    }

    /// <summary>The whole showroom with its site, under parent (or the scene's root).</summary>
    public static Transform Zbuduj(Transform parent)
    {
        var g = GeometriaSalonu(parent, out int k0);
        KolZKodu = 0; naSprzedaz.Clear(); BraxSalonKolekcja.Wyczysc();
        foreach (var a in Auta)
        {
            try { if (Postaw(g, a)) Samochody++; }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_AUTO " + a.nazwa + " (" + a.plik + ".glb): " + e.Message); }
        }
        // every other BRAXHORN model also at the configurator's place (hidden: the screen's MODEL shows one at a time)
        var baza = Auta.First(c => c.konfig);
        foreach (var a in Auta)
        {
            if (string.IsNullOrEmpty(a.paczka) || a.konfig) continue;
            var k = a; k.x = baza.x; k.z = baza.z; k.yaw = baza.yaw; k.obrotnica = false; k.pietro = false;
            try { Postaw(g, k, true); }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_KONFIGURATOR_MODEL " + a.nazwa + ": " + e.Message); }
        }
        if (Auta.Any(a=>a.plik=="S9" || a.plik=="Imperial") || konfModele.Any(a=>a.plik=="S9" || a.plik=="Imperial"))
            throw new InvalidOperationException("Salon | Egzemplarz aukcyjny i wynajem muszą być poza katalogiem.");
        if (konfModele.Count != Auta.Length) throw new InvalidOperationException("Salon | Brak modelu w konfiguratorze");
        PodlaczKonfigurator();
        Sprzedawca(g);
        BraxSalonKolekcja.Wyczysc();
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
        foreach (var (px, pz) in new[] { (1046f, 308.5f), (1053.5f, 308.5f), (1108f, 262.5f), (1108f, 278f) })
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
        Billboard(b, yg);
        int nf = 0;
        // 10.12 (owner 02:55 "tych flag to porób w jednym miejscu ... po parę sztuk, tak jak to się robi ... podubluj"; 02:56 the
        // city's flag "możesz powiesić w paru miejscach"): five masts, his BRAXHORN AUTO PREMIUM banners gold and red either side,
        // the city's flag MIASTO MISTRZÓW in the middle (BraxChampionsFlagi.Flaga: his picture, the BRAXHORN ensign without it)
        var obrazy = new[] { BraxChampionsFlagi.AutoZlota, BraxChampionsFlagi.AutoCzerwona, BraxChampionsFlagi.Miasto, BraxChampionsFlagi.AutoCzerwona, BraxChampionsFlagi.AutoZlota };
        foreach (float fz in new[] { 281f, 286f, 291f, 296f, 301f })
        {
            float fx = 1110.5f, fy = yg;
            b.Cylinder(stal, new Vector3(fx, fy, fz), .06f, 8f, 12);
            b.Cylinder(stal, new Vector3(fx, fy, fz), .16f, .1f, 12);
            // 10.12 (owner 02:44 "flagi przed salonem samochodu"; 9.12 19:47 "każda flaga ma powiewać"): the BRAXHORN ensign
            // 2.4 x 1.6 m flying from the mast's top (BraxChampionsFlagi: the arena's waving shader), no still cloth
            string obraz = obrazy[nf]; nf++;
            BraxChampionsFlagi.Flaga(g, "SALON AUTO: flaga " + obraz + " " + nf + " (powiewa)", obraz, BraxChampionsFlagi.Braxhorn,
                new Vector3(fx, fy + 7.9f, fz) * K, Vector3.back, 2.6f, K, .08f, 2.8f);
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
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "BRAXHORN", new Vector3(c.x, y0 + 7.4f, c.z), yaw, .4f, .04f, .1f, 2.5f);
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "AUTO PREMIUM", new Vector3(c.x, y0 + 6.85f, c.z), yaw, .2f, .03f, .16f, 2.4f);
            b.Box(czerwien, new Vector3(c.x, y0 + 6.55f, c.z) + n * .01f, new Vector3(2.2f, .05f, .02f), q);
            for (int i = 0; i < Uslugi.Length; i++)
            {
                float yy = y0 + 5.7f - i * .78f;
                // a red slash, then the service (the text's middle a little right of the pylon's, as seen)
                b.Box(czerwien, new Vector3(c.x, yy + .11f, c.z) + q * new Vector3(1.05f, 0f, 0f) + n * .01f, new Vector3(.05f, .3f, .02f), q * Quaternion.Euler(0f, 0f, 25f));
                BraxChampionsLetters3D.Text(b, ledBialy, czern, Uslugi[i], new Vector3(c.x, yy, c.z) + q * new Vector3(-.15f, 0f, 0f), yaw, .22f, .03f, .12f, 1.9f);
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
        Sciana(b, false, BZ0, BX0 + Wall, BX1, new[] { (SerwisX0, SerwisX1, 2.2f) });
        // (23:03 review, the back: a white strip up the black box's south-west corner - the west wall's inner plaster layer's end)
        b.BoxMinMax(okladzina, BX0 - .02f, BX0 + Wall + .02f, FFL0 - .02f, Roof, BZ0 - .045f, BZ0 - .02f);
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
        // the gallery's black edges round the atrium carry the red line (18:31)
        b.BoxMinMax(ledCzerwony, AX0, BX1 - Wall, yc0 + .12f, yc0 + .2f, AZ0, AZ0 + .012f);
        b.BoxMinMax(ledCzerwony, AX0, AX0 + .012f, yc0 + .12f, yc0 + .2f, AZ0, BZ1 - Wall);
        // the main roof (all but the corner cube): the slab (its underside the ceilings), the plant on it (two air handlers)
        foreach (var (x0, x1, z0, z1) in new[] { (BX0, AX0, BZ0, BZ1), (AX0, BX1, BZ0, AZ0) })
        {
            KB(b, sufit, x0, x1, ycR, Roof - .05f, z0, z1);
            b.BoxMinMax(dach, x0, x1, Roof - .05f, Roof, z0, z1);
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
        // the red line under the black wall, all along the street sides and the car park side (the board's red LED band)
        b.BoxMinMax(ledCzerwony, BX0 - .03f, BX1 + p + .03f, ycR, ycR + .14f, BZ1 + p, BZ1 + p + .03f);
        b.BoxMinMax(ledCzerwony, BX1 + p, BX1 + p + .03f, ycR, ycR + .14f, BZ0 - .02f, BZ1 + p);
        b.BoxMinMax(ledCzerwony, BX0 - .1f, BX0 - .065f, ycR, ycR + .14f, BZ0 - .02f, BZ1);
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
            // 7.12 the skirting under the pane: inside between the mullions, outside across their faces; on the gallery at
            // its floor, on the slab band's inner face (the doors' bay has none: 'continue' above)
            Box(ledCzerwony, u0, u1, FFL0, FFL0 + ListwaH, -.02f - ListwaD, -.02f);
            Box(ledCzerwony, u0 - .04f, u1 + .04f, FFL0, FFL0 + ListwaH, .02f, .02f + ListwaD);
            if (!wAtrium) Box(ledCzerwony, u0 - .04f, u1 + .04f, FFL1, FFL1 + ListwaH, -.25f - ListwaD, -.25f);
        }
        // the gallery's slab edge: a black band across the glass outside the atrium, the slab's own edge behind it
        float bandEnd = polnoc ? AX0 : AZ0;
        Box(fascia, polnoc ? a : a, bandEnd, FFL1 - Slab1 - .1f, FFL1 + .25f, .02f, .06f);
        Box(fascia, polnoc ? a : a, bandEnd, FFL1 - Slab1 - .1f, FFL1 + .25f, -.25f, -.02f);
    }

    // a square column clad in polished black stone (the board's black columns), 56 cm, its steel foot
    static void Slup(BraxChampionsMeshBatch b, float x, float z, float y0, float y1)
    {
        b.BoxMinMax(blatCzarny, x - ColR + .02f, x + ColR - .02f, y0, y1, z - ColR + .02f, z + ColR - .02f);
        b.BoxMinMax(stal, x - ColR, x + ColR, y0, y0 + .1f, z - ColR, z + ColR);
        W.Kolizja(new Vector3(x, (y0 + y1) * .5f, z) * K, new Vector3(ColR * 2f, y1 - y0, ColR * 2f) * K, Quaternion.identity);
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
        // (owner 30.11 23:03 "Sprawdź cały salon, czy się zgadza wszystko ładnie" - the review's previews: this room a bare
        // grey concrete floor between plain walls, black letters on plaster, no red line - the one room out of the salon's
        // language): the hall's white stone floor runs through it, its south wall black stone with the lit names, the
        // hall's red LED band, skirtings and ceiling lines, and in its middle, on the gate's axis, the handover plinth -
        // black stone edged in red inside a frame of white LED light in the floor (the client's car waits on it)
        {
            float zh = BZ0 + Wall, xh = BX0 + Wall, yh = FFL1 - Slab1, hx = 1046f, hz = (GateZ0 + GateZ1) * .5f, hl = 5.6f, hw = 2.3f;
            b.BoxMinMax(marmurCzarny, xh, HandX1 - .06f, y, yh, zh, zh + .03f);
            b.BoxMinMax(ledCzerwony, xh, HandX1 - .06f, y + 3.2f, y + 3.35f, zh, zh + .05f);
            b.BoxMinMax(ledCzerwony, xh, HandX1 - .06f, y, y + .08f, zh, zh + .045f);
            b.BoxMinMax(ledCzerwony, xh, HandX1 - .06f, yh - .06f, yh, zh, zh + .045f);
            foreach (var (z0, z1) in new[] { (zh, GateZ0 - .25f), (GateZ1 + .25f, HandZ1 - .06f) })              // the west wall, either side of the gate
            {
                b.BoxMinMax(ledCzerwony, xh, xh + .015f, y, y + .08f, z0, z1);
                b.BoxMinMax(ledCzerwony, xh, xh + .015f, y + 3.2f, y + 3.35f, z0, z1);
            }
            b.BoxMinMax(ledCzerwony, xh, xh + .015f, yh - .06f, yh, zh, HandZ1 - .06f);
            b.RoundedBox(blatCzarny, new Vector3(hx, y + Podest * .5f, hz), new Vector3(hl, Podest, hw), .06f, 3);
            b.RoundedBox(czerwien, new Vector3(hx, y + .055f, hz), new Vector3(hl + .024f, .03f, hw + .024f), .07f, 3);
            W.KolizjaMM((hx - hl * .5f) * K, (hx + hl * .5f) * K, y * K, (y + Podest) * K, (hz - hw * .5f) * K, (hz + hw * .5f) * K);
            float fx = hl * .5f + .55f, fz = hw * .5f + .55f;                                                        // the frame of light round it
            foreach (float sg in new[] { -1f, 1f })
            {
                b.BoxMinMax(ledBialy, hx - fx, hx + fx, y + .001f, y + .006f, hz + sg * fz - .03f, hz + sg * fz + .03f);
                b.BoxMinMax(ledBialy, hx + sg * fx - .03f, hx + sg * fx + .03f, y + .001f, y + .006f, hz - fz, hz + fz);
            }
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "SERWIS / ODBIÓR AUTA", new Vector3((BX0 + HandX1) * .5f, y + 3.9f, zh + .035f), 0f, .28f, .03f, .14f, 9f);
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "BRAXHORN", new Vector3((BX0 + HandX1) * .5f, y + 2.7f, zh + .035f), 0f, .22f, .02f, .14f, 0f);
            b.BoxMinMax(dywan, 1046f, 1050.6f, y, y + .012f, 278.5f, 280.6f);                                       // the rug under the clients' armchairs
        }
        // (the lifts, the roll cabinets and the tyre stacks made in code are gone - owner 30.11 08:14-08:19: real models only)
        // steel-and-oak shelving with a tool chest and jerrycans by the west wall
        if (Model(R.Regal, "serwis: regał", BX0 + Wall + .4f, y, 274.6f, 90f))
        {
            // on its shelves (0.66 m all its width, 1.32 m its left half - measured from the model): a tool chest, a jerrycan, two tyres
            float rx0 = BX0 + Wall + .4f, rz0 = 274.6f;
            Model(R.SkrzynkaNarzedzi, "serwis: skrzynka na regale", rx0, y + .66f, rz0 + .5f, 90f, false);
            Model(R.Kanister, "serwis: kanister na regale", rx0 + .05f, y + .66f, rz0 - .5f, 170f, false);
        }
        Model(R.Kanister, "serwis: kanister", BX0 + Wall + .35f, y, 276.5f, 70f, false); Model(R.Kanister, "serwis: kanister", BX0 + Wall + .75f, y, 276.9f, 100f, false);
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
        BraxChampionsLetters3D.Text(b, czern, czern, "WINDA SAMOCHODOWA", new Vector3((LiftX0 + LiftX1) * .5f, y + 3.6f, BZ0 + Wall + .01f), 0f, .16f, .02f, .14f, 3.6f);
        // ---- the stairs: black steel stringers, the treads the stone floor's slab, 1.6 m wide
        Schody(b);
        // ---- the reception behind the turntable, facing the entrance (the board's plan): the brand wall (black marble) under
        // the gallery's edge, the counter before it
        // (18:43-18:44 "Czemu nie dałeś go na całą tą ścianę, tak biednie? … jako mural na tą całą ścianę"): the wall up to the
        // gallery's ceiling, his poster from the floor to the ceiling over the counter, a red LED line framing it; the wall
        // as wide as the poster (30.11 21:00 preview: 2 m of bare black each side) - the mural is the whole wall
        float rx = TurnX, wz0 = AZ0 - .9f, wz1 = AZ0 - .5f, rz = wz1 + 2.2f, wx0 = rx - PlakatW * .5f - .3f, wx1 = rx + PlakatW * .5f + .3f, wy1 = FFL1 - Slab1;
        b.BoxMinMax(marmurCzarny, wx0, wx1, y, wy1, wz0, wz1);
        W.KolizjaMM(wx0 * K, wx1 * K, y * K, wy1 * K, wz0 * K, wz1 * K);
        // (owner 18:31 "Na recepcji miałeś dać te zdjęcie"): his poster BRAXHORN SALON SAMOCHODOWY over the counter; the
        // letters only without it
        if (!PlakatRecepcji(b, rx, y, wz1))
        {
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "BRAXHORN", new Vector3(rx, y + 2.6f, wz1 + .01f), 0f, .6f, .04f, .14f, 10f);
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "AUTO PREMIUM", new Vector3(rx, y + 2.05f, wz1 + .01f), 0f, .24f, .02f, .2f, 6f);
            b.BoxMinMax(ledCzerwony, rx - 3.2f, rx + 3.2f, y + 1.78f, y + 1.88f, wz1, wz1 + .02f);
        }
        KB(b, marmurCzarny, rx - 2.6f, rx + 2.6f, y + .08f, y + 1.05f, rz - .3f, rz + .3f);                    // the counter on a red plinth
        b.BoxMinMax(ledCzerwony, rx - 2.55f, rx + 2.55f, y, y + .08f, rz - .25f, rz + .25f);
        b.BoxMinMax(blatCzarny, rx - 2.7f, rx + 2.7f, y + 1.05f, y + 1.11f, rz - .38f, rz + .38f);
        b.BoxMinMax(ledCzerwony, rx - 2.6f, rx + 2.6f, y + .93f, y + 1.01f, rz + .3f, rz + .312f);              // its red band under the top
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
            b.BoxMinMax(ledCzerwony, kx0, kx1, y + 4.2f, y + 4.35f, kz0 - .02f, kz1 + .02f);
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "KOMIS", new Vector3(km, y + 2.7f, kz1 + .01f), 0f, .6f, .04f, .16f, 0f);
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "SKUP AUT", new Vector3(km, y + 2.15f, kz1 + .01f), 0f, .26f, .02f, .22f, 0f);
            b.BoxMinMax(ledCzerwony, km - 2.2f, km + 2.2f, y + 1.9f, y + 2.0f, kz1, kz1 + .02f);
            W.Akcja("salon_auto_komis", "KOMIS · SKUP AUT", "Skup aut za gotówkę - wycena na miejscu. W salonie i komisie tylko auta BRAXHORN, używane z gwarancją fabryczną.", new Vector3(km, y, kz1 + 2.2f) * K);
        }
        BraxChampionsLetters3D.Text(b, czern, czern, "BIURA SPRZEDAŻY", new Vector3(1065f, y + 3.6f, BZ0 + Wall + .01f), 0f, .16f, .02f, .16f, 0f);
        // ---- the sales offices (the board's BIURA SPRZEDAŻY), two glass rooms side by side, the way to the stairs behind
        // them. (owner 18:32 on them, empty glass boxes with a teak desk: "A to VIP? Strefa czy wieśniaków? Bo wygląda
        // strasznie"): each a VIP office - its back wall black marble with a red line and his poster framed on it, a black
        // marble desk on a red plinth with a thick polished top, the adviser's black leather armchair, two cognac lounge chairs
        // for the clients, a pendant lamp over the desk, a tall plant, the rug; BIURA VIP in white on a black
        // band over the glass doors
        {
            float ox0 = 1058.4f, oxm = 1064f, ox1 = 1069.6f, oz0 = 265.6f, oz1 = 271.4f, yt = FFL1 - Slab1;
            Przeszklenie(b, false, oz1, ox0, oxm, y, yt, (1060.6f, 1061.8f), true);
            Przeszklenie(b, false, oz1, oxm, ox1, y, yt, (1066.2f, 1067.4f), true);
            foreach (float px in new[] { ox0, oxm, ox1 }) Przeszklenie(b, true, px, oz0, oz1, y, yt, (oz1, oz1), true);
            // the back wall: black marble to the ceiling, the red line at 3.2 m (the hall's)
            KB(b, sciana, ox0, ox1, y, yt, oz0 - .25f, oz0);
            W.KolizjaMM(ox0 * K, ox1 * K, y * K, yt * K, (oz0 - .25f) * K, oz0 * K);
            b.BoxMinMax(ledCzerwony, ox0, ox1, y + 3.2f, y + 3.35f, oz0, oz0 + .012f);
            // the sign over the glass: red letters on the glass's top channel line (no dark band)
            BraxChampionsLetters3D.Text(b, ledCzerwony, czerwien, "BIURA VIP", new Vector3((ox0 + ox1) * .5f, y + 2.72f, oz1 + .03f), 0f, .26f, .02f, .22f, 9f);
            var plakat = ObrazWlasciciela("plakat_sport_cars", PlakatyFolder, false);
            foreach (float dx in new[] { (ox0 + oxm) * .5f, (oxm + ox1) * .5f })
            {
                float dz = 268.0f;
                b.BoxMinMax(dywan, dx - 2.2f, dx + 2.2f, y, y + .012f, dz - 1.9f, dz + 2.3f);
                // the desk (the counters' language): a red plinth, a veined black marble body, a red band, the thick black top
                b.BoxMinMax(ledCzerwony, dx - .95f, dx + .95f, y + .012f, y + .08f, dz - .3f, dz + .3f);
                KB(b, marmurCzarny, dx - 1f, dx + 1f, y + .08f, y + .68f, dz - .38f, dz + .38f);
                b.BoxMinMax(czerwien, dx - 1.005f, dx + 1.005f, y + .68f, y + .72f, dz - .385f, dz + .385f);
                b.RoundedBox(blatCzarny, new Vector3(dx, y + .745f, dz), new Vector3(2.2f, .05f, .9f), .02f, 3);
                W.KolizjaMM((dx - 1.1f) * K, (dx + 1.1f) * K, y * K, (y + .77f) * K, (dz - .45f) * K, (dz + .45f) * K);
                BraxKatalog.Monitor(kat, new Vector3(dx - .25f, y + .77f, dz - .1f), Vector3.back, 2, 27f);
                BraxKatalog.KeyboardMouse(kat, new Vector3(dx - .25f, y + .77f, dz - .3f), Vector3.back);
                if (Model(R.RoslinaMala, "biuro VIP: roślina na biurku", dx + .8f, y + .77f, dz + .1f, 0f, false)) Roslin++;
                Model(R.Fotel, "biuro VIP: fotel doradcy", dx - .2f, y + .012f, dz - 1.15f, 0f, false);              // the adviser, facing the hall
                foreach (float sx in new[] { -.65f, .65f }) Model(R.FotelKoniak, "biuro VIP: fotel klienta", dx + sx, y + .012f, dz + 1.25f, 180f, false);
                Model(R.LampaWiszaca, "biuro VIP: lampa", dx, yt, dz, 0f, false, 1f, true);
                if (Model(R.Roslina, "biuro VIP: roślina", dx + 2.15f, y + .012f, oz0 + .45f, 0f, false)) Roslin++;
                // his poster framed on the back wall, over the adviser
                if (plakat)
                {
                    float w = 2.6f, h = w * 941f / 1672f, y0 = y + 1.55f, zf = oz0;
                    b.BoxMinMax(czern, dx - w * .5f - .04f, dx + w * .5f + .04f, y0 - .04f, y0 + h + .04f, zf, zf + .025f);
                    Vector3 P(float u, float v) => new Vector3(dx + w * .5f - u * w, y0 + h - v * h, zf + .03f);
                    b.QuadUV(plakat, P(0f, 1f), P(0f, 0f), P(1f, 0f), P(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                    Plakaty++;
                }
            }
        }
        // ---- the configurator (owner 30.11 11:01, with his picture of the screen: "Ten obraz na ścianę konfiguratora i ma
        // on być funkcjonalny że zmieniasz kolor itd"): his picture as one screen on the south wall, a standing counter with
        // a laptop and two stools before it. AKCJA at the counter opens the screen: a touch on a paint swatch repaints the
        // AUDI S4 standing by it and the car in the picture's PODGLĄD (BraxChampionsKonfigurator). Without his pack the
        // wall keeps the three catalogue screens and the plain AKCJA point.
        float kx = 1080f;
        if (!EkranKonfiguratora(b, kx, y))
        {
            for (int i = 0; i < 3; i++) BraxKatalog.Tv(kat, new Vector3(kx + (i - 1) * 2.2f, y + 2.2f, BZ0 + Wall + .035f), Vector3.forward, 98f, 1, false, "SALON AUTO | konfigurator: ekran " + (i + 1));
            b.BoxMinMax(ledCzerwony, kx - 2.2f, kx + 2.2f, y + 4.08f, y + 4.14f, BZ0 + Wall + .03f, BZ0 + Wall + .045f);
            BraxChampionsLetters3D.Text(b, ledBialy, czern, "KONFIGURATOR", new Vector3(kx, y + 4.22f, BZ0 + Wall + .035f), 0f, .24f, .025f, .2f, 5.6f);
            W.Akcja("salon_auto_konfigurator", "KONFIGURATOR", "Wybierz kolor, felgi i skórę - doradca przygotuje ofertę.", new Vector3(kx, y, 267.6f) * K);
        }
        // the counter after his picture of the zone (owner 30.11 13:05: "Krzesła, biurko, tak samo"): a block of polished
        // black stone on a recessed plinth, a thick black top with rounded edges reaching 20 cm past it on every side;
        // on it the laptop and a plant in a pot
        // (owner 16:52 "biurko z takim czerwonym akcentem, ładne, marmurowe"): the body in veined black marble on a red plinth,
        // a red band under the top's overhang all round, the thick polished black top
        b.BoxMinMax(ledCzerwony, kx - .92f, kx + .92f, y, y + .08f, 266.3f, 266.7f);
        KB(b, marmurCzarny, kx - 1f, kx + 1f, y + .08f, y + .9f, 266.22f, 266.78f);
        b.BoxMinMax(czerwien, kx - 1.005f, kx + 1.005f, y + .9f, y + .975f, 266.215f, 266.785f);
        b.RoundedBox(blatCzarny, new Vector3(kx, y + 1.015f, 266.5f), new Vector3(2.4f, .08f, .96f), .03f, 3);
        // the zone's wall: black marble from the floor to 4.7 m behind the screen (his picture carries its own KONFIGURATOR:
        // no title over it - owner 17:44 "Tutaj się dubluje napis"; the title only over the catalogue screens without it)
        b.BoxMinMax(marmurCzarny, kx - 4.2f, kx + 4.2f, y, y + 4.7f, BZ0 + Wall, BZ0 + Wall + .03f);
        BraxKatalog.Laptop(kat, new Vector3(kx - .62f, y + 1.05f, 266.55f), Vector3.forward, 1);   // (5.12 beside the configurator's monitor)
        if (Model(R.RoslinaMala, "konfigurator: roślina na ladzie", kx + .85f, y + 1.05f, 266.5f, 0f, false)) Roslin++;
        Donica(b, kx + 4.1f, y, BZ0 + Wall + .42f, .6f, .6f, .62f, 2);                                               // (his picture: a tall plant in a black planter by the screen)
        foreach (float sx in new[] { -.55f, .55f })
        {
            R.HokerSkorzany(korzen, b, "SALON AUTO | konfigurator: hoker", new Vector3(kx + sx, y, 267.5f));   // (14:09: the region's own leather stool, the E1 bar's)
            // sit on it and the configurator opens (owner 16:51 "Normalnie siadasz, akcja i wybierasz sobie kolor")
            konfSiedziska.Add(W.Siedzisko(new Vector3(kx + sx, y + .78f, 267.5f) * K, Vector3.back, "KONFIGURATOR"));
        }
        // the red band along the south wall from the handover room to the east glass (15 cm, at 3.2 m)
        b.BoxMinMax(ledCzerwony, HandX1 + .2f, BX1 - Wall, y + 3.2f, y + 3.35f, BZ0 + Wall, BZ0 + Wall + .05f);
        // (21:00 "jakieś dodatki czerwone … listwy"): red skirtings along the hall's walls (8 cm, 1.5 cm proud) and a red line
        // where the walls meet the ceiling
        float ys = FFL1 - Slab1;
        // 7.12 (owner: no skirting where there is a way through): not across the lift nor across the service door in the
        // south wall (it ran through both)
        foreach (var (s0, s1) in new[] { (HandX1 + .2f, LiftX0), (LiftX1, SerwisX0 - .06f), (SerwisX1 + .06f, BX1 - Wall) })
            b.BoxMinMax(ledCzerwony, s0, s1, y, y + ListwaH, BZ0 + Wall, BZ0 + Wall + ListwaD);                          // the south wall
        b.BoxMinMax(ledCzerwony, HandX1 + .2f, BX1 - Wall, ys - .06f, ys, BZ0 + Wall, BZ0 + Wall + .015f);
        // 7.12: the west wall's skirting ends where its glass begins (it ran on along the floor before the glass, 33 cm
        // inside it, and across the side entrance); the glass has its own, with the entrance left open (SzkloZachod)
        b.BoxMinMax(ledCzerwony, BX0 + Wall, BX0 + Wall + ListwaD, y, y + ListwaH, HandZ1 + .2f, WestGlassZ0);           // the west wall
        b.BoxMinMax(ledCzerwony, BX0 + Wall, BX0 + Wall + .015f, ys - .06f, ys, HandZ1 + .2f, BZ1 - Wall);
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
            b.BoxMinMax(ledCzerwony, cx - 2.1f, cx + 2.1f, y + .1f, y + .13f, cz + .3f, cz + .315f);
            for (int i = 0; i < 4; i++) R.HokerSkorzany(korzen, b, "SALON AUTO | kawiarnia: hoker", new Vector3(cx - 1.5f + i * 1f, y, cz + .85f));
            foreach (float sx in new[] { -1.1f, 1.1f }) Model(R.LampaWiszaca, "kawiarnia: lampa", cx + sx, FFL1 - Slab1, cz, 0f, false, 1f, true);
            BraxChampionsLetters3D.Text(b, biel, czern, "KAWIARNIA", new Vector3(cx, y + .6f, cz + .31f), 0f, .16f, .02f, .3f, 0f);
            W.Akcja("salon_auto_kawiarnia", "KAWIARNIA SALONU", "Kawa dla klientów salonu - zapraszamy.", new Vector3(cx, y, cz + 1.7f) * K);
            // (23:03 review: 6.5 m from the bar they stood in the hall's way, before KOMIS): by the bar, a black rug under each
            foreach (var (tx, tz) in new[] { (1053.4f, 294.4f), (1062.6f, 294.4f) })
            {
                b.BoxMinMax(dywan, tx - 2.3f, tx + 2.3f, y, y + .012f, tz - 1.2f, tz + 1.2f);
                Model(R.StolikOkragly, "kawiarnia: stolik", tx, y, tz, 0f);
                Model(R.FotelKoniak, "kawiarnia: fotel", tx - 1.45f, y, tz, 90f); Model(R.FotelKoniak, "kawiarnia: fotel", tx + 1.45f, y, tz, -90f);
            }
        }
        // by the east glass, looking at the SHOOTING BRAKE: two cognac lounge chairs and a side table
        Model(R.FotelKoniak, "hala: fotel", 1099.6f, y, 276.2f, -90f); Model(R.FotelKoniak, "hala: fotel", 1099.6f, y, 278.4f, -90f);
        Model(R.StolikBoczny, "hala: stolik", 1099.8f, y, 277.3f, 0f);
        // ---- the turntable in the atrium: a black polished disc 6.6 m, a steel rim, in a 12 cm step of black marble
        Obrotnica(b);
        // ---- every other car on a plinth: polished black stone 10 cm, a red band round it
        foreach (var a in Auta)
        {
            if (a.obrotnica) continue;
            // (the configurator's plinth takes its longest model: every BRAXHORN car can stand on it)
            float py = a.pietro ? FFL1 : FFL0, L = (a.konfig ? Auta.Where(c => !string.IsNullOrEmpty(c.paczka)).Max(c => c.dlugosc) : a.dlugosc) + .5f, Wd = a.konfig || a.paczka == Prestige || a.paczka == PaczkaAut6 ? 2.6f : 2.3f;
            var q = Quaternion.Euler(0f, a.yaw, 0f);
            b.RoundedBox(blatCzarny, new Vector3(a.x, py + Podest * .5f, a.z), new Vector3(Wd, Podest, L), .06f, q, 3);
            b.RoundedBox(czerwien, new Vector3(a.x, py + .055f, a.z), new Vector3(Wd + .024f, .03f, L + .024f), .07f, q, 3);
            W.Kolizja(new Vector3(a.x, py + Podest * .5f, a.z) * K, new Vector3(Wd, Podest, L) * K, q);
        }
        SciankaFelg(b, y);
        // ---- two palms in the atrium, in black planters (the atrium is 9.5 m high)
        foreach (var (px, pz) in new[] { (1099.6f, 299.6f), (1077.4f, 299.4f) })
        {
            KB(b, fascia, px - .8f, px + .8f, y, y + .9f, pz - .8f, pz + .8f);
            b.BoxMinMax(sciolka, px - .72f, px + .72f, y + .9f, y + .905f, pz - .72f, pz + .72f);
            Palmy.Add(new Vector3(px, y + .905f, pz));
        }
        Oprawy(b);
    }

    /// <summary>STREFA TUNINGU, the rims (owner 30.11 13:05: "Te felgi, gdzie stoją, mają być felgi bez opon. Na stojakach,
    /// na regałach"; his picture of the zone: rims standing on black shelves before a wall of timber slats): on the south wall
    /// a field of teak slats on a black backing, three black steel shelves, on each the five rims made in code
    /// (BraxChampionsFelgiKod: owner 16:58 "Te felgi … tragiczne … do wywalenia wszystkie … zrób lepiej sam" - the rims cut
    /// out of the collection's cars are gone), one column per design: the same five the configurator puts on the car.</summary>
    public const float FelgiX0 = 1086.7f, FelgiX1 = 1093.9f;
    public static int Felg;
    static Transform[] felgiNaAuto;
    public const string FelgiFolder = "Assets/Source/Mistrzowie/SalonWlasciciel/felgi/";
    public const float MuralW = 7f, MuralH = 3.66f, CokolH = .36f, PietroH = .95f;
    static void SciankaFelg(BraxChampionsMeshBatch b, float y)
    {
        // (owner 17:38 with his photo of rims on black marble: "tam, gdzie masz te felgi na tą ścianę, wstaw to zdjęcie, bo
        // tam jest tak goło"): his photo as the mural in a black frame, the shelves gone; (18:07 "te zdjęcie na całą szerokość i
        // trochę daj śmiało niżej"): as wide as the plinth (7 m), from the high step's top up, 3.66 m (his photo cropped 3 % at
        // the top and the bottom to stay under the ceiling), the high step's rims before it; (17:59 "Ja bym
        // dał jeszcze piętro nad felg[ami]"): the rims made in code on a stepped black marble plinth before it - a low step
        // in front, a high one behind, half the designs on each, each rim in a black cradle - STREFA TUNINGU on its front
        float x0 = FelgiX0, x1 = FelgiX1, zs = BZ0 + Wall, xc = (x0 + x1) * .5f;
        var plakat = ObrazWlasciciela("plakat_felgi", FelgiFolder, false);
        float mw = MuralW, mh = MuralH, obc = .5f * (1f - mh / (mw * 941f / 1672f));                     // his photo's 1672 x 941
        float my0 = y + PietroH + .06f, my1 = my0 + mh, mz = zs + .06f;
        b.BoxMinMax(czern, xc - mw * .5f - .06f, xc + mw * .5f + .06f, my0 - .06f, my1 + .06f, zs, mz - .005f);       // the frame
        if (plakat)
        {
            Vector3 P(float u, float v) => new Vector3(xc + mw * .5f - u * mw, my1 - v * mh, mz);          // u from the picture's left (east)
            b.QuadUV(plakat, P(0f, 1f), P(0f, 0f), P(1f, 0f), P(1f, 1f), new Vector2(0f, obc), new Vector2(0f, 1f - obc), new Vector2(1f, 1f - obc), new Vector2(1f, obc));
        }
        else
        {
            BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_FELGI_PLAKAT his photo is missing (" + FelgiFolder + "): black marble in its place");
            b.BoxMinMax(marmurCzarny, xc - mw * .5f, xc + mw * .5f, my0, my1, mz - .01f, mz);
            BraxChampionsLetters3D.Text(b, biel, czern, "BRAXHORN", new Vector3(xc, my0 + mh * .5f, mz + .005f), 0f, .5f, .04f, .14f, mw - 1f);
        }
        // the plinth: two steps, their sides black marble, their tops light marble (owner 18:17 "podest zrobił marmur czarny i
        // jasny - jasny na górę, czarny boki"), a red line at each edge, the zone's name on the front
        float px0 = xc - 3.5f, px1 = xc + 3.5f;
        float pz0 = zs + .12f, pzS = zs + .62f, pz1 = zs + 1.22f;                                      // the high step, the low one before it
        KB(b, marmurCzarny, px0, px1, y, y + PietroH - .02f, pz0, pzS);
        b.BoxMinMax(marmurJasny, px0 - .01f, px1 + .01f, y + PietroH - .02f, y + PietroH, pz0 - .01f, pzS + .01f);
        b.BoxMinMax(ledCzerwony, px0, px1, y + PietroH - .06f, y + PietroH - .03f, pzS, pzS + .006f);
        KB(b, marmurCzarny, px0, px1, y, y + CokolH - .02f, pzS, pz1);
        b.BoxMinMax(marmurJasny, px0 - .01f, px1 + .01f, y + CokolH - .02f, y + CokolH, pzS, pz1 + .01f);
        b.BoxMinMax(ledCzerwony, px0, px1, y + CokolH - .06f, y + CokolH - .03f, pz1, pz1 + .006f);
        BraxChampionsLetters3D.Text(b, biel, czern, "STREFA TUNINGU", new Vector3(xc, y + .1f, pz1 + .008f), 0f, .12f, .015f, .22f, 5f);
        W.Kolizja(new Vector3(xc, y + PietroH * .5f, (pz0 + pz1) * .5f) * K, new Vector3(px1 - px0, PietroH, pz1 - pz0) * K, Quaternion.identity);
        Felg = 0;
        int n = BraxChampionsFelgiKod.Wzory.Length, kol = (n + 1) / 2; float krok = (px1 - px0) / kol;
        for (int i = 0; i < n; i++)
        {
            bool gora = i >= kol;                                                                          // the first half below, the rest above
            float rx = px0 + krok * ((gora ? i - kol : i) + .5f), yp = y + (gora ? PietroH : CokolH);
            float zf = (gora ? pzS : pz1) - .16f, zc = zf - BraxChampionsFelgiKod.W * .5f;
            foreach (float sx in new[] { -1f, 1f })                                                            // the cradle: two black chocks
                b.RoundedBoxMinMax(czern, rx + sx * .19f - .05f, rx + sx * .19f + .05f, yp, yp + .07f, zc - .11f, zc + .11f, .015f, 2);
            BraxChampionsFelgiKod.Zbuduj(b, i, new Vector3(rx, yp + BraxChampionsFelgiKod.Rl + .045f, zf), Quaternion.identity);
            Felg++;
        }
        Debug.Log("MISTRZOWIE_SALON_FELGI rims=" + Felg + " designs=" + n + " mural=" + (plakat ? "his photo" : "missing") + " (made in code: BraxChampionsFelgiKod)");
    }

    // ---- his poster BRAXHORN SALON SAMOCHODOWY - SPORT CARS (owner 18:12 "Do salonu napewno znajdziesz gdzieś miejsce na to i
    // bilbord na mieście"; his pack salon-plakaty): a print in the hall and a billboard on the street corner
    public const string PlakatyFolder = "Assets/Source/Mistrzowie/SalonWlasciciel/plakaty/";
    public const float PlakatH = 4.62f, PlakatW = PlakatH * 1672f / 941f, BillX0 = 1102.6f, BillX1 = 1109.4f, BillZ = 309.5f, BillH = 6.2f;
    public static int Plakaty;
    // the print at the reception: from the floor to the gallery's ceiling (4.62 x 8.2 m) on the brand wall behind the
    // counter, facing the entrance, a red line round it; the rest of the 12 m wall black marble. (His wide version of the
    // poster - asked 30.11 21:05 - would take the whole wall.)
    static bool PlakatRecepcji(BraxChampionsMeshBatch b, float rx, float y, float wz1)
    {
        var m = ObrazWlasciciela("plakat_sport_cars", PlakatyFolder, false);
        if (!m) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_PLAKAT his poster is missing (" + PlakatyFolder + "): the reception keeps its letters"); return false; }
        float h = PlakatH, w = PlakatW, y0 = y + .1f;
        b.BoxMinMax(ledCzerwony, rx - w * .5f - .06f, rx + w * .5f + .06f, y0 - .06f, y0 + h + .06f, wz1, wz1 + .03f);
        Vector3 P(float u, float v) => new Vector3(rx + w * .5f - u * w, y0 + h - v * h, wz1 + .035f);           // u from his picture's left
        b.QuadUV(m, P(0f, 1f), P(0f, 0f), P(1f, 0f), P(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        Plakaty++;
        return true;
    }
    // the billboard: no thin posts (owner 16:39 on the paddock's sign: "Te słupy … strasznie") - one solid black slab 6.8 x
    // 6.2 x 0.5 m in the facade's graphite panels on a black marble plinth with a red line, at the forecourt's north-east
    // corner, east of the glass; his poster 6.4 x 3.6 m on both faces (the road's and the salon's), each in a black frame
    static void Billboard(BraxChampionsMeshBatch b, float yg)
    {
        var m = ObrazWlasciciela("plakat_sport_cars", PlakatyFolder, false);
        if (!m) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_BILLBOARD his poster is missing (" + PlakatyFolder + "): no billboard"); return; }
        float z0 = BillZ - .25f, z1 = BillZ + .25f, xc = (BillX0 + BillX1) * .5f;
        KB(b, marmurCzarny, BillX0 - .1f, BillX1 + .1f, yg, yg + .6f, z0 - .1f, z1 + .1f);
        b.BoxMinMax(ledCzerwony, BillX0 - .1f, BillX1 + .1f, yg + .6f, yg + .66f, z0 - .1f, z1 + .1f);
        KB(b, okladzina, BillX0, BillX1, yg + .66f, yg + BillH, z0, z1);
        b.BoxMinMax(ledCzerwony, BillX0, BillX1, yg + BillH - .2f, yg + BillH - .12f, z0 - .006f, z1 + .006f);
        float w = 6.4f, h = 3.6f, v0 = yg + 1.9f, obc = .5f * (1f - h / (w * 941f / 1672f));
        foreach (float sg in new[] { 1f, -1f })                                                      // the road's face (+z), the salon's
        {
            float zf = sg > 0f ? z1 : z0;
            b.BoxMinMax(czern, xc - w * .5f - .06f, xc + w * .5f + .06f, v0 - .06f, v0 + h + .06f, Mathf.Min(zf, zf + sg * .04f), Mathf.Max(zf, zf + sg * .04f));
            // u from his picture's left as seen from that side (the same corner order faces each side out)
            Vector3 P(float u, float v) => new Vector3(xc + sg * (w * .5f - u * w), v0 + h - v * h, zf + sg * .045f);
            b.QuadUV(m, P(0f, 1f), P(0f, 0f), P(1f, 0f), P(1f, 1f), new Vector2(0f, obc), new Vector2(0f, 1f - obc), new Vector2(1f, 1f - obc), new Vector2(1f, obc));
        }
        W.Kolizja(new Vector3(xc, yg + BillH * .5f, BillZ) * K, new Vector3(BillX1 - BillX0 + .2f, BillH, .7f) * K, Quaternion.identity);
        Plakaty++;
    }

    // the ceilings' lamps (the board's lines of light on the black ceilings): linear LED fittings 2.4 m long - a black
    // body, a glowing white lens under it - one row per column module, every 3 m, on the ground floor's, the gallery's
    // and the atrium's ceilings (the board: dense parallel lines of white light)
    public static int Opraw;
    static void Oprawy(BraxChampionsMeshBatch b)
    {
        float y0 = FFL1 - Slab1, y1 = Roof - SlabR, yA = RoofA - SlabR; const float pol = 1.2f;
        Opraw = 0;
        for (int k = 0; k < 25; k++)
        {
            float x = BX0 + ModN * (k + .5f);
            for (float z = BZ0 + 1.8f; z < BZ1 - 1.4f; z += 3f)
            {
                bool atrium = x > AX0 && z - pol > AZ0;
                if (x > AX0 && !atrium && z + pol > AZ0) continue;                                       // across the atrium's edge
                bool otwor = (x > LiftX0 - .2f && x < LiftX1 + .2f && z - pol < LiftZ1 + .2f) || (x > StairHoleX0 - .2f && x < StairX1 + .2f && z - pol < StairHoleZ1 + .2f);
                foreach (float yc in atrium ? new[] { yA } : otwor ? new[] { y1 } : new[] { y0, y1 })
                {
                    b.BoxMinMax(czern, x - .06f, x + .06f, yc - .06f, yc, z - pol, z + pol);
                    b.BoxMinMax(ledBialy, x - .045f, x + .045f, yc - .075f, yc - .06f, z - pol + .03f, z + pol - .03f);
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
                // 7.12 the skirting under the pane, inside and outside (never in the side entrance's bay)
                b.BoxMinMax(ledCzerwony, c + .02f, c + .02f + ListwaD, FFL0, FFL0 + ListwaH, u0, u1);
                b.BoxMinMax(ledCzerwony, c - .02f - ListwaD, c - .02f, FFL0, FFL0 + ListwaH, u0 - .04f, u1 + .04f);
            }
            b.BoxMinMax(szklo, c - .02f, c + .02f, yb1, ycR, u0, u1);
        }
        // the slab's band (black, both sides), the slab's own edge to the glass, the roof slab's edge outside
        b.BoxMinMax(fascia, c - .06f, c - .02f, yb0, yb1, WestGlassZ0, BZ1);
        b.BoxMinMax(fascia, c + .02f, c + .25f, yb0, yb1, WestGlassZ0, BZ1);
        b.BoxMinMax(ledCzerwony, c + .25f, c + .25f + ListwaD, FFL1, FFL1 + ListwaH, WestGlassZ0, BZ1 - .25f);   // 7.12 the gallery's floor at the west glass
        KB(b, sufit, c + .25f, c + Wall, FFL1 - Slab1, FFL1, WestGlassZ0, BZ1);
        b.BoxMinMax(fascia, c - .06f, c + .02f, ycR, Roof, WestGlassZ0, BZ1);
    }

    // a glass partition (black frames every 1.5 m) along z (at x = c) or along x (at z = c), a door gap (open)
    // bezRam: frameless glass (the VIP offices, 18:46): no posts between the panes, a slim channel top and bottom
    static void Przeszklenie(BraxChampionsMeshBatch b, bool wzdluzZ, float c, float a, float e, float y0, float y1, (float d0, float d1) drzwi, bool bezRam = false)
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
            if (bezRam) Bx(stal, u0, u1, -.025f, .025f, y0, y0 + .05f);
            else for (int i = 0; i <= n; i++) Bx(czern, u0 + i * m - .03f, u0 + i * m + .03f, -.04f, .04f, y0, y1);
            Bx(szklo, u0, u1, -.012f, .012f, y0, y1);
            // 7.12 the skirting: a red base rail under the panes, round the posts' feet (the door gap between the runs stays open)
            float pol = (bezRam ? .025f : .04f) + ListwaD;
            Bx(ledCzerwony, u0, u1, -pol, pol, y0, y0 + ListwaH);
            Kol(u0, u1, y0, y1);
        }
        if (drzwi.d1 - drzwi.d0 > .05f)
        {
            Bx(bezRam ? stal : czern, drzwi.d0, drzwi.d1, -.04f, .04f, y0 + dh, y0 + dh + .06f);
            Bx(szklo, drzwi.d0, drzwi.d1, -.012f, .012f, y0 + dh + .06f, y1);
            Kol(drzwi.d0, drzwi.d1, y0 + dh, y1);
        }
        Bx(bezRam ? stal : czern, a, e, -.05f, .05f, y1 - .06f, y1);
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
            b.BoxMinMax(szklo, x0 + .04f, x1 - .04f, y0 + .04f, y0 + 1f, zr - .008f, zr + .008f);
            b.BoxMinMax(czern, x0 - .02f, x0 + .02f, y0 - Rise, y0 + 1.06f, zr - .02f, zr + .02f);              // (22:59, every balustrade: a post at every pane)
        }
        b.Tube(czerwien, new Vector3(StairX0, FFL0 + 1.1f, zr), new Vector3(StairX1, FFL1 + 1.0f, zr), .025f, 8);   // the red handrail
        W.Kolizja(new Vector3((StairX0 + StairX1) * .5f, (FFL0 + FFL1) * .5f + .6f, zr) * K, new Vector3(StairX1 - StairX0, .9f, .06f) * K,
                  Quaternion.Euler(0f, 0f, Mathf.Atan2(FFL1 - FFL0, StairX1 - StairX0) * Mathf.Rad2Deg));
    }

    static void Obrotnica(BraxChampionsMeshBatch b)
    {
        float y = FFL0;
        // (owner 18:33 "te koło … mniejsze … premium i ma się kręcić auto"): a 5.4 m disc (the coupé's corners within it), no
        // broad marble ring - a polished steel ring 8 cm round it, the board's white LED ring set in the floor round that (rings
        // without caps: a ring's caps are discs over the whole turntable, the steel one fought the disc's top)
        b.Lathe(stal, new Vector3(TurnX, y, TurnZ), new[] { new Vector2(TurnR + .02f, 0f), new Vector2(TurnR + .1f, 0f), new Vector2(TurnR + .1f, TurnH), new Vector2(TurnR + .02f, TurnH) }, 64, Quaternion.identity, false, false);
        b.Lathe(ledBialy, new Vector3(TurnX, y, TurnZ), new[] { new Vector2(TurnR + .16f, .002f), new Vector2(TurnR + .26f, .002f), new Vector2(TurnR + .26f, .006f), new Vector2(TurnR + .16f, .006f) }, 64, Quaternion.identity, false, false);
        W.Kolizja(new Vector3(TurnX, y + TurnH * .5f, TurnZ) * K, new Vector3((TurnR + .1f) * 1.75f, TurnH, (TurnR + .1f) * 1.75f) * K, Quaternion.identity);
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
        b.BoxMinMax(marmurCzarny, LiftX0, LiftX1, y, y + 1.1f, LiftZ1 - .03f, LiftZ1 + .03f);                // (22:46: black stone, a red line on it - was a plain steel panel)
        b.BoxMinMax(ledCzerwony, LiftX0, LiftX1, y + 1.1f, y + 1.14f, LiftZ1 - .035f, LiftZ1 + .035f);
        W.KolizjaMM(LiftX0 * K, LiftX1 * K, y * K, (y + 1.1f) * K, (LiftZ1 - .05f) * K, (LiftZ1 + .05f) * K);
        // (owner 30.11 22:41-22:46 on the gallery's previews - 30 m of bare floor from the stairs, teak desks, a teak bar wall
        // on plain plaster, camel rugs, no red line anywhere: "Co tam jeszcze na górze musisz zrobić?", "zrób tą górę,
        // przygotuj ładnie"; "Zaraz ci dostarczę auta na górę, bo ja już generuję"): the ground floor's language upstairs -
        // the walls' red LED skirting, band and ceiling line, black stone walls behind the atelier, the director and the bar,
        // the counters' desks (a red plinth, veined black stone, a red band, the thick black top), black rugs, his poster on
        // the west wall and in the director's office, and three black plinths edged in red on the open middle for the cars
        // he is making (MiejscaPietra)
        float yt = Roof - SlabR, zs = BZ0 + Wall, xw = BX0 + Wall;
        b.BoxMinMax(ledCzerwony, xw, BX1 - Wall, y + 3.2f, y + 3.35f, zs, zs + .05f);                          // the south wall: the hall's band at 3.2 m
        b.BoxMinMax(ledCzerwony, xw, BX1 - Wall, yt - .06f, yt, zs, zs + .015f);                               // its line under the ceiling
        foreach (var (s0, s1) in new[] { (xw, LiftX0), (LiftX1, StairHoleX0), (StairX1, BX1 - Wall) })          // its skirting (not across the lift and the stairwell)
            b.BoxMinMax(ledCzerwony, s0, s1, y, y + .08f, zs, zs + .015f);
        b.BoxMinMax(ledCzerwony, xw, xw + .015f, y, y + .08f, zs, WestGlassZ0);                                 // the west wall: skirting and ceiling line
        b.BoxMinMax(ledCzerwony, xw, xw + .015f, yt - .06f, yt, zs, WestGlassZ0);
        // ---- the atelier: a black stone wall with its lit name, the client's table (a polished black top 3.2 x 1.4 m on two
        // stone slabs, a red band under it), six chairs, the samples on it (leather, wool, stone, teak, lacquer, steel)
        float tx = 1048f, tz = 274f;
        b.BoxMinMax(marmurCzarny, xw, LiftX0 - .3f, y, yt, zs, zs + .03f);
        b.RoundedBox(blatCzarny, new Vector3(tx, y + .745f, tz), new Vector3(3.2f, .05f, 1.4f), .02f, 3);
        b.BoxMinMax(czerwien, tx - 1.5f, tx + 1.5f, y + .68f, y + .72f, tz - .62f, tz + .62f);
        foreach (float sx in new[] { -1.4f, 1.4f }) b.BoxMinMax(marmurCzarny, tx + sx - .06f, tx + sx + .06f, y, y + .68f, tz - .6f, tz + .6f);
        W.KolizjaMM((tx - 1.6f) * K, (tx + 1.6f) * K, y * K, (y + .77f) * K, (tz - .7f) * K, (tz + .7f) * K);
        foreach (float sx in new[] { -1f, 0f, 1f }) { Model(R.Krzeslo, "atelier: krzesło", tx + sx, y, tz - 1.15f, 0f, false); Model(R.Krzeslo, "atelier: krzesło", tx + sx, y, tz + 1.15f, 180f, false); }
        b.BoxMinMax(dywan, tx - 2.6f, tx + 2.6f, y, y + .012f, tz - 2f, tz + 2f);
        Model(R.Kredens, "atelier: kredens", tx, y, zs + .35f, 0f);
        foreach (float sx in new[] { -1.9f, 1.9f }) Model(R.LampaWiszaca, "atelier: lampa", tx + sx * .5f, yt, tz, 0f, false, 1f, true);
        Material[] probki = { skora, dywan, marmurCzarny, drewno, czerwien, stal };
        for (int i = 0; i < probki.Length; i++) b.BoxMinMax(probki[i], tx - 1.2f + i * .45f, tx - .9f + i * .45f, y + .77f, y + .79f, tz - .15f, tz + .15f);
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "ATELIER", new Vector3(tx, y + 2.62f, zs + .035f), 0f, .34f, .03f, .2f, 5f);
        W.Akcja("salon_auto_atelier", "ATELIER BRAXHORN", "Skóra, karbon, felgi, kolor - personalizacja auta przy stole z doradcą.", new Vector3(tx, y, tz - 2f) * K);
        // the west wall by the atelier: his poster 5.9 x 3.3 m in a red LED frame (the reception's print; another picture of
        // his takes its place when he sends one for the gallery)
        {
            var plakat = ObrazWlasciciela("plakat_sport_cars", PlakatyFolder, false);
            if (plakat)
            {
                float h = 3.3f, w = h * 1672f / 941f, y0 = y + .5f;
                b.BoxMinMax(ledCzerwony, xw, xw + .03f, y0 - .06f, y0 + h + .06f, tz - w * .5f - .06f, tz + w * .5f + .06f);
                Vector3 P(float u, float v) => new Vector3(xw + .035f, y0 + h - v * h, tz - w * .5f + u * w);         // u from his picture's left (seen from the hall)
                b.QuadUV(plakat, P(0f, 1f), P(0f, 0f), P(1f, 0f), P(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                Plakaty++;
            }
        }
        // ---- the open middle (between the two rows of columns): three plinths for the cars he is making for the gallery -
        // polished black stone 10 cm, a red band round it, as every car's downstairs; a car placed there (pietro) brings its own
        foreach (var (px, pz, yaw) in MiejscaPietra)
        {
            if (px == S9X && pz == S9Z) continue;
            if (Auta.Any(a => a.pietro && Mathf.Abs(a.x - px) < 1f && Mathf.Abs(a.z - pz) < 1f)) continue;
            var q = Quaternion.Euler(0f, yaw, 0f);
            b.RoundedBox(blatCzarny, new Vector3(px, y + Podest * .5f, pz), new Vector3(2.3f, Podest, MiejsceL), .06f, q, 3);
            b.RoundedBox(czerwien, new Vector3(px, y + .055f, pz), new Vector3(2.324f, .03f, MiejsceL + .024f), .07f, q, 3);
            W.Kolizja(new Vector3(px, y + Podest * .5f, pz) * K, new Vector3(2.3f, Podest, MiejsceL) * K, q);
        }
        // ---- the lounge by the west glass (the view over the car park): two sofas facing the glass, a low table before each
        foreach (float sz in new[] { 290.5f, 297.5f })
        {
            b.BoxMinMax(dywan, 1041.2f, 1046f, y, y + .012f, sz - 1.7f, sz + 1.7f);
            Model(R.Sofa, "piętro: sofa z widokiem", 1044.6f, y + .012f, sz, -90f);
            Model(R.Stolik, "piętro: stolik", 1042.6f, y + .012f, sz, 0f);
        }
        Donica(b, BX0 + Wall + .6f, y, 294f, .7f, .7f, .6f, 1);
        // ---- along the north glass (over the street): the finance and leasing advisers' four desks in the counters' language,
        // a monitor, the adviser's black leather armchair by the glass and a cognac lounge chair for the client, a black rug
        // under each pair, plants between
        for (int i = 0; i < 4; i++)
        {
            float dx = 1052.5f + i * 5.2f, dz = 297.6f;
            if (i % 2 == 0) b.BoxMinMax(dywan, dx - 1.6f, dx + 6.8f, y, y + .012f, dz - 2.2f, dz + 2f);
            BiurkoCzarne(b, dx, y, dz);
            BraxKatalog.Monitor(kat, new Vector3(dx + .2f, y + .77f, dz + .08f), Vector3.forward, i, 24f);
            BraxKatalog.KeyboardMouse(kat, new Vector3(dx + .2f, y + .77f, dz + .26f), Vector3.forward);
            Model(R.Fotel, "piętro: fotel doradcy", dx + .2f, y + .012f, dz + 1.15f, 180f, false);
            Model(R.FotelKoniak, "piętro: fotel klienta", dx - .1f, y + .012f, dz - 1.25f, 0f, false);
            if (i < 3) Donica(b, dx + 2.6f, y, dz + 1.6f, .6f, .6f, .5f);
        }
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "FINANSOWANIE / LEASING", new Vector3(1060.3f, y + .34f, 295.38f), 180f, .14f, .02f, .3f, 0f);
        b.BoxMinMax(marmurCzarny, 1057.2f, 1063.4f, y, y + .7f, 295.4f, 295.6f);                              // the zone's low sign wall
        b.BoxMinMax(ledCzerwony, 1057.2f, 1063.4f, y + .7f, y + .74f, 295.38f, 295.62f);
        W.KolizjaMM(1057.2f * K, 1063.4f * K, y * K, (y + .7f) * K, 295.4f * K, 295.6f * K);
        // ---- the director's office (glass, between the lift and the stairwell): its back wall black stone with his poster
        // framed over the desk, the counters' desk, his black leather armchair, two cognac lounge chairs for the clients
        Przeszklenie(b, false, 268.5f, LiftX1 + .3f, StairHoleX0 - .3f, y, yt, (1061f, 1062.6f));
        Przeszklenie(b, true, LiftX1 + .3f, zs, 268.5f, y, yt, (268.5f, 268.5f));   // no door
        Przeszklenie(b, true, StairHoleX0 - .3f, zs, 268.5f, y, yt, (268.5f, 268.5f));
        float ox = 1062.2f, oz = 264.6f;
        b.BoxMinMax(marmurCzarny, LiftX1 + .3f, StairHoleX0 - .3f, y, yt, zs, zs + .03f);
        b.BoxMinMax(dywan, ox - 2.4f, ox + 2.4f, y, y + .012f, oz - 1.7f, oz + 2.5f);
        BiurkoCzarne(b, ox, y, oz);
        Model(R.Fotel, "dyrekcja: fotel", ox, y + .012f, oz - 1.15f, 0f, false);
        foreach (float sx in new[] { -.65f, .65f }) Model(R.FotelKoniak, "dyrekcja: fotel gościa", ox + sx, y + .012f, oz + 1.25f, 180f, false);
        BraxKatalog.Monitor(kat, new Vector3(ox - .4f, y + .77f, oz - .05f), Vector3.back, 0, 27f);
        BraxKatalog.KeyboardMouse(kat, new Vector3(ox - .4f, y + .77f, oz - .28f), Vector3.back);
        Model(R.LampaWiszaca, "dyrekcja: lampa", ox, yt, oz, 0f, false, 1f, true);
        Model(R.Komoda, "dyrekcja: komoda", LiftX1 + 1.1f, y, zs + .33f, 0f);
        Donica(b, StairHoleX0 - .85f, y, zs + .5f, .6f, .6f, .6f, 1);
        {
            var plakat = ObrazWlasciciela("plakat_sport_cars", PlakatyFolder, false);
            if (plakat)
            {
                float w = 2.6f, h = w * 941f / 1672f, y0 = y + 1.55f, zf = zs + .03f;
                b.BoxMinMax(czern, ox - w * .5f - .04f, ox + w * .5f + .04f, y0 - .04f, y0 + h + .04f, zf, zf + .025f);
                Vector3 P(float u, float v) => new Vector3(ox + w * .5f - u * w, y0 + h - v * h, zf + .03f);
                b.QuadUV(plakat, P(0f, 1f), P(0f, 0f), P(1f, 0f), P(1f, 1f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
                Plakaty++;
            }
        }
        BraxChampionsLetters3D.Text(b, ledCzerwony, czerwien, "DYREKCJA", new Vector3(1062.2f, y + 3.2f, 268.5f + .05f), 0f, .2f, .02f, .16f, 3f);
        // ---- SALON VIP over the atrium: the bar along the south wall - a black stone wall from the floor to the ceiling, the
        // back bar's black stone panel with three black shelves lit red under their edges, the counter in the counters'
        // language (a red plinth, black stone, a red band, the thick black top), five stools; two lounges facing the atrium
        float bx0 = 1081f, bx1 = 1095f, bz = zs;
        b.BoxMinMax(marmurCzarny, bx0 - 1.2f, bx1 + 1.2f, y, yt, bz, bz + .03f);
        b.BoxMinMax(ledCzerwony, bx0 + .08f, bx1 - .08f, y, y + .08f, bz + .75f, bz + 1.25f);
        b.BoxMinMax(marmurCzarny, bx0, bx1, y + .08f, y + 1.05f, bz + .7f, bz + 1.3f);
        b.RoundedBox(blatCzarny, new Vector3((bx0 + bx1) * .5f, y + 1.08f, bz + 1f), new Vector3(bx1 - bx0 + .2f, .06f, .76f), .02f, 3);
        b.BoxMinMax(ledCzerwony, bx0, bx1, y + .93f, y + 1.01f, bz + 1.3f, bz + 1.312f);                          // its red band under the top
        W.KolizjaMM(bx0 * K, bx1 * K, y * K, (y + 1.11f) * K, (bz + .62f) * K, (bz + 1.38f) * K);
        b.BoxMinMax(marmurCzarny, bx0, bx1, y + 1.2f, y + 3.6f, bz, bz + .3f);                                    // the back bar's black stone panel
        for (int i = 0; i < 3; i++)
        {
            float ysh = y + 1.6f + i * .55f;
            b.BoxMinMax(czern, bx0 + .3f, bx1 - .3f, ysh, ysh + .03f, bz + .3f, bz + .55f);
            b.BoxMinMax(ledCzerwony, bx0 + .3f, bx1 - .3f, ysh - .012f, ysh, bz + .53f, bz + .55f);
        }
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "SALON VIP", new Vector3((bx0 + bx1) * .5f, y + 3.72f, bz + .035f), 0f, .3f, .03f, .14f, bx1 - bx0 - 1f);
        // the bottles on the back bar's three shelves: real ones (Poly Haven Wine Bottles 01), in groups of three (owner
        // 30.11 08:19: "nic nie wymyślamy ... na pewno jest do pobrania" - nothing made of blobs)
        // 8.12 (owner 20:18 "Alkochol ... wszędzie gdzie jest ma być ten mój prawdziwy"): each group is one of HIS sets now;
        // Poly Haven's three only when his pack is not here
        for (int rzad = 0; rzad < 3; rzad++)
            for (int gr = 0; gr < 2; gr++)
            {
                float gx = bx0 + 2.6f + gr * 6.6f + rzad * .9f, gy = y + 1.63f + rzad * .55f;
                if (BraxChampionsAlkohol.Zestaw(korzen, new Vector3(gx + .16f, gy, bz + .42f) * K, Vector3.right, SalonVipButelkaWys * K, "SALON AUTO salon VIP | bar")) continue;
                for (int k = 0; k < 3; k++)
                    Model(R.Butelka(rzad + gr * 2 + k), "salon VIP: butelka", gx + k * .16f, gy, bz + .42f, 37f * (k + rzad), false);
            }
        b.BoxMinMax(ledCzerwony, bx0, bx1, y + 3.6f, y + 3.65f, bz + .3f, bz + .32f);
        for (int i = 0; i < 5; i++) R.HokerSkorzany(korzen, b, "SALON AUTO | salon VIP: hoker", new Vector3(bx0 + 1.5f + i * 2.75f, y, bz + 1.85f));
        foreach (float px in new[] { bx0 + 3.5f, bx1 - 3.5f }) Model(R.LampaWiszaca, "salon VIP: lampa nad barem", px, yt, bz + 1f, 0f, false, 1f, true);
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
        b.BoxMinMax(ledCzerwony, 1075.88f, 1076.22f, y + 2.6f, y + 2.65f, 276.3f, 279.7f);
        BraxKatalog.Tv(kat, new Vector3(1076.205f, y + 1.45f, 278f), Vector3.right, 98f, 1, false, "SALON AUTO | salon VIP: ekran");
        Donica(b, BX1 - .8f, y, AZ0 - .8f, .7f, .7f, .6f, 1); Donica(b, 1076.05f, y, 275.6f, .6f, .6f, .6f); Donica(b, BX1 - .8f, y, zs + .6f, .7f, .7f, .75f, 2);
    }

    /// <summary>The gallery's places for the cars the owner is making (30.11 22:46 "Zaraz ci dostarczę auta na górę"): black
    /// plinths on the open middle between the rows of columns, turned to the stairs' side. A car added to Auta with
    /// pietro at one of them stands on its own plinth there.</summary>
    public static readonly (float x, float z, float yaw)[] MiejscaPietra = { (1046.6f, 283.4f, 25f), (1058.6f, 282f, -25f), (1070.2f, 283.4f, 25f) };
    public const float MiejsceL = 5.4f;

    // a desk in the counters' language (the ground floor's VIP offices): a red LED plinth, a veined black stone body, a red
    // band, the thick polished black top (w x 0.9 m); its collider
    static void BiurkoCzarne(BraxChampionsMeshBatch b, float dx, float y, float dz, float w = 2.2f)
    {
        float h = w * .5f;
        b.BoxMinMax(ledCzerwony, dx - h + .15f, dx + h - .15f, y + .012f, y + .08f, dz - .3f, dz + .3f);
        b.BoxMinMax(marmurCzarny, dx - h + .1f, dx + h - .1f, y + .08f, y + .68f, dz - .38f, dz + .38f);
        b.BoxMinMax(czerwien, dx - h + .095f, dx + h - .095f, y + .68f, y + .72f, dz - .385f, dz + .385f);
        b.RoundedBox(blatCzarny, new Vector3(dx, y + .745f, dz), new Vector3(w, .05f, .9f), .02f, 3);
        W.KolizjaMM((dx - h) * K, (dx + h) * K, y * K, (y + .77f) * K, (dz - .45f) * K, (dz + .45f) * K);
    }

    // a glass balustrade 1.1 m along a line (x0,z0)-(x1,z1) on the slab at y, its collider
    // (owner 30.11 22:58-22:59 on the atrium's edge, one glass slab under one steel rail: "nie rób takiej jednej całej
    // rampy, rób takie przedziałki pomiędzy … zrób może czerwoną tą rampę, u góry i przedziałki"; "globalnie … Jedną bryłę
    // robicie te rampy. Do barierki" - a rule for every balustrade): never one slab - panes of at most 1.5 m, each its
    // own, between black posts on a black shoe, the handrail on top red
    public const float BalPrzeslo = 1.5f;
    static void Balustrada(BraxChampionsMeshBatch b, float x0, float x1, float z0, float z1, float y)
    {
        bool wzdluzX = Mathf.Abs(z1 - z0) < .01f;
        float a = Mathf.Min(wzdluzX ? x0 : z0, wzdluzX ? x1 : z1), e = Mathf.Max(wzdluzX ? x0 : z0, wzdluzX ? x1 : z1), c = wzdluzX ? z0 : x0;
        void Bx(Material m, float u0, float u1, float v, float y0, float y1)
        { if (wzdluzX) b.BoxMinMax(m, u0, u1, y0, y1, c - v, c + v); else b.BoxMinMax(m, c - v, c + v, y0, y1, u0, u1); }
        int n = Mathf.Max(1, Mathf.CeilToInt((e - a) / BalPrzeslo - .001f)); float krok = (e - a) / n;
        Bx(czern, a, e, .03f, y, y + .05f);                                                                   // the shoe
        for (int i = 0; i <= n; i++) Bx(czern, a + i * krok - .025f, a + i * krok + .025f, .025f, y + .05f, y + 1.05f);   // a post at every division
        for (int i = 0; i < n; i++) Bx(szklo, a + i * krok + .04f, a + (i + 1) * krok - .04f, .008f, y + .09f, y + 1.01f);   // the panes
        Bx(czerwien, a, e, .035f, y + 1.05f, y + 1.1f);                                                       // the red handrail
        if (wzdluzX) W.KolizjaMM(a * K, e * K, y * K, (y + 1.1f) * K, (c - .05f) * K, (c + .05f) * K);
        else W.KolizjaMM((c - .05f) * K, (c + .05f) * K, y * K, (y + 1.1f) * K, a * K, e * K);
    }

    // ================================================================ the names on the fascia
    static void Szyldy(BraxChampionsMeshBatch b)
    {
        // on the black upper wall (the board): BRAXHORN in white 1.5 m capitals, AUTO PREMIUM under it between two red bars -
        // over the entrance on the front (north), in the side's middle on the east
        float y1 = Roof - SlabR + 1.75f, y2 = Roof - SlabR + .62f, p = FasciaP;
        float wA = BraxChampionsLetters3D.Width("AUTO PREMIUM", .58f, .22f);
        float xb = (DoorX0 + DoorX1) * .5f, zc = (BZ0 + BZ1) * .5f;
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "BRAXHORN", new Vector3(xb, y1, BZ1 + p), 0f, 1.5f, .1f, .1f, 0f);
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "AUTO PREMIUM", new Vector3(xb, y2, BZ1 + p), 0f, .58f, .06f, .22f, 0f);
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "BRAXHORN", new Vector3(BX1 + p, y1, zc), 90f, 1.5f, .1f, .1f, 0f);
        BraxChampionsLetters3D.Text(b, ledBialy, czern, "AUTO PREMIUM", new Vector3(BX1 + p, y2, zc), 90f, .58f, .06f, .22f, 0f);
        foreach (float sg in new[] { -1f, 1f })
        {
            float d = wA * .5f + 1.5f;
            b.BoxMinMax(czerwien, xb + sg * d - .9f, xb + sg * d + .9f, y2 + .22f, y2 + .34f, BZ1 + p, BZ1 + p + .04f);
            b.BoxMinMax(czerwien, BX1 + p, BX1 + p + .04f, y2 + .22f, y2 + .34f, zc + sg * d - .9f, zc + sg * d + .9f);
        }
    }

    // ================================================================ the configurator's screen (the owner's picture)
    // His 1916 x 821 picture and its PODGLĄD car in the eight paints come from his encrypted pack (the repository is
    // public; unity-tools/mistrzowie/salon/konfigurator_podglady.py, install_owner_media.py). The numbers below are his
    // picture's own pixels: the cut-out of the PODGLĄD car (its edges lie on the picture's black) and the eight swatches.
    public const string KonfFolder = "Assets/Source/Mistrzowie/SalonWlasciciel/konfigurator/";
    public const float KonfW = 6.6f, KonfPxW = 1916f, KonfPxH = 821f, KonfY0 = 1.12f;
    public static readonly float[] KonfOtworX = { 0f, 1210f, 1872f, 1916f }, KonfOtworY = { 0f, 226f, 565f, 821f };
    public static readonly float[] KonfPolaX = { 88f, 208f, 227f, 346f, 365f, 485f, 503f, 622f }, KonfPolaY = { 277f, 364f, 393f, 481f };
    public static readonly string[] KonfNazwy = { "CZERWONY", "BIAŁY", "CZARNY", "SREBRNY", "NIEBIESKI", "ZIELONY", "POMARAŃCZOWY", "ŻÓŁTY" };
    public static readonly string[] KonfPliki = { "czerwony", "bialy", "czarny", "srebrny", "niebieski", "zielony", "pomaranczowy", "zolty" };
    // the paint each swatch gives the real car ([0] = the car's own red, left as it is)
    public static readonly Color[] KonfLakiery =
    {
        new Color(.66f, 0f, 0f), new Color(.90f, .90f, .91f), new Color(.02f, .02f, .025f), new Color(.56f, .57f, .59f),
        new Color(.02f, .12f, .50f), new Color(.04f, .33f, .06f), new Color(.85f, .30f, .02f), new Color(.92f, .68f, .03f),
    };
    static BraxChampionsKonfigurator konfigurator;
    // a car the configurator can show: its root, its paint's renderers and slots, its own wheels' renderers, the code rims'
    // sets (one per design) and the tyres' (one per size)
    sealed class KonfModel
    {
        public string nazwa, plik; public Transform korzen;
        public readonly List<(Renderer r, int gniazdo)> lakier = new List<(Renderer, int)>();
        public readonly List<Renderer> wlasne = new List<Renderer>();
        public readonly List<(Renderer r, int gniazdo)> tablice = new List<(Renderer, int)>();
        public readonly List<(Renderer r, int gniazdo)> zaciski = new List<(Renderer, int)>();
        public GameObject[] felgi, opony;
    }
    static readonly List<KonfModel> konfModele = new List<KonfModel>();
    public const string TablicaPlik = BraxMiastoAssety.Baza + "pojazdy_salon_tablica/tablica.bytes";
    static readonly List<BraxSeat> konfSiedziska = new List<BraxSeat>();
    // the FELGI field of his picture: the big rim (the car's own) and the five small ones under it (the five designs), pixels
    public static readonly float[] KonfFelgaDuza = { 806f, 222f, 1050f, 468f };
    public const float KonfFelgiX0 = 699f, KonfFelgiKrok = 100f, KonfFelgiW = 78f, KonfFelgiY0 = 466f, KonfFelgiY1 = 546f;
    public const int KonfFelgiSloty = 5;                                            // the small rims his picture shows

    /// <summary>The configurator's car's rims (owner 30.11 16:51 "felgi możesz wymienić"): its own rim's renderers (to hide),
    /// and for each code design a set of four on its wheels - each at the own rim's outer face, the own rim's diameter, the
    /// brake disc behind - off until chosen.</summary>
    // a car in the hall: its materials (glTF's, made city PBR) take the interior light, not the street's blue-and-olive
    static void SwiatloWnetrza(GameObject car)
    {
        var done = new HashSet<Material>();
        foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m && done.Add(m) && m.HasProperty("_SkyColor")) BraxChampionsInteriorLight.Apply(m, BraxChampionsInteriorLight.Walls);
    }

    /// <summary>The wheels of a body that has none (owner 30.11 22:58-23:11, his new cars - Tripo bodies of 150 000 triangles
    /// without wheels: "Koła trzeba dorobić i pomalować je", "Tylko odnowić je i koło dać"): the rims made in code
    /// (BraxChampionsFelgiKod: his own designs' rims with their brake discs and his BRAXHORN cap) and code tyres at the
    /// body's arches. Built from the car's data alone (the axles, the track, the tyre's radius and width measured from the
    /// model by auta_tripo.py) - the same numbers place the body, so the wheels sit in its arches. Their own LOD group:
    /// the rims while the car is near, the tyres alone further off, then nothing.</summary>
    public static int KolZKodu;
    static void KolaZKodu(Transform autoRoot, Auto a, KonfModel km)
    {
        if (a.kolaR <= 0f || felgiNaAuto == null) return;
        var root = new GameObject("SALON AUTO | " + a.nazwa + " | koła z kodu").transform;
        root.SetParent(autoRoot, false);
        int cal = a.cal > 0 ? a.cal : 20;
        var opony = BraxChampionsFelgiKod.Opony(root, Folder + "/OponyAuto", K, a.kolaR, a.kolaS, new[] { cal });
        var felgi = new List<Renderer>(); var gumy = new List<Renderer>();
        foreach (float oz in new[] { a.osP, a.osT })
            foreach (float sg in new[] { 1f, -1f })
            {
                var lico = new Vector3(sg * (a.kolaX - .015f), a.kolaR, oz) * K;        // the rim's face 1.5 cm inside the tyre's outer face
                var f = BraxChampionsFelgiKod.Kopia(felgiNaAuto, a.felga, root, lico, new Vector3(sg, 0f, 0f), Vector3.up, cal / 19f, "felga " + BraxChampionsFelgiKod.Wzory[a.felga].nazwa + " " + cal + "\"");
                var o = BraxChampionsFelgiKod.Kopia(opony, 0, root, lico, new Vector3(sg, 0f, 0f), Vector3.up, 1f, "opona " + cal + "\"");
                felgi.AddRange(f.GetComponentsInChildren<Renderer>(true)); gumy.AddRange(o.GetComponentsInChildren<Renderer>(true));
            }
        if (km != null) { km.wlasne.AddRange(felgi); km.wlasne.AddRange(gumy); }
        // his badge on the nose: the rims' BRAXHORN cap (his picture), 7.5 cm, on the body's point the tool measured
        if (a.znaczekN.sqrMagnitude > .01f)
        {
            var zb = new BraxChampionsMeshBatch();
            BraxChampionsFelgiKod.Znaczek(zb, a.znaczek + Vector3.up * a.przeswit + a.znaczekN.normalized * .001f, a.znaczekN, .075f);
            var zt = zb.Build(root, "SALON AUTO | " + a.nazwa + " | znaczek BRAXHORN", Folder, true, K);
            if (zt) felgi.AddRange(zt.GetComponentsInChildren<Renderer>(true));
        }
        if (km == null)
        {
            var grupa = root.gameObject.AddComponent<LODGroup>();
            grupa.SetLODs(new[] { new LOD(.12f, felgi.Concat(gumy).ToArray()), new LOD(.015f, gumy.ToArray()) });
            grupa.RecalculateBounds();
        }
    }

    // the far LOD of an owner's car (its _lod1.glb, the same textures): placed exactly as the LOD0 copy, a LODGroup on the
    // exhibit (LOD0 while the car is a fifth of the screen, LOD1 to 1.5 %, then culled). Not on the configurator's car (its
    // paint and wheels change on LOD0 only).
    public static int Lody;
    static void Lod1(Transform root, GameObject copy, Auto a)
    {
        string path = Plik(a, "_lod1");
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_LOD1 " + a.nazwa + ": " + path + " missing - the car has no far LOD"); return; }
        var lod = UnityEngine.Object.Instantiate(src, copy.transform.parent, false);
        lod.name = "LOD1 " + a.plik;
        BraxAutaPoprawki.Zastosuj(lod.transform, a.plik, "_lod1");
        BraxChampionsCarBuilder.ApplyCarPbr(lod); SwiatloWnetrza(lod);
        foreach (var c in lod.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var grupa = root.gameObject.AddComponent<LODGroup>();
        grupa.SetLODs(new[] { new LOD(.2f, copy.GetComponentsInChildren<Renderer>(true)), new LOD(.015f, lod.GetComponentsInChildren<Renderer>(true)) });
        grupa.RecalculateBounds();
        Lody++;
    }

    // the configurator's wheels (owner 30.11 16:51 "felgi możesz wymienić"; 18:08 "rozmiar można dać do wyboru od 17 do 21"):
    // the car's four wheels are the top-most nodes with `kola` in their name; each one's renderers (its rim, tyre, disc)
    // are its own wheel, hidden while a code wheel is on. A code wheel = the code rim (BraxChampionsFelgiKod, built at 19"
    // with its brake disc) scaled to the chosen size + a code tyre from the rim's bead to the car's own tyre's outer
    // radius and width: a bigger rim, a lower tyre - the wheel's size stays (as in the real world). Groups: one per design
    // (four rims), one per size (four tyres); the screen switches them (BraxChampionsKonfigurator).
    public static readonly int[] Cale = { 17, 18, 19, 20, 21 };
    struct KoloSalonu
    {
        public Vector3 srodek;
        public float promien, szerokosc;
        public (int, int) RozmiarMm => (Mathf.RoundToInt(1000f * promien / K), Mathf.RoundToInt(1000f * szerokosc / K));
        public Vector3 Lico()
        {
            return srodek + Vector3.right * (Mathf.Sign(srodek.x) * (szerokosc * .5f - .015f * K));
        }
    }

    static Bounds ObwiedniaSiatki(Transform rama, IEnumerable<Renderer> elementy)
    {
        Bounds pomiar = default; bool start = true;
        foreach (var r in elementy)
        {
            var filtr = r.GetComponent<MeshFilter>();
            if (!filtr || !filtr.sharedMesh) continue;
            var macierz = rama.worldToLocalMatrix * r.localToWorldMatrix;
            foreach (var v in filtr.sharedMesh.vertices)
            {
                var punkt = macierz.MultiplyPoint3x4(v);
                if (start) { pomiar = new Bounds(punkt, Vector3.zero); start = false; }
                else pomiar.Encapsulate(punkt);
            }
        }
        if (start) throw new InvalidOperationException("brak wierzchołków modelu salonu");
        return pomiar;
    }

    static List<KoloSalonu> KolaModelu(Transform root, GameObject copy, Auto a, KonfModel km)
    {
        var wynik = new List<KoloSalonu>(4);
        if (a.kolaR > 0f)
        {
            foreach (float z in new[] { a.osP, a.osT })
                foreach (float strona in new[] { -1f, 1f })
                    wynik.Add(new KoloSalonu { srodek = new Vector3(strona * (a.kolaX - a.kolaS * .5f), a.kolaR, z) * K,
                        promien = a.kolaR * K, szerokosc = a.kolaS * K });
            return wynik;
        }
        foreach (var t in copy.GetComponentsInChildren<Transform>(true))
        {
            if (string.IsNullOrEmpty(a.kola) || t.name.IndexOf(a.kola, StringComparison.OrdinalIgnoreCase) < 0) continue;
            bool wewnatrzKola = false;
            for (var p = t.parent; p && p != copy.transform; p = p.parent)
                if (p.name.IndexOf(a.kola, StringComparison.OrdinalIgnoreCase) >= 0) { wewnatrzKola = true; break; }
            if (wewnatrzKola) continue;
            var elementy = t.GetComponentsInChildren<Renderer>(true);
            if (elementy.Length == 0) continue;
            var b = ObwiedniaSiatki(root, elementy);
            wynik.Add(new KoloSalonu { srodek = b.center, promien = b.extents.y, szerokosc = b.size.x });
            if (km != null) km.wlasne.AddRange(elementy);
        }
        return wynik;
    }

    static void KonfFelgi(Transform root, Auto a, KonfModel km, List<KoloSalonu> kola)
    {
        if (felgiNaAuto == null) return;
        var wz = BraxChampionsFelgiKod.Wzory;
        km.felgi = new GameObject[wz.Length + 1];
        for (int k = 0; k < wz.Length; k++)
        {
            var grupa = new GameObject("SALON AUTO | konfigurator: felgi " + wz[k].nazwa + " (wybór na ekranie)");
            grupa.transform.SetParent(root, false);
            foreach (var kolo in kola)
                BraxChampionsFelgiKod.Kopia(felgiNaAuto, k, grupa.transform, kolo.Lico(), Vector3.right * Mathf.Sign(kolo.srodek.x), Vector3.up, 1f, "felga " + wz[k].nazwa);
            foreach (var t in grupa.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);   // switched at run time
            grupa.SetActive(false);
            km.felgi[k + 1] = grupa;
        }
        // the tyres, one set per size: from the bead of the rim at that size to the car's own tyre (nominal metres, built x K)
        var szablonyOpon = new Dictionary<(int, int), Transform[]>();
        foreach (var kolo in kola)
        {
            var roz = kolo.RozmiarMm;
            if (!szablonyOpon.ContainsKey(roz))
                szablonyOpon[roz] = BraxChampionsFelgiKod.Opony(root, Folder + "/OponyAuto", K, kolo.promien / K, kolo.szerokosc / K, Cale);
        }
        km.opony = new GameObject[Cale.Length];
        for (int s = 0; s < Cale.Length; s++)
        {
            var grupa = new GameObject("SALON AUTO | konfigurator: opony " + Cale[s] + "\" (wybór na ekranie)");
            grupa.transform.SetParent(root, false);
            foreach (var kolo in kola)
            {
                var roz = kolo.RozmiarMm;
                BraxChampionsFelgiKod.Kopia(szablonyOpon[roz], s, grupa.transform, kolo.Lico(), Vector3.right * Mathf.Sign(kolo.srodek.x), Vector3.up, 1f, "opona " + Cale[s] + "\"");
            }
            foreach (var t in grupa.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            grupa.SetActive(false);
            km.opony[s] = grupa;
        }
        Debug.Log("MISTRZOWIE_SALON_KONFIGURATOR_FELGI auto=" + a.nazwa + " ownWheel=" + km.wlasne.Count + " wheels=" + kola.Count + " designs=" + wz.Length +
                  " sizes=" + string.Join("/", Cale) + " tyreDiameters=" + string.Join("/", kola.Select(k => (2f * k.promien / K).ToString("F3"))) + "m");
    }

    /// <summary>his picture as a lit screen material: 1:1 (no rescale to a power of two - the cut-out and the picture
    /// round it must keep the same sharpness), mip-mapped, clamped</summary>
    static Material ObrazWlasciciela(string plik, string folder = KonfFolder, bool ekran = true)
    {
        string path = folder + plik + ".png";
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
        if (!ekran)
        {
            // a print on the wall (his photo): lit by the hall, nothing glows
            var pm = BraxChampionsHarbour.Surface("salon_auto_wydruk_" + plik, Color.white, .55f, 0f);
            pm.SetTexture("_MainTex", tex); EditorUtility.SetDirty(pm);
            BraxChampionsInteriorLight.Apply(pm, BraxChampionsInteriorLight.Ceilings);       // (18:43 "czemu ten plakat taki ciemny")
            return pm;
        }
        // lit from behind like every screen of the catalogue: a dark base and the picture as its light
        var mt = BraxChampionsHarbour.Surface("salon_auto_konfigurator_" + plik, new Color(.06f, .06f, .065f), .12f, 0f, new Color(.92f, .92f, .95f));
        mt.SetTexture("_MainTex", tex); mt.SetTexture("_EmissionMap", tex); EditorUtility.SetDirty(mt);
        return mt;
    }

    /// <summary>The screen on the south wall: his picture round the PODGLĄD cut-out (a 3 x 3 grid of quads, no seam), the
    /// cut-out in its own renderer (its material is swapped for the chosen paint), a black casing behind; the
    /// configurator at the counter. False (nothing built) when his pack is not there.</summary>
    static bool EkranKonfiguratora(BraxChampionsMeshBatch b, float kx, float y)
    {
        konfigurator = null;
        var obraz = ObrazWlasciciela("konfigurator");
        var podglady = new Material[KonfPliki.Length];
        for (int i = 0; i < podglady.Length; i++) podglady[i] = ObrazWlasciciela("podglad_" + i + "_" + KonfPliki[i]);
        if (!obraz || podglady.Any(m => !m))
        {
            BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_KONFIGURATOR the owner's picture is missing (" + KonfFolder + "): the wall keeps the three catalogue screens");
            return false;
        }
        float w = KonfW, h = w * KonfPxH / KonfPxW, y0 = y + KonfY0, y1 = y0 + h, zs = BZ0 + Wall + .06f;
        b.BoxMinMax(czern, kx - w * .5f - .04f, kx + w * .5f + .04f, y0 - .04f, y1 + .04f, BZ0 + Wall, zs - .012f);   // the screen's casing
        // (seen from the hall, looking south: the picture's left is at the east)
        var pt = ObrazKonfiguratora(b, obraz, podglady[0], new Vector3(kx, (y0 + y1) * .5f, zs), w, "SALON AUTO | konfigurator: podgląd (auto w wybranym lakierze)");
        // 5.12 (owner: "konfigurator ... że się wyświetla na ścianie i w monitorze"): the same screen on the counter's monitor
        // (34" 21:9, the picture's own proportion) facing the stools, its PODGLĄD repainted with the wall's; the laptop beside it
        BraxKatalog.Materials();
        const float MonW = .80f, MonZ = 266.30f; float monH = MonW * KonfPxH / KonfPxW, monY0 = y + 1.055f + .13f;
        b.BoxMinMax(BraxKatalog.BlackMatt, kx - MonW * .5f - .008f, kx + MonW * .5f + .008f, monY0 - .02f, monY0 + monH + .008f, MonZ - .028f, MonZ - .004f);   // its bezel and back
        b.BoxMinMax(BraxKatalog.AluDark, kx - .03f, kx + .03f, y + 1.055f, monY0, MonZ - .07f, MonZ - .04f);                                       // the neck
        b.BoxMinMax(BraxKatalog.AluDark, kx - .16f, kx + .16f, y + 1.055f, y + 1.063f, MonZ - .16f, MonZ + .04f);                                // the foot
        var pm = ObrazKonfiguratora(b, obraz, podglady[0], new Vector3(kx, monY0 + monH * .5f, MonZ), MonW, "SALON AUTO | konfigurator: monitor na ladzie, podgląd");
        // the screen's frame for the game: +x = the picture's right (west), +y up
        var ekran = new GameObject("SALON AUTO | konfigurator: ekran (środek obrazu)").transform;
        ekran.SetParent(korzen, false); ekran.position = new Vector3(kx, (y0 + y1) * .5f, zs) * K; ekran.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
        var go = new GameObject("SALON AUTO | konfigurator (dotknij lakieru na ekranie)");
        go.transform.SetParent(korzen, false); go.transform.position = new Vector3(kx, y, 267.9f) * K;
        var k = go.AddComponent<BraxChampionsKonfigurator>();
        k.ekran = ekran; k.szer = w * K; k.wys = h * K; k.promien = 2.6f;
        k.pola = new Rect[KonfNazwy.Length];
        for (int i = 0; i < k.pola.Length; i++)
        {
            int kol = i % 4, rz = i / 4;
            k.pola[i] = Rect.MinMaxRect(KonfPolaX[kol * 2] / KonfPxW, KonfPolaY[rz * 2] / KonfPxH, KonfPolaX[kol * 2 + 1] / KonfPxW, KonfPolaY[rz * 2 + 1] / KonfPxH);
        }
        k.nazwy = (string[])KonfNazwy.Clone(); k.lakiery = (Color[])KonfLakiery.Clone();
        k.podglad = pt; k.podgladMonitor = pm; k.podglady = podglady;
        konfigurator = k;
        return true;
    }

    /// <summary>His configurator picture as a screen facing the hall (+z): centre c, w wide (the picture's own proportion),
    /// his picture's left at +x; the 3 x 3 grid round the PODGLĄD cut-out into b, the cut-out its own renderer (returned: its
    /// material is swapped for the chosen paint).</summary>
    static Renderer ObrazKonfiguratora(BraxChampionsMeshBatch b, Material obraz, Material podglad, Vector3 c, float w, string nazwa)
    {
        float h = w * KonfPxH / KonfPxW;
        Vector3 P(float px, float py) => new Vector3(c.x + w * .5f - px / KonfPxW * w, c.y + h * .5f - py / KonfPxH * h, c.z);
        Vector2 UV(float px, float py) => new Vector2(px / KonfPxW, 1f - py / KonfPxH);
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                if (i == 1 && j == 1) continue;
                float xa = KonfOtworX[i], xb = KonfOtworX[i + 1], ya = KonfOtworY[j], yb = KonfOtworY[j + 1];
                b.QuadUV(obraz, P(xa, yb), P(xa, ya), P(xb, ya), P(xb, yb), UV(xa, yb), UV(xa, ya), UV(xb, ya), UV(xb, yb));
            }
        var pb = new BraxChampionsMeshBatch();
        float ox0 = KonfOtworX[1], ox1 = KonfOtworX[2], oy0 = KonfOtworY[1], oy1 = KonfOtworY[2];
        pb.QuadUV(podglad, P(ox0, oy1), P(ox0, oy0), P(ox1, oy0), P(ox1, oy1), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        var t = pb.Build(korzen, nazwa, Folder, false, K);
        var r = t ? t.gameObject.GetComponentsInChildren<Renderer>(true).FirstOrDefault() : null;
        if (r) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);           // its material is swapped while playing
        return r;
    }

    /// <summary>After the cars stand: the configurator gets its car - the paint's renderers and slots, the camera's view of it.</summary>
    static void PodlaczKonfigurator()
    {
        if (!konfigurator) throw new InvalidOperationException("SALON | Brak konfiguratora.");
        var a = Auta.First(c => c.konfig);
        konfigurator.siedziska = konfSiedziska.Where(x => x).ToArray();
        // the models (owner 17:44 "wszystkie samochody … powinny być w konfiguratorze"; 17:45 "musi się zgadzać z tym, co mamy
        // na stanie"): the car standing there first, then the other BRAXHORN cars of the salon
        konfigurator.modele = konfModele.Select(km => new BraxChampionsKonfigurator.Model
        {
            nazwa = km.nazwa, plik = km.plik, korzen = km.korzen ? km.korzen.gameObject : null,
            nadwozie = km.lakier.Select(l => l.r).ToArray(), gniazda = km.lakier.Select(l => l.gniazdo).ToArray(),
            felgaWlasna = km.felgi != null ? km.wlasne.ToArray() : new Renderer[0],
            felgiGrupy = km.felgi ?? new GameObject[0], oponyGrupy = km.opony ?? new GameObject[0],
            tablice = km.tablice.Select(t => t.r).ToArray(), tabliceGniazda = km.tablice.Select(t => t.gniazdo).ToArray(),
            zaciski = km.zaciski.Select(t => t.r).ToArray(), zaciskiGniazda = km.zaciski.Select(t => t.gniazdo).ToArray(),
        }).ToArray();
        // the plate for the player's nick (owner 17:51; salon/tablica_nick.py, the pack salon-tablica)
        konfigurator.tablica = AssetDatabase.LoadAssetAtPath<TextAsset>(TablicaPlik);
        if (!konfigurator.tablica) BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_TABLICA " + TablicaPlik + " missing: no TABLICA in the configurator");
        konfigurator.cale = Cale;
        konfigurator.felgiNazwy = new[] { "SERYJNE" }.Concat(BraxChampionsFelgiKod.Wzory.Select(w => w.nazwa)).ToArray();
        var kolory=new[]{"SREBRO","GRAFIT","CZERŃ","BRĄZ","TYTAN"};
        konfigurator.wykonczenia=new[]{""}.Concat(BraxChampionsFelgiKod.Wzory.Select(w=>kolory[w.kolor])).ToArray();
        konfigurator.probkiFelg=new[]{Color.white}.Concat(BraxChampionsFelgiKod.Wzory.Select(w=>BraxChampionsFelgiKod.Probka(w.kolor))).ToArray();
        foreach(var km in konfModele)
        {
            if((km.plik=="E7" || km.plik=="GT4") && (km.zaciski.Count!=4 || km.lakier.Count==0))
                throw new InvalidOperationException("SALON | Brak lakieru lub kompletu zacisków "+km.plik);
            if(km.wlasne.Count<4 || km.felgi==null || km.opony==null || km.felgi.Length!=konfigurator.felgiNazwy.Length || km.opony.Length!=Cale.Length ||
                km.felgi.Skip(1).Concat(km.opony).Any(q=>!q || q.transform.childCount!=4))
                throw new InvalidOperationException("SALON | Niespójne komplety kół "+km.plik);
        }
        var pola = new List<Rect> { Rect.MinMaxRect(KonfFelgaDuza[0] / KonfPxW, KonfFelgaDuza[1] / KonfPxH, KonfFelgaDuza[2] / KonfPxW, KonfFelgaDuza[3] / KonfPxH) };
        for (int i = 0; i < Mathf.Min(KonfFelgiSloty, BraxChampionsFelgiKod.Wzory.Length); i++)   // (all of them on the panel's buttons)
        {
            float x0 = KonfFelgiX0 + i * KonfFelgiKrok;
            pola.Add(Rect.MinMaxRect(x0 / KonfPxW, KonfFelgiY0 / KonfPxH, (x0 + KonfFelgiW) / KonfPxW, KonfFelgiY1 / KonfPxH));
        }
        konfigurator.polaFelg = pola.ToArray();
        konfigurator.UstawModel(0);                                                    // (the scene saved with the standing car's state)
        // ZOBACZ AUTO: from the hall's side, three quarters on its front
        konfigurator.okoAuta = new Vector3(a.x - 4.6f, FFL0 + 1.5f, a.z + 4.4f) * K; konfigurator.celAuta = new Vector3(a.x, FFL0 + .62f, a.z) * K;
        Debug.Log("MISTRZOWIE_SALON_KONFIGURATOR models=" + konfigurator.modele.Length + " (" + string.Join(", ", konfModele.Select(m => m.plik + ":" + m.lakier.Count + "/" + m.wlasne.Count)) + ")" +
                  " plates=" + konfModele.Sum(m => m.tablice.Count) + " calipers=" + konfModele.Sum(m => m.zaciski.Count) + " paints=" + KonfNazwy.Length + " rims=" + konfigurator.felgiNazwy.Length + " sizes=" + Cale.Length + " seats=" + konfigurator.siedziska.Length);
    }

    // Legacy bodies store their lacquer in an atlas. The original UVs, normal maps and
    // metallic/roughness maps also identify the finish independently of glass, trim and lamps.
    static void LakierAtlasu(Auto a, KonfModel km)
    {
        Vector4 powierzchnia; // authored G (roughness), B (metallic), linear luminance of the base coat
        switch (a.plik)
        {
            case "graphite_bx10014":
                powierzchnia = ProfilLakieru(82f / 255f, 139f / 255f, .255f, .259f, .267f); break;
            case "storm_bx10016":
                powierzchnia = ProfilLakieru(.34f, .35f, .08f, .33f, .43f); break;
            case "hyper_bx10017":
                powierzchnia = ProfilLakieru(.34f, .35f, .30f, .13f, .43f); break;
            case "titan_bx10015":
                powierzchnia = ProfilLakieru(.34f, .20f, .52f, .54f, .57f); break;
            default: return;
        }
        if (km.lakier.Count == 0) return;
        var slot = km.lakier[0];
        var zrodlo = slot.r.sharedMaterials[slot.gniazdo];
        string path = Folder + "/lakier_atlas_" + a.plik + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m)
        {
            m = new Material(zrodlo);
            BraxZapisAssetu.Utworz(m, path);
        }
        else m.CopyPropertiesFromMaterial(zrodlo);
        m.EnableKeyword("BRAX_SALON_LAKIER");
        m.SetVector("_SalonProfilLakieru", powierzchnia);
        EditorUtility.SetDirty(m);
        foreach (var pole in km.lakier)
        {
            var ms = pole.r.sharedMaterials;
            ms[pole.gniazdo] = m;
            pole.r.sharedMaterials = ms;
        }
    }

    static string NazwaMaterialuAtlasu(Auto a)
    {
        switch (a.plik)
        {
            case "graphite_bx10014": return "tripo_mat_25863a71-7624-40a3-8fbb-70c082c472dd";
            default: return a.kolaR > 0f ? "Nadwozie | lakier w atlasie" : null;
        }
    }

    static Vector4 ProfilLakieru(float roughness, float metallic, float r, float g, float b)
    {
        var liniowy = new Color(r, g, b).linear;
        return new Vector4(roughness, metallic, .2126f * liniowy.r + .7152f * liniowy.g + .0722f * liniowy.b, 0f);
    }

    // ================================================================ the cars, the palms, the lights
    public static bool WlewPrestige(Auto a) => a.paczka == Prestige && (a.plik == "E7" || a.plik == "GT4");
    static string Plik(Auto a, string dopisek = "") => a.paczka == Prestige ? Prestige+a.plik+dopisek.ToUpperInvariant()+".glb"
                                                     : !string.IsNullOrEmpty(a.paczka) ? BraxMiastoAssety.Baza + a.paczka + "/" + a.plik + dopisek + ".glb"
                                                     : BraxChampionsKolekcjaAut.Folder + a.plik + ".glb";

    // konfModel: a copy at the configurator's place for its MODEL choice (hidden, no AKCJA, no far LOD, not in the list)
    static bool Postaw(Transform g, Auto a, bool konfModel = false)
    {
        float y = a.pietro ? FFL1 + Podest : a.obrotnica ? FFL0 + TurnH : FFL0 + Podest;
        if (!konfModel) Ekspozycja.Add((a.plik, new Vector3(a.x, y + a.przeswit, a.z), a.yaw, a.dlugosc));   // (a body on code wheels: lifted by its clearance)
        string path = WlewPrestige(a) ? BraxSalonKolekcja.Wlewy + a.plik + ".glb" : Plik(a);
        var source = a.paczka == PaczkaAut5 ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? AssetDatabase.LoadAllAssetsAtPath(path).OfType<GameObject>().FirstOrDefault();
        if (a.paczka != PaczkaAut5 && !source) throw new InvalidOperationException((string.IsNullOrEmpty(a.paczka) ? "the collection GLB" : "the owner's pack " + a.paczka) + " is not imported: " + path);
        // the turntable's disc turns with the car on it (BraxChampionsObrot: only while the camera is near, never static-batched)
        Transform rodzic = g;
        if (a.obrotnica)
        {
            var obr = new GameObject("SALON AUTO | obrotnica (kręci się)").transform;
            obr.SetParent(g, false); obr.position = new Vector3(TurnX, FFL0, TurnZ) * K;
            var db = new BraxChampionsMeshBatch();
            db.Cylinder(blatCzarny, new Vector3(0f, 0f, 0f), TurnR, TurnH, 64, true);                   // polished black stone, one slab
            db.Cylinder(stal, new Vector3(0f, 0f, 0f), TurnR + .02f, TurnH - .01f, 48, false);              // its steel edge
            db.Build(obr, "SALON AUTO | obrotnica tarcza", Folder, true, K);
            var spin = obr.gameObject.AddComponent<BraxChampionsObrot>(); spin.os = Vector3.up; spin.stopniNaSekunde = 9f; spin.zasieg = 140f;   // a turn in 40 s
            var rb = obr.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            rodzic = obr;
        }
        var root = new GameObject("SALON AUTO | " + a.nazwa + (konfModel ? " | konfigurator (wybór MODEL)" : " | ekspozycja")).transform;
        root.SetParent(rodzic, false);
        root.position = new Vector3(a.x, y, a.z) * K;
        root.rotation = Quaternion.Euler(0f, a.yaw, 0f);
        try
        {
            return ZbudujModel(root, source, a, y, konfModel);
        }
        catch
        {
            UnityEngine.Object.DestroyImmediate((a.obrotnica ? rodzic : root).gameObject);
            throw;
        }
    }

    // 10.12 (owner 12:12 "Wszystkim to dać nasze znaczki"; 12:28 "na kierownicy też dawaj ... Znaczek nasz"; 13:01 "Znaczki
    // zostawić"): the BRAXHORN cap (the rims' badge, his picture) where the model marks it - BX_Znaczek_<where> at its middle,
    // its child BX_Znaczek_<where>_N out along the surface (auta_salonu_04.py): the normal from the two (no axis convention in
    // between); built under the mark in a frame turned and scaled back to the world's, so the steering wheel's turns it
    static void Znaczki(GameObject copy, Auto a)
    {
        foreach (var t in copy.GetComponentsInChildren<Transform>(true).ToArray())
        {
            if (!t.name.StartsWith("BX_Znaczek_", StringComparison.Ordinal) || t.name.EndsWith("_N", StringComparison.Ordinal)) continue;
            var tn = t.Find(t.name + "_N");
            if (!tn) { BraxBuildQuality.Warn("DO POPRAWKI SALON_ZNACZEK " + a.plik + " " + t.name + ": brak " + t.name + "_N"); continue; }
            var n = tn.position - t.position; if (n.sqrMagnitude < 1e-8f) continue; n.Normalize();
            var h = new GameObject("znaczek BRAXHORN").transform; h.SetParent(t, false); h.rotation = Quaternion.identity;
            var ls = t.lossyScale; h.localScale = new Vector3(1f / Mathf.Max(1e-5f, ls.x), 1f / Mathf.Max(1e-5f, ls.y), 1f / Mathf.Max(1e-5f, ls.z));
            bool ster = t.name.IndexOf("Kierownica", StringComparison.Ordinal) >= 0;
            var zb = new BraxChampionsMeshBatch();
            BraxChampionsFelgiKod.Znaczek(zb, n * .001f, n, ster ? .055f : .075f);
            var zt = zb.Build(h, "SALON AUTO | " + a.nazwa + " | znaczek BRAXHORN " + t.name.Substring("BX_Znaczek_".Length), Folder, false, K);
            if (zt && ster) foreach (var x in zt.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(x.gameObject, 0);
            ZnaczkiAut++;
        }
    }
    public static int ZnaczkiAut;

    static bool ZbudujModel(Transform root, GameObject source, Auto a, float y, bool konfModel)
    {
        // Both GLB packs use metres, y=0 at the floor and +Z towards the front. Apply
        // world scale outside the prefab to preserve its authored root and quantized node transforms.
        var ramaModelu = new GameObject("MODEL | metry GLB").transform;
        ramaModelu.SetParent(root, false);
        ramaModelu.localPosition = Vector3.up * (a.przeswit * K);
        ramaModelu.localScale = Vector3.one * K;
        if (a.paczka == Prestige) ramaModelu.localRotation = Quaternion.Euler(0f,-90f,0f);
        var copy = a.paczka == PaczkaAut5 ? BraxSalonKolekcja.Wczytaj(a.plik, Folder, ramaModelu, konfModel)
            : UnityEngine.Object.Instantiate(source, ramaModelu, false);
        copy.name = a.plik + " | GLB";
        if (WlewPrestige(a)) BraxSalonKolekcja.WlewGLB(copy);
        BraxAutaPoprawki.Zastosuj(copy.transform, a.plik);                            // 2.01: okrągłe koła, wycięte drzwi (przed materiałami i lakierem konfiguratora)
        // a configurator's model (the car standing there, or a hidden copy for MODEL): its paint = the GLB's material of
        // that name (read before the PBR conversion replaces the materials; the renderers and their slots stay)
        KonfModel km = null;
        if (a.konfig || konfModel)
        {
            km = new KonfModel { nazwa = a.nazwa, plik = a.plik, korzen = root };
            string atlas = NazwaMaterialuAtlasu(a);

            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i]) continue;
                    if (!string.IsNullOrEmpty(a.farba) && ms[i].name == a.farba) km.lakier.Add((r, i));
                    if (atlas != null && ms[i].name == atlas) km.lakier.Add((r, i));
                    if (ms[i].name.StartsWith("Rejestracja")) km.tablice.Add((r, i));          // its plates (17:51: the player's nick)
                    bool prestigeZacisk = a.paczka == Prestige && ms[i].name == "Lacquer" &&
                        (r.name.StartsWith("Caliper_", StringComparison.Ordinal) || (r.transform.parent && r.transform.parent.name.StartsWith("Caliper_", StringComparison.Ordinal)));
                    if (prestigeZacisk || ms[i].name.StartsWith("Zacisk") || ms[i].name.IndexOf("caliper", StringComparison.OrdinalIgnoreCase) >= 0) km.zaciski.Add((r, i));   // its calipers
                }
            }
        }
        BraxChampionsCarBuilder.ApplyCarPbr(copy);
        Znaczki(copy, a);
        if (km != null && string.IsNullOrEmpty(a.farba)) LakierAtlasu(a, km);
        SwiatloWnetrza(copy);                                                          // the car lit as inside the hall
        var bounds = ObwiedniaSiatki(root, copy.GetComponentsInChildren<Renderer>(true));
        var kola = KolaModelu(root, copy, a, km);
        // The four wheels must occupy four separate arches, touch the display floor, and be
        // shorter than the body. A box on its flank can pass a width/length check alone.
        float bladStyku = kola.Count > 0 ? kola.Max(k => Mathf.Abs(k.srodek.y - k.promien)) / K : float.PositiveInfinity;
        bool czteryNadkola = kola.Count == 4 && kola.Select(k => (k.srodek.x > 0, k.srodek.z > 0)).Distinct().Count() == 4;
        if (!czteryNadkola || bladStyku > .09f || Mathf.Abs(bounds.size.z / K - a.dlugosc) > .12f
            || bounds.size.y >= bounds.size.z * .5f || bounds.size.x >= bounds.size.z * .65f)
            throw new InvalidOperationException("SALON_AUTO_NIE_STOI_NA_KOLACH " + a.nazwa + " length=" + (bounds.size.z / K).ToString("F3")
                + " expected=" + a.dlugosc + " wheels=" + kola.Count + " groundError=" + bladStyku.ToString("F3"));
        if (a.kolaR > 0f)
        {
            KolaZKodu(root, a, km);
            foreach (var k in kola)
                bounds.Encapsulate(new Bounds(k.srodek, new Vector3(k.szerokosc, 2f * k.promien, 2f * k.promien)));
        }
        if (km != null) KonfFelgi(root, a, km, kola);
        else if (a.paczka == PaczkaAut5) Lody++;
        else if (!string.IsNullOrEmpty(a.paczka)) Lod1(root, copy, a);
        Debug.Log("MISTRZOWIE_SALON_POZYCJA " + a.plik + " wheels=" + kola.Count + " groundErrorMetres=" + bladStyku.ToString("F3")
            + " lengthMetres=" + (bounds.size.z / K).ToString("F3") + " forward=+Z up=+Y");
        foreach (var c in root.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var box = root.gameObject.AddComponent<BoxCollider>(); box.center = bounds.center; box.size = bounds.size;
        if(km!=null && a.paczka==Prestige && km.lakier.Count==0) throw new InvalidOperationException("Brak lakieru " + a.plik);
        if (km != null && km.lakier.Count == 0)
            BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_KONFIGURATOR_LAKIER no material \"" + a.farba + "\" on " + a.plik + ": the screen works, this model keeps its paint");
        // 2.01: E7 i GT dostają drzwi z BraxAutaPoprawki; auto przy konfiguratorze też się otwiera (własna klamka, 52 cm)
        BraxChampionsDrzwiSalonuBuild.Przygotuj(root, a.plik, !konfModel, K);
        if (a.paczka == PaczkaAut5) BraxSalonKolekcja.Podlacz(root, copy, a.plik);
        if (km != null) konfModele.Add(km);
        if (konfModel) { root.gameObject.SetActive(false); return true; }
        if (a.kolaR > 0f) KolZKodu += 4;
        W.Akcja("salon_auto_" + a.plik, a.nazwa, a.nazwa + " - " + a.opis, (new Vector3(a.x, y, a.z) + Quaternion.Euler(0f, a.yaw, 0f) * new Vector3(-1.9f, 0f, .4f)) * K);
        naSprzedaz.Add((a, root, y));
        return true;
    }

    // 5.12 (owner: "Auto Braxhorn ... też płatne i to sporo"; "w salonie nie ma tych aut ... one stoją przed areną tymczasowo"):
    // every car on display is FOR SALE - KUP at its right side (its description stays at its left), the price below; the bought
    // car waits on its own bay of the customers' car park, west row, nose to the aisle (BraxChampionsSalonSprzedaz)
    static readonly List<(Auto a, Transform root, float y)> naSprzedaz = new List<(Auto, Transform, float)>();
    public static long Cena(Auto a)
    {
        switch (a.plik)
        {
            case "E7": return 1950000;      // the star on the turntable: a mid-engined coupé
            case "roadster_bx10009": return 1450000;
            case "s2_spider_bx10008": return 1650000;
            case "l8_bx10011": return 1150000;         // the flagship saloon
            case "graphite_bx10014": return 1350000;
            case "metalik_bx10010": return 1480000;
            case "GT4": return 1100000;
            case "hypergt_bx10018": return 3900000;    // the hypercar (9.12)
            case "grancoupe_bx10019": return 1550000;
            case "vanta_bx10020": return 2150000;     // 10.12 his Work cars
            case "r9_bx10021": return 1890000;
            case "storm_bx10016": return 890000;
            case "hyper_bx10017": return 4900000;      // the hypercar
            case "titan_bx10015": return 690000;       // the pickup
            case "b69_bx10022": return 1600000;
            case "v77_bx10023": return 2900000;
            case "k88_bx10024": return 1750000;
            case "s62_bx10025": return 1850000;
            case "gt_bx10026": return 2350000;
            case "k6_bx10027": return 1290000;         // the pickup
            default: throw new InvalidOperationException("Salon | Brak ceny katalogowej " + a.plik);
        }
    }
    static void Sprzedawca(Transform g)
    {
        int n = naSprzedaz.Count;
        // 2.01 (the sixteenth car): the west row holds 15 bought cars (its first bay is the S9 auction's), the next wait in the east
        // row's three bays before the disabled ones
        int zachod = Mathf.FloorToInt((Z1 - 6f - Z0 - 1.5f) / BayW) - 1;
        if (n != Auta.Length || n > zachod + 3) throw new InvalidOperationException("Salon | Brak auta lub miejsca odbioru.");
        var s = g.gameObject.AddComponent<BraxChampionsSalonSprzedaz>();
        s.auta = new Transform[n]; s.kolaKodu = new Transform[n]; s.nazwy = new string[n]; s.pliki = new string[n]; s.opisy = new string[n];
        s.kolaWzor = new string[n]; s.ceny = new long[n]; s.punkty = new Vector3[n]; s.odbior = new Transform[n];
        for (int i = 0; i < n; i++)
        {
            var (a, root, y) = naSprzedaz[i];
            s.auta[i] = root; // The stock wheels are children of this car and travel with its copy.
            s.nazwy[i] = a.nazwa; s.pliki[i] = a.plik; s.opisy[i] = a.opis ?? ""; s.kolaWzor[i] = a.kola ?? ""; s.ceny[i] = Cena(a);
            s.punkty[i] = (new Vector3(a.x, y, a.z) + Quaternion.Euler(0f, a.yaw, 0f) * new Vector3(a.plik == "k88_bx10024" ? -1.9f : 1.9f, 0f, .4f)) * K;
            var bay = new GameObject("SALON AUTO | odbiór kupionego auta " + (i + 2) + " | " + a.nazwa).transform; bay.SetParent(g, false);
            float wysun = Mathf.Max(0f, a.dlugosc - BayD + .5f) * .5f;                 // a car longer than the bay: its nose out to the aisle, not its tail in the kerb
            bool wsch = i >= zachod;
            bay.position = (wsch ? new Vector3((AisleX1 + EastBaysX1) * .5f - wysun, Y, EastBaysZ0 + .5f + (i - zachod + .5f) * BayW)
                                 : new Vector3((HedgeX1 + AisleX0) * .5f + wysun, Y, Z0 + 1.5f + (i + 1.5f) * BayW)) * K;
            bay.rotation = Quaternion.Euler(0f, wsch ? -90f : 90f, 0f);
            s.odbior[i] = bay;
        }
        s.skala = K;
        // 5.12 KUP at the configurator: the configured car is bought there and delivered as configured
        if (konfigurator) { s.konfigurator = konfigurator; konfigurator.sprzedaz = s; }
        s.silnikBieg = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineIdleAudio);
        s.silnikNiskie = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineRevAudio);
        s.silnikWysokie = AssetDatabase.LoadAssetAtPath<AudioClip>(BraxChampionsCarBuilder.EngineHighAudio);
        Debug.Log("MISTRZOWIE_SALON_SPRZEDAZ cars=" + n + " bays west row 2.." + (Mathf.Min(n, zachod) + 1) + " east row " + Mathf.Max(0, n - zachod) + " (owner 5.12: the salon's cars for sale)");
        naSprzedaz.Clear();
    }

    static int PalmyNaPlacu(Transform g)
    {
        var palm = BraxChampionsPalmTrunk.DatePalm;
        if (!palm) { BraxBuildQuality.Warn("DO POPRAWKI SALON_AUTO_PALMY: Flora32"); return 0; }
        int n = 0;
        foreach (var s in Palmy)
        {
            var world = s * K;
            var o = BraxChampionsPalmTrunk.Postaw(g, palm, "SALON AUTO | palma na placu", world, (s.x * 31f + s.z * 7f + 3600f) % 360f);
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
            BraxMiastoAssety.LodyPalmy(o);
            BraxChampionsPalmTrunk.OnSpot(o, world);
            n++;
        }
        return n;
    }

    // a few warm points (the LED lines light nothing): the hall, the atrium over the turntable's coupé, the handover room, the gallery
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
