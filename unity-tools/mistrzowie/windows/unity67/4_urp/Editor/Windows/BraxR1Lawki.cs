using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>ŁAWKI NA RYNKU I BARTODZIEJACH (właściciel 29.12.2026, 01:56: „ławki gdzieś na środku, w przejściach, na osiedlu, koło bloku, na ulicy”). Lista z Dane/lawki_r1.txt: które stoją źle i dokąd mogą pójść (na trawnik przy chodniku, przodem do niego, albo plecami do krawędzi chodnika).
/// Miejsca policzone z nawierzchni modelu, tutaj sprawdzane jeszcze fizyką: nic nie może stać w ławce ani tuż przed nią. Gdy żadne nie jest wolne, ławka znika.</summary>
public static class BraxR1Lawki
{
    const string Lista = "Assets/Editor/Windows/Dane/lawki_r1.txt", Siatki = "Assets/R1/_lawki.asset";
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    public static string Popraw(Transform kor, float K)
    {
        if (!File.Exists(Lista)) return "bez listy ławek"; AssetDatabase.DeleteAsset(Siatki); Mesh skrytka = null; void Zapisz(Mesh m) { if (!skrytka) { skrytka = m; AssetDatabase.CreateAsset(m, Siatki); } else AssetDatabase.AddObjectToAsset(m, Siatki); }
        var drzewa = File.ReadAllLines("Assets/R1/rozstawienie.txt").Select(l => l.Split(' ')).Where(c => c.Length >= 9 && (c[0].Contains("/drzewo") || c[0].Contains("/Conifer"))).Select(c => new Vector2(F(c[1]), F(c[3]))).ToList(); var lawki = kor.GetComponentsInChildren<Transform>(true).Where(t => t.name == "lawka").ToList(); int prz = 0, usu = 0, brak = 0; var bez = new List<string>();
        foreach (var l in File.ReadAllLines(Lista))
        {
            var cz = l.Split('|'); if (cz.Length < 2) continue; var g0 = cz[0].Split(' '); var m0 = new Vector3(F(g0[1]), 0f, F(g0[2])); Transform t = null; float przod = 0f;
            if (g0[0] == "B") t = lawki.Where(q => q).OrderBy(q => Plasko(kor.InverseTransformPoint(q.position), m0)).FirstOrDefault(q => Plasko(kor.InverseTransformPoint(q.position), m0) < .8f);
            else { var kto = kor.GetComponentsInChildren<Transform>(true).FirstOrDefault(q => q.name == (g0[0] == "P" ? "podworko_32a" : "lawki") && q.parent && q.parent.parent == kor); if (kto) t = Wytnij(kto, kor, m0, F(g0[3]), Zapisz, out przod); }
            if (!t) { brak++; bez.Add(g0[0] + " " + g0[1] + " " + g0[2]); continue; }
            t.gameObject.SetActive(false); Physics.SyncTransforms(); bool ok = false;
            foreach (var k in cz[1].Split(' ').Where(x => x.Length > 3))
            {
                var c = k.Split(','); var mk = new Vector3(F(c[0]), 0f, F(c[1])); if (drzewa.Any(d => (d - new Vector2(mk.x, mk.z)).magnitude < 1.5f)) continue; var w = kor.TransformPoint(mk); if (!Physics.Raycast(w + Vector3.up * 2.6f * K, Vector3.down, out var h, 4f * K, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.point.y - kor.position.y) > .5f * K || h.normal.y < .97f) continue;
                var ob = Quaternion.Euler(0f, F(c[2]), 0f); if (Physics.CheckBox(h.point + Vector3.up * .72f * K, new Vector3(1.02f, .48f, .42f) * K, ob, ~0, QueryTriggerInteraction.Ignore) || Physics.CheckBox(h.point + ob * Vector3.forward * 1.15f * K + Vector3.up * .95f * K, new Vector3(.9f, .6f, .55f) * K, ob, ~0, QueryTriggerInteraction.Ignore)) continue;
                t.SetPositionAndRotation(h.point, ob * Quaternion.Euler(0f, -przod, 0f)); ok = true; break;
            }
            if (ok) { t.gameObject.SetActive(true); prz++; Physics.SyncTransforms(); } else { Object.DestroyImmediate(t.gameObject); usu++; }
        }
        AssetDatabase.SaveAssets(); string wy = "ławek przestawionych " + prz + ", usuniętych (brak miejsca) " + usu + ", nieznalezionych " + brak + (bez.Count > 0 ? " (" + string.Join("; ", bez) + ")" : ""); Debug.Log("BRAX_R1 " + wy); return wy;
    }
    static float Plasko(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // jedna ławka wyjęta z siatki całej ulicy: trójkąty leżące w całości w jej obrysie idą do nowego obiektu, reszta zostaje na miejscu (rysowanie i kolizja)
    static Transform Wytnij(Transform zrodlo, Transform kor, Vector3 m, float kat, System.Action<Mesh> zapisz, out float przod)
    {
        przod = 0f; var o = new GameObject("lawka").transform; o.SetParent(zrodlo.parent, false); o.localPosition = m; o.localRotation = Quaternion.Euler(0f, kat, 0f); int czesc = 0; var tyl = Vector3.zero; int ile = 0; bool W(Vector3 q) => Mathf.Abs(q.x) < 1.12f && Mathf.Abs(q.z) < .52f && q.y > -.1f && q.y < 1.5f;
        foreach (var f in zrodlo.GetComponentsInChildren<MeshFilter>(true))
        {
            var s = f.sharedMesh; if (!s) continue; var bo = s.bounds; var r = f.GetComponent<MeshRenderer>(); if (!r) continue; var v = s.vertices; var lo = new Vector3[v.Length]; bool jest = false; for (int i = 0; i < v.Length; i++) { lo[i] = o.InverseTransformPoint(f.transform.TransformPoint(v[i])); jest |= lo[i].y > .06f && W(lo[i]); } if (!jest) continue;
            var n = s.normals; var u = s.uv; var ta = s.tangents; var zost = new List<int[]>(); var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<Vector4>(); var mapa = new Dictionary<int, int>(); var ns = new List<int[]>(); var mt = new List<Material>(); var ma = r.sharedMaterials; var doO = o.worldToLocalMatrix * f.transform.localToWorldMatrix;
            for (int p = 0; p < s.subMeshCount; p++)
            {
                var tr = s.GetTriangles(p); var a = new List<int>(tr.Length); var b = new List<int>();
                for (int i = 0; i < tr.Length; i += 3) { Vector3 x = lo[tr[i]], y = lo[tr[i + 1]], z = lo[tr[i + 2]]; bool moje = W(x) && W(y) && W(z) && Mathf.Max(x.y, Mathf.Max(y.y, z.y)) > .06f; for (int j = 0; j < 3; j++) { int q = tr[i + j]; if (!moje) { a.Add(q); continue; } if (!mapa.TryGetValue(q, out int w)) { mapa[q] = w = nv.Count; nv.Add(lo[q]); nn.Add(n.Length > 0 ? doO.MultiplyVector(n[q]).normalized : Vector3.up); nu.Add(u.Length > 0 ? u[q] : Vector2.zero); if (ta.Length > 0) { var d = doO.MultiplyVector(ta[q]).normalized; nt.Add(new Vector4(d.x, d.y, d.z, ta[q].w)); } } b.Add(w); } }
                zost.Add(a.ToArray()); if (b.Count > 0) { ns.Add(b.ToArray()); mt.Add(ma[Mathf.Min(p, ma.Length - 1)]); }
            }
            if (nv.Count == 0) continue; var re = Object.Instantiate(s); re.name = s.name + " bez ławki"; for (int p = 0; p < zost.Count; p++) re.SetTriangles(zost[p], p, false); re.bounds = bo; zapisz(re); f.sharedMesh = re; foreach (var c in f.GetComponents<MeshCollider>()) if (c.sharedMesh == s) c.sharedMesh = re;
            var nm = new Mesh { name = "lawka " + czesc, indexFormat = nv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; nm.SetVertices(nv); nm.SetNormals(nn); nm.SetUVs(0, nu); if (nt.Count == nv.Count) nm.SetTangents(nt); nm.subMeshCount = ns.Count; for (int p = 0; p < ns.Count; p++) nm.SetTriangles(ns[p], p); nm.RecalculateBounds(); zapisz(nm);
            var g = new GameObject("część " + czesc++); g.transform.SetParent(o, false); g.AddComponent<MeshFilter>().sharedMesh = nm; var gr = g.AddComponent<MeshRenderer>(); gr.sharedMaterials = mt.ToArray(); gr.shadowCastingMode = r.shadowCastingMode; foreach (var q in nv) if (q.y > .62f) { tyl += q; ile++; }
        }
        if (czesc == 0) { Object.DestroyImmediate(o.gameObject); return null; } przod = ile > 0 && tyl.z / ile > .02f ? 180f : 0f; var bc = o.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, .42f, 0f); bc.size = new Vector3(1.8f, .84f, .5f); return o;
    }
}
