"""Apply CI-only phase boundaries to a disposable patched checkout before Unity imports it."""
from pathlib import Path


def edit(s, before, after):
    if s.count(before) != 1:
        raise RuntimeError('BRAX_MM_EDITOR source mismatch: '+before[:100])
    return s.replace(before, after, 1)


def patch(folder):
    path = folder/'BraxChampionsPostep.cs'
    post = path.read_text()
    # Completed outer steps only. Nested steps are not independently serializable.
    post = edit(post, 'bool malo = MaloPamieci(out string opis);', '''const string limitFile = "mistrzowie-limit-miasta.txt";
        if (File.Exists(limitFile) && long.TryParse(File.ReadAllText(limitFile), out long limit)
            && DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= limit)
        {
            Zapisz(raport != null ? raport() : null, "limit czasu po kroku " + krok);
            throw new Przerwij("limit czasu po kroku " + krok + ", zapisano stan");
        }
        bool malo = MaloPamieci(out string opis);''')
    post = edit(post, '(DateTime.UtcNow - ostatniZapis).TotalMinutes >= MinutyMiedzyZapisami',
                'File.Exists(limitFile) || (DateTime.UtcNow - ostatniZapis).TotalMinutes >= MinutyMiedzyZapisami')
    build = folder/'BraxChampionsBuild.cs'
    s = build.read_text()
    s = edit(s, '''                BuildExplorationApk();
                report.status="ANDROID_APK_COMPILED_DEVICE_AND_VISUAL_REVIEW_PENDING";
                report.checks.Add("ARM64 exploration APK compiled; repository signing certificate verification is still required in CI");
                return;
            }''', '''                BuildExplorationApk();
                report.status="ADDRESSABLES_BASELINE_READY";
                report.checks.Add("Baseline and start scene saved for a separate Android export");
                return;
            }''')
    s = edit(s, '    static void BuildExplorationApk()\n    {', '''    const string DataReady = "mistrzowie-dane-gotowe.txt";
    public static void ExportSavedAndroid()
    {
        if (!BraxChampionsEtapy.SwiatPrzywrocony(Commit()) || File.ReadAllText(DataReady).Trim()!=Commit()
            || !File.Exists(BraxContentBuild.Config) || !File.Exists(BraxContentBuild.Base+"/manifest.json"))
            throw new InvalidOperationException("Missing verified data checkpoint");
        PlayerSettings.colorSpace=ColorSpace.Linear;
        BuildExplorationApk(true);
    }
    static void BuildExplorationApk(bool exportOnly=false)
    {
        if (!exportOnly)
        {''')
    s = edit(s, '        if(!File.Exists("braxhorn.keystore")', '        }\n        if(!File.Exists("braxhorn.keystore")')
    s = edit(s, 'EditorUserBuildSettings.buildAppBundle=false;', '''EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=true;
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.Android.keystoreName="";
        PlayerSettings.Android.keystorePass="";
        PlayerSettings.Android.keyaliasName="";
        PlayerSettings.Android.keyaliasPass="";''')
    start = '        string startPath="Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Start.unity";'
    s = edit(s, start+'\n', '')
    before = '        var start=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);'
    s = edit(s, before, start+'''
        string output=Path.GetFullPath("../build/Android");
        if (!exportOnly)
        {
''' + before)
    s = edit(s, '        string output=Path.GetFullPath("../build/Android"); Directory.CreateDirectory(output);', '')
    base = 'BraxContentBuild.Baseline("mistrzowie", new[] { BraxChampionsExplorer.ScenePath }.Concat(areaScenes).ToArray());'
    s = edit(s, base, base+'''
        AssetDatabase.SaveAssets();
        File.WriteAllText(DataReady,Commit());
        return;
        }
        if(!File.Exists(startPath))throw new IOException("Missing saved startup scene");
        Directory.CreateDirectory(output);
        BraxContentDaneBuild.PozaApk = true;''')
    s = edit(s, 'locationPathName=Path.Combine(output,"braxhorn-mistrzowie.apk")',
             'subtarget=(int)MobileTextureSubtarget.ASTC,locationPathName=Path.Combine(output,"gradle-export")')
    s = edit(s, 'Path.Combine(output,"braxhorn-mistrzowie.gotowe")', 'Path.Combine(output,"gradle-export.gotowe")')
    s = edit(s, 'BRAX_MISTRZOWIE_APK id=', 'BRAX_MISTRZOWIE_GRADLE_EXPORT id=')
    # Use the same checked-in code at every boundary, including real walk checks.
    if 'SaveStep(report, ReportB);' not in s:
        raise RuntimeError('apply the verified ci_czesc2.patch first')
    build.write_text(s)
    path.write_text(post)


if __name__ == '__main__':
    patch(Path('unity-city/Assets/Editor/Mistrzowie'))
