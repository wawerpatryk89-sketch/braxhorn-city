#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// RUCH ULICZNY MIASTA MISTRZÓW (Windows). Sama jazda, bez sceny: siatka ulic z planu miasta, pas prawy 5 m od osi, przystanki i postój przy krawężniku.
// Każde auto ma kierowcę z planem dnia i jedzie skądś dokądś; nic nie krąży losowo. Czerwone światło, skręt w lewo z ustąpieniem, odstęp, pieszy na jezdni.
// Metry planu (świat = × K). Test bez Unity: unity-tools/mistrzowie/windows/test_ulice (doba ruchu, zero zderzeń i zatorów).
public sealed class BraxUlice
{
    public static readonly float[] X = { 70f, 400f, 800f, 1130f }, Z = { -70f, 70f, 330f, 650f, 935f };
    public const float Pas = 5f, Kraw = 8.7f, Stop = 26f, Strefa = 13.5f, Krok = .5f;
    const int NX = 4, NZ = 5; const float WPrawo = 6.5f, WLewo = 11f;

    public sealed class Trasa
    {
        public readonly List<Vector2> p = new List<Vector2>(); public readonly List<Wezel> w = new List<Wezel>(); public readonly List<Postoj> postoje = new List<Postoj>(); public bool petla;
        public float Dl => (p.Count - 1) * Krok;
        public Vector2 P(float s) { float f = Mathf.Clamp(s / Krok, 0f, p.Count - 1.001f); int i = (int)f; return Vector2.LerpUnclamped(p[i], p[i + 1], f - i); }
        public Vector2 T(float s) { var d = P(s + 1f) - P(s - 1f); return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up; }
    }
    public struct Wezel { public int nr, os; public float stop, od, @do; public int skret; public Vector2 d1, d2; }      // skret: -1 lewo, 0 prosto, 1 prawo
    public struct Postoj { public float s; public int przystanek; }
    public struct Miejsce { public int os; public float c, a; public int strona; }     // postój przy krawężniku: os 0 = ulica wzdłuż x na z=c, a = współrzędna wzdłuż, strona = znak jazdy

    public sealed class Auto
    {
        public int id; public Trasa t; public float s, v, a, dl = 4.6f, szer = 1.95f, vmax = 11f, odCzas; public Vector2 poz, kier = Vector2.up; public int nw; public int rez = -1; public bool jedzie, hamuje, trabi; public int migacz; public float stoi, czeka, postoj; public int nrPostoju;
        public bool naPostoju; public object kto; public bool zaparkowane = true; public float sPrzedPrzeszkoda, stoi2;
    }
    public readonly List<Auto> auta = new List<Auto>();
    /// <summary>zielone dla osi ruchu (0 wzdłuż x, 1 wzdłuż z) na skrzyżowaniu nr; null = zawsze</summary>
    public Func<int, int, bool> zielone;
    public struct Przeszkoda { public Vector2 p; public float r; public bool gracz; }
    public readonly List<Przeszkoda> piesi = new List<Przeszkoda>();
    public Action<Auto> dojechal; public Action<Auto, int> przystanek;
    public float czasPrzystanku = 14f; public int zderzenia;

    public static int Nr(int i, int j) => j * NX + i; public static Vector2 PW(int n) => new Vector2(X[n % NX], Z[n / NX]);
    public static Vector2 Prawo(Vector2 d) => new Vector2(d.y, -d.x);
    static int Sasiad(int n, int k) { int i = n % NX, j = n / NX; if (k == 0) i++; else if (k == 1) j++; else if (k == 2) i--; else j--; return i < 0 || j < 0 || i >= NX || j >= NZ ? -1 : Nr(i, j); }
    static readonly Vector2[] Kier = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
    static int K4(Vector2 d) => Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0f ? 0 : 2) : d.y > 0f ? 1 : 3;

    // ---------------- trasy ----------------
    public Vector2 PozMiejsca(Miejsce m, out Vector2 kier) { kier = m.os == 0 ? new Vector2(m.strona, 0f) : new Vector2(0f, m.strona); return (m.os == 0 ? new Vector2(m.a, m.c) : new Vector2(m.c, m.a)) + Prawo(kier) * Kraw; }
    static void Krawedz(Miejsce m, out int zN, out int doN)
    {
        // odcinek ulicy, na którym leży miejsce, w kierunku jazdy
        var os = m.os == 0 ? X : Z; int i = 0; while (i < os.Length - 2 && m.a > os[i + 1]) i++; int c = Array.FindIndex(m.os == 0 ? Z : X, q => Mathf.Abs(q - m.c) < .5f);
        int a = m.os == 0 ? Nr(i, c) : Nr(c, i), b = m.os == 0 ? Nr(i + 1, c) : Nr(c, i + 1); zN = m.strona > 0 ? a : b; doN = m.strona > 0 ? b : a;
    }
    /// <summary>Droga od postoju do postoju: wyjazd od krawężnika, prawy pas, skrzyżowania, podjazd do krawężnika.</summary>
    public Trasa Wyznacz(Miejsce z, Miejsce cel)
    {
        Krawedz(z, out int a0, out int a1); Krawedz(cel, out int c0, out int c1); var t = new Trasa(); var ps = PozMiejsca(z, out var kz); var pc = PozMiejsca(cel, out var kc); List<int> n;
        if (a0 == c0 && a1 == c1 && Vector2.Dot(pc - ps, kz) > 45f) n = new List<int>();
        else
        {
            n = Szukaj(a0, a1, c0, c1); if (n == null) return null;
        }
        Linia(t, ps, kz, n, pc, kc, true, true); return t;
    }
    // najkrótsza droga po kierunkach (bez zawracania w miejscu); skręt w lewo kosztuje
    List<int> Szukaj(int a0, int a1, int c0, int c1)
    {
        int S(int n, int k) => n * 4 + k; var koszt = new float[NX * NZ * 4]; var skad = new int[NX * NZ * 4]; for (int i = 0; i < koszt.Length; i++) { koszt[i] = 1e9f; skad[i] = -1; }
        var ot = new List<int>(); int st = S(a1, K4(PW(a1) - PW(a0))); koszt[st] = 0f; ot.Add(st); int kon = -1, kk = K4(PW(c1) - PW(c0)); float best = 1e9f;
        while (ot.Count > 0)
        {
            int bi = 0; for (int i = 1; i < ot.Count; i++) if (koszt[ot[i]] < koszt[ot[bi]]) bi = i; int u = ot[bi]; ot.RemoveAt(bi); int n = u / 4, k = u % 4; if (koszt[u] >= best) break;
            for (int r = 0; r < 4; r++)
            {
                if ((r + 2) % 4 == k) continue; int m = Sasiad(n, r); if (m < 0) continue; float c = koszt[u] + (r == (k + 1) % 4 ? 60f : r == k ? 0f : 12f);
                if (n == c0 && r == kk) { if (c < best) { best = c; kon = u; } continue; }
                int w = S(m, r); c += (PW(m) - PW(n)).magnitude; if (c < koszt[w] - .01f) { koszt[w] = c; skad[w] = u; if (!ot.Contains(w)) ot.Add(w); }
            }
        }
        if (kon < 0) return null; var l = new List<int>(); for (int u = kon; u >= 0; u = skad[u]) l.Insert(0, u / 4); return l;
    }
    /// <summary>Pętla (autobus, taksówka na postój): kolejne skrzyżowania w koło.</summary>
    public Trasa Petla(IList<int> wezly)
    {
        var t = new Trasa { petla = true }; int n = wezly.Count; var d0 = (PW(wezly[0]) - PW(wezly[n - 1])).normalized; var start = (PW(wezly[0]) + PW(wezly[n - 1])) * .5f + Prawo(d0) * Pas;
        Linia(t, start, d0, new List<int>(wezly), start, d0, false, false); return t;
    }
    void Linia(Trasa t, Vector2 ps, Vector2 kz, List<int> wezly, Vector2 pc, Vector2 kc, bool odKraw, bool doKraw)
    {
        var g = new List<Vector2>(); Vector2 q = ps; g.Add(q); var d = kz; float zmiana = Kraw - Pas;
        void Luk4(Vector2 od, Vector2 kier, float bok, float dl) { for (int i = 1; i <= 24; i++) { float u = i / 24f, w = u * u * (3f - 2f * u); g.Add(od + kier * (dl * u) + Prawo(kier) * (bok * w)); } }
        if (odKraw) { Luk4(q, d, -zmiana, 15f); q = g[g.Count - 1]; }
        var info = new List<(int n, int skret, Vector2 d1, Vector2 d2, Vector2 stop, Vector2 we, Vector2 wy)>();
        for (int i = 0; i < wezly.Count; i++)
        {
            var N = PW(wezly[i]); Vector2 d2 = i + 1 < wezly.Count ? (PW(wezly[i + 1]) - N).normalized : kc; float cr = d.x * d2.y - d.y * d2.x; int skret = Mathf.Abs(cr) < .1f ? 0 : cr > 0f ? -1 : 1;
            var na = N + Prawo(d) * Pas; var stop = na - d * Stop; var we = na - d * Strefa;
            if (skret != 0)
            {
                var X0 = na + Prawo(d2) * Pas; float r = skret > 0 ? WPrawo : WLewo; var p0 = X0 - d * r; g.Add(p0); for (int k = 1; k <= 14; k++) { float al = Mathf.PI * .5f * k / 14f; g.Add(X0 - d * r + d2 * r * (1f - Mathf.Cos(al)) + d * r * Mathf.Sin(al)); }
            }
            var wy = N + Prawo(d2) * Pas + d2 * Strefa; g.Add(wy); info.Add((wezly[i], skret, d, d2, stop, we, wy)); d = d2;
        }
        if (doKraw) { var p1 = pc - kc * 17f - Prawo(kc) * zmiana; g.Add(p1); Luk4(p1, kc, zmiana, 17f); } else g.Add(pc);
        // równe odcinki co pół metra
        t.p.Add(g[0]); float reszta = 0f; for (int i = 1; i < g.Count; i++) { var a = g[i - 1]; var b = g[i]; float l = (b - a).magnitude; if (l < 1e-4f) continue; float s = Krok - reszta; while (s <= l) { t.p.Add(a + (b - a) * (s / l)); s += Krok; } reszta = l - (s - Krok); }
        t.p.Add(g[g.Count - 1]); int od = 0;
        float Gdzie(Vector2 c) { int bi = od; float bd = 1e9f; for (int i = od; i < t.p.Count; i++) { float q2 = (t.p[i] - c).sqrMagnitude; if (q2 < bd) { bd = q2; bi = i; } else if (q2 > bd + 900f) break; } od = bi; return bi * Krok; }
        foreach (var w in info) t.w.Add(new Wezel { nr = w.n, os = Mathf.Abs(w.d1.x) > .5f ? 0 : 1, skret = w.skret, d1 = w.d1, d2 = w.d2, stop = Gdzie(w.stop), od = Gdzie(w.we), @do = Gdzie(w.wy) });
    }
    /// <summary>Przystanki autobusu na pętli: zatoka przy krawężniku; tor odgina się do niej i wraca.</summary>
    public void DodajPrzystanki(Trasa t, IList<Vector3> stopy)      // x, z, oś (0 = wzdłuż x)
    {
        for (int k = 0; k < stopy.Count; k++)
            for (int i = 80; i < t.p.Count - 80; i++)
            {
                var d = (t.p[i + 1] - t.p[i - 1]).normalized; bool wz = Mathf.Abs(d.x) > .9f; if (wz != (stopy[k].z < .5f) || Mathf.Abs(d.x) < .9f && Mathf.Abs(d.y) < .9f) continue;
                var na = new Vector2(stopy[k].x, stopy[k].y) + Prawo(d) * Pas; if ((t.p[i] - na).sqrMagnitude > Krok * Krok * .3f) continue;
                bool wolne = true; foreach (var w in t.w) if (i * Krok > w.stop - 34f && i * Krok < w.@do + 34f) wolne = false; if (!wolne) continue;
                float bok = 8.3f - Pas; for (int j = -64; j <= 64; j++) { float u = Mathf.Clamp01((64 - Mathf.Abs(j)) / 40f); t.p[i + j] += Prawo(d) * (bok * u * u * (3f - 2f * u)); }
                t.postoje.Add(new Postoj { s = i * Krok, przystanek = k }); break;
            }
        t.postoje.Sort((a, b) => a.s.CompareTo(b.s));
    }

    // ---------------- jazda ----------------
    public void Ruszaj(Auto a, Trasa t) { a.t = t; a.s = 0f; a.v = 0f; a.nw = 0; a.rez = -1; a.jedzie = true; a.zaparkowane = false; a.stoi = a.czeka = 0f; a.nrPostoju = 0; a.naPostoju = false; a.poz = t.P(0f); a.kier = t.T(0f); }
    readonly Dictionary<int, List<(Auto a, Wezel w)>> rez = new Dictionary<int, List<(Auto, Wezel)>>();
    static bool Kolizja(Wezel a, Wezel b)
    {
        float dt = Vector2.Dot(a.d1, b.d1);
        if (dt > .9f) return false;                                                    // z tego samego wlotu: jedzie się za sobą
        if (dt < -.9f) return !(a.skret >= 0 && b.skret >= 0) || a.skret == 1 && b.skret == 1 && Vector2.Dot(a.d2, b.d2) > .9f;       // z naprzeciwka: lewoskręt ustępuje
        return !(a.skret == 1 && Vector2.Dot(a.d2, b.d2) < .5f && Vector2.Dot(a.d2, b.d1) < -.5f);                               // z boku
    }
    bool Wjazd(Auto a, Wezel w)
    {
        if (a.rez == w.nr) return true;
        if (zielone != null && !zielone(w.nr, w.os)) return false;
        if (rez.TryGetValue(w.nr, out var l)) foreach (var r in l) if (r.a != a && Kolizja(w, r.w)) return false;
        foreach (var b in auta)
        {
            if (b == a || !b.jedzie && !b.zaparkowane) continue;
            // pierwszeństwo wjazdu ma czoło kolejki, nie auto stojące za nim
            if (b.jedzie && b.nw < b.t.w.Count && b.rez != w.nr) { var o = b.t.w[b.nw]; if (o.nr == w.nr && Vector2.Dot(o.d1, w.d1) > .9f && o.stop - b.s < w.stop - a.s && o.stop - b.s > -20f) return false; }
            // wylot musi być wolny: nie stajemy na środku skrzyżowania
            var na = PW(w.nr) + Prawo(w.d2) * Pas; var r = b.poz - na; float wz = Vector2.Dot(r, w.d2), po = Mathf.Abs(Vector2.Dot(r, Prawo(w.d2))); if (!b.zaparkowane && po < 2.2f && wz > 6f && wz - b.dl * .5f < Strefa + a.dl + 2f && b.v < 2.5f) return false;
            // skręt w lewo: ustąp jadącym z naprzeciwka
            if (w.skret < 0 && b.jedzie && b.nw < b.t.w.Count && b.rez != w.nr) { var o = b.t.w[b.nw]; if (o.nr == w.nr && Vector2.Dot(o.d1, w.d1) < -.9f && o.skret >= 0 && b.v > 2f && o.stop - b.s < 34f && a.czeka < 25f) return false; }
        }
        if (l == null) rez[w.nr] = l = new List<(Auto, Wezel)>(); l.Add((a, w)); a.rez = w.nr; return true;
    }
    void Zwolnij(Auto a) { if (a.rez < 0) return; if (rez.TryGetValue(a.rez, out var l)) l.RemoveAll(r => r.a == a); a.rez = -1; }
    public void Usun(Auto a) { Zwolnij(a); a.jedzie = false; a.zaparkowane = true; }

    float Wolne(Auto a, float zasieg)
    {
        float naj = 1e9f, pol = a.dl * .5f; a.sPrzedPrzeszkoda = 1e9f; int i0 = Mathf.Max(0, (int)((a.s + pol * .4f) / Krok)), i1 = Mathf.Min(a.t.p.Count - 1, (int)((a.s + pol + zasieg) / Krok) + 1);
        foreach (var b in auta)
        {
            if (b == a) continue; float r2 = zasieg + 14f; if ((b.poz - a.poz).sqrMagnitude > r2 * r2) continue;
            // drugie auto jako trzy koła wzdłuż nadwozia
            for (int c = -1; c <= 1; c++)
            {
                float kolo = b.szer * .5f + .15f, o = b.dl * .5f - kolo * .6f; var p = b.poz + b.kier * (c * o); float gr = a.szer * .5f + kolo + (a.stoi2 > 4f ? -.14f : b.zaparkowane ? .05f : .3f); gr *= gr;
                for (int i = i0; i <= i1; i += 2) if ((a.t.p[i] - p).sqrMagnitude < gr) { float g = i * Krok - a.s - pol - kolo * .7f; if (Vector2.Dot(b.kier, a.t.T(i * Krok)) < -.5f && !b.zaparkowane && b.rez < 0 && a.rez < 0) break; if (g < naj) naj = g; break; }
            }
        }
        foreach (var q in piesi)
        {
            if ((q.p - a.poz).sqrMagnitude > (zasieg + 8f) * (zasieg + 8f)) continue; float gr = a.szer * .5f + q.r + .35f; gr *= gr;
            for (int i = i0; i <= i1; i++) if ((a.t.p[i] - q.p).sqrMagnitude < gr) { float g = i * Krok - a.s - pol - q.r - .8f; if (g < naj) { naj = g; a.sPrzedPrzeszkoda = g; } break; }
        }
        return naj;
    }

    public void Jedz(float dt)
    {
        foreach (var a in auta)
        {
            a.trabi = false; if (!a.jedzie) { a.v = 0f; continue; } a.odCzas += dt; var t = a.t; float lim = a.vmax, kon = t.petla ? 1e9f : t.Dl - a.s; a.migacz = 0;
            // zakręty i skrzyżowania
            if (a.nw < t.w.Count && !(t.petla && a.nw == 0 && a.s > t.Dl * .5f))        // pętla: pierwsze skrzyżowanie dopiero po zamknięciu koła
            {
                var w = t.w[a.nw]; if (a.s - a.dl * .5f > w.@do) { Zwolnij(a); a.nw++; if (a.nw >= t.w.Count && t.petla) a.nw = 0; }
                else
                {
                    float doS = w.stop - a.s - a.dl * .5f; if (w.skret != 0 && w.stop - a.s < 45f) a.migacz = w.skret;
                    if (w.skret != 0 && a.s < w.@do) { float vz = w.skret > 0 ? 4.2f : 5.2f, doL = Mathf.Max(0f, w.od - a.s - 2f); lim = Mathf.Min(lim, Mathf.Sqrt(vz * vz + 2f * 2.2f * doL)); }
                    if (a.rez != w.nr && a.s < w.od) { float ham = a.v * a.v / 7f; bool ok = doS > 28f || (doS > -3f ? Wjazd(a, w) : true); if (!ok && doS >= ham - 1.5f) { lim = Mathf.Min(lim, Mathf.Sqrt(2f * 2.6f * Mathf.Max(0f, doS - .4f))); if (a.v < .3f) a.czeka += dt; } else if (ok) a.czeka = 0f; }
                }
            }
            // przystanek autobusu
            if (t.postoje.Count > 0)
            {
                var ps = t.postoje[a.nrPostoju % t.postoje.Count]; float doP = ps.s - a.s; if (t.petla && doP < -1f) doP += t.Dl;
                if (a.naPostoju) { a.postoj -= dt; lim = 0f; if (a.postoj <= 0f) { a.naPostoju = false; a.nrPostoju = (a.nrPostoju + 1) % t.postoje.Count; } }
                else if (doP < 60f) { lim = Mathf.Min(lim, Mathf.Sqrt(2f * 1.5f * Mathf.Max(0f, doP - .2f)) + .15f); if (doP < 25f) a.migacz = 1; if (doP < .5f) { a.naPostoju = true; a.postoj = czasPrzystanku; a.v = 0f; przystanek?.Invoke(a, ps.przystanek); } }
            }
            if (!t.petla) { lim = Mathf.Min(lim, Mathf.Sqrt(2f * 1.8f * Mathf.Max(0f, kon - .1f)) + .1f); if (kon < 24f) a.migacz = 1; if (a.s < 12f) a.migacz = -1; }
            float wolne = Wolne(a, 10f + a.v * 2.4f); lim = Mathf.Min(lim, Mathf.Sqrt(2f * 3.2f * Mathf.Max(0f, wolne - 2.2f)));
            // włączanie się do ruchu: czekaj, aż przejadą
            if (!t.petla && a.s < 2.5f) foreach (var b in auta) if (b != a && b.jedzie && !b.zaparkowane) { var r = b.poz - a.poz; float tyl = -Vector2.Dot(r, a.kier), bok = Mathf.Abs(Vector2.Dot(r, Prawo(a.kier))); if (tyl > -7f && tyl < 6f + b.v * 3.2f && bok < 5.5f && Vector2.Dot(b.kier, a.kier) > .7f && b.v > .4f) lim = 0f; }
            float cel = (lim < a.v ? -1f : 1f); float am = lim < a.v ? (wolne < 6f || lim < .1f ? 7f : 4.2f) : 2.1f; float v0 = a.v; a.v = Mathf.MoveTowards(a.v, lim, am * dt); a.a = (a.v - v0) / Mathf.Max(1e-4f, dt); a.hamuje = a.a < -.6f || a.v < .2f;
            float ds = Mathf.Min(a.v * dt, Mathf.Max(0f, wolne - .6f)); a.s += ds; if (t.petla && a.s >= t.Dl) { a.s -= t.Dl; }
            if (a.v < .15f && a.sPrzedPrzeszkoda < 4f) { a.stoi += dt; if (a.stoi > 2.5f) { a.stoi = -5f; a.trabi = true; } } else if (a.v > .5f) a.stoi = 0f;
            // dwa auta obok siebie czekają na siebie nawzajem (wyjazd z zatoki): po chwili wystarcza sam prześwit nadwozi
            a.stoi2 = a.v < .15f && wolne < 4f && !a.naPostoju ? a.stoi2 + dt : a.v > 1.5f ? 0f : a.stoi2;
            a.poz = t.P(a.s); a.kier = t.T(a.s); if (!t.petla && kon < .35f) { Zwolnij(a); a.jedzie = false; a.zaparkowane = true; a.v = 0f; dojechal?.Invoke(a); }
        }
    }
}
#endif
