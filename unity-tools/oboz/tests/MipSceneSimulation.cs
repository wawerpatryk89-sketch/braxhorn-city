// Executes the actual common and camp graphics controllers. Engine boundaries
// record quality writes and model Unity's destroyed-object truthiness; no
// texture upload, GPU memory, scene rendering or Unity compilation is claimed.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        internal static readonly List<Object> objects = new List<Object>();
        internal bool destroyed;
        public static implicit operator bool(Object value) => value is not null && !value.destroyed;
        public static void DontDestroyOnLoad(Object value) { }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode) where T : Object =>
            objects.OfType<T>().Where(value => value).ToArray();
        // Simulates a native object disappearing without its managed disable
        // callback, so the common controller must release a fake-null owner.
        public static void DestroyNativeOnly(Object value) => value.destroyed = true;
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.components.OfType<T>().FirstOrDefault();
    }
    public class MonoBehaviour : Component { public bool enabled = true; }
    public class GameObject : Object
    {
        public readonly Transform transform = new Transform();
        internal readonly List<Component> components = new List<Component>();
        public GameObject(string name) { transform.gameObject = this; }
        public T AddComponent<T>() where T : Component, new()
        {
            var value = new T { gameObject = this }; components.Add(value); objects.Add(value);
            Lifecycle(value, "Awake"); Lifecycle(value, "OnEnable"); return value;
        }
        static void Lifecycle(Component value, string method) => value.GetType().GetMethod(method,
            BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(value, null);
    }
    public class Transform : Component { public Vector3 position; }
    public struct Vector3 { }
    public class Material : Object { public void SetFloat(string name, float value) { } }
    public class Camera : MonoBehaviour
    {
        public static Camera[] allCameras = Array.Empty<Camera>();
        public static Camera main;
        public Object targetTexture;
        public float farClipPlane, nearClipPlane;
    }
    public enum FindObjectsSortMode { None }
    public enum RuntimeInitializeLoadType { BeforeSceneLoad }
    public enum ShadowQuality { Disable, HardOnly, All }
    public enum ShadowResolution { Medium, High, VeryHigh }
    public enum ShadowProjection { StableFit }
    public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
    public enum SkinWeights { TwoBones, FourBones, Unlimited }
    public enum KeyCode { F1, F2, F3 }
    public enum QueryTriggerInteraction { Ignore }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType type) { } }
    public sealed class DefaultExecutionOrderAttribute : Attribute
    { public DefaultExecutionOrderAttribute(int order) { } }
    public static class Application { public static bool isMobilePlatform; public static int targetFrameRate; }
    public sealed class Display
    { public static readonly Display main = new Display(); public int systemWidth = 1280, systemHeight = 720; }
    public static class Screen
    {
        public static int width = 1280, height = 720;
        public static void SetResolution(int w, int h, bool full) { width = w; height = h; }
    }
    public static class SystemInfo
    { public static string deviceModel = "test", graphicsDeviceName = "stub"; public static int systemMemorySize = 8192; }
    public static class Debug { public static void Log(string value) { } }
    public static class Input { public static bool GetKeyDown(KeyCode key) => false; }
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, int> values = new Dictionary<string, int>();
        public static int GetInt(string key, int fallback) => values.TryGetValue(key, out var value) ? value : fallback;
        public static void SetInt(string key, int value) => values[key] = value;
        public static void Save() { }
    }
    public static class Mathf
    {
        public static int Clamp(int value, int lo, int hi) => Math.Clamp(value, lo, hi);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static int RoundToInt(float value) => (int)MathF.Round(value);
        public static int Abs(int value) => Math.Abs(value);
        public static bool Approximately(float a, float b) => MathF.Abs(a - b) < .00001f;
    }
    public static class Physics
    { public static bool CheckSphere(Vector3 p, float radius, int mask, QueryTriggerInteraction triggers) => false; }
    public static class QualitySettings
    {
        static int mip;
        public static readonly List<int> writes = new List<int>();
        public static int globalTextureMipmapLimit
        { get => mip; set { writes.Add(value); mip = value; } }
        public static ShadowQuality shadows;
        public static ShadowResolution shadowResolution;
        public static ShadowProjection shadowProjection;
        public static AnisotropicFiltering anisotropicFiltering;
        public static SkinWeights skinWeights;
        public static float shadowDistance, lodBias;
        public static int pixelLightCount, shadowCascades, antiAliasing, vSyncCount;
        public static bool realtimeReflectionProbes, softParticles;
    }
}
namespace UnityEngine.SceneManagement
{
    public struct Scene { }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager
    {
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
        public static void Load(LoadSceneMode mode) => sceneLoaded?.Invoke(new Scene(), mode);
    }
}
public static class BraxProfilTelefonu
{ public static int Domyslny() => 2; public static string Powod => "stub boundary"; }
public sealed class BraxClaudeTrawa : MonoBehaviour { public float zasiegMurawy, zasiegLaki; public Material material; }
public sealed class BraxClaudeKamera : MonoBehaviour { }
public static class BraxObozWalka { public static bool Trwa; }

static class MipSceneSimulation
{
    static int checks;
    static BraxGrafika common;
    static readonly List<BraxObozGrafika> camps = new List<BraxObozGrafika>();
    static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
    static void Call(object instance, string method) => instance.GetType().GetMethod(method,
        BindingFlags.NonPublic | BindingFlags.Instance).Invoke(instance, null);
    static void Tick(int frames = 1)
    {
        for (int i = 0; i < frames; i++)
        {
            Call(common, "LateUpdate");
            foreach (var camp in camps) if (camp && camp.enabled) Call(camp, "LateUpdate");
        }
    }
    static BraxObozGrafika AddCamp()
    { var camp = new GameObject("camp graphics").AddComponent<BraxObozGrafika>(); camps.Add(camp); return camp; }
    static void Disable(BraxObozGrafika camp) { camp.enabled = false; Call(camp, "OnDisable"); }
    static void Enable(BraxObozGrafika camp) { camp.enabled = true; Call(camp, "OnEnable"); }
    static void Mip(int expected, string message) => Check(QualitySettings.globalTextureMipmapLimit == expected, message);
    static void NoWrites(Action action, string message)
    { int before = QualitySettings.writes.Count; action(); Check(QualitySettings.writes.Count == before, message); }
    static void OneWrite(Action action, int expected, string message)
    {
        int before = QualitySettings.writes.Count; action();
        Check(QualitySettings.writes.Count == before + 1 && QualitySettings.writes[^1] == expected, message);
        Mip(expected, message + " (effective value)");
    }
    static void Main()
    {
        Application.isMobilePlatform = true;
        typeof(BraxGrafika).GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        common = UnityEngine.Object.FindObjectsByType<BraxGrafika>(FindObjectsSortMode.None).Single();
        Check(QualitySettings.writes.SequenceEqual(new[] { 1 }), "cold bootstrap retains ordinary Android mip 1");
        foreach (BraxGrafika.Tryb mode in Enum.GetValues<BraxGrafika.Tryb>())
        {
            NoWrites(() => { BraxGrafika.Ustaw(mode); Tick(3); }, "Android presets without owner retain mip 1: " + mode);
            Mip(1, "ordinary Android mode: " + mode);
        }
        BraxObozGrafika first = null;
        OneWrite(() => first = AddCamp(), 0, "first camp activation changes 1 to 0 once");
        UnityEngine.SceneManagement.SceneManager.Load(UnityEngine.SceneManagement.LoadSceneMode.Single);
        NoWrites(() => Tick(4), "scene-loaded shared and camp LateUpdates do not oscillate");
        foreach (BraxGrafika.Tryb mode in Enum.GetValues<BraxGrafika.Tryb>())
        {
            NoWrites(() => { BraxGrafika.Ustaw(mode); Tick(4); }, "active owner survives shared preset reapplication: " + mode);
            Mip(0, "active owner keeps full texture limit: " + mode);
        }
        BraxObozGrafika second = null;
        NoWrites(() => second = AddCamp(), "a second scene owner does not reassign the same mip");
        UnityEngine.SceneManagement.SceneManager.Load(UnityEngine.SceneManagement.LoadSceneMode.Additive);
        NoWrites(() => { Tick(3); Disable(first); Tick(3); }, "additive scene owner survives first scene disabling");
        OneWrite(() => Disable(second), 1, "last scene disabling restores ordinary Android rule once");
        NoWrites(() => { Disable(second); Tick(4); }, "repeated release is idempotent");
        OneWrite(() => Enable(first), 0, "re-enabled scene reacquires full textures");
        NoWrites(() => { Enable(first); Tick(3); }, "duplicate enable does not add a counted ownership leak");
        OneWrite(() => Disable(first), 1, "one disable releases duplicate enable of same owner");

        OneWrite(() => Enable(first), 0, "native-destruction scenario starts with active scene");
        NoWrites(() => Enable(second), "native-destruction scenario has two owners");
        Tick(4); // no quality reapplication remains queued
        UnityEngine.Object.DestroyNativeOnly(first);
        NoWrites(() => Tick(), "fake-null owner is pruned while another live owner remains");
        Mip(0, "remaining live owner keeps full textures after fake-null cleanup");
        UnityEngine.Object.DestroyNativeOnly(second);
        OneWrite(() => Tick(), 1, "last fake-null owner restores mip even after quality batch has ended");
        NoWrites(() =>
        {
            BraxGrafika.UstawPelneTeksturySceny(first, true);
            BraxGrafika.UstawPelneTeksturySceny(null, true);
            Tick(3);
        }, "destroyed and null owners cannot hold full textures");

        var generic = new UnityEngine.Object();
        OneWrite(() => BraxGrafika.UstawPelneTeksturySceny(generic, true), 0, "generic owner uses common API without scene-type coupling");
        NoWrites(() => BraxGrafika.UstawPelneTeksturySceny(new UnityEngine.Object(), false), "unknown release cannot remove an existing owner");
        OneWrite(() => BraxGrafika.UstawPelneTeksturySceny(generic, false), 1, "generic owner release restores Android default");

        Application.isMobilePlatform = false;
        NoWrites(() => { BraxGrafika.Ustaw(BraxGrafika.Tryb.Niska); Tick(3); }, "desktop low retains ordinary mip 1");
        OneWrite(() => { BraxGrafika.Ustaw(BraxGrafika.Tryb.Srednia); Tick(3); }, 0, "desktop medium retains ordinary mip 0");
        NoWrites(() => { BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka); Tick(3); }, "desktop high retains ordinary mip 0");
        OneWrite(() => { BraxGrafika.Ustaw(BraxGrafika.Tryb.Niska); Tick(3); }, 1, "desktop low can still return to mip 1");
        OneWrite(() => BraxGrafika.UstawPelneTeksturySceny(generic, true), 0, "scene full textures also override desktop low");
        NoWrites(() => { BraxGrafika.Ustaw(BraxGrafika.Tryb.Wysoka); Tick(3); }, "ordinary mode is updated while owner remains active");
        NoWrites(() => BraxGrafika.UstawPelneTeksturySceny(generic, false), "release restores latest high preset, not stale low preset");
        Mip(0, "latest desktop high mode remains effective");
        NoWrites(() => BraxGrafika.UstawPelneTeksturySceny(generic, true), "registering at already-full quality needs no write");
        NoWrites(() => { BraxGrafika.Ustaw(BraxGrafika.Tryb.Niska); Tick(3); }, "latest low preset is retained without oscillating active full quality");
        OneWrite(() => BraxGrafika.UstawPelneTeksturySceny(generic, false), 1, "release restores latest low preset once");

        Console.WriteLine("MIP_SCENE_SIMULATION PASS checks=" + checks + " mipWrites=" + QualitySettings.writes.Count);
    }
}
