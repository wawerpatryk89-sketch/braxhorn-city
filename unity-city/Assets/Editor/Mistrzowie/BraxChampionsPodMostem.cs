using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>UNDER THE RAILWAY VIADUCT - a place for the ustawki (owner 8.12.2026 22:23: "Pod mostem kolejowym też mogło by być
/// miejsce na ustawki fajne"; 22:25 the viaduct stays as it is; 22:44-22:45: "Ustawki są bez kibiców. Są tajne ustawki", "Ma to
/// być realistycznie", "Nie przesadzać"; 9.12 04:24 after the bank: "Takiej jakości wymagam wszędzie").
///
/// West of road X70, between the viaduct's pier (world x 24, its face 25.1) and the bridge's west pier (x 49, its face 47.9),
/// under the concrete box girder (its soffit 5 m up; BraxChampionsD2Kolej, not touched): the cut site layout.POD_MOSTEM_SITE.
/// What such a place really is - the rain never reaches under the deck, so nothing grows there:
///  - BARE TRODDEN EARTH the whole width under the deck and a little past its edges (Poly Haven Dirt: compact dusty earth with
///    footprints), a ragged ring of grass worn into the earth round it (Grass Ground), the lawn beyond (the city's grass,
///    which grows the region's 3D grass) - every boundary ragged, never a straight sticker edge;
///  - the DRIP LINES: under each deck edge the water off the deck has washed a few patches down to gravel (gravel_ground_01)
///    (no puddles: hard-edged water or damp patches read as stickers on the 9.12 renders);
///  - two DESIRE PATHS worn through the lawn from the south and the north, where the people come in;
///  - what is left lying about (real Poly Haven scans, real size): a rusted burn barrel, an old tyre, a rubbish bag, a rusted
///    can, a dumped concrete block lying on its side to sit on, two pallets leaning on the bridge pier;
///  - ONE LAMP: a wall pack on the bridge pier, on at night (BraxChampionsLatarnie).
/// No stands, nothing for onlookers, no way in for a car. Plan units x K. Not run in Unity: MISTRZOWIE_POD_MOSTEM.</summary>
public static class BraxChampionsPodMostem
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/PodMostem";
    public const string Nazwa = "MIASTO MISTRZÓW | POD MOSTEM KOLEJOWYM (ustawki)";
    // the site: from the viaduct pier's face to the bridge pier's face, 19 m across the line
    public const float X0 = 25.1f, Z0 = 177f, X1 = 47.9f, Z1 = 196f, Y = .16f;
    public const float LiniaZ = 186.5f, PolPomostu = 6.0f;                 // the line's axis (D2_LINE_Z), the deck's half width
    public const float ZaKrawedz = .6f;                                     // the bare earth reaches this far past the deck's edges
    public const float FilarX = 47.9f;                                      // the bridge's west pier's west face (BridgeX0 49 - 1.1)
    public const int Krokow = 46;                                           // the ground's strips along x
    public static int Siedzisk, Kolizji, Rekwizytow;

    /// <summary>A ragged edge: three sines of the distance along it (fixed phases, so the same every build), +-.5 m.</summary>
    public static float Szarpane(float s, float faza) =>
        .28f * Mathf.Sin(1.7f * s + faza) + .14f * Mathf.Sin(3.9f * s + 2.3f * faza) + .07f * Mathf.Sin(8.3f * s + .7f * faza);
    /// <summary>The worn ring's width at x (.7 .. 1.5 m): where the trampling thins the lawn out to the bare earth.</summary>
    public static float Pierscien(float x, float faza) => 1.1f + .8f * Szarpane(x * .7f, faza);
    /// <summary>The bare earth's south and north edges at x.</summary>
    public static float BrzegS(float x) => LiniaZ - PolPomostu - ZaKrawedz + Szarpane(x, .4f);
    public static float BrzegN(float x) => LiniaZ + PolPomostu + ZaKrawedz + Szarpane(x, 2.9f);

    public static Transform Zbuduj(Transform parent)
    {
        Siedzisk = Kolizji = Rekwizytow = 0;
        BraxChampionsMeshBatch.Folder(Folder);
        var g = new GameObject(Nazwa + " (owner 8.12)").transform; g.SetParent(parent, false);
        var kol = new GameObject("kolizje").transform; kol.SetParent(g, false);
        // ---- the ground first, always (the site is cut out of the foundation)
        Grunt(g, kol);
        try { Rzeczy(g, kol); }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI POD_MOSTEM: " + ex.GetType().Name + ": " + ex.Message + " - sam grunt"); }
        Debug.Log("MISTRZOWIE_POD_MOSTEM site x " + X0 + ".." + X1 + " z " + Z0 + ".." + Z1 + " bare earth under the deck, gravel drip lines, puddles, two paths"
                  + " props(Poly Haven)=" + Rekwizytow + " seats=" + Siedzisk + " colliders=" + Kolizji + " one lamp on the bridge pier (x " + FilarX + "), lit at night");
        return g;
    }

    // ---------------------------------------------------------------- the ground
    static void Grunt(Transform g, Transform kol)
    {
        var trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("pod_mostem_trawa", "sparse_grass", 2f, Color.white);
        var ziemia = BraxChampionsFoundation.SourceMaterial("pod_mostem_ziemia", "dirt", 2.0f, new Color(1.10f, 1.0f, .86f));
        var wydeptana = BraxChampionsFoundation.SourceMaterial("pod_mostem_wydeptana_trawa", "grass_ground", 2.0f, new Color(.82f, .92f, .74f));
        var zwir = BraxChampionsFoundation.SourceMaterial("pod_mostem_zwir", "gravel_ground_01", 1.6f, new Color(.66f, .64f, .61f));
        var b = new BraxChampionsMeshBatch();
        float dx = (X1 - X0) / Krokow;
        // strip by strip along x, the edges ragged: the lawn, the ring of grass worn into the earth, the bare earth under the
        // deck, the worn ring, the lawn
        for (int i = 0; i < Krokow; i++)
        {
            float xa = X0 + i * dx, xb = xa + dx, sa = BrzegS(xa), sb = BrzegS(xb), na = BrzegN(xa), nb = BrzegN(xb);
            float ra = sa - Pierscien(xa, 1.1f), rb = sb - Pierscien(xb, 1.1f), qa = na + Pierscien(xa, 4.4f), qb = nb + Pierscien(xb, 4.4f);
            b.Quad(trawa, new Vector3(xa, Y, Z0), new Vector3(xa, Y, ra), new Vector3(xb, Y, rb), new Vector3(xb, Y, Z0));
            b.Quad(wydeptana, new Vector3(xa, Y, ra), new Vector3(xa, Y, sa), new Vector3(xb, Y, sb), new Vector3(xb, Y, rb));
            b.Quad(ziemia, new Vector3(xa, Y, sa), new Vector3(xa, Y, na), new Vector3(xb, Y, nb), new Vector3(xb, Y, sb));
            b.Quad(wydeptana, new Vector3(xa, Y, na), new Vector3(xa, Y, qa), new Vector3(xb, Y, qb), new Vector3(xb, Y, nb));
            b.Quad(trawa, new Vector3(xa, Y, qa), new Vector3(xa, Y, Z1), new Vector3(xb, Y, Z1), new Vector3(xb, Y, qb));
        }
        // a few washed stones along the drip lines (the gravel the water has laid bare), in small ragged patches
        foreach (var (cx, cz, r, faza) in new[] { (28.4f, 180.6f, .35f, .2f), (33.9f, 192.5f, .3f, 1.9f), (44.2f, 180.4f, .4f, 3.3f), (39.6f, 192.6f, .28f, 4.8f) })
            Plama(b, zwir, cx, cz, r, r * .7f, faza, Y + .005f, 28);
        // the desire paths through the lawn: from the south and from the north, .8 m of worn earth
        Sciezka(b, ziemia, new[] { new Vector2(35.2f, Z0), new Vector2(35.9f, 178.4f), new Vector2(36.6f, 179.6f), new Vector2(36.9f, 181.0f) }, .8f, .2f);
        Sciezka(b, ziemia, new[] { new Vector2(40.3f, Z1), new Vector2(39.7f, 194.7f), new Vector2(39.1f, 193.6f), new Vector2(38.8f, 192.2f) }, .8f, 3.6f);
        b.Build(g, Nazwa + " | podłoże (ziemia pod torem, żwir, kałuże, trawa)", Folder, false, K);
        BraxChampionsMeshBatch.Collider(kol, "podłoga pod mostem", new Vector3((X0 + X1) * .5f, Y - .25f, (Z0 + Z1) * .5f), new Vector3(X1 - X0, .5f, Z1 - Z0));
        Kolizji++;
    }

    // a ragged oval patch (rx x rz) at y, its outline smooth (n points, a gentle wobble), facing up
    static void Plama(BraxChampionsMeshBatch b, Material m, float cx, float cz, float rx, float rz, float faza, float y, int n)
    {
        var c = new Vector3(cx, y, cz);
        for (int k = 0; k < n; k++)
        {
            float a0 = k * Mathf.PI * 2f / n, a1 = (k + 1) * Mathf.PI * 2f / n;
            float r0 = 1f + .3f * Szarpane(a0 * 1.2f, faza), r1 = 1f + .3f * Szarpane(a1 * 1.2f, faza);
            b.Triangle(m, c, c + new Vector3(Mathf.Cos(a1) * rx * r1, 0f, Mathf.Sin(a1) * rz * r1), c + new Vector3(Mathf.Cos(a0) * rx * r0, 0f, Mathf.Sin(a0) * rz * r0));
        }
    }

    // a worn path along the points, w wide, its edges a little ragged, just over the lawn
    static void Sciezka(BraxChampionsMeshBatch b, Material m, Vector2[] p, float w, float faza)
    {
        const int pod = 6;
        var lewe = new List<Vector3>(); var prawe = new List<Vector3>();
        for (int i = 0; i < p.Length - 1; i++)
            for (int k = 0; k < pod; k++)
            {
                float t = k / (float)pod; var a = Vector2.Lerp(p[i], p[i + 1], t); var d = (p[i + 1] - p[i]).normalized; var n = new Vector2(-d.y, d.x);
                float s = i + t;
                lewe.Add(new Vector3(a.x + n.x * w * .5f * (1f + .35f * Szarpane(s * 2f, faza)), Y + .003f, a.y + n.y * w * .5f * (1f + .35f * Szarpane(s * 2f, faza))));
                prawe.Add(new Vector3(a.x - n.x * w * .5f * (1f + .35f * Szarpane(s * 2f, faza + 2f)), Y + .003f, a.y - n.y * w * .5f * (1f + .35f * Szarpane(s * 2f, faza + 2f))));
            }
        for (int i = 0; i < lewe.Count - 1; i++) b.Quad(m, lewe[i], lewe[i + 1], prawe[i + 1], prawe[i]);                  // facing up (lewe is left of the way)
    }

    // ---------------------------------------------------------------- what lies about, the lamp
    static void Rzeczy(Transform g, Transform kol)
    {
        if (!BraxChampionsHarbour.Steel) BraxChampionsHarbour.Materials();
        BraxChampionsLatarnieBudowa.Materialy();
        var deski = BraxChampionsFoundation.SourceMaterial("pod_mostem_palety", "brown_planks_09", 1.2f, new Color(.80f, .74f, .66f));
        var b = new BraxChampionsMeshBatch();
        void Kol(string n, Vector3 c, Vector3 s, float yaw = 0f) { BraxChampionsMeshBatch.Collider(kol, n, c, s, yaw); Kolizji++; }
        void Siad(Vector3 p, float yaw, string label)
        {
            var s = new GameObject("Siedzisko: " + label); s.transform.SetParent(kol, false);
            s.transform.localPosition = p * K; s.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var bs = s.AddComponent<BraxSeat>(); bs.label = label; bs.surfaceY = p.y * K; Siedzisk++;
        }
        // THE DUMPED CONCRETE BLOCK lying on its broad face (Poly Haven concrete_road_barrier_02, 1.57 x 1.11 x .44 m) - to sit on
        const float blokYaw = 17f;
        Rekwizyt(g, "concrete_road_barrier_02", "blok betonowy (leży na boku)", new Vector3(32.2f, Y, 184.4f), Quaternion.Euler(0f, blokYaw, 0f) * Quaternion.Euler(90f, 0f, 0f));
        Kol("blok betonowy", new Vector3(32.2f, Y + .22f, 184.4f), new Vector3(1.57f, .44f, 1.11f), blokYaw);
        foreach (float u in new[] { -.4f, .4f }) Siad(new Vector3(32.2f, Y + .44f, 184.4f) + Quaternion.Euler(0f, blokYaw, 0f) * new Vector3(u, 0f, 0f), blokYaw + 180f, "BLOK");
        // THE BURN BARREL, THE TYRE, THE RUBBISH BAG, THE CAN (Poly Haven scans, real size)
        Rekwizyt(g, "barrel_stove", "beczka (piecyk)", new Vector3(36.9f, Y, 187.1f), Quaternion.Euler(0f, 38f, 0f));
        Kol("beczka", new Vector3(36.9f, Y + .43f, 187.1f), new Vector3(.6f, .86f, .6f));
        Rekwizyt(g, "old_tyre", "stara opona", new Vector3(44.5f, Y, 190.4f), Quaternion.Euler(0f, 12f, 0f));
        Rekwizyt(g, "trashbag", "worek śmieci", new Vector3(46.95f, Y, 182.9f), Quaternion.Euler(0f, 205f, 0f));
        Rekwizyt(g, "can_rusted", "zardzewiała puszka", new Vector3(37.75f, Y, 187.75f), Quaternion.Euler(0f, 71f, 0f));
        // two wooden pallets (1.2 x 0.8 m) leaning on the bridge pier
        void Paleta(Vector3 pc, Quaternion pq)
        {
            for (int k = 0; k < 5; k++) b.Box(deski, pc + pq * new Vector3(0f, .045f, -.27f + k * .135f), new Vector3(.93f, .016f, .075f), pq);
            foreach (float u in new[] { -.4f, 0f, .4f }) b.Box(deski, pc + pq * new Vector3(u, .02f, 0f), new Vector3(.07f, .04f, .62f), pq);
            for (int k = 0; k < 3; k++) b.Box(deski, pc + pq * new Vector3(0f, -.003f, -.27f + k * .27f), new Vector3(.93f, .016f, .075f), pq);
        }
        foreach (float z in new[] { 184.4f, 185.5f }) Paleta(new Vector3(FilarX - .32f, Y + .32f, z), Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-74f, 0f, 0f));
        Kol("palety", new Vector3(FilarX - .3f, Y + .5f, 184.95f), new Vector3(.3f, 1f, 1.9f));
        // ONE LAMP: a wall pack on the bridge pier's west face, 3 m up, looking down into the place
        b.BoxMinMax(BraxChampionsHarbour.Graphite, FilarX - .2f, FilarX, 2.88f, 3.14f, LiniaZ - .2f, LiniaZ + .2f);
        b.BoxMinMax(BraxChampionsHarbour.Graphite, FilarX - .24f, FilarX, 3.12f, 3.16f, LiniaZ - .22f, LiniaZ + .22f);           // its visor
        b.BoxMinMax(BraxChampionsLatarnieBudowa.LedDzien, FilarX - .19f, FilarX - .01f, 2.875f, 2.88f, LiniaZ - .17f, LiniaZ + .17f);
        b.Build(g, Nazwa + " | bloki, palety, lampa", Folder, true, K);
        var sw = new GameObject("lampa na filarze (nocą)").transform; sw.SetParent(g, false);
        var lista = new List<GameObject> { BraxChampionsLatarnieBudowa.Swiatlo(sw, new Vector3(FilarX - .7f, 2.7f, LiniaZ), 16f, 1.6f, "lampa pod mostem") };
        BraxChampionsLatarnieBudowa.Grupa(g.gameObject, lista, true);
    }

    /// <summary>A Poly Haven prop (ArenaLobby/slug, real size) turned by q, set down at p: its bounds' middle over p, its foot on p.y.</summary>
    static void Rekwizyt(Transform g, string slug, string nazwa, Vector3 p, Quaternion q)
    {
        string path = "Assets/Source/Mistrzowie/ArenaLobby/" + slug + "/" + slug + "_1k.gltf";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI POD_MOSTEM: brak modelu " + path + " (prepare_arena_lobby_models.py) - bez: " + nazwa); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "POD MOSTEM | " + nazwa + " | Poly Haven " + slug + " CC0, real size"; go.transform.SetParent(g, false);
        go.transform.localRotation = q * go.transform.localRotation;
        go.transform.localScale = Vector3.one * K;
        go.transform.localPosition = p * K;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        var rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length > 0)
        {
            var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
            go.transform.position += new Vector3(p.x * K - bb.center.x, p.y * K - bb.min.y, p.z * K - bb.center.z);
        }
        Rekwizytow++;
    }
}
