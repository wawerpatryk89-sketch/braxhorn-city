// Umiesc w Assets/Editor. Wstaw model na scene, zaznacz jego glowny obiekt i wybierz menu Braxhorn > Lesny hangar.
// Ustawia tylko zaznaczony obiekt: LODGroup, kolidery, ukrycie siatek kolizyjnych, lampy i grupe KLIMAT.
// Nie zmienia polozenia, skali ani zadnej logiki gry.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class LesnyHangarSetup
{
    const string Menu = "Braxhorn/Lesny hangar/";

    [MenuItem(Menu + "1. LOD i kolizje")]
    static void Configure()
    {
        GameObject root = Root();
        if (root == null) return;
        int groups = 0, colliders = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("COL_")) { if (AddCollider(t)) colliders++; continue; }
            if (AddLod(t)) groups++;
        }
        Debug.Log("Lesny hangar: LODGroup " + groups + ", kolidery " + colliders);
    }

    [MenuItem(Menu + "2. Dzien (lampy wylaczone)")]
    static void Day() { SetLamps(false); }

    [MenuItem(Menu + "3. Noc (lampy wlaczone)")]
    static void Night() { SetLamps(true); }

    [MenuItem(Menu + "4. Klimat: wlacz lub wylacz")]
    static void ToggleMood()
    {
        GameObject root = Root();
        if (root == null) return;
        Transform t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "KLIMAT");
        if (t == null) { Debug.LogWarning("Nie ma wezla KLIMAT."); return; }
        Undo.RecordObject(t.gameObject, "Lesny hangar");
        t.gameObject.SetActive(!t.gameObject.activeSelf);
    }

    static GameObject Root()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) Debug.LogWarning("Zaznacz model hangaru na scenie.");
        return root;
    }

    // Wezel, ktory ma bezposrednie dzieci *_LOD0, dostaje jeden LODGroup.
    static bool AddLod(Transform t)
    {
        List<Renderer>[] r = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        foreach (Transform c in t)
            for (int i = 0; i < 3; i++)
                if (c.name.EndsWith("_LOD" + i)) r[i].AddRange(c.GetComponentsInChildren<Renderer>(true));
        if (r[0].Count == 0) return false;

        float[] h = Heights(t.name);
        List<LOD> lods = new List<LOD>();
        for (int i = 0; i < 3; i++)
            if (r[i].Count > 0) lods.Add(new LOD(h[i], r[i].ToArray()));

        LODGroup g = t.GetComponent<LODGroup>();
        if (g == null) g = Undo.AddComponent<LODGroup>(t.gameObject);
        g.SetLODs(lods.ToArray());
        g.RecalculateBounds();
        return true;
    }

    // Progi: ulamek wysokosci ekranu. Wnetrze znika najwczesniej, bryla i plac zostaja najdluzej.
    static float[] Heights(string n)
    {
        if (n == "WNETRZE" || n == "KLIMAT_WNETRZE") return new[] { .55f, .28f, .14f };
        if (n == "BRYLA" || n == "COKOL" || n == "SZKLO" || n == "PLAC" || n == "OGRODZENIE" || n == "KLIMAT_PLAC") return new[] { .45f, .18f, .01f };
        return new[] { .25f, .10f, .015f };
    }

    static bool AddCollider(Transform t)
    {
        MeshFilter f = t.GetComponent<MeshFilter>();
        if (f == null || f.sharedMesh == null) return false;
        foreach (Collider old in t.GetComponents<Collider>()) Undo.DestroyObjectImmediate(old);
        if (t.name.StartsWith("COL_CONVEX_"))
        {
            MeshCollider m = Undo.AddComponent<MeshCollider>(t.gameObject);
            m.sharedMesh = f.sharedMesh;
            m.convex = true;
        }
        else
        {
            BoxCollider b = Undo.AddComponent<BoxCollider>(t.gameObject);
            b.center = f.sharedMesh.bounds.center;
            b.size = f.sharedMesh.bounds.size;
        }
        Renderer r = t.GetComponent<Renderer>();
        if (r != null) { Undo.RecordObject(r, "Lesny hangar"); r.enabled = false; }
        return true;
    }

    // Swiatla maja nazwy *_Swiatlo, zarzace sie zarowki *_Zarowka.
    static void SetLamps(bool on)
    {
        GameObject root = Root();
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.EndsWith("_Swiatlo") && !t.name.EndsWith("_Zarowka")) continue;
            foreach (Light l in t.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(l, "Lesny hangar"); l.enabled = on; }
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) { Undo.RecordObject(r, "Lesny hangar"); r.enabled = on; }
        }
    }
}
