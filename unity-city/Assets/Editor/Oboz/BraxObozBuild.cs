using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Isolated first-device REVIEW. Does not call city/estate builders or claim content-update support.
public static class BraxObozBuild
{
    const string Package = "com.braxhorn.oboz";
    public const string StartScene = "Assets/PlayableGenerated/Oboz/BraxhornObozStart.unity";
    const string StateFile = "Assets/PlayableGenerated/Oboz/build-state.json";
    const string Profile = "oboz/android/arm64/il2cpp/gles3/astc/linear/v1";
    static readonly string[] Scenes = { StartScene, BraxObozActors.ScenePath };
    [Serializable] sealed class State
    {
        public string profile, inputs;
        public BraxObozUpdateRegistry.FileRecord[] files, inputFiles;
    }
    [Serializable] sealed class Receipt
    {
        public string kind = "first-device-review", applicationId = Package, unity, sourceCommit, profile = Profile;
        public int versionCode; public bool generatedSceneReused, compilationSucceeded, apkBuilt;
        public bool deviceTested = false, contentUpdatesReady = false, ownerAppearanceApproved = false;
        public double generationSeconds, buildSeconds; public string[] scenes = Scenes, sourceIssues;
    }

    // The scene is authored in its own batch editor process so Unity can
    // complete all asset imports and pending assembly/domain reloads before
    // a separate editor process calls BuildPipeline.BuildPlayer.
    public static void PrepareAndroidReviewScene()
    {
        RunAndroidReview(true);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    public static void BuildAndroidReview()
    {
        RunAndroidReview(false);
    }

    // CI calls this only after the preparation editor has exited and its
    // complete generated world has been checkpointed. Never regenerate in the
    // APK editor: avoid retaining generation allocations during serialization
    // after the exit-137 failure in run #71.
    public static void BuildAndroidReviewPrepared()
    {
        RunAndroidReview(false, true);
    }

    static void RunAndroidReview(bool sceneOnly, bool requirePrepared = false)
    {
        if (Application.unityVersion != "6000.0.58f2" || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Uruchom Unity 6000.0.58f2 z platformą Android");
        if (!File.Exists("braxhorn.keystore") || !File.Exists("braxhorn.keystore.pass"))
            throw new InvalidOperationException("Brak stałego podpisu APK obozu; podpis debug jest niedozwolony");
        if (!int.TryParse(File.ReadAllText("braxhorn.versioncode").Trim(), out int version) || version <= 0 || version > 2100000000)
            throw new InvalidOperationException("Nieprawidłowy versionCode obozu");
        string password = File.ReadAllText("braxhorn.keystore.pass").Trim();
        if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("Brak hasła podpisu obozu");
        bool ownerReusePreparedScene = string.Equals(
            Environment.GetEnvironmentVariable("BRAXHORN_REUSE_PREPARED_SCENE"),
            "1", StringComparison.Ordinal);
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/ObozAndroid"));
        Directory.CreateDirectory(output);
        string apk = Path.Combine(output, "braxhorn-oboz.apk");
        if (File.Exists(apk)) throw new IOException("W katalogu wyjściowym już jest APK; nie nadpisano wydania");
        var receipt = new Receipt { kind = sceneOnly ? "scene-only-preflight" : "first-device-review",
            unity = Application.unityVersion, sourceCommit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "local", versionCode = version };
        try
        {
            SaveUntitledBatchScenes();
            Configure(version, password);
            var started = DateTime.UtcNow;
            // 1.12: przywrócona scena z poprzedniego APK jest użyta TYLKO, gdy wejścia generatora (C#, edytor obozu,
            // prywatne źródła, pakiety) są te same co przy jej zapisie (TryReuse). Inaczej nowy kod — np. Brax i Nyxa
            // z Areny zamiast Moniki — nie trafiłby do APK, bo zbudowałaby się stara scena.
            receipt.generatedSceneReused = File.Exists(StartScene) && File.Exists(BraxObozActors.ScenePath) && TryReuse();
            if (receipt.generatedSceneReused && ownerReusePreparedScene)
                Debug.Log("BRAXHORN_OBOZ_SCENA reuse=owner-authorized prepared-world inputs=same");
            if (!receipt.generatedSceneReused)
            {
                foreach (var path in Scenes.Where(p => !File.Exists(p))) Miss("brak_sceny", path);
                if (requirePrepared)
                    throw new InvalidOperationException("OBÓZ: przygotowany świat nie zgadza się z wejściami; kompilacja APK nie może generować go ponownie w tym samym procesie.");
                BraxObozEnvironment.Prepare();
                ReleaseGenerationMemory();
                BraxObozActors.Assemble();
                ReleaseGenerationMemory();
                CreateStart();
            }
            receipt.generationSeconds = (DateTime.UtcNow - started).TotalSeconds;
            var report = InspectReview();
            receipt.sourceIssues = report.sourceIssues;
            File.WriteAllText(Path.Combine(output, "scene-validation.json"), JsonUtility.ToJson(report, true));
            // Owner policy: report scene quality, never reject an otherwise
            // buildable APK because of a collider, doorway or scene-review warning.
            if (!report.structuralPassed) BraxBuildQuality.Warn("Nieodebrane elementy sceny obozu: " + string.Join("; ", report.structuralErrors));
            foreach (string issue in report.sourceIssues) Debug.LogWarning("BRAXHORN_OBOZ_TEST Źródło do oceny na telefonie: " + issue);
            BraxObozUpdateRegistry.Export();
            if (sceneOnly)
            {
                SaveState(); // may schedule a domain reload; compilation is in the NEXT Unity process
                Debug.Log("BRAXHORN_OBOZ_SCENA_BRAK_APK ready=true separateUnityProcess=true");
                return;
            }
            // Explicit scene list; build never falls back to a city or estate scene.
            // ZASADA-1 C + właściciel 1.12, 16:49: „wszystko kompresowane, wszystko, bez tracenia na jakości”.
            // BuildOptions.None: dane sceny pakowane bezstratnie przez ZIP samego APK (Miasto R1: 743 MB z None,
            // 1349 MB z LZ4HC — LZ4 dodatkowo nie daje się już skompresować). Tekstury dalej ASTC, mipmapy i streaming.
            ReleaseGenerationMemory();
            started = DateTime.UtcNow;
            var built = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = Scenes, target = BuildTarget.Android, locationPathName = apk, options = BuildOptions.None });
            receipt.buildSeconds = (DateTime.UtcNow - started).TotalSeconds;
            if (built.summary.result != BuildResult.Succeeded || !File.Exists(apk))
                throw new InvalidOperationException("Build obozu nieudany: " + built.summary.result);
            receipt.compilationSucceeded = receipt.apkBuilt = true;
            SaveState();
            Debug.Log("BRAXHORN_OBOZ_APK gotowe_do_testu=true sprawdzone_na_telefonie=false content_update=false");
        }
        finally
        {
            PlayerSettings.Android.keystorePass = ""; PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
            if (receipt.apkBuilt) BraxObozUpdateRegistry.Export();
            File.WriteAllText(Path.Combine(output, "build-receipt.json"), JsonUtility.ToJson(receipt, true));
        }
    }
    // These generation methods save their assets and close the generated scene.
    // Release only unused editor allocations between the saved phases, not scene content.
    static void ReleaseGenerationMemory()
    {
        if (!Application.isBatchMode) return;
        GC.Collect();
        GC.WaitForPendingFinalizers();
        EditorUtility.UnloadUnusedAssetsImmediate(true);
        GC.Collect();
        Debug.Log("BRAX_OBOZ_RESOURCE released unused editor allocations between saved phases");
    }
    static void SaveUntitledBatchScenes()
    {
        // A fresh batch editor opens an untitled scene. Unity refuses additive
        // NewScene/OpenScene until it has a path. Preserve it outside the APK's
        // explicit scene list instead of discarding any scene objects.
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded || !string.IsNullOrEmpty(scene.path)) continue;
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Zapisz otwartą scenę przed budowaniem obozu");
            Directory.CreateDirectory("Assets/PlayableGenerated/Oboz");
            AssetDatabase.Refresh();
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/PlayableGenerated/Oboz/BuildSession.unity");
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new IOException("Nie zapisano początkowej sceny sesji CI");
            Debug.Log("BRAXHORN_OBOZ_SESJA zapisano scenę początkową przed generowaniem addytywnym");
        }
    }
    static void Configure(int version, string password)
    {
        if (GraphicsSettings.currentRenderPipeline) throw new InvalidOperationException("Obóz wymaga Built-in RP");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.companyName = "Braxhorn"; PlayerSettings.productName = "Braxhorn Obóz";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Package);
        PlayerSettings.Android.bundleVersionCode = version; PlayerSettings.bundleVersion = "0.1." + version;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.useAPKExpansionFiles = false;
        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = Path.GetFullPath("braxhorn.keystore");
        PlayerSettings.Android.keystorePass = password; PlayerSettings.Android.keyaliasName = "braxhorn"; PlayerSettings.Android.keyaliasPass = password;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        EditorUserBuildSettings.overrideMaxTextureSize = 0;
        EditorUserBuildSettings.overrideTextureCompression = OverrideTextureCompression.NoOverride;
        // OTOCZENIE: blisko maks. 2K, w oddali mniejsze mipmapy wg kamery.
        // 256MB to punkt startowy do weryfikacji na docelowym Androidzie,
        // nie deklaracja stalego zuzycia RAM/VRAM.
        int previousQuality = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = 256;
            QualitySettings.streamingMipmapsMaxLevelReduction = 2;
            QualitySettings.globalTextureMipmapLimit = 0;
            QualitySettings.streamingMipmapsAddAllCameras = true;
            // Oboz na telefon: lokalny cień kontaktowy, bez wysokich map cieni świata.
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 30f;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            // 01.12 (właściciel: „wszystko migota”): cienkie pręty płotu, linie bieżni i liny migotały przy ruchu
            // kamery (schodki krawędzi). MSAA 2× ustawione w buildzie obozu (nie w trakcie gry — BraxGrafika nie
            // zmienia go na telefonie); na GPU kafelkowych telefonów to tani koszt.
            QualitySettings.antiAliasing = 2;
        }
        QualitySettings.SetQualityLevel(previousQuality, false);
        AssetDatabase.SaveAssets();
    }
    static void CreateStart()
    {
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var camera = new GameObject("Kamera wczytywania").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            camera.cullingMask = 0; camera.allowMSAA = camera.allowHDR = false;
            new GameObject("Wczytywanie obozu").AddComponent<BraxStart>().regionTitle = "OBÓZ TRENINGOWY";
            if (!EditorSceneManager.SaveScene(scene, StartScene)) throw new IOException("Nie zapisano sceny startowej obozu");
        }
        finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid()) SceneManager.SetActiveScene(previous); }
    }
    // A saved scene with an unresolved MonoScript is a serialization
    // failure, including inactive objects that can be enabled later.
    static void CheckSavedScripts(Scene scene, GameObject[] roots)
    {
        var missing = new List<string>();
        foreach (var root in roots)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (count > 0)
                    missing.Add(AnimationUtility.CalculateTransformPath(t, null) + " (" + count + ")");
            }
        if (missing.Count > 0)
            throw new InvalidOperationException("OBOZ_SCENE_SERIALIZATION: " + scene.path +
                " brak skryptów na obiektach " + string.Join(", ", missing));
        Debug.Log("OBOZ_SCENE_SERIALIZATION_OK " + scene.path + " missing_scripts=0");
    }

    static void InspectStart()
    {
        var start = EditorSceneManager.OpenScene(StartScene, OpenSceneMode.Additive);
        try
        {
            var roots = start.GetRootGameObjects();
            CheckSavedScripts(start, roots);
            if (!roots.Any(r => r.GetComponentsInChildren<BraxStart>(true)
                .Any(loader => loader.enabled && loader.gameObject.activeInHierarchy)))
                throw new InvalidOperationException("OBOZ_SCENE_SERIALIZATION: brak aktywnego BraxStart");
        }
        finally { EditorSceneManager.CloseScene(start, true); }
    }

    static BraxObozValidation.Report InspectReview()
    {
        InspectStart();
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(BraxObozActors.ScenePath, OpenSceneMode.Additive);
        try
        {
            // Validation creates temporary objects for the bike. Keep them off
            // the previous scene so exporting cannot observe unsaved review data.
            if (!SceneManager.SetActiveScene(scene))
                throw new InvalidOperationException("Nie można aktywować sceny kontroli Obozu");
            var roots = scene.GetRootGameObjects();
            CheckSavedScripts(scene, roots);
            if (roots.SelectMany(r => r.GetComponentsInChildren<BraxGymPlayer>(true)).Count() != 1 ||
                roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).Count() != 1)
                BraxBuildQuality.Warn("Obóz wymaga jednego gracza i jednej kamery — raport tylko do odbioru");
            var belt = roots.SelectMany(r => r.GetComponentsInChildren<BraxObozBieznia>(true)).SingleOrDefault();
            if (!belt || !belt.gracz || !belt.brax || !belt.monitor || belt.screenWidth <= 0f || belt.beltLength <= 0f)
                throw new InvalidOperationException("OBÓZ: zapisana scena nie ma grywalnej bieżni z monitorem.");
            var campInfo=roots.SelectMany(r => r.GetComponentsInChildren<BraxObozSceneInfo>(true)).Single();
            // Serialization safety: Unity previously emitted 14 missing-script
            // warnings for the river and the Android player crashed while
            // deserializing level1 (SIGTRAP, Position out of bounds).
            // This is NOT a collider/appearance QA gate: do not ship a scene
            // with unresolved native MonoScript references.
            var streamNodes=campInfo.GetComponentsInChildren<Transform>(true)
                .Where(t=>t.name=="Strumień — płynąca tafla").ToArray();
            if(streamNodes.Length!=BraxObozEnvironment.OdcinkiStrumienia)
                throw new InvalidOperationException(
                    "OBOZ_SCENE_SERIALIZATION: wymagane "+BraxObozEnvironment.OdcinkiStrumienia+" komponenty strumienia, znaleziono "+
                    streamNodes.Length);
            var fluidScript=AssetDatabase.LoadAssetAtPath<MonoScript>(
                "Assets/Oboz/BraxObozFluidSurface.cs");
            if(!fluidScript || fluidScript.GetClass()!=typeof(BraxObozFluidSurface))
                throw new InvalidOperationException(
                    "OBOZ_SCENE_SERIALIZATION: brak osobnego poprawnego MonoScript BraxObozFluidSurface");
            foreach(var node in streamNodes)
            {
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject)!=0 ||
                    !node.GetComponent<BraxObozFluidSurface>())
                    throw new InvalidOperationException(
                        "OBOZ_SCENE_SERIALIZATION: zniszczone odniesienie do skryptu na "+node.name);
            }
            Debug.Log("OBOZ_SCENE_SERIALIZATION_RIVER_OK="+streamNodes.Length+" missing_scripts=0");
            // Save a compact collision inventory before the time-consuming APK
            // build. Diagnostic failure is itself a warning, not a build gate.
            try
            {
                var destination=Path.GetFullPath(Path.Combine(Application.dataPath,
                    "../../build/ObozAndroid/collider-review.json"));
                BraxObozCollisionReview.Write(campInfo,destination);
            }
            catch (Exception e)
            {
                BraxBuildQuality.Warn("Nie można zapisać raportu kolizji: "+e.Message);
            }
            return BraxObozValidation.Check(campInfo);
        }
        finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid()) SceneManager.SetActiveScene(previous); }
    }
    static string Hash(string path)
    { using (var sha = SHA256.Create()) using (var s = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
    static string Inputs(List<BraxObozUpdateRegistry.FileRecord> records)
    {
        var data = new StringBuilder(Profile + "|" + Application.unityVersion);
        var paths = Directory.GetFiles("Assets", "*", SearchOption.AllDirectories)
            .Select(p => p.Replace('\\', '/')).Where(p => !p.StartsWith("Assets/PlayableGenerated/", StringComparison.Ordinal) &&
                (p.StartsWith("Assets/Source/Prywatne/Oboz/", StringComparison.Ordinal) || p.StartsWith("Assets/Source/Public/Oboz/", StringComparison.Ordinal) || p.StartsWith("Assets/Editor/Oboz/", StringComparison.Ordinal) ||
                 p.StartsWith("Assets/Oboz/Tablica3D/",StringComparison.Ordinal) || p.StartsWith("Assets/Oboz/Premium/",StringComparison.Ordinal) || p.StartsWith("Assets/Resources/Oboz/TablicaPlansze/",StringComparison.Ordinal) ||
                 new[] { ".cs", ".shader", ".cginc", ".hlsl", ".asmdef", ".asmref", ".rsp" }.Contains(Path.GetExtension(p))))
            .Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json" })
            // 01.12: siatki nowych części (areny, plac zadań, napisy) leżą poza Assets — zmiana .bin/.json też unieważnia scenę
            .Concat(new[] { "../unity-tools/oboz/nowe/gen", "unity-tools/oboz/nowe/gen" }.Where(Directory.Exists).Take(1)
                .SelectMany(d => Directory.GetFiles(d, "*", SearchOption.AllDirectories)).Select(p => p.Replace('\\', '/')))
            .OrderBy(p => p, StringComparer.Ordinal);
        foreach (string p in paths)
        {
            string hash = Hash(p);
            records.Add(new BraxObozUpdateRegistry.FileRecord { path = p, sha256 = hash, bytes = new FileInfo(p).Length });
            data.Append('|').Append(p).Append('=').Append(hash);
        }
        return Hash128.Compute(data.ToString()).ToString();
    }
    static bool Miss(string reason, string path = "")
    {
        Debug.Log("BRAXHORN_OBOZ_SCENA cache=miss powod=" + reason + " plik=" + path);
        return false;
    }
    static bool InputMismatch(State saved, List<BraxObozUpdateRegistry.FileRecord> current)
    {
        if (saved.inputFiles == null || saved.inputFiles.Length == 0)
            return Miss("zmienione_wejscia_stary_format");
        var previous = saved.inputFiles.ToDictionary(f => f.path, StringComparer.Ordinal);
        foreach (var file in current)
        {
            if (!previous.TryGetValue(file.path, out var old)) return Miss("nowe_wejscie", file.path);
            if (old.sha256 != file.sha256) return Miss("zmienione_wejscie", file.path);
            previous.Remove(file.path);
        }
        if (previous.Count != 0) return Miss("brak_wejscia", previous.Keys.First());
        return Miss("inny_skrot_wejsc");
    }
    static bool TryReuse()
    {
        if (!File.Exists(StateFile)) { Debug.Log("BRAXHORN_OBOZ_SCENA cache=miss powod=pierwszy_eksport"); return false; }
        try
        {
            var saved = JsonUtility.FromJson<State>(File.ReadAllText(StateFile));
            if (saved.profile != Profile) return Miss("inny_profil");
            if (saved.files == null || saved.files.Length == 0) return Miss("brak_zaleznosci");
            foreach (var path in Scenes.SelectMany(p => new[] { p, p + ".meta" }))
                if (!saved.files.Any(f => f.path == path)) return Miss("brak_w_rejestrze", path);
            var current = new List<BraxObozUpdateRegistry.FileRecord>();
            if (saved.inputs != Inputs(current)) return InputMismatch(saved, current);
            foreach (var file in saved.files)
            {
                if (!file.path.StartsWith("Assets/", StringComparison.Ordinal) || file.path.Contains("..") || file.path.Contains("\\"))
                    return Miss("nieprawidlowa_sciezka");
                if (!File.Exists(file.path)) return Miss("brak_zaleznosci", file.path);
                if (Hash(file.path) != file.sha256) return Miss("zmieniona_zaleznosc", file.path);
            }
            Debug.Log("BRAXHORN_OBOZ_SCENA cache=hit"); return true;
        }
        catch (Exception e) { Debug.LogWarning("BRAXHORN_OBOZ_SCENA cache=miss " + e.GetType().Name); return false; }
    }
    static void SaveState()
    {
        var registry = JsonUtility.FromJson<BraxObozUpdateRegistry.Registry>(File.ReadAllText(BraxObozUpdateRegistry.Output));
        var files = registry.files.Where(f => f.path.StartsWith("Assets/", StringComparison.Ordinal)).ToList();
        foreach (var p in Scenes.SelectMany(scene => new[] { scene, scene + ".meta" }))
            if (!files.Any(f => f.path == p))
                files.Add(new BraxObozUpdateRegistry.FileRecord { path = p, sha256 = Hash(p), bytes = new FileInfo(p).Length });
        var records = new List<BraxObozUpdateRegistry.FileRecord>();
        string fingerprint = Inputs(records);
        File.WriteAllText(StateFile, JsonUtility.ToJson(new State { profile = Profile, inputs = fingerprint,
            inputFiles = records.ToArray(), files = files.ToArray() }, true));
        AssetDatabase.ImportAsset(StateFile, ImportAssetOptions.ForceSynchronousImport);
    }
}
