using System;
using System.IO;
using System.Linq;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Braxhorn.Arrival;
using Stopwatch = System.Diagnostics.Stopwatch;

// Dedicated offline cinematic project. No game scenes or Player build are used.
public static class BraxhornArrivalCapture
{
    const int Width = 1280, Height = 720, Fps = 24, Frames = 60 * Fps;
    static Camera camera;
    static ArrivalDirector director;
    static ArrivalCast cast;
    static RenderTexture target;
    static Texture2D pixels;
    static string output;
    static int frame;
    static DateTime started;
    static bool finished;
    static bool keyframes;
    static float[] sampleTimes;
    static StreamWriter frameTimes, frameMetrics;
    static Receipt receipt;
    static int TotalFrames => sampleTimes.Length;

    [Serializable]
    sealed class Receipt
    {
        public string engine, sourceCommit, graphicsDevice, graphicsDeviceType, renderedUtc;
        public int width, height, fps, frameCount, renderers, msaa, processorCount, memoryMb;
        public float duration;
        public string captureMode;
        public float[] sourceTimes;
        public bool playerBuild = false;
        public string[] fighters = { "BRAX", "NYXA", "VEXA", "KROV", "BEAR", "NINA", "DANNY", "BOSS" };
        public string scope = "Separate preliminary arrival cinematic, original source models; new film luggage and choreography.";
    }

    public static void Run()
    {
        try
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../arrival-render"));
            Directory.CreateDirectory(Path.Combine(output, "frames"));
            string[] args = Environment.GetCommandLineArgs();
            int modeIndex = Array.IndexOf(args, "-arrivalMode");
            string mode = modeIndex >= 0 && modeIndex + 1 < args.Length ? args[modeIndex + 1] : "keyframes";
            if (mode != "keyframes" && mode != "movie") throw new ArgumentException("Unknown arrivalMode: " + mode);
            keyframes = mode == "keyframes";
            sampleTimes = keyframes ? new[] { 0f, 1f / Fps, 10f, 29f, 56f }
                : Enumerable.Range(0, Frames).Select(i => i / (float)Fps).ToArray();
            Debug.Log("BRAXHORN_ARRIVAL_DEVICE type=" + SystemInfo.graphicsDeviceType + " name=" + SystemInfo.graphicsDeviceName + " mode=" + mode);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("A real Unity graphics device is required for the film; remove -nographics.");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("BRAXHORN — isolated arrival film").transform;
            ConfigureLighting();
            camera = new GameObject("Film camera").AddComponent<Camera>();
            // Every movie frame is rendered explicitly. Avoid an additional automatic camera draw.
            camera.enabled = false;
            camera.tag = "MainCamera";
            camera.nearClipPlane = .12f;
            camera.farClipPlane = 550;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.aspect = Width / (float)Height;
            camera.useOcclusionCulling = false;
            var environment = ArrivalEnvironment.Create(root);
            director = new ArrivalDirector(root, camera, environment);
            cast = ArrivalCast.Create(root, director);
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
            {
                if (r.sharedMaterials.Any(m => !m || !m.shader || !m.shader.isSupported))
                    throw new InvalidOperationException("Missing or unsupported original material: " + r.name);
                var skin = r as SkinnedMeshRenderer;
                if (skin)
                {
                    skin.updateWhenOffscreen = true;
                    skin.ResetLocalBounds();
                }
            }
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            { antiAliasing = 4, name = "Arrival film frame" };
            if (!target.Create()) throw new InvalidOperationException("Unity could not create the recording render texture.");
            pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            camera.targetTexture = target;
            started = DateTime.UtcNow;
            frame = 0;
            finished = false;
            frameTimes = new StreamWriter(Path.Combine(output, "frame-times.csv"), false);
            frameTimes.WriteLine("file,timeSeconds"); frameTimes.Flush();
            frameMetrics = new StreamWriter(Path.Combine(output, "frame-metrics.csv"), false);
            frameMetrics.WriteLine("frame,timeSeconds,sampleMs,renderMs,readbackMs,encodeMs,writeMs,totalMs,cpuSeconds,rssBytes"); frameMetrics.Flush();
            receipt = new Receipt
            {
                engine = Application.unityVersion,
                sourceCommit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "local",
                graphicsDevice = SystemInfo.graphicsDeviceName,
                graphicsDeviceType = SystemInfo.graphicsDeviceType.ToString(), msaa = target.antiAliasing,
                renderedUtc = started.ToString("o"), width = Width, height = Height,
                fps = Fps, frameCount = TotalFrames, duration = keyframes ? 0 : Frames / (float)Fps,
                captureMode = mode, sourceTimes = keyframes ? sampleTimes : Array.Empty<float>(), renderers = renderers.Length,
                processorCount = SystemInfo.processorCount, memoryMb = SystemInfo.systemMemorySize
            };
            File.WriteAllText(Path.Combine(output, "render-start.json"), JsonUtility.ToJson(receipt, true));
            // The first saved frame performs any first-use shader work. Do not spend four
            // unobserved duplicate renders before saving or reporting the first useful image.
            Debug.Log("BRAXHORN_ARRIVAL_START engine=" + Application.unityVersion + " gpu=" + SystemInfo.graphicsDeviceName + " frames=" + TotalFrames + " mode=" + mode);
            EditorApplication.update += CaptureFrame;
            EditorApplication.QueuePlayerLoopUpdate();
        }
        catch (Exception error) { Fail(error); }
    }

    static void ConfigureLighting()
    {
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 100;
        QualitySettings.shadowCascades = 4;
        QualitySettings.lodBias = 2;
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.globalTextureMipmapLimit = 0;
        QualitySettings.streamingMipmapsActive = false;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.67f, .74f, .83f);
        RenderSettings.ambientEquatorColor = new Color(.51f, .53f, .56f);
        RenderSettings.ambientGroundColor = new Color(.30f, .32f, .28f);
        RenderSettings.ambientIntensity = 1;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.63f, .72f, .79f);
        RenderSettings.fogDensity = .0015f;
        var sun = new GameObject("Afternoon sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1, .91f, .79f);
        sun.intensity = 1.15f;
        sun.transform.rotation = Quaternion.Euler(34, -38, 0);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .75f;
        sun.shadowBias = .025f;
        sun.shadowNormalBias = .15f;
        RenderSettings.sun = sun;
        var shader = Shader.Find("Skybox/Procedural");
        if (shader)
        {
            var sky = new Material(shader);
            sky.SetFloat("_SunSize", .035f);
            sky.SetFloat("_AtmosphereThickness", .95f);
            sky.SetFloat("_Exposure", 1.05f);
            RenderSettings.skybox = sky;
        }
    }

    static void Sample(float time)
    {
        director.Sample(time);
        cast.Sample(time);
        Physics.SyncTransforms();
    }

    static void CaptureFrame()
    {
        if (finished) return;
        try
        {
            float time = sampleTimes[frame];
            bool detail = keyframes || frame < 3 || frame % 24 == 0;
            var total = Stopwatch.StartNew();
            var stage = Stopwatch.StartNew();
            if (detail) Debug.Log("BRAXHORN_ARRIVAL_SAMPLE_BEGIN frame=" + frame + " time=" + F(time));
            Sample(time);
            double sampleMs = stage.Elapsed.TotalMilliseconds; stage.Restart();
            if (detail) Debug.Log("BRAXHORN_ARRIVAL_RENDER_BEGIN frame=" + frame + " sampleMs=" + F(sampleMs));
            camera.Render();
            double renderMs = stage.Elapsed.TotalMilliseconds; stage.Restart();
            if (detail) Debug.Log("BRAXHORN_ARRIVAL_RENDER_END frame=" + frame + " renderMs=" + F(renderMs));
            var previous = RenderTexture.active;
            byte[] png;
            double readbackMs, encodeMs, writeMs;
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                // Encode the CPU readback directly; this texture is never drawn again.
                readbackMs = stage.Elapsed.TotalMilliseconds; stage.Restart();
                if (detail) Debug.Log("BRAXHORN_ARRIVAL_READBACK_END frame=" + frame + " readbackMs=" + F(readbackMs));
                png = pixels.EncodeToPNG();
                encodeMs = stage.Elapsed.TotalMilliseconds; stage.Restart();
                string filename = frame.ToString("D5") + ".png";
                File.WriteAllBytes(Path.Combine(output, "frames", filename), png);
                writeMs = stage.Elapsed.TotalMilliseconds;
                frameTimes.WriteLine(filename + "," + F(time)); frameTimes.Flush();
            }
            finally { RenderTexture.active = previous; }
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
            {
                frameMetrics.WriteLine(string.Join(",", frame.ToString(), F(time), F(sampleMs), F(renderMs), F(readbackMs), F(encodeMs), F(writeMs), F(total.Elapsed.TotalMilliseconds), F(process.TotalProcessorTime.TotalSeconds), process.WorkingSet64.ToString(CultureInfo.InvariantCulture)));
                frameMetrics.Flush();
            }
            frame++;
            File.WriteAllText(Path.Combine(output, "render-progress.json"), "{\"captureMode\":\"" + receipt.captureMode + "\",\"savedFrames\":" + frame + ",\"totalFrames\":" + TotalFrames + ",\"sourceTime\":" + F(time) + ",\"elapsedSeconds\":" + F((DateTime.UtcNow - started).TotalSeconds) + "}");
            if (detail || frame % 24 == 0)
                Debug.Log("BRAXHORN_ARRIVAL_FRAME " + frame + "/" + TotalFrames + " sourceTime=" + F(time) + " frameMs=" + F(total.Elapsed.TotalMilliseconds) + " elapsed=" + F((DateTime.UtcNow - started).TotalSeconds));
            if (frame < TotalFrames) { EditorApplication.QueuePlayerLoopUpdate(); return; }
            File.WriteAllText(Path.Combine(output, keyframes ? "keyframes-complete.json" : "render-complete.json"), JsonUtility.ToJson(receipt, true));
            Debug.Log("BRAXHORN_ARRIVAL_COMPLETE frames=" + frame + " mode=" + receipt.captureMode + " playerBuild=false");
            Cleanup();
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Fail(error); }
    }

    static string F(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    static void Fail(Exception error)
    {
        Debug.LogException(error);
        if (!string.IsNullOrEmpty(output)) File.WriteAllText(Path.Combine(output, "render-error.txt"), error.ToString());
        Cleanup();
        EditorApplication.Exit(1);
    }

    static void Cleanup()
    {
        finished = true;
        EditorApplication.update -= CaptureFrame;
        frameTimes?.Dispose(); frameTimes = null;
        frameMetrics?.Dispose(); frameMetrics = null;
        if (camera) camera.targetTexture = null;
        if (target) { target.Release(); Object.DestroyImmediate(target); }
        if (pixels) Object.DestroyImmediate(pixels);
    }
}
