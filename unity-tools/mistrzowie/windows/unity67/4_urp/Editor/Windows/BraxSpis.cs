// SPIS I WYJĘCIE BRYŁ: pilot pyta, co stoi w danym miejscu, i dostaje listę albo siatki do obejrzenia poza Unity. Niczego nie zmienia w scenie.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BraxSpis
{
    static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture); static string V(Vector3 v) => F(v.x) + " " + F(v.y) + " " + F(v.z);
    public static string Obiekty(float x, float z, float r, string plik)
    {
        var b = new StringBuilder(); int n = 0; foreach (var q in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) { var o = q.bounds; float dx = Mathf.Max(0f, Mathf.Abs(o.center.x - x) - o.extents.x), dz = Mathf.Max(0f, Mathf.Abs(o.center.z - z) - o.extents.z); if (dx * dx + dz * dz > r * r || o.size.x > 700f) continue; var f = q.GetComponent<MeshFilter>(); n++; b.AppendLine(BraxWyspy.Sciezka(q.transform) + " | środek " + V(o.center) + " | rozmiar " + V(o.size) + " | siatka " + (f && f.sharedMesh ? f.sharedMesh.name + " " + f.sharedMesh.vertexCount : q.GetType().Name) + " | " + string.Join(", ", q.sharedMaterials.Select(m => m ? m.name + " (" + m.shader.name + ")" : "BRAK")) + (q.enabled && q.gameObject.activeInHierarchy ? "" : " | UKRYTE")); }
        File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, plik + ".txt"), b.ToString()); return "rzeczy " + n;
    }
    // eksport <plik> <fragment ścieżki>: siatki w OBJ, w metrach świata, z nazwami materiałów i ich obrazami
    public static string Eksport(string a)
    {
        int s = a.IndexOf(' '); string plik = a.Substring(0, s), czego = a.Substring(s + 1); var mat = new HashSet<Material>(); int ile = 0, baza = 1; long wierz = 0;
        using (var w = new StreamWriter(Path.Combine(BraxWindowsPraca.Katalog, plik + ".obj")))
            foreach (var q in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var f = q.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; string sc = BraxWyspy.Sciezka(q.transform); if (sc.IndexOf(czego, System.StringComparison.OrdinalIgnoreCase) < 0) continue; var m = f.sharedMesh; if (wierz + m.vertexCount > 1500000) break;
                using var d = MeshUtility.AcquireReadOnlyMeshData(m); var md = d[0]; int n = md.vertexCount; var p = new Unity.Collections.NativeArray<Vector3>(n, Unity.Collections.Allocator.Temp); md.GetVertices(p); var u = new Unity.Collections.NativeArray<Vector2>(n, Unity.Collections.Allocator.Temp); bool uv = md.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0); if (uv) md.GetUVs(0, u);
                w.WriteLine("o " + sc.Replace(' ', '_')); var l = q.transform.localToWorldMatrix; for (int i = 0; i < n; i++) w.WriteLine("v " + V(l.MultiplyPoint3x4(p[i]))); if (uv) for (int i = 0; i < n; i++) w.WriteLine("vt " + F(u[i].x) + " " + F(u[i].y)); else for (int i = 0; i < n; i++) w.WriteLine("vt 0 0");
                var ms = q.sharedMaterials; for (int k = 0; k < md.subMeshCount; k++) { var op = md.GetSubMesh(k); if (op.topology != MeshTopology.Triangles) continue; var ix = new Unity.Collections.NativeArray<int>(op.indexCount, Unity.Collections.Allocator.Temp); md.GetIndices(ix, k, true); var mm = k < ms.Length ? ms[k] : null; if (mm) mat.Add(mm); w.WriteLine("usemtl " + (mm ? mm.name.Replace(' ', '_') : "brak")); for (int i = 0; i + 2 < ix.Length; i += 3) { string A(int j) => (ix[i + j] + baza) + "/" + (ix[i + j] + baza); w.WriteLine("f " + A(0) + " " + A(1) + " " + A(2)); } }
                baza += n; wierz += n; ile++;
            }
        var b = new StringBuilder(); foreach (var m in mat) { b.AppendLine(m.name + " | " + m.shader.name + " | " + AssetDatabase.GetAssetPath(m)); foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); if (t) b.AppendLine("    " + n + " = " + AssetDatabase.GetAssetPath(t) + " " + t.width + "×" + t.height + " kafel " + m.GetTextureScale(n)); } foreach (var n in new[] { "_BaseColor", "_Color", "_EmissionColor" }) if (m.HasProperty(n)) b.AppendLine("    " + n + " = " + m.GetColor(n)); foreach (var n in new[] { "_Metallic", "_Smoothness", "_Glossiness" }) if (m.HasProperty(n)) b.AppendLine("    " + n + " = " + m.GetFloat(n)); }
        File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, plik + "_materialy.txt"), b.ToString()); return "siatek " + ile + ", wierzchołków " + wierz + ", materiałów " + mat.Count;
    }
}
