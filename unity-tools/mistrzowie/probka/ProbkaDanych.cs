using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Prawdziwy etap danych na dwóch małych scenach: pakowanie, usunięcie pamięci podręcznej, pliki danych obok APK. Bez APK.
public static class ProbkaDanych
{
    const string D = "Assets/PlayableGenerated/Mistrzowie/";
    static void Need(bool ok, string co) { if (!ok) throw new InvalidDataException(co); }
    static string Scena(string nazwa, int ile)
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        for (int i = 0; i < ile; i++)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var m = UnityEngine.Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh);
            m.vertices = m.vertices.Select(v => v * (1 + i * .01f)).ToArray();
            AssetDatabase.CreateAsset(m, D + "Meshes/" + nazwa + i + ".asset");
            var mat = new Material(Shader.Find("Standard")) { color = Color.HSVToRGB(i / (float)ile, .5f, .9f) };
            AssetDatabase.CreateAsset(mat, D + "Materialy/" + nazwa + i + ".mat");
            g.GetComponent<MeshFilter>().sharedMesh = m; g.GetComponent<Renderer>().sharedMaterial = mat;
            g.transform.position = new Vector3(i * 2, 0, 0);
        }
        string p = D + nazwa + ".unity";
        Need(EditorSceneManager.SaveScene(s, p), "zapis " + p);
        return p;
    }
    public static void Sprawdz()
    {
        string zle = "";
        try
        {
            Directory.CreateDirectory(D + "Meshes"); Directory.CreateDirectory(D + "Materialy");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var sceny = new[] { Scena("Mistrzowie_Explore", 40), Scena("Mistrzowie_Probka", 25) };
            AssetDatabase.SaveAssets();
            BraxContentDaneBuild.PozaApk = true;
            BraxContentBuild.Baseline("mistrzowie", sceny);
            Debug.Log("PROBKA pamięć podręczna plików=" + (Directory.Exists("Library/BuildCache") ? Directory.GetFiles("Library/BuildCache", "*", SearchOption.AllDirectories).Length : 0));
            Need(!Directory.Exists("Library/BuildCache"), "pamięć podręczna została");
            Need(File.Exists("BraxContentBuild/dane/spis.json") && Directory.GetFiles("BraxContentBuild/dane", "*.zip").Length > 0, "brak plików danych");
            Need(Directory.GetFiles(BraxContentBuild.Output, "*.bundle").Length > 1, "brak paczek");
            Need(File.Exists(BraxContentBuild.Base + "/addressables_content_state.bin") && File.Exists(BraxContentBuild.Base + "/manifest.json"), "brak bazy");
        }
        catch (Exception e) { Debug.LogException(e); zle = e.GetType().Name + " " + e.Message.Replace('\n', ' '); }
        Debug.Log("PROBKA KONIEC złe=" + (zle == "" ? "brak" : zle));
        EditorApplication.Exit(zle == "" ? 0 : 1);
    }
}
