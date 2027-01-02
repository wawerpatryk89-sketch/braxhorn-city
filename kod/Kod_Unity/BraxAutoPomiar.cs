// POMIAR AUTA: program sam znajduje klamkę, pas drzwi, grubość drzwi, próg, podłogę, dach, fotel i kierownicę w każdym samochodzie.
// Wejście: punkty z powierzchni modelu, osobno drzwi kierowcy i cała reszta. Układ: x przód, y góra, lewa strona -z, metry, zero na ziemi pod środkiem auta.
// Co gra już zna (zawias, fotel, kierownica), jest brane z gry. Czego nie poda, jest liczone z kształtu. Ten sam rachunek co pomiar.js w narzędziu.
// Czysta matematyka, bez Unity.
using System;
using System.Collections.Generic;
using System.Linq;

public static class BraxAutoPomiar
{
    public struct Punkt { public double x, y, z; public bool szyba; public Punkt(double a, double b, double c, bool s) { x = a; y = b; z = c; szyba = s; } }
    public sealed class Dane { public string nazwa = ""; public List<Punkt> drzwi = new List<Punkt>(), reszta = new List<Punkt>(); public double? zawX, zawZ, pasZawiasu; /* oś drzwi otwieranych inaczej niż w bok; puste = zwykłe */ public BraxAutoRuch.W3? os; public double zawY; public BraxAutoRuch.W3? fotel, kierC, klamka; public double kierR = .185, kierT = 22, kat; }
    static double Cl(double x, double a, double b) => x < a ? a : x > b ? b : x; static double Rn(double x) => Math.Floor(x + .5);
    static double Kw(IEnumerable<double> a, double p) { var b = a.ToArray(); if (b.Length == 0) return double.NaN; Array.Sort(b); return b[Math.Min(b.Length - 1, Math.Max(0, (int)Math.Floor(p * (b.Length - 1) + .5)))]; } static double Med(IEnumerable<double> a) => Kw(a, .5);
    static long Kl(double a, double b) => ((long)a << 32) ^ (uint)(int)b; static int KA(long k) => (int)(k >> 32); static int KB(long k) => (int)(uint)k;
    static Dictionary<long, double> Kom(IEnumerable<Punkt> P, Func<Punkt, double> i, Func<Punkt, double> j, double r, Func<Punkt, double> f) { var M = new Dictionary<long, double>(); foreach (var p in P) { long k = Kl(Rn(i(p) / r), Rn(j(p) / r)); double v = f(p); if (!M.TryGetValue(k, out double o) || v > o) M[k] = v; } return M; }

    public static BraxAutoRuch.Auto Zmierz(Dane o)
    {
        var D = o.drzwi; var K = o.reszta; var inf = new List<string>(); var Dn = D.Where(p => !p.szyba).ToList(); var Ds = D.Where(p => p.szyba).ToList(); if (Dn.Count < 200) throw new Exception("brak drzwi");
        // lusterko odstaje daleko od blachy: nie liczy się do obrysu drzwi
        double y7 = Kw(Dn.Select(p => p.y), .7), skora0 = Kw(Dn.Where(p => p.y < y7).Select(p => p.z), .02); var L = Dn.Where(p => p.z > skora0 - .05).ToList(); double x0 = Kw(L.Select(p => p.x), .004), x1 = Kw(L.Select(p => p.x), .996), y0 = Kw(L.Select(p => p.y), .004);
        // pas: najwyższy rząd, w którym blacha drzwi ciągnie się przez prawie całą długość. Wyżej jest już tylko rama i szyba
        double sx0 = x0 + .22 * (x1 - x0), sx1 = x1 - .28 * (x1 - x0); int nb = Math.Max(6, (int)Rn((sx1 - sx0) / .03)); var rz = new Dictionary<int, HashSet<int>>(); foreach (var p in L) { if (p.x < sx0 || p.x > sx1) continue; int j = (int)Rn(p.y / .02); if (!rz.TryGetValue(j, out var s)) rz[j] = s = new HashSet<int>(); s.Add((int)Math.Floor((p.x - sx0) / (sx1 - sx0) * nb)); }
        double pas = double.NaN; int gora = rz.Keys.Max(); for (int j = (int)Rn(y0 / .02) + 6; j <= gora; j++) { int a = rz.TryGetValue(j, out var s1) ? s1.Count : 0, b = rz.TryGetValue(j + 1, out var s2) ? s2.Count : 0; if ((a + b) / 2.0 >= .62 * nb) pas = j * .02; else if (j * .02 > y0 + .35 && !double.IsNaN(pas) && j * .02 > pas + .05) break; }
        if (!(pas > y0 + .2)) pas = y0 + .58 * (Kw(L.Select(p => p.y), .998) - y0); var szk = Ds.Where(p => p.x > sx0 && p.x < sx1).ToList(); if (szk.Count > 30) { double d = Kw(szk.Select(p => p.y), .03); if (d > y0 + .3 && d < pas + .02) pas = Math.Max(d, pas - .10); }
        // gra trzyma zawias na wysokości pasa: gdy szyba jest namalowana, a nie osobna, to on rozstrzyga
        if (o.pasZawiasu.HasValue && Math.Abs(o.pasZawiasu.Value - pas) > .13 && o.pasZawiasu.Value > y0 + .3) { pas = o.pasZawiasu.Value; inf.Add("pas z zawiasu"); }
        // blacha zewnętrzna i boczek: w pasie pod szybą
        var sr = L.Where(p => p.x > sx0 && p.x < sx1 && p.y < pas - .06 && p.y > pas - .36).ToList(); double skora = Med(Kom(sr, p => p.x, p => p.y, .03, p => -p.z).Values.Select(v => -v)), wew_z = Kw(Kom(sr, p => p.x, p => p.y, .03, p => p.z).Values, .78); if (wew_z - skora < .07) { wew_z = skora + .17; inf.Add("drzwi bez boczku"); } wew_z = Cl(wew_z, skora + .12, skora + .34);
        double tylX = Kw(L.Where(p => Math.Abs(p.y - (pas - .13)) < .05).Select(p => p.x), .005), przodX = Kw(L.Where(p => Math.Abs(p.y - (pas - .15)) < .07).Select(p => p.x), .995);
        double zawX = o.zawX ?? przodX - .01, zawZ = o.zawZ ?? Kw(L.Where(p => p.x > przodX - .10 && p.y < pas - .04 && p.y > pas - .35).Select(p => p.z), .1);
        // klamka: to, co odstaje od gładkiej blachy albo jest w nią wpuszczone, przy tylnej krawędzi drzwi. Gdy nic takiego nie ma, miejsce typowe
        const double R = .015; var Z = Kom(D.Where(p => p.x > tylX - .02 && p.x < tylX + .46 && p.y > pas - .36 && p.y < pas + .03 && p.z < skora + .06 && p.z > skora - .13), p => p.x, p => p.y, R, p => -p.z); var cz = new Dictionary<long, double>(); var wp = new Dictionary<long, double>();
        foreach (var kv in Z) { int a = KA(kv.Key), b = KB(kv.Key); var s = new List<double>(); for (int i = -6; i <= 6; i += 2) for (int j = -6; j <= 6; j += 2) if (Z.TryGetValue(Kl(a + i, b + j), out double t)) s.Add(t); if (s.Count > 8) { double d = kv.Value - Med(s); if (d > .009 && d < .10) cz[kv.Key] = d; else if (d < -.011 && d > -.08) wp[kv.Key] = -d; } }
        double[] Plama(Dictionary<long, double> C, double mn)
        {
            double[] naj = null; double nkl = 0; var byl = new HashSet<long>(); foreach (long k0 in C.Keys)
            {
                if (byl.Contains(k0)) continue; var st = new Stack<long>(); st.Push(k0); var c = new List<long>(); byl.Add(k0); while (st.Count > 0) { long k = st.Pop(); c.Add(k); int a = KA(k), b = KB(k); for (int i = -2; i <= 2; i++) for (int j = -1; j <= 1; j++) { long t = Kl(a + i, b + j); if (C.ContainsKey(t) && byl.Add(t)) st.Push(t); } }
                double dx = (c.Max(KA) - c.Min(KA) + 1) * R, dy = (c.Max(KB) - c.Min(KB) + 1) * R; if (dx < .05 || dx > .30 || dy > .11 || dx < dy * 1.1 || c.Count < 5) continue; double g = (Med(c.Select(k => (double)KB(k))) * R - (pas - .14)) / .12, oc = c.Count * Med(c.Select(k => C[k])) * Math.Exp(-(g * g)); if (oc > nkl) { nkl = oc; naj = new[] { c.Sum(k => (double)KA(k)) / c.Count * R, c.Sum(k => (double)KB(k)) / c.Count * R, -c.Max(k => Z[k]) }; }
            }
            return nkl > mn ? naj : null;
        }
        double[] kl; if (o.klamka.HasValue) { var k = o.klamka.Value; kl = new[] { k.x, k.y, k.z }; inf.Add("klamka z gry"); } else { kl = Plama(cz, .05); string rodz = "klamka znaleziona"; if (kl == null) { kl = Plama(wp, .10); rodz = "klamka wpuszczona"; } if (kl != null) inf.Add(rodz); else { double x = tylX + Math.Min(.17, (przodX - tylX) * .18), y = pas - .12, z = Kw(L.Where(p => Math.Abs(p.x - x) < .05 && Math.Abs(p.y - y) < .05).Select(p => p.z), .05); kl = new[] { x, y, (double.IsNaN(z) ? skora : z) - .005 }; inf.Add("klamka licowana"); } }
        kl[2] = Math.Min(kl[2], skora + .01) - (o.klamka.HasValue ? 0 : .03);
        // kierownica: obręcz szukana w kabinie, chyba że gra ma ją osobno
        bool jestK = o.kierC.HasValue; double kx = 0, ky = 0, kz = 0, kr = o.kierR, kt = o.kierT; if (jestK) { var k = o.kierC.Value; kx = k.x; ky = k.y; kz = k.z; inf.Add("kierownica z gry"); }
        else
        {
            var wox = new HashSet<(int, int, int)>(); var C = new List<Punkt>(); foreach (var p in K) if (!p.szyba && p.x > tylX + .30 && p.x < przodX + .25 && p.y > pas - .50 && p.y < pas + .32 && p.z > wew_z - .02 && p.z < -.06 && wox.Add(((int)Rn(p.x / .018), (int)Rn(p.y / .018), (int)Rn(p.z / .018)))) C.Add(p); var CA = C.ToArray(); var B = new float[36];
            double Ocen(double x, double y, double z, double r, double t) { double c = Math.Cos(t), s = Math.Sin(t); Array.Clear(B, 0, 36); double zl = 0; foreach (var p in CA) { double dx = p.x - x, dy = p.y - y, dz = p.z - z, n = -dx * c + dy * s; if (n > .05 || n < -.03) continue; double a = dx * s + dy * c, ro = Math.Sqrt(a * a + dz * dz); if (Math.Abs(ro - r) < .016 && Math.Abs(n) < .022) { int b = Math.Min(35, (int)Math.Floor((Math.Atan2(dz, a) / Math.PI + 1) * 18)); double v = 1 - Math.Sqrt((ro - r) * (ro - r) + n * n) / .045; if (v > B[b]) B[b] = (float)v; } else if (ro > r + .03 && ro < r + .07 && Math.Abs(n) < .02 || n > .025 && ro < r) zl++; } double su = 0; foreach (float v in B) su += v; return su - Math.Min(8, zl * .06); }
            double nj = 0; if (CA.Length > 50)
            {
                double? zf = o.fotel?.z; var zs = zf.HasValue ? new[] { zf.Value - .02, zf.Value, zf.Value + .02 } : new[] { -.46, -.42, -.38, -.34, -.30 }; for (double x = tylX + .42; x < przodX + .12; x += .03) for (double y = pas - .28; y < pas + .14; y += .03) foreach (double z in zs) foreach (double r in new[] { .165, .185, .205 }) foreach (double t in new[] { .28, .48 }) { double v = Ocen(x, y, z, r, t); if (v > nj) { nj = v; kx = x; ky = y; kz = z; kr = r; kt = t; } }
                if (nj > 0) for (double g = .02; g > .003; g *= .6) for (int it = 0; it < 3; it++) for (int i = 0; i < 10; i++) { int w = i / 2; double d = (i % 2 == 0 ? 1 : -1) * (w == 3 ? g * .5 : w == 4 ? g * 4 : g), x = kx, y = ky, z = kz, r = kr, t = kt; if (w == 0) x += d; else if (w == 1) y += d; else if (w == 2) z += d; else if (w == 3) r += d; else t += d; if (r < .14 || r > .24 || t < .1 || t > 1.1) continue; double v = Ocen(x, y, z, r, t); if (v > nj) { nj = v; kx = x; ky = y; kz = z; kr = r; kt = t; } }
            }
            if (nj >= 14) { jestK = true; kt *= 180 / Math.PI; inf.Add("kierownica znaleziona"); }
        }
        double zk = o.fotel?.z ?? (jestK ? kz : -.38);
        // próg: najwyższa krawędź nadwozia pod drzwiami
        var pr = new Dictionary<int, double>(); foreach (var p in K) { if (p.x < sx0 || p.x > sx1 || p.z < skora - .03 || p.z > wew_z + .02 || p.y > y0 + .17) continue; int k = (int)Rn(p.x / .04); pr[k] = Math.Max(pr.TryGetValue(k, out double v) ? v : 0, p.y); } double prog = Math.Max(pr.Count > 3 ? Kw(pr.Values, .75) : y0 + .02, y0);
        // fotel: pierwszy od kierownicy w tył stromy próg w górę to oparcie
        double fx, fy, fz = zk; if (o.fotel.HasValue) { fx = o.fotel.Value.x; fy = o.fotel.Value.y; inf.Add("fotel z gry"); }
        else { var top = new Dictionary<int, double>(); foreach (var p in K) if (!p.szyba && Math.Abs(p.z - zk) < .10 && p.y < pas - .02 && p.x > tylX - .35 && p.x < przodX) { int k = (int)Rn(p.x / .03); if (!top.TryGetValue(k, out double v) || p.y > v) top[k] = p.y; } double kk = jestK ? kx : tylX + .80, sie = 1e9, xo = double.NaN; for (int k = (int)Rn((kk - .12) / .03); k > (int)Rn((tylX - .35) / .03); k--) { if (!top.TryGetValue(k, out double v)) continue; if (v < sie) sie = v; if (v > sie + .24 && sie < pas - .25) { xo = k * .03; break; } } if (double.IsNaN(xo)) { fx = kk - .47; fy = (jestK ? ky : pas) - .36; inf.Add("fotel z kierownicy"); } else { fx = xo + .155; fy = sie + .125; inf.Add("fotel znaleziony"); } }
        if (!jestK) { kx = fx + .46; ky = fy + .35; kz = zk; kr = .185; kt = 22; inf.Add("kierownica typowa"); }
        // podłoga: to, na co patrzy się z góry przed fotelem
        var pd = Kom(K.Where(p => !p.szyba && p.x > fx + .38 && p.x < fx + .72 && p.z > wew_z + .10 && p.z < zk + .14 && p.y < fy - .05 && p.y > .08), p => p.x, p => p.z, .04, p => p.y).Values; double podl = pd.Count > 8 ? Kw(pd, .3) : prog; podl = Math.Min(Cl(podl, prog - .16, prog + .05), fy - .10);
        // dach: podsufitka nad głową i dolna krawędź dachu w otworze drzwi
        var nad = K.Where(p => !p.szyba && p.y > pas + .16 && p.y > fy + .5).ToList(); List<double> Dol(IEnumerable<Punkt> P) => Kom(P, p => p.x, p => p.z, .04, p => -p.y).Values.Select(v => -v).ToList(); var sf = Dol(nad.Where(p => p.x > fx - .06 && p.x < fx + .22 && Math.Abs(p.z - zk) < .16 && p.y < fy + 1.5)); double sufit = sf.Count > 6 ? Kw(sf, .55) : 9; var da = Dol(nad.Where(p => p.x > fx - .05 && p.x < fx + .40 && p.z < zk - .10 && p.z > skora - .02)); double dach = da.Count > 4 && sufit < 9 ? Math.Min(sufit, Kw(da, .08)) : sufit;
        double h = fy - podl; double r2(double v) => Math.Floor(v * 1e4 + .5) / 1e4; var V = new BraxAutoRuch.Auto { nazwa = o.nazwa, klamka = new BraxAutoRuch.W3(r2(kl[0]), r2(kl[1]), r2(kl[2])), zawX = r2(zawX), zawZ = r2(zawZ), pas = r2(pas), prog = r2(prog), podl = r2(podl), wew_z = r2(wew_z), dachY = r2(dach), dachZ = r2(wew_z + .04), sufit = r2(sufit), fotel = new BraxAutoRuch.W3(r2(fx), r2(fy), r2(fz)), opar = Cl(37 - 54 * h, 8, 32), kierC = new BraxAutoRuch.W3(r2(kx), r2(ky), r2(kz)), kierR = r2(kr), kierT = r2(kt), noga = r2(Cl(.82 - .42 * h, .56, .78)), kat = o.kat, opis = string.Join(", ", inf) }; if (o.os.HasValue) { V.os = o.os.Value; V.zawY = r2(o.zawY); }
        // bryła do omijania: punkty co 3 cm, bez fotela kierowcy (ugina się) i bez podłogi
        sbyte[] B3(IEnumerable<Punkt> P) { var S = new HashSet<(int, int, int)>(); var l = new List<sbyte>(); foreach (var p in P) { int a = (int)Rn(p.x / .03), b = (int)Rn(p.y / .03), c = (int)Rn(p.z / .03); if (Math.Abs(a) > 127 || Math.Abs(b) > 127 || Math.Abs(c) > 127 || !S.Add((a, b, c))) continue; l.Add((sbyte)a); l.Add((sbyte)b); l.Add((sbyte)c); } return l.ToArray(); }
        var F = V.fotel; double wn = V.wew_z; V.nad = B3(K.Where(p => { if (p.y < V.podl + .07 && p.z > wn - .1 || p.y < .16) return false; double dx = p.x - V.kierC.x, dy = p.y - V.kierC.y, dz = p.z - V.kierC.z; bool kol = Math.Sqrt(dx * dx + dy * dy + dz * dz) < V.kierR + .05; if (!kol && p.z > wn - .02 && p.z < F.z + .34 && p.x < F.x + .50 && p.x > F.x - 1.1 && p.y < F.y + .72) return false; return !(p.x > F.x + 1.15 || p.x < F.x - .95 || p.z > .12); })); V.drzwi = B3(D); return V;
    }

    /// <summary>Trójkąt siatki zamieniony na punkty co 1,5 cm.</summary>
    public static void Trojkat(List<Punkt> l, HashSet<(int, int, int)> byl, BraxAutoRuch.W3 A, BraxAutoRuch.W3 B, BraxAutoRuch.W3 C, bool szyba, double r = .015)
    {
        if (Math.Min(A.z, Math.Min(B.z, C.z)) > .35) return; var e1 = B - A; var e2 = C - A; int n = Math.Max(1, (int)Math.Ceiling(Math.Max(e1.Dl, Math.Max(e2.Dl, (B - C).Dl)) / r)); if (n > 600) n = 600;
        for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) { var p = A + e1 * (i / (double)n) + e2 * (j / (double)n); if (byl.Add(((int)Rn(p.x / r), (int)Rn(p.y / r) * 2 + (szyba ? 1 : 0), (int)Rn(p.z / r)))) l.Add(new Punkt(p.x, p.y, p.z, szyba)); }
    }
}
