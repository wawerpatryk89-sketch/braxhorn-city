using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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
    static readonly string[] PrefKeys = { BraxObozPlan.Klucz, BraxStatystyki.Klucz };
    static string Output => Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/CampDayReview"));

    [Serializable] public sealed class Check
    { public string name, status = "incomplete", detail; }
    [Serializable] public sealed class Log
    { public string level, message, stack; public float time; }
    [Serializable] public sealed class EventRecord
    { public int day, camp; public float time, hour; public string stage, coach, meal; public int arrivals, npcBouts; }
    [Serializable] public sealed class Heat
    { public int day, index; public int[] athletes, lanes; public bool observedActive, completed; }
    [Serializable] public sealed class Day
    {
        public int day;
        public string status = "incomplete";
        public bool morning, board, campfire, nextMorningAtFive, nightObserved, seatedAtFire, wakeVoice, fireVoice;
        public int[] laps = new int[10], tasks = new int[10], sparrings = new int[10], meals = new int[10];
        public int actualBouts, tournamentBouts;
        public List<Heat> heats = new List<Heat>();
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
    [Serializable] public sealed class Report
    {
        public int schema = 1, requestedDays, completedDays, frames, tournamentBouts;
        public string status = "incomplete", scope, commit, unity, scene, startedUtc, stoppedAt, failure;
        public bool editorCompiled, playModeTested, fullDayCompleted, fullCampCompleted;
        public bool apkBuilt, phoneTested, appearanceApproved, hudAppearanceApproved;
        public float simulationSeconds, wallSeconds, simulationStep = .05f;
        public string inputMethod = "Production input handlers; physical joystick navigation; no result injection";
        public string cameraMethod = "Production player.view; targetTexture only during explicit capture after normal LateUpdate";
        public string hudMethod = "ScreenCapture requests recorded separately; RenderTexture does not include or validate IMGUI";
        public string orientationLimit = "Camera aspects are exercised in Play Mode; requested render dimensions do not establish Game View/HUD dimensions. Actual Screen size and camera pixelRect are recorded for every frame; no portrait HUD or phone approval is inferred.";
        public string rawMenuInventory = "menu-stage-inventory.json";
        public string[] ids = (string[])BraxLigaTabela.Id.Clone();
        public int[] finalPlaces = Array.Empty<int>();
        public float[] idleBoneMotion = new float[10];
        public List<Check> checks = new List<Check>();
        public List<Day> days = new List<Day>();
        public List<EventRecord> events = new List<EventRecord>();
        public List<CameraCase> cameraCases = new List<CameraCase>();
        public List<CameraFrame> cameraFrames = new List<CameraFrame>();
        public List<Quality> quality = new List<Quality>();
        public List<TextureInfo> menuTextures = new List<TextureInfo>();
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
    static P activeTask;
    static Vector3 destination, lastNavigationPosition;
    static readonly NavMeshPath navigation = new NavMeshPath();
    static Vector3[] corners = Array.Empty<Vector3>();
    static int corner;
    static float repathAt, lastMovementAt, joystickReleaseAt;
    static bool navigating;
    static BraxObozMiejsceWalki activeVenue;
    static int venueEntryStep;
    static BraxGrafika.Tryb originalQuality;

    public static void Run()
    {
        if (!Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Camp day review requires an isolated batch Editor");
        string sha = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "";
        if (sha.Length != 40 || sha.Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidOperationException("Camp review requires the exact CI source SHA");
        string scope = Argument("-campReviewScope", "day");
        if (scope != "day" && scope != "week") throw new InvalidOperationException("Unknown camp review scope: " + scope);
        Directory.CreateDirectory(Output);
        report = new Report { commit = sha, scope = scope, requestedDays = scope == "week" ? 7 : 1,
            unity = Application.unityVersion, scene = BraxObozActors.ScenePath,
            startedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture), editorCompiled = true };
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
            if (Time.frameCount - readyFrame >= 4 && report.quality.Count == 0) RecordQuality("startup-after-four-frames", Time.frameCount - readyFrame);
            if (Time.time >= nextSample)
            { nextSample = Time.time + .25f; ObserveDay(); }
            if (Time.time >= nextSave) { nextSave = Time.time + 5f; Save(); }
            if (mode == "day") DriveDay();
            else if (mode == "wait-camera-morning")
            {
                if (BraxObozPlan.PoranekZakonczony)
                {
                    // This starts only after the requested day(s) and the next
                    // 05:00 have been observed. OnDisable normally releases
                    // the director's scene ownership; no Plan flag is set here.
                    coach.enabled = false; league.ZatrzymajZajecia(); league.ZatrzymajWalkiDnia();
                    BraxObozInstrukcja.Przerwij(player);
                    if (BraxObozWyscig.Trwa) throw new InvalidOperationException("The next day race started before the isolated camera fixture acquired an idle player");
                    StopNavigation(); mode = "quality"; qualityIndex = -1; qualityFrame = Time.frameCount;
                    report.events.Add(new EventRecord { day = BraxObozPlan.Dzien, camp = BraxObozPlan.Oboz,
                        time = Time.time, stage = "Isolated camera checks after natural day completion; director suspended" });
                }
            }
            else if (mode == "quality") DriveQuality();
            else if (mode == "cameras") DriveCameras();
        }
        catch (Exception ex) { Finish("failed", ex.ToString()); }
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
    static string DirectorStage() => Read<object>(coach, "scenaDnia").ToString();
    static void ObserveDay()
    {
        if (!clock || !league.enabled) return;
        string stage = DirectorStage();
        string stamp = BraxObozPlan.Oboz + "/" + BraxObozPlan.Dzien + " " + stage + " " + BraxObozPlan.EtapDnia;
        if (stamp != lastStage)
        {
            lastStage = stamp;
            report.events.Add(new EventRecord { day = BraxObozPlan.Dzien, camp = BraxObozPlan.Oboz, time = Time.time,
                hour = clock.Godzina, stage = stage + " · " + BraxObozPlan.EtapDnia,
                coach = coach.rozmowy ? coach.rozmowy.Napis : "", arrivals = league.OsobNaMiejscu,
                npcBouts = league.BiezaceWalki.Count, meal = meal.PosilekDniaTrwa ? meal.obsluga.Status : "" });
            if (report.events.Count < 180) Capture("day-" + BraxObozPlan.Dzien, stage, 1280, 720, DayTargets(stage));
            Save();
        }
        var d = CurrentDay();
        if (d == null || dayScopeDone) return;
        d.morning |= BraxObozPlan.PoranekZakonczony; d.board |= BraxObozPlan.TablicaPrzyjeta; d.campfire |= BraxObozPlan.OgniskoZakonczone;
        d.nightObserved |= stage == "Ognisko" && clock.Godzina >= 20.5f;
        d.seatedAtFire |= stage == "Ognisko" && TenActorsOnFireSeats();
        if (coach.rozmowy)
        {
            // Match the source actually playing to the authored text/clip bank.
            // NagraniaDostepne is a separate briefing inventory and is initially
            // false during the first wake-up; it is not evidence of playback.
            d.wakeVoice |= (stage == "SenPoranny" || stage == "Wstawanie" || stage == "DoZbiorki") &&
                CoachVoicePlaying("ZBIÓRKA! BRAX, NYXA, BIEGIEM DO MNIE!");
            d.fireVoice |= stage == "Ognisko" && CoachVoicePlaying("WZOROWO. TAK SIĘ TRENUJE.");
        }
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
            var heat = d.heats.FirstOrDefault(x => x.index == h); if (heat != null) heat.observedActive = true;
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
    static bool CoachVoicePlaying(string text)
    {
        var source = Read<AudioSource>(coach.rozmowy, "grajace");
        if (!source || !source.isPlaying || !source.clip || !coach.rozmowy.MowiTrener) return false;
        foreach (var bank in scene.GetComponentsInChildren<BraxObozGlosy>(true))
        foreach (var person in bank.postacie ?? Array.Empty<BraxObozGlosy.Postac>())
        {
            if (person == null || person.kto != "TRENER" || person.teksty == null || person.klipy == null) continue;
            for (int i = 0; i < Math.Min(person.teksty.Length, person.klipy.Length); i++)
                if ((person.teksty[i] ?? "").Trim() == text && person.klipy[i] == source.clip) return true;
        }
        return false;
    }
    static bool TenActorsOnFireSeats()
    {
        var seats = scene.GetComponentsInChildren<BraxObozMiejsceOgniska>(true);
        if (seats.Length != 10) return false;
        for (int i = 0; i < 10; i++)
        {
            var motion = league.RuchSceny(i); var seat = seats.SingleOrDefault(s => s.numer == i);
            var hips = motion?.Kosc("mixamorigHips");
            if (!seat || !seat.miejsce || !hips || !motion.MaNocleg) return false;
            var offset = hips.position - seat.miejsce.transform.position;
            if (Vector3.ProjectOnPlane(offset, seat.transform.up).magnitude > .8f * K || Mathf.Abs(Vector3.Dot(offset, seat.transform.up)) > .85f * K) return false;
        }
        return true;
    }

    static void DriveDay()
    {
        if (BraxObozPlan.Dzien != lastDay || BraxObozPlan.Oboz != lastCamp)
        {
            transitionDay = lastDay; transitionAt = Time.time; lastDay = BraxObozPlan.Dzien; lastCamp = BraxObozPlan.Oboz;
            activeStation = null; activeVenue = null; venueEntryStep = 0; StopNavigation();
        }
        if (transitionDay > 0)
        {
            if (clock && clock.Godzina <= 5.05f && !BraxObozPlan.PoranekZakonczony)
            {
                var d = report.days.Single(x => x.day == transitionDay); d.nextMorningAtFive = true; ValidateDay(d);
                report.completedDays = report.days.Count(x => x.status == "pass");
                report.fullDayCompleted = report.completedDays >= 1;
                report.fullCampCompleted = report.requestedDays == 7 && report.completedDays == 7;
                Capture("next-morning", "05-00-after-day-" + transitionDay, 1280, 720, DayTargets("SenPoranny"));
                if (transitionDay == report.requestedDays)
                { dayScopeDone = true; mode = "wait-camera-morning"; Mark("day-scenario", "pass", "Completed requested days through actual sleep and next 05:00"); }
                transitionDay = 0; Save(); return;
            }
            if (Time.time - transitionAt > 30f) Finish("failed", "Day changed without presenting the next 05:00 morning");
            return;
        }
        if (dayScopeDone || !BraxObozPlan.PoranekZakonczony) { StopNavigation(); return; }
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
                if (!HoldForHud("result-day-" + BraxObozPlan.Dzien + "-" + Read<int>(fight, "numerSparingu") + "-" + Read<int>(fight, "przeciwnik"))) return;
                fight.Zakoncz(); activeVenue = null; venueEntryStep = 0; return;
            }
            if (Time.time >= nextInput) { nextInput = Time.time + .45f; fight.Nacisniety((attackIndex++ % 3) == 0 ? BraxObozPrzyciski.K1 : BraxObozPrzyciski.P1); }
            return;
        }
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
        if (meal.PosilekDniaTrwa)
        {
            StopNavigation();
            if (Time.time >= nextInput)
            {
                nextInput = Time.time + .25f;
                if (!meal.SprobujZjesc()) meal.SprobujWypic();
            }
            return;
        }
        if (league.ScenaDnia || league.ZbiorkaTrwa || player.seat) { StopNavigation(); return; }
        if (BraxObozPlan.TablicaCzeka || BraxObozPlan.WerdyktyCzekaja)
        {
            if (!BraxObozTablica.Otwarta)
            {
                if (MoveTo(board.transform.position - board.transform.forward * (2.3f * K), 1f)) board.Wykonaj(player.transform.position);
            }
            else
            {
                StopNavigation();
                if (!HoldForHud("board-day-" + BraxObozPlan.Dzien + (BraxObozPlan.WerdyktyCzekaja ? "-verdicts" : "-tasks"))) return;
                bool verdicts = BraxObozPlan.WerdyktyCzekaja;
                bool accepted = verdicts ? board.PotwierdzWerdykty() : board.PotwierdzDzien();
                if (!accepted) throw new InvalidOperationException("The opened production board rejected the permitted acknowledgement");
                // Receiving the verdict keeps the real board open for reading.
                // Close through the same X-button handler before the next phase.
                if (verdicts) board.Zamknij();
            }
            return;
        }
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
            if (!activeStation || activeTask != task)
            {
                activeTask = task;
                activeStation = scene.GetComponentsInChildren<BraxObozTrainingStation>(true).Where(s => TaskFor(s) == task)
                    .OrderBy(s => (s.transform.position - player.transform.position).sqrMagnitude).FirstOrDefault();
                if (!activeStation) throw new InvalidOperationException("No real station for " + task);
                StopNavigation();
            }
            var at = activeStation.maPunktSprzetu ? activeStation.punktSprzetu : activeStation.transform.position;
            if (MoveTo(at - activeStation.kierunekSprzetu.normalized * (.95f * K), .9f))
            { if (!string.IsNullOrEmpty(activeStation.Kontekst(player.transform.position))) activeStation.Wykonaj(player.transform.position); }
            return;
        }
        activeStation = null; StopNavigation();
    }
    static int inputSide, attackIndex;
    static P TaskFor(BraxObozTrainingStation station)
    {
        switch (BraxObozTrainingStation.Program(station.label).ruch)
        { case "KETTLEBELL": return P.Kettle; case "PORECZE": return P.Porecze; case "BRZUSZKI": return P.Brzuszki; case "ROWER": return P.Rower;
          case "FALE": return P.Fale; case "STOPIEN": return P.Stopien; case "ROZGRZEWKA": return P.Rozgrzewka; default: return P.Plan; }
    }
    static void ValidateDay(Day d)
    {
        Require(d.morning && d.board && d.campfire && d.nextMorningAtFive, "day-" + d.day + "-gates", "Morning, actual results, board, fire and sleep in order");
        Require(d.laps.All(x => x == 1) && d.heats.All(h => h.observedActive && h.completed) && d.heats.Select(h => h.athletes.Length).SequenceEqual(new[] { 4, 4, 2 }), "day-" + d.day + "-race", "All three real heats and ten finishers");
        Require(d.meals.All(x => x == 7), "day-" + d.day + "-meals", "Thirty persistent meal acknowledgements from the meal adapter");
        Require(d.nightObserved && d.seatedAtFire && d.wakeVoice && d.fireVoice, "day-" + d.day + "-presentation", "Night, ten seated actors, wake and campfire audio observed");
        if (d.day <= 5) Require(d.tasks.All(x => x == 5) && d.sparrings.All(x => x == 2) && d.actualBouts == 10,
            "day-" + d.day + "-assignments", "Five completed tasks and two real sparrings per athlete");
        else Require(d.tournamentBouts == (d.day == 6 ? 20 : 7), "day-" + d.day + "-tournament", "Actual completed tournament fixtures");
        if (d.day == 7) Require(report.tournamentBouts == 27 && report.finalPlaces.OrderBy(x => x).SequenceEqual(Enumerable.Range(1, 10)), "complete-tournament", "27 real bouts and unique places 1–10");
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
        BraxGrafika.Ustaw(originalQuality); InventoryMenuTextures();
        Require(report.quality.All(x => x.mipLimit == 0), "camp-mip-after-presets", "Observed in Editor after four frames; this is not an Android device claim");
        BuildCameraCases(); mode = "cameras"; cameraAt = Time.time;
    }
    static void RecordQuality(string preset, int frames)
    { report.quality.Add(new Quality { preset = preset, waitedFrames = frames, platform = Application.platform.ToString(), mobile = Application.isMobilePlatform,
        mipLimit = QualitySettings.globalTextureMipmapLimit, streaming = QualitySettings.streamingMipmapsActive }); }
    static void InventoryMenuTextures()
    {
        foreach (var product in meal.dania.Concat(meal.napoje))
        {
        if (product.miniatura)
        {
            string path = AssetDatabase.GetAssetPath(product.miniatura);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            report.menuTextures.Add(new TextureInfo { product = product.nazwa, property = "menu-thumbnail", thumbnail = true,
                asset = path, format = product.miniatura.format.ToString(), width = product.miniatura.width, height = product.miniatura.height,
                mipCount = product.miniatura.mipmapCount, streaming = product.miniatura.streamingMipmaps,
                importerKnown = importer != null, sRgbTexture = importer != null && importer.sRGBTexture });
            Require(importer != null && importer.sRGBTexture, "menu-thumbnail-srgb-" + product.nazwa, "Observed TextureImporter for the imported product thumbnail: " + path);
        }
        else Require(false, "menu-thumbnail-" + product.nazwa, "The imported product has no thumbnail");
        foreach (var renderer in product.model.GetComponentsInChildren<Renderer>(true))
        foreach (var material in renderer.sharedMaterials.Where(m => m))
        foreach (var property in material.GetTexturePropertyNames())
        {
            var texture = material.GetTexture(property) as Texture2D; if (!texture) continue;
            string path = AssetDatabase.GetAssetPath(texture);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            report.menuTextures.Add(new TextureInfo { product = product.nazwa, material = material.name, property = property,
                asset = path, format = texture.format.ToString(), width = texture.width, height = texture.height,
                mipCount = texture.mipmapCount, streaming = texture.streamingMipmaps,
                importerKnown = importer != null, sRgbTexture = importer != null && importer.sRGBTexture });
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
        apparatus.Add(new Apparatus { id = "pads", kind = "Tarcze", pads = pads, approach = pads.tarcze.punktBraxa });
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
                    accepted = a.bag.tryb == BraxObozWahadlo.Tryb.Uniki && a.bag.Unik((inputSide++ & 1) == 0 ? -1 : 1);
                    if (!accepted) accepted = a.bag.Uderz();
                }
                else if (a.pads) { for (int i = 0; i < 2; i++) if (a.pads.tarcze.GotowaDoCiosu(i)) { accepted = a.pads.tarcze.Uderz(i); break; } }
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
        if (report != null) { report.status = status; report.failure = detail; Save(); }
        SessionState.SetString(Session + ".result", status);
        if (player) player.MoveInput("0,0");
        if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode(); else RestoreAndExit();
    }
    static void RestoreAndExit()
    {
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
