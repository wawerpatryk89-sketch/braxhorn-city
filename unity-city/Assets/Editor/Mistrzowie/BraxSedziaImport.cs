using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class BraxSedziaImport
{
    const string Source = "Assets/Source/Mistrzowie/Sedziowie/";
    const string Destination = "Assets/PlayableGenerated/Mistrzowie/Sedziowie";
    [Serializable] sealed class Dane
    {
        public int fps;
        public string id;
        public Fragment[] clips;
    }
    [Serializable] sealed class Fragment
    {
        public string name, audio, @event;
        public int first, last;
        public float speechDelay, signal;
    }

    [MenuItem("Tools/BRAXHORN/Sedziowie/Utworz A1 i A2")]
    public static void Utworz()
    {
        foreach (var id in new[] { "A1", "A2" })
            if (File.Exists(Destination + "/Sedzia_" + id + ".prefab"))
                throw new InvalidOperationException("Istnieje już prefab " + id + ". Zachowaj własne zmiany przed ponownym importem.");
        Folder(Destination);
        UtworzJednego("A1");
        UtworzJednego("A2");
        AssetDatabase.SaveAssets();
        Debug.Log("BRAXHORN | Dwa modele sędziów, po 18 gestów i 17 kwestii.");
    }

    // Arena buduje własne powiązanie z prefabem. Zachowaj ręcznie przygotowany egzemplarz.
    public static void Montuj(Transform rodzic, int nr, Vector3 srodek, float promien)
    {
        if (!rodzic || (nr != 1 && nr != 2) || promien <= 0f)
            throw new ArgumentException("Nieprawidłowa mata dla sędziego");
        string id = "A" + nr, cel = Destination + "/Sedzia_" + id + ".prefab";
        if (!File.Exists(cel))
        {
            Folder(Destination);
            UtworzJednego(id);
        }
        var prefab = Wczytaj<GameObject>(cel).GetComponent<BraxSedzia>();
        if (!prefab) throw new InvalidDataException("Brak prezentera sędziego " + id);
        var miejsce = new GameObject("Sędzia gali " + id).transform;
        miejsce.SetParent(rodzic, false);
        miejsce.localPosition = srodek;
        var prowadzacy = miejsce.gameObject.AddComponent<BraxSedziaGali>();
        prowadzacy.arena = nr;
        prowadzacy.promien = promien;
        prowadzacy.prefab = prefab;
        Debug.Log("BRAXHORN | Sędzia " + id + " na macie " + cel);
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int ix = path.LastIndexOf('/');
        if (ix < 0) throw new DirectoryNotFoundException(path);
        Folder(path.Substring(0, ix));
        AssetDatabase.CreateFolder(path.Substring(0, ix), path.Substring(ix + 1));
    }

    static T Wczytaj<T>(string path) where T : Object
    {
        var v = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!v) throw new FileNotFoundException(path);
        return v;
    }

    static Texture2D Mapa(string path, bool normal)
    {
        var t = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!t) throw new FileNotFoundException(path);
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.sRGBTexture = !normal;
        t.mipmapEnabled = true;
        t.streamingMipmaps = true;
        t.maxTextureSize = 1024;
        t.isReadable = false;
        t.filterMode = FilterMode.Trilinear;
        var a = t.GetPlatformTextureSettings("Android");
        a.overridden = true;
        a.maxTextureSize = 1024;
        a.format = normal ? TextureImporterFormat.ETC2_RGBA8 : TextureImporterFormat.ETC2_RGB4;
        a.compressionQuality = 100;
        t.SetPlatformTextureSettings(a);
        t.SaveAndReimport();
        return Wczytaj<Texture2D>(path);
    }

    static void UtworzJednego(string id)
    {
        string src = Source + id + "/", path = src + "Sedzia_" + id + ".fbx";
        var data = JsonUtility.FromJson<Dane>(File.ReadAllText(src + "Clips.json"));
        if (data.id != id || data.fps != 24 || data.clips.Length != 18)
            throw new InvalidDataException(src);
        var imp = (ModelImporter)AssetImporter.GetAtPath(path);
        if (!imp) throw new FileNotFoundException(path);
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = true;
        imp.importBlendShapes = true;
        imp.optimizeGameObjects = false;
        imp.animationCompression = ModelImporterAnimationCompression.Off;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
        imp.SaveAndReimport();
        imp = (ModelImporter)AssetImporter.GetAtPath(path);
        var take = imp.defaultClipAnimations.Single();
        if (Math.Abs(take.lastFrame - take.firstFrame - (data.clips.Last().last - 1)) > .25f)
            throw new InvalidDataException("Sprawdź zakres animacji FBX " + id);
        imp.clipAnimations = data.clips.Select(c => new ModelImporterClipAnimation {
            name = c.name, takeName = take.takeName,
            firstFrame = take.firstFrame + c.first - 1,
            lastFrame = take.firstFrame + c.last - 1,
            loopTime = c.name == "Watch", loopPose = false,
            keepOriginalOrientation = true, keepOriginalPositionY = true, keepOriginalPositionXZ = true
        }).ToArray();
        imp.SaveAndReimport();
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
        var ruchy = data.clips.Select(c => new BraxSedzia.Ruch {
            nazwa = c.name, klip = clips.Single(a => a.name == c.name),
            glos = string.IsNullOrEmpty(c.audio) ? null : Wczytaj<AudioClip>(src + c.audio),
            opoznienie = c.speechDelay, sygnal = c.@event, czasSygnalu = c.signal
        }).ToArray();
        if (ruchy.Count(d => d.glos != null) != 17 ||
            ruchy.Any(d => d.glos && d.opoznienie + d.glos.length > d.klip.length + .01f))
            throw new InvalidDataException("Niezgodne ścieżki dźwiękowe " + id);
        var shader = Shader.Find("Standard");
        if (!shader) throw new InvalidOperationException("Brak shadera Standard");
        string matPath = Destination + "/Stroj_" + id + ".mat";
        var tex = Mapa(src + "Color.png", false);
        var normal = Mapa(src + "Normal.png", true);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        mat.mainTexture = tex;
        mat.SetTexture("_BumpMap", normal);
        mat.SetFloat("_BumpScale", .48f);
        mat.SetFloat("_Glossiness", .32f);
        mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Wczytaj<GameObject>(path), scene);
            var body = go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x => x.name == "Referee_" + id);
            if (body.sharedMesh.blendShapeCount < 8) throw new InvalidDataException("Brak mimiki " + id);
            var slots = body.sharedMaterials;
            slots[0] = mat;
            body.sharedMaterials = slots;
            var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            anim.applyRootMotion = false;
            var au = go.AddComponent<AudioSource>();
            au.playOnAwake = false;
            au.spatialBlend = .65f;
            au.minDistance = 4f;
            au.maxDistance = 42f;
            go.AddComponent<BraxSedzia>().Ustaw(ruchy);
            string target = Destination + "/Sedzia_" + id + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(go, target, out bool ok);
            if (!ok) throw new IOException(target);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
