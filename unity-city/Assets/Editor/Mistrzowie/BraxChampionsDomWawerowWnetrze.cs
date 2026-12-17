using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using W = BraxWnetrzaKit;

// DOM RODZINY WAWERÓW - THE HOUSE YOU LIVE IN (owner 8.12.2026 20:26: "zrób użytkowy dom Wawrów wszystkie domy mają być
// funkcjonalne i urzytkowe"; 20:35: "te domu mają pięknie wyglądać w środku i zewnątrz ... tekstury działające telewizory";
// 20:36: "Prawdziwe tekstury miało być").
//
// The estate's house (BraxClaudeOsiedle.WawerHouse) was a closed block with "a room behind the glass" painted in its windows.
// Its look from outside stays (the peach plaster, the hipped roof, the porch, the awning, the window surrounds and the garden
// balcony of ElewacjaWawer); behind it now stands a real house, in the estate's metres (Brax's: doors 1.2 x 2.6 m):
//  - the walls hollow, 25 cm, every window an opening with a walnut frame and clear glass, an inside window board of
//    marble; the front door opens as you walk up (BraxCityDoor, as every door in the city);
//  - GROUND FLOOR (floor 0.412, ceiling 3.20): the living room (herringbone oak parquet, a media unit with a working 55"
//    BRAXHORN TV, a sofa, a coffee table, a rug, an armchair, a floor lamp), the kitchen along the garden wall (fridge,
//    sink, dishwasher, hob, wall units) and the dining table for four, the hall with a bench and hooks, a WC with a
//    vanity; the oak stair along the south wall beside a built-in oak cupboard, a glass balustrade on its open side;
//  - THE ATTIC (floor 3.42 - the balcony's level - the knee walls 2.23 m, the hipped ceiling up to 4.4 m over the floor):
//    the landing with a family corner (a sofa, a working TV, a chest of drawers), the parents' bedroom (a double bed you
//    lie on, a wardrobe, a TV, a chest), the children's bedroom (a bed, a TV, a chest), the bathroom (a walk-in shower, a
//    WC, a vanity and a live mirror); every door opens on approach;
//  - every surface a Poly Haven photo-scan (the paint beige_wall_001, the parquet herringbone_parquet, the floor boards
//    oak_wood_planks, the tiles long_white_tiles / large_floor_tiles_02, the furniture the catalogue's veneers and fabrics);
//    ceiling lights and lamps (ForceVertex, as all interiors of the region).
// Coordinates: the estate's frame of the house (its front, the porch, to +x; x0..x1 -35.5..-25.5, z 52..66); the part is
// built at the origin and turned and moved onto its hill afterwards (CzescDlaMiasta), everything here goes with it.
// Nothing here was run in Unity (no Unity on the author's machine): MISTRZOWIE_DOM_WAWEROW_WNETRZE in the log.
public static partial class BraxClaudeOsiedle
{
    public const float WawX0 = -35.5f, WawX1 = -25.5f, WawZ0 = 52f, WawZ1 = 66f, WawT = .25f;
    public const float WawXi0 = WawX0 + WawT, WawXi1 = WawX1 - WawT, WawZi0 = WawZ0 + WawT, WawZi1 = WawZ1 - WawT, WawXm = (WawX0 + WawX1) * .5f;
    public const float WawSciana0 = .4f, WawSciana1 = 5.6f;                  // the outer walls (over the plinth) and their top (the eaves)
    public const float WawPodloga = .412f, WawSufit = 3.20f, WawPoddasze = 3.42f, WawKolanowa = 5.65f;
    public const float WawDrzwiH = 2.65f, WawDrzwiSkosH = 2.25f, WawOkladzina = .015f, WawPrzegroda = .06f;
    public const float WawKominX0 = -31.9f, WawKominX1 = -31.2f, WawKominZ0 = 55.2f, WawKominZ1 = 55.9f;   // WawerHouse's chimney
    public const float WawSchodyX0 = -29.6f, WawSchodyZ0 = 53.25f, WawSchodyZ1 = 54.45f, WawStopien = .28f;
    public const int WawStopnie = 16;                                        // 16 treads, 17 risers of 17.7 cm
    public static float WawSchodyX1 => WawSchodyX0 - WawStopnie * WawStopien;   // -34.08: the stair's top, the attic's floor
    public static float WawPodnosek => (WawPoddasze - WawPodloga) / (WawStopnie + 1);
    public static readonly float WawTg = Mathf.Tan(25f * Mathf.Deg2Rad);       // the roof's pitch (WawerHouse: 25 degrees)
    public static int WawPokoje, WawDrzwi, WawOkna, WawSiedziska, WawTelewizory;

    /// <summary>the attic's ceiling over (x, z): the hipped roof's four planes 30 cm under the roof, from the knee walls' top</summary>
    public static float SufitPoddasza(float x, float z)
        => WawKolanowa + WawTg * Mathf.Max(0f, Mathf.Min(Mathf.Min(x - WawXi0, WawXi1 - x), Mathf.Min(z - WawZi0, WawZi1 - z)));

    /// <summary>the house's openings, per wall: (along the wall: middle, width; height: middle, height) - the estate's windows
    /// (WawerHouse, ElewacjaWawer) and the front door (1.2 x 2.6 m on its threshold)</summary>
    public static readonly Vector4[] WawOknaFront = { new Vector4(53.6f, 1.2f, 1.75f, 1.4f), new Vector4(56.2f, 1.2f, 1.75f, 1.4f), new Vector4(58.8f, 1.2f, 1.75f, 1.4f),
        new Vector4(64.6f, 1.5f, 1.75f, 1.4f), new Vector4(55.8f, .8f, 4.95f, .62f), new Vector4(60.0f, .8f, 4.95f, .62f), new Vector4(64.8f, .8f, 4.95f, .62f) };
    public static readonly Vector4 WawDrzwiFront = new Vector4(61.55f, 1.2f, WawSciana0 + 1.3f, 2.6f);
    public static readonly Vector4[] WawOknaTyl = { new Vector4(54.5f, 1.2f, 1.75f, 1.4f), new Vector4(58.8f, 1.2f, 1.75f, 1.4f), new Vector4(63.0f, 1.2f, 1.75f, 1.4f),
        new Vector4(56.0f, .8f, 4.95f, .62f), new Vector4(62.0f, .8f, 4.95f, .62f) };
    public static readonly Vector4[] WawOknaPolnoc = { new Vector4(-32.8f, 1.1f, 1.75f, 1.3f), new Vector4(-28.2f, 1.1f, 1.75f, 1.3f), new Vector4(-30.5f, .8f, 4.95f, .62f) };

    /// <summary>the full parts of a wall a0..a1 x y0..y1 round its openings (x: from, y: to along it; z: from, w: to up)</summary>
    public static List<Vector4> PelneCzesci(float a0, float a1, float y0, float y1, IList<Vector4> otwory)
    {
        var ciecia = new List<float> { a0, a1 };
        foreach (var o in otwory) { ciecia.Add(Mathf.Clamp(o.x, a0, a1)); ciecia.Add(Mathf.Clamp(o.y, a0, a1)); }
        ciecia.Sort();
        var wynik = new List<Vector4>();
        for (int i = 0; i + 1 < ciecia.Count; i++)
        {
            float u0 = ciecia[i], u1 = ciecia[i + 1]; if (u1 - u0 < .005f) continue;
            var nad = new List<Vector4>();
            foreach (var o in otwory) if (o.x <= u0 + .001f && o.y >= u1 - .001f) nad.Add(o);
            nad.Sort((p, q) => p.z.CompareTo(q.z));
            float cur = y0;
            foreach (var o in nad) { if (o.z > cur + .005f) wynik.Add(new Vector4(u0, u1, cur, Mathf.Min(o.z, y1))); cur = Mathf.Max(cur, o.w); }
            if (y1 > cur + .005f) wynik.Add(new Vector4(u0, u1, cur, y1));
        }
        return wynik;
    }

    static List<Vector4> Otwory(IEnumerable<Vector4> okna)
    {
        var l = new List<Vector4>();
        foreach (var o in okna) l.Add(new Vector4(o.x - o.y * .5f, o.x + o.y * .5f, o.z - o.w * .5f, o.z + o.w * .5f));
        return l;
    }

    // Shared dimensions with the glazed balcony doors on the garden facade. This
    // opening must not get the window glass collider or a window sill at floor level.
    static List<Vector4> WawOtworyOgrodu()
    {
        var list = Otwory(WawOknaTyl);
        list.Add(new Vector4(WawBalkonZ0, WawBalkonZ1, WawBalkonY0, WawBalkonY1));
        return list;
    }

    /// <summary>The house's four walls, hollow (25 cm, the outer finish on the estate's geometry, solid), their openings left
    /// open; a collider in every window (the glass), the threshold under the door.</summary>
    static void ScianyWawerow(Material zew)
    {
        var front = Otwory(WawOknaFront); front.AddRange(Otwory(new[] { WawDrzwiFront }));
        foreach (var r in PelneCzesci(WawZ0, WawZ1, WawSciana0, WawSciana1, front)) BoxMinMax(zew, WawX1 - WawT, WawX1, r.z, r.w, r.x, r.y, true);
        foreach (var r in PelneCzesci(WawZ0, WawZ1, WawSciana0, WawSciana1, WawOtworyOgrodu())) BoxMinMax(zew, WawX0, WawX0 + WawT, r.z, r.w, r.x, r.y, true);
        foreach (var r in PelneCzesci(WawXi0, WawXi1, WawSciana0, WawSciana1, Otwory(WawOknaPolnoc))) BoxMinMax(zew, r.x, r.y, r.z, r.w, WawZ1 - WawT, WawZ1, true);
        BoxMinMax(zew, WawXi0, WawXi1, WawSciana0, WawSciana1, WawZ0, WawZ0 + WawT, true);
        foreach (var o in Otwory(WawOknaFront)) Collider(new Vector3(WawX1 - WawT * .5f, (o.z + o.w) * .5f, (o.x + o.y) * .5f), new Vector3(WawT, o.w - o.z, o.y - o.x));
        foreach (var o in Otwory(WawOknaTyl)) Collider(new Vector3(WawX0 + WawT * .5f, (o.z + o.w) * .5f, (o.x + o.y) * .5f), new Vector3(WawT, o.w - o.z, o.y - o.x));
        foreach (var o in Otwory(WawOknaPolnoc)) Collider(new Vector3((o.x + o.y) * .5f, (o.z + o.w) * .5f, WawZ1 - WawT * .5f), new Vector3(o.y - o.x, o.w - o.z, WawT));
        var d = Otwory(new[] { WawDrzwiFront })[0];
        Collider(new Vector3(WawX1 - WawT * .5f, WawSciana0 * .5f, (d.x + d.y) * .5f), new Vector3(WawT, WawSciana0, d.y - d.x));   // the threshold
        WawOkna = WawOknaFront.Length + WawOknaTyl.Length + WawOknaPolnoc.Length;
    }

    // ================================================================ the inside (W kit, city materials, the catalogue)
    static Material wCegla, wSciana, wSufit, wParkiet, wDeski, wPlytkiP, wPlytkiS, wDab, wOrzech, wMarmur, wSzklo, wCzern, wChrom, wLed;
    static BraxChampionsMeshBatch wKat, wDet;
    static BraxKatalog.Ctx wCtx;
    static Material Wewn(Material m, float a) { BraxChampionsInteriorLight.Apply(m, a); return m; }

    static void WMaterialy()
    {
        var F = BraxChampionsFoundation.InteriorPaintSlug;
        wSciana = Wewn(BraxChampionsFoundation.Fotoskan("wawer_sciany_wnetrza", F, 2f, new Color(.93f, .91f, .87f), BraxChampionsFoundation.MeanBeigeWall), BraxChampionsInteriorLight.Walls);
        wSufit = Wewn(BraxChampionsFoundation.Fotoskan("wawer_sufit", F, 2f, new Color(.95f, .95f, .93f), BraxChampionsFoundation.MeanBeigeWall), BraxChampionsInteriorLight.Ceilings);
        wParkiet = Wewn(BraxChampionsFoundation.SourceMaterial("wawer_parkiet_jodelka", "herringbone_parquet", 1.8f, new Color(1f, .96f, .92f)), .85f);
        wDeski = Wewn(BraxChampionsFoundation.SourceMaterial("wawer_podloga_dab", "oak_wood_planks", 2.2f, new Color(1f, .94f, .86f)), .85f);
        wPlytkiP = Wewn(BraxChampionsFoundation.Fotoskan("wawer_lazienka_posadzka", "large_floor_tiles_02", 3f, new Color(.80f, .79f, .76f), BraxChampionsFoundation.MeanLargeFloorTiles02), .85f);
        wCegla = Wewn(BraxChampionsFoundation.SourceMaterial("wawer_komin_cegla_wnetrze", "medieval_red_brick", 1.6f, Color.white), .85f);
        wPlytkiS = Wewn(BraxChampionsFoundation.Fotoskan("wawer_lazienka_sciany", "long_white_tiles", .9f, new Color(.94f, .93f, .90f), BraxChampionsFoundation.MeanLongWhiteTiles), .9f);
        BraxKatalog.Materials(); BraxKatalog.HomeMaterials();
        wDab = BraxKatalog.Oak; wOrzech = BraxKatalog.Walnut; wMarmur = BraxKatalog.Stone; wSzklo = BraxKatalog.Glass;
        wCzern = BraxKatalog.BlackMatt; wChrom = BraxKatalog.Chrome; wLed = BraxKatalog.Led;
    }

    static void WnetrzeWawerow()
    {
        var wn = Group("Dom rodziny Wawerów / wnętrze");
        W.Start(wn); W.Wnetrze = true;
        WMaterialy();
        wKat = new BraxChampionsMeshBatch(); wDet = new BraxChampionsMeshBatch();
        wCtx = new BraxKatalog.Ctx { m = wKat, root = wn, cols = wn, unit = 1f, water = null, inst = wn, seat = (p, f, l) => { W.Siedzisko(p, f, l, BraxKatalog.Lezy(l)); WawSiedziska++; } };
        WawPokoje = WawDrzwi = WawSiedziska = WawTelewizory = 0;
        int kol0 = W.Kolizje;
        Okladziny();
        Stropy();
        Schody();
        Przegrody();
        WawDrzwi++;   // Glazed balcony pair. Keep IDs 1–6 stable for the existing interior doors.
        Parter();
        Poddasze();
        SwiatlaWawerow();
        W.Zapisz("mistrzowie_dom_wawerow");
        wKat.Build(wn, "DOM WAWERÓW | meble (katalog BRAXHORN HOME)", BraxChampionsDomWawerow.Meshes, false, 1f);
        wDet.Build(wn, "DOM WAWERÓW | detale", BraxChampionsDomWawerow.Meshes, false, 1f);
        rep.notes.Add("dom Wawerów: wnętrze - " + WawPokoje + " pomieszczeń, " + WawDrzwi + " drzwi, " + WawOkna + " okien, " + WawSiedziska + " miejsc do siedzenia i leżenia, "
                      + WawTelewizory + " telewizorów, " + (W.Kolizje - kol0) + " kolizji");
        Debug.Log("MISTRZOWIE_DOM_WAWEROW_WNETRZE rooms=" + WawPokoje + " doors=" + WawDrzwi + " windows=" + WawOkna + " seats=" + WawSiedziska + " tvs=" + WawTelewizory
                  + " stair=" + (WawStopnie + 1) + "x" + WawPodnosek.ToString("F3") + " floors " + WawPodloga + "/" + WawPoddasze);
    }

    // ---------------------------------------------------------------- the inner faces of the outer walls
    /// <summary>paint 15 mm on the walls' inner faces, storey by storey round the openings; the reveals painted to the frame,
    /// a marble window board under every window, walnut round the front door</summary>
    static void Okladziny()
    {
        const float L = WawOkladzina;
        void Pasy(bool alongX, float lico, float kier, float a0, float a1, IList<Vector4> otwory)
        {
            foreach (var (y0, y1) in new[] { (WawPodloga, WawSufit), (WawPoddasze, WawKolanowa) })
                foreach (var r in PelneCzesci(a0, a1, y0, y1, otwory))
                {
                    float p0 = lico, p1 = lico + kier * L;
                    if (alongX) W.MM(wSciana, r.x, r.y, r.z, r.w, Mathf.Min(p0, p1), Mathf.Max(p0, p1));
                    else W.MM(wSciana, Mathf.Min(p0, p1), Mathf.Max(p0, p1), r.z, r.w, r.x, r.y);
                }
            foreach (var o in otwory)
            {
                if (o.z < WawPodloga + .05f || Mathf.Abs(o.z - WawBalkonY0) < .001f) continue;                                  // the door: walnut, below
                // the reveals from the inner face out to the frame (10 cm under the outer face)
                float g0 = lico - kier * (WawT - .1f), g1 = lico;
                float q0 = Mathf.Min(g0, g1), q1 = Mathf.Max(g0, g1);
                if (alongX)
                {
                    W.MM(wSciana, o.x, o.x + .012f, o.z, o.w, q0, q1); W.MM(wSciana, o.y - .012f, o.y, o.z, o.w, q0, q1);
                    W.MM(wSciana, o.x, o.y, o.w - .012f, o.w, q0, q1);
                    W.MM(wMarmur, o.x - .04f, o.y + .04f, o.z - .025f, o.z, Mathf.Min(q0, lico + kier * .04f), Mathf.Max(q1, lico + kier * .04f));
                }
                else
                {
                    W.MM(wSciana, q0, q1, o.z, o.w, o.x, o.x + .012f); W.MM(wSciana, q0, q1, o.z, o.w, o.y - .012f, o.y);
                    W.MM(wSciana, q0, q1, o.w - .012f, o.w, o.x, o.y);
                    W.MM(wMarmur, Mathf.Min(q0, lico + kier * .04f), Mathf.Max(q1, lico + kier * .04f), o.z - .025f, o.z, o.x - .04f, o.y + .04f);
                }
            }
        }
        var front = Otwory(WawOknaFront); var drzwi = Otwory(new[] { WawDrzwiFront })[0]; front.Add(drzwi);
        Pasy(false, WawXi1, -1f, WawZi0, WawZi1, front);
        Pasy(false, WawXi0, 1f, WawZi0, WawZi1, WawOtworyOgrodu());
        // Thin interior returns start at the mid-plane. A flat sill joins the balcony at floor level.
        float bx = WawX0 + WawT * .5f, bz0 = WawBalkonZ0, bz1 = WawBalkonZ1, by = WawBalkonY1;
        W.MM(wOrzech, bx, WawXi0, WawBalkonY0, by, bz0, bz0 + .012f);
        W.MM(wOrzech, bx, WawXi0, WawBalkonY0, by, bz1 - .012f, bz1);
        W.MM(wOrzech, bx, WawXi0, by - .012f, by, bz0 + .012f, bz1 - .012f);
        W.MM(wOrzech, WawXi0, WawXi0 + .02f, WawBalkonY0, by + .06f, bz0 - .06f, bz0);
        W.MM(wOrzech, WawXi0, WawXi0 + .02f, WawBalkonY0, by + .06f, bz1, bz1 + .06f);
        W.MM(wOrzech, WawXi0, WawXi0 + .02f, by, by + .06f, bz0, bz1);
        Pasy(true, WawZi1, -1f, WawXi0, WawXi1, Otwory(WawOknaPolnoc));
        Pasy(true, WawZi0, 1f, WawXi0, WawXi1, new Vector4[0]);
        // the front door: its walnut lining through the wall's inner half and an architrave 7 cm on the inside face
        float top = drzwi.w;
        W.MM(wOrzech, WawXi1, WawX1 - WawT * .5f, WawSciana0, top, drzwi.x, drzwi.x + .015f); W.MM(wOrzech, WawXi1, WawX1 - WawT * .5f, WawSciana0, top, drzwi.y - .015f, drzwi.y);
        W.MM(wOrzech, WawXi1, WawX1 - WawT * .5f, top - .015f, top, drzwi.x, drzwi.y);
        W.MM(wOrzech, WawXi1 - .02f, WawXi1, WawSciana0, top + .07f, drzwi.x - .07f, drzwi.x); W.MM(wOrzech, WawXi1 - .02f, WawXi1, WawSciana0, top + .07f, drzwi.y, drzwi.y + .07f);
        W.MM(wOrzech, WawXi1 - .02f, WawXi1, top, top + .07f, drzwi.x, drzwi.y);
        WawDrzwi++;
        BraxChampionsInteriorDoor.Single("DOM_WAWEROW_DRZWI_WEJSCIOWE", "DOM WAWERÓW | drzwi wejściowe (orzech)", false, WawX1 - WawT * .5f, drzwi.x, drzwi.y, WawSciana0, 2.6f, wOrzech, wChrom, .06f);
    }

    // ---------------------------------------------------------------- floors, the ceiling slab, the attic's ceiling
    static void Stropy()
    {
        float sx0 = WawSchodyX1, sx1 = WawSchodyX0, sz0 = WawSchodyZ0, sz1 = WawSchodyZ1;
        // the ground floor: parquet over the plinth's top, its collider
        W.MM(wParkiet, WawXi0, WawXi1, WawSciana0, WawPodloga, WawZi0, WawZi1);
        W.KolizjaMM(WawXi0, WawXi1, 0f, WawPodloga, WawZi0, WawZi1);
        // the slab 3.20-3.40 (its underside the ground floor's ceiling) with the stair's opening, the attic's boards on it
        void Plyta(Material m, float y0, float y1, bool kol)
        {
            W.MM(m, WawXi0, WawXi1, y0, y1, WawZi0, sz0, kol); W.MM(m, WawXi0, WawXi1, y0, y1, sz1, WawZi1, kol);
            W.MM(m, WawXi0, sx0, y0, y1, sz0, sz1, kol); W.MM(m, sx1, WawXi1, y0, y1, sz0, sz1, kol);
        }
        Plyta(wSufit, WawSufit, WawPoddasze - .02f, true);
        Plyta(wDeski, WawPoddasze - .02f, WawPoddasze, true);  // match the landing to the last rise
        // the attic's ceiling: the hipped roof's four planes from the knee walls' top to the ridge (seen from below)
        float hw = (WawXi1 - WawXi0) * .5f, yr = WawKolanowa + hw * WawTg;
        Vector3 A = new Vector3(WawXi0, WawKolanowa, WawZi0), B = new Vector3(WawXi1, WawKolanowa, WawZi0), C = new Vector3(WawXi1, WawKolanowa, WawZi1), D = new Vector3(WawXi0, WawKolanowa, WawZi1);
        Vector3 R0 = new Vector3(WawXm, yr, WawZi0 + hw), R1 = new Vector3(WawXm, yr, WawZi1 - hw);
        QuadN(wSufit, B, C, R1, R0, new Vector3(-1f, -1f, 0f));     // the front's plane
        QuadN(wSufit, A, D, R1, R0, new Vector3(1f, -1f, 0f));      // the garden's plane
        QuadN(wSufit, A, B, R0, R0, new Vector3(0f, -1f, 1f));      // the south hip
        QuadN(wSufit, D, C, R1, R1, new Vector3(0f, -1f, -1f));     // the north hip
        // Six inward-facing triangles, coincident with the four ceiling planes.
        // An upright box here would lower the middle of the loft or leave the eaves unguarded.
        var shell = new GameObject("DOM WAWERÓW | kolizja skosów");
        shell.transform.SetParent(W.Grupa, false);
        var mesh = new Mesh { name = "Wawer | sufit poddasza" };
        mesh.vertices = new[] { A, B, C, D, R0, R1 };
        mesh.triangles = new[] { 1,2,5, 1,5,4, 0,5,3, 0,4,5, 0,1,4, 3,5,2 };
        mesh.RecalculateBounds();
        BraxZapisAssetu.Utworz(mesh, BraxZapisAssetu.Wolna(BraxChampionsDomWawerow.Meshes + "/sufit_skosy.asset"));
        shell.AddComponent<MeshCollider>().sharedMesh = mesh;
        W.Kolizje++;
        // an oak ridge beam under the ridge
        W.MM(wDab, WawXm - .09f, WawXm + .09f, yr - .2f, yr, WawZi0 + hw, WawZi1 - hw);
        // the chimney (WawerHouse: x -31.9..-31.2, z 55.2..55.9 over the roof) comes down through the attic as a brick stack
        // to its floor, a centimetre wider than the part over the roof (whose foot is in the roof's thickness)
        float kx0 = WawKominX0 - .01f, kx1 = WawKominX1 + .01f, kz0 = WawKominZ0 - .01f, kz1 = WawKominZ1 + .01f;
        float ktop = Mathf.Max(Mathf.Max(SufitPoddasza(kx0, kz0), SufitPoddasza(kx1, kz0)), Mathf.Max(SufitPoddasza(kx0, kz1), SufitPoddasza(kx1, kz1))) + .02f;
        W.MM(wCegla, kx0, kx1, WawPoddasze, ktop, kz0, kz1, true);
    }

    /// <summary>a quad (a, b, c, d round its edge) facing n (the order is turned if it faces away)</summary>
    static void QuadN(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
    {
        var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-8f) nn = Vector3.Cross(c - a, d - a);
        if (Vector3.Dot(nn, n) >= 0f) W.Quad(m, a, b, c, d);
        else if (c == d) W.Quad(m, c, b, a, a); // first triangle must carry a non-zero normal on the hip
        else W.Quad(m, d, c, b, a);
    }

    // ---------------------------------------------------------------- the stair, the cupboard beside it, the balustrades
    static void Schody()
    {
        float r = WawPodnosek, z0 = WawSchodyZ0, z1 = WawSchodyZ1, zm = (z0 + z1) * .5f;
        for (int i = 0; i < WawStopnie; i++)
        {
            float xb = WawSchodyX0 - i * WawStopien, xa = xb - WawStopien, top = WawPodloga + (i + 1) * r;
            W.MM(wSciana, xa, xb, WawPodloga, top - .035f, z0, z1);                  // the stair's masonry, painted
            W.MM(wDab, xa, xb + .025f, top - .035f, top, z0, z1 + .02f);              // the oak tread, its nosing 2.5 cm
        }
        // End the supporting plane flush with both floors. The general-purpose
        // ramp continues beyond the last step and raises the landing at the turn.
        var hi = new Vector3(WawSchodyX1, WawPoddasze, zm);
        var low = new Vector3(WawSchodyX0, WawPodloga, zm);
        var ramp = Quaternion.LookRotation(low - hi, Vector3.up);
        W.Kolizja((hi + low) * .5f - (ramp * Vector3.up) * .06f,
            new Vector3(z1 - z0, .12f, Vector3.Distance(hi, low)), ramp);
        // the built-in cupboard between the stair and the south wall: oak doors floor to ceiling, black pulls
        float cx0 = WawSchodyX1, cx1 = WawSchodyX0, cz0 = WawZi0 + WawOkladzina, cz1 = z0;
        W.MM(wDab, cx0, cx1, WawPodloga, WawSufit, cz0, cz1, true);
        int n = Mathf.RoundToInt((cx1 - cx0) / .6f); float dw = (cx1 - cx0) / n;
        for (int k = 1; k < n; k++) W.MM(wCzern, cx0 + k * dw - .003f, cx0 + k * dw + .003f, WawPodloga + .05f, WawSufit - .05f, cz1, cz1 + .004f);
        for (int k = 0; k < n; k++) W.MM(wCzern, cx0 + (k + .5f) * dw + (k % 2 == 0 ? .26f : -.26f) - .01f, cx0 + (k + .5f) * dw + (k % 2 == 0 ? .26f : -.26f) + .01f, 1.2f, 1.7f, cz1 + .004f, cz1 + .03f);
        // the stair's open side (to the living room): glass on the pitch, an oak handrail, a collider 2.1 m (Brax jumps 1.1 m)
        float run = WawSchodyX0 - WawSchodyX1, rise = WawPoddasze - WawPodloga, ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(run * run + rise * rise);
        var q = Quaternion.Euler(0f, 0f, -ang);
        float sz = z1 + .035f;
        var srodek = new Vector3((WawSchodyX0 + WawSchodyX1) * .5f, WawPodloga + rise * .5f, sz);
        // Plumb ends on the inclined glass keep its corners off the landing.
        var a = new Vector3(WawSchodyX0, WawPodloga + .05f, sz - .008f);
        var b = new Vector3(WawSchodyX1, WawPoddasze + .05f, sz - .008f);
        var u = Vector3.up;
        var v = Vector3.forward * .016f;
        QuadN(wSzklo, a, b, b + u, a + u, Vector3.back);
        QuadN(wSzklo, a + v, b + v, b + u + v, a + u + v, Vector3.forward);
        QuadN(wSzklo, a, a + u, a + u + v, a + v, Vector3.right);
        QuadN(wSzklo, b, b + u, b + u + v, b + v, Vector3.left);
        QuadN(wSzklo, a, b, b + v, a + v, Vector3.down);
        QuadN(wSzklo, a + u, b + u, b + u + v, a + u + v, Vector3.up);
        W.OBox(wDab, srodek + Vector3.up * 1.08f, new Vector3(len, .05f, .06f), q);
        // Vertical strips keep the 2.1 m guard above each tread. Rotating a single
        // tall box with the handrail pushed its lower corner 58.5 cm into the landing.
        for (int i = 0; i < WawStopnie; i++)
        {
            float xb = WawSchodyX0 - i * WawStopien;
            float yb = WawPodloga + i * rise / WawStopnie;
            W.KolizjaMM(xb - WawStopien, xb, yb, yb + rise / WawStopnie + 2.1f, z1 - .03f, z1 + .07f);
        }
        // the opening on the attic: glass round it (its top end open: the way up), oak handrail
        float y = WawPoddasze;
        void Barierka(float ax0, float ax1, float az0, float az1)
        {
            W.MM(wSzklo, ax0, ax1, y + .02f, y + 1.0f, az0, az1);
            W.MM(wDab, ax0 - .02f, ax1 + .02f, y + 1.0f, y + 1.05f, az0 - .02f, az1 + .02f);
            W.KolizjaMM(ax0, ax1, y, y + 2.1f, az0 - .04f, az1 + .04f);
        }
        Barierka(WawSchodyX1, WawSchodyX0, z0 - .008f, z0 + .008f);
        Barierka(WawSchodyX1, WawSchodyX0, z1 - .008f, z1 + .008f);
        Barierka(WawSchodyX0 - .008f, WawSchodyX0 + .008f, z0, z1);
    }

    // ---------------------------------------------------------------- the partitions and the inner doors
    const float WawP1Z = 63.6f, WawP2X = -29.3f, WawAZ = 59.3f, WawBX = -29.9f, WawCZ = 62.6f;

    /// <summary>a partition 12 cm along x at z (alongX) or along z at x, from a0 to a1, doors (d0, d1) fitted under the roof; on the
    /// ground floor up to the ceiling, in the attic up to its hipped ceiling (both faces follow it, piece by piece)</summary>
    static void Przegroda(bool alongX, float plane, float a0, float a1, bool poddasze, params Vector2[] drzwi)
    {
        float t = WawPrzegroda, y0 = poddasze ? WawPoddasze : WawPodloga;
        float Gora(float u) => poddasze ? SufitPoddasza(alongX ? u : plane, alongX ? plane : u) : WawSufit;
        var ciecia = new List<float> { a0, a1 };
        // Use the same height for the opening, architrave and leaf. Check both outer
        // edges of the trim and allow 3 cm clearance under the pitched roof.
        float Swiatlo(Vector2 d) => Mathf.Min(Gora(d.x - .07f), Gora(d.y + .07f)) >= y0 + WawDrzwiH + .10f
            ? WawDrzwiH : WawDrzwiSkosH;
        foreach (var d in drzwi) { ciecia.Add(d.x); ciecia.Add(d.y); }
        if (poddasze)
        {
            float c = alongX ? WawZi0 : WawXi0, e = alongX ? WawZi1 : WawXi1, lo = alongX ? WawXi0 : WawZi0, hi = alongX ? WawXi1 : WawZi1;
            foreach (float k in new[] { (lo + hi) * .5f, lo + (plane - c), lo + (e - plane), hi - (plane - c), hi - (e - plane) }) if (k > a0 && k < a1) ciecia.Add(k);
        }
        ciecia.Sort();
        Vector3 P(float u, float yy, float s) => alongX ? new Vector3(u, yy, plane + s) : new Vector3(plane + s, yy, u);
        for (int i = 0; i + 1 < ciecia.Count; i++)
        {
            float u0 = ciecia[i], u1 = ciecia[i + 1]; if (u1 - u0 < .005f) continue;
            float dol = y0;
            foreach (var d in drzwi)
                if (u0 >= d.x - .001f && u1 <= d.y + .001f) dol = y0 + Swiatlo(d);
            bool otwor = dol > y0;
            float g0 = Gora(u0), g1 = Gora(u1);
            if (g0 <= dol + .005f && g1 <= dol + .005f) continue;
            foreach (float s in new[] { -t, t })
            {
                var n = alongX ? new Vector3(0f, 0f, Mathf.Sign(s)) : new Vector3(Mathf.Sign(s), 0f, 0f);
                QuadN(wSciana, P(u0, dol, s), P(u0, g0, s), P(u1, g1, s), P(u1, dol, s), n);
            }
            var up = Vector3.up; var nn = alongX ? Vector3.forward : Vector3.right;
            QuadN(wSciana, P(u0, g0, -t), P(u0, g0, t), P(u1, g1, t), P(u1, g1, -t), up);                 // the top edge
            if (otwor) QuadN(wSciana, P(u0, dol, -t), P(u0, dol, t), P(u1, dol, t), P(u1, dol, -t), -up);  // the lintel's underside
            // Include the lintel above an open leaf and the solid wall above eye level.
            float top = Mathf.Min(g0, g1);
            if (top > dol + .02f)
            {
                if (alongX) W.KolizjaMM(u0, u1, dol, top, plane - t, plane + t); else W.KolizjaMM(plane - t, plane + t, dol, top, u0, u1);
            }
        }
        // the ends and the doors' reveals
        foreach (float u in new[] { a0, a1 })
        {
            float g = Gora(u), s = u == a0 ? -1f : 1f;
            QuadN(wSciana, P(u, y0, -t), P(u, g, -t), P(u, g, t), P(u, y0, t), alongX ? new Vector3(s, 0f, 0f) : new Vector3(0f, 0f, s));
        }
        foreach (var d in drzwi)
        {
            Futryna(alongX, plane, d.x, d.y, y0, Swiatlo(d));
            WawDrzwi++;
            BraxChampionsInteriorDoor.Single("DOM_WAWEROW_DRZWI_" + WawDrzwi, "DOM WAWERÓW | drzwi " + WawDrzwi + " (dąb)", alongX, plane, d.x, d.y, y0, Swiatlo(d), wDab, wChrom, .045f);
        }
    }

    /// <summary>a door's frame in a partition: the lining of its reveal (walnut, the partition's depth) and architraves 7 cm on
    /// both faces</summary>
    static void Futryna(bool alongX, float plane, float a0, float a1, float y0, float h)
    {
        float t = WawPrzegroda, top = y0 + h;
        void F(float u0, float u1, float yy0, float yy1, float n0, float n1)
        {
            if (alongX) W.MM(wOrzech, u0, u1, yy0, yy1, plane + n0, plane + n1); else W.MM(wOrzech, plane + n0, plane + n1, yy0, yy1, u0, u1);
        }
        F(a0, a0 + .012f, y0, top, -t, t); F(a1 - .012f, a1, y0, top, -t, t); F(a0, a1, top - .012f, top, -t, t);
        foreach (float s in new[] { -1f, 1f })
        {
            float n0 = s * (t - .005f), n1 = s * (t + .018f); float a = Mathf.Min(n0, n1), b = Mathf.Max(n0, n1);
            F(a0 - .07f, a0 + .005f, y0, top + .07f, a, b); F(a1 - .005f, a1 + .07f, y0, top + .07f, a, b); F(a0 + .005f, a1 - .005f, top - .005f, top + .07f, a, b);
        }
    }

    static void Przegrody()
    {
        // the ground floor's WC: along z 63.6 from the stair's side to the front wall (its door from the hall), along x -29.3
        Przegroda(true, WawP1Z, WawP2X - WawPrzegroda, WawXi1, false, new Vector2(-28.6f, -27.4f));
        Przegroda(false, WawP2X, WawP1Z + WawPrzegroda, WawZi1, false);
        // the attic: A across the house (the landing | the bedrooms), B (the parents | the bathroom and the children), C (the
        // children | the bathroom); every door and its architrave under the hipped ceiling (SufitPoddasza over the architrave with its own clearance)
        Przegroda(true, WawAZ, WawXi0, WawXi1, true, new Vector2(-34.0f, -32.8f), new Vector2(-27.47f, -26.27f));
        Przegroda(false, WawBX, WawAZ + WawPrzegroda, WawZi1, true, new Vector2(62.9f, 64.1f));
        Przegroda(true, WawCZ, WawBX + WawPrzegroda, WawXi1, true, new Vector2(-27.47f, -26.27f));
    }

    // ---------------------------------------------------------------- a Poly Haven model of the city (real size)
    static GameObject ModelMiasta(string path, string label, Vector3 at, float yaw)
    {
        string full = "Assets/Source/Mistrzowie/" + path;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(full);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI DOM_WAWEROW_MODEL " + full); return null; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return null;
        go.name = "DOM WAWERÓW | " + label + " | Poly Haven CC0";
        go.transform.SetParent(W.Grupa, false);
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
        go.transform.localPosition = at;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z); }
        return go;
    }
    static void Fotel(Vector3 at, float yaw, string label)
    {
        if (!ModelMiasta("ArenaLobby/modern_arm_chair_01/modern_arm_chair_01_2k.gltf", label, at, yaw)) return;
        var f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        W.Siedzisko(at + Vector3.up * .45f, f, "FOTEL"); WawSiedziska++;
        W.Kolizja(at + Vector3.up * .3f, new Vector3(.75f, .6f, .75f), Quaternion.identity);
    }
    static void Obraz(int i, Vector3 c, Vector3 n, float w, float h)
    {
        var r = Vector3.Cross(n, Vector3.up).normalized; var u = Vector3.up;
        var sz = new Vector3(Mathf.Abs(r.x) * (w + .08f) + Mathf.Abs(n.x) * .03f, h + .08f, Mathf.Abs(r.z) * (w + .08f) + Mathf.Abs(n.z) * .03f);
        W.Box(wOrzech, c + n * .015f, sz);
        var foto = BraxKatalog.Photo(i); if (!foto) return;
        var p = c + n * .032f; var rr = r * (w * .5f); var uu = u * (h * .5f);
        W.QuadUV(foto, p - rr - uu, p - rr + uu, p + rr + uu, p + rr - uu, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
    }
    static void Tv(Vector3 wall, Vector3 f, float cale, int obraz, string label)
    {
        BraxKatalog.Tv(wCtx, wall, f, cale, obraz, false, "DOM WAWERÓW " + label); WawTelewizory++;
    }

    // BraxKatalog.Place instances the mesh only. Chair and nightstand bodies are
    // part of a larger template, so they need separate local collision volumes here.
    static void WawSzafkiNocne(Vector3 nogi, Vector3 kierunek, float szerokosc)
    {
        var bok = Vector3.Cross(Vector3.up, kierunek);
        foreach (int znak in new[] { -1, 1 })
        {
            var p = nogi - kierunek * 1.80f + bok * (znak * (.5f * szerokosc + .45f));
            W.Kolizja(p + Vector3.up * .28f, new Vector3(.5f, .56f, .4f), Quaternion.LookRotation(kierunek));
        }
    }

    // ---------------------------------------------------------------- the ground floor
    static void Parter()
    {
        float y = WawPodloga + .012f, x0 = WawXi0 + WawOkladzina, x1 = WawXi1 - WawOkladzina, z1 = WawZi1 - WawOkladzina;
        // ---- the living room: the media unit with its 55" TV on the garden wall, the sofa facing it, the table, a rug, an
        // armchair, a floor lamp, a print
        WawPokoje++;
        BraxKatalog.MediaUnit(wCtx, new Vector3(x0 + .43f, WawPodloga, 56.65f), Vector3.right, 1.8f, wOrzech, 55f, 1, "DOM WAWERÓW salon szafka RTV"); WawTelewizory++;
        BraxKatalog.Rug(wCtx, new Vector3(-32.4f, WawPodloga, 56.65f), Vector3.forward, 3.0f, 3.4f, true);
        BraxKatalog.Sofa(wCtx, new Vector3(-31.6f, y, 56.65f), Vector3.left, 2.4f, 0, "sofa");
        BraxKatalog.CoffeeTable(wCtx, new Vector3(-33.00f, y, 56.65f), Vector3.left, 1.1f, .6f);
        Fotel(new Vector3(-33.3f, y, 58.6f), 220f, "fotel w salonie");
        BraxKatalog.FloorLamp(wCtx, new Vector3(-31.1f, WawPodloga, 58.3f));
        ModelMiasta("ArenaLobby/potted_plant_02/potted_plant_02_1k.gltf", "roślina", new Vector3(x0 + .45f, WawPodloga, 55.3f), 30f);
        // ---- the kitchen along the garden wall between its windows (58.8 / 63.0) and the dining table for four
        WawPokoje++;
        BraxKatalog.Kitchen(wCtx, new Vector3(x0, WawPodloga, 59.55f), Vector3.forward, Vector3.right, new[] { "lodowka", "zlew", "zmywarka", "plyta" }, wDab, wCzern, wMarmur, "DOM WAWERÓW kuchnia", true);
        BraxKatalog.DiningSet(wCtx, new Vector3(-32.4f, y, 62.55f), Vector3.back, "krzesło");
        foreach (float xx in new[] { -32.82f, -31.98f })
            foreach (float zz in new[] { 62.15f, 63.85f })
                W.Kolizja(new Vector3(xx, y + .465f, zz), new Vector3(.47f, .93f, .50f), Quaternion.identity);
        Obraz(3, new Vector3(-34.4f, WawPodloga + 1.65f, z1), Vector3.back, 1.0f, .7f);
        Lampa(new Vector3(-32.4f, WawSufit, 63.0f), .9f, "nad stołem");
        // ---- the hall: a walnut bench under four hooks by the WC's wall
        float hz = WawP1Z - WawPrzegroda;
        W.MM(wOrzech, -27.2f, -26.0f, WawPodloga + .40f, WawPodloga + .45f, hz - .42f, hz);
        foreach (float x in new[] { -27.15f, -26.05f }) W.MM(wCzern, x - .02f, x + .02f, WawPodloga, WawPodloga + .40f, hz - .40f, hz - .02f);
        W.KolizjaMM(-27.2f, -26.0f, WawPodloga, WawPodloga + .45f, hz - .42f, hz);
        W.Siedzisko(new Vector3(-26.6f, WawPodloga + .45f, hz - .21f), Vector3.back, "ŁAWKA"); WawSiedziska++;
        for (int i = 0; i < 4; i++) W.Rura(wChrom, new Vector3(-27.05f + i * .3f, WawPodloga + 1.75f, hz), new Vector3(-27.05f + i * .3f, WawPodloga + 1.78f, hz - .08f), .01f, 8);
        // ---- the WC: tiles on its floor and walls, the pan, a vanity
        WawPokoje++;
        W.MM(wPlytkiP, WawP2X + WawPrzegroda, x1, WawPodloga, WawPodloga + .004f, WawP1Z + WawPrzegroda, z1);
        Plytki(true, WawP1Z + WawPrzegroda, 1f, WawP2X + WawPrzegroda, x1, WawPodloga, new Vector2(-28.6f, -27.4f));
        Plytki(false, WawP2X + WawPrzegroda, 1f, WawP1Z + WawPrzegroda, z1, WawPodloga);
        BraxKatalog.WcPan(wCtx, new Vector3(WawP2X + WawPrzegroda + .008f, WawPodloga, 64.9f), Vector3.right);
        W.KolizjaMM(-26.81f, -26.19f, WawPodloga + .40f, WawPodloga + .84f, WawP1Z + WawPrzegroda + .016f, WawP1Z + WawPrzegroda + .526f);
        BraxKatalog.Place(wCtx, "umywalka 0.6 dąb", cc => BraxKatalog.Vanity(cc, Vector3.zero, Vector3.forward, .6f, wDab, "umywalka"), new Vector3(-26.5f, WawPodloga, WawP1Z + WawPrzegroda + .016f), Vector3.forward, null);
    }

    /// <summary>white tiles 8 mm on a wall's face up to 2.2 m over the floor (round a door)</summary>
    static void Plytki(bool alongX, float lico, float kier, float a0, float a1, float y0, params Vector2[] drzwi)
    {
        var otw = new List<Vector4>(); foreach (var d in drzwi) otw.Add(new Vector4(d.x - .075f, d.y + .075f, y0 - 1f, y0 + WawDrzwiH + .08f));
        foreach (var r in PelneCzesci(a0, a1, y0, y0 + 2.2f, otw))
        {
            float p0 = lico, p1 = lico + kier * .008f;
            if (alongX) W.MM(wPlytkiS, r.x, r.y, r.z, r.w, Mathf.Min(p0, p1), Mathf.Max(p0, p1));
            else W.MM(wPlytkiS, Mathf.Min(p0, p1), Mathf.Max(p0, p1), r.z, r.w, r.x, r.y);
        }
    }

    // ---------------------------------------------------------------- the attic
    static void Poddasze()
    {
        float y = WawPoddasze, yk = y + .012f, x1 = WawXi1 - WawOkladzina, z1 = WawZi1 - WawOkladzina, t = WawPrzegroda;
        // ---- the landing and the family corner: a sofa facing the TV on partition A, a table, a rug, an armchair, a chest
        WawPokoje++;
        BraxKatalog.Rug(wCtx, new Vector3(-31.0f, y, 57.5f), Vector3.forward, 3.0f, 2.6f, false);
        BraxKatalog.Sofa(wCtx, new Vector3(-31.0f, yk, 57.14f), Vector3.forward, 2.4f, 1, "sofa");             // its back clear of the chimney
        BraxKatalog.CoffeeTable(wCtx, new Vector3(-31.0f, yk, 58.37f), Vector3.forward, 1.1f, .44f);
        Tv(new Vector3(-31.0f, y + 1.35f, WawAZ - t), Vector3.back, 55f, 2, "poddasze TV");
        Fotel(new Vector3(-33.4f, yk, 57.0f), 90f, "fotel na poddaszu");
        BraxKatalog.Dresser(wCtx, new Vector3(x1 - .47f, y, 56.7f), Vector3.left, 1.2f, 3, 2, wOrzech, null, true, .82f, true, "komoda");
        BraxKatalog.FloorLamp(wCtx, new Vector3(-33.2f, y, 55.6f));
        // ---- the parents' bedroom: the bed's head to the garden wall under its window, a wardrobe, a TV on B, a chest
        WawPokoje++;
        BraxKatalog.Rug(wCtx, new Vector3(-33.6f, y, 62.0f), Vector3.forward, 2.6f, 3.2f, true);
        BraxKatalog.Bed(wCtx, new Vector3(-33.05f, yk, 62.0f), Vector3.right, 1.8f, "łóżko");
        WawSzafkiNocne(new Vector3(-33.05f, yk, 62.0f), Vector3.right, 1.8f);
        BraxKatalog.Wardrobe(wCtx, new Vector3(-31.7f, y, WawAZ + t + .6f), Vector3.forward, 1.8f, wDab, wOrzech, 2.2f, "szafa");
        Tv(new Vector3(WawBX - t, y + 1.3f, 62.0f), Vector3.left, 50f, 3, "sypialnia TV");
        BraxKatalog.Dresser(wCtx, new Vector3(-32.5f, y, z1 - .47f), Vector3.back, 1.6f, 3, 2, wOrzech, null, true, .82f, true, "komoda");
        Fotel(new Vector3(-31.2f, yk, 64.9f), 230f, "fotel w sypialni");
        // ---- children's bedroom. Leave one continuous corridor along the window
        // side. The headboard and framed print share the solid wall, clear of both door swings.
        WawPokoje++;
        BraxKatalog.Rug(wCtx, new Vector3(-28.50f, y, 60.95f), Vector3.forward, 2.4f, 2.4f, false);
        BraxKatalog.Bed(wCtx, new Vector3(-27.63f, yk, 60.95f), Vector3.right, 1.6f, "łóżko");
        WawSzafkiNocne(new Vector3(-27.63f, yk, 60.95f), Vector3.right, 1.6f);
        Tv(new Vector3(x1, y + 1.3f, 61.10f), Vector3.left, 43f, 0, "pokój dzieci TV");
        BraxKatalog.Dresser(wCtx, new Vector3(x1 - .47f, y, 60.95f), Vector3.left, 1.0f, 3, 2, wDab, null, true, .82f, true, "komoda");
        Obraz(5, new Vector3(WawBX + t, y + 1.95f, 60.95f), Vector3.right, 1.2f, .6f);
        // ---- the bathroom: shower by the north wall, WC on B, washbasin and mirror facing the shower
        WawPokoje++;
        W.MM(wPlytkiP, WawBX + t, x1, y, y + .004f, WawCZ + t, z1);
        Plytki(false, WawBX + t, 1f, WawCZ + t, z1, y, new Vector2(62.9f, 64.1f));
        Plytki(true, WawCZ + t, 1f, WawBX + t, x1, y, new Vector2(-27.47f, -26.27f));
        Plytki(true, z1, -1f, WawBX + t, x1, y);
        BraxKatalog.WcPan(wCtx, new Vector3(WawBX + t + .008f, y, 65.0f), Vector3.right);
        W.MM(BraxKatalog.StoneDark, -28.4f, -27.2f, y + .004f, y + .02f, 64.55f, z1);                      // the shower's tray, flush
        W.MM(wSzklo, -28.4f, -27.36f, y, y + 2.0f, 64.52f, 64.54f, true);
        W.MM(wSzklo, -28.43f, -28.41f, y, y + 2.0f, 64.55f, z1, true);
        W.Rura(wChrom, new Vector3(-27.8f, y + 2.1f, z1), new Vector3(-27.8f, y + 2.1f, 65.25f), .012f, 8);
        W.Walec(wChrom, new Vector3(-27.8f, y + 2.08f, 65.25f), .13f, .02f, 24);
        // Tiled panel ends before the north window (z 64.4) and outside the door lining.
        Plytki(false, x1, -1f, 63.30f, 64.35f, y);
        W.KolizjaMM(x1 - .526f, x1 - .016f, y + .40f, y + .84f, 63.44f, 64.26f);
        BraxKatalog.Place(wCtx, "umywalka 0.8 dąb", cc => BraxKatalog.Vanity(cc, Vector3.zero, Vector3.forward, .8f, wDab, "umywalka"), new Vector3(x1 - .016f, y, 63.85f), Vector3.left, null);
        BraxChampionsMirror.Wall("DOM WAWERÓW łazienka lustro", new Vector3(x1 - .016f, y + 1.55f, 63.85f), Vector3.left, .8f, .7f, wCzern);
    }

    // ---------------------------------------------------------------- light
    /// <summary>a pendant: a black cord from the ceiling, a linen drum, its light</summary>
    static void Lampa(Vector3 sufit, float dl, string label)
    {
        var p = sufit + Vector3.down * dl;
        W.Rura(wCzern, sufit, p + Vector3.up * .2f, .004f, 6);
        W.Walec(BraxKatalog.Shade, p, .24f, .22f, 24);
        W.Walec(wLed, p + Vector3.up * .05f, .05f, .03f, 12);
        W.Lampa("DOM WAWERÓW | lampa " + label, p + Vector3.down * .1f, .8f, 6f, new Color(1f, .9f, .76f));
    }
    static void Oczko(Vector3 p) => W.Walec(wLed, p + Vector3.down * .006f, .065f, .004f, 16);

    static void SwiatlaWawerow()
    {
        var cieply = new Color(1f, .93f, .82f);
        float s = WawSufit;
        foreach (var p in new[] { new Vector3(-31.5f, s, 56.4f), new Vector3(-27.8f, s, 56.4f), new Vector3(-33.6f, s, 60.9f), new Vector3(-27.5f, s, 61.5f), new Vector3(-27.5f, s, 64.7f) })
        {
            Oczko(p); W.Lampa("DOM WAWERÓW | parter", p + Vector3.down * .3f, .9f, 7f, cieply);
        }
        foreach (var p in new[] { new Vector3(-31.5f, 0f, 57.0f), new Vector3(-32.4f, 0f, 62.3f), new Vector3(-27.8f, 0f, 61.0f), new Vector3(-27.8f, 0f, 64.2f) })
        {
            float c = SufitPoddasza(p.x, p.z); var q = new Vector3(p.x, c, p.z);
            Lampa(q, Mathf.Min(1.0f, c - WawPoddasze - 2.5f), "poddasze");
        }
        // the windows' daylight: a soft fill by each glass wall of the attic (it is under the roof, its windows small)
        W.Lampa("DOM WAWERÓW | poddasze rozproszone", new Vector3(WawXm, WawKolanowa + .4f, 58.0f), .35f, 9f, cieply);
    }
}
