using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Braxhorn.Arrival;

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

    [Serializable]
    sealed class Receipt
    {
        public string engine, sourceCommit, graphicsDevice, graphicsDeviceType, renderedUtc;
        public int width, height, fps, frameCount, renderers, msaa;
        public float duration;
        public bool playerBuild = false;
        public string[] fighters = { "BRAX", "NYXA", "VEXA", "KROV", "BEAR", "NINA", "DANNY", "BOSS" };
        public string scope = "Separate preliminary arrival cinematic, original source models; new film luggage and choreography.";
    }

    public static void Run()
    {
        try
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("A real Unity graphics device is required for the film; remove -nographics.");
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../arrival-render"));
            Directory.CreateDirectory(Path.Combine(output, "frames"));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("BRAXHORN — isolated arrival film").transform;
            ConfigureLighting();
            camera = new GameObject("Film camera").AddComponent<Camera>();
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
                if (skin) skin.updateWhenOffscreen = true;
            }
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32)
            { antiAliasing = 4, name = "Arrival film frame" };
            if (!target.Create()) throw new InvalidOperationException("Unity could not create the recording render texture.");
            pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false, false);
            camera.targetTexture = target;
            started = DateTime.UtcNow;
            frame = 0;
            finished = false;
            Sample(0);
            // Warm renderer/shaders before the first saved frame.
            for (int i = 0; i < 4; i++) camera.Render();
            File.WriteAllText(Path.Combine(output, "render-start.json"), JsonUtility.ToJson(new Receipt
            {
                engine = Application.unityVersion,
                sourceCommit = Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "local",
                graphicsDevice = SystemInfo.graphicsDeviceName,
                graphicsDeviceType = SystemInfo.graphicsDeviceType.ToString(), msaa = target.antiAliasing,
                renderedUtc = started.ToString("o"), width = Width, height = Height,
                fps = Fps, frameCount = Frames, duration = Frames / (float)Fps,
                renderers = renderers.Length
            }, true));
            Debug.Log("BRAXHORN_ARRIVAL_START engine=" + Application.unityVersion + " gpu=" + SystemInfo.graphicsDeviceName + " frames=" + Frames);
            EditorApplication.update += CaptureFrame;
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
            Sample(frame / (float)Fps);
            camera.Render();
            var previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                pixels.Apply(false, false);
                File.WriteAllBytes(Path.Combine(output, "frames", frame.ToString("D5") + ".png"), pixels.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; }
            frame++;
            if (frame % 120 == 0)
                Debug.Log("BRAXHORN_ARRIVAL_FRAME " + frame + "/" + Frames + " elapsed=" + (DateTime.UtcNow - started).TotalSeconds.ToString("F1"));
            if (frame < Frames) return;
            File.Copy(Path.Combine(output, "render-start.json"), Path.Combine(output, "render-complete.json"), true);
            Debug.Log("BRAXHORN_ARRIVAL_COMPLETE frames=" + frame + " playerBuild=false");
            Cleanup();
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Fail(error); }
    }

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
        if (camera) camera.targetTexture = null;
        if (target) { target.Release(); Object.DestroyImmediate(target); }
        if (pixels) Object.DestroyImmediate(pixels);
    }
}
