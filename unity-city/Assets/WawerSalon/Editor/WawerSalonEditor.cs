#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Unity 6, glTFast, URP. Umieść w katalogu Editor, skrypt WawerSalon.cs poza nim.
public static class WawerSalonEditor
{
    const string ModelFile = "WAWER_Salon_Premium.glb";

    [MenuItem("Tools/WAWER/Utwórz prefab salonu")]
    static void Build()
    {
        string source = AssetDatabase.GetAssetPath(Selection.activeObject);
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !string.Equals(Path.GetFileName(source), ModelFile, StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog("WAWER", "Poza trybem Play zaznacz w Project " + ModelFile + ".", "OK");
            return;
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(source);
        if (!asset)
        {
            EditorUtility.DisplayDialog("WAWER", "Zaimportuj model przez glTFast jako prefab w edytorze.", "OK");
            return;
        }

        string path = EditorUtility.SaveFilePanelInProject("Zapisz salon", "WawerSalon",
            "prefab", "Wybierz miejsce w Assets. Istniejące pliki zostaną zachowane.");
        if (string.IsNullOrEmpty(path)) return;

        Scene preview = EditorSceneManager.NewPreviewScene();
        bool saved = false;
        try
        {
            path = FreePath(path);
            var root = new GameObject("WawerSalon");
            SceneManager.MoveGameObjectToScene(root, preview);
            var model = PrefabUtility.InstantiatePrefab(asset, preview) as GameObject;
            if (!model) throw new InvalidOperationException("Nie udało się utworzyć instancji GLB.");
            model.transform.SetParent(root.transform, false);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            model.transform.localScale = Vector3.one;
            if (model.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Wyłącz generowanie kolizji przy imporcie GLB i ponów import.");
            Przygotuj(root.transform, model.transform);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out saved);
            if (!saved) throw new InvalidOperationException("Nie zapisano prefabu.");
            Selection.activeObject = prefab;
            Debug.Log($"WAWER • Zapisano {path}. Sprawdzono oba zawiasy. Miejsc siedzących 15.", prefab);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorUtility.DisplayDialog("WAWER", e.Message, "OK");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    // Wspólna konfiguracja dla budowy miasta i ręcznego zapisu prefabu.
    public static WawerSalon Przygotuj(Transform root, Transform model)
    {
        CheckDoor(root, model, "Door_L", -1.15f);
        CheckDoor(root, model, "Door_R",  1.15f);
        Geometry(root);
        return root.gameObject.AddComponent<WawerSalon>();
    }

    static string FreePath(string requested)
    {
        string path = AssetDatabase.GenerateUniqueAssetPath(requested);
        if (!path.StartsWith("Assets/", StringComparison.Ordinal) || File.Exists(path) ||
            Directory.Exists(path) || File.Exists(path + ".meta"))
            throw new IOException("Wybierz wolną nazwę w Assets.");
        return path;
    }

    static void CheckDoor(Transform root, Transform model, string name, float x)
    {
        Transform hinge = null;
        foreach (var t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != name) continue;
            if (hinge) throw new InvalidOperationException("Powtórzony zawias " + name);
            hinge = t;
        }
        if (!hinge || !hinge.GetComponentInChildren<MeshRenderer>(true))
            throw new InvalidOperationException("Brak zawiasu lub skrzydła " + name);
        var actual = root.InverseTransformPoint(hinge.position);
        var expected = new Vector3(x, 0f, -12.85f);
        if (!(Vector3.Distance(actual, expected) < .01f))
            throw new InvalidOperationException($"{name} ma pozycję {actual:F3}, oczekiwano {expected:F3}. Sprawdź osie i skalę GLB.");
    }

    static Transform Node(Transform parent, string label, Vector3 position, float yaw = 0f)
    {
        var go = new GameObject(label);
        SceneManager.MoveGameObjectToScene(go, parent.gameObject.scene);
        var t = go.transform;
        t.SetParent(parent, false);
        t.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return t;
    }

    // Wymiary w metrach w układzie salonu. Y to wysokość, +Z to kierunek w głąb budynku.
    static void Geometry(Transform root)
    {
        var boxes = Node(root, "Collisions", Vector3.zero);
        int count = 0;
        void Box(string label, float x, float z, float bottom, float top, float width, float depth, float yaw = 0f)
        {
            var p = new Vector3(x, (bottom + top) * .5f, z);
            var b = Node(boxes, $"{++count:00}_{label}", p, yaw).gameObject.AddComponent<BoxCollider>();
            b.size = new Vector3(width, top - bottom, depth);
        }

        Box("Slab", 0, 0, -.34f, -.04f, 12.23f, 26.25f);
        Box("Floor", 0, 0, -.04f, 0, 11.81f, 25.92f);
        Box("Landing", 0, -14.407f, -.303f, -.025f, 12.68f, 2.914f);
        Box("Threshold", 0, -13.13f, -.025f, -.004f, 2.30f, .37f);
        Box("East", 5.92f, 0, 0, 4.45f, .44f, 25.90f);
        Box("West", -5.9f, 0, 0, 4.45f, .17f, 25.01f);
        Box("Rear", 0, 12.85f, 0, 4.45f, 11.04f, .17f);
        Box("Roof", 0, 0, 4.45f, 5.294f, 13.05f, 27.25f);
        Box("Canopy", 0, -13.974f, 3.24f, 4.32f, 7.08f, 2.54f);
        Box("Transom", 0, -12.85f, 2.9f, 4.45f, 2.50f, .218f);
        for (int s = -1; s <= 1; s += 2)
        {
            Box("Post", s*5.815f, -12.85f, 0, 4.45f, .59f, .69f);
            Box("Post", s*5.815f,  12.85f, 0, 4.45f, .59f, .69f);
            Box("Glass", s*3.3625f, -12.85f, 0, 4.45f, 4.315f, .17f);
            Box("Jamb", s*1.20f, -12.85f, 0, 2.96f, .10f, .214f);
            Box("Planter", s*4.59f, -14.34f, -.025f, .495f, 2.22f, .94f);
            Box("Shelf", 5.51f, -5.80f+s*2.65f, .79f, 3.85f, .36f, 1.53f);
        }
        // Skrzydła i ich ruchome kolizje obsługuje WawerSalon w runtime.
        Box("Reception", 3.20f, -5.80f, 0, .770f, 1.08f, 3.41f);
        Box("StaffChair", 4.22f, -5.80f, 0, 1.08f, .66f, .65f);
        Box("Casework", 5.485f, -5.80f, 0, .79f, .43f, 7.18f);
        Box("Board", 5.635f, -10.95f, .915f, 2.165f, .12f, 1.93f);
        Box("Screen", 5.625f, .18f, 1f, 2.98f, .136f, 3.52f);
        Box("Console", 5.49f, .18f, 0, .65f, .42f, 3.99f);
        Box("Lamp", -5.105f, 1.548f, 0, 1.5f, .23f, .23f);
        Box("CoffeeTable", -2.74f, -.55f, .022f, .412f, 1.12f, 1.26f);
        Box("Conference", .2f, 7.6f, 0, .783f, 1.44f, 2.57f);
        Box("TableEnds", .2f, 7.6f, 0, .783f, 1.02f, 3.12f);
        // Tylko donice, bez blokowania przejścia liśćmi.
        void Pot(float x, float z, float radius, float h) =>
            Box("Pot", x, z, 0, h, radius * 1.72f, radius * 1.72f);
        Pot(-4.54f, -4.72f, .472f, .641f);
        Pot(-4.40f, 3.08f, .390f, .617f);
        Pot(-4.56f, -11.30f, .374f, .612f);
        Pot(4.51f, 2.85f, .398f, .654f);
        Pot(3.87f, 10.85f, .421f, .656f);
        Pot(-4.20f, 10.62f, .409f, .616f);

        // Początek na wierzchu poduszki. Lokalna oś +Z wskazuje kierunek siedzenia.
        var seats = Node(root, "Seats", Vector3.zero);
        void Seat(int id, float x, float y, float z, float yaw)
        {
            var t = Node(seats, $"Seat_{id:00}", new Vector3(x, y, z), yaw);
            if (id >= 3 && id <= 5) return;
            bool table = id >= 8;
            float w = table ? .57f : id <= 2 ? .73f : .81f;
            var p = t.localPosition - t.localRotation * Vector3.forward * (table ? .057f : .086f);
            Box("Chair", p.x, p.z, 0, y, w, w, yaw);
            p -= t.localRotation * Vector3.forward * (table ? .30f : .35f);
            Box("Back", p.x, p.z, y, table ? .955f : .89f, w * .83f, .14f, yaw);
        }
        Seat(1, 2.0508f, .464f, -6.6006f, 69.979f);
        Seat(2, 2.0508f, .464f, -4.9994f, 110.021f);
        Box("Sofa", -4.33f, -.55f, .022f, .46f, 1.014f, 3.18f);
        Box("SofaBack", -4.708f, -.55f, .46f, .917f, .306f, 2.72f);
        Seat(3, -4.15f, .495f, -1.42f, 90f);
        Seat(4, -4.15f, .460f, -.48f, 90f);
        Seat(5, -4.15f, .460f, .32f, 90f);
        Seat(6, -1.41234f, .486f, -1.40349f, -57.265f);
        Seat(7, -1.41234f, .486f, .30349f, -122.735f);
        Seat(8, -.913f, .493f, 6.60f, 90f);
        Seat(9, -.913f, .493f, 7.60f, 90f);
        Seat(10, -.913f, .493f, 8.60f, 90f);
        Seat(11, 1.313f, .493f, 6.60f, -90f);
        Seat(12, 1.313f, .493f, 7.60f, -90f);
        Seat(13, 1.313f, .493f, 8.60f, -90f);
        Seat(14, .2f, .493f, 5.637f, 0f);
        Seat(15, .2f, .493f, 9.563f, 180f);
    }
}
#endif
