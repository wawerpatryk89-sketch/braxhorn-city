using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Braxhorn.Fauna;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Mały projekt: naprawa wieży R01 na scenie takiej jak zapisana w #138 oraz obiekty, które dochodzą dopiero w etapie gracza
// i mają twarde sprawdzenie: 23 zwierzęta, wiewiórka z dębami i radiowóz P4 na prawdziwym placu komisariatu. Bez APK.
public static class ProbkaKonca
{
    const string Scena = "Assets/PlayableGenerated/Mistrzowie/Probka.unity";
    static readonly List<string> zle = new List<string>();
    static float K => BraxClaudeOsiedle.K;

    static void Test(string co, Action a)
    {
        var t = System.Diagnostics.Stopwatch.StartNew();
        try { a(); Debug.Log("PROBKA TEST " + co + " OK " + t.Elapsed.TotalSeconds.ToString("F0") + " s"); }
        catch (Exception e)
        {
            while (e is TargetInvocationException && e.InnerException != null) e = e.InnerException;
            zle.Add(co);
            Debug.LogException(e);
            Debug.Log("PROBKA TEST " + co + " ZLE " + e.GetType().Name + " " + e.Message.Replace('\n', ' '));
        }
    }
    static void Need(bool ok, string co) { if (!ok) throw new InvalidDataException(co); }
    static Transform Nowy(string n, Transform p = null)
    {
        var t = new GameObject(n).transform;
        if (p) t.SetParent(p, false);
        return t;
    }
    static Scene Pusta()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(s, Scena);
        return s;
    }
    static Scene ZapiszIOtworz()
    {
        AssetDatabase.SaveAssets();
        Need(EditorSceneManager.SaveScene(SceneManager.GetActiveScene()), "zapis");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var s = EditorSceneManager.OpenScene(Scena, OpenSceneMode.Single);
        Physics.SyncTransforms();
        return s;
    }
    static IEnumerable<T> Wszystkie<T>(Scene s) where T : Component =>
        s.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));

    static void Ludzie(Scene s, string kiedy)
    {
        foreach (var p in Wszystkie<BraxPromenadaRatownicy>(s).Where(p => p.actor))
        {
            var r = p.actor.GetComponentsInChildren<Renderer>(true);
            var b = r[0].bounds;
            foreach (var x in r) b.Encapsulate(x.bounds);
            float dol = b.min.y;
            if (p.tower)
            {
                dol -= p.tower.wieza.TransformPoint(new Vector3(0, 11f, 0)).y;
                Need(p.tower.wieza.up.y > .999f, "wieża w pionie");
                Need(Mathf.Abs(p.tower.fotel.position.y - p.tower.wieza.TransformPoint(new Vector3(0, 11f, 0)).y) < .03f, "fotel na pokładzie");
                Need(p.actor.up.y > .999f, "R01 w pionie");
            }
            Debug.Log("PROBKA OSOBA " + kiedy + " " + p.name + " wysokość " + (b.size.y / K).ToString("F2") + " m, dół " + (dol / K).ToString("F2") + " m, przód " + p.actor.forward.ToString("F2"));
        }
    }

    public static void Sprawdz()
    {
        Directory.CreateDirectory("Assets/PlayableGenerated/Mistrzowie/Meshes");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        // W buildzie robi to CheckRestoredMaps: .meta z samym GUID daje cubemapę.
        foreach (string id in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/Braxhorn/Komisariat", "Assets/Braxhorn/DebyMM" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(id);
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (!imp || AssetDatabase.LoadAssetAtPath<Texture2D>(p)) continue;
            imp.textureShape = TextureImporterShape.Texture2D;
            imp.SaveAndReimport();
        }

        // To samo robi pierwsza maszyna miasta (BRAX_MM_MODEL_REIMPORT): radiowóz czytany jest przed swoimi dźwiękami.
        AssetDatabase.ImportAsset("Assets/Braxhorn/P4/BRAXHORN_P4.bxp4", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        // Materiały ulic daje fundament miasta, którego tu nie ma.
        Directory.CreateDirectory("Assets/PlayableGenerated/Mistrzowie/Materials");
        foreach (string m in new[] { "asphalt", "paving", "granit" })
            AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), "Assets/PlayableGenerated/Mistrzowie/Materials/" + m + ".mat");

        // 1. Scena taka jak w zapisie: wieża z obróconym korzeniem i ratownicy postawieni na niej.
        Pusta();
        Test("stary zapis: ustawienie", () =>
        {
            var miasto = Nowy("miasto");
            var root = Nowy("ORIGINAL FIRST-CITY R1 LIFEGUARD TOWER | R01", miasto);
            float x = BraxChampionsBeachFurnishings.TowerX, z = BraxChampionsBeachFurnishings.Shore(x) + 30f;
            var w = BraxHarborBeachBuild.Postaw(root, "lifeguard_tower.glb", "R1 original tower | access to beach",
                new Vector3(x, BraxChampionsBeachFurnishings.SandY(x, z), z) * K, BraxNabrzezeRatownik.WysModelu * BraxNabrzezeRatownik.Skala, 0);
            var kol = Nowy("R1 original lifeguard entrance and stair collisions", root);
            Debug.Log("PROBKA WIEŻA korzeń " + w.transform.rotation.eulerAngles + " kolizje " + BraxNabrzezeRatownik.Wejscie(w, kol, out _));
            BraxPromenadaMontaz.Ratownictwo(miasto, w.transform);
        });
        Test("stary zapis: ten sam błąd co w #139", () =>
        {
            string blad = "";
            try { BraxPromenadaMontaz.SprawdzRatownikow(SceneManager.GetActiveScene()); }
            catch (InvalidOperationException e) { blad = e.Message; }
            Need(blad == "Ratownictwo – sprawdź kierunek dyżuru R01", "inny wynik: " + blad);
        });
        Test("naprawa zapisu", () =>
        {
            var s = ZapiszIOtworz();
            Bounds Bryla() { var r = GameObject.Find("R1 original tower | access to beach").GetComponentsInChildren<Renderer>(true); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); return b; }
            var przed = Bryla();
            BraxPromenadaMontaz.NaprawWieze(s);
            Need((przed.center - Bryla().center).magnitude < .001f && (przed.size - Bryla().size).magnitude < .001f, "wieża nie może się ruszyć");
            BraxPromenadaMontaz.SprawdzRatownikow(s);
            int n = GameObject.Find("R1 original lifeguard entrance and stair collisions").GetComponentsInChildren<BoxCollider>().Length;
            Debug.Log("PROBKA WIEŻA kolizje po naprawie " + n);
            Need(n > 5, "kolizje schodów " + n);
            Ludzie(s, "po naprawie");
        });
        Test("naprawa po zapisie i drugi raz", () =>
        {
            var s = ZapiszIOtworz();
            BraxPromenadaMontaz.SprawdzRatownikow(s);
            int n = Wszystkie<Transform>(s).Count();
            BraxPromenadaMontaz.NaprawWieze(s);
            Need(n == Wszystkie<Transform>(s).Count(), "druga naprawa coś dołożyła");
            BraxPromenadaMontaz.SprawdzRatownikow(s);
        });

        // 2. Miasto od zera, już z poprawką.
        Pusta();
        Test("nowe miasto", () =>
        {
            var miasto = Nowy("miasto");
            var w = (GameObject)typeof(BraxChampionsBeachFurnishings).GetMethod("OriginalLifeguard", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { miasto });
            BraxPromenadaMontaz.Ratownictwo(miasto, w.transform);
            BraxPromenadaMontaz.SprawdzRatownikow(SceneManager.GetActiveScene());
            Ludzie(SceneManager.GetActiveScene(), "nowe miasto");
        });

        // 3. Etap gracza.
        Pusta();
        Transform rig = Nowy("Rig"), widz = Nowy("Kamera", rig);
        var plaza = GameObject.CreatePrimitive(PrimitiveType.Quad);
        plaza.transform.SetPositionAndRotation(new Vector3(330, .16f, -170) * K, Quaternion.Euler(90, 0, 0));
        plaza.transform.localScale = new Vector3(900, 160, 1) * K;
        Physics.SyncTransforms();
        BraxChampionsPromenadeFurniture.Kerb = AssetDatabase.LoadAssetAtPath<Material>("Assets/PlayableGenerated/Mistrzowie/Materials/granit.mat");
        Test("komisariat X400", () => { BraxSluzbyMM.Montuj(false); BraxSluzbyMM.Sprawdz(SceneManager.GetActiveScene(), false); });
        Test("radiowóz P4", () => BraxM214.Postaw(rig));
        Test("zwierzęta", () => BraxFaunaBuild.Postaw(rig, widz));
        Test("zwierzęta: sprawdzenie", () => BraxFaunaBuild.Sprawdz(SceneManager.GetActiveScene()));
        var po = new Scene();
        Test("zapis i odczyt", () => po = ZapiszIOtworz());
        Test("po odczycie: komisariat", () => BraxSluzbyMM.Sprawdz(po, false));
        Test("po odczycie: zwierzęta", () => BraxFaunaBuild.Sprawdz(po));
        Test("po odczycie: radiowóz P4", () => BraxM214.Sprawdz(po));
        Debug.Log("PROBKA KONIEC złe=" + (zle.Count == 0 ? "brak" : string.Join(", ", zle)));
        EditorApplication.Exit(zle.Count == 0 ? 0 : 1);
    }
}
