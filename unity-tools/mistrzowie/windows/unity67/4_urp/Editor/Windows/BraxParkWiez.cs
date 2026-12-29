// PARK WIEŻOWCÓW: ziemia między wieżami (właściciel 29.12.2026, 17:38: „trzeba oczywiście też chodniki porobić… jakieś dróżki”, 17:44: „fontanna też z życia wzięta”).
// Układ liczy narzędzia/park.py i zapisuje pilot/park.json (metry od środka kwartału). Tu powstają siatki, materiały, lampy świecące nocą, kolizje, woda fontanny i drzewa na karcie graficznej.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxParkWiez
{
    const string O = "Assets/R1/_park/", T = "Assets/R1/_tekstury/", St = "Assets/Statek/Tekstury/";
    [Serializable] class Si { public string nazwa, mat; public float[] v, n, uv; public int[] t; } [Serializable] class Tl { public int[] l; }
    [Serializable] class Wz { public string nazwa; public float[] v, n, uv; public string[] maty; public Tl[] t; } [Serializable] class Pa { public Si[] siatki; public Wz[] wzory; public string[] mebleNazwa; public float[] meble, drzewa; public string maska; public int maskaX, maskaZ; public float[] maskaOd; public float maskaKrok; }
    /// <summary>„r1 fontanna 24”: woda stoi w wybranej sekundzie pokazu (do zdjęć bez gry), „r1 fontanna 0”: płynie</summary>
    public static string Chwila(float s) { int n = 0; foreach (var m in new[] { "strugi", "woda", "blask" }) { var q = AssetDatabase.LoadAssetAtPath<Material>(O + "fontanna_" + m + ".mat"); if (!q) continue; q.SetFloat("_Stoi", s); n++; } return "materiałów " + n + ", chwila " + s; }
    static T0 Zapisz<T0>(T0 o, string n) where T0 : Object { AssetDatabase.DeleteAsset(O + n); AssetDatabase.CreateAsset(o, O + n); return o; }
    static Vector3[] V3(float[] a) { var o = new Vector3[a.Length / 3]; for (int i = 0; i < o.Length; i++) o[i] = new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]); return o; }
    static Vector2[] V2(float[] a) { var o = new Vector2[a.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new Vector2(a[i * 2], a[i * 2 + 1]); return o; }

    static Material Mat(string n, string kolor, string norm, string orm, Color barwa, float chrop, float metal, float relief = 1f, Color? swieci = null)
    {
        var m = new Material(Shader.Find("Braxhorn/ChampionsPBR")) { name = "park " + n, enableInstancing = true }; Texture X(string p) { if (p == null) return null; var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); if (!t) throw new Exception("nie ma " + p); return t; }
        if (kolor != null) m.SetTexture("_MainTex", X(kolor)); if (norm != null) { m.SetTexture("_BumpMap", X(norm)); m.SetFloat("_NormalEncoding", 1f); m.SetFloat("_BumpScale", relief); } else m.SetFloat("_BumpScale", 0f); if (orm != null) { m.SetTexture("_ARM", X(orm)); m.SetFloat("_UseARMForAO", 1f); }
        m.SetColor("_Color", barwa); m.SetFloat("_Roughness", chrop); m.SetFloat("_Metallic", metal); m.SetFloat("_VertexTint", 0f); if (swieci.HasValue) m.SetColor("_EmissionColor", swieci.Value); return Zapisz(m, n + ".mat");
    }
    static Dictionary<string, Material> Materialy()
    {
        string R(string n, string c) => T + n + "_" + c + ".jpg"; var d = new Dictionary<string, Material>(); void D(string n, string t, Color c, float ch, float relief = 1f) => d[n] = Mat(n, R(t, "kolor"), R(t, "normal"), R(t, "orm"), c, ch, 0f, relief);
        D("chodnik", "kostka_chodnik", new Color(.80f, .78f, .74f), 1f); D("plac_ciemny", "granit", new Color(.36f, .36f, .375f), 1f); D("kraweznik", "granit", new Color(.80f, .80f, .79f), 1f); D("granit_czarny", "granit", new Color(.115f, .115f, .125f), .22f, .12f); D("drewno", "hinoki_planks", new Color(.74f, .52f, .34f), .9f);
        d["trawertyn"] = Mat("trawertyn", St + "Travertine004_kolor.jpg", St + "Travertine004_normalna.jpg", null, new Color(.86f, .82f, .75f), .74f, 0f, .7f);
        d["stal"] = Mat("stal", null, null, null, new Color(.155f, .16f, .165f), .46f, .55f); d["stal_jasna"] = Mat("stal_jasna", null, null, null, new Color(.60f, .61f, .62f), .26f, 1f);
        d["klosz"] = Mat("klosz_dzien", null, null, null, new Color(.80f, .81f, .80f), .34f, 0f); d["klosz_noc"] = Mat("klosz_noc", null, null, null, new Color(1f, .97f, .90f), .34f, 0f, 1f, new Color(3.4f, 3.0f, 2.4f)); return d;
    }
    static GameObject Siatka(Transform r, string n, Mesh m, params Material[] mat) { var g = new GameObject(n); g.transform.SetParent(r, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = mat; return g; }

    public static string Zrob(Transform kor, float K)
    {
        string p = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "park.json")); if (!File.Exists(p)) return "nie ma pilot/park.json"; var pa = JsonUtility.FromJson<Pa>(File.ReadAllText(p)); Directory.CreateDirectory(O); AssetDatabase.Refresh(); var ma = Materialy(); var park = new GameObject("park").transform; park.SetParent(kor, false); var s = kor.gameObject.scene; long tr = 0;
        foreach (var q in pa.siatki)
        {
            var m = new Mesh { name = "park " + q.nazwa, indexFormat = q.v.Length > 190000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = V3(q.v); m.normals = V3(q.n); m.uv = V2(q.uv); m.triangles = q.t; m.RecalculateTangents(); m.RecalculateBounds(); Zapisz(m, q.nazwa.Replace(' ', '_') + ".asset"); var g = Siatka(park, q.nazwa, m, ma[q.mat]); tr += q.t.Length / 3; g.isStatic = false; var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; if (q.mat != "kraweznik") g.AddComponent<MeshCollider>().sharedMesh = m;
        }
        // meble: jeden wzór wiele razy, sklejone po kawałkach 75 × 75 m, żeby procesor miał kilkadziesiąt rysowań, a nie kilkaset
        var wz = pa.wzory.ToDictionary(x => x.nazwa); var kaw = new Dictionary<(int, int, string), (List<Vector3> v, List<Vector3> n, List<Vector2> u, List<int> t)>(); var kol = new GameObject("kolizje").transform; kol.SetParent(park, false); var lampy = new List<GameObject>(); var swiatla = new GameObject("światła").transform; swiatla.SetParent(park, false); Vector3 font = Vector3.zero; int ile = 0;
        for (int i = 0; i < pa.mebleNazwa.Length; i++)
        {
            string n = pa.mebleNazwa[i]; var w = wz[n]; var poz = new Vector3(pa.meble[i * 3], .035f, pa.meble[i * 3 + 1]); if (n == "lampa" || n == "slupek") poz.y = 0f; if (n == "fontanna") { poz.y = 0f; font = poz; } var ob = Quaternion.Euler(0f, pa.meble[i * 3 + 2], 0f); var v = V3(w.v); var no = V3(w.n); var u = V2(w.uv); ile++;
            for (int k = 0; k < w.maty.Length; k++)
            {
                var kl = n == "fontanna" ? (99, 99, w.maty[k]) : (Mathf.FloorToInt((poz.x + 150f) / 75f), Mathf.FloorToInt((poz.z + 150f) / 75f), w.maty[k]); if (!kaw.TryGetValue(kl, out var c)) kaw[kl] = c = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<int>()); var nr = new Dictionary<int, int>();
                foreach (int x in w.t[k].l) { if (!nr.TryGetValue(x, out int y)) { nr[x] = y = c.v.Count; c.v.Add(poz + ob * v[x]); c.n.Add(ob * no[x]); c.u.Add(u[x]); } c.t.Add(y); }
            }
            if (n == "lampa" || n == "slupek" || n == "kosz") { var g = new GameObject(n); g.transform.SetParent(kol, false); g.transform.localPosition = poz; var c = g.AddComponent<CapsuleCollider>(); c.height = n == "lampa" ? 4.6f : n == "kosz" ? 1f : .95f; c.radius = n == "lampa" ? .075f : n == "kosz" ? .21f : .07f; c.center = Vector3.up * c.height * .5f; }
            if (n == "lawka") { var g = new GameObject(n); g.transform.SetParent(kol, false); g.transform.localPosition = poz; g.transform.localRotation = ob; var c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0f, .21f, .03f); c.size = new Vector3(1.9f, .44f, .46f); c = g.AddComponent<BoxCollider>(); c.center = new Vector3(0f, .62f, -.26f); c.size = new Vector3(1.9f, .42f, .12f); }
            if (n == "lampa" || n == "slupek") { var g = new GameObject("światło"); g.transform.SetParent(swiatla, false); g.transform.localPosition = poz + ob * (n == "lampa" ? new Vector3(.62f, 4.46f, 0f) : new Vector3(0f, .70f, 0f)); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = n == "lampa" ? 17f : 5.5f; l.intensity = n == "lampa" ? 1.9f : .95f; l.color = new Color(1f, .93f, .82f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; l.bounceIntensity = 0f; g.SetActive(false); lampy.Add(g); }
        }
        var klosze = new List<Renderer>(); foreach (var e in kaw)
        {
            var c = e.Value; var m = new Mesh { name = "meble " + e.Key, indexFormat = c.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(c.v); m.SetNormals(c.n); m.SetUVs(0, c.u); m.SetTriangles(c.t, 0); m.RecalculateTangents(); m.RecalculateBounds(); bool fo = e.Key.Item1 == 99; string na = (fo ? "fontanna_" : "meble_" + e.Key.Item1 + "_" + e.Key.Item2 + "_") + e.Key.Item3; Zapisz(m, na + ".asset"); var g = Siatka(park, na, m, ma[e.Key.Item3]); tr += c.t.Count / 3;
            if (e.Key.Item3 == "klosz") { klosze.Add(g.GetComponent<Renderer>()); g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; } if (fo && e.Key.Item3 == "granit_czarny") g.AddComponent<MeshCollider>().sharedMesh = m; BraxMiastoR1.Zasieg(g.transform, fo ? 420f : e.Key.Item3 == "drewno" ? 130f : 300f);
        }
        var la = swiatla.gameObject.AddComponent<BraxChampionsLatarnie>(); la.swiatla = lampy.ToArray(); la.klosze = klosze.ToArray(); la.dzien = ma["klosz"]; la.noc = ma["klosz_noc"]; if (!string.IsNullOrEmpty(pa.maska)) { var mt = park.gameObject.AddComponent<BraxMaskaTrawy>(); mt.nx = pa.maskaX; mt.nz = pa.maskaZ; mt.krok = pa.maskaKrok; mt.od = new Vector2(pa.maskaOd[0], pa.maskaOd[1]); mt.bity = Convert.FromBase64String(pa.maska); } string at = Atlanta(kor, ma) + ", " + Muzeum(kor, ma); string fw = Fontanna(park, font); string dw = Drzewa(s, kor, pa.drzewa, K); AssetDatabase.SaveAssets();
        return "park: trójkątów " + tr / 1000 + "k, mebli " + ile + " w " + kaw.Count + " kawałkach, lamp " + lampy.Count + ", " + at + ", " + fw + ", " + dw;
    }

    // PARTER WIEŻY ATLANTA (właściciel 29.12.2026, 18:26: „jakaś siłownia na dworze”). Wykonawca oddał parter bez ścian: podłoga i sufit kończą się na x −27,6…26,6 i z ±45,6, od 0,14 do 5,55 m (pomiar z modelu).
    // Szklana ściana z czarnymi słupkami co 3 m dookoła; przejścia: południe (siłownia, od placu), północ (hol), wschód i zachód (hol, od alejek).
    static string Atlanta(Transform kor, Dictionary<string, Material> ma)
    {
        var a = kor.Find("Wieza_ATLANTA_212m"); if (!a) return "nie ma ATLANTY"; const float X0 = -27.6f, X1 = 26.6f, Z = 45.6f, D = .14f, G = 5.55f, Nad = 2.75f; var v = new List<Vector3>[2]; var no = new List<Vector3>[2]; var u = new List<Vector2>[2]; var t = new List<int>[2]; for (int i = 0; i < 2; i++) { v[i] = new List<Vector3>(); no[i] = new List<Vector3>(); u[i] = new List<Vector2>(); t[i] = new List<int>(); }
        void P(int m, Vector3 c, Vector3 r) { r *= .5f; foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { var x = Mathf.Abs(d.y) > .5f ? Vector3.right : Vector3.up; var y = Vector3.Cross(d, x); int o = v[m].Count; foreach (var (p, q) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { v[m].Add(c + Vector3.Scale(d + x * p + y * q, r)); no[m].Add(d); u[m].Add(new Vector2(p, q)); } var w = new[] { o, o + 1, o + 2, o, o + 2, o + 3 }; if (Vector3.Dot(Vector3.Cross(v[m][o + 1] - v[m][o], v[m][o + 2] - v[m][o]), d) < 0f) w = new[] { o, o + 2, o + 1, o, o + 3, o + 2 }; t[m].AddRange(w); } }
        var kol = new GameObject("ATLANTA parter kolizje").transform; kol.SetParent(a, false); int przejsc = 0;
        void Sciana(Vector3 od, Vector3 doo, params (float s, float w)[] drzwi)
        {
            var kier = (doo - od).normalized; float dl = Vector3.Distance(od, doo); bool wx = Mathf.Abs(kier.x) > .5f; Vector3 R(float wzdl, float wys, float gr) => wx ? new Vector3(wzdl, wys, gr) : new Vector3(gr, wys, wzdl); var brz = new List<(float a, float b, bool d)>(); float s0 = 0f; foreach (var (s, w) in drzwi.OrderBy(q => q.s)) { brz.Add((s0, s - w * .5f, false)); brz.Add((s - w * .5f, s + w * .5f, true)); s0 = s + w * .5f; przejsc++; } brz.Add((s0, dl, false));
            foreach (var (b0, b1, dz) in brz)
            {
                float ile = b1 - b0, dol = dz ? D + Nad : D; if (ile < .05f) continue; var c = od + kier * ((b0 + b1) * .5f); P(0, c + Vector3.up * ((dol + G) * .5f), R(ile, G - dol, .024f)); P(1, c + Vector3.up * (G - .05f), R(ile, .10f, .12f)); P(1, c + Vector3.up * (dol + (dz ? .05f : .06f)), R(ile, dz ? .10f : .12f, .12f)); int n = Mathf.Max(1, Mathf.RoundToInt(ile / 3f)); for (int i = 0; i <= n; i++) { float x = b0 + ile * i / n; P(1, od + kier * x + Vector3.up * ((D + G) * .5f), R(.07f, G - D, .13f)); }
                if (!dz) { P(1, c + Vector3.up * (D + 2.8f), R(ile, .05f, .07f)); var g = new GameObject("szyba"); g.transform.SetParent(kol, false); g.transform.localPosition = c + Vector3.up * ((D + G) * .5f); g.AddComponent<BoxCollider>().size = R(ile, G - D, .14f); }
            }
        }
        float sr = -X0; Sciana(new Vector3(X0, 0f, -Z), new Vector3(X1, 0f, -Z), (sr, 4.2f)); Sciana(new Vector3(X0, 0f, Z), new Vector3(X1, 0f, Z), (sr, 4.2f)); Sciana(new Vector3(X0, 0f, -Z), new Vector3(X0, 0f, Z), (Z + 14f, 3.2f)); Sciana(new Vector3(X1, 0f, -Z), new Vector3(X1, 0f, Z), (Z + 14f, 3.2f));
        Mesh M(int i, string n) { var m = new Mesh { name = n }; m.SetVertices(v[i]); m.SetNormals(no[i]); m.SetUVs(0, u[i]); m.SetTriangles(t[i], 0); m.RecalculateTangents(); m.RecalculateBounds(); return Zapisz(m, n.Replace(' ', '_') + ".asset"); }
        var sz = Mat("szklo_atlanta", null, null, null, new Color(.62f, .72f, .74f, .16f), .05f, 0f); sz.SetFloat("_Transparent", 1f); sz.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); sz.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); sz.SetFloat("_ZWrite", 0f); sz.SetFloat("_Cull", 0f); sz.SetFloat("_ReflectionStrength", .9f); sz.renderQueue = 3000; sz.SetOverrideTag("RenderType", "Transparent"); EditorUtility.SetDirty(sz);
        var gs = Siatka(a, "ATLANTA parter szkło", M(0, "atlanta szklo"), sz); gs.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; var gr = Siatka(a, "ATLANTA parter słupki", M(1, "atlanta slupki"), ma["stal"]); BraxMiastoR1.Zasieg(gr.transform, 420f); BraxMiastoR1.Zasieg(gs.transform, 420f); foreach (var (sz0, sz1) in new[] { (-Z, 2f), (2f, Z) }) { var g = new GameObject("ATLANTA odbicia"); g.transform.SetParent(a, false); g.transform.localPosition = new Vector3((X0 + X1) * .5f, 2.4f, (sz0 + sz1) * .5f); var so = g.AddComponent<ReflectionProbe>(); float K = a.lossyScale.x; so.size = new Vector3(X1 - X0, (G - D), sz1 - sz0) * K; so.center = Vector3.up * ((D + G) * .5f - 2.4f) * K; so.boxProjection = true; so.importance = 20; so.resolution = 256; so.hdr = true; so.shadowDistance = 0f; so.farClipPlane = 160f; so.nearClipPlane = .1f; so.blendDistance = .5f; g.AddComponent<BraxSondaMM>(); }
        return "parter ATLANTY oszklony, przejść " + przejsc;
    }

    // PARTER MUZEUM (właściciel 29.12.2026, 18:41, zdjęcie: listwa, boazeria i ramy obrazów na zewnątrz). Wnętrze od wykonawcy (x ±20,38, z −14,49…14,81) jest większe niż bryła (x −19,2…19,06, z −13,25…12,42), więc wystawało przez ściany.
    // Dookoła staje kamienny parter z cokołem, pilastrami, oknami w ramach i gzymsem, a na nim taras z balustradą do wysokości pierwszego piętra. Portal z drzwiami i wykusz od południa zostają.
    static string Muzeum(Transform kor, Dictionary<string, Material> ma)
    {
        var a = kor.Find("Muzeum_BRAXHORN"); if (!a) return "nie ma muzeum"; const float XZ = -20.75f, XW = 20.75f, ZP = 15.12f, ZD = -14.86f, H = 3.72f; string[] mn = { "kamien", "cokol", "szyba", "rama" }; var v = new List<Vector3>[4]; var no = new List<Vector3>[4]; var u = new List<Vector2>[4]; var t = new List<int>[4]; for (int i = 0; i < 4; i++) { v[i] = new List<Vector3>(); no[i] = new List<Vector3>(); u[i] = new List<Vector2>(); t[i] = new List<int>(); }
        void P(int m, Vector3 c, Vector3 r) { r *= .5f; foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { var x = Mathf.Abs(d.y) > .5f ? Vector3.right : Vector3.up; var y = Vector3.Cross(d, x); int o = v[m].Count; foreach (var (p, q) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { var w = c + Vector3.Scale(d + x * p + y * q, r); v[m].Add(w); no[m].Add(d); u[m].Add((Mathf.Abs(d.y) > .5f ? new Vector2(w.x, w.z) : Mathf.Abs(d.x) > .5f ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y)) / 2.4f); } var tr = new[] { o, o + 1, o + 2, o, o + 2, o + 3 }; if (Vector3.Dot(Vector3.Cross(v[m][o + 1] - v[m][o], v[m][o + 2] - v[m][o]), d) < 0f) tr = new[] { o, o + 2, o + 1, o, o + 3, o + 2 }; t[m].AddRange(tr); } }
        var kol = new GameObject("MUZEUM parter kolizje").transform; kol.SetParent(a, false); int okien = 0;
        // ściana od punktu do punktu, zew = kierunek na zewnątrz; wykusz: bez pilastra na końcu
        void Sciana(Vector3 od, Vector3 doo, Vector3 zew)
        {
            var k = (doo - od).normalized; float dl = Vector3.Distance(od, doo); bool wx = Mathf.Abs(k.x) > .5f; Vector3 R(float l, float h, float g) => wx ? new Vector3(l, h, g) : new Vector3(g, h, l); Vector3 G(float l, float h, float g) => od + k * l + Vector3.up * h + zew * g; int n = Mathf.Max(1, Mathf.RoundToInt(dl / 3.6f)); float pole = dl / n; const float Dol = 1.05f, Gora = 3.05f; float sz = Mathf.Min(1.75f, pole - 1.3f);
            P(1, G(dl * .5f, .22f, -.07f), R(dl + .16f, .66f, .30f)); P(0, G(dl * .5f, .50f + (Dol - .5f) * .5f, -.15f), R(dl, Dol - .5f, .30f)); P(0, G(dl * .5f, (Gora + H) * .5f, -.15f), R(dl, H - Gora, .30f));
            for (int i = 0; i < n; i++) { float s = pole * (i + .5f), mu = (pole - sz) * .5f; P(0, G(s - (sz + mu) * .5f, (Dol + Gora) * .5f, -.15f), R(mu, Gora - Dol, .30f)); P(0, G(s + (sz + mu) * .5f, (Dol + Gora) * .5f, -.15f), R(mu, Gora - Dol, .30f)); P(2, G(s, (Dol + Gora) * .5f, -.22f), R(sz, Gora - Dol, .03f)); P(0, G(s, Dol - .04f, .05f), R(sz + .30f, .10f, .16f)); P(0, G(s, Gora + .10f, .03f), R(sz + .34f, .20f, .08f)); foreach (float q in new[] { -.5f, 0f, .5f }) P(3, G(s + q * (sz - .05f), (Dol + Gora) * .5f, -.18f), R(.05f, Gora - Dol, .06f)); foreach (float q in new[] { Dol + .025f, Dol + 1.35f, Gora - .025f }) P(3, G(s, q, -.18f), R(sz, .05f, .06f)); okien++; }
            for (int i = 0; i <= n; i++) { float s = Mathf.Clamp(pole * i, .24f, dl - .24f); P(0, G(s, (H + .5f) * .5f, .05f), R(.48f, H - .5f, .10f)); P(0, G(s, H - .12f, .08f), R(.58f, .14f, .16f)); P(0, G(s, H + .86f, -.22f), R(.36f, 1.0f, .36f)); }
            P(0, G(dl * .5f, H + .06f, .06f), R(dl + .24f, .14f, .42f)); P(0, G(dl * .5f, H + .22f, .14f), R(dl + .40f, .18f, .58f)); P(0, G(dl * .5f, H + .40f, -.22f), R(dl, .20f, .30f)); P(0, G(dl * .5f, H + 1.24f, -.22f), R(dl, .13f, .32f)); int tr = Mathf.RoundToInt(dl / .34f); for (int i = 0; i < tr; i++) { float s = dl * (i + .5f) / tr; P(0, G(s, H + .84f, -.22f), R(.11f, .70f, .11f)); P(0, G(s, H + .72f, -.22f), R(.16f, .20f, .16f)); }
            var g = new GameObject("ściana"); g.transform.SetParent(kol, false); g.transform.localPosition = G(dl * .5f, (H + 1.3f) * .5f, -.15f); g.AddComponent<BoxCollider>().size = R(dl, H + 1.3f, .40f);
        }
        Sciana(new Vector3(XZ, 0f, ZP), new Vector3(XW, 0f, ZP), Vector3.forward); Sciana(new Vector3(XZ, 0f, ZD), new Vector3(XZ, 0f, ZP), Vector3.left); Sciana(new Vector3(XW, 0f, ZD), new Vector3(XW, 0f, ZP), Vector3.right); Sciana(new Vector3(XZ, 0f, ZD), new Vector3(-5.3f, 0f, ZD), Vector3.back); Sciana(new Vector3(5.1f, 0f, ZD), new Vector3(XW, 0f, ZD), Vector3.back);
        // płyta tarasu od gzymsu do ściany budynku
        void Taras(float x0, float x1, float z0, float z1) { P(1, new Vector3((x0 + x1) * .5f, H + .22f, (z0 + z1) * .5f), new Vector3(x1 - x0, .16f, z1 - z0)); var g = new GameObject("taras"); g.transform.SetParent(kol, false); g.transform.localPosition = new Vector3((x0 + x1) * .5f, H + .22f, (z0 + z1) * .5f); g.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, .16f, z1 - z0); }
        Taras(XZ, XW, 12.0f, ZP); Taras(XZ, -18.6f, ZD, 12.0f); Taras(18.4f, XW, ZD, 12.0f); Taras(-18.6f, 18.4f, ZD, -12.7f);
        ma["muzeum_kamien"] = Mat("muzeum_kamien", T + "sandstone_blocks_08_kolor.jpg", T + "sandstone_blocks_08_normal.jpg", T + "sandstone_blocks_08_orm.jpg", new Color(.76f, .765f, .75f), 1f, 0f); ma["muzeum_cokol"] = Mat("muzeum_cokol", T + "granit_kolor.jpg", T + "granit_normal.jpg", T + "granit_orm.jpg", new Color(.55f, .55f, .55f), 1f, 0f); ma["muzeum_szyba"] = Mat("muzeum_szyba", null, null, null, new Color(.055f, .07f, .08f), .07f, 0f); ma["muzeum_szyba"].SetFloat("_ReflectionStrength", 1f); EditorUtility.SetDirty(ma["muzeum_szyba"]); ma["muzeum_rama"] = Mat("muzeum_rama", null, null, null, new Color(.10f, .13f, .11f), .5f, 0f);
        for (int i = 0; i < 4; i++) { var m = new Mesh { name = "muzeum parter " + mn[i], indexFormat = v[i].Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v[i]); m.SetNormals(no[i]); m.SetUVs(0, u[i]); m.SetTriangles(t[i], 0); m.RecalculateTangents(); m.RecalculateBounds(); Zapisz(m, "muzeum_parter_" + mn[i] + ".asset"); Siatka(a, "bryla parter " + mn[i], m, ma["muzeum_" + mn[i]]); } return "parter muzeum obudowany, okien " + okien;
    }

    // ---------- WODA: strugi, krople i pluski jednej fontanny w jednej siatce; lot liczy karta (Fontanna.shader) ----------
    public sealed class Woda
    {
        readonly System.Random l = new System.Random(353); readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>(), b = new List<Vector2>(); readonly List<Vector4> a = new List<Vector4>(); readonly List<int> t = new List<int>(); public int Dysz, Kropel; const float G = 9.81f; float L() => (float)l.NextDouble();
        public static float Lot(float H, float nizej = 0f) { float v0 = Mathf.Sqrt(2f * G * H); return (v0 + Mathf.Sqrt(v0 * v0 + 2f * G * nizej)) / G; }
        void Pas(Vector3 p, Vector3 bok, float H, float szer, int grupa, float nizej, int odc) { float los = L(); int o = v.Count; for (int i = 0; i <= odc; i++) for (int k = -1; k <= 1; k += 2) { v.Add(p); n.Add(new Vector3(bok.x, H, bok.z)); u.Add(new Vector2(k, i / (float)odc)); a.Add(new Vector4(los, szer, 0f, grupa)); b.Add(new Vector2(0f, nizej)); } for (int i = 0; i < odc; i++) { int q = o + i * 2; t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); } }
        void Kropla(Vector3 p, Vector3 bok, float H, float wielk, int rodzaj, int grupa, float opozn, float nizej) { var x = new Vector4(L(), wielk, rodzaj, grupa); int o = v.Count; foreach (var (h, w) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) }) { v.Add(p); n.Add(new Vector3(bok.x, H, bok.z)); u.Add(new Vector2(h, w)); a.Add(x); b.Add(new Vector2(opozn, nizej)); } t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); Kropel++; }
        Vector3 Rozrzut(float m) { float f = L() * Mathf.PI * 2f, r = Mathf.Sqrt(L()) * m; return new Vector3(Mathf.Cos(f) * r, 0f, Mathf.Sin(f) * r); }
        // struga z dyszy p, spada w punkcie koniec; krople lecą razem z nią i rozbijają się o wodę
        public void Struga(Vector3 p, Vector3 koniec, float H, float szer, int grupa, int kropel, float rozrzut, int pluskow, int odc = 14)
        {
            Dysz++; float niz = Mathf.Max(0f, p.y - koniec.y), T = Lot(H, niz); var bok = new Vector3(koniec.x - p.x, 0f, koniec.z - p.z) / T; Pas(p, bok, H, szer, grupa, niz, odc); for (int i = 0; i < kropel; i++) Kropla(p, bok + Rozrzut(rozrzut), H * (.84f + .2f * L()), szer * (.45f + .8f * L()), 1, grupa, 0f, niz);
            for (int i = 0; i < pluskow; i++) Kropla(new Vector3(koniec.x, Mathf.Min(koniec.y, p.y), koniec.z) + Rozrzut(.10f), Rozrzut(.55f), .05f + .22f * L() * L(), szer * (.25f + .45f * L()), 2, grupa, T, 0f);
        }
        // pieniąca się struga: woda zmieszana z powietrzem, gruby słup i dużo kropel
        public void Piana(Vector3 p, float H, float szer, int grupa, int kropel, float rozrzut, int pluskow) { Dysz++; for (int i = 0; i < 4; i++) { float f = i * Mathf.PI * .5f + .4f; var d = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)); Pas(p + d * szer * .16f, d * rozrzut * .25f, H * (.93f + .05f * i), szer * .55f, grupa, 0f, 12); } float T = Lot(H); for (int i = 0; i < kropel; i++) Kropla(p + Rozrzut(szer * .2f), Rozrzut(rozrzut), H * (.62f + .42f * Mathf.Sqrt(L())), szer * (.22f + .42f * L()), 1, grupa, 0f, 0f); for (int i = 0; i < pluskow; i++) Kropla(p + Rozrzut(rozrzut * T * .8f), Rozrzut(.6f), .05f + .25f * L() * L(), szer * (.12f + .2f * L()), 2, grupa, T * .8f, 0f); }
        public Mesh Siatka(string nazwa) { var m = new Mesh { name = nazwa, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetUVs(1, a); m.SetUVs(2, b); m.SetTriangles(t, 0); float w = 1f, sz = 1f; for (int i = 0; i < v.Count; i++) { w = Mathf.Max(w, v[i].y + n[i].y * 1.1f); sz = Mathf.Max(sz, new Vector2(v[i].x, v[i].z).magnitude + 2.5f); } m.bounds = new Bounds(new Vector3(0f, w * .5f, 0f), new Vector3(sz * 2f, w + .5f, sz * 2f)); return m; }
    }
    static Material WodaMat(string sh, string na, float pokaz) { var q = Shader.Find(sh); if (!q) throw new Exception("nie ma shadera " + sh); var m = new Material(q) { name = na }; m.SetFloat("_Pokaz", pokaz); return Zapisz(m, na + ".mat"); }
    static Mesh Pierscien(string n, float a, float b, float y, int S = 96) { var v = new List<Vector3>(); var no = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i < S; i++) { float f = 2f * Mathf.PI * i / S; var d = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)); v.Add(d * a + Vector3.up * y); v.Add(d * b + Vector3.up * y); no.Add(Vector3.up); no.Add(Vector3.up); int o = i * 2, q = (i + 1) % S * 2; t.AddRange(new[] { o, q + 1, o + 1, o, q, q + 1 }); } var m = new Mesh { name = n }; m.SetVertices(v); m.SetNormals(no); m.SetTriangles(t, 0); m.RecalculateBounds(); return Zapisz(m, n.Replace(' ', '_') + ".asset"); }

    // Podstawa z Nowego Jorku, woda z filmu właściciela: 8 pieniących strug dookoła, 44 łuki do środka, walec z 28 strug i słup. Proporcje zmierzone na klatkach (promień wody = 1: strugi .72, łuki .465, lądują .195, walec .14), wysokości powiększone 1,55 raza, bo dookoła stoją wieżowce.
    static string Fontanna(Transform r, Vector3 poz)
    {
        const float y = .03f; var w = new Woda(); Vector3 Na(float kat, float pr) => new Vector3(Mathf.Cos(kat) * pr, y, Mathf.Sin(kat) * pr); for (int i = 0; i < 8; i++) w.Piana(Na((i + .5f) * Mathf.PI / 4f, 3.35f), 2.45f, .24f, 0, 90, .30f, 26); for (int i = 0; i < 44; i++) { float k = 2f * Mathf.PI * i / 44f; w.Struga(Na(k, 2.30f), Na(k, .98f), 3.10f, .058f, 1, 9, .07f, 9, 16); } for (int i = 0; i < 28; i++) { float k = 2f * Mathf.PI * (i + .5f) / 28f; w.Struga(Na(k, .74f), Na(k, .36f), 6.05f, .070f, 2, 12, .06f, 7, 16); } w.Piana(new Vector3(0f, y, 0f), 9.3f, .34f, 3, 260, .30f, 40);
        var m = Zapisz(w.Siatka("fontanna strugi"), "fontanna_strugi.asset"); var g = Siatka(r, "fontanna strugi", m, WodaMat("Braxhorn/Fontanna", "fontanna_strugi", 1f)); g.transform.localPosition = poz; g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; BraxMiastoR1.Zasieg(g.transform, 380f);
        var mw = WodaMat("Braxhorn/FontannaWoda", "fontanna_woda", 1f); mw.SetTexture("_Fale", AssetDatabase.LoadAssetAtPath<Texture2D>(St + "woda_normalna.jpg")); mw.SetVector("_Kregi", new Vector4(.98f, 2.30f, 3.35f, .34f)); mw.SetFloat("_Zasieg", 5.94f); var w0 = Pierscien("fontanna woda", 0f, 5.94f, y); var gw = Siatka(r, "fontanna woda", w0, mw); gw.transform.localPosition = poz; gw.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; gw.AddComponent<MeshCollider>().sharedMesh = w0; BraxMiastoR1.Zasieg(gw.transform, 420f);
        var gb = Siatka(r, "fontanna blask", Pierscien("fontanna blask", 5.98f, 17f, .042f), WodaMat("Braxhorn/FontannaBlask", "fontanna_blask", 1f)); gb.transform.localPosition = poz; gb.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; BraxMiastoR1.Zasieg(gb.transform, 300f);
        return "fontanna: dysz " + w.Dysz + ", kropel " + w.Kropel + ", trójkątów " + m.triangles.Length / 3;
    }

    // drzewa i krzewy: te same modele co na Starym Rynku, rysowane przez kartę (wiatr, cztery dokładności)
    static string Drzewa(Scene s, Transform kor, float[] dr, float K)
    {
        var zr = AssetDatabase.LoadAssetAtPath<BraxRoslinySpis>("Assets/R1/R1_Rosliny.asset"); if (!zr) return "nie ma R1_Rosliny.asset"; string[] kto = { "drzewo_miejskie", "drzewo_miejskie_4", "lipa_1", "drzewo_miejskie_2", "krzew_1", "krzew_2" }; var sp = ScriptableObject.CreateInstance<BraxRoslinySpis>(); var rl = new List<BraxRoslinySpis.Rodzaj>(); var szt = new List<Vector4>(); string op = "";
        for (int k = 0; k < kto.Length; k++)
        {
            var q = zr.rodzaje.FirstOrDefault(x => x.nazwa == kto[k]); if (q == null) { op += " BRAK " + kto[k]; continue; } int od = szt.Count / 2; for (int i = 0; i < dr.Length; i += 5) if ((int)dr[i + 2] == k) { var p = kor.TransformPoint(new Vector3(dr[i], 0f, dr[i + 1])); szt.Add(new Vector4(p.x, p.y, p.z, dr[i + 4] * K)); szt.Add(new Vector4(dr[i + 3], rl.Count, 0f, 0f)); }
            op += " " + kto[k] + " " + (szt.Count / 2 - od) + " szt. " + (q.srodek * 2f).ToString("F1") + " m,"; rl.Add(new BraxRoslinySpis.Rodzaj { nazwa = q.nazwa, poziomy = q.poziomy, odl = q.odl, srodek = q.srodek, koniec = q.koniec, pierwszy = od, ile = szt.Count / 2 - od, cien = q.cien, sredni = q.sredni, pol = q.pol });
        }
        sp.rodzaje = rl.ToArray(); sp.sztuki = szt.ToArray(); Zapisz(sp, "Park_Rosliny.asset"); var go = new GameObject("Park wieżowców | rośliny na karcie"); SceneManager.MoveGameObjectToScene(go, s); var mm = go.AddComponent<BraxRoslinyMM>(); mm.spis = sp; mm.zasiegCieni = 130f; go.AddComponent<BraxPnieMM>().spis = sp; return "roślin " + szt.Count / 2 + ":" + op;
    }
}
