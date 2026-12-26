// POPRAWKI W SCENACH MIASTA według listy Assets/Windows/Poprawki/poprawki.txt (robi ją unity-tools/mistrzowie/windows/napisy/zrob.py).
// Każda ma nazwę i robi się tylko raz (zrobione.txt). Przed zapisem kopia sceny idzie do BRAXHORN\Kopie. Oryginalne modele zostają nietknięte: zmieniona siatka jest osobnym plikiem.
//   wytnij  ;; bryła ;; materiał albo * ;; x0 y0 z0 x1 y1 z1      usuwa trójkąty leżące w całości w pudełku (współrzędne miasta)
//   wstaw   ;; rodzic ;; nazwa ;; plik ;; x y z ;; obrót ;; bryła wzorcowa ;; materiał albo *     stawia nową bryłę z tym samym materiałem
//   przesun ;; rzecz ;; dx dy dz        przesunz ;; rzecz ;; dx dy dz ;; tylko gdy z mniejsze niż
//   ukryj   ;; rzecz
//   podmien ;; rzecz ;; plik      nowa bryła liter w miejsce starej: samo znajduje lico i kierunek czytania (porównuje obrys starych liter z nowymi)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class BraxPoprawki
{
    const string Kat = "Assets/Windows/Poprawki/", M = "MIASTO MISTRZÓW/"; static readonly StringBuilder dz = new StringBuilder(); static List<(Transform t, string s)> wsz;
    static float[] L(string s) => s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); static Vector3 V(string s) { var f = L(s); return new Vector3(f[0], f[1], f[2]); }
    [MenuItem(M + "11. Poprawki budynków i napisów", false, 11)] static void Menu() => Debug.Log(Wykonaj());

    static Transform Jeden(string konc, Func<Transform, bool> tez = null)
    {
        var w = wsz.Where(q => q.t && q.s.EndsWith(konc, StringComparison.Ordinal) && (tez == null || tez(q.t))).Select(q => q.t).ToList(); if (w.Count != 1) throw new Exception("„" + konc + "” pasuje do " + w.Count); return w[0];
    }
    public static string Wykonaj()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; dz.Clear(); string zr = Kat + "zrobione.txt"; var gotowe = new HashSet<string>(File.Exists(zr) ? File.ReadAllLines(zr) : new string[0]);
        var lista = File.ReadAllLines(Kat + "poprawki.txt").Where(l => l.Contains(";;")).Select(l => l.Split(new[] { " ;; " }, StringSplitOptions.None)).Where(p => !gotowe.Contains(p[0])).ToList(); int ok = 0, zle = 0;
        foreach (var gr in lista.GroupBy(p => p[1]))
        {
            var sc = AssetDatabase.FindAssets(gr.Key + " t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(q => Path.GetFileNameWithoutExtension(q) == gr.Key); if (sc == null) { dz.AppendLine("BRAK SCENY " + gr.Key); zle += gr.Count(); continue; }
            var s = EditorSceneManager.OpenScene(sc, OpenSceneMode.Single); wsz = s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => (t, BraxWyspy.Sciezka(t))).ToList(); var zrobione = new List<string>();
            foreach (var p in gr) { try { dz.AppendLine(p[0] + ": " + Jedna(p)); zrobione.Add(p[0]); ok++; } catch (Exception e) { dz.AppendLine(p[0] + ": NIE WYSZŁO " + e.Message); zle++; } }
            if (zrobione.Count > 0) { string k = BraxWyspy.Kopia(s); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(s); if (EditorSceneManager.SaveScene(s)) File.AppendAllLines(zr, zrobione); else dz.AppendLine("NIE ZAPISANO " + gr.Key); dz.AppendLine(gr.Key + " zapisana, kopia " + k); }
        }
        wsz = null; string w = "poprawek zrobionych " + ok + ", nieudanych " + zle; dz.AppendLine(w); File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "poprawki_wynik.txt"), dz.ToString()); return w;
    }
    static string Jedna(string[] p)
    {
        switch (p[2])
        {
            case "wytnij": { var f = L(p[5]); return Wytnij(Jeden(p[3], t => t.GetComponent<MeshFilter>()), p[4], new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], f[5]), p[0]); }
            case "wstaw": return Wstaw(p);
            case "przesun": return Przesun(Jeden(p[3]), V(p[4]));
            case "przesunz": { float z = L(p[5])[0]; return Przesun(Jeden(p[3], t => t.position.z < z), V(p[4])); }
            case "podmien": return Podmien(p);
            case "ukryj": Jeden(p[3]).gameObject.SetActive(false); return "ukryte";
        }
        throw new Exception("nie znam " + p[2]);
    }
    static string Przesun(Transform t, Vector3 o)
    {
        var a = t.position; int k = 0; foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsInactive.Include)) { if (c.transform.IsChildOf(t) || c is MeshCollider || c.isTrigger) continue; var b = c.bounds; if (b.size.x > 3f || b.size.z > 3f || new Vector2(b.center.x - a.x, b.center.z - a.z).magnitude > 1.2f || c.GetComponents<Component>().Length > 3) continue; if (c.transform.childCount == 0 && c.GetComponents<Collider>().Length == 1) c.transform.position += o; else if (c is BoxCollider q) q.center += q.transform.InverseTransformVector(o); else if (c is CapsuleCollider w) w.center += w.transform.InverseTransformVector(o); else continue; k++; }
        t.position += o; return a.ToString("F1") + " → " + t.position.ToString("F1") + ", kolizji obok " + k;
    }
    static string Wytnij(Transform t, string mat, Vector3 a, Vector3 b, string id)
    {
        var f = t.GetComponent<MeshFilter>(); var r = t.GetComponent<MeshRenderer>(); var m = f.sharedMesh; var ms = r.sharedMaterials; var l = t.localToWorldMatrix; int usun = 0; using var zr = MeshUtility.AcquireReadOnlyMeshData(m); var s = zr[0]; var poz = new NativeArray<Vector3>(s.vertexCount, Allocator.Temp); s.GetVertices(poz); var w = new bool[s.vertexCount]; for (int i = 0; i < w.Length; i++) { var q = l.MultiplyPoint3x4(poz[i]); w[i] = q.x >= a.x && q.x <= b.x && q.y >= a.y && q.y <= b.y && q.z >= a.z && q.z <= b.z; }
        var ind = new List<int>(); var czesci = new List<(int od, int ile)>(); for (int k = 0; k < s.subMeshCount; k++)
        {
            var op = s.GetSubMesh(k); int od = ind.Count; var ix = new NativeArray<int>(op.indexCount, Allocator.Temp); s.GetIndices(ix, k, true); bool ten = op.topology == MeshTopology.Triangles && (mat == "*" || (k < ms.Length && ms[k] && ms[k].name == mat)); if (op.topology != MeshTopology.Triangles) throw new Exception("część bez trójkątów");
            for (int i = 0; i + 2 < ix.Length; i += 3) { if (ten && w[ix[i]] && w[ix[i + 1]] && w[ix[i + 2]]) { usun++; continue; } ind.Add(ix[i]); ind.Add(ix[i + 1]); ind.Add(ix[i + 2]); } czesci.Add((od, ind.Count - od));
        }
        if (usun == 0) throw new Exception("nic nie leży w pudełku");
        var at = m.GetVertexAttributes(); var cel = Mesh.AllocateWritableMeshData(1); var c = cel[0]; c.SetVertexBufferParams(s.vertexCount, at); for (int k = 0; k < s.vertexBufferCount; k++) { var z = s.GetVertexData<byte>(k); c.GetVertexData<byte>(k).CopyFrom(z); }
        c.SetIndexBufferParams(ind.Count, IndexFormat.UInt32); var iq = c.GetIndexData<uint>(); for (int i = 0; i < ind.Count; i++) iq[i] = (uint)ind[i]; c.subMeshCount = czesci.Count; for (int k = 0; k < czesci.Count; k++) c.SetSubMesh(k, new SubMeshDescriptor(czesci[k].od, czesci[k].ile), MeshUpdateFlags.DontValidateIndices);
        var n = new Mesh { name = m.name }; Mesh.ApplyAndDisposeWritableMeshData(cel, n); n.bindposes = m.bindposes; n.RecalculateBounds(); f.sharedMesh = Plik(n, id); return "wycięte trójkąty " + usun + " z " + t.name;
    }
    static Mesh Plik(Mesh n, string id) { Directory.CreateDirectory(Kat + "Siatki"); string p = Kat + "Siatki/" + id + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(n, p); return n; }
    static Mesh Czytaj(string plik, string nazwa)
    {
        var n = new Mesh { name = nazwa, indexFormat = IndexFormat.UInt32 }; using (var r = new BinaryReader(File.OpenRead(Kat + plik + ".bytes")))
        {
            int i = r.ReadInt32(); var v = new Vector3[i]; var nn = new Vector3[i]; var u = new Vector2[i]; for (int k = 0; k < i; k++) { v[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); nn[k] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); u[k] = new Vector2(r.ReadSingle(), r.ReadSingle()); } n.vertices = v; n.normals = nn; n.uv = u; n.subMeshCount = r.ReadInt32(); for (int g = 0; g < n.subMeshCount; g++) { var t = new int[r.ReadInt32()]; for (int k = 0; k < t.Length; k++) t[k] = r.ReadInt32(); n.SetTriangles(t, g); }
        }
        n.RecalculateTangents(); n.RecalculateBounds(); return n;
    }
    static string Podmien(string[] p)
    {
        var t = Jeden(p[3], q => q.GetComponent<MeshRenderer>() && q.gameObject.activeSelf); var r = t.GetComponent<MeshRenderer>(); var sm = t.GetComponent<MeshFilter>().sharedMesh; if (r.sharedMaterials.Length != 1) throw new Exception("napis ma " + r.sharedMaterials.Length + " materiały"); var n = Czytaj(p[4], t.name); var nv = n.vertices; var l = t.localToWorldMatrix;
        var st = new List<Vector3>(); var si = new List<int>(); using (var zr = MeshUtility.AcquireReadOnlyMeshData(sm)) { var poz = new NativeArray<Vector3>(zr[0].vertexCount, Allocator.Temp); zr[0].GetVertices(poz); for (int i = 0; i < poz.Length; i++) st.Add(l.MultiplyPoint3x4(poz[i])); for (int k = 0; k < zr[0].subMeshCount; k++) { var ix = new NativeArray<int>(zr[0].GetSubMesh(k).indexCount, Allocator.Temp); zr[0].GetIndices(ix, k, true); si.AddRange(ix); } }
        // oś cienka (grubość liter) z rozrzutu punktów w poziomie
        double mx = st.Average(q => (double)q.x), mz = st.Average(q => (double)q.z), xx = 0, zz = 0, xz = 0; foreach (var q in st) { double a = q.x - mx, b = q.z - mz; xx += a * a; zz += b * b; xz += a * b; } double kat = .5 * Math.Atan2(2 * xz, xx - zz); var wz = new Vector3((float)Math.Cos(kat), 0f, (float)Math.Sin(kat)); var no = new Vector3(-wz.z, 0f, wz.x);
        float U0 = st.Min(q => Vector3.Dot(q, wz)), U1 = st.Max(q => Vector3.Dot(q, wz)), G0 = st.Min(q => Vector3.Dot(q, no)), G1 = st.Max(q => Vector3.Dot(q, no)), Y0 = st.Min(q => q.y), Y1 = st.Max(q => q.y); if (G1 - G0 > (U1 - U0) * .2f) throw new Exception("to nie jest płaski napis"); var bo = n.bounds; var sr = wz * ((U0 + U1) / 2f) + no * ((G0 + G1) / 2f);
        // dwie możliwości: lico w stronę no albo −no. Obrys liter (same boki) starych i nowych na kratce co 1/24 wysokości, odległość liczona w obie strony.
        float kr = (Y1 - Y0) / 24f; void Obrys(HashSet<Vector2Int> z, Vector2 a, Vector2 b) { int ile = 1 + (int)((b - a).magnitude / kr * 2f); for (int j = 0; j <= ile; j++) { var c = Vector2.Lerp(a, b, j / (float)ile) / kr; z.Add(new Vector2Int(Mathf.RoundToInt(c.x), Mathf.RoundToInt(c.y))); } }
        var ns = new HashSet<Vector2Int>(); var nn = n.normals; var tr = n.triangles; Vector2 P2(int i) => new Vector2(nv[i].x * (U1 - U0) / bo.size.x, (nv[i].y - bo.min.y) * (Y1 - Y0) / bo.size.y); for (int i = 0; i + 2 < tr.Length; i += 3) if (Mathf.Abs(nn[tr[i]].z) < .1f) for (int k = 0; k < 3; k++) Obrys(ns, P2(tr[i + k]), P2(tr[i + (k + 1) % 3]));
        float Naj(HashSet<Vector2Int> z, Vector2Int c) { for (int d = 0; d < 12; d++) for (int a = -d; a <= d; a++) if (z.Contains(new Vector2Int(c.x + a, c.y - d)) || z.Contains(new Vector2Int(c.x + a, c.y + d)) || z.Contains(new Vector2Int(c.x - d, c.y + a)) || z.Contains(new Vector2Int(c.x + d, c.y + a))) return d; return 12f; }
        float Ocena(Vector3 lico) { var pr = Quaternion.LookRotation(-lico) * Vector3.right; var z = new HashSet<Vector2Int>(); Vector2 S2(int i) => new Vector2(Vector3.Dot(st[i] - sr, pr), st[i].y - Y0); for (int i = 0; i + 2 < si.Count; i += 3) { var nt = Vector3.Cross(st[si[i + 1]] - st[si[i]], st[si[i + 2]] - st[si[i]]).normalized; if (Mathf.Abs(Vector3.Dot(nt, lico)) < .3f) for (int k = 0; k < 3; k++) Obrys(z, S2(si[i + k]), S2(si[i + (k + 1) % 3])); } if (z.Count < 20) throw new Exception("litery bez boków"); return z.Average(c => Naj(ns, c)) + ns.Average(c => Naj(z, c)); }
        float o1 = Ocena(no), o2 = Ocena(-no); if (Mathf.Min(o1, o2) > Mathf.Max(o1, o2) * .93f) throw new Exception("nie wiem, z której strony się czyta (" + o1.ToString("F2") + " i " + o2.ToString("F2") + ")"); var li = o1 < o2 ? no : -no; float gl = bo.size.z;
        var o = new GameObject(t.name + " (nowy)"); o.layer = t.gameObject.layer; var m = sr - li * ((G1 - G0) / 2f); o.transform.SetPositionAndRotation(new Vector3(m.x, (Y0 + Y1) / 2f - bo.center.y, m.z), Quaternion.LookRotation(-li)); o.transform.SetParent(t.parent, true); o.transform.SetSiblingIndex(t.GetSiblingIndex() + 1);
        o.AddComponent<MeshFilter>().sharedMesh = Plik(n, p[0]); var w = o.AddComponent<MeshRenderer>(); w.sharedMaterials = r.sharedMaterials; w.shadowCastingMode = r.shadowCastingMode; w.receiveShadows = r.receiveShadows; w.renderingLayerMask = r.renderingLayerMask; GameObjectUtility.SetStaticEditorFlags(o, GameObjectUtility.GetStaticEditorFlags(t.gameObject));
        foreach (var g in t.GetComponentsInParent<LODGroup>(true)) { var lo = g.GetLODs(); bool z = false; foreach (var q in lo) for (int i = 0; i < q.renderers.Length; i++) if (q.renderers[i] == r) { q.renderers[i] = w; z = true; } if (z) g.SetLODs(lo); }
        t.gameObject.SetActive(false); return "nowe litery, lico " + li.ToString("F2") + ", zgodność " + Mathf.Min(o1, o2).ToString("F2") + " (druga strona " + Mathf.Max(o1, o2).ToString("F2") + "), wymiar " + bo.size.ToString("F2") + " zamiast " + (U1 - U0).ToString("F2") + " × " + (Y1 - Y0).ToString("F2");
    }
    static string Wstaw(string[] p)
    {
        var rod = Jeden(p[3]); var wz = Jeden(p[8], t => t.GetComponent<MeshRenderer>()); var ms = wz.GetComponent<MeshRenderer>().sharedMaterials; var m = p[9] == "*" ? ms[0] : ms.FirstOrDefault(q => q && q.name == p[9]); if (!m) throw new Exception("brak materiału " + p[9]);
        var n = Czytaj(p[5], p[4]); var o = new GameObject(p[4]); o.layer = wz.gameObject.layer; o.transform.SetPositionAndRotation(V(p[6]), Quaternion.Euler(0f, L(p[7])[0], 0f)); o.transform.SetParent(rod, true); o.AddComponent<MeshFilter>().sharedMesh = Plik(n, p[0]); var w = o.AddComponent<MeshRenderer>(); var z = wz.GetComponent<MeshRenderer>(); w.sharedMaterials = Enumerable.Repeat(m, n.subMeshCount).ToArray(); w.shadowCastingMode = z.shadowCastingMode; w.receiveShadows = z.receiveShadows; w.renderingLayerMask = z.renderingLayerMask; GameObjectUtility.SetStaticEditorFlags(o, GameObjectUtility.GetStaticEditorFlags(wz.gameObject)); return "stoi, materiał " + m.name;
    }
}
