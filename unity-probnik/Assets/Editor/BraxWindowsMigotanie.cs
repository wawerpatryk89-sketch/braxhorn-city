#if BRAX_WINDOWS
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// MIGOTANIE (właściciel 25.12.2026: „całe migotanie z miasta ma zniknąć”). Migoczą dwie powierzchnie leżące w tej samej płaszczyźnie: karta w każdej klatce wybiera inną.
// Narzędzie znajduje w scenach wszystkie takie miejsca (próbki co 6,5 cm, odległość do 4 mm, ten sam zwrot) i odsuwa wierzchnią warstwę o 6 mm w stronę widza.
// Wierzchnia zostaje ta, która już jest wyżej, a przy równych mniejsza (napis na ścianie, dywan na podłodze). Zmienione siatki to kopie w Assets/Windows/Naprawy/Migotanie, oryginały zostają.
public static class BraxWindowsMigotanie
{
    const float Kom = .065f, Tol = .0045f, Odstep = .006f, Limit = .03f, Kaf = 64f; const string Kat = "Assets/Windows/Naprawy/Migotanie";
    static readonly string[] Bez = { "Morze", "Water", "Woda", "Trawa", "Grass", "Drzewo", "Flora", "Lisci", "Kepk", "Leaves", "Billboard", "Skybox", "Promien", "Iskry" };

    struct Tr { public Vector3 a, b, c; public int g, v0, v1, v2; public byte os; public sbyte zn; }
    struct Pr { public int u, v, t; public float d; }
    sealed class Gr { public MeshRenderer r; public MeshFilter f; public int sub; public Material m; public float pole; public Matrix4x4 l2w; public string scena; public bool wolno; }
    sealed class Para { public int a, b; public int n; public double odl; public HashSet<int> trA = new HashSet<int>(), trB = new HashSet<int>(); public Vector3 gdzie; }

    [MenuItem("MIASTO MISTRZÓW/Napraw migotanie (całe miasto)", priority = 40)]
    public static void Cale()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; var raport = new List<string>(); string gl = BraxChampionsExplorer.ScenePath; var dz = BraxChampionsPodzial.Sceny(); int razem = 0;
        try
        {
            var g = EditorSceneManager.OpenScene(gl, OpenSceneMode.Single); razem += Popraw(new[] { g }, raport, "miasto"); EditorSceneManager.SaveScene(g);
            for (int i = 0; i < dz.Length; i++)
            {
                if (EditorUtility.DisplayCancelableProgressBar("Migotanie", Path.GetFileNameWithoutExtension(dz[i]) + "  " + (i + 1) + "/" + dz.Length, (i + 1f) / dz.Length)) break;
                var s = EditorSceneManager.OpenScene(dz[i], OpenSceneMode.Additive); int n = Popraw(new[] { s, g }, raport, s.name); razem += n; if (n > 0) EditorSceneManager.SaveScene(s); EditorSceneManager.CloseScene(s, true); if (i % 8 == 7) { EditorUtility.UnloadUnusedAssetsImmediate(); GC.Collect(); }
            }
            AssetDatabase.SaveAssets();
        }
        finally { EditorUtility.ClearProgressBar(); }
        Directory.CreateDirectory("../pilot"); File.WriteAllLines("../pilot/migotanie.txt", raport); Debug.Log("BRAX_MIGOTANIE gotowe, poprawionych miejsc " + razem + ", raport w pilot/migotanie.txt");
    }
    [MenuItem("MIASTO MISTRZÓW/Napraw migotanie (otwarta scena)", priority = 41)]
    public static void Otwarta() { var r = new List<string>(); int n = Popraw(new[] { SceneManager.GetActiveScene() }, r, SceneManager.GetActiveScene().name); foreach (var l in r.Take(40)) Debug.Log("BRAX_MIGOTANIE " + l); Debug.Log("BRAX_MIGOTANIE poprawionych " + n); }

    /// <summary>pierwsza scena jest poprawiana; pozostałe tylko jako sąsiedztwo (ich siatki się nie zmieniają)</summary>
    public static int Popraw(Scene[] sceny, List<string> raport, string nazwa)
    {
        int wszystkie = 0; for (int runda = 0; runda < 3; runda++)
        {
            var gr = new List<Gr>(); var tr = Zbierz(sceny, gr); if (tr.Length == 0) return wszystkie; var pary = Szukaj(tr, gr, sceny.Length > 1); if (runda == 0) raport.Add(nazwa + ": trójkątów " + tr.Length + ", migoczących par " + pary.Count);
            else raport.Add(nazwa + ": po poprawce " + runda + " zostało " + pary.Count); if (pary.Count == 0) break;
            var ruch = new Dictionary<MeshFilter, Dictionary<int, Vector3>>(); int zrobione = 0;
            foreach (var p in pary)
            {
                var A = gr[p.a]; var B = gr[p.b]; double sr = p.odl / p.n; bool gA = sr < -.0008 || sr <= .0008 && A.pole <= B.pole; if (gA && !A.wolno || !gA && !B.wolno) gA = !gA; var W = gA ? A : B; if (!W.wolno) continue;      // odl > 0: B wyżej
                float ile = Mathf.Clamp(Odstep + (gA ? (float)sr : -(float)sr), .002f, .012f);
                if (!ruch.TryGetValue(W.f, out var d)) ruch[W.f] = d = new Dictionary<int, Vector3>(); var w2l = W.l2w.inverse;
                foreach (int t in gA ? p.trA : p.trB) { var q = tr[t]; var n = Vector3.Cross(q.b - q.a, q.c - q.a).normalized; var l = w2l.MultiplyVector(n * ile); foreach (int v in new[] { q.v0, q.v1, q.v2 }) if (!d.TryGetValue(v, out var stary) || stary.sqrMagnitude < l.sqrMagnitude) d[v] = l; }
                zrobione++; if (runda == 0) raport.Add("   " + p.gdzie.ToString("F1") + "  " + (p.n * Kom * Kom).ToString("F2") + " m²  " + W.r.name + " [" + (W.m ? W.m.name : "-") + "] nad " + (gA ? B : A).r.name + " [" + ((gA ? B : A).m ? (gA ? B : A).m.name : "-") + "]");
            }
            if (zrobione == 0) break; Zapisz(sceny[0], ruch, runda); wszystkie += zrobione;
        }
        return wszystkie;
    }

    static Tr[] Zbierz(Scene[] sceny, List<Gr> gr)
    {
        var l = new List<Tr>(1 << 20); var mats = new List<Material>(); Bounds? zakres = null; bool pierwsza = true;
        foreach (var s in sceny)
        {
            foreach (var korzen in s.GetRootGameObjects())
            {
                var niskie = new HashSet<Renderer>(); foreach (var g in korzen.GetComponentsInChildren<LODGroup>(true)) { var lo = g.GetLODs(); for (int i = 1; i < lo.Length; i++) foreach (var r in lo[i].renderers) if (r && !lo[0].renderers.Contains(r)) niskie.Add(r); }
                foreach (var r in korzen.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!r.enabled || niskie.Contains(r)) continue; if (!pierwsza && zakres.HasValue && !zakres.Value.Intersects(r.bounds)) continue; var f = r.GetComponent<MeshFilter>(); var m = f ? f.sharedMesh : null; if (!m) continue; r.GetSharedMaterials(mats); if (mats.Count == 0) continue;
                    if (mats.All(x => !x || Bez.Any(b => x.shader.name.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0))) continue; if (pierwsza) { if (!zakres.HasValue) zakres = r.bounds; else { var z = zakres.Value; z.Encapsulate(r.bounds); zakres = z; } }
                    using (var dane = MeshUtility.AcquireReadOnlyMeshData(m))
                    {
                        var md = dane[0]; int nv = md.vertexCount; if (nv == 0) continue; var v = new Unity.Collections.NativeArray<Vector3>(nv, Unity.Collections.Allocator.Temp); md.GetVertices(v); var M = r.transform.localToWorldMatrix; bool od = M.determinant < 0f; var w = new Vector3[nv]; for (int i = 0; i < nv; i++) w[i] = M.MultiplyPoint3x4(v[i]); v.Dispose();
                        for (int sm = 0; sm < md.subMeshCount; sm++)
                        {
                            var sd = md.GetSubMesh(sm); if (sd.topology != MeshTopology.Triangles || sd.indexCount < 3) continue; var mat = mats[Mathf.Min(sm, mats.Count - 1)]; if (!mat || Bez.Any(b => mat.shader.name.IndexOf(b, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                            var ix = new Unity.Collections.NativeArray<int>(sd.indexCount, Unity.Collections.Allocator.Temp); md.GetIndices(ix, sm); var G = new Gr { r = r, f = f, sub = sm, m = mat, l2w = M, scena = s.name, wolno = pierwsza }; int nr = gr.Count; gr.Add(G); double pole = 0;
                            for (int i = 0; i + 2 < ix.Length; i += 3)
                            {
                                int i0 = ix[i], i1 = ix[i + 1], i2 = ix[i + 2]; if (od) (i1, i2) = (i2, i1); Vector3 a = w[i0], b = w[i1], c = w[i2], e = Vector3.Cross(b - a, c - a); float p = e.magnitude * .5f; if (p < 2e-4f) continue; pole += p; float ax = Mathf.Abs(e.x), ay = Mathf.Abs(e.y), az = Mathf.Abs(e.z); byte o = (byte)(ax >= ay && ax >= az ? 0 : ay >= az ? 1 : 2);
                                l.Add(new Tr { a = a, b = b, c = c, g = nr, v0 = i0, v1 = i1, v2 = i2, os = o, zn = (sbyte)(e[o] >= 0f ? 1 : -1) });
                            }
                            G.pole = (float)pole; ix.Dispose();
                        }
                    }
                }
            }
            pierwsza = false;
        }
        return l.ToArray();
    }

    static List<Para> Szukaj(Tr[] tr, List<Gr> gr, bool tylkoWolne)
    {
        var kaf = new Dictionary<(int, int, int), List<int>>();
        for (int i = 0; i < tr.Length; i++)
        {
            ref var t = ref tr[i]; int U = (t.os + 1) % 3, V = (t.os + 2) % 3; int u0 = Mathf.FloorToInt(Mathf.Min(t.a[U], Mathf.Min(t.b[U], t.c[U])) / Kaf), u1 = Mathf.FloorToInt(Mathf.Max(t.a[U], Mathf.Max(t.b[U], t.c[U])) / Kaf), v0 = Mathf.FloorToInt(Mathf.Min(t.a[V], Mathf.Min(t.b[V], t.c[V])) / Kaf), v1 = Mathf.FloorToInt(Mathf.Max(t.a[V], Mathf.Max(t.b[V], t.c[V])) / Kaf); if ((long)(u1 - u0 + 1) * (v1 - v0 + 1) > 40000) continue;
            int k = t.os * 2 + (t.zn > 0 ? 1 : 0); for (int u = u0; u <= u1; u++) for (int v = v0; v <= v1; v++) { if (!kaf.TryGetValue((k, u, v), out var q)) kaf[(k, u, v)] = q = new List<int>(); q.Add(i); }
        }
        var wynik = new ConcurrentDictionary<long, Para>(); int nk = Mathf.RoundToInt(Kaf / Kom);
        Parallel.ForEach(kaf, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Max(1, Environment.ProcessorCount - 1) }, para =>
        {
            var lista = para.Value; if (lista.Count < 2) return; int g0 = tr[lista[0]].g; bool rozne = false, wolna = !tylkoWolne; foreach (int i in lista) { if (tr[i].g != g0) rozne = true; if (gr[tr[i].g].wolno) wolna = true; if (rozne && wolna) break; } if (!rozne || !wolna) return;
            int o = para.Key.Item1 / 2, U = (o + 1) % 3, V = (o + 2) % 3; float znak = para.Key.Item1 % 2 == 1 ? 1f : -1f; double bu = para.Key.Item2 * (double)Kaf, bv = para.Key.Item3 * (double)Kaf, kom = Kaf / nk;
            // w paśmie 16 wierszy naraz, żeby lista próbek została mała
            for (int pas = 0; pas < nk; pas += 32)
            {
                var pr = new List<Pr>(4096); int pasK = Mathf.Min(nk, pas + 32);
                foreach (int i in lista)
                {
                    var t = tr[i]; double ax = t.a[U] - bu, ay = t.a[V] - bv, bx = t.b[U] - bu, by = t.b[V] - bv, cx = t.c[U] - bu, cy = t.c[V] - bv, D = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (Math.Abs(D) < 1e-10) continue;
                    double mn = Math.Min(ay, Math.Min(by, cy)), mx = Math.Max(ay, Math.Max(by, cy)); int y0 = Math.Max(pas, (int)Math.Ceiling(mn / kom - .5)), y1 = Math.Min(pasK - 1, (int)Math.Floor(mx / kom - .5));
                    for (int y = y0; y <= y1; y++)
                    {
                        double Y = (y + .5) * kom, lo = 1e18, hi = -1e18; void Kr(double x0, double p0, double x1_, double p1) { if (p0 <= Y && p1 > Y || p1 <= Y && p0 > Y) { double x = x0 + (Y - p0) / (p1 - p0) * (x1_ - x0); if (x < lo) lo = x; if (x > hi) hi = x; } } Kr(ax, ay, bx, by); Kr(bx, by, cx, cy); Kr(cx, cy, ax, ay); if (hi < lo) continue;
                        int xa = Math.Max(0, (int)Math.Ceiling(lo / kom - .5)), xb = Math.Min(nk - 1, (int)Math.Floor(hi / kom - .5));
                        for (int x = xa; x <= xb; x++) { double X = (x + .5) * kom, s = ((X - ax) * (cy - ay) - (cx - ax) * (Y - ay)) / D, q = ((bx - ax) * (Y - ay) - (X - ax) * (by - ay)) / D; pr.Add(new Pr { u = x, v = y, t = i, d = (float)(t.a[o] + s * (t.b[o] - t.a[o]) + q * (t.c[o] - t.a[o])) }); }
                    }
                }
                if (pr.Count < 2) continue; pr.Sort((x, y) => x.v != y.v ? x.v.CompareTo(y.v) : x.u != y.u ? x.u.CompareTo(y.u) : x.d.CompareTo(y.d));
                for (int i = 0; i < pr.Count; i++) for (int j = i + 1; j < pr.Count && j < i + 6 && pr[j].u == pr[i].u && pr[j].v == pr[i].v && pr[j].d - pr[i].d < Tol; j++)
                {
                    int ga = tr[pr[i].t].g, gb = tr[pr[j].t].g; if (ga == gb || !gr[ga].wolno && !gr[gb].wolno) continue; int a = Math.Min(ga, gb), b = Math.Max(ga, gb); var pa = wynik.GetOrAdd(((long)a << 32) | (uint)b, _ => new Para { a = a, b = b });
                    lock (pa) { pa.n++; float d = (pr[j].d - pr[i].d) * znak; pa.odl += gb == b ? d : -d; pa.trA.Add(ga == a ? pr[i].t : pr[j].t); pa.trB.Add(ga == a ? pr[j].t : pr[i].t); if (pa.n == 1) { var g = Vector3.zero; g[o] = pr[i].d; g[U] = (float)(bu + (pr[i].u + .5) * kom); g[V] = (float)(bv + (pr[i].v + .5) * kom); pa.gdzie = g; } }
                }
            }
        });
        return wynik.Values.Where(p => p.n * Kom * Kom >= Limit).OrderByDescending(p => p.n).ToList();
    }

    static void Zapisz(Scene s, Dictionary<MeshFilter, Dictionary<int, Vector3>> ruch, int runda)
    {
        if (!AssetDatabase.IsValidFolder(Kat)) { Directory.CreateDirectory(Kat); AssetDatabase.Refresh(); } string plik = Kat + "/" + s.name + ".asset"; var kopie = new Dictionary<(Mesh, long), Mesh>(); bool jest = AssetDatabase.LoadMainAssetAtPath(plik);
        foreach (var para in ruch)
        {
            var f = para.Key; var m = f.sharedMesh; long sk = 17; foreach (var q in para.Value.OrderBy(q => q.Key)) unchecked { sk = sk * 1000003 + q.Key * 31 + Mathf.RoundToInt(q.Value.x * 1e6f) * 7 + Mathf.RoundToInt(q.Value.y * 1e6f) * 13 + Mathf.RoundToInt(q.Value.z * 1e6f) * 19; }
            if (!kopie.TryGetValue((m, sk), out var n))
            {
                bool moja = AssetDatabase.GetAssetPath(m) == plik && !kopie.ContainsValue(m); n = UnityEngine.Object.Instantiate(m); n.name = moja ? m.name : m.name + " | bez migotania"; var v = new List<Vector3>(); n.GetVertices(v); if (v.Count != m.vertexCount) { Debug.LogWarning("BRAX_MIGOTANIE nie czytam siatki " + m.name); UnityEngine.Object.DestroyImmediate(n); continue; }
                foreach (var q in para.Value) v[q.Key] += q.Value; n.SetVertices(v); n.RecalculateBounds(); if (!jest) { AssetDatabase.CreateAsset(n, plik); jest = true; } else AssetDatabase.AddObjectToAsset(n, plik); kopie[(m, sk)] = n;
            }
            f.sharedMesh = n; EditorUtility.SetDirty(f); PrefabUtility.RecordPrefabInstancePropertyModifications(f);
        }
        EditorSceneManager.MarkSceneDirty(s); AssetDatabase.SaveAssets();
    }
}
#endif
