// Sklada gotowe prefaby zwierzat z plikow GLB: poziomy LOD, dzwieki, zachowanie, wiatr. Nie tworzy materialow ani shaderow.
// Dziala sam po wgraniu folderu. Recznie: menu Zwierzeta > Zbuduj prefaby. Wymaga importera GLB (pakiet com.unity.cloud.gltfast).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public class ZwierzetaPrefab : AssetPostprocessor
{
    const string Dir = "Assets/Zwierzeta/";

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Any(p => p.StartsWith(Dir) && p.EndsWith(".glb") && !File.Exists(Path.ChangeExtension(p, ".prefab")) && Typ(p) != null)) EditorApplication.delayCall += () => Zbuduj(false);
    }
    static Type Typ(string glb) { string n = Path.GetFileNameWithoutExtension(glb); return TypeCache.GetTypesDerivedFrom<Zwierze>().FirstOrDefault(x => x.Name == n && !x.IsAbstract); }

    [MenuItem("Zwierzeta/Zbuduj prefaby")] static void Wszystkie() { Zbuduj(true); }

    static void Zbuduj(bool odNowa)
    {
        foreach (var glb in Directory.GetFiles(Dir, "*.glb", SearchOption.AllDirectories).Select(x => x.Replace('\\', '/')))
        {
            var typ = Typ(glb); string prefab = Path.ChangeExtension(glb, ".prefab"), folder = Path.GetDirectoryName(glb).Replace('\\', '/') + "/", n = Path.GetFileNameWithoutExtension(glb);
            if (typ == null || (!odNowa && File.Exists(prefab))) continue;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(glb); if (!model) { Debug.LogError(n + ": Unity nie wczytalo " + glb + ". Dodaj pakiet com.unity.cloud.gltfast w Package Manager."); continue; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model); go.name = n;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.updateWhenOffscreen = false; r.quality = SkinQuality.Bone4; }
            Zwierze.Poziomy(go);
            var au = go.AddComponent<AudioSource>(); au.playOnAwake = false; au.spatialBlend = 1; au.minDistance = 1.5f; au.maxDistance = 35;
            go.AddComponent<ZwierzeWiatr>(); var z = (Zwierze)go.AddComponent(typ);
            z.klipy = AssetDatabase.LoadAllAssetsAtPath(glb).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray();
            var grupy = new SortedDictionary<string, List<AudioClip>>();
            if (Directory.Exists(folder + "Dzwieki")) foreach (var f in Directory.GetFiles(folder + "Dzwieki", "*.wav").OrderBy(x => x))
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/')); if (!c) continue; string k = Regex.Replace(c.name.Substring(c.name.IndexOf('_') + 1), "_[0-9]+$", "");
                if (!grupy.ContainsKey(k)) grupy[k] = new List<AudioClip>(); grupy[k].Add(c);
            }
            z.dzwieki = grupy.Select(g => new Zwierze.Dzwiek { nazwa = g.Key, klipy = g.Value.ToArray() }).ToArray();
            PrefabUtility.SaveAsPrefabAsset(go, prefab); UnityEngine.Object.DestroyImmediate(go); Debug.Log(n + ": prefab gotowy, " + z.klipy.Length + " animacji, " + z.dzwieki.Length + " grup dzwiekow - " + prefab);
        }
        AssetDatabase.SaveAssets();
    }
}
