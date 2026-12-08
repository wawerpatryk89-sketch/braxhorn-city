using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using L = BraxChampionsLasKladow;

/// <summary>THE FOREST BETWEEN THE STATION AND THE PARK (owner 8.12.2026 21:40: "Tu jak jest dworzec ... tam ma być las. Takie
/// drzewa jak się na stajnie jedzie", "tą wolną działkę możesz usunąć już. Zrobić tam las kompletnie"; 21:42 "park ma być ...
/// między parkiem a dworcem ma być las"; 21:43 "w tym lesie zrób jakieś w środku jakieś kółko na ustawki ... Żeby było jakieś
/// ścieżki", "ma być wyjście z parku na dworzec, mają być ścieżki i gdzieś zrób miejsce na ustawki").
///
/// The block between road X70 and road X400, from the station's site (z 204) to the park's (z 273.9): 383 x 90 m of the world,
/// cut out of the foundation (layout.LAS_DWORCA_SITE; the never-built plot DB under it is gone). Here:
///  - the forest of the way to the stable: the quad track's pines and firs (BraxChampionsLasKladow: the same atlas, the same
///    cards, the same material - no longer pale), a tree every ~4.6 m, young ones at the edges, a trunk collider each;
///  - its ground: needle litter (Poly Haven forrest_ground_03, as under the track's forest), the paths and the clearing in
///    trodden earth (brown_mud_02) - one surface edge to edge, nothing laid on anything (cells down to 32 cm at the edges);
///  - THE WAY FROM THE PARK TO THE STATION: from the park's south gate straight through the forest to the station's arcade
///    under the tracks (BraxChampionsD2 leaves its lawn open there and lays a walk up to the arcade), beside the stair to
///    platform 2;
///  - paths: west to the bus stop U01 on X70, east past the clearing to X400;
///  - THE CLEARING "na ustawki": a ring of trodden earth 31 m across off the main path in the forest's east, eight pine logs
///    round it to sit on (BraxSeat), the forest close round it.
/// Built in plan units x K once (BraxChampionsMeshBatch). Nothing here was run in Unity: MISTRZOWIE_LAS_DWORCA in the log.</summary>
public static class BraxChampionsLasDworca
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/LasDworca";
    public const string Nazwa = "MIASTO MISTRZÓW | LAS MIĘDZY PARKIEM A DWORCEM";

    // ---------------------------------------------------------------- the site (plan units; layout.LAS_DWORCA_SITE)
    public const float X0 = 87f, Z0 = 204f, X1 = 383f, Z1 = 273.9f, Y = .16f;        // Y: the city's sidewalk / lawn level
    // the park's south gate: the estate's alley axis (AxisX -20 m) from the park's middle (x 235), its alley 2 x 6.7 m wide
    public const float ParkBramaX = 235f - 20f / 1.2944444f, ParkBramaPol = 6.7f / 1.2944444f;
    // the station's arcade: its lawn left open at x 222..226 (BraxChampionsD2.LasPrzejscieX0/X1, local -13..-9)
    public const float DworzecX = 224f, Szer = 4f, SzerBoczna = 3f;
    // the clearing
    public const float PolanaX = 318f, PolanaZ = 240f, PolanaR = 12f;
    public const int Pnie = 8; public const float PienR = .24f, PienDl = 3.2f;
    // the paths' centre lines (plan x, z): the main one park -> station; the west one from X70 to it; the east one from it
    // past the clearing to X400
    public static readonly Vector2[] Glowna = { new Vector2(ParkBramaX, Z1), new Vector2(ParkBramaX + .6f, 262f), new Vector2(222.5f, 240f), new Vector2(DworzecX, 214f), new Vector2(DworzecX, Z0) };
    public static readonly Vector2[] Zachodnia = { new Vector2(X0, 236f), new Vector2(130f, 232f), new Vector2(176f, 237f), new Vector2(222.5f, 240f) };
    public static readonly Vector2[] Wschodnia = { new Vector2(222.5f, 240f), new Vector2(262f, 244f), new Vector2(PolanaX - PolanaR + 2f, 240f) };
    public static readonly Vector2[] DoX400 = { new Vector2(PolanaX + PolanaR - 2f, 241f), new Vector2(352f, 249f), new Vector2(X1, 251f) };
    // kept clear of trees: the paths' edges, the clearing's ring, the site's edges (the sidewalks, the station, the park)
    public const float OdSciezki = 1.6f, OdPolany = 2.5f, OdChodnika = 2.2f, OdDworca = 3f, OdParku = 3.4f;
    public const float Oczko = 4.6f, Gestosc = .86f, OczkoMlodych = 3.2f;
    public static int Drzew, Mlodych, PniKolizji, Komorek, Siedzisk, Latarni;
    // THE LAMPS (owner 8.12 22:07: "działające latarnie bo noc potem też zrobimy tak samo w lesie przy ścieżkach i tam gdzie
    // ustawki"): park lamps (BraxChampionsLatarnieBudowa.Parkowa) along every path, on alternate sides, LampaCo apart, LampaOdKrawedzi
    // off the path's edge; four round the clearing between the logs (LampaPolanaR from its middle). No tree stands closer than
    // LampaOdDrzewa to a lamp. Their lights come on at night (BraxChampionsLatarnie).
    public const float LampaCo = 12f, LampaOdKrawedzi = .75f, LampaPolanaR = PolanaR + .9f, LampaOdDrzewa = 1.5f, LampaOdBrzegu = 2f;

    // ---------------------------------------------------------------- geometry
    static float DoOdcinka(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
        return Vector2.Distance(p, a + ab * t);
    }
    static float DoLinii(Vector2 p, Vector2[] l) { float d = float.MaxValue; for (int i = 0; i + 1 < l.Length; i++) d = Mathf.Min(d, DoOdcinka(p, l[i], l[i + 1])); return d; }
    /// <summary>how far (x, z) is from the nearest path's edge (negative: on the path)</summary>
    public static float DoSciezki(float x, float z)
    {
        var p = new Vector2(x, z);
        float d = DoLinii(p, Glowna) - Szer * .5f;
        d = Mathf.Min(d, DoLinii(p, Zachodnia) - SzerBoczna * .5f);
        d = Mathf.Min(d, DoLinii(p, Wschodnia) - SzerBoczna * .5f);
        d = Mathf.Min(d, DoLinii(p, DoX400) - SzerBoczna * .5f);
        // the main path widens to the park's gate in its last 6 m (the gate's whole width: no lawn wedge left at its posts)
        if (z > Z1 - 6f) d = Mathf.Min(d, Mathf.Abs(x - ParkBramaX) - Mathf.Lerp(Szer * .5f, ParkBramaPol, (z - (Z1 - 6f)) / 6f));
        return d;
    }
    static List<Vector2> latarnie;
    /// <summary>The forest's lamps (plan x, z), the same every run.</summary>
    public static List<Vector2> Latarnie()
    {
        if (latarnie != null) return latarnie;
        var l = new List<Vector2>();
        bool Wolne(Vector2 p)
        {
            if (p.x < X0 + LampaOdBrzegu || p.x > X1 - LampaOdBrzegu || p.y < Z0 + LampaOdBrzegu || p.y > Z1 - LampaOdBrzegu) return false;
            if (DoSciezki(p.x, p.y) < .35f || DoPolany(p.x, p.y) < 1f) return false;
            foreach (var q in l) if ((q - p).sqrMagnitude < 36f) return false;
            return true;
        }
        foreach (var (linia, pol) in new[] { (Glowna, Szer * .5f), (Zachodnia, SzerBoczna * .5f), (Wschodnia, SzerBoczna * .5f), (DoX400, SzerBoczna * .5f) })
        {
            float przebyte = 0f, nastepna = LampaCo * .5f; int strona = 1;
            for (int i = 0; i + 1 < linia.Length; i++)
            {
                var a = linia[i]; var b = linia[i + 1]; float dl = (b - a).magnitude; if (dl < 1e-3f) continue;
                var t = (b - a) / dl; var n = new Vector2(-t.y, t.x);
                while (nastepna <= przebyte + dl)
                {
                    var p = a + t * (nastepna - przebyte) + n * (strona * (pol + LampaOdKrawedzi));
                    if (Wolne(p)) l.Add(p);
                    strona = -strona; nastepna += LampaCo;
                }
                przebyte += dl;
            }
        }
        for (int k = 0; k < 4; k++)
        {
            float a = (45f + 90f * k) * Mathf.Deg2Rad;
            var p = new Vector2(PolanaX + Mathf.Cos(a) * LampaPolanaR, PolanaZ + Mathf.Sin(a) * LampaPolanaR);
            if (DoSciezki(p.x, p.y) > .6f) l.Add(p);
        }
        return latarnie = l;
    }
    static bool PrzyLatarni(float x, float z)
    {
        foreach (var p in Latarnie()) if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < LampaOdDrzewa * LampaOdDrzewa) return true;
        return false;
    }

    public static float DoPolany(float x, float z) => Mathf.Sqrt((x - PolanaX) * (x - PolanaX) + (z - PolanaZ) * (z - PolanaZ)) - PolanaR;
    /// <summary>0 needle litter, 1 path, 2 the clearing</summary>
    public static int Rodzaj(float x, float z) => DoPolany(x, z) < 0f ? 2 : DoSciezki(x, z) < 0f ? 1 : 0;

    /// <summary>where a tree may stand (its trunk): in the site, clear of the paths, the clearing and the edges</summary>
    public static bool Drzewo(float x, float z, float zapas = 0f)
    {
        if (x < X0 + OdChodnika + zapas || x > X1 - OdChodnika - zapas || z < Z0 + OdDworca + zapas || z > Z1 - OdParku - zapas) return false;
        return DoSciezki(x, z) > OdSciezki + zapas && DoPolany(x, z) > OdPolany + zapas && !PrzyLatarni(x, z);
    }

    // ---------------------------------------------------------------- the ground: cells split at the edges of the paths and the ring
    static void Komorka(BraxChampionsMeshBatch b, Material[] m, float x0, float z0, float s)
    {
        float xc = x0 + s * .5f, zc = z0 + s * .5f, pol = s * .7072f;
        bool brzeg = Mathf.Abs(DoPolany(xc, zc)) < pol || Mathf.Abs(DoSciezki(xc, zc)) < pol;
        if (brzeg && s > .33f)
        {
            float h = s * .5f;
            Komorka(b, m, x0, z0, h); Komorka(b, m, x0 + h, z0, h); Komorka(b, m, x0, z0 + h, h); Komorka(b, m, x0 + h, z0 + h, h);
            return;
        }
        float x1 = Mathf.Min(x0 + s, X1), z1 = Mathf.Min(z0 + s, Z1); if (x1 - x0 < 1e-4f || z1 - z0 < 1e-4f) return;
        b.Quad(m[Rodzaj(xc, zc)], new Vector3(x0, Y, z0), new Vector3(x0, Y, z1), new Vector3(x1, Y, z1), new Vector3(x1, Y, z0));
        Komorek++;
    }

    public static Transform Zbuduj(Transform parent)
    {
        Drzew = Mlodych = PniKolizji = Komorek = Siedzisk = Latarni = 0;
        BraxChampionsMeshBatch.Folder(Folder);
        var g = new GameObject(Nazwa + " (owner 8.12) | sosny i jodły, ścieżki, polana").transform; g.SetParent(parent, false);
        // ---- the ground (always: the site is cut out of the foundation - nobody may fall through it)
        var sciolka = BraxChampionsFoundation.SourceMaterial("las_dworca_sciolka", "forrest_ground_03", 2.0f, new Color(.74f, .71f, .66f));
        var sciezka = BraxChampionsFoundation.SourceMaterial("las_dworca_sciezka", "brown_mud_02", 1.3f, new Color(1.12f, 1.0f, .86f));
        var polana = BraxChampionsFoundation.SourceMaterial("las_dworca_polana", "brown_mud_02", 1.3f, new Color(.96f, .86f, .74f));
        var b = new BraxChampionsMeshBatch(); var mats = new[] { sciolka, sciezka, polana };
        for (float z = Z0; z < Z1 - 1e-3f; z += 4f) for (float x = X0; x < X1 - 1e-3f; x += 4f) Komorka(b, mats, x, z, 4f);
        // granite edging where the station's lawn (0.26) stands over the forest's ground, not across the way to the arcade
        var granit = BraxChampionsPromenadeFurniture.Kerb ? BraxChampionsPromenadeFurniture.Kerb : BraxChampionsFoundation.SourceMaterial("las_dworca_granit", "granite_tile_03", 1.6f, new Color(.80f, .82f, .86f));
        foreach (var (a, e) in new[] { (95f, DworzecX - Szer * .5f), (DworzecX + Szer * .5f, 375f) })
            b.Box(granit, new Vector3((a + e) * .5f, (Y - .1f + BraxChampionsD2.LawnY + .01f) * .5f, Z0 + .06f), new Vector3(e - a, BraxChampionsD2.LawnY + .01f - (Y - .1f), .12f), Quaternion.identity);
        var cols = new GameObject("kolizje").transform; cols.SetParent(g, false);
        BraxChampionsMeshBatch.Collider(cols, "podłoga lasu", new Vector3((X0 + X1) * .5f, Y - .25f, (Z0 + Z1) * .5f), new Vector3(X1 - X0, .5f, Z1 - Z0));
        // ---- the clearing's logs: lying round the ring, each a seat facing the middle
        var kora = BraxChampionsFoundation.SourceMaterial("las_dworca_kora", "pine_bark", 2f, Color.white);
        var siedziska = new GameObject("polana | siedziska (pnie)").transform; siedziska.SetParent(g, false);
        for (int i = 0; i < Pnie; i++)
        {
            float a = (i + .5f) * Mathf.PI * 2f / Pnie;
            var c = new Vector3(PolanaX + Mathf.Cos(a) * (PolanaR - 1.4f), Y + PienR, PolanaZ + Mathf.Sin(a) * (PolanaR - 1.4f));
            if (Mathf.Abs(DoSciezki(c.x, c.z)) < 2.2f || DoSciezki(c.x, c.z) < 0f) continue;          // the paths' mouths stay open
            var styczna = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            var q = Quaternion.FromToRotation(Vector3.up, styczna);
            b.Cylinder(kora, c - styczna * (PienDl * .5f), PienR, PienDl, 14, q, true, true);
            BraxChampionsMeshBatch.Collider(cols, "pień", c, new Vector3(PienR * 2f, PienR * 2f, PienDl), Mathf.Atan2(styczna.x, styczna.z) * Mathf.Rad2Deg);
            var s = new GameObject("Siedzisko: PIEŃ"); s.transform.SetParent(siedziska, false);
            s.transform.position = new Vector3(c.x, Y + PienR * 2f, c.z) * K;
            var doSrodka = new Vector3(PolanaX - c.x, 0f, PolanaZ - c.z).normalized;
            s.transform.rotation = Quaternion.LookRotation(doSrodka, Vector3.up);
            var bs = s.AddComponent<BraxSeat>(); bs.label = "PIEŃ"; bs.surfaceY = (Y + PienR * 2f) * K;
            Siedzisk++;
        }
        b.Build(g, Nazwa + " | podłoże, ścieżki, polana, pnie", Folder, true, K);
        // ---- the lamps along the paths and round the clearing (lit at night)
        try
        {
            BraxChampionsLatarnieBudowa.Materialy();
            var lg = new GameObject("latarnie parkowe (świecą nocą)").transform; lg.SetParent(g, false);
            var sw = new GameObject("światła (nocą)").transform; sw.SetParent(lg, false);
            var lb = new BraxChampionsMeshBatch(); var lista = new List<GameObject>();
            foreach (var p in Latarnie())
            {
                var at = BraxChampionsLatarnieBudowa.Parkowa(lb, cols, p.x, p.y, Y);
                lista.Add(BraxChampionsLatarnieBudowa.Swiatlo(sw, at, BraxChampionsLatarnieBudowa.ZasiegPark, BraxChampionsLatarnieBudowa.MocPark, "latarnia " + p.x.ToString("0") + "," + p.y.ToString("0")));
                Latarni++;
            }
            lb.Build(lg, Nazwa + " | latarnie", Folder, true, K);
            BraxChampionsLatarnieBudowa.Grupa(lg.gameObject, lista, true);
        }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI LAS_DWORCA latarnie: " + ex.GetType().Name + ": " + ex.Message); }
        // ---- the trees
        try { Drzewa(g); }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI LAS_DWORCA drzewa: " + ex.GetType().Name + ": " + ex.Message); }
        Debug.Log("MISTRZOWIE_LAS_DWORCA site x " + X0 + ".." + X1 + " z " + Z0 + ".." + Z1 + " trees=" + Drzew + " young=" + Mlodych + " trunks=" + PniKolizji
                  + " groundCells=" + Komorek + " clearing R=" + PolanaR + " at " + PolanaX + "," + PolanaZ + " logs(seats)=" + Siedzisk + " lamps=" + Latarni
                  + " park gate x " + ParkBramaX.ToString("F2") + " -> station arcade x " + DworzecX);
        return g;
    }

    // ---------------------------------------------------------------- the trees: the quad track's cards
    static float Hash(int x, int y)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215f; }
    }
    struct D { public float x, z, skala, obrot, odcien; public int karta; }
    public static readonly float[] Udzialy = { .22f, .20f, .18f, .16f, .14f, .10f };

    static List<D> Rozstaw()
    {
        var l = new List<D>(); var rnd = new System.Random(20261208);
        float R(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
        int Wybierz() { float r = (float)rnd.NextDouble(), s = 0f; for (int k = 0; k < Udzialy.Length; k++) { s += Udzialy[k]; if (r < s) return k; } return Udzialy.Length - 1; }
        for (float gx = X0 + 1f; gx < X1; gx += Oczko)
            for (float gz = Z0 + 1f; gz < Z1; gz += Oczko)
            {
                float x = gx + R(-.42f, .42f) * Oczko, z = gz + R(-.42f, .42f) * Oczko, los = R(0f, 1f);
                if (!Drzewo(x, z) || los >= Gestosc) continue;
                l.Add(new D { x = x, z = z, karta = Wybierz(), skala = R(.62f, 1.05f), obrot = R(0f, 180f), odcien = R(-1f, 1f) });
            }
        // young trees: along the paths, round the clearing and at the forest's edges
        for (float gx = X0 + 1.5f; gx < X1; gx += OczkoMlodych)
            for (float gz = Z0 + 1.5f; gz < Z1; gz += OczkoMlodych)
            {
                float x = gx + R(-.45f, .45f) * OczkoMlodych, z = gz + R(-.45f, .45f) * OczkoMlodych, los = R(0f, 1f);
                if (!Drzewo(x, z, -.6f)) continue;
                float brzeg = Mathf.Min(Mathf.Min(DoSciezki(x, z) - OdSciezki, DoPolany(x, z) - OdPolany), Mathf.Min(Mathf.Min(x - X0, X1 - x), Mathf.Min(z - Z0, Z1 - z)));
                float p = brzeg < 4f ? .34f : .05f;
                if (los >= p) continue;
                l.Add(new D { x = x, z = z, karta = los < p * .5f ? 6 : 7, skala = R(.9f, 2.2f), obrot = R(0f, 180f), odcien = R(-1f, 1f) });
            }
        return l;
    }

    sealed class Paczka { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color> c = new List<Color>(); public readonly List<int> t = new List<int>(); public readonly List<D> pnie = new List<D>(); }

    static void Drzewa(Transform g)
    {
        var mat = L.Wspolny();
        if (!mat) { BraxBuildQuality.Warn("DO POPRAWKI LAS_DWORCA: brak atlasu lasu (" + L.Atlas + ") - jest podłoże i ścieżki, drzew nie ma"); return; }
        var paczki = new SortedDictionary<int, Paczka>();
        foreach (var d in Rozstaw())
        {
            var ka = L.Karty[d.karta];
            int key = Mathf.FloorToInt((d.x - X0) / 60f);
            if (!paczki.TryGetValue(key, out var p)) paczki[key] = p = new Paczka();
            float h = ka.ramka * d.skala, hw = h * .25f, y0 = Y - .1f + ka.stopa * d.skala;
            // as the track's: +-7 % brightness, warmer / cooler; darker at the foot, the deeper in the forest the darker
            float glab = Mathf.Clamp01(Mathf.Min(DoSciezki(d.x, d.z), Mathf.Min(Mathf.Min(d.x - X0, X1 - d.x), Mathf.Min(d.z - Z0, Z1 - d.z))) / 12f);
            float jas = 1f + .07f * d.odcien, ciepl = .03f * Hash(Mathf.RoundToInt(d.x * 7f), Mathf.RoundToInt(d.z * 7f)) - .015f;
            var gora = new Color(jas * (1f + ciepl), jas, jas * (1f - ciepl), 1f);
            float cien = ka.Mloda ? .9f : Mathf.Lerp(.86f, .68f, glab);
            var dol = new Color(gora.r * cien, gora.g * cien, gora.b * cien, 1f);
            for (int w = 0; w < 2; w++)
            {
                float a = (d.obrot + w * 90f) * Mathf.Deg2Rad; var os = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
                int c = ka.komorka + w, col = c % L.AtlasKol, row = c / L.AtlasKol;
                float u0 = (col * 512f + .5f) / L.AtlasW, u1 = ((col + 1) * 512f - .5f) / L.AtlasW;
                float v1 = 1f - (row * 1024f + .5f) / L.AtlasH, v0 = 1f - ((row + 1) * 1024f - .5f) / L.AtlasH;
                var stopa = new Vector3(d.x, y0, d.z); int bi = p.v.Count;
                var nl = (Vector3.up - os * .45f).normalized; var nr = (Vector3.up + os * .45f).normalized;
                p.v.Add((stopa - os * hw) * K); p.n.Add(nl); p.uv.Add(new Vector2(u0, v0)); p.c.Add(dol);
                p.v.Add((stopa - os * hw + Vector3.up * h) * K); p.n.Add(nl); p.uv.Add(new Vector2(u0, v1)); p.c.Add(gora);
                p.v.Add((stopa + os * hw + Vector3.up * h) * K); p.n.Add(nr); p.uv.Add(new Vector2(u1, v1)); p.c.Add(gora);
                p.v.Add((stopa + os * hw) * K); p.n.Add(nr); p.uv.Add(new Vector2(u1, v0)); p.c.Add(dol);
                p.t.Add(bi); p.t.Add(bi + 1); p.t.Add(bi + 2); p.t.Add(bi); p.t.Add(bi + 2); p.t.Add(bi + 3);
            }
            if (ka.Mloda) Mlodych++; else { Drzew++; p.pnie.Add(d); }
        }
        var grupa = new GameObject("LAS DWORCA | sosny i jodły (Poly Haven, karty)").transform; grupa.SetParent(g, false);
        foreach (var kv in paczki)
        {
            var p = kv.Value; string plik = "las_dworca_" + kv.Key;
            var mesh = new Mesh { name = plik, indexFormat = p.v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(p.v); mesh.SetNormals(p.n); mesh.SetUVs(0, p.uv); mesh.colors = p.c.ToArray(); mesh.SetTriangles(p.t, 0);
            mesh.RecalculateBounds();
            BraxZapisAssetu.Utworz(mesh, Folder + "/" + plik + ".asset");
            var go = new GameObject("LAS DWORCA | drzewa " + kv.Key); go.transform.SetParent(grupa, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            if (p.pnie.Count > 0)
            {
                var pk = new GameObject("LAS DWORCA | pnie (kolizje) " + kv.Key); pk.transform.SetParent(grupa, false);
                foreach (var d in p.pnie)
                {
                    var ka = L.Karty[d.karta]; float hp = ka.wys * d.skala * .55f;
                    var cc = pk.AddComponent<CapsuleCollider>(); cc.direction = 1;
                    cc.radius = Mathf.Max(.14f, .22f * d.skala) * K; cc.height = hp * K;
                    cc.center = new Vector3(d.x, Y - .1f + hp * .5f, d.z) * K;
                    PniKolizji++;
                }
            }
        }
    }
}
