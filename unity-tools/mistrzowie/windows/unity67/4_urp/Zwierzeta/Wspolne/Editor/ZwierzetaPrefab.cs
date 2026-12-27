// Sklada gotowe prefaby zwierzat z plikow GLB: poziomy LOD, dzwieki, zachowanie, wiatr.
// Material jest kopia materialu z GLB z tymi samymi mapami, tylko skompresowanymi (folder Tekstury): z GLB wchodza bez kompresji, prawie 300 MB na jedno zwierze.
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
        if (imported.Any(p => p.StartsWith(Dir) && p.EndsWith(".glb") && Typ(p) == null && Path.GetFileNameWithoutExtension(p).Contains("_"))) EditorApplication.delayCall += () => Debug.Log("BRAX_KLIPY " + Doklej());
    }
    // Ustawienia map ustawiane wprost, a nie w OnPreprocessTexture: sama obecność takiej metody w projekcie każe Unity wczytać od nowa WSZYSTKIE tekstury miasta.
    static void Mapy(string folder)
    {
        if (!Directory.Exists(folder + "Tekstury")) return; foreach (var f in Directory.GetFiles(folder + "Tekstury", "*.png"))
        {
            string p = f.Replace('\\', '/'); var t = AssetImporter.GetAtPath(p) as TextureImporter; if (!t) continue; bool n = p.Contains("_Normalna"); var u = t.GetPlatformTextureSettings("Standalone"); var fo = n ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; if (u.overridden && u.format == fo) continue;
            t.textureType = n ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = p.Contains("_Kolor"); t.mipmapEnabled = true; t.streamingMipmaps = true; t.anisoLevel = 4; t.maxTextureSize = 4096; t.alphaSource = TextureImporterAlphaSource.None; t.wrapMode = TextureWrapMode.Repeat;
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 4096, format = fo, compressionQuality = 50 }); t.SaveAndReimport();
        }
    }
    static Material Lekki(Material m, string folder, string zwierze)
    {
        if (!m) return m; string kat = folder + "Materialy", p = kat + "/" + m.name + ".mat"; if (!AssetDatabase.IsValidFolder(kat)) AssetDatabase.CreateFolder(folder.TrimEnd('/'), "Materialy"); var n = new Material(m) { name = m.name }; int ile = 0;
        foreach (var w in m.GetTexturePropertyNames()) { var t = m.GetTexture(w); if (!t) continue; var z = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Tekstury/" + t.name + ".png"); if (z) { n.SetTexture(w, z); ile++; } else Debug.LogWarning(zwierze + ": brak skompresowanej mapy " + t.name + " (" + w + ")"); }
        var stary = AssetDatabase.LoadAssetAtPath<Material>(p); if (stary) { EditorUtility.CopySerialized(n, stary); EditorUtility.SetDirty(stary); UnityEngine.Object.DestroyImmediate(n); n = stary; } else AssetDatabase.CreateAsset(n, p); Debug.Log(zwierze + ": material " + m.name + ", shader " + m.shader.name + ", map " + ile); return n;
    }
    static Type Typ(string glb) { string n = Path.GetFileNameWithoutExtension(glb); return TypeCache.GetTypesDerivedFrom<Zwierze>().FirstOrDefault(x => x.Name == n && !x.IsAbstract); }

    [MenuItem("Zwierzeta/Zbuduj prefaby")] public static void Wszystkie() { Zbuduj(true); }

    // DODATKOWE KLIPY (27.12.2026): plik <Zwierze>_<cokolwiek>.glb w folderze zwierzęcia ma sam szkielet i nowe animacje (np. Malpa_Drzewo.glb: Wspina, Schodzi, Na_pniu).
    // Ich klipy są dopisywane do gotowego prefabu; modelu, materiałów i dźwięków to nie rusza.
    [MenuItem("Zwierzeta/Dopisz dodatkowe klipy")] public static void DoklejMenu() { Debug.Log("BRAX_KLIPY " + Doklej()); }
    public static string Doklej()
    {
        var w = new List<string>();
        foreach (var glb in Directory.GetFiles(Dir, "*_*.glb", SearchOption.AllDirectories).Select(x => x.Replace('\\', '/')))
        {
            string n = Path.GetFileNameWithoutExtension(glb), kto = n.Substring(0, n.IndexOf('_')), prefab = Path.GetDirectoryName(glb).Replace('\\', '/') + "/" + kto + ".prefab"; if (Typ(glb) != null || !File.Exists(prefab)) continue;
            var nowe = AssetDatabase.LoadAllAssetsAtPath(glb).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).ToArray(); if (nowe.Length == 0) { w.Add(n + ": brak klipów w pliku"); continue; }
            var go = PrefabUtility.LoadPrefabContents(prefab); try
            {
                var z = go.GetComponent<Zwierze>(); if (!z) { w.Add(n + ": prefab bez Zwierze"); continue; } var l = (z.klipy ?? new AnimationClip[0]).Where(c => c && !nowe.Any(x => x.name == c.name)).ToList(); int bylo = l.Count; l.AddRange(nowe);
                if (z.klipy != null && z.klipy.Length == l.Count && z.klipy.SequenceEqual(l)) { w.Add(n + ": bez zmian (" + l.Count + ")"); continue; }
                z.klipy = l.ToArray(); PrefabUtility.SaveAsPrefabAsset(go, prefab); w.Add(kto + ": " + bylo + " + " + nowe.Length + " klipów [" + string.Join(", ", nowe.Select(c => c.name + " " + c.length.ToString("F2") + " s" + (c.isLooping ? "" : " bez pętli"))) + "]");
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }
        AssetDatabase.SaveAssets(); return w.Count == 0 ? "nie ma dodatkowych plików" : string.Join(" | ", w);
    }

    static void Zbuduj(bool odNowa)
    {
        foreach (var glb in Directory.GetFiles(Dir, "*.glb", SearchOption.AllDirectories).Select(x => x.Replace('\\', '/')))
        {
            var typ = Typ(glb); string prefab = Path.ChangeExtension(glb, ".prefab"), folder = Path.GetDirectoryName(glb).Replace('\\', '/') + "/", n = Path.GetFileNameWithoutExtension(glb);
            if (typ == null || (!odNowa && File.Exists(prefab))) continue;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(glb); if (!model) { Debug.LogError(n + ": Unity nie wczytalo " + glb + ". Dodaj pakiet com.unity.cloud.gltfast w Package Manager."); continue; }
            Mapy(folder); var go = (GameObject)PrefabUtility.InstantiatePrefab(model); go.name = n;
            if (Directory.Exists(folder + "Tekstury")) { var mapa = new Dictionary<Material, Material>(); foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) { if (!ms[i]) continue; if (!mapa.TryGetValue(ms[i], out var nm)) mapa[ms[i]] = nm = Lekki(ms[i], folder, n); ms[i] = nm; } r.sharedMaterials = ms; } }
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
