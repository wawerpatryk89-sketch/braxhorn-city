// Umiesc w Assets/Editor. Wstaw 9 modulow GLB pod jeden pusty obiekt, zaznacz go i wybierz menu Braxhorn > Boisko.
// Ustawia tylko zaznaczony obiekt: kolidery, wyzwalacze, lampy, wnetrze. Nie zmienia polozenia, skali ani logiki gry.
using UnityEditor;
using UnityEngine;

public static class BoiskoSetup
{
    const string Menu = "Braxhorn/Boisko/";

    [MenuItem(Menu + "1. Kolizje i wyzwalacze")]
    static void Configure()
    {
        GameObject root = Root();
        if (root == null) return;
        int colliders = 0, triggers = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("COL_")) { if (AddCollider(t, false)) colliders++; }
            else if (t.name.StartsWith("TRG_")) { if (AddCollider(t, true)) triggers++; }
            else if (t.name.StartsWith("OBRYS_")) Hide(t);
        }
        Debug.Log("Boisko: kolidery " + colliders + ", wyzwalacze " + triggers);
    }

    [MenuItem(Menu + "2. Dzien (lampy wylaczone)")]
    static void Day() { SetLamps(false); }

    [MenuItem(Menu + "3. Noc (lampy wlaczone)")]
    static void Night() { SetLamps(true); }

    [MenuItem(Menu + "4. Wnetrze: wlacz lub wylacz")]
    static void ToggleInterior() { Toggle("PAWILON_WNETRZE", "RUCHOME_Wnetrze", "SWIATLA_Wnetrze"); }

    [MenuItem(Menu + "5. Male rekwizyty: wlacz lub wylacz")]
    static void ToggleProps() { Toggle("REKWIZYTY"); }

    static GameObject Root()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) Debug.LogWarning("Zaznacz obiekt boiska na scenie.");
        return root;
    }

    static void Toggle(params string[] names)
    {
        GameObject root = Root();
        if (root == null) return;
        bool? state = null;
        foreach (string n in names)
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != n) continue;
                if (state == null) state = !t.gameObject.activeSelf;
                Undo.RecordObject(t.gameObject, "Boisko");
                t.gameObject.SetActive(state.Value);
            }
        if (state == null) Debug.LogWarning("Nie ma wezla " + names[0] + ".");
    }

    // COL_BOX_ i TRG_BOX_ = pudelko, COL_SPHERE_ = kula, COL_CONVEX_ = bryla wypukla, COL_MESH_ = staly grunt.
    static bool AddCollider(Transform t, bool trigger)
    {
        MeshFilter f = t.GetComponent<MeshFilter>();
        if (f == null || f.sharedMesh == null) return false;
        foreach (Collider old in t.GetComponents<Collider>()) Undo.DestroyObjectImmediate(old);
        Collider c;
        if (t.name.StartsWith("COL_CONVEX_") || t.name.StartsWith("COL_MESH_"))
        {
            MeshCollider m = Undo.AddComponent<MeshCollider>(t.gameObject);
            m.sharedMesh = f.sharedMesh;
            m.convex = t.name.StartsWith("COL_CONVEX_");
            c = m;
        }
        else if (t.name.StartsWith("COL_SPHERE_"))
        {
            SphereCollider s = Undo.AddComponent<SphereCollider>(t.gameObject);
            s.center = f.sharedMesh.bounds.center;
            s.radius = f.sharedMesh.bounds.extents.y;
            c = s;
        }
        else
        {
            BoxCollider b = Undo.AddComponent<BoxCollider>(t.gameObject);
            b.center = f.sharedMesh.bounds.center;
            b.size = f.sharedMesh.bounds.size;
            c = b;
        }
        if (trigger) c.isTrigger = true;
        Hide(t);
        return true;
    }

    static void Hide(Transform t)
    {
        Renderer r = t.GetComponent<Renderer>();
        if (r == null) return;
        Undo.RecordObject(r, "Boisko");
        r.enabled = false;
    }

    // Lampy: wezly *_Swiatlo. Swiecace szkla: nazwy z "Klosz". Tablica wynikow swieci zawsze.
    static void SetLamps(bool on)
    {
        GameObject root = Root();
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("_Swiatlo"))
                foreach (Light l in t.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(l, "Boisko"); l.enabled = on; }
            if (t.name.Contains("Klosz"))
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) { Undo.RecordObject(r, "Boisko"); r.enabled = on; }
        }
    }
}
