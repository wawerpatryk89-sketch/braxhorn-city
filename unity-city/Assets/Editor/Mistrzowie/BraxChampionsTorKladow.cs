using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using W = BraxWnetrzaKit;

/// <summary>THE BRAXHORN QUAD TRACK (owner 24.11.2026 11:31-11:45: "tor do kładów gdzieś z boku ... jakiś zajebisty", "Zrób tam,
/// gdzie poleciłeś, zachód", "górki, pagórki, wyskoki", "budkę trzeba zrobić ładną ... minimum 4 kłady"; 14:00-14:04, with his
/// two photos of real tracks: "jakieś zakręty ... weź zobacz jak na internecie jak to wygląda", "w jakichś błotach albo po jakichś
/// lasach", "Coś takiego lasy, górki"; the plan's map accepted 14:20 with "więcej lasu").
/// West of the city, north of the D2 railway hill: a 2.5 km loop the way the owner's photos show them - a narrow track snaking
/// back and forth in hairpins with grass and trees between its loops, on a wooded hill. In the riding order: the start
/// straight (8 m, from the gate past the paddock and the grandstand, no jump - FIM), turn 1, then the WOODS (5 m wide: the
/// GNCC-style cross-country ATV trails): switchbacks up the north face of an 18 m hill (logs, a mud hole), over its top,
/// switchbacks down its south face (a creek), out along its foot through the big MUD PIT; then the MOTOCROSS field (7 m): five
/// bands with an S-bend each and banked hairpins between them - a rhythm double and the big table, whoops and a small table,
/// the step-up and rollers, rollers and a small table, the last big table and a double - and the last corner onto the start
/// straight. Every turn a BERM (the outer edge raised, up to 13 degrees). Trees everywhere off the track: the hill's forest,
/// rows and clumps between the field's loops, a forest wall round the site (BraxChampionsLasKladow). The surface: Poly Haven
/// Muddy Tracks (tyre ruts), its shoulders Brown Mud 02, the mud Aerial Mud 1, the paddock and the road Gravel Ground 01 (no
/// dirt on the owner's list - ZASADY 5.8).
/// The paddock: the rental booth (WYPOŻYCZALNIA KŁADÓW BRAXHORN) with the six quads in their bays (BraxChampionsKlady), the
/// grandstand over the start straight, the start gate, the START / META arch, light masts, the riders' park; the road from the city's north-west corner (the street mouth at x 60, z 935). The lap
/// timer: BraxChampionsTorCzas; the race: BraxChampionsWyscig; the TOP 10 board in the paddock: BraxChampionsTablicaTop. All in
/// nominal metres x K.</summary>
public static class BraxChampionsTorKladow
{
    static float K => BraxClaudeOsiedle.K;
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    internal static string Folder => Out + "/Meshes/TorKladow";

    // ---------------------------------------------------------------- the site (nominal metres)
    public const float X0 = -530f, X1 = 0f, Z0 = 650f, Z1 = 1050f;
    public const float Szer = Start, Pobocze = 1.2f, RimBand = 25f, RimDip = 1.5f, FenceInset = 26f, PlotWschodX = -8f;
    public const float PX0 = -160f, PX1 = -26f, PZ0 = 936f, PZ1 = 1008f;              // the paddock (inside the fence: z 1024)
    // the asphalt road from the city (owner 30.11 01:49 "Ma być dojazd zrobiony z ulicy, idealny"): straight on from road Z935
    // over the X70 junction, across its west sidewalk by a street mouth (layout.TOR_DRIVE_MOUTHS, x 53..60), flush with the
    // city (0.16) to the region's edge (x 0), up to the paddock over the 26 m to it, into the car park
    public const float DrogaZ = 928.5f, DrogaX0 = -26f, DrogaX1 = 53f, DrogaPol = 3.5f, DrogaMiasto = .16f;
    // the car park in the paddock's south-east (owner 01:49 "ma być zrobiony parking dla samochodu, dla tych, co przyjeżdżają")
    public const float ParkingX0 = -58f, ParkingX1 = -26f, ParkingZ0 = 925f, ParkingZ1 = 970f;
    public const float MetaX = -130f, BramkaX = -72f;                                    // the finish line, the start gate
    // the lane from the paddock down to the start (owner 30.11 16:21 "I oczywiście dojazd do mety, nie? Do startu. Musi być
    // też zrobiony"): the road's 7 m and its asphalt, from the paddock's open asphalt by the riders' park, west of the club,
    // straight down to the start straight's shoulder 13 m before the gate (in WYŚCIG's start zone), granite kerbs both sides.
    // (First it ran down beside the car park, 16:33 - it ended at the club's café front and its sign stood on the grass before
    // the glass: owner 16:43 "zero pomyślunku, zero zaplanowania" - moved here, the sign gone)
    public const float WjazdX0 = -88f, WjazdX1 = WjazdX0 + 2f * DrogaPol;
    // the riding widths: the start straight, the motocross field, the woods' trail (owner 30.11 15:44-15:45: "ten tor też za
    // wąski nie może być … jak tam się ścigać", "nie ma szans tam kogoś wyprzedzić i nie wypaść" - they were 8 / 7 / 5 m: one
    // quad (1.2 m) and a half abreast in the woods. Now 14 m at the start (five gate slots of 2.8 m), 12 m on the field (three
    // abreast with room), 8 m in the woods (two abreast); the bends that would bring two parts of the loop closer than 4 m
    // shoulder to shoulder in the woods (8 m on the field: two berms' fills) moved out by 1-4 m)
    public const float Start = 14f, MX = 12f, Las = 8f;
    /// <summary>The woods' trail (not the field or the start): by its riding width, half way between the two.</summary>
    public static bool WLesie(float w) => w < (Las + MX) * .5f;
    // the loop's corners in the riding order (x, z, fillet radius, the width from this corner on): the start straight runs west
    // along z 915 into corner 0; the woods from corner 1 to corner 32, the field from 32 on (the plan of 24.11, v9)
    public static readonly Vector4[] Rogi =
    {
        new Vector4(-266f, 915f, 16f, MX), new Vector4(-266f, 889f, 9f, Las), new Vector4(-318f, 889f, 14f, Las), new Vector4(-334f, 899f, 14f, Las),
        new Vector4(-374f, 899f, 14f, Las), new Vector4(-390f, 889f, 14f, Las), new Vector4(-482f, 889f, 9f, Las), new Vector4(-482f, 871f, 9f, Las),
        new Vector4(-446f, 871f, 14f, Las), new Vector4(-432f, 867f, 14f, Las), new Vector4(-404f, 867f, 14f, Las), new Vector4(-390f, 871f, 14f, Las),
        new Vector4(-326f, 871f, 9f, Las), new Vector4(-326f, 852f, 9f, Las), new Vector4(-452f, 852f, 9f, Las), new Vector4(-452f, 831f, 12f, Las),
        new Vector4(-432f, 814f, 12f, Las), new Vector4(-432f, 790f, 12f, Las), new Vector4(-452f, 770f, 12f, Las), new Vector4(-452f, 750f, 9f, Las),
        new Vector4(-412f, 750f, 12f, Las), new Vector4(-397f, 759f, 12f, Las), new Vector4(-372f, 759f, 12f, Las), new Vector4(-357f, 750f, 12f, Las),
        new Vector4(-334f, 750f, 9f, Las), new Vector4(-334f, 732f, 9f, Las), new Vector4(-396f, 732f, 12f, Las), new Vector4(-406f, 729.5f, 12f, Las),
        new Vector4(-428f, 729.5f, 12f, Las), new Vector4(-438f, 732f, 12f, Las), new Vector4(-452f, 732f, 9f, Las), new Vector4(-452f, 714f, 9f, Las),
        new Vector4(-300f, 714f, 25f, MX), new Vector4(-280f, 700f, 25f, MX), new Vector4(-235f, 700f, 16f, MX), new Vector4(-222f, 712f, 16f, MX),
        new Vector4(-200f, 712f, 16f, MX), new Vector4(-187f, 700f, 16f, MX), new Vector4(-50f, 700f, 21f, MX), new Vector4(-50f, 742f, 21f, MX),
        new Vector4(-170f, 742f, 16f, MX), new Vector4(-183f, 751f, 16f, MX), new Vector4(-205f, 751f, 16f, MX), new Vector4(-218f, 742f, 16f, MX),
        new Vector4(-250f, 742f, 21f, MX), new Vector4(-250f, 784f, 21f, MX), new Vector4(-220f, 784f, 16f, MX), new Vector4(-207f, 775f, 16f, MX),
        new Vector4(-185f, 775f, 16f, MX), new Vector4(-172f, 784f, 16f, MX), new Vector4(-70f, 784f, 21f, MX), new Vector4(-70f, 826f, 21f, MX),
        new Vector4(-172f, 826f, 16f, MX), new Vector4(-185f, 836f, 16f, MX), new Vector4(-207f, 836f, 16f, MX), new Vector4(-220f, 826f, 16f, MX),
        new Vector4(-250f, 826f, 21f, MX), new Vector4(-250f, 868f, 21f, MX), new Vector4(-222f, 868f, 16f, MX), new Vector4(-209f, 860f, 16f, MX),
        new Vector4(-187f, 860f, 16f, MX), new Vector4(-174f, 868f, 16f, MX), new Vector4(-19f, 868f, 16f, MX), new Vector4(-19f, 915f, 16f, Start),
    };

    // ---------------------------------------------------------------- the hill (owner 14:04: "lasy, górki")
    // An 18 m wooded hill in the site's west (its slope a raised cosine, 150 m round), on the land's own lie; it fades out
    // before the site's rim band (the far land meets the site's ground there as before).
    public const float GoraX = -410f, GoraZ = 820f, GoraH = 18f, GoraR = 150f;
    public static float Gora(float x, float z)
    {
        float d = Mathf.Sqrt((x - GoraX) * (x - GoraX) + (z - GoraZ) * (z - GoraZ));
        if (d >= GoraR) return 0f;
        return GoraH * .5f * (1f + Mathf.Cos(Mathf.PI * d / GoraR)) * Smooth(0f, RimBand + 12f, DoKrawedzi(x, z));
    }
    /// <summary>The land's own lie inside the site: the far land and the hill.</summary>
    public static float Naturalna(float x, float z) => BraxChampionsHorizon.FarHeight(x, z) + Gora(x, z);

    // ---------------------------------------------------------------- the obstacles
    public enum Typ { Stol, Podwojna, Schodek, Fale, Muldy, Gorka, Brod, Bloto, Klody }
    public struct Przeszkoda
    {
        public int prosta; public float od; public Typ typ; public float h; public int n;
        public float s0, dl;                                       // set from the centre line: its start along the loop, its length
        public Przeszkoda(int prosta, float od, Typ typ, float h, int n = 0) { this.prosta = prosta; this.od = od; this.typ = typ; this.h = h; this.n = n; s0 = 0f; dl = 0f; }
    }
    public const float KlodaOdstep = 2.4f, KlodaR = .2f;           // logs 0.4 m thick, 2.4 m apart, each on its dirt ramps
    // the straight i runs from corner i to corner i+1; od = metres from the straight's start
    public static readonly Przeszkoda[] Przeszkody =
    {
        // the woods
        new Przeszkoda(1, 12f, Typ.Klody, .38f, 2),       // into the woods: two logs across the trail
        new Przeszkoda(5, 30f, Typ.Bloto, .35f, 18),      // a mud hole on the north face (18 m, 0.35 m deep)
        new Przeszkoda(11, 20f, Typ.Klody, .38f, 1),      // a log
        new Przeszkoda(13, 70f, Typ.Klody, .38f, 3),      // three logs on the climb to the top
        new Przeszkoda(25, 15f, Typ.Brod, .8f),           // the creek on the south face: an 18 m dip, 0.8 m, water 0.42 m deep
        new Przeszkoda(31, 40f, Typ.Bloto, .3f, 26),      // the big mud pit along the hill's foot (owner 24.11 12:57)
        new Przeszkoda(31, 85f, Typ.Fale, .6f, 3),        // rollers out of the woods
        // the motocross field
        // Two built-up, rollable jumps. Keep the run-in and braking area empty.
        new Przeszkoda(37, 30f, Typ.Stol, 4.2f),
        new Przeszkoda(39, 14f, Typ.Podwojna, 2.1f),
        new Przeszkoda(39, 56f, Typ.Stol, 1.3f),
        new Przeszkoda(49, 9f, Typ.Schodek, 1.5f),
        new Przeszkoda(49, 49f, Typ.Muldy, .44f, 4),
        new Przeszkoda(51, 11f, Typ.Podwojna, 2.1f),
        new Przeszkoda(51, 45f, Typ.Stol, 1.3f),
        new Przeszkoda(61, 38f, Typ.Stol, 4.8f),
    };
    public const float WodaGlebokosc = .42f;

    // (the freestyle zone - three FMX kickers and their dirt landings north of the start straight - removed: owner 30.11
    // 15:36-15:38 "po co te rampy żeby sobie wyskoczyć i co dalej? Przecież to sensu nie ma … zajebisty tor, opony na
    // zakrętach", the removal list answered "Go". The tricks (OBRÓT, SALTO) stay on the track's own jumps.)

    // ---------------------------------------------------------------- the centre line: fillets, sampled every 0.5 m
    public sealed class Os
    {
        public float[] x, z, tx, tz, kr, s, w; public float dlugosc;     // w: the riding width there (smoothed over 16 m)
        public float[] prostaOd, prostaDo;                           // each straight's s range
        public int N => x.Length;
    }
    static Os os;
    static Przeszkoda[] ulozone;
    /// <summary>The obstacles placed on the loop (their s0 and length).</summary>
    public static Przeszkoda[] Ulozone { get { Linia(); return ulozone; } }
    public static Os Linia()
    {
        if (os != null) return os;
        int n = Rogi.Length;
        var px = new List<float>(); var pz = new List<float>(); var pk = new List<float>(); var pw = new List<float>();
        var prostaOd = new float[n]; var prostaDo = new float[n];
        // tangent points of each corner's fillet
        var t1 = new Vector2[n]; var t2 = new Vector2[n]; var ctr = new Vector2[n]; var a0 = new float[n]; var da = new float[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 a = P(Rogi[(i + n - 1) % n]), b = P(Rogi[i]), c = P(Rogi[(i + 1) % n]); float R = Rogi[i].z;
            var d1 = (b - a).normalized; var d2 = (c - b).normalized;
            float ang = (float)Math.Acos(Mathf.Clamp(Vector2.Dot(d1, d2), -1f, 1f));
            float t = R * Mathf.Tan(ang * .5f);
            t1[i] = b - d1 * t; t2[i] = b + d2 * t;
            float cross = d1.x * d2.y - d1.y * d2.x;
            var nrm = new Vector2(-d1.y, d1.x) * Mathf.Sign(cross);
            ctr[i] = t1[i] + nrm * R;
            a0[i] = Mathf.Atan2(t1[i].y - ctr[i].y, t1[i].x - ctr[i].x);
            float a1 = Mathf.Atan2(t2[i].y - ctr[i].y, t2[i].x - ctr[i].x);
            da[i] = Mathf.DeltaAngle(a0[i] * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
        }
        float s = 0f; const float krok = .5f;
        float wr = 0f;
        void Dodaj(Vector2 p, float k) { px.Add(p.x); pz.Add(p.y); pk.Add(k); pw.Add(wr); }
        for (int i = 0; i < n; i++)
        {
            // the arc of corner i (curvature + for a left turn: x east, z north, left = counter-clockwise)
            float R = Rogi[i].z, len = Mathf.Abs(da[i]) * R; int m = Mathf.Max(2, Mathf.CeilToInt(len / krok)); wr = Rogi[i].w;
            for (int k = 0; k < m; k++) { float a = a0[i] + da[i] * k / m; Dodaj(ctr[i] + R * new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Mathf.Sign(da[i]) / R); }
            s += len;
            // the straight to corner i+1
            var b = t2[i]; var c = t1[(i + 1) % n]; float L = Vector2.Distance(b, c);
            // Touching fillets share one tangent point. A second row produces a vertical seam.
            int q = L < .01f ? 0 : Mathf.Max(1, Mathf.CeilToInt(L / krok));
            prostaOd[i] = s; prostaDo[i] = s + L;
            for (int k = 0; k < q; k++) Dodaj(Vector2.Lerp(b, c, k / (float)q), 0f);
            s += L;
        }
        var o = new Os { x = px.ToArray(), z = pz.ToArray(), kr = pk.ToArray(), prostaOd = prostaOd, prostaDo = prostaDo };
        // the width from its corners, changing over 16 m (the trail narrows into the woods, widens out of them)
        { int N0 = pw.Count, ww = 16; o.w = new float[N0]; for (int i = 0; i < N0; i++) { float sum = 0f; for (int k = -ww; k <= ww; k++) sum += pw[(i + k + N0) % N0]; o.w[i] = sum / (2 * ww + 1); } }
        int N = o.x.Length; o.s = new float[N]; o.tx = new float[N]; o.tz = new float[N];
        for (int i = 1; i < N; i++) o.s[i] = o.s[i - 1] + Mathf.Sqrt((o.x[i] - o.x[i - 1]) * (o.x[i] - o.x[i - 1]) + (o.z[i] - o.z[i - 1]) * (o.z[i] - o.z[i - 1]));
        o.dlugosc = o.s[N - 1] + Mathf.Sqrt((o.x[0] - o.x[N - 1]) * (o.x[0] - o.x[N - 1]) + (o.z[0] - o.z[N - 1]) * (o.z[0] - o.z[N - 1]));
        for (int i = 0; i < N; i++)
        {
            int a = (i + N - 1) % N, b = (i + 1) % N; float dx = o.x[b] - o.x[a], dz = o.z[b] - o.z[a], l = Mathf.Sqrt(dx * dx + dz * dz);
            o.tx[i] = dx / l; o.tz[i] = dz / l;
        }
        // the smoothed curvature (the berms rise over ~10 m before a turn and fall after it)
        var sk = new float[N]; int w = 20;
        for (int i = 0; i < N; i++) { float sum = 0f; for (int k = -w; k <= w; k++) sum += o.kr[(i + k + N) % N]; sk[i] = sum / (2 * w + 1); }
        o.kr = sk;
        // the straights' s from the arcs' lengths (recomputed on the sampled line)
        for (int i = 0; i < n; i++) { o.prostaOd[i] = Mathf.Min(prostaOd[i], o.dlugosc); o.prostaDo[i] = Mathf.Min(prostaDo[i], o.dlugosc); }
        os = o;
        ulozone = new Przeszkoda[Przeszkody.Length];
        for (int i = 0; i < Przeszkody.Length; i++)
        {
            var p = Przeszkody[i]; p.s0 = o.prostaOd[p.prosta] + p.od; p.dl = Dlugosc(p);
            if (p.s0 + p.dl > o.prostaDo[p.prosta] - 6f) throw new InvalidOperationException("quad track: obstacle " + i + " runs into a turn");
            if (i > 0 && p.s0 < ulozone[i-1].s0 + ulozone[i-1].dl + 2f)
                throw new InvalidOperationException("Quad Park: nakładające się przeszkody " + i);
            if (DuzaRampa(p) && (p.od < 30f || o.prostaDo[p.prosta] - p.s0 - p.dl < 30f))
                throw new InvalidOperationException("Quad Park: za mało miejsca przy rampie " + i);
            ulozone[i] = p;
        }
        return os;
    }
    static Vector2 P(Vector4 r) => new Vector2(r.x, r.y);

    // Distances in plan metres. The take-off and landing are part of the ridden mesh.
    public static bool DuzaRampa(Przeszkoda p) => p.typ == Typ.Stol && p.h >= 4f;
    public static float Najazd(Przeszkoda p) => p.h >= 4.5f ? 20f : 17f;
    public static float Korona(Przeszkoda p) => p.h >= 4.5f ? 11.5f : 10.5f;
    public static float Zeskok(Przeszkoda p) => p.h >= 4.5f ? 19f : 17f;
    public static float Dlugosc(Przeszkoda p)
    {
        switch (p.typ)
        {
            case Typ.Stol: return DuzaRampa(p) ? Najazd(p) + Korona(p) + Zeskok(p) : p.h >= 1.8f ? 8f + 16f + 11f : 6f + 9f + 8f;
            case Typ.Podwojna: return 6f + .4f + 5f + 4f + 5f + .4f + 8f;
            case Typ.Schodek: return 4.5f + 22f + 9f;
            case Typ.Fale: return p.n * 9f;
            case Typ.Muldy: return p.n * 4.5f;
            case Typ.Gorka: return 40f + 8f + 18f;
            case Typ.Brod: return 18f;
            case Typ.Bloto: return p.n > 0 ? p.n : 26f;
            case Typ.Klody: return (Mathf.Max(1, p.n) - 1) * KlodaOdstep + 2f;
        }
        return 0f;
    }
    // a take-off face: a rounded toe, then straight to a sharp lip (a real jump's kick)
    static float Rampa(float x) { const float toe = .3f; x = Mathf.Clamp01(x); float y = x < toe ? x * x / (2f * toe) : x - toe * .5f; return y / (1f - toe * .5f); }
    // a landing / a back face: smooth at both ends
    static float Esa(float x) { x = Mathf.Clamp01(x); return x * x * x * (x * (x * 6f - 15f) + 10f); }
    static float Jeden(Przeszkoda p, float t)
    {
        if (t <= 0f || t >= p.dl) return 0f;
        switch (p.typ)
        {
            case Typ.Stol:
            {
                bool duzy = p.h >= 1.8f; float up = duzy ? 8f : 6f, top = duzy ? 16f : 9f, dn = duzy ? 11f : 8f;
                if (DuzaRampa(p))
                {
                    up = Najazd(p); top = Korona(p); dn = Zeskok(p);
                    // Tangent take-off after a progressive compression zone. The deck
                    // remains rideable for a slow quad. The reverse slope eases out.
                    if (t < up)
                    {
                        const float toe = .12f;
                        float a = t / up;
                        return p.h * (a < toe ? a*a/(2f*toe) : a-toe*.5f)/(1f-toe*.5f);
                    }
                    if (t < up + top) return p.h;
                    float q = (t - up - top) / dn;
                    return p.h * (1f - Smooth(0f, 1f, q));
                }
                if (t < up) return p.h * Rampa(t / up);
                if (t < up + top) return p.h;
                return p.h * (1f - Esa((t - up - top) / dn));
            }
            case Typ.Podwojna:
            {
                // the take-off (6 m, ~18 deg to its lip), its back (5 m), a 4 m gap, the second's face (5 m), the landing (8 m, ~22 deg)
                float a = 6f, b = a + .4f, c = b + 5f, d = c + 4f, e = d + 5f, f = e + .4f;
                if (t < a) return p.h * Rampa(t / a);
                if (t < b) return p.h;
                if (t < c) return p.h * (1f - Esa((t - b) / 5f));
                if (t < d) return 0f;
                if (t < e) return p.h * Esa((t - d) / 5f);
                if (t < f) return p.h;
                return p.h * (1f - Esa((t - f) / 8f));
            }
            case Typ.Schodek:
                if (t < 4.5f) return p.h * Rampa(t / 4.5f);
                if (t < 26.5f) return p.h;
                return p.h * (1f - Esa((t - 26.5f) / 9f));
            case Typ.Fale: return p.h * .5f * (1f - Mathf.Cos(2f * Mathf.PI * t / 9f));
            case Typ.Muldy: return p.h * .5f * (1f - Mathf.Cos(2f * Mathf.PI * t / 4.5f));
            case Typ.Gorka:
                if (t < 40f) return p.h * Esa(t / 40f);
                if (t < 48f) return p.h;
                return p.h * (1f - Esa((t - 48f) / 18f));
            case Typ.Brod: return -p.h * .5f * (1f - Mathf.Cos(2f * Mathf.PI * t / 18f));
            case Typ.Bloto: return -p.h * (t < 4f ? Esa(t / 4f) : t > p.dl - 4f ? 1f - Esa((t - p.dl + 4f) / 4f) : 1f);   // in 4 m, flat, out 4 m
            case Typ.Klody:
            {
                // each log on its dirt ramps: a 2 m bump to the log's top (the ray-cast wheel rolls over it, the log lies on it)
                float h = 0f;
                for (int k = 0; k < Mathf.Max(1, p.n); k++) { float d = Mathf.Abs(t - 1f - k * KlodaOdstep); if (d < 1f) h = Mathf.Max(h, p.h * .5f * (1f + Mathf.Cos(Mathf.PI * d))); }
                return h;
            }
        }
        return 0f;
    }
    /// <summary>The obstacles' height over the track's base at s.</summary>
    public static float Profil(float s)
    {
        Linia(); float h = 0f;
        foreach (var p in ulozone) h += Jeden(p, s - p.s0);
        return h;
    }

    // ---------------------------------------------------------------- heights
    static float[] baza;                                            // the base along the line: the land's lie, smoothed (80 m)
    static float paddockY = float.NaN;
    public static float PaddockY { get { if (float.IsNaN(paddockY)) paddockY = Naturalna((PX0 + PX1) * .5f, (PZ0 + PZ1) * .5f) + .05f; return paddockY; } }
    static float Baza(int i)
    {
        if (baza != null) return baza[i];
        var o = Linia(); int N = o.N; var raw = new float[N];
        for (int k = 0; k < N; k++) raw[k] = Naturalna(o.x[k], o.z[k]);
        // the start straight in front of the paddock at the paddock's own level
        for (int k = 0; k < N; k++) if (o.z[k] > 905f && o.x[k] > -260f && o.x[k] < -40f) raw[k] = PaddockY - .1f;
        baza = new float[N]; int w = 50;                             // +-25 m (0.5 m samples), a cosine window: the track climbs the hill
        for (int k = 0; k < N; k++)
        {
            float sum = 0f, ws = 0f;
            for (int j = -w; j <= w; j++) { float q = .5f * (1f + Mathf.Cos(Mathf.PI * j / w)); sum += raw[(k + j + N) % N] * q; ws += q; }
            baza[k] = sum / ws;
        }
        return baza[i];
    }
    public static int Indeks(float s) { var o = Linia(); s = ((s % o.dlugosc) + o.dlugosc) % o.dlugosc; int lo = 0, hi = o.N - 1; while (lo < hi) { int m = (lo + hi + 1) / 2; if (o.s[m] <= s) lo = m; else hi = m - 1; } return lo; }
    /// <summary>The berm: tan of the bank at sample i (+ the outer edge is to the right for a left turn).</summary>
    static float Przechyl(int i)
    {
        var o = Linia(); float k = o.kr[i];
        // Ease the outside of the last berm before the two verges converge.
        float end = Smooth(895f, 912f, o.z[i]) * Smooth(-54f, -30f, o.x[i]);
        return Mathf.Sign(k) * Mathf.Tan(13f * Mathf.Deg2Rad) * Mathf.Clamp01(Mathf.Abs(k) * 18f) * (1f - .88f * end);
    }
    /// <summary>The speed a turn at the line's sample i holds (m/s: its radius, its berm's bank, the tyres' grip).</summary>
    public static float VZakretu(int i)
    {
        var o = Linia(); float kr = Mathf.Abs(o.kr[i]), tb = Mathf.Abs(Przechyl(i));
        return kr > 1e-4f ? Mathf.Min(VProsta, Mathf.Sqrt(9.81f * (MuWyscigu + tb) / Mathf.Max(.2f, 1f - MuWyscigu * tb) / kr)) : VProsta;
    }
    /// <summary>The race's riding speed (m/s) at the line's sample i (ProfilWyscigu: the turns, the obstacles, the braking).</summary>
    public static float VNaLinii(int i)
    {
        var o = Linia(); var pr = ProfilWyscigu(); int n = pr.v.Length; float sG = o.s[IndeksBramki()];
        return pr.v[Mathf.RoundToInt((((o.s[i] - sG) % o.dlugosc) + o.dlugosc) % o.dlugosc / KrokWyscigu) % n];
    }
    /// <summary>The riding surface at sample i, u metres to the left of the centre line (the shoulders continue it).</summary>
    public static float Tor(int i, float u)
    {
        var o = Linia(); float b = Przechyl(i);
        return Baza(i) + Profil(o.s[i]) + Mathf.Abs(b) * (o.w[i] * .5f - Mathf.Sign(b) * u);
    }

    // the nearest centre-line sample (a 6 m grid of the samples)
    static Dictionary<long, List<int>> siatka;
    static long Klucz(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
    public static bool Najblizszy(float x, float z, float zasieg, out int idx, out float u)
    {
        var o = Linia();
        if (siatka == null)
        {
            siatka = new Dictionary<long, List<int>>();
            for (int i = 0; i < o.N; i++) { long kk = Klucz(Mathf.FloorToInt(o.x[i] / 6f), Mathf.FloorToInt(o.z[i] / 6f)); if (!siatka.TryGetValue(kk, out var l)) siatka[kk] = l = new List<int>(); l.Add(i); }
        }
        idx = -1; u = 0f; float bd = zasieg * zasieg; int r = Mathf.CeilToInt(zasieg / 6f), cx0 = Mathf.FloorToInt(x / 6f), cz0 = Mathf.FloorToInt(z / 6f);
        for (int a = -r; a <= r; a++)
            for (int b = -r; b <= r; b++)
            {
                if (!siatka.TryGetValue(Klucz(cx0 + a, cz0 + b), out var l)) continue;
                foreach (int i in l) { float dx = x - o.x[i], dz = z - o.z[i], d = dx * dx + dz * dz; if (d < bd) { bd = d; idx = i; } }
            }
        if (idx < 0) return false;
        u = (x - o.x[idx]) * -o.tz[idx] + (z - o.z[idx]) * o.tx[idx];           // the left normal (-tz, tx)
        return true;
    }
    public static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3f - 2f * t); }
    public static float DoKrawedzi(float x, float z) => Mathf.Min(Mathf.Min(x - X0, X1 - x), Mathf.Min(z - Z0, Z1 - z));
    public static bool WTorze(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    public static float DoParkingu(float x, float z) { float dx = Mathf.Max(Mathf.Max(ParkingX0 - x, x - ParkingX1), 0f), dz = Mathf.Max(Mathf.Max(ParkingZ0 - z, z - ParkingZ1), 0f); return Mathf.Sqrt(dx * dx + dz * dz); }
    public static float DoPaddocku(float x, float z) { float dx = Mathf.Max(Mathf.Max(PX0 - x, x - PX1), 0f), dz = Mathf.Max(Mathf.Max(PZ0 - z, z - PZ1), 0f); return Mathf.Sqrt(dx * dx + dz * dz); }
    static float wjazdZ0 = float.NaN, wjazdY0;
    /// <summary>The lane's south end: the start straight's shoulder's outer edge, and the riding surface's height there.</summary>
    public static float WjazdZ0
    {
        get
        {
            if (float.IsNaN(wjazdZ0))
            {
                var o = Linia(); int i = NaProstejStartu((WjazdX0 + WjazdX1) * .5f); float brzeg = o.w[i] * .5f + Pobocze;
                wjazdZ0 = o.z[i] + brzeg; wjazdY0 = Tor(i, Mathf.Sign(o.tx[i]) * brzeg);     // the left normal (-tz, tx): north
            }
            return wjazdZ0;
        }
    }
    /// <summary>The lane's asphalt at z: from 1 cm over the shoulder up to the paddock (a 10 cm rise over its 13 m).</summary>
    public static float WjazdY(float z) { float z0 = WjazdZ0; return Mathf.Lerp(wjazdY0 + .01f, PaddockY, Mathf.InverseLerp(z0, PZ0, z)); }
    public static float DoWjazdu(float x, float z) { float dx = Mathf.Max(Mathf.Max(WjazdX0 - x, x - WjazdX1), 0f), dz = Mathf.Max(Mathf.Max(WjazdZ0 - z, z - PZ0), 0f); return Mathf.Sqrt(dx * dx + dz * dz); }
    /// <summary>The road: its height at x (the region's grass 0.21 + 6 cm at the city's end, the paddock at the other), and the
    /// distance across it.</summary>
    public static float Droga(float x, float z, out float od)
    {
        od = x > DrogaX1 ? Mathf.Sqrt((x - DrogaX1) * (x - DrogaX1) + (z - DrogaZ) * (z - DrogaZ)) : x < DrogaX0 ? 99f : Mathf.Abs(z - DrogaZ);
        // flush with the city's paving (0.16) to the region's edge (x 0), up to the paddock over the 26 m to it
        // Linear middle section with two 5.2 m easements. Zero grade at both ends.
        float t = Mathf.Clamp01(-x / -DrogaX0);
        float u = t < .20f ? t*t/.32f : t > .80f ? 1f-(1f-t)*(1f-t)/.32f : (t-.1f)/.8f;
        return Mathf.Lerp(DrogaMiasto, PaddockY, u);
    }

    /// <summary>The site's ground at (x, z), nominal: the land's own lie, the paddock flat, the road's bed, the track's
    /// embankments and cuts (1:1.6 fill, 1:1 cut), under the riding surface 0.35 m down, at the rim 1.5 m under the far land.</summary>
    public static float Grunt(float x, float z) => Grunt(x, z, out _);
    /// <summary>The ground, and how far it is from the land's own lie there (the fill and the cut of the track: bare earth).</summary>
    public static float Grunt(float x, float z, out float ziemia) => Grunt(x, z, out ziemia, true);
    /// <summary>The ground; bunkier false: without the classics' bunker's forest road (the bunker lays its line on this).</summary>
    public static float Grunt(float x, float z, out float ziemia, bool bunkier) => Grunt(x, z, out ziemia, bunkier, true);
    /// <summary>9.12 zwirownia false: without the old gravel pit in the forest (BraxChampionsZwirownia lays its own ground on
    /// this ground's cells' corners).</summary>
    public static float Grunt(float x, float z, out float ziemia, bool bunkier, bool zwirownia)
    {
        float h = Naturalna(x, z);
        ziemia = -1f;
        float dp = DoPaddocku(x, z);
        // the paddock's and the car park's slabs: under them 0.3 m down; round them the grass up to 6 cm under their edge (it
        // had dropped 0.3 m at their edges: a dark 30 cm band of the slabs' skirts along the start straight - 30.11 16:40)
        if (dp < 14f) h = dp <= 0f ? PaddockY - .3f : Mathf.Lerp(PaddockY - .06f, h, Smooth(0f, 14f, dp));
        float dk = DoParkingu(x, z);                                     // the car park's slab south of the paddock
        if (dk < 8f) h = dk <= 0f ? Mathf.Min(h, PaddockY - .3f) : Mathf.Lerp(PaddockY - .06f, h, Smooth(0f, 8f, dk));
        float y = Droga(x, z, out float dr);
        // at the city's edge (x 0) down to its grass, where the far land is pressed (along the road): no step, no gap
        if (dr <= PasDrogi && x > -15f) h = Mathf.Lerp(.19f, h, Smooth(0f, 15f, -x));
        // under the road and its kerbs: always under its asphalt (owner 30.11 16:20 "to coś na drodze, ten pasek niepotrzebny":
        // the city's edge above, applied after this, lifted the grass to 0.19 over the road at 0.16 - a band of grass across it)
        if (dr < DrogaPol + 1f + 8f) h = Mathf.Lerp(Mathf.Min(h, y - .3f), h, Smooth(0f, 8f, dr - DrogaPol - 1f));
        // the lane to the start: under its asphalt, and round it the grass brought up to its edge over 4 m (no slab's step)
        float dw = DoWjazdu(x, z);
        if (dw < 4f)
        {
            float yw = WjazdY(Mathf.Clamp(z, WjazdZ0, PZ0));
            h = dw <= 0f ? Mathf.Min(h, yw - .3f) : Mathf.Lerp(yw - .06f, h, Smooth(0f, 4f, dw));
        }
        if (Najblizszy(x, z, 26f, out int i, out float u))
        {
            float e = Mathf.Abs(u), brzeg = Linia().w[i] * .5f + Pobocze, nat = h;
            if (e <= brzeg) h = Tor(i, u) - .35f;
            else
            {
                // the fill 1:1.25 (a jump's, a berm's side), the cut 1:1 (the ford's banks): built of earth, so they read as jumps;
                // on a turn's outside with its tyre wall a level ledge first, at the track's height (owner 30.11 16:04 "Skoro
                // trasa jest wyżej?" - the wall had stood at the fill's foot, below the track), then the fill
                // (7.12: beside the road no ledge - it lay over the road's verge and kerb - and the fill never over the verge)
                float polka = BraxChampionsOponyKladow.Polka(i, u) * Smooth(DrogaWolne + 1f, DrogaWolne + DrogaPolka, dr);
                float he = Tor(i, Mathf.Sign(u) * brzeg) - .1f, dd = Mathf.Max(0f, e - brzeg - polka);
                h = he + Mathf.Clamp(h - he, -dd / 1.25f, dd / 1.0f);
                if (dr < DrogaWolne + DrogaSkarpa) h = Mathf.Min(h, y - .30f + Mathf.Max(0f, dr - DrogaWolne));
            }
            ziemia = Mathf.Max(Mathf.Abs(h - nat) - .2f, brzeg + 1.5f - e);
        }
        if (dr > PasDrogi) h -= RimDip * (1f - Smooth(0f, RimBand, DoKrawedzi(x, z)));   // under the far land at the rim (not at the road)
        if (dr <= DrogaPol + 2.5f) h = Mathf.Min(h, y - .40f);
        if (bunkier)                                                     // the classics' bunker's forest road (owner 24.11 23:13)
        {
            float hb = BraxChampionsBunkier.Grunt(x, z, h);
            if (!float.IsNaN(hb)) h = hb;
        }
        if (zwirownia)                                                   // the old gravel pit in the forest (ustawki, 9.12)
        {
            float hz = BraxChampionsZwirownia.Grunt(x, z, h);
            if (!float.IsNaN(hz)) h = hz;
        }
        // Apply these limits AFTER the track fill. The former bank pushed through
        // the south parking lane and left a step at the last two shoulder stations.
        if (x >= ParkingX1 && x <= 0f && dr <= DrogaWolne + .001f)
        {
            if (dr > DrogaWolne - .01f) h = SkrajDrogi(x);
            else h = Mathf.Min(h, y - .30f);
        }
        if (x >= ParkingX0 - 3f && x < ParkingX1 && z >= ParkingZ0 - 3f && z <= ParkingZ1)
        {
            float d = Mathf.Max(0f, Mathf.Max(ParkingX0 - x, ParkingZ0 - z));
            h = Mathf.Min(h, PaddockY - .08f + .25f * d);
        }
        return h;
    }
    // The edge is shared with the terrain sampled every 2.5 m. Match its linear
    // interpolation and insert a row at every half station in the gravel too.
    static float SkrajDrogi(float x) => Droga(x, DrogaZ, out _) + .03f;
    static float SkrajSiatki(float x)
    {
        float a = Mathf.FloorToInt(x / 2.5f) * 2.5f;
        return Mathf.Lerp(SkrajDrogi(a), SkrajDrogi(a + 2.5f), (x - a) / 2.5f);
    }
    /// <summary>7.12 the far land's surface (as it is drawn, with the press set) over the road from the city and its verges,
    /// every metre: the points where it is not at least 5 cm under the asphalt, the most and where.</summary>
    public static int DalekiLadNadDroga(out float maks, out Vector2 gdzie)
    {
        int n = 0; maks = 0f; gdzie = Vector2.zero;
        for (float x = DrogaX1; x >= ParkingX1; x -= 1f)
            for (float o = -DrogaWolne; o <= DrogaWolne + 1e-3f; o += 1f)
            {
                float lad = BraxChampionsHorizon.Lad(x, DrogaZ + o);
                if (float.IsNegativeInfinity(lad)) continue;
                float nad = lad - (Droga(x, DrogaZ, out _) - .05f);
                if (nad > 0f) { n++; if (nad > maks) { maks = nad; gdzie = new Vector2(x, DrogaZ + o); } }
            }
        return n;
    }

    /// <summary>For BraxChampionsHorizon.Height: inside the site the far land goes 1 m under its ground (not in the rim band,
    /// except along the road).</summary>
    public static float Docisk(float x, float z)
    {
        if (!WTorze(x, z)) return float.PositiveInfinity;
        Droga(x, z, out float dr);
        // A coarse triangle spans several fine terrain cells. Keep its corners beneath
        // the approach, including the turn within the western rim of the site.
        if (BraxChampionsBunkier.Najblizszy(x, z, 36f, out _, out float bok, out float poziom) && Mathf.Abs(bok) < 36f)
            return Mathf.Min(Grunt(x, z) - 1f, poziom - 1.5f);
        if (DoKrawedzi(x, z) < RimBand && dr > PasDrogi) return float.PositiveInfinity;
        // 7.12 the road from the city: round it under the road's lowest point (a cell's corner at the ground's height - 1 m
        // beside a road that lies lower lifted the cell over the asphalt)
        if (DoDrogi(x, z) <= DociskDrogi) return Mathf.Min(Grunt(x, z) - 1f, DrogaMiasto - 1.5f);
        // round the classics' bunker under its floor: no cell of the far land crosses the cut, the tunnel or the hall
        if (BraxChampionsBunkier.Strefa(x, z)) return Mathf.Min(Grunt(x, z) - 1f, BraxChampionsBunkier.Podloga - 1.5f);
        // 9.12 round the old gravel pit under its floor: no cell of the far land crosses the pit
        if (BraxChampionsZwirownia.Strefa(x, z)) return Mathf.Min(Grunt(x, z) - 1f, BraxChampionsZwirownia.Dno - 1.5f);
        return Grunt(x, z) - 1f;
    }

    // ---------------------------------------------------------------- materials
    internal static Material trawaWyspy, asfalt, kraweznik, niebieski, terrazzo, okladzina, marmurBlat, skora, dachTrybuny, panelTrybuny, betonTrybuny, sufitTrybuny;
    internal static Material nawierzchnia, pobocze, trawa, szuter, woda, beton, drewno, stal, czern, zloto, biel, pomarancz, czerwien, szyba, led, bloto, kora, sciolka;
    static void Materialy()
    {
        // owner 30.11 15:38 ("to ma być zajebisty tor"): the riding surface read brick red (the scan's own mean sRGB 80,48,28) -
        // taken to a dark chocolate earth (the ruts kept), as a worked MX track's soil
        nawierzchnia = BraxChampionsFoundation.SourceMaterial("tor_kladow_koleiny", "muddy_tracks", 2.25f, new Color(.95f, 1.08f, 1.25f));
        pobocze = BraxChampionsFoundation.SourceMaterial("tor_kladow_pobocze", "brown_mud_02", 1.3f, new Color(1.12f, 1.0f, .86f));   // warm packed earth
        szuter = BraxChampionsFoundation.SourceMaterial("tor_kladow_szuter", "gravel_ground_01", 3.0f, Color.white);
        // one asphalt from the city's kerb to the bunker's gate (owner 30.11 16:11 "Dojazd jest z głównej drogi, wszystko …
        // idealnie"): the road, the paddock, the car park and the bunker's road all Asphalt Pit Lane at its real 2 m - the city's
        // Clean Asphalt drawn 2.1 m read as a flat grey sheet next to it
        // Use the same black road surface and the same unscaled plan UVs all the way from the street.
        asfalt = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/asphalt.mat");
        if (!asfalt) asfalt = BraxChampionsFoundation.SourceMaterial("tor_kladow_asfalt", "asphalt_track", 2.0f, Color.white);
        kraweznik = BraxChampionsFoundation.SourceMaterial("tor_kladow_kraweznik", "granite_tile_03", 1.0f, Color.white);
        dachTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_dach", "corrugated_iron_02", 2.7f, new Color(.72f, .725f, .78f));   // the grandstand's roof: ribbed steel
        // owner 30.11 15:07 (the review photos: "wykończenie … elewacje"): the grandstand's cheek walls and the band that carries
        // its name - the Quad Park's graphite facade panels with their joints
        panelTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_panel", "concrete_tile_facade", 2.09f, new Color(1.12f, 1.12f, 1.12f));
        // 9.12 (owner 14:42: "Tam ta trybuna nie jest zła, tylko trochę tych tekstur dodaj"): the tiers cast as a stadium's are -
        // smooth precast concrete with its formwork joints and tie holes (Poly Haven Concrete Wall 009; the floor slab's blotchy
        // concrete read as marble on the risers); the roof's timber soffit a light planked one that shows under the roof's shade
        // (the dark panelled wood read as a black sheet)
        betonTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_beton", "concrete_wall_009", 2.4f, Color.white);
        sufitTrybuny = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_sufit", "hinoki_planks", 1.6f, new Color(.93f, .88f, .8f));
        trawaWyspy = BraxChampionsFoundation.SourceMaterial("tor_kladow_wyspa_trawa", "sparse_grass", 2.0f, Color.white);
        niebieski = BraxChampionsHarbour.Surface("tor_kladow_niebieski", new Color(.05f, .28f, .66f), .6f, 0f);   // the disabled bays' paint
        terrazzo = BraxChampionsFoundation.SourceMaterial("tor_kladow_biuro_terrazzo", "terrazzo_tiles", 1.2f, Color.white);
        okladzina = BraxChampionsFoundation.SourceMaterial("tor_kladow_biuro_okladzina", "hinoki_planks", 1.89f, Color.white);
        marmurBlat = BraxChampionsFoundation.SourceMaterial("tor_kladow_biuro_marmur", "marble_01", 1.5f, Color.white);
        skora = BraxChampionsFoundation.SourceMaterial("tor_kladow_biuro_skora", "brown_leather", .8f, Color.white);
        trawa = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/grass.mat");
        if (!trawa) trawa = BraxChampionsFoundation.SourceMaterial("tor_kladow_trawa", "sparse_grass", 2.0f, Color.white);
        beton = BraxChampionsFoundation.SourceMaterial("tor_kladow_beton", "concrete_floor_02", 2.0f, new Color(1.05f, 1.04f, 1.02f));
        drewno = BraxChampionsFoundation.SourceMaterial("tor_kladow_budka_drewno", "dark_paneled_wood", 1.2f, Color.white);
        woda = BraxChampionsHarbour.Surface("tor_kladow_brod_woda", new Color(.20f, .19f, .13f, .86f), .03f, 0f, null, true);   // muddy water
        // (owner 30.11 01:15 "wszystko ma być wykończone prawdziwą teksturą": the steel and the black steel no plain colours - the
        // region's brushed metal scan, galvanised grey and black powder coat)
        stal = BraxChampionsFoundation.LibraryMetal("tor_kladow_stal", new Color(.62f, .64f, .67f));
        czern = BraxChampionsFoundation.LibraryMetal("tor_kladow_czern", new Color(.13f, .13f, .14f));   // graphite (audit 30.11: at .07 its brushed metal was a black void)
        zloto = BraxChampionsFoundation.LibraryMetal("tor_kladow_zloto", new Color(.93f, .74f, .34f));               // brushed brass (the marks, the gold letters)
        biel = BraxChampionsHarbour.Surface("tor_kladow_biel", new Color(.92f, .92f, .90f), .6f, 0f);
        pomarancz = BraxChampionsFoundation.SourceMaterial("tor_kladow_pomarancz", "leather_white", .5f, new Color(1f, .42f, .04f));   // orange lacquer (owner 30.11 06:39: every surface a material)
        czerwien = BraxChampionsFoundation.SourceMaterial("tor_kladow_czerwien", "leather_white", .5f, new Color(.78f, .08f, .06f));
        szyba = BraxChampionsHarbour.Surface("tor_kladow_szyba", new Color(.10f, .13f, .16f, .55f), .05f, .1f, null, true);
        led = BraxChampionsFoundation.LibraryMetal("tor_kladow_led", new Color(.95f, .94f, .9f));   // the lamps' lenses: white, not glowing (the owner's rule; audit 30.11)
        bloto = BraxChampionsFoundation.SourceMaterial("tor_kladow_bloto", "aerial_mud_1", 8f, new Color(1.06f, .86f, .68f));   // dark wet mud, its ruts (8 m), warmed to the track's brown
        kora = BraxChampionsFoundation.SourceMaterial("tor_kladow_kora", "pine_bark", 2f, Color.white);   // the logs' pine bark (2 m)
        // the pine forest's floor (owner 30.11 15:38 "zajebisty tor"): Forest Ground 03 - pine needles, twigs and soil (2 m); the
        // old Forest Floor was a beech wood's orange autumn leaves under pines. Taken down to the shade of a pine wood
        sciolka = BraxChampionsFoundation.SourceMaterial("tor_kladow_sciolka", "forrest_ground_03", 2.0f, new Color(.74f, .71f, .66f));
    }

    // ---------------------------------------------------------------- the build
    public static int Trojkaty, Przeszkod, Kolizje, Klady;
    /// <summary>2.12: Zbuduj added its press to BraxChampionsHorizon.Docisk (a function, not saved with the scene -
    /// BraxChampionsBuild's part 2 composes the same press again in its own Unity process).</summary>
    public static bool DociskUstawiony;
    public static float Dlugosc() => Linia().dlugosc;
    /// <summary>The whole site under parent (or the scene's root); after the villas, before the far land (it joins the press).</summary>
    public static Transform Zbuduj(Transform parent)
    {
        Materialy();
        Directory.CreateDirectory(Folder);
        var o = Linia();
        var g = new GameObject("MIASTO MISTRZÓW | TOR DO KŁADÓW BRAXHORN | zachód (owner 24.11)").transform;
        g.SetParent(parent, false); g.position = Vector3.zero;
        int k0 = W.Kolizje; W.Start(g); W.Grupa = g; W.Wnetrze = false;
        Trojkaty = 0;
        Teren(g);
        Wstega(g);
        Woda(g);
        var pyl = BlotoIPyl(g);
        DrogaIPaddock(g);
        var b = new BraxChampionsMeshBatch();
        Wjazd(g, b);
        PoboczaDrogi(g);
        // Paired reflective strips on the shoulders indicate the take-off edge.
        // No crossing over the ridden lane, no separate colliders or UI markers.
        foreach (var j in Ulozone) if (DuzaRampa(j))
        {
            var axis = Linia();
            for (int k = 0; k < 5; k++)
            {
                int i = Indeks(j.s0 + Najazd(j) - 1.8f * k);
                int next = (i+1)%axis.N;
                foreach (float sg in new[] { -1f, 1f })
                {
                    Vector3 Tip(int row, float ofs)
                    {
                        float u = sg * (axis.w[row] * .5f + ofs);
                        return new Vector3(axis.x[row] - axis.tz[row] * u, Tor(row,u) + .022f, axis.z[row] + axis.tx[row] * u);
                    }
                    var m = k % 2 == 0 ? biel : czerwien;
                    var a0 = Tip(i,.12f); var a1 = Tip(next,.12f);
                    var a2 = Tip(next,1.04f); var a3 = Tip(i,1.04f);
                    if (sg > 0f) b.Quad(m,a0,a3,a2,a1); else b.Quad(m,a0,a1,a2,a3);
                }
            }
        }
        WjazdNaTor(g, b);
        Tyczki(b);
        BraxChampionsZnakiToru.Zbuduj(b);                            // the direction boards at the turns (owner 9.12 11:28 / 12:15)
        Plot(b);
        var czas = Paddock(g, b);
        Rywali = Belek = 0;
        var wyscig = Wyscig(g, b);
        b.Build(g, "TOR DO KŁADÓW | detale", Folder, true, K);
        Trojkaty += b.Triangles;
        BraxChampionsBunkier.Zbuduj(g);                              // the classics' bunker under the hill (owner 24.11 23:09-23:13)
        Trojkaty += BraxChampionsBunkier.Trojkaty;
        BraxChampionsZwirownia.Zbuduj(g);                            // the old gravel pit in the forest (ustawki, owner 8.12 / 9.12; its
                                                                     // meshes counted by Zapisz)
        BraxChampionsLasKladow.Zbuduj(g);                            // the forest (owner 14:20 "więcej lasu")
        Trojkaty += BraxChampionsLasKladow.Trojkaty;
        BraxChampionsOponyKladow.Zbuduj(g);                          // the tyres at the turns, the tyre walls, the tape (17:11)
        Trojkaty += BraxChampionsOponyKladow.Trojkaty;
        W.Zapisz("mistrzowie_tor_kladow");
        Kolizje = W.Kolizje - k0;
        // the far land goes under the site too (with the villas' press)
        var poprzedni = BraxChampionsHorizon.Docisk;
        BraxChampionsHorizon.Docisk = (x, z) => Mathf.Min(poprzedni != null ? poprzedni(x, z) : float.PositiveInfinity, Docisk(x, z));
        DociskUstawiony = true;                                      // (2.12) for the build's part 2 in its own process
        // 5.12 (owner, APK 88: the road buried before the bunker's tunnel): the far land over the road, measured with the press set
        try
        {
            int nadDroga = BraxChampionsBunkier.DalekiLadNadDroga(out float nadMaks, out Vector2 nadGdzie);
            Debug.Log("MISTRZOWIE_STAJNIA_WJAZD far land over the bunker's road: points=" + nadDroga + " max=" + nadMaks.ToString("F2") +
                      " m at x " + nadGdzie.x.ToString("F1") + " z " + nadGdzie.y.ToString("F1"));
            if (nadDroga > 0) BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_WJAZD far land over the road before the tunnel at " + nadDroga +
                                                    " points, up to " + nadMaks.ToString("F2") + " m (x " + nadGdzie.x.ToString("F1") + " z " + nadGdzie.y.ToString("F1") + ")");
        }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI STAJNIA_WJAZD check failed: " + e.Message); }
        // 7.12 the same for the road from the city (owner: grass across it before the gate)
        try
        {
            int nad = DalekiLadNadDroga(out float ile, out Vector2 gdzie);
            Debug.Log("MISTRZOWIE_TOR_WJAZD far land over the road from the city: points=" + nad + " max=" + ile.ToString("F2") +
                      " m at x " + gdzie.x.ToString("F1") + " z " + gdzie.y.ToString("F1"));
            if (nad > 0) BraxBuildQuality.Warn("DO POPRAWKI TOR_WJAZD daleki ląd nad drogą z miasta w " + nad + " punktach, do " + ile.ToString("F2") +
                                               " m (x " + gdzie.x.ToString("F1") + " z " + gdzie.y.ToString("F1") + ")");
        }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI TOR_WJAZD check failed: " + e.Message); }
        Przeszkod = Przeszkody.Length;
        Debug.Log("MISTRZOWIE_TOR_KLADOW length=" + o.dlugosc.ToString("F0") + "m width=" + Szer + "m obstacles=" + Przeszkod + " quads=" + Klady +
                  " triangles=" + Trojkaty + " colliders=" + Kolizje + " paddockY=" + PaddockY.ToString("F2") + " timer=" + (czas ? czas.punkty.Length : 0) +
                  " race=" + (wyscig ? wyscig.punkty.Length : 0) + " rivals=" + Rywali + " mud=" + (pyl ? pyl.srodek.Length : 0) +
                  " trees=" + BraxChampionsLasKladow.Drzew + " young=" + BraxChampionsLasKladow.Mlodych + " tyres=" + BraxChampionsOponyKladow.Opon);
        return g;
    }

    // the ground: a 2.5 m grid over the site (cells wholly under the riding surface left out), its own collider
    static void Teren(Transform g)
    {
        const float krok = 2.5f;
        int nx = Mathf.CeilToInt((X1 - X0) / krok), nz = Mathf.CeilToInt((Z1 - Z0) / krok);
        var v = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[v.Length]; var pod = new bool[v.Length]; var pole = new float[v.Length];
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                float x = Mathf.Min(X0 + i * krok, X1), z = Mathf.Min(Z0 + j * krok, Z1); int q = i * (nz + 1) + j;
                if (x >= ParkingX1)
                {
                    if (Mathf.Abs(z - 922.5f) < .01f) z = DrogaZ - DrogaWolne;
                    if (Mathf.Abs(z - 935f) < .01f) z = DrogaZ + DrogaWolne;
                }
                float h = Grunt(x, z, out pole[q]); v[q] = new Vector3(x, h, z) * K; uv[q] = new Vector2(x, z);
                pod[q] = (Najblizszy(x, z, 8f, out int iu, out float u) && Mathf.Abs(u) < Linia().w[iu] * .5f - .5f) || (x > PX0 + .5f && x < PX1 - .5f && z > PZ0 + .5f && z < PZ1 - .5f);
            }
        // grass and bare earth (the track's fills, cuts and its edge) over the same vertices, the line between them cut exactly
        // where the field crosses zero (as the villas' grass / sand), the cut points shared: one closed surface; then the
        // grass split the same way by the forest (BraxChampionsLasKladow.Las over 0.45): its floor of needles under the trees
        var vl = new List<Vector3>(v); var uvl = new List<Vector2>(uv);
        var tg = new List<int>(); var tz = new List<int>(); var tl = new List<int>();
        List<float> pl = new List<float>(pole); var ciecia = new Dictionary<long, int>();
        int Ciecie(int p, int q)
        {
            long key = p < q ? (long)p * 4000000L + q : (long)q * 4000000L + p;
            if (ciecia.TryGetValue(key, out int r)) return r;
            float t = Mathf.Clamp01(pl[p] / (pl[p] - pl[q]));
            vl.Add(Vector3.Lerp(vl[p], vl[q], t)); uvl.Add(Vector2.Lerp(uvl[p], uvl[q], t)); pl.Add(0f);
            return ciecia[key] = vl.Count - 1;
        }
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
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                int a = i * (nz + 1) + j, bq = (i + 1) * (nz + 1) + j, c = a + 1, e = bq + 1;
                if (pod[a] && pod[bq] && pod[c] && pod[e]) continue;
                if (BraxChampionsBunkier.Dziura(X0 + (i + .5f) * krok, Z0 + (j + .5f) * krok)) continue;   // the bunker's cut and portal
                if (BraxChampionsZwirownia.Dziura(X0 + (i + .5f) * krok, Z0 + (j + .5f) * krok)) continue; // the gravel pit lays its own
                Trojkat(tg, tz, a, c, bq); Trojkat(tg, tz, c, e, bq);
            }
        // the forest's floor: the grass's triangles cut again where the forest's field crosses its edge
        pl = new List<float>(vl.Count); ciecia.Clear();
        foreach (var q in vl) pl.Add(BraxChampionsLasKladow.Las(q.x / K, q.z / K) - .45f);   // under 0 the grass, over it the forest
        var trawy = tg; tg = new List<int>();
        for (int k = 0; k + 2 < trawy.Count; k += 3) Trojkat(tg, tl, trawy[k], trawy[k + 1], trawy[k + 2]);
        var nrm = new Vector3[vl.Count];
        for (int q = 0; q < vl.Count; q++)
        {
            float x = vl[q].x / K, z = vl[q].z / K, ep = 1.25f;
            float gx = (Grunt(x + ep, z) - Grunt(x - ep, z)) / (2f * ep), gzz = (Grunt(x, z + ep) - Grunt(x, z - ep)) / (2f * ep);
            nrm[q] = new Vector3(-gx, 1f, -gzz).normalized;
        }
        var va = vl.ToArray(); var ua = uvl.ToArray();
        Zapisz(g, "TOR DO KŁADÓW | grunt: trawa | kolizja", "tor_kladow_grunt_trawa", va, nrm, ua, tg, trawa, true);
        Zapisz(g, "TOR DO KŁADÓW | grunt: ziemia (nasypy, przekopy) | kolizja", "tor_kladow_grunt_ziemia", va, nrm, ua, tz, pobocze, true);
        Zapisz(g, "TOR DO KŁADÓW | grunt: ściółka lasu | kolizja", "tor_kladow_grunt_sciolka", va, nrm, ua, tl, sciolka, true);
    }

    // the riding surface and its shoulders: a ribbon along the line (0.5 m steps in the obstacles, 1 m in the turns, 2 m on
    // the plain straights), u across in 1 m; UVs along the track (the ruts run with the riding), a skirt under each edge
    static void Wstega(Transform g)
    {
        var o = Linia();
        // the columns: the shoulders' outer edges, the track's edges and quarters of its half width (each row its own width)
        float[] fr = { 1f, 1f, .75f, .5f, .25f, 0f, -.25f, -.5f, -.75f, -1f, -1f };
        float U(int c, int i) { float hw = o.w[i] * .5f; return c == 0 ? hw + Pobocze : c == fr.Length - 1 ? -hw - Pobocze : fr[c] * hw; }
        var rzedy = new List<int>(); float ostatni = -99f;
        for (int i = 0; i < o.N; i++)
        {
            float s = o.s[i]; bool w = false;
            foreach (var p in ulozone) if (s > p.s0 - 2f && s < p.s0 + p.dl + 2f) { w = true; break; }
            float krok = w ? .5f : Mathf.Abs(o.kr[i]) > .004f ? 1f : 2f;
            if (s - ostatni >= krok - 1e-3f) { rzedy.Add(i); ostatni = s; }
        }
        rzedy.Add(0);                                                  // closed: the last row is the first
        int nu = fr.Length; var rowI = new List<int>();
        var vT = new List<Vector3>(); var nT = new List<Vector3>(); var uvT = new List<Vector2>(); var tT = new List<int>(); var tP = new List<int>(); var tS = new List<int>(); var tB = new List<int>();
        var rowS = new List<float>();
        // the mud's edges: ragged across the track (as a real pit's are), 0.1 - 3.9 m in from its ends
        bool WBlocie(int r, int c)
        {
            float sm = (rowS[r] + rowS[r + 1]) * .5f, um = (U(c, rowI[r]) + U(c + 1, rowI[r])) * .5f;
            foreach (var p in ulozone)
                if (p.typ == Typ.Bloto && sm > p.s0 + 2f + 1.3f * Mathf.Sin(um * 1.3f + .5f) + .6f * Mathf.Sin(um * 3.1f)
                                       && sm < p.s0 + p.dl - 2f - 1.2f * Mathf.Sin(um * 1.1f + 2f) - .5f * Mathf.Sin(um * 2.7f)) return true;
            return false;
        }
        for (int r = 0; r < rzedy.Count; r++)
        {
            int i = rzedy[r]; float s = r == rzedy.Count - 1 ? o.dlugosc : o.s[i];
            float lx = -o.tz[i], lz = o.tx[i];
            rowS.Add(s); rowI.Add(i);
            // each column's normal from the surface's own slope along and across there (the split's two lines differ)
            int ia = (i + o.N - 2) % o.N, ib = (i + 2) % o.N; float ds = 1f;
            for (int c = 0; c < nu; c++)
            {
                float u = U(c, i);
                float dAlong = (Tor(ib, u) - Tor(ia, u)) / (2f * ds), dAcross = Tor(i, u + .5f) - Tor(i, u - .5f);
                var tan = new Vector3(o.tx[i], dAlong, o.tz[i]).normalized; var lew = new Vector3(lx, dAcross, lz).normalized;
                var n = Vector3.Cross(tan, lew).normalized; if (n.y < 0f) n = -n;
                // UVs in metres (the materials tile by their real size: muddy_tracks 2.25 m, the mud 8 m)
                vT.Add(new Vector3(o.x[i] + lx * u, Tor(i, u), o.z[i] + lz * u) * K); nT.Add(n); uvT.Add(new Vector2(u, s));
            }
            // the skirts: from each edge 0.6 m down (no gap to the ground under any angle)
            foreach (int c in new[] { 0, nu - 1 })
            {
                // lit as the earth bank it stands for (out and up), not as a dark wall
                var top = vT[r * (nu + 2) + c]; vT.Add(top - Vector3.up * .6f * K); nT.Add(new Vector3((c == 0 ? lx : -lx) * .6f, .8f, (c == 0 ? lz : -lz) * .6f)); uvT.Add(new Vector2(U(c, i) + (c == 0 ? .6f : -.6f), s));
            }
        }
        int st = nu + 2;
        for (int r = 0; r + 1 < rzedy.Count; r++)
        {
            int a = r * st, b = (r + 1) * st;
            for (int c = 0; c + 1 < nu; c++)
            {
                                // facing up: start -> ahead -> right (the villas' grid winding; u falls with c: c+1 is to the right)
                var lista = (c == 0 || c == nu - 2) ? tP : WBlocie(r, c) ? tB : tT;
                lista.Add(a + c); lista.Add(b + c); lista.Add(a + c + 1);
                lista.Add(b + c); lista.Add(b + c + 1); lista.Add(a + c + 1);
            }
            // the skirts (left edge c=0 -> skirt nu; right edge nu-1 -> skirt nu+1), outward
            tS.Add(b + 0); tS.Add(a + 0); tS.Add(a + nu); tS.Add(b + 0); tS.Add(a + nu); tS.Add(b + nu);
            tS.Add(a + nu - 1); tS.Add(b + nu - 1); tS.Add(b + nu + 1); tS.Add(a + nu - 1); tS.Add(b + nu + 1); tS.Add(a + nu + 1);
        }
        var v = vT.ToArray(); var nn = nT.ToArray(); var uv = uvT.ToArray();
        Zapisz(g, "TOR DO KŁADÓW | nawierzchnia (koleiny) | kolizja", "tor_kladow_nawierzchnia", v, nn, uv, tT, nawierzchnia, true);
        Zapisz(g, "TOR DO KŁADÓW | pobocza | kolizja", "tor_kladow_pobocza", v, nn, uv, tP, pobocze, true);
        Zapisz(g, "TOR DO KŁADÓW | błoto (mokre, koleiny) | kolizja", "tor_kladow_bloto", v, nn, uv, tB, bloto, true);
        tP.Clear(); tP.AddRange(tS);
        Zapisz(g, "TOR DO KŁADÓW | skarpy pod krawędzią", "tor_kladow_skarpy", v, nn, uv, tP, pobocze, false);
    }

    // the mud pits for the quads (BraxChampionsBloto: their grip and drag) and the wheels' dust and mud clumps (soft billboards:
    // the CityStaticPBR's blend with the particles' own colour and fade in their vertices)
    static BraxChampionsBloto BlotoIPyl(Transform g)
    {
        var o = Linia();
        var c = new GameObject("TOR DO KŁADÓW | błoto i pył spod kół").AddComponent<BraxChampionsBloto>();
        c.transform.SetParent(g, false); c.K = K;
        var sr = new List<Vector3>(); var wz = new List<Vector3>(); var dl = new List<float>(); var sz = new List<float>();
        foreach (var p in ulozone)
        {
            if (p.typ != Typ.Bloto) continue;
            int i = Indeks(p.s0 + p.dl * .5f);
            sr.Add(new Vector3(o.x[i], Tor(i, 0f), o.z[i]) * K); wz.Add(new Vector3(o.tx[i], 0f, o.tz[i]));
            dl.Add((p.dl * .5f - 2f) * K); sz.Add((o.w[i] * .5f + Pobocze) * K);      // within its ragged ends
        }
        c.srodek = sr.ToArray(); c.wzdluz = wz.ToArray(); c.polDl = dl.ToArray(); c.polSzer = sz.ToArray();
        c.pyl = BraxChampionsHarbour.Surface("tor_kladow_pyl", Color.white, 1f, 0f, null, true);
        c.grudki = BraxChampionsHarbour.Surface("tor_kladow_grudki", Color.white, .35f, 0f, null, true);   // wet: a little gloss
        foreach (var m in new[] { c.pyl, c.grudki }) { m.SetFloat("_VertexTint", 1f); EditorUtility.SetDirty(m); }
        return c;
    }

    // the ford's water: a strip over the dip, wider than the track (the cut banks rise out of it)
    static void Woda(Transform g)
    {
        var o = Linia();
        foreach (var p in ulozone)
        {
            if (p.typ != Typ.Brod) continue;
            int i0 = Indeks(p.s0), i1 = Indeks(p.s0 + p.dl);
            float y = Baza(Indeks(p.s0 + p.dl * .5f)) - p.h + WodaGlebokosc;
            var b = new BraxChampionsMeshBatch();
            float half = o.w[Indeks(p.s0 + p.dl * .5f)] * .5f + Pobocze + 1.4f;
            for (int i = i0; i < i1; i += 2)
            {
                int j = Mathf.Min(i + 2, i1);
                Vector3 A(int k, float u) => new Vector3(o.x[k] - o.tz[k] * u, y, o.z[k] + o.tx[k] * u);
                b.QuadUV(woda, A(i, half), A(j, half), A(j, -half), A(i, -half), new Vector2(0, o.s[i]), new Vector2(0, o.s[j]), new Vector2(1, o.s[j]), new Vector2(1, o.s[i]));
            }
            b.Build(g, "TOR DO KŁADÓW | bród (woda)", Folder, false, K);
            Trojkaty += b.Triangles;
        }
    }

    internal static void Zapisz(Transform g, string nazwa, string plik, Vector3[] v, Vector3[] n, Vector2[] uv, List<int> t, Material mat, bool kolizja,
                                ShadowCastingMode cien = ShadowCastingMode.Off)
    {
        if (t.Count == 0) return;
        // only the vertices the triangles use
        var mapa = new Dictionary<int, int>(); var vv = new List<Vector3>(); var nv = new List<Vector3>(); var uu = new List<Vector2>(); var tt = new int[t.Count];
        for (int i = 0; i < t.Count; i++)
        {
            if (!mapa.TryGetValue(t[i], out int q)) { q = vv.Count; mapa[t[i]] = q; vv.Add(v[t[i]]); nv.Add(n[t[i]]); uu.Add(uv[t[i]]); }
            tt[i] = q;
        }
        var mesh = new Mesh { name = plik, indexFormat = vv.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(vv); mesh.SetNormals(nv); mesh.SetUVs(0, uu); mesh.SetTriangles(tt, 0);
        mesh.RecalculateTangents(); mesh.RecalculateBounds();
        string path = Folder + "/" + plik + ".asset";
        BraxZapisAssetu.Utworz(mesh, path);
        var go = new GameObject(nazwa); go.transform.SetParent(g, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = cien; r.receiveShadows = true;
        if (kolizja) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
        Trojkaty += tt.Length / 3;
    }

    /// <summary>A collider alone, no renderer (7.12): the shape the wheels and the feet meet where the surface itself is drawn
    /// by other meshes that carry no collider (the bunker road's kerbs and gravel shoulders).</summary>
    internal static void ZapiszKolizje(Transform g, string nazwa, string plik, List<Vector3> v, List<int> t)
    {
        if (t.Count == 0) return;
        var mesh = new Mesh { name = plik, indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(v); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string path = Folder + "/" + plik + ".asset";
        BraxZapisAssetu.Utworz(mesh, path);
        var go = new GameObject(nazwa); go.transform.SetParent(g, false);
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    // the road, the paddock and the car park: one asphalt surface (owner 30.11 01:49 "Wszystko ma być premium, jak w normalnym
    // życiu"; it was gravel) - the road from the city's sidewalk (x 53) flush with the city's paving to the region's edge, up to
    // the paddock; the paddock flat; the car park's slab south of it down to the road. Each strip its skirt round it, its own
    // collider; the kerbs, the lines and the bays: Wjazd
    static void DrogaIPaddock(Transform g)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Pas(float x0, float x1, float z0, float z1, Func<float, float> y, float krok)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x0 - x1) / krok)); int b = v.Count;
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)nx), yy = y(x), ya = y(x + .5f), yb = y(x - .5f);
                var nn = new Vector3(-(ya - yb), 1f, 0f).normalized;
                // Same coordinates as the street and its rounded mouth. K scales positions only.
                foreach (float z in new[] { z0, z1 }) { v.Add(new Vector3(x, yy, z) * K); n.Add(nn); uv.Add(new Vector2(x, z)); }
                foreach (float z in new[] { z0, z1 }) { v.Add(new Vector3(x, yy - .45f, z) * K); n.Add(new Vector3(0f, 0f, z == z0 ? -1f : 1f)); uv.Add(new Vector2(x, z - .45f)); }
            }
            for (int i = 0; i < nx; i++)
            {
                int a = b + i * 4, c = a + 4;                                 // top: a, a+1 (z0, z1); skirt: a+2, a+3
                // x falls along the strip: (a, c, a+1) faces up (as the villas' grid (i,j)->(i,j+1)->(i+1,j) with x rising)
                t.AddRange(new[] { a, c, a + 1, c, c + 1, a + 1 });
                t.AddRange(new[] { c, a, a + 2, c, a + 2, c + 2 });                     // the z0 skirt, facing -z
                t.AddRange(new[] { a + 1, c + 1, c + 3, a + 1, c + 3, a + 3 });         // the z1 skirt, facing +z
            }
        }
        void Koniec(float x, float z0, float z1, float y, float sx)                     // an end's skirt
        {
            int a = v.Count;
            v.Add(new Vector3(x, y, z0) * K); v.Add(new Vector3(x, y, z1) * K); v.Add(new Vector3(x, y - .45f, z0) * K); v.Add(new Vector3(x, y - .45f, z1) * K);
            for (int k = 0; k < 4; k++) { n.Add(new Vector3(sx, 0f, 0f)); uv.Add(new Vector2(k % 2 == 0 ? z0 : z1, k < 2 ? 0f : .45f)); }
            if (sx < 0f) t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); else t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
        }
        // the road: x falls along it (1 m steps on its grade)
        Pas(DrogaX1, ParkingX1, DrogaZ - DrogaPol, DrogaZ + DrogaPol, x => Droga(x, DrogaZ, out _), 1f);
        // the paddock: rows across x, flat
        Pas(PX1, PX0, PZ0, PZ1, x => PaddockY, 4f);
        Koniec(PX0, PZ0, PZ1, PaddockY, -1f); Koniec(PX1, PZ0, PZ1, PaddockY, 1f);
        // the car park's slab south of the paddock (from the road's south edge up to the paddock)
        Pas(ParkingX1, ParkingX0, ParkingZ0, PZ0, x => PaddockY, 4f);
        Koniec(ParkingX0, ParkingZ0, PZ0, PaddockY, -1f);
        Zapisz(g, "TOR DO KŁADÓW | droga, padok i parking (asfalt) | kolizja", "tor_kladow_asfalt", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);
    }

    /// <summary>The road's and the car park's kerbs (granite, 12 cm, laid with the grade), the road's lines (white edges, a
    /// dashed centre), the car park's bays (40: five rows of eight, two wide ones for the disabled by the club), its lanes'
    /// arrows; the street mouth across the city's sidewalk; the entrance's sign; the lamps along the road and over the car park.</summary>
    public static int Miejsc;
    /// <summary>The car park's islands' trees (BraxChampionsKlubKladow adds them to the forest's extra trees).</summary>
    public static readonly List<BraxChampionsLasKladow.Drzewo> DrzewaParkingu = new List<BraxChampionsLasKladow.Drzewo>();
    public const float RozstawAut = 3.12f;
    static void Wjazd(Transform g, BraxChampionsMeshBatch b)
    {
        const float kw = .3f, kh = .12f, linia = .12f;
        // The asphalt has one-metre stations. Join the faces at precisely those stations,
        // including on the slope, with no rotated box ends sticking through the adjacent span.
        void PasNaDrodze(Material mat, float xa, float xb, float z0, float z1, float wysokosc, bool bok)
        {
            float ya = Droga(xa, DrogaZ, out _), yb = Droga(xb, DrogaZ, out _);
            var a = new Vector3(xa, ya + wysokosc, z0); var d = new Vector3(xa, a.y, z1);
            var c = new Vector3(xb, yb + wysokosc, z1); var e = new Vector3(xb, c.y, z0);
            b.Quad(mat, a, e, c, d);
            if (!bok) return;
            var dol = Vector3.down * (wysokosc + .08f);
            b.Quad(mat, e, a, a + dol, e + dol);
            b.Quad(mat, d, c, c + dol, d + dol);
            if (xa == DrogaX1) b.Quad(mat, a, d, d + dol, a + dol);
            if (xb == ParkingX1) b.Quad(mat, c, e, e + dol, c + dol);
        }
        for (float x = DrogaX1; x > ParkingX1; x -= 1f)
        {
            float xb = Mathf.Max(x - 1f, ParkingX1);
            foreach (float sg in new[] { -1f, 1f })
            {
                float zc = DrogaZ + sg * (DrogaPol + kw * .5f);
                PasNaDrodze(kraweznik, x, xb, zc - kw * .5f, zc + kw * .5f, kh, true);
                float zl = DrogaZ + sg * (DrogaPol - .3f);
                PasNaDrodze(biel, x, xb, zl - linia * .5f, zl + linia * .5f, .013f, false);
            }
            if (Mathf.Repeat(x, 6f) < 3f)
                PasNaDrodze(biel, x, xb, DrogaZ - linia * .5f, DrogaZ + linia * .5f, .013f, false);
        }
        // the car park's kerbs: its south edge (west of the road) and its west edge down to the paddock
        for (float x = ParkingX1; x > ParkingX0 + .01f; x -= 1f)
            b.BoxMinMax(kraweznik, Mathf.Max(x - 1f, ParkingX0) + .003f, x - .003f, PaddockY - .2f, PaddockY + kh, ParkingZ0 - kw, ParkingZ0);
        for (float z = ParkingZ0 - kw; z < PZ0 - .01f; z += 1f)
            b.BoxMinMax(kraweznik, ParkingX0 - kw, ParkingX0, PaddockY - .2f, PaddockY + kh, z + .003f, Mathf.Min(z + 1f, PZ0) - .003f);
        // the car park: its lane along the south (the road's way on), a lane up its east side, aisles between the rows; the bays
        // 3 m clear after paint x 5 m, seven a row between planted islands; rows A (nose north) and B (nose south) back to back, C and D, E
        float yl = PaddockY + .008f, bx0 = ParkingX0 + 1.95f, bx1 = bx0 + 7 * RozstawAut;
        var rzedy = new[] { (932f, 937f), (937f, 942f), (948f, 953f), (953f, 958f), (964f, 969f) };
        Miejsc = 0;
        foreach (var (z0, z1) in rzedy)
        {
            for (int k = 0; k <= 7; k++) b.BoxMinMax(biel, bx0 + k * RozstawAut - linia * .5f, bx0 + k * RozstawAut + linia * .5f, yl - .005f, yl + .005f, z0 + .1f, z1 - .1f);
            Miejsc += 7;
        }
        b.BoxMinMax(biel, bx0, bx1, yl - .005f, yl + .005f, 937f - linia * .5f, 937f + linia * .5f);                         // the line between A and B
        b.BoxMinMax(biel, bx0, bx1, yl - .005f, yl + .005f, 953f - linia * .5f, 953f + linia * .5f);                         // between C and D
        // the two disabled bays (row E's east end, nearest the club): blue, the white sign painted in them
        foreach (int k in new[] { 5, 6 })
        {
            b.BoxMinMax(niebieski, bx0 + k * RozstawAut + .1f, bx0 + (k + 1) * RozstawAut - .1f, yl - .006f, yl + .002f, 964.2f, 968.8f);
            float xc=bx0+(k+.5f)*RozstawAut;
            // Wheel, head, torso, seat and footrest, painted only.
            Vector3 Pt(float dx,float dz) => new Vector3(xc+dx,yl+.012f,966.5f+dz);
            void Kreska(float x,float z,float xx,float zz,float w)
            {
                var a=Pt(x,z); var d=Pt(xx,zz);
                var p=new Vector3(zz-z,0f,x-xx).normalized*(w*.5f);
                b.Quad(biel,a-p,d-p,d+p,a+p);
            }
            for(int h=0;h<22;h++)
            {
                float a=1.54f+h*.219f, c0=a+.222f;
                Kreska(-.14f+.5f*Mathf.Cos(a),-.18f+.50f*Mathf.Sin(a),-.14f+.5f*Mathf.Cos(c0),-.18f+.5f*Mathf.Sin(c0),.096f);
            }
            b.Cylinder(biel,Pt(-.27f,.68f),.142f,.006f,16);
            Kreska(-.25f,.47f,-.14f,-.06f,.124f);Kreska(-.17f,.22f,.25f,.22f,.10f);
            Kreska(-.2f,-.05f,.40f,-.05f,.13f);Kreska(.36f,-.04f,.60f,-.58f,.12f);
            Kreska(.58f,-.57f,.78f,-.49f,.10f);
        }
        // the lanes' arrows (pointing on: west along the south lane)
        foreach (float ax in new[] { -38f, -48f }) { b.BoxMinMax(biel, ax - 1.2f, ax + .4f, yl - .005f, yl + .005f, DrogaZ - .08f, DrogaZ + .08f); var t0 = new Vector3(ax - 1.8f, yl + .005f, DrogaZ); var t1 = new Vector3(ax - 1.1f, yl + .005f, DrogaZ + .45f); var t2 = new Vector3(ax - 1.1f, yl + .005f, DrogaZ - .45f); b.Triangle(biel, t0, t1, t2); b.Triangle(biel, t0, t2, t1); }
        // the planted islands at the rows' ends: granite kerbs 15 cm, a lawn, a tree (the forest's own cards: a pine over the
        // double rows, a young one at row E), a lamp on each double row's islands
        DrzewaParkingu.Clear();
        float yw = PaddockY + .15f;
        foreach (var (z0, z1, duza) in new[] { (932.2f, 941.8f, true), (948.2f, 957.8f, true), (964.2f, 968.8f, false) })
            foreach (var (x0, x1) in new[] { (ParkingX0 + .15f, bx0 - .15f), (bx1 + .15f, bx1 + 1.95f) })
            {
                b.BoxMinMax(kraweznik, x0, x1, PaddockY - .02f, yw, z0, z1);
                b.BoxMinMax(trawaWyspy, x0 + .15f, x1 - .15f, yw, yw + .012f, z0 + .15f, z1 - .15f);
                W.Kolizja(new Vector3((x0 + x1) * .5f, PaddockY + .075f, (z0 + z1) * .5f) * K, new Vector3(x1 - x0, .17f, z1 - z0) * K, Quaternion.identity);
                float xc = (x0 + x1) * .5f, zc = (z0 + z1) * .5f;
                if (duza)
                {
                    foreach (float dz in new[] { -3f, 3f })
                        DrzewaParkingu.Add(new BraxChampionsLasKladow.Drzewo { x = xc, z = zc + dz, y = yw, karta = (int)Mathf.Repeat(Mathf.Round(xc + zc + dz), 3f), skala = .34f, obrot = 31f * (zc + dz), odcien = .2f });
                    // the lamp in the island's middle: an 8 m column, an LED head
                    b.Cylinder(stal, new Vector3(xc, yw, zc), .09f, 8f, 10);
                    b.BoxMinMax(czern, xc - .5f, xc + .5f, yw + 8f, yw + 8.18f, zc - .2f, zc + .2f);
                    b.BoxMinMax(led, xc - .45f, xc + .45f, yw + 7.98f, yw + 8f, zc - .15f, zc + .15f);
                    W.Kolizja(new Vector3(xc, yw + 4f, zc) * K, new Vector3(.2f, 8f, .2f) * K, Quaternion.identity);
                }
                else DrzewaParkingu.Add(new BraxChampionsLasKladow.Drzewo { x = xc, z = zc, y = yw, karta = xc < -50f ? 6 : 7, skala = 2.1f, obrot = 17f * xc, odcien = .1f });
            }
        // the parking sign at its entrance: a blue plate, a white P
        {
            float px = ParkingX1 - .3f, pz = ParkingZ0 - .7f, py = Grunt(px, pz);
            b.Cylinder(stal, new Vector3(px, py, pz), .04f, 2.6f, 8);
            b.BoxMinMax(niebieski, px - .32f, px + .32f, py + 2.1f, py + 2.74f, pz - .03f, pz + .03f);
            BraxChampionsLetters3D.Text(b, biel, niebieski, "P", new Vector3(px, py + 2.2f, pz + .035f), 0f, .44f, .01f, .14f, 0f);
            BraxChampionsLetters3D.Text(b, biel, niebieski, "P", new Vector3(px, py + 2.2f, pz - .035f), 180f, .44f, .01f, .14f, 0f);
        }
        // the road's lamps: every 25 m on its north side, from the city to the car park
        for (float x = 45f; x > ParkingX1 + 2f; x -= 25f)
        {
            float ly = Droga(x, DrogaZ, out _), lz = DrogaZ + DrogaPol + kw + .6f;
            b.Cylinder(stal, new Vector3(x, ly, lz), .08f, 7.5f, 10);
            b.Tube(stal, new Vector3(x, ly + 7.45f, lz), new Vector3(x, ly + 7.6f, lz - 1.4f), .05f, 8);
            b.BoxMinMax(czern, x - .25f, x + .25f, ly + 7.5f, ly + 7.66f, lz - 1.9f, lz - 1.1f);
            b.BoxMinMax(led, x - .2f, x + .2f, ly + 7.48f, ly + 7.5f, lz - 1.85f, lz - 1.15f);
            W.Kolizja(new Vector3(x, ly + 3.75f, lz) * K, new Vector3(.2f, 7.5f, .2f) * K, Quaternion.identity);
        }
        // (the entrance: the black gate portal over the road - BraxChampionsKlubKladow.Brama, the owner's site concept 30.11)
        // the street mouth across the city's west sidewalk of road X70 (its kerb opened in layout.TOR_DRIVE_MOUTHS)
        var miasto = AssetDatabase.LoadAssetAtPath<Material>(Out + "/Materials/paving.mat");
        if (!miasto) miasto = BraxChampionsFoundation.SourceMaterial("tor_kladow_chodnik", "concrete_pavement_02", 1.8f, Color.white);
        BraxChampionsDriveMouth.Build(g, new BraxChampionsDriveMouth.Spec
        {
            id = "TOR DO KŁADÓW street mouth", ciagly = true, alongX = false, edge = 60f, dir = -1f,
            u0 = DrogaZ - DrogaPol, u1 = DrogaZ + DrogaPol, R = 6f, depth = 7f, topEnd = DrogaMiasto, unit = K, assetDir = Folder
        }, asfalt, miasto, kraweznik);
    }

    /// <summary>7.12 (owner, APK 95: "a tę drogę poprawiłeś przy tym? Wjazd na kłady?"; his film of the road to the STAJNIA
    /// PRL: a quad off the road could not get back on it). The road from the city to the car park had the same fault over
    /// its 30 m inside the site (x 0 .. the car park): the ground is cut 40 cm under the asphalt for 2.5 m on both sides
    /// (Grunt), the kerbs had no collider and the asphalt's 45 cm skirt has one - a trench with an upright wall, a quad in it
    /// stayed in it. Now a gravel verge (the Quad Park's own gravel, as on the stable's road) from each kerb's top down to
    /// the ground 2.4 m out, laid over the trench; its collider runs on over the kerb to the asphalt's edge, so a wheel
    /// climbs the verge and the kerb's 12 cm step. The asphalt, the kerbs and the ground stay as they are.</summary>
    public const float PoboczeDrogiSzer = 2.4f, PoboczeDrogiX0 = 0f;
    // 7.12 (owner, APK 95, two frames of his film of the entrance: "Tam się trawa rysuje niepotrzebnie i tam, gdzie tor
    // idzie w górę, to trzeba poprawić idealnie. Tę górkę. Tam wchodzi na drogę"):
    //  - THE GRASS ACROSS THE ROAD before the gate was the FAR LAND. Under the site it is pressed 1 m under the site's own
    //    ground at each of its cells' corners - but its cells are 18 x 33 m there, a cell over the road has corners up to
    //    41 m from it, where the ground (the land's own lie, the track's fills) stands 2-4 m over the road: the cell came
    //    up through the asphalt where the road is lowest, between the site's edge and the gate. Within DociskDrogi of the
    //    road the far land now goes under the road's lowest point (the city's level) - every corner of every cell over
    //    the road and its verges (test_trawa_gorka_wjazd_20261207 counts them). The site's own ground does not change.
    //  - THE TRACK'S BANK ON THE ROAD: the last turn's shoulder runs 2-3.5 m from the road's kerb; its tyre wall's ledge
    //    (2.5 m at the track's height) and the fill after it reached over the verge and the kerb, the stacks stood at the
    //    asphalt. Beside the road the ledge is gone, past the shoulder the ground is under the verge (DrogaWolne from the
    //    road's middle) and rises 1:1 at most behind it; the ledge is whole again DrogaPolka further, and the stacks
    //    stand only from where it is nine tenths wide - none in the strip before, none at the car park's slab.
    public const float PasDrogi = 35f, DociskDrogi = 45f, DrogaWolne = DrogaPol + .3f + PoboczeDrogiSzer, DrogaSkarpa = 12f, DrogaPolka = 6f;
    /// <summary>How far (x, z) is from the road from the city (its axis between the car park and the street).</summary>
    public static float DoDrogi(float x, float z)
    { float dx = Mathf.Max(Mathf.Max(ParkingX1 - x, x - DrogaX1), 0f), dz = Mathf.Abs(z - DrogaZ); return Mathf.Sqrt(dx * dx + dz * dz); }
    /// <summary>In the strip beside the road that stays clear of the track's ledge, fill and tyres (zapas: metres more).</summary>
    public static bool PrzyDrodze(float x, float z, float zapas = 0f)
    { Droga(x, z, out float dr); return dr < DrogaWolne + zapas; }
    public static int PoboczyDrogi;
    static void PoboczaDrogi(Transform g)
    {
        const float kw = .3f, kraw = .12f;                                   // the kerbs of Wjazd: 30 cm wide, their top 12 cm over the asphalt
        PoboczyDrogi = 0;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        var kv = new List<Vector3>(); var kt = new List<int>();
        var rzedy = new List<float>();
        for (float x = PoboczeDrogiX0; x > ParkingX1 + .01f; x -= .5f) rzedy.Add(x);
        rzedy.Add(ParkingX1);
        const int ile = 5;
        foreach (float x in rzedy)
            foreach (float sg in new[] { -1f, 1f })
            {
                float lo = Mathf.FloorToInt(x);
                float y = Mathf.Lerp(Droga(lo, DrogaZ, out _), Droga(lo + 1f, DrogaZ, out _), x - lo);
                float za = DrogaZ + sg * DrogaPol, zk = za + sg * kw, zo = DrogaZ + sg * DrogaWolne;
                float yo = SkrajSiatki(x);
                // seen: the verge from the kerb's outer top edge (2 cm under it) down to the ground
                var nn = new Vector3(0f, PoboczeDrogiSzer, sg * (y + kraw - .02f - yo)).normalized;
                v.Add(new Vector3(x, y + kraw - .02f, zk) * K); n.Add(nn); uv.Add(new Vector2(x, zk));
                v.Add(new Vector3(x, yo, zo) * K); n.Add(nn); uv.Add(new Vector2(x, zo));
                // ridden: the asphalt's edge, the kerb's top (both edges), the verge at the kerb, the verge's outer edge
                kv.Add(new Vector3(x, y + .02f, za) * K); kv.Add(new Vector3(x, y + kraw, za) * K); kv.Add(new Vector3(x, y + kraw, zk) * K);
                kv.Add(new Vector3(x, y + kraw - .02f, zk) * K); kv.Add(new Vector3(x, yo, zo) * K);
            }
        void Trojkat(List<Vector3> pkt, List<int> tr, int a0, int a1, int a2, Vector3 ku)
        {
            if (Vector3.Dot(Vector3.Cross(pkt[a1] - pkt[a0], pkt[a2] - pkt[a0]), ku) < 0f) { int q = a1; a1 = a2; a2 = q; }
            tr.Add(a0); tr.Add(a1); tr.Add(a2);
        }
        for (int r = 0; r + 1 < rzedy.Count; r++)
            for (int sd = 0; sd < 2; sd++)
            {
                var odDrogi = new Vector3(0f, 0f, sd == 0 ? -1f : 1f);
                int a = (r * 2 + sd) * 2, c = a + 4;
                Trojkat(v, t, a, a + 1, c, Vector3.up); Trojkat(v, t, c, a + 1, c + 1, Vector3.up);
                for (int k = 0; k + 1 < ile; k++)
                {
                    int A = (r * 2 + sd) * ile + k, C = A + 2 * ile;
                    // the kerb's face looks at the road, its step at the verge, its top and the gravel up
                    var ku = k == 0 ? -odDrogi : k == 2 ? odDrogi : Vector3.up;
                    Trojkat(kv, kt, A, A + 1, C, ku); Trojkat(kv, kt, C, A + 1, C + 1, ku);
                }
                PoboczyDrogi++;
            }
        Zapisz(g, "TOR DO KŁADÓW | droga z miasta: pobocza (szuter)", "tor_kladow_droga_pobocza", v.ToArray(), n.ToArray(), uv.ToArray(), t, szuter ? szuter : pobocze, false);
        ZapiszKolizje(g, "TOR DO KŁADÓW | droga z miasta (krawężniki i pobocza) | kolizja", "tor_kladow_droga_pobocza_kolizja", kv, kt);
    }

    // (the steel decks over the jumps' take-off faces - added 30.11 after "Nie ma ramp do wyskoków" - removed: owner 30.11
    // 15:36 "ja nawet tego nie chciałem rampy na torze mieć"; the jumps are earth, as on a real MX track)

    /// <summary>The lane from the paddock to the start (owner 30.11 16:21 "dojazd do mety … do startu"): the road's asphalt
    /// 6 m wide, its own collider, a skirt round it; the granite kerbs along both sides, the white edges and the dashed centre
    /// as the road's; at its mouth on the track the give-way teeth across the way down. No sign: the asphalt from the paddock
    /// to the track says it (owner 16:39-16:43 on the first one's poles and its place).</summary>
    public static float WjazdDlugosc;
    static void WjazdNaTor(Transform g, BraxChampionsMeshBatch b)
    {
        float z0 = WjazdZ0, z1 = PZ0, x0 = WjazdX0, x1 = WjazdX1; WjazdDlugosc = z1 - z0;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int nz = Mathf.Max(1, Mathf.CeilToInt(z1 - z0));
        var gora = (z1 - z0) > 0f ? new Vector3(0f, 1f, -(PaddockY - wjazdY0) / (z1 - z0)).normalized : Vector3.up;
        for (int j = 0; j <= nz; j++)                                    // per row: top west, top east, skirt west, skirt east
        {
            float z = Mathf.Lerp(z0, z1, j / (float)nz), y = WjazdY(z);
            v.Add(new Vector3(x0, y, z) * K); n.Add(gora); uv.Add(new Vector2(x0, z));
            v.Add(new Vector3(x1, y, z) * K); n.Add(gora); uv.Add(new Vector2(x1, z));
            v.Add(new Vector3(x0, y - .45f, z) * K); n.Add(Vector3.left); uv.Add(new Vector2(z, -.45f));
            v.Add(new Vector3(x1, y - .45f, z) * K); n.Add(Vector3.right); uv.Add(new Vector2(z, -.45f));
        }
        for (int j = 0; j < nz; j++)
        {
            int a = j * 4, c = a + 4;                                    // a: (x0, z_j), a+1: (x1, z_j); c: the next row
            t.AddRange(new[] { a, c, c + 1, a, c + 1, a + 1 });                          // the top, facing up
            t.AddRange(new[] { a, a + 2, c + 2, a, c + 2, c });                          // the west skirt, facing -x
            t.AddRange(new[] { a + 1, c + 1, c + 3, a + 1, c + 3, a + 3 });              // the east skirt, facing +x
        }
        {
            int a = v.Count; float y = WjazdY(z0);                       // the south end's skirt (under the track's shoulder), facing -z
            v.Add(new Vector3(x0, y, z0) * K); v.Add(new Vector3(x1, y, z0) * K); v.Add(new Vector3(x0, y - .45f, z0) * K); v.Add(new Vector3(x1, y - .45f, z0) * K);
            for (int k = 0; k < 4; k++) { n.Add(Vector3.back); uv.Add(new Vector2(k % 2 == 0 ? x0 : x1, k < 2 ? 0f : -.45f)); }
            t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
        }
        Zapisz(g, "TOR DO KŁADÓW | wjazd z padoku na start (asfalt) | kolizja", "tor_kladow_wjazd_na_tor", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);

        // the kerbs: 1 m granite stones, 12 cm, both sides from the track's shoulder up to the paddock; set as deep as the
        // asphalt's skirt (no edge of it shows over the ground by the track)
        const float kw = .3f, kh = .12f, linia = .12f;
        foreach (var (xa, xb, zk) in new[] { (x0 - kw, x0, z1), (x1, x1 + kw, z1) })
            for (float z = z0; z < zk - .01f; z += 1f)
            {
                float za = z + .003f, zb = Mathf.Min(z + 1f, zk) - .003f, y = WjazdY((za + zb) * .5f);
                b.BoxMinMax(kraweznik, xa, xb, y - .45f, y + kh, za, zb);
            }
        // the lines: the white edges 0.3 m in, the dashed centre (3 m line, 3 m gap) - from the paddock down to the teeth
        float zz = z0 + 2.2f;
        for (float z = z1 - .3f; z > zz + .01f; z -= 1f)
        {
            float za = Mathf.Max(z - 1f, zz), zb = z, y = WjazdY((za + zb) * .5f) + .008f;
            foreach (float xl in new[] { x0 + .3f, x1 - .3f }) b.BoxMinMax(biel, xl - linia * .5f, xl + linia * .5f, y - .005f, y + .005f, za + .003f, zb - .003f);
            if (Mathf.Repeat(z1 - z, 6f) < 3f) b.BoxMinMax(biel, (x0 + x1) * .5f - linia * .5f, (x0 + x1) * .5f + linia * .5f, y - .005f, y + .005f, za + .003f, zb - .003f);
        }
        // the give-way teeth (P-14) across the way down (the west half: riding south the right hand is west), their points
        // up the lane to the rider coming down
        {
            float y = WjazdY(zz) + .008f, xc = (x0 + x1) * .5f, zt = zz - .25f;
            for (float x = x0 + .45f; x + .5f <= xc - .15f; x += .85f)
            {
                var p0 = new Vector3(x, y, zt - .6f); var p1 = new Vector3(x + .5f, y, zt - .6f); var p2 = new Vector3(x + .25f, y, zt);
                b.Triangle(biel, p0, p2, p1); b.Triangle(biel, p0, p1, p2);
            }
        }
    }

    // the track's markers: orange and white stakes either side every 8 m (no colliders - they bend under a quad)
    /// <summary>The stakes along each side (left, right) in the order the track runs; a NaN where the row breaks (the finish
    /// line, the paddock): the tape (BraxChampionsOponyKladow) runs between neighbours. 9.12 the woods too (owner 11:28 "jak się
    /// wypadnie z toru, to potem chyba nie wiadomo, w którą stronę jechać"; the track's review: the trail read as the forest
    /// floor beside it, its switchbacks side by side the other way - the trees alone did not mark it); by a log across the
    /// trail (its ends 0.6 m past the shoulder) a stake steps out to 1 m.</summary>
    public static readonly List<Vector3>[] Paliki = { new List<Vector3>(), new List<Vector3>() };
    static void Tyczki(BraxChampionsMeshBatch b)
    {
        var o = Linia(); float nast = 0f; int n = 0; var przerwa = new Vector3(float.NaN, 0f, 0f);
        Paliki[0].Clear(); Paliki[1].Clear();
        for (int i = 0; i < o.N; i++)
        {
            if (o.s[i] < nast) continue; nast = o.s[i] + 8f;
            if (Mathf.Abs(o.x[i] - MetaX) < 6f && o.z[i] > 905f) { Paliki[0].Add(przerwa); Paliki[1].Add(przerwa); continue; }
            float przyKlodzie = 0f;
            foreach (var p in Ulozone)
                if (p.typ == Typ.Klody && o.s[i] > p.s0 - 1.5f && o.s[i] < p.s0 + 2.5f + Mathf.Max(1, p.n) * KlodaOdstep) przyKlodzie = .5f;
            foreach (float bok in new[] { 1f, -1f })
            {
                float u = bok * (o.w[i] * .5f + Pobocze + .5f + przyKlodzie), x = o.x[i] - o.tz[i] * u, z = o.z[i] + o.tx[i] * u, y = Grunt(x, z);
                var lista = Paliki[bok > 0f ? 0 : 1];
                if (DoPaddocku(x, z) < 1f || DoWjazdu(x, z) < .8f) { lista.Add(przerwa); continue; }      // the paddock, the lane to the start
                lista.Add(new Vector3(x, y, z));
                b.Box(n % 2 == 0 ? pomarancz : biel, new Vector3(x, y + .4f, z), new Vector3(.05f, .8f, .05f));
                b.Box(n % 2 == 0 ? biel : pomarancz, new Vector3(x, y + .84f, z), new Vector3(.09f, .14f, .09f));                 // the cap 2 cm proud of the stake (no shared faces)
            }
            n++;
        }
        // the logs across the woods' trail (pine bark), each sunk in its dirt ramps, its top their crest
        foreach (var p in ulozone)
        {
            if (p.typ != Typ.Klody) continue;
            for (int k = 0; k < Mathf.Max(1, p.n); k++)
            {
                int i = Indeks(p.s0 + 1f + k * KlodaOdstep);
                float hw = o.w[i] * .5f + Pobocze + .6f, r = KlodaR * (1f + .08f * (k % 3));
                var lew = new Vector3(-o.tz[i], 0f, o.tx[i]);
                var c0 = new Vector3(o.x[i], Tor(i, 0f) - r, o.z[i]) - lew * hw;
                b.Cylinder(kora, c0, r, 2f * hw, 10, Quaternion.FromToRotation(Vector3.up, lew), true, true, r * .92f);
                Klod++;
            }
        }
    }
    public static int Klod;

    // the fence round the site (post and three rails, timber), 26 m in from its edges; the east side at x -8 with the road's
    // gate; colliders per span
    public static int Ogrodzenie;
    static void Plot(BraxChampionsMeshBatch b)
    {
        float i0 = X0 + FenceInset, j0 = Z0 + FenceInset, j1 = Z1 - FenceInset, i1 = PlotWschodX;
        var linie = new[] { (new Vector2(i0, j0), new Vector2(i0, j1)), (new Vector2(i0, j1), new Vector2(i1, j1)), (new Vector2(i1, j1), new Vector2(i1, j0)), (new Vector2(i1, j0), new Vector2(i0, j0)) };
        Ogrodzenie = 0;
        foreach (var (a, c) in linie)
        {
            float len = Vector2.Distance(a, c); int n = Mathf.Max(1, Mathf.CeilToInt(len / 2.5f));
            for (int k = 0; k <= n; k++)
            {
                var p = Vector2.Lerp(a, c, k / (float)n);
                if (Mathf.Abs(p.x - PlotWschodX) < .1f && Mathf.Abs(p.y - DrogaZ) < DrogaPol + 1.5f) continue;   // the road's gate
                float y = Grunt(p.x, p.y);
                b.Box(drewno, new Vector3(p.x, y + .55f, p.y), new Vector3(.12f, 1.25f, .12f));
                if (k == n) break;
                var p1 = Vector2.Lerp(a, c, (k + 1) / (float)n);
                if (Mathf.Abs(p1.x - PlotWschodX) < .1f && Mathf.Abs(p1.y - DrogaZ) < DrogaPol + 1.5f) continue;
                float y1 = Grunt(p1.x, p1.y); var mid = (p + p1) * .5f; float l = Vector2.Distance(p, p1);
                float yaw = Mathf.Atan2(p1.x - p.x, p1.y - p.y) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(y1 - y, l) * Mathf.Rad2Deg;
                var rq = Quaternion.Euler(pitch, yaw, 0f);
                foreach (float hy in new[] { .3f, .65f, 1.0f }) b.Box(drewno, new Vector3(mid.x, (y + y1) * .5f + hy, mid.y), new Vector3(.05f, .12f, Mathf.Sqrt(l * l + (y1 - y) * (y1 - y))), rq);
                W.Kolizja(new Vector3(mid.x, (y + y1) * .5f + 1.2f, mid.y) * K, new Vector3(.25f, 2.4f + Mathf.Abs(y1 - y), l) * K, Quaternion.Euler(0f, yaw, 0f));
                Ogrodzenie += Mathf.RoundToInt(l);
            }
        }
    }

    /// <summary>The grandstand's seats (owner 30.11 16:11: "Jak trybuna bez krzeseł? … trybunę możemy obić sami, zrobić obicie z
    /// Poly Haven … tu nie trzeba żadnych modeli … obicie, drewno, wszystko"): on each of the six tiers a row of seats facing the
    /// track, 0.52 m apart - a teak shell (seat and back, the back leaning 8 deg), black leather cushions on both (Poly Haven
    /// Leather White taken to black, its grain kept), a graphite steel pedestal and arm; three blocks with two 1.2 m aisles
    /// between them, each aisle with a concrete half step on every tier (0.225 m: a stair up the stand).</summary>
    public static int Krzesel;
    static void Krzesla(BraxChampionsMeshBatch b, float gx0, float gx1, float gz, float y)
    {
        var teak = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_teak", "teak_veneer", 1f, Color.white);
        var skoraK = BraxChampionsFoundation.SourceMaterial("tor_kladow_trybuna_skora", "leather_white", .3f, new Color(.17f, .17f, .18f));
        const float rozstaw = .52f, przejscie = 1.2f;
        float blok = (gx1 - gx0 - 2f * przejscie) / 3f; Krzesel = 0;
        var przejscia = new[] { gx0 + blok, gx0 + 2f * blok + przejscie };          // each aisle's west edge
        var oparcie = Quaternion.Euler(8f, 0f, 0f);                                 // the back's top leans away from the track (+z)
        for (int r = 0; r < 6; r++)
        {
            float z0 = gz + r * .85f, ty = y + .45f * (r + 1), zt = z0 + .85f - .10f;   // the seat's back line
            foreach (float ax in przejscia)
                b.BoxMinMax(betonTrybuny, ax, ax + przejscie, ty - .45f, ty - .225f, z0 - .42f, z0);   // the aisle's half step up to this tier
            for (int k = 0; k < 3; k++)
            {
                float bx0 = gx0 + k * (blok + przejscie) + .2f, bx1 = bx0 + blok - .4f; int n = Mathf.FloorToInt((bx1 - bx0) / rozstaw) + 1;
                float x0 = (bx0 + bx1) * .5f - (n - 1) * rozstaw * .5f;
                for (int j = 0; j < n; j++)
                {
                    float sx = x0 + j * rozstaw, sz = zt - .22f;
                    b.BoxMinMax(czern, sx - .025f, sx + .025f, ty, ty + .38f, sz - .025f, sz + .025f);              // the pedestal
                    b.BoxMinMax(czern, sx - .02f, sx + .02f, ty + .34f, ty + .38f, sz, zt + .02f);                   // its arm to the back
                    b.BoxMinMax(teak, sx - .23f, sx + .23f, ty + .38f, ty + .405f, sz - .22f, sz + .22f);            // the seat's shell
                    b.RoundedBox(skoraK, new Vector3(sx, ty + .435f, sz - .01f), new Vector3(.44f, .06f, .40f), .02f, 2);   // its cushion
                    b.Box(teak, new Vector3(sx, ty + .64f, zt + .04f), new Vector3(.46f, .44f, .025f), oparcie);    // the back's shell
                    b.RoundedBox(skoraK, new Vector3(sx, ty + .655f, zt + .005f), new Vector3(.42f, .34f, .05f), .02f, oparcie, 2);   // its cushion
                    W.Siedzisko(new Vector3(sx, ty+.465f, sz-.01f)*K, Vector3.back, "TRYBUNA QUAD");
                    Krzesel++;
                }
            }
        }
    }

    // ---------------------------------------------------------------- the paddock: the rental booth, the quads, the grandstand,
    // the start gate, the START / META arch, the light masts, the banners; the lap timer
    static BraxChampionsTorCzas Paddock(Transform g, BraxChampionsMeshBatch b)
    {
        var o = Linia(); float y = PaddockY;
        // the paddock's building (owner's site concept 30.11): the main hall with the VIP terrace, the rental, the garage along the
        // car park's west side, the gate portal over the road (BraxChampionsKlubKladow)
        var czas = new GameObject("TOR DO KŁADÓW | pomiar czasu okrążenia").AddComponent<BraxChampionsTorCzas>();
        czas.transform.SetParent(g, false);
        var wolne = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Source/Mistrzowie/Audio/Klad/klad_silnik_wolne.ogg");
        var jazda = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Source/Mistrzowie/Audio/Klad/klad_silnik_jazda.ogg");
        if (!wolne || !jazda) throw new InvalidOperationException("BRAX_KLAD_AUDIO_BRAK: zaimportuj oba prawdziwe nagrania OGG quada przed zapisem świata");
        BraxChampionsKlubKladow.Zbuduj(g, b, y, czas, wolne, jazda);
        Klady = BraxChampionsKlubKladow.Klady;
        // the grandstand over the start straight: 30 m, six rows (0.45 m up, 0.85 m deep), steel frame, black seats
        float gx0 = -152f, gx1 = -108f, gz = 940f;
        for (int r = 0; r < 6; r++)
        {
            float z0 = gz + r * .85f, ty = y + .45f * (r + 1);
            b.BoxMinMax(betonTrybuny, gx0, gx1, y, ty, z0, z0 + .85f);
            W.Kolizja(new Vector3((gx0 + gx1) * .5f, (y + ty) * .5f, z0 + .425f) * K, new Vector3(gx1 - gx0, ty - y, .85f) * K, Quaternion.identity);
        }
        Krzesla(b, gx0, gx1, gz, y);
        b.BoxMinMax(panelTrybuny, gx0, gx1, y + 2.7f, y + 3.6f, gz + 5.1f, gz + 5.2f);   // the back rail panel (graphite facade panels)
        b.BoxMinMax(stal, gx0, gx1, y + 3.6f, y + 3.65f, gz + 5.08f, gz + 5.22f);       // its steel capping
        // the cheek walls at both ends (owner 30.11 15:07, the grandstand's photo: its tiers' raw ends showed): graphite panels
        // stepping up with the rows, 0.9 m over each tier, a steel capping on every step; their colliders
        foreach (var (cx0, cx1) in new[] { (gx0 - .25f, gx0), (gx1, gx1 + .25f) })
        {
            for (int r = 0; r < 6; r++)
            {
                float z0 = gz + r * .85f, ty = y + .45f * (r + 1) + .9f;
                b.BoxMinMax(panelTrybuny, cx0, cx1, y, ty, z0 - (r == 0 ? .25f : 0f), z0 + .85f + (r == 5 ? .1f : 0f));
                b.BoxMinMax(stal, cx0 - .02f, cx1 + .02f, ty, ty + .05f, z0 - (r == 0 ? .27f : 0f), z0 + .85f + (r == 5 ? .12f : 0f));
            }
            W.Kolizja(new Vector3((cx0 + cx1) * .5f, y + 1.8f, gz + 2.55f) * K, new Vector3(.25f, 3.6f, 5.4f) * K, Quaternion.identity);
        }
        BraxChampionsLetters3D.Text(b, zloto, czern, "BRAXHORN QUAD CROSS", new Vector3((gx0 + gx1) * .5f, y + 2.85f, gz + 5.08f), 180f, .55f, .06f, .12f, gx1 - gx0 - 4f);
        // its roof (the owner's site concept 30.11: STANDS - a covered grandstand): a flat black roof 6.2 m up, its soffit timber,
        // on six steel columns behind the back rail, raking struts to its front; two flags at its east end
        {
            float ry = y + 6.2f, rz0 = gz - 1.6f, rz1 = gz + 6.1f, cz = gz + 5.6f;
            b.BoxMinMax(dachTrybuny, gx0 - .6f, gx1 + .6f, ry, ry + .3f, rz0, rz1);
            b.BoxMinMax(sufitTrybuny, gx0 - .5f, gx1 + .5f, ry - .04f, ry, rz0 + .1f, rz1 - .1f);
            // 9.12 its finished front edge: a brushed steel fascia over the roof's edge, as a stand's roof is closed
            b.BoxMinMax(stal, gx0 - .62f, gx1 + .62f, ry - .22f, ry + .34f, rz0 - .05f, rz0);
            for (int k = 0; k < 6; k++)
            {
                float cx = Mathf.Lerp(gx0 + .4f, gx1 - .4f, k / 5f);
                // 9.12 the roof's rafter over each column, front to back under the soffit: a steel I-beam (two flanges and the web)
                b.BoxMinMax(czern, cx - .08f, cx + .08f, ry - .055f, ry - .04f, rz0 + .1f, rz1 - .2f);
                b.BoxMinMax(czern, cx - .006f, cx + .006f, ry - .275f, ry - .055f, rz0 + .1f, rz1 - .2f);
                b.BoxMinMax(czern, cx - .08f, cx + .08f, ry - .29f, ry - .275f, rz0 + .1f, rz1 - .2f);
                b.BoxMinMax(czern, cx - .12f, cx + .12f, y, ry - .04f, cz - .12f, cz + .12f);
                b.Tube(czern, new Vector3(cx, y + 3.9f, cz - .1f), new Vector3(cx, ry - .06f, gz - .6f), .07f, 8);
                W.Kolizja(new Vector3(cx, y + 3.1f, cz) * K, new Vector3(.24f, 6.2f, .24f) * K, Quaternion.identity);
            }
            // 10.12 (owner 02:55 "po parę sztuk ... podubluj", 02:56 the city's flag "w paru miejscach"): three masts, his TOR
            // QUADÓW banners either side of the city's flag MIASTO MISTRZÓW (the BRAXHORN ensign without his pictures)
            var obrazy = new[] { BraxChampionsFlagi.TorQuadow, BraxChampionsFlagi.Miasto, BraxChampionsFlagi.TorQuadow };
            int nf = 0;
            foreach (float fx in new[] { gx1 + 2.2f, gx1 + 4.6f, gx1 + 7.0f })
            {
                float fz = gz - .8f;
                b.Cylinder(stal, new Vector3(fx, y, fz), .06f, 9f, 10);
                // 10.12 (owner 9.12 19:47 "każda flaga ma powiewać"): the BRAXHORN ensign waving from the mast (BraxChampionsFlagi),
                // 1.8 x 1.2 m, instead of the still black banner with the gold bull
                string obraz = obrazy[nf]; nf++;
                BraxChampionsFlagi.Flaga(g, "TOR KŁADÓW: flaga " + obraz + " " + nf + " (powiewa)", obraz, BraxChampionsFlagi.Braxhorn,
                    new Vector3(fx + .06f, y + 8.9f, fz) * K, Vector3.right, 2.2f, K, .08f, 3.0f);
                W.Kolizja(new Vector3(fx, y + 4.5f, fz) * K, new Vector3(.14f, 9f, .14f) * K, Quaternion.identity);
            }
        }
        // the START / META gantry over the finish line (9.12 11:58 the owner, of the black box arch: "tam gdzie start, to takie
        // sztuczne wygląda, widać takie z kodu, nie?"; 13:55 "No i ta brama start też premium bardziej, nie?"): as at real
        // races, an aluminium box truss - two towers and a beam across - the beam wrapped in a black banner: BRAXHORN and
        // the chequered blocks on both its faces (BramaMety)
        int im = IndeksMety();
        float my = Tor(im, 0f), half = Szer * .5f + Pobocze + .8f, mz = o.z[im];
        BramaMety(b, my, mz, half);
        // 10.12 (owner 04:53 "głośniki dać też na kładach, żeby jakiś komentator był"; 05:07 "daj tą 2"): his speakers round the
        // start / finish - under the grandstand's roof, under the gantry, on the light masts - and the commentator over them
        try { BraxChampionsKomentatorToru.Zbuduj(g, czas, y, gx0, gx1, gz, my, mz, half, MetaX); }
        catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI TOR_KOMENTATOR: " + e.GetType().Name + ": " + e.Message); }
        // the finish line itself: a white band across the track
        b.BoxMinMax(biel, MetaX - .25f, MetaX + .25f, my + .04f, my + .07f, mz - Szer * .5f, mz + Szer * .5f);
        // the start gate: a concrete pad (the five places behind the bars, the bars lying on it in front when no race is on)
        // and the steel hinge beam across the track; the five drop bars move (the race: Wyscig)
        int ig = IndeksBramki();
        float gy = Tor(ig, 0f), gzc = o.z[ig];
        b.BoxMinMax(beton, BramkaX - .7f, BramkaX + 2.6f, gy - .2f, gy + .08f, gzc - Szer * .5f, gzc + Szer * .5f);
        b.BoxMinMax(stal, BramkaX - .14f, BramkaX - .04f, gy + .08f, gy + .12f, gzc - Szer * .5f + .02f, gzc + Szer * .5f - .02f);
        // light masts (4) round the paddock
        foreach (var (lx, lz) in new[] { (-157f, 952f), (-157f, 1005f), (-33f, 1005f) })      // (the south-east one: the car park's lamps)
        {
            b.Cylinder(stal, new Vector3(lx, y, lz), .14f, 9f, 10);
            b.BoxMinMax(czern, lx - .6f, lx + .6f, y + 9f, y + 9.4f, lz - .3f, lz + .3f);
            b.BoxMinMax(led, lx - .55f, lx + .55f, y + 8.98f, y + 9.0f, lz - .25f, lz + .25f);
            W.Kolizja(new Vector3(lx, y + 4.5f, lz) * K, new Vector3(.3f, 9f, .3f) * K, Quaternion.identity);
        }
        // the banners on the paddock's south side along the start straight: three black panels with BRAXHORN
        foreach (float px in new[] { -98f })                             // (the middle one gave way to the VIP terrace, the east one to the car park)
        {
            float pz = PZ0 - .5f;
            // the panel between two square black posts at its ends (they had been thin steel poles through its face - owner
            // 30.11 16:39 "te słupy … na szyldach, ale strasznie")
            foreach (float sx in new[] { -1f, 1f }) b.BoxMinMax(czern, px + sx * 3.2f - .07f + sx * .07f, px + sx * 3.2f + .07f + sx * .07f, y - .3f, y + 1.9f, pz - .07f, pz + .07f);
            b.BoxMinMax(czern, px - 3.2f, px + 3.2f, y + .7f, y + 1.8f, pz - .02f, pz + .02f);
            BraxChampionsLetters3D.Text(b, zloto, czern, "BRAXHORN", new Vector3(px, y + .95f, pz - .03f), 180f, .55f, .03f, .14f, 5.6f);
        }
        // the lap timer's line: the centre every 5 m from the finish line on (world)
        var pkt = new List<Vector3>(); float s0 = o.s[im], nast = 0f;
        for (int k = 0; k < o.N; k++)
        {
            int i = (im + k) % o.N; float s = ((o.s[i] - s0) % o.dlugosc + o.dlugosc) % o.dlugosc;
            if (s < nast) continue; nast = s + 5f;
            pkt.Add(new Vector3(o.x[i], Tor(i, 0f), o.z[i]) * K);
        }
        czas.punkty = pkt.ToArray(); czas.polSzerokosci = (Szer * .5f + Pobocze) * K;
        return czas;
    }

    // ---------------------------------------------------------------- the race (owner 24.11 12:57: "wyścig z rywalami")
    static int NaProstejStartu(float x) { var o = Linia(); int best = 0; float bd = float.MaxValue; for (int i = 0; i < o.N; i++) { float d = Mathf.Abs(o.x[i] - x) + (o.z[i] > 905f ? 0f : 1000f); if (d < bd) { bd = d; best = i; } } return best; }
    public static int IndeksBramki() => NaProstejStartu(BramkaX);
    public static int IndeksMety() => NaProstejStartu(MetaX);

    // the riding speed along the line (real m/s): a corner from its radius and its berm (the friction of the dirt 0.7 with the
    // 13 deg bank: v^2 = g R (mu + tan b) / (1 - mu tan b)), the obstacles' own speeds, the braking (5 m/s2) for what comes
    public const float KrokWyscigu = 2f, MuWyscigu = .7f, VProsta = 23f, HamowanieAI = 5f, RozpedAI = 2f, VToczenie = 7f;
    public const int Okrazen = 2;                                   // the loop is 2.5 km: two laps, ~8 min
    /// <summary>A double's jump speed (real m/s): the take-off's lip angle (its face: Rampa, 6 m), the flight from the lip over
    /// the gap and the second one's top to 4 m down its landing (the middle of the safe range).</summary>
    public static float VSkoku(Przeszkoda p)
    {
        float kat = (float)Math.Atan(p.h / 6f / (1f - .15f));
        float dl = .4f + 5f + 4f + 5f + .4f + 4f;
        return Mathf.Sqrt(9.81f * dl / Mathf.Sin(2f * kat));
    }
    public sealed class ProfilW { public Vector3[] p, lewo; public float[] v, szer; public bool[] skok; public float sMety; public List<string> doubles = new List<string>(); }
    static ProfilW profilW;
    public static ProfilW ProfilWyscigu()
    {
        if (profilW != null) return profilW;
        var o = Linia(); float L = o.dlugosc; int ig = IndeksBramki(), im = IndeksMety();
        float sG = o.s[ig]; int n = Mathf.FloorToInt(L / KrokWyscigu);
        var w = new ProfilW { p = new Vector3[n], lewo = new Vector3[n], v = new float[n], szer = new float[n], skok = new bool[n] };
        w.sMety = ((o.s[im] - sG) % L + L) % L;
        var sl = new float[n];
        float T(float s, Przeszkoda q) { float t = s - q.s0; if (t > L * .5f) t -= L; if (t < -L * .5f) t += L; return t; }
        for (int k = 0; k < n; k++)
        {
            float s = (sG + k * KrokWyscigu) % L; sl[k] = s; int i = Indeks(s);
            w.p[k] = new Vector3(o.x[i], Tor(i, 0f), o.z[i]); w.lewo[k] = new Vector3(-o.tz[i], 0f, o.tx[i]); w.szer[k] = o.w[i];
            float kr = Mathf.Abs(o.kr[i]), tb = Mathf.Abs(Przechyl(i)), v = VProsta;
            if (kr > 1e-4f) v = Mathf.Min(v, Mathf.Sqrt(9.81f * (MuWyscigu + tb) / Mathf.Max(.2f, 1f - MuWyscigu * tb) / kr));
            foreach (var q in ulozone)
            {
                float t = T(s, q);
                switch (q.typ)
                {
                    case Typ.Stol:
                        if (DuzaRampa(q))
                        {
                            if (t > -q.od && t < q.dl)
                            {
                                w.skok[k] = true;
                                float lip = q.h >= 4.5f ? 17.5f : 16.5f;
                                // Compensate the climb before the lip, then brake for the turn.
                                float rise = Mathf.Max(0f, q.h - Jeden(q, Mathf.Max(0f, t)));
                                float target = t < Najazd(q) ? Mathf.Sqrt(lip * lip + 2f * 9.81f * rise) : lip;
                                v = Mathf.Min(v, target);
                            }
                        }
                        else if (t > -20f && t < q.dl) v = Mathf.Min(v, q.h >= 1.8f ? 17f : 12.5f);
                        break;
                    case Typ.Podwojna: if (t > -35f && t < q.dl) { w.skok[k] = true; v = Mathf.Min(v, VSkoku(q)); } break;
                    case Typ.Schodek: if (t > -15f && t < q.dl) v = Mathf.Min(v, 11f); break;
                    case Typ.Fale: if (t > -10f && t < q.dl) v = Mathf.Min(v, 12f); break;
                    case Typ.Muldy: if (t > -8f && t < q.dl) v = Mathf.Min(v, 9f); break;
                    case Typ.Gorka: if (t > 30f && t < q.dl) v = Mathf.Min(v, 16f); break;
                    case Typ.Brod: if (t > -10f && t < q.dl + 5f) v = Mathf.Min(v, 8f); break;
                    case Typ.Bloto: if (t > -10f && t < q.dl) v = Mathf.Min(v, 8f); break;
                    case Typ.Klody: if (t > -8f && t < q.dl) v = Mathf.Min(v, 5f); break;      // over the logs at a walk
                }
            }
            w.v[k] = v;
        }
        Hamuj(w.v);
        // a double the slower quad cannot get up to its speed for (out of a turn): rolled over (up, down, up, down) instead
        var r = new float[n]; float prev = w.v[n - 1];
        for (int pass = 0; pass < 2; pass++) for (int k = 0; k < n; k++) { r[k] = Mathf.Min(w.v[k], Mathf.Sqrt(prev * prev + 2f * RozpedAI * KrokWyscigu)); prev = r[k]; }
        foreach (var q in ulozone)
        {
            if (q.typ != Typ.Podwojna) continue;
            int kf = -1; for (int k = 0; k < n; k++) { float t = T(sl[k], q); if (t >= 0f && t < KrokWyscigu) { kf = k; break; } }
            if (kf < 0) continue;
            bool skacze = r[kf] >= VSkoku(q) - .5f;
            w.doubles.Add("PODWOJNA h=" + q.h + " s0=" + q.s0.ToString("F0") + " v_skoku=" + (VSkoku(q) * 3.6f).ToString("F0") + "km/h rozped=" + (r[kf] * 3.6f).ToString("F0") + "km/h " + (skacze ? "SKACZE" : "TOCZY"));
            if (skacze) continue;
            for (int k = 0; k < n; k++) { float t = T(sl[k], q); if (t > -35f && t < q.dl) w.v[k] = Mathf.Min(w.v[k], VToczenie); }
        }
        Hamuj(w.v);
        return profilW = w;
    }
    static void Hamuj(float[] v)
    {
        int n = v.Length;
        for (int pass = 0; pass < 2; pass++) for (int k = n - 1; k >= 0; k--) v[k] = Mathf.Min(v[k], Mathf.Sqrt(v[(k + 1) % n] * v[(k + 1) % n] + 2f * HamowanieAI * KrokWyscigu));
    }

    // the four rivals (BraxChampionsKladRywal): two sport Raptors, two utility Ranchers, each rider in his quad's colours; in
    // the gate's places 1, 2, 4, 5 (the player in the middle), each keeping to his side of the track (its lane, metres left)
    public static readonly (string model, string kolor, string imie, int numer, Color stroj, Color akcent, float umiejetnosc, float pas)[] Rywale =
    {
        ("raptor", "pomaranczowy", "SZYMON", 11, new Color(1f, .42f, .02f), new Color(.05f, .05f, .05f), .95f, 2.2f),
        ("raptor", "fioletowy", "KAMIL", 27, new Color(.38f, .16f, .66f), new Color(.92f, .92f, .9f), .91f, 1.0f),
        ("rancher", "niebieski", "WOJTEK", 5, new Color(.08f, .2f, .65f), new Color(.92f, .92f, .9f), .97f, -1.0f),
        ("rancher", "bialy", "DAMIAN", 63, new Color(.92f, .92f, .9f), new Color(.75f, .06f, .05f), .9f, -2.2f),
    };
    public const float ParkX = -100f, ParkZ = 962f, ParkKrok = 4.5f;            // the riders' park in the paddock, by the start
    public const float TablicaX = -118f, TablicaZ = 888f, TablicaW = 10f, TablicaH = 5f, TablicaNad = 5f, TablicaObrot = 15f;   // the big screen in the infield (9.12: raised 2 m, turned 15 deg east)
    public static int Rywali, Belek;

    // a part that moves (a gate bar): its own mesh about its hinge, nothing of it static
    static Transform Ruchomy(Transform g, string nazwa, Vector3 piwot, Action<BraxChampionsMeshBatch> rysuj)
    {
        var p = new GameObject(nazwa).transform; p.SetParent(g, false); p.localPosition = piwot * K;
        var bb = new BraxChampionsMeshBatch(); rysuj(bb);
        bb.Build(p, nazwa + " | siatka", Folder, true, K);
        foreach (var tr in p.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, (StaticEditorFlags)0);
        Trojkaty += bb.Triangles;
        return p;
    }

    static BraxChampionsWyscig Wyscig(Transform g, BraxChampionsMeshBatch b)
    {
        var o = Linia(); var pr = ProfilWyscigu(); float y = PaddockY;
        var w = new GameObject("TOR DO KŁADÓW | wyścig z rywalami (2 okrążenia)").AddComponent<BraxChampionsWyscig>();
        w.transform.SetParent(g, false);
        int n = pr.p.Length;
        w.punkty = new Vector3[n]; w.lewo = new Vector3[n]; w.vCel = new float[n]; w.skok = new bool[n]; w.szer = new float[n];
        for (int k = 0; k < n; k++) { w.punkty[k] = pr.p[k] * K; w.lewo[k] = pr.lewo[k]; w.vCel[k] = pr.v[k]; w.skok[k] = pr.skok[k]; w.szer[k] = pr.szer[k]; }
        w.krok = KrokWyscigu; w.dlugosc = o.dlugosc; w.sMety = pr.sMety; w.polSzerokosci = Szer * .5f + Pobocze; w.K = K; w.okrazen = Okrazen;
        // the gate: five places behind the bars, facing west down the start straight; the bars on their hinges (down: lying
        // forward on the pad, up: 0.42 m over the hinge, FIM's 50 cm over the ground)
        int ig = IndeksBramki(); float gy = Tor(ig, 0f), gzc = o.z[ig], bw = Szer / 5f;
        w.sloty = new Vector3[5]; w.belki = new Transform[5];
        w.kierunekStartu = Quaternion.LookRotation(Vector3.left, Vector3.up);
        w.belkaGora = Quaternion.identity; w.belkaDol = Quaternion.Euler(0f, 0f, 90f);
        for (int k = 0; k < 5; k++)
        {
            float zc = gzc - Szer * .5f + (k + .5f) * bw;
            w.sloty[k] = new Vector3(BramkaX + 1.45f, gy + .08f, zc) * K;
            var mat = k % 2 == 0 ? czerwien : biel; float hz = bw * .5f - .08f;
            var t = Ruchomy(g, "TOR DO KŁADÓW | maszyna startowa: belka " + (k + 1), new Vector3(BramkaX - .09f, gy + .12f, zc), bb => bb.BoxMinMax(mat, -.03f, .03f, .005f, .425f, -hz, hz));
            t.localRotation = w.belkaDol; w.belki[k] = t; Belek++;
        }
        // the start zone round the gate: behind it, and the lane's mouth 13 m before it (WjazdNaTor)
        w.strefaStartu = new Vector3(BramkaX, gy, gzc) * K; w.strefaPromien = 24f;
        // the riders' park: the four rivals on their quads, a black board with PARK ZAWODNIKÓW behind them
        var wolne = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Source/Mistrzowie/Audio/Klad/klad_silnik_wolne.ogg");
        var jazda = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Source/Mistrzowie/Audio/Klad/klad_silnik_jazda.ogg");
        var lista = new List<BraxChampionsKladRywal>();
        for (int i = 0; i < Rywale.Length; i++)
        {
            var r = Rywale[i];
            try
            {
                var rv = BraxChampionsKlady.PostawRywala(g, r.model, r.kolor, r.imie, r.numer, new Vector3(ParkX + i * ParkKrok, y, ParkZ) * K, 180f, r.stroj, r.akcent, r.umiejetnosc, r.pas, wolne, jazda);
                if (rv) { lista.Add(rv); Rywali++; }
            }
            catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI TOR_KLADOW_RYWAL " + r.imie + ": " + e.Message); }
        }
        w.rywale = lista.ToArray();
        float px0 = ParkX - 2f, px1 = ParkX + 3f * ParkKrok + 2f, pz = ParkZ + 4.5f;
        // the board between two square black posts at its ends (thin steel poles behind it before - owner 30.11 16:39)
        foreach (float sx in new[] { px0 - .07f, px1 + .07f }) { b.BoxMinMax(czern, sx - .07f, sx + .07f, y - .3f, y + 2.45f, pz - .03f, pz + .11f); W.Kolizja(new Vector3(sx, y + 1.2f, pz + .04f) * K, new Vector3(.14f, 2.4f, .14f) * K, Quaternion.identity); }
        b.BoxMinMax(czern, px0, px1, y + 1.55f, y + 2.35f, pz, pz + .08f);
        BraxChampionsLetters3D.Text(b, zloto, czern, "PARK ZAWODNIKÓW", new Vector3((px0 + px1) * .5f, y + 1.75f, pz - .02f), 180f, .42f, .03f, .12f, px1 - px0 - 1.2f);
        // the LED board in the infield across the start straight, facing the grandstand and the paddock: a black frame on two
        // steel legs, the screen (192 x 96 LEDs, ~5 cm each) 3 cm in front of it
        // (9.12 13:54 the owner: "A ten telebim dobrze stoi? Tak żeby z trybu było widać? I z góry ... z poddasza?", "Czy on
        // powinien pod skosem bardziej stać?": turned 15 deg to the east - between the grandstand (12 deg west of its face) and
        // the VIP terrace (40 deg east) - and raised 2 m with the TOP 10 board, so the finish gantry hides it from no seat)
        float gb = Grunt(TablicaX, TablicaZ), yb = gb + TablicaNad, yt = yb + TablicaH;
        var obrot = Quaternion.Euler(0f, TablicaObrot, 0f);
        Vector3 P(float lx, float py, float lz) => new Vector3(TablicaX, py, TablicaZ) + obrot * new Vector3(lx, 0f, lz);
        b.Box(czern, P(0f, (yb + yt) * .5f, -.05f), new Vector3(TablicaW + .6f, TablicaH + .6f, .4f), obrot);
        foreach (float lx in new[] { -3f, 3f })
        {
            b.Cylinder(stal, P(lx, gb - .4f, -.05f), .18f, TablicaNad + .2f, 12);
            W.Kolizja(P(lx, gb + TablicaNad * .5f, -.05f) * K, new Vector3(.4f, TablicaNad + .4f, .4f) * K, obrot);
        }
        W.Kolizja(P(0f, (yb + yt) * .5f, -.05f) * K, new Vector3(TablicaW + .6f, TablicaH + .6f, .4f) * K, obrot);
        // (9.12 13:24 the owner: the pixel race board gone - its screen now the live big screen of the track's TV cameras,
        // BraxChampionsTelebimTor / BraxChampionsTelebim; the race's positions and times stay on the rider's screen)
        var ekran = BraxChampionsTelebimTor.MaterialEkranu();
        var be = new BraxChampionsMeshBatch();
        // seen from its front (looking at it) its left is its east end: u 0 there
        float hw = TablicaW * .5f;
        be.QuadUV(ekran, P(hw, yb, .18f), P(hw, yt, .18f), P(-hw, yt, .18f), P(-hw, yb, .18f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        var te = be.Build(g, "TOR DO KŁADÓW | telebim (ekran)", Folder, false, K);
        var ekrany = te.GetComponentsInChildren<MeshRenderer>(true); w.tablica = null;
        Trojkaty += be.Triangles;
        BraxChampionsTelebimTor.Zbuduj(g, b, w, ekrany.Length > 0 ? ekrany[0] : null);
        TablicaTop(g, b);
        Debug.Log("MISTRZOWIE_TOR_KLADOW_WYSCIG punkty=" + n + " meta=" + pr.sMety.ToString("F0") + "m rywale=" + Rywali + " belki=" + Belek + " " + string.Join(" | ", pr.doubles));
        return w;
    }

    // ---------------------------------------------------------------- the START / META gantry
    /// <summary>The finish line's gantry (owner 9.12 11:58 / 13:55: the black box arch looked made by code - "premium bardziej"):
    /// event truss as at real races - 40 cm square aluminium box truss (four 50 mm chords, 20 mm zigzag braces on every face):
    /// two 6 m towers on steel base plates just past the shoulders, a beam across at 5.6-6 m on corner blocks; round the beam
    /// a black banner (0.5 m), on both its faces BRAXHORN in the region's gold letters and a chequered block at each end.
    /// See-through below the beam: it hides little of the big screens and the track behind it (from the grandstand's far
    /// half the banner's strip may cross a screen). Its towers' colliders as the arch's were.</summary>
    static void BramaMety(BraxChampionsMeshBatch b, float my, float mz, float half)
    {
        const float a = .2f, rc = .025f, rb = .01f, Wys = 6f, Belka = .4f;
        float y0 = my - .02f, y1 = my + Wys, yB0 = y1 - Belka;
        var baner = BraxChampionsFoundation.SourceMaterial("tor_kladow_baner", "leather_white", .5f, new Color(.05f, .05f, .055f));
        // a truss: four chords from p0 to p1 (the square's half a, its sides along u and v), the zigzag braces on its 4 faces
        void Kratownica(Vector3 p0, Vector3 p1, Vector3 u, Vector3 v)
        {
            var c = new[] { u * (a - rc) + v * (a - rc), u * (a - rc) - v * (a - rc), -u * (a - rc) - v * (a - rc), -u * (a - rc) + v * (a - rc) };
            foreach (var d in c) b.Tube(stal, p0 + d, p1 + d, rc, 8);
            float L = Vector3.Distance(p0, p1); int n = Mathf.Max(1, Mathf.RoundToInt(L / .5f)); var kier = (p1 - p0) / n;
            for (int f = 0; f < 4; f++)
            {
                var e0 = c[f]; var e1 = c[(f + 1) % 4];
                for (int k = 0; k < n; k++) b.Tube(stal, p0 + kier * k + (k % 2 == 0 ? e0 : e1), p0 + kier * (k + 1) + (k % 2 == 0 ? e1 : e0), rb, 5);
            }
        }
        foreach (float sz in new[] { -1f, 1f })
        {
            float zt = mz + sz * half;
            b.BoxMinMax(czern, MetaX - .45f, MetaX + .45f, my - .4f, my + .02f, zt - .45f, zt + .45f);                   // the base plate
            Kratownica(new Vector3(MetaX, y0, zt), new Vector3(MetaX, yB0 - .02f, zt), Vector3.right, Vector3.forward);    // the tower
            b.BoxMinMax(stal, MetaX - a - .02f, MetaX + a + .02f, yB0 - .02f, y1 + .02f, zt - a - .02f, zt + a + .02f);   // its corner block
            W.Kolizja(new Vector3(MetaX, my + 2.9f, zt) * K, new Vector3(.5f, 6f, .5f) * K, Quaternion.identity);
        }
        Kratownica(new Vector3(MetaX, yB0 + a, mz - half + a + .02f), new Vector3(MetaX, yB0 + a, mz + half - a - .02f), Vector3.right, Vector3.up);   // the beam
        // the banner wrapped round the beam (its two faces, 0.5 m: the beam's height and 5 cm over and under - not a sheet under
        // it, which hid the big screens from half the grandstand): BRAXHORN in the middle, a chequered block at each end
        float bz0 = mz - half + a + .1f, bz1 = mz + half - a - .1f, by0 = yB0 - .05f, by1 = y1 + .05f;
        foreach (float sx in new[] { -1f, 1f })
        {
            float xb = MetaX + sx * (a + .01f), xf = xb + sx * .004f;
            b.BoxMinMax(baner, xb - .004f, xb + .004f, by0, by1, bz0, bz1);
            foreach (float zk in new[] { bz0 + .05f, bz1 - .05f - 1.5f })                              // the chequered blocks, 1.5 m
                for (int c = 0; c < 6; c++)
                    for (int rr = 0; rr < 2; rr++)
                        if ((c + rr) % 2 == 0)
                            b.BoxMinMax(biel, Mathf.Min(xf, xf + sx * .002f), Mathf.Max(xf, xf + sx * .002f), by0 + .05f + rr * .2f, by0 + .05f + (rr + 1) * .2f, zk + c * .25f, zk + (c + 1) * .25f);
            BraxChampionsLetters3D.Text(b, zloto, czern, "BRAXHORN", new Vector3(xf, by0 + .1f, mz), sx * 90f, .3f, .012f, .14f, bz1 - bz0 - 4f);
        }
    }

    // North face of the rear of the grandstand. Roof ends at z=946.10.
    // The TV remains on the infield, facing the seated spectators.
    public const float TopX = -130f, TopZ = 946.65f, TopW = 9.6f, TopH = 4.8f, TopNad = 1.3f, TopObrot = 0f;
    static void TablicaTop(Transform g, BraxChampionsMeshBatch b)
    {
        float y = PaddockY, yb = y + TopNad, yt = yb + TopH, hw = TopW * .5f;
        var obrot = Quaternion.Euler(0f, TopObrot, 0f);
        Vector3 P(float lx, float py, float lz) => new Vector3(TopX, py, TopZ) + obrot * new Vector3(lx, 0f, lz);
        b.Box(czern, P(0f, (yb + yt) * .5f, -.05f), new Vector3(TopW + .6f, TopH + .6f, .4f), obrot);
        foreach (float lx in new[] { -3f, 3f })
        {
            b.Cylinder(stal, P(lx, y - .4f, -.05f), .16f, TopNad + .2f, 12);
            W.Kolizja(P(lx, y + TopNad * .5f, -.05f) * K, new Vector3(.36f, TopNad + .4f, .36f) * K, obrot);
        }
        W.Kolizja(P(0f, (yb + yt) * .5f, -.05f) * K, new Vector3(TopW + .6f, TopH + .6f, .4f) * K, obrot);
        var ekran = BraxChampionsHarbour.Surface("tor_kladow_tablica_led", Color.white, .35f, 0f, new Color(1.6f, 1.6f, 1.6f));   // the race board's screen
        var be = new BraxChampionsMeshBatch();
        // seen from its front (looking at it) its left is its east end: u 0 there
        be.QuadUV(ekran, P(hw, yb, .18f), P(hw, yt, .18f), P(-hw, yt, .18f), P(-hw, yb, .18f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f));
        var te = be.Build(g, "TOR DO KŁADÓW | tablica TOP 10", Folder, false, K);
        Trojkaty += be.Triangles;
        var t = new GameObject("TOR DO KŁADÓW | tablica TOP 10 (wyniki)").AddComponent<BraxChampionsTablicaTop>();
        t.transform.SetParent(g, false);
        var r = te.GetComponentsInChildren<MeshRenderer>(true); t.ekran = r.Length > 0 ? r[0] : null;
        // 9.12 premium: its picture 1 cm before the screen (BraxChampionsTablicaUklad), Braxhorn/ChampionsTablica, the letters of
        // the region's premium typeface from their atlas (build_tablica_atlas.py in CI: Montserrat SemiBold, SIL OFL)
        t.transform.localPosition = P(0f, yb + TopH * .5f, .19f) * K;
        t.transform.localRotation = Quaternion.Euler(0f, 180f + TopObrot, 0f);           // facing north into the paddock
        t.szer = TopW * K; t.wys = TopH * K;
        t.material = MaterialTablicy();
        t.atlas = AtlasTablicy(); t.metryki = AssetDatabase.LoadAssetAtPath<TextAsset>(AtlasJson);
        if (!t.atlas || !t.metryki) BraxBuildQuality.Warn("DO POPRAWKI TABLICA_TOP_ATLAS " + AtlasPng + " (build_tablica_atlas.py) - tablica zostaje panelem LED");
        // 9.12 the owner's pictures (braxhorn-mistrzowie-tablica-top-20261209, install_owner_media.py): his whole board, one a
        // page (10:59 - 11:00; the data laid on it), his photo behind (10:51; used when no board picture is there)
        t.szablony = new Texture2D[SzablonyPng.Length];
        for (int i = 0; i < SzablonyPng.Length; i++)
        {
            t.szablony[i] = ObrazTablicy(SzablonyPng[i]);
            if (!t.szablony[i]) BraxBuildQuality.Warn("DO POPRAWKI TABLICA_TOP_SZABLON " + SzablonyPng[i] + " (paczka braxhorn-mistrzowie-tablica-top-20261209) - strona czeka");
        }
        t.zdjecie = ObrazTablicy(ZdjeciePng);
        if (!t.zdjecie) BraxBuildQuality.Warn("DO POPRAWKI TABLICA_TOP_ZDJECIE " + ZdjeciePng + " (paczka braxhorn-mistrzowie-tablica-top-20261209)");
    }

    const string Wlasciciel = "Assets/Source/Mistrzowie/TablicaWlasciciel/grafiki/";
    const string ZdjeciePng = Wlasciciel + "tlo_tablicy.png";
    static readonly string[] SzablonyPng = { Wlasciciel + "szablon_wyscig.png", Wlasciciel + "szablon_okrazenie.png", Wlasciciel + "szablon_skok.png" };
    /// <summary>An owner's picture for the board: sRGB, its mipmaps (calm from afar), 2048 at most, compressed well.</summary>
    static Texture2D ObrazTablicy(string sciezka)
    {
        var ti = AssetImporter.GetAtPath(sciezka) as TextureImporter;
        if (!ti) return null;
        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(sciezka);
    }

    const string AtlasPng = "Assets/Source/Mistrzowie/TablicaAtlas.png", AtlasJson = "Assets/Source/Mistrzowie/TablicaAtlas.json";
    /// <summary>The premium typeface's letters for the board: its coverage in the alpha, linear, its mipmaps (calm from afar),
    /// trilinear, kept whole (Alpha8 on the phone: 1.3 MB with the mipmaps, no compression's blocks on the letters' edges).</summary>
    static Texture2D AtlasTablicy()
    {
        var ti = AssetImporter.GetAtPath(AtlasPng) as TextureImporter;
        if (!ti) return null;
        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4; ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 1024;
        var android = ti.GetPlatformTextureSettings("Android"); android.overridden = true; android.format = TextureImporterFormat.Alpha8; android.maxTextureSize = 1024;
        ti.SetPlatformTextureSettings(android);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPng);
    }

    /// <summary>The TOP 10 board's picture's material (Braxhorn/ChampionsTablica: unlit, vertex colours x the atlas's alpha).</summary>
    static Material MaterialTablicy()
    {
        var sh = Shader.Find("Braxhorn/ChampionsTablica");
        if (!sh) { BraxBuildQuality.Warn("DO POPRAWKI TABLICA_TOP_SHADER Braxhorn/ChampionsTablica - tablica bez obrazu"); return null; }
        var m = new Material(sh) { name = "tor kładów tablica TOP 10" };
        string path = Folder + "/tor_kladow_tablica_top.mat";
        var old = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (old) { EditorUtility.CopySerialized(m, old); UnityEngine.Object.DestroyImmediate(m); return old; }
        AssetDatabase.CreateAsset(m, path); return m;
    }
}
