#if BRAX_WINDOWS
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// MIASTO MISTRZÓW NA WINDOWS. Dwa osobne uruchomienia Unity (workflow mistrzowie-windows.yml):
//   Przygotuj — gotowe miasto otwarte na platformie Windows (Unity sam przerabia tekstury z ASTC na format kart PC), wstawiona siłownia
//               (i restauracja, gdy jej plik jest w paczce), kontrola wszystkich nowości, zapis;
//   Buduj     — gra: jeden folder z programem, bez Addressables i bez plików danych obok (na PC nie ma limitu 4 GB).
public static class BraxWindowsBuild
{
    public const string Gotowe = "mistrzowie-windows-gotowe.txt";
    static string Commit => File.ReadAllText("mistrzowie.source-commit").Trim();

    public static void Przygotuj()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64) throw new InvalidOperationException("Zła platforma " + EditorUserBuildSettings.activeBuildTarget);
        if (!File.Exists("mistrzowie-swiat-gotowy.txt") || File.ReadAllText("mistrzowie-swiat-gotowy.txt").Trim() != Commit) throw new InvalidOperationException("Miasto nie jest dokończone");
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // jeden przebieg = pełna lista usterek: każda część próbuje się wstawić, dopiero na końcu wynik (godzina na próbę to za długo na poprawki po jednej)
        var bledy = Shadery();
        void Krok(string nazwa, Action a) { try { a(); Debug.Log("BRAX_WINDOWS KROK gotowy: " + nazwa); } catch (Exception e) { bledy.Add(nazwa + ": " + e.Message); Debug.LogError("BRAX_WINDOWS KROK BŁĄD " + nazwa + ": " + e); } }
        Krok("ruchy właściciela", BraxWindowsRuchy.Przygotuj);      // przed otwarciem miasta: potem na oryginały postaci nie ma pamięci
        var main = EditorSceneManager.OpenScene(BraxChampionsExplorer.ScenePath, OpenSceneMode.Single);
        Krok("siłownia", () => BraxWindowsFitness.Wstaw(main));
        Krok("restauracja", () => BraxWindowsRestauracja.Wstaw(main));
        Krok("samolot", () => BraxWindowsSamolot.Wstaw(main));
        Krok("życie miasta", () => BraxWindowsZycie.Wstaw(main));
        Krok("odwołania między scenami", () => { if (EditorSceneManager.DetectCrossSceneReferences(main)) throw new InvalidOperationException("Odwołanie między scenami po wstawieniu budynków"); });
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(main)) throw new IOException("Miasto nie zostało zapisane");
        var braki = BraxWindowsNowosci.Sprawdz();
        if (bledy.Count > 0) throw new InvalidOperationException("BRAX_WINDOWS usterki (" + bledy.Count + "): " + string.Join(" | ", bledy) + (braki.Count > 0 ? " | brakuje: " + string.Join(", ", braki) : ""));
        if (braki.Count > 0) throw new InvalidDataException("BRAX_WINDOWS w mieście brakuje: " + string.Join(", ", braki));
        File.WriteAllText(Gotowe, Commit + "\n");
        Debug.Log("BRAX_WINDOWS_PRZYGOTOWANE " + Commit);
    }

    /// <summary>własne cieniowania wersji Windows: błędy z treścią i numerem wiersza, zanim zacznie się wstawianie</summary>
    static System.Collections.Generic.List<string> Shadery()
    {
        var l = new System.Collections.Generic.List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Windows" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g); var s = AssetDatabase.LoadAssetAtPath<Shader>(p); if (!s) { l.Add("cieniowanie nie wczytane " + p); continue; }
            foreach (var m in ShaderUtil.GetShaderMessages(s)) Debug.Log("BRAX_WINDOWS cieniowanie " + s.name + " wiersz " + m.line + " " + m.severity + ": " + m.message + " " + m.messageDetails);
            if (ShaderUtil.ShaderHasError(s)) l.Add("cieniowanie " + s.name);
        }
        Debug.Log("BRAX_WINDOWS cieniowania sprawdzone, z błędem: " + l.Count); return l;
    }

    public static void Buduj()
    {
        if (!File.Exists(Gotowe) || File.ReadAllText(Gotowe).Trim() != Commit) throw new InvalidOperationException("Najpierw Przygotuj");
        BraxWindowsObrazy.Przed();      // postacie, restauracja, ekran startowy: obrazy na miejscu, zanim zaczną się dwie godziny pakowania
        // wykonawca zostawia w projekcie bazę danych APK; na PC sceny idą zwykłą drogą (SceneManager)
        foreach (var f in new[] { "Assets/Resources/BraxContentBase.json", "Assets/Resources/BraxContentDane.json", "Assets/StreamingAssets/BraxContent" }) if (AssetDatabase.AssetPathExists(f)) AssetDatabase.DeleteAsset(f);
        Pad();
        PlayerSettings.companyName = "Braxhorn"; PlayerSettings.productName = "Braxhorn Miasto Mistrzow";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.braxhorn.mistrzowie");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Minimal);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.runInBackground = false; PlayerSettings.captureSingleScreen = false; PlayerSettings.usePlayerLog = true; PlayerSettings.forceSingleInstance = true;
        PlayerSettings.bakeCollisionMeshes = true; PlayerSettings.colorSpace = ColorSpace.Linear;
        if (int.TryParse(File.Exists("braxhorn.versioncode") ? File.ReadAllText("braxhorn.versioncode").Trim() : "", out int w)) PlayerSettings.bundleVersion = "1.0." + w;

        int q0 = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.streamingMipmapsActive = true; QualitySettings.streamingMipmapsMemoryBudget = 3072; QualitySettings.streamingMipmapsMaxLevelReduction = 2; QualitySettings.streamingMipmapsAddAllCameras = true;
            QualitySettings.lodBias = 2f; QualitySettings.antiAliasing = 4;
        }
        QualitySettings.SetQualityLevel(q0, false);

        var start = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Kamera ekranu startowego").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 0; cam.allowHDR = false; cam.allowMSAA = false;
        new GameObject("BRAXHORN ekran startowy").AddComponent<BraxStart>();
        const string startPath = "Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Start.unity";
        if (!EditorSceneManager.SaveScene(start, startPath)) throw new IOException("Nie zapisano ekranu startowego");
        var swiat = new[] { BraxChampionsExplorer.ScenePath }.Concat(BraxChampionsPodzial.Sceny()).ToArray(); BraxWindowsFormaty.Materialy(); var magazyny = BraxWindowsPodzial.Magazyny(swiat);
        var sceny = new[] { startPath }.Concat(magazyny).Concat(swiat).ToArray();      // kolejność ma znaczenie: BraxWindowsPodzial
        EditorBuildSettings.scenes = sceny.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        AssetDatabase.SaveAssets();
        string wyjscie = Path.GetFullPath("../build/Windows/BRAXHORN Miasto Mistrzow"); if (Directory.Exists(wyjscie)) Directory.Delete(wyjscie, true); Directory.CreateDirectory(wyjscie);
        Debug.Log("BRAX_WINDOWS buduję " + sceny.Length + " scen");
        Miejsce(); const bool lz4 = false;      // osobne pliki, każdy poniżej 4 GB; do pobrania i tak są pakowane (pakuj_gre.sh)
        // przebieg 10: Unity zabite z braku pamięci zaraz po tym miejscu; ustawienia tysięcy obrazów i nieużywane zasoby schodzą z pamięci, zanim wczyta się miasto
        EditorUtility.UnloadUnusedAssetsImmediate(); BraxChampionsZasoby.Zwolnij("przed składaniem gry", false);
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = sceny, target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, locationPathName = wyjscie + "/Miasto Mistrzow.exe", options = BuildOptions.None });
        if (BraxPusteZrodla.Naruszone.Count > 0) throw new InvalidDataException("Unity wczytało opróżnione źródła, gra odrzucona: " + string.Join(", ", BraxPusteZrodla.Naruszone.Take(8)));
        if (r.summary.result == BuildResult.Succeeded) Debug.Log("BRAX_WINDOWS w grze scen " + sceny.Length + " z " + sceny.Length + ", LZ4 " + lz4 + ", wolne po budowie " + Wolne() + " GiB");
        // każdy rodzaj błędu z nazwą i liczbą, bez powtórzeń: w przebiegu 14 prawdziwy powód utonął w dzienniku
        foreach (var g in r.steps.SelectMany(k => k.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Assert).GroupBy(m => m.content.Split('\n')[0])) Debug.Log("BRAX_BLAD " + g.Count() + " x " + g.Key + " | " + string.Join(" | ", g.Select(m => string.Join(" ", m.content.Split('\n').Skip(1).Take(1))).Distinct().Take(12)));
        if (r.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Gra na Windows: " + r.summary.result + ", błędów " + r.summary.totalErrors);
        BraxWindowsPodzial.Sprawdz(wyjscie + "/Miasto Mistrzow_Data"); BraxWindowsObrazy.Po(r);
        if (!File.Exists(wyjscie + "/Miasto Mistrzow_Data/Plugins/x86_64/SDL2.dll")) Debug.LogWarning("BRAX_WINDOWS SDL2.dll nie trafiło do gry: pady PlayStation i Nintendo mogą nie działać");
        File.WriteAllText("../build/Windows/gotowe.txt", Commit + "\n" + PlayerSettings.bundleVersion + "\n" + r.summary.totalSize + "\n");
        Debug.Log("BRAX_WINDOWS_GRA wersja " + PlayerSettings.bundleVersion + " bajtów " + r.summary.totalSize + " czas " + r.summary.totalTime);
    }

    static long Wolne()
    {
        try { using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("df", "--output=avail -BG .") { RedirectStandardOutput = true, UseShellExecute = false })) { string t = p.StandardOutput.ReadToEnd(); p.WaitForExit(); if (long.TryParse(new string(t.Where(char.IsDigit).ToArray()), out long g)) return g; } } catch (Exception e) { Debug.LogWarning("BRAX_WINDOWS df: " + e.Message); }
        return new DriveInfo(Path.GetFullPath(".")).AvailableFreeSpace >> 30;
    }
    // Gra powstaje z danych już przerobionych przez Unity (Library), nie z plików źródłowych. Gdy na jednorazowej maszynie jest ciasno, źródła obrazów w TEJ kopii
    // oddają miejsce: ta sama nazwa, data i długość, pusta treść. Zapis miasta i repozytorium zostają nietknięte. Jeśli Unity spróbuje któryś wczytać jeszcze raz,
    // BraxPusteZrodla to zapisze i gra jest odrzucana, więc nic gorszej jakości nie wyjdzie.
    static bool Miejsce()
    {
        AssetDatabase.Refresh(); long w = Wolne(); Debug.Log("BRAX_WINDOWS_MIEJSCE przed grą " + w + " GiB"); if (w >= 62 || !File.Exists("../jednorazowa-maszyna.txt")) return true; if (w >= 46) return false;
        long razem = 0; int n = 0; string baza = Path.GetFullPath("Assets") + "/"; foreach (var g in AssetDatabase.FindAssets("t:Texture", new[] { "Assets" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g); string e = Path.GetExtension(p).ToLowerInvariant(); if (Array.IndexOf(new[] { ".png", ".jpg", ".jpeg", ".tga", ".tif", ".tiff", ".exr", ".hdr", ".psd" }, e) < 0 || p.StartsWith("Assets/Windows/") || p.Contains("/StreamingAssets/") || !(AssetImporter.GetAtPath(p) is TextureImporter) || !Path.GetFullPath(p).StartsWith(baza)) continue;
            var f = new FileInfo(p); if (!f.Exists || f.Length < 65536 || (f.Attributes & FileAttributes.ReparsePoint) != 0 || f.LastWriteTimeUtc.Ticks % TimeSpan.TicksPerSecond != 0) continue; var t = f.LastWriteTimeUtc; long d = f.Length; if (!BraxPusteZrodla.Lista.Add(p)) continue;
            using (var s = new FileStream(p, FileMode.Open, FileAccess.Write)) { s.SetLength(0); s.SetLength(d); } File.SetLastWriteTimeUtc(p, t); razem += d; n++;
        }
        AssetDatabase.Refresh(); if (BraxPusteZrodla.Naruszone.Count > 0) throw new InvalidDataException("Unity wczytuje źródła od nowa: " + string.Join(", ", BraxPusteZrodla.Naruszone.Take(8)));
        w = Wolne(); Debug.Log("BRAX_WINDOWS_MIEJSCE źródła obrazów w kopii roboczej: " + n + ", " + (razem >> 30) + " GiB; wolne " + w + " GiB"); if (w < 24) throw new IOException("Za mało miejsca na grę: " + w + " GiB"); return w >= 62;
    }

    // osie zwykłego pada (bez XInput) w starym InputManagerze: 1–2 lewa gałka, 3–4 prawa (osie 3 i 6), 5–6 krzyżak (osie 7 i 8), 7 = oś 4 (zapasowa prawa pion)
    public static void Pad()
    {
        // SDL2: tylko gra na Windows x64
        const string dll = "Assets/Windows/Plugins/x86_64/SDL2.dll";
        if (AssetImporter.GetAtPath(dll) is PluginImporter pi)
        {
            pi.SetCompatibleWithAnyPlatform(false); pi.SetCompatibleWithEditor(false); pi.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true); pi.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64"); pi.SaveAndReimport();
        }
        else Debug.LogWarning("BRAX_WINDOWS brak SDL2.dll: zostają pady Xbox i zwykłe");
        var im = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset").FirstOrDefault(); if (!im) { Debug.LogWarning("BRAX_WINDOWS brak InputManagera: zwykły pad bez prawej gałki"); return; }
        var so = new SerializedObject(im); var osie = so.FindProperty("m_Axes");
        for (int i = osie.arraySize - 1; i >= 0; i--) if (osie.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue.StartsWith("BraxOs", StringComparison.Ordinal)) osie.DeleteArrayElementAtIndex(i);
        foreach (var (nr, os) in new[] { (1, 0), (2, 1), (3, 2), (4, 5), (5, 6), (6, 7), (7, 3) })
        {
            osie.InsertArrayElementAtIndex(osie.arraySize); var a = osie.GetArrayElementAtIndex(osie.arraySize - 1);
            foreach (var t in new[] { "descriptiveName", "descriptiveNegativeName", "negativeButton", "positiveButton", "altNegativeButton", "altPositiveButton" }) a.FindPropertyRelative(t).stringValue = "";
            a.FindPropertyRelative("m_Name").stringValue = "BraxOs" + nr; a.FindPropertyRelative("gravity").floatValue = 0f; a.FindPropertyRelative("dead").floatValue = .05f; a.FindPropertyRelative("sensitivity").floatValue = 1f;
            a.FindPropertyRelative("snap").boolValue = false; a.FindPropertyRelative("invert").boolValue = false; a.FindPropertyRelative("type").intValue = 2; a.FindPropertyRelative("axis").intValue = os; a.FindPropertyRelative("joyNum").intValue = 0;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

// pilnuje, żeby Unity nie wczytało ponownie źródeł opróżnionych na maszynie budującej (tylko zapis do listy, nigdy wyjątek)
public sealed class BraxPusteZrodla : AssetPostprocessor
{
    public static readonly System.Collections.Generic.HashSet<string> Lista = new System.Collections.Generic.HashSet<string>(); public static readonly System.Collections.Generic.List<string> Naruszone = new System.Collections.Generic.List<string>();
    static void OnPostprocessAllAssets(string[] wczytane, string[] usuniete, string[] przeniesione, string[] skad) { if (Lista.Count == 0) return; foreach (var p in wczytane) if (Lista.Contains(p)) Naruszone.Add(p); foreach (var p in usuniete) if (Lista.Contains(p)) Naruszone.Add(p); }
}
#endif
