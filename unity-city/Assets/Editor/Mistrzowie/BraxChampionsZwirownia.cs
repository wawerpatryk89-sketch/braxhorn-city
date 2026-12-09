using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using T = BraxChampionsTorKladow;
using W = BraxWnetrzaKit;

/// <summary>THE OLD GRAVEL PIT IN THE QUAD TRACK'S FOREST, the second ustawki place (owner 8.12.2026 22:23-22:45: the secret
/// meeting places - no spectators, "Ma to być realistycznie", "Nie przesadzać"; 9.12 04:24 "Takiej jakości wymagam wszędzie";
/// 05:47 the place under the railway bridge kept, "chyba może być to pod mostem" - this next).
/// An abandoned sand and gravel pit as the Polish pine woods have them, hidden in the forest north of the bunker's road and
/// west of the paddock (middle x -222, z 996; its lip ~x -241..-200, z 982..1012: 16 m of forest to the road's trees, 12 m to
/// the north fence):
///   - a floor of trodden sand about 29 x 18 m, 3.4 m under the land's own lie, a little higher to the west (the digging's
///     last level), uneven, a dry puddle's hollow; its outline broken by the digging - two bays, a spur left standing;
///   - the walls all round: loose sand at rest (32 deg) at the foot, over it the cut face - fresh and steep (67 deg, buttresses
///     and gullies) in stretches, slumped to a slope (39 deg) in others, the south the most, three slump fans; the forest floor
///     over the lip, rounded;
///   - the old access: a ramp from the floor's east edge (15 %) in a cutting of loose sand, then a forest track - two wheel
///     ruts of sand and needles, the needles between and beside them - bending through the trees to the paddock's open west
///     edge (x -160, between its light masts), two concrete blocks across it 6 m in (no cars; a quad and a man pass between);
///   - what was left: a heap of washed gravel (two tippings, a loader's bite out of it), a heap of sand against the south-west
///     talus, an old spoil mound; a fallen pine on the floor by the north wall (the seat), two old tyres; young pines on the
///     slumped talus.
/// The ground: the track's 2.5 m terrain leaves its cells out here (BraxChampionsTorKladow.Teren: Dziura) and this lays its own
/// ground in them, each cell in 6 x 6 (0.42 m) on the cells' own corners (bilinear on the edges: no seam, no gap), the pit cut
/// into it. The textures Poly Haven (owner 11.11 "tylko Poly Haven"): Excavated Soil Wall on the faces (2 m, round the pit by
/// their height), Dense Sand on the floor, the talus and the ramp (1.8 m), Forrest Sand 01 on the ruts (2 m), Gravel Floor 02
/// on the gravel heap (2 m), the track's own forest floor round it. The faces and the floor cast their shadows. One collider.
/// The forest keeps off the pit, the cutting and the track (BraxChampionsLasKladow.Drzewa: a tree drawn there is left out
/// after its draw - the rest of the forest stays tree for tree); the far land goes under the floor round it
/// (BraxChampionsTorKladow.Docisk: Strefa). No lamp: no power in a forest pit (say the word for one). Nominal metres x K.</summary>
public static class BraxChampionsZwirownia
{
    static float K => BraxClaudeOsiedle.K;
    public const string Nazwa = "TOR DO KŁADÓW | stara żwirownia w lesie (ustawki)";

    // ---------------------------------------------------------------- the pit (nominal metres)
    public const float SX = -222f, SZ = 996f;              // the floor's middle
    public const float PolX = 14.5f, PolZ = 9.0f;          // the floor's half axes: 29 x 18 m of flat sand
    public const float Glebokosc = 3.4f;                   // the floor under the land's own lie at its middle
    public const float Stok = .62f;                        // the talus: loose sand at rest (32 deg)
    public const float Lip = .4f;                          // the lip's rounding (the forest floor over the cut's top)
    public const float Spoina = .105f;                     // the faces' texture seam: the ray from the middle up the ramp
    // the ramp and the old track: from the floor's east edge up the cutting (its top at the second knot), then through the
    // forest to the paddock's open west edge
    public static readonly Vector2[] Wezly =
    {
        new Vector2(-207.5f, 997f), new Vector2(-188.8f, 1000.4f), new Vector2(-178f, 999.5f), new Vector2(-168.5f, 994f), new Vector2(-160.5f, 991.5f)
    };
    public const float RampaPol = 2.0f, Skarpa = .8f, DrogaPol = 1.75f, Rozstaw = .85f;
    // what was left on the floor: (x, z, height, elongation along x)
    public static readonly Vector4 Zwir = new Vector4(-227.5f, 1000.5f, 1.9f, 1.3f);       // washed gravel (33 deg): two
    public static readonly Vector4 Zwir2 = new Vector4(-230.6f, 998.6f, 1.35f, 1.15f);     // tippings, a loader's bite on the east
    public const float Kesek = -225.4f;                                                     // (its face 68 deg from x -225.4)
    public static readonly Vector4 Piasek = new Vector4(-233.5f, 991.2f, 1.4f, 1.1f);      // sand, against the south-west talus
    public static readonly Vector4 Kopiec = new Vector4(-212.5f, 1003.2f, .55f, 1.6f);     // an old spoil mound, grassed over
    const float Krok = 2.5f;                               // the track's terrain grid (BraxChampionsTorKladow.Teren)
    public const int Pod = 6;                              // this ground: each terrain cell in 6 x 6

    static float dno = float.NaN;
    /// <summary>The floor's level (the land's own lie at the middle less the depth).</summary>
    public static float Dno { get { if (float.IsNaN(dno)) dno = T.Naturalna(SX, SZ) - Glebokosc; return dno; } }

    static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Smin(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k; return Mathf.Min(a, b) - h * h * k * .25f; }
    static float Smax(float a, float b, float k) => -Smin(-a, -b, k);
    static float Szum(float x, float z) => BraxChampionsLasKladow.Szum(x, z);

    // ---------------------------------------------------------------- the shape
    /// <summary>Noise round the pit (the same at th and th + 2 pi): the value noise on a circle of radius r.</summary>
    static float Wokol(float th, float r, float o) => Szum(Mathf.Cos(th) * r + o, Mathf.Sin(th) * r - o) - .5f;
    static float Zatoka(float th, float th0, float w) { float d = Mathf.Repeat(th - th0 + Mathf.PI, 2f * Mathf.PI) - Mathf.PI; return Mathf.Exp(-d * d / (w * w)); }
    /// <summary>The floor's edge: its distance from the middle in the direction th - an ellipse broken by the digging: its
    /// bays (north-west, south-west), a spur left standing in the north, the front ragged.</summary>
    public static float Brzeg(float th)
    {
        float c = Mathf.Cos(th), s = Mathf.Sin(th);
        float r = PolX * PolZ / Mathf.Sqrt(PolZ * c * PolZ * c + PolX * s * PolX * s);
        r *= 1f + .09f * Mathf.Sin(2f * th + .8f) + .06f * Mathf.Sin(3f * th + 2.1f) + .035f * Mathf.Sin(5f * th + .3f) + .25f * Wokol(th, 3.1f, 4.4f);
        return r + 3.6f * Zatoka(th, 2.3f, .32f) + 2.6f * Zatoka(th, -2.55f, .28f) - 2.2f * Zatoka(th, 1.45f, .16f) + 1.4f * Zatoka(th, .95f, .22f);
    }
    /// <summary>How far the wall has slumped in the direction th: 0 a fresh face .. 1 washed down to a slope (the south the
    /// most, in stretches all round).</summary>
    public static float Zmycie(float th) => Mathf.Clamp01(.42f - .42f * Mathf.Sin(th) + 1.3f * Wokol(th, 2.2f, 7.3f) + .6f * Wokol(th, 5.5f, 1.9f));

    /// <summary>The walls' cut over the floor at (x, z): the floor, the talus at 32 deg from the floor's edge (its foot
    /// rounded), then the face - 63 deg where fresh (its buttresses and gullies), 44 deg washed down; d: past the floor's edge.</summary>
    static float Sciana(float x, float z, out float d, out float e)
    {
        float dx = x - SX, dz = z - SZ, th = Mathf.Atan2(dz, dx);
        d = Mathf.Sqrt(dx * dx + dz * dz) - Brzeg(th); e = Zmycie(th);
        // the talus's width (its fans where the face came down: three slumps), the face 67 deg fresh .. 39 deg slumped
        float at = Mathf.Lerp(1.2f, 4.4f, e) * (.85f + .6f * Wokol(th, 4.2f, 2.7f)) + 2.4f * Zatoka(th, 1.9f, .1f) + 1.8f * Zatoka(th, -.75f, .12f) + 2f * Zatoka(th, 2.95f, .09f);
        float zlob = .22f * (1f - e) * (Mathf.Sin(19f * th + 2f) + .8f * Wokol(th, 14f, 3.3f));    // buttresses and gullies
        float talus = Smax(0f, Stok * d, .9f);
        float lico = at * Stok + Mathf.Lerp(2.4f, .8f, e) * (d - at - zlob);
        return Smax(talus, lico, .3f);
    }
    /// <summary>The floor's own unevenness (+-8 cm) and a dry puddle's hollow.</summary>
    static float Rzezba(float x, float z)
    {
        float n = Szum(x / 7f + 13f, z / 7f - 4f) * .65f + Szum(x / 2.6f - 5f, z / 2.6f + 9f) * .35f;
        float dol = Mathf.Exp(-((x + 219f) * (x + 219f) + (z - 999.5f) * (z - 999.5f)) / 10f);
        return .16f * (n - .5f) - .14f * dol;
    }
    /// <summary>A heap over the floor (its height there): a cone at its material's angle of rest, its top rounded, lumpy.</summary>
    static float Halda(Vector4 h, float tan, float x, float z)
    {
        float dx = (x - h.x) / h.w, dz = z - h.y, r = Mathf.Sqrt(dx * dx + dz * dz);
        return Smin(h.z, (h.z / tan - r) * tan + .25f, .8f) + .12f * (Szum(x / 1.3f + h.x, z / 1.3f) - .5f);
    }
    /// <summary>The gravel's heap: two tippings run together, the loader's last bite taken out of its east side (a steep face).</summary>
    static float HaldaZwiru(float x, float z) => Smin(Smax(Halda(Zwir, .65f, x, z), Halda(Zwir2, .65f, x, z), .5f), 2.5f * (Kesek - x) + 2.2f, .35f);
    /// <summary>The ruts of the track (their depth): two wheel lanes 1.7 m apart, the whole track a little worn; none at its
    /// two ends (the floor, the paddock's asphalt).</summary>
    static float Koleiny(float sw, float t)
    {
        float a = Mathf.Abs(t), w = Smooth(-4f, 1f, sw) * (1f - Smooth(koniec - 2.5f, koniec, sw));
        return w * (.07f * Mathf.Exp(-(a - Rozstaw) * (a - Rozstaw) / (.28f * .28f)) + .03f * (1f - Smooth(1.5f, 2.1f, a)));
    }

    // ---------------------------------------------------------------- the track's line
    static List<Vector2> p; static List<float> s; static float dlRampy, koniec, spadek;
    static float bx0, bx1, bz0, bz1, ox0, ox1, oz0, oz1;
    /// <summary>The pit's reach: its lip's box, 1 m more (x0, z0, x1, z1).</summary>
    public static Vector4 Zasieg { get { Przygotuj(); return new Vector4(ox0, oz0, ox1, oz1); } }
    public static float DlugoscRampy { get { Przygotuj(); return dlRampy; } }
    public static float Koniec { get { Przygotuj(); return koniec; } }
    static Vector2 CR(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - 3f * c + d - a) * t3);
    }
    /// <summary>The line every 0.5 m (a Catmull-Rom spline from 8 m into the floor through the knots), its length from the
    /// ramp's foot (0), the ramp's length and grade (the floor to the land's own lie at its top).</summary>
    static void Przygotuj()
    {
        if (p != null) return;
        var u = (Wezly[1] - Wezly[0]).normalized;
        var w = new List<Vector2> { Wezly[0] - u * 8f }; w.AddRange(Wezly);
        var pp = new List<Vector2>(); int i0 = 0, i1 = 0;
        for (int i = 0; i + 1 < w.Count; i++)
        {
            Vector2 a = i > 0 ? w[i - 1] : 2f * w[0] - w[1], b = w[i], c = w[i + 1], d = i + 2 < w.Count ? w[i + 2] : 2f * w[i + 1] - w[i];
            if (i == 1) i0 = pp.Count;
            if (i == 2) i1 = pp.Count;
            int n = Mathf.Max(2, Mathf.CeilToInt((c - b).magnitude / .5f));
            for (int k = 0; k < n; k++) pp.Add(CR(a, b, c, d, k / (float)n));
        }
        pp.Add(w[w.Count - 1]);
        var ss = new List<float> { 0f }; float acc = 0f;
        for (int i = 1; i < pp.Count; i++) { acc += (pp[i] - pp[i - 1]).magnitude; ss.Add(acc); }
        float s0 = ss[i0]; for (int i = 0; i < ss.Count; i++) ss[i] -= s0;
        bx0 = bz0 = float.MaxValue; bx1 = bz1 = float.MinValue;
        foreach (var q in pp) { bx0 = Mathf.Min(bx0, q.x); bx1 = Mathf.Max(bx1, q.x); bz0 = Mathf.Min(bz0, q.y); bz1 = Mathf.Max(bz1, q.y); }
        s = ss; dlRampy = ss[i1]; koniec = ss[ss.Count - 1];
        spadek = (T.Naturalna(Wezly[1].x, Wezly[1].y) - Dno) / dlRampy;
        // the pit's reach: in every direction (720) out from the floor's edge to where the walls' cut stands over the land
        ox0 = oz0 = float.MaxValue; ox1 = oz1 = float.MinValue;
        for (int k = 0; k < 720; k++)
        {
            float th = k * Mathf.PI / 360f, c = Mathf.Cos(th), sn = Mathf.Sin(th), r0 = Brzeg(th), r = r0 + 40f;
            for (float d = 0f; d < 40f; d += .25f)
            {
                float x = SX + (r0 + d) * c, z = SZ + (r0 + d) * sn;
                if (Dno + .4f * Smooth(-214f, -238f, x) + Sciana(x, z, out _, out _) > T.Naturalna(x, z) + .6f) { r = r0 + d; break; }
            }
            float rx = SX + (r + 1f) * c, rz = SZ + (r + 1f) * sn;
            ox0 = Mathf.Min(ox0, rx); ox1 = Mathf.Max(ox1, rx); oz0 = Mathf.Min(oz0, rz); oz1 = Mathf.Max(oz1, rz);
        }
        p = pp;
    }
    static bool PrzyDrodze(float x, float z, float zapas) { Przygotuj(); return x > bx0 - zapas && x < bx1 + zapas && z > bz0 - zapas && z < bz1 + zapas; }
    /// <summary>The nearest point of the track's line: its length from the ramp's foot (sw), the signed distance across
    /// (t, left +).</summary>
    public static bool Najblizszy(float x, float z, out float sw, out float t)
    {
        Przygotuj(); sw = t = 0f;
        var q = new Vector2(x, z); float best = float.MaxValue, bu = 0f; int bj = -1;
        for (int j = 0; j + 1 < p.Count; j++)
        {
            var A = p[j]; var d = p[j + 1] - A; float l2 = d.sqrMagnitude; if (l2 < 1e-8f) continue;
            float u = Mathf.Clamp01(Vector2.Dot(q - A, d) / l2); float dd = (q - (A + d * u)).sqrMagnitude;
            if (dd < best) { best = dd; bj = j; bu = u; }
        }
        if (bj < 0) return false;
        var A2 = p[bj]; var D = p[bj + 1] - A2;
        sw = s[bj] + bu * D.magnitude;
        float dist = Mathf.Sqrt(best); t = D.x * (z - A2.y) - D.y * (x - A2.x) >= 0f ? dist : -dist;
        return true;
    }

    // ---------------------------------------------------------------- the ground at a point
    public struct Punkt
    {
        public float y, nat, d, e, sw, t, wykop, rampa, sciana; public bool droga;
        /// <summary>How deep the ground lies under the land's own lie here (the pit, the cutting, the ruts).</summary>
        public float Wglebienie => nat - y;
    }
    /// <summary>Near the pit or the track (where this can change the ground).</summary>
    public static bool WStrefie(float x, float z, float zapas = 0f)
    {
        Przygotuj();
        return (x > ox0 - zapas && x < ox1 + zapas && z > oz0 - zapas && z < oz1 + zapas) || PrzyDrodze(x, z, 12f + zapas);
    }
    /// <summary>The ground at (x, z) with the pit cut in it: the walls' cut and the ramp's (their union, its seams rounded),
    /// the heaps over the floor, the land's own lie over all of it (the lip rounded), the ruts.</summary>
    public static Punkt Licz(float x, float z)
    {
        Przygotuj();
        var q = new Punkt { nat = T.Naturalna(x, z), sw = -99f, t = 99f };
        float sc = Dno + .4f * Smooth(-214f, -238f, x) + Sciana(x, z, out q.d, out q.e) + Rzezba(x, z) * (1f - Smooth(-.5f, 1.5f, q.d));
        q.sciana = sc; q.rampa = float.PositiveInfinity;
        float cut = sc;
        q.droga = PrzyDrodze(x, z, 12f) && Najblizszy(x, z, out q.sw, out q.t);
        if (q.droga && q.sw > -8f && q.sw < dlRampy + 14f)
        {
            float pol = RampaPol + .5f * (Szum(q.sw / 3.1f + 1.7f, q.t > 0f ? 3f : 9f) - .5f);
            q.rampa = Dno + spadek * Mathf.Max(0f, q.sw) + Skarpa * Mathf.Max(0f, Mathf.Abs(q.t) - pol);
            cut = Smin(cut, q.rampa, .9f);
        }
        q.wykop = cut;
        cut = Smax(cut, Dno + HaldaZwiru(x, z), .6f);
        cut = Smax(cut, Dno + Halda(Piasek, .62f, x, z), .6f);
        cut = Smax(cut, Dno + Halda(Kopiec, .33f, x, z), .8f);
        q.y = Smin(q.nat, cut, Lip);
        if (q.droga && q.sw > -4f) q.y -= Koleiny(q.sw, q.t);
        return q;
    }
    /// <summary>For BraxChampionsTorKladow.Grunt: the ground h with the pit cut in it (NaN where this changes nothing).</summary>
    public static float Grunt(float x, float z, float h)
    {
        if (!WStrefie(x, z)) return float.NaN;
        float g = Licz(x, z).Wglebienie;
        return g > 1e-4f ? h - g : float.NaN;
    }

    // ---------------------------------------------------------------- the terrain's cells left out, the forest, the far land
    static HashSet<long> komorki;
    static long Klucz(int i, int j) => ((long)i << 32) ^ (uint)j;
    /// <summary>The terrain's cells this lays its own ground in: every cell the pit, the cutting, the ruts or the track's
    /// surface touch (sampled 6 x 6), and one more cell round them (the hole's edge always on the untouched ground); never
    /// the paddock's.</summary>
    static void Komorki()
    {
        if (komorki != null) return;
        Przygotuj();
        var zajete = new HashSet<long>();
        int i0 = Mathf.FloorToInt((ox0 - 5f - T.X0) / Krok), i1 = Mathf.CeilToInt((T.PX0 - T.X0) / Krok);
        int j0 = Mathf.FloorToInt((Mathf.Min(oz0, bz0 - 8f) - 5f - T.Z0) / Krok), j1 = Mathf.CeilToInt((Mathf.Max(oz1, bz1 + 8f) + 5f - T.Z0) / Krok);
        for (int i = i0; i < i1; i++)
            for (int j = j0; j < j1; j++)
            {
                bool jest = false;
                for (int a = 0; a <= Pod && !jest; a++)
                    for (int b = 0; b <= Pod && !jest; b++)
                    {
                        float x = T.X0 + (i + a / (float)Pod) * Krok, z = T.Z0 + (j + b / (float)Pod) * Krok;
                        if (!WStrefie(x, z)) continue;
                        var q = Licz(x, z);
                        jest = q.Wglebienie > .002f || (q.droga && Mathf.Abs(q.t) < DrogaPol + .6f && q.sw > -9f && q.sw <= koniec);
                    }
                if (jest) zajete.Add(Klucz(i, j));
            }
        komorki = new HashSet<long>();
        foreach (var k in zajete)
        {
            int i = (int)(k >> 32), j = (int)(uint)(k & 0xFFFFFFFF);
            for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                    if (T.X0 + (i + a + 1) * Krok <= T.PX0 + 1e-3f) komorki.Add(Klucz(i + a, j + b));
        }
    }
    public static int Komorek { get { Komorki(); return komorki.Count; } }
    /// <summary>A terrain cell whose centre is here is left out of BraxChampionsTorKladow.Teren: this lays its ground in it.</summary>
    public static bool Dziura(float cx, float cz)
    {
        if (!WStrefie(cx, cz, 6f)) return false;
        Komorki();
        return komorki.Contains(Klucz(Mathf.FloorToInt((cx - T.X0) / Krok), Mathf.FloorToInt((cz - T.Z0) / Krok)));
    }
    /// <summary>The forest keeps off: the pit and 2.2 m past its lip, the cutting, the track and 1.4 m each side.</summary>
    public static bool Wolne(float x, float z)
    {
        if (!WStrefie(x, z, 3f)) return false;
        for (int k = 0; k < 9; k++)
        {
            float a = k * Mathf.PI * .25f, r = k == 0 ? 0f : 2.2f;
            if (Licz(x + r * Mathf.Cos(a), z + r * Mathf.Sin(a)).Wglebienie > .05f) return true;
        }
        return PrzyDrodze(x, z, 4f) && Najblizszy(x, z, out float sw, out float t) && Mathf.Abs(t) < DrogaPol + 1.4f && sw > -1f && sw < koniec + 1f;
    }
    /// <summary>Round the pit (its 50 m: the far land's cells are up to 44 m here) the far land goes under the floor - none of
    /// it ever crosses the pit (BraxChampionsTorKladow.Docisk; not in the site's rim band, which Docisk keeps first).</summary>
    public static bool Strefa(float x, float z) { Przygotuj(); return x > ox0 - 50f && x < T.PX0 && z > oz0 - 50f && z < oz1 + 50f; }

    // ---------------------------------------------------------------- the build
    static Material dnoMat, scianaMat, drogaMat, zwirMat;
    static void Materialy()
    {
        // tints: the scans' own mean sRGB taken to a Polish pine-woods pit's sand (Dense Sand 147,128,99 -> 144,128,99, as
        // scanned; the Excavated Soil Wall's brown 108,77,42 -> a pale ochre sand face 166,136,94; Forrest Sand 01 - sand and
        // pine needles - 127,107,87 -> 133,113,90 on the track's ruts; Gravel Floor 02 170,166,155 -> a washed gravel 122,113,97)
        dnoMat = BraxChampionsFoundation.SourceMaterial("zwirownia_dno", "dense_sand", 1.8f, new Color(.98f, 1f, 1f));
        scianaMat = BraxChampionsFoundation.SourceMaterial("zwirownia_sciana", "excavated_soil_wall", 2.0f, new Color(1.54f, 1.77f, 2.24f));
        drogaMat = BraxChampionsFoundation.SourceMaterial("zwirownia_droga", "forrest_sand_01", 2.0f, new Color(1.05f, 1.06f, 1.04f));
        zwirMat = BraxChampionsFoundation.SourceMaterial("zwirownia_zwir", "gravel_floor_02", 2.0f, new Color(.72f, .68f, .63f));
    }

    public static int Trojkaty, Rekwizytow, Mlodych, Wierzcholkow;
    public static Transform Zbuduj(Transform parent)
    {
        Przygotuj(); Komorki(); Materialy();
        Trojkaty = Rekwizytow = Mlodych = 0;
        var g = new GameObject(Nazwa + " (owner 8.12, 9.12)").transform; g.SetParent(parent, false);
        Ziemia(g);
        try { Rzeczy(g); }
        catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI ZWIROWNIA: " + ex.GetType().Name + ": " + ex.Message + " - sama ziemia"); }
        Debug.Log("MISTRZOWIE_ZWIROWNIA middle x " + SX + " z " + SZ + " floor " + (2f * PolX) + "x" + (2f * PolZ) + "m at " + Dno.ToString("F2") +
                  " (" + Glebokosc + " m down) ramp " + dlRampy.ToString("F1") + "m " + (spadek * 100f).ToString("F0") + "% track " + (koniec - dlRampy).ToString("F0") +
                  "m cells=" + komorki.Count + " vertices=" + Wierzcholkow + " triangles=" + Trojkaty + " props(Poly Haven)=" + Rekwizytow + " young pines=" + Mlodych + " no lamp");
        return g;
    }

    // ---------------------------------------------------------------- the ground
    sealed class Siatka
    {
        public readonly List<Vector3> v = new List<Vector3>();
        readonly Dictionary<long, int> ciecia = new Dictionary<long, int>();
        List<float> pole;
        /// <summary>The triangles t split where the field f crosses zero (cut exactly on the edges, the cut points shared):
        /// those under zero to ujemne, over it to dodatnie.</summary>
        public void Podziel(List<int> t, Func<Vector3, float> f, List<int> ujemne, List<int> dodatnie)
        {
            ciecia.Clear(); pole = new List<float>(v.Count);
            for (int i = 0; i < v.Count; i++) pole.Add(f(v[i]));
            for (int k = 0; k + 2 < t.Count; k += 3) Trojkat(ujemne, dodatnie, t[k], t[k + 1], t[k + 2], f);
        }
        int Ciecie(int a, int b, Func<Vector3, float> f)
        {
            long key = a < b ? (long)a * 4000000L + b : (long)b * 4000000L + a;
            if (ciecia.TryGetValue(key, out int r)) return r;
            float t = Mathf.Clamp01(pole[a] / (pole[a] - pole[b]));
            v.Add(Vector3.Lerp(v[a], v[b], t)); pole.Add(0f);
            return ciecia[key] = v.Count - 1;
        }
        void Trojkat(List<int> ujemne, List<int> dodatnie, int p0, int p1, int p2, Func<Vector3, float> f)
        {
            bool g0 = pole[p0] < 0f, g1 = pole[p1] < 0f, g2 = pole[p2] < 0f;
            if (g0 == g1 && g1 == g2) { var l = g0 ? ujemne : dodatnie; l.Add(p0); l.Add(p1); l.Add(p2); return; }
            int A, B, C; bool gA;
            if (g0 != g1 && g0 != g2) { A = p0; B = p1; C = p2; gA = g0; }
            else if (g1 != g0 && g1 != g2) { A = p1; B = p2; C = p0; gA = g1; }
            else { A = p2; B = p0; C = p1; gA = g2; }
            int ab = Ciecie(A, B, f), ac = Ciecie(A, C, f);
            var la = gA ? ujemne : dodatnie; var lo = gA ? dodatnie : ujemne;
            la.Add(A); la.Add(ab); la.Add(ac);
            lo.Add(ab); lo.Add(B); lo.Add(C); lo.Add(ab); lo.Add(C); lo.Add(ac);
        }
    }

    /// <summary>The faces' u: the distance round the pit along its mid-wall line from the seam (the ray up the ramp).</summary>
    static float[] luk;
    static float Luk(float th)
    {
        if (luk == null)
        {
            luk = new float[721]; float acc = 0f; Vector2 prev = Vector2.zero;
            for (int k = 0; k <= 720; k++)
            {
                float a = Spoina + k * 2f * Mathf.PI / 720f, r = Brzeg(a) + 2.5f;
                var q = new Vector2(r * Mathf.Cos(a), r * Mathf.Sin(a));
                if (k > 0) acc += (q - prev).magnitude;
                luk[k] = acc; prev = q;
            }
        }
        float f = Mathf.Repeat(th - Spoina, 2f * Mathf.PI) / (2f * Mathf.PI) * 720f; int i = Mathf.Min(719, (int)f);
        return Mathf.Lerp(luk[i], luk[i + 1], f - i);
    }

    static void Ziemia(Transform g)
    {
        var m = new Siatka();
        // the vertices: every cell's 7 x 7 points on its own corners' terrain (bilinear: the cells' edges are the terrain's
        // own straight edges), the pit's depth taken off
        var rogi = new Dictionary<long, float>(); var indeks = new Dictionary<long, int>();
        float Rog(int i, int j)
        {
            long k = Klucz(i, j);
            if (!rogi.TryGetValue(k, out float h)) rogi[k] = h = T.Grunt(T.X0 + i * Krok, T.Z0 + j * Krok, out _, true, false);
            return h;
        }
        int Punktu(int gi, int gj)
        {
            long k = Klucz(gi, gj);
            if (indeks.TryGetValue(k, out int idx)) return idx;
            int i = Mathf.FloorToInt(gi / (float)Pod), j = Mathf.FloorToInt(gj / (float)Pod);
            float fa = (gi - i * Pod) / (float)Pod, fb = (gj - j * Pod) / (float)Pod;
            float h = Mathf.Lerp(Mathf.Lerp(Rog(i, j), Rog(i + 1, j), fa), Mathf.Lerp(Rog(i, j + 1), Rog(i + 1, j + 1), fa), fb);
            float x = T.X0 + gi * Krok / Pod, z = T.Z0 + gj * Krok / Pod;
            m.v.Add(new Vector3(x, h - Licz(x, z).Wglebienie, z));
            return indeks[k] = m.v.Count - 1;
        }
        var wszystkie = new List<int>();
        foreach (var k in komorki)
        {
            int i = (int)(k >> 32), j = (int)(uint)(k & 0xFFFFFFFF);
            for (int a = 0; a < Pod; a++)
                for (int b = 0; b < Pod; b++)
                {
                    int gi = i * Pod + a, gj = j * Pod + b;
                    int v00 = Punktu(gi, gj), v10 = Punktu(gi + 1, gj), v01 = Punktu(gi, gj + 1), v11 = Punktu(gi + 1, gj + 1);
                    wszystkie.Add(v00); wszystkie.Add(v01); wszystkie.Add(v10);      // as the terrain's: (a, c, b), (c, e, b)
                    wszystkie.Add(v01); wszystkie.Add(v11); wszystkie.Add(v10);
                }
        }
        // the normal at a point: the ground's own slope (BraxChampionsTorKladow.Grunt with this in it), 0.15 m either way
        Vector3 Normalna(Vector3 q)
        {
            const float ep = .15f;
            float gx = (T.Grunt(q.x + ep, q.z) - T.Grunt(q.x - ep, q.z)) / (2f * ep), gz = (T.Grunt(q.x, q.z + ep) - T.Grunt(q.x, q.z - ep)) / (2f * ep);
            return new Vector3(-gx, 1f, -gz).normalized;
        }
        float Szum2(Vector3 q, float sk, float o) => Szum(q.x / sk + o, q.z / sk - o) - .5f;
        // 1. the forest floor over the lip and round it | the pit (12 cm and more under the land's own lie)
        var las = new List<int>(); var dol = new List<int>();
        m.Podziel(wszystkie, q => Licz(q.x, q.z).Wglebienie - .12f, las, dol);
        // 2. on the land: the track's two wheel lanes of the pit's sand (their edges ragged) | the forest floor (between them
        //    and at their sides: the needles)
        var droga = new List<int>(); var sciolka = new List<int>();
        m.Podziel(las, q =>
        {
            var c = Licz(q.x, q.z); if (!c.droga) return -1f;
            float koncy = Smooth(dlRampy - 6f, dlRampy - 2f, c.sw) * (1f - Smooth(koniec + .2f, koniec + .8f, c.sw));
            return (.36f + .30f * Szum2(q, 2.4f, 3.7f) + .12f * Szum2(q, .9f, 1.1f) - Mathf.Abs(Mathf.Abs(c.t) - Rozstaw)) * koncy - (1f - koncy) * .5f;
        }, sciolka, droga);
        // 3. in the pit: the faces (over 42 deg) | the rest; the faces: the cutting's (the ramp's cut the lower) | the pit's
        var sciana = new List<int>(); var reszta = new List<int>();
        m.Podziel(dol, q => .743f - Normalna(q).y, reszta, sciana);
        var scianaDolu = new List<int>(); var scianaWykopu = new List<int>();
        m.Podziel(sciana, q => { var c = Licz(q.x, q.z); return float.IsInfinity(c.rampa) ? -9f : c.sciana - c.rampa; }, scianaDolu, scianaWykopu);
        // 4. the gravel heap (10 cm over what it lies on) | the floor, the talus, the ramp: the pit's sand
        var zwir = new List<int>(); var piasek = new List<int>();
        m.Podziel(reszta, q => { var c = Licz(q.x, q.z); return Dno + HaldaZwiru(q.x, q.z) - c.wykop - .1f; }, piasek, zwir);

        // the vertices' normals and UVs (nominal metres: the materials tile them; the faces: round the pit / along the cutting
        // by their height)
        int n0 = m.v.Count; Wierzcholkow = n0;
        var nrm = new Vector3[n0]; var uv = new Vector2[n0]; var uvSciany = new Vector2[n0]; var uvWykopu = new Vector2[n0]; var va = new Vector3[n0];
        for (int i = 0; i < n0; i++)
        {
            var q = m.v[i]; va[i] = q * K; nrm[i] = Normalna(q); uv[i] = new Vector2(q.x, q.z);
            uvSciany[i] = new Vector2(Luk(Mathf.Atan2(q.z - SZ, q.x - SX)), q.y);
            Najblizszy(q.x, q.z, out float sw, out float t);
            uvWykopu[i] = new Vector2(t >= 0f ? -sw : sw + 40f, q.y);
        }
        T.Zapisz(g, "ŻWIROWNIA | ściółka lasu (krawędź) ", "zwirownia_sciolka", va, nrm, uv, sciolka, T.sciolka, false);
        T.Zapisz(g, "ŻWIROWNIA | dno: ubity piasek", "zwirownia_dno", va, nrm, uv, piasek, dnoMat, false, ShadowCastingMode.On);
        T.Zapisz(g, "ŻWIROWNIA | ściany: odsłonięty piasek", "zwirownia_sciany", va, nrm, uvSciany, scianaDolu, scianaMat, false, ShadowCastingMode.On);
        T.Zapisz(g, "ŻWIROWNIA | ściany wykopu zjazdu", "zwirownia_sciany_wykopu", va, nrm, uvWykopu, scianaWykopu, scianaMat, false, ShadowCastingMode.On);
        T.Zapisz(g, "ŻWIROWNIA | stara droga: koleiny w piasku", "zwirownia_droga", va, nrm, uv, droga, drogaMat, false);
        T.Zapisz(g, "ŻWIROWNIA | hałda żwiru", "zwirownia_zwir", va, nrm, uv, zwir, zwirMat, false, ShadowCastingMode.On);
        // one collider for the whole ground
        var kv = new List<Vector3>(va); var kt = new List<int>();
        foreach (var l in new[] { sciolka, piasek, scianaDolu, scianaWykopu, droga, zwir }) kt.AddRange(l);
        T.ZapiszKolizje(g, "ŻWIROWNIA | grunt | kolizja", "zwirownia_kolizja", kv, kt);
        Trojkaty = kt.Count / 3;
    }

    // ---------------------------------------------------------------- what was left
    static void Rzeczy(Transform g)
    {
        var b = new BraxChampionsMeshBatch();
        // a fallen pine on the floor by the north wall's talus (the seat): 5.5 m, 38 cm, its bark (the track's logs' pine bark),
        // along the wall 2.4 m in from the floor's edge
        {
            var o = NaDnie(1.62f, -2.4f); var st = new Vector3(-Mathf.Sin(1.62f), 0f, Mathf.Cos(1.62f));
            var a = o - st * 2.75f; var c = o + st * 2.75f; const float r = .19f;
            a.y = T.Grunt(a.x, a.z) + r - .06f; c.y = T.Grunt(c.x, c.z) + r - .06f;
            var os = (c - a); float dl = os.magnitude;
            b.Cylinder(T.kora, a, r, dl, 10, Quaternion.FromToRotation(Vector3.up, os / dl), true, true, r * .9f);
            W.Kolizja((a + c) * .5f * K, new Vector3(.36f, .36f, dl) * K, Quaternion.LookRotation(os / dl));
        }
        b.Build(g, "ŻWIROWNIA | zwalona sosna", T.Folder, true, K);
        Trojkaty += b.Triangles; T.Trojkaty += b.Triangles;
        // two old tyres dumped on the floor (one flat by the west talus, one half sunk at the south talus)
        Rekwizyt(g, "old_tyre", "stara opona (leży)", NaDnie(3.35f, -1.0f), Quaternion.Euler(0f, 23f, 0f) * Quaternion.Euler(90f, 0f, 0f), -.02f);
        Rekwizyt(g, "old_tyre", "stara opona (wbita w piasek)", NaDnie(-1.95f, .5f), Quaternion.Euler(0f, 64f, 0f) * Quaternion.Euler(18f, 0f, 0f), -.2f);
        // two concrete blocks across the track 6 m in from the paddock: no cars; a quad and a man pass between them
        Przygotuj();
        {
            float sb = koniec - 6f; int j = 0; while (j + 2 < s.Count && s[j + 1] < sb) j++;
            var A = p[j]; var D = (p[j + 1] - A).normalized; var c = A + D * (sb - s[j]); var lew = new Vector2(-D.y, D.x);
            float yaw = Mathf.Atan2(lew.x, lew.y) * Mathf.Rad2Deg - 90f;
            foreach (float sg in new[] { -1f, 1f })
            {
                var q = c + lew * sg * 1.75f;
                Rekwizyt(g, "concrete_road_barrier_02", "blok betonowy w poprzek drogi", new Vector3(q.x, 0f, q.y), Quaternion.Euler(0f, yaw, 0f), -.03f);
                W.Kolizja(new Vector3(q.x, T.Grunt(q.x, q.y) + .55f, q.y) * K, new Vector3(1.56f, 1.1f, .44f) * K, Quaternion.Euler(0f, yaw, 0f));
            }
        }
        // young pines on the washed-down south talus and at the walls' feet (the forest's own cards: the woods' saplings)
        var rnd = new System.Random(20261209);
        for (int k = 0; k < 40 && Mlodych < 9; k++)
        {
            float th = (float)(rnd.NextDouble() * 2.0 * Math.PI), dd = (float)rnd.NextDouble() * 3.2f - .6f;
            float r = Brzeg(th) + dd, x = SX + r * Mathf.Cos(th), z = SZ + r * Mathf.Sin(th);
            var c = Licz(x, z);
            if (Zmycie(th) < .55f && rnd.NextDouble() < .7) continue;                               // mostly the washed-down side
            if (c.droga && Mathf.Abs(c.t) < RampaPol + 3f && c.sw < dlRampy + 2f) continue;          // not on the ramp
            if (HaldaZwiru(x, z) > -.3f || Halda(Piasek, .62f, x, z) > -.3f) continue;
            if (c.Wglebienie < .3f) continue;
            BraxChampionsLasKladow.Dodatkowe.Add(new BraxChampionsLasKladow.Drzewo { x = x, z = z, y = T.Grunt(x, z) - .05f, karta = k % 2 == 0 ? 7 : 6,
                skala = .9f + 1.3f * (float)rnd.NextDouble(), obrot = (float)rnd.NextDouble() * 180f, odcien = (float)rnd.NextDouble() * 2f - 1f });
            Mlodych++;
        }
    }

    /// <summary>A point d past the floor's edge in the direction th (negative: on the floor).</summary>
    static Vector3 NaDnie(float th, float d) { float r = Brzeg(th) + d; return new Vector3(SX + r * Mathf.Cos(th), 0f, SZ + r * Mathf.Sin(th)); }
    /// <summary>A Poly Haven model at its real size x K, turned by q, its bounds' middle over (x, z), its foot on the ground
    /// (sunk by zanurz); its own colliders off.</summary>
    static void Rekwizyt(Transform g, string slug, string nazwa, Vector3 p, Quaternion q, float zanurz)
    {
        string path = "Assets/Source/Mistrzowie/ArenaLobby/" + slug + "/" + slug + "_1k.gltf";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { BraxBuildQuality.Warn("DO POPRAWKI ZWIROWNIA: brak modelu " + path + " (prepare_arena_lobby_models.py) - bez: " + nazwa); return; }
        var go = PrefabUtility.InstantiatePrefab(src) as GameObject; if (!go) return;
        go.name = "ŻWIROWNIA | " + nazwa + " | Poly Haven " + slug + " CC0, real size"; go.transform.SetParent(g, false);
        p.y = T.Grunt(p.x, p.z) + zanurz;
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
