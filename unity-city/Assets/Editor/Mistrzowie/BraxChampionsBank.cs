using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>THE BANK BRAXHORN WITH ITS EXCHANGE OFFICE - BUILT AGAIN FROM THE OWNER'S PICTURE (owner 8.12.2026 22:10 "Bank" with
/// his picture; 23:51-23:54 "Zobacz, jaki ten na zdjęciu ten bank miał filary ... Gdzie są te twoje filary ... czemu zrobiłeś białe
/// ściany ... Od nowa rób"; "Tak jak na zdjęciu ma wyglądać ... I w środku tak samo, bądź premium"; "za każdym razem patrzysz na
/// zdjęcie"). Every part below is read off that picture (main view, PRZÓD, BOK, TYŁ, WNĘTRZE, MODUŁY), its proportions measured
/// on it (the double door 2.75 m high gives the scale):
///  - a compact one-storey bank 13.3 m wide, 16.5 m deep, 5.7 m to the cornice, of GREY-BEIGE LIMESTONE in big honed slabs
///    (Poly Haven marble_01 slabs brought to the picture's greige, 1.27 x .95 m courses) - not white;
///  - THE PIERS: massive square stone piers - a 1.2 m one on every corner, five .9 m ones along each side between the tall
///    windows - each standing on a block of black marble; the windows and walls set .35 m behind the piers' faces; a deep stone
///    frieze over them all round and a dark metal cornice on top;
///  - the front, from the street's left: the corner pier with a sconce, the wide window (black frames, a mullion and a transom,
///    the etched band with the gold emblem), THE BLACK MARBLE PORTAL standing forward and a storey above the wings (the gold
///    emblem over gold BANK, a gold light line under its dark cap, the entrance recessed between its two legs, a sconce on
///    each leg, the double glass doors with long bar handles and the gold emblem and BANK on the right leaf), a narrow window,
///    the dark panel with the steel ATM under its ATM sign, the corner pier with the security camera; the gold light line
///    under the frieze over the wings' glass; two black planters with clipped boxwood and gold light at their foot; the
///    black lantern post with the black BANK banner;
///  - the black marble: the picture's deep charcoal slab with thin grey veins (nero_marquina.py make_bank);
///  - the back: stone, a grey steel double door, a ventilation cabinet, two condensers on the wall, a meter box; the roof
///    plant behind the parapet;
///  - inside (WNĘTRZE): the polished light marble floor, a grid ceiling with square light panels, the counters 1-4 (teak fronts
///    between black marble posts, a light stone top, gold light under the lip, a monitor and a laptop each, the hanging black number signs
///    with gold frames) before the black marble wall with the gold emblem and BANK, THE EXCHANGE OFFICE (KANTOR) beside them,
///    queue posts in polished gold with black ropes, the wood-slatted wall on the left, the black leather sofa with its black
///    table on the right, the ATM in black marble on the right wall, black marble columns by the entrance, tall plants;
///  - behind the black wall: the office and THE VAULT (its round door standing open, deposit boxes, gold bars).
/// Plan units x K (BraxChampionsMeshBatch). Poly Haven only (owner 11.11). Nothing here was run in Unity: MISTRZOWIE_BANK.</summary>
public static class BraxChampionsBank
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Bank";
    public const string Nazwa = "MIASTO MISTRZÓW | BANK BRAXHORN + KANTOR (T01)";

    // ---------------------------------------------------------------- the site (plan units)
    public const float SiteX0 = 825f, SiteZ0 = 760f, SiteX1 = 945f, SiteZ1 = 870f, Y = .16f;
    public const float ForZ0 = 797f, ForZ1 = 833f, Opaska = 1.2f;           // the forecourt to the access path, the apron
    // ---------------------------------------------------------------- the building: the piers' faces, the recess, the walls
    public const float BX0 = 835f, BX1 = 851.5f, BZ0 = 808.4f, BZ1 = 821.7f;
    public const float Wneka = .35f, Sc = .30f;                              // walls and glass .35 behind the piers' faces, .30 thick
    public const float XI0 = BX0 + Wneka + Sc, XI1 = BX1 - Wneka - Sc, ZI0 = BZ0 + Wneka + Sc, ZI1 = BZ1 - Wneka - Sc;
    public const float FFL = .24f, Cokol = 1.0f, OknoY1 = 4.25f, Sufit = 4.40f, Dach = 4.80f, Gzyms = 5.40f, Attyka = 5.70f;
    public const float Poprzeczka = 3.30f;                                   // the windows' transom
    // the front, from the south (the street's right): the corner pier, the ATM's dark panel, the narrow window, the portal,
    // the wide window, the corner pier - the picture's 8 / 10 / 9 / 45 / 19 / 9 % of the width
    public const float AtmZ0 = 809.5f, AtmZ1 = 810.8f, PortalZ0 = 812.0f, PortalZ1 = 818.0f, OknoLZ1 = 820.5f, SlupekL = 819.25f;
    public const float PortalX = 834.55f, PortalTop = 6.55f;
    public const float WejscieZ0 = 813.15f, WejscieZ1 = 816.85f, WejscieTop = 4.05f, Drzwi = 2.1f, DrzwiH = 2.75f;
    // the sides: the corner pier 1.2, six bays of a 1.6 window and a .9 pier, the back corner pier 1.2
    public const float Narozny = 1.2f, OknoBok = 1.6f, Filar = .9f;
    public static float BokOkno(int k) => BX0 + Narozny + k * (OknoBok + Filar);
    // ---------------------------------------------------------------- the hall
    public const float SciankaX0 = 845.4f, SciankaX1 = 845.8f;                // the black wall behind the counters
    public const float PrzejscieZ1 = 810.45f, PanelZ1 = 811.25f;              // the passage to the back, the teak panel beside it
    public const float LadaX0 = 843.2f, LadaX1 = 844.0f, LadaH = 1.05f, Slupek = .3f, Okienko = 1.6f;
    public const int Stanowisk = 4;
    // the vault and the office behind the wall
    public const float SkarbiecX0 = 847.6f, SkarbiecX1 = 849.4f, SkarbiecZ0 = 815.0f, Mur = .4f;
    public static int Kolizji, Siedzisk, Sztabek, Skrytek, Swiatel, Filarow;

    static Material kamien, nero, zloto, szyba, rama, gzyms, panelAtm, posadzka, sufit, dach, tek, blat, led, panel, stal, inox, ekran,
        sznur, czern, bialy, mroz, skora, matowy, bukszpan, bukszpanCien, ziemia, szary, zolty, profil, ledZloty, zeliwo;
    static Transform kol;

    static void Materialy()
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        // the picture's grey-beige limestone (measured on it: the shaded slabs 120-130 / 112-119 / 108-117, the lit ones 158-167 /
        // 145-157 / 135-145): Poly Haven marble_01's honed slabs brought to that greige, four courses in 3.8 m (.95 m, as the
        // picture's pier courses)
        kamien = BraxChampionsFoundation.Fotoskan("bank_kamien", "marble_01", 3.8f, new Color(150f / 255f, 142f / 255f, 132f / 255f), BraxChampionsFoundation.MeanMarble01);
        // the picture's black marble: deep charcoal, thin grey veins (nero_marquina.py make_bank), the scan's relief
        nero = BraxChampionsFoundation.SourceMaterialMaps("bank_nero", "nero_bank", "marble_rock_02", 1.6f, Color.white);
        zloto = BraxChampionsFoundation.ZlotoPolerowane("bank_zloto");
        szyba = BraxChampionsHarbour.Surface("bank_szyba", new Color(.42f, .48f, .52f, .32f), .05f, 0f, null, true);
        szyba.SetFloat("_ReflectionStrength", .6f);
        rama = BraxChampionsHarbour.Graphite;
        // the cornice and the portal's cap: the picture's dark grey metal (measured 43-55 / 54-56 / 61-64)
        gzyms = BraxChampionsHarbour.Surface("bank_gzyms", new Color(.12f, .125f, .13f), .5f, .1f);
        panelAtm = BraxChampionsHarbour.Surface("bank_panel_bankomatu", new Color(.028f, .030f, .033f), .7f, 0f);
        // the hall's floor: the picture's polished beige-grey marble
        posadzka = BraxChampionsFoundation.LibraryMarbleWhite("bank_posadzka", new Color(.82f, .80f, .77f), 2.4f);
        sufit = BraxChampionsFoundation.SourceMaterial("bank_sufit", "white_stucco_02", 1.2f, new Color(.96f, .95f, .93f));
        dach = BraxChampionsFoundation.SourceMaterial("bank_dach", "concrete_floor_02", 3f, new Color(.62f, .62f, .63f));
        tek = BraxChampionsFoundation.SourceMaterial("bank_tek", "teak_veneer", 1.2f, new Color(.86f, .78f, .70f));
        blat = BraxChampionsFoundation.LibraryMarbleWhite("bank_blat", new Color(.86f, .86f, .85f), 2.4f);
        led = BraxChampionsHarbour.Led;
        // the picture's gold light lines (under the frieze, the portal's cap, the planters' foot, the counters' lip): amber, not white
        ledZloty = BraxChampionsHarbour.Surface("bank_led_zloty", new Color(1f, .78f, .40f), .3f, 0f, new Color(1.3f, .78f, .28f));
        panel = BraxChampionsHarbour.Surface("bank_panel_sufitowy", new Color(.97f, .96f, .94f), .4f, 0f, new Color(2.3f, 2.2f, 2.0f));
        profil = BraxChampionsHarbour.Surface("bank_profil_sufitu", new Color(.86f, .86f, .84f), .6f, 0f);
        stal = BraxChampionsFoundation.LibraryMetal("bank_stal_skarbca", new Color(.72f, .73f, .75f));
        // the ATMs' brushed stainless (a textured steel, never a white box)
        inox = BraxChampionsFoundation.LibraryMetal("bank_inox_bankomatu", new Color(.42f, .44f, .46f));
        ekran = BraxChampionsHarbour.Surface("bank_ekran_bankomatu", new Color(.05f, .25f, .55f), .15f, 0f, new Color(.25f, 1.0f, 2.2f));
        sznur = BraxChampionsHarbour.Surface("bank_sznur_aksamit", new Color(.05f, .05f, .06f), .8f, 0f);
        czern = BraxChampionsHarbour.SignDark;
        bialy = BraxChampionsHarbour.SignFace;
        mroz = BraxChampionsHarbour.Surface("bank_szyba_trawiona", new Color(.93f, .95f, .96f, .62f), .55f, 0f, null, true);
        matowy = BraxChampionsHarbour.Surface("bank_czarny_matowy", new Color(.03f, .03f, .035f), .6f, 0f);
        // the planters' clipped boxwood: Poly Haven Forest Leaves 03's leaves recoloured to boxwood green (bukszpan.py)
        bukszpan = BraxChampionsFoundation.SourceMaterialMaps("bank_bukszpan", "bukszpan", "forest_leaves_03", .35f, Color.white);
        bukszpanCien = BraxChampionsFoundation.SourceMaterialMaps("bank_bukszpan_cien", "bukszpan", "forest_leaves_03", .35f, new Color(.62f, .66f, .60f));
        ziemia = BraxChampionsHarbour.Surface("bank_ziemia_donicy", new Color(.09f, .07f, .05f), .95f, 0f);
        skora = BraxChampionsFoundation.LibraryLeather("bank_skora_czarna", new Color(.75f, .75f, .78f));
        // the back: the service door's grey paint, the condensers' white, the meter box's yellow
        szary = BraxChampionsHarbour.Surface("bank_stal_malowana", new Color(.20f, .21f, .22f), .5f, .3f);
        zolty = BraxChampionsHarbour.Surface("bank_skrzynka_licznika", new Color(.62f, .48f, .16f), .45f, .1f);
        // the banner post: black cast iron (the picture's), not the window frames' graphite
        zeliwo = BraxChampionsHarbour.Surface("bank_zeliwo_czarne", new Color(.035f, .035f, .04f), .5f, .3f);
    }

    // ---------------------------------------------------------------- helpers
    static void Kol(string n, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        BraxChampionsMeshBatch.Collider(kol, n, new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, y1 - y0, z1 - z0));
        Kolizji++;
    }
    static void Pudlo(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1, string kolizja = null)
    {
        if (x1 - x0 < 1e-3f || y1 - y0 < 1e-3f || z1 - z0 < 1e-3f) return;
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        if (kolizja != null) Kol(kolizja, x0, x1, y0, y1, z0, z1);
    }
    /// <summary>A PIER of the picture: a block of black marble to the plinth's height, the stone shaft over it to the frieze.</summary>
    static void Filarek(BraxChampionsMeshBatch b, float x0, float x1, float z0, float z1, string n)
    {
        b.BoxMinMax(nero, x0, x1, Y, Cokol, z0, z1);
        b.BoxMinMax(kamien, x0, x1, Cokol, OknoY1, z0, z1);
        Kol(n, x0, x1, Y, OknoY1, z0, z1);
        Filarow++;
    }
    /// <summary>Glazing in its opening (a = the plane's middle): the glass, a black frame, n vertical mullions, a transom at ty
    /// (none when 0).</summary>
    static void Okno(BraxChampionsMeshBatch b, bool wzdluzZ, float a, float u0, float u1, float y0, float y1, int slupki, float ty)
    {
        const float f = .07f, t = .06f;
        void R(float s0, float s1, float h0, float h1, Material m, float g)
        { if (wzdluzZ) b.BoxMinMax(m, a - g, a + g, h0, h1, s0, s1); else b.BoxMinMax(m, s0, s1, h0, h1, a - g, a + g); }
        R(u0 + f, u1 - f, y0 + f, y1 - f, szyba, .012f);
        R(u0, u1, y0, y0 + f, rama, t); R(u0, u1, y1 - f, y1, rama, t);
        R(u0, u0 + f, y0, y1, rama, t); R(u1 - f, u1, y0, y1, rama, t);
        for (int i = 1; i <= slupki; i++) { float s = u0 + (u1 - u0) * i / (slupki + 1); R(s - f * .5f, s + f * .5f, y0, y1, rama, t); }
        if (ty > 0f) R(u0, u1, ty - f * .5f, ty + f * .5f, rama, t);
        if (wzdluzZ) Kol("okno", a - .05f, a + .05f, y0, y1, u0, u1); else Kol("okno", u0, u1, y0, y1, a - .05f, a + .05f);
    }
    /// <summary>The gold bank emblem (a temple: steps, four columns, the architrave, the pediment) standing out of a face whose
    /// outward normal is n (horizontal), its foot's middle at c, h high.</summary>
    static void Godlo(BraxChampionsMeshBatch b, Material m, Vector3 c, Vector3 n, float h, float glebia)
    {
        n.y = 0; n.Normalize(); var r = Vector3.Cross(Vector3.up, n).normalized; float s = h / .83f;
        Vector3 P(float u, float v, float w) => c + r * (u * s) + Vector3.up * (v * s) + n * w;
        var q = Quaternion.LookRotation(n);
        void B(float u0, float u1, float v0, float v1) => b.Box(m, P((u0 + u1) * .5f, (v0 + v1) * .5f, glebia * .5f), new Vector3((u1 - u0) * s, (v1 - v0) * s, glebia), q);
        B(-.62f, .62f, 0f, .08f); B(-.55f, .55f, .08f, .14f);
        foreach (float u in new[] { -.42f, -.14f, .14f, .42f }) B(u - .06f, u + .06f, .14f, .50f);
        B(-.60f, .60f, .50f, .58f);
        // the pediment: a prism - its face and its two slopes, each wound to face out of the prism (one winding only: two
        // coincident opposite faces shade dark where a renderer draws both - the 9.12 picture's dark roof)
        Vector3 f0 = P(-.66f, .58f, glebia), f1 = P(.66f, .58f, glebia), f2 = P(0f, .83f, glebia), k0 = P(-.66f, .58f, 0f), k1 = P(.66f, .58f, 0f), k2 = P(0f, .83f, 0f);
        var srodek = (f0 + f1 + f2 + k0 + k1 + k2) / 6f;
        void T(Vector3 x, Vector3 y, Vector3 z)
        {
            if (Vector3.Dot(Vector3.Cross(y - x, z - x), (x + y + z) / 3f - srodek) < 0f) b.Triangle(m, x, z, y); else b.Triangle(m, x, y, z);
        }
        T(f0, f2, f1); T(f0, k0, k2); T(f0, k2, f2); T(f1, f2, k2); T(f1, k2, k1);
    }
    /// <summary>THE PICTURE'S SCONCE (MODUŁY): a black cylinder off the wall on a short arm, light out of its top and its foot.
    /// p = its middle on the wall face, n = the face's outward normal, h its height.</summary>
    static void Kinkiet(BraxChampionsMeshBatch b, Vector3 p, Vector3 n, float h = .42f)
    {
        n.y = 0; n.Normalize();
        var c = p + n * .12f;
        b.Box(matowy, p + n * .025f, new Vector3(.08f, .10f, .05f), Quaternion.LookRotation(n));                 // the arm
        b.Cylinder(matowy, c + Vector3.down * (h * .5f), .065f, h, 16, Quaternion.identity, false, false);
        b.Cylinder(led, c + Vector3.up * (h * .5f - .004f), .058f, .004f, 16, Quaternion.identity, true, false);   // the light out of the top
        b.Cylinder(led, c + Vector3.down * (h * .5f), .058f, .004f, 16, Quaternion.identity, false, true);       // and of the foot
        b.Cylinder(matowy, c + Vector3.up * (h * .5f - .03f), .066f, .03f, 16, Quaternion.identity, false, false);
    }
    /// <summary>A thin dark joint between marble slabs on a face (n = its outward normal), from a to e.</summary>
    static void Spoina(BraxChampionsMeshBatch b, Vector3 a, Vector3 e, Vector3 n)
    {
        var d = e - a; var c = (a + e) * .5f + n * .001f; float len = d.magnitude;
        var q = Quaternion.LookRotation(n, d.normalized);
        b.Box(matowy, c, new Vector3(.006f, len, .002f), q);
    }

    // ---------------------------------------------------------------- the whole
    public static Transform Zbuduj(Transform parent)
    {
        Kolizji = Siedzisk = Sztabek = Skrytek = Swiatel = Filarow = 0;
        BraxChampionsMeshBatch.Folder(Folder);
        var g = new GameObject(Nazwa + " (owner 8.12)").transform; g.SetParent(parent, false);
        kol = new GameObject("kolizje").transform; kol.SetParent(g, false);
        // ---- the ground first, always: the site is cut out of the foundation
        Grunt(g);
        try
        {
            Materialy();
            var b = new BraxChampionsMeshBatch();
            Budynek(b); Front(b); Tyl(b); Wnetrze(g, b); Skarbiec(b); Otoczenie(g, b);
            b.Build(g, Nazwa + " | budynek, fasada, wnętrze", Folder, true, K);
            Model(g, "ArenaLobby/security_camera_01/security_camera_01_1k.gltf", "kamera nad bankomatem",
                  new Vector3(BX0 - .02f, 3.62f, AtmZ0 - .22f), Quaternion.Euler(14f, -58f, 0f));
            DrzwiWejscia(g);
            Swiatla(g);
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI BANK: " + ex.GetType().Name + ": " + ex.Message + " - stoi sam grunt działki"); }
        Debug.Log("MISTRZOWIE_BANK site x " + SiteX0 + ".." + SiteX1 + " z " + SiteZ0 + ".." + SiteZ1 + " building x " + BX0 + ".." + BX1 + " z " + BZ0 + ".." + BZ1
                  + " piers=" + Filarow + " counters=" + Stanowisk + " + kantor, vault (gold bars " + Sztabek + ", deposit boxes " + Skrytek + "), seats=" + Siedzisk
                  + " colliders=" + Kolizji + " lights=" + Swiatel + " (front to road X800, zebra from the arena at z 815)");
        return g;
    }

    // ---------------------------------------------------------------- the ground: forecourt and apron in the city's paving, the rest its lawn
    static void Grunt(Transform g)
    {
        var plyty = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        var trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!plyty) plyty = BraxChampionsFoundation.SourceMaterial("bank_plyty", "granite_tile_02", 1.6f, Color.white);
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("bank_trawa", "sparse_grass", 2f, Color.white);
        var b = new BraxChampionsMeshBatch();
        void Q(Material m, float x0, float x1, float z0, float z1)
        { if (x1 - x0 > 1e-3f && z1 - z0 > 1e-3f) b.Quad(m, new Vector3(x0, Y, z0), new Vector3(x0, Y, z1), new Vector3(x1, Y, z1), new Vector3(x1, Y, z0)); }
        float ax1 = BX1 + Opaska, az0 = BZ0 - Opaska, az1 = BZ1 + Opaska;
        Q(plyty, SiteX0, BX0, ForZ0, ForZ1);                                         // the forecourt to the access path
        Q(plyty, BX0, ax1, BZ1, az1); Q(plyty, BX0, ax1, az0, BZ0); Q(plyty, BX1, ax1, BZ0, BZ1);   // the apron
        Q(trawa, SiteX0, SiteX1, SiteZ0, ForZ0); Q(trawa, SiteX0, SiteX1, ForZ1, SiteZ1);
        Q(trawa, BX0, SiteX1, ForZ0, az0); Q(trawa, BX0, SiteX1, az1, ForZ1); Q(trawa, ax1, SiteX1, az0, az1);
        b.Build(g, Nazwa + " | grunt (płyty miasta, trawnik)", Folder, false, K);
        BraxChampionsMeshBatch.Collider(kol, "podłoga działki banku", new Vector3((SiteX0 + SiteX1) * .5f, Y - .25f, (SiteZ0 + SiteZ1) * .5f), new Vector3(SiteX1 - SiteX0, .5f, SiteZ1 - SiteZ0));
    }

    // ---------------------------------------------------------------- the shell: the piers, the sides, the frieze, the cornice
    static void Budynek(BraxChampionsMeshBatch b)
    {
        float fx = BX0 + Wneka, fx1 = fx + Sc, tx = BX1 - Wneka, tx0 = tx - Sc, sz = BZ0 + Wneka, sz1 = sz + Sc, nz = BZ1 - Wneka, nz0 = nz - Sc;
        // the floor, the ceiling, the roof
        Pudlo(b, posadzka, XI0, XI1, Y, FFL, ZI0, ZI1, "posadzka");
        b.BoxMinMax(sufit, XI0, XI1, Sufit, Sufit + .04f, ZI0, ZI1);
        Pudlo(b, dach, XI0, XI1, Sufit + .04f, Dach, ZI0, ZI1, "dach");
        // THE CORNER PIERS (the picture's front corners and the back ones)
        Filarek(b, BX0, BX0 + Narozny, BZ0, AtmZ0, "filar narożny");
        Filarek(b, BX0, BX0 + Narozny, OknoLZ1, BZ1, "filar narożny");
        Filarek(b, BX1 - Narozny, BX1, BZ0, AtmZ0, "filar narożny");
        Filarek(b, BX1 - Narozny, BX1, OknoLZ1, BZ1, "filar narożny");
        // THE SIDES (BOK): five piers each, the tall windows between them on the south over the black plinth; the north the
        // same piers with stone in the bays (the wood-slatted wall and the vault are behind it)
        for (int k = 0; k < 6; k++)
        {
            float x0 = BokOkno(k), x1 = x0 + OknoBok;
            if (k < 5) { Filarek(b, x1, x1 + Filar, BZ0, sz1, "filar"); Filarek(b, x1, x1 + Filar, nz0, BZ1, "filar"); }
            Pudlo(b, nero, x0, x1, Y, Cokol, sz, sz1, "cokół");
            Okno(b, false, sz + Sc * .5f, x0, x1, Cokol, OknoY1, 0, Poprzeczka);
            Pudlo(b, nero, x0, x1, Y, Cokol, nz0, nz, "cokół");
            Pudlo(b, kamien, x0, x1, Cokol, OknoY1, nz0, nz, "ściana północna");
        }
        // THE FRIEZE all round, flush with the piers' faces (the portal stands through it at the front), the parapet over the roof
        Pudlo(b, kamien, BX0, fx1, OknoY1, Gzyms, BZ0, PortalZ0); Pudlo(b, kamien, BX0, fx1, OknoY1, Gzyms, PortalZ1, BZ1);
        Pudlo(b, kamien, tx0, BX1, OknoY1, Gzyms, BZ0, BZ1);
        Pudlo(b, kamien, fx1, tx0, OknoY1, Gzyms, BZ0, sz1); Pudlo(b, kamien, fx1, tx0, OknoY1, Gzyms, nz0, BZ1);
        // THE CORNICE: the picture's dark metal band over the frieze, its cap a little further out
        const float w = .10f, c = .13f, ct = Attyka - .04f;
        foreach (var (y0, y1, o) in new[] { (Gzyms, ct, w), (ct, Attyka, c) })
        {
            b.BoxMinMax(gzyms, BX0 - o, fx1 + .05f, y0, y1, BZ0 - o, PortalZ0); b.BoxMinMax(gzyms, BX0 - o, fx1 + .05f, y0, y1, PortalZ1, BZ1 + o);
            b.BoxMinMax(gzyms, tx0 - .05f, BX1 + o, y0, y1, BZ0 - o, BZ1 + o);
            b.BoxMinMax(gzyms, fx1 + .05f, tx0 - .05f, y0, y1, BZ0 - o, sz1 + .05f); b.BoxMinMax(gzyms, fx1 + .05f, tx0 - .05f, y0, y1, nz0 - .05f, BZ1 + o);
        }
        // the roof's plant (TYŁ): a long dark unit behind the parapet, its two fans, a hatch
        Pudlo(b, gzyms, 845.0f, 849.4f, Dach, Dach + .85f, 811.6f, 818.4f, "urządzenie na dachu");
        foreach (float z in new[] { 813.3f, 816.7f }) b.Cylinder(czern, new Vector3(847.2f, Dach + .85f, z), .62f, .02f, 24, Quaternion.identity, true, false);
        Pudlo(b, gzyms, 840.0f, 841.0f, Dach, Dach + .35f, 819.6f, 820.6f);
    }

    // ---------------------------------------------------------------- the front of the picture (PRZÓD)
    static void Front(BraxChampionsMeshBatch b)
    {
        float fx = BX0 + Wneka, fx1 = fx + Sc, a = fx + Sc * .5f;
        // ---- the ATM's dark panel (the picture's black wall right of the narrow window), stone behind it inside
        Pudlo(b, panelAtm, fx, fx + .06f, Y, OknoY1, AtmZ0, AtmZ1, "panel bankomatu");
        b.BoxMinMax(kamien, fx + .06f, fx1, Y, OknoY1, AtmZ0, AtmZ1);
        Bankomat(b, new Vector3(fx, Y, (AtmZ0 + AtmZ1) * .5f), Vector3.left, false);
        // ---- the narrow window and the wide one: a low black sill, the glass to the frieze, the etched band with the emblem
        Pudlo(b, nero, fx, fx1, Y, FFL + .06f, AtmZ1, PortalZ0, "parapet"); Pudlo(b, nero, fx, fx1, Y, FFL + .06f, PortalZ1, OknoLZ1, "parapet");
        Okno(b, true, a, AtmZ1, PortalZ0, FFL + .06f, OknoY1, 0, Poprzeczka);
        Okno(b, true, a, PortalZ1, OknoLZ1, FFL + .06f, OknoY1, 1, Poprzeczka);
        Trawienie(b, true, a - .02f, AtmZ1, PortalZ0, (AtmZ1 + PortalZ0) * .5f, Vector3.left);
        Trawienie(b, true, a - .02f, PortalZ1, OknoLZ1, (SlupekL + OknoLZ1) * .5f, Vector3.left);
        // the gold light line under the frieze over the wings' glass (the picture's warm line)
        b.BoxMinMax(ledZloty, BX0 + .03f, BX0 + .09f, OknoY1 - .015f, OknoY1, AtmZ0, PortalZ0);
        b.BoxMinMax(ledZloty, BX0 + .03f, BX0 + .09f, OknoY1 - .015f, OknoY1, PortalZ1, OknoLZ1);
        // the sconce on the left corner pier
        Kinkiet(b, new Vector3(BX0, 2.55f, (OknoLZ1 + BZ1) * .5f), Vector3.left);
        // ---- THE PORTAL: black marble, forward of the wings and a storey over them; its two legs, the sign panel, its back over
        // the roof, the dark cap with the gold line under it
        Pudlo(b, nero, PortalX, fx1, Y, WejscieTop, PortalZ0, WejscieZ0, "portal"); Pudlo(b, nero, PortalX, fx1, Y, WejscieTop, WejscieZ1, PortalZ1, "portal");
        Pudlo(b, nero, PortalX, fx1, WejscieTop, PortalTop, PortalZ0, PortalZ1, "portal");
        b.BoxMinMax(nero, fx1, BX0 + Narozny, Dach, PortalTop, PortalZ0, PortalZ1);
        b.BoxMinMax(gzyms, PortalX - .08f, BX0 + Narozny + .08f, PortalTop, PortalTop + .13f, PortalZ0 - .08f, PortalZ1 + .08f);
        b.BoxMinMax(ledZloty, PortalX - .012f, PortalX, PortalTop - .13f, PortalTop - .08f, PortalZ0 + .03f, PortalZ1 - .03f);
        b.BoxMinMax(ledZloty, PortalX, BX0 + Narozny - .03f, PortalTop - .13f, PortalTop - .08f, PortalZ0 - .012f, PortalZ0);
        b.BoxMinMax(ledZloty, PortalX, BX0 + Narozny - .03f, PortalTop - .13f, PortalTop - .08f, PortalZ1, PortalZ1 + .012f);
        // its slabs' joints (the picture's portal is laid in big slabs)
        foreach (float z in new[] { WejscieZ0, WejscieZ1 }) Spoina(b, new Vector3(PortalX, WejscieTop, z), new Vector3(PortalX, PortalTop - .15f, z), Vector3.left);
        foreach (float y in new[] { 1.45f, 2.75f })
        {
            Spoina(b, new Vector3(PortalX, y, PortalZ0), new Vector3(PortalX, y, WejscieZ0), Vector3.left);
            Spoina(b, new Vector3(PortalX, y, WejscieZ1), new Vector3(PortalX, y, PortalZ1), Vector3.left);
        }
        // THE SIGN: the gold emblem over gold BANK (serif), as large as in the picture
        BraxChampionsLetters3D.Text(b, zloto, zloto, "BANK", new Vector3(PortalX, WejscieTop + .27f, 815f), -90f, .90f, .10f, .10f, 3.7f, serif: true);
        Godlo(b, zloto, new Vector3(PortalX, WejscieTop + 1.31f, 815f), Vector3.left, .95f, .09f);
        // the sconces on the legs' faces and in the recess on their inner faces
        Kinkiet(b, new Vector3(PortalX, 2.6f, (PortalZ0 + WejscieZ0) * .5f), Vector3.left);
        Kinkiet(b, new Vector3(PortalX, 2.6f, (WejscieZ1 + PortalZ1) * .5f), Vector3.left);
        Kinkiet(b, new Vector3((PortalX + a) * .5f, 2.4f, WejscieZ0), Vector3.forward, .34f);
        Kinkiet(b, new Vector3((PortalX + a) * .5f, 2.4f, WejscieZ1), Vector3.back, .34f);
        // the recess: a black marble threshold, two downlights in its ceiling
        Pudlo(b, nero, PortalX, XI0, Y, FFL, WejscieZ0, WejscieZ1, "próg");
        foreach (float z in new[] { 814.25f, 815.75f }) b.Cylinder(led, new Vector3((PortalX + a) * .5f, WejscieTop - .006f, z), .09f, .006f, 20, Quaternion.identity, false, true);
        // ---- THE ENTRANCE GLAZING (the doors themselves slide: DrzwiWejscia): sidelights, the transom row, black frames
        float d0 = 815f - Drzwi * .5f, d1 = 815f + Drzwi * .5f, gora = FFL + DrzwiH;
        foreach (var (z0, z1) in new[] { (WejscieZ0, d0), (d1, WejscieZ1) })
        {
            b.BoxMinMax(szyba, a - .012f, a + .012f, FFL + .07f, gora, z0 + .06f, z1 - .06f);
            b.BoxMinMax(rama, a - .06f, a + .06f, FFL, FFL + .07f, z0, z1);
            b.BoxMinMax(rama, a - .06f, a + .06f, FFL, gora, z0, z0 + .06f); b.BoxMinMax(rama, a - .06f, a + .06f, FFL, gora, z1 - .06f, z1);
            Kol("szyba wejścia", a - .06f, a + .06f, FFL, gora, z0, z1);
        }
        b.BoxMinMax(rama, a - .06f, a + .06f, gora, gora + .08f, WejscieZ0, WejscieZ1);
        b.BoxMinMax(szyba, a - .012f, a + .012f, gora + .08f, WejscieTop - .06f, WejscieZ0 + .06f, WejscieZ1 - .06f);
        b.BoxMinMax(rama, a - .06f, a + .06f, WejscieTop - .06f, WejscieTop, WejscieZ0, WejscieZ1);
        foreach (float z in new[] { d0, 815f, d1 }) b.BoxMinMax(rama, a - .06f, a + .06f, gora + .08f, WejscieTop, z - .03f, z + .03f);
        Kol("nadświetle", a - .06f, a + .06f, gora, WejscieTop, WejscieZ0, WejscieZ1);
    }

    // the etched band across a glass (1.25..1.65 high) with the gold emblem at zc; n = its outer side
    static void Trawienie(BraxChampionsMeshBatch b, bool wzdluzZ, float a, float u0, float u1, float uc, Vector3 n)
    {
        if (wzdluzZ) b.BoxMinMax(mroz, a - .004f, a + .004f, 1.25f, 1.65f, u0 + .08f, u1 - .08f);
        else b.BoxMinMax(mroz, u0 + .08f, u1 - .08f, 1.25f, 1.65f, a - .004f, a + .004f);
        var c = wzdluzZ ? new Vector3(a - .004f, 1.31f, uc) : new Vector3(uc, 1.31f, a - .004f);
        Godlo(b, zloto, c, n, .28f, .006f);
    }

    // ---------------------------------------------------------------- the back of the picture (TYŁ)
    static void Tyl(BraxChampionsMeshBatch b)
    {
        // the back is flat (TYŁ): its wall flush with the corner piers, no recess
        float tx = BX1, tx0 = XI1;
        const float dz0 = 815.6f, dz1 = 817.0f, dy1 = 2.45f;
        // the wall between the back corner piers: the black plinth, the stone, the service door's opening
        foreach (var (z0, z1) in new[] { (AtmZ0, dz0), (dz1, OknoLZ1) })
        {
            Pudlo(b, nero, tx0, tx, Y, Cokol, z0, z1, "ściana tylna"); Pudlo(b, kamien, tx0, tx, Cokol, OknoY1, z0, z1, "ściana tylna");
        }
        Pudlo(b, kamien, tx0, tx, dy1, OknoY1, dz0, dz1, "ściana tylna");
        // the grey steel double door in its black frame, two handles
        b.BoxMinMax(rama, tx - .02f, tx + .02f, FFL, dy1, dz0, dz0 + .06f); b.BoxMinMax(rama, tx - .02f, tx + .02f, FFL, dy1, dz1 - .06f, dz1);
        b.BoxMinMax(rama, tx - .02f, tx + .02f, dy1 - .06f, dy1, dz0, dz1);
        Pudlo(b, szary, tx - .05f, tx - .01f, FFL, dy1 - .06f, dz0 + .06f, dz1 - .06f, "drzwi serwisowe");
        b.BoxMinMax(rama, tx - .01f, tx + .005f, FFL, dy1 - .06f, 816.29f, 816.31f);
        foreach (float z in new[] { 816.18f, 816.42f }) b.BoxMinMax(inox, tx, tx + .06f, 1.12f, 1.16f, z - .05f, z + .05f);
        // the ventilation cabinet on the ground left of the door: a grille over louvres in a grey steel case
        float vz0 = 810.4f, vz1 = 812.0f, vx = tx + .55f;
        Pudlo(b, szary, tx, vx, Y, 1.75f, vz0, vz1, "szafa wentylacji");
        for (float y = .35f; y < .95f; y += .1f) b.Box(czern, new Vector3(vx + .02f, y, (vz0 + vz1) * .5f), new Vector3(.04f, .025f, vz1 - vz0 - .16f), Quaternion.Euler(0f, 0f, -25f));
        b.BoxMinMax(czern, vx, vx + .01f, 1.05f, 1.65f, vz0 + .08f, vz1 - .08f);
        for (float z = vz0 + .14f; z < vz1 - .1f; z += .09f) b.BoxMinMax(inox, vx + .01f, vx + .025f, 1.05f, 1.65f, z, z + .015f);
        b.BoxMinMax(inox, vx + .01f, vx + .025f, 1.34f, 1.36f, vz0 + .08f, vz1 - .08f);
        // the two condensers on the wall right of the door (white cases, the fans' black grilles), their pipes down the wall
        foreach (float z0 in new[] { 817.6f, 818.7f })
        {
            float z1 = z0 + .9f, ux = tx + .34f;
            Pudlo(b, bialy, tx + .04f, ux, 2.30f, 2.95f, z0, z1, "klimatyzator");
            b.Cylinder(czern, new Vector3(ux, 2.6f, z0 + .38f), .24f, .01f, 24, Quaternion.FromToRotation(Vector3.up, Vector3.right), true, false);
            b.Cylinder(bialy, new Vector3(ux + .01f, 2.6f, z0 + .38f), .05f, .01f, 12, Quaternion.FromToRotation(Vector3.up, Vector3.right), true, false);
            foreach (float zz in new[] { z0 + .1f, z1 - .1f }) b.BoxMinMax(inox, tx, tx + .36f, 2.26f, 2.30f, zz - .02f, zz + .02f);
            b.Tube(bialy, new Vector3(tx + .05f, 2.32f, z1 - .06f), new Vector3(tx + .05f, .55f, z1 - .06f), .025f, 8);
        }
        // the meter box at the foot of the wall
        Pudlo(b, zolty, tx, tx + .14f, .34f, .80f, 819.75f, 820.15f);
    }

    // ---------------------------------------------------------------- the hall (WNĘTRZE)
    static BraxKatalog.Ctx kat;
    static void Wnetrze(Transform g, BraxChampionsMeshBatch b)
    {
        kat = new BraxKatalog.Ctx { m = b, root = g, cols = kol, unit = K, water = null, inst = g, seat = Siedzisko };
        // the grid ceiling: thin white runners every .6 m, the square light panels between them
        for (float x = XI0 + .6f; x < SciankaX0; x += .6f) b.BoxMinMax(profil, x - .008f, x + .008f, Sufit - .006f, Sufit, ZI0, ZI1);
        for (float z = ZI0 + .6f; z < ZI1; z += .6f) b.BoxMinMax(profil, XI0, SciankaX0, Sufit - .006f, Sufit, z - .008f, z + .008f);
        foreach (float x in new[] { XI0 + 2.1f, XI0 + 4.5f, XI0 + 6.9f })
            foreach (float z in new[] { ZI0 + 1.5f, ZI0 + 3.9f, ZI0 + 6.3f, ZI0 + 8.7f, ZI0 + 11.1f })
                b.BoxMinMax(panel, x - .29f, x + .29f, Sufit - .02f, Sufit - .015f, z - .29f, z + .29f);
        // THE BLACK WALL behind the counters (to the ceiling), the teak panel at its south end, the passage beside it
        Pudlo(b, nero, SciankaX0, SciankaX1, FFL, Sufit, PanelZ1, ZI1, "ścianka za ladami");
        Pudlo(b, kamien, SciankaX0, SciankaX1, FFL, Sufit, PrzejscieZ1, PanelZ1, "ścianka za ladami");
        b.BoxMinMax(tek, SciankaX0 - .03f, SciankaX0, FFL, Sufit, PrzejscieZ1 + .02f, PanelZ1);
        Pudlo(b, kamien, SciankaX0, SciankaX1, 2.6f, Sufit, ZI0, PrzejscieZ1);                       // the passage's lintel
        b.BoxMinMax(nero, SciankaX0 - .04f, SciankaX1 + .04f, FFL, 2.6f, PrzejscieZ1 - .06f, PrzejscieZ1);   // its black frame
        b.BoxMinMax(nero, SciankaX0 - .04f, SciankaX1 + .04f, 2.54f, 2.6f, ZI0, PrzejscieZ1);
        // the wall's slab joints, the gold emblem and BANK at the middle of the four counters, a light line at its top
        float zs = (PanelZ1 + Slupek + Okienko + ZI1) * .5f;
        foreach (float z in new[] { 813.6f, 815.3f, 819.0f }) Spoina(b, new Vector3(SciankaX0, FFL + LadaH, z), new Vector3(SciankaX0, Sufit, z), Vector3.left);
        Spoina(b, new Vector3(SciankaX0, 3.72f, PanelZ1), new Vector3(SciankaX0, 3.72f, ZI1), Vector3.left);
        // owner 9.12 04:53 (his interior picture beside the render: "napis bank i ten domek taki ze złota ... mógłbyś go zmienić"):
        // the picture's proportions - the gold temple big over the letters, as wide as the middle of BANK, its roof clearly gold
        BraxChampionsLetters3D.Text(b, zloto, zloto, "BANK", new Vector3(SciankaX0, 1.95f, zs), -90f, .46f, .06f, .10f, 2.2f, serif: true);
        Godlo(b, zloto, new Vector3(SciankaX0, 2.52f, zs), Vector3.left, .95f, .07f);
        b.BoxMinMax(ledZloty, SciankaX0 - .02f, SciankaX0, Sufit - .08f, Sufit - .05f, PanelZ1 + .1f, ZI1 - .1f);
        // THE COUNTERS 1-4 and THE EXCHANGE OFFICE (from the north: 1, 2, 3, 4, KANTOR): black marble posts, teak fronts, a light
        // stone top, the gold light under its lip, a dark kick; a monitor each; the hanging signs
        float y1 = FFL + LadaH;
        Pudlo(b, czern, LadaX0 + .08f, LadaX1, FFL, FFL + .10f, PanelZ1, ZI1, "lada");
        Kol("lada", LadaX0, LadaX1, FFL, y1, PanelZ1, ZI1);
        b.BoxMinMax(blat, LadaX0 - .10f, LadaX1 + .04f, y1, y1 + .06f, PanelZ1, ZI1);
        for (int i = 0; i <= Stanowisk + 1; i++)
        {
            float p0 = PanelZ1 + i * (Slupek + Okienko);
            b.BoxMinMax(nero, LadaX0 - .04f, LadaX1, FFL, y1 + .08f, p0, p0 + Slupek);                            // the post
            if (i > Stanowisk) break;
            float o0 = p0 + Slupek, o1 = o0 + Okienko, zc = (o0 + o1) * .5f;
            b.BoxMinMax(tek, LadaX0, LadaX1, FFL + .10f, y1, o0, o1);                                              // the teak front
            b.BoxMinMax(tek, LadaX0 - .005f, LadaX0, FFL + .12f, y1 - .08f, zc - .003f, zc + .003f);             // its two leaves' joint
            b.BoxMinMax(ledZloty, LadaX0 - .012f, LadaX0, y1 - .06f, y1 - .035f, o0 + .02f, o1 - .02f);                 // gold light under the lip
            int numer = i == 0 ? 0 : Stanowisk + 1 - i;                                                           // i = 0 the kantor, then 4..1
            BraxKatalog.Monitor(kat, new Vector3(LadaX0 + .55f, y1 + .06f, zc), Vector3.right, numer == 0 ? 5 : numer, 24f);
            // owner 9.12 04:54 ("prawdziwe laptopy wstaw ... żeby jak najlepiej wyglądały ... funkcjonalne"): the city's laptop
            // (BraxKatalog: the aluminium unibody, the keyboard, the touchpad, his desktop on the screen) open beside the monitor
            BraxKatalog.Laptop(kat, new Vector3(LadaX0 + .62f, y1 + .06f, zc + .50f), Vector3.right, (numer == 0 ? 5 : numer) + 1);
            Tabliczka(b, zc, numer == 0 ? "KANTOR" : numer.ToString(), numer == 0 ? 1.3f : .56f);
        }
        TablicaKursow(b, PanelZ1 + Slupek, PanelZ1 + Slupek + Okienko);
        // THE QUEUE: polished gold posts, black velvet ropes - a line along the counters and one inside it, open at the ends
        Kolejka(b, 841.6f, 813.9f, 820.3f, 1.6f); Kolejka(b, 840.2f, 813.9f, 818.7f, 1.6f);
        // THE BLACK MARBLE COLUMNS inside the entrance (the picture's right foreground), the legs carried through
        Pudlo(b, nero, XI0, XI0 + .6f, FFL, Sufit, 812.45f, 813.05f, "kolumna"); Pudlo(b, nero, XI0, XI0 + .6f, FFL, Sufit, 816.95f, 817.55f, "kolumna");
        // THE WOOD-SLATTED WALL on the left (north), floor to ceiling, the light at its foot
        Listwy(b, BX0 + Narozny, LadaX0 - .1f, ZI1);
        // THE WAITING CORNER on the right (south): the black leather sofa before the windows, its black marble table
        Sofa(b, 837.95f, ZI0);
        Pudlo(b, nero, 837.3f, 838.6f, FFL + .36f, FFL + .42f, ZI0 + 1.45f, ZI0 + 2.05f, "stolik");
        b.BoxMinMax(zloto, 837.29f, 838.61f, FFL + .355f, FFL + .365f, ZI0 + 1.44f, ZI0 + 2.06f);
        foreach (float x in new[] { 837.36f, 838.54f }) foreach (float z in new[] { ZI0 + 1.51f, ZI0 + 1.99f }) b.BoxMinMax(matowy, x - .025f, x + .025f, FFL, FFL + .36f, z - .025f, z + .025f);
        // the hall's ATM in black marble on the right wall (the pier between its 3rd and 4th window), the sconces on the piers
        float pz = BokOkno(1) + OknoBok;
        Bankomat(b, new Vector3(pz + Filar * .5f, FFL, ZI0), Vector3.forward, true);
        foreach (int k in new[] { 0, 2 }) Kinkiet(b, new Vector3(BokOkno(k) + OknoBok + Filar * .5f, 2.5f, ZI0), Vector3.forward);
        Kinkiet(b, new Vector3(SciankaX0, 2.5f, (PrzejscieZ1 + PanelZ1) * .5f), Vector3.left, .34f);
        // the plants (Poly Haven, real size)
        Roslina(g, "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf", new Vector3(BX0 + Narozny + .55f, FFL, ZI1 - .6f), 30f);
        Roslina(g, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", new Vector3(XI0 + .45f, FFL, ZI0 + 1.0f), 140f);
        Roslina(g, "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf", new Vector3(BokOkno(2) + .55f, FFL, ZI0 + .45f), 200f);
        Roslina(g, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", new Vector3(SciankaX0 - .45f, FFL, PanelZ1 + .02f - .45f), 70f);
        Roslina(g, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", new Vector3(839.9f, FFL, ZI1 - .55f), 110f);
    }

    // a hanging sign over a counter: a black box with a gold frame, the white number (or KANTOR) on both faces, two rods
    static void Tabliczka(BraxChampionsMeshBatch b, float zc, string napis, float szer)
    {
        const float x = 844.3f, y0 = 3.42f, y1 = 3.86f, d = .05f;
        b.BoxMinMax(matowy, x - d, x + d, y0, y1, zc - szer * .5f, zc + szer * .5f);
        foreach (float s in new[] { -1f, 1f })
        {
            float fx = x + s * d, ex = fx + s * .006f;
            b.BoxMinMax(zloto, Mathf.Min(fx, ex), Mathf.Max(fx, ex), y0, y0 + .025f, zc - szer * .5f, zc + szer * .5f);
            b.BoxMinMax(zloto, Mathf.Min(fx, ex), Mathf.Max(fx, ex), y1 - .025f, y1, zc - szer * .5f, zc + szer * .5f);
            b.BoxMinMax(zloto, Mathf.Min(fx, ex), Mathf.Max(fx, ex), y0, y1, zc - szer * .5f, zc - szer * .5f + .025f);
            b.BoxMinMax(zloto, Mathf.Min(fx, ex), Mathf.Max(fx, ex), y0, y1, zc + szer * .5f - .025f, zc + szer * .5f);
            BraxChampionsLetters3D.Text(b, bialy, czern, napis, new Vector3(fx, y0 + .1f, zc), s < 0 ? -90f : 90f, .24f, .012f, .12f, szer - .14f);
        }
        foreach (float dz in new[] { -szer * .35f, szer * .35f }) b.Cylinder(inox, new Vector3(x, y1, zc + dz), .008f, Sufit - y1, 6, Quaternion.identity, false, false);
    }

    // a line of queue posts (polished gold) along z at x, the black velvet ropes between them
    static void Kolejka(BraxChampionsMeshBatch b, float x, float z0, float z1, float krok)
    {
        Vector3 poprz = Vector3.zero; bool pierwszy = true;
        for (float z = z0; z <= z1 + .01f; z += krok)
        {
            var p = new Vector3(x, FFL, z);
            b.Cylinder(zloto, p, .16f, .03f, 16, Quaternion.identity, true, false);
            b.Cylinder(zloto, p + Vector3.up * .03f, .032f, .88f, 12, Quaternion.identity, true, false);
            b.Cylinder(zloto, p + Vector3.up * .91f, .05f, .06f, 12, Quaternion.identity, true, false);
            Kol("słupek kolejki", x - .06f, x + .06f, FFL, FFL + .97f, z - .06f, z + .06f);
            if (!pierwszy) b.Tube(sznur, poprz + Vector3.up * .86f, p + Vector3.up * .86f, .022f, 8, 8, .14f);
            poprz = p; pierwszy = false;
        }
    }

    // the rates board: a black panel on the black wall over the exchange counter, KANTOR in gold, the currencies in light letters
    static readonly string[,] Kursy = { { "EUR", "4,28", "4,35" }, { "USD", "3,98", "4,06" }, { "GBP", "5,02", "5,12" }, { "CHF", "4,48", "4,57" } };
    static void TablicaKursow(BraxChampionsMeshBatch b, float z0, float z1)
    {
        float x = SciankaX0 - .05f;
        b.BoxMinMax(czern, x, SciankaX0, 1.62f, 3.22f, z0, z1);
        b.BoxMinMax(zloto, x - .01f, x, 3.18f, 3.22f, z0, z1); b.BoxMinMax(zloto, x - .01f, x, 1.62f, 1.66f, z0, z1);
        BraxChampionsLetters3D.Text(b, zloto, zloto, "KURSY WALUT", new Vector3(x, 2.92f, (z0 + z1) * .5f), -90f, .14f, .02f, .12f, z1 - z0 - .3f);
        // the columns, from the viewer's left (+z): the currency, buying, selling
        float[] kolumny = { z1 - .3f, (z0 + z1) * .5f, z0 + .32f };
        string[] naglowek = { "WALUTA", "KUPNO", "SPRZEDAŻ" };
        for (int c = 0; c < 3; c++) BraxChampionsLetters3D.Text(b, zloto, zloto, naglowek[c], new Vector3(x, 2.70f, kolumny[c]), -90f, .06f, .01f, .1f, .5f);
        for (int r = 0; r < Kursy.GetLength(0); r++)
            for (int c = 0; c < 3; c++)
                BraxChampionsLetters3D.Text(b, bialy, czern, Kursy[r, c], new Vector3(x, 2.40f - r * .2f, kolumny[c]), -90f, .11f, .015f, .1f, .5f);
    }

    // the waiting corner's sofa (the picture's): black leather, square arms, a tufted back, three seat cushions, on dark feet
    static void Sofa(BraxChampionsMeshBatch b, float xc, float zSciana)
    {
        float L = 2.1f, D = .86f, x0 = xc - L * .5f, x1 = xc + L * .5f, z0 = zSciana + .12f, z1 = z0 + D, y = FFL;
        foreach (float x in new[] { x0 + .08f, x1 - .08f }) foreach (float z in new[] { z0 + .08f, z1 - .08f }) b.BoxMinMax(matowy, x - .025f, x + .025f, y, y + .10f, z - .025f, z + .025f);
        b.RoundedBoxMinMax(skora, x0, x1, y + .10f, y + .30f, z0, z1, .03f, 2);
        b.RoundedBoxMinMax(skora, x0, x0 + .18f, y + .10f, y + .62f, z0, z1, .04f, 3); b.RoundedBoxMinMax(skora, x1 - .18f, x1, y + .10f, y + .62f, z0, z1, .04f, 3);
        b.RoundedBoxMinMax(skora, x0 + .18f, x1 - .18f, y + .30f, y + .78f, z0, z0 + .18f, .05f, 3);
        float n = 3f, w = (x1 - x0 - .36f) / n;
        for (int i = 0; i < 3; i++)
        {
            float a = x0 + .18f + i * w + .005f, e = a + w - .01f;
            b.RoundedBoxMinMax(skora, a, e, y + .30f, y + .42f, z0 + .18f, z1 - .02f, .05f, 3);                     // the seat cushion
            b.RoundedBoxMinMax(skora, a, e, y + .42f, y + .76f, z0 + .03f, z0 + .24f, .07f, 3);                     // the back cushion
            foreach (float bx in new[] { a + w * .3f, a + w * .7f }) foreach (float by in new[] { y + .52f, y + .66f })
                b.Cylinder(czern, new Vector3(bx, by, z0 + .24f), .012f, .006f, 8, Quaternion.FromToRotation(Vector3.up, Vector3.forward), true, false);   // the tufting buttons
            Siedzisko(new Vector3((a + e) * .5f, y + .42f, (z0 + z1) * .5f + .1f), Vector3.forward, "SOFA");
        }
        Kol("sofa", x0, x1, y, y + .6f, z0, z1);
    }

    // vertical teak boards (10 cm wide, 2.5 cm dark gaps) on a dark backing, floor to the ceiling, on the north wall's inside
    static void Listwy(BraxChampionsMeshBatch b, float x0, float x1, float zSciana)
    {
        b.BoxMinMax(czern, x0, x1, FFL, Sufit, zSciana - .02f, zSciana);
        for (float x = x0 + .02f; x + .10f <= x1; x += .125f) b.BoxMinMax(tek, x, x + .10f, FFL, Sufit, zSciana - .05f, zSciana - .02f);
        b.BoxMinMax(ledZloty, x0, x1, FFL + .02f, FFL + .04f, zSciana - .06f, zSciana - .05f);
    }

    // AN ATM (MODUŁY): its surround (dark panel outside: drawn by the caller; black marble inside), the brushed stainless body
    // in a recess, the hood with its light, the blue screen, the keypad, the card slot, the receipt slot; the black ATM sign with
    // a gold frame and white letters over it. p = the floor point on the wall face, f = where it looks.
    static void Bankomat(BraxChampionsMeshBatch b, Vector3 p, Vector3 f, bool wHolu)
    {
        f.y = 0; f.Normalize(); var r = Vector3.Cross(Vector3.up, f).normalized; var q = Quaternion.LookRotation(f);
        float y0 = wHolu ? FFL : Y;
        Vector3 P(float u, float y, float w) => new Vector3(p.x, y0, p.z) + r * u + Vector3.up * y + f * w;
        void B(Material m, float u0, float u1, float a0, float a1, float w0, float w1)
            => b.Box(m, P((u0 + u1) * .5f, (a0 + a1) * .5f, (w0 + w1) * .5f), new Vector3(u1 - u0, a1 - a0, w1 - w0), q);
        float s = 0f;
        if (wHolu) { B(nero, -.45f, .45f, 0f, 2.7f, 0f, .10f); s = .10f; }
        // the body: a stainless case .82 wide, .30 out of the surround, the fascia sloped under the screen
        B(inox, -.41f, .41f, .78f, 2.02f, s, s + .30f);
        B(inox, -.41f, .41f, 2.02f, 2.10f, s, s + .36f);                                   // the hood
        B(led, -.36f, .36f, 2.015f, 2.02f, s + .22f, s + .34f);                            // its light
        B(czern, -.30f, .30f, 1.50f, 1.90f, s + .30f, s + .302f);                          // the screen's black bezel
        B(ekran, -.25f, .25f, 1.55f, 1.86f, s + .302f, s + .305f);                         // the blue screen
        B(czern, -.33f, .33f, 1.18f, 1.24f, s + .30f, s + .48f);                           // the keypad's shelf
        B(inox, -.20f, .12f, 1.24f, 1.27f, s + .32f, s + .45f);                            // the keypad
        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) B(czern, -.18f + j * .1f, -.11f + j * .1f, 1.27f, 1.28f, s + .34f + i * .028f, s + .36f + i * .028f);
        B(czern, .18f, .30f, 1.36f, 1.39f, s + .30f, s + .31f);                            // the card slot
        B(led, .19f, .29f, 1.39f, 1.40f, s + .30f, s + .31f);
        B(czern, -.25f, .05f, .98f, 1.01f, s + .30f, s + .31f);                            // the cash slot
        // the ATM sign: a black box, a gold frame, white letters
        B(czern, -.52f, .52f, 2.28f, 2.68f, s, s + .10f);
        B(zloto, -.52f, .52f, 2.28f, 2.30f, s + .10f, s + .105f); B(zloto, -.52f, .52f, 2.66f, 2.68f, s + .10f, s + .105f);
        B(zloto, -.52f, -.50f, 2.28f, 2.68f, s + .10f, s + .105f); B(zloto, .50f, .52f, 2.28f, 2.68f, s + .10f, s + .105f);
        BraxChampionsLetters3D.Text(b, bialy, czern, "ATM", P(0f, 2.36f, s + .105f), BraxChampionsLetters3D.YawFacing(f), .22f, .015f, .14f, .9f);
        var c = P(0f, 1.2f, s + .2f);
        Kol(wHolu ? "bankomat w holu" : "bankomat", c.x - .45f, c.x + .45f, y0, y0 + 2.1f, c.z - .45f, c.z + .45f);
    }

    static void Siedzisko(Vector3 p, Vector3 f, string label)
    {
        var s = new GameObject("Siedzisko: " + label); s.transform.SetParent(kol, false);
        s.transform.localPosition = p * K; s.transform.localRotation = Quaternion.LookRotation(f);
        var bs = s.AddComponent<BraxSeat>(); bs.label = label; bs.surfaceY = p.y * K; bs.lie = BraxKatalog.Lezy(label);
        Siedzisk++;
    }

    static void Roslina(Transform g, string rel, Vector3 p, float yaw)
    {
        string path = "Assets/Source/Mistrzowie/" + rel;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI BANK: brak modelu rośliny " + path + " (prepare_arena_lobby_models.py) - bez tej rośliny"); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "BANK | " + System.IO.Path.GetFileNameWithoutExtension(rel) + " | Poly Haven CC0, real size"; go.transform.SetParent(g, false);
        go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * go.transform.localRotation;
        go.transform.localScale = Vector3.one * K * BraxChampionsRealSize.Scale(rel);
        go.transform.localPosition = p * K;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); go.transform.position += Vector3.up * (p.y * K - bb.min.y); }
        Kol("roślina", p.x - .3f, p.x + .3f, p.y, p.y + 1f, p.z - .3f, p.z + .3f);
    }

    /// <summary>A Poly Haven model (real size) with its own origin at p, turned by q - the security camera: its wall plate's back
    /// (the model's -z, .30 behind its origin) on the pier's face.</summary>
    static void Model(Transform g, string rel, string n, Vector3 p, Quaternion q)
    {
        string path = "Assets/Source/Mistrzowie/" + rel;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI BANK: brak modelu " + path + " (prepare_arena_lobby_models.py) - bez: " + n); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "BANK | " + n + " | Poly Haven CC0, real size"; go.transform.SetParent(g, false);
        go.transform.localRotation = q * go.transform.localRotation;
        go.transform.localScale = Vector3.one * K;
        go.transform.localPosition = (p - q * new Vector3(0f, 0f, -.30f)) * K;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    }

    // ---------------------------------------------------------------- behind the wall: the office and THE VAULT
    static void Skarbiec(BraxChampionsMeshBatch b)
    {
        // the office (south-back): a desk with a monitor, cabinets along the corridor's wall
        Pudlo(b, tek, 848.2f, 849.8f, FFL + .72f, FFL + .78f, 812.6f, 813.4f, "biurko");
        foreach (float x in new[] { 848.3f, 849.7f }) foreach (float z in new[] { 812.7f, 813.3f }) b.BoxMinMax(rama, x - .03f, x + .03f, FFL, FFL + .72f, z - .03f, z + .03f);
        BraxKatalog.Monitor(kat, new Vector3(849.0f, FFL + .78f, 813.25f), Vector3.back, 6, 24f);
        BraxKatalog.Laptop(kat, new Vector3(848.45f, FFL + .78f, 812.95f), Vector3.back, 7);
        for (int i = 0; i < 3; i++) Pudlo(b, inox, XI1 - .5f, XI1, FFL, FFL + 1.3f, 809.9f + i * .9f, 810.75f + i * .9f, "szafka");
        // the vault's walls: steel-faced concrete, .4 thick - the south one, the west one (to the corridor) with the round door's
        // opening, the east one (the vestibule to the back door behind it)
        float sx0 = SkarbiecX0, sx1 = SkarbiecX1, oz0 = 817.3f, oz1 = 819.1f, oy1 = FFL + 1.9f;
        Pudlo(b, stal, sx0, sx1 + Mur, FFL, Sufit, SkarbiecZ0, SkarbiecZ0 + Mur, "ściana skarbca");
        Pudlo(b, stal, sx0, sx0 + Mur, FFL, Sufit, SkarbiecZ0 + Mur, oz0, "ściana skarbca"); Pudlo(b, stal, sx0, sx0 + Mur, FFL, Sufit, oz1, ZI1, "ściana skarbca");
        Pudlo(b, stal, sx0, sx0 + Mur, oy1, Sufit, oz0, oz1, "ściana skarbca");
        Pudlo(b, stal, sx1, sx1 + Mur, FFL, Sufit, SkarbiecZ0 + Mur, ZI1, "ściana skarbca");
        b.BoxMinMax(inox, sx0 - .04f, sx0 + Mur + .04f, FFL, oy1 + .12f, oz0 - .12f, oz0); b.BoxMinMax(inox, sx0 - .04f, sx0 + Mur + .04f, FFL, oy1 + .12f, oz1, oz1 + .12f);
        b.BoxMinMax(inox, sx0 - .04f, sx0 + Mur + .04f, oy1, oy1 + .12f, oz0 - .12f, oz1 + .12f);
        // THE ROUND DOOR standing open on its hinge at the opening's south edge, swung flat against the wall into the corridor:
        // 2 m across, .42 thick, its locking bolts round the rim, the wheel with three spokes on its face
        var os = new Vector3(sx0 - .42f, FFL + 1.0f, oz0 - 1.12f);
        var w = Quaternion.FromToRotation(Vector3.up, Vector3.right);
        b.Cylinder(stal, os, .98f, .42f, 32, w, true, true);
        Kol("drzwi skarbca", os.x, os.x + .42f, FFL, FFL + 2f, os.z - .98f, os.z + .98f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            b.Cylinder(inox, os + new Vector3(-.02f, Mathf.Sin(a) * .8f, Mathf.Cos(a) * .8f), .05f, .02f, 8, Quaternion.FromToRotation(Vector3.up, Vector3.left), true, false);
        }
        var kol0 = os + new Vector3(-.02f, 0f, 0f); var wl = Quaternion.FromToRotation(Vector3.up, Vector3.left);
        b.Cylinder(inox, kol0, .14f, .18f, 16, wl, true, false);
        for (int i = 0; i < 16; i++)
        {
            float a0 = i * Mathf.PI * 2f / 16f, a1 = (i + 1) * Mathf.PI * 2f / 16f;
            b.Tube(inox, kol0 + new Vector3(-.18f, Mathf.Sin(a0) * .45f, Mathf.Cos(a0) * .45f), kol0 + new Vector3(-.18f, Mathf.Sin(a1) * .45f, Mathf.Cos(a1) * .45f), .03f, 6);
        }
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2f / 3f + .3f;
            b.Tube(inox, kol0 + new Vector3(-.18f, 0f, 0f), kol0 + new Vector3(-.18f, Mathf.Sin(a) * .45f, Mathf.Cos(a) * .45f), .025f, 6);
        }
        // inside: deposit boxes on the east and north walls, a table with the gold bars
        float vx0 = sx0 + Mur, vz0 = SkarbiecZ0 + Mur;
        void Skrytki(bool wschod)
        {
            int nu = wschod ? 7 : 3, nv = 6; float u0 = wschod ? vz0 + .15f : vx0 + .15f, u1 = wschod ? ZI1 - .15f : sx1 - .15f;
            float du = (u1 - u0) / nu, dv = (2.95f - (FFL + .35f)) / nv;
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float a = u0 + du * i + .02f, e = u0 + du * (i + 1) - .02f, y0 = FFL + .35f + dv * j + .02f, y1 = FFL + .35f + dv * (j + 1) - .02f;
                    if (wschod) { b.BoxMinMax(stal, sx1 - .04f, sx1, y0, y1, a, e); b.BoxMinMax(zloto, sx1 - .06f, sx1 - .04f, (y0 + y1) * .5f - .02f, (y0 + y1) * .5f + .02f, e - .14f, e - .06f); }
                    else { b.BoxMinMax(stal, a, e, y0, y1, ZI1 - .04f, ZI1); b.BoxMinMax(zloto, e - .14f, e - .06f, (y0 + y1) * .5f - .02f, (y0 + y1) * .5f + .02f, ZI1 - .06f, ZI1 - .04f); }
                    Skrytek++;
                }
        }
        Skrytki(true); Skrytki(false);
        float tx0 = vx0 + .2f, tx1 = sx1 - .45f, tz0 = 816.4f, tz1 = 818.4f;
        Pudlo(b, inox, tx0, tx1, FFL + .78f, FFL + .82f, tz0, tz1, "stół w skarbcu");
        foreach (float x in new[] { tx0 + .05f, tx1 - .05f }) foreach (float z in new[] { tz0 + .05f, tz1 - .05f }) b.BoxMinMax(inox, x - .03f, x + .03f, FFL, FFL + .78f, z - .03f, z + .03f);
        // the gold: bars (0.20 x 0.07 x 0.18) in three stacks, a pyramid each
        foreach (float zc in new[] { 816.9f, 817.4f, 817.9f })
            for (int warstwa = 0; warstwa < 3; warstwa++)
                for (int i = 0; i < 3 - warstwa; i++)
                {
                    float x = (tx0 + tx1) * .5f + (i - (2 - warstwa) * .5f) * .22f, y = FFL + .82f + warstwa * .07f;
                    b.BoxMinMax(zloto, x - .1f, x + .1f, y, y + .07f, zc - .09f, zc + .09f);
                    Sztabek++;
                }
    }

    // ---------------------------------------------------------------- outside: the planters, the banner post
    static void Otoczenie(Transform g, BraxChampionsMeshBatch b)
    {
        // THE PLANTERS before the portal's legs: black marble boxes, the gold light line at their foot, clipped boxwood in them
        foreach (float zc in new[] { (PortalZ0 + WejscieZ0) * .5f, (WejscieZ1 + PortalZ1) * .5f })
        {
            float x0 = PortalX - .95f, x1 = PortalX - .15f, z0 = zc - .66f, z1 = zc + .66f, h = Y + .80f;
            Pudlo(b, nero, x0, x1, Y + .10f, h, z0, z1, "donica");
            b.BoxMinMax(nero, x0 + .05f, x1 - .05f, Y, Y + .10f, z0 + .05f, z1 - .05f);                 // its recessed foot
            b.BoxMinMax(ledZloty, x0 + .04f, x0 + .05f, Y + .03f, Y + .07f, z0 + .06f, z1 - .06f);              // the gold light under it
            b.BoxMinMax(ledZloty, x0 + .05f, x1 - .05f, Y + .03f, Y + .07f, z0 + .04f, z0 + .05f); b.BoxMinMax(ledZloty, x0 + .05f, x1 - .05f, Y + .03f, Y + .07f, z1 - .05f, z1 - .04f);
            b.BoxMinMax(ziemia, x0 + .05f, x1 - .05f, h - .06f, h - .05f, z0 + .05f, z1 - .05f);
            Bukszpan(b, x0 + .02f, x1 - .02f, h - .06f, h + .56f, z0 + .02f, z1 - .02f, (int)(zc * 10f));
        }
        // THE BANNER POST (the picture's left): a black cast lantern post - the fluted base, the column, a collar, the glass
        // lantern under its cap - two arms holding the black banner: the gold emblem, BANK, two gold sweeps at its foot
        var p = new Vector3(826.4f, Y, 824.6f);
        b.Cylinder(zeliwo, p, .24f, .12f, 16, Quaternion.identity, true, false, .22f);
        b.Cylinder(zeliwo, p + Vector3.up * .12f, .17f, .55f, 16, Quaternion.identity, true, false, .12f);
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; b.Box(zeliwo, p + new Vector3(Mathf.Cos(a) * .165f, .38f, Mathf.Sin(a) * .165f), new Vector3(.03f, .5f, .03f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)); }
        b.Cylinder(zeliwo, p + Vector3.up * .67f, .075f, 3.9f, 12, Quaternion.identity, true, false, .055f);
        b.Cylinder(zeliwo, p + Vector3.up * 4.57f, .10f, .12f, 12, Quaternion.identity, true, true, .10f);
        b.Cylinder(zeliwo, p + Vector3.up * 4.69f, .07f, .10f, 4, Quaternion.Euler(0f, 45f, 0f), true, false, .17f);
        foreach (var (dx, dz) in new[] { (-.17f, -.17f), (.17f, -.17f), (.17f, .17f), (-.17f, .17f) }) b.BoxMinMax(zeliwo, p.x + dx - .012f, p.x + dx + .012f, 4.79f, 5.30f, p.z + dz - .012f, p.z + dz + .012f);
        b.Cylinder(led, p + Vector3.up * 4.82f, .15f, .44f, 4, Quaternion.Euler(0f, 45f, 0f), false, false, .15f);
        b.Cylinder(zeliwo, p + Vector3.up * 5.30f, .26f, .16f, 4, Quaternion.Euler(0f, 45f, 0f), true, true, .05f);
        b.Cylinder(zeliwo, p + Vector3.up * 5.46f, .03f, .12f, 8, Quaternion.identity, true, false, .01f);
        Kol("słup z banerem", p.x - .25f, p.x + .25f, Y, Y + 5.5f, p.z - .25f, p.z + .25f);
        foreach (float y in new[] { 2.3f, 4.25f }) b.BoxMinMax(zeliwo, p.x - .02f, p.x + .02f, y - .02f, y + .02f, p.z + .06f, p.z + .98f);
        float bz0 = p.z + .12f, bz1 = p.z + .92f;
        b.BoxMinMax(czern, p.x - .02f, p.x + .02f, 2.25f, 4.25f, bz0, bz1);
        foreach (float s in new[] { -1f, 1f })
        {
            float fx = p.x + s * .02f;
            Godlo(b, zloto, new Vector3(fx, 3.42f, (bz0 + bz1) * .5f), s < 0 ? Vector3.left : Vector3.right, .5f, .012f);
            BraxChampionsLetters3D.Text(b, zloto, zloto, "BANK", new Vector3(fx, 3.02f, (bz0 + bz1) * .5f), s < 0 ? -90f : 90f, .2f, .012f, .10f, bz1 - bz0 - .14f, serif: true);
            // the two gold sweeps rising across the banner's foot
            foreach (var (za, ya, zb, yb) in new[] { (bz0 + .04f, 2.42f, bz1 - .04f, 2.70f), (bz0 + .04f, 2.52f, bz1 - .04f, 2.86f) })
            {
                var a0 = new Vector3(fx + s * .004f, ya, za); var a1 = new Vector3(fx + s * .004f, yb, zb);
                var d = a1 - a0; b.Box(zloto, (a0 + a1) * .5f, new Vector3(.008f, .035f, d.magnitude), Quaternion.LookRotation(d.normalized));
            }
        }
    }

    /// <summary>THE PICTURE'S CLIPPED BOXWOOD in a planter (MODUŁY): a shrub filling the planter, a little over its rim, its top
    /// domed - not a smooth ball: its skin is made of overlapping leaf clumps (each a small lumpy ball, .12-.19 across, sunk
    /// half into the clipped shape), so the outline is the bumpy one of a real shrub, over a darker core that fills the gaps;
    /// the dense leaves' texture on all of it. The shape: a superellipsoid in x0..x1, y0..y1, z0..z1 (its foot in the soil).</summary>
    static void Bukszpan(BraxChampionsMeshBatch b, float x0, float x1, float y0, float y1, float z0, float z1, int ziarno)
    {
        float cx = (x0 + x1) * .5f, cz = (z0 + z1) * .5f, rx = (x1 - x0) * .5f, rz = (z1 - z0) * .5f, ry = y1 - y0;
        float S(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);
        Vector3 Ksztalt(float u, float v, float k)
        {
            float az = u * Mathf.PI * 2f, el = Mathf.Lerp(-.05f, 1f, v) * Mathf.PI * .5f, ce = Mathf.Cos(el), se = Mathf.Sin(el);
            return new Vector3(cx + rx * k * S(Mathf.Cos(az), .6f) * S(ce, .7f), y0 + ry * k * S(se, .9f), cz + rz * k * S(Mathf.Sin(az), .6f) * S(ce, .7f));
        }
        b.Surface(bukszpanCien, (u, v) => Ksztalt(u, v, .84f), 28, 10);                                              // the shaded core
        var rnd = new System.Random(ziarno);
        float R(float a, float e) => a + (float)rnd.NextDouble() * (e - a);
        for (int i = 0; i < 190; i++)
        {
            // clumps all over the crown and down the sides to the rim, a few of them in the shade's colour
            float u = R(0f, 1f), v = R(.03f, 1f);
            var c = Ksztalt(u, v, .95f); float r = R(.06f, .11f);
            int f1 = rnd.Next(100);
            Vector3 Kepka(float a, float e)
            {
                float az = a * Mathf.PI * 2f, el = (e - .5f) * Mathf.PI;
                float w = 1f + .18f * Mathf.Sin(3f * az + f1) * Mathf.Cos(2f * el) + .12f * Mathf.Sin(5f * el + 2f * az + f1 * .3f);
                return c + new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el) * .85f, Mathf.Sin(az) * Mathf.Cos(el)) * (r * w);
            }
            b.Surface(i % 5 == 0 ? bukszpanCien : bukszpan, Kepka, 12, 8);
        }
        Kol("bukszpan", x0, x1, y0, y1, z0, z1);
    }

    // ---------------------------------------------------------------- the automatic sliding doors (the picture's double doors)
    static void DrzwiWejscia(Transform g)
    {
        var d = new GameObject("BANK | drzwi automatyczne").transform; d.SetParent(g, false);
        d.localPosition = new Vector3(BX0 + Wneka + Sc * .5f - .07f, FFL, 815f) * K; d.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var auto = d.gameObject.AddComponent<BraxDrzwiAutomatyczne>(); auto.nazwa = "BANK"; auto.przesuw = Drzwi * .5f * K; auto.zasieg = 2.6f * K;
        Transform Skrzydlo(string n, float x, bool prawe)
        {
            var t = new GameObject("skrzydło " + n).transform; t.SetParent(d, false); t.localPosition = new Vector3(x, 0f, 0f) * K;
            var s = new BraxChampionsMeshBatch(); float h = Drzwi * .25f - .01f;              // half a leaf
            s.BoxMinMax(szyba, -h + .06f, h - .06f, .1f, DrzwiH - .06f, -.012f, .012f);
            s.BoxMinMax(rama, -h, h, 0f, .1f, -.03f, .03f); s.BoxMinMax(rama, -h, h, DrzwiH - .06f, DrzwiH, -.03f, .03f);
            s.BoxMinMax(rama, -h, -h + .06f, 0f, DrzwiH, -.03f, .03f); s.BoxMinMax(rama, h - .06f, h, 0f, DrzwiH, -.03f, .03f);
            // the long bar handle by the meeting edge, both faces (the picture's)
            float hx = prawe ? -h + .14f : h - .14f;
            foreach (float zf in new[] { -1f, 1f })
            {
                s.Cylinder(inox, new Vector3(hx, .82f, zf * .075f), .016f, 1.15f, 10, Quaternion.identity, true, true);
                foreach (float y in new[] { .9f, 1.89f }) s.BoxMinMax(inox, hx - .01f, hx + .01f, y - .01f, y + .01f, Mathf.Min(0f, zf * .075f), Mathf.Max(0f, zf * .075f));
            }
            // the gold emblem and BANK on the right leaf's glass, outside
            if (prawe)
            {
                Godlo(s, zloto, new Vector3(.02f, 1.62f, -.013f), Vector3.back, .30f, .005f);
                BraxChampionsLetters3D.Text(s, zloto, zloto, "BANK", new Vector3(.02f, 1.45f, -.013f), 180f, .12f, .004f, .1f, .6f, serif: true);
            }
            var built = s.Build(t, "skrzydło drzwi banku " + n, Folder, false, K);
            foreach (var r in built.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            BraxChampionsMeshBatch.Collider(t, "skrzydło drzwi", new Vector3(0f, DrzwiH * .5f, 0f), new Vector3(Drzwi * .5f, DrzwiH, .08f)); Kolizji++;
            return t;
        }
        auto.skrzydloL = Skrzydlo("lewe", -Drzwi * .25f, false); auto.skrzydloP = Skrzydlo("prawe", Drzwi * .25f, true);
    }

    // ---------------------------------------------------------------- the lights: the hall's always on, the entrance's at night
    static void Swiatla(Transform g)
    {
        var w = new GameObject("BANK | światła wnętrza").transform; w.SetParent(g, false);
        foreach (var p in new[] { new Vector3(838.2f, 4.0f, 812.2f), new Vector3(838.2f, 4.0f, 818.2f), new Vector3(842.2f, 4.0f, 812.2f), new Vector3(842.2f, 4.0f, 818.2f),
                                  new Vector3(848.6f, 4.0f, 811.8f), new Vector3(848.8f, 4.0f, 818.0f) })
        {
            var o = new GameObject("lampa banku"); o.transform.SetParent(w, false); o.transform.localPosition = p * K;
            var l = o.AddComponent<Light>(); l.type = LightType.Point; l.range = 9f * K; l.intensity = 1.1f; l.color = new Color(1f, .93f, .84f);
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex; Swiatel++;
        }
        BraxChampionsLatarnieBudowa.Materialy();
        var n = new GameObject("BANK | światła wejścia (nocą)").transform; n.SetParent(g, false);
        var lista = new List<GameObject>
        {
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(PortalX + .4f, 3.7f, 815f), 12f, 1.5f, "nad wejściem"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(PortalX - .4f, 2.6f, (PortalZ0 + WejscieZ0) * .5f), 6f, .9f, "kinkiet na portalu"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(PortalX - .4f, 2.6f, (WejscieZ1 + PortalZ1) * .5f), 6f, .9f, "kinkiet na portalu"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(826.4f, 4.9f, 824.6f), 12f, 1.3f, "słup z banerem")
        };
        BraxChampionsLatarnieBudowa.Grupa(n.gameObject, lista, false);
        Swiatel += lista.Count;
    }
}
