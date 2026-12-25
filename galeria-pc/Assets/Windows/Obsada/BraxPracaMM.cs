#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using UnityEngine;

// PRACA W SKLEPACH GALERII (właściciel 23.12.2026: „typowe do pracy, to trzeba dorobić”). Każda branża ma własny rytm przy ladzie i na sali: pizzaiolo
// ugniata i podrzuca ciasto, sushi się kroi, florystka układa bukiet, zegarmistrz dłubie w mechanizmie, kasjerka przesuwa towar nad czytnikiem.
// Ruchy: ruchy2.bytes. Przedmioty w dłoniach powstają z krzywych (obłe, bez kantów) i trzymają się chwytu, a nie samej kości.
public static class BraxPracaMM
{
    /// <summary>branża -> (ruchy przy ladzie, ruchy na sali)</summary>
    static readonly Dictionary<string, (string lada, string sala)> R = new Dictionary<string, (string, string)>
    {
        [""] = ("Kasa Pakuje Komputer @ Wyciera", "Doradza Poleca @ Pokazuje"),
        ["meble"] = ("Komputer @ Dokumenty Tlumaczy", "Pokazuje Poleca @ Doradza"), ["dom"] = ("Komputer Pakuje @ Dokumenty", "Poleca Pokazuje @ Doradza"),
        ["moda"] = ("Sklada @ Kasa Pakuje", "Sklada Doradza @ Poleca"), ["buty"] = ("Pakuje @ Kasa Komputer", "Doradza NiesieTowar @ Poleca"), ["torby"] = ("Pakuje @ Wyciera Kasa", "Poleca @ Doradza Pokazuje"),
        ["uroda"] = ("Pakuje Wyciera @ Kasa", "Poleca @ Doradza Pokazuje"), ["elektro"] = ("Komputer Naprawia @ Pakuje", "Poleca Pokazuje @ Doradza"), ["telefony"] = ("Naprawia @ Komputer Pakuje", "Doradza @ Poleca"),
        ["ksiazki"] = ("Pakuje Komputer @ Kasa", "Polki @ Poleca Polki"), ["bizuteria"] = ("Naprawia Naprawia @ Wyciera", "Dokumenty @ Tlumaczy"), ["apteka"] = ("Komputer Pakuje @ Dokumenty", "Polki @ Doradza"),
        ["optyk"] = ("Naprawia Komputer @ Wyciera", "Doradza @ Poleca"), ["zabawki"] = ("Pakuje @ Kasa Macha", "Poleca @ Klaszcze Pokazuje"), ["moto"] = ("Naprawia Komputer @ Wyciera", "Doradza @ Pokazuje"),
        ["kwiaty"] = ("Bukiet Bukiet @ Pakuje", "Bukiet @ Doradza"), ["market"] = ("Skanuje Skanuje Skanuje @ Kasa", "Polki NiesieTowar @ Polki"), ["lombard"] = ("Naprawia Komputer @ Dokumenty", "Doradza @"),
        ["pizza"] = ("Ciasto Ciasto Kroi @ Wyciera", "Ciasto @"), ["kebab"] = ("Kroi Smazy @ Pakuje Wyciera", "Kroi @"), ["sushi"] = ("Kroi Kroi Sklada @ Wyciera", "Kroi @"), ["burger"] = ("Smazy Pakuje @ Kasa Wyciera", "Smazy @"),
        ["pierogi"] = ("Ciasto Kroi @ Pakuje", "Ciasto @"), ["thai"] = ("Smazy Smazy Kroi @ Wyciera", "Smazy @"), ["salatki"] = ("Kroi Pakuje @ Kasa Wyciera", "Kroi @"), ["kawa"] = ("Barista Barista @ Kasa Wyciera", "NiesieTowar @ Wyciera"), ["lody"] = ("Lody Lody @ Wyciera Kasa", "Lody @"),
        ["kino"] = ("Kasa Skanuje @ Pakuje", "Wpuszcza @"), ["sport"] = ("Sklada Kasa @ Pakuje", "Poleca @ Doradza"), ["gry"] = ("Pakuje Komputer @ Kasa", "Poleca @ Pokazuje"), ["foto"] = ("Naprawia Komputer @ Wyciera", "Doradza @ Poleca"),
        ["fryzjer"] = ("Komputer @ Wyciera Sklada", "Poleca @ Tlumaczy"), ["podroze"] = ("Komputer Dokumenty @ Tlumaczy", "Dokumenty @"), ["biuro"] = ("Komputer Komputer @ Dokumenty", "Dokumenty @"),
    };
    static readonly Dictionary<string, string[]> ciete = new Dictionary<string, string[]>();
    /// <summary>następny ruch tej osoby przy pracy; „@” = chwila zwykłego stania, żeby nikt nie robił się maszyną</summary>
    public static string Ruch(BraxOsoba o)
    {
        bool sala = o.co == "praca_sprzedaz"; string k = o.warunek + (sala ? "|s" : "|l"); if (!ciete.TryGetValue(k, out var l)) { if (!R.TryGetValue(o.warunek, out var r)) r = R[""]; ciete[k] = l = (sala ? r.sala : r.lada).Split(' '); }
        string w = l[(o.Ziarno + o.Krok) % l.Length]; if (w == "@" || BraxRuchy.R(w) == null) return BraxZajecia.Postawa(o); return w;
    }
    /// <summary>ile sekund trwa ten ruch: pełne powtórzenia, żeby nóż nie zatrzymał się w połowie</summary>
    public static float Czas(BraxOsoba o, string ruch) { var r = BraxRuchy.R(ruch); float c = r != null ? r.Czas : 4f; return ruch == BraxZajecia.Postawa(o) ? 4f + (o.Ziarno + o.Krok) % 5 : Mathf.Max(1f, Mathf.Round(9f / Mathf.Max(1f, c))) * c; }

    // ---------------- przedmioty: nazwa, ręka (P, L, O = między dłońmi), kiedy widać (ułamek ruchu) ----------------
    public struct Rek { public string co; public char reka; public float[] kiedy; public Rek(string c, char r, params float[] k) { co = c; reka = r; kiedy = k; } }
    public static readonly Dictionary<string, Rek[]> Rekwizyty = new Dictionary<string, Rek[]>
    {
        ["Kroi"] = new[] { new Rek("noz", 'P') }, ["Smazy"] = new[] { new Rek("lopatka", 'P'), new Rek("patelnia", 'L') }, ["Ciasto"] = new[] { new Rek("ciasto", 'O') }, ["Barista"] = new[] { new Rek("filizanka", 'L', .33f, 1f), new Rek("dzbanek", 'P', .33f, 1f) },
        ["Lody"] = new[] { new Rek("rozek", 'L'), new Rek("galkownica", 'P') }, ["Bukiet"] = new[] { new Rek("bukiet", 'L'), new Rek("kwiat", 'P', .08f, .25f, .46f, .60f) }, ["Naprawia"] = new[] { new Rek("srubokret", 'P'), new Rek("aparat", 'L') }, ["Wyciera"] = new[] { new Rek("scierka", 'P') },
        ["Pakuje"] = new[] { new Rek("torba", 'L'), new Rek("paczka", 'P', .02f, .23f, .37f, .59f) }, ["Skanuje"] = new[] { new Rek("paczka", 'P', .02f, .24f, .52f, .74f), new Rek("paczka", 'L', .24f, .35f, .74f, .85f) }, ["Sklada"] = new[] { new Rek("koszulka", 'O') },
        ["NiesieTowar"] = new[] { new Rek("karton", 'O') }, ["Dokumenty"] = new[] { new Rek("teczka", 'L') }, ["SiedziJe"] = new[] { new Rek("kanapka", 'P') }, ["SiedziJeK"] = new[] { new Rek("kanapka", 'P') },
    };
    public static readonly HashSet<string> PrzyLadzie = new HashSet<string> { "Kroi", "Smazy", "Ciasto", "Pakuje", "Skanuje", "Barista", "Lody", "Bukiet", "Naprawia", "Wyciera", "Sklada" };
    static readonly Dictionary<string, Material> mat = new Dictionary<string, Material>(); static readonly Dictionary<string, Mesh> siatki = new Dictionary<string, Mesh>();
    static Material M(string n, Color c, float gl, float me = 0f) { if (mat.TryGetValue(n, out var m) && m) return m; m = new Material(BraxRekwizyty.wzor) { name = "Praca | " + n, color = c }; if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gl); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", me); m.mainTexture = null; return mat[n] = m; }
    /// <summary>bryła obrotowa z profilu (promień, wysokość) w metrach</summary>
    static Mesh Obrot(string n, params float[] p)
    {
        if (siatki.TryGetValue(n, out var s) && s) return s; const int seg = 24; int k = p.Length / 2; var v = new Vector3[k * (seg + 1)]; var t = new int[(k - 1) * seg * 6]; for (int i = 0; i < k; i++) for (int j = 0; j <= seg; j++) { float a = j * 2f * Mathf.PI / seg; v[i * (seg + 1) + j] = new Vector3(Mathf.Cos(a) * p[i * 2], p[i * 2 + 1], Mathf.Sin(a) * p[i * 2]); }
        int q = 0; for (int i = 0; i < k - 1; i++) for (int j = 0; j < seg; j++) { int a = i * (seg + 1) + j, b = a + seg + 1; t[q++] = a; t[q++] = b; t[q++] = a + 1; t[q++] = a + 1; t[q++] = b; t[q++] = b + 1; }
        s = new Mesh { name = n, vertices = v, triangles = t }; s.RecalculateNormals(); var no = s.normals; for (int i = 0; i < k; i++) { var w = (no[i * (seg + 1)] + no[i * (seg + 1) + seg]).normalized; no[i * (seg + 1)] = no[i * (seg + 1) + seg] = w; } s.normals = no; s.RecalculateBounds(); return siatki[n] = s;
    }
    /// <summary>płaski kształt o zaokrąglonym obrysie (nóż, łopatka, koszulka): obrys wypukły w płaszczyźnie XY, grubość w Z, brzeg ścięty</summary>
    static Mesh Plat(string n, float gr, params float[] p)
    {
        if (siatki.TryGetValue(n, out var s) && s) return s; int k = p.Length / 2; var c = Vector2.zero; for (int i = 0; i < k; i++) c += new Vector2(p[i * 2], p[i * 2 + 1]) / k; var v = new List<Vector3>(); var t = new List<int>();
        for (int st = -1; st <= 1; st += 2) { int b = v.Count; v.Add(new Vector3(c.x, c.y, st * gr * .5f)); for (int i = 0; i < k; i++) { var q = Vector2.Lerp(c, new Vector2(p[i * 2], p[i * 2 + 1]), .93f); v.Add(new Vector3(q.x, q.y, st * gr * .5f)); } for (int i = 0; i < k; i++) v.Add(new Vector3(p[i * 2], p[i * 2 + 1], 0f)); for (int i = 0; i < k; i++) { int j = (i + 1) % k, a1 = b + 1 + i, a2 = b + 1 + j, r1 = b + 1 + k + i, r2 = b + 1 + k + j; int[] w = { b, a1, a2, a1, r1, r2, a1, r2, a2 }; for (int z = 0; z < 9; z += 3) { t.Add(w[z]); t.Add(st > 0 ? w[z + 1] : w[z + 2]); t.Add(st > 0 ? w[z + 2] : w[z + 1]); } } }
        // kierunek ścian zależy od kolejności obrysu: sprawdzenie na pierwszym trójkącie
        var n0 = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]); if (n0.z > 0f) for (int i = 0; i < t.Count; i += 3) { int z = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = z; }
        s = new Mesh { name = n }; s.SetVertices(v); s.SetTriangles(t, 0); s.RecalculateNormals(); s.RecalculateBounds(); return siatki[n] = s;
    }
    static Transform Cz(Transform r, Mesh m, Material ma, Vector3 p, Quaternion q, Vector3 s) { var g = new GameObject(m.name); g.transform.SetParent(r, false); g.transform.localPosition = p; g.transform.localRotation = q; g.transform.localScale = s; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = ma; return g.transform; }
    static Transform Cz(Transform r, Mesh m, Material ma) => Cz(r, m, ma, Vector3.zero, Quaternion.identity, Vector3.one);
    /// <summary>róża z trzech kręgów wywiniętych płatków</summary>
    static Mesh Roza()
    {
        if (siatki.TryGetValue("róża", out var s) && s) return s; const int A = 5, B = 5; var v = new List<Vector3>(); var t = new List<int>();
        for (int kr = 0; kr < 3; kr++) for (int p = 0; p < 5; p++)
        {
            float a0 = (p + kr * .5f) * 2f * Mathf.PI / 5f, R = .0085f + kr * .0072f, h = .030f - kr * .0045f, roz = .55f + kr * .13f; int b = v.Count;
            for (int i = 0; i < A; i++) for (int j = 0; j < B; j++) { float u = i / (A - 1f), w = (j / (B - 1f) - .5f) * 2f, sz = Mathf.Sin(Mathf.PI * (.18f + .66f * u)) * roz, a = a0 + w * sz, r = R * (.35f + .75f * u) + .0075f * u * u * u * (1f + kr * .6f), y = h * u - .006f * w * w * u - .006f * kr * u * u * u; v.Add(new Vector3(Mathf.Cos(a) * r, y - .012f, Mathf.Sin(a) * r)); }
            for (int st = 0; st < 2; st++) { int o = st == 0 ? b : v.Count; if (st == 1) for (int i = 0; i < A * B; i++) v.Add(v[b + i]); for (int i = 0; i < A - 1; i++) for (int j = 0; j < B - 1; j++) { int k = o + i * B + j; int[] w = { k, k + B, k + 1, k + 1, k + B, k + B + 1 }; for (int z = 0; z < 6; z += 3) { t.Add(w[z]); t.Add(w[z + 1 + st]); t.Add(w[z + 2 - st]); } } }
        }
        s = new Mesh { name = "róża" }; s.SetVertices(v); s.SetTriangles(t, 0); s.RecalculateNormals(); s.RecalculateBounds(); return siatki["róża"] = s;
    }
    static readonly Color[] Barwy = { new Color(.55f, .02f, .03f), new Color(.05f, .05f, .055f), new Color(.75f, .75f, .73f), new Color(.08f, .16f, .32f), new Color(.10f, .28f, .20f) };
    static Mesh Kula(float r) { var p = new float[18]; for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8f; p[i * 2] = Mathf.Sin(a) * r; p[i * 2 + 1] = -Mathf.Cos(a) * r; } return Obrot("kula " + r, p); }
    /// <summary>zaokrąglone pudełko: superelipsa zamiast kantów</summary>
    static Mesh Pudelko(string n, Vector3 w, float rog)
    {
        if (siatki.TryGetValue(n, out var s) && s) return s; const int N = 6; var v = new List<Vector3>(); var no = new List<Vector3>(); var t = new List<int>(); var osi = new[] { Vector3.right, Vector3.up, Vector3.forward }; var rd = w * .5f - Vector3.one * rog;
        for (int f = 0; f < 6; f++) { var a = osi[f % 3] * (f < 3 ? 1f : -1f); var b = osi[(f + 1) % 3]; var c = Vector3.Cross(a, b); int z = v.Count; for (int i = 0; i <= N; i++) for (int j = 0; j <= N; j++) { float x = i / (float)N * 2f - 1f, y = j / (float)N * 2f - 1f; x = Mathf.Sign(x) * (1f - Mathf.Pow(1f - Mathf.Abs(x), 2f)); y = Mathf.Sign(y) * (1f - Mathf.Pow(1f - Mathf.Abs(y), 2f)); var q = Vector3.Scale(a + b * x + c * y, w * .5f); var r = new Vector3(Mathf.Clamp(q.x, -rd.x, rd.x), Mathf.Clamp(q.y, -rd.y, rd.y), Mathf.Clamp(q.z, -rd.z, rd.z)); var d = (q - r).normalized; v.Add(r + d * rog); no.Add(d); } for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { int k = z + i * (N + 1) + j; t.Add(k); t.Add(k + 1); t.Add(k + N + 1); t.Add(k + 1); t.Add(k + N + 2); t.Add(k + N + 1); } }
        var n0 = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]); if (Vector3.Dot(n0, no[0]) < 0f) for (int i = 0; i < t.Count; i += 3) { int z = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = z; }
        s = new Mesh { name = n }; s.SetVertices(v); s.SetNormals(no); s.SetTriangles(t, 0); s.RecalculateBounds(); return siatki[n] = s;
    }
    /// <summary>papierowa torba: otwarta od góry, ścianki lekko wybrzuszone, brzeg podwinięty</summary>
    static Mesh Torba()
    {
        if (siatki.TryGetValue("torba", out var s) && s) return s; const int N = 28; var v = new List<Vector3>(); var t = new List<int>(); float[] h = { -.13f, -.125f, -.06f, .04f, .118f, .128f, .128f, .118f, .0f, -.12f }, sk = { .94f, 1f, 1.015f, .995f, .985f, .985f, .945f, .94f, .95f, .94f };
        for (int i = 0; i < h.Length; i++) for (int j = 0; j <= N; j++) { float a = j * 2f * Mathf.PI / N, c = Mathf.Cos(a), q = Mathf.Sin(a); float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .28f) * .105f, z = Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), .28f) * .048f; v.Add(new Vector3(x * sk[i], h[i], z * sk[i] + Mathf.Sin(a * 2f) * .0015f * i)); }
        for (int i = 0; i < h.Length - 1; i++) for (int j = 0; j < N; j++) { int a = i * (N + 1) + j, b = a + N + 1; t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
        int d = v.Count; v.Add(new Vector3(0f, -.13f, 0f)); v.Add(new Vector3(0f, -.12f, 0f)); int g = (h.Length - 1) * (N + 1); for (int j = 0; j < N; j++) { t.Add(d); t.Add(j); t.Add(j + 1); t.Add(d + 1); t.Add(g + j + 1); t.Add(g + j); }
        s = new Mesh { name = "torba" }; s.SetVertices(v); s.SetTriangles(t, 0); s.RecalculateNormals(); s.RecalculateBounds(); return siatki["torba"] = s;
    }
    /// <summary>przedmiot w układzie chwytu: Y = wzdłuż uchwytu (od małego palca do kciuka), Z = kierunek palców; stojące (kubek, torba) dostają pion świata</summary>
    public static GameObject Zrob(string co, BraxOsoba o)
    {
        var g = new GameObject("praca " + co); var t = g.transform; var stal = M("stal", new Color(.72f, .73f, .75f), .82f, .9f); var czarny = M("rączka", new Color(.03f, .03f, .032f), .45f); var lok = Barwy[o.Ziarno % Barwy.Length]; var firm = M("firmowy " + o.Ziarno % Barwy.Length, lok, .35f); var up = Quaternion.identity;
        Mesh Racz(float dl, float r) => Obrot("rączka " + dl + r, 0f, -dl * .5f, r * .8f, -dl * .49f, r, -dl * .42f, r * .92f, 0f, r, dl * .42f, r * .7f, dl * .5f, 0f, dl * .505f);
        switch (co)
        {
            case "noz": Cz(t, Racz(.125f, .013f), czarny); Cz(t, Plat("ostrze", .0022f, -.004f, .055f, .040f, .058f, .042f, .16f, .034f, .205f, .016f, .245f, -.004f, .262f), stal, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one); break;
            case "lopatka": Cz(t, Racz(.12f, .012f), czarny); Cz(t, Racz(.17f, .005f), stal, new Vector3(0f, .13f, 0f), up, Vector3.one); Cz(t, Plat("łopatka", .003f, -.036f, 0f, .036f, 0f, .046f, .05f, .046f, .105f, .038f, .115f, -.038f, .115f, -.046f, .105f, -.046f, .05f), stal, new Vector3(0f, .205f, 0f), Quaternion.Euler(14f, 0f, 0f), Vector3.one); break;
            case "patelnia": Cz(t, Racz(.19f, .012f), czarny, new Vector3(0f, 0f, .06f), Quaternion.Euler(90f, 0f, 0f), Vector3.one); Cz(t, Obrot("patelnia", 0f, 0f, .095f, 0f, .116f, .030f, .120f, .032f, .113f, .029f, .092f, .004f, 0f, .004f), M("żeliwo", new Color(.035f, .035f, .037f), .55f, .4f), new Vector3(0f, -.026f, .27f), up, Vector3.one); Cz(t, Obrot("kotlet", 0f, 0f, .040f, 0f, .047f, .007f, .042f, .016f, 0f, .018f), M("mięso", new Color(.20f, .085f, .045f), .35f), new Vector3(.012f, -.021f, .275f), up, Vector3.one); break;
            case "ciasto": Cz(t, Obrot("ciasto", 0f, -.012f, .09f, -.012f, .118f, -.006f, .122f, .004f, .105f, .013f, .06f, .016f, 0f, .017f), M("ciasto", new Color(.86f, .78f, .62f), .12f)); break;
            case "filizanka": Cz(t, Obrot("filiżanka", 0f, -.040f, .026f, -.040f, .030f, -.036f, .042f, .02f, .044f, .036f, .0415f, .036f, .039f, .018f, .028f, -.032f, 0f, -.034f), M("porcelana", new Color(.88f, .88f, .87f), .75f)); Cz(t, Obrot("kawa", 0f, .024f, .040f, .024f), M("kawa", new Color(.16f, .07f, .03f), .7f)); break;
            case "dzbanek": Cz(t, Obrot("dzbanek", 0f, -.055f, .042f, -.055f, .047f, -.045f, .046f, -.01f, .036f, .035f, .039f, .052f, .037f, .052f, .034f, .034f, .043f, -.01f, .044f, -.045f, 0f, -.048f), stal, new Vector3(0f, 0f, .035f), up, Vector3.one); break;
            case "rozek": Cz(t, Obrot("rożek", 0f, -.085f, .006f, -.082f, .028f, .025f, .030f, .035f, .026f, .035f), M("wafel", new Color(.78f, .52f, .26f), .15f)); Cz(t, Kula(.034f), M("lody " + o.Ziarno % 3, new[] { new Color(.93f, .88f, .76f), new Color(.80f, .30f, .36f), new Color(.30f, .16f, .09f) }[o.Ziarno % 3], .3f), new Vector3(0f, .052f, 0f), up, Vector3.one); break;
            case "galkownica": Cz(t, Racz(.12f, .012f), stal); Cz(t, Racz(.07f, .006f), stal, new Vector3(0f, .09f, 0f), up, Vector3.one); Cz(t, Obrot("czerpak", 0f, -.026f, .015f, -.021f, .025f, -.008f, .028f, .004f, .026f, .004f, .022f, -.008f, .013f, -.018f, 0f, -.022f), stal, new Vector3(0f, .145f, .01f), Quaternion.Euler(70f, 0f, 0f), Vector3.one); break;
            case "bukiet":
                { var zi = M("łodygi", new Color(.10f, .24f, .08f), .25f); var pap = M("papier", new Color(.80f, .79f, .77f), .12f); Cz(t, Obrot("papier", .012f, -.13f, .013f, -.05f, .020f, -.01f, .050f, .06f, .078f, .105f, .083f, .112f, .078f, .111f, .047f, .062f, .017f, -.008f), pap); Cz(t, Obrot("wstążka", .0165f, -.028f, .0195f, -.022f, .0195f, -.012f, .0175f, -.006f), M("wstążka", new Color(.60f, .02f, .04f), .6f)); for (int i = 0; i < 5; i++) Cz(t, Racz(.12f, .0026f), zi, new Vector3(Mathf.Cos(i * 1.26f) * .007f, -.13f, Mathf.Sin(i * 1.26f) * .007f), up, Vector3.one); var kol = new[] { new Color(.62f, .02f, .05f), new Color(.92f, .90f, .88f), new Color(.80f, .30f, .42f) }; for (int i = 0; i < 13; i++) { float a = i * 2.4f, r = .022f * Mathf.Sqrt(i); var p = new Vector3(Mathf.Cos(a) * r, .145f - r * r * 4.5f, Mathf.Sin(a) * r); Cz(t, Roza(), M("kwiat " + i % 3, kol[i % 3], .2f), p, Quaternion.Euler(Mathf.Sin(a) * r * 420f, a * 40f, -Mathf.Cos(a) * r * 420f), Vector3.one * (1.0f + (i % 4) * .07f)); if (i % 2 == 0) Cz(t, Plat("liść", .001f, -.012f, 0f, 0f, -.03f, .012f, 0f, .009f, .03f, 0f, .05f, -.009f, .03f), zi, new Vector3(p.x * 1.30f, .115f, p.z * 1.30f), Quaternion.Euler(25f, a * 57f, 0f), Vector3.one); } break; }
            case "kwiat": Cz(t, Racz(.26f, .0028f), M("łodygi", new Color(.10f, .24f, .08f), .25f), new Vector3(0f, .03f, 0f), up, Vector3.one); Cz(t, Roza(), M("kwiat 0", new Color(.62f, .02f, .05f), .2f), new Vector3(0f, .168f, 0f), up, Vector3.one); break;
            case "srubokret": Cz(t, Racz(.075f, .0075f), firm); Cz(t, Racz(.06f, .0016f), stal, new Vector3(0f, .065f, 0f), up, Vector3.one); break;
            case "aparat": Cz(t, Pudelko("aparat", new Vector3(.074f, .009f, .15f), .004f), M("szkło czarne", new Color(.015f, .015f, .018f), .9f)); break;
            case "scierka": Cz(t, Pudelko("ścierka", new Vector3(.17f, .012f, .13f), .006f), firm); break;
            case "torba": Cz(t, Torba(), M("torba", new Color(.035f, .035f, .038f), .22f)); Cz(t, Pudelko("pas", new Vector3(.212f, .012f, .099f), .004f), M("pas", new Color(.55f, .02f, .03f), .3f), new Vector3(0f, -.045f, 0f), up, Vector3.one); for (int i = -1; i <= 1; i += 2) Cz(t, Obrot("ucho", .037f, -.0025f, .040f, 0f, .037f, .0025f, .034f, 0f, .037f, -.0025f), czarny, new Vector3(0f, .13f, i * .045f), Quaternion.Euler(90f, 0f, 0f), Vector3.one); break;
            case "paczka": Cz(t, Pudelko("paczka", new Vector3(.10f, .13f, .06f), .008f), M("towar " + o.Krok % 4, Barwy[(o.Ziarno + o.Krok + 1) % 5], .5f)); break;
            case "koszulka": Cz(t, Pudelko("koszulka", new Vector3(.27f, .03f, .24f), .013f), firm); break;
            case "karton": Cz(t, Pudelko("karton", new Vector3(.36f, .24f, .28f), .006f), M("karton", new Color(.55f, .40f, .25f), .08f)); break;
            case "teczka": Cz(t, Pudelko("teczka", new Vector3(.23f, .012f, .31f), .005f), czarny); break;
            case "kanapka": Cz(t, Obrot("bułka", 0f, -.026f, .042f, -.026f, .050f, -.018f, .050f, -.006f, .052f, .002f, .048f, .016f, .030f, .030f, 0f, .034f), M("bułka", new Color(.72f, .42f, .16f), .3f)); break;
        }
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; return g;
    }
}

/// <summary>Trzyma w dłoniach to, czego wymaga aktualny ruch. Działa tylko, gdy człowieka widać z bliska.</summary>
[DefaultExecutionOrder(5311), DisallowMultipleComponent]
public sealed class BraxWRekach : MonoBehaviour
{
    BraxOsoba o; string ruch = ""; readonly List<(BraxPracaMM.Rek r, GameObject g)> ma = new List<(BraxPracaMM.Rek, GameObject)>(); readonly Dictionary<BraxCialo, Transform[]> palce = new Dictionary<BraxCialo, Transform[]>();
    void Awake() { o = GetComponent<BraxOsoba>(); }
    void OnDisable() => Oddaj();
    void Oddaj() { foreach (var m in ma) if (m.g) Destroy(m.g); ma.Clear(); ruch = ""; }
    Transform[] Palce(BraxCialo c)
    {
        if (palce.TryGetValue(c, out var t)) return t; t = new Transform[8]; int i = 0; foreach (var pr in new[] { true, false }) { var d = c.Dlon(pr); foreach (var n in new[] { "Middle1", "Index1", "Pinky1" }) { t[i] = null; if (d) foreach (Transform q in d) if (q.name.EndsWith(n, StringComparison.Ordinal)) t[i] = q; i++; } i++; } palce[c] = t; return t;
    }
    void LateUpdate()
    {
        var c = o ? o.cialo : null; bool blisko = c && o.Widoczna && BraxRekwizyty.wzor && o.z.OdlKamery(o.transform.position) < 34f; if (!blisko) { if (ma.Count > 0) Oddaj(); return; }
        if (c.Nazwa != ruch) { Oddaj(); ruch = c.Nazwa; if (BraxPracaMM.Rekwizyty.TryGetValue(ruch, out var l)) foreach (var r in l) { var g = BraxPracaMM.Zrob(r.co, o); g.transform.SetParent(transform, false); g.transform.localScale = Vector3.one * o.K; ma.Add((r, g)); } }
        if (BraxPracaMM.PrzyLadzie.Contains(ruch)) Podnies(c, c.Przejscie);
        if (ma.Count == 0) return; float f = Mathf.Repeat(c.Czas / Mathf.Max(.01f, c.Dlugosc), 1f), k = o.K; var pa = Palce(c); var P = Chwyt(c, pa, true, k); var L = Chwyt(c, pa, false, k); var przod = transform.forward;
        foreach (var (r, g) in ma)
        {
            bool v = r.kiedy.Length == 0; for (int i = 0; i + 1 < r.kiedy.Length; i += 2) v |= f >= r.kiedy[i] && f < r.kiedy[i + 1]; if (g.activeSelf != v) g.SetActive(v); if (!v) continue; var t = g.transform; var u = r.reka == 'P' ? P : L;
            if (r.reka == 'O') { var s = (P.p + L.p) * .5f; float d = Vector3.Distance(P.p, L.p); if (r.co == "karton") t.SetPositionAndRotation(s + przod * .10f * k + Vector3.up * .02f * k, transform.rotation); else t.SetPositionAndRotation(s - Vector3.up * .054f * k, transform.rotation); if (r.co == "ciasto") t.localScale = new Vector3(Mathf.Clamp(d / (.20f * k), .85f, 1.35f), 1f, Mathf.Clamp(d / (.20f * k), .85f, 1.35f)) * k; }
            else if (r.co == "filizanka" || r.co == "rozek" || r.co == "bukiet" || r.co == "dzbanek" || r.co == "kanapka") t.SetPositionAndRotation(u.p, Quaternion.Slerp(Quaternion.LookRotation(przod, Vector3.up), Quaternion.LookRotation(u.palce, u.uchwyt), r.co == "dzbanek" ? .45f : .15f));
            else if (r.co == "torba") { var q = u.p + transform.right * .10f * k; q.y = transform.position.y + (Lada + .131f) * k; t.SetPositionAndRotation(q, transform.rotation); }
            else if (r.co == "paczka") t.SetPositionAndRotation(u.p + u.dlon * .035f * k, Quaternion.LookRotation(u.palce, Vector3.up));
            else if (r.co == "scierka" || r.co == "aparat" || r.co == "teczka") t.SetPositionAndRotation(u.p + u.dlon * (r.co == "scierka" ? .012f : -.004f) * k, Quaternion.LookRotation(Vector3.ProjectOnPlane(u.palce, u.dlon), -u.dlon));
            else if (r.co == "patelnia") t.SetPositionAndRotation(u.p, Quaternion.LookRotation(Vector3.ProjectOnPlane(u.palce * .5f + przod, Vector3.up), Vector3.up));
            else { var os = r.co == "srubokret" ? L.p - P.p + Vector3.down * .02f * k : r.co == "galkownica" ? u.palce * .8f + Vector3.down * .5f : u.palce * .85f + u.uchwyt * .30f; os = os.normalized; t.SetPositionAndRotation(u.p, Quaternion.LookRotation(Vector3.ProjectOnPlane(Mathf.Abs(os.y) > .93f ? przod : Vector3.up, os), os)); }
        }
    }
    const float Lada = 1.04f;                          // wysokość blatów w sklepach galerii (metry planu)
    /// <summary>ruchy przy ladzie są zrobione dla blatu 1,07 wysokości bioder; niższa osoba unosi dłonie do prawdziwego blatu, wyższa je opuszcza</summary>
    readonly Quaternion[] moje = new Quaternion[2];
    void Podnies(BraxCialo c, float ile)
    {
        float hh = c.biodra0.y * c.Skala, d = Mathf.Clamp((Lada + .012f) * o.K - 1.07f * hh, -.06f * o.K, .16f * o.K) * ile; if (Mathf.Abs(d) < .004f) return;
        for (int i = 0; i < 2; i++)
        {
            var H = c.Dlon(i == 0); if (!H) continue; var E = H.parent; var S = E ? E.parent : null; if (!S || S.localRotation.Equals(moje[i])) continue;      // animacja nie ruszyła kości od ostatniej klatki, więc dłonie są już uniesione
            var rot = H.rotation; Vector3 s = S.position, e = E.position, h = H.position, cel = h + Vector3.up * d; float a = Vector3.Distance(s, e), b = Vector3.Distance(e, h), l = Mathf.Min(Vector3.Distance(s, cel), (a + b) * .995f); var os = (cel - s).normalized; var bg = Vector3.ProjectOnPlane(e - s, os); if (bg.sqrMagnitude < 1e-8f) continue;
            float co = Mathf.Clamp((a * a + l * l - b * b) / (2f * a * l), -1f, 1f); var e2 = s + os * (a * co) + bg.normalized * (a * Mathf.Sqrt(1f - co * co)); S.rotation = Quaternion.FromToRotation(e - s, e2 - s) * S.rotation; E.rotation = Quaternion.FromToRotation(H.position - E.position, s + os * l - E.position) * E.rotation; H.rotation = rot; moje[i] = S.localRotation;
        }
    }
    struct Ch { public Vector3 p, palce, dlon, uchwyt; }
    /// <summary>środek chwytu i osie dłoni z położenia nasad palców, niezależnie od tego, jak model ma ułożone osie kości</summary>
    static Ch Chwyt(BraxCialo c, Transform[] t, bool prawa, float k)
    {
        var d = c.Dlon(prawa); int i = prawa ? 0 : 4; var w = new Ch(); if (!d) { w.p = c.transform.position; w.palce = c.transform.forward; w.dlon = Vector3.down; w.uchwyt = Vector3.up; return w; }
        var pal = t[i] ? (t[i].position - d.position).normalized : (d.position - d.parent.position).normalized; var bok = t[i + 1] && t[i + 2] ? (t[i + 1].position - t[i + 2].position).normalized : Vector3.up; var n = Vector3.Cross(pal, bok) * (prawa ? 1f : -1f); w.palce = pal; w.dlon = n.normalized; w.uchwyt = Vector3.ProjectOnPlane(bok, pal).normalized; w.p = d.position + pal * .078f * k + w.dlon * .030f * k; return w;
    }
}
#endif
