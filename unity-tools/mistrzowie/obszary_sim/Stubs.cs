// Headless policy test. Time, the scene backend and memory readings are synthetic.
// Link the actual Update, acquisition/release coroutines and distant-view callbacks.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public class Object { public static implicit operator bool(Object o) => o != null; }
    public class Transform : Object { public Vector3 position; public Transform parent; }
    public class GameObject : Object
    {
        public Scene scene;
        public bool activeInHierarchy = true;
        public MeshRenderer[] meshes = Array.Empty<MeshRenderer>();
        public void GetComponentsInChildren(bool includeInactive, List<MeshRenderer> target)
        {
            target.Clear();
            foreach (var mesh in meshes)
                if (includeInactive || mesh.gameObject.activeInHierarchy) target.Add(mesh);
        }
        public GameObject(string name="") {}
        public T AddComponent<T>() where T:new() => new T();
    }
    public class MonoBehaviour : Object
    {
        public Transform transform = new Transform();
        public GameObject gameObject = new GameObject();
        public static BraxGymPlayer player;
        public bool isActiveAndEnabled = true;
        public object component;
        public T GetComponent<T>() where T:class => component as T;
        public bool TryGetComponent<T>(out T target) where T:class { target=component as T; return target!=null; }
        protected static T[] FindObjectsByType<T>(FindObjectsSortMode mode) => Array.Empty<T>();
        protected static void DontDestroyOnLoad(GameObject g) {}
        protected static T FindAnyObjectByType<T>() where T : class => player as T;
        protected static void StartCoroutine(IEnumerator it)
        {
            while (it.MoveNext()) if (it.Current is IEnumerator next) StartCoroutine(next);
        }
    }
    public class Renderer : Object { public bool enabled = true, forceRenderingOff; }
    public class Mesh : Object { public int vertexCount = 3; }
    public class MeshFilter : Object { public Mesh sharedMesh = new Mesh(); }
    public class MeshRenderer : Renderer
    {
        public GameObject gameObject = new GameObject();
        public Object sharedMaterial = new Object();
        public MeshFilter filter = new MeshFilter();
        public bool TryGetComponent<T>(out T result) where T:class { result = filter as T; return result != null; }
    }
    public class Camera : MonoBehaviour
    {
        public static Camera main = new Camera();
        public static Camera[] allCameras = new[]{main};
        public object targetTexture;
        public float fieldOfView=55f, farClipPlane=220f;
        public int pixelHeight=1080;
    }
    public class Texture { public static ulong currentTextureMemory; }
    public class Texture2D { public static Texture2D whiteTexture; }
    public static class SystemInfo { public static int systemMemorySize = 7393; public static string deviceModel="g86",graphicsDeviceName=""; }
    public enum ThreadPriority { High, BelowNormal }
    public static class Application
    {
        public static ThreadPriority backgroundLoadingPriority;
        public static Action lowMemory;
        public static int targetFrameRate;
        public static bool isMobilePlatform = true;
        public static string identifier;
    }
    public static class Time
    {
        public static float unscaledTime, unscaledDeltaTime;
        public static float realtimeSinceStartup => unscaledTime;
    }
    public static class Resources
    {
        public static object UnloadUnusedAssets() { BraxContent.actions.Add("sweep"); return null; }
    }
    public struct Vector3
    {
        public float x,z;
        public Vector3(float x,float z=0f) { this.x=x; this.z=z; }
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public float sqrMagnitude => x*x+z*z;
        public Vector3 normalized => this/magnitude;
        public static Vector3 zero => default;
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.z*b);
        public static Vector3 operator /(Vector3 a,float b)=>new Vector3(a.x/b,a.z/b);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.z*b.z;
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*t;
    }
    public struct Bounds
    {
        public Vector3 center;
        public float half, hz;
        public Vector3 size=>new Vector3(2*half,2*hz);
        public bool Contains(Vector3 p)=>SqrDistance(p)==0;
        public float SqrDistance(Vector3 p){
            var d=p-center;
            return new Vector3(Math.Max(0, Math.Abs(d.x)-half), Math.Max(0,Math.Abs(d.z)-hz)).sqrMagnitude;
        }
    }
    public static class Mathf
    {
        public static int Abs(int x)=>Math.Abs(x);
        public static float Clamp01(float a) => Math.Clamp(a,0f,1f);
        public static int Clamp(int n,int a,int b) => Math.Clamp(n,a,b);
        public static float Min(float a,float b) => Math.Min(a,b);
        public static int Min(int a,int b) => Math.Min(a,b);
        public static int Max(int a,int b) => Math.Max(a,b);
        public static float Max(float a,float b) => Math.Max(a,b);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static int RoundToInt(float v) => (int)Math.Round(v);
        public static float Lerp(float a,float b,float t) => a+(b-a)*t;
        public static float Sqrt(float n) => MathF.Sqrt(n);
    }
    public class GUIStyle
    {
        public GUIStyle(GUIStyle other) {}
        public TextAnchor alignment;
        public int fontSize;
        public FontStyle fontStyle;
        public GUIStyle normal => this;
        public Color textColor;
    }
    public enum TextAnchor { MiddleCenter }
    public enum FontStyle { Bold }
    public class Color { public static Color black, white; }
    public class Rect { public Rect(float a,float b,float c,float d) {} }
    public static class Screen { public static int width,height; public static void SetResolution(int w,int h,bool full){width=w;height=h;} }
    public class GUI
    {
        public static int depth;
        public static Color color;
        public static GUI skin;
        public GUIStyle label;
        public static void DrawTexture(Rect r,Texture2D t) {}
        public static void Label(Rect r,string s,GUIStyle g) {}
    }
    public static class Debug { public static void Log(string s) {} public static void LogWarning(string s) {} public static void LogError(string s) {} }
}
namespace UnityEngine.Profiling
{
    public static class Profiler
    {
        public static long mb;
        public static long GetTotalReservedMemoryLong() => mb * 1048576;
    }
}
namespace UnityEngine.SceneManagement
{
    public enum LoadSceneMode { Additive }
    public record Scene(string name)
    {
        public bool isLoaded => SceneManager.loaded.Contains(name);
        public bool IsValid() => isLoaded;
        public void GetRootGameObjects(List<GameObject> target)
        {
            target.Clear();
            if (SceneManager.roots.TryGetValue(name, out var group)) target.AddRange(group);
        }
    }
    public static class SceneManager
    {
        public static HashSet<string> loaded = new HashSet<string>();
        public static Dictionary<string, GameObject[]> roots = new Dictionary<string, GameObject[]>();
        public static Action<Scene, LoadSceneMode> sceneLoaded;
        public static Action<Scene> sceneUnloaded;
        public static Scene GetSceneByName(string name) => new Scene(name);
        public static void MoveGameObjectToScene(GameObject g, Scene s) { g.scene = s; }
    }
}
public class BraxGymPlayer : MonoBehaviour { public Renderer body = new Renderer(); public bool vessel; }
public static class BraxStartLog { public static List<string> lines = new List<string>(); public static void Etap(string s,bool b=true) { lines.Add(s); } }
public static class BraxContent
{
    public static List<string> actions = new List<string>();
    public static Dictionary<string,long> weights = new Dictionary<string,long>();
    public static string fail;
    public static bool Available(string name) => weights.ContainsKey(name);
    public static long SceneBytes(string name) => weights[name] * 1048576;
    public class SceneLoad
    {
        public bool Ready => true;
        public bool Failed;
        public void ReleaseFailure() {}
    }
    public static SceneLoad Begin(string name, LoadSceneMode mode)
    {
        actions.Add("+"+name);
        if (name == fail) return new SceneLoad { Failed=true };
        if (!SceneManager.loaded.Add(name)) throw new Exception("Duplicate load "+name);
        SceneManager.sceneLoaded?.Invoke(new Scene(name),mode);
        return new SceneLoad();
    }
    public static IEnumerator Unload(Scene s)
    {
        actions.Add("-"+s.name);
        SceneManager.loaded.Remove(s.name);
        SceneManager.sceneUnloaded?.Invoke(s);
        yield break;
    }
}
