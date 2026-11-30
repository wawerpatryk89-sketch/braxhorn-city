// What the generator places, recorded for the preview renderer (podglad.js): quads (the interior kit's planar UVs, as in
// BraxWnetrzaKit), meshes, the owner's models, lights, texts - written as one JSON.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
public static class Zapis
{
    public class Siatka { public Material m; public List<Vector3> v = new List<Vector3>(); public List<Vector3> n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); }
    public static readonly Dictionary<Material, Siatka> Partie = new Dictionary<Material, Siatka>();
    public static readonly List<(string paczka, string nazwa, GameObject o)> Modele = new List<(string, string, GameObject)>();
    public static readonly Dictionary<GameObject, string> Tekstury = new Dictionary<GameObject, string>();   // a model's colour map (the classics' _tekstury)
    public static readonly List<Light> Swiatla = new List<Light>();
    public static readonly List<(string tekst, Vector3 p, float yaw, float h, Material m)> Napisy = new List<(string, Vector3, float, float, Material)>();
    public static Siatka P(Material m) { if (m == null) m = Brak; if (!Partie.TryGetValue(m, out var s)) Partie[m] = s = new Siatka { m = m }; return s; }
    public static readonly Material Brak = new Material { name = "BRAK MATERIAŁU", color = Color.magenta };

    static Vector2 Planar(Vector3 p, Vector3 n)
    {
        float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
        if (ay >= ax && ay >= az) return new Vector2(p.x, p.z);
        if (ax >= az) return new Vector2(p.z * Mathf.Sign(n.x), p.y);
        return new Vector2(-p.x * Mathf.Sign(n.z), p.y);
    }
    public static void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2[] uv = null, bool dwa = false)
    {
        var nrm = Vector3.Cross(b - a, c - a).normalized; var s = P(m); int k = s.v.Count;
        s.v.AddRange(new[] { a, b, c, d }); for (int i = 0; i < 4; i++) s.n.Add(nrm);
        s.uv.AddRange(uv ?? new[] { Planar(a, nrm), Planar(b, nrm), Planar(c, nrm), Planar(d, nrm) });
        s.t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        if (dwa) s.t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
    }
    public static void OBox(Material m, Vector3 c, Vector3 sz, Quaternion q, bool bezDna = false)
    {
        Vector3 h = sz * .5f, X = q * new Vector3(h.x, 0, 0), Y = q * new Vector3(0, h.y, 0), Z = q * new Vector3(0, 0, h.z);
        Vector3 P0(int sx, int sy, int sz2) => c + X * sx + Y * sy + Z * sz2;
        Quad(m, P0(-1, -1, 1), P0(1, -1, 1), P0(1, 1, 1), P0(-1, 1, 1));
        Quad(m, P0(1, -1, -1), P0(-1, -1, -1), P0(-1, 1, -1), P0(1, 1, -1));
        Quad(m, P0(-1, -1, -1), P0(-1, -1, 1), P0(-1, 1, 1), P0(-1, 1, -1));
        Quad(m, P0(1, -1, 1), P0(1, -1, -1), P0(1, 1, -1), P0(1, 1, 1));
        Quad(m, P0(-1, 1, 1), P0(1, 1, 1), P0(1, 1, -1), P0(-1, 1, -1));
        if (!bezDna) Quad(m, P0(-1, -1, -1), P0(1, -1, -1), P0(1, -1, 1), P0(-1, -1, 1));
    }
    public static void Mesh(Material m, Vector3[] v, Vector3[] n, Vector2[] uv, IList<int> t)
    {
        var s = P(m); int k = s.v.Count; s.v.AddRange(v); s.n.AddRange(n); s.uv.AddRange(uv); foreach (var i in t) s.t.Add(k + i);
    }

    static string F(float f) => float.IsFinite(f) ? f.ToString("0.####", CultureInfo.InvariantCulture) : "0";
    static string V(Vector3 v) => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";
    public static void Zapisz(string plik, float K)
    {
        var sb = new StringBuilder(); sb.Append("{\"K\":").Append(F(K)).Append(",\"partie\":[");
        bool pierwszy = true;
        foreach (var s in Partie.Values)
        {
            if (s.t.Count == 0) continue;
            if (!pierwszy) sb.Append(','); pierwszy = false;
            var m = s.m;
            sb.Append("{\"m\":{\"name\":\"").Append(m.name.Replace("\"", "'")).Append("\",\"slug\":").Append(m.slug == null ? "null" : "\"" + m.slug + "\"")
              .Append(",\"tile\":").Append(F(m.tile)).Append(",\"color\":[").Append(F(m.color.r)).Append(',').Append(F(m.color.g)).Append(',').Append(F(m.color.b)).Append(',').Append(F(m.color.a))
              .Append("],\"emission\":[").Append(F(m.emission.r)).Append(',').Append(F(m.emission.g)).Append(',').Append(F(m.emission.b)).Append("],\"transparent\":").Append(m.transparent ? "true" : "false")
              .Append(",\"roughness\":").Append(F(m.roughness)).Append(",\"metallic\":").Append(F(m.metallic)).Append("},");
            sb.Append("\"v\":[").Append(string.Join(",", s.v.Select(p => F(p.x) + "," + F(p.y) + "," + F(p.z)))).Append("],");
            sb.Append("\"n\":[").Append(string.Join(",", s.n.Select(p => F(p.x) + "," + F(p.y) + "," + F(p.z)))).Append("],");
            sb.Append("\"uv\":[").Append(string.Join(",", s.uv.Select(p => F(p.x) + "," + F(p.y)))).Append("],");
            sb.Append("\"t\":[").Append(string.Join(",", s.t)).Append("]}");
        }
        sb.Append("],\"modele\":[");
        sb.Append(string.Join(",", Modele.Select(x => { var t = x.o.transform; return "{\"paczka\":\"" + x.paczka + "\",\"nazwa\":\"" + x.nazwa + "\",\"p\":" + V(t.position) +
            ",\"q\":[" + F(t.rotation.x) + "," + F(t.rotation.y) + "," + F(t.rotation.z) + "," + F(t.rotation.w) + "],\"s\":" + V(t.localScale) +
            (Tekstury.TryGetValue(x.o, out var tx) ? ",\"tex\":\"" + tx + "\"" : "") + "}"; })));
        sb.Append("],\"swiatla\":[");
        sb.Append(string.Join(",", Swiatla.Select(l => "{\"p\":" + V(l.transform.position) + ",\"i\":" + F(l.intensity) + ",\"r\":" + F(l.range) + ",\"c\":[" + F(l.color.r) + "," + F(l.color.g) + "," + F(l.color.b) + "]}")));
        sb.Append("],\"napisy\":[");
        sb.Append(string.Join(",", Napisy.Select(n => "{\"t\":\"" + n.tekst + "\",\"p\":" + V(n.p) + ",\"yaw\":" + F(n.yaw) + ",\"h\":" + F(n.h) + "}")));
        sb.Append("]}");
        File.WriteAllText(plik, sb.ToString());
    }
}
