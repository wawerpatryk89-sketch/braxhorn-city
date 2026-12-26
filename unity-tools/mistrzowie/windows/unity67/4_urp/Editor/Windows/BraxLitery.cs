#if BRAX_WINDOWS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// „litery napraw”: połamane napisy w Komisariacie, Szpitalu, metrze, Aquaparku, kioskach itd. (punkt 184). Oryginalne modele zostają, poprawiona siatka to osobny plik.
public static class BraxLitery
{
    const string Kat = "Assets/Windows/Poprawki/Litery/"; static readonly System.Text.RegularExpressions.Regex Napis = new System.Text.RegularExpressions.Regex(@"(?i)napis|liter|szyld|letter|exit_sign|opal led|^\s*tekst|\btext\b|salon_auto_led|harbour_puls_led");
    public static string Napraw()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; var gl = AssetDatabase.FindAssets("Mistrzowie_Explore t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(q => Path.GetFileNameWithoutExtension(q) == "Mistrzowie_Explore"); var lista = BraxChampionsPodzial.Sceny().Where(p => p != gl).ToList(); lista.Add(gl); Directory.CreateDirectory(Kat); var dz = new StringBuilder(); int brylR = 0, lit = 0, pom = 0, scen = 0; var gotowe = new Dictionary<string, Mesh>();
        foreach (var sciezka in lista)
        {
            var sc = EditorSceneManager.OpenScene(sciezka, OpenSceneMode.Single); int tu = 0; AssetDatabase.StartAssetEditing(); try { foreach (var g in sc.GetRootGameObjects()) foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var ms = r.sharedMaterials; bool nz = Napis.IsMatch(r.name); if (!nz && !ms.Any(x => x && Napis.IsMatch(x.name))) continue; var m = f.sharedMesh; if (m.vertexCount < 30 || m.vertexCount > 200000) continue; string id = m.GetEntityId().ToString(); if (gotowe.TryGetValue(id, out var gm)) { if (gm) { f.sharedMesh = gm; tu++; brylR++; } continue; } gotowe[id] = null;
                try
                {
                    var sk = r.transform.lossyScale; float skala = Mathf.Max(1e-4f, (Mathf.Abs(sk.x) + Mathf.Abs(sk.y) + Mathf.Abs(sk.z)) / 3f); var nowa = Siatka(m, ms, nz, skala, out int n, out int z, out int p); pom += p; if (n + p > 0) dz.AppendLine(sc.name + " | " + r.name + " | naprawione " + n + ", zdrowe " + z + ", pominięte " + p); if (!nowa) continue;
                    AssetDatabase.CreateAsset(nowa, AssetDatabase.GenerateUniqueAssetPath(Kat + sc.name.Replace("Mistrzowie_", "") + "_" + gotowe.Count + ".asset")); gotowe[id] = nowa; f.sharedMesh = nowa; lit += n; brylR++; tu++;
                }
                catch (Exception e) { dz.AppendLine(sc.name + " | " + r.name + " | BŁĄD " + e.GetType().Name + " " + e.Message); }
            }
            } finally { AssetDatabase.StopAssetEditing(); }
            if (tu > 0) { BraxWyspy.Kopia(sc); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); scen++; } File.WriteAllText(Path.Combine(BraxWindowsPraca.Katalog, "litery_naprawa.txt"), dz.ToString());
        }
        return "brył " + brylR + ", liter naprawionych " + lit + ", pominiętych " + pom + ", scen " + scen;
    }
    static Mesh Siatka(Mesh m, Material[] ms, bool wszystkie, float skala, out int n, out int z, out int p)
    {
        n = z = p = 0; using var zr = MeshUtility.AcquireReadOnlyMeshData(m); var d = zr[0]; var at = m.GetVertexAttributes(); var pa = at.First(a => a.attribute == VertexAttribute.Position); if (pa.format != VertexAttributeFormat.Float32 || pa.dimension != 3) return null; Vector3[] v; using (var nv = new NativeArray<Vector3>(d.vertexCount, Allocator.TempJob)) { d.GetVertices(nv); v = nv.ToArray(); } var cz = new List<int[]>(); for (int k = 0; k < d.subMeshCount; k++) { var s = d.GetSubMesh(k); if (s.topology != MeshTopology.Triangles) return null; using var ix = new NativeArray<int>(s.indexCount, Allocator.TempJob); d.GetIndices(ix, k, true); cz.Add(ix.ToArray()); }
        var nowe = new List<(int wzor, Vector3 poz)>(); var baza = v; var mian = new List<int[]>(cz); for (int k = 0; k < cz.Count; k++) { if (cz[k].Length < 60 || cz[k].Length > 90000 || !wszystkie && !(k < ms.Length && ms[k] && Napis.IsMatch(ms[k].name))) continue; var w = BraxLiteryRdzen.Napraw(baza, cz, k, skala); n += w.naprawione; z += w.zdrowe; p += w.pominiete; if (w.naprawione == 0) continue; int od = v.Length + nowe.Count; mian[k] = w.indeksy.Select(i => i < v.Length ? i : i - v.Length + od).ToArray(); nowe.AddRange(w.nowe); }
        if (n == 0) return null; int vn = v.Length + nowe.Count; var cel = Mesh.AllocateWritableMeshData(1); var q = cel[0]; q.SetVertexBufferParams(vn, at); for (int s = 0; s < d.vertexBufferCount; s++) { var a = d.GetVertexData<byte>(s); var b = q.GetVertexData<byte>(s); NativeArray<byte>.Copy(a, 0, b, 0, Mathf.Min(a.Length, b.Length)); int st = m.GetVertexBufferStride(s); for (int i = 0; i < nowe.Count; i++) { NativeArray<byte>.Copy(a, nowe[i].wzor * st, b, (v.Length + i) * st, st); if (s == pa.stream) b.ReinterpretStore((v.Length + i) * st + m.GetVertexAttributeOffset(VertexAttribute.Position), nowe[i].poz); } }
        int ile = mian.Sum(x => x.Length); q.SetIndexBufferParams(ile, IndexFormat.UInt32); var bi = q.GetIndexData<uint>(); int c = 0; q.subMeshCount = mian.Count; for (int k = 0; k < mian.Count; k++) { int od = c; foreach (int i in mian[k]) bi[c++] = (uint)i; q.SetSubMesh(k, new SubMeshDescriptor(od, mian[k].Length) { bounds = d.GetSubMesh(k).bounds, firstVertex = 0, vertexCount = vn }, MeshUpdateFlags.DontValidateIndices); }
        var nm = new Mesh { name = m.name }; Mesh.ApplyAndDisposeWritableMeshData(cel, nm); nm.RecalculateBounds(); return nm;
    }
}
#endif
