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
    public class GameObject : Object { public Scene scene; }
    public class MonoBehaviour : Object
    {
        public Transform transform = new Transform();
        public GameObject gameObject = new GameObject();
        public static BraxGymPlayer player;
        protected static T FindAnyObjectByType<T>() where T : class => player as T;
        protected static void StartCoroutine(IEnumerator it)
        {
            while (it.MoveNext()) if (it.Current is IEnumerator next) StartCoroutine(next);
        }
    }
    public class Renderer : Object { public bool enabled = true; }
    public class Camera : MonoBehaviour { public static Camera main = new Camera(); }
    public class Texture { public static ulong currentTextureMemory; }
    public class Texture2D { public static Texture2D whiteTexture; }
    public static class SystemInfo { public static int systemMemorySize = 7393; }
    public enum ThreadPriority { High, BelowNormal }
    public static class Application
    {
        public static ThreadPriority backgroundLoadingPriority;
        public static Action lowMemory;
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
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*t;
    }
    public struct Bounds
    {
        public Vector3 center;
        public float half, hz;
        public bool Contains(Vector3 p)=>SqrDistance(p)==0;
        public float SqrDistance(Vector3 p){
            var d=p-center;
            return new Vector3(Math.Max(0, Math.Abs(d.x)-half), Math.Max(0,Math.Abs(d.z)-hz)).sqrMagnitude;
        }
    }
    public static class Mathf
    {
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
    public static class Screen { public static int width,height; }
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
    }
    public static class SceneManager
    {
        public static HashSet<string> loaded = new HashSet<string>();
        public static Action<Scene, LoadSceneMode> sceneLoaded;
        public static Action<Scene> sceneUnloaded;
        public static Scene GetSceneByName(string name) => new Scene(name);
        public static void MoveGameObjectToScene(GameObject g, Scene s) { g.scene = s; }
    }
}
public class BraxGymPlayer : MonoBehaviour { public Renderer body = new Renderer(); public bool vessel; }
public static class BraxStartLog { public static List<string> lines = new List<string>(); public static void Etap(string s,bool b) { lines.Add(s); } }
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
