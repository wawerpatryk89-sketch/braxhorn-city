// UKRYTA WIOSKA KORAKU (wlasciciel 28.12.2026, 21:55 i 22:03: „schowaj w buszu… posprawdzasz, popoprawiasz, potem je wstawisz”). 41 modeli wykonawcy (galaz miasto-plemie), 7 chat z wnetrzami, palisada, ognisko.
// Krok „zwyspa wioska”: kopiuje modele, wyrownuje ziemie, wycina rosliny z planu, stawia wszystko na gruncie. Potem trzeba zrobic „rosliny” i „karta”. Na mapie gry wioski nie ma i nic o niej nie mowi.
#if UNITY_EDITOR && BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxWyspaWioska
{
    const string R = "Assets/WyspaZwierzat/", KA = R + "Wioska/"; const float K = 1.2944444f, Bok = 2048f, Yaw = -60f, Poziom = 19.05f; const int N = 4097; static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f); static readonly Vector2 Sr = new Vector2(46f, -126f);
    static float F(string x) => float.Parse(x, CultureInfo.InvariantCulture);
    sealed class Rzecz { public string n; public Vector2 p; public float z; public Quaternion q; }
    // Blender (x, y, z) → glTF (x, z, −y) → Unity (−x, z, −y)
    static Vector3 BU(Vector3 b) => new Vector3(-b.x, b.z, -b.y);
    static Quaternion Obrot(float rx, float ry, float rz) { Vector3 Rb(Vector3 v) { float a = rx * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); v = new Vector3(v.x, v.y * c - v.z * s, v.y * s + v.z * c); a = ry * Mathf.Deg2Rad; c = Mathf.Cos(a); s = Mathf.Sin(a); v = new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); a = rz * Mathf.Deg2Rad; c = Mathf.Cos(a); s = Mathf.Sin(a); return new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); } return Quaternion.LookRotation(BU(Rb(new Vector3(0f, -1f, 0f))), BU(Rb(new Vector3(0f, 0f, 1f)))); }
    static float Gl(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    public static string Zrob(Scene s)
    {
        string z = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "paczki", "wioska-koraku", "WioskaKoraku")); if (!Directory.Exists(z)) return "nie ma paczki wioska-koraku"; var te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!te) return "nie ma terenu"; var op = new List<string>();
        Directory.CreateDirectory(KA); int sk = 0; foreach (var f in Directory.GetFiles(Path.Combine(z, "Modele"), "*.glb")) { string c = KA + Path.GetFileName(f); if (Path.GetFileName(f).StartsWith("Pomost") || File.Exists(c) && new FileInfo(c).Length == new FileInfo(f).Length) continue; File.Copy(f, c, true); sk++; } if (sk > 0) AssetDatabase.Refresh(); op.Add("modeli nowych " + sk);
        var glb = Directory.GetFiles(KA, "*.glb").Select(x => x.Replace('\\', '/')).OrderBy(x => x).ToArray(); op.Add(BraxWyspaWyglad.ObrazyZ(glb)); var yv = Quaternion.Euler(0f, Yaw, 0f); var li = new List<Rzecz>();
        foreach (var l in File.ReadAllLines(Path.Combine(z, "Rozmieszczenie.csv")).Skip(1).Select(x => x.Trim().Split(';')).Where(x => x.Length == 7)) { if (l[0] == "Pomost") continue; /* tu nie ma wody */ var p = yv * BU(new Vector3(F(l[1]), F(l[2]), 0f)); li.Add(new Rzecz { n = l[0], p = Sr + new Vector2(p.x, p.z), z = F(l[3]), q = yv * Obrot(F(l[4]), F(l[5]), F(l[6])) }); }
        var wym = File.ReadAllLines(Path.Combine(z, "Wykaz.csv")).Skip(1).Select(x => x.Trim().Split(';')).Where(x => x.Length > 5).ToDictionary(x => x[0].Replace(".glb", ""), x => new Vector3(F(x[2]), F(x[3]), F(x[4])));
        op.Add(Ziemia(te, li, wym, out var wys)); op.Add(Rosliny(wys));

        foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | wioska").ToList()) Object.DestroyImmediate(x); var kor = new GameObject("Wyspa | wioska").transform; SceneManager.MoveGameObjectToScene(kor.gameObject, s); kor.position = Poz; kor.localScale = Vector3.one * K;
        // z pliku: trzy poziomy szczegolow i bryly zderzen
        var wz = new Dictionary<string, (Transform[] lod, Transform[] kol)>(); foreach (var g in glb) { string n = Path.GetFileNameWithoutExtension(g); var kr = AssetDatabase.LoadAllAssetsAtPath(g).OfType<GameObject>().Where(x => !x.transform.parent).SelectMany(x => x.GetComponentsInChildren<Transform>(true)).ToList(); var lod = Enumerable.Range(0, 3).Select(i => kr.Where(t => t.name == n + "_LOD" + i).OrderByDescending(t => t.GetComponentsInChildren<MeshFilter>(true).Length).FirstOrDefault(t => t.GetComponentInChildren<MeshFilter>(true))).ToArray(); var kol = kr.Where(t => t.name.StartsWith("KOL_") && t.GetComponent<MeshFilter>()).GroupBy(t => t.name).Select(t => t.First()).ToArray(); wz[n] = (lod, kol); if (lod.Any(x => !x)) op.Add(n + " bez poziomu " + string.Join("/", lod.Select(x => x ? "jest" : "BRAK"))); }
        sklejone.Clear(); int ile = 0, ko = 0, og = 0, nr = 0; long tr = 0; foreach (var r in li)
        {
            if (!wz.TryGetValue(r.n, out var w) || !w.lod[0]) continue; bool chata = r.n.StartsWith("Chata_"), narz = r.n == "Siekiera" || r.n == "Wlocznia" || r.n == "Oscien" || r.n == "Luk" || r.n == "Motyka"; var o = new GameObject(r.n + " " + nr++).transform; o.SetParent(kor, false); float y = wys(r.p); if (r.n == "Palisada" || r.n.StartsWith("Dlubanka")) { var os = r.q * Vector3.right; float y1 = wys(r.p + new Vector2(os.x, os.z) * 1.6f), y2 = wys(r.p - new Vector2(os.x, os.z) * 1.6f); y = Mathf.Min(y, Mathf.Min(y1, y2) + .12f); } o.localPosition = new Vector3(r.p.x, y + r.z, r.p.y); o.localRotation = r.q;
            float zas = chata ? 420f : Mathf.Clamp(wym[r.n].magnitude * 34f, 38f, 300f); var lo = new List<LOD>(); float[] odl = chata ? new[] { 10f, 62f, zas } : new[] { Mathf.Clamp(wym[r.n].magnitude * 3.4f, 5f, 14f), Mathf.Clamp(wym[r.n].magnitude * 11f, 14f, 55f), zas }; var rr = new List<Renderer[]>();
            // jedna siatka na poziom zamiast kilkudziesięciu kawałków; z bliska cień rzuca lżejszy poziom (28.12.2026, 22:46: w wiosce było 20 kl/s)
            for (int i = 0; i < 3; i++)
            {
                if (!w.lod[i]) continue; var (sm, mt) = Sklej(r.n, i, w.lod[i]); if (!sm) continue; var g = new GameObject("LOD" + i); g.transform.SetParent(o, false); g.AddComponent<MeshFilter>().sharedMesh = sm; var m = g.AddComponent<MeshRenderer>(); m.sharedMaterials = mt; m.receiveShadows = true; bool bez = r.n == "Mata" || r.n == "Misa"; var lr = new List<Renderer> { m }; if (i == 0 && w.lod[1] && !bez) { m.shadowCastingMode = ShadowCastingMode.Off; var (s1, m1) = Sklej(r.n, 1, w.lod[1]); var c = new GameObject("cien"); c.transform.SetParent(o, false); c.AddComponent<MeshFilter>().sharedMesh = s1; var cr = c.AddComponent<MeshRenderer>(); cr.sharedMaterials = m1; cr.shadowCastingMode = ShadowCastingMode.ShadowsOnly; lr.Add(cr); } else m.shadowCastingMode = bez || i == 2 && !chata && r.n != "Palisada" ? ShadowCastingMode.Off : ShadowCastingMode.On; if (i == 0) for (int q = 0; q < sm.subMeshCount; q++) tr += sm.GetIndexCount(q) / 3; rr.Add(lr.ToArray());
            }
            var lg = o.gameObject.AddComponent<LODGroup>(); lg.SetLODs(rr.Select(x => new LOD(.5f, x)).ToArray()); lg.RecalculateBounds(); float po = .98f; var ll = new LOD[rr.Count]; for (int i = 0; i < rr.Count; i++) { float h = lg.size * K / (2f * odl[Mathf.Min(i, 2)] * K * Mathf.Tan(30f * Mathf.Deg2Rad)) * Mathf.Max(.5f, QualitySettings.lodBias); h = Mathf.Clamp(h, .001f, po - .004f); po = h; ll[i] = new LOD(h, rr[i]); } lg.SetLODs(ll); lg.RecalculateBounds();
            // zderzenia: sciany osobno, wiec oba wejscia zostaja otwarte; drobiazgow przy ognisku nie da sie zahaczyc noga
            if (!(narz || r.n == "Misa" || r.n == "Garnek" || r.n == "Mata" || r.n == "Wioslo" || r.n == "Maska")) foreach (var k in w.kol) { var g = new GameObject(k.name) { layer = 0 }.transform; g.SetParent(o, false); g.localPosition = k.localPosition; g.localRotation = k.localRotation; g.localScale = k.localScale; g.gameObject.AddComponent<MeshCollider>().sharedMesh = k.GetComponent<MeshFilter>().sharedMesh; ko++; }
            if (r.n == "Palenisko") { var g = new GameObject("ogien"); g.transform.SetParent(o, false); g.transform.localPosition = new Vector3(0f, .22f, 0f); var f = g.AddComponent<BraxOgienMM>(); f.skala = 1.15f; f.zasieg = 13f; og++; }
            if (r.n.StartsWith("Pochodnia")) { var g = new GameObject("plomien"); g.transform.SetParent(o, false); g.transform.localPosition = Vector3.up * (wym[r.n].z - .5f - .10f); var f = g.AddComponent<BraxOgienMM>(); f.pochodnia = true; f.skala = .34f; f.zasieg = 7f; f.swiatlo = og % 2 == 1; og++; }
            GameObjectUtility.SetStaticEditorFlags(o.gameObject, 0); ile++;
        }
        EditorUtility.SetDirty(te); return "wioska: rzeczy " + ile + ", bryl " + ko + ", ognisk i pochodni " + og + ", trojkatow z bliska " + tr / 1000 + " tys. | " + string.Join(" | ", op);
    }

    static readonly Dictionary<string, (Mesh, Material[])> sklejone = new Dictionary<string, (Mesh, Material[])>();
    /// <summary>wszystkie kawałki jednego poziomu w jednej siatce: części z tym samym obrazem łączą się, a odcień drewna albo gliny idzie w kolor punktu</summary>
    static (Mesh, Material[]) Sklej(string n, int lod, Transform zr)
    {
        string kl = n + "_LOD" + lod; if (sklejone.TryGetValue(kl, out var go) && go.Item1) return go; string pl = KA + n + ".glb"; if (!AssetDatabase.IsValidFolder(KA + "Siatki")) AssetDatabase.CreateFolder(KA.TrimEnd('/'), "Siatki"); var grupy = new Dictionary<string, (Material m, List<int> t)>(); var v = new List<Vector3>(); var no = new List<Vector3>(); var ta = new List<Vector4>(); var uv = new List<Vector2>(); var ko = new List<Color32>(); var w0 = zr.worldToLocalMatrix;
        foreach (var mf in zr.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); if (!m || !mr) continue; var M = w0 * mf.transform.localToWorldMatrix; var mv = m.vertices; var mn = m.normals; var mt = m.tangents; var mu = m.uv; for (int q = 0; q < m.subMeshCount; q++)
            {
                var z = mr.sharedMaterials[Mathf.Min(q, mr.sharedMaterials.Length - 1)]; if (!z) continue; var b = BraxWyspaWyglad.Budowlany(pl, z.name) ?? z; Texture T(string p) => b.HasProperty(p) ? b.GetTexture(p) : null; float Fl(string p) => b.HasProperty(p) ? b.GetFloat(p) : 0f; string k = (T("_MainTex") ? T("_MainTex").name : "-") + "|" + (T("_BumpMap") ? T("_BumpMap").name : "-") + "|" + (T("_ARM") ? T("_ARM").name : "-") + "|" + Fl("_Cull") + "|" + Fl("_AlphaClip") + "|" + Fl("_Roughness").ToString("F1", CultureInfo.InvariantCulture); if (!grupy.TryGetValue(k, out var g))
                {
                    string sc = KA + "Siatki/wio_" + Mathf.Abs(Animator.StringToHash(k)) + ".mat"; var nm = AssetDatabase.LoadAssetAtPath<Material>(sc); if (!nm) { nm = new Material(b); AssetDatabase.CreateAsset(nm, sc); } else { nm.shader = b.shader; nm.CopyPropertiesFromMaterial(b); } nm.SetColor("_Color", Color.white); nm.SetFloat("_VertexTint", 1f); nm.enableInstancing = true; EditorUtility.SetDirty(nm); grupy[k] = g = (nm, new List<int>());
                }
                Color32 bar = (b.HasProperty("_Color") ? b.GetColor("_Color") : Color.white).linear; bar.a = 255; var na = new Dictionary<int, int>(); foreach (int i in m.GetTriangles(q)) { if (!na.TryGetValue(i, out int j)) { na[i] = j = v.Count; v.Add(M.MultiplyPoint3x4(mv[i])); no.Add(M.MultiplyVector(mn.Length > i ? mn[i] : Vector3.up).normalized); if (mt.Length > i) { var d = M.MultiplyVector(mt[i]).normalized; ta.Add(new Vector4(d.x, d.y, d.z, mt[i].w)); } else ta.Add(new Vector4(1f, 0f, 0f, 1f)); uv.Add(mu.Length > i ? mu[i] : Vector2.zero); ko.Add(bar); } g.t.Add(j); }
            }
        }
        if (v.Count == 0) return (null, null); var o = new Mesh { name = kl, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; o.SetVertices(v); o.SetNormals(no); o.SetTangents(ta); o.SetUVs(0, uv); o.SetColors(ko); o.subMeshCount = grupy.Count; int gi = 0; foreach (var g in grupy.Values) o.SetTriangles(g.t, gi++); o.RecalculateBounds(); string pa = KA + "Siatki/" + kl + ".asset"; AssetDatabase.DeleteAsset(pa); AssetDatabase.CreateAsset(o, pa); return sklejone[kl] = (o, grupy.Values.Select(g => g.m).ToArray());
    }

    /// <summary>ziemia: osada na rownym, kazda chata na swoim ubitym kawalku; pierwotne wysokosci zostaja w Dane/wioska_teren.bytes, wiec krok mozna powtarzac</summary>
    static string Ziemia(Terrain te, List<Rzecz> li, Dictionary<string, Vector3> wym, out Func<Vector2, float> wys)
    {
        var d = te.terrainData; const int P = 40; int x0 = Mathf.RoundToInt((Sr.x + Bok * .5f - P) * 2f), z0 = Mathf.RoundToInt((Sr.y + Bok * .5f - P) * 2f), n = P * 4 + 1; string pl = R + "Dane/wioska_teren.bytes"; float zak = d.size.y / K, dol = (te.transform.position.y - Poz.y) / K; float[,] h0 = new float[n, n];
        if (File.Exists(pl) && new FileInfo(pl).Length == n * n * 4) using (var b = new BinaryReader(File.OpenRead(pl))) { for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) h0[i, j] = b.ReadSingle(); } else { h0 = d.GetHeights(x0, z0, n, n); using (var b = new BinaryWriter(File.Create(pl))) for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) b.Write(h0[i, j]); }
        var h = new float[n, n]; Vector2 Pl(int i, int j) => new Vector2((x0 + j) * .5f - Bok * .5f, (z0 + i) * .5f - Bok * .5f); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { float a = h0[i, j] * zak + dol, r = (Pl(i, j) - Sr).magnitude, w = 1f - Gl(20.5f, 33f, r); h[i, j] = Mathf.Lerp(a, Poziom + (a - Poziom) * .16f, w); }
        float Wy(Vector2 p) { float x = (p.x + Bok * .5f) * 2f - x0, y = (p.y + Bok * .5f) * 2f - z0; int j = Mathf.Clamp((int)x, 0, n - 2), i = Mathf.Clamp((int)y, 0, n - 2); x = Mathf.Clamp01(x - j); y = Mathf.Clamp01(y - i); return Mathf.Lerp(Mathf.Lerp(h[i, j], h[i, j + 1], x), Mathf.Lerp(h[i + 1, j], h[i + 1, j + 1], x), y); }
        foreach (var c in li.Where(x => x.n.StartsWith("Chata_"))) { var w = wym[c.n]; float hx = w.x * .5f - .5f, hz = w.y * .5f - .5f, sr = Wy(c.p); var od = Quaternion.Inverse(c.q); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var q = Pl(i, j) - c.p; if (q.sqrMagnitude > 144f) continue; var l = od * new Vector3(q.x, 0f, q.y); float dx = Mathf.Max(0f, Mathf.Abs(l.x) - hx), dz = Mathf.Max(0f, Mathf.Abs(l.z) - hz), u = 1f - Gl(.2f, 2.2f, Mathf.Sqrt(dx * dx + dz * dz)); h[i, j] = Mathf.Lerp(h[i, j], sr - .02f, u); } }
        var hh = new float[n, n]; float naj = 0f; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { hh[i, j] = (h[i, j] - dol) / zak; naj = Mathf.Max(naj, Mathf.Abs(hh[i, j] - h0[i, j]) * zak); } d.SetHeights(x0, z0, hh); EditorUtility.SetDirty(d); wys = Wy;
        // trawa i podszyt: na placu i pod chatami nic nie rosnie
        int rd = d.detailResolution, tz = 0, a0 = (int)((Sr.x + Bok * .5f - 24f) * rd / Bok), b0 = (int)((Sr.y + Bok * .5f - 24f) * rd / Bok), m = (int)(48f * rd / Bok); for (int k = 0; k < d.detailPrototypes.Length; k++) { var t = d.GetDetailLayer(a0, b0, m, m, k); for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) { var q = new Vector2((a0 + j + .5f) * Bok / rd - Bok * .5f, (b0 + i + .5f) * Bok / rd - Bok * .5f) - Sr; float r = q.magnitude + Mathf.PerlinNoise(q.x * .3f + 40f, q.y * .3f + 40f) * 3.5f - 1.7f; if (r < 18.5f && t[i, j] > 0) { tz += t[i, j]; t[i, j] = 0; } } d.SetDetailLayer(a0, b0, k, t); }
        return "ziemia zmieniona najwiecej o " + naj.ToString("F2") + " m, kep trawy zdjetych " + tz;
    }
    /// <summary>rosliny w osadzie wypadaja z planu; drzewa tuz za palisada zostaja i kryja ja z gory i z boku</summary>
    static string Rosliny(Func<Vector2, float> wys)
    {
        string pl = R + "Dane/rozmieszczenie_roslin.csv"; var w = File.ReadAllLines(pl); int zd = 0, prz = 0; var wy = new List<string>(w.Length); var we = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward; var kie = new Vector2(we.x, we.z); foreach (var l in w)
        {
            var c = l.Split(';'); if (c.Length != 6 || c[0] == "model") { wy.Add(l); continue; } var q = new Vector2(F(c[1]), F(c[3])) - Sr; float r = q.magnitude, dl = Vector2.Dot(q, kie), bo = (q - kie * dl).magnitude; bool drz = c[0].StartsWith("dz_") || c[0].StartsWith("palma"); if (r < (drz ? 22.6f : c[0].StartsWith("krzew") ? 22f : 21.2f) || dl > 0f && dl < 36f && bo < (drz ? 1.7f : 1.15f)) { zd++; continue; } if (r < 34f) { prz++; c[2] = (wys(q + Sr) - (c[0].Contains("skala") ? .22f : .04f)).ToString("F2", CultureInfo.InvariantCulture); wy.Add(string.Join(";", c)); } else wy.Add(l);
        }
        File.WriteAllLines(pl, wy); return "roslin wycietych " + zd + ", zostalo wokol " + prz;
    }
}
#endif
