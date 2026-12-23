using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Mały APK: kod, ustawienia i Brax. Miasta tu nie ma, jest w paczkach.
public static class R1Build
{
    public static void Android()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Directory.CreateDirectory("Assets/Sceny"); EditorSceneManager.SaveScene(s, "Assets/Sceny/Start.unity");
        foreach (var t in new[] { "brax_kolor" }) { var p = AssetDatabase.FindAssets(t).Select(AssetDatabase.GUIDToAssetPath).First(); var i = (TextureImporter)AssetImporter.GetAtPath(p); i.maxTextureSize = 2048; i.mipmapEnabled = true; i.anisoLevel = 4; i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_5x5 }); i.SaveAndReimport(); }
        PlayerSettings.companyName = "Braxhorn"; PlayerSettings.productName = "Braxhorn R1 Nowe"; var a = NamedBuildTarget.Android; PlayerSettings.SetApplicationIdentifier(a, "com.braxhorn.r1nowe");
        PlayerSettings.SetScriptingBackend(a, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.SetManagedStrippingLevel(a, ManagedStrippingLevel.Low); PlayerSettings.SetIl2CppCodeGeneration(a, Il2CppCodeGeneration.OptimizeSpeed);
        PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 }); PlayerSettings.MTRendering = true; PlayerSettings.SetMobileMTRendering(a, true);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.SplashScreen.show = false;
        int wer = int.Parse(Environment.GetEnvironmentVariable("R1_WERSJA") ?? File.ReadAllText("wersja.txt").Trim()); PlayerSettings.Android.bundleVersionCode = wer; PlayerSettings.bundleVersion = "2.0." + wer;
        if (File.Exists("braxhorn.keystore")) { var h = File.ReadAllText("braxhorn.keystore.pass").Trim(); PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = Path.GetFullPath("braxhorn.keystore"); PlayerSettings.Android.keystorePass = h; PlayerSettings.Android.keyaliasName = "braxhorn"; PlayerSettings.Android.keyaliasPass = h; }
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.antiAliasing = 0; QualitySettings.shadows = ShadowQuality.Disable; QualitySettings.vSyncCount = 0; QualitySettings.skinWeights = SkinWeights.FourBones; }
        // shadery wczytywane po nazwie muszą być w paczce ze wszystkimi wariantami (Resources)
        EditorUserBuildSettings.buildAppBundle = false; Directory.CreateDirectory("../build"); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Sceny/Start.unity" }, target = BuildTarget.Android, locationPathName = "../build/braxhorn-r1-nowe.apk", options = BuildOptions.None });
        Debug.Log("R1_APK " + r.summary.result + " bajtów=" + r.summary.totalSize + " błędów=" + r.summary.totalErrors); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("APK: " + r.summary.result);
    }
}
