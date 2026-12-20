using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Pliki MM127 V10 są już przeliczone na metry sceny Unity i zawierają pozycje świata.
internal static class BraxNabrzezeMM127
{
    const string Nazwa = "PANORAMA V2 | wiadukt nad promenadą";
    const string Plik = "Assets/Braxhorn/PanoramaV2/PanoramaV2.glb";

    internal static Transform Model(string path, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) throw new InvalidOperationException("MM127 – brak modelu " + path);
        var model = Object.Instantiate(prefab, parent, false).transform;
        model.localPosition = Vector3.zero;
        model.localRotation = Quaternion.Euler(0, 180, 0);
        model.localScale = Vector3.one;
        return model;
    }

    internal static void Petla(Transform model, string path, string id)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(c => c.length > 0 && !c.name.StartsWith("__preview__", StringComparison.Ordinal)).ToArray();
        if (clips.Length != 1) throw new InvalidOperationException(id + " – oczekiwano jednej animacji sceny, wczytano " + clips.Length);
        var clip = clips[0];
        var player = model.GetComponent<Animation>();
        if (!player) player = model.gameObject.AddComponent<Animation>();
        var animator = model.GetComponent<Animator>();
        if (animator) animator.enabled = false;
        if (!clip.legacy)
        {
            var copy = Object.Instantiate(clip);
            copy.legacy = true;
            copy.name = id;
            var file = "Assets/PlayableGenerated/Mistrzowie/" + id + ".anim";
            var saved = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
            if (saved)
            {
                EditorUtility.CopySerialized(copy, saved);
                Object.DestroyImmediate(copy);
                clip = saved;
            }
            else
            {
                AssetDatabase.CreateAsset(copy, file);
                clip = copy;
            }
        }
        player.AddClip(clip, id);
        player.clip = clip;
        player.wrapMode = WrapMode.Loop;
        player.playAutomatically = true;
        player.enabled = true;
    }

    internal static Bounds Obrys(GameObject obj)
    {
        var list = obj.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r is MeshRenderer).ToArray();
        if (list.Length == 0) throw new InvalidOperationException("Brak widocznych siatek " + obj.name);
        var box = list[0].bounds;
        foreach (var r in list) box.Encapsulate(r.bounds);
        return box;
    }

    internal static void Panorama()
    {
        if (GameObject.Find(Nazwa)) throw new InvalidOperationException("Panorama V2 jest już w scenie");
        var root = new GameObject(Nazwa);
        try
        {
            var model = Model(Plik, root.transform);
            Petla(model, Plik, "MM127_Panorama");
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var name = f.name;
                // Pokład, schody, szklane podłogi i obie krawędzie. Strugi, huśtawki i nasadzenia pozostają ruchome.
                if (!f.sharedMesh || name.StartsWith("08 ") || name.StartsWith("09 ")) continue;
                if (!(name.Contains("Deski") || name.Contains("Wapień") || name.Contains("Tafle barierek") ||
                      name.Contains("Podłoga") || name.Contains("Winda") || name.Contains("Stal morska") ||
                      name.Contains("Lina piaskowa") || name.Contains("Orzech"))) continue;
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
            Kontrola(root);
        }
        catch
        {
            Object.DestroyImmediate(root);
            throw;
        }
    }

    static void Kontrola(GameObject root)
    {
        var b = Obrys(root);
        var c = root.GetComponentsInChildren<MeshCollider>();
        if (Mathf.Abs(b.min.x - 620f) > 1f || Mathf.Abs(b.max.x - 900f) > 1f ||
            b.min.z < -186f || b.max.z > -158f || b.max.y < 14f ||
            !c.Any(x => x.name.Contains("Tafle barierek")) || !c.Any(x => x.name.Contains("Podłoga")) ||
            !c.Any(x => x.name.StartsWith("06 ") && x.name.Contains("Deski")) ||
            !root.GetComponentsInChildren<Animation>().Any(a => a.enabled && a.clip))
            throw new InvalidOperationException("Panorama V2 – sprawdź położenie, schody, szkło i animację");
    }

    internal static void Sprawdz(Scene scene)
    {
        var roots = scene.GetRootGameObjects().Where(x => x.name == Nazwa).ToArray();
        if (roots.Length != 1) throw new InvalidOperationException("Nieprawidłowa liczba wiaduktów Panorama V2");
        Kontrola(roots[0]);
    }
}
