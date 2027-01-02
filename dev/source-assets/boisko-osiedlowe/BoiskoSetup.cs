// Umiesc w Assets/Editor. Wstaw moduly GLB pod jeden pusty obiekt, zaznacz go i wybierz menu Braxhorn > Boisko.
// Ustawia tylko zaznaczony obiekt: LODGroup, kolidery, wyzwalacze, lampy, deszcz, wnetrze. Nie zmienia polozenia, skali ani logiki gry.
// Na dole pliku: ustawienia importu map z folderu z plikami BO_*_4K.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class BoiskoSetup
{
    const string Menu = "Braxhorn/Boisko/";

    [MenuItem(Menu + "1. LOD, kolizje i wyzwalacze")]
    static void Configure()
    {
        GameObject root = Root();
        if (root == null) return;
        int groups = 0, colliders = 0, triggers = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("COL_")) { if (AddCollider(t, false)) colliders++; }
            else if (t.name.StartsWith("TRG_")) { if (AddCollider(t, true)) triggers++; }
            else if (t.name.StartsWith("OBRYS_")) Hide(t);
            else if (AddLod(t)) groups++;
        }
        SetActive(root, false, "WARSTWA_DESZCZ");
        Debug.Log("Boisko: LODGroup " + groups + ", kolidery " + colliders + ", wyzwalacze " + triggers);
    }

    [MenuItem(Menu + "2. Dzien (lampy wylaczone)")]
    static void Day() { SetLamps(false); }

    [MenuItem(Menu + "3. Noc (lampy wlaczone)")]
    static void Night() { SetLamps(true); }

    [MenuItem(Menu + "4. Deszcz: wlacz lub wylacz mokra kostke")]
    static void ToggleRain() { Toggle("WARSTWA_DESZCZ"); }

    [MenuItem(Menu + "5. Wnetrze: wlacz lub wylacz")]
    static void ToggleInterior() { Toggle("PAWILON_WNETRZE", "RUCHOME_Wnetrze", "SWIATLA_Wnetrze"); }

    [MenuItem(Menu + "6. Male rekwizyty: wlacz lub wylacz")]
    static void ToggleProps() { Toggle("REKWIZYTY"); }

    static GameObject Root()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) Debug.LogWarning("Zaznacz obiekt boiska na scenie.");
        return root;
    }

    static void SetActive(GameObject root, bool on, string n)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == n) { Undo.RecordObject(t.gameObject, "Boisko"); t.gameObject.SetActive(on); }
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

    // Wezel, ktory ma bezposrednie dzieci *_LOD0..2, dostaje jeden LODGroup. Brak poziomu = obiekt znika z tej odleglosci.
    static bool AddLod(Transform t)
    {
        List<Renderer>[] r = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        foreach (Transform c in t)
            for (int i = 0; i < 3; i++)
                if (c.name.EndsWith("_LOD" + i)) r[i].AddRange(c.GetComponentsInChildren<Renderer>(true));
        if (r[0].Count + r[1].Count + r[2].Count == 0) return false;

        bool inside = Under(t, "PAWILON_WNETRZE") || Under(t, "RUCHOME_Wnetrze");
        bool big = t.name.StartsWith("Murawa") || t.name.StartsWith("Nawierzchnia") || t.name.StartsWith("Odwodnienie") || t.name.StartsWith("Ogrodzenie") || t.name.StartsWith("Siatka_Pilkochwyt") || t.name.StartsWith("Pilkochwyt") || t.name.StartsWith("Slady") || t.name.StartsWith("Mokra");
        float[] h = inside ? new[] { .50f, .25f, .05f } : big ? new[] { .60f, .30f, .01f } : new[] { .22f, .08f, .012f };
        List<LOD> lods = new List<LOD>();
        for (int i = 0; i < 3; i++)
            if (r[i].Count > 0) lods.Add(new LOD(h[i], r[i].ToArray()));
        // Ostatni istniejacy poziom zostaje widoczny az do progu znikania, takze gdy nie ma LOD2.
        LOD last = lods[lods.Count - 1];
        last.screenRelativeTransitionHeight = inside ? .05f : big ? .01f : r[2].Count > 0 ? .012f : .02f;
        lods[lods.Count - 1] = last;
        LODGroup g = t.GetComponent<LODGroup>();
        if (g == null) g = Undo.AddComponent<LODGroup>(t.gameObject);
        g.SetLODs(lods.ToArray());
        g.RecalculateBounds();
        return true;
    }

    static bool Under(Transform t, string n)
    {
        for (; t != null; t = t.parent) if (t.name == n) return true;
        return false;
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

// Ustawienia importu map: kolor w sRGB, normalne i dane liniowo, mipmapy wlaczone, rozmiar 4096.
public class BoiskoMapy : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (!n.StartsWith("BO_") || !n.EndsWith("_4K")) return;
        TextureImporter t = (TextureImporter)assetImporter;
        bool color = n.Contains("BaseColor");
        t.textureType = n.Contains("_Normal_") ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = color;
        t.alphaIsTransparency = n.Contains("BaseColorAlpha");
        t.mipmapEnabled = true;
        t.streamingMipmaps = true;
        t.anisoLevel = 8;
        t.maxTextureSize = 4096;
        t.wrapMode = TextureWrapMode.Repeat;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
    }
}
