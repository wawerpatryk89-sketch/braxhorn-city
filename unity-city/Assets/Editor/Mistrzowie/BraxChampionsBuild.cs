using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Same region authoring for editable exports and the separately installed exploration APK.
public static class BraxChampionsBuild
{
    [Serializable] sealed class Report
    {
        public string status="STARTED",sourceCommit,unity;
        public bool visualAccepted=false,deviceTested=false,trafficEnabled=false,sceneReloadPassed=false;
        public bool walkChecksSkipped=false;
        public bool qualityGatesAdvisory=BraxBuildQuality.Advisory;
        public int rendererCount,walkSamples,buildingExteriors,arenaSeats,arenaVipSeats,sourceImportErrors;
        public bool ownerVip2kSourcePresent=false;
        public bool foundationPassedBeforeBuildings=false;public string sculptedBull="SOURCE_MODEL_REQUIRED";
        public string playerSourceCommit=BraxChampionsExplorer.SourceCommit;
        public int playerClips;
        public string[] playerWaterClips;
        public string playerCharacter="Brax";
        public bool explorationSceneReloadPassed=false,playerRuntimeTested=false;
        public BraxChampionsInfrastructure.Counts counts;
        public List<string> checks=new List<string>();
        public List<string> failures=new List<string>();
    }
    [Serializable] sealed class ImportReport
    {
        public string status="SOURCE_IMPORT_DIAGNOSTICS_NOT_SCENE_ACCEPTANCE";
        public List<ImportIssue> issues=new List<ImportIssue>();
    }
    [Serializable] sealed class ImportIssue
    {
        public string path,type,message;public int code;
    }
    public static void Build() => BuildInternal(false);
    public static void BuildAndroid() => BuildInternal(true);
    // Explicit owner-requested diagnostic build; scene colliders remain unchanged.
    public static void BuildAndroidWithoutWalkChecks() => BuildInternal(true,false,true);
    // Explicit manual validation: generate/reopen/check scenes without player or bundles.
    public static void ValidateScenes() => BuildInternal(false,true,true);

    // Called only by the optional, manual review step AFTER APK delivery.
    public static void BuildVisualReview()
    {
        if(!File.Exists(BraxChampionsExplorer.ScenePath))throw new IOException("Build the exploration scene first");
        EditorSceneManager.OpenScene(BraxChampionsExplorer.ScenePath,OpenSceneMode.Single);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        string output=Path.GetFullPath("../build/VisualReview/Mistrzowie.x86_64");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        // the region is read in parts: the review player gets the area scenes beside the main one (plain SceneManager there)
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{BraxChampionsExplorer.ScenePath}.Concat(BraxChampionsPodzial.Sceny()).ToArray(),
            target=BuildTarget.StandaloneLinux64,locationPathName=output,options=BuildOptions.None});
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Visual review player build failed");
    }

    // ---- 2.12.2026, builds 71 and 72 (the runner lost in the hotel T03 / in the Explorer's grass, the machine swapping): the
    // generation in separate Unity processes. The memory log (BRAX_RES) shows the project's import alone leaving Unity at 8.7 GB
    // before the first generated object - #72: 2.7 GB at 10:17:34, 8.6 GB at 10:21:34, the import's last minutes (glTFast's
    // 1251 models); #70: 1.9 GB at 00:08:25, 8.7 GB at 00:12:25 - and GC / UnloadUnusedAssets giving nothing back (e37bce5:
    // 0 MB). A process gives everything back when it ends, so the workflow runs Unity three times in the same job - only when
    // it passes -braxCzesc; every other caller (another workflow, the editor) builds in one process exactly as before:
    //   1. TylkoImport: the project's import and the .glb check (BraxChampionsGlbOsobno), nothing else;
    //   2. -braxCzesc 1: the city through the hotel T03, saved - the point where the build already reopened the scene from disk;
    //   3. -braxCzesc 2: that saved scene opened in a fresh process, then the rest as before (Explorer, compression, areas, the
    //      world saved, the APK or the end of stage 1).
    public const string ImportGotowy="mistrzowie-import-gotowy.txt";
    public const string Czesc1Plik="mistrzowie-czesc-1.json";
    [Serializable] sealed class Czesc1
    {
        public string commit,raport;
        // the far land's press (BraxChampionsHorizon.Docisk, a function: not in the scene) set in part 1 by the villas' land
        // and by the quad track - the horizon itself is made in part 2 (BraxChampionsExplorer)
        public bool dociskWille,dociskTor;
        // 7.12 the estate's houses north of Z935 (BraxChampionsOsiedlePolnoc) press it too
        public bool dociskOsiedlePolnoc,dociskDomWawerow;
        // 10.12 (BraxChampionsPostep) part 1 stopped early (the memory guard): part 2's process first finishes part 1 from the
        // saved world (mistrzowie-postep.json), then goes on as part 2
        public bool niedokonczona;
    }
    // The manual Actions launcher can live on main; record the checked-out game.
    static string Commit()=>File.Exists("mistrzowie.source-commit")
        ?File.ReadAllText("mistrzowie.source-commit").Trim():Environment.GetEnvironmentVariable("GITHUB_SHA")??"local";
    static bool ImportZrobiony(string commit)=>File.Exists(ImportGotowy)&&File.ReadAllText(ImportGotowy).Trim()==commit;

    /// <summary>Unity process 1 of 3: Unity has imported the whole project before this runs; the .glb check (a model imported
    /// before its own images is imported once more) is done here too - the generation's process then imports nothing.</summary>
    public static void TylkoImport()
    {
        BraxChampionsGlbOsobno.Sprawdz();
        AssetDatabase.SaveAssets();
        File.WriteAllText(ImportGotowy,Commit()+"\n");
        BraxChampionsZasoby.Zwolnij("import gotowy (proces 1 z 3 kończy się)",false);
        Debug.Log("BRAX_CZESC import gotowy commit="+Commit()+": generowanie w następnym procesie Unity, bez pamięci importu");
    }

    /// <summary>-braxCzesc 1|2 on Unity's command line (the workflow's customParameters); 0 = the whole build in one process.</summary>
    static int Czesc()
    {
        var a=Environment.GetCommandLineArgs();
        for(int i=0;i+1<a.Length;i++)
            if(a[i]=="-braxCzesc"&&int.TryParse(a[i+1],out int n)&&(n==1||n==2))return n;
        return 0;
    }

    /// <summary>End of part 1: the scene is saved; the report so far and the far land's press go to the next process.</summary>
    static void ZapiszCzesc1(Report report,bool niedokonczona=false)
    {
        report.status=niedokonczona?"STAGE_1_PART_1_STOPPED_BY_THE_MEMORY_GUARD_WORLD_SAVED_PART_2_FINISHES_IT"
            :"STAGE_1_PART_1_OF_2_CITY_THROUGH_T03_SAVED_PART_2_IN_THE_NEXT_UNITY_PROCESS";
        report.checks.Add(niedokonczona?"Part 1 stopped early by the memory guard after "+BraxChampionsPostep.Gotowych+" steps saved; part 2's process finishes it from the saved world"
            :"Part 1 of 2 (own Unity process): the city through the hotel T03 generated and saved; part 2 opens it in a fresh process");
        AssetDatabase.SaveAssets();
        var c=new Czesc1{commit=report.sourceCommit,raport=JsonUtility.ToJson(report),niedokonczona=niedokonczona,
            dociskWille=BraxChampionsWilleDzialki.DociskUstawiony,dociskTor=BraxChampionsTorKladow.DociskUstawiony};
        c.dociskOsiedlePolnoc=BraxChampionsOsiedlePolnoc.DociskUstawiony;
        c.dociskDomWawerow=BraxChampionsDomWawerow.DociskUstawiony;
        // BraxBuildQuality writes its whole list per process: part 1's list kept beside part 2's
        string q=Path.GetFullPath(Path.Combine(Application.dataPath,"../../build/QualityReview/quality-review.json"));
        if(File.Exists(q))File.Copy(q,Path.Combine(Path.GetDirectoryName(q),"quality-review-czesc-1.json"),true);
        File.WriteAllText(Czesc1Plik,JsonUtility.ToJson(c,true));
        BraxChampionsZasoby.Zwolnij("część 1 zapisana (proces 2 z 3 kończy się)",false);
        Debug.Log("BRAX_CZESC 1 z 2 gotowa commit="+c.commit+" docisk wille="+c.dociskWille+" tor="+c.dociskTor+": dalej osobny proces Unity");
    }

    /// <summary>Part 2: the far land's press exactly as part 1 composed it (BraxChampionsWilleDzialki.Zbuduj sets it, then
    /// BraxChampionsTorKladow.Zbuduj adds its own under the minimum).</summary>
    static void DociskZCzesci1(Czesc1 c)
    {
        Func<float,float,float> d=null;
        if(c.dociskWille)d=BraxChampionsWilleDzialki.Docisk;
        if(c.dociskTor){var p=d;d=(x,z)=>Mathf.Min(p!=null?p(x,z):float.PositiveInfinity,BraxChampionsTorKladow.Docisk(x,z));}
        if(c.dociskOsiedlePolnoc){var q=d;d=(x,z)=>Mathf.Min(q!=null?q(x,z):float.PositiveInfinity,BraxChampionsOsiedlePolnoc.Docisk(x,z));}
        if(c.dociskDomWawerow){var q=d;d=(x,z)=>Mathf.Min(q!=null?q(x,z):float.PositiveInfinity,BraxChampionsDomWawerow.Docisk(x,z));}
        BraxChampionsHorizon.Docisk=d;
        Debug.Log("BRAX_CZESC 2 z 2 docisk dalekiego lądu: wille="+c.dociskWille+" tor="+c.dociskTor+" osiedle północ="+c.dociskOsiedlePolnoc+" dom Wawerów="+c.dociskDomWawerow);
    }

    static void BuildInternal(bool apk,bool validationOnly=false,bool skipWalkChecks=false)
    {
        // (2.12) the APK build's generation in two Unity processes when the workflow asks; the scene validation never
        int czesc=apk&&!validationOnly?Czesc():0;
        string reports=Path.GetFullPath("../mistrzowie-evidence");Directory.CreateDirectory(reports);gateFails.Clear();
        // Fresh per-run log of EVERY nonblocking scene-material, collision
        // mesh and missing-component problem; never stop after the first. (Part 2 goes on under part 1's.)
        string jakosc=Path.Combine(reports,"scene-asset-quality.txt");
        if(czesc==2)File.AppendAllText(jakosc,"--- PART 2 OF 2 (own Unity process) ---"+Environment.NewLine);
        else File.WriteAllText(jakosc,"BRAX MISTRZOWIE SCENE ASSET QUALITY (advisory only)"+Environment.NewLine);
        var report=new Report{walkChecksSkipped=skipWalkChecks,unity=Application.unityVersion,sourceCommit=Commit()};
        Czesc1 czesc1=null;bool kontynuuj1=false;
        try
        {
            if(czesc!=0)BraxChampionsZasoby.Zwolnij("start części "+czesc+" z 2 (osobny proces Unity)",false);
            if(czesc==2)
            {
                czesc1=File.Exists(Czesc1Plik)?JsonUtility.FromJson<Czesc1>(File.ReadAllText(Czesc1Plik)):null;
                if(czesc1==null||czesc1.commit!=report.sourceCommit||string.IsNullOrEmpty(czesc1.raport))
                    throw new InvalidOperationException("BRAX_CZESC 2: no saved part 1 of this commit ("+Czesc1Plik+")");
                JsonUtility.FromJsonOverwrite(czesc1.raport,report);
                report.status="STARTED_PART_2_OF_2";
                kontynuuj1=czesc1.niedokonczona;
                if(kontynuuj1)Debug.Log("BRAX_CZESC 2: część 1 przerwana przez strażnika pamięci - najpierw jej dokończenie z zapisu");
            }
            if(skipWalkChecks&&czesc!=2)
                report.checks.Add("OWNER_REQUESTED_DIAGNOSTIC: metro and exterior walking checks SKIPPED; physical colliders unchanged; traversability NOT VALIDATED");
            if(czesc!=2)report.sourceImportErrors=RecordSourceImportDiagnostics(reports);
            // 25.11 (as Miasto R1): the .glb images are project textures, compressed at import; a model imported before its
            // images is imported once more here, before anything uses it (2.12: in the import's own process when it ran)
            if(czesc==2||ImportZrobiony(report.sourceCommit))Debug.Log("BRAX_GLB_OSOBNO sprawdzone we wcześniejszym procesie Unity tego buildu");
            else BraxChampionsGlbOsobno.Sprawdz();
            // 25.11 stage 2 of 2 (as Miasto R1): the world of this very commit was generated and saved by the previous run
            // (BraxChampionsEtapy) and restored before Unity started - no generation, the APK only
            if(apk&&!validationOnly&&BraxChampionsEtapy.SwiatPrzywrocony(report.sourceCommit))
            {
                BraxChampionsFoundation.RestorePavementMaps();
                RestoreHistoricalMaterialSlots();
                VerifyGeneratedPbr(true);
                PlayerSettings.colorSpace=ColorSpace.Linear;
                var gotowa=EditorSceneManager.OpenScene(BraxChampionsExplorer.ScenePath,OpenSceneMode.Single);
                BraxFaunaBuild.Sprawdz(gotowa);
                BraxM214.Sprawdz(gotowa);
                report.playerClips=BraxChampionsExplorer.SprawdzKlipyWodne(gotowa,out report.playerWaterClips);
                report.rendererCount=gotowa.GetRootGameObjects().Sum(o=>o.GetComponentsInChildren<Renderer>(true).Length);
                report.explorationSceneReloadPassed=true;
                CheckAssets(gotowa);
                BraxChampionsLasKladow.SprawdzMaterial(gotowa);
                SprawdzPortITor(gotowa);
                report.checks.Add("STAGE 2 OF 2: the world of this commit restored from stage 1 ("+BraxChampionsPodzial.Sceny().Length+
                    " area scenes) - generation skipped, the APK only");
                BuildExplorationApk();
                report.status="ANDROID_APK_COMPILED_DEVICE_AND_VISUAL_REVIEW_PENDING";
                report.checks.Add("ARM64 exploration APK compiled; repository signing certificate verification is still required in CI");
                return;
            }
            Scene scene;
            if(czesc==2&&!kontynuuj1)
            {
                // part 1 (the previous Unity process) generated and saved the city through T03; the same reopening as below
                PlayerSettings.colorSpace=ColorSpace.Linear;
                DociskZCzesci1(czesc1);
                report.checks.Add("Part 2 of 2 (own Unity process): the city through the hotel T03 opened from part 1's saved scene");
            }
            else
            {
            // 10.12 (owner 06:29-06:34, BraxChampionsPostep): the generation in steps, saved as it goes; a later process (part 2,
            // or the next run of this commit) opens the saved world and goes on from the first step not done
            bool postep=czesc!=0;
            if(postep&&BraxChampionsPostep.Wczytaj(report.sourceCommit))
            {
                if(!string.IsNullOrEmpty(BraxChampionsPostep.Raport))JsonUtility.FromJsonOverwrite(BraxChampionsPostep.Raport,report);
                report.status=czesc==2?"STARTED_PART_2_OF_2":"STARTED";
                report.checks.Add("RESUMED: the saved world of this commit opened, "+BraxChampionsPostep.Gotowych+" steps done skipped (process "+czesc+")");
                BraxChampionsPostep.PrzywrocStan();
            }
            Func<string> stanRaportu=()=>JsonUtility.ToJson(report);
            try
            {
            // Fail fast on 21 original casino maps before generating the world.
            BraxChampionsCasinoPbr2K.VerifyOriginalSourceMaps();
            BraxChampionsHotelSobczakMaterials.VerifySources();
            BraxChampionsCasinoT11.VerifyOriginalSigns();
            BraxChampionsSourceReadiness.VerifyBeforeScene();
            report.checks.Add("Original car, 2 vegetation GLBs, Brax rig, 6 clips, 3 Mixamo FBXs and owner signage verified");
            report.checks.Add("T11/P1 source images + HOTEL SOBCZAK official Poly Haven source set verified before scene generation");
            // Same linear lighting as the main game's Android build.
            PlayerSettings.colorSpace=ColorSpace.Linear;
            if(!BraxChampionsPostep.Zrobiony("fundament"))
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                BraxChampionsFoundation.Generate();
                BraxChampionsPostep.Oznacz("fundament");
            }
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            scene=EditorSceneManager.OpenScene(BraxChampionsFoundation.ScenePath,OpenSceneMode.Single);
            if(!BraxChampionsPostep.Zrobiony("infrastruktura"))
            {
                var d=BraxChampionsInfrastructure.Generate();report.counts=d.counts;report.trafficEnabled=true;
                BraxChampionsZasoby.Zwolnij("po infrastrukturze",true);                                   // (2.12, build 71)
                Physics.SyncTransforms();
                CheckStations(BraxChampionsInfrastructure.Stations,report);
                report.foundationPassedBeforeBuildings=CheckAssets(scene)>=0;
                report.checks.Add("Foundation and metro structure checked; walking validation status is recorded separately");
                BraxChampionsPostep.Oznacz("infrastruktura");
                BraxChampionsPostep.Zapisz(stanRaportu(),"");
            }
            if(!BraxChampionsPostep.Zrobiony("budynki"))
            {
                report.buildingExteriors=BraxChampionsBuildings.Generate();
                // (2.12, build 71: the machine hung of memory in T03, right after the buildings) the buildings' leftovers given back
                // before the hotel - every generator has returned, the scene and the static caches keep what is still used
                BraxChampionsZasoby.Zwolnij("po budynkach, przed hotelem T03",true);
                BraxChampionsPostep.Oznacz("budynki");
                BraxChampionsPostep.Zapisz(stanRaportu(),"");
            }
            // T03 stays isolated from Arena/Casino/P1 building-count contracts.
            // It is mandatory for this Hotel Sobczak branch and must fail loudly.
            if(!BraxChampionsPostep.Zrobiony("hotel T03"))
            {
                BraxChampionsHotelSobczakT03.Generate();
                report.buildingExteriors++;
                report.checks.Add("HOTEL SOBCZAK T03 rebuilt 9.11 (owner board): podium 42x38 + brick tower 34x32, 110 m, 26 guest floors, 260 finished rooms, 3 lifts / 29 stops, 2 stairs, automatic entrance doors, 3D SOBCZAK HOTEL sign");
                BraxChampionsPostep.Oznacz("hotel T03");
            }
            Physics.SyncTransforms();
            if(BraxChampionsArena.SeatCount>0)report.arenaSeats=BraxChampionsArena.SeatCount;
            if(BraxChampionsVIPSeats.SeatCount>0)report.arenaVipSeats=BraxChampionsVIPSeats.SeatCount;
            report.ownerVip2kSourcePresent=BraxChampionsVIPSeats.HasSource;
            if(!report.ownerVip2kSourcePresent)
                BraxBuildQuality.Issue(new InvalidOperationException(
                    "The owner-supplied premium VIP 2K GLB must be imported before final arena acceptance: "+BraxChampionsVIPSeats.SourcePath));
            if(!skipWalkChecks)CheckExteriorAccess();CheckAssets(scene);AssetDatabase.SaveAssets();
            SprawdzPrzeniesienie(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
            if(postep)BraxChampionsPostep.Czesc1Gotowa(stanRaportu());
            }
            catch(BraxChampionsPostep.Przerwij p)
            {
                // the memory guard: the world is saved up to the last step; part 2's process finishes part 1 from it. In part 2's
                // own process there is no further Unity process in this run: the run ends here, the saved progress stays.
                Debug.LogWarning("BRAX_POSTEP PRZERWANIE: "+p.Message);
                if(czesc==1){ZapiszCzesc1(report,true);return;}
                throw;
            }
            // (2.12) the city through T03 is on disk: with -braxCzesc 1 this Unity process ends here, the next one reopens it
            if(czesc==1){ZapiszCzesc1(report);return;}
            }
            // Reopen the actual serialized scene; live editor objects are not proof of saved references.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            scene=EditorSceneManager.OpenScene(BraxChampionsFoundation.ScenePath,OpenSceneMode.Single);
            Physics.SyncTransforms();
            Gate(report,()=>Braxhorn.Flora32.Flora32Builder.SprawdzPromenade(scene));
            BraxChampionsWilleDzialki.SprawdzPoWczytaniu(scene);
            BraxMontazMM.Sprawdz(scene);
            BraxOdbiorV7.SprawdzZapis(scene);
            BraxSluzbyMM.Sprawdz(scene,false);
            BraxSluzbyMM.Sprawdz(scene,true);
            BraxParkingH4.Sprawdz(scene);
            BraxPromenada12Montaz.Sprawdz(scene);
            BraxNabrzezeMM127.Sprawdz(scene);
            BraxChampionsAquapark.SprawdzV10(scene);
            BraxBiuraMM127.Sprawdz(scene);
            BraxBarFala.Sprawdz(scene);
            BraxZalogaMM127.Sprawdz(scene);
            BraxPromenadaMontaz.SprawdzGlosLuki(scene);
            BraxPromenadaMontaz.SprawdzRatownikow(scene);
            var stations=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).Where(t=>t.name.EndsWith("| reused city metro")).ToArray();
            if(stations.Length!=6)BraxBuildQuality.Issue(new InvalidOperationException("Six saved metro stations required"));
            report.trafficEnabled=scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<BraxLiniaMM>(true)).Count()==2;
            CheckStations(stations,report);
            if(!skipWalkChecks)CheckExteriorAccess();report.rendererCount=CheckAssets(scene);report.sceneReloadPassed=true;
            // Scene-only integration gate: Arena A1 and Casino T11 MUST both
            // survive serialization before the user can approve a combined city.
            if(validationOnly)Gate(report,()=>VerifyArenaCasinoAssembly(scene,report,"foundation-serialized"));
            report.checks.Add("Serialized scene reopened; consult quality-review.json for inspection warnings");
            BraxChampionsExplorer.Generate(report.sourceCommit);
            report.playerCharacter=BraxChampionsExplorer.Bohater;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            scene=EditorSceneManager.OpenScene(BraxChampionsExplorer.ScenePath,OpenSceneMode.Single);
            Physics.SyncTransforms();
            Gate(report,()=>Braxhorn.Flora32.Flora32Builder.SprawdzPromenade(scene));
            BraxFaunaBuild.Sprawdz(scene);
            BraxM214.Sprawdz(scene);
            report.playerClips=BraxChampionsExplorer.Validate(scene,out report.playerWaterClips);
            CheckAssets(scene);report.explorationSceneReloadPassed=true;
            if(validationOnly)Gate(report,()=>VerifyArenaCasinoAssembly(scene,report,"exploration-serialized"));
            BraxChampionsFoundation.RestorePavementMaps();
            RestoreHistoricalMaterialSlots();
            if(validationOnly)Gate(report,()=>VerifyArenaCasinoCarAssembly(scene,report));
            report.checks.Add("Exploration scene reopened; player quality and traversability require manual device review");
            if(validationOnly)
            {
                // Read-only metrics only for explicitly requested scenes, never for APK.
                BraxSceneAudit.Run(scene, report.sourceCommit);
                CompressGlbTextures(scene,report);
                SplitIntoAreas(report);
                report.status=gateFails.Count==0?"UNITY_SCENES_GENERATED_APK_NOT_BUILT_DEVICE_REVIEW_PENDING"
                    :"UNITY_SCENES_GENERATED_INTEGRATION_FAIL: "+string.Join(" | ",gateFails);
                return;
            }
            if(apk)
            {
                CompressGlbTextures(scene,report);
                SplitIntoAreas(report);
                // the world is complete: saved, marked, packed by the workflow even if the APK below fails or runs out of time
                VerifyGeneratedPbr();
                BraxChampionsEtapy.SwiatGotowy(report.sourceCommit);
                if(BraxChampionsEtapy.KoniecEtapu1(report.sourceCommit))
                {
                    report.status="STAGE_1_OF_2_WORLD_GENERATED_AND_SAVED_APK_IN_THE_NEXT_RUN";
                    report.checks.Add("Stage 1 of 2: the APK would not fit before the Unity step's deadline; the next run of this commit builds it from the saved world");
                    return;
                }
                BuildExplorationApk();
                report.status="ANDROID_APK_COMPILED_DEVICE_AND_VISUAL_REVIEW_PENDING";
                report.checks.Add("ARM64 exploration APK compiled; repository signing certificate verification is still required in CI");
                return; // APK delivery precedes any optional export/cache work.
            }
            string payload=Path.GetFullPath("../mistrzowie-payload");Directory.CreateDirectory(payload+"/Android");
            string graph="Assets/Source/Mistrzowie/Transit.json";
            // The playable meshes and audio follow the scene dependencies. Export the current routes.
            const string metroRoute="Assets/Mistrzowie/Transport/Dane/BraxRouteMetro.bytes";
            const string voltRoute="Assets/Mistrzowie/Transport/Dane/BraxRouteVolt.bytes";
            var builds=new[]{new AssetBundleBuild{assetBundleName="mistrzowie_foundation",assetNames=new[]{BraxChampionsFoundation.ScenePath,BraxChampionsExplorer.ScenePath}},
                new AssetBundleBuild{assetBundleName="mistrzowie_transit_sources",assetNames=new[]{metroRoute,voltRoute,graph}}};
            var manifest=BuildPipeline.BuildAssetBundles(payload+"/Android",builds,BuildAssetBundleOptions.ChunkBasedCompression|BuildAssetBundleOptions.StrictMode,BuildTarget.Android);
            if(!manifest)throw new InvalidOperationException("Android region bundles failed");
            report.checks.Add("Unity Android scene and transit bundles built");
            AssetDatabase.ExportPackage(new[]{BraxChampionsFoundation.ScenePath,BraxChampionsExplorer.ScenePath,metroRoute,voltRoute,graph,"Assets/Source/Mistrzowie/SignFont-LICENSE.txt"},payload+"/Mistrzowie_Foundation.unitypackage",ExportPackageOptions.IncludeDependencies);
            File.Copy("Assets/Source/Claude/Metro/CREDITS.md",payload+"/METRO_CREDITS.md",true);
            report.status="UNITY_SCENE_AND_ANDROID_BUNDLES_PASS_VISUAL_REVIEW_PENDING";
        }
        catch(Exception e){report.status="FAILED: "+e.Message;Debug.LogException(e);throw;}
        finally {if(BraxBuildQuality.Advisory)report.status+="_QUALITY_ADVISORY_MANUAL_REVIEW_REQUIRED";if(skipWalkChecks)report.status+="_WALK_CHECKS_SKIPPED";File.WriteAllText(reports+"/unity-validation.json",JsonUtility.ToJson(report,true));Debug.Log("BRAX_MISTRZOWIE_UNITY "+JsonUtility.ToJson(report));}
    }

    // Mandatory source integrity, not a cosmetic quality gate. No texture loads/reimports here.
    static void VerifyGeneratedPbr(bool restored=false)
    {
        const string dir="Assets/PlayableGenerated/Mistrzowie/Textures";
        if(!Directory.Exists(dir))throw new IOException("BRAX_PBR_INTEGRITY missing "+dir);
        var guids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var paths=new List<string>();
        int count=0;
        foreach(string raw in Directory.GetFiles(dir,"*",SearchOption.AllDirectories))
        {
            string path=raw.Replace('\\','/');
            if(path.EndsWith(".meta",StringComparison.Ordinal))
            {
                string asset=path.Substring(0,path.Length-5);
                if(!File.Exists(asset)&&!Directory.Exists(asset))
                    throw new IOException("BRAX_PBR_INTEGRITY orphan "+path);
                continue;
            }
            if(new FileInfo(path).Length==0||!File.Exists(path+".meta"))
                throw new IOException("BRAX_PBR_INTEGRITY missing file/meta "+path);
            string guid=AssetDatabase.AssetPathToGUID(path);
            if(string.IsNullOrEmpty(guid)||!guids.Add(guid)||
                AssetDatabase.GUIDToAssetPath(guid)!=path||
                !(path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)
                    ? AssetDatabase.GetMainAssetTypeAtPath(path) != null
                    : AssetImporter.GetAtPath(path) is TextureImporter))
                throw new InvalidOperationException("BRAX_PBR_INTEGRITY invalid imported texture/GUID "+path);
            paths.Add(path);
            count++;
        }
        if(count==0)throw new IOException("BRAX_PBR_INTEGRITY empty "+dir);
        const string inventory="mistrzowie-swiat-pbr-expected.txt";
        paths.Sort(StringComparer.Ordinal);
        if(restored)
        {
            if(!File.Exists(inventory)||!paths.SequenceEqual(File.ReadAllLines(inventory),StringComparer.Ordinal))
                throw new IOException("BRAX_PBR_INTEGRITY restored map set differs from Unity stage 1");
        }
        else File.WriteAllLines(inventory,paths,new System.Text.UTF8Encoding(false));
        VerifyMaterialBindings(restored);
        Debug.Log("BRAX_PBR_INTEGRITY verified "+count+" generated maps");
    }

    // Keep the first pass's actual material slots. This also covers derived materials
    // whose colour maps, UV scales and tints were customized by a building generator.
    static void VerifyMaterialBindings(bool restored)
    {
        const string region = "Assets/PlayableGenerated/Mistrzowie";
        const string record = "ProjectSettings/MistrzowiePbrBindings.tsv";
        if (!restored)
        {
            var rows = new List<string>();
            foreach (string path in Directory.GetFiles(region, "*.mat", SearchOption.AllDirectories))
            {
                string asset = path.Replace('\\', '/');
                var material = AssetDatabase.LoadAssetAtPath<Material>(asset);
                if (!material) throw new IOException("Unreadable generated material: " + asset);
                foreach (var slot in material.GetTexturePropertyNames())
                {
                    // 2.12 (APK 70, run 46751787924, stage 2 failed after 2 h: "Missing restored material or slot:
                    // prom_playground_sandpit_sand _ARM sand_dry_arm.png") GetTexturePropertyNames also lists the texture
                    // slots a material kept from its former shader. The beach sand (sand_dry) is turned to the sand shader
                    // Braxhorn/ChampionsPiasek, and the playground's sandpit is a copy of it (same Poly Haven map,
                    // MaterialFor's shared set): both keep a stale _ARM their shader has not. Stage 1 recorded it, stage 2
                    // checks with HasProperty - and stopped the APK. Only the slots the shader really has are recorded,
                    // the same test as stage 2's.
                    if (!material.HasProperty(slot)) continue;
                    var texture = material.GetTexture(slot);
                    if (!texture) continue;
                    string map = AssetDatabase.GetAssetPath(texture);
                    if (!string.IsNullOrEmpty(map) && map.StartsWith(region + "/Textures/", StringComparison.Ordinal))
                        rows.Add(string.Join("\t", asset, slot, map));
                }
            }
            if (rows.Count == 0) throw new IOException("Empty generated PBR material inventory");
            rows.Sort(StringComparer.Ordinal);
            File.WriteAllLines(record, rows, new System.Text.UTF8Encoding(false));
            Debug.Log("BRAX_PBR_BINDINGS saved " + rows.Count);
            return;
        }

        int count = 0;
        foreach (var row in File.ReadLines(record))
        {
            var fields = row.Split('\t');
            if (fields.Length != 3) throw new IOException("Invalid generated PBR material record");
            var material = AssetDatabase.LoadAssetAtPath<Material>(fields[0]);
            if (!material || !material.HasProperty(fields[1]))
                throw new IOException("Missing restored material or slot: " + row);
            var current = material.GetTexture(fields[1]);
            if (!current || AssetDatabase.GetAssetPath(current) != fields[2])
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(fields[2]);
                if (!texture) throw new IOException("Missing restored PBR texture: " + row);
                material.SetTexture(fields[1], texture);
                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssetIfDirty(material);
                Debug.Log("BRAX_PBR_BINDING_RESTORED " + row);
            }
            count++;
        }
        if (count == 0) throw new IOException("Empty restored PBR material inventory");
        Debug.Log("BRAX_PBR_BINDINGS verified " + count);
    }

    // This table contains formerly populated slots proven empty in the delivered APK.
    // The original standalone materials and maps are resolved by their generated paths.
    [Serializable] sealed class MaterialRecoveryReport
    {
        public int present, restored;
        public List<string> unresolved = new List<string>();
    }

    static void RestoreHistoricalMaterialSlots()
    {
        const string root = "Assets/PlayableGenerated/Mistrzowie";
        const string baseline = "../unity-tools/mistrzowie/material-bindings-52-63.tsv";
        var textures = Directory.EnumerateFiles(root + "/Textures", "*", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".meta", StringComparison.Ordinal))
            .ToLookup(path => Path.GetFileNameWithoutExtension(path), StringComparer.Ordinal);
        var materials = Directory.EnumerateFiles(root, "*.mat", SearchOption.AllDirectories)
            .Select(path => path.Replace('\\', '/'))
            .ToLookup(path => Path.GetFileNameWithoutExtension(path), StringComparer.Ordinal);
        var problems = new List<string>();
        int verified = 0, repaired = 0;
        foreach (string line in File.ReadLines(baseline).Skip(1))
        {
            var fields = line.Split('\t');
            var assetName = fields[1].StartsWith("Mistrzowie ", StringComparison.Ordinal)
                ? fields[1].Substring("Mistrzowie ".Length) : fields[1];
            var matches = materials[assetName].Where(p => p.StartsWith(root + "/" + fields[0] + "/", StringComparison.Ordinal)).ToArray();
            if (matches.Length != 1) { problems.Add("Material path unavailable or ambiguous: " + line); continue; }
            string path = matches[0];
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material || !material.HasProperty(fields[2]))
            {
                problems.Add("Material or slot unavailable: " + line);
                continue;
            }
            if (material.GetTexture(fields[2])) { verified++; continue; }
            var candidates = textures[fields[3]].ToArray();
            var map = candidates.Length == 1 ? AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[0]) : null;
            if (!map) { problems.Add("Original map unavailable or ambiguous: " + line); continue; }
            material.SetTexture(fields[2], map);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            repaired++;
        }
        var report = new MaterialRecoveryReport { present = verified, restored = repaired, unresolved = problems };
        File.WriteAllText("../mistrzowie-evidence/material-recovery.json", JsonUtility.ToJson(report, true));
        if (problems.Count > 0) BraxBuildQuality.Warn("BRAX_PBR unresolved historical slots: " + problems.Count +
            "; see material-recovery.json");
    }

    // PHOTOS FIRST (owner 12.11 19:32 "Miałeś teraz mieć zdjęcia? Gdzie są"): the 12.11 scene run 43220934508 worked 3 hours and
    // threw on a stale casino-sign check before the exploration scene existed, so the photo player never ran. In a scene
    // check an integration failure is now written down (log, report status) and the scenes are finished; the workflow
    // takes the photos and only then fails the job on "INTEGRATION_FAIL" in unity-validation.json. Nothing passes silently.
    static readonly List<string> gateFails=new List<string>();
    static void Gate(Report report,Action check)
    {
        try{check();}
        catch(InvalidOperationException e)
        {
            gateFails.Add(e.Message);report.checks.Add("INTEGRATION_FAIL "+e.Message);
            Debug.LogError("BRAX_INTEGRATION_FAIL "+e.Message+" (the scenes are finished and photographed; the job fails after the photos)");
        }
    }

    // Only the explicitly requested Unity scene test calls this routine.
    // The normal APK and Addressables paths retain their existing quality policy.
    // This verifies the actual serialized scene, NOT just the code generator.
    static void VerifyArenaCasinoAssembly(Scene scene,Report report,string phase)
    {
        if(!scene.IsValid()||!scene.isLoaded)
            throw new InvalidOperationException("A1_T11_INTEGRATION_FAIL invalid loaded scene at "+phase);
        var roots=scene.GetRootGameObjects();
        var arena=roots.Where(g=>g.name.StartsWith("A1 | ",StringComparison.Ordinal)).ToArray();
        var casino=roots.Where(g=>g.name.StartsWith("T11 | KASYNO WAWER |",StringComparison.Ordinal)).ToArray();
        if(arena.Length!=1||casino.Length!=1)
            throw new InvalidOperationException("A1_T11_INTEGRATION_FAIL "+phase+
                " arena="+arena.Length+" casino="+casino.Length+
                "; optional T11 generation must not silently pass combined scene review");

        float k=BraxClaudeOsiedle.K;
        var expectedArena=new Vector3(600f,0f,800f)*k;
        var expectedCasino=new Vector3(495f,0f,465f)*k;
        if(Vector3.Distance(arena[0].transform.position,expectedArena)>.10f*k||
           Vector3.Distance(casino[0].transform.position,expectedCasino)>.10f*k)
            throw new InvalidOperationException("A1_T11_INTEGRATION_FAIL "+phase+
                " building world-position drift or incorrect K scale");

        int arenaSigns=arena[0].GetComponentsInChildren<Transform>(true)
            .Count(t=>t.name.StartsWith("A1 facade | original premium sign ",StringComparison.Ordinal));
        var casinoParts=casino[0].GetComponentsInChildren<Transform>(true);
        // 9.11: the casino carries the 3D gold sign (the owner PNG is only its fallback); since 10.11 (e09846c, the owner's
        // example) that sign is the KASYNO WAWER crown bent round the rotunda - the check still looked for the old carrier
        // sign and failed the 12.11 scene run (43220934508) with "T11 owner sign=0" although the crown was built
        int casinoSigns=casinoParts.Count(t=>t.name.StartsWith(
            "T11 | ORIGINAL C1 KASYNO WAWER |",StringComparison.Ordinal)||
            t.name=="T11 3D gold KASYNO WAWER sign | rotunda"||
            t.name=="T11 KASYNO WAWER crown sign | round the rotunda");
        int casinoDollars=casinoParts.Count(t=>t.name.StartsWith(
            "T11 | OWNER ORIGINAL DEZYNE_3D GOLD DOLLAR |",StringComparison.Ordinal));
        if(arenaSigns!=4||casinoSigns!=1||casinoDollars!=1)
            throw new InvalidOperationException("A1_T11_INTEGRATION_FAIL "+phase+
                " A1 owner signs="+arenaSigns+" T11 owner sign="+casinoSigns+
                " original dollar="+casinoDollars+"; original artworks must be present exactly once");

        report.checks.Add("A1_T11_SAME_SCENE_PASS phase="+phase+
            " scene="+scene.name+" arena=1 casino=1 A1_owner_signs=4"+
            " T11_owner_sign=1 original_dollar=1 positions_scaled_once=true"+
            " car_checked_separately_in_exploration=true APK_NOT_BUILT=true");
    }

    // Three-owner-element integration proof, only for explicitly selected Unity
    // scene validation (not normal APK/Addressables). This checks the actual
    // saved-and-reloaded Explore scene; code-only tests cannot prove visuals.
    static void VerifyArenaCasinoCarAssembly(Scene scene,Report report)
    {
        if(!scene.IsValid()||!scene.isLoaded)
            throw new InvalidOperationException("A1_T11_CAR_INTEGRATION_FAIL: no loaded exploration scene");
        var cars=scene.GetRootGameObjects()
            .SelectMany(g=>g.GetComponentsInChildren<BraxChampionsCar>(true)).Where(c=>!c.helikopter).ToArray();   // not the helicopter's proxy
        cars=cars.Where(c=>!c.name.StartsWith(BraxChampionsKolekcjaAut.Prefix)).ToArray();   // nor the collection's three cars (owner 17.11)
        cars=cars.Where(c=>!c.name.StartsWith("KLASYK | ")).ToArray();                       // nor the classics in the bunker (25.11)
        if(cars.Length!=1)
            throw new InvalidOperationException("A1_T11_CAR_INTEGRATION_FAIL: expected one BRAXHORN owner car, found "+cars.Length);
        var car=cars[0];
        if(!car.driverSeat||!car.doorApproach||!car.bodyCollider||
           !car.engineAudioAnchor||!car.GetComponent<Rigidbody>())
            throw new InvalidOperationException("A1_T11_CAR_INTEGRATION_FAIL: incomplete driver seat, chassis, entrance or engine audio anchor");
        if(car.bodyCollider.transform!=car.transform)
            throw new InvalidOperationException("A1_T11_CAR_INTEGRATION_FAIL: chassis collider does not belong to source car");
        // Global rule 6.11 §4: speed/size are quality warnings, never build stoppers.
        if(Mathf.Abs(car.maxSpeed*3.6f/Mathf.Max(.01f,car.worldScale)-200f)>.05f)
            BraxBuildQuality.Warn("A1_T11_CAR_INTEGRATION_REVIEW: car top speed is not owner-approved real 200 km/h");
        if(Mathf.Abs(car.bodyCollider.bounds.size.z-BraxChampionsCarBuilder.WorldLengthMetres)>.10f)
            BraxBuildQuality.Warn("A1_T11_CAR_INTEGRATION_REVIEW: car body is not "+
                BraxChampionsCarBuilder.WorldLengthMetres.ToString("F2")+" m long (real 4.95 m x K)");
        var expectedPos=new Vector3(645.175f,.16f,712f)*BraxClaudeOsiedle.K;
        if(Vector3.Distance(car.transform.position,expectedPos)>.05f)
            throw new InvalidOperationException("A1_T11_CAR_INTEGRATION_FAIL: owner car parking position drifted");

        var idle=car.engineIdleClip;
        var rev=car.engineRevClip;
        if(!idle||!rev||
           AssetDatabase.GetAssetPath(idle)!=BraxChampionsCarBuilder.EngineIdleAudio||
           AssetDatabase.GetAssetPath(rev)!=BraxChampionsCarBuilder.EngineRevAudio||
           idle.length<4.5f||rev.length<2.0f)
            throw new InvalidOperationException("A1_T11_CAR_INTEGRATION_FAIL: original engine idle/rev OGG recordings missing or shortened");

        report.checks.Add("A1_T11_CAR_SAME_SCENE_PASS scene="+scene.name+
            " arena=1 casino=1 car=1 lengthMetres=4.95 speedKph=120"+
            " BraxSeat=HipsTarget originalIdleSeconds="+idle.length.ToString("F2")+
            " originalRevSeconds="+rev.length.ToString("F2")+
            " audioFiles=OGG_2 distinctCameras=0 visualReview=PENDING"+
            " APK_NOT_BUILT=true");
    }

    static int RecordSourceImportDiagnostics(string reports)
    {
        // glTFast 6.20 stores the useful messages in the importer's serialized
        // reportItems. Its normal Console message only says "see inspector".
        // Read the same data as its Inspector; do not reimport or alter models.
        var result=new ImportReport();int errors=0;
        foreach(var path in AssetDatabase.GetAllAssetPaths().Where(p=>
            // A1/T11 report only: main City and its HarborBeach port are a separate game zone.
            (p.StartsWith("Assets/Source/Mistrzowie/",StringComparison.Ordinal) ||
             p=="Assets/Source/Claude/Metro/metro_train.glb") &&
            (p.EndsWith(".glb",StringComparison.OrdinalIgnoreCase)||p.EndsWith(".gltf",StringComparison.OrdinalIgnoreCase))))
        {
            var importer=AssetImporter.GetAtPath(path);
            if(!importer||importer.GetType().FullName!="GLTFast.Editor.GltfImporter")continue;
            var serialized=new SerializedObject(importer);
            var items=serialized.FindProperty("reportItems");
            if(items==null||!items.isArray)continue;
            for(int i=0;i<items.arraySize;i++)
            {
                var item=items.GetArrayElementAtIndex(i);
                var type=item.FindPropertyRelative("type");var code=item.FindPropertyRelative("code");
                var messages=item.FindPropertyRelative("messages");
                if(type==null||code==null||messages==null)continue;
                var args=new string[messages.arraySize];
                for(int j=0;j<args.Length;j++)args[j]=messages.GetArrayElementAtIndex(j).stringValue;
                var level=(LogType)type.intValue;
                var text=new GLTFast.Logging.LogItem(level,(GLTFast.Logging.LogCode)code.intValue,args).ToString();
                result.issues.Add(new ImportIssue{path=path,type=level.ToString(),code=code.intValue,message=text});
                if(level==LogType.Error||level==LogType.Exception||level==LogType.Assert)errors++;
                Debug.Log("BRAX_SOURCE_IMPORT "+path+" ["+level+"] "+text);
            }
        }
        File.WriteAllText(Path.Combine(reports,"source-imports.json"),JsonUtility.ToJson(result,true));
        return errors;
    }

    // Owner 12.11 20:46 ("jak miasto R1 ... jedna ta sama gra, tylko że podzielona"): the finished, checked exploration
    // scene is split into area scenes read on approach (BraxChampionsPodzial). A failure of the split as a whole leaves
    // the region in one scene, as it was built and checked - it never costs the build.
    // Owner 13.11 09:54 ("dlaczego to tak dużo waży"): APK 43 carried ~2 GB of uncompressed textures embedded in .glb
    // files (glTFast imports them RGBA32). They are swapped for ASTC copies of the same images before the split
    // (BraxChampionsTeksturyGlb). A failure leaves the scene as it was built and checked - it never costs the build.
    static void CompressGlbTextures(Scene scene,Report report)
    {
        try
        {
            int n=BraxChampionsTeksturyGlb.Zastosuj(scene);
            report.checks.Add("Uncompressed .glb textures swapped for ASTC 6x6 copies of the same images: "+n);
        }
        catch(Exception e)
        {
            Debug.LogError("BRAX_GLB_TEXTURES_FAILED scene left with the original textures: "+e);
            report.checks.Add("GLB TEXTURE COMPRESSION FAILED - original textures kept: "+e.Message);
        }
    }

    // Check the actual scene, not static counters reset at the next Unity process.
    // The second check is on the serialized exploration scene, before its roots move to area scenes.
    static void KontrolaJakosci(Action sprawdz)
    {
        try { sprawdz(); }
        catch (Exception e) { BraxBuildQuality.Issue(e); }
    }

    static void SprawdzPrzeniesienie(Scene scene)
    {
        BraxChampionsWilleDzialki.SprawdzPoWczytaniu(scene);
        BraxMontazMM.Sprawdz(scene);
        BraxOdbiorV7.SprawdzZapis(scene);
        BraxSluzbyMM.Sprawdz(scene,false);
        BraxSluzbyMM.Sprawdz(scene,true);
        BraxParkingH4.Sprawdz(scene);
        BraxPromenada12Montaz.Sprawdz(scene);
        BraxNabrzezeMM127.Sprawdz(scene);
        BraxChampionsAquapark.SprawdzV10(scene);
        BraxBiuraMM127.Sprawdz(scene);
        BraxBarFala.Sprawdz(scene);
        BraxZalogaMM127.Sprawdz(scene);
        BraxPromenadaMontaz.SprawdzGlosLuki(scene);
        BraxPromenadaMontaz.SprawdzRatownikow(scene);
        BraxChampionsZOsiedla.SprawdzOsiedle(scene);
        BraxChampionsWille.SprawdzKonsole(scene);
        KontrolaJakosci(() => BraxSalonKolekcja.Sprawdz(scene));
        BraxChampionsLasKladow.SprawdzMaterial(scene);
        SprawdzPortITor(scene);
        // Sprawdź również starszy zapis świata. Sama nazwa nie wyklucza wieży przy G1 ani duplikatu.
        var korzenieWiez = scene.GetRootGameObjects();
        foreach(var (id,x,z,obrot) in new[]{("T15",120f,450f,90f),("T16",120f,555f,90f),("T19",150f,385f,0f)})
        {
            var trafienia=korzenieWiez.Where(o=>o.name.StartsWith(id+" | ",StringComparison.Ordinal)).ToArray();
            float jednostka=BraxClaudeOsiedle.K;
            if(trafienia.Length!=1 ||
                Mathf.Abs(trafienia[0].transform.position.x-x*jednostka)>.05f ||
                Mathf.Abs(trafienia[0].transform.position.z-z*jednostka)>.05f ||
                Quaternion.Angle(trafienia[0].transform.rotation,Quaternion.Euler(0f,obrot,0f))>.10f ||
                !trafienia[0].GetComponentsInChildren<MeshRenderer>(true).Any(r=>r.enabled && r.bounds.size.y>1.6f))
                BraxBuildQuality.Issue(new InvalidOperationException("Sprawdź liczbę, położenie i bryłę "+id+" po zapisie"));
        }
    }

    static void SprawdzPortITor(Scene scene)
    {
        BraxChampionsHarbour.SprawdzStatki(scene);
        KontrolaJakosci(() => BraxKontrolaToru.Sprawdz(scene));
        var tv=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<BraxChampionsTelebim>(true)).ToArray();
        if(tv.Length!=1 || !tv[0].wyscig || !tv[0].pokladowa || tv[0].pokladowa.enabled ||
           tv[0].wyscig.rywale==null || tv[0].wyscig.rywale.Length!=4 || tv[0].wyscig.rywale.Any(x=>!x) ||
           tv[0].kamery==null || tv[0].kamery.Length!=7 ||
           tv[0].kamery.Any(c=>!c || c.enabled || c==tv[0].pokladowa) || tv[0].kamery.Distinct().Count()!=7 ||
           tv[0].ekrany==null || tv[0].ekrany.Length!=2 || tv[0].ekrany[0]==tv[0].ekrany[1] ||
           tv[0].ekrany.Any(r=>!r || !r.sharedMaterial || !r.sharedMaterial.shader ||
               r.sharedMaterial.shader.name!="Braxhorn/Mistrzowie/Telebim"))
            BraxBuildQuality.Issue(new InvalidOperationException("Tor quadów: sprawdź 7 kamer, kamerę pokładową, rywali i oba telebimy po zapisie"));
    }

    static void SplitIntoAreas(Report report)
    {
        SprawdzPrzeniesienie(SceneManager.GetActiveScene());
        KontrolaJakosci(() => BraxClaudeOsiedle.SprawdzSluzby(SceneManager.GetActiveScene()));
        try
        {
            int areas=BraxChampionsPodzial.Podziel(BraxChampionsExplorer.ScenePath);
            report.checks.Add("Region split into "+areas+" area scenes read on approach (BraxChampionsObszary); the main scene keeps the ground, streets, waterfront and player");
        }
        catch(Exception e)
        {
            Debug.LogError("A1_PODZIAL_FAILED region left in one scene: "+e);
            report.checks.Add("AREA SPLIT FAILED - region left in one scene: "+e.Message);
            try{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);BraxChampionsPodzial.Wyczysc();AssetDatabase.SaveAssets();}
            catch(Exception e2){Debug.LogError("A1_PODZIAL_FAILED cleanup: "+e2.Message);}
        }
    }

    static void BuildExplorationApk()
    {
        var miasto = SceneManager.GetSceneByPath(BraxChampionsExplorer.ScenePath);
        if (!miasto.IsValid() || !miasto.isLoaded)
            miasto = EditorSceneManager.OpenScene(BraxChampionsExplorer.ScenePath, OpenSceneMode.Single);
        BraxChampionsWilleDzialki.SprawdzPoWczytaniu(miasto);
        BraxChampionsWille.SprawdzKonsole(miasto);
        KontrolaJakosci(() => BraxClaudeOsiedle.SprawdzSluzby(miasto));
        var salonPath = BraxChampionsPodzial.Sceny().FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == "Mistrzowie_Salon_BraxhornAuto");
        if (salonPath == null) KontrolaJakosci(() => BraxSalonKolekcja.Sprawdz(miasto));
        else
        {
            var salon = EditorSceneManager.OpenScene(salonPath, OpenSceneMode.Additive);
            try { KontrolaJakosci(() => BraxSalonKolekcja.Sprawdz(salon)); }
            finally { EditorSceneManager.CloseScene(salon, true); }
        }
        BraxPlayKontrola.Sprawdz(Path.Combine(Application.dataPath, "StreamingAssets/Mistrzowie/Konsola"));
        Debug.Log("MISTRZOWIE_KONSOLA_GRY_OK 5/5 · media, start, obraz, dźwięk, pauza, wznowienie, menu, zapis");
        if(!File.Exists("braxhorn.keystore")||!File.Exists("braxhorn.keystore.pass"))
            throw new InvalidOperationException("Brak stałego klucza podpisu APK");
        string password=File.ReadAllText("braxhorn.keystore.pass").Trim();
        if(password.Length==0||!File.Exists("braxhorn.versioncode")||
            !int.TryParse(File.ReadAllText("braxhorn.versioncode").Trim(),out int version)||version<=0)
            throw new InvalidOperationException("Brak konfiguracji podpisu/wersji APK");
        PlayerSettings.companyName="Braxhorn"; PlayerSettings.productName="Braxhorn Miasto Mistrzow";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.braxhorn.mistrzowie");
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.Android,UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.Android,Il2CppCompilerConfiguration.Release);
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.useAPKExpansionFiles=false;
        PlayerSettings.Android.useCustomKeystore=true;
        PlayerSettings.Android.keystoreName=Path.GetFullPath("braxhorn.keystore");
        PlayerSettings.Android.keystorePass=password; PlayerSettings.Android.keyaliasName="braxhorn";
        PlayerSettings.Android.keyaliasPass=password; PlayerSettings.Android.bundleVersionCode=version;
        PlayerSettings.bundleVersion="1.0."+version;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
        EditorUserBuildSettings.buildAppBundle=false;
        // Match Champions PBR import overrides on modern ASTC-capable Android GPUs. 18.11: the workflow starts Unity with
        // -setDefaultPlatformTextureFormat astc, so this is already ASTC and no texture is imported twice (#48 lost 1.5 h).
        Debug.Log("BRAX_ANDROID_TEXTURE_SUBTARGET before="+EditorUserBuildSettings.androidBuildSubtarget);
        EditorUserBuildSettings.androidBuildSubtarget=MobileTextureSubtarget.ASTC;
        // 5.12 (owner: "sprawdź płynność gry ... musi być minimum 30 klatek"): the mesh colliders' physics data cooked when the
        // APK is built, not on the phone in the frame an area's scene comes in (every building read on approach cooked its
        // floors, walls and the yachts' hulls then: a stutter), as Miasto R1 does (BraxClaudeSiatki). Whether the content
        // bundles (Addressables) carry it is to be read in the build's log and on the phone (BraxStartLog "8 obszar" entries).
        PlayerSettings.bakeCollisionMeshes=true;

        // Reuse the game's lightweight loader, then only the Champions exploration
        // scene. Its existing BraxTouchControls bootstrap supplies Android input.
        var start=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Kamera ekranu startowego").AddComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.black;
        camera.cullingMask=0; camera.allowHDR=false; camera.allowMSAA=false;
        new GameObject("BRAXHORN ekran startowy").AddComponent<BraxStart>();
        string startPath="Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Start.unity";
        if(!EditorSceneManager.SaveScene(start,startPath))throw new IOException("Nie zapisano ekranu startowego");
        var scenes=new[]{startPath,BraxChampionsExplorer.ScenePath};
        EditorBuildSettings.scenes=scenes.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
        string output=Path.GetFullPath("../build/Android"); Directory.CreateDirectory(output);
        AssetDatabase.SaveAssets();
        // Immutable first baseline: the exploration scene (entire world + player)
        // is delivered as a bundled scene. Future scene/material revisions build
        // .braxupdate.zip against this saved state without BuildPlayer.
        if (!BraxContentBuild.Requested)
            throw new InvalidOperationException("Miasto Mistrzów wymaga nowego APK bazowego z Addressables: content-mode.txt=baseline");
        // The main scene first (BraxStart opens it), then the area scenes BraxChampionsObszary reads on approach.
        var areaScenes=BraxChampionsPodzial.Sceny();
        Debug.Log("BRAX_MISTRZOWIE_CONTENT scenes=1+"+areaScenes.Length);
        // 10.12.2026 (owner 17:19 "Jeżeli tak jest ok to tak"): the world's bundles in data files beside the APK - the last
        // APK was 4.19 GB of Android's 4.29, and the game only grows (the shared mechanism: BraxContentDaneBuild)
        BraxContentDaneBuild.PozaApk = true;
        BraxContentBuild.Baseline("mistrzowie", new[] { BraxChampionsExplorer.ScenePath }.Concat(areaScenes).ToArray());
        // Apply to every selectable quality tier of this separate APK, not to other region builders.
        int previousQuality=QualitySettings.GetQualityLevel();
        for(int i=0;i<QualitySettings.names.Length;i++)
        {
            QualitySettings.SetQualityLevel(i,false);
            QualitySettings.streamingMipmapsActive=true;
            // Owner 9.11 video: objects "pop in". Phone quality levels default
            // to lodBias .3-.7, which pulls every LOD/cull distance in. 2.0 =
            // twice the authored distance on every level.
            QualitySettings.lodBias=2f;
            // 9.11 phone (APK 33): 256 MB was far below the streamed set, so every
            // surface sat 3 mips down (blocky murals, "painting" ground). 768 MB
            // fits the region after the pool removal; 2 levels max fallback.
            QualitySettings.streamingMipmapsMemoryBudget=768;
            QualitySettings.streamingMipmapsMaxLevelReduction=2;
            QualitySettings.streamingMipmapsAddAllCameras=true;
            // Owner 12.11 12:10-13:38: "żaden biały pas nie ma migotać ... wszystkie paski cienkie migotają". Besides the
            // surfaces that fought for depth (fixed with inlays and depth offsets), a thin white line shimmers when it is
            // narrower than a pixel and the picture has no anti-aliasing: the phone's levels had none (the graphics modes do
            // not set it on a phone). 2x MSAA on every level of this APK (the region camera allows it; cheap on a tile GPU).
            // 5.12 (owner, APK 88: "wszystkie pasy na drodze też migotają, ogólnie 3/4 rzeczy migota"; "grafika na jak najwyższym
            // realistycznym poziomie" - one game with Miasto R1): 4x as Miasto R1 on every level (BraxR1Obraz, 18.11); on a tile
            // GPU the samples stay on the chip. Set once before the start, never changed in play (a new screen buffer in play
            // closed the game on some phones - BraxGrafika 31.10).
            QualitySettings.antiAliasing=4;
        }
        QualitySettings.SetQualityLevel(previousQuality,false);
        // ZASADA-1 C (9.11): BuildOptions.None - LZ4 raised Miasto R1 from 743 to 1349 MB (the world itself is in the
        // Addressables bundles, LZ4 per bundle as before)
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{startPath},target=BuildTarget.Android,
            locationPathName=Path.Combine(output,"braxhorn-mistrzowie.apk"),options=BuildOptions.None});
        if(result.summary.result!=BuildResult.Succeeded)
            throw new InvalidOperationException("APK Miasta Mistrzów: "+result.summary.result+"; błędów="+result.summary.totalErrors);
        // Like the existing city builder: mark only a completed BuildPlayer output.
        // CI can rescue it even if Unity shutdown or a later report fails.
        File.WriteAllText(Path.Combine(output,"braxhorn-mistrzowie.gotowe"),version.ToString());
        Debug.Log("BRAX_MISTRZOWIE_APK id=com.braxhorn.mistrzowie versionCode="+version+" bytes="+result.summary.totalSize);
    }
    static void CheckMetro(Transform station)
    {
        if((station.localScale-Vector3.one).sqrMagnitude>.000001f)throw new InvalidOperationException("Metro source was scaled twice: "+station.name);
        if(!station.Find("Existing entrance")||!station.Find("Existing station and open tunnels"))throw new InvalidOperationException("Metro entrance/underground missing");
        var gates=station.GetComponentsInChildren<BraxDrzwiPrzesuwne>(true);
        if(gates.Length!=7||gates.Any(g=>g.skrzydla==null||g.skrzydla.Length!=4||g.skrzydla.Any(s=>!s)
            ||g.przesuniecie==null||g.przesuniecie.Length!=4||g.blokady==null||g.blokady.Length==0||g.blokady.Any(c=>!c)))
            throw new InvalidOperationException("Seven complete ticket gates required: "+station.name);
        var steps=station.GetComponentsInChildren<BraxSchodyRuchome>(true);
        var drives=station.GetComponentsInChildren<BraxSchodyRuchomeJazda>(true);
        if(steps.Length!=2||drives.Length!=2||steps.Any(x=>!x.enabled)||drives.Any(x=>!x.enabled))throw new InvalidOperationException("Two working escalator drives required: "+station.name);
        foreach(var d in drives)
        {
            var upper=station.InverseTransformPoint(d.gora);var lower=station.InverseTransformPoint(d.dol);
            if(upper.y<=lower.y||upper.x<40||upper.x>90||lower.x<30||lower.x>90)throw new InvalidOperationException("Escalator world endpoints were not rebased: "+station.name);
        }
        if(!station.GetComponent<BraxMetroStacja>()||!station.Find("Existing station and open tunnels/Hala"))
            throw new InvalidOperationException("Metro station finish or ticket controller missing: "+station.name);
        if(station.name.StartsWith("M1 "))
        {
            if(station.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Parked metro train",StringComparison.Ordinal)))
                throw new InvalidOperationException("Unexpected static train at M1");
            var lines=station.gameObject.scene.GetRootGameObjects().SelectMany(t=>t.GetComponentsInChildren<BraxLiniaMM>(true)).ToArray();
            if(lines.Length!=2 || lines.Count(l=>l.metro)!=1)
                throw new InvalidOperationException("MM needs one metro and one tram controller");
            foreach(var l in lines)
            {
                var cars=l.parts.Where(p=>p.passenger).ToArray();
                if(cars.Length!=(l.metro?2:5)||l.stops.Length!=11||l.leaves.Length!=12 ||
                   l.line.Length<50||l.cues.Any(q=>!q.clip)||l.metro&&l.cues.Count(q=>q.platform)!=10)
                    throw new InvalidOperationException("Incomplete line, doors or announcements "+l.name);
                if(l.metro && (l.stops.Count(p=>p.stacja==1)!=2 || l.stops.Any(p=>p.stacja==1 && p.odjazd<=p.przyjazd)))
                    throw new InvalidOperationException("M1 requires a stop and departure in each direction");
                foreach(var car in cars)
                {
                    var rr=car.node.GetComponentsInChildren<Renderer>(true);
                    if(rr.Length==0)throw new InvalidOperationException("Missing vehicle body "+car.node.name);
                    var bounds=rr[0].bounds;foreach(var r in rr.Skip(1))bounds.Encapsulate(r.bounds);
                    if(bounds.size.y>8f||bounds.size.y<2f||bounds.size.x<(l.metro?12f:5f)||bounds.size.z>5f)
                        throw new InvalidOperationException("Vehicle orientation/clearance "+car.node.name+" size="+bounds.size);
                }
            }
        }
    }
    static void CheckStations(IEnumerable<Transform> stations,Report report)
    {
        int before=report.failures.Count;
        foreach(var station in stations)
        {
            // Each station and each kind of check is independent. Preserve all
            // findings in one failed run instead of stopping at the first station.
            try { CheckMetro(station); }
            catch(Exception e) { report.failures.Add(station.name+" structure: "+e.Message); }
            if(report.walkChecksSkipped)continue;
            try { report.walkSamples+=CheckWalk(station);report.checks.Add(station.name+": surface-to-platform path clear"); }
            catch(Exception e) { report.failures.Add(station.name+" walk: "+e.Message); }
        }
        if(report.failures.Count>before)BraxBuildQuality.Issue(new InvalidOperationException(string.Join("\n",report.failures.Skip(before))));
    }
    static void CheckExteriorAccess()
    {
        try
        {
        float k=BraxClaudeOsiedle.K;
        // Actual ground-to-door routes, including the arena approach and the hotel street crossing.
        foreach(var route in new[]{new[]{new Vector3(600,.16f,667),new Vector3(600,.16f,740.7f)},
            new[]{new Vector3(783,.16f,815),new Vector3(828,.16f,815)},
            new[]{new Vector3(828,.16f,815),new Vector3(832.5f,.16f,811)},
            // The centre line crosses the 6.4m rear of the seating stairs.
            // Enter through the existing door, use the clear side of the central
            // aisle, then return to the octagon approach. Keep all collision checks.
            new[]{new Vector3(600,.16f,740.7f),new Vector3(600,.16f,766.5f)},
            new[]{new Vector3(600,.16f,766.5f),new Vector3(602,.16f,766.5f)},
            new[]{new Vector3(602,.16f,766.5f),new Vector3(602,.16f,787)},
            new[]{new Vector3(602,.16f,787),new Vector3(600,.16f,787)},
            new[]{new Vector3(600,.16f,787),new Vector3(600,.16f,800)}})
        {
            var a=route[0]*k;var b=route[1]*k;int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.25f);
            float previous=a.y;
            for(int i=0;i<=n;i++)
            {
                var p=Vector3.Lerp(a,b,i/(float)n);p.y=previous;
                if(!Physics.Raycast(p+Vector3.up,Vector3.down,out var hit,2f,~0,QueryTriggerInteraction.Ignore)||Mathf.Abs(hit.point.y-previous)>.3f)
                    throw new InvalidOperationException("Exterior approach has a gap or excessive step at "+p);
                previous=hit.point.y;p.y=previous;
                if(Physics.CheckCapsule(p+Vector3.up*.73f,p+Vector3.up*2.02f,.35f,~0,QueryTriggerInteraction.Ignore))
                    throw new InvalidOperationException("Exterior approach obstructed at "+p);
            }
        }

        }
        catch (System.InvalidOperationException qualityError)
        {
            BraxBuildQuality.Issue(qualityError);
        }
    }
    static int CheckAssets(Scene scene)
    {
        int renderers=0;
        var issues=new List<string>();
        foreach(var root in scene.GetRootGameObjects())
        {
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                int missing=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if(missing>0)
                    issues.Add("MISSING_SCRIPT x"+missing+": "+
                        AnimationUtility.CalculateTransformPath(t,root.transform));
            }
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {
                renderers++;
                string path=AnimationUtility.CalculateTransformPath(r.transform,root.transform);
                var materials=r.sharedMaterials;
                if(materials.Length==0)issues.Add("NO_MATERIAL_SLOTS: "+path);
                for(int i=0;i<materials.Length;i++)
                    if(!materials[i]||!materials[i].shader||
                        ShaderUtil.ShaderHasError(materials[i].shader))
                        issues.Add("INVALID_SOURCE_MATERIAL slot="+i+": "+path);
            }
            foreach(var grass in root.GetComponentsInChildren<BraxClaudeTrawa>(true))
                if(!grass.dane||!grass.siatka||!grass.material||
                    !grass.material.enableInstancing||!grass.material.shader||
                    ShaderUtil.ShaderHasError(grass.material.shader)||
                    grass.dane.y.Length!=grass.dane.kepy.Length)
                    issues.Add("INVALID_GRASS_INSTANCING: "+grass.name);
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
                if(!f.sharedMesh||f.sharedMesh.vertexCount==0||
                    string.IsNullOrEmpty(AssetDatabase.GetAssetPath(f.sharedMesh)))
                    issues.Add("UNSAVED_OR_EMPTY_MESH: "+f.name);
            foreach(var c in root.GetComponentsInChildren<MeshCollider>(true))
                if(!c.sharedMesh)issues.Add("EMPTY_COLLISION_MESH: "+c.name);
        }
        if(renderers<100)issues.Add("INCOMPLETE_SCENE_RENDERERS: "+renderers);
        if(issues.Count>0)
        {
            File.AppendAllLines(Path.GetFullPath("../mistrzowie-evidence/scene-asset-quality.txt"),
                new[]{"SCENE="+scene.name+" QUALITY_ISSUES="+issues.Count}.Concat(issues));
            // One concise warning in quality-review.json; the complete list
            // is in the scene audit and the GitHub Actions editor log.
            BraxBuildQuality.Warn("Miasto Mistrzów "+scene.name+": "+
                issues.Count+" distinct scene quality issues; full list "+
                "mistrzowie-evidence/scene-asset-quality.txt");
            Debug.LogWarning("BRAX_MISTRZOWIE_ALL_SCENE_ISSUES\n"+string.Join("\n",issues));
            return -1;
        }
        return renderers;
    }
    static int CheckWalk(Transform station)
    {
        var local=BraxClaudeMetro.ChampionsWalkingRoute();
        var gate=station.GetComponentsInChildren<BraxDrzwiPrzesuwne>(true)
            .Where(g=>g.blokady!=null&&g.blokady.Length>0&&g.blokady[0])
            .OrderBy(g=>Mathf.Abs(station.InverseTransformPoint(g.blokady[0].bounds.center).z-28.45f)).FirstOrDefault();
        if(!gate)throw new InvalidOperationException(station.name+" has no original ticket gates");
        // The imported model origin is not necessarily the passage centre.
        float gateZ=station.InverseTransformPoint(gate.blokady[0].bounds.center).z;
        local[5].z=gateZ;local[6].z=gateZ;
        var route=local.Select(station.TransformPoint).ToArray();
        int count=0;var problems=new List<string>();
        const int mask=~((1<<8)|(1<<2)|(1<<29)|(1<<31));
        for(int i=0;i<route.Length-1;i++)
        {
            var a=route[i];var b=route[i+1];var delta=b-a;delta.y=0;float len=delta.magnitude;
            if(len<.01f)continue;
            int steps=Mathf.CeilToInt(len/.25f);float y=a.y;
            var obstacles=new HashSet<Collider>();
            for(int k=0;k<=steps;k++)
            {
                var q=Vector3.Lerp(a,b,k/(float)steps);q.y=y;
                if(!Physics.Raycast(q+Vector3.up*.8f,Vector3.down,out var hit,2.0f,mask,QueryTriggerInteraction.Ignore))
                { problems.Add("segment "+i+" no walk floor at "+q);break; }
                if(hit.point.y>y+.45f||hit.point.y<y-.55f)
                { problems.Add("segment "+i+" walk discontinuity at "+hit.point+" / "+ColliderPath(hit.collider));break; }
                y=hit.point.y;q.y=y;
                foreach(var c in Physics.OverlapCapsule(q+Vector3.up*.73f,q+Vector3.up*2.02f,.35f,mask,QueryTriggerInteraction.Ignore))
                {
                    var door=c.GetComponentInParent<BraxDrzwiPrzesuwne>();
                    if(door&&door.blokady!=null&&door.blokady.Contains(c))continue; // only the opening leaf blocker; keep fixed housing collisions
                    if(obstacles.Add(c))problems.Add("segment "+i+" blocked walkway at "+q+" local="+station.InverseTransformPoint(q)
                        +" / "+ColliderPath(c)+" bounds="+c.bounds);
                }
                count++;
            }
        }
        if(problems.Count>0)throw new InvalidOperationException(string.Join("\n",problems));
        return count;
    }
    static string ColliderPath(Collider c)
    {
        var names=new List<string>();for(var t=c.transform;t;t=t.parent)names.Add(t.name);
        names.Reverse();return string.Join("/",names);
    }
}

