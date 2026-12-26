#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// BELKA NAD WEJŚCIEM DO KLATKI: górna rura z obiciem szła także nad otwartą furtką, 1,81 m nad matą, więc wyższy zawodnik (Brax ma 1,90) wchodził przez nią głową.
// W prawdziwej klatce nad furtką jej nie ma. Wycina z siatek hali same trójkąty tej jednej belki; kopia sceny zostaje w BRAXHORN\Kopie.
public static class BraxBramka
{
    public static string Wytnij()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "najpierw stop"; const string S = "Mistrzowie_A1_Arena_Wnetrze"; string sc = AssetDatabase.FindAssets(S + " t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(x => Path.GetFileNameWithoutExtension(x) == S); if (sc == null) return "nie ma sceny " + S;
        string kop = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Kopie")); Directory.CreateDirectory(kop); var scena = EditorSceneManager.OpenScene(sc, OpenSceneMode.Additive); try
        {
            var ko = scena.GetRootGameObjects(); var ra = ko.SelectMany(g => g.GetComponentsInChildren<BoxCollider>(true)).FirstOrDefault(b => b.name.StartsWith("rampa schod")); var po = ko.SelectMany(g => g.GetComponentsInChildren<MeshCollider>(true)).FirstOrDefault(b => b.name.StartsWith("kolizja podestu")); if (!ra || !po) return "nie ma schodów albo podestu"; float K = Mathf.Abs(po.transform.lossyScale.x); var b = po.bounds; var sr = new Vector3(b.center.x, b.max.y, b.center.z); var d = ra.transform.position - sr; d.y = 0f; d = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));
            float ap = 4.6f * Mathf.Cos(Mathf.PI / 8f) * K, dl = 2f * 4.6f * Mathf.Sin(Mathf.PI / 8f) * K; var s = sr + d * ap + Vector3.up * 1.88f * K; var bok = Vector3.Cross(Vector3.up, d); var pud = new Bounds(s, new Vector3(Mathf.Abs(bok.x) * dl + Mathf.Abs(d.x) * .3f * K, .24f * K, Mathf.Abs(bok.z) * dl + Mathf.Abs(d.z) * .3f * K)); int brył = 0, tr = 0; var op = new List<string>();
            foreach (var f in ko.SelectMany(g => g.GetComponentsInChildren<MeshFilter>(true)))
            {
                var m = f.sharedMesh; var r = f.GetComponent<Renderer>(); if (!m || !r || !r.bounds.Intersects(pud) || !m.isReadable && AssetDatabase.GetAssetPath(m) == "") continue; var v = m.vertices; if (v.Length == 0) continue; var w = new bool[v.Length]; int ile = 0; for (int i = 0; i < v.Length; i++) if (w[i] = pud.Contains(f.transform.TransformPoint(v[i]))) ile++; if (ile == 0) continue; int us = 0; var nowe = new List<int[]>(); for (int k = 0; k < m.subMeshCount; k++) { var t = m.GetTriangles(k); var l = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if (w[t[i]] && w[t[i + 1]] && w[t[i + 2]]) us++; else { l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); } nowe.Add(l.ToArray()); } if (us == 0) continue;
                if (brył == 0) File.Copy(sc, Path.Combine(kop, S + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity"), true); var n = UnityEngine.Object.Instantiate(m); n.name = m.name + " bez belki"; for (int k = 0; k < nowe.Count; k++) n.SetTriangles(nowe[k], k, false); string kat = "Assets/Windows/Poprawki"; if (!AssetDatabase.IsValidFolder(kat)) AssetDatabase.CreateFolder("Assets/Windows", "Poprawki"); AssetDatabase.CreateAsset(n, AssetDatabase.GenerateUniqueAssetPath(kat + "/bramka_" + brył + ".asset")); f.sharedMesh = n; EditorUtility.SetDirty(f); brył++; tr += us; op.Add(m.name + " " + us);
            }
            if (brył == 0) return "belki nie ma w " + pud; EditorSceneManager.MarkSceneDirty(scena); EditorSceneManager.SaveScene(scena); return "brył " + brył + ", trójkątów " + tr + ": " + string.Join(", ", op) + " w " + pud.center.ToString("F1");
        }
        finally { if (EditorSceneManager.sceneCount > 1) EditorSceneManager.CloseScene(scena, true); }
    }
}
#endif
