// Umiesc w Assets/Editor. Zaznacz na scenie wspolny obiekt nadrzedny modulow KOS_* i wybierz menu Braxhorn > Koszykowka.
// Dziala tylko na zaznaczonym obiekcie. Nie zmienia polozenia, skali ani innych obiektow sceny.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class KoszykowkaSetup
{
    const string Menu = "Braxhorn/Koszykowka/";

    [MenuItem(Menu + "1. Ustaw import tekstur (folder Textures)")]
    static void Textures()
    {
        string folder = FindTextures();
        if (folder == null) return;
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("KOS_ t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter t = AssetImporter.GetAtPath(path) as TextureImporter;
            if (t == null) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            bool color = name.EndsWith("_BC") || name.EndsWith("_E");
            t.textureType = name.EndsWith("_N") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = color;
            t.maxTextureSize = 4096;
            t.mipmapEnabled = true;
            t.streamingMipmaps = true;
            t.anisoLevel = 8;
            t.wrapMode = name.Contains("Maska") || name.Contains("Kaluze") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (name == "KOS_Zielen_BC") { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.5f; }
            TextureImporterPlatformSettings win = t.GetPlatformTextureSettings("Standalone");
            win.overridden = true;
            win.maxTextureSize = 4096;
            win.format = name.EndsWith("_N") ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
            t.SetPlatformTextureSettings(win);
            t.SaveAndReimport();
            n++;
        }
        Debug.Log("Koszykowka: ustawiono tekstury " + n);
    }

    // ORM (R okluzja, G chropowatosc, B metalicznosc) -> mapa URP Lit: R metalicznosc, G okluzja, A gladkosc = 1 - chropowatosc.
    // Potrzebne tylko wtedy, gdy materialy zamieniasz na URP/Lit. Shader glTFast czyta ORM bez zmian.
    [MenuItem(Menu + "2. Zbuduj mapy URP Lit z ORM")]
    static void BuildUrpMaps()
    {
        string folder = FindTextures();
        if (folder == null) return;
        foreach (string guid in AssetDatabase.FindAssets("KOS_ t:Texture2D", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith("_ORM.png")) continue;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            src.LoadImage(File.ReadAllBytes(path));
            Color32[] p = src.GetPixels32();
            for (int i = 0; i < p.Length; i++) p[i] = new Color32(p[i].b, p[i].r, 0, (byte)(255 - p[i].g));
            Texture2D dst = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
            dst.SetPixels32(p);
            string outPath = path.Replace("_ORM.png", "_MOS.png");
            File.WriteAllBytes(outPath, dst.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(dst);
            AssetDatabase.ImportAsset(outPath);
            TextureImporter t = AssetImporter.GetAtPath(outPath) as TextureImporter;
            if (t != null) { t.sRGBTexture = false; t.maxTextureSize = 4096; t.streamingMipmaps = true; t.SaveAndReimport(); }
        }
        Debug.Log("Koszykowka: mapy *_MOS gotowe, przypisz je do Metallic Map i Occlusion Map, Source = Metallic Alpha, Smoothness = 1");
    }

    [MenuItem(Menu + "3. LOD, kolizje i znaczniki trafien")]
    static void Configure()
    {
        GameObject root = Root();
        if (root == null) return;
        int groups = 0, colliders = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("COL_")) { if (AddCollider(t)) colliders++; }
            else if (t.name.StartsWith("TRIG_")) Hide(t);
            else if (AddLod(t)) groups++;
        }
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == "Kosz_1" || t.name == "Kosz_2" || t.name == "Kosz_3")
                if (t.GetComponent<KoszykowkaKosz>() == null) Undo.AddComponent<KoszykowkaKosz>(t.gameObject);
        Debug.Log("Koszykowka: LODGroup " + groups + ", kolidery " + colliders);
    }

    [MenuItem(Menu + "4. Dzien (lampy wylaczone)")]
    static void Day() { Lamps(false); }

    [MenuItem(Menu + "5. Noc (lampy wlaczone)")]
    static void Night() { Lamps(true); }

    [MenuItem(Menu + "6. Kaluze: wlacz lub wylacz")]
    static void Puddles()
    {
        GameObject root = Root();
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Where(x => x.name == "Kaluze_Po_Deszczu"))
        {
            Undo.RecordObject(t.gameObject, "Koszykowka");
            t.gameObject.SetActive(!t.gameObject.activeSelf);
        }
    }

    static GameObject Root()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null) Debug.LogWarning("Zaznacz na scenie obiekt z modulami KOS_*.");
        return root;
    }

    static string FindTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("KOS_Nawierzchnia_ORM t:Texture2D"))
            return Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guid)).Replace('\\', '/');
        Debug.LogWarning("Nie ma folderu Textures z mapami KOS_*.");
        return null;
    }

    // Wezel z bezposrednimi dziecmi *_LOD0 i *_LOD1 dostaje LODGroup. Sam LOD0 zostaje bez grupy.
    static bool AddLod(Transform t)
    {
        List<Renderer>[] r = { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
        foreach (Transform c in t)
            for (int i = 0; i < 3; i++)
                if (c.name.EndsWith("_LOD" + i)) r[i].AddRange(c.GetComponents<Renderer>());
        if (r[0].Count == 0 || r[1].Count == 0) return false;
        float[] h = Heights(t.name);
        List<LOD> lods = new List<LOD>();
        for (int i = 0; i < 3; i++) if (r[i].Count > 0) lods.Add(new LOD(h[i], r[i].ToArray()));
        LODGroup g = t.GetComponent<LODGroup>();
        if (g == null) g = Undo.AddComponent<LODGroup>(t.gameObject);
        g.SetLODs(lods.ToArray());
        g.RecalculateBounds();
        return true;
    }

    // Ulamek wysokosci ekranu. Plaskie nawierzchnie nie znikaja, male rekwizyty i dekale znikaja wczesniej.
    static float[] Heights(string n)
    {
        if (n.StartsWith("Boisko") || n.StartsWith("Polboisko") || n == "Plac" || n == "Rabaty_Gleba") return new[] { .30f, .08f, .0001f };
        if (n.StartsWith("Dekale")) return new[] { .40f, .15f, .15f };
        if (n.Contains("Rekwizyty") || n == "Kiosk_Wnetrze" || n == "Przepustka") return new[] { .35f, .15f, .05f };
        if (n.Contains("Siatka") || n.Contains("Obrecz") || n.Contains("Sprezyna")) return new[] { .05f, .02f, .004f };
        return new[] { .28f, .10f, .008f };
    }

    static bool AddCollider(Transform t)
    {
        MeshFilter f = t.GetComponent<MeshFilter>();
        if (f == null || f.sharedMesh == null) return false;
        foreach (Collider old in t.GetComponents<Collider>()) Undo.DestroyObjectImmediate(old);
        Bounds b = f.sharedMesh.bounds;
        if (t.name.StartsWith("COL_BOX_"))
        {
            BoxCollider c = Undo.AddComponent<BoxCollider>(t.gameObject);
            c.center = b.center;
            c.size = b.size;
        }
        else if (t.name.StartsWith("COL_CAPSULE_"))
        {
            CapsuleCollider c = Undo.AddComponent<CapsuleCollider>(t.gameObject);
            c.direction = 1;
            c.center = b.center;
            c.radius = Mathf.Max(b.size.x, b.size.z) * .5f;
            c.height = b.size.y;
        }
        else
        {
            MeshCollider c = Undo.AddComponent<MeshCollider>(t.gameObject);
            c.sharedMesh = f.sharedMesh;
            c.convex = t.name.StartsWith("COL_CONVEX_");
        }
        Hide(t);
        return true;
    }

    static void Hide(Transform t)
    {
        Renderer r = t.GetComponent<Renderer>();
        if (r == null) return;
        Undo.RecordObject(r, "Koszykowka");
        r.enabled = false;
    }

    // Swiatla maja w nazwie _Swiatlo, soczewki i lampy _Emisja. Cyfry i szyld zostaja wlaczone takze w dzien.
    static void Lamps(bool on)
    {
        GameObject root = Root();
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Contains("_Swiatlo"))
                foreach (Light l in t.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(l, "Koszykowka"); l.enabled = on; }
            if (t.name.EndsWith("_Soczewki_Emisja") || t.name == "Kiosk_Lampa_Emisja")
                foreach (Renderer r in t.GetComponents<Renderer>())
                {
                    MaterialPropertyBlock m = new MaterialPropertyBlock();
                    Color c = on ? Color.white : Color.black;
                    m.SetColor("_EmissionColor", c);
                    m.SetColor("emissiveFactor", c);
                    r.SetPropertyBlock(m);
                }
        }
    }
}
