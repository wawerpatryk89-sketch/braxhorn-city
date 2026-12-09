// What BraxChampionsBank calls outside itself, for the acceptance preview: the mesh batch with the SAME geometry code as
// BraxChampionsMeshBatch (Quad, Triangle, Box, RoundedBox, Cylinder, Tube - copied 1:1, only Build records instead of
// saving assets), the region's materials as the game makes them (Fotoskan's colour gain for the photo scans, the Poly Haven
// slugs and their tiling), the editor calls as no-ops, the models placed recorded by their source path.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class Swiat
{
    public static Vector3 Punkt(Transform t, Vector3 p)
    {
        for (var x = t; x != null; x = x.parent) p = x.rotation * Vector3.Scale(x.localScale, p) + x.position;
        return p;
    }
    public static Quaternion Obrot(Transform t)
    {
        var q = Quaternion.identity;
        for (var x = t; x != null; x = x.parent) q = x.rotation * q;
        return q;
    }
}
public static class ShimExt
{
    public static void Normalize(ref this Vector3 v) { v = v.normalized; }
    public static T[] GetComponentsInChildren<T>(this Component c, bool i = false) where T : Component => c.gameObject.GetComponentsInChildren<T>(i);
}
public static class Shim
{
    public static readonly List<(string src, GameObject o)> Modele = new List<(string, GameObject)>();
    public static readonly HashSet<Light> Nocne = new HashSet<Light>();
}
public static class BraxClaudeOsiedle { public static float K => 2.33f / 1.80f; }
public static class BraxBuildQuality { public static void Warn(string s) => Console.Error.WriteLine("QUALITY " + s); }
public class BraxSeat : MonoBehaviour { public string label = "SOFA"; public bool lie; public float surfaceY; }
public class BraxDrzwiAutomatyczne : MonoBehaviour { public Transform skrzydloL, skrzydloP; public float przesuw = 1f, zasieg = 2.6f; public string nazwa = ""; }
public class BraxChampionsLatarnie : MonoBehaviour { }
public static class BraxChampionsRealSize { public static float Scale(string p) => 1f; }
public static class BraxChampionsArenaArrival { public const string PremiumShrubSourcePath = "Assets/Source/CityRebuild/landscape/park_shrub.glb"; }
public static class BraxChampionsLatarnieBudowa
{
    public static Material LedDzien = new Material { name = "latarnia_led_dzien", color = new Color(.80f, .81f, .80f), roughness = .34f };
    public static void Materialy() { }
    public static GameObject Swiatlo(Transform rodzic, Vector3 plan, float zasieg, float moc, string nazwa)
    {
        var o = new GameObject(nazwa); o.transform.SetParent(rodzic, false); o.transform.localPosition = plan * BraxClaudeOsiedle.K;
        var l = o.AddComponent<Light>(); l.range = zasieg; l.intensity = moc; l.color = new Color(1f, .93f, .82f); Shim.Nocne.Add(l);
        return o;
    }
    public static BraxChampionsLatarnie Grupa(GameObject g, List<GameObject> s, bool k) => null;
}
public static class BraxChampionsHarbour
{
    public static Material Steel, Graphite, Led, SignFace, SignDark;
    public static Material Surface(string id, Color c, float r, float m, Color? e = null, bool t = false)
        => new Material { name = id, color = c, roughness = r, metallic = m, emission = e ?? new Color(0, 0, 0), transparent = t };
    public static void Materials()
    {
        Steel = Surface("marine_stainless_neutral", new Color(.80f, .82f, .84f), .26f, .78f);
        Graphite = Surface("graphite_powder_coat", new Color(.09f, .095f, .10f), .42f, .55f);
        Led = Surface("warm_led", new Color(1f, .92f, .78f), .3f, 0f, new Color(1.15f, .94f, .66f));
        SignFace = Surface("sign_letters_brushed_stainless", new Color(.90f, .91f, .92f), .24f, .80f, new Color(.34f, .32f, .28f));
        SignDark = Surface("sign_letter_returns_graphite", new Color(.08f, .085f, .09f), .38f, .55f);
    }
}
public static class BraxChampionsFoundation
{
    public static Material SourceMaterial(string id, string slug, float metres, Color tint) => new Material { name = id, slug = slug, tile = metres, color = tint };
    public static Material SourceMaterialMaps(string id, string colorSlug, string surfaceSlug, float metres, Color tint) => new Material { name = id, slug = colorSlug + "|" + surfaceSlug, tile = metres, color = tint, roughness = .25f };
    public static Material ZlotoPolerowane(string id) => new Material { name = id, slug = "@zloto", color = new Color(1f, .78f, .34f), roughness = .18f, metallic = 1f };
    public static Material LibraryMetal(string id, Color tint) => new Material { name = id, color = tint, metallic = .9f, roughness = .42f };   // the game's brushed Metal048A, untextured here
    public static Material LibraryLeather(string id, Color tint) => SourceMaterial(id, "leather_white", .3f, new Color(tint.r * .12f, tint.g * .12f, tint.b * .13f, tint.a));
    // Fotoskan: the photo's colour brought to a target mean in linear light, its brightest 1 % kept under .94 (as the game)
    static Material Fotoskan(string id, string slug, float metres, Color target, Vector3 mean, Vector3 p99)
    {
        float G(float t, float m) => Mathf.Min(12f, Mathf.GammaToLinearSpace(Mathf.Clamp01(t)) / Mathf.Max(.002f, Mathf.GammaToLinearSpace(m / 255f)));
        float gr = G(target.r, mean.x), gg = G(target.g, mean.y), gb = G(target.b, mean.z);
        float top = Mathf.Max(gr * Mathf.GammaToLinearSpace(p99.x / 255f), Mathf.Max(gg * Mathf.GammaToLinearSpace(p99.y / 255f), gb * Mathf.GammaToLinearSpace(p99.z / 255f)));
        if (top > .94f) { float s = .94f / top; gr *= s; gg *= s; gb *= s; }
        return SourceMaterial(id, slug, metres, new Color(Mathf.LinearToGammaSpace(gr), Mathf.LinearToGammaSpace(gg), Mathf.LinearToGammaSpace(gb), 1f));
    }
    static Color Srednia(Vector3 srgb, Color tint) => new Color(
        Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(srgb.x / 255f) * Mathf.GammaToLinearSpace(tint.r)),
        Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(srgb.y / 255f) * Mathf.GammaToLinearSpace(tint.g)),
        Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(srgb.z / 255f) * Mathf.GammaToLinearSpace(tint.b)), 1f);
    public static readonly Vector3 MeanMarble01 = new Vector3(178, 157, 122);
    // the game's public Fotoskan (its brightest-1 % table: marble_01, floor_tiles_02)
    public static Material Fotoskan(string id, string slug, float metres, Color target, Vector3 mean)
        => Fotoskan(id, slug, metres, target, mean, slug == "marble_01" ? new Vector3(191, 175, 141) : slug == "floor_tiles_02" ? new Vector3(184, 168, 151) : new Vector3(255, 255, 255));
    public static Material LibraryTravertine(string id, Color tint, float metres) => Fotoskan(id, "marble_01", metres, Srednia(new Vector3(223, 204, 172), tint), new Vector3(178, 157, 122), new Vector3(191, 175, 141));
    public static Material LibraryMarbleWhite(string id, Color tint, float metres) => Fotoskan(id, "floor_tiles_02", 4.0f, Srednia(new Vector3(232, 229, 224), tint), new Vector3(158, 144, 126), new Vector3(184, 168, 151));
}
public static class BraxKatalog
{
    public sealed class Ctx { public BraxChampionsMeshBatch m; public Transform root, cols, inst; public float unit = 1.2944f; public Material water; public Action<Vector3, Vector3, string> seat; }
    public static bool Lezy(string l) => false;
    static readonly Material czarny = new Material { name = "kat_black_gloss", color = new Color(.025f, .025f, .03f), roughness = .1f, metallic = .2f };
    static readonly Material ekran = new Material { name = "kat_monitor_ekran", color = new Color(.08f, .12f, .2f), roughness = .1f, emission = new Color(.25f, .35f, .55f) };
    static readonly Material alu = new Material { name = "kat_aluminium", color = new Color(.78f, .79f, .81f), roughness = .3f, metallic = .85f };
    /// <summary>The catalogue's monitor's outline (its screen shows the owner's desktop in the game; here a lit blue screen).</summary>
    public static void Monitor(Ctx c, Vector3 p, Vector3 f, int desktop, float inches = 27f)
    {
        float K = c.unit, W = inches * .0254f * .8716f / K, H = inches * .0254f * .4903f / K, yc = (.12f + inches * .0254f * .4903f * .5f) / K;
        var q = Quaternion.LookRotation(f);
        c.m.Box(czarny, p + Vector3.up * yc, new Vector3(W + .012f, H + .012f, .02f / K), q);
        c.m.Box(ekran, p + Vector3.up * yc + f * (.0105f / K), new Vector3(W, H, .001f), q);
        c.m.Box(alu, p + Vector3.up * (yc * .5f) - f * (.06f / K), new Vector3(.06f / K, yc, .025f / K), q);
        c.m.Box(alu, p + Vector3.up * (.004f / K) - f * (.03f / K), new Vector3(.22f / K, .008f / K, .18f / K), q);
    }
}
namespace UnityEditor
{
    public enum StaticEditorFlags { None = 0, BatchingStatic = 4, OccludeeStatic = 16 }
    public static class GameObjectUtility { public static void SetStaticEditorFlags(GameObject g, StaticEditorFlags f) { } }
    public static class AssetDatabase
    {
        public static T LoadAssetAtPath<T>(string path) where T : class
        {
            if (typeof(T) == typeof(GameObject) && (path.EndsWith(".glb") || path.EndsWith(".gltf"))) return new GameObject(path) as T;
            // the city's own surfaces the foundation made before (BraxChampionsFoundation: paving = concrete_pavement_02 1.8,
            // the lawn = sparse_grass 2.0 brought to the lawn green by BraxChampionsGrass)
            if (typeof(T) == typeof(Material) && path.EndsWith("/Materials/paving.mat")) return new Material { name = "paving", slug = "concrete_pavement_02", tile = 1.8f, color = Color.white } as T;
            if (typeof(T) == typeof(Material) && path.EndsWith("/Materials/grass.mat")) return new Material { name = "grass", slug = "sparse_grass", tile = 2.0f, color = new Color(.78f, .98f, .62f) } as T;
            return null;
        }
    }
    public static class PrefabUtility
    {
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object src) { var o = new GameObject(src.name); Shim.Modele.Add((src.name, o)); return o; }
    }
}

/// <summary>BraxChampionsMeshBatch's geometry, 1:1 (the game's file: unity-city/Assets/Editor/Mistrzowie/BraxChampionsMeshBatch.cs).</summary>
public sealed class BraxChampionsMeshBatch
{
    sealed class Part { public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector3> n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); }
    readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
    readonly List<Material> order = new List<Material>();
    static float K => BraxClaudeOsiedle.K;
    Part Of(Material m)
    {
        if (m == null) throw new ArgumentNullException(nameof(m));
        if (!parts.TryGetValue(m, out var p)) { p = new Part(); parts.Add(m, p); order.Add(m); }
        return p;
    }
    public int Triangles { get { int n = 0; foreach (var p in parts.Values) n += p.t.Count / 3; return n; } }
    public bool Empty { get { foreach (var p in parts.Values) if (p.t.Count > 0) return false; return true; } }
    static Vector2 Planar(Vector3 p, Vector3 n)
    {
        float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
        if (ay >= ax && ay >= az) return new Vector2(p.x, p.z);
        if (ax >= az) return new Vector2(p.z * Mathf.Sign(n.x), p.y);
        return new Vector2(-p.x * Mathf.Sign(n.z), p.y);
    }
    public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var p = Of(m); int i = p.v.Count;
        var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a);
        n = n.normalized;
        p.v.Add(a); p.v.Add(b); p.v.Add(c); p.v.Add(d); p.n.Add(n); p.n.Add(n); p.n.Add(n); p.n.Add(n);
        p.uv.Add(Planar(a, n)); p.uv.Add(Planar(b, n)); p.uv.Add(Planar(c, n)); p.uv.Add(Planar(d, n));
        p.t.Add(i); p.t.Add(i + 1); p.t.Add(i + 2); p.t.Add(i); p.t.Add(i + 2); p.t.Add(i + 3);
    }
    public void Triangle(Material m, Vector3 a, Vector3 b, Vector3 c)
    {
        var p = Of(m); int i = p.v.Count;
        var n = Vector3.Cross(b - a, c - a).normalized;
        p.v.Add(a); p.v.Add(b); p.v.Add(c); p.n.Add(n); p.n.Add(n); p.n.Add(n);
        p.uv.Add(Planar(a, n)); p.uv.Add(Planar(b, n)); p.uv.Add(Planar(c, n));
        p.t.Add(i); p.t.Add(i + 1); p.t.Add(i + 2);
    }
    public void Box(Material m, Vector3 c, Vector3 size, Quaternion r, bool bottom = true)
    {
        Vector3 h = size * .5f, X = r * new Vector3(h.x, 0, 0), Y = r * new Vector3(0, h.y, 0), Z = r * new Vector3(0, 0, h.z);
        Vector3 P(int sx, int sy, int sz) => c + X * sx + Y * sy + Z * sz;
        Quad(m, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1));
        Quad(m, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1));
        Quad(m, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1));
        Quad(m, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1));
        Quad(m, P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1));
        if (bottom) Quad(m, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
    }
    public void Box(Material m, Vector3 c, Vector3 size) => Box(m, c, size, Quaternion.identity);
    public void RoundedBox(Material m, Vector3 c, Vector3 size, float r, Quaternion rot, int seg = 4)
    {
        var h = size * .5f;
        r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .98f);
        if (r <= 1e-4f) { Box(m, c, size, rot); return; }
        float[] Axis(float e)
        {
            var s = new List<float>();
            for (int i = 0; i <= seg; i++) s.Add(-e + r * i / seg);
            for (int i = 0; i <= seg; i++) { float v = e - r + r * i / seg; if (v > s[s.Count - 1] + 1e-5f) s.Add(v); }
            return s.ToArray();
        }
        float[] ax = Axis(h.x), ay = Axis(h.y), az = Axis(h.z);
        var inner = h - Vector3.one * r;
        void Map(Vector3 q, out Vector3 pos, out Vector3 nrm)
        {
            var k = new Vector3(Mathf.Clamp(q.x, -inner.x, inner.x), Mathf.Clamp(q.y, -inner.y, inner.y), Mathf.Clamp(q.z, -inner.z, inner.z));
            var d = q - k; float l = d.magnitude;
            nrm = rot * (d / l); pos = c + rot * (k + d * (r / l));
        }
        var p = Of(m);
        void Face(float[] us, float[] vs, Func<float, float, Vector3> P)
        {
            for (int i = 0; i + 1 < us.Length; i++)
                for (int j = 0; j + 1 < vs.Length; j++)
                {
                    Map(P(us[i], vs[j]), out var a, out var na); Map(P(us[i + 1], vs[j]), out var b, out var nb);
                    Map(P(us[i + 1], vs[j + 1]), out var cc, out var nc); Map(P(us[i], vs[j + 1]), out var d, out var nd);
                    var fn = (na + nb + nc + nd).normalized;
                    int s = p.v.Count;
                    if (Vector3.Dot(Vector3.Cross(cc - a, d - b), fn) > 0) { p.v.Add(a); p.v.Add(b); p.v.Add(cc); p.v.Add(d); p.n.Add(na); p.n.Add(nb); p.n.Add(nc); p.n.Add(nd); }
                    else { p.v.Add(d); p.v.Add(cc); p.v.Add(b); p.v.Add(a); p.n.Add(nd); p.n.Add(nc); p.n.Add(nb); p.n.Add(na); }
                    for (int q = 0; q < 4; q++) p.uv.Add(Planar(p.v[s + q], fn));
                    p.t.Add(s); p.t.Add(s + 1); p.t.Add(s + 2); p.t.Add(s); p.t.Add(s + 2); p.t.Add(s + 3);
                }
        }
        Face(ay, az, (y, z) => new Vector3(h.x, y, z)); Face(ay, az, (y, z) => new Vector3(-h.x, y, z));
        Face(ax, az, (x, z) => new Vector3(x, h.y, z)); Face(ax, az, (x, z) => new Vector3(x, -h.y, z));
        Face(ax, ay, (x, y) => new Vector3(x, y, h.z)); Face(ax, ay, (x, y) => new Vector3(x, y, -h.z));
    }
    public void RoundedBoxMinMax(Material m, float x0, float x1, float y0, float y1, float z0, float z1, float r, int seg = 4)
        => RoundedBox(m, new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), r, Quaternion.identity, seg);
    public void BoxMinMax(Material m, float x0, float x1, float y0, float y1, float z0, float z1)
        => Box(m, new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)));
    public void Cylinder(Material m, Vector3 baseCentre, float radius, float height, int sides, Quaternion r, bool top = true, bool bottom = false, float topRadius = -1f)
    {
        if (topRadius < 0) topRadius = radius;
        var up = r * Vector3.up;
        for (int i = 0; i < sides; i++)
        {
            float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
            Vector3 d0 = r * new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = r * new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            Vector3 b0 = baseCentre + d0 * radius, b1 = baseCentre + d1 * radius, t0 = baseCentre + up * height + d0 * topRadius, t1 = baseCentre + up * height + d1 * topRadius;
            int q = Of(m).v.Count;
            Quad(m, b1, b0, t0, t1);
            if (sides >= 10)
            {
                var p = Of(m); var face = p.n[q];
                Vector3 n0 = (d0 * height + up * (radius - topRadius)).normalized, n1 = (d1 * height + up * (radius - topRadius)).normalized;
                if (Vector3.Dot(face, n0 + n1) < 0f) { n0 = -n0; n1 = -n1; }
                p.n[q] = n1; p.n[q + 1] = n0; p.n[q + 2] = n0; p.n[q + 3] = n1;
            }
            if (top && topRadius > 0) Triangle(m, baseCentre + up * height, t1, t0);
            if (bottom) Triangle(m, baseCentre, b0, b1);
        }
    }
    public void Cylinder(Material m, Vector3 baseCentre, float radius, float height, int sides = 12, bool top = true)
        => Cylinder(m, baseCentre, radius, height, sides, Quaternion.identity, top);
    public void Tube(Material m, Vector3 a, Vector3 b, float radius, int sides = 8, int divisions = 1, float sag = 0f)
    {
        var dir = b - a; if (dir.sqrMagnitude < 1e-8f) return; dir = dir.normalized;
        var basis = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > .9f ? Vector3.forward : Vector3.up;
        var right = Vector3.Cross(dir, basis).normalized; var up = Vector3.Cross(right, dir).normalized;
        Vector3 Ring(int k, int j)
        {
            float t = (float)k / divisions, ang = j * Mathf.PI * 2f / sides;
            var c = Vector3.Lerp(a, b, t) - Vector3.up * (sag * Mathf.Sin(Mathf.PI * t));
            return c + (right * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * radius;
        }
        Vector3 N(int j) { float ang = j * Mathf.PI * 2f / sides; return right * Mathf.Cos(ang) + up * Mathf.Sin(ang); }
        for (int k = 0; k < divisions; k++)
            for (int j = 0; j < sides; j++)
            {
                int q = Of(m).v.Count;
                Quad(m, Ring(k, j), Ring(k + 1, j), Ring(k + 1, j + 1), Ring(k, j + 1));
                if (sides >= 8)
                {
                    var p = Of(m); float sg = Vector3.Dot(p.n[q], N(j) + N(j + 1)) < 0f ? -1f : 1f;
                    p.n[q] = N(j) * sg; p.n[q + 1] = N(j) * sg; p.n[q + 2] = N(j + 1) * sg; p.n[q + 3] = N(j + 1) * sg;
                }
            }
    }
    public void Surface(Material m, Func<float, float, Vector3> P, int nu, int nv, bool flip = false, Func<float, float, bool> keep = null)
    {
        Vector3 Nrm(float u, float v)
        {
            const float e = 1e-3f;
            var du = P(Mathf.Min(1f, u + e), v) - P(Mathf.Max(0f, u - e), v);
            var dv = P(u, Mathf.Min(1f, v + e)) - P(u, Mathf.Max(0f, v - e));
            var n = Vector3.Cross(du, dv);
            if (n.sqrMagnitude < 1e-14f) { float uu = Mathf.Clamp(u, .02f, .98f), vv = Mathf.Clamp(v, .02f, .98f); if (uu != u || vv != v) return Nrm(uu, vv); }
            return n.normalized;
        }
        for (int i = 0; i < nu; i++)
            for (int j = 0; j < nv; j++)
            {
                float u0 = i / (float)nu, u1 = (i + 1) / (float)nu, v0 = j / (float)nv, v1 = (j + 1) / (float)nv;
                if (keep != null && !keep((u0 + u1) * .5f, (v0 + v1) * .5f)) continue;
                Vector3 a = P(u0, v0), b = P(u1, v0), c = P(u1, v1), d = P(u0, v1);
                if ((a - b).sqrMagnitude + (c - d).sqrMagnitude < 1e-12f) continue;
                var p = Of(m); int q = p.v.Count;
                if (flip) Quad(m, d, c, b, a); else Quad(m, a, b, c, d);
                if (p.v.Count == q) continue;
                var face = p.n[q];
                float[] us = flip ? new[] { u0, u1, u1, u0 } : new[] { u0, u1, u1, u0 }, vs = flip ? new[] { v1, v1, v0, v0 } : new[] { v0, v0, v1, v1 };
                for (int k = 0; k < 4; k++)
                {
                    var n = Nrm(us[k], vs[k]); if (Vector3.Dot(n, face) < 0f) n = -n; p.n[q + k] = n;
                }
            }
    }
    /// <summary>Records the parts (x unit, under parent's world transform) instead of saving meshes.</summary>
    public Transform Build(Transform parent, string name, string assetFolder, bool shadows = false, float unit = 0f)
    {
        var g = new GameObject(name).transform; g.SetParent(parent, false);
        float u = unit > 0f ? unit : K; var q = Swiat.Obrot(g);
        foreach (var m in order)
        {
            var p = parts[m]; if (p.t.Count == 0) continue;
            Zapis.Mesh(m, p.v.Select(v => Swiat.Punkt(g, v * u)).ToArray(), p.n.Select(n => q * n).ToArray(), p.uv.ToArray(), p.t);
        }
        parts.Clear(); order.Clear();
        return g;
    }
    public static void Folder(string dir) { }
    public static void Collider(Transform parent, string name, Vector3 centre, Vector3 size, float yaw = 0f) { }
}
