using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Modele kolekcji mebli z paczki braxhorn-windows-meble: pliki .glb niosą samą bryłę i nazwy materiałów, a materiały i tekstury są wspólne
// dla całej kolekcji (materialy.json, tex/*.jpg). Dzięki temu 46 mebli z wersjami i długościami kosztuje w pamięci tyle, co jeden komplet tkanin.
public static class BraxMebleModele
{
    [Serializable] sealed class Opis { public string n, t; public float r, g, b, szor, met, sila, er, eg, eb, es, alfa; }
    [Serializable] sealed class Spis { public Opis[] m; }
    static readonly string[] Katalogi = { "Assets/Windows/Modele/Meble/", "Assets/Source/Mistrzowie/Meble/" };
    const string Wyjscie = "Assets/PlayableGenerated/Mistrzowie/Meble";
    static Dictionary<string, Material> materialy; static readonly Dictionary<string, GameObject> gotowe = new Dictionary<string, GameObject>();
    static string kat;

    static string Katalog()
    {
        if (kat != null && Directory.Exists(kat)) return kat;
        foreach (var k in Katalogi) if (File.Exists(k + "materialy.json")) return kat = k;
        return null;
    }
    static Texture2D Tekstura(string plik, bool wypukla)
    {
        string p = Katalog() + "tex/" + plik; if (!File.Exists(p)) return null;
        if (AssetImporter.GetAtPath(p) is TextureImporter i && (i.sRGBTexture == wypukla || i.wrapMode != TextureWrapMode.Repeat || i.textureShape != TextureImporterShape.Texture2D || i.maxTextureSize != 1024))
        {
            i.textureType = TextureImporterType.Default; i.textureShape = TextureImporterShape.Texture2D; i.sRGBTexture = !wypukla; i.wrapMode = TextureWrapMode.Repeat;
            i.mipmapEnabled = true; i.anisoLevel = 4; i.maxTextureSize = 1024; i.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
    }
    static Material Material(string nazwa)
    {
        if (materialy == null)
        {
            materialy = new Dictionary<string, Material>();
            foreach (var o in JsonUtility.FromJson<Spis>(File.ReadAllText(Katalog() + "materialy.json")).m)
            {
                Color? e = o.es > 0f ? new Color(o.er, o.eg, o.eb) * Mathf.Min(o.es, 1.6f) : (Color?)null; bool szklo = o.alfa < .99f;
                var k = new Color(o.r, o.g, o.b, 1f).gamma; k.a = o.alfa;
                var m = BraxChampionsHarbour.Surface("meble_" + o.n, k, o.szor, o.met, e, szklo);
                if (o.t.Length > 0)
                {
                    var t = Tekstura(o.t + "_kolor.jpg", false); if (t) m.SetTexture("_MainTex", t);
                    var w = Tekstura(o.t + "_norm.jpg", true); if (w) { m.SetTexture("_BumpMap", w); m.SetFloat("_NormalEncoding", 0f); m.SetFloat("_BumpScale", o.sila); }
                }
                BraxChampionsInteriorLight.Apply(m, .9f); EditorUtility.SetDirty(m); materialy[o.n] = m;
            }
        }
        return materialy.TryGetValue(nazwa, out var r) && r ? r : null;
    }

    /// <summary>Gotowy mebel (prefab z materiałami gry) albo null, gdy paczki nie ma.</summary>
    public static GameObject Daj(string id)
    {
        if (Katalog() == null) return null;
        if (gotowe.TryGetValue(id, out var g) && g) return g;
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Katalog() + id + ".glb"); if (!src) { Debug.LogWarning("BRAXHORN_MEBLE brak modelu " + id); return null; }
        var o = (GameObject)UnityEngine.Object.Instantiate(src); o.name = id; o.transform.position = Vector3.zero;
        foreach (var c in o.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
        foreach (var r in o.GetComponentsInChildren<Renderer>(true))
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                string n = ms[i] ? ms[i].name.Replace(" (Instance)", "").Trim() : ""; var m = Material(n);
                if (m) ms[i] = m; else Debug.LogWarning("BRAXHORN_MEBLE brak materiału " + n + " w " + id);
            }
            r.sharedMaterials = ms;
        }
        Directory.CreateDirectory(Wyjscie); AssetDatabase.Refresh();
        var p = PrefabUtility.SaveAsPrefabAsset(o, Wyjscie + "/" + id + ".prefab"); UnityEngine.Object.DestroyImmediate(o);
        return gotowe[id] = p;
    }
}
