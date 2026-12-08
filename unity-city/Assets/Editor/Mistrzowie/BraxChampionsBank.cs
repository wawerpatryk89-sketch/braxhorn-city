using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>THE BANK BRAXHORN WITH ITS EXCHANGE OFFICE (owner 8.12.2026 22:03 "Bank kantor też trzeba by było zrobić"; 22:10 "Usuń
/// hotel ale co tam zrobimy" - "Bank" with his picture: a one-storey bank of light stone, a black marble portal with gold BANK
/// letters and the gold bank emblem, gold LED lines, big black-framed glass, boxwood in black planters with gold light, wall
/// sconces, a camera, the ATM in a black marble frame; inside four numbered counters before a black marble wall with the gold
/// BANK sign, queue posts with ropes, a leather sofa, plants).
///
/// On the plot of the removed T01 HOTEL BRAXHORN shell (x 825..945, z 760..870, layout.BANK_SITE - cut out of the foundation, so
/// the bank lays its own ground first: nobody may fall through it). Its front faces road X800, where the zebra from the arena
/// (EXTRA_CROSSINGS 800,815) and the plot's access path (BUILDING_ACCESS 817,805) arrive:
///  - the forecourt in the city's paving, an apron round the building, the rest of the plot the city's lawn; a banner post;
///  - the building 20 x 30 m, 5.6 m to the parapet, the portal 6.6 m: light limestone (Poly Haven marble_01 slabs, the light
///    cool tone of the picture), a black Nero Marquina plinth and portal (nero_marquina.py), polished gold (ZlotoPolerowane),
///    the gold LED soffit line under the cornice, black-framed glazing;
///  - inside: the banking hall in light marble, the ceiling's square light panels and real lights, four counters (teak, white
///    marble tops, gold light under the lip, a monitor each, the station numbers 1-4 hanging), the black marble wall behind
///    them with the gold BANK and emblem, THE EXCHANGE OFFICE (KANTOR) at its north end with the rates board in 3D letters,
///    queue posts in polished gold with black ropes, the waiting corner (sofa, table, plants);
///  - behind the wall: the office and THE VAULT (skarbiec) - its round steel door standing open, deposit boxes on the walls,
///    gold bars on the table;
///  - automatic sliding glass doors (BraxDrzwiAutomatyczne), the ATM in its black marble frame with the camera over it.
/// Plan units x K (BraxChampionsMeshBatch). Nothing here was run in Unity: MISTRZOWIE_BANK in the log.</summary>
public static class BraxChampionsBank
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/Bank";
    public const string Nazwa = "MIASTO MISTRZÓW | BANK BRAXHORN + KANTOR (T01)";

    // ---------------------------------------------------------------- the site and the building (plan units)
    public const float SiteX0 = 825f, SiteZ0 = 760f, SiteX1 = 945f, SiteZ1 = 870f, Y = .16f;
    public const float BX0 = 835f, BX1 = 850.5f, BZ0 = 803.4f, BZ1 = 826.6f, Sc = .3f;     // the walls' outer faces, thickness
    public const float FFL = .24f, Sufit = 3.55f, Dach = 3.85f, Attyka = 4.33f, PortalTop = 5.1f, PortalX = 834.55f;
    public const float ForX1 = BX0, ForZ0 = 797f, ForZ1 = 833f, Opaska = 1.2f;              // the forecourt, the apron round the building
    public const float WejscieZ0 = 812.6f, WejscieZ1 = 817.4f, Drzwi = 2.4f, WejscieTop = 3.0f;
    public const float LadaX0 = 843.2f, LadaX1 = 844.2f, LadaZ0 = 806.6f, LadaZ1 = 821.4f, LadaH = .80f;
    public const float KantorZ0 = 822.2f, KantorZ1 = 825.6f;
    public const float SciankaX0 = 845.4f, SciankaX1 = 845.8f, PrzejscieZ1 = 805.0f;            // the black wall, the passage behind
    public const float SkarbiecZ = 816.3f;                                                      // the vault's partition (south face)
    public const int Stanowisk = 4;
    public static int Kolizji, Siedzisk, Sztabek, Skrytek, Swiatel;

    static Material kamien, nero, zloto, szyba, rama, posadzka, sufit, dach, tek, blat, led, panel, stal, alu, ekran, sznur, czern, bialy;
    static Transform kol;

    static void Materialy()
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        // the picture's light cool limestone: Poly Haven marble_01 slabs (their joints and veins) brought from beige to grey-white
        kamien = BraxChampionsFoundation.LibraryTravertine("bank_kamien", new Color(.93f, .99f, 1.12f), 1.4f);
        nero = BraxChampionsFoundation.SourceMaterialMaps("bank_nero", "nero_marquina", "marble_rock_02", 1.3f, Color.white);
        zloto = BraxChampionsFoundation.ZlotoPolerowane("bank_zloto");
        szyba = BraxChampionsHarbour.Surface("bank_szyba", new Color(.42f, .48f, .52f, .32f), .05f, 0f, null, true);
        szyba.SetFloat("_ReflectionStrength", .6f);
        rama = BraxChampionsHarbour.Graphite;
        posadzka = BraxChampionsFoundation.LibraryMarbleWhite("bank_posadzka", new Color(.90f, .90f, .90f), 2.4f);
        sufit = BraxChampionsFoundation.SourceMaterial("bank_sufit", "white_stucco_02", 3f, new Color(.96f, .96f, .95f));
        dach = BraxChampionsFoundation.SourceMaterial("bank_dach", "concrete_floor_02", 3f, new Color(.62f, .62f, .63f));
        tek = BraxChampionsFoundation.SourceMaterial("bank_tek", "teak_veneer", 1.2f, Color.white);
        blat = BraxChampionsFoundation.LibraryMarbleWhite("bank_blat", new Color(.98f, .98f, .97f), 2.4f);
        led = BraxChampionsHarbour.Led;
        panel = BraxChampionsHarbour.Surface("bank_panel_sufitowy", new Color(.95f, .96f, 1f), .4f, 0f, new Color(2.2f, 2.25f, 2.35f));
        stal = BraxChampionsFoundation.LibraryMetal("bank_stal_skarbca", new Color(.72f, .73f, .75f));
        alu = BraxChampionsHarbour.Steel;
        ekran = BraxChampionsHarbour.Surface("bank_ekran_bankomatu", new Color(.05f, .25f, .55f), .15f, 0f, new Color(.25f, 1.0f, 2.2f));
        sznur = BraxChampionsHarbour.Surface("bank_sznur_aksamit", new Color(.05f, .05f, .06f), .8f, 0f);
        czern = BraxChampionsHarbour.SignDark;
        bialy = BraxChampionsHarbour.SignFace;
    }

    // ---------------------------------------------------------------- helpers
    static void Kol(string n, float x0, float x1, float y0, float y1, float z0, float z1)
    {
        BraxChampionsMeshBatch.Collider(kol, n, new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, y1 - y0, z1 - z0));
        Kolizji++;
    }
    static void Pudlo(BraxChampionsMeshBatch b, Material m, float x0, float x1, float y0, float y1, float z0, float z1, string kolizja = null)
    {
        b.BoxMinMax(m, x0, x1, y0, y1, z0, z1);
        if (kolizja != null) Kol(kolizja, x0, x1, y0, y1, z0, z1);
    }
    /// <summary>A wall from u0 to u1 along z (wzdluzZ: x between a0..a1) or along x (z between a0..a1), y0..y1, with openings
    /// (u0, u1, y0, y1): the solid parts round them, each with its collider.</summary>
    static void Sciana(BraxChampionsMeshBatch b, Material m, bool wzdluzZ, float a0, float a1, float u0, float u1, float y0, float y1, string n, params Vector4[] otwory)
    {
        var o = new List<Vector4>(otwory); o.Sort((p, q) => p.x.CompareTo(q.x));
        void P(float s0, float s1, float h0, float h1)
        {
            if (s1 - s0 < 1e-3f || h1 - h0 < 1e-3f) return;
            if (wzdluzZ) Pudlo(b, m, a0, a1, h0, h1, s0, s1, n); else Pudlo(b, m, s0, s1, h0, h1, a0, a1, n);
        }
        float u = u0;
        foreach (var w in o)
        {
            P(u, w.x, y0, y1);
            P(w.x, w.y, y0, w.z);                 // under the opening
            P(w.x, w.y, w.w, y1);                 // over it
            u = w.y;
        }
        P(u, u1, y0, y1);
    }
    /// <summary>Glazing in a wall opening (plane a = the wall's middle): the glass, a black frame round it, mullions about every
    /// 1.6 and a transom at 2.35 when the opening is tall.</summary>
    static void Okno(BraxChampionsMeshBatch b, bool wzdluzZ, float a, float u0, float u1, float y0, float y1)
    {
        const float f = .06f, t = .05f;
        void R(float s0, float s1, float h0, float h1, Material m, float g)
        { if (wzdluzZ) b.BoxMinMax(m, a - g, a + g, h0, h1, s0, s1); else b.BoxMinMax(m, s0, s1, h0, h1, a - g, a + g); }
        R(u0 + f, u1 - f, y0 + f, y1 - f, szyba, .012f);
        R(u0, u1, y0, y0 + f, rama, t); R(u0, u1, y1 - f, y1, rama, t);
        R(u0, u0 + f, y0, y1, rama, t); R(u1 - f, u1, y0, y1, rama, t);
        int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 1.6f));
        for (int i = 1; i < n; i++) { float s = u0 + (u1 - u0) * i / n; R(s - f * .5f, s + f * .5f, y0, y1, rama, t); }
        if (y1 - y0 > 1.9f) R(u0, u1, 2.35f - f * .5f, 2.35f + f * .5f, rama, t);
        if (wzdluzZ) Kol("okno", a - .05f, a + .05f, y0, y1, u0, u1); else Kol("okno", u0, u1, y0, y1, a - .05f, a + .05f);
    }
    /// <summary>The gold bank emblem (a temple: steps, four columns, the architrave, the pediment) standing out of a face whose
    /// outward normal is n (horizontal), centred at c on it, h high.</summary>
    static void Godlo(BraxChampionsMeshBatch b, Material m, Vector3 c, Vector3 n, float h, float glebia)
    {
        n.y = 0; n.Normalize(); var r = Vector3.Cross(Vector3.up, n).normalized; float s = h / .83f;
        Vector3 P(float u, float v, float w) => c + r * (u * s) + Vector3.up * (v * s) + n * w;
        var q = Quaternion.LookRotation(n);
        void B(float u0, float u1, float v0, float v1) => b.Box(m, P((u0 + u1) * .5f, (v0 + v1) * .5f, glebia * .5f), new Vector3((u1 - u0) * s, (v1 - v0) * s, glebia), q);
        B(-.62f, .62f, 0f, .08f); B(-.55f, .55f, .08f, .14f);
        foreach (float u in new[] { -.42f, -.14f, .14f, .42f }) B(u - .06f, u + .06f, .14f, .50f);
        B(-.60f, .60f, .50f, .58f);
        // the pediment: a prism (front, back, two slopes), both windings (seen from anywhere, never a hole)
        Vector3 f0 = P(-.66f, .58f, glebia), f1 = P(.66f, .58f, glebia), f2 = P(0f, .83f, glebia), k0 = P(-.66f, .58f, 0f), k1 = P(.66f, .58f, 0f), k2 = P(0f, .83f, 0f);
        void T(Vector3 x, Vector3 y, Vector3 z) { b.Triangle(m, x, y, z); b.Triangle(m, x, z, y); }
        T(f0, f2, f1); T(f0, k0, k2); T(f0, k2, f2); T(f1, f2, k2); T(f1, k2, k1);
    }

    // ---------------------------------------------------------------- the whole
    public static Transform Zbuduj(Transform parent)
    {
        Kolizji = Siedzisk = Sztabek = Skrytek = Swiatel = 0;
        BraxChampionsMeshBatch.Folder(Folder);
        var g = new GameObject(Nazwa + " (owner 8.12)").transform; g.SetParent(parent, false);
        kol = new GameObject("kolizje").transform; kol.SetParent(g, false);
        // ---- the ground first, always: the site is cut out of the foundation
        Grunt(g);
        try
        {
            Materialy();
            var b = new BraxChampionsMeshBatch();
            Budynek(b); Fasada(b); Wnetrze(g, b); Skarbiec(b); Otoczenie(g, b);
            b.Build(g, Nazwa + " | budynek, fasada, wnętrze", Folder, true, K);
            DrzwiWejscia(g);
            Swiatla(g);
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI BANK: " + ex.GetType().Name + ": " + ex.Message + " - stoi sam grunt działki"); }
        Debug.Log("MISTRZOWIE_BANK site x " + SiteX0 + ".." + SiteX1 + " z " + SiteZ0 + ".." + SiteZ1 + " building x " + BX0 + ".." + BX1 + " z " + BZ0 + ".." + BZ1
                  + " counters=" + Stanowisk + " + kantor, vault (gold bars " + Sztabek + ", deposit boxes " + Skrytek + "), seats=" + Siedzisk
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
        { b.Quad(m, new Vector3(x0, Y, z0), new Vector3(x0, Y, z1), new Vector3(x1, Y, z1), new Vector3(x1, Y, z0)); }
        float ax0 = BX0, ax1 = BX1 + Opaska, az0 = BZ0 - Opaska, az1 = BZ1 + Opaska;
        Q(plyty, SiteX0, ForX1, ForZ0, ForZ1);                                       // the forecourt to the access path
        Q(plyty, ax0, ax1, BZ1, az1); Q(plyty, ax0, ax1, az0, BZ0); Q(plyty, BX1, ax1, BZ0, BZ1);   // the apron
        Q(trawa, SiteX0, SiteX1, SiteZ0, ForZ0); Q(trawa, SiteX0, SiteX1, ForZ1, SiteZ1);
        Q(trawa, ax0, SiteX1, ForZ0, az0); Q(trawa, ax0, SiteX1, az1, ForZ1); Q(trawa, ax1, SiteX1, az0, az1);
        b.Build(g, Nazwa + " | grunt (płyty miasta, trawnik)", Folder, false, K);
        BraxChampionsMeshBatch.Collider(kol, "podłoga działki banku", new Vector3((SiteX0 + SiteX1) * .5f, Y - .25f, (SiteZ0 + SiteZ1) * .5f), new Vector3(SiteX1 - SiteX0, .5f, SiteZ1 - SiteZ0));
    }

    // ---------------------------------------------------------------- the shell
    static readonly Vector4[] OknaPrzod = { new Vector4(806.4f, 810.6f, .70f, 2.95f), new Vector4(819.4f, 825.6f, .70f, 2.95f) };
    static readonly Vector4[] OknaBok = { new Vector4(837.3f, 840.3f, .70f, 2.95f), new Vector4(841.9f, 844.9f, .70f, 2.95f) };
    static void Budynek(BraxChampionsMeshBatch b)
    {
        float xi0 = BX0 + Sc, xi1 = BX1 - Sc, zi0 = BZ0 + Sc, zi1 = BZ1 - Sc;
        // the floor slab, the ceiling, the roof
        Pudlo(b, posadzka, xi0, xi1, Y, FFL, zi0, zi1, "posadzka");
        b.BoxMinMax(sufit, xi0, xi1, Sufit, Sufit + .05f, zi0, zi1);
        Pudlo(b, dach, xi0, xi1, Sufit + .05f, Dach, zi0, zi1, "dach");
        // the walls: the front with the entrance and two windows, the sides with two windows each (the south one a high window
        // to the office), the back solid (its service door is a panel)
        var wej = new Vector4(WejscieZ0, WejscieZ1, FFL, WejscieTop);
        Sciana(b, kamien, true, BX0, BX0 + Sc, BZ0, BZ1, Y, Attyka, "ściana frontowa", OknaPrzod[0], OknaPrzod[1], wej);
        Sciana(b, kamien, true, BX1 - Sc, BX1, BZ0, BZ1, Y, Attyka, "ściana tylna");
        Sciana(b, kamien, false, BZ0, BZ0 + Sc, xi0, xi1, Y, Attyka, "ściana południowa", OknaBok[0], OknaBok[1], new Vector4(846.8f, 849.2f, 1.60f, 2.95f));
        Sciana(b, kamien, false, BZ1 - Sc, BZ1, xi0, xi1, Y, Attyka, "ściana północna", OknaBok[0], OknaBok[1]);
        foreach (var o in OknaPrzod) Okno(b, true, BX0 + Sc * .5f, o.x, o.y, o.z, o.w);
        foreach (var o in OknaBok) { Okno(b, false, BZ0 + Sc * .5f, o.x, o.y, o.z, o.w); Okno(b, false, BZ1 - Sc * .5f, o.x, o.y, o.z, o.w); }
        Okno(b, false, BZ0 + Sc * .5f, 846.8f, 849.2f, 1.60f, 2.95f);
        // the parapet's coping
        b.BoxMinMax(kamien, BX0 - .15f, BX1 + .15f, Attyka, Attyka + .06f, BZ0 - .15f, BZ0 + .3f);
        b.BoxMinMax(kamien, BX0 - .15f, BX1 + .15f, Attyka, Attyka + .06f, BZ1 - .3f, BZ1 + .15f);
        b.BoxMinMax(kamien, BX0 - .15f, BX0 + .3f, Attyka, Attyka + .06f, BZ0 + .3f, BZ1 - .3f);
        b.BoxMinMax(kamien, BX1 - .3f, BX1 + .15f, Attyka, Attyka + .06f, BZ0 + .3f, BZ1 - .3f);
        // the roof's plant: two condensers and a hatch
        foreach (float z in new[] { 808f, 812.5f }) { b.BoxMinMax(alu, 846f, 848.2f, Dach, Dach + .9f, z, z + 1.6f); b.Cylinder(czern, new Vector3(847.1f, Dach + .9f, z + .8f), .55f, .02f, 20, Quaternion.identity, true, false); }
        b.BoxMinMax(alu, 840f, 841f, Dach, Dach + .35f, 820f, 821f);
    }

    // ---------------------------------------------------------------- the facade of the picture
    static void Fasada(BraxChampionsMeshBatch b)
    {
        // the black marble plinth round the building (0.70 high, 0.22 proud: the pilasters stand on it), broken at the entrance
        const float pp = .22f, ph = .70f;
        Pudlo(b, nero, BX0 - pp, BX0, Y, ph, BZ0 - pp, WejscieZ0, "cokół"); Pudlo(b, nero, BX0 - pp, BX0, Y, ph, WejscieZ1, BZ1 + pp, "cokół");
        Pudlo(b, nero, BX1, BX1 + pp, Y, ph, BZ0 - pp, BZ1 + pp, "cokół");
        Pudlo(b, nero, BX0, BX1, Y, ph, BZ0 - pp, BZ0, "cokół"); Pudlo(b, nero, BX0, BX1, Y, ph, BZ1, BZ1 + pp, "cokół");
        // the pilasters (0.18 proud) and the cornice band over them, the gold LED line in its soffit
        const float pi = .18f, gz = 3.55f;
        foreach (var (z0, z1) in new[] { (BZ0, BZ0 + 1f), (810.6f, 811.4f), (818.6f, 819.4f), (BZ1 - 1f, BZ1) })
            b.BoxMinMax(kamien, BX0 - pi, BX0, ph, gz, z0, z1);
        foreach (var (x0, x1) in new[] { (BX0, BX0 + 1f), (840.3f, 841.9f), (844.9f, 845.9f), (BX1 - 1f, BX1) })
        {
            b.BoxMinMax(kamien, x0, x1, ph, gz, BZ0 - pi, BZ0); b.BoxMinMax(kamien, x0, x1, ph, gz, BZ1, BZ1 + pi);
        }
        const float pg = .12f;
        b.BoxMinMax(kamien, BX0 - pg, BX0, gz, Attyka, BZ0 - pg, PortalZ0); b.BoxMinMax(kamien, BX0 - pg, BX0, gz, Attyka, PortalZ1, BZ1 + pg);
        b.BoxMinMax(kamien, BX0, BX1 + pg, gz, Attyka, BZ0 - pg, BZ0); b.BoxMinMax(kamien, BX0, BX1 + pg, gz, Attyka, BZ1, BZ1 + pg);
        b.BoxMinMax(kamien, BX1, BX1 + pg, gz, Attyka, BZ0, BZ1);
        b.BoxMinMax(led, BX0 - pg, BX0 - .02f, gz - .015f, gz, BZ0 - pg, PortalZ0); b.BoxMinMax(led, BX0 - pg, BX0 - .02f, gz - .015f, gz, PortalZ1, BZ1 + pg);
        b.BoxMinMax(led, BX0, BX1 + pg, gz - .015f, gz, BZ0 - pg, BZ0 - .02f); b.BoxMinMax(led, BX0, BX1 + pg, gz - .015f, gz, BZ1 + .02f, BZ1 + pg);
        // ---- THE PORTAL: black marble, the entrance in it, BANK in gold and the emblem over it, a gold line at its top
        Pudlo(b, nero, PortalX, BX0, Y, WejscieTop, PortalZ0, WejscieZ0, "portal"); Pudlo(b, nero, PortalX, BX0, Y, WejscieTop, WejscieZ1, PortalZ1, "portal");
        Pudlo(b, nero, PortalX, BX0 + Sc, WejscieTop, PortalTop, PortalZ0, PortalZ1, "portal");
        b.BoxMinMax(nero, BX0 + Sc, BX0 + 1.3f, Attyka, PortalTop, PortalZ0, PortalZ1);                        // its back over the roof
        b.BoxMinMax(zloto, PortalX - .01f, PortalX, PortalTop - .1f, PortalTop - .04f, PortalZ0 + .1f, PortalZ1 - .1f);
        b.BoxMinMax(nero, PortalX - .08f, BX0 + 1.3f, PortalTop, PortalTop + .06f, PortalZ0 - .04f, PortalZ1 + .04f);      // its cap
        b.BoxMinMax(led, PortalX - .02f, PortalX, WejscieTop + .02f, WejscieTop + .05f, WejscieZ0, WejscieZ1);            // light over the doors
        BraxChampionsLetters3D.Text(b, zloto, zloto, "BANK", new Vector3(PortalX, 3.30f, 815f), -90f, .78f, .08f, .14f, PortalZ1 - PortalZ0 - 1.2f);
        Godlo(b, zloto, new Vector3(PortalX, 4.14f, 815f), Vector3.left, .80f, .07f);
        // the entrance: fixed glass beside the sliding doors and over them, black frames
        float xs = BX0 + Sc * .5f + .06f;
        foreach (var (z0, z1) in new[] { (WejscieZ0, 815f - Drzwi * .5f), (815f + Drzwi * .5f, WejscieZ1) })
        {
            b.BoxMinMax(szyba, xs - .012f, xs + .012f, FFL + .06f, 2.84f, z0 + .05f, z1 - .05f);
            b.BoxMinMax(rama, xs - .05f, xs + .05f, FFL, FFL + .06f, z0, z1); b.BoxMinMax(rama, xs - .05f, xs + .05f, FFL, 2.9f, z0, z0 + .05f); b.BoxMinMax(rama, xs - .05f, xs + .05f, FFL, 2.9f, z1 - .05f, z1);
            Kol("szyba wejścia", xs - .05f, xs + .05f, FFL, 2.9f, z0, z1);
        }
        b.BoxMinMax(rama, xs - .05f, xs + .05f, 2.84f, 2.9f, WejscieZ0, WejscieZ1);
        b.BoxMinMax(szyba, xs - .012f, xs + .012f, 2.9f, WejscieTop - .04f, WejscieZ0 + .05f, WejscieZ1 - .05f);
        b.BoxMinMax(rama, xs - .05f, xs + .05f, WejscieTop - .04f, WejscieTop, WejscieZ0, WejscieZ1);
        // ---- the wall sconces (up and down light) on the portal and the piers
        foreach (var (x, z) in new[] { (PortalX, 812.0f), (PortalX, 818.0f), (BX0 - pi, 811.0f), (BX0 - pi, 819.0f), (BX0 - pi, BZ0 + .5f), (BX0 - pi, BZ1 - .5f) })
        {
            b.BoxMinMax(rama, x - .14f, x, 1.95f, 2.40f, z - .08f, z + .08f);
            b.BoxMinMax(led, x - .13f, x - .01f, 2.40f, 2.41f, z - .07f, z + .07f); b.BoxMinMax(led, x - .13f, x - .01f, 1.94f, 1.95f, z - .07f, z + .07f);
        }
        // ---- the ATM in its black marble frame (south wing), the sign over it, the camera
        Pudlo(b, nero, BX0 - .25f, BX0, Y, 3.0f, 804.5f, 806.3f, "bankomat rama");
        Pudlo(b, alu, BX0 - .45f, BX0 - .25f, .75f, 2.15f, 804.85f, 805.95f, "bankomat");
        b.BoxMinMax(ekran, BX0 - .456f, BX0 - .45f, 1.55f, 1.95f, 805.05f, 805.75f);
        b.BoxMinMax(czern, BX0 - .56f, BX0 - .45f, 1.18f, 1.24f, 805.1f, 805.7f);                                     // the keypad's shelf
        b.BoxMinMax(czern, BX0 - .58f, BX0 - .50f, 1.24f, 1.30f, 805.2f, 805.6f);
        b.BoxMinMax(czern, BX0 - .46f, BX0 - .45f, 1.42f, 1.46f, 805.55f, 805.75f);                                   // the card slot
        b.BoxMinMax(czern, BX0 - .32f, BX0 - .25f, 2.35f, 2.78f, 804.6f, 806.2f);
        b.BoxMinMax(zloto, BX0 - .33f, BX0 - .32f, 2.33f, 2.80f, 804.58f, 804.62f); b.BoxMinMax(zloto, BX0 - .33f, BX0 - .32f, 2.33f, 2.80f, 806.18f, 806.22f);
        BraxChampionsLetters3D.Text(b, bialy, czern, "ATM", new Vector3(BX0 - .32f, 2.45f, 805.4f), -90f, .22f, .02f, .12f, 1.3f);
        // the camera on the corner pilaster, looking at the ATM
        b.BoxMinMax(alu, BX0 - pi - .2f, BX0 - pi, 3.05f, 3.12f, 803.85f, 803.95f);
        b.Box(bialy, new Vector3(BX0 - pi - .34f, 3.0f, 803.9f), new Vector3(.32f, .12f, .12f), Quaternion.Euler(0f, 90f, 18f));
        b.Cylinder(czern, new Vector3(BX0 - pi - .49f, 2.95f, 803.9f), .045f, .04f, 10, Quaternion.FromToRotation(Vector3.up, Vector3.left), true, false);
        // ---- the back: the service door, two condensers on the ground, a louvre
        b.BoxMinMax(rama, BX1, BX1 + .04f, FFL, 2.4f, 812.4f, 813.7f);
        b.BoxMinMax(alu, BX1 + .03f, BX1 + .06f, 1.1f, 1.15f, 813.3f, 813.55f);
        foreach (float z in new[] { 816.5f, 818.4f })
        {
            Pudlo(b, alu, BX1 + .3f, BX1 + 1.0f, Y, 1.05f, z, z + 1.5f, "klimatyzator");
            b.Cylinder(czern, new Vector3(BX1 + 1.0f, .62f, z + .75f), .32f, .01f, 20, Quaternion.FromToRotation(Vector3.up, Vector3.right), true, false);
        }
        b.BoxMinMax(alu, BX1, BX1 + .05f, 2.6f, 3.2f, 820.5f, 821.7f);
        for (float y = 2.66f; y < 3.15f; y += .08f) b.BoxMinMax(czern, BX1 + .05f, BX1 + .07f, y, y + .02f, 820.55f, 821.65f);
    }
    public const float PortalZ0 = 811.4f, PortalZ1 = 818.6f;

    // ---------------------------------------------------------------- the hall
    static BraxKatalog.Ctx kat;
    static void Wnetrze(Transform g, BraxChampionsMeshBatch b)
    {
        float xi0 = BX0 + Sc, zi0 = BZ0 + Sc, zi1 = BZ1 - Sc;
        // the ceiling's square light panels over the hall
        foreach (float x in new[] { 837.4f, 840.4f, 843.2f })
            foreach (float z in new[] { 806.6f, 810.8f, 815.0f, 819.2f, 823.4f })
                b.BoxMinMax(panel, x - .45f, x + .45f, Sufit - .02f, Sufit, z - .45f, z + .45f);
        // THE BLACK WALL behind the counters, the gold BANK and the emblem on it; the passage to the back at its south end
        Pudlo(b, nero, SciankaX0, SciankaX1, FFL, Sufit, PrzejscieZ1, zi1, "ścianka za ladami");
        BraxChampionsLetters3D.Text(b, zloto, zloto, "BANK", new Vector3(SciankaX0, 2.36f, 814.0f), -90f, .52f, .05f, .14f, 4f);
        Godlo(b, zloto, new Vector3(SciankaX0, 2.92f, 814.0f), Vector3.left, .5f, .04f);
        b.BoxMinMax(led, SciankaX0 - .02f, SciankaX0, Sufit - .08f, Sufit - .05f, PrzejscieZ1 + .2f, zi1 - .2f);
        // THE COUNTERS: teak, a white marble top over a gold light line, dividers between the stations, a monitor each, the
        // station numbers hanging from the ceiling
        Pudlo(b, tek, LadaX0, LadaX1, FFL, FFL + LadaH, LadaZ0, LadaZ1, "lada");
        b.BoxMinMax(blat, LadaX0 - .1f, LadaX1 + .05f, FFL + LadaH, FFL + LadaH + .06f, LadaZ0 - .05f, LadaZ1 + .05f);
        b.BoxMinMax(led, LadaX0 - .02f, LadaX0, FFL + LadaH - .05f, FFL + LadaH - .02f, LadaZ0 + .05f, LadaZ1 - .05f);
        b.BoxMinMax(czern, LadaX0 + .04f, LadaX1, FFL, FFL + .08f, LadaZ0, LadaZ1);
        kat = new BraxKatalog.Ctx { m = b, root = g, cols = kol, unit = K, water = null, inst = g, seat = Siedzisko };
        float krok = (LadaZ1 - LadaZ0) / Stanowisk;
        for (int i = 0; i < Stanowisk; i++)
        {
            float zc = LadaZ0 + krok * (i + .5f);
            if (i > 0) b.BoxMinMax(tek, LadaX0 + .1f, LadaX1, FFL + LadaH + .06f, FFL + LadaH + .58f, LadaZ0 + krok * i - .02f, LadaZ0 + krok * i + .02f);
            BraxKatalog.Monitor(kat, new Vector3(LadaX0 + .62f, FFL + LadaH + .06f, zc), Vector3.right, i + 1, 24f);
            // the number: a black box on two rods, the digit in gold on both faces
            b.BoxMinMax(czern, 843.66f, 843.74f, 2.78f, 3.22f, zc - .26f, zc + .26f);
            foreach (float dz in new[] { -.18f, .18f }) b.Cylinder(alu, new Vector3(843.7f, 3.22f, zc + dz), .012f, Sufit - 3.22f, 6, Quaternion.identity, false, false);
            BraxChampionsLetters3D.Text(b, zloto, zloto, (i + 1).ToString(), new Vector3(843.66f, 2.86f, zc), -90f, .28f, .02f);
            BraxChampionsLetters3D.Text(b, zloto, zloto, (i + 1).ToString(), new Vector3(843.74f, 2.86f, zc), 90f, .28f, .02f);
        }
        // THE EXCHANGE OFFICE: its own counter (black marble, a gold edge) and the rates board on the wall over it
        Pudlo(b, nero, LadaX0, LadaX1, FFL, FFL + LadaH, KantorZ0, KantorZ1, "lada kantoru");
        b.BoxMinMax(blat, LadaX0 - .1f, LadaX1 + .05f, FFL + LadaH, FFL + LadaH + .06f, KantorZ0 - .05f, KantorZ1 + .05f);
        b.BoxMinMax(zloto, LadaX0 - .11f, LadaX0 - .1f, FFL + LadaH - .02f, FFL + LadaH + .06f, KantorZ0 - .05f, KantorZ1 + .05f);
        BraxChampionsLetters3D.Text(b, zloto, zloto, "KANTOR", new Vector3(LadaX0, FFL + .38f, (KantorZ0 + KantorZ1) * .5f), -90f, .2f, .02f, .14f, KantorZ1 - KantorZ0 - .6f);
        BraxKatalog.Monitor(kat, new Vector3(LadaX0 + .62f, FFL + LadaH + .06f, (KantorZ0 + KantorZ1) * .5f), Vector3.right, 5, 24f);
        TablicaKursow(b);
        // THE QUEUE: polished gold posts in a line before the counters, black velvet ropes between them
        float px = 840.6f; Vector3 poprz = Vector3.zero; bool pierwszy = true;
        for (float z = 807.0f; z <= 821.01f; z += 2.0f)
        {
            var p = new Vector3(px, FFL, z);
            b.Cylinder(zloto, p, .16f, .03f, 16, Quaternion.identity, true, false);
            b.Cylinder(zloto, p + Vector3.up * .03f, .035f, .72f, 10, Quaternion.identity, true, false);
            b.Cylinder(zloto, p + Vector3.up * .75f, .055f, .05f, 12, Quaternion.identity, true, false);
            Kol("słupek kolejki", px - .06f, px + .06f, FFL, FFL + .8f, z - .06f, z + .06f);
            if (!pierwszy) b.Tube(sznur, poprz + Vector3.up * .72f, p + Vector3.up * .72f, .022f, 8, 8, .12f);
            poprz = p; pierwszy = false;
        }
        // THE WAITING CORNER: a sofa against the south wall, a low table, plants
        BraxKatalog.Sofa(kat, new Vector3(838.6f, FFL, zi0 + .55f), Vector3.forward, 2.4f, 1, "sofa w banku");
        BraxKatalog.CoffeeTable(kat, new Vector3(838.6f, FFL, zi0 + 1.75f), Vector3.forward);
        Roslina(g, "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf", new Vector3(xi0 + .5f, FFL, zi0 + .5f), 30f);
        Roslina(g, "ArenaLobby/potted_plant_01/potted_plant_01_1k.gltf", new Vector3(xi0 + .5f, FFL, zi1 - .5f), 140f);
        Roslina(g, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", new Vector3(841.6f, FFL, zi0 + .45f), 70f);
        Roslina(g, "ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", new Vector3(841.8f, FFL, zi1 - .45f), 200f);
    }

    // the rates board: a black panel on the wall over the exchange counter, KANTOR in gold, the currencies in light letters
    static readonly string[,] Kursy = { { "EUR", "4,28", "4,35" }, { "USD", "3,98", "4,06" }, { "GBP", "5,02", "5,12" }, { "CHF", "4,48", "4,57" } };
    static void TablicaKursow(BraxChampionsMeshBatch b)
    {
        float x = SciankaX0 - .05f, z0 = KantorZ0 - .2f, z1 = KantorZ1 + .2f;
        b.BoxMinMax(czern, x, SciankaX0, 1.55f, 3.30f, z0, z1);
        b.BoxMinMax(zloto, x - .01f, x, 3.26f, 3.30f, z0, z1); b.BoxMinMax(zloto, x - .01f, x, 1.55f, 1.59f, z0, z1);
        BraxChampionsLetters3D.Text(b, zloto, zloto, "KANTOR", new Vector3(x, 2.96f, (z0 + z1) * .5f), -90f, .22f, .02f, .14f, z1 - z0 - .4f);
        // the columns, from the viewer's left (+z): the currency, buying, selling
        float[] kolumny = { z1 - .55f, (z0 + z1) * .5f - .05f, z0 + .7f };
        string[] naglowek = { "WALUTA", "KUPNO", "SPRZEDAŻ" };
        for (int c = 0; c < 3; c++) BraxChampionsLetters3D.Text(b, zloto, zloto, naglowek[c], new Vector3(x, 2.68f, kolumny[c]), -90f, .07f, .01f, .1f, 1.0f);
        for (int r = 0; r < Kursy.GetLength(0); r++)
            for (int c = 0; c < 3; c++)
                BraxChampionsLetters3D.Text(b, bialy, czern, Kursy[r, c], new Vector3(x, 2.36f - r * .26f, kolumny[c]), -90f, .13f, .015f, .1f, 1.0f);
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

    // ---------------------------------------------------------------- behind the wall: the office and THE VAULT
    static void Skarbiec(BraxChampionsMeshBatch b)
    {
        float xi1 = BX1 - Sc, zi1 = BZ1 - Sc;
        // the office: a desk with a monitor, cabinets
        Pudlo(b, tek, 847.3f, 849.5f, FFL + .72f, FFL + .78f, 808.4f, 809.6f, "biurko");
        foreach (float x in new[] { 847.4f, 849.4f }) foreach (float z in new[] { 808.5f, 809.5f }) b.BoxMinMax(rama, x - .03f, x + .03f, FFL, FFL + .72f, z - .03f, z + .03f);
        BraxKatalog.Monitor(kat, new Vector3(848.4f, FFL + .78f, 809.3f), Vector3.back, 6, 24f);
        for (int i = 0; i < 3; i++) Pudlo(b, alu, xi1 - .5f, xi1, FFL, FFL + 1.3f, 810.6f + i * .9f, 811.45f + i * .9f, "szafka");
        // the vault's partition: steel-faced concrete, the door opening, a thick steel frame round it
        float s0 = SkarbiecZ, s1 = SkarbiecZ + .5f, dx0 = 847.1f, dx1 = 848.9f, dy1 = FFL + 1.9f;
        Sciana(b, stal, false, s0, s1, SciankaX1, xi1, FFL, Sufit, "ściana skarbca", new Vector4(dx0, dx1, FFL, dy1));
        b.BoxMinMax(alu, dx0 - .12f, dx0, FFL, dy1 + .12f, s0 - .04f, s1 + .04f); b.BoxMinMax(alu, dx1, dx1 + .12f, FFL, dy1 + .12f, s0 - .04f, s1 + .04f);
        b.BoxMinMax(alu, dx0 - .12f, dx1 + .12f, dy1, dy1 + .12f, s0 - .04f, s1 + .04f);
        // THE ROUND DOOR standing open into the office on its hinge (the opening's west edge): 2 m across, 0.45 thick, its
        // locking bolts round the rim, the wheel with three spokes on its face
        var os = new Vector3(dx0 - .45f, FFL + 1.0f, s0 - 1.0f);
        var w = Quaternion.FromToRotation(Vector3.up, Vector3.right);
        b.Cylinder(stal, os, .98f, .42f, 32, w, true, true);
        Kol("drzwi skarbca", os.x, os.x + .42f, FFL, FFL + 2f, os.z - .98f, os.z + .98f);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.PI * 2f / 12f;
            b.Cylinder(alu, os + new Vector3(.42f, Mathf.Sin(a) * .8f, Mathf.Cos(a) * .8f), .05f, .12f, 8, w, true, false);
        }
        var kol0 = os + new Vector3(-.02f, 0f, 0f); var wl = Quaternion.FromToRotation(Vector3.up, Vector3.left);
        b.Cylinder(alu, kol0, .14f, .18f, 16, wl, true, false);
        for (int i = 0; i < 16; i++)
        {
            float a0 = i * Mathf.PI * 2f / 16f, a1 = (i + 1) * Mathf.PI * 2f / 16f;
            b.Tube(alu, kol0 + new Vector3(-.18f, Mathf.Sin(a0) * .45f, Mathf.Cos(a0) * .45f), kol0 + new Vector3(-.18f, Mathf.Sin(a1) * .45f, Mathf.Cos(a1) * .45f), .03f, 6);
        }
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.PI * 2f / 3f + .3f;
            b.Tube(alu, kol0 + new Vector3(-.18f, 0f, 0f), kol0 + new Vector3(-.18f, Mathf.Sin(a) * .45f, Mathf.Cos(a) * .45f), .025f, 6);
        }
        // inside: deposit boxes on the east and north walls, a table with the gold bars
        void Skrytki(bool wschod)
        {
            int nu = wschod ? 8 : 4, nv = 6; float u0 = wschod ? s1 + .15f : SciankaX1 + .3f, u1 = wschod ? zi1 - .15f : xi1 - .2f;
            float du = (u1 - u0) / nu, dv = (2.95f - (FFL + .35f)) / nv;
            for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    float a = u0 + du * i + .02f, e = u0 + du * (i + 1) - .02f, y0 = FFL + .35f + dv * j + .02f, y1 = FFL + .35f + dv * (j + 1) - .02f;
                    if (wschod) { b.BoxMinMax(stal, xi1 - .04f, xi1, y0, y1, a, e); b.BoxMinMax(zloto, xi1 - .06f, xi1 - .04f, (y0 + y1) * .5f - .02f, (y0 + y1) * .5f + .02f, e - .14f, e - .06f); }
                    else { b.BoxMinMax(stal, a, e, y0, y1, zi1 - .04f, zi1); b.BoxMinMax(zloto, e - .14f, e - .06f, (y0 + y1) * .5f - .02f, (y0 + y1) * .5f + .02f, zi1 - .06f, zi1 - .04f); }
                    Skrytek++;
                }
        }
        Skrytki(true); Skrytki(false);
        Pudlo(b, alu, 846.9f, 849.1f, FFL + .78f, FFL + .82f, 820.3f, 822.7f, "stół w skarbcu");
        foreach (float x in new[] { 847.0f, 849.0f }) foreach (float z in new[] { 820.4f, 822.6f }) b.BoxMinMax(alu, x - .03f, x + .03f, FFL, FFL + .78f, z - .03f, z + .03f);
        // the gold: bars (0.25 x 0.08 x 0.09) in three stacks, a pyramid each
        foreach (float zc in new[] { 820.9f, 821.5f, 822.1f })
            for (int warstwa = 0; warstwa < 3; warstwa++)
                for (int i = 0; i < 3 - warstwa; i++)
                {
                    float x = 847.6f + (i - (2 - warstwa) * .5f) * .22f + .4f, y = FFL + .82f + warstwa * .07f;
                    b.BoxMinMax(zloto, x - .1f, x + .1f, y, y + .07f, zc - .09f, zc + .09f);
                    Sztabek++;
                }
    }

    // ---------------------------------------------------------------- outside: the planters, the banner post
    static void Otoczenie(Transform g, BraxChampionsMeshBatch b)
    {
        foreach (var (z0, z1) in new[] { (809.4f, 810.5f), (819.5f, 820.6f) })
        {
            float x0 = BX0 - 1.55f, x1 = BX0 - .45f;
            Pudlo(b, nero, x0, x1, Y, Y + .7f, z0, z1, "donica");
            b.BoxMinMax(rama, x0 + .05f, x1 - .05f, Y + .69f, Y + .7f, z0 + .05f, z1 - .05f);
            b.BoxMinMax(led, x0 - .01f, x0, Y + .06f, Y + .09f, z0 + .04f, z1 - .04f);                       // gold light at its foot
            Krzew(g, new Vector3((x0 + x1) * .5f, Y + .69f, (z0 + z1) * .5f), .95f);
        }
        // the banner post at the forecourt's corner by the street: a black lantern post, a black banner with the gold BANK
        var p = new Vector3(826.6f, Y, 830.8f);
        b.Cylinder(rama, p, .14f, .4f, 12, Quaternion.identity, true, false, .1f);
        b.Cylinder(rama, p + Vector3.up * .4f, .07f, 4.2f, 10, Quaternion.identity, true, false, .05f);
        b.Cylinder(rama, p + Vector3.up * 4.6f, .22f, .5f, 8, Quaternion.identity, true, true, .18f);
        b.Cylinder(led, p + Vector3.up * 4.68f, .17f, .34f, 8, Quaternion.identity, false, false, .14f);
        Kol("słup z banerem", p.x - .15f, p.x + .15f, Y, Y + 5f, p.z - .15f, p.z + .15f);
        foreach (float y in new[] { 2.1f, 3.7f }) b.BoxMinMax(rama, p.x - .025f, p.x + .025f, y - .025f, y + .025f, p.z + .05f, p.z + 1.05f);
        float bz0 = p.z + .1f, bz1 = p.z + 1.05f;
        b.BoxMinMax(czern, p.x - .03f, p.x + .03f, 2.05f, 3.75f, bz0, bz1);
        foreach (float s in new[] { -1f, 1f })
        {
            float fx = p.x + s * .03f;
            BraxChampionsLetters3D.Text(b, zloto, zloto, "BANK", new Vector3(fx, 2.32f, (bz0 + bz1) * .5f), s < 0 ? -90f : 90f, .2f, .015f, .12f, bz1 - bz0 - .15f);
            Godlo(b, zloto, new Vector3(fx, 2.68f, (bz0 + bz1) * .5f), s < 0 ? Vector3.left : Vector3.right, .5f, .015f);
            b.BoxMinMax(zloto, Mathf.Min(fx, fx + s * .01f), Mathf.Max(fx, fx + s * .01f), 2.16f, 2.19f, bz0 + .08f, bz1 - .08f);
        }
    }

    // the A1 entrance's clipped shrub (the project's park_shrub.glb), its foot on the planter's soil
    static void Krzew(Transform g, Vector3 p, float wysokosc)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(BraxChampionsArenaArrival.PremiumShrubSourcePath);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI BANK: brak krzewu " + BraxChampionsArenaArrival.PremiumShrubSourcePath + " - donica bez krzewu"); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "BANK | bukszpan w donicy (park_shrub.glb)"; go.transform.SetParent(g, false);
        go.transform.localPosition = p * K;
        var rs = go.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
        var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        if (bb.size.y > .001f) go.transform.localScale *= wysokosc * K / bb.size.y;
        bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
        go.transform.position += Vector3.up * (p.y * K - bb.min.y);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
    }

    // ---------------------------------------------------------------- the automatic sliding doors
    static void DrzwiWejscia(Transform g)
    {
        var d = new GameObject("BANK | drzwi automatyczne").transform; d.SetParent(g, false);
        d.localPosition = new Vector3(BX0 + Sc * .5f - .06f, FFL, 815f) * K; d.localRotation = Quaternion.Euler(0f, 90f, 0f);
        var auto = d.gameObject.AddComponent<BraxDrzwiAutomatyczne>(); auto.nazwa = "BANK"; auto.przesuw = Drzwi * .5f * K; auto.zasieg = 2.6f * K;
        Transform Skrzydlo(string n, float x)
        {
            var t = new GameObject("skrzydło " + n).transform; t.SetParent(d, false); t.localPosition = new Vector3(x, 0f, 0f) * K;
            var s = new BraxChampionsMeshBatch(); float h = Drzwi * .25f - .01f;              // half a leaf
            s.BoxMinMax(szyba, -h + .05f, h - .05f, .1f, 2.54f, -.012f, .012f);
            s.BoxMinMax(rama, -h, h, 0f, .1f, -.03f, .03f); s.BoxMinMax(rama, -h, h, 2.54f, 2.6f, -.03f, .03f);
            s.BoxMinMax(rama, -h, -h + .05f, 0f, 2.6f, -.03f, .03f); s.BoxMinMax(rama, h - .05f, h, 0f, 2.6f, -.03f, .03f);
            s.BoxMinMax(zloto, -.02f, .02f, .95f, 1.45f, -.06f, -.03f); s.BoxMinMax(zloto, -.02f, .02f, .95f, 1.45f, .03f, .06f);   // the pull bars
            var built = s.Build(t, "skrzydło drzwi banku " + n, Folder, false, K);
            foreach (var r in built.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            BraxChampionsMeshBatch.Collider(t, "skrzydło drzwi", new Vector3(0f, 1.3f, 0f), new Vector3(Drzwi * .5f, 2.6f, .08f)); Kolizji++;
            return t;
        }
        auto.skrzydloL = Skrzydlo("lewe", -Drzwi * .25f); auto.skrzydloP = Skrzydlo("prawe", Drzwi * .25f);
    }

    // ---------------------------------------------------------------- the lights: the hall's always on, the entrance's at night
    static void Swiatla(Transform g)
    {
        var w = new GameObject("BANK | światła wnętrza").transform; w.SetParent(g, false);
        foreach (var p in new[] { new Vector3(838.8f, 3.1f, 809f), new Vector3(838.8f, 3.1f, 821f), new Vector3(842.4f, 3.1f, 809f), new Vector3(842.4f, 3.1f, 821f),
                                  new Vector3(848.2f, 3.1f, 810f), new Vector3(848.2f, 3.1f, 821f) })
        {
            var o = new GameObject("lampa banku"); o.transform.SetParent(w, false); o.transform.localPosition = p * K;
            var l = o.AddComponent<Light>(); l.type = LightType.Point; l.range = 9f * K; l.intensity = 1.1f; l.color = new Color(1f, .97f, .92f);
            l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForceVertex; Swiatel++;
        }
        BraxChampionsLatarnieBudowa.Materialy();
        var n = new GameObject("BANK | światła wejścia (nocą)").transform; n.SetParent(g, false);
        var lista = new List<GameObject>
        {
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(PortalX - 1.2f, 3.4f, 815f), 14f, 1.6f, "nad wejściem"),
            BraxChampionsLatarnieBudowa.Swiatlo(n, new Vector3(826.6f, 4.4f, 830.8f), 12f, 1.3f, "słup z banerem")
        };
        BraxChampionsLatarnieBudowa.Grupa(n.gameObject, lista, false);
        Swiatel += lista.Count;
    }
}
