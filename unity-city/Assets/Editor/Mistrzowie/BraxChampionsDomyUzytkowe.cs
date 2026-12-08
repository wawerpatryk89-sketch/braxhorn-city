using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// THE ESTATE'S HOUSES IN THE CITY, USABLE AND IN REAL TEXTURES (owner 8.12.2026 20:26: "Domy potem sprawdź wszystkie
// wyposażenie ... wszystkie domy mają być funkcjonalne i urzytkowe"; 20:35: "te domu mają pięknie wyglądać w środku i
// zewnątrz trawskiem tekstury działające telewizory"; 20:36: "Prawdziwe tekstury miało być").
//
// What the check of the 26 houses of OSIEDLE PÓŁNOC and OSIEDLE NAD MORZEM found (the estate's villa, BraxClaudeOsiedle.Villa,
// not changed - this runs on the city's copy after it is built):
//  - nothing in them could be sat on or lain on: the estate's sofa, armchairs, lounge chairs and dining chairs are Poly Haven
//    models without a seat, the bed is made of boxes - so now every one of those models gets its places (BraxSeat, USIĄDŹ)
//    and the bed two places to lie on (POŁÓŻ SIĘ), found by its bedding;
//  - many surfaces were a flat colour (the bedding, the headboard's fabric, the throws, the rugs, the marble tops, the
//    shower's slate, the ceilings, the wood): each takes the real Poly Haven photo-scan of what it is, tinted so that its
//    mean colour stays the colour it had (the room keeps its look and gains the real texture);
//  - the TVs were already the city's working ones (BraxChampionsOsiedlePolnoc.TelewizorMiasta), the 3D grass is on.
// Nothing here was run in Unity (no Unity on the author's machine): MISTRZOWIE_DOMY_UZYTKOWE in the log.
public static class BraxChampionsDomyUzytkowe
{
    public static int Siedziska, Lozka, Tekstury;
    /// <summary>the estate's Poly Haven seats, named by their source (BraxClaudeOsiedle.Put); the ottoman is a footrest</summary>
    public static readonly string[] Siedzace = { "sofa_02", "sofa_03", "modern_arm_chair_01", "dining_chair_02", "mid_century_lounge_chair" };
    /// <summary>the estate bed's bedding and its headboard's fabric (BraxClaudeOsiedle.Villa, the bedroom)</summary>
    public const string Posciel = "Osiedle: pościel biała", Wezglowie = "Osiedle: tkanina wezgłowia";
    /// <summary>the bed's mattress top over the lowest edge of its bedding (the side drapes: Y2 + .30, the duvet Y2 + .61)</summary>
    public const float MateracNadPoscielą = .31f;

    public static void Uzbroj(IList<Transform> domy, string tag)
    {
        int s0 = Siedziska, l0 = Lozka, t0 = Tekstury, bezLozka = 0;
        foreach (var dom in domy)
        {
            if (!dom) continue;
            try
            {
                Siedzenia(dom);
                if (!Lozko(dom)) bezLozka++;
                Tekstury += BraxClaudeOsiedle.TeksturyPrawdziwe(dom);
            }
            catch (Exception ex) { BraxBuildQuality.Warn("DO POPRAWKI DOMY_UZYTKOWE " + tag + " " + dom.name + ": " + ex.GetType().Name + ": " + ex.Message); }
        }
        if (bezLozka > 0) BraxBuildQuality.Warn("DO POPRAWKI DOMY_UZYTKOWE " + tag + ": " + bezLozka + " domów bez łóżka do leżenia (nie znaleziono pościeli)");
        Debug.Log("MISTRZOWIE_DOMY_UZYTKOWE " + tag + " domy=" + domy.Count + " siedziska=" + (Siedziska - s0) + " łóżka=" + (Lozka - l0) + " tekstury_prawdziwe=" + (Tekstury - t0));
    }

    static void Miejsce(Transform dom, Vector3 p, Vector3 fwd, float surface, string label, bool lie)
    {
        fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
        var g = new GameObject("Siedzisko: " + label); g.transform.SetParent(dom, true);
        g.transform.position = new Vector3(p.x, surface, p.z); g.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        var s = g.AddComponent<BraxSeat>(); s.label = label; s.lie = lie; s.surfaceY = surface;
    }

    static Bounds Granice(Transform t, out MeshRenderer[] rs)
    {
        rs = t.GetComponentsInChildren<MeshRenderer>(true);
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        var b = rs[0].bounds; for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds); return b;
    }

    /// <summary>The side a seat faces: the half of the piece whose vertices lie lowest (the back rises behind the seat; as
    /// BraxRegionSeats does); a model whose meshes cannot be read faces its own forward (the estate turns every seat to face
    /// where it should: Put(..., Yaw(direction)).</summary>
    public static Vector3 Przod(Transform t, MeshRenderer[] rs, Bounds b)
    {
        var dirs = new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
        var sum = new float[4]; var cnt = new int[4];
        foreach (var r in rs)
        {
            var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
            var v = mf.sharedMesh.vertices; int step = Mathf.Max(1, v.Length / 4000);
            for (int i = 0; i < v.Length; i += step)
            {
                var w = r.transform.TransformPoint(v[i]); var d = w - b.center;
                int k = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x > 0 ? 2 : 3) : (d.z > 0 ? 0 : 1);
                sum[k] += w.y - b.min.y; cnt[k]++;
            }
        }
        int best = -1; float bestMean = float.MaxValue;
        for (int k = 0; k < 4; k++) { if (cnt[k] == 0) continue; float m = sum[k] / cnt[k]; if (m < bestMean) { bestMean = m; best = k; } }
        if (best >= 0) return dirs[best];
        var f = t.forward; f.y = 0f; return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
    }

    static void Siedzenia(Transform dom)
    {
        foreach (var t in dom.GetComponentsInChildren<Transform>(true))
        {
            if (Array.IndexOf(Siedzace, t.name) < 0 || t.GetComponentInChildren<BraxSeat>(true)) continue;
            var b = Granice(t, out var rs); if (rs.Length == 0 || b.size.y < .3f || b.size.x > 4f || b.size.z > 4f) continue;
            var f = Przod(t, rs, b); var right = Vector3.Cross(Vector3.up, f);
            float width = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z))));
            float surface = b.min.y + Mathf.Clamp(b.size.y * .42f, .36f, .52f);
            bool sofa = t.name.StartsWith("sofa");
            string label = sofa ? "SOFA" : t.name.StartsWith("dining") ? "KRZESŁO" : "FOTEL";
            int n = sofa ? Mathf.Clamp(Mathf.RoundToInt(width / .75f), 2, 4) : 1;
            for (int i = 0; i < n; i++)
            {
                float a = n == 1 ? 0f : (i - (n - 1) * .5f) * (width - .5f) / (n - 1);
                Miejsce(t, b.center + right * a + f * .06f, f, surface, label, false); Siedziska++;
            }
        }
    }

    /// <summary>The bed: its bedding (one mesh per house) and the headboard's fabric give where it lies and which way; two
    /// places to lie on, as the catalogue's bed (BraxKatalog.Bed): .84 m from the foot, facing it, a third of the width
    /// either side of the middle.</summary>
    static bool Lozko(Transform dom)
    {
        MeshRenderer posciel = null, wezglowie = null;
        foreach (var r in dom.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = r.sharedMaterial; if (!m) continue;
            if (m.name == Posciel) posciel = r; else if (m.name.StartsWith(Wezglowie)) wezglowie = r;
        }
        if (!posciel) return false;
        Bounds L = posciel.bounds;
        Vector3 f;
        if (wezglowie) { var d = L.center - wezglowie.bounds.center; f = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z)); }
        else f = L.size.x > L.size.z ? Vector3.right : Vector3.forward;
        var right = Vector3.Cross(Vector3.up, f);
        float dl = Mathf.Abs(Vector3.Dot(L.extents, new Vector3(Mathf.Abs(f.x), 0f, Mathf.Abs(f.z))));
        float sz = Mathf.Abs(Vector3.Dot(L.size, new Vector3(Mathf.Abs(right.x), 0f, Mathf.Abs(right.z))));
        var stopy = new Vector3(L.center.x, 0f, L.center.z) + f * dl;
        float surface = L.min.y + MateracNadPoscielą;
        foreach (float s in new[] { -1f, 1f }) { Miejsce(dom, stopy - f * .84f + right * (s * sz * .29f), f, surface, "ŁÓŻKO", true); Lozka++; }
        return true;
    }
}

public static partial class BraxClaudeOsiedle
{
    const string TeksturyOut = "Assets/PlayableGenerated/Mistrzowie/DomyTekstury";
    static readonly Dictionary<Material, Material> prawdziwe = new Dictionary<Material, Material>();
    static readonly Dictionary<string, Vector3> srednie = new Dictionary<string, Vector3>();

    /// <summary>What a flat colour of the estate is made of, by its name: the Poly Haven scan (estate = the estate's own set,
    /// with its normal, gloss and AO maps; else the city's set, its colour map) and the scan's real size in metres.
    /// The first match wins (walnut before any other wood).</summary>
    public static readonly (string[] klucze, bool osiedle, string slug, float metry)[] Prawdziwe =
    {
        (new[] { "pościel", "poszew", "poduszk", "ręcznik", "obrus", "materac", "prześcierad", "kołdr", "abażur", "firan", "zasłon" }, false, "cotton_jersey", .6f),
        (new[] { "pled", "koc ", "dywan", "wykładzin" }, false, "poly_wool_herringbone", .8f),
        (new[] { "wezgłow", "tapicer", "tkanin", "kanap", "pufa", "poduch", "płótn" }, false, "terlenka", .6f),
        (new[] { "skór", "skora" }, false, "fabric_leather_02", .8f),
        (new[] { "orzech" }, false, "smoked_walnut_veneer", 1.4f),
        (new[] { "dąb", "dęb", "drewn", "fornir", "okleina", "deska", "deski", "sklejk" }, false, "teak_veneer", 1.2f),
        (new[] { "marmur" }, true, "marble_01", 1.5f),
        (new[] { "kamie", "granit", "łupek", "trawertyn", "konglomerat", "kwarc" }, false, "granite_tile_04", 1.2f),
        (new[] { "sufit", "farba", "tynk", "ścian" }, true, "painted_plaster_wall", 2.2f),
        (new[] { "beton", "jastrych" }, false, "brushed_concrete", 2.5f),
        (new[] { "gum", "mata " }, false, "rubber_tiles", 1.0f),
        (new[] { "piasek" }, false, "coast_sand_02", 2.0f),
    };
    /// <summary>what stays a clean colour: glass, mirrors, screens, lights, metals, lacquers, porcelain, plastics, the
    /// kitchen's lacquered fronts (a real lacquer or metal is one colour)</summary>
    public static readonly string[] ZostajeGladkie = { "szk", "szyb", "lustr", "ekran", "telewiz", "chrom", "stal", "metal", "alu", "mosi", "złot", "srebr",
        "lakier", "porcelan", "ceramik", "plastik", "przęsł", "pręt", "ramka", "świat", "lamp", "żarów", "klosz", "front" };   // a light glows: _EMISSION

    static Vector3 Srednia(string sciezka)
    {
        if (srednie.TryGetValue(sciezka, out var v)) return v;
        v = AlbedoMeanLinear(sciezka); srednie[sciezka] = v; return v;
    }

    /// <summary>The real-texture twin of a flat estate colour (null: it stays as it is): the same Standard shader and gloss,
    /// the scan's colour map tiled at its real size (the estate's meshes carry UV in metres for a flat colour), the tint =
    /// the colour / the scan's mean colour (linear, per channel), so the surface's mean colour is the colour it had.</summary>
    public static Material Prawdziwy(Material plain)
    {
        if (!plain || !plain.shader || plain.shader.name != "Standard" || plain.mainTexture || plain.renderQueue > 2450) return null;
        if (!plain.name.StartsWith("Osiedle: ") || plain.IsKeywordEnabled("_EMISSION")) return null;
        if (prawdziwe.TryGetValue(plain, out var have)) return have;
        string low = plain.name.Substring(9).ToLowerInvariant();
        Material wynik = null;
        foreach (var z in ZostajeGladkie) if (low.Contains(z)) { prawdziwe[plain] = null; return null; }
        foreach (var (klucze, osiedle, slug, metry) in Prawdziwe)
        {
            bool pasuje = false; foreach (var k in klucze) if (low.Contains(k)) { pasuje = true; break; }
            if (!pasuje) continue;
            try { wynik = osiedle ? ZOsiedla(plain, slug, metry) : ZMiasta(plain, slug, metry); }
            catch (Exception ex) { rep?.notes.Add("prawdziwa tekstura " + plain.name + " (" + slug + "): " + ex.Message); wynik = null; }
            break;
        }
        prawdziwe[plain] = wynik; return wynik;
    }

    static Color Odcien(Color kolor, Vector3 srednia)
    {
        var c = kolor.linear;
        float T(float t, float m) => Mathf.LinearToGammaSpace(Mathf.Clamp(t / Mathf.Max(.004f, m), 0f, 4f));
        return new Color(T(c.r, srednia.x), T(c.g, srednia.y), T(c.b, srednia.z), 1f);
    }

    static Material Nowy(Material plain, string slug, float metry, Texture kolor, Vector3 srednia)
    {
        var m = new Material(Shader.Find("Standard")) { name = plain.name + " | Poly Haven " + slug, enableInstancing = true };
        m.color = Odcien(plain.color, srednia);
        m.mainTexture = kolor; m.SetTextureScale("_MainTex", Vector2.one / metry);
        m.SetFloat("_Glossiness", plain.HasProperty("_Glossiness") ? plain.GetFloat("_Glossiness") : .3f);
        m.SetFloat("_Metallic", plain.HasProperty("_Metallic") ? plain.GetFloat("_Metallic") : 0f);
        return m;
    }

    static Material Zapisz(Material m)
    {
        Directory.CreateDirectory(TeksturyOut);
        BraxZapisAssetu.Utworz(m, BraxZapisAssetu.Wolna(TeksturyOut + "/" + Safe(m.name) + ".mat"));
        return m;
    }

    static Material ZOsiedla(Material plain, string id, float metry)
    {
        var d = Tex + id + "/";
        if (!File.Exists(d + "albedo.jpg")) return ZMiasta(plain, id, metry);
        var sr = Srednia(d + "albedo.jpg"); if (sr.x <= 0f) return null;
        var m = Nowy(plain, id, metry, Map(d + "albedo.jpg", false, true), sr);
        if (File.Exists(d + "normal.jpg")) { m.SetTexture("_BumpMap", Map(d + "normal.jpg", true, false)); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
        if (File.Exists(d + "mg.png"))
        {
            m.SetTexture("_MetallicGlossMap", Map(d + "mg.png", false, false)); m.EnableKeyword("_METALLICGLOSSMAP");
            m.SetFloat("_GlossMapScale", GlossScale(id, d + "mg.png", plain.HasProperty("_Glossiness") ? plain.GetFloat("_Glossiness") : .5f));
        }
        if (File.Exists(d + "ao.jpg")) { m.SetTexture("_OcclusionMap", Map(d + "ao.jpg", false, false)); m.SetFloat("_OcclusionStrength", 1f); }
        return Zapisz(m);
    }

    static Material ZMiasta(Material plain, string slug, float metry)
    {
        var zrodlo = BraxChampionsFoundation.SourceMaterial("dom_" + slug, slug, metry, Color.white);
        var kolor = zrodlo ? zrodlo.GetTexture("_MainTex") : null; if (!kolor) return null;
        var sr = Srednia(AssetDatabase.GetAssetPath(kolor)); if (sr.x <= 0f) return null;
        return Zapisz(Nowy(plain, slug, metry, kolor, sr));
    }

    /// <summary>Every flat estate colour in the group that has a real twin is replaced on the group's renderers; returns
    /// how many material slots changed.</summary>
    public static int TeksturyPrawdziwe(Transform grupa)
    {
        if (rep == null) rep = new Report();
        int n = 0;
        foreach (var r in grupa.GetComponentsInChildren<MeshRenderer>(true))
        {
            var ms = r.sharedMaterials; bool zmiana = false;
            for (int i = 0; i < ms.Length; i++) { var p = Prawdziwy(ms[i]); if (p) { ms[i] = p; zmiana = true; n++; } }
            if (zmiana) r.sharedMaterials = ms;
        }
        return n;
    }
}
