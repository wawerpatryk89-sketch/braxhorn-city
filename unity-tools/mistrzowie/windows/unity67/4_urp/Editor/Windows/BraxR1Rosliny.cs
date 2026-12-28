// ZIELEŃ RYNKU I BARTODZIEJÓW NA KARCIE GRAFICZNEJ (właściciel 28.12.2026, 14:56–15:14: „normalne, ładne drzewa”, „żeby nie było pusto”, „podkręcaj na maksa realizm”).
// Miejsca i modele daje wykonawca (rozstawienie_wzorow.json i rozstawienie_trawy.json, przerobione na rosliny_r1.bytes). Rysuje je ten sam program co wyspę: wiatr, światło przez liście, cztery dokładności, zasłanianie.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class BraxR1Rosliny
{
    const string R = "Assets/R1/", MA = R + "_rosliny/";
    static string Skrot(string n) { using (var m = System.Security.Cryptography.MD5.Create()) return string.Concat(m.ComputeHash(Encoding.UTF8.GetBytes(n)).Take(4).Select(x => x.ToString("x2"))); }
    // rodzaj: zasięgi czterech dokładności (m), ile kawałków zostaje (co który), jak rosną
    struct Opis { public float[] odl; public int[] co; public Vector2[] ros; public bool trawa, cien, korona; public Vector4 wiatr; public float kula, przeswit; }
    static Opis Jaki(string n)
    {
        if (n.StartsWith("trawa_brzeg")) return new Opis { odl = new[] { 9f, 22f, 45f, 80f }, co = new[] { 2, 5, 12 }, ros = new[] { new Vector2(1.5f, 1f), new Vector2(2.6f, 1.05f), new Vector2(4.5f, 1.1f) }, trawa = true, przeswit = .7f };
        if (n.StartsWith("trawa")) return new Opis { odl = new[] { 10f, 24f, 50f, 105f }, co = new[] { 3, 8, 22 }, ros = new[] { new Vector2(1.7f, 1f), new Vector2(3.2f, 1.05f), new Vector2(6f, 1.1f) }, trawa = true, przeswit = .7f };
        if (n.StartsWith("liscie")) return new Opis { odl = new[] { 18f, 32f, 48f, 75f }, co = new[] { 2, 4, 9 }, ros = new[] { new Vector2(1.3f, 1f), new Vector2(1.8f, 1f), new Vector2(2.6f, 1f) } };
        if (n.StartsWith("las_paproc")) return new Opis { odl = new[] { 14f, 34f, 70f, 130f }, co = new[] { 2, 5, 12 }, ros = new[] { new Vector2(1.35f, 1.1f), new Vector2(1.9f, 1.2f), new Vector2(2.8f, 1.3f) }, wiatr = new Vector4(.03f, .03f, .012f, 0f), przeswit = .8f };
        if (n.Contains("krzew")) return new Opis { odl = new[] { 18f, 45f, 110f, 320f }, co = new[] { 3, 8, 24 }, ros = new[] { new Vector2(1.5f, 1.5f), new Vector2(2.3f, 2.3f), new Vector2(3.8f, 3.8f) }, cien = true, korona = true, kula = .55f, wiatr = new Vector4(.012f, .02f, .014f, 0f), przeswit = .75f };
        bool las = n.StartsWith("las_"), igl = n.Contains("swierk"); return new Opis { odl = las ? new[] { 22f, 55f, 130f, 1000f } : new[] { 32f, 80f, 190f, 1000f }, co = igl ? new[] { 2, 5, 14 } : new[] { 3, 8, 26 }, ros = igl ? new[] { new Vector2(1.35f, 1.35f), new Vector2(1.95f, 1.95f), new Vector2(3f, 3f) } : new[] { new Vector2(1.55f, 1.55f), new Vector2(2.45f, 2.45f), new Vector2(4.2f, 4.2f) }, cien = true, korona = true, kula = igl ? .45f : .7f, wiatr = igl ? new Vector4(.012f, .010f, .006f, 0f) : new Vector4(.012f, .016f, .016f, 0f), przeswit = igl ? .35f : .85f };
    }
    static bool Lisc(Material m) => m && (m.renderQueue >= 2440 && m.renderQueue < 2900 || m.IsKeywordEnabled("_ALPHATEST_ON"));
    static Texture Barwa(Material m) { foreach (var n in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(n) && m.GetTexture(n)) return m.GetTexture(n); return null; }
    static Material Mat(Material z, string n, Opis o, bool lisc, Bounds kor, float wys)
    {
        string p = MA + n + "_" + Skrot(z.name + (lisc ? "l" : "p")) + ".mat"; var sh = Shader.Find("Braxhorn/WyspaRoslina"); if (!sh) throw new Exception("nie ma shadera WyspaRoslina"); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_MainTex", Barwa(z)); var c = Color.white; foreach (var k in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (z.HasProperty(k)) { c = z.GetColor(k); break; } c.a = 1f; m.SetColor("_Color", c); m.SetFloat("_AlphaClip", lisc ? 1f : 0f); m.SetFloat("_Cutoff", z.HasProperty("alphaCutoff") ? Mathf.Clamp(z.GetFloat("alphaCutoff"), .2f, .6f) : .4f); m.SetFloat("_Relief", 0f); m.SetFloat("_Trawa", o.trawa ? 1f : 0f); m.SetFloat("_Szorstkosc", o.trawa ? .95f : lisc ? .62f : .92f); m.SetFloat("_Przeswit", o.trawa || lisc ? o.przeswit : 0f); m.SetFloat("_Kula", lisc && o.korona ? o.kula : 0f);
        m.SetVector("_Srodek", new Vector4(kor.center.x, kor.center.y, kor.center.z, Mathf.Max(.2f, kor.extents.magnitude * .72f))); m.SetVector("_Wiatr", o.trawa ? new Vector4(.05f, .05f, .02f, wys) : new Vector4(o.wiatr.x, o.wiatr.y, lisc ? o.wiatr.z : 0f, wys)); m.SetFloat("_Cull", o.trawa || lisc ? 0f : 2f); m.renderQueue = o.trawa || !lisc ? 2010 : 2450; m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
    }
    // wszystkie części modelu w jednej siatce, każdy materiał osobną częścią
    static (Mesh m, Material[] mat) Calosc(GameObject g, string n, int lod)
    {
        var fs = g.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh && f.GetComponent<MeshRenderer>() && (lod < 0 || f.name.EndsWith("_LOD" + lod) || f.transform.parent && f.transform.parent.name.EndsWith("_LOD" + lod))).ToList(); if (fs.Count == 0) return (null, null);
        var wg = new Dictionary<Material, List<CombineInstance>>(); foreach (var f in fs) { var ms = f.GetComponent<MeshRenderer>().sharedMaterials; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) { var q = ms[Mathf.Min(i, ms.Length - 1)]; if (!wg.TryGetValue(q, out var l)) wg[q] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = i, transform = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix }); } }
        var cz = wg.Select(w => { var c = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; c.CombineMeshes(w.Value.ToArray(), true, true); return c; }).ToArray(); var m = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(cz.Select(c => new CombineInstance { mesh = c, transform = Matrix4x4.identity }).ToArray(), false, false); foreach (var c in cz) Object.DestroyImmediate(c); m.RecalculateBounds(); return (m, wg.Keys.ToArray());
    }
    // dalsza dokładność: z liści i źdźbeł zostaje co któreś, za to większe; pień i gałęzie sklejane w grubszą siatkę
    static Mesh Dalsza(Mesh z, bool[] lisc, int co, Vector2 ros, int poz)
    {
        var v = z.vertices; var no = z.normals; var uv = z.uv; var w = (Vector3[])v.Clone(); int N = v.Length; var o = new int[N]; for (int i = 0; i < N; i++) o[i] = i; int Z(int i) { while (o[i] != i) { o[i] = o[o[i]]; i = o[i]; } return i; } var tt = Enumerable.Range(0, z.subMeshCount).Select(i => z.GetTriangles(i)).ToArray();
        // te same punkty rozcięte na brzegach (normalne, uv) należą do jednego listka
        var ten = new Dictionary<(int, int, int, int), int>(); for (int s = 0; s < tt.Length; s++) { if (!lisc[s]) continue; foreach (int i in tt[s]) { var k = (s, Mathf.RoundToInt(v[i].x * 2000f), Mathf.RoundToInt(v[i].y * 2000f), Mathf.RoundToInt(v[i].z * 2000f)); if (ten.TryGetValue(k, out int j)) o[Z(i)] = Z(j); else ten[k] = i; } var t = tt[s]; for (int i = 0; i < t.Length; i += 3) { int a = Z(t[i]); o[Z(t[i + 1])] = a; o[Z(t[i + 2])] = a; } }
        var nowe = new List<int>[tt.Length]; for (int s = 0; s < tt.Length; s++)
        {
            var t = tt[s]; var l = nowe[s] = new List<int>(); if (lisc[s])
            {
                var sr = new Dictionary<int, (Vector3 s, int n)>(); var byl = new HashSet<int>(); foreach (int i in t) if (byl.Add(i)) { int k = Z(i); sr.TryGetValue(k, out var e); sr[k] = (e.s + v[i], e.n + 1); } var kol = sr.Keys.OrderBy(k => Mathf.Repeat(Mathf.Sin(k * 12.9898f) * 43758.547f, 1f)).ToList(); var zost = new HashSet<int>(); int nr = 0; foreach (var k in kol) if (nr++ % co == 0) zost.Add(k); if (kol.Count < co * 3) zost = new HashSet<int>(kol);
                foreach (int i in byl) { int k = Z(i); if (!zost.Contains(k) || kol.Count < co * 3) continue; var c = sr[k].s / sr[k].n; var d = v[i] - c; w[i] = c + new Vector3(d.x * ros.x, d.y * ros.y, d.z * ros.x); } for (int i = 0; i < t.Length; i += 3) if (zost.Contains(Z(t[i]))) { l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
            }
            else
            {
                float a = poz == 1 ? .06f : poz == 2 ? .12f : .22f, b = poz == 1 ? .5f : poz == 2 ? 1.4f : 3.5f; var kl = new Dictionary<(int, int, int), int>(); int Q(int i) { var k = (Mathf.FloorToInt(v[i].x / a), Mathf.FloorToInt(v[i].y / b), Mathf.FloorToInt(v[i].z / a)); if (!kl.TryGetValue(k, out int j)) kl[k] = j = i; return j; } for (int i = 0; i < t.Length; i += 3) { int x = Q(t[i]), y = Q(t[i + 1]), q = Q(t[i + 2]); if (x == y || y == q || q == x) continue; l.Add(x); l.Add(y); l.Add(q); }
            }
        }
        // tylko użyte punkty
        var nr2 = new Dictionary<int, int>(); var P = new List<Vector3>(); var NN = new List<Vector3>(); var U = new List<Vector2>(); foreach (var l in nowe) for (int i = 0; i < l.Count; i++) { if (!nr2.TryGetValue(l[i], out int j)) { nr2[l[i]] = j = P.Count; P.Add(w[l[i]]); NN.Add(no.Length > 0 ? no[l[i]] : Vector3.up); U.Add(uv.Length > 0 ? uv[l[i]] : Vector2.zero); } l[i] = j; }
        var m = new Mesh { name = z.name + " " + poz, indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(P); m.SetNormals(NN); m.SetUVs(0, U); m.subMeshCount = nowe.Length; for (int s = 0; s < nowe.Length; s++) m.SetTriangles(nowe[s], s, false); m.RecalculateBounds(); MeshUtility.Optimize(m); return m;
    }
    static Mesh Zapisz(Mesh m, string n) { string p = MA + n + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }
    public static string Zrob(Scene s, Vector3 Poz, float K)
    {
        string f = R + "rosliny_r1.bytes", z = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "pilot", "rosliny_r1.bytes")); if (File.Exists(z)) File.Copy(z, f, true); if (!File.Exists(f)) return "nie ma rosliny_r1.bytes"; Directory.CreateDirectory(MA); var sp = ScriptableObject.CreateInstance<BraxRoslinySpis>(); var rl = new List<BraxRoslinySpis.Rodzaj>(); var szt = new List<Vector4>(1 << 18); var uw = new List<string>(); var opis = new StringBuilder();
        using (var b = new BinaryReader(File.OpenRead(f)))
        {
            int ile = b.ReadInt32(); for (int r = 0; r < ile; r++)
            {
                string plik = Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32())); int il = b.ReadInt32(); var l = new float[il * 5]; for (int i = 0; i < l.Length; i++) l[i] = b.ReadSingle(); string n = Path.GetFileNameWithoutExtension(plik); var gl = AssetDatabase.LoadAssetAtPath<GameObject>(R + plik); if (!gl) { uw.Add("brak " + plik); continue; }
                var o = Jaki(n); bool lody = gl.GetComponentsInChildren<Transform>(true).Any(t => t.name.EndsWith("_LOD1")); var c0 = Calosc(gl, n, lody ? 0 : -1); if (!c0.m) { uw.Add("pusty " + n); continue; } string na = (plik.StartsWith("Stary") ? "sr_" : plik.StartsWith("Barto") ? "ba_" : "") + n; var li = c0.mat.Select(Lisc).ToArray(); if (o.trawa || n.StartsWith("liscie")) for (int i = 0; i < li.Length; i++) li[i] = true; var bk = new Bounds(); bool jb = false; var v = c0.m.vertices; for (int i = 0; i < li.Length; i++) if (li[i]) foreach (int q in c0.m.GetTriangles(i)) if (!jb) { bk = new Bounds(v[q], Vector3.zero); jb = true; } else bk.Encapsulate(v[q]); if (!jb) bk = c0.m.bounds;
                float wys = Mathf.Max(.05f, c0.m.bounds.max.y); Material[] M(Material[] q) => q.Select(x => Mat(x, na, o, Lisc(x), bk, wys)).ToArray(); var po = new List<BraxRoslinySpis.Poziom> { new BraxRoslinySpis.Poziom { siatka = Zapisz(c0.m, na + "_0"), mat = M(c0.mat) } }; for (int i = 1; i < 4; i++) { if (lody) { var c = Calosc(gl, n + " " + i, i); if (c.m) { po.Add(new BraxRoslinySpis.Poziom { siatka = Zapisz(c.m, na + "_" + i), mat = M(c.mat) }); continue; } } po.Add(new BraxRoslinySpis.Poziom { siatka = Zapisz(Dalsza(c0.m, li, o.co[i - 1], o.ros[i - 1], i), na + "_" + i), mat = po[0].mat }); }
                var ob = c0.m.bounds; float ra = new Vector3(Mathf.Max(Mathf.Abs(ob.min.x), Mathf.Abs(ob.max.x)), ob.extents.y, Mathf.Max(Mathf.Abs(ob.min.z), Mathf.Abs(ob.max.z))).magnitude; var ro = new BraxRoslinySpis.Rodzaj { nazwa = n, poziomy = po.ToArray(), odl = new Vector4(o.odl[0], o.odl[1], o.odl[2], ra), srodek = ob.center.y, koniec = o.odl[3], pierwszy = szt.Count / 2, ile = il, cien = o.cien };
                for (int i = 0; i < il; i++) { szt.Add(new Vector4(Poz.x + l[i * 5] * K, Poz.y + l[i * 5 + 1] * K, Poz.z + l[i * 5 + 2] * K, l[i * 5 + 4] * K)); szt.Add(new Vector4(l[i * 5 + 3], rl.Count, 0f, 0f)); } rl.Add(ro); opis.Append(na).Append(' ').Append(string.Join("/", po.Select(q => Enumerable.Range(0, q.siatka.subMeshCount).Sum(j => (long)q.siatka.GetIndexCount(j)) / 3))).Append(", ");
            }
        }
        sp.rodzaje = rl.ToArray(); sp.sztuki = szt.ToArray(); string sc = R + "R1_Rosliny.asset"; AssetDatabase.DeleteAsset(sc); AssetDatabase.CreateAsset(sp, sc); foreach (var x in s.GetRootGameObjects().Where(x => x.name == "R1 | rośliny na karcie").ToList()) Object.DestroyImmediate(x); var go = new GameObject("R1 | rośliny na karcie"); SceneManager.MoveGameObjectToScene(go, s); var mm = go.AddComponent<BraxRoslinyMM>(); mm.spis = sp; mm.zasiegCieni = 150f; go.AddComponent<BraxPnieMM>().spis = sp;
        AssetDatabase.SaveAssets(); return "roślin " + szt.Count / 2 + ", rodzajów " + rl.Count + " (trójkąty po dokładnościach: " + opis + ")" + (uw.Count > 0 ? " UWAGI " + string.Join("; ", uw) : "");
    }
}
