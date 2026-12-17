using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Wyposażenie sanitariatów szpitala i komisariatu R1.
internal static class BraxCeramika
{
    static float K => BraxClaudeOsiedle.K;
    static UlSiatka S(Material m) => BraxUliceKit.S(m);
    internal static Material ceramika, chrom, grafit, lustroM;
    internal static void Materialy()
    {
        if (ceramika) return;
        ceramika = BraxUliceKit.Tex("ceramika sanitarna (biała, szkliwiona)", 1.0f, new Color(1f, 1f, .99f), new Color(.97f, .97f, .96f), .12f, "white_stucco", "white_plaster_02");
        chrom = BraxCityMaterials.Surface("armatura — chrom polerowany", new Color(.88f, .89f, .9f), .08f, 1f);
        grafit = BraxUliceKit.Mat("sitko odpływu — grafit", new Color(.16f, .17f, .19f), .5f, .6f);
        var shL = Shader.Find("Braxhorn/Lustro");
        if (shL) { lustroM = new Material(shL) { name = "R1: lustro (tafla z odbiciem)" }; Directory.CreateDirectory(BraxRegion.Out + "/Ceramika"); BraxZapisAssetu.Utworz(lustroM, BraxRegion.Out + "/Ceramika/lustro.mat"); }
        else lustroM = BraxCityMaterials.Surface("R1: lustro", new Color(.78f, .82f, .84f), .05f, .92f);
    }

    /// <summary>Tafla lustra z prawdziwym odbiciem (BraxLustro): środek c, lico w stronę n, w × h, pod rodzicem.</summary>
    public static GameObject Lustro(Transform rodzic, string nazwa, Vector3 c, Vector3 n, float w, float h, bool lokalnie = false)
    {
        Materialy();
        var g = new GameObject("lustro — " + nazwa).transform; g.SetParent(rodzic, false);
        if (lokalnie) { g.localPosition = c; g.localRotation = Quaternion.LookRotation(-n, Vector3.up); } else { g.position = c; g.rotation = Quaternion.LookRotation(-n, Vector3.up); }
        var s = new UlSiatka(); s.Quad(new Vector3(-w * .5f, -h * .5f, 0f), new Vector3(w * .5f, -h * .5f, 0f), new Vector3(w * .5f, h * .5f, 0f), new Vector3(-w * .5f, h * .5f, 0f), Vector3.back);
        var t = BraxMiastoA.Obiekt(g, "lustro — " + nazwa + " (tafla)", s, lustroM);
        t.AddComponent<BraxLustro>();
        return t;
    }

    public static void Umywalka(Vector3 p, float skala = 1f)
    {
        float R = .19f * K * skala, H = .13f * K * skala, rr = .012f * K, rb = R * .62f, rd = .022f * K, yIn = .045f, ySit = .025f;
        const int seg = 48;
        var segmenty = new List<List<Vector2>>();
        List<Vector2> L(int n, System.Func<float, Vector2> f) { var l = new List<Vector2>(); for (int i = 0; i <= n; i++) l.Add(f((float)i / n)); return l; }
        segmenty.Add(L(10, u => { float a = u * Mathf.PI * .5f; return new Vector2(rb + (R - rb) * Mathf.Sin(a), (H - rr) * (1f - Mathf.Cos(a))); }));          // ścianka zewn.
        segmenty.Add(L(8, u => { float b = u * Mathf.PI; return new Vector2(R - rr + rr * Mathf.Cos(b), H - rr + rr * Mathf.Sin(b)); }));                   // krawędź
        segmenty.Add(L(12, u => { float a = (1f - u) * Mathf.PI * .5f; return new Vector2(rd + (R - 2f * rr - rd) * Mathf.Sin(a), yIn + (H - rr - yIn) * (1f - Mathf.Cos(a))); }));   // wnętrze i dno
        segmenty.Add(L(1, u => new Vector2(rd, Mathf.Lerp(yIn, ySit, u))));                                                                                  // studzienka
        Materialy(); var s = S(ceramika);
        foreach (var pr in segmenty) Toczony(s, p, pr, seg);
        float[] pas = { 0f, .22f, .34f, .54f, .66f, 1f };
        for (int b = 0; b < pas.Length - 1; b++)
        {
            var sm = S(b % 2 == 0 ? chrom : grafit);
            if (b == 0) sm.Kolo(p + Vector3.up * ySit, rd * pas[1], seg);
            else sm.Pierscien(p + Vector3.up * ySit, rd * pas[b], rd * pas[b + 1], 0f, 360f, seg);
        }
    }

    /// <summary>Bryła toczona wokół pionu przez p: profil (r, y) — normalna po prawej stronie kierunku profilu (ścianka zewn. w górę
    /// = na zewnątrz, wnętrze w dół = do osi); UV w metrach (obwód × długość profilu).</summary>
    public static void Toczony(UlSiatka s, Vector3 p, List<Vector2> pr, int seg)
    {
        int P = pr.Count, k0 = s.v.Count; var dl = new float[P];
        for (int j = 1; j < P; j++) dl[j] = dl[j - 1] + Vector2.Distance(pr[j - 1], pr[j]);
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg; var kier = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var tan = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            for (int j = 0; j < P; j++)
            {
                var d = pr[Mathf.Min(P - 1, j + 1)] - pr[Mathf.Max(0, j - 1)]; var n2 = new Vector2(d.y, -d.x).normalized;
                s.v.Add(p + kier * pr[j].x + Vector3.up * pr[j].y); s.n.Add((kier * n2.x + Vector3.up * n2.y).normalized);
                s.t.Add(new Vector4(tan.x, tan.y, tan.z, 1f)); s.c.Add(s.kolor); s.uv.Add(new Vector2(a * Mathf.Max(.05f, pr[j].x), dl[j]));
            }
        }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < P - 1; j++)
            {
                int a0 = k0 + i * P + j, a1 = a0 + 1, b0 = a0 + P, b1 = b0 + 1;
                var nsr = s.n[a0] + s.n[a1] + s.n[b0] + s.n[b1];
                if (Vector3.Dot(Vector3.Cross(s.v[a1] - s.v[a0], s.v[b1] - s.v[a0]), nsr) >= 0f) s.i.AddRange(new[] { a0, a1, b1, a0, b1, b0 });
                else s.i.AddRange(new[] { a0, b1, a1, a0, b0, b1 });
            }
    }

    static Material deskaM;
    public static void MiskaWiszaca(Vector3 o, Vector3 ex, Vector3 en)
    {
        Materialy();
        if (!deskaM) deskaM = BraxUliceKit.Mat("deska i klapa WC (tworzywo białe, połysk)", new Color(.97f, .97f, .96f), .2f, 0f);
        const int M = 40, N = 18; const float zf = .54f, yt = .40f, p = 3f;
        Vector3 W(float x, float y, float z) => o + (ex * x + Vector3.up * y + en * z) * K;
        float Se(float c) => Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / p);
        float A(float z) => z <= .2f ? .18f : .18f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((z - .2f) / (zf - .2f), 2f)));
        float Yb(float z) => Mathf.Lerp(.17f, .27f, z / zf);
        // przekrój w głębokości z: pół-szerokość A(z), pół-wysokość Hh(z) (z przodu maleje do zera — nos zamknięty w punkcie u góry)
        float Zt(float t) => (1f - Mathf.Pow(1f - t, 1.6f)) * zf - .004f * (1f - t);
        float Hh(float z) => (yt - Yb(z)) * .5f * (z <= .2f ? 1f : Mathf.Sqrt(A(z) / .18f));
        Vector3 P(float fi, float t)
        {
            float z = Zt(t), a = A(z), hh = Hh(z);
            return W(a * Se(Mathf.Cos(fi)), yt - hh + hh * Se(Mathf.Sin(fi)), z);
        }
        var s = S(ceramika); int k0 = s.v.Count;
        for (int j = 0; j <= M; j++)
            for (int q = 0; q <= N; q++)
            {
                float fi = j * Mathf.PI * 2f / M, t = (float)q / N; const float e = 1e-3f;
                var pp = P(fi, t);
                var a = (P(fi + e, t) - P(fi - e, t)) / e; var b = (P(fi, Mathf.Min(1f, t + e)) - P(fi, Mathf.Max(0f, t - e))) / e;
                var nn = Vector3.Cross(b, a); if (Vector3.Dot(nn, pp - W(0f, .33f, .22f)) < 0f) nn = -nn;   // na zewnątrz od punktu wnętrza korpusu (bryła gwiaździsta)
                nn = nn.sqrMagnitude > 1e-8f ? nn.normalized : en;
                s.v.Add(pp); s.n.Add(nn); var tg = a.sqrMagnitude > 1e-8f ? a.normalized : ex; s.t.Add(new Vector4(tg.x, tg.y, tg.z, 1f)); s.c.Add(s.kolor);
                s.uv.Add(new Vector2(j * 1.1f * K / M, t * zf * K));
            }
        for (int j = 0; j < M; j++)
            for (int q = 0; q < N; q++)
            {
                int a0 = k0 + j * (N + 1) + q, a1 = a0 + 1, b0 = a0 + N + 1, b1 = b0 + 1;
                var nsr = s.n[a0] + s.n[a1] + s.n[b0] + s.n[b1];
                if (Vector3.Dot(Vector3.Cross(s.v[a1] - s.v[a0], s.v[b1] - s.v[a0]), nsr) >= 0f) s.i.AddRange(new[] { a0, a1, b1, a0, b1, b0 });
                else s.i.AddRange(new[] { a0, b1, a1, a0, b0, b1 });
            }
        // deska i klapa: graniastosłupy po obrysie z góry (owal), deska 2 cm, klapa 2.5 cm (zamknięta), bez wspólnych płaszczyzn
        void Plyta(UlSiatka u, float y0, float y1, float ins, float zp)
        {
            var obw = new List<Vector2>();
            for (int i = 0; i <= 24; i++) { float z = zp + (zf - .02f - zp) * i / 24f; obw.Add(new Vector2(A(z) - ins, z)); }
            for (int i = 24; i >= 0; i--) { float z = zp + (zf - .02f - zp) * i / 24f; obw.Add(new Vector2(-(A(z) - ins), z)); }
            var c = Vector2.zero; foreach (var q in obw) c += q; c /= obw.Count;
            for (int i = 0; i < obw.Count; i++)
            {
                var q0 = obw[i]; var q1 = obw[(i + 1) % obw.Count];
                Vector3 g0 = W(q0.x, y0, q0.y), g1 = W(q1.x, y0, q1.y), h0 = W(q0.x, y1, q0.y), h1 = W(q1.x, y1, q1.y);
                var bok = Vector3.Cross(Vector3.up, g1 - g0).normalized; if (Vector3.Dot(bok, g0 - W(c.x, y0, c.y)) < 0f) bok = -bok;
                u.Quad(g0, g1, h1, h0, bok);
                u.Tri(W(c.x, y1, c.y), h0, h1, Vector3.up); u.Tri(W(c.x, y0, c.y), g0, g1, Vector3.down);
            }
        }
        var de = S(deskaM);
        Plyta(de, yt, yt + .02f, .004f, .06f);
        Plyta(de, yt + .02f, yt + .045f, .008f, .05f);
        var ch = S(chrom);
        foreach (float sx in new[] { -.1f, .1f }) ch.Rura(W(sx - .025f, yt + .035f, .045f), W(sx + .025f, yt + .035f, .045f), .012f * K, 10);
        // przycisk spłuczki na ścianie: płytka 25 × 16 cm × K, 2.5 cm przed licem, dwa przyciski (mały / duży) wysunięte 2 cm
        ch.Poducha(Vector3.Min(W(-.125f, .98f, -.002f), W(.125f, 1.14f, .025f)), Vector3.Max(W(-.125f, .98f, -.002f), W(.125f, 1.14f, .025f)), .008f, 0f, 4);
        var pz = S(deskaM);
        pz.Poducha(Vector3.Min(W(-.105f, 1.0f, .025f), W(-.01f, 1.12f, .045f)), Vector3.Max(W(-.105f, 1.0f, .025f), W(-.01f, 1.12f, .045f)), .01f, 0f, 4);
        pz.Poducha(Vector3.Min(W(.01f, 1.0f, .025f), W(.105f, 1.12f, .045f)), Vector3.Max(W(.01f, 1.0f, .025f), W(.105f, 1.12f, .045f)), .01f, 0f, 4);
    }

    // BATERIA UMYWALKOWA Z WODĄ (11.11, właściciel 20:00: „woda w kranie leci, wszystko po kolei robimy funkcjonalne”): korpus
    // chrom (kolumna, wylewka z perlatorem), strumień wody (przezroczysty walec z kodu) od perlatora do misy — BraxKran włącza go,
    // gdy gracz stoi przy umywalce (≤ 1.1 m), szum wody. baza = punkt blatu pod kolumną, wysieg = kierunek wylewki, hMisy = wysokość
    // dna misy nad blatem (koniec strumienia).
    static Material wodaM;
    public static void Bateria(Transform rodzic, string nazwa, Vector3 baza, Vector3 wysieg, float wys, float dl, float hMisy, bool lokalnie = false)
    {
        Materialy();
        if (!wodaM) wodaM = BraxUliceKit.Mat("woda z kranu (strumień)", new Color(.78f, .88f, .95f, .45f), .05f, 0f);
        wysieg.y = 0f; wysieg.Normalize();
        var ch = S(chrom);
        ch.PoduchaOkragla(baza, .028f * K, .022f, .006f, 0f, 18);                                    // rozeta na blacie (2.2 cm — lico ≥ 2 cm nad blatem)
        ch.Rura(baza + Vector3.up * .01f, baza + Vector3.up * wys, .018f * K, 16);                     // kolumna
        ch.Rura(baza + Vector3.up * (wys - .012f) - wysieg * .02f, baza + Vector3.up * (wys - .012f) + wysieg * dl, .016f * K, 14);   // wylewka
        var perl = baza + Vector3.up * (wys - .012f) + wysieg * (dl - .012f);
        ch.Rura(perl, perl - Vector3.up * .035f, .012f * K, 12);                                      // perlator
        ch.Rura(baza + Vector3.up * (wys - .005f), baza + Vector3.up * (wys + .03f) - wysieg * .06f, .009f * K, 10);   // dźwignia mieszacza na górze, skośnie do tyłu
        // strumień: osobny obiekt (włączany przez BraxKran), walec Ø 1.2 cm od perlatora do dna misy
        var g = new GameObject("Kran: " + nazwa).transform; g.SetParent(rodzic, false); if (lokalnie) g.localPosition = perl; else g.position = perl;   // lokalnie: współrzędne w układzie rodzica (siatki partii pod nim)
        var w = new UlSiatka(); w.Rura(Vector3.down * .036f, Vector3.down * Mathf.Max(.05f, (wys - .012f - .036f - hMisy)), .006f * K, 10, false);
        var go = BraxMiastoA.Obiekt(g, "Kran: " + nazwa + " — strumień wody", w, wodaM);
        var kran = g.gameObject.AddComponent<BraxKran>(); kran.strumien = go.GetComponent<Renderer>(); kran.promien = 1.1f * K;
        GameObjectUtility.SetStaticEditorFlags(go, 0);
    }

    // ZESTAW UMYWALKOWY (11.11 — do każdej łazienki i WC miasta): blat dębowy wiszący (szer × 0.5 m × K, 0.85 m × K nad posadzką),
    // umywalka nablatowa z odpływem, bateria z wodą (BraxKran), lustro z prawdziwym odbiciem w ramie chrom. p = punkt na licu ściany
    // na posadzce pod środkiem blatu, wzdluz = kierunek wzdłuż ściany (oś świata), od = od ściany do pomieszczenia (oś świata).
    static Material dabB;
    public static void ZestawUmywalkowy(Transform rodzic, string nazwa, Vector3 p, Vector3 wzdluz, Vector3 od, float szer)
    {
        Materialy();
        if (!dabB) dabB = BraxUliceKit.Tex("blat łazienki: okleina dębowa", 1.2f, null, new Color(.6f, .45f, .3f), .55f, "oak_veneer_01", "teak_veneer");
        float gl = .5f * K, yb = .85f * K, sk = Mathf.Clamp(szer / (.62f * K), .7f, 1f);
        Vector3 L(float a, float y, float d) => p + wzdluz * a + Vector3.up * y + od * d;
        void Br(Material m, float a0, float a1, float y0, float y1, float d0, float d1, float r)
        { var A = L(a0, y0, d0); var B = L(a1, y1, d1); S(m).Poducha(Vector3.Min(A, B), Vector3.Max(A, B), r, 0f, 4); }
        Br(dabB, -szer * .5f, szer * .5f, yb - .07f, yb, .005f, gl, .012f);                                   // blat (5 mm od ściany)
        Br(dabB, -szer * .5f + .02f, szer * .5f - .02f, yb - .32f, yb - .07f, .005f, gl - .04f, .01f);       // szafka pod blatem
        Umywalka(L(0f, yb, gl * .56f), sk);
        Bateria(rodzic, nazwa, L(0f, yb, .075f), od, .28f, .13f, .045f);
        float ly0 = yb + .33f, ly1 = yb + .33f + .8f * K, lw = Mathf.Min(szer, .8f * K);
        Lustro(rodzic, nazwa, L(0f, (ly0 + ly1) * .5f, .03f), od, lw - .06f, ly1 - ly0 - .06f);
        foreach (var (a0, a1, y0, y1) in new[] { (-lw * .5f, -lw * .5f + .03f, ly0, ly1), (lw * .5f - .03f, lw * .5f, ly0, ly1), (-lw * .5f + .03f, lw * .5f - .03f, ly0, ly0 + .03f), (-lw * .5f + .03f, lw * .5f - .03f, ly1 - .03f, ly1) })
            Br(chrom, a0, a1, y0, y1, 0f, .045f, .005f);
    }
}
