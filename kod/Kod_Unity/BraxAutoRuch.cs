// WSIADANIE DO KAŻDEGO AUTA, LICZONE W GRZE. Ruch jest z nagrania prawdziwego człowieka. Liczone jest tylko to, czego nagranie nie może wiedzieć:
// gdzie to auto ma klamkę, próg, dach, fotel i kierownicę. Ciało idzie drogą, na której nie wchodzi w karoserię ani w drzwi, drzwi otwiera i zamyka jego dłoń,
// a stopa, która stoi na ziemi, stoi w miejscu. Tułów nie jest wyginany: pochyla się cały, z bioder.
// Czysta matematyka, bez Unity: można ją liczyć w tle. Układ auta: x przód, y góra, z prawo (lewa strona -z), metry, zero na ziemi pod środkiem auta.
// To ten sam rachunek co auta.js w narzędziu, sprawdzony liczba po liczbie.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public static class BraxAutoRuch
{
    // ==================== matematyka ====================
    public struct W3
    {
        public double x, y, z; public W3(double a, double b, double c) { x = a; y = b; z = c; }
        public static W3 operator +(W3 a, W3 b) => new W3(a.x + b.x, a.y + b.y, a.z + b.z); public static W3 operator -(W3 a, W3 b) => new W3(a.x - b.x, a.y - b.y, a.z - b.z); public static W3 operator *(W3 a, double k) => new W3(a.x * k, a.y * k, a.z * k); public static W3 operator -(W3 a) => new W3(-a.x, -a.y, -a.z);
        public double Dl => Math.Sqrt(x * x + y * y + z * z); public W3 Nrm { get { double l = Dl; if (l == 0) l = 1; return new W3(x / l, y / l, z / l); } }
        public double this[int i] => i == 0 ? x : i == 1 ? y : z;
    }
    public struct Ob { public double x, y, z, w; public Ob(double a, double b, double c, double d) { x = a; y = b; z = c; w = d; } public Ob Inv => new Ob(-x, -y, -z, w); public static Ob Nic => new Ob(0, 0, 0, 1); public Ob Minus => new Ob(-x, -y, -z, -w); }
    static double Il(W3 a, W3 b) => a.x * b.x + a.y * b.y + a.z * b.z; static W3 Krz(W3 a, W3 b) => new W3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
    static double Mi(double a, double b, double t) => a + (b - a) * t; static W3 Mi(W3 a, W3 b, double t) => a + (b - a) * t; static double Cl(double x, double a, double b) => x < a ? a : x > b ? b : x; static int ClI(int x, int a, int b) => x < a ? a : x > b ? b : x;
    static double S(double a, double b, double t) { double u = Cl((t - a) / (b - a), 0, 1); return u * u * u * (u * (6 * u - 15) + 10); }
    static Ob Mul(Ob a, Ob b) => new Ob(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
    static W3 Rot(Ob q, W3 v) { double tx = 2 * (q.y * v.z - q.z * v.y), ty = 2 * (q.z * v.x - q.x * v.z), tz = 2 * (q.x * v.y - q.y * v.x); return new W3(v.x + q.w * tx + q.y * tz - q.z * ty, v.y + q.w * ty + q.z * tx - q.x * tz, v.z + q.w * tz + q.x * ty - q.y * tx); }
    static Ob OsR(W3 v, double k) { var n = v.Nrm; double s = Math.Sin(k / 2); return new Ob(n.x * s, n.y * s, n.z * s, Math.Cos(k / 2)); }
    static Ob Od(W3 a, W3 b) { a = a.Nrm; b = b.Nrm; double u = 1 + Il(a, b); if (u < 1e-6) return new Ob(0, 1, 0, 0); var c = Krz(a, b); double l = Math.Sqrt(c.x * c.x + c.y * c.y + c.z * c.z + u * u); return new Ob(c.x / l, c.y / l, c.z / l, u / l); }
    static double Do(Ob a, Ob b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
    static Ob Dziel(double x, double y, double z, double w) { double l = Math.Sqrt(x * x + y * y + z * z + w * w); return new Ob(x / l, y / l, z / l, w / l); }
    static Ob Nlq(Ob a, Ob b, double t) { double s = Do(a, b) < 0 ? -1 : 1; return Dziel(a.x + (b.x * s - a.x) * t, a.y + (b.y * s - a.y) * t, a.z + (b.z * s - a.z) * t, a.w + (b.w * s - a.w) * t); }
    static double Skret(Ob q, W3 d) { double p = q.x * d.x + q.y * d.y + q.z * d.z, l = Math.Sqrt(p * p + q.w * q.w); if (l == 0) l = 1e-9; var t = new Ob(d.x * p / l, d.y * p / l, d.z * p / l, q.w / l); if (t.w < 0) t = t.Minus; return 2 * Math.Atan2(t.x * d.x + t.y * d.y + t.z * d.z, t.w); }
    static double Zaokr(double x) => Math.Floor(x + .5);       // tak jak w narzędziu, żeby liczby były te same
    const double RD = Math.PI / 180, PI2 = Math.PI * 2; const int NK = 52, LH = 9, PH = 17, LS = 12, PS = 20;
    static double[] Gl(double[] x, int w) { int n = x.Length; var o = new double[n]; for (int i = 0; i < n; i++) { double s = 0, z = 0; for (int k = -w; k <= w; k++) { double g = 1 - Math.Abs(k) / (double)(w + 1); s += x[ClI(i + k, 0, n - 1)] * g; z += g; } o[i] = s / z; } return o; }
    static double[] Glp(double[] x, int w, bool petla) { if (!petla) return Gl(x, w); int n = x.Length - 1; var o = new double[n + 1]; for (int i = 0; i <= n; i++) { double s = 0, z = 0; for (int k = -w; k <= w; k++) { double g = 1 - Math.Abs(k) / (double)(w + 1); s += x[((i + k) % n + n) % n] * g; z += g; } o[i] = s / z; } return o; }
    static double[] Obw(double[] x, int w) { int n = x.Length; var o = new double[n]; for (int i = 0; i < n; i++) { double m = 0; for (int k = -w; k <= w; k++) m = Math.Max(m, x[ClI(i + k, 0, n - 1)]); o[i] = m; } return o; }
    static double[] Gauss(double[] a, int zasieg, double dwaS2) { int n = a.Length; var o = new double[n]; for (int i = 0; i < n; i++) { double s = 0, c = 0; for (int k = -zasieg; k <= zasieg; k++) { double g = Math.Exp(-k * k / dwaS2); s += a[ClI(i + k, 0, n - 1)] * g; c += g; } o[i] = s / c; } return o; }
    static T[] Kazdy<T>(int n, Func<int, T> f) { var o = new T[n]; for (int i = 0; i < n; i++) o[i] = f(i); return o; }

    // ==================== dane postaci (plik z narzędzia) ====================
    public sealed class Nagranie { public int n; public Ob[][] Q; public W3[] H, L, R, dL, dP; }
    public sealed class Czlowiek
    {
        public string nazwa; public double m, u, biodraY, stopaY, mxY; int nb; int[] par, jk; W3[] lp; Ob[] lq, B; public W3[] spocz = new W3[22]; public Ob[] D = new Ob[NK]; public double[] dzD = new double[2]; public W3[] dzF = new W3[2], dzN = new W3[2]; public double[] gr = new double[13]; public W3 srGlowy; public bool rek; public Ob[][] luz = new Ob[2][]; public Nagranie wsiada, wysiada, kierowca, pasazer;
        internal readonly Dictionary<string, double[]> nogi = new Dictionary<string, double[]>();
        public static Czlowiek Czytaj(byte[] b)
        {
            var r = new BinaryReader(new MemoryStream(b), Encoding.UTF8); if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BAA1") throw new FormatException("zły plik postaci"); bool dokl = r.ReadByte() != 0; var c = new Czlowiek(); int dl = r.ReadByte(); c.nazwa = Encoding.UTF8.GetString(r.ReadBytes(dl));
            W3 V() { double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble(); return new W3(x, y, z); } Ob O() { double x = r.ReadDouble(), y = r.ReadDouble(), z = r.ReadDouble(), w = r.ReadDouble(); return new Ob(x, y, z, w); } W3 Vf() { double x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(); return new W3(x, y, z); } Ob Of() { double x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle(), w = r.ReadSingle(); return new Ob(x, y, z, w); }
            c.m = r.ReadDouble(); c.u = 1 / c.m; c.biodraY = r.ReadDouble(); c.stopaY = r.ReadDouble(); c.mxY = r.ReadDouble(); c.nb = r.ReadInt32(); c.par = new int[c.nb]; c.jk = new int[c.nb]; c.lp = new W3[c.nb]; c.lq = new Ob[c.nb]; c.B = new Ob[c.nb];
            for (int i = 0; i < c.nb; i++) { c.par[i] = r.ReadInt32(); c.jk[i] = r.ReadInt32(); c.lp[i] = V(); c.lq[i] = O(); c.B[i] = O(); } for (int j = 0; j < 22; j++) c.spocz[j] = V(); for (int j = 0; j < NK; j++) c.D[j] = O(); for (int s = 0; s < 2; s++) { c.dzD[s] = r.ReadDouble(); c.dzF[s] = V(); c.dzN[s] = V(); }
            for (int i = 0; i < 13; i++) c.gr[i] = r.ReadDouble(); c.srGlowy = V(); c.rek = r.ReadInt32() != 0; for (int s = 0; s < 2; s++) { c.luz[s] = new Ob[15]; for (int k = 0; k < 15; k++) c.luz[s][k] = Of(); }
            Ob[] Kl() { var q = new Ob[NK]; for (int j = 0; j < NK; j++) if (dokl) q[j] = Of(); else { double x = r.ReadInt16(), y = r.ReadInt16(), z = r.ReadInt16(), w = r.ReadInt16(); q[j] = Dziel(x, y, z, w); } return q; }
            Nagranie N1() { var n = new Nagranie { n = r.ReadInt32() }; n.Q = Kazdy(n.n, _ => Kl()); n.H = Kazdy(n.n, _ => Vf()); return n; } Nagranie N2() { var n = new Nagranie { n = r.ReadInt32() }; n.Q = new Ob[n.n][]; n.H = new W3[n.n]; n.L = new W3[n.n]; n.R = new W3[n.n]; n.dL = new W3[n.n]; n.dP = new W3[n.n]; for (int i = 0; i < n.n; i++) { n.Q[i] = Kl(); n.H[i] = Vf(); n.L[i] = Vf(); n.R[i] = Vf(); n.dL[i] = Vf(); n.dP[i] = Vf(); } return n; }
            c.wsiada = N1(); c.wysiada = N1(); c.kierowca = N2(); c.pasazer = N2(); return c;
        }
        /// <summary>Ta sama postać, gdy w grze jest wyższa albo niższa niż w narzędziu. biodra = wysokość bioder nad ziemią w metrach.</summary>
        public Czlowiek Wysokosc(double biodra) { double m2 = biodra / biodraY; if (Math.Abs(m2 / m - 1) < .005) return this; var c = new Czlowiek(m2, m2 / m, this); return c; }
        public Czlowiek() { } Czlowiek(double m2, double k, Czlowiek z) { nazwa = z.nazwa; m = m2; u = 1 / m2; biodraY = z.biodraY; stopaY = z.stopaY; mxY = z.mxY; nb = z.nb; par = z.par; jk = z.jk; lp = z.lp; lq = z.lq; B = z.B; spocz = z.spocz; D = z.D; dzD = z.dzD; dzF = z.dzF; dzN = z.dzN; gr = Kazdy(13, i => z.gr[i] * k); srGlowy = z.srGlowy; rek = z.rek; luz = z.luz; wsiada = z.wsiada; wysiada = z.wysiada; kierowca = z.kierowca; pasazer = z.pasazer; }
        // położenie stawów: q to obroty względem pozy T, h to biodra w wysokościach bioder
        public W3[] Poza(Ob[] q, W3 h) { var P = new W3[22]; var W = new Ob[nb]; var X = new W3[nb]; for (int i = 0; i < nb; i++) { int p = par[i], j = jk[i]; W[i] = j >= 0 ? Mul(q[j], B[i]) : p < 0 ? lq[i] : Mul(W[p], lq[i]); X[i] = p < 0 ? new W3(h.x * biodraY, (1 + h.y) * biodraY, h.z * biodraY) : X[p] + Rot(W[p], lp[i]); if (j >= 0) P[j] = X[i]; } return P; }
        public double Kosc(int a, int b) => (spocz[b] - spocz[a]).Dl; public double Ramie => Kosc(7, 8) + Kosc(8, 9) + dzD[0] * .8;
    }

    // ==================== auto: wymiary i bryła ====================
    public sealed class Auto
    {
        public string nazwa = ""; public W3 klamka, fotel, kierC; public double zawX, zawZ, pas, prog, podl, wew_z, dachY, dachZ, sufit, opar, kierR, kierT, noga, kat; public string opis = "";
        /// <summary>Oś drzwi, kąt dodatni otwiera. Zwykłe drzwi: (0,-1,0). Drzwi do góry: oś w poprzek auta albo skośna, wtedy liczy się też wysokość osi zawY.</summary>
        public W3 os = new W3(0, -1, 0); public double zawY; public bool Pion => os.y < -.9999; public bool DoGory => Math.Abs(os.y) < .7;
        internal W3 Wek(double a, W3 v) { double t = a * Math.PI / 180, c = Math.Cos(t), s = Math.Sin(t), d = (os.x * v.x + os.y * v.y + os.z * v.z) * (1 - c); return new W3(v.x * c + (os.y * v.z - os.z * v.y) * s + os.x * d, v.y * c + (os.z * v.x - os.x * v.z) * s + os.y * d, v.z * c + (os.x * v.y - os.y * v.x) * s + os.z * d); }
        public W3 PoObrocie(double a, W3 p) => Obr(a, p);
        internal W3 Obr(double a, W3 p) { var r = Wek(a, new W3(p.x - zawX, p.y - zawY, p.z - zawZ)); return new W3(r.x + zawX, r.y + zawY, r.z + zawZ); }
        public sbyte[] nad, drzwi;                                   // punkty co 3 cm
        public byte[] Zapisz()
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms, Encoding.UTF8); w.Write(Encoding.ASCII.GetBytes("BAU1")); w.Write(nazwa); w.Write(opis); foreach (double d in new[] { klamka.x, klamka.y, klamka.z, fotel.x, fotel.y, fotel.z, kierC.x, kierC.y, kierC.z, zawX, zawZ, pas, prog, podl, wew_z, dachY, dachZ, sufit, opar, kierR, kierT, noga, kat, os.x, os.y, os.z, zawY }) w.Write(d); foreach (var t in new[] { nad, drzwi }) { w.Write(t.Length); w.Write((byte[])(Array)t); } w.Flush(); return ms.ToArray();
        }
        public static Auto Czytaj(byte[] b)
        {
            var r = new BinaryReader(new MemoryStream(b), Encoding.UTF8); if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BAU1") throw new FormatException("zły plik auta"); var a = new Auto { nazwa = r.ReadString(), opis = r.ReadString() }; double D() => r.ReadDouble(); W3 V() { double x = D(), y = D(), z = D(); return new W3(x, y, z); }
            a.klamka = V(); a.fotel = V(); a.kierC = V(); a.zawX = D(); a.zawZ = D(); a.pas = D(); a.prog = D(); a.podl = D(); a.wew_z = D(); a.dachY = D(); a.dachZ = D(); a.sufit = D(); a.opar = D(); a.kierR = D(); a.kierT = D(); a.noga = D(); a.kat = D(); a.os = V(); a.zawY = D(); sbyte[] T() { int n = r.ReadInt32(); return (sbyte[])(Array)r.ReadBytes(n); } a.nad = T(); a.drzwi = T(); return a;
        }
        Pole poleKab, poleDrzwi; readonly Dictionary<bool, double[]> boczki = new Dictionary<bool, double[]>();
        internal void Gotuj() { lock (boczki) if (poleKab == null) { poleDrzwi = new Pole(drzwi); poleKab = new Pole(nad); } }
        internal double Kab(double x, double y, double z) => poleKab.Odl(x, y, z);
        internal double Drzwi(double x, double y, double z, double c, double s) { x -= zawX; z -= zawZ; if (!Pion) { y -= zawY; double d = (os.x * x + os.y * y + os.z * z) * (1 - c); return poleDrzwi.Odl(zawX + x * c - (os.y * z - os.z * y) * s + os.x * d, zawY + y * c - (os.z * x - os.x * z) * s + os.y * d, zawZ + z * c - (os.x * y - os.y * x) * s + os.z * d); } return poleDrzwi.Odl(zawX + x * c + z * s, y, zawZ - x * s + z * c); }
        // głębokość prawdziwej powierzchni drzwi, od środka albo z zewnątrz; mediana 3 na 3, więc dłoń nie wpada w szczeliny
        const int nL = 24, nY = 16;
        internal double Boczek(double L, double y, bool zew)
        {
            double[] E; double y0 = pas - .60; lock (boczki) if (!boczki.TryGetValue(zew, out E))
                {
                    var D = new double[nL * nY]; for (int j = 0; j < nY; j++) for (int i = 0; i < nL; i++) { double l = .15 + i * .05, yy = y0 + j * .05, g = zew ? -.03 : .20; if (zew) { for (double d = -.16; d < .2; d += .01) if (Drzwi(zawX - l, yy, zawZ + d, 1, 0) < .018) { g = d; break; } } else for (double d = .36; d > -.1; d -= .01) if (Drzwi(zawX - l, yy, zawZ + d, 1, 0) < .018) { g = d; break; } D[j * nL + i] = g; }
                    E = new double[nL * nY]; var v = new double[9]; for (int c = 0; c < E.Length; c++) { int i = c % nL, j = c / nL, k = 0; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) v[k++] = D[ClI(j + a, 0, nY - 1) * nL + ClI(i + b, 0, nL - 1)]; Array.Sort(v); E[c] = v[5]; } boczki[zew] = E;
                }
            double ii = Cl((L - .15) / .05, 0, nL - 1.001), jj = Cl((y - y0) / .05, 0, nY - 1.001); int a1 = (int)ii, b1 = (int)jj; double u = ii - a1, w = jj - b1; return (E[b1 * nL + a1] * (1 - u) + E[b1 * nL + a1 + 1] * u) * (1 - w) + (E[(b1 + 1) * nL + a1] * (1 - u) + E[(b1 + 1) * nL + a1 + 1] * u) * w;
        }
    }
    // odległość od najbliższego punktu auta, do 21 cm
    sealed class Pole
    {
        const double RO = .03; const int M = 7; readonly int ox, oy, oz, nx, ny, nz; readonly float[] D;
        public Pole(sbyte[] P)
        {
            int ax = 127, ay = 127, az = 127, bx = -127, by = -127, bz = -127; for (int i = 0; i < P.Length; i += 3) { ax = Math.Min(ax, P[i]); ay = Math.Min(ay, P[i + 1]); az = Math.Min(az, P[i + 2]); bx = Math.Max(bx, P[i]); by = Math.Max(by, P[i + 1]); bz = Math.Max(bz, P[i + 2]); }
            ox = ax - M; oy = ay - M; oz = az - M; nx = bx - ax + 2 * M + 1; ny = by - ay + 2 * M + 1; nz = bz - az + 2 * M + 1; D = new float[nx * ny * nz]; for (int i = 0; i < D.Length; i++) D[i] = (float)(M * RO);
            var kd = new List<int>(); var kv = new List<float>(); for (int x = -M; x <= M; x++) for (int y = -M; y <= M; y++) for (int z = -M; z <= M; z++) { double d = Math.Sqrt(x * x + y * y + z * z); if (d < M) { kd.Add(x + nx * (y + ny * z)); kv.Add((float)(d * RO)); } }
            var KD = kd.ToArray(); var KV = kv.ToArray(); for (int i = 0; i < P.Length; i += 3) { int c = P[i] - ox + nx * (P[i + 1] - oy + ny * (P[i + 2] - oz)); for (int k = 0; k < KD.Length; k++) if (D[c + KD[k]] > KV[k]) D[c + KD[k]] = KV[k]; }
        }
        public double Odl(double x, double y, double z)
        {
            x = x / RO - ox; y = y / RO - oy; z = z / RO - oz; int i = (int)Math.Floor(x), j = (int)Math.Floor(y), k = (int)Math.Floor(z); if (i < 0 || j < 0 || k < 0 || i >= nx - 1 || j >= ny - 1 || k >= nz - 1) return M * RO; double u = x - i, v = y - j, t = z - k; int c = i + nx * (j + ny * k), Y = nx, Z = nx * ny;
            return ((D[c] * (1 - u) + D[c + 1] * u) * (1 - v) + (D[c + Y] * (1 - u) + D[c + Y + 1] * u) * v) * (1 - t) + ((D[c + Z] * (1 - u) + D[c + Z + 1] * u) * (1 - v) + (D[c + Z + Y] * (1 - u) + D[c + Z + Y + 1] * u) * v) * t;
        }
    }

    // ==================== gotowy ruch ====================
    public sealed class Wynik { public string nazwa; public int n; public double fps = 30; public bool petla, prawa; public Ob[][] q; public W3[] h; public double[] drzwi, kierownica; public double brakReki, brakStopy, koszt, katDrzwi; }

    // ---------- chwyt i stan jednej klatki ----------
    sealed class Chwyt { public W3 p, od, F, N; public double g = .9, w; public string ch; public bool kier; }
    sealed class Cel { public W3 p; public double w = 1; }
    sealed class Stan { public Ob[] q; public W3 h; public Cel L, R; public Chwyt[] rl = new Chwyt[0], rp = new Chwyt[0]; }

    static Ob[] Kopia(Ob[] q) => (Ob[])q.Clone(); static void Obr(Ob[] q, int j, Ob r) => q[j] = Mul(r, q[j]);
    static W3 Nadg(Czlowiek c, int s, Ob[] q, int j, W3 p, double g) => p + Rot(q[j], c.dzF[s]) * (-c.dzD[s] * g) + Rot(q[j], c.dzN[s]) * (-.026 * c.u);
    static void Ust(Czlowiek c, Ob[] q, int s, W3 F, W3 N) { int j = s == 1 ? PH : LH; var x = q[j]; var f = Rot(x, c.dzF[s]); var x1 = Mul(Od(f, F), x); var n1 = Rot(x1, c.dzN[s]); var fn = F.Nrm; var np = (N + fn * -Il(N, fn)).Nrm; double k = Math.Atan2(Il(Krz(n1, np), fn), Il(n1, np)); var x2 = Mul(OsR(fn, k), x1); var y = Nlq(x, x2, 1); Obr(q, j, Mul(y, x.Inv)); }
    // palce w chwycie: zgięcia w radianach (nasada, środek, koniec) i kciuk
    static readonly Dictionary<string, double[]> CH = new Dictionary<string, double[]> { ["kier"] = new[] { .95, 1.15, .6, .9 }, ["rama"] = new[] { .55, .95, .5, .45 }, ["klamka"] = new[] { .75, 1.05, .55, .5 }, ["plask"] = new[] { .06, .08, .05, 0 } };
    static Ob ZoZ(double x, double y, double z, double t) { double a = Math.Sin(t / 2); return new Ob(x * a, y * a, z * a, Math.Cos(t / 2)); }
    static void Palce(Czlowiek cz, Ob[] q, int sd, double w, string nazwa)
    {
        if (w <= 0 || cz.rek || nazwa == null || !CH.TryGetValue(nazwa, out var z)) return; double u = sd == 1 ? -1 : 1, kc = z[3]; int b = sd == 1 ? 37 : 22; var H = q[sd == 1 ? PH : LH]; var KC = new W3(.78 * u, -.22, .58).Nrm;
        for (int f = 1; f < 5; f++) { double c = 0, od = (2.2 - f) * .045; for (int m = 0; m < 3; m++) { c += z[m] * (1 + (f - 2) * .03); q[b + f * 3 + m] = Nlq(q[b + f * 3 + m], Mul(H, Mul(ZoZ(0, -u, 0, od * (1 - Math.Min(1, z[0]))), ZoZ(0, 0, -u, c))), w); } }
        if (kc > 0) { var d = new[] { new W3(.52 * u, -.62, .58), new W3(.78 * u, -.60, .18), new W3(.80 * u, -.42, -.30) }; for (int m = 0; m < 3; m++) q[b + m] = Nlq(q[b + m], Mul(H, Od(KC, d[m])), w * kc); }
    }
    // kończyna do celu najmniejszym obrotem: najpierw zawias o brakujący kąt, potem cała kończyna. Skręt kości zostaje z nagrania
    static double IkMin(Czlowiek c, Ob[] q, W3 h, int a, int b, int k, W3 cel, W3 osL)
    {
        var P = c.Poza(q, h); var A = P[a]; var B = P[b]; var v1 = B - A; var v2 = P[k] - B; double l1 = v1.Dl, l2 = v2.Dl; var d = cel - A; double D = Cl(d.Dl, Math.Abs(l1 - l2) * 1.02, (l1 + l2) * .9995); var ax = Krz(v1, v2); double s = ax.Dl / (l1 * l2); var z_ = Rot(q[a], osL).Nrm; var a_ = s > 1e-4 ? ax.Nrm : z_; double g = S(.10, .35, s); ax = (a_ * g + z_ * (1 - g)).Nrm;
        { var v_ = (v1 * (1 / l1) + v2 * (1 / l2)).Nrm; var w_ = ax + v_ * -Il(ax, v_); if (w_.Dl > .2) ax = w_.Nrm; }
        double f1 = Math.PI - Math.Acos(Cl((l1 * l1 + l2 * l2 - D * D) / (2 * l1 * l2), -1, 1)); var a1 = v1 * (1 / l1); var a2 = v2 * (1 / l2); double pq = Il(ax, a1) * Il(ax, a2), X = Il(a1, a2) - pq, Y = Il(Krz(ax, a2), a1), R_ = Math.Sqrt(X * X + Y * Y); if (R_ == 0) R_ = 1e-9; var zg = OsR(ax, Math.Atan2(Y, X) + Math.Acos(Cl((Math.Cos(f1) - pq) / R_, -1, 1)));
        var C1 = B + Rot(zg, v2); var R = Od((C1 - A).Nrm, d.Nrm); Obr(q, a, R); Obr(q, b, Mul(R, zg)); return (c.Poza(q, h)[k] - cel).Dl;
    }
    // oś łokcia i kolana klatka po klatce; gdy kończyna jest prosta, oś bierze się z najbliższych klatek, w których była zgięta
    static W3[] OsieZ(Czlowiek c, Ob[][] Q, W3[] H, int a, int b, int k, bool petla)
    {
        int n = Q.Length; var A = new W3[n]; var g = new double[n]; for (int i = 0; i < n; i++) { var P = c.Poza(Q[i], H[i]); var v1 = P[b] - P[a]; var v2 = P[k] - P[b]; var x = Krz(v1, v2); double il = v1.Dl * v2.Dl, s = x.Dl / (il == 0 ? 1 : il); A[i] = s > 1e-4 ? Rot(Q[i][a].Inv, x * (1 / x.Dl)) : new W3(); g[i] = S(.08, .30, s); }
        var za = a == 7 ? new W3(0, -1, 0) : a == 15 ? new W3(0, 1, 0) : new W3(1, 0, 0); var o = new W3[n]; for (int i = 0; i < n; i++) { var w = new W3(); double su = 0; for (int W = 6; W <= n && su < .5; W *= 3) { w = new W3(); su = 0; for (int e = -W; e <= W; e++) { int j = petla ? ((i + e) % (n - 1) + n - 1) % (n - 1) : i + e; if (j < 0 || j >= n || g[j] == 0) continue; double z = g[j] * (1 - Math.Abs(e) / (double)(W + 1)); w += A[j] * z; su += z; } } o[i] = w.Dl > .2 * su && su > .05 ? w.Nrm : za; }
        var X = Glp(Kazdy(n, i => o[i].x), 3, petla); var Y = Glp(Kazdy(n, i => o[i].y), 3, petla); var Z = Glp(Kazdy(n, i => o[i].z), 3, petla); return Kazdy(n, i => new W3(X[i], Y[i], Z[i]));
    }

    // ==================== silnik wierny: ciało jak w nagraniu, ruszają się tylko ręce i nogi, i tylko tyle, ile brakuje ====================
    static Wynik Wierny(Czlowiek c, Stan[] st, bool petla, bool bezLuznych)
    {
        int n = st.Length; double b = c.biodraY, u = c.u, m = c.m, bR = 0, bS = 0;
        if (!petla)
        {
            foreach (bool lewa in new[] { true, false }) { int dl = (lewa ? st[0].rl : st[0].rp).Length; for (int x = 0; x < dl; x++) { var w = Gl(Kazdy(n, i => (lewa ? st[i].rl : st[i].rp)[x].w), 5); for (int i = 0; i < n; i++) (lewa ? st[i].rl : st[i].rp)[x].w = w[i] < .004 ? 0 : w[i] > .996 ? 1 : w[i]; } }
            foreach (bool lewa in new[] { true, false }) { bool wsz = true; foreach (var z in st) if ((lewa ? z.L : z.R) == null) wsz = false; if (!wsz) continue; var w = Gl(Kazdy(n, i => (lewa ? st[i].L : st[i].R).w), 5); for (int i = 0; i < n; i++) (lewa ? st[i].L : st[i].R).w = w[i] < .004 ? 0 : w[i] > .996 ? 1 : w[i]; }
        }
        var QQ = Kazdy(n, i => Kopia(st[i].q)); var HH = Kazdy(n, i => new W3(st[i].h.x / b, st[i].h.y / b - 1, st[i].h.z / b));
        // nogi: gdy noga nie dosięga, stopa odrywa się płynnie
        foreach (bool lewa in new[] { true, false })
        {
            int a0 = lewa ? 10 : 18, a1 = a0 + 1, a2 = a0 + 2; bool jest = false; foreach (var z in st) { var k = lewa ? z.L : z.R; if (k != null && k.w > 0) jest = true; } if (!jest) continue; double lg = c.Kosc(a0, a1) + c.Kosc(a1, a2); var T_ = new W3[n]; var ma = new bool[n]; var DV = new W3[n];
            for (int i = 0; i < n; i++) { var k = lewa ? st[i].L : st[i].R; if (k == null || !(k.w > 0)) continue; var P = c.Poza(QQ[i], HH[i]); var t = Mi(P[a2], k.p, k.w); var d = t - P[a0]; double e = d.Dl - lg * .992; T_[i] = t; ma[i] = true; if (e > 0) DV[i] = d.Nrm * -e; }
            var OL = OsieZ(c, QQ, HH, a0, a1, a2, petla); var mag = Kazdy(n, i => DV[i].Dl); bool rusz = false; foreach (var x in mag) if (x > 1e-5) rusz = true;
            if (rusz) { var mg = Glp(petla ? mag : Obw(mag, 4), 5, petla); var kx = Glp(Kazdy(n, i => DV[i].x), 10, petla); var ky = Glp(Kazdy(n, i => DV[i].y), 10, petla); var kz = Glp(Kazdy(n, i => DV[i].z), 10, petla); for (int i = 0; i < n; i++) { var d = new W3(kx[i], ky[i], kz[i]); double l = d.Dl; DV[i] = l > 1e-7 ? d * (1 / l * mg[i]) : new W3(); } }
            for (int i = 0; i < n; i++) { if (!ma[i]) continue; var k = lewa ? st[i].L : st[i].R; var t1 = T_[i] + DV[i]; double e = IkMin(c, QQ[i], HH[i], a0, a1, a2, t1, OL[i]); if (k.w > .98) bS = Math.Max(bS, e + DV[i].Dl); }
        }
        // ręce
        for (int sd = 0; sd < 2; sd++)
        {
            int J = sd == 1 ? PH : LH, a0 = J - 2, a1 = J - 1, b0 = sd == 1 ? 37 : 22; Chwyt[] Lst(int i) => sd == 1 ? st[i].rp : st[i].rl; int nx = 0; for (int i = 0; i < n; i++) nx = Math.Max(nx, Lst(i).Length); if (!bezLuznych) for (int i = 0; i < n; i++) { var H = QQ[i][J]; for (int k = 0; k < 15; k++) QQ[i][b0 + k] = Mul(H, c.luz[sd][k]); } if (nx == 0) continue;
            var OA = OsieZ(c, QQ, HH, a0, a1, J, petla); Chwyt Daj(int i, int x) { var l = Lst(i); return x < l.Length && l[x].w > 0 ? l[x] : null; }
            (double, double) Kat(Chwyt k, W3 v) { var K = Krz(k.N, k.F).Nrm; var fp = v + K * -Il(v, K); double l = fp.Dl; return l < 1e-4 ? (0, 0) : (Cl(Math.Atan2(Il(Krz(k.F, fp), K), Il(k.F, fp)), -1, 1), l); }
            Ob DlonQ(int i, Chwyt k, double kt) { var F = k.F; var N = k.N; if (k.ch == "kier") { var K = Krz(k.N, k.F).Nrm; var R = OsR(K, kt); F = Rot(R, k.F); N = Rot(R, k.N); } var qh = Kopia(QQ[i]); Ust(c, qh, sd, F, N); return qh[J]; }
            (W3, double) CelR(int i, Ob Hx, W3 Wn) { var qt = Kopia(QQ[i]); qt[J] = Hx; var t = Wn; double sw = 0; for (int x = 0; x < nx; x++) { var k = Daj(i, x); if (k == null) continue; t += (k.kier ? Nadg(c, sd, qt, J, k.p, k.g) - Wn : k.p - k.od) * k.w; sw += k.w; } return (t, sw); }
            // chwyt obraca się wokół wieńca tak, żeby dłoń była przedłużeniem przedramienia
            var KT = Kazdy(nx, _ => new double[n]); for (int prz = 0; prz < 2; prz++)
            {
                var K0 = Kazdy(nx, _ => new double[n]); var K1 = Kazdy(nx, _ => new double[n]); for (int i = 0; i < n; i++)
                {
                    var P = c.Poza(QQ[i], HH[i]); var Wn = P[J]; var x0 = QQ[i][J]; var Hq = x0; for (int x = 0; x < nx; x++) { var k = Daj(i, x); if (k == null || !k.kier) continue; if (prz == 0 && k.ch == "kier") KT[x][i] = Kat(k, Rot(x0, c.dzF[sd])).Item1; Hq = Nlq(Hq, DlonQ(i, k, KT[x][i]), k.w); }
                    var qp = Kopia(QQ[i]); IkMin(c, qp, HH[i], a0, a1, J, CelR(i, Hq, Wn).Item1, OA[i]); var pp = c.Poza(qp, HH[i]); var fo = (pp[J] - pp[a1]).Nrm; for (int x = 0; x < nx; x++) { var k = Daj(i, x); if (k != null && k.kier && k.ch == "kier") { var (t, l) = Kat(k, fo); K0[x][i] = t * l; K1[x][i] = l; } }
                }
                for (int x = 0; x < nx; x++) { var A = Glp(K0[x], 6, petla); var B = Glp(K1[x], 6, petla); KT[x] = Kazdy(n, i => B[i] > 1e-5 ? A[i] / B[i] : 0); }
            }
            // ułożenie dłoni ciągłe w czasie, bez przeskoku na drugą stronę
            var jestY = new bool[n]; var YX = new Ob[n]; var YY = new Ob[n]; var YW = new double[n]; { bool mp = false; Ob pr = Ob.Nic; for (int i = 0; i < n; i++) { double su = 0, all = 0; var L_ = new List<(Ob, double)>(); for (int x = 0; x < nx; x++) { var k = Daj(i, x); if (k == null) continue; all += k.w; if (k.kier) { L_.Add((DlonQ(i, k, KT[x][i]), k.w)); su += k.w; } } if (L_.Count == 0) { mp = false; continue; } Ob rf = pr; if (!mp) { rf = L_[0].Item1; double nw = L_[0].Item2; for (int e = 1; e < L_.Count; e++) if (L_[e].Item2 > nw) { nw = L_[e].Item2; rf = L_[e].Item1; } } double yx = 0, yy = 0, yz = 0, yw = 0; foreach (var (q, w_) in L_) { double z = (Do(q, rf) < 0 ? -1 : 1) * w_; yx += z * q.x; yy += z * q.y; yz += z * q.z; yw += z * q.w; } pr = YY[i] = Dziel(yx, yy, yz, yw); mp = true; jestY[i] = true; YW[i] = su / Math.Max(1, all); } }
            for (int i = 0; i < n;) { if (!jestY[i]) { i++; continue; } int e = i; while (e + 1 < n && jestY[e + 1]) e++; double bst = -1, zn = 1; for (int j = i; j <= e; j++) { var x0 = QQ[j][J]; if (j > i && Do(x0, YX[j - 1]) < 0) x0 = x0.Minus; YX[j] = x0; double d = Do(x0, YY[j]), wg = Math.Abs(d) + .3 * (1 - Math.Abs(YW[j] - .5) * 2); if (wg > bst) { bst = wg; zn = d < 0 ? -1 : 1; } } if (zn < 0) for (int j = i; j <= e; j++) YY[j] = YY[j].Minus; i = e + 1; }
            Ob Zlacz(Ob A, Ob B, double w) { double t = Math.Acos(Cl(Do(A, B), -1, 1)), s = Math.Sin(t), p, q; if (s < 1e-3) { p = 1 - w; q = w; } else { p = Math.Sin((1 - w) * t) / s; q = Math.Sin(w * t) / s; } return Dziel(A.x * p + B.x * q, A.y * p + B.y * q, A.z * p + B.z * q, A.w * p + B.w * q); }
            var HQ = new Ob[n]; var mH = new bool[n]; var TW = new double[n]; var dd = new W3(sd == 1 ? -1 : 1, 0, 0); for (int i = 0; i < n; i++)
            {
                var Wn = c.Poza(QQ[i], HH[i])[J]; var Hq = jestY[i] ? Zlacz(YX[i], YY[i], YW[i]) : QQ[i][J]; var (T_, sw) = CelR(i, Hq, Wn); if (sw <= 0) continue; double e = IkMin(c, QQ[i], HH[i], a0, a1, J, T_, OA[i]); if (sw > .98) bR = Math.Max(bR, e);
                // skręt dłoni oddany w połowie przedramieniu
                var Dh = c.D[J]; double t0 = Skret(Mul(st[i].q[a1].Inv, Mul(st[i].q[J], Dh)), dd), t1 = Skret(Mul(QQ[i][a1].Inv, Mul(Hq, Dh)), dd) - t0; t1 -= PI2 * Zaokr(t1 / PI2); HQ[i] = Hq; mH[i] = true; TW[i] = t1;
            }
            for (int i = 1; i < n; i++) if (mH[i] && mH[i - 1]) TW[i] -= PI2 * Zaokr((TW[i] - TW[i - 1]) / PI2); for (int i = 0; i < n;) { if (!mH[i]) { i++; continue; } int e = i; while (e + 1 < n && mH[e + 1]) e++; double sr = 0; for (int j = i; j <= e; j++) sr += TW[j]; sr /= e - i + 1; double k0 = PI2 * Zaokr(sr / PI2); for (int j = i; j <= e; j++) TW[j] -= k0; i = e + 1; }
            for (int i = 0; i < n; i++) { if (!mH[i]) continue; var q = QQ[i]; q[a1] = Mul(q[a1], OsR(dd, Cl(TW[i], -2.6, 2.6) * .5)); var dq = Mul(HQ[i], q[J].Inv); Obr(q, J, dq); for (int j = b0; j < b0 + 15; j++) Obr(q, j, dq); for (int x = 0; x < nx; x++) { var k = Daj(i, x); if (k != null && k.ch != null) Palce(c, q, sd, k.w, k.ch); } }
        }
        return new Wynik { n = n, petla = petla, q = QQ, h = HH, brakReki = bR * m, brakStopy = bS * m };
    }

    // ==================== miejsca w aucie, w jednostkach postaci ====================
    sealed class Geo
    {
        public readonly Czlowiek c; public readonly Auto V; public readonly double u, b, ak, roK, grK, grW, cz, kt;
        public Geo(Czlowiek c, Auto V) { this.c = c; this.V = V; u = c.u; b = c.biodraY; ak = c.stopaY; roK = V.zawX - V.klamka.x; grK = V.klamka.z - V.zawZ; grW = V.wew_z - V.zawZ - .055; cz = c.mxY - c.spocz[5].y; kt = V.kierT * Math.PI / 180; }
        public W3 Na(double a, double ro, double y, double gr) { if (!V.Pion) return V.Obr(a, new W3(V.zawX - ro, y, V.zawZ + gr)) * u; double k = a * Math.PI / 180; return new W3(V.zawX - ro * Math.Cos(k) - gr * Math.Sin(k), y, V.zawZ - ro * Math.Sin(k) + gr * Math.Cos(k)) * u; }
        public W3 Rim(double g) { double a = g * Math.PI / 180; return new W3(V.kierC.x + V.kierR * Math.Cos(a) * Math.Sin(kt), V.kierC.y + V.kierR * Math.Cos(a) * Math.Cos(kt), V.kierC.z + V.kierR * Math.Sin(a)) * u; }
        public void Trz(double g, out W3 F, out W3 N) { double a = g * Math.PI / 180, co = Math.Cos(.42), si = Math.Sin(.42); var R = new W3(-Math.Cos(a) * Math.Sin(kt), -Math.Cos(a) * Math.Cos(kt), -Math.Sin(a)); var W = new W3(Math.Cos(kt), -Math.Sin(kt), 0); F = (W * co + R * si).Nrm; N = (R * co + W * -si).Nrm; }
        public Chwyt Kier(double g, double w) { Trz(g, out var F, out var N); return new Chwyt { p = Rim(g), F = F, N = N, w = w, ch = "kier", kier = true }; }
        public W3 Dlo(Ob[] q, W3[] P, int s) => P[s == 1 ? PH : LH] + Rot(q[s == 1 ? PH : LH], c.dzF[s]) * (c.dzD[s] * .9);
        double Grunt(double z) { z /= u; double zP = V.klamka.z; return z < zP - .03 ? 0 : z < zP + .06 ? Mi(0, V.prog, (z - zP + .03) / .09) : z < zP + .27 ? V.prog : Mi(V.prog, V.podl, Cl((z - zP - .27) / .07, 0, 1)); }
        // wysokość stopy nad progiem i podłogą auta
        public W3[] Stopa(W3[] X0, Func<int, double> wn)
        {
            int n = X0.Length; var X = Kazdy(n, i => { var p = X0[i]; double z0 = (V.wew_z + .085) * u, w = wn(i); return p.z < z0 && w > 0 ? new W3(p.x, p.y, Mi(p.z, z0, w)) : p; }); var nd = Kazdy(n, i => { double g = Grunt(X[i].z); return g > 0 ? g * u + ak + (g >= V.prog - .001 && V.prog > V.podl ? .035 * u : 0) : -1e3; }); var hi = Kazdy(n, i => Math.Max(nd[i], ak)); var gg = Gl(Obw(hi, 5), 5); var k = Gl(Kazdy(n, i => nd[i] > 0 ? 1.0 : 0), 5);
            return Kazdy(n, i => new W3(X[i].x, Math.Max(Math.Max(X[i].y, k[i] > .001 ? Mi(ak, gg[i], Math.Min(1, k[i] * 1.6)) : X[i].y), nd[i]), X[i].z));
        }
        // wysoki człowiek: fotel w dół do 6 cm, reszta oparcie, a potem fotel do przodu, aż ręce sięgną kierownicy
        public void Fotel(Ob[][] qs, double ds0, bool pas, out W3 fo, out double ds)
        {
            var f0 = V.fotel * u; double dy = 0, a = 0; ds = ds0; var ax = new W3(0, 0, 1); double Wy(Ob[] q, double a_) { var P = c.Poza(q, new W3()); return Rot(OsR(ax, a_), P[5] + Rot(q[5], new W3(0, 1, 0)) * cz - P[0]).y; } double Naj(double a_) { double x = -1e9; foreach (var q in qs) x = Math.Max(x, Wy(q, a_)); return x; }
            double e = f0.y + Naj(0) - (V.sufit - .006) * u; if (e > 0) { dy = Math.Min(e, .06 * u); while (a < .6 && f0.y - dy + Naj(a) > (V.sufit - .006) * u) a += .01; }
            if (!pas) for (int k = 0; k < 30; k++) { double br = 0; foreach (var q0 in qs) { var q = Kopia(q0); if (a > 0) for (int j = 0; j < NK; j++) Obr(q, j, OsR(ax, a)); var P = c.Poza(q, new W3((f0.x + ds) / b, (f0.y - dy) / b - 1, f0.z / b)); for (int w = 0; w < 2; w++) { int A = w == 1 ? 15 : 7; double l = ((P[A + 1] - P[A]).Dl + (P[A + 2] - P[A + 1]).Dl) * .985 + c.dzD[w] * .62; br = Math.Max(br, (Rim(w == 1 ? 78 : -78) - P[A]).Dl - l); } } if (br <= 0 || ds >= .34 * u) break; ds += Math.Max(.004 * u, br * .8); }
            fo = new W3(f0.x, f0.y - dy, f0.z);
        }
        // siedzi pod dachem: o ile całe ciało musi się odchylić, żeby głowa się zmieściła
        public double DachStale(Ob[][] Q, W3[] H) { var ax = new W3(0, 0, 1); double mx = 0; for (int i = 0; i < Q.Length; i++) { var P = c.Poza(Q[i], H[i]); var t = P[5] + Rot(Q[i][5], new W3(0, 1, 0)) * cz; var d = t - P[0]; double z = t.z / u, lim = (z < V.dachZ - .16 ? 9 : z < V.dachZ + .06 ? V.dachY : V.sufit - .005) * u, a = 0; while (a < .7 && P[0].y + Rot(OsR(ax, a), d).y > lim) a += .01; mx = Math.Max(mx, a); } return mx; }
    }

    // ---------- próbki ciała do sprawdzania, czy nie wchodzi w auto ----------
    static readonly string[] CN = { "glowa", "szyja", "brzuch", "klatka", "barki", "ramL", "przL", "ramP", "przP", "udoL", "lydL", "udoP", "lydP" }; static readonly int[] CA = { 5, 4, 0, 2, 7, 7, 8, 15, 16, 10, 11, 18, 19 }, CB = { 5, 5, 2, 4, 15, 8, 9, 16, 17, 11, 12, 19, 20 };
    struct Pr { public double x, y, z, r, w, kL, kP; public bool tul; public int cz; }
    static Pr[] Probki(Czlowiek c, Ob[] q, W3 H)
    {
        double m = c.m; var P = c.Poza(q, H); var o = new List<Pr>(42); { var g = P[5] + Rot(q[5], c.srGlowy); o.Add(new Pr { x = g.x * m, y = g.y * m, z = g.z * m, r = c.gr[0], w = 2, tul = true, cz = 0 }); }
        for (int s = 1; s < 13; s++) { var A = P[CA[s]]; var B = P[CB[s]]; int no = s == 9 || s == 10 ? 1 : s == 11 || s == 12 ? 2 : 0, k = s == 4 ? 4 : 3; bool ly = s == 10 || s == 12; for (int i = 0; i < k; i++) { double t = s == 4 ? .12 + .76 * i / (k - 1) : (i + .5) / k; var p = Mi(A, B, t); double ss = no > 0 ? (ly ? .5 + t * .5 : t * .5) : 0; if (ly && t > .8) continue; o.Add(new Pr { x = p.x * m, y = p.y * m, z = p.z * m, r = c.gr[s], w = no > 0 ? .35 : s == 5 || s == 6 || s == 8 ? .5 : 1, kL = no == 1 ? ss : 0, kP = no == 2 ? ss : 0, tul = no == 0, cz = s }); } }
        return o.ToArray();
    }
    struct P2 { public double a, b; public P2(double x, double y) { a = x; b = y; } }
    // najtańsza droga po siatce: kara za wejście w karoserię, za odejście od nagrania i za szarpnięcie
    static P2[] Droga(int n, double[] kx, double[] ky, Func<int, double, double, double> kara, int sA, int sB, int kA, int kB, Func<int, double> wv, int R, out double koszt)
    {
        int A = kx.Length, B = ky.Length, N = A * B; var skad = new int[n][]; var c = new double[N]; for (int a = 0; a < A; a++) for (int b = 0; b < B; b++) c[a * B + b] = (sA >= 0 ? (a == sA && b == sB ? 0 : 1e9) : 0) + kara(0, kx[a], ky[b]); double dx = kx[1] - kx[0], dy = ky[1] - ky[0];
        for (int i = 1; i < n; i++) { double wi = wv(i); var d = new double[N]; var f = new int[N]; for (int a = 0; a < A; a++) for (int b = 0; b < B; b++) { double naj = 1e12; int g = 0; for (int p = -R; p <= R; p++) { int a1 = a + p; if (a1 < 0 || a1 >= A) continue; for (int v = -R; v <= R; v++) { int b1 = b + v; if (b1 < 0 || b1 >= B) continue; double x = c[a1 * B + b1] + wi * (p * p * dx * dx + v * v * dy * dy); if (x < naj) { naj = x; g = a1 * B + b1; } } } if (naj < 1e8) naj += kara(i, kx[a], ky[b]); d[a * B + b] = naj; f[a * B + b] = g; } skad[i] = f; c = d; }
        int k = 0; if (kA >= 0) k = kA * B + kB; else for (int i = 1; i < N; i++) if (c[i] < c[k]) k = i; koszt = c[k]; var o = new P2[n]; for (int i = n - 1; i >= 0; i--) { o[i] = new P2(kx[k / B], ky[k % B]); if (i > 0) k = skad[i][k]; } return o;
    }
    static double[] Os(double a, double b, double d) { int n = Math.Max(2, (int)Math.Ceiling((b - a) / d) + 1); return Kazdy(n, i => a + (b - a) * i / (n - 1)); } static int Bl(double[] K, double x) { int g = 0; for (int i = 0; i < K.Length; i++) if (Math.Abs(K[i] - x) < Math.Abs(K[g] - x)) g = i; return g; }

    sealed class Klatka { public Ob[] q; public W3 H; }
    sealed class OpcjeDrogi { public bool start; public double wr = 30; public Func<int, double> stoi; public Func<int, double, double, double> noga; }
    // droga całego ciała obok drzwi, w metrach
    static P2[] Policz(Czlowiek c, Auto V, Klatka[] F, double[] al, Func<int, P2> stL, Func<int, P2> stP, Func<int, P2> baza, int i0, int i1, Func<int, double, double, double> reka, OpcjeDrogi o, out double koszt)
    {
        const int kr = 2; int n = F.Length; var kl = new List<int>(); for (int i = i0; i <= i1; i += kr) kl.Add(i); if (kl[kl.Count - 1] != i1) kl.Add(i1); var A = baza(i0); var C = baza(i1); int nk = kl.Count; var bz = Kazdy(nk, k => baza(kl[k])); double x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9; foreach (var b in bz) { x0 = Math.Min(x0, b.a); x1 = Math.Max(x1, b.a); z0 = Math.Min(z0, b.b); z1 = Math.Max(z1, b.b); }
        var kx = Os(x0 - .33, x1 + .24, .03); var kz = Os(z0 - .36, z1 + .12, .03); var pr = Kazdy(nk, k => Probki(c, F[kl[k]].q, F[kl[k]].H)); var cs = Kazdy(nk, k => Math.Cos(al[kl[k]] * RD)); var sn = Kazdy(nk, k => Math.Sin(al[kl[k]] * RD)); var sL = Kazdy(nk, k => stL(kl[k])); var sP = Kazdy(nk, k => stP(kl[k]));
        double Kara(int k, double x, double z)
        {
            double s = 0; var L = sL[k]; var P = sP[k]; double co = cs[k], si = sn[k]; foreach (var p in pr[k]) { double kk = 1 - p.kL - p.kP, X = p.x + x * kk + L.a * p.kL + P.a * p.kP, Z = p.z + z * kk + L.b * p.kL + P.b * p.kP, e = p.r + .01 - V.Kab(X, p.y, Z); if (e > 0) s += e * e * p.w; if (p.cz == 6) continue; e = p.r + .025 - V.Drzwi(X, p.y, Z, co, si); if (e > 0) s += e * e * p.w; }
            var b = bz[k]; double w = 400 * s, d = (x - b.a) * (x - b.a) + (z - b.b) * (z - b.b); w += d * .9; double r = reka(kl[k], x, z); if (r > 0) w += r * r * o.wr; if (o.noga != null) { r = o.noga(kl[k], x, z); if (r > 0) w += r * r * 250; } return w;
        }
        var D = Droga(nk, kx, kz, Kara, o.start ? Bl(kx, A.a) : -1, o.start ? Bl(kz, A.b) : -1, o.start ? -1 : Bl(kx, C.a), o.start ? -1 : Bl(kz, C.b), i => 260 * (o.stoi == null ? 1 : o.stoi(kl[i])), 1, out koszt);
        var off = Kazdy(n, i => { if (i <= i0) return o.start ? A : D[0]; if (i >= i1) return o.start ? D[nk - 1] : C; int k = Math.Min(nk - 2, (i - i0) / kr); double t = (i - kl[k]) / (double)(kl[k + 1] - kl[k]); return new P2(Mi(D[k].a, D[k + 1].a, t), Mi(D[k].b, D[k + 1].b, t)); });
        var ox = Gauss(Kazdy(n, i => off[i].a), 9, 18); var oz = Gauss(Kazdy(n, i => off[i].b), 9, 18); return Kazdy(n, i => { double k = o.start ? S(i0 - 1, i0 + 8, i) : 1 - S(i1 - 8, i1 + 1, i); return new P2(Mi(off[i].a, ox[i], k), Mi(off[i].b, oz[i], k)); });
    }
    // przechył całego ciała wokół bioder, żeby głowa i barki minęły dach, słupek i ramę drzwi
    static P2[] Przechyl(Czlowiek c, Auto V, Klatka[] F, double[] al, P2[] off, int i0, int i1, bool start, bool koniec)
    {
        int n = F.Length; var kl = new List<int>(); for (int i = i0; i <= i1; i += 2) kl.Add(i); int nk = kl.Count; var kat = Os(-.60, .60, .06); double b = c.biodraY, m = c.m; var pr = Kazdy(nk, k => { var l = new List<Pr>(); foreach (var p in Probki(c, F[kl[k]].q, F[kl[k]].H)) if (p.tul && p.cz != 6) l.Add(p); return l.ToArray(); }); var hp = Kazdy(nk, k => { var h = F[kl[k]].H; return new W3(h.x * b * m, (h.y + 1) * b * m, h.z * b * m); });
        double Kara(int k, double a, double bb) { int i = kl[k]; var h = hp[k]; double t = Math.Sqrt(a * a + bb * bb), co = Math.Cos(al[i] * RD), si = Math.Sin(al[i] * RD), w = 0; bool obr = t > 1e-4; var R = obr ? OsR(new W3(bb / t, 0, -a / t), t) : Ob.Nic; foreach (var p in pr[k]) { var d = new W3(p.x - h.x, p.y - h.y, p.z - h.z); if (obr) d = Rot(R, d); double X = h.x + d.x + off[i].a, Y = h.y + d.y, Z = h.z + d.z + off[i].b, e = p.r - V.Kab(X, Y, Z); if (e > 0) w += e * e * p.w; e = p.r - V.Drzwi(X, Y, Z, co, si); if (e > 0) w += e * e * p.w; } return 400 * w + t * t * .35; }
        int o = Bl(kat, 0); var D = Droga(nk, kat, kat, Kara, start ? -1 : o, start ? -1 : o, koniec ? -1 : o, koniec ? -1 : o, _ => 6, 2, out _); var w1 = Kazdy(n, i => { if (i <= i0) return D[0]; if (i >= kl[nk - 1]) return D[nk - 1]; int k = Math.Min(nk - 2, (i - i0) / 2); double t = (i - kl[k]) / 2.0; return new P2(Mi(D[k].a, D[k + 1].a, t), Mi(D[k].b, D[k + 1].b, t)); }); var X1 = Gauss(Kazdy(n, i => w1[i].a), 9, 18); var Z1 = Gauss(Kazdy(n, i => w1[i].b), 9, 18); return Kazdy(n, i => new P2(X1[i], Z1[i]));
    }
    // najwięksi siadają na chwilę głębiej w fotel, aż głowa minie dach (najwyżej 10 cm)
    static double[] Nizej(Czlowiek c, Auto V, Ob[][] Q, W3[] H, int i0, int i1) { var o = new double[Q.Length]; for (int i = i0; i <= i1; i++) { var pr = Probki(c, Q[i], H[i]); double d = 0; for (; d < .10; d += .01) { bool ok = true; foreach (var p in pr) if (p.cz <= 1 && p.r * .96 - V.Kab(p.x, p.y - d, p.z) > 0) { ok = false; break; } if (ok) break; } o[i] = d < .10 ? d : .10; } return Gl(Obw(o, 5), 6); }
    static Ob[] Nachyl(Ob[] q, P2 l) { double t = Math.Sqrt(l.a * l.a + l.b * l.b); if (t < .002) return q; var R = OsR(new W3(l.b / t, 0, -l.a / t), t); var p = Kopia(q); for (int j = 0; j < NK; j++) if (j != 12 && j != 13 && j != 20 && j != 21) Obr(p, j, R); return p; }
    // kiedy stopa stoi, mówi samo nagranie: poduszka stopy się nie przesuwa
    static List<int[]> Fazy(Czlowiek c, Ob[][] Q, W3[] H, int w, double f, int od, int ko)
    {
        int j = w == 1 ? 21 : 13, n = Q.Length; var C = Kazdy(n, i => c.Poza(Q[i], H[i])[j] * c.m); var st = new bool[n + 2]; for (int i = 0; i < n; i++) { int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1); double dx = C[b].x - C[a].x, dz = C[b].z - C[a].z; st[i] = i >= od && i <= ko && Math.Sqrt(dx * dx + dz * dz) / (b - a) * f < .24; } for (int i = od + 1; i < ko; i++) if (!st[i] && st[i - 1] && (st[i + 1] || st[i + 2])) st[i] = true;
        var o = new List<int[]>(); int s = -1; for (int i = od; i <= ko + 1; i++) { if (st[i] && s < 0) s = i; if (!st[i] && s >= 0) { if (i - s >= 4 || i - 1 >= n - 1) o.Add(new[] { s, i - 1 }); s = -1; } } return o;
    }
    static W3[] NaZiemi(W3[] X, W3[] Y, List<int[]> F) => Kazdy(X.Length, i => { double w = 0; foreach (var f in F) w = Math.Max(w, i < f[0] ? S(f[0] - 5, f[0], i) : i > f[1] ? 1 - S(f[1], f[1] + 5, i) : 1); return w > 0 ? X[i] * w + Y[i] * (1 - w) : Y[i]; });
    // stojąca stopa: poduszka w jednym miejscu, na ziemi, nigdy pod autem
    static W3[] Zamek(Czlowiek c, Ob[][] Q, W3[] X, int w, List<int[]> F, double zm)
    {
        if (F.Count == 0) return X; int a = w == 1 ? 20 : 12; var D = c.spocz[a + 1] - c.spocz[a]; double by = c.stopaY + D.y; W3 B(int i) => X[i] + Rot(Q[i][a], D); var K = new List<P2>(); foreach (var f in F) { var vx = new List<double>(); var vz = new List<double>(); double zk = 0; for (int i = f[0]; i <= f[1]; i++) { var b = B(i); vx.Add(b.x); vz.Add(b.z); zk = Math.Max(zk, -Rot(Q[i][a], D).z); } vx.Sort(); vz.Sort(); K.Add(new P2(vx[vx.Count >> 1], Math.Min(vz[vz.Count >> 1], zm - zk))); }
        W3 De(int k, int i) { var b = B(i); return new W3(K[k].a - b.x, by - b.y, K[k].b - b.z); } int nf = F.Count; return Kazdy(X.Length, i => { for (int k = 0; k < nf; k++) { if (i >= F[k][0] && i <= F[k][1]) return X[i] + De(k, i); if (i < F[k][0]) { var e = De(k, F[k][0]); if (k > 0) return X[i] + Mi(De(k - 1, F[k - 1][1]), e, S(F[k - 1][1], F[k][0], i)); return X[i] + e * S(F[k][0] - 10, F[k][0], i); } } return X[i] + De(nf - 1, F[nf - 1][1]) * (1 - S(F[nf - 1][1], F[nf - 1][1] + 10, i)); });
    }
    // miejsce na drzwiach, w którym kładzie się dłoń: jak najbliżej tego z nagrania, ale tam, gdzie ręka naprawdę sięga
    sealed class Ps { public W3 d0, d1, b; }
    static W3[] Miejsce(Geo G, Ps[] PP, double[] al, double hi, bool zew)
    {
        var V = G.V; double u = G.u, rk = G.c.Ramie, Lm = V.zawX - V.klamka.x + (zew ? .02 : .06); double Gr(double L, double y) => V.Boczek(L, y, zew) + (zew ? .012 : -.012); int n = PP.Length; var RA = new double[n]; var RB = new double[n]; double wd = V.DoGory ? .495 : .33;
        for (int i = 0; i < n; i++) { double a = al[i], k = a * RD, dx = -(PP[i].d0.x / u - V.zawX), dz = -(PP[i].d0.z / u - V.zawZ), L0 = Cl(dx * Math.Cos(k) + dz * Math.Sin(k), .28, Lm), y0 = Cl(PP[i].d0.y / u, hi - wd, hi), naj = 1e9; if (!V.Pion) { var P_ = V.Obr(-a, PP[i].d0 * (1 / u)); L0 = Cl(V.zawX - P_.x, .28, Lm); y0 = Cl(P_.y, hi - wd, hi); } RA[i] = L0; RB[i] = y0; for (double L = .28; L <= Lm + .001; L += .04) for (double y = hi - wd; y <= hi + .001; y += .055) { double e = Math.Max(0, (G.Na(a, L, y, Gr(L, y)) - PP[i].b).Dl - rk * .985) / u, w = (L - L0) * (L - L0) * .6 + (y - y0) * (y - y0) + e * e * 60; if (w < naj) { naj = w; RA[i] = L; RB[i] = y; } } }
        var A = Gl(RA, 7); var C = Gl(RB, 7); return Kazdy(n, i => G.Na(al[i], A[i], C[i], Gr(A[i], C[i])));
    }
    static void Plasko(Czlowiek c, Auto V, Ob[] q, double a, bool zew, out W3 F, out W3 N) { double k = a * RD; var nd = V.Pion ? new W3(-Math.Sin(k), 0, Math.Cos(k)) : V.Wek(a, new W3(0, 0, 1)); var zk = V.Pion ? new W3(Math.Cos(k), 0, Math.Sin(k)) : V.Wek(a, new W3(1, 0, 0)); if (zew) nd = -nd; var f = Rot(q[LH], c.dzF[0]); var F0 = f + nd * -Il(f, nd) + new W3(zk.x * .45, zk.y * .45 + .22, zk.z * .45); F = (F0.Nrm + nd * .10).Nrm; N = -nd; }
    // gdy drzwi są za daleko, dłoń je puszcza, a nie ciągnie całe ciało
    static double[] Luz(double[] e, double u) { int n = e.Length; return Gl(Kazdy(n, i => { double x = -9; for (int k = -6; k <= 6; k++) x = Math.Max(x, e[ClI(i + k, 0, n - 1)]); return 1 - S(0, .05 * u, x); }), 5); }
    // prawa dłoń przytrzymuje się przedniej krawędzi słupka za drzwiami
    static Chwyt[] Slupek(Geo G, Ps[] PP, Func<int, double> wg)
    {
        var V = G.V; double m = G.c.m, u = G.u, zz = V.zawZ; return Kazdy(PP.Length, i => { var d = PP[i].d1; var nic = new Chwyt { w = 0, p = d, od = d }; double w = wg(i); if (w <= 0) return nic; var p = d * m; double xp = double.NaN; for (double X = V.klamka.x + .14; X > V.klamka.x - .45; X -= .01) { double mn = 9; for (double z = zz - .02; z <= zz + .22; z += .03) mn = Math.Min(mn, V.Kab(X, p.y, z)); if (mn < .022) { xp = X; break; } } if (double.IsNaN(xp)) return nic; double e = xp + .045 - p.x; if (e <= 0 || p.z < zz - .10) return nic; return new Chwyt { p = new W3((p.x + e) * u, d.y, Math.Min(p.z, zz + .10) * u), od = d, w = w, ch = "rama" }; });
    }
    // czas: pliki nagrań są zwolnione o jedną czwartą, a w środku człowiek chwilę czeka. Tu wraca prawdziwe tempo
    static Wynik Tempo(Wynik r, double[] drzwi, double kon, double[][] odc)
    {
        const double d = .02; var ta = new List<double> { 0 }; var sa = new List<double> { 0 }; double t = 0; int nr = 0; for (double s = 0; s < kon; s += d) { double v = 1.25; foreach (var o in odc) v *= 1 + (o[2] - 1) * S(o[0], o[0] + .25, s) * (1 - S(o[1] - .25, o[1], s)); t += d / v; nr++; ta.Add(t); sa.Add(Math.Min(kon, nr * d)); }
        int n = (int)Zaokr(t * 30) + 1; var R = new Wynik { nazwa = r.nazwa, n = n, q = new Ob[n][], h = new W3[n], drzwi = new double[n], kierownica = new double[n], brakReki = r.brakReki, brakStopy = r.brakStopy, koszt = r.koszt, katDrzwi = r.katDrzwi }; int p = 1;
        for (int i = 0; i < n; i++) { double tt = i / 30.0, s = sa[sa.Count - 1]; while (p < ta.Count - 1 && tt > ta[p]) p++; if (tt <= ta[p]) s = Mi(sa[p - 1], sa[p], (tt - ta[p - 1]) / (ta[p] - ta[p - 1])); double x = Cl(s * 30, 0, r.n - 1); int a = Math.Min(r.n - 2, (int)Math.Floor(x)); double u = x - a; R.q[i] = new Ob[NK]; for (int j = 0; j < NK; j++) { var A = r.q[a][j]; var B = r.q[a + 1][j]; double z = Do(A, B) < 0 ? -u : u; R.q[i][j] = Dziel(A.x * (1 - u) + B.x * z, A.y * (1 - u) + B.y * z, A.z * (1 - u) + B.z * z, A.w * (1 - u) + B.w * z); } R.h[i] = r.h[a] * (1 - u) + r.h[a + 1] * u; R.drzwi[i] = drzwi[a] * (1 - u) + drzwi[a + 1] * u; }
        return R;
    }
    // koniec jednego ruchu to dokładnie pierwsza klatka następnego
    static Wynik Dociag(Wynik r, Wynik w, bool konc) { int n = r.n, K = Math.Min(n - 1, (int)Zaokr(r.fps * .55)); for (int k = 0; k <= K; k++) { int i = konc ? n - 1 - k : k; double x = 1 - k / (double)K, g = x * x * (3 - 2 * x); for (int j = 0; j < NK; j++) { var a = r.q[i][j]; var b = w.q[0][j]; double z = Do(a, b) < 0 ? -g : g; r.q[i][j] = Dziel(a.x * (1 - g) + b.x * z, a.y * (1 - g) + b.y * z, a.z * (1 - g) + b.z * z, a.w * (1 - g) + b.w * z); } r.h[i] += (w.h[0] - r.h[i]) * g; } return r; }

    // ==================== JAZDA ====================
    static Wynik Jedzie0(Czlowiek c, Auto V, bool pas, double[] ng, bool probka)
    {
        var N = pas ? c.pasazer : c.kierowca; int[] ix = probka ? new[] { 15, 51, 87, 123, 159, 195 } : Kazdy(N.n, i => i); int n = ix.Length; var G = new Geo(c, V); double u = c.u, b = c.biodraY; var f0 = V.fotel * u; W3 Sr(W3[] v) { var s = new W3(); foreach (int i in ix) s += v[i] * (1.0 / n); return s; } var sr = Sr(N.H); var jL = Sr(N.L); var jR = Sr(N.R); var jdL = Sr(N.dL); var jdP = Sr(N.dP);
        var qf = Kazdy(5, k => N.Q[ix[(int)Zaokr(k * .2 * (n - 1))]]); G.Fotel(qf, pas ? 0 : Cl((G.Rim(-78).x + G.Rim(78).x) / 2 - ((jdL.x + jdP.x) / 2 - sr.x) - f0.x, 0, .17 * u), pas, out var fo, out double ds); var O = new W3(fo.x + ds - sr.x, fo.y - sr.y, fo.z - sr.z); double nx = V.noga * u + fo.x - (jL.x + jR.x) / 2 - O.x;
        var fi = new double[n]; if (!pas) { var kd = Kazdy(n, i => Math.Atan2(N.dP[ix[i]].y - N.dL[ix[i]].y, N.dP[ix[i]].z - N.dL[ix[i]].z) / RD); double ks = 0; foreach (var x in kd) ks += x; ks /= n; fi = Gl(Kazdy(n, i => -(kd[i] - ks) * 1.6), 3); fi[n - 1] = fi[0]; }
        var Hi = Kazdy(n, i => N.H[ix[i]] + O); var hh = Kazdy(n, i => new W3(Hi[i].x / b, Hi[i].y / b - 1, Hi[i].z / b)); var Qi = Kazdy(n, i => Kopia(N.Q[ix[i]])); double a = G.DachStale(Qi, hh); if (a >= .002) { var R = OsR(new W3(0, 0, 1), a); for (int i = 0; i < n; i++) for (int j = 0; j < NK; j++) Obr(Qi[i], j, R); }
        var L = G.Stopa(Kazdy(n, i => N.L[ix[i]] + new W3(O.x + nx + ng[0] * u, O.y, O.z + ng[1] * u)), _ => 1); var P = G.Stopa(Kazdy(n, i => N.R[ix[i]] + new W3(O.x + nx + ng[2] * u, O.y, O.z + ng[3] * u)), _ => 1);
        var X = Kazdy(n, i => new Stan { q = Qi[i], h = Hi[i], L = new Cel { p = L[i] }, R = new Cel { p = P[i] }, rl = new[] { pas ? new Chwyt { w = 0, p = N.dL[ix[i]], od = N.dL[ix[i]] } : G.Kier(-78 + fi[i], 1) }, rp = new[] { pas ? new Chwyt { w = 0, p = N.dP[ix[i]], od = N.dP[ix[i]] } : G.Kier(78 + fi[i], 1) } }); var r = Wierny(c, X, true, false); r.nazwa = "jedzie"; r.kierownica = fi; r.drzwi = new double[n]; return r;
    }
    static Wynik JedzieL(Czlowiek c, Auto V, bool pas)
    {
        V.Gotuj(); string kl = V.nazwa + (pas ? "P" : ""); double[] no; lock (c.nogi) c.nogi.TryGetValue(kl, out no); if (no == null)
        {
            no = new double[4]; for (int w = 0; w < 2; w++) { double naj = 1e9, ga = 0, gb = 0; foreach (double dx in new[] { -.10, -.05, 0, .05, .10, .15, .20 }) foreach (double dz in new[] { -.07, 0, .07 }) { var x = (double[])no.Clone(); x[w * 2] = dx; x[w * 2 + 1] = dz; var r = Jedzie0(c, V, pas, x, true); double s = 0; for (int i = 0; i < r.n; i++) foreach (var p in Probki(c, r.q[i], r.h[i])) { if (w == 0 ? p.cz != 9 && p.cz != 10 : p.cz != 11 && p.cz != 12) continue; double e = p.r - .005 - V.Kab(p.x, p.y, p.z); if (e > 0) s += e * e; } double k = 1000 * s + (dx * dx + dz * dz) * 1.2 + r.brakStopy * 6; if (k < naj) { naj = k; ga = dx; gb = dz; } } no[w * 2] = ga; no[w * 2 + 1] = gb; } lock (c.nogi) c.nogi[kl] = no;
        }
        return Jedzie0(c, V, pas, no, false);
    }

    // ==================== WSIADA ====================
    static Wynik WsiadaL(Czlowiek c, Auto V, bool pas, Wynik jazda)
    {
        V.Gotuj(); bool g_ = V.DoGory; var Q = c.wsiada.Q; var H = c.wsiada.H; int n = c.wsiada.n; const double f = 30; var G = new Geo(c, V); double u = c.u, b = c.biodraY, m = c.m; var f0 = V.fotel * u; int Kl(double s) => ClI((int)Zaokr(s * f), 0, n - 1); double t(int i) => i / f; var P0 = Kazdy(n, i => c.Poza(Q[i], H[i])); var PL = Kazdy(n, i => G.Dlo(Q[i], P0[i], 0)); var ko = P0[n - 1][0]; int nn = (pas ? Kl(5.15) : n - 1) + 1;
        var keL = PL[n - 1]; var keP = G.Dlo(Q[n - 1], P0[n - 1], 1); G.Fotel(new[] { Q[nn - 1] }, pas ? 0 : Cl((G.Rim(-78).x + G.Rim(78).x) / 2 - ((keL.x + keP.x) / 2 - ko.x) - f0.x, 0, .17 * u), pas, out var fo, out double ds); var C = new W3(fo.x + ds - ko.x, fo.y - ko.y, fo.z - ko.z); double Cx = C.x * m, Cz = C.z * m;
        // niska klamka: człowiek pochyla się do niej cały, z bioder
        int ht = Kl(1.27); var hp = V.klamka * u; var h0 = P0[ht][0]; var rk = PL[ht] - h0; var kr = new W3(rk.x, 0, rk.z).Nrm; double brk = 0; while (brk < .62 && h0.y + Rot(OsR(new W3(kr.z, 0, -kr.x), brk), rk).y > hp.y + .05 * u) brk += .01; P2 Sk(int i) { double k = brk * S(.55, 1.2, t(i)) * (1 - (g_ ? S(1.4, 2.1, t(i)) : S(1.75, 2.4, t(i)))); return new P2(kr.x * k, kr.z * k); } var dk = h0 + Rot(OsR(new W3(kr.z, 0, -kr.x), brk), rk); double Ax = (hp.x - dk.x) * m, Az = (hp.z - dk.z) * m;
        var F = Kazdy(nn, i => new Klatka { q = Nachyl(Q[i], Sk(i)), H = new W3(H[i].x, H[i].y + C.y * S(2.8, 3.95, t(i)) / b, H[i].z) }); var PjP = c.Poza(jazda.q[0], jazda.h[0]); var Pj = new[] { PjP[LS], PjP[PS] }; W3 Kst(int i, int w) => P0[i][w == 1 ? PS : LS]; int Lz = Kl(3.0);
        double najK = 1e99, KK = 0; P2[] off = null; double[] al = null; double lr = (c.Kosc(7, 8) + c.Kosc(8, 9)) * m + .05; var bark = Kazdy(nn, i => c.Poza(F[i].q, F[i].H)[7] * m);
        foreach (double K in Katy(V))
        {
            const double Kn = 26; double k_ = K; var al1 = Kazdy(nn, i => { double s = t(i); return s < 1.32 ? 0 : g_ ? (s < 4 ? k_ * S(1.34, 2.6, s) : k_ * (1 - S(4.3, 5.2, s))) : s < 3.2 ? k_ * S(1.34, 2.25, s) : Mi(Mi(k_, Kn, S(3.25, 3.95, s)), 0, S(4.25, 5.0, s)); }); var oL2 = new P2(Mi(Ax, Cx, .3), Mi(Az, Cz, .15)); var oA = new P2(Ax, Az); P2[] of = null; double ks = 0;
            for (int it = 0; it < 2; it++)
            {
                var oA_ = oA; double zL = Kst(Lz, 0).z * m + oL2.b; if (zL > V.klamka.z - .08) oL2.b -= zL - V.klamka.z + .08; var oL = oL2; P2 sL(int i) { double s = t(i), k = S(2.12, 2.60, s), e = S(3.72, 4.15, s); return e > 0 ? new P2(Mi(oL.a, Cx, e), Mi(oL.b, Cz, e)) : new P2(Mi(oA_.a, oL.a, k), Mi(oA_.b, oL.b, k)); } P2 sP(int i) { double k = S(2.52, 3.02, t(i)); return new P2(Mi(oA_.a, Cx, k), Mi(oA_.b, Cz, k)); } P2 Baza(int i) { double k = S(2.9, 3.85, t(i)); return new P2(Mi(Ax, Cx, k), Mi(Az, Cz, k)); }
                double Reka(int i, double x, double z) { double s = t(i); if (s < 1.3 || s > (g_ ? 1.85 : 4.2)) return 0; var B_ = bark[i]; var p = (s < 2.0 ? G.Na(al1[i], G.roK, V.klamka.y, G.grK) : G.Na(al1[i], .72, V.pas - .05, G.grW)) * m; double dx = B_.x + x - p.x, dy = B_.y - p.y, dz = B_.z + z - p.z; return Math.Sqrt(dx * dx + dy * dy + dz * dz) - lr; }
                of = Policz(c, V, F, al1, sL, sP, Baza, Kl(1.3), Kl(4.05), Reka, new OpcjeDrogi(), out ks); oL2 = of[Lz]; oA = of[0];
            }
            if (off == null || ks < najK) { najK = ks; off = of; al = al1; KK = K; }
        }
        var tl = Przechyl(c, V, F, al, off, Kl(2.3), nn - 1, false, true); var Qi = Kazdy(nn, i => Nachyl(F[i].q, tl[i])); var Hi = Kazdy(nn, i => new W3(F[i].H.x + off[i].a / m / b, F[i].H.y, F[i].H.z + off[i].b / m / b)); var niz = Nizej(c, V, Qi, Hi, Kl(2.6), nn - 1); for (int i = 0; i < nn; i++) Hi[i].y -= niz[i] / m / b;
        var Qs = new Ob[nn][]; Array.Copy(Q, Qs, nn); var FZ = Kazdy(2, w => Fazy(c, Qs, H, w, f, 0, w == 1 ? Kl(2.62) : Kl(3.85))); W3[] Lrw(int w, double a, double e) { var X0 = Kazdy(nn, i => Kst(i, w) + new W3(off[i].a * u, 0, off[i].b * u)); X0 = Zamek(c, Qi, X0, w, FZ[w], (V.klamka.z - .085) * u); if (!pas) for (int i = 0; i < nn; i++) { double k = S(a, e, t(i)); if (k > 0) X0[i] = Mi(X0[i], Pj[w], k); } return NaZiemi(X0, G.Stopa(X0, i => w == 1 ? S(2.7, 3.1, t(i)) : S(3.75, 4.15, t(i))), FZ[w]); }
        // kiedy stopa jedzie pod kierownicę: z kilku chwil ta, przy której udo i kolano najmniej zawadzają
        int j0 = Kl(2.9), j1 = Math.Min(nn - 1, Kl(4.9)); double Ile(int w, W3[] Z) { var st = new List<Stan>(); for (int i = j0; i <= j1; i += 2) { var cel = new Cel { p = Z[i] }; st.Add(new Stan { q = Qi[i], h = new W3(Hi[i].x * b, (Hi[i].y + 1) * b, Hi[i].z * b), L = w == 1 ? null : cel, R = w == 1 ? cel : null }); } var r = Wierny(c, st.ToArray(), false, true); double s = 0; for (int k = 0; k < r.n; k++) { int i = j0 + k * 2; double co = Math.Cos(al[i] * RD), si = Math.Sin(al[i] * RD); foreach (var p in Probki(c, r.q[k], r.h[k])) { if (w == 1 ? p.cz != 11 && p.cz != 12 : p.cz != 9 && p.cz != 10) continue; double e = p.r - V.Kab(p.x, p.y, p.z); if (e > 0) s += e * e; e = p.r - V.Drzwi(p.x, p.y, p.z, co, si); if (e > 0) s += e * e; } } return s; }
        var LR = Kazdy(2, w => { var K_ = w == 1 ? new[] { 3.05, 3.55, 3.15, 3.75, 3.35, 4.0, 3.6, 4.3, 3.9, 4.7 } : new[] { 3.80, 4.15, 3.95, 4.35, 4.1, 4.6, 4.4, 5.0 }; if (pas) return Lrw(w, K_[2], K_[3]); W3[] g = null; double nj = 1e9; for (int k = 0; k < K_.Length; k += 2) { var Z = Lrw(w, K_[k], K_[k + 1]); double s = Ile(w, Z); if (s < nj) { nj = s; g = Z; } } return g; });
        var PP = Kazdy(nn, i => { var P = c.Poza(Qi[i], Hi[i]); return new Ps { d0 = G.Dlo(Qi[i], P, 0), d1 = G.Dlo(Qi[i], P, 1), b = P[7] }; }); double L_ = V.zawX - V.klamka.x + .10; var sl = Slupek(G, PP, i => S(2.45, 2.75, t(i)) * (1 - S(3.35, 3.7, t(i)))); // drzwi do góry: dłoń podnosi je, aż ręka się skończy; dalej idą same na siłownikach
        double sR = 2.3; if (g_) for (int i = Kl(1.7); i < nn; i++) if ((G.Na(al[i], G.roK, V.klamka.y, G.grK) - PP[i].b).Dl > c.Ramie - .03 * u) { sR = Math.Min(2.3, t(i)); break; }
        var k1 = Miejsce(G, PP, al, V.pas - .07, false); var pusc = Luz(Kazdy(nn, i => (k1[i] - PP[i].b).Dl - c.Ramie), u);
        var X = Kazdy(nn, i => { double s = t(i), a = al[i]; var d = PP[i].d0; var d1 = PP[i].d1; Plasko(c, V, Qi[i], a, false, out var fF, out var fN); return new Stan { q = Qi[i], h = new W3(Hi[i].x * b, (Hi[i].y + 1) * b, Hi[i].z * b), L = new Cel { p = LR[0][i] }, R = new Cel { p = LR[1][i] }, rl = new[] { new Chwyt { p = G.Na(a, G.roK, V.klamka.y, G.grK), od = d, w = S(.95, 1.25, s) * (1 - (g_ ? S(sR - .05, sR + .2, s) : S(1.62, 1.82, s))), ch = "klamka" }, new Chwyt { p = G.Na(a, L_ + .02, Cl(d.y / u, V.klamka.y, V.pas), (G.grK + G.grW) / 2), od = d, w = g_ ? 0 : S(1.62, 1.82, s) * (1 - S(1.95, 2.2, s)), ch = "rama" }, new Chwyt { p = k1[i], F = fF, N = fN, kier = true, w = (g_ ? S(4.0, 4.32, s) : S(1.95, 2.2, s)) * (pas ? 1 : 1 - S(5.25, 5.7, s)) * (g_ ? 1 : Mi(pusc[i], 1, S(4.0, 4.5, s))), ch = "plask" }, pas ? new Chwyt { w = 0, p = d, od = d } : G.Kier(-78, S(5.25, 5.7, s)) }, rp = new[] { sl[i], pas ? new Chwyt { w = 0, p = d1, od = d1 } : G.Kier(78, S(5.45, 6.0, s)) } }; });
        var w0 = Wierny(c, X, false, false); w0.nazwa = "wsiada"; w0.koszt = najK; w0.katDrzwi = KK; return Tempo(w0, al, t(nn - 1), g_ ? new[] { new[] { 0, .35, 1.4 } } : new[] { new[] { 4.1, 5.15, 1.9 }, new[] { 0, .35, 1.4 } });
    }
    static IEnumerable<double> Katy(Auto V) { if (V.DoGory) { yield return V.kat > 0 ? V.kat : 62; yield return 68; yield return 56; yield break; } double k = V.kat > 0 ? V.kat : 50; yield return k; if (k != 58) yield return 58; if (k != 66) yield return 66; }

    // ==================== WYSIADA ====================
    static Wynik WysiadaL(Czlowiek c, Auto V, bool pas, Wynik jazda)
    {
        V.Gotuj(); bool g_ = V.DoGory; var Q = c.wysiada.Q; var H = c.wysiada.H; int n = c.wysiada.n; const double f = 30; var G = new Geo(c, V); double u = c.u, b = c.biodraY, m = c.m; var f0 = V.fotel * u; int Kl(double s) => ClI((int)Zaokr(s * f), 0, n - 1); double t(int i) => i / f; var P0 = Kazdy(n, i => c.Poza(Q[i], H[i])); var PL = Kazdy(n, i => G.Dlo(Q[i], P0[i], 0)); var p0 = P0[0][0];
        var keP = G.Dlo(Q[0], P0[0], 1); G.Fotel(new[] { Q[0] }, pas ? 0 : Cl((G.Rim(-78).x + G.Rim(78).x) / 2 - ((PL[0].x + keP.x) / 2 - p0.x) - f0.x, 0, .17 * u), pas, out var fo, out double ds); var C = new W3(fo.x + ds - p0.x, fo.y - p0.y, fo.z - p0.z); double Cx = C.x * m, Cz = C.z * m;
        // domykanie: człowiek stoi tak, żeby jego dłoń z nagrania leżała na zamkniętych drzwiach
        int ht = Kl(5.4); double Ax = V.klamka.x + .03 - PL[ht].x * m, Az = V.klamka.z - .01 - PL[ht].z * m; var F = Kazdy(n, i => new Klatka { q = Kopia(Q[i]), H = new W3(H[i].x, H[i].y + C.y * (1 - S(2.3, 3.1, t(i))) / b, H[i].z) }); var PjP = c.Poza(jazda.q[0], jazda.h[0]); var Pj = new[] { PjP[LS], PjP[PS] }; W3 Kst(int i, int w) => P0[i][w == 1 ? PS : LS];
        double lr = c.Ramie * m, nogaD = (c.Kosc(10, 11) + c.Kosc(11, 12)) * m * .985, L_ = V.zawX - V.klamka.x + .10; var FP = Kazdy(n, i => c.Poza(F[i].q, F[i].H)); var bark = Kazdy(n, i => FP[i][7] * m); var bio = Kazdy(n, i => FP[i][10] * m); double najK = 1e99, KK = 0; P2[] off = null; double[] al = null;
        foreach (double K in Katy(V))
        {
            const double K1 = 24; double k_ = K; var al1 = Kazdy(n, i => { double s = t(i); return s < .98 ? 0 : g_ ? (s < 4 ? 30 * S(1.0, 1.8, s) + (k_ - 30) * S(1.65, 2.5, s) : k_ * (1 - S(4.6, 5.45, s))) : s < 4 ? K1 * S(1.0, 1.9, s) + (k_ - K1) * S(1.8, 2.45, s) : k_ * (1 - S(4.6, 5.4, s)); }); var oL2 = new P2(Mi(Cx, Ax, .5), Mi(Cz, Az, .5)); var oA = new P2(Ax, Az); P2[] of = null; double ks = 0;
            for (int it = 0; it < 2; it++)
            {
                var A_ = oA; double zL = Kst(Kl(2.9), 0).z * m + oL2.b; if (zL > V.klamka.z - .08) oL2.b -= zL - V.klamka.z + .08; var oL = oL2; P2 sL(int i) { double s = t(i), k = S(2.02, 2.48, s), e = S(3.62, 4.18, s); return e > 0 ? new P2(Mi(oL.a, A_.a, e), Mi(oL.b, A_.b, e)) : new P2(Mi(Cx, oL.a, k), Mi(Cz, oL.b, k)); } P2 sP(int i) { double k = S(3.02, 3.55, t(i)); return new P2(Mi(Cx, A_.a, k), Mi(Cz, A_.b, k)); } P2 Baza(int i) { double k = S(2.5, 3.6, t(i)); return new P2(Mi(Cx, Ax, k), Mi(Cz, Az, k)); }
                double Reka(int i, double x, double z) { double s = t(i); if (s < (g_ ? 3.95 : 4.5) || s > 5.5) return 0; double yg = V.pas - .06, Lg = Math.Min(L_ - .04, V.zawX - V.klamka.x); if (g_) { yg = Mi(yg, V.prog + .15, S(12, 45, al1[i])); Lg = Math.Min(Lg, (V.zawX - V.klamka.x - .42 + (yg - V.zawY) * Math.Sin(al1[i] * RD)) / Math.Cos(al1[i] * RD)); } var p = G.Na(al1[i], Lg, yg, G.grK) * m; var B_ = bark[i]; double dx = B_.x + x - p.x, dy = B_.y - p.y, dz = B_.z + z - p.z; return Math.Sqrt(dx * dx + dy * dy + dz * dz) - lr * (g_ ? .90 : .97); }
                // noga, na której wstaje: stopa staje tuż za progiem, więc biodra muszą wyjechać na tyle, żeby jej dosięgnąć
                double Noga(int i, double x, double z) { double s = t(i); if (s < 2.55 || s > 3.5) return 0; var h = bio[i]; var L = P0[i][LS]; double zk = Math.Min(L.z * m + z, V.klamka.z - .105), dx = h.x - L.x * m, dy = h.y - c.stopaY * m, dz = h.z + z - zk; return Math.Sqrt(dx * dx + dy * dy + dz * dz) - nogaD; }
                of = Policz(c, V, F, al1, sL, sP, Baza, Kl(2.1), Kl(5.9), Reka, new OpcjeDrogi { start = true, wr = g_ ? 400 : 150, stoi = i => t(i) > 4.25 ? 14 : t(i) > 2.75 && t(i) < 3.5 ? 2 : 1, noga = Noga }, out ks); oL2 = of[Kl(3.0)]; oA = of[Kl(4.8)];
            }
            if (off == null || ks < najK) { najK = ks; off = of; al = al1; KK = K; }
        }
        var tl = Przechyl(c, V, F, al, off, 0, Kl(4.2), true, false); var Qi = Kazdy(n, i => Nachyl(F[i].q, tl[i])); var Hi = Kazdy(n, i => new W3(F[i].H.x + off[i].a / m / b, F[i].H.y, F[i].H.z + off[i].b / m / b)); var niz = Nizej(c, V, Qi, Hi, 0, Kl(3.6)); for (int i = 0; i < n; i++) Hi[i].y -= niz[i] / m / b;
        var LR = Kazdy(2, w => { var X0 = Kazdy(n, i => Kst(i, w) + new W3(off[i].a * u, 0, off[i].b * u)); var fz = Fazy(c, Q, H, w, f, w == 1 ? Kl(3.3) : Kl(2.3), n - 1); X0 = Zamek(c, Qi, X0, w, fz, (V.klamka.z - .085) * u); if (!pas) for (int i = 0; i < n; i++) { double k = w == 1 ? S(1.0, 1.5, t(i)) : S(.35, .85, t(i)); if (k < 1) X0[i] = Mi(Pj[w], X0[i], k); } return NaZiemi(X0, G.Stopa(X0, i => w == 1 ? 1 - S(3.0, 3.3, t(i)) : 1 - S(2.0, 2.3, t(i))), fz); });
        var PP = Kazdy(n, i => { var P = c.Poza(Qi[i], Hi[i]); return new Ps { d0 = G.Dlo(Qi[i], P, 0), d1 = G.Dlo(Qi[i], P, 1), b = P[7] }; }); var kw = Miejsce(G, PP, al, V.pas - .07, false); var kz = Miejsce(G, PP, al, V.pas - .03, true); var lw = Luz(Kazdy(n, i => t(i) < 2.6 ? (kw[i] - PP[i].b).Dl - c.Ramie : -1), u); var lz = Luz(Kazdy(n, i => t(i) > 4.5 && t(i) < 5.6 ? (kz[i] - PP[i].b).Dl - c.Ramie - (g_ ? .07 * u : 0) : -1), u);
        var X = Kazdy(n, i => { double s = t(i), a = al[i]; var d = PP[i].d0; var d1 = PP[i].d1; Plasko(c, V, Qi[i], a, false, out var wF, out var wN); Plasko(c, V, Qi[i], a, true, out var zF, out var zN); return new Stan { q = Qi[i], h = new W3(Hi[i].x * b, (Hi[i].y + 1) * b, Hi[i].z * b), L = new Cel { p = LR[0][i] }, R = new Cel { p = LR[1][i] }, rl = new[] { pas ? new Chwyt { w = 0, p = d, od = d } : G.Kier(-78, 1 - S(.3, .75, s)), new Chwyt { p = kw[i], F = wF, N = wN, kier = true, w = S(.3, .75, s) * (1 - S(1.95, 2.3, s)) * lw[i], ch = "plask" }, new Chwyt { p = kz[i], F = zF, N = zN, kier = true, w = S(4.3, 4.7, s) * (1 - S(5.42, 5.75, s)) * lz[i], ch = "plask" } }, rp = new[] { pas ? new Chwyt { w = 0, p = d1, od = d1 } : G.Kier(78, 1 - S(.45, 1.0, s)) } }; });
        var w0 = Wierny(c, X, false, false); w0.nazwa = "wysiada"; w0.koszt = najK; w0.katDrzwi = KK; return Tempo(w0, al, t(n - 1), new double[0][]);
    }

    // prawa strona auta: odbicie lewej
    static readonly int[] Druga = ZrobDruga(); static int[] ZrobDruga() { var o = new int[NK]; for (int j = 0; j < NK; j++) o[j] = j < 6 ? j : j < 14 ? j + 8 : j < 22 ? j - 8 : j < 37 ? j + 15 : j - 15; return o; }
    static Wynik Odbij(Wynik r) { for (int i = 0; i < r.n; i++) { var q = new Ob[NK]; for (int j = 0; j < NK; j++) { var a = r.q[i][Druga[j]]; q[j] = Mul(new Ob(0, 1, 0, 0), new Ob(a.x, -a.y, -a.z, a.w)); } r.q[i] = q; r.h[i].z *= -1; } r.prawa = true; return r; }

    /// <summary>Zapis klatek w formacie gry (ten sam co pliki BRW1): obroty kości jako short, biodra w wysokościach bioder, przód auta = przód postaci.</summary>
    public static void DoGry(Czlowiek c, Wynik r, out short[] q, out float[] h)
    {
        q = new short[r.n * NK * 4]; h = new float[r.n * 3]; var o = new Ob(0, -Math.Sqrt(.5), 0, Math.Sqrt(.5)); short K(double x) => (short)Zaokr(Cl(x, -1, 1) * 32767);
        for (int i = 0; i < r.n; i++) { for (int j = 0; j < NK; j++) { var x = Mul(o, r.q[i][j]); if (c.D[j].w < .99999) x = Mul(x, c.D[j]); int a = (i * NK + j) * 4; q[a] = K(x.x); q[a + 1] = K(-x.y); q[a + 2] = K(-x.z); q[a + 3] = K(x.w); } h[i * 3] = (float)r.h[i].z; h[i * 3 + 1] = (float)r.h[i].y; h[i * 3 + 2] = (float)r.h[i].x; }
    }

    /// <summary>Trzy ruchy jednej postaci w jednym aucie: wsiada, jedzie (pętla), wysiada. Auto jest zawsze mierzone tak, jakby te drzwi były po lewej; prawaStrona odbija gotowy ruch. Liczy się około sekundy, więc w tle.</summary>
    public static Wynik[] Policz(Czlowiek c, Auto V, bool pasazer, bool prawaStrona)
    {
        var j = JedzieL(c, V, pasazer); var a = WsiadaL(c, V, pasazer, j); var b = WysiadaL(c, V, pasazer, j); if (prawaStrona) { Odbij(j); Odbij(a); Odbij(b); } Dociag(a, j, true); Dociag(b, j, false); return new[] { a, j, b };
    }
}
