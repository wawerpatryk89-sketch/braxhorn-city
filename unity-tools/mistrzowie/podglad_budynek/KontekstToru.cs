// The gravel pit's ACCEPTANCE PREVIEW (9.12): the quad track round it, as context for BraxChampionsZwirownia (the game's own
// file, compiled as it is). What the pit asks of the track is here copied LINE FOR LINE from the game's files:
//   - BraxChampionsHorizon.FarHeight and its noise (the land's own lie; the photo panorama on: no 3D mountains),
//   - BraxChampionsTorKladow: the site, the paddock, the hill, Naturalna, Grunt (the parts that reach this corner: the paddock's
//     slab, the rim band, the bunker's road at z 958 - its line straight here, its height the land's - and the pit's hook),
//     the forest floor's and the logs' materials, Zapisz (the vertices the triangles use),
//   - BraxChampionsLasKladow: the forest's field Las(), its cards, Wolne() (the paddock, the bunker's road, the fence) and
//     Drzewa() - its placing with the pit left out after the draw. The track's own line is not here: no tree is kept off it,
//     and the trees are drawn in another order than the game's (the same rules and density, not tree for tree).
// KontekstToru.Zbuduj: the track's 2.5 m ground round the pit (its cells the pit takes left out), the paddock's asphalt and
// the bunker's road (context), the forest's cards (the atlas the game uses: Assets/Source/Mistrzowie/Las/las_atlas.png).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly } }

public static class BraxChampionsHorizon
{
    public const float X0 = 0f, X1 = 1200f, Z0 = -500f, Z1 = 1000f, QuayZ = -150f, SeaLevel = -2.0f;
    public const float CentreX = 600f, CentreZ = 250f, RingIn = 560f, RingOut = 10000f, SeaOut = 13000f;
    static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / 4294967295f;
        }
    }
    static float Value(float x, float y)
    {
        int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y);
        float fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    public static float Fbm(float x, float y, int octaves = 5)
    {
        float sum = 0, amp = 1, norm = 0;
        for (int i = 0; i < octaves; i++) { sum += Value(x, y) * amp; norm += amp; amp *= .5f; x = x * 2.03f + 17.1f; y = y * 2.03f - 9.3f; }
        return sum / norm;
    }
    static float Smooth(float a, float b, float v) { float t = Math.Clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static float Coast(float x)
    {
        if (x <= X0)
        {
            float t = X0 - x, f = Smooth(0, 900, t);
            return QuayZ - 1500 * Smooth(300, 6000, t) - f * (90 * MathF.Sin(t / 640) + 45 * MathF.Sin(t / 210 + 1.3f));
        }
        if (x >= X1)
        {
            float t = x - X1, f = Smooth(0, 900, t);
            return QuayZ - 2600 * Smooth(400, 8000, t) - f * (110 * MathF.Sin(t / 760 + .4f) + 50 * MathF.Sin(t / 260 + 2.1f));
        }
        return QuayZ;
    }
    public static bool Inside(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    static float RectDistance(float x, float z)
    {
        float dx = MathF.Max(MathF.Max(X0 - x, x - X1), 0), dz = MathF.Max(MathF.Max(Z0 - z, z - Z1), 0);
        return MathF.Sqrt(dx * dx + dz * dz);
    }
    public static float FarHeight(float x, float z)
    {
        if (Inside(x, z)) return z < QuayZ ? SeaLevel - 2f : -.6f;
        float dc = z - Coast(x);
        if (dc <= 0) return SeaLevel - 1.5f - MathF.Min(40f, -dc * .03f);                        // sea bed
        float d = RectDistance(x, z);
        float hills = 75f * Fbm(x / 1100f + 3.1f, z / 1100f - 7.7f) * Smooth(60, 1200, d);
        float mountains = 0f;                                                                    // BraxChampionsPanorama.ZeZdjecia
        float h = -.25f + (2.2f + hills + mountains) * Smooth(0, 260, dc);
        float r = MathF.Sqrt((x - CentreX) * (x - CentreX) + (z - CentreZ) * (z - CentreZ));
        return h * (1 - .65f * Smooth(8500, RingOut, r));                                        // the outer ring stays lower
    }
}

public static class BraxChampionsTorKladow
{
    static float K => BraxClaudeOsiedle.K;
    internal static string Folder => "Assets/PlayableGenerated/Mistrzowie/Meshes/TorKladow";
    public const float X0 = -530f, X1 = 0f, Z0 = 650f, Z1 = 1050f;
    public const float Pobocze = 1.2f, RimBand = 25f, RimDip = 1.5f, FenceInset = 26f, PlotWschodX = -8f;
    public const float PX0 = -160f, PX1 = -30f, PZ0 = 936f, PZ1 = 1008f;
    public const float DrogaZ = 928.5f, DrogaX0 = -30f, DrogaX1 = 53f, DrogaPol = 3.5f, DrogaMiasto = .16f;
    public const float GoraX = -410f, GoraZ = 820f, GoraH = 18f, GoraR = 150f;
    public const float TablicaX = -118f, TablicaZ = 888f, TablicaW = 10f;
    public const float TopX = -142f, TopZ = TablicaZ, TopW = 9.6f;                   // 9.12 11:18 the TOP 10 board beside it
    public static int Trojkaty;
    internal static Material kora = BraxChampionsFoundation.SourceMaterial("tor_kladow_kora", "pine_bark", 2f, Color.white);
    internal static Material sciolka = BraxChampionsFoundation.SourceMaterial("tor_kladow_sciolka", "forrest_ground_03", 2.0f, new Color(.74f, .71f, .66f));
    internal static Material trawa = new Material { name = "grass", slug = "sparse_grass", tile = 2.0f, color = new Color(.78f, .98f, .62f) };
    internal static Material asfalt = BraxChampionsFoundation.SourceMaterial("tor_kladow_asfalt", "asphalt_pit_lane", 2.0f, new Color(.94f, .97f, 1.03f));
    public static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
    public static float Gora(float x, float z)
    {
        float d = Mathf.Sqrt((x - GoraX) * (x - GoraX) + (z - GoraZ) * (z - GoraZ));
        if (d >= GoraR) return 0f;
        return GoraH * .5f * (1f + Mathf.Cos(Mathf.PI * d / GoraR)) * Smooth(0f, RimBand + 12f, DoKrawedzi(x, z));
    }
    public static float Naturalna(float x, float z) => BraxChampionsHorizon.FarHeight(x, z) + Gora(x, z);
    static float paddockY = float.NaN;
    public static float PaddockY { get { if (float.IsNaN(paddockY)) paddockY = Naturalna((PX0 + PX1) * .5f, (PZ0 + PZ1) * .5f) + .05f; return paddockY; } }
    public static float DoKrawedzi(float x, float z) => Mathf.Min(Mathf.Min(x - X0, X1 - x), Mathf.Min(z - Z0, Z1 - z));
    public static bool WTorze(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    public static float DoPaddocku(float x, float z) { float dx = Mathf.Max(Mathf.Max(PX0 - x, x - PX1), 0f), dz = Mathf.Max(Mathf.Max(PZ0 - z, z - PZ1), 0f); return Mathf.Sqrt(dx * dx + dz * dz); }
    // the bunker's road here: straight along z 958 from the paddock's edge to its corner at x -464.5 (BraxChampionsBunkier)
    public const float BunkierZ = 958f, BunkierX1 = -464.5f;
    public static float Grunt(float x, float z) => Grunt(x, z, out _);
    public static float Grunt(float x, float z, out float ziemia) => Grunt(x, z, out ziemia, true);
    public static float Grunt(float x, float z, out float ziemia, bool bunkier) => Grunt(x, z, out ziemia, bunkier, true);
    public static float Grunt(float x, float z, out float ziemia, bool bunkier, bool zwirownia)
    {
        float h = Naturalna(x, z);
        ziemia = -1f;
        float dp = DoPaddocku(x, z);
        if (dp < 14f) h = dp <= 0f ? PaddockY - .3f : Mathf.Lerp(PaddockY - .06f, h, Smooth(0f, 14f, dp));
        h -= RimDip * (1f - Smooth(0f, RimBand, DoKrawedzi(x, z)));                     // (dr > PasDrogi here)
        if (bunkier && x < PX0 && x > BunkierX1)                                          // BraxChampionsBunkier.Grunt, sw < sD
        {
            float e = Mathf.Abs(z - BunkierZ), yd = DrogaBunkra(x);
            if (e < DrogaPol + 8f) h = Mathf.Lerp(Mathf.Min(yd - .36f, h), h, Smooth(0f, 6f, e - DrogaPol - 3f));
        }
        if (zwirownia)
        {
            float hz = BraxChampionsZwirownia.Grunt(x, z, h);
            if (!float.IsNaN(hz)) h = hz;
        }
        return h;
    }
    /// <summary>The bunker road's height along it here: the land's own (smoothed over 10 m), flush with the paddock's asphalt
    /// over its first 14 m (BraxChampionsBunkier.Przygotuj).</summary>
    public static float DrogaBunkra(float x)
    {
        float sum = 0f; int c = 0;
        for (float k = -5f; k <= 5f; k += .5f) { sum += Naturalna(x + k, BunkierZ); c++; }
        return Mathf.Lerp(PaddockY - .02f, sum / c, Smooth(0f, 14f, PX0 - x));
    }
    internal static void Zapisz(Transform g, string nazwa, string plik, Vector3[] v, Vector3[] n, Vector2[] uv, List<int> t, Material mat, bool kolizja,
                                UnityEngine.Rendering.ShadowCastingMode cien = UnityEngine.Rendering.ShadowCastingMode.Off)
    {
        if (t.Count == 0) return;
        var mapa = new Dictionary<int, int>(); var vv = new List<Vector3>(); var nv = new List<Vector3>(); var uu = new List<Vector2>(); var tt = new int[t.Count];
        for (int i = 0; i < t.Count; i++)
        {
            if (!mapa.TryGetValue(t[i], out int q)) { q = vv.Count; mapa[t[i]] = q; vv.Add(v[t[i]]); nv.Add(n[t[i]]); uu.Add(uv[t[i]]); }
            tt[i] = q;
        }
        Zapis.Mesh(mat, vv.ToArray(), nv.ToArray(), uu.ToArray(), tt);
        Trojkaty += tt.Length / 3;
    }
    internal static void ZapiszKolizje(Transform g, string nazwa, string plik, List<Vector3> v, List<int> t) { }
}

public static class BraxWnetrzaKit
{
    public static void Kolizja(Vector3 c, Vector3 s, Quaternion q) { }
}

public static class BraxChampionsLasKladow
{
    public struct Karta
    {
        public string nazwa; public float wys, ramka, stopa; public int komorka;
        public Karta(string nazwa, float wys, float ramka, float stopa, int komorka) { this.nazwa = nazwa; this.wys = wys; this.ramka = ramka; this.stopa = stopa; this.komorka = komorka; }
        public bool Mloda => wys < 3f;
    }
    public static readonly Karta[] Karty =
    {
        new Karta("sosna_a", 20.37f, 20.78f, -0.08f, 0),
        new Karta("sosna_b", 14.88f, 16.60f, -0.09f, 2),
        new Karta("sosna_c", 17.54f, 17.89f, -0.09f, 4),
        new Karta("jodla_a", 18.93f, 19.30f, -0.08f, 6),
        new Karta("jodla_b", 14.06f, 14.34f, -0.09f, 8),
        new Karta("jodla_c", 14.52f, 14.81f, -0.09f, 10),
        new Karta("mloda_jodla", 1.30f, 1.78f, -0.01f, 12),
        new Karta("mloda_sosna", 1.30f, 1.74f, -0.02f, 14),
    };
    public const int AtlasKol = 8, AtlasWier = 4, AtlasW = 4096, AtlasH = 4096;   // 9.12 as the game: the atlas two rows taller (the layers)
    static readonly float[] Udzialy = { .22f, .20f, .18f, .16f, .14f, .10f };
    public const float Oczko = 4.6f, OczkoMlodych = 3.2f, Kwadrat = 60f, PoleGestosc = .32f;
    public const float OdLesnejSciezki = 2.5f, OdToru = 6f, OdPaddocku = 12f, OdTablicy = 14f, OdPlotu = 2.5f;
    static float Hash(int x, int y)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777215f; }
    }
    public static float Szum(float x, float y)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        float a = Mathf.Lerp(Hash(x0, y0), Hash(x0 + 1, y0), fx), b = Mathf.Lerp(Hash(x0, y0 + 1), Hash(x0 + 1, y0 + 1), fx);
        return Mathf.Lerp(a, b, fy);
    }
    static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
    public static float Las(float x, float z)
    {
        var T = (X0: BraxChampionsTorKladow.X0, FenceInset: BraxChampionsTorKladow.FenceInset, GoraX: BraxChampionsTorKladow.GoraX, GoraZ: BraxChampionsTorKladow.GoraZ, GoraR: BraxChampionsTorKladow.GoraR);
        if (!BraxChampionsTorKladow.WTorze(x, z)) return 0f;
        float kr = BraxChampionsTorKladow.DoKrawedzi(x, z);
        float brzeg = Szum(x / 23f - 11f, z / 23f + 4f) - .5f;
        float wschod = Smooth(-20f, -45f, x);
        float sciana = (1f - Smooth(T.FenceInset - 2f, T.FenceInset + 12f, kr + brzeg * 14f)) * wschod;
        float dh = Mathf.Sqrt((x - T.GoraX) * (x - T.GoraX) + (z - T.GoraZ) * (z - T.GoraZ)) + brzeg * 40f;
        float gora = 1f - Smooth(T.GoraR * .9f, T.GoraR * 1.1f, dh);
        float nw = Smooth(-298f, -318f, x + brzeg * 16f) * Smooth(868f, 898f, z);
        float pn = Smooth(-150f, -176f, x + brzeg * 12f) * Smooth(930f, 948f, z + brzeg * 8f);
        nw = Mathf.Max(nw, pn);
        float n = Szum(x / 42f + 3.1f, z / 42f - 5.7f) * .65f + Szum(x / 17f + 31f, z / 17f - 7f) * .35f;
        float kepa = Smooth(.60f, .70f, n) * wschod;
        return Mathf.Max(Mathf.Max(sciana, gora), Mathf.Max(nw, kepa));
    }
    public static bool NaPolu(float x, float z) => x > -300f && x < -25f && z > 680f && z < 905f;
    /// <summary>The track's line is not in the preview: nothing is kept off it.</summary>
    static bool PrzyTorze(float x, float z, out float e, out float odstep) { e = 99f; odstep = OdToru; return false; }
    public static bool Wolne(float x, float z)
    {
        var T = (X0: BraxChampionsTorKladow.X0, Z0: BraxChampionsTorKladow.Z0, Z1: BraxChampionsTorKladow.Z1, FenceInset: BraxChampionsTorKladow.FenceInset, PlotWschodX: BraxChampionsTorKladow.PlotWschodX);
        if (BraxChampionsTorKladow.DoPaddocku(x, z) < OdPaddocku) return true;
        if (x > BraxChampionsTorKladow.DrogaX0 - 15f && Mathf.Abs(z - BraxChampionsTorKladow.DrogaZ) < BraxChampionsTorKladow.DrogaPol + 8f) return true;
        if (x > T.PlotWschodX - 25f) return true;
        if (x < BraxChampionsTorKladow.PX0 + 20f && x > BraxChampionsTorKladow.BunkierX1 && Mathf.Abs(z - BraxChampionsTorKladow.BunkierZ) < BraxChampionsTorKladow.DrogaPol + 4f) return true;   // BraxChampionsBunkier.Wolne
        float dx = x - BraxChampionsTorKladow.TablicaX, dz = z - BraxChampionsTorKladow.TablicaZ; if (dx * dx + dz * dz < OdTablicy * OdTablicy) return true;
        float fx0 = T.X0 + T.FenceInset, fz0 = T.Z0 + T.FenceInset, fz1 = T.Z1 - T.FenceInset, fx1 = T.PlotWschodX;
        bool wX = x > fx0 - OdPlotu && x < fx1 + OdPlotu, wZ = z > fz0 - OdPlotu && z < fz1 + OdPlotu;
        if (wZ && (Mathf.Abs(x - fx0) < OdPlotu || Mathf.Abs(x - fx1) < OdPlotu)) return true;
        if (wX && (Mathf.Abs(z - fz0) < OdPlotu || Mathf.Abs(z - fz1) < OdPlotu)) return true;
        return false;
    }
    // 9.12 the infield before the two screens (BraxChampionsLasKladow.PrzedEkranami; T here is a tuple, so spelled out)
    public static bool PrzedEkranami(float x, float z) =>
        x > Mathf.Min(BraxChampionsTorKladow.TopX - BraxChampionsTorKladow.TopW * .5f, BraxChampionsTorKladow.TablicaX - BraxChampionsTorKladow.TablicaW * .5f) - 6f
        && x < Mathf.Max(BraxChampionsTorKladow.TopX + BraxChampionsTorKladow.TopW * .5f, BraxChampionsTorKladow.TablicaX + BraxChampionsTorKladow.TablicaW * .5f) + 6f
        && z > BraxChampionsTorKladow.TablicaZ - 6f && z < 910f;
    public struct Drzewo { public float x, z, y, skala, obrot, odcien; public int karta; }
    static List<Drzewo> drzewa;
    public static readonly List<Drzewo> Dodatkowe = new List<Drzewo>();
    public static List<Drzewo> Drzewa()
    {
        var T = (X0: BraxChampionsTorKladow.X0, X1: BraxChampionsTorKladow.X1, Z0: BraxChampionsTorKladow.Z0, Z1: BraxChampionsTorKladow.Z1);
        if (drzewa != null) return drzewa;
        drzewa = new List<Drzewo>(); var rnd = new System.Random(20261124);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        int Wybierz() { float r = (float)rnd.NextDouble(), s = 0f; for (int k = 0; k < Udzialy.Length; k++) { s += Udzialy[k]; if (r < s) return k; } return Udzialy.Length - 1; }
        for (float gx = T.X0 + 1f; gx < T.X1; gx += Oczko)
            for (float gz = T.Z0 + 1f; gz < T.Z1; gz += Oczko)
            {
                float x = gx + R(-.42f, .42f) * Oczko, z = gz + R(-.42f, .42f) * Oczko, los = R(0f, 1f);
                if (!BraxChampionsTorKladow.WTorze(x, z) || Wolne(x, z)) continue;
                float d = Smooth(.40f, .55f, Las(x, z));
                if (NaPolu(x, z)) d = Mathf.Max(d, PoleGestosc);
                if (d <= 0f || los >= d) continue;
                if (PrzyTorze(x, z, out float e, out float od) && (e < od || los >= d * Mathf.Lerp(.55f, 1f, Smooth(od, od + 3f, e)))) continue;
                var dr = new Drzewo { x = x, z = z, karta = Wybierz(), skala = R(.62f, 1.05f), obrot = R(0f, 180f), odcien = R(-1f, 1f) };
                if (!BraxChampionsZwirownia.Wolne(x, z) && !PrzedEkranami(x, z)) drzewa.Add(dr);
            }
        for (float gx = T.X0 + 2f; gx < T.X1; gx += OczkoMlodych)
            for (float gz = T.Z0 + 2f; gz < T.Z1; gz += OczkoMlodych)
            {
                float x = gx + R(-.45f, .45f) * OczkoMlodych, z = gz + R(-.45f, .45f) * OczkoMlodych, los = R(0f, 1f);
                if (!BraxChampionsTorKladow.WTorze(x, z) || Wolne(x, z)) continue;
                float las = Las(x, z), p = .07f * Smooth(.45f, .6f, las) + .30f * Smooth(.25f, .45f, las) * (1f - Smooth(.55f, .75f, las));
                if (PrzyTorze(x, z, out float e, out float od))
                {
                    if (e < 1.6f) continue;
                    if (las > .45f && e < od + 5f) p = Mathf.Max(p, .32f);
                }
                if (los >= p) continue;
                var mloda = new Drzewo { x = x, z = z, karta = R(0f, 1f) < .5f ? 6 : 7, skala = R(.9f, 2.2f), obrot = R(0f, 180f), odcien = R(-1f, 1f) };
                if (!BraxChampionsZwirownia.Wolne(x, z) && !PrzedEkranami(x, z)) drzewa.Add(mloda);
            }
        for (int k = 0; k < drzewa.Count; k++)
        {
            var t = drzewa[k]; const float ep = 1f;
            float gx = (BraxChampionsTorKladow.Grunt(t.x + ep, t.z) - BraxChampionsTorKladow.Grunt(t.x - ep, t.z)) * .5f, gz = (BraxChampionsTorKladow.Grunt(t.x, t.z + ep) - BraxChampionsTorKladow.Grunt(t.x, t.z - ep)) * .5f;
            t.y = BraxChampionsTorKladow.Grunt(t.x, t.z) - .1f - Mathf.Sqrt(gx * gx + gz * gz) * .35f * Mathf.Max(1f, t.skala);
            drzewa[k] = t;
        }
        return drzewa;
    }
}

public static class KontekstToru
{
    static float K => BraxClaudeOsiedle.K;
    public const float WX0 = -390f, WX1 = -60f, WZ0 = 900f, WZ1 = 1050f;          // the window round the pit
    static readonly Material las = new Material { name = "tor_kladow_las", slug = "@las", tile = 1f, color = new Color(.94f, 1f, .86f), roughness = 1f };

    /// <summary>The track's ground round the pit: its 2.5 m grid (BraxChampionsTorKladow.Teren), the paddock's cells and the
    /// pit's left out, the grass split from the forest floor where Las() crosses 0.45 (cut exactly, as the game).</summary>
    public static void Zbuduj()
    {
        const float krok = 2.5f; var T = (X0: BraxChampionsTorKladow.X0, Z0: BraxChampionsTorKladow.Z0, PX0: BraxChampionsTorKladow.PX0, PX1: BraxChampionsTorKladow.PX1, PZ0: BraxChampionsTorKladow.PZ0, PZ1: BraxChampionsTorKladow.PZ1);
        int i0 = Mathf.FloorToInt((WX0 - T.X0) / krok), i1 = Mathf.CeilToInt((WX1 - T.X0) / krok), j0 = Mathf.FloorToInt((WZ0 - T.Z0) / krok), j1 = Mathf.CeilToInt((WZ1 - T.Z0) / krok);
        int nz = j1 - j0;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var pl = new List<float>();
        for (int i = i0; i <= i1; i++)
            for (int j = j0; j <= j1; j++)
            {
                float x = T.X0 + i * krok, z = T.Z0 + j * krok, h = BraxChampionsTorKladow.Grunt(x, z);
                v.Add(new Vector3(x, h, z) * K); uv.Add(new Vector2(x, z)); pl.Add(BraxChampionsLasKladow.Las(x, z) - .45f);
            }
        var ciecia = new Dictionary<long, int>();
        int Ciecie(int p, int q)
        {
            long key = p < q ? (long)p * 4000000L + q : (long)q * 4000000L + p;
            if (ciecia.TryGetValue(key, out int r)) return r;
            float t = Mathf.Clamp01(pl[p] / (pl[p] - pl[q]));
            v.Add(Vector3.Lerp(v[p], v[q], t)); uv.Add(Vector2.Lerp(uv[p], uv[q], t)); pl.Add(0f);
            return ciecia[key] = v.Count - 1;
        }
        var tg = new List<int>(); var tl = new List<int>();
        void Trojkat(List<int> ujemne, List<int> dodatnie, int p0, int p1, int p2)
        {
            bool g0 = pl[p0] < 0f, g1 = pl[p1] < 0f, g2 = pl[p2] < 0f;
            if (g0 == g1 && g1 == g2) { var l = g0 ? ujemne : dodatnie; l.Add(p0); l.Add(p1); l.Add(p2); return; }
            int A, B, C; bool gA;
            if (g0 != g1 && g0 != g2) { A = p0; B = p1; C = p2; gA = g0; }
            else if (g1 != g0 && g1 != g2) { A = p1; B = p2; C = p0; gA = g1; }
            else { A = p2; B = p0; C = p1; gA = g2; }
            int ab = Ciecie(A, B), ac = Ciecie(A, C);
            var la = gA ? ujemne : dodatnie; var lo = gA ? dodatnie : ujemne;
            la.Add(A); la.Add(ab); la.Add(ac);
            lo.Add(ab); lo.Add(B); lo.Add(C); lo.Add(ab); lo.Add(C); lo.Add(ac);
        }
        for (int i = i0; i < i1; i++)
            for (int j = j0; j < j1; j++)
            {
                float cx = T.X0 + (i + .5f) * krok, cz = T.Z0 + (j + .5f) * krok;
                if (cx > T.PX0 + .5f && cx < T.PX1 - .5f && cz > T.PZ0 + .5f && cz < T.PZ1 - .5f) continue;   // under the paddock
                if (BraxChampionsZwirownia.Dziura(cx, cz)) continue;
                int a = (i - i0) * (nz + 1) + (j - j0), bq = a + nz + 1, c = a + 1, e = bq + 1;
                Trojkat(tg, tl, a, c, bq); Trojkat(tg, tl, c, e, bq);
            }
        var nrm = new Vector3[v.Count];
        for (int q = 0; q < v.Count; q++)
        {
            float x = v[q].x / K, z = v[q].z / K, ep = 1.25f;
            float gx = (BraxChampionsTorKladow.Grunt(x + ep, z) - BraxChampionsTorKladow.Grunt(x - ep, z)) / (2f * ep), gzz = (BraxChampionsTorKladow.Grunt(x, z + ep) - BraxChampionsTorKladow.Grunt(x, z - ep)) / (2f * ep);
            nrm[q] = new Vector3(-gx, 1f, -gzz).normalized;
        }
        BraxChampionsTorKladow.Zapisz(null, "", "", v.ToArray(), nrm, uv.ToArray(), tg, BraxChampionsTorKladow.trawa, false);
        BraxChampionsTorKladow.Zapisz(null, "", "", v.ToArray(), nrm, uv.ToArray(), tl, BraxChampionsTorKladow.sciolka, false);
        // the paddock's asphalt (its west end) and the bunker's road from it (7 m, its height along it)
        float py = BraxChampionsTorKladow.PaddockY;
        Zapis.Quad(BraxChampionsTorKladow.asfalt, new Vector3(T.PX0, py, T.PZ0) * K, new Vector3(T.PX0, py, T.PZ1) * K, new Vector3(WX1, py, T.PZ1) * K, new Vector3(WX1, py, T.PZ0) * K,
                   new[] { new Vector2(T.PX0, T.PZ0), new Vector2(T.PX0, T.PZ1), new Vector2(WX1, T.PZ1), new Vector2(WX1, T.PZ0) });
        Zapis.Quad(BraxChampionsTorKladow.asfalt, new Vector3(T.PX0, py, T.PZ1) * K, new Vector3(T.PX0, py - .45f, T.PZ1) * K, new Vector3(T.PX0, py - .45f, T.PZ0) * K, new Vector3(T.PX0, py, T.PZ0) * K);
        for (float x = T.PX0; x > WX0; x -= 2.5f)
        {
            float xa = x, xb = x - 2.5f, ya = BraxChampionsTorKladow.DrogaBunkra(xa), yb = BraxChampionsTorKladow.DrogaBunkra(xb), z0 = BraxChampionsTorKladow.BunkierZ - 3.5f, z1 = BraxChampionsTorKladow.BunkierZ + 3.5f;
            Zapis.Quad(BraxChampionsTorKladow.asfalt, new Vector3(xa, ya, z0) * K, new Vector3(xb, yb, z0) * K, new Vector3(xb, yb, z1) * K, new Vector3(xa, ya, z1) * K,
                       new[] { new Vector2(xa, z0), new Vector2(xb, z0), new Vector2(xb, z1), new Vector2(xa, z1) });
        }
    }

    /// <summary>The forest's cards in the window, as BraxChampionsLasKladow.Zbuduj makes them (two crossed pictures from the
    /// atlas per tree, their normals up and out; the game's per-tree tint by vertex colour is not in the preview).</summary>
    public static int Drzewa()
    {
        int n = 0;
        var lista = new List<BraxChampionsLasKladow.Drzewo>(BraxChampionsLasKladow.Drzewa()); lista.AddRange(BraxChampionsLasKladow.Dodatkowe);
        foreach (var d in lista)
        {
            if (d.x < WX0 || d.x > WX1 || d.z < WZ0 || d.z > WZ1) continue;
            var ka = BraxChampionsLasKladow.Karty[d.karta];
            float h = ka.ramka * d.skala, hw = h * .25f, y0 = d.y + ka.stopa * d.skala;
            var vv = new List<Vector3>(); var nn = new List<Vector3>(); var uu = new List<Vector2>(); var tt = new List<int>();
            for (int w = 0; w < 2; w++)
            {
                float a = (d.obrot + w * 90f) * Mathf.Deg2Rad; var os = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
                int c = ka.komorka + w, col = c % BraxChampionsLasKladow.AtlasKol, row = c / BraxChampionsLasKladow.AtlasKol;
                float u0 = (col * 512f + .5f) / BraxChampionsLasKladow.AtlasW, u1 = ((col + 1) * 512f - .5f) / BraxChampionsLasKladow.AtlasW;
                float v1 = 1f - (row * 1024f + .5f) / BraxChampionsLasKladow.AtlasH, v0 = 1f - ((row + 1) * 1024f - .5f) / BraxChampionsLasKladow.AtlasH;
                var stopa = new Vector3(d.x, y0, d.z); int b = vv.Count;
                var nl = (Vector3.up - os * .45f).normalized; var nr = (Vector3.up + os * .45f).normalized;
                vv.Add((stopa - os * hw) * K); nn.Add(nl); uu.Add(new Vector2(u0, v0));
                vv.Add((stopa - os * hw + Vector3.up * h) * K); nn.Add(nl); uu.Add(new Vector2(u0, v1));
                vv.Add((stopa + os * hw + Vector3.up * h) * K); nn.Add(nr); uu.Add(new Vector2(u1, v1));
                vv.Add((stopa + os * hw) * K); nn.Add(nr); uu.Add(new Vector2(u1, v0));
                tt.Add(b); tt.Add(b + 1); tt.Add(b + 2); tt.Add(b); tt.Add(b + 2); tt.Add(b + 3);
            }
            Zapis.Mesh(las, vv.ToArray(), nn.ToArray(), uu.ToArray(), tt);
            n++;
        }
        return n;
    }
}
