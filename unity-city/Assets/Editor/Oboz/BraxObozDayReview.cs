using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using P = BraxLigaTabela.Proba;

// Isolated CI Play Mode review. Inputs go through the production controllers;
// this harness never awards attempts, meals, bouts, mornings or campfires.
// A generated scene, an imported model or a compiled script is not a passed day.
public static class BraxObozDayReview
{
    const string Session = "Braxhorn.Camp.DayReview";
    const float K = BraxObozZawodnik.K;
    const BindingFlags ReadFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string[] PrefKeys = { BraxObozPlan.Klucz, BraxObozPlan.KopiaPlanu, BraxStatystyki.Klucz };
    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/CampDayReview"));

    [Serializable] public sealed class Check
    { public string name, status = "incomplete", detail; }
    [Serializable] public sealed class Log
    { public string level, message, stack; public float time; }
    [Serializable] public sealed class EventRecord
    { public int day, camp; public float time, hour; public string stage, coach, meal; public int arrivals, npcBouts; }
    [Serializable] public sealed class Heat
    { public int day, index; public int[] athletes, lanes; public bool observedActive, completed; public string signals=""; }
    [Serializable] public sealed class MealReview
    {
        public string kind;
        public int served, eaten, cleared;
        public bool chefServing, chefClearing, completed;
        public bool[] eating = new bool[10], drinking = new bool[10];
    }
    [Serializable] public sealed class Day
    {
        public int day;
        public string status = "incomplete";
        public bool controlAtAssembly, raceRequested, alarmObserved;
        // Dzień 1 (właściciel 18.12): przyjazd autokaru zamiast pobudki — jazda, powitanie głosem, torby w domkach.
        public bool arrivalBus, arrivalGreeting, arrivalBags;
        public float dawnCabinIntensity, fireIntensity;
        public int dawnPathLights, eveningPathLights;
        public Vector3[] assemblyTargets = Array.Empty<Vector3>(), assemblyArrivals = Array.Empty<Vector3>();
        public int[] morningLegs=new int[10], nightLegs=new int[10];
        public bool tenInBed, fadeSeen, energyRestored, nextAlarm;
        public bool morning, board, campfire, nextMorningAtFive, nightObserved, seatedAtFire, wakeVoice, fireVoice;
        public int[] laps = new int[10], tasks = new int[10], sparrings = new int[10], meals = new int[10];
        public int actualBouts, tournamentBouts, expectedPages;
        public List<string> boardPages = new List<string>();
        public bool fireSpeechCompleted, coachShot, finalResultSeen, automaticResultExit;
        public List<int> reactionShots = new List<int>();
        public List<Heat> heats = new List<Heat>();
        public List<MealReview> mealService = new List<MealReview>();
        public BraxLigaTabela.Wpis[] results = Array.Empty<BraxLigaTabela.Wpis>();
    }
    [Serializable] public sealed class ActorView
    {
        public string id, measured;
        public Vector3 world, viewport, minViewport, maxViewport;
        public int points;
        public bool inFront, inViewport, nativeBody, bodyInViewport, geometryInViewport, visibleRenderer;
    }
    [Serializable] public sealed class CameraFrame
    {
        public string scenario, phase, file, status, obstacle;
        public int width, height, gameWidth, gameHeight;
        public float time, fieldOfView, nearClip, aspect, movement, rotation;
        public Vector3 position; public Quaternion orientation;
        public bool nearPlaneBlocked, gameViewMatchesRequestedSize;
        public Rect pixelRect;
        public ActorView envelope;
        public ActorView[] targets = Array.Empty<ActorView>();
    }
    [Serializable] public sealed class CameraCase
    { public string id, kind, status = "incomplete", detail; public int frames, acceptedInputs; public bool entered, exited, cameraRestored, hudCaptured; }
    [Serializable] public sealed class Quality
    { public string preset, platform; public int waitedFrames, mipLimit; public bool mobile, streaming; }
    [Serializable] public sealed class TextureInfo
    { public string product, material, property, asset, format; public int width, height, mipCount; public bool streaming, thumbnail, importerKnown, sRgbTexture; }
    [Serializable] public sealed class MenuModel
    {
        public string id, title, source, sourceSha256, thumbnail, geometryAndUvSha256, servedInstance;
        public int renderers, uniqueMeshes, vertices, materials, servedDay, servedAthlete = -1;
        public long stageTrianglesPerPrimitive, importedTrianglesPerUniqueMesh;
        public bool sourceBound, servedActive;
    }
    [Serializable] public sealed class ChefModel
    { public string source, sha256; public bool sourceBound, skinnedMesh, bodyMaps, headMaps, idleClip, walkClip; public int renderers, vertices; }
    [Serializable] sealed class MenuStage
    { public string status; public int files_inspected, hashes_matched; public MenuStageFile[] files; }
    [Serializable] sealed class MenuStageFile
    { public string name, status, sha256; public bool hash_match; public long triangles; }
    [Serializable] public sealed class Report
    {
        public int schema = 1, requestedDays, completedDays, frames, tournamentBouts;
        public string status = "incomplete", scope, commit, unity, scene, startedUtc, stoppedAt, failure;
        public bool editorCompiled, playModeTested, fullDayCompleted, fullCampCompleted;
        public bool apkBuilt, phoneTested, appearanceApproved, hudAppearanceApproved;
        public float simulationSeconds, wallSeconds, simulationStep = .05f;
        public string movieFailure="", movieMethod="";
        public string inputMethod = "Production input handlers; physical joystick navigation; no result injection";
        public string cameraMethod = "Production player.view; targetTexture only during explicit capture after normal LateUpdate";
        public string hudMethod = "ScreenCapture requests recorded separately; RenderTexture does not include or validate IMGUI";
        public string orientationLimit = "Camera aspects are exercised in Play Mode; requested render dimensions do not establish Game View/HUD dimensions. Actual Screen size and camera pixelRect are recorded for every frame; no portrait HUD or phone approval is inferred.";
        public string rawMenuInventory = "menu-stage-inventory.json";
        public string[] ids = (string[])BraxLigaTabela.Id.Clone();
        public int[] finalPlaces = Array.Empty<int>();
        public float[] idleBoneMotion = new float[10];
        public int[] fightRigSamples = new int[10], wakeRigSamples = new int[10];
        public List<string> sampledPlayerVenues = new List<string>(), sampledNpcVenues = new List<string>();
        public List<string> missingVenues = new List<string>();
        public long skinVertices;
        public int skinFrames;
        public bool allVenueSamples;
        public string skinMethod = "Real active skins in Editor. Sampled vertex extent and bone lengths only. Does not certify contact, frame rate or appearance.";
        public List<Check> checks = new List<Check>();
        public List<Day> days = new List<Day>();
        public List<EventRecord> events = new List<EventRecord>();
        public List<CameraCase> cameraCases = new List<CameraCase>();
        public List<CameraFrame> cameraFrames = new List<CameraFrame>();
        public List<Quality> quality = new List<Quality>();
        public List<TextureInfo> menuTextures = new List<TextureInfo>();
        public List<MenuModel> menuModels = new List<MenuModel>();
        public ChefModel chef;
        public List<string> hudCaptureRequests = new List<string>(), hudFiles = new List<string>();
        public List<Log> console = new List<Log>();
    }
    [Serializable] sealed class CameraOutput
    { public string status, commit, orientationLimit; public bool phoneTested, appearanceApproved, hudAppearanceApproved; public List<CameraCase> cases; public List<CameraFrame> frames; public List<string> hudFiles; }
    [Serializable] sealed class EventOutput
    { public string status, commit; public List<EventRecord> events; }
    sealed class Apparatus
    {
        public string id, kind;
        public BraxObozWahadlo bag;
        public BraxObozCwiczenie exercise;
        public BraxObozTrainingStation pads;
        public Vector3 approach;
    }

    static Report report;
    static BraxObozSceneInfo scene;
    static BraxGymPlayer player;
    static BraxObozLiga league;
    static BraxObozTrener coach;
    static BraxObozWalka fight;
    static BraxObozTablica board;
    static BraxObozPosilek meal;
    static MealReview activeMeal;
    static BraxObozPoraDnia clock;
    static DateTime deadline;
    static int initialCamp, lastCamp, lastDay, transitionDay, lastFrame = -1, readyFrame, qualityIndex = -1, qualityFrame;
    static float started, nextSample, nextSave, nextInput, nextFightCapture, transitionAt;
    static string lastStage = "", pendingFailure, mode = "day";
    static bool finishing, dayScopeDone;
    static readonly Quaternion[] idlePrevious = new Quaternion[10];
    static readonly bool[] idleSampled = new bool[10];
    static readonly List<Apparatus> apparatus = new List<Apparatus>();
    static int cameraIndex, cameraOrientation, cameraStep;
    static float cameraAt, cameraSampleAt, cameraExitAt;
    static int cameraHudFrame, pendingHudFrame, fightSamples;
    static string cameraHudFile, pendingHudFile, pendingHudPurpose;
    static bool observedFight;
    static CameraCase currentCameraCase;
    static Vector3 cameraPrevious;
    static Quaternion cameraPreviousRotation;
    static bool cameraHasPrevious;
    static BraxObozTrainingStation activeStation;
    static IBraxInterakcja activeInput;
    static Vector3 approachPoint;
    static float taskStarted, nextStep;
    static P activeTask;
    static Vector3 destination, lastNavigationPosition, assemblyPoint;
    static readonly NavMeshPath navigation = new NavMeshPath();
    static Vector3[] corners = Array.Empty<Vector3>();
    static int corner;
    static float repathAt, lastMovementAt, joystickReleaseAt, stampAt, stampLogAt;
    static bool navigating;
    static BraxObozMiejsceWalki activeVenue;
    static int venueEntryStep;
    static BraxGrafika.Tryb originalQuality;
    static readonly Dictionary<int, string> meshFingerprints = new Dictionary<int, string>();
    static readonly Dictionary<string, string[]> menuFingerprints = new Dictionary<string, string[]>();
    static bool menuVerified;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Camp day review requires an isolated batch Editor");
        string sha = Environment.GetEnvironmentVariable("GITHUB_SHA");
        if(string.IsNullOrEmpty(sha))sha=Argument("-campSourceSha","");
        if (sha.Length != 40 || sha.Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidOperationException("Camp review requires the exact CI source SHA");
        string scope = Argument("-campReviewScope", "day");
        // „nagranie”: ten sam autopilot dnia 1, ale zamiast zdjęć i filmów zapisuje ruch dla Blendera.
        bool nagranie = scope == "nagranie"; if (nagranie) scope = "day"; BraxObozNagranie.Ustaw(nagranie);
        if (scope != "day" && scope != "week") throw new InvalidOperationException("Unknown camp review scope: " + scope);
        Directory.CreateDirectory(Output);
        report = new Report { commit = sha, scope = scope, requestedDays = scope == "week" ? 7 : 1,
            unity = Application.unityVersion, scene = BraxObozActors.ScenePath,
            startedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), editorCompiled = true };
        if(!nagranie&&scope=="day"&&Argument("-campMovies","0")=="1")
            report.movieMethod="Production camera without IMGUI, original mixed sound, 30 fps";
        SessionState.SetString(Session + ".scope", scope);
        SessionState.SetString(Session + ".result", "incomplete");
        SessionState.SetString(Session + ".deadline", DateTime.UtcNow.AddMinutes(scope == "week" ? 180 : 120).ToString("o"));
        foreach (string key in PrefKeys)
        {
            SessionState.SetBool(Session + ".had." + key, PlayerPrefs.HasKey(key));
            SessionState.SetString(Session + ".pref." + key, PlayerPrefs.GetString(key, ""));
            PlayerPrefs.DeleteKey(key);
        }
        SessionState.SetBool(Session + ".had.graphics", PlayerPrefs.HasKey("braxhorn_grafika_b14"));
        SessionState.SetInt(Session + ".pref.graphics", PlayerPrefs.GetInt("braxhorn_grafika_b14", -1));
        PlayerPrefs.Save();
        // Fresh isolated session only. These caches are not progress fields.
        ResetCachedSave(typeof(BraxObozPlan)); ResetCachedSave(typeof(BraxStatystyki));
        SessionState.SetBool(Session, true);
        Subscribe(); Save();
        try
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            var bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(BraxObozCharacters.Generated);
            EditorSceneManager.SaveScene(bootstrap, BraxObozCharacters.Generated + "/DayReviewBootstrap.unity");
            BraxObozEnvironment.Prepare(); BraxObozActors.Assemble();
            EditorSceneManager.OpenScene(BraxObozActors.ScenePath, OpenSceneMode.Single);
            scene = Object.FindFirstObjectByType<BraxObozSceneInfo>();
            var validation = BraxObozValidation.Check(scene);
            File.WriteAllText(Path.Combine(Output, "scene-preflight.json"), JsonUtility.ToJson(validation, true));
            Require(validation.structuralPassed, "production-scene-bindings", string.Join("; ", validation.structuralErrors));
            Require(scene.GetComponent<BraxObozLiga>() != null, "league-director", "The ten-athlete production league is present");
            if (!string.IsNullOrEmpty(pendingFailure)) throw new InvalidOperationException(pendingFailure);
            // The job already bounds the import. Give Play Mode its own
            // budget starting here, even when character import takes an hour.
            deadline=DateTime.UtcNow.AddMinutes(scope=="week"||nagranie?180:120);
            SessionState.SetString(Session+".deadline",deadline.ToString("o"));
            Save(); scene = null; EditorApplication.EnterPlaymode();
        }
        catch (Exception ex) { Finish("failed", ex.ToString()); }
    }

    static void ResetCachedSave(Type type)
    {
        var cache = type.GetField("d", BindingFlags.NonPublic | BindingFlags.Static);
        if (cache == null) throw new InvalidOperationException("Missing isolated save cache: " + type.Name);
        cache.SetValue(null, null);
    }
    static string Argument(string name, string fallback)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++) if (args[i] == name) return args[i + 1];
        return fallback;
    }
    [InitializeOnLoadMethod] static void Resume()
    {
        if (!SessionState.GetBool(Session, false)) return;
        string path = Path.Combine(Output, "day-review.json");
        if (File.Exists(path)) report = JsonUtility.FromJson<Report>(File.ReadAllText(path));
        Subscribe();
    }
    static void Subscribe()
    {
        deadline = DateTime.Parse(SessionState.GetString(Session + ".deadline", DateTime.UtcNow.AddMinutes(120).ToString("o")), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= StateChanged; EditorApplication.playModeStateChanged += StateChanged;
        Application.logMessageReceived -= ConsoleLog; Application.logMessageReceived += ConsoleLog;
    }
    static void ConsoleLog(string message, string stack, LogType type)
    {
        if (report == null || type == LogType.Log) return;
        if (report.console.Count < 400) report.console.Add(new Log { level = type.ToString(), message = message, stack = stack, time = Time.time });
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) pendingFailure = message + "\n" + stack;
    }
    static void StateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && report != null && report.scope == "day" &&
            !string.IsNullOrEmpty(report.movieMethod) && SessionState.GetBool(Session, false))
        {
            try { BraxObozFilm.PrepareReviewAudio(); }
            catch (Exception ex) { report.movieFailure = ex.ToString(); Save(); }
        }
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Session, false))
        {
            if (!finishing && report != null && report.status == "incomplete")
            { report.failure = "Play Mode ended before the requested scenario completed"; report.status = "incomplete"; }
            RestoreAndExit();
        }
    }
    static void Tick()
    {
        if (finishing || report == null) return;
        try
        {
            if (DateTime.UtcNow > deadline) { Finish("incomplete", "Wall-clock budget exceeded at " + lastStage); return; }
            // Przy nagrywaniu ruchu pojedynczy błąd konsoli zostaje w raporcie, ale nie kasuje całego dnia.
            if (!string.IsNullOrEmpty(pendingFailure) && BraxObozNagranie.Wlaczone && EditorApplication.isPlaying) pendingFailure = null;
            if (!string.IsNullOrEmpty(pendingFailure)) { Finish("failed", pendingFailure); return; }
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount; report.frames++;
            if (!scene)
            {
                scene = Object.FindFirstObjectByType<BraxObozSceneInfo>();
                if (!scene) throw new InvalidOperationException("Production camp scene is missing in Play Mode");
                player = scene.player; league = scene.GetComponent<BraxObozLiga>(); fight = scene.GetComponent<BraxObozWalka>();
                coach = scene.GetComponentInChildren<BraxObozTrener>(true); board = scene.GetComponentInChildren<BraxObozTablica>(true);
                meal = scene.GetComponentInChildren<BraxObozPosilek>(true);
                if (!player || !league || !fight || !coach || !board || !meal) throw new InvalidOperationException("Required production day controller is missing");
                limbLength.Clear(); nextMeshTime = 0f;
                everyFrame = Argument("-campEveryFrame", "0") == "1";
                if (everyFrame) report.skinMethod += " Every observed Play Mode frame of wake and bouts.";
                var present = scene.GetComponentsInChildren<BraxObozMiejsceWalki>(false).Select(x => x.nazwa).ToArray();
                Require(RequiredVenues.All(v => present.Count(n => n == v) == 1),
                    "arena-inventory", "Exactly one active instance for each expected venue. Found " + string.Join(", ", present));
                initialCamp = lastCamp = BraxObozPlan.Oboz; lastDay = BraxObozPlan.Dzien;
                Require(lastDay == 1 && !BraxObozPlan.PoranekZakonczony, "fresh-isolated-day", "Day 1 starts before the morning, with no supplied results");
                started = Time.time; Time.captureDeltaTime = report.simulationStep; originalQuality = BraxGrafika.Aktualny;
                readyFrame = Time.frameCount; report.playModeTested = true;
                report.checks.Add(new Check { name = "day-scenario", detail = "Awaiting actual production events" });
                Save();
            }
            report.simulationSeconds = Time.time - started;
            if (!player.ready || !fight.brax || !fight.brax.Gotowy || !fight.nyxa || !fight.nyxa.Gotowa)
            {
                if (report.simulationSeconds > 120f) Finish("incomplete", "Production player/native fighter readiness did not finish in 120 simulated seconds");
                return;
            }
            clock = coach.GetComponent<BraxObozPoraDnia>();
            if (BraxObozNagranie.Wlaczone) BraxObozNagranie.Klatka(DirectorStage(), coach.UjecieFilmu, clock ? clock.Godzina : 0f);
            if(mode=="day"&&!string.IsNullOrEmpty(report.movieMethod)&&string.IsNullOrEmpty(report.movieFailure))
            {
                try
                {
                    string shot=BraxObozPlan.Oboz==initialCamp&&BraxObozPlan.Dzien==1?coach.UjecieFilmu:null;
                    BraxObozFilm.ReviewFrame(coach,Output,shot);
                }
                catch(Exception ex)
                {
                    // Continue to measure the day even if the movie cannot be supplied.
                    report.movieFailure=ex.ToString();
                    try{BraxObozFilm.AbortReview();}catch(Exception cleanup){report.movieFailure+="\n"+cleanup;}
                    Save();
                }
            }
            if (!menuVerified && !BraxObozNagranie.Wlaczone) { InventoryMenuTextures(); menuVerified = true; Save(); }
            if (Time.frameCount - readyFrame >= 4 && report.quality.Count == 0) RecordQuality("startup-after-four-frames", Time.frameCount - readyFrame);
            if (mode == "day" && league.enabled && !dayScopeDone && !BraxObozNagranie.Wlaczone)
                ObserveActiveModels();
            if (Time.time >= nextSample)
            { nextSample = Time.time + .25f; ObserveDay(); }
            if (Time.time >= nextSave) { nextSave = Time.time + 5f; Save(); }
            if (mode == "day") DriveDay();
            else if (mode == "quality") DriveQuality();
            else if (mode == "cameras") DriveCameras();
        }
        catch (Exception ex) { Finish("failed", ex.ToString()); }
    }

    static void BeginCameraFixture()
    {
        // Stop the camp at the observed alarm, before the next briefing.
        // Only the isolated camera fixture starts at the previous assembly
        // position. Its movement and results are outside the scored day.
        coach.enabled = false; league.ZatrzymajZajecia(); league.ZatrzymajWalkiDnia();
        BraxObozInstrukcja.Przerwij(player);
        if (BraxObozWyscig.Trwa || league.ScenaDnia || !player.body || !player.body.enabled)
            throw new InvalidOperationException("Director did not release control at the next alarm");
        StopNavigation(); player.TravelTo(assemblyPoint);
        mode = "quality"; qualityIndex = -1; qualityFrame = Time.frameCount;
        report.events.Add(new EventRecord { day = BraxObozPlan.Dzien, camp = BraxObozPlan.Oboz,
            time = Time.time, stage = "Isolated camera checks from saved assembly position. Day director suspended at 05:00" });
    }
    static Day CurrentDay()
    {
        if (BraxObozPlan.Oboz != initialCamp || BraxObozPlan.Dzien > report.requestedDays) return null;
        int day = BraxObozPlan.Dzien;
        var result = report.days.FirstOrDefault(d => d.day == day);
        if (result != null) return result;
        result = new Day { day = day };
        for (int h = 0; h < BraxObozHarmonogram.SerieBiegu; h++)
        {
            var roster = BraxObozPlan.SeriaBiegu(day, h);
            result.heats.Add(new Heat { day = day, index = h, athletes = roster.Select(x => x.uczestnik).ToArray(), lanes = roster.Select(x => x.pas).ToArray() });
        }
        report.days.Add(result); return result;
    }
    static readonly string[] RequiredVenues = { "RING 1", "RING 2", "OKTAGON", "ARENA 2 · HALA", "ARENA 3 · LEŚNA" };
    static readonly string[] MeasuredBones = { "LeftForeArm", "RightForeArm", "LeftHand", "RightHand",
        "LeftLeg", "RightLeg", "LeftFoot", "RightFoot" };
    static readonly Dictionary<Transform, float> limbLength = new Dictionary<Transform, float>();
    static readonly List<Vector3> vertices = new List<Vector3>();
    static Mesh sampleMesh;
    static bool everyFrame;
    static float nextMeshTime;
    static void ObserveActiveModels()
    {
        string stage = DirectorStage();
        if (stage == "SenPoranny" || stage == "Wstawanie" || stage == "Zasypianie")
        {
            // Projection alone also accepts actors entirely hidden under a non-colliding roof.
            var bed = Read<BraxObozLozko[]>(coach, "lozkaDnia")[BraxObozPlan.Liga.zawodnik];
            var cam = player.view;
            float radius = BraxObozKadrGeometria.NearPlaneRadius(cam.nearClipPlane,
                Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f), cam.aspect, .18f * K);
            if (!BraxObozKadrGeometria.InsideCabinHeight(cam.transform.position.y, bed.przejscie.position.y, radius, K))
                throw new InvalidOperationException("Cabin camera outside floor/truss clearance at " + stage +
                    " eye=" + cam.transform.position + " floor=" + bed.przejscie.position.y + " radius=" + radius);
        }
        // Sample route progression at every observed frame, independently of screenshots.
        if (stage == "DoZbiorki" || stage == "DoDomkow")
        {
            var day = CurrentDay();
            if (day != null && stage == "DoZbiorki" && day.assemblyTargets.Length == 0)
            {
                var targets = Read<Vector3[]>(league, "celeDnia");
                if (targets == null || targets.Length != 10 || targets.Distinct().Count() != 10)
                    throw new InvalidOperationException("Ten separate assembly destinations are required");
                day.assemblyTargets = (Vector3[])targets.Clone();
            }
            if (day != null)
            for (int i = 0; i < 10; i++)
            {
                int leg = league.OdcinekDnia(i);
                if (leg < 0 || leg >= 4) continue;
                if (stage == "DoZbiorki") day.morningLegs[i] |= 1 << leg;
                else day.nightLegs[i] |= 1 << leg;
            }
        }
        if (stage == "Odprawa")
        {
            var day = CurrentDay();
            if (day != null && day.assemblyArrivals.Length == 0)
            {
                if (day.assemblyTargets.Length != 10) throw new InvalidOperationException("Assembly path targets were not observed");
                var arrivals = new Vector3[10];
                for (int i = 0; i < arrivals.Length; i++)
                {
                    var actor = league.Aktor(i);
                    if (!actor) throw new InvalidOperationException("Missing athlete at assembly " + i);
                    arrivals[i] = actor.position;
                    var offset = arrivals[i] - day.assemblyTargets[i];
                    if (!(Vector3.ProjectOnPlane(offset, Vector3.up).magnitude < .12f * K && Mathf.Abs(offset.y) < .12f * K))
                        throw new InvalidOperationException("Wrong assembly position " + i + " offset=" + offset);
                }
                day.assemblyArrivals = arrivals;
            }
        }
        if (stage == "Zasypianie")
        {
            var day = CurrentDay();
            if (day != null && Read<float>(coach, "zaciemnienie") > .10f && !day.tenInBed)
            {
                var beds = Read<BraxObozLozko[]>(coach, "lozkaDnia");
                if (beds.Length != 10 || beds.Select(b => b.miejsce).Distinct().Count() != 10)
                    throw new InvalidOperationException("Ten separate beds are required");
                for (int i = 0; i < 10; i++)
                {
                    var bed = beds[i].miejsce;
                    var hip = league.RuchSceny(i).Kosc("Hips");
                    var head = league.RuchSceny(i).Kosc("Head");
                    if (!league.PrzyLozku(i) || !hip || !head || !bed || !bed.lie ||
                        !(Mathf.Abs(hip.position.y - bed.surfaceY) < .25f * K) ||
                        !(Mathf.Abs(head.position.y - hip.position.y) < .35f * K) ||
                        !(Vector3.ProjectOnPlane(hip.position - bed.transform.position, Vector3.up).magnitude < .23f * K))
                        throw new InvalidOperationException("Missing lying pose " + i);
                }
                day.tenInBed = true;
                day.fadeSeen = true;
            }
        }
        if (!everyFrame && Time.time < nextMeshTime) return;
        nextMeshTime = Time.time + .50f;
        if ((stage == "Wstawanie" || stage == "Zasypianie" || stage == "WstanieOdOgniska" || stage == "Siadanie") && league.ScenaDnia)
        {
            for (int i = 0; i < 10; i++)
            {
                CheckSkin(i, league.ModelZawodnika(i), stage, false);
                if (stage == "Wstawanie") report.wakeRigSamples[i]++;
            }
        }
        if (fight.Aktywna && fight.MiejsceTeraz)
            CheckBout(fight.MiejsceTeraz, BraxObozPlan.Liga.zawodnik, BraxObozPlan.Liga.partner, report.sampledPlayerVenues);
        foreach (var bout in league.BiezaceWalki)
            if (bout.Stan == BraxObozLiga.StanWalki.Walka && bout.Miejsce)
                CheckBout(bout.Miejsce, bout.ZawodnikA, bout.ZawodnikB, report.sampledNpcVenues);
    }
    static void CheckBout(BraxObozMiejsceWalki venue, int a, int b, List<string> seen)
    {
        if (a == b) throw new InvalidOperationException("Duplicate fighter at " + venue.nazwa);
        CheckSkin(a, league.ModelZawodnika(a), venue.nazwa, true);
        CheckSkin(b, league.ModelZawodnika(b), venue.nazwa, true);
        report.fightRigSamples[a]++; report.fightRigSamples[b]++;
        if (!seen.Contains(venue.nazwa)) seen.Add(venue.nazwa);
    }
    static void CheckSkin(int i, Transform model, string where, bool bout)
    {
        string source = where + " / " + BraxLigaTabela.Id[i] + " / frame " + Time.frameCount;
        if (!model || !model.gameObject.activeInHierarchy || !model.parent)
            throw new InvalidOperationException("Missing active model " + source);
        var axes = model.parent.lossyScale;
        if (bout && !((axes - Vector3.one * K).sqrMagnitude < .0001f))
            throw new InvalidOperationException("Invalid arena scale " + axes + " " + source);
        var nodes = model.GetComponentsInChildren<Transform>(true);
        foreach (string name in MeasuredBones)
        {
            Transform bone = nodes.FirstOrDefault(x => x.name == "mixamorig" + name);
            if (!bone || !bone.parent) throw new InvalidOperationException("Missing joint " + name + " " + source);
            float length = Vector3.Distance(bone.position, bone.parent.position) / K;
            if (!(length > .015f && length < 1f)) throw new InvalidOperationException("Invalid segment " + name + " " + source);
            if (!limbLength.TryGetValue(bone, out float reference)) limbLength[bone] = length;
            else if (Mathf.Abs(length - reference) > Mathf.Max(.01f, reference * .05f))
                throw new InvalidOperationException($"Segment length {name} {reference:F4} -> {length:F4} {source}");
        }
        if (!sampleMesh) sampleMesh = new Mesh { name = "Camp skin test", hideFlags = HideFlags.HideAndDontSave };
        int vertexCount = 0;
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(false))
        {
            if (!skin.enabled || skin.forceRenderingOff || !skin.sharedMesh) continue;
            sampleMesh.Clear(false);
            skin.BakeMesh(sampleMesh, false);
            sampleMesh.GetVertices(vertices);
            if (vertices.Count != skin.sharedMesh.vertexCount || vertices.Count == 0)
                throw new InvalidOperationException("Incomplete mesh " + skin.name + " " + source);
            var world = skin.transform.localToWorldMatrix;
            for (int j = 0; j < vertices.Count; j++)
            {
                var offset = world.MultiplyPoint3x4(vertices[j]) - model.parent.position;
                if (!(offset.sqrMagnitude <= 16f * K * K))
                    throw new InvalidOperationException($"Non-finite or outlying vertex {skin.name} #{j} {source}");
            }
            vertexCount += vertices.Count;
        }
        if (vertexCount == 0) throw new InvalidOperationException("No rendered fighter meshes " + source);
        report.skinVertices += vertexCount;
        report.skinFrames++;
    }
    static void ValidateArenaCoverage()
    {
        report.missingVenues = RequiredVenues.Except(report.sampledPlayerVenues.Concat(report.sampledNpcVenues)).ToList();
        report.allVenueSamples = report.missingVenues.Count == 0;
        Require(report.wakeRigSamples.All(x => x > 0) && report.fightRigSamples.All(x => x > 0),
            "ten-actual-rigs", "All ten sampled during wake-up and a bout");
        Require(report.allVenueSamples, "five-venues", "Missing actual bout samples: " + string.Join(", ", report.missingVenues));
    }

    static string DirectorStage() => Read<object>(coach, "scenaDnia").ToString();
    static int CountLitPaths()
    {
        return scene.GetComponentsInChildren<BraxObozLocalLight>(false).Count(g =>
            g.zmierzch && g.isActiveAndEnabled && g.source && g.source.isActiveAndEnabled &&
            g.source.intensity > .001f && g.source.range > 0f);
    }
    static void ObserveDay()
    {
        if (!clock || !league.enabled) return;
        string stage = DirectorStage();
        string stamp = BraxObozPlan.Oboz + "/" + BraxObozPlan.Dzien + " " + stage + " " + BraxObozPlan.EtapDnia;
        if (stamp != lastStage)
        {
            lastStage = stamp; stampAt = stampLogAt = Time.time;
            report.events.Add(new EventRecord { day = BraxObozPlan.Dzien, camp = BraxObozPlan.Oboz, time = Time.time,
                hour = clock.Godzina, stage = stage + " · " + BraxObozPlan.EtapDnia,
                coach = coach.rozmowy ? coach.rozmowy.Napis : "", arrivals = league.OsobNaMiejscu,
                npcBouts = league.BiezaceWalki.Count, meal = meal.PosilekDniaTrwa ? meal.obsluga.Status : "" });
            if (report.events.Count < 180) Capture("day-" + BraxObozPlan.Dzien, stage, 1280, 720, DayTargets(stage));
            Save();
        }
        else if (mode == "day" && Time.time - stampLogAt > 300f)
        {
            // Bez tego próba potrafiła stać trzy godziny w jednym etapie i nic nie mówiła.
            stampLogAt = Time.time;
            Debug.Log("OBOZ_PROBA etap=" + stamp + " od=" + (Time.time - stampAt).ToString("F0", CultureInfo.InvariantCulture) + " s gracz=" + player.transform.position.ToString("F1") +
                " trener=" + coach.transform.position.ToString("F1") + " zadanie=" + (activeInput != null ? activeTask.ToString() : "-") + " idzie=" + navigating + " siedzi=" + (bool)player.seat);
            if (Time.time - stampAt > 5400f) { Finish("failed", "Brak postępu przez 90 minut gry: " + stamp); return; }
        }
        var d = CurrentDay();
        if (d == null || dayScopeDone) return;
        ObserveServedMenu();
        if(stage=="SenPoranny")
        {
            var alarm=Read<AudioSource>(coach,"budzik");
            d.alarmObserved|=alarm&&alarm.isPlaying;
            var lamp=Read<Light>(coach,"lampaDomku");
            if(lamp&&lamp.isActiveAndEnabled&&lamp.range>0f)
                d.dawnCabinIntensity=Mathf.Max(d.dawnCabinIntensity,lamp.intensity);
        }
        if(stage=="Przyjazd")d.arrivalBus=true;
        if(stage=="Powitanie"&&league.ScenaDnia)d.arrivalGreeting|=BraxObozGlosy.MowiKtos;
        if(stage=="WDomkuPoPrzyjezdzie")d.arrivalBags=true;
        if(stage=="Odprawa"&&league.OsobNaMiejscu==10&&league.ScenaDnia&&
            player.BlokadaObozu&&player.body&&!player.body.enabled)
        {
            assemblyPoint=player.transform.position;
            d.controlAtAssembly=true;
        }
        d.morning |= BraxObozPlan.PoranekZakonczony; d.board |= BraxObozPlan.TablicaPrzyjeta; d.campfire |= BraxObozPlan.OgniskoZakonczone;
        if(stage=="DoZbiorki"&&d.dawnPathLights==0&&clock.Godzina<6f)d.dawnPathLights=CountLitPaths();
        if((stage=="DoOgniska"||stage=="Ognisko")&&clock.Godzina>=20.5f)
        {
            if(d.eveningPathLights==0)d.eveningPathLights=CountLitPaths();
            var fire=Read<BraxChampionsOgniskoMigotanie>(clock,"blaskOgniska");
            var glow=fire?fire.GetComponent<Light>():null;
            if(glow&&glow.isActiveAndEnabled&&glow.range>0f)
                d.fireIntensity=Mathf.Max(d.fireIntensity,glow.intensity);
        }
        d.nightObserved |= stage == "Ognisko" && clock.Godzina >= 20.5f;
        if (!d.seatedAtFire && stage == "Ognisko") d.seatedAtFire = TenActorsOnFireSeats();
        d.automaticResultExit |= d.finalResultSeen && !fight.Aktywna && !fight.WynikNaEkranie;
        if (coach.rozmowy)
        {
            // Match the source actually playing to the authored text/clip bank.
            // NagraniaDostepne is a separate briefing inventory and is initially
            // false during the first wake-up; it is not evidence of playback.
            d.wakeVoice |= (stage == "SenPoranny" || stage == "Wstawanie" || stage == "DoZbiorki") &&
                (coach.rozmowy.Trwa || BraxObozGlosy.MowiKtos);
            d.fireVoice |= stage == "Ognisko" && coach.rozmowy.PodsumowanieDniaTrwa &&
                CoachVoicePlaying(BraxObozRozmowy.MowaWieczorna[d.day - 1], BraxObozRozmowy.GlosOgniska);
        }
        ObserveEvening(d, stage);
        for (int i = 0; i < 10; i++)
        {
            d.laps[i] = BraxObozPlan.Liga.UkonczylProbe(i, P.Petla, d.day) ? 1 : d.laps[i];
            d.tasks[i] = Math.Max(d.tasks[i], BraxObozPlan.ZadaniaWykonane(i));
            d.sparrings[i] = Math.Max(d.sparrings[i], BraxObozPlan.Liga.SparingiDzis(i, d.day));
            foreach (BraxObozPlan.Posilek p in Enum.GetValues(typeof(BraxObozPlan.Posilek))) if (BraxObozPlan.PosilekZjedzony(i, p)) d.meals[i] |= 1 << (int)p;
            var motion = league.RuchSceny(i) ?? league.RuchZawodnika(i);
            if (stage == "Odprawa" && motion != null && motion.Akcja == "CAMP_REST")
            {
                var hand = motion.Kosc("mixamorigLeftHand");
                if (hand) { if (idleSampled[i]) report.idleBoneMotion[i] = Mathf.Max(report.idleBoneMotion[i], Quaternion.Angle(idlePrevious[i], hand.localRotation)); idlePrevious[i] = hand.localRotation; idleSampled[i] = true; }
            }
        }
        if (BraxObozWyscig.Trwa)
        {
            int h = Read<int>(coach, "seriaBiegu");
            var heat = d.heats.FirstOrDefault(x => x.index == h);
            var race=Read<BraxObozWyscig>(coach,"torDnia");
            if (heat != null && race && race.SeriaPlanu &&
                race.LiczbaRozgrzewajacych==BraxLigaTabela.Limit-heat.athletes.Length&&
                race.LiczbaCwiczyCien==BraxObozHarmonogram.SeriaBiegu(d.day,(h+2)%3).Length)
            {
                if(race.Sygnal>=0)
                {
                    if(race.NaLinii!=heat.athletes.Length)throw new InvalidOperationException("Start before all lanes are ready");
                    string cue=race.Sygnal.ToString();
                    if(!heat.signals.EndsWith(cue,StringComparison.Ordinal))heat.signals+=cue;
                }
                heat.observedActive=true;
                if(h==0&&d.controlAtAssembly)d.raceRequested=true;
            }
        }
        foreach (var heat in d.heats) heat.completed = heat.athletes.All(i => d.laps[i] == 1);
        d.results = BraxObozPlan.Liga.historia.Where(w => w.dzien == d.day).ToArray();
        d.actualBouts = d.results.Count(w => w.proba == P.Sparing && !w.symulacja);
        d.tournamentBouts = BraxObozPlan.Liga.terminarzTurnieju.Count(m => m.dzien == d.day && m.rozegrany && !m.symulacja);
        report.tournamentBouts = Math.Max(report.tournamentBouts, BraxObozPlan.Liga.terminarzTurnieju.Count(m => m.rozegrany && !m.symulacja));
        if (BraxObozPlan.Liga.TurniejZakonczony) report.finalPlaces = (int[])BraxObozPlan.Liga.miejscaTurnieju.Clone();
        if (d.results.Any(w => w.symulacja)) throw new InvalidOperationException("A simulated result appeared in the actual day review");
        if (!fight.Aktywna) observedFight = false;
        if (fight.Aktywna && !observedFight)
        { observedFight = true; fightSamples = 0; nextFightCapture = Time.time + 3f; }
        if (fight.Aktywna && !fight.WynikNaEkranie && fightSamples < 2 && Time.time >= nextFightCapture)
        {
            nextFightCapture = Time.time + 18f; fightSamples++;
            var frame = Capture("actual-player-bout-day-" + d.day, "fight", 1280, 720, new[] { league.ModelZawodnika(BraxObozPlan.Liga.zawodnik), league.ModelZawodnika(BraxObozPlan.Liga.partner) });
            Require(frame.targets.Length == 2 && frame.targets.All(t => t.nativeBody && t.visibleRenderer && t.bodyInViewport),
                "actual-fight-camera-day-" + d.day, "Both actual fighters have visible renderers and head, both hands and both feet inside the production viewport");
            Require(!frame.nearPlaneBlocked, "actual-fight-camera-clearance-day-" + d.day, "All physical layers including 29 checked; only athlete bodies excluded: " + frame.obstacle);
            RequestHud("fight-day-" + d.day);
        }
    }
    static bool CoachVoicePlaying(string text, string profile = "TRENER")
    {
        var source = Read<AudioSource>(coach.rozmowy, "grajace");
        if (!source || !source.isPlaying || !source.clip || !coach.rozmowy.MowiTrener) return false;
        foreach (var bank in scene.GetComponentsInChildren<BraxObozGlosy>(true))
        foreach (var person in bank.postacie ?? Array.Empty<BraxObozGlosy.Postac>())
        {
            if (person == null || person.kto != profile || person.teksty == null || person.klipy == null) continue;
            for (int i = 0; i < Math.Min(person.teksty.Length, person.klipy.Length); i++)
                if ((person.teksty[i] ?? "").Trim() == text && person.klipy[i] == source.clip) return true;
        }
        return false;
    }
    static void ObserveEvening(Day d, string stage)
    {
        if (stage == "PokazWynikow" && !BraxObozPlan.WerdyktyCzekaja)
        {
            if (!BraxObozPlan.TablicaCzeka || !board.PokazDnia || BraxObozTablica.Otwarta || !player.ProwadzonyPrzezLige)
                throw new InvalidOperationException("Automatic results require the completed day and the physical board");
            int page = board.PlanszaDnia;
            if (page < d.boardPages.Count || Read<float>(coach, "czasPlanszy") < .35f) return;
            var t = BraxObozPlan.Liga;
            var categories = BraxObozWidokTablicy.KategorieDnia(t, d.day);
            d.expectedPages = categories.Length + 1;
            if (page != d.boardPages.Count || page >= d.expectedPages || board.LiczbaPlanszDnia != d.expectedPages)
                throw new InvalidOperationException("Skipped or unexpected daily results page " + page);
            var expected = page == 0 ? BraxObozWidokTablicy.Generalna(t, d.day) :
                BraxObozWidokTablicy.Czytaj(t, categories[page - 1], d.day, 0, true);
            for (int row = 0; row < 10; row++)
            for (int col = 0; col < expected.kolumny; col++)
            {
                var cell = board.pola[row * 5 + col];
                if (!cell || !cell.gameObject.activeInHierarchy || cell.text != expected.pola[row, col])
                    throw new InvalidOperationException("Physical board differs from the journal at page " + page + ", row " + row + ", column " + col);
            }
            var size = board.RozmiarEkranu;
            bool visible = Mathf.Abs(size.x / size.y - 16f / 9f) < .001f &&
                Vector3.Dot(player.view.transform.forward, board.transform.forward) > 0f;
            for (int i = 0; i < 4; i++)
            {
                var corner = board.SrodekEkranu + board.transform.right * ((i & 1) == 0 ? -.5f : .5f) * size.x +
                    board.transform.up * ((i & 2) == 0 ? -.5f : .5f) * size.y;
                visible &= InViewport(player.view.WorldToViewportPoint(corner), player.view.nearClipPlane);
            }
            string key = "results-day-" + d.day + "-page-" + page;
            var shot = Capture(key, expected.zasob, 1280, 720, new[] { board.ekran.transform });
            Require(visible && shot.targets.Length == 1 && shot.targets[0].visibleRenderer && !shot.nearPlaneBlocked,
                key, "All four corners of the 16:9 screen and all journal rows checked. Obstacle " + shot.obstacle);
            if (page == 0) RequestHud(key);
            d.boardPages.Add(expected.zasob);
        }
        if (stage == "Ognisko")
        {
            if (!d.board || d.mealService.Count != 3 || !d.mealService[2].completed || !BraxObozPlan.OgniskoCzeka)
                throw new InvalidOperationException("Campfire must follow the results and full dinner service");
            if (!coach.rozmowy.PodsumowanieDniaTrwa || Read<float>(coach, "czasUjecia") < .55f) return;
            int who = Read<int>(coach, "bohaterUjecia");
            if (who == -1 && !d.coachShot && coach.rozmowy.MowiTrener)
            {
                var head = Read<Transform>(coach, "glowaTrenera");
                ObservePortrait(d, coach.klipy.transform, head ? head.position : coach.transform.position + Vector3.up * (1.65f * K), "coach");
                d.coachShot = true;
            }
            else if (who >= 0 && !d.reactionShots.Contains(who) && (coach.rozmowy.Adresat == who || coach.rozmowy.MowiZawodnik == who))
            {
                var head = league.RuchSceny(who).Kosc("Head");
                if (!head) throw new InvalidOperationException("Missing reaction head " + who);
                ObservePortrait(d, league.ModelZawodnika(who), head.position, BraxLigaTabela.Id[who]);
                d.reactionShots.Add(who);
            }
        }
        if (stage == "WstanieOdOgniska")
            d.fireSpeechCompleted |= d.campfire && !coach.rozmowy.PodsumowanieDniaTrwa && coach.rozmowy.PodsumowanyDzien == d.day;
    }
    static void ObservePortrait(Day d, Transform actor, Vector3 head, string name)
    {
        string id = "campfire-day-" + d.day + "-" + name;
        var shot = Capture(id, "speech", 1280, 720, new[] { actor });
        Require(shot.targets.Length == 1 && shot.targets[0].visibleRenderer && !shot.nearPlaneBlocked &&
            InViewport(player.view.WorldToViewportPoint(head), player.view.nearClipPlane),
            id, "Campfire speaker or listener head in frame. Obstacle " + shot.obstacle);
    }
    static bool TenActorsOnFireSeats()
    {
        var seats = scene.GetComponentsInChildren<BraxObozMiejsceOgniska>(true);
        if (seats.Length != 10) return false;
        for (int i = 0; i < 10; i++)
        {
            var motion = league.RuchSceny(i); var seat = seats.SingleOrDefault(s => s.numer == i);
            var hips = motion?.Kosc("mixamorigHips");
            if (!seat || !seat.miejsce || !seat.wyjscie || !hips || !motion.MaNocleg) return false;
            var offset = hips.position - seat.miejsce.transform.position;
            // The seated IK places hips directly over the measured mesh,
            // .11–.22 m above it. A standing actor at the exit must not pass.
            if (Vector3.ProjectOnPlane(offset, Vector3.up).magnitude > .055f * K ||
                offset.y < .085f * K || offset.y > .245f * K) return false;
            var feet = motion.Model.GetComponentInParent<BraxObozIdleFootContact>();
            for (int side = 0; side < 2; side++)
            {
                var ankle = motion.Kosc(side == 0 ? "LeftFoot" : "RightFoot");
                var toe = motion.Kosc(side == 0 ? "LeftToeBase" : "RightToeBase");
                if (!ankle || !toe) return false;
                var forward = seat.miejsce.transform.forward;
                if (Vector3.Dot(ankle.position - seat.transform.position, forward) < .17f * K ||
                    Vector3.Dot(toe.position - ankle.position, forward) <= 0f) return false;
                // A few rigs also expose the lowest weighted sole vertex.
                // Do not report a bone measurement as mesh contact.
                Vector3 sole = Vector3.zero;
                bool measured = feet && feet.visual == motion.Model && feet.TryGetSolePosition(side == 0, out sole);
                var at = measured ? sole : toe.position;
                if (!Physics.Raycast(at + Vector3.up * (.32f * K), Vector3.down, out var floor,
                    .65f * K, ~((1 << 8) | (1 << 29)), QueryTriggerInteraction.Ignore) || floor.normal.y < .82f) return false;
                float height = (at.y - floor.point.y) / K;
                if (height < -.035f || height > (measured ? .045f : .16f)) return false;
            }
        }
        return true;
    }

    static void DriveDay()
    {
        if (BraxObozPlan.Dzien != lastDay || BraxObozPlan.Oboz != lastCamp)
        {
            transitionDay = lastDay; transitionAt = Time.time; lastDay = BraxObozPlan.Dzien; lastCamp = BraxObozPlan.Oboz;
            activeInput = null; activeStation = null; activeVenue = null; venueEntryStep = 0; StopNavigation();
        }
        if (transitionDay > 0)
        {
            var nextAlarm = Read<AudioSource>(coach,"budzik");
            if (clock && Mathf.Abs(clock.Godzina-5f)<.05f && !BraxObozPlan.PoranekZakonczony &&
                DirectorStage()=="SenPoranny" && nextAlarm && nextAlarm.isPlaying)
            {
                var d = report.days.Single(x => x.day == transitionDay);
                d.energyRestored = Mathf.Abs(BraxStatystyki.Energia - BraxStatystyki.EnergiaMax) < .01f;
                d.nextAlarm = true;
                d.nextMorningAtFive = true; ValidateDay(d);
                report.completedDays = report.days.Count(x => x.status == "pass");
                report.fullDayCompleted = report.completedDays >= 1;
                if (report.completedDays == 7) ValidateArenaCoverage();
                report.fullCampCompleted = report.requestedDays == 7 && report.completedDays == 7 && report.allVenueSamples;
                Capture("next-morning", "05-00-after-day-" + transitionDay, 1280, 720, DayTargets("SenPoranny"));
                if (transitionDay == report.requestedDays)
                {
                    dayScopeDone = true;
                    if (BraxObozNagranie.Wlaczone) { Finish("pass", "Nagrany cały dzień 1 do 05:00 dnia 2"); return; }
                    Mark("day-scenario", "pass", "Completed requested days through actual sleep and next 05:00");
                    BeginCameraFixture();
                }
                transitionDay = 0; Save(); return;
            }
            if (Time.time - transitionAt > 30f) Finish("failed", "Day changed without presenting the next 05:00 morning");
            return;
        }
        // Dzień 1 po filmie przyjazdu: gracz sam wychodzi z domku i idzie do trenera (odprawa rusza z 6,5 m).
        if (coach.CzekaNaGraczaPrzyZbiorce)
        {
            var odTrenera = Vector3.ProjectOnPlane(player.transform.position - coach.transform.position, Vector3.up);
            if (odTrenera.magnitude > 5.5f * K) MoveTo(coach.transform.position + odTrenera.normalized * (4.8f * K), .5f * K); else StopNavigation();
            return;
        }
        if (dayScopeDone || !BraxObozPlan.PoranekZakonczony) { StopNavigation(); return; }
        if(coach.CzekaNaStart)
        {
            StopNavigation();
            Finish("failed","Automatic heat did not start or a runner failed to finish");
            return;
        }
        // All ten diners, including the selected athlete, must finish without
        // a menu, button press or any help from the review driver.
        if (meal.PosilekDniaTrwa || activeMeal != null) { StopNavigation(); ObserveMeal(); return; }
        if (BraxObozInstrukcja.Trwa) { StopNavigation(); Object.FindFirstObjectByType<BraxObozInstrukcja>()?.Zaczynam(); return; }
        if (BraxObozWyscig.Trwa)
        {
            StopNavigation();
            if (Time.time >= nextInput)
            {
                nextInput = Time.time + .18f;
                foreach (var race in scene.GetComponentsInChildren<BraxObozWyscig>(true)) if (!race.sprint && BraxObozWyscig.TorZajety(race))
                {
                    var attempt = Read<BraxObozProbaBiegowa>(race, "proba");
                    if (attempt != null && attempt.MaGracza && attempt.Czas >= 0) race.Impuls(attempt.NastepnaStrona);
                }
            }
            return;
        }
        if (fight.Aktywna)
        {
            StopNavigation();
            if (fight.WynikNaEkranie)
            {
                string resultKey = "result-day-" + BraxObozPlan.Dzien + "-" + Read<int>(fight, "numerSparingu") + "-" + Read<int>(fight, "przeciwnik");
                var table = BraxObozPlan.Liga;
                bool last = BraxObozPlan.DzienTurniejowy ? table.rozegrane == table.LimitDnia(BraxObozPlan.Dzien) :
                    BraxObozPlan.SparingiDzis == BraxObozPlan.WymaganeSparingi;
                if (last != coach.OstatniWynikDnia) throw new InvalidOperationException("Automatic exit does not match the journal for " + resultKey);
                if (last)
                {
                    var day = CurrentDay();
                    if (!day.finalResultSeen) RequestHud(resultKey);
                    day.finalResultSeen = true; activeVenue = null; venueEntryStep = 0;
                    return; // The director must release the ring without a click.
                }
                if (!HoldForHud(resultKey)) return;
                fight.Zakoncz(); activeVenue = null; venueEntryStep = 0; return;
            }
            if (Time.time >= nextInput) { nextInput = Time.time + .45f; fight.Nacisniety((attackIndex++ % 3) == 0 ? BraxObozPrzyciski.K1 : BraxObozPrzyciski.P1); }
            return;
        }
        if (activeInput != null && Time.time - taskStarted > 300f)
            throw new InvalidOperationException("No completed attempt after 300 simulation seconds at " + activeTask + " on day " + lastDay);
        if (BraxObozBieznia.Trwa)
        { StopNavigation(); BraxObozBieznia.KrokKontroli(ref nextStep); return; }
        if (BraxObozCwiczenie.Trwa)
        { StopNavigation(); BraxObozCwiczenie.KrokKontroli(); return; }
        if (BraxObozWahadlo.Trwa)
        {
            StopNavigation();
            var bag = BraxObozWahadlo.Wybrana;
            if (bag.Rozbujanie < bag.ProgRozbujania) bag.Uderz();
            else if (bag.KierunekUniku != 0) bag.Unik(bag.KierunekUniku);
            return;
        }
        if (BraxMinigra.TarczeTrwaja)
        { StopNavigation(); BraxMinigra.CiosKontroli(); return; }
        if (BraxMinigra.Dobiera)
        {
            StopNavigation();
            if (!activeStation) throw new InvalidOperationException("Weight choice has no requested station");
            var choice = Enumerable.Range(0, BraxObozObciazenie.Opcje(BraxObozTrainingStation.Program(activeStation.label).ruch))
                .FirstOrDefault(i => activeStation.Dostepna(activeStation.Opcja(i)) && BraxStatystyki.MaEnergie(activeStation.Opcja(i).Koszt));
            BraxMinigra.Przerwij(); activeStation.Potwierdz(choice); return;
        }
        if (BraxMinigra.SeriaTrwa)
        {
            StopNavigation(); var mini = Object.FindFirstObjectByType<BraxMinigra>();
            if (!Read<bool>(mini, "fazaRuszyla")) mini.RuchSerii(Read<bool>(mini, "drugaFaza"));
            return;
        }
        if (league.ScenaDnia || league.ZbiorkaTrwa || player.seat) { StopNavigation(); return; }
        if (BraxObozPlan.DzienUkonczony || BraxObozPlan.WerdyktyCzekaja || board.PokazDnia) { StopNavigation(); return; }
        if (!BraxObozPlan.WszyscyPoBiegu || !BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Sniadanie)) { StopNavigation(); return; }
        if (BraxObozPlan.DzienTurniejowy || BraxObozPlan.MoznaSparowac)
        {
            var venues = scene.GetComponentsInChildren<BraxObozMiejsceWalki>(true).Where(m => m.turniejowa == BraxObozPlan.DzienTurniejowy && !league.MiejsceZajetePrzezNpc(m) && league.KolejGracza(m)).ToArray();
            if (venues.Length == 0) { activeVenue = null; venueEntryStep = 0; StopNavigation(); return; }
            if (!activeVenue || !venues.Contains(activeVenue))
            {
                activeVenue = venues.OrderBy(m => (m.transform.position - player.transform.position).sqrMagnitude).First();
                venueEntryStep = 0; StopNavigation();
            }
            var venue = activeVenue;
            if (!string.IsNullOrEmpty(venue.Kontekst(player.transform.position)))
            { StopNavigation(); venue.Wykonaj(player.transform.position); return; }
            // Keep the entry phase: returning to 'przed' on every frame would
            // otherwise send the real joystick back across the rope gate.
            var target = venueEntryStep == 0 && venue.wejscie && venue.wejscie.przed ? venue.wejscie.przed.position :
                venueEntryStep <= 1 && venue.wejscie && venue.wejscie.za ? venue.wejscie.za.position : venue.transform.position;
            if (MoveTo(target, .55f)) { venueEntryStep++; StopNavigation(); }
            return;
        }
        int who = BraxObozPlan.Liga.zawodnik;
        var tasks = BraxObozPlan.Zadania(who);
        foreach (P task in tasks)
        {
            if (task == P.Petla || BraxObozPlan.Liga.UkonczylProbe(who, task, BraxObozPlan.Dzien) || !BraxObozPlan.MoznaWykonacProbe(who, task)) continue;
            if (activeInput == null || activeTask != task)
            {
                activeTask = task; taskStarted = Time.time;
                activeInput = FindInput(task, out approachPoint);
                activeStation = activeInput as BraxObozTrainingStation;
                StopNavigation();
            }
            if (MoveTo(approachPoint, .65f) && !string.IsNullOrEmpty(activeInput.Kontekst(player.transform.position)))
                activeInput.Wykonaj(player.transform.position);
            return;
        }
        activeInput = null; activeStation = null;
        // Leaving the test player at a shared bike/bench reserves it forever.
        // Walk back toward this morning's observed assembly point until the
        // remaining athletes finish or the director takes control.
        bool afterLunch = BraxObozPlan.WszyscyPoPosilku(BraxObozPlan.Posilek.Obiad);
        bool waiting = afterLunch ? !BraxObozPlan.WszyscyZadaniaWykonane : !BraxObozPlan.WszyscyPoPierwszychZadaniach;
        if (waiting && CurrentDay()?.controlAtAssembly == true) MoveTo(assemblyPoint, .9f * K);
        else StopNavigation();
    }
    static int attackIndex;
    static Vector3 PadApproach(BraxObozTarcze pads)
    {
        var spot = (pads.maty ?? Array.Empty<Transform>()).Where(m => m && m.gameObject.activeInHierarchy)
            .Select(m => m.Find("Zawodnik")).Where(t => t)
            .OrderBy(t => (t.position - player.transform.position).sqrMagnitude).FirstOrDefault();
        if (!spot) throw new InvalidOperationException("No active pad mat with a player spot");
        return spot.position;
    }
    static IBraxInterakcja FindInput(P task, out Vector3 approach)
    {
        if (task == P.Bieznia)
        {
            var belt = scene.GetComponentsInChildren<BraxObozBieznia>().FirstOrDefault(b => b.isActiveAndEnabled);
            if (!belt) throw new InvalidOperationException("No active treadmill");
            approach = belt.PodejscieDoProby;
            return belt;
        }
        if (task == P.Uniki)
        {
            var bag = scene.GetComponentsInChildren<BraxObozWahadlo>()
                .Where(b => b.isActiveAndEnabled && b.tryb == BraxObozWahadlo.Tryb.Uniki)
                .OrderBy(b => (b.transform.position - player.transform.position).sqrMagnitude).FirstOrDefault();
            if (!bag) throw new InvalidOperationException("No active dodge bag");
            approach = new Vector3(bag.transform.position.x - K, player.transform.position.y, bag.transform.position.z);
            return bag;
        }
        if (task == P.Lina || task == P.Skakanka || task == P.Drazek)
        {
            var kind = task == P.Lina ? BraxObozCwiczenie.Rodzaj.Lina :
                task == P.Skakanka ? BraxObozCwiczenie.Rodzaj.Skakanka : BraxObozCwiczenie.Rodzaj.Drazek;
            var e = scene.GetComponentsInChildren<BraxObozCwiczenie>()
                .Where(c => c.isActiveAndEnabled && c.rodzaj == kind)
                .OrderBy(c => (c.podejscie - player.transform.position).sqrMagnitude).FirstOrDefault();
            if (!e) throw new InvalidOperationException("No active exercise for " + task);
            approach = e.podejscie;
            return e;
        }
        var station = scene.GetComponentsInChildren<BraxObozTrainingStation>()
            .Where(s => s.isActiveAndEnabled && TaskFor(s) == task)
            .OrderBy(s => (s.transform.position - player.transform.position).sqrMagnitude).FirstOrDefault();
        if (!station) throw new InvalidOperationException("No real station for " + task);
        var at = station.maPunktSprzetu ? station.punktSprzetu : station.transform.position;
        approach = station.tarcze ? PadApproach(station.tarcze) : at - station.kierunekSprzetu.normalized * (.95f * K);
        return station;
    }
    static P TaskFor(BraxObozTrainingStation station)
    {
        if (station.tarcze) return P.Tarcze;
        switch (BraxObozTrainingStation.Program(station.label).ruch)
        { case "WYCISKANIE": return P.Wyciskanie; case "KETTLEBELL": return P.Kettle; case "PORECZE": return P.Porecze; case "BRZUSZKI": return P.Brzuszki; case "ROWER": return P.Rower;
          case "FALE": return P.Fale; case "STOPIEN": return P.Stopien; case "ROZGRZEWKA": return P.Rozgrzewka; default: return P.Plan; }
    }
    static void ValidateDay(Day d)
    {
        Require(d.tenInBed && d.fadeSeen && d.nextAlarm && d.energyRestored && d.nightLegs.All(mask => mask == 15),
            "night-sleep-" + d.day, "Four legs each, ten distinct beds, fade, energy recovery, next alarm");
        bool przyjazd=d.day==1;
        Require((przyjazd?d.arrivalBus&&d.arrivalGreeting&&d.arrivalBags:d.alarmObserved)&&d.controlAtAssembly&&d.raceRequested&&d.morningLegs.All(mask=>(mask&15)==15),
            "morning-control-"+d.day,przyjazd?"Day 1: bus arrival, spoken greeting and cabins, bags in cabins, four route legs per athlete, the director owns assembly until automatic race start"
                :"Observed the alarm, four route legs per athlete, the director owns assembly until automatic race start");
        Require(d.assemblyTargets.Length == 10 && d.assemblyArrivals.Length == 10,
            "morning-places-"+d.day,"All ten athletes reached their own observed places before the briefing");
        Require(d.morning && d.board && d.campfire && d.nextMorningAtFive, "day-" + d.day + "-gates", "Morning, actual results, board, fire and sleep in order");
        Require(d.finalResultSeen && d.automaticResultExit, "day-" + d.day + "-automatic-result-exit", "Last saved player result closed without review input");
        Require(d.laps.All(x => x == 1) && d.heats.All(h => h.observedActive && h.signals=="3210" && h.completed) && d.heats.Select(h => h.athletes.Length).SequenceEqual(new[] { 4, 4, 2 }), "day-" + d.day + "-race", "All three real heats and ten finishers");
        Require(d.meals.All(x => x == 7), "day-" + d.day + "-meals", "Thirty persistent meal acknowledgements from the meal adapter");
        Require(d.mealService.Count == 3 && d.mealService.All(m => m.completed),
            "day-" + d.day + "-automatic-meals", "Breakfast, lunch and dinner completed in sequence with no player input");
        if (d.day == 1) Require(report.menuModels.Count == 9 && report.menuModels.All(p => p.sourceBound && p.servedActive),
            "menu-nine-real-served-products", "Five named original dishes and four drinks were imported and observed as active, served tray models; no placeholder or template-only pass");
        Require((przyjazd || d.dawnCabinIntensity>=1.65f && d.dawnPathLights>0) && d.eveningPathLights>0 && d.fireIntensity>0f,
            "day-"+d.day+"-lights", "Active point lights at wake, on paths at dawn and after dark, and by the fire");
        Require(d.nightObserved && d.seatedAtFire && !d.wakeVoice && d.fireVoice, "day-" + d.day + "-presentation", "Night, ten seated actors, alarm without dialogue, campfire audio observed");
        Require(d.expectedPages > 1 && d.boardPages.Count == d.expectedPages && d.coachShot && d.reactionShots.Count > 0 && d.fireSpeechCompleted,
            "day-" + d.day + "-evening", "Physical journal pages, coach and reactions, full speech before the walk back to bed");
        if (d.day <= 5) Require(d.tasks.All(x => x == 5) && d.sparrings.All(x => x == 2) && d.actualBouts == 10,
            "day-" + d.day + "-assignments", "Five completed tasks and two real sparrings per athlete");
        else Require(d.tournamentBouts == (d.day == 6 ? 25 : 20), "day-" + d.day + "-tournament", "Actual completed tournament fixtures");
        if (d.day == 7) Require(report.tournamentBouts == 45 && report.finalPlaces.OrderBy(x => x).SequenceEqual(Enumerable.Range(1, 10)), "complete-tournament", "45 real bouts and unique places 1–10");
        d.status = "pass";
    }

    static bool MoveTo(Vector3 goal, float tolerance)
    {
        if (!player || player.Paused) return false;
        if (Vector3.ProjectOnPlane(player.transform.position - goal, Vector3.up).magnitude <= tolerance) { StopNavigation(); return true; }
        if (!navigating || Vector3.Distance(destination, goal) > .3f)
        {
            navigating = true; destination = goal; corners = Array.Empty<Vector3>(); repathAt = 0f;
            lastMovementAt = Time.time; lastNavigationPosition = player.transform.position;
        }
        if (Vector3.Distance(lastNavigationPosition, player.transform.position) > .3f)
        { lastNavigationPosition = player.transform.position; lastMovementAt = Time.time; }
        if (Time.time - lastMovementAt > 50f) throw new InvalidOperationException("Player route blocked at " + player.transform.position + " toward " + goal);
        if (Time.time >= repathAt)
        {
            repathAt = Time.time + 2.5f;
            if (NavMesh.SamplePosition(player.transform.position, out var from, 2f * K, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(goal, out var to, 1.8f * K, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, navigation) && navigation.status == NavMeshPathStatus.PathComplete)
            { corners = navigation.corners; corner = corners.Length > 1 ? 1 : 0; }
        }
        if (corners.Length == 0) { player.MoveInput("0,0"); return false; }
        while (corner < corners.Length - 1 && Vector3.ProjectOnPlane(player.transform.position - corners[corner], Vector3.up).magnitude < .65f) corner++;
        var target = corner >= corners.Length - 1 ? goal : corners[corner];
        var delta = Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up).normalized;
        // A brief release captures the current camera basis used by the real joystick.
        if (Time.time >= joystickReleaseAt) { player.MoveInput("0,0"); joystickReleaseAt = Time.time + .8f; return false; }
        var right = Vector3.ProjectOnPlane(player.view.transform.right, Vector3.up).normalized;
        var forward = Vector3.ProjectOnPlane(player.view.transform.forward, Vector3.up).normalized;
        player.MoveInput((Vector3.Dot(delta, right) * .68f).ToString("R", CultureInfo.InvariantCulture) + "," + (Vector3.Dot(delta, forward) * .68f).ToString("R", CultureInfo.InvariantCulture));
        return false;
    }
    static void StopNavigation() { if (player) player.MoveInput("0,0"); navigating = false; corners = Array.Empty<Vector3>(); }

    static void DriveQuality()
    {
        if (Time.frameCount - qualityFrame < 4) return;
        if (qualityIndex >= 0) RecordQuality(((BraxGrafika.Tryb)qualityIndex).ToString(), Time.frameCount - qualityFrame);
        qualityIndex++;
        if (qualityIndex < 3) { BraxGrafika.Ustaw((BraxGrafika.Tryb)qualityIndex); qualityFrame = Time.frameCount; return; }
        BraxGrafika.Ustaw(originalQuality);
        Require(report.quality.All(x => x.mipLimit == 0), "camp-mip-after-presets", "Observed in Editor after four frames; this is not an Android device claim");
        BuildCameraCases(); mode = "cameras"; cameraAt = Time.time;
    }
    static void RecordQuality(string preset, int frames)
    { report.quality.Add(new Quality { preset = preset, waitedFrames = frames, platform = Application.platform.ToString(), mobile = Application.isMobilePlatform,
        mipLimit = QualitySettings.globalTextureMipmapLimit, streaming = QualitySettings.streamingMipmapsActive }); }
    static void InventoryMenuTextures()
    {
        string[] ids = { "stek", "losos", "kurczak", "schabowy", "spaghetti", "woda", "sok", "kawa", "koktajl" };
        string[] names = { "Stek z grilla", "Łosoś z ryżem", "Pieczony kurczak", "Kotlet panierowany", "Spaghetti bolognese",
            "Woda gazowana", "Sok pomarańczowy", "Kawa mrożona", "Koktajl truskawkowy" };
        Require(meal.dania != null && meal.dania.Length == 5 && meal.napoje != null && meal.napoje.Length == 4,
            "menu-exact-roster", "The production card requires exactly five dishes and four drinks");
        string inventoryPath = Path.Combine(Output, "menu-stage-inventory.json");
        Require(File.Exists(inventoryPath), "menu-stage-inventory", "The standard restore inspector must have produced its source-file hash comparison before Unity");
        var stage = JsonUtility.FromJson<MenuStage>(File.ReadAllText(inventoryPath));
        Require(stage != null && stage.status == "passed" && stage.files_inspected == 18 && stage.hashes_matched == 18,
            "menu-stage-integrity", "All eighteen standard menu source files passed their existing manifest hashes");
        var products = meal.dania.Concat(meal.napoje).ToArray();
        for (int i = 0; i < products.Length; i++)
        {
            var product = products[i]; string id = ids[i], source = "Assets/Source/Prywatne/Oboz/Menu/" + id;
            Require(product != null && product.nazwa == names[i] && product.model,
                "menu-product-" + id, "Expected named production binding: " + names[i]);
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(source + ".glb");
            Require(imported, "menu-original-" + id, "The original GLB is imported: " + source);
            var renderers = product.model.GetComponentsInChildren<Renderer>(true);
            var sourceRenderers = imported.GetComponentsInChildren<Renderer>(true);
            Require(ValidProductRenderers(renderers) && ValidProductRenderers(sourceRenderers), "menu-renderers-" + id,
                "Actual nonempty meshes, supported shaders and assigned texture maps on the original and the production portion");
            string[] original = ModelFingerprints(sourceRenderers), bound = ModelFingerprints(renderers);
            Require(original.SequenceEqual(bound), "menu-source-binding-" + id,
                "Base positions, UV0, triangle indices, shaders and texture bindings match the imported GLB; legal cloned/skinned meshes and added blend shapes are allowed");
            menuFingerprints[id] = original;
            var raw = stage.files.SingleOrDefault(f => f.name == id + ".glb");
            Require(raw != null && raw.status == "passed" && raw.hash_match, "menu-stage-file-" + id, "This exact product has a verified GLB source entry");
            var meshes = renderers.Select(RendererMesh).Distinct().ToArray();
            var proof = new MenuModel { id = id, title = product.nazwa, source = source + ".glb", sourceSha256 = raw.sha256,
                renderers = renderers.Length, uniqueMeshes = meshes.Length, vertices = meshes.Sum(m => m.vertexCount),
                materials = renderers.SelectMany(r => r.sharedMaterials).Distinct().Count(), stageTrianglesPerPrimitive = raw.triangles,
                importedTrianglesPerUniqueMesh = meshes.Sum(Triangles), sourceBound = true,
                geometryAndUvSha256 = Digest(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", bound))) };
            // JSON counts unique glTF primitives; the scene may instantiate
            // them more than once. Keep both counts rather than equating them.
            report.menuModels.Add(proof);
            Require(product.miniatura, "menu-thumbnail-" + id, "QA requires the actual photograph; this does not change runtime meal availability");
            string path = AssetDatabase.GetAssetPath(product.miniatura); proof.thumbnail = path;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Require(path == source + ".png" && importer != null && importer.sRGBTexture,
                "menu-thumbnail-srgb-" + id, "The correct source photograph is imported as an sRGB Texture2D: " + path);
            AddTexture(product.nazwa, "", "menu-thumbnail", product.miniatura, true);
            foreach (var material in renderers.SelectMany(r => r.sharedMaterials).Distinct()) RecordMaterialTextures(product.nazwa, material);
        }
        InventoryChef();
    }
    static void AddTexture(string product, string material, string property, Texture2D texture, bool thumbnail = false)
    {
        string path = AssetDatabase.GetAssetPath(texture); var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        report.menuTextures.Add(new TextureInfo { product = product, material = material, property = property, thumbnail = thumbnail,
            asset = path, format = texture.format.ToString(), width = texture.width, height = texture.height,
            mipCount = texture.mipmapCount, streaming = texture.streamingMipmaps,
            importerKnown = importer != null, sRgbTexture = importer != null && importer.sRGBTexture });
    }
    static void RecordMaterialTextures(string product, Material material)
    {
        foreach (var property in material.GetTexturePropertyNames())
        {
            var texture = material.GetTexture(property) as Texture2D; if (!texture) continue;
            AddTexture(product, material.name, property, texture);
        }
    }
    static Mesh RendererMesh(Renderer renderer) => renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
    static long Triangles(Mesh mesh)
    {
        long n = 0;
        for (int i = 0; i < mesh.subMeshCount; i++) if (mesh.GetTopology(i) == MeshTopology.Triangles) n += mesh.GetIndexCount(i) / 3;
        return n;
    }
    static bool ValidProductRenderers(Renderer[] renderers) => renderers.Length > 0 && renderers.All(r =>
        r && r.enabled && RendererMesh(r) && RendererMesh(r).vertexCount > 0 && Triangles(RendererMesh(r)) > 0 &&
        r.sharedMaterials.Length > 0 && r.sharedMaterials.All(m => m && m.shader && m.shader.isSupported &&
            m.shader.name != "Hidden/InternalErrorShader" && m.GetTexturePropertyNames().Any(p => m.GetTexture(p))));
    static string[] ModelFingerprints(Renderer[] renderers) => renderers.Select(r => MeshFingerprint(RendererMesh(r)) + "|" +
        string.Join(";", r.sharedMaterials.Select(m => m.shader.name + ":" + string.Join(",", m.GetTexturePropertyNames().OrderBy(p => p)
            .Where(p => m.GetTexture(p)).Select(p => p + "=" + TextureBinding(m.GetTexture(p))))))).OrderBy(x => x).ToArray();
    static string TextureBinding(Texture texture)
    {
        // Embedded GLB images share one asset path, but have different local
        // file identifiers. The path alone would not detect a swapped map.
        if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(texture, out string guid, out long local)) return guid + "/" + local;
        return AssetDatabase.GetAssetPath(texture) + "/" + texture.name + "/" + texture.GetInstanceID();
    }
    static string MeshFingerprint(Mesh mesh)
    {
        if (meshFingerprints.TryGetValue(mesh.GetInstanceID(), out string cached)) return cached;
        // Editor read-only snapshot works for imported meshes with Read/Write
        // disabled. Base geometry/UVs are compared; blend shapes are preserved.
        using (var buffer = MeshUtility.AcquireReadOnlyMeshData(mesh))
        using (var bytes = new MemoryStream())
        using (var writer = new BinaryWriter(bytes))
        {
            var data = buffer[0]; writer.Write(data.vertexCount); writer.Write(data.subMeshCount);
            using (var positions = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp))
            {
                data.GetVertices(positions);
                foreach (var v in positions) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }
            }
            bool uv = mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0); writer.Write(uv);
            if (uv) using (var coords = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp))
            { data.GetUVs(0, coords); foreach (var v in coords) { writer.Write(v.x); writer.Write(v.y); } }
            for (int i = 0; i < data.subMeshCount; i++)
            using (var indices = new NativeArray<int>(data.GetSubMesh(i).indexCount, Allocator.Temp))
            { data.GetIndices(indices, i, true); writer.Write((int)data.GetSubMesh(i).topology); writer.Write(indices.Length); foreach (int index in indices) writer.Write(index); }
            writer.Flush(); cached = Digest(bytes.ToArray()); meshFingerprints[mesh.GetInstanceID()] = cached; return cached;
        }
    }
    static string Digest(byte[] bytes) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
    static void InventoryChef()
    {
        const string folder = "Assets/Source/Rocketbox/Avatars/Chef_Female_01/";
        const string path = folder + "Chef_Female_01.fbx";
        const string expected = "b21b7d289e1eac379b3fd62aa06603013d8460f625874a276d0a548be533ece7";
        var chef = meal.obsluga;
        Require(chef && chef.model && chef.stol == meal && chef.Gotowa && File.Exists(path), "chef-source-present", "The production serving controller has its original Chef_Female_01 and real movement/hand bindings");
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var live = chef.model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        string hash = Digest(File.ReadAllBytes(path));
        report.chef = new ChefModel { source = path, sha256 = hash, renderers = live.Length, skinnedMesh = live.Length > 0,
            vertices = live.Where(r => r.sharedMesh).Sum(r => r.sharedMesh.vertexCount), idleClip = chef.postoj, walkClip = chef.krok };
        var originalMeshes = source ? source.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).Select(r => MeshFingerprint(r.sharedMesh)).OrderBy(x => x).ToArray() : Array.Empty<string>();
        report.chef.sourceBound = hash == expected && live.Length > 0 && live.All(r => r.enabled && r.sharedMesh) &&
            originalMeshes.SequenceEqual(live.Select(r => MeshFingerprint(r.sharedMesh)).OrderBy(x => x));
        Require(report.chef.sourceBound, "chef-original-mesh", "Actual skinned geometry matches the pinned original FBX; hat/body model is not replaced");
        foreach (var mat in live.SelectMany(r => r.sharedMaterials).Where(m => m).Distinct())
        {
            string color = AssetDatabase.GetAssetPath(mat.mainTexture), normal = mat.HasProperty("_BumpMap") ? AssetDatabase.GetAssetPath(mat.GetTexture("_BumpMap")) : "";
            report.chef.bodyMaps |= color == folder + "Textures/f110_body_color.png" && normal == folder + "Textures/f110_body_normal.png";
            report.chef.headMaps |= color == folder + "Textures/f110_head_color_a.png" && normal == folder + "Textures/f110_head_normal_a.png";
            RecordMaterialTextures("Chef_Female_01", mat);
        }
        Require(report.chef.bodyMaps && report.chef.headMaps && report.chef.idleClip && report.chef.walkClip,
            "chef-original-maps-and-motion", "Both original body/head color and normal pairs and actual idle/walk clips are assigned; imported map dimensions are recorded separately");
    }
    static void ObserveMeal()
    {
        var day = CurrentDay();
        if (activeMeal == null)
        {
            var kind = Read<BraxObozPlan.Posilek>(meal, "rodzajPosilku");
            if ((int)kind != day.mealService.Count || Enumerable.Range(0, 10).Any(i => BraxObozPlan.PosilekZjedzony(i, kind)))
                throw new InvalidOperationException("Expected a fresh group meal in schedule order: " + kind);
            activeMeal = new MealReview { kind = kind.ToString() };
            day.mealService.Add(activeMeal);
        }
        var m = activeMeal;
        string id = "day-" + day.day + "-" + m.kind;
        // The director can release the seats between two Editor ticks. Read
        // the retained final totals again on the first frame after release.
        int served = meal.PodanoDnia, eaten = meal.ZjedzonoDnia, cleared = meal.SprzatnietoDnia;
        if (served < m.served || eaten < m.eaten || cleared < m.cleared || served > 10 || eaten > served || cleared > eaten)
            throw new InvalidOperationException(id + " invalid service counts " + served + "/" + eaten + "/" + cleared);
        m.served = served; m.eaten = eaten; m.cleared = cleared;
        if (!meal.PosilekDniaTrwa)
        {
            m.completed = meal.PosilekDniaSkonczony && meal.obsluga.Wolna && m.chefServing && m.chefClearing &&
                served == 10 && eaten == 10 && cleared == 10 && m.eating.All(x => x) && m.drinking.All(x => x);
            Require(m.completed, id + "-service", "Served " + served + ", ate and drank " + eaten + ", cleared " + cleared +
                ", observed eating " + m.eating.Count(x => x) + ", observed drinking " + m.drinking.Count(x => x) +
                ", chef serving " + m.chefServing + ", chef clearing " + m.chefClearing);
            activeMeal = null;
            return;
        }
        if (!meal.PosilekAutomatyczny || Read<bool>(meal, "menu") || !string.IsNullOrEmpty(meal.BladPosilkuDnia))
            throw new InvalidOperationException(id + " automatic service interrupted: " + meal.BladPosilkuDnia);
        var chef = meal.obsluga;
        var guests = Read<Array>(meal, "goscieDnia");
        if (guests == null || guests.Length != 10) throw new InvalidOperationException(id + " requires ten seated guests");
        for (int i = 0; i < guests.Length; i++)
        {
            if (m.drinking[i] && m.eating[i]) continue;
            object guest = guests.GetValue(i);
            if (!Read<bool>(guest, "podano")) continue;
            bool eating = Read<bool>(guest, "jem"), drinking = Read<bool>(guest, "pije");
            // Sample the raised fork/glass, not the transition's resting pose.
            if ((!eating && !drinking) || Read<float>(guest, "czas") < 1.55f) continue;
            if (day.day == 1 && i == BraxObozPlan.Liga.zawodnik && (eating && !m.eating[i] || drinking && !m.drinking[i]))
                Capture(id, eating ? "eating" : "drinking", 1280, 720, new[] { league.ModelZawodnika(i), chef.model });
            m.eating[i] |= eating; m.drinking[i] |= drinking;
        }
        bool handingOver = chef.Wydaje && chef.Przejecie > .5f;
        bool takingBack = chef.Sprzata && Read<bool>(chef, "naczyniaWRekach");
        if (day.day == 1 && (handingOver && !m.chefServing || takingBack && !m.chefClearing))
        {
            string phase = handingOver ? "serving" : "clearing";
            Capture(id, phase, 1280, 720, DayTargets(phase).Append(chef.model).ToArray());
            RequestHud(id + "-" + phase);
        }
        m.chefServing |= handingOver; m.chefClearing |= takingBack;
    }
    static void ObserveServedMenu()
    {
        if (!meal.PosilekDniaTrwa || report.menuModels.All(p => p.servedActive)) return;
        var guests = Read<Array>(meal, "goscieDnia"); if (guests == null) return;
        for (int i = 0; i < guests.Length; i++)
        {
            object guest = guests.GetValue(i); if (guest == null || !Read<bool>(guest, "podano")) continue;
            foreach (string part in new[] { "miska", "kubek" })
            {
                var model = Read<Transform>(guest, part); if (!model || !model.gameObject.activeInHierarchy) continue;
                var renderers = model.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !r.forceRenderingOff).ToArray();
                if (!ValidProductRenderers(renderers)) continue;
                var signature = ModelFingerprints(renderers);
                foreach (var proof in report.menuModels.Where(p => !p.servedActive))
                {
                    if (!menuFingerprints[proof.id].SequenceEqual(signature)) continue;
                    proof.servedActive = true; proof.servedDay = BraxObozPlan.Dzien; proof.servedAthlete = i; proof.servedInstance = model.name;
                    break;
                }
            }
        }
    }
    static void BuildCameraCases()
    {
        apparatus.Clear();
        foreach (var bag in scene.GetComponentsInChildren<BraxObozWahadlo>(true).Where(b => b.tryb != BraxObozWahadlo.Tryb.Szybka).OrderBy(b => b.name).ThenBy(b => b.numerStanowiska))
            apparatus.Add(new Apparatus { id = bag.tryb + "-" + bag.numerStanowiska + "-" + apparatus.Count, kind = bag.tryb.ToString(), bag = bag,
                approach = new Vector3(bag.transform.position.x - K, player.transform.position.y, bag.transform.position.z) });
        var pads = scene.GetComponentsInChildren<BraxObozTrainingStation>(true).FirstOrDefault(s => s.tarcze);
        if (!pads) throw new InvalidOperationException("No production pad station for camera review");
        apparatus.Add(new Apparatus { id = "pads", kind = "Tarcze", pads = pads, approach = PadApproach(pads.tarcze) });
        foreach (BraxObozCwiczenie.Rodzaj kind in Enum.GetValues(typeof(BraxObozCwiczenie.Rodzaj)))
        {
            var exercise = scene.GetComponentsInChildren<BraxObozCwiczenie>(true).FirstOrDefault(e => e.rodzaj == kind);
            if (!exercise) throw new InvalidOperationException("No production exercise for camera review: " + kind);
            apparatus.Add(new Apparatus { id = kind.ToString(), kind = kind.ToString(), exercise = exercise, approach = exercise.podejscie });
        }
        Require(apparatus.Any(a => a.kind == "Uniki") && apparatus.Any(a => a.kind == "Refleks"), "camera-apparatus", "Actual uniki/reflex bags, pads, bar, rope and skipping rope are present");
        cameraIndex = cameraOrientation = cameraStep = 0;
    }
    static void DriveCameras()
    {
        if (cameraIndex >= apparatus.Count)
        {
            Require(report.cameraCases.Count == apparatus.Count * 2 && report.cameraCases.All(c => c.status == "pass"), "production-cameras", "All requested interactions entered, moved and restored in both aspects");
            Require(report.idleBoneMotion.All(x => x > .005f), "native-idle-ten-athletes", "Observed changing hand rotations during the real briefing on all ten native rigs");
            Finish("pass", ""); return;
        }
        var a = apparatus[cameraIndex];
        int width = cameraOrientation == 0 ? 1280 : 720, height = cameraOrientation == 0 ? 720 : 1280;
        if (currentCameraCase == null)
        {
            currentCameraCase = new CameraCase { id = a.id + (cameraOrientation == 0 ? "-landscape" : "-portrait"), kind = a.kind };
            report.cameraCases.Add(currentCameraCase); player.view.aspect = (float)width / height; cameraAt = Time.time;
            cameraHasPrevious = false; cameraSampleAt = Time.time + 3f; StopNavigation();
        }
        if (Time.time - cameraAt > 150f) { Finish("incomplete", "Camera interaction could not complete: " + currentCameraCase.id); return; }
        if (BraxObozInstrukcja.Trwa) { Object.FindFirstObjectByType<BraxObozInstrukcja>()?.Zaczynam(); return; }
        if (cameraStep == 0)
        {
            if (!MoveTo(a.approach, .65f)) return;
            bool accepted = a.bag ? a.bag.Wykonaj(player.transform.position) : a.exercise ? a.exercise.Wykonaj(player.transform.position) : a.pads.Wykonaj(player.transform.position);
            if (accepted) { cameraStep = 1; cameraSampleAt = Time.time + 3f; }
            return;
        }
        if (cameraStep == 1)
        {
            bool active = a.bag ? BraxObozWahadlo.Wybrana == a.bag : a.exercise ? BraxObozCwiczenie.Trwa : a.pads.tarcze.Trwa;
            if (!active) return;
            currentCameraCase.entered = true;
            if (Time.time >= nextInput)
            {
                nextInput = Time.time + .25f; bool accepted = false;
                if (a.bag)
                {
                    accepted = a.bag.KierunekUniku != 0 && a.bag.Unik(a.bag.KierunekUniku);
                    if (!accepted) accepted = a.bag.Uderz();
                }
                else if (a.pads) accepted = BraxMinigra.CiosKontroli();
                else if (a.exercise.rodzaj == BraxObozCwiczenie.Rodzaj.Lina) { if (a.exercise.MozePrzechwycic) accepted = a.exercise.PrzechwytLiny(a.exercise.NastepnaLewa); }
                else if (a.exercise.rodzaj == BraxObozCwiczenie.Rodzaj.Drazek)
                {
                    // Jump and one real pull are enough to exercise the camera;
                    // leave the normal bar interaction active for its HUD capture.
                    if (currentCameraCase.acceptedInputs < 2) accepted = a.exercise.PodskoczDoDrazka() || a.exercise.NacisnijDrazek(true);
                }
                else accepted = a.exercise.SkoczNaSkakance();
                if (accepted) currentCameraCase.acceptedInputs++;
            }
            if (Time.time >= cameraSampleAt)
            {
                cameraSampleAt = Time.time + 1.5f;
                var envelope = ApparatusEnvelope(a, out var envelopeName);
                var frame = Capture(currentCameraCase.id, "active", width, height, ApparatusTargets(a), envelope, envelopeName);
                currentCameraCase.frames++;
                if (frame.nearPlaneBlocked) throw new InvalidOperationException("Camera near plane intersects " + frame.obstacle + " during " + currentCameraCase.id);
                if (frame.targets.Any(t => !t.inFront)) throw new InvalidOperationException("Required target is behind the production camera: " + currentCameraCase.id);
                if (!frame.targets.Any(t => t.nativeBody) || frame.targets.Any(t => t.nativeBody && (!t.visibleRenderer || !t.bodyInViewport)))
                    throw new InvalidOperationException("Head, both hands or both feet are outside the production camera, or the athlete renderers are disabled: " + currentCameraCase.id);
                if (frame.targets.Any(t => !t.nativeBody && (!t.visibleRenderer || !t.geometryInViewport)) ||
                    frame.envelope != null && !frame.envelope.geometryInViewport)
                    throw new InvalidOperationException("The complete measured apparatus envelope is outside the production camera: " + currentCameraCase.id);
                frame.status = "pass";
                if (currentCameraCase.frames >= 4 && currentCameraCase.acceptedInputs > 0)
                {
                    cameraHudFile = RequestHud(currentCameraCase.id); cameraHudFrame = Time.frameCount; cameraStep = 4;
                }
            }
            return;
        }
        if (cameraStep == 4)
        {
            // ScreenCapture writes at end of frame. Keep the actual exercise
            // and its OnGUI alive while that frame is rendered.
            int elapsed = Time.frameCount - cameraHudFrame;
            bool written = HudWritten(cameraHudFile);
            if (elapsed < 3 || (!written && elapsed < 10)) return;
            currentCameraCase.hudCaptured = written;
            StopCameraInteraction(a); cameraStep = 2; cameraExitAt = Time.time; StopNavigation(); return;
        }
        if (cameraStep == 2)
        {
            bool active = BraxObozWahadlo.Trwa || BraxObozCwiczenie.Trwa || BraxMinigra.Trwa;
            if (active) return;
            currentCameraCase.exited = true;
            if (Time.time - cameraExitAt < 2f) return;
            var before = player.view.transform.rotation; player.LookDelta(12f, 0f);
            cameraPreviousRotation = before; cameraStep = 3; cameraExitAt = Time.time; return;
        }
        if (Time.time - cameraExitAt < .7f) return;
        currentCameraCase.cameraRestored = Quaternion.Angle(cameraPreviousRotation, player.view.transform.rotation) > .5f && !fight.brax.Przejete && !fight.brax.BezPrzesuniecia;
        Capture(currentCameraCase.id, "returned-to-player", width, height, new[] { league.ModelZawodnika(BraxObozPlan.Liga.zawodnik) });
        Require(currentCameraCase.cameraRestored, currentCameraCase.id + "-exit", "Actual player look input works after the interaction releases camera ownership");
        currentCameraCase.status = "pass"; currentCameraCase.detail = "Four settled production-camera samples; head, hands, feet and measured apparatus bounds in viewport; physical near-plane clearance including layer 29; real inputs and restored free look. HUD file=" + currentCameraCase.hudCaptured + "; actual Game View size recorded; owner visual approval pending.";
        currentCameraCase = null; cameraStep = 0; cameraOrientation++;
        if (cameraOrientation == 2) { cameraOrientation = 0; cameraIndex++; }
        Save();
    }
    static void StopCameraInteraction(Apparatus a)
    { if (a.bag) BraxObozWahadlo.Przerwij(player); else if (a.exercise) BraxObozCwiczenie.Przerwij(player); else BraxMinigra.Przerwij(); }
    static Transform[] ApparatusTargets(Apparatus a)
    {
        var hero = league.ModelZawodnika(BraxObozPlan.Liga.zawodnik);
        if (a.pads) return new[] { hero, league.ModelZawodnika(BraxObozPlan.Liga.partner), a.pads.tarcze.tarczaJedna };
        if (a.bag) return new[] { hero, a.bag.transform };
        if (a.exercise.wysokiDrazek) return new[] { hero, a.exercise.wysokiDrazek.transform };
        if (a.exercise.skakanka) return new[] { hero, a.exercise.skakanka.transform };
        // The climbing camera follows the athlete and current grip vertically;
        // the complete height of the rope is context, not a claimed full shot.
        return new[] { hero };
    }
    static Bounds? ApparatusEnvelope(Apparatus a, out string name)
    {
        name = "";
        if (a.bag)
        {
            if (!BraxObozWahadlo.KameraCwiczenia(player, out _, out _, out var bounds, out _, out _))
                throw new InvalidOperationException("The active bag did not provide its production frame envelope");
            name = "production measured full support, neighbouring bags and allowed swing"; return bounds;
        }
        if (a.exercise && a.exercise.wysokiDrazek)
        { name = "original complete pull_up_rack MeshCollider bounds"; return a.exercise.wysokiDrazek.bounds; }
        if (a.exercise && a.exercise.skakanka)
        { name = "actual moving skipping LineRenderer bounds"; return a.exercise.skakanka.bounds; }
        return null;
    }
    static Transform[] DayTargets(string stage)
    {
        if (!league) return Array.Empty<Transform>();
        return Enumerable.Range(0, 10).Select(league.ModelZawodnika).Where(t => t && t.gameObject.activeInHierarchy).ToArray();
    }

    static CameraFrame Capture(string scenario, string phase, int width, int height, Transform[] targets, Bounds? envelope = null, string envelopeName = "")
    {
        if (!player || !player.view) throw new InvalidOperationException("Production player camera is missing");
        var camera = player.view;
        bool gameSizeMatches = Screen.width == width && Screen.height == height;
        // Keep the production projection's aspect when capturing day events.
        // A differently shaped RenderTexture must not silently reframe the
        // running camera. Interaction cases explicitly choose their aspect.
        height = Mathf.Max(1, Mathf.Min(height, Mathf.RoundToInt(width / camera.aspect)));
        width = Mathf.Max(1, Mathf.RoundToInt(height * camera.aspect));
        var frame = new CameraFrame { scenario = scenario, phase = phase, time = Time.time, width = width, height = height,
            gameWidth = Screen.width, gameHeight = Screen.height, position = camera.transform.position, orientation = camera.transform.rotation,
            fieldOfView = camera.fieldOfView, nearClip = camera.nearClipPlane, aspect = camera.aspect, pixelRect = camera.pixelRect,
            gameViewMatchesRequestedSize = gameSizeMatches, status = "observed" };
        if (cameraHasPrevious) { frame.movement = Vector3.Distance(cameraPrevious, frame.position); frame.rotation = Quaternion.Angle(cameraPreviousRotation, frame.orientation); }
        cameraPrevious = frame.position; cameraPreviousRotation = frame.orientation; cameraHasPrevious = true;
        var views = new List<ActorView>();
        foreach (var target in targets.Where(t => t))
        {
            var renderers = target.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !r.forceRenderingOff && (camera.cullingMask & (1 << r.gameObject.layer)) != 0).ToArray();
            var bounds = new Bounds(target.position, Vector3.zero);
            if (renderers.Length > 0) { bounds = renderers[0].bounds; foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds); }
            var bones = target.GetComponentsInChildren<Transform>(false).Where(t => new[] { "mixamorigHead", "mixamorigLeftHand", "mixamorigRightHand", "mixamorigLeftFoot", "mixamorigRightFoot" }.Contains(t.name)).ToArray();
            var points = bones.Length > 0 ? bones.Select(b => b.position).ToArray() : BoundsCorners(bounds);
            var view = MeasureView(camera, target.name, bounds.center, points);
            view.nativeBody = bones.Length > 0; view.visibleRenderer = renderers.Length > 0;
            view.bodyInViewport = bones.Length == 5 && view.geometryInViewport;
            view.measured = bones.Length > 0 ? "head, both hands and both feet" : "eight corners of visible renderer bounds";
            views.Add(view);
        }
        frame.targets = views.ToArray();
        if (envelope.HasValue)
        { frame.envelope = MeasureView(camera, envelopeName, envelope.Value.center, BoundsCorners(envelope.Value)); frame.envelope.measured = "eight complete envelope corners"; }
        float h = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f) * camera.nearClipPlane;
        var at = camera.transform.position + camera.transform.forward * camera.nearClipPlane;
        // All layers are checked, including the physical surfaces on 29.
        // Only known athlete bodies are excluded; bag/pad/rack colliders remain.
        var overlap = Physics.OverlapBox(at, new Vector3(h * camera.aspect, h, .008f), camera.transform.rotation, ~0, QueryTriggerInteraction.Ignore);
        var obstacle = overlap.FirstOrDefault(c => c && !AthleteBody(c));
        frame.nearPlaneBlocked = obstacle; frame.obstacle = obstacle ? obstacle.name : "";
        frame.file = SafeName((report.cameraFrames.Count + 1).ToString("D4") + "-" + scenario + "-" + phase) + ".png";
        var texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active;
        Texture2D pixels = null;
        try
        {
            // Do not leave targetTexture attached for a production LateUpdate:
            // the normal camera owner must settle and perform collision first.
            camera.targetTexture = texture; camera.Render(); RenderTexture.active = texture;
            pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
            File.WriteAllBytes(Path.Combine(Output, frame.file), pixels.EncodeToPNG());
        }
        finally
        { camera.targetTexture = previousTarget; RenderTexture.active = previousActive; if (pixels) Object.DestroyImmediate(pixels); texture.Release(); Object.DestroyImmediate(texture); }
        report.cameraFrames.Add(frame); return frame;
    }
    static Vector3[] BoundsCorners(Bounds bounds)
    {
        var corners = new Vector3[8];
        for (int i = 0; i < 8; i++) corners[i] = bounds.center + new Vector3((i & 1) == 0 ? -bounds.extents.x : bounds.extents.x,
            (i & 2) == 0 ? -bounds.extents.y : bounds.extents.y, (i & 4) == 0 ? -bounds.extents.z : bounds.extents.z);
        return corners;
    }
    static ActorView MeasureView(Camera camera, string id, Vector3 centre, Vector3[] points)
    {
        var v = camera.WorldToViewportPoint(centre); var min = v; var max = v; bool inside = points.Length > 0;
        foreach (var point in points)
        {
            var p = camera.WorldToViewportPoint(point); min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            inside &= InViewport(p, camera.nearClipPlane);
        }
        return new ActorView { id = id, world = centre, viewport = v, minViewport = min, maxViewport = max, points = points.Length,
            inFront = v.z > camera.nearClipPlane, inViewport = InViewport(v, camera.nearClipPlane), geometryInViewport = inside };
    }
    static bool InViewport(Vector3 point, float near) => point.z > near && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
    static bool AthleteBody(Collider collider)
    {
        if (collider == player.body) return true;
        for (int i = 0; i < 10; i++)
        {
            var actor = league.Aktor(i); var model = league.ModelZawodnika(i);
            if (actor && collider.transform == actor || model && collider.transform.IsChildOf(model)) return true;
        }
        return false;
    }
    static string RequestHud(string name)
    {
        string file = SafeName("hud-" + name + "-" + report.hudCaptureRequests.Count.ToString("D3")) + ".png";
        if (report.hudCaptureRequests.Count >= 160) return "";
        report.hudCaptureRequests.Add(file); ScreenCapture.CaptureScreenshot(Path.Combine(Output, file));
        return file;
    }
    static bool HudWritten(string file) => !string.IsNullOrEmpty(file) && File.Exists(Path.Combine(Output, file)) && new FileInfo(Path.Combine(Output, file)).Length > 512;
    static bool HoldForHud(string purpose)
    {
        if (pendingHudPurpose != purpose)
        { pendingHudPurpose = purpose; pendingHudFile = RequestHud(purpose); pendingHudFrame = Time.frameCount; return false; }
        int elapsed = Time.frameCount - pendingHudFrame;
        if (elapsed < 3 || (!HudWritten(pendingHudFile) && elapsed < 10)) return false;
        pendingHudPurpose = null; return true;
    }
    static string SafeName(string text) => new string(text.Select(c => char.IsLetterOrDigit(c) || c == '-' ? c : '_').ToArray());
    static T Read<T>(object instance, string name)
    {
        if (instance == null) throw new InvalidOperationException("Missing observation target for " + name);
        var type = instance.GetType(); var field = type.GetField(name, ReadFlags);
        if (field != null) return (T)field.GetValue(instance);
        var property = type.GetProperty(name, ReadFlags);
        if (property != null) return (T)property.GetValue(instance);
        throw new InvalidOperationException("Production observation member changed: " + type.Name + "." + name);
    }
    static void Require(bool condition, string name, string detail)
    { Mark(name, condition ? "pass" : "failed", detail); if (!condition) throw new InvalidOperationException(name + ": " + detail); }
    static void Mark(string name, string status, string detail)
    {
        var check = report.checks.FirstOrDefault(c => c.name == name);
        if (check == null) { check = new Check { name = name }; report.checks.Add(check); }
        check.status = status; check.detail = detail;
    }
    static void Save()
    {
        if (report == null) return;
        Directory.CreateDirectory(Output); report.stoppedAt = lastStage;
        report.wallSeconds = (float)(DateTime.UtcNow - DateTime.Parse(report.startedUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)).TotalSeconds;
        report.hudFiles = report.hudCaptureRequests.Where(f => File.Exists(Path.Combine(Output, f)) && new FileInfo(Path.Combine(Output, f)).Length > 512).ToList();
        File.WriteAllText(Path.Combine(Output, "day-review.json"), JsonUtility.ToJson(report, true));
        File.WriteAllText(Path.Combine(Output, "camera-review.json"), JsonUtility.ToJson(new CameraOutput { status = report.status, commit = report.commit,
            cases = report.cameraCases, frames = report.cameraFrames, hudFiles = report.hudFiles, orientationLimit = report.orientationLimit }, true));
        File.WriteAllText(Path.Combine(Output, "events.json"), JsonUtility.ToJson(new EventOutput { status = report.status, commit = report.commit, events = report.events }, true));
    }
    static void Finish(string status, string detail)
    {
        if (finishing) return; finishing = true;
        if (BraxObozNagranie.Wlaczone) BraxObozNagranie.Zakoncz(status, detail);
        if (report != null)
        {
            if(status=="pass"&&!string.IsNullOrEmpty(report.movieMethod)&&
                (!string.IsNullOrEmpty(report.movieFailure)||Directory.GetFiles(Output,"*.mp4").Length!=4))
            {status="failed";detail="Incomplete camp films. "+report.movieFailure;}
            report.status = status; report.failure = detail; Save();
        }
        SessionState.SetString(Session + ".result", status);
        if (player) player.MoveInput("0,0");
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode(); else RestoreAndExit();
    }
    static void RestoreAndExit()
    {
        if (sampleMesh) Object.DestroyImmediate(sampleMesh);
        sampleMesh = null; vertices.Clear(); limbLength.Clear();
        if (!SessionState.GetBool(Session, false)) return;
        string status = SessionState.GetString(Session + ".result", report != null ? report.status : "incomplete");
        if (report != null) Save();
        foreach (string key in PrefKeys)
        { if (SessionState.GetBool(Session + ".had." + key, false)) PlayerPrefs.SetString(key, SessionState.GetString(Session + ".pref." + key, "")); else PlayerPrefs.DeleteKey(key); }
        if (SessionState.GetBool(Session + ".had.graphics", false)) PlayerPrefs.SetInt("braxhorn_grafika_b14", SessionState.GetInt(Session + ".pref.graphics", -1));
        else PlayerPrefs.DeleteKey("braxhorn_grafika_b14");
        PlayerPrefs.Save(); Time.captureDeltaTime = 0f;
        SessionState.SetBool(Session, false);
        EditorApplication.update -= Tick; EditorApplication.playModeStateChanged -= StateChanged; Application.logMessageReceived -= ConsoleLog;
        EditorApplication.Exit(status == "pass" ? 0 : 1);
    }
}
