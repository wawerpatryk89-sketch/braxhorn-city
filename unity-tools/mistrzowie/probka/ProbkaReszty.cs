using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Braxhorn.RS;
using Braxhorn.RS.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Mały projekt: kod gry i tylko te modele, które w żadnym buildzie jeszcze nie stanęły. Bez miasta i bez APK.
// Każdy obiekt osobno, wszystkie błędy naraz. Warunki są te same co w buildzie (BraxMontazMM.Komplet, BraxWiezeV10.Sprawdz).
public static class ProbkaReszty
{
    static readonly List<string> zle = new List<string>();

    static void Test(string co, Action a)
    {
        var t = System.Diagnostics.Stopwatch.StartNew();
        try { a(); Debug.Log("PROBKA TEST " + co + " OK " + t.Elapsed.TotalSeconds.ToString("F0") + " s"); }
        catch (Exception e)
        {
            while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            zle.Add(co);
            Debug.LogException(e);
            Debug.Log("PROBKA TEST " + co + " ZLE " + e.GetType().Name + " " + e.Message);
        }
    }

    static void Need(bool ok, string co) { if (!ok) throw new InvalidDataException(co); }

    static bool Komplet(GameObject g, string id) =>
        (bool)typeof(BraxMontazMM).GetMethod("Komplet", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { g, id });

    static Transform Nowy(string n, Transform p = null)
    {
        var t = new GameObject(n).transform;
        if (p) t.SetParent(p, false);
        return t;
    }

    public static void Sprawdz()
    {
        string scena = "Assets/PlayableGenerated/Mistrzowie/Probka.unity";
        Directory.CreateDirectory("Assets/PlayableGenerated/Mistrzowie/Meshes");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), scena);
        // W buildzie robi to CheckRestoredMaps: .meta z samym GUID daje cubemapę.
        foreach (string id in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/Source/Mistrzowie/Arena2Premium", "Assets/Source/Mistrzowie/Arena2Flora", "Assets/Source/Mistrzowie/Sedziowie/A2", "Assets/Braxhorn/WiezeV10" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(id);
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (!imp || AssetDatabase.LoadAssetAtPath<Texture2D>(p)) continue;
            imp.textureShape = TextureImporterShape.Texture2D;
            imp.SaveAndReimport();
        }

        string arena = BraxChampionsHale.NazwaAreny;
        Test("Arena 2", () =>
        {
            var g = Nowy(arena + " | próbka");
            int mapy = BraxArena2Blender.Wstaw(g, Vector3.zero);
            var bryly = g.GetComponentsInChildren<MeshRenderer>(true);
            var b = bryly[0].bounds;
            foreach (var r in bryly) b.Encapsulate(r.bounds);
            Debug.Log("PROBKA ARENA obrys " + b.min + " " + b.max + " brył " + bryly.Length + " map " + mapy + " nazwy " +
                string.Join(", ", bryly.Take(6).Select(r => r.name)));
            Need(Komplet(g.gameObject, arena), "Komplet areny");
            Need(g.GetComponentInChildren<BraxArena2Miejsca>(true).wzory.All(w => w.siatka && w.materialy.All(m => m)), "wzory foteli");
            Need(g.GetComponentInChildren<BraxSedziaGali>(true), "sędzia A2");
            Need(g.GetComponentInChildren<BraxArenaTV>(true), "kamery A2");
        });
        Test("zieleń Areny 2", () => Braxhorn.Mistrzowie.ZielenA2.Wstaw(Nowy("zieleń"), Vector3.zero));

        Test("Akademia MMA", () =>
        {
            BraxMmaImporter.Postaw(null, BraxChampionsHale.NazwaMma, new Vector3(300, 0, 0));
            Need(Komplet(GameObject.Find(BraxChampionsHale.NazwaMma + " | Z70"), BraxChampionsHale.NazwaMma), "Komplet MMA");
        });

        float k = BraxClaudeOsiedle.K;
        Test("apartamenty: przygotowanie", RSBuilder.Prepare);
        var podjazd = GameObject.CreatePrimitive(PrimitiveType.Quad);
        podjazd.transform.SetPositionAndRotation(new Vector3(0, .16f * k, 0), Quaternion.Euler(90, 0, 0));
        podjazd.transform.localScale = Vector3.one * 900f;
        Physics.SyncTransforms();
        var dom = typeof(RSNeighbourhood).GetNestedType("Home", BindingFlags.NonPublic);
        var plan = JsonUtility.FromJson(File.ReadAllText("Assets/Braxhorn/RS_Play/Editor/Osiedle.json"), typeof(RSNeighbourhood).GetNestedType("Site", BindingFlags.NonPublic));
        var domy = (Array)plan.GetType().GetField("homes").GetValue(plan);
        foreach (string nazwa in BraxMontazMM.Modele)
            Test("apartamenty " + nazwa, () =>
            {
                RSBuilder.Build(nazwa);
                object h = domy.Cast<object>().Single(d => (string)dom.GetField("model").GetValue(d) == nazwa);
                float x = (float)dom.GetField("x").GetValue(h), z = (float)dom.GetField("z").GetValue(h);
                podjazd.transform.position = new Vector3(x * k, .16f * k, z * k);
                Physics.SyncTransforms();
                typeof(RSNeighbourhood).GetMethod("Place", BindingFlags.NonPublic | BindingFlags.Static)
                    .Invoke(null, new object[] { h, podjazd.GetComponent<MeshCollider>() });
                Need(Komplet(GameObject.Find(BraxMontazMM.Dom + nazwa), BraxMontazMM.Dom + nazwa), "Komplet " + nazwa);
            });

        foreach (string id in new[] { "T15", "T16", "T19" })
            Test("wieża " + id, () =>
            {
                var g = Nowy(id + " | próbka");
                BraxWiezeV10.Montuj(id, 0f, k, Nowy("exterior", g), Nowy("lobby (finished)", g), "Assets/PlayableGenerated/Mistrzowie");
                BraxWiezeV10.Sprawdz(id, g.gameObject);
            });

        // Zapis i ponowne otwarcie: dopiero to dowodzi, że odnośniki do siatek przetrwają.
        Test("zapis i odczyt sceny", () =>
        {
            AssetDatabase.SaveAssets();
            Need(EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene()), "zapis");
            var s = EditorSceneManager.OpenScene(scena, OpenSceneMode.Single);
            var g = s.GetRootGameObjects();
            foreach (string id in new[] { arena, BraxChampionsHale.NazwaMma }.Concat(BraxMontazMM.Modele.Select(m => BraxMontazMM.Dom + m)))
                Need(Komplet(g.SingleOrDefault(o => o.name == id || o.name.StartsWith(id + " ")), id), id);
            foreach (string id in new[] { "T15", "T16", "T19" }) BraxWiezeV10.Sprawdz(id, g.Single(o => o.name == id + " | próbka"));
        });
        Debug.Log("PROBKA KONIEC złe=" + (zle.Count == 0 ? "brak" : string.Join(", ", zle)));
        EditorApplication.Exit(zle.Count == 0 ? 0 : 1);
    }
}
