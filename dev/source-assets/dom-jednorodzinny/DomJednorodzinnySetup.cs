// Umiesc w Assets/Editor. Wstaw model na scene, zaznacz jego glowny obiekt i wybierz menu Braxhorn > Dom jednorodzinny.
// Ustawia tylko zaznaczony obiekt: LODGroup, kolidery, ukrycie bryl kolizji, trawe bez cienia i lampy.
// Nie zmienia polozenia, skali ani zadnej logiki gry.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class DomJednorodzinnySetup
{
    const string Menu = "Braxhorn/Dom jednorodzinny/";
    const string UndoName = "Dom jednorodzinny";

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
            if (t.name.StartsWith("Trawa_kepki") || t.name.StartsWith("Trawnik")) NoShadow(t);
        }
        Debug.Log("Dom jednorodzinny: LODGroup " + groups + ", kolidery " + colliders);
    }

    [MenuItem(Menu + "2. Dzien (lampy wylaczone)")]
    static void Day() { SetLamps(false); }

    [MenuItem(Menu + "3. Noc (lampy wlaczone)")]
    static void Night() { SetLamps(true); }

    [MenuItem(Menu + "4. Wnetrze: wlacz lub wylacz")]
    static void ToggleInterior()
    {
        GameObject root = Root();
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == "WNETRZE")
            {
                Undo.RecordObject(t.gameObject, UndoName);
                t.gameObject.SetActive(!t.gameObject.activeSelf);
                return;
            }
        Debug.LogWarning("Nie ma wezla WNETRZE.");
    }

    static GameObject Root()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) Debug.LogWarning("Zaznacz model domu na scenie.");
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

        float[] h = Heights(t);
        List<LOD> lods = new List<LOD>();
        for (int i = 0; i < 3; i++)
            if (r[i].Count > 0) lods.Add(new LOD(h[i], r[i].ToArray()));

        LODGroup g = t.GetComponent<LODGroup>();
        if (g == null) g = Undo.AddComponent<LODGroup>(t.gameObject);
        g.SetLODs(lods.ToArray());
        g.RecalculateBounds();
        return true;
    }

    // Progi: ulamek wysokosci ekranu. Wnetrza i trawa znikaja najwczesniej, bryla i dach zostaja najdluzej.
    static float[] Heights(Transform t)
    {
        if (t.name.StartsWith("Trawa_kepki")) return new[] { .05f, .03f, .02f };
        if (t.parent != null && t.parent.name == "WNETRZE") return new[] { .50f, .25f, .10f };
        if (t.name == "BRYLA" || t.name == "DACH" || t.name == "STOLARKA" || t.name == "SZKLO") return new[] { .40f, .15f, .008f };
        return new[] { .30f, .12f, .01f };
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
        if (r != null) { Undo.RecordObject(r, UndoName); r.enabled = false; }
        return true;
    }

    static void NoShadow(Transform t)
    {
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
        {
            Undo.RecordObject(r, UndoName);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // Swiatla maja nazwy *_Swiatlo.
    static void SetLamps(bool on)
    {
        GameObject root = Root();
        if (root == null) return;
        foreach (Light l in root.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(l, UndoName); l.enabled = on; }
    }
}
