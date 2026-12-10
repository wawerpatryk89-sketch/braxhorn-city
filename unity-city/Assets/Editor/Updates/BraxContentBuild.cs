using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BraxContentBuild
{
    public const string Work = "BraxContentBuild", Output = Work + "/output", Base = Work + "/base";
    public const string Config = "Assets/Resources/BraxContentBase.json";
    public static bool Requested => File.Exists("content-mode.txt") && File.ReadAllText("content-mode.txt").Trim() == "baseline";

    public static void Baseline(string zone, string[] scenes)
    {
        if (Directory.Exists(Base)) throw new InvalidOperationException("Baza już istnieje. Nie nadpisuj content state wydanego APK.");
        if (!BraxContentPackage.Safe(zone) || scenes.Length == 0 || scenes.Any(p => !File.Exists(p))) throw new ArgumentException("Nieprawidłowa strefa lub sceny.");
        if (File.Exists("content-patch.json")) BraxContentEdits.ApplyFile("content-patch.json", scenes);
        string id = zone + "-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(Output);
        var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        settings.BuildRemoteCatalog = true;
        settings.DisableCatalogUpdateOnStartup = true;
        settings.OverridePlayerVersion = id;
        settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
        string profile = settings.activeProfileId;
        settings.profileSettings.SetValue(profile, AddressableAssetSettings.kRemoteBuildPath, Output);
        settings.profileSettings.SetValue(profile, AddressableAssetSettings.kRemoteLoadPath, BraxContent.VirtualRoot + id);
        settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
        settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
        // One stable group per existing scene; no regeneration or renumbering.
        foreach (var scene in scenes)
        {
            var group = Group(settings, zone + "-" + Path.GetFileNameWithoutExtension(scene));
            settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(scene), group).address = Path.GetFileNameWithoutExtension(scene);
        }
        // Explicit separate dependencies prevent a shared model/texture being
        // duplicated into every scene bundle. Sub-assets stay with their source.
        // Owner 12.11 12:23: "z 5 minut się ładuje gra ... wyjdę z tej gry i już od nowa znowu się ładuje 5 minut". One bundle
        // per asset (PackSeparately) gave 10 038 bundles in APK 39: the scene opened ten thousand files at start (minutes of
        // loading) and kept ten thousand bundle headers in memory (the 1.8 GB that makes Android kill the game when it is
        // put away). Now one bundle per asset folder (PackTogether): a few dozen bundles, the same assets, each still once.
        var shared = Group(settings, zone + "-shared");
        settings.DefaultGroup = shared;
        var buckets = new Dictionary<string, AddressableAssetGroup>(StringComparer.Ordinal);
        foreach (string path in AssetDatabase.GetDependencies(scenes, true).OrderBy(p => p, StringComparer.Ordinal))
        {
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || scenes.Contains(path) ||
                path.Contains("/Resources/") || path.Contains("/Editor/") ||
                path.EndsWith(".cs") || path.EndsWith(".dll") || AssetDatabase.IsValidFolder(path)) continue;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) continue;
            string bucket = zone + "-shared-" + Bucket(path);
            if (!buckets.TryGetValue(bucket, out var group)) buckets[bucket] = group = Group(settings, bucket, true);
            settings.CreateOrMoveEntry(guid, group).address = "asset/" + guid;
        }
        Debug.Log("BRAX_CONTENT_BUCKETS groups=" + buckets.Count + " (PackTogether; was one bundle per asset)");
        AssetDatabase.SaveAssets();
        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
        Check(result);
        var m = Inventory(zone, id, "base", scenes, RuntimeId());
        Directory.CreateDirectory(Base);
        File.WriteAllText(Base + "/applied-patch.json", File.Exists("content-patch.json") ? File.ReadAllText("content-patch.json") : "{\"edits\":[]}");
        File.WriteAllText(Base + "/manifest.json", JsonUtility.ToJson(m, true));
        string state = ContentUpdateScript.GetContentStateDataPath(false, settings);
        if (!File.Exists(state)) throw new FileNotFoundException("Brak content state", state);
        File.Copy(state, Base + "/addressables_content_state.bin", false);
        var guids = scenes.Select(p => p + "=" + AssetDatabase.AssetPathToGUID(p)).ToArray();
        File.WriteAllLines(Base + "/scene-guids.txt", guids);
        string bundled = "Assets/StreamingAssets/BraxContent";
        Directory.CreateDirectory(bundled); Directory.CreateDirectory(Path.GetDirectoryName(Config));
        // 10.12.2026: with BraxContentDaneBuild.PozaApk the base's bundles go into data files beside the APK (Android
        // installs no APK over 4 GiB); what is in that set is not copied into the APK. Off or failed: all inside, as before.
        var pozaApk = BraxContentDaneBuild.Zapisz(m, Output);
        foreach (var f in m.files) if (!pozaApk.Contains(f.name)) File.Copy(Output + "/" + f.name, bundled + "/" + f.name, true);
        File.WriteAllText(Config, JsonUtility.ToJson(m, true));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("BRAX_CONTENT_BASE " + id + " files=" + m.files.Length + " bytes=" + m.files.Sum(f => f.bytes) + " pozaApk=" + pozaApk.Count);
    }

    // the asset's folder, up to three levels below Assets/ (Assets/PlayableGenerated/Mistrzowie/Meshes/x.asset ->
    // playablegenerated-mistrzowie-meshes): a stable name, so a rebuild puts an asset in the same bundle
    public static string Bucket(string path)
    {
        var dirs = path.Split('/'); int folders = Math.Min(dirs.Length - 2, 3);   // the folders between Assets/ and the file
        if (folders <= 0) return "root";
        var key = string.Join("-", dirs.Skip(1).Take(folders)).ToLowerInvariant();
        var sb = new StringBuilder();
        foreach (char ch in key) sb.Append(ch >= 'a' && ch <= 'z' || ch >= '0' && ch <= '9' ? ch : '-');
        return sb.Length > 0 ? sb.ToString() : "assets";
    }

    static AddressableAssetGroup Group(AddressableAssetSettings settings, string name, bool together = false)
    {
        var group = settings.FindGroup(name) ?? settings.CreateGroup(name, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
        var schema = group.GetSchema<BundledAssetGroupSchema>();
        schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
        schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
        schema.BundleMode = together ? BundledAssetGroupSchema.BundlePackingMode.PackTogether : BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
        schema.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.AppendHash;
        schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
        group.GetSchema<ContentUpdateGroupSchema>().StaticContent = false;
        EditorUtility.SetDirty(group); EditorUtility.SetDirty(schema);
        return group;
    }

    public static void UpdateFromBaseline()
    {
        var basis = JsonUtility.FromJson<BraxContentManifest>(File.ReadAllText(Base + "/manifest.json"));
        BraxContentPackage.Validate(basis);
        if (RuntimeId() != basis.runtimeId) throw new InvalidOperationException("Zmienił się kod, pakiety lub ustawienia silnika. Potrzebny nowy bazowy APK.");
        var scenePaths = File.ReadAllLines(Base + "/scene-guids.txt").Select(line => line.Split('=')).ToArray();
        foreach (var pair in scenePaths)
            if (pair.Length != 2 || AssetDatabase.AssetPathToGUID(pair[0]) != pair[1]) throw new InvalidOperationException("Zmieniono GUID sceny bazy.");
        // A patch edits saved scenes/assets. It never invokes the world generator.
        BraxContentEdits.ApplyFile("content-patch.json", scenePaths.Select(p => p[0]).ToArray(), Base + "/applied-patch.json");
        AssetDatabase.SaveAssets();
        PlayerSettings.bakeCollisionMeshes = true;   // 5.12 as the baseline: collision data cooked at build, not on the phone
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null) throw new InvalidOperationException("Przywróć ustawienia Addressables ze snapshotu bazy.");
        if (Directory.Exists(Output)) Directory.Delete(Output, true);
        Directory.CreateDirectory(Output);
        var result = ContentUpdateScript.BuildContentUpdate(settings, Base + "/addressables_content_state.bin");
        Check(result);
        var update = Inventory(basis.zone, basis.baseId, "u-" + Guid.NewGuid().ToString("N"), scenePaths.Select(p => p[0]).ToArray(), basis.runtimeId, basis);
        string zip = Work + "/" + basis.zone + "-" + update.version + ".braxupdate.zip";
        Package(basis, update, zip);
        Debug.Log("BRAX_CONTENT_UPDATE_READY " + zip + " bytes=" + new FileInfo(zip).Length + " APK_NOT_BUILT");
    }

    static void Check(AddressablesPlayerBuildResult result)
    {
        if (result == null || !string.IsNullOrEmpty(result.Error)) throw new InvalidOperationException("Addressables: " + (result == null ? "brak wyniku" : result.Error));
    }

    static BraxContentManifest Inventory(string zone, string id, string version, string[] scenes, string runtime, BraxContentManifest basis = null)
    {
        string[] catalogs = Directory.GetFiles(Output, "catalog*", SearchOption.TopDirectoryOnly).Where(p => p.EndsWith(".json") || p.EndsWith(".bin")).ToArray();
        if (catalogs.Length != 1) throw new InvalidOperationException("Oczekiwano dokładnie jednego katalogu Addressables.");
        string catalog = Path.GetFileName(catalogs[0]);
        // Unchanged bundles may be omitted by BuildContentUpdate. Retain baseline
        // inventory; including unreferenced baseline entries costs no transfer.
        var files = basis == null ? new Dictionary<string, BraxContentFile>() : basis.files.Where(f => f.name.EndsWith(".bundle")).ToDictionary(f => f.name);
        foreach (string path in Directory.GetFiles(Output).Where(p => p.EndsWith(".bundle") || p == catalogs[0] || p == Path.ChangeExtension(catalogs[0], ".hash")))
            files[Path.GetFileName(path)] = new BraxContentFile { name = Path.GetFileName(path), bytes = new FileInfo(path).Length, sha256 = BraxContentPackage.Sha(path) };
        var m = new BraxContentManifest { zone = zone, baseId = id, runtimeId = runtime, version = version, catalog = catalog,
            firstScene = Path.GetFileNameWithoutExtension(scenes[0]), scenes = scenes.Select(Path.GetFileNameWithoutExtension).ToArray(), files = files.Values.OrderBy(f => f.name, StringComparer.Ordinal).ToArray() };
        BraxContentPackage.Validate(m); return m;
    }

    public static void Package(BraxContentManifest basis, BraxContentManifest update, string zip)
    {
        BraxContentPackage.Compatible(basis, update);
        var original = basis.files.ToDictionary(f => f.name);
        using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
        {
            var manifest = archive.CreateEntry("manifest.json");
            using (var writer = new StreamWriter(manifest.Open())) writer.Write(JsonUtility.ToJson(update, true));
            foreach (var f in update.files)
                if (f.name == update.catalog || !original.TryGetValue(f.name, out var b) || !BraxContentPackage.Same(b, f))
                    archive.CreateEntryFromFile(Output + "/" + f.name, f.name, System.IO.Compression.CompressionLevel.NoCompression);
        }
        // Use the exact player validator before delivering the package.
        string check = Work + "/verify-" + Guid.NewGuid().ToString("N");
        BraxContentPackage.Extract(zip, check, basis, update); Directory.Delete(check, true);
    }

    public static string RuntimeId()
    {
        var paths = Directory.GetFiles("Assets", "*", SearchOption.AllDirectories)
            .Where(p => !p.Replace('\\', '/').Contains("/Editor/"))
            .Where(p => new[] { ".cs", ".asmdef", ".asmref", ".dll", ".so", ".aar", ".jar", ".java", ".shader", ".compute" }.Contains(Path.GetExtension(p)) ||
                (p.Replace('\\', '/').Contains("/Resources/") && p != Config && p != Config + ".meta" && !p.EndsWith(".meta") &&
                 !p.EndsWith("/PerformanceTestRunSettings.json") && !p.EndsWith("/PerformanceTestRunInfo.json")))
            .Concat(new[] { "Packages/manifest.json", "Packages/packages-lock.json" }.Where(File.Exists))
            .OrderBy(p => p, StringComparer.Ordinal);
        var text = new StringBuilder(Application.unityVersion + "\n" + EditorUserBuildSettings.activeBuildTarget + "\n" +
            PlayerSettings.colorSpace + "\n" + PlayerSettings.GetScriptingDefineSymbolsForGroup(BuildTargetGroup.Android) + "\n" +
            PlayerSettings.Android.targetArchitectures + "\n" + PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android));
        foreach (string p in paths)
        {
            text.Append('\n').Append(p.Replace('\\', '/')).Append(':').Append(BraxContentPackage.Sha(p));
            if (File.Exists(p + ".meta")) text.Append(':').Append(BraxContentPackage.Sha(p + ".meta"));
        }
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()))).Replace("-", "").ToLowerInvariant();
    }
}
