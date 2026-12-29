using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// LEŻAKI Z LASU NA PLAŻĘ (właściciel 29.12.2026, 17:14, zdjęcie „w lesie”): leżaki, parasole i wieża ratownika stały na zboczu między drzewami, bo w paczce były ustawione na innym kształcie brzegu.
// Każdy komplet (parasol z leżakami obok) przechodzi w całości w najbliższe miejsce, gdzie jest piasek: niska, płaska ziemia, morze do 30 m, żadnego drzewa ani budynku. Co już stoi na plaży, zostaje.
// Przy okazji: jedna bryła na 245 m rysowała się zawsze w całości (115 tys. trójkątów). Teraz są kawałki po 30 m i karta bierze tylko te, które widać.
public static class BraxWyspaLezaki
{
    const string R = "Assets/WyspaZwierzat/"; static readonly Vector3 Poz = new Vector3(700f, -2.59f, -6500f); const float K = 1.2944444f;
    static Terrain te; static List<Vector2> drzewa; static Dictionary<Vector2Int, List<Vector2>> siatkaD;
    static float Wys(float x, float z) { var p = Poz + new Vector3(x, 0f, z) * K; return (te.SampleHeight(p) + te.transform.position.y - Poz.y) / K; }
    static bool Drzewo(float x, float z, float r) { int cx = Mathf.FloorToInt(x / 8f), cz = Mathf.FloorToInt(z / 8f); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (siatkaD.TryGetValue(new Vector2Int(cx + i, cz + j), out var l)) foreach (var d in l) if ((d.x - x) * (d.x - x) + (d.y - z) * (d.y - z) < r * r) return true; return false; }
    static bool Piasek(float x, float z, float odDrzew)
    {
        float h = Wys(x, z); if (h < .75f || h > 2.7f) return false; for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; if (Mathf.Abs(Wys(x + Mathf.Cos(a) * 1.6f, z + Mathf.Sin(a) * 1.6f) - h) > .30f) return false; } if (Drzewo(x, z, odDrzew)) return false;
        for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; for (float r = 6f; r <= 30f; r += 4f) if (Wys(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r) < 0f) return true; } return false;
    }
    static bool Wolne(float x, float z, float r) { var p = Poz + new Vector3(x, Wys(x, z), z) * K; return !Physics.CheckSphere(p + Vector3.up * (r + .35f) * K, r * K, ~0, QueryTriggerInteraction.Ignore); }

    public static string Zrob(Scene s)
    {
        var kor = s.GetRootGameObjects().FirstOrDefault(x => x.name == "Wyspa | modele"); te = s.GetRootGameObjects().Select(x => x.GetComponent<Terrain>()).FirstOrDefault(x => x); if (!kor || !te) return "nie ma wyspy";
        var mf = kor.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(x => x.name == "lezaki_plaza"); if (!mf) return "nie ma leżaków"; var zr = mf.sharedMesh; if (!zr.isReadable) return "siatka leżaków zamknięta"; var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
        siatkaD = new Dictionary<Vector2Int, List<Vector2>>(); { var d = te.terrainData; var pr = d.treePrototypes; foreach (var q in d.treeInstances) { string nz = pr[q.prototypeIndex].prefab ? pr[q.prototypeIndex].prefab.name : ""; if (nz.StartsWith("trawa") || nz.StartsWith("muszl") || nz.StartsWith("kamyk") || nz.StartsWith("liscie")) continue; var p = (te.transform.position + Vector3.Scale(q.position, d.size) - Poz) / K; var c = new Vector2Int(Mathf.FloorToInt(p.x / 8f), Mathf.FloorToInt(p.z / 8f)); if (!siatkaD.TryGetValue(c, out var l)) siatkaD[c] = l = new List<Vector2>(); l.Add(new Vector2(p.x, p.z)); } }
        foreach (var x in kor.GetComponentsInChildren<Transform>(true).Where(x => x.name == "KOL_lezaki_plaza")) x.gameObject.SetActive(false); foreach (var x in s.GetRootGameObjects().Where(x => x.name == "Wyspa | leżaki").ToList()) Object.DestroyImmediate(x); Physics.SyncTransforms();
        // 1. wieża ratownika
        string op = ""; var wi = kor.GetComponentsInChildren<Transform>(true).Where(x => x.name.Contains("wieza_ratownika") && !x.parent.name.Contains("wieza_ratownika")).ToList(); Vector2 wieza = new Vector2(1e6f, 0f);
        if (wi.Count > 0)
        {
            var rr = wi.SelectMany(x => x.GetComponentsInChildren<Renderer>(true)).ToList(); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); var c = (b.center - Poz) / K; wieza = new Vector2(c.x, c.z);
            if (!Piasek(c.x, c.z, 3f)) { foreach (var x in wi) x.gameObject.SetActive(false); Physics.SyncTransforms(); bool jest = false; for (float r = 2f; r < 160f && !jest; r += 2f) for (int i = 0; i < 48 && !jest; i++) { float a = i * Mathf.PI / 24f, x = c.x + Mathf.Cos(a) * r, z = c.z + Mathf.Sin(a) * r; if (!Piasek(x, z, 5f) || Wys(x, z) < 1.2f || !Wolne(x, z, 2.6f)) continue; jest = true; var d = new Vector3(x - c.x, Wys(x, z) - Wys(c.x, c.z), z - c.z) * K; foreach (var y in wi) { y.position += d; EditorUtility.SetDirty(y); } wieza = new Vector2(x, z); op += "wieża o " + r.ToString("0") + " m na " + x.ToString("0") + "," + z.ToString("0") + "; "; } foreach (var x in wi) x.gameObject.SetActive(!x.name.StartsWith("KOL") || true); if (!jest) op += "wieża bez miejsca; "; }
        }
        // 2. rozbiór bryły na pojedyncze rzeczy
        var v = zr.vertices; int n = v.Length; var pl = new Vector3[n]; for (int i = 0; i < n; i++) pl[i] = (mf.transform.TransformPoint(v[i]) - Poz) / K; var rod = new int[n]; for (int i = 0; i < n; i++) rod[i] = i; int Kor(int i) { while (rod[i] != i) { rod[i] = rod[rod[i]]; i = rod[i]; } return i; }
        var tr = new int[zr.subMeshCount][]; for (int k = 0; k < tr.Length; k++) { tr[k] = zr.GetTriangles(k); for (int i = 0; i < tr[k].Length; i += 3) { int a = Kor(tr[k][i]); rod[Kor(tr[k][i + 1])] = a; rod[Kor(tr[k][i + 2])] = a; } } { var m = new Dictionary<Vector3Int, int>(); for (int i = 0; i < n; i++) { var q = Vector3Int.RoundToInt(pl[i] * 500f); if (m.TryGetValue(q, out int j)) rod[Kor(i)] = Kor(j); else m[q] = i; } }
        var gr = new Dictionary<int, Bounds>(); for (int i = 0; i < n; i++) { int k = Kor(i); if (gr.TryGetValue(k, out var b)) { b.Encapsulate(pl[i]); gr[k] = b; } else gr[k] = new Bounds(pl[i], Vector3.zero); }
        { var l = gr.Select(x => (k: x.Key, b: x.Value)).OrderBy(x => x.b.min.x).ToList(); const float o = .05f; for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count && l[j].b.min.x < l[i].b.max.x + o; j++) { var A = l[i].b; var B = l[j].b; if (B.min.z < A.max.z + o && B.max.z > A.min.z - o && B.min.y < A.max.y + o && B.max.y > A.min.y - o) rod[Kor(l[j].k)] = Kor(l[i].k); } }
        var rz = new Dictionary<int, Bounds>(); for (int i = 0; i < n; i++) { int k = Kor(i); if (rz.TryGetValue(k, out var b)) { b.Encapsulate(pl[i]); rz[k] = b; } else rz[k] = new Bounds(pl[i], Vector3.zero); }
        // 3. komplety: to, co stoi obok siebie
        var id = rz.Keys.ToList(); var kp = Enumerable.Range(0, id.Count).ToArray(); int Kk(int i) { while (kp[i] != i) i = kp[i]; return i; } for (int i = 0; i < id.Count; i++) for (int j = i + 1; j < id.Count; j++) { var a = rz[id[i]].center; var b = rz[id[j]].center; if ((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z) < 2.5f * 2.5f) kp[Kk(j)] = Kk(i); }
        var kom = Enumerable.Range(0, id.Count).GroupBy(Kk).Select(g => g.Select(i => id[i]).ToList()).ToList(); var stoi = new List<(Vector2 c, float r)>(); var prz = new Dictionary<int, Vector3>(); int zostaly = 0, przeszly = 0, bez = 0; float naj = 0f;
        (Vector2 c, float r) Srodek(List<int> l) { var b = rz[l[0]]; foreach (int q in l) b.Encapsulate(rz[q]); return (new Vector2(b.center.x, b.center.z), new Vector2(b.extents.x, b.extents.z).magnitude); }
        var zle = new List<List<int>>(); foreach (var l in kom) { var (c, r) = Srodek(l); if (l.All(q => Piasek(rz[q].center.x, rz[q].center.z, 1.6f))) { zostaly++; stoi.Add((c, r)); foreach (int q in l) prz[q] = new Vector3(0f, 0f, 0f); } else zle.Add(l); }
        foreach (var l in zle)
        {
            var (c, r) = Srodek(l); bool jest = false; for (float o = 1f; o < 170f && !jest; o += 1f) for (int i = 0; i < 40 && !jest; i++)
            {
                float a = (i + (o % 2f) * .5f) * Mathf.PI / 20f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * o; var p = c + d; if (!Piasek(p.x, p.y, 2.2f) || (p - wieza).magnitude < r + 5f || stoi.Any(q => (q.c - p).magnitude < q.r + r + .9f) || !Wolne(p.x, p.y, 1.1f)) continue; if (!l.All(q => Piasek(rz[q].center.x + d.x, rz[q].center.z + d.y, 1.8f))) continue;
                jest = true; stoi.Add((p, r)); naj = Mathf.Max(naj, o); foreach (int q in l) { var m = rz[q].center; prz[q] = new Vector3(d.x, Wys(m.x + d.x, m.z + d.y) - Wys(m.x, m.z), d.y); }
            }
            if (jest) przeszly++; else { bez++; foreach (int q in l) prz[q] = new Vector3(0f, -999f, 0f); }      // dla kogo zabrakło plaży, ten znika, zamiast stać w lesie
        }
        // 4. kawałki po 30 m
        var no = zr.normals; var ta = zr.tangents; var uv = zr.uv; var ko = zr.colors32; var gd = new GameObject("Wyspa | leżaki"); SceneManager.MoveGameObjectToScene(gd, s); var czesci = new Dictionary<int, List<int>>(); foreach (int q in id) { if (prz[q].y < -900f) continue; int c = Mathf.FloorToInt((rz[q].center.x + prz[q].x) / 30f); if (!czesci.TryGetValue(c, out var l)) czesci[c] = l = new List<int>(); l.Add(q); }
        const string plik = R + "lezaki_na_plazy.asset"; AssetDatabase.DeleteAsset(plik); Mesh glowna = null; int tros = 0; foreach (var (c, l) in czesci.Select(x => (x.Key, x.Value)))
        {
            var ma = new HashSet<int>(l); var nr = new Dictionary<int, int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector4>(); var U = new List<Vector2>(); var C = new List<Color32>(); var os = new Vector3(c * 30f + 15f, 1.5f, l.Average(q => rz[q].center.z + prz[q].z)); var sub = new List<int>[tr.Length];
            for (int k = 0; k < tr.Length; k++) { sub[k] = new List<int>(); for (int i = 0; i < tr[k].Length; i += 3) { if (!ma.Contains(Kor(tr[k][i]))) continue; for (int j = 0; j < 3; j++) { int q = tr[k][i + j]; if (!nr.TryGetValue(q, out int w)) { nr[q] = w = V.Count; V.Add((pl[q] + prz[Kor(q)] - os) * K); N.Add(mf.transform.TransformDirection(no[q])); if (ta.Length == n) { var t = mf.transform.TransformDirection(ta[q]); T.Add(new Vector4(t.x, t.y, t.z, ta[q].w)); } if (uv.Length == n) U.Add(uv[q]); if (ko.Length == n) C.Add(ko[q]); } sub[k].Add(w); } } }
            var m = new Mesh { name = "leżaki " + c, indexFormat = V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(V); m.SetNormals(N); if (T.Count > 0) m.SetTangents(T); if (U.Count > 0) m.SetUVs(0, U); if (C.Count > 0) m.SetColors(C); var uz = Enumerable.Range(0, tr.Length).Where(k => sub[k].Count > 0).ToList(); m.subMeshCount = uz.Count; for (int k = 0; k < uz.Count; k++) { m.SetTriangles(sub[uz[k]], k); tros += sub[uz[k]].Count / 3; } m.RecalculateBounds(); m.Optimize(); if (!glowna) { glowna = m; AssetDatabase.CreateAsset(m, plik); } else AssetDatabase.AddObjectToAsset(m, plik);
            var go = new GameObject("leżaki " + c); go.transform.SetParent(gd.transform, false); go.transform.position = Poz + os * K; go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = uz.Select(k => k < mats.Length ? mats[k] : mats[0]).ToArray(); mr.shadowCastingMode = ShadowCastingMode.On; var lg = go.AddComponent<LODGroup>(); lg.SetLODs(new[] { new LOD(.012f, new Renderer[] { mr }) }); lg.RecalculateBounds(); GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI & 0 | StaticEditorFlags.OccludeeStatic);
        }
        // 5. zderzenia: słupek parasola i prostokąt leżaka
        var wg = new Dictionary<int, List<int>>(); for (int i = 0; i < n; i++) { int k = Kor(i); if (!wg.TryGetValue(k, out var l)) wg[k] = l = new List<int>(); l.Add(i); } var kz = new GameObject("zderzenia leżaków"); kz.transform.SetParent(gd.transform, false); foreach (int q in id)
        {
            if (prz[q].y < -900f || rz[q].size.magnitude < .5f) continue; var b = rz[q]; var g = new GameObject("k"); g.transform.SetParent(kz.transform, false);
            if (b.size.y > 1.9f) { var d = wg[q].Where(i => pl[i].y < b.min.y + .9f).ToList(); var c = d.Count > 0 ? d.Aggregate(Vector3.zero, (x, i) => x + pl[i]) / d.Count : b.center; g.transform.position = Poz + (new Vector3(c.x, b.center.y, c.z) + prz[q]) * K; var ca = g.AddComponent<CapsuleCollider>(); ca.radius = .10f * K; ca.height = b.size.y * K; }
            else { float sx = 0f, sz = 0f, xx = 0f, zz = 0f, xz = 0f; var l = wg[q]; foreach (int i in l) { sx += pl[i].x; sz += pl[i].z; } sx /= l.Count; sz /= l.Count; foreach (int i in l) { float dx = pl[i].x - sx, dz = pl[i].z - sz; xx += dx * dx; zz += dz * dz; xz += dx * dz; } float a = .5f * Mathf.Atan2(2f * xz, xx - zz); var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var w = new Vector2(-u.y, u.x); float u0 = 1e9f, u1 = -1e9f, w0 = 1e9f, w1 = -1e9f; foreach (int i in l) { var p = new Vector2(pl[i].x, pl[i].z); float pu = Vector2.Dot(p, u), pw = Vector2.Dot(p, w); u0 = Mathf.Min(u0, pu); u1 = Mathf.Max(u1, pu); w0 = Mathf.Min(w0, pw); w1 = Mathf.Max(w1, pw); } var c = u * (u0 + u1) * .5f + w * (w0 + w1) * .5f; g.transform.position = Poz + (new Vector3(c.x, b.min.y + b.size.y * .3f, c.y) + prz[q]) * K; g.transform.rotation = Quaternion.LookRotation(new Vector3(u.x, 0f, u.y)); var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(w1 - w0, b.size.y * .6f, u1 - u0) * K; }
        }
        mf.gameObject.SetActive(false); EditorSceneManager.MarkSceneDirty(s); return "leżaki: kompletów " + kom.Count + ", na plaży było " + zostaly + ", przeniesione " + przeszly + " (najdalej o " + naj.ToString("0") + " m), bez miejsca " + bez + ", rzeczy " + id.Count + ", kawałków " + czesci.Count + ", trójkątów " + tros + "; " + op;
    }
}
