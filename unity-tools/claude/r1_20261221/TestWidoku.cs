// Próba sześciu rzeczywistych skryptów w izolacji. Symulujemy tylko wywoływane API.
// Nie mierzy czasu GPU, pamięci na telefonie ani wyglądu klatki.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Obszar = BraxObszary.Obszar;
using Tryb = BraxGrafika.Tryb;

namespace UnityEngine
{
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) {} }
    public class RequireComponent : Attribute { public RequireComponent(Type t) {} }
    public class DisallowMultipleComponent : Attribute {}
    public enum RuntimeInitializeLoadType { BeforeSceneLoad }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) {} }
    public enum KeyCode { F1,F2,F3 }
    public enum FindObjectsSortMode { None }
    public enum ThreadPriority { High, BelowNormal }
    public enum ShadowQuality { Disable, All }
    public enum ShadowResolution { Low, High, VeryHigh }
    public enum ShadowProjection { StableFit }
    public enum AnisotropicFiltering { Enable, ForceEnable }
    public enum SkinWeights { TwoBones, FourBones }
    public static class Debug { public static void Log(string s) {} public static void LogWarning(string s) {} public static void LogError(string s) {} }
    public static class Time { public static float unscaledTime, realtimeSinceStartup, unscaledDeltaTime = .1f; }
    public static class PlayerPrefs
    {
        public static int zapis=2, odczyty, zapisy;
        public static int GetInt(string key,int brak) { odczyty++; return zapis; }
        public static void SetInt(string key,int value) { zapisy++; zapis=value; }
        public static void Save() {}
    }
    public static class Application
    {
        public static bool isMobilePlatform=true;
        public static int targetFrameRate;
        public static ThreadPriority backgroundLoadingPriority;
        public static Action lowMemory;
        public static bool CanStreamedLevelBeLoaded(string s)=>s!="brak";
    }
    public static class SystemInfo { public static string deviceModel="Edge 60 Pro", graphicsDeviceName="Adreno 740"; public static int systemMemorySize=12288; }
    public static class QualitySettings
    {
        public static ShadowQuality shadows;
        public static ShadowResolution shadowResolution;
        public static ShadowProjection shadowProjection;
        public static AnisotropicFiltering anisotropicFiltering;
        public static SkinWeights skinWeights;
        public static int globalTextureMipmapLimit, vSyncCount, shadowCascades, pixelLightCount, antiAliasing;
        public static bool softParticles, realtimeReflectionProbes;
        public static float lodBias, shadowDistance;
    }
    public static class Input { public static bool GetKeyDown(KeyCode k)=>false; }
    public class Display { public static Display main=new Display(); public int systemWidth=1080,systemHeight=1920; }
    public static class Screen { public static int width=1080,height=1920; public static void SetResolution(int x,int y,bool t) {width=x;height=y;} }
    public static class Mathf
    {
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static float Abs(float a)=>Math.Abs(a);
        public static float Pow(float a,float b)=>(float)Math.Pow(a,b);
        public static float Sqrt(float a)=>(float)Math.Sqrt(a);
        public static int Clamp(int n,int a,int b)=>Math.Clamp(n,a,b);
        public static int RoundToInt(float a)=>(int)Math.Round(a);
    }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero=>default;
        public static Vector3 forward=>new Vector3(0,0,1);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float k)=>new Vector3(a.x*k,a.y*k,a.z*k);
        public static Vector3 operator /(Vector3 a,float k)=>a*(1/k);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public float sqrMagnitude=>Dot(this,this);
        public float magnitude=>Mathf.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>0 ? this/magnitude : zero;
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*t;
    }
    public struct Ray
    {
        public Vector3 origin,direction;
        public Ray(Vector3 a,Vector3 b){origin=a;direction=b.normalized;}
    }
    public struct Bounds
    {
        public Vector3 min,max;
        public Bounds(Vector3 c,Vector3 s){min=c-s*.5f;max=c+s*.5f;}
        public Vector3 size=>max-min;
        public Vector3 ClosestPoint(Vector3 p)=>new Vector3(Math.Clamp(p.x,min.x,max.x),Math.Clamp(p.y,min.y,max.y),Math.Clamp(p.z,min.z,max.z));
        public bool Contains(Vector3 p)=>SqrDistance(p)==0f;
        public float SqrDistance(Vector3 p)=>(ClosestPoint(p)-p).sqrMagnitude;
        public bool IntersectRay(Ray r,out float t)=>throw new Exception("Próba stacjonarna nie korzysta z raycastu");
    }
    public class Object
    {
        public static implicit operator bool(Object a)=>a!=null;
        protected static T[] FindObjectsByType<T>(FindObjectsSortMode mode)=>Array.Empty<T>();
        protected static T FindAnyObjectByType<T>() where T:class=>null;
        protected static void DontDestroyOnLoad(Object g) {}
    }
    public class GameObject : Object
    {
        public bool activeInHierarchy=true;
        public Scene scene;
        public readonly Transform transform=new Transform();
        readonly Dictionary<Type,Component> sklad=new Dictionary<Type,Component>();
        public GameObject(string name="") {}
        public T AddComponent<T>() where T:Component,new()
        {
            T t=new T{gameObject=this}; sklad.Add(typeof(T),t); return t;
        }
        public T GetComponent<T>() where T:Component=>sklad.GetValueOrDefault(typeof(T)) as T;
        public void GetComponentsInChildren<T>(bool b,List<T> list) where T:Component
        { list.Clear(); T t=GetComponent<T>(); if(t) list.Add(t); }
    }
    public class Transform : Object { public Vector3 position; public Transform parent; }
    public class Component : Object
    {
        public bool enabled=true;
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public bool isActiveAndEnabled=>enabled&&gameObject.activeInHierarchy;
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T t) where T:Component { t=GetComponent<T>(); return t!=null; }
    }
    public class Camera : Component { public static Camera main; public static Camera[] allCameras; public Object targetTexture; public float farClipPlane; }
    public class Renderer : Component { public bool forceRenderingOff; public Object sharedMaterial; }
    public class MeshRenderer : Renderer {}
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Mesh : Object { public int vertexCount; }
    public class MonoBehaviour : Component
    {
        public Coroutine pending;
        protected Coroutine StartCoroutine(IEnumerator e){pending=new Coroutine{steps=e};e.MoveNext();return pending;}
        protected void StopCoroutine(Coroutine c) {c.stopped=true;}
    }
    public class Coroutine { public bool stopped; public IEnumerator steps; }
    public class WaitForSecondsRealtime { public WaitForSecondsRealtime(float s){} }
    public class AsyncOperation { public int priority; }
    public static class Resources { public static AsyncOperation UnloadUnusedAssets()=>new AsyncOperation(); }
    public class Texture { public static ulong currentTextureMemory,targetTextureMemory,desiredTextureMemory,streamingTexturePendingLoadCount; }
    public static class Texture2D { public static Texture whiteTexture; }
    public enum TextAnchor { MiddleCenter }
    public enum FontStyle { Bold }
    public struct Color { public static Color black,white; public Color(float r,float g,float b,float a){} }
    public struct Rect { public Rect(float x,float y,float w,float h){} }
    public class GUIStyle
    {
        public TextAnchor alignment;
        public int fontSize;
        public FontStyle fontStyle;
        public GUIStyle normal=>this;
        public Color textColor;
        public GUIStyle(GUIStyle b){}
    }
    public class GUI
    {
        public static GUI skin=new GUI();
        public GUIStyle label;
        public static int depth;
        public static Color color;
        public static void DrawTexture(Rect r,Texture t){}
        public static void Label(Rect r,string s,GUIStyle t){}
    }
}
namespace UnityEngine.Profiling { public static class Profiler { public static long bytes; public static long GetTotalReservedMemoryLong()=>bytes; } }
namespace UnityEngine.SceneManagement
{
    public enum LoadSceneMode { Single, Additive }
    public static class SceneUtility { public static string GetScenePathByBuildIndex(int i)=>"Assets/"+SceneManager.names[i]+".unity"; }
    public struct Scene
    {
        public string name;
        public bool isLoaded;
        public GameObject[] objects;
        public int rootCount=>objects?.Length??0;
        public void GetRootGameObjects(List<GameObject> list){list.Clear();list.AddRange(objects);}
        public bool IsValid()=>!string.IsNullOrEmpty(name);
        public override int GetHashCode()=>name?.GetHashCode()??0;
        public override bool Equals(object o)=>o is Scene s && name==s.name;
        public static bool operator ==(Scene a,Scene b)=>a.name==b.name;
        public static bool operator !=(Scene a,Scene b)=>!(a==b);
    }
    public static class SceneManager
    {
        public static string[] names={"BraxhornStart","BraxhornCity"};
        public static int sceneCountInBuildSettings=>names.Length;
        public static Scene GetActiveScene()=>new Scene{name=names[names.Length-1],isLoaded=true};
        public static Action<Scene,LoadSceneMode> sceneLoaded;
        public static Action<Scene> sceneUnloaded;
        public static string zadanie;
        public static bool blad;
        static readonly Dictionary<string,Scene> map=new Dictionary<string,Scene>();
        public static void Otworz(string nazwa,params GameObject[] item)
        {
            var s=new Scene{name=nazwa,objects=item,isLoaded=true};
            map[nazwa]=s; sceneLoaded?.Invoke(s,LoadSceneMode.Additive);
        }
        public static void Zamknij(string nazwa)
        {
            var s=map[nazwa];map.Remove(nazwa);sceneUnloaded?.Invoke(s);
        }
        public static Scene GetSceneByName(string s)=>map.GetValueOrDefault(s);
        public static void MoveGameObjectToScene(GameObject g,Scene s){g.scene=s;}
        public static AsyncOperation LoadSceneAsync(string s, LoadSceneMode mode)
        {
            if(mode!=LoadSceneMode.Additive) throw new Exception("Wyłączono widok główny");
            zadanie=s;
            return blad ? null : new AsyncOperation();
        }
        public static AsyncOperation UnloadSceneAsync(Scene s){Zamknij(s.name);return new AsyncOperation();}
    }
}
public class BraxClaudeTrawa:MonoBehaviour { public float zasiegMurawy,zasiegLaki; }
public class BraxGymPlayer:MonoBehaviour { public Component body,vessel; }
public static class BraxStartTest { public static bool Wylaczony(string t)=>false; }
public static class BraxStartLog { public static void Etap(string s){} }

static class TestWidoku
{
    static int n;
    const BindingFlags inst=BindingFlags.NonPublic|BindingFlags.Instance;
    static void Sprawdz(bool ok,string co){ if(!ok) throw new Exception(co); n++; }
    static object Wywolaj(object o,string metoda,params object[] argumenty)=>
        o.GetType().GetMethod(metoda,inst).Invoke(o,argumenty);
    static BraxGrafika Uruchom(params string[] sceny)
    {
        SceneManager.names=sceny;
        var g=new GameObject().AddComponent<BraxGrafika>();
        typeof(BraxGrafika).GetField("inst",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,g);
        Wywolaj(g,"Awake");
        return g;
    }
    static void Grafika()
    {
        var cam=Camera.main=new GameObject().AddComponent<Camera>();
        var lustro=new GameObject().AddComponent<Camera>(); lustro.targetTexture=new TextureObiekt();lustro.farClipPlane=25;
        Camera.allCameras=new[]{cam,lustro};
        var panorama=cam.gameObject.AddComponent<BraxChampionsZasiegWidzenia>();
        Wywolaj(panorama,"Awake");
        var sala=new GameObject().AddComponent<BraxClaudeZasiegWnetrza>();
        sala.sale=new[]{new Bounds(Vector3.zero,new Vector3(20,10,20))};
        Sprawdz(BraxProfilTelefonu.Domyslny()==2,"telefon powinien sugerować WYSOKĄ");
        var g=Uruchom("BraxhornStart","BraxhornCity","BraxhornCity_Wyspa");
        Sprawdz(BraxGrafika.StartR1 && BraxGrafika.Aktualny==Tryb.Niska && !BraxGrafika.Reczny,"start Android");
        Sprawdz(PlayerPrefs.odczyty==0 && QualitySettings.shadows==ShadowQuality.Disable && QualitySettings.shadowDistance==0,"pominięcie zapisu i cienie");
        Sprawdz(Application.targetFrameRate==30 && QualitySettings.lodBias==.7f && QualitySettings.globalTextureMipmapLimit==1,"profil NISKA");
        Sprawdz(cam.farClipPlane==18000 && lustro.farClipPlane==25,"panorama i lustro");
        Wywolaj(sala,"LateUpdate"); Wywolaj(panorama,"LateUpdate");
        Sprawdz(cam.farClipPlane==60,"zamknięta sala");
        BraxGrafika.Ustaw(Tryb.Srednia);
        Sprawdz(cam.farClipPlane==60 && QualitySettings.shadows==ShadowQuality.All && BraxGrafika.Reczny,"zmiana w sali");
        cam.transform.position=new Vector3(43.9f,5.18f,42.4f);
        Wywolaj(panorama,"LateUpdate");
        Sprawdz(cam.farClipPlane==18000,"wyjście z sali");
        BraxGrafika.Ustaw(Tryb.Wysoka);
        Wywolaj(g,"LateUpdate");Wywolaj(g,"LateUpdate");
        Application.targetFrameRate=45;
        SceneManager.Otworz("BraxhornCity_K_x1_z1"); Wywolaj(g,"LateUpdate");
        Sprawdz(Application.targetFrameRate==45 && BraxGrafika.Aktualny==Tryb.Wysoka,"doczytanie nie resetuje ogranicznika");
        SceneManager.Zamknij("BraxhornCity_K_x1_z1");
        Sprawdz(PlayerPrefs.zapisy==0,"brak zapisu R1");
        Wywolaj(g,"OnDestroy");
        g=Uruchom("BraxhornCity");
        Sprawdz(BraxGrafika.Aktualny==Tryb.Niska && !BraxGrafika.Reczny,"nowa sesja bez ekranu startowego");
        Wywolaj(g,"OnDestroy");
        g=Uruchom("BraxhornStart","BraxhornEstate");
        Sprawdz(!BraxGrafika.StartR1 && BraxGrafika.Aktualny==Tryb.Wysoka && PlayerPrefs.odczyty==1,"inne rejony");
        Wywolaj(g,"OnDestroy");
        Console.WriteLine("Start, preferencje, tryby, sala i panorama OK");
    }
    sealed class TextureObiekt:UnityEngine.Object {}
    static GameObject Fasada()
    {
        var g=new GameObject();
        g.AddComponent<MeshRenderer>().sharedMaterial=new UnityEngine.Object();
        g.AddComponent<MeshFilter>().sharedMesh=new Mesh{vertexCount=1200};
        return g;
    }
    static BraxObszarZDaleka Kopia(string nazwa)
    {
        var g=new GameObject();
        var z=g.AddComponent<BraxObszarZDaleka>();
        z.scena=nazwa;
        z.renderery=new Renderer[]{g.AddComponent<MeshRenderer>()};
        z.renderery[0].enabled=false;
        Wywolaj(z,"OnEnable");
        return z;
    }
    static void Podmiany()
    {
        string s="BraxhornCity_K_x0_z0";
        var z=Kopia(s);
        var r=z.renderery[0];
        Sprawdz(r.enabled,"pierwsza klatka");
        SceneManager.Otworz("BraxhornCity_K_x0_z4",Fasada());
        Sprawdz(r.enabled,"sąsiednia scena nie chowa kopii");
        SceneManager.Otworz(s);
        Sprawdz(r.enabled,"pusta scena");
        SceneManager.Zamknij(s);
        Sprawdz(z.pending.stopped && r.enabled,"rozładowanie w trakcie aktywacji");
        var g=Fasada(); var cel=g.GetComponent<MeshRenderer>();
        g.activeInHierarchy=false;
        SceneManager.Otworz(s,g);
        Sprawdz(r.enabled,"obiekt nieaktywny");
        g.activeInHierarchy=true; cel.enabled=false;
        z.pending.steps.MoveNext();Sprawdz(r.enabled,"wyłączony renderer");
        cel.enabled=true;cel.forceRenderingOff=true;
        z.pending.steps.MoveNext();Sprawdz(r.enabled,"forceRenderingOff");
        cel.forceRenderingOff=false; g.GetComponent<MeshFilter>().sharedMesh.vertexCount=0;
        z.pending.steps.MoveNext();Sprawdz(r.enabled,"brak wierzchołków");
        g.GetComponent<MeshFilter>().sharedMesh.vertexCount=1200;
        z.pending.steps.MoveNext();Sprawdz(!r.enabled,"pełna po Start");
        SceneManager.Zamknij(s);
        Sprawdz(r.enabled,"powrót uproszczonej");
        for(int i=0;i<100;i++)
        {
            SceneManager.Otworz(s,g);Sprawdz(!r.enabled,"przyjęta scena");
            SceneManager.Zamknij(s);Sprawdz(r.enabled,"usunięta scena");
        }
        Wywolaj(z,"OnDisable");
        Console.WriteLine("Kopia od startu, sceny opóźnione, nieaktywne, puste i 100 powrotów OK");
    }
    static Obszar Pole(string nazwa,float x,float z,float x2,float z2,int koszt,int prog=120)=>
        new Obszar{scena="BraxhornCity_"+nazwa,granice=new Bounds{min=new Vector3(x,-2,z),max=new Vector3(x2,30,z2)},
                   kosztMb=koszt,wczytaj=prog,zwolnij=prog+65};
    static void Portowa()
    {
        // Zaokrąglone granice siatek w okolicy startu. Koszty pamięci są wariantami próby.
        var wschod=Pole("K_x0_z0",.1f,.5f,120.8f,148.1f,220);
        var zachod=Pole("K_x-1_z0",-149.6f,.2f,-.1f,141.2f,320);
        var sklep1=Pole("KB_x32_z8",25.7f,-4,38,20.6f,45,150);
        var sklep2=Pole("KB_x45_z8",38,-4,52.3f,20.6f,55,150);
        var port=Pole("Nabrzeze",61.5f,-30,320,210,150,45);
        var inny=Pole("K_x1_z1",150,150,300,300,140);
        var ciezki=Pole("KB_x-4_z42",-10,36.1f,2,48,450,150);
        var wnetrze=Pole("KW_Towar",38,14,52,20,180,35); wnetrze.wnetrze=true;
        var wyspa=Pole("Wyspa",1000,800,1400,1300,210,450);
        var loader=new GameObject().AddComponent<BraxObszary>();
        var p=Camera.main.transform.position;
        loader.startWnetrze=new Bounds(p,new Vector3(10,8,10));
        loader.obszary=new[]{inny,zachod,sklep1,sklep2,port,wschod,ciezki,wnetrze,wyspa};
        Wywolaj(loader,"Awake"); Wywolaj(loader,"Start");
        Sprawdz(BraxObszary.BudzetMb==3600,"limit RAM");
        Sprawdz(inny.Wczytaj==150 && inny.Zwolnij==210 && !inny.Portowa,"zwykłe pole");
        Sprawdz(wyspa.Wczytaj==450 && !wyspa.Portowa && wnetrze.Wczytaj==35 && !wnetrze.Portowa,"wyspa, towar");
        Sprawdz(ciezki.Portowa && ciezki.Wczytaj==150 && ciezki.Zwolnij==210,"ciężka scena");
        foreach(var o in new[]{wschod,zachod,port,sklep1,sklep2})
        {
            Sprawdz(o.Portowa && o.Wczytaj==200 && o.Zwolnij==260,"próg dla "+o.scena);
            Sprawdz((float)Wywolaj(loader,"ZasiegWidoku",o,true,true,500L)<0,"niska pamięć");
            Sprawdz((float)Wywolaj(loader,"ZasiegWidoku",o,true,false,3599L)<0,"prognoza budżetu");
        }
        var kopia=Kopia(wschod.scena);
        foreach(var o in new[]{wschod,sklep2,sklep1})
        {
            Wywolaj(loader,"Update");
            Sprawdz(SceneManager.zadanie==o.scena && BraxObszary.Laduje==1,"kolejność doczytywania przed startem "+o.scena);
            if(o==wschod) Sprawdz(kopia.renderery[0].enabled,"w trakcie LoadSceneAsync");
            SceneManager.Otworz(o.scena,Fasada());
            loader.pending.steps.MoveNext();
            Sprawdz(BraxObszary.Laduje==0 && o.wczytany && !kopia.renderery[0].enabled,"po przyjęciu");
        }
        Wywolaj(loader,"Update");
        Sprawdz(BraxObszary.Gotowe && !port.wczytany && !wnetrze.wczytany,"odsłonięcie bez portu i wnętrz");
        foreach(var o in new[]{port,ciezki,zachod})
        {
            Time.unscaledTime+=.5f;Wywolaj(loader,"Update");
            Sprawdz(SceneManager.zadanie==o.scena,"z mieszkania w tle "+o.scena+" zamiast "+SceneManager.zadanie);
            SceneManager.Otworz(o.scena,Fasada());loader.pending.steps.MoveNext();
        }
        Sprawdz(!inny.wczytany && !wnetrze.wczytany && !wyspa.wczytany,"oddalone i wnętrza czekają");
        var op=(IEnumerator)Wywolaj(loader,"Zwolnij",wschod);
        op.MoveNext(); Sprawdz(kopia.renderery[0].enabled,"przy zwolnieniu");op.MoveNext();
        SceneManager.blad=true;
        op=(IEnumerator)Wywolaj(loader,"Wczytaj",wschod);
        op.MoveNext();
        Sprawdz(wschod.bladLadowania && !wschod.w_toku && BraxObszary.Laduje==0 && kopia.renderery[0].enabled,"błąd ładowania");
        Wywolaj(kopia,"OnDisable");
        Console.WriteLine("Kolejka Portowej, nabrzeże, inne sektory, budżet, zwolnienie i błąd ładowania OK");
    }
    public static void Main()
    {
        Grafika(); Podmiany(); Portowa();
        Console.WriteLine("BRAX_R1_WIDOK OK, sprawdzeń: "+n);
    }
}
