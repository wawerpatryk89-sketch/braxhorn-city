// The region's helpers the bunker's generator calls, recording into Zapis instead of building Unity assets. Terrain: the
// quad track's hill (BraxChampionsTorKladow.Gora, the same formula) on flat land.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class Podglad { public static string Klasyki = "", Wnetrze = ""; }
public static class BraxClaudeOsiedle { public static float K => 2.33f / 1.80f; }
public static class BraxBuildQuality { public static void Warn(string s) => Console.Error.WriteLine("QUALITY " + s); }
public static class BraxChampionsInteriorLight { public static void Apply(Material m, float a) { } }
public static class BraxChampionsHarbour
{
    public static Material Surface(string id, Color c, float r, float m, Color? e = null, bool t = false)
        => new Material { name = id, color = c, roughness = r, metallic = m, emission = e ?? new Color(0, 0, 0), transparent = t };
}
public static class BraxChampionsFoundation
{
    public static Material SourceMaterial(string id, string slug, float metres, Color tint) => new Material { name = id, slug = slug, tile = metres, color = tint };
    public static Material LibraryMetal(string id, Color tint) => new Material { name = id, slug = "metal_plate", tile = .65f, color = tint, metallic = .9f, roughness = .35f };
    public static Material LibraryMarble(string id, Color tint, float metres) => new Material { name = id, slug = "granite_tile", tile = metres, color = tint };
}
public class BraxChampionsMeshBatch { }
public static class BraxChampionsLetters3D
{
    public static void Build(BraxChampionsMeshBatch b, Transform g, string n, float k) { }
    public static float YawFacing(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
    public static void Text(BraxChampionsMeshBatch b, Material face, Material side, string t, Vector3 p, float yaw, float h, float d, float r, float w)
        => Zapis.Napisy.Add((t, p * BraxClaudeOsiedle.K, yaw, h * BraxClaudeOsiedle.K, face));
}
public static class BraxMiastoAssety
{
    public const string Baza = "";
    static string Plik(string paczka, string plik) => Path.Combine(paczka == "pojazdy_klasyki_01" ? Podglad.Klasyki : Podglad.Wnetrze, plik + ".glb");
    public static GameObject Model(string paczka, string plik) => File.Exists(Plik(paczka, plik)) ? new GameObject(paczka + "/" + plik) : null;
    public static GameObject Postaw(Transform parent, GameObject zrodlo, string nazwa, Vector3 p, float yaw, float skalaRealna = 1f, bool statyczny = true, bool cienie = true)
    {
        if (!zrodlo) return null;
        var o = new GameObject(nazwa); o.transform.position = p; o.transform.rotation = Quaternion.Euler(0, yaw, 0); o.transform.localScale = Vector3.one * (skalaRealna * BraxClaudeOsiedle.K);
        var pp = zrodlo.name.Split('/'); Zapis.Modele.Add((pp[0], pp[1], o));
        return o;
    }
    public static BoxCollider Kolizja(Transform parent, GameObject o, string nazwa, float wezej = 0f) => null;
}
public static class BraxChampionsKlasyki
{
    public const string Paczka = "pojazdy_klasyki_01";
    class M { public string model, typ; public float dlugosc, szerokosc, wysokosc; }
    class Kat { public List<M> modele { get; set; } }
    static Dictionary<string, M> kat;
    static M Get(string n)
    {
        if (kat == null)
        {
            kat = new Dictionary<string, M>();
            var p = Path.Combine(Podglad.Klasyki, "katalog.json");
            if (File.Exists(p))
                using (var d = System.Text.Json.JsonDocument.Parse(File.ReadAllText(p)))
                    foreach (var m in d.RootElement.GetProperty("modele").EnumerateArray())
                        kat[m.GetProperty("model").GetString()] = new M { model = m.GetProperty("model").GetString(), typ = m.GetProperty("typ").GetString(),
                            dlugosc = m.GetProperty("dlugosc").GetSingle(), szerokosc = m.GetProperty("szerokosc").GetSingle(), wysokosc = m.GetProperty("wysokosc").GetSingle() };
        }
        return kat.TryGetValue(n, out var x) ? x : null;
    }
    public static bool Jest => true;
    public static Vector2 Wymiar(string model) { var m = Get(model); return m == null ? Vector2.zero : new Vector2(m.dlugosc, m.szerokosc); }
    public static string Typ(string model) => Get(model)?.typ ?? "";
    static readonly Material auto = new Material { name = "podglad_auto (klasyk bez zmian)", color = new Color(.35f, .36f, .38f), roughness = .4f };
    /// <summary>The real classic from its pack (as BraxChampionsKlasyki.Postaw does: the body, the glass, the wheels at their
    /// hubs, each part scaled K, its colour map from _tekstury); its silhouette only when its files are missing.</summary>
    public static GameObject Postaw(Transform g, string model, Vector3 p, float yaw, bool j = true)
    {
        var m = Get(model); if (m == null) return null; float K = BraxClaudeOsiedle.K, h = m.typ == "motor" ? 1.1f : Mathf.Min(1.5f, m.wysokosc);
        var q = Quaternion.Euler(0, yaw, 0); bool jest = false;
        var kp = Path.Combine(Podglad.Klasyki, "katalog.json");
        using (var d = System.Text.Json.JsonDocument.Parse(File.ReadAllText(kp)))
            foreach (var e in d.RootElement.GetProperty("modele").EnumerateArray())
            {
                if (e.GetProperty("model").GetString() != model) continue;
                string kolor = e.GetProperty("kolor").GetString();
                void Czesc(string plik, Vector3 piv, string tex)
                {
                    if (!File.Exists(Path.Combine(Podglad.Klasyki, plik + ".glb"))) return;
                    var o = new GameObject(plik); o.transform.position = p * K + q * (piv * K); o.transform.rotation = q; o.transform.localScale = Vector3.one * K;
                    Zapis.Modele.Add(("pojazdy_klasyki_01", plik, o)); Zapis.Tekstury[o] = tex; jest = true;
                }
                foreach (var c in e.GetProperty("czesci").EnumerateArray())
                {
                    string n = c.GetProperty("nazwa").GetString(), plik = c.GetProperty("plik").GetString(); var pv = c.GetProperty("pivot");
                    var piv = new Vector3(pv[0].GetSingle(), pv[1].GetSingle(), pv[2].GetSingle());
                    if (n == "korpus") Czesc(plik, Vector3.zero, kolor);
                    else if (n.StartsWith("kolo")) Czesc(plik, piv, c.TryGetProperty("material", out var mk) && mk.GetString() == "kola" ? "kola_kolor" : kolor);
                }
                if (e.TryGetProperty("szyby", out var sz))
                    foreach (var k in new[] { "plik", "otwarte", "ciemne" })
                        if (sz.TryGetProperty(k, out var f)) Czesc(f.GetString(), Vector3.zero, k == "otwarte" ? "@szyba_jasna" : "@szyba");
            }
        // a vehicle's silhouette (its real length, width, height) when its files are not here
        if (!jest) Zapis.OBox(auto, (p + new Vector3(0, h * .5f, 0)) * K, new Vector3(m.szerokosc, h, m.dlugosc) * K, q);
        return new GameObject(model);
    }
}
public static class BraxChampionsTorKladow
{
    static float K => BraxClaudeOsiedle.K;
    internal static Material szuter = BraxChampionsFoundation.SourceMaterial("tor_kladow_szuter", "gravel_ground_01", 3.0f, Color.white),
        beton = BraxChampionsFoundation.SourceMaterial("tor_kladow_beton", "concrete_floor_02", 2.0f, Color.white),
        stal = BraxChampionsHarbour.Surface("tor_kladow_stal", new Color(.55f, .57f, .60f), .35f, .85f),
        czern = BraxChampionsHarbour.Surface("tor_kladow_czern", new Color(.05f, .05f, .055f), .45f, .3f),
        szyba = BraxChampionsHarbour.Surface("tor_kladow_szyba", new Color(.10f, .13f, .16f, .55f), .05f, .1f, null, true),
        led = BraxChampionsHarbour.Surface("tor_kladow_led", new Color(1f, .96f, .88f), .4f, 0f, new Color(2.2f, 2.05f, 1.8f)),
        sciolka = BraxChampionsFoundation.SourceMaterial("tor_kladow_sciolka", "forest_floor", 2.14f, new Color(.66f, .63f, .58f));
    public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    const float GoraX = -410f, GoraZ = 820f, GoraH = 18f, GoraR = 150f;
    public static float Gora(float x, float z) { float d = Mathf.Sqrt((x - GoraX) * (x - GoraX) + (z - GoraZ) * (z - GoraZ)); return d >= GoraR ? 0f : GoraH * .5f * (1f + Mathf.Cos(Mathf.PI * d / GoraR)); }
    public static float Grunt(float x, float z, out float ziemia, bool bunkier) { ziemia = 0; float h = Gora(x, z); if (bunkier) { float b = BraxChampionsBunkier.Grunt(x, z, h); if (!float.IsNaN(b)) h = b; } return h; }
    public static float Grunt(float x, float z) => Grunt(x, z, out _, true);
    internal static void Zapisz(Transform g, string nazwa, string plik, Vector3[] v, Vector3[] n, Vector2[] uv, List<int> t, Material mat, bool kolizja) => Zapis.Mesh(mat, v, n, uv, t);
}
public static class BraxWnetrzaKit
{
    public static bool Wnetrze; public static float Otoczenie;
    public static void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Zapis.Quad(m, a, b, c, d);
    public static void MM(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool kolizja = false)
        => Zapis.OBox(m, new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (z0 + z1) * .5f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), Quaternion.identity);
    public static void OBox(Material m, Vector3 c, Vector3 s, Quaternion q, bool kolizja = false, bool bezDna = false) => Zapis.OBox(m, c, s, q, bezDna);
    public static void Kolizja(Vector3 c, Vector3 s, Quaternion q) { }
    public static Light Lampa(string nazwa, Vector3 at, float moc, float zasieg, Color? kolor = null)
    {
        var l = new GameObject(nazwa).AddComponent<Light>(); l.transform.position = at; l.intensity = moc; l.range = zasieg; l.color = kolor ?? new Color(1f, .95f, .86f);
        Zapis.Swiatla.Add(l); return l;
    }
}
