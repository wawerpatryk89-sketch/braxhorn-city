using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using T = BraxChampionsTorKladow;
using W = BraxWnetrzaKit;

/// <summary>THE QUAD TRACK'S TYRES AND TAPE (owner 24.11.2026 17:11 "Jakie rampy barierki na zakrętach może?", his pick
/// "Opony na zakrętach" + "Ściany z opon"). What real motocross and quad tracks put at their turns (the track standards of
/// Motorcycling Victoria 2024, 4.8.1-4.8.2, 4.14.1):
///   - owner 30.11 01:19 ("Opony mają leżeć normalnie jedna na drugie … pokładane obok siebie, jak to w prawdziwym życiu"):
///     every tyre LIES FLAT, in stacks, the stacks side by side touching;
///   - owner 30.11 15:52-15:54 ("Te opony to też jakiś żart … byle jak, byle gdzie i nawet funkcji swojej nie spełniają",
///     "opony na zakrętach wysoko dość, minimum 4 … 4-5"): tyre WALLS ROUND THE OUTSIDE OF THE TURNS, where a rider who
///     misses his braking or drifts wide goes - every turn of 60 deg+ on the field and at the start, every hairpin and sharp
///     bend (90 deg+, 9.12; 150 before) in the woods, along the turn's arc only (16:05 "tylko na zakrętach"), at the track's own height on a level ledge 2.5 m
///     wide past the shoulder behind the tape (16:04 "Skoro trasa jest wyżej?": they stood at the berm's foot). Stacks FIVE high
///     (0.83 m), the end stacks of a run four; the stacks touching (0.6 m apart), each tyre turned its own way and a
///     centimetre or two off true (stacked by hand); every 3 m a box collider: a quad that hits one stops. (The apex bundles
///     on the inside and the walls between two sections side by side are gone - they protected nothing.)
///   - breakable plastic tape between the track's stakes - the field's, the start's, the woods' (9.12) - (red / white,
///     sagging a little), in a picture with its own
///     transparency: a thin bright line drawn as geometry flickers from 50 m (ZASADA-MIGOTANIE 3.1), in a texture its
///     mipmaps fade it out.
/// The tyre is Poly Haven's scanned Old Tyre (CC0, a worn 0.6 m car tyre, its own 4K maps: prepare_assets.py 'old_tyre'),
/// real size x K. Three levels per group of tyres (LODGroup): the scan (2880 triangles) close up, the same simplified with its
/// UV seams kept (896, unity-tools/mistrzowie/opony/opona_lod.py), a plain 10-sided ring of its mean rubber colour far off -
/// the walls start at the simplified one; at most 28 tyres a group (16-bit indices).</summary>
public static class BraxChampionsOponyKladow
{
    static float K => BraxClaudeOsiedle.K;
    public const string Dane = "Assets/Source/Mistrzowie/Opony/opona.bytes";
    const string Out = "Assets/PlayableGenerated/Mistrzowie";
    static string Folder => Out + "/Meshes/TorKladow";
    public const float R = .3f, Szer = .165f;                  // the scan: 0.6 m across, 0.165 m wide (lying: its height)
    public const int StosZakretu = 4, StosMaly = 3, StosSciany = 5, StosKonca = 4;   // tyres a stack: (the apex stacks, gone), the walls: 5, their end stacks 4
    public const float OdPobocza = 1.1f;                        // the tyres past the shoulder (the stakes stand at 0.5 m)
    // (MinKatLasu 9.12: 150 -> 120 - the track's review found the woods' two sharp bends at the hill's top, 136 and 130 deg, with
    // no wall; owner 12:15 "rób dalej, rób jak najlepiej")
    public const float MinKatPiramidy = 35f, MinKatSciany = 60f, MinKatLasu = 90f, MinVWjazdu = 12.5f, MinHamowanie = 4f;
    public const float NaGrupe = 28f;
    // the levels: a bundle (a focal point at the apex) the scan close up, the simplified one, the ring; a wall (in bulk) the
    // simplified one up close and the ring beyond ~40 m (x K) - a phone draws the walls' 2000-odd tyres as rings
    static readonly int[] PoziomyPiramidy = { 0, 1, 2 }, PoziomySciany = { 1, 2 };
    static readonly float[] ProgiPiramidy = { .15f, .05f, .008f }, ProgiSciany = { .45f, .008f };
    public const float TasmaH = .6f, TasmaPas = .24f, TasmaZwis = .04f;

    // ---------------------------------------------------------------- the tyre's levels
    sealed class Poziom { public Vector3[] v, n; public Vector2[] uv; public int[] t; }
    static Poziom[] poziomy;
    static Poziom[] Poziomy()
    {
        if (poziomy != null) return poziomy;
        if (!File.Exists(Dane)) return null;
        var lista = new List<Poziom>();
        using (var r = new BinaryReader(File.OpenRead(Dane)))
        {
            if (new string(r.ReadChars(4)) != "OPN1") throw new InvalidDataException("not a tyre: " + Dane);
            int ile = r.ReadInt32();
            for (int l = 0; l < ile; l++)
            {
                int nv = r.ReadInt32(), ni = r.ReadInt32();
                var p = new Poziom { v = new Vector3[nv], n = new Vector3[nv], uv = new Vector2[nv], t = new int[ni] };
                for (int k = 0; k < nv; k++)
                {
                    p.v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    p.n[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    p.uv[k] = new Vector2(r.ReadSingle(), r.ReadSingle());
                }
                for (int k = 0; k < ni; k++) p.t[k] = r.ReadUInt16();
                lista.Add(p);
            }
        }
        lista.Add(Pierscien(10));
        return poziomy = lista.ToArray();
    }
    /// <summary>The far level: a ring of n sides (its tread, its bore, its two walls), the scan's size.</summary>
    static Poziom Pierscien(int n)
    {
        const float ri = .18f, hw = .075f;
        var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<int>();
        void Pas(float r0, float z0, float r1, float z1, Func<float, Vector3> nrm)
        {
            int b = v.Count;
            for (int k = 0; k <= n; k++)
            {
                float a = k * Mathf.PI * 2f / n, c = Mathf.Cos(a), s = Mathf.Sin(a);
                v.Add(new Vector3(c * r0, s * r0, z0)); nn.Add(nrm(a)); v.Add(new Vector3(c * r1, s * r1, z1)); nn.Add(nrm(a));
            }
            for (int k = 0; k < n; k++) { int i = b + k * 2; t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); }
        }
        Pas(R, hw, R, -hw, a => new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));             // the tread
        Pas(ri, -hw, ri, hw, a => new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), 0f));          // the bore
        Pas(ri, hw, R, hw, a => Vector3.forward);                                          // the walls
        Pas(R, -hw, ri, -hw, a => Vector3.back);
        return new Poziom { v = v.ToArray(), n = nn.ToArray(), uv = new Vector2[v.Count], t = t.ToArray() };
    }

    // ---------------------------------------------------------------- where they stand (nominal metres)
    public struct Opona { public Vector3 p; public float yaw; }     // lying flat, its centre p, turned yaw about its (vertical) axis
    /// <summary>A wall's stack: its foot, its row's direction, its height (5, the ends 4), which of the shared stack meshes.</summary>
    public struct Stos { public Vector3 p; public float yaw; public int wys, wariant; }
    public sealed class Grupa { public string nazwa; public List<Opona> opony = new List<Opona>(); public List<Stos> stosy = new List<Stos>(); }
    /// <summary>The shared stack meshes per height (each tyre in them turned its own way): the walls' thousands of tyres are a
    /// handful of meshes drawn instanced - not a unique mesh per 28 tyres (7500 tyres x 730 vertices were ~240 MB).</summary>
    public const int Warianty = 6;
    public static List<Grupa> Piramidy = new List<Grupa>(), Sciany = new List<Grupa>();
    public static int Opon, Trojkaty, PiramidSzesc, PiramidTrzy, ScianZakretow, ScianMiedzy;

    /// <summary>The turns: runs of the line bending one way (radius under 60 m, gaps up to 6 m), (first, last, apex)
    /// samples and the angle turned.</summary>
    public static List<(int a, int b, int szczyt, float kat)> Zakrety()
    {
        var o = T.Linia(); int N = o.N; var wynik = new List<(int, int, int, float)>();
        bool Z(int i) => Mathf.Abs(o.kr[i]) > 1f / 60f;
        int s0 = 0; while (s0 < N && Z(s0)) s0++;
        float Ds(int i) => o.s[(i + 1) % N] - o.s[i] < 0f ? o.dlugosc - o.s[i] : o.s[(i + 1) % N] - o.s[i];
        for (int k = 0; k < N; k++)
        {
            int i = (s0 + k) % N; if (!Z(i)) continue;
            int b = k; float sg = Mathf.Sign(o.kr[i]);
            while (true)
            {
                int nast = -1; float dl = 0f;
                for (int m = b + 1; m < N && dl <= 6f; m++) { dl += Ds((s0 + m - 1) % N); if (Z((s0 + m) % N)) { nast = m; break; } }
                if (nast < 0 || Mathf.Sign(o.kr[(s0 + nast) % N]) != sg) break;
                b = nast;
            }
            float kat = 0f; for (int m = k; m <= b; m++) kat += o.kr[(s0 + m) % N] * Ds((s0 + m) % N);
            float pol = 0f; int szczyt = (s0 + k) % N;
            for (int m = k; m <= b; m++) { pol += o.kr[(s0 + m) % N] * Ds((s0 + m) % N); if (Mathf.Abs(pol) >= Mathf.Abs(kat) * .5f) { szczyt = (s0 + m) % N; break; } }
            wynik.Add(((s0 + k) % N, (s0 + b) % N, szczyt, Mathf.Abs(kat) * Mathf.Rad2Deg));
            k = b;
        }
        return wynik;
    }
    static Vector3 Lewo(int i) { var o = T.Linia(); return new Vector3(-o.tz[i], 0f, o.tx[i]); }
    static Vector3 Na(int i, float u) { var o = T.Linia(); return new Vector3(o.x[i] - o.tz[i] * u, 0f, o.z[i] + o.tx[i] * u); }
    /// <summary>How far (x, z) is past the shoulder of the track's nearest section other than the one about sample i (more than
    /// `wzdluz` metres away along the loop; i -1: any).</summary>
    static float OdInnych(float x, float z, int i, float wzdluz)
    {
        var o = T.Linia(); float best = 1e9f;
        for (int j = 0; j < o.N; j += 2)
        {
            if (i >= 0) { float ds = Mathf.Abs(o.s[j] - o.s[i]); ds = Mathf.Min(ds, o.dlugosc - ds); if (ds < wzdluz) continue; }
            float dx = x - o.x[j], dz = z - o.z[j], e = Mathf.Sqrt(dx * dx + dz * dz) - o.w[j] * .5f - T.Pobocze;
            if (e < best) best = e;
        }
        return best;
    }

    /// <summary>A wall's stretch: along the loop from s0 to s1 (s1 may run past the loop's length), on side sg (+1 left).</summary>
    public struct Odcinek { public float s0, s1, sg; public int a, b; }
    static List<Odcinek> odcinki;
    /// <summary>The walls' stretches, from the centre line alone (no ground): every turn of 60 deg+ on the field and at the
    /// start, every hairpin and sharp bend of 90 deg+ in the woods (9.12; 150 before) - its outside, along its arc only. BraxChampionsTorKladow.Grunt lays the
    /// ledge they stand on from these.</summary>
    public static List<Odcinek> Odcinki()
    {
        if (odcinki != null) return odcinki;
        var o = T.Linia(); int N = o.N; var zakrety = Zakrety(); var lista = new List<Odcinek>();
        float sBramki = o.s[T.IndeksBramki()]; int pierwszy = -1; float najblizej = float.MaxValue;
        for (int k = 0; k < zakrety.Count; k++)
        {
            float ds = ((o.s[zakrety[k].a] - sBramki) % o.dlugosc + o.dlugosc) % o.dlugosc;
            if (zakrety[k].kat >= MinKatPiramidy && ds < najblizej) { najblizej = ds; pierwszy = k; }
        }
        for (int k = 0; k < zakrety.Count; k++)
        {
            var (a, b, sz, kat) = zakrety[k]; bool start = k == pierwszy;
            if (!start && kat < (T.WLesie(o.w[sz]) ? MinKatLasu : MinKatSciany)) continue;
            // the turn itself, its arc from where it starts to where it ends (owner 30.11 16:05 "tylko na zakrętach": not the
            // run-in, not the straights' sides)
            float s0 = o.s[a], s1 = o.s[b];
            if (s1 < s0) s1 += o.dlugosc;
            lista.Add(new Odcinek { s0 = s0, s1 = s1, sg = -Mathf.Sign(o.kr[sz]), a = a, b = b });
        }
        return odcinki = lista;
    }
    /// <summary>The level ledge a wall stands on (owner 30.11 16:04 "A te opony na zewnątrz czemu służą? … Skoro trasa jest
    /// wyżej?" - they stood at the foot of the berm's fill, metres below the track, where a rider who went off had fallen
    /// before he reached them): its width past the shoulder at sample i on side u (0 where no wall), eased over 3 m at its ends.</summary>
    public static float Polka(int i, float u)
    {
        var o = T.Linia(); float best = 0f, s = o.s[i];
        foreach (var od in Odcinki())
        {
            if (Mathf.Sign(u) != od.sg) continue;
            float d = Mathf.Repeat(s - (od.s0 - 3f), o.dlugosc), dl = od.s1 - od.s0 + 6f;
            if (d > dl) continue;
            best = Mathf.Max(best, T.Smooth(0f, 3f, d) * T.Smooth(dl, dl - 3f, d));
        }
        return best * PolkaSzer;
    }
    /// <summary>The ledge: the stakes at 0.5 m, the wall's stacks 1.1-1.7 m past the shoulder, 0.8 m behind them.</summary>
    public const float PolkaSzer = 2.5f;

    static BraxChampionsMeshBatch pasy;
    static void Rozmiesc()
    {
        var o = T.Linia(); int N = o.N;
        Piramidy.Clear(); Sciany.Clear(); PiramidSzesc = PiramidTrzy = ScianZakretow = ScianMiedzy = 0;
        // ---- (the apex bundles - three stacks of four on the inside of each turn - and the walls between two sections side by
        // side are gone: owner 30.11 15:52-15:54 "Te opony to też jakiś żart … byle jak, byle gdzie i nawet funkcji swojej nie
        // spełniają", "Mówiłem opony na zakrętach wysoko dość, minimum 4 … 4-5". The tyres now stand where they do their job:
        // a wall round the OUTSIDE of every turn, five high)
        var zajete = new List<Vector3>(); foreach (var g in Piramidy) foreach (var op in g.opony) zajete.Add(op.p);
        // ---- the walls round the outside of every turn of 60 deg+ on the field and at the start, of every hairpin and sharp bend (90 deg+, 9.12) in
        // the woods; the start's first turn all round (the whole pack arrives there at once)
        // (the stretches: Odcinki - the same list the ground lays the walls' ledge from)
        foreach (var od in Odcinki())
        {
            float sg = od.sg, s0 = od.s0, s1 = od.s1; var linia = new List<Vector3>();
            for (float s = s0; s <= s1; s += .25f) { int i = T.Indeks(s); linia.Add(Na(i, sg * (o.w[i] * .5f + T.Pobocze + OdPobocza + R))); }
            Postaw(linia, "TOR DO KŁADÓW | ściana z opon (zakręt)", i => true, zajete);
        }
    }
    static List<Vector3> Wygladz(List<Vector3> p)
    {
        var w = new List<Vector3>(p.Count);
        for (int i = 0; i < p.Count; i++) { var s = Vector3.zero; int n = 0; for (int k = -2; k <= 2; k++) { int j = i + k; if (j < 0 || j >= p.Count) continue; s += p[j]; n++; } w.Add(s / n); }
        return w;
    }

    /// <summary>Off a steep bank (a berm's fill) down to where the ground lies flat (under 1:5), at most 3 m: a stack stands
    /// on level ground as a real one does, not half sunk into the slope.</summary>
    static Vector3 NaPlaskim(Vector3 p)
    {
        for (int k = 0; k < 12; k++)
        {
            float gx = (T.Grunt(p.x + .3f, p.z) - T.Grunt(p.x - .3f, p.z)) / .6f, gz = (T.Grunt(p.x, p.z + .3f) - T.Grunt(p.x, p.z - .3f)) / .6f, m = Mathf.Sqrt(gx * gx + gz * gz);
            if (m < .2f) break;
            p += new Vector3(-gx / m, 0f, -gz / m) * .25f;
        }
        return p;
    }
    /// <summary>A stack's foot: on the ground as the game draws it - the site's ground is a 2.5 m grid of the exact ground, so
    /// over a bank its face can lie above the exact ground between the grid's points: the highest of the cell's corners and the
    /// exact ground under the tyre, 3 cm into it (no tyre of the stack sunk out of sight).</summary>
    static float Podstawa(Vector3 p)
    {
        const float krok = 2.5f;
        float x0 = T.X0 + Mathf.Floor((p.x - T.X0) / krok) * krok, z0 = T.Z0 + Mathf.Floor((p.z - T.Z0) / krok) * krok;
        float y = T.Grunt(p.x, p.z);
        foreach (var (dx, dz) in new[] { (0f, 0f), (krok, 0f), (0f, krok), (krok, krok) })
        {
            // the corner's weight in the cell (bilinear): a far corner lifts it less
            float wx = 1f - Mathf.Abs(p.x - (x0 + dx)) / krok, wz = 1f - Mathf.Abs(p.z - (z0 + dz)) / krok;
            y = Mathf.Max(y, Mathf.Lerp(T.Grunt(p.x, p.z), T.Grunt(x0 + dx, z0 + dz), Mathf.Clamp01(wx * wz * 2f)));
        }
        return y - .03f;
    }

    /// <summary>A tyre lying flat at p, turned its own way about its axis and nudged a centimetre or two (stacked by hand).</summary>
    static Opona Lezaca(Vector3 p, int nr)
    {
        float h = Mathf.Sin(nr * 12.9898f) * 43758.5453f; h -= Mathf.Floor(h);
        float h2 = Mathf.Sin(nr * 78.233f) * 12345.678f; h2 -= Mathf.Floor(h2);
        return new Opona { p = p + new Vector3((h - .5f) * .03f, 0f, (h2 - .5f) * .03f), yaw = h * 360f };
    }

    /// <summary>A wall along the polyline: a stack of three flat tyres every 0.6 m (touching); stacks off the other sections and
    /// the apex stacks; pieces of 28 tyres at most. False when nothing stood.</summary>
    static bool Postaw(List<Vector3> linia, string nazwa, Func<int, bool> _, List<Vector3> zajete)
    {
        // the whole line off the bank onto the flat, then smoothed: the stacks stay in one even row, touching
        var plasko = new List<Vector3>(linia.Count); foreach (var q in linia) plasko.Add(NaPlaskim(q));
        linia = Wygladz(Wygladz(Wygladz(plasko)));
        var dol = new List<(Vector3 p, float yaw)>(); float nast = 0f, s = 0f;
        for (int k = 1; k < linia.Count; k++)
        {
            var a = linia[k - 1]; var b = linia[k]; float l = Vector3.Distance(a, b); if (l < 1e-4f) continue;
            while (nast <= s + l)
            {
                var p = Vector3.Lerp(a, b, (nast - s) / l); var d = (b - a) / l;
                dol.Add((p, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)); nast += R * 2f;
            }
            s += l;
        }
        bool Wolne(Vector3 p)
        {
            if (OdInnych(p.x, p.z, -1, 0f) < .45f || T.DoPaddocku(p.x, p.z) < 1f) return false;
            // 7.12 (owner: the track's bank and its tyres on the road at the entrance): no stack in the road's clear strip nor
            // where the ledge beside it is not yet whole, none at the car park's slab
            if (T.PrzyDrodze(p.x, p.z, T.DrogaPolka - 1f) || T.DoParkingu(p.x, p.z) < R + .5f) return false;
            foreach (var z in zajete) if ((z.x - p.x) * (z.x - p.x) + (z.z - p.z) * (z.z - p.z) < 1.2f * 1.2f) return false;
            return true;
        }
        var stosy = new List<(Vector3 p, float yaw, int k)>();
        for (int k = 0; k < dol.Count; k++)
        {
            var (p, yaw) = dol[k]; if (!Wolne(p)) continue;
            stosy.Add((new Vector3(p.x, Podstawa(p) + .02f, p.z), yaw, k));
        }
        if (stosy.Count < 3) return false;
        // in pieces of five stacks along the wall (each piece its own LOD group); a box per 5 stacks
        int nrSciany = ++ScianZakretow;
        for (int q0 = 0; q0 < stosy.Count; q0 += 5)
        {
            var g = new Grupa { nazwa = nazwa + " " + nrSciany + "." + (q0 / 5 + 1) };
            for (int q = q0; q < Mathf.Min(stosy.Count, q0 + 5); q++)
            {
                // five high; the stack at each end of a run (and either side of a gap) four - a wall's ends step down, as stacked
                var st = stosy[q]; bool koniec = q == 0 || q == stosy.Count - 1 || stosy[q - 1].k != st.k - 1 || stosy[q + 1].k != st.k + 1;
                int wys = koniec ? StosKonca : StosSciany;
                g.stosy.Add(new Stos { p = st.p, yaw = st.yaw, wys = wys, wariant = (st.k * 7 + nrSciany * 3) % Warianty });
                for (int w = 0; w < wys; w++) g.opony.Add(new Opona { p = st.p + Vector3.up * (Szer * (w + .5f) - .02f), yaw = st.yaw });
            }
            Sciany.Add(g);
        }
        // Split boxes at EVERY gap, height change and steep grade. An interrupted
        // block used to cover one stack then skip four. Pair broad rally bands
        // with recessed end straps and keep their thickness inside the collision.
        for (int k = 0; k < stosy.Count;)
        {
            int e = k;
            bool End(int j) => j == 0 || j == stosy.Count-1 || stosy[j-1].k + 1 != stosy[j].k || stosy[j].k + 1 != stosy[j+1].k;
            while (e + 1 < stosy.Count && e < k + 3 && stosy[e+1].k == stosy[e].k + 1 &&
                   End(e+1) == End(k) && Mathf.Abs(stosy[e+1].p.y - stosy[k].p.y) < .12f) e++;
            Vector3 a = stosy[k].p, b = stosy[e].p;
            float yaw = e > k ? Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg : stosy[k].yaw;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var mid = (a + b) * .5f;
            float bottom = a.y, top = a.y, spread = 0f;
            for (int t = k; t <= e; t++)
            {
                bottom = Mathf.Min(bottom, stosy[t].p.y);
                top = Mathf.Max(top, stosy[t].p.y);
                spread = Mathf.Max(spread, Mathf.Abs(Vector3.Dot(stosy[t].p - mid, rot * Vector3.right)));
            }
            float hs = Szer * (End(k) ? StosKonca : StosSciany);
            float l = new Vector2(b.x-a.x,b.z-a.z).magnitude + 2f * R;
            W.Kolizja(new Vector3(mid.x, (bottom + top + hs) * .5f, mid.z) * K,
                new Vector3(2f * (R + spread + .025f), top - bottom + hs, l) * K, rot);
            // Wrap the middle of the real tyres. Keep the tread visible at top and bottom.
            var strip = (stosy[k].k / 4) % 2 == 0 ? T.czerwien : T.biel;
            float y = mid.y + .39f;
            var c = new Vector3(mid.x, y, mid.z);
            pasy.Box(strip, c, new Vector3(.625f, .21f, l - .015f), rot);
            pasy.Box(T.czern, c + rot * new Vector3(0f, 0f, .5f * l - .064f), new Vector3(.636f, .235f, .062f), rot);
            k = e + 1;
        }
        foreach (var t in stosy) zajete.Add(t.p);
        return true;
    }

    // ---------------------------------------------------------------- the build
    public static void Zbuduj(Transform g)
    {
        Opon = Trojkaty = StosMeshy = 0;
        var lv = Poziomy();
        if (lv == null) { Debug.LogWarning("DO POPRAWKI MISTRZOWIE_TOR_KLADOW_OPONY no tyre " + Dane + " (unity-tools/mistrzowie/opony): no tyres"); return; }
        var opona = BraxChampionsFoundation.SourceMaterial("tor_kladow_opona", "old_tyre", 1f, Color.white);   // the scan's own 4K maps, its own UVs
        var daleka = BraxChampionsHarbour.Surface("tor_kladow_opona_daleka", new Color(.125f, .113f, .1f), .85f, 0f);   // its mean colour
        Directory.CreateDirectory(Folder);
        pasy = new BraxChampionsMeshBatch();
        Rozmiesc();
        if (pasy.Triangles > 0)
        {
            pasy.Build(g, "QUAD PARK | pasy ochronne na łukach", Folder, false, K);
            Trojkaty += pasy.Triangles;
        }
        pasy = null;
        var grupa = new GameObject("TOR DO KŁADÓW | opony (Poly Haven Old Tyre)").transform; grupa.SetParent(g, false);
        int nr = 0;
        foreach (var gr in Piramidy) Grupuj(grupa, gr, lv, PoziomyPiramidy, ProgiPiramidy, opona, daleka, nr++);
        // the walls: instances of the shared stack meshes (GPU instancing; never static-batched - that would copy them back out)
        opona.enableInstancing = true; daleka.enableInstancing = true; EditorUtility.SetDirty(opona); EditorUtility.SetDirty(daleka);
        stosMesh.Clear();
        foreach (var gr in Sciany) GrupujStosy(grupa, gr, lv, opona, daleka);
        nr += Sciany.Count;
        foreach (var gr in Piramidy)
        {
            // the stacks' collider: their row's length, their height
            int wys = gr.opony.Count == 3 * StosZakretu ? StosZakretu : StosMaly, stosow = gr.opony.Count / wys;
            var a = gr.opony[0].p; var b = gr.opony[(stosow - 1) * wys].p; float h = Szer * wys;
            var mid = (a + b) * .5f; var d = b - a; float kier = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            W.Kolizja(new Vector3(mid.x, mid.y - Szer * .5f + h * .5f, mid.z) * K, new Vector3(R * 2f, h, stosow * R * 2f) * K, Quaternion.Euler(0f, kier, 0f));
        }
        Tasma(g);
        Debug.Log("MISTRZOWIE_TOR_KLADOW_OPONY tyres=" + Opon + " apex6=" + PiramidSzesc + " apex3=" + PiramidTrzy + " walls_turns=" + ScianZakretow +
                  " walls_between=" + ScianMiedzy + " stack_meshes=" + StosMeshy + " groups=" + nr + " triangles_lod0=" + Trojkaty + " (Poly Haven old_tyre; owner 24.11 17:11)");
    }

    static readonly Dictionary<(int wys, int war, int lvl), Mesh> stosMesh = new Dictionary<(int, int, int), Mesh>();
    public static int StosMeshy;
    /// <summary>The shared mesh of a stack of `wys` flat tyres (its foot at the origin, x K), variant `war` (each tyre turned
    /// its own way and nudged a centimetre or two), at the tyre's level `poziom` - made once, saved once.</summary>
    static Mesh MeshStosu(Poziom[] lv, int wys, int war, int poziom)
    {
        if (stosMesh.TryGetValue((wys, war, poziom), out var m)) return m;
        var p = lv[poziom]; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int w = 0; w < wys; w++)
        {
            var op = Lezaca(Vector3.up * (Szer * (w + .5f) - .02f), war * 31 + w * 7 + wys * 101);
            var q = Quaternion.Euler(0f, op.yaw, 0f) * Quaternion.Euler(90f, 0f, 0f); int b = v.Count;   // lying flat: its axis (local z) vertical
            for (int k = 0; k < p.v.Length; k++) { v.Add((op.p + q * p.v[k]) * K); n.Add(q * p.n[k]); uv.Add(p.uv[k]); }
            foreach (int k in p.t) t.Add(b + k);
        }
        string plik = "tor_kladow_stos_" + wys + "_" + war + "_lod" + poziom;
        m = new Mesh { name = plik, indexFormat = IndexFormat.UInt16 };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
        string path = Folder + "/" + plik + ".asset";
        BraxZapisAssetu.Utworz(m, path);
        stosMesh[(wys, war, poziom)] = m; StosMeshy++;
        return m;
    }
    /// <summary>A piece of a wall (up to five stacks): one LOD group, each level a renderer per stack on the shared stack mesh.</summary>
    static void GrupujStosy(Transform rodzic, Grupa gr, Poziom[] lv, Material opona, Material daleka)
    {
        var go = new GameObject(gr.nazwa); go.transform.SetParent(rodzic, false);
        var lods = new LOD[PoziomySciany.Length];
        for (int l = 0; l < PoziomySciany.Length; l++)
        {
            int poziom = PoziomySciany[l]; bool gruba = poziom < 2; var rs = new List<Renderer>();
            for (int j = 0; j < gr.stosy.Count; j++)
            {
                var st = gr.stosy[j]; var mesh = MeshStosu(lv, st.wys, st.wariant, poziom);
                var c = new GameObject(gr.nazwa + " stos " + (j + 1) + " LOD" + l);
                c.transform.SetParent(go.transform, false);
                c.transform.localPosition = st.p * K; c.transform.localRotation = Quaternion.Euler(0f, st.yaw, 0f);
                c.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = gruba ? opona : daleka;
                mr.shadowCastingMode = gruba ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = true;
                GameObjectUtility.SetStaticEditorFlags(c, StaticEditorFlags.OccludeeStatic);
                rs.Add(mr);
                if (l == 0) Trojkaty += p0Tris(lv, poziom) * st.wys;
            }
            lods[l] = new LOD(ProgiSciany[l], rs.ToArray());
        }
        var lg = go.AddComponent<LODGroup>();
        lg.SetLODs(lods);
        lg.RecalculateBounds();
        Opon += gr.opony.Count;
    }
    static int p0Tris(Poziom[] lv, int poziom) => lv[poziom].t.Length / 3;

    static void Grupuj(Transform rodzic, Grupa gr, Poziom[] lv, int[] ktore, float[] progi, Material opona, Material daleka, int nr)
    {
        var go = new GameObject(gr.nazwa); go.transform.SetParent(rodzic, false);
        var lods = new LOD[ktore.Length];
        for (int l = 0; l < ktore.Length; l++)
        {
            var p = lv[ktore[l]]; bool gruba = ktore[l] < 2; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var op in gr.opony)
            {
                var q = Quaternion.Euler(0f, op.yaw, 0f) * Quaternion.Euler(90f, 0f, 0f); int b = v.Count;   // lying flat: its axis (local z) vertical
                for (int k = 0; k < p.v.Length; k++) { v.Add((op.p + q * p.v[k]) * K); n.Add(q * p.n[k]); uv.Add(p.uv[k]); }
                foreach (int k in p.t) t.Add(b + k);
            }
            string plik = "tor_kladow_opony_" + nr + "_lod" + l;
            var mesh = new Mesh { name = plik, indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            string path = Folder + "/" + plik + ".asset";
            BraxZapisAssetu.Utworz(mesh, path);
            var c = new GameObject(gr.nazwa + " LOD" + l); c.transform.SetParent(go.transform, false);
            c.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = gruba ? opona : daleka;
            mr.shadowCastingMode = gruba ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.receiveShadows = true;
            GameObjectUtility.SetStaticEditorFlags(c, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            lods[l] = new LOD(progi[l], new Renderer[] { mr });
            if (l == 0) Trojkaty += t.Count / 3;
        }
        var lg = go.AddComponent<LODGroup>();
        lg.SetLODs(lods);
        lg.RecalculateBounds();
        Opon += gr.opony.Count;
    }

    // ---------------------------------------------------------------- the tape between the field's stakes
    public static int Tasm;
    static void Tasma(Transform g)
    {
        var mat = TasmaMaterial(); if (!mat) return;
        var b = new BraxChampionsMeshBatch(); Tasm = 0;
        foreach (var rzad in T.Paliki)
            for (int k = 0; k + 1 < rzad.Count; k++)
            {
                var a = rzad[k]; var c = rzad[k + 1];
                if (float.IsNaN(a.x) || float.IsNaN(c.x)) continue;
                float l = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(c.x, c.z)); if (l > 12f || l < 1f) continue;
                const int kawalki = 4;
                for (int m = 0; m < kawalki; m++)
                {
                    float t0 = m / (float)kawalki, t1 = (m + 1) / (float)kawalki;
                    Vector3 P(float t) { var p = Vector3.Lerp(a, c, t); p.y += TasmaH - TasmaZwis * 4f * t * (1f - t); return p; }
                    var p0 = P(t0); var p1 = P(t1); var up = Vector3.up * (TasmaPas * .5f);
                    b.QuadUV(mat, p0 - up, p0 + up, p1 + up, p1 - up, new Vector2(t0 * l / .5f, 0f), new Vector2(t0 * l / .5f, 1f), new Vector2(t1 * l / .5f, 1f), new Vector2(t1 * l / .5f, 0f));
                }
                Tasm++;
            }
        b.Build(g, "TOR DO KŁADÓW | taśma między tyczkami", Folder, false, K);
        Trojkaty += b.Triangles;
    }
    /// <summary>The tape's picture: 0.5 m of it (two stripes, red and white), its 6 cm band in the middle of a 24 cm quad, the
    /// rest transparent with the band's colour under it (no dark fringe in its mipmaps).</summary>
    static Material TasmaMaterial()
    {
        const int w = 64, h = 32; var px = new Color32[w * h];
        var czerwona = new Color32(206, 28, 26, 255); var biala = new Color32(238, 238, 232, 255);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = x < w / 2 ? czerwona : biala;
                c.a = (byte)(y >= 12 && y < 20 ? 255 : 0);
                px[y * w + x] = c;
            }
        Directory.CreateDirectory(Out + "/Textures");
        string path = Out + "/Textures/tor_kladow_tasma.png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply(false);
        File.WriteAllBytes(path, tex.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        if (AssetImporter.GetAtPath(path) is TextureImporter imp)
        {
            imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.alphaIsTransparency = false; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Repeat;   // along the tape; across it both edges are clear
            imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 4; imp.maxTextureSize = 64;
            var a = imp.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = 64; a.format = TextureImporterFormat.ASTC_4x4;
            imp.SetPlatformTextureSettings(a); imp.SaveAndReimport();
        }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path); if (!t) return null;
        var m = BraxChampionsHarbour.Surface("tor_kladow_tasma", Color.white, .55f, 0f, null, true);
        m.mainTexture = t;
        return m;
    }
}
