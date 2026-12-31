// Umiesc w Assets/Editor. Zaznacz wstawiony na scene model i wybierz menu Braxhorn > Magazyn.
// Ustawia tylko zaznaczony obiekt: LODGroup, kolidery i ukrycie siatek kolizyjnych.
// Nie zmienia polozenia, skali ani zadnej logiki gry.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class MagazynSetup
{
    const string Menu = "Braxhorn/Magazyn/";

    [MenuItem(Menu + "1. LOD i kolizje")]
    static void Configure()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) { Debug.LogWarning("Zaznacz model magazynu na scenie."); return; }
        Transform[] all = root.GetComponentsInChildren<Transform>(true);

        int groups = 0, colliders = 0;
        foreach (Transform t in all)
        {
            if (t.name.StartsWith("COL_")) { if (AddCollider(t)) colliders++; continue; }
            if (AddLod(t)) groups++;
        }
        Debug.Log("Magazyn: LODGroup " + groups + ", kolidery " + colliders);
    }

    [MenuItem(Menu + "2. Dzien (lampy zewnetrzne wylaczone)")]
    static void Day() { SetNight(false); }

    [MenuItem(Menu + "3. Noc (lampy zewnetrzne wlaczone)")]
    static void Night() { SetNight(true); }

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

    // Progi: ulamek wysokosci ekranu. Wnetrze znika najwczesniej.
    static float[] Heights(string n)
    {
        if (n == "WNETRZE" || n == "LAMPY_WNETRZE" || n == "DEKALE_WNETRZE") return new[] { .55f, .28f, .14f };
        if (n == "BRYLA" || n == "SZKLO_BRYLA" || n == "PLAC" || n == "DEKALE_PLAC") return new[] { .45f, .18f, .01f };
        return new[] { .25f, .10f, .015f };
    }

    static bool AddCollider(Transform t)
    {
        MeshFilter f = t.GetComponent<MeshFilter>();
        if (f == null || f.sharedMesh == null) return false;
        foreach (Collider old in t.GetComponents<Collider>()) Undo.DestroyObjectImmediate(old);
        if (t.name.EndsWith("_CVX"))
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
        if (r != null) { Undo.RecordObject(r, "Magazyn"); r.enabled = false; }
        return true;
    }

    static void SetNight(bool on)
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) return;
        Transform t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "SWIATLA_NOC");
        if (t == null) return;
        Undo.RecordObject(t.gameObject, "Magazyn");
        t.gameObject.SetActive(on);
    }
}
