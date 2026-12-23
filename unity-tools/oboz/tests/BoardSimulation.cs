// Offline C# logic/API-shape check. These engine substitutes are not Unity.
// .NET 8: dotnet run --project unity-tools/oboz/tests/BoardSimulation.csproj
// New streaming lifecycle only: append -- --mips-only
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using P=BraxLigaTabela.Proba;

namespace UnityEngine
{
    public class Object
    {
        public virtual string name{get;set;}public bool destroyed;
        public static implicit operator bool(Object x)=>x!=null&&!x.destroyed;
        public static void Destroy(Object x){if(x!=null)x.destroyed=true;}
        public static void DestroyImmediate(Object x)=>Destroy(x);
    }
    public class Component:Object
    {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public override string name{get=>gameObject.name;set=>gameObject.name=value;}
        public T GetComponent<T>() where T:Component=>gameObject.GetComponent<T>();
        public T GetComponentInChildren<T>(bool inactive=false) where T:Component=>gameObject.GetComponentsInChildren<T>(inactive).FirstOrDefault();
    }
    public class MonoBehaviour:Component {public bool enabled=true;public bool isActiveAndEnabled=>enabled&&gameObject.activeInHierarchy;}
    public sealed class GameObject:Object
    {
        public bool activeInHierarchy=true;public Transform transform;
        internal readonly List<Component> components=new List<Component>();
        public GameObject(string name=""){this.name=name;transform=new Transform{gameObject=this};components.Add(transform);}
        public void SetActive(bool b)=>activeInHierarchy=b;
        public T AddComponent<T>() where T:Component,new(){var c=new T{gameObject=this};components.Add(c);if(c is TextMesh&&GetComponent<MeshRenderer>()==null)AddComponent<MeshRenderer>();return c;}
        public T GetComponent<T>() where T:Component=>components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool inactive=false) where T:Component=>components.OfType<T>().Concat(transform.children.SelectMany(t=>t.gameObject.GetComponentsInChildren<T>(inactive))).ToArray();
    }
    public sealed class Transform:Component
    {
        public Vector3 position,localPosition,localScale=Vector3.one;
        public Quaternion rotation=Quaternion.identity,localRotation=Quaternion.identity;
        public Transform parent;public List<Transform> children=new List<Transform>();
        public Vector3 right=>new Vector3(1,0,0);public Vector3 forward=>new Vector3(0,0,1);
        public void SetParent(Transform t,bool world=true){parent?.children.Remove(this);parent=t;t?.children.Add(this);}
        public void SetPositionAndRotation(Vector3 p,Quaternion q){position=p;rotation=q;}
        public Vector3 InverseTransformPoint(Vector3 p)=>p-position;
        public Vector3 lossyScale=>localScale;
        public Vector3 TransformPoint(Vector3 p)=>position+new Vector3(p.x*localScale.x,p.y*localScale.y,p.z*localScale.z);
    }
    public struct Vector2
    {public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 zero=>new Vector2();}
    public struct Vector3
    {
        public float x,y,z;public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero=>new Vector3();public static Vector3 one=>new Vector3(1,1,1);public static Vector3 up=>new Vector3(0,1,0);public static Vector3 down=>new Vector3(0,-1,0);
        public float sqrMagnitude=>x*x+y*y+z*z;public Vector3 normalized=>this/(float)Math.Sqrt(sqrMagnitude);
        public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator-(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator-(Vector3 a)=>new Vector3(-a.x,-a.y,-a.z);
        public static Vector3 operator*(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator/(Vector3 a,float b)=>new Vector3(a.x/b,a.y/b,a.z/b);
        public static Vector3 ProjectOnPlane(Vector3 a,Vector3 b)=>new Vector3(a.x,0,a.z);
    }
    public struct Quaternion
    {public static Quaternion identity=>new Quaternion();public static Quaternion LookRotation(Vector3 a)=>identity;public static Vector3 operator*(Quaternion q,Vector3 p)=>p;}
    public struct Rect
    {
        public float x,y,width,height;
        public Rect(float x,float y,float w,float h){this.x=x;this.y=y;width=w;height=h;}
        public float xMax=>x+width;public float yMax=>y+height;public Vector2 center=>new Vector2(x+width/2,y+height/2);
    }
    public struct Color
    {
        public float r,g,b,a;public Color(float r,float g,float b,float a=1){this.r=r;this.g=g;this.b=b;this.a=a;}
        public static Color white=>new Color(1,1,1);public static Color operator*(Color a,float b)=>new Color(a.r*b,a.g*b,a.b*b,a.a*b);
    }
    public class Texture:Object {public int width=3840,height=2160;}
    public struct Color32
    {
        public byte r,g,b,a;
        public Color32(byte r,byte g,byte b,byte a){this.r=r;this.g=g;this.b=b;this.a=a;}
    }
    public enum TextureFormat{RGBA32}
    public class Texture2D:Texture
    {
        public Texture2D(){}
        public Texture2D(int width,int height,TextureFormat format,bool mipmap)
        {this.width=width;this.height=height;streamingMipmaps=false;}
        public bool releasedPixels;
        public void SetPixels32(Color32[] pixels)
        {
            if(pixels.Length!=width*height||pixels.Any(c=>c.a!=255))throw new Exception("incomplete standings backdrop");
        }
        public void Apply(bool mips,bool release)=>releasedPixels=release;
        public static readonly Texture2D blackTexture=new Texture2D(),whiteTexture=new Texture2D();
        public bool streamingMipmaps=true;
        public int? requested;
        public int requests,clears;
        public int requestedMipmapLevel
        {
            get=>requested??0;
            set{if(!streamingMipmaps)throw new InvalidOperationException("non-streaming request");requested=value;requests++;}
        }
        public void ClearRequestedMipmapLevel()
        {if(!streamingMipmaps)throw new InvalidOperationException("non-streaming clear");requested=null;clears++;}
    }
    public class Material:Object
    {
        public Texture mainTexture;public Color color;public bool enableInstancing;public Vector2 mainTextureScale=new Vector2(1,1),mainTextureOffset;
        public Material(Shader shader){}public Material(Material m){mainTexture=m.mainTexture;name=m.name;}
        public void EnableKeyword(string key){}public void SetColor(string key,Color c){}public void SetFloat(string key,float v){}public void SetTexture(string key,Texture t){}
    }
    public class Shader:Object {public static Shader Find(string name)=>new Shader{name=name};}
    public class Renderer:Component
    {
        Material[] mats=Array.Empty<Material>();public Material sharedMaterial{get=>mats.FirstOrDefault();set=>mats=new[]{value};}
        public Material[] sharedMaterials{get=>mats;set=>mats=value;}
        public Rendering.ShadowCastingMode shadowCastingMode;public bool receiveShadows;
    }
    public class MeshRenderer:Renderer{}
    public class Mesh:Object{public Vector3[] vertices=Array.Empty<Vector3>();public Vector2[] uv=Array.Empty<Vector2>();}
    public class MeshFilter:Component {public Mesh sharedMesh;}
    public class MeshCollider:Component {public Mesh sharedMesh;public bool convex;}
    public enum FontStyle{Normal,Bold}
    public enum TextAnchor{MiddleCenter,MiddleLeft}
    public enum TextAlignment{Center}
    public struct CharacterInfo{public int advance;}
    public class Font:Object
    {
        public static event Action<Font> textureRebuilt;
        public Material material=new Material(Shader.Find("font")){mainTexture=new Texture2D()};
        public void RequestCharactersInTexture(string v,int size,FontStyle style){}
        public bool GetCharacterInfo(char c,out CharacterInfo g,int size,FontStyle style){g=new CharacterInfo{advance=64};return true;}
        public static void Rebuild(Font f)=>textureRebuilt?.Invoke(f);
    }
    public class TextMesh:Component
    {public string text="";public float characterSize;public int fontSize;public Font font;public FontStyle fontStyle;public TextAnchor anchor;public TextAlignment alignment;public Color color;}
    public static class Resources
    {
        public static readonly Dictionary<string,Texture2D> assets=new Dictionary<string,Texture2D>();
        public static readonly List<Object> unloaded=new List<Object>();public static int loads;
        public static T Load<T>(string path) where T:Object {loads++;if(assets.TryGetValue(path,out var t)&&t)return (T)(Object)t;var n=new Texture2D{name=path};assets[path]=n;return (T)(Object)n;}
        public static void UnloadAsset(Object o){unloaded.Add(o);o.destroyed=true;}
        public static T GetBuiltinResource<T>(string path) where T:Object,new()=>new T();
    }
    public static class Time{public static float unscaledTime;}
    public enum KeyCode{Escape}
    public static class Input{public static bool escape;public static bool GetKeyDown(KeyCode k)=>escape;}
    public static class Debug{public static void Log(string s){}public static void LogError(string s,Object o){throw new Exception(s);}}
    public enum ScaleMode{StretchToFill}
    public enum EventType{Repaint,Layout,MouseUp}
    public class Event{public static Event current=new Event{type=EventType.Repaint};public EventType type;}
    public class GUIStyle{}
    public static class GUI
    {
        public static int depth;public static bool enabled=true;public static int draws;
        public static void DrawTexture(Rect r,Texture t){draws++;}public static void DrawTexture(Rect r,Texture t,ScaleMode m,bool alpha){draws++;}
        public static Vector2 BeginScrollView(Rect r,Vector2 value,Rect scroll)=>value;
        public static void EndScrollView(){}
    }
    public static class Screen{public static int width=1280,height=720;}
    public static class Mathf
    {
        public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);public static int Max(int a,int b)=>Math.Max(a,b);
        public static int RoundToInt(float f)=>(int)MathF.Round(f);public static float Abs(float f)=>Math.Abs(f);
    }
    public enum QueryTriggerInteraction{Ignore}
    public struct RaycastHit{public Vector3 point,normal;}
    public static class Physics
    {
        public static void SyncTransforms(){}public static bool CheckBox(Vector3 p,Vector3 e,Quaternion q,int mask,QueryTriggerInteraction query)=>false;
        public static bool Raycast(Vector3 p,Vector3 d,out RaycastHit h,float dist,int mask,QueryTriggerInteraction query){h=new RaycastHit{point=new Vector3(p.x,0,p.z),normal=Vector3.up};return true;}
    }
    public static class JsonUtility {public static string ToJson(object a,bool pretty=false)=>"{}";}
}
namespace UnityEngine.Rendering {public enum ShadowCastingMode{Off}}
namespace UnityEditor
{
    public class AssetImporter:UnityEngine.Object
    {public static AssetImporter GetAtPath(string path)=>new TextureImporter();}
    public class TextureImporter:AssetImporter
    {public void GetSourceTextureWidthAndHeight(out int w,out int h){w=3840;h=2160;}}
    public static class AssetDatabase
    {
        public static readonly Dictionary<string,UnityEngine.Object> assets=new Dictionary<string,UnityEngine.Object>();
        public static T LoadAssetAtPath<T>(string path) where T:UnityEngine.Object=>assets.TryGetValue(path,out var x)?(T)x:null;
        public static void CreateAsset(UnityEngine.Object x,string path)=>assets[path]=x;
    }
    public static class PrefabUtility{public static UnityEngine.Object InstantiatePrefab(GameObject model,Transform parent){model.transform.SetParent(parent,false);return model;}}
    public static class EditorUtility{public static void CopySerialized(UnityEngine.Object a,UnityEngine.Object b){}public static void SetDirty(UnityEngine.Object o){}}
}
public interface IBraxInterakcja{string Kontekst(Vector3 p);bool Wykonaj(Vector3 p);}
public static class BraxInterakcje{public static HashSet<IBraxInterakcja> registry=new HashSet<IBraxInterakcja>();public static void Dodaj(IBraxInterakcja i)=>registry.Add(i);public static void Usun(IBraxInterakcja i)=>registry.Remove(i);}
public class BraxGymPlayer:MonoBehaviour{public bool ready=true,Paused;}
public class BraxObozLiga:MonoBehaviour{public bool ZbiorkaTrwa;}
public class BraxObozSceneInfo:MonoBehaviour{public const float WorldScale=1.72f;public BraxGymPlayer player;}
public class BraxObozTrener:MonoBehaviour{}
public static class BraxObozMaterials{public static Material SignText(Font f)=>new Material(f.material);}
public static class BraxBuildQuality{public static void Warn(string message){}}
public static class BraxObozCharacters
{public static readonly string Generated=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"brax-board-simulation-generated");}
public static class BraxObozPlan
{
    public static event Action Zmiana;public static int Dzien=1;public static int saves,accepted;public static bool WerdyktyCzekaja,TablicaCzeka;
    public static BraxLigaTabela Liga=new BraxLigaTabela(),Poprzednia;
    public static void ZapiszTeraz()=>saves++;public static void Change()=>Zmiana?.Invoke();
    public static bool ZatwierdzWerdykty(){bool w=WerdyktyCzekaja;WerdyktyCzekaja=false;return w;}
    public static bool ZatwierdzDzien(){if(!TablicaCzeka)return false;TablicaCzeka=false;accepted++;Change();return true;}
    public static string Werdykt(P p)=>Liga.Lider(p);
}
public static class BraxEkranStartowy{public static bool Czeka;}
public static class BraxObozInstrukcja{public static bool Trwa;}
public static class BraxMinigra{public static bool Trwa;}
public static class BraxObozWalka{public static bool Trwa;}
public static class BraxObozCwiczenie{public static bool Trwa;}
public static class BraxObozWahadlo{public static bool Trwa;}
public static class BraxObozWyscig{public static bool Trwa;}
public static class BraxObozBieznia{public static bool Trwa;}
public static class BraxGui
{
    public static Rect safe=new Rect(0,0,1280,720);public static Color AkcentCiemny,SzkloMocne,Panel;
    public static Dictionary<Rect,string> labels=new Dictionary<Rect,string>();
    public static Rect BezpiecznyProstokat()=>safe;
    public static void Napis(Rect r,string text,GUIStyle style,Color c){labels[r]=text;}
    public static GUIStyle Styl(int size,bool bold,TextAnchor anchor,bool wrap)=>new GUIStyle();
    public static void Zaokraglony(Rect r,float radius,Color c){}
}
public static class BraxDotyk
{
    public static List<Rect> buttons=new List<Rect>();public static Rect? click;
    public static bool Klik(Rect r){buttons.Add(r);if(click.HasValue&&click.Value.Equals(r)){click=null;return true;}return false;}
}
public static class BoardSimulation
{
    static int checks;
    static void Test(bool ok,string label){checks++;if(!ok)throw new Exception(label);}
    static void Call(object o,string method)=>o.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);
    static void Set(object o,string field,object v)=>o.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,v);
    static T Get<T>(object o,string field)=>(T)o.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);
    static TextMesh Text(string name){var t=new GameObject(name).AddComponent<TextMesh>();t.font=new Font();t.fontSize=128;t.GetComponent<MeshRenderer>().sharedMaterial=new Material(t.font.material);return t;}
    static BraxObozTablica Board()
    {
        var b=new GameObject("board").AddComponent<BraxObozTablica>();b.gracz=new GameObject("player").AddComponent<BraxGymPlayer>();b.liga=new GameObject("league").AddComponent<BraxObozLiga>();
        b.ekran=new GameObject("Screen").AddComponent<MeshRenderer>();b.ekran.sharedMaterial=new Material(Shader.Find("Unlit/Texture"));b.termin=Text("term");b.stopka=Text("footer");b.liderDnia=Text("daily leader");b.liderTygodnia=Text("weekly leader");
        for(int i=0;i<50;i++)b.pola[i]=Text("r"+i);Call(b,"OnEnable");Call(b,"Start");return b;
    }
    static void Main(string[] args)
    {
        if(args.Contains("--mips-only"))
        {StreamingLifecycle();Console.WriteLine("BOARD_MIPMAP_SIMULATION PASS checks="+checks+" (C# stubs, not Unity)");return;}
        var t=BraxObozPlan.Liga;
        t.Wynik(0,P.Sprint,1300,1);t.Wynik(1,P.Sprint,1200,1);t.Wynik(0,P.Sprint,1100,2);
        var b=Board();var p=new Vector3(0,0,-2);
        Test(BraxInterakcje.registry.Contains(b),"enabled board registered");
        Test(!string.IsNullOrEmpty(b.Kontekst(p))&&b.Kontekst(new Vector3(0,0,1))==""&&b.Kontekst(new Vector3(10,0,-1))=="","context only front and near");
        Test(b.pola.Count(x=>x.gameObject.activeInHierarchy)==40,"four-column screen has ten visible rows");
        Test(b.pola[1].text=="NYXA"&&b.pola[6].text=="BRAX","physical rank reads selected day");
        Test(b.pola[7].text.Contains("13.00")&&b.pola[8].text.Contains("11.00"),"day and week values differ correctly");
        Test(b.liderDnia.text.Contains("NYXA")&&b.liderTygodnia.text.Contains("BRAX"),"physical board exposes distinct daily and weekly leaders");
        b.liga.ZbiorkaTrwa=true;Test(!b.Wykonaj(p),"cannot open during assembly");b.liga.ZbiorkaTrwa=false;
        BraxObozInstrukcja.Trwa=true;Test(!b.Wykonaj(p),"cannot cover instruction card");BraxObozInstrukcja.Trwa=false;
        var original=b.ekran.sharedMaterial;int records=t.historia.Count;
        Test(b.Wykonaj(p)&&BraxObozTablica.Otwarta&&!b.Wykonaj(p),"one modal ownership");
        b.gracz.Paused=true;BraxDotyk.buttons.Clear();int beforeDraw=GUI.draws;Call(b,"OnGUI");
        Test(GUI.draws==beforeDraw&&BraxDotyk.buttons.Count==0&&BraxObozTablica.Otwarta,"pause hides board visuals and clicks while retaining ownership");
        Input.escape=true;Call(b,"Update");Input.escape=false;
        Test(BraxObozTablica.Otwarta,"board does not consume normal pause Escape");
        b.gracz.Paused=false;Call(b,"OnGUI");Test(BraxDotyk.buttons.Count>0,"board resumes after pause");
        Time.unscaledTime=500;Call(b,"Update");Test(Get<int>(b,"kategoria")==0&&t.historia.Count==records,"reading neither rotates category nor creates score");
        int loaded=Resources.loads;BraxObozPlan.Change();Call(b,"Update");Test(Resources.loads==loaded,"data refresh does not reload unchanged image");
        foreach(var size in new[]{(360,640),(640,360),(390,844),(844,390),(1920,1080)})
        {
            Screen.width=size.Item1;Screen.height=size.Item2;BraxGui.safe=new Rect(0,0,size.Item1,size.Item2);BraxDotyk.buttons.Clear();Call(b,"OnGUI");
            Test(BraxDotyk.buttons.All(r=>r.width>0&&r.height>0&&r.x>=0&&r.y>=0&&r.xMax<=Screen.width&&r.yMax<=Screen.height),"modal buttons inside safe area "+size);
        }
        b.Zamknij();Test(!BraxObozTablica.Otwarta&&BraxObozPlan.saves==1,"close releases ownership and saves");
        t.Wynik(2,P.Petla,2200,1);
        var first=Get<Texture2D>(b,"plansza");Time.unscaledTime+=11;Call(b,"Update");
        Test(Get<int>(b,"kategoria")==1&&first.destroyed&&Resources.unloaded.Contains(first),"rotation releases previous disk asset");
        for(int i=0;i<35;i++)t.historia.Add(new BraxLigaTabela.Wpis{proba=P.Sparing,numer=i+10,dzien=1,zawodnik=i%10,partner=(i+1)%10,wynik=0,rundyA=2,rundyB=0});
        Set(b,"kategoria",28);Set(b,"brudna",true);Call(b,"Update");
        Test(b.pola.Count(x=>x.gameObject.activeInHierarchy)==50&&Get<BraxObozWidokTablicy.Widok>(b,"widok").strony==4,"pair mode five columns and four pages");
        Time.unscaledTime+=11;Call(b,"Update");Test(Get<int>(b,"kategoria")==28&&Get<int>(b,"strona")==1,"automatic rotation retains category until every page");
        for(int i=0;i<3;i++){Time.unscaledTime+=11;Call(b,"Update");}
        Test(Get<int>(b,"kategoria")==0&&Get<int>(b,"strona")==0,"rotation skips the empty tournament after all pairing pages");
        b.Wykonaj(p);Call(b,"OnDisable");Test(!BraxObozTablica.Otwarta&&!BraxInterakcje.registry.Contains(b),"disable clears registry and modal ownership");
        Set(b,"brudna",false);BraxObozPlan.Change();Test(!Get<bool>(b,"brudna"),"disable removes change listener");
        var last=Get<Texture2D>(b,"plansza");var material=b.ekran.sharedMaterial;Call(b,"OnDestroy");
        Test(last.destroyed&&material.destroyed&&material.mainTexture==null,"destroy releases active image and cloned material");
        Test(Resources.unloaded.Distinct().Count()==Resources.unloaded.Count,"no asset unloaded twice");
        StreamingLifecycle();
        EveningPresentation();
        DailyRanks();
        Console.WriteLine("BOARD_SIMULATION PASS checks="+checks+" (C# stubs, not Unity)");
    }
    static void EveningPresentation()
    {
        for(int day=1;day<=7;day++)
        {
            BraxObozPlan.Dzien=day;BraxObozPlan.WerdyktyCzekaja=false;BraxObozPlan.TablicaCzeka=false;
            var t=BraxObozPlan.Liga=new BraxLigaTabela{zawodnik=9,edycja=3};
            BraxObozPlan.Poprzednia=new BraxLigaTabela();BraxObozPlan.accepted=0;
            for(int i=0;i<t.N;i++)t.Wynik(i,P.Petla,4400+i*20,day,0,i==5);
            if(day<=5){t.Wynik(2,P.Kettle,16,day);t.Wynik(3,P.Worki,50,day);}
            if(day>1)t.Wynik(1,P.Sprint,1200,1);
            var b=Board();var p=new Vector3(0,0,-2);
            b.transform.localScale=Vector3.one*1.294f;
            Test(Mathf.Abs(b.RozmiarEkranu.x-4.8f*1.294f)<.001f&&Mathf.Abs(b.RozmiarEkranu.y-2.7f*1.294f)<.001f&&
                Mathf.Abs(b.SrodekEkranu.y-2.25f*1.294f)<.001f&&b.SrodekEkranu.z<0,"physical camera bounds in world units");
            Test(!b.RozpocznijPokazDnia()&&b.Wykonaj(p),"unfinished day only permits reading");
            Set(b,"archiwum",true);Set(b,"dzien",0);
            int records=t.historia.Count;
            BraxObozPlan.TablicaCzeka=true;
            b.gracz.Paused=true;
            Test(!b.RozpocznijPokazDnia(),"pause blocks takeover");
            b.gracz.Paused=false;
            Test(b.RozpocznijPokazDnia()&&b.PokazDnia&&!BraxObozTablica.Otwarta&&!b.Wykonaj(p),
                "automatic physical display replaces archive without a modal or another click");
            Test(b.PlanszaDnia==0&&b.LiczbaPlanszDnia==(day<=5?3:2),"only completed categories for today");
            Test(b.termin.text=="KLASYFIKACJA TYGODNIA"&&b.pola[29].text.Contains("DZIEŃ "+day+" Z 7"),"weekly heading and current day");
            var general=(Texture2D)b.ekran.sharedMaterial.mainTexture;
            Test(general.width>=2048&&general.width*9==general.height*16&&general.releasedPixels,"16:9 backdrop releases CPU data");
            var names=new HashSet<string>();
            for(int r=0;r<10;r++)
            {
                string name=b.pola[5*r+1].text;int i=Array.IndexOf(BraxLigaTabela.Imiona,name);
                Test(i>=0&&names.Add(name),"ten different athletes");
                Test(b.pola[5*r].text==t.Generalna(i).ToString()&&b.pola[5*r+3].text==t.Suma(i)+" pkt"+(i==5?" *":""),
                    "live weekly rank and points before closing day");
                Test(b.pola[5*r+2].text==t.Formatuj(P.Petla,4400+i*20)+(i==5?" *":""),"actual day's lap");
            }
            BraxGui.labels.Clear();BraxDotyk.buttons.Clear();Call(b,"OnGUI");
            Test(BraxGui.labels.Count==0&&BraxDotyk.buttons.Count==0,"no manual acceptance or modal during the presentation");
            Time.unscaledTime+=500;Call(b,"Update");
            Test(b.PlanszaDnia==0&&!b.PokazPlanszeDnia(-1)&&!b.PokazPlanszeDnia(b.LiczbaPlanszDnia),"director owns rotation");
            b.gracz.Paused=true;Test(!b.PokazPlanszeDnia(1)&&b.PlanszaDnia==0,"pause holds slide");
            b.gracz.Paused=false;
            Test(b.PokazPlanszeDnia(1)&&b.PlanszaDnia==1&&general.destroyed&&!Resources.unloaded.Contains(general),"runtime background is destroyed independently");
            Test(b.pola[1].text==t.Imie(0)&&b.termin.text.Contains("MIEJSCA DNIA")&&
                b.pola.Count(x=>x.gameObject.activeInHierarchy)==40,"daily places re-use ten four-column rows");
            Test(Get<Texture2D>(b,"plansza").requested==0,"show requests full resolution");
            if(day<=5)
                Test(b.PokazPlanszeDnia(2)&&b.pola[1].text==t.Imie(2)&&b.pola[2].text=="16"&&
                    b.pola[5].text=="—"&&b.pola[7].text=="—","optional trial has one real result and no fabricated places");
            Test(b.PokazPlanszeDnia(0)&&b.termin.text=="KLASYFIKACJA TYGODNIA","return to standings");
            b.ZakonczPokazDnia();b.ZakonczPokazDnia();
            Test(!b.PokazDnia&&b.PlanszaDnia==-1&&b.LiczbaPlanszDnia==0&&BraxObozPlan.accepted==0&&
                BraxObozPlan.TablicaCzeka&&t.historia.Count==records,"board never signs off, awards points or advances a day");
            BraxObozPlan.TablicaCzeka=false;BraxObozPlan.Poprzednia=null;
            Test(b.Wykonaj(p),"manual reading available again after the coach finishes");
            Call(b,"Update");Call(b,"OnDisable");Call(b,"OnDestroy");
        }
        BraxObozPlan.Dzien=6;BraxObozPlan.WerdyktyCzekaja=true;
        var legacy=Board();
        Test(legacy.RozpocznijPokazDnia()&&legacy.LiczbaPlanszDnia==1&&!legacy.Wykonaj(new Vector3(0,0,-2)),
            "pending legacy verdicts are presented without a manual gate");
        legacy.ZakonczPokazDnia();
        Test(BraxObozPlan.WerdyktyCzekaja,"only the director may acknowledge verdicts");
        BraxObozPlan.WerdyktyCzekaja=false;Call(legacy,"OnDisable");Call(legacy,"OnDestroy");
    }
    static void DailyRanks()
    {
        var t=new BraxLigaTabela();
        Test(t.LiderJednoznaczny(P.Petla,2)==-1&&t.Lider(P.Petla,2)=="BRAK UKOŃCZONEJ PRÓBY","no invented leader");
        t.Wynik(1,P.Petla,4000,1);t.Wynik(2,P.Petla,4600,2);t.Wynik(1,P.Petla,4800,2);
        Test(t.LiderJednoznaczny(P.Petla,0)==1&&t.LiderJednoznaczny(P.Petla,2)==2&&t.Lider(P.Petla,2).StartsWith(t.Imie(2)),"weekly and daily leaders differ");
        t.Wynik(3,P.Petla,4600,2);
        Test(t.LiderJednoznaczny(P.Petla,2)==-2&&t.Lider(P.Petla,2).Contains("EX AEQUO")&&
            t.MiejscaDnia(P.Petla,2).Take(4).SequenceEqual(new[]{0,3,1,1}),"shared places skip rank two");
        t.Wynik(4,P.Drazek,10,2,2100);t.Wynik(5,P.Drazek,10,2,2050);
        Test(t.LiderJednoznaczny(P.Drazek,2)==5,"equal pull-ups use shorter time");
        t.historia.Add(new BraxLigaTabela.Wpis{dzien=6,proba=P.Walki,zawodnik=0,partner=1,wynik=0,rundyA=2,rundyB=1});
        t.historia.Add(new BraxLigaTabela.Wpis{dzien=6,proba=P.Walki,zawodnik=2,partner=3,wynik=1,rundyA=0,rundyB=2});
        Test(t.LiderJednoznaczny(P.Walki,6)==3&&t.Lider(P.Walki,6).StartsWith(t.Imie(3))&&
            BraxObozWidokTablicy.Czytaj(t,(int)P.Walki,6,0,true).uczestnicy[0]==3,"daily round balance breaks a tie");
        Test(t.MiejscaDnia(P.Walki,6)[2]>0,"zero tournament points is still a result");
    }
    static void StreamingLifecycle()
    {
        Time.unscaledTime=0;BraxObozPlan.Dzien=1;BraxObozPlan.Liga=new BraxLigaTabela();
        BraxObozPlan.Liga.Wynik(0,P.Sprint,1200,1);
        var b=Board();var p=new Vector3(0,0,-2);var first=Get<Texture2D>(b,"plansza");
        Test(first.streamingMipmaps&&!first.requested.HasValue&&first.requests==0,"world-only board leaves mip choice to streaming");
        b.Wykonaj(p);Call(b,"Update");
        Test(first.requested==0&&ReferenceEquals(b.ekran.sharedMaterial.mainTexture,first),"open modal requests mip zero on its shared world texture");
        Set(b,"kategoria",1);Set(b,"brudna",true);Call(b,"Update");
        var next=Get<Texture2D>(b,"plansza");
        Test(first.destroyed&&!ReferenceEquals(first,next)&&next.requested==0,"changing open page unloads old image and requests full new image");
        int cleared=next.clears;b.Zamknij();
        Test(!next.requested.HasValue&&next.clears==cleared+1,"close clears explicit mip request");
        b.Wykonaj(p);Call(b,"Update");
        Test(next.requested==0,"reopening requests full resolution again");
        cleared=next.clears;Call(b,"OnDisable");
        Test(!next.requested.HasValue&&next.clears==cleared+1&&!BraxObozTablica.Otwarta,"disable clears request and modal ownership");
        Call(b,"OnDestroy");
        var plain=Board();var fixedTexture=Get<Texture2D>(plain,"plansza");fixedTexture.streamingMipmaps=false;
        int requests=fixedTexture.requests;cleared=fixedTexture.clears;
        plain.Wykonaj(p);Call(plain,"Update");
        Test(fixedTexture.requests==requests,"non-streaming texture gets no request");
        plain.Zamknij();Call(plain,"OnDisable");
        Test(fixedTexture.clears==cleared,"non-streaming texture receives no streaming reset");
        Call(plain,"OnDestroy");
    }

}
